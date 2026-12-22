using BepInEx.Configuration;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace SilksongRandomizer
{
    internal static class SaveFolderManager
    {
        private static readonly MethodInfo NativePathMethod = AccessTools.Method(
            typeof(DesktopPlatform), "GetSaveSlotPath");
        private static readonly FieldInfo OnlineSubsystemField = AccessTools.Field(
            typeof(DesktopPlatform), "onlineSubsystem");
        internal static readonly Type GamePassSubsystemType =
            typeof(DesktopPlatform).Assembly.GetType("GameCoreOnlineSubsystem");
        private static ConfigEntry<string> lastDirectory;
        private static ConfigEntry<bool> defaultNoticeDismissed;
        private static string sessionDirectory;
        private static string notice;
        private static bool needsConfirmation;

        private static bool UsesLocalGamePassSaves =>
            Platform.Current is DesktopPlatform platform &&
            GamePassSubsystemType?.IsInstanceOfType(OnlineSubsystemField?.GetValue(platform)) == true;

        internal static void Initialize(ConfigFile config)
        {
            lastDirectory = config.Bind("Saves", "Last Folder", string.Empty,
                "Last acknowledged save folder.");
            defaultNoticeDismissed = config.Bind("Saves", "Default Notice Dismissed", false,
                "Whether the offline save folder notice has been acknowledged.");
            sessionDirectory = null;
            notice = null;
            needsConfirmation = false;
        }

        internal static string GetDataPath(int slot)
        {
            if (slot < 1 || !Platform.IsSaveSlotIndexValid(slot))
                throw new ArgumentOutOfRangeException(nameof(slot));
            if (!(Platform.Current is DesktopPlatform platform) || NativePathMethod == null)
                throw new InvalidOperationException("The game save folder is unavailable.");
            Type usage = NativePathMethod.GetParameters()[1].ParameterType;
            string savePath = (string)NativePathMethod.Invoke(platform,
                new[] { (object)slot, Enum.Parse(usage, "Primary") });
            if (Path.GetFileName(savePath) != "user" + slot + ".randomizersave")
                throw new InvalidOperationException("The game is not using randomizer save filenames.");
            return Path.ChangeExtension(savePath, ".randomizerdata");
        }

        internal static IEnumerable<int> ExistingSlots()
        {
            string directory = Path.GetDirectoryName(GetDataPath(1));
            if (!Directory.Exists(directory)) yield break;
            var found = new HashSet<int>();
            foreach (string path in Directory.EnumerateFiles(directory, "user*"))
            {
                string name = Path.GetFileName(path);
                int dot = name.IndexOf('.');
                if (dot <= 4 || !int.TryParse(name.Substring(4, dot - 4), out int slot) ||
                    slot < 1 || !Platform.IsSaveSlotIndexValid(slot)) continue;
                string extension = name.Substring(dot);
                if ((extension == ".randomizersave" || extension == ".randomizerdata" ||
                    extension == ".randomizerdata.pending" || extension == ".randomizerdata.bak") && found.Add(slot))
                    yield return slot;
            }
        }

        private static void CheckFolder()
        {
            if (lastDirectory == null) throw new InvalidOperationException("Save settings are not ready.");
            string directory = Path.GetFullPath(Path.GetDirectoryName(GetDataPath(1)));
            StringComparison comparison = Path.DirectorySeparatorChar == '\\'
                ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (sessionDirectory != null)
            {
                if (!string.Equals(directory, sessionDirectory, comparison))
                    throw new InvalidOperationException("The game changed its save folder during play. Restart before continuing.");
                return;
            }

            sessionDirectory = directory;
            if (!string.IsNullOrEmpty(lastDirectory.Value) &&
                !string.Equals(lastDirectory.Value, directory, comparison))
            {
                notice = "Some saves may be missing because the game is using a different save folder. " +
                    "If you play through Steam, start or restart it, then restart the game.";
            }
            else if (Path.GetFileName(directory) == "default" &&
                !UsesLocalGamePassSaves && !defaultNoticeDismissed.Value)
            {
                notice = "The game is using its offline save folder. If your usual saves are missing and you play " +
                    "through Steam, start or restart Steam, then restart the game.";
            }
            needsConfirmation = !string.IsNullOrEmpty(notice);
            if (!needsConfirmation) RememberFolder();
            RandomizerPlugin.Log?.LogInfo("[Randomizer Save] Folder: " + directory);
        }

        private static void RememberFolder()
        {
            lastDirectory.Value = sessionDirectory;
            if (Path.GetFileName(sessionDirectory) == "default") defaultNoticeDismissed.Value = true;
        }

        internal static bool CanAccessSaves(out string error)
        {
            try
            {
                CheckFolder();
                error = needsConfirmation ? "Read the save folder notice in F3 before continuing." : string.Empty;
            }
            catch (Exception ex)
            {
                error = "The game save folder could not be checked. " + ex.Message;
            }
            return error.Length == 0;
        }

        internal static bool CanWriteCurrentSave(out string error) => CanAccessSaves(out error);

        internal static void DrawNotice()
        {
            if (CanAccessSaves(out string error))
            {
                if (UsesLocalGamePassSaves)
                    GUILayout.Label("Game Pass randomizer saves are stored locally and do not sync with Xbox cloud saves.");
                return;
            }
            if (!needsConfirmation)
            {
                GUILayout.Label(error);
                return;
            }
            GUILayout.Label(notice);
            if (GUILayout.Button("Continue with the game's saves"))
            {
                try
                {
                    CheckFolder();
                    RememberFolder();
                    needsConfirmation = false;
                }
                catch (Exception ex)
                {
                    RandomizerPlugin.Log?.LogWarning("[Randomizer Save] Could not remember the folder. " + ex.Message);
                }
            }
            GUILayout.Space(8f);
        }
    }
}

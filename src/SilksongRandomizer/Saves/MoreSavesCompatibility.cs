using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SilksongRandomizer.Patches;

namespace SilksongRandomizer
{
    internal static class MoreSavesCompatibility
    {
        internal const string PluginId = "dev.clazex.moresaves";
        private static readonly Type Clipboard = AccessTools.TypeByName("MoreSaves.SaveClipboard");
        private static SaveState copiedState;
        internal static SaveState PasteState { get; private set; }
        internal static bool IsPasting { get; private set; }
        internal static bool CopyInProgress => Clipboard != null &&
            Convert.ToInt32(AccessTools.Property(Clipboard, "State").GetValue(null)) != 0;

        private static IEnumerable<MethodBase> Method(string name)
        {
            var method = Clipboard == null ? null : AccessTools.Method(Clipboard, name);
            if (method != null) yield return method;
        }

        [HarmonyPatch]
        internal static class LastSlot
        {
            private static bool Prepare() => BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey(PluginId);
            private static IEnumerable<MethodBase> TargetMethods()
            {
                var type = AccessTools.TypeByName("MoreSaves.SavePageState");
                var method = type == null ? null : AccessTools.Method(type, "GetLastSlotIndex");
                if (method != null) yield return method;
            }

            private static void Postfix(ref int __result) => __result = Math.Max(1, __result);
        }

        [HarmonyPatch]
        private static class Copy
        {
            private static bool Prepare() => Clipboard != null;
            private static IEnumerable<MethodBase> TargetMethods() => Method("CopySave");

            private static bool Prefix(int slot, AutoSaveName autoSaveName)
            {
                copiedState = null;
                string error = "Restore points cannot be copied without their matching randomizer data. Copy the current save instead.";
                if (autoSaveName == AutoSaveName.NONE && SavePatches.TryLoadState(slot, out copiedState, out error))
                    return true;
                AccessTools.Method(Clipboard, "CancelCopy").Invoke(null, null);
                RandomizerPlugin.Instance.ReportBlockingError(error);
                return false;
            }
        }

        [HarmonyPatch]
        private static class Cancel
        {
            private static bool Prepare() => Clipboard != null;
            private static IEnumerable<MethodBase> TargetMethods() => Method("CancelCopy");
            private static void Postfix() => copiedState = null;
        }

        [HarmonyPatch]
        private static class Paste
        {
            private static bool Prepare() => Clipboard != null;
            private static IEnumerable<MethodBase> TargetMethods() => Method("PasteSaveCoro");
            private static void Postfix(ref IEnumerator __result) => __result = WithCopiedState(__result, copiedState);

            private static IEnumerator WithCopiedState(IEnumerator original, SaveState state)
            {
                try
                {
                    while (true)
                    {
                        bool next;
                        IsPasting = true;
                        PasteState = state;
                        try { next = original.MoveNext(); }
                        finally { IsPasting = false; PasteState = null; }
                        if (!next) yield break;
                        yield return original.Current;
                    }
                }
                finally { (original as IDisposable)?.Dispose(); }
            }
        }
    }
}

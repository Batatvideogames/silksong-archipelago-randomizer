using BepInEx;
using BepInEx.Logging;
using Archipelago.MultiClient.Net.Enums;
using BepInEx.Configuration;
using HarmonyLib;
using SilksongRandomizer.AlphabetMode;
using SilksongRandomizer.Patches;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace SilksongRandomizer
{
    public partial class RandomizerPlugin
    {
        private void OnGUI()
        {
            RouteLocationOverlay.Draw();
            LiteracyTrap.Draw();
            CheckMapMarkerManager.DrawTooltip();

            if (!showConnectionGui)
            {
                return;
            }

            arialFont ??= Resources.FindObjectsOfTypeAll<Font>().FirstOrDefault(
                font => font != null && font.name.IndexOf("Arial", StringComparison.OrdinalIgnoreCase) >= 0
            );

            if (arialFont != null)
            {
                GUI.skin.font = arialFont;
            } 
            else
            {
                Log?.LogError("[RANDOMIZER] Could not find embedded arial font in game assets.");
            }

            UnlockCursorForConnectionGui();
            Matrix4x4 previousMatrix = GUI.matrix;
            bool previousEnabled = GUI.enabled;
            bool previousWrap = GUI.skin.label.wordWrap;
            AlphabetModeManager.BeginTextBypass();
            try
            {
                GUI.matrix = Matrix4x4.identity;
                GUI.enabled = true;
                GUI.skin.label.wordWrap = true;
                DrawConnectionBackground();
                float windowWidth = selectedWindowTab == ArchipelagoWindowTab.Hints
                    ? HintsWindowWidth : ConnectionWindowWidth;
                float windowHeight = selectedWindowTab == ArchipelagoWindowTab.Hints
                    ? HintsWindowHeight : ConnectionWindowHeight;
                float scale = Mathf.Min(
                    Mathf.Max(1f, Screen.height / 1080f),
                    Screen.width / (windowWidth + 32f),
                    Screen.height / (windowHeight + 32f));
                if (scale <= 0f) return;
                GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
                connectionWindowRect = new Rect(
                    (Screen.width / scale - windowWidth) * 0.5f,
                    (Screen.height / scale - windowHeight) * 0.5f,
                    windowWidth, windowHeight);
                GUILayout.Window(
                    GetInstanceID(), connectionWindowRect, DrawConnectionWindow,
                    AlphabetModeManager.FilterDirectText("Archipelago"),
                    GUILayout.Width(windowWidth), GUILayout.Height(windowHeight));
            }
            finally
            {
                GUI.matrix = previousMatrix;
                GUI.enabled = previousEnabled;
                GUI.skin.label.wordWrap = previousWrap;
                AlphabetModeManager.EndTextBypass();
            }
        }

        private void ShowConnectionGui()
        {
            if (showConnectionGui)
            {
                return;
            }

            showConnectionGui = true;
            UnlockCursorForConnectionGui();
        }

        private void HideConnectionGui(bool restoreCursor)
        {
            if (!showConnectionGui)
            {
                return;
            }

            showConnectionGui = false;

            if (restoreCursor)
            {
                RestoreCursorState();
            }
        }

        private void CaptureCursorState()
        {
            if (cursorStateCaptured)
            {
                return;
            }

            previousCursorVisible = Cursor.visible;
            previousCursorLockState = Cursor.lockState;
            cursorStateCaptured = true;
        }

        internal void UnlockCursorForConnectionGui()
        {
            CaptureCursorState();
            if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible) Cursor.visible = true;
        }

        private void RestoreCursorState()
        {
            if (!cursorStateCaptured)
            {
                return;
            }

            Cursor.visible = previousCursorVisible;
            Cursor.lockState = previousCursorLockState;
            cursorStateCaptured = false;
        }

        private static void DrawConnectionBackground()
        {
            Color previousColor = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previousColor;
        }

        private void DrawConnectionWindow(int windowId)
        {
            AlphabetModeManager.BeginTextBypass();
            try
            {
                GUILayout.BeginVertical();
                DrawArchipelagoWindowTabs();
                GUILayout.Space(8f);

                SaveFolderManager.DrawNotice();

                if (selectedWindowTab == ArchipelagoWindowTab.Hints)
                {
                    DrawHintsTab();
                }
                else
                {
                    connectionScrollPosition = GUILayout.BeginScrollView(connectionScrollPosition);
                    DrawConnectionTab();
                    GUILayout.EndScrollView();
                    DrawVersionHelp();
                }

                GUILayout.EndVertical();
                GUI.DragWindow();
            }
            finally
            {
                AlphabetModeManager.EndTextBypass();
            }
        }

        private void DrawArchipelagoWindowTabs()
        {
            bool wasEnabled = GUI.enabled;
            GUILayout.BeginHorizontal();

            GUI.enabled =
                wasEnabled &&
                selectedWindowTab != ArchipelagoWindowTab.Connection;
            if (GUILayout.Button(
                    AlphabetModeManager.FilterDirectText("Connection"),
                    GUILayout.Height(26f)
                ))
            {
                selectedWindowTab = ArchipelagoWindowTab.Connection;
            }

            GUI.enabled =
                wasEnabled &&
                selectedWindowTab != ArchipelagoWindowTab.Hints;
            if (GUILayout.Button(
                    AlphabetModeManager.FilterDirectText("Hints"),
                    GUILayout.Height(26f)
                ))
            {
                selectedWindowTab = ArchipelagoWindowTab.Hints;
            }

            GUI.enabled = wasEnabled;
            GUILayout.EndHorizontal();
        }

        private void DrawVersionHelp()
        {
            if (connectionStatus?.EndsWith(Archipelago.VersionHelpSuffix, StringComparison.Ordinal) != true) return;
            if (faqLinkStyle == null)
            {
                faqLinkStyle = new GUIStyle(GUI.skin.label);
                faqLinkStyle.normal.textColor = new Color(0.45f, 0.75f, 1f);
                faqLinkStyle.hover.textColor = new Color(0.75f, 0.9f, 1f);
                faqLinkStyle.active.textColor = Color.white;
                faqLinkStyle.focused.textColor = Color.white;
            }
            if (GUILayout.Button(
                    AlphabetModeManager.FilterDirectText("More help can be found in the FAQ"),
                    faqLinkStyle,
                    GUILayout.ExpandWidth(false)
                ))
            {
                Application.OpenURL(Archipelago.VersionHelpUrl);
            }
        }

        private void DrawConnectionTab()
        {
            bool connected =
                Archipelago.Instance != null &&
                Archipelago.Instance.Connected;
            GUILayout.Label(
                AlphabetModeManager.FilterDirectText(
                    connected
                        ? "Connected. You can reconnect or switch servers below."
                        : "Connect to an Archipelago room before playing this randomizer save."
                )
            );
            GUILayout.Space(8f);

            bool hideDetails = hideConnectionDetails != null &&
                hideConnectionDetails.Value;
            bool updatedHideDetails = GUILayout.Toggle(
                hideDetails,
                AlphabetModeManager.FilterDirectText(
                    "Hide host, port and slot"
                )
            );
            if (updatedHideDetails != hideDetails)
            {
                hideConnectionDetails.Value = updatedHideDetails;
                Config.Save();
                hideDetails = updatedHideDetails;
            }
            GUILayout.Space(8f);

            GUILayout.Label(
                AlphabetModeManager.FilterDirectText("Host")
            );
            connectionHost = hideDetails
                ? GUILayout.PasswordField(
                    connectionHost ?? string.Empty,
                    '*'
                )
                : GUILayout.TextField(connectionHost ?? string.Empty);

            GUILayout.Label(
                AlphabetModeManager.FilterDirectText("Port")
            );
            connectionPort = hideDetails
                ? GUILayout.PasswordField(
                    connectionPort ?? string.Empty,
                    '*'
                )
                : GUILayout.TextField(connectionPort ?? string.Empty);

            GUILayout.Label(
                AlphabetModeManager.FilterDirectText("Slot")
            );
            connectionSlot = hideDetails
                ? GUILayout.PasswordField(
                    connectionSlot ?? string.Empty,
                    '*'
                )
                : GUILayout.TextField(connectionSlot ?? string.Empty);

            GUILayout.Label(
                AlphabetModeManager.FilterDirectText("Password")
            );
            connectionPassword = GUILayout.PasswordField(
                connectionPassword ?? string.Empty,
                '*'
            );

            if (!hideDetails && !string.IsNullOrEmpty(connectionStatus))
            {
                GUILayout.Space(8f);
                bool showFaq = connectionStatus.EndsWith(
                    Archipelago.VersionHelpSuffix,
                    StringComparison.Ordinal
                );
                string statusText = showFaq
                    ? connectionStatus.Substring(0, connectionStatus.Length - Archipelago.VersionHelpSuffix.Length)
                    : connectionStatus;
                GUILayout.Label(
                    AlphabetModeManager.FilterDirectText(statusText)
                );

            }

            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();

            GUI.enabled = !isConnecting;
            string connectButtonText = isConnecting
                ? "Connecting..."
                : connected ? "Reconnect / Switch" : "Connect";
            if (GUILayout.Button(
                    AlphabetModeManager.FilterDirectText(connectButtonText),
                    GUILayout.Height(32f)
                ))
            {
                TryConnectFromGui();
            }

            GUI.enabled =
                !isConnecting &&
                FastTravelUtil.CanCyclePreferredHub();
            if (GUILayout.Button(
                    "\u2039",
                    GUILayout.Width(30f),
                    GUILayout.Height(32f)
                ))
            {
                FastTravelUtil.TryCyclePreferredHub(-1);
            }

            GUI.enabled =
                !isConnecting &&
                FastTravelUtil.CanTeleportToPreferredHub(out _);
            string warpButtonText =
                FastTravelUtil.GetPreferredHubName() + " (F4)";
            if (GUILayout.Button(
                    AlphabetModeManager.FilterDirectText(warpButtonText),
                    GUILayout.Height(32f)
                ))
            {
                TryWarpToPreferredHub();
            }

            GUI.enabled =
                !isConnecting &&
                FastTravelUtil.CanCyclePreferredHub();
            if (GUILayout.Button(
                    "\u203A",
                    GUILayout.Width(30f),
                    GUILayout.Height(32f)
                ))
            {
                FastTravelUtil.TryCyclePreferredHub(1);
            }

            GUI.enabled = !isConnecting;
            if (GUILayout.Button(
                    AlphabetModeManager.FilterDirectText(
                        connected ? "Close" : "Load Offline"
                    ),
                    GUILayout.Height(32f)
                ))
            {
                if (!connected && !SavePatches.HasOfflineLoadableSave())
                {
                    connectionStatus =
                        "Offline loading requires a save that was started while connected.";
                }
                else
                {
                    if (!connected)
                    {
                        SuppressAutomaticReconnect();
                    }
                    connectionGuiDismissed = true;
                    connectionStatus = string.Empty;
                    HideConnectionGui(true);
                }
            }

            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        private void DrawHintsTab()
        {
            GUILayout.Label(
                AlphabetModeManager.FilterDirectText(
                    "Official Archipelago hints and area rumours bought from Vog."
                )
            );
            GUILayout.Space(8f);

            SaveState state = SaveState.Instance;
            IReadOnlyList<string> hints =
                state == null
                    ? Array.Empty<string>()
                    : state.BuildHintJournalEntries();
            hintsScrollPosition = GUILayout.BeginScrollView(
                hintsScrollPosition,
                GUILayout.ExpandHeight(true)
            );
            if (hints.Count == 0)
            {
                GUILayout.Label(
                    AlphabetModeManager.FilterDirectText(
                        "No hints have been revealed yet."
                    )
                );
            }
            else
            {
                GUIStyle wrappingLabel = new GUIStyle(GUI.skin.label)
                {
                    richText = false,
                    wordWrap = true,
                };
                for (int index = 0; index < hints.Count; index++)
                {
                    GUILayout.Label(
                        AlphabetModeManager.FilterDirectText(
                            (index + 1).ToString(
                                CultureInfo.InvariantCulture
                            ) + ". " + SanitizeHintJournalText(hints[index])
                        ),
                        wrappingLabel
                    );
                    GUILayout.Space(6f);
                }
            }
            GUILayout.EndScrollView();

            if (GUILayout.Button(
                    AlphabetModeManager.FilterDirectText("Close"),
                    GUILayout.Height(32f)
                ))
            {
                connectionGuiDismissed = true;
                HideConnectionGui(true);
            }
        }

        private static string SanitizeHintJournalText(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "Unknown hint";
            }

            StringBuilder result = new StringBuilder();
            bool previousWasSpace = false;
            foreach (char character in value.Trim())
            {
                char output = character;
                if (character == '<')
                {
                    output = '\u2039';
                }
                else if (character == '>')
                {
                    output = '\u203A';
                }
                else if (char.IsControl(character) ||
                         char.IsWhiteSpace(character))
                {
                    output = ' ';
                }

                if (output == ' ')
                {
                    if (previousWasSpace)
                    {
                        continue;
                    }
                    previousWasSpace = true;
                }
                else
                {
                    previousWasSpace = false;
                }

                result.Append(output);
                if (result.Length >= 320)
                {
                    break;
                }
            }

            string sanitized = result.ToString().Trim();
            return sanitized.Length == 0 ? "Unknown hint" : sanitized;
        }

        private void UpdateConnectionInput()
        {
            if (!showConnectionGui || isConnecting || !Application.isFocused ||
                selectedWindowTab != ArchipelagoWindowTab.Connection ||
                !(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
                return;
            if (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt) ||
                Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
                Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand))
                return;
            TryConnectFromGui();
        }

        private void TryConnectFromGui()
        {
            if (isConnecting)
            {
                return;
            }

            int port;
            if (!int.TryParse(connectionPort, NumberStyles.Integer, CultureInfo.InvariantCulture, out port) || port < 1 || port > 65535)
            {
                connectionStatus = "Enter a valid port between 1 and 65535.";
                return;
            }

            if (string.IsNullOrWhiteSpace(connectionHost))
            {
                connectionStatus = "Enter the Archipelago host.";
                return;
            }

            if (string.IsNullOrWhiteSpace(connectionSlot))
            {
                connectionStatus = "Enter your slot name.";
                return;
            }

            SuppressAutomaticReconnect();
            connectionShutdownRequested = false;
            ConnectionDetails details = new ConnectionDetails(
                connectionHost.Trim(),
                port,
                connectionSlot.Trim(),
                string.IsNullOrEmpty(connectionPassword)
                    ? null
                    : connectionPassword
            );
            isConnecting = true;
            connectionStatus = "Connecting...";
            StartCoroutine(ConnectFromGuiRoutine(details));
        }

    }
}

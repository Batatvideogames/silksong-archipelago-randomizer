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
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency(OptionalModCompatibility.QoLId, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(OptionalModCompatibility.FreeCompassId, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(OptionalModCompatibility.BenchwarpId, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(ModMenuOptions.PluginId, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(MoreSavesCompatibility.PluginId, BepInDependency.DependencyFlags.SoftDependency)]
    public class RandomizerPlugin : BaseUnityPlugin
    {
        public static RandomizerPlugin Instance { get; private set; }
        internal static bool IsConnectionGuiOpen =>
            Instance != null && Instance.showConnectionGui;
        public const string PluginGuid = "moriko.silksong.randomizer";
        public const string PluginName = "Randomizer";
        public const string PluginVersion = "0.7.0";

        public static bool OverrideUnlock { get; set; } = true;

        internal static ManualLogSource Log;

        private const float ConnectionWindowWidth = 560f;
        private const float ConnectionWindowHeight = 440f;
        private const float HintsWindowWidth = 520f;
        private const float HintsWindowHeight = 430f;
        private static readonly float[] AutomaticReconnectDelays =
        {
            1f,
            2f,
            5f,
            10f,
            20f,
            30f,
        };

        private enum ArchipelagoWindowTab
        {
            Connection,
            Hints,
        }

        private bool showConnectionGui;
        private bool connectionGuiDismissed;
        private bool cursorStateCaptured;
        private bool previousCursorVisible;
        private bool isConnecting;
        private CursorLockMode previousCursorLockState;
        private Vector2 connectionScrollPosition;
        private Rect connectionWindowRect = new Rect(0f, 0f, ConnectionWindowWidth, ConnectionWindowHeight);
        private string connectionHost = "archipelago.gg";
        private string connectionPort = "38281";
        private string connectionSlot = string.Empty;
        private string connectionPassword = string.Empty;
        private ConfigEntry<string> savedConnectionHost;
        private ConfigEntry<string> savedConnectionPort;
        private ConfigEntry<string> savedConnectionSlot;
        private ConfigEntry<bool> hideConnectionDetails;
        private ConfigEntry<string> locationMapMarkers;
        private ConfigEntry<string> mapMarkerStyle;
        private bool mapMarkerSettingsChanged;
        private ConfigEntry<int> mapMarkerTooltipFontSize;
        private ConfigEntry<bool> showMapMarkerLogic;
        private ConfigEntry<bool> showMapTricks;
        private ConfigEntry<bool> recentItemsDisplayEnabled;
        private ConfigEntry<bool> deathLinkEnabled;
        private ConfigEntry<string> deathLinkCocoon;
        private volatile bool deathLinkSettingsChanged;
        private ConfigEntry<bool> knockbackLinkEnabled;
        private volatile bool knockbackLinkSettingsChanged;
        private string connectionStatus = string.Empty;
        private GUIStyle faqLinkStyle;
        private ArchipelagoWindowTab selectedWindowTab =
            ArchipelagoWindowTab.Connection;
        private Vector2 hintsScrollPosition;
        private volatile bool reopenConnectionGuiRequested;
        private volatile bool resetTransientEffectsRequested;
        private volatile bool saveAfterDisconnectRequested;
        private volatile bool automaticReconnectRequested;
        private volatile bool automaticReconnectActive;
        private volatile bool automaticReconnectSuppressed;
        private volatile bool connectionShutdownRequested;
        private Coroutine automaticReconnectCoroutine;
        private ConnectionDetails lastSuccessfulConnection;
        private Archipelago subscribedArchipelago;

        private sealed class ConnectionDetails
        {
            internal readonly string Host;
            internal readonly int Port;
            internal readonly string Slot;
            internal readonly string Password;

            internal ConnectionDetails(
                string host,
                int port,
                string slot,
                string password
            )
            {
                Host = host;
                Port = port;
                Slot = slot;
                Password = password;
            }
        }

        private sealed class ConnectionAttempt
        {
            internal bool Successful;
            internal bool Retryable = true;
            internal bool Cancelled;
            internal string Error = string.Empty;
        }

        private struct QueuedReceivedItem
        {
            public ReceivedItemReceipt Receipt;
            public int Index;
            public string Name;
            public ItemFlags Flags;
        }

        private struct QueuedUnlockPopup
        {
            public string Text;
            public string RecentText;
            public string ItemName;
            public string Game;
            public ItemFlags Flags;
        }

        private readonly object unlockQueueLock = new object();
        private readonly Queue<QueuedUnlockPopup> unlockQueue =
            new Queue<QueuedUnlockPopup>();
        private readonly object receivedItemQueueLock = new object();
        private readonly Queue<QueuedReceivedItem> receivedItemQueue = new Queue<QueuedReceivedItem>();
        private readonly object connectionStatusQueueLock = new object();
        private readonly Queue<string> connectionStatusQueue = new Queue<string>();
        private float delay = 0f;
        private float nextItemRetryTime;
        private const int MaxBootstrapNoOpItemsPerFrame = 8;

        public Sprite ArchipelagoIcon { get; private set; }
        public Sprite FillerIcon { get; private set; }
        public Sprite UsefulIcon { get; private set; }
        public Sprite ProgressionIcon { get; private set; }
        public Sprite TrapIcon { get; private set; }
        public Sprite MapCheckIcon { get; private set; }
        public Sprite InventoryIcon { get; private set; }
        public Sprite MapCheckOutlineIcon { get; private set; }
        public Sprite LogicUnknownIcon { get; private set; }
        public Sprite LogicUnknownOutlineIcon { get; private set; }
        private static Font arialFont;

        private void Awake()
        {
            Instance = this;
            Log = Logger;
            LoadSavedConnectionDetails();
            LoadClientDisplaySettings();
            LoadDeathLinkSettings();
            LoadKnockbackLinkSettings();
            RouteLocationOverlay.Initialize(Config);
            SaveFolderManager.Initialize(Config);
            DeathLinkManager.Initialize(QueueConnectionStatus);
            SilkLinkManager.Initialize(QueueConnectionStatus);
            CurrencyLinkManager.Initialize(QueueConnectionStatus);
            NpcSoulIcons.Initialize();
            LoadArchipelagoIcon();
            LoadCheckClassificationIcons();
            StartCoroutine(BellhomeItems.LoadIcons());
            try
            {
                Harmony h = new Harmony(PluginGuid);
                PatchAssemblySafely(h);
                StartCoroutine(PatchLocalizationWhenReady(h));
                OptionalModCompatibility.Initialize(h);
                Log.LogInfo($"{PluginName} {PluginVersion} loaded.");
                Log.LogInfo($"[RANDOMIZER] Game {Application.version}; Unity {Application.unityVersion}; platform {Application.platform}.");
                DumpPatchState(h);
            }
            catch (Exception e)
            {
                Log.LogError($"Failed to patch: {e}");
            }
        }

        private void LoadSavedConnectionDetails()
        {
            savedConnectionHost = Config.Bind(
                "Archipelago Connection",
                "Host",
                "archipelago.gg",
                "Host used by the last successful Archipelago connection."
            );
            savedConnectionPort = Config.Bind(
                "Archipelago Connection",
                "Port",
                "38281",
                "Port used by the last successful Archipelago connection."
            );
            savedConnectionSlot = Config.Bind(
                "Archipelago Connection",
                "Slot",
                string.Empty,
                "Slot used by the last successful Archipelago connection."
            );
            hideConnectionDetails = Config.Bind(
                "Archipelago Connection",
                "Hide Connection Details",
                false,
                "Hide the host, port and slot in the F3 connection menu."
            );

            connectionHost = savedConnectionHost.Value ?? "archipelago.gg";
            connectionPort = savedConnectionPort.Value ?? "38281";
            connectionSlot = savedConnectionSlot.Value ?? string.Empty;
        }

        private void LoadClientDisplaySettings()
        {
            locationMapMarkers = Config.Bind("Map Markers", "Location Map Markers", "All",
                ModMenuOptions.Describe("Map Markers", "Location Map Markers",
                    "Show unchecked locations in mapped rooms, areas with owned maps or everywhere. Changes apply during your run.",
                    new AcceptableValueList<string>("Off", "Mapped Rooms", "Owned Maps", "All"),
                    menuDescription: () => locationMapMarkers.Value == "Off"
                        ? "Hide Archipelago location markers."
                        : locationMapMarkers.Value == "Mapped Rooms"
                            ? "Show unchecked locations in rooms drawn on your map."
                            : locationMapMarkers.Value == "Owned Maps"
                                ? "Show unchecked locations in areas whose maps you own."
                                : "Show all unchecked locations on your map."));
            locationMapMarkers.SettingChanged += (_, __) => mapMarkerSettingsChanged = true;
            mapMarkerStyle = Config.Bind("Map Markers", "Marker Style", "Category Icons",
                ModMenuOptions.Describe("Map Markers", "Marker Style",
                    "Choose Rosary AP icons or pins for each location's original category.",
                    new AcceptableValueList<string>("Rosary AP", "Category Icons")));
            mapMarkerStyle.SettingChanged += (_, __) => mapMarkerSettingsChanged = true;
            showMapTricks = Config.Bind("Map Markers", "Show Trick Routes", false,
                ModMenuOptions.Describe("Map Markers", "Show Trick Routes",
                    "Mark checks reachable with tricks beyond your logic settings with a ! badge."));
            showMapTricks.SettingChanged += (_, __) => mapMarkerSettingsChanged = true;
            mapMarkerTooltipFontSize = Config.Bind(
                "Map Markers",
                "Tooltip Font Size",
                14,
                ModMenuOptions.Describe("Map Markers", "Text Size",
                    "Text size used for check names shown while focusing a " +
                    "map marker.",
                    new AcceptableValueRange<int>(10, 32)
                )
            );

            showMapMarkerLogic = Config.Bind(
                "Map Markers",
                "Show Logic (Experimental)",
                false,
                ModMenuOptions.Describe("Map Markers", "Show Requirements (Experimental)",
                    "Show the requirements for a check when you focus its map marker. Toggle with F6.")
            );
            recentItemsDisplayEnabled = Config.Bind(
                "Recent Items Display", "Enable Recent Items Display", true,
                ModMenuOptions.Describe("Recent Items Display", "Recent Items Display",
                    "Show your five most recent sent and received items. Toggle with F9."));
        }

        private void LoadDeathLinkSettings()
        {
            deathLinkEnabled = Config.Bind("DeathLink", "Enabled", false,
                ModMenuOptions.Describe("DeathLink", "DeathLink",
                    "Share deaths with other DeathLink players. Changes apply while connected."));
            deathLinkCocoon = Config.Bind("DeathLink", "Cocoon Behaviour", "Protect Existing Cocoon",
                ModMenuOptions.Describe("DeathLink", "Cocoon Behaviour",
                    "Vanilla: received deaths replace your cocoon and drop your Rosaries. " +
                    "Cocoonless: received deaths leave your cocoon and Rosaries untouched. " +
                    "Protect Existing Cocoon: create a cocoon only if you have none, otherwise keep your cocoon and Rosaries. " +
                    "Your own deaths always behave normally.",
                    new AcceptableValueList<string>("Vanilla", "Cocoonless", "Protect Existing Cocoon"),
                    menuDescription: () => deathLinkCocoon.Value == "Vanilla"
                        ? "Received deaths drop your Rosaries and replace your cocoon."
                        : deathLinkCocoon.Value == "Cocoonless"
                            ? "Received deaths leave your cocoon and Rosaries untouched."
                            : "Received deaths keep an existing cocoon and Rosaries, or create a cocoon."));
            deathLinkEnabled.SettingChanged += (_, __) =>
            {
                SaveState state = SaveState.Instance;
                if (state != null) state.deathLinkEnabled = deathLinkEnabled.Value;
                deathLinkSettingsChanged = true;
            };
            deathLinkCocoon.SettingChanged += (_, __) => deathLinkSettingsChanged = true;
        }

        private void LoadKnockbackLinkSettings()
        {
            knockbackLinkEnabled = Config.Bind("Knockback Link", "Enabled", false,
                ModMenuOptions.Describe("Knockback Link", "Knockback Link",
                    "Share knockback with other Knockback Link players. Changes apply while connected."));
            knockbackLinkEnabled.SettingChanged += (_, __) =>
            {
                SaveState state = SaveState.Instance;
                if (state != null) state.knockbackLinkEnabled = knockbackLinkEnabled.Value;
                knockbackLinkSettingsChanged = true;
            };
        }

        internal bool KnockbackLinkEnabled => knockbackLinkEnabled?.Value == true;

        internal void RestoreKnockbackLinkSetting(SaveState state, bool enabled)
        {
            if (state != null)
            {
                state.knockbackLinkEnabled ??= enabled;
                enabled = state.knockbackLinkEnabled.Value;
            }
            if (knockbackLinkEnabled != null) knockbackLinkEnabled.Value = enabled;
        }

        internal bool DeathLinkEnabled => deathLinkEnabled?.Value == true;

        internal void RestoreDeathLinkSetting(SaveState state, bool enabled)
        {
            if (state != null)
            {
                state.deathLinkEnabled ??= enabled;
                enabled = state.deathLinkEnabled.Value;
            }
            if (deathLinkEnabled != null) deathLinkEnabled.Value = enabled;
        }

        internal string DeathLinkCocoon => deathLinkCocoon?.Value == "Vanilla"
            ? Archipelago.DeathLinkCocoonVanilla
            : deathLinkCocoon?.Value == "Cocoonless"
                ? Archipelago.DeathLinkCocoonless : Archipelago.DeathLinkCocoonProtected;

        internal bool UseCategoryMapIcons => mapMarkerStyle?.Value == "Category Icons";
        internal bool ShowMapTricks => showMapTricks?.Value == true;

        internal CheckMapMarkerMode LocationMapMarkers => locationMapMarkers?.Value switch
        {
            "Off" => CheckMapMarkerMode.Off,
            "Mapped Rooms" => CheckMapMarkerMode.MappedRooms,
            "Owned Maps" => CheckMapMarkerMode.OwnedMaps,
            _ => CheckMapMarkerMode.All,
        };

        internal int MapMarkerTooltipFontSize =>
            mapMarkerTooltipFontSize == null
                ? 14
                : Mathf.Clamp(mapMarkerTooltipFontSize.Value, 10, 32);

        internal bool RecentItemsDisplayEnabled => recentItemsDisplayEnabled?.Value == true;

        internal bool ShowMapMarkerLogic =>
            showMapMarkerLogic == null || showMapMarkerLogic.Value;

        private void SaveSuccessfulConnectionDetails(
            string host,
            int port,
            string slot
        )
        {
            connectionHost = host;
            connectionPort = port.ToString(CultureInfo.InvariantCulture);
            connectionSlot = slot;
            savedConnectionHost.Value = connectionHost;
            savedConnectionPort.Value = connectionPort;
            savedConnectionSlot.Value = connectionSlot;
            Config.Save();
        }

        private void LoadArchipelagoIcon()
        {
            string path = GetPluginAssetPath("ArchipelagoIcon.png");

            if (!File.Exists(path))
            {
                ArchipelagoIcon = CreateFallbackIcon(new Color(0.16f, 0.62f, 0.90f, 1f));
                Log.LogInfo("[RANDOMIZER] ArchipelagoIcon.png not found; using a generated fallback icon.");
                return;
            }

            try
            {
                byte[] data = File.ReadAllBytes(path);
                Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);

                if (!texture.LoadImage(data))
                {
                    ArchipelagoIcon = CreateFallbackIcon(new Color(0.16f, 0.62f, 0.90f, 1f));
                    Log.LogWarning("[RANDOMIZER] Failed to load ArchipelagoIcon.png; using a generated fallback icon.");
                    return;
                }

                ArchipelagoIcon = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f)
                );
                ArchipelagoIcon.name = "archipelagoicon";
            }
            catch (Exception ex)
            {
                ArchipelagoIcon = CreateFallbackIcon(new Color(0.16f, 0.62f, 0.90f, 1f));
                Log.LogWarning("[RANDOMIZER] Failed to load ArchipelagoIcon.png; using a generated fallback icon: " + ex);
            }
        }

        private static void PatchAssemblySafely(Harmony harmony)
        {
            Type[] patchTypes = AccessTools.GetTypesFromAssembly(
                    Assembly.GetExecutingAssembly()
                )
                .Where(type => type.GetCustomAttributes(
                    typeof(HarmonyPatch),
                    true
                ).Length > 0)
                .OrderBy(type => type.FullName, StringComparer.Ordinal)
                .ToArray();

            int patchedTypeCount = 0;
            int failedTypeCount = 0;
            foreach (Type patchType in patchTypes)
            {
                if (patchType == typeof(LanguageGetAlphabetPatch)) continue;
                try
                {
                    harmony.CreateClassProcessor(patchType).Patch();
                    patchedTypeCount++;
                }
                catch (Exception ex)
                {
                    failedTypeCount++;
                    Log?.LogError(
                        "[RANDOMIZER] Harmony patch group failed: " +
                        patchType.FullName + ": " + ex
                    );
                }
            }

            if (failedTypeCount > 0)
            {
                Log?.LogError(
                    "[RANDOMIZER] Loaded " + patchedTypeCount +
                    " Harmony patch groups, but " + failedTypeCount +
                    " failed. Features from the failed groups are disabled; " +
                    "remaining patch groups were still applied."
                );
            }
            else
            {
                Log?.LogInfo(
                    "[RANDOMIZER] Loaded all " + patchedTypeCount +
                    " Harmony patch groups."
                );
            }
        }

        private static IEnumerator PatchLocalizationWhenReady(Harmony harmony)
        {
            while (Platform.Current == null || Platform.Current.LocalSharedData == null)
                yield return null;
            try
            {
                harmony.CreateClassProcessor(typeof(LanguageGetAlphabetPatch)).Patch();
                Log?.LogInfo("[RANDOMIZER] Localization patch ready.");
            }
            catch (Exception ex)
            {
                Log?.LogError("[RANDOMIZER] Could not apply the localization patch: " + ex);
            }
        }

        private void LoadCheckClassificationIcons()
        {
            FillerIcon = LoadCheckClassificationIcon(
                "Filler.png",
                "filler",
                ArchipelagoIcon
            );
            UsefulIcon = LoadCheckClassificationIcon(
                "Useful.png",
                "useful",
                ArchipelagoIcon
            );
            ProgressionIcon = LoadCheckClassificationIcon(
                "Progression.png",
                "progression",
                ArchipelagoIcon
            );
            TrapIcon = LoadCheckClassificationIcon(
                "Trap.png",
                "trap",
                ArchipelagoIcon
            );
            MapCheckIcon = LoadCheckClassificationIcon(
                "MapCheck.png",
                "mapcheck",
                ArchipelagoIcon
            );
            InventoryIcon = LoadCheckClassificationIcon(
                "InventoryIcon.png",
                "inventoryicon",
                MapCheckIcon ?? ArchipelagoIcon,
                FilterMode.Bilinear
            );
            LogicUnknownIcon = LoadCheckClassificationIcon(
                "LogicUnknown.png",
                "logicunknown",
                MapCheckIcon ?? ArchipelagoIcon
            );
            MapCheckOutlineIcon =
                CreateWhiteOutlineIcon(MapCheckIcon);
            LogicUnknownOutlineIcon =
                CreateWhiteOutlineIcon(LogicUnknownIcon);
        }

        private Sprite LoadCheckClassificationIcon(
            string fileName,
            string spriteName,
            Sprite fallback,
            FilterMode filterMode = FilterMode.Point)
        {
            string relativePath = Path.Combine("CheckIcons", fileName);
            string path = GetPluginAssetPath(relativePath);
            if (!File.Exists(path))
            {
                Log.LogWarning(
                    "[RANDOMIZER] " + relativePath +
                    " not found; using the generic AP icon."
                );
                return fallback;
            }

            try
            {
                byte[] data = File.ReadAllBytes(path);
                Texture2D texture = new Texture2D(
                    2,
                    2,
                    TextureFormat.RGBA32,
                    false
                );
                if (!texture.LoadImage(data))
                {
                    Log.LogWarning(
                        "[RANDOMIZER] Failed to load " + relativePath +
                        "; using the generic AP icon."
                    );
                    return fallback;
                }

                texture.filterMode = filterMode;
                var createdSprite = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f)
                );
                createdSprite.name = spriteName;
                return createdSprite;
            }
            catch (Exception ex)
            {
                Log.LogWarning(
                    "[RANDOMIZER] Failed to load " + relativePath +
                    "; using the generic AP icon: " + ex
                );
                return fallback;
            }
        }

        public Sprite GetItemClassificationIcon(ItemFlags flags)
        {
            if ((flags & ItemFlags.Advancement) != 0)
            {
                return ProgressionIcon ?? ArchipelagoIcon;
            }

            if ((flags & ItemFlags.NeverExclude) != 0)
            {
                return UsefulIcon ?? ArchipelagoIcon;
            }

            if ((flags & ItemFlags.Trap) != 0)
            {
                return TrapIcon ?? ArchipelagoIcon;
            }

            return flags == ItemFlags.None
                ? FillerIcon ?? ArchipelagoIcon
                : ArchipelagoIcon;
        }

        public Sprite GetItemIcon(string itemName, ItemFlags flags)
        {
            return ItemIcons.GetSprite(
                itemName,
                GetItemClassificationIcon(flags)
            );
        }

        public Sprite GetItemIcon(
            string itemName,
            ItemFlags flags,
            out float iconScale)
        {
            return ItemIcons.GetSprite(
                itemName,
                GetItemClassificationIcon(flags),
                out iconScale
            );
        }

        public Sprite GetItemIcon(string itemName, Sprite fallback)
        {
            return ItemIcons.GetSprite(itemName, fallback);
        }

        internal static Sprite CreateWhiteOutlineIcon(Sprite source, float alphaThreshold = 0.05f)
        {
            if (source == null || source.texture == null)
            {
                return null;
            }

            try
            {
                Rect sourceRect = source.rect;
                int sourceX = Mathf.RoundToInt(sourceRect.x);
                int sourceY = Mathf.RoundToInt(sourceRect.y);
                int width = Mathf.RoundToInt(sourceRect.width);
                int height = Mathf.RoundToInt(sourceRect.height);
                Color[] sourcePixels = source.texture.GetPixels(
                    sourceX,
                    sourceY,
                    width,
                    height
                );
                int radius = Mathf.Max(
                    1,
                    Mathf.RoundToInt(Mathf.Max(width, height) / 24f)
                );
                int outlineWidth = width + radius * 2;
                int outlineHeight = height + radius * 2;
                Color[] outlinePixels = new Color[outlineWidth * outlineHeight];

                for (int y = -radius; y < height + radius; y++)
                {
                    for (int x = -radius; x < width + radius; x++)
                    {
                        int index = (y + radius) * outlineWidth + x + radius;
                        if (x >= 0 && x < width && y >= 0 && y < height &&
                            sourcePixels[y * width + x].a > alphaThreshold)
                        {
                            outlinePixels[index] = Color.clear;
                            continue;
                        }

                        float alpha = 0f;
                        for (
                            int offsetY = -radius;
                            offsetY <= radius && alpha < 1f;
                            offsetY++
                        )
                        {
                            int sampleY = y + offsetY;
                            if (sampleY < 0 || sampleY >= height)
                            {
                                continue;
                            }
                            for (
                                int offsetX = -radius;
                                offsetX <= radius && alpha < 1f;
                                offsetX++
                            )
                            {
                                int sampleX = x + offsetX;
                                if (sampleX < 0 || sampleX >= width)
                                {
                                    continue;
                                }
                                if (sourcePixels[(sampleY * width) + sampleX].a > alphaThreshold)
                                    alpha = 1f;
                            }
                        }
                        outlinePixels[index] = new Color(
                            1f,
                            1f,
                            1f,
                            alpha
                        );
                    }
                }

                Texture2D texture = new Texture2D(
                    outlineWidth,
                    outlineHeight,
                    TextureFormat.RGBA32,
                    false
                );
                texture.filterMode = FilterMode.Bilinear;
                texture.SetPixels(outlinePixels);
                texture.Apply();

                var createdSprite = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, outlineWidth, outlineHeight),
                    (source.pivot + Vector2.one * radius) / new Vector2(outlineWidth, outlineHeight),
                    source.pixelsPerUnit
                );
                createdSprite.name = source.name + " outline";
                return createdSprite;
            }
            catch (Exception ex)
            {
                Log?.LogWarning(
                    "[RANDOMIZER] Could not generate the white map-check " +
                    "hint outline: " + ex.Message
                );
                return null;
            }
        }

        private static string GetPluginAssetPath(string fileName)
        {
            string assemblyDirectory = Path.GetDirectoryName(typeof(RandomizerPlugin).Assembly.Location);
            return Path.Combine(
                string.IsNullOrEmpty(assemblyDirectory) ? Paths.PluginPath : assemblyDirectory,
                fileName
            );
        }

        private static Sprite CreateFallbackIcon(Color color)
        {
            const int size = 16;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;
            float radiusSquared = 42.25f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    pixels[(y * size) + x] = ((dx * dx) + (dy * dy)) <= radiusSquared
                        ? color
                        : Color.clear;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Point;

            var createdSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f)
            );
            createdSprite.name = "archipelagoicon";
            return createdSprite;
        }

        IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(5.0f);
            GetOrCreateArchipelago();

            while ((Archipelago.Instance == null || !Archipelago.Instance.Connected) && !connectionGuiDismissed)
            {
                ShowConnectionGui();
                Time.timeScale = 0f;
                yield return new WaitForSecondsRealtime(1.0f);
            }
            Time.timeScale = 1f;
            HideConnectionGui(true);

            while (true)
            {
                SaveState activeState = SaveState.Instance;
                if (activeState != null)
                {
                    TrobbioMirrorRewardPatches.ReconcileRegularReward();
                    foreach (Location location in activeState.locations.Locations)
                    {
                        if (!ReferenceEquals(activeState, SaveState.Instance))
                        {
                            break;
                        }

                        try
                        {
                            if (location.Check != null &&
                                activeState.IsRandomized(location.Type) &&
                                activeState.IsLocationInSeed(location.Name) &&
                                !activeState.checkedLocations.Contains(location.Name) &&
                                location.Check())
                            {
                                activeState.CheckLocation(location.Name);
                            }
                        }
                        catch (Exception ex)
                        {
                            Log.LogWarning(
                                "[RANDOMIZER] Location check failed for " +
                                location.Name + ": " + ex.Message
                            );
                        }

                        yield return null;
                    }
                }
                yield return null;
            }
        }

        void Update()
        {
            MapLogicEvaluator.UpdateLifecycle();
            UpdateConnectionInput();
            RouteLocationOverlay.Update();
            Archipelago.Instance?.ProcessPendingLinkReset();
            if (resetTransientEffectsRequested)
            {
                resetTransientEffectsRequested = false;
                TrapManager.ResetTransientEffects();
            }

            ProcessDisconnectSaveRequest();

            TrapManager.Update();
            StartingCrestFix.UpdateNakedStart();
            CloakSelection.Update();
            SlabCaptureWarpSafety.Update();
            MossMotherWarpSafety.Update();
            BellhomePhaseManager.Update();
            if (deathLinkSettingsChanged)
            {
                deathLinkSettingsChanged = false;
                Archipelago.Instance?.ApplyDeathLinkSettings();
            }
            if (knockbackLinkSettingsChanged)
            {
                knockbackLinkSettingsChanged = false;
                Archipelago.Instance?.ApplyKnockbackLinkSettings();
            }
            if (mapMarkerSettingsChanged)
            {
                mapMarkerSettingsChanged = false;
                CheckMapMarkerManager.ApplyDisplaySettings();
            }
            DeathLinkManager.Update();
            SilkLinkManager.Update();
            KnockbackLinkManager.Update();
            CurrencyLinkManager.Update();
            EntranceRandomization.Update();
            Archipelago.Instance?.SynchronizeCurrentRoom();
            FleaRescueAudio.Update();
            FleaPatches.Update();
            BossSoulPatches.Update();
            NpcSoulPatches.Update();
            EnemySoulPatches.Update();
            VogHintManager.Update();
            WandererChapelPatches.Update();
            MinorCachePatches.UpdateInactiveCurrencyChestFallbacks();
            BankRewardPatches.Update();
            LoreTabletPatches.UpdateInactiveSources();
            ProcessConnectionStatusQueue();
            ProcessAutomaticReconnectRequest();
            Archipelago archipelago = Archipelago.Instance;
            if (archipelago != null && archipelago.ProcessCheckedLocations())
            {
                CheckMapMarkerManager.RequestCurrentMarkerStateRefresh();
            }
            Archipelago.Instance?.ProcessReceivedItems();
            ProcessQueuedReceivedItems();
            BeastlingCallAct3Safety.Update();
            InnateAbilityManager.Update();
            ProcessQueuedUnlockPopups();
            RecentItemsDisplay.Update();
            ShopPatches.ProcessQueuedHintRefreshes();

            if (reopenConnectionGuiRequested)
            {
                reopenConnectionGuiRequested = false;
                selectedWindowTab = ArchipelagoWindowTab.Connection;
                ShowConnectionGui();
            }

            if (Input.GetKeyDown(KeyCode.F3))
            {
                if (showConnectionGui)
                {
                    connectionGuiDismissed = true;
                    HideConnectionGui(true);
                }
                else
                {
                    connectionGuiDismissed = false;
                    ShowConnectionGui();
                }
            }

            if (!showConnectionGui && Input.GetKeyDown(KeyCode.F4))
            {
                TryWarpToPreferredHub();
            }

            if (Input.GetKeyDown(KeyCode.F6))
            {
                if (showMapMarkerLogic.Value)
                {
                    showMapMarkerLogic.Value = false;
                    Config.Save();
                }
                else
                {
                    showMapMarkerLogic.Value = true;
                    Config.Save();
                }
            }

            if (Input.GetKeyDown(KeyCode.F9))
            {
                recentItemsDisplayEnabled.Value = !recentItemsDisplayEnabled.Value;
                Config.Save();
            }
        }

        private void OnDisable()
        {
            RecentItemsDisplay.Reset();
            connectionShutdownRequested = true;
            SuppressAutomaticReconnect();
            Archipelago archipelago = Archipelago.Instance;
            if (isConnecting)
            {
                RequestDisconnectSave();
            }
            else if (archipelago != null)
            {
                archipelago.Disconnect();
            }
            ProcessDisconnectSaveRequest(true);
            TrapManager.ResetTransientEffects();
            BeastlingCallAct3Safety.Reset();
            DeathLinkManager.Reset(disconnecting: true);
            SilkLinkManager.Reset();
            KnockbackLinkManager.Reset(disconnecting: true);
            CurrencyLinkManager.Reset();
            FleaRescueAudio.ResetPending();
            VogHintManager.Reset();
            MinorCachePatches.ResetInactiveCurrencyChestFallbacks();
            BankRewardPatches.Reset();
            LoreTabletPatches.ResetInactiveSources();
        }

        private Archipelago GetOrCreateArchipelago()
        {
            Archipelago archipelago = Archipelago.Instance ?? new Archipelago();
            if (!ReferenceEquals(subscribedArchipelago, archipelago))
            {
                if (subscribedArchipelago != null)
                {
                    subscribedArchipelago.ConnectionStatusChanged -= QueueConnectionStatus;
                    subscribedArchipelago.OnItemSentDetailed -= QueueSentItemPopup;
                }

                subscribedArchipelago = archipelago;
                subscribedArchipelago.ConnectionStatusChanged += QueueConnectionStatus;
                subscribedArchipelago.OnItemSentDetailed += QueueSentItemPopup;
            }

            return archipelago;
        }

        internal void RequestAutomaticReconnect()
        {
            if (automaticReconnectSuppressed ||
                connectionShutdownRequested)
            {
                return;
            }

            automaticReconnectRequested = true;
            reopenConnectionGuiRequested = false;
        }

        private void QueueConnectionStatus(string status)
        {
            if (string.IsNullOrWhiteSpace(status))
            {
                return;
            }

            lock (connectionStatusQueueLock)
            {
                connectionStatusQueue.Enqueue(status);
            }

            if (status.StartsWith("Disconnected", StringComparison.OrdinalIgnoreCase) ||
                status.StartsWith("Archipelago network error", StringComparison.OrdinalIgnoreCase))
            {
                resetTransientEffectsRequested = true;
                if (!automaticReconnectRequested &&
                    !automaticReconnectActive &&
                    !automaticReconnectSuppressed)
                {
                    reopenConnectionGuiRequested = true;
                }
            }
        }

        internal void RequestDisconnectSave()
        {
            saveAfterDisconnectRequested = true;
        }

        private void ProcessDisconnectSaveRequest(
            bool flushImmediately = false
        )
        {
            if (!saveAfterDisconnectRequested)
            {
                return;
            }

            SaveState state = SaveState.Instance;
            if (state == null || !state.IsRoomBound)
            {
                saveAfterDisconnectRequested = false;
                return;
            }

            GameManager gameManager = GameManager.SilentInstance;
            if (gameManager == null || gameManager.profileID < 0)
            {
                return;
            }

            saveAfterDisconnectRequested = false;
            gameManager.QueueSaveGame();
            if (flushImmediately)
            {
                gameManager.DoQueuedSaveGame();
            }
        }

        private void ProcessConnectionStatusQueue()
        {
            lock (connectionStatusQueueLock)
            {
                while (connectionStatusQueue.Count > 0)
                {
                    connectionStatus = connectionStatusQueue.Dequeue();
                }
            }
        }

        private void ProcessAutomaticReconnectRequest()
        {
            if (!automaticReconnectRequested)
            {
                return;
            }

            automaticReconnectRequested = false;
            if (automaticReconnectSuppressed || automaticReconnectActive)
            {
                return;
            }

            ConnectionDetails details = lastSuccessfulConnection;
            if (details == null)
            {
                automaticReconnectSuppressed = true;
                connectionGuiDismissed = false;
                reopenConnectionGuiRequested = true;
                return;
            }

            automaticReconnectActive = true;
            reopenConnectionGuiRequested = false;
            automaticReconnectCoroutine = StartCoroutine(
                AutomaticReconnectRoutine(details)
            );
        }

        private void SuppressAutomaticReconnect()
        {
            automaticReconnectSuppressed = true;
            automaticReconnectRequested = false;
            automaticReconnectActive = false;
            reopenConnectionGuiRequested = false;
            if (automaticReconnectCoroutine != null && !isConnecting)
            {
                StopCoroutine(automaticReconnectCoroutine);
                automaticReconnectCoroutine = null;
            }
        }

        public void ReportBlockingError(string message)
        {
            QueueConnectionStatus(string.IsNullOrWhiteSpace(message) ? "Randomizer error." : message);
            connectionGuiDismissed = false;
            reopenConnectionGuiRequested = true;
            Log.LogError("[RANDOMIZER] " + message);
        }

        internal void ClearPendingReceivedItems()
        {
            lock (receivedItemQueueLock)
            {
                receivedItemQueue.Clear();
            }
            nextItemRetryTime = 0f;
        }

        public void ClearPendingGameplayQueues()
        {
            ProgressionShufflePatches.ClearPendingInteractions();
            TrapManager.ResetTransientEffects();
            BeastlingCallAct3Safety.Reset();
            VogHintManager.Reset();

            lock (receivedItemQueueLock)
            {
                receivedItemQueue.Clear();
            }

            lock (unlockQueueLock)
            {
                unlockQueue.Clear();
                delay = 0f;
            }

            nextItemRetryTime = 0f;
        }

        public void QueueReceivedItem(
            int itemIndex,
            string itemName,
            ItemFlags flags,
            ReceivedItemReceipt receipt = null)
        {
            if (itemIndex < 0 || string.IsNullOrWhiteSpace(itemName))
            {
                return;
            }

            lock (receivedItemQueueLock)
            {
                receivedItemQueue.Enqueue(new QueuedReceivedItem
                {
                    Receipt = receipt,
                    Index = itemIndex,
                    Name = itemName,
                    Flags = flags
                });
            }
        }

        public void QueueUnlockPopup(string text, ItemFlags flags)
            => QueueSentItemPopup(text, text, "Hollow Knight: Silksong", flags);

        private void QueueReceivedItemPopup(string itemName, ItemFlags flags, ReceivedItemReceipt receipt)
        {
            string recentText = itemName;
            SaveState state = SaveState.Instance;
            if (receipt != null && receipt.player != state?.slot)
            {
                string sender = receipt.player == 0 ? "Start" :
                    Archipelago.Instance?.GetReceivedItemSender(state, receipt.player) ?? "Player " + receipt.player;
                recentText += "\nfrom " + sender;
            }
            QueueItemPopup(itemName, recentText, itemName, "Hollow Knight: Silksong", flags);
        }

        private void QueueSentItemPopup(string text, string itemName, string game, ItemFlags flags)
        {
            string prefix = "Sent " + itemName + " to ";
            string recentText = text != null && text.StartsWith(prefix, StringComparison.Ordinal)
                ? "Sent " + itemName + "\nto " + text.Substring(prefix.Length) : text;
            QueueItemPopup(text, recentText, itemName, game, flags);
        }

        private void QueueItemPopup(string text, string recentText, string itemName, string game, ItemFlags flags)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            lock (unlockQueueLock)
            {
                unlockQueue.Enqueue(new QueuedUnlockPopup
                {
                    Text = text,
                    RecentText = recentText,
                    ItemName = itemName,
                    Game = game,
                    Flags = flags
                });
                delay = 0.25f;
            }
        }

        private void ProcessQueuedReceivedItems()
        {
            for (int index = 0; index < MaxBootstrapNoOpItemsPerFrame; index++)
            {
                if (!ProcessQueuedReceivedItem())
                {
                    break;
                }
            }
        }

        private static bool IsReceivedItemGameplayReady(PlayerData playerData, HeroController hero)
        {
            GameManager gameManager = GameManager.SilentInstance;
            return playerData != null && hero != null && hero.cState != null &&
                   gameManager != null &&
                   gameManager.GameState == GlobalEnums.GameState.PLAYING &&
                   gameManager.IsGameplayScene() &&
                   !gameManager.isPaused && !gameManager.RespawningHero &&
                   !gameManager.IsLoadingSceneTransition && !gameManager.IsInSceneTransition &&
                   !TransitionPoint.IsTransitionBlocked && !BossSceneController.IsTransitioning &&
                   !playerData.isInventoryOpen &&
                   !hero.cState.dead && !hero.cState.hazardDeath &&
                   !hero.cState.hazardRespawning && !hero.cState.transitioning &&
                   ((!hero.controlReqlinquished && hero.hero_state != GlobalEnums.ActorStates.no_input &&
                     hero.CanInput()) || LiteracyTrap.CanProcessReceivedItems(hero));
        }

        private bool ProcessQueuedReceivedItem()
        {
            SaveState saveState = SaveState.Instance;
            if (saveState == null || DeferReceivedItemsDuringSavePatch.IsSaving)
            {
                return false;
            }

            TryBootstrapStartWithMaps(saveState);
            if (Time.unscaledTime < nextItemRetryTime)
            {
                return false;
            }

            QueuedReceivedItem queuedItem;

            lock (receivedItemQueueLock)
            {
                if (receivedItemQueue.Count <= 0)
                {
                    return false;
                }

                queuedItem = receivedItemQueue.Peek();
            }

            if (queuedItem.Index < saveState.NextReceivedItemIndex)
            {
                lock (receivedItemQueueLock)
                {
                    receivedItemQueue.Dequeue();
                }
                return saveState.IsStartWithMapsBootstrapItem(
                    queuedItem.Name
                );
            }

            if (queuedItem.Index > saveState.NextReceivedItemIndex)
            {
                Log.LogWarning(
                    "[RANDOMIZER] AP item queue skipped index " +
                    saveState.NextReceivedItemIndex + "; rebuilding the queue."
                );

                lock (receivedItemQueueLock)
                {
                    receivedItemQueue.Clear();
                }

                if (Archipelago.Instance != null && Archipelago.Instance.Connected)
                {
                    Archipelago.Instance.ResetReceivedItemQueueCursor();
                    Archipelago.Instance.Resynchronize();
                }

                nextItemRetryTime = Time.unscaledTime + 0.25f;
                return false;
            }

            Item item = saveState.GetItem(queuedItem.Name);
            string canonicalItemName = item == null ? queuedItem.Name : item.Name;
            bool replayedReceipt = saveState.HasReceivedReceipt(queuedItem.Receipt);
            bool alreadyReceived = replayedReceipt ||
                (saveState.receivedItems.Contains(canonicalItemName) &&
                 (item == null || !item.Repeatable));

            if (item == null && !saveState.receivedItems.Contains(canonicalItemName))
            {
                ReportBlockingError("AP sent unknown item '" + queuedItem.Name + "'.");
                nextItemRetryTime = Time.unscaledTime + 5f;
                return false;
            }

            bool restoreDuplicate = alreadyReceived && !replayedReceipt &&
                item != null && (item.Type == ItemType.MajorKey || item.Type == ItemType.Melody);
            bool requiresPostCommitMaskSync =
                !alreadyReceived &&
                item != null &&
                item.Type == ItemType.MaskShard;
            bool requiresPostCommitConsumableSync =
                !alreadyReceived &&
                ConsumableToolPatches.RequiresInitialFill(
                    saveState,
                    canonicalItemName
                );

            if (restoreDuplicate || (!alreadyReceived &&
                (item.Receive != null ||
                 requiresPostCommitMaskSync ||
                 requiresPostCommitConsumableSync)))
            {
                PlayerData currentPlayerData = PlayerData.instance;
                HeroController currentHero = HeroController.instance;
                bool durableMemoryReceiptReady =
                    MemorySequenceSync.CanApplyDurableReceipt(
                        currentPlayerData,
                        currentHero,
                        item
                    );
                bool gameplayReady =
                    IsReceivedItemGameplayReady(currentPlayerData, currentHero) &&
                    (item.Type == ItemType.Crest
                        ? !currentPlayerData.HasStoredMemoryState &&
                          !SlabCaptureWarpSafety.IsActiveSlabCaptureCrest(
                              currentPlayerData) &&
                          StartingCrestFix.IsCrestRuntimeReady()
                        : currentHero != null &&
                          (currentHero.CanAttack() ||
                           NakedTrapManager.CanProcessReceivedItems(
                               currentHero) ||
                           LiteracyTrap.CanProcessReceivedItems(currentHero) ||
                           durableMemoryReceiptReady));
                if (!gameplayReady || (restoreDuplicate && currentPlayerData.HasStoredMemoryState))
                {
                    return false;
                }

                try
                {
                    if (restoreDuplicate && item.Type == ItemType.MajorKey)
                    {
                        if (!ReceivedItemReconciliation.TryReconcileReceivedMajorKeys())
                            return false;
                    }
                    else
                    {
                        item.Receive?.Invoke();
                    }
                }
                catch (Exception ex)
                {
                    nextItemRetryTime = Time.unscaledTime + 1f;
                    Log.LogError(
                        "[RANDOMIZER] Failed to apply item " + queuedItem.Name +
                        " at index " + queuedItem.Index + "; it will be retried: " + ex
                    );
                    return false;
                }
            }

            try
            {
                bool newlyReceived = saveState.CommitReceivedReceiptAtIndex(
                    queuedItem.Index,
                    canonicalItemName,
                    item != null && item.Repeatable,
                    queuedItem.Receipt
                );

                if (newlyReceived)
                {
                    AlphabetModeManager.OnReceivedItemCommitted(canonicalItemName);
                    if (canonicalItemName == "Diving Bell Key")
                        SilkSoarStoryPatches.RefreshDivingBellAccess();
                }

                if (newlyReceived &&
                    item != null &&
                    item.Type == ItemType.MaskShard &&
                    !MaskShardsPatches.SynchronizeReceivedMaskShards(true))
                {
                    Log.LogError(
                        "[RANDOMIZER] Mask Shard was recorded, but its native " +
                        "health state was not ready. It will be reconciled on load."
                    );
                }

                if (newlyReceived &&
                    requiresPostCommitConsumableSync &&
                    !ConsumableToolPatches.TryInitializeReceivedConsumable(
                        saveState,
                        canonicalItemName
                    ))
                {
                    StartCoroutine(
                        ConsumableToolPatches
                            .SynchronizeReceivedConsumables(saveState)
                    );
                }

                // Spool Fragment items have no native Receive
                // action. Their capacity is derived from receipt history, so
                // redraw only after CommitReceivedItemAtIndex has made the
                // new fragment visible to CurrentSilkMaxBasic.
                if (newlyReceived &&
                    item != null &&
                    item.Type == ItemType.SpoolFragment)
                {
                    SpoolFragmentPatches.RefreshReceivedSpoolHud();
                }

                // Play the receipt cue for every AP Flea packet, including a
                // duplicate manually sent for testing.  The packet is still
                // consumed normally. This only affects the client feedback.
                if (!replayedReceipt && item != null && item.Type == ItemType.Flea)
                {
                    FleaRescueAudio.QueueForReceivedFlea();
                }

                lock (receivedItemQueueLock)
                {
                    receivedItemQueue.Dequeue();
                }

                if (newlyReceived)
                {
                    QueueReceivedItemPopup(canonicalItemName, queuedItem.Flags, queuedItem.Receipt);
                }

                return replayedReceipt || alreadyReceived &&
                       saveState.IsStartWithMapsBootstrapItem(
                           canonicalItemName
                       );
            }
            catch (Exception ex)
            {
                nextItemRetryTime = Time.unscaledTime + 1f;
                Log.LogError(
                    "[RANDOMIZER] Failed to commit item " + queuedItem.Name +
                    " at index " + queuedItem.Index + "; it will be retried: " + ex
                );
                return false;
            }
        }

        private void TryBootstrapStartWithMaps(SaveState saveState)
        {
            TryApplyStartFullyMapped(saveState);
            if (saveState == null ||
                !saveState.NeedsStartWithMapsBootstrap())
            {
                return;
            }

            PlayerData playerData = PlayerData.instance;
            HeroController hero = HeroController.instance;
            if (playerData == null ||
                playerData.HasStoredMemoryState ||
                hero == null ||
                !(hero.CanAttack() || (StartingCrestFix.IsNakedStart &&
                    IsReceivedItemGameplayReady(playerData, hero))))
            {
                return;
            }

            try
            {
                ItemGrants.GrantStartWithMaps();
                saveState.RecordStartWithMapsBootstrapItems();
            }
            catch (Exception ex)
            {
                nextItemRetryTime = Time.unscaledTime + 1f;
                Log.LogError(
                    "[RANDOMIZER] Failed to apply the starting maps; " +
                    "they will be retried: " + ex
                );
            }
        }

        private void TryApplyStartFullyMapped(SaveState saveState)
        {
            PlayerData playerData = PlayerData.instance;
            if (saveState == null ||
                !saveState.startFullyMapped ||
                playerData == null ||
                (playerData.mapAllRooms && playerData.QuillState >= 1))
            {
                return;
            }

            try
            {
                ItemGrants.GrantStartFullyMapped();
            }
            catch (Exception ex)
            {
                nextItemRetryTime = Time.unscaledTime + 1f;
                Log.LogError(
                    "[RANDOMIZER] Failed to draw the starting map. " +
                    "It will be retried: " + ex
                );
            }
        }

        private void ProcessQueuedUnlockPopups()
        {
            if (SaveState.Instance == null || HeroController.instance == null || !HeroController.instance.CanAttack())
            {
                return;
            }

            QueuedUnlockPopup popup = default(QueuedUnlockPopup);

            lock (unlockQueueLock)
            {
                if (delay > 0f)
                {
                    delay -= Time.deltaTime;
                    return;
                }

                if (unlockQueue.Count <= 0)
                {
                    return;
                }

                popup = unlockQueue.Dequeue();
            }

            float iconScale;
            Sprite icon = ItemIcons.GetSpriteForGame(popup.Game, popup.ItemName,
                null, out iconScale);
            if (icon == null) icon = GetItemClassificationIcon(popup.Flags);
            RecentItemsDisplay.QueueItem(icon, popup.RecentText);
            CollectableUIMsg.Spawn(new UIMsgDisplay
            {
                Name = AlphabetModeManager.FilterDirectText(popup.Text),
                Icon = icon,
                IconScale = iconScale,
                RepresentingObject = null,
            }, null, false);
        }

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

        internal void TryWarpToPreferredHub()
        {
            try
            {
                if (!FastTravelUtil.TryTeleportToPreferredHub(
                    out string error
                ))
                {
                    Log.LogWarning("[RANDOMIZER] " + error);
                    if (showConnectionGui)
                    {
                        connectionStatus = error;
                    }
                    return;
                }

                connectionGuiDismissed = true;
                connectionStatus = string.Empty;
                HideConnectionGui(true);
                Log.LogInfo(
                    "[RANDOMIZER] Warping to " +
                    FastTravelUtil.GetPreferredHubName() + "."
                );
            }
            catch (Exception ex)
            {
                const string message =
                    "F4 warp failed because no transition was started.";
                Log.LogWarning("[RANDOMIZER] " + message + " " + ex);
                if (showConnectionGui)
                {
                    connectionStatus = message;
                }
            }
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

        private IEnumerator ConnectFromGuiRoutine(
            ConnectionDetails details
        )
        {
            ConnectionAttempt attempt = new ConnectionAttempt();
            yield return StartCoroutine(RunConnectionAttempt(
                details,
                false,
                attempt
            ));

            isConnecting = false;
            if (connectionShutdownRequested)
            {
                if (attempt.Successful)
                {
                    GetOrCreateArchipelago().Disconnect();
                }
                yield break;
            }
            if (!attempt.Successful)
            {
                connectionStatus = string.IsNullOrWhiteSpace(attempt.Error)
                    ? "Connection failed. Check the host, port, slot and password."
                    : attempt.Error;
                yield break;
            }

            lastSuccessfulConnection = details;
            automaticReconnectSuppressed = false;
            SaveSuccessfulConnectionDetails(
                details.Host,
                details.Port,
                details.Slot
            );
            connectionStatus = "Connected.";
            connectionGuiDismissed = false;
            HideConnectionGui(true);
            Archipelago archipelago = GetOrCreateArchipelago();
            if (!archipelago.Connected)
            {
                RequestAutomaticReconnect();
            }
        }

        private IEnumerator AutomaticReconnectRoutine(
            ConnectionDetails details
        )
        {
            int attemptIndex = 0;
            while (automaticReconnectActive &&
                   !automaticReconnectSuppressed)
            {
                float retryDelay = AutomaticReconnectDelays[
                    Math.Min(
                        attemptIndex,
                        AutomaticReconnectDelays.Length - 1
                    )
                ];
                connectionStatus = "Connection lost. Reconnecting in " +
                    retryDelay.ToString(
                        "0",
                        CultureInfo.InvariantCulture
                    ) + (retryDelay == 1f ? " second." : " seconds.");

                float remainingDelay = retryDelay;
                while (remainingDelay > 0f &&
                       automaticReconnectActive &&
                       !automaticReconnectSuppressed)
                {
                    remainingDelay -= Time.unscaledDeltaTime;
                    yield return null;
                }

                if (!automaticReconnectActive ||
                    automaticReconnectSuppressed)
                {
                    FinishAutomaticReconnect();
                    yield break;
                }

                isConnecting = true;
                connectionStatus = "Reconnecting...";
                ConnectionAttempt attempt = new ConnectionAttempt();
                yield return StartCoroutine(RunConnectionAttempt(
                    details,
                    true,
                    attempt
                ));
                isConnecting = false;

                if (attempt.Cancelled ||
                    !automaticReconnectActive ||
                    automaticReconnectSuppressed)
                {
                    FinishAutomaticReconnect();
                    yield break;
                }

                if (attempt.Successful)
                {
                    Archipelago archipelago = GetOrCreateArchipelago();
                    if (!archipelago.Connected)
                    {
                        attempt.Successful = false;
                        attempt.Retryable = true;
                        attempt.Error = string.IsNullOrWhiteSpace(
                                archipelago.LastError
                            )
                            ? "The Archipelago socket closed after reconnecting."
                            : archipelago.LastError;
                    }
                }

                if (attempt.Successful)
                {
                    automaticReconnectSuppressed = false;
                    connectionStatus = "Connected.";
                    FinishAutomaticReconnect();
                    Log.LogInfo(
                        "[RANDOMIZER] Reconnected to Archipelago."
                    );
                    yield break;
                }

                if (!attempt.Retryable)
                {
                    automaticReconnectSuppressed = true;
                    connectionStatus = string.IsNullOrWhiteSpace(attempt.Error)
                        ? "Automatic reconnect requires attention."
                        : attempt.Error;
                    connectionGuiDismissed = false;
                    reopenConnectionGuiRequested = true;
                    FinishAutomaticReconnect();
                    yield break;
                }

                if (!string.IsNullOrWhiteSpace(attempt.Error))
                {
                    Log.LogWarning(
                        "[RANDOMIZER] Automatic reconnect failed: " +
                        attempt.Error
                    );
                }
                attemptIndex++;
            }

            FinishAutomaticReconnect();
        }

        private IEnumerator RunConnectionAttempt(
            ConnectionDetails details,
            bool preserveState,
            ConnectionAttempt attempt
        )
        {
            Archipelago archipelago = null;
            Task<bool> connectionTask = null;
            try
            {
                archipelago = GetOrCreateArchipelago();
                connectionTask = Task.Run(() => archipelago.Connect(
                    details.Host,
                    details.Port,
                    details.Slot,
                    details.Password,
                    preserveState
                ));
            }
            catch (Exception ex)
            {
                attempt.Error = "Connection failed: " + ex.Message;
                Log.LogWarning("[RANDOMIZER] Archipelago connection failed: " + ex);
                yield break;
            }

            while (!connectionTask.IsCompleted)
            {
                yield return null;
            }

            if (connectionShutdownRequested ||
                (preserveState &&
                 (!automaticReconnectActive ||
                  automaticReconnectSuppressed)))
            {
                attempt.Cancelled = true;
                if (!connectionTask.IsFaulted &&
                    !connectionTask.IsCanceled &&
                    connectionTask.Result)
                {
                    archipelago.Disconnect();
                }
                yield break;
            }

            try
            {
                if (connectionTask.IsFaulted)
                {
                    throw connectionTask.Exception == null
                        ? new Exception("Unknown connection failure.")
                        : connectionTask.Exception.GetBaseException();
                }
                if (connectionTask.IsCanceled)
                {
                    throw new TaskCanceledException(connectionTask);
                }
                if (!connectionTask.Result)
                {
                    attempt.Retryable =
                        archipelago.LastConnectionFailureRetryable;
                    attempt.Error = string.IsNullOrWhiteSpace(
                            archipelago.LastError
                        )
                        ? "Connection failed. Check the host, port, slot and password."
                        : archipelago.LastError;
                    yield break;
                }
                if (!archipelago.CompleteConnectionSync())
                {
                    attempt.Retryable =
                        archipelago.LastConnectionFailureRetryable;
                    attempt.Error = string.IsNullOrWhiteSpace(
                            archipelago.LastError
                        )
                        ? "Connection validation failed."
                        : archipelago.LastError;
                    yield break;
                }

                attempt.Successful = true;
            }
            catch (Exception ex)
            {
                attempt.Error = "Connection failed: " + ex.Message;
                attempt.Retryable = true;
                Log.LogWarning(
                    "[RANDOMIZER] Archipelago connection failed: " + ex
                );
            }
        }

        private void FinishAutomaticReconnect()
        {
            automaticReconnectActive = false;
            automaticReconnectCoroutine = null;
            isConnecting = false;
        }

        static void DumpPatchState(Harmony h)
        {
            foreach (var m in h.GetPatchedMethods().ToList())
            {
                var info = Harmony.GetPatchInfo(m);
                if (info == null || info.Owners == null) continue;
                if (!info.Owners.Contains(PluginGuid)) continue;

                var pre = info.Prefixes?.Count ?? 0;
                var post = info.Postfixes?.Count ?? 0;
                var tr = info.Transpilers?.Count ?? 0;
                Log.LogInfo($"[Harmony] Patched: {m.DeclaringType?.FullName}.{m.Name}  (prefixes={pre}, postfixes={post}, transpilers={tr})");
            }

            if (!Harmony.HasAnyPatches(PluginGuid))
                Log.LogError("[Harmony] No patches registered for our ID!");
        }
    }
}

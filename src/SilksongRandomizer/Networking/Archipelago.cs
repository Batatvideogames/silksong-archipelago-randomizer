using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Helpers;
using Archipelago.MultiClient.Net.MessageLog.Messages;
using Archipelago.MultiClient.Net.Models;
using Archipelago.MultiClient.Net.Packets;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static SilksongRandomizer.SaveState;

namespace SilksongRandomizer
{
    public sealed partial class Archipelago
    {
        internal const string VersionHelpUrl =
            "https://github.com/Batatvideogames/silksong-archipelago-randomizer#i-got-an-error-saying-my-apworld-version-is-incompatible";
        internal const string VersionHelpSuffix =
            " More help can be found in the FAQ: " + VersionHelpUrl;
        public const string GoalLocationName = "Goal";
        public const string ActOneGoal = "act_1";
        public const string ActTwoGoal = "act_2";
        public const string ActThreeGoal = "act_3";
        public const string CursedEndingGoal = "cursed_ending";
        public const string FleaHuntGoal = "flea_hunt";
        public const string SpellingBeeGoal = "spelling_bee";
        public const int DefaultFleaHuntGoalCount = 20;
        public const int MinimumFleaHuntGoalCount = 1;
        public const int MaximumFleaHuntGoalCount = 30;
        public const string RosaryMultiplierVanilla = "x1";
        public const string RosaryMultiplierOneAndHalf = "x1_5";
        public const string RosaryMultiplierDouble = "x2";
        public const string RosaryMultiplierTriple = "x3";
        public const string RosaryMultiplierQuintuple = "x5";
        public const string RosaryMultiplierTenfold = "x10";
        public const string BellwayAccessBellBeastRequired =
            "bell_beast_required";
        public const string BellwayAccessRandomizedStations =
            "randomized_stations";
        public const string TrailsEndRequirementShakraStock =
            "shakra_stock";
        public const string TrailsEndRequirementOwnedMaps =
            "owned_maps";
        public const string StartingLocationVanilla = "vanilla";
        public const string StartingLocationBoneBottom = "bone_bottom";
        public const string StartingLocationBellhart = "bellhart";
        public const string StartingLocationSongclave = "songclave";
        public const string StartingLocationSlab = "slab";
        public const string StartingLocationWormways = "wormways";
        public const string StartingLocationPilgrimsRest = "pilgrims_rest";
        public const string StartingLocationDeepDocks = "deep_docks";
        public const string StartingLocationShellwood = "shellwood";
        public const string StartingLocationBlastedSteps = "blasted_steps";
        public const string DeathLinkCocoonVanilla = "vanilla";
        public const string DeathLinkCocoonless = "cocoonless";
        public const string DeathLinkCocoonProtected = "cocoon";
        public const string PriceModeVanilla = "vanilla";
        public const string PriceModeFree = "free";
        public const string PriceModeShuffle = "shuffle";
        public const string PriceModeCheap = "cheap";
        public const string PriceModeExpensive = "expensive";
        public static Archipelago Instance { get; private set; }
        public string EntranceLayoutJson { get; private set; } = "{}";
        public string ProgressionShuffleJson { get; private set; } = ProgressionShuffleState.EmptyAssignments;
        private ArchipelagoSession entranceSyncSession;
        private SaveState entranceSyncSave;
        private int entranceSyncCount = -1;
        private ArchipelagoSession warpSyncSession;
        private SaveState warpSyncSave;
        private string warpSyncValue;

        private ArchipelagoSession roomSyncSession;
        private SaveState roomSyncSave;
        private string roomSyncValue;
        private bool roomSyncActThree;
        private float nextRoomSync;


        public bool Connected => sessionReady && IsConnected();
        public string RoomSeed { get; private set; } = string.Empty;
        public string SlotName { get; private set; } = string.Empty;
        public int Team { get; private set; } = -1;
        public int Slot { get; private set; } = -1;
        public string WorldVersion { get; private set; } = string.Empty;
        public string Goal { get; private set; } = string.Empty;
        public string ContentScope { get; private set; } = string.Empty;
        public string SpellingBeePhrase { get; private set; } =
            string.Empty;
        public int FleaHuntGoalCount { get; private set; } =
            DefaultFleaHuntGoalCount;
        public string StartingLocation { get; private set; } =
            StartingLocationVanilla;
        public string StartingCrest { get; private set; } = string.Empty;
        public string GameMode { get; private set; } = SteelSoulSettings.Classic;
        public string[] SteelSoulSites { get; private set; } = Array.Empty<string>();
        public bool SplitDashAndSprint { get; private set; }
        public bool DirectionalClingGrip { get; private set; }
        public bool DirectionalClawline { get; private set; }
        public bool DirectionalSwiftStep { get; private set; }
        public bool SwiftStepFirstRight { get; private set; }
        public bool DirectionalLedgeGrab { get; private set; }

        public bool LedgegrabAbilityRando { get; private set; }
        public bool SwimAbilityRando { get; private set; }
        public string BindRandomization { get; private set; } = "vanilla";
        public bool ScuttlebraceLogic { get; private set; } = true;
        public bool StartWithMaps { get; private set; }
        public bool StartFullyMapped { get; private set; }
        public bool AutomaticCompass { get; private set; }
        public bool RandomizedBellMarkers { get; private set; }
        public bool RandomizedMelodyMarkers { get; private set; }
        public IReadOnlyDictionary<string, string>
            RandomizedItemMarkerLocations { get; private set; } =
                new ReadOnlyDictionary<string, string>(
                    new Dictionary<string, string>(
                        StringComparer.OrdinalIgnoreCase
                    )
                );
        public int SilkAndSoulPoints { get; private set; } = 17;
        public int VogAreaHintCount { get; private set; }
        public IReadOnlyList<VogAreaHint> VogAreaHints { get; private set; } = Array.Empty<VogAreaHint>();
        public string BellwayAccess { get; private set; } =
            BellwayAccessBellBeastRequired;
        public string TrailsEndRequirement { get; private set; } =
            TrailsEndRequirementShakraStock;
        public string EnemyRosaryMultiplier { get; private set; } =
            RosaryMultiplierVanilla;
        public string EnemyShardMultiplier { get; private set; } =
            RosaryMultiplierVanilla;
        public string NormalShopPrices { get; private set; } =
            PriceModeVanilla;
        public string BellwayPrices { get; private set; } =
            PriceModeVanilla;
        public string VentricaPrices { get; private set; } = PriceModeVanilla;
        public string BenchPrices { get; private set; } = PriceModeVanilla;
        public string MiscellaneousPrices { get; private set; } = PriceModeVanilla;
        public string MapPrices { get; private set; } = PriceModeVanilla;
        public string PinPrices { get; private set; } = PriceModeVanilla;
        public string UpgradePrices { get; private set; } =
            PriceModeVanilla;
        public string DonationPrices { get; private set; } =
            PriceModeVanilla;
        public string VogHintPrices { get; private set; } =
            PriceModeVanilla;
        public IReadOnlyDictionary<string, int> PurchasePrices
        {
            get;
            private set;
        } = new ReadOnlyDictionary<string, int>(
            new Dictionary<string, int>(StringComparer.Ordinal)
        );
        public bool TrapDisguises { get; private set; }
        public bool DivingBellKeyRandomization { get; private set; }
        public bool FasterDialogue { get; private set; }
        public bool FasterSilkheartAnimation { get; private set; }
        public string BossSoulsJson { get; private set; } = "[]";
        public string NpcSoulsJson { get; private set; } = "[]";
        public string EnemySoulsJson { get; private set; } = "[]";
        public bool AlphabetMode { get; private set; }
        public IReadOnlyDictionary<string, ItemFlags>
            CrestSlotItemFlags { get; private set; } =
                new ReadOnlyDictionary<string, ItemFlags>(
                    new Dictionary<string, ItemFlags>(
                        StringComparer.OrdinalIgnoreCase
                    )
                );
        public bool DeathLink { get; private set; }
        public bool KnockbackLink { get; private set; }
        public bool SilkLink { get; private set; }
        public bool RosaryLink { get; private set; }
        public bool ShellShardLink { get; private set; }
        public bool IndividualRelicTurnIns { get; private set; }
        public string MapLogicPayloadJson { get; private set; } =
            string.Empty;
        public RandomizationMode QuillRandomization { get; private set; } = RandomizationMode.Anywhere;
        public RandomizationMode CompassRandomization { get; private set; } = RandomizationMode.Anywhere;
        public RandomizationMode SkillRandomization { get; private set; } = RandomizationMode.Anywhere;
        public RandomizationMode ToolRandomization { get; private set; } = RandomizationMode.Anywhere;
        public RandomizationMode SilkSkillRandomization { get; private set; } = RandomizationMode.Anywhere;
        public RandomizationMode CrestRandomization { get; private set; } = RandomizationMode.Anywhere;
        public RandomizationMode EvaRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode SoulRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode OldHeartRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode EverbloomRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode MementoRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode FarsightRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode BellhomeRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode CogheartPieceRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode QuestCollectibleRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode MateriumRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode TwistedBudRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode FleaRandomization { get; private set; } = RandomizationMode.Anywhere;
        public RandomizationMode CrestSlotRandomization { get; private set; } = RandomizationMode.Anywhere;
        public RandomizationMode MaskShardRandomization { get; private set; } = RandomizationMode.Anywhere;
        public RandomizationMode SpoolFragmentRandomization { get; private set; } = RandomizationMode.Anywhere;
        public RandomizationMode SilkHeartRandomization { get; private set; } = RandomizationMode.Anywhere;
        public RandomizationMode BellwayRandomization { get; private set; } = RandomizationMode.Anywhere;
        public RandomizationMode VentricaRandomization { get; private set; } = RandomizationMode.Anywhere;
        public RandomizationMode MapRandomization { get; private set; } = RandomizationMode.Anywhere;
        public RandomizationMode NeedleUpgradeRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode PaleOilRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode MelodyRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode PinRandomization { get; private set; } = RandomizationMode.Anywhere;
        public RandomizationMode RelicRandomization { get; private set; } = RandomizationMode.Anywhere;
        public RandomizationMode CraftingKitRandomization { get; private set; } = RandomizationMode.Anywhere;
        public RandomizationMode MinorPickupRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode LoreTabletRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode SimpleKeyRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode MemoryLocketRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode CraftmetalRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode MossberryRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode PollipHeartRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode SilkeaterRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode MajorKeyRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode ToolPouchRandomization { get; private set; } = RandomizationMode.Vanilla;
        public RandomizationMode BossSanity { get; private set; } = RandomizationMode.Anywhere;
        public RandomizationMode JournalRandomization { get; private set; } = RandomizationMode.Vanilla;
        public bool FishSanity { get; private set; }
        public RandomizationMode BellShrineSanity { get; private set; } = RandomizationMode.Anywhere;
        public RandomizationMode QuestSanity { get; private set; } = RandomizationMode.Anywhere;
        public string LastError { get; private set; } = string.Empty;
        public bool LastConnectionFailureRetryable { get; private set; } = true;

        public event Action<string> OnItemReceived;
        public event Action<string, ItemFlags> OnItemSent;
        public event Action<string, string, string, ItemFlags> OnItemSentDetailed;
        public event Action<string> ConnectionStatusChanged;

        private readonly object stateLock = new object();
        private readonly string configuredGameName;
        private readonly HashSet<string> unlockedItems = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> receivedItems = new List<string>();
        private readonly HashSet<string> unlockedLocationNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<long> unlockedLocationIds = new HashSet<long>();
        private readonly HashSet<string> pendingLocationNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> roomLocationNames =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Task<HintData>> pendingHints =
            new Dictionary<string, Task<HintData>>(StringComparer.OrdinalIgnoreCase);
        private readonly Queue<HintData[]> trackedHintUpdates =
            new Queue<HintData[]>();

        private HintScoutChannel hintScoutChannel =
            new HintScoutChannel();
        private const int HintScoutTimeoutMilliseconds = 10000;
        private const int SlotDataTimeoutMilliseconds = 60000;
        private const int MaximumLogicPayloadBytes = 8 * 1024 * 1024;
        private const string LogicPayloadFormat = "gzip_base64_v1";
        private const int DisconnectWaitMilliseconds = 3000;

        private readonly object connectionLock = new object();
        private readonly SemaphoreSlim connectionAttemptGate =
            new SemaphoreSlim(1, 1);
        private ArchipelagoSession session;
        private ReceivedItemsHelper.ItemReceivedHandler
            itemReceivedHandler;
        private MessageLogHelper.MessageReceivedHandler
            messageReceivedHandler;
        private LocationCheckHelper.CheckedLocationsUpdatedHandler
            checkedLocationsUpdatedHandler;
        private ArchipelagoSocketHelperDelagates.SocketClosedHandler
            socketClosedHandler;
        private ArchipelagoSocketHelperDelagates.ErrorReceivedHandler
            socketErrorHandler;
        private Task pendingDisconnectTask;
        private int lastQueuedItemIndex;
        private SaveState queuedForSaveState;
        private bool goalStatusPending;
        private volatile bool sessionReady;
        private int receivedItemsRefreshRequested;
        private int checkedLocationsRefreshRequested;
        private int linkResetRequested;

        public Archipelago(string gameName = "Hollow Knight: Silksong")
        {
            configuredGameName = string.IsNullOrWhiteSpace(gameName) ? "Hollow Knight: Silksong" : gameName;
            Instance = this;
        }

        public bool Connect(
            string ip,
            int port,
            string slot,
            string pass,
            bool preserveState = false
        )
        {
            if (string.IsNullOrWhiteSpace(ip) || string.IsNullOrWhiteSpace(slot))
            {
                LastError = "Host and slot are required.";
                LastConnectionFailureRetryable = false;
                return false;
            }

            connectionAttemptGate.Wait();
            try
            {
                return ConnectSingleAttempt(
                    ip,
                    port,
                    slot,
                    pass,
                    preserveState
                );
            }
            finally
            {
                connectionAttemptGate.Release();
            }
        }

        private bool ConnectSingleAttempt(
            string ip,
            int port,
            string slot,
            string pass,
            bool preserveState
        )
        {
            Disconnect();
            WaitForPendingDisconnect();
            if (preserveState)
            {
                ResetConnectionTransientState();
            }
            else
            {
                ClearState();
            }
            LastError = string.Empty;
            LastConnectionFailureRetryable = true;

            try
            {
                ArchipelagoSession connectedSession =
                    ArchipelagoSessionFactory.CreateSession(ip, port);
                ReceivedItemsHelper.ItemReceivedHandler
                    connectedItemReceivedHandler = helper =>
                        HandleItemReceived(connectedSession, helper);
                MessageLogHelper.MessageReceivedHandler
                    connectedMessageReceivedHandler = message =>
                        HandleMessageReceived(connectedSession, message);
                LocationCheckHelper.CheckedLocationsUpdatedHandler
                    connectedCheckedLocationsUpdatedHandler = locations =>
                        OnCheckedLocationsUpdated(
                            connectedSession,
                            locations
                        );
                ArchipelagoSocketHelperDelagates.SocketClosedHandler
                    closedHandler = reason =>
                        OnSocketClosed(connectedSession, reason);
                ArchipelagoSocketHelperDelagates.ErrorReceivedHandler
                    errorHandler = (exception, message) =>
                        OnSocketError(connectedSession, exception, message);
                lock (connectionLock)
                {
                    session = connectedSession;
                    itemReceivedHandler = connectedItemReceivedHandler;
                    messageReceivedHandler = connectedMessageReceivedHandler;
                    checkedLocationsUpdatedHandler =
                        connectedCheckedLocationsUpdatedHandler;
                    socketClosedHandler = closedHandler;
                    socketErrorHandler = errorHandler;
                }

                connectedSession.Items.ItemReceived +=
                    connectedItemReceivedHandler;
                connectedSession.MessageLog.OnMessageReceived +=
                    connectedMessageReceivedHandler;
                connectedSession.Locations.CheckedLocationsUpdated +=
                    connectedCheckedLocationsUpdatedHandler;
                connectedSession.Socket.SocketClosed += closedHandler;
                connectedSession.Socket.ErrorReceived += errorHandler;

                LoginResult result = connectedSession.TryConnectAndLogin(
                    configuredGameName,
                    slot,
                    ItemsHandlingFlags.AllItems,
                    new Version(0, 6, 0),
                    Array.Empty<string>(),
                    null,
                    pass,
                    false
                );

                if (result == null || !result.Successful)
                {
                    LoginFailure failure = result as LoginFailure;
                    LastError = failure != null && failure.Errors != null && failure.Errors.Length > 0
                        ? string.Join("; ", failure.Errors)
                        : "The Archipelago server rejected the login.";
                    LastConnectionFailureRetryable =
                        !IsDeterministicLoginFailure(
                            failure,
                            preserveState
                        );
                    Disconnect();
                    return false;
                }

                LoginSuccessful successful = result as LoginSuccessful;
                successful = GetSlotDataAfterLogin(
                    connectedSession,
                    successful
                );
                RoomSeed = connectedSession.RoomState == null
                    ? string.Empty
                    : connectedSession.RoomState.Seed ?? string.Empty;
                SlotName = connectedSession.Players.ActivePlayer == null ||
                           string.IsNullOrWhiteSpace(
                               connectedSession.Players.ActivePlayer.Name
                           )
                    ? slot
                    : connectedSession.Players.ActivePlayer.Name;
                Team = successful == null
                    ? connectedSession.ConnectionInfo.Team
                    : successful.Team;
                Slot = successful == null
                    ? connectedSession.ConnectionInfo.Slot
                    : successful.Slot;
                WorldVersion = GetWorldVersion(successful);

                if (!IsSupportedWorldVersion(WorldVersion))
                {
                    string incompatible = GetWorldVersionMismatchMessage(WorldVersion);
                    Disconnect();
                    LastError = incompatible;
                    LastConnectionFailureRetryable = false;
                    ReportStatus(incompatible);
                    return false;
                }

                string goal = GetGoal(successful);
                if (!IsSupportedGoal(goal))
                {
                    string incompatible = "APWorld goal '" +
                        (string.IsNullOrWhiteSpace(goal) ? "missing" : goal) +
                        "' is invalid. Expected '" + ActOneGoal +
                        "', '" + ActTwoGoal + "', '" + ActThreeGoal +
                        "', '" + CursedEndingGoal + "' or '" +
                        FleaHuntGoal + "' or '" +
                        SpellingBeeGoal + "'.";
                    Disconnect();
                    LastError = incompatible;
                    LastConnectionFailureRetryable = false;
                    ReportStatus(incompatible);
                    return false;
                }

                string startingCrest = GetStartingCrest(successful);
                if (!CrestNames.IsSupportedStartingCrestKey(startingCrest))
                {
                    string incompatible = "APWorld starting crest '" +
                        (string.IsNullOrWhiteSpace(startingCrest) ? "missing" : startingCrest) +
                        "' is invalid; expected one of: " +
                        string.Join(", ", CrestNames.SupportedStartingCrestKeys) + ".";
                    Disconnect();
                    LastError = incompatible;
                    LastConnectionFailureRetryable = false;
                    ReportStatus(incompatible);
                    return false;
                }

                string startingLocation = GetStartingLocation(successful);
                if (!IsSupportedStartingLocation(startingLocation))
                {
                    string incompatible = "APWorld starting location '" +
                        (string.IsNullOrWhiteSpace(startingLocation)
                            ? "missing"
                            : startingLocation) +
                        "' is invalid; expected '" +
                        "vanilla', 'bone_bottom', 'bellhart', 'songclave' or 'slab'.";
                    Disconnect();
                    LastError = incompatible;
                    LastConnectionFailureRetryable = false;
                    ReportStatus(incompatible);
                    return false;
                }

                Goal = goal;
                ContentScope = GetContentScope(successful, goal);
                SpellingBeePhrase =
                    GetSpellingBeePhrase(successful, goal);
                if (string.Equals(
                        goal,
                        SpellingBeeGoal,
                        StringComparison.Ordinal
                    ) &&
                    !SilksongRandomizer.AlphabetMode.SpellingBeeGoal
                        .IsValidPhrase(
                        SpellingBeePhrase
                    ))
                {
                    string incompatible =
                        "APWorld spelling_bee_phrase is invalid.";
                    Disconnect();
                    LastError = incompatible;
                    LastConnectionFailureRetryable = false;
                    ReportStatus(incompatible);
                    return false;
                }
                FleaHuntGoalCount = GetIntegerSlotData(
                    successful,
                    "flea_hunt_count",
                    MinimumFleaHuntGoalCount,
                    MaximumFleaHuntGoalCount
                );
                StartingLocation = startingLocation;
                StartingCrest = startingCrest;
                GameMode = successful.SlotData.ContainsKey("game_mode")
                    ? GetRequiredStringSlotData(successful, "game_mode") : SteelSoulSettings.Classic;
                SteelSoulSites = GetOptionalArraySlotData(successful, "steel_soul_sites").ToObject<string[]>();
                SteelSoulSettings.Validate(GameMode, SteelSoulSites);
                SplitDashAndSprint = GetBooleanSlotData(
                    successful,
                    "split_dash_and_sprint"
                );
                DirectionalClingGrip = GetBooleanSlotData(successful, "directional_cling_grip");
                DirectionalClawline = GetBooleanSlotData(successful, "directional_clawline");
                DirectionalSwiftStep = GetBooleanSlotData(successful, "directional_swift_step");
                SwiftStepFirstRight = GetBooleanSlotData(successful, "swift_step_first_right");
                DirectionalLedgeGrab = GetBooleanSlotData(successful, "directional_ledge_grab");
                LedgegrabAbilityRando = GetBooleanSlotData(
                    successful,
                    "ledgegrab_ability_rando"
                );
                SwimAbilityRando = GetBooleanSlotData(
                    successful,
                    "swim_ability_rando"
                );
                BindRandomization = GetRequiredStringSlotData(successful, "bind_randomization");
                if (BindRandomization != "vanilla" && BindRandomization != "shared" && BindRandomization != "per_crest")
                    throw new InvalidOperationException("Unsupported Bind Randomization setting.");
                ScuttlebraceLogic = GetIntegerSlotData(successful, "scuttlebrace_logic", 0, 4) > 0;
                StartWithMaps = GetBooleanSlotData(
                    successful,
                    "start_with_maps"
                );
                StartFullyMapped = GetBooleanSlotData(
                    successful,
                    "start_fully_mapped"
                );
                AutomaticCompass = GetBooleanSlotData(
                    successful,
                    "automatic_compass"
                );
                RandomizedBellMarkers = GetBooleanSlotData(
                    successful,
                    "randomized_bell_markers"
                );
                RandomizedMelodyMarkers = GetBooleanSlotData(
                    successful,
                    "randomized_melody_markers"
                );
                RandomizedItemMarkerLocations =
                    GetRandomizedItemMarkerLocations(successful);
                JObject vogPlan = GetRequiredObjectSlotData(successful, "vog_hints");
                VogAreaHints = GetVogAreaHints(vogPlan);
                VogAreaHintCount = GetVogHintPlanInteger(successful, "area_count", 0, 30);
                if (VogAreaHintCount > VogAreaHints.Count)
                {
                    throw new FormatException("Vog area count exceeds the available areas.");
                }
                SilkAndSoulPoints = goal == "act_3"
                    ? Math.Min(25, GetIntegerSlotData(successful, "silk_and_soul_points", 0, int.MaxValue))
                    : 17;
                BellwayAccess = GetBellwayAccess(successful);
                TrailsEndRequirement =
                    GetTrailsEndRequirement(successful);
                EnemyRosaryMultiplier =
                    GetEnemyRosaryMultiplier(successful);
                EnemyShardMultiplier =
                    GetEnemyShardMultiplier(successful);
                NormalShopPrices = GetPurchasePriceMode(
                    successful,
                    "normal_shop_prices"
                );
                BellwayPrices = GetPurchasePriceMode(
                    successful,
                    "bellway_prices"
                );
                VentricaPrices = GetPurchasePriceMode(successful, "ventrica_prices");
                BenchPrices = GetPurchasePriceMode(successful, "bench_prices");
                MiscellaneousPrices = GetPurchasePriceMode(successful, "miscellaneous_prices");
                MapPrices = GetPurchasePriceMode(
                    successful,
                    "map_prices"
                );
                PinPrices = GetPurchasePriceMode(
                    successful,
                    "pin_prices"
                );
                UpgradePrices = GetPurchasePriceMode(
                    successful,
                    "upgrade_prices"
                );
                DonationPrices = GetPurchasePriceMode(
                    successful,
                    "donation_prices"
                );
                VogHintPrices = GetPurchasePriceMode(
                    successful,
                    "vog_hint_prices"
                );
                PurchasePrices = GetPurchasePrices(successful);
                TrapDisguises = GetBooleanSlotData(successful, "trap_disguises");
                DivingBellKeyRandomization = GetBooleanSlotData(successful, "diving_bell_key_randomization");
                FasterDialogue = GetBooleanSlotData(
                    successful,
                    "faster_dialogue"
                );
                FasterSilkheartAnimation =
                    GetFasterSilkheartAnimation(successful);
                if (successful.SlotData.ContainsKey("boss_souls") &&
                    GetBooleanSlotData(successful, "boss_souls") &&
                    !successful.SlotData.ContainsKey("boss_soul_bosses"))
                    throw new FormatException("Boss Souls configuration is missing. Use the matching APWorld.");
                BossSoulsJson = BossSoulState.NormalizeConfiguration(
                    successful.SlotData.TryGetValue("boss_soul_bosses", out object soulData)
                        ? Newtonsoft.Json.JsonConvert.SerializeObject(soulData) : "[]");
                bool npcSoulsEnabled = successful.SlotData.ContainsKey("npc_souls") && GetBooleanSlotData(successful, "npc_souls");
                if (npcSoulsEnabled && !successful.SlotData.ContainsKey("npc_soul_npcs"))
                    throw new FormatException("NPC Souls configuration is missing. Use the matching APWorld.");
                NpcSoulsJson = NpcSoulState.NormalizeConfiguration(
                    successful.SlotData.TryGetValue("npc_soul_npcs", out object npcSoulData)
                        ? Newtonsoft.Json.JsonConvert.SerializeObject(npcSoulData) : "[]");
                if (!npcSoulsEnabled && NpcSoulsJson != "[]")
                    throw new FormatException("NPC Souls setting does not match its enabled NPCs.");
                bool enemySoulsEnabled = successful.SlotData.ContainsKey("enemy_souls") && GetBooleanSlotData(successful, "enemy_souls");
                if (enemySoulsEnabled && !successful.SlotData.ContainsKey("enemy_soul_species"))
                    throw new FormatException("Enemy Souls configuration is missing. Use the matching APWorld.");
                EnemySoulsJson = EnemySoulState.NormalizeConfiguration(
                    successful.SlotData.TryGetValue("enemy_soul_species", out object enemySoulData)
                        ? Newtonsoft.Json.JsonConvert.SerializeObject(enemySoulData) : "[]");
                if (!enemySoulsEnabled && EnemySoulsJson != "[]")
                    throw new FormatException("Enemy Souls setting does not match its enabled species.");
                AlphabetMode = GetBooleanSlotData(
                    successful,
                    "alphabet_mode"
                );
                CrestSlotItemFlags =
                    GetCrestSlotItemFlags(successful);
                DeathLink = successful.SlotData.ContainsKey("death_link") &&
                    GetBooleanSlotData(successful, "death_link");
                KnockbackLink = successful.SlotData.ContainsKey("knockback_link") &&
                    GetBooleanSlotData(successful, "knockback_link");
                SilkLink = GetBooleanSlotData(
                    successful,
                    "silk_link"
                );
                RosaryLink = GetBooleanSlotData(
                    successful,
                    "rosary_link"
                );
                ShellShardLink = GetBooleanSlotData(
                    successful,
                    "shell_shard_link"
                );
                IndividualRelicTurnIns = GetBooleanSlotData(
                    successful,
                    "individual_relic_turn_ins"
                );
                QuillRandomization = GetRandomizationModeSlotData(successful, "quill_randomization");
                CompassRandomization = GetRandomizationModeSlotData(successful, "compass_randomization");
                SkillRandomization = GetRandomizationModeSlotData(
                    successful, "skill_randomization");
                ToolRandomization = GetRandomizationModeSlotData(
                    successful, "tool_randomization");
                SilkSkillRandomization = GetRandomizationModeSlotData(
                    successful, "silk_skill_randomization");
                CrestRandomization = GetRandomizationModeSlotData(
                    successful, "crest_randomization");
                EvaRandomization = GetRandomizationModeSlotData(
                    successful, "eva_randomization");
                SoulRandomization = GetRandomizationModeSlotData(successful, "soul_randomization");
                OldHeartRandomization = GetRandomizationModeSlotData(successful, "old_heart_randomization");
                EverbloomRandomization = GetRandomizationModeSlotData(successful, "everbloom_randomization");
                MementoRandomization = GetRandomizationModeSlotData(successful, "memento_randomization");
                FarsightRandomization = GetRandomizationModeSlotData(successful, "farsight_randomization");
                BellhomeRandomization = GetRandomizationModeSlotData(successful, "bellhome_randomization");
                CogheartPieceRandomization = GetRandomizationModeSlotData(successful, "cogheart_piece_randomization");
                QuestCollectibleRandomization = GetRandomizationModeSlotData(successful, "quest_collectible_randomization");
                MateriumRandomization = GetRandomizationModeSlotData(successful, "materium_randomization");
                TwistedBudRandomization = GetRandomizationModeSlotData(successful, "twisted_bud_randomization");
                FleaRandomization = GetRandomizationModeSlotData(
                    successful, "flea_randomization");
                CrestSlotRandomization = GetRandomizationModeSlotData(
                    successful, "crest_slot_randomization");
                MaskShardRandomization = GetRandomizationModeSlotData(
                    successful, "mask_shard_randomization");
                SpoolFragmentRandomization = GetRandomizationModeSlotData(
                    successful, "spool_fragment_randomization");
                SilkHeartRandomization = GetRandomizationModeSlotData(
                    successful, "silk_heart_randomization");
                BellwayRandomization = GetRandomizationModeSlotData(
                    successful, "bellway_randomization");
                VentricaRandomization = GetRandomizationModeSlotData(
                    successful, "ventrica_randomization");
                MapRandomization = GetRandomizationModeSlotData(
                    successful, "map_randomization");
                NeedleUpgradeRandomization = GetRandomizationModeSlotData(
                    successful, "needle_upgrade_randomization");
                PaleOilRandomization = GetRandomizationModeSlotData(
                    successful, "pale_oil_randomization");
                MelodyRandomization = GetRandomizationModeSlotData(
                    successful, "melody_randomization");
                PinRandomization = GetRandomizationModeSlotData(
                    successful, "pin_randomization");
                RelicRandomization = GetRandomizationModeSlotData(
                    successful, "relic_randomization");
                CraftingKitRandomization = GetRandomizationModeSlotData(
                    successful, "crafting_kit_randomization");
                MinorPickupRandomization = GetRandomizationModeSlotData(
                    successful, "minor_pickup_randomization");
                LoreTabletRandomization = GetRandomizationModeSlotData(
                    successful, "lore_tablet_randomization");
                SimpleKeyRandomization = GetRandomizationModeSlotData(
                    successful, "simple_key_randomization");
                MemoryLocketRandomization = GetRandomizationModeSlotData(
                    successful, "memory_locket_randomization");
                CraftmetalRandomization = GetRandomizationModeSlotData(
                    successful, "craftmetal_randomization");
                MossberryRandomization = GetRandomizationModeSlotData(
                    successful, "mossberry_randomization");
                PollipHeartRandomization = GetRandomizationModeSlotData(
                    successful, "pollip_heart_randomization");
                SilkeaterRandomization = GetRandomizationModeSlotData(
                    successful, "silkeater_randomization");
                MajorKeyRandomization = GetRandomizationModeSlotData(
                    successful, "major_key_randomization");
                ToolPouchRandomization = GetRandomizationModeSlotData(
                    successful, "tool_pouch_randomization");
                BossSanity = GetRandomizationModeSlotData(
                    successful, "boss_sanity");
                JournalRandomization = GetRandomizationModeSlotData(successful, "journal_randomization");
                FishSanity = successful.SlotData.ContainsKey("fish_sanity") && GetBooleanSlotData(successful, "fish_sanity");
                BellShrineSanity = GetRandomizationModeSlotData(
                    successful, "bell_shrine_sanity");
                QuestSanity = GetRandomizationModeSlotData(
                    successful,
                    "wish_sanity"
                );
                string entranceMode = successful.SlotData.ContainsKey("entrance_randomization")
                    ? GetRequiredStringSlotData(successful, "entrance_randomization") : "off";
                if (entranceMode != "off" && entranceMode != "coupled")
                    throw new FormatException("Unsupported entrance randomization mode.");
                EntranceLayoutJson = entranceMode == "off" ? "{}" :
                    EntranceRandomization.NormalizeLayout(GetRequiredObjectSlotData(successful, "entrance_layout"));
                ProgressionShuffleJson = ProgressionShuffleState.NormalizeConfiguration(
                    successful.SlotData.ContainsKey("progression_shuffle")
                        ? GetRequiredObjectSlotData(successful, "progression_shuffle").ToString()
                        : ProgressionShuffleState.EmptyAssignments);
                MapLogicPayloadJson =
                    GetMapLogicPayloadJson(successful);
                if (SaveState.Instance != null && SaveState.Instance.IsRoomBound &&
                    !SaveState.Instance.MatchesRoom(this))
                {
                    string mismatch = SaveState.Instance.GetRoomMismatchMessage(this);
                    Disconnect();
                    LastError = mismatch;
                    LastConnectionFailureRetryable = false;
                    ReportStatus(mismatch);
                    return false;
                }

                CaptureRoomLocations(connectedSession);
                RequestReceivedItemsRefresh();
                RefreshCheckedLocations(connectedSession);
                return true;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                Disconnect();
                ReportStatus("Connection failed: " + ex.Message);
                return false;
            }
        }

        public void Disconnect()
        {
            ArchipelagoSession oldSession;
            bool wasSessionReady;
            ReceivedItemsHelper.ItemReceivedHandler
                oldItemReceivedHandler;
            MessageLogHelper.MessageReceivedHandler
                oldMessageReceivedHandler;
            LocationCheckHelper.CheckedLocationsUpdatedHandler
                oldCheckedLocationsUpdatedHandler;
            ArchipelagoSocketHelperDelagates.SocketClosedHandler
                oldClosedHandler;
            ArchipelagoSocketHelperDelagates.ErrorReceivedHandler
                oldErrorHandler;
            lock (connectionLock)
            {
                wasSessionReady = sessionReady;
                sessionReady = false;
                oldSession = session;
                session = null;
                oldItemReceivedHandler = itemReceivedHandler;
                itemReceivedHandler = null;
                oldMessageReceivedHandler = messageReceivedHandler;
                messageReceivedHandler = null;
                oldCheckedLocationsUpdatedHandler =
                    checkedLocationsUpdatedHandler;
                checkedLocationsUpdatedHandler = null;
                oldClosedHandler = socketClosedHandler;
                socketClosedHandler = null;
                oldErrorHandler = socketErrorHandler;
                socketErrorHandler = null;
            }
            Interlocked.Exchange(ref receivedItemsRefreshRequested, 0);
            Interlocked.Exchange(ref checkedLocationsRefreshRequested, 0);

            Interlocked.Exchange(ref linkResetRequested, 1);

            if (wasSessionReady)
            {
                RandomizerPlugin.Instance?.RequestDisconnectSave();
            }

            if (oldSession == null)
            {
                return;
            }

            try
            {
                if (oldItemReceivedHandler != null)
                {
                    oldSession.Items.ItemReceived -= oldItemReceivedHandler;
                }
            }
            catch
            {
            }

            try
            {
                if (oldMessageReceivedHandler != null)
                {
                    oldSession.MessageLog.OnMessageReceived -=
                        oldMessageReceivedHandler;
                }
            }
            catch
            {
            }

            try
            {
                if (oldCheckedLocationsUpdatedHandler != null)
                {
                    oldSession.Locations.CheckedLocationsUpdated -=
                        oldCheckedLocationsUpdatedHandler;
                }
            }
            catch
            {
            }

            try
            {
                if (oldClosedHandler != null)
                {
                    oldSession.Socket.SocketClosed -= oldClosedHandler;
                }
                if (oldErrorHandler != null)
                {
                    oldSession.Socket.ErrorReceived -= oldErrorHandler;
                }
            }
            catch
            {
            }

            try
            {
                if (oldSession.Socket != null && oldSession.Socket.Connected)
                {
                    Task disconnectTask = oldSession.Socket.DisconnectAsync();
                    TrackPendingDisconnect(disconnectTask);
                }
            }
            catch (Exception ex)
            {
                RandomizerPlugin.Log?.LogWarning(
                    "[RANDOMIZER] Archipelago disconnect failed: " +
                    ex.GetBaseException().Message
                );
            }
        }

        internal void ProcessPendingLinkReset()
        {
            if (Interlocked.Exchange(ref linkResetRequested, 0) == 0)
            {
                return;
            }

            DeathLinkManager.Reset(disconnecting: true);
            SilkLinkManager.Reset();
            KnockbackLinkManager.Reset(disconnecting: true);
            CurrencyLinkManager.Reset();
            Patches.VogHintManager.Reset();
        }

        private void TrackPendingDisconnect(Task disconnectTask)
        {
            if (disconnectTask == null)
            {
                return;
            }

            lock (connectionLock)
            {
                if (pendingDisconnectTask == null ||
                    pendingDisconnectTask.IsCompleted)
                {
                    pendingDisconnectTask = disconnectTask;
                }
                else
                {
                    pendingDisconnectTask = Task.WhenAll(
                        pendingDisconnectTask,
                        disconnectTask
                    );
                }
            }

            _ = ObserveDisconnectAsync(disconnectTask);
        }

        private void WaitForPendingDisconnect()
        {
            Task disconnectTask;
            lock (connectionLock)
            {
                disconnectTask = pendingDisconnectTask;
            }

            if (disconnectTask == null)
            {
                return;
            }

            try
            {
                if (!disconnectTask.Wait(DisconnectWaitMilliseconds))
                {
                    RandomizerPlugin.Log?.LogWarning(
                        "[RANDOMIZER] Previous Archipelago connection is " +
                        "still closing. Reconnect will continue."
                    );
                    return;
                }
            }
            catch (Exception ex)
            {
                RandomizerPlugin.Log?.LogWarning(
                    "[RANDOMIZER] Previous Archipelago connection did not " +
                    "close cleanly: " + ex.GetBaseException().Message
                );
            }

            lock (connectionLock)
            {
                if (ReferenceEquals(pendingDisconnectTask, disconnectTask))
                {
                    pendingDisconnectTask = null;
                }
            }
        }

        private static async Task ObserveDisconnectAsync(Task disconnectTask)
        {
            try
            {
                await disconnectTask.ConfigureAwait(false);
            }
            catch
            {
            }
        }

        private void HandleMessageReceived(
            ArchipelagoSession sourceSession,
            LogMessage message
        )
        {
            // Hints and !getitem also use ItemSendLogMessage
            // Only actual item sends go in the gameplay notifications
            if (!IsCurrentReadySession(sourceSession) || message == null ||
                message.GetType() != typeof(ItemSendLogMessage))
            {
                return;
            }

            ItemSendLogMessage itemSend = (ItemSendLogMessage)message;
            if (!itemSend.IsSenderTheActivePlayer ||
                itemSend.IsReceiverTheActivePlayer ||
                itemSend.Receiver == null ||
                itemSend.Item == null)
            {
                return;
            }

            string itemName = itemSend.Item.ItemName;
            if (string.IsNullOrWhiteSpace(itemName))
            {
                itemName = itemSend.Item.ItemDisplayName;
            }
            if (string.IsNullOrWhiteSpace(itemName))
            {
                itemName = "Item " + itemSend.Item.ItemId;
            }

            string recipientName = itemSend.Receiver.Alias;
            if (string.IsNullOrWhiteSpace(recipientName))
            {
                recipientName = itemSend.Receiver.Name;
            }
            if (string.IsNullOrWhiteSpace(recipientName))
            {
                recipientName = "Player " + itemSend.Receiver.Slot;
            }

            string text = "Sent " + itemName + " to " + recipientName;
            try
            {
                OnItemSentDetailed?.Invoke(
                    text,
                    itemName,
                    itemSend.Receiver.Game,
                    itemSend.Item.Flags
                );
            }
            catch
            {
            }
            try
            {
                OnItemSent?.Invoke(text, itemSend.Item.Flags);
            }
            catch
            {
            }
        }

        private string GetGameName()
        {
            if (session != null &&
                session.ConnectionInfo != null &&
                !string.IsNullOrWhiteSpace(session.ConnectionInfo.Game))
            {
                return session.ConnectionInfo.Game;
            }

            return configuredGameName;
        }

        private bool IsConnected()
        {
            return session != null &&
                   session.Socket != null &&
                   session.Socket.Connected;
        }

        private bool IsCurrentSession(
            ArchipelagoSession expectedSession
        )
        {
            lock (connectionLock)
            {
                return ReferenceEquals(session, expectedSession) &&
                       expectedSession != null &&
                       expectedSession.Socket != null &&
                       expectedSession.Socket.Connected;
            }
        }

        private bool IsCurrentReadySession(
            ArchipelagoSession expectedSession
        )
        {
            lock (connectionLock)
            {
                return ReferenceEquals(session, expectedSession) &&
                       sessionReady &&
                       expectedSession != null &&
                       expectedSession.Socket != null &&
                       expectedSession.Socket.Connected;
            }
        }

        private static bool IsDeterministicLoginFailure(
            LoginFailure failure,
            bool preserveState
        )
        {
            if (failure?.ErrorCodes == null)
            {
                return false;
            }

            foreach (ConnectionRefusedError error in failure.ErrorCodes)
            {
                switch (error)
                {
                    case ConnectionRefusedError.SlotAlreadyTaken:
                        return !preserveState;
                    case ConnectionRefusedError.InvalidSlot:
                    case ConnectionRefusedError.InvalidGame:
                    case ConnectionRefusedError.IncompatibleVersion:
                    case ConnectionRefusedError.InvalidPassword:
                    case ConnectionRefusedError.InvalidItemsHandling:
                        return true;
                }
            }

            return false;
        }

        private bool TryHandleUnexpectedDisconnect(
            ArchipelagoSession sourceSession,
            string status
        )
        {
            lock (connectionLock)
            {
                if (!ReferenceEquals(session, sourceSession) || !sessionReady)
                {
                    return false;
                }

                sessionReady = false;
                Interlocked.Exchange(ref linkResetRequested, 1);
                LastError = status;
                RandomizerPlugin plugin = RandomizerPlugin.Instance;
                plugin?.RequestDisconnectSave();
                plugin?.RequestAutomaticReconnect();
                ReportStatus(LastError);
                return true;
            }
        }

        private void OnSocketClosed(
            ArchipelagoSession sourceSession,
            string reason
        )
        {
            string status = string.IsNullOrWhiteSpace(reason)
                ? "Disconnected from Archipelago."
                : "Disconnected from Archipelago: " + reason;
            TryHandleUnexpectedDisconnect(sourceSession, status);
        }

        private void OnSocketError(
            ArchipelagoSession sourceSession,
            Exception exception,
            string message
        )
        {
            string detail = !string.IsNullOrWhiteSpace(message)
                ? message
                : exception == null
                    ? "Unknown socket error."
                    : exception.Message;
            string status = "Archipelago network error: " + detail;
            bool disconnected = sourceSession.Socket == null ||
                !sourceSession.Socket.Connected ||
                IsTerminalTransportException(exception);
            if (disconnected)
            {
                if (!TryHandleUnexpectedDisconnect(
                        sourceSession,
                        status
                    ))
                {
                    return;
                }
            }
            else
            {
                lock (connectionLock)
                {
                    if (!ReferenceEquals(session, sourceSession))
                    {
                        return;
                    }

                    LastError = status;
                    ReportStatus(LastError);
                }
            }

            if (exception != null)
            {
                RandomizerPlugin.Log?.LogError(
                    "[RANDOMIZER] Archipelago socket error: " + exception
                );
            }
        }

        private static bool IsTerminalTransportException(
            Exception exception
        )
        {
            if (exception == null)
            {
                return false;
            }

            Queue<Exception> pending = new Queue<Exception>();
            HashSet<Exception> visited = new HashSet<Exception>();
            pending.Enqueue(exception);
            while (pending.Count > 0)
            {
                Exception current = pending.Dequeue();
                if (current == null || !visited.Add(current))
                {
                    continue;
                }

                if (current is IOException ||
                    current is System.Net.WebSockets.WebSocketException ||
                    current is System.Net.Sockets.SocketException ||
                    current is global::Archipelago.MultiClient.Net.Exceptions.ArchipelagoSocketClosedException ||
                    current is TimeoutException ||
                    current is ObjectDisposedException)
                {
                    return true;
                }

                if (current is AggregateException aggregate)
                {
                    foreach (Exception inner in aggregate.InnerExceptions)
                    {
                        if (inner != null)
                        {
                            pending.Enqueue(inner);
                        }
                    }
                }

                if (current.InnerException != null)
                {
                    pending.Enqueue(current.InnerException);
                }
            }

            return false;
        }

        private void ReportStatus(string status)
        {
            Action<string> handler = ConnectionStatusChanged;
            if (handler == null)
            {
                return;
            }

            try
            {
                handler(status);
            }
            catch
            {
            }
        }

        private void ResetConnectionTransientState()
        {
            lock (stateLock)
            {
                pendingHints.Clear();
                trackedHintUpdates.Clear();
                hintScoutChannel = new HintScoutChannel();
            }
        }

        private void ClearState()
        {
            lock (stateLock)
            {
                unlockedItems.Clear();
                receivedItems.Clear();
                unlockedLocationNames.Clear();
                unlockedLocationIds.Clear();
                pendingLocationNames.Clear();
                roomLocationNames.Clear();
                pendingHints.Clear();
                trackedHintUpdates.Clear();
                hintScoutChannel = new HintScoutChannel();
                lastQueuedItemIndex = 0;
                queuedForSaveState = null;
            }

            RoomSeed = string.Empty;
            SlotName = string.Empty;
            Team = -1;
            Slot = -1;
            WorldVersion = string.Empty;
            Goal = string.Empty;
            ContentScope = string.Empty;
            SpellingBeePhrase = string.Empty;
            FleaHuntGoalCount = DefaultFleaHuntGoalCount;
            StartingLocation = StartingLocationVanilla;
            StartingCrest = string.Empty;
            SplitDashAndSprint = false;
            DirectionalClingGrip = false;
            DirectionalClawline = false;
            DirectionalSwiftStep = false;
            SwiftStepFirstRight = false;
            DirectionalLedgeGrab = false;

            LedgegrabAbilityRando = false;
            SwimAbilityRando = false;
            BindRandomization = "vanilla";
            ScuttlebraceLogic = true;
            StartWithMaps = false;
            StartFullyMapped = false;
            AutomaticCompass = false;
            RandomizedBellMarkers = false;
            RandomizedMelodyMarkers = false;
            RandomizedItemMarkerLocations =
                new ReadOnlyDictionary<string, string>(
                    new Dictionary<string, string>(
                        StringComparer.OrdinalIgnoreCase
                    )
                );
            VogAreaHintCount = 0;
            VogAreaHints = Array.Empty<VogAreaHint>();
            BellwayAccess = BellwayAccessBellBeastRequired;
            SilkAndSoulPoints = 17;
            TrailsEndRequirement = TrailsEndRequirementShakraStock;
            EnemyRosaryMultiplier = RosaryMultiplierVanilla;
            EnemyShardMultiplier = RosaryMultiplierVanilla;
            NormalShopPrices = PriceModeVanilla;
            BellwayPrices = PriceModeVanilla;
            VentricaPrices = PriceModeVanilla;
            BenchPrices = PriceModeVanilla;
            MiscellaneousPrices = PriceModeVanilla;
            MapPrices = PriceModeVanilla;
            PinPrices = PriceModeVanilla;
            UpgradePrices = PriceModeVanilla;
            DonationPrices = PriceModeVanilla;
            VogHintPrices = PriceModeVanilla;
            PurchasePrices = new ReadOnlyDictionary<string, int>(
                new Dictionary<string, int>(StringComparer.Ordinal)
            );
            TrapDisguises = false;
            DivingBellKeyRandomization = false;
            FasterDialogue = false;
            FasterSilkheartAnimation = false;
            BossSoulsJson = "[]";
            NpcSoulsJson = "[]";
            EnemySoulsJson = "[]";
            AlphabetMode = false;
            CrestSlotItemFlags =
                new ReadOnlyDictionary<string, ItemFlags>(
                    new Dictionary<string, ItemFlags>(
                        StringComparer.OrdinalIgnoreCase
                    )
                );
            DeathLink = false;
            KnockbackLink = false;
            SilkLink = false;
            RosaryLink = false;
            ShellShardLink = false;
            IndividualRelicTurnIns = false;
            MapLogicPayloadJson = string.Empty;
            QuillRandomization = RandomizationMode.Anywhere;
            CompassRandomization = RandomizationMode.Anywhere;
            SkillRandomization = RandomizationMode.Anywhere;
            ToolRandomization = RandomizationMode.Anywhere;
            SilkSkillRandomization = RandomizationMode.Anywhere;
            CrestRandomization = RandomizationMode.Anywhere;
            EvaRandomization = RandomizationMode.Vanilla;
            SoulRandomization = RandomizationMode.Vanilla;
            OldHeartRandomization = RandomizationMode.Vanilla;
            EverbloomRandomization = RandomizationMode.Vanilla;
            MementoRandomization = RandomizationMode.Vanilla;
            FarsightRandomization = RandomizationMode.Vanilla;
            BellhomeRandomization = RandomizationMode.Vanilla;
            CogheartPieceRandomization = RandomizationMode.Vanilla;
            QuestCollectibleRandomization = RandomizationMode.Vanilla;
            MateriumRandomization = RandomizationMode.Vanilla;
            TwistedBudRandomization = RandomizationMode.Vanilla;
            FleaRandomization = RandomizationMode.Anywhere;
            CrestSlotRandomization = RandomizationMode.Anywhere;
            MaskShardRandomization = RandomizationMode.Anywhere;
            SpoolFragmentRandomization = RandomizationMode.Anywhere;
            SilkHeartRandomization = RandomizationMode.Anywhere;
            BellwayRandomization = RandomizationMode.Anywhere;
            VentricaRandomization = RandomizationMode.Anywhere;
            MapRandomization = RandomizationMode.Anywhere;
            NeedleUpgradeRandomization = RandomizationMode.Vanilla;
            PaleOilRandomization = RandomizationMode.Vanilla;
            MelodyRandomization = RandomizationMode.Vanilla;
            PinRandomization = RandomizationMode.Anywhere;
            RelicRandomization = RandomizationMode.Anywhere;
            CraftingKitRandomization = RandomizationMode.Anywhere;
            MinorPickupRandomization = RandomizationMode.Vanilla;
            LoreTabletRandomization = RandomizationMode.Vanilla;
            SimpleKeyRandomization = RandomizationMode.Vanilla;
            PollipHeartRandomization = RandomizationMode.Vanilla;
            ToolPouchRandomization = RandomizationMode.Vanilla;
            BossSanity = RandomizationMode.Anywhere;
            JournalRandomization = RandomizationMode.Vanilla;
            FishSanity = false;
            BellShrineSanity = RandomizationMode.Anywhere;
            QuestSanity = RandomizationMode.Anywhere;
            goalStatusPending = false;
            sessionReady = false;
        }
    }
}

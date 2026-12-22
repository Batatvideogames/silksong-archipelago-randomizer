using Archipelago.MultiClient.Net.Enums;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml.Serialization;

namespace SilksongRandomizer
{
    [System.Serializable]
    public partial class SaveState
    {
        public const int CurrentSchemaVersion = 27;

        public string nativeSaveHash = string.Empty;

        public ProgressionShuffleState progressionShuffle = new ProgressionShuffleState();

        public string entranceLayoutJson = "{}";
        public HashSet<string> exploredEntrances = new HashSet<string>();

        internal static readonly string[] StartWithMapsItemNames =
        {
            "Map: Mosslands",
            "Map: The Marrow",
            "Map: Deep Docks",
            "Map: Far Fields",
            "Map: Wormways",
            "Map: Hunter's March",
            "Map: Greymoor",
            "Map: Bellhart",
            "Map: Shellwood",
            "Map: Blasted Steps",
            "Map: Sinner's Road",
            "Map: Mount Fay",
            "Map: Sands of Karak",
            "Map: Bilewater",
            "Map: Weavenest Atla",
            "Map: Grand Gate",
            "Map: Underworks",
            "Map: Choral Chambers",
            "Map: Whispering Vaults",
            "Map: Whiteward",
            "Map: Cogwork Core",
            "Map: Memorium",
            "Map: High Halls",
            "Map: The Slab",
            "Map: Putrified Ducts",
            "Map: The Cradle",
            "Map: The Abyss",
            "Map: Verdania",
        };

        private IEnumerable<string> StartingMapItemNames => StartWithMapsItemNames.Where(
            name => name != "Map: Verdania" || goal == Archipelago.ActThreeGoal);

        private static readonly HashSet<string> StartWithMapsItemNameSet =
            new HashSet<string>(
                StartWithMapsItemNames,
                StringComparer.OrdinalIgnoreCase
            );

        [System.Serializable]
        public class PurchasePriceData
        {
            public string key = string.Empty;
            public int price;

            public PurchasePriceData()
            {
            }

            public PurchasePriceData(string key, int price)
            {
                this.key = key ?? string.Empty;
                this.price = price;
            }
        }

        [System.Serializable]
        public class ItemMarkerLocationData
        {
            public string itemName = string.Empty;
            public string locationName = string.Empty;

            public ItemMarkerLocationData()
            {
            }

            public ItemMarkerLocationData(
                string itemName,
                string locationName
            )
            {
                this.itemName = itemName ?? string.Empty;
                this.locationName = locationName ?? string.Empty;
            }
        }

        [System.Serializable]
        public class CrestSlotItemFlagData
        {
            public string locationName = string.Empty;
            public int flags;

            public CrestSlotItemFlagData()
            {
            }

            public CrestSlotItemFlagData(
                string locationName,
                ItemFlags flags)
            {
                this.locationName = locationName ?? string.Empty;
                this.flags = (int)flags;
            }
        }

        public static SaveState Instance { get; set; }

        // This save is tied to one AP room, slot and goal
        [XmlIgnore]
        public int schemaVersion = CurrentSchemaVersion;
        [NonSerialized]
        [XmlIgnore]
        private bool schemaVersionWasDeserialized;
        [XmlElement("schemaVersion")]
        public int SerializedSchemaVersion
        {
            get
            {
                return schemaVersion;
            }
            set
            {
                schemaVersion = value;
                schemaVersionWasDeserialized = true;
            }
        }
        public string roomSeed = string.Empty;
        public string slotName = string.Empty;
        public int team = -1;
        public int slot = -1;
        public string worldVersion = string.Empty;
        public string goal = string.Empty;
        public string contentScope = string.Empty;
        public string spellingBeePhrase = string.Empty;
        public int fleaHuntGoalCount =
            Archipelago.DefaultFleaHuntGoalCount;
        public string startingLocation = string.Empty;
        public string gameMode = SteelSoulSettings.Classic;
        public string[] steelSoulSites = Array.Empty<string>();
        public bool startingLocationApplied;
        public string startingCrest = string.Empty;
        public bool slabCaptureCurrencyStored;
        public bool splitDashAndSprint;
        public bool directionalClingGrip;
        public bool directionalClawline;
        public bool directionalSwiftStep;
        public bool swiftStepFirstRight;
        public bool directionalLedgeGrab;

        public bool ledgegrabAbilityRando;
        public bool swimAbilityRando;
        public string bindRandomization = "vanilla";
        public bool randomizeNeedleUpgrades;
        public bool startWithMaps;
        public bool startFullyMapped;
        public bool automaticCompass;
        public bool randomizedBellMarkers;
        public bool randomizedMelodyMarkers;
        public List<ItemMarkerLocationData> randomizedItemMarkerLocations =
            new List<ItemMarkerLocationData>();
        [NonSerialized]
        [XmlIgnore]
        private Dictionary<string, string> randomizedItemMarkerLocationLookup =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public List<CrestSlotItemFlagData> crestSlotItemFlags =
            new List<CrestSlotItemFlagData>();
        [NonSerialized]
        [XmlIgnore]
        private Dictionary<string, ItemFlags> crestSlotItemFlagLookup =
            new Dictionary<string, ItemFlags>(
                StringComparer.OrdinalIgnoreCase
            );
        public bool vogHintSettingsBound;
        public int vogHintHistoryReadIndex;
        public string bellwayAccess =
            Archipelago.BellwayAccessBellBeastRequired;
        public int hunterEvolutionCount;
        public HashSet<string> evaVanillaRewards = new HashSet<string>();
        public int silkAndSoulPoints = 17;
        public string trailsEndRequirement =
            Archipelago.TrailsEndRequirementShakraStock;
        public string enemyRosaryMultiplier =
            Archipelago.RosaryMultiplierVanilla;
        public string enemyShardMultiplier =
            Archipelago.RosaryMultiplierVanilla;
        public string normalShopPrices = Archipelago.PriceModeVanilla;
        public string bellwayPrices = Archipelago.PriceModeVanilla;
        public string ventricaPrices = Archipelago.PriceModeVanilla;
        public string benchPrices = Archipelago.PriceModeVanilla;
        public string miscellaneousPrices = Archipelago.PriceModeVanilla;
        public string mapPrices = Archipelago.PriceModeVanilla;
        public string pinPrices = Archipelago.PriceModeVanilla;
        public string upgradePrices = Archipelago.PriceModeVanilla;
        public string donationPrices = Archipelago.PriceModeVanilla;
        public string vogHintPrices = Archipelago.PriceModeVanilla;
        public List<PurchasePriceData> purchasePrices =
            new List<PurchasePriceData>();
        [NonSerialized]
        [XmlIgnore]
        private Dictionary<string, int> purchasePriceLookup;
        public bool trapDisguises;
        public bool divingBellKeyRandomization;
        public bool fasterDialogue;
        public bool fasterSilkheartAnimation;
        public string bossSoulsJson = "[]";
        public string npcSoulsJson = "[]";
        public string enemySoulsJson = "[]";
        public bool alphabetMode;
        public bool? deathLinkEnabled;
        public bool knockbackLink;
        public bool? knockbackLinkEnabled;
        public bool silkLink;
        // Keeps extra Silk through reconnects
        // Not saved because the game clears current Silk on load
        [NonSerialized]
        [XmlIgnore]
        public int silkLinkPrivateSilk = -1;
        // Remembers the last shared balance so reconnect can send any unsent change
        // Ignored after loading a save, when silkLinkPrivateSilk resets to -1
        public int silkLinkLastSyncedBalance = -1;
        public bool rosaryLink;
        public bool shellShardLink;
        // Used to send money earned or spent while disconnected
        public int rosaryLinkLastSyncedBalance = -1;
        public int shellShardLinkLastSyncedBalance = -1;
        // Shards above the base 400 stay local and are kept on save load
        public int shellShardLinkPrivateShards = -1;
        public bool individualRelicTurnIns;
        public string preferredF4Hub = string.Empty;
        public bool saunaReturnButtonUnlocked;
        // Set after riding from Bone Bottom to Greymoor
        // Declining the ride doesn't count, and later troupe moves don't clear it
        public bool rodeFleaCaravanToGreymoor;
        public bool rangSongclaveBell;
        public bool bellhomePhaseToggleUnlocked;
        // F4 can set defeatedMossMother without beating her
        // Ignore that flag until her fight reaches End
        public bool mossMotherBypassedByBoneBottomWarp;
        // APWorld rules for map marker colors
        // No data means unknown reachability
        [NonSerialized]
        [XmlIgnore]
        public string mapLogicPayloadJson = string.Empty;

        [NonSerialized]
        [XmlIgnore]
        private string compressedMapLogicPayloadSource = string.Empty;

        [NonSerialized]
        [XmlIgnore]
        private string compressedMapLogicPayload = string.Empty;

        [XmlElement("mapLogicPayloadGzip")]
        public string MapLogicPayloadGzip
        {
            get
            {
                string payload = mapLogicPayloadJson ?? string.Empty;
                if (!ReferenceEquals(
                        payload,
                        compressedMapLogicPayloadSource
                    ))
                {
                    compressedMapLogicPayload =
                        CompressMapLogicPayload(payload);
                    compressedMapLogicPayloadSource = payload;
                }
                return compressedMapLogicPayload;
            }
            set
            {
                compressedMapLogicPayload = value ?? string.Empty;
                mapLogicPayloadJson = DecompressMapLogicPayload(
                    compressedMapLogicPayload
                );
                compressedMapLogicPayloadSource = mapLogicPayloadJson;
            }
        }
        public RandomizationMode quillRandomization = RandomizationMode.Anywhere;
        public RandomizationMode compassRandomization = RandomizationMode.Anywhere;
        public RandomizationMode skillRandomization = RandomizationMode.Anywhere;
        public RandomizationMode toolRandomization = RandomizationMode.Anywhere;
        public RandomizationMode silkSkillRandomization = RandomizationMode.Anywhere;
        public RandomizationMode crestRandomization = RandomizationMode.Anywhere;
        public RandomizationMode evaRandomization = RandomizationMode.Vanilla;
        public RandomizationMode soulRandomization = RandomizationMode.Vanilla;
        public RandomizationMode oldHeartRandomization = RandomizationMode.Vanilla;
        public RandomizationMode everbloomRandomization = RandomizationMode.Vanilla;
        public RandomizationMode mementoRandomization = RandomizationMode.Vanilla;
        public RandomizationMode farsightRandomization = RandomizationMode.Vanilla;
        public RandomizationMode bellhomeRandomization = RandomizationMode.Vanilla;
        public RandomizationMode cogheartPieceRandomization = RandomizationMode.Vanilla;
        public RandomizationMode questCollectibleRandomization = RandomizationMode.Vanilla;
        public RandomizationMode materiumRandomization = RandomizationMode.Vanilla;
        public RandomizationMode twistedBudRandomization = RandomizationMode.Vanilla;
        public RandomizationMode fleaRandomization = RandomizationMode.Anywhere;
        public RandomizationMode crestSlotRandomization = RandomizationMode.Anywhere;
        public RandomizationMode maskShardRandomization = RandomizationMode.Anywhere;
        public RandomizationMode spoolFragmentRandomization = RandomizationMode.Anywhere;
        public RandomizationMode silkHeartRandomization = RandomizationMode.Anywhere;
        public RandomizationMode bellwayRandomization = RandomizationMode.Anywhere;
        public RandomizationMode ventricaRandomization = RandomizationMode.Anywhere;
        public RandomizationMode mapRandomization = RandomizationMode.Anywhere;
        public RandomizationMode needleUpgradeRandomization = RandomizationMode.Vanilla;
        public RandomizationMode paleOilRandomization = RandomizationMode.Vanilla;
        public RandomizationMode melodyRandomization = RandomizationMode.Vanilla;
        public RandomizationMode pinRandomization = RandomizationMode.Anywhere;
        public RandomizationMode relicRandomization = RandomizationMode.Anywhere;
        public RandomizationMode craftingKitRandomization = RandomizationMode.Anywhere;
        public RandomizationMode minorPickupRandomization = RandomizationMode.Vanilla;
        public RandomizationMode loreTabletRandomization = RandomizationMode.Vanilla;
        // Starts vanilla until the AP slot's key setting is loaded
        public RandomizationMode simpleKeyRandomization = RandomizationMode.Vanilla;
        public RandomizationMode memoryLocketRandomization = RandomizationMode.Vanilla;
        public RandomizationMode craftmetalRandomization = RandomizationMode.Vanilla;
        public RandomizationMode mossberryRandomization = RandomizationMode.Vanilla;
        public RandomizationMode pollipHeartRandomization = RandomizationMode.Vanilla;
        public RandomizationMode silkeaterRandomization = RandomizationMode.Vanilla;
        public RandomizationMode majorKeyRandomization = RandomizationMode.Vanilla;
        public RandomizationMode toolPouchRandomization = RandomizationMode.Vanilla;
        public RandomizationMode bossSanity = RandomizationMode.Anywhere;
        public RandomizationMode journalRandomization = RandomizationMode.Vanilla;
        public bool fishSanity;
        public RandomizationMode bellShrineSanity = RandomizationMode.Anywhere;
        public RandomizationMode questSanityMode = RandomizationMode.Anywhere;
        public bool goalCompleted;
        public int receivedItemIndex;
        public int deathCount;
        public int deathLinkDeathCount;
        public List<string> receivedItemHistory = new List<string>();

        public bool canDoubleJump = false;
        public bool canChargeSlash = false;
        public bool canSilkSoar = false;
        public bool canWallJump = false;
        public bool canBrolly = false;
        public bool canDash = false;
        public bool canSprint = false;
        public bool canUseHarpoon = false;
        public bool canUseNeedolin = false;
        public bool canUseQuill = false;

        // Count progressive copies separately because receivedItems only holds unique names
        public int swiftStepLevel = 0;
        public int druidsEyeLevel = 0;
        public int clawMirrorLevel = 0;
        public int curveclawLevel = 0;
        public int silkHeartLevel = 0;
        public int needleUpgradeLevel = 0;
        public int selectedNeedleUpgradeLevel = -1;
        public int selectedCurveclawLevel = -1;
        public int selectedCloakMode = -1;
        public string cloakRestoreCrest = string.Empty;
        public int plinneyPaleOilSpent;
        public bool abyssShrineVisited;

        // AP grants skip ToolItem.Unlock, which normally fills these tools
        // Fill them once, not every time the save loads
        public bool fleaBrewInitialFillApplied;
        public bool plasmiumPhialInitialFillApplied;


        public bool UnlockedDocksStation;
        public bool UnlockedBoneforestEastStation;
        public bool UnlockedGreymoorStation;
        public bool UnlockedBelltownStation;
        public bool UnlockedCoralTowerStation;
        public bool UnlockedCityStation;
        public bool UnlockedPeakStation;
        public bool UnlockedShellwoodStation;
        public bool UnlockedShadowStation;
        public bool UnlockedAqueductStation;
        public bool canUseBeastlingCall;
        public bool bellEaterResolved;

        public bool UnlockedSongTube;
        public bool UnlockedUnderTube;
        public bool UnlockedCityBellwayTube;
        public bool UnlockedHangTube;
        public bool UnlockedEnclaveTube;
        public bool UnlockedArboriumTube;

        [NonSerialized] [XmlIgnore] public ItemSet items = new ItemSet();
        [NonSerialized] [XmlIgnore] public LocationSet locations = new LocationSet();
        [NonSerialized] private Location[] enabledLocationSource;
        [NonSerialized] private Dictionary<string, Location> enabledLocations;

        public HashSet<string> receivedItems = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> checkedLocations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> roomLocationNames =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public List<HintData> receivedHints = new List<HintData>();
        public SaveState()
        {
        }

        public bool IsRoomBound
        {
            get
            {
                return !string.IsNullOrWhiteSpace(roomSeed) && team >= 0 && slot >= 0;
            }
        }

        public bool HasWorldVersionBinding
        {
            get
            {
                return Archipelago.IsSupportedWorldVersion(worldVersion);
            }
        }

        public bool HasGoalBinding
        {
            get
            {
                return Archipelago.IsSupportedGoal(goal) &&
                       (
                           !string.Equals(
                               goal,
                               Archipelago.FleaHuntGoal,
                               StringComparison.Ordinal
                           ) ||
                           Archipelago.IsSupportedFleaHuntGoalCount(
                               fleaHuntGoalCount
                           )
                       );
            }
        }

        public bool HasStartingCrestBinding
        {
            get
            {
                return CrestNames.IsSupportedStartingCrestKey(startingCrest);
            }
        }

        public bool HasStartingLocationBinding
        {
            get
            {
                return Archipelago.IsSupportedStartingLocation(
                    startingLocation
                );
            }
        }

        [XmlIgnore]
        public bool AllowsBellwaysBeforeBellBeast
        {
            get
            {
                return string.Equals(
                    bellwayAccess,
                    Archipelago.BellwayAccessRandomizedStations,
                    StringComparison.Ordinal
                );
            }
        }

        [XmlIgnore]
        public bool TrailsEndUsesOwnedMaps
        {
            get
            {
                return string.Equals(
                    trailsEndRequirement,
                    Archipelago.TrailsEndRequirementOwnedMaps,
                    StringComparison.Ordinal
                );
            }
        }

        internal void RecordDeath(bool viaDeathLink)
        {
            if (!IsRoomBound) return;
            if (viaDeathLink) deathLinkDeathCount = (int)Math.Min(int.MaxValue, (long)Math.Max(0, deathLinkDeathCount) + 1);
            else deathCount = (int)Math.Min(int.MaxValue, (long)Math.Max(0, deathCount) + 1);
            RandomizerPlugin.Instance?.RequestDisconnectSave();
        }
    }
}

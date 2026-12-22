using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SilksongRandomizer
{
    internal enum MapCheckReachability
    {
        Unknown = 0,
        Reachable = 1,
        Unreachable = 2,
        TrickOnly = 3,
    }

    internal sealed class LogicTooltipLine
    {
        internal readonly string Text;
        internal readonly Color Color;

        internal LogicTooltipLine(string text, Color color)
        {
            Text = text ?? string.Empty;
            Color = color;
        }
    }

    // Calculates map reachability from the APWorld rules and received items
    internal static partial class MapLogicEvaluator
    {
        private const int MaxMossberryCount = 7;
        private const int MaxPollipHeartCount = 6;
        private const int MaxPaleOilCount = 3;
        internal static bool IsActThreeActive => PlayerData.instance?.blackThreadWorld == true;
        private const string UsableScuttlebraceRequirement =
            "Usable Scuttlebrace";

        private sealed class LogicPayload
        {
            [JsonProperty("tool_refill_cost")]
            internal string ToolRefillCost { get; set; } = "normal";
            [JsonProperty("tricks")]
            internal TrickRules Tricks { get; set; }
            [JsonProperty("skips")]
            internal int SkipsTier { get; set; }

            [JsonProperty(
                "scuttlebrace_logic",
                Required = Required.Always
            )]
            internal bool ScuttlebraceLogic { get; set; }

            [JsonProperty("requirements")]
            internal Dictionary<string, LogicRequirement> Requirements
            {
                get;
                set;
            }

            [JsonProperty("abstract_requirements")]
            internal Dictionary<string, LogicRequirement>
                AbstractRequirements
            {
                get;
                set;
            }

            [JsonProperty("logic_item_dependencies")]
            internal Dictionary<string, List<string>>
                LogicItemDependencies
            {
                get;
                set;
            }

            [JsonProperty("logic_events")]
            internal List<LogicEvent> LogicEvents { get; set; }
        }

        private static readonly string[] CrestItemNames =
        {
            "Crest: Hunter",
            "Crest: Wanderer",
            "Crest: Reaper",
            "Crest: Beast",
            "Crest: Architect",
            "Crest: Witch",
            "Crest: Shaman",
            SeaOfSorrowContent.SeafarerItem,
        };

        private static readonly string[] NonArchitectCrestItemNames =
            CrestItemNames.Where(
                name => !string.Equals(
                    name,
                    "Crest: Architect",
                    StringComparison.OrdinalIgnoreCase
                )
            ).ToArray();

        private const string SwiftStepItemName = "Swift Step";

        private static string cachedJson = string.Empty;
        private static ParsedPayload cachedPayload;
        private static ParsedPayload cachedAbstractPayload;
        private static string cachedAbstractCheckedSources = string.Empty;
        private static Dictionary<string, int> cachedAbstractInventory;
        private static Dictionary<string, int> cachedResolvedInventory;
        private static Dictionary<string, bool> cachedAbstractValues;
        private static bool cachedAbstractGoalCompleted;
        private static bool[] cachedAbstractCompleted;
        private static bool loggedPayloadFailure;

        private static SaveState cacheOwner;

        internal static void UpdateLifecycle()
        {
            var state = GameManager.SilentInstance?.IsMenuScene() == false ? SaveState.Instance : null;
            if (ReferenceEquals(state, cacheOwner)) return;
            if (cacheOwner != null) Reset();
            cacheOwner = state;
        }

        internal static void Reset()
        {
            cachedJson = cachedAbstractCheckedSources = cachedHoverCheckedSources = string.Empty;
            cachedPayload = cachedAbstractPayload = cachedExplainPayload = null;
            cachedAbstractInventory = cachedResolvedInventory = cachedHoverInventory = null;
            cachedAbstractValues = null;
            cachedAbstractCompleted = null;
            cachedHoverContext = null;
            cachedAbstractGoalCompleted = cachedHoverGoalCompleted = loggedPayloadFailure = false;
            underworksSourcePayload = underworksReturnPayload = null;
            underworksReturnInventory = null;
            underworksReturnCheckedSources = null;
            underworksReachableWithoutCrash = false;
        }

        private const string UnderworksCrashNode = "Room Node: grand-gate/grand-elevator#crash-site";
        private const string UnderworksLiftTopNode = "Room Node: grand-gate/grand-elevator#top";
        private const string UnderworksReturnNode = "Room Node: underworks/broken-elevator#room";
        private static ParsedPayload underworksSourcePayload;
        private static ParsedPayload underworksReturnPayload;
        private static Dictionary<string, int> underworksReturnInventory;
        private static string underworksReturnCheckedSources;
        private static bool underworksReachableWithoutCrash;

        private static ParsedPayload GetUnderworksReturnPayload(ParsedPayload payload)
        {
            if (ReferenceEquals(payload, underworksSourcePayload))
                return underworksReturnPayload;
            underworksSourcePayload = payload;
            underworksReturnPayload = null;
            underworksReturnInventory = null;
            if (payload == null ||
                !payload.AbstractRequirements.ContainsKey(UnderworksReturnNode) ||
                !payload.AbstractRequirements.TryGetValue(UnderworksCrashNode, out var crash) ||
                crash?.Alternatives == null ||
                !crash.Alternatives.Any(rule => rule?.AllOf?.Contains(UnderworksLiftTopNode) == true))
                return null;

            var requirements = new Dictionary<string, LogicRequirement>(payload.AbstractRequirements, StringComparer.Ordinal);
            requirements[UnderworksCrashNode] = new LogicRequirement
            {
                Alternatives = crash.Alternatives.Where(rule =>
                    rule != null && rule.AllOf?.Contains(UnderworksLiftTopNode) != true).ToList()
            };
            underworksReturnPayload = new ParsedPayload(new LogicPayload
            {
                Requirements = payload.Requirements,
                AbstractRequirements = requirements,
                LogicItemDependencies = payload.Dependencies,
                LogicEvents = payload.LogicEvents,
                SkipsTier = payload.SkipsTier,
                ScuttlebraceLogic = true
            });
            return underworksReturnPayload;
        }

        internal static bool CanReachUnderworksWithoutCrash(SaveState state)
        {
            ParsedPayload payload = GetPayload(state);
            return payload != null && EvaluateUnderworksReturnRoute(payload, BuildInventoryCounts(state), state);
        }

        private static bool EvaluateUnderworksReturnRoute(ParsedPayload source, Dictionary<string, int> inventory, SaveState state)
        {
            ParsedPayload payload = GetUnderworksReturnPayload(source);
            if (payload == null)
                return false;
            string checkedSources = GetCheckedLogicSourcesKey(payload, state);
            if (HaveEqualInventory(inventory, underworksReturnInventory) &&
                string.Equals(checkedSources, underworksReturnCheckedSources, StringComparison.Ordinal))
                return underworksReachableWithoutCrash;

            var snapshot = new Dictionary<string, int>(inventory, StringComparer.OrdinalIgnoreCase);
            var values = ResolveAbstractRequirements(payload, inventory, false, state);
            underworksReachableWithoutCrash = values.TryGetValue(UnderworksReturnNode, out bool reachable) && reachable;
            underworksReturnInventory = snapshot;
            underworksReturnCheckedSources = checkedSources;
            return underworksReachableWithoutCrash;
        }

        internal static MapCheckReachability Evaluate(
            SaveState state,
            string locationName
        )
        {
            IReadOnlyDictionary<string, MapCheckReachability> result =
                EvaluateAll(state, new[] { locationName });
            string canonicalLocationName =
                LocationSet.GetCanonicalLocationName(locationName);
            return !string.IsNullOrWhiteSpace(canonicalLocationName) &&
                    result.TryGetValue(
                        canonicalLocationName,
                        out MapCheckReachability reachability
                    )
                ? reachability
                : MapCheckReachability.Unknown;
        }

        internal static IReadOnlyDictionary<
            string,
            MapCheckReachability
        > EvaluateAll(
            SaveState state,
            IEnumerable<string> locationNames,
            bool showTricks = false
        )
        {
            var requestedLocations = (locationNames ?? Enumerable.Empty<string>())
                .Select(LocationSet.GetCanonicalLocationName).ToArray();
            string[] canonicalLocationNames =
                requestedLocations.Concat(JournalRandomization.MarkerSources
                    .Where(marker => requestedLocations.Contains(marker.Value.Location))
                    .Select(marker => marker.Key))
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();
            Dictionary<string, MapCheckReachability> results =
                canonicalLocationNames.ToDictionary(
                    name => name,
                    _ => MapCheckReachability.Unknown,
                    StringComparer.OrdinalIgnoreCase
                );
            ParsedPayload payload = GetPayload(state);
            if (payload == null)
            {
                return results;
            }

            Dictionary<string, int> inventory =
                BuildInventoryCounts(state);
            bool goalCompleted = state?.goalCompleted == true;
            Dictionary<string, bool> abstractValues =
                GetAbstractRequirements(
                    payload,
                    inventory,
                    goalCompleted,
                    state
                );
            bool hasCrest = CrestItemNames.Any(
                itemName => CountItem(inventory, itemName) > 0
            );
            bool hasSilkSpear =
                CountItem(inventory, "Silkspear") > 0 &&
                NonArchitectCrestItemNames.Any(
                    itemName => CountItem(inventory, itemName) > 0
                );

            foreach (string canonicalLocationName in
                canonicalLocationNames)
            {
                if (!payload.Requirements.TryGetValue(
                        canonicalLocationName,
                        out LogicRequirement requirement
                    ))
                {
                    continue;
                }
                results[canonicalLocationName] = SatisfiesGroup(
                        requirement,
                        goalCompleted,
                        abstractValues,
                        inventory,
                        hasCrest,
                        hasSilkSpear,
                        payload.Requirements,
                        payload.Dependencies,
                        payload.SkipsTier,
                        new HashSet<string>(
                            StringComparer.OrdinalIgnoreCase
                        )
                    )
                    ? MapCheckReachability.Reachable
                    : MapCheckReachability.Unreachable;
            }
            if (showTricks) AddTrickLocations(state, payload, results);
            return results;
        }

        internal static bool RequiresLogicVerification(
            SaveState state,
            string locationName
        )
        {
            ParsedPayload payload = GetPayload(state);
            string canonicalLocationName =
                LocationSet.GetCanonicalLocationName(locationName);
            return payload != null &&
                   !string.IsNullOrWhiteSpace(canonicalLocationName) &&
                   payload.Requirements.TryGetValue(
                       canonicalLocationName,
                       out LogicRequirement requirement
                   ) &&
                   requirement.LogicUnknown;
        }

        private const string RoomNodePrefix = "Room Node: ";
        private const string RoomEventPrefix = "Room Event: ";
        // Grey already used in repository. ^-^
        private static readonly Color OutOfLogicColor =
            new Color(0.58f, 0.58f, 0.58f, 1f);
        // Mint Green
        private static readonly Color MetLogicColor =
            new Color(0.45f, 0.92f, 0.52f, 1f);
        // Grey already used in repository. ^-^
        private static readonly Color NeedLogicColor =
            new Color(0.82f, 0.82f, 0.82f, 1f);

        private static ParsedPayload cachedExplainPayload;
        private static string cachedHoverCheckedSources = string.Empty;
        private static Dictionary<string, int> cachedHoverInventory;
        private static HoverLogicContext cachedHoverContext;
        private static bool cachedHoverGoalCompleted;
        private static bool loggedExplainFailure;


        internal static void PreparePayload(SaveState state)
        {
            GetPayload(state);
        }

        internal static bool HasFreeToolRefill(SaveState state, string nativeToolName)
        {
            if (state?.IsRoomBound != true) return false;
            var payload = GetPayload(state);
            if (payload?.ToolRefillCost == "free") return true;
            if (payload?.ToolRefillCost != "free_only_for_enabled_skips") return false;

            bool Enabled(string name) => payload.AbstractRequirements.TryGetValue(name, out var rule) &&
                !rule.LogicUnknown && GetAlternatives(rule).Any();
            if (Enabled("Technique: Smart Tool Usage 1")) return true;
            string tool = ItemSet.GetCanonicalItemName("Tool: " + nativeToolName);
            switch (tool)
            {
                case "Flea Brew":
                    return Enabled("Option: Flea Brew Jump Logic") || Enabled("Technique: Flea Brew Stall 1");
                case "Voltvessels":
                    return Enabled("Technique: Voltvessel Water Pogo 1") || Enabled("Technique: Voltvessels Stall 1");
                case "Delver's Drill":
                    return Enabled("Technique: Drill Crystal Pogo 1") || Enabled("Technique: Delver's Drill Stall 1");
                case "Flintslate":
                case "Plasmium Phial":
                case "Silkshot (Original)":
                    return Enabled("Technique: " + tool + " Stall 1");
                default:
                    return false;
            }
        }

        private static bool IsCheckedLogicSource(
            SaveState state,
            string source
        )
        {
            if (string.IsNullOrWhiteSpace(source))
            {
                return true;
            }
            PlayerData playerData = PlayerData.instance;
            if (playerData == null)
            {
                return false;
            }
            switch (source)
            {
                case "Boss: Widow":
                    return state?.progressionShuffle?.TryGetBossDefeat(source, out bool defeated) == true
                        ? defeated : playerData.spinnerDefeated;
                case "Boss: Last Judge": return playerData.defeatedLastJudge;
                case "Boss: Phantom": return playerData.defeatedPhantom;
                case "Act: 2": return playerData.act2Started;
                default: return false;
            }
        }

        private static IEnumerable<string> GetWarpNodes(SaveState state)
        {
            if (state?.IsRoomBound != true) yield break;
            foreach (string hub in FastTravelUtil.GetTrackerHubKeys())
                switch (hub)
                {
                    case "bone_bottom": yield return "Room Node: bone-bottom/bone-bottom-bellway#room"; break;
                    case "bellhart": yield return "Room Node: bellhart/belltown#lower-area"; break;
                    case "songclave": yield return "Room Node: choral-chambers/bellshrine-enclave#room"; break;
                    case "wormways": yield return "Room Node: wormways/wormways-laboratory#zyolotl-lab"; break;
                    case "pilgrims_rest": yield return "Room Node: far-fields/far-fields-pilgrims-rest-shop#mort-is-in-the-shop"; break;
                    case "deep_docks": yield return "Room Node: deep-docks/deep-docks-bench-shaft#room"; break;
                    case "shellwood": yield return "Room Node: shellwood/shellwood-bellshrine#room"; break;
                    case "blasted_steps": yield return "Room Node: blasted-steps/blasted-steps-bellway#room"; break;
                }
        }

        private static string GetCheckedLogicSourcesKey(
            ParsedPayload payload,
            SaveState state
        )
        {
            return (IsActThreeActive ? "Act 3\n" : "") + string.Join(
                "\n",
                payload.CheckedSources.Where(source =>
                    IsCheckedLogicSource(state, source)).Concat(GetWarpNodes(state))
            );
        }
    }
}

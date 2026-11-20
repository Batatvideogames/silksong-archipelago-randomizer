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

    /// <summary>
    /// Evaluates the exact APWorld graph exported with the room. This is a
    /// local, spoiler-free calculation: it reads received items and never
    /// scouts the item placed at a location.
    /// </summary>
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

        private sealed class LogicRequirement
        {
            [JsonProperty("checked_source")]
            internal string CheckedSource { get; set; }

            [JsonProperty("all_of")]
            internal List<string> AllOf { get; set; }

            [JsonProperty("any_of")]
            internal List<string> AnyOf { get; set; }

            [JsonProperty("minimum_any_of")]
            internal int MinimumAnyOf { get; set; } = 1;

            [JsonProperty("required_locations")]
            internal List<string> RequiredLocations { get; set; }

            [JsonProperty("require_any_crest")]
            internal bool RequireAnyCrest { get; set; }

            [JsonProperty("require_silk_spear")]
            internal bool RequireSilkSpear { get; set; }

            [JsonProperty("minimum_skip_tier")]
            internal int MinimumSkipTier { get; set; }

            [JsonProperty("path")]
            internal string Path { get; set; }

            [JsonProperty("item_counts")]
            internal List<LogicItemCount> ItemCounts { get; set; }

            [JsonProperty("alternatives")]
            internal List<LogicRequirement> Alternatives { get; set; }

            [JsonProperty("logic_unknown")]
            internal bool LogicUnknown { get; set; }
        }

        private sealed class LogicItemCount
        {
            [JsonProperty("items")]
            internal List<string> Items { get; set; }

            [JsonProperty("minimum")]
            internal int Minimum { get; set; }
        }

        private sealed class LogicEvent
        {
            [JsonProperty("location")]
            internal string Location { get; set; }

            [JsonProperty("item")]
            internal string Item { get; set; }

            [JsonProperty("checked_source")]
            internal string CheckedSource { get; set; }

            [JsonProperty("native_source")]
            internal bool NativeSource { get; set; }

            [JsonProperty("requirement")]
            internal LogicRequirement Requirement { get; set; }
        }

        private sealed class ParsedPayload
        {
            internal readonly Dictionary<string, LogicRequirement>
                Requirements;
            internal readonly Dictionary<string, LogicRequirement>
                AbstractRequirements;
            internal readonly Dictionary<string, List<string>>
                Dependencies;
            internal readonly List<LogicEvent> LogicEvents;
            internal readonly string[] CheckedSources;
            internal readonly int SkipsTier;
            internal readonly string[] AbstractNames;
            internal readonly LogicRequirement[] EvaluationRules;
            internal readonly Dictionary<string, int[]> AbstractDependents, ItemDependents;
            internal readonly TrickRules Tricks;

            internal ParsedPayload(LogicPayload payload)
            {
                Tricks = payload?.Tricks;
                Requirements = CanonicalizeLocationKeys(
                    payload?.Requirements
                );
                AbstractRequirements =
                    payload?.AbstractRequirements ??
                    new Dictionary<string, LogicRequirement>(
                        StringComparer.Ordinal
                    );
                Dependencies = CanonicalizeDependencyKeys(
                    payload?.LogicItemDependencies
                );
                LogicEvents = (payload?.LogicEvents ?? new List<LogicEvent>())
                    .Where(logicEvent =>
                        logicEvent != null &&
                        !string.IsNullOrWhiteSpace(logicEvent.Item) &&
                        logicEvent.Requirement != null)
                    .ToList();
                CheckedSources = LogicEvents.Select(entry => entry.CheckedSource)
                    .Concat(AbstractRequirements.Values.Select(entry => entry.CheckedSource))
                    .Where(source => !string.IsNullOrWhiteSpace(source))
                    .Select(source => source.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(source => source, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
                SkipsTier = payload?.SkipsTier ?? 0;
                if (payload != null && !payload.ScuttlebraceLogic)
                {
                    AbstractRequirements[UsableScuttlebraceRequirement] = new LogicRequirement
                        { Alternatives = new List<LogicRequirement>() };
                }
                AbstractNames = AbstractRequirements.Keys.ToArray();
                EvaluationRules = AbstractNames.Select(name => AbstractRequirements[name])
                    .Concat(LogicEvents.Select(entry => entry.Requirement)).ToArray();
                var abstracts = new Dictionary<string, HashSet<int>>(StringComparer.Ordinal);
                var items = new Dictionary<string, HashSet<int>>(StringComparer.OrdinalIgnoreCase);
                for (int index = 0; index < EvaluationRules.Length; index++)
                {
                    var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    void Add(Dictionary<string, HashSet<int>> target, string name)
                    {
                        if (string.IsNullOrWhiteSpace(name)) return;
                        if (!target.TryGetValue(name, out var users)) target[name] = users = new HashSet<int>();
                        users.Add(index);
                    }
                    void Item(string name) => Add(items, ItemSet.GetCanonicalItemName(name));
                    void Named(string name)
                    {
                        if (string.IsNullOrWhiteSpace(name)) return;
                        if (AbstractRequirements.ContainsKey(name)) { Add(abstracts, name); return; }
                        string canonical = ItemSet.GetCanonicalItemName(name);
                        Item(canonical);
                        if (Dependencies.TryGetValue(canonical, out var required))
                            foreach (string dependency in required)
                                if (AbstractRequirements.ContainsKey(dependency)) Add(abstracts, dependency);
                                else Item(dependency);
                        if (canonical == "Silk Soar" || canonical == "Clawline" || canonical == "Faydown Cloak" ||
                            canonical == "Drifter's Cloak" || canonical == "Needolin" || canonical == "Needle Strike")
                            foreach (string crest in CrestItemNames) Item(crest);
                    }
                    void Visit(LogicRequirement rule)
                    {
                        if (rule == null) return;
                        if (rule.RequireAnyCrest || rule.RequireSilkSpear)
                            foreach (string crest in CrestItemNames) Item(crest);
                        if (rule.RequireSilkSpear) Item("Silkspear");
                        if (rule.AllOf != null) foreach (string name in rule.AllOf) Named(name);
                        if (rule.AnyOf != null) foreach (string name in rule.AnyOf) Named(name);
                        if (rule.ItemCounts != null)
                            foreach (var count in rule.ItemCounts)
                                if (count?.Items != null) foreach (string name in count.Items) Item(name);
                        if (rule.RequiredLocations != null)
                            foreach (string name in rule.RequiredLocations)
                            {
                                string canonical = LocationSet.GetCanonicalLocationName(name);
                                if (!string.IsNullOrWhiteSpace(canonical) && visited.Add(canonical) &&
                                    Requirements.TryGetValue(canonical, out var required)) Visit(required);
                            }
                        if (rule.Alternatives != null) foreach (var alternative in rule.Alternatives) Visit(alternative);
                    }
                    Visit(EvaluationRules[index]);
                }
                AbstractDependents = abstracts.ToDictionary(entry => entry.Key, entry => entry.Value.ToArray(), StringComparer.Ordinal);
                ItemDependents = items.ToDictionary(entry => entry.Key, entry => entry.Value.ToArray(), StringComparer.OrdinalIgnoreCase);
            }
        }

        private static void RemoveScuttlebraceAlternatives(
            IDictionary<string, LogicRequirement> groups
        )
        {
            if (groups == null)
            {
                return;
            }

            foreach (LogicRequirement group in groups.Values)
            {
                if (group?.Alternatives == null)
                {
                    continue;
                }

                group.Alternatives = group.Alternatives
                    .Where(AlternativeDoesNotRequireScuttlebrace)
                    .ToList();
            }
        }

        private static bool AlternativeDoesNotRequireScuttlebrace(
            LogicRequirement requirement
        )
        {
            if (requirement == null ||
                (requirement.AllOf ?? new List<string>()).Any(
                    name => string.Equals(
                        name,
                        UsableScuttlebraceRequirement,
                        StringComparison.Ordinal
                    )
                ))
            {
                return false;
            }

            if (requirement.AnyOf == null)
            {
                return true;
            }

            int originalCount = requirement.AnyOf.Count;
            requirement.AnyOf = requirement.AnyOf
                .Where(name => !string.Equals(
                    name,
                    UsableScuttlebraceRequirement,
                    StringComparison.Ordinal
                ))
                .ToList();
            return originalCount == 0 || requirement.AnyOf.Count > 0;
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
                    .Concat(EnemySoulMapMarkers.Sources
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

        // Setting this to 2 to lower adjacencies in massive rooms like Bone Bottom town.
        private const int MaxAdjacentRooms = 2;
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
            new Color(0.58f, 0.58f, 0.58f, 1f);

        private static ParsedPayload cachedExplainPayload;
        private static string cachedHoverCheckedSources = string.Empty;
        private static Dictionary<string, int> cachedHoverInventory;
        private static HoverLogicContext cachedHoverContext;
        private static bool cachedHoverGoalCompleted;
        private static bool loggedExplainFailure;

        private sealed class HoverLogicContext
        {
            internal ParsedPayload Payload;
            internal Dictionary<string, int> Inventory;
            internal Dictionary<string, bool> AbstractValues;
            internal bool HasSilkSpear;
            internal readonly Dictionary<(string, MapCheckReachability), IReadOnlyList<LogicTooltipLine>> Lines =
                new Dictionary<(string, MapCheckReachability), IReadOnlyList<LogicTooltipLine>>();
        }

        // This calls CollectAccessDelta and returns the lines for the logic tooltip.
        internal static IReadOnlyList<LogicTooltipLine> Explain(
            SaveState state,
            string locationName,
            MapCheckReachability reachability
        )
        {
            List<LogicTooltipLine> lines = new List<LogicTooltipLine>();
            try
            {
                ParsedPayload payload = GetPayload(state);
                string canonicalLocationName =
                    LocationSet.GetCanonicalLocationName(locationName);
                if (payload == null ||
                    string.IsNullOrWhiteSpace(canonicalLocationName) ||
                    !payload.Requirements.TryGetValue(
                        canonicalLocationName,
                        out LogicRequirement group
                    ))
                {
                    return lines;
                }
                if (JournalRandomization.MarkerSources.TryGetValue(canonicalLocationName, out var markerSource))
                {
                    group = markerSource.Location.StartsWith("Journal: ", StringComparison.Ordinal)
                        ? new LogicRequirement { LogicUnknown = group.LogicUnknown,
                            Alternatives = new List<LogicRequirement> { new LogicRequirement { AllOf = markerSource.Events.ToList() } } }
                        : payload.Requirements[markerSource.Location];
                }
                if (group.LogicUnknown)
                {
                    lines.Add(
                        new LogicTooltipLine("Logic Unknown / Unmapped", Color.white)
                    );
                    return lines;
                }
                if (reachability == MapCheckReachability.TrickOnly)
                    return ExplainTricks(state, payload, group);
                HoverLogicContext context = GetHoverLogicContext(
                    state,
                    payload
                );
                var key = (canonicalLocationName, reachability);
                if (context.Lines.TryGetValue(key, out var cachedLines))
                    return cachedLines;
                if (reachability == MapCheckReachability.Reachable)
                {
                    lines.Add(
                        new LogicTooltipLine("In Logic", Color.white)
                    );
                }
                else if (reachability == MapCheckReachability.Unreachable)
                {
                    lines.Add(
                        new LogicTooltipLine(
                            "Out of Logic",
                            OutOfLogicColor
                        )
                    );
                }
                lines.AddRange(CollectAccessDelta(context, group));
                context.Lines[key] = lines;
            }
            catch (Exception ex)
            {
                if (!loggedExplainFailure)
                {
                    loggedExplainFailure = true;
                    RandomizerPlugin.Log?.LogWarning(
                        "[RANDOMIZER] Map-marker logic text failed: " +
                        ex.Message
                    );
                }
            }
            return lines;
        }

        // This caches the context of inventory and the additional requirements for the tooltips.
        private static HoverLogicContext GetHoverLogicContext(
            SaveState state,
            ParsedPayload payload
        )
        {
            Dictionary<string, int> inventory =
                BuildInventoryCounts(state);
            bool goalCompleted = state?.goalCompleted == true;
            string checkedSources = GetCheckedLogicSourcesKey(
                payload,
                state
            );
            if (ReferenceEquals(payload, cachedExplainPayload) &&
                cachedHoverContext != null &&
                cachedHoverGoalCompleted == goalCompleted &&
                string.Equals(
                    checkedSources,
                    cachedHoverCheckedSources,
                    StringComparison.Ordinal
                ) &&
                HaveEqualInventory(inventory, cachedHoverInventory))
            {
                return cachedHoverContext;
            }

            cachedExplainPayload = payload;
            cachedHoverGoalCompleted = goalCompleted;
            cachedHoverCheckedSources = checkedSources;
            cachedHoverInventory = new Dictionary<string, int>(
                inventory,
                StringComparer.OrdinalIgnoreCase
            );
            cachedHoverContext = new HoverLogicContext
            {
                Payload = payload,
                Inventory = inventory,
                AbstractValues = GetAbstractRequirements(
                    payload,
                    inventory,
                    goalCompleted,
                    state
                ),
                HasSilkSpear =
                    CountItem(inventory, "Silkspear") > 0 &&
                    NonArchitectCrestItemNames.Any(
                        itemName => CountItem(inventory, itemName) > 0
                    ),
            };
            return cachedHoverContext;
        }

        // This walks the logic graph using logical AND and OR operators to find the items needed to access the location.
        // Tested the most against Deep Docks - Mask Shard which led me to use 4 adjacent rooms as the maximum so the tooltip doesn't go on forever.
        private static List<LogicTooltipLine> CollectAccessDelta(
            HoverLogicContext context,
            LogicRequirement startGroup
        )
        {
            List<List<string>> found = new List<List<string>>();
            Queue<Tuple<LogicRequirement, int>> pending =
                new Queue<Tuple<LogicRequirement, int>>();
            HashSet<string> visited = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase
            );
            pending.Enqueue(Tuple.Create(startGroup, 0));
            int foundHop = -1;
            while (pending.Count > 0)
            {
                Tuple<LogicRequirement, int> next = pending.Dequeue();
                LogicRequirement group = next.Item1;
                int hop = next.Item2;
                if (group == null || hop > MaxAdjacentRooms)
                {
                    continue;
                }
                if (foundHop >= 0 && hop > foundHop)
                {
                    break;
                }

                List<LogicRequirement> alternatives =
                    GetAlternatives(group).ToList();
                if (alternatives.Count == 0)
                {
                    alternatives.Add(group);
                }
                List<string> walk = new List<string>();
                int simpleNoneCount = 0;
                bool addedItems = false;
                foreach (LogicRequirement alternative in alternatives)
                {
                    List<string> roomRefs = new List<string>();
                    List<string> items = new List<string>();
                    SplitAccess(alternative, roomRefs, items);
                    if (items.Count > 0)
                    {
                        found.Add(items);
                        addedItems = true;
                        continue;
                    }
                    if (roomRefs.Count == 1 &&
                        roomRefs[0].StartsWith(
                            RoomNodePrefix,
                            StringComparison.OrdinalIgnoreCase
                        ))
                    {
                        simpleNoneCount++;
                    }
                    foreach (string roomRef in roomRefs)
                    {
                        if (!walk.Contains(roomRef))
                        {
                            walk.Add(roomRef);
                        }
                    }
                }
                if (addedItems)
                {
                    if (foundHop < 0)
                    {
                        foundHop = hop;
                    }
                    continue;
                }
                if (simpleNoneCount >= 2 || hop >= MaxAdjacentRooms)
                {
                    continue;
                }
                foreach (string roomRef in walk)
                {
                    if (!visited.Add(roomRef) ||
                        !TryGetNamedGroup(
                            context.Payload,
                            roomRef,
                            out LogicRequirement nextGroup
                        ))
                    {
                        continue;
                    }
                    pending.Enqueue(Tuple.Create(nextGroup, hop + 1));
                }
            }

            List<LogicTooltipLine> lines = new List<LogicTooltipLine>();
            foreach (List<string> items in found)
            {
                if (items == null || items.Count == 0)
                {
                    continue;
                }
                string text = string.Join(" + ", items.Select(DisplayAccessName));
                if (lines.Any(line =>
                        string.Equals(
                            line.Text,
                            text,
                            StringComparison.OrdinalIgnoreCase
                        )))
                {
                    continue;
                }
                bool met = items.All(item => IsAccessItemMet(context, item));
                lines.Add(
                    new LogicTooltipLine(
                        text,
                        met ? MetLogicColor : NeedLogicColor
                    )
                );
            }
            return lines;
        }

        // Checks over the requirements and splits them into references for rooms and items.
        private static string DisplayAccessName(string name)
        {
            if (name != null && name.StartsWith("Renewable Rosaries: ", StringComparison.Ordinal))
                return "Renewable Rosaries available here";
            if (name != null && name.StartsWith("Silk (", StringComparison.Ordinal))
            {
                int end = name.IndexOf("): ", StringComparison.Ordinal);
                if (end > 6 && int.TryParse(name.Substring(6, end - 6), out int amount))
                    return amount + " silk available";
            }
            return name;
        }

        private static void SplitAccess(
            LogicRequirement requirement,
            List<string> roomRefs,
            List<string> items
        )
        {
            if (requirement == null)
            {
                return;
            }
            if (requirement.RequireSilkSpear)
            {
                items.Add("Usable Silkspear");
            }
            foreach (LogicItemCount itemCount in
                requirement.ItemCounts ?? new List<LogicItemCount>())
            {
                string formatted = FormatItemCount(itemCount);
                if (!string.IsNullOrWhiteSpace(formatted))
                {
                    items.Add(formatted);
                }
            }

            List<string> anyOfItems = new List<string>();
            foreach (string name in
                (requirement.AllOf ?? new List<string>()).Concat(
                    requirement.RequiredLocations ?? new List<string>()
                ))
            {
                ClassifyAccessName(name, roomRefs, items);
            }
            foreach (string name in requirement.AnyOf ?? new List<string>())
            {
                ClassifyAccessName(name, roomRefs, anyOfItems);
            }
            if (anyOfItems.Count == 1)
            {
                items.Add(anyOfItems[0]);
            }
            else if (anyOfItems.Count > 1)
            {
                items.Add("(" + string.Join(" or ", anyOfItems) + ")");
            }
        }

        // Classifying if the name of the requirement is a room or an item for adjacent room walks.
        private static void ClassifyAccessName(
            string name,
            List<string> roomRefs,
            List<string> items
        )
        {
            string trimmed = (name ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                return;
            }
            if (IsRoomGraphReference(trimmed))
            {
                roomRefs.Add(trimmed);
                return;
            }
            if (!trimmed.StartsWith("Path: ", StringComparison.Ordinal))
            {
                items.Add(trimmed);
            }
        }

        // Checks the inventory and requirements to see if the item is available.
        private static bool IsAccessItemMet(
            HoverLogicContext context,
            string item
        )
        {
            if (string.Equals(
                    item,
                    "Usable Silkspear",
                    StringComparison.OrdinalIgnoreCase
                ))
            {
                return context.HasSilkSpear;
            }
            if (item != null &&
                item.StartsWith("(", StringComparison.Ordinal) &&
                item.EndsWith(")", StringComparison.Ordinal) &&
                item.IndexOf(" or ", StringComparison.Ordinal) >= 0)
            {
                return item.Substring(1, item.Length - 2)
                    .Split(new[] { " or " }, StringSplitOptions.None)
                    .Any(part => IsAccessItemMet(context, part.Trim()));
            }
            return HasNamedRequirement(
                item,
                context.AbstractValues,
                context.Inventory,
                context.Payload.Dependencies
            );
        }

        // Resolves the conditionals in the logic graph to a logical group to assign to the logic walk / tooltip.
        private static bool TryGetNamedGroup(
            ParsedPayload payload,
            string name,
            out LogicRequirement group
        )
        {
            if (payload.AbstractRequirements.TryGetValue(name, out group))
            {
                return true;
            }
            string canonicalLocationName =
                LocationSet.GetCanonicalLocationName(name);
            return !string.IsNullOrWhiteSpace(canonicalLocationName) &&
                   payload.Requirements.TryGetValue(
                       canonicalLocationName,
                       out group
                   );
        }

        // This checks if the name is a room graph reference for classifying adjacent room walks.
        private static bool IsRoomGraphReference(string name)
        {
            return !string.IsNullOrWhiteSpace(name) &&
                   (name.StartsWith(
                        RoomNodePrefix,
                        StringComparison.OrdinalIgnoreCase
                    ) ||
                    name.StartsWith(
                        RoomEventPrefix,
                        StringComparison.OrdinalIgnoreCase
                    ));
        }

        // Formats the amount of items required for the tooltip. If there's only one, it's just the item.
        private static string FormatItemCount(LogicItemCount itemCount)
        {
            if (itemCount?.Items == null)
            {
                return string.Empty;
            }
            List<string> items = itemCount.Items
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name.Trim())
                .ToList();
            if (items.Count == 0)
            {
                return string.Empty;
            }
            string names = items.Count == 1
                ? items[0]
                : "(" + string.Join(" or ", items) + ")";
            int minimum = Math.Max(0, itemCount.Minimum);
            return minimum <= 1 ? names : names + " x" + minimum;
        }

        internal static void PreparePayload(SaveState state)
        {
            GetPayload(state);
        }

        private static ParsedPayload GetPayload(SaveState state)
        {
            string json = state?.mapLogicPayloadJson ?? string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }
            if (string.Equals(json, cachedJson, StringComparison.Ordinal))
            {
                cachedJson = json;
                return cachedPayload;
            }

            cachedJson = json;
            cachedPayload = null;
            try
            {
                LogicPayload payload =
                    JsonConvert.DeserializeObject<LogicPayload>(json);
                if (payload?.Requirements == null ||
                    payload.Requirements.Count == 0 ||
                    payload.AbstractRequirements == null ||
                    payload.AbstractRequirements.Count == 0 ||
                    payload.LogicItemDependencies == null ||
                    payload.Requirements.Values.Any(group =>
                        group?.Alternatives == null) ||
                    payload.AbstractRequirements.Values.Any(group =>
                        group?.Alternatives == null))
                {
                    return null;
                }
                foreach (var marker in JournalRandomization.MarkerSources)
                {
                    if (!payload.Requirements.TryGetValue(marker.Value.Location, out var original)) continue;
                    payload.Requirements[marker.Key] = new LogicRequirement {
                        LogicUnknown = original.LogicUnknown,
                        Alternatives = new List<LogicRequirement> { new LogicRequirement {
                            AllOf = marker.Value.Events.ToList(),
                            RequiredLocations = new List<string> { marker.Value.Location }
                        } }
                    };
                }
                foreach (var marker in EnemySoulMapMarkers.Sources)
                {
                    if (!payload.Requirements.TryGetValue(marker.Value.Location, out var original)) continue;
                    string room = RoomNodePrefix + marker.Value.Room + "#";
                    var alternatives = original.Alternatives.Where(rule =>
                        rule.AllOf?.Any(name => name.StartsWith(room, StringComparison.Ordinal)) == true).ToList();
                    payload.Requirements[marker.Key] = new LogicRequirement {
                        LogicUnknown = original.LogicUnknown || alternatives.Count == 0,
                        Alternatives = alternatives
                    };
                }
                cachedPayload = new ParsedPayload(payload);
                loggedPayloadFailure = false;
            }
            catch (Exception ex)
            {
                if (!loggedPayloadFailure)
                {
                    loggedPayloadFailure = true;
                    RandomizerPlugin.Log?.LogWarning(
                        "[RANDOMIZER] The room's check-map logic payload " +
                        "could not be read; marker reachability will remain " +
                        "neutral: " + ex.Message
                    );
                }
            }
            return cachedPayload;
        }

        private static Dictionary<string, LogicRequirement>
            CanonicalizeLocationKeys(
                Dictionary<string, LogicRequirement> source
            )
        {
            Dictionary<string, LogicRequirement> result =
                new Dictionary<string, LogicRequirement>(
                    StringComparer.OrdinalIgnoreCase
                );
            if (source == null)
            {
                return result;
            }

            foreach (KeyValuePair<string, LogicRequirement> entry in source)
            {
                string canonicalName =
                    LocationSet.GetCanonicalLocationName(entry.Key);
                if (!string.IsNullOrWhiteSpace(canonicalName))
                {
                    result[canonicalName] = entry.Value;
                }
            }
            return result;
        }

        private static Dictionary<string, List<string>>
            CanonicalizeDependencyKeys(
                Dictionary<string, List<string>> source
            )
        {
            Dictionary<string, List<string>> result =
                new Dictionary<string, List<string>>(
                    StringComparer.OrdinalIgnoreCase
                );
            if (source == null)
            {
                return result;
            }

            foreach (KeyValuePair<string, List<string>> entry in source)
            {
                string canonicalName =
                    ItemSet.GetCanonicalItemName(entry.Key);
                result[canonicalName] = (entry.Value ?? new List<string>())
                    .Select(ItemSet.GetCanonicalItemName)
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .ToList();
            }
            return result;
        }

        private static Dictionary<string, int> BuildInventoryCounts(
            SaveState state
        )
        {
            Dictionary<string, int> counts =
                new Dictionary<string, int>(
                    StringComparer.OrdinalIgnoreCase
                );

            if (state != null && !state.divingBellKeyRandomization)
                SetMinimumCount(counts, "Diving Bell Key", 1);

            Archipelago archipelago = Archipelago.Instance;
            IReadOnlyDictionary<string, int> receivedCounts =
                archipelago?.GetReceivedItemCounts();
            if (receivedCounts != null)
            {
                foreach (KeyValuePair<string, int> entry in receivedCounts)
                {
                    AddCount(counts, entry.Key, entry.Value);
                }
            }

            if (state?.receivedItems != null)
            {
                foreach (string itemName in state.receivedItems)
                {
                    SetMinimumCount(counts, itemName, 1);
                }
            }

            if (state != null)
            {
                if (state.splitDashAndSprint && state.directionalSwiftStep)
                {
                    if (state.swiftStepLevel >= 1) SetMinimumCount(counts, "Sprint", 1);
                    if (state.swiftStepLevel >= 2)
                        SetMinimumCount(counts, state.swiftStepFirstRight ? "Dash (Right)" : "Dash (Left)", 1);
                    if (state.swiftStepLevel >= 3)
                        SetMinimumCount(counts, state.swiftStepFirstRight ? "Dash (Left)" : "Dash (Right)", 1);
                }
                SetMinimumCount(
                    counts,
                    "Progressive Swift Step",
                    state.swiftStepLevel
                );
                SetMinimumCount(
                    counts,
                    "Progressive Druid's Eyes",
                    state.druidsEyeLevel
                );
                SetMinimumCount(
                    counts,
                    "Progressive Needle Upgrade",
                    state.needleUpgradeLevel
                );
                SetMinimumCount(
                    counts,
                    "Progressive Silkheart",
                    state.silkHeartLevel
                );
                SetMinimumCount(counts, BossSoulState.SethSoul, Math.Min(2, state.GetReceivedItemCount(BossSoulState.SethSoul)));
                SetMinimumCount(counts, "Flea", Math.Min(27, state.GetReceivedItemCount("Flea")));
                SetMinimumCount(counts, "Mask Shard", Math.Min(20, state.GetReceivedItemCount("Mask Shard")));
                SetMinimumCount(counts, "Spool Fragment", Math.Min(18, state.GetReceivedItemCount("Spool Fragment")));
                GameManager gameManager = GameManager.UnsafeInstance;
                PlayerData playerData = gameManager == null
                    ? null
                    : gameManager.playerData;
                if (playerData != null)
                {
                    if (
                        state.GetRandomizationMode(ItemType.NeedleUpgrade) ==
                        RandomizationMode.Vanilla
                    )
                    {
                        SetMinimumCount(
                            counts,
                            "Progressive Needle Upgrade",
                            Math.Max(0, playerData.nailUpgrades)
                        );
                    }

                    AddNativeMajorKeys(counts, state, playerData);

                    SetMinimumCount(
                        counts,
                        "Progressive Crafting Kit",
                        playerData.ToolKitUpgrades
                    );
                    SetMinimumCount(
                        counts,
                        "Progressive Tool Pouch",
                        playerData.ToolPouchUpgrades
                    );
                    SetMinimumCount(
                        counts,
                        "Mossberry",
                        GetPersistedMossberryCount(playerData)
                    );
                    SetMinimumCount(
                        counts,
                        "Pollip Heart",
                        GetPersistedPollipHeartCount(playerData)
                    );
                    SetMinimumCount(
                        counts,
                        "Pale Oil",
                        GetPersistedPaleOilCount(playerData, state)
                    );
                }
                AddNativeSkillState(counts, state);
                AddNativeEquipmentState(counts, state);
                AddNativeWorldState(counts, state);
            }
            return counts;
        }

        private static void AddNativeMajorKeys(
            Dictionary<string, int> counts,
            SaveState state,
            PlayerData playerData
        )
        {
            if (state.IsRandomized(ItemType.MajorKey)) return;
            SetIfTrue(counts, "Key of Indolent", playerData.HasSlabKeyA);
            SetIfTrue(counts, "Key of Heretic", playerData.HasSlabKeyB);
            SetIfTrue(counts, "White Key", playerData.collectedWardKey);
            SetIfTrue(counts, "Surgeon's Key", playerData.collectedWardBossKey);
        }

        private static int GetPersistedCollectableCount(
            PlayerData playerData,
            string assetName,
            int maximum
        )
        {
            if (playerData?.Collectables == null || maximum <= 0)
            {
                return 0;
            }

            CollectableItemsData.Data data =
                playerData.Collectables.GetData(assetName);
            long count =
                (long)Math.Max(0, data.Amount) +
                Math.Max(0, data.AmountWhileHidden);
            return (int)Math.Min(maximum, count);
        }

        private static int GetPersistedMossberryCount(
            PlayerData playerData
        )
        {
            int count = GetPersistedCollectableCount(
                playerData,
                "Mossberry",
                MaxMossberryCount
            );

            count += Math.Max(0, Math.Min(3, playerData.druidMossBerriesSold));
            bool firstTrade = playerData.Tools?.GetData("Mosscreep Tool 1").IsUnlocked == true;
            bool finalTrade = playerData.Tools?.GetData("Mosscreep Tool 2").IsUnlocked == true;
            if (firstTrade || finalTrade) count += 3;
            if (finalTrade) count += 1;

            return Math.Min(MaxMossberryCount, count);
        }

        private static int GetPersistedPaleOilCount(
            PlayerData playerData,
            SaveState state
        )
        {
            int count = GetPersistedCollectableCount(
                playerData,
                "Pale_Oil",
                MaxPaleOilCount
            );

            bool vanillaNeedleUpgrades =
                state.GetRandomizationMode(ItemType.NeedleUpgrade) ==
                RandomizationMode.Vanilla;
            int spentPaleOil = vanillaNeedleUpgrades
                ? Math.Max(
                    0,
                    Math.Min(MaxPaleOilCount, playerData.nailUpgrades - 1)
                )
                : Math.Max(0, Math.Min(MaxPaleOilCount, state.plinneyPaleOilSpent));

            return Math.Min(MaxPaleOilCount, count + spentPaleOil);
        }

        private static int GetPersistedPollipHeartCount(
            PlayerData playerData
        )
        {
            int count = GetPersistedCollectableCount(
                playerData,
                "Shell Flower",
                MaxPollipHeartCount
            );

            bool questCompleted = false;
            if (playerData?.QuestCompletionData != null)
            {
                QuestCompletionData.Completion completion =
                    playerData.QuestCompletionData.GetData(
                        "Shell Flowers"
                    );
                questCompleted = completion.IsCompleted ||
                                 completion.WasEverCompleted;
            }
            if (questCompleted)
            {
                count += MaxPollipHeartCount;
            }

            return Math.Min(MaxPollipHeartCount, count);
        }

        private static void AddNativeSkillState(
            Dictionary<string, int> counts,
            SaveState state
        )
        {
            PlayerData playerData = PlayerData.instance;
            if (!state.IsRandomized(ItemType.Quill) &&
                (state.canUseQuill || (playerData != null && playerData.hasQuill)))
            {
                SetMinimumCount(counts, "Quill", 1);
            }
            if (state.IsRandomized(ItemType.Skill))
            {
                return;
            }

            if (state.canDoubleJump ||
                (playerData != null && playerData.hasDoubleJump))
            {
                SetMinimumCount(counts, "Faydown Cloak", 1);
            }
            if (state.canChargeSlash ||
                (playerData != null && playerData.hasChargeSlash))
            {
                SetMinimumCount(counts, "Needle Strike", 1);
            }
            if (state.canSilkSoar ||
                (playerData != null && playerData.hasSuperJump))
            {
                SetMinimumCount(counts, "Silk Soar", 1);
            }
            if (state.canWallJump ||
                (playerData != null && playerData.hasWalljump))
            {
                SetMinimumCount(counts, "Cling Grip", 1);
            }
            if (state.canBrolly ||
                (playerData != null && playerData.hasBrolly))
            {
                SetMinimumCount(counts, "Drifter's Cloak", 1);
            }
            if (state.splitDashAndSprint)
            {
                SetMinimumCount(
                    counts,
                    "Progressive Swift Step",
                    state.swiftStepLevel
                );
            }
            else if (state.canDash ||
                (playerData != null && playerData.hasDash))
            {
                SetMinimumCount(counts, "Swift Step", 1);
            }
            if (state.canUseHarpoon ||
                (playerData != null && playerData.hasHarpoonDash))
            {
                SetMinimumCount(counts, "Clawline", 1);
            }
            if (state.canUseNeedolin ||
                (playerData != null && playerData.hasNeedolin))
            {
                SetMinimumCount(counts, "Needolin", 1);
            }
        }

        private static void AddNativeEquipmentState(
            Dictionary<string, int> counts,
            SaveState state
        )
        {
            bool needsTools = !state.IsRandomized(ItemType.Tool);
            bool needsCompass = !state.IsRandomized(ItemType.Compass);
            bool needsSpells = !state.IsRandomized(ItemType.Spell);
            bool needsCrests = !state.IsRandomized(ItemType.Crest);
            if (!needsTools && !needsCompass && !needsSpells && !needsCrests)
            {
                return;
            }

            try
            {
                if (needsTools || needsCompass || needsSpells)
                {
                    foreach (ToolItem tool in
                        Resources.FindObjectsOfTypeAll<ToolItem>())
                    {
                        if (tool == null || !tool.IsUnlocked)
                        {
                            continue;
                        }

                        ItemType itemType = Patches.ToolPatches.GetRandomizedItemType(tool);
                        if (state.IsRandomized(itemType))
                        {
                            continue;
                        }

                        SetMinimumCount(
                            counts,
                            (
                                itemType == ItemType.Spell
                                    ? "Spell: "
                                    : "Tool: "
                            ) + tool.name,
                            1
                        );
                    }
                }

                if (needsCrests)
                {
                    foreach (ToolCrest crest in
                        ToolItemManager.GetAllCrests())
                    {
                        if (crest != null &&
                            crest.IsBaseVersion &&
                            crest.IsUnlocked)
                        {
                            SetMinimumCount(
                                counts,
                                CrestNames.GetItemNameFromInternal(
                                    crest.name
                                ),
                                1
                            );
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                RandomizerPlugin.Log?.LogDebug(
                    "[RANDOMIZER] Native equipment was not ready for " +
                    "check-map logic: " + ex.Message
                );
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
                    case "wormways": yield return "Room Node: wormways/wormways-laboratory#room"; break;
                    case "pilgrims_rest": yield return "Room Node: far-fields/far-fields-pilgrims-rest-shop#room"; break;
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

        private static Dictionary<string, bool> GetAbstractRequirements(
            ParsedPayload payload,
            Dictionary<string, int> inventory,
            bool goalCompleted,
            SaveState state
        )
        {
            string checkedSources = GetCheckedLogicSourcesKey(
                payload,
                state
            );
            bool sameContext = ReferenceEquals(payload, cachedAbstractPayload) &&
                goalCompleted == cachedAbstractGoalCompleted &&
                string.Equals(checkedSources, cachedAbstractCheckedSources, StringComparison.Ordinal);
            if (sameContext && HaveEqualInventory(inventory, cachedAbstractInventory))
            {
                foreach (var entry in cachedResolvedInventory)
                    SetMinimumCount(inventory, entry.Key, entry.Value);
                return cachedAbstractValues;
            }

            var inventorySnapshot = new Dictionary<string, int>(inventory, StringComparer.OrdinalIgnoreCase);
            Dictionary<string, bool> abstractValues;
            bool[] completed;
            if (sameContext && cachedAbstractCompleted != null &&
                cachedAbstractInventory.All(entry => CountItem(inventory, entry.Key) >= entry.Value))
            {
                var changedItems = inventory.Where(entry =>
                    entry.Value > CountItem(cachedAbstractInventory, entry.Key)).Select(entry => entry.Key).ToArray();
                foreach (var entry in cachedResolvedInventory)
                {
                    int granted = entry.Value - CountItem(cachedAbstractInventory, entry.Key);
                    if (payload.LogicEvents.Any(e => e.NativeSource && e.Item == entry.Key))
                        SetMinimumCount(inventory, entry.Key, entry.Value);
                    else if (granted > 0) AddCount(inventory, entry.Key, granted);
                }
                abstractValues = new Dictionary<string, bool>(cachedAbstractValues, StringComparer.Ordinal);
                completed = (bool[])cachedAbstractCompleted.Clone();
                var pending = new HashSet<int>();
                foreach (string name in changedItems)
                    if (payload.ItemDependents.TryGetValue(ItemSet.GetCanonicalItemName(name), out var dependents))
                        foreach (int index in dependents)
                            if (!completed[index]) pending.Add(index);
                ResolvePendingRequirements(payload, inventory, inventorySnapshot, goalCompleted, state,
                    abstractValues, completed, pending);
            }
            else
            {
                abstractValues = ResolveFreshRequirements(payload, inventory, goalCompleted, state, out completed);
            }
            cachedAbstractCompleted = completed;

            cachedAbstractPayload = payload;
            cachedAbstractCheckedSources = checkedSources;
            cachedAbstractInventory = inventorySnapshot;
            cachedResolvedInventory = new Dictionary<string, int>(
                inventory,
                StringComparer.OrdinalIgnoreCase
            );
            cachedAbstractValues = abstractValues;
            cachedAbstractGoalCompleted = goalCompleted;
            return cachedAbstractValues;
        }

        private static bool HaveEqualInventory(
            IReadOnlyDictionary<string, int> left,
            IReadOnlyDictionary<string, int> right
        )
        {
            if (left == null || right == null || left.Count != right.Count)
            {
                return false;
            }

            foreach (KeyValuePair<string, int> entry in left)
            {
                if (!right.TryGetValue(entry.Key, out int count) ||
                    count != entry.Value)
                {
                    return false;
                }
            }
            return true;
        }

        private static void AddNativeWorldState(
            Dictionary<string, int> counts,
            SaveState state
        )
        {
            bool needsNativeWorldState =
                !state.IsRandomized(ItemType.MaskShard) ||
                !state.IsRandomized(ItemType.SpoolFragment) ||
                !state.IsRandomized(ItemType.SilkHeart) ||
                !state.IsRandomized(ItemType.Map) ||
                !state.IsRandomized(ItemType.Flea) ||
                !state.IsRandomized(ItemType.Bellway) ||
                !state.IsRandomized(ItemType.Ventrica) ||
                !state.IsRandomized(ItemType.BellShrine);
            if (!needsNativeWorldState)
            {
                return;
            }

            PlayerData playerData = PlayerData.instance;
            if (playerData == null)
            {
                return;
            }

            if (!state.IsRandomized(ItemType.MaskShard))
            {
                int shards = Math.Max(0, Math.Min(20,
                    (playerData.maxHealthBase - 5) * 4 + playerData.heartPieces));
                counts["Mask Shard"] = shards;
            }

            if (!state.IsRandomized(ItemType.SpoolFragment))
                counts["Spool Fragment"] = Math.Max(0, Math.Min(18,
                    (playerData.silkMax - 9) * 2 + playerData.silkSpoolParts));

            if (!state.IsRandomized(ItemType.SilkHeart))
            {
                int silkHeartCount = Math.Max(
                    0,
                    Math.Min(3, playerData.silkRegenMax)
                );
                SetMinimumCount(
                    counts,
                    "Progressive Silkheart",
                    silkHeartCount
                );
            }

            if (!state.IsRandomized(ItemType.Map))
            {
                AddNativeMaps(counts, playerData);
            }
            if (!state.IsRandomized(ItemType.Flea))
            {
                AddNativeFleas(counts, playerData);
            }
            if (!state.IsRandomized(ItemType.Bellway))
            {
                AddNativeBellways(counts, playerData);
            }
            if (!state.IsRandomized(ItemType.Ventrica))
            {
                AddNativeVentrica(counts, playerData);
            }
            if (!state.IsRandomized(ItemType.BellShrine))
            {
                AddNativeBellShrines(counts, playerData);
            }
        }

        private static void AddNativeBellShrines(
            Dictionary<string, int> counts,
            PlayerData playerData
        )
        {
            SetIfTrue(
                counts,
                "Bell: The Marrow",
                playerData.bellShrineBoneForest
            );
            SetIfTrue(
                counts,
                "Bell: Deep Docks",
                playerData.bellShrineWilds
            );
            SetIfTrue(
                counts,
                "Bell: Greymoor",
                playerData.bellShrineGreymoor
            );
            SetIfTrue(
                counts,
                "Bell: Shellwood",
                playerData.bellShrineShellwood
            );
            SetIfTrue(
                counts,
                "Bell: Bellhart",
                playerData.bellShrineBellhart
            );
        }

        private static void AddNativeMaps(
            Dictionary<string, int> counts,
            PlayerData playerData
        )
        {
            SetIfTrue(counts, "Map: Mosslands", playerData.HasMossGrottoMap);
            SetIfTrue(counts, "Map: The Marrow", playerData.HasBoneforestMap);
            SetIfTrue(counts, "Map: Deep Docks", playerData.HasDocksMap);
            SetIfTrue(counts, "Map: Far Fields", playerData.HasWildsMap);
            SetIfTrue(counts, "Map: Wormways", playerData.HasCrawlMap);
            SetIfTrue(
                counts,
                "Map: Hunter's March",
                playerData.HasHuntersNestMap
            );
            SetIfTrue(counts, "Map: Greymoor", playerData.HasGreymoorMap);
            SetIfTrue(counts, "Map: Bellhart", playerData.HasBellhartMap);
            SetIfTrue(counts, "Map: Shellwood", playerData.HasShellwoodMap);
            SetIfTrue(
                counts,
                "Map: Blasted Steps",
                playerData.HasJudgeStepsMap
            );
            SetIfTrue(
                counts,
                "Map: Sinner's Road",
                playerData.HasDustpensMap
            );
            SetIfTrue(counts, "Map: Mount Fay", playerData.HasPeakMap);
            SetIfTrue(
                counts,
                "Map: Sands of Karak",
                playerData.HasCoralMap
            );
            SetIfTrue(counts, "Map: Bilewater", playerData.HasSwampMap);
        }

        private static void AddNativeFleas(
            Dictionary<string, int> counts,
            PlayerData playerData
        )
        {
            SetMinimumCount(counts, "Flea", Math.Max(0, Math.Min(27, playerData.SavedFleasCount)));
            SetIfTrue(
                counts,
                "Flea (Kratt)",
                playerData.CaravanLechSaved
            );
            SetIfTrue(
                counts,
                "Flea (Vog)",
                playerData.MetTroupeHunterWild
            );
            SetIfTrue(
                counts,
                "Flea (Huge Flea)",
                playerData.tamedGiantFlea
            );
        }

        private static void AddNativeBellways(
            Dictionary<string, int> counts,
            PlayerData playerData
        )
        {
            SetIfTrue(
                counts,
                "Bellway: Deep Docks",
                playerData.UnlockedDocksStation
            );
            SetIfTrue(
                counts,
                "Bellway: Far Fields",
                playerData.UnlockedBoneforestEastStation
            );
            SetIfTrue(
                counts,
                "Bellway: Greymoor",
                playerData.UnlockedGreymoorStation
            );
            SetIfTrue(
                counts,
                "Bellway: Bellhart",
                playerData.UnlockedBelltownStation
            );
            SetIfTrue(
                counts,
                "Bellway: Blasted Steps",
                playerData.UnlockedCoralTowerStation
            );
            SetIfTrue(
                counts,
                "Bellway: Grand Bellway",
                playerData.UnlockedCityStation
            );
            SetIfTrue(
                counts,
                "Bellway: The Slab",
                playerData.UnlockedPeakStation
            );
            SetIfTrue(
                counts,
                "Bellway: Shellwood",
                playerData.UnlockedShellwoodStation
            );
            SetIfTrue(
                counts,
                "Bellway: Bilewater",
                playerData.UnlockedShadowStation
            );
            SetIfTrue(
                counts,
                "Bellway: Putrified Ducts",
                playerData.UnlockedAqueductStation
            );
        }

        private static void AddNativeVentrica(
            Dictionary<string, int> counts,
            PlayerData playerData
        )
        {
            SetIfTrue(
                counts,
                "Ventrica: Choral Chambers",
                playerData.UnlockedSongTube
            );
            SetIfTrue(
                counts,
                "Ventrica: Underworks",
                playerData.UnlockedUnderTube
            );
            SetIfTrue(
                counts,
                "Ventrica: Grand Bellway",
                playerData.UnlockedCityBellwayTube
            );
            SetIfTrue(
                counts,
                "Ventrica: High Halls",
                playerData.UnlockedHangTube
            );
            SetIfTrue(
                counts,
                "Ventrica: Songclave",
                playerData.UnlockedEnclaveTube
            );
            SetIfTrue(
                counts,
                "Ventrica: Memorium",
                playerData.UnlockedArboriumTube
            );
        }

        private static Dictionary<string, bool>
            ResolveAbstractRequirements(
                ParsedPayload payload,
                Dictionary<string, int> inventory,
                bool goalCompleted,
                SaveState state
            )
        {
            return ResolveFreshRequirements(payload, inventory, goalCompleted, state, out _);
        }

        private static Dictionary<string, bool> ResolveFreshRequirements(
            ParsedPayload payload, Dictionary<string, int> inventory, bool goalCompleted,
            SaveState state, out bool[] completed,
            Dictionary<string, HashSet<string>> proofs = null)
        {
            Dictionary<string, bool> values =
                payload.AbstractRequirements.Keys.ToDictionary(
                    name => name,
                    name => !string.IsNullOrWhiteSpace(
                        payload.AbstractRequirements[name].CheckedSource) &&
                        IsCheckedLogicSource(
                            state,
                            payload.AbstractRequirements[name].CheckedSource),
                    StringComparer.Ordinal
                );
            foreach (string node in GetWarpNodes(state))
                if (values.ContainsKey(node)) values[node] = true;
            completed = new bool[payload.EvaluationRules.Length];
            ResolvePendingRequirements(payload, inventory, inventory, goalCompleted, state,
                values, completed, Enumerable.Range(0, payload.EvaluationRules.Length), proofs);
            return values;
        }

        private static void ResolvePendingRequirements(
            ParsedPayload payload, Dictionary<string, int> inventory,
            Dictionary<string, int> startingInventory, bool goalCompleted, SaveState state,
            Dictionary<string, bool> values, bool[] completed, IEnumerable<int> initialPending,
            Dictionary<string, HashSet<string>> proofs = null)
        {
            bool hasCrest = CrestItemNames.Any(name => CountItem(startingInventory, name) > 0);
            bool hasSilkSpear = CountItem(startingInventory, "Silkspear") > 0 &&
                NonArchitectCrestItemNames.Any(name => CountItem(startingInventory, name) > 0);
            var activeLocations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var nativeCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < payload.LogicEvents.Count; i++)
                if (payload.LogicEvents[i].NativeSource && completed[payload.AbstractNames.Length + i])
                    AddCount(nativeCounts, payload.LogicEvents[i].Item, 1);
            var pending = new Queue<int>(initialPending);
            var queued = new bool[payload.EvaluationRules.Length];
            foreach (int index in pending) queued[index] = true;
            void Notify(Dictionary<string, int[]> dependents, string name)
            {
                if (!dependents.TryGetValue(name, out var users)) return;
                foreach (int index in users)
                    if (!completed[index] && !queued[index])
                    {
                        queued[index] = true;
                        pending.Enqueue(index);
                    }
            }
            while (pending.Count > 0)
            {
                int index = pending.Dequeue();
                queued[index] = false;
                if (completed[index]) continue;
                bool isEvent = index >= payload.AbstractNames.Length;
                LogicEvent logicEvent = isEvent ? payload.LogicEvents[index - payload.AbstractNames.Length] : null;
                if (!isEvent && payload.AbstractNames[index] == "Event: Act 3 Started" && !IsActThreeActive)
                    continue;
                if (!isEvent && values[payload.AbstractNames[index]])
                {
                    completed[index] = true;
                    continue;
                }
                if (isEvent && !string.IsNullOrWhiteSpace(logicEvent.CheckedSource)
                    ? !IsCheckedLogicSource(state, logicEvent.CheckedSource)
                    : !SatisfiesGroup(payload.EvaluationRules[index], goalCompleted, values, inventory,
                        hasCrest, hasSilkSpear, payload.Requirements, payload.Dependencies, payload.SkipsTier, activeLocations))
                    continue;
                completed[index] = true;
                if (proofs != null)
                {
                    string name = isEvent ? logicEvent.Item : payload.AbstractNames[index];
                    var proof = !string.IsNullOrWhiteSpace(logicEvent?.CheckedSource)
                        ? new HashSet<string>()
                        : TrickProof(payload.EvaluationRules[index], payload, inventory, values, proofs,
                            goalCompleted, hasCrest, hasSilkSpear);
                    if (!isEvent && payload.Tricks.Descriptions.ContainsKey(name)) proof.Add(name);
                    if (proofs.TryGetValue(name, out var prior)) proof.UnionWith(prior);
                    proofs[name] = proof;
                }
                if (isEvent)
                {
                    if (logicEvent.NativeSource)
                    {
                        AddCount(nativeCounts, logicEvent.Item, 1);
                        SetMinimumCount(inventory, logicEvent.Item, CountItem(nativeCounts, logicEvent.Item));
                    }
                    else AddCount(inventory, logicEvent.Item, 1);
                    Notify(payload.ItemDependents, ItemSet.GetCanonicalItemName(logicEvent.Item));
                }
                else
                {
                    string name = payload.AbstractNames[index];
                    values[name] = true;
                    Notify(payload.AbstractDependents, name);
                }
            }
        }

        private static bool SatisfiesGroup(
            LogicRequirement group,
            bool goalCompleted,
            IReadOnlyDictionary<string, bool> abstractValues,
            Dictionary<string, int> inventory,
            bool hasCrest,
            bool hasSilkSpear,
            IReadOnlyDictionary<string, LogicRequirement>
                locationRequirements,
            IReadOnlyDictionary<string, List<string>> dependencies,
            int skipsTier,
            HashSet<string> activeLocations
        )
        {
            if (group == null)
            {
                return false;
            }
            if (group.LogicUnknown)
            {
                return false;
            }
            if (group.Alternatives != null)
            {
                foreach (LogicRequirement alternative in group.Alternatives)
                {
                    if (alternative != null && SatisfiesRequirement(
                        alternative, goalCompleted, abstractValues, inventory,
                        hasCrest, hasSilkSpear, locationRequirements,
                        dependencies, skipsTier, activeLocations))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static IEnumerable<LogicRequirement> GetAlternatives(
            LogicRequirement group
        )
        {
            return (group?.Alternatives ??
                    Enumerable.Empty<LogicRequirement>())
                .Where(alternative => alternative != null);
        }

        private static bool SatisfiesRequirement(
            LogicRequirement requirement,
            bool goalCompleted,
            IReadOnlyDictionary<string, bool> abstractValues,
            Dictionary<string, int> inventory,
            bool hasCrest,
            bool hasSilkSpear,
            IReadOnlyDictionary<string, LogicRequirement>
                locationRequirements,
            IReadOnlyDictionary<string, List<string>> dependencies,
            int skipsTier,
            HashSet<string> activeLocations
        )
        {
            if (requirement == null ||
                requirement.MinimumSkipTier > skipsTier ||
                (requirement.RequireAnyCrest && !hasCrest) ||
                (requirement.RequireSilkSpear && !hasSilkSpear))
            {
                return false;
            }
            if (requirement.AllOf != null)
            {
                foreach (string name in requirement.AllOf)
                {
                    if (!HasNamedRequirement(name, abstractValues, inventory, dependencies))
                        return false;
                }
            }
            if ((requirement.AnyOf != null && requirement.AnyOf.Count > 0) || requirement.MinimumAnyOf != 1)
            {
                int found = 0;
                IEnumerable<string> candidates = requirement.AnyOf ?? Enumerable.Empty<string>();
                if (requirement.MinimumAnyOf != 1)
                    candidates = candidates.Distinct(StringComparer.Ordinal);
                foreach (string name in candidates)
                {
                    if (HasNamedRequirement(name, abstractValues, inventory, dependencies))
                    {
                        if (++found >= requirement.MinimumAnyOf)
                            break;
                    }
                }
                if (found < requirement.MinimumAnyOf)
                    return false;
            }
            if (requirement.RequiredLocations != null)
            {
                foreach (string name in requirement.RequiredLocations)
                {
                    if (!SatisfiesRequiredLocation(
                        name, goalCompleted, abstractValues, inventory,
                        hasCrest, hasSilkSpear, locationRequirements,
                        dependencies, skipsTier, activeLocations))
                        return false;
                }
            }
            if (requirement.ItemCounts != null)
            {
                foreach (LogicItemCount itemCount in requirement.ItemCounts)
                {
                    int count = 0;
                    if (itemCount?.Items != null)
                    {
                        foreach (string name in itemCount.Items)
                            count = checked(count + CountItem(inventory, name));
                    }
                    if (count < Math.Max(0, itemCount?.Minimum ?? 0))
                        return false;
                }
            }
            return true;
        }

        private static bool SatisfiesRequiredLocation(
            string locationName,
            bool goalCompleted,
            IReadOnlyDictionary<string, bool> abstractValues,
            Dictionary<string, int> inventory,
            bool hasCrest,
            bool hasSilkSpear,
            IReadOnlyDictionary<string, LogicRequirement>
                locationRequirements,
            IReadOnlyDictionary<string, List<string>> dependencies,
            int skipsTier,
            HashSet<string> activeLocations
        )
        {
            string canonicalName =
                LocationSet.GetCanonicalLocationName(locationName);
            if (string.IsNullOrWhiteSpace(canonicalName) ||
                locationRequirements == null ||
                !locationRequirements.TryGetValue(
                    canonicalName,
                    out LogicRequirement requirement
                ) ||
                activeLocations == null ||
                !activeLocations.Add(canonicalName))
            {
                return false;
            }

            try
            {
                return SatisfiesGroup(
                    requirement,
                    goalCompleted,
                    abstractValues,
                    inventory,
                    hasCrest,
                    hasSilkSpear,
                    locationRequirements,
                    dependencies,
                    skipsTier,
                    activeLocations
                );
            }
            finally
            {
                activeLocations.Remove(canonicalName);
            }
        }

        private static bool HasNamedRequirement(
            string name,
            IReadOnlyDictionary<string, bool> abstractValues,
            Dictionary<string, int> inventory,
            IReadOnlyDictionary<string, List<string>> dependencies
        )
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }
            if (abstractValues.TryGetValue(name, out bool abstractValue))
            {
                return abstractValue;
            }

            string canonicalName = ItemSet.GetCanonicalItemName(name);
            if ((canonicalName == "Silk Soar" || canonicalName == "Clawline" ||
                 canonicalName == "Faydown Cloak" || canonicalName == "Drifter's Cloak" ||
                 canonicalName == "Needolin" || canonicalName == "Needle Strike") &&
                !CrestItemNames.Any(crest => CountItem(inventory, crest) > 0))
            {
                return false;
            }
            bool dependencyBackedAlias =
                string.Equals(
                    canonicalName,
                    SwiftStepItemName,
                    StringComparison.OrdinalIgnoreCase
                ) &&
                dependencies.TryGetValue(
                    canonicalName,
                    out List<string> aliasDependencies
                ) &&
                aliasDependencies.Count > 0;
            if (CountItem(inventory, canonicalName) <= 0 &&
                !dependencyBackedAlias)
            {
                return false;
            }
            if (!dependencies.TryGetValue(
                    canonicalName,
                    out List<string> itemDependencies
                ))
            {
                return true;
            }

            return itemDependencies
                .Where(dependency =>
                    !string.IsNullOrWhiteSpace(dependency)
                )
                .GroupBy(
                    ItemSet.GetCanonicalItemName,
                    StringComparer.OrdinalIgnoreCase
                )
                .All(group =>
                    abstractValues.TryGetValue(group.Key, out bool met)
                        ? met : CountItem(inventory, group.Key) >= group.Count()
                );
        }

        private static int CountItem(
            IReadOnlyDictionary<string, int> counts,
            string itemName
        )
        {
            if (counts == null || string.IsNullOrWhiteSpace(itemName))
            {
                return 0;
            }
            string canonicalName =
                ItemSet.GetCanonicalItemName(itemName);
            return counts.TryGetValue(canonicalName, out int count)
                ? count
                : 0;
        }

        private static void AddCount(
            Dictionary<string, int> counts,
            string itemName,
            int count
        )
        {
            if (counts == null || string.IsNullOrWhiteSpace(itemName) ||
                count <= 0)
            {
                return;
            }
            string canonicalName =
                ItemSet.GetCanonicalItemName(itemName);
            counts.TryGetValue(canonicalName, out int previousCount);
            counts[canonicalName] = previousCount + count;
        }

        private static void SetMinimumCount(
            Dictionary<string, int> counts,
            string itemName,
            int count
        )
        {
            if (counts == null || string.IsNullOrWhiteSpace(itemName) ||
                count <= 0)
            {
                return;
            }
            string canonicalName =
                ItemSet.GetCanonicalItemName(itemName);
            counts.TryGetValue(canonicalName, out int previousCount);
            counts[canonicalName] = Math.Max(previousCount, count);
        }

        private static void SetIfTrue(
            Dictionary<string, int> counts,
            string itemName,
            bool isAvailable
        )
        {
            if (isAvailable)
            {
                SetMinimumCount(counts, itemName, 1);
            }
        }
    }
}

using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SilksongRandomizer
{
    internal static partial class MapLogicEvaluator
    {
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
            internal readonly string ToolRefillCost;

            internal ParsedPayload(LogicPayload payload)
            {
                Tricks = payload?.Tricks;
                ToolRefillCost = payload?.ToolRefillCost ?? "normal";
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

        private static ParsedPayload GetPayload(SaveState state)
        {
            string json = state?.mapLogicPayloadJson ?? string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                Reset();
                return null;
            }
            if (string.Equals(json, cachedJson, StringComparison.Ordinal))
            {
                cachedJson = json;
                return cachedPayload;
            }

            Reset();
            cachedJson = json;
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
    }
}

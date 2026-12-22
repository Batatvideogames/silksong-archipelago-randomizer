using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

namespace SilksongRandomizer
{
    internal static partial class MapLogicEvaluator
    {
        internal static readonly Color TrickColor = new Color(1f, 0.78f, 0.28f, 1f);

        private sealed class TrickRules
        {
            [JsonProperty("requirements")]
            internal Dictionary<string, LogicRequirement> Requirements { get; set; }
            [JsonProperty("descriptions")]
            internal Dictionary<string, string> Descriptions { get; set; }
        }

        private static ParsedPayload trickSource, trickPayload;
        private static Dictionary<string, int> trickInput;
        private static string trickCheckedSources;
        private static bool trickGoalCompleted;
        private static HoverLogicContext trickContext;
        private static Dictionary<string, HashSet<string>> trickProofs;

        private static HoverLogicContext GetTrickContext(SaveState state, ParsedPayload source)
        {
            if (source.Tricks?.Requirements == null || source.Tricks.Descriptions == null)
                return null;
            if (!ReferenceEquals(source, trickSource))
            {
                var requirements = new Dictionary<string, LogicRequirement>(source.AbstractRequirements);
                foreach (var entry in source.Tricks.Requirements) requirements[entry.Key] = entry.Value;
                trickPayload = new ParsedPayload(new LogicPayload
                {
                    Requirements = source.Requirements, AbstractRequirements = requirements,
                    LogicItemDependencies = source.Dependencies, LogicEvents = source.LogicEvents,
                    SkipsTier = source.SkipsTier, ScuttlebraceLogic = true, Tricks = source.Tricks
                });
                trickSource = source;
                trickContext = null;
            }
            var inventory = BuildInventoryCounts(state);
            string checkedSources = GetCheckedLogicSourcesKey(trickPayload, state);
            bool goalCompleted = state?.goalCompleted == true;
            if (trickContext != null && trickGoalCompleted == goalCompleted &&
                trickCheckedSources == checkedSources && HaveEqualInventory(inventory, trickInput))
                return trickContext;
            trickInput = new Dictionary<string, int>(inventory, StringComparer.OrdinalIgnoreCase);
            trickCheckedSources = checkedSources;
            trickGoalCompleted = goalCompleted;
            trickProofs = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            var values = ResolveFreshRequirements(trickPayload, inventory, goalCompleted, state, out _, trickProofs);
            trickContext = new HoverLogicContext
            {
                Payload = trickPayload, Inventory = inventory, AbstractValues = values,
                HasSilkSpear = CountItem(inventory, "Silkspear") > 0 &&
                    NonArchitectCrestItemNames.Any(name => CountItem(inventory, name) > 0)
            };
            return trickContext;
        }

        private static bool TrickGroupMet(LogicRequirement group, HoverLogicContext context) =>
            SatisfiesGroup(group, trickGoalCompleted, context.AbstractValues, context.Inventory,
                CrestItemNames.Any(name => CountItem(context.Inventory, name) > 0), context.HasSilkSpear,
                context.Payload.Requirements, context.Payload.Dependencies, context.Payload.SkipsTier,
                new HashSet<string>(StringComparer.OrdinalIgnoreCase));

        private static void AddTrickLocations(SaveState state, ParsedPayload payload,
            Dictionary<string, MapCheckReachability> results)
        {
            var names = results.Where(entry => entry.Value == MapCheckReachability.Unreachable &&
                !payload.Requirements[entry.Key].LogicUnknown).Select(entry => entry.Key).ToArray();
            if (names.Length == 0) return;
            var context = GetTrickContext(state, payload);
            if (context == null) return;
            foreach (string name in names)
                if (TrickGroupMet(payload.Requirements[name], context)) results[name] = MapCheckReachability.TrickOnly;
        }

        private static IReadOnlyList<LogicTooltipLine> ExplainTricks(SaveState state, ParsedPayload payload,
            LogicRequirement group)
        {
            var result = new List<LogicTooltipLine> { new LogicTooltipLine("Reachable with tricks", TrickColor) };
            var context = GetTrickContext(state, payload);
            if (context == null) return result;
            var proof = TrickProof(group, context.Payload, context.Inventory, context.AbstractValues, trickProofs,
                trickGoalCompleted, CrestItemNames.Any(name => CountItem(context.Inventory, name) > 0), context.HasSilkSpear);
            foreach (string name in proof.OrderBy(name => name, StringComparer.Ordinal))
                if (payload.Tricks.Descriptions.TryGetValue(name, out string description))
                    result.Add(new LogicTooltipLine(description.Replace("Outside your logic. ", ""), TrickColor));
            return result;
        }

        private static HashSet<string> TrickProof(LogicRequirement group, ParsedPayload payload,
            Dictionary<string, int> inventory, Dictionary<string, bool> values,
            Dictionary<string, HashSet<string>> proofs, bool goalCompleted, bool hasCrest, bool hasSilkSpear,
            HashSet<string> visited = null)
        {
            visited ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool Met(LogicRequirement rule) => SatisfiesRequirement(rule, goalCompleted, values, inventory,
                hasCrest, hasSilkSpear, payload.Requirements, payload.Dependencies, payload.SkipsTier,
                new HashSet<string>(StringComparer.OrdinalIgnoreCase));
            HashSet<string> best = null;
            foreach (var rule in GetAlternatives(group).Where(Met))
            {
                var result = new HashSet<string>(StringComparer.Ordinal);
                void Add(string name)
                {
                    if (proofs.TryGetValue(name, out var proof)) result.UnionWith(proof);
                    string canonical = ItemSet.GetCanonicalItemName(name);
                    if (proofs.TryGetValue(canonical, out proof)) result.UnionWith(proof);
                    if (payload.Dependencies.TryGetValue(canonical, out var dependencies))
                        foreach (string dependency in dependencies)
                            if (proofs.TryGetValue(dependency, out proof)) result.UnionWith(proof);
                }
                foreach (string name in rule.AllOf ?? Enumerable.Empty<string>()) Add(name);
                foreach (string name in (rule.AnyOf ?? Enumerable.Empty<string>()).Where(name =>
                    Met(new LogicRequirement { AllOf = new List<string> { name } })).OrderBy(name =>
                    proofs.TryGetValue(name, out var proof) ? proof.Count : 0).Take(Math.Max(1, rule.MinimumAnyOf))) Add(name);
                foreach (var count in rule.ItemCounts ?? Enumerable.Empty<LogicItemCount>())
                    foreach (string name in count.Items ?? Enumerable.Empty<string>())
                        if (CountItem(inventory, name) > 0) Add(name);
                if (rule.RequireAnyCrest)
                    foreach (string name in CrestItemNames.Where(name => CountItem(inventory, name) > 0)) Add(name);
                if (rule.RequireSilkSpear) Add("Silkspear");
                foreach (string name in rule.RequiredLocations ?? Enumerable.Empty<string>())
                {
                    string canonical = LocationSet.GetCanonicalLocationName(name);
                    if (visited.Add(canonical) && payload.Requirements.TryGetValue(canonical, out var required))
                    {
                        result.UnionWith(TrickProof(required, payload, inventory, values, proofs,
                            goalCompleted, hasCrest, hasSilkSpear, visited));
                        visited.Remove(canonical);
                    }
                }
                if (best == null || result.Count < best.Count) best = result;
            }
            return best ?? new HashSet<string>();
        }
    }
}

using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SilksongRandomizer
{
    internal static partial class MapLogicEvaluator
    {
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
    }
}

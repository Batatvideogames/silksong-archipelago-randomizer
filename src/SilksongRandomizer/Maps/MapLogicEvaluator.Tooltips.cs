using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SilksongRandomizer
{
    internal static partial class MapLogicEvaluator
    {
        private sealed class HoverLogicContext
        {
            internal ParsedPayload Payload;
            internal Dictionary<string, int> Inventory;
            internal Dictionary<string, bool> AbstractValues;
            internal bool HasSilkSpear;
            internal readonly Dictionary<(string, MapCheckReachability), IReadOnlyList<LogicTooltipLine>> Lines =
                new Dictionary<(string, MapCheckReachability), IReadOnlyList<LogicTooltipLine>>();
        }

        // Builds the logic tooltip from CollectAccessDelta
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
                    context.Lines[key] = lines;
                    return lines;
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

        // Caches inventory and missing requirements for the tooltips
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

        private static bool TryGetNamedGroup(
            ParsedPayload payload,
            string name,
            out LogicRequirement group
        )
        {
            return payload.AbstractRequirements.TryGetValue(name, out group);
        }
    }
}

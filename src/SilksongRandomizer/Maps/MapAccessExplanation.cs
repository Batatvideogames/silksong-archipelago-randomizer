using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SilksongRandomizer
{
    internal static partial class MapLogicEvaluator
    {
        private sealed class AccessNeed
        {
            internal string Key, Text, Kind;
            internal int Cost;
        }

        private sealed class AccessRoute
        {
            internal readonly Dictionary<string, AccessNeed> Needs = new Dictionary<string, AccessNeed>(StringComparer.Ordinal);
            private int? cost;
            private string signature;
            internal int Cost => cost ?? (cost = Needs.Values.Sum(n => n.Cost)).Value;
            internal string Signature => signature ?? (signature = string.Join("|", Needs.Keys.OrderBy(n => n, StringComparer.Ordinal)));
            internal AccessRoute With(AccessNeed need)
            {
                var result = Merge(this, new AccessRoute());
                if (!result.Needs.TryGetValue(need.Key, out var old) || old.Cost < need.Cost)
                    result.Needs[need.Key] = need;
                return result;
            }
            internal static AccessRoute Merge(AccessRoute left, AccessRoute right)
            {
                var result = new AccessRoute();
                foreach (var need in left.Needs.Values.Concat(right.Needs.Values))
                    if (!result.Needs.TryGetValue(need.Key, out var old) || old.Cost < need.Cost)
                        result.Needs[need.Key] = need;
                return result;
            }
        }

        private sealed class AccessSearch
        {
            private readonly HoverLogicContext context;
            private readonly Dictionary<string, List<AccessRoute>> memo = new Dictionary<string, List<AccessRoute>>(StringComparer.Ordinal);
            private readonly Dictionary<string, bool> met = new Dictionary<string, bool>(StringComparer.Ordinal);
            private readonly HashSet<string> active = new HashSet<string>(StringComparer.Ordinal);
            private int remaining = 64;
            internal AccessSearch(HoverLogicContext context) { this.context = context; }
            private static List<AccessRoute> Empty() => new List<AccessRoute> { new AccessRoute() };
            private static List<AccessRoute> Need(string key, string text, string kind = "Need", int cost = 1) =>
                new List<AccessRoute> { new AccessRoute().With(new AccessNeed { Key = key, Text = text, Kind = kind, Cost = cost }) };
            private bool Met(string name)
            {
                if (!met.TryGetValue(name, out bool value))
                    met[name] = value = HasNamedRequirement(name, context.AbstractValues, context.Inventory, context.Payload.Dependencies);
                return value;
            }
            private static List<AccessRoute> Best(IEnumerable<AccessRoute> routes)
            {
                var best = new List<AccessRoute>();
                foreach (var route in routes.GroupBy(r => r.Signature).Select(g => g.OrderBy(r => r.Cost).First())
                    .OrderBy(r => r.Cost).ThenBy(r => r.Needs.Count).ThenBy(r => r.Signature, StringComparer.Ordinal))
                {
                    if (best.Any(other => other.Needs.All(n => route.Needs.TryGetValue(n.Key, out var need) && need.Cost >= n.Value.Cost))) continue;
                    best.Add(route);
                    if (best.Count == 3) break;
                }
                return best;
            }
            private static List<AccessRoute> Both(List<AccessRoute> left, List<AccessRoute> right) =>
                Best(left.SelectMany(a => right.Select(b => AccessRoute.Merge(a, b))));

            internal List<AccessRoute> Group(LogicRequirement group, string owner = "", int depth = 0)
            {
                if (group == null || group.LogicUnknown) return new List<AccessRoute>();
                if (depth > 6 || --remaining < 0) return Frontier(owner);
                var routes = new List<AccessRoute>();
                foreach (var rule in GetAlternatives(group))
                {
                    var expanded = Rule(rule, owner, depth + 1);
                    routes.AddRange(expanded);
                }
                var best = Best(routes);
                if (string.IsNullOrEmpty(owner) || best.Count == 0) return best;
                var concise = best.Where(route => route.Needs.Count <= 4).ToList();
                return concise.Count > 0 ? concise : Frontier(owner);
            }

            private string Label(string name)
            {
                if (name.StartsWith("Room Node: ", StringComparison.Ordinal) && !AccessLabels.Value.ContainsKey(name) &&
                    TryGetNamedGroup(context.Payload, name, out var group))
                {
                    var targets = GetAlternatives(group).SelectMany(rule => rule.AllOf ?? Enumerable.Empty<string>())
                        .Where(n => n.StartsWith("Room Node: ", StringComparison.Ordinal) && AccessLabels.Value.ContainsKey(n)).Distinct().ToArray();
                    if (targets.Length == 1) return AccessLabel(targets[0]);
                }
                return AccessLabel(name);
            }

            private List<AccessRoute> Frontier(string name) => string.IsNullOrEmpty(name) ?
                new List<AccessRoute>() : Need(name, Label(name),
                    name.StartsWith("Room Node: ", StringComparison.Ordinal) || name.StartsWith("Path: ", StringComparison.Ordinal) ? "Reach" :
                    name.StartsWith("Room Event: ", StringComparison.Ordinal) ? "Complete" :
                    name.StartsWith("Boss: ", StringComparison.Ordinal) || name.StartsWith("Journal encounter: ", StringComparison.Ordinal) ? "Defeat" :
                    name.StartsWith("Combat: ", StringComparison.Ordinal) ? "Combat" : "Need", 8);

            private List<AccessRoute> Named(string name, int depth)
            {
                if (Met(name)) return Empty();
                if (name.StartsWith("Option: ", StringComparison.Ordinal)) return new List<AccessRoute>();
                if (name.StartsWith("Act: ", StringComparison.Ordinal)) return Need(name, name.Replace(":", ""), "Reach");
                if (memo.TryGetValue(name, out var cached)) return cached;
                if (!active.Add(name)) return new List<AccessRoute>();
                List<AccessRoute> result;
                if (TryGetNamedGroup(context.Payload, name, out var group))
                {
                    result = Group(group, name, depth);
                    if (name.StartsWith("Combat: ", StringComparison.Ordinal))
                        result = result.Select(route => {
                            var copy = new AccessRoute();
                            foreach (var need in route.Needs.Values)
                                copy = copy.With(new AccessNeed { Key = need.Key, Text = need.Text,
                                    Kind = need.Kind == "Need" ? "Combat" : need.Kind, Cost = need.Cost });
                            return copy;
                        }).ToList();
                    if (group.CheckedSource != null)
                        result = result.Select(route => route.With(new AccessNeed { Key = "source:" + group.CheckedSource,
                            Text = AccessLabel(group.CheckedSource), Kind = group.CheckedSource.StartsWith("Boss: ", StringComparison.Ordinal) ? "Defeat" : "Complete", Cost = 1 })).ToList();
                }
                else
                {
                    string item = ItemSet.GetCanonicalItemName(name);
                    context.Payload.Dependencies.TryGetValue(item, out var required);
                    bool alias = item == SwiftStepItemName && required != null && required.Count > 0;
                    result = alias || CountItem(context.Inventory, item) > 0 ? Empty() : Need(item, AccessLabel(item));
                    if (required != null)
                        foreach (var dependency in required.GroupBy(ItemSet.GetCanonicalItemName))
                            result = Both(result, dependency.Count() == 1 ? Named(dependency.Key, depth + 1) :
                                Count(new LogicItemCount { Items = new List<string> { dependency.Key }, Minimum = dependency.Count() }));
                    if (new[] { "Silk Soar", "Clawline", "Faydown Cloak", "Drifter's Cloak", "Needolin", "Needle Strike" }.Contains(item))
                        result = Both(result, Crests(CrestItemNames));
                }
                active.Remove(name);
                if (result.Count > 0) memo[name] = result;
                return result;
            }

            private List<AccessRoute> Crests(IEnumerable<string> names)
            {
                var crests = names.Distinct().ToArray();
                if (crests.Any(Met)) return Empty();
                string label = new HashSet<string>(crests).SetEquals(CrestItemNames) ? "a usable crest" :
                    new HashSet<string>(crests).SetEquals(CrestItemNames.Where(n => n != "Crest: Shaman")) ? "a usable non-Shaman crest" :
                    new HashSet<string>(crests).SetEquals(CrestItemNames.Where(n => n != "Crest: Architect")) ? "a usable non-Architect crest" :
                    string.Join(" or ", crests.Select(AccessLabel));
                return Need(string.Join("|", crests.OrderBy(n => n)), label);
            }

            private List<AccessRoute> Count(LogicItemCount count)
            {
                var names = (count.Items ?? new List<string>()).ToArray();
                int have = names.Sum(n => CountItem(context.Inventory, n));
                if (have >= count.Minimum) return Empty();
                string label = string.Join(" + ", names.Select(AccessLabel));
                return Need("count:" + string.Join("|", names.OrderBy(n => n)),
                    label + " (" + have + "/" + count.Minimum + ")", "Need", count.Minimum - have);
            }

            private List<AccessRoute> Rule(LogicRequirement rule, string owner, int depth)
            {
                if (rule.MinimumSkipTier > context.Payload.SkipsTier) return new List<AccessRoute>();
                var result = Empty();
                foreach (string name in rule.AllOf ?? Enumerable.Empty<string>()) result = Both(result, Named(name, depth));
                var choices = (rule.AnyOf ?? new List<string>()).Distinct().ToArray();
                int missing = rule.MinimumAnyOf - choices.Count(Met);
                if ((choices.Length > 0 || rule.MinimumAnyOf != 1) && missing > 0)
                {
                    List<AccessRoute> any;
                    if (rule.MinimumAnyOf > choices.Length) return new List<AccessRoute>();
                    if (rule.MinimumAnyOf > 1)
                    {
                        string progress = " (" + (rule.MinimumAnyOf - missing) + "/" + rule.MinimumAnyOf + ")";
                        bool items = choices.All(n => !context.Payload.AbstractRequirements.ContainsKey(n));
                        string label = items ? "any " + rule.MinimumAnyOf + " of " + string.Join(", ", choices.Select(AccessLabel)) :
                            string.IsNullOrEmpty(owner) ? "requirements" : AccessLabel(owner);
                        any = Need("quota:" + string.Join("|", choices.OrderBy(n => n)), label + progress,
                            items ? "Need" : "Reach", missing);
                    }
                    else if (choices.All(n => CrestItemNames.Contains(n))) any = Crests(choices);
                    else any = Best(choices.SelectMany(n => Named(n, depth)));
                    result = Both(result, any);
                }
                if (rule.RequireAnyCrest) result = Both(result, Crests(CrestItemNames));
                if (rule.RequireSilkSpear)
                {
                    result = Both(result, Named("Silkspear", depth));
                    result = Both(result, Crests(NonArchitectCrestItemNames));
                }
                foreach (var count in rule.ItemCounts ?? Enumerable.Empty<LogicItemCount>()) result = Both(result, Count(count));
                foreach (string location in rule.RequiredLocations ?? Enumerable.Empty<string>())
                {
                    string canonical = LocationSet.GetCanonicalLocationName(location);
                    if (!context.Payload.Requirements.TryGetValue(canonical, out var required)) return new List<AccessRoute>();
                    if (!active.Add("location:" + canonical)) return new List<AccessRoute>();
                    result = Both(result, Group(required, canonical, depth));
                    active.Remove("location:" + canonical);
                }
                return result;
            }
        }

        private static readonly Lazy<Dictionary<string, string>> AccessLabels = new Lazy<Dictionary<string, string>>(() => {
            var result = BundledMapLogic.ExplanationNames?.Properties().ToDictionary(p => p.Name, p => (string)p.Value)
                ?? new Dictionary<string, string>();
            foreach (var room in BundledMapLogic.RoomGeometry["rooms"])
                foreach (var node in room["nodes"])
                    result["Room Node: " + (string)node["id"]] = (string)room["name"] + " / " + (string)node["name"];
            foreach (var enemy in EnemySoulState.Catalogue)
                foreach (var room in BundledMapLogic.RoomGeometry["rooms"])
                {
                    string scene = ((string)room["in_game_id"] ?? "").ToLowerInvariant();
                    if (enemy["journal"]?["scene_sources"]?[scene] != null)
                        result["Journal encounter: " + (string)enemy["name"] + "@" + scene] =
                            (string)enemy["name"] + " in " + (string)room["name"];
                }
            return result;
        });

        private static string AccessLabel(string name)
        {
            if (AccessLabels.Value.TryGetValue(name, out string label)) return label;
            int silkEnd = name.IndexOf("): ", StringComparison.Ordinal);
            if (name.StartsWith("Silk (", StringComparison.Ordinal) && silkEnd > 6)
                return name.Substring(6, silkEnd - 6) + " silk at " + AccessLabel("Room Node: " + name.Substring(silkEnd + 3));
            foreach (string prefix in new[] { "Boss: ", "Event: ", "Capability: ", "Directional: ", "Journal quota: ", "Journal encounter: ", "Combat: ", "Path: ", "Entrance landing: " })
                if (name.StartsWith(prefix, StringComparison.Ordinal)) return name.Substring(prefix.Length);
            if (name.StartsWith("Room Event: ", StringComparison.Ordinal)) return "event completion";
            if (name.StartsWith("Room Node: ", StringComparison.Ordinal)) return "room access";
            return name;
        }

        private static List<LogicTooltipLine> CollectAccessDelta(HoverLogicContext context, LogicRequirement group)
        {
            var routes = new AccessSearch(context).Group(group);
            var lines = new List<LogicTooltipLine>();
            if (routes.Count == 0)
            {
                lines.Add(new LogicTooltipLine("Route details unavailable", NeedLogicColor));
                return lines;
            }
            var selected = routes.Take(2).ToArray();
            var common = selected.Length == 2 ? selected[0].Needs.Values.Where(need =>
                selected[1].Needs.TryGetValue(need.Key, out var other) && need.Text == other.Text && need.Kind == other.Kind).ToArray() : Array.Empty<AccessNeed>();
            void AddNeeds(IEnumerable<AccessNeed> needs)
            {
                foreach (var kind in needs.GroupBy(n => n.Kind))
                    lines.Add(new LogicTooltipLine(kind.Key + ": " + string.Join(", ", kind.Select(n => n.Text)), NeedLogicColor));
            }
            AddNeeds(common);
            for (int index = 0; index < selected.Length; index++)
            {
                if (index > 0) lines.Add(new LogicTooltipLine("Other route", Color.white));
                else if (common.Length > 0) lines.Add(new LogicTooltipLine("Route", Color.white));
                AddNeeds(selected[index].Needs.Values.Where(need => !common.Any(shared => shared.Key == need.Key)));
            }
            return lines;
        }
    }
}

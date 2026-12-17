using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace SilksongRandomizer.Patches
{
    internal static class ToolRefillPatches
    {
        [ThreadStatic]
        private static bool benchRefill;

        private static readonly Func<List<ToolItem>> EquippedTools =
            AccessTools.MethodDelegate<Func<List<ToolItem>>>(AccessTools.Method(typeof(ToolItemManager), "GetCurrentEquippedTools"));

        private static bool IsFree(ToolItem tool) => benchRefill &&
            tool.Type == ToolItemType.Red &&
            tool.ReplenishResource == ToolItem.ReplenishResources.Shard &&
            MapLogicEvaluator.HasFreeToolRefill(SaveState.Instance, tool.name);

        [HarmonyPatch(typeof(ToolItemManager), nameof(ToolItemManager.TryReplenishTools))]
        private static class BenchRefill
        {
            private static void Prefix(bool doReplenish, ToolItemManager.ReplenishMethod method, out bool __state)
            {
                __state = benchRefill;
                benchRefill = SaveState.Instance?.IsRoomBound == true &&
                    (method == ToolItemManager.ReplenishMethod.Bench || method == ToolItemManager.ReplenishMethod.BenchSilent);
                if (!benchRefill || !doReplenish) return;
                var tools = EquippedTools();
                if (tools == null) return;
                foreach (var tool in tools)
                    if (tool is ToolItemStatesLiquid liquid && IsFree(tool)) liquid.RefillRefills(false);
            }

            private static void Finalizer(bool __state) => benchRefill = __state;
        }

        [HarmonyPatch]
        private static class RefillCost
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(ToolItem), nameof(ToolItem.TryReplenishSingle));
                yield return AccessTools.Method(typeof(ToolItemStatesLiquid), nameof(ToolItemStatesLiquid.TryReplenishSingle));
            }

            private static void Postfix(ToolItem __instance, ref float outCost)
            {
                if (IsFree(__instance)) outCost = 0;
            }
        }

        [HarmonyPatch(typeof(ToolItemStatesLiquid), nameof(ToolItemStatesLiquid.HasInfiniteRefills), MethodType.Getter)]
        private static class LiquidRefills
        {
            private static void Postfix(ToolItemStatesLiquid __instance, ref bool __result)
            {
                if (IsFree(__instance)) __result = true;
            }
        }

        [HarmonyPatch(typeof(ToolItemStatesLiquid), nameof(ToolItemStatesLiquid.LiquidSavedData), MethodType.Getter)]
        private static class FleaBrewBenchRefill
        {
            private static void Postfix(ToolItemStatesLiquid __instance, ref ToolItemLiquidsData.Data __result)
            {
                var state = SaveState.Instance;
                if (benchRefill && __instance.name == ConsumableToolPatches.FleaBrewItemName &&
                    state?.IsRandomized(ItemType.Tool) == true &&
                    state.receivedItems.Contains(ConsumableToolPatches.FleaBrewItemName))
                    __result.RefillsLeft = Math.Max(__result.RefillsLeft, __instance.RefillsMax);
            }
        }
    }
}

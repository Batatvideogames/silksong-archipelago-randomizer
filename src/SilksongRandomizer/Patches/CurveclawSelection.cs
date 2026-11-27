using System;
using System.Linq;
using HarmonyLib;

namespace SilksongRandomizer.Patches
{
    internal static class CurveclawSelection
    {
        internal static int GetSelectedLevel(SaveState state)
        {
            int owned = Math.Max(0, Math.Min(2, state.curveclawLevel));
            return owned == 2 && state.selectedCurveclawLevel == 1 ? 1 : owned;
        }

        internal static bool CanTransform(ToolItem tool)
        {
            SaveState state = SaveState.Instance;
            return state?.IsRoomBound == true && state.IsRandomized(ItemType.Tool) &&
                state.curveclawLevel >= 2 && tool != null &&
                (tool.name == "Curve Claws" || tool.name == "Curve Claws Upgraded");
        }

        internal static bool TryTransform(ToolItem source)
        {
            if (!CanTransform(source) || PlayerData.instance == null) return false;
            SaveState state = SaveState.Instance;
            int next = GetSelectedLevel(state) == 1 ? 2 : 1;
            ToolItem target = ToolItemManager.GetToolByName(next == 1 ? "Curve Claws" : "Curve Claws Upgraded");
            if (target == null) return false;
            int remaining = Math.Max(0, source.SavedData.AmountLeft);
            var data = target.SavedData;
            data.AmountLeft = remaining;
            target.SavedData = data;
            var persistent = PlayerData.instance.Tools.GetData(target.name);
            persistent.AmountLeft = remaining;
            PlayerData.instance.Tools.SetData(target.name, persistent);
            state.selectedCurveclawLevel = next;
            foreach (string crest in PlayerData.instance.ToolEquips.GetValidNames())
            {
                var slots = PlayerData.instance.ToolEquips.GetData(crest).Slots;
                if (slots == null) continue;
                for (int index = 0; index < slots.Count; index++)
                {
                    var slot = slots[index];
                    if (slot.EquippedTool != source.name) continue;
                    slot.EquippedTool = target.name;
                    slots[index] = slot;
                }
            }
            ItemGrants.SynchronizeProgressiveToolPair(next == 1 ? target : source, next == 2 ? target : source, next);
            return true;
        }

        [HarmonyPatch(typeof(ToolItem), nameof(ToolItem.DisplayTogglePrompt), MethodType.Getter)]
        private static class TransformPrompt
        {
            private static void Postfix(ToolItem __instance, ref bool __result)
            {
                if (CanTransform(__instance)) __result = true;
            }
        }

        [HarmonyPatch(typeof(ToolItem), nameof(ToolItem.CanToggle), MethodType.Getter)]
        private static class TransformAvailable
        {
            private static void Postfix(ToolItem __instance, ref bool __result)
            {
                if (CanTransform(__instance)) __result = true;
            }
        }

        [HarmonyPatch(typeof(ToolItem), nameof(ToolItem.CustomToggleText), MethodType.Getter)]
        private static class TransformLabel
        {
            private static void Postfix(ToolItem __instance, ref string __result)
            {
                if (CanTransform(__instance)) __result = "Transform";
            }
        }

        [HarmonyPatch(typeof(ToolItem), nameof(ToolItem.DoToggle))]
        private static class TransformTool
        {
            private static bool Prefix(ToolItem __instance, ref bool didChangeVisually, ref bool __result)
            {
                if (!CanTransform(__instance)) return true;
                __result = TryTransform(__instance);
                didChangeVisually = __result;
                return false;
            }
        }

        [HarmonyPatch(typeof(InventoryItemToolBase), "DoExtraPress")]
        private static class FollowTransformedTool
        {
            private static void Prefix(InventoryItemToolBase __instance, out bool __state)
            {
                __state = CanTransform(__instance.ItemData);
            }

            private static void Postfix(InventoryItemToolBase __instance, bool __result, bool __state)
            {
                if (!__result || !__state) return;
                var manager = __instance.GetComponentInParent<InventoryItemToolManager>();
                if (manager == null) return;
                string name = GetSelectedLevel(SaveState.Instance) == 1 ? "Curve Claws" : "Curve Claws Upgraded";
                ToolItem tool = ToolItemManager.GetToolByName(name);
                foreach (var slot in manager.GetComponentsInChildren<InventoryToolCrestSlot>(true))
                    if (CanTransform(slot.EquippedItem) && slot.EquippedItem != tool)
                        slot.SetEquipped(tool, false, false);
                manager.UpdateList();
                manager.RefreshTools();
                if (!(__instance is InventoryItemTool))
                {
                    manager.SetDisplay(__instance);
                    return;
                }
                var target = manager.GetComponentsInChildren<InventoryItemTool>(true)
                    .FirstOrDefault(item => item.gameObject.activeInHierarchy && item.ItemData == tool);
                if (target != null) manager.SetSelected(target, null);
            }
        }
    }
}

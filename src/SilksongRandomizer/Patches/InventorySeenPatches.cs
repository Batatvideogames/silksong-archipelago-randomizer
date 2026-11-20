using System;
using HarmonyLib;

namespace SilksongRandomizer.Patches
{
    internal static class InventorySeenPatches
    {
        [HarmonyPatch(typeof(ToolItemsData.Data), nameof(ToolItemsData.Data.IsDataRedundant), MethodType.Getter)]
        private static class KeepSeenToolData
        {
            private static void Postfix(ToolItemsData.Data __instance, ref bool __result)
            {
                if (SaveState.Instance?.IsRoomBound == true &&
                    (__instance.HasBeenSeen || __instance.HasBeenSelected))
                    __result = false;
            }
        }

        [HarmonyPatch(typeof(ToolItem), nameof(ToolItem.Unlock), new[] { typeof(Action), typeof(ToolItem.PopupFlags) })]
        private static class KeepSeenOnSourceCollection
        {
            private static void Prefix(ToolItem __instance, out ToolItemsData.Data __state)
            {
                __state = default;
                SaveState state = SaveState.Instance;
                if (state?.IsRoomBound == true &&
                    state.IsRandomized(ToolPatches.GetRandomizedItemType(__instance)) &&
                    __instance.IsUnlockedNotHidden)
                    __state = __instance.SavedData;
            }

            private static void Postfix(ToolItem __instance, ToolItemsData.Data __state)
            {
                if (__state.HasBeenSeen) __instance.HasBeenSeen = true;
                if (__state.HasBeenSelected) __instance.HasBeenSelected = true;
            }
        }
    }
}

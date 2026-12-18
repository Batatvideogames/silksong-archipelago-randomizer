using System;
using System.Linq;
using HarmonyLib;

namespace SilksongRandomizer.Patches
{
    internal static class CloakSelection
    {
        internal static bool IsSelectedNaked => SaveState.Instance?.IsRoomBound == true &&
            SaveState.Instance.selectedCloakMode == 0 && PlayerData.instance != null &&
            PlayerData.instance.CurrentCrestID == "Cloakless" && !PlayerData.instance.IsCurrentCrestTemp;

        internal static int ResolveMode(int selected, bool hasCrest, bool drifters, bool faydown)
        {
            if (!hasCrest) return 0;
            if (selected == 0 || selected == 1) return selected;
            if (selected == 2 && drifters) return 2;
            if (selected == 3 && faydown) return 3;
            return faydown ? 3 : drifters ? 2 : 1;
        }

        internal static int NextMode(int current, bool hasCrest, bool drifters, bool faydown)
        {
            for (int step = 1; step <= 4; step++)
            {
                int next = (current + step) % 4;
                if (next == 0 || (hasCrest && (next == 1 || next == 2 && drifters || next == 3 && faydown)))
                    return next;
            }
            return current;
        }

        private static bool OwnsCrest(ToolCrest crest)
        {
            if (crest == null || crest.name == "Cloakless" || crest == GlobalSettings.Gameplay.CursedCrest) return false;
            SaveState state = SaveState.Instance;
            return state.IsRandomized(ItemType.Crest)
                ? state.receivedItems.Contains(CrestNames.GetItemNameFromInternal(crest.name))
                : crest.IsUnlocked;
        }

        private static ToolCrest RestoreCrest()
        {
            SaveState state = SaveState.Instance;
            foreach (string name in new[] { PlayerData.instance.CurrentCrestID, state.cloakRestoreCrest })
            {
                ToolCrest crest = ToolItemManager.GetCrestByName(name);
                if (OwnsCrest(crest)) return crest;
            }
            return ToolItemManager.GetAllCrests().FirstOrDefault(OwnsCrest);
        }

        private static bool OwnsDrifters => SaveState.Instance.IsRandomized(ItemType.Skill)
            ? SaveState.Instance.canBrolly : PlayerData.instance.hasBrolly;
        private static bool OwnsFaydown => SaveState.Instance.IsRandomized(ItemType.Skill)
            ? SaveState.Instance.canDoubleJump : PlayerData.instance.hasDoubleJump;

        internal static bool AllowsDrifters(bool owned)
        {
            SaveState state = SaveState.Instance;
            return owned && (state?.IsRoomBound != true || state.selectedCloakMode < 0 || state.selectedCloakMode >= 2);
        }

        internal static bool AllowsFaydown(bool owned)
        {
            SaveState state = SaveState.Instance;
            return owned && (state?.IsRoomBound != true || state.selectedCloakMode < 0 || state.selectedCloakMode == 3);
        }

        internal static void Update()
        {
            SaveState state = SaveState.Instance;
            PlayerData data = PlayerData.instance;
            if (state?.IsRoomBound != true || data == null || NakedTrapManager.HasState || data.IsCurrentCrestTemp ||
                !StartingCrestFix.IsCrestRuntimeReady() || !GameManager.instance.IsGameplayScene() ||
                GameManager.instance.IsInSceneTransition || data.IsAnyCursed || data.HasStoredMemoryState ||
                SlabCaptureWarpSafety.IsActiveSlabCaptureCrest(data) || HeroController.instance.cState == null ||
                HeroController.instance.cState.dead || HeroController.instance.cState.hazardDeath) return;
            if (state.selectedCloakMode == 0 && data.CurrentCrestID != "Cloakless")
            {
                ToolCrest current = ToolItemManager.GetCrestByName(data.CurrentCrestID);
                if (OwnsCrest(current)) state.cloakRestoreCrest = current.name;
                ToolPatches.SetRandomizerCrest(GlobalSettings.Gameplay.CloaklessCrest, false);
            }
        }

        internal static bool TryCycle()
        {
            SaveState state = SaveState.Instance;
            PlayerData data = PlayerData.instance;
            if (state?.IsRoomBound != true || data == null || !StartingCrestFix.IsCrestRuntimeReady() ||
                data.IsCurrentCrestTemp || data.IsAnyCursed || data.HasStoredMemoryState ||
                NakedTrapManager.HasState || TrapManager.IsCursedCrestActive ||
                SlabCaptureWarpSafety.IsActiveSlabCaptureCrest(data)) return false;
            ToolCrest restore = RestoreCrest();
            int current = data.CurrentCrestID == "Cloakless" ? 0 :
                ResolveMode(state.selectedCloakMode, restore != null, OwnsDrifters, OwnsFaydown);
            int next = NextMode(current, restore != null, OwnsDrifters, OwnsFaydown);
            if (next == current) return false;
            ToolCrest target = next == 0 ? GlobalSettings.Gameplay.CloaklessCrest : restore;
            if (target == null) return false;
            if (restore != null) state.cloakRestoreCrest = restore.name;
            if (!ToolPatches.SetRandomizerCrest(target, false)) return false;
            state.selectedCloakMode = next;
            CollectableItemManager.IncrementVersion();
            return true;
        }

        [HarmonyPatch(typeof(InventoryItemManager), nameof(InventoryItemManager.SubmitButtonSelected))]
        private static class CycleCloak
        {
            private static bool Prefix(InventoryItemManager __instance, ref bool ___isSubmitHeld, ref bool __result)
            {
                if (__instance.IsActionsBlocked || !(__instance.CurrentSelected is InventoryItemCollectable selected) ||
                    selected.Item == null || selected.Item.name != "Dresses" || !TryCycle()) return true;
                AccessTools.Method(typeof(InventoryItemCollectable), "UpdateItemDisplay").Invoke(selected, null);
                __instance.SetDisplay(selected);
                ___isSubmitHeld = true;
                __result = true;
                return false;
            }
        }

        [HarmonyPatch(typeof(InventoryItemCollectable), nameof(InventoryItemCollectable.DisplayName), MethodType.Getter)]
        private static class NakedTitle
        {
            private static void Postfix(InventoryItemCollectable __instance, ref string __result)
            {
                if (IsSelectedNaked && __instance.Item != null && __instance.Item.name == "Dresses")
                    __result = "No Cloak";
            }
        }

        [HarmonyPatch(typeof(InventoryItemCollectable), nameof(InventoryItemCollectable.Description), MethodType.Getter)]
        private static class NakedDescription
        {
            private static void Postfix(InventoryItemCollectable __instance, ref string __result)
            {
                if (IsSelectedNaked && __instance.Item != null && __instance.Item.name == "Dresses")
                    __result = "Nakey lol";
            }
        }

        [HarmonyPatch(typeof(CollectableItemStates), nameof(CollectableItemStates.CollectedAmount), MethodType.Getter)]
        private static class KeepCloakEntry
        {
            private static void Postfix(CollectableItemStates __instance, ref int __result)
            {
                if (IsSelectedNaked && __instance.name == "Dresses") __result = 1;
            }
        }

        [HarmonyPatch(typeof(CollectableItemManager), nameof(CollectableItemManager.IsInHiddenMode))]
        private static class KeepCloakSelectable
        {
            private static void Postfix(ref bool __result)
            {
                PlayerData data = PlayerData.instance;
                if (SaveState.Instance?.IsRoomBound == true && data != null &&
                    data.CurrentCrestID == "Cloakless" && !data.IsCurrentCrestTemp &&
                    !data.HasStoredMemoryState)
                    __result = false;
            }
        }

        [HarmonyPatch(typeof(ToolItemManager), "AutoEquip", new[] { typeof(ToolCrest), typeof(bool), typeof(bool) })]
        private static class YieldToNativeCrest
        {
            private static void Prefix(ToolCrest crest, bool markTemp)
            {
                if (!IsSelectedNaked || (!markTemp && crest != GlobalSettings.Gameplay.CursedCrest)) return;
                ToolCrest restore = RestoreCrest();
                if (restore != null && ToolPatches.SetRandomizerCrest(restore, false))
                    SaveState.Instance.selectedCloakMode = -1;
            }
        }

        [HarmonyPatch(typeof(InventoryToolCrestList), "SetCurrentCrest")]
        private static class ChooseCrest
        {
            private static void Prefix(InventoryToolCrest crest, bool doSave)
            {
                SaveState state = SaveState.Instance;
                if (doSave && crest != null && crest.name != "Cloakless" &&
                    state?.IsRoomBound == true && state.selectedCloakMode == 0)
                    state.selectedCloakMode = -1;
            }
        }
    }
}

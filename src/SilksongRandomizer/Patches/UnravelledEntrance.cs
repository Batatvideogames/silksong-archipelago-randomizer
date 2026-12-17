using HarmonyLib;
using UnityEngine;

namespace SilksongRandomizer.Patches
{
    internal static class UnravelledEntrance
    {
        private static bool KeepOpen(Component component, string name, string flag)
        {
            if (SaveState.Instance?.IsRoomBound != true || PlayerData.instance?.wardBossDefeated != true ||
                flag != nameof(PlayerData.wardBossDefeated) || component.gameObject.scene.name != "Ward_02" ||
                Utils.GetHierarchyPath(component.transform) != "Boss Scene Parent/" + name)
                return false;

            Transform parent = component.transform.parent;
            Gate entrance = parent.Find("ward_slide_hatch")?.GetComponent<Gate>();
            Transform closed = parent.Find("ward_slide_hatch_return");
            if (!entrance || !closed) return false;

            entrance.gameObject.SetActive(true);
            entrance.Opened();
            entrance.transform.Find("lock_machine")?.gameObject.SetActive(false);
            closed.gameObject.SetActive(false);
            return true;
        }

        [HarmonyPatch(typeof(DeactivateIfPlayerdataTrue), "ForceEvaluate")]
        private static class OriginalGate
        {
            [HarmonyPrefix]
            private static bool Prefix(DeactivateIfPlayerdataTrue __instance) =>
                !KeepOpen(__instance, "ward_slide_hatch", __instance.boolName);
        }

        [HarmonyPatch(typeof(DeactivateIfPlayerdataFalse), nameof(DeactivateIfPlayerdataFalse.ForceEvaluate))]
        private static class ReturnGate
        {
            [HarmonyPrefix]
            private static bool Prefix(DeactivateIfPlayerdataFalse __instance) =>
                !KeepOpen(__instance, "ward_slide_hatch_return", __instance.boolName);
        }
    }
}

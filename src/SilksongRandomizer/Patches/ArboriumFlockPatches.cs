using HarmonyLib;
using HutongGames.PlayMaker.Actions;

namespace SilksongRandomizer.Patches
{
    internal static class ArboriumFlockPatches
    {
        private const string FlockPath = "Merchant Quest Parent/Quest Inactive/Citadel Bat Flock";
        private const string RescueQuest = "Save City Merchant Bridge";

        [HarmonyPatch(typeof(SendRandomEvent), nameof(SendRandomEvent.OnEnter))]
        private static class AmbientFlockPatch
        {
            private static bool Prefix(SendRandomEvent __instance)
            {
                if (SaveState.Instance?.IsRoomBound != true ||
                    __instance.Fsm?.GameObject == null || __instance.Fsm.Name != "Control" ||
                    __instance.Fsm.GameObject.scene.name != "Arborium_11")
                    return true;

                string state = __instance.State?.Name;
                if (state != "Bat 1" && state != "Big Bat?") return true;
                string path = Utils.GetHierarchyPath(__instance.Fsm.GameObject.transform);
                bool secondFlock = path == FlockPath + " (1)";
                if (path != FlockPath && !secondFlock) return true;

                FullQuestBase quest = QuestManager.GetQuest(RescueQuest);
                if (quest == null) return true;
                bool drapelord = secondFlock && quest.IsCompleted;
                __instance.Finish();
                if (state == "Bat 1" && drapelord)
                    __instance.Fsm.Event("FINISHED");
                else if (state == "Big Bat?" && !drapelord)
                    __instance.Fsm.Event("CANCEL");
                return false;
            }
        }
    }
}

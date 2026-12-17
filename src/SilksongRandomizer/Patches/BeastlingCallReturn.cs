using HarmonyLib;
using HutongGames.PlayMaker.Actions;

namespace SilksongRandomizer.Patches
{
    [HarmonyPatch(typeof(CheckIsTeleportBlocked), nameof(CheckIsTeleportBlocked.IsTrue), MethodType.Getter)]
    internal static class BeastlingCallReturn
    {
        [HarmonyPostfix]
        private static void Postfix(ref bool __result)
        {
            if (__result || SaveState.Instance?.IsRoomBound != true)
                return;

            PlayerData playerData = PlayerData.instance;
            string scene = playerData == null
                ? null
                : FastTravelScenes.GetSceneName(playerData.FastTravelNPCLocation);
            __result = string.IsNullOrEmpty(scene) ||
                playerData.scenesVisited?.Contains(scene) != true;
        }
    }
}

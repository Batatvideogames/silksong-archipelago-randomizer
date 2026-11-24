using HarmonyLib;

namespace SilksongRandomizer.Patches
{
    internal static class SparringPatches
    {
        private static bool GarmondFightPending()
        {
            SaveState state = SaveState.Instance;
            PlayerData data = PlayerData.instance;
            if (state?.IsRoomBound != true || data == null ||
                data.EnemyJournalKillData.GetKillData("Garmond_Zaza").Kills > 0)
                return false;
            return state.IsLocationInSeed("Boss: Garmond and Zaza") ||
                state.IsLocationInSeed("Journal: Garmond and Zaza");
        }

        [HarmonyPatch(typeof(GameManager), nameof(GameManager.TimePasses))]
        private static class TimePassesPatch
        {
            [HarmonyPostfix]
            private static void Postfix()
            {
                if (GarmondFightPending()) PlayerData.instance.garmondInEnclave = false;
            }
        }

        [HarmonyPatch(typeof(GameManager), "StartAct3")]
        private static class ActThreePatch
        {
            [HarmonyPostfix]
            private static void Postfix()
            {
                if (GarmondFightPending()) PlayerData.instance.garmondInEnclave = false;
            }
        }
    }
}

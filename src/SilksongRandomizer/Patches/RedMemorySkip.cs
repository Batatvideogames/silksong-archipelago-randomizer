using System;
using System.Collections.Generic;
using SetPlayerDataBoolAction = HutongGames.PlayMaker.Actions.SetPlayerDataBool;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;

namespace SilksongRandomizer.Patches
{
    internal static class RedMemorySkip
    {
        private const string MemoryScene = "Memory_Red";
        private const string RewardGate = "door_wakeInRedMemory Root";

        private static bool IsLiteral(FsmString value, string expected)
        {
            return value != null && !value.UsesVariable &&
                   string.Equals(value.Value, expected, StringComparison.Ordinal);
        }

        private static bool IsDirectRitualEntry()
        {
            GameManager game = GameManager.UnsafeInstance;
            return SaveState.Instance != null && game != null &&
                   game.lastSceneName == "Tut_04" &&
                   game.entryGateName == RewardGate;
        }

        [HarmonyPatch(typeof(BeginSceneTransitionV2), nameof(BeginSceneTransitionV2.OnEnter))]
        private static class RitualEntry
        {
            [HarmonyPrefix]
            private static void Prefix(BeginSceneTransitionV2 __instance)
            {
                if (SaveState.Instance == null ||
                    __instance.Fsm?.GameObject == null ||
                    __instance.Fsm.GameObject.scene.name != "Tut_04" ||
                    __instance.Fsm.GameObject.name != "Snail Shamans Set" ||
                    __instance.Fsm.Name != "Dialogue" ||
                    __instance.State?.Name != "Load Memory Scene" ||
                    !IsLiteral(__instance.SceneName, MemoryScene) ||
                    !IsLiteral(__instance.EntryGateName, "top1"))
                {
                    return;
                }

                __instance.EntryGateName.Value = RewardGate;
            }
        }

        [HarmonyPatch(typeof(PlayMakerFSM), "Start")]
        private static class RewardSequence
        {
            [HarmonyPrefix]
            private static void Prefix(PlayMakerFSM __instance)
            {
                if (!IsDirectRitualEntry() ||
                    __instance?.gameObject == null ||
                    __instance.gameObject.scene.name != MemoryScene ||
                    __instance.gameObject.name != RewardGate ||
                    __instance.FsmName != "Wake Up")
                {
                    return;
                }

                FsmState start = __instance.FsmStates.FirstOrDefault(s => s.Name == "Start Wait");
                FsmState reward = __instance.FsmStates.FirstOrDefault(s => s.Name == "Set State");
                FsmState exit = __instance.FsmStates.FirstOrDefault(s => s.Name == "End Scene");
                FsmTransition next = start?.Transitions?.Length == 1 ? start.Transitions[0] : null;
                FsmStateAction[] actions = reward?.Actions;
                if (next?.EventName != "FINISHED" || next.ToState != "Low Graphics?" ||
                    actions == null || actions.Length != 4 ||
                    !(actions[0] is SetPlayerDataBoolAction completed) ||
                    !IsLiteral(completed.boolName, "CompletedRedMemory") ||
                    completed.value == null || completed.value.UsesVariable || !completed.value.Value ||
                    !(actions[1] is SavedItemGetV2 grant) ||
                    grant.Item == null || grant.Item.UsesVariable ||
                    !(grant.Item.Value is CollectableItem flower) || flower.name != "White Flower" ||
                    grant.Amount == null || grant.Amount.UsesVariable || grant.Amount.Value != 1 ||
                    actions[2]?.GetType().Name != "CompleteJournalRecord" ||
                    actions[3]?.GetType().Name != "QueueAutoSave" ||
                    exit?.Actions?.Length != 1 ||
                    !(exit.Actions[0] is BeginSceneTransitionV2 transition) ||
                    !IsLiteral(transition.SceneName, "Tut_04") ||
                    !IsLiteral(transition.EntryGateName, "door_ritualEnd"))
                {
                    RandomizerPlugin.Log?.LogWarning("[RANDOMIZER] Red Memory reward sequence changed; keeping the final scene.");
                    return;
                }

                next.ToState = reward.Name;
            }
        }

        [HarmonyPatch(typeof(SavedItemGetV2), nameof(SavedItemGetV2.OnEnter))]
        private static class EverbloomReward
        {
            [HarmonyPrefix]
            private static bool Prefix(SavedItemGetV2 __instance)
            {
                SaveState state = SaveState.Instance;
                if (state == null || !state.IsRandomized(ItemType.Everbloom) ||
                    !state.IsLocationEnabled("Everbloom") || !state.IsLocationInSeed("Everbloom") ||
                    __instance.Fsm?.GameObject == null ||
                    __instance.Fsm.GameObject.scene.name != MemoryScene ||
                    __instance.Fsm.Name != "Wake Up" || __instance.State?.Name != "Set State" ||
                    !__instance.Fsm.GameObject.name.StartsWith("door_wakeInRedMemory ", StringComparison.Ordinal) ||
                    !(__instance.Item?.Value is CollectableItem flower) || flower.name != "White Flower" ||
                    __instance.Amount == null || __instance.Amount.UsesVariable || __instance.Amount.Value != 1)
                    return true;

                CollectibleSourcePatches.GetProxyItem("Everbloom", ItemType.Everbloom, true).Get();
                __instance.Finish();
                return false;
            }
        }

        [HarmonyPatch(typeof(PlayerData), nameof(PlayerData.HasWhiteFlower), MethodType.Getter)]
        private static class EverbloomStoryGate
        {
            [HarmonyPostfix]
            private static void Postfix(PlayerData __instance, ref bool __result)
            {
                SaveState state = SaveState.Instance;
                if (state != null && state.IsRandomized(ItemType.Everbloom) &&
                    state.IsLocationEnabled("Everbloom") && state.IsLocationInSeed("Everbloom"))
                    __result &= __instance.CompletedRedMemory;
            }
        }

        private static bool HasEverbloomProtection(PlayerData playerData)
        {
            return SaveState.Instance == null ? playerData.HasWhiteFlower :
                playerData.Collectables.GetData("White Flower").Amount > 0;
        }

        private static bool IsTendrilProtectionRead(FsmStateAction action)
        {
            var owner = action.Fsm?.GameObject;
            return SaveState.Instance != null && owner != null &&
                owner.scene.name.StartsWith("Abyss_", StringComparison.Ordinal) && action.Fsm.Name == "Control" &&
                ((owner.name.StartsWith("Abyss Tendrils", StringComparison.Ordinal) && action.State?.Name == "Needolin Wait") ||
                 (owner.name == "Abyss Tendril Hero Damager" && action.State?.Name == "Hit"));
        }

        [HarmonyPatch(typeof(GetPlayerDataVariable), nameof(GetPlayerDataVariable.OnEnter))]
        private static class EverbloomTendrilRead
        {
            [HarmonyPrefix]
            private static bool Prefix(GetPlayerDataVariable __instance)
            {
                if (__instance.VariableName?.Value != "HasWhiteFlower" || !IsTendrilProtectionRead(__instance) ||
                    __instance.StoreValue == null || __instance.StoreValue.IsNone || __instance.StoreValue.RealType != typeof(bool))
                    return true;
                __instance.StoreValue.SetValue(HasEverbloomProtection(PlayerData.instance));
                __instance.Finish();
                return false;
            }
        }

        [HarmonyPatch(typeof(PlayerDataVariableTest), nameof(PlayerDataVariableTest.OnEnter))]
        private static class EverbloomTendrilDamage
        {
            [HarmonyPrefix]
            private static bool Prefix(PlayerDataVariableTest __instance)
            {
                if (__instance.VariableName?.Value != "HasWhiteFlower" || !IsTendrilProtectionRead(__instance) ||
                    __instance.ExpectedValue == null || __instance.ExpectedValue.IsNone || __instance.ExpectedValue.RealType != typeof(bool))
                    return true;
                bool matches = HasEverbloomProtection(PlayerData.instance).Equals(__instance.ExpectedValue.GetValue());
                __instance.Fsm.Event(matches ? __instance.IsExpectedEvent : __instance.IsNotExpectedEvent);
                __instance.Finish();
                return false;
            }
        }

        [HarmonyPatch(typeof(SilkAcidRegion), nameof(SilkAcidRegion.IsProtected), MethodType.Getter)]
        private static class EverbloomSilkProtection
        {
            [HarmonyPostfix]
            private static void Postfix(SilkAcidRegion __instance, PlayerDataTest ___protectCondition, ref bool __result)
            {
                if (SaveState.Instance == null || __instance.SizzleType != HeroSilkAcid.SizzleTypes.Void ||
                    ___protectCondition?.TestGroups?.Length != 1)
                    return;
                var tests = ___protectCondition.TestGroups[0].Tests;
                if (tests?.Length == 1 && tests[0].Type == PlayerDataTest.TestType.Bool &&
                    tests[0].FieldName == "HasWhiteFlower" && tests[0].BoolValue)
                    __result = HasEverbloomProtection(PlayerData.instance);
            }
        }

        [HarmonyPatch]
        private static class EverbloomTendrilProtection
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(AbyssWaterTendrils), "Update");
                yield return AccessTools.Method(typeof(SilkChunk), nameof(SilkChunk.PlayIdle));
            }

            [HarmonyTranspiler]
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var getter = AccessTools.PropertyGetter(typeof(PlayerData), nameof(PlayerData.HasWhiteFlower));
                var replacement = AccessTools.Method(typeof(RedMemorySkip), nameof(HasEverbloomProtection));
                foreach (CodeInstruction instruction in instructions)
                {
                    if (instruction.Calls(getter))
                    {
                        instruction.opcode = OpCodes.Call;
                        instruction.operand = replacement;
                    }
                    yield return instruction;
                }
            }
        }

        [HarmonyPatch(typeof(AutoEquipCrestV3), nameof(AutoEquipCrestV3.OnEnter))]
        private static class PreserveRitualCrest
        {
            [HarmonyPrefix]
            private static bool Prefix(AutoEquipCrestV3 __instance)
            {
                if (!IsDirectRitualEntry() ||
                    __instance.Fsm?.GameObject == null ||
                    __instance.Fsm.GameObject.scene.name != MemoryScene ||
                    __instance.Fsm.GameObject.name != RewardGate ||
                    __instance.Fsm.Name != "Wake Up" ||
                    __instance.State?.Name != "Award Achievement" ||
                    __instance.Crest == null || __instance.Crest.UsesVariable ||
                    __instance.Crest.Value != null ||
                    __instance.IsTemp == null || __instance.IsTemp.UsesVariable ||
                    __instance.IsTemp.Value)
                {
                    return true;
                }

                __instance.Finish();
                return false;
            }
        }
    }
}

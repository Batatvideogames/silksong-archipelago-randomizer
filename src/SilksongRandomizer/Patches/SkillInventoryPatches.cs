using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace SilksongRandomizer.Patches
{
    /// <summary>
    /// Keeps randomized skill source completion separate from inventory
    /// ownership. Native skill sources must retain their PlayerData flags so
    /// they stay collected, while the inventory must reflect AP receipts.
    /// </summary>
    internal static class SkillInventoryPatches
    {
        private sealed class AbilitySnapshot
        {
            internal PlayerData PlayerData;
            internal bool NativeDash;
            internal bool NativeWallJump;
            internal bool NativeSuperJump;
            internal bool NativeHarpoonDash;
            internal bool NativeNeedolin;
        }

        private sealed class SpoolSnapshot
        {
            internal PlayerData PlayerData;
            internal bool NativeNeedolin;
            internal int NativeSilkHearts;
        }

        private sealed class DressesSnapshot
        {
            internal PlayerData PlayerData;
            internal bool NativeBrolly;
            internal bool NativeDoubleJump;
        }

        private static bool TestsRandomizedInventoryAbility(
            PlayerDataTest test)
        {
            if (test == null || test.TestGroups == null)
            {
                return false;
            }

            foreach (PlayerDataTest.TestGroup group in test.TestGroups)
            {
                if (group.Tests == null)
                {
                    continue;
                }

                foreach (PlayerDataTest.Test condition in group.Tests)
                {
                    if (condition.Type != PlayerDataTest.TestType.Bool)
                    {
                        continue;
                    }

                    string fieldName = condition.FieldName;
                    if (string.Equals(
                            fieldName,
                            nameof(PlayerData.hasDash),
                            StringComparison.Ordinal) ||
                        string.Equals(
                            fieldName,
                            nameof(PlayerData.hasWalljump),
                            StringComparison.Ordinal) ||
                        string.Equals(
                            fieldName,
                            nameof(PlayerData.hasSuperJump),
                            StringComparison.Ordinal) ||
                        string.Equals(
                            fieldName,
                            nameof(PlayerData.hasHarpoonDash),
                            StringComparison.Ordinal) ||
                        string.Equals(
                            fieldName,
                            nameof(PlayerData.hasNeedolin),
                            StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static void PrefixDressesEvaluation(
            CollectableItemStates instance,
            out DressesSnapshot snapshot)
        {
            snapshot = null;

            SaveState state = SaveState.Instance;
            PlayerData playerData = PlayerData.instance;
            if (state == null ||
                playerData == null ||
                !state.IsRoomBound ||
                instance == null ||
                !string.Equals(
                    instance.name,
                    "Dresses",
                    StringComparison.Ordinal))
            {
                return;
            }

            snapshot = new DressesSnapshot
            {
                PlayerData = playerData,
                NativeBrolly = playerData.hasBrolly,
                NativeDoubleJump = playerData.hasDoubleJump,
            };
            playerData.hasBrolly = CloakSelection.AllowsDrifters(state.IsRandomized(ItemType.Skill) ? state.canBrolly : snapshot.NativeBrolly);
            playerData.hasDoubleJump = CloakSelection.AllowsFaydown(state.IsRandomized(ItemType.Skill) ? state.canDoubleJump : snapshot.NativeDoubleJump);
        }

        private static Exception FinalizeDressesEvaluation(
            Exception exception,
            DressesSnapshot snapshot)
        {
            if (snapshot != null && snapshot.PlayerData != null)
            {
                snapshot.PlayerData.hasBrolly = snapshot.NativeBrolly;
                snapshot.PlayerData.hasDoubleJump =
                    snapshot.NativeDoubleJump;
            }

            return exception;
        }

        internal static int ResolveDressesStateIndex(
            bool hasDriftersCloak,
            bool hasFaydownCloak)
        {
            // The Dresses collectable has four states, in this
            // order: normal, Drifter's, Faydown and Faydown + Drifter's.
            // The visual comes directly from AP ownership so native story
            // source flags cannot make a Faydown-only player look normal.
            if (hasFaydownCloak)
            {
                return hasDriftersCloak ? 3 : 2;
            }

            return hasDriftersCloak ? 1 : 0;
        }

        private static bool TryResolveDressesStateIndex(
            CollectableItemStates instance,
            out int stateIndex)
        {
            stateIndex = 0;
            SaveState state = SaveState.Instance;
            if (state == null || PlayerData.instance == null ||
                !state.IsRoomBound ||
                instance == null ||
                !string.Equals(
                    instance.name,
                    "Dresses",
                    StringComparison.Ordinal))
            {
                return false;
            }

            stateIndex = ResolveDressesStateIndex(
                CloakSelection.AllowsDrifters(state.IsRandomized(ItemType.Skill) ? state.canBrolly : PlayerData.instance.hasBrolly),
                CloakSelection.AllowsFaydown(state.IsRandomized(ItemType.Skill) ? state.canDoubleJump : PlayerData.instance.hasDoubleJump)
            );
            return true;
        }

        [HarmonyPatch(typeof(InventoryItemConditional), "Evaluate")]
        private static class RandomizedAbilityDisplayPatch
        {
            [HarmonyPrefix]
            [HarmonyPriority(Priority.First)]
            private static void Prefix(
                InventoryItemConditional __instance,
                out AbilitySnapshot __state)
            {
                __state = null;

                SaveState state = SaveState.Instance;
                PlayerData playerData = PlayerData.instance;
                if (state == null ||
                    playerData == null ||
                    !state.IsRandomized(ItemType.Skill) ||
                    __instance == null ||
                    !TestsRandomizedInventoryAbility(__instance.Test))
                {
                    return;
                }

                __state = new AbilitySnapshot
                {
                    PlayerData = playerData,
                    NativeDash = playerData.hasDash,
                    NativeWallJump = playerData.hasWalljump,
                    NativeSuperJump = playerData.hasSuperJump,
                    NativeHarpoonDash = playerData.hasHarpoonDash,
                    NativeNeedolin = playerData.hasNeedolin,
                };
                playerData.hasDash = state.canSprint;
                playerData.hasWalljump = state.canWallJump;
                playerData.hasSuperJump = state.canSilkSoar;
                playerData.hasHarpoonDash = state.canUseHarpoon;
                playerData.hasNeedolin = state.canUseNeedolin;
            }

            [HarmonyFinalizer]
            [HarmonyPriority(Priority.Last)]
            private static Exception Finalizer(
                Exception __exception,
                AbilitySnapshot __state)
            {
                if (__state != null && __state.PlayerData != null)
                {
                    __state.PlayerData.hasDash =
                        __state.NativeDash;
                    __state.PlayerData.hasWalljump =
                        __state.NativeWallJump;
                    __state.PlayerData.hasSuperJump =
                        __state.NativeSuperJump;
                    __state.PlayerData.hasHarpoonDash =
                        __state.NativeHarpoonDash;
                    __state.PlayerData.hasNeedolin =
                        __state.NativeNeedolin;
                }

                return __exception;
            }
        }

        [HarmonyPatch]
        private static class RandomizedSpoolDisplayPatch
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(InventoryItemSpool), "UpdateDisplay");
                yield return AccessTools.PropertyGetter(typeof(InventoryItemSpool), "Description");
                yield return AccessTools.PropertyGetter(typeof(InventoryItemSpool), "IsSeen");
                yield return AccessTools.PropertySetter(typeof(InventoryItemSpool), "IsSeen");
                yield return AccessTools.Method(typeof(SilkSpoolInventoryDescription), "OnEnable");
            }

            [HarmonyPrefix]
            [HarmonyPriority(Priority.First)]
            private static void Prefix(out SpoolSnapshot __state)
            {
                __state = null;
                SaveState state = SaveState.Instance;
                PlayerData playerData = PlayerData.instance;
                if (state == null || !state.IsRoomBound || playerData == null)
                {
                    return;
                }

                bool skills = state.IsRandomized(ItemType.Skill);
                bool hearts = state.IsRandomized(ItemType.SilkHeart);
                if (!skills && !hearts)
                {
                    return;
                }

                __state = new SpoolSnapshot
                {
                    PlayerData = playerData,
                    NativeNeedolin = playerData.hasNeedolin,
                    NativeSilkHearts = playerData.silkRegenMax,
                };
                if (skills)
                {
                    playerData.hasNeedolin = state.canUseNeedolin;
                }
                if (hearts)
                {
                    playerData.silkRegenMax = Math.Max(0, Math.Min(3, state.silkHeartLevel));
                }
            }

            [HarmonyFinalizer]
            [HarmonyPriority(Priority.Last)]
            private static Exception Finalizer(Exception __exception, SpoolSnapshot __state)
            {
                if (__state != null && __state.PlayerData != null)
                {
                    __state.PlayerData.hasNeedolin = __state.NativeNeedolin;
                    __state.PlayerData.silkRegenMax = __state.NativeSilkHearts;
                }
                return __exception;
            }
        }

        [HarmonyPatch(typeof(CollectableItemStates), "GetCurrentStateIndex")]
        private static class RandomizedDressesStatePatch
        {
            [HarmonyPostfix]
            [HarmonyPriority(Priority.Last)]
            private static void Postfix(
                CollectableItemStates __instance,
                ref int __result)
            {
                if (TryResolveDressesStateIndex(
                        __instance,
                        out int stateIndex))
                {
                    __result = stateIndex;
                }
            }
        }

        [HarmonyPatch(
            typeof(CollectableItemStates),
            nameof(CollectableItemStates.CollectedAmount),
            MethodType.Getter)]
        private static class RandomizedDressesAmountPatch
        {
            [HarmonyPrefix]
            [HarmonyPriority(Priority.First)]
            private static void Prefix(
                CollectableItemStates __instance,
                out DressesSnapshot __state)
            {
                PrefixDressesEvaluation(__instance, out __state);
            }

            [HarmonyFinalizer]
            [HarmonyPriority(Priority.Last)]
            private static Exception Finalizer(
                Exception __exception,
                DressesSnapshot __state)
            {
                return FinalizeDressesEvaluation(__exception, __state);
            }
        }
    }
}

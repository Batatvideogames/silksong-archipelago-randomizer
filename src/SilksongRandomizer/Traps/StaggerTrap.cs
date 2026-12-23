using SilksongRandomizer.Patches;
using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace SilksongRandomizer
{
    internal static class StaggerTrap
    {
        // Call the recoil stage directly for hit-freeze, knockback and recovery
        private static readonly MethodInfo StartRecoilMethod =
            typeof(HeroController).GetMethod(
                "StartRecoil",
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new[]
                {
                    typeof(GlobalEnums.CollisionSide),
                    typeof(int)
                },
                null
            );

        private static readonly FieldInfo RecoilRoutineField =
            typeof(HeroController).GetField(
                "recoilRoutine",
                BindingFlags.Instance | BindingFlags.NonPublic
            );

        private static int pendingStaggerCount;

        internal static void TriggerStagger()
        {
            if (pendingStaggerCount < int.MaxValue)
            {
                pendingStaggerCount++;
            }

            TryApplyPendingStagger();
        }

        internal static void TryApplyPendingStagger()
        {
            if (pendingStaggerCount <= 0)
            {
                return;
            }

            try
            {
                GameManager gameManager = GameManager.instance;
                HeroController hero = HeroController.instance;
                if (gameManager == null ||
                    hero == null ||
                    !hero.CanCustomRecoil())
                {
                    return;
                }

                if (TryReleaseSprintForStagger(gameManager, hero) ||
                    !hero.CanTakeControl())
                {
                    return;
                }

                if (StartRecoilMethod == null || RecoilRoutineField == null)
                {
                    pendingStaggerCount--;
                    TrapManager.Warn(
                        "Stagger Trap skipped because Hornet's native " +
                        "damage-recoil entry point is unavailable"
                    );
                    return;
                }

                GlobalEnums.CollisionSide impactSide =
                    HeroControllerAbilityPatchUtil.CState(
                        hero,
                        "facingRight"
                    )
                        ? GlobalEnums.CollisionSide.right
                        : GlobalEnums.CollisionSide.left;
                TryStartStagger(hero, impactSide, null);
                pendingStaggerCount--;
            }
            catch (Exception ex)
            {
                // Drop broken effects so item delivery can continue
                // Unsafe hero states are retried by Update instead
                pendingStaggerCount--;
                TrapManager.Warn("Stagger Trap could not be applied", ex);
            }
        }

        internal static bool TryApplyLinkedStagger(Vector2 direction)
        {
            GameManager gameManager = GameManager.instance;
            HeroController hero = HeroController.instance;
            if (gameManager == null || hero == null || !hero.CanCustomRecoil() ||
                TryReleaseSprintForStagger(gameManager, hero) || !hero.CanTakeControl())
            {
                return false;
            }

            var side = direction.x < 0f
                ? GlobalEnums.CollisionSide.right
                : GlobalEnums.CollisionSide.left;
            return TryStartStagger(hero, side, direction);
        }

        private static bool TryStartStagger(
            HeroController hero, GlobalEnums.CollisionSide impactSide,
            Vector2? direction)
        {
            if (StartRecoilMethod == null || RecoilRoutineField == null ||
                (direction.HasValue && KnockbackLinkManager.RecoilVectorField == null))
            {
                return false;
            }

            IEnumerator recoil = StartRecoilMethod.Invoke(
                hero, new object[] { impactSide, 1 }) as IEnumerator;
            if (recoil == null)
            {
                return false;
            }

            Coroutine routine = hero.StartCoroutine(recoil);
            RecoilRoutineField.SetValue(hero, routine);
            if (direction.HasValue)
            {
                Vector2 native = (Vector2)KnockbackLinkManager.RecoilVectorField.GetValue(hero);
                KnockbackLinkManager.RecoilVectorField.SetValue(
                    hero, direction.Value * native.magnitude);
            }
            CameraShake.Shake(CameraShakeCues.BigRumble);
            return true;
        }

        private static bool TryReleaseSprintForStagger(
            GameManager gameManager,
            HeroController hero)
        {
            if (hero.cState == null || hero.sprintFSM == null)
            {
                return false;
            }

            var nativeSprintFlag =
                hero.sprintFSM.FsmVariables?.FindFsmBool("Is Sprinting");
            if (!hero.cState.isSprinting &&
                (nativeSprintFlag == null || !nativeSprintFlag.Value))
            {
                return false;
            }

            PlayerData playerData = PlayerData.instance;
            if (playerData == null ||
                gameManager.GameState != GlobalEnums.GameState.PLAYING ||
                !gameManager.IsGameplayScene() ||
                gameManager.isPaused ||
                gameManager.IsLoadingSceneTransition ||
                gameManager.IsInSceneTransition ||
                TransitionPoint.IsTransitionBlocked ||
                BossSceneController.IsTransitioning ||
                playerData.HasStoredMemoryState ||
                hero.cState.transitioning ||
                hero.cState.dead ||
                hero.cState.hazardDeath ||
                hero.cState.hazardRespawning)
            {
                return true;
            }

            hero.sprintFSM.SendEvent("SPRINT CANCEL");
            hero.RegainControl();
            hero.StartAnimationControlToIdle();
            return true;
        }

        internal static void Reset()
        {
            pendingStaggerCount = 0;
        }
    }
}

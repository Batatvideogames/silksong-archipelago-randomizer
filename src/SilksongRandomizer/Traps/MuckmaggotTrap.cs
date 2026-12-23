using SilksongRandomizer.Patches;
using System;
using UnityEngine;

namespace SilksongRandomizer
{
    internal static class MuckmaggotTrap
    {
        private static bool muckmaggotActive;

        private static bool muckmaggotApplied;

        private static bool muckmaggotWriteInProgress;

        internal static void TriggerMuckmaggotStatus()
        {
            try
            {
                HeroController hero = HeroController.instance;
                if (hero == null)
                {
                    TrapManager.Warn(
                        "Muckmaggot Status Trap skipped because the hero is " +
                        "not ready"
                    );
                    return;
                }

                if (TryUseWreathOfPurity(hero))
                {
                    return;
                }

                if (!muckmaggotActive &&
                    HeroControllerAbilityPatchUtil.CState(
                        hero,
                        "isMaggoted"
                    ))
                {
                    // Leave a real infection alone when cleaning up the trap
                    TrapManager.Warn(
                        "Muckmaggot Status Trap skipped because Hornet is " +
                        "already natively maggoted"
                    );
                    return;
                }

                muckmaggotActive = true;
                ApplyMuckmaggotStatus();
            }
            catch (Exception ex)
            {
                TrapManager.Warn("Muckmaggot Status Trap could not be applied", ex);
            }
        }

        internal static void ObserveNativeMuckmaggotRequest(bool requested)
        {
            if (!muckmaggotActive || muckmaggotWriteInProgress)
            {
                return;
            }

            // A real infection or cure takes over from the trap
            ClearMuckmaggotState();
        }

        private static void ApplyMuckmaggotStatus()
        {
            try
            {
                HeroController hero = HeroController.instance;
                if (hero == null)
                {
                    return;
                }

                if (HeroControllerAbilityPatchUtil.CState(
                    hero,
                    "isMaggoted"
                ))
                {
                    // This can only be ours if we already applied it. A native
                    // status arriving before our delayed apply wins instead.
                    if (!muckmaggotApplied)
                    {
                        ClearMuckmaggotState();
                    }
                    return;
                }

                SetMuckmaggotStatus(hero, true);
                muckmaggotApplied = true;
            }
            catch (Exception ex)
            {
                TrapManager.Warn(
                    "Muckmaggot Status Trap is waiting for the hero status " +
                    "runtime",
                    ex
                );
            }
        }

        internal static void RestoreMuckmaggotStatus()
        {
            try
            {
                HeroController hero = HeroController.instance;
                if (muckmaggotApplied &&
                    hero != null &&
                    HeroControllerAbilityPatchUtil.CState(
                        hero,
                        "isMaggoted"
                    ))
                {
                    SetMuckmaggotStatus(hero, false);
                }
            }
            catch (Exception ex)
            {
                TrapManager.Warn(
                    "Muckmaggot Status Trap could not restore the native " +
                    "status",
                    ex
                );
            }
            finally
            {
                ClearMuckmaggotState();
            }
        }

        private static void SetMuckmaggotStatus(
            HeroController hero,
            bool value
        )
        {
            muckmaggotWriteInProgress = true;
            try
            {
                hero.SetIsMaggoted(value);
            }
            finally
            {
                muckmaggotWriteInProgress = false;
            }
        }

        private static void ClearMuckmaggotState()
        {
            muckmaggotActive = false;
            muckmaggotApplied = false;
        }

        private static bool IsWreathOfPurityEquipped()
        {
            ToolItem wreath = GlobalSettings.Gameplay.MaggotCharm;
            return wreath != null && wreath.IsEquipped;
        }

        private static bool TryUseWreathOfPurity(HeroController hero)
        {
            PlayerData playerData = PlayerData.instance;
            if (hero == null || playerData == null ||
                !IsWreathOfPurityEquipped() ||
                playerData.MaggotCharmHits >= 3)
            {
                return false;
            }

            hero.DidMaggotCharmHit();
            return true;
        }

        internal static void Update()
        {
            if (muckmaggotActive)
            {
                HeroController hero = HeroController.instance;
                if (TryUseWreathOfPurity(hero))
                {
                    RestoreMuckmaggotStatus();
                }
                else if (!muckmaggotApplied)
                {
                    ApplyMuckmaggotStatus();
                }
                else
                {
                    if (hero != null &&
                        !HeroControllerAbilityPatchUtil.CState(
                            hero,
                            "isMaggoted"
                        ))
                    {
                        ClearMuckmaggotState();
                    }
                }
            }
        }
    }
}

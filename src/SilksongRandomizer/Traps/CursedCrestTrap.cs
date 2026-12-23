using SilksongRandomizer.Patches;
using System;
using UnityEngine;

namespace SilksongRandomizer
{
    internal static class CursedCrestTrap
    {
        internal const float CursedCrestDurationSeconds = 90f;

        private static float cursedCrestDeadline;

        private static string cursedCrestInternalName = string.Empty;

        private static string previousCrestInternalName = string.Empty;

        private static string previousPreviousCrestInternalName = string.Empty;

        private static bool previousCrestWasTemporary;

        private static PlayerData cursedCrestOwner;

        private static bool cursedCrestEquipmentRefreshPending;

        private static bool cursedCrestSilkRefreshPending;

        private static bool cursedCrestSpoolRefreshPending;

        private static bool pendingCursedCrest;

        private static float cursedCrestSaveRemaining;

        private static PlayerData cursedCrestSaveOwner;

        internal static bool HasCursedCrestSaveSnapshot =>
            cursedCrestSaveOwner != null && cursedCrestSaveRemaining > 0f;

        internal static bool IsCursedCrestActive { get; private set; }

        private static bool HasCursedCrestState =>
            IsCursedCrestActive ||
            !string.IsNullOrEmpty(previousCrestInternalName);

        internal static void TriggerCursedCrest()
        {
            ApplyCursedCrest(false);
        }

        private static void ApplyCursedCrest(bool resumingAfterSave)
        {
            try
            {
                if (IsCursedCrestActive)
                {
                    cursedCrestDeadline = Math.Max(
                        cursedCrestDeadline,
                        Time.unscaledTime + CursedCrestDurationSeconds
                    );
                    return;
                }

                // Run Naked and Cursed Crest traps in turn because both change CurrentCrestID
                if (NakedTrapManager.HasState && !resumingAfterSave)
                {
                    pendingCursedCrest = true;
                    return;
                }

                PlayerData playerData = PlayerData.instance;
                ToolCrest cursedCrest = GlobalSettings.Gameplay.CursedCrest;
                if (playerData == null || cursedCrest == null)
                {
                    TrapManager.Warn("Cursed Crest Trap skipped because crest data is not ready");
                    return;
                }

                if (SlabCaptureWarpSafety.IsActiveSlabCaptureCrest(
                        playerData))
                {
                    // Slab capture needs to keep its permanent Cloakless state
                    // A trap here could make Cloakless the saved return crest
                    TrapManager.Warn(
                        "Cursed Crest Trap skipped during The Slab's " +
                        "equipment-confiscation sequence"
                    );
                    return;
                }

                // Real curse quests and other vanilla temporary-crest sequences
                // remain unchanged.
                if (playerData.IsAnyCursed || playerData.IsCurrentCrestTemp)
                {
                    TrapManager.Warn(
                        "Cursed Crest Trap skipped because a vanilla temporary " +
                        "or cursed crest is already active"
                    );
                    return;
                }

                ToolCrest previousCrest = ToolItemManager.GetCrestByName(
                    playerData.CurrentCrestID
                );
                if (previousCrest == null)
                {
                    TrapManager.Warn(
                        "Cursed Crest Trap skipped because the current crest " +
                        "could not be resolved"
                    );
                    return;
                }

                cursedCrestInternalName = cursedCrest.name;
                previousCrestInternalName = playerData.CurrentCrestID;
                previousPreviousCrestInternalName =
                    playerData.PreviousCrestID ?? string.Empty;
                previousCrestWasTemporary = playerData.IsCurrentCrestTemp;
                cursedCrestOwner = playerData;

                SetCrest(cursedCrest, true);
                if (!string.Equals(
                    playerData.CurrentCrestID,
                    cursedCrestInternalName,
                    StringComparison.Ordinal
                ))
                {
                    ClearCursedCrestState();
                    TrapManager.Warn("Cursed Crest Trap was rejected by the crest runtime");
                    return;
                }

                IsCursedCrestActive = true;
                cursedCrestDeadline =
                    Time.unscaledTime + CursedCrestDurationSeconds;
                RequestCursedCrestRuntimeRefresh();
            }
            catch (Exception ex)
            {
                TrapManager.Warn("Cursed Crest Trap could not be applied", ex);
                TryRestoreCursedCrest();
            }
        }

        // Restore a real crest before Slab capture records what to return
        internal static bool PrepareForNativeSlabCapture()
        {
            pendingCursedCrest = false;
            if (HasCursedCrestState && !TryRestoreCursedCrest())
            {
                if (!ForceRestoreCursedCrestFieldsForSave())
                {
                    return false;
                }
                ClearCursedCrestState();
            }

            return true;
        }

        // Let Greyroot's Rite take over Cursed Crest permanently
        internal static void RelinquishCursedCrestForNativeCurse()
        {
            pendingCursedCrest = false;
            if (!HasCursedCrestState)
            {
                return;
            }

            // A late refresh requested by the AP trap must not race the
            // native Set Cursed state's own HUD and silk refresh actions.
            cursedCrestEquipmentRefreshPending = false;
            cursedCrestSilkRefreshPending = false;
            cursedCrestSpoolRefreshPending = false;
            ClearCursedCrestState();
        }

        internal static void PrepareForSave()
        {
            bool regenerateSilk =
                HasCursedCrestState && PlayerData.instance?.atBench == true;
            float remaining = IsCursedCrestActive && !regenerateSilk &&
                cursedCrestOwner != null &&
                ReferenceEquals(PlayerData.instance, cursedCrestOwner) &&
                PlayerData.instance.CurrentCrestID == cursedCrestInternalName
                    ? Math.Max(0f, cursedCrestDeadline - Time.unscaledTime)
                    : 0f;
            if (HasCursedCrestState && !TryRestoreCursedCrest())
            {
                if (!ForceRestoreCursedCrestFieldsForSave())
                {
                    throw new InvalidOperationException(
                        "Cursed Crest Trap could not restore the saved crest."
                    );
                }
                ClearCursedCrestState();
            }
            cursedCrestSaveRemaining = remaining;
            cursedCrestSaveOwner = remaining > 0f ? PlayerData.instance : null;
            if (regenerateSilk) RegenerateSilkAtBench();
        }

        internal static void ResumeAfterSave()
        {
            float remaining = cursedCrestSaveRemaining;
            PlayerData owner = cursedCrestSaveOwner;
            cursedCrestSaveRemaining = 0f;
            cursedCrestSaveOwner = null;
            if (remaining > 0f && ReferenceEquals(owner, PlayerData.instance) &&
                owner.atBench == false)
            {
                ApplyCursedCrest(true);
                if (IsCursedCrestActive)
                {
                    cursedCrestDeadline = Time.unscaledTime + remaining;
                }
            }
        }

        private static bool CanExpireCursedCrest()
        {
            HeroController hero = HeroController.SilentInstance;
            GameManager manager = GameManager.SilentInstance;
            if (hero == null || hero.cState == null || manager == null ||
                manager.isPaused || !manager.IsGameplayScene() ||
                manager.IsInSceneTransition || manager.IsLoadingSceneTransition ||
                manager.inputHandler?.inputActions?.Dash.IsPressed == true ||
                hero.controlReqlinquished || !hero.CanInput() ||
                hero.cState.dead || hero.cState.hazardDeath || hero.cState.hazardRespawning ||
                hero.cState.dashing || hero.cState.isSprinting ||
                hero.sprintFSM?.FsmVariables.FindFsmBool("Is Sprinting")?.Value == true)
                return false;

            return hero.sprintFSM == null || hero.sprintFSM.ActiveStateName == "Idle";
        }

        private static bool TryRestoreCursedCrest()
        {
            if (!IsCursedCrestActive &&
                string.IsNullOrEmpty(previousCrestInternalName))
            {
                return true;
            }

            try
            {
                PlayerData playerData = PlayerData.instance;
                if (playerData == null)
                {
                    return false;
                }

                if (!ReferenceEquals(playerData, cursedCrestOwner))
                {
                    RequestCursedCrestRuntimeRefresh();
                    ClearCursedCrestState();
                    return true;
                }

                if (!string.Equals(
                    playerData.CurrentCrestID,
                    cursedCrestInternalName,
                    StringComparison.Ordinal
                ))
                {
                    RequestCursedCrestRuntimeRefresh();
                    ClearCursedCrestState();
                    return true;
                }

                ToolCrest previousCrest = ToolItemManager.GetCrestByName(
                    previousCrestInternalName
                );
                if (previousCrest == null)
                {
                    TrapManager.Warn(
                        "Cursed Crest Trap restore is waiting for the previous " +
                        "crest asset"
                    );
                    return false;
                }

                SetCrest(previousCrest, previousCrestWasTemporary);
                if (!string.Equals(
                    playerData.CurrentCrestID,
                    previousCrestInternalName,
                    StringComparison.Ordinal
                ))
                {
                    return false;
                }

                // AutoEquip updates PreviousCrestID as normal. Put the exact
                // pre-trap temporary-crest bookkeeping back afterwards.
                playerData.PreviousCrestID =
                    previousPreviousCrestInternalName;
                playerData.IsCurrentCrestTemp =
                    previousCrestWasTemporary;
                RequestCursedCrestRuntimeRefresh();
                ClearCursedCrestState();
                return true;
            }
            catch (Exception ex)
            {
                TrapManager.Warn("Cursed Crest Trap restore failed; it will retry", ex);
                return false;
            }
        }

        private static void RegenerateSilkAtBench()
        {
            PlayerData playerData = PlayerData.instance;
            if (playerData == null ||
                !playerData.atBench ||
                playerData.IsAnyCursed)
            {
                return;
            }

            HeroController hero = HeroController.instance;
            if (hero != null)
            {
                hero.MaxRegenSilk();
            }
            if (!playerData.HasBoundCrestUpgrader) return;
            foreach (PlayMakerFSM bench in UnityEngine.Object.FindObjectsByType<PlayMakerFSM>(FindObjectsSortMode.None))
            {
                if (bench.FsmName != "Bench Control" ||
                    bench.FsmVariables.FindFsmBool("At This Bench")?.Value != true) continue;
                foreach (PlayMakerFSM heal in bench.GetComponents<PlayMakerFSM>())
                    if (heal.FsmName == "Eva Heal" && heal.ActiveStateName == "Inert")
                        heal.SendEvent("AT THIS BENCH");
            }
        }

        private static void SetCrest(ToolCrest crest, bool markTemporary)
        {
            // Finish trap state changes before refreshing equipment and the HUD
            if (!ToolPatches.SetRandomizerCrest(
                    crest,
                    markTemporary,
                    deferRuntimeRefresh: true))
            {
                throw new InvalidOperationException(
                    "The native crest data could not be switched."
                );
            }
        }

        private static bool ForceRestoreCursedCrestFieldsForSave()
        {
            PlayerData playerData = PlayerData.instance;
            if (playerData == null)
            {
                return false;
            }
            if (!ReferenceEquals(playerData, cursedCrestOwner))
            {
                return true;
            }
            if (!string.Equals(
                    playerData.CurrentCrestID,
                    cursedCrestInternalName,
                    StringComparison.Ordinal))
            {
                return true;
            }
            if (string.IsNullOrEmpty(previousCrestInternalName))
            {
                return false;
            }

            try
            {
                // Save safety takes precedence over keeping the visual trap
                // alive. These are the exact three values snapshotted before
                // Cursed Crest was equipped.
                playerData.CurrentCrestID = previousCrestInternalName;
                playerData.PreviousCrestID =
                    previousPreviousCrestInternalName;
                playerData.IsCurrentCrestTemp =
                    previousCrestWasTemporary;
                if (string.Equals(
                        playerData.CurrentCrestID,
                        cursedCrestInternalName,
                        StringComparison.Ordinal))
                {
                    return false;
                }

                RequestCursedCrestRuntimeRefresh();
                return true;
            }
            catch (Exception ex)
            {
                TrapManager.Warn("Cursed Crest save fallback failed", ex);
                return !string.Equals(
                    playerData.CurrentCrestID,
                    cursedCrestInternalName,
                    StringComparison.Ordinal
                );
            }
        }

        private static void RequestCursedCrestRuntimeRefresh()
        {
            cursedCrestEquipmentRefreshPending = true;
            cursedCrestSilkRefreshPending = true;
            cursedCrestSpoolRefreshPending = true;
            TryCompleteCursedCrestRuntimeRefresh();
        }

        internal static void TryCompleteCursedCrestRuntimeRefresh()
        {
            if (!cursedCrestEquipmentRefreshPending &&
                !cursedCrestSilkRefreshPending &&
                !cursedCrestSpoolRefreshPending)
            {
                return;
            }

            // Wait for Hornet before sending the equipment refresh so it isn't lost during a transition
            HeroController hero = HeroController.instance;
            if (cursedCrestEquipmentRefreshPending && hero != null)
            {
                try
                {
                    // force:true refreshes equipment before sending both change events
                    ToolItemManager.SendEquippedChangedEvent(true);
                    cursedCrestEquipmentRefreshPending = false;
                }
                catch (Exception ex)
                {
                    TrapManager.Warn(
                        "Cursed Crest Trap is waiting to refresh equipment state",
                        ex
                    );
                    return;
                }
            }

            // The silk-state broadcast follows the crest-config
            // event. This is the game's native curse-transition path.
            if (cursedCrestSilkRefreshPending && hero != null)
            {
                try
                {
                    hero.UpdateSilkCursed();
                    cursedCrestSilkRefreshPending = false;
                }
                catch (Exception ex)
                {
                    TrapManager.Warn(
                        "Cursed Crest Trap is waiting to refresh silk state",
                        ex
                    );
                    return;
                }
            }

            // Wait for SilkSpool to return after a scene change
            try
            {
                SilkSpool spool = SilkSpool.Instance;
                if (cursedCrestSpoolRefreshPending && spool != null)
                {
                    spool.DrawSpool();
                    cursedCrestSpoolRefreshPending = false;
                }
            }
            catch (Exception ex)
            {
                TrapManager.Warn("Cursed Crest Trap is waiting to redraw the silk spool", ex);
            }
        }

        private static void ClearCursedCrestState()
        {
            IsCursedCrestActive = false;
            cursedCrestDeadline = 0f;
            cursedCrestInternalName = string.Empty;
            previousCrestInternalName = string.Empty;
            previousPreviousCrestInternalName = string.Empty;
            previousCrestWasTemporary = false;
            cursedCrestOwner = null;
        }

        private static void TryApplyPendingCursedCrest()
        {
            if (!pendingCursedCrest || IsCursedCrestActive ||
                HasCursedCrestState || NakedTrapManager.HasState)
            {
                return;
            }

            pendingCursedCrest = false;
            TriggerCursedCrest();
        }

        internal static void Update()
        {
            if (!IsCursedCrestActive)
            {
                if (HasCursedCrestState)
                {
                    TryRestoreCursedCrest();
                }
                TryApplyPendingCursedCrest();
                return;
            }

            PlayerData playerData = PlayerData.instance;
            if (playerData != null &&
                !ReferenceEquals(playerData, cursedCrestOwner))
            {
                RequestCursedCrestRuntimeRefresh();
                ClearCursedCrestState();
                return;
            }
            if (playerData != null && playerData.atBench)
            {
                if (TryRestoreCursedCrest())
                {
                    RegenerateSilkAtBench();
                }
                TryApplyPendingCursedCrest();
                return;
            }

            if (playerData != null &&
                !string.Equals(
                    playerData.CurrentCrestID,
                    cursedCrestInternalName,
                    StringComparison.Ordinal
                ))
            {
                // A story transition changed the crest, so the new state takes
                // ownership.
                RequestCursedCrestRuntimeRefresh();
                ClearCursedCrestState();
                TryApplyPendingCursedCrest();
                return;
            }

            if (playerData != null)
            {
                playerData.IsCurrentCrestTemp = true;
            }

            if (Time.unscaledTime >= cursedCrestDeadline && CanExpireCursedCrest())
            {
                TryRestoreCursedCrest();
            }
            TryApplyPendingCursedCrest();
        }

        internal static void ClearSaveSnapshot()
        {
            cursedCrestSaveRemaining = 0f;
            cursedCrestSaveOwner = null;
        }

        internal static void Reset()
        {
            pendingCursedCrest = false;
            if (HasCursedCrestState)
            {
                TryRestoreCursedCrest();
            }
        }
    }
}

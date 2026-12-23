using System;
using UnityEngine;

namespace SilksongRandomizer
{
    internal static class DarknessTrap
    {
        internal const float DarknessDurationSeconds = 20f;

        // Level 2 is the game's full native darkness vignette. Level 0 is
        // ordinary lighting and level 1 is the lighter darkness variant.
        private const int DarknessTrapLevel = 2;

        private static bool darknessActive;

        private static bool darknessApplied;

        private static bool darknessWriteInProgress;

        private static float darknessDeadline;

        private static int darknessRestoreLevel;

        internal static void TriggerDarkness()
        {
            try
            {
                float proposedDeadline =
                    Time.unscaledTime + DarknessDurationSeconds;
                darknessDeadline = Math.Max(darknessDeadline, proposedDeadline);
                darknessActive = true;
                ApplyDarkness();
            }
            catch (Exception ex)
            {
                // The timer remains active. Update() retries when the hero's
                // vignette FSM is ready.
                TrapManager.Warn("Darkness Trap is waiting for the scene to become ready", ex);
            }
        }

        internal static void ObserveNativeDarknessRequest(
            ref int requestedLevel
        )
        {
            if (!darknessActive || darknessWriteInProgress)
            {
                return;
            }

            // Record DarknessRegion requests, even for level 2
            // Polling can't distinguish them from the trap's own level-2 override
            darknessRestoreLevel = requestedLevel;
            darknessApplied = true;
            requestedLevel = DarknessTrapLevel;
        }

        private static void ApplyDarkness()
        {
            try
            {
                int currentLevel = DarknessRegion.GetDarknessLevel();

                // Remember lighting changes during the trap so it restores the right level
                if (!darknessApplied || currentLevel != DarknessTrapLevel)
                {
                    darknessRestoreLevel = currentLevel;
                }

                darknessApplied = true;
                if (currentLevel != DarknessTrapLevel)
                {
                    SetDarknessLevel(DarknessTrapLevel);
                }
            }
            catch (Exception ex)
            {
                TrapManager.Warn("Darkness Trap could not update the native vignette", ex);
            }
        }

        internal static void RestoreDarkness()
        {
            try
            {
                if (darknessApplied &&
                    DarknessRegion.GetDarknessLevel() == DarknessTrapLevel)
                {
                    SetDarknessLevel(darknessRestoreLevel);
                }
            }
            catch (Exception ex)
            {
                TrapManager.Warn("Darkness Trap could not restore the native vignette", ex);
            }
            finally
            {
                darknessActive = false;
                darknessApplied = false;
                darknessDeadline = 0f;
                darknessRestoreLevel = 0;
            }
        }

        private static void SetDarknessLevel(int level)
        {
            darknessWriteInProgress = true;
            try
            {
                DarknessRegion.SetDarknessLevel(level);
            }
            finally
            {
                darknessWriteInProgress = false;
            }
        }

        internal static void Update()
        {
            if (darknessActive)
            {
                if (Time.unscaledTime >= darknessDeadline)
                {
                    RestoreDarkness();
                }
                else
                {
                    ApplyDarkness();
                }
            }
        }
    }
}

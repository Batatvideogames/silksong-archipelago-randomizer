using System;
using UnityEngine;

namespace SilksongRandomizer
{
    // Runs temporary traps without letting a failed effect block the AP item queue
    internal static class TrapManager
    {
        internal const int RosarySpillMinAmount =
            RosarySpillTrap.RosarySpillMinAmount;
        internal const int RosarySpillMaxAmount =
            RosarySpillTrap.RosarySpillMaxAmount;
        internal const float DarknessDurationSeconds =
            DarknessTrap.DarknessDurationSeconds;
        internal const float CursedCrestDurationSeconds =
            CursedCrestTrap.CursedCrestDurationSeconds;
        internal const float ShaderTrapDurationSeconds =
            ShaderTrap.ShaderTrapDurationSeconds;

        internal static bool IsCursedCrestActive =>
            CursedCrestTrap.IsCursedCrestActive;

        internal static bool HasCursedCrestSaveSnapshot =>
            CursedCrestTrap.HasCursedCrestSaveSnapshot;

        internal static void TriggerStagger() =>
            StaggerTrap.TriggerStagger();

        internal static void TriggerRosarySpill() =>
            RosarySpillTrap.TriggerRosarySpill();

        internal static void TriggerDarkness() =>
            DarknessTrap.TriggerDarkness();

        internal static void TriggerCursedCrest() =>
            CursedCrestTrap.TriggerCursedCrest();

        internal static void TriggerMuckmaggotStatus() =>
            MuckmaggotTrap.TriggerMuckmaggotStatus();

        internal static void TriggerShaderTrap() =>
            ShaderTrap.TriggerShaderTrap();

        internal static void RelinquishCursedCrestForNativeCurse() =>
            CursedCrestTrap.RelinquishCursedCrestForNativeCurse();

        internal static bool TryApplyLinkedStagger(Vector2 direction) =>
            StaggerTrap.TryApplyLinkedStagger(direction);

        internal static void ObserveNativeDarknessRequest(ref int level) =>
            DarknessTrap.ObserveNativeDarknessRequest(ref level);

        internal static void ObserveNativeMuckmaggotRequest(bool requested) =>
            MuckmaggotTrap.ObserveNativeMuckmaggotRequest(requested);

        internal static bool PrepareForNativeSlabCapture() =>
            CursedCrestTrap.PrepareForNativeSlabCapture() && NakedTrapManager.Reset();

        internal static void Update()
        {
            LiteracyTrap.Update();
            StaggerTrap.TryApplyPendingStagger();
            CursedCrestTrap.TryCompleteCursedCrestRuntimeRefresh();
            NakedTrapManager.Update();
            DarknessTrap.Update();
            ShaderTrap.Update();
            MuckmaggotTrap.Update();
            CursedCrestTrap.Update();
        }

        internal static void PrepareForSave()
        {
            CursedCrestTrap.PrepareForSave();
            NakedTrapManager.PrepareForSave();
        }

        internal static void ResumeAfterSave()
        {
            CursedCrestTrap.ResumeAfterSave();
            NakedTrapManager.ResumeAfterSave();
        }

        internal static void ResetTransientEffects()
        {
            CursedCrestTrap.ClearSaveSnapshot();
            StaggerTrap.Reset();
            LiteracyTrap.Reset();
            DarknessTrap.RestoreDarkness();
            ShaderTrap.RestoreShaderTrap();
            MuckmaggotTrap.RestoreMuckmaggotStatus();
            CursedCrestTrap.Reset();
            NakedTrapManager.Reset();
        }

        internal static void Warn(string message, Exception exception = null)
        {
            string detail = exception == null
                ? message
                : message + ": " + exception.Message;
            if (RandomizerPlugin.Log != null)
            {
                RandomizerPlugin.Log.LogWarning("[RANDOMIZER] " + detail);
            }
            else
            {
                Debug.LogWarning("[RANDOMIZER] " + detail);
            }
        }
    }
}

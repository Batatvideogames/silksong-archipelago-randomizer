using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace SilksongRandomizer.Patches
{
    [HarmonyPatch(typeof(InputHandler), "SetCursorVisible")]
    internal static class ConnectionGuiCursorPatch
    {
        [HarmonyPrefix]
        private static void Prefix(ref bool __0)
        {
            if (RandomizerPlugin.IsConnectionGuiOpen)
            {
                __0 = true;
            }
        }
    }

    [HarmonyPatch(
        typeof(GameMap),
        nameof(GameMap.SetupMap),
        new[] { typeof(bool) }
    )]
    internal static class CheckMapMarkerSetupPatch
    {
        private static void Postfix(GameMap __instance)
        {
            CheckMapMarkerManager.Refresh(__instance);
        }
    }

    [HarmonyPatch(typeof(GameMap), nameof(GameMap.WorldMap))]
    internal static class CheckMapMarkerWorldMapPatch
    {
        private static void Postfix(GameMap __instance)
        {
            CheckMapMarkerManager.ShowMap(__instance);
            RandomizedItemMarkerManager.Update(__instance);
            CheckMapMarkerManager.IncludeVisibleMarkersInPanBounds(
                __instance
            );
        }
    }

    [HarmonyPatch(typeof(GameMap), nameof(GameMap.TryOpenQuickMap))]
    internal static class CheckMapMarkerQuickMapPatch
    {
        private static void Postfix(GameMap __instance, bool __result)
        {
            if (__result)
            {
                CheckMapMarkerManager.ShowMap(__instance);
                RandomizedItemMarkerManager.Update(__instance);
            }
        }
    }

    [HarmonyPatch(typeof(GameMap), "DisableAllAreas")]
    internal static class CheckMapMarkerHidePatch
    {
        private static void Prefix(GameMap __instance)
        {
            CheckMapMarkerManager.HideMap(__instance);
            RandomizedItemMarkerManager.Update(__instance);
        }
    }

    [HarmonyPatch(typeof(GameMap), "OnDisable")]
    internal static class CheckMapMarkerDisablePatch
    {
        private static void Prefix(GameMap __instance)
        {
            CheckMapMarkerManager.HideMap(__instance);
            RandomizedItemMarkerManager.Update(__instance);
        }
    }

    [HarmonyPatch(typeof(GameMap), "Update")]
    internal static class CheckMapMarkerUpdatePatch
    {
        private static void Postfix(GameMap __instance)
        {
            CheckMapMarkerManager.ProcessPendingMarkerStateRefresh(
                __instance
            );
        }
    }

    [HarmonyPatch(typeof(GameMap), "OnDestroy")]
    internal static class CheckMapMarkerDestroyPatch
    {
        private static void Prefix(GameMap __instance)
        {
            CheckMapMarkerManager.Clear(__instance);
        }
    }

    [HarmonyPatch(typeof(SaveState), nameof(SaveState.CheckLocation))]
    internal static class CheckMapMarkerLocalCheckPatch
    {
        private static void Postfix(string locationName)
        {
            CheckMapMarkerManager.HideCheckedLocation(locationName);
            if (string.Equals(
                    LocationSet.GetCanonicalLocationName(locationName),
                    Archipelago.GoalLocationName,
                    StringComparison.OrdinalIgnoreCase
                ))
            {
                CheckMapMarkerManager.RequestCurrentMarkerStateRefresh();
            }
        }
    }

    [HarmonyPatch(
        typeof(SaveState),
        nameof(SaveState.CommitReceivedItemAtIndex)
    )]
    internal static class CheckMapMarkerReceivedItemPatch
    {
        private static void Postfix(bool __result, string itemName)
        {
            if (__result)
            {
                if (EnemySoulMapMarkers.IsSoulItem(itemName)) CheckMapMarkerManager.RefreshCurrentMap();
                else CheckMapMarkerManager.RequestCurrentMarkerStateRefresh();
            }
        }
    }

    [HarmonyPatch(
        typeof(Archipelago),
        nameof(Archipelago.SynchronizeSaveState)
    )]
    internal static class CheckMapMarkerReconcilePatch
    {
        private static void Postfix()
        {
            CheckMapMarkerManager.RefreshCurrentMap();
        }
    }

    [HarmonyPatch(typeof(SaveState), nameof(SaveState.CacheHint))]
    internal static class CheckMapMarkerCacheHintPatch
    {
        private static void Postfix(
            SaveState.HintData hint,
            bool __result)
        {
            if (__result && hint != null)
            {
                string canonicalLocationName =
                    LocationSet.GetCanonicalLocationName(
                        hint.locationName
                    );
                if (!string.IsNullOrWhiteSpace(canonicalLocationName))
                {
                    CheckMapMarkerManager.RefreshHintedLocation(
                        canonicalLocationName
                    );
                }
            }
        }
    }

    [HarmonyPatch(typeof(SaveState), nameof(SaveState.GetHint))]
    internal static class CheckMapMarkerCachedHintPatch
    {
        private static readonly HashSet<string> RefreshedHintLocations =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static SaveState refreshedHintOwner;

        private static void Postfix(
            SaveState __instance,
            string locationName,
            bool __result)
        {
            if (!ReferenceEquals(refreshedHintOwner, __instance))
            {
                refreshedHintOwner = __instance;
                RefreshedHintLocations.Clear();
            }

            string canonicalLocationName =
                LocationSet.GetCanonicalLocationName(locationName);
            if (__result &&
                !string.IsNullOrWhiteSpace(canonicalLocationName) &&
                RefreshedHintLocations.Add(canonicalLocationName))
            {
                // Shop getters ask for the same hint repeatedly
                // Refresh its outline without rerunning map logic
                CheckMapMarkerManager.RefreshHintedLocation(
                    canonicalLocationName
                );
            }
        }
    }

    [HarmonyPatch(
        typeof(GameManager),
        "SetLoadedGameData",
        new[] { typeof(SaveGameData), typeof(int) }
    )]
    internal static class CheckMapMarkerLoadPatch
    {
        private static void Postfix()
        {
            CheckMapMarkerManager.RefreshCurrentMap();
        }
    }
}

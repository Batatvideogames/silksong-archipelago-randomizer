using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace SilksongRandomizer.Patches
{
    internal static partial class CheckMapMarkerManager
    {
        private static void RefreshMarkerStates(
            GameMap map,
            SaveState state
        )
        {
            if (map == null || state == null)
            {
                return;
            }

            IReadOnlyDictionary<string, MapCheckReachability>
                reachabilityByLocation =
                    MapLogicEvaluator.EvaluateAll(
                        state,
                        MarkersByLocation.Keys,
                        RandomizerPlugin.Instance?.ShowMapTricks == true
                    );
            ReachabilityByLocation.Clear();
            foreach (KeyValuePair<string, MapCheckReachability> entry in
                reachabilityByLocation)
            {
                ReachabilityByLocation[entry.Key] = entry.Value;
            }
            foreach (MarkerRecord marker in GetUniqueMarkers())
            {
                RefreshMarkerState(
                    map,
                    state,
                    marker,
                    reachabilityByLocation
                );
            }

            IncludeVisibleMarkersInPanBounds(map);
            markerStatesDirty = false;
            lastMarkerStateRefreshFrame = Time.frameCount;
        }

        private static void RefreshMarkerState(
            GameMap map,
            SaveState state,
            MarkerRecord marker,
            IReadOnlyDictionary<string, MapCheckReachability>
                reachabilityByLocation
        )
        {
            if (map == null || state == null || marker == null)
            {
                return;
            }

            List<string> activeLocationNames =
                GetActiveLocationNames(state, marker).ToList();
            bool visible = ShouldShowMarker(
                state,
                map,
                marker,
                activeLocationNames.Count > 0
            );
            if (RefreshCategoryCluster(map, state, marker, activeLocationNames, visible, reachabilityByLocation))
                return;
            bool logicUnknown =
                activeLocationNames.Any(locationName =>
                    MapLogicEvaluator.RequiresLogicVerification(
                        state,
                        JournalRandomization.MarkerLogicName(locationName, marker.Scene.Name)
                    )
                );
            Sprite categorySprite = !logicUnknown && RandomizerPlugin.Instance?.UseCategoryMapIcons == true
                ? CategoryMapIcons.GetSprite(state, activeLocationNames) : null;
            Sprite sprite = categorySprite ?? GetMarkerSprite(logicUnknown);
            if (marker.Renderer != null && sprite != null)
            {
                marker.Renderer.sprite = sprite;
                SetMarkerWorldScale(marker.Renderer.transform, map, sprite);
                bool allUnreachable =
                    activeLocationNames.Count > 0 &&
                    activeLocationNames.All(locationName =>
                        reachabilityByLocation != null &&
                        reachabilityByLocation.TryGetValue(
                            JournalRandomization.MarkerLogicName(locationName, marker.Scene.Name),
                            out MapCheckReachability reachability
                        ) &&
                        reachability == MapCheckReachability.Unreachable
                    );
                float alpha = allUnreachable ? 0.48f : 1f;
                marker.Renderer.color = new Color(1f, 1f, 1f, alpha);
            }
            RefreshTrickBadge(marker, visible && activeLocationNames.Any(name =>
                reachabilityByLocation != null && reachabilityByLocation.TryGetValue(
                    JournalRandomization.MarkerLogicName(name, marker.Scene.Name), out var result) &&
                result == MapCheckReachability.TrickOnly));

            bool hinted = activeLocationNames.Any(locationName =>
                HasCachedHint(state, locationName)
            );
            if (marker.OutlineRenderer != null)
            {
                Sprite outlineSprite = categorySprite != null
                    ? CategoryMapIcons.GetOutline(categorySprite) : GetMarkerOutlineSprite(logicUnknown);
                if (outlineSprite != null)
                {
                    marker.OutlineRenderer.sprite = outlineSprite;
                }
                marker.OutlineRenderer.gameObject.SetActive(
                    visible && hinted && outlineSprite != null
                );
                marker.OutlineRenderer.color = Color.white;
            }
            if (marker.MarkerObject != null &&
                marker.MarkerObject.activeSelf != visible)
            {
                marker.MarkerObject.SetActive(visible);
            }
        }

        private static bool ShouldShowMarker(
            SaveState state,
            GameMap map,
            MarkerRecord marker,
            bool hasActiveLocations
        )
        {
            if (state == null || map == null || marker == null ||
                marker.Scene == null ||
                !hasActiveLocations)
            {
                return false;
            }

            switch ((RandomizerPlugin.Instance?.LocationMapMarkers ?? CheckMapMarkerMode.All))
            {
                case CheckMapMarkerMode.MappedRooms:
                    return marker.Scene.IsMapped;
                case CheckMapMarkerMode.OwnedMaps:
                    return IsAreaMapOwned(map, marker.Scene);
                case CheckMapMarkerMode.All:
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsAreaMapOwned(
            GameMap map,
            GameMapScene scene
        )
        {
            PlayerData playerData = PlayerData.instance;
            if (map == null || scene == null || playerData == null)
            {
                return false;
            }
            if (playerData.mapAllRooms)
            {
                return true;
            }

            try
            {
                Array zoneInfos = MapZoneInfoField?.GetValue(map) as Array;
                int zoneIndex = (int)map.GetMapZoneForScene(scene.transform);
                if (zoneInfos == null ||
                    zoneIndex < 0 ||
                    zoneIndex >= zoneInfos.Length)
                {
                    return false;
                }

                object zoneInfo = zoneInfos.GetValue(zoneIndex);
                FieldInfo parentsField =
                    AccessTools.Field(zoneInfo.GetType(), "Parents");
                IEnumerable parents =
                    parentsField?.GetValue(zoneInfo) as IEnumerable;
                if (parents == null)
                {
                    return false;
                }

                foreach (object parentInfo in parents)
                {
                    if (parentInfo == null)
                    {
                        continue;
                    }

                    Type parentType = parentInfo.GetType();
                    GameObject parentObject =
                        AccessTools.Field(parentType, "Parent")
                            ?.GetValue(parentInfo) as GameObject;
                    if (parentObject == null ||
                        parentObject.transform != scene.transform.parent)
                    {
                        continue;
                    }

                    string playerDataBool =
                        AccessTools.Field(parentType, "PlayerDataBool")
                            ?.GetValue(parentInfo) as string;
                    return !string.IsNullOrWhiteSpace(playerDataBool) &&
                           playerData.GetBool(playerDataBool);
                }
            }
            catch (Exception ex)
            {
                if (!loggedMapOwnershipFailure)
                {
                    loggedMapOwnershipFailure = true;
                    RandomizerPlugin.Log?.LogWarning(
                        "[RANDOMIZER] Could not inspect map ownership; " +
                        "Owned Maps check markers will fail closed: " +
                        ex.Message
                    );
                }
            }

            return false;
        }

        private static Sprite GetMarkerSprite(bool logicUnknown)
        {
            RandomizerPlugin plugin = RandomizerPlugin.Instance;
            if (logicUnknown)
            {
                return plugin?.LogicUnknownIcon ??
                       plugin?.MapCheckIcon ??
                       plugin?.ArchipelagoIcon;
            }
            return plugin?.MapCheckIcon ?? plugin?.ArchipelagoIcon;
        }

        private static Sprite GetMarkerOutlineSprite(bool logicUnknown)
        {
            RandomizerPlugin plugin = RandomizerPlugin.Instance;
            return logicUnknown
                ? plugin?.LogicUnknownOutlineIcon ??
                  plugin?.MapCheckOutlineIcon
                : plugin?.MapCheckOutlineIcon;
        }

        private static bool HasCachedHint(
            SaveState state,
            string locationName
        )
        {
            return state?.receivedHints?.Any(hint =>
                    hint != null &&
                    string.Equals(
                        LocationSet.GetCanonicalLocationName(
                            hint.locationName
                        ),
                        locationName,
                        StringComparison.OrdinalIgnoreCase
                    )
                ) == true;
        }
    }
}

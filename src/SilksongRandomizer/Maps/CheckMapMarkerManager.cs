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
        private sealed class MarkerRecord
        {
            internal readonly List<string> LocationNames;
            internal readonly GameMapScene Scene;
            internal readonly GameObject MarkerObject;
            internal readonly SpriteRenderer Renderer;
            internal readonly SpriteRenderer OutlineRenderer;
            internal readonly MapMarkerPositionConfidence Confidence;
            internal readonly Vector2 MapPosition;
            internal readonly Dictionary<string, MarkerRecord> CategoryMarkers = new Dictionary<string, MarkerRecord>();
            internal int SortingOrder;
            internal SpriteRenderer TrickBadge;

            internal MarkerRecord(
                string locationName,
                GameMapScene scene,
                GameObject markerObject,
                SpriteRenderer renderer,
                SpriteRenderer outlineRenderer,
                MapMarkerPositionConfidence confidence,
                Vector2 mapPosition
            )
            {
                LocationNames = new List<string> { locationName };
                Scene = scene;
                MarkerObject = markerObject;
                Renderer = renderer;
                OutlineRenderer = outlineRenderer;
                Confidence = confidence;
                MapPosition = mapPosition;
                SortingOrder = renderer.sortingOrder;
            }

            internal string LocationName =>
                LocationNames.Count > 0 ? LocationNames[0] : string.Empty;

            internal void AddLocation(string locationName)
            {
                if (!LocationNames.Any(name =>
                        string.Equals(
                            name,
                            locationName,
                            StringComparison.OrdinalIgnoreCase
                        )))
                {
                    LocationNames.Add(locationName);
                }
            }

            internal void RemoveLocation(string locationName)
            {
                LocationNames.RemoveAll(name =>
                    string.Equals(
                        name,
                        locationName,
                        StringComparison.OrdinalIgnoreCase
                    )
                );
            }
        }

        private sealed class DesiredMarker
        {
            internal readonly string LocationName;
            internal readonly GameMapScene Scene;
            internal readonly Vector2 MapPosition;
            internal readonly MapMarkerPositionConfidence Confidence;

            internal DesiredMarker(
                string locationName,
                GameMapScene scene,
                Vector2 mapPosition,
                MapMarkerPositionConfidence confidence
            )
            {
                LocationName = locationName;
                Scene = scene;
                MapPosition = mapPosition;
                Confidence = confidence;
            }
        }

        private static readonly Dictionary<string, List<MarkerRecord>>
            MarkersByLocation =
            new Dictionary<string, List<MarkerRecord>>(
                StringComparer.OrdinalIgnoreCase
            );
        private static readonly Dictionary<string, MapCheckReachability>
            ReachabilityByLocation =
            new Dictionary<string, MapCheckReachability>(
                StringComparer.OrdinalIgnoreCase
            );

        private const float AnchorToleranceSquared = 0.000001f;

        private static readonly FieldInfo MapZoneInfoField =
            AccessTools.Field(typeof(GameMap), "mapZoneInfo");
        private static readonly FieldInfo MarkerParentField =
            AccessTools.Field(typeof(GameMap), "markerParent");
        private static readonly FieldInfo CompassIconField =
            AccessTools.Field(typeof(GameMap), "compassIcon");
        private static readonly FieldInfo MapManagerField =
            AccessTools.Field(typeof(GameMap), "mapManager");
        private static readonly FieldInfo MapCameraField =
            AccessTools.Field(typeof(InventoryMapManager), "mapCamera");
        private static readonly PropertyInfo SceneMapTargetScaleProperty =
            AccessTools.Property(typeof(InventoryMapManager), "SceneMapTargetScale");
        private static readonly FieldInfo InputHandlerField =
            AccessTools.Field(typeof(GameMap), "inputHandler");
        private static readonly FieldInfo MarkerScrollAreaField =
            AccessTools.Field(
                typeof(InventoryMapManager),
                "markerScrollArea"
            );
        private static readonly FieldInfo GameMapMarkerScrollAreaField =
            AccessTools.Field(typeof(GameMap), "mapMarkerScrollArea");
        private static readonly FieldInfo MapMarkerBoundsField =
            AccessTools.Field(typeof(GameMap), "MapMarkerBounds");
        private static readonly FieldInfo ZoomedBoundsField =
            AccessTools.Field(typeof(GameMap), "ZoomedBounds");
        private static readonly MethodInfo PositionLocalBoundsMethod =
            AccessTools.Method(typeof(GameMap), "GetPositionLocalBounds");

        private static GameMap currentMap;
        private static GameMap displayedMap;
        private static GameObject markerRoot;
        private static Transform nativeMarkerParent;
        private static SpriteRenderer nativePinRenderer;
        private static Material markerMaterial;
        private static Material outlineMaterial;
        private static bool loggedMapOwnershipFailure;
        private static bool loggedMarkerHostFailure;
        private static bool loggedPanBoundsFailure;
        private static bool loggedBuildSummary;
        private static bool markerStatesDirty;
        private static bool markerBuildDirty;
        private static int lastMarkerStateRefreshFrame = -1;
        private static int lastTooltipHitTestFrame = -1;
        private static bool tooltipInputArmed;
        private static bool tooltipMapWasActive;
        private static Vector2 tooltipMouseOrigin;

        internal static void Refresh(GameMap map)
        {
            if (map == null)
            {
                Clear();
                return;
            }

            SaveState state = SaveState.Instance;
            if (state == null ||
                (RandomizerPlugin.Instance?.LocationMapMarkers ?? CheckMapMarkerMode.All) == CheckMapMarkerMode.Off)
            {
                Clear();
                currentMap = map;
                return;
            }

            if (currentMap == null || currentMap != map)
            {
                Clear();
                currentMap = map;
            }

            markerBuildDirty = true;
            markerStatesDirty = true;
            ProcessPendingMarkerStateRefresh(map);
        }

        internal static bool IsMapDisplayed(GameMap map)
        {
            return map != null && map == displayedMap && map.isActiveAndEnabled;
        }

        internal static void ShowMap(GameMap map)
        {
            if (map == null)
            {
                return;
            }
            if (map != currentMap)
            {
                Refresh(map);
            }
            displayedMap = map;
            ProcessPendingMarkerStateRefresh(map);
            if (markerRoot != null)
            {
                markerRoot.SetActive(true);
            }
        }

        internal static void HideMap(GameMap map)
        {
            if (map != displayedMap)
            {
                return;
            }
            displayedMap = null;
            SetHoveredMarker(null);
            if (markerRoot != null)
            {
                markerRoot.SetActive(false);
            }
        }

        internal static void ApplyDisplaySettings()
        {
            GameMap map = currentMap;
            if (map == null) return;
            bool displayed = IsMapDisplayed(map);
            Refresh(map);
            if (displayed) ShowMap(map);
        }

        internal static void RefreshCurrentMap()
        {
            GameMap map = currentMap;
            if (map != null)
            {
                Refresh(map);
            }
        }

        internal static void RequestCurrentMarkerStateRefresh()
        {
            markerStatesDirty = true;
        }

        internal static void ProcessPendingMarkerStateRefresh(GameMap map)
        {
            if (!markerStatesDirty || map == null || map != currentMap ||
                lastMarkerStateRefreshFrame == Time.frameCount)
            {
                return;
            }

            if (!IsMapDisplayed(map))
            {
                return;
            }

            SaveState state = SaveState.Instance;
            if (state != null)
            {
                if (markerBuildDirty)
                {
                    if (!BuildMarkers(map, state))
                    {
                        return;
                    }
                    markerBuildDirty = false;
                }
                RefreshMarkerStates(map, state);
                if (markerRoot != null)
                {
                    markerRoot.SetActive(true);
                }
            }
        }

        internal static void RefreshHintedLocation(string locationName)
        {
            GameMap map = currentMap;
            SaveState state = SaveState.Instance;
            string canonicalName =
                LocationSet.GetCanonicalLocationName(locationName);
            if (map == null || state == null ||
                string.IsNullOrWhiteSpace(canonicalName) ||
                !MarkersByLocation.TryGetValue(
                    canonicalName,
                    out List<MarkerRecord> locationMarkers
                ))
            {
                return;
            }

            // A hint only changes this check's white outline
            // Reuse the current reachability results
            foreach (MarkerRecord marker in
                locationMarkers.Where(marker => marker != null)
                    .Distinct()
                    .ToArray())
            {
                RefreshMarkerState(
                    map,
                    state,
                    marker,
                    ReachabilityByLocation
                );
            }
        }

        internal static void HideCheckedLocation(string locationName)
        {
            GameMap map = currentMap;
            SaveState state = SaveState.Instance;
            string canonicalName =
                LocationSet.GetCanonicalLocationName(locationName);
            if (map != null &&
                state != null &&
                !string.IsNullOrWhiteSpace(canonicalName) &&
                MarkersByLocation.TryGetValue(
                    canonicalName,
                    out List<MarkerRecord> locationMarkers
                ))
            {
                foreach (MarkerRecord marker in locationMarkers.ToArray())
                {
                    if (marker != null)
                    {
                        RefreshMarkerState(
                            map,
                            state,
                            marker,
                            ReachabilityByLocation
                        );
                    }
                }
            }
        }

        internal static void Clear(GameMap map = null)
        {
            if (map != null && currentMap != null && map != currentMap)
            {
                return;
            }

            SetHoveredMarker(null);
            foreach (MarkerRecord marker in GetUniqueMarkers())
            {
                if (marker.MarkerObject != null)
                {
                    UnityEngine.Object.Destroy(marker.MarkerObject);
                }
            }

            if (markerRoot != null)
            {
                markerRoot.SetActive(false);
                UnityEngine.Object.Destroy(markerRoot);
            }
            if (markerMaterial != null) UnityEngine.Object.Destroy(markerMaterial);
            if (outlineMaterial != null) UnityEngine.Object.Destroy(outlineMaterial);
            markerMaterial = null;
            outlineMaterial = null;
            markerRoot = null;
            displayedMap = null;
            MarkersByLocation.Clear();
            ReachabilityByLocation.Clear();
            currentMap = null;
            nativeMarkerParent = null;
            nativePinRenderer = null;
            loggedMapOwnershipFailure = false;
            loggedMarkerHostFailure = false;
            loggedPanBoundsFailure = false;
            loggedBuildSummary = false;
            markerStatesDirty = false;
            markerBuildDirty = false;
            lastMarkerStateRefreshFrame = -1;
            lastTooltipHitTestFrame = -1;
            tooltipInputArmed = false;
            tooltipMapWasActive = false;
            tooltipMouseOrigin = Vector2.zero;
        }

        private static Rect tooltipBounds;
        private static float tooltipScroll, tooltipScrollMaximum;
        private static string tooltipScrollKey;
    }
}

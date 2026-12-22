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
        private static bool TryResolveNativeMarkerHost(GameMap map)
        {
            if (map == null)
            {
                return false;
            }
            if (nativeMarkerParent != null &&
                nativePinRenderer != null)
            {
                return true;
            }

            nativeMarkerParent =
                MarkerParentField?.GetValue(map) as Transform;
            GameObject compassIcon =
                CompassIconField?.GetValue(map) as GameObject;
            Transform compassParent = compassIcon?.transform.parent;

            if (nativeMarkerParent == null && compassParent != null)
            {
                nativeMarkerParent = compassParent
                    .Cast<Transform>()
                    .FirstOrDefault(child =>
                        child != null &&
                        string.Equals(
                            child.name,
                            "Map Markers",
                            StringComparison.OrdinalIgnoreCase
                        )
                    );
            }
            if (nativeMarkerParent == null)
            {
                nativeMarkerParent = map
                    .GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(child =>
                        child != null &&
                        string.Equals(
                            child.name,
                            "Map Markers",
                            StringComparison.OrdinalIgnoreCase
                        )
                    );
            }

            // GameMap.OnAwake puts shimmer settings on the marker's root renderer
            // Try a child renderer if the root has none
            nativePinRenderer = nativeMarkerParent?
                .Cast<Transform>()
                .Select(child =>
                    child?.GetComponent<SpriteRenderer>()
                )
                .FirstOrDefault(renderer => renderer != null);
            if (nativePinRenderer == null)
            {
                nativePinRenderer = nativeMarkerParent?
                    .GetComponentsInChildren<SpriteRenderer>(true)
                    .FirstOrDefault(renderer => renderer != null);
            }
            return nativeMarkerParent != null &&
                   nativePinRenderer != null;
        }

        private static bool TryProjectPosition(
            GameMap map,
            GameMapScene scene,
            MapCheckPosition position,
            out Vector2 mapPosition
        )
        {
            mapPosition = Vector2.zero;
            if (map == null || scene == null)
            {
                return false;
            }
            if (CheckMapMarkerManifest.TryGetDirectMapPosition(
                    position.LocationName,
                    out mapPosition
                ))
            {
                return IsFinite(mapPosition.x) &&
                       IsFinite(mapPosition.y);
            }
            if (scene.transform.parent == null)
            {
                return false;
            }

            // Same calculation as GameMap.GetMapPosition, without needing private members
            Vector3 sceneLocal = scene.transform.localPosition;
            Vector3 parentLocal = scene.transform.parent.localPosition;
            Vector2 roomMapCenter = new Vector2(
                sceneLocal.x + parentLocal.x,
                sceneLocal.y + parentLocal.y
            );

            // Rooms without a BoundsSprite use their map scene's centre
            if (scene.BoundsSprite == null)
            {
                mapPosition = roomMapCenter;
                return IsFinite(mapPosition.x) &&
                       IsFinite(mapPosition.y);
            }
            if (
                position.SceneSize.x <= 0f ||
                position.SceneSize.y <= 0f)
            {
                return false;
            }

            Vector2 roomMapSize =
                (Vector2)scene.BoundsSprite.bounds.size *
                (Vector2)scene.transform.localScale;

            mapPosition = new Vector2(
                roomMapCenter.x - (roomMapSize.x * 0.5f) +
                (
                    position.PositionInScene.x /
                    position.SceneSize.x *
                    roomMapSize.x
                ),
                roomMapCenter.y - (roomMapSize.y * 0.5f) +
                (
                    position.PositionInScene.y /
                    position.SceneSize.y *
                    roomMapSize.y
                )
            );
            return IsFinite(mapPosition.x) && IsFinite(mapPosition.y);
        }

        private static bool TryGetProjectedMapPosition(
            GameMap map,
            string locationName,
            out GameMapScene projectedScene,
            out Vector2 mapPosition
        )
        {
            projectedScene = null;
            mapPosition = Vector2.zero;
            if (map == null || string.IsNullOrWhiteSpace(locationName))
            {
                return false;
            }

            string canonicalName =
                LocationSet.GetCanonicalLocationName(locationName);
            Dictionary<string, GameMapScene> scenes =
                map.GetComponentsInChildren<GameMapScene>(true)
                    .Where(scene => scene != null)
                    .GroupBy(
                        scene => scene.Name,
                        StringComparer.OrdinalIgnoreCase
                    )
                    .ToDictionary(
                        group => group.Key,
                        group => group.First(),
                        StringComparer.OrdinalIgnoreCase
                    );

            foreach (MapCheckPosition basePosition in
                     CheckMapMarkerManifest.GetPositions())
            {
                MapCheckPosition position =
                    CheckMapMarkerManifest.ResolveCurrentWorldVariant(
                        basePosition
                    );
                if (!string.Equals(
                        LocationSet.GetCanonicalLocationName(
                            position.LocationName
                        ),
                        canonicalName,
                        StringComparison.OrdinalIgnoreCase) ||
                    !scenes.TryGetValue(
                        position.SceneName,
                        out GameMapScene scene) ||
                    !TryProjectPosition(
                        map,
                        scene,
                        position,
                        out mapPosition))
                {
                    continue;
                }

                projectedScene = scene;
                return true;
            }

            return false;
        }

        internal static bool TryGetProjectedWorldPosition(
            GameMap map,
            string locationName,
            out Vector3 worldPosition
        )
        {
            worldPosition = Vector3.zero;
            if (!TryGetProjectedMapPosition(
                    map,
                    locationName,
                    out _,
                    out Vector2 mapPosition))
            {
                return false;
            }

            worldPosition = map.transform.TransformPoint(
                new Vector3(mapPosition.x, mapPosition.y, -1f)
            );
            return true;
        }

        internal static bool TryGetProjectedLocalBoundsPosition(
            GameMap map,
            string locationName,
            out GlobalEnums.MapZone mapZone,
            out Vector2 localBoundsPosition
        )
        {
            mapZone = default;
            localBoundsPosition = Vector2.zero;
            if (PositionLocalBoundsMethod == null ||
                !TryGetProjectedMapPosition(
                    map,
                    locationName,
                    out GameMapScene scene,
                    out Vector2 mapPosition))
            {
                return false;
            }

            mapZone = map.GetMapZoneForScene(scene.transform);
            try
            {
                object projected = PositionLocalBoundsMethod.Invoke(
                    map,
                    new object[] { mapPosition, mapZone }
                );
                if (projected is Vector2 position &&
                    IsFinite(position.x) &&
                    IsFinite(position.y))
                {
                    localBoundsPosition = position;
                    return true;
                }
            }
            catch (Exception)
            {
                return false;
            }

            return false;
        }

        internal static void IncludeVisibleMarkersInPanBounds(GameMap map)
        {
            if (map == null || map != currentMap ||
                MapMarkerBoundsField == null ||
                GameMapMarkerScrollAreaField == null ||
                ZoomedBoundsField == null || SceneMapTargetScaleProperty == null)
            {
                return;
            }

            try
            {
                Bounds markerBounds =
                    (Bounds)MapMarkerBoundsField.GetValue(map);
                Bounds scrollArea =
                    (Bounds)GameMapMarkerScrollAreaField.GetValue(map);
                if (scrollArea.size.x <= 0f ||
                    scrollArea.size.y <= 0f ||
                    !IsFinite(markerBounds.center.x) ||
                    !IsFinite(markerBounds.center.y))
                {
                    return;
                }

                Camera camera = GetMapCamera(map);
                if (camera == null || map.transform.parent == null)
                {
                    return;
                }
                // AP tooltips use the camera centre, not the pin placement area.
                Vector3 cameraCentre = map.transform.parent.InverseTransformPoint(
                    camera.ViewportToWorldPoint(new Vector3(0.5f, 0.5f,
                        camera.WorldToViewportPoint(map.transform.position).z)));
                InventoryMapManager mapManager =
                    MapManagerField?.GetValue(map) as InventoryMapManager;
                if (mapManager == null) return;
                Vector3 zoomScale = (Vector3)SceneMapTargetScaleProperty.GetValue(mapManager);
                Vector3 markerScale = mapManager.SceneMapMarkerTargetScale;
                Bounds focusBounds = (Bounds)ZoomedBoundsField.GetValue(map);

                foreach (MarkerRecord marker in GetDisplayedMarkers())
                {
                    if (marker?.MarkerObject == null ||
                        !marker.MarkerObject.activeInHierarchy)
                    {
                        continue;
                    }

                    Vector3 position = map.transform.InverseTransformPoint(marker.MarkerObject.transform.position);
                    Vector3 focusPosition = new Vector3(
                        cameraCentre.x / zoomScale.x - position.x,
                        cameraCentre.y / zoomScale.y - position.y,
                        focusBounds.center.z
                    );
                    focusBounds.Encapsulate(focusPosition);
                    Vector3 markerFocusPosition = new Vector3(
                        cameraCentre.x / markerScale.x - position.x,
                        cameraCentre.y / markerScale.y - position.y,
                        markerBounds.center.z);
                    markerBounds.Encapsulate(new Bounds(markerFocusPosition,
                        new Vector3(scrollArea.size.x / markerScale.x,
                            scrollArea.size.y / markerScale.y, scrollArea.size.z)));
                }

                ZoomedBoundsField.SetValue(map, focusBounds);
                MapMarkerBoundsField.SetValue(map, markerBounds);
            }
            catch (Exception ex)
            {
                if (!loggedPanBoundsFailure)
                {
                    loggedPanBoundsFailure = true;
                    RandomizerPlugin.Log?.LogWarning(
                        "[RANDOMIZER] Could not extend map panning for " +
                        "AP check-marker focus: " + ex.Message
                    );
                }
            }
        }

        private static void SetMarkerWorldScale(
            Transform marker,
            GameMap map,
            Sprite sprite
        )
        {
            if (marker == null || map == null || sprite == null ||
                marker.parent == null)
            {
                return;
            }

            const float targetMapSize = 0.42f;
            float spriteSize = Math.Max(
                sprite.bounds.size.x,
                sprite.bounds.size.y
            );
            if (spriteSize <= 0f)
            {
                return;
            }

            Vector3 mapScale = map.transform.lossyScale;
            Vector3 desiredWorldScale = new Vector3(
                mapScale.x * targetMapSize / spriteSize,
                mapScale.y * targetMapSize / spriteSize,
                mapScale.z
            );
            Vector3 parentScale = marker.parent.lossyScale;
            marker.localScale = new Vector3(
                SafeDivide(desiredWorldScale.x, parentScale.x),
                SafeDivide(desiredWorldScale.y, parentScale.y),
                SafeDivide(desiredWorldScale.z, parentScale.z)
            );
        }

        private static float SafeDivide(float value, float divisor)
        {
            return Math.Abs(divisor) < 0.0001f ? value : value / divisor;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}

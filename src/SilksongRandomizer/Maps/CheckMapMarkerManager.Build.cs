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
        private static bool BuildMarkers(GameMap map, SaveState state)
        {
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

            if (!TryResolveNativeMarkerHost(map))
            {
                if (!loggedMarkerHostFailure)
                {
                    loggedMarkerHostFailure = true;
                    RandomizerPlugin.Log?.LogWarning(
                        "[RANDOMIZER] AP map-marker host was not found; " +
                        "check markers cannot be rendered."
                    );
                }
                return false;
            }

            int supportedCount = 0;
            int existingCount = 0;
            int inactiveCount = 0;
            int missingSceneCount = 0;
            int projectionFailureCount = 0;
            int createdCount = 0;
            int groupedCount = 0;
            int removedCount = 0;

            List<MapCheckPosition> positions =
                CheckMapMarkerManifest.GetPositions().ToList();
            List<DesiredMarker> desiredMarkers =
                new List<DesiredMarker>();
            Dictionary<string, List<DesiredMarker>> desiredByLocation =
                new Dictionary<string, List<DesiredMarker>>(
                    StringComparer.OrdinalIgnoreCase
                );

            foreach (MapCheckPosition basePosition in positions)
            {
                MapCheckPosition position =
                    CheckMapMarkerManifest.ResolveCurrentWorldVariant(
                        basePosition
                    );
                supportedCount++;
                string canonicalName =
                    LocationSet.GetCanonicalLocationName(
                        position.LocationName
                    );
                if (string.IsNullOrWhiteSpace(canonicalName))
                {
                    inactiveCount++;
                    continue;
                }
                if (
                    !state.IsLocationEnabled(canonicalName) ||
                    !state.IsLocationInSeed(canonicalName) ||
                    state.IsLocationChecked(canonicalName))
                {
                    inactiveCount++;
                    continue;
                }
                if (!scenes.TryGetValue(
                        position.SceneName,
                        out GameMapScene scene
                    ))
                {
                    missingSceneCount++;
                    continue;
                }
                if (!TryProjectPosition(
                        map,
                        scene,
                        position,
                        out Vector2 mapPosition
                    ))
                {
                    projectionFailureCount++;
                    continue;
                }

                if (!desiredByLocation.TryGetValue(
                        canonicalName,
                        out List<DesiredMarker> locationMarkers
                    ))
                {
                    locationMarkers = new List<DesiredMarker>();
                    desiredByLocation.Add(canonicalName, locationMarkers);
                }
                if (locationMarkers.Any(desired =>
                    IsSameAnchor(
                        desired.Scene,
                        desired.MapPosition,
                        scene,
                        mapPosition
                    )))
                {
                    continue;
                }

                DesiredMarker desiredMarker = new DesiredMarker(
                    canonicalName,
                    scene,
                    mapPosition,
                    position.Confidence
                );
                desiredMarkers.Add(desiredMarker);
                locationMarkers.Add(desiredMarker);
            }

            // Remove old positions when rewards move
            // Keep checks with two active sources, such as the Cradle's map
            foreach (
                KeyValuePair<string, List<MarkerRecord>> pair in
                    MarkersByLocation.ToArray()
            )
            {
                foreach (MarkerRecord marker in pair.Value.ToArray())
                {
                    bool stillDesired =
                        desiredByLocation.TryGetValue(
                            pair.Key,
                            out List<DesiredMarker> locationMarkers
                        ) &&
                        locationMarkers.Any(desired =>
                        IsSameAnchor(
                            desired.Scene,
                            desired.MapPosition,
                            marker.Scene,
                            marker.MapPosition
                        )
                    );
                    if (!stillDesired)
                    {
                        DetachLocation(pair.Key, marker);
                        removedCount++;
                    }
                }
            }

            Dictionary<GameMapScene, List<MarkerRecord>> markersByScene =
                GetUniqueMarkers()
                    .Where(marker => marker.Scene != null)
                    .GroupBy(marker => marker.Scene)
                    .ToDictionary(
                        group => group.Key,
                        group => group.ToList()
                    );

            foreach (DesiredMarker desired in desiredMarkers)
            {
                if (TryFindLocationMarkerAtAnchor(
                        desired.LocationName,
                        desired.Scene,
                        desired.MapPosition,
                        out _
                    ))
                {
                    existingCount++;
                    continue;
                }

                if (TryFindMarkerAtAnchor(
                        markersByScene,
                        desired.Scene,
                        desired.MapPosition,
                        out MarkerRecord anchorMarker
                    ))
                {
                    AssociateLocation(
                        desired.LocationName,
                        anchorMarker
                    );
                    groupedCount++;
                    continue;
                }
                bool logicUnknown =
                    MapLogicEvaluator.RequiresLogicVerification(
                        state,
                        desired.LocationName
                    );

                MarkerRecord marker = CreateMarker(
                    map,
                    desired.Scene,
                    desired.LocationName,
                    desired.MapPosition,
                    GetMarkerSprite(logicUnknown),
                    GetMarkerOutlineSprite(logicUnknown),
                    desired.Confidence
                );
                if (marker != null)
                {
                    AssociateLocation(desired.LocationName, marker);
                    if (!markersByScene.TryGetValue(
                            desired.Scene,
                            out List<MarkerRecord> sceneMarkers
                        ))
                    {
                        sceneMarkers = new List<MarkerRecord>();
                        markersByScene.Add(desired.Scene, sceneMarkers);
                    }
                    sceneMarkers.Add(marker);
                    createdCount++;
                }
            }

            if (!loggedBuildSummary &&
                state.roomLocationNames != null &&
                state.roomLocationNames.Count > 0)
            {
                loggedBuildSummary = true;
                RandomizerPlugin.Log?.LogInfo(
                    "[RANDOMIZER] AP map markers: " +
                    GetUniqueMarkers().Count() + " anchors for " +
                    MarkersByLocation.Count + " active checks (" +
                    createdCount + " newly created, " +
                    groupedCount + " grouped, " +
                    removedCount + " stale removed) from " +
                    supportedCount + " supported positions; " +
                    inactiveCount + " checked/not in seed, " +
                    missingSceneCount + " scene misses, " +
                    projectionFailureCount + " projection misses, " +
                    existingCount + " already present; mode=" +
                    (RandomizerPlugin.Instance?.LocationMapMarkers ?? CheckMapMarkerMode.All) + "."
                );
            }
            return true;
        }

        private static Material CreateOverlayMaterial(Material source)
        {
            return new Material(source)
            {
                renderQueue = Math.Max(3000, source.renderQueue) + 1
            };
        }

        private static MarkerRecord CreateMarker(
            GameMap map,
            GameMapScene scene,
            string locationName,
            Vector2 mapPosition,
            Sprite sprite,
            Sprite outlineSprite,
            MapMarkerPositionConfidence confidence
        )
        {
            if (map == null || scene == null || sprite == null)
            {
                return null;
            }

            GameObject markerObject = new GameObject(
                "AP Check: " + locationName
            );
            markerObject.SetActive(false);
            markerObject.layer = nativePinRenderer.gameObject.layer;
            if (markerRoot == null)
            {
                markerRoot = new GameObject("AP Check Markers");
                markerRoot.SetActive(false);
                markerRoot.transform.SetParent(nativeMarkerParent, false);
            }
            markerObject.transform.SetParent(markerRoot.transform, false);
            Vector3 worldPosition = map.transform.TransformPoint(
                new Vector3(mapPosition.x, mapPosition.y,
                    map.transform.InverseTransformPoint(nativePinRenderer.transform.position).z)
            );
            markerObject.transform.localPosition =
                nativeMarkerParent.InverseTransformPoint(worldPosition);

            SpriteRenderer renderer =
                markerObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = Color.white;
            if (nativePinRenderer != null)
            {
                if (markerMaterial == null)
                    markerMaterial = CreateOverlayMaterial(nativePinRenderer.sharedMaterial);
                renderer.sharedMaterial = markerMaterial;
                // Copy the marker's shader properties, including shimmer timing
                // Don't advance Unity's random state
                MaterialPropertyBlock nativeProperties =
                    new MaterialPropertyBlock();
                nativePinRenderer.GetPropertyBlock(nativeProperties);
                renderer.SetPropertyBlock(nativeProperties);
                renderer.sortingLayerID = nativePinRenderer.sortingLayerID;
                renderer.sortingOrder =
                    Math.Max(20, nativePinRenderer.sortingOrder + 1);
                renderer.maskInteraction =
                    nativePinRenderer.maskInteraction;
                renderer.spriteSortPoint =
                    nativePinRenderer.spriteSortPoint;
            }
            else
            {
                renderer.sortingOrder = 20;
            }

            SetMarkerWorldScale(markerObject.transform, map, sprite);

            SpriteRenderer outlineRenderer = null;
            if (outlineSprite != null)
            {
                GameObject outlineObject = new GameObject(
                    "Hint Outline"
                );
                outlineObject.layer = markerObject.layer;
                outlineObject.transform.SetParent(
                    markerObject.transform,
                    false
                );
                outlineObject.transform.localPosition =
                    new Vector3(0f, 0f, -0.01f);
                outlineRenderer =
                    outlineObject.AddComponent<SpriteRenderer>();
                if (outlineMaterial == null)
                    outlineMaterial = CreateOverlayMaterial(outlineRenderer.sharedMaterial);
                outlineRenderer.sharedMaterial = outlineMaterial;
                outlineRenderer.sprite = outlineSprite;
                outlineRenderer.color = Color.white;
                outlineRenderer.sortingLayerID =
                    renderer.sortingLayerID;
                outlineRenderer.sortingOrder =
                    renderer.sortingOrder + 1;
                outlineRenderer.maskInteraction =
                    renderer.maskInteraction;
                outlineRenderer.spriteSortPoint =
                    renderer.spriteSortPoint;
                outlineObject.SetActive(false);
            }

            return new MarkerRecord(
                locationName,
                scene,
                markerObject,
                renderer,
                outlineRenderer,
                confidence,
                mapPosition
            );
        }

        private static bool TryFindMarkerAtAnchor(
            IReadOnlyDictionary<GameMapScene, List<MarkerRecord>>
                markersByScene,
            GameMapScene scene,
            Vector2 mapPosition,
            out MarkerRecord marker
        )
        {
            // Merge markers only at the same source, allowing a little rounding error
            marker = null;
            if (markersByScene == null || scene == null ||
                !markersByScene.TryGetValue(
                    scene,
                    out List<MarkerRecord> sceneMarkers
                ))
            {
                return false;
            }

            marker = sceneMarkers.FirstOrDefault(candidate =>
                candidate != null &&
                IsSameAnchor(
                    candidate.Scene,
                    candidate.MapPosition,
                    scene,
                    mapPosition
                )
            );
            return marker != null;
        }

        private static bool TryFindLocationMarkerAtAnchor(
            string locationName,
            GameMapScene scene,
            Vector2 mapPosition,
            out MarkerRecord marker
        )
        {
            marker = null;
            if (!MarkersByLocation.TryGetValue(
                    locationName,
                    out List<MarkerRecord> locationMarkers
                ))
            {
                return false;
            }

            marker = locationMarkers.FirstOrDefault(candidate =>
                candidate != null &&
                IsSameAnchor(
                    candidate.Scene,
                    candidate.MapPosition,
                    scene,
                    mapPosition
                )
            );
            return marker != null;
        }

        private static bool IsSameAnchor(
            GameMapScene leftScene,
            Vector2 leftPosition,
            GameMapScene rightScene,
            Vector2 rightPosition
        )
        {
            return leftScene == rightScene &&
                   (leftPosition - rightPosition).sqrMagnitude <=
                       AnchorToleranceSquared;
        }

        private static void AssociateLocation(
            string locationName,
            MarkerRecord marker
        )
        {
            if (string.IsNullOrWhiteSpace(locationName) || marker == null)
            {
                return;
            }

            if (!MarkersByLocation.TryGetValue(
                    locationName,
                    out List<MarkerRecord> locationMarkers
                ))
            {
                locationMarkers = new List<MarkerRecord>();
                MarkersByLocation.Add(locationName, locationMarkers);
            }

            if (!locationMarkers.Contains(marker))
            {
                locationMarkers.Add(marker);
            }
            marker.AddLocation(locationName);
        }

        private static void DetachLocation(
            string locationName,
            MarkerRecord marker
        )
        {
            if (MarkersByLocation.TryGetValue(
                    locationName,
                    out List<MarkerRecord> locationMarkers
                ))
            {
                locationMarkers.Remove(marker);
                if (locationMarkers.Count == 0)
                {
                    MarkersByLocation.Remove(locationName);
                }
            }

            if (marker == null)
            {
                return;
            }

            marker.RemoveLocation(locationName);
            if (marker.LocationNames.Count == 0 &&
                marker.MarkerObject != null)
            {
                UnityEngine.Object.Destroy(marker.MarkerObject);
            }
        }

        private static IEnumerable<MarkerRecord> GetUniqueMarkers()
        {
            return MarkersByLocation.Values
                .SelectMany(markers => markers)
                .Where(marker => marker != null)
                .Distinct();
        }

        private static IEnumerable<string> GetActiveLocationNames(
            SaveState state,
            MarkerRecord marker
        )
        {
            if (state == null || marker == null)
            {
                yield break;
            }

            foreach (string locationName in marker.LocationNames)
            {
                if (state.IsLocationEnabled(locationName) &&
                    state.IsLocationInSeed(locationName) &&
                    !state.IsLocationChecked(locationName) &&
                    JournalRandomization.IsMarkerAvailable(state, locationName, marker.Scene.Name) &&
                    JournalRandomization.IsMarkerInLogic(locationName, marker.Scene.Name, ReachabilityByLocation))
                {
                    yield return locationName;
                }
            }
        }
    }
}

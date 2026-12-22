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
        internal static void DrawTooltip()
        {
            GameMap map = currentMap;
            if (map == null)
            {
                return;
            }

            Camera mapCamera = GetMapCamera(map);
            if (mapCamera == null || !mapCamera.isActiveAndEnabled)
            {
                tooltipMapWasActive = false;
                SetHoveredMarker(null);
                return;
            }
            if (MarkersByLocation.Count == 0)
            {
                return;
            }
            if (!tooltipMapWasActive)
            {
                tooltipMapWasActive = true;
                tooltipInputArmed = false;
                tooltipMouseOrigin = Input.mousePosition;
            }
            if (!TryGetTooltipPointer(map, mapCamera, out Vector2 pointer) ||
                !mapCamera.pixelRect.Contains(pointer))
            {
                SetHoveredMarker(null);
                return;
            }

            Event currentEvent = Event.current;
            if (currentEvent != null && currentEvent.type == EventType.ScrollWheel &&
                tooltipBounds.Contains(currentEvent.mousePosition) && tooltipScrollMaximum > 0f)
            {
                tooltipScroll = Mathf.Clamp(tooltipScroll + currentEvent.delta.y * 24f, 0f, tooltipScrollMaximum);
                currentEvent.Use();
            }
            if ((currentEvent != null &&
                 currentEvent.type != EventType.Repaint) ||
                lastTooltipHitTestFrame == Time.frameCount)
            {
                return;
            }
            lastTooltipHitTestFrame = Time.frameCount;
            Vector2 drawPointer = new Vector2(
                Screen.width * 0.5f,
                Screen.height * 0.5f
            );
            DrawMapCrosshair(drawPointer);
            if (!TryArmTooltip(map))
            {
                SetHoveredMarker(null);
                return;
            }

            MarkerRecord closest = FindHoveredMarker(mapCamera, pointer);
            SetHoveredMarker(closest);

            if (closest == null)
            {
                return;
            }

            List<string> tooltipLocationNames =
                GetActiveLocationNames(
                    SaveState.Instance,
                    closest
                ).ToList();
            if (tooltipLocationNames.Count == 0)
            {
                return;
            }

            // Only the selected pin's checks go in the tooltip.
            Color outOfLogicNameColor = new Color(0.58f, 0.58f, 0.58f, 1f);
            List<LogicTooltipLine> lines = new List<LogicTooltipLine>();
            SaveState state = SaveState.Instance;
            foreach (string locationName in tooltipLocationNames)
            {
                bool haveReachability =
                    ReachabilityByLocation.TryGetValue(
                        JournalRandomization.MarkerLogicName(locationName, closest.Scene.Name),
                        out MapCheckReachability reachability
                    );
                Color nameColor =
                    haveReachability &&
                    reachability == MapCheckReachability.Unreachable
                        ? outOfLogicNameColor
                        : reachability == MapCheckReachability.TrickOnly ? MapLogicEvaluator.TrickColor : Color.white;
                lines.Add(
                    new LogicTooltipLine(
                        locationName,
                        nameColor
                    )
                );
                if (RandomizerPlugin.Instance != null &&
                    !RandomizerPlugin.Instance.ShowMapMarkerLogic && reachability != MapCheckReachability.TrickOnly)
                {
                    continue;
                }
                foreach (LogicTooltipLine extra in
                    MapLogicEvaluator.Explain(
                        state,
                        JournalRandomization.MarkerLogicName(locationName, closest.Scene.Name),
                        haveReachability
                            ? reachability
                            : MapCheckReachability.Unknown
                    ) ?? Array.Empty<LogicTooltipLine>())
                {
                    if (!string.IsNullOrWhiteSpace(extra?.Text))
                    {
                        lines.Add(
                            new LogicTooltipLine(
                                extra.Text,
                                extra.Color
                            )
                        );
                    }
                }
            }

            GUIStyle boxStyle = new GUIStyle(GUI.skin.box);
            int tooltipFontSize = RandomizerPlugin.Instance == null
                ? 14
                : RandomizerPlugin.Instance.MapMarkerTooltipFontSize;
            GUIStyle labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = tooltipFontSize,
                wordWrap = true,
            };
            float contentWidth = lines.Max(line =>
                labelStyle.CalcSize(new GUIContent(line.Text)).x
            );
            contentWidth = Math.Min((float)Math.Ceiling(contentWidth) + 8f, Math.Min(560f, Screen.width - 30f));
            float boxWidth = contentWidth + 18f;
            float[] heights = lines.Select(line => Math.Max(18f,
                (float)Math.Ceiling(labelStyle.CalcHeight(new GUIContent(line.Text), Math.Max(1f, contentWidth))) + 2f)).ToArray();
            float contentHeight = heights.Sum();
            float viewHeight = Math.Min(contentHeight, Screen.height * .7f);
            tooltipScrollMaximum = Math.Max(0f, contentHeight - viewHeight);
            string scrollKey = string.Join("|", lines.Select(line => line.Text));
            if (scrollKey != tooltipScrollKey) { tooltipScroll = 0f; tooltipScrollKey = scrollKey; }
            if (Input.GetKeyDown(KeyCode.PageDown)) tooltipScroll += viewHeight * .8f;
            if (Input.GetKeyDown(KeyCode.PageUp)) tooltipScroll -= viewHeight * .8f;
            tooltipScroll = Mathf.Clamp(tooltipScroll, 0f, tooltipScrollMaximum);
            float boxHeight = viewHeight + 10f + (tooltipScrollMaximum > 0f ? 22f : 0f);
            Vector2 size = new Vector2(boxWidth, boxHeight);
            Vector2 guiPointer = new Vector2(
                drawPointer.x,
                Screen.height - drawPointer.y
            );
            Rect rect = new Rect(
                Mathf.Clamp(
                    guiPointer.x + 18f,
                    4f,
                    Mathf.Max(4f, Screen.width - size.x - 4f)
                ),
                Mathf.Clamp(
                    guiPointer.y + 18f,
                    4f,
                    Mathf.Max(4f, Screen.height - size.y - 4f)
                ),
                size.x,
                size.y
            );
            Color previousColor = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, .9f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previousColor;
            GUI.Box(rect, GUIContent.none, boxStyle);
            tooltipBounds = rect;
            GUI.BeginGroup(new Rect(rect.x + 9f, rect.y + 5f, contentWidth, viewHeight));
            float lineY = -tooltipScroll;
            for (int index = 0; index < lines.Count; index++)
            {
                Color textColor = lines[index].Color;
                labelStyle.normal.textColor = textColor;
                labelStyle.hover.textColor = textColor;
                labelStyle.active.textColor = textColor;
                labelStyle.focused.textColor = textColor;
                GUI.Label(
                    new Rect(
                        0f,
                        lineY,
                        contentWidth,
                        heights[index]
                    ),
                    lines[index].Text,
                    labelStyle
                );
                lineY += heights[index];
            }
            GUI.EndGroup();
            if (tooltipScrollMaximum > 0f)
            {
                labelStyle.normal.textColor = Color.white;
                GUI.Label(new Rect(rect.x + 9f, rect.yMax - 25f, contentWidth, 22f),
                    "Scroll or PgUp / PgDn for more", labelStyle);
            }
        }

        private static void DrawMapCrosshair(Vector2 pointer)
        {
            float x = Mathf.Round(pointer.x);
            float y = Mathf.Round(Screen.height - pointer.y);
            Color previousColor = GUI.color;
            try
            {
                GUI.color = Color.black;
                GUI.DrawTexture(new Rect(x - 12f, y - 2f, 9f, 4f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x + 3f, y - 2f, 9f, 4f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x - 2f, y - 12f, 4f, 9f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x - 2f, y + 3f, 4f, 9f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(x - 11f, y - 1f, 7f, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x + 4f, y - 1f, 7f, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x - 1f, y - 11f, 2f, 7f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x - 1f, y + 4f, 2f, 7f), Texture2D.whiteTexture);
            }
            finally
            {
                GUI.color = previousColor;
            }
        }

        private static Camera GetMapCamera(GameMap map)
        {
            InventoryMapManager mapManager =
                MapManagerField?.GetValue(map) as InventoryMapManager;
            if (mapManager == null || !mapManager.isActiveAndEnabled)
            {
                return null;
            }
            return MapCameraField?.GetValue(mapManager) as Camera;
        }

        private static bool TryArmTooltip(GameMap map)
        {
            if (tooltipInputArmed)
            {
                return true;
            }

            Vector2 mousePosition = Input.mousePosition;
            if ((mousePosition - tooltipMouseOrigin).sqrMagnitude >= 16f)
            {
                tooltipInputArmed = true;
                return true;
            }

            InputHandler inputHandler =
                InputHandlerField?.GetValue(map) as InputHandler;
            if (inputHandler == null)
            {
                return false;
            }

            Vector2 sticks = inputHandler.GetSticksInput(out _);
            tooltipInputArmed = sticks.sqrMagnitude > Mathf.Epsilon;
            return tooltipInputArmed;
        }

        private static bool TryGetTooltipPointer(
            GameMap map,
            Camera mapCamera,
            out Vector2 pointer
        )
        {
            pointer = Vector2.zero;

            Rect viewport = mapCamera.pixelRect;
            if (viewport.width <= 0f || viewport.height <= 0f)
            {
                return false;
            }
            pointer = viewport.center;
            return IsFinite(pointer.x) && IsFinite(pointer.y);
        }
    }
}

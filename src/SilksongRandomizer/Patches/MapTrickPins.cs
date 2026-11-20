using UnityEngine;

namespace SilksongRandomizer.Patches
{
    internal static partial class CheckMapMarkerManager
    {
        private static Sprite trickBadgeSprite;

        private static void RefreshTrickBadge(MarkerRecord marker, bool visible)
        {
            if (visible && marker.TrickBadge == null)
            {
                if (trickBadgeSprite == null)
                {
                    const int size = 64;
                    var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                        { name = "Trick Route Badge", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                    var pixels = new Color[size * size];
                    for (int y = 0; y < size; y++)
                        for (int x = 0; x < size; x++)
                        {
                            float radius = new Vector2(x - 31.5f, y - 31.5f).magnitude;
                            bool mark = x >= 27 && x <= 36 && ((y >= 26 && y <= 49) || (y >= 13 && y <= 20));
                            Color color = mark || radius >= 27 ? Color.black : MapLogicEvaluator.TrickColor;
                            color.a = Mathf.Clamp01(31 - radius);
                            pixels[y * size + x] = color;
                        }
                    texture.SetPixels(pixels);
                    texture.Apply(false, true);
                    trickBadgeSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100);
                }
                var badge = new GameObject("Trick Route !");
                badge.layer = marker.MarkerObject.layer;
                badge.transform.SetParent(marker.MarkerObject.transform, false);
                marker.TrickBadge = badge.AddComponent<SpriteRenderer>();
                marker.TrickBadge.sprite = trickBadgeSprite;
                marker.TrickBadge.sharedMaterial = outlineMaterial ?? marker.Renderer.sharedMaterial;
                marker.TrickBadge.sortingLayerID = marker.Renderer.sortingLayerID;
                marker.TrickBadge.maskInteraction = marker.Renderer.maskInteraction;
            }
            if (marker.TrickBadge == null) return;
            marker.TrickBadge.gameObject.SetActive(visible);
            if (!visible) return;
            Vector3 sizeInUnits = marker.Renderer.sprite.bounds.size;
            float width = Mathf.Max(sizeInUnits.x, sizeInUnits.y);
            marker.TrickBadge.transform.localScale = Vector3.one * (width * .58f / trickBadgeSprite.bounds.size.x);
            marker.TrickBadge.transform.localPosition = new Vector3(width * .38f, width * .38f, -.02f);
            marker.TrickBadge.sortingOrder = marker.Renderer.sortingOrder + 2;
        }
    }
}

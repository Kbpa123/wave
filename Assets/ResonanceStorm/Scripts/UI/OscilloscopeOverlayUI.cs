using UnityEngine;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// Topmost non-blocking CRT screen polish:
    /// 1. Ultra-soft 6% opacity CRT scanlines across the screen
    /// 2. Precision dark-cyan calibration rulers along screen edges
    /// (All monitor telemetry decals live inside the 3D world behind waves/nodes so nothing ever blocks gameplay VFX!)
    /// </summary>
    public class OscilloscopeOverlayUI : MonoBehaviour
    {
        public void Build(RectTransform canvasRoot, Camera worldCam)
        {
            PixelAssetFactory.EnsureInitialized();

            var root = GetComponent<RectTransform>();
            root.SetParent(canvasRoot, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            BuildScanlines(root);
            BuildEdgeRuler(root, isRight: false);
            BuildEdgeRuler(root, isRight: true);
        }

        private void BuildScanlines(RectTransform parent)
        {
            var tex = new Texture2D(2, 4, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color band = new Color(0f, 0f, 0f, 0.06f);
            for (int x = 0; x < 2; x++)
            {
                tex.SetPixel(x, 0, band);
                tex.SetPixel(x, 1, clear);
                tex.SetPixel(x, 2, clear);
                tex.SetPixel(x, 3, clear);
            }
            tex.Apply(false, false);

            var go = new GameObject("CRT_Scanlines", typeof(RectTransform), typeof(RawImage));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var raw = go.GetComponent<RawImage>();
            raw.texture = tex;
            raw.uvRect = new Rect(0f, 0f, 1f, 180f);
            raw.raycastTarget = false;
        }

        private void BuildEdgeRuler(RectTransform parent, bool isRight)
        {
            const int w = 24;
            const int h = 512;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels(new Color[w * h]);

            Color railCol = new Color(0.14f, 0.68f, 0.86f, 0.24f);
            Color majorTick = new Color(0.22f, 0.85f, 1.00f, 0.42f);
            Color minorTick = new Color(0.14f, 0.65f, 0.82f, 0.22f);

            int railX = isRight ? w - 3 : 2;
            for (int y = 20; y < h - 20; y++)
            {
                tex.SetPixel(railX, y, railCol);

                int rel = y - h / 2;
                if (rel % 64 == 0)
                {
                    for (int t = 0; t < 11; t++)
                    {
                        int tx = isRight ? railX - t : railX + t;
                        tex.SetPixel(tx, y, majorTick);
                    }
                }
                else if (rel % 16 == 0)
                {
                    for (int t = 0; t < 5; t++)
                    {
                        int tx = isRight ? railX - t : railX + t;
                        tex.SetPixel(tx, y, minorTick);
                    }
                }
            }
            tex.Apply(false, false);

            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            var go = new GameObject(isRight ? "OscilloscopeRuler_R" : "OscilloscopeRuler_L", typeof(RectTransform), typeof(Image));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(isRight ? 1f : 0f, 0.02f);
            rect.anchorMax = new Vector2(isRight ? 1f : 0f, 0.98f);
            rect.pivot = new Vector2(isRight ? 1f : 0f, 0.5f);
            rect.anchoredPosition = new Vector2(isRight ? -4f : 4f, 0f);
            rect.sizeDelta = new Vector2(18f, 0f);

            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
        }
    }
}

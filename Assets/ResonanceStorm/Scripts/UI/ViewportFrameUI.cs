using UnityEngine;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// Matching gunmetal pixel-art oscilloscope viewport bezel along Top, Bottom, and Right edges
    /// of the Right Playfield, complete with beveled corner armor caps and soft CRT Inner Shadow
    /// so the Left Console and Right Viewport unite into one physical quantum instrument.
    /// </summary>
    public class ViewportFrameUI : MonoBehaviour
    {
        private const float DefaultLeftInset = 244f; // Meets the Left Tactical Console chassis cleanly
        private const float RailThickness = 14f;
        private const float ShadowDepth = 38f;

        private Image[] _goldTrimEdges;
        private bool _targetOverdrive;
        private float _overdriveFlash;

        public void Build(RectTransform hudRoot, float leftInset = DefaultLeftInset)
        {
            PixelAssetFactory.EnsureInitialized();

            var root = GetComponent<RectTransform>();
            root.SetParent(hudRoot, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            // 1. Subtle Inner Shadow along all 4 inner edges of the recessed glass viewport
            Sprite shadowGrad = CreateInnerShadowSprite();
            CreateInnerShadowEdge(root, shadowGrad, "InnerShadow_Top",    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(leftInset, -RailThickness - ShadowDepth), new Vector2(-RailThickness, -RailThickness), 0f);
            CreateInnerShadowEdge(root, shadowGrad, "InnerShadow_Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(leftInset, RailThickness),                new Vector2(-RailThickness, RailThickness + ShadowDepth), 180f);
            CreateInnerShadowEdge(root, shadowGrad, "InnerShadow_Right",  new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-RailThickness - ShadowDepth, RailThickness), new Vector2(-RailThickness, -RailThickness), -90f);
            CreateInnerShadowEdge(root, shadowGrad, "InnerShadow_Left",   new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(leftInset, RailThickness),                new Vector2(leftInset + ShadowDepth, -RailThickness), 90f);

            // 2. Matching gunmetal pixel-art armored frame rails (Top, Bottom, Right)
            Sprite hRail = CreateArmorRailSprite(horizontal: true);
            Sprite vRail = CreateArmorRailSprite(horizontal: false);

            // Top metallic rail
            CreateRail(root, hRail, "Bezel_Top",
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(leftInset - 12f, -RailThickness), new Vector2(0f, 0f), false);

            // Bottom metallic rail
            CreateRail(root, hRail, "Bezel_Bottom",
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(leftInset - 12f, 0f), new Vector2(0f, RailThickness), true);

            // Right vertical metallic rail
            CreateRail(root, vRail, "Bezel_Right",
                new Vector2(1f, 0f), new Vector2(1f, 1f),
                new Vector2(-RailThickness, 0f), new Vector2(0f, 0f), false);

            // 3. Sculpted chamfered corner armor caps at Top-Right and Bottom-Right
            Sprite cornerCap = CreateCornerCapSprite();
            CreateCornerCap(root, cornerCap, "BezelCorner_TR", new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector3(1f, 1f, 1f));
            CreateCornerCap(root, cornerCap, "BezelCorner_BR", new Vector2(1f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector3(1f, -1f, 1f));

            // 4. Golden overdrive energy rim along inner Top, Bottom, and Right bezel (lights up when TARGET is cleared!)
            _goldTrimEdges = new Image[3];
            _goldTrimEdges[0] = CreateGoldTrim(root, "GoldTrim_Top",    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(leftInset, -RailThickness - 2f), new Vector2(-RailThickness, -RailThickness + 1f));
            _goldTrimEdges[1] = CreateGoldTrim(root, "GoldTrim_Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(leftInset, RailThickness - 1f),  new Vector2(-RailThickness, RailThickness + 2f));
            _goldTrimEdges[2] = CreateGoldTrim(root, "GoldTrim_Right",  new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-RailThickness - 2f, RailThickness), new Vector2(-RailThickness + 1f, -RailThickness));

            GameEvents.OnTargetCleared += HandleTargetCleared;
            GameEvents.OnRoundStarted += HandleRoundStarted;
        }

        private void OnDestroy()
        {
            GameEvents.OnTargetCleared -= HandleTargetCleared;
            GameEvents.OnRoundStarted -= HandleRoundStarted;
        }

        private void HandleTargetCleared()
        {
            _targetOverdrive = true;
            _overdriveFlash = 1f;
        }

        private void HandleRoundStarted(int round)
        {
            _targetOverdrive = false;
            _overdriveFlash = 0f;
            SetGoldTrimAlpha(0f);
        }

        private void Update()
        {
            if (!_targetOverdrive || _goldTrimEdges == null) return;
            _overdriveFlash = Mathf.MoveTowards(_overdriveFlash, 0f, 1.8f * Time.unscaledDeltaTime);
            float pulse = 0.42f + 0.22f * Mathf.Sin(Time.unscaledTime * 6.5f) + _overdriveFlash * 0.45f;
            SetGoldTrimAlpha(Mathf.Clamp01(pulse));
        }

        private void SetGoldTrimAlpha(float a)
        {
            if (_goldTrimEdges == null) return;
            Color c = new Color(1.00f, 0.78f, 0.18f, a);
            for (int i = 0; i < _goldTrimEdges.Length; i++)
                if (_goldTrimEdges[i] != null) _goldTrimEdges[i].color = c;
        }

        private static Image CreateGoldTrim(RectTransform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = aMin;
            rect.anchorMax = aMax;
            rect.offsetMin = oMin;
            rect.offsetMax = oMax;
            var img = go.GetComponent<Image>();
            img.sprite = PixelAssetFactory.PixelSquareSprite;
            img.color = new Color(1f, 0.78f, 0.18f, 0f);
            img.raycastTarget = false;
            return img;
        }

        private static void CreateRail(RectTransform parent, Sprite sprite, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, bool flipY)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = aMin;
            rect.anchorMax = aMax;
            rect.offsetMin = oMin;
            rect.offsetMax = oMax;
            if (flipY) rect.localScale = new Vector3(1f, -1f, 1f);

            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Tiled;
            img.color = Color.white;
            img.raycastTarget = false;
        }

        private static void CreateCornerCap(RectTransform parent, Sprite sprite, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector3 scale)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(44f, 44f);
            rect.localScale = scale;

            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = Color.white;
            img.raycastTarget = false;
        }

        private static void CreateInnerShadowEdge(RectTransform parent, Sprite grad, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, float rotZ)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = aMin;
            rect.anchorMax = aMax;
            rect.offsetMin = oMin;
            rect.offsetMax = oMax;
            rect.localRotation = Quaternion.Euler(0f, 0f, rotZ);

            var img = go.GetComponent<Image>();
            img.sprite = grad;
            img.color = Color.white;
            img.raycastTarget = false;
        }

        /// <summary>Matches exact gunmetal palette & bevel detail of ui_left_console.png.</summary>
        private static Sprite CreateArmorRailSprite(bool horizontal)
        {
            int w = horizontal ? 64 : 14;
            int h = horizontal ? 14 : 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };

            Color outerDark  = new Color(0.04f, 0.06f, 0.10f, 1f);
            Color bodyDark   = new Color(0.10f, 0.14f, 0.22f, 1f);
            Color bodyMid    = new Color(0.16f, 0.22f, 0.33f, 1f);
            Color bevelHi    = new Color(0.32f, 0.44f, 0.60f, 1f);
            Color innerTrim  = new Color(0.06f, 0.10f, 0.17f, 1f);
            Color cyanRivet  = new Color(0.22f, 0.88f, 1.00f, 0.90f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int cross = horizontal ? (h - 1 - y) : (w - 1 - x); // 0 = outer edge, 13 = inner glass edge
                    int along = horizontal ? x : y;

                    Color c;
                    if (cross == 0 || cross == 13) c = outerDark;
                    else if (cross == 1 || cross == 2) c = bodyDark;
                    else if (cross == 3 || cross == 11) c = bevelHi;
                    else if (cross == 12) c = innerTrim;
                    else c = (cross < 8) ? bodyMid : bodyDark;

                    // Subtle machined panel joint notch every 64px + tiny cyan telemetry pip
                    if (along == 0 || along == 1) c = outerDark;
                    else if (along == 32 && (cross == 6 || cross == 7)) c = cyanRivet;
                    else if ((along >= 12 && along <= 20) && cross == 7) c = outerDark; // Micro vent groove

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateCornerCapSprite()
        {
            const int size = 44;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels(new Color[size * size]);

            Color outerDark = new Color(0.04f, 0.06f, 0.10f, 1f);
            Color bodyDark  = new Color(0.10f, 0.14f, 0.22f, 1f);
            Color bodyMid   = new Color(0.18f, 0.25f, 0.37f, 1f);
            Color bevelHi   = new Color(0.36f, 0.49f, 0.66f, 1f);
            Color cyanLed   = new Color(0.25f, 0.96f, 1.00f, 1f);

            // Top-right L-shaped chamfered corner bracket
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int rx = size - 1 - x; // 0 at right edge
                    int ty = size - 1 - y; // 0 at top edge
                    bool inTopArm = ty < 14;
                    bool inRightArm = rx < 14;
                    bool inChamfer = (rx + ty) < 24;

                    if (!inTopArm && !inRightArm && !inChamfer) continue;

                    bool innerEdge = (!inTopArm && !inRightArm && (rx + ty) >= 22)
                                  || (inTopArm && !inRightArm && ty == 13 && rx >= 14)
                                  || (inRightArm && !inTopArm && rx == 13 && ty >= 14);
                    bool innerBevel = (!inTopArm && !inRightArm && (rx + ty) == 21)
                                   || (inTopArm && ty == 12 && rx >= 13)
                                   || (inRightArm && rx == 12 && ty >= 13);
                    bool led = (rx >= 6 && rx <= 8 && ty >= 6 && ty <= 8);

                    if (rx == 0 || ty == 0 || innerEdge)
                        tex.SetPixel(x, y, outerDark);
                    else if (led)
                        tex.SetPixel(x, y, cyanLed);
                    else if (innerBevel || rx == 3 || ty == 3)
                        tex.SetPixel(x, y, bevelHi);
                    else
                        tex.SetPixel(x, y, (rx + ty) < 16 ? bodyMid : bodyDark);
                }
            }
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateInnerShadowSprite()
        {
            const int h = 24;
            var tex = new Texture2D(2, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < h; y++)
            {
                // Top (y = h-1) is darkest inner vignette shadow, bottom (y = 0) fades smoothly to 0
                float t = y / (float)(h - 1);
                float alpha = Mathf.Pow(t, 2.0f) * 0.74f;
                Color c = new Color(0.008f, 0.012f, 0.030f, alpha);
                tex.SetPixel(0, y, c);
                tex.SetPixel(1, y, c);
            }
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, 2, h), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}

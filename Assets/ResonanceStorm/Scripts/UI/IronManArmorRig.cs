using UnityEngine;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// Iron-Man-style 3D mechanical transforming armor rig mounted along the Left Tactical Console.
    /// 7 articulated gunmetal pixel-art armor flaps continuously slide, hinge open in 3D (Y/Z axes),
    /// and reveal glowing plasma reactor seams underneath — deploying in a dramatic domino cascade
    /// during chain reactions and snapping shut with mechanical lock-in.
    /// </summary>
    public class IronManArmorRig : MonoBehaviour
    {
        private struct ArmorPlate
        {
            public RectTransform PlateRect;
            public Image PlateImg;
            public Image SeamGlowImg;
            public Vector2 RestPos;
            public Vector2 SlideOffset;
            public float MaxHingeY;
            public float MaxTiltZ;
            public float PhaseOffset;
            public float CurrentDeploy;
            public float DeployVel;
        }

        private ArmorPlate[] _plates;
        private Sprite _plateSprite;
        private Sprite _seamSprite;

        private float _activity;
        private float _suitUpTimer;
        private float _currentMult = 1f;

        public void Build(RectTransform consoleRect)
        {
            PixelAssetFactory.EnsureInitialized();
            _plateSprite = CreateGunmetalFlapSprite();
            _seamSprite = CreateReactorSeamSprite();

            // 7 articulated armor plates positioned along the sculpted right silhouette of ui_left_console.png
            (Vector2 pos, Vector2 size, Vector2 slide, float hingeY, float tiltZ)[] specs =
            {
                (new Vector2(118f, -54f),  new Vector2(26f, 66f), new Vector2(12f,  6f),  34f, -7f),  // Top shoulder fin
                (new Vector2(118f, -132f), new Vector2(26f, 58f), new Vector2(14f,  2f),  30f, -4f),  // Upper vent flap
                (new Vector2(104f, -228f), new Vector2(24f, 76f), new Vector2(15f,  0f),  38f,  0f),  // Mid-upper armor shutter
                (new Vector2(108f, -334f), new Vector2(26f, 72f), new Vector2(16f,  0f),  40f,  2f),  // Center reactor louver
                (new Vector2(104f, -440f), new Vector2(24f, 76f), new Vector2(15f,  0f),  38f,  3f),  // Mid-lower armor shutter
                (new Vector2(108f, -546f), new Vector2(26f, 68f), new Vector2(14f, -2f),  32f,  5f),  // Lower cooling fin
                (new Vector2(118f, -646f), new Vector2(26f, 72f), new Vector2(12f, -6f),  34f,  7f)   // Bottom stabilizer plate
            };

            _plates = new ArmorPlate[specs.Length];

            for (int i = 0; i < specs.Length; i++)
            {
                var sp = specs[i];

                // Underneath glowing plasma reactor seam (revealed as the steel plate slides/hinges open!)
                var seamGo = new GameObject($"ReactorSeam_{i}", typeof(RectTransform), typeof(Image));
                seamGo.layer = 5;
                var sRect = seamGo.GetComponent<RectTransform>();
                sRect.SetParent(consoleRect, false);
                sRect.anchorMin = new Vector2(0.5f, 1f);
                sRect.anchorMax = new Vector2(0.5f, 1f);
                sRect.pivot = new Vector2(0f, 0.5f); // Hinge anchored on left side of plate
                sRect.anchoredPosition = sp.pos - new Vector2(sp.size.x * 0.5f + 2f, 0f);
                sRect.sizeDelta = new Vector2(sp.size.x * 0.88f, sp.size.y * 0.86f);
                var sImg = seamGo.GetComponent<Image>();
                sImg.sprite = _seamSprite;
                sImg.color = new Color(0.20f, 0.96f, 1f, 0f);
                sImg.raycastTarget = false;

                // Articulated 3D mechanical steel armor flap
                var plateGo = new GameObject($"ArmorFlap_{i}", typeof(RectTransform), typeof(Image));
                plateGo.layer = 5;
                var pRect = plateGo.GetComponent<RectTransform>();
                pRect.SetParent(consoleRect, false);
                pRect.anchorMin = new Vector2(0.5f, 1f);
                pRect.anchorMax = new Vector2(0.5f, 1f);
                pRect.pivot = new Vector2(0f, 0.5f); // Left-hinged like Iron Man dorsal air-brake flaps!
                Vector2 hingeRest = sp.pos - new Vector2(sp.size.x * 0.5f, 0f);
                pRect.anchoredPosition = hingeRest;
                pRect.sizeDelta = sp.size;

                var pImg = plateGo.GetComponent<Image>();
                pImg.sprite = _plateSprite;
                pImg.type = Image.Type.Sliced;
                pImg.pixelsPerUnitMultiplier = 1f;
                pImg.color = Color.white;
                pImg.raycastTarget = false;

                _plates[i] = new ArmorPlate
                {
                    PlateRect = pRect,
                    PlateImg = pImg,
                    SeamGlowImg = sImg,
                    RestPos = hingeRest,
                    SlideOffset = sp.slide,
                    MaxHingeY = sp.hingeY,
                    MaxTiltZ = sp.tiltZ,
                    PhaseOffset = i * 0.68f,
                    CurrentDeploy = 0f,
                    DeployVel = 0f
                };
            }

            GameEvents.OnWaveSpawned += HandleWave;
            GameEvents.OnNodeDestroyed += HandleNode;
            GameEvents.OnWaveIntersect += HandleIntersect;
            GameEvents.OnModTriggered += HandleModTrigger;
            GameEvents.OnMultiplierChanged += HandleMult;
            GameEvents.OnRoundStarted += HandleRoundStart;
        }

        private void OnDestroy()
        {
            GameEvents.OnWaveSpawned -= HandleWave;
            GameEvents.OnNodeDestroyed -= HandleNode;
            GameEvents.OnWaveIntersect -= HandleIntersect;
            GameEvents.OnModTriggered -= HandleModTrigger;
            GameEvents.OnMultiplierChanged -= HandleMult;
            GameEvents.OnRoundStarted -= HandleRoundStart;
        }

        private void HandleWave(WaveInstance w) => _activity = Mathf.Min(1f, _activity + 0.30f);
        private void HandleNode(NodeController n, double s, float m) => _activity = Mathf.Min(1f, _activity + (n != null && n.Type == NodeType.Singularity ? 0.9f : 0.32f));
        private void HandleIntersect(Vector2 p, WaveInstance a, WaveInstance b) => _activity = 1f;
        private void HandleModTrigger(string modId) => _activity = Mathf.Min(1f, _activity + 0.48f);
        private void HandleMult(float m) => _currentMult = m;
        private void HandleRoundStart(int round)
        {
            _currentMult = 1f;
            _suitUpTimer = 1.25f; // Trigger Iron-Man sequential suit-up lock-in cascade!
        }

        private Color GetReactorColor()
        {
            if (_currentMult >= 30f) return new Color(1.00f, 0.84f, 0.20f, 1f);
            if (_currentMult >= 15f) return new Color(1.00f, 0.24f, 0.68f, 1f);
            return new Color(0.20f, 0.96f, 1.00f, 1f);
        }

        private void Update()
        {
            if (_plates == null) return;
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;

            _activity = Mathf.MoveTowards(_activity, 0f, 0.85f * dt);
            if (_suitUpTimer > 0f) _suitUpTimer = Mathf.Max(0f, _suitUpTimer - dt);

            Color reactorCol = GetReactorColor();

            for (int i = 0; i < _plates.Length; i++)
            {
                ref ArmorPlate p = ref _plates[i];

                // Continuous staggered Iron-Man mechanical morphing cycle:
                // Plates smoothly slide & hinge open in a rolling wave, hold briefly, then snap-lock shut!
                float waveCycle = Mathf.Sin(t * 1.45f - p.PhaseOffset);
                // Shaped mechanical step-curve (distinct open/hold/lock rhythm instead of mushy sine)
                float idleMorph = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((waveCycle - 0.15f) * 1.45f)) * 0.46f;

                // Suit-up domino cascade on round start
                float suitUpBoost = 0f;
                if (_suitUpTimer > 0f)
                {
                    float norm = 1f - (_suitUpTimer / 1.25f);
                    float dist = Mathf.Abs(norm * 1.35f - (i / (float)_plates.Length));
                    suitUpBoost = Mathf.Clamp01(1f - dist * 4.5f) * 0.95f;
                }

                // Chain overdrive deploys all flaps dramatically outward
                float targetDeploy = Mathf.Clamp01(Mathf.Max(idleMorph, suitUpBoost) + _activity * 0.88f);

                // Crisp mechanical spring-damper with slight overshoot snap
                float acc = (targetDeploy - p.CurrentDeploy) * 175f - p.DeployVel * 14f;
                p.DeployVel += acc * dt;
                p.CurrentDeploy = Mathf.Clamp(p.CurrentDeploy + p.DeployVel * dt, -0.05f, 1.25f);

                float d = Mathf.Max(0f, p.CurrentDeploy);

                // 3D Mechanical Transform: slide outward + hinge open around Y axis + slight wing splay on Z
                p.PlateRect.anchoredPosition = p.RestPos + p.SlideOffset * d;
                p.PlateRect.localEulerAngles = new Vector3(0f, -p.MaxHingeY * d, p.MaxTiltZ * d);
                p.PlateRect.localScale = new Vector3(1f + d * 0.06f, 1f + d * 0.03f, 1f);

                // Subtle metallic brightening as plate catches virtual 3D light when hinged open
                float lightCatch = 0.88f + d * 0.34f;
                p.PlateImg.color = new Color(lightCatch, lightCatch * 1.03f, lightCatch * 1.08f, 1f);

                // Reveal blazing reactor seam glow underneath proportionally to mechanical opening
                Color seam = reactorCol;
                seam.a = Mathf.Clamp01(d * 1.15f);
                p.SeamGlowImg.color = seam;
            }
        }

        /// <summary>Procedural gunmetal pixel-art beveled armor plate matching ui_left_console.png.</summary>
        private static Sprite CreateGunmetalFlapSprite()
        {
            const int w = 24;
            const int h = 48;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels(new Color[w * h]);

            Color edgeHighlight = new Color(0.36f, 0.48f, 0.64f, 1f);
            Color bodyLight     = new Color(0.18f, 0.25f, 0.36f, 1f);
            Color bodyDark      = new Color(0.10f, 0.14f, 0.22f, 1f);
            Color grooveDark    = new Color(0.05f, 0.07f, 0.12f, 1f);
            Color cyanPip       = new Color(0.28f, 0.96f, 1.00f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // Chamfered right-side armor silhouette
                    int rx = w - 1 - x;
                    int dy = Mathf.Min(y, h - 1 - y);
                    if (rx + dy < 5) continue;

                    bool outer = (x == 0 || rx == 0 || dy == 0 || rx + dy == 5);
                    bool bevel = (x == 1 || rx == 1 || dy == 1 || rx + dy == 6);
                    bool panelSeam = (y == h / 2 || y == h / 2 - 1) && x >= 4 && x <= w - 4;
                    bool rivet = (x == w - 5 && (y == 7 || y == h - 8));

                    if (outer)
                        tex.SetPixel(x, y, grooveDark);
                    else if (bevel)
                        tex.SetPixel(x, y, (rx <= 2 || y > h / 2) ? edgeHighlight : bodyDark);
                    else if (rivet)
                        tex.SetPixel(x, y, cyanPip);
                    else if (panelSeam)
                        tex.SetPixel(x, y, grooveDark);
                    else
                        tex.SetPixel(x, y, x > w / 2 ? bodyLight : bodyDark);
                }
            }
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(6, 10, 8, 10));
        }

        /// <summary>Glowing plasma core seam revealed beneath hinged armor flaps.</summary>
        private static Sprite CreateReactorSeamSprite()
        {
            const int w = 16;
            const int h = 32;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < h; y++)
            {
                float vy = 1f - Mathf.Abs((y / (float)(h - 1)) * 2f - 1f);
                for (int x = 0; x < w; x++)
                {
                    float vx = 1f - Mathf.Abs((x / (float)(w - 1)) * 2f - 1f);
                    float glow = Mathf.Clamp01(Mathf.Pow(vx * vy, 0.65f));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, glow));
                }
            }
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}

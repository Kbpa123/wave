using UnityEngine;

namespace ResonanceStorm
{
    /// <summary>
    /// Layered procedural pixel-art cosmic background:
    /// 1. Bayer 4x4 ordered-dithered deep indigo/cyan/violet nebula canvas (FilterMode.Point)
    /// 2. Multi-depth twinkling pixel starfield with subtle cursor parallax
    /// 3. Crisp neon arena boundary frame & corner brackets showing wall-bounce limits
    /// </summary>
    public class BackdropRenderer : MonoBehaviour
    {
        public static BackdropRenderer Instance { get; private set; }

        private const int StarCount = 76;

        private struct Star
        {
            public Transform Tr;
            public SpriteRenderer Sr;
            public Vector3 BasePos;
            public float Depth;
            public float TwinkleSpeed;
            public float Phase;
            public Vector2 DriftVel;
            public Color BaseColor;
        }

        private Star[] _stars;
        private Transform _backdropQuad;
        private SpriteRenderer _backdropSr;
        private SpriteRenderer _monitorDecalSr;
        private Material _fluidNebulaMat;
        private Camera _cam;
        private Color _targetBackdropTint = new Color(0.86f, 0.90f, 1f, 1f);
        private Color _currentBackdropTint = new Color(0.86f, 0.90f, 1f, 1f);
        private Color _decalMoodColor = new Color(0.32f, 0.92f, 1f, 1f);
        private Color _targetDecalMood = new Color(0.32f, 0.92f, 1f, 1f);

        private Color _nebulaColA = new Color(0.04f, 0.10f, 0.24f, 1f);
        private Color _nebulaColB = new Color(0.15f, 0.05f, 0.26f, 1f);
        private Color _targetNebulaColA = new Color(0.04f, 0.10f, 0.24f, 1f);
        private Color _targetNebulaColB = new Color(0.15f, 0.05f, 0.26f, 1f);
        private float _nebulaSpeed = 0.14f;
        private float _targetNebulaSpeed = 0.14f;
        private float _nebulaIntensity = 0.42f;
        private float _targetNebulaIntensity = 0.42f;

        public void Initialize(Camera mainCam, Rect arenaBounds)
        {
            Instance = this;
            _cam = mainCam;
            PixelAssetFactory.EnsureInitialized();

            BuildDitheredNebula(mainCam);
            BuildFluidNebulaLayer(mainCam);
            BuildParallaxStars(mainCam);
            BuildArenaFrame(arenaBounds);

            GameEvents.OnMultiplierChanged += HandleMultiplierMood;
            GameEvents.OnRoundStarted += _ => HandleMultiplierMood(1f);
        }

        private void OnDestroy()
        {
            GameEvents.OnMultiplierChanged -= HandleMultiplierMood;
            if (_fluidNebulaMat != null) Destroy(_fluidNebulaMat);
            if (Instance == this) Instance = null;
        }

        private void BuildFluidNebulaLayer(Camera cam)
        {
            Shader sh = Shader.Find("ResonanceStorm/FluidNebulaBG");
            if (sh == null) return;
            _fluidNebulaMat = new Material(sh);

            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "FluidNebulaOverlay";
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 0f, 3.15f);

            float h = cam.orthographicSize * 2.12f;
            float w = h * (640f / 360f);
            go.transform.localScale = new Vector3(w, h, 1f);

            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = _fluidNebulaMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sortingOrder = -18;
        }

        private void HandleMultiplierMood(float mult)
        {
            if (mult >= 100f)
            {
                _targetBackdropTint = new Color(1.32f, 0.72f, 0.56f, 1f);
                _targetNebulaColA = new Color(0.42f, 0.05f, 0.09f, 1f); // Boiling dark crimson furnace
                _targetNebulaColB = new Color(0.62f, 0.16f, 0.08f, 1f);
                _targetNebulaSpeed = 0.62f;
                _targetNebulaIntensity = 0.68f;
            }
            else if (mult >= 50f)
            {
                _targetBackdropTint = new Color(1.26f, 0.78f, 0.65f, 1f);
                _targetNebulaColA = new Color(0.32f, 0.05f, 0.14f, 1f); // Dark fiery crimson-magenta
                _targetNebulaColB = new Color(0.45f, 0.10f, 0.18f, 1f);
                _targetNebulaSpeed = 0.42f;
                _targetNebulaIntensity = 0.58f;
            }
            else if (mult >= 30f)
            {
                _targetBackdropTint = new Color(1.25f, 0.96f, 0.62f, 1f);
                _targetNebulaColA = new Color(0.24f, 0.14f, 0.05f, 1f);
                _targetNebulaColB = new Color(0.28f, 0.08f, 0.22f, 1f);
                _targetNebulaSpeed = 0.28f;
                _targetNebulaIntensity = 0.50f;
            }
            else if (mult >= 15f)
            {
                _targetBackdropTint = new Color(1.22f, 0.68f, 1.05f, 1f);
                _targetNebulaColA = new Color(0.14f, 0.05f, 0.24f, 1f);
                _targetNebulaColB = new Color(0.28f, 0.06f, 0.26f, 1f);
                _targetNebulaSpeed = 0.22f;
                _targetNebulaIntensity = 0.46f;
            }
            else
            {
                _targetBackdropTint = new Color(0.86f, 0.90f, 1f, 1f);
                _targetNebulaColA = new Color(0.04f, 0.10f, 0.24f, 1f); // Deep blue & dark violet
                _targetNebulaColB = new Color(0.15f, 0.05f, 0.26f, 1f);
                _targetNebulaSpeed = 0.14f;
                _targetNebulaIntensity = 0.40f;
            }
        }

        private void BuildDitheredNebula(Camera cam)
        {
            Sprite artSprite = PixelAssetFactory.BgNebulaArtSprite;
            if (artSprite != null)
            {
                var artGo = new GameObject("CosmicNebulaArtBackdrop");
                artGo.transform.SetParent(transform, false);
                artGo.transform.position = new Vector3(0f, 0f, 3.6f);

                var artSr = artGo.AddComponent<SpriteRenderer>();
                artSr.sprite = artSprite;
                artSr.sharedMaterial = PixelAssetFactory.CreateVertexColorMaterial(additive: false);
                artSr.color = _currentBackdropTint;
                artSr.sortingOrder = -20;
                _backdropSr = artSr;

                float targetH = cam.orthographicSize * 2.08f;
                float targetW = targetH * cam.aspect;
                Vector2 spriteSize = artSprite.bounds.size;
                float scaleX = spriteSize.x > 0.01f ? targetW / spriteSize.x : 1f;
                float scaleY = spriteSize.y > 0.01f ? targetH / spriteSize.y : 1f;
                float uniform = Mathf.Max(scaleX, scaleY);
                artGo.transform.localScale = new Vector3(uniform, uniform, 1f);
                _backdropQuad = artGo.transform;
                return;
            }

            const int w = 160;
            const int h = 90;

            // Classic Bayer 4x4 ordered dithering matrix
            float[,] bayer =
            {
                {  0f/16f,  8f/16f,  2f/16f, 10f/16f },
                { 12f/16f,  4f/16f, 14f/16f,  6f/16f },
                {  3f/16f, 11f/16f,  1f/16f,  9f/16f },
                { 15f/16f,  7f/16f, 13f/16f,  5f/16f }
            };

            Color[] palette =
            {
                new Color(0.024f, 0.028f, 0.052f, 1f), // Deep void
                new Color(0.038f, 0.048f, 0.095f, 1f), // Midnight indigo
                new Color(0.055f, 0.075f, 0.145f, 1f), // Resonance navy
                new Color(0.068f, 0.110f, 0.195f, 1f), // Subtle cyan nebula
                new Color(0.105f, 0.065f, 0.175f, 1f)  // Faint cosmic violet
            };

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 0
            };

            for (int y = 0; y < h; y++)
            {
                float ny = (y / (float)(h - 1)) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)(w - 1)) * 2f - 1f;

                    // Radial vignette + flowing dual-lobe nebula noise
                    float radial = Mathf.Clamp01(1f - Mathf.Sqrt(nx * nx * 0.72f + ny * ny * 0.95f) * 0.75f);
                    float n1 = Mathf.PerlinNoise(x * 0.045f + 3.1f, y * 0.045f + 7.4f);
                    float n2 = Mathf.PerlinNoise(x * 0.09f + 19.2f, y * 0.09f + 2.8f);
                    float cloud = Mathf.Clamp01(radial * 0.62f + n1 * 0.42f + n2 * 0.16f - 0.18f);

                    // Violet pocket on upper-right / lower-left diagonal
                    float violetMask = Mathf.Clamp01(Mathf.PerlinNoise(x * 0.035f + 41f, y * 0.035f + 12f) - 0.48f) * 2.2f;

                    float threshold = bayer[y & 3, x & 3];
                    float scaled = cloud * 3f;
                    int idx = Mathf.FloorToInt(scaled);
                    if (scaled - idx > threshold) idx++;
                    idx = Mathf.Clamp(idx, 0, 3);

                    Color col = palette[idx];
                    if (violetMask > threshold && idx >= 1)
                    {
                        col = Color.Lerp(col, palette[4], 0.65f);
                    }

                    // Subtle horizontal CRT scanline variation
                    if ((y & 1) == 0)
                        col *= 0.93f;

                    col.a = 1f;
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply(false, false);

            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 10f);
            var go = new GameObject("DitheredNebulaBackdrop");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 0f, 3.6f);

            float worldH = cam.orthographicSize * 2.15f;
            float worldW = worldH * cam.aspect;
            go.transform.localScale = new Vector3(worldW / (w / 10f), worldH / (h / 10f), 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = PixelAssetFactory.CreateVertexColorMaterial(additive: false);
            sr.sortingOrder = -20;
            _backdropQuad = go.transform;
        }

        private void BuildParallaxStars(Camera cam)
        {
            _stars = new Star[StarCount];
            var mat = PixelAssetFactory.CreateVertexColorMaterial(additive: true);
            float halfH = cam.orthographicSize * 1.08f;
            float halfW = halfH * cam.aspect;

            Color[] tints =
            {
                new Color(0.28f, 0.52f, 0.72f, 0.26f), // Subtle dark-teal quantum dust
                new Color(0.22f, 0.64f, 0.80f, 0.30f), // Faint cyan micro-particle
                new Color(0.52f, 0.36f, 0.74f, 0.24f), // Deep cosmic violet mote
                new Color(0.76f, 0.72f, 0.58f, 0.28f)  // Distant warm micro-star
            };

            for (int i = 0; i < StarCount; i++)
            {
                var go = new GameObject($"Star_{i}");
                go.transform.SetParent(transform, false);

                float depth = Random.Range(1.8f, 3.3f);
                Vector3 pos = new Vector3(Random.Range(-halfW, halfW), Random.Range(-halfH, halfH), depth);
                go.transform.position = pos;

                bool bigStar = (i % 11 == 0);
                float scale = bigStar ? Random.Range(0.28f, 0.42f) : Random.Range(0.14f, 0.28f);
                go.transform.localScale = new Vector3(scale, scale, 1f);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = bigStar ? PixelAssetFactory.PixelCrossSprite : PixelAssetFactory.PixelSquareSprite;
                sr.sharedMaterial = mat;
                sr.sortingOrder = -12;

                Color col = tints[i % tints.Length];
                sr.color = col;

                _stars[i] = new Star
                {
                    Tr = go.transform,
                    Sr = sr,
                    BasePos = pos,
                    Depth = depth,
                    TwinkleSpeed = Random.Range(0.9f, 3.2f),
                    Phase = Random.Range(0f, Mathf.PI * 2f),
                    DriftVel = new Vector2(Random.Range(-0.18f, 0.18f), Random.Range(0.06f, 0.22f)),
                    BaseColor = col
                };
            }
        }

        private void BuildArenaFrame(Rect b)
        {
            var mat = PixelAssetFactory.CreateVertexColorMaterial(additive: true);

            // Ultra-delicate dark-cyan hairline perimeter connecting the 4 corner ornaments
            var borderGo = new GameObject("ArenaPerimeter");
            borderGo.transform.SetParent(transform, false);
            var lr = borderGo.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.positionCount = 4;
            lr.startWidth = 0.024f;
            lr.endWidth = 0.024f;
            lr.sortingOrder = -6;
            lr.sharedMaterial = mat;
            Color edgeCol = new Color(0.14f, 0.48f, 0.72f, 0.22f);
            lr.startColor = edgeCol;
            lr.endColor = edgeCol;
            lr.SetPositions(new[]
            {
                new Vector3(b.xMin, b.yMin, 0.25f),
                new Vector3(b.xMax, b.yMin, 0.25f),
                new Vector3(b.xMax, b.yMax, 0.25f),
                new Vector3(b.xMin, b.yMax, 0.25f)
            });

            Sprite cornerSprite = PixelAssetFactory.ArenaCornerOrnamentSprite;
            if (cornerSprite != null)
            {
                float worldSize = 2.65f;
                Vector2 sBounds = cornerSprite.bounds.size;
                float scale = sBounds.x > 0.01f ? worldSize / sBounds.x : 0.35f;
                float half = worldSize * 0.5f;

                // Hug tightly near the outer metallic bezel with generous breathing room from corner telemetry text
                SpawnCornerOrnament("CornerTL", cornerSprite, mat, new Vector2(b.xMin + half - 0.22f, b.yMax - half + 0.22f), new Vector3( scale,  scale, 1f));
                SpawnCornerOrnament("CornerTR", cornerSprite, mat, new Vector2(b.xMax - half + 0.22f, b.yMax - half + 0.22f), new Vector3(-scale,  scale, 1f));
                SpawnCornerOrnament("CornerBL", cornerSprite, mat, new Vector2(b.xMin + half - 0.22f, b.yMin + half - 0.22f), new Vector3( scale, -scale, 1f));
                SpawnCornerOrnament("CornerBR", cornerSprite, mat, new Vector2(b.xMax - half + 0.22f, b.yMin + half - 0.22f), new Vector3(-scale, -scale, 1f));
                return;
            }

            // Fallback procedural brackets
            float arm = 0.85f;
            Color bracketCol = new Color(0.35f, 0.95f, 1.25f, 0.78f);
            CreateCornerBracket("CornerBL", mat, new Vector2(b.xMin, b.yMin + arm), new Vector2(b.xMin, b.yMin), new Vector2(b.xMin + arm, b.yMin), bracketCol);
            CreateCornerBracket("CornerBR", mat, new Vector2(b.xMax - arm, b.yMin), new Vector2(b.xMax, b.yMin), new Vector2(b.xMax, b.yMin + arm), bracketCol);
            CreateCornerBracket("CornerTR", mat, new Vector2(b.xMax, b.yMax - arm), new Vector2(b.xMax, b.yMax), new Vector2(b.xMax - arm, b.yMax), bracketCol);
            CreateCornerBracket("CornerTL", mat, new Vector2(b.xMin + arm, b.yMax), new Vector2(b.xMin, b.yMax), new Vector2(b.xMin, b.yMax - arm), bracketCol);
        }

        private void SpawnCornerOrnament(string name, Sprite sprite, Material mat, Vector2 pos, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0.18f);
            go.transform.localScale = scale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = mat;
            sr.color = new Color(0.75f, 1.15f, 1.35f, 0.98f);
            sr.sortingOrder = -4;
        }

        private void CreateCornerBracket(string name, Material mat, Vector2 p0, Vector2 p1, Vector2 p2, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = false;
            lr.positionCount = 3;
            lr.startWidth = 0.085f;
            lr.endWidth = 0.085f;
            lr.sortingOrder = -4;
            lr.sharedMaterial = mat;
            lr.startColor = col;
            lr.endColor = col;
            lr.SetPositions(new[]
            {
                new Vector3(p0.x, p0.y, 0.2f),
                new Vector3(p1.x, p1.y, 0.2f),
                new Vector3(p2.x, p2.y, 0.2f)
            });
        }

        private void Update()
        {
            if (_backdropSr != null)
            {
                _currentBackdropTint = Color.Lerp(_currentBackdropTint, _targetBackdropTint, 1f - Mathf.Exp(-3.2f * Time.unscaledDeltaTime));
                _backdropSr.color = _currentBackdropTint;
            }

            if (_fluidNebulaMat != null)
            {
                float k = 1f - Mathf.Exp(-2.6f * Time.unscaledDeltaTime);
                _nebulaColA = Color.Lerp(_nebulaColA, _targetNebulaColA, k);
                _nebulaColB = Color.Lerp(_nebulaColB, _targetNebulaColB, k);
                _nebulaSpeed = Mathf.Lerp(_nebulaSpeed, _targetNebulaSpeed, k);
                _nebulaIntensity = Mathf.Lerp(_nebulaIntensity, _targetNebulaIntensity, k);
                _fluidNebulaMat.SetColor("_ColorA", _nebulaColA);
                _fluidNebulaMat.SetColor("_ColorB", _nebulaColB);
                _fluidNebulaMat.SetFloat("_FlowSpeed", _nebulaSpeed);
                _fluidNebulaMat.SetFloat("_Intensity", _nebulaIntensity);
            }

            if (_monitorDecalSr != null)
            {
                bool showDecal = GameManager.Instance == null || GameManager.Instance.Phase != GamePhase.Title;
                _monitorDecalSr.enabled = showDecal;
                if (showDecal)
                {
                    float udt = Time.unscaledDeltaTime;
                    float ut = Time.unscaledTime;
                    _decalMoodColor = Color.Lerp(_decalMoodColor, _targetDecalMood, 1f - Mathf.Exp(-3.2f * udt));
                    // Crisp CRT phosphor breath + rare micro-flicker (AdditiveSprite shader already multiplies by alpha)
                    float breath = 0.66f + 0.12f * Mathf.Sin(ut * 1.9f);
                    float flicker = (Mathf.Sin(ut * 27f) * Mathf.Sin(ut * 43f) > 0.92f) ? 0.14f : 0f;
                    float a = Mathf.Clamp01(breath + flicker);
                    _monitorDecalSr.color = new Color(_decalMoodColor.r * 1.15f, _decalMoodColor.g * 1.15f, _decalMoodColor.b * 1.15f, a);
                }
            }

            if (_stars == null || _cam == null) return;

            Vector2 mouse = GameManager.GetMouseScreenPosition();
            float nx = Screen.width > 0 ? (mouse.x / Screen.width) - 0.5f : 0f;
            float ny = Screen.height > 0 ? (mouse.y / Screen.height) - 0.5f : 0f;
            float t = Time.unscaledTime;

            float dt = Time.unscaledDeltaTime;
            float halfH = _cam.orthographicSize * 1.1f;
            float halfW = halfH * _cam.aspect;

            for (int i = 0; i < _stars.Length; i++)
            {
                ref Star s = ref _stars[i];
                // Slow continuous deep-space dust drift with seamless wrap-around
                s.BasePos.x += s.DriftVel.x * dt;
                s.BasePos.y += s.DriftVel.y * dt;
                if (s.BasePos.x > halfW) s.BasePos.x = -halfW;
                else if (s.BasePos.x < -halfW) s.BasePos.x = halfW;
                if (s.BasePos.y > halfH) s.BasePos.y = -halfH;
                else if (s.BasePos.y < -halfH) s.BasePos.y = halfH;

                float parallax = (3.5f - s.Depth) * 0.28f;
                s.Tr.position = new Vector3(
                    s.BasePos.x - nx * parallax,
                    s.BasePos.y - ny * parallax,
                    s.BasePos.z
                );

                float twinkle = 0.40f + 0.60f * Mathf.Sin(t * s.TwinkleSpeed + s.Phase);
                Color c = s.BaseColor;
                c.a = s.BaseColor.a * twinkle;
                s.Sr.color = c;
            }
        }
    }
}

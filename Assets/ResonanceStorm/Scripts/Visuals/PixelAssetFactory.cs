using UnityEngine;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// Runtime procedural pixel-art asset & crisp point-filtered font factory.
    /// Zero external texture/sprite/font dependencies.
    /// </summary>
    public static class PixelAssetFactory
    {
        private static bool _initialized;

        public static Sprite NormalNodeSprite { get; private set; }
        public static Sprite PrismNodeSprite { get; private set; }
        public static Sprite PrismInnerCoreSprite { get; private set; }
        public static Sprite AmplifierNodeSprite { get; private set; }
        public static Sprite AmplifierInnerCoreSprite { get; private set; }
        public static Sprite SingularityCoreSprite { get; private set; }
        public static Sprite SingularityRingSprite { get; private set; }
        public static Sprite AegisCoreSprite { get; private set; }
        public static Sprite AegisShieldSprite { get; private set; }
        public static Sprite HarmonicVaultCoreSprite { get; private set; }
        public static Sprite HarmonicVaultRingSprite { get; private set; }
        public static Sprite NullifierHazardSprite { get; private set; }
        public static Sprite VolatileMineSprite { get; private set; }
        public static Sprite EntropyParasiteSprite { get; private set; }
        public static Sprite NodeGlowHaloSprite { get; private set; }
        public static Sprite NodeScanRingSprite { get; private set; }
        public static Sprite TargetLockBracketSprite { get; private set; }
        public static Sprite PixelSquareSprite { get; private set; }
        public static Sprite PixelCrossSprite { get; private set; }
        public static Sprite PixelCircleSprite { get; private set; }
        public static Sprite Panel9SliceSprite { get; private set; }
        public static Sprite CardFrame9SliceSprite { get; private set; }
        public static Sprite CapsulePillSprite { get; private set; }
        public static Sprite RecessedSlotSprite { get; private set; }
        public static Sprite BgNebulaArtSprite { get; private set; }
        public static Sprite ArenaCornerOrnamentSprite { get; private set; }
        public static Sprite WaveRingVfxSprite { get; private set; }
        public static Sprite SquareWaveVfxSprite { get; private set; }
        public static Sprite CursorReticleSprite { get; private set; }
        public static Sprite LeftConsoleArtSprite { get; private set; }
        public static Sprite RadarSonarDialSprite { get; private set; }
        public static Sprite MonitorGlassDecalSprite { get; private set; }
        public static Sprite[] ExplosionAnimFrames { get; private set; }
        public static Sprite DiagonalShimmerSprite { get; private set; }
        public static Font DefaultFont { get; private set; }

        public static void EnsureInitialized()
        {
            if (_initialized && NormalNodeSprite != null) return;

            NormalNodeSprite = CreateNormalNodeSprite();
            PrismNodeSprite = CreatePrismNodeSprite();
            PrismInnerCoreSprite = CreatePrismInnerCoreSprite();
            AmplifierNodeSprite = CreateAmplifierNodeSprite();
            AmplifierInnerCoreSprite = CreateAmplifierInnerCoreSprite();
            SingularityCoreSprite = CreateSingularityCoreSprite();
            SingularityRingSprite = CreateSingularityRingSprite();
            AegisCoreSprite = CreateAegisCoreSprite();
            AegisShieldSprite = CreateAegisShieldSprite();
            HarmonicVaultCoreSprite = CreateHarmonicVaultCoreSprite();
            HarmonicVaultRingSprite = CreateHarmonicVaultRingSprite();
            NullifierHazardSprite = CreateNullifierHazardSprite();
            VolatileMineSprite = CreateVolatileMineSprite();
            EntropyParasiteSprite = CreateEntropyParasiteSprite();
            NodeGlowHaloSprite = CreateSoftGlowHaloSprite();
            NodeScanRingSprite = CreateNodeScanRingSprite();
            TargetLockBracketSprite = CreateTargetLockBracketSprite();
            PixelSquareSprite = CreateSquareSprite(4, 16f);
            PixelCrossSprite = CreateCrossSprite();
            PixelCircleSprite = CreateFilledCircleSprite(16, 16f);

            // Load bespoke PNG art assets (falling back safely to procedural sprites if missing)
            BgNebulaArtSprite = LoadArtSprite("Art/bg_nebula_art", 100f);
            ArenaCornerOrnamentSprite = LoadArtSprite("Art/arena_corner_ornament", 100f);
            WaveRingVfxSprite = LoadArtSprite("Art/wave_ring_vfx", 100f);
            SquareWaveVfxSprite = CreateSquareWaveVfxSprite();
            CursorReticleSprite = LoadArtSprite("Art/cursor_reticle", 100f);
            LeftConsoleArtSprite = LoadArtSprite("Art/ui_left_console", 100f);
            RadarSonarDialSprite = LoadArtSprite("Art/radar_sonar_dial", 100f);
            MonitorGlassDecalSprite = LoadArtSprite("Art/monitor_glass_decal", 100f);
            ExplosionAnimFrames = new Sprite[4];
            for (int i = 0; i < 4; i++)
                ExplosionAnimFrames[i] = LoadArtSprite($"Art/anim_explode_{i}", 100f);
            Panel9SliceSprite = LoadArtSprite("Art/ui_panel_frame", 100f, new Vector4(120f, 96f, 120f, 96f))
                ?? CreateBeveled9Slice(16, 4, new Color(0.05f, 0.07f, 0.12f, 0.94f), Color.white);
            CardFrame9SliceSprite = LoadArtSprite("Art/ui_card_frame", 100f)
                ?? CreateBeveled9Slice(24, 5, new Color(0.05f, 0.07f, 0.13f, 0.96f), Color.white);
            CapsulePillSprite = LoadArtSprite("Art/ui_mult_badge", 100f)
                ?? CreateCapsulePill9Slice();
            RecessedSlotSprite = LoadArtSprite("Art/ui_mod_slot", 100f)
                ?? CreateRecessedSlotSprite();
            DiagonalShimmerSprite = CreateDiagonalShimmerSprite();

            InitCrispPixelFont();
            _initialized = true;
        }

        private static Sprite LoadArtSprite(string resourcePath, float ppu, Vector4 border = default)
        {
            var sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite != null)
            {
                if (sprite.texture != null) sprite.texture.filterMode = FilterMode.Point;
                return sprite;
            }

            // Fallback if Unity imported the texture as Default instead of Sprite
            var tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                tex.filterMode = FilterMode.Point;
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect, border);
            }
            return null;
        }

        private static void InitCrispPixelFont()
        {
            // 1. Load bundled true CJK + ASCII pixel font (Zpix) from Resources/Fonts/zpix.ttf
            DefaultFont = Resources.Load<Font>("Fonts/zpix");

            // 2. Fallback to OS bitmap/monospace fonts if asset not yet imported
            if (DefaultFont == null)
            {
                try
                {
                    DefaultFont = Font.CreateDynamicFontFromOSFont(
                        new[] { "SimSun", "NSimSun", "Consolas", "Courier New", "Microsoft YaHei" },
                        16
                    );
                }
                catch
                {
                    DefaultFont = null;
                }
            }

            if (DefaultFont == null)
                DefaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (DefaultFont == null)
                DefaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            EnforcePointFilter(DefaultFont);
            Font.textureRebuilt -= HandleFontTextureRebuilt;
            Font.textureRebuilt += HandleFontTextureRebuilt;
        }

        private static void HandleFontTextureRebuilt(Font font)
        {
            EnforcePointFilter(font);
        }

        private static void EnforcePointFilter(Font font)
        {
            if (font != null && font.material != null && font.material.mainTexture != null)
            {
                font.material.mainTexture.filterMode = FilterMode.Point;
            }
        }

        public static void StylePixelText(Text txt, int fontSize, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, bool addShadow = true)
        {
            EnsureInitialized();
            txt.font = DefaultFont;
            txt.fontSize = fontSize;
            // Use Normal style for true pixel fonts (synthetic Bold smears 1px pixel strokes)
            txt.fontStyle = (DefaultFont != null && DefaultFont.name.ToLowerInvariant().Contains("zpix"))
                ? FontStyle.Normal
                : FontStyle.Bold;
            txt.alignment = anchor;
            txt.color = color;
            txt.raycastTarget = false;

            if (addShadow)
            {
                var shadow = txt.gameObject.GetComponent<Shadow>();
                if (shadow == null) shadow = txt.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.01f, 0.02f, 0.05f, 0.95f);
                shadow.effectDistance = new Vector2(2f, -2f);
            }
        }

        public static Material CreateVertexColorMaterial(bool additive = false)
        {
            Shader shader = null;
            if (additive)
                shader = Shader.Find("ResonanceStorm/AdditiveSprite");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Unlit");

            return new Material(shader);
        }

        private static Texture2D MakePixelTexture(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 0
            };
            tex.SetPixels(new Color[width * height]);
            return tex;
        }

        private static Sprite FinalizeSprite(Texture2D tex, float ppu, Vector4 border = default)
        {
            tex.Apply(false, false);
            return Sprite.Create(
                tex,
                new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                ppu,
                0,
                SpriteMeshType.FullRect,
                border
            );
        }

        /// <summary>Sharp pure-white glowing core + crisp 4-point cross-star sparkle (compact energy mote).</summary>
        private static Sprite CreateNormalNodeSprite()
        {
            const int size = 64;
            var tex = MakePixelTexture(size, size);
            float c = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - c);
                    float dy = Mathf.Abs(y - c);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color col = Color.clear;

                    // Pure white high-intensity diamond/orb core
                    if (d <= 8.5f)
                    {
                        float t = Mathf.Clamp01(1f - d / 8.5f);
                        col = Color.Lerp(new Color(0.80f, 0.96f, 1f, 0.96f), Color.white, Mathf.Pow(t, 0.45f));
                    }

                    // Razor-sharp 4-point cross-star rays
                    float rayH = (dy <= 1.8f && dx <= 24f) ? Mathf.Pow(1f - dx / 24f, 1.35f) * (1f - dy / 2.2f) : 0f;
                    float rayV = (dx <= 1.8f && dy <= 24f) ? Mathf.Pow(1f - dy / 24f, 1.35f) * (1f - dx / 2.2f) : 0f;
                    float ray = Mathf.Max(rayH, rayV);
                    if (ray > 0.02f)
                    {
                        Color rayCol = Color.Lerp(new Color(0.55f, 0.94f, 1f, ray), Color.white, ray * 0.7f);
                        col = BlendOver(col, rayCol);
                    }

                    if (col.a > 0.004f) tex.SetPixel(x, y, col);
                }
            }
            return FinalizeSprite(tex, 100f);
        }

        /// <summary>
        /// Binary Cross-Orbit Body (双星交叉轨道体) for Prism node:
        /// Glowing cyan stellar core encircled by two crossed tilted thin elliptical orbit paths (+34° & -34°).
        /// </summary>
        private static Sprite CreatePrismNodeSprite()
        {
            const int size = 96;
            var tex = MakePixelTexture(size, size);
            float c = (size - 1) * 0.5f;

            // Precompute sin/cos for +34 deg and -34 deg tilted ellipses
            float rad = 34f * Mathf.Deg2Rad;
            float cs = Mathf.Cos(rad);
            float sn = Mathf.Sin(rad);
            const float aAxis = 41f; // Major semi-axis
            const float bAxis = 15.5f; // Minor semi-axis

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    Color col = Color.clear;

                    // 1. Two crossed tilted thin elliptical orbit hairlines
                    float rx1 = dx * cs + dy * sn;
                    float ry1 = -dx * sn + dy * cs;
                    float e1 = Mathf.Sqrt((rx1 * rx1) / (aAxis * aAxis) + (ry1 * ry1) / (bAxis * bAxis));
                    float d1 = Mathf.Abs(e1 - 1f) * bAxis;

                    float rx2 = dx * cs - dy * sn;
                    float ry2 = dx * sn + dy * cs;
                    float e2 = Mathf.Sqrt((rx2 * rx2) / (aAxis * aAxis) + (ry2 * ry2) / (bAxis * bAxis));
                    float d2 = Mathf.Abs(e2 - 1f) * bAxis;

                    float orbitDist = Mathf.Min(d1, d2);
                    if (orbitDist <= 1.85f)
                    {
                        float oa = Mathf.Clamp01(1f - orbitDist / 1.85f);
                        col = new Color(0.22f, 0.92f, 1.00f, oa * 0.78f);
                    }

                    // 2. Central glowing cyan stellar core (spherical, zero square edges)
                    if (dist <= 16.5f)
                    {
                        float t = 1f - dist / 16.5f;
                        float coreAlpha = Mathf.Clamp01(Mathf.Pow(t, 0.55f));
                        Color coreCol = Color.Lerp(
                            new Color(0.14f, 0.88f, 1.00f, coreAlpha),
                            new Color(0.92f, 1.00f, 1.00f, coreAlpha),
                            Mathf.Pow(t, 1.35f)
                        );
                        col = Color.Lerp(col, coreCol, coreAlpha);
                        col.a = Mathf.Max(col.a, coreAlpha);
                    }

                    if (col.a > 0.004f) tex.SetPixel(x, y, col);
                }
            }
            return FinalizeSprite(tex, 100f);
        }

        /// <summary>Compact bright pinpoint star core for Prism center & orbiting binary satellites.</summary>
        private static Sprite CreatePrismInnerCoreSprite()
        {
            const int size = 32;
            var tex = MakePixelTexture(size, size);
            float c = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    if (d <= 12f)
                    {
                        float t = 1f - (d / 12f);
                        Color col = Color.Lerp(new Color(0.25f, 0.95f, 1f, t * t), Color.white, Mathf.Pow(t, 1.5f));
                        tex.SetPixel(x, y, col);
                    }
                }
            }
            return FinalizeSprite(tex, 100f);
        }

        /// <summary>
        /// Acoustic Resonance Tuning Ring (声学谐振音叉环) outer layer for Amplifier node:
        /// 3 luminous golden-orange concentric broken circular arcs with crisp harmonic end-caps.
        /// </summary>
        private static Sprite CreateAmplifierNodeSprite()
        {
            const int size = 96;
            var tex = MakePixelTexture(size, size);
            float c = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    if (ang < 0f) ang += Mathf.PI * 2f;

                    // 3 symmetric 120-deg sectors; each arc spans ~82 deg with clean 38-deg acoustic gaps
                    float sectorDeg = (ang * Mathf.Rad2Deg) % 120f;
                    bool inOuterArc = sectorDeg >= 19f && sectorDeg <= 101f;
                    float edgeFade = Mathf.Clamp01(Mathf.Min(sectorDeg - 19f, 101f - sectorDeg) / 7f);

                    Color col = Color.clear;

                    // Outer primary resonance arc (r = 39px)
                    float rOuter = Mathf.Abs(d - 39f);
                    if (inOuterArc && rOuter <= 3.1f)
                    {
                        float a = Mathf.Clamp01(1f - rOuter / 3.1f) * edgeFade;
                        col = Color.Lerp(new Color(1.00f, 0.56f, 0.08f, a), new Color(1.00f, 0.96f, 0.72f, a), a * 0.58f);
                    }

                    // Middle subtle harmonic echo arc (r = 30.5px, offset by 60 deg)
                    float midSectorDeg = ((ang * Mathf.Rad2Deg) + 60f) % 120f;
                    bool inMidArc = midSectorDeg >= 24f && midSectorDeg <= 96f;
                    float midEdge = Mathf.Clamp01(Mathf.Min(midSectorDeg - 24f, 96f - midSectorDeg) / 6f);
                    float rMid = Mathf.Abs(d - 30.5f);
                    if (inMidArc && rMid <= 2.3f)
                    {
                        float a = Mathf.Clamp01(1f - rMid / 2.3f) * midEdge * 0.85f;
                        Color mc = Color.Lerp(new Color(1.00f, 0.68f, 0.14f, a), new Color(1.00f, 0.95f, 0.78f, a), a * 0.45f);
                        if (mc.a > col.a) col = mc;
                    }

                    if (col.a > 0.004f) tex.SetPixel(x, y, col);
                }
            }
            return FinalizeSprite(tex, 100f);
        }

        /// <summary>
        /// Inner broken resonance arc (3rd concentric golden-orange arc) + warm glowing acoustic core.
        /// </summary>
        private static Sprite CreateAmplifierInnerCoreSprite()
        {
            const int size = 96;
            var tex = MakePixelTexture(size, size);
            float c = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    if (ang < 0f) ang += Mathf.PI * 2f;

                    Color col = Color.clear;

                    // Inner 3-segment concentric arc (r = 21px)
                    float sectorDeg = (ang * Mathf.Rad2Deg) % 120f;
                    bool inArc = sectorDeg >= 22f && sectorDeg <= 98f;
                    float edgeFade = Mathf.Clamp01(Mathf.Min(sectorDeg - 22f, 98f - sectorDeg) / 7f);
                    float rInner = Mathf.Abs(d - 21f);
                    if (inArc && rInner <= 2.5f)
                    {
                        float a = Mathf.Clamp01(1f - rInner / 2.5f) * edgeFade;
                        col = Color.Lerp(new Color(1.00f, 0.62f, 0.10f, a), new Color(1.00f, 0.96f, 0.78f, a), a * 0.55f);
                    }

                    // Warm glowing acoustic tuning core at center (r <= 10.5px)
                    if (d <= 10.5f)
                    {
                        float t = 1f - (d / 10.5f);
                        float a = Mathf.Clamp01(Mathf.Pow(t, 0.6f));
                        Color core = Color.Lerp(new Color(1.00f, 0.70f, 0.12f, a), new Color(1.00f, 0.99f, 0.88f, a), Mathf.Pow(t, 1.25f));
                        if (core.a > col.a) col = core;
                    }

                    if (col.a > 0.004f) tex.SetPixel(x, y, col);
                }
            }
            return FinalizeSprite(tex, 100f);
        }

        /// <summary>Emerald Phase-Shield Core (相盾脉冲体) glowing inner heart.</summary>
        private static Sprite CreateAegisCoreSprite()
        {
            const int size = 96;
            var tex = MakePixelTexture(size, size);
            float c = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color col = Color.clear;

                    if (d <= 20f)
                    {
                        float t = 1f - (d / 20f);
                        float a = Mathf.Clamp01(Mathf.Pow(t, 0.55f));
                        col = Color.Lerp(new Color(0.14f, 0.96f, 0.62f, a), new Color(0.92f, 1.00f, 0.96f, a), Mathf.Pow(t, 1.3f));
                    }
                    else if (Mathf.Abs(d - 26f) <= 2.0f)
                    {
                        col = new Color(0.20f, 1.00f, 0.72f, 0.72f);
                    }

                    if (col.a > 0.004f) tex.SetPixel(x, y, col);
                }
            }
            return FinalizeSprite(tex, 100f);
        }

        /// <summary>Two thick curved emerald-cyan plasma shield plates orbiting the AegisCore.</summary>
        private static Sprite CreateAegisShieldSprite()
        {
            const int size = 112;
            var tex = MakePixelTexture(size, size);
            float c = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float angDeg = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    if (angDeg < 0f) angDeg += 360f;

                    // Two 115-deg opposing armored energy shield arcs
                    float mod180 = angDeg % 180f;
                    bool inShield = mod180 >= 32f && mod180 <= 148f;
                    float edgeFade = Mathf.Clamp01(Mathf.Min(mod180 - 32f, 148f - mod180) / 8f);

                    float dr = Mathf.Abs(d - 42f);
                    if (inShield && dr <= 4.6f)
                    {
                        float a = Mathf.Clamp01(1f - dr / 4.6f) * edgeFade;
                        Color col = Color.Lerp(new Color(0.12f, 0.94f, 0.72f, a), Color.white, a * 0.52f);
                        tex.SetPixel(x, y, col);
                    }
                }
            }
            return FinalizeSprite(tex, 100f);
        }

        /// <summary>Crimson-Gold 3-petal energy turbine core for HarmonicVault (三重谐振保险库).</summary>
        private static Sprite CreateHarmonicVaultCoreSprite()
        {
            const int size = 112;
            var tex = MakePixelTexture(size, size);
            float c = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    Color col = Color.clear;

                    // 3 radiant turbine blades radiating from core
                    float blade = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(ang * 3f)), 3.2f);
                    if (d >= 11f && d <= 36f && blade > 0.25f)
                    {
                        float env = Mathf.Sin(((d - 11f) / 25f) * Mathf.PI);
                        float a = Mathf.Clamp01(blade * env * 1.15f);
                        col = Color.Lerp(new Color(1.00f, 0.28f, 0.22f, a), new Color(1.00f, 0.90f, 0.36f, a), a * 0.7f);
                    }

                    // Blazing white-gold central vault core
                    if (d <= 15f)
                    {
                        float t = 1f - (d / 15f);
                        float a = Mathf.Clamp01(Mathf.Pow(t, 0.55f));
                        Color core = Color.Lerp(new Color(1.00f, 0.55f, 0.16f, a), new Color(1.00f, 0.98f, 0.85f, a), Mathf.Pow(t, 1.2f));
                        if (core.a > col.a) col = core;
                    }

                    if (col.a > 0.004f) tex.SetPixel(x, y, col);
                }
            }
            return FinalizeSprite(tex, 100f);
        }

        /// <summary>Outer crimson-gold containment ring for HarmonicVault.</summary>
        private static Sprite CreateHarmonicVaultRingSprite()
        {
            const int size = 112;
            var tex = MakePixelTexture(size, size);
            float c = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float dr = Mathf.Abs(d - 44f);
                    if (dr <= 2.4f)
                    {
                        float a = Mathf.Clamp01(1f - dr / 2.4f) * 0.82f;
                        tex.SetPixel(x, y, new Color(1.00f, 0.42f, 0.24f, a));
                    }
                }
            }
            return FinalizeSprite(tex, 100f);
        }

        /// <summary>Crimson spiky anti-phase hazard mine (消波地雷) — unmistakably screams DO NOT HIT BLINDLY.</summary>
        private static Sprite CreateNullifierHazardSprite()
        {
            const int size = 96;
            var tex = MakePixelTexture(size, size);
            float c = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color col = Color.clear;

                    // Dark iron inner void + glowing blood-red X slash + jagged crimson warning ring
                    if (d <= 22f)
                        col = new Color(0.10f, 0.02f, 0.04f, 0.96f);

                    // Bold crimson X warning cross inside
                    if ((Mathf.Abs(dx - dy) <= 3.2f || Mathf.Abs(dx + dy) <= 3.2f) && d <= 20f)
                        col = new Color(1.00f, 0.16f, 0.22f, 1f);

                    // Sharp outer warning ring with 8 radial spikes
                    float ang = Mathf.Atan2(dy, dx);
                    float spike = 28f + Mathf.Pow(Mathf.Max(0f, Mathf.Cos(ang * 4f)), 4f) * 11f;
                    float edge = Mathf.Abs(d - spike);
                    if (edge <= 2.6f)
                    {
                        float a = Mathf.Clamp01(1f - edge / 2.6f);
                        col = Color.Lerp(new Color(0.96f, 0.12f, 0.20f, a), new Color(1f, 0.72f, 0.65f, a), a * 0.35f);
                    }

                    if (col.a > 0.004f) tex.SetPixel(x, y, col);
                }
            }
            return FinalizeSprite(tex, 100f);
        }

        /// <summary>Acid-orange unstable recoil capacitor mine (过压反冲核) — punish direct primary clicks!</summary>
        private static Sprite CreateVolatileMineSprite()
        {
            const int size = 96;
            var tex = MakePixelTexture(size, size);
            float c = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    Color col = Color.clear;

                    // Dashed hazard warning ring (12 dashes)
                    bool dash = Mathf.Sin(ang * 6f) > 0.1f;
                    if (dash && Mathf.Abs(d - 34f) <= 2.8f)
                        col = new Color(1.00f, 0.48f, 0.08f, 0.95f);

                    // Unstable jagged amber-red core
                    if (d <= 19f)
                    {
                        float t = 1f - d / 19f;
                        col = Color.Lerp(new Color(1.00f, 0.32f, 0.06f, 0.95f), new Color(1.00f, 0.92f, 0.45f, 1f), Mathf.Pow(t, 1.3f));
                    }

                    if (col.a > 0.004f) tex.SetPixel(x, y, col);
                }
            }
            return FinalizeSprite(tex, 100f);
        }

        /// <summary>Toxic-violet parasitic black hole (熵增寄生黑洞) — jagged crimson-violet veins around pitch-black void.</summary>
        private static Sprite CreateEntropyParasiteSprite()
        {
            const int size = 112;
            var tex = MakePixelTexture(size, size);
            float c = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    Color col = Color.clear;

                    if (d <= 20f)
                    {
                        col = new Color(0.02f, 0.005f, 0.03f, 1f); // Pitch-black parasitic core
                    }
                    else if (d <= 48f)
                    {
                        // Jagged parasitic tendrils (5-fold warped crimson-toxic-violet arms)
                        float vein = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(ang * 5f - d * 0.24f)), 3.0f);
                        float ring = Mathf.Abs(d - 24f) <= 3.0f ? 1f : 0f;
                        float radialFade = Mathf.Clamp01(1f - (d - 20f) / 28f);
                        float a = Mathf.Clamp01(ring * 0.95f + vein * radialFade * 1.15f);
                        if (a > 0.08f)
                            col = Color.Lerp(new Color(0.75f, 0.06f, 0.38f, a), new Color(1.00f, 0.18f, 0.42f, a), ring * 0.7f);
                    }

                    if (col.a > 0.004f) tex.SetPixel(x, y, col);
                }
            }
            return FinalizeSprite(tex, 100f);
        }

        /// <summary>HD 128x128 crisp black hole event horizon with glowing violet lensing rim.</summary>
        private static Sprite CreateSingularityCoreSprite()
        {
            const int size = 128;
            var tex = MakePixelTexture(size, size);
            float c = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    Color col = Color.clear;

                    if (d <= 26f)
                    {
                        col = new Color(0.015f, 0.004f, 0.04f, 1f); // Pure dark event horizon
                    }
                    else if (d <= 35f)
                    {
                        float ring = Mathf.Abs(d - 30f);
                        float a = Mathf.Clamp01(1f - ring / 4.8f);
                        col = Color.Lerp(new Color(0.98f, 0.14f, 0.95f, a), new Color(1f, 0.88f, 1f, a), a * 0.70f);
                    }
                    else if (d <= 54f)
                    {
                        float t = Mathf.Clamp01(1f - (d - 35f) / 19f);
                        col = new Color(0.68f, 0.12f, 1.00f, t * t * 0.50f);
                    }

                    if (col.a > 0.004f) tex.SetPixel(x, y, col);
                }
            }
            return FinalizeSprite(tex, 100f);
        }

        /// <summary>HD 128x128 clockwise spiral magenta/bright-violet accretion disk particle ring.</summary>
        private static Sprite CreateSingularityRingSprite()
        {
            const int size = 128;
            var tex = MakePixelTexture(size, size);
            float c = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d < 28f || d > 61f) continue;

                    float ang = Mathf.Atan2(dy, dx);
                    // 3 bright magenta/violet logarithmic spiral arms + discrete pixel dust knots
                    float spiralPhase = ang * 3f + d * 0.22f;
                    float arm = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(spiralPhase)), 2.2f);
                    float radialEnv = Mathf.Sin(((d - 28f) / 33f) * Mathf.PI);

                    // Sparkling pixel dust knots along the spiral
                    float knot = ((x * 13 + y * 29) % 19 == 0) ? 1.35f : 0.72f;
                    float alpha = Mathf.Clamp01(arm * radialEnv * knot * 0.95f);

                    if (alpha > 0.08f)
                    {
                        Color col = Color.Lerp(new Color(0.68f, 0.14f, 1.00f, alpha), new Color(1.00f, 0.28f, 0.92f, alpha), arm);
                        if (knot > 1f) col = Color.Lerp(col, Color.white, 0.45f);
                        tex.SetPixel(x, y, col);
                    }
                }
            }
            return FinalizeSprite(tex, 100f);
        }

        /// <summary>Crisp white 4-corner lock-on target frame shown on nodes inside cursor wave preview.</summary>
        private static Sprite CreateTargetLockBracketSprite()
        {
            const int size = 96;
            var tex = MakePixelTexture(size, size);
            const int pad = 6;
            const int arm = 18;
            const int thick = 3;

            for (int y = pad; y < size - pad; y++)
            {
                for (int x = pad; x < size - pad; x++)
                {
                    int lx = x - pad;
                    int rx = (size - 1 - pad) - x;
                    int by = y - pad;
                    int ty = (size - 1 - pad) - y;

                    bool nearLeft = lx < thick;
                    bool nearRight = rx < thick;
                    bool nearBot = by < thick;
                    bool nearTop = ty < thick;

                    bool inCornerH = (lx < arm || rx < arm) && (nearBot || nearTop);
                    bool inCornerV = (by < arm || ty < arm) && (nearLeft || nearRight);
                    if (inCornerH || inCornerV)
                        tex.SetPixel(x, y, Color.white);
                }
            }
            return FinalizeSprite(tex, 100f);
        }

        private static readonly System.Collections.Generic.Dictionary<string, Sprite> ModIconCache =
            new System.Collections.Generic.Dictionary<string, Sprite>();

        /// <summary>Loads bespoke pixel-art Mod icons (Resources/Art/mod_*.png), falling back to procedural geometry.</summary>
        public static Sprite GetModIconSprite(string modId)
        {
            if (string.IsNullOrEmpty(modId)) return PixelCrossSprite;
            if (ModIconCache.TryGetValue(modId, out var cached) && cached != null) return cached;

            string artPath = null;
            switch (modId)
            {
                case "echo_chamber": artPath = "Art/mod_echo"; break;
                case "harmonic_split": artPath = "Art/mod_split"; break;
                case "planck_shear": artPath = "Art/mod_planck"; break;
                case "gravity_well": artPath = "Art/mod_gravity"; break;
                case "superconduct_weave": artPath = "Art/mod_weave"; break;
            }

            if (artPath != null)
            {
                var loaded = LoadArtSprite(artPath, 100f);
                if (loaded != null)
                {
                    ModIconCache[modId] = loaded;
                    return loaded;
                }
            }

            const int size = 64;
            var tex = MakePixelTexture(size, size);
            tex.filterMode = FilterMode.Point;
            float c = (size - 1) * 0.5f;

            Color tint = Color.cyan;
            switch (modId)
            {
                case "high_freq_frag":       tint = new Color(1.00f, 0.42f, 0.22f, 1f); break;
                case "capital_overdrive":    tint = new Color(1.00f, 0.86f, 0.24f, 1f); break;
                case "standing_wave":        tint = new Color(0.32f, 0.96f, 1.00f, 1f); break;
                case "holographic_cavity":   tint = new Color(0.65f, 0.48f, 1.00f, 1f); break;
                case "event_horizon":        tint = new Color(0.95f, 0.30f, 0.98f, 1f); break;
                case "accretion_resonance":  tint = new Color(1.00f, 0.42f, 0.85f, 1f); break;
                case "chain_singularity":    tint = new Color(1.00f, 0.22f, 0.65f, 1f); break;
                case "quantum_entangle":     tint = new Color(0.24f, 0.92f, 1.00f, 1f); break;
                case "optic_multiplier":     tint = new Color(0.35f, 1.00f, 0.92f, 1f); break;
                case "stardust_incubator":   tint = new Color(0.55f, 0.95f, 1.00f, 1f); break;
                case "supernova_refraction": tint = new Color(0.45f, 0.80f, 1.00f, 1f); break;
                case "overclock_capacitor":  tint = new Color(1.00f, 0.72f, 0.18f, 1f); break;
                case "all_in":               tint = new Color(1.00f, 0.36f, 0.24f, 1f); break;
                case "resonance_overload":   tint = new Color(1.00f, 0.84f, 0.22f, 1f); break;
                case "final_verdict":        tint = new Color(1.00f, 0.45f, 0.18f, 1f); break;
                case "evo_infinite_cavity":  tint = new Color(1.00f, 0.40f, 0.96f, 1f); break;
                case "evo_gatling_storm":    tint = new Color(1.00f, 0.86f, 0.22f, 1f); break;
                case "evo_singularity_heart":tint = new Color(1.00f, 0.25f, 0.72f, 1f); break;
                case "evo_supernova_prism":  tint = new Color(0.32f, 0.96f, 1.00f, 1f); break;
                case "evo_final_symphony":   tint = new Color(1.00f, 0.62f, 0.18f, 1f); break;
                case "glass_resonator":      tint = new Color(0.75f, 0.95f, 1.00f, 1f); break;
                case "quantum_dice":         tint = new Color(1.00f, 0.85f, 0.25f, 1f); break;
                case "chain_cracker":        tint = new Color(1.00f, 0.62f, 0.22f, 1f); break;
                case "phase_laser":          tint = new Color(0.28f, 0.96f, 1.00f, 1f); break;
                case "focus_lens":           tint = new Color(0.55f, 0.85f, 1.00f, 1f); break;
                case "phase_interferometer": tint = new Color(0.42f, 1.00f, 0.92f, 1f); break;
                case "base_pulse":           tint = new Color(0.42f, 0.90f, 1.00f, 1f); break;
                case "evo_primordial_pulse": tint = new Color(1.00f, 0.94f, 0.45f, 1f); break;
                case "square_matrix":        tint = new Color(0.45f, 0.92f, 1.00f, 1f); break;
                case "evo_tesseract_array":  tint = new Color(0.95f, 0.78f, 1.00f, 1f); break;
                case "chord_tether":         tint = new Color(0.75f, 0.96f, 1.00f, 1f); break;
                case "evo_celestial_harp":   tint = new Color(1.00f, 0.88f, 0.34f, 1f); break;
                case "orbital_boomerang":    tint = new Color(0.38f, 1.00f, 0.84f, 1f); break;
                case "evo_binary_corona":    tint = new Color(1.00f, 0.68f, 0.18f, 1f); break;
                default:                     tint = new Color(0.45f, 0.92f, 1.00f, 1f); break;
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float a = 0f;
                    float coreWhite = 0f;

                    switch (modId)
                    {
                        case "high_freq_frag":
                        case "evo_gatling_storm":
                            // Distinct Gatling triple-muzzle + jagged burst sparks (zero concentric rings!)
                            bool barrelL = Mathf.Abs(dx + 12f) <= 3.2f && dy >= -16f && dy <= 10f;
                            bool barrelM = Mathf.Abs(dx) <= 3.5f && dy >= -20f && dy <= 14f;
                            bool barrelR = Mathf.Abs(dx - 12f) <= 3.2f && dy >= -16f && dy <= 10f;
                            bool baseBar = Mathf.Abs(dy + 14f) <= 3.5f && Mathf.Abs(dx) <= 16f;
                            if (barrelL || barrelM || barrelR || baseBar) { a = 1f; coreWhite = 0.45f; }
                            // Muzzle flash sparks at top
                            float fL = Vector2.Distance(new Vector2(dx, dy), new Vector2(-12f, 16f));
                            float fM = Vector2.Distance(new Vector2(dx, dy), new Vector2(0f, 20f));
                            float fR = Vector2.Distance(new Vector2(dx, dy), new Vector2(12f, 16f));
                            if (Mathf.Min(fL, Mathf.Min(fM, fR)) <= 4.2f) { a = 1f; coreWhite = 0.95f; }
                            break;

                        case "capital_overdrive":
                            if (Mathf.Abs(d - 21f) <= 2.8f) a = 1f;
                            if (Mathf.Abs(dx) <= 2.4f && Mathf.Abs(dy) <= 15f) { a = 1f; coreWhite = 0.7f; }
                            if (Mathf.Abs(dy - 6f) <= 2.2f && Mathf.Abs(dx) <= 9f) a = 1f;
                            if (Mathf.Abs(dy + 6f) <= 2.2f && Mathf.Abs(dx) <= 9f) a = 1f;
                            break;

                        case "standing_wave":
                            float sy = Mathf.Sin(dx * 0.24f) * 14f;
                            if (Mathf.Abs(dy - sy) <= 2.5f && Mathf.Abs(dx) <= 24f) { a = 1f; coreWhite = 0.6f; }
                            if (Mathf.Abs(dy + sy) <= 2.0f && Mathf.Abs(dx) <= 24f) a = Mathf.Max(a, 0.75f);
                            break;

                        case "holographic_cavity":
                        case "evo_infinite_cavity":
                            if (Mathf.Abs(d - 23f) <= 2.4f) a = 0.95f;
                            float hm = Mathf.Abs(dx) + Mathf.Abs(dy);
                            if (Mathf.Abs(hm - 18f) <= 2.6f) { a = 1f; coreWhite = 0.65f; }
                            if (d <= 6f) { a = 1f; coreWhite = 0.9f; }
                            break;

                        case "event_horizon":
                            if (Mathf.Abs(d - 14f) <= 3.0f) { a = 1f; coreWhite = 0.7f; }
                            if (Mathf.Abs(d - 23f) <= 2.0f && Mathf.Abs(dy) > 5f) a = 0.85f;
                            break;

                        case "accretion_resonance":
                            float sp = Mathf.Sin(ang * 3f + d * 0.28f);
                            if (d >= 9f && d <= 24f && sp > 0.35f) a = 0.95f;
                            if (d <= 6f) { a = 1f; coreWhite = 0.8f; }
                            break;

                        case "chain_singularity":
                        case "evo_singularity_heart":
                            float dL = Vector2.Distance(new Vector2(dx, dy), new Vector2(-11f, 0f));
                            float dR = Vector2.Distance(new Vector2(dx, dy), new Vector2(11f, 0f));
                            if (Mathf.Abs(dL - 8.5f) <= 2.6f || Mathf.Abs(dR - 8.5f) <= 2.6f) a = 1f;
                            if (Mathf.Abs(dy) <= 2.4f && Mathf.Abs(dx) <= 10f) { a = 1f; coreWhite = 0.85f; }
                            break;

                        case "quantum_entangle":
                            float eL = Vector2.Distance(new Vector2(dx, dy), new Vector2(-9.5f, 0f));
                            float eR = Vector2.Distance(new Vector2(dx, dy), new Vector2(9.5f, 0f));
                            if (Mathf.Abs(eL - 10.5f) <= 2.2f || Mathf.Abs(eR - 10.5f) <= 2.2f) a = 1f;
                            if (d <= 3.5f) { a = 1f; coreWhite = 0.9f; }
                            break;

                        case "optic_multiplier":
                            if (Mathf.Abs(dx) <= 2.6f && Mathf.Abs(dy) <= 20f) { a = 1f; coreWhite = 0.7f; }
                            if (dx > 0f && Mathf.Abs(dy - dx * 0.55f) <= 2.2f && dx <= 24f) a = 1f;
                            if (dx > 0f && Mathf.Abs(dy + dx * 0.55f) <= 2.2f && dx <= 24f) a = 1f;
                            if (dx < 0f && Mathf.Abs(dy) <= 2.4f && dx >= -24f) a = 1f;
                            break;

                        case "stardust_incubator":
                            if (d <= 6.5f) { a = 1f; coreWhite = 0.85f; }
                            if (Mathf.Abs(d - 18f) <= 1.8f) a = 0.65f;
                            if (Vector2.Distance(new Vector2(dx, dy), new Vector2(0f, 18f)) <= 4f ||
                                Vector2.Distance(new Vector2(dx, dy), new Vector2(-15.5f, -9f)) <= 4f ||
                                Vector2.Distance(new Vector2(dx, dy), new Vector2(15.5f, -9f)) <= 4f)
                            { a = 1f; coreWhite = 0.7f; }
                            break;

                        case "supernova_refraction":
                        case "evo_supernova_prism":
                            float ray = Mathf.Abs(Mathf.Sin(ang * 4f));
                            if (ray < 0.24f && d <= 25f) a = 1f;
                            if (d <= 8.5f) { a = 1f; coreWhite = 0.88f; }
                            break;

                        case "overclock_capacitor":
                            if (Mathf.Abs(dx + 16f) <= 2.5f && Mathf.Abs(dy) <= 18f) a = 0.95f;
                            if (Mathf.Abs(dx - 16f) <= 2.5f && Mathf.Abs(dy) <= 18f) a = 0.95f;
                            if (Mathf.Abs(dx - (dy > 0 ? 3f : -3f)) <= 3.0f && Mathf.Abs(dy) <= 16f) { a = 1f; coreWhite = 0.75f; }
                            if (Mathf.Abs(dy) <= 2.5f && Mathf.Abs(dx) <= 7f) { a = 1f; coreWhite = 0.75f; }
                            break;

                        case "all_in":
                            float dm = Mathf.Abs(dx) + Mathf.Abs(dy);
                            if (Mathf.Abs(dm - 22f) <= 3.0f) a = 1f;
                            if (dm <= 10f) { a = 1f; coreWhite = 0.65f; }
                            break;

                        case "resonance_overload":
                        case "evo_final_symphony":
                            if (Mathf.Abs(d - 22f) <= 2.8f && Mathf.Sin(ang * 3f) > -0.25f) a = 1f;
                            if (Mathf.Abs(d - 14f) <= 2.4f && Mathf.Sin(ang * 3f + 3.14f) > -0.25f) a = 0.95f;
                            if (d <= 7f) { a = 1f; coreWhite = 0.88f; }
                            break;

                        case "final_verdict":
                            if (Mathf.Abs(d - 19f) <= 2.4f) a = 1f;
                            if ((Mathf.Abs(dx) <= 2.0f || Mathf.Abs(dy) <= 2.0f) && d >= 6f && d <= 26f) a = 1f;
                            if (d <= 5.5f) { a = 1f; coreWhite = 0.9f; }
                            break;

                        case "glass_resonator":
                            float gd = Mathf.Abs(dx) * 1.15f + Mathf.Abs(dy) * 0.85f;
                            if (Mathf.Abs(gd - 22f) <= 2.6f) { a = 1f; coreWhite = 0.7f; }
                            if (gd < 19f && Mathf.Abs(dx - dy * 0.5f) <= 1.8f) { a = 0.9f; coreWhite = 0.95f; }
                            if (d <= 6f) { a = 1f; coreWhite = 0.95f; }
                            break;

                        case "quantum_dice":
                            float box = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
                            if (box <= 21f && box >= 17.5f) a = 1f;
                            // 6 glowing dice pips
                            float pip = Mathf.Min(
                                Mathf.Min(Vector2.Distance(new Vector2(dx, dy), new Vector2(-9f, -9f)), Vector2.Distance(new Vector2(dx, dy), new Vector2(9f, -9f))),
                                Mathf.Min(
                                    Mathf.Min(Vector2.Distance(new Vector2(dx, dy), new Vector2(-9f, 0f)), Vector2.Distance(new Vector2(dx, dy), new Vector2(9f, 0f))),
                                    Mathf.Min(Vector2.Distance(new Vector2(dx, dy), new Vector2(-9f, 9f)), Vector2.Distance(new Vector2(dx, dy), new Vector2(9f, 9f)))));
                            if (pip <= 3.2f) { a = 1f; coreWhite = 0.9f; }
                            break;

                        case "chain_cracker":
                            // 3 clustered radial micro-explosions
                            float s1 = Vector2.Distance(new Vector2(dx, dy), new Vector2(-8f, -6f));
                            float s2 = Vector2.Distance(new Vector2(dx, dy), new Vector2(9f, -4f));
                            float s3 = Vector2.Distance(new Vector2(dx, dy), new Vector2(0f, 9f));
                            float sm = Mathf.Min(s1, Mathf.Min(s2, s3));
                            if (Mathf.Abs(sm - 8.5f) <= 2.0f) a = 1f;
                            if (sm <= 4.0f) { a = 1f; coreWhite = 0.85f; }
                            break;

                        case "phase_laser":
                            // Piercing diagonal laser beam + reflection chevron
                            if (Mathf.Abs(dx - dy) <= 2.6f && Mathf.Abs(dx) <= 22f) { a = 1f; coreWhite = 0.90f; }
                            if (Mathf.Abs(dx + dy - 18f) <= 2.4f && dx >= -4f && dy >= -4f) a = 0.95f;
                            if (d <= 5.5f) { a = 1f; coreWhite = 1f; }
                            break;

                        case "square_matrix":
                            // Crisp nested axis-aligned pixel square wavefront
                            float sq = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
                            if (Mathf.Abs(sq - 21f) <= 2.4f) { a = 1f; coreWhite = 0.35f; }
                            if (Mathf.Abs(sq - 12f) <= 1.8f) { a = 0.88f; coreWhite = 0.70f; }
                            if (sq <= 4.5f) { a = 1f; coreWhite = 0.95f; }
                            break;

                        case "evo_tesseract_array":
                            // 4D Hypercube: outer square + inner rotated diamond + vertex struts
                            float tSq = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
                            float tDi = (Mathf.Abs(dx) + Mathf.Abs(dy)) * 0.72f;
                            if (Mathf.Abs(tSq - 22f) <= 2.4f) { a = 1f; coreWhite = 0.45f; }
                            if (Mathf.Abs(tDi - 15f) <= 2.2f) { a = 1f; coreWhite = 0.85f; }
                            if (Mathf.Abs(Mathf.Abs(dx) - Mathf.Abs(dy)) <= 1.6f && tSq >= 11f && tSq <= 22f) a = 0.85f;
                            if (d <= 5f) { a = 1f; coreWhite = 1f; }
                            break;

                        case "chord_tether":
                            // Two anchor nodes connected by a taut quantum string + perpendicular wave ticks
                            if (Mathf.Abs(dy) <= 2.0f && Mathf.Abs(dx) <= 20f) { a = 1f; coreWhite = 0.90f; }
                            if (Vector2.Distance(new Vector2(dx, dy), new Vector2(-19f, 0f)) <= 4.8f) { a = 1f; coreWhite = 0.85f; }
                            if (Vector2.Distance(new Vector2(dx, dy), new Vector2(19f, 0f)) <= 4.8f) { a = 1f; coreWhite = 0.85f; }
                            if (Mathf.Abs(Mathf.Abs(dy) - 9f) <= 1.4f && Mathf.Abs(dx) <= 13f) a = 0.55f;
                            break;

                        case "evo_celestial_harp":
                            // 5 parallel golden harmonic strings inside a resonant celestial arc
                            if (Mathf.Abs(d - 22f) <= 2.4f) { a = 0.92f; coreWhite = 0.35f; }
                            if (d <= 20f && (Mathf.Abs(dx) <= 1.4f || Mathf.Abs(Mathf.Abs(dx) - 7f) <= 1.3f || Mathf.Abs(Mathf.Abs(dx) - 14f) <= 1.3f))
                            { a = 1f; coreWhite = 0.88f; }
                            if (d <= 4.5f) { a = 1f; coreWhite = 1f; }
                            break;

                        case "orbital_boomerang":
                            // Curved crescent boomerang arc + orbiting phase dot
                            if (Mathf.Abs(d - 18f) <= 3.0f && ang > -1.0f && ang < 1.9f) { a = 1f; coreWhite = 0.72f; }
                            if (Vector2.Distance(new Vector2(dx, dy), new Vector2(-11f, -9f)) <= 4.2f) { a = 1f; coreWhite = 0.95f; }
                            break;

                        case "evo_binary_corona":
                            // 3 blazing 120-degree solar corona boomerang blades
                            float blade = Mathf.Sin(ang * 3f + d * 0.14f);
                            if (d >= 8f && d <= 24f && blade > 0.52f) { a = 1f; coreWhite = d < 14f ? 0.85f : 0.40f; }
                            if (d <= 6.5f) { a = 1f; coreWhite = 1f; }
                            break;

                        case "focus_lens":
                            // Biconvex optical lens with bright focal beam
                            float lensL = Vector2.Distance(new Vector2(dx, dy), new Vector2(-14f, 0f));
                            float lensR = Vector2.Distance(new Vector2(dx, dy), new Vector2(14f, 0f));
                            if (lensL <= 20f && lensR <= 20f && (lensL >= 17f || lensR >= 17f)) a = 1f;
                            if (Mathf.Abs(dy) <= 1.8f && Mathf.Abs(dx) <= 24f) { a = 1f; coreWhite = 0.85f; }
                            break;

                        case "phase_interferometer":
                            // Overlapping twin phase rings with blazing golden intersection core
                            float rA = Vector2.Distance(new Vector2(dx, dy), new Vector2(-8f, 0f));
                            float rB = Vector2.Distance(new Vector2(dx, dy), new Vector2(8f, 0f));
                            if (Mathf.Abs(rA - 15f) <= 2.2f || Mathf.Abs(rB - 15f) <= 2.2f) a = 1f;
                            if (Mathf.Abs(dx) <= 3.5f && Mathf.Abs(dy) <= 10f) { a = 1f; coreWhite = 0.92f; }
                            break;

                        case "base_pulse":
                            // Clean concentric starter pulse rings + bright core dot
                            if (Mathf.Abs(d - 20f) <= 2.2f || Mathf.Abs(d - 11f) <= 2.2f) a = 1f;
                            if (d <= 4.5f) { a = 1f; coreWhite = 0.95f; }
                            break;

                        case "evo_primordial_pulse":
                            // Radiant 12-ray Golden Genesis Sun + double halo
                            if (Mathf.Abs(d - 22f) <= 2.6f) { a = 1f; coreWhite = 0.55f; }
                            if (Mathf.Abs(Mathf.Sin(ang * 6f)) < 0.22f && d <= 25f) { a = 1f; coreWhite = 0.75f; }
                            if (d <= 9.5f) { a = 1f; coreWhite = 1.0f; }
                            break;

                        default:
                            float star = Mathf.Min(Mathf.Abs(dx), Mathf.Abs(dy)) + d * 0.25f;
                            if (star <= 8.5f && d <= 24f) a = 1f;
                            if (Mathf.Abs(Mathf.Abs(dx) + Mathf.Abs(dy) - 18f) <= 2.2f) a = Mathf.Max(a, 0.85f);
                            break;
                    }

                    if (a > 0.01f)
                    {
                        Color col = Color.Lerp(tint, Color.white, coreWhite);
                        col.a = a;
                        tex.SetPixel(x, y, col);
                    }
                }
            }

            var sprite = FinalizeSprite(tex, 64f);
            ModIconCache[modId] = sprite;
            return sprite;
        }

        /// <summary>Soft diagonal holographic sheen band for Balatro-style card hover shimmer.</summary>
        private static Sprite CreateDiagonalShimmerSprite()
        {
            const int w = 64;
            const int h = 64;
            var tex = MakePixelTexture(w, h);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float diag = Mathf.Abs((x / (float)w) - (y / (float)h));
                    if (diag < 0.24f)
                    {
                        float a = Mathf.Pow(1f - diag / 0.24f, 1.8f) * 0.42f;
                        tex.SetPixel(x, y, new Color(0.88f, 0.98f, 1f, a));
                    }
                }
            }
            return FinalizeSprite(tex, 64f);
        }

        private static Color BlendOver(Color dst, Color src)
        {
            float outA = src.a + dst.a * (1f - src.a);
            if (outA <= 0.0001f) return Color.clear;
            return new Color(
                (src.r * src.a + dst.r * dst.a * (1f - src.a)) / outA,
                (src.g * src.a + dst.g * dst.a * (1f - src.a)) / outA,
                (src.b * src.a + dst.b * dst.a * (1f - src.a)) / outA,
                outA
            );
        }

        /// <summary>Soft radial pixel-stepped glow halo for nodes.</summary>
        private static Sprite CreateSoftGlowHaloSprite()
        {
            const int size = 24;
            var tex = MakePixelTexture(size, size);
            float c = 11.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / 11.5f;
                    if (d < 1f)
                    {
                        float a = Mathf.Pow(1f - d, 2.2f) * 0.65f;
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
            }
            return FinalizeSprite(tex, 12f);
        }

        /// <summary>Delicate 96x96 precision dashed orbital scan ring for all field nodes.</summary>
        private static Sprite CreateNodeScanRingSprite()
        {
            const int size = 96;
            var tex = MakePixelTexture(size, size);
            float c = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (Mathf.Abs(d - 42f) > 1.35f) continue;

                    float deg = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    if (deg < 0f) deg += 360f;
                    // 4 delicate 52-degree scanner arcs with 38-degree gaps
                    float mod = deg % 90f;
                    if (mod >= 19f && mod <= 71f)
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, 0.85f));
                }
            }
            return FinalizeSprite(tex, 100f);
        }

        private static Sprite CreateSquareSprite(int size, float ppu)
        {
            var tex = MakePixelTexture(size, size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, Color.white);
            return FinalizeSprite(tex, ppu);
        }

        private static Sprite CreateCrossSprite()
        {
            const int size = 7;
            var tex = MakePixelTexture(size, size);
            for (int i = 0; i < size; i++)
            {
                float alpha = (i == 0 || i == size - 1) ? 0.55f : 1f;
                tex.SetPixel(3, i, new Color(1f, 1f, 1f, alpha));
                tex.SetPixel(i, 3, new Color(1f, 1f, 1f, alpha));
            }
            tex.SetPixel(2, 2, new Color(1f, 1f, 1f, 0.7f));
            tex.SetPixel(4, 2, new Color(1f, 1f, 1f, 0.7f));
            tex.SetPixel(2, 4, new Color(1f, 1f, 1f, 0.7f));
            tex.SetPixel(4, 4, new Color(1f, 1f, 1f, 0.7f));
            return FinalizeSprite(tex, 14f);
        }

        private static Sprite CreateFilledCircleSprite(int size, float ppu)
        {
            var tex = MakePixelTexture(size, size);
            float c = (size - 1) * 0.5f;
            float r = size * 0.48f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    if (d <= r)
                    {
                        float a = Mathf.Clamp01(1f - (d / r) * 0.35f);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
            }
            return FinalizeSprite(tex, ppu);
        }

        private static Sprite CreateBeveled9Slice(int size, int borderPx, Color fill, Color borderColor)
        {
            var tex = MakePixelTexture(size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool cornerCut =
                        (x == 0 && y == 0) || (x == 0 && y == size - 1) ||
                        (x == size - 1 && y == 0) || (x == size - 1 && y == size - 1);
                    if (cornerCut) continue;

                    bool outerEdge = x == 0 || y == 0 || x == size - 1 || y == size - 1;
                    bool innerEdge = x == 1 || y == 1 || x == size - 2 || y == size - 2;

                    if (outerEdge)
                        tex.SetPixel(x, y, borderColor);
                    else if (innerEdge)
                        tex.SetPixel(x, y, new Color(borderColor.r, borderColor.g, borderColor.b, 0.28f));
                    else
                        tex.SetPixel(x, y, fill);
                }
            }
            return FinalizeSprite(tex, 16f, new Vector4(borderPx, borderPx, borderPx, borderPx));
        }

        /// <summary>High-res crisp 128x36 chamfered neon capsule (2px sleek rim + dark glass core).</summary>
        private static Sprite CreateCapsulePill9Slice()
        {
            const int w = 128;
            const int h = 36;
            var tex = MakePixelTexture(w, h);
            const int cut = 9; // Clean 45-deg sci-fi chamfered ends

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int dx = Mathf.Min(x, w - 1 - x);
                    int dy = Mathf.Min(y, h - 1 - y);
                    int diag = dx + dy;
                    if (diag < cut) continue;

                    bool outerRim = (dx <= 1) || (dy <= 1) || (diag <= cut + 1);
                    bool innerHighlight = (y == h - 3 && dx > cut) || (y == 2 && dx > cut);

                    if (outerRim)
                        tex.SetPixel(x, y, Color.white);
                    else if (innerHighlight)
                        tex.SetPixel(x, y, new Color(0.95f, 0.95f, 0.95f, 0.28f));
                    else
                        tex.SetPixel(x, y, new Color(0.18f, 0.08f, 0.16f, 0.94f));
                }
            }
            return FinalizeSprite(tex, 100f, new Vector4(16, 8, 16, 8));
        }

        /// <summary>Crisp 48x48 recessed tech socket with thin 1px border & corner notches.</summary>
        private static Sprite CreateRecessedSlotSprite()
        {
            const int size = 48;
            var tex = MakePixelTexture(size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dx = Mathf.Min(x, size - 1 - x);
                    int dy = Mathf.Min(y, size - 1 - y);
                    if (dx + dy < 3) continue; // Crisp 3px chamfered corners

                    bool outer = (dx == 0) || (dy == 0) || (dx + dy == 3);
                    bool innerRim = (dx == 1) || (dy == 1) || (dx + dy == 4);

                    if (outer)
                        tex.SetPixel(x, y, Color.white);
                    else if (innerRim)
                        tex.SetPixel(x, y, new Color(0.02f, 0.04f, 0.08f, 0.96f));
                    else
                        tex.SetPixel(x, y, new Color(0.04f, 0.06f, 0.11f, 0.90f));
                }
            }
            return FinalizeSprite(tex, 100f, new Vector4(8, 8, 8, 8));
        }

        /// <summary>Crisp 128x128 neon pixel hollow square wavefront sprite for Advanced Weapon 【方波矩阵】 & 【超立方共振阵】.</summary>
        private static Sprite CreateSquareWaveVfxSprite()
        {
            const int size = 128;
            var tex = MakePixelTexture(size, size);
            tex.filterMode = FilterMode.Point;
            float c = (size - 1) * 0.5f;
            float rimRadius = size * 0.43f; // Matches WaveInstance's 0.86 diameter factor cleanly!

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - c);
                    float dy = Mathf.Abs(y - c);
                    float boxDist = Mathf.Max(dx, dy);
                    float delta = Mathf.Abs(boxDist - rimRadius);

                    if (delta <= 1.6f)
                    {
                        bool corner = dx >= rimRadius - 5f && dy >= rimRadius - 5f;
                        tex.SetPixel(x, y, corner ? Color.white : new Color(0.92f, 0.98f, 1f, 1f));
                    }
                    else if (delta <= 5.5f)
                    {
                        float glow = 1f - (delta - 1.6f) / 3.9f;
                        tex.SetPixel(x, y, new Color(0.70f, 0.95f, 1f, glow * glow * 0.52f));
                    }
                }
            }
            return FinalizeSprite(tex, 25f);
        }
    }
}

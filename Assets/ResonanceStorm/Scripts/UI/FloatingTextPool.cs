using UnityEngine;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// Pooled floating English combat/score text with smart nearby coalescing:
    /// - Merges rapid nearby "+score" and "RESONANCE! +Nx" popups so waves are never obscured
    /// - Compact 16px standard font with radial fan-out scatter & snappy 0.54s fade
    /// - Large glowing 28px hero treatment reserved for SINGULARITY events
    /// </summary>
    public class FloatingTextPool : MonoBehaviour
    {
        public static FloatingTextPool Instance { get; private set; }

        private const int PoolSize = 48;

        private struct Popup
        {
            public GameObject Go;
            public RectTransform Rect;
            public Text Label;
            public Vector2 Velocity;
            public Color BaseColor;
            public float Age;
            public float Life;
            public float BaseScale;
            public bool IsHero;
            public bool IsNumericScore;
            public int NumericSum;
            public bool IsResonance;
            public int ResonanceCount;
            public bool Active;
        }

        private Popup[] _pool;
        private int _cursor;
        private Camera _worldCam;
        private Camera _uiCam;
        private RectTransform _canvasRect;

        // Per-frame non-hero spawn throttle (max 3/frame so massive explosions never turn into unreadable soup)
        private int _lastSpawnFrame = -1;
        private int _spawnsThisFrame;

        // Exclusive Single-Channel Center Hero Banner (with 0.08s slide-up exit handoff so 2 banners NEVER overlap!)
        private struct HeroBannerSlot
        {
            public GameObject Go;
            public RectTransform Rect;
            public CanvasGroup Group;
            public Image StripBg;
            public Text Label;
            public bool Active;
            public bool ExitingFast;
            public float Age;
            public Vector2 BasePos;
        }
        private readonly HeroBannerSlot[] _banners = new HeroBannerSlot[2];
        private int _currentBannerIdx = -1;
        private Sprite _bannerGradSprite;

        public void Initialize(Camera worldCamera, Camera uiCamera, RectTransform parentCanvasRect)
        {
            Instance = this;
            _worldCam = worldCamera;
            _uiCam = uiCamera;
            _canvasRect = parentCanvasRect;
            PixelAssetFactory.EnsureInitialized();

            _pool = new Popup[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                var go = new GameObject($"FloatTxt_{i}");
                go.layer = 5;
                go.transform.SetParent(transform, false);
                var rect = go.AddComponent<RectTransform>();
                rect.sizeDelta = new Vector2(260f, 44f);

                var txt = go.AddComponent<Text>();
                PixelAssetFactory.StylePixelText(txt, 16, Color.white, TextAnchor.MiddleCenter);
                txt.horizontalOverflow = HorizontalWrapMode.Overflow;
                txt.verticalOverflow = VerticalWrapMode.Overflow;

                go.SetActive(false);
                _pool[i] = new Popup { Go = go, Rect = rect, Label = txt, Active = false };
            }

            BuildHeroBanners();
        }

        private void BuildHeroBanners()
        {
            // Horizontal fade-out dark contrast strip (#05080D alpha 0.84 at center, 0 at ends)
            const int w = 64;
            var tex = new Texture2D(w, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < w; x++)
            {
                float nx = Mathf.Abs((x / (float)(w - 1)) * 2f - 1f); // 0 at center, 1 at edge
                float a = Mathf.Clamp01(1f - Mathf.Pow(nx, 2.2f)) * 0.84f;
                Color c = new Color(0.020f, 0.031f, 0.051f, a);
                tex.SetPixel(x, 0, c);
                tex.SetPixel(x, 1, c);
            }
            tex.Apply();
            _bannerGradSprite = Sprite.Create(tex, new Rect(0, 0, w, 2), new Vector2(0.5f, 0.5f), 100f);

            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject($"HeroCenterBanner_{i}", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
                go.layer = 5;
                var r = go.GetComponent<RectTransform>();
                r.SetParent(transform, false);
                r.anchorMin = new Vector2(0.5f, 0.5f);
                r.anchorMax = new Vector2(0.5f, 0.5f);
                r.pivot = new Vector2(0.5f, 0.5f);
                r.anchoredPosition = new Vector2(115f, 42f);
                r.sizeDelta = new Vector2(680f, 54f);

                var cg = go.GetComponent<CanvasGroup>();
                cg.blocksRaycasts = false;
                cg.interactable = false;

                var bg = go.GetComponent<Image>();
                bg.sprite = _bannerGradSprite;
                bg.color = Color.white;
                bg.raycastTarget = false;

                var tGo = new GameObject("BannerTxt", typeof(RectTransform), typeof(Text));
                tGo.layer = 5;
                var tr = tGo.GetComponent<RectTransform>();
                tr.SetParent(r, false);
                tr.anchorMin = Vector2.zero;
                tr.anchorMax = Vector2.one;
                tr.offsetMin = Vector2.zero;
                tr.offsetMax = Vector2.zero;
                var txt = tGo.GetComponent<Text>();
                PixelAssetFactory.StylePixelText(txt, 24, Color.white, TextAnchor.MiddleCenter);
                txt.fontStyle = FontStyle.Bold;
                txt.horizontalOverflow = HorizontalWrapMode.Overflow;
                txt.raycastTarget = false;

                go.SetActive(false);
                _banners[i] = new HeroBannerSlot
                {
                    Go = go,
                    Rect = r,
                    Group = cg,
                    StripBg = bg,
                    Label = txt,
                    Active = false,
                    BasePos = new Vector2(115f, 42f)
                };
            }
        }

        /// <summary>
        /// Exclusive Single-Channel Center Hero Banner:
        /// Only 1 banner allowed at a time; incoming banner pushes the old one up & out in 0.08s,
        /// then slams in (Scale 1.3 -> 1.0, 0.12s EaseOutExpo), holds 1.0s, and collapses horizontally!
        /// </summary>
        public void ShowHeroBanner(string message, Color color)
        {
            if (_banners[0].Go == null || string.IsNullOrEmpty(message)) return;

            // Push currently active banner into 0.08s fast upward slide-out
            if (_currentBannerIdx >= 0 && _banners[_currentBannerIdx].Active)
            {
                _banners[_currentBannerIdx].ExitingFast = true;
                _banners[_currentBannerIdx].Age = 0f;
            }

            int nextIdx = (_currentBannerIdx == 0) ? 1 : 0;
            _currentBannerIdx = nextIdx;

            ref HeroBannerSlot b = ref _banners[nextIdx];
            b.Active = true;
            b.ExitingFast = false;
            b.Age = 0f;
            b.Label.text = message;
            b.Label.color = new Color(Mathf.Clamp01(color.r), Mathf.Clamp01(color.g), Mathf.Clamp01(color.b), 1f);
            b.Rect.anchoredPosition = b.BasePos;
            b.Rect.localScale = new Vector3(1.3f, 1.3f, 1f);
            b.Group.alpha = 1f;
            b.Go.SetActive(true);
            b.Rect.SetAsLastSibling();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SpawnText(Vector2 worldPos, string message, Color color, float scale = 1f, bool isHero = false)
        {
            if (_pool == null || _worldCam == null || _canvasRect == null) return;

            // Route all hero center announcements to the exclusive single-channel Hero Banner (zero overlap!)
            if (isHero)
            {
                ShowHeroBanner(message, color);
                return;
            }

            Vector3 vp = _worldCam.WorldToViewportPoint(new Vector3(worldPos.x, worldPos.y, 0f));
            Vector2 localPos = new Vector2(
                (vp.x - 0.5f) * _canvasRect.rect.width,
                (vp.y - 0.5f) * _canvasRect.rect.height
            );

            // Smart coalescing: merge nearby "+score" or "RESONANCE!" popups within 0.18s to avoid text clutter
            int numVal = 0;
            bool isNumScore = message.Length > 1 && message[0] == '+' && int.TryParse(message.Substring(1), out numVal);
            bool isResonance = message.StartsWith("RESONANCE!");

            if (isNumScore && TryMergeNearbyScore(localPos, numVal)) return;
            if (isResonance && TryMergeNearbyResonance(localPos)) return;

            // Hard per-frame throttle: max 3 non-hero popups per frame to prevent explosion center soup!
            if (Time.frameCount != _lastSpawnFrame)
            {
                _lastSpawnFrame = Time.frameCount;
                _spawnsThisFrame = 0;
            }
            if (_spawnsThisFrame >= 3) return;
            _spawnsThisFrame++;

            ref Popup p = ref Alloc();
            p.Active = true;
            p.Age = 0f;
            p.IsHero = false;
            p.IsNumericScore = isNumScore;
            p.NumericSum = isNumScore ? numVal : 0;
            p.IsResonance = isResonance;
            p.ResonanceCount = isResonance ? 1 : 0;
            p.Life = 0.54f;
            p.BaseScale = scale;
            p.BaseColor = new Color(Mathf.Clamp01(color.r), Mathf.Clamp01(color.g), Mathf.Clamp01(color.b), 1f);

            p.Label.fontSize = 16;
            float fanAngle = Random.Range(-65f, 65f) * Mathf.Deg2Rad;
            float speed = Random.Range(95f, 150f);
            p.Velocity = new Vector2(Mathf.Sin(fanAngle) * speed, Mathf.Cos(fanAngle) * speed);
            // ±25px random horizontal offset + radial scatter so rapid combo popups never pile up
            Vector2 scatter = new Vector2(Random.Range(-25f, 25f), Random.Range(10f, 28f));
            p.Rect.anchoredPosition = localPos + scatter;

            p.Label.text = message;
            p.Label.color = p.BaseColor;
            p.Rect.localScale = Vector3.one * (scale * 1.28f);
            p.Go.SetActive(true);
        }

        private bool TryMergeNearbyScore(Vector2 localPos, int addValue)
        {
            for (int i = 0; i < PoolSize; i++)
            {
                ref Popup p = ref _pool[i];
                if (!p.Active || !p.IsNumericScore || p.Age > 0.18f) continue;
                if (Vector2.SqrMagnitude(p.Rect.anchoredPosition - localPos) <= 78f * 78f)
                {
                    p.NumericSum += addValue;
                    p.Label.text = $"+{p.NumericSum}";
                    p.Age = 0f; // Refresh slightly & pop scale
                    p.BaseScale = Mathf.Min(1.32f, p.BaseScale + 0.08f);
                    p.Rect.localScale = Vector3.one * (p.BaseScale * 1.35f);
                    return true;
                }
            }
            return false;
        }

        private bool TryMergeNearbyResonance(Vector2 localPos)
        {
            for (int i = 0; i < PoolSize; i++)
            {
                ref Popup p = ref _pool[i];
                if (!p.Active || !p.IsResonance || p.Age > 0.22f) continue;
                if (Vector2.SqrMagnitude(p.Rect.anchoredPosition - localPos) <= 110f * 110f)
                {
                    p.ResonanceCount++;
                    p.Label.text = $"RESONANCE! +{p.ResonanceCount}x";
                    p.Age = 0f;
                    p.BaseScale = Mathf.Min(1.42f, p.BaseScale + 0.08f);
                    p.Rect.localScale = Vector3.one * (p.BaseScale * 1.38f);
                    return true;
                }
            }
            return false;
        }

        private void Update()
        {
            if (_pool == null) return;
            float dt = Time.unscaledDeltaTime;

            for (int i = 0; i < PoolSize; i++)
            {
                if (!_pool[i].Active) continue;

                ref Popup p = ref _pool[i];
                p.Age += dt;
                if (p.Age >= p.Life)
                {
                    p.Active = false;
                    p.Go.SetActive(false);
                    continue;
                }

                float t = p.Age / p.Life;
                float drag = p.IsHero ? 2.8f : 4.2f;
                p.Velocity *= Mathf.Exp(-drag * dt);
                p.Rect.anchoredPosition += p.Velocity * dt;

                float s;
                if (t < 0.14f)
                    s = Mathf.Lerp(p.BaseScale * 1.32f, p.BaseScale, t / 0.14f);
                else if (t < 0.55f)
                    s = p.BaseScale;
                else
                    s = Mathf.Lerp(p.BaseScale, p.BaseScale * 0.72f, (t - 0.55f) / 0.45f);
                p.Rect.localScale = Vector3.one * s;

                Color c = p.BaseColor;
                c.a = t < 0.48f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.48f) / 0.52f);
                p.Label.color = c;
            }

            // Update Exclusive Single-Channel Center Hero Banners
            for (int i = 0; i < _banners.Length; i++)
            {
                if (!_banners[i].Active) continue;
                ref HeroBannerSlot b = ref _banners[i];
                b.Age += dt;

                if (b.ExitingFast)
                {
                    // 0.08s rapid upward slide + fade out when superseded by a newer banner
                    float p = Mathf.Clamp01(b.Age / 0.08f);
                    b.Rect.anchoredPosition = b.BasePos + new Vector2(0f, p * 32f);
                    b.Group.alpha = 1f - p;
                    if (p >= 1f)
                    {
                        b.Active = false;
                        b.Go.SetActive(false);
                    }
                    continue;
                }

                // Stage 1 (0.00-0.12s): Slam-In Scale 1.3 -> 1.0 (EaseOutExpo)
                // Stage 2 (0.12-1.12s): Hold 1.0s
                // Stage 3 (1.12-1.26s): Horizontal collapse ScaleX 1.0 -> 0.0
                if (b.Age < 0.12f)
                {
                    float p = UiMotionFX.EaseOutExpo(b.Age / 0.12f);
                    float s = Mathf.Lerp(1.3f, 1.0f, p);
                    b.Rect.localScale = new Vector3(s, s, 1f);
                    b.Group.alpha = Mathf.Clamp01(b.Age / 0.05f);
                }
                else if (b.Age < 1.12f)
                {
                    b.Rect.localScale = Vector3.one;
                    b.Group.alpha = 1f;
                }
                else if (b.Age < 1.26f)
                {
                    float p = Mathf.Clamp01((b.Age - 1.12f) / 0.14f);
                    float sx = Mathf.Lerp(1f, 0.01f, p * p);
                    b.Rect.localScale = new Vector3(sx, 1f, 1f);
                    b.Group.alpha = 1f - p;
                }
                else
                {
                    b.Active = false;
                    b.Go.SetActive(false);
                }
            }
        }

        private ref Popup Alloc()
        {
            for (int i = 0; i < PoolSize; i++)
            {
                int idx = (_cursor + i) % PoolSize;
                if (!_pool[idx].Active)
                {
                    _cursor = (idx + 1) % PoolSize;
                    return ref _pool[idx];
                }
            }
            int fallback = _cursor;
            _cursor = (_cursor + 1) % PoolSize;
            return ref _pool[fallback];
        }
    }
}

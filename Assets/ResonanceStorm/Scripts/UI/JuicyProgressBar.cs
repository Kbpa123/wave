using UnityEngine;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// Large glowing score readout + sleek dual-layer delayed energy bar
    /// designed for the Balatro-style left tactical console.
    /// </summary>
    public class JuicyProgressBar : MonoBehaviour
    {
        private RectTransform _ghostFill;
        private RectTransform _mainFill;
        private Image _mainFillImg;
        private Text _headerLabel;
        private Text _scoreBigLabel;
        private Text _targetSubLabel;

        public RectTransform ScoreTextRect => _scoreBigLabel != null ? _scoreBigLabel.rectTransform : null;

        private float _targetRatio;
        private float _displayRatio;
        private bool _exceededTarget;
        private RectTransform _rootRect;
        private float _sparkTimer;

        private struct UiSpark
        {
            public RectTransform Rect;
            public Image Img;
            public Vector2 Vel;
            public float Age;
            public float Life;
            public bool Active;
        }
        private UiSpark[] _sparks;
        private int _sparkCursor;

        private static readonly Color NeonCyan = new Color(0.14f, 0.88f, 1f, 1f);
        private static readonly Color OverflowGold = new Color(1f, 0.72f, 0.14f, 1f);
        private static readonly Color BlazingAmber = new Color(1f, 0.86f, 0.28f, 1f);

        public void Build(RectTransform consoleParent)
        {
            PixelAssetFactory.EnsureInitialized();

            var root = GetComponent<RectTransform>();
            _rootRect = root;
            root.SetParent(consoleParent, false);
            root.anchorMin = new Vector2(0.5f, 1f);
            root.anchorMax = new Vector2(0.5f, 1f);
            root.pivot = new Vector2(0.5f, 1f);
            root.anchoredPosition = new Vector2(-17f, -30f);
            root.sizeDelta = new Vector2(174f, 92f);

            // Micro header
            var hdrGo = new GameObject("ScoreHeader", typeof(RectTransform), typeof(Text));
            hdrGo.layer = 5;
            var hdrRect = hdrGo.GetComponent<RectTransform>();
            hdrRect.SetParent(root, false);
            hdrRect.anchorMin = new Vector2(0.5f, 1f);
            hdrRect.anchorMax = new Vector2(0.5f, 1f);
            hdrRect.pivot = new Vector2(0.5f, 1f);
            hdrRect.anchoredPosition = Vector2.zero;
            hdrRect.sizeDelta = new Vector2(194f, 18f);
            var hdrTxt = hdrGo.GetComponent<Text>();
            _headerLabel = hdrTxt;
            PixelAssetFactory.StylePixelText(hdrTxt, 12, new Color(0.45f, 0.78f, 0.92f, 0.88f));
            hdrTxt.text = "RESONANCE SCORE";

            // Big glowing current score number
            var bigGo = new GameObject("BigScore", typeof(RectTransform), typeof(Text));
            bigGo.layer = 5;
            var bigRect = bigGo.GetComponent<RectTransform>();
            bigRect.SetParent(root, false);
            bigRect.anchorMin = new Vector2(0.5f, 1f);
            bigRect.anchorMax = new Vector2(0.5f, 1f);
            bigRect.pivot = new Vector2(0.5f, 1f);
            bigRect.anchoredPosition = new Vector2(0f, -20f);
            bigRect.sizeDelta = new Vector2(196f, 36f);
            _scoreBigLabel = bigGo.GetComponent<Text>();
            PixelAssetFactory.StylePixelText(_scoreBigLabel, 28, Color.white);
            _scoreBigLabel.text = "0";

            // Target subtitle
            var subGo = new GameObject("TargetScore", typeof(RectTransform), typeof(Text));
            subGo.layer = 5;
            var subRect = subGo.GetComponent<RectTransform>();
            subRect.SetParent(root, false);
            subRect.anchorMin = new Vector2(0.5f, 1f);
            subRect.anchorMax = new Vector2(0.5f, 1f);
            subRect.pivot = new Vector2(0.5f, 1f);
            subRect.anchoredPosition = new Vector2(0f, -56f);
            subRect.sizeDelta = new Vector2(196f, 20f);
            _targetSubLabel = subGo.GetComponent<Text>();
            PixelAssetFactory.StylePixelText(_targetSubLabel, 13, new Color(0.68f, 0.82f, 0.95f, 0.9f));
            _targetSubLabel.text = "TARGET  300";

            // Sleek dual-layer energy bar
            var barFrameGo = new GameObject("BarFrame", typeof(RectTransform), typeof(Image));
            barFrameGo.layer = 5;
            var frameRect = barFrameGo.GetComponent<RectTransform>();
            frameRect.SetParent(root, false);
            frameRect.anchorMin = new Vector2(0.5f, 0f);
            frameRect.anchorMax = new Vector2(0.5f, 0f);
            frameRect.pivot = new Vector2(0.5f, 0f);
            frameRect.anchoredPosition = new Vector2(0f, 2f);
            frameRect.sizeDelta = new Vector2(172f, 14f);

            var bg = barFrameGo.GetComponent<Image>();
            bg.sprite = PixelAssetFactory.Panel9SliceSprite;
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 6.5f;
            bg.color = Color.white;

            var trackGo = new GameObject("Track", typeof(RectTransform));
            trackGo.layer = 5;
            var track = trackGo.GetComponent<RectTransform>();
            track.SetParent(frameRect, false);
            track.anchorMin = Vector2.zero;
            track.anchorMax = Vector2.one;
            track.offsetMin = new Vector2(5f, 4f);
            track.offsetMax = new Vector2(-5f, -4f);

            var ghostGo = new GameObject("GhostBar", typeof(RectTransform), typeof(Image));
            ghostGo.layer = 5;
            _ghostFill = ghostGo.GetComponent<RectTransform>();
            _ghostFill.SetParent(track, false);
            _ghostFill.anchorMin = Vector2.zero;
            _ghostFill.anchorMax = new Vector2(0f, 1f);
            _ghostFill.offsetMin = Vector2.zero;
            _ghostFill.offsetMax = Vector2.zero;
            var ghostImg = ghostGo.GetComponent<Image>();
            ghostImg.sprite = PixelAssetFactory.PixelSquareSprite;
            ghostImg.color = new Color(1f, 1f, 1f, 0.92f);

            var mainGo = new GameObject("MainBar", typeof(RectTransform), typeof(Image));
            mainGo.layer = 5;
            _mainFill = mainGo.GetComponent<RectTransform>();
            _mainFill.SetParent(track, false);
            _mainFill.anchorMin = Vector2.zero;
            _mainFill.anchorMax = new Vector2(0f, 1f);
            _mainFill.offsetMin = Vector2.zero;
            _mainFill.offsetMax = Vector2.zero;
            _mainFillImg = mainGo.GetComponent<Image>();
            _mainFillImg.sprite = PixelAssetFactory.PixelSquareSprite;
            _mainFillImg.color = NeonCyan;

            // Pool of tiny rising golden pixel sparks for Target-Cleared overdrive mode
            _sparks = new UiSpark[16];
            for (int i = 0; i < _sparks.Length; i++)
            {
                var sGo = new GameObject($"ScoreSpark_{i}", typeof(RectTransform), typeof(Image));
                sGo.layer = 5;
                var sr = sGo.GetComponent<RectTransform>();
                sr.SetParent(root, false);
                sr.sizeDelta = new Vector2(4f, 4f);
                var si = sGo.GetComponent<Image>();
                si.sprite = PixelAssetFactory.PixelSquareSprite;
                si.raycastTarget = false;
                sGo.SetActive(false);
                _sparks[i] = new UiSpark { Rect = sr, Img = si, Active = false };
            }

            GameEvents.OnScoreChanged += HandleScoreChanged;
            GameEvents.OnRoundStarted += HandleRoundStarted;
            GameEvents.OnTargetCleared += HandleTargetCleared;
        }

        private void OnDestroy()
        {
            GameEvents.OnScoreChanged -= HandleScoreChanged;
            GameEvents.OnRoundStarted -= HandleRoundStarted;
            GameEvents.OnTargetCleared -= HandleTargetCleared;
        }

        private void HandleTargetCleared()
        {
            if (_exceededTarget) return;
            _exceededTarget = true;
            _targetRatio = 1f;
            if (_ghostFill != null) _ghostFill.anchorMax = new Vector2(1f, 1f);
            if (_mainFillImg != null) _mainFillImg.color = OverflowGold;
            if (_scoreBigLabel != null) _scoreBigLabel.color = OverflowGold;
            if (_targetSubLabel != null && GameManager.Instance != null && !GameManager.Instance.IsBossRound)
                _targetSubLabel.text = "★ 完美全清 +4$ ★";
        }

        private void HandleRoundStarted(int round)
        {
            _targetRatio = 0f;
            _displayRatio = 0f;
            _exceededTarget = false;
            if (_ghostFill != null) _ghostFill.anchorMax = new Vector2(0f, 1f);
            if (_mainFill != null) _mainFill.anchorMax = new Vector2(0f, 1f);
            if (_mainFillImg != null) _mainFillImg.color = NeonCyan;
            if (_scoreBigLabel != null) _scoreBigLabel.color = Color.white;
            if (_headerLabel != null)
            {
                bool isBoss = GameManager.Instance != null && GameManager.Instance.IsBossRound;
                _headerLabel.text = round == 0 ? "TUTORIAL" : (isBoss ? "BOSS SHIELD DMG" : "ENERGY HARVEST");
                _headerLabel.color = isBoss ? new Color(1f, 0.45f, 0.55f, 0.95f) : new Color(0.45f, 0.78f, 0.92f, 0.88f);
            }
        }

        private void HandleScoreChanged(double current, double target)
        {
            if (_scoreBigLabel != null)
            {
                string formatted = ScoreFormatter.Format(current);
                _scoreBigLabel.text = formatted;
                _scoreBigLabel.fontSize = formatted.Length >= 8 ? 22 : (formatted.Length >= 6 ? 24 : 28);
            }

            bool isTutorial = GameManager.Instance != null && GameManager.Instance.Round == 0;
            if (target <= 0)
            {
                // Farming Round (no TargetScore elimination): fill bar gently with harvest energy!
                if (isTutorial)
                {
                    _targetRatio = 0f;
                    if (_ghostFill != null) _ghostFill.anchorMax = new Vector2(0f, 1f);
                    if (_targetSubLabel != null) _targetSubLabel.text = "PRACTICE MODE";
                }
                else
                {
                    double farmRef = 3000.0 * System.Math.Pow(4.0, Mathf.Max(0, (GameManager.Instance != null ? GameManager.Instance.CurrentAct : 1) - 1));
                    _targetRatio = _exceededTarget ? 1f : Mathf.Clamp01((float)(current / farmRef));
                    if (_ghostFill != null) _ghostFill.anchorMax = new Vector2(_targetRatio, 1f);
                    if (_targetSubLabel != null && !_exceededTarget)
                    {
                        bool isElite = GameManager.Instance != null && GameManager.Instance.IsEliteRound;
                        _targetSubLabel.text = isElite ? "★ 精英奇点 · 赏金翻倍" : "清场发育 · 左波/右信标";
                    }
                }
                return;
            }

            // Boss Round: shows Laser Damage vs Current Layer Shield HP!
            float ratio = Mathf.Clamp01((float)(current / target));
            _targetRatio = ratio;
            if (_ghostFill != null)
                _ghostFill.anchorMax = new Vector2(_targetRatio, 1f);

            string tStr = ScoreFormatter.Format(target);
            if (_targetSubLabel != null)
            {
                int remL = BossReactorController.Instance != null ? BossReactorController.Instance.RemainingLayers : 1;
                int totL = BossReactorController.Instance != null ? BossReactorController.Instance.TotalLayers : 1;
                _targetSubLabel.text = remL <= 0 ? "REACTOR SHATTERED ★" : $"L{remL}/{totL} · {tStr}";
            }

            if (!_exceededTarget && current >= target)
            {
                _exceededTarget = true;
                if (_mainFillImg != null) _mainFillImg.color = OverflowGold;
                if (_scoreBigLabel != null) _scoreBigLabel.color = OverflowGold;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_mainFill != null)
            {
                _displayRatio = Mathf.Lerp(_displayRatio, _targetRatio, 1f - Mathf.Exp(-8.5f * dt));
                _mainFill.anchorMax = new Vector2(_displayRatio, 1f);
            }

            // Blazing gold-orange overdrive pulse & rising pixel sparks once TARGET is cleared
            if (_exceededTarget)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);
                if (_scoreBigLabel != null) _scoreBigLabel.color = Color.Lerp(OverflowGold, BlazingAmber, pulse);
                if (_mainFillImg != null) _mainFillImg.color = Color.Lerp(OverflowGold, BlazingAmber, pulse);

                _sparkTimer -= dt;
                if (_sparkTimer <= 0f)
                {
                    _sparkTimer = 0.085f;
                    EmitOverdriveSpark();
                }
            }

            if (_sparks != null)
            {
                for (int i = 0; i < _sparks.Length; i++)
                {
                    if (!_sparks[i].Active) continue;
                    ref UiSpark s = ref _sparks[i];
                    s.Age += dt;
                    if (s.Age >= s.Life)
                    {
                        s.Active = false;
                        s.Rect.gameObject.SetActive(false);
                        continue;
                    }
                    float t = s.Age / s.Life;
                    s.Rect.anchoredPosition += s.Vel * dt;
                    Color c = Color.Lerp(BlazingAmber, OverflowGold, t);
                    c.a = 1f - t;
                    s.Img.color = c;
                }
            }
        }

        private void EmitOverdriveSpark()
        {
            if (_sparks == null) return;
            ref UiSpark s = ref _sparks[_sparkCursor];
            _sparkCursor = (_sparkCursor + 1) % _sparks.Length;
            s.Active = true;
            s.Age = 0f;
            s.Life = Random.Range(0.45f, 0.78f);
            s.Vel = new Vector2(Random.Range(-18f, 18f), Random.Range(32f, 64f));
            s.Rect.anchoredPosition = new Vector2(Random.Range(-82f, 82f), Random.Range(-36f, 18f));
            s.Img.color = BlazingAmber;
            s.Rect.gameObject.SetActive(true);
        }
    }
}

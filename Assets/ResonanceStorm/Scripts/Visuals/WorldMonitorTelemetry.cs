using UnityEngine;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// Retro pixel-art WorldSpace CRT telemetry etched directly into the 640x360 pixel viewport
    /// behind all nodes and waves (Z = +1.8, sortingOrder = -5), tucked neatly inside the 4 corner brackets.
    /// </summary>
    public class WorldMonitorTelemetry : MonoBehaviour
    {
        private Camera _worldCam;
        private Canvas _canvas;

        private Text _topLeftTxt;
        private Text _topRightTxt;
        private Text _botLeftTxt;
        private Text _botRightTxt;

        private float _currentMult = 1f;
        private float _refreshTimer;
        private int _animTick;
        private Color _currentColor = new Color(0.28f, 0.88f, 1.00f, 0.46f);
        private Color _targetColor = new Color(0.28f, 0.88f, 1.00f, 0.46f);

        private static readonly string[] SignalFrames = { "|", "||", "|||", "||", "|" };
        private static readonly string[] SyncFrames   = { "[*--]", "[-*-]", "[--*]", "[-*-]" };

        public void Initialize(Camera worldCam, Rect arenaBounds)
        {
            _worldCam = worldCam;
            PixelAssetFactory.EnsureInitialized();

            // WorldSpace Canvas rendered by Main Camera (Default layer 0) into the 640x360 pixel RT,
            // sitting strictly BEHIND nodes (Z = 0) and waves!
            var canvasGo = new GameObject("WorldCRT_TelemetryCanvas", typeof(RectTransform), typeof(Canvas));
            canvasGo.layer = 0;
            canvasGo.transform.SetParent(transform, false);
            canvasGo.transform.position = new Vector3(arenaBounds.center.x, arenaBounds.center.y, 1.8f);

            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvas.worldCamera = worldCam;
            _canvas.overrideSorting = true;
            _canvas.sortingOrder = -5;

            const float ppu = 32f; // 32 canvas units per world unit -> crisp chunky pixel CRT glyphs
            var cRect = canvasGo.GetComponent<RectTransform>();
            cRect.sizeDelta = new Vector2(arenaBounds.width * ppu, arenaBounds.height * ppu);
            cRect.localScale = Vector3.one / ppu;

            // Tucked neatly inside the 4 corner brackets with clean breathing room
            _topLeftTxt  = CreateCornerLabel(cRect, "TL", "SYS.04 440HZ |",      new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -10f), TextAnchor.UpperLeft);
            _topRightTxt = CreateCornerLabel(cRect, "TR", "● REC WV:00/60",      new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -10f), TextAnchor.UpperRight);
            _botLeftTxt  = CreateCornerLabel(cRect, "BL", "CH-01 X:+00.0 Y:+00.0", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f, 10f), TextAnchor.LowerLeft);
            _botRightTxt = CreateCornerLabel(cRect, "BR", "SYNC [*--]",          new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-38f, 10f), TextAnchor.LowerRight);

            GameEvents.OnMultiplierChanged += HandleMult;
            GameEvents.OnRoundStarted += HandleRound;
        }

        private void OnDestroy()
        {
            GameEvents.OnMultiplierChanged -= HandleMult;
            GameEvents.OnRoundStarted -= HandleRound;
        }

        private void HandleMult(float m)
        {
            _currentMult = m;
            if (m >= 30f) _targetColor = new Color(1.00f, 0.84f, 0.24f, 0.56f);
            else if (m >= 15f) _targetColor = new Color(1.00f, 0.34f, 0.78f, 0.52f);
            else _targetColor = new Color(0.28f, 0.88f, 1.00f, 0.46f);
        }

        private void HandleRound(int r) => HandleMult(1f);

        private void Update()
        {
            if (_canvas == null) return;
            bool visible = GameManager.Instance != null && GameManager.Instance.Phase == GamePhase.Playing;
            if (_canvas.gameObject.activeSelf != visible) _canvas.gameObject.SetActive(visible);
            if (!visible) return;

            float dt = Time.unscaledDeltaTime;
            _currentColor = Color.Lerp(_currentColor, _targetColor, 1f - Mathf.Exp(-3.5f * dt));

            float breath = 0.88f + 0.12f * Mathf.Sin(Time.unscaledTime * 2.2f);
            Color liveCol = new Color(_currentColor.r, _currentColor.g, _currentColor.b, _currentColor.a * breath);
            _topLeftTxt.color = liveCol;
            _topRightTxt.color = liveCol;
            _botLeftTxt.color = liveCol;
            _botRightTxt.color = liveCol;

            _refreshTimer -= dt;
            if (_refreshTimer > 0f) return;
            int activeWaves = WaveManager.Instance != null ? WaveManager.Instance.ActiveWaveCount : 0;
            _refreshTimer = activeWaves > 2 ? 0.09f : 0.15f;
            _animTick++;

            float freq = 440f + (_currentMult - 1f) * 28.5f + activeWaves * 12.4f + Mathf.Sin(Time.unscaledTime * 3.7f) * 2.1f;
            string sig = SignalFrames[_animTick % SignalFrames.Length];
            bool recLit = (_animTick % 6) < 4;
            string syncAnim = SyncFrames[_animTick % SyncFrames.Length];

            _topLeftTxt.text = $"SYS.04 {freq:000}HZ {sig}";
            _topRightTxt.text = $"{(recLit ? "●" : "○")} REC WV:{activeWaves:00}/60";

            if (_worldCam != null)
            {
                Vector2 wp = GameManager.ScreenToWorld2D(_worldCam, GameManager.GetMouseScreenPosition());
                Vector2 origin = WaveManager.Instance != null ? WaveManager.Instance.ArenaBounds.center : new Vector2(2.5f, 0f);
                Vector2 rel = wp - origin;
                _botLeftTxt.text = $"CH-01 X:{rel.x:+00.0;-00.0} Y:{rel.y:+00.0;-00.0}";
            }

            string mode = _currentMult >= 30f ? "MAX" : (_currentMult >= 15f ? "RES" : "SYNC");
            _botRightTxt.text = $"{mode} {syncAnim}";
        }

        private static Text CreateCornerLabel(RectTransform parent, string name, string content, Vector2 anchor, Vector2 pivot, Vector2 pos, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.layer = 0;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(280f, 26f);

            var txt = go.GetComponent<Text>();
            PixelAssetFactory.StylePixelText(txt, 14, new Color(0.28f, 0.88f, 1.00f, 0.46f), align, addShadow: false);
            txt.fontStyle = FontStyle.Bold;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.text = content;
            return txt;
        }
    }
}

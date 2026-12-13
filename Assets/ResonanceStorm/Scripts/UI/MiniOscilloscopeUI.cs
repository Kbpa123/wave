using UnityEngine;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// Nitrome-style live animated mini pixel oscilloscope docked below the MULT badge.
    /// Reacts dynamically to chain detonations & interference spikes, shifting color with Multiplier.
    /// </summary>
    public class MiniOscilloscopeUI : MonoBehaviour
    {
        private const int TexW = 96;
        private const int TexH = 24;

        private Texture2D _tex;
        private Color32[] _pixels;
        private RawImage _raw;

        private float _energy;
        private float _phase;
        private float _currentMult = 1f;

        private static readonly Color32 BgCol = new Color32(8, 12, 22, 235);
        private static readonly Color32 CenterLineCol = new Color32(22, 52, 74, 255);

        public void Build(RectTransform consoleParent)
        {
            var root = GetComponent<RectTransform>();
            root.SetParent(consoleParent, false);
            root.anchorMin = new Vector2(0.5f, 1f);
            root.anchorMax = new Vector2(0.5f, 1f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = new Vector2(-17f, -238f);
            root.sizeDelta = new Vector2(168f, 24f);

            var borderImg = gameObject.AddComponent<Image>();
            borderImg.sprite = PixelAssetFactory.Panel9SliceSprite;
            borderImg.type = Image.Type.Sliced;
            borderImg.pixelsPerUnitMultiplier = 7f;
            borderImg.color = new Color(0.55f, 0.85f, 1f, 0.78f);
            borderImg.raycastTarget = false;

            var screenGo = new GameObject("WaveScreen", typeof(RectTransform), typeof(RawImage));
            screenGo.layer = 5;
            var sRect = screenGo.GetComponent<RectTransform>();
            sRect.SetParent(root, false);
            sRect.anchorMin = Vector2.zero;
            sRect.anchorMax = Vector2.one;
            sRect.offsetMin = new Vector2(4f, 3f);
            sRect.offsetMax = new Vector2(-4f, -3f);

            _tex = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            _pixels = new Color32[TexW * TexH];
            _raw = screenGo.GetComponent<RawImage>();
            _raw.texture = _tex;
            _raw.raycastTarget = false;

            GameEvents.OnWaveSpawned += HandleWaveSpawned;
            GameEvents.OnNodeDestroyed += HandleNodeDestroyed;
            GameEvents.OnWaveIntersect += HandleWaveIntersect;
            GameEvents.OnMultiplierChanged += HandleMultChanged;
        }

        private void OnDestroy()
        {
            GameEvents.OnWaveSpawned -= HandleWaveSpawned;
            GameEvents.OnNodeDestroyed -= HandleNodeDestroyed;
            GameEvents.OnWaveIntersect -= HandleWaveIntersect;
            GameEvents.OnMultiplierChanged -= HandleMultChanged;
            if (_tex != null) Destroy(_tex);
        }

        private void HandleWaveSpawned(WaveInstance w) => _energy = Mathf.Min(1f, _energy + 0.25f);
        private void HandleNodeDestroyed(NodeController n, double s, float m) => _energy = Mathf.Min(1f, _energy + 0.32f);
        private void HandleWaveIntersect(Vector2 p, WaveInstance a, WaveInstance b) => _energy = 1f;
        private void HandleMultChanged(float mult) => _currentMult = mult;

        private void Update()
        {
            if (_tex == null) return;
            float dt = Time.unscaledDeltaTime;
            _energy = Mathf.MoveTowards(_energy, 0f, 1.35f * dt);
            _phase += (5.5f + _energy * 22f) * dt;

            // Clear background + center horizontal reference line
            int midY = TexH / 2;
            for (int y = 0; y < TexH; y++)
            {
                Color32 rowCol = (y == midY) ? CenterLineCol : BgCol;
                int row = y * TexW;
                for (int x = 0; x < TexW; x++)
                    _pixels[row + x] = rowCol;
            }

            // Pick waveform color by multiplier mood
            Color waveColor = _currentMult >= 30f
                ? new Color(1f, 0.84f, 0.22f, 1f)
                : (_currentMult >= 15f ? new Color(1f, 0.24f, 0.65f, 1f) : new Color(0.22f, 0.96f, 1f, 1f));
            Color32 mainPx = waveColor;
            Color32 glowPx = new Color(waveColor.r * 0.45f, waveColor.g * 0.45f, waveColor.b * 0.45f, 1f);

            float amp = 1.6f + _energy * (TexH * 0.42f);
            float freq1 = 0.22f + _energy * 0.28f;
            float freq2 = 0.58f + _energy * 0.45f;

            int prevY = midY;
            for (int x = 0; x < TexW; x++)
            {
                // Taper slightly near left & right edges like a real CRT scope
                float env = Mathf.Sin((x / (float)(TexW - 1)) * Mathf.PI);
                float sample = Mathf.Sin(x * freq1 + _phase) * 0.65f + Mathf.Sin(x * freq2 - _phase * 1.7f) * 0.35f;
                int y = Mathf.Clamp(Mathf.RoundToInt(midY + sample * amp * env), 1, TexH - 2);

                int yMin = Mathf.Min(prevY, y);
                int yMax = Mathf.Max(prevY, y);
                for (int py = yMin; py <= yMax; py++)
                {
                    _pixels[py * TexW + x] = mainPx;
                    if (py > 0 && _pixels[(py - 1) * TexW + x].r == BgCol.r) _pixels[(py - 1) * TexW + x] = glowPx;
                    if (py < TexH - 1 && _pixels[(py + 1) * TexW + x].r == BgCol.r) _pixels[(py + 1) * TexW + x] = glowPx;
                }
                prevY = y;
            }

            _tex.SetPixels32(_pixels);
            _tex.Apply(false, false);
        }
    }
}

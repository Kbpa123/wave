using UnityEngine;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// High-contrast neon magenta / orange glowing capsule multiplier badge
    /// docked inside the top dashboard bar, with punch-scale & micro-tilt animation.
    /// </summary>
    public class MultiplierBadgeUI : MonoBehaviour
    {
        private RectTransform _rect;
        private Image _capsuleBg;
        private Text _label;

        private float _scaleVel;
        private float _currentScale = 1f;
        private float _currentTiltZ;
        private float _lastMult = 1f;

        private static readonly Color NeonMagenta = new Color(1.00f, 0.18f, 0.56f, 1f);
        private static readonly Color NeonOrange  = new Color(1.00f, 0.44f, 0.12f, 1f);
        private static readonly Color SolarGold   = new Color(1.00f, 0.78f, 0.14f, 1f);
        private static readonly Color CrimsonHot  = new Color(1.00f, 0.14f, 0.28f, 1f);

        public void Build(RectTransform consoleParent)
        {
            PixelAssetFactory.EnsureInitialized();

            _rect = GetComponent<RectTransform>();
            _rect.SetParent(consoleParent, false);
            _rect.anchorMin = new Vector2(0.5f, 1f);
            _rect.anchorMax = new Vector2(0.5f, 1f);
            _rect.pivot = new Vector2(0.5f, 0.5f);
            _rect.anchoredPosition = new Vector2(-17f, -196f);
            _rect.sizeDelta = new Vector2(166f, 46f);

            _capsuleBg = gameObject.AddComponent<Image>();
            _capsuleBg.sprite = PixelAssetFactory.CapsulePillSprite;
            _capsuleBg.type = Image.Type.Simple;
            _capsuleBg.color = Color.white;

            var txtGo = new GameObject("MultText", typeof(RectTransform), typeof(Text));
            txtGo.layer = 5;
            var txtRect = txtGo.GetComponent<RectTransform>();
            txtRect.SetParent(_rect, false);
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = Vector2.zero;
            txtRect.offsetMax = Vector2.zero;

            _label = txtGo.GetComponent<Text>();
            PixelAssetFactory.StylePixelText(_label, 20, Color.white);
            _label.text = "x1 MULT";

            GameEvents.OnMultiplierChanged += HandleMultiplierChanged;
        }

        private void OnDestroy()
        {
            GameEvents.OnMultiplierChanged -= HandleMultiplierChanged;
        }

        private void HandleMultiplierChanged(float mult)
        {
            if (_label != null)
                _label.text = $"x{ScoreFormatter.FormatCompact(mult)} MULT";

            Color capsuleCol = Color.Lerp(Color.white, GetHeatColor(mult), mult < 3f ? 0.08f : 0.42f);
            if (_capsuleBg != null) _capsuleBg.color = capsuleCol;

            if (mult > _lastMult)
            {
                _currentScale = 1.38f;
                _scaleVel = 0f;
                _currentTiltZ = Random.Range(-6f, 6f);
            }
            _lastMult = mult;
        }

        private static Color GetHeatColor(float mult)
        {
            if (mult < 3f) return NeonMagenta;
            if (mult < 7f) return NeonOrange;
            if (mult < 14f) return SolarGold;
            return CrimsonHot;
        }

        private void Update()
        {
            if (_rect == null) return;
            float dt = Time.unscaledDeltaTime;

            float acc = (1f - _currentScale) * 200f - _scaleVel * 14f;
            _scaleVel += acc * dt;
            _currentScale = Mathf.Clamp(_currentScale + _scaleVel * dt, 0.85f, 1.65f);
            _currentTiltZ = Mathf.Lerp(_currentTiltZ, 0f, 1f - Mathf.Exp(-10f * dt));

            _rect.localScale = Vector3.one * _currentScale;
            _rect.localRotation = Quaternion.Euler(0f, 0f, _currentTiltZ);
        }
    }
}

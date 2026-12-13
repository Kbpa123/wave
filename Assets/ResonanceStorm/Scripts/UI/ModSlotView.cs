using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// Interactive HUD Mod slot with Balatro-style trigger highlight bounce
    /// and Chinese detailed tooltip on pointer hover.
    /// </summary>
    public class ModSlotView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private IWaveMod _mod;
        private RectTransform _rect;
        private Image _frameImg;
        private Image _iconImg;
        private Color _baseFrameColor;
        private Color _baseIconColor;

        private float _scale = 1f;
        private float _scaleVel;
        private float _flashTimer;
        private bool _hovered;
        private Vector2 _restPos;
        private float _breathPhase;

        public void Bind(IWaveMod mod, Image frameImg, Image iconImg, Color baseFrameColor, Color baseIconColor, int slotIndex = 0)
        {
            _mod = mod;
            _rect = GetComponent<RectTransform>();
            _frameImg = frameImg;
            _iconImg = iconImg;
            _baseFrameColor = baseFrameColor;
            _baseIconColor = baseIconColor;
            _restPos = _rect.anchoredPosition;
            _breathPhase = slotIndex * 1.15f;
            GameEvents.OnModTriggered += HandleModTriggered;
        }

        private void OnDestroy()
        {
            GameEvents.OnModTriggered -= HandleModTriggered;
            if (_hovered) GameEvents.RaiseModHovered(null);
        }

        private void HandleModTriggered(string modId)
        {
            if (_mod == null || _mod.Id != modId) return;
            _scale = 1.38f;
            _scaleVel = 0f;
            _flashTimer = 0.26f;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            if (_mod != null)
            {
                if (GameHUD.Instance != null) GameHUD.Instance.ShowModTooltip(_mod, _rect);
                GameEvents.RaiseModHovered(_mod.Id);
            }
            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlayUiHover();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            if (GameHUD.Instance != null)
                GameHUD.Instance.HideModTooltip();
            GameEvents.RaiseModHovered(null);
        }

        private void Update()
        {
            if (_rect == null) return;
            float dt = Time.unscaledDeltaTime;

            // Gentle staggered idle breathing float on all equipped Mod chips
            float floatY = Mathf.Sin(Time.unscaledTime * 2.3f + _breathPhase) * (_hovered ? 1.0f : 2.6f);
            _rect.anchoredPosition = Vector2.Lerp(_rect.anchoredPosition, _restPos + new Vector2(0f, floatY), 1f - Mathf.Exp(-10f * dt));

            float targetScale = _hovered ? 1.12f : 1f;
            float acc = (targetScale - _scale) * 210f - _scaleVel * 14f;
            _scaleVel += acc * dt;
            _scale = Mathf.Clamp(_scale + _scaleVel * dt, 0.85f, 1.55f);
            _rect.localScale = Vector3.one * _scale;

            if (_flashTimer > 0f)
            {
                _flashTimer = Mathf.Max(0f, _flashTimer - dt);
                float t = _flashTimer / 0.26f;
                if (_frameImg != null)
                    _frameImg.color = Color.Lerp(_baseFrameColor, Color.white * 1.4f, t);
                if (_iconImg != null)
                    _iconImg.color = Color.Lerp(_baseIconColor, Color.white * 1.5f, t);
            }
            else
            {
                if (_frameImg != null) _frameImg.color = _baseFrameColor;
                if (_iconImg != null) _iconImg.color = _baseIconColor;
            }
        }
    }
}

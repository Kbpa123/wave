using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ResonanceStorm
{
    /// <summary>
    /// Balatro-style 3D perspective card tilt (+/-15 deg X/Y on hover), scale lift,
    /// and staggered OutBack pop-in animation.
    /// </summary>
    public class CardTiltInteractable : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler, IPointerClickHandler
    {
        public float maxTiltAngle = 15f;
        public float hoverScale = 1.08f;
        public float tiltSpeed = 14f;
        public bool interactable = true;

        public event Action OnClicked;

        private RectTransform _rect;
        private RectTransform _shimmerRect;
        private UnityEngine.UI.Image _shimmerImg;
        private Camera _uiCamera;
        private bool _hovered;
        private Vector2 _targetTilt;
        private Vector2 _currentTilt;
        private float _currentScale = 1f;
        private float _shimmerAlpha;

        // OutBack entrance animation
        private bool _playingEntrance;
        private float _entranceDelay;
        private float _entranceTimer;
        private const float EntranceDuration = 0.34f;
        private Vector2 _restPos;

        public void Initialize(Camera uiCamera, Vector2 restAnchoredPos, RectTransform shimmerRect = null, UnityEngine.UI.Image shimmerImg = null)
        {
            _rect = GetComponent<RectTransform>();
            _uiCamera = uiCamera;
            _restPos = restAnchoredPos;
            _shimmerRect = shimmerRect;
            _shimmerImg = shimmerImg;
        }

        public void UpdateRestPosition(Vector2 restAnchoredPos)
        {
            _restPos = restAnchoredPos;
        }

        public void PlayEntrance(float delay)
        {
            if (_rect == null) _rect = GetComponent<RectTransform>();
            _playingEntrance = true;
            _entranceDelay = delay;
            _entranceTimer = 0f;
            _hovered = false;
            _targetTilt = Vector2.zero;
            _currentTilt = Vector2.zero;
            _rect.localScale = Vector3.zero;
            _rect.localRotation = Quaternion.identity;
            _rect.anchoredPosition = _restPos + new Vector2(0f, -90f);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!interactable) return;
            _hovered = true;
            UpdateTiltFromPointer(eventData);
            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlayUiHover();
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            if (!interactable || !_hovered) return;
            UpdateTiltFromPointer(eventData);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            _targetTilt = Vector2.zero;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!interactable) return;
            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlayUiClick();
            OnClicked?.Invoke();
        }

        private void UpdateTiltFromPointer(PointerEventData eventData)
        {
            if (_rect == null) return;
            Camera cam = _uiCamera != null ? _uiCamera : eventData.enterEventCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, eventData.position, cam, out Vector2 local))
                return;

            Vector2 half = _rect.rect.size * 0.5f;
            float nx = half.x > 1f ? Mathf.Clamp(local.x / half.x, -1f, 1f) : 0f;
            float ny = half.y > 1f ? Mathf.Clamp(local.y / half.y, -1f, 1f) : 0f;

            // Tilt toward/away from pointer for tactile 3D card feel
            _targetTilt = new Vector2(-ny * maxTiltAngle, nx * maxTiltAngle);
        }

        private void Update()
        {
            if (_rect == null) return;
            float dt = Time.unscaledDeltaTime;

            if (_playingEntrance)
            {
                if (_entranceDelay > 0f)
                {
                    _entranceDelay -= dt;
                    return;
                }

                _entranceTimer += dt;
                float t = Mathf.Clamp01(_entranceTimer / EntranceDuration);
                float eased = EaseOutBack(t);
                _rect.localScale = Vector3.one * Mathf.Max(0f, eased);
                _rect.anchoredPosition = Vector2.LerpUnclamped(_restPos + new Vector2(0f, -90f), _restPos, eased);

                if (t >= 1f)
                {
                    _playingEntrance = false;
                    _currentScale = 1f;
                    _rect.localScale = Vector3.one;
                    _rect.anchoredPosition = _restPos;
                }
                return;
            }

            float k = 1f - Mathf.Exp(-tiltSpeed * dt);
            _currentTilt = Vector2.Lerp(_currentTilt, _targetTilt, k);
            float desiredScale = (_hovered && interactable) ? hoverScale : 1f;
            _currentScale = Mathf.Lerp(_currentScale, desiredScale, k);

            float idleFloat = Mathf.Sin(Time.unscaledTime * 2.2f + _restPos.x * 0.01f) * 3.5f;
            _rect.anchoredPosition = Vector2.Lerp(
                _rect.anchoredPosition,
                _restPos + new Vector2(0f, (_hovered && interactable ? 14f : idleFloat)),
                k
            );
            _rect.localScale = Vector3.one * _currentScale;
            _rect.localEulerAngles = new Vector3(_currentTilt.x, _currentTilt.y, 0f);

            // Diagonal holographic shimmer sweep driven by 3D tilt angle
            if (_shimmerRect != null && _shimmerImg != null)
            {
                float targetAlpha = (_hovered && interactable) ? 0.52f : 0f;
                _shimmerAlpha = Mathf.Lerp(_shimmerAlpha, targetAlpha, k);
                Color sc = _shimmerImg.color;
                sc.a = _shimmerAlpha;
                _shimmerImg.color = sc;

                float sweepX = (_currentTilt.y / Mathf.Max(1f, maxTiltAngle)) * 115f + Mathf.Sin(Time.unscaledTime * 2.4f) * 26f;
                float sweepY = (-_currentTilt.x / Mathf.Max(1f, maxTiltAngle)) * 65f;
                _shimmerRect.anchoredPosition = new Vector2(sweepX, sweepY);
            }
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float p = x - 1f;
            return 1f + c3 * p * p * p + c1 * p * p;
        }
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// Shared heavy bridge-console mechanical damping & CRT electron-beam UI motion library:
    /// 1. Two-stage CRT modal unfold (0.00-0.08s horizontal beam ScaleX 0->1, ScaleY=0.02; 0.08-0.22s EaseOutBack ScaleY 0.02->1)
    ///    paired with smooth 0.15s #05080D backdrop isolation (alpha 0.80).
    /// 2. TacticalButtonFX: 0.05s white rim flash + (+2px,+2px) hover lift + PunchScale(-0.06, 0.10s) press recoil.
    /// </summary>
    public static class UiMotionFX
    {
        public static readonly Color BackdropColor = new Color(0.020f, 0.031f, 0.051f, 0.80f); // #05080D @ 80%

        public static Coroutine PlayCrtModalOpen(MonoBehaviour host, Image backdrop, RectTransform card, float targetBackdropAlpha = 0.80f)
        {
            if (host == null || !host.gameObject.activeInHierarchy) return null;
            return host.StartCoroutine(CrtModalOpenRoutine(backdrop, card, targetBackdropAlpha));
        }

        private static IEnumerator CrtModalOpenRoutine(Image backdrop, RectTransform card, float targetAlpha)
        {
            if (backdrop != null)
                backdrop.color = new Color(0.020f, 0.031f, 0.051f, 0f);
            if (card != null)
                card.localScale = new Vector3(0.01f, 0.02f, 1f);

            const float stage1Dur = 0.08f;
            const float stage2Dur = 0.14f;
            const float bgFadeDur = 0.15f;
            const float totalDur = stage1Dur + stage2Dur;

            float t = 0f;
            bool latchPlayed = false;

            while (t < totalDur)
            {
                t += Time.unscaledDeltaTime;

                if (backdrop != null)
                {
                    float ba = Mathf.Clamp01(t / bgFadeDur) * targetAlpha;
                    backdrop.color = new Color(0.020f, 0.031f, 0.051f, ba);
                }

                if (card != null)
                {
                    if (t < stage1Dur)
                    {
                        float p = Mathf.Clamp01(t / stage1Dur);
                        float sx = 1f - Mathf.Pow(1f - p, 3f); // EaseOutCubic horizontal laser line
                        card.localScale = new Vector3(Mathf.Max(0.01f, sx), 0.02f, 1f);
                    }
                    else
                    {
                        if (!latchPlayed)
                        {
                            latchPlayed = true;
                            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
                        }
                        float p = Mathf.Clamp01((t - stage1Dur) / stage2Dur);
                        float sy = Mathf.LerpUnclamped(0.02f, 1f, EaseOutBack(p));
                        card.localScale = new Vector3(1f, Mathf.Max(0.02f, sy), 1f);
                    }
                }

                yield return null;
            }

            if (backdrop != null)
                backdrop.color = new Color(0.020f, 0.031f, 0.051f, targetAlpha);
            if (card != null)
                card.localScale = Vector3.one;
        }

        public static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float xm1 = x - 1f;
            return 1f + c3 * xm1 * xm1 * xm1 + c1 * xm1 * xm1;
        }

        public static float EaseOutExpo(float x)
        {
            return x >= 1f ? 1f : 1f - Mathf.Pow(2f, -10f * x);
        }

        public static TacticalButtonFX AttachTacticalButton(Button btn)
        {
            if (btn == null) return null;
            var fx = btn.GetComponent<TacticalButtonFX>();
            if (fx == null) fx = btn.gameObject.AddComponent<TacticalButtonFX>();
            fx.Bind(btn);
            return fx;
        }
    }

    public class TacticalButtonFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private Button _btn;
        private Graphic _graphic;
        private RectTransform _rect;
        private Vector2 _basePos;
        private bool _basePosCaptured;
        private Color _savedColor;
        private bool _hasSavedColor;
        private float _flashTimer;
        private float _punchTimer;
        private bool _hovered;

        public void Bind(Button btn)
        {
            _btn = btn;
            _graphic = btn != null ? btn.targetGraphic : GetComponent<Image>();
            _rect = GetComponent<RectTransform>();
            if (_rect != null && !_basePosCaptured)
            {
                _basePos = _rect.anchoredPosition;
                _basePosCaptured = true;
            }
        }

        public void SyncBasePosition(Vector2 pos)
        {
            _basePos = pos;
            _basePosCaptured = true;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_btn != null && !_btn.interactable) return;
            _hovered = true;
            if (_rect != null)
            {
                if (!_basePosCaptured) { _basePos = _rect.anchoredPosition; _basePosCaptured = true; }
                _rect.anchoredPosition = _basePos + new Vector2(2f, 2f);
            }
            if (_graphic != null)
            {
                if (!_hasSavedColor) { _savedColor = _graphic.color; _hasSavedColor = true; }
                _graphic.color = Color.white;
                _flashTimer = 0.05f;
            }
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiHover();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            if (_rect != null && _basePosCaptured)
                _rect.anchoredPosition = _basePos;
            if (_graphic != null && _hasSavedColor && _flashTimer > 0f)
            {
                _graphic.color = _savedColor;
                _flashTimer = 0f;
            }
            _hasSavedColor = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_btn != null && !_btn.interactable) return;
            _punchTimer = 0.10f;
        }

        public void OnPointerUp(PointerEventData eventData) { }

        private void OnDisable()
        {
            _hovered = false;
            _flashTimer = 0f;
            _punchTimer = 0f;
            if (_rect != null)
            {
                if (_basePosCaptured) _rect.anchoredPosition = _basePos;
                _rect.localScale = Vector3.one;
            }
            if (_graphic != null && _hasSavedColor)
            {
                _graphic.color = _savedColor;
                _hasSavedColor = false;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0f && _graphic != null && _hasSavedColor)
                {
                    _graphic.color = _hovered ? Color.Lerp(_savedColor, Color.white, 0.18f) : _savedColor;
                    if (!_hovered) _hasSavedColor = false;
                }
            }

            if (_punchTimer > 0f)
            {
                _punchTimer = Mathf.Max(0f, _punchTimer - dt);
                if (_rect != null)
                {
                    // PunchScale(-0.06, 0.10s) smooth spring back
                    float p = 1f - (_punchTimer / 0.10f);
                    float s = 1f - 0.06f * Mathf.Sin(p * Mathf.PI);
                    _rect.localScale = new Vector3(s, s, 1f);
                }
            }
            else if (_rect != null && _rect.localScale != Vector3.one)
            {
                _rect.localScale = Vector3.one;
            }
        }
    }
}

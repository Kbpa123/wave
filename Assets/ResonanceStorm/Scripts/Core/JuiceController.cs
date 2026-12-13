using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ResonanceStorm
{
    /// <summary>
    /// Handles game-feel juice: micro Hitstop, pixel-aligned orthographic camera shake,
    /// and Zelda-inspired "Link-Time" (Flurry Rush / Bullet-Time) dilation with URP post-FX
    /// (Vignette tunnel focus, Chromatic Aberration pulse, Bloom surge) and smooth camera push-in.
    /// </summary>
    public class JuiceController : MonoBehaviour
    {
        public static JuiceController Instance { get; private set; }

        public bool IsInSlowMo => _inSlowMo;

        public Camera targetCamera;
        public float pixelGridStep = 1f / 16f;

        private Vector3 _baseCamPos;
        private Vector3 _focusOffset;
        private Vector3 _targetFocusOffset;
        private float _baseOrthoSize = 7.5f;
        private float _targetOrthoSize = 7.5f;
        private float _shakeIntensity;
        private float _shakeDecay = 5.2f;
        private bool _inHitstop;
        private bool _inSlowMo;
        private float _hitstopCooldown;
        private float _slowMoCooldownUntil;

        // URP Post-Processing hooks for Link-Time visual dilation
        private Bloom _bloom;
        private Vignette _vignette;
        private ChromaticAberration _chroma;

        // Focal spotlight overlay quad attached to main camera (draws player's eye instantly to trigger point)
        private GameObject _spotlightQuad;
        private Material _spotlightMat;
        private Vector2 _currentFocusWorldPos;
        private bool _hasFocusWorldPos;
        private float _spotlightIntensity;
        private float _targetSpotlightIntensity;
        private float _spotlightSnapProgress;
        private Color _spotlightAccent = new Color(0.35f, 0.96f, 1f, 1f);

        private float _baseBloomIntensity = 1.15f;
        private float _baseVignetteIntensity = 0.42f;
        private Color _baseVignetteColor = new Color(0.01f, 0.015f, 0.04f, 1f);

        private float _targetBloomIntensity = 1.15f;
        private float _targetVignetteIntensity = 0.42f;
        private Color _targetVignetteColor = new Color(0.01f, 0.015f, 0.04f, 1f);
        private float _targetChromaIntensity = 0f;

        // Escalating chain-reaction shake state
        private int _chainLevel;
        private float _chainResetTimer;
        private const float ChainWindowSeconds = 0.95f;
        private const float MaxShakeIntensity = 0.58f;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (_spotlightMat != null) Destroy(_spotlightMat);
            if (_spotlightQuad != null) Destroy(_spotlightQuad);
            if (Instance == this)
            {
                Time.timeScale = 1f;
                Instance = null;
            }
        }

        public void BindCamera(Camera cam)
        {
            targetCamera = cam;
            if (cam != null)
            {
                _baseCamPos = cam.transform.position;
                _baseOrthoSize = cam.orthographicSize;
                _targetOrthoSize = _baseOrthoSize;
                BuildSpotlightQuad(cam);
            }
        }

        private void BuildSpotlightQuad(Camera cam)
        {
            if (_spotlightQuad != null) return;
            Shader sh = Shader.Find("ResonanceStorm/LinkTimeSpotlight");
            if (sh == null) return;

            _spotlightMat = new Material(sh);
            _spotlightMat.SetFloat("_Intensity", 0f);
            _spotlightMat.SetFloat("_Aspect", 640f / 360f);

            _spotlightQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _spotlightQuad.name = "LinkTimeSpotlightOverlay";
            var col = _spotlightQuad.GetComponent<Collider>();
            if (col != null) Destroy(col);

            _spotlightQuad.transform.SetParent(cam.transform, false);
            _spotlightQuad.transform.localPosition = new Vector3(0f, 0f, 8.5f);
            _spotlightQuad.transform.localRotation = Quaternion.identity;

            var mr = _spotlightQuad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = _spotlightMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sortingOrder = 60;
            _spotlightQuad.SetActive(false);
        }

        public void BindPostProcess(Bloom bloom, Vignette vignette, ChromaticAberration chroma)
        {
            _bloom = bloom;
            _vignette = vignette;
            _chroma = chroma;

            if (_bloom != null)
            {
                _baseBloomIntensity = _bloom.intensity.value;
                _targetBloomIntensity = _baseBloomIntensity;
            }
            if (_vignette != null)
            {
                _baseVignetteIntensity = _vignette.intensity.value;
                _baseVignetteColor = _vignette.color.value;
                _targetVignetteIntensity = _baseVignetteIntensity;
                _targetVignetteColor = _baseVignetteColor;
            }
            if (_chroma != null)
            {
                _targetChromaIntensity = 0f;
            }
        }

        private const string ShakeScaleKey = "RS_Opt_ShakeScale_v1";
        public static float ShakeScale
        {
            get => PlayerPrefs.GetFloat(ShakeScaleKey, 1.0f);
            set { PlayerPrefs.SetFloat(ShakeScaleKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public void TriggerShake(float intensity)
        {
            float s = ShakeScale;
            if (s <= 0.01f) return;
            _shakeIntensity = Mathf.Min(MaxShakeIntensity, Mathf.Max(_shakeIntensity, intensity * s));
        }

        /// <summary>Light crisp kick when a primary wave triggers.</summary>
        public void TriggerWaveShake(float baseIntensity = 0.085f)
        {
            if (GameManager.Instance != null && GameManager.Instance.Phase != GamePhase.Playing) return;
            float s = ShakeScale;
            if (s <= 0.01f) return;
            _chainResetTimer = ChainWindowSeconds;
            float scaled = (baseIntensity + Mathf.Min(0.18f, _chainLevel * 0.016f)) * s;
            _shakeIntensity = Mathf.Min(MaxShakeIntensity, Mathf.Max(_shakeIntensity, scaled));
        }

        /// <summary>Escalating shake that grows stronger with each step in a chain reaction.</summary>
        public void TriggerChainShake(float bonus = 0f)
        {
            if (GameManager.Instance != null && GameManager.Instance.Phase != GamePhase.Playing) return;
            float s = ShakeScale;
            if (s <= 0.01f) return;
            _chainLevel++;
            _chainResetTimer = ChainWindowSeconds;

            float escalated = (0.065f + Mathf.Min(0.36f, _chainLevel * 0.026f) + bonus) * s;
            _shakeIntensity = Mathf.Min(MaxShakeIntensity, Mathf.Max(_shakeIntensity + 0.014f * s, escalated));
        }

        public void ResetChain()
        {
            _chainLevel = 0;
            _chainResetTimer = 0f;
        }

        public void TriggerHitstop(float duration = 0.035f)
        {
            if (_inHitstop || _inSlowMo || Time.unscaledTime < _hitstopCooldown) return;
            StartCoroutine(HitstopRoutine(duration));
        }

        /// <summary>Clutch Last-Pulse buzzer-beater slow-motion (bypasses cooldown).</summary>
        public void TriggerBuzzerBeaterSlowMo(float duration = 0.44f, float slowScale = 0.22f, float zoomInDelta = 1.05f, Vector2? focusWorldPos = null)
        {
            TriggerLinkTime(
                duration,
                slowScale,
                zoomInDelta,
                focusWorldPos: focusWorldPos,
                vignetteTint: new Color(0.28f, 0.18f, 0.02f, 1f),
                chromaPeak: 0.45f,
                accentColor: new Color(1.00f, 0.86f, 0.25f, 1f),
                force: true
            );
        }

        /// <summary>
        /// Zelda-inspired "Link-Time" (Flurry Rush / Bullet-Time) for high-tier combos and Singularity climaxes:
        /// 0.055s crisp freeze + slamming spotlight lock-on ring at exact trigger point + decisive camera snap-pan/zoom
        /// + URP Vignette/ChromaticAberration/Bloom surge + glassy bass-dive SFX + elastic snap-back.
        /// </summary>
        public bool TriggerLinkTime(
            float duration,
            float slowScale,
            float zoomInDelta,
            Vector2? focusWorldPos,
            Color vignetteTint,
            float chromaPeak = 0.45f,
            Color? accentColor = null,
            bool force = false)
        {
            if (GameManager.Instance != null && GameManager.Instance.Phase != GamePhase.Playing) return false;
            if (_inSlowMo) return false;
            if (!force && Time.unscaledTime < _slowMoCooldownUntil) return false;

            Color accent = accentColor ?? new Color(0.35f, 0.96f, 1f, 1f);
            StartCoroutine(LinkTimeRoutine(duration, slowScale, zoomInDelta, focusWorldPos, vignetteTint, chromaPeak, accent));
            return true;
        }

        private IEnumerator LinkTimeRoutine(
            float duration,
            float slowScale,
            float zoomInDelta,
            Vector2? focusWorldPos,
            Color vignetteTint,
            float chromaPeak,
            Color accentColor)
        {
            _inSlowMo = true;
            _inHitstop = false;

            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlayLinkTimeEnter();

            // Decisive focal snap-pan (42% toward exact trigger point) + spotlight lock-on
            if (focusWorldPos.HasValue)
            {
                _currentFocusWorldPos = focusWorldPos.Value;
                _hasFocusWorldPos = true;
                Vector2 delta = focusWorldPos.Value - new Vector2(_baseCamPos.x, _baseCamPos.y);
                _targetFocusOffset = new Vector3(
                    Mathf.Clamp(delta.x * 0.42f, -2.35f, 2.35f),
                    Mathf.Clamp(delta.y * 0.42f, -1.55f, 1.55f),
                    0f
                );
            }
            else
            {
                _currentFocusWorldPos = WaveManager.Instance != null ? WaveManager.Instance.ArenaBounds.center : new Vector2(2.5f, 0f);
                _hasFocusWorldPos = true;
                _targetFocusOffset = Vector3.zero;
            }

            _spotlightAccent = accentColor;
            _spotlightSnapProgress = 0f;
            _spotlightIntensity = 0.85f; // Instantaneous pop so player's eye locks on in <1 frame!
            _targetSpotlightIntensity = 1f;
            if (_spotlightQuad != null) _spotlightQuad.SetActive(true);

            _targetOrthoSize = Mathf.Max(5.2f, _baseOrthoSize - zoomInDelta);
            _targetVignetteIntensity = Mathf.Min(0.64f, _baseVignetteIntensity + 0.18f);
            _targetVignetteColor = vignetteTint;
            _targetBloomIntensity = _baseBloomIntensity + 0.52f;
            _targetChromaIntensity = chromaPeak;

            TriggerShake(0.24f);

            // 1. Crisp 0.055s impact freeze-frame while the focus ring slams inward onto the trigger point
            Time.timeScale = 0.02f;
            float freezeElapsed = 0f;
            const float freezeDur = 0.055f;
            while (freezeElapsed < freezeDur)
            {
                freezeElapsed += Time.unscaledDeltaTime;
                _spotlightSnapProgress = Mathf.Clamp01(freezeElapsed / 0.16f);
                yield return null;
            }

            // 2. Drop into suspended Link-Time flow
            Time.timeScale = slowScale;
            float holdElapsed = 0f;
            while (holdElapsed < duration)
            {
                holdElapsed += Time.unscaledDeltaTime;
                float norm = Mathf.Clamp01(holdElapsed / duration);
                _spotlightSnapProgress = Mathf.Clamp01((freezeDur + holdElapsed) / 0.16f);
                _targetChromaIntensity = Mathf.Lerp(chromaPeak, chromaPeak * 0.30f, norm);
                yield return null;
            }

            // 3. Crisp snap-back to real time with ascending air-whoosh
            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlayLinkTimeExit();

            _targetOrthoSize = _baseOrthoSize;
            _targetFocusOffset = Vector3.zero;
            _targetVignetteIntensity = _baseVignetteIntensity;
            _targetVignetteColor = _baseVignetteColor;
            _targetBloomIntensity = _baseBloomIntensity;
            _targetChromaIntensity = 0f;
            _targetSpotlightIntensity = 0f;

            float ramp = 0f;
            const float rampDur = 0.18f;
            while (ramp < rampDur)
            {
                ramp += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(ramp / rampDur);
                Time.timeScale = Mathf.Lerp(slowScale, 1f, u * u);
                yield return null;
            }

            Time.timeScale = 1f;
            _inSlowMo = false;
            _hasFocusWorldPos = false;
            _slowMoCooldownUntil = Time.unscaledTime + 1.6f;
        }

        private IEnumerator HitstopRoutine(float duration)
        {
            _inHitstop = true;
            Time.timeScale = 0.04f;
            yield return new WaitForSecondsRealtime(duration);
            if (!_inSlowMo)
                Time.timeScale = 1f;
            _inHitstop = false;
            _hitstopCooldown = Time.unscaledTime + 0.14f;
        }

        private void LateUpdate()
        {
            float udt = Time.unscaledDeltaTime;

            if (_chainLevel > 0)
            {
                _chainResetTimer -= udt;
                if (_chainResetTimer <= 0f)
                    _chainLevel = 0;
            }

            // Smoothly drive URP Post-Processing envelope (independent of Time.timeScale!)
            float fxLerp = 1f - Mathf.Exp(-12f * udt);
            if (_bloom != null)
                _bloom.intensity.value = Mathf.Lerp(_bloom.intensity.value, _targetBloomIntensity, fxLerp);
            if (_vignette != null)
            {
                _vignette.intensity.value = Mathf.Lerp(_vignette.intensity.value, _targetVignetteIntensity, fxLerp);
                _vignette.color.value = Color.Lerp(_vignette.color.value, _targetVignetteColor, fxLerp);
            }
            if (_chroma != null)
                _chroma.intensity.value = Mathf.Lerp(_chroma.intensity.value, _targetChromaIntensity, fxLerp);

            if (targetCamera == null) return;

            // Smooth camera push-in / focal pan / spring-back during Link-Time
            float camLerp = 1f - Mathf.Exp(-14f * udt);
            if (targetCamera.orthographic)
                targetCamera.orthographicSize = Mathf.Lerp(targetCamera.orthographicSize, _targetOrthoSize, camLerp);
            _focusOffset = Vector3.Lerp(_focusOffset, _targetFocusOffset, camLerp);

            Vector3 shakeOffset = Vector3.zero;
            if (_shakeIntensity > 0.002f)
            {
                float ox = Random.Range(-_shakeIntensity, _shakeIntensity);
                float oy = Random.Range(-_shakeIntensity, _shakeIntensity);
                ox = Mathf.Round(ox / pixelGridStep) * pixelGridStep;
                oy = Mathf.Round(oy / pixelGridStep) * pixelGridStep;
                shakeOffset = new Vector3(ox, oy, 0f);
                _shakeIntensity = Mathf.MoveTowards(_shakeIntensity, 0f, _shakeDecay * udt);
            }

            targetCamera.transform.position = _baseCamPos + _focusOffset + shakeOffset;

            // Keep the Link-Time spotlight quad sized to the camera and pixel-locked to the exact trigger point!
            if (_spotlightQuad != null && _spotlightMat != null)
            {
                _spotlightIntensity = Mathf.Lerp(_spotlightIntensity, _targetSpotlightIntensity, 1f - Mathf.Exp(-16f * udt));
                if (_spotlightIntensity > 0.006f)
                {
                    if (!_spotlightQuad.activeSelf) _spotlightQuad.SetActive(true);
                    float h = targetCamera.orthographicSize * 2.04f;
                    float w = h * (640f / 360f);
                    _spotlightQuad.transform.localScale = new Vector3(w, h, 1f);

                    Vector3 vp = targetCamera.WorldToViewportPoint(new Vector3(_currentFocusWorldPos.x, _currentFocusWorldPos.y, 0f));
                    _spotlightMat.SetVector("_FocusUV", new Vector4(vp.x, vp.y, 0f, 0f));
                    _spotlightMat.SetFloat("_Intensity", _spotlightIntensity);
                    _spotlightMat.SetFloat("_SnapProgress", _spotlightSnapProgress);
                    _spotlightMat.SetColor("_AccentColor", _spotlightAccent);
                }
                else if (_spotlightQuad.activeSelf)
                {
                    _spotlightQuad.SetActive(false);
                }
            }
        }
    }
}

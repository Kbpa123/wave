using System.Collections.Generic;
using UnityEngine;

namespace ResonanceStorm
{
    /// <summary>
    /// Sprite-based animated shockwave VFX (zero LineRenderer drawing):
    /// Uses two counter-rotating additive plasma ring layers (wave_ring_vfx.png)
    /// that expand smoothly with HDR neon tinting and trailing echo fade.
    /// </summary>
    public class WaveInstance : MonoBehaviour
    {
        public int WaveId { get; private set; }
        public bool IsActive { get; private set; }
        public WavePayload payload;

        private Transform _primaryTr;
        private SpriteRenderer _primarySr;
        private Transform _echoTr;
        private SpriteRenderer _echoSr;

        private Sprite _ringSprite;
        private Sprite _squareSprite;
        private float _ringWorldDiameter = 5.12f;
        private float _squareWorldDiameter = 5.12f;
        private float _spriteWorldDiameter = 5.12f;
        private float _spinDir = 1f;
        private bool _isSquareWave;

        private readonly HashSet<int> _hitNodes = new HashSet<int>();
        private byte _bouncedEdges; // bit 0:L, 1:R, 2:B, 3:T

        private void Awake()
        {
            PixelAssetFactory.EnsureInitialized();
            var additiveMat = PixelAssetFactory.CreateVertexColorMaterial(additive: true);
            _ringSprite = PixelAssetFactory.WaveRingVfxSprite != null
                ? PixelAssetFactory.WaveRingVfxSprite
                : PixelAssetFactory.PixelCircleSprite;
            _squareSprite = PixelAssetFactory.SquareWaveVfxSprite != null
                ? PixelAssetFactory.SquareWaveVfxSprite
                : _ringSprite;

            if (_ringSprite != null && _ringSprite.bounds.size.x > 0.01f)
                _ringWorldDiameter = _ringSprite.bounds.size.x;
            if (_squareSprite != null && _squareSprite.bounds.size.x > 0.01f)
                _squareWorldDiameter = _squareSprite.bounds.size.x;
            _spriteWorldDiameter = _ringWorldDiameter;

            // Layer 1: Primary expanding plasma wavefront
            var pGo = new GameObject("WavePrimaryVFX");
            pGo.transform.SetParent(transform, false);
            _primaryTr = pGo.transform;
            _primarySr = pGo.AddComponent<SpriteRenderer>();
            _primarySr.sprite = _ringSprite;
            _primarySr.sharedMaterial = additiveMat;
            _primarySr.sortingOrder = 16;

            // Layer 2: Counter-rotating trailing resonance echo
            var eGo = new GameObject("WaveEchoVFX");
            eGo.transform.SetParent(transform, false);
            _echoTr = eGo.transform;
            _echoSr = eGo.AddComponent<SpriteRenderer>();
            _echoSr.sprite = _ringSprite;
            _echoSr.sharedMaterial = additiveMat;
            _echoSr.sortingOrder = 15;

            gameObject.SetActive(false);
        }

        public void Activate(int waveId, WavePayload initialPayload)
        {
            WaveId = waveId;
            payload = initialPayload;
            IsActive = true;
            _hitNodes.Clear();
            _bouncedEdges = 0;
            _spinDir = (waveId % 2 == 0) ? 1f : -1f;
            _isSquareWave = (payload.flags & WaveTag.SquareWave) != 0;

            Sprite chosen = _isSquareWave ? _squareSprite : _ringSprite;
            _spriteWorldDiameter = _isSquareWave ? _squareWorldDiameter : _ringWorldDiameter;
            _primarySr.sprite = chosen;
            _echoSr.sprite = chosen;

            transform.position = new Vector3(payload.origin.x, payload.origin.y, -0.06f);
            if (_isSquareWave)
            {
                // Basic Square Wave stays crisp axis-aligned; Tesseract Artifact tilts echo layer 45 deg for 4D hypercube look!
                bool hasTesseract = ModManager.Instance != null && ModManager.Instance.FindModById("evo_tesseract_array") != null;
                _primaryTr.localRotation = Quaternion.identity;
                _echoTr.localRotation = hasTesseract ? Quaternion.Euler(0f, 0f, 45f) : Quaternion.identity;
            }
            else
            {
                float startAngle = Random.Range(0f, 360f);
                _primaryTr.localRotation = Quaternion.Euler(0f, 0f, startAngle);
                _echoTr.localRotation = Quaternion.Euler(0f, 0f, startAngle + 45f);
            }

            gameObject.SetActive(true);
            UpdateRingVisual(0f);
        }

        public bool HasHitNode(int nodeId) => _hitNodes.Contains(nodeId);
        public void MarkNodeHit(int nodeId) => _hitNodes.Add(nodeId);

        public bool HasBouncedEdge(int edgeBit) => (_bouncedEdges & (1 << edgeBit)) != 0;
        public void MarkBouncedEdge(int edgeBit) => _bouncedEdges |= (byte)(1 << edgeBit);

        /// <summary>Consumable 【相位折叠】: resets expanding radius back to origin for a full second expansion.</summary>
        public void ResetForPhaseFold()
        {
            if (!IsActive) return;
            payload.currentRadius = 0.14f;
            _hitNodes.Clear();
            _bouncedEdges = 0;
            UpdateRingVisual(0f);
        }

        public bool Step(float dt)
        {
            if (!IsActive) return false;

            float progress = Mathf.Clamp01(payload.currentRadius / Mathf.Max(0.01f, payload.maxRadius));
            // Gentle deceleration near the end so the wave feels like its energy is naturally dissipating
            float speedScale = progress > 0.65f ? Mathf.Lerp(1f, 0.58f, (progress - 0.65f) / 0.35f) : 1f;
            payload.currentRadius += payload.speed * speedScale * dt;

            if (payload.currentRadius >= payload.maxRadius)
            {
                Deactivate(raiseFadedEvent: true);
                return false;
            }

            UpdateRingVisual(dt);

            if (WeaveGridRenderer.Instance != null)
            {
                float curProg = payload.currentRadius / Mathf.Max(0.1f, payload.maxRadius);
                float strength = Mathf.Lerp(2.1f, 0.15f, curProg);
                WeaveGridRenderer.Instance.ApplyRingImpulse(
                    payload.origin,
                    payload.currentRadius,
                    0.85f,
                    strength,
                    payload.color
                );
            }

            return true;
        }

        public void ConsumeEarly()
        {
            if (!IsActive) return;
            Deactivate(raiseFadedEvent: false);
        }

        public void ForceClear()
        {
            if (!IsActive) return;
            IsActive = false;
            gameObject.SetActive(false);
        }

        private void Deactivate(bool raiseFadedEvent)
        {
            IsActive = false;
            gameObject.SetActive(false);
            if (raiseFadedEvent)
            {
                GameEvents.RaiseWaveFaded(this);
            }
        }

        private void UpdateRingVisual(float dt)
        {
            float progress = Mathf.Clamp01(payload.currentRadius / Mathf.Max(0.01f, payload.maxRadius));

            // Smooth punch-in (0..7%) and long silky ease-out dissipation (40%..100%)
            float fadeIn = Mathf.Clamp01(progress / 0.07f);
            float outT = progress <= 0.40f ? 0f : Mathf.Clamp01((progress - 0.40f) / 0.60f);
            float fadeOut = Mathf.Pow(1f - outT, 2.1f);
            float primaryFade = fadeIn * fadeOut;

            // Echo ring dissolves slightly earlier for layered dissipation feel
            float echoOutT = progress <= 0.30f ? 0f : Mathf.Clamp01((progress - 0.30f) / 0.62f);
            float echoFade = fadeIn * Mathf.Pow(1f - echoOutT, 2.0f) * 0.48f;

            // Match visual plasma rim (~86% of sprite diameter) accurately to physical collision radius
            float targetDiameter = (payload.currentRadius * 2f) / 0.86f;
            float primaryScale = targetDiameter / Mathf.Max(0.01f, _spriteWorldDiameter);
            float echoScale = primaryScale * 0.87f;

            _primaryTr.localScale = new Vector3(primaryScale, primaryScale, 1f);
            _echoTr.localScale = new Vector3(echoScale, echoScale, 1f);

            if (dt > 0f && !_isSquareWave)
            {
                bool isBlast = (payload.flags & WaveTag.SingularityBlast) != 0;
                float spinSpeed = (isBlast ? 95f : 52f) * Mathf.Lerp(1f, 0.45f, outT);
                _primaryTr.Rotate(0f, 0f, _spinDir * spinSpeed * dt);
                _echoTr.Rotate(0f, 0f, -_spinDir * (spinSpeed * 1.45f) * dt);
            }
            else if (dt > 0f && _isSquareWave)
            {
                // Keep outer square axis-aligned to match Chebyshev hitbox; rotate inner echo only for Tesseract Artifact!
                if (ModManager.Instance != null && ModManager.Instance.FindModById("evo_tesseract_array") != null)
                    _echoTr.Rotate(0f, 0f, -_spinDir * 68f * dt);
            }

            // Premultiply BOTH RGB and Alpha by fade so URP Additive + Bloom dissolves cleanly to pure zero
            Color basePrimary = Color.Lerp(Color.white * 1.15f, payload.color * 1.1f, 0.72f);
            _primarySr.color = new Color(
                basePrimary.r * primaryFade,
                basePrimary.g * primaryFade,
                basePrimary.b * primaryFade,
                primaryFade
            );

            Color baseEcho = payload.color * 0.95f;
            _echoSr.color = new Color(
                baseEcho.r * echoFade,
                baseEcho.g * echoFade,
                baseEcho.b * echoFade,
                echoFade
            );
        }
    }
}

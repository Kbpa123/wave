using UnityEngine;

namespace ResonanceStorm
{
    /// <summary>
    /// Sprite-based Polar Quantum Sonar Radar Background (zero MeshTopology.Lines):
    /// - Two slowly counter-rotating pixel-art sonar dial layers (radar_sonar_dial.png)
    /// - Driven by PolarRadarPulse.shader: subtle sonar sweep at idle (10%~14% opacity)
    ///   plus real-time radial UV ripple warp & local neon ignition wherever waves or blasts pass!
    /// </summary>
    public class WeaveGridRenderer : MonoBehaviour
    {
        public static WeaveGridRenderer Instance { get; private set; }

        private struct PulseWave
        {
            public Vector2 Center;
            public float Radius;
            public float Strength;
            public float ExpandSpeed;
        }

        private Transform _outerDialTr;
        private Transform _innerDialTr;
        private Material _outerMat;
        private Material _innerMat;

        private readonly PulseWave[] _pulses = new PulseWave[4];
        private int _pulseCursor;

        private Color _moodTint = new Color(0.24f, 0.96f, 1.00f, 1f);
        private Color _targetMoodTint = new Color(0.24f, 0.96f, 1.00f, 1f);
        private Vector2 _polarOrigin = new Vector2(2.5f, 0f);
        private bool _built;

        private void Awake()
        {
            Instance = this;
            GameEvents.OnMultiplierChanged += HandleMultMood;
            GameEvents.OnRoundStarted += _ => HandleMultMood(1f);
        }

        private void Start()
        {
            if (!_built) BuildSonarVisuals(_polarOrigin);
        }

        private void OnDestroy()
        {
            GameEvents.OnMultiplierChanged -= HandleMultMood;
            if (_outerMat != null) Destroy(_outerMat);
            if (_innerMat != null) Destroy(_innerMat);
            if (Instance == this) Instance = null;
        }

        public void InitializePolarCenter(Vector2 center)
        {
            _polarOrigin = center;
            BuildSonarVisuals(center);
        }

        private void HandleMultMood(float mult)
        {
            if (mult >= 30f)
                _targetMoodTint = new Color(1.00f, 0.84f, 0.22f, 1f); // Solar Gold climax
            else if (mult >= 15f)
                _targetMoodTint = new Color(1.00f, 0.26f, 0.72f, 1f); // Warm Magenta surge
            else
                _targetMoodTint = new Color(0.24f, 0.96f, 1.00f, 1f); // Quantum Cyan
        }

        private void BuildSonarVisuals(Vector2 origin)
        {
            if (_built)
            {
                if (_outerDialTr != null) _outerDialTr.position = new Vector3(origin.x, origin.y, 1.25f);
                if (_innerDialTr != null) _innerDialTr.position = new Vector3(origin.x, origin.y, 1.15f);
                return;
            }

            _built = true;
            PixelAssetFactory.EnsureInitialized();

            Sprite dialSprite = PixelAssetFactory.RadarSonarDialSprite;
            if (dialSprite == null) return;

            Shader sh = Shader.Find("ResonanceStorm/PolarRadarPulse");
            Material baseMat = sh != null ? new Material(sh) : PixelAssetFactory.CreateVertexColorMaterial(additive: true);

            // Layer 1: Large outer 360-degree polar sonar dial (slow clockwise rotation)
            _outerMat = new Material(baseMat);
            _outerMat.SetColor("_Color", new Color(0.26f, 0.85f, 1.0f, 0.14f));
            _outerMat.SetFloat("_SweepSpeed", 0.14f);

            var outerGo = new GameObject("PolarSonar_OuterDial");
            outerGo.transform.SetParent(transform, false);
            outerGo.transform.position = new Vector3(origin.x, origin.y, 1.25f);
            float outerScale = 15.8f / Mathf.Max(0.01f, dialSprite.bounds.size.x);
            outerGo.transform.localScale = new Vector3(outerScale, outerScale, 1f);
            var outerSr = outerGo.AddComponent<SpriteRenderer>();
            outerSr.sprite = dialSprite;
            outerSr.sharedMaterial = _outerMat;
            outerSr.sortingOrder = -8;
            _outerDialTr = outerGo.transform;

            // Layer 2: Inner counter-rotating harmonic sub-dial
            _innerMat = new Material(baseMat);
            _innerMat.SetColor("_Color", new Color(0.20f, 0.76f, 0.96f, 0.09f));
            _innerMat.SetFloat("_SweepSpeed", -0.22f);

            var innerGo = new GameObject("PolarSonar_InnerDial");
            innerGo.transform.SetParent(transform, false);
            innerGo.transform.position = new Vector3(origin.x, origin.y, 1.15f);
            float innerScale = 9.4f / Mathf.Max(0.01f, dialSprite.bounds.size.x);
            innerGo.transform.localScale = new Vector3(innerScale, innerScale, 1f);
            var innerSr = innerGo.AddComponent<SpriteRenderer>();
            innerSr.sprite = dialSprite;
            innerSr.sharedMaterial = _innerMat;
            innerSr.sortingOrder = -7;
            _innerDialTr = innerGo.transform;

            if (sh != null) Destroy(baseMat);
        }

        private void Update()
        {
            if (!_built) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _moodTint = Color.Lerp(_moodTint, _targetMoodTint, 1f - Mathf.Exp(-3.2f * dt));

            // Slow counter-rotating mechanical sonar movement
            if (_outerDialTr != null) _outerDialTr.Rotate(0f, 0f, -3.2f * dt);
            if (_innerDialTr != null) _innerDialTr.Rotate(0f, 0f, 5.4f * dt);

            // Decay active wave ripple slots & upload to PolarRadarPulse shader
            for (int i = 0; i < _pulses.Length; i++)
            {
                if (_pulses[i].Strength > 0.001f)
                {
                    _pulses[i].Radius += _pulses[i].ExpandSpeed * dt;
                    _pulses[i].Strength = Mathf.MoveTowards(_pulses[i].Strength, 0f, 2.2f * dt);
                }
            }

            UploadUniforms(_outerMat);
            UploadUniforms(_innerMat);
        }

        private void UploadUniforms(Material mat)
        {
            if (mat == null) return;
            mat.SetColor("_MoodColor", _moodTint);
            for (int i = 0; i < 4; i++)
            {
                var p = _pulses[i];
                mat.SetVector($"_Wave{i}", new Vector4(p.Center.x, p.Center.y, p.Radius, p.Strength));
            }
        }

        /// <summary>Feeds expanding wave ring into the PolarRadarPulse shader for radial warp + local ignition.</summary>
        public void ApplyRingImpulse(Vector2 center, float radius, float bandWidth, float force, Color color)
        {
            // Reuse existing slot for the same wave center if present
            int slot = -1;
            for (int i = 0; i < _pulses.Length; i++)
            {
                if (_pulses[i].Strength > 0.05f && Vector2.SqrMagnitude(_pulses[i].Center - center) < 0.04f)
                {
                    slot = i;
                    break;
                }
            }
            if (slot < 0)
            {
                slot = _pulseCursor;
                _pulseCursor = (_pulseCursor + 1) % _pulses.Length;
            }

            _pulses[slot].Center = center;
            _pulses[slot].Radius = radius;
            _pulses[slot].Strength = Mathf.Clamp01(force * 0.55f);
            _pulses[slot].ExpandSpeed = 0f; // Updated live each frame by WaveInstance
        }

        /// <summary>Feeds an expanding radial shock ripple from node explosions & singularities.</summary>
        public void ApplyPointImpulse(Vector2 center, float radius, float force, Color color)
        {
            int slot = _pulseCursor;
            _pulseCursor = (_pulseCursor + 1) % _pulses.Length;
            _pulses[slot].Center = center;
            _pulses[slot].Radius = 0.25f;
            _pulses[slot].Strength = Mathf.Clamp01(force * 0.35f);
            _pulses[slot].ExpandSpeed = Mathf.Clamp(radius * 2.2f, 4.5f, 11f);
        }
    }
}

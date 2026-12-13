using UnityEngine;

namespace ResonanceStorm
{
    /// <summary>
    /// Energy node behavior for all 4 archetypes: Normal, Prism, Amplifier, Singularity.
    /// </summary>
    public class NodeController : MonoBehaviour
    {
        public int NodeId { get; private set; }
        public NodeType Type { get; private set; }
        public bool IsAlive { get; private set; }
        public Vector2 Position2D => new Vector2(transform.position.x, transform.position.y);

        private SpriteRenderer _sr;
        private SpriteRenderer _glowSr;
        private Transform _glowTr;
        private SpriteRenderer _groundPadSr;
        private Transform _scanRingTr;
        private SpriteRenderer _scanRingSr;
        private Transform _innerChild;
        private Transform _ringChild;
        private SpriteRenderer _ringSr;
        private SpriteRenderer _lockBracketSr;
        private Transform _lockBracketTr;
        private float _baseScale = 1f;
        private float _animPhase;
        private float _scanSpinSpeed;
        private bool _isTargeted;
        private float _lockSnapTimer;
        private bool _synergyHighlighted;

        // Singularity dual-wave clamping & charge state
        private int _clampedWaveId = -1;
        private float _clampDeadline = -1f;
        private int _absorbedChargeCount;
        private float _flashTimer;
        private float _singularityDustTimer;

        // AegisCore, HarmonicVault, EntropyParasite, v5.0 ThresholdShield & Schrödinger's Box state
        private float _shieldBrokenUntil;
        private bool _shieldWasBroken;
        private int _vaultCharges;
        private SpriteRenderer[] _vaultPips;
        private int _parasiteAbsorbs;
        private bool _hasThresholdShield;
        private float _reqPower;
        private float _reqMult;
        private SpriteRenderer _thresholdRingSr;
        private bool _schrodingerGoldState = true;
        private float _schrodingerToggleTimer;

        // Quantum Entangle (Prism survival) & Triple Harmonic Overdrive tracking
        private int _entangleTriggers;
        private float _entangleCooldownUntil;
        private int _recentHitCount;
        private int _lastHitWaveId = -1;
        private float _recentHitWindowEnd;

        // Prism binary cross-orbit satellites & v4.0 smooth orbital beat advance
        private Transform[,] _prismSatellites;
        private float _ampOuterAngle;
        private float _ampInnerAngle;
        private bool _isOrbitStepping;
        private Vector2 _orbitStepStart;
        private Vector2 _orbitStepTarget;
        private float _orbitStepTimer;
        private const float OrbitStepDuration = 0.28f;

        public int BaseScore
        {
            get
            {
                switch (Type)
                {
                    case NodeType.Prism: return 25;
                    case NodeType.Amplifier: return 15;
                    case NodeType.Singularity: return 120;
                    case NodeType.AegisCore: return 90;
                    case NodeType.HarmonicVault: return 180;
                    case NodeType.GravityBeacon: return 45;
                    case NodeType.Nullifier: return 80;
                    case NodeType.VolatileMine: return 60;
                    case NodeType.EntropyParasite: return 250;
                    case NodeType.SchrodingerBox: return 100;
                    default:
                        bool halfScore = GameManager.Instance != null &&
                                         GameManager.Instance.ActiveBossArchetype == BossArchetype.InsulatedSingularity;
                        return halfScore ? 5 : 10;
                }
            }
        }

        public Color ThemeColor
        {
            get
            {
                switch (Type)
                {
                    case NodeType.Prism: return new Color(0.25f, 1.25f, 1.35f, 1f);
                    case NodeType.Amplifier: return new Color(1.4f, 1.05f, 0.2f, 1f);
                    case NodeType.Singularity: return new Color(1.4f, 0.25f, 1.4f, 1f);
                    case NodeType.AegisCore: return new Color(0.20f, 1.35f, 0.85f, 1f);
                    case NodeType.HarmonicVault: return new Color(1.45f, 0.48f, 0.22f, 1f);
                    case NodeType.GravityBeacon: return new Color(0.76f, 0.42f, 1.45f, 1f);
                    case NodeType.Nullifier: return new Color(1.40f, 0.16f, 0.22f, 1f);
                    case NodeType.VolatileMine: return new Color(1.45f, 0.52f, 0.08f, 1f);
                    case NodeType.EntropyParasite: return new Color(1.15f, 0.12f, 0.46f, 1f);
                    case NodeType.SchrodingerBox: return _schrodingerGoldState ? new Color(1.45f, 0.92f, 0.22f, 1f) : new Color(1.35f, 0.16f, 0.24f, 1f);
                    default: return new Color(1.1f, 1.15f, 1.25f, 1f);
                }
            }
        }

        public void Initialize(int id, NodeType type, Vector2 position)
        {
            PixelAssetFactory.EnsureInitialized();
            NodeId = id;
            Type = type;
            IsAlive = true;
            _clampedWaveId = -1;
            _clampDeadline = -1f;
            _absorbedChargeCount = 0;
            _shieldBrokenUntil = -1f;
            _shieldWasBroken = false;
            _vaultCharges = 0;
            _parasiteAbsorbs = 0;
            _flashTimer = 0f;
            _entangleTriggers = 0;
            _entangleCooldownUntil = 0f;
            _recentHitCount = 0;
            _lastHitWaveId = -1;
            _recentHitWindowEnd = 0f;
            _animPhase = Random.Range(0f, Mathf.PI * 2f);

            transform.position = new Vector3(position.x, position.y, 0f);
            transform.rotation = Quaternion.identity;

            if (_sr == null)
            {
                _sr = gameObject.AddComponent<SpriteRenderer>();
                _sr.sharedMaterial = PixelAssetFactory.CreateVertexColorMaterial(additive: false);
                _sr.sortingOrder = 10;
            }

            switch (type)
            {
                case NodeType.Normal:
                    _sr.sprite = PixelAssetFactory.NormalNodeSprite;
                    _baseScale = 0.55f; // 30% smaller crisp pure-white cross-star mote
                    break;
                case NodeType.Prism:
                    _sr.sprite = PixelAssetFactory.PrismNodeSprite;
                    _baseScale = 1.06f; // Binary Cross-Orbit Body (双星交叉轨道体)
                    EnsureDualInnerCore(PixelAssetFactory.PrismInnerCoreSprite, new Color(0.85f, 1.38f, 1.48f, 0.95f), 0.72f);
                    EnsurePrismBinarySatellites();
                    break;
                case NodeType.Amplifier:
                    _sr.sprite = PixelAssetFactory.AmplifierNodeSprite;
                    _baseScale = 1.02f; // Acoustic Resonance Tuning Ring (声学谐振音叉环)
                    EnsureDualInnerCore(PixelAssetFactory.AmplifierInnerCoreSprite, new Color(1.35f, 1.12f, 0.42f, 0.96f), 1.0f);
                    _ampOuterAngle = Random.Range(0f, 360f);
                    _ampInnerAngle = Random.Range(0f, 360f);
                    break;
                case NodeType.Singularity:
                    _sr.sprite = PixelAssetFactory.SingularityCoreSprite;
                    _baseScale = 1.56f; // 1.5x larger gravitational visual centerpiece
                    EnsureSingularityRing();
                    break;
                case NodeType.AegisCore:
                    _sr.sprite = PixelAssetFactory.AegisCoreSprite;
                    _baseScale = 1.18f;
                    EnsureAegisShield();
                    break;
                case NodeType.HarmonicVault:
                    _sr.sprite = PixelAssetFactory.HarmonicVaultCoreSprite;
                    _baseScale = 1.28f;
                    EnsureHarmonicVaultVisuals();
                    break;
                case NodeType.GravityBeacon:
                    _sr.sprite = PixelAssetFactory.PrismInnerCoreSprite;
                    _baseScale = 1.35f;
                    EnsureDualInnerCore(PixelAssetFactory.NodeScanRingSprite, new Color(0.82f, 0.48f, 1.45f, 0.95f), 0.95f);
                    break;
                case NodeType.Nullifier:
                    _sr.sprite = PixelAssetFactory.NullifierHazardSprite;
                    _baseScale = 1.15f;
                    break;
                case NodeType.VolatileMine:
                    _sr.sprite = PixelAssetFactory.VolatileMineSprite;
                    _baseScale = 1.12f;
                    break;
                case NodeType.EntropyParasite:
                    _sr.sprite = PixelAssetFactory.EntropyParasiteSprite;
                    _baseScale = 1.42f;
                    break;
                case NodeType.SchrodingerBox:
                    _sr.sprite = PixelAssetFactory.AmplifierNodeSprite;
                    _baseScale = 1.18f;
                    _schrodingerGoldState = Random.value > 0.5f;
                    _schrodingerToggleTimer = 0.45f;
                    EnsureDualInnerCore(PixelAssetFactory.PrismInnerCoreSprite, new Color(1.4f, 0.95f, 0.35f, 1f), 0.9f);
                    break;
            }

            _sr.color = Color.white;
            transform.localScale = Vector3.one * _baseScale;
            EnsureGlowHalo();
            EnsureGroundGlowPad();
            EnsureScanRing();
            EnsureTargetLockBracket();
            _isTargeted = false;
            gameObject.SetActive(true);
        }

        private void OnEnable()
        {
            GameEvents.OnModHovered += HandleModHovered;
        }

        private void OnDisable()
        {
            GameEvents.OnModHovered -= HandleModHovered;
        }

        private void HandleModHovered(string modId)
        {
            if (string.IsNullOrEmpty(modId))
            {
                _synergyHighlighted = false;
                return;
            }

            switch (modId)
            {
                case "echo_chamber":
                    _synergyHighlighted = Type == NodeType.Prism || IsNearArenaWall();
                    break;
                case "harmonic_split":
                    _synergyHighlighted = Type == NodeType.Prism || Type == NodeType.Singularity;
                    break;
                case "planck_shear":
                    _synergyHighlighted = Type == NodeType.Prism || Type == NodeType.Normal;
                    break;
                case "gravity_well":
                    _synergyHighlighted = true; // Pulls all nearby nodes
                    break;
                case "superconduct_weave":
                    _synergyHighlighted = Type == NodeType.Prism || Type == NodeType.Amplifier;
                    break;
                default:
                    _synergyHighlighted = false;
                    break;
            }
        }

        private bool IsNearArenaWall()
        {
            if (WaveManager.Instance == null) return false;
            Rect b = WaveManager.Instance.ArenaBounds;
            Vector2 p = Position2D;
            return (p.x - b.xMin < 2.6f) || (b.xMax - p.x < 2.6f) || (p.y - b.yMin < 2.2f) || (b.yMax - p.y < 2.2f);
        }

        public void SetTargeted(bool targeted)
        {
            bool newlyTargeted = targeted && !_isTargeted;
            _isTargeted = targeted;
            if (_lockBracketSr != null)
                _lockBracketSr.enabled = targeted && IsAlive;

            if (newlyTargeted && IsAlive)
            {
                _lockSnapTimer = 0.10f; // Crisp 0.1s snap-tighten lock-on animation
                if (AudioSynthManager.Instance != null)
                    AudioSynthManager.Instance.PlayFocusTick();
            }
        }

        /// <summary>v5.0 Hard Threshold Shield (REQ: power >= minPower OR Mult >= minMult; never punishes OP builds!).</summary>
        public void ApplyThresholdShield(float minPower, float minMult)
        {
            _hasThresholdShield = true;
            _reqPower = minPower;
            _reqMult = minMult;
            if (_thresholdRingSr == null)
            {
                var go = new GameObject("ThresholdArmorRing");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, 0f, -0.03f);
                go.transform.localScale = Vector3.one * 1.24f;
                _thresholdRingSr = go.AddComponent<SpriteRenderer>();
                _thresholdRingSr.sprite = PixelAssetFactory.AegisShieldSprite;
                _thresholdRingSr.sharedMaterial = PixelAssetFactory.CreateVertexColorMaterial(additive: true);
                _thresholdRingSr.color = new Color(0.18f, 0.72f, 0.92f, 0.88f);
                _thresholdRingSr.sortingOrder = 14;
            }
        }

        private void EnsureGroundGlowPad()
        {
            if (_groundPadSr == null)
            {
                var padGo = new GameObject("GroundGlowPad");
                padGo.transform.SetParent(transform, false);
                padGo.transform.localPosition = new Vector3(0f, 0f, 0.82f);
                _groundPadSr = padGo.AddComponent<SpriteRenderer>();
                _groundPadSr.sprite = PixelAssetFactory.NodeGlowHaloSprite;
                _groundPadSr.sharedMaterial = PixelAssetFactory.CreateVertexColorMaterial(additive: true);
                _groundPadSr.sortingOrder = -3; // Softly illuminates the polar radar rings right underneath the node
            }

            float padScale = Type == NodeType.Singularity ? 3.2f : (Type == NodeType.Normal ? 2.4f : 2.8f);
            _groundPadSr.transform.localScale = Vector3.one * padScale;
            Color c = ThemeColor;
            c.a = 0.15f;
            _groundPadSr.color = c;
        }

        private void EnsureTargetLockBracket()
        {
            if (_lockBracketSr == null)
            {
                var lockGo = new GameObject("TargetLockBracket");
                lockGo.transform.SetParent(transform, false);
                lockGo.transform.localPosition = new Vector3(0f, 0f, -0.04f);
                _lockBracketSr = lockGo.AddComponent<SpriteRenderer>();
                _lockBracketSr.sprite = PixelAssetFactory.TargetLockBracketSprite;
                _lockBracketSr.sharedMaterial = PixelAssetFactory.CreateVertexColorMaterial(additive: true);
                _lockBracketSr.sortingOrder = 18;
                _lockBracketTr = lockGo.transform;
            }

            float lockScale = Type == NodeType.Singularity ? 1.38f : (Type == NodeType.Normal ? 1.45f : 1.32f);
            _lockBracketTr.localScale = Vector3.one * lockScale;
            _lockBracketSr.color = new Color(1.25f, 1.30f, 1.35f, 0.95f);
            _lockBracketSr.enabled = false;
        }

        private void EnsureDualInnerCore(Sprite coreSprite, Color tint, float localScale)
        {
            if (_innerChild != null)
            {
                _innerChild.gameObject.SetActive(true);
                return;
            }
            var innerGo = new GameObject("DualInnerCore");
            innerGo.transform.SetParent(transform, false);
            innerGo.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            innerGo.transform.localScale = Vector3.one * localScale;
            var isr = innerGo.AddComponent<SpriteRenderer>();
            isr.sprite = coreSprite;
            isr.sharedMaterial = PixelAssetFactory.CreateVertexColorMaterial(additive: true);
            isr.color = tint;
            isr.sortingOrder = 11;
            _innerChild = innerGo.transform;
        }

        private void EnsureScanRing()
        {
            if (_scanRingTr == null)
            {
                var ringGo = new GameObject("OrbitalScanRing");
                ringGo.transform.SetParent(transform, false);
                ringGo.transform.localPosition = new Vector3(0f, 0f, 0.03f);
                _scanRingSr = ringGo.AddComponent<SpriteRenderer>();
                _scanRingSr.sprite = PixelAssetFactory.NodeScanRingSprite;
                _scanRingSr.sharedMaterial = PixelAssetFactory.CreateVertexColorMaterial(additive: true);
                _scanRingSr.sortingOrder = 9;
                _scanRingTr = ringGo.transform;
            }

            _scanRingTr.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            float ringScale = Type == NodeType.Singularity ? 1.52f : (Type == NodeType.Normal ? 1.24f : 1.38f);
            _scanRingTr.localScale = Vector3.one * ringScale;
            _scanSpinSpeed = (NodeId % 2 == 0 ? 1f : -1f) * Random.Range(16f, 28f);

            Color rc = ThemeColor;
            rc.a = Type == NodeType.Normal ? 0.28f : 0.42f;
            _scanRingSr.color = rc;
        }

        private void EnsureGlowHalo()
        {
            if (_glowSr == null)
            {
                var glowGo = new GameObject("SoftGlowHalo");
                glowGo.transform.SetParent(transform, false);
                glowGo.transform.localPosition = new Vector3(0f, 0f, 0.04f);
                _glowSr = glowGo.AddComponent<SpriteRenderer>();
                _glowSr.sprite = PixelAssetFactory.NodeGlowHaloSprite;
                _glowSr.sharedMaterial = PixelAssetFactory.CreateVertexColorMaterial(additive: true);
                _glowSr.sortingOrder = 8;
                _glowTr = glowGo.transform;
            }

            Color glowCol = ThemeColor;
            glowCol.a = Type == NodeType.Normal ? 0.36f : 0.55f;
            _glowSr.color = glowCol;
            float haloScale = Type == NodeType.Singularity ? 1.55f : (Type == NodeType.Normal ? 1.15f : 1.32f);
            _glowTr.localScale = Vector3.one * haloScale;
        }

        private void EnsurePrismBinarySatellites()
        {
            if (_prismSatellites != null) return;
            const int satCount = 2;
            const int trailBeads = 4; // 0 = bright satellite head, 1..3 = fading short cometary tail
            _prismSatellites = new Transform[satCount, trailBeads];
            var addMat = PixelAssetFactory.CreateVertexColorMaterial(additive: true);

            for (int s = 0; s < satCount; s++)
            {
                for (int b = 0; b < trailBeads; b++)
                {
                    var beadGo = new GameObject($"OrbitSat_{s}_{b}");
                    beadGo.transform.SetParent(transform, false);
                    var bsr = beadGo.AddComponent<SpriteRenderer>();
                    bsr.sprite = PixelAssetFactory.PrismInnerCoreSprite;
                    bsr.sharedMaterial = addMat;
                    bsr.sortingOrder = 13 - b;

                    float frac = 1f - (b / (float)trailBeads);
                    float scale = b == 0 ? 0.44f : Mathf.Lerp(0.14f, 0.30f, frac);
                    beadGo.transform.localScale = Vector3.one * scale;
                    bsr.color = b == 0
                        ? new Color(1.15f, 1.40f, 1.45f, 1f)
                        : new Color(0.24f, 0.95f, 1.35f, frac * frac * 0.72f);

                    _prismSatellites[s, b] = beadGo.transform;
                }
            }
        }

        private void UpdatePrismSatellites(float t)
        {
            if (_prismSatellites == null) return;
            const float a = 0.41f;  // Matches 41px / 100 PPU elliptical orbit sprite
            const float b = 0.155f; // Matches 15.5px / 100 PPU elliptical orbit sprite
            float tiltRad = 34f * Mathf.Deg2Rad;
            float cosT = Mathf.Cos(tiltRad);
            float sinT = Mathf.Sin(tiltRad);

            for (int s = 0; s < 2; s++)
            {
                float dir = s == 0 ? 1f : -1f;
                float speed = s == 0 ? 5.1f : 5.7f;
                float baseAng = t * speed * dir + (s * Mathf.PI);
                float tiltSign = s == 0 ? 1f : -1f;

                for (int k = 0; k < 4; k++)
                {
                    // Short cometary trail lagging slightly behind along the exact tilted ellipse
                    float ang = baseAng - dir * (k * 0.19f);
                    float ex = Mathf.Cos(ang) * a;
                    float ey = Mathf.Sin(ang) * b;

                    // Rotate ellipse by +34° (sat 0) or -34° (sat 1)
                    float lx = ex * cosT - ey * (sinT * tiltSign);
                    float ly = ex * (sinT * tiltSign) + ey * cosT;
                    _prismSatellites[s, k].localPosition = new Vector3(lx, ly, -0.025f);
                }
            }
        }

        private void EnsureSingularityRing()
        {
            if (_ringChild != null)
            {
                _ringChild.gameObject.SetActive(true);
                return;
            }
            var ringGo = new GameObject("AccretionRing");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            _ringSr = ringGo.AddComponent<SpriteRenderer>();
            _ringSr.sprite = PixelAssetFactory.SingularityRingSprite;
            _ringSr.sharedMaterial = PixelAssetFactory.CreateVertexColorMaterial(additive: false);
            _ringSr.sortingOrder = 9;
            _ringChild = ringGo.transform;
        }

        private void EnsureAegisShield()
        {
            if (_ringChild != null)
            {
                _ringChild.gameObject.SetActive(true);
                return;
            }
            var shieldGo = new GameObject("AegisPlasmaShield");
            shieldGo.transform.SetParent(transform, false);
            shieldGo.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            _ringSr = shieldGo.AddComponent<SpriteRenderer>();
            _ringSr.sprite = PixelAssetFactory.AegisShieldSprite;
            _ringSr.sharedMaterial = PixelAssetFactory.CreateVertexColorMaterial(additive: true);
            _ringSr.color = new Color(0.24f, 1.30f, 0.90f, 0.95f);
            _ringSr.sortingOrder = 12;
            _ringChild = shieldGo.transform;
        }

        private void EnsureHarmonicVaultVisuals()
        {
            if (_ringChild == null)
            {
                var ringGo = new GameObject("VaultOuterRing");
                ringGo.transform.SetParent(transform, false);
                ringGo.transform.localPosition = new Vector3(0f, 0f, 0.02f);
                _ringSr = ringGo.AddComponent<SpriteRenderer>();
                _ringSr.sprite = PixelAssetFactory.HarmonicVaultRingSprite;
                _ringSr.sharedMaterial = PixelAssetFactory.CreateVertexColorMaterial(additive: true);
                _ringSr.color = new Color(1.25f, 0.45f, 0.22f, 0.90f);
                _ringSr.sortingOrder = 9;
                _ringChild = ringGo.transform;
            }

            if (_vaultPips == null)
            {
                _vaultPips = new SpriteRenderer[3];
                var addMat = PixelAssetFactory.CreateVertexColorMaterial(additive: true);
                for (int i = 0; i < 3; i++)
                {
                    float ang = (i * 120f + 90f) * Mathf.Deg2Rad;
                    var pipGo = new GameObject($"VaultPip_{i}");
                    pipGo.transform.SetParent(_ringChild, false);
                    pipGo.transform.localPosition = new Vector3(Mathf.Cos(ang) * 0.44f, Mathf.Sin(ang) * 0.44f, -0.03f);
                    pipGo.transform.localScale = Vector3.one * 0.48f;
                    var psr = pipGo.AddComponent<SpriteRenderer>();
                    psr.sprite = PixelAssetFactory.PrismInnerCoreSprite;
                    psr.sharedMaterial = addMat;
                    psr.sortingOrder = 13;
                    psr.color = new Color(0.45f, 0.16f, 0.14f, 0.55f); // Uncharged dim crimson
                    _vaultPips[i] = psr;
                }
            }
        }

        /// <summary>v4.0 Semi-turn-based orbital beat: smoothly advances Prism/Amplifier 15° clockwise along the radar orbit.</summary>
        public void AdvanceOrbitByDegrees(float cwDegrees, Vector2 center, Rect arenaBounds)
        {
            if (!IsAlive) return;
            if (Type != NodeType.Prism && Type != NodeType.Amplifier) return;

            Vector2 cur = _isOrbitStepping ? _orbitStepTarget : Position2D;
            Vector2 rel = cur - center;
            float rad = -cwDegrees * Mathf.Deg2Rad; // Clockwise in Unity XY
            float cs = Mathf.Cos(rad);
            float sn = Mathf.Sin(rad);
            Vector2 next = center + new Vector2(rel.x * cs - rel.y * sn, rel.x * sn + rel.y * cs);
            next.x = Mathf.Clamp(next.x, arenaBounds.xMin + 0.65f, arenaBounds.xMax - 0.65f);
            next.y = Mathf.Clamp(next.y, arenaBounds.yMin + 0.65f, arenaBounds.yMax - 0.65f);

            _orbitStepStart = Position2D;
            _orbitStepTarget = next;
            _orbitStepTimer = 0f;
            _isOrbitStepping = true;
        }

        private void Update()
        {
            if (!IsAlive) return;
            float t = Time.time + _animPhase;

            // Smooth 0.28s clockwise orbital beat interpolation
            if (_isOrbitStepping)
            {
                _orbitStepTimer += Time.deltaTime;
                float u = Mathf.Clamp01(_orbitStepTimer / OrbitStepDuration);
                float ease = 1f - (1f - u) * (1f - u);
                Vector2 p = Vector2.Lerp(_orbitStepStart, _orbitStepTarget, ease);
                transform.position = new Vector3(p.x, p.y, 0f);
                if (u >= 1f) _isOrbitStepping = false;
            }

            // Act 3 Boss 【双子超新星】: gently orbit all escort nodes around arena center
            if (GameManager.Instance != null &&
                GameManager.Instance.Phase == GamePhase.Playing &&
                GameManager.Instance.ActiveBossArchetype == BossArchetype.TwinSupernova &&
                WaveManager.Instance != null)
            {
                Rect b = WaveManager.Instance.ArenaBounds;
                Vector2 center = b.center;
                Vector2 rel = Position2D - center;
                float angStep = 0.34f * Time.deltaTime;
                float cs = Mathf.Cos(angStep);
                float sn = Mathf.Sin(angStep);
                Vector2 next = center + new Vector2(rel.x * cs - rel.y * sn, rel.x * sn + rel.y * cs);
                next.x = Mathf.Clamp(next.x, b.xMin + 0.55f, b.xMax - 0.55f);
                next.y = Mathf.Clamp(next.y, b.yMin + 0.55f, b.yMax - 0.55f);
                transform.position = new Vector3(next.x, next.y, 0f);
            }

            switch (Type)
            {
                case NodeType.Normal:
                    transform.Rotate(0f, 0f, 18f * Time.deltaTime);
                    float pulseN = 1f + Mathf.Sin(t * 3.1f) * 0.08f;
                    transform.localScale = Vector3.one * (_baseScale * pulseN);
                    break;

                case NodeType.Prism:
                    // Gentle precession of the crossed orbital planes + 2 high-speed orbiting binary dots with tails
                    transform.Rotate(0f, 0f, 14f * Time.deltaTime);
                    UpdatePrismSatellites(t);
                    float pulseP = 1f + Mathf.Sin(t * 3.8f) * 0.06f;
                    transform.localScale = Vector3.one * (_baseScale * pulseP);
                    if (_innerChild != null)
                    {
                        float coreBreath = 0.68f + Mathf.Sin(t * 6.5f) * 0.12f;
                        _innerChild.localScale = Vector3.one * coreBreath;
                    }
                    break;

                case NodeType.Amplifier:
                    // Acoustic resonance tuning ring: gentle counter-rotation + high-frequency tuning-fork micro-jitter
                    _ampOuterAngle -= 18f * Time.deltaTime;
                    _ampInnerAngle += 28f * Time.deltaTime;
                    float jitterDeg = Mathf.Sin(t * 21f) * 1.45f + Mathf.Sin(t * 33f) * 0.65f;
                    transform.rotation = Quaternion.Euler(0f, 0f, _ampOuterAngle + jitterDeg);
                    if (_innerChild != null)
                        _innerChild.localRotation = Quaternion.Euler(0f, 0f, _ampInnerAngle - jitterDeg * 1.35f);

                    float breatheA = 1f + Mathf.Sin(t * 4.2f) * 0.06f + Mathf.Sin(t * 17f) * 0.022f;
                    transform.localScale = Vector3.one * (_baseScale * breatheA);
                    break;

                case NodeType.Singularity:
                    bool clamped = Time.time <= _clampDeadline;
                    // Clockwise rotating spiral accretion disk (-Z rotation in Unity XY plane)
                    float speed = clamped ? 360f : 115f;
                    if (_ringChild != null)
                        _ringChild.Rotate(0f, 0f, -speed * Time.deltaTime);
                    float pulseS = clamped ? 1.18f + Mathf.Sin(t * 24f) * 0.10f : 1f + Mathf.Sin(t * 2.8f) * 0.06f;
                    transform.localScale = Vector3.one * (_baseScale * pulseS);

                    // Ambient stardust particles spiraling inward into the black hole
                    _singularityDustTimer -= Time.deltaTime;
                    if (_singularityDustTimer <= 0f)
                    {
                        _singularityDustTimer = clamped ? 0.10f : 0.34f;
                        if (PixelParticlePool.Instance != null)
                            PixelParticlePool.Instance.EmitImplosion(Position2D, ThemeColor, 1, 1.85f, 0.48f);
                    }
                    break;

                case NodeType.AegisCore:
                    bool shieldExposed = Time.time <= _shieldBrokenUntil;
                    if (_shieldWasBroken && !shieldExposed)
                    {
                        // Shield regenerates if player fails to land the 2nd wave within 1.4s!
                        _shieldWasBroken = false;
                        if (_ringSr != null) _ringSr.enabled = true;
                        if (FloatingTextPool.Instance != null)
                            FloatingTextPool.Instance.SpawnText(Position2D + Vector2.up * 0.45f, "SHIELD RECHARGED", new Color(0.22f, 1f, 0.72f, 1f), 0.85f);
                        if (AudioSynthManager.Instance != null)
                            AudioSynthManager.Instance.PlayUiHover();
                    }
                    if (_ringChild != null)
                        _ringChild.Rotate(0f, 0f, 68f * Time.deltaTime);
                    float pulseEg = shieldExposed ? 1.15f + Mathf.Sin(t * 22f) * 0.09f : 1f + Mathf.Sin(t * 3.4f) * 0.06f;
                    transform.localScale = Vector3.one * (_baseScale * pulseEg);
                    break;

                case NodeType.HarmonicVault:
                    float turbineSpeed = 42f + _vaultCharges * 95f;
                    transform.Rotate(0f, 0f, turbineSpeed * Time.deltaTime);
                    if (_ringChild != null)
                        _ringChild.Rotate(0f, 0f, -(26f + _vaultCharges * 42f) * Time.deltaTime);
                    float pulseV = 1f + (_vaultCharges * 0.06f) + Mathf.Sin(t * (3.5f + _vaultCharges * 5f)) * 0.07f;
                    transform.localScale = Vector3.one * (_baseScale * pulseV);
                    break;

                case NodeType.GravityBeacon:
                    if (_innerChild != null)
                        _innerChild.Rotate(0f, 0f, -140f * Time.deltaTime);
                    float pulseB = 1f + Mathf.Sin(t * 7.5f) * 0.14f;
                    transform.localScale = Vector3.one * (_baseScale * pulseB);
                    break;

                case NodeType.Nullifier:
                    transform.Rotate(0f, 0f, -24f * Time.deltaTime);
                    float pulseNull = 1f + Mathf.Sin(t * 6.0f) * 0.08f;
                    transform.localScale = Vector3.one * (_baseScale * pulseNull);
                    break;

                case NodeType.VolatileMine:
                    transform.Rotate(0f, 0f, 42f * Time.deltaTime);
                    float pulseVol = 1f + Mathf.Sin(t * 11f) * 0.09f;
                    transform.localScale = Vector3.one * (_baseScale * pulseVol);
                    break;

                case NodeType.EntropyParasite:
                    transform.Rotate(0f, 0f, (55f + _parasiteAbsorbs * 45f) * Time.deltaTime);
                    float pulsePara = 1f + _parasiteAbsorbs * 0.08f + Mathf.Sin(t * (4.5f + _parasiteAbsorbs * 4f)) * 0.09f;
                    transform.localScale = Vector3.one * (_baseScale * pulsePara);
                    break;

                case NodeType.SchrodingerBox:
                    _schrodingerToggleTimer -= Time.deltaTime;
                    if (_schrodingerToggleTimer <= 0f)
                    {
                        _schrodingerToggleTimer = 0.45f;
                        _schrodingerGoldState = !_schrodingerGoldState;
                    }
                    transform.Rotate(0f, 0f, (_schrodingerGoldState ? 75f : -75f) * Time.deltaTime);
                    Color stateCol = _schrodingerGoldState
                        ? new Color(1.45f, 0.92f, 0.22f, 1f)
                        : new Color(1.35f, 0.16f, 0.24f, 1f);
                    if (_sr != null) _sr.color = stateCol;
                    float pulseSch = 1f + Mathf.Sin(t * 14f) * 0.09f;
                    transform.localScale = Vector3.one * (_baseScale * pulseSch);
                    break;
            }

            // Keep lock-on bracket upright in world space with 0.1s snap-tighten + crisp pulse when targeted
            if (_isTargeted && _lockBracketTr != null)
            {
                _lockBracketTr.rotation = Quaternion.identity;
                float lockBase = Type == NodeType.Singularity ? 1.38f : (Type == NodeType.Normal ? 1.45f : 1.32f);
                float snapMult = 1f;
                if (_lockSnapTimer > 0f)
                {
                    _lockSnapTimer = Mathf.Max(0f, _lockSnapTimer - Time.unscaledDeltaTime);
                    float nt = _lockSnapTimer / 0.10f;
                    snapMult = 1f + 0.58f * (nt * nt); // Snaps cleanly from 1.58x down to 1.0x in 0.1s
                }
                float lockPulse = lockBase * snapMult * (0.97f + 0.05f * Mathf.Sin(t * 9.5f));
                _lockBracketTr.localScale = Vector3.one * lockPulse;
            }

            if (_glowSr != null && _glowTr != null)
            {
                float breath = 0.88f + 0.16f * Mathf.Sin(t * 2.6f);
                float baseHalo = Type == NodeType.Singularity ? 1.55f : (Type == NodeType.Normal ? 1.15f : 1.32f);
                if (_synergyHighlighted)
                {
                    float synPulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 11f);
                    _glowTr.localScale = Vector3.one * (baseHalo * (1.28f + synPulse * 0.25f));
                    _glowSr.color = Color.Lerp(ThemeColor, Color.white * 1.35f, 0.55f * synPulse);
                }
                else
                {
                    _glowTr.localScale = Vector3.one * (baseHalo * breath);
                    Color gc = ThemeColor;
                    gc.a = (Type == NodeType.Normal ? 0.32f : 0.52f) * (0.82f + 0.18f * Mathf.Sin(t * 2.6f));
                    _glowSr.color = gc;
                }
            }

            if (_scanRingTr != null && _scanRingSr != null)
            {
                _scanRingTr.Rotate(0f, 0f, _scanSpinSpeed * (_synergyHighlighted ? 2.8f : 1f) * Time.deltaTime);
                Color rc = _synergyHighlighted ? Color.white : ThemeColor;
                rc.a = _synergyHighlighted
                    ? (0.65f + 0.30f * Mathf.Sin(Time.unscaledTime * 11f))
                    : (Type == NodeType.Normal ? 0.24f : 0.38f) * (0.78f + 0.22f * Mathf.Sin(t * 2.1f));
                _scanRingSr.color = rc;
            }

            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                _sr.color = _flashTimer > 0f ? new Color(1.6f, 0.6f, 1.8f, 1f) : Color.white;
            }
        }

        public void OnHitByWave(WaveInstance wave)
        {
            if (!IsAlive) return;

            // v5.1 Phase Interferometer: Non-destructive phase waves pass through without detonating (only charge-flash)!
            if ((wave.payload.flags & WaveTag.NonDestructivePhase) != 0 && Type != NodeType.GravityBeacon)
            {
                _flashTimer = 0.14f;
                if (PixelParticlePool.Instance != null)
                    PixelParticlePool.Instance.EmitBurst(Position2D, new Color(0.35f, 0.92f, 1f, 0.75f), 2, 0.8f, 2.0f, 0.16f, 0.30f);
                return;
            }

            // v5.0 Threshold Shield check: blocks weak waves cleanly without punishing OP builds (ArmorPiercing ignores!)
            if (_hasThresholdShield)
            {
                float curMult = GameManager.Instance != null ? GameManager.Instance.Multiplier : 1f;
                bool pierced = (wave.payload.flags & WaveTag.ArmorPiercing) != 0
                    || wave.payload.powerMultiplier >= _reqPower
                    || curMult >= _reqMult;
                if (!pierced)
                {
                    // Solid barrier: consumes weak waves on contact!
                    wave.ConsumeEarly();
                    _flashTimer = 0.22f;
                    if (PixelParticlePool.Instance != null)
                        PixelParticlePool.Instance.EmitBurst(Position2D, new Color(0.25f, 0.85f, 1f, 1f), 8, 1.6f, 4.2f, 0.24f, 0.45f);
                    if (AudioSynthManager.Instance != null)
                        AudioSynthManager.Instance.PlaySingularityAbsorb();
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(Position2D + Vector2.up * 0.45f, $"BLOCKED! REQ x{_reqMult:0} / {_reqPower:0.0}x", new Color(0.35f, 0.88f, 1f, 1f), 0.85f);
                    return;
                }
                _hasThresholdShield = false;
                if (_thresholdRingSr != null) _thresholdRingSr.enabled = false;
            }

            // Quantum Entangle survival cooldown for Prisms
            if (Type == NodeType.Prism && Time.time < _entangleCooldownUntil) return;

            // Track 0.15s multi-wave window for Triple Harmonic Overdrive (OVERDRIVE!)
            if (Time.time > _recentHitWindowEnd)
            {
                _recentHitCount = 0;
                _recentHitWindowEnd = Time.time + 0.15f;
            }
            if (wave.WaveId != _lastHitWaveId)
            {
                _lastHitWaveId = wave.WaveId;
                _recentHitCount++;
            }

            if (Type == NodeType.Singularity)
            {
                HandleSingularityHit(wave);
                return;
            }
            if (Type == NodeType.AegisCore)
            {
                HandleAegisHit(wave);
                return;
            }
            if (Type == NodeType.HarmonicVault)
            {
                HandleVaultHit(wave);
                return;
            }
            if (Type == NodeType.Nullifier)
            {
                HandleNullifierHit(wave);
                return;
            }
            if (Type == NodeType.VolatileMine)
            {
                HandleVolatileMineHit(wave);
                return;
            }
            if (Type == NodeType.EntropyParasite)
            {
                HandleEntropyParasiteHit(wave);
                return;
            }
            if (Type == NodeType.SchrodingerBox)
            {
                HandleSchrodingerBoxHit(wave);
                return;
            }

            Detonate(wave.payload.powerMultiplier, wave.payload.maxRadius, wave.payload.recursionDepth, isChainSingularity: false);
        }

        /// <summary>
        /// v5.1 Phase Laser Beam direct hit. Returns true if beam pierces through,
        /// or false if the obstacle blocks/absorbs and terminates the beam!
        /// </summary>
        public bool OnLaserBeamHit(float laserPower, Vector2 hitPos, int laserChargeStacks = 0)
        {
            if (!IsAlive) return true;

            float curMult = GameManager.Instance != null ? GameManager.Instance.Multiplier : 1f;

            // 1. Threshold Shield: blocks & terminates weak laser beams!
            if (_hasThresholdShield)
            {
                if (laserPower < _reqPower && curMult < _reqMult)
                {
                    _flashTimer = 0.22f;
                    if (PixelParticlePool.Instance != null)
                        PixelParticlePool.Instance.EmitBurst(hitPos, new Color(0.25f, 0.85f, 1f, 1f), 10, 1.8f, 4.5f, 0.25f, 0.48f);
                    if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlaySingularityAbsorb();
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(hitPos + Vector2.up * 0.45f, $"BEAM BLOCKED! REQ x{_reqMult:0} / {_reqPower:0.0}x", new Color(0.35f, 0.88f, 1f, 1f), 0.88f);
                    return false;
                }
                _hasThresholdShield = false;
                if (_thresholdRingSr != null) _thresholdRingSr.enabled = false;
            }

            if (Time.time > _recentHitWindowEnd)
            {
                _recentHitCount = 0;
                _recentHitWindowEnd = Time.time + 0.15f;
            }
            _recentHitCount++;

            // 2. Nullifier: swallows laser if under 22x Mult & 3.0x Power!
            if (Type == NodeType.Nullifier)
            {
                if (curMult < 22f && laserPower < 3.0f)
                {
                    _flashTimer = 0.28f;
                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.MultiplyMultiplier(0.55f);
                        if (GameManager.Instance.Coins > 0) GameManager.Instance.AddCoins(-1);
                    }
                    if (PixelParticlePool.Instance != null)
                        PixelParticlePool.Instance.EmitBurst(hitPos, ThemeColor, 14, 2f, 5.5f, 0.35f, 0.72f);
                    if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayRoundLose();
                    if (JuiceController.Instance != null) JuiceController.Instance.TriggerShake(0.22f);
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(hitPos + Vector2.up * 0.55f, "BEAM NULLIFIED! MULT×0.55 -1$", ThemeColor, 1.12f, isHero: true);
                    return false;
                }
            }

            // 3. VolatileMine: direct laser hit triggers recoil punishment (-1 PULSE) & stops beam!
            if (Type == NodeType.VolatileMine)
            {
                IsAlive = false;
                if (GameManager.Instance != null) GameManager.Instance.DrainPulse(1);
                if (PixelParticlePool.Instance != null)
                    PixelParticlePool.Instance.EmitBurst(hitPos, ThemeColor, 18, 2.2f, 6.8f, 0.45f, 0.85f, useCross: true);
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayRoundLose();
                if (JuiceController.Instance != null) JuiceController.Instance.TriggerShake(0.28f);
                if (FloatingTextPool.Instance != null)
                    FloatingTextPool.Instance.SpawnText(hitPos + Vector2.up * 0.6f, "LASER RECOIL! -1 PULSE", ThemeColor, 1.22f, isHero: true);
                BoardSpawner.UnregisterNode(this);
                Destroy(gameObject);
                return false;
            }

            // 4. EntropyParasite: swallows laser, slashes MULT x0.65, clones every 2 hits!
            if (Type == NodeType.EntropyParasite)
            {
                _parasiteAbsorbs++;
                _flashTimer = 0.28f;
                if (GameManager.Instance != null) GameManager.Instance.MultiplyMultiplier(0.65f);
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlaySingularityAbsorb();
                if (PixelParticlePool.Instance != null)
                    PixelParticlePool.Instance.EmitImplosion(hitPos, ThemeColor, 12, 2.0f, 0.24f, 0.30f);

                if (_parasiteAbsorbs >= 2)
                {
                    _parasiteAbsorbs = 0;
                    if (BoardSpawner.Instance != null && CountParasitesOnBoard() < 6)
                    {
                        float ang = Random.Range(0f, Mathf.PI * 2f);
                        Vector2 clonePos = hitPos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 1.85f;
                        if (WaveManager.Instance != null)
                        {
                            Rect b = WaveManager.Instance.ArenaBounds;
                            clonePos.x = Mathf.Clamp(clonePos.x, b.xMin + 0.8f, b.xMax - 0.8f);
                            clonePos.y = Mathf.Clamp(clonePos.y, b.yMin + 0.8f, b.yMax - 0.8f);
                        }
                        BoardSpawner.Instance.SpawnDynamicNode(NodeType.EntropyParasite, clonePos);
                    }
                    if (BossReactorController.Instance != null && BossReactorController.Instance.IsActive)
                        BossReactorController.Instance.HealCurrentLayer(0.12f);
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(hitPos + Vector2.up * 0.65f, "PARASITE MITOSIS! (+12% BOSS)", ThemeColor, 1.22f, isHero: true);
                }
                else if (FloatingTextPool.Instance != null)
                {
                    FloatingTextPool.Instance.SpawnText(hitPos + Vector2.up * 0.45f, $"BEAM DRAINED {_parasiteAbsorbs}/2", ThemeColor, 0.92f);
                }
                return false;
            }

            // 5. AegisCore: 1st hit shatters Phase Shield & absorbs beam!
            if (Type == NodeType.AegisCore && Time.time > _shieldBrokenUntil)
            {
                _shieldBrokenUntil = Time.time + 0.95f;
                _shieldWasBroken = true;
                _flashTimer = 0.25f;
                if (_ringSr != null) _ringSr.enabled = false;
                if (PixelParticlePool.Instance != null)
                    PixelParticlePool.Instance.EmitBurst(hitPos, ThemeColor, 12, 2.0f, 5.5f, 0.35f, 0.72f);
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlaySingularityAbsorb();
                if (FloatingTextPool.Instance != null)
                    FloatingTextPool.Instance.SpawnText(hitPos + Vector2.up * 0.42f, "SHIELD BREAK!", new Color(0.25f, 1f, 0.75f, 1f), 0.98f);
                return false;
            }

            // 6. HarmonicVault (Leech Core): absorbs first 2~3 hits!
            if (Type == NodeType.HarmonicVault)
            {
                int reqHits = (GameManager.Instance != null && GameManager.Instance.Round >= 9) ? 4 : 3;
                _vaultCharges++;
                _flashTimer = 0.25f;
                if (_vaultPips != null)
                {
                    for (int i = 0; i < _vaultPips.Length; i++)
                        if (_vaultPips[i] != null)
                            _vaultPips[i].color = i < _vaultCharges ? new Color(1.45f, 1.15f, 0.30f, 1f) : new Color(0.45f, 0.16f, 0.14f, 0.55f);
                }
                if (_vaultCharges < reqHits)
                {
                    if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlaySingularityAbsorb();
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(hitPos + Vector2.up * 0.45f, $"BEAM LEECH {_vaultCharges}/{reqHits}", new Color(1f, 0.78f, 0.25f, 1f), 0.95f);
                    return false;
                }
            }

            // 7. Singularity (Black Hole): detonates immediately if laser has >= 2 (pierce + bounce) stacks,
            //    otherwise enters clamping window!
            if (Type == NodeType.Singularity && laserChargeStacks < 2 && Time.time > _clampDeadline)
            {
                float clampWin = ModManager.Instance != null ? ModManager.Instance.GetSingularityClampWindow() : 0.28f;
                _clampedWaveId = -999;
                _clampDeadline = Time.time + clampWin;
                _absorbedChargeCount++;
                _flashTimer = 0.24f;
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlaySingularityAbsorb();
                if (FloatingTextPool.Instance != null)
                    FloatingTextPool.Instance.SpawnText(hitPos + Vector2.up * 0.45f, $"CLAMPED! (穿/反≥2直爆)", ThemeColor, 0.90f);
                return false;
            }
            if (Type == NodeType.Singularity && laserChargeStacks >= 2 && FloatingTextPool.Instance != null)
            {
                FloatingTextPool.Instance.SpawnText(hitPos + Vector2.up * 0.95f, $"BEAM OVERCHARGE ({laserChargeStacks})!", new Color(0.35f, 0.98f, 1f, 1f), 1.15f, isHero: true);
            }

            // 8. Schrödinger's Box
            if (Type == NodeType.SchrodingerBox)
            {
                IsAlive = false;
                if (_schrodingerGoldState)
                {
                    if (GameManager.Instance != null) GameManager.Instance.MultiplyMultiplier(2.0f);
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(hitPos + Vector2.up * 0.6f, "SCHRÖDINGER GOLD ×2!", new Color(1f, 0.90f, 0.25f, 1f), 1.25f, isHero: true);
                }
                else
                {
                    if (GameManager.Instance != null) GameManager.Instance.AddCoins(2);
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(hitPos + Vector2.up * 0.6f, "RED ABSORB +2$!", new Color(1f, 0.32f, 0.36f, 1f), 1.12f);
                    BoardSpawner.UnregisterNode(this);
                    Destroy(gameObject);
                    return false;
                }
                BoardSpawner.UnregisterNode(this);
                Destroy(gameObject);
                return true;
            }

            float bonus = (GameManager.Instance != null && GameManager.Instance.ActiveProtocol == StarterProtocolType.LaserSniper) ? 1.20f : 1.0f;
            Detonate(laserPower * bonus, 4.2f, 0, isChainSingularity: Type == NodeType.Singularity);
            return true;
        }

        private void HandleSchrodingerBoxHit(WaveInstance wave)
        {
            IsAlive = false;
            Vector2 pos = Position2D;

            if (_schrodingerGoldState)
            {
                // Gold State: Zero-Point Crit -> Global Mult x2 + 4 radial micro waves!
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.RecordActionFocalPoint(pos);
                    GameManager.Instance.MultiplyMultiplier(2.0f);
                }
                if (WaveManager.Instance != null)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float ang = (i * 90f + 45f) * Mathf.Deg2Rad;
                        var micro = new WavePayload
                        {
                            origin = pos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 0.35f,
                            currentRadius = 0.08f,
                            maxRadius = 2.35f,
                            speed = 8.6f,
                            powerMultiplier = 1.4f,
                            remainingBounces = 0,
                            flags = WaveTag.Secondary | WaveTag.MicroWave,
                            recursionDepth = 1,
                            hitThickness = 0.34f,
                            color = new Color(1.45f, 0.92f, 0.24f, 1f)
                        };
                        WaveManager.Instance.EnqueueExternalWave(micro);
                    }
                }
                if (PixelParticlePool.Instance != null)
                    PixelParticlePool.Instance.EmitBurst(pos, new Color(1.45f, 0.92f, 0.24f, 1f), 20, 2.4f, 7.5f, 0.55f, 0.95f, useCross: true);
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayNodePop(true);
                if (FloatingTextPool.Instance != null)
                    FloatingTextPool.Instance.SpawnText(pos + Vector2.up * 0.65f, "SCHRÖDINGER GOLD ×2!", new Color(1f, 0.90f, 0.25f, 1f), 1.30f, isHero: true);
            }
            else
            {
                // Red State: Swallows the hitting wave + drops +2$ compensation!
                wave.ConsumeEarly();
                if (GameManager.Instance != null) GameManager.Instance.AddCoins(2);
                if (EnergyShardPool.Instance != null)
                    EnergyShardPool.Instance.EmitShards(pos, new Color(1f, 0.88f, 0.25f, 1f), 3, toCoins: true);
                if (PixelParticlePool.Instance != null)
                    PixelParticlePool.Instance.EmitImplosion(pos, new Color(1.35f, 0.20f, 0.25f, 1f), 12, 1.8f, 0.24f, 0.28f);
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlaySingularityAbsorb();
                if (FloatingTextPool.Instance != null)
                    FloatingTextPool.Instance.SpawnText(pos + Vector2.up * 0.60f, "RED ABSORB +2$!", new Color(1f, 0.32f, 0.36f, 1f), 1.15f, isHero: true);
            }

            BoardSpawner.UnregisterNode(this);
            Destroy(gameObject);
        }

        private void HandleNullifierHit(WaveInstance wave)
        {
            float curMult = GameManager.Instance != null ? GameManager.Instance.Multiplier : 1f;
            bool isOverpowered = curMult >= 22f
                || wave.payload.powerMultiplier >= 3.0f
                || (wave.payload.flags & WaveTag.SingularityBlast) != 0;

            if (isOverpowered)
            {
                Detonate(wave.payload.powerMultiplier, wave.payload.maxRadius, wave.payload.recursionDepth, isChainSingularity: false);
                return;
            }

            wave.ConsumeEarly();
            _flashTimer = 0.28f;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.MultiplyMultiplier(0.55f);
                if (GameManager.Instance.Coins > 0)
                    GameManager.Instance.AddCoins(-1);
            }
            if (PixelParticlePool.Instance != null)
                PixelParticlePool.Instance.EmitBurst(Position2D, ThemeColor, 14, 1.8f, 5.5f, 0.35f, 0.72f);
            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlayRoundLose();
            if (JuiceController.Instance != null)
                JuiceController.Instance.TriggerShake(0.24f);
            if (FloatingTextPool.Instance != null)
                FloatingTextPool.Instance.SpawnText(Position2D + Vector2.up * 0.55f, "NULLIFIED! MULT×0.55 -1$", ThemeColor, 1.15f, isHero: true);
        }

        private void HandleVolatileMineHit(WaveInstance wave)
        {
            bool isDirectPrimary = (wave.payload.flags & WaveTag.Secondary) == 0;
            if (isDirectPrimary)
            {
                // Punishment for lazy direct click: burns -1 PULSE and destroys itself for 0 score!
                IsAlive = false;
                if (GameManager.Instance != null)
                    GameManager.Instance.DrainPulse(1);
                if (PixelParticlePool.Instance != null)
                    PixelParticlePool.Instance.EmitBurst(Position2D, ThemeColor, 18, 2.2f, 6.8f, 0.45f, 0.85f, useCross: true);
                if (AudioSynthManager.Instance != null)
                    AudioSynthManager.Instance.PlayRoundLose();
                if (JuiceController.Instance != null)
                    JuiceController.Instance.TriggerShake(0.28f);
                if (FloatingTextPool.Instance != null)
                    FloatingTextPool.Instance.SpawnText(Position2D + Vector2.up * 0.6f, "RECOIL! -1 PULSE", ThemeColor, 1.25f, isHero: true);
                BoardSpawner.UnregisterNode(this);
                Destroy(gameObject);
                return;
            }

            // Smart chain play (Prism / Resonance / Beacon / Black Hole): safely defuse for +60 pts & +2x Mult!
            if (GameManager.Instance != null)
                GameManager.Instance.AddMultiplier(2f);
            if (FloatingTextPool.Instance != null)
                FloatingTextPool.Instance.SpawnText(Position2D + Vector2.up * 0.55f, "DEFUSED! +2x", new Color(0.32f, 1f, 0.72f, 1f), 1.02f);
            Detonate(wave.payload.powerMultiplier, wave.payload.maxRadius, wave.payload.recursionDepth, isChainSingularity: false);
        }

        private void HandleEntropyParasiteHit(WaveInstance wave)
        {
            int overlapping = WaveManager.Instance != null ? WaveManager.Instance.CountWavesNearPoint(Position2D, 0.95f) : 1;
            // Only a REAL Black Hole SingularityBlast OR 3-Wave Overdrive can purge an EntropyParasite!
            bool canPurge = (wave.payload.flags & WaveTag.SingularityBlast) != 0
                || _recentHitCount >= 3 || overlapping >= 3;

            if (canPurge)
            {
                // Clean counterplay purge (Real Black Hole, Gravity Beacon Overload, or 3-Wave Overdrive)!
                if (FloatingTextPool.Instance != null)
                    FloatingTextPool.Instance.SpawnText(Position2D + Vector2.up * 0.7f, "PARASITE PURGED!", new Color(0.32f, 1f, 0.78f, 1f), 1.25f, isHero: true);
                Detonate(wave.payload.powerMultiplier, wave.payload.maxRadius, wave.payload.recursionDepth, isChainSingularity: false);
                return;
            }

            // Balanced parasite: absorbs wave, slashes MULT x0.78, clones every 3 hits & heals Boss 8%!
            wave.ConsumeEarly();
            _parasiteAbsorbs++;
            _flashTimer = 0.26f;

            if (GameManager.Instance != null)
                GameManager.Instance.MultiplyMultiplier(0.78f);
            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlaySingularityAbsorb();
            if (PixelParticlePool.Instance != null)
                PixelParticlePool.Instance.EmitImplosion(Position2D, ThemeColor, 10, 1.8f, 0.22f, 0.28f);

            if (_parasiteAbsorbs >= 3)
            {
                _parasiteAbsorbs = 0;

                if (BoardSpawner.Instance != null && CountParasitesOnBoard() < 5)
                {
                    float ang = Random.Range(0f, Mathf.PI * 2f);
                    Vector2 clonePos = Position2D + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 1.85f;
                    if (WaveManager.Instance != null)
                    {
                        Rect b = WaveManager.Instance.ArenaBounds;
                        clonePos.x = Mathf.Clamp(clonePos.x, b.xMin + 0.8f, b.xMax - 0.8f);
                        clonePos.y = Mathf.Clamp(clonePos.y, b.yMin + 0.8f, b.yMax - 0.8f);
                    }
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.EntropyParasite, clonePos);
                }

                if (BossReactorController.Instance != null && BossReactorController.Instance.IsActive)
                    BossReactorController.Instance.HealCurrentLayer(0.08f);

                if (JuiceController.Instance != null)
                    JuiceController.Instance.TriggerShake(0.24f);
                if (FloatingTextPool.Instance != null)
                    FloatingTextPool.Instance.SpawnText(Position2D + Vector2.up * 0.65f, "PARASITE MITOSIS! (+8% BOSS)", ThemeColor, 1.20f, isHero: true);
            }
            else if (FloatingTextPool.Instance != null)
            {
                FloatingTextPool.Instance.SpawnText(Position2D + Vector2.up * 0.45f, $"DRAIN {_parasiteAbsorbs}/3 (MULT×0.78)", ThemeColor, 0.90f);
            }
        }

        private static int CountParasitesOnBoard()
        {
            int c = 0;
            var nodes = BoardSpawner.ActiveNodes;
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i] != null && nodes[i].IsAlive && nodes[i].Type == NodeType.EntropyParasite) c++;
            return c;
        }

        private void HandleAegisHit(WaveInstance wave)
        {
            // 2nd hit while Phase Shield is broken -> DETONATE for massive reward!
            if (Time.time <= _shieldBrokenUntil)
            {
                Detonate(wave.payload.powerMultiplier, wave.payload.maxRadius, wave.payload.recursionDepth, isChainSingularity: false);
                return;
            }

            // 1st hit shatters Phase Shield and SWALLOWS this wave (tight 0.95s exposed window!)
            wave.ConsumeEarly();
            _shieldBrokenUntil = Time.time + 0.95f;
            _shieldWasBroken = true;
            _flashTimer = 0.25f;
            if (_ringSr != null) _ringSr.enabled = false;

            if (PixelParticlePool.Instance != null)
                PixelParticlePool.Instance.EmitBurst(Position2D, ThemeColor, 12, 2.0f, 5.5f, 0.35f, 0.72f);
            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlaySingularityAbsorb();
            if (FloatingTextPool.Instance != null)
                FloatingTextPool.Instance.SpawnText(Position2D + Vector2.up * 0.42f, "SHIELD BREAK!", new Color(0.25f, 1f, 0.75f, 1f), 0.98f);
        }

        private void HandleVaultHit(WaveInstance wave)
        {
            int reqHits = (GameManager.Instance != null && GameManager.Instance.Round >= 9) ? 4 : 3;
            _vaultCharges++;
            _flashTimer = 0.25f;

            // Update visual charge pips
            if (_vaultPips != null)
            {
                for (int i = 0; i < _vaultPips.Length; i++)
                {
                    if (_vaultPips[i] == null) continue;
                    _vaultPips[i].color = i < _vaultCharges
                        ? new Color(1.45f, 1.15f, 0.30f, 1f) // Blazing charged gold
                        : new Color(0.45f, 0.16f, 0.14f, 0.55f);
                }
            }

            if (_vaultCharges >= reqHits)
            {
                Detonate(wave.payload.powerMultiplier, wave.payload.maxRadius, wave.payload.recursionDepth, isChainSingularity: false);
                return;
            }

            // Early hits swallow the wave (Leech Core chain blocker!)
            wave.ConsumeEarly();
            if (PixelParticlePool.Instance != null)
                PixelParticlePool.Instance.EmitBurst(Position2D, new Color(1.4f, 0.72f, 0.22f, 1f), 10, 1.8f, 4.8f, 0.32f, 0.65f);
            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlayNodePop(true);
            if (FloatingTextPool.Instance != null)
                FloatingTextPool.Instance.SpawnText(Position2D + Vector2.up * 0.45f, $"LEECH {_vaultCharges}/{reqHits}", new Color(1f, 0.78f, 0.25f, 1f), 0.95f);
        }

        private void HandleSingularityHit(WaveInstance wave)
        {
            // Chain Singularity: a DualWavefront shockwave detonates other Black Holes immediately!
            if ((wave.payload.flags & WaveTag.DualWavefront) != 0)
            {
                Detonate(wave.payload.powerMultiplier, wave.payload.maxRadius, wave.payload.recursionDepth, isChainSingularity: true);
                return;
            }

            // If a second distinct wave strikes within the clamping window, DETONATE!
            if (Time.time <= _clampDeadline && wave.WaveId != _clampedWaveId)
            {
                Detonate(wave.payload.powerMultiplier, wave.payload.maxRadius, wave.payload.recursionDepth, isChainSingularity: false);
                return;
            }

            // Otherwise absorb the single wave, supercharge the Black Hole (+60 base & +0.25x mult), and tug nearby nodes inward!
            float clampWin = ModManager.Instance != null ? ModManager.Instance.GetSingularityClampWindow() : 0.28f;
            _clampedWaveId = wave.WaveId;
            _clampDeadline = Time.time + clampWin;
            _absorbedChargeCount++;
            _flashTimer = 0.25f;

            wave.ConsumeEarly();

            // Magnetic tug on nearby nodes within 3.2u
            var nodes = BoardSpawner.ActiveNodes;
            for (int i = 0; i < nodes.Count; i++)
            {
                var other = nodes[i];
                if (other == null || other == this || !other.IsAlive) continue;
                Vector2 delta = Position2D - other.Position2D;
                float dist = delta.magnitude;
                if (dist <= 3.2f && dist > 0.65f)
                {
                    Vector2 pulled = other.Position2D + delta.normalized * 0.55f;
                    other.transform.position = new Vector3(pulled.x, pulled.y, 0f);
                }
            }

            if (PixelParticlePool.Instance != null)
                PixelParticlePool.Instance.EmitImplosion(Position2D, ThemeColor, 14, 2.0f, 0.24f, 0.30f);
            if (WeaveGridRenderer.Instance != null)
                WeaveGridRenderer.Instance.ApplyPointImpulse(Position2D, 2.6f, -2.6f, ThemeColor);
            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlaySingularityAbsorb();
            if (FloatingTextPool.Instance != null)
                FloatingTextPool.Instance.SpawnText(Position2D + Vector2.up * 0.38f, $"ABSORB +{_absorbedChargeCount * 60}!", new Color(0.92f, 0.42f, 1f, 1f), 0.90f);
        }

        /// <summary>
        /// Secondary area blast (e.g. Planck Shear). Respects ALL obstacle rules by default!
        /// Only pass allowBypassObstacles=true for explicit EventHorizon Black Hole detonation.
        /// </summary>
        public void ForceDetonate(float powerMultiplier = 1f, bool allowBypassObstacles = false)
        {
            if (!IsAlive) return;

            if (!allowBypassObstacles)
            {
                float curMult = GameManager.Instance != null ? GameManager.Instance.Multiplier : 1f;

                if (_hasThresholdShield)
                {
                    if (powerMultiplier < _reqPower && curMult < _reqMult)
                    {
                        _flashTimer = 0.20f;
                        if (FloatingTextPool.Instance != null)
                            FloatingTextPool.Instance.SpawnText(Position2D + Vector2.up * 0.45f, $"BLOCKED! REQ x{_reqMult:0} / {_reqPower:0.0}x", new Color(0.35f, 0.88f, 1f, 1f), 0.84f);
                        return;
                    }
                    _hasThresholdShield = false;
                    if (_thresholdRingSr != null) _thresholdRingSr.enabled = false;
                }

                // Planck Shear / secondary blasts CANNOT insta-kill Nullifier, Parasite, Aegis, Vault, or Singularity!
                if (Type == NodeType.Nullifier && curMult < 45f && powerMultiplier < 5.0f)
                {
                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.MultiplyMultiplier(0.35f);
                        if (GameManager.Instance.Coins > 0) GameManager.Instance.AddCoins(-2);
                    }
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(Position2D + Vector2.up * 0.55f, "NULLIFIED! MULT×0.35 -2$", ThemeColor, 1.12f, isHero: true);
                    return;
                }

                if (Type == NodeType.EntropyParasite)
                {
                    _parasiteAbsorbs++;
                    if (GameManager.Instance != null) GameManager.Instance.MultiplyMultiplier(0.65f);
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(Position2D + Vector2.up * 0.45f, $"DRAIN {_parasiteAbsorbs}/2 (MULT×0.65)", ThemeColor, 0.90f);
                    return;
                }

                if (Type == NodeType.AegisCore && Time.time > _shieldBrokenUntil)
                {
                    _shieldBrokenUntil = Time.time + 0.95f;
                    _shieldWasBroken = true;
                    if (_ringSr != null) _ringSr.enabled = false;
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(Position2D + Vector2.up * 0.42f, "SHIELD BREAK!", new Color(0.25f, 1f, 0.75f, 1f), 0.95f);
                    return;
                }

                if (Type == NodeType.HarmonicVault)
                {
                    int reqHits = (GameManager.Instance != null && GameManager.Instance.Round >= 9) ? 4 : 3;
                    _vaultCharges++;
                    if (_vaultCharges < reqHits)
                    {
                        if (FloatingTextPool.Instance != null)
                            FloatingTextPool.Instance.SpawnText(Position2D + Vector2.up * 0.45f, $"LEECH {_vaultCharges}/{reqHits}", new Color(1f, 0.78f, 0.25f, 1f), 0.92f);
                        return;
                    }
                }

                if (Type == NodeType.Singularity && Time.time > _clampDeadline)
                {
                    float clampWin = ModManager.Instance != null ? ModManager.Instance.GetSingularityClampWindow() : 0.28f;
                    _clampedWaveId = -998;
                    _clampDeadline = Time.time + clampWin;
                    _absorbedChargeCount++;
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(Position2D + Vector2.up * 0.45f, $"CLAMPED! (+{_absorbedChargeCount * 60})", ThemeColor, 0.90f);
                    return;
                }
            }

            Detonate(powerMultiplier, 2.95f, 1, isChainSingularity: false);
        }

        private void Detonate(float powerMultiplier, float sourceMaxRadius, int sourceDepth, bool isChainSingularity)
        {
            Vector2 pos = Position2D;

            // Check Quantum Entanglement survival for Prism (50%/65%/80%, max 3 triggers per round)
            bool survivedPrism = false;
            if (Type == NodeType.Prism && _entangleTriggers < 4 && ModManager.Instance != null)
            {
                float chance = ModManager.Instance.GetQuantumEntangleChance();
                if (chance > 0f && Random.value < chance)
                {
                    survivedPrism = true;
                    _entangleTriggers++;
                    _entangleCooldownUntil = Time.time + 0.20f;
                    _flashTimer = 0.22f;
                    GameEvents.RaiseModTriggeredAt("quantum_entangle", pos, new Color(0.24f, 0.92f, 1f, 1f));
                }
            }

            if (!survivedPrism)
                IsAlive = false;

            // Check Triple Harmonic Overdrive (OVERDRIVE!): >= 3 distinct waves converging within 0.15s
            int overlappingWaves = WaveManager.Instance != null ? WaveManager.Instance.CountWavesNearPoint(pos, 0.95f) : 1;
            bool isOverdrive = _recentHitCount >= 3 || overlappingWaves >= 3;

            // Record exact detonation hotspot BEFORE multiplier/score triggers Link-Time!
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RecordActionFocalPoint(pos);

                if (Type == NodeType.Amplifier)
                {
                    GameManager.Instance.NotifyMajorNodeDetonated();
                    float glassMult = ModManager.Instance != null ? ModManager.Instance.GetGlassResonatorMultiplier() : 0f;
                    if (glassMult > 0f)
                    {
                        if (Random.value < 0.50f)
                        {
                            // Glass Resonator 50% shatter: 0 gain!
                            if (FloatingTextPool.Instance != null)
                                FloatingTextPool.Instance.SpawnText(pos + Vector2.up * 0.55f, "GLASS SHATTERED!", new Color(0.75f, 0.92f, 1f, 0.9f), 0.98f);
                            if (PixelParticlePool.Instance != null)
                                PixelParticlePool.Instance.EmitBurst(pos, Color.white, 10, 2f, 5f, 0.3f, 0.5f);
                            BoardSpawner.UnregisterNode(this);
                            Destroy(gameObject);
                            return;
                        }
                        GameEvents.RaiseModTriggeredAt("glass_resonator", pos, new Color(0.75f, 0.96f, 1f, 1f));
                        GameManager.Instance.MultiplyMultiplier(glassMult);
                        if (FloatingTextPool.Instance != null)
                            FloatingTextPool.Instance.SpawnText(pos + Vector2.up * 0.6f, $"GLASS ×{glassMult:0.0}!", new Color(0.75f, 0.96f, 1f, 1f), 1.22f, isHero: true);
                    }
                    else
                    {
                        float ampBonus = ModManager.Instance != null ? ModManager.Instance.GetAmplifierMultBonus() : 2f;
                        if (ModManager.Instance != null && ModManager.Instance.GetModTier("resonance_overload") > 0)
                            GameEvents.RaiseModTriggeredAt("resonance_overload", pos, new Color(1f, 0.84f, 0.22f, 1f));
                        GameManager.Instance.AddMultiplier(ampBonus);
                    }
                }
                else if (Type == NodeType.Singularity)
                {
                    GameManager.Instance.NotifyMajorNodeDetonated();
                    ProtocolUnlockManager.RecordBlackHoleDetonated();
                    float singMult = (ModManager.Instance != null ? ModManager.Instance.GetSingularityMultFactor() : 2.5f)
                                     + _absorbedChargeCount * 0.25f;
                    if (ModManager.Instance != null && ModManager.Instance.GetModTier("event_horizon") > 0)
                        GameEvents.RaiseModTriggeredAt("event_horizon", pos, new Color(0.95f, 0.30f, 0.98f, 1f));
                    GameManager.Instance.MultiplyMultiplier(singMult);

                    if (isChainSingularity && ModManager.Instance != null)
                    {
                        float chainMult = ModManager.Instance.GetChainSingularityBonusMult();
                        if (chainMult > 1.01f)
                        {
                            GameEvents.RaiseModTriggeredAt("chain_singularity", pos, new Color(1f, 0.22f, 0.65f, 1f));
                            GameManager.Instance.MultiplyMultiplier(chainMult);
                        }
                    }
                }
                else if (Type == NodeType.AegisCore)
                {
                    GameManager.Instance.NotifyMajorNodeDetonated();
                    GameManager.Instance.AddMultiplier(4f);
                }
                else if (Type == NodeType.HarmonicVault)
                {
                    GameManager.Instance.NotifyMajorNodeDetonated();
                    GameManager.Instance.MultiplyMultiplier(2.0f);
                }
            }

            // Accretion Disk Resonance + Absorption Charge bonus for Singularity
            double basePts = BaseScore;
            if (Type == NodeType.Singularity && _absorbedChargeCount > 0)
                basePts += _absorbedChargeCount * 60.0;
            float singularityRadiusScale = 1f;
            if (Type == NodeType.Singularity && ModManager.Instance != null)
            {
                int accretPerNode = ModManager.Instance.GetAccretionScorePerNode();
                if (accretPerNode > 0)
                {
                    int nearCount = CountNearbyAliveNodes(pos, 2.8f);
                    if (nearCount > 0)
                    {
                        basePts += nearCount * accretPerNode;
                        singularityRadiusScale = 1f + Mathf.Min(1.20f, nearCount * 0.20f);
                        GameEvents.RaiseModTriggeredAt("accretion_resonance", pos, new Color(1f, 0.42f, 0.85f, 1f));
                    }
                }
            }

            // Boss 【绝缘边界】: +20% base score compensation
            if (GameManager.Instance != null && GameManager.Instance.ActiveBossAnomaly == BossAnomalyType.InsulatingBoundary)
                basePts *= 1.20;

            double currentMult = GameManager.Instance != null ? GameManager.Instance.Multiplier : 1.0;
            double scoreGained = basePts * currentMult * powerMultiplier;

            // Triple Harmonic Overdrive: ×5 score/laser damage + crisp Hitstop + extra golden ResonanceShock!
            if (isOverdrive)
            {
                scoreGained *= 5.0;
                if (WaveManager.Instance != null)
                    WaveManager.Instance.EnqueueExternalWave(WavePayload.CreateResonanceShock(pos, Mathf.Min(sourceDepth + 1, 2)));
                if (PixelParticlePool.Instance != null)
                    PixelParticlePool.Instance.EmitBurst(pos, new Color(1.45f, 0.25f, 0.22f, 1f), 18, 2.4f, 7.2f, 0.50f, 0.90f, useCross: true);
                if (FloatingTextPool.Instance != null)
                    FloatingTextPool.Instance.SpawnText(pos + Vector2.up * 0.95f, "OVERDRIVE! x5", new Color(1f, 0.26f, 0.22f, 1f), 1.32f, isHero: true);
                if (JuiceController.Instance != null)
                {
                    JuiceController.Instance.TriggerHitstop(0.032f);
                    JuiceController.Instance.TriggerChainShake(0.18f);
                }
            }

            // Real-time Mod multipliers: 【资本过载 (CAPTL)】, 【反物质镀层/遗产蓝图】, 【孤注一掷 (ALLIN)】, 【终末裁决 (FINAL)】
            if (ModManager.Instance != null)
            {
                scoreGained *= ModManager.Instance.GetAntimatterCoatingFactor();

                if (GameManager.Instance != null)
                {
                    double capMult = ModManager.Instance.GetCapitalOverdriveRealtimeFactor(GameManager.Instance.Coins);
                    if (capMult > 1.001)
                        scoreGained *= capMult;
                }

                float allInFactor = ModManager.Instance.GetAllInScoreFactor();
                if (allInFactor > 1.01f)
                    scoreGained *= allInFactor;

                // Mod 【终末裁决 (FINAL)】: on the final PULSE, multiply by (1 + aliveNodes * bonus)
                float finalPerNode = ModManager.Instance.GetFinalVerdictPerNodeBonus();
                if (finalPerNode > 0f && GameManager.Instance != null && GameManager.Instance.ClicksRemaining == 0)
                {
                    int aliveRem = CountTotalAliveNodes();
                    if (aliveRem > 0)
                    {
                        scoreGained *= (1.0 + aliveRem * finalPerNode);
                        GameEvents.RaiseModTriggeredAt("final_verdict", pos, new Color(1f, 0.45f, 0.18f, 1f));
                    }
                }
            }

            if (double.IsNaN(scoreGained) || scoreGained < 0.0)
                scoreGained = basePts;
            else if (double.IsInfinity(scoreGained) || scoreGained > 1e100)
                scoreGained = 1e100;
            else
                scoreGained = System.Math.Round(scoreGained);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddScore(scoreGained);
                GameManager.Instance.NotifyChainHitForRecharge(isSingularity: Type == NodeType.Singularity, worldPos: pos);
            }

            // Cross-layer High-Energy Laser Damage to Central Boss Reactor!
            if (BossReactorController.Instance != null && BossReactorController.Instance.IsActive)
                BossReactorController.Instance.ApplyLaserDamage(scoreGained, pos, (float)currentMult);

            // Node-specific secondary effects
            switch (Type)
            {
                case NodeType.Normal:
                    if (WeaveGridRenderer.Instance != null)
                        WeaveGridRenderer.Instance.ApplyPointImpulse(pos, 2.0f, 2.2f, ThemeColor);
                    if (PixelParticlePool.Instance != null)
                        PixelParticlePool.Instance.EmitBurst(pos, ThemeColor, 8, 1.6f, 4.8f, 0.38f, 0.65f);
                    if (AudioSynthManager.Instance != null)
                        AudioSynthManager.Instance.PlayNodePop(false);
                    if (JuiceController.Instance != null)
                        JuiceController.Instance.TriggerChainShake(0.01f);

                    // Mod 【星尘孵化器 (SPAWN)】: chance to transform white mote into a fresh Prism!
                    if (ModManager.Instance != null && BoardSpawner.Instance != null)
                    {
                        float spawnChance = ModManager.Instance.GetStardustPrismChance();
                        if (spawnChance > 0f && Random.value < spawnChance)
                        {
                            GameEvents.RaiseModTriggeredAt("stardust_incubator", pos, new Color(0.55f, 0.95f, 1f, 1f));
                            BoardSpawner.Instance.SpawnDynamicNode(NodeType.Prism, pos);
                        }
                    }
                    break;

                case NodeType.Prism:
                    if (WeaveGridRenderer.Instance != null)
                        WeaveGridRenderer.Instance.ApplyPointImpulse(pos, 2.5f, 2.8f, ThemeColor);
                    if (PixelParticlePool.Instance != null)
                        PixelParticlePool.Instance.EmitBurst(pos, ThemeColor, 12, 2.0f, 5.8f, 0.45f, 0.78f, useCross: true);
                    if (AudioSynthManager.Instance != null)
                        AudioSynthManager.Instance.PlayNodePop(true);
                    if (JuiceController.Instance != null)
                        JuiceController.Instance.TriggerChainShake(0.05f);
                    if (WaveManager.Instance != null)
                    {
                        float ratio = ModManager.Instance != null ? ModManager.Instance.GetPrismSecondaryRadiusRatio() : 0.55f;
                        var sec = WavePayload.CreatePrismSecondary(pos, Mathf.Max(3.2f, sourceMaxRadius), sourceDepth + 1);
                        sec.maxRadius = Mathf.Max(1.85f, Mathf.Max(3.2f, sourceMaxRadius) * ratio);
                        if (ModManager.Instance != null && ModManager.Instance.HasOpticArmorPiercing)
                        {
                            sec.flags |= WaveTag.ArmorPiercing;
                            GameEvents.RaiseModTriggeredAt("optic_multiplier", pos, new Color(0.35f, 1f, 0.92f, 1f));
                        }
                        WaveManager.Instance.EnqueueExternalWave(sec);
                    }
                    if (survivedPrism && FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(pos + Vector2.up * 0.50f, "ENTANGLE!", new Color(0.28f, 0.95f, 1f, 1f), 0.92f);
                    break;

                case NodeType.Amplifier:
                    if (WeaveGridRenderer.Instance != null)
                        WeaveGridRenderer.Instance.ApplyPointImpulse(pos, 2.6f, 3.0f, ThemeColor);
                    if (PixelParticlePool.Instance != null)
                        PixelParticlePool.Instance.EmitBurst(pos, ThemeColor, 14, 2.2f, 6.2f, 0.48f, 0.82f, useCross: true);
                    if (AudioSynthManager.Instance != null)
                        AudioSynthManager.Instance.PlayNodePop(true);
                    if (JuiceController.Instance != null)
                        JuiceController.Instance.TriggerChainShake(0.06f);
                    float shownAmp = ModManager.Instance != null ? ModManager.Instance.GetAmplifierMultBonus() : 2f;
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(pos + Vector2.up * 0.55f, $"+{shownAmp:0}x MULT!", new Color(1f, 0.85f, 0.2f, 1f), 1.05f);
                    break;

                case NodeType.Singularity:
                    if (WeaveGridRenderer.Instance != null)
                        WeaveGridRenderer.Instance.ApplyPointImpulse(pos, 5.5f, 5.5f, ThemeColor);
                    if (PixelParticlePool.Instance != null)
                        PixelParticlePool.Instance.EmitBurst(pos, ThemeColor, 28, 3.0f, 10.5f, 0.65f, 1.05f, useCross: true, zPop: 4.5f);
                    if (AudioSynthManager.Instance != null)
                        AudioSynthManager.Instance.PlaySingularityDetonate();
                    if (JuiceController.Instance != null)
                    {
                        JuiceController.Instance.TriggerChainShake(0.28f);
                        bool triggeredLinkTime = currentMult >= 8.0 && JuiceController.Instance.TriggerLinkTime(
                            duration: 0.50f,
                            slowScale: 0.18f,
                            zoomInDelta: 1.15f,
                            focusWorldPos: pos,
                            vignetteTint: new Color(0.22f, 0.04f, 0.30f, 1f),
                            chromaPeak: 0.55f,
                            accentColor: new Color(1.00f, 0.35f, 1.00f, 1f)
                        );
                        if (!triggeredLinkTime)
                            JuiceController.Instance.TriggerHitstop(0.045f);
                    }
                    if (WaveManager.Instance != null)
                    {
                        var blast = WavePayload.CreateSingularityBlast(pos);
                        blast.maxRadius *= singularityRadiusScale;
                        if (ModManager.Instance != null && ModManager.Instance.HasChainSingularity)
                            blast.flags |= WaveTag.DualWavefront;
                        WaveManager.Instance.EnqueueExternalWave(blast);
                    }
                    int singBounty = 1 + MetaUpgradeManager.EliteCoinBonus;
                    if (GameManager.Instance != null) GameManager.Instance.AddCoins(singBounty);
                    if (EnergyShardPool.Instance != null)
                        EnergyShardPool.Instance.EmitShards(pos, new Color(1f, 0.88f, 0.25f, 1f), 4, toCoins: true);
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(pos + Vector2.up * 0.65f, $"SINGULARITY! +{singBounty}$", new Color(1f, 0.35f, 1f, 1f), 1.30f, isHero: true);
                    break;

                case NodeType.AegisCore:
                    if (WeaveGridRenderer.Instance != null)
                        WeaveGridRenderer.Instance.ApplyPointImpulse(pos, 3.8f, 4.0f, ThemeColor);
                    if (PixelParticlePool.Instance != null)
                        PixelParticlePool.Instance.EmitBurst(pos, ThemeColor, 20, 2.4f, 7.8f, 0.55f, 0.92f, useCross: true);
                    if (AudioSynthManager.Instance != null)
                        AudioSynthManager.Instance.PlayNodePop(true);
                    if (JuiceController.Instance != null)
                        JuiceController.Instance.TriggerChainShake(0.18f);
                    // Launches 2 counter-phased secondary emerald waves that IMMEDIATELY collide for instant RESONANCE!
                    if (WaveManager.Instance != null)
                    {
                        var w1 = WavePayload.CreatePrismSecondary(pos + new Vector2(-0.34f, 0f), 4.0f, sourceDepth + 1);
                        var w2 = WavePayload.CreatePrismSecondary(pos + new Vector2( 0.34f, 0f), 4.0f, sourceDepth + 1);
                        w1.color = ThemeColor;
                        w2.color = ThemeColor;
                        w1.powerMultiplier = 1.4f;
                        w2.powerMultiplier = 1.4f;
                        WaveManager.Instance.EnqueueExternalWave(w1);
                        WaveManager.Instance.EnqueueExternalWave(w2);
                    }
                    int aegisBounty = 1 + MetaUpgradeManager.EliteCoinBonus;
                    if (GameManager.Instance != null) GameManager.Instance.AddCoins(aegisBounty);
                    if (EnergyShardPool.Instance != null)
                        EnergyShardPool.Instance.EmitShards(pos, new Color(1f, 0.88f, 0.25f, 1f), 4, toCoins: true);
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(pos + Vector2.up * 0.6f, $"AEGIS SHATTER! +4x +{aegisBounty}$", ThemeColor, 1.20f, isHero: true);
                    break;

                case NodeType.HarmonicVault:
                    if (WeaveGridRenderer.Instance != null)
                        WeaveGridRenderer.Instance.ApplyPointImpulse(pos, 5.0f, 5.0f, ThemeColor);
                    if (PixelParticlePool.Instance != null)
                        PixelParticlePool.Instance.EmitBurst(pos, new Color(1.45f, 0.85f, 0.22f, 1f), 26, 2.8f, 9.5f, 0.62f, 1.02f, useCross: true, zPop: 4.0f);
                    if (AudioSynthManager.Instance != null)
                        AudioSynthManager.Instance.PlaySingularityDetonate();
                    if (JuiceController.Instance != null)
                    {
                        JuiceController.Instance.TriggerChainShake(0.26f);
                        JuiceController.Instance.TriggerLinkTime(
                            duration: 0.48f,
                            slowScale: 0.18f,
                            zoomInDelta: 1.10f,
                            focusWorldPos: pos,
                            vignetteTint: new Color(0.30f, 0.12f, 0.02f, 1f),
                            chromaPeak: 0.52f,
                            accentColor: new Color(1.00f, 0.84f, 0.24f, 1f)
                        );
                    }
                    if (WaveManager.Instance != null)
                        WaveManager.Instance.EnqueueExternalWave(WavePayload.CreateVaultBlast(pos));
                    int vaultBounty = 2 + MetaUpgradeManager.EliteCoinBonus;
                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.RefundPulse(1);
                        GameManager.Instance.AddCoins(vaultBounty);
                    }
                    if (EnergyShardPool.Instance != null)
                        EnergyShardPool.Instance.EmitShards(pos, new Color(1f, 0.88f, 0.25f, 1f), 6, toCoins: true);
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(pos + Vector2.up * 0.72f, $"VAULT BREACH! +1 PULSE +{vaultBounty}$", new Color(1f, 0.88f, 0.28f, 1f), 1.32f, isHero: true);
                    break;

                case NodeType.GravityBeacon:
                    if (WeaveGridRenderer.Instance != null)
                        WeaveGridRenderer.Instance.ApplyPointImpulse(pos, 4.2f, 4.5f, ThemeColor);
                    if (PixelParticlePool.Instance != null)
                        PixelParticlePool.Instance.EmitBurst(pos, ThemeColor, 20, 2.5f, 8.2f, 0.55f, 0.95f, useCross: true);
                    if (AudioSynthManager.Instance != null)
                        AudioSynthManager.Instance.PlayNodePop(true);
                    if (JuiceController.Instance != null)
                        JuiceController.Instance.TriggerChainShake(0.20f);
                    if (WaveManager.Instance != null)
                        WaveManager.Instance.EnqueueExternalWave(WavePayload.CreateBeaconOverload(pos));
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(pos + Vector2.up * 0.6f, "BEACON OVERLOAD!", ThemeColor, 1.22f, isHero: true);
                    break;
            }

            // v5.1 Chain Cracker (SPARK): micro-waves (<= 2.40u) detonating a node spawn another micro-wave (depth < 4)!
            if (sourceMaxRadius <= 2.40f && sourceDepth < 4 && WaveManager.Instance != null && ModManager.Instance != null)
            {
                float sparkChance = ModManager.Instance.GetChainCrackerChance();
                if (sparkChance > 0f && Random.value < sparkChance)
                {
                    var spark = new WavePayload
                    {
                        origin = pos,
                        currentRadius = 0.08f,
                        maxRadius = 2.05f,
                        speed = 8.4f,
                        powerMultiplier = 1.25f,
                        remainingBounces = 0,
                        flags = WaveTag.Secondary | WaveTag.MicroWave,
                        recursionDepth = sourceDepth + 1,
                        hitThickness = 0.34f,
                        color = new Color(1.45f, 0.68f, 0.22f, 1f)
                    };
                    WaveManager.Instance.EnqueueExternalWave(spark);
                    GameEvents.RaiseModTriggeredAt("chain_cracker", pos, new Color(1f, 0.62f, 0.22f, 1f));
                }
            }

            if (FloatingTextPool.Instance != null)
                FloatingTextPool.Instance.SpawnText(pos, $"+{ScoreFormatter.FormatCompact(scoreGained)}", ThemeColor, Type == NodeType.Singularity ? 1.15f : 0.95f, isHero: false);

            if (EnergyShardPool.Instance != null)
            {
                int shardCount = Type == NodeType.Singularity ? 10 : (Type == NodeType.Normal ? 3 : 5);
                EnergyShardPool.Instance.EmitShards(pos, ThemeColor, shardCount, toCoins: false);
            }

            if (!survivedPrism)
            {
                BoardSpawner.UnregisterNode(this);
                GameEvents.RaiseNodeDestroyed(this, scoreGained, (float)currentMult);
                Destroy(gameObject);
            }
            else
            {
                GameEvents.RaiseNodeDestroyed(this, scoreGained, (float)currentMult);
            }
        }

        private int CountNearbyAliveNodes(Vector2 center, float radius)
        {
            int c = 0;
            var nodes = BoardSpawner.ActiveNodes;
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i] != null && nodes[i] != this && nodes[i].IsAlive && Vector2.Distance(center, nodes[i].Position2D) <= radius)
                    c++;
            }
            return c;
        }

        private static int CountTotalAliveNodes()
        {
            int c = 0;
            var nodes = BoardSpawner.ActiveNodes;
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i] != null && nodes[i].IsAlive) c++;
            return c;
        }
    }
}

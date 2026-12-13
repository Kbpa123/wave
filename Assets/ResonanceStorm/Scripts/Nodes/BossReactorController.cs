using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// v4.0 Multi-Phase Central Quantum Reactor Boss:
    /// - 2-Layer (Act 1 & Act 2) or 3-Layer (Act 3 & Endless) Shield HP (anti-one-shot!)
    /// - Breaking a non-final layer triggers 0.4s slow-mo shatter, clears residual waves,
    ///   spawns a fresh escort wave (+ 2 Black Holes for TwinSupernova), and refunds +2 PULSES!
    /// - Cross-layer high-energy laser damage + 2-frame white hit flash + rotating Deflector plates.
    /// </summary>
    public class BossReactorController : MonoBehaviour
    {
        public static BossReactorController Instance { get; private set; }

        public bool IsActive => _isActive;
        public bool IsShieldBroken => _isActive && RemainingLayers <= 0;
        public bool IsInPhaseTransition => _inPhaseTransition;
        public BossArchetype Archetype { get; private set; }
        public int TotalLayers { get; private set; }
        public int RemainingLayers { get; private set; }
        public double PerLayerHP { get; private set; }
        public double ShieldHP { get; private set; } // Current layer HP
        public double MaxShieldHP => PerLayerHP;
        public double OverkillDamage { get; private set; }
        public Vector2 Center2D => new Vector2(transform.position.x, transform.position.y);
        public float DeflectorRadius => 2.15f;

        private bool _isActive;
        private bool _inPhaseTransition;
        private int _hitFlashFrames;
        private float _deflectorAngleDeg;

        private Transform _coreRoot;
        private SpriteRenderer _coreSr;
        private SpriteRenderer _twinCoreASr;
        private SpriteRenderer _twinCoreBSr;
        private Transform _twinOrbitTr;
        private SpriteRenderer _shieldRingSr;
        private Transform _deflectorRoot;
        private LineRenderer _hpArcLr;
        private TextMesh _worldHpText;
        private GameObject _worldHpGo;

        private Color _baseCoreColor = Color.white;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SpawnBoss(BossArchetype archetype, int layers, double perLayerHp, Vector2 center)
        {
            ClearBoss();

            Archetype = archetype;
            TotalLayers = Mathf.Max(1, layers);
            RemainingLayers = TotalLayers;
            PerLayerHP = System.Math.Max(1.0, perLayerHp);
            ShieldHP = PerLayerHP;
            OverkillDamage = 0;
            _deflectorAngleDeg = 0f;
            _inPhaseTransition = false;
            _isActive = true;

            transform.position = new Vector3(center.x, center.y, 0f);
            _baseCoreColor = BossCatalog.GetAccentColor(archetype);

            BuildVisuals(archetype);
            UpdateShieldVisuals();
        }

        public void ClearBoss()
        {
            StopAllCoroutines();
            _isActive = false;
            _inPhaseTransition = false;
            RemainingLayers = 0;
            ShieldHP = 0;
            PerLayerHP = 0;
            OverkillDamage = 0;
            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);

            _coreRoot = null;
            _coreSr = null;
            _twinCoreASr = null;
            _twinCoreBSr = null;
            _twinOrbitTr = null;
            _shieldRingSr = null;
            _deflectorRoot = null;
            _hpArcLr = null;
            _worldHpText = null;
            _worldHpGo = null;
        }

        private void BuildVisuals(BossArchetype archetype)
        {
            PixelAssetFactory.EnsureInitialized();
            var addMat = PixelAssetFactory.CreateVertexColorMaterial(additive: true);
            var stdMat = PixelAssetFactory.CreateVertexColorMaterial(additive: false);

            var coreGo = new GameObject("BossCore");
            coreGo.transform.SetParent(transform, false);
            _coreRoot = coreGo.transform;

            if (archetype == BossArchetype.TwinSupernova)
            {
                _twinOrbitTr = coreGo.transform;
                _twinCoreASr = CreateSubSprite(_twinOrbitTr, "TwinA", PixelAssetFactory.HarmonicVaultCoreSprite, addMat, new Vector3(-0.55f, 0f, 0f), 1.05f, new Color(1.4f, 0.72f, 0.22f, 1f), 14);
                _twinCoreBSr = CreateSubSprite(_twinOrbitTr, "TwinB", PixelAssetFactory.SingularityCoreSprite, stdMat, new Vector3(0.55f, 0f, 0f), 1.05f, new Color(1.3f, 0.40f, 1.4f, 1f), 14);
            }
            else
            {
                Sprite coreSprite = archetype == BossArchetype.InsulatedSingularity
                    ? PixelAssetFactory.SingularityCoreSprite
                    : PixelAssetFactory.HarmonicVaultCoreSprite;
                _coreSr = CreateSubSprite(_coreRoot, "CoreSprite", coreSprite, archetype == BossArchetype.InsulatedSingularity ? stdMat : addMat, Vector3.zero, 1.85f, _baseCoreColor * 1.25f, 14);
            }

            CreateSubSprite(transform, "BossHalo", PixelAssetFactory.NodeGlowHaloSprite, addMat, new Vector3(0f, 0f, 0.12f), 4.2f, new Color(_baseCoreColor.r, _baseCoreColor.g, _baseCoreColor.b, 0.42f), 6);
            _shieldRingSr = CreateSubSprite(transform, "ShieldRing", PixelAssetFactory.NodeScanRingSprite, addMat, new Vector3(0f, 0f, 0.04f), 2.55f, new Color(_baseCoreColor.r, _baseCoreColor.g, _baseCoreColor.b, 0.75f), 11);

            var hpGo = new GameObject("BossShieldHPArc");
            hpGo.transform.SetParent(transform, false);
            _hpArcLr = hpGo.AddComponent<LineRenderer>();
            _hpArcLr.useWorldSpace = false;
            _hpArcLr.loop = false;
            _hpArcLr.startWidth = 0.15f;
            _hpArcLr.endWidth = 0.15f;
            _hpArcLr.sharedMaterial = addMat;
            _hpArcLr.sortingOrder = 22;

            if (archetype == BossArchetype.DeflectorCore)
            {
                var defGo = new GameObject("DeflectorPlates");
                defGo.transform.SetParent(transform, false);
                _deflectorRoot = defGo.transform;
                CreateSubSprite(_deflectorRoot, "DeflectorArcs", PixelAssetFactory.AegisShieldSprite, addMat, Vector3.zero, 3.85f, new Color(0.32f, 1.35f, 1.45f, 0.95f), 15);
            }

            // World-space 3D TextMesh directly below Boss (zero WorldSpace Canvas -> zero stray wireframe gizmo box!)
            _worldHpGo = new GameObject("BossHpLabel");
            _worldHpGo.layer = 0;
            _worldHpGo.transform.SetParent(transform, false);
            _worldHpGo.transform.localPosition = new Vector3(0f, -1.85f, -0.05f);
            _worldHpText = _worldHpGo.AddComponent<TextMesh>();
            _worldHpText.anchor = TextAnchor.MiddleCenter;
            _worldHpText.alignment = TextAlignment.Center;
            _worldHpText.fontSize = 36;
            _worldHpText.characterSize = 0.075f;
            _worldHpText.color = new Color(1f, 0.92f, 0.45f, 1f);
            if (PixelAssetFactory.DefaultFont != null)
            {
                _worldHpText.font = PixelAssetFactory.DefaultFont;
                var mr = _worldHpGo.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.sharedMaterial = PixelAssetFactory.DefaultFont.material;
                    mr.sortingOrder = 25;
                }
            }
        }

        private static SpriteRenderer CreateSubSprite(Transform parent, string name, Sprite sp, Material mat, Vector3 localPos, float scale, Color col, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sharedMaterial = mat;
            sr.color = col;
            sr.sortingOrder = order;
            return sr;
        }

        public bool IsPointBlockedByDeflector(Vector2 waveOrigin, float waveRadius)
        {
            if (!_isActive || IsShieldBroken || _inPhaseTransition || Archetype != BossArchetype.DeflectorCore) return false;

            float dist = Vector2.Distance(waveOrigin, Center2D);
            if (Mathf.Abs(dist - waveRadius) > DeflectorRadius + 0.35f) return false;
            if (dist < 0.1f) return false;

            Vector2 dir = (waveOrigin - Center2D).normalized;
            float angDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            float rel = Mathf.Repeat(angDeg - _deflectorAngleDeg, 180f);
            return rel >= 45f && rel <= 135f;
        }

        /// <summary>
        /// Applies high-energy laser damage to the current Shield Layer.
        /// Anti-one-shot: excess damage when breaking a non-final layer is clamped to the phase transition!
        /// </summary>
        public void ApplyLaserDamage(double damage, Vector2 sourceWorldPos, float currentMult)
        {
            if (!_isActive || double.IsNaN(damage) || damage <= 0) return;
            if (double.IsInfinity(damage)) damage = PerLayerHP > 0 ? PerLayerHP : 1e100;

            // v6.0 Campaign Boss Adaptive Frequency Lock: Boss is immune until corner Absorb Buoys are destroyed!
            if (CampaignManager.Instance != null && CampaignManager.Instance.IsFrequencyLocked)
            {
                if (FloatingTextPool.Instance != null)
                    FloatingTextPool.Instance.SpawnText(Center2D + Vector2.up * 1.4f, "LOCKED! 先拆浮标", new Color(0.88f, 0.36f, 1f, 1f), 0.92f);
                return;
            }

            if (BossLaserBeamPool.Instance != null)
                BossLaserBeamPool.Instance.FireLaser(sourceWorldPos, Center2D, currentMult, _baseCoreColor);

            if (_inPhaseTransition) return;

            if (RemainingLayers <= 0)
            {
                OverkillDamage += damage;
                return;
            }

            ShieldHP -= damage;
            _hitFlashFrames = 2;
            if (PixelParticlePool.Instance != null)
                PixelParticlePool.Instance.EmitBurst(Center2D + Random.insideUnitCircle * 0.45f, Color.white, 4, 1.4f, 4.2f, 0.22f, 0.48f);

            if (ShieldHP <= 0)
            {
                if (RemainingLayers > 1)
                {
                    // Phase Transition: break current layer only (anti-one-shot!) and advance to next layer!
                    ShieldHP = 0;
                    RemainingLayers--;
                    if (CampaignManager.Instance != null && CampaignManager.Instance.IsCampaignActive)
                        CampaignManager.Instance.NotifyBossLayerBroken(RemainingLayers);
                    StartCoroutine(PhaseTransitionRoutine());
                }
                else
                {
                    // Final Layer Shattered!
                    OverkillDamage += -ShieldHP;
                    ShieldHP = 0;
                    RemainingLayers = 0;
                    if (CampaignManager.Instance != null && CampaignManager.Instance.IsCampaignActive)
                        CampaignManager.Instance.NotifyBossLayerBroken(0);
                    OnFinalShieldShattered();
                }
            }

            UpdateShieldVisuals();
        }

        /// <summary>Heals the Boss's current Shield Layer (triggered by EntropyParasite Mitosis!).</summary>
        public void HealCurrentLayer(float fraction = 0.08f)
        {
            if (!_isActive || IsShieldBroken || _inPhaseTransition || PerLayerHP <= 0) return;
            double heal = System.Math.Round(PerLayerHP * fraction);
            ShieldHP = System.Math.Min(PerLayerHP, ShieldHP + heal);
            UpdateShieldVisuals();
            if (FloatingTextPool.Instance != null)
                FloatingTextPool.Instance.SpawnText(Center2D + Vector2.up * 1.15f, $"BOSS HEAL +{Mathf.RoundToInt(fraction * 100f)}%!", new Color(1f, 0.22f, 0.45f, 1f), 1.18f, isHero: true);
        }

        private IEnumerator PhaseTransitionRoutine()
        {
            _inPhaseTransition = true;

            if (PixelParticlePool.Instance != null)
                PixelParticlePool.Instance.EmitBurst(Center2D, _baseCoreColor * 1.4f, 28, 2.8f, 10f, 0.65f, 1.0f, useCross: true, zPop: 4f);
            if (WeaveGridRenderer.Instance != null)
                WeaveGridRenderer.Instance.ApplyPointImpulse(Center2D, 6.5f, 5.5f, _baseCoreColor);
            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlaySingularityDetonate();
            if (FloatingTextPool.Instance != null)
                FloatingTextPool.Instance.SpawnText(Center2D + Vector2.up * 0.95f, $"LAYER SHATTERED! +2 PULSES", new Color(1f, 0.88f, 0.25f, 1f), 1.38f, isHero: true);

            // 0.4s dramatic slow-motion shield break!
            if (JuiceController.Instance != null)
            {
                JuiceController.Instance.TriggerLinkTime(
                    duration: 0.40f,
                    slowScale: 0.18f,
                    zoomInDelta: 1.15f,
                    focusWorldPos: Center2D,
                    vignetteTint: new Color(0.28f, 0.14f, 0.04f, 1f),
                    chromaPeak: 0.55f,
                    accentColor: new Color(1f, 0.86f, 0.25f, 1f),
                    force: true
                );
            }

            // Clear residual waves immediately so the next layer starts clean (anti-one-shot!)
            if (WaveManager.Instance != null)
                WaveManager.Instance.ClearAllWaves();

            yield return new WaitForSecondsRealtime(0.42f);

            // Refill next Shield Layer + refresh outer escort nodes + grant +2 PULSES!
            ShieldHP = PerLayerHP;
            if (BoardSpawner.Instance != null)
            {
                BoardSpawner.Instance.SpawnBossEscortWave(GameManager.Instance != null ? GameManager.Instance.Round : 4);

                // Act 3 TwinSupernova: throws 2 fresh Black Holes on every layer break!
                if (Archetype == BossArchetype.TwinSupernova)
                {
                    for (int b = 0; b < 2; b++)
                    {
                        float ang = Random.Range(0f, Mathf.PI * 2f);
                        Vector2 dropPos = Center2D + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Random.Range(3.2f, 4.3f);
                        BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, dropPos);
                    }
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(Center2D + Vector2.up * 1.6f, "+2 SINGULARITIES!", new Color(1f, 0.35f, 1f, 1f), 1.15f, isHero: true);
                }
            }

            if (GameManager.Instance != null)
                GameManager.Instance.GrantBonusPulse(2, bypassCap: true);

            _inPhaseTransition = false;
            UpdateShieldVisuals();
        }

        private void OnFinalShieldShattered()
        {
            if (_deflectorRoot != null) _deflectorRoot.gameObject.SetActive(false);
            if (_shieldRingSr != null) _shieldRingSr.enabled = false;
            if (_hpArcLr != null) _hpArcLr.enabled = false;
            if (_worldHpGo != null) _worldHpGo.SetActive(false);

            if (PixelParticlePool.Instance != null)
                PixelParticlePool.Instance.EmitBurst(Center2D, new Color(1.45f, 0.90f, 0.25f, 1f), 36, 3.2f, 12.0f, 0.85f, 1.15f, useCross: true, zPop: 5f);
            if (WeaveGridRenderer.Instance != null)
                WeaveGridRenderer.Instance.ApplyPointImpulse(Center2D, 7.5f, 6.5f, new Color(1.4f, 0.85f, 0.25f, 1f));
            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlaySingularityDetonate();
            if (FloatingTextPool.Instance != null)
                FloatingTextPool.Instance.SpawnText(Center2D + Vector2.up * 0.9f, "REACTOR SHATTERED!", new Color(1f, 0.88f, 0.25f, 1f), 1.45f, isHero: true);
            if (JuiceController.Instance != null)
            {
                JuiceController.Instance.TriggerLinkTime(
                    duration: 0.55f,
                    slowScale: 0.16f,
                    zoomInDelta: 1.25f,
                    focusWorldPos: Center2D,
                    vignetteTint: new Color(0.30f, 0.16f, 0.02f, 1f),
                    chromaPeak: 0.62f,
                    accentColor: new Color(1f, 0.86f, 0.25f, 1f),
                    force: true
                );
            }

            GameEvents.RaiseTargetCleared();
        }

        private void UpdateShieldVisuals()
        {
            float ratio = PerLayerHP > 0 ? Mathf.Clamp01((float)(ShieldHP / PerLayerHP)) : 0f;

            if (_hpArcLr != null && _hpArcLr.enabled)
            {
                int segs = Mathf.Max(2, Mathf.RoundToInt(48 * ratio));
                _hpArcLr.positionCount = ratio > 0.001f ? segs + 1 : 0;
                float r = 1.48f;
                for (int i = 0; i <= segs && ratio > 0.001f; i++)
                {
                    float frac = (i / (float)segs) * ratio;
                    float ang = (90f - frac * 360f) * Mathf.Deg2Rad;
                    _hpArcLr.SetPosition(i, new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r, -0.04f));
                }

                // Distinct layer tinting: Layer 3 = cyan, Layer 2 = gold, Layer 1 = critical crimson-orange
                Color layerBase = RemainingLayers >= 3 ? new Color(0.30f, 0.96f, 1f, 1f)
                    : (RemainingLayers == 2 ? new Color(1f, 0.84f, 0.24f, 1f) : new Color(1f, 0.28f, 0.28f, 1f));
                _hpArcLr.startColor = layerBase;
                _hpArcLr.endColor = layerBase;
            }

            if (_worldHpText != null)
            {
                _worldHpText.text = RemainingLayers <= 0
                    ? "SHIELD BROKEN ★"
                    : $"L{RemainingLayers}/{TotalLayers} · {ScoreFormatter.FormatCompact(ShieldHP)}";
                _worldHpText.color = RemainingLayers == 1 ? new Color(1f, 0.45f, 0.42f, 1f) : Color.white;
            }

            // Sync Left HUD bar cleanly with current layer progress!
            if (GameManager.Instance != null && GameManager.Instance.IsBossRound)
            {
                double dealtThisLayer = RemainingLayers <= 0 ? PerLayerHP : System.Math.Max(0.0, PerLayerHP - ShieldHP);
                GameEvents.RaiseScoreChanged(dealtThisLayer, PerLayerHP);
            }
        }

        private void Update()
        {
            if (!_isActive) return;
            float dt = Time.deltaTime;

            if (_coreRoot != null)
                _coreRoot.Rotate(0f, 0f, (Archetype == BossArchetype.TwinSupernova ? 65f : 32f) * dt);

            if (_shieldRingSr != null && _shieldRingSr.enabled)
                _shieldRingSr.transform.Rotate(0f, 0f, -24f * dt);

            if (_deflectorRoot != null && _deflectorRoot.gameObject.activeSelf)
            {
                _deflectorAngleDeg = Mathf.Repeat(_deflectorAngleDeg + 46f * dt, 360f);
                _deflectorRoot.localRotation = Quaternion.Euler(0f, 0f, _deflectorAngleDeg);
            }

            if (_hitFlashFrames > 0)
            {
                _hitFlashFrames--;
                Color flash = Color.white * 1.8f;
                if (_coreSr != null) _coreSr.color = flash;
                if (_twinCoreASr != null) _twinCoreASr.color = flash;
                if (_twinCoreBSr != null) _twinCoreBSr.color = flash;
            }
            else
            {
                float dmgGlow = PerLayerHP > 0 ? 1f + (1f - (float)(ShieldHP / PerLayerHP)) * 0.45f : 1f;
                if (_coreSr != null) _coreSr.color = _baseCoreColor * (1.20f * dmgGlow);
                if (_twinCoreASr != null) _twinCoreASr.color = new Color(1.4f, 0.72f, 0.22f, 1f) * dmgGlow;
                if (_twinCoreBSr != null) _twinCoreBSr.color = new Color(1.3f, 0.40f, 1.4f, 1f) * dmgGlow;
            }
        }
    }
}

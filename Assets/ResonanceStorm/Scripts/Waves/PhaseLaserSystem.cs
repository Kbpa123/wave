using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ResonanceStorm
{
    /// <summary>
    /// v5.1 Archetype B Weapon Form — Phase Laser Cannon (相位激光炮):
    /// - Hold & drag LMB to preview the full wall-bouncing laser trajectory.
    /// - On release, fires a piercing HDR laser beam that bounces off arena walls (2/3/4 times),
    ///   pierces nodes (bypasses Threshold Shields!), stacks Focus Lens power per pierce/bounce,
    ///   and deals massive direct damage to the Central Boss Reactor Core!
    /// </summary>
    public class PhaseLaserSystem : MonoBehaviour
    {
        public static PhaseLaserSystem Instance { get; private set; }

        private LineRenderer _aimPreviewLr;
        private Material _beamMat;
        private readonly List<Vector2> _scratchPts = new List<Vector2>(8);
        private readonly List<NodeController> _hitScratch = new List<NodeController>(32);

        public static PhaseLaserSystem EnsureInstance()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("PhaseLaserSystem");
            return go.AddComponent<PhaseLaserSystem>();
        }

        private void Awake()
        {
            Instance = this;
            PixelAssetFactory.EnsureInitialized();
            _beamMat = PixelAssetFactory.CreateVertexColorMaterial(additive: true);

            var aimGo = new GameObject("LaserAimPreview");
            aimGo.transform.SetParent(transform, false);
            _aimPreviewLr = aimGo.AddComponent<LineRenderer>();
            _aimPreviewLr.useWorldSpace = true;
            _aimPreviewLr.sharedMaterial = _beamMat;
            _aimPreviewLr.startWidth = 0.06f;
            _aimPreviewLr.endWidth = 0.04f;
            _aimPreviewLr.startColor = new Color(0.35f, 0.96f, 1f, 0.72f);
            _aimPreviewLr.endColor = new Color(0.35f, 0.96f, 1f, 0.22f);
            _aimPreviewLr.sortingOrder = 18;
            _aimPreviewLr.enabled = false;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void UpdateAimPreview(Vector2 origin, Vector2 dir, int maxBounces)
        {
            if (_aimPreviewLr == null) return;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;
            dir.Normalize();

            ComputeBouncePath(origin, dir, maxBounces, _scratchPts);
            _aimPreviewLr.positionCount = _scratchPts.Count;
            for (int i = 0; i < _scratchPts.Count; i++)
                _aimPreviewLr.SetPosition(i, new Vector3(_scratchPts[i].x, _scratchPts[i].y, -0.05f));
            _aimPreviewLr.enabled = true;
        }

        public void HideAimPreview()
        {
            if (_aimPreviewLr != null) _aimPreviewLr.enabled = false;
        }

        public void FirePhaseLaser(Vector2 origin, Vector2 dir, float basePower, int maxBounces, Color beamColor)
        {
            HideAimPreview();
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;
            dir.Normalize();

            var pts = new List<Vector2>(maxBounces + 2);
            ComputeBouncePath(origin, dir, maxBounces, pts);
            if (pts.Count < 2) return;

            float focusStep = ModManager.Instance != null ? ModManager.Instance.GetFocusLensPowerPerHit() : 0f;
            bool hasFocus = ModManager.Instance != null && ModManager.Instance.HasFocusLens;
            float currentPower = basePower;

            var drawnPts = new List<Vector2>(pts.Count) { pts[0] };
            bool beamStopped = false;
            bool bossHitThisShot = false;
            int chargeStacks = 0; // Pierced nodes + wall bounces (>= 2 overcharges laser to detonate Black Holes!)

            for (int s = 0; s < pts.Count - 1 && !beamStopped; s++)
            {
                Vector2 a = pts[s];
                Vector2 b = pts[s + 1];

                // Wall reflection spark + charge stack + Focus Lens bounce bonus
                if (s > 0)
                {
                    chargeStacks++;
                    if (focusStep > 0f)
                    {
                        currentPower += focusStep;
                        GameEvents.RaiseModTriggeredAt("focus_lens", a, new Color(0.55f, 0.85f, 1f, 1f));
                    }
                    if (PixelParticlePool.Instance != null)
                        PixelParticlePool.Instance.EmitBurst(a, beamColor, 10, 1.8f, 5.2f, 0.28f, 0.55f, useCross: true);
                    if (WeaveGridRenderer.Instance != null)
                        WeaveGridRenderer.Instance.ApplyPointImpulse(a, 2.4f, 2.2f, beamColor);
                }

                // 1. Collect all nodes pierced along segment a -> b (sorted by distance from a)
                _hitScratch.Clear();
                var nodes = BoardSpawner.ActiveNodes;
                for (int i = 0; i < nodes.Count; i++)
                {
                    var n = nodes[i];
                    if (n == null || !n.IsAlive) continue;
                    float dist = DistancePointToSegment(n.Position2D, a, b);
                    float hitRad = n.Type == NodeType.Singularity ? 0.85f : 0.52f;
                    if (dist <= hitRad + 0.35f)
                        _hitScratch.Add(n);
                }

                _hitScratch.Sort((x, y) =>
                    Vector2.SqrMagnitude(x.Position2D - a).CompareTo(Vector2.SqrMagnitude(y.Position2D - a)));

                for (int i = 0; i < _hitScratch.Count; i++)
                {
                    var n = _hitScratch[i];
                    if (n == null || !n.IsAlive) continue;

                    bool pierced = n.OnLaserBeamHit(currentPower, n.Position2D, chargeStacks);
                    if (!pierced)
                    {
                        // Beam was physically blocked/swallowed by this obstacle! Terminate right here!
                        drawnPts.Add(n.Position2D);
                        beamStopped = true;
                        break;
                    }

                    chargeStacks++;
                    if (focusStep > 0f)
                    {
                        currentPower += focusStep;
                        GameEvents.RaiseModTriggeredAt("focus_lens", n.Position2D, new Color(0.55f, 0.85f, 1f, 1f));
                    }
                }

                if (beamStopped) break;
                drawnPts.Add(b);

                // 2. Direct hit on Central Boss Reactor Core!
                if (BossReactorController.Instance != null && BossReactorController.Instance.IsActive &&
                    !BossReactorController.Instance.IsShieldBroken && !BossReactorController.Instance.IsInPhaseTransition)
                {
                    Vector2 bossPos = BossReactorController.Instance.Center2D;
                    float bossDist = DistancePointToSegment(bossPos, a, b);
                    if (bossDist <= 1.45f)
                    {
                        bossHitThisShot = true;
                        float mult = GameManager.Instance != null ? GameManager.Instance.Multiplier : 1f;
                        double dmg = 260.0 * currentPower * mult;
                        if (hasFocus) dmg *= 1.8;
                        if (GameManager.Instance != null && GameManager.Instance.ActiveProtocol == StarterProtocolType.LaserSniper)
                            dmg *= 1.20;
                        if (ModManager.Instance != null)
                        {
                            dmg *= ModManager.Instance.GetCapitalOverdriveRealtimeFactor(GameManager.Instance != null ? GameManager.Instance.Coins : 0);
                            dmg *= ModManager.Instance.GetAntimatterCoatingFactor();
                            if (GameManager.Instance != null && GameManager.Instance.ClicksRemaining == 0)
                            {
                                float fv = ModManager.Instance.GetFinalVerdictPerNodeBonus();
                                if (fv > 0f) dmg *= 1.0 + BoardSpawner.ActiveNodes.Count * fv;
                            }
                        }
                        if (double.IsNaN(dmg) || dmg < 0.0) dmg = 260.0;
                        else if (double.IsInfinity(dmg) || dmg > 1e100) dmg = 1e100;
                        else dmg = Math.Round(dmg);

                        BossReactorController.Instance.ApplyLaserDamage(dmg, a, mult);
                        if (GameManager.Instance != null)
                        {
                            GameManager.Instance.NotifyMajorNodeDetonated();
                            GameManager.Instance.AddScore(dmg);
                        }
                        if (FloatingTextPool.Instance != null)
                            FloatingTextPool.Instance.SpawnText(bossPos + Vector2.up * 1.1f, $"BEAM CRIT -{ScoreFormatter.FormatCompact(dmg)}!", new Color(0.35f, 0.96f, 1f, 1f), 1.32f, isHero: true);
                        if (PixelParticlePool.Instance != null)
                            PixelParticlePool.Instance.EmitBurst(bossPos, beamColor, 18, 2.5f, 7.2f, 0.36f, 0.72f, useCross: true);
                    }
                }

                // Ripple grid along beam midpoint
                if (WeaveGridRenderer.Instance != null)
                    WeaveGridRenderer.Instance.ApplyPointImpulse((a + b) * 0.5f, 2.6f, 1.8f, beamColor);
            }

            // Spawn clipped HDR laser visual beam (stops cleanly on blocking obstacles!)
            StartCoroutine(BeamVisualRoutine(drawnPts, beamColor, basePower >= 8f ? 0.36f : 0.24f));
            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlaySingularityDetonate();
            if (JuiceController.Instance != null)
                JuiceController.Instance.TriggerWaveShake(bossHitThisShot ? 0.26f : 0.16f);
        }

        private void ComputeBouncePath(Vector2 origin, Vector2 dir, int maxBounces, List<Vector2> outPoints)
        {
            outPoints.Clear();
            Rect b = WaveManager.Instance != null ? WaveManager.Instance.ArenaBounds : new Rect(-11.8f, -6.2f, 23.6f, 11.1f);
            Vector2 p = origin;
            Vector2 d = dir.normalized;
            outPoints.Add(p);

            int segs = Mathf.Clamp(maxBounces + 1, 1, 8);
            for (int i = 0; i < segs; i++)
            {
                float tMin = float.MaxValue;
                Vector2 normal = Vector2.zero;

                if (d.x > 0.0001f)
                {
                    float tx = (b.xMax - p.x) / d.x;
                    if (tx > 0.001f && tx < tMin) { tMin = tx; normal = Vector2.left; }
                }
                else if (d.x < -0.0001f)
                {
                    float tx = (b.xMin - p.x) / d.x;
                    if (tx > 0.001f && tx < tMin) { tMin = tx; normal = Vector2.right; }
                }

                if (d.y > 0.0001f)
                {
                    float ty = (b.yMax - p.y) / d.y;
                    if (ty > 0.001f && ty < tMin) { tMin = ty; normal = Vector2.down; }
                }
                else if (d.y < -0.0001f)
                {
                    float ty = (b.yMin - p.y) / d.y;
                    if (ty > 0.001f && ty < tMin) { tMin = ty; normal = Vector2.up; }
                }

                if (tMin >= float.MaxValue * 0.5f) break;

                Vector2 hit = p + d * tMin;
                outPoints.Add(hit);
                p = hit + normal * 0.02f;
                d = Vector2.Reflect(d, normal).normalized;
            }
        }

        private IEnumerator BeamVisualRoutine(List<Vector2> pts, Color tint, float baseWidth)
        {
            var outerGo = new GameObject("PhaseLaserOuter");
            outerGo.transform.SetParent(transform, false);
            var outer = outerGo.AddComponent<LineRenderer>();
            outer.useWorldSpace = true;
            outer.sharedMaterial = _beamMat;
            outer.positionCount = pts.Count;
            outer.sortingOrder = 21;
            for (int i = 0; i < pts.Count; i++) outer.SetPosition(i, new Vector3(pts[i].x, pts[i].y, -0.08f));

            var coreGo = new GameObject("PhaseLaserCore");
            coreGo.transform.SetParent(transform, false);
            var core = coreGo.AddComponent<LineRenderer>();
            core.useWorldSpace = true;
            core.sharedMaterial = _beamMat;
            core.positionCount = pts.Count;
            core.sortingOrder = 22;
            for (int i = 0; i < pts.Count; i++) core.SetPosition(i, new Vector3(pts[i].x, pts[i].y, -0.10f));

            const float duration = 0.40f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float fade = 1f - t * t;
                outer.startWidth = outer.endWidth = baseWidth * (1.25f - 0.85f * t);
                core.startWidth = core.endWidth = baseWidth * 0.36f * fade;
                outer.startColor = outer.endColor = new Color(tint.r, tint.g, tint.b, fade * 0.95f);
                core.startColor = core.endColor = new Color(1f, 1f, 1f, fade);
                yield return null;
            }

            Destroy(outerGo);
            Destroy(coreGo);
        }

        private static float DistancePointToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.00001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + ab * t);
        }
    }
}

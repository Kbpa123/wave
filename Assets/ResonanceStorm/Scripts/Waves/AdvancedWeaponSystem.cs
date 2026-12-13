using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ResonanceStorm
{
    /// <summary>
    /// Dedicated physical weapon controller for the Advanced Main Weapons with unique release mechanics:
    /// 1. 【双点弦波 (chord_tether)】 & Artifact ★【星穹竖琴 (evo_celestial_harp)】:
    ///    Drag from Point A to Point B to stretch a taut quantum chord that sweeps perpendicularly outward.
    /// 2. 【轨道回旋镖 (orbital_boomerang)】 & Artifact ★【双星日冕轮 (evo_binary_corona)】:
    ///    Click to launch a curved elliptical boomerang core that loops out & returns while dropping ripples.
    /// </summary>
    public class AdvancedWeaponSystem : MonoBehaviour
    {
        public static AdvancedWeaponSystem Instance { get; private set; }
        public int ActiveEffectsCount { get; private set; }

        private LineRenderer _aimMainLine;
        private LineRenderer _aimBandTop;
        private LineRenderer _aimBandBot;
        private Material _additiveMat;

        public static AdvancedWeaponSystem EnsureInstance()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("AdvancedWeaponSystem");
            return go.AddComponent<AdvancedWeaponSystem>();
        }

        private void Awake()
        {
            Instance = this;
            PixelAssetFactory.EnsureInitialized();
            _additiveMat = PixelAssetFactory.CreateVertexColorMaterial(additive: true);
            BuildAimPreviewLines();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void BuildAimPreviewLines()
        {
            _aimMainLine = CreateLine("ChordAimMain", 0.085f, 34);
            _aimBandTop = CreateLine("ChordAimBandTop", 0.035f, 32);
            _aimBandBot = CreateLine("ChordAimBandBot", 0.035f, 32);
            HideChordAimPreview();
        }

        private LineRenderer CreateLine(string name, float width, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.sharedMaterial = _additiveMat;
            lr.sortingOrder = sortingOrder;
            lr.numCapVertices = 2;
            return lr;
        }

        public void UpdateChordAimPreview(Vector2 a, Vector2 b, float sweepHalfDist, bool isHarp)
        {
            if (_aimMainLine == null) return;
            Vector2 dir = b - a;
            if (dir.sqrMagnitude < 0.04f)
            {
                b = a + Vector2.right * 2.2f;
                dir = b - a;
            }
            // Clamp max chord length so basic weapon stays modest and tactical
            float maxLen = isHarp ? 9.5f : 6.2f;
            if (dir.magnitude > maxLen) b = a + dir.normalized * maxLen;

            Vector2 perp = new Vector2(-dir.normalized.y, dir.normalized.x) * sweepHalfDist;
            Color mainCol = isHarp ? new Color(1.00f, 0.88f, 0.34f, 0.92f) : new Color(0.72f, 0.96f, 1.00f, 0.85f);
            Color bandCol = isHarp ? new Color(1.00f, 0.78f, 0.25f, 0.36f) : new Color(0.45f, 0.88f, 1.00f, 0.28f);

            SetLine(_aimMainLine, a, b, mainCol);
            SetLine(_aimBandTop, a + perp, b + perp, bandCol);
            SetLine(_aimBandBot, a - perp, b - perp, bandCol);
        }

        public void HideChordAimPreview()
        {
            if (_aimMainLine != null) _aimMainLine.gameObject.SetActive(false);
            if (_aimBandTop != null) _aimBandTop.gameObject.SetActive(false);
            if (_aimBandBot != null) _aimBandBot.gameObject.SetActive(false);
        }

        private static void SetLine(LineRenderer lr, Vector2 p0, Vector2 p1, Color col)
        {
            lr.gameObject.SetActive(true);
            lr.SetPosition(0, new Vector3(p0.x, p0.y, -0.25f));
            lr.SetPosition(1, new Vector3(p1.x, p1.y, -0.25f));
            lr.startColor = col;
            lr.endColor = col;
        }

        // =========================================================================
        // 1. 【双点弦波 (chord_tether)】 & ★【星穹竖琴 (evo_celestial_harp)】
        // =========================================================================
        public void FireChordSweep(Vector2 a, Vector2 b, float power, float sweepHalfDist, bool isHarp)
        {
            HideChordAimPreview();
            Vector2 dir = b - a;
            if (dir.sqrMagnitude < 0.09f)
            {
                b = a + Vector2.right * 2.4f;
                dir = b - a;
            }
            float maxLen = isHarp ? 9.5f : 6.2f;
            if (dir.magnitude > maxLen) b = a + dir.normalized * maxLen;

            StartCoroutine(ChordSweepRoutine(a, b, power, sweepHalfDist, isHarp));
        }

        private IEnumerator ChordSweepRoutine(Vector2 a, Vector2 b, float power, float sweepHalfDist, bool isHarp)
        {
            ActiveEffectsCount++;
            Vector2 dir = (b - a).normalized;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            Color col = isHarp ? new Color(1.55f, 1.24f, 0.36f, 1f) : new Color(0.68f, 0.96f, 1.45f, 1f);

            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlayStringPluck();
            if (JuiceController.Instance != null)
                JuiceController.Instance.TriggerWaveShake(isHarp ? 0.16f : 0.08f);

            if (isHarp)
            {
                GameEvents.RaiseModTriggeredAt("evo_celestial_harp", (a + b) * 0.5f, new Color(1f, 0.88f, 0.34f, 1f));
                ArtifactVFXPool.EnsureInstance().PlayCelestialHarpVFX(a, b);
            }
            else
            {
                GameEvents.RaiseModTriggeredAt("chord_tether", (a + b) * 0.5f, new Color(0.75f, 0.96f, 1f, 1f));
            }

            // Two sweeping visual lines moving symmetrically outward (+perp and -perp)
            var lrPos = CreateLine("ChordSweepPos", isHarp ? 0.14f : 0.095f, 24);
            var lrNeg = CreateLine("ChordSweepNeg", isHarp ? 0.14f : 0.095f, 24);
            var hitSet = new HashSet<int>();
            bool bossHit = false;

            // Artifact ★【星穹竖琴】: fire 5 golden harmonic overtone pulses along the string!
            if (isHarp && WaveManager.Instance != null)
            {
                for (int h = 0; h < 5; h++)
                {
                    float frac = h / 4f;
                    Vector2 hp = Vector2.Lerp(a, b, frac);
                    var hw = WavePayload.CreateResonanceShock(hp, 1);
                    hw.maxRadius = 2.65f;
                    hw.speed = 7.8f;
                    hw.powerMultiplier = power * 0.72f;
                    hw.flags |= WaveTag.ArmorPiercing;
                    hw.color = new Color(1.55f, 1.22f, 0.32f, 1f);
                    WaveManager.Instance.EnqueueExternalWave(hw);
                }
            }

            float dur = isHarp ? 0.42f : 0.32f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float ease = 1f - (1f - t) * (1f - t);
                float offset = ease * sweepHalfDist;
                float fade = 1f - t * t;

                Color curCol = new Color(col.r * fade, col.g * fade, col.b * fade, fade);
                Vector2 p0A = a + perp * offset;
                Vector2 p1A = b + perp * offset;
                Vector2 p0B = a - perp * offset;
                Vector2 p1B = b - perp * offset;

                SetLine(lrPos, p0A, p1A, curCol);
                SetLine(lrNeg, p0B, p1B, curCol);

                // Sweep-collide with all active nodes along both expanding chords
                var nodes = BoardSpawner.ActiveNodes;
                float hitWidth = isHarp ? 0.56f : 0.44f;
                for (int i = nodes.Count - 1; i >= 0; i--)
                {
                    var node = nodes[i];
                    if (node == null || !node.IsAlive || hitSet.Contains(node.NodeId)) continue;
                    float dA = DistPointToSegment(node.Position2D, p0A, p1A);
                    float dB = DistPointToSegment(node.Position2D, p0B, p1B);
                    if (dA <= hitWidth || dB <= hitWidth)
                    {
                        hitSet.Add(node.NodeId);
                        if (node.Type == NodeType.Singularity)
                        {
                            // Basic chord only clamps Black Hole if Harp artifact is active; otherwise spawns a micro-wave to help clamp!
                            if (isHarp)
                                node.ForceDetonate(power * 1.4f, allowBypassObstacles: true);
                            else if (WaveManager.Instance != null)
                                WaveManager.Instance.EnqueueExternalWave(WavePayload.CreatePrismSecondary(node.Position2D + perp * 0.2f, 1.6f, 1));
                        }
                        else
                        {
                            node.ForceDetonate(power, allowBypassObstacles: isHarp);
                        }
                    }
                }

                // Direct Boss hit if chord sweeps across central reactor
                if (!bossHit && BossReactorController.Instance != null && BossReactorController.Instance.IsActive)
                {
                    Vector2 bc = BossReactorController.Instance.Center2D;
                    if (DistPointToSegment(bc, p0A, p1A) <= 1.35f || DistPointToSegment(bc, p0B, p1B) <= 1.35f)
                    {
                        bossHit = true;
                        float mult = GameManager.Instance != null ? GameManager.Instance.Multiplier : 1f;
                        double dmg = System.Math.Min(1e100, (isHarp ? 220.0 : 120.0) * power * mult);
                        BossReactorController.Instance.ApplyLaserDamage(dmg, (a + b) * 0.5f, mult);
                        if (GameManager.Instance != null) GameManager.Instance.AddScore(dmg);
                    }
                }

                yield return null;
            }

            Destroy(lrPos.gameObject);
            Destroy(lrNeg.gameObject);
            ActiveEffectsCount = Mathf.Max(0, ActiveEffectsCount - 1);
        }

        // =========================================================================
        // 2. 【轨道回旋镖 (orbital_boomerang)】 & ★【双星日冕轮 (evo_binary_corona)】
        // =========================================================================
        public void FireBoomerang(Vector2 origin, float power, int pulseCount, float loopRadius, bool isCorona)
        {
            if (isCorona)
            {
                GameEvents.RaiseModTriggeredAt("evo_binary_corona", origin, new Color(1f, 0.68f, 0.18f, 1f));
                ArtifactVFXPool.EnsureInstance().PlayBinaryCoronaVFX(origin, loopRadius);
                // Launch 3 blazing solar-gold corona blades at 0°, 120°, 240°!
                for (int k = 0; k < 3; k++)
                    StartCoroutine(BoomerangFlightRoutine(origin, power * 1.15f, pulseCount + 2, loopRadius * 1.25f, k * 120f, isCorona: true, isLeadBlade: k == 0));
            }
            else
            {
                GameEvents.RaiseModTriggeredAt("orbital_boomerang", origin, new Color(0.38f, 1f, 0.84f, 1f));
                // Aim the single modest loop gently toward the arena center so it stays inside the playfield
                Vector2 arenaCenter = WaveManager.Instance != null ? WaveManager.Instance.ArenaBounds.center : new Vector2(2.5f, 0f);
                Vector2 toCenter = arenaCenter - origin;
                float baseAngle = toCenter.sqrMagnitude > 0.1f ? Mathf.Atan2(toCenter.y, toCenter.x) * Mathf.Rad2Deg : 0f;
                StartCoroutine(BoomerangFlightRoutine(origin, power, pulseCount, loopRadius, baseAngle, isCorona: false, isLeadBlade: true));
            }
        }

        private IEnumerator BoomerangFlightRoutine(Vector2 origin, float power, int pulseCount, float loopRadius, float angleDeg, bool isCorona, bool isLeadBlade)
        {
            ActiveEffectsCount++;

            var go = new GameObject(isCorona ? "CoronaBlade" : "PhaseBoomerang");
            go.transform.position = new Vector3(origin.x, origin.y, -0.22f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = isCorona ? PixelAssetFactory.AmplifierNodeSprite : PixelAssetFactory.PrismInnerCoreSprite;
            sr.sharedMaterial = _additiveMat;
            sr.color = isCorona ? new Color(1.55f, 0.92f, 0.22f, 1f) : new Color(0.42f, 1.35f, 1.10f, 1f);
            sr.sortingOrder = 26;
            float baseScale = isCorona ? 0.95f : 0.68f;
            go.transform.localScale = new Vector3(baseScale, baseScale, 1f);

            float rad = angleDeg * Mathf.Deg2Rad;
            Vector2 fwd = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            Vector2 right = new Vector2(-fwd.y, fwd.x);
            Rect bounds = WaveManager.Instance != null ? WaveManager.Instance.ArenaBounds : new Rect(-5f, -6f, 14f, 12f);

            float dur = isCorona ? 1.10f : 0.92f;
            float elapsed = 0f;
            int emitted = 0;

            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                // Smooth figure-loop: leaves origin along fwd, curves wide along right, returns cleanly to origin!
                float theta = t * Mathf.PI * 2f;
                float along = (1f - Mathf.Cos(theta)) * 0.5f * loopRadius;
                float lateral = Mathf.Sin(theta) * (loopRadius * 0.42f);
                Vector2 pos = origin + fwd * along + right * lateral;
                pos.x = Mathf.Clamp(pos.x, bounds.xMin + 0.25f, bounds.xMax - 0.25f);
                pos.y = Mathf.Clamp(pos.y, bounds.yMin + 0.25f, bounds.yMax - 0.25f);

                go.transform.position = new Vector3(pos.x, pos.y, -0.22f);
                go.transform.Rotate(0f, 0f, (isCorona ? 720f : 480f) * Time.deltaTime);

                // Emit discrete ripples along the curved orbit
                int targetEmits = Mathf.FloorToInt(t * (pulseCount + 0.5f));
                if (targetEmits > emitted && emitted < pulseCount)
                {
                    emitted++;
                    if (WaveManager.Instance != null)
                    {
                        var w = WavePayload.CreatePrismSecondary(pos, isCorona ? 2.15f : 1.45f, 1);
                        w.maxRadius = isCorona ? 2.15f : 1.45f;
                        w.speed = isCorona ? 7.8f : 6.2f;
                        w.powerMultiplier = power;
                        w.flags |= WaveTag.MicroWave;
                        if (isCorona) w.flags |= WaveTag.ArmorPiercing;
                        w.color = isCorona ? new Color(1.55f, 0.85f, 0.20f, 1f) : new Color(0.36f, 1.25f, 1.05f, 1f);
                        WaveManager.Instance.EnqueueExternalWave(w);
                    }
                    if (PixelParticlePool.Instance != null)
                        PixelParticlePool.Instance.EmitBurst(pos, sr.color, isCorona ? 6 : 3, 1.2f, 3.4f, 0.22f, 0.45f);
                    if (isLeadBlade && AudioSynthManager.Instance != null)
                        AudioSynthManager.Instance.PlayUiClick();
                }

                yield return null;
            }

            // Artifact ★【双星日冕轮】 finale: all 3 blades converge at origin for a Solar Eclipse Corona Blast!
            if (isCorona && isLeadBlade && WaveManager.Instance != null)
            {
                var eclipse = WavePayload.CreateSingularityBlast(origin);
                eclipse.maxRadius = 4.6f;
                eclipse.speed = 9.2f;
                eclipse.powerMultiplier = power * 3.2f;
                eclipse.flags |= WaveTag.ArmorPiercing | WaveTag.DualWavefront;
                eclipse.color = new Color(1.65f, 1.08f, 0.24f, 1f);
                WaveManager.Instance.EnqueueExternalWave(eclipse);
                if (PixelParticlePool.Instance != null)
                    PixelParticlePool.Instance.EmitBurst(origin, new Color(1.6f, 1.0f, 0.22f, 1f), 26, 2.5f, 8.0f, 0.45f, 0.85f, useCross: true);
                if (AudioSynthManager.Instance != null)
                    AudioSynthManager.Instance.PlaySingularityDetonate();
                if (JuiceController.Instance != null)
                    JuiceController.Instance.TriggerShake(0.28f);
                if (FloatingTextPool.Instance != null)
                    FloatingTextPool.Instance.SpawnText(origin + Vector2.up * 0.65f, "SOLAR CORONA ECLIPSE!", new Color(1f, 0.84f, 0.24f, 1f), 1.32f, isHero: true);
            }

            Destroy(go);
            ActiveEffectsCount = Mathf.Max(0, ActiveEffectsCount - 1);
        }

        private static float DistPointToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + ab * t);
        }
    }
}

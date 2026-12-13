using System.Collections.Generic;
using UnityEngine;

namespace ResonanceStorm
{
    /// <summary>
    /// Manages the pooled wave instances (MaxActiveWaves = 60),
    /// node collisions, wall bounces, and constructive interference detection.
    /// </summary>
    public class WaveManager : MonoBehaviour
    {
        public static WaveManager Instance { get; private set; }

        public const int MaxActiveWaves = 60;

        /// <summary>Playable world-space arena bounds (leaves top band for HUD).</summary>
        public Rect ArenaBounds = new Rect(-11.8f, -6.2f, 23.6f, 11.1f);

        public int ActiveWaveCount => _activeWaves.Count;

        private readonly WaveInstance[] _pool = new WaveInstance[MaxActiveWaves];
        private readonly List<WaveInstance> _activeWaves = new List<WaveInstance>(MaxActiveWaves);
        private readonly List<WavePayload> _pendingSpawns = new List<WavePayload>(16);
        private readonly Dictionary<ulong, float> _interferenceCooldowns = new Dictionary<ulong, float>(64);
        private readonly List<ulong> _expiredPairs = new List<ulong>(32);

        private int _nextWaveId = 1;

        private void Awake()
        {
            Instance = this;
            PixelAssetFactory.EnsureInitialized();
            InitPool();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void InitPool()
        {
            for (int i = 0; i < MaxActiveWaves; i++)
            {
                var go = new GameObject($"Wave_{i}");
                go.transform.SetParent(transform, false);
                _pool[i] = go.AddComponent<WaveInstance>();
            }
        }

        public WaveInstance SpawnWave(WavePayload payload)
        {
            // v5.1 Endless Entropy I (Round 21+): Wave recursion split depth cap -1 (drop depth >= 2)
            if (GameManager.Instance != null && GameManager.Instance.Round >= 21 && payload.recursionDepth >= 2)
                return null;

            WaveInstance slot = FindFreeSlot();
            if (slot == null)
            {
                // Recycle oldest secondary wave to keep 60 FPS cap cleanly
                for (int i = 0; i < _activeWaves.Count; i++)
                {
                    if ((_activeWaves[i].payload.flags & WaveTag.Secondary) != 0)
                    {
                        slot = _activeWaves[i];
                        slot.ForceClear();
                        _activeWaves.RemoveAt(i);
                        break;
                    }
                }
                if (slot == null && _activeWaves.Count > 0)
                {
                    slot = _activeWaves[0];
                    slot.ForceClear();
                    _activeWaves.RemoveAt(0);
                }
            }

            if (slot == null) return null;

            slot.Activate(_nextWaveId++, payload);
            _activeWaves.Add(slot);

            // Trigger wave shake (primary = crisp kick; secondary/bounce/split = escalating chain shake)
            if (JuiceController.Instance != null)
            {
                if ((payload.flags & WaveTag.Secondary) != 0)
                    JuiceController.Instance.TriggerChainShake(0.035f);
                else
                    JuiceController.Instance.TriggerWaveShake(0.09f);
            }

            // Notify mods (EchoChamber, SuperconductWeave, etc.) so they can modify payload
            GameEvents.RaiseWaveSpawned(slot);
            return slot;
        }

        /// <summary>Counts how many active waves have wavefronts passing within the 0.15s convergence window of a point.</summary>
        public int CountWavesNearPoint(Vector2 pos, float windowDistance = 0.95f)
        {
            int count = 0;
            for (int i = 0; i < _activeWaves.Count; i++)
            {
                var w = _activeWaves[i];
                if (w == null || !w.IsActive) continue;
                float dist = Vector2.Distance(pos, w.payload.origin);
                if (Mathf.Abs(dist - w.payload.currentRadius) <= w.payload.hitThickness + windowDistance)
                    count++;
            }
            return count;
        }

        public void ClearAllWaves()
        {
            for (int i = 0; i < _activeWaves.Count; i++)
                _activeWaves[i].ForceClear();
            _activeWaves.Clear();
            _pendingSpawns.Clear();
            _interferenceCooldowns.Clear();
        }

        /// <summary>Consumable 【相位折叠】: resets every currently active wave back to initial radius.</summary>
        public int FoldAllActiveWaves()
        {
            int folded = 0;
            _interferenceCooldowns.Clear();
            for (int i = 0; i < _activeWaves.Count; i++)
            {
                if (_activeWaves[i] != null && _activeWaves[i].IsActive)
                {
                    _activeWaves[i].ResetForPhaseFold();
                    folded++;
                }
            }
            return folded;
        }

        /// <summary>Farming Full-Clear 【真空塌缩】: implodes all remaining active waves toward arena center.</summary>
        public void VacuumCollapseAllWaves(Vector2 center)
        {
            for (int i = 0; i < _activeWaves.Count; i++)
            {
                var w = _activeWaves[i];
                if (w != null && w.IsActive)
                {
                    if (PixelParticlePool.Instance != null)
                        PixelParticlePool.Instance.EmitImplosion(center, w.payload.color, 8, Mathf.Max(1.8f, Vector2.Distance(center, w.payload.origin)), 0.35f, 0.32f);
                    w.ForceClear();
                }
            }
            _activeWaves.Clear();
            _pendingSpawns.Clear();
            _interferenceCooldowns.Clear();

            if (PixelParticlePool.Instance != null)
                PixelParticlePool.Instance.EmitBurst(center, new Color(1.45f, 0.90f, 0.25f, 1f), 28, 2.8f, 9.5f, 0.65f, 1.05f, useCross: true, zPop: 4.5f);
            if (WeaveGridRenderer.Instance != null)
                WeaveGridRenderer.Instance.ApplyPointImpulse(center, 6.5f, -5.5f, new Color(1.4f, 0.90f, 0.28f, 1f));
        }

        private WaveInstance FindFreeSlot()
        {
            for (int i = 0; i < MaxActiveWaves; i++)
            {
                if (!_pool[i].IsActive) return _pool[i];
            }
            return null;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // 1. Advance all active waves
            for (int i = _activeWaves.Count - 1; i >= 0; i--)
            {
                var wave = _activeWaves[i];
                if (!wave.IsActive || !wave.Step(dt))
                {
                    _activeWaves.RemoveAt(i);
                    continue;
                }

                CheckWallBounces(wave);

                // Act 1 Boss 【偏转核心】: rotating 90° deflector plates block and deflect waves!
                if (BossReactorController.Instance != null &&
                    BossReactorController.Instance.IsPointBlockedByDeflector(wave.payload.origin, wave.payload.currentRadius))
                {
                    Vector2 rimPos = BossReactorController.Instance.Center2D +
                        (wave.payload.origin - BossReactorController.Instance.Center2D).normalized * BossReactorController.Instance.DeflectorRadius;
                    if (PixelParticlePool.Instance != null)
                        PixelParticlePool.Instance.EmitBurst(rimPos, new Color(0.32f, 1.35f, 1.45f, 1f), 6, 1.5f, 4.0f, 0.25f, 0.45f);
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(rimPos + Vector2.up * 0.25f, "DEFLECTED", new Color(0.35f, 0.96f, 1f, 1f), 0.78f);
                    wave.ConsumeEarly();
                    _activeWaves.RemoveAt(i);
                }
            }

            // 2. Check wave vs node hits
            var nodes = BoardSpawner.ActiveNodes;
            for (int w = 0; w < _activeWaves.Count; w++)
            {
                var wave = _activeWaves[w];
                if (!wave.IsActive) continue;

                for (int n = nodes.Count - 1; n >= 0; n--)
                {
                    var node = nodes[n];
                    if (node == null || !node.IsAlive) continue;
                    if (wave.HasHitNode(node.NodeId)) continue;

                    bool isSquare = (wave.payload.flags & WaveTag.SquareWave) != 0;
                    float dist = isSquare
                        ? Mathf.Max(Mathf.Abs(node.Position2D.x - wave.payload.origin.x), Mathf.Abs(node.Position2D.y - wave.payload.origin.y))
                        : Vector2.Distance(wave.payload.origin, node.Position2D);
                    if (Mathf.Abs(dist - wave.payload.currentRadius) <= wave.payload.hitThickness)
                    {
                        wave.MarkNodeHit(node.NodeId);
                        GameEvents.RaiseNodeHit(node, wave);
                        node.OnHitByWave(wave);
                        if (!wave.IsActive) break; // Consumed by Singularity
                    }
                }
            }

            // 3. Check pairwise constructive interference
            CheckConstructiveInterference();

            // 4. Flush pending spawned waves (from bounces / interference / mods)
            if (_pendingSpawns.Count > 0)
            {
                for (int i = 0; i < _pendingSpawns.Count; i++)
                    SpawnWave(_pendingSpawns[i]);
                _pendingSpawns.Clear();
            }

            // 5. Cleanup expired interference pair cooldowns
            if (_interferenceCooldowns.Count > 0)
            {
                float now = Time.time;
                _expiredPairs.Clear();
                foreach (var kv in _interferenceCooldowns)
                {
                    if (now >= kv.Value) _expiredPairs.Add(kv.Key);
                }
                for (int i = 0; i < _expiredPairs.Count; i++)
                    _interferenceCooldowns.Remove(_expiredPairs[i]);
            }
        }

        private void CheckWallBounces(WaveInstance wave)
        {
            if (wave.payload.remainingBounces <= 0) return;
            if (GameManager.Instance != null &&
                (GameManager.Instance.ActiveBossAnomaly == BossAnomalyType.InsulatingBoundary ||
                 GameManager.Instance.ActiveBossArchetype == BossArchetype.InsulatedSingularity))
                return;

            Vector2 o = wave.payload.origin;
            float r = wave.payload.currentRadius;

            // Left wall
            if (!wave.HasBouncedEdge(0) && o.x - r <= ArenaBounds.xMin)
            {
                wave.MarkBouncedEdge(0);
                EnqueueBounce(wave, new Vector2(ArenaBounds.xMin + 0.05f, Mathf.Clamp(o.y, ArenaBounds.yMin, ArenaBounds.yMax)));
            }
            // Right wall
            if (!wave.HasBouncedEdge(1) && o.x + r >= ArenaBounds.xMax)
            {
                wave.MarkBouncedEdge(1);
                EnqueueBounce(wave, new Vector2(ArenaBounds.xMax - 0.05f, Mathf.Clamp(o.y, ArenaBounds.yMin, ArenaBounds.yMax)));
            }
            // Bottom wall
            if (!wave.HasBouncedEdge(2) && o.y - r <= ArenaBounds.yMin)
            {
                wave.MarkBouncedEdge(2);
                EnqueueBounce(wave, new Vector2(Mathf.Clamp(o.x, ArenaBounds.xMin, ArenaBounds.xMax), ArenaBounds.yMin + 0.05f));
            }
            // Top wall
            if (!wave.HasBouncedEdge(3) && o.y + r >= ArenaBounds.yMax)
            {
                wave.MarkBouncedEdge(3);
                EnqueueBounce(wave, new Vector2(Mathf.Clamp(o.x, ArenaBounds.xMin, ArenaBounds.xMax), ArenaBounds.yMax - 0.05f));
            }
        }

        private void EnqueueBounce(WaveInstance parent, Vector2 contactPoint)
        {
            var reflected = parent.payload;
            reflected.origin = contactPoint;
            reflected.currentRadius = 0.12f;
            reflected.maxRadius = Mathf.Max(1.6f, parent.payload.maxRadius * 0.80f);
            reflected.remainingBounces = parent.payload.remainingBounces - 1;
            reflected.flags |= WaveTag.Secondary;
            reflected.recursionDepth = parent.payload.recursionDepth + 1;
            reflected.color = new Color(0.55f, 1.15f, 1.45f, 1f);
            _pendingSpawns.Add(reflected);

            if (PixelParticlePool.Instance != null)
                PixelParticlePool.Instance.EmitBurst(contactPoint, reflected.color, 6, 1.2f, 3.8f, 0.3f, 0.55f);
        }

        private void CheckConstructiveInterference()
        {
            int count = _activeWaves.Count;
            if (count < 2) return;

            float now = Time.time;
            for (int i = 0; i < count; i++)
            {
                var a = _activeWaves[i];
                if (!a.IsActive) continue;

                for (int j = i + 1; j < count; j++)
                {
                    var b = _activeWaves[j];
                    if (!b.IsActive) continue;

                    // Prevent runaway infinite shockwave chains
                    int maxDepth = Mathf.Max(a.payload.recursionDepth, b.payload.recursionDepth);
                    if (maxDepth >= 2) continue;

                    ulong pairKey = MakePairKey(a.WaveId, b.WaveId);
                    if (_interferenceCooldowns.ContainsKey(pairKey)) continue;

                    Vector2 p1 = a.payload.origin;
                    Vector2 p2 = b.payload.origin;
                    float r1 = a.payload.currentRadius;
                    float r2 = b.payload.currentRadius;
                    float d = Vector2.Distance(p1, p2);

                    if (d <= 0.15f || d > r1 + r2 || d < Mathf.Abs(r1 - r2)) continue;

                    // Circle-circle intersection
                    float distA = (r1 * r1 - r2 * r2 + d * d) / (2f * d);
                    float hSq = Mathf.Max(0f, r1 * r1 - distA * distA);
                    float h = Mathf.Sqrt(hSq);
                    Vector2 dir = (p2 - p1) / d;
                    Vector2 mid = p1 + dir * distA;
                    Vector2 perp = new Vector2(-dir.y, dir.x);

                    Vector2 i1 = mid + perp * h;
                    Vector2 i2 = mid - perp * h;
                    Vector2 hitPoint = ArenaBounds.Contains(i1) ? i1 : (ArenaBounds.Contains(i2) ? i2 : mid);

                    _interferenceCooldowns[pairKey] = now + 0.40f;
                    TriggerInterference(hitPoint, a, b, maxDepth);
                }
            }
        }

        private void TriggerInterference(Vector2 point, WaveInstance a, WaveInstance b, int maxDepth)
        {
            Color gold = new Color(1.45f, 1.15f, 0.25f, 1f);
            bool isTitleDemo = GameManager.Instance != null && GameManager.Instance.Phase == GamePhase.Title;

            if (PixelParticlePool.Instance != null)
                PixelParticlePool.Instance.EmitBurst(point, gold, isTitleDemo ? 10 : 14, 2.2f, 6.8f, 0.48f, 0.85f, useCross: true, zPop: 3.4f);

            if (WeaveGridRenderer.Instance != null)
                WeaveGridRenderer.Instance.ApplyPointImpulse(point, 2.6f, 2.8f, gold);

            // Spawn small golden secondary shockwave even on title screen for live demo flair
            _pendingSpawns.Add(WavePayload.CreateResonanceShock(point, maxDepth + 1));

            if (isTitleDemo) return;

            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlayInterference();

            if (JuiceController.Instance != null)
            {
                JuiceController.Instance.TriggerHitstop(0.035f);
                JuiceController.Instance.TriggerChainShake(0.11f);
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.RecordActionFocalPoint(point);
                GameManager.Instance.AddMultiplier(1f);
            }

            if (FloatingTextPool.Instance != null)
                FloatingTextPool.Instance.SpawnText(point + Vector2.up * 0.25f, "RESONANCE! +1x", new Color(1f, 0.86f, 0.22f, 1f), 1.15f);

            // Fire event for mods (e.g., HarmonicSplit)
            GameEvents.RaiseWaveIntersect(point, a, b);
        }

        public void EnqueueExternalWave(WavePayload payload)
        {
            _pendingSpawns.Add(payload);
        }

        private static ulong MakePairKey(int idA, int idB)
        {
            uint min = (uint)Mathf.Min(idA, idB);
            uint max = (uint)Mathf.Max(idA, idB);
            return ((ulong)min << 32) | max;
        }
    }
}

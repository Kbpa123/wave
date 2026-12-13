using System.Collections.Generic;
using UnityEngine;

namespace ResonanceStorm
{
    /// <summary>
    /// Spawns energy nodes inside the camera safe zone with minimum-distance overlap prevention.
    /// </summary>
    public class BoardSpawner : MonoBehaviour
    {
        public static BoardSpawner Instance { get; private set; }
        public static readonly List<NodeController> ActiveNodes = new List<NodeController>(64);

        public float minNodeSpacing = 1.65f;
        private int _nextNodeId = 1;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                ActiveNodes.Clear();
                Instance = null;
            }
        }

        public static void UnregisterNode(NodeController node)
        {
            ActiveNodes.Remove(node);
        }

        public void ClearBoard()
        {
            for (int i = ActiveNodes.Count - 1; i >= 0; i--)
            {
                if (ActiveNodes[i] != null)
                    Destroy(ActiveNodes[i].gameObject);
            }
            ActiveNodes.Clear();
        }

        public void SpawnRoundBoard(int round)
        {
            ClearBoard();

            Rect bounds = WaveManager.Instance != null
                ? WaveManager.Instance.ArenaBounds
                : new Rect(-11.2f, -5.8f, 22.4f, 10.4f);

            // Pad slightly inside arena walls so nodes never hug the border
            Rect safe = new Rect(bounds.x + 1.1f, bounds.y + 0.9f, bounds.width - 2.2f, bounds.height - 1.8f);

            // Humble, grounded Act 1 progression (R1 = simple small chains, R2 = first Black Hole, R3+ = full mechanics!)
            bool isElite = GameManager.Instance != null && GameManager.Instance.IsEliteRound;
            bool isBoss = GameManager.Instance != null && GameManager.Instance.IsBossRound;

            // Wider node spacing in R1~R2 so random clicks don't accidentally snowball the entire board!
            minNodeSpacing = round <= 2 ? 2.15f : (round <= 4 ? 1.85f : 1.65f);

            int baseTotal = round == 1 ? 12 : (round == 2 ? 15 : Mathf.Clamp(13 + round * 2 + MetaUpgradeManager.ExtraPrismCount, 16, 34));
            int totalCount = isElite ? Mathf.Clamp(Mathf.RoundToInt(baseTotal * 1.25f), 19, 38) : baseTotal;
            int prismCount = (round == 1 ? 1 : (round == 2 ? 2 : Mathf.Clamp(1 + round / 2, 2, 7))) + MetaUpgradeManager.ExtraPrismCount;
            int ampCount = round <= 2 ? 1 : Mathf.Clamp(1 + round / 3, 1, 4);
            int singularityCount = round == 1 ? 0 : (isElite ? Mathf.Clamp(2 + (round / 7), 2, 3) : (round <= 3 ? 1 : Mathf.Clamp(1 + (round / 4), 1, 3)));
            int aegisCount = round <= 2 ? 0 : Mathf.Clamp(round / 3, 1, 3);
            int vaultCount = round < 3 ? 0 : (round < 5 ? 1 : (round < 8 ? 2 : 3)); // Act 2+: 2~3 Leech Cores!

            // Balanced Act 2+ hazards (punishes sloppy clicks without shutting down strong builds!)
            int mineCount = (round >= 5 && !isBoss) ? Mathf.Clamp(1 + (round - 5) / 6, 1, 2) : 0;
            int nullifierCount = (round >= 5 && !isBoss) ? Mathf.Clamp(1 + (round - 5) / 5, 1, 2) : 0;
            int parasiteCount = (round >= 6) ? Mathf.Clamp(1 + (round - 6) / 6, 1, 2) : 0;

            // Schrödinger's Dual-State Box only starts appearing from Act 2 (R5+)
            int schrodingerCount = (round >= 5 && !isBoss && Random.value < 0.25f) ? Random.Range(1, 3) : 0;

            // Starter Protocol: Singularity Collapse grants +1 extra Black Hole every round
            if (GameManager.Instance != null && GameManager.Instance.ActiveProtocol == StarterProtocolType.SingularityCollapse)
                singularityCount += 1;

            var typesToSpawn = new List<NodeType>(totalCount + schrodingerCount + nullifierCount + parasiteCount + mineCount);
            for (int i = 0; i < singularityCount; i++) typesToSpawn.Add(NodeType.Singularity);
            for (int i = 0; i < parasiteCount; i++) typesToSpawn.Add(NodeType.EntropyParasite);
            for (int i = 0; i < nullifierCount; i++) typesToSpawn.Add(NodeType.Nullifier);
            for (int i = 0; i < mineCount; i++) typesToSpawn.Add(NodeType.VolatileMine);
            for (int i = 0; i < schrodingerCount; i++) typesToSpawn.Add(NodeType.SchrodingerBox);
            for (int i = 0; i < vaultCount; i++) typesToSpawn.Add(NodeType.HarmonicVault);
            for (int i = 0; i < aegisCount; i++) typesToSpawn.Add(NodeType.AegisCore);
            for (int i = 0; i < prismCount; i++) typesToSpawn.Add(NodeType.Prism);
            for (int i = 0; i < ampCount; i++) typesToSpawn.Add(NodeType.Amplifier);
            while (typesToSpawn.Count < totalCount) typesToSpawn.Add(NodeType.Normal);

            Vector2 bossCenter = bounds.center;
            float bossClearance = isBoss ? 2.65f : 0f;

            // Act 2+ (Round >= 5, non-Boss): Wider Void Chasms — push 3~4 islands further apart!
            bool useVoidIslands = round >= 5 && !isBoss;
            Vector2[] islandCenters = null;
            if (useVoidIslands)
            {
                int islandCount = Random.Range(3, 5);
                islandCenters = new Vector2[islandCount];
                for (int k = 0; k < islandCount; k++)
                {
                    float ang = (k / (float)islandCount) * Mathf.PI * 2f + Random.Range(-0.20f, 0.20f);
                    islandCenters[k] = bounds.center + new Vector2(Mathf.Cos(ang) * (bounds.width * 0.36f), Mathf.Sin(ang) * (bounds.height * 0.34f));
                }
            }

            var placedPositions = new List<Vector2>(typesToSpawn.Count);
            int thresholdShieldBudget = round >= 5 ? Mathf.Clamp(2 + (round - 5) / 3, 2, 5) : 0;
            float shieldReqPow = round >= 17 ? 6.5f : (round >= 13 ? 4.5f : (round >= 9 ? 3.2f : 2.2f));
            float shieldReqMult = round >= 17 ? 120f : (round >= 13 ? 60f : (round >= 9 ? 30f : 15f));
            for (int i = 0; i < typesToSpawn.Count; i++)
            {
                Vector2 pos;
                bool found = useVoidIslands
                    ? TryFindIslandPosition(safe, islandCenters[i % islandCenters.Length], 2.20f, placedPositions, out pos)
                    : TryFindValidPosition(safe, placedPositions, bossCenter, bossClearance, out pos);

                if (!found && useVoidIslands)
                    found = TryFindValidPosition(safe, placedPositions, bossCenter, bossClearance, out pos);

                if (found)
                {
                    placedPositions.Add(pos);
                    NodeController ctrl = CreateNodeReturn(typesToSpawn[i], pos);

                    // Attach lethal Act 2~5 Threshold Shields (swallows weak waves on contact!)
                    if (thresholdShieldBudget > 0 && ctrl != null &&
                        (typesToSpawn[i] == NodeType.Prism || typesToSpawn[i] == NodeType.Amplifier || typesToSpawn[i] == NodeType.Singularity))
                    {
                        ctrl.ApplyThresholdShield(minPower: shieldReqPow, minMult: shieldReqMult);
                        thresholdShieldBudget--;
                    }
                }
            }
        }

        /// <summary>Boss Round anti-dry-board mechanic: spawns a fresh escort wave around the Boss (preserving current MULT!).</summary>
        public void SpawnBossEscortWave(int round)
        {
            Rect bounds = WaveManager.Instance != null
                ? WaveManager.Instance.ArenaBounds
                : new Rect(-11.2f, -5.8f, 22.4f, 10.4f);
            Rect safe = new Rect(bounds.x + 1.1f, bounds.y + 0.9f, bounds.width - 2.2f, bounds.height - 1.8f);
            Vector2 bossCenter = bounds.center;

            int count = Mathf.Clamp(10 + round, 11, 18);
            var types = new List<NodeType>(count);
            types.Add(NodeType.Singularity);
            for (int i = 0; i < 3; i++) types.Add(NodeType.Prism);
            for (int i = 0; i < 2; i++) types.Add(NodeType.Amplifier);
            while (types.Count < count) types.Add(NodeType.Normal);

            var placed = new List<Vector2>(count);
            for (int i = 0; i < types.Count; i++)
            {
                if (TryFindValidPosition(safe, placed, bossCenter, 2.75f, out Vector2 pos))
                {
                    placed.Add(pos);
                    CreateNode(types[i], pos);
                    if (PixelParticlePool.Instance != null)
                        PixelParticlePool.Instance.EmitBurst(pos, new Color(0.45f, 0.95f, 1.35f, 1f), 5, 1.2f, 3.2f, 0.25f, 0.45f);
                }
            }
        }

        /// <summary>Consumable 【超频充能 (3$)】: Boss-round instant tactical pack (2 Prisms + 1 Amplifier + 4 motes).</summary>
        public void SpawnOverclockEscortPack()
        {
            Rect bounds = WaveManager.Instance != null
                ? WaveManager.Instance.ArenaBounds
                : new Rect(-11.2f, -5.8f, 22.4f, 10.4f);
            Rect safe = new Rect(bounds.x + 1.1f, bounds.y + 0.9f, bounds.width - 2.2f, bounds.height - 1.8f);
            Vector2 bossCenter = bounds.center;

            NodeType[] pack =
            {
                NodeType.Prism, NodeType.Prism,
                NodeType.Amplifier,
                NodeType.Normal, NodeType.Normal, NodeType.Normal, NodeType.Normal
            };

            var existing = new List<Vector2>(ActiveNodes.Count + pack.Length);
            for (int i = 0; i < ActiveNodes.Count; i++)
                if (ActiveNodes[i] != null && ActiveNodes[i].IsAlive)
                    existing.Add(ActiveNodes[i].Position2D);

            for (int i = 0; i < pack.Length; i++)
            {
                if (TryFindValidPosition(safe, existing, bossCenter, 2.75f, out Vector2 pos))
                {
                    existing.Add(pos);
                    CreateNode(pack[i], pos);
                    if (PixelParticlePool.Instance != null)
                        PixelParticlePool.Instance.EmitBurst(pos, new Color(0.32f, 1f, 0.72f, 1f), 6, 1.4f, 3.6f, 0.28f, 0.50f);
                }
            }
        }

        private bool TryFindValidPosition(Rect safe, List<Vector2> existing, Vector2 bossCenter, float bossClearance, out Vector2 result)
        {
            const int maxAttempts = 60;
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                Vector2 candidate = new Vector2(
                    Random.Range(safe.xMin, safe.xMax),
                    Random.Range(safe.yMin, safe.yMax)
                );

                if (bossClearance > 0.1f && Vector2.Distance(candidate, bossCenter) < bossClearance)
                    continue;

                bool valid = true;
                for (int i = 0; i < existing.Count; i++)
                {
                    if (Vector2.SqrMagnitude(existing[i] - candidate) < minNodeSpacing * minNodeSpacing)
                    {
                        valid = false;
                        break;
                    }
                }

                if (valid)
                {
                    result = candidate;
                    return true;
                }
            }

            result = Vector2.zero;
            return false;
        }

        public void SpawnCustomBoard(IReadOnlyList<(NodeType type, Vector2 pos)> layout)
        {
            ClearBoard();
            if (layout == null) return;
            for (int i = 0; i < layout.Count; i++)
                CreateNode(layout[i].type, layout[i].pos);
        }

        /// <summary>v4.0 Semi-turn-based beat: advances all Prisms & Amplifiers 15° clockwise along the radar orbit.</summary>
        public void AdvanceOrbitalBeat(float cwDegrees = 15f)
        {
            if (WaveManager.Instance == null) return;
            Rect bounds = WaveManager.Instance.ArenaBounds;
            Vector2 center = bounds.center;
            for (int i = 0; i < ActiveNodes.Count; i++)
            {
                var node = ActiveNodes[i];
                if (node != null && node.IsAlive)
                    node.AdvanceOrbitByDegrees(cwDegrees, center, bounds);
            }
        }

        /// <summary>Spawns a single dynamic node mid-round (e.g., Stardust Incubator Prism or Singularity Drop).</summary>
        public NodeController SpawnDynamicNode(NodeType type, Vector2 pos)
        {
            var go = new GameObject($"Node_{type}_{_nextNodeId}");
            go.transform.SetParent(transform, false);
            var ctrl = go.AddComponent<NodeController>();
            ctrl.Initialize(_nextNodeId++, type, pos);
            ActiveNodes.Add(ctrl);
            return ctrl;
        }

        /// <summary>Consumable 【空间洗牌】: randomly redistributes all surviving nodes inside the safe arena.</summary>
        public void ShuffleAliveNodePositions()
        {
            Rect bounds = WaveManager.Instance != null
                ? WaveManager.Instance.ArenaBounds
                : new Rect(-11.2f, -5.8f, 22.4f, 10.4f);
            Rect safe = new Rect(bounds.x + 1.1f, bounds.y + 0.9f, bounds.width - 2.2f, bounds.height - 1.8f);

            bool isBoss = GameManager.Instance != null && GameManager.Instance.IsBossRound;
            Vector2 bossCenter = bounds.center;
            float bossClearance = isBoss ? 2.65f : 0f;

            var placed = new List<Vector2>(ActiveNodes.Count);
            for (int i = 0; i < ActiveNodes.Count; i++)
            {
                var node = ActiveNodes[i];
                if (node == null || !node.IsAlive) continue;
                if (TryFindValidPosition(safe, placed, bossCenter, bossClearance, out Vector2 nextPos))
                {
                    placed.Add(nextPos);
                    node.transform.position = new Vector3(nextPos.x, nextPos.y, 0f);
                }
            }
        }

        private bool TryFindIslandPosition(Rect safe, Vector2 islandCenter, float islandRadius, List<Vector2> existing, out Vector2 result)
        {
            for (int attempt = 0; attempt < 45; attempt++)
            {
                Vector2 candidate = islandCenter + Random.insideUnitCircle * islandRadius;
                candidate.x = Mathf.Clamp(candidate.x, safe.xMin, safe.xMax);
                candidate.y = Mathf.Clamp(candidate.y, safe.yMin, safe.yMax);

                bool valid = true;
                for (int i = 0; i < existing.Count; i++)
                {
                    if (Vector2.SqrMagnitude(existing[i] - candidate) < (minNodeSpacing * 0.85f) * (minNodeSpacing * 0.85f))
                    {
                        valid = false;
                        break;
                    }
                }
                if (valid)
                {
                    result = candidate;
                    return true;
                }
            }
            result = Vector2.zero;
            return false;
        }

        private NodeController CreateNodeReturn(NodeType type, Vector2 pos)
        {
            var go = new GameObject($"Node_{type}_{_nextNodeId}");
            go.transform.SetParent(transform, false);
            var ctrl = go.AddComponent<NodeController>();
            ctrl.Initialize(_nextNodeId++, type, pos);
            ActiveNodes.Add(ctrl);
            return ctrl;
        }

        private void CreateNode(NodeType type, Vector2 pos) => CreateNodeReturn(type, pos);
    }
}

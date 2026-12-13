using System.Collections.Generic;
using UnityEngine;

namespace ResonanceStorm
{
    // =========================================================================
    // 初始主武器 #0：基准脉冲 (BASE) — 前期很弱，满级进化【太初创世震荡波】极强！
    // =========================================================================

    /// <summary>0. 基准脉冲 (BASE, 4$) [初始主武器]: 前期朴素偏弱，升满 Lv.10 与全息共振腔合成最强神器</summary>
    public class BasePulseMod : WaveModBase
    {
        public override string Id => "base_pulse";
        public override string DisplayName => "基准脉冲";
        public override string ShortTag => "BASE";
        public override int Cost => 4;
        public override Color AccentColor => new Color(0.42f, 0.88f, 1f, 1f);
        public override bool IsMainWeapon => true;
        public override string Description => $"[主武] {(3.0f + (Tier - 1) * 0.22f):0.0}u 圆波 · {(0.85f + (Tier - 1) * 0.18f):0.00}x\n前期较弱 · 满级神器质变";
        public override string RecipeHint => "合成:+全息共振腔";
    }

    // =========================================================================
    // 流派 A：微观爆破流（微型波 × 印钞机）
    // =========================================================================

    /// <summary>1. 普朗克剪刀 (SHRD, 4$)</summary>
    public class PlanckShearMod : WaveModBase
    {
        public override string Id => "planck_shear";
        public override string DisplayName => "普朗克剪刀";
        public override string ShortTag => "SHRD";
        public override int Cost => 4;
        public override Color AccentColor => new Color(0.32f, 1f, 0.62f, 1f);
        public override string Description => $"小波消散 {(1.6f + (Tier - 1) * 0.28f):0.0}x 爆裂 +{(Tier >= 6 ? 2 : 1)}$";
        public override string RecipeHint => "合成:+高频碎波器";

        private readonly List<NodeController> _scratch = new List<NodeController>(16);
        private int _coinsEarnedThisRound;

        public override void Attach()
        {
            _coinsEarnedThisRound = 0;
            GameEvents.OnRoundStarted += HandleRoundStarted;
            GameEvents.OnWaveFaded += HandleWaveFaded;
        }

        public override void Detach()
        {
            GameEvents.OnRoundStarted -= HandleRoundStarted;
            GameEvents.OnWaveFaded -= HandleWaveFaded;
        }

        private void HandleRoundStarted(int r) => _coinsEarnedThisRound = 0;

        private void HandleWaveFaded(WaveInstance wave)
        {
            bool isMicro = wave.payload.maxRadius <= 2.40f || (wave.payload.flags & WaveTag.MicroWave) != 0;
            if (!isMicro) return;

            float blastMult = 1.6f + (Tier - 1) * 0.28f;
            int coinStep = Tier >= 6 ? 2 : 1;
            int roundCap = 3 + Tier / 2; // Tight economy cap: 3$ at Lv.1 -> 8$ at Lv.10
            int coinBonus = Mathf.Max(0, Mathf.Min(coinStep, roundCap - _coinsEarnedThisRound));

            TriggerShearBlast(Id, AccentColor, wave.payload.origin, blastMult, coinBonus, ref _coinsEarnedThisRound, _scratch);
        }

        internal static void TriggerShearBlast(
            string modId, Color col, Vector2 origin, float blastMult, int coinBonus,
            ref int roundCounter, List<NodeController> scratch)
        {
            GameEvents.RaiseModTriggeredAt(modId, origin, col);
            if (PixelParticlePool.Instance != null)
                PixelParticlePool.Instance.EmitBurst(origin, col * 1.3f, 12, 2f, 5.5f, 0.42f, 0.75f, useCross: true);
            if (WeaveGridRenderer.Instance != null)
                WeaveGridRenderer.Instance.ApplyPointImpulse(origin, 2.2f, 2.8f, col);

            if (coinBonus > 0)
            {
                roundCounter += coinBonus;
                if (GameManager.Instance != null) GameManager.Instance.AddCoins(coinBonus);
                if (EnergyShardPool.Instance != null)
                    EnergyShardPool.Instance.EmitShards(origin, new Color(1f, 0.86f, 0.22f, 1f), 3, toCoins: true);
                if (FloatingTextPool.Instance != null)
                    FloatingTextPool.Instance.SpawnText(origin + Vector2.up * 0.2f, $"PLANCK +{coinBonus}$", col, 0.90f);
            }

            scratch.Clear();
            var nodes = BoardSpawner.ActiveNodes;
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i] != null && nodes[i].IsAlive && Vector2.Distance(origin, nodes[i].Position2D) <= 1.75f)
                    scratch.Add(nodes[i]);
            }
            for (int i = 0; i < scratch.Count; i++)
            {
                if (scratch[i] != null && scratch[i].IsAlive)
                    scratch[i].ForceDetonate(blastMult);
            }
        }
    }

    /// <summary>2. 共振裂变 (SPLIT, 5$)</summary>
    public class HarmonicSplitMod : WaveModBase
    {
        public override string Id => "harmonic_split";
        public override string DisplayName => "共振裂变";
        public override string ShortTag => "SPLIT";
        public override int Cost => 5;
        public override Color AccentColor => new Color(1f, 0.84f, 0.24f, 1f);
        public override string Description => $"双波相交分裂 {Tier + 1} 道小波";
        public override string RecipeHint => "合成：+ 引力塌缩 → 链式奇点核心";

        public override void Attach() => GameEvents.OnWaveIntersect += HandleIntersect;
        public override void Detach() => GameEvents.OnWaveIntersect -= HandleIntersect;

        private void HandleIntersect(Vector2 point, WaveInstance a, WaveInstance b)
        {
            if (WaveManager.Instance == null) return;
            int depth = Mathf.Max(a.payload.recursionDepth, b.payload.recursionDepth);
            if (depth >= 2) return;

            int count = Tier + 1;
            GameEvents.RaiseModTriggeredAt(Id, point, AccentColor);
            for (int i = 0; i < count; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.42f;
                var micro = new WavePayload
                {
                    origin = point + offset,
                    currentRadius = 0.08f,
                    maxRadius = 2.15f,
                    speed = 8.4f,
                    powerMultiplier = 1.1f,
                    remainingBounces = 0,
                    flags = WaveTag.Secondary | WaveTag.SplitOnIntersect | WaveTag.MicroWave,
                    recursionDepth = depth + 1,
                    hitThickness = 0.34f,
                    color = new Color(1.35f, 0.92f, 0.25f, 1f)
                };
                WaveManager.Instance.EnqueueExternalWave(micro);
            }
        }
    }

    /// <summary>2. 高频碎波器 (FRAG, 5$) [形态改造]: 极短贴身短波 1.85u，3~6 连发但单波低穿透（怕阻尼盾与孤岛）</summary>
    public class HighFreqFragmenterMod : WaveModBase
    {
        public override string Id => "high_freq_frag";
        public override string DisplayName => "高频碎波器";
        public override string ShortTag => "FRAG";
        public override int Cost => 5;
        public override Color AccentColor => new Color(0.26f, 0.98f, 0.90f, 1f);
        public override bool IsMainWeapon => true;
        public override string Description => $"1.85u 极短 {3 + (Tier - 1) / 3} 连发\n单波 {(0.55f + (Tier - 1) * 0.12f):0.00}x 怕硬盾";
        public override string RecipeHint => "合成:+普朗克剪刀";

        public override void Attach() => GameEvents.OnWaveSpawned += HandleWaveSpawned;
        public override void Detach() => GameEvents.OnWaveSpawned -= HandleWaveSpawned;

        private void HandleWaveSpawned(WaveInstance wave)
        {
            if ((wave.payload.flags & WaveTag.MicroWave) == 0) return;
            // Low per-wave penetration: shredded by Threshold Shields unless player stacks high MULT!
            float microPower = 0.55f + (Tier - 1) * 0.12f;
            wave.payload.powerMultiplier = Mathf.Min(wave.payload.powerMultiplier, microPower);
            GameEvents.RaiseModTriggeredAt(Id, wave.payload.origin, AccentColor);
        }
    }

    /// <summary>3. 链式爆竹 (SPARK, 5$): 微型波引爆节点时 45%~99% 原地再炸出 1 道同规格微型波</summary>
    public class ChainCrackerMod : WaveModBase
    {
        public override string Id => "chain_cracker";
        public override string DisplayName => "链式爆竹";
        public override string ShortTag => "SPARK";
        public override int Cost => 5;
        public override Color AccentColor => new Color(1f, 0.62f, 0.22f, 1f);
        public override string Description => $"微波爆点 {Mathf.Min(100, 45 + (Tier - 1) * 6)}% 再炸微波";
    }

    // =========================================================================
    // 流派 B：蓄能激光流（全屏贯穿反射激光 / Boss 狙击手）
    // =========================================================================

    /// <summary>5. 相位激光炮 (BEAM, 5$) [形态改造]: 拖拽瞄准发射贯穿反射高能激光束</summary>
    public class PhaseLaserMod : WaveModBase
    {
        public override string Id => "phase_laser";
        public override string DisplayName => "相位激光炮";
        public override string ShortTag => "BEAM";
        public override int Cost => 5;
        public override Color AccentColor => new Color(0.28f, 0.96f, 1f, 1f);
        public override bool IsMainWeapon => true;
        public override string Description => $"拖拽 {(2.2f + (Tier - 1) * 0.55f):0.0}x 激光 · 反弹 {1 + Tier / 3} 次\n穿+反≥2 过载爆黑洞";
        public override string RecipeHint => "合成:+过载蓄能器";
    }

    /// <summary>6. 聚焦透镜 (FOCUS, 5$): 激光每次穿透/反射威力额外增加，直击 Boss 伤害 ×1.8</summary>
    public class FocusLensMod : WaveModBase
    {
        public override string Id => "focus_lens";
        public override string DisplayName => "聚焦透镜";
        public override string ShortTag => "FOCUS";
        public override int Cost => 5;
        public override Color AccentColor => new Color(0.55f, 0.85f, 1f, 1f);
        public override string Description => $"每次穿/反 +{(0.60f + (Tier - 1) * 0.35f):0.0}x\n直击 Boss ×1.8";
    }

    // =========================================================================
    // 流派 D 核心：相位干涉仪 (INTERF, 5$) [形态改造]
    // =========================================================================

    /// <summary>13. 相位干涉仪 (INTERF, 5$) [形态改造]: 单波无伤充能，双波干涉 3.5u 核爆 +3x 倍率</summary>
    public class PhaseInterferometerMod : WaveModBase
    {
        public override string Id => "phase_interferometer";
        public override string DisplayName => "相位干涉仪";
        public override string ShortTag => "INTERF";
        public override int Cost => 5;
        public override Color AccentColor => new Color(0.42f, 1f, 0.92f, 1f);
        public override string Description => $"单波无伤，干涉 3.5u\n{(2.8f + (Tier - 1) * 0.65f):0.0}x 威力 +3x 倍率";

        public override void Attach()
        {
            GameEvents.OnWaveSpawned += HandleWaveSpawned;
            GameEvents.OnWaveIntersect += HandleIntersect;
        }

        public override void Detach()
        {
            GameEvents.OnWaveSpawned -= HandleWaveSpawned;
            GameEvents.OnWaveIntersect -= HandleIntersect;
        }

        private void HandleWaveSpawned(WaveInstance wave)
        {
            if ((wave.payload.flags & WaveTag.ResonanceShock) != 0)
            {
                wave.payload.maxRadius = Mathf.Max(wave.payload.maxRadius, 3.5f);
                wave.payload.powerMultiplier = 2.8f + (Tier - 1) * 0.65f;
                wave.payload.color = new Color(1.55f, 1.25f, 0.25f, 1f);
            }
            else if ((wave.payload.flags & WaveTag.SingularityBlast) == 0)
            {
                wave.payload.flags |= WaveTag.NonDestructivePhase;
                wave.payload.color = new Color(0.32f, 0.82f, 1.15f, 0.72f);
            }
        }

        private void HandleIntersect(Vector2 point, WaveInstance a, WaveInstance b)
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RecordActionFocalPoint(point);
                GameManager.Instance.AddMultiplier(3f);
            }
            GameEvents.RaiseModTriggeredAt(Id, point, AccentColor);
        }
    }

    /// <summary>4. 资本过载 (CAPTL, 6$): 实时生效于节点得分与 Boss 激光伤害</summary>
    public class CapitalOverdriveMod : WaveModBase
    {
        public override string Id => "capital_overdrive";
        public override string DisplayName => "资本过载";
        public override string ShortTag => "CAPTL";
        public override int Cost => 6;
        public override Color AccentColor => new Color(1f, 0.86f, 0.24f, 1f);
        public override string Description => $"每持 10$ 伤害 ×{(1.08f + (Tier - 1) * 0.025f):0.00}";
    }

    // =========================================================================
    // 流派 B：弹幕干涉流（边界反弹 × 几何叠波）
    // =========================================================================

    /// <summary>5. 回声壁 (ECHO, 4$)</summary>
    public class EchoChamberMod : WaveModBase
    {
        public override string Id => "echo_chamber";
        public override string DisplayName => "回声壁";
        public override string ShortTag => "ECHO";
        public override int Cost => 4;
        public override Color AccentColor => new Color(0.32f, 0.88f, 1f, 1f);
        public override string Description => $"撞墙反弹 {1 + (Tier - 1) / 3} 层递归";
        public override string RecipeHint => "合成:+超导丝绸";

        public override void Attach() => GameEvents.OnWaveSpawned += HandleWaveSpawned;
        public override void Detach() => GameEvents.OnWaveSpawned -= HandleWaveSpawned;

        private void HandleWaveSpawned(WaveInstance wave)
        {
            if (GameManager.Instance != null &&
                (GameManager.Instance.ActiveBossAnomaly == BossAnomalyType.InsulatingBoundary ||
                 GameManager.Instance.ActiveBossArchetype == BossArchetype.InsulatedSingularity))
                return;
            int maxDepth = 1 + (Tier - 1) / 3;
            if (wave.payload.recursionDepth <= maxDepth)
            {
                wave.payload.remainingBounces += 1;
                GameEvents.RaiseModTriggeredAt(Id, wave.payload.origin, AccentColor);
            }
        }
    }

    /// <summary>15. 超导丝绸 (WEAV, 4$)</summary>
    public class SuperconductWeaveMod : WaveModBase
    {
        public override string Id => "superconduct_weave";
        public override string DisplayName => "超导丝绸";
        public override string ShortTag => "WEAV";
        public override int Cost => 4;
        public override Color AccentColor => new Color(0.35f, 0.78f, 1f, 1f);
        public override string Description => $"波幅 +{20 + (Tier - 1) * 8}% · 速度 +{10 + (Tier - 1) * 2}%";
        public override string RecipeHint => "合成:+回声壁";

        public override void Attach() => GameEvents.OnWaveSpawned += HandleWaveSpawned;
        public override void Detach() => GameEvents.OnWaveSpawned -= HandleWaveSpawned;

        private void HandleWaveSpawned(WaveInstance wave)
        {
            // Micro-waves from High-Freq Fragmenter only gain 25% of Weave's radius boost (keeps short-range identity!)
            float rawBonus = 0.20f + (Tier - 1) * 0.08f;
            float rMult = (wave.payload.flags & WaveTag.MicroWave) != 0 ? (1f + rawBonus * 0.25f) : (1f + rawBonus);
            float sMult = 1f + (0.10f + (Tier - 1) * 0.02f);
            wave.payload.maxRadius *= rMult;
            wave.payload.speed *= sMult;
            GameEvents.RaiseModTriggeredAt(Id, wave.payload.origin, AccentColor);
        }
    }

    /// <summary>7. 驻波放大器 (STAND, 5$)</summary>
    public class StandingWaveAmpMod : WaveModBase
    {
        public override string Id => "standing_wave";
        public override string DisplayName => "驻波放大器";
        public override string ShortTag => "STAND";
        public override int Cost => 5;
        public override Color AccentColor => new Color(0.32f, 0.96f, 1f, 1f);
        public override string Description => $"双波干涉倍率 +{(Tier == 1 ? 2 : (Tier == 2 ? 4 : 7))}x，波幅 +30%";

        public override void Attach()
        {
            GameEvents.OnWaveIntersect += HandleIntersect;
            GameEvents.OnWaveSpawned += HandleWaveSpawned;
        }

        public override void Detach()
        {
            GameEvents.OnWaveIntersect -= HandleIntersect;
            GameEvents.OnWaveSpawned -= HandleWaveSpawned;
        }

        private void HandleIntersect(Vector2 point, WaveInstance a, WaveInstance b)
        {
            float extra = Tier == 1 ? 2f : (Tier == 2 ? 4f : 7f);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RecordActionFocalPoint(point);
                GameManager.Instance.AddMultiplier(extra);
            }
            GameEvents.RaiseModTriggeredAt(Id, point, AccentColor);
        }

        private void HandleWaveSpawned(WaveInstance wave)
        {
            if ((wave.payload.flags & WaveTag.ResonanceShock) != 0)
                wave.payload.maxRadius *= 1.30f;
        }
    }

    /// <summary>8. 全息共振腔 (HOLO, 7$)</summary>
    public class HolographicCavityMod : WaveModBase
    {
        public override string Id => "holographic_cavity";
        public override string DisplayName => "全息共振腔";
        public override string ShortTag => "HOLO";
        public override int Cost => 7;
        public override Color AccentColor => new Color(0.65f, 0.48f, 1f, 1f);
        public override string Description => $"每 {Mathf.Max(4, 11 - (Tier - 1))} 次干涉 倍率×{(1.30f + (Tier - 1) * 0.04f):0.00}";
        public override string RecipeHint => "合成:+基准脉冲";

        private int _intersectCount;

        public override void Attach()
        {
            _intersectCount = 0;
            GameEvents.OnRoundStarted += HandleRound;
            GameEvents.OnWaveIntersect += HandleIntersect;
        }

        public override void Detach()
        {
            GameEvents.OnRoundStarted -= HandleRound;
            GameEvents.OnWaveIntersect -= HandleIntersect;
        }

        private void HandleRound(int r) => _intersectCount = 0;

        private void HandleIntersect(Vector2 point, WaveInstance a, WaveInstance b)
        {
            _intersectCount++;
            int threshold = Mathf.Max(6, 13 - (Tier - 1));
            if (_intersectCount >= threshold)
            {
                _intersectCount = 0;
                float mult = 1.16f + (Tier - 1) * 0.02f;
                GameEvents.RaiseModTriggeredAt(Id, point, AccentColor);
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.RecordActionFocalPoint(point);
                    GameManager.Instance.MultiplyMultiplier(mult);
                }
                if (FloatingTextPool.Instance != null)
                    FloatingTextPool.Instance.SpawnText(point + Vector2.up * 0.45f, $"HOLO ×{mult:0.00}!", AccentColor, 1.15f, isHero: true);
            }
        }
    }

    // =========================================================================
    // 流派 C：奇点内吸流（延迟蓄力黑洞 / 跨孤岛一锅端）
    // =========================================================================

    /// <summary>9. 奇点发生器 (IMPLD, 5$) [形态改造]: 1.2s 内吸重力漩涡，倒计时结束 3.5x 核爆</summary>
    public class GravityWellMod : WaveModBase
    {
        public override string Id => "gravity_well";
        public override string DisplayName => "奇点发生器";
        public override string ShortTag => "IMPLD";
        public override int Cost => 5;
        public override Color AccentColor => new Color(0.88f, 0.35f, 1f, 1f);
        public override bool IsMainWeapon => true;
        public override string Description => $"1.2s {(3.6f + (Tier - 1) * 0.35f):0.0}u 内吸漩涡\n结束 {(2.4f + (Tier - 1) * 0.25f):0.0}x 核爆";
        public override string RecipeHint => "合成:+链式奇点";
    }

    /// <summary>10. 事件视界 (HORZN, 5$)</summary>
    public class EventHorizonMod : WaveModBase
    {
        public override string Id => "event_horizon";
        public override string DisplayName => "事件视界";
        public override string ShortTag => "HORZN";
        public override int Cost => 5;
        public override Color AccentColor => new Color(0.95f, 0.30f, 0.98f, 1f);
        public override string Description => $"黑洞窗 {(0.55f + (Tier - 1) * 0.10f):0.0}s\n漩涡爆黑洞 ×{(2.0f + (Tier - 1) * 0.22f):0.0}";
    }

    /// <summary>11. 吸积盘共鸣 (ACCRT, 6$)</summary>
    public class AccretionResonanceMod : WaveModBase
    {
        public override string Id => "accretion_resonance";
        public override string DisplayName => "吸积盘共鸣";
        public override string ShortTag => "ACCRT";
        public override int Cost => 6;
        public override Color AccentColor => new Color(1f, 0.42f, 0.85f, 1f);
        public override string Description => $"每吸 1 节点 +{100 + (Tier - 1) * 55} 分\n并扩波 +20%";
    }

    /// <summary>12. 链式奇点 (CHAIN, 7$)</summary>
    public class ChainSingularityMod : WaveModBase
    {
        public override string Id => "chain_singularity";
        public override string DisplayName => "链式奇点";
        public override string ShortTag => "CHAIN";
        public override int Cost => 7;
        public override Color AccentColor => new Color(1f, 0.22f, 0.65f, 1f);
        public override string Description => $"黑洞连锁直爆 ×{(1.15f + (Tier - 1) * 0.09f):0.00}";
        public override string RecipeHint => "合成:+奇点发生器";
    }

    // =========================================================================
    // 流派 E：棱镜生态流（节点增殖 / 接力电网永动机）
    // =========================================================================

    /// <summary>17. 量子纠缠 (ENTGL, 6$)</summary>
    public class QuantumEntangleMod : WaveModBase
    {
        public override string Id => "quantum_entangle";
        public override string DisplayName => "量子纠缠";
        public override string ShortTag => "ENTGL";
        public override int Cost => 6;
        public override Color AccentColor => new Color(0.24f, 0.92f, 1f, 1f);
        public override string Description => $"棱镜 {Mathf.Min(90, 32 + (Tier - 1) * 6)}% 留影再爆";
        public override string RecipeHint => "合成:+星尘孵化器";
    }

    /// <summary>19. 光频倍增器 (OPTIC, 5$)</summary>
    public class OpticMultiplierMod : WaveModBase
    {
        public override string Id => "optic_multiplier";
        public override string DisplayName => "光频倍增器";
        public override string ShortTag => "OPTIC";
        public override int Cost => 5;
        public override Color AccentColor => new Color(0.35f, 1f, 0.92f, 1f);
        public override string Description => $"次生波 {Mathf.RoundToInt(82f + (Tier - 1) * 6.5f)}%\nLv.5+ 穿甲破盾";
    }

    /// <summary>18. 星尘孵化器 (SPAWN, 5$)</summary>
    public class StardustIncubatorMod : WaveModBase
    {
        public override string Id => "stardust_incubator";
        public override string DisplayName => "星尘孵化器";
        public override string ShortTag => "SPAWN";
        public override int Cost => 5;
        public override Color AccentColor => new Color(0.55f, 0.95f, 1f, 1f);
        public override string Description => $"白点 {Mathf.RoundToInt(20f + (Tier - 1) * 5.5f)}% 变棱镜";
        public override string RecipeHint => "合成:+量子纠缠";
    }

    /// <summary>20. 超新星折射 (NOVA, 7$)</summary>
    public class SupernovaRefractionMod : WaveModBase
    {
        public override string Id => "supernova_refraction";
        public override string DisplayName => "超新星折射";
        public override string ShortTag => "NOVA";
        public override int Cost => 7;
        public override Color AccentColor => new Color(0.45f, 0.80f, 1f, 1f);
        public override string Description => $"每道次生波 +{(0.12f + (Tier - 1) * 0.07f):0.00}x 威力";

        private float _accumPower;

        public override void Attach()
        {
            _accumPower = 0f;
            GameEvents.OnRoundStarted += HandleRound;
            GameEvents.OnWaveSpawned += HandleWaveSpawned;
        }

        public override void Detach()
        {
            GameEvents.OnRoundStarted -= HandleRound;
            GameEvents.OnWaveSpawned -= HandleWaveSpawned;
        }

        private void HandleRound(int r) => _accumPower = 0f;

        private void HandleWaveSpawned(WaveInstance wave)
        {
            if (_accumPower > 0f) wave.payload.powerMultiplier += _accumPower;
            if ((wave.payload.flags & WaveTag.Secondary) != 0)
            {
                float step = 0.12f + (Tier - 1) * 0.07f;
                _accumPower = Mathf.Min(80f, _accumPower + step);
                GameEvents.RaiseModTriggeredAt(Id, wave.payload.origin, AccentColor);
            }
        }
    }

    /// <summary>7. 过载蓄能器 (CAPAC, 5$)</summary>
    public class OverclockCapacitorMod : WaveModBase
    {
        public override string Id => "overclock_capacitor";
        public override string DisplayName => "过载蓄能器";
        public override string ShortTag => "CAPAC";
        public override int Cost => 5;
        public override Color AccentColor => new Color(1f, 0.72f, 0.18f, 1f);
        public override string Description => $"空蓄下发威力 ×{(1.50f + (Tier - 1) * 0.18f):0.00}";
        public override string RecipeHint => "合成:+相位激光炮";
    }

    /// <summary>18. 孤注一掷 (ALLIN, 6$)</summary>
    public class AllInMod : WaveModBase
    {
        public override string Id => "all_in";
        public override string DisplayName => "孤注一掷";
        public override string ShortTag => "ALLIN";
        public override int Cost => 6;
        public override Color AccentColor => new Color(1f, 0.36f, 0.24f, 1f);
        public override string Description => $"PULSES -1，所有得分与激光 ×{(Tier == 1 ? "2.2" : (Tier == 2 ? "3.0" : "4.0"))}";
    }

    /// <summary>19. 谐振超载 (AMP+, 5$)</summary>
    public class ResonanceOverloadMod : WaveModBase
    {
        public override string Id => "resonance_overload";
        public override string DisplayName => "谐振超载";
        public override string ShortTag => "AMP+";
        public override int Cost => 5;
        public override Color AccentColor => new Color(1f, 0.84f, 0.22f, 1f);
        public override string Description => $"引爆声学谐振环改为 +{(Tier == 1 ? 5 : (Tier == 2 ? 9 : 15))}x 倍率";
    }

    /// <summary>20. 终末裁决 (FINAL, 7$)</summary>
    public class FinalVerdictMod : WaveModBase
    {
        public override string Id => "final_verdict";
        public override string DisplayName => "终末裁决";
        public override string ShortTag => "FINAL";
        public override int Cost => 7;
        public override Color AccentColor => new Color(1f, 0.45f, 0.18f, 1f);
        public override string Description => $"末发按余怪每颗 +{(0.12f + (Tier - 1) * 0.06f):0.00}x";
    }

    // =========================================================================
    // 高波动赌徒外挂组件（21~22 号芯片：融入任意流派）
    // =========================================================================

    /// <summary>21. 玻璃谐振器 (GLASS, 4$): 声学谐振环改为乘算，但 50% 概率直接碎裂失效</summary>
    public class GlassResonatorMod : WaveModBase
    {
        public override string Id => "glass_resonator";
        public override string DisplayName => "玻璃谐振器";
        public override string ShortTag => "GLASS";
        public override int Cost => 4;
        public override Color AccentColor => new Color(0.75f, 0.96f, 1f, 1f);
        public override string Description => $"谐振环 ×{(1.40f + (Tier - 1) * 0.18f):0.00}\n50% 概率碎裂";
    }

    /// <summary>22. 量子掷骰者 (DICE, 5$): 每次脉冲掷 1~6 骰子（1=哑火，高点数=金色超新星波 5.0x！）</summary>
    public class QuantumDiceMod : WaveModBase
    {
        public override string Id => "quantum_dice";
        public override string DisplayName => "量子掷骰者";
        public override string ShortTag => "DICE";
        public override int Cost => 5;
        public override Color AccentColor => new Color(1f, 0.38f, 0.88f, 1f);
        public override string Description => Tier <= 4 ? "掷骰：1 哑火 / 6 超新星 5x"
            : (Tier <= 8 ? "掷骰：1 哑火 / 5~6 超新星 5x" : "掷骰：1 哑火 / 4~6 超新星 5x");
    }

    // =========================================================================
    // 5 件满级双卡合成神器（Vampire Survivors 式超武进化：2 张 Mk.III 融为 1 格！）
    // =========================================================================

    /// <summary>神器 1：【超维全息腔】= 超导丝绸 Lv.10 + 回声壁 Lv.10</summary>
    public class EvoInfiniteCavityMod : WaveModBase
    {
        public override string Id => "evo_infinite_cavity";
        public override string DisplayName => "超维全息腔";
        public override string ShortTag => "HOLO★";
        public override int Cost => 6;
        public override Color AccentColor => new Color(1f, 0.40f, 0.96f, 1f);
        public override bool IsEvolution => true;
        public override string RecipeModA => "superconduct_weave";
        public override string RecipeModB => "echo_chamber";
        public override string Description => "无视绝缘全屏 3 连反弹\n每 5 次干涉倍率×1.6并扩波";
        public override string RecipeHint => "融合:超导丝绸+回声壁";

        private int _intersectCount;
        public EvoInfiniteCavityMod() { Tier = 11; }

        public override void Attach()
        {
            _intersectCount = 0;
            GameEvents.OnRoundStarted += HandleRound;
            GameEvents.OnWaveSpawned += HandleWaveSpawned;
            GameEvents.OnWaveIntersect += HandleIntersect;
        }

        public override void Detach()
        {
            GameEvents.OnRoundStarted -= HandleRound;
            GameEvents.OnWaveSpawned -= HandleWaveSpawned;
            GameEvents.OnWaveIntersect -= HandleIntersect;
        }

        private void HandleRound(int r) => _intersectCount = 0;

        private void HandleWaveSpawned(WaveInstance wave)
        {
            wave.payload.maxRadius *= 2.0f;
            wave.payload.speed *= 1.25f;
            // Unique Artifact Power: pierces Insulating Boundary to bounce anyway!
            if (wave.payload.recursionDepth <= 3)
                wave.payload.remainingBounces += 2;
            GameEvents.RaiseModTriggeredAt(Id, wave.payload.origin, AccentColor);
        }

        private void HandleIntersect(Vector2 point, WaveInstance a, WaveInstance b)
        {
            _intersectCount++;
            if (_intersectCount >= 8)
            {
                _intersectCount = 0;
                GameEvents.RaiseModTriggeredAt(Id, point, AccentColor);
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.RecordActionFocalPoint(point);
                    GameManager.Instance.MultiplyMultiplier(1.25f);
                }
                if (WaveManager.Instance != null)
                {
                    var foldWave = WavePayload.CreateResonanceShock(point, 1);
                    foldWave.maxRadius = 4.4f;
                    foldWave.powerMultiplier = 4.5f;
                    foldWave.flags |= WaveTag.ArmorPiercing;
                    foldWave.color = new Color(1.55f, 0.45f, 1.50f, 1f);
                    WaveManager.Instance.EnqueueExternalWave(foldWave);
                }
                ArtifactVFXPool.EnsureInstance().PlayHoloFoldVFX(point);
                if (FloatingTextPool.Instance != null)
                    FloatingTextPool.Instance.SpawnText(point + Vector2.up * 0.5f, "HOLO FOLD ×1.6!", AccentColor, 1.28f, isHero: true);
            }
        }
    }

    /// <summary>神器 2：【量子机枪风暴】= 高频碎波器 Lv.10 + 普朗克剪刀 Lv.10</summary>
    public class EvoGatlingStormMod : WaveModBase
    {
        public override string Id => "evo_gatling_storm";
        public override string DisplayName => "量子机枪风暴";
        public override string ShortTag => "GATL★";
        public override int Cost => 6;
        public override Color AccentColor => new Color(1f, 0.86f, 0.22f, 1f);
        public override bool IsEvolution => true;
        public override bool IsMainWeapon => true;
        public override string RecipeModA => "high_freq_frag";
        public override string RecipeModB => "planck_shear";
        public override string Description => "6 连环射微型炮+撒金\n消散追踪最近节点穿甲轰击";
        public override string RecipeHint => "融合:高频碎波器+普朗克剪刀";

        private readonly List<NodeController> _scratch = new List<NodeController>(16);
        private int _coinsEarnedThisRound;
        public EvoGatlingStormMod() { Tier = 11; }

        public override void Attach()
        {
            _coinsEarnedThisRound = 0;
            GameEvents.OnRoundStarted += HandleRound;
            GameEvents.OnWaveFaded += HandleWaveFaded;
        }

        public override void Detach()
        {
            GameEvents.OnRoundStarted -= HandleRound;
            GameEvents.OnWaveFaded -= HandleWaveFaded;
        }

        private void HandleRound(int r) => _coinsEarnedThisRound = 0;

        private void HandleWaveFaded(WaveInstance wave)
        {
            bool isMicro = wave.payload.maxRadius <= 2.65f || (wave.payload.flags & WaveTag.MicroWave) != 0;
            if (!isMicro) return;
            int coinBonus = Mathf.Max(0, Mathf.Min(2, 12 - _coinsEarnedThisRound));
            PlanckShearMod.TriggerShearBlast(Id, AccentColor, wave.payload.origin, 5.2f, coinBonus, ref _coinsEarnedThisRound, _scratch);

            // Unique Artifact Power: fires a homing armor-piercing golden micro-shell at the nearest alive node!
            if (WaveManager.Instance != null && wave.payload.recursionDepth < 2)
            {
                NodeController nearest = null;
                float bestDist = float.MaxValue;
                var nodes = BoardSpawner.ActiveNodes;
                for (int i = 0; i < nodes.Count; i++)
                {
                    var n = nodes[i];
                    if (n == null || !n.IsAlive) continue;
                    float d = Vector2.SqrMagnitude(n.Position2D - wave.payload.origin);
                    if (d > 0.25f && d < bestDist) { bestDist = d; nearest = n; }
                }
                if (nearest != null)
                {
                    var shell = new WavePayload
                    {
                        origin = nearest.Position2D,
                        currentRadius = 0.08f,
                        maxRadius = 1.95f,
                        speed = 9.5f,
                        powerMultiplier = 4.2f,
                        remainingBounces = 0,
                        flags = WaveTag.Secondary | WaveTag.ArmorPiercing,
                        recursionDepth = wave.payload.recursionDepth + 1,
                        hitThickness = 0.36f,
                        color = new Color(1.55f, 1.15f, 0.25f, 1f)
                    };
                    WaveManager.Instance.EnqueueExternalWave(shell);
                    ArtifactVFXPool.EnsureInstance().PlayGatlingHomingVFX(wave.payload.origin, nearest.Position2D);
                }
            }
        }
    }

    /// <summary>神器 3：【链式奇点核心】= 奇点发生器 Lv.10 + 链式奇点 Lv.10</summary>
    public class EvoSingularityHeartMod : WaveModBase
    {
        public override string Id => "evo_singularity_heart";
        public override string DisplayName => "链式奇点核心";
        public override string ShortTag => "SING★";
        public override int Cost => 6;
        public override Color AccentColor => new Color(1f, 0.25f, 0.72f, 1f);
        public override bool IsEvolution => true;
        public override bool IsMainWeapon => true;
        public override string RecipeModA => "gravity_well";
        public override string RecipeModB => "chain_singularity";
        public override string Description => "7.2u 全图漩涡创生黑洞引爆\n双波相交裂变 4 道紫金小波";
        public override string RecipeHint => "融合:奇点发生器+链式奇点";

        public EvoSingularityHeartMod() { Tier = 11; }

        public override void Attach() => GameEvents.OnWaveIntersect += HandleIntersect;
        public override void Detach() => GameEvents.OnWaveIntersect -= HandleIntersect;

        private void HandleIntersect(Vector2 point, WaveInstance a, WaveInstance b)
        {
            if (WaveManager.Instance == null) return;
            int depth = Mathf.Max(a.payload.recursionDepth, b.payload.recursionDepth);
            if (depth >= 2) return;

            GameEvents.RaiseModTriggeredAt(Id, point, AccentColor);
            for (int i = 0; i < 4; i++)
            {
                float angle = (i * 90f + Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
                Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.45f;
                var micro = new WavePayload
                {
                    origin = point + offset,
                    currentRadius = 0.08f,
                    maxRadius = 2.25f,
                    speed = 8.8f,
                    powerMultiplier = 2.2f,
                    remainingBounces = 0,
                    flags = WaveTag.Secondary | WaveTag.SplitOnIntersect | WaveTag.MicroWave,
                    recursionDepth = depth + 1,
                    hitThickness = 0.36f,
                    color = new Color(1.45f, 0.30f, 1.35f, 1f)
                };
                WaveManager.Instance.EnqueueExternalWave(micro);
            }
        }
    }

    /// <summary>神器 4：【超新星折射阵】= 量子纠缠 Lv.10 + 星尘孵化器 Lv.10</summary>
    public class EvoSupernovaPrismMod : WaveModBase
    {
        public override string Id => "evo_supernova_prism";
        public override string DisplayName => "超新星折射阵";
        public override string ShortTag => "NOVA★";
        public override int Cost => 6;
        public override Color AccentColor => new Color(0.32f, 0.96f, 1f, 1f);
        public override bool IsEvolution => true;
        public override string RecipeModA => "quantum_entangle";
        public override string RecipeModB => "stardust_incubator";
        public override string Description => "白点化不毁棱镜 · 穿甲扩波\n每 8 道次生波天降超新星";
        public override string RecipeHint => "融合:量子纠缠+星尘孵化器";

        private float _accumPower;
        private int _secondaryCounter;
        public EvoSupernovaPrismMod() { Tier = 11; }

        public override void Attach()
        {
            _accumPower = 0f;
            _secondaryCounter = 0;
            GameEvents.OnRoundStarted += HandleRound;
            GameEvents.OnWaveSpawned += HandleWaveSpawned;
        }

        public override void Detach()
        {
            GameEvents.OnRoundStarted -= HandleRound;
            GameEvents.OnWaveSpawned -= HandleWaveSpawned;
        }

        private void HandleRound(int r) { _accumPower = 0f; _secondaryCounter = 0; }

        private void HandleWaveSpawned(WaveInstance wave)
        {
            if (_accumPower > 0f) wave.payload.powerMultiplier += _accumPower;
            if ((wave.payload.flags & WaveTag.Secondary) != 0)
            {
                _accumPower = Mathf.Min(90f, _accumPower + 0.65f);
                _secondaryCounter++;
                GameEvents.RaiseModTriggeredAt(Id, wave.payload.origin, AccentColor);

                // Unique Artifact Power: every 8 secondary waves drops a sky-piercing Supernova Pulse!
                if (_secondaryCounter >= 8 && WaveManager.Instance != null)
                {
                    _secondaryCounter = 0;
                    Vector2 target = WaveManager.Instance.ArenaBounds.center + Random.insideUnitCircle * 3.5f;
                    var nova = new WavePayload
                    {
                        origin = target,
                        currentRadius = 0.15f,
                        maxRadius = 4.6f,
                        speed = 10.5f,
                        powerMultiplier = 5.5f + _accumPower * 0.5f,
                        remainingBounces = 0,
                        flags = WaveTag.Secondary | WaveTag.ArmorPiercing | WaveTag.ResonanceShock,
                        recursionDepth = 1,
                        hitThickness = 0.44f,
                        color = new Color(0.40f, 1.35f, 1.65f, 1f)
                    };
                    WaveManager.Instance.EnqueueExternalWave(nova);
                    ArtifactVFXPool.EnsureInstance().PlaySupernovaDropVFX(target);
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(target + Vector2.up * 0.5f, "SUPERNOVA DROP!", AccentColor, 1.25f, isHero: true);
                }
            }
        }
    }

    /// <summary>神器 5：【终末狂想曲】= 相位激光炮 Lv.10 + 过载蓄能器 Lv.10</summary>
    public class EvoFinalSymphonyMod : WaveModBase
    {
        public override string Id => "evo_final_symphony";
        public override string DisplayName => "终末狂想曲";
        public override string ShortTag => "SYMP★";
        public override int Cost => 6;
        public override Color AccentColor => new Color(1f, 0.62f, 0.18f, 1f);
        public override bool IsEvolution => true;
        public override bool IsMainWeapon => true;
        public override string RecipeModA => "phase_laser";
        public override string RecipeModB => "overclock_capacitor";
        public override string Description => "三向星芒齐射 9.5x 激光\n每道 5 次反弹编织毁灭光网";
        public override string RecipeHint => "融合:相位激光炮+过载蓄能器";

        public EvoFinalSymphonyMod() { Tier = 11; }

        public override void Attach()
        {
            GameEvents.OnWaveIntersect += HandleIntersect;
            GameEvents.OnWaveSpawned += HandleWaveSpawned;
        }

        public override void Detach()
        {
            GameEvents.OnWaveIntersect -= HandleIntersect;
            GameEvents.OnWaveSpawned -= HandleWaveSpawned;
        }

        private void HandleIntersect(Vector2 point, WaveInstance a, WaveInstance b)
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RecordActionFocalPoint(point);
                GameManager.Instance.AddMultiplier(6f);
            }
            if (WaveManager.Instance == null) return;
            int depth = Mathf.Max(a.payload.recursionDepth, b.payload.recursionDepth);
            if (depth >= 2) return;

            GameEvents.RaiseModTriggeredAt(Id, point, AccentColor);
            for (int i = 0; i < 4; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.45f;
                var micro = new WavePayload
                {
                    origin = point + offset,
                    currentRadius = 0.08f,
                    maxRadius = 2.35f,
                    speed = 9.0f,
                    powerMultiplier = 1.4f,
                    remainingBounces = 0,
                    flags = WaveTag.Secondary | WaveTag.SplitOnIntersect | WaveTag.MicroWave,
                    recursionDepth = depth + 1,
                    hitThickness = 0.36f,
                    color = new Color(1.45f, 0.85f, 0.20f, 1f)
                };
                WaveManager.Instance.EnqueueExternalWave(micro);
            }
        }

        private void HandleWaveSpawned(WaveInstance wave)
        {
            if ((wave.payload.flags & WaveTag.ResonanceShock) != 0)
                wave.payload.maxRadius *= 1.65f;
        }
    }

    /// <summary>神器 6：【太初创世震荡波】= 基准脉冲 Lv.10 + 全息共振腔 Lv.10 — 初始武器大后期逆袭最强神装！</summary>
    public class EvoPrimordialPulseMod : WaveModBase
    {
        public override string Id => "evo_primordial_pulse";
        public override string DisplayName => "太初创世波";
        public override string ShortTag => "GEN★";
        public override int Cost => 6;
        public override Color AccentColor => new Color(1f, 0.96f, 0.58f, 1f);
        public override bool IsEvolution => true;
        public override bool IsMainWeapon => true;
        public override string RecipeModA => "base_pulse";
        public override string RecipeModB => "holographic_cavity";
        public override string Description => "9.5u 全屏穿甲双波前创世波\n消散逆向二次核爆 · 强爆黑洞";
        public override string RecipeHint => "融合:基准脉冲+全息共振腔";

        public EvoPrimordialPulseMod() { Tier = 11; }

        public override void Attach() => GameEvents.OnWaveFaded += HandleWaveFaded;
        public override void Detach() => GameEvents.OnWaveFaded -= HandleWaveFaded;

        private void HandleWaveFaded(WaveInstance wave)
        {
            // When the primary Primordial Genesis Wave reaches max radius, rebound with a 2nd 7.0u Golden Aftershock!
            if ((wave.payload.flags & WaveTag.Secondary) != 0) return;
            if (WaveManager.Instance == null) return;

            var aftershock = new WavePayload
            {
                origin = wave.payload.origin,
                currentRadius = 0.25f,
                maxRadius = 7.0f,
                speed = 11.5f,
                powerMultiplier = 7.5f,
                remainingBounces = 0,
                flags = WaveTag.Secondary | WaveTag.ArmorPiercing | WaveTag.DualWavefront | WaveTag.ResonanceShock,
                recursionDepth = 1,
                hitThickness = 0.52f,
                color = new Color(1.65f, 1.38f, 0.45f, 1f)
            };
            WaveManager.Instance.EnqueueExternalWave(aftershock);
            ArtifactVFXPool.EnsureInstance().PlayPrimordialGenesisVFX(wave.payload.origin);
            GameEvents.RaiseModTriggeredAt(Id, wave.payload.origin, AccentColor);
            if (GameManager.Instance != null)
                GameManager.Instance.MultiplyMultiplier(1.22f);
            if (FloatingTextPool.Instance != null)
                FloatingTextPool.Instance.SpawnText(wave.payload.origin + Vector2.up * 0.7f, "PRIMORDIAL REBOUND ×1.22!", AccentColor, 1.38f, isHero: true);
        }
    }

    // =========================================================================
    // 高级主武器（成就 / 战役解锁）：基础形态朴素纯粹，合成神器极度炫酷！
    // =========================================================================

    /// <summary>高级主武器 ①：【方波矩阵 (SQR)】 — 轴对齐正方形扩张波，朴素扎实，覆盖边角极强</summary>
    public class SquareMatrixMod : WaveModBase
    {
        public override string Id => "square_matrix";
        public override string DisplayName => "方波矩阵";
        public override string ShortTag => "SQR";
        public override int Cost => 6;
        public override Color AccentColor => new Color(0.45f, 0.92f, 1.00f, 1f);
        public override bool IsMainWeapon => true;
        public override bool IsAdvancedWeapon => true;
        public override string Description => $"[高级主武] {(3.1f + (Tier - 1) * 0.24f):0.0}u 正方形扩张波 · {(1.30f + (Tier - 1) * 0.20f):0.0}x";
        public override string RecipeHint => "满级合成:+回声壁→超立方共振阵";
    }

    /// <summary>高级主武器 ②：【双点弦波 (CHRD)】 — 拖拽两点拉起量子琴弦，垂直向两侧扫过窄带</summary>
    public class ChordTetherMod : WaveModBase
    {
        public override string Id => "chord_tether";
        public override string DisplayName => "双点弦波";
        public override string ShortTag => "CHRD";
        public override int Cost => 6;
        public override Color AccentColor => new Color(0.75f, 0.96f, 1.00f, 1f);
        public override bool IsMainWeapon => true;
        public override bool IsAdvancedWeapon => true;
        public override string Description => $"[高级主武] 拖拽拉弦扫场 · 宽 {(1.35f + (Tier - 1) * 0.11f):0.0}u · {(1.45f + (Tier - 1) * 0.22f):0.0}x";
        public override string RecipeHint => "满级合成:+量子纠缠→星穹竖琴";
    }

    /// <summary>高级主武器 ③：【轨道回旋镖 (BOOM)】 — 抛射弧线回旋核心，沿途洒下微型涟漪绕开陷阱</summary>
    public class OrbitalBoomerangMod : WaveModBase
    {
        public override string Id => "orbital_boomerang";
        public override string DisplayName => "轨道回旋镖";
        public override string ShortTag => "BOOM";
        public override int Cost => 6;
        public override Color AccentColor => new Color(0.38f, 1.00f, 0.84f, 1f);
        public override bool IsMainWeapon => true;
        public override bool IsAdvancedWeapon => true;
        public override string Description => $"[高级主武] 弧线回旋核心 · 沿途 {4 + (Tier - 1) / 3} 道涟漪 · {(1.15f + (Tier - 1) * 0.18f):0.0}x";
        public override string RecipeHint => "满级合成:+普朗克剪刀→双星日冕轮";
    }

    /// <summary>神器 #7：【超立方共振阵 (TESS★)】 = 方波矩阵 Lv.10 + 回声壁 Lv.10</summary>
    public class EvoTesseractArrayMod : WaveModBase
    {
        public override string Id => "evo_tesseract_array";
        public override string DisplayName => "超立方共振阵";
        public override string ShortTag => "TESS★";
        public override int Cost => 8;
        public override Color AccentColor => new Color(0.95f, 0.56f, 1.00f, 1f);
        public override bool IsEvolution => true;
        public override bool IsMainWeapon => true;
        public override bool IsAdvancedWeapon => true;
        public override string RecipeModA => "square_matrix";
        public override string RecipeModB => "echo_chamber";
        public override string Description => "4D 旋转超立方方波 · 消散时四角折跃 4 道穿甲次生方波";

        public override void Attach() => GameEvents.OnWaveFaded += HandleWaveFaded;
        public override void Detach() => GameEvents.OnWaveFaded -= HandleWaveFaded;

        private void HandleWaveFaded(WaveInstance wave)
        {
            if ((wave.payload.flags & WaveTag.SquareWave) == 0 || wave.payload.recursionDepth > 0) return;
            if (WaveManager.Instance == null) return;

            ArtifactVFXPool.EnsureInstance().PlayTesseractUnfoldVFX(wave.payload.origin);
            GameEvents.RaiseModTriggeredAt(Id, wave.payload.origin, AccentColor);

            float r = Mathf.Min(wave.payload.maxRadius * 0.68f, 3.6f);
            Vector2[] corners =
            {
                wave.payload.origin + new Vector2(-r, -r),
                wave.payload.origin + new Vector2( r, -r),
                wave.payload.origin + new Vector2( r,  r),
                wave.payload.origin + new Vector2(-r,  r)
            };
            Rect bounds = WaveManager.Instance.ArenaBounds;
            for (int i = 0; i < 4; i++)
            {
                Vector2 cp = new Vector2(
                    Mathf.Clamp(corners[i].x, bounds.xMin + 0.3f, bounds.xMax - 0.3f),
                    Mathf.Clamp(corners[i].y, bounds.yMin + 0.3f, bounds.yMax - 0.3f));
                var sub = WavePayload.CreateResonanceShock(cp, 1);
                sub.maxRadius = 2.65f;
                sub.speed = 8.4f;
                sub.powerMultiplier = 4.2f;
                sub.flags |= WaveTag.SquareWave | WaveTag.ArmorPiercing;
                sub.color = new Color(1.45f, 0.58f, 1.65f, 1f);
                WaveManager.Instance.EnqueueExternalWave(sub);
            }
            if (FloatingTextPool.Instance != null)
                FloatingTextPool.Instance.SpawnText(wave.payload.origin + Vector2.up * 0.65f, "TESSERACT UNFOLD!", AccentColor, 1.32f, isHero: true);
        }
    }

    /// <summary>神器 #8：【星穹竖琴 (HARP★)】 = 双点弦波 Lv.10 + 量子纠缠 Lv.10</summary>
    public class EvoCelestialHarpMod : WaveModBase
    {
        public override string Id => "evo_celestial_harp";
        public override string DisplayName => "星穹竖琴";
        public override string ShortTag => "HARP★";
        public override int Cost => 8;
        public override Color AccentColor => new Color(1.00f, 0.88f, 0.34f, 1f);
        public override bool IsEvolution => true;
        public override bool IsMainWeapon => true;
        public override bool IsAdvancedWeapon => true;
        public override string RecipeModA => "chord_tether";
        public override string RecipeModB => "quantum_entangle";
        public override string Description => "拉弦激发 5 根黄金泛音副弦 + 5 枚共振穿甲音符波，直碎黑洞";
    }

    /// <summary>神器 #9：【双星日冕轮 (CORN★)】 = 轨道回旋镖 Lv.10 + 普朗克剪刀 Lv.10</summary>
    public class EvoBinaryCoronaMod : WaveModBase
    {
        public override string Id => "evo_binary_corona";
        public override string DisplayName => "双星日冕轮";
        public override string ShortTag => "CORN★";
        public override int Cost => 8;
        public override Color AccentColor => new Color(1.00f, 0.68f, 0.18f, 1f);
        public override bool IsEvolution => true;
        public override bool IsMainWeapon => true;
        public override bool IsAdvancedWeapon => true;
        public override string RecipeModA => "orbital_boomerang";
        public override string RecipeModB => "planck_shear";
        public override string Description => "发射 3 枚 120° 炽金螺旋日冕刃，沿途高频爆裂并于落点日蚀合爆";
    }
}

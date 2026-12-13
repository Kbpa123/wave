using System;
using UnityEngine;

namespace ResonanceStorm
{
    public enum MetaUpgradeId
    {
        WaveRadius = 0,       // 初始主波范围 +6%/级 (Max 5)
        StartCoins = 1,       // 初始金币 +2$/级 (Max 5)
        ExtraPulse = 2,       // 每回合 PULSES +1/级 (Max 2)
        PrismDensity = 3,     // 每回合额外棱镜 +1/级 (Max 4)
        EliteBounty = 4,      // 黑洞/高难节点赏金 +1$ 且黑洞夹击窗 +0.08s/级 (Max 4)
        FreeRerolls = 5       // 商店免费/折扣刷新 (Max 3)
    }

    public struct MetaUpgradeDef
    {
        public MetaUpgradeId Id;
        public string Title;
        public string Tag;
        public string Desc;
        public int MaxLevel;
        public int[] Costs;
        public Color Accent;
    }

    /// <summary>
    /// Persistent out-of-run (meta-progression) manager backed by PlayerPrefs.
    /// Awards Quantum Shards (◈) after every run and supports free 100% respec.
    /// </summary>
    public static class MetaUpgradeManager
    {
        private const string ShardsKey = "RS_Meta_Shards_v1";
        private const string SpentKey  = "RS_Meta_Spent_v1";
        private const string LevelPrefix = "RS_Meta_Lv_v1_";

        public static event Action OnMetaChanged;

        public static readonly MetaUpgradeDef[] Definitions =
        {
            new MetaUpgradeDef
            {
                Id = MetaUpgradeId.WaveRadius,
                Title = "扩波共振芯",
                Tag = "RADIUS",
                Desc = "初始主波范围每级 +8%（满级 +40%）",
                MaxLevel = 5,
                Costs = new[] { 15, 30, 50, 75, 110 },
                Accent = new Color(0.32f, 0.92f, 1.00f, 1f)
            },
            new MetaUpgradeDef
            {
                Id = MetaUpgradeId.StartCoins,
                Title = "量子基金账户",
                Tag = "FUNDS",
                Desc = "开局初始金币每级 +2$",
                MaxLevel = 5,
                Costs = new[] { 15, 30, 50, 75, 110 },
                Accent = new Color(1.00f, 0.86f, 0.25f, 1f)
            },
            new MetaUpgradeDef
            {
                Id = MetaUpgradeId.ExtraPulse,
                Title = "脉冲扩容电池",
                Tag = "PULSE+",
                Desc = "每回合 PULSES 上限 +1",
                MaxLevel = 2,
                Costs = new[] { 45, 120 },
                Accent = new Color(0.24f, 1.00f, 0.72f, 1f)
            },
            new MetaUpgradeDef
            {
                Id = MetaUpgradeId.PrismDensity,
                Title = "星图棱镜增殖",
                Tag = "PRISM+",
                Desc = "每回合额外生成 +1 双星棱镜",
                MaxLevel = 4,
                Costs = new[] { 20, 40, 70, 110 },
                Accent = new Color(0.38f, 0.85f, 1.00f, 1f)
            },
            new MetaUpgradeDef
            {
                Id = MetaUpgradeId.EliteBounty,
                Title = "奇点猎手赏金",
                Tag = "BOUNTY",
                Desc = "黑洞/护盾/金库 +1$，夹击窗延长",
                MaxLevel = 4,
                Costs = new[] { 20, 40, 70, 105 },
                Accent = new Color(0.95f, 0.36f, 1.00f, 1f)
            },
            new MetaUpgradeDef
            {
                Id = MetaUpgradeId.FreeRerolls,
                Title = "黑市调谐通道",
                Tag = "REROLL",
                Desc = "商店刷新降价 / 赠送免费刷新",
                MaxLevel = 3,
                Costs = new[] { 25, 55, 95 },
                Accent = new Color(1.00f, 0.62f, 0.24f, 1f)
            }
        };

        public static int Shards
        {
            get => PlayerPrefs.GetInt(ShardsKey, 0);
            private set
            {
                PlayerPrefs.SetInt(ShardsKey, Mathf.Max(0, value));
                PlayerPrefs.Save();
                OnMetaChanged?.Invoke();
            }
        }

        public static int TotalSpent
        {
            get => PlayerPrefs.GetInt(SpentKey, 0);
            private set
            {
                PlayerPrefs.SetInt(SpentKey, Mathf.Max(0, value));
                PlayerPrefs.Save();
            }
        }

        public static int GetLevel(MetaUpgradeId id) => PlayerPrefs.GetInt(LevelPrefix + (int)id, 0);

        public static MetaUpgradeDef GetDef(MetaUpgradeId id)
        {
            for (int i = 0; i < Definitions.Length; i++)
                if (Definitions[i].Id == id) return Definitions[i];
            return Definitions[0];
        }

        public static int GetNextCost(MetaUpgradeId id)
        {
            var def = GetDef(id);
            int lv = GetLevel(id);
            if (lv >= def.MaxLevel || lv >= def.Costs.Length) return -1;
            return def.Costs[lv];
        }

        public static bool TryUpgrade(MetaUpgradeId id)
        {
            int cost = GetNextCost(id);
            if (cost < 0 || Shards < cost) return false;

            int nextLv = GetLevel(id) + 1;
            PlayerPrefs.SetInt(LevelPrefix + (int)id, nextLv);
            TotalSpent += cost;
            Shards -= cost; // Saves and raises OnMetaChanged
            return true;
        }

        /// <summary>100% free refund of all spent Quantum Shards (Vampire Survivors style respec).</summary>
        public static void RefundAll()
        {
            int refund = TotalSpent;
            if (refund <= 0) return;

            for (int i = 0; i < Definitions.Length; i++)
                PlayerPrefs.SetInt(LevelPrefix + (int)Definitions[i].Id, 0);
            TotalSpent = 0;
            Shards += refund;
        }

        /// <summary>Calculates & awards Quantum Shards at the end of a run.</summary>
        public static int AwardRunShards(int roundReached, float peakMultiplier, bool clearedAct3)
        {
            int roundsCleared = Mathf.Max(0, roundReached - (clearedAct3 ? 0 : 1));
            int bossesCleared = roundsCleared / 3;
            int multBonus = Mathf.RoundToInt(Mathf.Clamp(float.IsNaN(peakMultiplier) ? 0f : peakMultiplier * 0.5f, 0f, 80f));
            int victoryBonus = clearedAct3 ? 60 : 0;
            int earned = Mathf.Max(8, roundsCleared * 12 + bossesCleared * 18 + multBonus + victoryBonus);
            Shards += earned;
            return earned;
        }

        // ---------------------------------------------------------------------
        // Effective Gameplay Bonuses
        // ---------------------------------------------------------------------

        public static float WaveRadiusMultiplier => 1f + GetLevel(MetaUpgradeId.WaveRadius) * 0.08f;
        public static int StartCoinsBonus => GetLevel(MetaUpgradeId.StartCoins) * 2;
        public static int ExtraPulseBonus => GetLevel(MetaUpgradeId.ExtraPulse);
        public static int ExtraPrismCount => GetLevel(MetaUpgradeId.PrismDensity);
        public static int EliteCoinBonus => GetLevel(MetaUpgradeId.EliteBounty);
        public static float SingularityWindowBonus => GetLevel(MetaUpgradeId.EliteBounty) * 0.08f;

        /// <summary>Lv.0: start at 2$ | Lv.1: start at 1$ | Lv.2: 1 free reroll | Lv.3: 2 free rerolls.</summary>
        public static int GetInitialRerollCost()
        {
            int lv = GetLevel(MetaUpgradeId.FreeRerolls);
            if (lv >= 2) return 0;
            if (lv == 1) return 1;
            return 2;
        }

        public static int GetFreeRerollsCount()
        {
            int lv = GetLevel(MetaUpgradeId.FreeRerolls);
            return lv >= 3 ? 2 : (lv == 2 ? 1 : 0);
        }
    }
}

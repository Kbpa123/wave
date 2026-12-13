using UnityEngine;

namespace ResonanceStorm
{
    public enum BossArchetype
    {
        None = 0,
        DeflectorCore,        // Act 1 (R4):  【偏转核心】 2层 × 1,800 HP — 两片 90° 旋转偏转盾
        InsulatedSingularity, // Act 2 (R8):  【绝缘奇点】 2层 × 18,000 HP — 边界绝缘 + 普通微粒得分减半
        TwinSupernova         // Act 3 (R12): 【双子超新星】 3层 × 180,000 HP — 双核引力潮汐 + 破层投掷 2 颗黑洞
    }

    public static class BossCatalog
    {
        public static BossArchetype GetActBoss(int actNumber)
        {
            int idx = (Mathf.Max(1, actNumber) - 1) % 3;
            switch (idx)
            {
                case 0: return BossArchetype.DeflectorCore;
                case 1: return BossArchetype.InsulatedSingularity;
                default: return BossArchetype.TwinSupernova;
            }
        }

        public static int GetBossShieldLayers(int round)
        {
            if (round <= 8) return 2; // Act 1 (R4) & Act 2 (R8): 2 layers
            return 3;                 // Act 3 (R12) & Endless (R16+): 3 layers
        }

        public static double GetBossShieldPerLayerHP(int round)
        {
            if (round <= 4) return 1800;        // Act 1 (R4):  2 x 1,800 = 3,600
            if (round <= 8) return 12000;       // Act 2 (R8):  2 x 12,000 = 24,000
            if (round <= 12) return 65000;      // Act 3 (R12): 3 x 65,000 = 195,000
            if (round <= 16) return 320000;     // Act 4 (R16): 3 x 320,000 = 960,000
            if (round <= 20) return 1500000;    // Act 5 (R20): 3 x 1.50e6 = 4.50e6 (Final Boss!)
            int endlessTier = Mathf.Clamp((round - 20) / 4, 1, 150);
            double raw = 1500000.0 * System.Math.Pow(2.3, endlessTier);
            if (double.IsInfinity(raw) || raw > 1e100) return 1e100;
            return System.Math.Round(raw / 1000.0) * 1000.0;
        }

        public static string GetTitle(BossArchetype boss)
        {
            switch (boss)
            {
                case BossArchetype.DeflectorCore:        return "偏转核心";
                case BossArchetype.InsulatedSingularity: return "绝缘奇点";
                case BossArchetype.TwinSupernova:        return "双子超新星";
                default: return "";
            }
        }

        public static string GetShortMechanism(BossArchetype boss)
        {
            switch (boss)
            {
                case BossArchetype.DeflectorCore:        return "旋转偏转盾弹开波纹，绕隙引爆外围节点射出破盾激光";
                case BossArchetype.InsulatedSingularity: return "四壁绝缘禁反弹 + 白点伤害减半，需靠连锁与黑洞破盾";
                case BossArchetype.TwinSupernova:        return "双核引力潮汐公转 + 每次破层向场内投掷 2 颗黑洞";
                default: return "";
            }
        }

        public static Color GetAccentColor(BossArchetype boss)
        {
            switch (boss)
            {
                case BossArchetype.DeflectorCore:        return new Color(0.28f, 0.94f, 1.00f, 1f);
                case BossArchetype.InsulatedSingularity: return new Color(1.00f, 0.34f, 0.76f, 1f);
                case BossArchetype.TwinSupernova:        return new Color(1.00f, 0.72f, 0.20f, 1f);
                default: return Color.white;
            }
        }
    }
}

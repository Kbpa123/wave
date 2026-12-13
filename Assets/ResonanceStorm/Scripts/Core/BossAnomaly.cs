using UnityEngine;

namespace ResonanceStorm
{
    public enum BossAnomalyType
    {
        None = 0,
        InsulatingBoundary,  // 【绝缘边界】无法反弹，但基础得分 +20%
        BaryonDamping,       // 【重子阻尼】普通白色微粒基础分降为 1
        GravitationalTide,   // 【引力潮汐】场上所有节点绕中心缓慢圆周公转
        QuantumDegeneracy,   // 【量子简并】本回合初始 PULSES -1，波纹初始威力 ×2.0
        DarkMatterOverload   // 【暗物质过载】全部替换为棱镜与黑洞，目标分 ×1.3
    }

    public static class BossAnomalyInfo
    {
        public static BossAnomalyType RollRandom(BossAnomalyType exclude = BossAnomalyType.None)
        {
            BossAnomalyType[] all =
            {
                BossAnomalyType.InsulatingBoundary,
                BossAnomalyType.BaryonDamping,
                BossAnomalyType.GravitationalTide,
                BossAnomalyType.QuantumDegeneracy,
                BossAnomalyType.DarkMatterOverload
            };

            for (int tries = 0; tries < 8; tries++)
            {
                BossAnomalyType pick = all[Random.Range(0, all.Length)];
                if (pick != exclude) return pick;
            }
            return all[0];
        }

        public static string GetTitle(BossAnomalyType type)
        {
            switch (type)
            {
                case BossAnomalyType.InsulatingBoundary: return "绝缘边界";
                case BossAnomalyType.BaryonDamping:      return "重子阻尼";
                case BossAnomalyType.GravitationalTide:  return "引力潮汐";
                case BossAnomalyType.QuantumDegeneracy:  return "量子简并";
                case BossAnomalyType.DarkMatterOverload: return "暗物质过载";
                default: return "无异变";
            }
        }

        public static string GetShortEffect(BossAnomalyType type)
        {
            switch (type)
            {
                case BossAnomalyType.InsulatingBoundary: return "波纹无法反弹，基础得分 +20%";
                case BossAnomalyType.BaryonDamping:      return "普通微粒基础分降为 1";
                case BossAnomalyType.GravitationalTide:  return "所有节点绕战场中心公转";
                case BossAnomalyType.QuantumDegeneracy:  return "PULSES -1，波纹初始威力 ×2";
                case BossAnomalyType.DarkMatterOverload: return "全棱镜与黑洞，目标分 ×1.3";
                default: return "";
            }
        }

        public static Color GetAccentColor(BossAnomalyType type)
        {
            switch (type)
            {
                case BossAnomalyType.InsulatingBoundary: return new Color(0.42f, 0.85f, 1.00f, 1f);
                case BossAnomalyType.BaryonDamping:      return new Color(0.75f, 0.78f, 0.88f, 1f);
                case BossAnomalyType.GravitationalTide:  return new Color(0.78f, 0.45f, 1.00f, 1f);
                case BossAnomalyType.QuantumDegeneracy:  return new Color(1.00f, 0.62f, 0.22f, 1f);
                case BossAnomalyType.DarkMatterOverload: return new Color(1.00f, 0.28f, 0.72f, 1f);
                default: return Color.white;
            }
        }
    }
}

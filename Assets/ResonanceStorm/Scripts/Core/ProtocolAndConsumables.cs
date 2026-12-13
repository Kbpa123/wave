using UnityEngine;

namespace ResonanceStorm
{
    public enum StarterProtocolType
    {
        None = 0,
        Standard,            // 【标准共振协议】：默认解锁，仅自带《基准脉冲 Lv.1》
        QuantumFinance,      // 【量子金融协议】：解锁条件——单局持有金币 ≥ 15$
        LaserSniper,         // 【激光狙击协议】：解锁条件——击败第 1 幕 Boss (R4)
        SingularityCollapse, // 【奇点坍缩协议】：解锁条件——累计引爆 3 颗黑洞奇点
        HolographicLab,      // 【全息实验协议】：解锁条件——单回合倍率达到 x25
        FragBlitz,           // 【高频爆破协议】：解锁条件——达成 1 次 100% 全清
        QuantumGambler       // 【量子赌徒协议】：解锁条件——击败第 2 幕 Boss (R8)
    }

    public enum ConsumableType
    {
        None = 0,
        PhaseFold,       // 【相位折叠 (2$)】：所有活跃波纹半径重置回初始大小（二次扩张）
        SingularityDrop, // 【奇点空投 (3$)】：下次左键位置额外生成 1 颗黑洞并立即释放主波
        HarmonicBoost,   // 【谐波增幅 (2$)】：本回合下次主波基础威力 ×2.0 且半径 +30%
        OverclockRefill  // 【超频充能 (3$)】：仅 Boss 回合可用，立即刷新一波护卫节点群（含 2 棱镜 + 1 谐振环）
    }

    public static class ProtocolInfo
    {
        public static string GetTitle(StarterProtocolType p)
        {
            switch (p)
            {
                case StarterProtocolType.Standard:            return "标准共振协议";
                case StarterProtocolType.QuantumFinance:      return "量子金融协议";
                case StarterProtocolType.LaserSniper:         return "激光狙击协议";
                case StarterProtocolType.SingularityCollapse: return "奇点坍缩协议";
                case StarterProtocolType.HolographicLab:      return "全息实验协议";
                case StarterProtocolType.FragBlitz:           return "高频爆破协议";
                case StarterProtocolType.QuantumGambler:      return "量子赌徒协议";
                default: return "标准共振协议";
            }
        }

        public static string GetTag(StarterProtocolType p)
        {
            switch (p)
            {
                case StarterProtocolType.Standard:            return "STANDARD · 初始";
                case StarterProtocolType.QuantumFinance:      return "FINANCE";
                case StarterProtocolType.LaserSniper:         return "LASER-SNIPER";
                case StarterProtocolType.SingularityCollapse: return "GRAVITY";
                case StarterProtocolType.HolographicLab:      return "HOLO-LAB";
                case StarterProtocolType.FragBlitz:           return "FRAG-BLITZ";
                case StarterProtocolType.QuantumGambler:      return "GAMBLER";
                default: return "STANDARD";
            }
        }

        public static string GetDesc(StarterProtocolType p)
        {
            switch (p)
            {
                case StarterProtocolType.Standard:            return "仅携带《基准脉冲 Lv.1》纯粹起步 · 自由演化任意流派";
                case StarterProtocolType.QuantumFinance:      return "初始 6$ + 普朗克剪刀\n稳健印钞发育";
                case StarterProtocolType.LaserSniper:         return "自带相位激光炮 Lv.1\n激光暴击伤害 +20%";
                case StarterProtocolType.SingularityCollapse: return "自带奇点发生器 Lv.1\n每回合额外 +1 黑洞";
                case StarterProtocolType.HolographicLab:      return "初始 4$ + 基准脉冲\n商店展示 4 张芯片";
                case StarterProtocolType.FragBlitz:           return "高频碎波器 + 链式爆竹\n贴身连珠炮爆破";
                case StarterProtocolType.QuantumGambler:      return "自带量子掷骰者 Lv.1\n商店每回合免费刷 1 次";
                default: return "";
            }
        }

        public static Color GetColor(StarterProtocolType p)
        {
            switch (p)
            {
                case StarterProtocolType.Standard:            return new Color(0.55f, 0.92f, 1.00f, 1f);
                case StarterProtocolType.QuantumFinance:      return new Color(0.32f, 1.00f, 0.64f, 1f);
                case StarterProtocolType.LaserSniper:         return new Color(0.28f, 0.96f, 1.00f, 1f);
                case StarterProtocolType.SingularityCollapse: return new Color(0.88f, 0.36f, 1.00f, 1f);
                case StarterProtocolType.HolographicLab:      return new Color(0.55f, 0.72f, 1.00f, 1f);
                case StarterProtocolType.FragBlitz:           return new Color(1.00f, 0.46f, 0.22f, 1f);
                case StarterProtocolType.QuantumGambler:      return new Color(1.00f, 0.84f, 0.24f, 1f);
                default: return Color.white;
            }
        }

        public static string GetUnlockHint(StarterProtocolType p)
        {
            switch (p)
            {
                case StarterProtocolType.QuantumFinance:      return "条件：单局持有金币达到 15$";
                case StarterProtocolType.LaserSniper:         return "条件：击败第 1 幕 Boss (R4)";
                case StarterProtocolType.SingularityCollapse: return $"条件：累计引爆黑洞 ({ProtocolUnlockManager.BlackHolesDetonated}/3)";
                case StarterProtocolType.HolographicLab:      return "条件：单回合倍率达到 x25";
                case StarterProtocolType.FragBlitz:           return "条件：达成 1 次 100% 全清";
                case StarterProtocolType.QuantumGambler:      return "条件：击败第 2 幕 Boss (R8)";
                default: return "默认解锁";
            }
        }
    }

    /// <summary>
    /// Persistent PlayerPrefs tracker for progressive Starter Protocol unlocks.
    /// Players begin with ONLY Standard (base_pulse) and unlock all 6 specialized protocols through gameplay feats!
    /// </summary>
    public static class ProtocolUnlockManager
    {
        private const string UnlockPrefix = "RS_ProtoUnlock_v1_";
        private const string BlackHoleCountKey = "RS_Stat_BH_Detonated_v1";

        public static int BlackHolesDetonated => PlayerPrefs.GetInt(BlackHoleCountKey, 0);

        public static bool IsUnlocked(StarterProtocolType p)
        {
            if (p == StarterProtocolType.Standard || p == StarterProtocolType.None) return true;
            return PlayerPrefs.GetInt(UnlockPrefix + (int)p, 0) == 1;
        }

        public static bool TryUnlock(StarterProtocolType p)
        {
            if (GameManager.Instance == null || GameManager.Instance.Phase != GamePhase.Playing) return false;
            if (IsUnlocked(p)) return false;
            PlayerPrefs.SetInt(UnlockPrefix + (int)p, 1);
            PlayerPrefs.Save();

            Vector2 center = WaveManager.Instance != null ? WaveManager.Instance.ArenaBounds.center : new Vector2(2.5f, 0f);
            if (FloatingTextPool.Instance != null)
                FloatingTextPool.Instance.SpawnText(center + Vector2.up * 2.2f, $"★ 解锁新协议：【{ProtocolInfo.GetTitle(p)}】!", new Color(1f, 0.90f, 0.30f, 1f), 1.32f, isHero: true);
            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlayNodePop(true);
            return true;
        }

        public static void RecordBlackHoleDetonated()
        {
            if (GameManager.Instance == null || GameManager.Instance.Phase != GamePhase.Playing) return;
            int count = BlackHolesDetonated + 1;
            PlayerPrefs.SetInt(BlackHoleCountKey, count);
            PlayerPrefs.Save();
            if (count >= 3) TryUnlock(StarterProtocolType.SingularityCollapse);
        }

        public static void CheckCoins(int coins)
        {
            if (coins >= 15) TryUnlock(StarterProtocolType.QuantumFinance);
        }

        public static void CheckMultiplier(float mult)
        {
            if (mult >= 25f) TryUnlock(StarterProtocolType.HolographicLab);
        }

        public static void NotifyFullClear()
        {
            TryUnlock(StarterProtocolType.FragBlitz);
            WeaponUnlockManager.TryUnlock("orbital_boomerang");
        }

        public static void NotifyBossCleared(int round)
        {
            if (round >= 4) TryUnlock(StarterProtocolType.LaserSniper);
            if (round >= 8) TryUnlock(StarterProtocolType.QuantumGambler);
            if (round >= 12) WeaponUnlockManager.TryUnlock("square_matrix");
            if (round >= 16) WeaponUnlockManager.TryUnlock("chord_tether");
            if (round >= 24) WeaponUnlockManager.TryUnlock("orbital_boomerang");
        }
    }

    /// <summary>
    /// Persistent unlock manager for Advanced Main Weapons (高级主武器).
    /// Basic Main Weapons are always unlocked; Advanced Main Weapons unlock via achievements / campaign milestones.
    /// </summary>
    public static class WeaponUnlockManager
    {
        private const string UnlockPrefix = "RS_AdvWeaponUnlock_v1_";

        public static readonly string[] AdvancedWeaponIds =
        {
            "square_matrix",
            "chord_tether",
            "orbital_boomerang"
        };

        public static bool IsAdvancedWeaponId(string id)
        {
            return id == "square_matrix" || id == "chord_tether" || id == "orbital_boomerang";
        }

        public static bool IsUnlocked(string id)
        {
            if (!IsAdvancedWeaponId(id)) return true;
            return PlayerPrefs.GetInt(UnlockPrefix + id, 0) == 1;
        }

        public static string GetDisplayName(string id)
        {
            switch (id)
            {
                case "square_matrix":     return "方波矩阵";
                case "chord_tether":      return "双点弦波";
                case "orbital_boomerang": return "轨道回旋镖";
                default:                  return id;
            }
        }

        public static string GetUnlockHint(string id)
        {
            switch (id)
            {
                case "square_matrix":     return "解锁条件：击败第 3 幕 Boss (R12)";
                case "chord_tether":      return "解锁条件：击败第 4 幕 Boss (R16)";
                case "orbital_boomerang": return "解锁条件：达成 1 次 100% 全清或无尽 R24";
                default:                  return "默认已解锁";
            }
        }

        public static bool TryUnlock(string id)
        {
            if (!IsAdvancedWeaponId(id)) return false;
            if (GameManager.Instance == null || GameManager.Instance.Phase != GamePhase.Playing) return false;
            if (IsUnlocked(id)) return false;

            PlayerPrefs.SetInt(UnlockPrefix + id, 1);
            PlayerPrefs.Save();

            Vector2 center = WaveManager.Instance != null ? WaveManager.Instance.ArenaBounds.center : new Vector2(2.5f, 0f);
            if (FloatingTextPool.Instance != null)
                FloatingTextPool.Instance.SpawnText(center + Vector2.up * 2.6f, $"✦ 解锁高级主武器：【{GetDisplayName(id)}】!", new Color(0.82f, 0.45f, 1.00f, 1f), 1.38f, isHero: true);
            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlayNodePop(true);
            return true;
        }

        public static void UnlockAllForTesting()
        {
            for (int i = 0; i < AdvancedWeaponIds.Length; i++)
                PlayerPrefs.SetInt(UnlockPrefix + AdvancedWeaponIds[i], 1);
            PlayerPrefs.Save();
        }
    }

    public static class ConsumableInfo
    {
        public static ConsumableType RollRandom()
        {
            ConsumableType[] all =
            {
                ConsumableType.PhaseFold,
                ConsumableType.SingularityDrop,
                ConsumableType.HarmonicBoost,
                ConsumableType.OverclockRefill
            };
            return all[Random.Range(0, all.Length)];
        }

        public static string GetTitle(ConsumableType c)
        {
            switch (c)
            {
                case ConsumableType.PhaseFold:       return "相位折叠";
                case ConsumableType.SingularityDrop: return "奇点空投";
                case ConsumableType.HarmonicBoost:   return "谐波增幅";
                case ConsumableType.OverclockRefill: return "超频充能";
                default: return "";
            }
        }

        public static string GetShortTag(ConsumableType c)
        {
            switch (c)
            {
                case ConsumableType.PhaseFold:       return "FOLD";
                case ConsumableType.SingularityDrop: return "DROP";
                case ConsumableType.HarmonicBoost:   return "AMP!";
                case ConsumableType.OverclockRefill: return "REFL";
                default: return "";
            }
        }

        public static string GetDesc(ConsumableType c)
        {
            switch (c)
            {
                case ConsumableType.PhaseFold:       return "所有活跃波纹半径\n重置二次扩张";
                case ConsumableType.SingularityDrop: return "下次点击额外空投\n1 颗黑洞并引爆";
                case ConsumableType.HarmonicBoost:   return "下次主波威力 ×2\n半径 +30%";
                case ConsumableType.OverclockRefill: return "仅 Boss 关可用：立刻刷新\n护卫节点群（2 棱镜 + 1 谐振）";
                default: return "";
            }
        }

        public static int GetCost(ConsumableType c)
        {
            return (c == ConsumableType.SingularityDrop || c == ConsumableType.OverclockRefill) ? 3 : 2;
        }

        public static Color GetColor(ConsumableType c)
        {
            switch (c)
            {
                case ConsumableType.PhaseFold:       return new Color(0.30f, 0.92f, 1.00f, 1f);
                case ConsumableType.SingularityDrop: return new Color(0.95f, 0.34f, 1.00f, 1f);
                case ConsumableType.HarmonicBoost:   return new Color(1.00f, 0.80f, 0.22f, 1f);
                case ConsumableType.OverclockRefill: return new Color(0.32f, 1.00f, 0.72f, 1f);
                default: return Color.white;
            }
        }
    }
}

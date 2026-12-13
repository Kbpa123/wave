using System;
using System.Collections.Generic;
using UnityEngine;

namespace ResonanceStorm
{
    /// <summary>
    /// Manages all 20 v3.0 5-Archetype Mod Chips (Mk.I -> Mk.II -> Mk.III star-merge)
    /// AND 5 Vampire-Survivors-style Legendary Evolution Artifacts (2 x Mk.III -> 1 Artifact).
    /// </summary>
    public class ModManager : MonoBehaviour
    {
        public static ModManager Instance { get; private set; }

        public const int MaxSlots = 6; // Supports 5 default slots + 1 Singularity Decoder Grand Prize slot!
        public int CurrentSlotCap { get; private set; } = 5;
        public const int MaxBaseTier = 10;
        public IReadOnlyList<IWaveMod> ActiveMods => _activeMods;

        private readonly List<IWaveMod> _activeMods = new List<IWaveMod>(MaxSlots);
        private float _overclockPityBonus;
        public bool IsBasePulseReplaced { get; private set; }

        // Legacy Blueprint persistence from THE BIG CRUNCH honorary ending!
        private const string LegacyBlueprintKey = "RS_Legacy_Blueprint_Id_v1";
        public static string LegacyBlueprintId
        {
            get => PlayerPrefs.GetString(LegacyBlueprintKey, "");
            set { PlayerPrefs.SetString(LegacyBlueprintKey, value ?? ""); PlayerPrefs.Save(); }
        }

        public float CurrentOverclockSuccessRate => Mathf.Clamp(0.50f + _overclockPityBonus, 0.50f, 0.85f);

        // Full 23 Mod Chips (Base Starter Main Weapon + 5 Extreme Archetypes + 2 Gambler Chips)
        private static readonly Func<IWaveMod>[] BaseCardFactories =
        {
            // 初始主武器 #0（被其他主武器覆盖后永久移出卡池）
            () => new BasePulseMod(),
            // 流派 A：微观爆破流（贴身连珠炮 / 印钞绞肉机）
            () => new PlanckShearMod(),
            () => new HighFreqFragmenterMod(),
            () => new ChainCrackerMod(),
            () => new CapitalOverdriveMod(),
            // 流派 B：蓄能激光流（全屏贯穿反射激光 / Boss 狙击手）
            () => new PhaseLaserMod(),
            () => new FocusLensMod(),
            () => new OverclockCapacitorMod(),
            () => new FinalVerdictMod(),
            // 流派 C：奇点内吸流（延迟蓄力黑洞 / 跨孤岛一锅端）
            () => new GravityWellMod(),
            () => new EventHorizonMod(),
            () => new AccretionResonanceMod(),
            () => new ChainSingularityMod(),
            // 流派 D：纯净干涉流（无伤波纹电网 / 全屏几何交响）
            () => new PhaseInterferometerMod(),
            () => new EchoChamberMod(),
            () => new SuperconductWeaveMod(),
            () => new HolographicCavityMod(),
            // 流派 E：棱镜生态流（节点增殖 / 接力电网永动机）
            () => new QuantumEntangleMod(),
            () => new StardustIncubatorMod(),
            () => new OpticMultiplierMod(),
            () => new SupernovaRefractionMod(),
            // 高波动赌徒外挂组件
            () => new GlassResonatorMod(),
            () => new QuantumDiceMod(),
            // 高级主武器（通过成就 / 战役解锁，基础形态朴素，神器极炫）
            () => new SquareMatrixMod(),
            () => new ChordTetherMod(),
            () => new OrbitalBoomerangMod()
        };

        // 9 Legendary Evolution Artifacts (6 Basic + 3 Advanced Main Weapon Artifacts)
        private static readonly Func<IWaveMod>[] EvolutionFactories =
        {
            () => new EvoPrimordialPulseMod(),
            () => new EvoInfiniteCavityMod(),
            () => new EvoGatlingStormMod(),
            () => new EvoSingularityHeartMod(),
            () => new EvoSupernovaPrismMod(),
            () => new EvoFinalSymphonyMod(),
            () => new EvoTesseractArrayMod(),
            () => new EvoCelestialHarpMod(),
            () => new EvoBinaryCoronaMod()
        };

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            ClearMods();
            if (Instance == this) Instance = null;
        }

        public bool CanAddNewSlot => _activeMods.Count < CurrentSlotCap;

        public void ExpandSlotCap()
        {
            if (CurrentSlotCap < MaxSlots)
            {
                CurrentSlotCap++;
                GameEvents.RaiseModsChanged();
            }
        }

        public void ResetRunSlotCap()
        {
            CurrentSlotCap = 5;
            _overclockPityBonus = 0f;
            IsBasePulseReplaced = false;
        }

        /// <summary>
        /// Returns the replaceable starter Main Weapon (only base_pulse can be overwritten with level inheritance).
        /// All other Main Weapons (Laser, FRAG, Implosion) NEVER overwrite each other and stack in separate slots!
        /// </summary>
        public IWaveMod GetEquippedMainWeapon(out int slotIndex)
        {
            for (int i = 0; i < _activeMods.Count; i++)
            {
                if (_activeMods[i] != null && _activeMods[i].Id == "base_pulse")
                {
                    slotIndex = i;
                    return _activeMods[i];
                }
            }
            slotIndex = -1;
            return null;
        }

        public IWaveMod FindModById(string id)
        {
            for (int i = 0; i < _activeMods.Count; i++)
                if (_activeMods[i].Id == id && !_activeMods[i].IsDecohered) return _activeMods[i];
            return null;
        }

        public int GetModSlotIndex(string id)
        {
            for (int i = 0; i < _activeMods.Count; i++)
                if (_activeMods[i].Id == id) return i;
            return -1;
        }

        public int GetModTier(string id)
        {
            var m = FindModById(id);
            return m != null ? m.Tier : 0;
        }

        public int CountModById(string id) => GetModTier(id);

        public bool CanAcquireMod(IWaveMod mod)
        {
            if (mod == null) return false;
            if (mod.IsEvolution)
                return FindModById(mod.Id) == null && IsEvolutionReady(mod);

            if (mod.Id == "base_pulse" && IsBasePulseReplaced) return false;

            var existing = FindModById(mod.Id);
            if (existing != null) return existing.Tier < MaxBaseTier;

            if (mod.IsMainWeapon)
            {
                var curMain = GetEquippedMainWeapon(out _);
                if (curMain != null)
                    return !curMain.IsEvolution; // Can replace base main weapon in-place even if slots are full!
            }

            return _activeMods.Count < CurrentSlotCap;
        }

        public bool CanAcquireMod(string id) => CanAcquireMod(CreateModById(id));

        public bool IsEvolutionReady(IWaveMod evo)
        {
            if (evo == null || !evo.IsEvolution) return false;
            if (FindModById(evo.Id) != null) return false;
            return GetModTier(evo.RecipeModA) >= MaxBaseTier && GetModTier(evo.RecipeModB) >= MaxBaseTier;
        }

        public bool HasGravityWell => GetModTier("gravity_well") > 0 || FindModById("evo_singularity_heart") != null;

        public bool AddOrUpgradeMod(IWaveMod mod, out int targetSlotIndex, out bool wasUpgrade)
        {
            targetSlotIndex = -1;
            wasUpgrade = false;
            if (mod == null) return false;

            if (mod.IsEvolution)
            {
                if (!IsEvolutionReady(mod)) return false;

                int idxA = GetModSlotIndex(mod.RecipeModA);
                int idxB = GetModSlotIndex(mod.RecipeModB);
                int hi = Mathf.Max(idxA, idxB);
                int lo = Mathf.Min(idxA, idxB);
                _activeMods[hi].Detach();
                _activeMods.RemoveAt(hi);
                _activeMods[lo].Detach();
                _activeMods.RemoveAt(lo);

                if (mod.Id == "evo_primordial_pulse") IsBasePulseReplaced = true;

                mod.Tier = 11;
                int insertAt = Mathf.Clamp(lo, 0, _activeMods.Count);
                _activeMods.Insert(insertAt, mod);
                mod.Attach();

                targetSlotIndex = insertAt;
                wasUpgrade = true;
                GameEvents.RaiseModsChanged();
                return true;
            }

            int existingIdx = GetModSlotIndex(mod.Id);
            if (existingIdx >= 0)
            {
                var existing = _activeMods[existingIdx];
                if (existing.Tier >= MaxBaseTier) return false;
                existing.Tier = Mathf.Min(MaxBaseTier, existing.Tier + 1);
                targetSlotIndex = existingIdx;
                wasUpgrade = true;
                GameEvents.RaiseModsChanged();
                return true;
            }

            // Main Weapon Replacement + Lossless Level Inheritance!
            if (mod.IsMainWeapon)
            {
                var curMain = GetEquippedMainWeapon(out int mainIdx);
                if (curMain != null && curMain.Id != mod.Id)
                {
                    if (curMain.IsEvolution) return false;
                    if (curMain.Id == "base_pulse") IsBasePulseReplaced = true;

                    int inheritedTier = Mathf.Clamp(Mathf.Max(curMain.Tier, mod.Tier), 1, MaxBaseTier);
                    bool inheritedCoating = curMain.HasAntimatterCoating;
                    curMain.Detach();

                    mod.Tier = inheritedTier;
                    mod.HasAntimatterCoating = inheritedCoating;
                    _activeMods[mainIdx] = mod;
                    mod.Attach();

                    targetSlotIndex = mainIdx;
                    wasUpgrade = true;
                    GameEvents.RaiseModsChanged();
                    return true;
                }
                if (mod.Id != "base_pulse") IsBasePulseReplaced = true;
            }

            if (_activeMods.Count >= CurrentSlotCap) return false;
            mod.Tier = Mathf.Clamp(mod.Tier, 1, MaxBaseTier);
            _activeMods.Add(mod);
            mod.Attach();
            targetSlotIndex = _activeMods.Count - 1;
            GameEvents.RaiseModsChanged();
            return true;
        }

        /// <summary>
        /// Shop 【薛定谔超频仪 (Quantum Overclocker)】:
        /// 50% (+15% pity/fail): free +1 star (or Antimatter Coating x1.4 on Mk.III)
        /// 35%: wave function did not collapse (+15% next success chance)
        /// 15%: decoherence shatter -> destroys chip & pays +6$ insurance!
        /// </summary>
        public bool TryQuantumOverclock(out string message, out Color msgColor)
        {
            message = "暂无可超频的已装备芯片！";
            msgColor = Color.white;
            if (_activeMods.Count == 0) return false;

            int idx = UnityEngine.Random.Range(0, _activeMods.Count);
            IWaveMod target = _activeMods[idx];

            float roll = UnityEngine.Random.value;
            float successChance = CurrentOverclockSuccessRate;
            const float destroyChance = 0.15f;

            if (roll < successChance)
            {
                _overclockPityBonus = 0f;
                if (!target.IsEvolution && target.Tier < MaxBaseTier)
                {
                    target.Tier++;
                    message = $"★ 量子跃迁！【{target.DisplayName}】免费升至 {WaveModBase.GetTierLabel(target.Tier)}！";
                }
                else
                {
                    target.HasAntimatterCoating = true;
                    message = $"★ 反物质镀层！【{target.DisplayName}】获得全伤 ×1.4 镀层！";
                }
                msgColor = new Color(1f, 0.88f, 0.25f, 1f);
                GameEvents.RaiseModsChanged();
                return true;
            }
            else if (roll >= 1f - destroyChance)
            {
                if (target.IsMainWeapon)
                {
                    // Main Weapon cannot be deleted by Overclocker: drops 1 level (min Lv.1) + 4$ compensation instead!
                    target.Tier = Mathf.Max(1, target.Tier - 1);
                    if (GameManager.Instance != null) GameManager.Instance.AddCoins(4);
                    message = $"💥 退相干过载！主武器【{target.DisplayName}】降为 {WaveModBase.GetTierLabel(target.Tier)}，赔付 4$！";
                }
                else
                {
                    string lostName = target.DisplayName;
                    target.Detach();
                    _activeMods.RemoveAt(idx);
                    if (GameManager.Instance != null) GameManager.Instance.AddCoins(6);
                    message = $"💥 退相干损毁！【{lostName}】碎裂消失，获赔 6$ 保险金！";
                }
                msgColor = new Color(1f, 0.32f, 0.38f, 1f);
                GameEvents.RaiseModsChanged();
                return true;
            }
            else
            {
                _overclockPityBonus = Mathf.Min(0.35f, _overclockPityBonus + 0.15f);
                message = $"波函数未坍缩（无事发生，下次成功率升至 {Mathf.RoundToInt(CurrentOverclockSuccessRate * 100f)}%）";
                msgColor = new Color(0.45f, 0.88f, 1f, 1f);
                return true;
            }
        }

        /// <summary>Endless Round 21+ Entropy II: temporarily decoheres 1 random equipped Mod for the Boss round.</summary>
        public string ApplyBossEntropyDecoherence()
        {
            ClearEntropyDecoherence();
            if (_activeMods.Count == 0) return null;
            int idx = UnityEngine.Random.Range(0, _activeMods.Count);
            var mod = _activeMods[idx];
            mod.IsDecohered = true;
            mod.Detach();
            GameEvents.RaiseModsChanged();
            return mod.DisplayName;
        }

        public void ClearEntropyDecoherence()
        {
            bool changed = false;
            for (int i = 0; i < _activeMods.Count; i++)
            {
                if (_activeMods[i].IsDecohered)
                {
                    _activeMods[i].IsDecohered = false;
                    _activeMods[i].Attach();
                    changed = true;
                }
            }
            if (changed) GameEvents.RaiseModsChanged();
        }

        public double GetAntimatterCoatingFactor()
        {
            double f = 1.0;
            for (int i = 0; i < _activeMods.Count; i++)
            {
                if (!_activeMods[i].IsDecohered && _activeMods[i].HasAntimatterCoating)
                    f *= 1.40;
                if (!_activeMods[i].IsDecohered && !string.IsNullOrEmpty(LegacyBlueprintId) && _activeMods[i].Id == LegacyBlueprintId)
                    f *= 1.25; // Legacy Blueprint permanent golden aura!
            }
            return f;
        }

        public float GetGlassResonatorMultiplier()
        {
            int t = GetModTier("glass_resonator");
            return t > 0 ? (1.22f + (t - 1) * 0.08f) : 0f;
        }

        public int GetQuantumDiceSupernovaMinRoll()
        {
            int t = GetModTier("quantum_dice");
            if (t <= 0) return 99;
            return t <= 4 ? 6 : (t <= 8 ? 5 : 4);
        }

        public bool AddMod(IWaveMod mod) => AddOrUpgradeMod(mod, out _, out _);

        public void ClearMods()
        {
            for (int i = 0; i < _activeMods.Count; i++)
                _activeMods[i].Detach();
            _activeMods.Clear();
            GameEvents.RaiseModsChanged();
        }

        public IWaveMod CreateModById(string id)
        {
            for (int i = 0; i < BaseCardFactories.Length; i++)
            {
                var inst = BaseCardFactories[i]();
                if (inst.Id == id) return inst;
            }
            for (int i = 0; i < EvolutionFactories.Length; i++)
            {
                var inst = EvolutionFactories[i]();
                if (inst.Id == id) return inst;
            }
            return null;
        }

        public List<IWaveMod> RollShopOffers(int count = 3)
        {
            var offers = new List<IWaveMod>(count);

            for (int i = 0; i < EvolutionFactories.Length && offers.Count < count; i++)
            {
                var evo = EvolutionFactories[i]();
                if (IsEvolutionReady(evo))
                    offers.Add(evo);
            }

            var curMain = GetEquippedMainWeapon(out _);
            var ownedUpgrades = new List<IWaveMod>(MaxSlots);
            var pool = new List<IWaveMod>(BaseCardFactories.Length);
            for (int i = 0; i < BaseCardFactories.Length; i++)
            {
                var candidate = BaseCardFactories[i]();
                if (candidate.IsAdvancedWeapon && !WeaponUnlockManager.IsUnlocked(candidate.Id)) continue;
                if (candidate.Id == "base_pulse" && IsBasePulseReplaced) continue;
                // Don't re-offer a base weapon whose Artifact you already evolved!
                if (candidate.Id == "high_freq_frag" && FindModById("evo_gatling_storm") != null) continue;
                if (candidate.Id == "phase_laser" && FindModById("evo_final_symphony") != null) continue;
                if (candidate.Id == "gravity_well" && FindModById("evo_singularity_heart") != null) continue;
                if (candidate.Id == "square_matrix" && FindModById("evo_tesseract_array") != null) continue;
                if (candidate.Id == "chord_tether" && FindModById("evo_celestial_harp") != null) continue;
                if (candidate.Id == "orbital_boomerang" && FindModById("evo_binary_corona") != null) continue;

                int ownedTier = GetModTier(candidate.Id);
                if (ownedTier >= MaxBaseTier) continue;
                if (ownedTier > 0)
                {
                    candidate.Tier = ownedTier + 1;
                    ownedUpgrades.Add(candidate);
                }
                else if (candidate.IsMainWeapon && curMain != null && curMain.Id != candidate.Id)
                {
                    // Preview inherited level when offering an alternate Main Weapon!
                    candidate.Tier = Mathf.Clamp(curMain.Tier, 1, MaxBaseTier);
                }
                pool.Add(candidate);
            }

            // Moderate upgrade appearance rate (~30%) so reaching Lv.10 requires deliberate economy management!
            if (ownedUpgrades.Count > 0 && offers.Count < count && UnityEngine.Random.value < 0.30f)
            {
                var pick = ownedUpgrades[UnityEngine.Random.Range(0, ownedUpgrades.Count)];
                offers.Add(pick);
                pool.Remove(pick);
            }

            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            for (int i = 0; i < pool.Count && offers.Count < count; i++)
                offers.Add(pool[i]);

            return offers;
        }

        // ---------------------------------------------------------------------
        // Unified Real-Time Stat Queries (Smooth Lv.1 ~ Lv.10 incremental scaling)
        // ---------------------------------------------------------------------

        public bool HasPrimordialPulse => FindModById("evo_primordial_pulse") != null;

        // Advanced Main Weapon Queries
        public bool HasTesseractArray => FindModById("evo_tesseract_array") != null;
        public bool HasSquareMatrix => HasTesseractArray || GetModTier("square_matrix") > 0;
        public float GetSquareMatrixRadius()
        {
            if (HasTesseractArray) return 5.4f;
            int t = GetModTier("square_matrix");
            return t > 0 ? (3.1f + (t - 1) * 0.24f) : 3.1f;
        }
        public float GetSquareMatrixPower()
        {
            if (HasTesseractArray) return 5.2f;
            int t = GetModTier("square_matrix");
            return t > 0 ? (1.30f + (t - 1) * 0.20f) : 1.30f;
        }

        public bool HasCelestialHarp => FindModById("evo_celestial_harp") != null;
        public bool HasChordTether => HasCelestialHarp || GetModTier("chord_tether") > 0;
        public float GetChordSweepHalfWidth()
        {
            if (HasCelestialHarp) return 2.85f;
            int t = GetModTier("chord_tether");
            return t > 0 ? (1.35f + (t - 1) * 0.11f) : 1.35f;
        }
        public float GetChordPower()
        {
            if (HasCelestialHarp) return 4.6f;
            int t = GetModTier("chord_tether");
            return t > 0 ? (1.45f + (t - 1) * 0.22f) : 1.45f;
        }

        public bool HasBinaryCorona => FindModById("evo_binary_corona") != null;
        public bool HasOrbitalBoomerang => HasBinaryCorona || GetModTier("orbital_boomerang") > 0;
        public int GetBoomerangPulseCount()
        {
            if (HasBinaryCorona) return 6;
            int t = GetModTier("orbital_boomerang");
            return t > 0 ? (4 + (t - 1) / 3) : 4;
        }
        public float GetBoomerangPower()
        {
            if (HasBinaryCorona) return 3.2f;
            int t = GetModTier("orbital_boomerang");
            return t > 0 ? (1.15f + (t - 1) * 0.18f) : 1.15f;
        }

        public float GetBasePulseRadius()
        {
            if (HasPrimordialPulse) return 9.5f;
            int t = GetModTier("base_pulse");
            return t > 0 ? (3.0f + (t - 1) * 0.22f) : 3.0f;
        }

        public float GetBasePulsePower()
        {
            if (HasPrimordialPulse) return 8.5f;
            int t = GetModTier("base_pulse");
            return t > 0 ? (0.85f + (t - 1) * 0.18f) : 0.85f;
        }

        public int GetPrimaryBurstCount()
        {
            if (FindModById("evo_gatling_storm") != null) return 6;
            if (FindModById("evo_final_symphony") != null) return 4;
            int fragTier = GetModTier("high_freq_frag");
            if (fragTier > 0) return 3 + (fragTier - 1) / 3; // Lv.1-3: 3, Lv.4-6: 4, Lv.7-9: 5, Lv.10: 6
            return 1;
        }

        public bool IsPrimaryBurstMicro()
        {
            return FindModById("evo_gatling_storm") != null || GetModTier("high_freq_frag") > 0;
        }

        public float GetChainCrackerChance()
        {
            int t = GetModTier("chain_cracker");
            return t > 0 ? Mathf.Min(1.0f, 0.45f + (t - 1) * 0.06f) : 0f;
        }

        public bool HasPhaseLaser => GetModTier("phase_laser") > 0 || FindModById("evo_final_symphony") != null;

        public float GetPhaseLaserBasePower()
        {
            if (FindModById("evo_final_symphony") != null) return 9.5f;
            int t = GetModTier("phase_laser");
            return t > 0 ? (2.2f + (t - 1) * 0.55f) : 0f;
        }

        public int GetPhaseLaserMaxBounces()
        {
            if (GameManager.Instance != null &&
                (GameManager.Instance.ActiveBossArchetype == BossArchetype.InsulatedSingularity ||
                 GameManager.Instance.ActiveBossAnomaly == BossAnomalyType.InsulatingBoundary))
                return 0;

            int t = GetModTier("phase_laser");
            int bounces = FindModById("evo_final_symphony") != null ? 5 : (t > 0 ? (1 + t / 3) : 0); // Lv.1-2:1, Lv.3-5:2, Lv.6-8:3, Lv.9-10:4
            if (GameManager.Instance != null && GameManager.Instance.Round >= 17)
                bounces = Mathf.Max(0, bounces - 1);
            return bounces;
        }

        public bool HasFocusLens => GetModTier("focus_lens") > 0;

        public float GetFocusLensPowerPerHit()
        {
            int t = GetModTier("focus_lens");
            return t > 0 ? (0.60f + (t - 1) * 0.35f) : 0f;
        }

        public bool HasPhaseInterferometer => GetModTier("phase_interferometer") > 0;

        public bool HasOpticArmorPiercing => GetModTier("optic_multiplier") >= 5 || FindModById("evo_supernova_prism") != null;

        public float GetGravityPullRadius()
        {
            if (FindModById("evo_singularity_heart") != null) return 7.2f;
            int t = GetModTier("gravity_well");
            return t > 0 ? (3.6f + (t - 1) * 0.35f) : 0f;
        }

        public float GetSingularityClampWindow()
        {
            int t = GetModTier("event_horizon");
            float baseWin = t > 0 ? (0.55f + (t - 1) * 0.10f) : 0.28f;
            if (FindModById("evo_singularity_heart") != null) baseWin = Mathf.Max(baseWin, 1.45f);
            baseWin += MetaUpgradeManager.SingularityWindowBonus;
            return baseWin;
        }

        public float GetSingularityMultFactor()
        {
            int t = GetModTier("event_horizon");
            float mult = t > 0 ? (2.0f + (t - 1) * 0.22f) : 2.0f;
            if (FindModById("evo_singularity_heart") != null) mult = Mathf.Max(mult, 2.4f);
            return mult;
        }

        public bool HasChainSingularity => GetModTier("chain_singularity") > 0 || FindModById("evo_singularity_heart") != null;

        public float GetChainSingularityBonusMult()
        {
            int t = GetModTier("chain_singularity");
            float m = t > 0 ? (1.10f + (t - 1) * 0.04f) : 1.0f;
            if (FindModById("evo_singularity_heart") != null) m = Mathf.Max(m, 1.45f);
            return m;
        }

        public int GetAccretionScorePerNode()
        {
            int t = GetModTier("accretion_resonance");
            int s = t > 0 ? (100 + (t - 1) * 55) : 0;
            if (FindModById("evo_singularity_heart") != null) s = Mathf.Max(s, 550);
            return s;
        }

        public float GetQuantumEntangleChance()
        {
            if (FindModById("evo_supernova_prism") != null) return 0.90f;
            int t = GetModTier("quantum_entangle");
            return t > 0 ? Mathf.Min(0.90f, 0.32f + (t - 1) * 0.06f) : 0f;
        }

        public float GetPrismSecondaryRadiusRatio()
        {
            if (FindModById("evo_supernova_prism") != null) return 1.45f;
            int t = GetModTier("optic_multiplier");
            return t > 0 ? (0.82f + (t - 1) * 0.065f) : 0.55f;
        }

        public float GetStardustPrismChance()
        {
            if (FindModById("evo_supernova_prism") != null) return 0.85f;
            int t = GetModTier("stardust_incubator");
            return t > 0 ? Mathf.Min(0.75f, 0.20f + (t - 1) * 0.055f) : 0f;
        }

        public float GetAmplifierMultBonus()
        {
            int t = GetModTier("resonance_overload");
            return t > 0 ? (3f + (t - 1) * 1.2f) : 2f;
        }

        public float GetAllInScoreFactor()
        {
            int t = GetModTier("all_in");
            return t > 0 ? (1.6f + (t - 1) * 0.25f) : 1.0f;
        }

        public float GetFinalVerdictPerNodeBonus()
        {
            int t = GetModTier("final_verdict");
            return t > 0 ? (0.12f + (t - 1) * 0.06f) : 0f;
        }

        public float GetOverclockCapacitorMultiplier()
        {
            int t = GetModTier("overclock_capacitor");
            return t > 0 ? (1.50f + (t - 1) * 0.18f) : 1.0f;
        }

        public float GetOverclockCapacitorPowerBonus()
        {
            int t = GetModTier("overclock_capacitor");
            return t > 0 ? (1.2f + (t - 1) * 0.55f) : 0f;
        }

        /// <summary>Real-time Capital Overdrive (CAPTL) multiplier applied to node scores AND Boss laser damage!</summary>
        public double GetCapitalOverdriveRealtimeFactor(int coins)
        {
            if (coins < 10) return 1.0;
            int t = GetModTier("capital_overdrive");
            if (t <= 0) return 1.0;
            double perTen = 1.05 + (t - 1) * 0.012;
            int stacks = Mathf.Min(20, coins / 10);
            return Math.Pow(perTen, stacks);
        }

        public float GetWaveRadiusScalePreview()
        {
            if (FindModById("evo_infinite_cavity") != null) return 2.0f;
            int t = GetModTier("superconduct_weave");
            return t > 0 ? (1f + 0.20f + (t - 1) * 0.08f) : 1.0f;
        }
    }
}

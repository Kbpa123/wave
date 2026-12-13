using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ResonanceStorm
{
    public enum GamePhase
    {
        Title,
        ProtocolSelect,
        Playing,
        Decoder,
        Shop,
        Victory,
        BigCrunch,
        GameOver
    }

    /// <summary>
    /// Orchestrates the v2.0 roguelike 3-Act / 9-Round + Endless loop, double-precision scoring,
    /// Boss Anomalies, Starter Protocols, Consumables, Mod cast overrides, and settlement.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public const int MaxConsumables = 2;
        public const int MaxRechargesFarming = 5;
        public const int MaxRechargesBoss = 12;

        public GamePhase Phase { get; private set; } = GamePhase.Title;
        public int Round { get; private set; } = 1;
        public int CurrentAct => (CampaignManager.Instance != null && CampaignManager.Instance.IsCampaignActive)
            ? CampaignManager.Instance.CurrentLevel.Sector
            : (Round > 0 ? ((Round - 1) / 4) + 1 : 1);
        public bool IsEliteRound => (CampaignManager.Instance != null && CampaignManager.Instance.IsCampaignActive)
            ? false
            : (Round > 0 && (Round % 4 == 3));
        public bool IsBossRound => (CampaignManager.Instance != null && CampaignManager.Instance.IsCampaignActive)
            ? CampaignManager.Instance.CurrentLevel.IsBossLevel
            : (Round > 0 && (Round % 4 == 0));
        public bool IsEndlessMode { get; private set; }

        public BossAnomalyType ActBossAnomaly { get; private set; } = BossAnomalyType.None;
        public BossAnomalyType ActiveBossAnomaly => IsBossRound ? ActBossAnomaly : BossAnomalyType.None;

        public BossArchetype ActBossArchetype => (CampaignManager.Instance != null && CampaignManager.Instance.IsCampaignActive)
            ? CampaignManager.Instance.CurrentLevel.BossArchetype
            : (Round > 0 ? BossCatalog.GetActBoss(CurrentAct) : BossArchetype.None);
        public BossArchetype ActiveBossArchetype => IsBossRound ? ActBossArchetype : BossArchetype.None;

        public StarterProtocolType ActiveProtocol { get; private set; } = StarterProtocolType.None;

        public double RoundScore { get; private set; }
        public double TotalScore { get; private set; }
        public double TargetScore { get; private set; } = 300;
        public float Multiplier { get; private set; } = 1f;
        public float PeakMultiplier { get; private set; } = 1f;
        public int MaxClicks { get; private set; } = 3;
        public int ClicksRemaining { get; private set; } = 3;
        public int Coins { get; private set; } = 0;

        public IReadOnlyList<ConsumableType> Consumables => _consumables;
        public bool IsSingularityDropArmed => _armedSingularityDrop;
        public bool IsHarmonicBoostArmed => _armedHarmonicBoost;
        public bool IsCapacitorCharged => _capacitorCharged;

        public Camera mainCamera;

        private readonly List<ConsumableType> _consumables = new List<ConsumableType>(MaxConsumables);
        private int _pendingGravityWells;
        private int _pendingBurstCasts;
        private float _settleDelayTimer;
        private bool _roundSettling;
        private bool _targetClearedThisRound;
        private bool _fullClearedThisRound;
        private int _linkTimeTierTriggered;
        private Vector2 _lastComboWorldPos = new Vector2(2.5f, 0f);

        // Armed consumable, Overclock Capacitor & v4.0 Resonance Recharge states
        private bool _armedSingularityDrop;
        private bool _armedHarmonicBoost;
        private bool _pulseInFlight;
        private bool _majorNodeDetonatedThisPulse;
        private bool _capacitorCharged;
        private int _pulseComboCounter;
        private int _comboSinceLastRecharge;
        private int _rechargesThisRound;
        private double _pulseDamageAccum;
        private float _maxWaveLoadTimer;
        private bool _isLaserDragging;
        private Vector2 _laserDragOrigin;
        private int _initialNodesThisRound;
        private int _nodesClearedThisRound;
        private bool _fullClearSequencePlaying;
        private int _overchargedPulsesCount;

        private void Awake()
        {
            Instance = this;
            GameEvents.OnWaveIntersect += HandleTrackIntersectPos;
        }

        private void OnDestroy()
        {
            GameEvents.OnWaveIntersect -= HandleTrackIntersectPos;
            if (Instance == this) Instance = null;
        }

        private void HandleTrackIntersectPos(Vector2 point, WaveInstance a, WaveInstance b)
        {
            _lastComboWorldPos = point;
        }

        public void RecordActionFocalPoint(Vector2 worldPos)
        {
            _lastComboWorldPos = worldPos;
        }

        public void NotifyMajorNodeDetonated()
        {
            _majorNodeDetonatedThisPulse = true;
        }

        /// <summary>
        /// Core Loop — Resonance Recharge (连击回能):
        /// Progressive combo threshold (8 -> 12 -> 18) OR any Black Hole detonation grants +1 PULSE!
        /// - Farming: up to +5 recharges/round
        /// - Boss: up to +12 recharges/round
        /// - Endless (R21+): UNLIMITED recharges as long as you keep chaining!
        /// </summary>
        public void NotifyChainHitForRecharge(bool isSingularity, Vector2 worldPos)
        {
            if (Phase != GamePhase.Playing) return;
            if (TutorialManager.Instance != null && TutorialManager.Instance.IsActive) return;

            if (isSingularity && CampaignManager.Instance != null && CampaignManager.Instance.IsCampaignActive)
                CampaignManager.Instance.NotifyMajorDisruption();

            if (CampaignManager.Instance != null && CampaignManager.Instance.IsCampaignActive && !CampaignManager.Instance.IsComboRechargeEnabled())
                return;

            _nodesClearedThisRound++;
            _pulseComboCounter++;
            _comboSinceLastRecharge++;

            int maxRecharges = (IsEndlessMode || Round >= 21) ? int.MaxValue
                : (IsBossRound ? MaxRechargesBoss : MaxRechargesFarming);
            if (_rechargesThisRound >= maxRecharges) return;

            int neededCombo = _rechargesThisRound < 3 ? 8 : (_rechargesThisRound < 6 ? 12 : 18);
            bool triggerCombo = _comboSinceLastRecharge >= neededCombo;

            if (triggerCombo || isSingularity)
            {
                if (triggerCombo) _comboSinceLastRecharge -= neededCombo;
                _rechargesThisRound++;
                GrantBonusPulse(1, bypassCap: true);
                if (FloatingTextPool.Instance != null)
                {
                    string reason = isSingularity
                        ? "SINGULARITY +1 PULSE!"
                        : $"{neededCombo}-COMBO +1 PULSE!";
                    FloatingTextPool.Instance.SpawnText(worldPos + Vector2.up * 0.95f, reason, new Color(0.28f, 1.00f, 0.85f, 1f), 1.16f, isHero: true);
                }
                if (AudioSynthManager.Instance != null)
                    AudioSynthManager.Instance.PlayNodePop(true);
            }
        }

        public void GrantBonusPulse(int amount, bool bypassCap = true)
        {
            if (amount <= 0) return;
            int cap = bypassCap ? 16 : MaxClicks;
            ClicksRemaining = Mathf.Min(cap, ClicksRemaining + amount);
            if (ClicksRemaining > MaxClicks) MaxClicks = Mathf.Min(8, ClicksRemaining);
            GameEvents.RaiseClicksChanged(ClicksRemaining, MaxClicks);
        }

        /// <summary>Punishment drain (e.g. VolatileMine hit directly by Primary Wave).</summary>
        public void DrainPulse(int amount = 1)
        {
            if (amount <= 0) return;
            ClicksRemaining = Mathf.Max(0, ClicksRemaining - amount);
            GameEvents.RaiseClicksChanged(ClicksRemaining, MaxClicks);
        }

        public void GrantCampaignBonusPulses(int bonus) => GrantBonusPulse(bonus, bypassCap: true);

        /// <summary>Starts a specific v6.0 Outer-Space Campaign stage (1-1 ~ 5-5) with exact handcrafted pulses, loadout & board!</summary>
        public void StartCampaignStage(CampaignLevelDef level)
        {
            Phase = GamePhase.Playing;
            Round = level.LevelIndex;
            IsEndlessMode = false;
            RoundScore = 0;
            Multiplier = 1f;
            _pendingGravityWells = 0;
            _pendingBurstCasts = 0;
            _roundSettling = false;
            _fullClearSequencePlaying = false;
            _fullClearedThisRound = false;
            _targetClearedThisRound = false;
            _rechargesThisRound = 0;
            _comboSinceLastRecharge = 0;
            _nodesClearedThisRound = 0;
            _pulseInFlight = false;
            BeaconModeArmed = false;

            MaxClicks = level.InitialPulses;
            ClicksRemaining = level.InitialPulses;
            TargetScore = level.IsBossLevel ? level.BossLayerHP : 0;
            ActBossAnomaly = BossAnomalyType.None;

            if (GameHUD.Instance != null)
            {
                GameHUD.Instance.SetGameplayHudVisible(true);
                GameHUD.Instance.HideGameOver();
                GameHUD.Instance.HideVictory();
                GameHUD.Instance.HideBigCrunch();
            }
            if (ShopUI.Instance != null) ShopUI.Instance.Hide();
            if (WaveManager.Instance != null) WaveManager.Instance.ClearAllWaves();

            // Configure preset loadout for Campaign minigames & clean starter for standard stages
            if (ModManager.Instance != null)
            {
                ModManager.Instance.ClearMods();
                ModManager.Instance.ResetRunSlotCap();
                if (level.Modifier == CampaignEnvModifier.MinigameOneShotBowling)
                {
                    var w = ModManager.Instance.CreateModById("superconduct_weave");
                    if (w != null) { w.Tier = 7; ModManager.Instance.AddMod(w); }
                    var e = ModManager.Instance.CreateModById("quantum_entangle");
                    if (e != null) { e.Tier = 6; ModManager.Instance.AddMod(e); }
                }
                else if (level.Modifier == CampaignEnvModifier.MinigameAllStar)
                {
                    string[] stars = { "evo_primordial_pulse", "evo_tesseract_array", "evo_binary_corona" };
                    for (int i = 0; i < stars.Length; i++)
                    {
                        var m = ModManager.Instance.CreateModById(stars[i]);
                        if (m != null) ModManager.Instance.AddMod(m);
                    }
                }
                else if (level.Modifier == CampaignEnvModifier.MinigameConveyor)
                {
                    // 3-3 Conveyor Belt: SquareMatrix Lv.8 + SuperconductWeave Lv.6 (~7.65u!) + EchoChamber Lv.6 + StandingWave Lv.5
                    // Guarantees clicking center slams into ALL 4 walls and erupts into full-screen bouncing square-wave fireworks!
                    var sq = ModManager.Instance.CreateModById("square_matrix");
                    if (sq != null) { sq.Tier = 8; ModManager.Instance.AddMod(sq); }
                    var wv = ModManager.Instance.CreateModById("superconduct_weave");
                    if (wv != null) { wv.Tier = 6; ModManager.Instance.AddMod(wv); }
                    var ec = ModManager.Instance.CreateModById("echo_chamber");
                    if (ec != null) { ec.Tier = 6; ModManager.Instance.AddMod(ec); }
                    var sw = ModManager.Instance.CreateModById("standing_wave");
                    if (sw != null) { sw.Tier = 5; ModManager.Instance.AddMod(sw); }
                }
                else if (level.Modifier == CampaignEnvModifier.MinigameBeaconOnly)
                {
                    // 4-3 Pure Gravity Collision Minigame: GravityWell Lv.6 + AccretionResonance Lv.5
                    var gw = ModManager.Instance.CreateModById("gravity_well");
                    if (gw != null) { gw.Tier = 6; ModManager.Instance.AddMod(gw); }
                    var ac = ModManager.Instance.CreateModById("accretion_resonance");
                    if (ac != null) { ac.Tier = 5; ModManager.Instance.AddMod(ac); }
                }
                else
                {
                    var starter = ModManager.Instance.CreateModById("base_pulse");
                    if (starter != null) ModManager.Instance.AddMod(starter);
                    if (level.LevelIndex == 17) // 4-2 Space Mirror Walls: temporary EchoChamber Lv.6 + SuperconductWeave Lv.4
                    {
                        var ec = ModManager.Instance.CreateModById("echo_chamber");
                        if (ec != null) { ec.Tier = 6; ModManager.Instance.AddMod(ec); }
                        var wv = ModManager.Instance.CreateModById("superconduct_weave");
                        if (wv != null) { wv.Tier = 4; ModManager.Instance.AddMod(wv); }
                    }
                    else if (level.Sector >= 2)
                    {
                        var bonus = ModManager.Instance.CreateModById(level.Sector == 2 ? "phase_laser" : (level.Sector == 3 ? "gravity_well" : "square_matrix"));
                        if (bonus != null) { bonus.Tier = Mathf.Clamp(level.Sector + (level.Sector >= 4 ? 2 : 0), 1, 8); ModManager.Instance.AddMod(bonus); }
                        if (level.Sector >= 5)
                        {
                            var sw = ModManager.Instance.CreateModById("standing_wave");
                            if (sw != null) { sw.Tier = 5; ModManager.Instance.AddMod(sw); }
                        }
                    }
                }
            }

            // Spawn Boss or Handcrafted Campaign Board
            Vector2 center = WaveManager.Instance != null ? WaveManager.Instance.ArenaBounds.center : new Vector2(2.5f, 0f);
            if (BossReactorController.Instance != null)
            {
                if (level.IsBossLevel)
                    BossReactorController.Instance.SpawnBoss(level.BossArchetype, level.BossLayers, level.BossLayerHP, center);
                else
                    BossReactorController.Instance.ClearBoss();
            }

            if (CampaignManager.Instance != null && WaveManager.Instance != null)
                CampaignManager.Instance.SpawnCampaignBoard(WaveManager.Instance.ArenaBounds);

            _initialNodesThisRound = BoardSpawner.ActiveNodes != null ? BoardSpawner.ActiveNodes.Count : 0;

            GameEvents.RaiseRoundStarted(Round);
            GameEvents.RaiseScoreChanged(RoundScore, TargetScore);
            GameEvents.RaiseMultiplierChanged(Multiplier);
            GameEvents.RaiseClicksChanged(ClicksRemaining, MaxClicks);
            GameEvents.RaiseCoinsChanged(Coins);
        }

        public void ShowTitleScreen()
        {
            StopAllCoroutines();
            _pendingGravityWells = 0;
            _pendingBurstCasts = 0;
            _roundSettling = false;
            _fullClearSequencePlaying = false;
            Phase = GamePhase.Title;
            if (CampaignManager.Instance != null) CampaignManager.Instance.ExitCampaign();

            if (TutorialManager.Instance != null && TutorialManager.Instance.IsActive)
                TutorialManager.Instance.StopAllCoroutines();

            if (WaveManager.Instance != null) WaveManager.Instance.ClearAllWaves();
            if (BoardSpawner.Instance != null) BoardSpawner.Instance.ClearBoard();
            if (BossReactorController.Instance != null) BossReactorController.Instance.ClearBoss();
            if (ModManager.Instance != null)
            {
                ModManager.Instance.ClearMods();
                ModManager.Instance.ResetRunSlotCap();
                ModManager.Instance.ClearEntropyDecoherence();
            }
            _consumables.Clear();
            GameEvents.RaiseConsumablesChanged();

            if (ShopUI.Instance != null) ShopUI.Instance.Hide();
            if (SingularityDecoderUI.Instance != null) SingularityDecoderUI.Instance.Hide();
            if (ProtocolSelectUI.Instance != null) ProtocolSelectUI.Instance.Hide();
            if (GameHUD.Instance != null)
            {
                GameHUD.Instance.HidePauseMenu();
                GameHUD.Instance.HideGameOver();
                GameHUD.Instance.HideVictory();
                GameHUD.Instance.HideBigCrunch();
                GameHUD.Instance.HideTutorialBanner();
                GameHUD.Instance.SetGameplayHudVisible(false);
            }
            if (TitleScreenUI.Instance != null) TitleScreenUI.Instance.Show();
        }

        public void StartNewRun(bool runTutorial = true)
        {
            StopAllCoroutines();
            _pendingGravityWells = 0;
            _pendingBurstCasts = 0;
            _roundSettling = false;
            _fullClearSequencePlaying = false;
            IsEndlessMode = false;
            ActiveProtocol = StarterProtocolType.None;
            ActBossAnomaly = BossAnomalyType.None;

            if (WaveManager.Instance != null) WaveManager.Instance.ClearAllWaves();
            if (ModManager.Instance != null)
            {
                ModManager.Instance.ClearMods();
                ModManager.Instance.ResetRunSlotCap();
                ModManager.Instance.ClearEntropyDecoherence();
            }
            if (SingularityDecoderUI.Instance != null) SingularityDecoderUI.Instance.Hide();
            if (GameHUD.Instance != null) GameHUD.Instance.HideBigCrunch();
            _consumables.Clear();
            GameEvents.RaiseConsumablesChanged();

            Round = 1;
            TotalScore = 0;
            PeakMultiplier = 1f;
            Coins = 0;
            GameEvents.RaiseCoinsChanged(Coins);

            if (runTutorial && TutorialManager.Instance != null)
            {
                TutorialManager.Instance.BeginTutorial();
            }
            else
            {
                OpenProtocolSelection();
            }
        }

        public void StartMainRunFromRound1()
        {
            StartNewRun(runTutorial: false);
        }

        private void OpenProtocolSelection()
        {
            Phase = GamePhase.ProtocolSelect;
            if (TitleScreenUI.Instance != null) TitleScreenUI.Instance.Hide();
            if (ShopUI.Instance != null) ShopUI.Instance.Hide();
            if (GameHUD.Instance != null)
            {
                GameHUD.Instance.HideGameOver();
                GameHUD.Instance.HideVictory();
                GameHUD.Instance.HideTutorialBanner();
                GameHUD.Instance.SetGameplayHudVisible(false);
            }

            if (ProtocolSelectUI.Instance != null)
            {
                ProtocolSelectUI.Instance.Show();
            }
            else
            {
                SelectStarterProtocol(StarterProtocolType.None);
            }
        }

        public void SelectStarterProtocol(StarterProtocolType protocol)
        {
            ActiveProtocol = protocol;
            if (ProtocolSelectUI.Instance != null) ProtocolSelectUI.Instance.Hide();

            switch (protocol)
            {
                case StarterProtocolType.QuantumFinance:
                    AddCoins(6 + MetaUpgradeManager.StartCoinsBonus);
                    if (ModManager.Instance != null)
                    {
                        ModManager.Instance.AddMod(ModManager.Instance.CreateModById("base_pulse"));
                        ModManager.Instance.AddMod(ModManager.Instance.CreateModById("planck_shear"));
                    }
                    break;
                case StarterProtocolType.LaserSniper:
                    AddCoins(MetaUpgradeManager.StartCoinsBonus);
                    if (ModManager.Instance != null)
                        ModManager.Instance.AddMod(ModManager.Instance.CreateModById("phase_laser"));
                    break;
                case StarterProtocolType.SingularityCollapse:
                    AddCoins(MetaUpgradeManager.StartCoinsBonus);
                    if (ModManager.Instance != null)
                        ModManager.Instance.AddMod(ModManager.Instance.CreateModById("gravity_well"));
                    break;
                case StarterProtocolType.HolographicLab:
                    AddCoins(4 + MetaUpgradeManager.StartCoinsBonus);
                    if (ModManager.Instance != null)
                        ModManager.Instance.AddMod(ModManager.Instance.CreateModById("base_pulse"));
                    break;
                case StarterProtocolType.FragBlitz:
                    AddCoins(MetaUpgradeManager.StartCoinsBonus);
                    if (ModManager.Instance != null)
                    {
                        ModManager.Instance.AddMod(ModManager.Instance.CreateModById("high_freq_frag"));
                        ModManager.Instance.AddMod(ModManager.Instance.CreateModById("chain_cracker"));
                    }
                    break;
                case StarterProtocolType.QuantumGambler:
                    AddCoins(2 + MetaUpgradeManager.StartCoinsBonus);
                    if (ModManager.Instance != null)
                    {
                        ModManager.Instance.AddMod(ModManager.Instance.CreateModById("base_pulse"));
                        ModManager.Instance.AddMod(ModManager.Instance.CreateModById("quantum_dice"));
                    }
                    break;
                default:
                    AddCoins(MetaUpgradeManager.StartCoinsBonus);
                    if (ModManager.Instance != null)
                        ModManager.Instance.AddMod(ModManager.Instance.CreateModById("base_pulse"));
                    break;
            }

            StartRound(1);
        }

        public void PrepareTutorialStep(int clicks)
        {
            Phase = GamePhase.Playing;
            Round = 0;
            ActBossAnomaly = BossAnomalyType.None;
            RoundScore = 0;
            TargetScore = 0;
            Multiplier = 1f;
            MaxClicks = clicks;
            ClicksRemaining = clicks;
            _pendingGravityWells = 0;
            _pendingBurstCasts = 0;
            _roundSettling = false;
            _targetClearedThisRound = false;
            _linkTimeTierTriggered = 0;
            _settleDelayTimer = 0f;
            _armedSingularityDrop = false;
            _armedHarmonicBoost = false;
            _pulseInFlight = false;
            _capacitorCharged = false;

            if (TitleScreenUI.Instance != null) TitleScreenUI.Instance.Hide();
            if (ShopUI.Instance != null) ShopUI.Instance.Hide();
            if (ProtocolSelectUI.Instance != null) ProtocolSelectUI.Instance.Hide();
            if (BossReactorController.Instance != null) BossReactorController.Instance.ClearBoss();
            if (GameHUD.Instance != null)
            {
                GameHUD.Instance.HideGameOver();
                GameHUD.Instance.HideVictory();
                GameHUD.Instance.SetGameplayHudVisible(true);
            }

            GameEvents.RaiseBossAnomalyUpdated(BossAnomalyType.None, false);
            GameEvents.RaiseRoundStarted(0);
            GameEvents.RaiseScoreChanged(0, 0);
            GameEvents.RaiseMultiplierChanged(Multiplier);
            GameEvents.RaiseClicksChanged(ClicksRemaining, MaxClicks);
        }

        public void StartNextRound()
        {
            StartRound(Round + 1);
        }

        public void EnterEndlessMode()
        {
            IsEndlessMode = true;
            if (GameHUD.Instance != null) GameHUD.Instance.HideVictory();
            OpenShopAfterClear(wasBoss: true);
        }

        private void StartRound(int roundNumber)
        {
            Round = roundNumber;
            Phase = GamePhase.Playing;
            RoundScore = 0;
            Multiplier = 1f;
            _pendingGravityWells = 0;
            _pendingBurstCasts = 0;
            _roundSettling = false;
            _targetClearedThisRound = false;
            _fullClearedThisRound = false;
            _fullClearSequencePlaying = false;
            _overchargedPulsesCount = 0;
            _linkTimeTierTriggered = 0;
            _settleDelayTimer = 0f;
            _armedSingularityDrop = false;
            _armedHarmonicBoost = false;
            _pulseInFlight = false;
            _majorNodeDetonatedThisPulse = false;
            _capacitorCharged = false;
            _pulseComboCounter = 0;
            _comboSinceLastRecharge = 0;
            _rechargesThisRound = 0;
            _pulseDamageAccum = 0;
            _maxWaveLoadTimer = 0f;

            // v5.1 Endless Entropy II (Round 25+): Boss rounds temporarily decohere 1 random equipped Mod!
            if (ModManager.Instance != null)
            {
                if (Round >= 25 && IsBossRound)
                {
                    string decoName = ModManager.Instance.ApplyBossEntropyDecoherence();
                    if (!string.IsNullOrEmpty(decoName) && FloatingTextPool.Instance != null)
                    {
                        Vector2 c = WaveManager.Instance != null ? WaveManager.Instance.ArenaBounds.center : new Vector2(2.5f, 0f);
                        FloatingTextPool.Instance.SpawnText(c + Vector2.up * 2.6f, $"熵增退相干：【{decoName}】暂时失效!", new Color(1f, 0.32f, 0.42f, 1f), 1.15f, isHero: true);
                    }
                }
                else
                {
                    ModManager.Instance.ClearEntropyDecoherence();
                }
            }

            // Humble Act 1: 3 initial PULSES (+ Meta ExtraPulse, -1 if All-In, -1 if Entropy III Round 29+)
            int clicks = 3 + MetaUpgradeManager.ExtraPulseBonus;
            if (ModManager.Instance != null && ModManager.Instance.GetModTier("all_in") > 0) clicks -= 1;
            if (Round >= 29) clicks -= 1; // Entropy III: Vacuum Heat Death
            MaxClicks = Mathf.Clamp(clicks, 1, 8);
            ClicksRemaining = MaxClicks;

            // Farming / Elite Round: NO TargetScore elimination (TargetScore = 0); Boss Round: Multi-Layer Shield HP!
            int bossRoundNum = CurrentAct * 4;
            int actBossLayers = BossCatalog.GetBossShieldLayers(bossRoundNum);
            double actBossPerLayerHp = BossCatalog.GetBossShieldPerLayerHP(bossRoundNum);
            TargetScore = IsBossRound ? actBossPerLayerHp : 0;

            if (WaveManager.Instance != null) WaveManager.Instance.ClearAllWaves();
            if (BossReactorController.Instance != null)
            {
                if (IsBossRound)
                {
                    Vector2 bossCenter = WaveManager.Instance != null ? WaveManager.Instance.ArenaBounds.center : new Vector2(2.5f, 0f);
                    BossReactorController.Instance.SpawnBoss(ActBossArchetype, actBossLayers, actBossPerLayerHp, bossCenter);
                }
                else
                {
                    BossReactorController.Instance.ClearBoss();
                }
            }
            if (BoardSpawner.Instance != null) BoardSpawner.Instance.SpawnRoundBoard(roundNumber);
            _initialNodesThisRound = Mathf.Max(1, BoardSpawner.ActiveNodes.Count);
            _nodesClearedThisRound = 0;
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.ResetCombo();

            if (TitleScreenUI.Instance != null) TitleScreenUI.Instance.Hide();
            if (ShopUI.Instance != null) ShopUI.Instance.Hide();
            if (ProtocolSelectUI.Instance != null) ProtocolSelectUI.Instance.Hide();
            if (MetaUpgradeUI.Instance != null) MetaUpgradeUI.Instance.Hide();
            if (GameHUD.Instance != null)
            {
                GameHUD.Instance.HideGameOver();
                GameHUD.Instance.HideVictory();
                GameHUD.Instance.SetGameplayHudVisible(true);
            }

            GameEvents.RaiseBossArchetypeUpdated(ActBossArchetype, IsBossRound, actBossPerLayerHp * actBossLayers);
            GameEvents.RaiseRoundStarted(Round);
            GameEvents.RaiseScoreChanged(RoundScore, TargetScore);
            GameEvents.RaiseMultiplierChanged(Multiplier);
            GameEvents.RaiseClicksChanged(ClicksRemaining, MaxClicks);
        }

        private static double CalculateTargetScore(int round, BossAnomalyType activeBoss)
        {
            double baseTarget;
            switch (round)
            {
                case 1: baseTarget = 420; break;
                case 2: baseTarget = 1050; break;
                case 3: baseTarget = 2400; break;
                case 4: baseTarget = 5200; break;
                case 5: baseTarget = 11000; break;
                case 6: baseTarget = 24000; break;
                case 7: baseTarget = 58000; break;
                case 8: baseTarget = 145000; break;
                case 9: baseTarget = 360000; break;
                default:
                    double raw = 360000.0 * Math.Pow(2.8, round - 9);
                    baseTarget = Math.Round(raw / 100.0) * 100.0;
                    break;
            }

            if (activeBoss == BossAnomalyType.DarkMatterOverload)
                baseTarget = Math.Round((baseTarget * 1.3) / 50.0) * 50.0;

            return baseTarget;
        }

        private void Update()
        {
            // Global ESC Pause / Return-to-Title modal during any active run phase
            if (Phase != GamePhase.Title && GetEscapeKeyDown())
            {
                if (GameHUD.Instance != null) GameHUD.Instance.TogglePauseMenu();
                return;
            }
            if (GameHUD.Instance != null && GameHUD.Instance.IsPauseMenuOpen) return;

            if (Phase != GamePhase.Playing) return;

            HandleConsumableHotkeys();
            HandlePlayerInput();
            CheckPulseCompletionForCapacitor();
            CheckBigCrunchWaveLoad();
            CheckRoundSettlement();
        }

        private static bool GetEscapeKeyDown()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        private void CheckBigCrunchWaveLoad()
        {
            if (!IsEndlessMode || WaveManager.Instance == null) return;
            if (WaveManager.Instance.ActiveWaveCount >= WaveManager.MaxActiveWaves)
            {
                _maxWaveLoadTimer += Time.unscaledDeltaTime;
                if (_maxWaveLoadTimer >= 3.0f)
                {
                    TriggerBigCrunch("60 道波纹满载持续 3 秒，时空曲率过载！");
                }
            }
            else
            {
                _maxWaveLoadTimer = Mathf.Max(0f, _maxWaveLoadTimer - Time.unscaledDeltaTime * 2f);
            }
        }

        private void HandleConsumableHotkeys()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.digit1Key.wasPressedThisFrame) UseConsumable(0);
                else if (Keyboard.current.digit2Key.wasPressedThisFrame) UseConsumable(1);
            }
#else
            if (Input.GetKeyDown(KeyCode.Alpha1)) UseConsumable(0);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) UseConsumable(1);
#endif
        }

        // ---------------------------------------------------------------------
        // Consumable Tuning Commands (Max 2 slots)
        // ---------------------------------------------------------------------

        public bool CanAddConsumable => _consumables.Count < MaxConsumables;

        public bool AddConsumable(ConsumableType type)
        {
            if (type == ConsumableType.None || !CanAddConsumable) return false;
            _consumables.Add(type);
            GameEvents.RaiseConsumablesChanged();
            return true;
        }

        public bool UseConsumable(int slotIndex)
        {
            if (Phase != GamePhase.Playing) return false;
            if (slotIndex < 0 || slotIndex >= _consumables.Count) return false;

            ConsumableType c = _consumables[slotIndex];
            Vector2 center = WaveManager.Instance != null ? WaveManager.Instance.ArenaBounds.center : new Vector2(2.5f, 0f);

            switch (c)
            {
                case ConsumableType.PhaseFold:
                    if (WaveManager.Instance == null || WaveManager.Instance.ActiveWaveCount <= 0)
                    {
                        if (FloatingTextPool.Instance != null)
                            FloatingTextPool.Instance.SpawnText(center, "NO ACTIVE WAVES", new Color(1f, 0.55f, 0.35f, 1f), 0.95f);
                        return false;
                    }
                    int folded = WaveManager.Instance.FoldAllActiveWaves();
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(center + Vector2.up * 0.8f, $"PHASE FOLD! ({folded})", ConsumableInfo.GetColor(c), 1.25f, isHero: true);
                    if (JuiceController.Instance != null) JuiceController.Instance.TriggerShake(0.22f);
                    break;

                case ConsumableType.SingularityDrop:
                    if (_armedSingularityDrop) return false;
                    _armedSingularityDrop = true;
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(center + Vector2.up * 0.8f, "SINGULARITY ARMED!", ConsumableInfo.GetColor(c), 1.15f, isHero: true);
                    break;

                case ConsumableType.HarmonicBoost:
                    if (_armedHarmonicBoost) return false;
                    _armedHarmonicBoost = true;
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(center + Vector2.up * 0.8f, "HARMONIC BOOST x2!", ConsumableInfo.GetColor(c), 1.15f, isHero: true);
                    break;

                case ConsumableType.OverclockRefill:
                    if (!IsBossRound)
                    {
                        if (FloatingTextPool.Instance != null)
                            FloatingTextPool.Instance.SpawnText(center, "仅限 BOSS 回合使用", new Color(1f, 0.55f, 0.35f, 1f), 0.95f);
                        return false;
                    }
                    if (BoardSpawner.Instance != null)
                        BoardSpawner.Instance.SpawnOverclockEscortPack();
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(center + Vector2.up * 1.4f, "OVERCLOCK REFILL!", ConsumableInfo.GetColor(c), 1.25f, isHero: true);
                    if (JuiceController.Instance != null) JuiceController.Instance.TriggerShake(0.18f);
                    break;
            }

            _consumables.RemoveAt(slotIndex);
            GameEvents.RaiseConsumablesChanged();
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayNodePop(true);
            return true;
        }

        public bool BeaconModeArmed { get; private set; }

        public void ToggleBeaconMode()
        {
            BeaconModeArmed = !BeaconModeArmed;
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
            GameEvents.RaiseConsumablesChanged();
        }

        private void HandlePlayerInput()
        {
            if (_fullClearSequencePlaying) return;
            if (CampaignCommsUI.Instance != null && CampaignCommsUI.Instance.IsNpcGuideOpen) return;
            if (ClicksRemaining <= 0)
            {
                if (_isLaserDragging)
                {
                    _isLaserDragging = false;
                    if (PhaseLaserSystem.Instance != null) PhaseLaserSystem.Instance.HideAimPreview();
                }
                return;
            }
            if (BossReactorController.Instance != null && BossReactorController.Instance.IsInPhaseTransition) return;

            Camera cam = mainCamera != null ? mainCamera : Camera.main;
            if (cam == null) return;

            // Mobile / One-hand Beacon Mode Toggle: next primary tap deploys a Gravity Beacon and auto-disarms!
            if (BeaconModeArmed && GetPrimaryClickDown(out Vector2 beaconTapPos))
            {
                if (!IsPointerOverUI())
                {
                    Vector2 bp = ClampToArena(ScreenToWorld2D(cam, beaconTapPos), out bool bValid);
                    if (bValid)
                    {
                        BeaconModeArmed = false;
                        GameEvents.RaiseConsumablesChanged();
                        ConsumeClickAndDeployBeacon(bp);
                        return;
                    }
                }
            }

            // v5.1 Archetype B & Advanced Chord Tether: Hold-Drag-Release Aiming (Mouse & Touch Drag)!
            bool hasLaser = ModManager.Instance != null && ModManager.Instance.HasPhaseLaser;
            bool hasChord = ModManager.Instance != null && ModManager.Instance.HasChordTether;
            if (hasLaser || hasChord)
            {
                if (!_isLaserDragging && GetPrimaryClickDown(out Vector2 downScreen))
                {
                    if (!IsPointerOverUI())
                    {
                        Vector2 p = ClampToArena(ScreenToWorld2D(cam, downScreen), out bool valid);
                        if (valid)
                        {
                            _isLaserDragging = true;
                            _laserDragOrigin = p;
                        }
                    }
                }
                else if (_isLaserDragging)
                {
                    Vector2 curWorld = ScreenToWorld2D(cam, GetMouseScreenPosition());
                    Vector2 aimDir = ComputeLaserAimDir(_laserDragOrigin, curWorld);

                    if (GetPrimaryButtonUp(out _))
                    {
                        _isLaserDragging = false;
                        if (hasLaser)
                        {
                            ConsumeClickAndFireLaser(_laserDragOrigin, aimDir);
                            if (hasChord)
                            {
                                AdvancedWeaponSystem.EnsureInstance().FireChordSweep(
                                    _laserDragOrigin, curWorld,
                                    ModManager.Instance.GetChordPower(),
                                    ModManager.Instance.GetChordSweepHalfWidth(),
                                    ModManager.Instance.HasCelestialHarp);
                            }
                        }
                        else
                        {
                            ConsumeClickAndFireChord(_laserDragOrigin, curWorld);
                        }
                        return;
                    }
                    else if (GetPrimaryButtonHeld())
                    {
                        if (hasLaser)
                            PhaseLaserSystem.EnsureInstance().UpdateAimPreview(_laserDragOrigin, aimDir, ModManager.Instance.GetPhaseLaserMaxBounces());
                        if (hasChord)
                            AdvancedWeaponSystem.EnsureInstance().UpdateChordAimPreview(_laserDragOrigin, curWorld, ModManager.Instance.GetChordSweepHalfWidth(), ModManager.Instance.HasCelestialHarp);
                        return;
                    }
                    else
                    {
                        _isLaserDragging = false;
                        if (PhaseLaserSystem.Instance != null) PhaseLaserSystem.Instance.HideAimPreview();
                        if (AdvancedWeaponSystem.Instance != null) AdvancedWeaponSystem.Instance.HideChordAimPreview();
                    }
                }
            }

            bool isRightClick = false;
            Vector2 screenPos;
            if (!hasLaser && !hasChord && GetPrimaryClickDown(out screenPos))
            {
                isRightClick = false;
            }
            else if (GetSecondaryClickDown(out screenPos))
            {
                isRightClick = true;
            }
            else
            {
                return;
            }

            if (IsPointerOverUI()) return;

            Vector2 clickPos = ClampToArena(ScreenToWorld2D(cam, screenPos), out bool inside);
            if (!inside) return;

            if (isRightClick)
            {
                if (CampaignManager.Instance != null && !CampaignManager.Instance.CanUseRightClickBeacon())
                {
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(clickPos + Vector2.up * 0.4f, "本关已禁用引力信标！", new Color(1f, 0.42f, 0.36f, 1f), 0.95f);
                    return;
                }
                ConsumeClickAndDeployBeacon(clickPos);
            }
            else
            {
                if (CampaignManager.Instance != null && CampaignManager.Instance.IsCampaignActive)
                    CampaignManager.Instance.NotifyCampaignPlayerClick();
                ConsumeClickAndFire(clickPos);
            }
        }

        private Vector2 ClampToArena(Vector2 pos, out bool valid)
        {
            valid = true;
            if (WaveManager.Instance != null)
            {
                Rect b = WaveManager.Instance.ArenaBounds;
                if (pos.x < b.xMin - 0.35f) { valid = false; return pos; }
                pos.x = Mathf.Clamp(pos.x, b.xMin + 0.15f, b.xMax - 0.15f);
                pos.y = Mathf.Clamp(pos.y, b.yMin + 0.15f, b.yMax - 0.15f);
            }
            return pos;
        }

        private static Vector2 ComputeLaserAimDir(Vector2 origin, Vector2 curWorld)
        {
            Vector2 delta = curWorld - origin;
            if (delta.sqrMagnitude >= 0.06f) return delta.normalized;
            if (BossReactorController.Instance != null && BossReactorController.Instance.IsActive)
                return (BossReactorController.Instance.Center2D - origin).normalized;
            Vector2 center = WaveManager.Instance != null ? WaveManager.Instance.ArenaBounds.center : new Vector2(2.5f, 0f);
            Vector2 toCenter = center - origin;
            return toCenter.sqrMagnitude > 0.01f ? toCenter.normalized : Vector2.right;
        }

        private void ConsumeClickAndFireLaser(Vector2 origin, Vector2 aimDir)
        {
            ClicksRemaining = Mathf.Max(0, ClicksRemaining - 1);
            GameEvents.RaiseClicksChanged(ClicksRemaining, MaxClicks);
            _pulseInFlight = true;
            _majorNodeDetonatedThisPulse = false;
            _pulseComboCounter = 0;
            _pulseDamageAccum = 0;

            if (BoardSpawner.Instance != null && (TutorialManager.Instance == null || !TutorialManager.Instance.IsActive))
                BoardSpawner.Instance.AdvanceOrbitalBeat(15f);

            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.ResetCombo();

            if (_armedSingularityDrop)
            {
                _armedSingularityDrop = false;
                if (BoardSpawner.Instance != null)
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, origin + aimDir * 1.4f);
            }

            float power = ModManager.Instance != null ? ModManager.Instance.GetPhaseLaserBasePower() : 4.5f;
            int bounces = ModManager.Instance != null ? ModManager.Instance.GetPhaseLaserMaxBounces() : 2;
            Color beamCol = new Color(0.28f, 0.96f, 1.45f, 1f);

            if (_armedHarmonicBoost)
            {
                _armedHarmonicBoost = false;
                power *= 2.0f;
                beamCol = new Color(1.55f, 1.15f, 0.25f, 1f);
            }
            if (_capacitorCharged && ModManager.Instance != null)
            {
                _capacitorCharged = false;
                float mult = ModManager.Instance.GetOverclockCapacitorMultiplier();
                power *= mult;
                beamCol = new Color(1.55f, 0.78f, 0.20f, 1f);
                GameEvents.RaiseModTriggeredAt("overclock_capacitor", origin, new Color(1f, 0.72f, 0.18f, 1f));
                if (FloatingTextPool.Instance != null)
                    FloatingTextPool.Instance.SpawnText(origin + Vector2.up * 0.45f, $"OVERCLOCK ×{mult:0.0}!", new Color(1f, 0.76f, 0.20f, 1f), 1.15f, isHero: true);
            }
            if (ModManager.Instance != null && ModManager.Instance.GetModTier("quantum_dice") > 0)
            {
                int roll = UnityEngine.Random.Range(1, 7);
                int superMin = ModManager.Instance.GetQuantumDiceSupernovaMinRoll();
                if (roll == 1)
                {
                    power *= 0.20f;
                    bounces = 0;
                    beamCol = new Color(0.55f, 0.58f, 0.65f, 0.85f);
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(origin + Vector2.up * 0.5f, "DICE [1] 哑火!", new Color(0.75f, 0.75f, 0.82f, 1f), 0.95f);
                }
                else if (roll >= superMin)
                {
                    power *= 5.0f;
                    bounces += 2;
                    beamCol = new Color(1.65f, 1.25f, 0.28f, 1f);
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(origin + Vector2.up * 0.6f, $"DICE [{roll}] SUPERNOVA BEAM!", new Color(1f, 0.88f, 0.25f, 1f), 1.32f, isHero: true);
                }
            }

            GameEvents.RaiseModTriggeredAt("phase_laser", origin, new Color(0.28f, 0.96f, 1f, 1f));
            var laserSys = PhaseLaserSystem.EnsureInstance();
            laserSys.FirePhaseLaser(origin, aimDir, power, bounces, beamCol);

            // Artifact #5 【终末狂想曲 (SYMP★)】: Triple-Beam Starburst Laser (+18° & -18° side beams!)
            if (ModManager.Instance != null && ModManager.Instance.FindModById("evo_final_symphony") != null)
            {
                GameEvents.RaiseModTriggeredAt("evo_final_symphony", origin, new Color(1f, 0.62f, 0.18f, 1f));
                ArtifactVFXPool.EnsureInstance().PlayStarburstChargeVFX(origin, aimDir);
                Vector2 leftDir = Quaternion.Euler(0f, 0f, 18f) * aimDir;
                Vector2 rightDir = Quaternion.Euler(0f, 0f, -18f) * aimDir;
                laserSys.FirePhaseLaser(origin, leftDir, power * 0.85f, bounces, new Color(1.55f, 0.78f, 0.24f, 1f));
                laserSys.FirePhaseLaser(origin, rightDir, power * 0.85f, bounces, new Color(1.55f, 0.78f, 0.24f, 1f));
            }

            // Cross-Weapon Synergy: NEVER overwrite! Stack Primordial Artifact, Gravity Vortex &/or FRAG Micro-Burst alongside Laser!
            if (ModManager.Instance != null)
            {
                if (ModManager.Instance.HasPrimordialPulse)
                    LaunchSinglePrimaryWave(origin, isFragBurst: false);
                if (ModManager.Instance.HasGravityWell)
                    StartCoroutine(GravityWellCastRoutine(origin));
                else if (ModManager.Instance.IsPrimaryBurstMicro())
                    LaunchPrimaryWaveOrBurst(origin);
            }
        }

        private void ConsumeClickAndDeployBeacon(Vector2 clickPos)
        {
            ClicksRemaining = Mathf.Max(0, ClicksRemaining - 1);
            GameEvents.RaiseClicksChanged(ClicksRemaining, MaxClicks);
            _pulseInFlight = true;
            _majorNodeDetonatedThisPulse = false;
            _pulseComboCounter = 0;
            _pulseDamageAccum = 0;

            // Semi-turn-based orbital beat: Prisms & Amplifiers advance 15° clockwise!
            if (BoardSpawner.Instance != null && (TutorialManager.Instance == null || !TutorialManager.Instance.IsActive))
                BoardSpawner.Instance.AdvanceOrbitalBeat(15f);

            StartCoroutine(DeployGravityBeaconRoutine(clickPos));
        }

        private IEnumerator DeployGravityBeaconRoutine(Vector2 center)
        {
            _pendingGravityWells++;
            const float duration = 0.45f;
            bool isBeaconOnlyMinigame = CampaignManager.Instance != null && CampaignManager.Instance.IsCampaignActive &&
                                        CampaignManager.Instance.CurrentLevel.Modifier == CampaignEnvModifier.MinigameBeaconOnly;
            float pullRadius = isBeaconOnlyMinigame ? 3.65f : 2.35f;
            if (!isBeaconOnlyMinigame && ModManager.Instance != null && ModManager.Instance.HasGravityWell)
                pullRadius *= 1.40f; // GravityWell Mod expands Beacon pull radius by +40%!

            GameObject vortexGo = null;
            Material vortexMat = null;
            Shader gravShader = Shader.Find("ResonanceStorm/GravityWellVFX");
            if (gravShader != null)
            {
                vortexGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                vortexGo.name = "BeaconVortex";
                var col = vortexGo.GetComponent<Collider>();
                if (col != null) Destroy(col);
                vortexGo.transform.position = new Vector3(center.x, center.y, 0.25f);
                vortexGo.transform.localScale = new Vector3(pullRadius * 2f, pullRadius * 2f, 1f);

                vortexMat = new Material(gravShader);
                vortexMat.SetColor("_Tint", new Color(0.55f, 0.42f, 1.35f, 1f));
                vortexMat.SetFloat("_Progress", 0f);
                var mr = vortexGo.GetComponent<MeshRenderer>();
                mr.sharedMaterial = vortexMat;
                mr.sortingOrder = -1;
            }

            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayGravityWell();
            if (PixelParticlePool.Instance != null)
                PixelParticlePool.Instance.EmitImplosion(center, new Color(0.76f, 0.55f, 1.45f, 0.95f), 18, pullRadius * 0.95f, duration, 0.25f);
            if (FloatingTextPool.Instance != null)
                FloatingTextPool.Instance.SpawnText(center + Vector2.up * 0.45f, "GRAVITY BEACON", new Color(0.76f, 0.48f, 1f, 1f), 0.92f);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                float t = Mathf.Clamp01(elapsed / duration);
                if (vortexMat != null) vortexMat.SetFloat("_Progress", t);

                if (WeaveGridRenderer.Instance != null)
                    WeaveGridRenderer.Instance.ApplyPointImpulse(center, pullRadius, -1.6f * dt * 15f, new Color(0.65f, 0.35f, 1.35f, 1f));

                var nodes = BoardSpawner.ActiveNodes;
                for (int i = 0; i < nodes.Count; i++)
                {
                    var node = nodes[i];
                    if (node == null || !node.IsAlive || node.Type == NodeType.GravityBeacon) continue;
                    Vector2 delta = center - node.Position2D;
                    float dist = delta.magnitude;
                    if (dist <= pullRadius && dist > 0.55f)
                    {
                        float pullSpeed = Mathf.Lerp(2.8f, 8.2f, 1f - dist / pullRadius);
                        Vector2 next = node.Position2D + delta.normalized * (pullSpeed * dt);
                        node.transform.position = new Vector3(next.x, next.y, 0f);
                    }
                }
                yield return null;
            }

            if (vortexGo != null) Destroy(vortexGo);
            if (vortexMat != null) Destroy(vortexMat);

            if (isBeaconOnlyMinigame && WaveManager.Instance != null)
            {
                // 4-3 Pure Gravity Collision: after pulling the cluster together, smash them with a 3.45u 2.2x Gravity Collision Shockwave!
                var blast = WavePayload.CreateResonanceShock(center, 0);
                blast.maxRadius = 3.45f;
                blast.powerMultiplier = 2.2f;
                blast.color = new Color(0.88f, 0.42f, 1.45f, 1f);
                WaveManager.Instance.SpawnWave(blast);
                if (JuiceController.Instance != null) JuiceController.Instance.TriggerShake(0.16f);
            }
            else if (BoardSpawner.Instance != null)
            {
                // Plant persistent Gravity Beacon waiting for the next wave to detonate!
                BoardSpawner.Instance.SpawnDynamicNode(NodeType.GravityBeacon, center);
            }

            _pendingGravityWells = Mathf.Max(0, _pendingGravityWells - 1);
        }

        private void ConsumeClickAndFire(Vector2 clickPos)
        {
            ClicksRemaining = Mathf.Max(0, ClicksRemaining - 1);
            GameEvents.RaiseClicksChanged(ClicksRemaining, MaxClicks);
            _pulseInFlight = true;
            _majorNodeDetonatedThisPulse = false;
            _pulseComboCounter = 0;
            _pulseDamageAccum = 0;

            // Semi-turn-based orbital beat: Prisms & Amplifiers advance 15° clockwise!
            if (BoardSpawner.Instance != null && (TutorialManager.Instance == null || !TutorialManager.Instance.IsActive))
                BoardSpawner.Instance.AdvanceOrbitalBeat(15f);

            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.ResetCombo();

            // 4-3 Pure Gravity Collision Minigame: left-click deploys a Gravity Pull-and-Smash Beacon!
            if (CampaignManager.Instance != null && CampaignManager.Instance.IsCampaignActive &&
                CampaignManager.Instance.CurrentLevel.Modifier == CampaignEnvModifier.MinigameBeaconOnly)
            {
                StartCoroutine(DeployGravityBeaconRoutine(clickPos));
                return;
            }

            // Consumable 【奇点空投】: spawn a fresh Black Hole right at clickPos before firing!
            if (_armedSingularityDrop)
            {
                _armedSingularityDrop = false;
                if (BoardSpawner.Instance != null)
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, clickPos + new Vector2(0.12f, 0.12f));
                if (PixelParticlePool.Instance != null)
                    PixelParticlePool.Instance.EmitBurst(clickPos, new Color(1f, 0.35f, 1f, 1f), 14, 1.8f, 5.0f, 0.40f, 0.8f, useCross: true);
            }

            bool hasGravity = ModManager.Instance != null && ModManager.Instance.HasGravityWell;
            bool hasSquare = ModManager.Instance != null && ModManager.Instance.HasSquareMatrix;
            bool hasBoomerang = ModManager.Instance != null && ModManager.Instance.HasOrbitalBoomerang;

            if (hasGravity)
                StartCoroutine(GravityWellCastRoutine(clickPos));
            if (hasSquare)
                LaunchSquareWave(clickPos);
            if (hasBoomerang)
                AdvancedWeaponSystem.EnsureInstance().FireBoomerang(
                    clickPos,
                    ModManager.Instance.GetBoomerangPower(),
                    ModManager.Instance.GetBoomerangPulseCount(),
                    3.6f * MetaUpgradeManager.WaveRadiusMultiplier,
                    ModManager.Instance.HasBinaryCorona);

            // Fire standard wave / FRAG burst if no pure-replacement cast took over, OR if FRAG / Primordial is stacked!
            if (!hasGravity && !hasSquare && !hasBoomerang)
            {
                LaunchPrimaryWaveOrBurst(clickPos);
            }
            else if (ModManager.Instance != null && (ModManager.Instance.IsPrimaryBurstMicro() || ModManager.Instance.HasPrimordialPulse))
            {
                LaunchPrimaryWaveOrBurst(clickPos);
            }
        }

        private void ConsumeClickAndFireChord(Vector2 a, Vector2 b)
        {
            ClicksRemaining = Mathf.Max(0, ClicksRemaining - 1);
            GameEvents.RaiseClicksChanged(ClicksRemaining, MaxClicks);
            _pulseInFlight = true;
            _majorNodeDetonatedThisPulse = false;
            _pulseComboCounter = 0;
            _pulseDamageAccum = 0;

            if (BoardSpawner.Instance != null && (TutorialManager.Instance == null || !TutorialManager.Instance.IsActive))
                BoardSpawner.Instance.AdvanceOrbitalBeat(15f);
            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.ResetCombo();

            float power = ModManager.Instance != null ? ModManager.Instance.GetChordPower() : 1.5f;
            float sweepW = ModManager.Instance != null ? ModManager.Instance.GetChordSweepHalfWidth() : 1.4f;
            bool isHarp = ModManager.Instance != null && ModManager.Instance.HasCelestialHarp;

            if (_armedHarmonicBoost) { _armedHarmonicBoost = false; power *= 2.0f; sweepW *= 1.3f; }
            if (_capacitorCharged && ModManager.Instance != null) { _capacitorCharged = false; power *= ModManager.Instance.GetOverclockCapacitorMultiplier(); }

            AdvancedWeaponSystem.EnsureInstance().FireChordSweep(a, b, power, sweepW, isHarp);

            // Cross-weapon synergy: stack Square Wave / Boomerang / Gravity / FRAG at chord origin!
            if (ModManager.Instance != null)
            {
                if (ModManager.Instance.HasSquareMatrix) LaunchSquareWave(a);
                if (ModManager.Instance.HasOrbitalBoomerang)
                    AdvancedWeaponSystem.EnsureInstance().FireBoomerang(a, ModManager.Instance.GetBoomerangPower(), ModManager.Instance.GetBoomerangPulseCount(), 3.6f, ModManager.Instance.HasBinaryCorona);
                if (ModManager.Instance.HasGravityWell) StartCoroutine(GravityWellCastRoutine(a));
                else if (ModManager.Instance.IsPrimaryBurstMicro() || ModManager.Instance.HasPrimordialPulse) LaunchPrimaryWaveOrBurst(a);
            }
        }

        private void LaunchSquareWave(Vector2 origin)
        {
            if (WaveManager.Instance == null || ModManager.Instance == null) return;
            bool isTesseract = ModManager.Instance.HasTesseractArray;
            var p = WavePayload.CreatePrimary(origin);
            p.maxRadius = ModManager.Instance.GetSquareMatrixRadius() * MetaUpgradeManager.WaveRadiusMultiplier;
            p.speed = isTesseract ? 7.6f : 6.0f;
            p.powerMultiplier = ModManager.Instance.GetSquareMatrixPower();
            p.flags |= WaveTag.SquareWave;
            if (isTesseract)
            {
                p.flags |= WaveTag.ArmorPiercing;
                p.color = new Color(1.35f, 0.56f, 1.65f, 1f);
            }
            else
            {
                p.color = new Color(0.42f, 0.94f, 1.45f, 1f);
            }
            if (_armedHarmonicBoost) { _armedHarmonicBoost = false; p.powerMultiplier *= 2.0f; p.maxRadius *= 1.3f; }
            if (_capacitorCharged) { _capacitorCharged = false; p.powerMultiplier *= ModManager.Instance.GetOverclockCapacitorMultiplier(); }

            WaveManager.Instance.SpawnWave(p);
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayWaveLaunch();
            if (JuiceController.Instance != null) JuiceController.Instance.TriggerWaveShake(isTesseract ? 0.16f : 0.08f);
        }

        private void LaunchPrimaryWaveOrBurst(Vector2 origin)
        {
            int burstCount = ModManager.Instance != null ? ModManager.Instance.GetPrimaryBurstCount() : 1;
            bool isMicroBurst = ModManager.Instance != null && ModManager.Instance.IsPrimaryBurstMicro();
            if (burstCount > 1)
            {
                StartCoroutine(MultiPulseBurstRoutine(origin, burstCount, isMicroBurst));
            }
            else
            {
                LaunchSinglePrimaryWave(origin, isFragBurst: false);
            }
        }

        private IEnumerator MultiPulseBurstRoutine(Vector2 origin, int count, bool isMicroBurst)
        {
            _pendingBurstCasts++;
            float interval = isMicroBurst ? 0.08f : 0.11f;
            for (int i = 0; i < count; i++)
            {
                Vector2 jitter = i == 0 ? Vector2.zero : UnityEngine.Random.insideUnitCircle * 0.28f;
                LaunchSinglePrimaryWave(origin + jitter, isFragBurst: isMicroBurst);
                if (i < count - 1) yield return new WaitForSeconds(interval);
            }
            _pendingBurstCasts = Mathf.Max(0, _pendingBurstCasts - 1);
        }

        private void LaunchSinglePrimaryWave(Vector2 origin, bool isFragBurst)
        {
            var payload = WavePayload.CreatePrimary(origin);
            if (!isFragBurst && ModManager.Instance != null)
            {
                payload.maxRadius = ModManager.Instance.GetBasePulseRadius();
                payload.powerMultiplier = ModManager.Instance.GetBasePulsePower();
                if (ModManager.Instance.HasPrimordialPulse)
                {
                    payload.speed = 9.2f;
                    payload.flags |= WaveTag.ArmorPiercing | WaveTag.DualWavefront;
                    payload.color = new Color(1.70f, 1.45f, 0.55f, 1f);
                    ArtifactVFXPool.EnsureInstance().PlayPrimordialGenesisVFX(origin);
                    GameEvents.RaiseModTriggeredAt("evo_primordial_pulse", origin, new Color(1f, 0.96f, 0.58f, 1f));
                    if (JuiceController.Instance != null) JuiceController.Instance.TriggerShake(0.30f);
                }
            }
            payload.maxRadius *= MetaUpgradeManager.WaveRadiusMultiplier;
            // v6.0 Chapter 3 Singularity Zero Awakening: permanent Dark-Gold primary wave +10% radius!
            if (CampaignProgress.IsSingularityAwakened && !isFragBurst && (ModManager.Instance == null || !ModManager.Instance.HasPrimordialPulse))
            {
                payload.maxRadius *= 1.10f;
                payload.color = new Color(1.52f, 1.06f, 0.24f, 1f);
            }

            // Mod 【高频碎波器 (FRAG)】: ultra-short micro-wave burst (1.85u) tagged MicroWave
            if (isFragBurst)
            {
                payload.maxRadius = 1.85f;
                payload.speed = 7.4f;
                payload.flags |= WaveTag.MicroWave;
            }

            // Boss 【量子简并】: initial wave power ×2.0
            if (ActiveBossAnomaly == BossAnomalyType.QuantumDegeneracy)
                payload.powerMultiplier *= 2.0f;

            // Consumable 【谐波增幅】: next primary wave power ×2.0 & radius +30%
            if (_armedHarmonicBoost)
            {
                _armedHarmonicBoost = false;
                payload.powerMultiplier *= 2.0f;
                payload.maxRadius *= 1.30f;
                payload.color = new Color(1.45f, 1.10f, 0.25f, 1f);
            }

            // Mod 【过载蓄能器 (CAPAC)】: release stored charge (×2.0 / ×2.5 / ×3.2)!
            if (_capacitorCharged && ModManager.Instance != null)
            {
                _capacitorCharged = false;
                float mult = ModManager.Instance.GetOverclockCapacitorMultiplier();
                payload.powerMultiplier *= mult;
                payload.maxRadius *= 1.25f;
                payload.color = new Color(1.45f, 0.78f, 0.20f, 1f);
                GameEvents.RaiseModTriggeredAt("overclock_capacitor", origin, new Color(1f, 0.72f, 0.18f, 1f));
                if (FloatingTextPool.Instance != null)
                    FloatingTextPool.Instance.SpawnText(origin + Vector2.up * 0.4f, $"OVERCLOCK ×{mult:0.0}!", new Color(1f, 0.76f, 0.20f, 1f), 1.15f, isHero: true);
            }

            // v5.0 Gambler Mod 【量子掷骰者 (DICE)】: 1 = misfire, 6 (Mk.II: 5-6 / Mk.III: 4-6) = Golden Supernova!
            if (ModManager.Instance != null && ModManager.Instance.GetModTier("quantum_dice") > 0)
            {
                int roll = UnityEngine.Random.Range(1, 7);
                int superMin = ModManager.Instance.GetQuantumDiceSupernovaMinRoll();
                if (roll == 1)
                {
                    payload.maxRadius *= 0.50f;
                    payload.powerMultiplier *= 0.20f;
                    payload.color = new Color(0.55f, 0.58f, 0.65f, 0.85f);
                    GameEvents.RaiseModTriggeredAt("quantum_dice", origin, new Color(0.65f, 0.65f, 0.72f, 1f));
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(origin + Vector2.up * 0.55f, "DICE [1] 哑火!", new Color(0.75f, 0.75f, 0.82f, 1f), 0.95f);
                }
                else if (roll >= superMin)
                {
                    payload.maxRadius *= 2.0f;
                    payload.powerMultiplier *= 5.0f;
                    payload.color = new Color(1.65f, 1.25f, 0.28f, 1f);
                    GameEvents.RaiseModTriggeredAt("quantum_dice", origin, new Color(1f, 0.86f, 0.24f, 1f));
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(origin + Vector2.up * 0.65f, $"DICE [{roll}] SUPERNOVA x5!", new Color(1f, 0.88f, 0.25f, 1f), 1.32f, isHero: true);
                    if (JuiceController.Instance != null) JuiceController.Instance.TriggerShake(0.24f);
                }
            }

            if (WaveManager.Instance != null)
                WaveManager.Instance.SpawnWave(payload);

            if (WeaveGridRenderer.Instance != null)
                WeaveGridRenderer.Instance.ApplyPointImpulse(origin, 2.2f, 2.4f, payload.color);

            if (PixelParticlePool.Instance != null)
                PixelParticlePool.Instance.EmitBurst(origin, payload.color, 8, 1.5f, 4.2f, 0.30f, 0.55f);

            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlayWaveLaunch();
        }

        private void CheckPulseCompletionForCapacitor()
        {
            if (!_pulseInFlight) return;
            if (_pendingGravityWells > 0 || _pendingBurstCasts > 0) return;
            if (AdvancedWeaponSystem.Instance != null && AdvancedWeaponSystem.Instance.ActiveEffectsCount > 0) return;
            if (WaveManager.Instance != null && WaveManager.Instance.ActiveWaveCount > 0) return;

            _pulseInFlight = false;

            // v5.1 Endless Entropy III (Round 29+): Boss Shield regenerates +15% after each pulse settles!
            if (Round >= 29 && IsBossRound && BossReactorController.Instance != null &&
                BossReactorController.Instance.IsActive && !BossReactorController.Instance.IsShieldBroken)
            {
                BossReactorController.Instance.HealCurrentLayer(0.15f);
            }

            if (ClicksRemaining > 0 && !_majorNodeDetonatedThisPulse &&
                ModManager.Instance != null && ModManager.Instance.GetModTier("overclock_capacitor") > 0)
            {
                _capacitorCharged = true;
                Vector2 c = WaveManager.Instance != null ? WaveManager.Instance.ArenaBounds.center : new Vector2(2.5f, 0f);
                GameEvents.RaiseModTriggeredAt("overclock_capacitor", c, new Color(1f, 0.72f, 0.18f, 1f));
                if (FloatingTextPool.Instance != null)
                    FloatingTextPool.Instance.SpawnText(c + Vector2.up * 0.6f, "CAPACITOR CHARGED!", new Color(1f, 0.76f, 0.20f, 1f), 1.1f);
            }
        }

        private IEnumerator GravityWellCastRoutine(Vector2 center)
        {
            _pendingGravityWells++;
            GameEvents.RaiseModTriggeredAt("gravity_well", center, new Color(0.88f, 0.35f, 1f, 1f));

            // v5.1 Archetype C [形态改造]: 1.2s Implosion Gravity Vortex (4.5u / 5.5u / 6.8u) -> 3.5x Nuclear Implosion!
            const float duration = 1.20f;
            float pullRadius = ModManager.Instance != null ? ModManager.Instance.GetGravityPullRadius() : 4.5f;
            if (pullRadius <= 0.1f) pullRadius = 4.5f;

            GameObject vortexGo = null;
            Material vortexMat = null;
            Shader gravShader = Shader.Find("ResonanceStorm/GravityWellVFX");
            if (gravShader != null)
            {
                vortexGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                vortexGo.name = "ImplosionVortex";
                var col = vortexGo.GetComponent<Collider>();
                if (col != null) Destroy(col);
                vortexGo.transform.position = new Vector3(center.x, center.y, 0.25f);
                vortexGo.transform.localScale = new Vector3(pullRadius * 2f, pullRadius * 2f, 1f);

                vortexMat = new Material(gravShader);
                vortexMat.SetColor("_Tint", new Color(0.88f, 0.28f, 1.35f, 1f));
                vortexMat.SetFloat("_Progress", 0f);

                var mr = vortexGo.GetComponent<MeshRenderer>();
                mr.sharedMaterial = vortexMat;
                mr.sortingOrder = -1;
            }

            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlayGravityWell();
            if (FloatingTextPool.Instance != null)
                FloatingTextPool.Instance.SpawnText(center + Vector2.up * 0.55f, "IMPLOSION CHARGING...", new Color(0.92f, 0.42f, 1f, 1f), 0.98f);

            var pulledSet = new HashSet<NodeController>();
            float nextParticleAt = 0f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                float t = Mathf.Clamp01(elapsed / duration);

                if (vortexMat != null)
                    vortexMat.SetFloat("_Progress", t);

                if (elapsed >= nextParticleAt)
                {
                    nextParticleAt = elapsed + 0.22f;
                    if (PixelParticlePool.Instance != null)
                        PixelParticlePool.Instance.EmitImplosion(center, new Color(0.95f, 0.55f, 1.45f, 0.95f), 14, pullRadius * (1f - t * 0.35f), 0.26f, 0.26f);
                }

                if (WeaveGridRenderer.Instance != null)
                    WeaveGridRenderer.Instance.ApplyPointImpulse(center, pullRadius, -2.0f * dt * 15f, new Color(0.88f, 0.25f, 1.35f, 1f));

                var nodes = BoardSpawner.ActiveNodes;
                for (int i = 0; i < nodes.Count; i++)
                {
                    var node = nodes[i];
                    if (node == null || !node.IsAlive) continue;
                    Vector2 delta = center - node.Position2D;
                    float dist = delta.magnitude;
                    if (dist <= pullRadius)
                    {
                        pulledSet.Add(node);
                        if (dist > 0.35f)
                        {
                            float pullSpeed = Mathf.Lerp(3.6f, 11.0f, 1f - dist / pullRadius) * (0.75f + 0.65f * t);
                            Vector2 next = node.Position2D + delta.normalized * (pullSpeed * dt);
                            node.transform.position = new Vector3(next.x, next.y, 0f);
                        }
                    }
                }

                yield return null;
            }

            if (vortexGo != null) Destroy(vortexGo);
            if (vortexMat != null) Destroy(vortexMat);

            // Event Horizon synergy: detonate any trapped Black Holes immediately at countdown end!
            if (ModManager.Instance != null && ModManager.Instance.GetModTier("event_horizon") > 0)
            {
                var trappedBH = new List<NodeController>();
                foreach (var n in pulledSet)
                {
                    if (n != null && n.IsAlive && n.Type == NodeType.Singularity && Vector2.Distance(center, n.Position2D) <= pullRadius)
                        trappedBH.Add(n);
                }
                for (int i = 0; i < trappedBH.Count; i++)
                {
                    if (trappedBH[i] != null && trappedBH[i].IsAlive)
                        trappedBH[i].ForceDetonate(3.5f, allowBypassObstacles: true);
                }
            }

            // Accretion Disk Resonance synergy: bonus score & explosion radius per pulled node!
            int pulledCount = pulledSet.Count;
            float blastRadiusScale = 1f;
            if (pulledCount > 0 && ModManager.Instance != null)
            {
                int accretPerNode = ModManager.Instance.GetAccretionScorePerNode();
                if (accretPerNode > 0)
                {
                    blastRadiusScale = 1f + Mathf.Min(1.60f, pulledCount * 0.20f);
                    double bonus = pulledCount * accretPerNode * Multiplier;
                    AddScore(bonus);
                    GameEvents.RaiseModTriggeredAt("accretion_resonance", center, new Color(1f, 0.42f, 0.85f, 1f));
                }
            }

            // Implosion Detonation Wave (scales smoothly from 2.4x at Lv.1 -> 4.65x at Lv.10!)
            int gravTier = ModManager.Instance != null ? Mathf.Max(1, ModManager.Instance.GetModTier("gravity_well")) : 1;
            float implosionPower = 2.4f + (gravTier - 1) * 0.25f;
            var implosion = WavePayload.CreatePrimary(center);
            implosion.maxRadius = 3.8f * blastRadiusScale * MetaUpgradeManager.WaveRadiusMultiplier;
            implosion.speed = 8.8f;
            implosion.powerMultiplier = implosionPower;
            implosion.flags |= WaveTag.GravityPull;
            implosion.color = new Color(1.35f, 0.35f, 1.55f, 1f);

            if (_armedHarmonicBoost) { _armedHarmonicBoost = false; implosion.powerMultiplier *= 2.0f; implosion.maxRadius *= 1.30f; }
            if (_capacitorCharged && ModManager.Instance != null) { _capacitorCharged = false; implosion.powerMultiplier *= ModManager.Instance.GetOverclockCapacitorMultiplier(); }

            if (WaveManager.Instance != null) WaveManager.Instance.SpawnWave(implosion);

            // Artifact #3 【链式奇点核心 (SING★)】: manifests a real Singularity Blast (DualWavefront!) at the vortex heart!
            if (ModManager.Instance != null && ModManager.Instance.FindModById("evo_singularity_heart") != null && WaveManager.Instance != null)
            {
                var singBlast = WavePayload.CreateSingularityBlast(center);
                singBlast.flags |= WaveTag.DualWavefront | WaveTag.ArmorPiercing;
                singBlast.maxRadius = 6.2f * blastRadiusScale;
                WaveManager.Instance.EnqueueExternalWave(singBlast);
                ArtifactVFXPool.EnsureInstance().PlaySingularityGenesisVFX(center);
                GameEvents.RaiseModTriggeredAt("evo_singularity_heart", center, new Color(1f, 0.25f, 0.72f, 1f));
            }
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlaySingularityDetonate();
            if (JuiceController.Instance != null) JuiceController.Instance.TriggerShake(0.28f);
            if (PixelParticlePool.Instance != null)
                PixelParticlePool.Instance.EmitBurst(center, implosion.color, 22, 2.4f, 8.2f, 0.50f, 0.90f, useCross: true);
            if (FloatingTextPool.Instance != null)
                FloatingTextPool.Instance.SpawnText(center + Vector2.up * 0.6f, $"IMPLOSION ×{implosionPower:0.0} ({pulledCount})!", new Color(1f, 0.40f, 1f, 1f), 1.24f, isHero: true);

            // Cross-Weapon Synergy: if FRAG Micro-Burst is also equipped, shred the pulled cluster immediately!
            if (ModManager.Instance != null && ModManager.Instance.IsPrimaryBurstMicro())
                LaunchPrimaryWaveOrBurst(center);

            _pendingGravityWells = Mathf.Max(0, _pendingGravityWells - 1);
        }

        private void CheckRoundSettlement()
        {
            if (TutorialManager.Instance != null && TutorialManager.Instance.IsActive) return;
            if (_fullClearSequencePlaying) return;

            bool boardCleared = HasClearedAllNodes();
            int activeWaves = WaveManager.Instance != null ? WaveManager.Instance.ActiveWaveCount : 0;

            // 1. Boss Round: Auto-respawn escort nodes if board is cleared while Boss Shield still stands & fuel remains;
            //    if Boss Shield is shattered -> immediately trigger Overcharge Finale!
            if (IsBossRound && BossReactorController.Instance != null && BossReactorController.Instance.IsActive)
            {
                if (BossReactorController.Instance.IsShieldBroken)
                {
                    if (!_fullClearedThisRound)
                    {
                        _fullClearedThisRound = true;
                        _fullClearSequencePlaying = true;
                        if (_isLaserDragging)
                        {
                            _isLaserDragging = false;
                            if (PhaseLaserSystem.Instance != null) PhaseLaserSystem.Instance.HideAimPreview();
                        }
                        StartCoroutine(FullClearOverchargeRoutine(wasBoss: true));
                    }
                    return;
                }

                if (boardCleared &&
                    (ClicksRemaining > 0 || activeWaves > 0 || _pendingGravityWells > 0 || _pendingBurstCasts > 0))
                {
                    if (BoardSpawner.Instance != null)
                        BoardSpawner.Instance.SpawnBossEscortWave(Round);
                    Vector2 c = WaveManager.Instance != null ? WaveManager.Instance.ArenaBounds.center : new Vector2(2.5f, 0f);
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(c + Vector2.up * 2.2f, "ESCORT REINFORCEMENT!", new Color(0.35f, 0.96f, 1f, 1f), 1.15f, isHero: true);
                    if (AudioSynthManager.Instance != null)
                        AudioSynthManager.Instance.PlayWaveLaunch();
                    return;
                }
            }
            // 2. Farming / Elite Round: 100% Full Clear -> Immediate Overcharge Cash-Out Finale Animation!
            else if (!IsBossRound && !_fullClearedThisRound && boardCleared)
            {
                _fullClearedThisRound = true;
                _fullClearSequencePlaying = true;
                if (_isLaserDragging)
                {
                    _isLaserDragging = false;
                    if (PhaseLaserSystem.Instance != null) PhaseLaserSystem.Instance.HideAimPreview();
                }
                StartCoroutine(FullClearOverchargeRoutine(wasBoss: false));
                return;
            }

            if (_pendingGravityWells > 0 || _pendingBurstCasts > 0) return;
            if (AdvancedWeaponSystem.Instance != null && AdvancedWeaponSystem.Instance.ActiveEffectsCount > 0) return;
            if (BossReactorController.Instance != null && BossReactorController.Instance.IsInPhaseTransition) return;
            if (activeWaves > 0) return;

            // Determine if round is ready to settle
            bool bossBroken = IsBossRound && BossReactorController.Instance != null && BossReactorController.Instance.IsShieldBroken;
            if (IsBossRound)
            {
                if (!bossBroken && ClicksRemaining > 0) return;
            }
            else
            {
                if (!_fullClearedThisRound && ClicksRemaining > 0) return;
            }

            if (!_roundSettling)
            {
                _roundSettling = true;
                _settleDelayTimer = 0.95f;
                return;
            }

            _settleDelayTimer -= Time.deltaTime;
            if (_settleDelayTimer > 0f) return;

            // v6.0 Campaign Mode Stage Settlement
            if (CampaignManager.Instance != null && CampaignManager.Instance.IsCampaignActive)
            {
                Phase = GamePhase.Shop; // Pause gameplay input during modal
                bool cleared = IsBossRound ? bossBroken : (_fullClearedThisRound || HasClearedAllNodes());
                if (cleared)
                {
                    if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayRoundWin();
                    CampaignManager.Instance.HandleCampaignStageCleared();
                }
                else
                {
                    if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayRoundLose();
                    CampaignManager.Instance.HandleCampaignStageFailed();
                }
                return;
            }

            // Farming / Elite Round: ALWAYS PASSES into Shop (Elite triggers Singularity Decoder Roulette first!)
            if (!IsBossRound)
            {
                if (AudioSynthManager.Instance != null)
                    AudioSynthManager.Instance.PlayRoundWin();

                if (IsEliteRound && SingularityDecoderUI.Instance != null)
                {
                    Phase = GamePhase.Decoder;
                    SingularityDecoderUI.Instance.ShowAndSpin(() => OpenShopAfterClear(wasBoss: false));
                }
                else
                {
                    OpenShopAfterClear(wasBoss: false);
                }
                return;
            }

            // Boss Round: Victory if ShieldHP <= 0, else Game Over!
            if (bossBroken)
            {
                if (ModManager.Instance != null) ModManager.Instance.ClearEntropyDecoherence();
                if (AudioSynthManager.Instance != null)
                    AudioSynthManager.Instance.PlayRoundWin();

                if (Round == 20 && !IsEndlessMode)
                {
                    if (BossReactorController.Instance != null) BossReactorController.Instance.ClearBoss();
                    Phase = GamePhase.Victory;
                    int shards = MetaUpgradeManager.AwardRunShards(Round, PeakMultiplier, clearedAct3: true);
                    if (GameHUD.Instance != null)
                        GameHUD.Instance.ShowVictory(TotalScore, PeakMultiplier, shards);
                    return;
                }

                // Post-Boss Singularity Decoder Roulette -> Shop
                if (SingularityDecoderUI.Instance != null)
                {
                    if (BossReactorController.Instance != null) BossReactorController.Instance.ClearBoss();
                    Phase = GamePhase.Decoder;
                    SingularityDecoderUI.Instance.ShowAndSpin(() => OpenShopAfterClear(wasBoss: true));
                }
                else
                {
                    OpenShopAfterClear(wasBoss: true);
                }
            }
            else
            {
                Phase = GamePhase.GameOver;
                int shards = MetaUpgradeManager.AwardRunShards(Round, PeakMultiplier, clearedAct3: false);
                if (AudioSynthManager.Instance != null)
                    AudioSynthManager.Instance.PlayRoundLose();
                if (GameHUD.Instance != null)
                    GameHUD.Instance.ShowGameOver(Round, TotalScore, PeakMultiplier, shards);
            }
        }

        private IEnumerator FullClearOverchargeRoutine(bool wasBoss)
        {
            if (wasBoss) ProtocolUnlockManager.NotifyBossCleared(Round);
            else ProtocolUnlockManager.NotifyFullClear();

            Vector2 c = WaveManager.Instance != null ? WaveManager.Instance.ArenaBounds.center : new Vector2(2.5f, 0f);

            // Stage 1: Vacuum Collapse all active waves into center!
            if (WaveManager.Instance != null) WaveManager.Instance.VacuumCollapseAllWaves(c);
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlaySingularityDetonate();
            if (JuiceController.Instance != null) JuiceController.Instance.TriggerShake(0.30f);
            if (FloatingTextPool.Instance != null)
            {
                string title = wasBoss ? "BOSS SHATTERED! +3$" : "TOTAL ANNIHILATION! +3$";
                FloatingTextPool.Instance.SpawnText(c + Vector2.up * 1.15f, title, new Color(1f, 0.88f, 0.25f, 1f), 1.42f, isHero: true);
            }
            GameEvents.RaiseTargetCleared();

            yield return new WaitForSecondsRealtime(0.30f);

            // Stage 2: High-impact Overcharge Finale for every leftover PULSE!
            int leftover = ClicksRemaining;
            _overchargedPulsesCount = leftover;

            if (leftover > 0)
            {
                Color goldHdr = new Color(1.60f, 1.18f, 0.25f, 1f);
                Color cyanHdr = new Color(0.35f, 1.25f, 1.55f, 1f);

                for (int p = 1; p <= leftover; p++)
                {
                    ClicksRemaining = Mathf.Max(0, ClicksRemaining - 1);
                    GameEvents.RaiseClicksChanged(ClicksRemaining, MaxClicks);

                    Color ringCol = (p % 2 == 1) ? goldHdr : cyanHdr;
                    var burstWave = new WavePayload
                    {
                        origin = c,
                        currentRadius = 0.25f,
                        maxRadius = 5.6f + p * 1.05f,
                        speed = 13.0f,
                        powerMultiplier = 1f,
                        remainingBounces = 0,
                        flags = WaveTag.Secondary | WaveTag.ResonanceShock,
                        recursionDepth = 0,
                        hitThickness = 0.48f,
                        color = ringCol
                    };
                    if (WaveManager.Instance != null) WaveManager.Instance.SpawnWave(burstWave);
                    if (WeaveGridRenderer.Instance != null)
                        WeaveGridRenderer.Instance.ApplyPointImpulse(c, 6.2f + p, 5.5f, ringCol);
                    if (PixelParticlePool.Instance != null)
                        PixelParticlePool.Instance.EmitBurst(c, ringCol, 24, 3.0f, 10.0f, 0.55f, 1.05f, useCross: true, zPop: 4.2f);
                    if (EnergyShardPool.Instance != null)
                        EnergyShardPool.Instance.EmitShards(c, new Color(1f, 0.88f, 0.25f, 1f), 7, toCoins: true);
                    if (AudioSynthManager.Instance != null)
                        AudioSynthManager.Instance.PlayNodePop(true);
                    if (JuiceController.Instance != null)
                        JuiceController.Instance.TriggerShake(0.20f + p * 0.05f);

                    AddScore(120.0 * Multiplier * p);
                    if (FloatingTextPool.Instance != null)
                    {
                        string tag = p <= 4 ? $"剩余脉冲引爆 #{p}  +1$!" : $"剩余脉冲超频 #{p}!";
                        FloatingTextPool.Instance.SpawnText(c + new Vector2(UnityEngine.Random.Range(-1.4f, 1.4f), 0.35f + p * 0.28f), tag, new Color(1f, 0.90f, 0.30f, 1f), 1.28f, isHero: true);
                    }

                    yield return new WaitForSecondsRealtime(Mathf.Max(0.20f, 0.30f - p * 0.025f));
                }

                // Finale Supernova Punch!
                if (JuiceController.Instance != null)
                {
                    JuiceController.Instance.TriggerHitstop(0.055f);
                    JuiceController.Instance.TriggerShake(0.38f);
                }
                if (AudioSynthManager.Instance != null)
                    AudioSynthManager.Instance.PlaySingularityDetonate();
                if (PixelParticlePool.Instance != null)
                    PixelParticlePool.Instance.EmitBurst(c, Color.white, 36, 3.4f, 12.0f, 0.65f, 1.18f, useCross: true, zPop: 5.0f);
                if (FloatingTextPool.Instance != null)
                    FloatingTextPool.Instance.SpawnText(c + Vector2.up * 0.2f, $"OVERCHARGE BONUS! +{Mathf.Min(4, leftover)}$", new Color(1f, 0.94f, 0.38f, 1f), 1.50f, isHero: true);

                yield return new WaitForSecondsRealtime(0.72f);
            }
            else
            {
                yield return new WaitForSecondsRealtime(0.55f);
            }

            if (WaveManager.Instance != null) WaveManager.Instance.ClearAllWaves();
            _fullClearSequencePlaying = false;

            if (wasBoss && ModManager.Instance != null)
                ModManager.Instance.ClearEntropyDecoherence();

            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlayRoundWin();

            // v6.0 Campaign Mode: advance Campaign progression directly (no Roguelike Shop hijack!)
            if (CampaignManager.Instance != null && CampaignManager.Instance.IsCampaignActive)
            {
                if (wasBoss && BossReactorController.Instance != null) BossReactorController.Instance.ClearBoss();
                Phase = GamePhase.Shop; // Pause gameplay input during post-stage / Boss choice modal
                CampaignManager.Instance.HandleCampaignStageCleared();
                yield break;
            }

            if (wasBoss && Round == 20 && !IsEndlessMode)
            {
                if (BossReactorController.Instance != null) BossReactorController.Instance.ClearBoss();
                Phase = GamePhase.Victory;
                int shards = MetaUpgradeManager.AwardRunShards(Round, PeakMultiplier, clearedAct3: true);
                if (GameHUD.Instance != null)
                    GameHUD.Instance.ShowVictory(TotalScore, PeakMultiplier, shards);
                yield break;
            }

            if ((wasBoss || IsEliteRound) && SingularityDecoderUI.Instance != null)
            {
                if (wasBoss && BossReactorController.Instance != null) BossReactorController.Instance.ClearBoss();
                Phase = GamePhase.Decoder;
                SingularityDecoderUI.Instance.ShowAndSpin(() => OpenShopAfterClear(wasBoss: wasBoss));
            }
            else
            {
                OpenShopAfterClear(wasBoss: wasBoss);
            }
        }

        private void OpenShopAfterClear(bool wasBoss)
        {
            Phase = GamePhase.Shop;
            float clearRatio = _initialNodesThisRound > 0 ? (float)_nodesClearedThisRound / _initialNodesThisRound : 0f;
            int baseReward;
            int scoreOrOverkillBonus;
            int pulseBonus = 0;
            int specialBonus = 0;
            int leftoverPulses = Mathf.Max(ClicksRemaining, _overchargedPulsesCount);
            int extraFreeReroll = IsEliteRound ? 1 : 0;

            if (wasBoss)
            {
                baseReward = 3;
                specialBonus = 3;
                double overkill = BossReactorController.Instance != null ? BossReactorController.Instance.OverkillDamage : 0;
                double maxHp = BossReactorController.Instance != null ? BossReactorController.Instance.MaxShieldHP : 1000;
                scoreOrOverkillBonus = Mathf.Clamp((int)(overkill / Math.Max(300.0, maxHp * 0.30)), 0, 4);
                pulseBonus = Mathf.Min(4, leftoverPulses);
                if (BossReactorController.Instance != null) BossReactorController.Instance.ClearBoss();
            }
            else
            {
                // Strict performance economy:
                // - Random / lazy clicking (< 20% board cleared): 0$ base & 0$ score -> zero reward!
                // - Normal careful play: ~4$ - 6$ (1 upgrade)
                // - Lucky / Full Clear / Elite: up to ~12$ - 15$ (max 3 upgrades!)
                if (clearRatio < 0.20f)
                {
                    baseReward = 0;
                    scoreOrOverkillBonus = 0;
                }
                else
                {
                    baseReward = clearRatio < 0.45f ? 1 : (IsEliteRound ? 3 : (ActiveProtocol == StarterProtocolType.QuantumFinance ? 3 : 2));
                    scoreOrOverkillBonus = CalculateFarmingScoreCoins(RoundScore, CurrentAct);
                }

                if (_fullClearedThisRound)
                {
                    specialBonus = 3;
                    pulseBonus = Mathf.Min(4, leftoverPulses);
                }
            }

            // Hard cap settlement reward so a single round never exceeds ~3 upgrades (15$)
            int total = baseReward + scoreOrOverkillBonus + pulseBonus + specialBonus;
            int cap = wasBoss ? 15 : (IsEliteRound ? 14 : 13);
            if (total > cap)
            {
                int excess = total - cap;
                int cut = Mathf.Min(excess, pulseBonus); pulseBonus -= cut; excess -= cut;
                cut = Mathf.Min(excess, scoreOrOverkillBonus); scoreOrOverkillBonus -= cut; excess -= cut;
                cut = Mathf.Min(excess, specialBonus); specialBonus -= cut;
            }

            if (ShopUI.Instance != null)
            {
                ShopUI.Instance.Show(Round, baseReward, scoreOrOverkillBonus, pulseBonus, leftoverPulses, specialBonus, wasBoss, _fullClearedThisRound, extraFreeReroll);
            }
            else
            {
                AddCoins(baseReward + scoreOrOverkillBonus + pulseBonus + specialBonus);
            }
        }

        private static int CalculateFarmingScoreCoins(double score, int act)
        {
            double scale = Math.Pow(4.0, Mathf.Max(0, act - 1));
            double[] steps = { 180 * scale, 480 * scale, 1200 * scale, 3200 * scale, 8500 * scale };
            int bonus = 0;
            for (int i = 0; i < steps.Length; i++)
                if (score >= steps[i]) bonus++;
            return bonus;
        }

        private bool HasClearedAllNodes()
        {
            if (_initialNodesThisRound <= 0) return false;
            var nodes = BoardSpawner.ActiveNodes;
            if (nodes == null || nodes.Count == 0) return true;
            for (int i = 0; i < nodes.Count; i++)
            {
                var n = nodes[i];
                if (n == null || !n.IsAlive) continue;
                // Hazards & player beacons do NOT block Full-Clear (surgical dodging is rewarded!)
                if (n.Type == NodeType.Nullifier || n.Type == NodeType.VolatileMine ||
                    n.Type == NodeType.EntropyParasite || n.Type == NodeType.GravityBeacon)
                    continue;
                return false;
            }
            return true;
        }

        private const float MaxSafeMultiplier = 1e30f;
        private const double MaxSafeScore = 1e100;

        public void AddScore(double amount)
        {
            if (double.IsNaN(amount) || amount <= 0) return;
            if (double.IsInfinity(amount) || amount > MaxSafeScore) amount = MaxSafeScore;

            double prevScore = RoundScore;
            RoundScore = System.Math.Min(1e300, RoundScore + amount);
            TotalScore = System.Math.Min(1e300, TotalScore + amount);
            _pulseDamageAccum = System.Math.Min(1e300, _pulseDamageAccum + amount);
            GameEvents.RaiseScoreChanged(RoundScore, TargetScore);

            // v5.0 THE BIG CRUNCH: Endless single-pulse chain damage breaks 1.0e12!
            if (IsEndlessMode && Phase == GamePhase.Playing && _pulseDamageAccum >= 1.0e12)
            {
                TriggerBigCrunch("单发算力突破 1.00e12 物理上限！");
                return;
            }

            if (!_targetClearedThisRound && TargetScore > 0 && prevScore < TargetScore && RoundScore >= TargetScore)
            {
                _targetClearedThisRound = true;
                GameEvents.RaiseTargetCleared();

                if (ClicksRemaining == 0 && JuiceController.Instance != null)
                    JuiceController.Instance.TriggerBuzzerBeaterSlowMo(0.44f, 0.22f, 1.05f, _lastComboWorldPos);
            }
        }

        private void TriggerBigCrunch(string reason)
        {
            if (Phase == GamePhase.BigCrunch) return;
            Phase = GamePhase.BigCrunch;
            _roundSettling = false;

            Vector2 center = WaveManager.Instance != null ? WaveManager.Instance.ArenaBounds.center : new Vector2(2.5f, 0f);
            if (WaveManager.Instance != null) WaveManager.Instance.VacuumCollapseAllWaves(center);
            if (BossReactorController.Instance != null) BossReactorController.Instance.ClearBoss();
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlaySingularityDetonate();
            if (JuiceController.Instance != null) JuiceController.Instance.TriggerShake(0.42f);
            if (PixelParticlePool.Instance != null)
                PixelParticlePool.Instance.EmitBurst(center, Color.white, 36, 2.5f, 8.5f, 0.65f, 1.2f, useCross: true);

            // Find strongest equipped Mod (Evolution or highest Tier) to seal as Legacy Blueprint!
            IWaveMod bestMod = null;
            if (ModManager.Instance != null)
            {
                var mods = ModManager.Instance.ActiveMods;
                for (int i = 0; i < mods.Count; i++)
                {
                    if (bestMod == null ||
                        (mods[i].IsEvolution && !bestMod.IsEvolution) ||
                        mods[i].Tier > bestMod.Tier)
                    {
                        bestMod = mods[i];
                    }
                }
            }

            int shards = MetaUpgradeManager.AwardRunShards(Round, PeakMultiplier, clearedAct3: true) + 120;
            if (GameHUD.Instance != null)
                GameHUD.Instance.ShowBigCrunch(reason, TotalScore, PeakMultiplier, bestMod, shards);
        }

        public void AddMultiplier(float delta)
        {
            if (float.IsNaN(delta) || float.IsInfinity(delta)) return;
            double next = (double)Multiplier + delta;
            if (double.IsNaN(next) || double.IsInfinity(next) || next > MaxSafeMultiplier)
                Multiplier = MaxSafeMultiplier;
            else
                Multiplier = Mathf.Max(1f, (float)next);

            if (Multiplier > PeakMultiplier) PeakMultiplier = Multiplier;
            ProtocolUnlockManager.CheckMultiplier(Multiplier);
            GameEvents.RaiseMultiplierChanged(Multiplier);
            CheckLinkTimeMilestone(Multiplier);
        }

        public void MultiplyMultiplier(float factor)
        {
            if (float.IsNaN(factor) || factor <= 0f) return;
            if (float.IsInfinity(factor))
            {
                Multiplier = MaxSafeMultiplier;
            }
            else
            {
                // Soft diminishing-return curve so Endless numbers stay readable & tense instead of exploding 10^30 in 1 click
                double effFactor = factor;
                if (effFactor > 1.0)
                {
                    if (Multiplier >= 500000f) effFactor = 1.0 + (effFactor - 1.0) * 0.18;
                    else if (Multiplier >= 10000f) effFactor = 1.0 + (effFactor - 1.0) * 0.35;
                    else if (Multiplier >= 300f) effFactor = 1.0 + (effFactor - 1.0) * 0.60;
                }

                double next = (double)Multiplier * effFactor;
                if (double.IsNaN(next) || double.IsInfinity(next) || next >= MaxSafeMultiplier)
                    Multiplier = MaxSafeMultiplier;
                else
                    Multiplier = Mathf.Max(1f, (float)System.Math.Round(next));
            }
            if (Multiplier > PeakMultiplier) PeakMultiplier = Multiplier;
            ProtocolUnlockManager.CheckMultiplier(Multiplier);
            GameEvents.RaiseMultiplierChanged(Multiplier);
            CheckLinkTimeMilestone(Multiplier);
        }

        private void CheckLinkTimeMilestone(float mult)
        {
            if (Phase != GamePhase.Playing || JuiceController.Instance == null) return;
            if (TutorialManager.Instance != null && TutorialManager.Instance.IsActive) return;

            Vector2 focusPos = _lastComboWorldPos;

            if (mult >= 75f && _linkTimeTierTriggered < 3)
            {
                _linkTimeTierTriggered = 3;
                if (JuiceController.Instance.TriggerLinkTime(0.68f, 0.14f, 1.35f, focusPos, new Color(0.32f, 0.05f, 0.06f, 1f), 0.65f, new Color(1f, 0.86f, 0.25f, 1f)))
                {
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(focusPos + Vector2.up * 0.85f, "QUANTUM STASIS!", new Color(1f, 0.86f, 0.25f, 1f), 1.35f, isHero: true);
                }
            }
            else if (mult >= 35f && _linkTimeTierTriggered < 2)
            {
                _linkTimeTierTriggered = 2;
                if (JuiceController.Instance.TriggerLinkTime(0.54f, 0.18f, 1.15f, focusPos, new Color(0.22f, 0.03f, 0.28f, 1f), 0.52f, new Color(1f, 0.35f, 0.92f, 1f)))
                {
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(focusPos + Vector2.up * 0.85f, "HYPERDILATION!", new Color(1f, 0.35f, 0.92f, 1f), 1.28f, isHero: true);
                }
            }
            else if (mult >= 15f && _linkTimeTierTriggered < 1)
            {
                _linkTimeTierTriggered = 1;
                if (JuiceController.Instance.TriggerLinkTime(0.46f, 0.22f, 0.95f, focusPos, new Color(0.02f, 0.18f, 0.28f, 1f), 0.42f, new Color(0.35f, 0.96f, 1f, 1f)))
                {
                    if (FloatingTextPool.Instance != null)
                        FloatingTextPool.Instance.SpawnText(focusPos + Vector2.up * 0.85f, "TIME DILATION!", new Color(0.35f, 0.96f, 1f, 1f), 1.22f, isHero: true);
                }
            }
        }

        public void AddCoins(int delta)
        {
            long next = (long)Coins + delta;
            Coins = next < 0 ? 0 : (next > 999999999 ? 999999999 : (int)next);
            if (delta > 0) ProtocolUnlockManager.CheckCoins(Coins);
            GameEvents.RaiseCoinsChanged(Coins);
        }

        /// <summary>Refunds PULSE charges mid-round (e.g. from breaching a Harmonic Vault).</summary>
        public void RefundPulse(int amount = 1)
        {
            if (amount <= 0) return;
            ClicksRemaining = Mathf.Min(MaxClicks, ClicksRemaining + amount);
            GameEvents.RaiseClicksChanged(ClicksRemaining, MaxClicks);
        }

        public bool TrySpendCoins(int cost)
        {
            if (Coins < cost) return false;
            Coins -= cost;
            GameEvents.RaiseCoinsChanged(Coins);
            return true;
        }

        public static Vector2 ScreenToWorld2D(Camera cam, Vector2 screenPos)
        {
            if (cam == null) return Vector2.zero;
            float vx = Screen.width > 0 ? screenPos.x / Screen.width : 0.5f;
            float vy = Screen.height > 0 ? screenPos.y / Screen.height : 0.5f;
            Vector3 world = cam.ViewportToWorldPoint(new Vector3(vx, vy, -cam.transform.position.z));
            return new Vector2(world.x, world.y);
        }

        public static Vector2 GetMouseScreenPosition()
        {
#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
                return Touchscreen.current.primaryTouch.position.ReadValue();
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasReleasedThisFrame)
                return Touchscreen.current.primaryTouch.position.ReadValue();
            if (Mouse.current != null)
                return Mouse.current.position.ReadValue();
            return Vector2.zero;
#else
            if (Input.touchCount > 0) return Input.GetTouch(0).position;
            return Input.mousePosition;
#endif
        }

        private static bool GetPrimaryClickDown(out Vector2 screenPos)
        {
#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
                return true;
            }
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                screenPos = Mouse.current.position.ReadValue();
                return true;
            }
            screenPos = Vector2.zero;
            return false;
#else
            if (Input.touchCount > 0 && Input.GetTouch(0).phase == UnityEngine.TouchPhase.Began)
            {
                screenPos = Input.GetTouch(0).position;
                return true;
            }
            if (Input.GetMouseButtonDown(0))
            {
                screenPos = Input.mousePosition;
                return true;
            }
            screenPos = Vector2.zero;
            return false;
#endif
        }

        private static bool GetPrimaryButtonHeld()
        {
#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
                return true;
            return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
            if (Input.touchCount > 0)
            {
                var ph = Input.GetTouch(0).phase;
                if (ph == UnityEngine.TouchPhase.Moved || ph == UnityEngine.TouchPhase.Stationary) return true;
            }
            return Input.GetMouseButton(0);
#endif
        }

        private static bool GetPrimaryButtonUp(out Vector2 screenPos)
        {
#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasReleasedThisFrame)
            {
                screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
                return true;
            }
            if (Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame)
            {
                screenPos = Mouse.current.position.ReadValue();
                return true;
            }
            screenPos = Vector2.zero;
            return false;
#else
            if (Input.touchCount > 0 && (Input.GetTouch(0).phase == UnityEngine.TouchPhase.Ended || Input.GetTouch(0).phase == UnityEngine.TouchPhase.Canceled))
            {
                screenPos = Input.GetTouch(0).position;
                return true;
            }
            if (Input.GetMouseButtonUp(0))
            {
                screenPos = Input.mousePosition;
                return true;
            }
            screenPos = Vector2.zero;
            return false;
#endif
        }

        private static bool GetSecondaryClickDown(out Vector2 screenPos)
        {
#if ENABLE_INPUT_SYSTEM
            // Two-finger tap on mobile touchscreen acts as RMB (Gravity Beacon)
            if (Touchscreen.current != null && Touchscreen.current.touches.Count >= 2 &&
                Touchscreen.current.touches[1].press.wasPressedThisFrame)
            {
                screenPos = Touchscreen.current.touches[1].position.ReadValue();
                return true;
            }
            if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
            {
                screenPos = Mouse.current.position.ReadValue();
                return true;
            }
            screenPos = Vector2.zero;
            return false;
#else
            if (Input.touchCount >= 2 && Input.GetTouch(1).phase == UnityEngine.TouchPhase.Began)
            {
                screenPos = Input.GetTouch(1).position;
                return true;
            }
            if (Input.GetMouseButtonDown(1))
            {
                screenPos = Input.mousePosition;
                return true;
            }
            screenPos = Vector2.zero;
            return false;
#endif
        }

        private static bool IsPointerOverUI()
        {
            if (EventSystem.current == null) return false;
#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            {
                int touchId = Touchscreen.current.primaryTouch.touchId.ReadValue();
                if (EventSystem.current.IsPointerOverGameObject(touchId)) return true;
            }
#else
            if (Input.touchCount > 0 && EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId))
                return true;
#endif
            return EventSystem.current.IsPointerOverGameObject();
        }
    }
}

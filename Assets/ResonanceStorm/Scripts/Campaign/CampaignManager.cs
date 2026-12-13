using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ResonanceStorm
{
    /// <summary>
    /// v6.0 Outer-Space Campaign Mode Director (5 Sectors x 5 Levels = 25 Stages):
    /// - Handcrafted 1-1 ~ 1-5 layouts (Concentric calibration, Singularity pull, 1-Shot Quantum Bowling, Debris Belt, Carina Boss)
    /// - Carina / Boss Adaptive Frequency Armor (6-sensor countdown -> FREQUENCY_LOCKED immune state -> 2 corner Absorb Reset Buoys!)
    /// - Chapter 3 Singularity Identity Twist (1.0s glitch + permanent Dark-Gold +10% primary wave)
    /// - Chapter 5 Chronos Climax (final shield locks 5 slots -> 4 recruited girls break in and grant full Artifact loadout + 3 PULSES!)
    /// </summary>
    public class CampaignManager : MonoBehaviour
    {
        public static CampaignManager Instance { get; private set; }

        public bool IsCampaignActive { get; private set; }
        public CampaignLevelDef CurrentLevel { get; private set; }
        public bool AcceptedBossWager { get; private set; }

        // Carina / Boss Adaptive Frequency Armor state (6 sensors -> Frequency Locked -> 2 Absorb Buoys)
        public bool IsFrequencyLocked { get; private set; }
        public int FrequencySensorsRemaining { get; private set; }
        public const int MaxFrequencySensors = 6;
        private readonly List<NodeController> _lockBuoys = new List<NodeController>(4);
        private bool _chronosClimaxTriggered;
        private bool _wagerPending;

        public static CampaignManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("CampaignManager");
            return go.AddComponent<CampaignManager>();
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ExitCampaign()
        {
            IsCampaignActive = false;
            IsFrequencyLocked = false;
            _wagerPending = false;
            _lockBuoys.Clear();
            if (CampaignCommsUI.Instance != null) CampaignCommsUI.Instance.HideAll();
        }

        /// <summary>Starts a Campaign level (1..25). Plays the 3-second Opening Terminal Intro on first launch of 1-1.</summary>
        public void StartCampaignLevel(int levelIndex)
        {
            CurrentLevel = CampaignCatalog.GetLevel(levelIndex);
            IsCampaignActive = true;
            AcceptedBossWager = false;
            IsFrequencyLocked = false;
            FrequencySensorsRemaining = MaxFrequencySensors;
            _chronosClimaxTriggered = false;
            _lockBuoys.Clear();

            if (TitleScreenUI.Instance != null) TitleScreenUI.Instance.Hide();
            if (CampaignSelectUI.Instance != null) CampaignSelectUI.Instance.Hide();

            // Auto-play Chapter Opening Comic Storyboard whenever entering the 1st stage of ANY Chapter (1-1, 2-1, 3-1, 4-1, 5-1)!
            if (CurrentLevel.Stage == 1 && CampaignCommsUI.Instance != null)
            {
                if (levelIndex == 1) CampaignProgress.HasSeenOpeningIntro = true;
                CampaignCommsUI.Instance.PlayChapterComicStoryboard(CurrentLevel.Sector, () => BeginLevelAfterIntro());
            }
            else
            {
                BeginLevelAfterIntro();
            }
        }

        private void BeginLevelAfterIntro()
        {
            // Keep the Left Armored Tactical Console visible immediately so the left 20% never turns blank during Boss briefings/wagers!
            if (GameHUD.Instance != null) GameHUD.Instance.SetGameplayHudVisible(true);

            if (CurrentLevel.IsBossLevel && CurrentLevel.BossId != CampaignBossId.None && CampaignCommsUI.Instance != null)
            {
                var steps = CampaignCatalog.GetNpcBriefingSteps(CurrentLevel.LevelIndex);
                if (steps != null && steps.Length > 0)
                {
                    CampaignCommsUI.Instance.ShowNpcGuideBriefing(steps, () => ShowBossWagerThenLaunch());
                }
                else
                {
                    ShowBossWagerThenLaunch();
                }
            }
            else
            {
                LaunchCampaignStageInGameManager();
                var steps = CampaignCatalog.GetNpcBriefingSteps(CurrentLevel.LevelIndex);
                if (steps != null && steps.Length > 0 && CampaignCommsUI.Instance != null)
                    CampaignCommsUI.Instance.ShowNpcGuideBriefing(steps, null);
            }
        }

        private void ShowBossWagerThenLaunch()
        {
            var dossier = CampaignCatalog.GetBossDossier(CurrentLevel.BossId);
            _wagerPending = true;
            CampaignCommsUI.Instance.ShowBossWagerPopup(dossier,
                onAcceptWager: () =>
                {
                    _wagerPending = false;
                    AcceptedBossWager = true;
                    LaunchCampaignStageInGameManager();
                },
                onPlaySafe: () =>
                {
                    _wagerPending = false;
                    AcceptedBossWager = false;
                    LaunchCampaignStageInGameManager();
                });
        }

        private void LaunchCampaignStageInGameManager()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.StartCampaignStage(CurrentLevel);

            if (CurrentLevel.IsBossLevel && CampaignCommsUI.Instance != null)
            {
                var dossier = CampaignCatalog.GetBossDossier(CurrentLevel.BossId);
                CampaignCommsUI.Instance.ShowBossComms(dossier, BossPortraitState.IdleArrogant, dossier.IntroBark);
            }
            else if (CampaignCommsUI.Instance != null)
            {
                CampaignCommsUI.Instance.HideBossComms();
            }
        }

        public bool CanUseRightClickBeacon()
        {
            if (!IsCampaignActive) return true;
            if (!CurrentLevel.AllowRightClickBeacon) return false;
            if (AcceptedBossWager) return false;
            return true;
        }

        public bool IsComboRechargeEnabled()
        {
            if (!IsCampaignActive) return true;
            return CurrentLevel.EnableRecharge;
        }

        /// <summary>Spawns exact handcrafted board formations for Campaign Levels 1-1 ~ 1-5 and Sectors 2~5!</summary>
        public void SpawnCampaignBoard(Rect bounds)
        {
            if (BoardSpawner.Instance == null) return;
            BoardSpawner.Instance.ClearBoard();
            Vector2 c = bounds.center;
            float rx = bounds.width * 0.36f;
            float ry = bounds.height * 0.36f;

            switch (CurrentLevel.LevelIndex)
            {
                case 1: // [Level 1-1: 波纹校准] 纯粹新手启蒙：仅普通微粒 × 10 + 双星棱镜 × 2 (循序渐进，暂不出现谐振环/黑洞)
                    SpawnRing(NodeType.Normal, c, 1.35f, 4, 45f);
                    SpawnRing(NodeType.Normal, c, 2.50f, 6, 0f);
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Prism, c + new Vector2(-1.75f, 0f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Prism, c + new Vector2( 1.75f, 0f));
                    break;

                case 2: // [Level 1-2: 奇点牵引] 紧凑四角微粒 + 2 黑洞 + 2 棱镜
                    Vector2[] corners =
                    {
                        c + new Vector2(-rx * 0.56f,  ry * 0.54f),
                        c + new Vector2( rx * 0.56f,  ry * 0.54f),
                        c + new Vector2(-rx * 0.56f, -ry * 0.54f),
                        c + new Vector2( rx * 0.56f, -ry * 0.54f)
                    };
                    for (int k = 0; k < 4; k++)
                        SpawnRing(NodeType.Normal, corners[k], 0.72f, 3, k * 25f);
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, c + new Vector2(-1.85f, 0f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, c + new Vector2( 1.85f, 0f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Prism, c + new Vector2(0f,  1.95f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Prism, c + new Vector2(0f, -1.95f));
                    break;

                case 3: // [Level 1-3: ★ 量子保龄球] 9 Prisms in tight bowling triangle + 4 Amplifiers + 2 deep Black Holes
                {
                    float startX = c.x - 2.15f;
                    float spacingX = 1.18f;
                    float spacingY = 1.08f;
                    int[] rowCounts = { 1, 2, 3, 3 };
                    for (int row = 0; row < rowCounts.Length; row++)
                    {
                        int n = rowCounts[row];
                        float x = startX + row * spacingX;
                        for (int j = 0; j < n; j++)
                        {
                            float y = c.y + (j - (n - 1) * 0.5f) * spacingY;
                            BoardSpawner.Instance.SpawnDynamicNode(NodeType.Prism, new Vector2(x, y));
                        }
                    }
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, new Vector2(startX + 0.60f,  0.75f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, new Vector2(startX + 0.60f, -0.75f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, new Vector2(startX + 1.85f,  1.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, new Vector2(startX + 1.85f, -1.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, new Vector2(startX + 3.65f,  1.65f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, new Vector2(startX + 3.65f, -1.65f));
                    break;
                }

                case 4: // [Level 1-4: 碎片偏转带] 紧凑轨道 8 微粒 + 2 谐振环 + 2 黑洞 + 3 棱镜
                    SpawnRing(NodeType.Normal, c, 2.95f, 8, 12f);
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, c + new Vector2(-1.35f, 0f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, c + new Vector2( 1.35f, 0f));
                    SpawnRing(NodeType.Singularity, c, 2.15f, 2, 30f);
                    SpawnRing(NodeType.Prism, c, 2.15f, 3, 90f);
                    break;

                case 6: // [Level 2-1: 日蚀盲区] 仅引入【反相中和雷】——绝不出现未介绍的护盾/充能罐/黑匣！
                    SpawnRing(NodeType.Normal, c, 2.75f, 10, 18f);
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Prism, c + new Vector2(-2.25f,  1.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Prism, c + new Vector2( 2.25f, -1.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Prism, c + new Vector2( 0.00f,  2.10f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, c + new Vector2(-1.40f, -1.55f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, c + new Vector2( 1.40f,  1.55f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, c);
                    // 仅 2 颗新登场的红色反相中和雷（不计入清场目标，作为走位/折射障碍）
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Nullifier, c + new Vector2(-1.35f,  0.55f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Nullifier, c + new Vector2( 1.35f, -0.55f));
                    break;

                case 7: // [Level 2-2: 照明灯塔] 巩固中和雷绕打 + 双黑洞夹击（仍不引入未介绍的护盾/罐子）
                    SpawnRing(NodeType.Normal, c, 3.05f, 10, 0f);
                    SpawnRing(NodeType.Prism, c, 1.95f, 4, 45f);
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, c + new Vector2(0f,  2.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, c + new Vector2(0f, -2.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, c + new Vector2(-2.20f, 0f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, c + new Vector2( 2.20f, 0f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Nullifier, c + new Vector2(0f,  0.85f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Nullifier, c + new Vector2(0f, -0.85f));
                    break;

                case 8: // [Level 2-3: ★ 薛定谔盲盒阵]
                    SpawnRing(NodeType.SchrodingerBox, c, 2.3f, 6, 0f);
                    SpawnRing(NodeType.Prism, c, 3.7f, 6, 30f);
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, c);
                    break;

                case 9: // [Level 2-4: 双频共振锁] 首次引入【绿壳护盾核】与【紫金充能罐】
                    SpawnRing(NodeType.Normal, c, 3.05f, 8, 22f);
                    SpawnRing(NodeType.Prism, c, 2.15f, 3, 90f);
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, c + new Vector2(-2.45f, 0f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, c + new Vector2( 2.45f, 0f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.AegisCore, c + new Vector2(-1.45f,  1.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.AegisCore, c + new Vector2( 1.45f, -1.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.HarmonicVault, c + new Vector2( 1.45f,  1.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.HarmonicVault, c + new Vector2(-1.45f, -1.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, c);
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Nullifier, c + new Vector2(0f, -2.25f));
                    break;

                case 11: // [Level 3-1: 引力洋流带] 双层潮汐公转环 + 2 护盾核 + 2 黑洞 + 1 中和雷
                    SpawnRing(NodeType.Normal, c, 3.25f, 10, 15f);
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, c + new Vector2(-3.25f, 0f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, c + new Vector2( 3.25f, 0f));
                    SpawnRing(NodeType.Prism, c, 1.85f, 3, 30f);
                    SpawnRing(NodeType.Singularity, c, 1.85f, 2, 120f);
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.AegisCore, c + new Vector2(0f,  2.55f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.AegisCore, c + new Vector2(0f, -2.55f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Nullifier, c);
                    break;

                case 12: // [Level 3-2: 空间孤岛断层] 三座相隔真空鸿沟的星体孤岛 + 中央中和雷惩罚乱点中心
                {
                    Vector2 islTL = c + new Vector2(-3.05f,  1.80f);
                    Vector2 islTR = c + new Vector2( 3.05f,  1.80f);
                    Vector2 islBT = c + new Vector2( 0.00f, -2.35f);

                    // 左上孤岛：4 微粒 + 1 棱镜 + 1 充能罐
                    SpawnRing(NodeType.Normal, islTL, 0.92f, 4, 45f);
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Prism, islTL + new Vector2(0.75f, -0.35f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.HarmonicVault, islTL);

                    // 右上孤岛：4 微粒 + 1 棱镜 + 1 黑洞
                    SpawnRing(NodeType.Normal, islTR, 0.92f, 4, 0f);
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Prism, islTR + new Vector2(-0.75f, -0.35f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, islTR);

                    // 底部孤岛：4 微粒 + 2 谐振环 + 1 护盾核 + 1 黑洞
                    SpawnRing(NodeType.Normal, islBT, 1.05f, 4, 22f);
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, islBT + new Vector2(-1.35f, 0.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, islBT + new Vector2( 1.35f, 0.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.AegisCore, islBT + new Vector2(-0.45f, -0.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, islBT + new Vector2( 0.55f, -0.15f));

                    // 中央鸿沟埋伏 1 颗反相中和雷
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Nullifier, c + new Vector2(0f, 0.35f));
                    break;
                }

                case 13: // [Level 3-3: ★ 芯片传送带] 方波矩阵 + 回声壁 + 驻波放大器几何反射狂欢阵！
                {
                    SpawnRing(NodeType.Normal, c, 3.30f, 8, 22.5f);
                    SpawnRing(NodeType.Prism, c, 2.25f, 6, 0f);
                    SpawnRing(NodeType.Amplifier, c, 1.25f, 4, 45f);
                    // 四角 4 颗黑洞 + 2 颗紫金充能罐，配合方波壁面反射全屏连爆
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, c + new Vector2(-2.65f,  1.85f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, c + new Vector2( 2.65f,  1.85f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, c + new Vector2(-2.65f, -1.85f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, c + new Vector2( 2.65f, -1.85f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.HarmonicVault, c + new Vector2(-1.65f, 0f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.HarmonicVault, c + new Vector2( 1.65f, 0f));
                    break;
                }

                case 14: // [Level 3-4: 偏振相位环] 左右分区清晰布阵：左侧倍率燃料区（无障碍） vs 右侧阻尼护甲区（高间距不堆叠）
                {
                    // 左侧燃料区（无护甲、无红雷）：4 谐振环 + 3 棱镜 + 4 微粒，1~2 发即可顺畅叠到 x10+
                    Vector2 leftHub = c + new Vector2(-2.75f, 0f);
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, leftHub + new Vector2( 0.00f,  1.65f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, leftHub + new Vector2( 0.00f, -1.65f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, leftHub + new Vector2(-1.45f,  0.00f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, leftHub + new Vector2( 1.25f,  0.00f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Prism,     leftHub + new Vector2(-0.85f,  1.05f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Prism,     leftHub + new Vector2(-0.85f, -1.05f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Prism,     leftHub + new Vector2( 0.75f,  0.95f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Normal,    leftHub + new Vector2(-1.55f,  2.15f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Normal,    leftHub + new Vector2(-1.55f, -2.15f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Normal,    leftHub + new Vector2( 0.95f, -1.85f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Normal,    leftHub + new Vector2( 0.95f,  1.95f));

                    // 右侧阻尼护甲区（每个节点间距 >= 1.7u，彻底告别堆叠）：3 颗阈值盾目标 + 1 充能罐 + 3 微粒
                    Vector2 rightHub = c + new Vector2(2.65f, 0f);
                    var shAegisTop = BoardSpawner.Instance.SpawnDynamicNode(NodeType.AegisCore, rightHub + new Vector2(-0.45f,  1.95f));
                    if (shAegisTop != null) shAegisTop.ApplyThresholdShield(1.6f, 8f);
                    var shAegisBot = BoardSpawner.Instance.SpawnDynamicNode(NodeType.AegisCore, rightHub + new Vector2(-0.45f, -1.95f));
                    if (shAegisBot != null) shAegisBot.ApplyThresholdShield(1.6f, 8f);
                    var shSing = BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, rightHub + new Vector2(1.15f, 0.00f));
                    if (shSing != null) shSing.ApplyThresholdShield(1.8f, 10f);

                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.HarmonicVault, rightHub + new Vector2(-0.85f, 0.00f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Normal,        rightHub + new Vector2( 1.25f,  2.05f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Normal,        rightHub + new Vector2( 1.25f, -2.05f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Normal,        c + new Vector2(0.15f,  2.85f));

                    // 底部外缘 1 颗中和雷（不挡左侧起手）
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Nullifier, c + new Vector2(0.15f, -3.15f));
                    break;
                }

                // =========================================================================
                // 第四星域：电磁迷雾 (4-1 ~ 4-5)
                // =========================================================================
                case 16: // [Level 4-1: 暗金觉醒] 零号奇点暗金主波首秀！宽阔日冕星环，爽快体验 +10% 范围暗金主波
                    SpawnRing(NodeType.Normal, c, 3.35f, 10, 18f);
                    SpawnRing(NodeType.Prism, c, 2.05f, 4, 45f);
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier,   c + new Vector2(-2.95f, 0f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier,   c + new Vector2( 2.95f, 0f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, c + new Vector2(0f,  2.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, c + new Vector2(0f, -2.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.AegisCore,   c + new Vector2(-1.35f, 0f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.AegisCore,   c + new Vector2( 1.35f, 0f));
                    break;

                case 17: // [Level 4-2: 太空反光镜壁] 贴壁阵型 + 四角棱镜 + 中央红雷（向四壁发波反弹包抄！）
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Normal, c + new Vector2(-4.15f,  2.10f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Normal, c + new Vector2(-4.15f, -2.10f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Normal, c + new Vector2( 4.15f,  2.10f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Normal, c + new Vector2( 4.15f, -2.10f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Normal, c + new Vector2(-1.65f,  3.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Normal, c + new Vector2( 1.65f,  3.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Normal, c + new Vector2(-1.65f, -3.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Normal, c + new Vector2( 1.65f, -3.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Prism,  c + new Vector2(-2.95f,  2.15f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Prism,  c + new Vector2( 2.95f,  2.15f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Prism,  c + new Vector2(-2.95f, -2.15f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Prism,  c + new Vector2( 2.95f, -2.15f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier,     c + new Vector2(-2.75f, 0f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier,     c + new Vector2( 2.75f, 0f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity,   c + new Vector2(0f,  2.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity,   c + new Vector2(0f, -2.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.HarmonicVault, c + new Vector2(-1.45f, 0.95f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.HarmonicVault, c + new Vector2( 1.45f, -0.95f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Nullifier,     c);
                    break;

                case 18: // [Level 4-3: ★ 纯引力碰撞] 禁用常规波 · 点击直接引力聚怪并炸出超载冲击波！
                {
                    Vector2[] pods =
                    {
                        c + new Vector2(-2.75f,  1.65f),
                        c + new Vector2( 2.75f,  1.65f),
                        c + new Vector2(-2.75f, -1.65f),
                        c + new Vector2( 2.75f, -1.65f)
                    };
                    for (int k = 0; k < 4; k++)
                    {
                        SpawnRing(NodeType.Normal, pods[k], 0.85f, 3, k * 30f);
                        BoardSpawner.Instance.SpawnDynamicNode(k % 2 == 0 ? NodeType.Prism : NodeType.Amplifier, pods[k]);
                    }
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, c + new Vector2(-1.15f, 0f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, c + new Vector2( 1.15f, 0f));
                    break;
                }

                case 19: // [Level 4-4: 微型重力井] 三黑洞三角联锁 + 首次正式引入【熵增寄生体】(疏朗不堆叠)
                    SpawnRing(NodeType.Singularity, c, 2.35f, 3, 90f);
                    SpawnRing(NodeType.Prism,       c, 2.35f, 3, 30f);
                    SpawnRing(NodeType.Amplifier,   c, 3.35f, 3, 210f);
                    SpawnRing(NodeType.Normal,      c, 3.35f, 6, 0f);
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.AegisCore,       c + new Vector2(-1.15f, 0.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.AegisCore,       c + new Vector2( 1.15f, 0.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.EntropyParasite, c + new Vector2(-3.15f, 2.05f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.EntropyParasite, c + new Vector2( 3.15f, -2.05f));
                    break;

                // =========================================================================
                // 第五星域：奇点视界 (5-1 ~ 5-5)
                // =========================================================================
                case 21: // [Level 5-1: 向心引力坡] 外围大星环随向心引力缓慢向中心聚拢，等时机一锅端！
                    SpawnRing(NodeType.Normal,      c, 3.65f, 10, 12f);
                    SpawnRing(NodeType.Prism,       c, 2.75f, 4, 45f);
                    SpawnRing(NodeType.Amplifier,   c, 2.75f, 2, 0f);
                    SpawnRing(NodeType.Singularity, c, 2.15f, 2, 90f);
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.AegisCore,     c + new Vector2(-3.15f, -1.65f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.AegisCore,     c + new Vector2( 3.15f,  1.65f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.HarmonicVault, c + new Vector2(0f, -3.15f));
                    break;

                case 22: // [Level 5-2: 全护盾混合潮] 左右清晰分区：左侧倍率燃料弧 vs 右侧护盾/充能罐/阈值盾试炼
                {
                    Vector2 lHub = c + new Vector2(-2.90f, 0f);
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, lHub + new Vector2( 0.00f,  1.85f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, lHub + new Vector2( 0.00f, -1.85f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, lHub + new Vector2(-1.45f,  0.00f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Amplifier, lHub + new Vector2( 1.25f,  0.00f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Prism,     lHub + new Vector2(-0.85f,  1.15f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Prism,     lHub + new Vector2(-0.85f, -1.15f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Prism,     lHub + new Vector2( 0.85f,  1.05f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Prism,     lHub + new Vector2( 0.85f, -1.05f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Normal,    lHub + new Vector2(-1.55f,  2.25f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Normal,    lHub + new Vector2(-1.55f, -2.25f));

                    Vector2 rHub = c + new Vector2(2.75f, 0f);
                    var a1 = BoardSpawner.Instance.SpawnDynamicNode(NodeType.AegisCore, rHub + new Vector2(-0.55f,  2.05f));
                    if (a1 != null) a1.ApplyThresholdShield(1.8f, 12f);
                    var a2 = BoardSpawner.Instance.SpawnDynamicNode(NodeType.AegisCore, rHub + new Vector2(-0.55f, -2.05f));
                    if (a2 != null) a2.ApplyThresholdShield(1.8f, 12f);
                    var s1 = BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, rHub + new Vector2(1.25f, 0.00f));
                    if (s1 != null) s1.ApplyThresholdShield(2.0f, 14f);

                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.HarmonicVault, rHub + new Vector2(-0.95f,  0.65f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.HarmonicVault, rHub + new Vector2(-0.95f, -0.65f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity,   rHub + new Vector2( 1.05f,  1.85f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Normal,        rHub + new Vector2( 1.05f, -1.85f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Nullifier,     c + new Vector2(0.10f, -3.25f));
                    break;
                }

                case 23: // [Level 5-3: ★ 全明星神器带] 三件传奇神器同屏轰炸的宇宙曼陀罗大阵！
                    SpawnRing(NodeType.Normal,        c, 3.55f, 8, 22.5f);
                    SpawnRing(NodeType.Prism,         c, 2.55f, 6, 0f);
                    SpawnRing(NodeType.Amplifier,     c, 1.55f, 6, 30f);
                    SpawnRing(NodeType.Singularity,   c, 3.10f, 4, 45f);
                    SpawnRing(NodeType.HarmonicVault, c, 2.15f, 4, 90f);
                    break;

                case 24: // [Level 5-4: 真空热寂缩圈] 克罗诺斯前哨决战（三黑洞 + 阈值盾 + 充能罐 + 寄生体）
                {
                    SpawnRing(NodeType.Normal,      c, 3.55f, 6, 30f);
                    SpawnRing(NodeType.Prism,       c, 2.25f, 4, 45f);
                    SpawnRing(NodeType.Amplifier,   c, 1.45f, 4, 0f);
                    SpawnRing(NodeType.Singularity, c, 2.85f, 3, 90f);
                    var sh1 = BoardSpawner.Instance.SpawnDynamicNode(NodeType.AegisCore, c + new Vector2(-3.25f,  1.65f));
                    if (sh1 != null) sh1.ApplyThresholdShield(1.8f, 12f);
                    var sh2 = BoardSpawner.Instance.SpawnDynamicNode(NodeType.AegisCore, c + new Vector2( 3.25f, -1.65f));
                    if (sh2 != null) sh2.ApplyThresholdShield(1.8f, 12f);
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.HarmonicVault,   c + new Vector2( 3.15f,  1.75f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.HarmonicVault,   c + new Vector2(-3.15f, -1.75f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.EntropyParasite, c + new Vector2( 0.00f, -3.15f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Nullifier,       c + new Vector2(-3.45f,  0.00f));
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.Nullifier,       c + new Vector2( 3.45f,  0.00f));
                    break;
                }

                default:
                    if (CurrentLevel.IsBossLevel)
                    {
                        BoardSpawner.Instance.SpawnBossEscortWave(Mathf.Max(4, CurrentLevel.Sector * 4));
                    }
                    else
                    {
                        SpawnCuratedLateCampaignBoard(CurrentLevel.LevelIndex, c);
                    }
                    break;
            }
        }

        /// <summary>
        /// Progressive Sector 3-5 board generator that strictly gates obstacles to what Captain Barnaby
        /// has already introduced (no surprise Roguelike obstacle dumps!).
        /// </summary>
        private static void SpawnCuratedLateCampaignBoard(int levelIdx, Vector2 c)
        {
            int sector = (levelIdx - 1) / 5 + 1; // 3, 4, 5
            int normalCount = 8 + sector;        // 11, 12, 13
            SpawnRing(NodeType.Normal, c, 3.15f, normalCount, levelIdx * 17f);
            SpawnRing(NodeType.Prism, c, 2.15f, 3 + (sector >= 4 ? 1 : 0), 30f + levelIdx * 11f);
            SpawnRing(NodeType.Amplifier, c, 1.45f, 2, 0f);
            SpawnRing(NodeType.Singularity, c, 2.35f, sector >= 4 ? 2 : 1, 60f);

            // Introduced in 2-4
            BoardSpawner.Instance.SpawnDynamicNode(NodeType.AegisCore, c + new Vector2(-1.85f,  1.45f));
            BoardSpawner.Instance.SpawnDynamicNode(NodeType.HarmonicVault, c + new Vector2(1.85f, -1.45f));
            if (sector >= 4)
                BoardSpawner.Instance.SpawnDynamicNode(NodeType.SchrodingerBox, c + new Vector2(1.85f, 1.45f));
            // Introduced in 2-1
            BoardSpawner.Instance.SpawnDynamicNode(NodeType.Nullifier, c + new Vector2(-1.65f, -1.55f));
            if (sector >= 5)
                BoardSpawner.Instance.SpawnDynamicNode(NodeType.Nullifier, c + new Vector2(0f, 2.45f));
        }

        private static void SpawnRing(NodeType type, Vector2 center, float radius, int count, float startDeg)
        {
            for (int i = 0; i < count; i++)
            {
                float rad = (startDeg + i * (360f / count)) * Mathf.Deg2Rad;
                BoardSpawner.Instance.SpawnDynamicNode(type, center + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * radius);
            }
        }

        /// <summary>Called on every primary click during Campaign Boss fights to tick the 6-sensor Adaptive Frequency Armor!</summary>
        public void NotifyCampaignPlayerClick()
        {
            if (!IsCampaignActive || !CurrentLevel.IsBossLevel) return;
            if (BossReactorController.Instance == null || !BossReactorController.Instance.IsActive || BossReactorController.Instance.IsShieldBroken) return;
            if (IsFrequencyLocked) return;

            FrequencySensorsRemaining = Mathf.Max(0, FrequencySensorsRemaining - 1);
            if (FrequencySensorsRemaining <= 0)
            {
                TriggerFrequencyLock();
            }
        }

        /// <summary>Called when a Black Hole or OVERDRIVE detonates: pushes back +1 frequency sensor!</summary>
        public void NotifyMajorDisruption()
        {
            if (!IsCampaignActive || !CurrentLevel.IsBossLevel || IsFrequencyLocked) return;
            if (FrequencySensorsRemaining < MaxFrequencySensors)
            {
                FrequencySensorsRemaining++;
                if (FloatingTextPool.Instance != null && BossReactorController.Instance != null)
                    FloatingTextPool.Instance.SpawnText(BossReactorController.Instance.Center2D + Vector2.up * 2.1f, "SENSOR STUNNED +1!", new Color(0.35f, 0.96f, 1f, 1f), 1.0f);
            }
        }

        /// <summary>Called when a Boss shield layer breaks: updates portrait state to ALERT_TENSE and resets frequency sensors!</summary>
        public void NotifyBossLayerBroken(int remainingLayers)
        {
            if (!IsCampaignActive || !CurrentLevel.IsBossLevel) return;
            FrequencySensorsRemaining = MaxFrequencySensors;
            IsFrequencyLocked = false;
            ClearLockBuoys();

            var dossier = CampaignCatalog.GetBossDossier(CurrentLevel.BossId);
            if (remainingLayers > 0)
            {
                if (CampaignCommsUI.Instance != null)
                    CampaignCommsUI.Instance.SetBossState(BossPortraitState.AlertTense, dossier.AlertBark);

                // Chapter 5 Chronos Climax on final shield layer (remainingLayers == 1): 4 Girls Break In!
                if (CurrentLevel.BossId == CampaignBossId.Chronos && remainingLayers == 1 && !_chronosClimaxTriggered)
                {
                    _chronosClimaxTriggered = true;
                    StartCoroutine(ChronosClimaxRescueRoutine());
                }
            }
            else
            {
                if (CampaignCommsUI.Instance != null)
                    CampaignCommsUI.Instance.SetBossState(BossPortraitState.BrokenBlush, dossier.BrokenBark);
            }
        }

        private void TriggerFrequencyLock()
        {
            IsFrequencyLocked = true;
            _lockBuoys.Clear();

            var dossier = CampaignCatalog.GetBossDossier(CurrentLevel.BossId);
            if (CampaignCommsUI.Instance != null)
                CampaignCommsUI.Instance.SetBossState(BossPortraitState.LockSmug, dossier.LockBark);

            Rect b = WaveManager.Instance != null ? WaveManager.Instance.ArenaBounds : new Rect(-4f, -5f, 12f, 10f);
            Vector2 tl = new Vector2(b.xMin + 1.15f, b.yMax - 1.15f);
            Vector2 br = new Vector2(b.xMax - 1.15f, b.yMin + 1.15f);

            if (BoardSpawner.Instance != null)
            {
                _lockBuoys.Add(BoardSpawner.Instance.SpawnDynamicNode(NodeType.Nullifier, tl));
                _lockBuoys.Add(BoardSpawner.Instance.SpawnDynamicNode(NodeType.Nullifier, br));
            }

            if (FloatingTextPool.Instance != null && BossReactorController.Instance != null)
                FloatingTextPool.Instance.SpawnText(BossReactorController.Instance.Center2D + Vector2.up * 2.2f, "FREQUENCY LOCKED! 摧毁对角吸波浮标解除免疫！", new Color(0.88f, 0.36f, 1f, 1f), 1.15f, isHero: true);
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlaySingularityAbsorb();
        }

        private void ClearLockBuoys()
        {
            for (int i = 0; i < _lockBuoys.Count; i++)
            {
                if (_lockBuoys[i] != null && _lockBuoys[i].IsAlive)
                    Destroy(_lockBuoys[i].gameObject);
            }
            _lockBuoys.Clear();
        }

        private void Update()
        {
            if (!IsCampaignActive) return;

            // Live GravityCurrent orbital tidal drift (Sector 3 signature environmental modifier!)
            if (CurrentLevel.Modifier == CampaignEnvModifier.GravityCurrent &&
                GameManager.Instance != null && GameManager.Instance.Phase == GamePhase.Playing &&
                WaveManager.Instance != null &&
                (CampaignCommsUI.Instance == null || !CampaignCommsUI.Instance.IsNpcGuideOpen))
            {
                Vector2 center = WaveManager.Instance.ArenaBounds.center;
                float angRad = -10.5f * Mathf.Deg2Rad * Time.deltaTime; // Smooth clockwise tidal orbit
                float cos = Mathf.Cos(angRad);
                float sin = Mathf.Sin(angRad);
                var nodes = BoardSpawner.ActiveNodes;
                for (int i = 0; i < nodes.Count; i++)
                {
                    var n = nodes[i];
                    if (n == null || !n.IsAlive || n.Type == NodeType.GravityBeacon) continue;
                    Vector2 rel = (Vector2)n.transform.position - center;
                    if (rel.sqrMagnitude < 0.09f) continue;
                    Vector2 rot = new Vector2(rel.x * cos - rel.y * sin, rel.x * sin + rel.y * cos);
                    Vector2 next = center + rot;
                    n.transform.position = new Vector3(next.x, next.y, n.transform.position.z);
                }
            }

            // Live SingularityPull inward radial gravity slope (Sector 5 signature environmental modifier!)
            if (CurrentLevel.Modifier == CampaignEnvModifier.SingularityPull &&
                GameManager.Instance != null && GameManager.Instance.Phase == GamePhase.Playing &&
                WaveManager.Instance != null &&
                (CampaignCommsUI.Instance == null || !CampaignCommsUI.Instance.IsNpcGuideOpen))
            {
                Vector2 center = WaveManager.Instance.ArenaBounds.center;
                float minR = CurrentLevel.IsBossLevel ? 2.35f : 1.15f; // Never crush nodes into the Boss core or a 1px clump
                var nodes = BoardSpawner.ActiveNodes;
                for (int i = 0; i < nodes.Count; i++)
                {
                    var n = nodes[i];
                    if (n == null || !n.IsAlive || n.Type == NodeType.GravityBeacon) continue;
                    Vector2 rel = (Vector2)n.transform.position - center;
                    float dist = rel.magnitude;
                    if (dist <= minR) continue;
                    float step = Mathf.Min(dist - minR, 0.22f * Time.deltaTime);
                    Vector2 next = (Vector2)n.transform.position - (rel / dist) * step;
                    n.transform.position = new Vector3(next.x, next.y, n.transform.position.z);
                }
            }

            if (!IsFrequencyLocked) return;

            // Check if all 2 corner Absorb Reset Buoys have been destroyed -> shatter frequency lock!
            bool anyAlive = false;
            for (int i = 0; i < _lockBuoys.Count; i++)
            {
                if (_lockBuoys[i] != null && _lockBuoys[i].IsAlive) { anyAlive = true; break; }
            }
            if (!anyAlive)
            {
                IsFrequencyLocked = false;
                FrequencySensorsRemaining = MaxFrequencySensors;
                _lockBuoys.Clear();
                var dossier = CampaignCatalog.GetBossDossier(CurrentLevel.BossId);
                if (CampaignCommsUI.Instance != null)
                    CampaignCommsUI.Instance.SetBossState(BossPortraitState.BrokenBlush, dossier.BrokenBark);
                if (FloatingTextPool.Instance != null && BossReactorController.Instance != null)
                    FloatingTextPool.Instance.SpawnText(BossReactorController.Instance.Center2D + Vector2.up * 2.2f, "LOCK SHATTERED! 装甲解除！", new Color(0.32f, 1f, 0.72f, 1f), 1.25f, isHero: true);
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayNodePop(true);
            }
        }

        private IEnumerator ChronosClimaxRescueRoutine()
        {
            // Lock all slots briefly, then 4 recruited girls break in and fill 5 god-tier Artifacts + 3 PULSES!
            if (ModManager.Instance != null)
            {
                var mods = ModManager.Instance.ActiveMods;
                for (int i = 0; i < mods.Count; i++) mods[i].IsDecohered = true;
                GameEvents.RaiseModsChanged();
            }

            if (CampaignCommsUI.Instance != null)
                yield return CampaignCommsUI.Instance.PlayChronosRescueCutsceneRoutine();

            if (ModManager.Instance != null)
            {
                ModManager.Instance.ClearMods();
                string[] godLoadout = { "evo_primordial_pulse", "evo_infinite_cavity", "evo_singularity_heart", "evo_final_symphony", "evo_binary_corona" };
                for (int i = 0; i < godLoadout.Length; i++)
                {
                    var m = ModManager.Instance.CreateModById(godLoadout[i]);
                    if (m != null) ModManager.Instance.AddMod(m);
                }
            }
            if (GameManager.Instance != null)
                GameManager.Instance.GrantCampaignBonusPulses(3);
        }

        /// <summary>Called by GameManager when a Campaign stage is cleared (board cleared or Boss shattered)!</summary>
        public void HandleCampaignStageCleared()
        {
            if (!IsCampaignActive) return;
            CampaignProgress.MarkLevelCleared(CurrentLevel.LevelIndex);

            int bonusCoins = CurrentLevel.RewardCoins + (AcceptedBossWager ? 12 : 0);
            if (GameManager.Instance != null) GameManager.Instance.AddCoins(bonusCoins);
            MetaUpgradeManager.AwardRunShards(CurrentLevel.LevelIndex, GameManager.Instance != null ? GameManager.Instance.PeakMultiplier : 1f, clearedAct3: CurrentLevel.IsBossLevel);

            if (CurrentLevel.IsBossLevel && CurrentLevel.BossId != CampaignBossId.None && CampaignCommsUI.Instance != null)
            {
                var dossier = CampaignCatalog.GetBossDossier(CurrentLevel.BossId);
                CampaignCommsUI.Instance.ShowPostBossChoiceModal(dossier, onRecruited: () =>
                {
                    CampaignProgress.RecruitBoss(CurrentLevel.BossId);

                    // Chapter 3 End (3-5 Vivian): Trigger the 1.0s Singularity Identity Twist!
                    if (CurrentLevel.LevelIndex == 15 && !CampaignProgress.IsSingularityAwakened)
                    {
                        CampaignProgress.IsSingularityAwakened = true;
                        CampaignCommsUI.Instance.PlayChapter3Twist(() => ReturnToStarMapOrNext());
                    }
                    else
                    {
                        ReturnToStarMapOrNext();
                    }
                });
            }
            else
            {
                ReturnToStarMapOrNext();
            }
        }

        public void HandleCampaignStageFailed()
        {
            if (!IsCampaignActive) return;
            // Instant zero-penalty retry for Quantum Bowling (1-3) or any failed Campaign stage!
            if (CampaignCommsUI.Instance != null)
            {
                CampaignCommsUI.Instance.ShowStageRetryModal(CurrentLevel,
                    onRetry: () => StartCampaignLevel(CurrentLevel.LevelIndex),
                    onMap: () =>
                    {
                        ExitCampaign();
                        if (GameManager.Instance != null) GameManager.Instance.ShowTitleScreen();
                        if (CampaignSelectUI.Instance != null) CampaignSelectUI.Instance.Show();
                    });
            }
        }

        private void ReturnToStarMapOrNext()
        {
            int next = CurrentLevel.LevelIndex + 1;
            if (next <= 25)
            {
                // Auto-advance seamlessly into the next Campaign stage (and play next Chapter's comic if crossing into X-1)!
                StartCampaignLevel(next);
            }
            else
            {
                ExitCampaign();
                if (GameManager.Instance != null) GameManager.Instance.ShowTitleScreen();
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// 【实验档案 / 蓝图库 (ARCHIVE & BLUEPRINTS)】 modal accessible from the Start Menu:
    /// - Tab 1: 芯片与神器图鉴 (all 23 base chips + 6 Evolution Artifacts with pagination)
    /// - Tab 2: 障碍与节点图鉴 (all 12 core nodes, threshold armor, tactical beacons, hazards & Schrödinger Box with pagination)
    /// - Tab 3: Boss 机制档案 (3 Reactor Boss archetypes + Endless Thermodynamic Entropy dossier)
    /// - Tab 4: 跨局遗产蓝图 (sealed Big Crunch Legacy Blueprint viewer)
    /// </summary>
    public class ArchiveUI : MonoBehaviour
    {
        public static ArchiveUI Instance { get; private set; }
        public bool IsOpen => _root != null && _root.activeSelf;

        private GameObject _root;
        private GameObject _chipsTabRoot;
        private GameObject _obstaclesTabRoot;
        private GameObject _bossTabRoot;
        private GameObject _legacyTabRoot;

        private Text _chipPageLabel;
        private Text _obsPageLabel;
        private Text _legacyBody;
        private Image _legacyIcon;
        private Image[] _tabBtnImgs;

        private readonly List<IWaveMod> _allEntries = new List<IWaveMod>(32);
        private int _chipPage;
        private int _obsPage;
        private const int ItemsPerPage = 6;

        private struct EntryCell
        {
            public GameObject Go;
            public Image Frame;
            public Image Icon;
            public Text Title;
            public Text Desc;
        }
        private readonly EntryCell[] _chipCells = new EntryCell[ItemsPerPage];
        private readonly EntryCell[] _obsCells = new EntryCell[ItemsPerPage];

        private struct ObstacleEntry
        {
            public string Name;
            public string Tag;
            public Color Accent;
            public Sprite Icon;
            public string Mechanism;
            public string Strategy;
        }
        private readonly List<ObstacleEntry> _obstacleEntries = new List<ObstacleEntry>(14);

        public void Build(RectTransform canvasRoot)
        {
            Instance = this;
            PixelAssetFactory.EnsureInitialized();
            PopulateCatalogEntries();
            PopulateObstacleEntries();

            _root = new GameObject("ArchiveOverlay", typeof(RectTransform), typeof(Image));
            _root.layer = 5;
            var rootRect = _root.GetComponent<RectTransform>();
            rootRect.SetParent(canvasRoot, false);
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;
            _root.GetComponent<Image>().color = new Color(0.015f, 0.022f, 0.052f, 0.94f);

            var panelGo = new GameObject("ArchivePanel", typeof(RectTransform), typeof(Image));
            panelGo.layer = 5;
            var pRect = panelGo.GetComponent<RectTransform>();
            pRect.SetParent(rootRect, false);
            pRect.sizeDelta = new Vector2(920f, 560f);
            var pImg = panelGo.GetComponent<Image>();
            pImg.sprite = PixelAssetFactory.Panel9SliceSprite;
            pImg.type = Image.Type.Sliced;
            pImg.pixelsPerUnitMultiplier = 3.2f;
            pImg.color = new Color(0.75f, 0.90f, 1f, 0.98f);

            CreateText(pRect, "Title", "ARCHIVE & BLUEPRINTS  ·  实验档案库", 22, new Vector2(0f, 240f), new Vector2(680f, 34f), new Color(0.32f, 0.96f, 1f, 1f));

            // 4 Tab Buttons
            string[] tabTitles = { "芯片 & 神器", "障碍 & 节点", "Boss 档案", "遗产蓝图" };
            _tabBtnImgs = new Image[4];
            for (int t = 0; t < 4; t++)
            {
                int idx = t;
                var bGo = new GameObject($"Tab_{t}", typeof(RectTransform), typeof(Image), typeof(Button));
                bGo.layer = 5;
                var bRect = bGo.GetComponent<RectTransform>();
                bRect.SetParent(pRect, false);
                bRect.anchoredPosition = new Vector2(-300f + t * 200f, 192f);
                bRect.sizeDelta = new Vector2(184f, 34f);
                var bImg = bGo.GetComponent<Image>();
                bImg.sprite = PixelAssetFactory.Panel9SliceSprite;
                bImg.type = Image.Type.Sliced;
                bImg.pixelsPerUnitMultiplier = 5f;
                _tabBtnImgs[t] = bImg;
                var btn = bGo.GetComponent<Button>();
                btn.targetGraphic = bImg;
                btn.onClick.AddListener(() => SelectTab(idx));
                CreateText(bRect, "Lbl", tabTitles[t], 13, Vector2.zero, new Vector2(174f, 26f), Color.white);
            }

            float[] cx = { -275f, 0f, 275f };
            float[] cy = { 84f, -72f };

            // Tab 1: Chips & Artifacts Grid (2x3 per page)
            _chipsTabRoot = new GameObject("ChipsTab", typeof(RectTransform));
            _chipsTabRoot.layer = 5;
            var ctRect = _chipsTabRoot.GetComponent<RectTransform>();
            ctRect.SetParent(pRect, false);
            ctRect.sizeDelta = new Vector2(860f, 360f);
            ctRect.anchoredPosition = new Vector2(0f, -14f);

            for (int i = 0; i < ItemsPerPage; i++)
                _chipCells[i] = CreateEntryCell(ctRect, new Vector2(cx[i % 3], cy[i / 3]));

            CreateSmallButton(ctRect, "PrevBtn", "◀ 上一页", new Vector2(-130f, -172f), new Vector2(118f, 30f), new Color(0.32f, 0.82f, 1f, 1f), () => ChangeChipPage(-1));
            _chipPageLabel = CreateText(ctRect, "PageLbl", "1 / 5", 13, new Vector2(0f, -172f), new Vector2(120f, 24f), new Color(0.85f, 0.94f, 1f, 0.95f));
            CreateSmallButton(ctRect, "NextBtn", "下一页 ▶", new Vector2(130f, -172f), new Vector2(118f, 30f), new Color(0.32f, 0.82f, 1f, 1f), () => ChangeChipPage(1));

            // Tab 2: Obstacles & Nodes Compendium (2x3 per page, 2 pages = 12 entries)
            _obstaclesTabRoot = new GameObject("ObstaclesTab", typeof(RectTransform));
            _obstaclesTabRoot.layer = 5;
            var otRect = _obstaclesTabRoot.GetComponent<RectTransform>();
            otRect.SetParent(pRect, false);
            otRect.sizeDelta = new Vector2(860f, 360f);
            otRect.anchoredPosition = new Vector2(0f, -14f);

            for (int i = 0; i < ItemsPerPage; i++)
                _obsCells[i] = CreateEntryCell(otRect, new Vector2(cx[i % 3], cy[i / 3]));

            CreateSmallButton(otRect, "ObsPrevBtn", "◀ 上一页", new Vector2(-130f, -172f), new Vector2(118f, 30f), new Color(0.32f, 0.82f, 1f, 1f), () => ChangeObstaclePage(-1));
            _obsPageLabel = CreateText(otRect, "ObsPageLbl", "1 / 2", 13, new Vector2(0f, -172f), new Vector2(120f, 24f), new Color(0.85f, 0.94f, 1f, 0.95f));
            CreateSmallButton(otRect, "ObsNextBtn", "下一页 ▶", new Vector2(130f, -172f), new Vector2(118f, 30f), new Color(0.32f, 0.82f, 1f, 1f), () => ChangeObstaclePage(1));

            // Tab 3: Boss Dossier + Endless Entropy Notes
            _bossTabRoot = new GameObject("BossTab", typeof(RectTransform));
            _bossTabRoot.layer = 5;
            var btRect = _bossTabRoot.GetComponent<RectTransform>();
            btRect.SetParent(pRect, false);
            btRect.sizeDelta = new Vector2(860f, 360f);
            btRect.anchoredPosition = new Vector2(0f, -14f);

            BossArchetype[] bosses = { BossArchetype.DeflectorCore, BossArchetype.InsulatedSingularity, BossArchetype.TwinSupernova };
            string[] bossActs = { "Act 1 (R4) · 2 层护盾", "Act 2 (R8) · 2 层护盾", "Act 3~5 (R12/16/20) · 3 层护盾" };
            for (int b = 0; b < 3; b++)
            {
                var bCard = new GameObject($"BossCard_{b}", typeof(RectTransform), typeof(Image));
                bCard.layer = 5;
                var br = bCard.GetComponent<RectTransform>();
                br.SetParent(btRect, false);
                br.anchoredPosition = new Vector2(0f, 110f - b * 92f);
                br.sizeDelta = new Vector2(810f, 80f);
                var bi = bCard.GetComponent<Image>();
                bi.sprite = PixelAssetFactory.RecessedSlotSprite;
                bi.color = Color.Lerp(new Color(0.20f, 0.28f, 0.40f, 0.9f), BossCatalog.GetAccentColor(bosses[b]), 0.35f);

                var t1 = CreateText(br, "Name", $"【{BossCatalog.GetTitle(bosses[b])}】  —  {bossActs[b]}", 15, new Vector2(0f, 16f), new Vector2(760f, 22f), BossCatalog.GetAccentColor(bosses[b]));
                t1.alignment = TextAnchor.MiddleLeft;
                var t2 = CreateText(br, "Mech", BossCatalog.GetShortMechanism(bosses[b]), 12, new Vector2(0f, -14f), new Vector2(760f, 26f), new Color(0.88f, 0.94f, 1f, 0.95f));
                t2.alignment = TextAnchor.MiddleLeft;
            }

            // Endless Thermodynamic Entropy dossier strip at bottom of Boss Tab
            var entCard = new GameObject("EntropyCard", typeof(RectTransform), typeof(Image));
            entCard.layer = 5;
            var er = entCard.GetComponent<RectTransform>();
            er.SetParent(btRect, false);
            er.anchoredPosition = new Vector2(0f, -152f);
            er.sizeDelta = new Vector2(810f, 64f);
            var ei = entCard.GetComponent<Image>();
            ei.sprite = PixelAssetFactory.RecessedSlotSprite;
            ei.color = new Color(0.26f, 0.14f, 0.34f, 0.88f);
            var et = CreateText(er, "EntropyTxt",
                "【无尽热力学熵增 (R21+)】 R21 熵增I：递归/反射上限-1  |  R25 熵增II：刷新翻倍且Boss随机禁用1槽  |  R29 熵增III：初始PULSE-1且Boss护盾自回 15%\n" +
                "<color=#FFD966>★ 核心破局机制：无尽模式中每达成连击回能或引爆黑洞可无限次回复 PULSE！</color>",
                11, Vector2.zero, new Vector2(770f, 52f), new Color(0.92f, 0.84f, 1f, 0.95f));
            et.supportRichText = true;
            et.horizontalOverflow = HorizontalWrapMode.Wrap;
            et.lineSpacing = 1.25f;

            // Tab 4: Legacy Blueprint
            _legacyTabRoot = new GameObject("LegacyTab", typeof(RectTransform));
            _legacyTabRoot.layer = 5;
            var ltRect = _legacyTabRoot.GetComponent<RectTransform>();
            ltRect.SetParent(pRect, false);
            ltRect.sizeDelta = new Vector2(860f, 360f);
            ltRect.anchoredPosition = new Vector2(0f, -14f);

            var legIconGo = new GameObject("LegacyIcon", typeof(RectTransform), typeof(Image));
            legIconGo.layer = 5;
            var liRect = legIconGo.GetComponent<RectTransform>();
            liRect.SetParent(ltRect, false);
            liRect.anchoredPosition = new Vector2(0f, 86f);
            liRect.sizeDelta = new Vector2(84f, 84f);
            _legacyIcon = legIconGo.GetComponent<Image>();

            _legacyBody = CreateText(ltRect, "LegacyBody", "", 15, new Vector2(0f, -34f), new Vector2(720f, 140f), Color.white);
            _legacyBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            _legacyBody.lineSpacing = 1.35f;

            // Close Button
            CreateSmallButton(pRect, "CloseBtn", "返回主菜单", new Vector2(0f, -242f), new Vector2(200f, 38f), new Color(1f, 0.40f, 0.52f, 1f), Hide);

            SelectTab(0);
            _root.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Show()
        {
            if (_root == null) return;
            _root.SetActive(true);
            RefreshLegacyTab();
            RenderChipPage();
            RenderObstaclePage();
        }

        public void Hide()
        {
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
            if (_root != null) _root.SetActive(false);
        }

        private void PopulateCatalogEntries()
        {
            _allEntries.Clear();
            string[] ids =
            {
                "base_pulse", "high_freq_frag", "phase_laser", "gravity_well",
                "square_matrix", "chord_tether", "orbital_boomerang",
                "planck_shear", "chain_cracker", "capital_overdrive", "focus_lens",
                "overclock_capacitor", "final_verdict", "event_horizon", "accretion_resonance",
                "chain_singularity", "phase_interferometer", "echo_chamber", "superconduct_weave",
                "holographic_cavity", "quantum_entangle", "stardust_incubator", "optic_multiplier",
                "supernova_refraction", "glass_resonator", "quantum_dice",
                "evo_primordial_pulse", "evo_infinite_cavity", "evo_gatling_storm",
                "evo_singularity_heart", "evo_supernova_prism", "evo_final_symphony",
                "evo_tesseract_array", "evo_celestial_harp", "evo_binary_corona"
            };
            if (ModManager.Instance == null) return;
            for (int i = 0; i < ids.Length; i++)
            {
                var m = ModManager.Instance.CreateModById(ids[i]);
                if (m != null) _allEntries.Add(m);
            }
        }

        private void PopulateObstacleEntries()
        {
            _obstacleEntries.Clear();

            // Page 1: Core Nodes & High-Value Targets
            _obstacleEntries.Add(new ObstacleEntry
            {
                Name = "普通微粒",
                Tag = "基础节点",
                Accent = new Color(0.84f, 0.94f, 1.00f, 1f),
                Icon = PixelAssetFactory.NormalNodeSprite,
                Mechanism = "最轻量的星尘微粒，任意波纹或激光均可直接引爆得分。",
                Strategy = "用于串联连击；搭配《星尘孵化器》可转化为双星棱镜。"
            });
            _obstacleEntries.Add(new ObstacleEntry
            {
                Name = "双星棱镜",
                Tag = "连锁核心",
                Accent = new Color(0.24f, 0.94f, 1.00f, 1f),
                Icon = PixelAssetFactory.PrismNodeSprite,
                Mechanism = "受击引爆后向四周折射 1 道次生波，延长连锁覆盖范围。",
                Strategy = "优先引爆密集棱镜群，制造多道波纹交汇触发双波干涉。"
            });
            _obstacleEntries.Add(new ObstacleEntry
            {
                Name = "声学谐振环",
                Tag = "倍率增幅",
                Accent = new Color(1.00f, 0.72f, 0.22f, 1f),
                Icon = PixelAssetFactory.AmplifierNodeSprite,
                Mechanism = "引爆后使本回合全局倍率 +2x，可被《玻璃谐振器》改写为乘算。",
                Strategy = "尽量在引爆高分目标或黑洞前先引爆谐振环以放大收益。"
            });
            _obstacleEntries.Add(new ObstacleEntry
            {
                Name = "黑洞奇点",
                Tag = "高危奇点",
                Accent = new Color(0.88f, 0.34f, 1.00f, 1f),
                Icon = PixelAssetFactory.SingularityRingSprite,
                Mechanism = "单波无法引爆！需双波短窗夹击（或激光穿透+反弹≥2）方可引爆。",
                Strategy = "引爆后全局倍率 ×2.5、回复 +1 PULSE 并释放巨型冲击波。"
            });
            _obstacleEntries.Add(new ObstacleEntry
            {
                Name = "相位护盾核",
                Tag = "双段破盾",
                Accent = new Color(0.26f, 0.96f, 0.64f, 1f),
                Icon = PixelAssetFactory.AegisCoreSprite,
                Mechanism = "自带相位护盾：第 1 击破盾（1.4s 脆弱窗），第 2 击彻底引爆。",
                Strategy = "借棱镜次生波或连发波快速补刀，爆出双波 +4x 倍率与赏金。"
            });
            _obstacleEntries.Add(new ObstacleEntry
            {
                Name = "紫金充能罐",
                Tag = "充能金库",
                Accent = new Color(1.00f, 0.80f, 0.28f, 1f),
                Icon = PixelAssetFactory.HarmonicVaultCoreSprite,
                Mechanism = "前 2 次受击吸收波纹能量并阻断扩散；第 3 击过载彻底引爆！",
                Strategy = "前期易卡连锁，后期弹幕喂饱后吐出倍率 ×2、+1 PULSE 与重赏。"
            });

            // Page 2: Threshold Armor, Beacons, Hazards & Quantum Gambling
            _obstacleEntries.Add(new ObstacleEntry
            {
                Name = "硬门槛阻尼盾",
                Tag = "阈值护甲",
                Accent = new Color(0.42f, 0.86f, 0.98f, 1f),
                Icon = PixelAssetFactory.AegisShieldSprite,
                Mechanism = "Act 2 起附加于高级节点外围，标注击穿门槛（威力或倍率要求）。",
                Strategy = "低威力波会被弹开；靠高倍率、穿甲激光或《光频倍增器》击穿。"
            });
            _obstacleEntries.Add(new ObstacleEntry
            {
                Name = "引力奇点信标",
                Tag = "战术信标",
                Accent = new Color(0.76f, 0.44f, 1.00f, 1f),
                Icon = PixelAssetFactory.SingularityCoreSprite,
                Mechanism = "右键消耗 1 PULSE 布设，瞬间拉拢周围 3.2u 节点后悬浮待命。",
                Strategy = "先右键跨孤岛聚怪布阵，再用下一发波纹/激光扫过引爆 1.8x 冲击波。"
            });
            _obstacleEntries.Add(new ObstacleEntry
            {
                Name = "薛定谔双态黑匣",
                Tag = "量子赌博",
                Accent = new Color(1.00f, 0.56f, 0.24f, 1f),
                Icon = PixelAssetFactory.HarmonicVaultRingSprite,
                Mechanism = "每 0.45s 切换金/红态：金态倍率×2+4微波；红态吞波并赔付+4$。",
                Strategy = "看准金光闪烁卡点出手搏暴击，或故意喂红态赚取保险金。"
            });
            _obstacleEntries.Add(new ObstacleEntry
            {
                Name = "反相中和雷",
                Tag = "阻断陷阱",
                Accent = new Color(1.00f, 0.30f, 0.38f, 1f),
                Icon = PixelAssetFactory.NullifierHazardSprite,
                Mechanism = "散发反相干扰场，吸收并提前终止触碰它的低阶波纹传播。",
                Strategy = "规划落点绕开阻断线，或以高阶冲击波/穿透激光强行拔除。"
            });
            _obstacleEntries.Add(new ObstacleEntry
            {
                Name = "波动反冲雷",
                Tag = "高危陷阱",
                Accent = new Color(1.00f, 0.42f, 0.18f, 1f),
                Icon = PixelAssetFactory.VolatileMineSprite,
                Mechanism = "极不稳定的反冲节点，前期盲目乱点误触将打乱阵型与连锁节奏。",
                Strategy = "谨慎选择落点避免误触，待后期构筑成型后一并清场碾压。"
            });
            _obstacleEntries.Add(new ObstacleEntry
            {
                Name = "熵增寄生体",
                Tag = "熵增障碍",
                Accent = new Color(0.90f, 0.24f, 0.62f, 1f),
                Icon = PixelAssetFactory.EntropyParasiteSprite,
                Mechanism = "高压关卡中汲取残留波纹能量自我强化，拖慢清场与破盾节奏。",
                Strategy = "优先通过双波干涉、黑洞冲击波或聚焦激光将其快速点杀。"
            });
        }

        private void SelectTab(int tabIdx)
        {
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
            _chipsTabRoot.SetActive(tabIdx == 0);
            _obstaclesTabRoot.SetActive(tabIdx == 1);
            _bossTabRoot.SetActive(tabIdx == 2);
            _legacyTabRoot.SetActive(tabIdx == 3);

            for (int i = 0; i < _tabBtnImgs.Length; i++)
                _tabBtnImgs[i].color = i == tabIdx ? new Color(0.24f, 0.90f, 1f, 1f) : new Color(0.24f, 0.34f, 0.48f, 0.85f);

            if (tabIdx == 0) RenderChipPage();
            else if (tabIdx == 1) RenderObstaclePage();
            else if (tabIdx == 3) RefreshLegacyTab();
        }

        private void ChangeChipPage(int delta)
        {
            int totalPages = Mathf.Max(1, Mathf.CeilToInt(_allEntries.Count / (float)ItemsPerPage));
            _chipPage = (_chipPage + delta + totalPages) % totalPages;
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
            RenderChipPage();
        }

        private void ChangeObstaclePage(int delta)
        {
            int totalPages = Mathf.Max(1, Mathf.CeilToInt(_obstacleEntries.Count / (float)ItemsPerPage));
            _obsPage = (_obsPage + delta + totalPages) % totalPages;
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
            RenderObstaclePage();
        }

        private void RenderChipPage()
        {
            if (_allEntries.Count == 0) PopulateCatalogEntries();
            int totalPages = Mathf.Max(1, Mathf.CeilToInt(_allEntries.Count / (float)ItemsPerPage));
            _chipPage = Mathf.Clamp(_chipPage, 0, totalPages - 1);
            if (_chipPageLabel != null) _chipPageLabel.text = $"{_chipPage + 1} / {totalPages}";

            int start = _chipPage * ItemsPerPage;
            for (int i = 0; i < ItemsPerPage; i++)
            {
                int idx = start + i;
                if (idx < _allEntries.Count)
                {
                    var m = _allEntries[idx];
                    bool lockedAdv = m.IsAdvancedWeapon && !m.IsEvolution && !WeaponUnlockManager.IsUnlocked(m.Id);
                    string role = m.IsEvolution ? "★" : (m.IsAdvancedWeapon ? "✦" : (m.IsMainWeapon ? "⚔" : "◈"));
                    _chipCells[i].Frame.color = lockedAdv ? new Color(0.40f, 0.34f, 0.52f, 0.72f)
                        : (m.IsEvolution ? new Color(1f, 0.78f, 0.22f, 0.95f)
                        : (m.IsAdvancedWeapon ? new Color(0.84f, 0.40f, 1.00f, 0.94f)
                        : (m.IsMainWeapon ? new Color(1f, 0.54f, 0.18f, 0.92f) : new Color(0.32f, 0.78f, 1f, 0.88f))));
                    _chipCells[i].Icon.sprite = PixelAssetFactory.GetModIconSprite(m.Id);
                    _chipCells[i].Icon.color = lockedAdv ? new Color(0.45f, 0.45f, 0.52f, 0.75f) : Color.white;
                    _chipCells[i].Title.text = lockedAdv
                        ? $"🔒 {m.DisplayName} [高级主武]"
                        : $"{role} {m.DisplayName} [{m.ShortTag}]";
                    string hint = lockedAdv
                        ? $"\n<color=#E08CFF>{WeaponUnlockManager.GetUnlockHint(m.Id)}</color>"
                        : (string.IsNullOrEmpty(m.RecipeHint) ? "" : $"\n<color=#FFD966>{m.RecipeHint}</color>");
                    _chipCells[i].Desc.supportRichText = true;
                    _chipCells[i].Desc.text = m.Description + hint;
                    _chipCells[i].Go.SetActive(true);
                }
                else
                {
                    _chipCells[i].Go.SetActive(false);
                }
            }
        }

        private void RenderObstaclePage()
        {
            if (_obstacleEntries.Count == 0) PopulateObstacleEntries();
            int totalPages = Mathf.Max(1, Mathf.CeilToInt(_obstacleEntries.Count / (float)ItemsPerPage));
            _obsPage = Mathf.Clamp(_obsPage, 0, totalPages - 1);
            if (_obsPageLabel != null) _obsPageLabel.text = $"{_obsPage + 1} / {totalPages}";

            int start = _obsPage * ItemsPerPage;
            for (int i = 0; i < ItemsPerPage; i++)
            {
                int idx = start + i;
                if (idx < _obstacleEntries.Count)
                {
                    var e = _obstacleEntries[idx];
                    _obsCells[i].Frame.color = new Color(e.Accent.r, e.Accent.g, e.Accent.b, 0.88f);
                    _obsCells[i].Icon.sprite = e.Icon != null ? e.Icon : PixelAssetFactory.NormalNodeSprite;
                    _obsCells[i].Icon.color = Color.Lerp(e.Accent, Color.white, 0.30f);
                    _obsCells[i].Title.text = $"{e.Name} [{e.Tag}]";
                    _obsCells[i].Desc.supportRichText = true;
                    _obsCells[i].Desc.text = $"{e.Mechanism}\n<color=#8CE8FF>对策：{e.Strategy}</color>";
                    _obsCells[i].Go.SetActive(true);
                }
                else
                {
                    _obsCells[i].Go.SetActive(false);
                }
            }
        }

        private void RefreshLegacyTab()
        {
            string legId = ModManager.LegacyBlueprintId;
            if (!string.IsNullOrEmpty(legId) && ModManager.Instance != null)
            {
                var m = ModManager.Instance.CreateModById(legId);
                if (m != null)
                {
                    _legacyIcon.sprite = PixelAssetFactory.GetModIconSprite(m.Id);
                    _legacyIcon.color = Color.white;
                    _legacyBody.text =
                        $"<color=#FFD966>★ 已封存跨局遗产蓝图：【{m.DisplayName}】</color>\n" +
                        $"{m.Description}\n" +
                        $"该芯片在后续所有对局中均带有金色 #遗产 编号并自带额外增幅！";
                    _legacyBody.supportRichText = true;
                    return;
                }
            }
            _legacyIcon.sprite = PixelAssetFactory.PixelCrossSprite;
            _legacyIcon.color = new Color(0.4f, 0.5f, 0.65f, 0.5f);
            _legacyBody.text =
                "尚未封存跨局遗产蓝图\n\n" +
                "触发方式：进入【无尽模式 R21+】，单发连锁算力突破 1.00e15\n" +
                "或 60 道活跃波纹满载持续 3 秒触发【宇宙奇点大坍缩】即可封存核心神装！";
        }

        private EntryCell CreateEntryCell(RectTransform parent, Vector2 pos)
        {
            var go = new GameObject("ArchiveCell", typeof(RectTransform), typeof(Image));
            go.layer = 5;
            var r = go.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchoredPosition = pos;
            r.sizeDelta = new Vector2(262f, 142f);
            var f = go.GetComponent<Image>();
            f.sprite = PixelAssetFactory.RecessedSlotSprite;

            var icGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            icGo.layer = 5;
            var ir = icGo.GetComponent<RectTransform>();
            ir.SetParent(r, false);
            ir.anchoredPosition = new Vector2(-92f, 36f);
            ir.sizeDelta = new Vector2(44f, 44f);
            var ic = icGo.GetComponent<Image>();

            var t = CreateText(r, "Title", "", 13, new Vector2(24f, 36f), new Vector2(180f, 24f), Color.white);
            t.alignment = TextAnchor.MiddleLeft;
            var d = CreateText(r, "Desc", "", 10, new Vector2(0f, -22f), new Vector2(238f, 76f), new Color(0.88f, 0.94f, 1f, 0.95f));
            d.horizontalOverflow = HorizontalWrapMode.Wrap;
            d.verticalOverflow = VerticalWrapMode.Truncate;
            d.lineSpacing = 1.18f;

            return new EntryCell { Go = go, Frame = f, Icon = ic, Title = t, Desc = d };
        }

        private static void CreateSmallButton(RectTransform parent, string name, string label, Vector2 pos, Vector2 size, Color col, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.layer = 5;
            var r = go.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = PixelAssetFactory.Panel9SliceSprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 6f;
            img.color = col;
            var b = go.GetComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(onClick);
            CreateText(r, "Lbl", label, 13, Vector2.zero, size - new Vector2(12f, 4f), Color.white);
        }

        private static Text CreateText(RectTransform parent, string name, string content, int size, Vector2 pos, Vector2 sz, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.layer = 5;
            var r = go.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchoredPosition = pos;
            r.sizeDelta = sz;
            var t = go.GetComponent<Text>();
            PixelAssetFactory.StylePixelText(t, size, col);
            t.text = content;
            t.raycastTarget = false;
            return t;
        }
    }
}

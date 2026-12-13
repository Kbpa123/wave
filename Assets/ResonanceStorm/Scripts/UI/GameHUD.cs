using UnityEngine;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// Balatro-style Left Tactical Console (18% width) + Full-Height Right Playfield HUD:
    /// - Zero top horizontal bar; right 82% playfield spans 100% top-to-bottom.
    /// - Top of console: Large glowing score + bar + neon magenta x1 MULT badge.
    /// - Middle of console: ROUND, Coins ($), and 3 glowing energy-tube PULSES.
    /// - Bottom of console: 5 enlarged physical chip Mod slots in 2 vertical columns.
    /// - Bottom-right screen corner: minimal translucent "?" tutorial button.
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        public static GameHUD Instance { get; private set; }

        private const float ConsoleWidth = 258f; // Sculpted armored console chassis width
        private const float BayCenterX = -17f;   // Horizontal center of the 3 recessed display bays inside the chassis

        private GameObject _gameplayHudRoot;
        private JuicyProgressBar _progressBar;
        private Text _roundText;
        private Text _coinsText;
        private Text _pulsesLabel;
        private Image[] _pulseTubeFills;
        private Text _modulesHeader;
        private RectTransform _modSlotsRoot;
        private readonly RectTransform[] _modSlotRects = new RectTransform[ModManager.MaxSlots];
        private Camera _uiCamera;

        private float _scorePunchScale = 1f;
        private float _coinsPunchScale = 1f;
        private int _clicksRemaining = 3;

        private GameObject _gameOverPanel;
        private Text _gameOverSummary;
        private GameObject _victoryPanel;
        private Text _victorySummary;
        private GameObject _bigCrunchPanel;
        private Text _bigCrunchSummary;
        private Button _bigCrunchSealBtn;
        private Text _bigCrunchSealLabel;
        private IWaveMod _pendingLegacyMod;
        private GameObject _pauseMenuPanel;

        public bool IsPauseMenuOpen => _pauseMenuPanel != null && _pauseMenuPanel.activeSelf;

        private GameObject _bossBanner;
        private Image _bossBannerBg;
        private Text _bossBannerTxt;

        private GameObject _tutorialBanner;
        private Text _tutorialTitle;
        private Text _tutorialDesc;
        private GameObject _replayTutorialBtn;

        private GameObject _modTooltipPanel;
        private RectTransform _modTooltipRect;
        private Text _modTooltipTitle;
        private Text _modTooltipDesc;

        public void Build(RectTransform canvasRoot, Camera worldCam, Camera uiCam)
        {
            Instance = this;
            _uiCamera = uiCam;
            PixelAssetFactory.EnsureInitialized();

            // 1. Floating text layer (behind HUD panels)
            var floatGo = new GameObject("FloatingTextPool", typeof(RectTransform));
            floatGo.layer = 5;
            var floatRect = floatGo.GetComponent<RectTransform>();
            floatRect.SetParent(canvasRoot, false);
            floatRect.anchorMin = Vector2.zero;
            floatRect.anchorMax = Vector2.one;
            floatRect.offsetMin = Vector2.zero;
            floatRect.offsetMax = Vector2.zero;
            var floatPool = floatGo.AddComponent<FloatingTextPool>();
            floatPool.Initialize(worldCam, uiCam, canvasRoot);

            // 2. Gameplay HUD container (hidden on Title Screen)
            _gameplayHudRoot = new GameObject("GameplayHUD_Group", typeof(RectTransform));
            _gameplayHudRoot.layer = 5;
            var hudRect = _gameplayHudRoot.GetComponent<RectTransform>();
            hudRect.SetParent(canvasRoot, false);
            hudRect.anchorMin = Vector2.zero;
            hudRect.anchorMax = Vector2.one;
            hudRect.offsetMin = Vector2.zero;
            hudRect.offsetMax = Vector2.zero;

            // 2b. Matching Gunmetal Oscilloscope Viewport Bezel + Inner Shadow (Top, Bottom, Right edges)
            var frameGo = new GameObject("ViewportFrameUI", typeof(RectTransform));
            frameGo.layer = 5;
            frameGo.AddComponent<ViewportFrameUI>().Build(hudRect);

            // 3. Sculpted Pixel-Art Left Tactical Instrument Chassis (ui_left_console.png, zero straight divider line!)
            var consoleGo = new GameObject("LeftTacticalConsole", typeof(RectTransform), typeof(Image));
            consoleGo.layer = 5;
            var consoleRect = consoleGo.GetComponent<RectTransform>();
            consoleRect.SetParent(hudRect, false);
            consoleRect.anchorMin = new Vector2(0f, 0f);
            consoleRect.anchorMax = new Vector2(0f, 1f);
            consoleRect.pivot = new Vector2(0f, 0.5f);
            consoleRect.anchoredPosition = Vector2.zero;
            consoleRect.sizeDelta = new Vector2(ConsoleWidth, 0f);

            var consoleBg = consoleGo.GetComponent<Image>();
            _consoleFrameImg = consoleBg;
            if (PixelAssetFactory.LeftConsoleArtSprite != null)
            {
                consoleBg.sprite = PixelAssetFactory.LeftConsoleArtSprite;
                consoleBg.type = Image.Type.Simple;
                consoleBg.color = Color.white;
            }
            else
            {
                consoleBg.color = new Color(0.024f, 0.035f, 0.075f, 0.88f);
            }

            // Living 3D + Pixel-Shader quantum instrument VFX (chassis LEDs + Bay 1 wave + Bay 2 lightning + Bay 3 circuit pulses)
            var ambientVfxGo = new GameObject("ConsoleAmbientVFX", typeof(RectTransform));
            ambientVfxGo.layer = 5;
            ambientVfxGo.transform.SetParent(consoleRect, false);
            ambientVfxGo.AddComponent<ConsoleAmbientVFX>().Build(consoleRect, consoleBg);

            // Iron-Man-style 3D mechanical transforming armor flaps along the right silhouette
            var armorRigGo = new GameObject("IronManArmorRig", typeof(RectTransform));
            armorRigGo.layer = 5;
            armorRigGo.transform.SetParent(consoleRect, false);
            armorRigGo.AddComponent<IronManArmorRig>().Build(consoleRect);

            // === BAY 1 (TOP): Large Glowing Score + Dual Energy Bar ===
            var progGo = new GameObject("JuicyProgressBar", typeof(RectTransform));
            progGo.layer = 5;
            _progressBar = progGo.AddComponent<JuicyProgressBar>();
            _progressBar.Build(consoleRect);

            // === BAY 2 (MIDDLE): Neon Magenta Multiplier + Live Oscilloscope + ROUND / $ / 3 Energy Tubes ===
            var multGo = new GameObject("MultiplierBadge", typeof(RectTransform));
            multGo.layer = 5;
            multGo.AddComponent<MultiplierBadgeUI>().Build(consoleRect);

            var miniOscGo = new GameObject("MiniOscilloscope", typeof(RectTransform));
            miniOscGo.layer = 5;
            miniOscGo.AddComponent<MiniOscilloscopeUI>().Build(consoleRect);

            _roundText = CreateConsoleText(consoleRect, "RoundText", "ROUND 1", 16, new Vector2(BayCenterX - 36f, -274f), new Vector2(98f, 22f), new Color(0.92f, 0.96f, 1f, 1f), TextAnchor.MiddleLeft);
            _coinsText = CreateConsoleText(consoleRect, "CoinsText", "0 $", 16, new Vector2(BayCenterX + 46f, -274f), new Vector2(74f, 22f), new Color(1f, 0.84f, 0.24f, 1f), TextAnchor.MiddleRight);

            _pulsesLabel = CreateConsoleText(consoleRect, "PulsesLabel", "PULSES", 11, new Vector2(BayCenterX, -301f), new Vector2(166f, 16f), new Color(0.45f, 0.80f, 0.95f, 0.88f), TextAnchor.MiddleLeft);
            BuildPulseEnergyTubes(consoleRect, -324f);

            // === BAY 3 (BOTTOM): 5 Enlarged Physical Chip Mod Slots (2 vertical columns) ===
            _modulesHeader = CreateConsoleText(consoleRect, "ModulesHeader", "MODULES  0 / 5", 11, new Vector2(BayCenterX, -396f), new Vector2(166f, 16f), new Color(0.45f, 0.80f, 0.95f, 0.88f), TextAnchor.MiddleLeft);

            var modBarGo = new GameObject("OwnedModSlots", typeof(RectTransform));
            modBarGo.layer = 5;
            _modSlotsRoot = modBarGo.GetComponent<RectTransform>();
            _modSlotsRoot.SetParent(consoleRect, false);
            _modSlotsRoot.anchorMin = new Vector2(0.5f, 1f);
            _modSlotsRoot.anchorMax = new Vector2(0.5f, 1f);
            _modSlotsRoot.pivot = new Vector2(0.5f, 1f);
            _modSlotsRoot.anchoredPosition = new Vector2(BayCenterX, -416f);
            _modSlotsRoot.sizeDelta = new Vector2(174f, 280f);

            // 3b. Vampire-Survivors Energy Shard Absorption Pool
            var shardGo = new GameObject("EnergyShardPool", typeof(RectTransform));
            shardGo.layer = 5;
            var shardRect = shardGo.GetComponent<RectTransform>();
            shardRect.SetParent(canvasRoot, false);
            shardRect.anchorMin = Vector2.zero;
            shardRect.anchorMax = Vector2.one;
            shardRect.offsetMin = Vector2.zero;
            shardRect.offsetMax = Vector2.zero;
            var shardPool = shardGo.AddComponent<EnergyShardPool>();
            shardPool.Initialize(worldCam, canvasRoot);
            shardPool.BindTargets(_progressBar.ScoreTextRect, _coinsText.rectTransform);

            // 3c. Left-to-Right Mod Trigger Laser Beam Pool (0.15s energy link on trigger)
            var laserGo = new GameObject("ModLaserBeamUI", typeof(RectTransform));
            laserGo.layer = 5;
            var laserRect = laserGo.GetComponent<RectTransform>();
            laserRect.SetParent(canvasRoot, false);
            laserRect.anchorMin = Vector2.zero;
            laserRect.anchorMax = Vector2.one;
            laserRect.offsetMin = Vector2.zero;
            laserRect.offsetMax = Vector2.zero;
            laserGo.AddComponent<ModLaserBeamUI>().Initialize(worldCam, canvasRoot);

            // 4. Tutorial Banner (centered over Right Playfield) & Bottom-Right Minimal "?" Button
            BuildTutorialUI(hudRect);

            // 4b. Boss Anomaly Preview / Active Strip (top of Right Playfield)
            BuildBossBanner(hudRect);

            // 4c. Bottom-Right 2-Slot Active Tuning Command (Consumable) Bar
            var cmdGo = new GameObject("ConsumableBarHost", typeof(RectTransform));
            cmdGo.layer = 5;
            cmdGo.transform.SetParent(hudRect, false);
            cmdGo.AddComponent<ConsumableBarUI>().Build(hudRect);

            // 5. Mod Hover Chinese Tooltip (pops right beside the left console)
            BuildModTooltip(hudRect);

            // 6. Shop UI
            var shopGo = new GameObject("ShopUI", typeof(RectTransform));
            shopGo.layer = 5;
            shopGo.AddComponent<ShopUI>().Build(canvasRoot, uiCam);

            // 6a. Post-Elite / Post-Boss Singularity Decoder Roulette Modal
            var decGo = new GameObject("SingularityDecoderUI", typeof(RectTransform));
            decGo.layer = 5;
            decGo.AddComponent<SingularityDecoderUI>().Build(canvasRoot);

            // 6b. Starter Protocol 3-Choice Modal (with Balatro 3D tilt & shimmer!)
            var protoGo = new GameObject("ProtocolSelectUI", typeof(RectTransform));
            protoGo.layer = 5;
            protoGo.AddComponent<ProtocolSelectUI>().Build(canvasRoot, uiCam);

            // 7. Game Over, Act 5 Victory, THE BIG CRUNCH & ESC Pause Menu Panels
            BuildGameOverPanel(canvasRoot);
            BuildVictoryPanel(canvasRoot);
            BuildBigCrunchPanel(canvasRoot);
            BuildPauseMenuPanel(canvasRoot);

            // 8. Minimalist Title / Start Screen
            var titleGo = new GameObject("TitleScreenUI", typeof(RectTransform));
            titleGo.layer = 5;
            titleGo.AddComponent<TitleScreenUI>().Build(canvasRoot, uiCam);

            // 8b. Out-of-Run Meta-Progression Laboratory Modal (sits above TitleScreen)
            var metaGo = new GameObject("MetaUpgradeUI", typeof(RectTransform));
            metaGo.layer = 5;
            metaGo.AddComponent<MetaUpgradeUI>().Build(canvasRoot, uiCam);

            // 8c. Archive & Legacy Blueprints Compendium Modal (sits above TitleScreen)
            var archGo = new GameObject("ArchiveUI", typeof(RectTransform));
            archGo.layer = 5;
            archGo.AddComponent<ArchiveUI>().Build(canvasRoot);

            // 8d. v6.0 Outer-Space Campaign Director, Animated Boss Comms & 25-Level Star Map
            CampaignManager.EnsureInstance();
            var commsGo = new GameObject("CampaignCommsUI", typeof(RectTransform));
            commsGo.layer = 5;
            commsGo.AddComponent<CampaignCommsUI>().Build(canvasRoot);

            var campMapGo = new GameObject("CampaignSelectUI", typeof(RectTransform));
            campMapGo.layer = 5;
            campMapGo.AddComponent<CampaignSelectUI>().Build(canvasRoot);

            // 9. Topmost Quantum Oscilloscope Overlay (6% CRT scanlines + edge rulers + live monitor telemetry)
            var oscGo = new GameObject("OscilloscopeOverlayUI", typeof(RectTransform));
            oscGo.layer = 5;
            oscGo.AddComponent<OscilloscopeOverlayUI>().Build(canvasRoot, worldCam);

            // Subscribe events
            GameEvents.OnRoundStarted += r =>
            {
                if (_roundText != null)
                {
                    if (CampaignManager.Instance != null && CampaignManager.Instance.IsCampaignActive)
                        _roundText.text = $"战役 {CampaignManager.Instance.CurrentLevel.Code}";
                    else if (r == 0) _roundText.text = "TUTORIAL";
                    else if (r >= 21) _roundText.text = $"ENDLESS R{r}";
                    else _roundText.text = $"A{((r - 1) / 4) + 1} · R{r}";
                }
                if (_replayTutorialBtn != null) _replayTutorialBtn.SetActive(r > 0);
            };
            GameEvents.OnBossAnomalyUpdated += HandleBossAnomalyUpdated;
            GameEvents.OnBossArchetypeUpdated += HandleBossArchetypeUpdated;
            GameEvents.OnCoinsChanged += c => { if (_coinsText != null) _coinsText.text = $"{c} $"; };
            GameEvents.OnClicksChanged += HandleClicksChanged;
            GameEvents.OnModsChanged += RebuildModSlots;

            RebuildModSlots();
        }

        private void OnDestroy()
        {
            GameEvents.OnBossAnomalyUpdated -= HandleBossAnomalyUpdated;
            GameEvents.OnBossArchetypeUpdated -= HandleBossArchetypeUpdated;
            GameEvents.OnClicksChanged -= HandleClicksChanged;
            GameEvents.OnModsChanged -= RebuildModSlots;
            if (Instance == this) Instance = null;
        }

        private Image _consoleFrameImg;
        private RectTransform _pulseTubesRow;
        private float _pulseRecoilTimer;
        private float _lockArcFlashTimer;
        private GameObject[] _pulseTubeShells;

        public void TriggerFrequencyLockArcFlash()
        {
            _lockArcFlashTimer = 0.45f;
        }

        private void BuildPulseEnergyTubes(RectTransform consoleRect, float yPos)
        {
            const int maxTubes = 8;
            _pulseTubeFills = new Image[maxTubes];
            _pulseTubeShells = new GameObject[maxTubes];

            var rowGo = new GameObject("PulseTubesRow", typeof(RectTransform));
            rowGo.layer = 5;
            _pulseTubesRow = rowGo.GetComponent<RectTransform>();
            _pulseTubesRow.SetParent(consoleRect, false);
            _pulseTubesRow.anchorMin = new Vector2(0.5f, 1f);
            _pulseTubesRow.anchorMax = new Vector2(0.5f, 1f);
            _pulseTubesRow.pivot = new Vector2(0.5f, 0.5f);
            _pulseTubesRow.anchoredPosition = new Vector2(0f, yPos);
            _pulseTubesRow.sizeDelta = new Vector2(200f, 24f);

            for (int i = 0; i < maxTubes; i++)
            {
                var shellGo = new GameObject($"PulseTube_{i}", typeof(RectTransform), typeof(Image));
                shellGo.layer = 5;
                var sRect = shellGo.GetComponent<RectTransform>();
                sRect.SetParent(_pulseTubesRow, false);
                sRect.anchorMin = new Vector2(0.5f, 0.5f);
                sRect.anchorMax = new Vector2(0.5f, 0.5f);
                sRect.pivot = new Vector2(0.5f, 0.5f);
                sRect.anchoredPosition = new Vector2(BayCenterX, 0f);
                sRect.sizeDelta = new Vector2(36f, 16f);

                var shellImg = shellGo.GetComponent<Image>();
                shellImg.sprite = PixelAssetFactory.RecessedSlotSprite;
                shellImg.type = Image.Type.Simple;
                shellImg.color = new Color(0.55f, 0.80f, 0.95f, 0.85f);

                var fillGo = new GameObject("EnergyCore", typeof(RectTransform), typeof(Image));
                fillGo.layer = 5;
                var fRect = fillGo.GetComponent<RectTransform>();
                fRect.SetParent(sRect, false);
                fRect.anchorMin = Vector2.zero;
                fRect.anchorMax = Vector2.one;
                fRect.offsetMin = new Vector2(3f, 4f);
                fRect.offsetMax = new Vector2(-3f, -4f);

                var fillImg = fillGo.GetComponent<Image>();
                fillImg.sprite = PixelAssetFactory.PixelSquareSprite;
                fillImg.color = new Color(0.22f, 0.96f, 1f, 1f);
                fillImg.raycastTarget = false;
                _pulseTubeFills[i] = fillImg;
                _pulseTubeShells[i] = shellGo;
                shellGo.SetActive(i < 4);
            }
        }

        private void HandleClicksChanged(int remaining, int max)
        {
            if (remaining < _clicksRemaining)
                _pulseRecoilTimer = 0.10f; // Crisp -3px leftward recoil kick when firing a PULSE!
            _clicksRemaining = remaining;
            if (_pulsesLabel != null)
            {
                if (remaining > 8)
                {
                    _pulsesLabel.text = $"PULSES  ×{remaining} ★";
                    _pulsesLabel.color = new Color(1f, 0.88f, 0.28f, 1f);
                }
                else
                {
                    _pulsesLabel.text = "PULSES";
                    _pulsesLabel.color = new Color(0.45f, 0.80f, 0.95f, 0.88f);
                }
            }
            if (_pulseTubeFills == null) return;
            int shown = Mathf.Clamp(Mathf.Max(max, remaining), 1, _pulseTubeFills.Length);
            float totalAvail = 168f;
            float gap = shown >= 6 ? 3f : 5f;
            float tubeW = Mathf.Floor((totalAvail - gap * (shown - 1)) / shown);
            float spacing = tubeW + gap;
            float startX = BayCenterX - spacing * (shown - 1) * 0.5f;

            Color lit = new Color(0.22f, 0.96f, 1f, 1f);
            Color dim = new Color(0.08f, 0.14f, 0.22f, 0.45f);
            for (int i = 0; i < _pulseTubeFills.Length; i++)
            {
                bool active = i < shown;
                if (_pulseTubeShells != null && _pulseTubeShells[i] != null)
                {
                    _pulseTubeShells[i].SetActive(active);
                    if (active)
                    {
                        var sr = _pulseTubeShells[i].GetComponent<RectTransform>();
                        sr.anchoredPosition = new Vector2(startX + i * spacing, sr.anchoredPosition.y);
                        sr.sizeDelta = new Vector2(tubeW, 16f);
                    }
                }
                if (_pulseTubeFills[i] != null)
                    _pulseTubeFills[i].color = i < remaining ? lit : dim;
            }
        }

        private void RebuildModSlots()
        {
            if (_modSlotsRoot == null) return;
            for (int i = _modSlotsRoot.childCount - 1; i >= 0; i--)
                Destroy(_modSlotsRoot.GetChild(i).gameObject);

            var mods = ModManager.Instance != null ? ModManager.Instance.ActiveMods : null;
            int ownedCount = mods != null ? mods.Count : 0;
            int slotCap = ModManager.Instance != null ? ModManager.Instance.CurrentSlotCap : 5;
            if (_modulesHeader != null)
                _modulesHeader.text = $"MODULES  {ownedCount} / {slotCap}";

            // 2-column vertical layout cleanly fitted inside Bay 3 (5 slots = 2+2+1, 6 slots = 2+2+2)
            Vector2[] slotCoords = slotCap >= 6
                ? new[]
                {
                    new Vector2(-42f, -38f),
                    new Vector2( 42f, -38f),
                    new Vector2(-42f, -114f),
                    new Vector2( 42f, -114f),
                    new Vector2(-42f, -190f),
                    new Vector2( 42f, -190f)
                }
                : new[]
                {
                    new Vector2(-42f, -38f),
                    new Vector2( 42f, -38f),
                    new Vector2(-42f, -114f),
                    new Vector2( 42f, -114f),
                    new Vector2(  0f, -190f)
                };

            for (int i = 0; i < _modSlotRects.Length; i++) _modSlotRects[i] = null;

            for (int i = 0; i < slotCap && i < slotCoords.Length; i++)
            {
                bool filled = mods != null && i < mods.Count;
                Vector2 slotPos = slotCoords[i];

                var go = new GameObject($"ModSlot_{i}", typeof(RectTransform), typeof(Image));
                go.layer = 5;
                var rect = go.GetComponent<RectTransform>();
                rect.SetParent(_modSlotsRoot, false);
                rect.anchorMin = new Vector2(0.5f, 1f);
                rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = slotPos;
                rect.sizeDelta = new Vector2(78f, 68f);
                _modSlotRects[i] = rect;

                Color frameCol;
                if (!filled)
                {
                    frameCol = new Color(0.75f, 0.85f, 0.95f, 0.72f);
                }
                else if (mods[i].IsDecohered)
                {
                    frameCol = new Color(0.35f, 0.25f, 0.32f, 0.55f); // Entropy II: Temporarily decohered
                }
                else
                {
                    int tier = mods[i].Tier;
                    if (mods[i].HasAntimatterCoating) frameCol = new Color(0.98f, 0.96f, 1f, 1f);
                    else if (mods[i].IsEvolution) frameCol = new Color(1.00f, 0.78f, 0.20f, 1f);
                    else if (mods[i].IsAdvancedWeapon) frameCol = new Color(0.84f, 0.36f, 1.00f, 1f); // Royal Violet = Advanced Main Weapon!
                    else if (mods[i].IsMainWeapon) frameCol = new Color(1.00f, 0.56f, 0.18f, 1f); // Fiery Orange-Amber = Basic Main Weapon!
                    else if (tier >= ModManager.MaxBaseTier) frameCol = new Color(0.95f, 0.36f, 1.00f, 1f);
                    else if (tier >= 7) frameCol = new Color(0.86f, 0.46f, 1.00f, 1f);
                    else if (tier >= 4) frameCol = new Color(0.36f, 0.92f, 0.86f, 1f);
                    else frameCol = new Color(0.34f, 0.74f, 0.98f, 1f);
                }
                var img = go.GetComponent<Image>();
                img.sprite = PixelAssetFactory.RecessedSlotSprite;
                img.type = Image.Type.Simple;
                img.color = frameCol;

                if (!filled)
                {
                    var crossGo = new GameObject("EmptyCross", typeof(RectTransform), typeof(Image));
                    crossGo.layer = 5;
                    var cRect = crossGo.GetComponent<RectTransform>();
                    cRect.SetParent(rect, false);
                    cRect.sizeDelta = new Vector2(14f, 14f);
                    var cImg = crossGo.GetComponent<Image>();
                    cImg.sprite = PixelAssetFactory.PixelCrossSprite;
                    cImg.color = new Color(0.28f, 0.44f, 0.65f, 0.28f);
                    cImg.raycastTarget = false;
                }
                else
                {
                    bool decohered = mods[i].IsDecohered;
                    bool isLegacy = ModManager.LegacyBlueprintId == mods[i].Id;

                    // Bespoke high-contrast pixel-art Mod icon (full color!)
                    var iconGo = new GameObject("ModIcon", typeof(RectTransform), typeof(Image));
                    iconGo.layer = 5;
                    var iRect = iconGo.GetComponent<RectTransform>();
                    iRect.SetParent(rect, false);
                    iRect.anchoredPosition = new Vector2(0f, 13f);
                    iRect.sizeDelta = new Vector2(34f, 34f);
                    var iImg = iconGo.GetComponent<Image>();
                    iImg.sprite = PixelAssetFactory.GetModIconSprite(mods[i].Id);
                    iImg.color = decohered ? new Color(0.45f, 0.45f, 0.50f, 0.48f) : Color.white;
                    iImg.raycastTarget = false;

                    // Chinese name + English code
                    var nameGo = new GameObject("ModName", typeof(RectTransform), typeof(Text));
                    nameGo.layer = 5;
                    var nRect = nameGo.GetComponent<RectTransform>();
                    nRect.SetParent(rect, false);
                    nRect.anchoredPosition = new Vector2(0f, -12f);
                    nRect.sizeDelta = new Vector2(78f, 16f);
                    var nTxt = nameGo.GetComponent<Text>();
                    PixelAssetFactory.StylePixelText(nTxt, 12, decohered ? new Color(0.60f, 0.55f, 0.60f, 0.72f) : Color.white);
                    nTxt.text = mods[i].DisplayName;

                    var tagGo = new GameObject("ModTag", typeof(RectTransform), typeof(Text));
                    tagGo.layer = 5;
                    var tRect = tagGo.GetComponent<RectTransform>();
                    tRect.SetParent(rect, false);
                    tRect.anchoredPosition = new Vector2(0f, -25f);
                    tRect.sizeDelta = new Vector2(76f, 13f);
                    var tTxt = tagGo.GetComponent<Text>();
                    Color tierCol = decohered ? new Color(1f, 0.32f, 0.42f, 0.95f)
                        : (mods[i].HasAntimatterCoating ? new Color(0.95f, 0.96f, 1f, 1f)
                        : (mods[i].IsEvolution ? new Color(1f, 0.88f, 0.24f, 1f)
                        : (mods[i].IsMainWeapon ? new Color(1f, 0.66f, 0.22f, 1f)
                        : (mods[i].Tier >= 7 ? new Color(0.92f, 0.48f, 1f, 1f)
                        : (mods[i].Tier >= 4 ? new Color(0.38f, 0.96f, 0.88f, 1f) : new Color(0.42f, 0.86f, 1f, 1f))))));
                    PixelAssetFactory.StylePixelText(tTxt, 10, tierCol);
                    string suffix = decohered ? "退相干"
                        : (mods[i].HasAntimatterCoating ? "★镀层"
                        : (isLegacy ? "#遗产" : WaveModBase.GetTierLabel(mods[i].Tier, mods[i].IsEvolution)));
                    string roleMark = mods[i].IsAdvancedWeapon ? "✦" : (mods[i].IsMainWeapon ? "⚔" : "◈");
                    tTxt.text = $"{roleMark}{mods[i].ShortTag} {suffix}";

                    // Hover Chinese tooltip + field synergy highlight + staggered idle breathing + trigger bounce
                    var slotView = go.AddComponent<ModSlotView>();
                    slotView.Bind(mods[i], img, iImg, frameCol, iImg.color, i);
                }
            }
        }

        private void BuildModTooltip(RectTransform hudRoot)
        {
            _modTooltipPanel = new GameObject("ModTooltip", typeof(RectTransform), typeof(Image));
            _modTooltipPanel.layer = 5;
            _modTooltipRect = _modTooltipPanel.GetComponent<RectTransform>();
            _modTooltipRect.SetParent(hudRoot, false);
            _modTooltipRect.anchorMin = new Vector2(0f, 0.5f);
            _modTooltipRect.anchorMax = new Vector2(0f, 0.5f);
            _modTooltipRect.pivot = new Vector2(0f, 0.5f);
            _modTooltipRect.anchoredPosition = new Vector2(ConsoleWidth + 14f, -110f);
            _modTooltipRect.sizeDelta = new Vector2(280f, 92f);

            var bg = _modTooltipPanel.GetComponent<Image>();
            bg.sprite = PixelAssetFactory.Panel9SliceSprite;
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 3.6f;
            bg.color = Color.white;
            bg.raycastTarget = false;

            _modTooltipTitle = CreateCenteredText(_modTooltipRect, "TipTitle", "MOD", 15, new Vector2(0f, 22f), new Vector2(250f, 24f), new Color(1f, 0.86f, 0.28f, 1f));
            _modTooltipDesc = CreateCenteredText(_modTooltipRect, "TipDesc", "", 13, new Vector2(0f, -14f), new Vector2(246f, 48f), new Color(0.88f, 0.94f, 1f, 1f));
            _modTooltipDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
            _modTooltipDesc.verticalOverflow = VerticalWrapMode.Overflow;

            _modTooltipPanel.SetActive(false);
        }

        public void ShowModTooltip(IWaveMod mod, RectTransform slotRect)
        {
            if (_modTooltipPanel == null || mod == null) return;
            string role = mod.IsEvolution ? (mod.IsAdvancedWeapon ? "★ 高阶神器" : (mod.IsMainWeapon ? "★ 主武神器" : "★ 副武神器"))
                : (mod.IsAdvancedWeapon ? "✦ 高级主武器" : (mod.IsMainWeapon ? "⚔ 初级主武器" : "◈ 副模块"));
            _modTooltipTitle.text = $"{role} · {mod.DisplayName} {WaveModBase.GetTierLabel(mod.Tier, mod.IsEvolution)}";
            _modTooltipTitle.color = mod.IsEvolution ? new Color(1f, 0.84f, 0.24f, 1f)
                : (mod.Tier >= 3 ? new Color(1f, 0.45f, 0.96f, 1f)
                : (mod.Tier == 2 ? new Color(1f, 0.88f, 0.30f, 1f) : mod.AccentColor));
            _modTooltipDesc.supportRichText = true;
            _modTooltipDesc.text = string.IsNullOrEmpty(mod.RecipeHint)
                ? mod.Description
                : $"{mod.Description}\n<color=#FFD966>{mod.RecipeHint}</color>";
            _modTooltipPanel.SetActive(true);
        }

        public void HideModTooltip()
        {
            if (_modTooltipPanel != null) _modTooltipPanel.SetActive(false);
        }

        private void BuildGameOverPanel(RectTransform canvasRoot)
        {
            _gameOverPanel = new GameObject("GameOverPanel", typeof(RectTransform), typeof(Image));
            _gameOverPanel.layer = 5;
            var rect = _gameOverPanel.GetComponent<RectTransform>();
            rect.SetParent(canvasRoot, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            _gameOverPanel.GetComponent<Image>().color = new Color(0.02f, 0.02f, 0.05f, 0.88f);

            var cardGo = new GameObject("SummaryCard", typeof(RectTransform), typeof(Image));
            cardGo.layer = 5;
            var cRect = cardGo.GetComponent<RectTransform>();
            cRect.SetParent(rect, false);
            cRect.sizeDelta = new Vector2(460f, 300f);
            var cImg = cardGo.GetComponent<Image>();
            cImg.sprite = PixelAssetFactory.CardFrame9SliceSprite;
            cImg.type = Image.Type.Simple;
            cImg.color = new Color(1f, 0.78f, 0.84f, 1f);

            CreateCenteredText(cRect, "Title", "SIGNAL LOST", 32, new Vector2(0f, 92f), new Vector2(400f, 48f), new Color(1f, 0.30f, 0.45f, 1f));
            _gameOverSummary = CreateCenteredText(cRect, "Summary", "", 18, new Vector2(0f, 8f), new Vector2(380f, 110f), Color.white);

            // Restart Button
            var btnGo = new GameObject("RestartBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.layer = 5;
            var bRect = btnGo.GetComponent<RectTransform>();
            bRect.SetParent(cRect, false);
            bRect.anchoredPosition = new Vector2(-102f, -92f);
            bRect.sizeDelta = new Vector2(184f, 44f);
            var bImg = btnGo.GetComponent<Image>();
            bImg.sprite = PixelAssetFactory.Panel9SliceSprite;
            bImg.type = Image.Type.Sliced;
            bImg.pixelsPerUnitMultiplier = 4.5f;
            bImg.color = new Color(0.40f, 0.92f, 1f, 1f);

            var btn = btnGo.GetComponent<Button>();
            btn.targetGraphic = bImg;
            btn.onClick.AddListener(() =>
            {
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
                if (GameManager.Instance != null) GameManager.Instance.StartNewRun(runTutorial: false);
            });
            CreateCenteredText(bRect, "Label", "再来一局", 17, Vector2.zero, new Vector2(170f, 38f), Color.white);
            UiMotionFX.AttachTacticalButton(btn);

            // Main Menu Button
            var menuGo = new GameObject("MenuBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            menuGo.layer = 5;
            var mRect = menuGo.GetComponent<RectTransform>();
            mRect.SetParent(cRect, false);
            mRect.anchoredPosition = new Vector2(102f, -92f);
            mRect.sizeDelta = new Vector2(184f, 44f);
            var mImg = menuGo.GetComponent<Image>();
            mImg.sprite = PixelAssetFactory.Panel9SliceSprite;
            mImg.type = Image.Type.Sliced;
            mImg.pixelsPerUnitMultiplier = 4.5f;
            mImg.color = new Color(0.65f, 0.72f, 0.85f, 1f);

            var mBtn = menuGo.GetComponent<Button>();
            mBtn.targetGraphic = mImg;
            mBtn.onClick.AddListener(() =>
            {
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
                if (GameManager.Instance != null) GameManager.Instance.ShowTitleScreen();
            });
            CreateCenteredText(mRect, "Label", "返回主菜单", 17, Vector2.zero, new Vector2(170f, 38f), Color.white);
            UiMotionFX.AttachTacticalButton(mBtn);

            _gameOverPanel.SetActive(false);
        }

        public RectTransform GetModSlotRect(int index)
        {
            if (index >= 0 && index < _modSlotRects.Length) return _modSlotRects[index];
            return null;
        }

        public RectTransform GetModSlotRectById(string modId)
        {
            if (ModManager.Instance == null || string.IsNullOrEmpty(modId)) return null;
            var mods = ModManager.Instance.ActiveMods;
            for (int i = 0; i < mods.Count && i < _modSlotRects.Length; i++)
            {
                if (mods[i].Id == modId) return _modSlotRects[i];
            }
            return null;
        }

        public void PunchScoreCounter() => _scorePunchScale = 1.24f;
        public void PunchCoinsCounter() => _coinsPunchScale = 1.28f;

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float k = 1f - Mathf.Exp(-14f * dt);
            if (_progressBar != null && _progressBar.ScoreTextRect != null)
            {
                _scorePunchScale = Mathf.Lerp(_scorePunchScale, 1f, k);
                _progressBar.ScoreTextRect.localScale = Vector3.one * _scorePunchScale;
            }
            if (_coinsText != null)
            {
                _coinsPunchScale = Mathf.Lerp(_coinsPunchScale, 1f, k);
                _coinsText.rectTransform.localScale = Vector3.one * _coinsPunchScale;
            }

            // Gentle living plasma breathing on charged PULSES energy tubes
            if (_pulseTubeFills != null)
            {
                float t = Time.unscaledTime;
                for (int i = 0; i < _pulseTubeFills.Length; i++)
                {
                    if (_pulseTubeFills[i] == null || i >= _clicksRemaining) continue;
                    float shimmer = 0.80f + 0.20f * Mathf.Sin(t * 4.5f + i * 1.1f);
                    _pulseTubeFills[i].color = new Color(0.22f * shimmer, 0.96f * shimmer, 1f, 1f);
                }
            }

            // Left Console PULSES energy bar leftward recoil (-3px, 0.10s spring back)
            if (_pulseTubesRow != null)
            {
                if (_pulseRecoilTimer > 0f)
                {
                    _pulseRecoilTimer = Mathf.Max(0f, _pulseRecoilTimer - dt);
                    float p = 1f - (_pulseRecoilTimer / 0.10f);
                    float rx = -3.0f * Mathf.Sin(p * Mathf.PI);
                    _pulseTubesRow.anchoredPosition = new Vector2(rx, _pulseTubesRow.anchoredPosition.y);
                }
                else if (Mathf.Abs(_pulseTubesRow.anchoredPosition.x) > 0.01f)
                {
                    _pulseTubesRow.anchoredPosition = new Vector2(0f, _pulseTubesRow.anchoredPosition.y);
                }
            }

            // Boss FREQUENCY LOCKED high-voltage purple/magenta arc flash along Left Console frame
            if (_consoleFrameImg != null && _lockArcFlashTimer > 0f)
            {
                _lockArcFlashTimer = Mathf.Max(0f, _lockArcFlashTimer - dt);
                if (_lockArcFlashTimer <= 0f)
                {
                    _consoleFrameImg.color = Color.white;
                }
                else
                {
                    float norm = _lockArcFlashTimer / 0.45f;
                    float arc = (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 42f))) * norm;
                    _consoleFrameImg.color = Color.Lerp(Color.white, new Color(0.86f, 0.28f, 1.00f, 1f), arc * 0.72f);
                }
            }
        }

        public void SetGameplayHudVisible(bool visible)
        {
            if (_gameplayHudRoot != null) _gameplayHudRoot.SetActive(visible);
        }

        public void ShowGameOver(int roundReached, double totalScore, float peakMultiplier, int shardsEarned = 0)
        {
            if (_gameOverPanel == null) return;
            _gameOverSummary.text =
                $"到达回合：ROUND {roundReached}\n" +
                $"累计总分：{ScoreFormatter.Format(totalScore)}\n" +
                $"最高倍率：x{ScoreFormatter.FormatCompact(peakMultiplier)}\n" +
                $"获得量子结晶：+{shardsEarned} ◈";
            _gameOverPanel.SetActive(true);
            UiMotionFX.PlayCrtModalOpen(this, _gameOverPanel.GetComponent<Image>(), _gameOverPanel.transform.GetChild(0) as RectTransform, 0.80f);
        }

        public void HideGameOver()
        {
            if (_gameOverPanel != null) _gameOverPanel.SetActive(false);
        }

        public void ShowVictory(double totalScore, float peakMultiplier, int shardsEarned = 0)
        {
            if (_victoryPanel == null) return;
            _victorySummary.text =
                $"已通关全部 5 幕 20 回合！\n" +
                $"累计总分：{ScoreFormatter.Format(totalScore)}  |  峰值 x{ScoreFormatter.FormatCompact(peakMultiplier)}\n" +
                $"获得量子结晶：+{shardsEarned} ◈\n" +
                $"是否进入【无尽模式 R21+】挑战大数极限？";
            _victoryPanel.SetActive(true);
            UiMotionFX.PlayCrtModalOpen(this, _victoryPanel.GetComponent<Image>(), _victoryPanel.transform.GetChild(0) as RectTransform, 0.80f);
        }

        public void HideVictory()
        {
            if (_victoryPanel != null) _victoryPanel.SetActive(false);
        }

        public void ShowBigCrunch(string triggerReason, double peakScore, float peakMult, IWaveMod bestMod, int shardsEarned)
        {
            if (_bigCrunchPanel == null) return;
            _pendingLegacyMod = bestMod;
            string modLine = bestMod != null
                ? $"核心奇点蓝图：【{bestMod.DisplayName} {WaveModBase.GetTierLabel(bestMod.Tier, bestMod.IsEvolution)}】"
                : "核心奇点蓝图：无";
            _bigCrunchSummary.text =
                $"{triggerReason}\n" +
                $"总算力峰值：{ScoreFormatter.Format(peakScore)}  |  最高倍率 x{ScoreFormatter.FormatCompact(peakMult)}\n" +
                $"获得量子结晶：+{shardsEarned} ◈\n" +
                $"{modLine}\n" +
                $"封存蓝图后，该芯片将带有金色实验编号永久强化后续对局！";

            if (_bigCrunchSealBtn != null)
            {
                _bigCrunchSealBtn.interactable = bestMod != null;
                if (_bigCrunchSealLabel != null)
                    _bigCrunchSealLabel.text = bestMod != null ? $"封存蓝图：{bestMod.DisplayName}" : "无蓝图可封存";
            }
            _bigCrunchPanel.SetActive(true);
            UiMotionFX.PlayCrtModalOpen(this, _bigCrunchPanel.GetComponent<Image>(), _bigCrunchPanel.transform.GetChild(0) as RectTransform, 0.84f);
        }

        public void HideBigCrunch()
        {
            if (_bigCrunchPanel != null) _bigCrunchPanel.SetActive(false);
        }

        public void TogglePauseMenu()
        {
            if (_pauseMenuPanel == null) return;
            bool next = !_pauseMenuPanel.activeSelf;
            _pauseMenuPanel.SetActive(next);
            if (next)
                UiMotionFX.PlayCrtModalOpen(this, _pauseMenuPanel.GetComponent<Image>(), _pauseMenuPanel.transform.GetChild(0) as RectTransform, 0.80f);
            Time.timeScale = next ? 0f : 1f;
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
        }

        public void HidePauseMenu()
        {
            if (_pauseMenuPanel != null && _pauseMenuPanel.activeSelf)
                _pauseMenuPanel.SetActive(false);
            if (Time.timeScale == 0f) Time.timeScale = 1f;
        }

        private void BuildPauseMenuPanel(RectTransform canvasRoot)
        {
            _pauseMenuPanel = new GameObject("EscPauseMenuPanel", typeof(RectTransform), typeof(Image));
            _pauseMenuPanel.layer = 5;
            var rect = _pauseMenuPanel.GetComponent<RectTransform>();
            rect.SetParent(canvasRoot, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            _pauseMenuPanel.GetComponent<Image>().color = new Color(0.015f, 0.022f, 0.050f, 0.84f);

            var cardGo = new GameObject("PauseCard", typeof(RectTransform), typeof(Image));
            cardGo.layer = 5;
            var cRect = cardGo.GetComponent<RectTransform>();
            cRect.SetParent(rect, false);
            cRect.sizeDelta = new Vector2(400f, 250f);
            var cImg = cardGo.GetComponent<Image>();
            cImg.sprite = PixelAssetFactory.CardFrame9SliceSprite;
            cImg.type = Image.Type.Simple;
            cImg.color = new Color(0.75f, 0.90f, 1f, 1f);

            CreateCenteredText(cRect, "Title", "SYSTEM PAUSED · 系统暂停", 20, new Vector2(0f, 76f), new Vector2(360f, 34f), new Color(0.35f, 0.96f, 1f, 1f));
            CreateCenteredText(cRect, "Sub", "是否放弃当前进度返回初始界面？", 13, new Vector2(0f, 36f), new Vector2(340f, 24f), new Color(0.80f, 0.88f, 0.96f, 0.9f));

            // Resume Button
            var resGo = new GameObject("ResumeBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            resGo.layer = 5;
            var rRect = resGo.GetComponent<RectTransform>();
            rRect.SetParent(cRect, false);
            rRect.anchoredPosition = new Vector2(0f, -14f);
            rRect.sizeDelta = new Vector2(230f, 42f);
            var rImg = resGo.GetComponent<Image>();
            rImg.sprite = PixelAssetFactory.Panel9SliceSprite;
            rImg.type = Image.Type.Sliced;
            rImg.pixelsPerUnitMultiplier = 4.5f;
            rImg.color = new Color(0.32f, 0.88f, 1f, 1f);
            var rBtn = resGo.GetComponent<Button>();
            rBtn.targetGraphic = rImg;
            rBtn.onClick.AddListener(HidePauseMenu);
            CreateCenteredText(rRect, "Label", "继续游戏 (ESC)", 15, Vector2.zero, new Vector2(210f, 34f), Color.white);
            UiMotionFX.AttachTacticalButton(rBtn);

            // Return to Title Screen Button
            var exitGo = new GameObject("ReturnTitleBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            exitGo.layer = 5;
            var eRect = exitGo.GetComponent<RectTransform>();
            eRect.SetParent(cRect, false);
            eRect.anchoredPosition = new Vector2(0f, -68f);
            eRect.sizeDelta = new Vector2(230f, 42f);
            var eImg = exitGo.GetComponent<Image>();
            eImg.sprite = PixelAssetFactory.Panel9SliceSprite;
            eImg.type = Image.Type.Sliced;
            eImg.pixelsPerUnitMultiplier = 4.5f;
            eImg.color = new Color(1f, 0.36f, 0.48f, 1f);
            var eBtn = exitGo.GetComponent<Button>();
            eBtn.targetGraphic = eImg;
            eBtn.onClick.AddListener(() =>
            {
                HidePauseMenu();
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
                if (GameManager.Instance != null) GameManager.Instance.ShowTitleScreen();
            });
            CreateCenteredText(eRect, "Label", "返回初始界面", 15, Vector2.zero, new Vector2(210f, 34f), Color.white);
            UiMotionFX.AttachTacticalButton(eBtn);

            _pauseMenuPanel.SetActive(false);
        }

        private void BuildBigCrunchPanel(RectTransform canvasRoot)
        {
            _bigCrunchPanel = new GameObject("BigCrunchPanel", typeof(RectTransform), typeof(Image));
            _bigCrunchPanel.layer = 5;
            var rect = _bigCrunchPanel.GetComponent<RectTransform>();
            rect.SetParent(canvasRoot, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            _bigCrunchPanel.GetComponent<Image>().color = new Color(0.03f, 0.02f, 0.06f, 0.94f);

            var cardGo = new GameObject("BigCrunchCard", typeof(RectTransform), typeof(Image));
            cardGo.layer = 5;
            var cRect = cardGo.GetComponent<RectTransform>();
            cRect.SetParent(rect, false);
            cRect.sizeDelta = new Vector2(560f, 360f);
            var cImg = cardGo.GetComponent<Image>();
            cImg.sprite = PixelAssetFactory.CardFrame9SliceSprite;
            cImg.type = Image.Type.Simple;
            cImg.color = new Color(1f, 0.96f, 0.72f, 1f);

            CreateCenteredText(cRect, "Sub", "★ SINGULARITY COLLAPSE · 宇宙奇点大坍缩 ★", 13, new Vector2(0f, 136f), new Vector2(520f, 24f), new Color(0.75f, 0.96f, 1f, 1f));
            CreateCenteredText(cRect, "Title", "物理法则已被算穿！", 28, new Vector2(0f, 102f), new Vector2(520f, 44f), new Color(1f, 0.88f, 0.30f, 1f));
            _bigCrunchSummary = CreateCenteredText(cRect, "Summary", "", 15, new Vector2(0f, 2f), new Vector2(490f, 148f), Color.white);
            _bigCrunchSummary.lineSpacing = 1.32f;

            // Seal Legacy Blueprint Button
            var sealGo = new GameObject("SealLegacyBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            sealGo.layer = 5;
            var sRect = sealGo.GetComponent<RectTransform>();
            sRect.SetParent(cRect, false);
            sRect.anchoredPosition = new Vector2(-118f, -120f);
            sRect.sizeDelta = new Vector2(236f, 46f);
            var sImg = sealGo.GetComponent<Image>();
            sImg.sprite = PixelAssetFactory.Panel9SliceSprite;
            sImg.type = Image.Type.Sliced;
            sImg.pixelsPerUnitMultiplier = 4.5f;
            sImg.color = new Color(1f, 0.78f, 0.24f, 1f);
            _bigCrunchSealBtn = sealGo.GetComponent<Button>();
            _bigCrunchSealBtn.targetGraphic = sImg;
            _bigCrunchSealLabel = CreateCenteredText(sRect, "Label", "封存遗产蓝图", 15, Vector2.zero, new Vector2(224f, 38f), Color.white);
            _bigCrunchSealBtn.onClick.AddListener(() =>
            {
                if (_pendingLegacyMod != null)
                {
                    ModManager.LegacyBlueprintId = _pendingLegacyMod.Id;
                    _bigCrunchSealBtn.interactable = false;
                    _bigCrunchSealLabel.text = "已封存为跨局蓝图 ✓";
                    if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayNodePop(true);
                }
            });

            // Return to Title Button
            var endGo = new GameObject("TitleBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            endGo.layer = 5;
            var eRect = endGo.GetComponent<RectTransform>();
            eRect.SetParent(cRect, false);
            eRect.anchoredPosition = new Vector2(138f, -120f);
            eRect.sizeDelta = new Vector2(180f, 46f);
            var eImg = endGo.GetComponent<Image>();
            eImg.sprite = PixelAssetFactory.Panel9SliceSprite;
            eImg.type = Image.Type.Sliced;
            eImg.pixelsPerUnitMultiplier = 4.5f;
            eImg.color = new Color(0.45f, 0.85f, 1f, 1f);
            var eBtn = endGo.GetComponent<Button>();
            eBtn.targetGraphic = eImg;
            eBtn.onClick.AddListener(() =>
            {
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
                HideBigCrunch();
                if (GameManager.Instance != null) GameManager.Instance.ShowTitleScreen();
            });
            CreateCenteredText(eRect, "Label", "荣耀凯旋 ▶", 15, Vector2.zero, new Vector2(168f, 38f), Color.white);

            _bigCrunchPanel.SetActive(false);
        }

        private void BuildBossBanner(RectTransform hudRoot)
        {
            _bossBanner = new GameObject("BossAnomalyBanner", typeof(RectTransform), typeof(Image));
            _bossBanner.layer = 5;
            var bRect = _bossBanner.GetComponent<RectTransform>();
            bRect.SetParent(hudRoot, false);
            bRect.anchorMin = new Vector2(0.59f, 1f);
            bRect.anchorMax = new Vector2(0.59f, 1f);
            bRect.pivot = new Vector2(0.5f, 1f);
            bRect.anchoredPosition = new Vector2(0f, -12f);
            bRect.sizeDelta = new Vector2(680f, 28f);

            _bossBannerBg = _bossBanner.GetComponent<Image>();
            _bossBannerBg.sprite = PixelAssetFactory.Panel9SliceSprite;
            _bossBannerBg.type = Image.Type.Sliced;
            _bossBannerBg.pixelsPerUnitMultiplier = 6.5f;
            _bossBannerBg.color = new Color(0.08f, 0.14f, 0.24f, 0.72f);
            _bossBannerBg.raycastTarget = false;

            _bossBannerTxt = CreateCenteredText(bRect, "BossTxt", "", 12, Vector2.zero, new Vector2(660f, 22f), new Color(0.75f, 0.88f, 1f, 0.90f));
            _bossBanner.SetActive(false);
        }

        private void HandleBossArchetypeUpdated(BossArchetype boss, bool isBossRound, double shieldHp)
        {
            if (_bossBanner == null) return;
            if (boss == BossArchetype.None)
            {
                _bossBanner.SetActive(false);
                return;
            }

            _bossBanner.SetActive(true);
            Color accent = BossCatalog.GetAccentColor(boss);
            string title = BossCatalog.GetTitle(boss);
            string mech = BossCatalog.GetShortMechanism(boss);
            string hpStr = ScoreFormatter.Format(shieldHp);

            if (isBossRound)
            {
                _bossBannerBg.color = Color.Lerp(new Color(0.28f, 0.04f, 0.10f, 0.92f), accent, 0.28f);
                _bossBannerTxt.color = new Color(1f, 0.90f, 0.36f, 1f);
                _bossBannerTxt.text = $"★ BOSS 破盾：【{title}】护盾 {hpStr} · {mech}";
            }
            else
            {
                _bossBannerBg.color = new Color(0.06f, 0.11f, 0.20f, 0.72f);
                _bossBannerTxt.color = new Color(0.74f, 0.88f, 0.98f, 0.88f);
                _bossBannerTxt.text = $"本幕 BOSS 预告：【{title}】({hpStr} 盾) · {mech}";
            }
        }

        private void HandleBossAnomalyUpdated(BossAnomalyType anomaly, bool isActiveThisRound)
        {
            if (_bossBanner == null) return;
            if (anomaly == BossAnomalyType.None)
            {
                _bossBanner.SetActive(false);
                return;
            }

            _bossBanner.SetActive(true);
            Color accent = BossAnomalyInfo.GetAccentColor(anomaly);
            string title = BossAnomalyInfo.GetTitle(anomaly);
            string eff = BossAnomalyInfo.GetShortEffect(anomaly);

            if (isActiveThisRound)
            {
                _bossBannerBg.color = Color.Lerp(new Color(0.24f, 0.04f, 0.10f, 0.90f), accent, 0.28f);
                _bossBannerTxt.color = new Color(1f, 0.90f, 0.42f, 1f);
                _bossBannerTxt.text = $"★ BOSS 异变生效：【{title}】{eff}";
            }
            else
            {
                _bossBannerBg.color = new Color(0.06f, 0.11f, 0.20f, 0.68f);
                _bossBannerTxt.color = new Color(0.72f, 0.86f, 0.98f, 0.85f);
                _bossBannerTxt.text = $"本幕 BOSS 预告：【{title}】{eff}";
            }
        }

        private void BuildVictoryPanel(RectTransform canvasRoot)
        {
            _victoryPanel = new GameObject("VictoryPanel", typeof(RectTransform), typeof(Image));
            _victoryPanel.layer = 5;
            var rect = _victoryPanel.GetComponent<RectTransform>();
            rect.SetParent(canvasRoot, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            _victoryPanel.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.07f, 0.90f);

            var cardGo = new GameObject("VictoryCard", typeof(RectTransform), typeof(Image));
            cardGo.layer = 5;
            var cRect = cardGo.GetComponent<RectTransform>();
            cRect.SetParent(rect, false);
            cRect.sizeDelta = new Vector2(500f, 330f);
            var cImg = cardGo.GetComponent<Image>();
            cImg.sprite = PixelAssetFactory.CardFrame9SliceSprite;
            cImg.type = Image.Type.Simple;
            cImg.color = new Color(1f, 0.90f, 0.45f, 1f);

            CreateCenteredText(cRect, "Title", "RESONANCE MASTERED!", 28, new Vector2(0f, 108f), new Vector2(440f, 44f), new Color(1f, 0.86f, 0.25f, 1f));
            _victorySummary = CreateCenteredText(cRect, "Summary", "", 16, new Vector2(0f, 14f), new Vector2(420f, 128f), Color.white);
            _victorySummary.lineSpacing = 1.3f;

            // Enter Endless Mode Button
            var endGo = new GameObject("EndlessBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            endGo.layer = 5;
            var eRect = endGo.GetComponent<RectTransform>();
            eRect.SetParent(cRect, false);
            eRect.anchoredPosition = new Vector2(-112f, -104f);
            eRect.sizeDelta = new Vector2(204f, 46f);
            var eImg = endGo.GetComponent<Image>();
            eImg.sprite = PixelAssetFactory.Panel9SliceSprite;
            eImg.type = Image.Type.Sliced;
            eImg.pixelsPerUnitMultiplier = 4.5f;
            eImg.color = new Color(0.95f, 0.35f, 0.98f, 1f);
            var eBtn = endGo.GetComponent<Button>();
            eBtn.targetGraphic = eImg;
            eBtn.onClick.AddListener(() =>
            {
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayNodePop(true);
                if (GameManager.Instance != null) GameManager.Instance.EnterEndlessMode();
            });
            CreateCenteredText(eRect, "Label", "进入无尽模式 ▶", 16, Vector2.zero, new Vector2(190f, 38f), Color.white);

            // End Run Button
            var menuGo = new GameObject("EndRunBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            menuGo.layer = 5;
            var mRect = menuGo.GetComponent<RectTransform>();
            mRect.SetParent(cRect, false);
            mRect.anchoredPosition = new Vector2(112f, -104f);
            mRect.sizeDelta = new Vector2(188f, 46f);
            var mImg = menuGo.GetComponent<Image>();
            mImg.sprite = PixelAssetFactory.Panel9SliceSprite;
            mImg.type = Image.Type.Sliced;
            mImg.pixelsPerUnitMultiplier = 4.5f;
            mImg.color = new Color(0.45f, 0.85f, 1f, 1f);
            var mBtn = menuGo.GetComponent<Button>();
            mBtn.targetGraphic = mImg;
            mBtn.onClick.AddListener(() =>
            {
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
                if (GameManager.Instance != null) GameManager.Instance.ShowTitleScreen();
            });
            CreateCenteredText(mRect, "Label", "结束本局", 16, Vector2.zero, new Vector2(170f, 38f), Color.white);

            _victoryPanel.SetActive(false);
        }

        private void BuildTutorialUI(RectTransform hudRoot)
        {
            // Tutorial Banner centered cleanly over the Right 82% Playfield (x anchor = 0.59)
            _tutorialBanner = new GameObject("TutorialBanner", typeof(RectTransform), typeof(Image));
            _tutorialBanner.layer = 5;
            var bRect = _tutorialBanner.GetComponent<RectTransform>();
            bRect.SetParent(hudRoot, false);
            bRect.anchorMin = new Vector2(0.59f, 1f);
            bRect.anchorMax = new Vector2(0.59f, 1f);
            bRect.pivot = new Vector2(0.5f, 1f);
            bRect.anchoredPosition = new Vector2(0f, -14f);
            bRect.sizeDelta = new Vector2(720f, 58f);

            var bg = _tutorialBanner.GetComponent<Image>();
            bg.sprite = PixelAssetFactory.Panel9SliceSprite;
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 3.2f;
            bg.color = Color.white;

            _tutorialTitle = CreateCenteredText(bRect, "TutTitle", "教学 1/3", 15, new Vector2(-60f, 12f), new Vector2(540f, 22f), new Color(1f, 0.86f, 0.25f, 1f));
            _tutorialDesc = CreateCenteredText(bRect, "TutDesc", "点击标靶释放波纹", 13, new Vector2(-60f, -12f), new Vector2(560f, 24f), Color.white);

            // Skip button
            var skipGo = new GameObject("SkipBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            skipGo.layer = 5;
            var sRect = skipGo.GetComponent<RectTransform>();
            sRect.SetParent(bRect, false);
            sRect.anchorMin = new Vector2(1f, 0.5f);
            sRect.anchorMax = new Vector2(1f, 0.5f);
            sRect.pivot = new Vector2(1f, 0.5f);
            sRect.anchoredPosition = new Vector2(-14f, 0f);
            sRect.sizeDelta = new Vector2(100f, 34f);
            var sImg = skipGo.GetComponent<Image>();
            sImg.sprite = PixelAssetFactory.Panel9SliceSprite;
            sImg.type = Image.Type.Sliced;
            sImg.pixelsPerUnitMultiplier = 5.0f;
            sImg.color = new Color(1f, 0.45f, 0.55f, 1f);

            var sBtn = skipGo.GetComponent<Button>();
            sBtn.targetGraphic = sImg;
            sBtn.onClick.AddListener(() =>
            {
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
                if (TutorialManager.Instance != null) TutorialManager.Instance.SkipTutorial();
            });
            CreateCenteredText(sRect, "SkipTxt", "跳过教学", 13, Vector2.zero, new Vector2(92f, 26f), Color.white);
            _tutorialBanner.SetActive(false);

            // Bottom-Right minimal translucent "?" icon button to open Tutorial
            _replayTutorialBtn = new GameObject("ReplayTutorialBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            _replayTutorialBtn.layer = 5;
            var rRect = _replayTutorialBtn.GetComponent<RectTransform>();
            rRect.SetParent(hudRoot, false);
            rRect.anchorMin = new Vector2(1f, 0f);
            rRect.anchorMax = new Vector2(1f, 0f);
            rRect.pivot = new Vector2(1f, 0f);
            rRect.anchoredPosition = new Vector2(-22f, 20f);
            rRect.sizeDelta = new Vector2(36f, 36f);
            var rImg = _replayTutorialBtn.GetComponent<Image>();
            rImg.sprite = PixelAssetFactory.RecessedSlotSprite;
            rImg.type = Image.Type.Simple;
            rImg.color = new Color(0.65f, 0.88f, 1f, 0.55f);

            var rBtn = _replayTutorialBtn.GetComponent<Button>();
            rBtn.targetGraphic = rImg;
            rBtn.onClick.AddListener(() =>
            {
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
                if (GameManager.Instance != null) GameManager.Instance.StartNewRun(runTutorial: true);
            });
            CreateCenteredText(rRect, "ReplayTxt", "?", 18, Vector2.zero, new Vector2(32f, 32f), new Color(0.85f, 0.96f, 1f, 0.82f));
            _replayTutorialBtn.SetActive(false);
        }

        public void ShowTutorialBanner(string title, string description)
        {
            if (_tutorialBanner == null) return;
            _tutorialTitle.text = title;
            _tutorialDesc.text = description;
            _tutorialBanner.SetActive(true);
        }

        public void HideTutorialBanner()
        {
            if (_tutorialBanner != null) _tutorialBanner.SetActive(false);
        }

        private static void CreateConsoleDivider(RectTransform consoleRect, float yPos)
        {
            var go = new GameObject("Divider", typeof(RectTransform), typeof(Image));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(consoleRect, false);
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, yPos);
            rect.sizeDelta = new Vector2(194f, 1f);
            var img = go.GetComponent<Image>();
            img.sprite = PixelAssetFactory.PixelSquareSprite;
            img.color = new Color(0.16f, 0.52f, 0.70f, 0.42f);
            img.raycastTarget = false;
        }

        private static Text CreateConsoleText(RectTransform parent, string name, string content, int fontSize, Vector2 pos, Vector2 size, Color color, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            var txt = go.GetComponent<Text>();
            PixelAssetFactory.StylePixelText(txt, fontSize, color, align);
            txt.text = content;
            return txt;
        }

        private static Text CreateCenteredText(RectTransform parent, string name, string content, int fontSize, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            var txt = go.GetComponent<Text>();
            PixelAssetFactory.StylePixelText(txt, fontSize, color, TextAnchor.MiddleCenter);
            txt.text = content;
            return txt;
        }
    }
}

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ResonanceStorm
{
    /// <summary>
    /// Hover & click visual controller for the 4 physical pixel chip cards in the Title Screen SYSTEM MODULES bay.
    /// Highlights card border, illuminates connecting circuit traces + central cross node, and updates the live status strip.
    /// </summary>
    public class TitleChipCardFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerClickHandler
    {
        private RectTransform _rect;
        private Image _frameImg;
        private Image _bgImg;
        private Image _iconImg;
        private Image _labelArtImg;
        private Image _traceImg;
        private Image _crossImg;
        private Color _accentColor;
        private string _hoverDesc;
        private Action<string> _onHoverChanged;
        private Action _onClick;
        private Vector2 _basePos;
        private bool _baseCaptured;
        private bool _hovered;
        private float _flashTimer;
        private float _punchTimer;

        // Cool dimmed matte gunmetal idle tint so the 2 main launch buttons keep hero focus; hover snaps to full blazing neon!
        private static readonly Color HardwareIdle  = new Color(0.68f, 0.74f, 0.82f, 0.96f);
        private static readonly Color HardwareHover = Color.white;
        private static readonly Color TraceIdle     = new Color(0.10f, 0.24f, 0.34f, 0.55f);

        public void Initialize(
            Image tileImg, Image traceImg, Image crossImg,
            Color accentColor, string hoverDesc,
            Action<string> onHoverChanged, Action onClick)
        {
            _rect = GetComponent<RectTransform>();
            if (_rect != null) { _basePos = _rect.anchoredPosition; _baseCaptured = true; }
            _bgImg = tileImg;
            _frameImg = tileImg;
            _iconImg = null;
            _labelArtImg = null;
            _traceImg = traceImg;
            _crossImg = crossImg;
            _accentColor = accentColor;
            _hoverDesc = hoverDesc;
            _onHoverChanged = onHoverChanged;
            _onClick = onClick;

            if (_bgImg != null) _bgImg.color = HardwareIdle;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            _flashTimer = 0.055f;
            if (_frameImg != null) _frameImg.color = Color.white;
            _onHoverChanged?.Invoke(_hoverDesc);
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiHover();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            _onHoverChanged?.Invoke(null);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _punchTimer = 0.10f;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayNodePop(true);
            _onClick?.Invoke();
        }

        private void Update()
        {
            if (_rect == null) return;
            float dt = Time.unscaledDeltaTime;
            float k = 1f - Mathf.Exp(-18f * dt);

            float punchScale = 1f;
            if (_punchTimer > 0f)
            {
                _punchTimer = Mathf.Max(0f, _punchTimer - dt);
                float p = 1f - (_punchTimer / 0.10f);
                punchScale = 1f - 0.06f * Mathf.Sin(p * Mathf.PI);
            }

            float targetScale = (_hovered ? 1.035f : 1.0f) * punchScale;
            float s = Mathf.Lerp(_rect.localScale.x, targetScale, k);
            _rect.localScale = new Vector3(s, s, 1f);

            if (_baseCaptured)
            {
                Vector2 targetPos = _hovered ? _basePos + new Vector2(2f, 2f) : _basePos;
                _rect.anchoredPosition = Vector2.Lerp(_rect.anchoredPosition, targetPos, k);
            }

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_bgImg != null) _bgImg.color = new Color(1.35f, 1.35f, 1.35f, 1f);
            }
            else if (_bgImg != null)
            {
                _bgImg.color = Color.Lerp(_bgImg.color, _hovered ? HardwareHover : HardwareIdle, k);
            }

            if (_traceImg != null) _traceImg.color = Color.Lerp(_traceImg.color, _hovered ? _accentColor : TraceIdle, k);
            if (_hovered && _crossImg != null) _crossImg.color = Color.Lerp(_crossImg.color, _accentColor, k);
        }
    }

    /// <summary>
    /// Sculpted high-tech mechanical launch switch button:
    /// Hover smoothly slides right +4px (0.08s) with 0.06s bright power-surge flash; click punches -0.06 scale.
    /// </summary>
    public class LaunchGateButtonFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerClickHandler
    {
        private RectTransform _rect;
        private Image _bg;
        private Action _onClick;
        private Vector2 _basePos;
        private bool _baseCaptured;
        private bool _hovered;
        private float _flashTimer;
        private float _punchTimer;
        private float _hoverLerp;

        private static readonly Color PlateIdle  = new Color(0.86f, 0.90f, 0.95f, 1.00f);
        private static readonly Color PlateHover = Color.white;

        public void Initialize(Image hardwarePlate, Action onClick)
        {
            _rect = GetComponent<RectTransform>();
            if (_rect != null) { _basePos = _rect.anchoredPosition; _baseCaptured = true; }
            _bg = hardwarePlate;
            _onClick = onClick;
            if (_bg != null) _bg.color = PlateIdle;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            _flashTimer = 0.06f;
            if (_bg != null) _bg.color = new Color(1.35f, 1.35f, 1.35f, 1f);
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiHover();
        }

        public void OnPointerExit(PointerEventData eventData) => _hovered = false;

        public void OnPointerDown(PointerEventData eventData)
        {
            _punchTimer = 0.10f;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayNodePop(true);
            _onClick?.Invoke();
        }

        private void Update()
        {
            if (_rect == null) return;
            float dt = Time.unscaledDeltaTime;

            // Smooth 0.08s rightward slide (+4px on hover)
            _hoverLerp = Mathf.MoveTowards(_hoverLerp, _hovered ? 1f : 0f, dt / 0.08f);
            if (_baseCaptured)
            {
                float ease = 1f - (1f - _hoverLerp) * (1f - _hoverLerp);
                _rect.anchoredPosition = _basePos + new Vector2(4f * ease, 0f);
            }

            float punchScale = 1f;
            if (_punchTimer > 0f)
            {
                _punchTimer = Mathf.Max(0f, _punchTimer - dt);
                float p = 1f - (_punchTimer / 0.10f);
                punchScale = 1f - 0.06f * Mathf.Sin(p * Mathf.PI);
            }
            _rect.localScale = new Vector3(punchScale, punchScale, 1f);

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_bg != null) _bg.color = new Color(1.35f, 1.35f, 1.35f, 1f);
            }
            else if (_bg != null)
            {
                float breath = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.6f);
                Color idleB = Color.Lerp(PlateIdle, PlateHover, breath * 0.12f);
                _bg.color = Color.Lerp(idleB, PlateHover, _hoverLerp);
            }
        }
    }

    /// <summary>
    /// v5.1 Armored Sidebar Unified Start Menu:
    /// - Left 380px Pixel-Art Armored Main Control Console reusing LeftConsoleArtSprite, ConsoleChassis3D, IronManArmorRig & PixelWaveDisplay
    ///   * Bay 1: Live cyan-green pixel wave backdrop + RESONANCE STORM + 《 共 振 风 暴 》 + v5.1 tagline
    ///   * Bay 2: Octagonal Magenta Launch Gate (▶ 启动实验 // START) + Live Pixel Oscilloscope + SYS.READY / Shards + 5 Breathing PULSES LEDs
    ///   * Bay 3: SYSTEM MODULES 2x2 Physical Pixel Chip Socket Matrix (Upgrades / Archive / Tutorial / Exit) wired with circuit traces + live description bar
    /// - Right 70% Interactive Quantum Radar Observatory reusing ViewportFrameUI (leftInset = 366f):
    ///   * Dormant Black Hole Singularity orbited by 2 Prisms & 1 Amplifier — LMB emits cyan waves, RMB deploys Gravity Beacon!
    ///   * Triggering a Dual-Wave Clamp (RESONANCE!) on the central Black Hole detonates it and seamlessly launches Round 1!
    /// - Seamless Industrial Transition: Oscilloscope overdrive + 5 PULSES charge + VacuumCollapse + 380px -> 258px console shrink into gameplay HUD.
    /// </summary>
    public class TitleScreenUI : MonoBehaviour
    {
        public static TitleScreenUI Instance { get; private set; }

        private const string MutePrefKey = "RS_Opt_Muted_v1";
        private const float TitleConsoleWidth = 380f;
        private const float GameConsoleWidth  = 258f;
        private const float BayCenterX        = -24f;
        private const int OscTexW = 96;
        private const int OscTexH = 20;

        private static readonly Vector2 SandboxCenter = new Vector2(2.6f, 0.0f);
        private const float OrbitRadius = 2.55f;
        private const string DefaultDescText = "悬停芯片查看模块说明 · 右侧观察窗可直接试玩波纹";

        private GameObject _root;
        private RectTransform _consoleRect;
        private CanvasGroup _menuContentGroup;
        private CanvasGroup _rightHintGroup;

        // Bay 1: Title + Live Pixel Wave Shader
        private Material _chassisMat;
        private Material _bay1WaveMat;
        private Text _logoMain;
        private Text _logoGlow;
        private float _glitchTimer = 3.2f;

        // Bay 2: Launch Gate + Oscilloscope + Status + 5 PULSES LEDs
        private Texture2D _oscTex;
        private Color32[] _oscPixels;
        private float _oscEnergy;
        private float _oscPhase;
        private Text _shardsStatusText;
        private Image[] _pulseLeds;

        // Bay 3: Chip Matrix + Circuit Cross + Status Strip
        private Image _circuitCrossImg;
        private GameObject _upgradeDotObj;
        private Text _tutorialNewBadge;
        private Text _descStripText;

        // Top-Right Audio / Settings
        private Text _audioBtnLabel;
        private GameObject _settingsPopover;
        private Text _fullscreenBtnLabel;
        private Text _shakeBtnLabel;

        // Right Observatory Interactive Black Hole Sandbox
        private NodeController _dormantBlackHole;
        private readonly NodeController[] _orbitNodes = new NodeController[3];
        private readonly NodeType[] _orbitTypes = { NodeType.Prism, NodeType.Prism, NodeType.Amplifier };
        private readonly float[] _orbitRespawnTimers = new float[3];
        private float _orbitAngle;
        private Vector2 _lastMousePos;
        private bool _isLaunching;
        private bool _forcePulseCharge;
        private int _chargedPulseCount;

        private static readonly Color32 OscBgCol   = new Color32(7, 11, 18, 240);
        private static readonly Color32 OscAxisCol = new Color32(20, 52, 70, 255);

        public void Build(RectTransform canvasRoot, Camera uiCamera)
        {
            Instance = this;
            PixelAssetFactory.EnsureInitialized();

            bool muted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;
            AudioListener.volume = muted ? 0f : 1f;

            _root = new GameObject("TitleScreenOverlay", typeof(RectTransform));
            _root.layer = 5;
            var rootRect = _root.GetComponent<RectTransform>();
            rootRect.SetParent(canvasRoot, false);
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            // 1. Right Observatory Gunmetal Bezel (exact same hardware frame as gameplay HUD, inset to meet 380px console)
            var frameGo = new GameObject("TitleViewportFrame", typeof(RectTransform));
            frameGo.layer = 5;
            frameGo.AddComponent<ViewportFrameUI>().Build(rootRect, leftInset: TitleConsoleWidth - 14f);

            // 2. Right Observatory Hint Banner & Top-Right Audio/Settings Controls
            BuildRightObservatoryOverlay(rootRect);

            // 3. Left 380px Pixel-Art Armored Main Control Console
            BuildLeftArmoredConsole(rootRect);

            // 4. Settings Popover (hidden by default)
            BuildSettingsPopover(rootRect);

            MetaUpgradeManager.OnMetaChanged += RefreshBadges;
            _root.SetActive(false);
        }

        private void OnDestroy()
        {
            MetaUpgradeManager.OnMetaChanged -= RefreshBadges;
            if (_chassisMat != null) Destroy(_chassisMat);
            if (_bay1WaveMat != null) Destroy(_bay1WaveMat);
            if (_oscTex != null) Destroy(_oscTex);
            if (Instance == this) Instance = null;
        }

        public void Show()
        {
            _isLaunching = false;
            _forcePulseCharge = false;
            _chargedPulseCount = 0;

            if (_consoleRect != null) _consoleRect.sizeDelta = new Vector2(TitleConsoleWidth, 0f);
            if (_menuContentGroup != null)
            {
                _menuContentGroup.alpha = 1f;
                _menuContentGroup.blocksRaycasts = true;
            }
            if (_rightHintGroup != null) _rightHintGroup.alpha = 1f;

            if (_root != null) _root.SetActive(true);
            if (_settingsPopover != null) _settingsPopover.SetActive(false);
            RefreshBadges();
            SpawnObservatorySandbox();
            if (gameObject.activeInHierarchy)
            {
                if (_entranceCo != null) StopCoroutine(_entranceCo);
                _entranceCo = StartCoroutine(TitleEntranceRoutine());
            }
        }

        private Coroutine _entranceCo;

        private IEnumerator TitleEntranceRoutine()
        {
            // Smooth heavy-bridge console slide-in (-42px -> 0px, 0.28s EaseOutExpo) + content fade-in
            const float dur = 0.28f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float p = UiMotionFX.EaseOutExpo(Mathf.Clamp01(t / dur));
                if (_consoleRect != null)
                    _consoleRect.anchoredPosition = new Vector2(Mathf.Lerp(-42f, 0f, p), 0f);
                if (_menuContentGroup != null)
                    _menuContentGroup.alpha = p;
                if (_rightHintGroup != null)
                    _rightHintGroup.alpha = p;
                yield return null;
            }
            if (_consoleRect != null) _consoleRect.anchoredPosition = Vector2.zero;
            if (_menuContentGroup != null) _menuContentGroup.alpha = 1f;
            if (_rightHintGroup != null) _rightHintGroup.alpha = 1f;
            _entranceCo = null;
        }

        public void Hide()
        {
            if (_root != null) _root.SetActive(false);
            if (_settingsPopover != null) _settingsPopover.SetActive(false);
            ClearObservatorySandbox();
        }

        private void SpawnObservatorySandbox()
        {
            ClearObservatorySandbox();
            if (BoardSpawner.Instance == null) return;

            _dormantBlackHole = BoardSpawner.Instance.SpawnDynamicNode(NodeType.Singularity, SandboxCenter);
            _orbitAngle = 0.35f;
            for (int i = 0; i < 3; i++)
            {
                float a = _orbitAngle + i * (Mathf.PI * 2f / 3f);
                Vector2 pos = SandboxCenter + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * OrbitRadius;
                _orbitNodes[i] = BoardSpawner.Instance.SpawnDynamicNode(_orbitTypes[i], pos);
                _orbitRespawnTimers[i] = 0f;
            }
        }

        private void ClearObservatorySandbox()
        {
            _dormantBlackHole = null;
            for (int i = 0; i < 3; i++)
            {
                _orbitNodes[i] = null;
                _orbitRespawnTimers[i] = 0f;
            }
            if (BoardSpawner.Instance != null && GameManager.Instance != null && GameManager.Instance.Phase == GamePhase.Title)
                BoardSpawner.Instance.ClearBoard();
        }

        private void RefreshBadges()
        {
            int shards = MetaUpgradeManager.Shards;
            if (_shardsStatusText != null)
                _shardsStatusText.text = $"◆ {shards:N0}";
            if (_campaignProgressBadge != null)
                _campaignProgressBadge.text = $"{Mathf.Clamp(CampaignProgress.HighestClearedLevel, 0, 25):00}/25";

            // Red/gold upgradable notification dot on Permanent Upgrades chip
            if (_upgradeDotObj != null)
            {
                bool canAffordAny = false;
                for (int i = 0; i < MetaUpgradeManager.Definitions.Length; i++)
                {
                    var def = MetaUpgradeManager.Definitions[i];
                    if (MetaUpgradeManager.GetLevel(def.Id) < def.MaxLevel)
                    {
                        int cost = MetaUpgradeManager.GetNextCost(def.Id);
                        if (cost > 0 && shards >= cost) { canAffordAny = true; break; }
                    }
                }
                _upgradeDotObj.SetActive(canAffordAny);
            }

            if (_tutorialNewBadge != null)
            {
                bool isFreshPlayer = shards == 0 && MetaUpgradeManager.TotalSpent == 0;
                _tutorialNewBadge.gameObject.SetActive(isFreshPlayer);
            }
        }

        // =========================================================================
        // LEFT ARMORED PIXEL MAIN CONTROL CONSOLE (380px wide, 3 recessed bays)
        // =========================================================================
        private void BuildLeftArmoredConsole(RectTransform root)
        {
            var consoleGo = new GameObject("TitleLeftConsole", typeof(RectTransform), typeof(Image));
            consoleGo.layer = 5;
            _consoleRect = consoleGo.GetComponent<RectTransform>();
            _consoleRect.SetParent(root, false);
            _consoleRect.anchorMin = new Vector2(0f, 0f);
            _consoleRect.anchorMax = new Vector2(0f, 1f);
            _consoleRect.pivot = new Vector2(0f, 0.5f);
            _consoleRect.anchoredPosition = Vector2.zero;
            _consoleRect.sizeDelta = new Vector2(TitleConsoleWidth, 0f);

            var consoleBg = consoleGo.GetComponent<Image>();
            if (PixelAssetFactory.LeftConsoleArtSprite != null)
            {
                consoleBg.sprite = PixelAssetFactory.LeftConsoleArtSprite;
                consoleBg.type = Image.Type.Simple;
                consoleBg.color = Color.white;
            }
            else
            {
                consoleBg.color = new Color(0.08f, 0.11f, 0.16f, 0.96f);
            }

            // Apply matching 3D chassis shader (blinking LEDs + mouse-reactive metallic sheen)
            Shader chassisShader = Shader.Find("ResonanceStorm/ConsoleChassis3D");
            if (chassisShader != null)
            {
                _chassisMat = new Material(chassisShader);
                consoleBg.material = _chassisMat;
            }

            // Iron-Man transforming physical armor latches along right silhouette
            var armorGo = new GameObject("TitleArmorRig", typeof(RectTransform));
            armorGo.layer = 5;
            armorGo.transform.SetParent(_consoleRect, false);
            armorGo.AddComponent<IronManArmorRig>().Build(_consoleRect);

            // CanvasGroup holding all internal bay contents (smoothly fades out during 380->258 shrink transition)
            var contentGo = new GameObject("ConsoleContents", typeof(RectTransform), typeof(CanvasGroup));
            contentGo.layer = 5;
            var contentRect = contentGo.GetComponent<RectTransform>();
            contentRect.SetParent(_consoleRect, false);
            contentRect.anchorMin = Vector2.zero;
            contentRect.anchorMax = Vector2.one;
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;
            _menuContentGroup = contentGo.GetComponent<CanvasGroup>();

            BuildBay1TitleOscilloscope(contentRect);
            BuildBay2LaunchGateAndStatus(contentRect);
            BuildBay2LowerTelemetry(contentRect);
            BuildBay3SystemModules(contentRect);
        }

        private void BuildBay1TitleOscilloscope(RectTransform parent)
        {
            // Live cyan-green pixel sine wave backdrop (exact same shader as in-game Bay 1!)
            Shader waveSh = Shader.Find("ResonanceStorm/PixelWaveDisplay");
            if (waveSh != null)
            {
                _bay1WaveMat = new Material(waveSh);
                var waveGo = new GameObject("TitleBay1Wave", typeof(RectTransform), typeof(RawImage));
                waveGo.layer = 5;
                var wRect = waveGo.GetComponent<RectTransform>();
                wRect.SetParent(parent, false);
                wRect.anchorMin = new Vector2(0.5f, 1f);
                wRect.anchorMax = new Vector2(0.5f, 1f);
                wRect.pivot = new Vector2(0.5f, 1f);
                wRect.anchoredPosition = new Vector2(BayCenterX, -24f);
                wRect.sizeDelta = new Vector2(256f, 110f);

                var raw = waveGo.GetComponent<RawImage>();
                raw.texture = Texture2D.whiteTexture;
                raw.material = _bay1WaveMat;
                raw.raycastTarget = false;
            }

            // Generated pixel-art Title Logo graphic (Art/ui_title_logo.png: RESONANCE STORM + 《 共振风暴 》 + v5.1)
            _logoGlow = null;
            _logoMain = null;
            var logoGo = new GameObject("TitleLogoArt", typeof(RectTransform), typeof(Image));
            logoGo.layer = 5;
            _logoArtRect = logoGo.GetComponent<RectTransform>();
            _logoArtRect.SetParent(parent, false);
            _logoArtRect.anchorMin = new Vector2(0.5f, 1f);
            _logoArtRect.anchorMax = new Vector2(0.5f, 1f);
            _logoArtRect.pivot = new Vector2(0.5f, 0.5f);
            _logoArtRect.anchoredPosition = new Vector2(BayCenterX, -76f);
            _logoArtRect.sizeDelta = new Vector2(254f, 84f);
            var logoImg = logoGo.GetComponent<Image>();
            logoImg.sprite = LoadArtSprite("Art/ui_title_logo");
            logoImg.preserveAspect = true;
            logoImg.color = Color.white;
            logoImg.raycastTarget = false;
        }

        private RectTransform _logoArtRect;
        private Text _campaignProgressBadge;
        private Image _standbyLedImg;
        private GameObject _standbyArtGo;
        private const string StandbyStatusDefault = "STATUS: STANDBY // 点击观测窗可测试相位波纹";

        private static Sprite LoadArtSprite(string resourcePath)
        {
            var tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null) return null;
            tex.filterMode = FilterMode.Point;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        private void BuildBay2LaunchGateAndStatus(RectTransform parent)
        {
            // 1. Sculpted Titanium-Steel Hardware Launch Button: Roguelike (Alarm-Red plasma core)
            BuildMatteModeButton(parent, "LaunchGateBtn", new Vector2(BayCenterX, -178f), new Vector2(248f, 48f),
                "Art/ui_btn_roguelike_hw", out _,
                () => TriggerLaunch(runTutorial: false));

            // 1b. Sculpted Titanium-Steel Hardware Launch Button: Outer-Space Campaign (Pulse-Cyan plasma core + 01/25 progress badge)
            BuildMatteModeButton(parent, "CampaignBtn", new Vector2(BayCenterX, -228f), new Vector2(248f, 48f),
                "Art/ui_btn_campaign_hw", out _campaignProgressBadge,
                () => { if (CampaignSelectUI.Instance != null) CampaignSelectUI.Instance.Show(); });
        }

        private void BuildMatteModeButton(RectTransform parent, string name, Vector2 pos, Vector2 size, string artResourcePath, out Text rightBadge, Action onClick)
        {
            var btnGo = new GameObject(name, typeof(RectTransform), typeof(Image));
            btnGo.layer = 5;
            var btnRect = btnGo.GetComponent<RectTransform>();
            btnRect.SetParent(parent, false);
            btnRect.anchorMin = new Vector2(0.5f, 1f);
            btnRect.anchorMax = new Vector2(0.5f, 1f);
            btnRect.pivot = new Vector2(0.5f, 0.5f);
            btnRect.anchoredPosition = pos;
            btnRect.sizeDelta = size;

            var btnImg = btnGo.GetComponent<Image>();
            btnImg.sprite = LoadArtSprite(artResourcePath);
            btnImg.preserveAspect = true;
            btnImg.color = Color.white;

            var badgeGo = new GameObject("Badge", typeof(RectTransform), typeof(Text));
            badgeGo.layer = 5;
            var br = badgeGo.GetComponent<RectTransform>();
            br.SetParent(btnRect, false);
            br.anchorMin = new Vector2(1f, 0f);
            br.anchorMax = new Vector2(1f, 0f);
            br.pivot = new Vector2(1f, 0f);
            br.anchoredPosition = new Vector2(-12f, 4f);
            br.sizeDelta = new Vector2(44f, 14f);
            rightBadge = badgeGo.GetComponent<Text>();
            PixelAssetFactory.StylePixelText(rightBadge, 10, new Color(0.56f, 0.88f, 1.00f, 0.90f), TextAnchor.LowerRight);
            rightBadge.text = "";
            rightBadge.raycastTarget = false;

            btnGo.AddComponent<LaunchGateButtonFX>().Initialize(btnImg, onClick);
        }

        private void BuildBay2LowerTelemetry(RectTransform parent)
        {

            // 2. Thin Live Pixel Oscilloscope Line underneath Buttons
            var oscFrameGo = new GameObject("TitleOscilloscope", typeof(RectTransform), typeof(Image));
            oscFrameGo.layer = 5;
            var oscRect = oscFrameGo.GetComponent<RectTransform>();
            oscRect.SetParent(parent, false);
            oscRect.anchorMin = new Vector2(0.5f, 1f);
            oscRect.anchorMax = new Vector2(0.5f, 1f);
            oscRect.pivot = new Vector2(0.5f, 0.5f);
            oscRect.anchoredPosition = new Vector2(BayCenterX, -258f);
            oscRect.sizeDelta = new Vector2(244f, 18f);

            var oscBorder = oscFrameGo.GetComponent<Image>();
            oscBorder.sprite = PixelAssetFactory.Panel9SliceSprite;
            oscBorder.type = Image.Type.Sliced;
            oscBorder.pixelsPerUnitMultiplier = 7f;
            oscBorder.color = new Color(0.32f, 0.76f, 0.92f, 0.78f);
            oscBorder.raycastTarget = false;

            var screenGo = new GameObject("OscScreen", typeof(RectTransform), typeof(RawImage));
            screenGo.layer = 5;
            var sRect = screenGo.GetComponent<RectTransform>();
            sRect.SetParent(oscRect, false);
            sRect.anchorMin = Vector2.zero;
            sRect.anchorMax = Vector2.one;
            sRect.offsetMin = new Vector2(4f, 3f);
            sRect.offsetMax = new Vector2(-4f, -3f);

            _oscTex = new Texture2D(OscTexW, OscTexH, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            _oscPixels = new Color32[OscTexW * OscTexH];
            var oscRaw = screenGo.GetComponent<RawImage>();
            oscRaw.texture = _oscTex;
            oscRaw.raycastTarget = false;

            // 3. Status Readout Row: SYS.READY (left) | ◆ 8,484 (right amber gold)
            CreateBayText(parent, "SysReadyText", "SYS.READY", 13,
                new Vector2(BayCenterX - 60f, -276f), new Vector2(124f, 22f),
                new Color(0.92f, 0.96f, 1.00f, 1f), TextAnchor.MiddleLeft);

            _shardsStatusText = CreateBayText(parent, "ShardsStatusText", "◆ 0", 12,
                new Vector2(BayCenterX + 60f, -276f), new Vector2(124f, 22f),
                new Color(1.00f, 0.72f, 0.19f, 1f), TextAnchor.MiddleRight);

            // 4. 5 Glowing Pixel PULSES Energy Indicator Bars
            CreateBayText(parent, "PulsesHeader", "PULSES", 10,
                new Vector2(BayCenterX, -300f), new Vector2(244f, 16f),
                new Color(0.45f, 0.82f, 0.96f, 0.85f), TextAnchor.MiddleLeft);

            _pulseLeds = new Image[5];
            float totalW = 244f;
            float gap = 8f;
            float ledW = (totalW - gap * 4f) / 5f;
            float startX = BayCenterX - totalW * 0.5f + ledW * 0.5f;

            for (int i = 0; i < 5; i++)
            {
                float x = startX + i * (ledW + gap);
                var slotGo = new GameObject($"PulseLedBg_{i}", typeof(RectTransform), typeof(Image));
                slotGo.layer = 5;
                var slRect = slotGo.GetComponent<RectTransform>();
                slRect.SetParent(parent, false);
                slRect.anchorMin = new Vector2(0.5f, 1f);
                slRect.anchorMax = new Vector2(0.5f, 1f);
                slRect.pivot = new Vector2(0.5f, 0.5f);
                slRect.anchoredPosition = new Vector2(x, -320f);
                slRect.sizeDelta = new Vector2(ledW, 14f);
                var slImg = slotGo.GetComponent<Image>();
                slImg.sprite = PixelAssetFactory.PixelSquareSprite;
                slImg.color = new Color(0.05f, 0.12f, 0.20f, 0.92f);
                slImg.raycastTarget = false;

                var fillGo = new GameObject($"PulseLedFill_{i}", typeof(RectTransform), typeof(Image));
                fillGo.layer = 5;
                var fRect = fillGo.GetComponent<RectTransform>();
                fRect.SetParent(slRect, false);
                fRect.anchorMin = Vector2.zero;
                fRect.anchorMax = Vector2.one;
                fRect.offsetMin = new Vector2(2f, 2f);
                fRect.offsetMax = new Vector2(-2f, -2f);
                var fImg = fillGo.GetComponent<Image>();
                fImg.sprite = PixelAssetFactory.PixelSquareSprite;
                fImg.color = new Color(0.16f, 0.88f, 1.00f, 0.85f);
                fImg.raycastTarget = false;
                _pulseLeds[i] = fImg;
            }
        }

        private void BuildBay3SystemModules(RectTransform parent)
        {
            // Header
            CreateBayText(parent, "ModulesHeader", "SYSTEM MODULES", 11,
                new Vector2(BayCenterX, -384f), new Vector2(246f, 18f),
                new Color(0.45f, 0.82f, 0.96f, 0.88f), TextAnchor.MiddleLeft);

            // Circuit trace backplane connecting the 2x2 chip matrix via a central cross node
            float gridCenterY = -516f;
            Image traceTL = CreateCircuitLine(parent, "Trace_TL", new Vector2(BayCenterX - 32f, gridCenterY + 56f), new Vector2(64f, 2f));
            Image traceTR = CreateCircuitLine(parent, "Trace_TR", new Vector2(BayCenterX + 32f, gridCenterY + 56f), new Vector2(64f, 2f));
            Image traceBL = CreateCircuitLine(parent, "Trace_BL", new Vector2(BayCenterX - 32f, gridCenterY - 56f), new Vector2(64f, 2f));
            Image traceBR = CreateCircuitLine(parent, "Trace_BR", new Vector2(BayCenterX + 32f, gridCenterY - 56f), new Vector2(64f, 2f));
            // Vertical spine
            CreateCircuitLine(parent, "Trace_Spine", new Vector2(BayCenterX, gridCenterY), new Vector2(2f, 114f));

            // Central cross star node
            var crossGo = new GameObject("CircuitCrossNode", typeof(RectTransform), typeof(Image));
            crossGo.layer = 5;
            var crossRect = crossGo.GetComponent<RectTransform>();
            crossRect.SetParent(parent, false);
            crossRect.anchorMin = new Vector2(0.5f, 1f);
            crossRect.anchorMax = new Vector2(0.5f, 1f);
            crossRect.pivot = new Vector2(0.5f, 0.5f);
            crossRect.anchoredPosition = new Vector2(BayCenterX, gridCenterY);
            crossRect.sizeDelta = new Vector2(14f, 14f);
            _circuitCrossImg = crossGo.GetComponent<Image>();
            _circuitCrossImg.sprite = PixelAssetFactory.PixelCrossSprite != null
                ? PixelAssetFactory.PixelCrossSprite
                : PixelAssetFactory.PixelSquareSprite;
            _circuitCrossImg.color = new Color(0.14f, 0.56f, 0.72f, 0.78f);
            _circuitCrossImg.raycastTarget = false;

            // 4 Physical Pixel Chip Cards (2x2)
            float colOffset = 64f;
            float rowTopY = gridCenterY + 56f;
            float rowBotY = gridCenterY - 56f;

            // Chip 1: Permanent Upgrades (Sculpted Hardware Keycap Tile)
            var upgCard = BuildChipCard(parent, "Chip_Upgrades",
                new Vector2(BayCenterX - colOffset, rowTopY),
                "Art/ui_mod_tile_upgrades",
                new Color(1.00f, 0.72f, 0.19f, 1f), traceTL,
                "消耗量子结晶，永久提升基础脉冲与初始算力",
                () => { if (MetaUpgradeUI.Instance != null) MetaUpgradeUI.Instance.Show(); });

            // Upgradable pulsing indicator dot at top-right of Upgrades chip
            var dotGo = new GameObject("UpgradableDot", typeof(RectTransform), typeof(Image));
            dotGo.layer = 5;
            var dotRect = dotGo.GetComponent<RectTransform>();
            dotRect.SetParent(upgCard, false);
            dotRect.anchorMin = new Vector2(1f, 1f);
            dotRect.anchorMax = new Vector2(1f, 1f);
            dotRect.pivot = new Vector2(1f, 1f);
            dotRect.anchoredPosition = new Vector2(-8f, -8f);
            dotRect.sizeDelta = new Vector2(10f, 10f);
            var dotImg = dotGo.GetComponent<Image>();
            dotImg.sprite = PixelAssetFactory.PixelCircleSprite != null ? PixelAssetFactory.PixelCircleSprite : PixelAssetFactory.PixelSquareSprite;
            dotImg.color = new Color(1.00f, 0.24f, 0.28f, 1f);
            dotImg.raycastTarget = false;
            _upgradeDotObj = dotGo;
            _upgradeDotObj.SetActive(false);

            // Chip 2: Archive & Blueprints (Sculpted Hardware Keycap Tile)
            BuildChipCard(parent, "Chip_Archive",
                new Vector2(BayCenterX + colOffset, rowTopY),
                "Art/ui_mod_tile_archive",
                new Color(0.08f, 0.94f, 1.00f, 1f), traceTR,
                "查阅芯片与神器图鉴、Boss 档案及遗产蓝图",
                () => { if (ArchiveUI.Instance != null) ArchiveUI.Instance.Show(); });

            // Chip 3: Field Tutorial (Sculpted Hardware Keycap Tile)
            var tutCard = BuildChipCard(parent, "Chip_Tutorial",
                new Vector2(BayCenterX - colOffset, rowBotY),
                "Art/ui_mod_tile_tutorial",
                new Color(0.24f, 0.92f, 0.62f, 1f), traceBL,
                "启动互动式物理教学，掌握双波干涉与破盾技巧",
                () => TriggerLaunch(runTutorial: true));

            // [NEW] tag for first-time players
            var newGo = new GameObject("NewTag", typeof(RectTransform), typeof(Text));
            newGo.layer = 5;
            var nRect = newGo.GetComponent<RectTransform>();
            nRect.SetParent(tutCard, false);
            nRect.anchorMin = new Vector2(1f, 1f);
            nRect.anchorMax = new Vector2(1f, 1f);
            nRect.pivot = new Vector2(1f, 1f);
            nRect.anchoredPosition = new Vector2(-6f, -5f);
            nRect.sizeDelta = new Vector2(42f, 16f);
            _tutorialNewBadge = newGo.GetComponent<Text>();
            PixelAssetFactory.StylePixelText(_tutorialNewBadge, 9, new Color(1.00f, 0.88f, 0.24f, 1f));
            _tutorialNewBadge.alignment = TextAnchor.MiddleRight;
            _tutorialNewBadge.text = "[NEW]";
            _tutorialNewBadge.raycastTarget = false;
            _tutorialNewBadge.gameObject.SetActive(false);

            // Chip 4: Disconnect / Exit (Sculpted Hardware Keycap Tile)
            BuildChipCard(parent, "Chip_Exit",
                new Vector2(BayCenterX + colOffset, rowBotY),
                "Art/ui_mod_tile_exit",
                new Color(0.86f, 0.28f, 0.36f, 1f), traceBR,
                "安全断开量子观测终端并退出程序",
                QuitGame);
            // Bottom-left breathing space intentionally left clean (descriptions display in the top Observatory Nameplate!)
        }

        private RectTransform BuildChipCard(
            RectTransform parent, string name, Vector2 pos,
            string tileArtPath,
            Color accentColor, Image traceImg, string hoverDesc, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(120f, 84f);

            var tileImg = go.GetComponent<Image>();
            tileImg.sprite = LoadArtSprite(tileArtPath);
            tileImg.preserveAspect = true;
            tileImg.color = new Color(0.68f, 0.74f, 0.82f, 0.96f);

            go.AddComponent<TitleChipCardFX>().Initialize(
                tileImg, traceImg, _circuitCrossImg,
                accentColor, hoverDesc, HandleChipHoverChanged, onClick);

            return rect;
        }

        private void HandleChipHoverChanged(string desc)
        {
            bool hasHover = !string.IsNullOrEmpty(desc);
            if (_standbyArtGo != null) _standbyArtGo.SetActive(!hasHover);
            if (_descStripText != null)
            {
                _descStripText.gameObject.SetActive(hasHover);
                if (hasHover) _descStripText.text = $"MODULE // {desc}";
            }
            if (hasHover)
                _oscEnergy = Mathf.Min(1f, _oscEnergy + 0.35f);
        }

        // =========================================================================
        // RIGHT OBSERVATORY OVERLAY (Hardware Top Nameplate + Compact Audio/Settings)
        // =========================================================================
        private void BuildRightObservatoryOverlay(RectTransform root)
        {
            var groupGo = new GameObject("RightObservatoryOverlay", typeof(RectTransform), typeof(CanvasGroup));
            groupGo.layer = 5;
            var gRect = groupGo.GetComponent<RectTransform>();
            gRect.SetParent(root, false);
            gRect.anchorMin = Vector2.zero;
            gRect.anchorMax = Vector2.one;
            gRect.offsetMin = new Vector2(TitleConsoleWidth, 0f);
            gRect.offsetMax = Vector2.zero;
            _rightHintGroup = groupGo.GetComponent<CanvasGroup>();

            // Recessed hardware metallic nameplate embedded flush along top bezel of the Right Observatory
            var hintPill = new GameObject("ObservatoryStatusPlate", typeof(RectTransform), typeof(Image));
            hintPill.layer = 5;
            var hRect = hintPill.GetComponent<RectTransform>();
            hRect.SetParent(gRect, false);
            hRect.anchorMin = new Vector2(0.5f, 1f);
            hRect.anchorMax = new Vector2(0.5f, 1f);
            hRect.pivot = new Vector2(0.5f, 1f);
            hRect.anchoredPosition = new Vector2(-54f, -10f);
            hRect.sizeDelta = new Vector2(456f, 26f);
            var hBg = hintPill.GetComponent<Image>();
            hBg.sprite = PixelAssetFactory.Panel9SliceSprite;
            hBg.type = Image.Type.Sliced;
            hBg.pixelsPerUnitMultiplier = 6.5f;
            hBg.color = new Color(0.055f, 0.086f, 0.128f, 0.94f);
            hBg.raycastTarget = false;

            // Left 0.5Hz slowly pulsing ghost-green standby status LED
            var ledGo = new GameObject("StandbyLed", typeof(RectTransform), typeof(Image));
            ledGo.layer = 5;
            var lRect = ledGo.GetComponent<RectTransform>();
            lRect.SetParent(hRect, false);
            lRect.anchorMin = new Vector2(0f, 0.5f);
            lRect.anchorMax = new Vector2(0f, 0.5f);
            lRect.pivot = new Vector2(0f, 0.5f);
            lRect.anchoredPosition = new Vector2(10f, 0f);
            lRect.sizeDelta = new Vector2(6f, 6f);
            _standbyLedImg = ledGo.GetComponent<Image>();
            _standbyLedImg.sprite = PixelAssetFactory.PixelSquareSprite;
            _standbyLedImg.color = new Color(0.21f, 0.95f, 0.57f, 1f);
            _standbyLedImg.raycastTarget = false;

            // Generated pixel-art Standby Status label (Art/ui_standby_label.png)
            _standbyArtGo = new GameObject("StandbyArt", typeof(RectTransform), typeof(Image));
            _standbyArtGo.layer = 5;
            var saRect = _standbyArtGo.GetComponent<RectTransform>();
            saRect.SetParent(hRect, false);
            saRect.anchorMin = Vector2.zero;
            saRect.anchorMax = Vector2.one;
            saRect.offsetMin = new Vector2(22f, 4f);
            saRect.offsetMax = new Vector2(-8f, -4f);
            var saImg = _standbyArtGo.GetComponent<Image>();
            saImg.sprite = LoadArtSprite("Art/ui_standby_label");
            saImg.preserveAspect = true;
            saImg.color = Color.white;
            saImg.raycastTarget = false;

            var hTxtGo = new GameObject("HoverDescText", typeof(RectTransform), typeof(Text));
            hTxtGo.layer = 5;
            var htRect = hTxtGo.GetComponent<RectTransform>();
            htRect.SetParent(hRect, false);
            htRect.anchorMin = Vector2.zero;
            htRect.anchorMax = Vector2.one;
            htRect.offsetMin = new Vector2(24f, 0f);
            htRect.offsetMax = new Vector2(-8f, 0f);
            var hTxt = hTxtGo.GetComponent<Text>();
            PixelAssetFactory.StylePixelText(hTxt, 12, new Color(0.76f, 0.90f, 0.98f, 0.92f), TextAnchor.MiddleLeft);
            hTxt.text = StandbyStatusDefault;
            hTxt.raycastTarget = false;
            hTxtGo.SetActive(false);
            _descStripText = hTxt;

            // Top-Right Compact Audio & Settings Buttons
            bool muted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;
            _audioBtnLabel = CreateMiniTopButton(gRect, "AudioBtn", muted ? "♪ 静音" : "♪ 音效",
                new Vector2(-128f, -23f), new Vector2(78f, 26f), ToggleAudio);
            CreateMiniTopButton(gRect, "SettingsBtn", "⚙ 设置",
                new Vector2(-42f, -23f), new Vector2(78f, 26f), ToggleSettingsPopover);
        }

        private void BuildSettingsPopover(RectTransform root)
        {
            _settingsPopover = new GameObject("SettingsPopover", typeof(RectTransform), typeof(Image));
            _settingsPopover.layer = 5;
            var rect = _settingsPopover.GetComponent<RectTransform>();
            rect.SetParent(root, false);
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-24f, -68f);
            rect.sizeDelta = new Vector2(236f, 128f);

            var bg = _settingsPopover.GetComponent<Image>();
            bg.sprite = PixelAssetFactory.Panel9SliceSprite;
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 6f;
            bg.color = new Color(0.04f, 0.08f, 0.14f, 0.96f);

            var title = CreateAnchoredText(rect, "Title", "系统设置 // SETTINGS", 11,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -10f), new Vector2(216f, 18f),
                new Color(0.42f, 0.90f, 1.00f, 0.92f), TextAnchor.MiddleCenter);
            title.raycastTarget = false;

            _fullscreenBtnLabel = CreatePopoverOptionButton(rect, "FullscreenOpt",
                Screen.fullScreen ? "显示模式：全屏" : "显示模式：窗口", -48f, ToggleFullscreen);
            _shakeBtnLabel = CreatePopoverOptionButton(rect, "ShakeOpt",
                GetShakeLabel(), -88f, CycleShakeIntensity);

            _settingsPopover.SetActive(false);
        }

        private void ToggleAudio()
        {
            bool nextMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 0;
            PlayerPrefs.SetInt(MutePrefKey, nextMuted ? 1 : 0);
            PlayerPrefs.Save();
            AudioListener.volume = nextMuted ? 0f : 1f;
            if (_audioBtnLabel != null) _audioBtnLabel.text = nextMuted ? "♪ 静音" : "♪ 音效";
        }

        private void ToggleSettingsPopover()
        {
            if (_settingsPopover == null) return;
            bool next = !_settingsPopover.activeSelf;
            _settingsPopover.SetActive(next);
            if (next)
            {
                if (_fullscreenBtnLabel != null)
                    _fullscreenBtnLabel.text = Screen.fullScreen ? "显示模式：全屏" : "显示模式：窗口";
                if (_shakeBtnLabel != null)
                    _shakeBtnLabel.text = GetShakeLabel();
                UiMotionFX.PlayCrtModalOpen(this, null, _settingsPopover.GetComponent<RectTransform>(), 0f);
            }
        }

        private void ToggleFullscreen()
        {
            Screen.fullScreen = !Screen.fullScreen;
            if (_fullscreenBtnLabel != null)
                _fullscreenBtnLabel.text = Screen.fullScreen ? "显示模式：全屏" : "显示模式：窗口";
        }

        private void CycleShakeIntensity()
        {
            float cur = JuiceController.ShakeScale;
            float next = cur > 0.75f ? 0.5f : (cur > 0.25f ? 0f : 1f);
            JuiceController.ShakeScale = next;
            if (_shakeBtnLabel != null) _shakeBtnLabel.text = GetShakeLabel();
        }

        private static string GetShakeLabel()
        {
            float s = JuiceController.ShakeScale;
            if (s <= 0.05f) return "震动强度：关闭";
            if (s <= 0.65f) return "震动强度：柔和 (50%)";
            return "震动强度：标准 (100%)";
        }

        // =========================================================================
        // SEAMLESS INDUSTRIAL LAUNCH TRANSITION (380px -> 258px + Vacuum Collapse)
        // =========================================================================
        private void TriggerLaunch(bool runTutorial)
        {
            if (_isLaunching) return;
            StartCoroutine(LaunchTransitionRoutine(runTutorial, triggeredByBlackHole: false));
        }

        private IEnumerator LaunchTransitionRoutine(bool runTutorial, bool triggeredByBlackHole)
        {
            _isLaunching = true;
            if (_settingsPopover != null) _settingsPopover.SetActive(false);
            if (_menuContentGroup != null) _menuContentGroup.blocksRaycasts = false;

            if (triggeredByBlackHole)
            {
                if (JuiceController.Instance != null) JuiceController.Instance.TriggerHitstop(0.045f);
                if (PixelParticlePool.Instance != null)
                    PixelParticlePool.Instance.EmitBurst(SandboxCenter, new Color(1.5f, 1.5f, 1.5f, 1f), 28, 2.5f, 8.5f, 0.45f, 0.95f, useCross: true);
                if (FloatingTextPool.Instance != null)
                    FloatingTextPool.Instance.SpawnText(SandboxCenter + Vector2.up * 0.8f, "SINGULARITY IGNITED!", new Color(1.00f, 0.92f, 0.42f, 1f), 1.45f, isHero: true);
            }

            // Stage 1: Left console oscilloscope overdrive + 5 PULSES bars charge sequentially (0.25s)
            _forcePulseCharge = true;
            _oscEnergy = 1.6f;
            for (int i = 1; i <= 5; i++)
            {
                _chargedPulseCount = i;
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
                yield return new WaitForSecondsRealtime(0.045f);
            }

            // Stage 2: Right observatory waves implode inward toward center (0.35s)
            if (WaveManager.Instance != null)
                WaveManager.Instance.VacuumCollapseAllWaves(SandboxCenter);
            if (JuiceController.Instance != null)
                JuiceController.Instance.TriggerShake(triggeredByBlackHole ? 0.45f : 0.25f);
            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlayNodePop(true);

            // Stage 3: Wide 380px Armored Console smoothly shrinks to 258px in-game sidebar width (0.30s)
            float dur = 0.30f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float ease = t * t * (3f - 2f * t);

                if (_consoleRect != null)
                    _consoleRect.sizeDelta = new Vector2(Mathf.Lerp(TitleConsoleWidth, GameConsoleWidth, ease), 0f);
                if (_menuContentGroup != null)
                    _menuContentGroup.alpha = Mathf.Clamp01(1f - t * 1.45f);
                if (_rightHintGroup != null)
                    _rightHintGroup.alpha = Mathf.Clamp01(1f - t * 1.8f);

                yield return null;
            }

            ClearObservatorySandbox();
            Hide();
            if (GameManager.Instance != null)
                GameManager.Instance.StartNewRun(runTutorial: runTutorial);
        }

        // =========================================================================
        // UPDATE: ORBITING SANDBOX + BLACK HOLE EASTER EGG + OSCILLOSCOPE + LEDs
        // =========================================================================
        private void Update()
        {
            if (_root == null || !_root.activeSelf) return;

            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;

            // Mouse velocity boosts Bay 1 pixel wave & Bay 2 oscilloscope
            Vector2 mousePos = GetPointerScreenPosition();
            float mouseSpeed = Vector2.Distance(mousePos, _lastMousePos) / Mathf.Max(0.001f, dt);
            _lastMousePos = mousePos;
            if (mouseSpeed > 120f)
                _oscEnergy = Mathf.Min(1.0f, _oscEnergy + Mathf.Clamp01(mouseSpeed / 2400f) * dt * 2.4f);

            // 1. Bay 1 live pixel wave shader
            if (_bay1WaveMat != null)
            {
                _bay1WaveMat.SetFloat("_Activity", Mathf.Clamp01(0.22f + _oscEnergy * 0.78f));
                _bay1WaveMat.SetFloat("_MultHeat", _isLaunching ? 0.85f : 0.12f);
            }

            // 2. Periodic 4s subtle integer-snapped scanline glitch shimmer on generated Title Logo Art
            _glitchTimer -= dt;
            if (_glitchTimer <= 0f) _glitchTimer = 4.0f;
            if (_logoArtRect != null)
            {
                bool glitching = _glitchTimer > 3.86f;
                float gx = glitching ? Mathf.Round(Mathf.Sin(t * 95f) * 2.0f) : 0f;
                _logoArtRect.anchoredPosition = new Vector2(BayCenterX + gx, -76f);
            }

            // 3. Bay 2 live pixel oscilloscope waveform
            UpdateOscilloscope(dt);

            // 4. Bay 2 5-bar PULSES breathing / launch charge LEDs
            UpdatePulseLeds(t);

            // 5. Standby 0.5Hz LED pulse + Bay 3 circuit cross gentle idle return
            if (_standbyLedImg != null)
            {
                float ledPulse = 0.25f + 0.75f * (0.5f + 0.5f * Mathf.Sin(t * 0.5f * Mathf.PI * 2f));
                _standbyLedImg.color = new Color(0.21f, 0.95f, 0.57f, ledPulse);
            }
            if (_circuitCrossImg != null)
                _circuitCrossImg.color = Color.Lerp(_circuitCrossImg.color, new Color(0.14f, 0.56f, 0.72f, 0.78f), 1f - Mathf.Exp(-6f * dt));

            // 6. Right Observatory interactive Black Hole sandbox
            if (!_isLaunching)
            {
                UpdateSandboxOrbitAndRespawn(dt);
                HandleObservatorySandboxClicks();

                // Easter Egg: Did the player detonate the central Black Hole via Dual-Wave Clamp?
                if (_dormantBlackHole != null && !_dormantBlackHole.IsAlive)
                {
                    StartCoroutine(LaunchTransitionRoutine(runTutorial: false, triggeredByBlackHole: true));
                }
            }
        }

        private void UpdateOscilloscope(float dt)
        {
            if (_oscTex == null) return;
            _oscEnergy = Mathf.MoveTowards(_oscEnergy, 0f, (_isLaunching ? 0.25f : 1.1f) * dt);
            _oscPhase += (5.2f + _oscEnergy * 20f) * dt;

            int midY = OscTexH / 2;
            for (int i = 0; i < _oscPixels.Length; i++) _oscPixels[i] = OscBgCol;
            for (int x = 0; x < OscTexW; x++) _oscPixels[midY * OscTexW + x] = OscAxisCol;

            Color32 waveCol = _isLaunching
                ? new Color32(255, 195, 65, 255)
                : new Color32(45, 238, 255, 255);
            Color32 glowCol = _isLaunching
                ? new Color32(220, 90, 45, 130)
                : new Color32(20, 145, 185, 120);

            float amp = (2.2f + _oscEnergy * 6.2f);
            int prevY = midY;
            for (int x = 0; x < OscTexW; x++)
            {
                float nx = (float)x / OscTexW;
                float env = Mathf.Sin(nx * Mathf.PI);
                float val = Mathf.Sin(nx * 14f + _oscPhase) * 0.65f
                          + Mathf.Sin(nx * 29f - _oscPhase * 1.7f) * 0.35f;
                int y = Mathf.Clamp(midY + Mathf.RoundToInt(val * amp * env), 1, OscTexH - 2);

                int y0 = Mathf.Min(prevY, y);
                int y1 = Mathf.Max(prevY, y);
                for (int yy = y0; yy <= y1; yy++)
                {
                    _oscPixels[yy * OscTexW + x] = waveCol;
                    if (yy + 1 < OscTexH) _oscPixels[(yy + 1) * OscTexW + x] = glowCol;
                    if (yy - 1 >= 0) _oscPixels[(yy - 1) * OscTexW + x] = glowCol;
                }
                prevY = y;
            }

            _oscTex.SetPixels32(_oscPixels);
            _oscTex.Apply(false);
        }

        private void UpdatePulseLeds(float t)
        {
            if (_pulseLeds == null) return;
            for (int i = 0; i < _pulseLeds.Length; i++)
            {
                if (_pulseLeds[i] == null) continue;
                if (_forcePulseCharge)
                {
                    bool lit = i < _chargedPulseCount;
                    _pulseLeds[i].color = lit
                        ? new Color(1.00f, 0.86f, 0.28f, 1.00f)
                        : new Color(0.10f, 0.24f, 0.36f, 0.45f);
                }
                else
                {
                    float wave = 0.45f + 0.55f * Mathf.Sin(t * 3.0f - i * 0.65f);
                    _pulseLeds[i].color = new Color(0.14f, 0.86f, 1.00f, 0.30f + wave * 0.68f);
                }
            }
        }

        private void UpdateSandboxOrbitAndRespawn(float dt)
        {
            _orbitAngle += 0.38f * dt;
            for (int i = 0; i < 3; i++)
            {
                float a = _orbitAngle + i * (Mathf.PI * 2f / 3f);
                Vector2 targetPos = SandboxCenter + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * OrbitRadius;

                if (_orbitNodes[i] != null && _orbitNodes[i].IsAlive)
                {
                    Vector3 cur = _orbitNodes[i].transform.position;
                    _orbitNodes[i].transform.position = Vector3.Lerp(cur, new Vector3(targetPos.x, targetPos.y, cur.z), 1f - Mathf.Exp(-6f * dt));
                }
                else
                {
                    _orbitRespawnTimers[i] += dt;
                    if (_orbitRespawnTimers[i] >= 2.8f && BoardSpawner.Instance != null)
                    {
                        _orbitNodes[i] = BoardSpawner.Instance.SpawnDynamicNode(_orbitTypes[i], targetPos);
                        _orbitRespawnTimers[i] = 0f;
                    }
                }
            }
        }

        private void HandleObservatorySandboxClicks()
        {
            if ((MetaUpgradeUI.Instance != null && MetaUpgradeUI.Instance.IsOpen) ||
                (ArchiveUI.Instance != null && ArchiveUI.Instance.IsOpen) ||
                (CampaignSelectUI.Instance != null && CampaignSelectUI.Instance.IsOpen))
                return;

            bool lmb = false;
            bool rmb = false;
            Vector2 screenPos = GetPointerScreenPosition();
            int touchId = -1;

#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null)
            {
                if (Touchscreen.current.touches.Count >= 2 && Touchscreen.current.touches[1].press.wasPressedThisFrame)
                {
                    rmb = true;
                    screenPos = Touchscreen.current.touches[1].position.ReadValue();
                    touchId = Touchscreen.current.touches[1].touchId.ReadValue();
                }
                else if (Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
                {
                    lmb = true;
                    screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
                    touchId = Touchscreen.current.primaryTouch.touchId.ReadValue();
                }
            }
            if (!lmb && !rmb && Mouse.current != null)
            {
                lmb = Mouse.current.leftButton.wasPressedThisFrame;
                rmb = Mouse.current.rightButton.wasPressedThisFrame;
            }
#else
            if (Input.touchCount >= 2 && Input.GetTouch(1).phase == UnityEngine.TouchPhase.Began)
            {
                rmb = true;
                screenPos = Input.GetTouch(1).position;
                touchId = Input.GetTouch(1).fingerId;
            }
            else if (Input.touchCount > 0 && Input.GetTouch(0).phase == UnityEngine.TouchPhase.Began)
            {
                lmb = true;
                screenPos = Input.GetTouch(0).position;
                touchId = Input.GetTouch(0).fingerId;
            }
            else
            {
                lmb = Input.GetMouseButtonDown(0);
                rmb = Input.GetMouseButtonDown(1);
            }
#endif
            if (!lmb && !rmb) return;

            if (EventSystem.current != null)
            {
                if (touchId >= 0 && EventSystem.current.IsPointerOverGameObject(touchId)) return;
                if (EventSystem.current.IsPointerOverGameObject()) return;
            }

            // Only accept clicks in the right observatory (to the right of the 380px console)
            float consoleScreenWidth = TitleConsoleWidth * (Screen.width / 1280f);
            if (screenPos.x <= consoleScreenWidth) return;

            Camera cam = Camera.main;
            if (cam == null || WaveManager.Instance == null) return;
            Vector3 w = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, Mathf.Abs(cam.transform.position.z)));
            Vector2 clickPos = new Vector2(w.x, w.y);

            _oscEnergy = 1.0f;

            if (lmb)
            {
                var p = WavePayload.CreatePrimary(clickPos);
                p.maxRadius = 4.4f;
                p.speed = 6.4f;
                p.color = new Color(0.22f, 0.96f, 1.45f, 1f);
                WaveManager.Instance.SpawnWave(p);
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayWaveLaunch();
            }
            else if (rmb)
            {
                if (BoardSpawner.Instance != null)
                    BoardSpawner.Instance.SpawnDynamicNode(NodeType.GravityBeacon, clickPos);
                var p = WavePayload.CreatePrismSecondary(clickPos, 2.6f, 1);
                p.speed = 7.2f;
                p.color = new Color(0.84f, 0.38f, 1.45f, 1f);
                WaveManager.Instance.SpawnWave(p);
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayGravityWell();
            }
        }

        private static Vector2 GetPointerScreenPosition()
        {
#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
                return Touchscreen.current.primaryTouch.position.ReadValue();
            if (Mouse.current != null) return Mouse.current.position.ReadValue();
            return Vector2.zero;
#else
            if (Input.touchCount > 0) return Input.GetTouch(0).position;
            return Input.mousePosition;
#endif
        }

        // =========================================================================
        // UI BUILDER HELPERS
        // =========================================================================
        private static Text CreateBayText(RectTransform parent, string name, string content, int size, Vector2 pos, Vector2 sz, Color col, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = sz;
            var txt = go.GetComponent<Text>();
            PixelAssetFactory.StylePixelText(txt, size, col);
            txt.alignment = align;
            txt.text = content;
            txt.raycastTarget = false;
            return txt;
        }

        private static Image CreateCircuitLine(RectTransform parent, string name, Vector2 pos, Vector2 sz)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = sz;
            var img = go.GetComponent<Image>();
            img.sprite = PixelAssetFactory.PixelSquareSprite;
            img.color = new Color(0.10f, 0.34f, 0.44f, 0.65f);
            img.raycastTarget = false;
            return img;
        }

        private static Text CreateMiniTopButton(RectTransform parent, string name, string label, Vector2 anchoredPos, Vector2 size, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            var bg = go.GetComponent<Image>();
            bg.sprite = PixelAssetFactory.Panel9SliceSprite;
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 6f;
            bg.color = new Color(0.06f, 0.14f, 0.24f, 0.82f);

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() =>
            {
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
                onClick?.Invoke();
            });
            UiMotionFX.AttachTacticalButton(btn);

            var txtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtGo.layer = 5;
            var tRect = txtGo.GetComponent<RectTransform>();
            tRect.SetParent(rect, false);
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;
            var txt = txtGo.GetComponent<Text>();
            PixelAssetFactory.StylePixelText(txt, 11, new Color(0.84f, 0.96f, 1.00f, 0.96f));
            txt.text = label;
            txt.raycastTarget = false;
            return txt;
        }

        private static Text CreatePopoverOptionButton(RectTransform parent, string name, string label, float posY, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, posY);
            rect.sizeDelta = new Vector2(204f, 30f);

            var bg = go.GetComponent<Image>();
            bg.sprite = PixelAssetFactory.Panel9SliceSprite;
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 6f;
            bg.color = new Color(0.08f, 0.18f, 0.30f, 0.92f);

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() =>
            {
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
                onClick?.Invoke();
            });
            UiMotionFX.AttachTacticalButton(btn);

            var txtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtGo.layer = 5;
            var tRect = txtGo.GetComponent<RectTransform>();
            tRect.SetParent(rect, false);
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;
            var txt = txtGo.GetComponent<Text>();
            PixelAssetFactory.StylePixelText(txt, 11, new Color(0.92f, 0.98f, 1.00f, 1f));
            txt.text = label;
            txt.raycastTarget = false;
            return txt;
        }

        private static Text CreateAnchoredText(
            RectTransform parent, string name, string content, int size,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 pos, Vector2 sz, Color col, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = pos;
            rect.sizeDelta = sz;

            var txt = go.GetComponent<Text>();
            PixelAssetFactory.StylePixelText(txt, size, col);
            txt.alignment = align;
            txt.text = content;
            return txt;
        }

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

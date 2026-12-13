using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// v6.0 Campaign Narrative & Animated Pixel Tactical Comms UI:
    /// 1. 3-second Opening Terminal White-Text Intro (zero bloat, auto-enters 1-1 or click to skip)
    /// 2. Top-Right 160x160 Animated 4-Frame Pixel Tactical Comms Window (with 4 expression state tints, micro-bounce & scanlines)
    /// 3. Pre-Boss Arrogant Wager Popup (Accept high-risk challenge vs Play Safe)
    /// 4. Post-Boss 10-second Two-Choice Frequency Tuning Modal + Comic Bad End zero-penalty retry
    /// 5. Chapter 3 1.0s Singularity Identity Twist Glitch Screen
    /// 6. Chapter 5 Chronos 4-Girl All-Star Rescue Cutscene
    /// 7. Instant Stage Retry Modal (for 1-3 Quantum Bowling & failed Campaign levels)
    /// </summary>
    public class CampaignCommsUI : MonoBehaviour
    {
        public static CampaignCommsUI Instance { get; private set; }

        private RectTransform _root;

        // 0. Live Top-Center Campaign Objective Banner (always visible during Campaign stages!)
        private GameObject _objectiveBanner;
        private Text _objectiveMainTxt;
        private Text _objectiveHintTxt;

        // 1. Live 210x260 Generated Pixel-Art CRT Boss Comms Monitor (top-right of Right Observatory)
        private GameObject _commsBox;
        private Image _commsFrame;
        private Image _portraitImg;
        private Image _stateOverlayImg;
        private Image _crtGlassImg;
        private Image _crtScanBeamImg;
        private RectTransform _crtScanBeamRect;
        private Image _crtGlitchBandImg;
        private RectTransform _crtGlitchBandRect;
        private Text _comicFxBadge;
        private Text _bossNameTxt;
        private GameObject _barkBubbleGo;
        private Text _bossBarkTxt;
        private Text _sensorStatusTxt;
        private Sprite[] _activeFrames;
        private BossPortraitState _portraitState;
        private BossPortraitState _displayedState;
        private float _statePunchTimer;
        private float _switchGlitchTimer;
        private float _lockShakeTimer;
        private Vector2 _commsBasePos = new Vector2(-18f, -18f);
        private float _crtScanY;
        private float _crtGlitchTimer;
        private float _crtGlitchCooldown;
        private string _activeCallsign = "CARINA";
        private string _fullBarkText = "";
        private float _typewriterTimer;
        private int _typewriterChars;

        // 2. Fullscreen Terminal / Glitch Overlay (Opening Intro & Chapter 3 Twist)
        private GameObject _terminalOverlay;
        private Image _terminalBg;
        private Text _terminalText;
        private bool _skipTerminalRequested;

        // 3. Center Modal (Boss Wager / Post-Boss 2-Choice / Bad End / Stage Retry)
        private GameObject _modalRoot;
        private Image _modalBackdrop;
        private RectTransform _modalCardRect;
        private Coroutine _modalOpenCo;
        private Image _modalPortrait;
        private Image _modalScanBeamImg;
        private RectTransform _modalScanBeamRect;
        private Sprite _defeatSignalSprite;
        private float _modalScanY;
        private Sprite[] _modalFrames;
        private Text _modalHeader;
        private Text _modalBody;
        private Text _modalBtnALabel;
        private Text _modalBtnBLabel;
        private Button _modalBtnA;
        private Button _modalBtnB;
        private Action _onBtnA;
        private Action _onBtnB;

        // 4. Chapter Opening Animated Comic Storyboard Overlay
        private GameObject _comicRoot;
        private Image _comicPanelImg;
        private Text _comicCaptionTxt;
        private ComicPanelDef[] _activeComicPanels;
        private int _comicIndex;
        private float _comicPanelTimer;
        private Action _onComicDone;
        private readonly Dictionary<string, Sprite> _comicSpriteCache = new Dictionary<string, Sprite>();

        // 5. Progressive NPC Guide (老船长巴尼) Armored Mechanical Dialogue Console
        private GameObject _npcRoot;
        private Image _npcBackdropImg;
        private RectTransform _npcBoxRect;
        private Coroutine _npcOpenCo;
        private Image _npcPortraitImg;
        private RectTransform _npcScanBeamRect;
        private float _npcScanY;
        private Image _npcItemIconImg;
        private Text _npcBadgeTxt;
        private Text _npcBodyTxt;
        private Text _npcNextBtnLabel;
        private Sprite[] _novaFrames;
        private NpcGuideStep[] _npcSteps;
        private int _npcStepIdx;
        private Action _onNpcDone;

        public bool IsNpcGuideOpen => _npcRoot != null && _npcRoot.activeSelf;

        private readonly Dictionary<string, Sprite[]> _frameCache = new Dictionary<string, Sprite[]>();

        public void Build(RectTransform canvasRoot)
        {
            Instance = this;
            PixelAssetFactory.EnsureInitialized();

            var go = new GameObject("CampaignCommsRoot", typeof(RectTransform));
            go.layer = 5;
            _root = go.GetComponent<RectTransform>();
            _root.SetParent(canvasRoot, false);
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.one;
            _root.offsetMin = Vector2.zero;
            _root.offsetMax = Vector2.zero;

            BuildObjectiveBanner();
            BuildBossCommsWindow();
            BuildTerminalOverlay();
            BuildComicStoryboardOverlay();
            BuildNpcGuideOverlay();
            BuildCenterModal();
            HideAll();
        }

        private void BuildObjectiveBanner()
        {
            _objectiveBanner = new GameObject("CampaignObjectiveBanner", typeof(RectTransform), typeof(Image));
            _objectiveBanner.layer = 5;
            var r = _objectiveBanner.GetComponent<RectTransform>();
            r.SetParent(_root, false);
            r.anchorMin = new Vector2(0.5f, 1f);
            r.anchorMax = new Vector2(0.5f, 1f);
            r.pivot = new Vector2(0.5f, 1f);
            r.anchoredPosition = new Vector2(110f, -20f);
            r.sizeDelta = new Vector2(520f, 48f);

            var bg = _objectiveBanner.GetComponent<Image>();
            bg.sprite = PixelAssetFactory.Panel9SliceSprite;
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 6f;
            bg.color = new Color(0.05f, 0.14f, 0.24f, 0.88f);
            bg.raycastTarget = false;

            _objectiveMainTxt = CreateText(r, "ObjMain", "", 13, new Vector2(0f, 9f), new Vector2(500f, 20f), new Color(1.00f, 0.86f, 0.30f, 1f), TextAnchor.MiddleCenter);
            _objectiveMainTxt.fontStyle = FontStyle.Bold;
            _objectiveHintTxt = CreateText(r, "ObjHint", "", 10, new Vector2(0f, -11f), new Vector2(500f, 18f), new Color(0.72f, 0.94f, 1.00f, 0.92f), TextAnchor.MiddleCenter);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void HideAll()
        {
            if (_objectiveBanner != null) _objectiveBanner.SetActive(false);
            if (_commsBox != null) _commsBox.SetActive(false);
            if (_barkBubbleGo != null) _barkBubbleGo.SetActive(false);
            if (_terminalOverlay != null) _terminalOverlay.SetActive(false);
            if (_comicRoot != null) _comicRoot.SetActive(false);
            if (_npcRoot != null) _npcRoot.SetActive(false);
            if (_modalRoot != null) _modalRoot.SetActive(false);
        }

        public void HideBossComms()
        {
            if (_commsBox != null) _commsBox.SetActive(false);
            if (_barkBubbleGo != null) _barkBubbleGo.SetActive(false);
        }

        private Sprite[] LoadBossFrames(string resourcePrefix)
        {
            if (string.IsNullOrEmpty(resourcePrefix)) return null;
            if (_frameCache.TryGetValue(resourcePrefix, out var cached)) return cached;

            var list = new List<Sprite>(8);
            for (int i = 0; i < 8; i++)
            {
                Texture2D tex = Resources.Load<Texture2D>(resourcePrefix + i);
                if (tex != null)
                {
                    tex.filterMode = FilterMode.Point;
                    var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                    list.Add(sp);
                }
            }
            var arr = list.Count > 0 ? list.ToArray() : new[] { PixelAssetFactory.SingularityRingSprite };
            _frameCache[resourcePrefix] = arr;
            return arr;
        }

        // =========================================================================
        // 1. TOP-RIGHT 210x260 PIXEL-ART CRT MONITOR HOUSING + TYPEWRITER BUBBLE
        // =========================================================================
        private void BuildBossCommsWindow()
        {
            // Root container sized 210x260 to match generated Art/ui_comms_monitor.png
            _commsBox = new GameObject("BossTacticalComms", typeof(RectTransform));
            _commsBox.layer = 5;
            var r = _commsBox.GetComponent<RectTransform>();
            r.SetParent(_root, false);
            r.anchorMin = new Vector2(1f, 1f);
            r.anchorMax = new Vector2(1f, 1f);
            r.pivot = new Vector2(1f, 1f);
            r.anchoredPosition = new Vector2(-18f, -18f);
            r.sizeDelta = new Vector2(210f, 260f);

            // LAYER 1 (BEHIND BEZEL): Masked CRT screen viewport aligned to exact cutout (x=49..161, y=63..155) with 3px bleed
            var screenMaskGo = new GameObject("CrtMonitorViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            screenMaskGo.layer = 5;
            var smr = screenMaskGo.GetComponent<RectTransform>();
            smr.SetParent(r, false);
            smr.anchorMin = new Vector2(0f, 1f);
            smr.anchorMax = new Vector2(0f, 1f);
            smr.pivot = new Vector2(0f, 1f);
            smr.anchoredPosition = new Vector2(46f, -60f);
            smr.sizeDelta = new Vector2(119f, 99f);
            var smBg = screenMaskGo.GetComponent<Image>();
            smBg.sprite = PixelAssetFactory.PixelSquareSprite;
            smBg.color = new Color(0.043f, 0.071f, 0.102f, 1f); // #0B121A dark CRT backing
            smBg.raycastTarget = false;

            // Boss portrait centered inside the mask (118x118 preserveAspect so face fills CRT glass cleanly without squish)
            var pGo = new GameObject("Portrait128", typeof(RectTransform), typeof(Image));
            pGo.layer = 5;
            var pr = pGo.GetComponent<RectTransform>();
            pr.SetParent(smr, false);
            pr.anchorMin = new Vector2(0.5f, 0.5f);
            pr.anchorMax = new Vector2(0.5f, 0.5f);
            pr.pivot = new Vector2(0.5f, 0.5f);
            pr.anchoredPosition = Vector2.zero;
            pr.sizeDelta = new Vector2(118f, 118f);
            _portraitImg = pGo.GetComponent<Image>();
            _portraitImg.preserveAspect = true;
            _portraitImg.raycastTarget = false;

            // Expression state tint overlay (subtle monitor phosphor tint)
            var ovGo = new GameObject("StateOverlay", typeof(RectTransform), typeof(Image));
            ovGo.layer = 5;
            var ovr = ovGo.GetComponent<RectTransform>();
            ovr.SetParent(smr, false);
            ovr.anchorMin = Vector2.zero;
            ovr.anchorMax = Vector2.one;
            ovr.offsetMin = Vector2.zero;
            ovr.offsetMax = Vector2.zero;
            _stateOverlayImg = ovGo.GetComponent<Image>();
            _stateOverlayImg.sprite = PixelAssetFactory.PixelSquareSprite;
            _stateOverlayImg.color = Color.clear;
            _stateOverlayImg.raycastTarget = false;

            // Generated curved CRT glass reflection + scanline overlay (Art/ui_crt_glass_fx.png)
            var crtGo = new GameObject("CrtGlassFx", typeof(RectTransform), typeof(Image));
            crtGo.layer = 5;
            var crtr = crtGo.GetComponent<RectTransform>();
            crtr.SetParent(smr, false);
            crtr.anchorMin = Vector2.zero;
            crtr.anchorMax = Vector2.one;
            crtr.offsetMin = Vector2.zero;
            crtr.offsetMax = Vector2.zero;
            _crtGlassImg = crtGo.GetComponent<Image>();
            var glassTex = Resources.Load<Texture2D>("Art/ui_crt_glass_fx");
            if (glassTex != null)
            {
                glassTex.filterMode = FilterMode.Point;
                _crtGlassImg.sprite = Sprite.Create(glassTex, new Rect(0, 0, glassTex.width, glassTex.height), new Vector2(0.5f, 0.5f), 100f);
                _crtGlassImg.color = new Color(1f, 1f, 1f, 0.72f);
            }
            else
            {
                _crtGlassImg.color = Color.clear;
            }
            _crtGlassImg.raycastTarget = false;

            // Generated sweeping pixel-art CRT phosphor scan-beam (Art/ui_crt_scanbeam.png) clipped by RectMask2D
            Sprite scanBeamSprite = null;
            var beamTex = Resources.Load<Texture2D>("Art/ui_crt_scanbeam");
            if (beamTex != null)
            {
                beamTex.filterMode = FilterMode.Point;
                scanBeamSprite = Sprite.Create(beamTex, new Rect(0, 0, beamTex.width, beamTex.height), new Vector2(0.5f, 0.5f), 100f);
            }

            var scanGo = new GameObject("CrtScanBeam", typeof(RectTransform), typeof(Image));
            scanGo.layer = 5;
            _crtScanBeamRect = scanGo.GetComponent<RectTransform>();
            _crtScanBeamRect.SetParent(smr, false);
            _crtScanBeamRect.anchorMin = new Vector2(0f, 1f);
            _crtScanBeamRect.anchorMax = new Vector2(1f, 1f);
            _crtScanBeamRect.pivot = new Vector2(0.5f, 0.5f);
            _crtScanBeamRect.sizeDelta = new Vector2(0f, 34f);
            _crtScanBeamImg = scanGo.GetComponent<Image>();
            _crtScanBeamImg.sprite = scanBeamSprite;
            _crtScanBeamImg.color = scanBeamSprite != null ? new Color(0.35f, 0.96f, 1.00f, 0.36f) : Color.clear;
            _crtScanBeamImg.raycastTarget = false;

            // Secondary horizontal signal-interference glitch band (flashes intermittently & rapidly on BrokenBlush)
            var glitchGo = new GameObject("CrtGlitchBand", typeof(RectTransform), typeof(Image));
            glitchGo.layer = 5;
            _crtGlitchBandRect = glitchGo.GetComponent<RectTransform>();
            _crtGlitchBandRect.SetParent(smr, false);
            _crtGlitchBandRect.anchorMin = new Vector2(0f, 1f);
            _crtGlitchBandRect.anchorMax = new Vector2(1f, 1f);
            _crtGlitchBandRect.pivot = new Vector2(0.5f, 0.5f);
            _crtGlitchBandRect.sizeDelta = new Vector2(0f, 14f);
            _crtGlitchBandImg = glitchGo.GetComponent<Image>();
            _crtGlitchBandImg.sprite = scanBeamSprite;
            _crtGlitchBandImg.color = Color.clear;
            _crtGlitchBandImg.raycastTarget = false;

            // Exaggerated Studio-Trigger comic reaction pop badge (!?! / !! / ✦) inside top-right of monitor glass
            _comicFxBadge = CreateText(smr, "ComicReactionFX", "", 16, new Vector2(36f, 28f), new Vector2(48f, 24f), new Color(1f, 0.25f, 0.45f, 1f), TextAnchor.MiddleCenter);
            _comicFxBadge.fontStyle = FontStyle.Bold;

            // LAYER 2 (ON TOP OF VIEWPORT): Generated sculpted pixel-art CRT monitor housing (Art/ui_comms_monitor.png)
            var housingGo = new GameObject("MonitorHousingBezel", typeof(RectTransform), typeof(Image));
            housingGo.layer = 5;
            var hr = housingGo.GetComponent<RectTransform>();
            hr.SetParent(r, false);
            hr.anchorMin = Vector2.zero;
            hr.anchorMax = Vector2.one;
            hr.offsetMin = Vector2.zero;
            hr.offsetMax = Vector2.zero;
            _commsFrame = housingGo.GetComponent<Image>();
            var housingTex = Resources.Load<Texture2D>("Art/ui_comms_monitor");
            if (housingTex != null)
            {
                housingTex.filterMode = FilterMode.Point;
                _commsFrame.sprite = Sprite.Create(housingTex, new Rect(0, 0, housingTex.width, housingTex.height), new Vector2(0.5f, 0.5f), 100f);
                _commsFrame.type = Image.Type.Simple;
                _commsFrame.color = Color.white;
            }
            else
            {
                _commsFrame.sprite = PixelAssetFactory.Panel9SliceSprite;
                _commsFrame.type = Image.Type.Sliced;
                _commsFrame.color = new Color(0.23f, 0.29f, 0.39f, 0.96f);
            }
            _commsFrame.raycastTarget = false;

            // LAYER 3 (LOWER RECESSED TRAY): Callsign // STATE + 6 Sensor Pips
            _bossNameTxt = CreateText(r, "BossStatusTag", "CARINA // IDLE", 10, new Vector2(0f, -64f), new Vector2(150f, 18f), new Color(0.00f, 0.94f, 1.00f, 1f), TextAnchor.MiddleCenter);
            _bossNameTxt.fontStyle = FontStyle.Bold;

            _sensorStatusTxt = CreateText(r, "SensorStatus", "◆◆◆◆◆◆", 10, new Vector2(0f, -84f), new Vector2(150f, 18f), new Color(1f, 0.78f, 0.24f, 0.96f), TextAnchor.MiddleCenter);

            // Floating transparent-black typewriter speech bubble cleanly below the 210x260 monitor
            _barkBubbleGo = new GameObject("BossBarkBubble", typeof(RectTransform), typeof(Image));
            _barkBubbleGo.layer = 5;
            var br = _barkBubbleGo.GetComponent<RectTransform>();
            br.SetParent(_root, false);
            br.anchorMin = new Vector2(1f, 1f);
            br.anchorMax = new Vector2(1f, 1f);
            br.pivot = new Vector2(1f, 1f);
            br.anchoredPosition = new Vector2(-18f, -284f);
            br.sizeDelta = new Vector2(256f, 68f);
            var bBg = _barkBubbleGo.GetComponent<Image>();
            bBg.sprite = PixelAssetFactory.Panel9SliceSprite;
            bBg.type = Image.Type.Sliced;
            bBg.pixelsPerUnitMultiplier = 6f;
            bBg.color = new Color(0.03f, 0.05f, 0.09f, 0.86f);
            bBg.raycastTarget = false;

            _bossBarkTxt = CreateText(br, "BossBark", "", 11, Vector2.zero, new Vector2(236f, 56f), new Color(0.92f, 0.97f, 1f, 0.98f), TextAnchor.MiddleLeft);
            _bossBarkTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            _bossBarkTxt.lineSpacing = 1.22f;
        }

        public void ShowBossComms(BossDossier dossier, BossPortraitState state, string bark)
        {
            if (_commsBox == null) return;
            _activeFrames = LoadBossFrames(dossier.ResourcePrefix);
            _activeCallsign = dossier.Id.ToString().ToUpperInvariant();
            _commsFrame.color = Color.white;
            _displayedState = state;
            SetBossState(state, bark, forceGlitch: true);
            _commsBox.SetActive(true);
            if (_barkBubbleGo != null) _barkBubbleGo.SetActive(true);
        }

        public void SetBossState(BossPortraitState state, string bark, bool forceGlitch = false)
        {
            bool changed = forceGlitch || state != _portraitState;
            _portraitState = state;
            _statePunchTimer = 0.45f;
            if (changed)
            {
                _switchGlitchTimer = 0.14f; // 0.14s signal interference before locking new sprite!
            }
            if (state == BossPortraitState.LockSmug && changed)
            {
                _lockShakeTimer = 0.18f;
                if (GameHUD.Instance != null) GameHUD.Instance.TriggerFrequencyLockArcFlash();
            }
            if (_comicFxBadge != null)
            {
                _comicFxBadge.text = state switch
                {
                    BossPortraitState.AlertTense  => "!!",
                    BossPortraitState.LockSmug    => "✦",
                    BossPortraitState.BrokenBlush => "!?!",
                    _                             => ""
                };
                _comicFxBadge.color = state switch
                {
                    BossPortraitState.AlertTense  => new Color(1.00f, 0.78f, 0.16f, 1f),
                    BossPortraitState.LockSmug    => new Color(0.88f, 0.36f, 1.00f, 1f),
                    BossPortraitState.BrokenBlush => new Color(1.00f, 0.22f, 0.48f, 1f),
                    _                             => Color.clear
                };
            }
            string stateLabel = state switch
            {
                BossPortraitState.AlertTense  => "ALERT",
                BossPortraitState.LockSmug    => "LOCKED",
                BossPortraitState.BrokenBlush => "BROKEN",
                _                             => "IDLE"
            };
            if (_bossNameTxt != null)
            {
                _bossNameTxt.text = $"{_activeCallsign} // {stateLabel}";
                _bossNameTxt.color = state switch
                {
                    BossPortraitState.AlertTense  => new Color(1.00f, 0.72f, 0.19f, 1f),
                    BossPortraitState.LockSmug    => new Color(0.85f, 0.34f, 1.00f, 1f),
                    BossPortraitState.BrokenBlush => new Color(1.00f, 0.32f, 0.56f, 1f),
                    _                             => new Color(0.00f, 0.94f, 1.00f, 1f)
                };
            }

            if (!string.IsNullOrEmpty(bark))
            {
                _fullBarkText = bark;
                _typewriterChars = 0;
                _typewriterTimer = 0f;
                if (_bossBarkTxt != null) _bossBarkTxt.text = "";
            }

            if (_stateOverlayImg != null)
            {
                switch (state)
                {
                    case BossPortraitState.IdleArrogant: _stateOverlayImg.color = Color.clear; break;
                    case BossPortraitState.AlertTense:   _stateOverlayImg.color = new Color(1.00f, 0.58f, 0.14f, 0.16f); break;
                    case BossPortraitState.LockSmug:     _stateOverlayImg.color = new Color(0.72f, 0.22f, 1.00f, 0.24f); break;
                    case BossPortraitState.BrokenBlush:  _stateOverlayImg.color = new Color(1.00f, 0.34f, 0.58f, 0.24f); break;
                }
            }
        }

        // =========================================================================
        // 2. OPENING TERMINAL INTRO & CHAPTER 3 IDENTITY TWIST
        // =========================================================================
        private void BuildTerminalOverlay()
        {
            _terminalOverlay = new GameObject("TerminalOverlay", typeof(RectTransform), typeof(Image), typeof(Button));
            _terminalOverlay.layer = 5;
            var r = _terminalOverlay.GetComponent<RectTransform>();
            r.SetParent(_root, false);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
            _terminalBg = _terminalOverlay.GetComponent<Image>();
            _terminalBg.color = new Color(0.01f, 0.015f, 0.03f, 0.98f);
            _terminalOverlay.GetComponent<Button>().onClick.AddListener(() => _skipTerminalRequested = true);

            _terminalText = CreateText(r, "TermTxt", "", 18, Vector2.zero, new Vector2(860f, 240f), Color.white, TextAnchor.MiddleLeft);
            _terminalText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _terminalText.lineSpacing = 1.65f;
        }

        public void PlayOpeningTerminalIntro(Action onDone)
        {
            StartCoroutine(TerminalSequenceRoutine(CampaignCatalog.OpeningTerminalLines, Color.white, isGlitch: false, holdSeconds: 2.2f, onDone));
        }

        public void PlayChapter3Twist(Action onDone)
        {
            StartCoroutine(TerminalSequenceRoutine(CampaignCatalog.Chapter3TwistLines, new Color(1.00f, 0.26f, 0.32f, 1f), isGlitch: true, holdSeconds: 3.0f, onDone));
        }

        private IEnumerator TerminalSequenceRoutine(string[] lines, Color textCol, bool isGlitch, float holdSeconds, Action onDone)
        {
            _skipTerminalRequested = false;
            _terminalOverlay.SetActive(true);
            _terminalText.color = textCol;
            _terminalText.text = "";

            if (isGlitch)
            {
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlaySingularityDetonate();
                float g = 0f;
                while (g < 0.75f)
                {
                    g += Time.unscaledDeltaTime;
                    _terminalBg.color = (Mathf.FloorToInt(g * 28f) % 2 == 0)
                        ? new Color(0.18f, 0.02f, 0.06f, 0.98f)
                        : new Color(0.02f, 0.14f, 0.18f, 0.98f);
                    yield return null;
                }
            }
            _terminalBg.color = new Color(0.01f, 0.015f, 0.03f, 0.98f);

            string built = "";
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0) built += "\n";
                built += lines[i];
                _terminalText.text = built + "\n\n<color=#557A90>[ 点击任意处继续 ]</color>";
                _terminalText.supportRichText = true;
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
                float w = 0f;
                while (w < 0.75f && !_skipTerminalRequested) { w += Time.unscaledDeltaTime; yield return null; }
            }

            float hold = 0f;
            while (hold < holdSeconds && !_skipTerminalRequested) { hold += Time.unscaledDeltaTime; yield return null; }

            _terminalOverlay.SetActive(false);
            onDone?.Invoke();
        }

        public IEnumerator PlayChronosRescueCutsceneRoutine()
        {
            CampaignBossId[] allies = { CampaignBossId.Carina, CampaignBossId.Mira, CampaignBossId.Vivian, CampaignBossId.Twins };
            string[] lines =
            {
                "“别想格式化他！”",
                "“总线权限已黑入！”",
                "“把算力全灌给他！”",
                "“全功率共振，启动！”"
            };
            for (int i = 0; i < allies.Length; i++)
            {
                var d = CampaignCatalog.GetBossDossier(allies[i]);
                ShowBossComms(d, BossPortraitState.AlertTense, lines[i]);
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayNodePop(true);
                yield return new WaitForSecondsRealtime(0.85f);
            }
            var chronos = CampaignCatalog.GetBossDossier(CampaignBossId.Chronos);
            ShowBossComms(chronos, BossPortraitState.BrokenBlush, "“什么……观测站权限被她们联手夺走了？！”");
        }

        // =========================================================================
        // 4. OPENING 4-PANEL DYNAMIC COMIC STORYBOARD PLAYER
        // =========================================================================
        private void BuildComicStoryboardOverlay()
        {
            _comicRoot = new GameObject("ComicStoryboardRoot", typeof(RectTransform), typeof(Image));
            _comicRoot.layer = 5;
            var r = _comicRoot.GetComponent<RectTransform>();
            r.SetParent(_root, false);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
            _comicRoot.GetComponent<Image>().color = new Color(0.01f, 0.014f, 0.032f, 0.98f);

            // Outer comic frame border (16:9 viewport with Mask for Ken Burns slow zoom)
            var frameGo = new GameObject("ComicFrame", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            frameGo.layer = 5;
            var fr = frameGo.GetComponent<RectTransform>();
            fr.SetParent(r, false);
            fr.anchoredPosition = new Vector2(0f, 38f);
            fr.sizeDelta = new Vector2(880f, 495f);
            var fBg = frameGo.GetComponent<Image>();
            fBg.sprite = PixelAssetFactory.Panel9SliceSprite;
            fBg.type = Image.Type.Sliced;
            fBg.pixelsPerUnitMultiplier = 4f;
            fBg.color = new Color(0.24f, 0.88f, 1.00f, 0.95f);

            var imgGo = new GameObject("PanelArt", typeof(RectTransform), typeof(Image));
            imgGo.layer = 5;
            var ir = imgGo.GetComponent<RectTransform>();
            ir.SetParent(fr, false);
            ir.anchorMin = Vector2.zero;
            ir.anchorMax = Vector2.one;
            ir.offsetMin = new Vector2(6f, 6f);
            ir.offsetMax = new Vector2(-6f, -6f);
            _comicPanelImg = imgGo.GetComponent<Image>();
            _comicPanelImg.preserveAspect = false;

            // Caption strip below comic frame
            var capBg = new GameObject("CaptionBox", typeof(RectTransform), typeof(Image));
            capBg.layer = 5;
            var cr = capBg.GetComponent<RectTransform>();
            cr.SetParent(r, false);
            cr.anchoredPosition = new Vector2(0f, -242f);
            cr.sizeDelta = new Vector2(880f, 60f);
            var cbImg = capBg.GetComponent<Image>();
            cbImg.sprite = PixelAssetFactory.Panel9SliceSprite;
            cbImg.type = Image.Type.Sliced;
            cbImg.pixelsPerUnitMultiplier = 5f;
            cbImg.color = new Color(0.05f, 0.11f, 0.20f, 0.96f);

            _comicCaptionTxt = CreateText(cr, "Caption", "", 15, Vector2.zero, new Vector2(840f, 48f), new Color(0.95f, 0.98f, 1f, 1f), TextAnchor.MiddleCenter);
            _comicCaptionTxt.horizontalOverflow = HorizontalWrapMode.Wrap;

            // Generated pixel-art Right Arrow button (Art/ui_arrow_next.png, zero procedural lines/text!)
            var nextGo = new GameObject("ComicNextArrowBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            nextGo.layer = 5;
            var nr = nextGo.GetComponent<RectTransform>();
            nr.SetParent(r, false);
            nr.anchoredPosition = new Vector2(400f, -304f);
            nr.sizeDelta = new Vector2(68f, 68f);
            var nImg = nextGo.GetComponent<Image>();
            var arrowTex = Resources.Load<Texture2D>("Art/ui_arrow_next");
            if (arrowTex != null)
            {
                arrowTex.filterMode = FilterMode.Point;
                nImg.sprite = Sprite.Create(arrowTex, new Rect(0, 0, arrowTex.width, arrowTex.height), new Vector2(0.5f, 0.5f), 100f);
                nImg.preserveAspect = true;
                nImg.color = Color.white;
            }
            var nBtn = nextGo.GetComponent<Button>();
            nBtn.targetGraphic = nImg;
            nBtn.onClick.AddListener(AdvanceComicPanel);
            UiMotionFX.AttachTacticalButton(nBtn);

            CreateModalButton(r, "ComicSkipBtn", new Vector2(-355f, -304f), new Vector2(156f, 36f), new Color(0.26f, 0.34f, 0.46f, 0.92f), out Text skipLbl, FinishComicStoryboard);
            skipLbl.text = "跳过分镜 ⏭";
        }

        public void PlayOpeningComicStoryboard(Action onDone) => PlayChapterComicStoryboard(1, onDone);

        public void PlayChapterComicStoryboard(int sector, Action onDone)
        {
            _root.SetAsLastSibling();
            _activeComicPanels = CampaignCatalog.GetChapterComicPanels(sector);
            if (_activeComicPanels == null || _activeComicPanels.Length == 0) { onDone?.Invoke(); return; }
            _onComicDone = onDone;
            _comicIndex = 0;

            for (int i = 0; i < _activeComicPanels.Length; i++)
            {
                string path = _activeComicPanels[i].ResourcePath;
                if (!string.IsNullOrEmpty(path) && !_comicSpriteCache.ContainsKey(path))
                {
                    var tex = Resources.Load<Texture2D>(path);
                    if (tex != null)
                    {
                        tex.filterMode = FilterMode.Point;
                        _comicSpriteCache[path] = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                    }
                }
            }
            _comicRoot.SetActive(true);
            ShowComicPanel(0);
        }

        private void ShowComicPanel(int idx)
        {
            _comicIndex = idx;
            _comicPanelTimer = 0f;
            if (_activeComicPanels == null || idx >= _activeComicPanels.Length) return;
            var panel = _activeComicPanels[idx];
            if (_comicPanelImg != null && _comicSpriteCache.TryGetValue(panel.ResourcePath, out var sp) && sp != null)
            {
                _comicPanelImg.sprite = sp;
                _comicPanelImg.color = Color.white;
                _comicPanelImg.rectTransform.localScale = Vector3.one;
            }
            if (_comicCaptionTxt != null)
                _comicCaptionTxt.text = panel.Caption;
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
        }

        private void AdvanceComicPanel()
        {
            if (_activeComicPanels != null && _comicIndex + 1 < _activeComicPanels.Length)
                ShowComicPanel(_comicIndex + 1);
            else
                FinishComicStoryboard();
        }

        private void FinishComicStoryboard()
        {
            if (_comicRoot != null) _comicRoot.SetActive(false);
            var cb = _onComicDone;
            _onComicDone = null;
            cb?.Invoke();
        }

        // =========================================================================
        // 5. PROGRESSIVE NPC GUIDE (老船长巴尼) ARMORED MECHANICAL DIALOGUE CONSOLE
        // =========================================================================
        private void BuildNpcGuideOverlay()
        {
            // Transparent full-screen raycast catcher so clicking the dialogue doesn't waste a PULSE behind it
            _npcRoot = new GameObject("NpcGuideRoot", typeof(RectTransform), typeof(Image));
            _npcRoot.layer = 5;
            var r = _npcRoot.GetComponent<RectTransform>();
            r.SetParent(_root, false);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
            _npcBackdropImg = _npcRoot.GetComponent<Image>();
            _npcBackdropImg.color = new Color(0.020f, 0.031f, 0.051f, 0.45f);

            // Bottom-center armored mechanical dialogue console (680x225, matching 780x258 Art/ui_dialogue_console.png)
            var box = new GameObject("NpcDialogueBox", typeof(RectTransform));
            box.layer = 5;
            var br = box.GetComponent<RectTransform>();
            _npcBoxRect = br;
            br.SetParent(r, false);
            br.anchorMin = new Vector2(0.5f, 0f);
            br.anchorMax = new Vector2(0.5f, 0f);
            br.pivot = new Vector2(0.5f, 0.5f);
            br.anchoredPosition = new Vector2(110f, 128f);
            br.sizeDelta = new Vector2(680f, 225f);

            // LAYER 1 (BEHIND BEZEL): Left recessed CRT monitor viewport aligned to exact cutout (47..212, 46..210 in 780x258 -> 38,-37, 151x150 in 680x225)
            var maskGo = new GameObject("NpcCrtViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            maskGo.layer = 5;
            var mr = maskGo.GetComponent<RectTransform>();
            mr.SetParent(br, false);
            mr.anchorMin = new Vector2(0f, 1f);
            mr.anchorMax = new Vector2(0f, 1f);
            mr.pivot = new Vector2(0f, 1f);
            mr.anchoredPosition = new Vector2(38f, -37f);
            mr.sizeDelta = new Vector2(151f, 150f);
            var mBg = maskGo.GetComponent<Image>();
            mBg.sprite = PixelAssetFactory.PixelSquareSprite;
            mBg.color = new Color(0.043f, 0.071f, 0.102f, 1f);
            mBg.raycastTarget = false;

            // Old Captain Barnaby portrait sitting INSIDE the CRT monitor
            var pGo = new GameObject("CaptainPortrait", typeof(RectTransform), typeof(Image));
            pGo.layer = 5;
            var pr = pGo.GetComponent<RectTransform>();
            pr.SetParent(mr, false);
            pr.anchorMin = new Vector2(0.5f, 0.5f);
            pr.anchorMax = new Vector2(0.5f, 0.5f);
            pr.pivot = new Vector2(0.5f, 0.5f);
            pr.anchoredPosition = Vector2.zero;
            pr.sizeDelta = new Vector2(146f, 146f);
            _npcPortraitImg = pGo.GetComponent<Image>();
            _npcPortraitImg.preserveAspect = true;
            _npcPortraitImg.raycastTarget = false;

            // Curved CRT glass reflection overlay inside Captain's monitor
            var glassGo = new GameObject("NpcCrtGlass", typeof(RectTransform), typeof(Image));
            glassGo.layer = 5;
            var gr = glassGo.GetComponent<RectTransform>();
            gr.SetParent(mr, false);
            gr.anchorMin = Vector2.zero;
            gr.anchorMax = Vector2.one;
            gr.offsetMin = Vector2.zero;
            gr.offsetMax = Vector2.zero;
            var gImg = glassGo.GetComponent<Image>();
            var gTex = Resources.Load<Texture2D>("Art/ui_crt_glass_fx");
            if (gTex != null)
            {
                gTex.filterMode = FilterMode.Point;
                gImg.sprite = Sprite.Create(gTex, new Rect(0, 0, gTex.width, gTex.height), new Vector2(0.5f, 0.5f), 100f);
                gImg.color = new Color(1f, 1f, 1f, 0.72f);
            }
            else gImg.color = Color.clear;
            gImg.raycastTarget = false;

            // Sweeping CRT phosphor scan-beam inside Captain's monitor
            var scanGo = new GameObject("NpcCrtScanBeam", typeof(RectTransform), typeof(Image));
            scanGo.layer = 5;
            _npcScanBeamRect = scanGo.GetComponent<RectTransform>();
            _npcScanBeamRect.SetParent(mr, false);
            _npcScanBeamRect.anchorMin = new Vector2(0f, 1f);
            _npcScanBeamRect.anchorMax = new Vector2(1f, 1f);
            _npcScanBeamRect.pivot = new Vector2(0.5f, 0.5f);
            _npcScanBeamRect.sizeDelta = new Vector2(0f, 36f);
            var sImg = scanGo.GetComponent<Image>();
            _modalScanBeamImg = sImg;
            var bTex = Resources.Load<Texture2D>("Art/ui_crt_scanbeam");
            if (bTex != null)
            {
                bTex.filterMode = FilterMode.Point;
                sImg.sprite = Sprite.Create(bTex, new Rect(0, 0, bTex.width, bTex.height), new Vector2(0.5f, 0.5f), 100f);
                sImg.color = new Color(0.35f, 0.96f, 1.00f, 0.34f);
            }
            else sImg.color = Color.clear;
            sImg.raycastTarget = false;

            // LAYER 2 (ON TOP OF VIEWPORT): Generated armored gunmetal dialogue console frame (Art/ui_dialogue_console.png)
            var frameGo = new GameObject("DialogueConsoleBezel", typeof(RectTransform), typeof(Image));
            frameGo.layer = 5;
            var fr = frameGo.GetComponent<RectTransform>();
            fr.SetParent(br, false);
            fr.anchorMin = Vector2.zero;
            fr.anchorMax = Vector2.one;
            fr.offsetMin = Vector2.zero;
            fr.offsetMax = Vector2.zero;
            var fImg = frameGo.GetComponent<Image>();
            var consoleTex = Resources.Load<Texture2D>("Art/ui_dialogue_console");
            if (consoleTex != null)
            {
                consoleTex.filterMode = FilterMode.Point;
                fImg.sprite = Sprite.Create(consoleTex, new Rect(0, 0, consoleTex.width, consoleTex.height), new Vector2(0.5f, 0.5f), 100f);
                fImg.type = Image.Type.Simple;
                fImg.color = Color.white;
            }
            else
            {
                fImg.sprite = PixelAssetFactory.Panel9SliceSprite;
                fImg.type = Image.Type.Sliced;
                fImg.color = new Color(0.16f, 0.24f, 0.36f, 0.96f);
            }
            fImg.raycastTarget = false;

            // LAYER 3 (RIGHT TERMINAL SCREEN): Badge + Body text + Preview Icon + Mechanical Button
            _npcBadgeTxt = CreateText(br, "NpcBadge", "", 13, new Vector2(46f, 48f), new Vector2(272f, 24f), new Color(1.00f, 0.80f, 0.24f, 1f), TextAnchor.MiddleLeft);
            _npcBadgeTxt.fontStyle = FontStyle.Bold;

            _npcBodyTxt = CreateText(br, "NpcBody", "", 12, new Vector2(46f, -10f), new Vector2(272f, 86f), Color.white, TextAnchor.MiddleLeft);
            _npcBodyTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            _npcBodyTxt.lineSpacing = 1.28f;

            var icGo = new GameObject("NewItemIcon", typeof(RectTransform), typeof(Image));
            icGo.layer = 5;
            var icr = icGo.GetComponent<RectTransform>();
            icr.SetParent(br, false);
            icr.anchoredPosition = new Vector2(242f, 26f);
            icr.sizeDelta = new Vector2(52f, 52f);
            _npcItemIconImg = icGo.GetComponent<Image>();
            _npcItemIconImg.raycastTarget = false;

            CreateModalButton(br, "NpcNextBtn", new Vector2(236f, -44f), new Vector2(136f, 36f), new Color(0.18f, 0.80f, 0.98f, 1f), out _npcNextBtnLabel, AdvanceNpcStep);
        }

        public void ShowNpcGuideBriefing(NpcGuideStep[] steps, Action onDone)
        {
            if (steps == null || steps.Length == 0) { onDone?.Invoke(); return; }
            _root.SetAsLastSibling();
            _novaFrames = LoadBossFrames("Art/npc_captain_");
            _npcSteps = steps;
            _npcStepIdx = 0;
            _onNpcDone = onDone;
            _npcRoot.SetActive(true);
            if (_npcOpenCo != null) StopCoroutine(_npcOpenCo);
            _npcOpenCo = UiMotionFX.PlayCrtModalOpen(this, _npcBackdropImg, _npcBoxRect, 0.45f);
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayStringPluck();
            RenderNpcStep();
        }

        private void RenderNpcStep()
        {
            if (_npcSteps == null || _npcStepIdx >= _npcSteps.Length) return;
            var s = _npcSteps[_npcStepIdx];
            _npcBadgeTxt.text = $"★ {s.Badge}  ({_npcStepIdx + 1}/{_npcSteps.Length})";
            _npcBadgeTxt.color = new Color(1.00f, 0.80f, 0.24f, 1f);
            _npcBodyTxt.text = s.Text;
            _npcNextBtnLabel.text = _npcStepIdx >= _npcSteps.Length - 1 ? "走你，开炸！ ▶" : "接着唠 ▶";
            if (_npcItemIconImg != null)
                _npcItemIconImg.sprite = ResolveGuideIcon(s.IconKey);
        }

        private void AdvanceNpcStep()
        {
            if (_npcSteps != null && _npcStepIdx + 1 < _npcSteps.Length)
            {
                _npcStepIdx++;
                RenderNpcStep();
            }
            else
            {
                if (_npcRoot != null) _npcRoot.SetActive(false);
                var cb = _onNpcDone;
                _onNpcDone = null;
                cb?.Invoke();
            }
        }

        private static Sprite ResolveGuideIcon(string key)
        {
            switch (key)
            {
                case "normal":      return PixelAssetFactory.NormalNodeSprite;
                case "prism":       return PixelAssetFactory.PrismNodeSprite;
                case "amp":         return PixelAssetFactory.AmplifierNodeSprite;
                case "singularity": return PixelAssetFactory.SingularityRingSprite;
                case "beacon":      return PixelAssetFactory.SingularityCoreSprite;
                case "aegis":       return PixelAssetFactory.AegisCoreSprite;
                case "vault":       return PixelAssetFactory.HarmonicVaultCoreSprite;
                case "schrodinger": return PixelAssetFactory.HarmonicVaultRingSprite;
                case "nullifier":   return PixelAssetFactory.NullifierHazardSprite;
                case "chip":        return PixelAssetFactory.GetModIconSprite("superconduct_weave");
                case "boss":        return PixelAssetFactory.AegisShieldSprite;
                default:            return PixelAssetFactory.NormalNodeSprite;
            }
        }

        // =========================================================================
        // 3. CENTER MODAL (WAGER / POST-BOSS 2-CHOICE / BAD END / STAGE RETRY)
        // =========================================================================
        private void BuildCenterModal()
        {
            // Keep Left Armored Tactical Console (0..258px) bright & visible; dim only the Right 80% playfield!
            _modalRoot = new GameObject("CampaignModalRoot", typeof(RectTransform), typeof(Image));
            _modalRoot.layer = 5;
            var r = _modalRoot.GetComponent<RectTransform>();
            r.SetParent(_root, false);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(258f, 0f);
            r.offsetMax = Vector2.zero;
            _modalBackdrop = _modalRoot.GetComponent<Image>();
            _modalBackdrop.color = UiMotionFX.BackdropColor;

            // 700x433 Armored Mechanical Tactical Comms Modal Console (centered cleanly inside the Right 80% playfield!)
            var card = new GameObject("ModalCard", typeof(RectTransform));
            card.layer = 5;
            var cr = card.GetComponent<RectTransform>();
            _modalCardRect = cr;
            cr.SetParent(r, false);
            cr.anchoredPosition = Vector2.zero;
            cr.sizeDelta = new Vector2(700f, 433f);

            // LAYER 1 (BEHIND BEZEL): Upper-left recessed CRT monitor aligned to exact cutout (63..241, 63..239) with 3px bleed
            var maskGo = new GameObject("ModalCrtViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            maskGo.layer = 5;
            var mr = maskGo.GetComponent<RectTransform>();
            mr.SetParent(cr, false);
            mr.anchorMin = new Vector2(0f, 1f);
            mr.anchorMax = new Vector2(0f, 1f);
            mr.pivot = new Vector2(0f, 1f);
            mr.anchoredPosition = new Vector2(60f, -60f);
            mr.sizeDelta = new Vector2(185f, 183f);
            var mBg = maskGo.GetComponent<Image>();
            mBg.sprite = PixelAssetFactory.PixelSquareSprite;
            mBg.color = new Color(0.043f, 0.071f, 0.102f, 1f);
            mBg.raycastTarget = false;

            var mpGo = new GameObject("ModalPortrait", typeof(RectTransform), typeof(Image));
            mpGo.layer = 5;
            var mpr = mpGo.GetComponent<RectTransform>();
            mpr.SetParent(mr, false);
            mpr.anchorMin = new Vector2(0.5f, 0.5f);
            mpr.anchorMax = new Vector2(0.5f, 0.5f);
            mpr.pivot = new Vector2(0.5f, 0.5f);
            mpr.anchoredPosition = Vector2.zero;
            mpr.sizeDelta = new Vector2(180f, 180f);
            _modalPortrait = mpGo.GetComponent<Image>();
            _modalPortrait.preserveAspect = true;
            _modalPortrait.raycastTarget = false;

            // Curved CRT glass reflection overlay
            var glassGo = new GameObject("ModalCrtGlass", typeof(RectTransform), typeof(Image));
            glassGo.layer = 5;
            var gr = glassGo.GetComponent<RectTransform>();
            gr.SetParent(mr, false);
            gr.anchorMin = Vector2.zero;
            gr.anchorMax = Vector2.one;
            gr.offsetMin = Vector2.zero;
            gr.offsetMax = Vector2.zero;
            var gImg = glassGo.GetComponent<Image>();
            var gTex = Resources.Load<Texture2D>("Art/ui_crt_glass_fx");
            if (gTex != null)
            {
                gTex.filterMode = FilterMode.Point;
                gImg.sprite = Sprite.Create(gTex, new Rect(0, 0, gTex.width, gTex.height), new Vector2(0.5f, 0.5f), 100f);
                gImg.color = new Color(1f, 1f, 1f, 0.72f);
            }
            else gImg.color = Color.clear;
            gImg.raycastTarget = false;

            // Sweeping CRT phosphor scan-beam inside modal monitor
            var scanGo = new GameObject("ModalCrtScanBeam", typeof(RectTransform), typeof(Image));
            scanGo.layer = 5;
            _modalScanBeamRect = scanGo.GetComponent<RectTransform>();
            _modalScanBeamRect.SetParent(mr, false);
            _modalScanBeamRect.anchorMin = new Vector2(0f, 1f);
            _modalScanBeamRect.anchorMax = new Vector2(1f, 1f);
            _modalScanBeamRect.pivot = new Vector2(0.5f, 0.5f);
            _modalScanBeamRect.sizeDelta = new Vector2(0f, 40f);
            var sImg = scanGo.GetComponent<Image>();
            _modalScanBeamImg = sImg;
            var bTex = Resources.Load<Texture2D>("Art/ui_crt_scanbeam");
            if (bTex != null)
            {
                bTex.filterMode = FilterMode.Point;
                sImg.sprite = Sprite.Create(bTex, new Rect(0, 0, bTex.width, bTex.height), new Vector2(0.5f, 0.5f), 100f);
                sImg.color = new Color(0.35f, 0.96f, 1.00f, 0.36f);
            }
            else sImg.color = Color.clear;
            sImg.raycastTarget = false;

            // LAYER 2 (ON TOP OF VIEWPORT): Generated armored gunmetal modal console frame (Art/ui_modal_console.png)
            var frameGo = new GameObject("ModalConsoleBezel", typeof(RectTransform), typeof(Image));
            frameGo.layer = 5;
            var fr = frameGo.GetComponent<RectTransform>();
            fr.SetParent(cr, false);
            fr.anchorMin = Vector2.zero;
            fr.anchorMax = Vector2.one;
            fr.offsetMin = Vector2.zero;
            fr.offsetMax = Vector2.zero;
            var cImg = frameGo.GetComponent<Image>();
            var modalTex = Resources.Load<Texture2D>("Art/ui_modal_console");
            if (modalTex != null)
            {
                modalTex.filterMode = FilterMode.Point;
                cImg.sprite = Sprite.Create(modalTex, new Rect(0, 0, modalTex.width, modalTex.height), new Vector2(0.5f, 0.5f), 100f);
                cImg.type = Image.Type.Simple;
                cImg.color = Color.white;
            }
            else
            {
                cImg.sprite = PixelAssetFactory.Panel9SliceSprite;
                cImg.type = Image.Type.Sliced;
                cImg.color = new Color(0.16f, 0.24f, 0.36f, 0.98f);
            }
            cImg.raycastTarget = false;

            // LAYER 3 (UPPER-RIGHT TERMINAL & LOWER COMMAND BAY)
            _modalHeader = CreateText(cr, "Header", "", 16, new Vector2(128f, 114f), new Vector2(312f, 32f), new Color(1f, 0.82f, 0.28f, 1f), TextAnchor.MiddleLeft);
            _modalHeader.fontStyle = FontStyle.Bold;

            _modalBody = CreateText(cr, "Body", "", 13, new Vector2(128f, 40f), new Vector2(312f, 108f), Color.white, TextAnchor.MiddleLeft);
            _modalBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            _modalBody.lineSpacing = 1.32f;

            _modalBtnA = CreateModalButton(cr, "BtnA", new Vector2(0f, -98f), new Vector2(548f, 40f), new Color(0.16f, 0.72f, 0.94f, 1f), out _modalBtnALabel, () => _onBtnA?.Invoke());
            _modalBtnB = CreateModalButton(cr, "BtnB", new Vector2(0f, -152f), new Vector2(548f, 40f), new Color(0.45f, 0.22f, 0.36f, 1f), out _modalBtnBLabel, () => _onBtnB?.Invoke());
        }

        public void ShowBossWagerPopup(BossDossier dossier, Action onAcceptWager, Action onPlaySafe)
        {
            _modalFrames = LoadBossFrames(dossier.ResourcePrefix);
            _modalPortrait.gameObject.SetActive(true);
            if (_modalScanBeamImg != null) _modalScanBeamImg.color = new Color(0.35f, 0.96f, 1.00f, 0.36f);
            _modalHeader.text = $"【{dossier.Name}】战前通讯 · 频率赌约";
            _modalHeader.color = dossier.AccentColor;
            _modalBody.text = dossier.WagerPrompt;
            _modalBtnALabel.text = "▶ 接受挑衅（禁用右键信标 · 胜出额外 +12$）";
            _modalBtnBLabel.text = "稳妥迎战（正常启用全部装备）";
            _modalBtnB.gameObject.SetActive(true);
            _onBtnA = () => { _modalRoot.SetActive(false); onAcceptWager?.Invoke(); };
            _onBtnB = () => { _modalRoot.SetActive(false); onPlaySafe?.Invoke(); };
            OpenModalWithCrtAnim();
        }

        private void OpenModalWithCrtAnim()
        {
            if (_modalRoot == null) return;
            _modalRoot.SetActive(true);
            if (_modalOpenCo != null) StopCoroutine(_modalOpenCo);
            _modalOpenCo = UiMotionFX.PlayCrtModalOpen(this, _modalBackdrop, _modalCardRect, 0.80f);
        }

        public void ShowPostBossChoiceModal(BossDossier dossier, Action onRecruited)
        {
            _modalFrames = LoadBossFrames(dossier.ResourcePrefix);
            _modalPortrait.gameObject.SetActive(true);
            if (_modalScanBeamImg != null) _modalScanBeamImg.color = new Color(0.35f, 0.96f, 1.00f, 0.36f);
            _modalHeader.text = $"【{dossier.Name}】护盾击破 · 战后频率调谐";
            _modalHeader.color = new Color(1f, 0.84f, 0.30f, 1f);
            _modalBody.text = dossier.PostPrompt;
            _modalBtnALabel.text = $"[选项 A] {dossier.ChoiceAText}";
            _modalBtnBLabel.text = $"[选项 B] {dossier.ChoiceBText}";
            _modalBtnB.gameObject.SetActive(true);

            _onBtnA = () =>
            {
                // Success -> Recruit confirmation screen
                _modalHeader.text = $"★ 频率共鸣成功 · {dossier.Name} 已入驻观测台！";
                _modalHeader.color = new Color(0.32f, 1f, 0.72f, 1f);
                _modalBody.text = $"{dossier.ChoiceASuccess}\n\n<color=#FFD966>解锁奖励：{dossier.ChoiceARecruitReward}</color>";
                _modalBody.supportRichText = true;
                _modalBtnALabel.text = "▶ 继续航程";
                _modalBtnB.gameObject.SetActive(false);
                _onBtnA = () => { _modalRoot.SetActive(false); onRecruited?.Invoke(); };
            };

            _onBtnB = () =>
            {
                // Comic Bad End -> instant zero-penalty return to choice!
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayRoundLose();
                _modalHeader.text = $"⚠ {dossier.BadEndTitle}";
                _modalHeader.color = new Color(1f, 0.30f, 0.38f, 1f);
                _modalBody.text = dossier.BadEndDesc;
                _modalBtnALabel.text = "↺ 零惩罚回溯时间线 · 重新调频";
                _modalBtnB.gameObject.SetActive(false);
                _onBtnA = () => ShowPostBossChoiceModal(dossier, onRecruited);
            };

            OpenModalWithCrtAnim();
        }

        public void ShowStageRetryModal(CampaignLevelDef level, Action onRetry, Action onMap)
        {
            _modalFrames = null;
            if (_defeatSignalSprite == null)
            {
                var tex = Resources.Load<Texture2D>("Art/ui_defeat_signal");
                if (tex != null)
                {
                    tex.filterMode = FilterMode.Point;
                    _defeatSignalSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                }
            }
            if (_defeatSignalSprite != null)
            {
                _modalPortrait.sprite = _defeatSignalSprite;
                _modalPortrait.gameObject.SetActive(true);
            }
            else
            {
                _modalPortrait.gameObject.SetActive(false);
            }
            if (_modalScanBeamImg != null) _modalScanBeamImg.color = new Color(1.00f, 0.26f, 0.38f, 0.48f);

            _modalHeader.text = $"{level.Code} {level.Title} · 脉冲能源耗尽";
            _modalHeader.color = new Color(1f, 0.48f, 0.32f, 1f);
            _modalBody.text = level.IsMinigame
                ? "未能一次清空多米诺阵列！调整入射点再试一次，零惩罚无限重开！"
                : "本关目标尚未清空，点击立即重开或返回星域地图调整策略。";
            _modalBtnALabel.text = "↺ 立即重试本关";
            _modalBtnBLabel.text = "返回星域战役地图";
            _modalBtnB.gameObject.SetActive(true);
            _onBtnA = () => { _modalRoot.SetActive(false); onRetry?.Invoke(); };
            _onBtnB = () => { _modalRoot.SetActive(false); onMap?.Invoke(); };
            OpenModalWithCrtAnim();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float now = Time.unscaledTime;
            if (_statePunchTimer > 0f) _statePunchTimer = Mathf.Max(0f, _statePunchTimer - dt);

            if (_commsBox != null && _commsBox.activeSelf)
            {
                if (_activeFrames != null && _activeFrames.Length > 0 && _portraitImg != null)
                {
                    // 0.14s signal-interference Glitch before locking onto new expression sprite
                    bool inSwitchGlitch = _switchGlitchTimer > 0f;
                    if (inSwitchGlitch)
                    {
                        _switchGlitchTimer = Mathf.Max(0f, _switchGlitchTimer - dt);
                        if (_switchGlitchTimer <= 0f) _displayedState = _portraitState;
                    }
                    else
                    {
                        _displayedState = _portraitState;
                    }

                    // Hold ONE steady crisp portrait per state (zero twitchy frame looping!)
                    int targetIdx = _displayedState switch
                    {
                        BossPortraitState.AlertTense  => 2,
                        BossPortraitState.LockSmug    => 4,
                        BossPortraitState.BrokenBlush => 6,
                        _                             => 0
                    };
                    _portraitImg.sprite = _activeFrames[Mathf.Clamp(targetIdx, 0, _activeFrames.Length - 1)];

                    bool isTyping = !string.IsNullOrEmpty(_fullBarkText) && _typewriterChars < _fullBarkText.Length;

                    // Crisp CRT monitor motion:
                    // - 0.14s switch glitch: ±4px horizontal tear jitter
                    // - BrokenBlush: dramatic panic shake
                    // - Typing: 12Hz ±2px talking bounce
                    // - Idle steady: subtle 0.3Hz ±1.2px breathing float
                    float punch = _statePunchTimer / 0.45f;
                    float jx = 0f, jy = 0f, scale = 1f;
                    if (inSwitchGlitch)
                    {
                        jx = Mathf.Sin(now * 160f) * 4.0f;
                        jy = Mathf.Cos(now * 110f) * 1.5f;
                        scale = 1.03f;
                    }
                    else if (_portraitState == BossPortraitState.BrokenBlush)
                    {
                        jx = Mathf.Sin(now * 56f) * (4.2f + punch * 4.5f);
                        jy = Mathf.Cos(now * 44f) * (2.2f + punch * 2.0f);
                        scale = 1.06f + punch * 0.10f;
                    }
                    else if (_portraitState == BossPortraitState.AlertTense)
                    {
                        jx = Mathf.Sin(now * 42f) * (punch * 4.0f);
                        jy = isTyping ? Mathf.Sin(now * 12f * Mathf.PI * 2f) * 2.0f : Mathf.Sin(now * 0.3f * Mathf.PI * 2f) * 1.2f;
                        scale = 1.02f + punch * 0.08f;
                    }
                    else
                    {
                        jy = isTyping ? Mathf.Sin(now * 12f * Mathf.PI * 2f) * 2.0f : Mathf.Sin(now * 0.3f * Mathf.PI * 2f) * 1.2f;
                        scale = 1f + punch * 0.06f;
                    }

                    _portraitImg.rectTransform.anchoredPosition = new Vector2(jx, jy);
                    _portraitImg.rectTransform.localScale = new Vector3(scale, scale, 1f);
                    _portraitImg.rectTransform.localRotation = Quaternion.identity;

                    // LOCK_SMUG housing enhancement: pulsing electric magenta bezel + single crisp recoil shake
                    if (_commsFrame != null)
                    {
                        if (_portraitState == BossPortraitState.LockSmug)
                        {
                            float pulse = 0.36f + 0.24f * Mathf.Sin(now * 6.5f);
                            _commsFrame.color = Color.Lerp(Color.white, new Color(1.00f, 0.22f, 0.72f, 1f), pulse);
                        }
                        else if (_portraitState == BossPortraitState.BrokenBlush)
                        {
                            float pulse = 0.22f + 0.18f * Mathf.Sin(now * 10f);
                            _commsFrame.color = Color.Lerp(Color.white, new Color(1.00f, 0.32f, 0.45f, 1f), pulse);
                        }
                        else
                        {
                            _commsFrame.color = Color.white;
                        }
                    }

                    var boxRect = _commsBox.GetComponent<RectTransform>();
                    if (boxRect != null)
                    {
                        if (_lockShakeTimer > 0f)
                        {
                            _lockShakeTimer = Mathf.Max(0f, _lockShakeTimer - dt);
                            float sp = _lockShakeTimer / 0.18f;
                            boxRect.anchoredPosition = _commsBasePos + new Vector2(Mathf.Sin(now * 95f) * 4.5f * sp, Mathf.Cos(now * 75f) * 2.5f * sp);
                        }
                        else
                        {
                            boxRect.anchoredPosition = _commsBasePos;
                        }
                    }

                    // Animated generated pixel-art CRT scan-beam sweep + 2-bar white Glitch flash during state switch
                    if (_crtScanBeamRect != null && _crtScanBeamImg != null && _crtScanBeamImg.sprite != null)
                    {
                        if (inSwitchGlitch)
                        {
                            _crtScanBeamRect.anchoredPosition = new Vector2(0f, -24f + Mathf.Sin(now * 130f) * 12f);
                            _crtScanBeamImg.color = new Color(1f, 1f, 1f, 0.85f);
                        }
                        else
                        {
                            float scanSpeed = _portraitState switch
                            {
                                BossPortraitState.BrokenBlush => 120f,
                                BossPortraitState.AlertTense  => 68f,
                                BossPortraitState.LockSmug    => 46f,
                                _                             => 36f
                            };
                            _crtScanY = (_crtScanY + dt * scanSpeed) % 144f;
                            _crtScanBeamRect.anchoredPosition = new Vector2(0f, 18f - _crtScanY);

                            Color beamCol = _portraitState switch
                            {
                                BossPortraitState.BrokenBlush => new Color(1.00f, 0.24f, 0.46f, 0.65f),
                                BossPortraitState.AlertTense  => new Color(1.00f, 0.70f, 0.22f, 0.48f),
                                BossPortraitState.LockSmug    => new Color(0.95f, 0.26f, 0.82f, 0.56f),
                                _                             => new Color(0.35f, 0.96f, 1.00f, 0.36f)
                            };
                            _crtScanBeamImg.color = beamCol;
                        }
                    }

                    // Secondary horizontal CRT signal-interference glitch band (2nd white scanline flash during switch glitch!)
                    if (_crtGlitchBandRect != null && _crtGlitchBandImg != null && _crtGlitchBandImg.sprite != null)
                    {
                        if (inSwitchGlitch)
                        {
                            _crtGlitchBandRect.anchoredPosition = new Vector2(0f, -72f + Mathf.Cos(now * 140f) * 14f);
                            _crtGlitchBandImg.color = new Color(1f, 1f, 1f, 0.82f);
                        }
                        else if (_statePunchTimer > 0f || _portraitState == BossPortraitState.BrokenBlush)
                        {
                            float gy = -((now * 310f) % 96f);
                            _crtGlitchBandRect.anchoredPosition = new Vector2(Mathf.Sin(now * 90f) * 8f, gy);
                            bool on = Mathf.Sin(now * 48f) > -0.15f;
                            _crtGlitchBandImg.color = on ? new Color(1f, 0.35f, 0.62f, 0.55f) : Color.clear;
                        }
                        else
                        {
                            if (_crtGlitchTimer > 0f)
                            {
                                _crtGlitchTimer -= dt;
                                _crtGlitchBandImg.color = new Color(0.60f, 0.98f, 1.00f, 0.38f);
                            }
                            else
                            {
                                _crtGlitchBandImg.color = Color.clear;
                                _crtGlitchCooldown -= dt;
                                if (_crtGlitchCooldown <= 0f)
                                {
                                    _crtGlitchTimer = 0.075f;
                                    _crtGlitchCooldown = _portraitState == BossPortraitState.IdleArrogant
                                        ? UnityEngine.Random.Range(1.8f, 3.2f)
                                        : UnityEngine.Random.Range(0.55f, 1.25f);
                                    _crtGlitchBandRect.anchoredPosition = new Vector2(UnityEngine.Random.Range(-6f, 6f), -UnityEngine.Random.Range(8f, 90f));
                                }
                            }
                        }
                    }

                    // Subtle powered-on CRT glass phosphor breathing
                    if (_crtGlassImg != null && _crtGlassImg.sprite != null)
                    {
                        float glassA = 0.68f + 0.09f * Mathf.Sin(now * 2.4f);
                        _crtGlassImg.color = new Color(1f, 1f, 1f, glassA);
                    }

                    if (_comicFxBadge != null && !string.IsNullOrEmpty(_comicFxBadge.text))
                    {
                        float bs = 1f + punch * 0.35f + Mathf.Abs(Mathf.Sin(now * 8f)) * 0.15f;
                        _comicFxBadge.rectTransform.localScale = new Vector3(bs, bs, 1f);
                    }
                }

                // Crisp typewriter reveal for the floating bark bubble
                if (_bossBarkTxt != null && !string.IsNullOrEmpty(_fullBarkText) && _typewriterChars < _fullBarkText.Length)
                {
                    _typewriterTimer += dt;
                    if (_typewriterTimer >= 0.032f)
                    {
                        _typewriterTimer = 0f;
                        _typewriterChars++;
                        _bossBarkTxt.text = _fullBarkText.Substring(0, _typewriterChars);
                    }
                }

                if (_sensorStatusTxt != null && CampaignManager.Instance != null)
                {
                    if (CampaignManager.Instance.IsFrequencyLocked)
                    {
                        _sensorStatusTxt.text = "⚠ 锁死 · 拆 2 浮标";
                        _sensorStatusTxt.color = new Color(0.95f, 0.42f, 1f, 1f);
                    }
                    else
                    {
                        int rem = CampaignManager.Instance.FrequencySensorsRemaining;
                        _sensorStatusTxt.text = $"{new string('◆', rem)}{new string('◇', Mathf.Max(0, CampaignManager.MaxFrequencySensors - rem))}";
                        _sensorStatusTxt.color = rem <= 2 ? new Color(1f, 0.36f, 0.32f, 1f) : new Color(1f, 0.84f, 0.30f, 1f);
                    }
                }
            }

            if (_modalRoot != null && _modalRoot.activeSelf)
            {
                if (_modalFrames != null && _modalFrames.Length > 0 && _modalPortrait != null)
                    _modalPortrait.sprite = _modalFrames[0];
                if (_modalScanBeamRect != null)
                {
                    _modalScanY = (_modalScanY + dt * 46f) % 225f;
                    _modalScanBeamRect.anchoredPosition = new Vector2(0f, 20f - _modalScanY);
                }
            }

            // Animate 4-panel opening comic Ken Burns subtle zoom
            if (_comicRoot != null && _comicRoot.activeSelf && _comicPanelImg != null)
            {
                _comicPanelTimer += dt;
                float s = 1.0f + Mathf.Min(0.08f, _comicPanelTimer * 0.018f);
                _comicPanelImg.rectTransform.localScale = new Vector3(s, s, 1f);
            }

            // Old Captain Barnaby inside the recessed CRT monitor: steady keyframe + subtle bounce + sweeping CRT scan-beam!
            if (_npcRoot != null && _npcRoot.activeSelf && _novaFrames != null && _novaFrames.Length > 0 && _npcPortraitImg != null)
            {
                int cIdx = (_npcStepIdx % 2 == 0) ? 0 : Mathf.Min(2, _novaFrames.Length - 1);
                _npcPortraitImg.sprite = _novaFrames[cIdx];
                float bob = Mathf.Sin(now * 5.2f) * 2.5f;
                float tilt = Mathf.Sin(now * 3.4f) * 2.5f;
                _npcPortraitImg.rectTransform.anchoredPosition = new Vector2(0f, bob);
                _npcPortraitImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, tilt);
                _npcPortraitImg.rectTransform.localScale = Vector3.one;

                if (_npcScanBeamRect != null)
                {
                    _npcScanY = (_npcScanY + dt * 42f) % 190f;
                    _npcScanBeamRect.anchoredPosition = new Vector2(0f, 18f - _npcScanY);
                }
            }

            // Live Campaign Objective Banner update
            if (_objectiveBanner != null)
            {
                bool showObj = CampaignManager.Instance != null && CampaignManager.Instance.IsCampaignActive &&
                               GameManager.Instance != null && GameManager.Instance.Phase == GamePhase.Playing;
                if (_objectiveBanner.activeSelf != showObj) _objectiveBanner.SetActive(showObj);
                if (showObj)
                {
                    var lvl = CampaignManager.Instance.CurrentLevel;
                    if (lvl.IsBossLevel && BossReactorController.Instance != null)
                    {
                        if (CampaignManager.Instance.IsFrequencyLocked)
                        {
                            _objectiveMainTxt.text = $"⚠ 【{lvl.Code} {lvl.Title}】 频率锁死！Boss 免疫一切伤害！";
                            _objectiveMainTxt.color = new Color(1f, 0.36f, 0.92f, 1f);
                            _objectiveHintTxt.text = "目标：立即发射波纹摧毁左上角与右下角的 2 颗紫色吸波浮标解除免疫！";
                        }
                        else
                        {
                            int remL = BossReactorController.Instance.RemainingLayers;
                            int totL = BossReactorController.Instance.TotalLayers;
                            _objectiveMainTxt.text = $"【{lvl.Code} {lvl.Title}】 目标：击破 Boss 护盾（剩余 {remL}/{totL} 层）";
                            _objectiveMainTxt.color = new Color(1f, 0.84f, 0.28f, 1f);
                            _objectiveHintTxt.text = "提示：引爆外围节点发射高能激光轰击中央核心（连击/黑洞可回复脉冲）";
                        }
                    }
                    else
                    {
                        int remaining = 0;
                        var nodes = BoardSpawner.ActiveNodes;
                        for (int i = 0; i < nodes.Count; i++)
                        {
                            var n = nodes[i];
                            if (n == null || !n.IsAlive) continue;
                            if (n.Type == NodeType.Nullifier || n.Type == NodeType.VolatileMine ||
                                n.Type == NodeType.EntropyParasite || n.Type == NodeType.GravityBeacon) continue;
                            remaining++;
                        }
                        _objectiveMainTxt.text = $"【{lvl.Code} {lvl.Title}】 目标：清空场上全部目标节点（剩余 {remaining} 颗）";
                        _objectiveMainTxt.color = remaining == 0 ? new Color(0.32f, 1f, 0.65f, 1f) : new Color(1f, 0.86f, 0.30f, 1f);
                        _objectiveHintTxt.text = lvl.Subtitle;
                    }
                }
            }
        }

        private static Button CreateModalButton(RectTransform parent, string name, Vector2 pos, Vector2 sz, Color col, out Text label, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.layer = 5;
            var r = go.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchoredPosition = pos;
            r.sizeDelta = sz;
            var img = go.GetComponent<Image>();
            img.sprite = PixelAssetFactory.Panel9SliceSprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 5f;
            img.color = col;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() =>
            {
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
                onClick?.Invoke();
            });
            label = CreateText(r, "Lbl", "", 13, Vector2.zero, sz - new Vector2(18f, 4f), Color.white, TextAnchor.MiddleCenter);
            UiMotionFX.AttachTacticalButton(btn);
            return btn;
        }

        private static Text CreateText(RectTransform parent, string name, string txt, int size, Vector2 pos, Vector2 sz, Color col, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.layer = 5;
            var r = go.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchoredPosition = pos;
            r.sizeDelta = sz;
            var t = go.GetComponent<Text>();
            PixelAssetFactory.StylePixelText(t, size, col);
            t.alignment = align;
            t.text = txt;
            t.raycastTarget = false;
            return t;
        }
    }
}

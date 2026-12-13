using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// v6.0 5-Sector x 5-Level Outer-Space Campaign Star Map UI (1-1 ~ 5-5):
    /// - 5 Sector tabs with PvZ-style stage cards (Clear / Minigame / Boss)
    /// - Live animated recruited Boss Co-Pilot portrait strip at bottom
    /// </summary>
    public class CampaignSelectUI : MonoBehaviour
    {
        public static CampaignSelectUI Instance { get; private set; }
        public bool IsOpen => _root != null && _root.activeSelf;

        private GameObject _root;
        private Image _backdropImg;
        private RectTransform _panelRect;
        private Coroutine _openCo;
        private Coroutine _staggerCo;
        private int _selectedSector = 1;
        private Image[] _sectorTabImgs;
        private Text _sectorHeaderTxt;

        private struct StageCard
        {
            public GameObject Go;
            public RectTransform Rect;
            public CanvasGroup Group;
            public Image Frame;
            public Color BaseFrameColor;
            public bool IsUnlockedPlayable;
            public Vector2 BasePos;
            public Text CodeTxt;
            public Text TitleTxt;
            public Text SubTxt;
            public Text StatusTxt;
            public Button Btn;
        }
        private readonly StageCard[] _stageCards = new StageCard[5];

        // Recruited Co-Pilot animated portraits at bottom
        private readonly Image[] _copilotImgs = new Image[5];
        private readonly Text[] _copilotLabels = new Text[5];
        private readonly Sprite[][] _copilotFrames = new Sprite[5][];
        private float _animTimer;
        private int _frameIdx;

        public void Build(RectTransform canvasRoot)
        {
            Instance = this;
            PixelAssetFactory.EnsureInitialized();

            _root = new GameObject("CampaignSelectOverlay", typeof(RectTransform), typeof(Image));
            _root.layer = 5;
            var rootRect = _root.GetComponent<RectTransform>();
            rootRect.SetParent(canvasRoot, false);
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;
            _backdropImg = _root.GetComponent<Image>();
            _backdropImg.color = UiMotionFX.BackdropColor;

            var panel = new GameObject("CampaignPanel", typeof(RectTransform), typeof(Image));
            panel.layer = 5;
            var pr = panel.GetComponent<RectTransform>();
            _panelRect = pr;
            pr.SetParent(rootRect, false);
            pr.sizeDelta = new Vector2(980f, 600f);
            var pImg = panel.GetComponent<Image>();
            pImg.sprite = PixelAssetFactory.Panel9SliceSprite;
            pImg.type = Image.Type.Sliced;
            pImg.pixelsPerUnitMultiplier = 3.2f;
            pImg.color = new Color(0.68f, 0.88f, 1f, 0.98f);

            CreateText(pr, "Title", "OUTER SPACE CAMPAIGN  ·  外太空星域战役 (25 关)", 21, new Vector2(0f, 260f), new Vector2(760f, 34f), new Color(1.00f, 0.80f, 0.26f, 1f));

            // 5 Sector Tabs
            _sectorTabImgs = new Image[5];
            for (int s = 0; s < 5; s++)
            {
                int secNum = s + 1;
                var tGo = new GameObject($"SectorTab_{secNum}", typeof(RectTransform), typeof(Image), typeof(Button));
                tGo.layer = 5;
                var tr = tGo.GetComponent<RectTransform>();
                tr.SetParent(pr, false);
                tr.anchoredPosition = new Vector2(-360f + s * 180f, 212f);
                tr.sizeDelta = new Vector2(168f, 32f);
                var img = tGo.GetComponent<Image>();
                img.sprite = PixelAssetFactory.Panel9SliceSprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 5f;
                _sectorTabImgs[s] = img;
                var btn = tGo.GetComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() => SelectSector(secNum));
                UiMotionFX.AttachTacticalButton(btn);
                CreateText(tr, "Lbl", $"第 {secNum} 星域", 13, Vector2.zero, new Vector2(156f, 24f), Color.white);
            }

            _sectorHeaderTxt = CreateText(pr, "SectorHeader", "", 14, new Vector2(0f, 168f), new Vector2(820f, 24f), new Color(0.45f, 0.94f, 1f, 0.95f));

            // 5 Stage Cards in a horizontal row
            for (int i = 0; i < 5; i++)
            {
                int stageSlot = i;
                var cGo = new GameObject($"StageCard_{i}", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button));
                cGo.layer = 5;
                var cr = cGo.GetComponent<RectTransform>();
                cr.SetParent(pr, false);
                Vector2 basePos = new Vector2(-364f + i * 182f, 36f);
                cr.anchoredPosition = basePos;
                cr.sizeDelta = new Vector2(168f, 210f);
                var cg = cGo.GetComponent<CanvasGroup>();
                var cImg = cGo.GetComponent<Image>();
                cImg.sprite = PixelAssetFactory.CardFrame9SliceSprite != null ? PixelAssetFactory.CardFrame9SliceSprite : PixelAssetFactory.Panel9SliceSprite;
                cImg.type = Image.Type.Sliced;
                cImg.pixelsPerUnitMultiplier = 5f;

                var btn = cGo.GetComponent<Button>();
                btn.targetGraphic = cImg;
                btn.onClick.AddListener(() => OnClickStageSlot(stageSlot));
                UiMotionFX.AttachTacticalButton(btn);

                var code = CreateText(cr, "Code", "", 16, new Vector2(0f, 74f), new Vector2(148f, 26f), Color.white);
                code.fontStyle = FontStyle.Bold;
                var title = CreateText(cr, "Title", "", 13, new Vector2(0f, 36f), new Vector2(148f, 36f), new Color(1f, 0.92f, 0.72f, 1f));
                title.horizontalOverflow = HorizontalWrapMode.Wrap;
                var sub = CreateText(cr, "Sub", "", 10, new Vector2(0f, -22f), new Vector2(146f, 64f), new Color(0.84f, 0.92f, 1f, 0.90f));
                sub.horizontalOverflow = HorizontalWrapMode.Wrap;
                sub.lineSpacing = 1.18f;
                var status = CreateText(cr, "Status", "", 11, new Vector2(0f, -78f), new Vector2(148f, 22f), new Color(0.32f, 1f, 0.68f, 1f));

                _stageCards[i] = new StageCard
                {
                    Go = cGo,
                    Rect = cr,
                    Group = cg,
                    Frame = cImg,
                    BasePos = basePos,
                    CodeTxt = code,
                    TitleTxt = title,
                    SubTxt = sub,
                    StatusTxt = status,
                    Btn = btn
                };
            }

            // Bottom Co-Pilot Recruited Boss Gallery (5 animated 64x64 pixel portraits!)
            CreateText(pr, "CopilotHdr", "已收容观测台副驾驶 // RECRUITED CO-PILOTS", 11, new Vector2(0f, -92f), new Vector2(760f, 18f), new Color(0.55f, 0.85f, 0.98f, 0.85f));
            CampaignBossId[] bossOrder = { CampaignBossId.Carina, CampaignBossId.Mira, CampaignBossId.Vivian, CampaignBossId.Twins, CampaignBossId.Chronos };
            for (int b = 0; b < 5; b++)
            {
                var d = CampaignCatalog.GetBossDossier(bossOrder[b]);
                _copilotFrames[b] = LoadFrames(d.ResourcePrefix);

                var box = new GameObject($"Copilot_{b}", typeof(RectTransform), typeof(Image));
                box.layer = 5;
                var br = box.GetComponent<RectTransform>();
                br.SetParent(pr, false);
                br.anchoredPosition = new Vector2(-320f + b * 160f, -154f);
                br.sizeDelta = new Vector2(140f, 92f);
                var bImg = box.GetComponent<Image>();
                bImg.sprite = PixelAssetFactory.RecessedSlotSprite;
                bImg.color = new Color(0.24f, 0.34f, 0.48f, 0.85f);

                var pGo = new GameObject("Img", typeof(RectTransform), typeof(Image));
                pGo.layer = 5;
                var pRect = pGo.GetComponent<RectTransform>();
                pRect.SetParent(br, false);
                pRect.anchoredPosition = new Vector2(0f, 10f);
                pRect.sizeDelta = new Vector2(56f, 56f);
                _copilotImgs[b] = pGo.GetComponent<Image>();

                _copilotLabels[b] = CreateText(br, "Lbl", d.Name, 10, new Vector2(0f, -32f), new Vector2(132f, 18f), Color.white);
            }

            // Replay Opening Comic button + Close button
            var comicBtnGo = new GameObject("ReplayComicBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            comicBtnGo.layer = 5;
            var cbr = comicBtnGo.GetComponent<RectTransform>();
            cbr.SetParent(pr, false);
            cbr.anchoredPosition = new Vector2(-130f, -252f);
            cbr.sizeDelta = new Vector2(210f, 38f);
            var cbImg = comicBtnGo.GetComponent<Image>();
            cbImg.sprite = PixelAssetFactory.Panel9SliceSprite;
            cbImg.type = Image.Type.Sliced;
            cbImg.pixelsPerUnitMultiplier = 5f;
            cbImg.color = new Color(0.18f, 0.64f, 0.88f, 1f);
            var comicBtn = comicBtnGo.GetComponent<Button>();
            comicBtn.targetGraphic = cbImg;
            comicBtn.onClick.AddListener(() =>
            {
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
                if (CampaignCommsUI.Instance != null) CampaignCommsUI.Instance.PlayOpeningComicStoryboard(null);
            });
            UiMotionFX.AttachTacticalButton(comicBtn);
            CreateText(cbr, "Lbl", "▶ 重看开场漫画", 13, Vector2.zero, new Vector2(190f, 28f), Color.white);

            // Close button
            var closeGo = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            closeGo.layer = 5;
            var clr = closeGo.GetComponent<RectTransform>();
            clr.SetParent(pr, false);
            clr.anchoredPosition = new Vector2(130f, -252f);
            clr.sizeDelta = new Vector2(210f, 38f);
            var clImg = closeGo.GetComponent<Image>();
            clImg.sprite = PixelAssetFactory.Panel9SliceSprite;
            clImg.type = Image.Type.Sliced;
            clImg.pixelsPerUnitMultiplier = 5f;
            clImg.color = new Color(0.88f, 0.32f, 0.46f, 1f);
            var closeBtn = closeGo.GetComponent<Button>();
            closeBtn.targetGraphic = clImg;
            closeBtn.onClick.AddListener(Hide);
            UiMotionFX.AttachTacticalButton(closeBtn);
            CreateText(clr, "Lbl", "返回主菜单", 14, Vector2.zero, new Vector2(190f, 28f), Color.white);

            _root.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Show(int highlightLevel = -1)
        {
            if (_root == null) return;
            if (highlightLevel > 0)
                _selectedSector = Mathf.Clamp((highlightLevel - 1) / 5 + 1, 1, 5);
            else
                _selectedSector = Mathf.Clamp(CampaignProgress.HighestClearedLevel / 5 + 1, 1, 5);

            _root.SetActive(true);
            RefreshSectorView(playStagger: true);
            RefreshCopilots();
            if (_openCo != null) StopCoroutine(_openCo);
            _openCo = UiMotionFX.PlayCrtModalOpen(this, _backdropImg, _panelRect, 0.80f);
        }

        public void Hide()
        {
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
            if (_root != null) _root.SetActive(false);
        }

        private void SelectSector(int sector)
        {
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
            _selectedSector = Mathf.Clamp(sector, 1, 5);
            RefreshSectorView(playStagger: true);
        }

        private void RefreshSectorView(bool playStagger = false)
        {
            for (int s = 0; s < 5; s++)
            {
                bool active = (s + 1) == _selectedSector;
                _sectorTabImgs[s].color = active ? new Color(1.00f, 0.78f, 0.22f, 1f) : new Color(0.22f, 0.34f, 0.48f, 0.85f);
            }

            string twistBadge = CampaignProgress.IsSingularityAwakened ? "  |  ★ 零号奇点已觉醒（暗金主波 +10%）" : "";
            _sectorHeaderTxt.text = $"{CampaignCatalog.SectorNames[_selectedSector - 1]}{twistBadge}";

            int baseIdx = (_selectedSector - 1) * 5 + 1;
            for (int i = 0; i < 5; i++)
            {
                var lvl = CampaignCatalog.GetLevel(baseIdx + i);
                bool unlocked = CampaignProgress.IsLevelUnlocked(lvl.LevelIndex);
                bool cleared = CampaignProgress.IsLevelCleared(lvl.LevelIndex);

                ref var c = ref _stageCards[i];
                c.CodeTxt.text = lvl.IsBossLevel ? $"☠ {lvl.Code} BOSS" : (lvl.IsMinigame ? $"★ {lvl.Code}" : lvl.Code);
                c.TitleTxt.text = lvl.Title;
                c.SubTxt.text = lvl.Subtitle;
                c.StatusTxt.text = cleared ? "✓ 已通关 · 可重玩" : (unlocked ? "▶ 点击出击" : "🔒 需先通关前关");
                c.StatusTxt.color = cleared ? new Color(0.35f, 1f, 0.65f, 1f) : (unlocked ? new Color(1f, 0.88f, 0.30f, 1f) : new Color(0.55f, 0.60f, 0.70f, 0.75f));

                Color baseCol = !unlocked ? new Color(0.24f, 0.28f, 0.36f, 0.72f)
                    : (lvl.IsBossLevel ? new Color(1.00f, 0.36f, 0.56f, 0.96f)
                    : (lvl.IsMinigame ? new Color(1.00f, 0.80f, 0.24f, 0.96f)
                    : new Color(0.28f, 0.88f, 1.00f, 0.94f)));
                c.BaseFrameColor = baseCol;
                c.IsUnlockedPlayable = unlocked;
                c.Frame.color = baseCol;
                c.Btn.interactable = unlocked;
            }

            if (playStagger && gameObject.activeInHierarchy)
            {
                if (_staggerCo != null) StopCoroutine(_staggerCo);
                _staggerCo = StartCoroutine(StaggerCardsRoutine());
            }
        }

        private IEnumerator StaggerCardsRoutine()
        {
            const float stagger = 0.04f;
            const float dur = 0.16f;
            float total = stagger * 4f + dur;

            for (int i = 0; i < 5; i++)
            {
                _stageCards[i].Group.alpha = 0f;
                _stageCards[i].Rect.anchoredPosition = _stageCards[i].BasePos + new Vector2(0f, 12f);
            }

            float t = 0f;
            while (t < total)
            {
                t += Time.unscaledDeltaTime;
                for (int i = 0; i < 5; i++)
                {
                    float local = Mathf.Clamp01((t - i * stagger) / dur);
                    float ease = UiMotionFX.EaseOutExpo(local);
                    _stageCards[i].Group.alpha = ease;
                    _stageCards[i].Rect.anchoredPosition = _stageCards[i].BasePos + new Vector2(0f, (1f - ease) * 12f);
                }
                yield return null;
            }

            for (int i = 0; i < 5; i++)
            {
                _stageCards[i].Group.alpha = 1f;
                _stageCards[i].Rect.anchoredPosition = _stageCards[i].BasePos;
            }
        }

        private void RefreshCopilots()
        {
            CampaignBossId[] bossOrder = { CampaignBossId.Carina, CampaignBossId.Mira, CampaignBossId.Vivian, CampaignBossId.Twins, CampaignBossId.Chronos };
            for (int b = 0; b < 5; b++)
            {
                bool rec = CampaignProgress.IsBossRecruited(bossOrder[b]);
                var d = CampaignCatalog.GetBossDossier(bossOrder[b]);
                if (_copilotFrames[b] != null && _copilotFrames[b].Length > 0 && _copilotImgs[b] != null)
                    _copilotImgs[b].sprite = _copilotFrames[b][0];
                _copilotImgs[b].color = rec ? Color.white : new Color(0.18f, 0.22f, 0.30f, 0.65f);
                _copilotLabels[b].text = rec ? $"★ {d.Name}" : $"🔒 {d.Name}";
                _copilotLabels[b].color = rec ? d.AccentColor : new Color(0.55f, 0.62f, 0.72f, 0.72f);
            }
        }

        private void OnClickStageSlot(int slotIdx)
        {
            int levelIdx = (_selectedSector - 1) * 5 + slotIdx + 1;
            if (!CampaignProgress.IsLevelUnlocked(levelIdx)) return;
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayNodePop(true);
            CampaignManager.EnsureInstance().StartCampaignLevel(levelIdx);
        }

        private void Update()
        {
            if (_root == null || !_root.activeSelf) return;
            // Slow breathing outer glow pulse on unlocked playable stage cards
            float glow = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.6f);
            for (int i = 0; i < 5; i++)
            {
                if (_stageCards[i].Frame == null || !_stageCards[i].IsUnlockedPlayable) continue;
                _stageCards[i].Frame.color = Color.Lerp(_stageCards[i].BaseFrameColor, Color.white, glow * 0.22f);
            }
        }

        private static Sprite[] LoadFrames(string prefix)
        {
            var list = new List<Sprite>(8);
            for (int i = 0; i < 8; i++)
            {
                var tex = Resources.Load<Texture2D>(prefix + i);
                if (tex != null)
                {
                    tex.filterMode = FilterMode.Point;
                    list.Add(Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f));
                }
            }
            return list.Count > 0 ? list.ToArray() : new[] { PixelAssetFactory.SingularityRingSprite };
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

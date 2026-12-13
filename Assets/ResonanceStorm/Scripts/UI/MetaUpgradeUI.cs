using UnityEngine;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// Out-of-run Meta-Progression Laboratory ("QUANTUM LAB — 永久强化"):
    /// 6 permanent upgrades in a 2x3 interactive 3D-tilting grid, backed by PlayerPrefs,
    /// with glowing level pip bars and 100% free Shard respec.
    /// </summary>
    public class MetaUpgradeUI : MonoBehaviour
    {
        public static MetaUpgradeUI Instance { get; private set; }
        public bool IsOpen => _rootPanel != null && _rootPanel.activeSelf;

        private GameObject _rootPanel;
        private Camera _uiCamera;
        private Text _shardsText;
        private Text _hintText;

        private struct UpgradeCardUI
        {
            public MetaUpgradeDef Def;
            public Image Frame;
            public Text LevelLabel;
            public Text CostLabel;
            public Image[] Pips;
            public CardTiltInteractable Tilt;
        }

        private UpgradeCardUI[] _cards;

        public void Build(RectTransform canvasRoot, Camera uiCamera)
        {
            Instance = this;
            _uiCamera = uiCamera;
            PixelAssetFactory.EnsureInitialized();

            _rootPanel = new GameObject("MetaUpgradeOverlay", typeof(RectTransform), typeof(Image));
            _rootPanel.layer = 5;
            var rootRect = _rootPanel.GetComponent<RectTransform>();
            rootRect.SetParent(canvasRoot, false);
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;
            _rootPanel.GetComponent<Image>().color = new Color(0.018f, 0.024f, 0.058f, 0.93f);

            CreateText(rootRect, "Header", "QUANTUM LAB  ·  永久强化", 30, new Vector2(0f, 290f), new Vector2(720f, 42f), new Color(0.38f, 0.96f, 1f, 1f));
            _shardsText = CreateText(rootRect, "Shards", "◈ 量子结晶：0", 20, new Vector2(0f, 246f), new Vector2(420f, 30f), new Color(1f, 0.86f, 0.28f, 1f));
            _hintText = CreateText(rootRect, "Hint", "所有强化永久生效于后续每局游戏（可随时 100% 免费重置返还）", 13, new Vector2(0f, 214f), new Vector2(700f, 22f), new Color(0.72f, 0.82f, 0.94f, 0.86f));

            var defs = MetaUpgradeManager.Definitions;
            _cards = new UpgradeCardUI[defs.Length];

            float[] cols = { -320f, 0f, 320f };
            float[] rows = { 84f, -112f };

            for (int i = 0; i < defs.Length; i++)
            {
                Vector2 pos = new Vector2(cols[i % 3], rows[i / 3]);
                _cards[i] = CreateUpgradeCard(rootRect, defs[i], pos);
            }

            CreateButton(rootRect, "RefundBtn", "重置返还 100%", new Vector2(-130f, -280f), new Vector2(210f, 44f), new Color(1f, 0.45f, 0.36f, 1f), OnRefundClicked);
            CreateButton(rootRect, "CloseBtn", "返回主菜单", new Vector2(130f, -280f), new Vector2(210f, 44f), new Color(0.32f, 0.88f, 1f, 1f), Hide);

            MetaUpgradeManager.OnMetaChanged += RefreshAll;
            _rootPanel.SetActive(false);
        }

        private void OnDestroy()
        {
            MetaUpgradeManager.OnMetaChanged -= RefreshAll;
            if (Instance == this) Instance = null;
        }

        public void Show()
        {
            if (_rootPanel == null) return;
            _rootPanel.SetActive(true);
            RefreshAll();
            for (int i = 0; i < _cards.Length; i++)
                _cards[i].Tilt.PlayEntrance(i * 0.045f);
        }

        public void Hide()
        {
            if (_rootPanel != null) _rootPanel.SetActive(false);
        }

        private UpgradeCardUI CreateUpgradeCard(RectTransform parent, MetaUpgradeDef def, Vector2 pos)
        {
            var go = new GameObject($"MetaCard_{def.Id}", typeof(RectTransform), typeof(Image));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(292f, 174f);

            var frame = go.GetComponent<Image>();
            frame.sprite = PixelAssetFactory.Panel9SliceSprite;
            frame.type = Image.Type.Sliced;
            frame.pixelsPerUnitMultiplier = 4.5f;
            frame.color = Color.Lerp(Color.white, def.Accent, 0.32f);

            // Masked diagonal shimmer
            var maskGo = new GameObject("Mask", typeof(RectTransform), typeof(RectMask2D));
            maskGo.layer = 5;
            var mRect = maskGo.GetComponent<RectTransform>();
            mRect.SetParent(rect, false);
            mRect.anchorMin = Vector2.zero;
            mRect.anchorMax = Vector2.one;
            mRect.offsetMin = new Vector2(8f, 8f);
            mRect.offsetMax = new Vector2(-8f, -8f);

            var shimGo = new GameObject("Shimmer", typeof(RectTransform), typeof(Image));
            shimGo.layer = 5;
            var sRect = shimGo.GetComponent<RectTransform>();
            sRect.SetParent(mRect, false);
            sRect.sizeDelta = new Vector2(320f, 220f);
            var sImg = shimGo.GetComponent<Image>();
            sImg.sprite = PixelAssetFactory.DiagonalShimmerSprite;
            sImg.color = new Color(0.90f, 0.98f, 1f, 0f);
            sImg.raycastTarget = false;

            CreateText(rect, "Tag", $"[ {def.Tag} ]", 11, new Vector2(-86f, 62f), new Vector2(100f, 18f), def.Accent).alignment = TextAnchor.MiddleLeft;
            var lvLbl = CreateText(rect, "Lv", $"Lv.0 / {def.MaxLevel}", 12, new Vector2(80f, 62f), new Vector2(110f, 18f), new Color(0.85f, 0.92f, 1f, 0.9f));
            lvLbl.alignment = TextAnchor.MiddleRight;

            CreateText(rect, "Title", def.Title, 19, new Vector2(0f, 34f), new Vector2(260f, 26f), Color.white);
            var desc = CreateText(rect, "Desc", def.Desc, 13, new Vector2(0f, 2f), new Vector2(256f, 28f), new Color(0.84f, 0.92f, 0.98f, 0.95f));
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;

            // Level pip bar
            var pips = new Image[def.MaxLevel];
            float pipW = Mathf.Min(36f, 210f / Mathf.Max(1, def.MaxLevel) - 6f);
            float totalW = def.MaxLevel * pipW + (def.MaxLevel - 1) * 6f;
            float startX = -totalW * 0.5f + pipW * 0.5f;
            for (int p = 0; p < def.MaxLevel; p++)
            {
                var pGo = new GameObject($"Pip_{p}", typeof(RectTransform), typeof(Image));
                pGo.layer = 5;
                var pRect = pGo.GetComponent<RectTransform>();
                pRect.SetParent(rect, false);
                pRect.anchoredPosition = new Vector2(startX + p * (pipW + 6f), -26f);
                pRect.sizeDelta = new Vector2(pipW, 9f);
                var pImg = pGo.GetComponent<Image>();
                pImg.sprite = PixelAssetFactory.PixelSquareSprite;
                pImg.color = new Color(0.14f, 0.22f, 0.34f, 0.85f);
                pImg.raycastTarget = false;
                pips[p] = pImg;
            }

            var costLbl = CreateText(rect, "Cost", "升级  15 ◈", 15, new Vector2(0f, -58f), new Vector2(240f, 24f), new Color(1f, 0.86f, 0.28f, 1f));

            var tilt = go.AddComponent<CardTiltInteractable>();
            tilt.maxTiltAngle = 10f;
            tilt.hoverScale = 1.05f;
            tilt.Initialize(_uiCamera, pos, sRect, sImg);
            MetaUpgradeId capturedId = def.Id;
            tilt.OnClicked += () => OnUpgradeClicked(capturedId);

            return new UpgradeCardUI
            {
                Def = def,
                Frame = frame,
                LevelLabel = lvLbl,
                CostLabel = costLbl,
                Pips = pips,
                Tilt = tilt
            };
        }

        private void OnUpgradeClicked(MetaUpgradeId id)
        {
            if (MetaUpgradeManager.TryUpgrade(id))
            {
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayNodePop(true);
                _hintText.text = $"★ 已永久强化【{MetaUpgradeManager.GetDef(id).Title} Lv.{MetaUpgradeManager.GetLevel(id)}】！";
            }
            else
            {
                int cost = MetaUpgradeManager.GetNextCost(id);
                _hintText.text = cost < 0 ? "该项已达最高强化等级！" : $"量子结晶不足（需要 {cost} ◈）！多进行对局即可获取";
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiHover();
            }
        }

        private void OnRefundClicked()
        {
            if (MetaUpgradeManager.TotalSpent <= 0)
            {
                _hintText.text = "当前暂无已消耗的量子结晶可返还。";
                return;
            }
            MetaUpgradeManager.RefundAll();
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayRoundWin();
            _hintText.text = "已 100% 免费返还全部量子结晶！";
        }

        private void RefreshAll()
        {
            if (_shardsText != null)
                _shardsText.text = $"◈ 量子结晶：{MetaUpgradeManager.Shards}";

            if (_cards == null) return;
            for (int i = 0; i < _cards.Length; i++)
            {
                var card = _cards[i];
                int lv = MetaUpgradeManager.GetLevel(card.Def.Id);
                int cost = MetaUpgradeManager.GetNextCost(card.Def.Id);
                bool maxed = cost < 0;
                bool canAfford = !maxed && MetaUpgradeManager.Shards >= cost;

                card.LevelLabel.text = $"Lv.{lv} / {card.Def.MaxLevel}";
                card.CostLabel.text = maxed ? "已满级 MAX ★" : $"点击升级   {cost} ◈";
                card.CostLabel.color = maxed ? new Color(0.38f, 1f, 0.72f, 1f)
                    : (canAfford ? new Color(1f, 0.88f, 0.28f, 1f) : new Color(0.62f, 0.68f, 0.78f, 0.65f));
                card.Frame.color = maxed
                    ? new Color(1f, 0.86f, 0.34f, 1f)
                    : Color.Lerp(new Color(0.24f, 0.34f, 0.48f, 0.92f), card.Def.Accent, canAfford ? 0.45f : 0.18f);

                for (int p = 0; p < card.Pips.Length; p++)
                {
                    card.Pips[p].color = p < lv ? card.Def.Accent : new Color(0.14f, 0.22f, 0.34f, 0.85f);
                }
            }
        }

        private static Text CreateText(RectTransform parent, string name, string content, int fontSize, Vector2 pos, Vector2 size, Color color)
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

        private static Button CreateButton(RectTransform parent, string name, string label, Vector2 pos, Vector2 size, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            var img = go.GetComponent<Image>();
            img.sprite = PixelAssetFactory.Panel9SliceSprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 4.5f;
            img.color = color;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() =>
            {
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
                onClick?.Invoke();
            });

            CreateText(rect, "Label", label, 16, Vector2.zero, size, Color.white);
            return btn;
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// Progressive Starter Protocol selection modal:
    /// - Top Banner: 【标准共振协议】 (always unlocked, pure starter Base Pulse Lv.1)
    /// - 3x2 Grid below: 6 specialized archetype protocols unlocked permanently by completing in-game feats!
    /// </summary>
    public class ProtocolSelectUI : MonoBehaviour
    {
        public static ProtocolSelectUI Instance { get; private set; }

        private struct ProtocolCardView
        {
            public StarterProtocolType Protocol;
            public Image Frame;
            public Image Pedestal;
            public Image Icon;
            public Text Tag;
            public Text Title;
            public Text Desc;
            public Text Cta;
            public CardTiltInteractable Tilt;
        }

        private GameObject _rootPanel;
        private Camera _uiCamera;
        private ProtocolCardView _standardCard;
        private readonly ProtocolCardView[] _gridCards = new ProtocolCardView[6];

        private static readonly StarterProtocolType[] UnlockableProtocols =
        {
            StarterProtocolType.QuantumFinance,
            StarterProtocolType.LaserSniper,
            StarterProtocolType.HolographicLab,
            StarterProtocolType.SingularityCollapse,
            StarterProtocolType.FragBlitz,
            StarterProtocolType.QuantumGambler
        };

        public void Build(RectTransform canvasRoot, Camera uiCamera)
        {
            Instance = this;
            _uiCamera = uiCamera;
            PixelAssetFactory.EnsureInitialized();

            _rootPanel = new GameObject("ProtocolSelectOverlay", typeof(RectTransform), typeof(Image));
            _rootPanel.layer = 5;
            var rootRect = _rootPanel.GetComponent<RectTransform>();
            rootRect.SetParent(canvasRoot, false);
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;
            _rootPanel.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.07f, 0.92f);

            CreateText(rootRect, "Header", "SELECT INITIAL PROTOCOL", 26, new Vector2(0f, 304f), new Vector2(720f, 36f), new Color(0.38f, 0.96f, 1f, 1f));
            CreateText(rootRect, "Sub", "初始仅开放标准共振协议 · 在对局中达成目标永久解锁进阶流派协议", 13, new Vector2(0f, 272f), new Vector2(720f, 22f), new Color(0.76f, 0.85f, 0.95f, 0.9f));

            // Top Banner Card: Standard Protocol (always unlocked!)
            _standardCard = CreateStandardBannerCard(rootRect, new Vector2(0f, 206f));

            // 3x2 Grid of 6 Unlockable Archetype Protocols
            float[] xs = { -290f, 0f, 290f };
            float[] ys = { 34f, -190f };
            for (int i = 0; i < 6; i++)
            {
                int col = i % 3;
                int row = i / 3;
                _gridCards[i] = CreateGridProtocolCard(rootRect, UnlockableProtocols[i], new Vector2(xs[col], ys[row]));
            }

            _rootPanel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Show()
        {
            if (_rootPanel == null) return;
            _rootPanel.SetActive(true);

            RefreshCardState(_standardCard);
            if (_standardCard.Tilt != null) _standardCard.Tilt.PlayEntrance(0f);

            for (int i = 0; i < _gridCards.Length; i++)
            {
                RefreshCardState(_gridCards[i]);
                if (_gridCards[i].Tilt != null)
                    _gridCards[i].Tilt.PlayEntrance(0.05f + i * 0.05f);
            }
        }

        public void Hide()
        {
            if (_rootPanel != null) _rootPanel.SetActive(false);
        }

        private void RefreshCardState(ProtocolCardView view)
        {
            bool unlocked = ProtocolUnlockManager.IsUnlocked(view.Protocol);
            Color accent = ProtocolInfo.GetColor(view.Protocol);

            view.Tilt.interactable = unlocked;
            if (unlocked)
            {
                view.Frame.color = Color.Lerp(Color.white, accent, 0.35f);
                if (view.Pedestal != null) view.Pedestal.color = Color.Lerp(new Color(0.6f, 0.78f, 0.95f, 0.85f), accent, 0.35f);
                if (view.Icon != null) view.Icon.color = Color.white;
                view.Tag.text = $"[ {ProtocolInfo.GetTag(view.Protocol)} ]";
                view.Tag.color = accent;
                view.Title.text = ProtocolInfo.GetTitle(view.Protocol);
                view.Title.color = Color.white;
                view.Desc.text = ProtocolInfo.GetDesc(view.Protocol);
                view.Desc.color = new Color(0.86f, 0.92f, 0.98f, 0.96f);
                view.Cta.text = "点击启用协议 ▶";
                view.Cta.color = accent;
            }
            else
            {
                Color lockedGray = new Color(0.32f, 0.36f, 0.44f, 0.72f);
                view.Frame.color = lockedGray;
                if (view.Pedestal != null) view.Pedestal.color = new Color(0.22f, 0.25f, 0.32f, 0.65f);
                if (view.Icon != null) view.Icon.color = new Color(0.25f, 0.28f, 0.34f, 0.55f);
                view.Tag.text = "🔒 未解锁 LOCKED";
                view.Tag.color = new Color(0.65f, 0.68f, 0.76f, 0.85f);
                view.Title.text = ProtocolInfo.GetTitle(view.Protocol);
                view.Title.color = new Color(0.65f, 0.70f, 0.78f, 0.82f);
                view.Desc.text = ProtocolInfo.GetUnlockHint(view.Protocol);
                view.Desc.color = new Color(1f, 0.82f, 0.38f, 0.90f);
                view.Cta.text = "达成条件自动解锁";
                view.Cta.color = new Color(0.55f, 0.60f, 0.68f, 0.75f);
            }
        }

        private ProtocolCardView CreateStandardBannerCard(RectTransform parent, Vector2 pos)
        {
            const StarterProtocolType p = StarterProtocolType.Standard;
            Color accent = ProtocolInfo.GetColor(p);

            var go = new GameObject("ProtocolCard_Standard", typeof(RectTransform), typeof(Image));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(836f, 84f);

            var frame = go.GetComponent<Image>();
            frame.sprite = PixelAssetFactory.Panel9SliceSprite;
            frame.type = Image.Type.Sliced;
            frame.pixelsPerUnitMultiplier = 3.5f;
            frame.color = Color.Lerp(Color.white, accent, 0.35f);

            var maskGo = new GameObject("ShimmerMask", typeof(RectTransform), typeof(RectMask2D));
            maskGo.layer = 5;
            var mRect = maskGo.GetComponent<RectTransform>();
            mRect.SetParent(rect, false);
            mRect.anchorMin = Vector2.zero;
            mRect.anchorMax = Vector2.one;
            mRect.offsetMin = new Vector2(8f, 8f);
            mRect.offsetMax = new Vector2(-8f, -8f);

            var shimGo = new GameObject("HolographicShimmer", typeof(RectTransform), typeof(Image));
            shimGo.layer = 5;
            var sRect = shimGo.GetComponent<RectTransform>();
            sRect.SetParent(mRect, false);
            sRect.sizeDelta = new Vector2(460f, 240f);
            var sImg = shimGo.GetComponent<Image>();
            sImg.sprite = PixelAssetFactory.DiagonalShimmerSprite;
            sImg.color = new Color(0.90f, 0.98f, 1f, 0f);
            sImg.raycastTarget = false;

            var pedGo = new GameObject("IconPed", typeof(RectTransform), typeof(Image));
            pedGo.layer = 5;
            var pRect = pedGo.GetComponent<RectTransform>();
            pRect.SetParent(rect, false);
            pRect.anchoredPosition = new Vector2(-362f, 0f);
            pRect.sizeDelta = new Vector2(58f, 58f);
            var pImg = pedGo.GetComponent<Image>();
            pImg.sprite = PixelAssetFactory.RecessedSlotSprite;
            pImg.raycastTarget = false;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.layer = 5;
            var iRect = iconGo.GetComponent<RectTransform>();
            iRect.SetParent(pRect, false);
            iRect.sizeDelta = new Vector2(46f, 46f);
            var iImg = iconGo.GetComponent<Image>();
            iImg.sprite = PixelAssetFactory.GetModIconSprite("base_pulse");
            iImg.raycastTarget = false;

            var tag = CreateText(rect, "Tag", "", 11, new Vector2(-190f, 20f), new Vector2(240f, 18f), accent);
            tag.alignment = TextAnchor.MiddleLeft;
            var title = CreateText(rect, "Title", "", 19, new Vector2(-190f, -8f), new Vector2(240f, 26f), Color.white);
            title.alignment = TextAnchor.MiddleLeft;
            var desc = CreateText(rect, "Desc", "", 13, new Vector2(76f, 0f), new Vector2(360f, 40f), Color.white);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            var cta = CreateText(rect, "CTA", "", 14, new Vector2(332f, 0f), new Vector2(140f, 26f), accent);

            var tilt = go.AddComponent<CardTiltInteractable>();
            tilt.Initialize(_uiCamera, pos, sRect, sImg);
            tilt.OnClicked += () => OnProtocolPicked(p);

            return new ProtocolCardView
            {
                Protocol = p, Frame = frame, Pedestal = pImg, Icon = iImg,
                Tag = tag, Title = title, Desc = desc, Cta = cta, Tilt = tilt
            };
        }

        private ProtocolCardView CreateGridProtocolCard(RectTransform parent, StarterProtocolType protocol, Vector2 pos)
        {
            Color accent = ProtocolInfo.GetColor(protocol);

            var go = new GameObject($"ProtocolCard_{protocol}", typeof(RectTransform), typeof(Image));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(256f, 204f);

            var frame = go.GetComponent<Image>();
            frame.sprite = PixelAssetFactory.CardFrame9SliceSprite;
            frame.type = Image.Type.Simple;
            frame.color = Color.Lerp(Color.white, accent, 0.35f);

            var maskGo = new GameObject("ShimmerMask", typeof(RectTransform), typeof(RectMask2D));
            maskGo.layer = 5;
            var mRect = maskGo.GetComponent<RectTransform>();
            mRect.SetParent(rect, false);
            mRect.anchorMin = Vector2.zero;
            mRect.anchorMax = Vector2.one;
            mRect.offsetMin = new Vector2(12f, 12f);
            mRect.offsetMax = new Vector2(-12f, -12f);

            var shimGo = new GameObject("HolographicShimmer", typeof(RectTransform), typeof(Image));
            shimGo.layer = 5;
            var sRect = shimGo.GetComponent<RectTransform>();
            sRect.SetParent(mRect, false);
            sRect.sizeDelta = new Vector2(320f, 320f);
            var sImg = shimGo.GetComponent<Image>();
            sImg.sprite = PixelAssetFactory.DiagonalShimmerSprite;
            sImg.color = new Color(0.90f, 0.98f, 1f, 0f);
            sImg.raycastTarget = false;

            var pedGo = new GameObject("IconPed", typeof(RectTransform), typeof(Image));
            pedGo.layer = 5;
            var pRect = pedGo.GetComponent<RectTransform>();
            pRect.SetParent(rect, false);
            pRect.anchoredPosition = new Vector2(0f, 38f);
            pRect.sizeDelta = new Vector2(60f, 60f);
            var pImg = pedGo.GetComponent<Image>();
            pImg.sprite = PixelAssetFactory.RecessedSlotSprite;
            pImg.raycastTarget = false;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.layer = 5;
            var iRect = iconGo.GetComponent<RectTransform>();
            iRect.SetParent(pRect, false);
            iRect.sizeDelta = new Vector2(48f, 48f);
            var iImg = iconGo.GetComponent<Image>();
            iImg.sprite = PixelAssetFactory.GetModIconSprite(GetProtocolIconKey(protocol));
            iImg.raycastTarget = false;

            var tag = CreateText(rect, "Tag", "", 10, new Vector2(0f, 82f), new Vector2(204f, 16f), accent);
            var title = CreateText(rect, "Title", "", 16, new Vector2(0f, -8f), new Vector2(220f, 22f), Color.white);
            var desc = CreateText(rect, "Desc", "", 11, new Vector2(0f, -44f), new Vector2(214f, 38f), Color.white);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.verticalOverflow = VerticalWrapMode.Truncate;
            desc.lineSpacing = 1.15f;
            var cta = CreateText(rect, "CTA", "", 11, new Vector2(0f, -78f), new Vector2(180f, 18f), accent);

            var tilt = go.AddComponent<CardTiltInteractable>();
            tilt.Initialize(_uiCamera, pos, sRect, sImg);
            StarterProtocolType captured = protocol;
            tilt.OnClicked += () => OnProtocolPicked(captured);

            return new ProtocolCardView
            {
                Protocol = protocol, Frame = frame, Pedestal = pImg, Icon = iImg,
                Tag = tag, Title = title, Desc = desc, Cta = cta, Tilt = tilt
            };
        }

        private void OnProtocolPicked(StarterProtocolType protocol)
        {
            if (!ProtocolUnlockManager.IsUnlocked(protocol)) return;
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayNodePop(true);
            Hide();
            if (GameManager.Instance != null) GameManager.Instance.SelectStarterProtocol(protocol);
        }

        private static string GetProtocolIconKey(StarterProtocolType p)
        {
            switch (p)
            {
                case StarterProtocolType.QuantumFinance:      return "planck_shear";
                case StarterProtocolType.LaserSniper:         return "phase_laser";
                case StarterProtocolType.SingularityCollapse: return "gravity_well";
                case StarterProtocolType.HolographicLab:      return "evo_infinite_cavity";
                case StarterProtocolType.FragBlitz:           return "high_freq_frag";
                case StarterProtocolType.QuantumGambler:      return "quantum_dice";
                default: return "base_pulse";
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
    }
}

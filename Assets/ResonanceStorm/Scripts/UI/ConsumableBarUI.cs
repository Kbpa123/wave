using UnityEngine;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// Compact 2-slot active Tuning Command (Consumable) bar tucked cleanly at the bottom-right
    /// beside the "?" help button. Supports clicking or keyboard hotkeys [1] / [2].
    /// </summary>
    public class ConsumableBarUI : MonoBehaviour
    {
        private struct SlotUI
        {
            public GameObject Go;
            public Image Frame;
            public Text KeyLabel;
            public Text NameLabel;
            public Button Btn;
        }

        private readonly SlotUI[] _slots = new SlotUI[GameManager.MaxConsumables];
        private Image _beaconToggleFrame;
        private Text _beaconToggleLabel;
        private Text _armedStatusTxt;

        public void Build(RectTransform hudRoot)
        {
            PixelAssetFactory.EnsureInitialized();

            var barGo = new GameObject("ConsumableBar", typeof(RectTransform));
            barGo.layer = 5;
            var barRect = barGo.GetComponent<RectTransform>();
            barRect.SetParent(hudRoot, false);
            barRect.anchorMin = new Vector2(1f, 0f);
            barRect.anchorMax = new Vector2(1f, 0f);
            barRect.pivot = new Vector2(1f, 0f);
            barRect.anchoredPosition = new Vector2(-68f, 18f);
            barRect.sizeDelta = new Vector2(246f, 44f);

            for (int i = 0; i < GameManager.MaxConsumables; i++)
            {
                int idx = i;
                var slotGo = new GameObject($"CmdSlot_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
                slotGo.layer = 5;
                var sRect = slotGo.GetComponent<RectTransform>();
                sRect.SetParent(barRect, false);
                sRect.anchorMin = new Vector2(1f, 0f);
                sRect.anchorMax = new Vector2(1f, 0f);
                sRect.pivot = new Vector2(1f, 0f);
                sRect.anchoredPosition = new Vector2(-(GameManager.MaxConsumables - 1 - i) * 124f, 0f);
                sRect.sizeDelta = new Vector2(118f, 40f);

                var img = slotGo.GetComponent<Image>();
                img.sprite = PixelAssetFactory.Panel9SliceSprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 5.5f;
                img.color = new Color(0.18f, 0.28f, 0.42f, 0.55f);

                var btn = slotGo.GetComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() =>
                {
                    if (GameManager.Instance != null)
                        GameManager.Instance.UseConsumable(idx);
                });

                var keyTxt = CreateText(sRect, "Key", $"[{i + 1}]", 11, new Vector2(-42f, 0f), new Vector2(26f, 20f), new Color(0.55f, 0.80f, 0.96f, 0.80f));
                var nameTxt = CreateText(sRect, "Name", "EMPTY", 12, new Vector2(11f, 0f), new Vector2(88f, 24f), new Color(0.50f, 0.62f, 0.74f, 0.55f));

                _slots[i] = new SlotUI { Go = slotGo, Frame = img, KeyLabel = keyTxt, NameLabel = nameTxt, Btn = btn };
            }

            // Mobile / One-Hand Gravity Beacon Toggle Button (sits cleanly to the left of the 2 consumable slots)
            var bGo = new GameObject("BeaconModeToggleBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            bGo.layer = 5;
            var bRect = bGo.GetComponent<RectTransform>();
            bRect.SetParent(barRect, false);
            bRect.anchorMin = new Vector2(1f, 0f);
            bRect.anchorMax = new Vector2(1f, 0f);
            bRect.pivot = new Vector2(1f, 0f);
            bRect.anchoredPosition = new Vector2(-GameManager.MaxConsumables * 124f, 0f);
            bRect.sizeDelta = new Vector2(118f, 40f);
            _beaconToggleFrame = bGo.GetComponent<Image>();
            _beaconToggleFrame.sprite = PixelAssetFactory.Panel9SliceSprite;
            _beaconToggleFrame.type = Image.Type.Sliced;
            _beaconToggleFrame.pixelsPerUnitMultiplier = 5.5f;
            _beaconToggleFrame.color = new Color(0.28f, 0.20f, 0.48f, 0.72f);

            var bBtn = bGo.GetComponent<Button>();
            bBtn.targetGraphic = _beaconToggleFrame;
            bBtn.onClick.AddListener(() =>
            {
                if (GameManager.Instance != null)
                    GameManager.Instance.ToggleBeaconMode();
            });
            _beaconToggleLabel = CreateText(bRect, "BeaconLbl", "◎ 引力信标", 12, Vector2.zero, new Vector2(108f, 24f), new Color(0.84f, 0.68f, 1.00f, 0.96f));
            _beaconToggleLabel.raycastTarget = false;

            _armedStatusTxt = CreateText(barRect, "ArmedStatus", "", 12, new Vector2(0f, 52f), new Vector2(360f, 20f), new Color(1f, 0.86f, 0.28f, 1f));
            _armedStatusTxt.alignment = TextAnchor.MiddleRight;

            GameEvents.OnConsumablesChanged += Refresh;
            GameEvents.OnRoundStarted += _ => Refresh();
            Refresh();
        }

        private void OnDestroy()
        {
            GameEvents.OnConsumablesChanged -= Refresh;
        }

        private void Refresh()
        {
            var list = GameManager.Instance != null ? GameManager.Instance.Consumables : null;
            for (int i = 0; i < _slots.Length; i++)
            {
                bool has = list != null && i < list.Count;
                if (has)
                {
                    ConsumableType c = list[i];
                    Color col = ConsumableInfo.GetColor(c);
                    bool bossOnlyLocked = c == ConsumableType.OverclockRefill &&
                                          (GameManager.Instance == null || !GameManager.Instance.IsBossRound);
                    _slots[i].Frame.color = bossOnlyLocked
                        ? new Color(0.22f, 0.28f, 0.36f, 0.55f)
                        : Color.Lerp(Color.white, col, 0.55f);
                    _slots[i].NameLabel.text = bossOnlyLocked ? "仅BOSS" : ConsumableInfo.GetTitle(c);
                    _slots[i].NameLabel.color = bossOnlyLocked ? new Color(0.62f, 0.70f, 0.80f, 0.75f) : Color.white;
                    _slots[i].KeyLabel.color = bossOnlyLocked ? new Color(0.50f, 0.58f, 0.68f, 0.65f) : col;
                    _slots[i].Btn.interactable = !bossOnlyLocked;
                }
                else
                {
                    _slots[i].Frame.color = new Color(0.16f, 0.24f, 0.36f, 0.42f);
                    _slots[i].NameLabel.text = "指令槽";
                    _slots[i].NameLabel.color = new Color(0.45f, 0.56f, 0.68f, 0.45f);
                    _slots[i].KeyLabel.color = new Color(0.42f, 0.55f, 0.68f, 0.42f);
                    _slots[i].Btn.interactable = false;
                }
            }
            if (_beaconToggleFrame != null && _beaconToggleLabel != null)
            {
                bool armed = GameManager.Instance != null && GameManager.Instance.BeaconModeArmed;
                _beaconToggleFrame.color = armed
                    ? new Color(0.82f, 0.36f, 1.00f, 0.96f)
                    : new Color(0.22f, 0.20f, 0.38f, 0.68f);
                _beaconToggleLabel.text = armed ? "◎ 信标就绪" : "◎ 引力信标";
                _beaconToggleLabel.color = armed ? Color.white : new Color(0.82f, 0.66f, 1.00f, 0.92f);
            }
        }

        private void Update()
        {
            if (_armedStatusTxt == null || GameManager.Instance == null) return;
            if (GameManager.Instance.BeaconModeArmed)
                _armedStatusTxt.text = "◎ 引力信标已就绪（点击战场投放）";
            else if (GameManager.Instance.IsSingularityDropArmed)
                _armedStatusTxt.text = "★ 奇点空投已就绪（点击投放）";
            else if (GameManager.Instance.IsHarmonicBoostArmed)
                _armedStatusTxt.text = "★ 谐波增幅已就绪（下发 ×2）";
            else if (GameManager.Instance.IsCapacitorCharged)
                _armedStatusTxt.text = "⚡ 超频电容已蓄满！";
            else
                _armedStatusTxt.text = "";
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

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// Balatro-inspired Tuning Shop (v2.0):
    /// - Balatro-style line-by-line animated Cash-Out tally (Base, Surplus, PULSE + Boss Bounty)
    /// - 3 Mod Cards (or 4 with Holographic Lab Protocol) with Mk.I -> Mk.II -> Mk.III Star-Merge upgrades
    /// - Escalating Reroll cost per visit (2$ -> 3$ -> 4$...), reset each round
    /// - 1 Extra Consumable Tuning Command offer (2$~3$)
    /// </summary>
    public class ShopUI : MonoBehaviour
    {
        public static ShopUI Instance { get; private set; }

        private GameObject _rootPanel;
        private RectTransform _canvasRoot;
        private Text _headerText;
        private Text _coinText;
        private Text _statusHint;
        private Button _rerollBtn;
        private Text _rerollLabel;
        private Button _overclockBtn;
        private Text _overclockLabel;
        private bool _overclockUsedThisVisit;
        private Camera _uiCamera;

        private int _currentRerollCost = 2;
        private int _freeRerollsRemaining;

        private struct CardSlot
        {
            public GameObject Go;
            public RectTransform Rect;
            public Image Frame;
            public Image IconImg;
            public Text TagLabel;
            public Text TitleLabel;
            public Text DescLabel;
            public Text PriceLabel;
            public CardTiltInteractable Tilt;
            public IWaveMod Mod;
            public bool Purchased;
        }

        private struct CashOutRow
        {
            public GameObject Go;
            public RectTransform Rect;
            public Text Label;
            public Text Value;
        }

        private readonly CardSlot[] _cards = new CardSlot[4];
        private readonly CashOutRow[] _cashOutRows = new CashOutRow[3];
        private Coroutine _cashOutRoutine;
        private int _pendingUnpaidCoins;

        // Extra Consumable offer UI
        private GameObject _consumableOfferGo;
        private Image _consumableOfferFrame;
        private Text _consumableOfferTitle;
        private Text _consumableOfferDesc;
        private Text _consumableOfferPrice;
        private Button _consumableOfferBtn;
        private ConsumableType _offeredConsumable;
        private bool _consumablePurchased;

        public void Build(RectTransform canvasRoot, Camera uiCamera)
        {
            Instance = this;
            _canvasRoot = canvasRoot;
            _uiCamera = uiCamera;
            PixelAssetFactory.EnsureInitialized();

            _rootPanel = new GameObject("ShopOverlay", typeof(RectTransform), typeof(Image));
            _rootPanel.layer = 5;
            var rootRect = _rootPanel.GetComponent<RectTransform>();
            rootRect.SetParent(canvasRoot, false);
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;
            _rootPanel.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.07f, 0.85f);

            // Header
            _headerText = CreateText(rootRect, "Header", "ROUND CLEAR — TUNING SHOP", 26, new Vector2(85f, 304f), new Vector2(760f, 36f), new Color(1f, 0.86f, 0.28f, 1f));

            // Balatro-style Cash-Out Tally Strip (3 animated rows)
            var stripGo = new GameObject("CashOutStrip", typeof(RectTransform), typeof(Image));
            stripGo.layer = 5;
            var stripRect = stripGo.GetComponent<RectTransform>();
            stripRect.SetParent(rootRect, false);
            stripRect.anchoredPosition = new Vector2(85f, 238f);
            stripRect.sizeDelta = new Vector2(560f, 78f);
            var stripImg = stripGo.GetComponent<Image>();
            stripImg.sprite = PixelAssetFactory.Panel9SliceSprite;
            stripImg.type = Image.Type.Sliced;
            stripImg.pixelsPerUnitMultiplier = 5f;
            stripImg.color = new Color(0.06f, 0.10f, 0.18f, 0.90f);
            stripImg.raycastTarget = false;

            float[] rowYs = { 22f, 0f, -22f };
            for (int r = 0; r < 3; r++)
                _cashOutRows[r] = CreateCashOutRow(stripRect, r, rowYs[r]);

            // Coin balance & status hint
            _coinText = CreateText(rootRect, "Coins", "ENERGY COINS: 0 $", 17, new Vector2(-120f, 178f), new Vector2(280f, 24f), new Color(0.35f, 0.95f, 1f, 1f));
            _statusHint = CreateText(rootRect, "Hint", "同名芯片可自动升星（Mk.I → Mk.III）", 13, new Vector2(215f, 178f), new Vector2(440f, 24f), new Color(0.75f, 0.84f, 0.94f, 0.9f));

            // Create up to 4 Mod Cards (repositioned dynamically for 3-card or 4-card Holographic Lab layout)
            for (int i = 0; i < 4; i++)
                _cards[i] = CreateCard(rootRect, i, new Vector2(85f, 10f));

            // Extra Consumable Tuning Command Offer Strip
            BuildConsumableOfferStrip(rootRect);

            // Quantum Overclocker (1$/visit), Reroll & Next Round buttons
            _overclockBtn = CreateButton(rootRect, "OverclockBtn", "薛定谔超频 (1$)", new Vector2(-175f, -284f), new Vector2(198f, 42f), new Color(0.95f, 0.34f, 0.96f, 1f), OnOverclockClicked, out _overclockLabel);
            _rerollBtn = CreateButton(rootRect, "RerollBtn", "REROLL (2$)", new Vector2(52f, -284f), new Vector2(186f, 42f), new Color(0.35f, 0.65f, 1f, 1f), OnRerollClicked, out _rerollLabel);
            CreateButton(rootRect, "NextBtn", "NEXT ROUND ▶", new Vector2(276f, -284f), new Vector2(198f, 42f), new Color(0.24f, 0.92f, 0.70f, 1f), OnNextRoundClicked, out _);

            GameEvents.OnCoinsChanged += HandleCoinsChanged;
            _rootPanel.SetActive(false);
        }

        private void BuildConsumableOfferStrip(RectTransform rootRect)
        {
            _consumableOfferGo = new GameObject("ConsumableOffer", typeof(RectTransform), typeof(Image), typeof(Button));
            _consumableOfferGo.layer = 5;
            var rect = _consumableOfferGo.GetComponent<RectTransform>();
            rect.SetParent(rootRect, false);
            rect.anchoredPosition = new Vector2(85f, -206f);
            rect.sizeDelta = new Vector2(560f, 54f);

            _consumableOfferFrame = _consumableOfferGo.GetComponent<Image>();
            _consumableOfferFrame.sprite = PixelAssetFactory.Panel9SliceSprite;
            _consumableOfferFrame.type = Image.Type.Sliced;
            _consumableOfferFrame.pixelsPerUnitMultiplier = 5.5f;
            _consumableOfferFrame.color = new Color(0.24f, 0.55f, 0.78f, 0.92f);

            _consumableOfferBtn = _consumableOfferGo.GetComponent<Button>();
            _consumableOfferBtn.targetGraphic = _consumableOfferFrame;
            _consumableOfferBtn.onClick.AddListener(OnConsumableClicked);

            _consumableOfferTitle = CreateText(rect, "CmdTitle", "一次性指令：【相位折叠】", 15, new Vector2(-135f, 8f), new Vector2(270f, 22f), Color.white);
            _consumableOfferTitle.alignment = TextAnchor.MiddleLeft;
            _consumableOfferDesc = CreateText(rect, "CmdDesc", "所有活跃波纹半径重置二次扩张", 12, new Vector2(-85f, -12f), new Vector2(370f, 18f), new Color(0.84f, 0.92f, 1f, 0.92f));
            _consumableOfferDesc.alignment = TextAnchor.MiddleLeft;
            _consumableOfferPrice = CreateText(rect, "CmdPrice", "购买  2 $", 16, new Vector2(205f, 0f), new Vector2(120f, 30f), new Color(1f, 0.88f, 0.25f, 1f));
            _consumableOfferPrice.alignment = TextAnchor.MiddleRight;
        }

        private CashOutRow CreateCashOutRow(RectTransform parent, int index, float y)
        {
            var go = new GameObject($"CashOutRow_{index}", typeof(RectTransform));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(510f, 20f);

            var lbl = CreateText(rect, "Label", "", 13, new Vector2(-80f, 0f), new Vector2(340f, 20f), new Color(0.84f, 0.92f, 1f, 0.95f));
            lbl.alignment = TextAnchor.MiddleLeft;

            var val = CreateText(rect, "Value", "", 14, new Vector2(180f, 0f), new Vector2(140f, 20f), new Color(1f, 0.88f, 0.28f, 1f));
            val.alignment = TextAnchor.MiddleRight;

            go.SetActive(false);
            return new CashOutRow { Go = go, Rect = rect, Label = lbl, Value = val };
        }

        private void OnDestroy()
        {
            GameEvents.OnCoinsChanged -= HandleCoinsChanged;
            if (Instance == this) Instance = null;
        }

        public void Show(int clearedRound, int baseReward, int scoreOrOverkillBonus, int pulseBonus, int leftoverPulses, int specialBonus = 0, bool wasBoss = false, bool wasFullClear = false, int extraFreeReroll = 0)
        {
            if (_rootPanel == null) return;
            FlushPendingRewards();

            int protocolFreeReroll = (GameManager.Instance != null && GameManager.Instance.ActiveProtocol == StarterProtocolType.QuantumGambler) ? 1 : 0;
            _freeRerollsRemaining = MetaUpgradeManager.GetFreeRerollsCount() + extraFreeReroll + protocolFreeReroll;
            bool entropyDoubleReroll = GameManager.Instance != null && GameManager.Instance.Round >= 25;
            int baseCost = MetaUpgradeManager.GetInitialRerollCost() * (entropyDoubleReroll ? 2 : 1);
            _currentRerollCost = _freeRerollsRemaining > 0 ? 0 : baseCost;
            _overclockUsedThisVisit = false;
            UpdateRerollButtonUI();
            UpdateOverclockButtonUI();

            _rootPanel.SetActive(true);
            for (int i = 0; i < _cards.Length; i++)
            {
                _cards[i].Mod = null;
                _cards[i].Purchased = true;
                if (_cards[i].Go != null) _cards[i].Go.SetActive(false);
            }
            int totalEarned = baseReward + scoreOrOverkillBonus + pulseBonus + specialBonus;
            _pendingUnpaidCoins = totalEarned;
            string roundTag = wasBoss ? $"BOSS R{clearedRound} SHATTERED!" : (wasFullClear ? $"R{clearedRound} TOTAL ANNIHILATION!" : $"ROUND {clearedRound} CLEAR!");
            _headerText.text = $"{roundTag}   +{totalEarned}$";
            _statusHint.text = "结算能量收益中...";
            HandleCoinsChanged(GameManager.Instance != null ? GameManager.Instance.Coins : 0);

            for (int i = 0; i < 3; i++) _cashOutRows[i].Go.SetActive(false);
            for (int i = 0; i < 4; i++) _cards[i].Go.SetActive(false);
            if (_consumableOfferGo != null) _consumableOfferGo.SetActive(false);

            if (_cashOutRoutine != null) StopCoroutine(_cashOutRoutine);
            _cashOutRoutine = StartCoroutine(CashOutSequenceRoutine(baseReward, scoreOrOverkillBonus, pulseBonus, leftoverPulses, specialBonus, wasBoss, wasFullClear));
        }

        public void Hide()
        {
            if (_cashOutRoutine != null)
            {
                StopCoroutine(_cashOutRoutine);
                _cashOutRoutine = null;
            }
            FlushPendingRewards();
            if (_rootPanel != null) _rootPanel.SetActive(false);
        }

        private void FlushPendingRewards()
        {
            if (_pendingUnpaidCoins > 0)
            {
                int rem = _pendingUnpaidCoins;
                _pendingUnpaidCoins = 0;
                if (GameManager.Instance != null) GameManager.Instance.AddCoins(rem);
            }
        }

        private IEnumerator CashOutSequenceRoutine(int baseReward, int scoreOrOverkillBonus, int pulseBonus, int leftoverPulses, int specialBonus, bool wasBoss, bool wasFullClear)
        {
            string row2Label = wasBoss ? "溢出伤害转化赏金" : "清场能量得分折算";
            string row3Label = wasBoss
                ? $"BOSS 破盾赏金 (+{specialBonus}$) & 剩余 PULSE (x{leftoverPulses})"
                : (wasFullClear
                    ? $"完美全清赏金 (+{specialBonus}$) & 剩余 PULSE (x{leftoverPulses})"
                    : "完美全清赏金（未全清）");
            int row3Amount = pulseBonus + specialBonus;

            string[] labels = { "基础过关赏金", row2Label, row3Label };
            int[] amounts = { baseReward, scoreOrOverkillBonus, row3Amount };
            Color[] valColors =
            {
                new Color(1f, 0.88f, 0.28f, 1f),
                new Color(0.45f, 0.96f, 1f, 1f),
                new Color(0.42f, 1f, 0.68f, 1f)
            };

            yield return new WaitForSecondsRealtime(0.10f);

            for (int r = 0; r < 3; r++)
            {
                CashOutRow row = _cashOutRows[r];
                row.Label.text = labels[r];
                row.Value.text = amounts[r] > 0 ? $"+{amounts[r]} $" : "+0 $";
                row.Value.color = amounts[r] > 0 ? valColors[r] : new Color(0.55f, 0.62f, 0.72f, 0.70f);
                row.Go.SetActive(true);

                if (amounts[r] > 0)
                {
                    int grant = Mathf.Min(amounts[r], _pendingUnpaidCoins);
                    _pendingUnpaidCoins -= grant;
                    if (grant > 0 && GameManager.Instance != null)
                        GameManager.Instance.AddCoins(grant);
                    if (AudioSynthManager.Instance != null)
                        AudioSynthManager.Instance.PlayNodePop(true);
                }
                else if (AudioSynthManager.Instance != null)
                {
                    AudioSynthManager.Instance.PlayUiClick();
                }

                float elapsed = 0f;
                const float popDur = 0.19f;
                while (elapsed < popDur)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / popDur);
                    float s = t < 0.45f
                        ? Mathf.Lerp(0.65f, 1.18f, t / 0.45f)
                        : Mathf.Lerp(1.18f, 1.0f, (t - 0.45f) / 0.55f);
                    row.Rect.localScale = new Vector3(s, s, 1f);
                    yield return null;
                }
                row.Rect.localScale = Vector3.one;
                yield return new WaitForSecondsRealtime(0.05f);
            }

            FlushPendingRewards();
            _statusHint.text = "点击芯片装配或升星（同名自动合成 Mk.II / Mk.III）";
            PopulateOffers(playEntrance: true);
            RollConsumableOffer();
            _cashOutRoutine = null;
        }

        private void PopulateOffers(bool playEntrance)
        {
            int offerCount = (GameManager.Instance != null && GameManager.Instance.ActiveProtocol == StarterProtocolType.HolographicLab) ? 4 : 3;
            List<IWaveMod> offers = ModManager.Instance != null
                ? ModManager.Instance.RollShopOffers(offerCount)
                : new List<IWaveMod>();

            float[] xPos3 = { -180f, 85f, 350f };
            float[] xPos4 = { -262f, -31f, 200f, 431f };
            float cardW = offerCount == 4 ? 214f : 238f;
            float cardH = 300f;

            for (int i = 0; i < 4; i++)
            {
                if (i < offerCount && i < offers.Count)
                {
                    var mod = offers[i];
                    Vector2 pos = new Vector2(offerCount == 4 ? xPos4[i] : xPos3[i], 2f);
                    _cards[i].Rect.anchoredPosition = pos;
                    _cards[i].Rect.sizeDelta = new Vector2(cardW, cardH);
                    _cards[i].Tilt.UpdateRestPosition(pos);

                    bool isEvo = mod.IsEvolution;
                    var curMain = ModManager.Instance != null ? ModManager.Instance.GetEquippedMainWeapon(out _) : null;
                    bool isMainSwitch = !isEvo && mod.IsMainWeapon && curMain != null && curMain.Id != mod.Id;
                    bool isUpgrade = !isEvo && !isMainSwitch && mod.Tier > 1;
                    _cards[i].Mod = mod;
                    _cards[i].Purchased = false;

                    // High-contrast visual separation:
                    // - Evolution Artifacts: Blazing Gold
                    // - Main Weapons (⚔): Fiery Amber-Orange / Crimson-Orange (impossible to confuse with Sub Modules!)
                    // - Sub Modules (◈): Cool Cyan / Gold / Magenta tier colors
                    if (isEvo)
                        _cards[i].Frame.color = new Color(1.00f, 0.78f, 0.20f, 1f);
                    else if (isMainSwitch)
                        _cards[i].Frame.color = mod.IsAdvancedWeapon ? new Color(0.84f, 0.36f, 1.00f, 1f) : new Color(1.00f, 0.44f, 0.16f, 1f);
                    else if (mod.IsAdvancedWeapon)
                        _cards[i].Frame.color = new Color(0.82f, 0.38f, 1.00f, 1f);
                    else if (mod.IsMainWeapon)
                        _cards[i].Frame.color = new Color(1.00f, 0.64f, 0.20f, 1f);
                    else if (mod.Tier >= 7)
                        _cards[i].Frame.color = new Color(0.88f, 0.36f, 1.00f, 1f);
                    else if (mod.Tier >= 4)
                        _cards[i].Frame.color = new Color(0.40f, 0.92f, 0.85f, 1f);
                    else
                        _cards[i].Frame.color = new Color(0.32f, 0.72f, 0.96f, 1f);

                    _cards[i].IconImg.sprite = PixelAssetFactory.GetModIconSprite(mod.Id);
                    _cards[i].IconImg.color = Color.white;
                    _cards[i].TagLabel.text = isEvo
                        ? (mod.IsAdvancedWeapon ? "★ 高阶神器 EVOLUTION" : (mod.IsMainWeapon ? "★ 主武神器 EVOLUTION" : "★ 副武神器 EVOLUTION"))
                        : (isMainSwitch ? (mod.IsAdvancedWeapon ? $"✦ 进阶主武 · 继承{WaveModBase.GetTierLabel(mod.Tier)}" : $"⚔ 替换主武 · 继承{WaveModBase.GetTierLabel(mod.Tier)}")
                        : (mod.IsAdvancedWeapon
                            ? (isUpgrade ? $"✦ 高级主武升级 → {WaveModBase.GetTierLabel(mod.Tier)}" : "✦ 高级主武 ADVANCED")
                        : (mod.IsMainWeapon
                            ? (isUpgrade ? $"⚔ 初级主武升级 → {WaveModBase.GetTierLabel(mod.Tier)}" : "⚔ 初级主武 BASIC")
                            : (isUpgrade ? $"◈ 副模块升级 → {WaveModBase.GetTierLabel(mod.Tier)}" : $"◈ 副模块 [ {mod.ShortTag} ]"))));
                    _cards[i].TagLabel.color = isEvo ? new Color(1f, 0.90f, 0.28f, 1f)
                        : (mod.IsAdvancedWeapon ? new Color(0.88f, 0.48f, 1.00f, 1f)
                        : (isMainSwitch ? new Color(1f, 0.48f, 0.22f, 1f)
                        : (mod.IsMainWeapon ? new Color(1f, 0.74f, 0.26f, 1f)
                        : (mod.Tier >= 7 ? new Color(0.92f, 0.48f, 1f, 1f) : new Color(0.38f, 0.94f, 1f, 1f)))));
                    string titlePrefix = isEvo ? "★ " : (mod.IsAdvancedWeapon ? "✦ " : (mod.IsMainWeapon ? "⚔ " : "◈ "));
                    _cards[i].TitleLabel.text = (isUpgrade || isMainSwitch)
                        ? $"{titlePrefix}{mod.DisplayName} {WaveModBase.GetTierLabel(mod.Tier)}"
                        : $"{titlePrefix}{mod.DisplayName}";

                    string recipeLine = string.IsNullOrEmpty(mod.RecipeHint) ? "" : $"\n<color=#FFD966>{mod.RecipeHint}</color>";
                    _cards[i].DescLabel.supportRichText = true;
                    _cards[i].DescLabel.text = mod.Description + recipeLine;

                    int offerCost = GetOfferCost(mod, isMainSwitch);
                    _cards[i].PriceLabel.text = $"{offerCost} $";
                    _cards[i].PriceLabel.color = new Color(1f, 0.88f, 0.28f, 1f);
                    _cards[i].Tilt.interactable = true;
                    _cards[i].Go.SetActive(true);
                    if (playEntrance) _cards[i].Tilt.PlayEntrance(i * 0.07f);
                }
                else
                {
                    _cards[i].Go.SetActive(false);
                }
            }
        }

        private void RollConsumableOffer()
        {
            if (_consumableOfferGo == null) return;
            _offeredConsumable = ConsumableInfo.RollRandom();
            _consumablePurchased = false;

            Color c = ConsumableInfo.GetColor(_offeredConsumable);
            int cost = ConsumableInfo.GetCost(_offeredConsumable);
            _consumableOfferFrame.color = Color.Lerp(new Color(0.14f, 0.22f, 0.34f, 0.92f), c, 0.38f);
            _consumableOfferTitle.text = $"调谐指令：【{ConsumableInfo.GetTitle(_offeredConsumable)}】";
            _consumableOfferTitle.color = c;
            _consumableOfferDesc.text = ConsumableInfo.GetDesc(_offeredConsumable).Replace("\n", "，");
            _consumableOfferPrice.text = $"购买  {cost} $";
            _consumableOfferPrice.color = new Color(1f, 0.88f, 0.28f, 1f);
            _consumableOfferBtn.interactable = true;
            _consumableOfferGo.SetActive(true);
        }

        private void OnConsumableClicked()
        {
            if (_consumablePurchased || GameManager.Instance == null) return;
            if (!GameManager.Instance.CanAddConsumable)
            {
                _statusHint.text = "调谐指令槽已满（最多携带 2 张）！";
                return;
            }
            int cost = ConsumableInfo.GetCost(_offeredConsumable);
            if (!GameManager.Instance.TrySpendCoins(cost))
            {
                _statusHint.text = "能量币不足！";
                return;
            }

            _consumablePurchased = true;
            _consumableOfferBtn.interactable = false;
            _consumableOfferFrame.color = new Color(0.20f, 0.24f, 0.32f, 0.55f);
            _consumableOfferPrice.text = "已收纳 ✓";
            _consumableOfferPrice.color = new Color(0.35f, 1f, 0.65f, 1f);
            GameManager.Instance.AddConsumable(_offeredConsumable);
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayNodePop(true);
            _statusHint.text = $"已收纳指令【{ConsumableInfo.GetTitle(_offeredConsumable)}】（局内按 1 / 2 释放）！";
        }

        private void OnCardClicked(int idx)
        {
            ref CardSlot slot = ref _cards[idx];
            if (slot.Purchased || slot.Mod == null) return;

            if (ModManager.Instance != null && !ModManager.Instance.CanAcquireMod(slot.Mod))
            {
                _statusHint.text = "Mod 槽位已满（5/5）！可升星或合成双满级神器释放槽位";
                return;
            }

            int mainIdx = -1;
            var curMain = ModManager.Instance != null ? ModManager.Instance.GetEquippedMainWeapon(out mainIdx) : null;
            bool isMainSwitch = !slot.Mod.IsEvolution && slot.Mod.IsMainWeapon && curMain != null && curMain.Id != slot.Mod.Id;
            int offerCost = GetOfferCost(slot.Mod, isMainSwitch);
            if (GameManager.Instance == null || !GameManager.Instance.TrySpendCoins(offerCost))
            {
                _statusHint.text = $"能量币不足（需要 {offerCost}$）！";
                return;
            }

            bool isEvo = slot.Mod.IsEvolution;
            int existingIdx = isEvo
                ? Mathf.Max(0, ModManager.Instance.GetModSlotIndex(slot.Mod.RecipeModA))
                : (isMainSwitch ? mainIdx : ModManager.Instance.GetModSlotIndex(slot.Mod.Id));
            int targetSlotIdx = existingIdx >= 0 ? existingIdx : ModManager.Instance.ActiveMods.Count;
            bool isUpgrade = isEvo || existingIdx >= 0;
            IWaveMod boughtMod = slot.Mod;
            Vector2 startLocalPos = GetCanvasLocalPos(slot.Rect);

            slot.Purchased = true;
            slot.Tilt.interactable = false;
            slot.Frame.color = new Color(0.28f, 0.32f, 0.42f, 0.65f);
            slot.IconImg.color = new Color(0.5f, 0.55f, 0.65f, 0.35f);
            slot.PriceLabel.text = isEvo ? "FUSED ★★" : (isUpgrade ? "UPGRADED ★" : "EQUIPPED ✓");
            slot.PriceLabel.color = (isEvo || isUpgrade) ? new Color(1f, 0.88f, 0.30f, 1f) : new Color(0.35f, 1f, 0.65f, 1f);
            _statusHint.text = isEvo
                ? $"★ 正在双卡融合神器【{boughtMod.DisplayName}】..."
                : (isUpgrade ? $"正在升星合成【{boughtMod.DisplayName} {WaveModBase.GetTierLabel(boughtMod.Tier)}】..." : $"正在嵌合【{boughtMod.DisplayName}】...");

            StartCoroutine(FlyIconToSlotRoutine(boughtMod, startLocalPos, targetSlotIdx, isUpgrade));
        }

        private IEnumerator FlyIconToSlotRoutine(IWaveMod mod, Vector2 startPos, int slotIndex, bool isUpgrade)
        {
            var flyGo = new GameObject("FlyingModChip", typeof(RectTransform), typeof(Image));
            flyGo.layer = 5;
            var fRect = flyGo.GetComponent<RectTransform>();
            fRect.SetParent(_canvasRoot, false);
            fRect.sizeDelta = new Vector2(84f, 84f);
            fRect.anchoredPosition = startPos;

            var fImg = flyGo.GetComponent<Image>();
            fImg.sprite = PixelAssetFactory.GetModIconSprite(mod.Id);
            fImg.color = Color.white;
            fImg.raycastTarget = false;

            RectTransform targetSlotRect = GameHUD.Instance != null ? GameHUD.Instance.GetModSlotRect(slotIndex) : null;
            Vector2 endPos = targetSlotRect != null ? GetCanvasLocalPos(targetSlotRect) : new Vector2(-525f, -140f);
            Vector2 midControl = (startPos + endPos) * 0.5f + new Vector2(0f, 155f);

            const float duration = 0.40f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = t * t * (3f - 2f * t);

                Vector2 a = Vector2.Lerp(startPos, midControl, ease);
                Vector2 b = Vector2.Lerp(midControl, endPos, ease);
                fRect.anchoredPosition = Vector2.Lerp(a, b, ease);

                float scale = Mathf.Lerp(1.12f, 0.46f, ease);
                fRect.localScale = Vector3.one * scale;
                fRect.Rotate(0f, 0f, -380f * Time.unscaledDeltaTime);
                yield return null;
            }

            Destroy(flyGo);

            if (ModManager.Instance != null)
                ModManager.Instance.AddOrUpgradeMod(mod, out _, out _);

            GameEvents.RaiseModTriggered(mod.Id);
            if (JuiceController.Instance != null) JuiceController.Instance.TriggerShake(isUpgrade ? 0.22f : 0.14f);
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayNodePop(true);
            _statusHint.text = isUpgrade
                ? $"★ 已升星合成【{mod.DisplayName} {WaveModBase.GetTierLabel(mod.Tier)}】！"
                : $"已嵌合【{mod.DisplayName}】！";
        }

        private Vector2 GetCanvasLocalPos(RectTransform rt)
        {
            if (rt == null || _canvasRoot == null) return Vector2.zero;
            Vector3 world = rt.TransformPoint(rt.rect.center);
            Vector3 local = _canvasRoot.InverseTransformPoint(world);
            return new Vector2(local.x, local.y);
        }

        private static int GetOfferCost(IWaveMod mod, bool isMainSwitch = false)
        {
            if (mod == null) return 5;
            if (mod.IsEvolution) return mod.Cost + 3;
            if (isMainSwitch) return mod.Cost; // Switching main weapon costs base price while inheriting level!
            return mod.Cost + Mathf.Max(0, mod.Tier - 1);
        }

        private void OnOverclockClicked()
        {
            if (_overclockUsedThisVisit || GameManager.Instance == null || ModManager.Instance == null) return;
            if (ModManager.Instance.ActiveMods.Count == 0)
            {
                _statusHint.text = "请先装备至少 1 张芯片再使用薛定谔超频仪！";
                return;
            }
            if (!GameManager.Instance.TrySpendCoins(2))
            {
                _statusHint.text = "薛定谔超频仪需要 2 能量币！";
                return;
            }

            _overclockUsedThisVisit = true;
            if (ModManager.Instance.TryQuantumOverclock(out string msg, out Color col))
            {
                _statusHint.text = msg;
                _statusHint.color = col;
                if (JuiceController.Instance != null) JuiceController.Instance.TriggerShake(0.20f);
                if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayNodePop(true);
            }
            UpdateOverclockButtonUI();
        }

        private void UpdateOverclockButtonUI()
        {
            if (_overclockBtn == null || _overclockLabel == null) return;
            int pct = ModManager.Instance != null ? Mathf.RoundToInt(ModManager.Instance.CurrentOverclockSuccessRate * 100f) : 50;
            _overclockLabel.text = _overclockUsedThisVisit ? "已超频 ✓" : $"薛定谔超频 2$ ({pct}%)";
            bool canUse = !_overclockUsedThisVisit && GameManager.Instance != null && GameManager.Instance.Coins >= 2;
            _overclockBtn.interactable = canUse;
        }

        private void OnRerollClicked()
        {
            if (GameManager.Instance == null) return;
            if (_currentRerollCost > 0 && !GameManager.Instance.TrySpendCoins(_currentRerollCost))
            {
                _statusHint.text = $"刷新需要 {_currentRerollCost} 能量币！";
                return;
            }
            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlayUiClick();

            if (_freeRerollsRemaining > 0)
            {
                _freeRerollsRemaining--;
                int baseReroll = (GameManager.Instance != null && GameManager.Instance.Round >= 21) ? 6 : 3;
                _currentRerollCost = _freeRerollsRemaining > 0 ? 0 : baseReroll;
            }
            else
            {
                _currentRerollCost++;
            }
            UpdateRerollButtonUI();
            PopulateOffers(playEntrance: true);
            RollConsumableOffer();
        }

        private void UpdateRerollButtonUI()
        {
            if (_rerollLabel != null)
                _rerollLabel.text = _currentRerollCost <= 0 ? "REROLL (FREE)" : $"REROLL ({_currentRerollCost}$)";
            if (_rerollBtn != null && GameManager.Instance != null)
                _rerollBtn.interactable = _currentRerollCost <= 0 || GameManager.Instance.Coins >= _currentRerollCost;
        }

        private void OnNextRoundClicked()
        {
            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlayUiClick();
            Hide();
            if (GameManager.Instance != null)
                GameManager.Instance.StartNextRound();
        }

        private void HandleCoinsChanged(int coins)
        {
            if (_coinText != null)
                _coinText.text = $"ENERGY COINS: {coins} $";
            if (_rerollBtn != null)
                _rerollBtn.interactable = _currentRerollCost <= 0 || coins >= _currentRerollCost;
            UpdateOverclockButtonUI();
        }

        private CardSlot CreateCard(RectTransform parent, int index, Vector2 pos)
        {
            var go = new GameObject($"ShopCard_{index}", typeof(RectTransform), typeof(Image));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(238f, 300f);

            var frame = go.GetComponent<Image>();
            frame.sprite = PixelAssetFactory.CardFrame9SliceSprite;
            frame.type = Image.Type.Simple;
            frame.preserveAspect = false;
            frame.color = Color.white;

            var maskGo = new GameObject("ShimmerMask", typeof(RectTransform), typeof(RectMask2D));
            maskGo.layer = 5;
            var mRect = maskGo.GetComponent<RectTransform>();
            mRect.SetParent(rect, false);
            mRect.anchorMin = Vector2.zero;
            mRect.anchorMax = Vector2.one;
            mRect.offsetMin = new Vector2(14f, 14f);
            mRect.offsetMax = new Vector2(-14f, -14f);

            var shimGo = new GameObject("HolographicShimmer", typeof(RectTransform), typeof(Image));
            shimGo.layer = 5;
            var sRect = shimGo.GetComponent<RectTransform>();
            sRect.SetParent(mRect, false);
            sRect.sizeDelta = new Vector2(350f, 350f);
            var sImg = shimGo.GetComponent<Image>();
            sImg.sprite = PixelAssetFactory.DiagonalShimmerSprite;
            sImg.color = new Color(0.88f, 0.98f, 1f, 0f);
            sImg.raycastTarget = false;

            var pedGo = new GameObject("IconPedestal", typeof(RectTransform), typeof(Image));
            pedGo.layer = 5;
            var pRect = pedGo.GetComponent<RectTransform>();
            pRect.SetParent(rect, false);
            pRect.anchoredPosition = new Vector2(0f, 62f);
            pRect.sizeDelta = new Vector2(80f, 80f);
            var pImg = pedGo.GetComponent<Image>();
            pImg.sprite = PixelAssetFactory.RecessedSlotSprite;
            pImg.type = Image.Type.Simple;
            pImg.color = new Color(0.65f, 0.80f, 0.95f, 0.85f);
            pImg.raycastTarget = false;

            var iconGo = new GameObject("ModArtIcon", typeof(RectTransform), typeof(Image));
            iconGo.layer = 5;
            var iRect = iconGo.GetComponent<RectTransform>();
            iRect.SetParent(pRect, false);
            iRect.sizeDelta = new Vector2(64f, 64f);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.color = Color.white;
            iconImg.raycastTarget = false;

            var tag = CreateText(rect, "Tag", "[ MOD ]", 11, new Vector2(0f, 120f), new Vector2(190f, 18f), Color.cyan);
            var title = CreateText(rect, "Title", "Mod Name", 16, new Vector2(0f, -2f), new Vector2(198f, 24f), Color.white);
            var desc = CreateText(rect, "Desc", "Description", 12, new Vector2(0f, -56f), new Vector2(192f, 68f), new Color(0.84f, 0.91f, 0.98f, 0.95f));
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.verticalOverflow = VerticalWrapMode.Truncate;
            desc.lineSpacing = 1.15f;

            var price = CreateText(rect, "Price", "4 $", 18, new Vector2(0f, -116f), new Vector2(170f, 26f), new Color(1f, 0.88f, 0.25f, 1f));

            var tilt = go.AddComponent<CardTiltInteractable>();
            tilt.Initialize(_uiCamera, pos, sRect, sImg);
            int captured = index;
            tilt.OnClicked += () => OnCardClicked(captured);

            return new CardSlot
            {
                Go = go,
                Rect = rect,
                Frame = frame,
                IconImg = iconImg,
                TagLabel = tag,
                TitleLabel = title,
                DescLabel = desc,
                PriceLabel = price,
                Tilt = tilt
            };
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

        private static Button CreateButton(RectTransform parent, string name, string label, Vector2 pos, Vector2 size, Color color, UnityEngine.Events.UnityAction onClick, out Text labelTxt)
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
            btn.onClick.AddListener(onClick);

            labelTxt = CreateText(rect, "Label", label, 16, Vector2.zero, size, Color.white);
            return btn;
        }
    }
}

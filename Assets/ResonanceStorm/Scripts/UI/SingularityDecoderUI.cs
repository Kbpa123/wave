using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// Post-Elite & Post-Boss Singularity Decoder Roulette (奇点解码器轮盘):
    /// Animated decelerating pointer landing on:
    /// - 60%: +6$~+10$ Cash Jackpot
    /// - 25%: Free Random Mod Chip
    /// - 10%: Free +1 Star Upgrade on an equipped Mod
    /// -  5%: GRAND PRIZE — Permanent Mod Slot Cap +1 (5 -> 6 slots!)
    /// </summary>
    public class SingularityDecoderUI : MonoBehaviour
    {
        public static SingularityDecoderUI Instance { get; private set; }

        private GameObject _rootPanel;
        private Text _wheelSlotTxt;
        private Text _resultTxt;
        private Button _continueBtn;
        private Action _onDone;

        private static readonly string[] WedgeLabels =
        {
            "💰 量子奖金 +3$ ~ +5$",
            "⚡ 免费随机芯片",
            "★ 随机芯片免费升 1 级",
            "👑 超级大奖：MOD 槽位上限 +1"
        };

        private static readonly Color[] WedgeColors =
        {
            new Color(1f, 0.88f, 0.25f, 1f),
            new Color(0.32f, 0.94f, 1f, 1f),
            new Color(1f, 0.45f, 0.96f, 1f),
            new Color(1f, 0.42f, 0.18f, 1f)
        };

        public void Build(RectTransform canvasRoot)
        {
            Instance = this;
            PixelAssetFactory.EnsureInitialized();

            _rootPanel = new GameObject("SingularityDecoderOverlay", typeof(RectTransform), typeof(Image));
            _rootPanel.layer = 5;
            var rootRect = _rootPanel.GetComponent<RectTransform>();
            rootRect.SetParent(canvasRoot, false);
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;
            _rootPanel.GetComponent<Image>().color = new Color(0.018f, 0.024f, 0.055f, 0.90f);

            var cardGo = new GameObject("DecoderCard", typeof(RectTransform), typeof(Image));
            cardGo.layer = 5;
            var cRect = cardGo.GetComponent<RectTransform>();
            cRect.SetParent(rootRect, false);
            cRect.sizeDelta = new Vector2(540f, 320f);
            var cImg = cardGo.GetComponent<Image>();
            cImg.sprite = PixelAssetFactory.CardFrame9SliceSprite;
            cImg.type = Image.Type.Simple;
            cImg.color = new Color(0.95f, 0.85f, 1f, 1f);

            CreateText(cRect, "Title", "SINGULARITY DECODER · 奇点解码轮盘", 22, new Vector2(0f, 112f), new Vector2(490f, 34f), new Color(0.38f, 0.96f, 1f, 1f));
            _wheelSlotTxt = CreateText(cRect, "WheelSlot", "解码中...", 24, new Vector2(0f, 28f), new Vector2(480f, 48f), Color.white);
            _resultTxt = CreateText(cRect, "Result", "", 15, new Vector2(0f, -34f), new Vector2(460f, 44f), new Color(1f, 0.88f, 0.30f, 1f));

            var btnGo = new GameObject("ContinueBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.layer = 5;
            var bRect = btnGo.GetComponent<RectTransform>();
            bRect.SetParent(cRect, false);
            bRect.anchoredPosition = new Vector2(0f, -104f);
            bRect.sizeDelta = new Vector2(220f, 44f);
            var bImg = btnGo.GetComponent<Image>();
            bImg.sprite = PixelAssetFactory.Panel9SliceSprite;
            bImg.type = Image.Type.Sliced;
            bImg.pixelsPerUnitMultiplier = 4.5f;
            bImg.color = new Color(0.26f, 0.92f, 0.72f, 1f);

            _continueBtn = btnGo.GetComponent<Button>();
            _continueBtn.targetGraphic = bImg;
            _continueBtn.onClick.AddListener(OnContinueClicked);
            CreateText(bRect, "Lbl", "收下奖励进商店 ▶", 15, Vector2.zero, new Vector2(200f, 36f), Color.white);

            _rootPanel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ShowAndSpin(Action onComplete)
        {
            if (_rootPanel == null)
            {
                onComplete?.Invoke();
                return;
            }
            _onDone = onComplete;
            _rootPanel.SetActive(true);
            _continueBtn.gameObject.SetActive(false);
            _resultTxt.text = "指针高速旋转中...";
            StartCoroutine(SpinRoutine());
        }

        public void Hide()
        {
            StopAllCoroutines();
            if (_rootPanel != null) _rootPanel.SetActive(false);
        }

        private IEnumerator SpinRoutine()
        {
            // Determine winning outcome by exact v5.0 probabilities (60 / 25 / 10 / 5)
            float roll = UnityEngine.Random.value;
            int winIdx;
            if (roll < 0.60f) winIdx = 0;
            else if (roll < 0.85f) winIdx = 1;
            else if (roll < 0.95f) winIdx = 2;
            else winIdx = 3;

            // Decelerating pointer ticks across wedges
            int totalSteps = 16 + winIdx;
            for (int step = 0; step <= totalSteps; step++)
            {
                int visualIdx = step % WedgeLabels.Length;
                if (step == totalSteps) visualIdx = winIdx;

                _wheelSlotTxt.text = WedgeLabels[visualIdx];
                _wheelSlotTxt.color = WedgeColors[visualIdx];
                _wheelSlotTxt.rectTransform.localScale = Vector3.one * (step == totalSteps ? 1.16f : 1.04f);

                if (AudioSynthManager.Instance != null)
                    AudioSynthManager.Instance.PlayFocusTick();

                float frac = step / (float)totalSteps;
                float delay = Mathf.Lerp(0.04f, 0.22f, frac * frac);
                yield return new WaitForSecondsRealtime(delay);
                _wheelSlotTxt.rectTransform.localScale = Vector3.one;
            }

            ApplyPrize(winIdx);
            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlayRoundWin();
            _continueBtn.gameObject.SetActive(true);
        }

        private void ApplyPrize(int winIdx)
        {
            switch (winIdx)
            {
                case 0: // 60%: +3$ ~ +5$
                    int cash = UnityEngine.Random.Range(3, 6);
                    if (GameManager.Instance != null) GameManager.Instance.AddCoins(cash);
                    _resultTxt.text = $"获得量子奖金 +{cash} $！";
                    break;

                case 1: // 25%: Free Random Sub-Module (NEVER touches or replaces Main Weapon!)
                    if (ModManager.Instance != null)
                    {
                        var offers = ModManager.Instance.RollShopOffers(8);
                        IWaveMod safePick = null;
                        for (int i = 0; i < offers.Count; i++)
                        {
                            var cand = offers[i];
                            if (cand.IsEvolution || cand.IsMainWeapon) continue;
                            if (ModManager.Instance.CanAcquireMod(cand))
                            {
                                safePick = cand;
                                break;
                            }
                        }
                        if (safePick != null)
                        {
                            ModManager.Instance.AddOrUpgradeMod(safePick, out _, out _);
                            _resultTxt.text = $"免费获得副模块【{safePick.DisplayName}】！";
                            return;
                        }
                    }
                    if (GameManager.Instance != null) GameManager.Instance.AddCoins(4);
                    _resultTxt.text = "槽位已满，折算为 +4 $ 奖金！";
                    break;

                case 2: // 10%: Free +1 Star Upgrade
                    if (ModManager.Instance != null && ModManager.Instance.ActiveMods.Count > 0)
                    {
                        var mods = ModManager.Instance.ActiveMods;
                        for (int i = 0; i < mods.Count; i++)
                        {
                            if (!mods[i].IsEvolution && mods[i].Tier < ModManager.MaxBaseTier)
                            {
                                mods[i].Tier++;
                                GameEvents.RaiseModsChanged();
                                _resultTxt.text = $"★ 免费升星！【{mods[i].DisplayName}】升至 {WaveModBase.GetTierLabel(mods[i].Tier)}！";
                                return;
                            }
                        }
                    }
                    if (GameManager.Instance != null) GameManager.Instance.AddCoins(9);
                    _resultTxt.text = "无未满星芯片，折算为 +9 $ 奖金！";
                    break;

                case 3: // 5%: Grand Prize — Permanent Mod Slot Cap +1!
                    if (ModManager.Instance != null && ModManager.Instance.CurrentSlotCap < ModManager.MaxSlots)
                    {
                        ModManager.Instance.ExpandSlotCap();
                        _resultTxt.text = $"👑 超级大奖！MOD 装备槽位永久扩充至 {ModManager.Instance.CurrentSlotCap} 格！";
                    }
                    else
                    {
                        if (GameManager.Instance != null) GameManager.Instance.AddCoins(15);
                        _resultTxt.text = "👑 槽位已达上限，改为发放 +15 $ 超级奖金！";
                    }
                    break;
            }
        }

        private void OnContinueClicked()
        {
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.PlayUiClick();
            Hide();
            var cb = _onDone;
            _onDone = null;
            cb?.Invoke();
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

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ResonanceStorm
{
    /// <summary>
    /// Interactive 3-step hands-on tutorial teaching:
    /// Step 1: Prism chain reaction
    /// Step 2: Dual-wave Constructive Interference (+1x multiplier)
    /// Step 3: Singularity dual-wave clamp detonation (x2 multiplier)
    /// Includes pulsing world-space target markers, auto-retry on miss, and instant Skip.
    /// </summary>
    public class TutorialManager : MonoBehaviour
    {
        public static TutorialManager Instance { get; private set; }

        public bool IsActive { get; private set; }
        public int CurrentStep { get; private set; } // 1, 2, 3

        private bool _stepGoalMet;
        private bool _transitioning;
        private float _retryDelay;
        private readonly List<GameObject> _markers = new List<GameObject>(4);

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            ClearMarkers();
            if (Instance == this) Instance = null;
        }

        public void BeginTutorial()
        {
            StopAllCoroutines();
            IsActive = true;
            _transitioning = false;
            SubscribeEvents();
            LoadStep(1);
        }

        public void SkipTutorial()
        {
            if (!IsActive) return;
            StopAllCoroutines();
            IsActive = false;
            _transitioning = false;
            UnsubscribeEvents();
            ClearMarkers();

            if (GameHUD.Instance != null) GameHUD.Instance.HideTutorialBanner();
            if (GameManager.Instance != null) GameManager.Instance.StartMainRunFromRound1();
        }

        private void SubscribeEvents()
        {
            UnsubscribeEvents();
            GameEvents.OnNodeDestroyed += HandleNodeDestroyed;
            GameEvents.OnWaveIntersect += HandleWaveIntersect;
        }

        private void UnsubscribeEvents()
        {
            GameEvents.OnNodeDestroyed -= HandleNodeDestroyed;
            GameEvents.OnWaveIntersect -= HandleWaveIntersect;
        }

        private void LoadStep(int step, string customHint = null)
        {
            CurrentStep = step;
            _stepGoalMet = false;
            _transitioning = false;
            _retryDelay = 0f;

            ClearMarkers();
            if (WaveManager.Instance != null) WaveManager.Instance.ClearAllWaves();
            if (ModManager.Instance != null) ModManager.Instance.ClearMods();
            if (AudioSynthManager.Instance != null) AudioSynthManager.Instance.ResetCombo();

            if (GameManager.Instance != null)
                GameManager.Instance.PrepareTutorialStep(clicks: step == 1 ? 2 : 3);

            switch (step)
            {
                case 1:
                    SetupStep1(customHint);
                    break;
                case 2:
                    SetupStep2(customHint);
                    break;
                case 3:
                    SetupStep3(customHint);
                    break;
            }
        }

        private static Vector2 ArenaCenter()
        {
            return WaveManager.Instance != null ? WaveManager.Instance.ArenaBounds.center : new Vector2(2.3f, 0f);
        }

        private void SetupStep1(string customHint)
        {
            Vector2 c = ArenaCenter() + new Vector2(0f, -0.3f);
            var layout = new List<(NodeType, Vector2)>
            {
                (NodeType.Prism,  c + new Vector2(0f, 0f)),
                (NodeType.Normal, c + new Vector2(0f, 1.8f)),
                (NodeType.Normal, c + new Vector2(0f, -1.8f)),
                (NodeType.Normal, c + new Vector2(-1.9f, 0f)),
                (NodeType.Normal, c + new Vector2(1.9f, 0f)),
                (NodeType.Normal, c + new Vector2(-2.6f, 1.8f)),
                (NodeType.Normal, c + new Vector2(2.6f, 1.8f)),
                (NodeType.Normal, c + new Vector2(-2.6f, -1.8f)),
                (NodeType.Normal, c + new Vector2(2.6f, -1.8f))
            };
            BoardSpawner.Instance.SpawnCustomBoard(layout);
            SpawnTargetMarker(c + new Vector2(-0.9f, 0f), new Color(0.28f, 1.2f, 1.35f, 1f));

            string desc = customHint ?? "左键点击脉冲标靶释放波纹，击碎青色【分裂棱镜 ◇】引发次级连锁！";
            if (GameHUD.Instance != null)
                GameHUD.Instance.ShowTutorialBanner("教学 1/3 · 波纹与棱镜连锁", desc);
        }

        private void SetupStep2(string customHint)
        {
            Vector2 c = ArenaCenter() + new Vector2(0f, -0.3f);
            var layout = new List<(NodeType, Vector2)>
            {
                (NodeType.Amplifier, c + new Vector2(0f, 1.2f)),
                (NodeType.Amplifier, c + new Vector2(0f, -1.2f)),
                (NodeType.Normal,    c + new Vector2(-1.4f, 0f)),
                (NodeType.Normal,    c + new Vector2(1.4f, 0f)),
                (NodeType.Normal,    c + new Vector2(0f, 0f))
            };
            BoardSpawner.Instance.SpawnCustomBoard(layout);
            SpawnTargetMarker(c + new Vector2(-2.4f, 0f), new Color(1.35f, 1.05f, 0.22f, 1f));
            SpawnTargetMarker(c + new Vector2(2.4f, 0f), new Color(1.35f, 1.05f, 0.22f, 1f));

            string desc = customHint ?? "依次快速点击左右两处标靶，让两道波纹在中央相交触发【相长干涉 +1x】！";
            if (GameHUD.Instance != null)
                GameHUD.Instance.ShowTutorialBanner("教学 2/3 · 双波相长干涉", desc);
        }

        private void SetupStep3(string customHint)
        {
            Vector2 c = ArenaCenter() + new Vector2(0f, -0.3f);
            var layout = new List<(NodeType, Vector2)>
            {
                (NodeType.Singularity, c + new Vector2(0f, 0f)),
                (NodeType.Prism,       c + new Vector2(-2.7f, 0f)),
                (NodeType.Prism,       c + new Vector2(2.7f, 0f)),
                (NodeType.Normal,      c + new Vector2(-1.8f, 2.0f)),
                (NodeType.Normal,      c + new Vector2(1.8f, 2.0f)),
                (NodeType.Normal,      c + new Vector2(-1.8f, -2.0f)),
                (NodeType.Normal,      c + new Vector2(1.8f, -2.0f))
            };
            BoardSpawner.Instance.SpawnCustomBoard(layout);
            SpawnTargetMarker(c + new Vector2(-2.7f, 0f), new Color(1.35f, 0.30f, 1.35f, 1f));
            SpawnTargetMarker(c + new Vector2(2.7f, 0f), new Color(1.35f, 0.30f, 1.35f, 1f));

            string desc = customHint ?? "黑洞会吞噬单道波纹！请快速连续点击左右两处标靶，用【双波同时夹击】引爆黑洞（倍率 ×2）！";
            if (GameHUD.Instance != null)
                GameHUD.Instance.ShowTutorialBanner("教学 3/3 · 黑洞奇点双波夹击", desc);
        }

        private void HandleNodeDestroyed(NodeController node, double score, float mult)
        {
            if (!IsActive || _stepGoalMet) return;

            if (CurrentStep == 1 && node.Type == NodeType.Prism)
            {
                MarkStepComplete("棱镜连锁触发成功！");
            }
            else if (CurrentStep == 3 && node.Type == NodeType.Singularity)
            {
                MarkStepComplete("黑洞奇点夹击引爆成功！准备进入正式回合！");
            }
        }

        private void HandleWaveIntersect(Vector2 point, WaveInstance a, WaveInstance b)
        {
            if (!IsActive || _stepGoalMet) return;

            if (CurrentStep == 2)
            {
                MarkStepComplete("相长干涉触发成功！倍率飙升！");
            }
        }

        private void MarkStepComplete(string successMsg)
        {
            _stepGoalMet = true;
            _transitioning = true;
            ClearMarkers();

            if (GameHUD.Instance != null)
                GameHUD.Instance.ShowTutorialBanner($"教学 {CurrentStep}/3 · 完成 ✓", successMsg);

            if (AudioSynthManager.Instance != null)
                AudioSynthManager.Instance.PlayRoundWin();

            StartCoroutine(AdvanceAfterDelay());
        }

        private IEnumerator AdvanceAfterDelay()
        {
            yield return new WaitForSeconds(1.35f);
            if (!IsActive) yield break;

            if (CurrentStep < 3)
            {
                LoadStep(CurrentStep + 1);
            }
            else
            {
                SkipTutorial();
            }
        }

        private void Update()
        {
            if (!IsActive) return;

            AnimateMarkers();

            if (_transitioning || _stepGoalMet) return;
            if (GameManager.Instance == null || WaveManager.Instance == null) return;

            // Auto-retry if player ran out of clicks and all waves faded without hitting step goal
            if (GameManager.Instance.ClicksRemaining <= 0 && WaveManager.Instance.ActiveWaveCount == 0)
            {
                _retryDelay += Time.deltaTime;
                if (_retryDelay >= 0.65f)
                {
                    string retryMsg = CurrentStep == 3
                        ? "还差一点！单道波纹会被黑洞吸收，请快速连点左右两侧标靶让两道波同时抵达黑洞！"
                        : CurrentStep == 2
                            ? "两道波纹没有及时相交，请更快速地连续点击左右两处标靶！"
                            : "再试一次：直接点击标靶位置引爆青色棱镜！";
                    LoadStep(CurrentStep, retryMsg);
                }
            }
            else
            {
                _retryDelay = 0f;
            }
        }

        private void SpawnTargetMarker(Vector2 pos, Color color)
        {
            var go = new GameObject("TutorialMarker");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(pos.x, pos.y, -0.15f);

            var additiveMat = PixelAssetFactory.CreateVertexColorMaterial(additive: true);
            Sprite retSprite = PixelAssetFactory.CursorReticleSprite != null
                ? PixelAssetFactory.CursorReticleSprite
                : PixelAssetFactory.PixelCrossSprite;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = retSprite;
            sr.sharedMaterial = additiveMat;
            sr.color = color;
            sr.sortingOrder = 22;

            float targetWorld = 1.65f;
            float baseScale = (retSprite != null && retSprite.bounds.size.x > 0.01f)
                ? targetWorld / retSprite.bounds.size.x
                : 1f;
            go.transform.localScale = Vector3.one * baseScale;

            var haloGo = new GameObject("MarkerHalo");
            haloGo.transform.SetParent(go.transform, false);
            var hSr = haloGo.AddComponent<SpriteRenderer>();
            hSr.sprite = PixelAssetFactory.NodeGlowHaloSprite;
            hSr.sharedMaterial = additiveMat;
            Color hc = color;
            hc.a = 0.42f;
            hSr.color = hc;
            hSr.sortingOrder = 21;
            haloGo.transform.localScale = Vector3.one * 0.9f;

            _markers.Add(go);
        }

        private void AnimateMarkers()
        {
            float t = Time.unscaledTime;
            Sprite retSprite = PixelAssetFactory.CursorReticleSprite;
            float baseScale = (retSprite != null && retSprite.bounds.size.x > 0.01f)
                ? 1.65f / retSprite.bounds.size.x
                : 1f;

            for (int i = 0; i < _markers.Count; i++)
            {
                var m = _markers[i];
                if (m == null) continue;
                float pulse = baseScale * (0.88f + 0.20f * Mathf.Sin(t * 5.0f + i * 1.1f));
                m.transform.localScale = new Vector3(pulse, pulse, 1f);
                m.transform.Rotate(0f, 0f, 48f * Time.unscaledDeltaTime);
            }
        }

        private void ClearMarkers()
        {
            for (int i = _markers.Count - 1; i >= 0; i--)
            {
                if (_markers[i] != null) Destroy(_markers[i]);
            }
            _markers.Clear();
        }
    }
}

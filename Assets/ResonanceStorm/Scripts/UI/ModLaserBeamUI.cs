using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// Restrained 0.14s thin neon telemetry laser beam linking Left Console Mod slots to Right Playfield:
    /// - 50% thinner & softer opacity so dense chain reactions never turn into a cluttered white web
    /// - Per-Mod 0.15s cooldown + strict MaxConcurrentBeams = 2 cap
    /// </summary>
    public class ModLaserBeamUI : MonoBehaviour
    {
        private const int PoolSize = 4;
        private const int MaxConcurrentBeams = 2;
        private const float BeamDuration = 0.14f;
        private const float PerModCooldown = 0.15f;

        private struct Beam
        {
            public GameObject Go;
            public RectTransform GlowRect;
            public Image GlowImg;
            public RectTransform CoreRect;
            public Image CoreImg;
            public RectTransform FlareRect;
            public Image FlareImg;
            public Color Accent;
            public float Age;
            public bool Active;
        }

        private Beam[] _pool;
        private readonly Dictionary<string, float> _modCooldowns = new Dictionary<string, float>(8);
        private Camera _worldCam;
        private RectTransform _canvasRect;

        public void Initialize(Camera worldCam, RectTransform canvasRect)
        {
            _worldCam = worldCam;
            _canvasRect = canvasRect;
            PixelAssetFactory.EnsureInitialized();

            _pool = new Beam[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                var go = new GameObject($"ModLaser_{i}", typeof(RectTransform));
                go.layer = 5;
                go.transform.SetParent(transform, false);

                // 50% thinner subtle colored glow beam
                var glowGo = new GameObject("Glow", typeof(RectTransform), typeof(Image));
                glowGo.layer = 5;
                var gRect = glowGo.GetComponent<RectTransform>();
                gRect.SetParent(go.transform, false);
                gRect.pivot = new Vector2(0f, 0.5f);
                var gImg = glowGo.GetComponent<Image>();
                gImg.sprite = PixelAssetFactory.PixelSquareSprite;
                gImg.raycastTarget = false;

                // Ultra-thin 1px core filament
                var coreGo = new GameObject("Core", typeof(RectTransform), typeof(Image));
                coreGo.layer = 5;
                var cRect = coreGo.GetComponent<RectTransform>();
                cRect.SetParent(go.transform, false);
                cRect.pivot = new Vector2(0f, 0.5f);
                var cImg = coreGo.GetComponent<Image>();
                cImg.sprite = PixelAssetFactory.PixelSquareSprite;
                cImg.raycastTarget = false;

                // Compact impact cross spark
                var flareGo = new GameObject("Flare", typeof(RectTransform), typeof(Image));
                flareGo.layer = 5;
                var fRect = flareGo.GetComponent<RectTransform>();
                fRect.SetParent(go.transform, false);
                fRect.sizeDelta = new Vector2(11f, 11f);
                var fImg = flareGo.GetComponent<Image>();
                fImg.sprite = PixelAssetFactory.PixelCrossSprite;
                fImg.raycastTarget = false;

                go.SetActive(false);
                _pool[i] = new Beam
                {
                    Go = go,
                    GlowRect = gRect,
                    GlowImg = gImg,
                    CoreRect = cRect,
                    CoreImg = cImg,
                    FlareRect = fRect,
                    FlareImg = fImg,
                    Active = false
                };
            }

            GameEvents.OnModTriggeredAt += HandleModTriggeredAt;
        }

        private void OnDestroy()
        {
            GameEvents.OnModTriggeredAt -= HandleModTriggeredAt;
        }

        private void HandleModTriggeredAt(string modId, Vector2 worldPos, Color accentColor)
        {
            if (_pool == null || _worldCam == null || _canvasRect == null) return;
            if (GameManager.Instance != null && GameManager.Instance.Phase != GamePhase.Playing) return;

            // Enforce per-Mod 0.15s cooldown
            float now = Time.unscaledTime;
            if (_modCooldowns.TryGetValue(modId, out float nextAllowed) && now < nextAllowed)
                return;

            // Enforce strict MaxConcurrentBeams = 2 cap so playfield stays clean
            int activeCount = 0;
            int freeSlot = -1;
            for (int i = 0; i < PoolSize; i++)
            {
                if (_pool[i].Active) activeCount++;
                else if (freeSlot < 0) freeSlot = i;
            }
            if (activeCount >= MaxConcurrentBeams || freeSlot < 0) return;

            RectTransform slotRect = GameHUD.Instance != null ? GameHUD.Instance.GetModSlotRectById(modId) : null;
            if (slotRect == null) return;

            _modCooldowns[modId] = now + PerModCooldown;

            Vector3 slotWorld = slotRect.TransformPoint(new Vector3(slotRect.rect.xMax, slotRect.rect.center.y, 0f));
            Vector3 startLocal3 = _canvasRect.InverseTransformPoint(slotWorld);
            Vector2 start = new Vector2(startLocal3.x, startLocal3.y);

            Vector3 vp = _worldCam.WorldToViewportPoint(new Vector3(worldPos.x, worldPos.y, 0f));
            Vector2 end = new Vector2(
                (vp.x - 0.5f) * _canvasRect.rect.width,
                (vp.y - 0.5f) * _canvasRect.rect.height
            );

            Vector2 delta = end - start;
            float length = delta.magnitude;
            if (length < 12f) return;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

            ref Beam b = ref _pool[freeSlot];
            b.Active = true;
            b.Age = 0f;
            b.Accent = accentColor;

            b.GlowRect.anchoredPosition = start;
            b.GlowRect.sizeDelta = new Vector2(length, 3.0f);
            b.GlowRect.localRotation = Quaternion.Euler(0f, 0f, angle);

            b.CoreRect.anchoredPosition = start;
            b.CoreRect.sizeDelta = new Vector2(length, 1.0f);
            b.CoreRect.localRotation = Quaternion.Euler(0f, 0f, angle);

            b.FlareRect.anchoredPosition = end;
            b.FlareRect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));
            b.FlareRect.localScale = Vector3.one;

            b.Go.SetActive(true);
            ApplyBeamVisual(ref b, 0f);
        }

        private void Update()
        {
            if (_pool == null) return;
            float dt = Time.unscaledDeltaTime;

            for (int i = 0; i < PoolSize; i++)
            {
                if (!_pool[i].Active) continue;
                ref Beam b = ref _pool[i];
                b.Age += dt;
                if (b.Age >= BeamDuration)
                {
                    b.Active = false;
                    b.Go.SetActive(false);
                    continue;
                }
                ApplyBeamVisual(ref b, b.Age / BeamDuration);
            }
        }

        private static void ApplyBeamVisual(ref Beam b, float t)
        {
            float fade = Mathf.Pow(1f - t, 1.7f);
            b.GlowRect.sizeDelta = new Vector2(b.GlowRect.sizeDelta.x, Mathf.Lerp(3.2f, 0.8f, t));
            b.CoreRect.sizeDelta = new Vector2(b.CoreRect.sizeDelta.x, Mathf.Lerp(1.1f, 0.35f, t));

            Color g = b.Accent;
            g.a = fade * 0.32f; // Subtle restrained glow
            b.GlowImg.color = g;

            b.CoreImg.color = new Color(1f, 1f, 1f, fade * 0.52f);

            Color f = Color.Lerp(b.Accent, Color.white, 0.4f);
            f.a = fade * 0.65f;
            b.FlareImg.color = f;
            b.FlareRect.localScale = Vector3.one * Mathf.Lerp(1.1f, 0.3f, t);
        }
    }
}

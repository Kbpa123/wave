using UnityEngine;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// Vampire-Survivors-style pixel energy shard burst & homing absorption pool:
    /// shards burst radially from detonated nodes, pause briefly, then accelerate
    /// into the Score or Coins counter on the Left Tactical Console, punching its scale on impact.
    /// </summary>
    public class EnergyShardPool : MonoBehaviour
    {
        public static EnergyShardPool Instance { get; private set; }

        private const int PoolSize = 120;

        private struct Shard
        {
            public GameObject Go;
            public RectTransform Rect;
            public Image Img;
            public Vector2 Pos;
            public Vector2 Vel;
            public float Age;
            public float HangTime;
            public float Speed;
            public bool ToCoins;
            public bool Active;
        }

        private Shard[] _pool;
        private int _cursor;
        private Camera _worldCam;
        private RectTransform _canvasRect;
        private RectTransform _scoreTarget;
        private RectTransform _coinsTarget;

        public void Initialize(Camera worldCam, RectTransform canvasRect)
        {
            Instance = this;
            _worldCam = worldCam;
            _canvasRect = canvasRect;
            PixelAssetFactory.EnsureInitialized();

            _pool = new Shard[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                var go = new GameObject($"EnergyShard_{i}", typeof(RectTransform), typeof(Image));
                go.layer = 5;
                var rect = go.GetComponent<RectTransform>();
                rect.SetParent(transform, false);
                rect.sizeDelta = new Vector2(8f, 8f);

                var img = go.GetComponent<Image>();
                img.sprite = PixelAssetFactory.PixelCrossSprite;
                img.raycastTarget = false;
                go.SetActive(false);

                _pool[i] = new Shard { Go = go, Rect = rect, Img = img, Active = false };
            }
        }

        public void BindTargets(RectTransform scoreTarget, RectTransform coinsTarget)
        {
            _scoreTarget = scoreTarget;
            _coinsTarget = coinsTarget;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void EmitShards(Vector2 worldOrigin, Color color, int count, bool toCoins = false)
        {
            if (_pool == null || _worldCam == null || _canvasRect == null) return;

            Vector3 vp = _worldCam.WorldToViewportPoint(new Vector3(worldOrigin.x, worldOrigin.y, 0f));
            Vector2 startLocal = new Vector2(
                (vp.x - 0.5f) * _canvasRect.rect.width,
                (vp.y - 0.5f) * _canvasRect.rect.height
            );

            Color uiCol = new Color(Mathf.Clamp01(color.r), Mathf.Clamp01(color.g), Mathf.Clamp01(color.b), 1f);

            for (int i = 0; i < count; i++)
            {
                ref Shard s = ref Alloc();
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float popSpeed = Random.Range(140f, 320f);

                s.Active = true;
                s.Age = 0f;
                s.HangTime = Random.Range(0.14f, 0.28f);
                s.Speed = Random.Range(680f, 960f);
                s.ToCoins = toCoins;
                s.Pos = startLocal;
                s.Vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * popSpeed;

                s.Img.sprite = (i % 2 == 0) ? PixelAssetFactory.PixelCrossSprite : PixelAssetFactory.PixelSquareSprite;
                s.Img.color = toCoins ? new Color(1f, 0.86f, 0.22f, 1f) : uiCol;
                float size = Random.Range(6f, 10f);
                s.Rect.sizeDelta = new Vector2(size, size);
                s.Rect.anchoredPosition = startLocal;
                s.Go.SetActive(true);
            }
        }

        private void Update()
        {
            if (_pool == null || _canvasRect == null) return;
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            Vector2 scoreGoal = GetTargetLocalPos(_scoreTarget, new Vector2(-525f, 305f));
            Vector2 coinsGoal = GetTargetLocalPos(_coinsTarget, new Vector2(-475f, 130f));

            for (int i = 0; i < PoolSize; i++)
            {
                if (!_pool[i].Active) continue;
                ref Shard s = ref _pool[i];
                s.Age += dt;

                if (s.Age < s.HangTime)
                {
                    // Phase 1: Radial burst with quick drag
                    s.Vel *= Mathf.Exp(-7.5f * dt);
                    s.Pos += s.Vel * dt;
                }
                else
                {
                    // Phase 2: Homing acceleration into Score or Coins counter
                    Vector2 target = s.ToCoins ? coinsGoal : scoreGoal;
                    Vector2 toTarget = target - s.Pos;
                    float dist = toTarget.magnitude;
                    if (dist < 24f || s.Age > 1.8f)
                    {
                        s.Active = false;
                        s.Go.SetActive(false);
                        if (GameHUD.Instance != null)
                        {
                            if (s.ToCoins) GameHUD.Instance.PunchCoinsCounter();
                            else GameHUD.Instance.PunchScoreCounter();
                        }
                        continue;
                    }

                    Vector2 desired = (toTarget / dist) * (s.Speed + (s.Age - s.HangTime) * 1200f);
                    s.Vel = Vector2.Lerp(s.Vel, desired, 1f - Mathf.Exp(-12f * dt));
                    s.Pos += s.Vel * dt;
                }

                s.Rect.anchoredPosition = s.Pos;
                s.Rect.Rotate(0f, 0f, 320f * dt);
            }
        }

        private Vector2 GetTargetLocalPos(RectTransform target, Vector2 fallback)
        {
            if (target == null || _canvasRect == null) return fallback;
            Vector3 worldCenter = target.TransformPoint(target.rect.center);
            Vector3 local = _canvasRect.InverseTransformPoint(worldCenter);
            return new Vector2(local.x, local.y);
        }

        private ref Shard Alloc()
        {
            for (int i = 0; i < PoolSize; i++)
            {
                int idx = (_cursor + i) % PoolSize;
                if (!_pool[idx].Active)
                {
                    _cursor = (idx + 1) % PoolSize;
                    return ref _pool[idx];
                }
            }
            int fallback = _cursor;
            _cursor = (_cursor + 1) % PoolSize;
            return ref _pool[fallback];
        }
    }
}

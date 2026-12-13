using UnityEngine;

namespace ResonanceStorm
{
    /// <summary>
    /// World-space pooled high-energy laser beams firing from outer node detonations
    /// straight into the Central Boss Reactor. Beam thickness & brightness scale with MULT!
    /// </summary>
    public class BossLaserBeamPool : MonoBehaviour
    {
        public static BossLaserBeamPool Instance { get; private set; }

        private const int PoolSize = 18;

        private struct Laser
        {
            public LineRenderer Lr;
            public Color BaseCol;
            public float BaseWidth;
            public float Age;
            public float Life;
            public bool Active;
        }

        private Laser[] _pool;
        private int _cursor;

        private void Awake()
        {
            Instance = this;
            var mat = PixelAssetFactory.CreateVertexColorMaterial(additive: true);
            _pool = new Laser[PoolSize];

            for (int i = 0; i < PoolSize; i++)
            {
                var go = new GameObject($"BossLaser_{i}");
                go.transform.SetParent(transform, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.positionCount = 2;
                lr.sharedMaterial = mat;
                lr.sortingOrder = 23;
                go.SetActive(false);
                _pool[i] = new Laser { Lr = lr, Active = false };
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void FireLaser(Vector2 fromWorld, Vector2 toWorld, float currentMult, Color tint)
        {
            if (_pool == null) return;
            ref Laser l = ref _pool[_cursor];
            _cursor = (_cursor + 1) % PoolSize;

            // Thickness and HDR brightness scale dynamically with current MULT!
            float multT = Mathf.Clamp01((currentMult - 1f) / 40f);
            float width = Mathf.Lerp(0.065f, 0.26f, multT);
            Color hdrCol = Color.Lerp(tint, new Color(1.45f, 0.92f, 0.30f, 1f), multT * 0.65f) * Mathf.Lerp(1.15f, 1.75f, multT);

            l.Active = true;
            l.Age = 0f;
            l.Life = 0.20f;
            l.BaseWidth = width;
            l.BaseCol = hdrCol;

            l.Lr.SetPosition(0, new Vector3(fromWorld.x, fromWorld.y, -0.08f));
            l.Lr.SetPosition(1, new Vector3(toWorld.x, toWorld.y, -0.08f));
            l.Lr.startWidth = width;
            l.Lr.endWidth = width * 1.35f;
            l.Lr.startColor = hdrCol;
            l.Lr.endColor = Color.white * 1.4f;
            l.Lr.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (_pool == null) return;
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < PoolSize; i++)
            {
                if (!_pool[i].Active) continue;
                ref Laser l = ref _pool[i];
                l.Age += dt;
                if (l.Age >= l.Life)
                {
                    l.Active = false;
                    l.Lr.gameObject.SetActive(false);
                    continue;
                }

                float t = l.Age / l.Life;
                float fade = (1f - t) * (1f - t);
                l.Lr.startWidth = l.BaseWidth * fade;
                l.Lr.endWidth = l.BaseWidth * 1.35f * fade;
                Color c = l.BaseCol * fade;
                c.a = fade;
                l.Lr.startColor = c;
                l.Lr.endColor = new Color(fade, fade, fade, fade);
            }
        }
    }
}

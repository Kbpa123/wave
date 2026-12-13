using UnityEngine;

namespace ResonanceStorm
{
    /// <summary>
    /// Pooled 4-frame pixel-art star explosion animator (anim_explode_0..3.png)
    /// paired with lightweight 3D pixel debris sparks & implosion motes.
    /// </summary>
    public class PixelParticlePool : MonoBehaviour
    {
        public static PixelParticlePool Instance { get; private set; }

        private const int ParticlePoolSize = 220;
        private const int ExplosionPoolSize = 48;

        private struct Particle
        {
            public GameObject Go;
            public Transform Tr;
            public SpriteRenderer Sr;
            public Vector3 Velocity;
            public Color BaseColor;
            public float Age;
            public float Life;
            public float StartScale;
            public float Spin;
            public float Drag;
            public bool Active;
        }

        private struct ExplosionAnim
        {
            public GameObject Go;
            public Transform Tr;
            public SpriteRenderer Sr;
            public Color BaseColor;
            public float Age;
            public float Duration;
            public float BaseScale;
            public bool Active;
        }

        private Particle[] _pool;
        private int _cursor;

        private ExplosionAnim[] _explosions;
        private int _expCursor;
        private Sprite[] _expFrames;

        private void Awake()
        {
            Instance = this;
            PixelAssetFactory.EnsureInitialized();
            InitPools();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void InitPools()
        {
            var additiveMat = PixelAssetFactory.CreateVertexColorMaterial(additive: true);
            var spriteMat = PixelAssetFactory.CreateVertexColorMaterial(additive: false);

            // 1. 4-frame pixel star explosion pool
            _expFrames = PixelAssetFactory.ExplosionAnimFrames;
            _explosions = new ExplosionAnim[ExplosionPoolSize];
            for (int i = 0; i < ExplosionPoolSize; i++)
            {
                var go = new GameObject($"StarExplode_{i}");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sharedMaterial = additiveMat;
                sr.sortingOrder = 26;
                go.SetActive(false);
                _explosions[i] = new ExplosionAnim { Go = go, Tr = go.transform, Sr = sr, Active = false };
            }

            // 2. Micro pixel spark debris pool
            _pool = new Particle[ParticlePoolSize];
            for (int i = 0; i < ParticlePoolSize; i++)
            {
                var go = new GameObject($"P_{i}");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = PixelAssetFactory.PixelSquareSprite;
                sr.sharedMaterial = spriteMat;
                sr.sortingOrder = 24;
                go.SetActive(false);
                _pool[i] = new Particle { Go = go, Tr = go.transform, Sr = sr, Active = false };
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // Step 4-frame pixel-art star explosions
            if (_explosions != null && _expFrames != null && _expFrames.Length > 0)
            {
                for (int i = 0; i < ExplosionPoolSize; i++)
                {
                    if (!_explosions[i].Active) continue;
                    ref ExplosionAnim e = ref _explosions[i];
                    e.Age += dt;
                    if (e.Age >= e.Duration)
                    {
                        e.Active = false;
                        e.Go.SetActive(false);
                        continue;
                    }

                    float t = e.Age / e.Duration;
                    int frameIdx = Mathf.Clamp(Mathf.FloorToInt(t * _expFrames.Length), 0, _expFrames.Length - 1);
                    if (_expFrames[frameIdx] != null)
                        e.Sr.sprite = _expFrames[frameIdx];

                    // Subtle pop-expand across the 4 frames + smooth fade on final ember frame
                    float s = e.BaseScale * Mathf.Lerp(0.85f, 1.22f, t);
                    e.Tr.localScale = new Vector3(s, s, 1f);
                    float alpha = t < 0.72f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.72f) / 0.28f);
                    Color c = Color.Lerp(Color.white, e.BaseColor, 0.72f);
                    e.Sr.color = new Color(c.r * alpha, c.g * alpha, c.b * alpha, alpha);
                }
            }

            // Step micro debris particles
            for (int i = 0; i < ParticlePoolSize; i++)
            {
                if (!_pool[i].Active) continue;
                ref Particle p = ref _pool[i];
                p.Age += dt;
                if (p.Age >= p.Life)
                {
                    p.Active = false;
                    p.Go.SetActive(false);
                    continue;
                }

                float t = p.Age / p.Life;
                p.Velocity *= Mathf.Exp(-p.Drag * dt);
                p.Tr.position += p.Velocity * dt;
                if (Mathf.Abs(p.Spin) > 0.01f)
                    p.Tr.Rotate(0f, 0f, p.Spin * dt);

                float scale = Mathf.Lerp(p.StartScale, 0.05f, t * t);
                p.Tr.localScale = new Vector3(scale, scale, 1f);

                Color c = p.BaseColor;
                c.a = Mathf.Clamp01(1f - t * t);
                p.Sr.color = c;
            }
        }

        /// <summary>Plays a crisp 4-frame pixel-art star explosion animation at world position.</summary>
        public void PlayExplosionAnim(Vector2 pos, Color color, float worldSize = 1.85f, float duration = 0.28f)
        {
            if (_explosions == null || _expFrames == null || _expFrames[0] == null) return;

            ref ExplosionAnim e = ref AllocExplosion();
            float spriteW = _expFrames[0].bounds.size.x;
            float baseScale = spriteW > 0.01f ? worldSize / spriteW : 1f;

            e.Active = true;
            e.Age = 0f;
            e.Duration = duration;
            e.BaseScale = baseScale;
            e.BaseColor = color;

            e.Sr.sprite = _expFrames[0];
            e.Sr.color = Color.Lerp(Color.white, color, 0.72f);
            e.Tr.position = new Vector3(pos.x, pos.y, -0.14f);
            e.Tr.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));
            e.Tr.localScale = Vector3.one * (baseScale * 0.85f);
            e.Go.SetActive(true);
        }

        public void EmitBurst(
            Vector2 pos,
            Color color,
            int count,
            float minSpeed = 1.8f,
            float maxSpeed = 6.5f,
            float life = 0.45f,
            float scale = 0.7f,
            bool useCross = false,
            float zPop = 2.8f)
        {
            // Trigger the crafted 4-frame pixel star explosion animation on every node / interference / blast!
            if (useCross || count >= 8)
            {
                float worldSize = count >= 20 ? 3.4f : (useCross ? 2.15f : 1.55f);
                float dur = count >= 20 ? 0.38f : 0.27f;
                PlayExplosionAnim(pos, color, worldSize, dur);
            }

            // Emit compact crisp pixel spark debris around the animated star burst
            int debrisCount = Mathf.Max(3, count / 2);
            for (int i = 0; i < debrisCount; i++)
            {
                ref Particle p = ref Alloc();
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float speed = Random.Range(minSpeed, maxSpeed);

                p.Active = true;
                p.Age = 0f;
                p.Life = life * Random.Range(0.65f, 1.15f);
                p.StartScale = scale * Random.Range(0.55f, 0.95f);
                p.BaseColor = color;
                p.Drag = 3.4f;
                p.Spin = Random.Range(-140f, 140f);
                p.Velocity = new Vector3(
                    Mathf.Cos(angle) * speed,
                    Mathf.Sin(angle) * speed,
                    -Random.Range(0.3f, zPop)
                );

                p.Sr.sprite = PixelAssetFactory.PixelSquareSprite;
                p.Sr.color = color;
                p.Tr.position = new Vector3(pos.x, pos.y, -0.1f);
                p.Tr.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                p.Tr.localScale = new Vector3(p.StartScale, p.StartScale, 1f);
                p.Go.SetActive(true);
            }
        }

        /// <summary>Faint short-lived cyan ionization mote left behind as the cursor glides across the arena.</summary>
        public void EmitIonTrail(Vector2 pos)
        {
            if (_pool == null) return;
            ref Particle p = ref Alloc();
            p.Active = true;
            p.Age = 0f;
            p.Life = 0.24f;
            p.StartScale = Random.Range(0.24f, 0.36f);
            p.BaseColor = new Color(0.32f, 0.92f, 1.00f, 0.34f);
            p.Drag = 4.5f;
            p.Spin = Random.Range(-60f, 60f);
            p.Velocity = new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(-0.45f, 0.45f), 0f);

            p.Sr.sprite = PixelAssetFactory.PixelSquareSprite;
            p.Sr.color = p.BaseColor;
            p.Tr.position = new Vector3(pos.x, pos.y, -0.05f);
            p.Tr.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));
            p.Tr.localScale = Vector3.one * p.StartScale;
            p.Go.SetActive(true);
        }

        public void EmitImplosion(Vector2 target, Color color, int count, float startRadius = 2.2f, float life = 0.32f, float particleScale = 0.55f)
        {
            for (int i = 0; i < count; i++)
            {
                ref Particle p = ref Alloc();
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float r = startRadius * Random.Range(0.70f, 1.05f);
                Vector2 start = target + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
                Vector2 vel = (target - start) / Mathf.Max(0.08f, life);

                p.Active = true;
                p.Age = 0f;
                p.Life = life * Random.Range(0.82f, 1.05f);
                p.StartScale = particleScale * Random.Range(0.78f, 1.15f);
                p.BaseColor = color;
                p.Drag = 0.15f;
                p.Spin = 180f;
                p.Velocity = new Vector3(vel.x, vel.y, 0f);

                p.Sr.sprite = PixelAssetFactory.PixelSquareSprite;
                p.Sr.color = color;
                p.Tr.position = new Vector3(start.x, start.y, -0.04f);
                p.Tr.localScale = new Vector3(p.StartScale, p.StartScale, 1f);
                p.Go.SetActive(true);
            }
        }

        private ref Particle Alloc()
        {
            for (int i = 0; i < ParticlePoolSize; i++)
            {
                int idx = (_cursor + i) % ParticlePoolSize;
                if (!_pool[idx].Active)
                {
                    _cursor = (idx + 1) % ParticlePoolSize;
                    return ref _pool[idx];
                }
            }
            int fallback = _cursor;
            _cursor = (_cursor + 1) % ParticlePoolSize;
            return ref _pool[fallback];
        }

        private ref ExplosionAnim AllocExplosion()
        {
            for (int i = 0; i < ExplosionPoolSize; i++)
            {
                int idx = (_expCursor + i) % ExplosionPoolSize;
                if (!_explosions[idx].Active)
                {
                    _expCursor = (idx + 1) % ExplosionPoolSize;
                    return ref _explosions[idx];
                }
            }
            int fallback = _expCursor;
            _expCursor = (_expCursor + 1) % ExplosionPoolSize;
            return ref _explosions[fallback];
        }
    }
}

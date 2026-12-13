using UnityEngine;

namespace ResonanceStorm
{
    /// <summary>
    /// Diegetic cursor reticle (cursor_reticle.png) with:
    /// 1. 3 segmented cyan light arcs showing remaining PULSES
    /// 2. Razor-thin 1px dashed wave radius preview circle matching the exact visible size of a clicked wave
    /// 3. Real-time white lock-on bracket highlighting on every node inside that wave range
    /// </summary>
    public class DiegeticCursorRing : MonoBehaviour
    {
        public Camera targetCamera;
        public float reticleWorldSize = 1.05f;
        public float arcRadius = 0.72f;

        private const int MaxSegments = 3;
        private const int PreviewDashCount = 48;

        private Transform _reticleTr;
        private SpriteRenderer _reticleSr;
        private Transform _arcGroup;
        private SpriteRenderer[] _arcSprites;

        private Transform _previewRingTr;
        private MeshRenderer _previewMeshRenderer;

        private int _clicksRemaining = 3;
        private Vector2 _lastTrailPos;
        private bool _hasTrailPos;

        private void Awake()
        {
            PixelAssetFactory.EnsureInitialized();
            BuildVisuals();
        }

        private void OnEnable()
        {
            GameEvents.OnClicksChanged += HandleClicksChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnClicksChanged -= HandleClicksChanged;
            ClearAllNodeTargets();
        }

        private void BuildVisuals()
        {
            var additiveMat = PixelAssetFactory.CreateVertexColorMaterial(additive: true);

            // 1. Inner pixel-art reticle sprite
            var retGo = new GameObject("CursorReticleSprite");
            retGo.transform.SetParent(transform, false);
            _reticleTr = retGo.transform;
            _reticleSr = retGo.AddComponent<SpriteRenderer>();
            Sprite retSprite = PixelAssetFactory.CursorReticleSprite != null
                ? PixelAssetFactory.CursorReticleSprite
                : PixelAssetFactory.PixelCircleSprite;
            _reticleSr.sprite = retSprite;
            _reticleSr.sharedMaterial = additiveMat;
            _reticleSr.sortingOrder = 30;
            _reticleSr.color = new Color(0.45f, 1.05f, 1.25f, 0.78f);

            float scale = (retSprite != null && retSprite.bounds.size.x > 0.01f)
                ? reticleWorldSize / retSprite.bounds.size.x
                : 1f;
            _reticleTr.localScale = new Vector3(scale, scale, 1f);

            // 2. Outer 3 segmented cyan arc sprites (one per PULSE)
            Sprite arcSprite = CreateArcSegmentSprite();
            var groupGo = new GameObject("PulseArcGroup");
            groupGo.transform.SetParent(transform, false);
            _arcGroup = groupGo.transform;
            _arcSprites = new SpriteRenderer[MaxSegments];

            float arcScale = (arcRadius * 2.25f) / arcSprite.bounds.size.x;
            for (int i = 0; i < MaxSegments; i++)
            {
                var arcGo = new GameObject($"PulseArc_{i}");
                arcGo.transform.SetParent(_arcGroup, false);
                arcGo.transform.localRotation = Quaternion.Euler(0f, 0f, i * 120f);
                arcGo.transform.localScale = Vector3.one * arcScale;

                var sr = arcGo.AddComponent<SpriteRenderer>();
                sr.sprite = arcSprite;
                sr.sharedMaterial = additiveMat;
                sr.sortingOrder = 31;
                _arcSprites[i] = sr;
            }

            // 3. Razor-thin 1px dashed unit-radius Mesh circle (scales cleanly without ever bloating line width!)
            BuildThinPreviewCircle();
            UpdateArcColors();
        }

        private void BuildThinPreviewCircle()
        {
            var prevGo = new GameObject("WavePreviewRing", typeof(MeshFilter), typeof(MeshRenderer));
            prevGo.transform.SetParent(transform, false);
            prevGo.transform.localPosition = new Vector3(0f, 0f, 0.15f);
            _previewRingTr = prevGo.transform;

            var verts = new Vector3[PreviewDashCount * 2];
            var cols = new Color[PreviewDashCount * 2];
            var indices = new int[PreviewDashCount * 2];
            Color col = new Color(0.35f, 0.92f, 1.00f, 0.34f);

            float stepRad = (Mathf.PI * 2f) / PreviewDashCount;
            float dashRad = stepRad * 0.52f;

            for (int i = 0; i < PreviewDashCount; i++)
            {
                float a0 = i * stepRad;
                float a1 = a0 + dashRad;
                int v = i * 2;
                verts[v] = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f);
                verts[v + 1] = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f);
                cols[v] = col;
                cols[v + 1] = col;
                indices[v] = v;
                indices[v + 1] = v + 1;
            }

            var mesh = new Mesh { name = "ThinWavePreviewCircle" };
            mesh.vertices = verts;
            mesh.colors = cols;
            mesh.SetIndices(indices, MeshTopology.Lines, 0);
            mesh.RecalculateBounds();

            prevGo.GetComponent<MeshFilter>().sharedMesh = mesh;
            _previewMeshRenderer = prevGo.GetComponent<MeshRenderer>();
            _previewMeshRenderer.sharedMaterial = PixelAssetFactory.CreateVertexColorMaterial(additive: false);
            _previewMeshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _previewMeshRenderer.receiveShadows = false;
            _previewMeshRenderer.sortingOrder = 19;
        }

        private static Sprite CreateArcSegmentSprite()
        {
            const int size = 96;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels(new Color[size * size]);
            float c = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (Mathf.Abs(d - 42f) > 2.4f) continue;

                    float deg = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    if (deg < 0f) deg += 360f;
                    if (deg >= 12f && deg <= 108f)
                    {
                        float edgeFade = Mathf.Clamp01(1f - Mathf.Abs(d - 42f) / 2.4f);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, edgeFade));
                    }
                }
            }
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Matches the exact visible peak radius of a primary wave spawned on click.</summary>
        private float GetEffectiveWaveRadius()
        {
            float baseR = ModManager.Instance != null ? ModManager.Instance.GetBasePulseRadius() : 3.0f;
            float maxR = baseR * MetaUpgradeManager.WaveRadiusMultiplier;
            if (ModManager.Instance != null)
            {
                if (ModManager.Instance.IsPrimaryBurstMicro())
                {
                    float weavePreview = 1f + (ModManager.Instance.GetWaveRadiusScalePreview() - 1f) * 0.25f;
                    maxR = 1.85f * weavePreview;
                }
                else
                {
                    maxR *= ModManager.Instance.GetWaveRadiusScalePreview();
                }
            }
            if (GameManager.Instance != null)
            {
                if (GameManager.Instance.IsHarmonicBoostArmed) maxR *= 1.30f;
                if (GameManager.Instance.IsCapacitorCharged) maxR *= 1.25f;
            }
            // Real waves smoothly dissolve over the last 20% of expansion; 0.80 matches actual visible wave size
            return maxR * 0.80f;
        }

        private void HandleClicksChanged(int remaining, int max)
        {
            _clicksRemaining = remaining;
            UpdateArcColors();
        }

        private void UpdateArcColors()
        {
            if (_arcSprites == null) return;
            Color lit = new Color(0.28f, 1.25f, 1.45f, 0.95f);
            Color spent = new Color(0.14f, 0.22f, 0.34f, 0.14f);
            for (int i = 0; i < _arcSprites.Length; i++)
                _arcSprites[i].color = i < _clicksRemaining ? lit : spent;
        }

        private void ClearAllNodeTargets()
        {
            var nodes = BoardSpawner.ActiveNodes;
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i] != null) nodes[i].SetTargeted(false);
        }

        private void Update()
        {
            bool playing = GameManager.Instance != null && GameManager.Instance.Phase == GamePhase.Playing;
            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            Vector2 world = cam != null ? GameManager.ScreenToWorld2D(cam, GameManager.GetMouseScreenPosition()) : Vector2.zero;

            bool inArena = playing && (WaveManager.Instance == null || world.x >= WaveManager.Instance.ArenaBounds.xMin - 0.35f);
            bool showPreview = inArena && _clicksRemaining > 0;

            if (_reticleSr != null) _reticleSr.enabled = inArena;
            if (_previewMeshRenderer != null) _previewMeshRenderer.enabled = showPreview;
            if (_arcSprites != null)
            {
                for (int i = 0; i < _arcSprites.Length; i++)
                    _arcSprites[i].enabled = inArena;
            }

            if (!inArena || cam == null)
            {
                _hasTrailPos = false;
                ClearAllNodeTargets();
                return;
            }

            transform.position = new Vector3(world.x, world.y, -0.25f);

            // Emit faint ionization trail motes as the cursor moves across the quantum field
            if (!_hasTrailPos)
            {
                _lastTrailPos = world;
                _hasTrailPos = true;
            }
            else if (Vector2.SqrMagnitude(world - _lastTrailPos) >= 0.28f * 0.28f)
            {
                _lastTrailPos = world;
                if (PixelParticlePool.Instance != null)
                    PixelParticlePool.Instance.EmitIonTrail(world);
            }

            float dt = Time.unscaledDeltaTime;
            _reticleTr.Rotate(0f, 0f, 32f * dt);
            _arcGroup.Rotate(0f, 0f, -24f * dt);

            float previewR = GetEffectiveWaveRadius();
            if (_previewRingTr != null)
            {
                // Unit-radius mesh scaled directly to previewR keeps the line razor-thin 1px!
                _previewRingTr.localScale = new Vector3(previewR, previewR, 1f);
                _previewRingTr.Rotate(0f, 0f, 8f * dt);
            }

            var nodes = BoardSpawner.ActiveNodes;
            float rSq = previewR * previewR;
            for (int i = 0; i < nodes.Count; i++)
            {
                var n = nodes[i];
                if (n == null || !n.IsAlive) continue;
                bool targeted = showPreview && Vector2.SqrMagnitude(n.Position2D - world) <= rSq;
                n.SetTargeted(targeted);
            }
        }
    }
}

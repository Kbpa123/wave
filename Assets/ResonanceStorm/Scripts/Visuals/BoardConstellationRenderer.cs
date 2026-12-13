using System.Collections.Generic;
using UnityEngine;

namespace ResonanceStorm
{
    /// <summary>
    /// Draws subtle 15% opacity dashed constellation energy chords connecting nearby alive nodes,
    /// with interactive "guitar-string plucking": gliding the mouse across any chord vibrates it
    /// laterally, ignites a brief cyan highlight, and plays a delicate micro-pluck harmonic.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class BoardConstellationRenderer : MonoBehaviour
    {
        public float maxLinkDistance = 4.25f;
        public float dashLength = 0.18f;
        public float gapLength = 0.16f;
        public float chordZ = 0.55f;

        private struct PluckState
        {
            public float Amplitude;
            public float Phase;
            public float Cooldown;
        }

        private Mesh _mesh;
        private readonly List<Vector3> _verts = new List<Vector3>(640);
        private readonly List<Color> _cols = new List<Color>(640);
        private readonly List<int> _indices = new List<int>(640);
        private readonly Dictionary<ulong, PluckState> _plucks = new Dictionary<ulong, PluckState>(64);
        private readonly List<ulong> _keysScratch = new List<ulong>(64);

        private Vector2 _prevCursorWorld;
        private bool _hasPrevCursor;

        private void Awake()
        {
            PixelAssetFactory.EnsureInitialized();
            _mesh = new Mesh { name = "NodeConstellationChords" };
            _mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = _mesh;

            var mr = GetComponent<MeshRenderer>();
            mr.sharedMaterial = PixelAssetFactory.CreateVertexColorMaterial(additive: false);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sortingOrder = -2;
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;

            // Decay active string pluck vibrations
            if (_plucks.Count > 0)
            {
                _keysScratch.Clear();
                foreach (var k in _plucks.Keys) _keysScratch.Add(k);
                for (int i = 0; i < _keysScratch.Count; i++)
                {
                    ulong key = _keysScratch[i];
                    var st = _plucks[key];
                    st.Amplitude = Mathf.MoveTowards(st.Amplitude, 0f, 0.95f * dt);
                    st.Phase += 42f * dt;
                    st.Cooldown = Mathf.Max(0f, st.Cooldown - dt);
                    if (st.Amplitude <= 0.002f && st.Cooldown <= 0f)
                        _plucks.Remove(key);
                    else
                        _plucks[key] = st;
                }
            }

            // Track cursor world position & speed for string-pluck detection
            Camera cam = Camera.main;
            Vector2 cursorWorld = Vector2.zero;
            float cursorSpeed = 0f;
            bool playing = GameManager.Instance == null || GameManager.Instance.Phase == GamePhase.Playing;
            if (playing && cam != null)
            {
                cursorWorld = GameManager.ScreenToWorld2D(cam, GameManager.GetMouseScreenPosition());
                if (_hasPrevCursor && dt > 0.0001f)
                    cursorSpeed = Vector2.Distance(cursorWorld, _prevCursorWorld) / dt;
                _prevCursorWorld = cursorWorld;
                _hasPrevCursor = true;
            }
            else
            {
                _hasPrevCursor = false;
            }

            _verts.Clear();
            _cols.Clear();
            _indices.Clear();

            var nodes = BoardSpawner.ActiveNodes;
            int count = nodes.Count;
            if (count >= 2 && playing)
            {
                float maxDistSq = maxLinkDistance * maxLinkDistance;
                float step = dashLength + gapLength;
                float scroll = (Time.time * 0.35f) % step;

                for (int i = 0; i < count; i++)
                {
                    var a = nodes[i];
                    if (a == null || !a.IsAlive) continue;
                    Vector2 pa = a.Position2D;

                    for (int j = i + 1; j < count; j++)
                    {
                        var b = nodes[j];
                        if (b == null || !b.IsAlive) continue;
                        Vector2 pb = b.Position2D;

                        Vector2 delta = pb - pa;
                        float distSq = delta.sqrMagnitude;
                        if (distSq > maxDistSq || distSq < 0.04f) continue;

                        float dist = Mathf.Sqrt(distSq);
                        Vector2 dir = delta / dist;
                        Vector2 perp = new Vector2(-dir.y, dir.x);

                        ulong pairKey = MakePairKey(a.NodeId, b.NodeId);
                        _plucks.TryGetValue(pairKey, out PluckState pluck);

                        // Pluck chord when cursor glides across it!
                        if (cursorSpeed > 1.4f && pluck.Cooldown <= 0f)
                        {
                            float proj = Vector2.Dot(cursorWorld - pa, dir);
                            if (proj > 0.45f && proj < dist - 0.45f)
                            {
                                Vector2 closest = pa + dir * proj;
                                if (Vector2.SqrMagnitude(cursorWorld - closest) <= 0.38f * 0.38f)
                                {
                                    pluck.Amplitude = Mathf.Clamp(0.18f + cursorSpeed * 0.008f, 0.18f, 0.34f);
                                    pluck.Phase = 0f;
                                    pluck.Cooldown = 0.28f;
                                    _plucks[pairKey] = pluck;
                                    if (AudioSynthManager.Instance != null)
                                        AudioSynthManager.Instance.PlayStringPluck();
                                }
                            }
                        }

                        float pluckGlow = Mathf.Clamp01(pluck.Amplitude * 3.5f);
                        float fade = Mathf.Clamp01(1f - (dist / maxLinkDistance));
                        float alpha = Mathf.Lerp(0.15f * (0.45f + 0.55f * fade), 0.72f, pluckGlow);

                        Color baseCyan = new Color(0.28f, 0.88f, 1f, alpha);
                        Color colA = Color.Lerp(baseCyan, new Color(a.ThemeColor.r, a.ThemeColor.g, a.ThemeColor.b, alpha), 0.35f);
                        Color colB = Color.Lerp(baseCyan, new Color(b.ThemeColor.r, b.ThemeColor.g, b.ThemeColor.b, alpha), 0.35f);
                        if (pluckGlow > 0.01f)
                        {
                            Color hot = new Color(0.70f, 0.98f, 1f, alpha);
                            colA = Color.Lerp(colA, hot, pluckGlow * 0.7f);
                            colB = Color.Lerp(colB, hot, pluckGlow * 0.7f);
                        }

                        float dStart = 0.55f + scroll;
                        float dEnd = dist - 0.55f;
                        float vib = pluck.Amplitude * Mathf.Sin(pluck.Phase);

                        for (float d = dStart; d < dEnd; d += step)
                        {
                            float segEnd = Mathf.Min(d + dashLength, dEnd);
                            if (segEnd - d < 0.04f) continue;

                            float t0 = d / dist;
                            float t1 = segEnd / dist;
                            float bend0 = Mathf.Sin(t0 * Mathf.PI) * vib;
                            float bend1 = Mathf.Sin(t1 * Mathf.PI) * vib;

                            Vector2 p0 = pa + dir * d + perp * bend0;
                            Vector2 p1 = pa + dir * segEnd + perp * bend1;

                            int vIdx = _verts.Count;
                            _verts.Add(new Vector3(p0.x, p0.y, chordZ));
                            _verts.Add(new Vector3(p1.x, p1.y, chordZ));
                            _cols.Add(Color.Lerp(colA, colB, t0));
                            _cols.Add(Color.Lerp(colA, colB, t1));
                            _indices.Add(vIdx);
                            _indices.Add(vIdx + 1);
                        }
                    }
                }
            }

            _mesh.Clear();
            if (_verts.Count > 0)
            {
                _mesh.SetVertices(_verts);
                _mesh.SetColors(_cols);
                _mesh.SetIndices(_indices, MeshTopology.Lines, 0);
                _mesh.RecalculateBounds();
            }
        }

        private static ulong MakePairKey(int idA, int idB)
        {
            uint min = (uint)Mathf.Min(idA, idB);
            uint max = (uint)Mathf.Max(idA, idB);
            return ((ulong)min << 32) | max;
        }
    }
}

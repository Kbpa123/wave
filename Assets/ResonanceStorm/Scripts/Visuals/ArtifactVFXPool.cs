using System.Collections;
using UnityEngine;

namespace ResonanceStorm
{
    /// <summary>
    /// Bespoke animated super-weapon VFX spectacles for the 5 Legendary Evolution Artifacts:
    /// 1. EvoInfiniteCavity  (HOLO★): Dimensional Holo-Fold octagonal prism collapse & rebound
    /// 2. EvoGatlingStorm    (GATL★): Curved golden orbital homing tracer + rotating target lock crosshair
    /// 3. EvoSingularityHeart(SING★): Artificial Black Hole Genesis eclipse + spiral accretion + star burst
    /// 4. EvoSupernovaPrism  (NOVA★): Orbital Sky-Beam ion pillar + counter-rotating prism starburst ring
    /// 5. EvoFinalSymphony   (SYMP★): Triple-beam starburst muzzle sigil + 3-way golden charge wings
    /// </summary>
    public class ArtifactVFXPool : MonoBehaviour
    {
        public static ArtifactVFXPool Instance { get; private set; }

        private Material _addMat;
        private Material _stdMat;

        public static ArtifactVFXPool EnsureInstance()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("ArtifactVFXPool");
            return go.AddComponent<ArtifactVFXPool>();
        }

        private void Awake()
        {
            Instance = this;
            PixelAssetFactory.EnsureInitialized();
            _addMat = PixelAssetFactory.CreateVertexColorMaterial(additive: true);
            _stdMat = PixelAssetFactory.CreateVertexColorMaterial(additive: false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // =====================================================================
        // 1. 【超维全息腔 (HOLO★)】 — Dimensional Holo-Fold Matrix
        // =====================================================================
        public void PlayHoloFoldVFX(Vector2 center)
        {
            StartCoroutine(HoloFoldRoutine(center));
        }

        private IEnumerator HoloFoldRoutine(Vector2 center)
        {
            Color mag = new Color(1.45f, 0.35f, 1.40f, 1f);
            Color cyan = new Color(0.32f, 1.30f, 1.55f, 1f);

            var root = new GameObject("VFX_HoloFold");
            root.transform.SetParent(transform, false);
            root.transform.position = new Vector3(center.x, center.y, -0.06f);

            var outerPoly = CreatePolygonLR(root.transform, "OuterOct", 8, 2.2f, 0.11f, mag, 20);
            var innerPoly = CreatePolygonLR(root.transform, "InnerDia", 4, 1.4f, 0.08f, cyan, 21);
            var crossH = CreateLineLR(root.transform, "RiftA", 0.07f, Color.white, 22);
            var crossV = CreateLineLR(root.transform, "RiftB", 0.07f, mag, 22);

            const float dur = 0.48f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);

                // Phase 1 (0..0.32): rapid dimensional fold inward -> Phase 2 (0.32..1): violent rebound outward!
                float scale = t < 0.32f
                    ? Mathf.Lerp(1.65f, 0.25f, t / 0.32f)
                    : Mathf.Lerp(0.25f, 2.35f, 1f - Mathf.Pow(1f - (t - 0.32f) / 0.68f, 2.2f));
                float alpha = 1f - Mathf.Pow(t, 1.8f);

                outerPoly.transform.localScale = Vector3.one * scale;
                outerPoly.transform.Rotate(0f, 0f, 180f * Time.deltaTime);
                innerPoly.transform.localScale = Vector3.one * (scale * 0.85f);
                innerPoly.transform.Rotate(0f, 0f, -260f * Time.deltaTime);

                outerPoly.startColor = outerPoly.endColor = new Color(mag.r, mag.g, mag.b, alpha);
                innerPoly.startColor = innerPoly.endColor = new Color(cyan.r, cyan.g, cyan.b, alpha);

                float arm = scale * 1.9f;
                crossH.SetPosition(0, new Vector3(-arm, -arm * 0.6f, 0f));
                crossH.SetPosition(1, new Vector3( arm,  arm * 0.6f, 0f));
                crossV.SetPosition(0, new Vector3(-arm,  arm * 0.6f, 0f));
                crossV.SetPosition(1, new Vector3( arm, -arm * 0.6f, 0f));
                crossH.startColor = crossH.endColor = new Color(1f, 1f, 1f, alpha * 0.9f);
                crossV.startColor = crossV.endColor = new Color(mag.r, mag.g, mag.b, alpha * 0.85f);

                yield return null;
            }
            Destroy(root);
        }

        // =====================================================================
        // 2. 【量子机枪风暴 (GATL★)】 — Curved Golden Homing Tracer + Lock Crosshair
        // =====================================================================
        public void PlayGatlingHomingVFX(Vector2 from, Vector2 to)
        {
            StartCoroutine(GatlingHomingRoutine(from, to));
        }

        private IEnumerator GatlingHomingRoutine(Vector2 from, Vector2 to)
        {
            Color gold = new Color(1.60f, 1.15f, 0.22f, 1f);
            Vector2 mid = (from + to) * 0.5f;
            Vector2 perp = Vector2.Perpendicular((to - from).normalized);
            float curveSign = Random.value > 0.5f ? 1f : -1f;
            Vector2 ctrl = mid + perp * (Vector2.Distance(from, to) * 0.28f * curveSign);

            var root = new GameObject("VFX_GatlingHoming");
            root.transform.SetParent(transform, false);

            var arcGo = new GameObject("HomingArc");
            arcGo.transform.SetParent(root.transform, false);
            var lr = arcGo.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.sharedMaterial = _addMat;
            lr.sortingOrder = 21;
            const int segs = 14;
            lr.positionCount = segs;
            for (int i = 0; i < segs; i++)
            {
                float u = i / (float)(segs - 1);
                Vector2 p = (1f - u) * (1f - u) * from + 2f * (1f - u) * u * ctrl + u * u * to;
                lr.SetPosition(i, new Vector3(p.x, p.y, -0.07f));
            }

            // Spinning golden lock-on bracket at target
            var lockGo = new GameObject("TargetLock");
            lockGo.transform.SetParent(root.transform, false);
            lockGo.transform.position = new Vector3(to.x, to.y, -0.08f);
            var lockSr = lockGo.AddComponent<SpriteRenderer>();
            lockSr.sprite = PixelAssetFactory.TargetLockBracketSprite;
            lockSr.sharedMaterial = _addMat;
            lockSr.sortingOrder = 22;

            const float dur = 0.30f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float fade = 1f - t * t;
                lr.startWidth = 0.04f * fade;
                lr.endWidth = 0.16f * fade;
                lr.startColor = new Color(1f, 0.72f, 0.18f, fade * 0.45f);
                lr.endColor = new Color(1.6f, 1.35f, 0.45f, fade);

                float lockScale = Mathf.Lerp(1.65f, 0.55f, t);
                lockGo.transform.localScale = Vector3.one * lockScale;
                lockGo.transform.Rotate(0f, 0f, 360f * Time.deltaTime);
                lockSr.color = new Color(gold.r, gold.g, gold.b, fade);
                yield return null;
            }
            Destroy(root);
        }

        // =====================================================================
        // 3. 【链式奇点核心 (SING★)】 — Artificial Black Hole Genesis Eclipse
        // =====================================================================
        public void PlaySingularityGenesisVFX(Vector2 center)
        {
            StartCoroutine(SingularityGenesisRoutine(center));
        }

        private IEnumerator SingularityGenesisRoutine(Vector2 center)
        {
            Color violet = new Color(1.45f, 0.24f, 1.25f, 1f);
            var root = new GameObject("VFX_SingularityGenesis");
            root.transform.SetParent(transform, false);
            root.transform.position = new Vector3(center.x, center.y, -0.07f);

            var coreGo = new GameObject("EventHorizon");
            coreGo.transform.SetParent(root.transform, false);
            var coreSr = coreGo.AddComponent<SpriteRenderer>();
            coreSr.sprite = PixelAssetFactory.SingularityCoreSprite;
            coreSr.sharedMaterial = _stdMat;
            coreSr.sortingOrder = 21;

            var ringGo = new GameObject("AccretionSpiral");
            ringGo.transform.SetParent(root.transform, false);
            var ringSr = ringGo.AddComponent<SpriteRenderer>();
            ringSr.sprite = PixelAssetFactory.SingularityRingSprite;
            ringSr.sharedMaterial = _addMat;
            ringSr.sortingOrder = 22;

            var starPoly = CreatePolygonLR(root.transform, "GenesisStar", 6, 2.4f, 0.12f, violet, 23);

            const float dur = 0.58f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float fade = 1f - Mathf.Pow(t, 2.0f);

                float coreScale = t < 0.35f ? Mathf.Lerp(0.15f, 2.1f, t / 0.35f) : Mathf.Lerp(2.1f, 0.05f, (t - 0.35f) / 0.65f);
                coreGo.transform.localScale = Vector3.one * coreScale;
                coreSr.color = new Color(1f, 1f, 1f, fade);

                ringGo.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, 3.6f, t);
                ringGo.transform.Rotate(0f, 0f, -540f * Time.deltaTime);
                ringSr.color = new Color(violet.r, violet.g, violet.b, fade);

                starPoly.transform.localScale = Vector3.one * Mathf.Lerp(2.2f, 0.1f, t);
                starPoly.transform.Rotate(0f, 0f, 240f * Time.deltaTime);
                starPoly.startColor = starPoly.endColor = new Color(1f, 0.82f, 1f, fade);

                yield return null;
            }
            Destroy(root);
        }

        // =====================================================================
        // 4. 【超新星折射阵 (NOVA★)】 — Orbital Sky-Beam Ion Pillar + Starburst Ring
        // =====================================================================
        public void PlaySupernovaDropVFX(Vector2 target)
        {
            StartCoroutine(SupernovaDropRoutine(target));
        }

        private IEnumerator SupernovaDropRoutine(Vector2 target)
        {
            Color iceCyan = new Color(0.35f, 1.38f, 1.65f, 1f);
            var root = new GameObject("VFX_SupernovaDrop");
            root.transform.SetParent(transform, false);

            var pillar = CreateLineLR(root.transform, "SkyPillar", 0.52f, iceCyan, 21);
            pillar.useWorldSpace = true;
            pillar.SetPosition(0, new Vector3(target.x, target.y + 11.5f, -0.07f));
            pillar.SetPosition(1, new Vector3(target.x, target.y, -0.07f));

            var corePillar = CreateLineLR(root.transform, "SkyPillarCore", 0.18f, Color.white, 22);
            corePillar.useWorldSpace = true;
            corePillar.SetPosition(0, new Vector3(target.x, target.y + 11.5f, -0.08f));
            corePillar.SetPosition(1, new Vector3(target.x, target.y, -0.08f));

            var sigilRoot = new GameObject("ImpactSigil");
            sigilRoot.transform.SetParent(root.transform, false);
            sigilRoot.transform.position = new Vector3(target.x, target.y, -0.07f);
            var hexA = CreatePolygonLR(sigilRoot.transform, "HexA", 6, 1.9f, 0.10f, iceCyan, 22);
            var hexB = CreatePolygonLR(sigilRoot.transform, "HexB", 6, 1.3f, 0.08f, Color.white, 23);

            if (PixelParticlePool.Instance != null)
                PixelParticlePool.Instance.EmitBurst(target, iceCyan, 20, 2.4f, 8.2f, 0.45f, 0.85f, useCross: true);

            const float dur = 0.46f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float fade = 1f - t * t;

                pillar.startWidth = pillar.endWidth = 0.65f * fade;
                corePillar.startWidth = corePillar.endWidth = 0.22f * fade;
                pillar.startColor = pillar.endColor = new Color(iceCyan.r, iceCyan.g, iceCyan.b, fade);
                corePillar.startColor = corePillar.endColor = new Color(1f, 1f, 1f, fade);

                float s = Mathf.Lerp(0.35f, 2.2f, 1f - Mathf.Pow(1f - t, 2f));
                hexA.transform.localScale = Vector3.one * s;
                hexA.transform.Rotate(0f, 0f, 220f * Time.deltaTime);
                hexB.transform.localScale = Vector3.one * (s * 0.78f);
                hexB.transform.Rotate(0f, 0f, -300f * Time.deltaTime);
                hexA.startColor = hexA.endColor = new Color(iceCyan.r, iceCyan.g, iceCyan.b, fade);
                hexB.startColor = hexB.endColor = new Color(1f, 1f, 1f, fade);

                yield return null;
            }
            Destroy(root);
        }

        // =====================================================================
        // 5. 【终末狂想曲 (SYMP★)】 — Triple-Beam Starburst Muzzle Sigil
        // =====================================================================
        public void PlayStarburstChargeVFX(Vector2 origin, Vector2 aimDir)
        {
            StartCoroutine(StarburstChargeRoutine(origin, aimDir));
        }

        private IEnumerator StarburstChargeRoutine(Vector2 origin, Vector2 aimDir)
        {
            Color amber = new Color(1.60f, 0.78f, 0.20f, 1f);
            var root = new GameObject("VFX_StarburstMuzzle");
            root.transform.SetParent(transform, false);
            root.transform.position = new Vector3(origin.x, origin.y, -0.08f);

            var ringOuter = CreatePolygonLR(root.transform, "MuzzleRing", 12, 1.35f, 0.10f, amber, 22);
            var ringInner = CreatePolygonLR(root.transform, "MuzzleTri", 3, 0.85f, 0.08f, Color.white, 23);

            float baseAng = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
            ringInner.transform.rotation = Quaternion.Euler(0f, 0f, baseAng);

            if (PixelParticlePool.Instance != null)
                PixelParticlePool.Instance.EmitBurst(origin, amber, 18, 2.2f, 7.0f, 0.35f, 0.68f, useCross: true);

            const float dur = 0.42f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float fade = 1f - t * t;
                float s = Mathf.Lerp(0.45f, 1.85f, 1f - Mathf.Pow(1f - t, 2.2f));

                ringOuter.transform.localScale = Vector3.one * s;
                ringOuter.transform.Rotate(0f, 0f, 320f * Time.deltaTime);
                ringOuter.startColor = ringOuter.endColor = new Color(amber.r, amber.g, amber.b, fade);

                ringInner.transform.localScale = Vector3.one * (s * 1.15f);
                ringInner.startColor = ringInner.endColor = new Color(1f, 0.96f, 0.82f, fade);

                yield return null;
            }
            Destroy(root);
        }

        // =====================================================================
        // 6. 【太初创世波 (GEN★)】 — Primordial Genesis Golden Mandala + Star Beams
        // =====================================================================
        public void PlayPrimordialGenesisVFX(Vector2 center)
        {
            StartCoroutine(PrimordialGenesisRoutine(center));
        }

        private IEnumerator PrimordialGenesisRoutine(Vector2 center)
        {
            Color gold = new Color(1.70f, 1.45f, 0.52f, 1f);
            var root = new GameObject("VFX_PrimordialGenesis");
            root.transform.SetParent(transform, false);
            root.transform.position = new Vector3(center.x, center.y, -0.08f);

            var outerSun = CreatePolygonLR(root.transform, "GenesisSun", 12, 2.8f, 0.14f, gold, 22);
            var innerStar = CreatePolygonLR(root.transform, "GenesisCore", 6, 1.8f, 0.10f, Color.white, 23);
            var beamH = CreateLineLR(root.transform, "SunRayH", 0.12f, Color.white, 24);
            var beamV = CreateLineLR(root.transform, "SunRayV", 0.12f, gold, 24);

            if (PixelParticlePool.Instance != null)
                PixelParticlePool.Instance.EmitBurst(center, gold, 30, 3.0f, 11.0f, 0.60f, 1.15f, useCross: true, zPop: 4.5f);

            const float dur = 0.62f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float fade = 1f - Mathf.Pow(t, 1.8f);
                float s = Mathf.Lerp(0.30f, 3.1f, 1f - Mathf.Pow(1f - t, 2.2f));

                outerSun.transform.localScale = Vector3.one * s;
                outerSun.transform.Rotate(0f, 0f, 150f * Time.deltaTime);
                outerSun.startColor = outerSun.endColor = new Color(gold.r, gold.g, gold.b, fade);

                innerStar.transform.localScale = Vector3.one * (s * 0.85f);
                innerStar.transform.Rotate(0f, 0f, -240f * Time.deltaTime);
                innerStar.startColor = innerStar.endColor = new Color(1f, 1f, 1f, fade);

                float arm = s * 2.4f;
                beamH.SetPosition(0, new Vector3(-arm, 0f, 0f));
                beamH.SetPosition(1, new Vector3( arm, 0f, 0f));
                beamV.SetPosition(0, new Vector3(0f, -arm, 0f));
                beamV.SetPosition(1, new Vector3(0f,  arm, 0f));
                beamH.startColor = beamH.endColor = new Color(1f, 1f, 1f, fade * 0.95f);
                beamV.startColor = beamV.endColor = new Color(gold.r, gold.g, gold.b, fade * 0.90f);

                yield return null;
            }
            Destroy(root);
        }

        // =====================================================================
        // 7. ★【超立方共振阵 (TESS★)】 — 4D Hypercube Nested Square Unfold VFX
        // =====================================================================
        public void PlayTesseractUnfoldVFX(Vector2 center)
        {
            StartCoroutine(TesseractUnfoldRoutine(center));
        }

        private IEnumerator TesseractUnfoldRoutine(Vector2 center)
        {
            Color violet = new Color(0.95f, 0.45f, 1.65f, 1f);
            Color cyan   = new Color(0.32f, 1.45f, 1.70f, 1f);
            var root = new GameObject("VFX_TesseractUnfold");
            root.transform.SetParent(transform, false);
            root.transform.position = new Vector3(center.x, center.y, -0.09f);

            var outerSq = CreatePolygonLR(root.transform, "OuterSquare", 4, 2.2f, 0.12f, cyan, 23);
            outerSq.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var innerSq = CreatePolygonLR(root.transform, "InnerSquare", 4, 1.35f, 0.10f, violet, 24);
            var struts = new LineRenderer[4];
            for (int i = 0; i < 4; i++)
                struts[i] = CreateLineLR(root.transform, $"Strut_{i}", 0.065f, Color.white, 22);

            if (PixelParticlePool.Instance != null)
                PixelParticlePool.Instance.EmitBurst(center, violet, 24, 2.5f, 8.8f, 0.48f, 0.95f, useCross: true);

            const float dur = 0.58f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float fade = 1f - Mathf.Pow(t, 1.7f);
                float s = Mathf.Lerp(0.35f, 2.65f, 1f - Mathf.Pow(1f - t, 2.4f));

                outerSq.transform.localScale = Vector3.one * s;
                outerSq.startColor = outerSq.endColor = new Color(cyan.r, cyan.g, cyan.b, fade);

                innerSq.transform.localScale = Vector3.one * (s * 0.72f);
                innerSq.transform.Rotate(0f, 0f, 210f * Time.deltaTime);
                innerSq.startColor = innerSq.endColor = new Color(violet.r, violet.g, violet.b, fade);

                float angBase = innerSq.transform.localEulerAngles.z * Mathf.Deg2Rad;
                for (int i = 0; i < 4; i++)
                {
                    float oa = (45f + i * 90f) * Mathf.Deg2Rad;
                    float ia = angBase + i * Mathf.PI * 0.5f;
                    Vector3 p0 = new Vector3(Mathf.Cos(oa) * 2.2f * s, Mathf.Sin(oa) * 2.2f * s, 0f);
                    Vector3 p1 = new Vector3(Mathf.Cos(ia) * 1.35f * s * 0.72f, Mathf.Sin(ia) * 1.35f * s * 0.72f, 0f);
                    struts[i].SetPosition(0, p0);
                    struts[i].SetPosition(1, p1);
                    struts[i].startColor = struts[i].endColor = new Color(1f, 0.92f, 1f, fade * 0.85f);
                }

                yield return null;
            }
            Destroy(root);
        }

        // =====================================================================
        // 8. ★【星穹竖琴 (HARP★)】 — 5 Parallel Golden Harmonic Overtone Strings
        // =====================================================================
        public void PlayCelestialHarpVFX(Vector2 a, Vector2 b)
        {
            StartCoroutine(CelestialHarpRoutine(a, b));
        }

        private IEnumerator CelestialHarpRoutine(Vector2 a, Vector2 b)
        {
            Color gold = new Color(1.65f, 1.32f, 0.36f, 1f);
            Vector2 mid = (a + b) * 0.5f;
            Vector2 dir = (b - a).normalized;
            Vector2 perp = new Vector2(-dir.y, dir.x);

            var root = new GameObject("VFX_CelestialHarp");
            root.transform.SetParent(transform, false);
            root.transform.position = new Vector3(0f, 0f, -0.10f);

            var strings = new LineRenderer[5];
            for (int i = 0; i < 5; i++)
                strings[i] = CreateLineLR(root.transform, $"HarpStr_{i}", i == 2 ? 0.11f : 0.065f, gold, 24);

            if (PixelParticlePool.Instance != null)
            {
                for (int k = 0; k < 5; k++)
                    PixelParticlePool.Instance.EmitBurst(Vector2.Lerp(a, b, k / 4f), gold, 7, 1.4f, 4.8f, 0.35f, 0.65f, useCross: true);
            }

            const float dur = 0.54f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float fade = 1f - t * t;

                for (int i = 0; i < 5; i++)
                {
                    float off = (i - 2) * (0.25f + t * 0.62f);
                    float vib = Mathf.Sin(elapsed * (42f + i * 8f)) * 0.08f * fade;
                    Vector2 p0 = a + perp * (off + vib);
                    Vector2 p1 = b + perp * (off - vib);
                    strings[i].SetPosition(0, new Vector3(p0.x, p0.y, 0f));
                    strings[i].SetPosition(1, new Vector3(p1.x, p1.y, 0f));
                    strings[i].startColor = strings[i].endColor = new Color(gold.r, gold.g, gold.b, fade * (i == 2 ? 1f : 0.78f));
                }
                yield return null;
            }
            Destroy(root);
        }

        // =====================================================================
        // 9. ★【双星日冕轮 (CORN★)】 — Triple Solar Corona Halo + 6 Flare Spikes
        // =====================================================================
        public void PlayBinaryCoronaVFX(Vector2 center, float loopRadius)
        {
            StartCoroutine(BinaryCoronaRoutine(center, loopRadius));
        }

        private IEnumerator BinaryCoronaRoutine(Vector2 center, float loopRadius)
        {
            Color solar = new Color(1.65f, 0.88f, 0.20f, 1f);
            var root = new GameObject("VFX_BinaryCorona");
            root.transform.SetParent(transform, false);
            root.transform.position = new Vector3(center.x, center.y, -0.09f);

            var halo = CreatePolygonLR(root.transform, "CoronaHalo", 24, Mathf.Max(1.4f, loopRadius * 0.45f), 0.11f, solar, 22);
            var spikes = new LineRenderer[6];
            for (int i = 0; i < 6; i++)
                spikes[i] = CreateLineLR(root.transform, $"Flare_{i}", 0.075f, Color.white, 23);

            if (PixelParticlePool.Instance != null)
                PixelParticlePool.Instance.EmitBurst(center, solar, 22, 2.2f, 7.6f, 0.45f, 0.88f, useCross: true);

            const float dur = 0.65f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float fade = 1f - Mathf.Pow(t, 1.6f);
                float s = Mathf.Lerp(0.45f, 1.55f, t);

                halo.transform.localScale = Vector3.one * s;
                halo.transform.Rotate(0f, 0f, 160f * Time.deltaTime);
                halo.startColor = halo.endColor = new Color(solar.r, solar.g, solar.b, fade);

                float rot = elapsed * 4.2f;
                for (int i = 0; i < 6; i++)
                {
                    float a = rot + i * (Mathf.PI / 3f);
                    Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    spikes[i].SetPosition(0, d * (0.4f * s));
                    spikes[i].SetPosition(1, d * (2.3f * s));
                    spikes[i].startColor = spikes[i].endColor = new Color(1f, 0.90f, 0.45f, fade * 0.90f);
                }
                yield return null;
            }
            Destroy(root);
        }

        // =====================================================================
        // Procedural LineRenderer Geometry Helpers
        // =====================================================================
        private LineRenderer CreatePolygonLR(Transform parent, string name, int sides, float radius, float width, Color col, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.sharedMaterial = _addMat;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.startColor = col;
            lr.endColor = col;
            lr.sortingOrder = order;
            lr.positionCount = sides;
            for (int i = 0; i < sides; i++)
            {
                float ang = (i / (float)sides) * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(Mathf.Cos(ang) * radius, Mathf.Sin(ang) * radius, 0f));
            }
            return lr;
        }

        private LineRenderer CreateLineLR(Transform parent, string name, float width, Color col, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.sharedMaterial = _addMat;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.startColor = col;
            lr.endColor = col;
            lr.sortingOrder = order;
            lr.positionCount = 2;
            return lr;
        }
    }
}

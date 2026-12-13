using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace ResonanceStorm
{
    /// <summary>
    /// Zero-setup runtime bootstrap for Resonance Storm Demo.
    /// Automatically configures Orthographic Main Camera, Perspective UI Overlay Camera,
    /// URP Bloom Volume, 3D Elastic Weave Grid, Managers, and HUD on Play.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        private static bool _bootstrapped;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBoot()
        {
            if (_bootstrapped) return;
            if (FindFirstObjectByType<GameBootstrap>() != null) return;

            var root = new GameObject("ResonanceStorm_Root");
            root.AddComponent<GameBootstrap>();
        }

        private void Awake()
        {
            if (_bootstrapped)
            {
                Destroy(gameObject);
                return;
            }
            _bootstrapped = true;

            // Unlock smooth 60~120 FPS on Android & PC (Unity defaults Android to 30 FPS!)
            QualitySettings.vSyncCount = 0;
            int hz = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
            Application.targetFrameRate = Mathf.Clamp(hz >= 60 ? hz : 60, 60, 120);

            GameEvents.ClearAll();
            PixelAssetFactory.EnsureInitialized();
            BuildDemoWorld();
        }

        private RenderTexture _pixelRT;

        private void OnDestroy()
        {
            _bootstrapped = false;
            GameEvents.ClearAll();
            if (_pixelRT != null)
            {
                _pixelRT.Release();
                Destroy(_pixelRT);
                _pixelRT = null;
            }
        }

        private void BuildDemoWorld()
        {
            // 1. Create aspect-matched crisp HDR pixel-art RenderTexture (540p vertical = exact 2x on 1080p phones, zero 20:9 stretch!)
            float screenAspect = Screen.height > 0 ? Mathf.Clamp((float)Screen.width / Screen.height, 1.5f, 2.35f) : (16f / 9f);
            int rtH = 540;
            int rtW = Mathf.Clamp(Mathf.RoundToInt(rtH * screenAspect), 810, 1280);
            _pixelRT = new RenderTexture(rtW, rtH, 24, RenderTextureFormat.DefaultHDR)
            {
                name = "ResonancePixelViewportRT",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 1
            };
            _pixelRT.Create();

            // 2. Setup Orthographic World Camera rendering into the crisp Pixel RT + Perspective Display/UI Camera
            Camera mainCam = SetupMainCamera(_pixelRT);
            Camera uiCam = SetupDisplayAndUICamera();

            // 3. Setup URP Global Volume with Neon Bloom + Vignette + Link-Time Chromatic Aberration
            SetupGlobalBloomVolume(out Bloom globalBloom, out Vignette globalVignette, out ChromaticAberration globalChroma);

            // 4. Ensure EventSystem (compatible with New Input System & Legacy Input)
            EnsureEventSystem();

            // 5. Core Systems (move non-visual gizmo-bearing objects off-screen so Game View Gizmos never obstruct play)
            var juice = CreateChild<JuiceController>("JuiceController");
            juice.BindCamera(mainCam);
            juice.BindPostProcess(globalBloom, globalVignette, globalChroma);

            var audioMgr = CreateChild<AudioSynthManager>("AudioSynthManager");
            audioMgr.transform.position = new Vector3(0f, 100f, 0f);

            CreateChild<PixelParticlePool>("PixelParticlePool");

            var weave = CreateChild<WeaveGridRenderer>("WeaveGridRenderer");
            weave.transform.position = Vector3.zero;

            var waveMgr = CreateChild<WaveManager>("WaveManager");
            // Right 80% full-height arena (leaving left 20% for sculpted Balatro-style tactical console)
            float halfH = mainCam.orthographicSize;
            float halfW = halfH * ((float)rtW / rtH);
            float leftConsoleRightX = -halfW + (halfW * 2f) * 0.202f;
            float arenaXMin = leftConsoleRightX + 0.50f;
            float arenaXMax = halfW - 0.72f;
            float arenaYMin = -halfH + 0.62f;
            float arenaYMax = halfH - 0.62f;
            waveMgr.ArenaBounds = new Rect(arenaXMin, arenaYMin, arenaXMax - arenaXMin, arenaYMax - arenaYMin);

            weave.InitializePolarCenter(waveMgr.ArenaBounds.center);

            var backdrop = CreateChild<BackdropRenderer>("BackdropRenderer");
            backdrop.Initialize(mainCam, waveMgr.ArenaBounds);

            var worldTelemetry = CreateChild<WorldMonitorTelemetry>("WorldMonitorTelemetry");
            worldTelemetry.Initialize(mainCam, waveMgr.ArenaBounds);

            CreateChild<BoardSpawner>("BoardSpawner");
            CreateChild<BossReactorController>("BossReactorController");
            CreateChild<BossLaserBeamPool>("BossLaserBeamPool");
            CreateChild<BoardConstellationRenderer>("BoardConstellationRenderer");
            CreateChild<ModManager>("ModManager");
            CreateChild<TutorialManager>("TutorialManager");

            var cursorRing = CreateChild<DiegeticCursorRing>("DiegeticCursorRing");
            cursorRing.targetCamera = mainCam;

            var gameMgr = CreateChild<GameManager>("GameManager");
            gameMgr.mainCamera = mainCam;

            // 6. Screen Space - Camera Canvas (displays the crisp Point-filtered 640x360 world RT + 3D tilted pixel UI)
            var canvasGo = new GameObject("ResonanceHUD_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.layer = 5;
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = uiCam;
            canvas.planeDistance = 10f;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = screenAspect > 1.85f ? 1f : 0.5f;

            var canvasRect = canvasGo.GetComponent<RectTransform>();

            // Fullscreen pixel-art viewport display at the bottom of the UI stack
            var viewGo = new GameObject("PixelViewportDisplay", typeof(RectTransform), typeof(RawImage));
            viewGo.layer = 5;
            var viewRect = viewGo.GetComponent<RectTransform>();
            viewRect.SetParent(canvasRect, false);
            viewRect.anchorMin = Vector2.zero;
            viewRect.anchorMax = Vector2.one;
            viewRect.offsetMin = Vector2.zero;
            viewRect.offsetMax = Vector2.zero;
            var viewRaw = viewGo.GetComponent<RawImage>();
            viewRaw.texture = _pixelRT;
            viewRaw.raycastTarget = false;

            var hud = canvasGo.AddComponent<GameHUD>();
            hud.Build(canvasRect, mainCam, uiCam);
            SetLayerRecursively(canvasGo, 5);

            // 7. Open on the animated Title Screen
            gameMgr.ShowTitleScreen();
        }

        private static void SetLayerRecursively(GameObject obj, int layer)
        {
            obj.layer = layer;
            foreach (Transform child in obj.transform)
                SetLayerRecursively(child.gameObject, layer);
        }

        private Camera SetupMainCamera(RenderTexture pixelRT)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }

            // Disable any default directional lights or skybox glare for deep dark fabric tone
            RenderSettings.skybox = null;
            RenderSettings.ambientLight = new Color(0.05f, 0.06f, 0.1f, 1f);
            var existingLights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < existingLights.Length; i++)
                existingLights[i].gameObject.SetActive(false);

            cam.orthographic = true;
            cam.orthographicSize = 7.5f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.transform.rotation = Quaternion.identity;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.025f, 0.030f, 0.050f, 1f);
            cam.cullingMask = ~(1 << 5); // Everything except UI layer
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            cam.targetTexture = pixelRT;
            cam.depth = -1f;

            var urpData = cam.GetUniversalAdditionalCameraData();
            urpData.renderType = CameraRenderType.Base;
            urpData.renderPostProcessing = true;
            urpData.antialiasing = AntialiasingMode.None;
            return cam;
        }

        private Camera SetupDisplayAndUICamera()
        {
            var uiCamGo = new GameObject("UI_3D_Camera");
            uiCamGo.transform.SetParent(transform, false);
            uiCamGo.transform.position = new Vector3(0f, 0f, -10f);

            var uiCam = uiCamGo.AddComponent<Camera>();
            uiCam.orthographic = false;
            uiCam.fieldOfView = 35f;
            uiCam.clearFlags = CameraClearFlags.SolidColor;
            uiCam.backgroundColor = new Color(0.020f, 0.025f, 0.045f, 1f);
            uiCam.cullingMask = 1 << 5; // UI layer (including the fullscreen 640x360 PixelViewportDisplay)
            uiCam.nearClipPlane = 0.1f;
            uiCam.farClipPlane = 50f;
            uiCam.depth = 0f;

            var uiUrpData = uiCam.GetUniversalAdditionalCameraData();
            uiUrpData.renderType = CameraRenderType.Base;
            uiUrpData.renderPostProcessing = false;
            uiUrpData.antialiasing = AntialiasingMode.None;
            return uiCam;
        }

        private void SetupGlobalBloomVolume(out Bloom bloom, out Vignette vignette, out ChromaticAberration chroma)
        {
            var volGo = new GameObject("GlobalBloomVolume");
            volGo.transform.SetParent(transform, false);
            volGo.transform.position = new Vector3(0f, 100f, 0f);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.72f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 1.15f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.70f;
            bloom.maxIterations.overrideState = true;
            bloom.maxIterations.value = Application.isMobilePlatform ? 4 : 6;
            bloom.highQualityFiltering.overrideState = true;
            bloom.highQualityFiltering.value = !Application.isMobilePlatform;

            vignette = profile.Add<Vignette>(true);
            vignette.color.overrideState = true;
            vignette.color.value = new Color(0.01f, 0.015f, 0.04f, 1f);
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.42f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.52f;

            chroma = profile.Add<ChromaticAberration>(true);
            chroma.intensity.overrideState = true;
            chroma.intensity.value = 0f;

            vol.profile = profile;
        }

        private static void EnsureEventSystem()
        {
            var es = FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                var esGo = new GameObject("EventSystem");
                es = esGo.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
                esGo.AddComponent<InputSystemUIInputModule>();
#else
                esGo.AddComponent<StandaloneInputModule>();
#endif
            }
            es.transform.position = new Vector3(0f, 100f, 0f);
        }

        private T CreateChild<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }
    }
}

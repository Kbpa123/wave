using UnityEngine;
using UnityEngine.UI;

namespace ResonanceStorm
{
    /// <summary>
    /// 3D & Pixel-Shader driven living instrument controller for the Left Tactical Console:
    /// 1. Chassis 3D Shader (ConsoleChassis3D): live blinking built-in LEDs, mouse-reactive metallic specular sweep, edge energy ripple
    /// 2. 3D Cockpit Parallax Tilt + tactile 3D recoil kick on chain bursts (using Perspective UI_3D_Camera)
    /// 3. Bay 1: 60FPS pixel-quantized interference wave shader (PixelWaveDisplay) matching Zpix pixel grid
    /// 4. Bay 2: 60FPS pixel-quantized plasma lightning arc shader (PixelLightningArc) cleanly inside Bay 2
    /// 5. Bay 3: Clean dark backplane with subtle glowing data-pulse packets zipping between the 5 Mod sockets
    /// </summary>
    public class ConsoleAmbientVFX : MonoBehaviour
    {
        private const float BayCenterX = -17f;

        private RectTransform _consoleRect;
        private Material _chassisMat;
        private Material _bay1WaveMat;
        private Material _bay2ArcMat;

        // Bay 3 subtle circuit data-pulse sparks traveling between the 5 Mod chip sockets
        private struct CircuitPulse
        {
            public RectTransform Rect;
            public Image Img;
            public Vector2 Start;
            public Vector2 End;
            public float Progress;
            public float Speed;
        }
        private CircuitPulse[] _pulses;

        private float _activity;
        private float _currentMult = 1f;
        private Vector2 _currentTilt;
        private float _recoilPitch;
        private float _recoilVel;

        public void Build(RectTransform consoleRect, Image chassisImg)
        {
            _consoleRect = consoleRect;
            PixelAssetFactory.EnsureInitialized();

            ApplyChassis3DShader(chassisImg);
            BuildBay1PixelWave(consoleRect);
            BuildBay2PixelLightning(consoleRect);
            BuildBay3CircuitPulses(consoleRect);

            GameEvents.OnWaveSpawned += HandleWave;
            GameEvents.OnNodeDestroyed += HandleNode;
            GameEvents.OnWaveIntersect += HandleIntersect;
            GameEvents.OnModTriggered += HandleModTrigger;
            GameEvents.OnMultiplierChanged += HandleMult;
            GameEvents.OnRoundStarted += HandleRound;
        }

        private void OnDestroy()
        {
            GameEvents.OnWaveSpawned -= HandleWave;
            GameEvents.OnNodeDestroyed -= HandleNode;
            GameEvents.OnWaveIntersect -= HandleIntersect;
            GameEvents.OnModTriggered -= HandleModTrigger;
            GameEvents.OnMultiplierChanged -= HandleMult;
            GameEvents.OnRoundStarted -= HandleRound;

            if (_chassisMat != null) Destroy(_chassisMat);
            if (_bay1WaveMat != null) Destroy(_bay1WaveMat);
            if (_bay2ArcMat != null) Destroy(_bay2ArcMat);
        }

        private void HandleWave(WaveInstance w) => _activity = Mathf.Min(1f, _activity + 0.25f);
        private void HandleNode(NodeController n, double s, float m)
        {
            _activity = Mathf.Min(1f, _activity + 0.32f);
            if (n != null && n.Type == NodeType.Singularity)
                _recoilPitch = Mathf.Min(5.5f, _recoilPitch + 4.2f);
        }
        private void HandleIntersect(Vector2 p, WaveInstance a, WaveInstance b)
        {
            _activity = 1f;
            _recoilPitch = Mathf.Min(4.5f, _recoilPitch + 2.4f);
        }
        private void HandleModTrigger(string modId) => _activity = Mathf.Min(1f, _activity + 0.45f);
        private void HandleMult(float m) => _currentMult = m;
        private void HandleRound(int r) => _currentMult = 1f;

        private void ApplyChassis3DShader(Image chassisImg)
        {
            if (chassisImg == null) return;
            Shader sh = Shader.Find("ResonanceStorm/ConsoleChassis3D");
            if (sh == null) return;
            _chassisMat = new Material(sh);
            chassisImg.material = _chassisMat;
        }

        private void BuildBay1PixelWave(RectTransform consoleRect)
        {
            Shader sh = Shader.Find("ResonanceStorm/PixelWaveDisplay");
            if (sh == null) return;
            _bay1WaveMat = new Material(sh);

            var go = new GameObject("Bay1_PixelWaveShader", typeof(RectTransform), typeof(RawImage));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(consoleRect, false);
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(BayCenterX, -28f);
            rect.sizeDelta = new Vector2(174f, 88f);

            var raw = go.GetComponent<RawImage>();
            raw.texture = Texture2D.whiteTexture;
            raw.material = _bay1WaveMat;
            raw.raycastTarget = false;
        }

        private void BuildBay2PixelLightning(RectTransform consoleRect)
        {
            Shader sh = Shader.Find("ResonanceStorm/PixelLightningArc");
            if (sh == null) return;
            _bay2ArcMat = new Material(sh);

            // Cleanly tucked inside Bay 2 below the 3 PULSES tubes (zero bezel overlap!)
            var go = new GameObject("Bay2_PixelLightningShader", typeof(RectTransform), typeof(RawImage));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(consoleRect, false);
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(BayCenterX, -342f);
            rect.sizeDelta = new Vector2(162f, 16f);

            var raw = go.GetComponent<RawImage>();
            raw.texture = Texture2D.whiteTexture;
            raw.material = _bay2ArcMat;
            raw.raycastTarget = false;
        }

        private void BuildBay3CircuitPulses(RectTransform consoleRect)
        {
            var rootGo = new GameObject("Bay3_CircuitBackplane", typeof(RectTransform));
            rootGo.layer = 5;
            var root = rootGo.GetComponent<RectTransform>();
            root.SetParent(consoleRect, false);
            root.anchorMin = new Vector2(0.5f, 1f);
            root.anchorMax = new Vector2(0.5f, 1f);
            root.pivot = new Vector2(0.5f, 1f);
            root.anchoredPosition = new Vector2(BayCenterX, -416f);
            root.sizeDelta = new Vector2(174f, 260f);

            // Subtle dark-cyan circuit trace segments connecting the 5 Mod sockets
            Vector2[] s =
            {
                new Vector2(-42f, -38f),
                new Vector2( 42f, -38f),
                new Vector2(-42f, -114f),
                new Vector2( 42f, -114f),
                new Vector2(  0f, -190f)
            };

            (Vector2 a, Vector2 b)[] tracks =
            {
                (s[0], s[1]),
                (s[0], s[2]),
                (s[1], s[3]),
                (s[2], s[3]),
                (s[2], s[4]),
                (s[3], s[4])
            };

            Color traceCol = new Color(0.14f, 0.42f, 0.56f, 0.28f);
            for (int i = 0; i < tracks.Length; i++)
            {
                Vector2 mid = (tracks[i].a + tracks[i].b) * 0.5f;
                Vector2 delta = tracks[i].b - tracks[i].a;
                float len = delta.magnitude;
                float ang = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

                var lineGo = new GameObject($"Trace_{i}", typeof(RectTransform), typeof(Image));
                lineGo.layer = 5;
                var lr = lineGo.GetComponent<RectTransform>();
                lr.SetParent(root, false);
                lr.anchorMin = new Vector2(0.5f, 1f);
                lr.anchorMax = new Vector2(0.5f, 1f);
                lr.anchoredPosition = mid;
                lr.sizeDelta = new Vector2(len, 2f);
                lr.localRotation = Quaternion.Euler(0f, 0f, ang);

                var li = lineGo.GetComponent<Image>();
                li.sprite = PixelAssetFactory.PixelSquareSprite;
                li.color = traceCol;
                li.raycastTarget = false;
            }

            // Tiny glowing pixel data-pulse packets zipping along the traces
            _pulses = new CircuitPulse[tracks.Length];
            for (int i = 0; i < tracks.Length; i++)
            {
                var pGo = new GameObject($"DataPulse_{i}", typeof(RectTransform), typeof(Image));
                pGo.layer = 5;
                var pr = pGo.GetComponent<RectTransform>();
                pr.SetParent(root, false);
                pr.anchorMin = new Vector2(0.5f, 1f);
                pr.anchorMax = new Vector2(0.5f, 1f);
                pr.sizeDelta = new Vector2(5f, 5f);

                var pi = pGo.GetComponent<Image>();
                pi.sprite = PixelAssetFactory.PixelSquareSprite;
                pi.color = new Color(0.24f, 0.96f, 1f, 0.85f);
                pi.raycastTarget = false;

                _pulses[i] = new CircuitPulse
                {
                    Rect = pr,
                    Img = pi,
                    Start = tracks[i].a,
                    End = tracks[i].b,
                    Progress = Random.value,
                    Speed = Random.Range(0.28f, 0.52f)
                };
            }
        }

        private Color GetMoodColor()
        {
            if (_currentMult >= 30f) return new Color(1f, 0.84f, 0.22f, 1f);
            if (_currentMult >= 15f) return new Color(1f, 0.26f, 0.68f, 1f);
            return new Color(0.20f, 0.95f, 1f, 1f);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _activity = Mathf.MoveTowards(_activity, 0f, 1.15f * dt);

            Color mood = GetMoodColor();
            Vector2 mouse = GameManager.GetMouseScreenPosition();
            float nx = Screen.width > 0 ? Mathf.Clamp01(mouse.x / Screen.width) : 0.5f;
            float ny = Screen.height > 0 ? Mathf.Clamp01(mouse.y / Screen.height) : 0.5f;

            // 1. Update Chassis 3D Shader (live built-in LEDs + mouse metallic sheen + edge energy)
            if (_chassisMat != null)
            {
                _chassisMat.SetFloat("_Activity", _activity);
                _chassisMat.SetVector("_MousePos", new Vector4(nx, ny, 0f, 0f));
                _chassisMat.SetColor("_MoodColor", mood);
            }

            // 2. Subtle 3D perspective cockpit tilt + physical recoil spring on LeftTacticalConsole
            if (_consoleRect != null)
            {
                float acc = -_recoilPitch * 140f - _recoilVel * 12f;
                _recoilVel += acc * dt;
                _recoilPitch += _recoilVel * dt;

                Vector2 targetTilt = new Vector2((ny - 0.5f) * 2.4f + _recoilPitch, (nx - 0.5f) * -3.6f);
                _currentTilt = Vector2.Lerp(_currentTilt, targetTilt, 1f - Mathf.Exp(-8f * dt));
                _consoleRect.localEulerAngles = new Vector3(_currentTilt.x, _currentTilt.y, 0f);
            }

            // 3. Update Bay 1 & Bay 2 60FPS Pixel Shaders
            if (_bay1WaveMat != null)
            {
                _bay1WaveMat.SetFloat("_Activity", _activity);
                _bay1WaveMat.SetColor("_MoodColor", mood);
            }
            if (_bay2ArcMat != null)
            {
                _bay2ArcMat.SetFloat("_Activity", _activity);
                _bay2ArcMat.SetColor("_MoodColor", mood);
            }

            // 4. Advance Bay 3 glowing circuit data pulses
            if (_pulses != null)
            {
                float speedBoost = 1f + _activity * 2.8f;
                for (int i = 0; i < _pulses.Length; i++)
                {
                    ref CircuitPulse p = ref _pulses[i];
                    p.Progress = Mathf.Repeat(p.Progress + p.Speed * speedBoost * dt, 1f);
                    p.Rect.anchoredPosition = Vector2.Lerp(p.Start, p.End, p.Progress);
                    float edgeFade = Mathf.Sin(p.Progress * Mathf.PI);
                    Color c = mood;
                    c.a = edgeFade * (0.48f + _activity * 0.48f);
                    p.Img.color = c;
                }
            }
        }
    }
}

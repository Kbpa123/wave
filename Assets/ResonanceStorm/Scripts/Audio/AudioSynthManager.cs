using UnityEngine;

namespace ResonanceStorm
{
    /// <summary>
    /// Procedural 8-bit chiptune audio synthesizer.
    /// Generates pentatonic combo chimes, interference shimmers, and sub-bass impacts at runtime.
    /// </summary>
    public class AudioSynthManager : MonoBehaviour
    {
        public static AudioSynthManager Instance { get; private set; }

        [Range(0f, 1f)]
        public float masterVolume = 0.55f;

        private const int SampleRate = 44100;
        private const int VoiceCount = 12;

        // C-major pentatonic scale ascending across two octaves
        private static readonly float[] PentatonicHz =
        {
            523.25f, // C5
            587.33f, // D5
            659.25f, // E5
            783.99f, // G5
            880.00f, // A5
            1046.50f, // C6
            1174.66f, // D6
            1318.51f, // E6
            1567.98f  // G6
        };

        private AudioSource[] _voices;
        private int _voiceCursor;

        private AudioClip[] _pentatonicClips;
        private AudioClip _waveLaunchClip;
        private AudioClip _interferenceClip;
        private AudioClip _singularityAbsorbClip;
        private AudioClip _singularityDetonateClip;
        private AudioClip _gravityWellClip;
        private AudioClip _uiHoverClip;
        private AudioClip _uiClickClip;
        private AudioClip _roundWinClip;
        private AudioClip _roundLoseClip;
        private AudioClip _stringPluckClip;
        private AudioClip _focusTickClip;
        private AudioClip _linkTimeEnterClip;
        private AudioClip _linkTimeExitClip;

        private int _comboStep;
        private float _lastPopTime;
        private float _lastPluckTime;
        private float _lastFocusTime;

        private void Awake()
        {
            Instance = this;
            InitVoices();
            SynthesizeAllClips();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void InitVoices()
        {
            _voices = new AudioSource[VoiceCount];
            for (int i = 0; i < VoiceCount; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                _voices[i] = src;
            }
        }

        private void SynthesizeAllClips()
        {
            _pentatonicClips = new AudioClip[PentatonicHz.Length];
            for (int i = 0; i < PentatonicHz.Length; i++)
            {
                _pentatonicClips[i] = BuildChiptuneTone($"Penta_{i}", PentatonicHz[i], 0.17f, 0.55f);
            }

            _waveLaunchClip = BuildSweepClip("WaveLaunch", 220f, 460f, 0.14f, 0.35f, false);
            _interferenceClip = BuildChordClip("Interference", new[] { 659.25f, 987.77f, 1318.51f }, 0.24f, 0.50f);
            _singularityAbsorbClip = BuildSweepClip("SingularityAbsorb", 260f, 75f, 0.22f, 0.45f, true);
            _singularityDetonateClip = BuildSubBassImpact("SingularityDetonate", 0.55f, 0.85f);
            _gravityWellClip = BuildSweepClip("GravityWell", 110f, 340f, 0.34f, 0.42f, true);
            _uiHoverClip = BuildChiptuneTone("UiHover", 880f, 0.045f, 0.20f);
            _uiClickClip = BuildChiptuneTone("UiClick", 1174.66f, 0.08f, 0.35f);
            _roundWinClip = BuildArpeggioClip("RoundWin", new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.09f, 0.50f);
            _roundLoseClip = BuildArpeggioClip("RoundLose", new[] { 392.00f, 349.23f, 311.13f, 261.63f }, 0.13f, 0.45f);
            _stringPluckClip = BuildChiptuneTone("StringPluck", 659.25f, 0.09f, 0.24f);
            _focusTickClip = BuildChiptuneTone("FocusTick", 1318.51f, 0.032f, 0.16f);
            _linkTimeEnterClip = BuildLinkTimeEnterClip("LinkTimeEnter", 0.42f, 0.72f);
            _linkTimeExitClip = BuildSweepClip("LinkTimeExit", 140f, 760f, 0.18f, 0.48f, false);
        }

        public void ResetCombo()
        {
            _comboStep = 0;
        }

        public void PlayWaveLaunch() => PlayOneShot(_waveLaunchClip, 0.55f, Random.Range(0.96f, 1.05f));

        public void PlayNodePop(bool isSpecial = false)
        {
            if (Time.unscaledTime - _lastPopTime > 1.2f)
                _comboStep = 0;

            int idx = Mathf.Clamp(_comboStep, 0, _pentatonicClips.Length - 1);
            float pitch = _comboStep >= _pentatonicClips.Length
                ? 1f + Mathf.Min(0.35f, (_comboStep - _pentatonicClips.Length + 1) * 0.045f)
                : 1f;

            // Pitch-dilate chimes during Link-Time slow-motion for resonant suspended-time acoustics
            if (JuiceController.Instance != null && JuiceController.Instance.IsInSlowMo)
                pitch *= 0.78f;

            PlayOneShot(_pentatonicClips[idx], isSpecial ? 0.8f : 0.6f, pitch);
            _comboStep++;
            _lastPopTime = Time.unscaledTime;
        }

        public void PlayInterference() => PlayOneShot(_interferenceClip, 0.72f, Random.Range(0.98f, 1.08f));
        public void PlaySingularityAbsorb() => PlayOneShot(_singularityAbsorbClip, 0.65f, 1f);
        public void PlaySingularityDetonate() => PlayOneShot(_singularityDetonateClip, 0.95f, 1f);
        public void PlayGravityWell() => PlayOneShot(_gravityWellClip, 0.65f, 1f);
        public void PlayUiHover() => PlayOneShot(_uiHoverClip, 0.25f, Random.Range(0.96f, 1.04f));
        public void PlayUiClick() => PlayOneShot(_uiClickClip, 0.45f, 1f);
        public void PlayRoundWin() => PlayOneShot(_roundWinClip, 0.70f, 1f);
        public void PlayRoundLose() => PlayOneShot(_roundLoseClip, 0.65f, 1f);

        public void PlayStringPluck()
        {
            if (Time.unscaledTime - _lastPluckTime < 0.085f) return;
            _lastPluckTime = Time.unscaledTime;
            float[] pitchSteps = { 0.89f, 1.0f, 1.12f, 1.26f, 1.49f };
            PlayOneShot(_stringPluckClip, 0.30f, pitchSteps[Random.Range(0, pitchSteps.Length)]);
        }

        public void PlayFocusTick()
        {
            if (Time.unscaledTime - _lastFocusTime < 0.075f) return;
            _lastFocusTime = Time.unscaledTime;
            PlayOneShot(_focusTickClip, 0.22f, Random.Range(0.95f, 1.08f));
        }

        public void PlayLinkTimeEnter() => PlayOneShot(_linkTimeEnterClip, 0.85f, 1f);
        public void PlayLinkTimeExit() => PlayOneShot(_linkTimeExitClip, 0.62f, 1f);

        private void PlayOneShot(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || _voices == null) return;
            var src = _voices[_voiceCursor];
            _voiceCursor = (_voiceCursor + 1) % _voices.Length;
            src.pitch = pitch;
            src.volume = volume * masterVolume;
            src.PlayOneShot(clip);
        }

        private static AudioClip BuildChiptuneTone(string name, float freq, float duration, float amp)
        {
            int samples = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float norm = i / (float)samples;
                float env = Mathf.Pow(1f - norm, 2.2f);
                float phase = t * freq * Mathf.PI * 2f;
                float square = Mathf.Sign(Mathf.Sin(phase)) * 0.45f;
                float triangle = (2f / Mathf.PI) * Mathf.Asin(Mathf.Sin(phase)) * 0.55f;
                data[i] = (square + triangle) * env * amp;
            }
            return CreateClip(name, data);
        }

        private static AudioClip BuildSweepClip(string name, float startHz, float endHz, float duration, float amp, bool squareMix)
        {
            int samples = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float norm = i / (float)samples;
                float hz = Mathf.Lerp(startHz, endHz, norm);
                phase += (hz * Mathf.PI * 2f) / SampleRate;
                float env = Mathf.Sin(norm * Mathf.PI);
                float wave = squareMix
                    ? Mathf.Sign(Mathf.Sin(phase)) * 0.5f + Mathf.Sin(phase) * 0.5f
                    : Mathf.Sin(phase);
                data[i] = wave * env * amp;
            }
            return CreateClip(name, data);
        }

        private static AudioClip BuildChordClip(string name, float[] freqs, float duration, float amp)
        {
            int samples = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float norm = i / (float)samples;
                float env = Mathf.Pow(1f - norm, 1.8f);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    float ph = t * freqs[f] * Mathf.PI * 2f;
                    sum += Mathf.Sign(Mathf.Sin(ph)) * 0.35f + Mathf.Sin(ph) * 0.65f;
                }
                data[i] = (sum / freqs.Length) * env * amp;
            }
            return CreateClip(name, data);
        }

        private static AudioClip BuildSubBassImpact(string name, float duration, float amp)
        {
            int samples = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[samples];
            float phase = 0f;
            var rng = new System.Random(42);
            for (int i = 0; i < samples; i++)
            {
                float norm = i / (float)samples;
                float hz = Mathf.Lerp(135f, 34f, Mathf.Pow(norm, 0.55f));
                phase += (hz * Mathf.PI * 2f) / SampleRate;
                float bassEnv = Mathf.Pow(1f - norm, 1.5f);
                float noiseEnv = Mathf.Pow(Mathf.Clamp01(1f - norm * 3.5f), 2f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.35f * noiseEnv;
                data[i] = Mathf.Clamp((Mathf.Sin(phase) * bassEnv + noise) * amp, -1f, 1f);
            }
            return CreateClip(name, data);
        }

        private static AudioClip BuildArpeggioClip(string name, float[] notes, float stepDur, float amp)
        {
            int stepSamples = Mathf.RoundToInt(SampleRate * stepDur);
            int total = stepSamples * notes.Length;
            float[] data = new float[total];
            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                for (int i = 0; i < stepSamples; i++)
                {
                    float t = i / (float)SampleRate;
                    float norm = i / (float)stepSamples;
                    float env = Mathf.Pow(1f - norm, 1.4f);
                    float ph = t * freq * Mathf.PI * 2f;
                    float w = Mathf.Sign(Mathf.Sin(ph)) * 0.4f + Mathf.Sin(ph) * 0.6f;
                    data[n * stepSamples + i] = w * env * amp;
                }
            }
            return CreateClip(name, data);
        }

        private static AudioClip BuildLinkTimeEnterClip(string name, float duration, float amp)
        {
            int samples = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[samples];
            float bassPhase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float norm = i / (float)samples;

                // Iconic time-drop bass dive ("vwooooom")
                float bassHz = Mathf.Lerp(260f, 44f, Mathf.Pow(norm, 0.45f));
                bassPhase += (bassHz * Mathf.PI * 2f) / SampleRate;
                float bassEnv = Mathf.Sin(Mathf.Min(1f, norm * 4.5f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - norm, 1.15f);
                float bass = Mathf.Sin(bassPhase) * bassEnv * 0.72f;

                // Glassy crystalline bell shimmer at the instant time dilates
                float bellEnv = Mathf.Pow(Mathf.Clamp01(1f - norm * 1.45f), 2.4f);
                float bell = (Mathf.Sin(t * 1567.98f * Mathf.PI * 2f) * 0.55f +
                              Mathf.Sin(t * 2349.32f * Mathf.PI * 2f) * 0.45f) * bellEnv * 0.34f;

                data[i] = Mathf.Clamp((bass + bell) * amp, -1f, 1f);
            }
            return CreateClip(name, data);
        }

        private static AudioClip CreateClip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}

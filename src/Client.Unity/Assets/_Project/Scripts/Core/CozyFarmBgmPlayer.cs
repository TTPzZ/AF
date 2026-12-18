using AF.Client.Homestead;
using AF.Shared.Enums;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AF.Client.Core
{
    public class CozyFarmBgmPlayer : MonoBehaviour
    {
        public static CozyFarmBgmPlayer Instance { get; private set; }

        private const float CrossfadeDuration = 1.4f;

        private AudioSource _sourceA;
        private AudioSource _sourceB;
        private int _activeIndex;
        private AudioClip _currentDesiredClip;
        private float _currentDesiredScale = 0.48f;
        private float _crossfadeProgress = 1f;

        private AudioClip _fallbackDayLoopClip;
        private AudioClip _fallbackNightLoopClip;

        public AudioClip ActiveAmbientClip => _currentDesiredClip;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            _currentDesiredClip = ResolveDesiredAmbientClip(out _currentDesiredScale);
            if (Application.isBatchMode || !Application.isPlaying) return;

            EnsureAudioSources();
            AudioSource active = _sourceA;
            if (active != null && _currentDesiredClip != null)
            {
                active.clip = _currentDesiredClip;
                active.volume = 0f;
                if (AudioSettingsManager.MusicEnabled)
                {
                    active.Play();
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            AudioClip desiredClip = ResolveDesiredAmbientClip(out float desiredScale);
            if (desiredClip != _currentDesiredClip)
            {
                BeginCrossfadeTo(desiredClip, desiredScale);
            }
            else
            {
                _currentDesiredScale = desiredScale;
            }

            if (Application.isBatchMode || !Application.isPlaying || _sourceA == null || _sourceB == null) return;

            bool shouldPlay = AudioSettingsManager.MusicEnabled && AudioSettingsManager.MasterVolume > 0.001f;
            float baseTargetVol = shouldPlay ? AudioSettingsManager.MusicVolume * _currentDesiredScale : 0f;

            if (_crossfadeProgress < 1f)
            {
                _crossfadeProgress = Mathf.Min(1f, _crossfadeProgress + Time.unscaledDeltaTime / CrossfadeDuration);
            }

            AudioSource incoming = _activeIndex == 0 ? _sourceA : _sourceB;
            AudioSource outgoing = _activeIndex == 0 ? _sourceB : _sourceA;

            float incomingTarget = baseTargetVol * _crossfadeProgress;
            float outgoingTarget = 0f;

            incoming.volume = Mathf.MoveTowards(incoming.volume, incomingTarget, Time.unscaledDeltaTime * 0.85f);
            outgoing.volume = Mathf.MoveTowards(outgoing.volume, outgoingTarget, Time.unscaledDeltaTime * 0.85f);

            if (shouldPlay && incoming.clip != null && !incoming.isPlaying)
            {
                incoming.Play();
            }
            else if (!shouldPlay && incoming.isPlaying && incoming.volume <= 0.002f)
            {
                incoming.Pause();
            }

            if (outgoing.isPlaying && outgoing.volume <= 0.002f)
            {
                outgoing.Pause();
            }
        }

        private void EnsureAudioSources()
        {
            if (_sourceA != null && _sourceB != null) return;
            var existing = gameObject.GetComponents<AudioSource>();
            _sourceA = existing.Length > 0 ? existing[0] : gameObject.AddComponent<AudioSource>();
            _sourceB = existing.Length > 1 ? existing[1] : gameObject.AddComponent<AudioSource>();

            ConfigureSource(_sourceA);
            ConfigureSource(_sourceB);
        }

        private static void ConfigureSource(AudioSource src)
        {
            if (src == null) return;
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
        }

        private void BeginCrossfadeTo(AudioClip desiredClip, float desiredScale)
        {
            _currentDesiredClip = desiredClip;
            _currentDesiredScale = desiredScale;

            if (Application.isBatchMode || !Application.isPlaying) return;
            EnsureAudioSources();
            if (_sourceA == null || _sourceB == null) return;

            _activeIndex = _activeIndex == 0 ? 1 : 0;
            _crossfadeProgress = 0f;

            AudioSource incoming = _activeIndex == 0 ? _sourceA : _sourceB;
            incoming.clip = desiredClip;
            incoming.volume = 0f;
            if (AudioSettingsManager.MusicEnabled && desiredClip != null)
            {
                incoming.Play();
            }
        }

        private AudioClip ResolveDesiredAmbientClip(out float volumeScale)
        {
            var bank = AudioSettingsManager.Bank;
            string sceneName = SceneManager.GetActiveScene().name;

            if (sceneName == AFSceneNames.BossArenaScene)
            {
                volumeScale = 0.38f;
                if (bank != null && bank.ambientArenaCave != null)
                {
                    return bank.ambientArenaCave;
                }
                return GetFallbackLoop(isNight: true);
            }

            volumeScale = 0.48f;
            bool isNight = HomesteadDayNightController.Instance != null && HomesteadDayNightController.Instance.IsNight;
            bool isRaining = HomesteadWeatherController.Instance != null && HomesteadWeatherController.Instance.CurrentWeather == HomesteadWeather.Rainy;

            if (bank != null)
            {
                AudioClip chosen = isNight
                    ? (isRaining ? bank.ambientForestNightRain : bank.ambientForestNight)
                    : (isRaining ? bank.ambientForestDayRain : bank.ambientForestDay);
                if (chosen != null) return chosen;
            }

            return GetFallbackLoop(isNight);
        }

        private AudioClip GetFallbackLoop(bool isNight)
        {
            if (isNight)
            {
                if (_fallbackNightLoopClip == null) _fallbackNightLoopClip = BuildAmbientPentatonicLoop("af_bgm_night", isNight: true);
                return _fallbackNightLoopClip;
            }
            if (_fallbackDayLoopClip == null) _fallbackDayLoopClip = BuildAmbientPentatonicLoop("af_bgm_day", isNight: false);
            return _fallbackDayLoopClip;
        }

        private static AudioClip BuildAmbientPentatonicLoop(string name, bool isNight)
        {
            const int sampleRate = 22050;
            const float durationSec = 16.0f;
            int sampleCount = Mathf.RoundToInt(sampleRate * durationSec);
            var samples = new float[sampleCount];

            // Warm C-major pentatonic (day) vs serene A-minor pentatonic (night)
            float[] notes = isNight
                ? new[] { 220.0f, 261.63f, 293.66f, 329.63f, 392.00f, 440.0f, 329.63f, 261.63f }
                : new[] { 261.63f, 329.63f, 392.00f, 440.00f, 523.25f, 440.00f, 392.00f, 329.63f };
            float[] bassRoots = isNight
                ? new[] { 110.00f, 98.00f, 87.31f, 98.00f }
                : new[] { 130.81f, 98.00f, 110.00f, 87.31f };

            double padPhase = 0.0;
            double bassPhase = 0.0;
            double melodyPhase = 0.0;

            float stepDuration = durationSec / 16f;
            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                int step = Mathf.FloorToInt(t / stepDuration) % 16;
                float stepLocal = (t % stepDuration) / stepDuration;
                int chordIdx = (step / 4) % bassRoots.Length;

                float bassFreq = bassRoots[chordIdx];
                float padFreq = bassFreq * 2f;
                float melFreq = notes[(step * 3 + chordIdx) % notes.Length];

                bassPhase += 2.0 * System.Math.PI * bassFreq / sampleRate;
                padPhase += 2.0 * System.Math.PI * padFreq / sampleRate;
                melodyPhase += 2.0 * System.Math.PI * melFreq / sampleRate;

                float melEnv = Mathf.Clamp01(stepLocal / 0.08f) * Mathf.Pow(1f - stepLocal, 1.8f);
                float padEnv = 0.55f + 0.15f * Mathf.Sin(t * Mathf.PI * 0.5f);

                float bass = Mathf.Sin((float)bassPhase) * 0.14f;
                float pad = (Mathf.Sin((float)padPhase) * 0.10f + Mathf.Sin((float)(padPhase * 1.5)) * 0.05f) * padEnv;
                float pluck = Mathf.Sin((float)melodyPhase) * 0.16f * melEnv;

                // Seamless loop fade near edges
                float loopFade = Mathf.Clamp01(Mathf.Min(t, durationSec - t) / 0.15f);
                samples[i] = Mathf.Clamp((bass + pad + pluck) * loopFade, -0.6f, 0.6f);
            }

            var clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}

using AF.Client.Homestead;
using UnityEngine;

namespace AF.Client.Core
{
    public class CozyFarmBgmPlayer : MonoBehaviour
    {
        public static CozyFarmBgmPlayer Instance { get; private set; }

        private AudioSource _source;
        private AudioClip _dayLoopClip;
        private AudioClip _nightLoopClip;
        private bool _playingNight;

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
            if (Application.isBatchMode || !Application.isPlaying) return;
            EnsureAudioSource();
            StartClip(isNight: false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (Application.isBatchMode || !Application.isPlaying || _source == null) return;

            bool shouldPlay = AudioSettingsManager.MusicEnabled && AudioSettingsManager.MasterVolume > 0.001f;
            float targetVol = shouldPlay ? AudioSettingsManager.MusicVolume * 0.48f : 0f;
            _source.volume = Mathf.MoveTowards(_source.volume, targetVol, Time.deltaTime * 0.6f);

            if (shouldPlay && !_source.isPlaying)
            {
                _source.Play();
            }
            else if (!shouldPlay && _source.isPlaying && _source.volume <= 0.002f)
            {
                _source.Pause();
            }

            bool isNight = HomesteadDayNightController.Instance != null && HomesteadDayNightController.Instance.IsNight;
            if (isNight != _playingNight)
            {
                StartClip(isNight);
            }
        }

        private void EnsureAudioSource()
        {
            if (_source != null) return;
            _source = gameObject.GetComponent<AudioSource>();
            if (_source == null) _source = gameObject.AddComponent<AudioSource>();
            _source.loop = true;
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = 0f;
        }

        private void StartClip(bool isNight)
        {
            if (_source == null) return;
            _playingNight = isNight;
            if (isNight)
            {
                if (_nightLoopClip == null) _nightLoopClip = BuildAmbientPentatonicLoop("af_bgm_night", isNight: true);
                _source.clip = _nightLoopClip;
            }
            else
            {
                if (_dayLoopClip == null) _dayLoopClip = BuildAmbientPentatonicLoop("af_bgm_day", isNight: false);
                _source.clip = _dayLoopClip;
            }
            if (AudioSettingsManager.MusicEnabled)
            {
                _source.Play();
            }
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

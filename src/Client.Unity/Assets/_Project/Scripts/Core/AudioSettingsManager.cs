using UnityEngine;

namespace AF.Client.Core
{
    public static class AudioSettingsManager
    {
        private const string MasterVolumePrefKey = "af_master_volume";
        private const string SfxVolumePrefKey = "af_sfx_volume";
        private const float DefaultVolume = 0.8f;

        private static bool _initialized;
        private static float _masterVolume = DefaultVolume;
        private static float _sfxVolume = DefaultVolume;

        private static AudioSource _sfxSource;
        private static AudioClip _clickClip;
        private static AudioClip _mineHitClip;
        private static AudioClip _fishCatchClip;
        private static AudioClip _craftSuccessClip;
        private static AudioClip _alertClip;
        private static AudioClip _swordSwingClip;
        private static AudioClip _heavySwingClip;
        private static AudioClip _rangedShotClip;
        private static AudioClip _parryClangClip;
        private static AudioClip _riposteClip;
        private static AudioClip _dodgeWhooshClip;
        private static AudioClip _flaskDrinkClip;
        private static AudioClip _weaponSwapClip;
        private static AudioClip _bossRoarClip;
        private static AudioClip _bossSlamClip;

        public static float MasterVolume
        {
            get
            {
                EnsureInitialized();
                return _masterVolume;
            }
            set => SetMasterVolume(value);
        }

        public static float SfxVolume
        {
            get
            {
                EnsureInitialized();
                return _sfxVolume;
            }
            set => SetSfxVolume(value);
        }

        private static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            _masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumePrefKey, DefaultVolume));
            _sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumePrefKey, DefaultVolume));
            ApplyAudioListenerVolume();
        }

        public static void SetMasterVolume(float volume)
        {
            EnsureInitialized();
            _masterVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(MasterVolumePrefKey, _masterVolume);
            PlayerPrefs.Save();
            ApplyAudioListenerVolume();
        }

        public static void SetSfxVolume(float volume)
        {
            EnsureInitialized();
            _sfxVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(SfxVolumePrefKey, _sfxVolume);
            PlayerPrefs.Save();
        }

        public static void ResetToDefaults()
        {
            _initialized = true;
            _masterVolume = DefaultVolume;
            _sfxVolume = DefaultVolume;
            PlayerPrefs.DeleteKey(MasterVolumePrefKey);
            PlayerPrefs.DeleteKey(SfxVolumePrefKey);
            PlayerPrefs.Save();
            ApplyAudioListenerVolume();
        }

        public static void PlayClick()
        {
            PlayClip(ref _clickClip, "af_sfx_click", 660f, 440f, 0.055f, 0.25f);
        }

        public static void PlayMineHit()
        {
            PlayClip(ref _mineHitClip, "af_sfx_mine_hit", 210f, 95f, 0.11f, 0.45f);
        }

        public static void PlayFishCatch()
        {
            PlayClip(ref _fishCatchClip, "af_sfx_fish_catch", 520f, 880f, 0.16f, 0.35f);
        }

        public static void PlayCraftSuccess()
        {
            PlayClip(ref _craftSuccessClip, "af_sfx_craft_success", 440f, 660f, 0.20f, 0.35f);
        }

        public static void PlayAlert()
        {
            PlayClip(ref _alertClip, "af_sfx_alert", 740f, 520f, 0.14f, 0.30f);
        }

        public static void PlaySwordSwing()
        {
            PlayClip(ref _swordSwingClip, "af_sfx_sword_swing", 480f, 190f, 0.09f, 0.28f);
        }

        public static void PlayHeavySwing()
        {
            PlayClip(ref _heavySwingClip, "af_sfx_heavy_swing", 240f, 85f, 0.17f, 0.42f);
        }

        public static void PlayRangedShot()
        {
            PlayClip(ref _rangedShotClip, "af_sfx_ranged_shot", 920f, 380f, 0.11f, 0.28f);
        }

        public static void PlayParryClang()
        {
            PlayClip(ref _parryClangClip, "af_sfx_parry_clang", 1280f, 640f, 0.22f, 0.48f);
        }

        public static void PlayRiposteImpact()
        {
            PlayClip(ref _riposteClip, "af_sfx_riposte", 620f, 140f, 0.24f, 0.50f);
        }

        public static void PlayDodgeWhoosh()
        {
            PlayClip(ref _dodgeWhooshClip, "af_sfx_dodge_whoosh", 320f, 140f, 0.12f, 0.25f);
        }

        public static void PlayFlaskDrink()
        {
            PlayClip(ref _flaskDrinkClip, "af_sfx_flask_drink", 380f, 760f, 0.22f, 0.34f);
        }

        public static void PlayWeaponSwap()
        {
            PlayClip(ref _weaponSwapClip, "af_sfx_weapon_swap", 540f, 720f, 0.08f, 0.24f);
        }

        public static void PlayBossRoar()
        {
            PlayClip(ref _bossRoarClip, "af_sfx_boss_roar", 145f, 62f, 0.42f, 0.50f);
        }

        public static void PlayBossSlam()
        {
            PlayClip(ref _bossSlamClip, "af_sfx_boss_slam", 170f, 48f, 0.28f, 0.48f);
        }

        private static void ApplyAudioListenerVolume()
        {
            if (!Application.isBatchMode)
            {
                AudioListener.volume = _masterVolume;
            }
        }

        private static void PlayClip(
            ref AudioClip clip,
            string clipName,
            float startFreqHz,
            float endFreqHz,
            float durationSeconds,
            float gain)
        {
            EnsureInitialized();
            if (Application.isBatchMode || !Application.isPlaying)
            {
                return;
            }

            if (_masterVolume <= 0.001f || _sfxVolume <= 0.001f)
            {
                return;
            }

            EnsureAudioSource();
            if (_sfxSource == null)
            {
                return;
            }

            if (clip == null)
            {
                clip = CreateToneClip(clipName, startFreqHz, endFreqHz, durationSeconds, gain);
            }

            if (clip != null)
            {
                _sfxSource.PlayOneShot(clip, _sfxVolume);
            }
        }

        private static void EnsureAudioSource()
        {
            if (_sfxSource != null) return;

            var host = new GameObject("AFAudioSfxHost");
            host.hideFlags = HideFlags.HideAndDontSave;
            Object.DontDestroyOnLoad(host);
            _sfxSource = host.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;
        }

        private static AudioClip CreateToneClip(
            string name,
            float startFreqHz,
            float endFreqHz,
            float durationSeconds,
            float gain)
        {
            const int sampleRate = 22050;
            int sampleCount = Mathf.Max(64, Mathf.RoundToInt(sampleRate * durationSeconds));
            var samples = new float[sampleCount];

            double phase = 0.0;
            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float freq = Mathf.Lerp(startFreqHz, endFreqHz, t);
                phase += (2.0 * Mathf.PI * freq) / sampleRate;

                float attack = Mathf.Clamp01(t / 0.08f);
                float decay = 1f - t;
                float env = attack * decay * decay;
                samples[i] = Mathf.Sin((float)phase) * env * gain;
            }

            var clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}

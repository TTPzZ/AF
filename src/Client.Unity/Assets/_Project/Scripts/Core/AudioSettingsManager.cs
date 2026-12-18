using System.Collections.Generic;
using UnityEngine;

namespace AF.Client.Core
{
    public static class AudioSettingsManager
    {
        private const string MasterVolumePrefKey = "af_master_volume";
        private const string SfxVolumePrefKey = "af_sfx_volume";
        private const string MusicEnabledPrefKey = "af_music_enabled";
        private const string MusicVolumePrefKey = "af_music_volume";
        private const float DefaultVolume = 0.8f;

        private static bool _initialized;
        private static float _masterVolume = DefaultVolume;
        private static float _sfxVolume = DefaultVolume;
        private static bool _musicEnabled = true;
        private static float _musicVolume = 0.42f;

        private static AFAudioBank _audioBank;
        private static bool _bankLoaded;
        private static readonly AudioSource[] _sfxPool = new AudioSource[6];
        private static int _sfxPoolCursor;
        private static readonly Dictionary<string, int> _lastClipIndex = new Dictionary<string, int>(32);

        private static AudioSource _sfxSource;
        private static AudioSource _pitchedSfxSource;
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
        private static AudioClip _parryCueGlintClip;
        private static AudioClip _unparryableCueClip;
        private static AudioClip _hitLightClip;
        private static AudioClip _hitHeavyClip;
        private static AudioClip _waterSplashClip;
        private static AudioClip _plantSeedClip;
        private static AudioClip _harvestPopClip;
        private static AudioClip _goldCoinClip;
        private static AudioClip _morningChimeClip;
        private static AudioClip _endingFanfareClip;
        private static AudioClip _gachaRevealClip;
        private static AudioClip _rankUpFanfareClip;
        private static AudioClip _soilUpgradeClip;
        private static AudioClip _fishCastClip;
        private static AudioClip _bobberBiteClip;
        private static AudioClip _reelTickClip;
        private static AudioClip _recordFanfareClip;
        private static AudioClip _treasureOpenClip;
        private static AudioClip _bobberNibbleClip;
        private static AudioClip _lineStrainClip;
        private static AudioClip _anvilStrikeClip;
        private static AudioClip _sweetSpotMineClip;
        private static AudioClip _itemShatterClip;
        private static AudioClip _greatSuccessClip;
        private static AudioClip _simmerBubbleClip;
        private static AudioClip _potionBrewClip;
        private static AudioClip _masterpieceChimeClip;
        private static readonly AudioClip[] _comboPopClips = new AudioClip[9];

        private struct SynthLayer
        {
            public float StartFreqHz;
            public float EndFreqHz;
            public float Amplitude;
            public float DelayFraction;
            public float DecayPower;
            public bool HarmonicMetallic;
        }

        public static AFAudioBank Bank
        {
            get
            {
                if (!_bankLoaded)
                {
                    _bankLoaded = true;
                    _audioBank = Resources.Load<AFAudioBank>("AFAudioBank");
                }
                return _audioBank;
            }
        }

        internal static void InvalidateAudioBankCacheForTest()
        {
            _bankLoaded = false;
            _audioBank = null;
        }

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

        public static bool MusicEnabled
        {
            get
            {
                EnsureInitialized();
                return _musicEnabled;
            }
            set
            {
                EnsureInitialized();
                _musicEnabled = value;
                PlayerPrefs.SetInt(MusicEnabledPrefKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static float MusicVolume
        {
            get
            {
                EnsureInitialized();
                return _musicVolume;
            }
            set
            {
                EnsureInitialized();
                _musicVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MusicVolumePrefKey, _musicVolume);
                PlayerPrefs.Save();
            }
        }

        private static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            _masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumePrefKey, DefaultVolume));
            _sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumePrefKey, DefaultVolume));
            _musicEnabled = PlayerPrefs.GetInt(MusicEnabledPrefKey, 1) == 1;
            _musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumePrefKey, 0.42f));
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
            if (TryPlayBankClip(Bank?.uiClicks, "ui_click", 0.42f, 0.97f, 1.04f)) return;
            PlayClip(ref _clickClip, "af_sfx_click", 660f, 440f, 0.055f, 0.25f);
        }

        public static void PlayMineHit()
        {
            if (TryPlayBankClip(Bank?.mineHits, "mine_hit", 0.72f, 0.92f, 1.08f)) return;
            PlayClip(ref _mineHitClip, "af_sfx_mine_hit", 210f, 95f, 0.11f, 0.45f);
        }

        public static void PlayFishCatch()
        {
            PlayClip(ref _fishCatchClip, "af_sfx_fish_catch", 520f, 880f, 0.16f, 0.35f);
        }

        public static void PlayCraftSuccess()
        {
            if (TryPlayBankClip(Bank?.uiConfirms, "ui_confirm", 0.65f, 0.97f, 1.05f)) return;
            PlayClip(ref _craftSuccessClip, "af_sfx_craft_success", 440f, 660f, 0.20f, 0.35f);
        }

        public static void PlayAlert()
        {
            if (TryPlayBankClip(Bank?.uiDeclines, "ui_decline", 0.55f, 0.96f, 1.04f)) return;
            PlayClip(ref _alertClip, "af_sfx_alert", 740f, 520f, 0.14f, 0.30f);
        }

        public static void PlaySwordSwing()
        {
            if (TryPlayBankClip(Bank?.swordSwings, "sword_swing", 0.68f, 0.95f, 1.08f)) return;
            PlayMultiLayerClip(ref _swordSwingClip, "af_sfx_sword_swing", 0.11f, 0.34f, noiseMix: 0.45f,
                new SynthLayer { StartFreqHz = 620f, EndFreqHz = 190f, Amplitude = 0.65f, DecayPower = 2.2f },
                new SynthLayer { StartFreqHz = 1320f, EndFreqHz = 440f, Amplitude = 0.28f, DecayPower = 2.8f, HarmonicMetallic = true });
        }

        public static void PlayHeavySwing()
        {
            if (TryPlayBankClip(Bank?.heavySwings, "heavy_swing", 0.78f, 0.78f, 0.88f)) return;
            PlayMultiLayerClip(ref _heavySwingClip, "af_sfx_heavy_swing", 0.22f, 0.48f, noiseMix: 0.55f,
                new SynthLayer { StartFreqHz = 280f, EndFreqHz = 72f, Amplitude = 0.78f, DecayPower = 1.9f },
                new SynthLayer { StartFreqHz = 560f, EndFreqHz = 150f, Amplitude = 0.35f, DecayPower = 2.4f, HarmonicMetallic = true });
        }

        public static void PlayRangedShot()
        {
            if (TryPlayBankClip(Bank?.bowShots, "ranged_shot", 0.68f, 0.95f, 1.06f)) return;
            PlayMultiLayerClip(ref _rangedShotClip, "af_sfx_ranged_shot", 0.14f, 0.34f, noiseMix: 0.22f,
                new SynthLayer { StartFreqHz = 1040f, EndFreqHz = 320f, Amplitude = 0.70f, DecayPower = 2.4f },
                new SynthLayer { StartFreqHz = 1650f, EndFreqHz = 980f, Amplitude = 0.32f, DecayPower = 3.0f, HarmonicMetallic = true });
        }

        public static void PlayParryClang()
        {
            if (TryPlayBankClip(Bank?.parryClangs, "parry_clang", 0.88f, 0.96f, 1.08f)) return;
            PlayMultiLayerClip(ref _parryClangClip, "af_sfx_parry_clang", 0.34f, 0.55f, noiseMix: 0.18f,
                new SynthLayer { StartFreqHz = 1480f, EndFreqHz = 1360f, Amplitude = 0.62f, DecayPower = 1.5f, HarmonicMetallic = true },
                new SynthLayer { StartFreqHz = 2210f, EndFreqHz = 2090f, Amplitude = 0.48f, DecayPower = 1.8f, HarmonicMetallic = true },
                new SynthLayer { StartFreqHz = 3320f, EndFreqHz = 2980f, Amplitude = 0.32f, DecayPower = 2.2f, HarmonicMetallic = true },
                new SynthLayer { StartFreqHz = 180f, EndFreqHz = 70f, Amplitude = 0.45f, DecayPower = 3.5f });
        }

        public static void PlayShieldBlock()
        {
            if (TryPlayBankClip(Bank?.shieldBlocks, "shield_block", 0.78f, 0.90f, 1.04f)) return;
            PlayParryClang();
        }

        public static void PlayGuardBreak()
        {
            if (TryPlayBankClip(Bank?.guardBreaks, "guard_break", 0.82f, 0.82f, 0.92f)) return;
            PlayAlert();
        }

        public static void PlayChargeStart()
        {
            TryPlayBankClip(Bank?.chargeStarts, "charge_start", 0.52f, 0.92f, 1.00f);
        }

        public static void PlayChargeReady()
        {
            TryPlayBankClip(Bank?.chargeReadyChimes, "charge_ready", 0.70f, 1.04f, 1.10f);
        }

        public static void PlayChargedSlash()
        {
            bool played = TryPlayBankClip(Bank?.chargedSlashes, "charged_slash", 0.88f, 0.82f, 0.90f);
            bool playedSwing = TryPlayBankClip(Bank?.heavySwings, "charged_swing", 0.55f, 0.76f, 0.84f);
            if (!played && !playedSwing) PlayHeavySwing();
        }

        public static void PlayBowDraw()
        {
            TryPlayBankClip(Bank?.bowDraws, "bow_draw", 0.46f, 0.86f, 0.94f);
        }

        public static void PlayBowShot(bool fullDraw)
        {
            float vol = fullDraw ? 0.78f : 0.65f;
            float minP = fullDraw ? 0.90f : 1.02f;
            float maxP = fullDraw ? 0.98f : 1.12f;
            if (TryPlayBankClip(Bank?.bowShots, "bow_shot", vol, minP, maxP)) return;
            PlayRangedShot();
        }

        public static void PlayBowImpact()
        {
            if (TryPlayBankClip(Bank?.bowImpacts, "bow_impact", 0.74f, 0.94f, 1.08f)) return;
            PlayHitImpact(heavy: false);
        }

        public static void PlaySpellCast(int comboIndex)
        {
            AudioClip[] pool = comboIndex <= 0
                ? Bank?.spellCastLight
                : (comboIndex == 1 ? Bank?.spellCastMedium : Bank?.spellCastHeavy);
            float vol = comboIndex >= 2 ? 0.78f : 0.66f;
            if (TryPlayBankClip(pool, $"spell_cast_{comboIndex}", vol, 0.95f, 1.05f)) return;
            PlayRangedShot();
        }

        public static void PlaySpellImpact()
        {
            if (TryPlayBankClip(Bank?.spellImpacts, "spell_impact", 0.74f, 0.93f, 1.08f)) return;
            PlayHitImpact(heavy: false);
        }

        public static void PlayWoodChop()
        {
            if (TryPlayBankClip(Bank?.woodChops, "wood_chop", 0.72f, 0.92f, 1.08f)) return;
            PlayMineHit();
        }

        public static void PlayChestOpen()
        {
            if (TryPlayBankClip(Bank?.chestOpens, "chest_open", 0.68f, 0.95f, 1.05f)) return;
            PlayClick();
        }

        public static void PlayTeleport()
        {
            TryPlayBankClip(Bank?.teleports, "teleport", 0.75f, 0.96f, 1.04f);
        }

        public static void PlayEquipItem()
        {
            if (TryPlayBankClip(Bank?.uiEquips, "ui_equip", 0.65f, 0.96f, 1.06f)) return;
            PlayClick();
        }

        public static void PlayEnemyDeath()
        {
            TryPlayBankClip(Bank?.enemyDeaths, "enemy_death", 0.72f, 0.90f, 1.05f);
        }

        public static void PlayPlayerHurt()
        {
            if (TryPlayBankClip(Bank?.playerHurts, "player_hurt", 0.74f, 0.92f, 1.05f)) return;
            PlayAlert();
        }

        public static void PlayFootstep(FootstepSurface surface, bool isRunning, bool isSprinting, bool heavyArmor)
        {
            var bank = Bank;
            if (bank == null) return;

            AudioClip[] clips;
            switch (surface)
            {
                case FootstepSurface.Dirt:
                    clips = isRunning ? bank.footstepDirtRun : bank.footstepDirtWalk;
                    break;
                case FootstepSurface.Stone:
                    clips = isRunning ? bank.footstepStoneRun : bank.footstepStoneWalk;
                    break;
                case FootstepSurface.Wood:
                    clips = isRunning ? bank.footstepWoodRun : bank.footstepWoodWalk;
                    break;
                default:
                    clips = isRunning ? bank.footstepGrassRun : bank.footstepGrassWalk;
                    break;
            }

            float vol = isSprinting ? 0.56f : (isRunning ? 0.44f : 0.28f);
            TryPlayBankClip(clips, $"step_{surface}_{(isRunning ? "r" : "w")}", vol, 0.93f, 1.07f);

            if (heavyArmor)
            {
                AudioClip[] chainClips = (isRunning || isSprinting) ? bank.footstepChainRun : bank.footstepChainWalk;
                TryPlayBankClip(chainClips, (isRunning || isSprinting) ? "step_chain_r" : "step_chain_w", vol * 0.36f, 0.94f, 1.06f);
            }
        }

        public static void PlayParryCueGlint()
        {
            PlayMultiLayerClip(ref _parryCueGlintClip, "af_sfx_parry_cue_glint", 0.14f, 0.38f, noiseMix: 0.05f,
                new SynthLayer { StartFreqHz = 1950f, EndFreqHz = 2850f, Amplitude = 0.65f, DecayPower = 2.4f, HarmonicMetallic = true },
                new SynthLayer { StartFreqHz = 3120f, EndFreqHz = 4150f, Amplitude = 0.35f, DecayPower = 3.0f, HarmonicMetallic = true });
        }

        public static void PlayUnparryableCue()
        {
            PlayMultiLayerClip(ref _unparryableCueClip, "af_sfx_unparryable_cue", 0.38f, 0.48f, noiseMix: 0.25f,
                new SynthLayer { StartFreqHz = 110f, EndFreqHz = 58f, Amplitude = 0.80f, DecayPower = 1.4f },
                new SynthLayer { StartFreqHz = 215f, EndFreqHz = 128f, Amplitude = 0.45f, DecayPower = 1.8f });
        }

        public static void PlayRiposteImpact()
        {
            if (TryPlayBankClip(Bank?.riposteImpacts, "riposte", 0.90f, 0.86f, 0.94f))
            {
                TryPlayBankClip(Bank?.hitHeavy, "riposte_punch", 0.45f, 0.80f, 0.88f);
                return;
            }
            PlayMultiLayerClip(ref _riposteClip, "af_sfx_riposte", 0.30f, 0.58f, noiseMix: 0.30f,
                new SynthLayer { StartFreqHz = 120f, EndFreqHz = 38f, Amplitude = 0.85f, DecayPower = 2.0f },
                new SynthLayer { StartFreqHz = 980f, EndFreqHz = 420f, Amplitude = 0.48f, DecayPower = 2.5f, HarmonicMetallic = true });
        }

        public static void PlayDodgeWhoosh()
        {
            if (TryPlayBankClip(Bank?.dodgeWhooshes, "dodge", 0.58f, 0.94f, 1.08f)) return;
            PlayMultiLayerClip(ref _dodgeWhooshClip, "af_sfx_dodge_whoosh", 0.14f, 0.30f, noiseMix: 0.65f,
                new SynthLayer { StartFreqHz = 420f, EndFreqHz = 140f, Amplitude = 0.55f, DecayPower = 2.6f });
        }

        public static void PlayHitImpact(bool heavy)
        {
            if (heavy)
            {
                if (TryPlayBankClip(Bank?.hitHeavy, "hit_heavy", 0.82f, 0.84f, 0.95f)) return;
                PlayMultiLayerClip(ref _hitHeavyClip, "af_sfx_hit_heavy", 0.14f, 0.45f, noiseMix: 0.40f,
                    new SynthLayer { StartFreqHz = 145f, EndFreqHz = 45f, Amplitude = 0.80f, DecayPower = 2.4f },
                    new SynthLayer { StartFreqHz = 520f, EndFreqHz = 190f, Amplitude = 0.35f, DecayPower = 3.2f, HarmonicMetallic = true });
            }
            else
            {
                if (TryPlayBankClip(Bank?.hitLight, "hit_light", 0.72f, 0.95f, 1.10f)) return;
                PlayMultiLayerClip(ref _hitLightClip, "af_sfx_hit_light", 0.10f, 0.36f, noiseMix: 0.38f,
                    new SynthLayer { StartFreqHz = 210f, EndFreqHz = 75f, Amplitude = 0.72f, DecayPower = 2.8f },
                    new SynthLayer { StartFreqHz = 760f, EndFreqHz = 310f, Amplitude = 0.28f, DecayPower = 3.5f, HarmonicMetallic = true });
            }
        }

        public static void PlayFlaskDrink()
        {
            bool drank = TryPlayBankClip(Bank?.flaskDrinks, "flask_drink", 0.72f, 0.97f, 1.04f);
            bool healed = TryPlayBankClip(Bank?.flaskHeals, "flask_heal", 0.42f, 1.00f, 1.04f);
            if (drank || healed) return;
            PlayClip(ref _flaskDrinkClip, "af_sfx_flask_drink", 380f, 760f, 0.22f, 0.34f);
        }

        public static void PlayWeaponSwap()
        {
            if (TryPlayBankClip(Bank?.weaponSwaps, "weapon_swap", 0.65f, 0.95f, 1.06f)) return;
            PlayClip(ref _weaponSwapClip, "af_sfx_weapon_swap", 540f, 720f, 0.08f, 0.24f);
        }

        public static void PlayBossRoar()
        {
            if (TryPlayBankClip(Bank?.bossRoars, "boss_roar", 0.82f, 0.78f, 0.88f)) return;
            PlayMultiLayerClip(ref _bossRoarClip, "af_sfx_boss_roar", 0.55f, 0.55f, noiseMix: 0.38f,
                new SynthLayer { StartFreqHz = 145f, EndFreqHz = 52f, Amplitude = 0.85f, DecayPower = 1.3f },
                new SynthLayer { StartFreqHz = 218f, EndFreqHz = 78f, Amplitude = 0.52f, DecayPower = 1.5f });
        }

        public static void PlayBossSlam()
        {
            if (TryPlayBankClip(Bank?.bossSlams, "boss_slam", 0.86f, 0.85f, 0.95f)) return;
            PlayMultiLayerClip(ref _bossSlamClip, "af_sfx_boss_slam", 0.40f, 0.58f, noiseMix: 0.45f,
                new SynthLayer { StartFreqHz = 95f, EndFreqHz = 32f, Amplitude = 0.90f, DecayPower = 1.8f },
                new SynthLayer { StartFreqHz = 190f, EndFreqHz = 64f, Amplitude = 0.42f, DecayPower = 2.4f });
        }

        public static void PlayWaterSplash()
        {
            if (TryPlayBankClip(Bank?.waterSplashes, "water_splash", 0.65f, 0.93f, 1.07f)) return;
            PlayMultiLayerClip(ref _waterSplashClip, "af_sfx_water_splash", 0.18f, 0.36f, noiseMix: 0.62f,
                new SynthLayer { StartFreqHz = 540f, EndFreqHz = 960f, Amplitude = 0.52f, DecayPower = 2.5f });
        }

        public static void PlayPlantSeed()
        {
            PlayClip(ref _plantSeedClip, "af_sfx_plant_seed", 340f, 520f, 0.10f, 0.28f);
        }

        public static void PlayHarvestPop(bool isGold = false)
        {
            PlayMultiLayerClip(ref _harvestPopClip, "af_sfx_harvest_pop", 0.22f, 0.42f, noiseMix: 0.10f,
                new SynthLayer { StartFreqHz = isGold ? 660f : 520f, EndFreqHz = isGold ? 1320f : 980f, Amplitude = 0.72f, DecayPower = 2.0f },
                new SynthLayer { StartFreqHz = 990f, EndFreqHz = 1480f, Amplitude = isGold ? 0.55f : 0.28f, DelayFraction = 0.35f, DecayPower = 2.4f });
        }

        public static void PlayGoldCoin()
        {
            if (TryPlayBankClip(Bank?.uiBuySells, "ui_buy_sell", 0.65f, 0.97f, 1.05f)) return;
            PlayMultiLayerClip(ref _goldCoinClip, "af_sfx_gold_coin", 0.20f, 0.38f, noiseMix: 0.02f,
                new SynthLayer { StartFreqHz = 987f, EndFreqHz = 987f, Amplitude = 0.58f, DecayPower = 2.2f, HarmonicMetallic = true },
                new SynthLayer { StartFreqHz = 1318f, EndFreqHz = 1318f, Amplitude = 0.62f, DelayFraction = 0.38f, DecayPower = 2.4f, HarmonicMetallic = true });
        }

        public static void PlayMorningChime()
        {
            PlayMultiLayerClip(ref _morningChimeClip, "af_sfx_morning_chime", 0.48f, 0.40f, noiseMix: 0.02f,
                new SynthLayer { StartFreqHz = 523f, EndFreqHz = 523f, Amplitude = 0.50f, DecayPower = 1.6f },
                new SynthLayer { StartFreqHz = 659f, EndFreqHz = 659f, Amplitude = 0.52f, DelayFraction = 0.28f, DecayPower = 1.6f },
                new SynthLayer { StartFreqHz = 784f, EndFreqHz = 784f, Amplitude = 0.60f, DelayFraction = 0.56f, DecayPower = 1.5f });
        }

        public static void PlayEndingFanfare()
        {
            PlayMultiLayerClip(ref _endingFanfareClip, "af_sfx_ending_fanfare", 0.72f, 0.50f, noiseMix: 0.04f,
                new SynthLayer { StartFreqHz = 523f, EndFreqHz = 523f, Amplitude = 0.55f, DecayPower = 1.4f },
                new SynthLayer { StartFreqHz = 659f, EndFreqHz = 659f, Amplitude = 0.55f, DelayFraction = 0.20f, DecayPower = 1.4f },
                new SynthLayer { StartFreqHz = 784f, EndFreqHz = 784f, Amplitude = 0.60f, DelayFraction = 0.40f, DecayPower = 1.4f },
                new SynthLayer { StartFreqHz = 1046f, EndFreqHz = 1046f, Amplitude = 0.75f, DelayFraction = 0.60f, DecayPower = 1.2f, HarmonicMetallic = true });
        }

        public static void PlayHarvestComboPop(int comboStep, bool isMutated)
        {
            int idx = Mathf.Clamp(comboStep, 0, _comboPopClips.Length - 1);
            float baseHz = 523.25f * Mathf.Pow(1.09f, idx);
            float gain = isMutated ? 0.52f : 0.36f;
            PlayMultiLayerClip(ref _comboPopClips[idx], $"af_sfx_combo_pop_{idx}", isMutated ? 0.24f : 0.14f, gain, noiseMix: 0.03f,
                new SynthLayer { StartFreqHz = baseHz, EndFreqHz = baseHz * 1.45f, Amplitude = 0.75f, DecayPower = 2.2f },
                new SynthLayer { StartFreqHz = baseHz * 1.5f, EndFreqHz = baseHz * 2.0f, Amplitude = isMutated ? 0.55f : 0.25f, DelayFraction = 0.25f, DecayPower = 2.4f, HarmonicMetallic = isMutated });
        }

        public static void PlayGachaReveal()
        {
            PlayMultiLayerClip(ref _gachaRevealClip, "af_sfx_gacha_reveal", 0.65f, 0.50f, noiseMix: 0.05f,
                new SynthLayer { StartFreqHz = 587f, EndFreqHz = 587f, Amplitude = 0.55f, DecayPower = 1.6f },
                new SynthLayer { StartFreqHz = 784f, EndFreqHz = 784f, Amplitude = 0.55f, DelayFraction = 0.22f, DecayPower = 1.6f },
                new SynthLayer { StartFreqHz = 1175f, EndFreqHz = 1318f, Amplitude = 0.78f, DelayFraction = 0.45f, DecayPower = 1.3f, HarmonicMetallic = true });
        }

        public static void PlayRankUpFanfare()
        {
            PlayMultiLayerClip(ref _rankUpFanfareClip, "af_sfx_rank_up", 0.55f, 0.48f, noiseMix: 0.03f,
                new SynthLayer { StartFreqHz = 440f, EndFreqHz = 554f, Amplitude = 0.55f, DecayPower = 1.5f },
                new SynthLayer { StartFreqHz = 659f, EndFreqHz = 880f, Amplitude = 0.72f, DelayFraction = 0.32f, DecayPower = 1.4f, HarmonicMetallic = true });
        }

        public static void PlaySoilUpgrade()
        {
            PlayMultiLayerClip(ref _soilUpgradeClip, "af_sfx_soil_upgrade", 0.24f, 0.42f, noiseMix: 0.12f,
                new SynthLayer { StartFreqHz = 360f, EndFreqHz = 720f, Amplitude = 0.68f, DecayPower = 2.0f },
                new SynthLayer { StartFreqHz = 740f, EndFreqHz = 990f, Amplitude = 0.42f, DelayFraction = 0.30f, DecayPower = 2.4f, HarmonicMetallic = true });
        }

        public static void PlayFishingCast()
        {
            PlayMultiLayerClip(ref _fishCastClip, "af_sfx_fish_cast", 0.26f, 0.40f, noiseMix: 0.24f,
                new SynthLayer { StartFreqHz = 520f, EndFreqHz = 210f, Amplitude = 0.65f, DecayPower = 2.2f },
                new SynthLayer { StartFreqHz = 280f, EndFreqHz = 180f, Amplitude = 0.45f, DelayFraction = 0.48f, DecayPower = 2.6f });
        }

        public static void PlayBobberBite()
        {
            PlayMultiLayerClip(ref _bobberBiteClip, "af_sfx_bobber_bite", 0.28f, 0.48f, noiseMix: 0.14f,
                new SynthLayer { StartFreqHz = 740f, EndFreqHz = 1180f, Amplitude = 0.68f, DecayPower = 2.1f, HarmonicMetallic = true },
                new SynthLayer { StartFreqHz = 1120f, EndFreqHz = 1480f, Amplitude = 0.60f, DelayFraction = 0.35f, DecayPower = 2.2f, HarmonicMetallic = true });
        }

        public static void PlayReelTick()
        {
            PlayMultiLayerClip(ref _reelTickClip, "af_sfx_reel_tick", 0.08f, 0.26f, noiseMix: 0.06f,
                new SynthLayer { StartFreqHz = 620f, EndFreqHz = 760f, Amplitude = 0.55f, DecayPower = 3.0f, HarmonicMetallic = true });
        }

        public static void PlayRecordFanfare()
        {
            PlayMultiLayerClip(ref _recordFanfareClip, "af_sfx_record_fanfare", 0.62f, 0.50f, noiseMix: 0.03f,
                new SynthLayer { StartFreqHz = 587f, EndFreqHz = 587f, Amplitude = 0.55f, DecayPower = 1.5f },
                new SynthLayer { StartFreqHz = 784f, EndFreqHz = 784f, Amplitude = 0.55f, DelayFraction = 0.20f, DecayPower = 1.5f },
                new SynthLayer { StartFreqHz = 1175f, EndFreqHz = 1318f, Amplitude = 0.72f, DelayFraction = 0.44f, DecayPower = 1.2f, HarmonicMetallic = true });
        }

        public static void PlayTreasureOpen()
        {
            PlayMultiLayerClip(ref _treasureOpenClip, "af_sfx_treasure_open", 0.52f, 0.48f, noiseMix: 0.04f,
                new SynthLayer { StartFreqHz = 659f, EndFreqHz = 880f, Amplitude = 0.60f, DecayPower = 1.8f, HarmonicMetallic = true },
                new SynthLayer { StartFreqHz = 988f, EndFreqHz = 1568f, Amplitude = 0.70f, DelayFraction = 0.28f, DecayPower = 1.5f, HarmonicMetallic = true });
        }

        public static void PlayBobberNibble()
        {
            PlayMultiLayerClip(ref _bobberNibbleClip, "af_sfx_bobber_nibble", 0.14f, 0.34f, noiseMix: 0.18f,
                new SynthLayer { StartFreqHz = 320f, EndFreqHz = 480f, Amplitude = 0.58f, DecayPower = 2.6f });
        }

        public static void PlayLineStrainCreak()
        {
            PlayMultiLayerClip(ref _lineStrainClip, "af_sfx_line_strain", 0.16f, 0.28f, noiseMix: 0.22f,
                new SynthLayer { StartFreqHz = 210f, EndFreqHz = 165f, Amplitude = 0.50f, DecayPower = 2.2f, HarmonicMetallic = true });
        }

        public static void PlayReelTickPitched(float progress01)
        {
            EnsureInitialized();
            if (Application.isBatchMode || !Application.isPlaying) return;
            if (_masterVolume <= 0.001f || _sfxVolume <= 0.001f) return;

            EnsureAudioSource();
            if (_pitchedSfxSource == null) return;
            if (_reelTickClip == null)
            {
                _reelTickClip = CreateMultiLayerClip("af_sfx_reel_tick", 0.08f, 0.26f, 0.06f,
                    new[] { new SynthLayer { StartFreqHz = 620f, EndFreqHz = 760f, Amplitude = 0.55f, DecayPower = 3.0f, HarmonicMetallic = true } });
            }
            if (_reelTickClip != null)
            {
                _pitchedSfxSource.pitch = Mathf.Lerp(0.86f, 1.54f, Mathf.Clamp01(progress01));
                _pitchedSfxSource.PlayOneShot(_reelTickClip, _sfxVolume);
            }
        }

        public static void PlayAnvilStrikePitched(int strikeIndex, bool perfect)
        {
            EnsureInitialized();
            if (Application.isBatchMode || !Application.isPlaying) return;
            if (_masterVolume <= 0.001f || _sfxVolume <= 0.001f) return;

            EnsureAudioSource();
            if (_pitchedSfxSource == null) return;
            if (_anvilStrikeClip == null)
            {
                _anvilStrikeClip = CreateMultiLayerClip("af_sfx_anvil_strike", 0.24f, 0.52f, 0.14f,
                    new[]
                    {
                        new SynthLayer { StartFreqHz = 1120f, EndFreqHz = 880f, Amplitude = 0.70f, DecayPower = 2.0f, HarmonicMetallic = true },
                        new SynthLayer { StartFreqHz = 1860f, EndFreqHz = 1480f, Amplitude = 0.45f, DecayPower = 2.6f, HarmonicMetallic = true },
                        new SynthLayer { StartFreqHz = 190f, EndFreqHz = 65f, Amplitude = 0.45f, DecayPower = 3.2f }
                    });
            }
            if (_anvilStrikeClip != null)
            {
                _pitchedSfxSource.pitch = Mathf.Clamp(0.88f + strikeIndex * 0.11f + (perfect ? 0.16f : 0f), 0.8f, 1.55f);
                _pitchedSfxSource.PlayOneShot(_anvilStrikeClip, _sfxVolume);
            }
        }

        public static void PlaySweetSpotMineCrit()
        {
            PlayMultiLayerClip(ref _sweetSpotMineClip, "af_sfx_sweet_spot_mine", 0.22f, 0.52f, noiseMix: 0.20f,
                new SynthLayer { StartFreqHz = 920f, EndFreqHz = 1520f, Amplitude = 0.65f, DecayPower = 2.2f, HarmonicMetallic = true },
                new SynthLayer { StartFreqHz = 160f, EndFreqHz = 55f, Amplitude = 0.60f, DecayPower = 2.8f });
        }

        public static void PlayItemShatter()
        {
            PlayMultiLayerClip(ref _itemShatterClip, "af_sfx_item_shatter", 0.42f, 0.56f, noiseMix: 0.58f,
                new SynthLayer { StartFreqHz = 420f, EndFreqHz = 95f, Amplitude = 0.78f, DecayPower = 1.8f, HarmonicMetallic = true },
                new SynthLayer { StartFreqHz = 1280f, EndFreqHz = 360f, Amplitude = 0.42f, DelayFraction = 0.15f, DecayPower = 2.4f, HarmonicMetallic = true });
        }

        public static void PlayGreatSuccessFanfare()
        {
            PlayMultiLayerClip(ref _greatSuccessClip, "af_sfx_great_success", 0.60f, 0.52f, noiseMix: 0.04f,
                new SynthLayer { StartFreqHz = 587f, EndFreqHz = 587f, Amplitude = 0.55f, DecayPower = 1.5f, HarmonicMetallic = true },
                new SynthLayer { StartFreqHz = 880f, EndFreqHz = 880f, Amplitude = 0.60f, DelayFraction = 0.20f, DecayPower = 1.4f, HarmonicMetallic = true },
                new SynthLayer { StartFreqHz = 1175f, EndFreqHz = 1480f, Amplitude = 0.75f, DelayFraction = 0.42f, DecayPower = 1.2f, HarmonicMetallic = true });
        }

        public static void PlaySimmerBubbleTick(int beatIndex = 0, bool isPerfect = false)
        {
            EnsureInitialized();
            if (Application.isBatchMode || !Application.isPlaying) return;
            if (_masterVolume <= 0.001f || _sfxVolume <= 0.001f) return;

            EnsureAudioSource();
            if (_pitchedSfxSource == null) return;
            if (_simmerBubbleClip == null)
            {
                _simmerBubbleClip = CreateMultiLayerClip("af_sfx_simmer_bubble", 0.14f, 0.36f, 0.12f,
                    new[]
                    {
                        new SynthLayer { StartFreqHz = 360f, EndFreqHz = 760f, Amplitude = 0.70f, DecayPower = 2.4f },
                        new SynthLayer { StartFreqHz = 680f, EndFreqHz = 1120f, Amplitude = 0.40f, DelayFraction = 0.25f, DecayPower = 2.8f }
                    });
            }
            if (_simmerBubbleClip != null)
            {
                _pitchedSfxSource.pitch = Mathf.Clamp(0.92f + beatIndex * 0.10f + (isPerfect ? 0.18f : 0f), 0.85f, 1.55f);
                _pitchedSfxSource.PlayOneShot(_simmerBubbleClip, _sfxVolume);
            }
        }

        public static void PlayPotionBrewComplete()
        {
            PlayMultiLayerClip(ref _potionBrewClip, "af_sfx_potion_brew", 0.36f, 0.46f, noiseMix: 0.08f,
                new SynthLayer { StartFreqHz = 440f, EndFreqHz = 660f, Amplitude = 0.55f, DecayPower = 1.9f },
                new SynthLayer { StartFreqHz = 660f, EndFreqHz = 990f, Amplitude = 0.65f, DelayFraction = 0.30f, DecayPower = 1.8f, HarmonicMetallic = true });
        }

        public static void PlayMasterpieceChime()
        {
            PlayMultiLayerClip(ref _masterpieceChimeClip, "af_sfx_masterpiece_chime", 0.64f, 0.54f, noiseMix: 0.04f,
                new SynthLayer { StartFreqHz = 659f, EndFreqHz = 659f, Amplitude = 0.58f, DecayPower = 1.5f, HarmonicMetallic = true },
                new SynthLayer { StartFreqHz = 987f, EndFreqHz = 987f, Amplitude = 0.62f, DelayFraction = 0.22f, DecayPower = 1.4f, HarmonicMetallic = true },
                new SynthLayer { StartFreqHz = 1318f, EndFreqHz = 1568f, Amplitude = 0.78f, DelayFraction = 0.44f, DecayPower = 1.2f, HarmonicMetallic = true });
        }

        private static void PlayMultiLayerClip(
            ref AudioClip clip,
            string clipName,
            float durationSeconds,
            float masterGain,
            float noiseMix,
            params SynthLayer[] layers)
        {
            EnsureInitialized();
            if (Application.isBatchMode || !Application.isPlaying) return;
            if (_masterVolume <= 0.001f || _sfxVolume <= 0.001f) return;

            EnsureAudioSource();
            if (_sfxSource == null) return;

            if (clip == null)
            {
                clip = CreateMultiLayerClip(clipName, durationSeconds, masterGain, noiseMix, layers);
            }

            if (clip != null)
            {
                _sfxSource.PlayOneShot(clip, _sfxVolume);
            }
        }

        private static AudioClip CreateMultiLayerClip(
            string name,
            float durationSeconds,
            float masterGain,
            float noiseMix,
            SynthLayer[] layers)
        {
            const int sampleRate = 22050;
            int sampleCount = Mathf.Max(64, Mathf.RoundToInt(sampleRate * durationSeconds));
            var samples = new float[sampleCount];
            var phases = new double[layers != null ? layers.Length : 0];
            uint noiseSeed = (uint)(name.GetHashCode() ^ 0x51F2A3B1);
            float lpNoise = 0f;

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float sum = 0f;

                if (layers != null)
                {
                    for (int l = 0; l < layers.Length; l++)
                    {
                        ref readonly var layer = ref layers[l];
                        if (t < layer.DelayFraction) continue;
                        float lt = Mathf.Clamp01((t - layer.DelayFraction) / Mathf.Max(0.05f, 1f - layer.DelayFraction));
                        float freq = Mathf.Lerp(layer.StartFreqHz, layer.EndFreqHz, lt);
                        phases[l] += (2.0 * System.Math.PI * freq) / sampleRate;

                        float attack = Mathf.Clamp01(lt / 0.05f);
                        float decay = Mathf.Pow(1f - lt, Mathf.Max(1f, layer.DecayPower));
                        float wave = Mathf.Sin((float)phases[l]);
                        if (layer.HarmonicMetallic)
                        {
                            wave = wave * 0.72f + Mathf.Sin((float)(phases[l] * 2.41f)) * 0.28f;
                        }
                        sum += wave * attack * decay * layer.Amplitude;
                    }
                }

                if (noiseMix > 0.001f)
                {
                    noiseSeed = noiseSeed * 1664525u + 1013904223u;
                    float white = ((noiseSeed & 0xFFFF) / 32768f) - 1f;
                    lpNoise = lpNoise * 0.62f + white * 0.38f;
                    float nEnv = Mathf.Clamp01(t / 0.06f) * Mathf.Pow(1f - t, 2.2f);
                    sum += lpNoise * nEnv * noiseMix;
                }

                samples[i] = Mathf.Clamp(sum * masterGain, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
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

        private static bool TryPlayBankClip(
            AudioClip[] clips,
            string slotKey,
            float volumeScale = 1f,
            float minPitch = 0.96f,
            float maxPitch = 1.04f)
        {
            if (clips == null || clips.Length == 0) return false;

            EnsureInitialized();
            if (Application.isBatchMode || !Application.isPlaying) return true;
            if (_masterVolume <= 0.001f || _sfxVolume <= 0.001f) return true;

            EnsureAudioSource();
            if (_sfxPool[0] == null) return false;

            int idx = Random.Range(0, clips.Length);
            if (clips.Length > 1 && _lastClipIndex.TryGetValue(slotKey, out int lastIdx) && idx == lastIdx)
            {
                idx = (idx + Random.Range(1, clips.Length)) % clips.Length;
            }
            _lastClipIndex[slotKey] = idx;

            AudioClip clip = clips[idx];
            if (clip == null) return false;

            AudioSource src = _sfxPool[_sfxPoolCursor];
            _sfxPoolCursor = (_sfxPoolCursor + 1) % _sfxPool.Length;
            if (src == null) return false;

            src.pitch = Mathf.Approximately(minPitch, maxPitch) ? minPitch : Random.Range(minPitch, maxPitch);
            src.PlayOneShot(clip, Mathf.Clamp01(_sfxVolume * volumeScale));
            return true;
        }

        private static void EnsureAudioSource()
        {
            if (_sfxSource != null && _sfxPool[0] != null) return;

            var host = new GameObject("AFAudioSfxHost");
            host.hideFlags = HideFlags.HideAndDontSave;
            Object.DontDestroyOnLoad(host);

            for (int i = 0; i < _sfxPool.Length; i++)
            {
                var src = host.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                _sfxPool[i] = src;
            }
            _sfxSource = _sfxPool[0];

            _pitchedSfxSource = host.AddComponent<AudioSource>();
            _pitchedSfxSource.playOnAwake = false;
            _pitchedSfxSource.spatialBlend = 0f;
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

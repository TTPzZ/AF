using System.Collections.Generic;
using AF.Client.Core;
using UnityEditor;
using UnityEngine;

namespace AF.Client.Editor
{
    public static class AFAudioBankBuilder
    {
        public const string BankAssetPath = "Assets/_Project/Resources/AFAudioBank.asset";

        private const string TomMusicRoot = "Assets/Art/05_Audio/TomMusic/";
        private const string LeohpazRoot = "Assets/Leohpaz/RPG_Essentials_Free/";
        private const string FootstepsRoot = "Assets/Footsteps - Essentials/";

        public static AFAudioBank BuildOrUpdateAudioBank()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project"))
            {
                AssetDatabase.CreateFolder("Assets", "_Project");
            }
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Resources"))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Resources");
            }

            var bank = AssetDatabase.LoadAssetAtPath<AFAudioBank>(BankAssetPath);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<AFAudioBank>();
                AssetDatabase.CreateAsset(bank, BankAssetPath);
            }

            // Melee & Defense
            bank.swordSwings = LoadClips(
                TomMusicRoot + "Attacks/Sword/Sword Attack 1.ogg",
                TomMusicRoot + "Attacks/Sword/Sword Attack 2.ogg",
                TomMusicRoot + "Attacks/Sword/Sword Attack 3.ogg",
                LeohpazRoot + "10_Battle_SFX/22_Slash_04.wav");

            bank.heavySwings = LoadClips(
                TomMusicRoot + "Attacks/Sword/Sword Attack 2.ogg",
                TomMusicRoot + "Attacks/Sword/Sword Attack 3.ogg",
                LeohpazRoot + "12_Player_Movement_SFX/56_Attack_03.wav");

            bank.hitLight = LoadClips(
                TomMusicRoot + "Attacks/Sword/Sword Impact Hit 1.ogg",
                TomMusicRoot + "Attacks/Sword/Sword Impact Hit 2.ogg",
                LeohpazRoot + "10_Battle_SFX/15_Impact_flesh_02.wav");

            bank.hitHeavy = LoadClips(
                TomMusicRoot + "Attacks/Sword/Sword Impact Hit 2.ogg",
                TomMusicRoot + "Attacks/Sword/Sword Impact Hit 3.ogg",
                LeohpazRoot + "12_Player_Movement_SFX/61_Hit_03.wav");

            bank.riposteImpacts = LoadClips(
                TomMusicRoot + "Attacks/Sword/Sword Impact Hit 3.ogg",
                LeohpazRoot + "8_Atk_Magic_SFX/04_Fire_explosion_04_medium.wav");

            bank.parryClangs = LoadClips(
                TomMusicRoot + "Attacks/Sword/Sword Parry 1.ogg",
                TomMusicRoot + "Attacks/Sword/Sword Parry 2.ogg",
                TomMusicRoot + "Attacks/Sword/Sword Parry 3.ogg");

            bank.shieldBlocks = LoadClips(
                TomMusicRoot + "Attacks/Sword/Sword Blocked 1.ogg",
                TomMusicRoot + "Attacks/Sword/Sword Blocked 2.ogg",
                TomMusicRoot + "Attacks/Sword/Sword Blocked 3.ogg",
                LeohpazRoot + "10_Battle_SFX/39_Block_03.wav");

            bank.guardBreaks = LoadClips(
                LeohpazRoot + "8_Buffs_Heals_SFX/21_Debuff_01.wav",
                TomMusicRoot + "Attacks/Bow/Bow Blocked 2.ogg");

            bank.chargeStarts = LoadClips(
                LeohpazRoot + "8_Atk_Magic_SFX/45_Charge_05.wav");

            bank.chargeReadyChimes = LoadClips(
                LeohpazRoot + "8_Buffs_Heals_SFX/16_Atk_buff_04.wav");

            bank.chargedSlashes = LoadClips(
                TomMusicRoot + "Spells/Rock Meteor Throw 1.ogg",
                TomMusicRoot + "Spells/Wave Attack 1.ogg",
                LeohpazRoot + "8_Atk_Magic_SFX/30_Earth_02.wav");

            bank.dodgeWhooshes = LoadClips(
                LeohpazRoot + "10_Battle_SFX/35_Miss_Evade_02.wav",
                LeohpazRoot + "8_Atk_Magic_SFX/25_Wind_01.wav");

            bank.weaponSwaps = LoadClips(
                TomMusicRoot + "Attacks/Sword/Sword Unsheath 1.ogg",
                TomMusicRoot + "Attacks/Sword/Sword Unsheath 2.ogg",
                TomMusicRoot + "Attacks/Sword/Sword Sheath 1.ogg",
                LeohpazRoot + "10_UI_Menu_SFX/070_Equip_10.wav");

            bank.flaskDrinks = LoadClips(
                LeohpazRoot + "10_UI_Menu_SFX/051_use_item_01.wav");

            bank.flaskHeals = LoadClips(
                LeohpazRoot + "8_Buffs_Heals_SFX/02_Heal_02.wav");

            bank.enemyDeaths = LoadClips(
                LeohpazRoot + "10_Battle_SFX/69_Enemy_death_01.wav");

            bank.playerHurts = LoadClips(
                LeohpazRoot + "10_Battle_SFX/77_flesh_02.wav",
                LeohpazRoot + "12_Player_Movement_SFX/61_Hit_03.wav");

            // Ranged & Magic
            bank.bowDraws = LoadClips(
                TomMusicRoot + "Attacks/Bow/Bow Take Out 1.ogg");

            bank.bowShots = LoadClips(
                TomMusicRoot + "Attacks/Bow/Bow Attack 1.ogg",
                TomMusicRoot + "Attacks/Bow/Bow Attack 2.ogg");

            bank.bowImpacts = LoadClips(
                TomMusicRoot + "Attacks/Bow/Bow Impact Hit 1.ogg",
                TomMusicRoot + "Attacks/Bow/Bow Impact Hit 2.ogg",
                TomMusicRoot + "Attacks/Bow/Bow Impact Hit 3.ogg");

            bank.spellCastLight = LoadClips(
                TomMusicRoot + "Spells/Ice Throw 1.ogg",
                TomMusicRoot + "Spells/Ice Throw 2.ogg");

            bank.spellCastMedium = LoadClips(
                TomMusicRoot + "Spells/Fireball 1.ogg",
                TomMusicRoot + "Spells/Fireball 2.ogg",
                TomMusicRoot + "Spells/Fireball 3.ogg");

            bank.spellCastHeavy = LoadClips(
                TomMusicRoot + "Spells/Rock Meteor Throw 2.ogg",
                TomMusicRoot + "Spells/Rock Meteor Swarm 1.ogg",
                LeohpazRoot + "8_Atk_Magic_SFX/04_Fire_explosion_04_medium.wav");

            bank.spellImpacts = LoadClips(
                TomMusicRoot + "Spells/Spell Impact 1.ogg",
                TomMusicRoot + "Spells/Spell Impact 2.ogg",
                TomMusicRoot + "Spells/Spell Impact 3.ogg");

            // Boss
            bank.bossRoars = LoadClips(
                LeohpazRoot + "10_Battle_SFX/03_Claw_03.wav",
                LeohpazRoot + "8_Atk_Magic_SFX/18_Thunder_02.wav");

            bank.bossSlams = LoadClips(
                LeohpazRoot + "8_Atk_Magic_SFX/30_Earth_02.wav",
                TomMusicRoot + "Spells/Rock Meteor Swarm 2.ogg");

            // Footsteps (6 curated clips per surface/gait from Footsteps - Essentials + TomMusic Chain armor)
            bank.footstepGrassWalk = LoadNumberedFootsteps(FootstepsRoot + "Footsteps_Grass/Footsteps_Grass_Walk/Footsteps_Walk_Grass_Mono_", ".wav", 6);
            bank.footstepGrassRun = LoadNumberedFootsteps(FootstepsRoot + "Footsteps_Grass/Footsteps_Grass_Run/Footsteps_Grass_Run_", ".wav", 6);
            bank.footstepDirtWalk = LoadNumberedFootsteps(FootstepsRoot + "Footsteps_DirtyGround/Footsteps_DirtyGround_Walk/Footsteps_DirtyGround_Walk_", ".wav", 6);
            bank.footstepDirtRun = LoadNumberedFootsteps(FootstepsRoot + "Footsteps_DirtyGround/Footsteps_DirtyGround_Run/Footsteps_DirtyGround_Run_", ".wav", 6);
            bank.footstepStoneWalk = LoadNumberedFootsteps(FootstepsRoot + "Footsteps_Rock/Footsteps_Rock_Walk/Footsteps_Rock_Walk_", ".wav", 6);
            bank.footstepStoneRun = LoadNumberedFootsteps(FootstepsRoot + "Footsteps_Rock/Footsteps_Rock_Run/Footsteps_Rock_Run_", ".wav", 6);
            bank.footstepWoodWalk = LoadNumberedFootsteps(FootstepsRoot + "Footsteps_Wood/Footsteps_Wood_Walk/Footsteps_Wood_Walk_", ".wav", 6);
            bank.footstepWoodRun = LoadNumberedFootsteps(FootstepsRoot + "Footsteps_Wood/Footsteps_Wood_Run/Footsteps_Wood_Run_", ".wav", 6);

            bank.footstepChainWalk = LoadClips(
                TomMusicRoot + "Footsteps/Chain/Dirt Chain Walk 1.ogg",
                TomMusicRoot + "Footsteps/Chain/Dirt Chain Walk 2.ogg",
                TomMusicRoot + "Footsteps/Chain/Dirt Chain Walk 3.ogg",
                TomMusicRoot + "Footsteps/Chain/Stone Chain Walk 1.ogg",
                TomMusicRoot + "Footsteps/Chain/Stone Chain Walk 2.ogg",
                TomMusicRoot + "Footsteps/Chain/Stone Chain Walk 3.ogg");

            bank.footstepChainRun = LoadClips(
                TomMusicRoot + "Footsteps/Chain/Dirt Chain Run 1.ogg",
                TomMusicRoot + "Footsteps/Chain/Dirt Chain Run 2.ogg",
                TomMusicRoot + "Footsteps/Chain/Dirt Chain Run 3.ogg",
                TomMusicRoot + "Footsteps/Chain/Stone Chain Run 1.ogg",
                TomMusicRoot + "Footsteps/Chain/Stone Chain Run 2.ogg",
                TomMusicRoot + "Footsteps/Chain/Stone Chain Run 3.ogg");

            // Life & World
            bank.mineHits = LoadClips(
                TomMusicRoot + "Life/mine 1.ogg",
                TomMusicRoot + "Life/mine 2.ogg",
                TomMusicRoot + "Life/mine 3.ogg",
                TomMusicRoot + "Life/mine 4.ogg",
                TomMusicRoot + "Life/mine 5.ogg");

            bank.woodChops = LoadClips(
                TomMusicRoot + "Life/chop 1.ogg",
                TomMusicRoot + "Life/chop 2.ogg",
                TomMusicRoot + "Life/chop 3.ogg",
                TomMusicRoot + "Life/chop 4.ogg");

            bank.chestOpens = LoadClips(
                TomMusicRoot + "Life/Chest Open 1.ogg",
                TomMusicRoot + "Life/Chest Open 2.ogg");

            bank.teleports = LoadClips(
                LeohpazRoot + "12_Player_Movement_SFX/88_Teleport_02.wav");

            bank.waterSplashes = LoadClips(
                LeohpazRoot + "8_Atk_Magic_SFX/22_Water_02.wav",
                LeohpazRoot + "12_Player_Movement_SFX/14_Step_water_02.wav");

            // UI
            bank.uiClicks = LoadClips(
                LeohpazRoot + "10_UI_Menu_SFX/001_Hover_01.wav");

            bank.uiConfirms = LoadClips(
                LeohpazRoot + "10_UI_Menu_SFX/013_Confirm_03.wav");

            bank.uiDeclines = LoadClips(
                LeohpazRoot + "10_UI_Menu_SFX/029_Decline_09.wav",
                LeohpazRoot + "10_UI_Menu_SFX/033_Denied_03.wav");

            bank.uiEquips = LoadClips(
                LeohpazRoot + "10_UI_Menu_SFX/070_Equip_10.wav",
                LeohpazRoot + "10_UI_Menu_SFX/071_Unequip_01.wav");

            bank.uiBuySells = LoadClips(
                LeohpazRoot + "10_UI_Menu_SFX/079_Buy_sell_01.wav");

            // Ambient Loops
            string[] ambientPaths =
            {
                TomMusicRoot + "Ambient/Forest Day.ogg",
                TomMusicRoot + "Ambient/Forest Day Rain.ogg",
                TomMusicRoot + "Ambient/Forest Night.ogg",
                TomMusicRoot + "Ambient/Forest Night Rain.ogg",
                TomMusicRoot + "Ambient/Cave.ogg"
            };
            ConfigureAmbientImporters(ambientPaths);

            bank.ambientForestDay = LoadClip(ambientPaths[0]);
            bank.ambientForestDayRain = LoadClip(ambientPaths[1]);
            bank.ambientForestNight = LoadClip(ambientPaths[2]);
            bank.ambientForestNightRain = LoadClip(ambientPaths[3]);
            bank.ambientArenaCave = LoadClip(ambientPaths[4]);

            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            return bank;
        }

        private static AudioClip[] LoadNumberedFootsteps(string prefix, string suffix, int count)
        {
            var list = new List<AudioClip>(count);
            for (int i = 1; i <= count; i++)
            {
                var clip = LoadClip($"{prefix}{i:00}{suffix}");
                if (clip != null) list.Add(clip);
            }
            return list.ToArray();
        }

        private static AudioClip[] LoadClips(params string[] paths)
        {
            var list = new List<AudioClip>(paths.Length);
            for (int i = 0; i < paths.Length; i++)
            {
                var clip = LoadClip(paths[i]);
                if (clip != null) list.Add(clip);
            }
            return list.ToArray();
        }

        private static AudioClip LoadClip(string assetPath)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            if (clip == null)
            {
                Debug.LogWarning($"[AFAudioBankBuilder] Missing AudioClip at '{assetPath}'.");
            }
            return clip;
        }

        private static void ConfigureAmbientImporters(string[] paths)
        {
            for (int i = 0; i < paths.Length; i++)
            {
                var imp = AssetImporter.GetAtPath(paths[i]) as AudioImporter;
                if (imp == null) continue;

                bool changed = false;
                if (!imp.loadInBackground)
                {
                    imp.loadInBackground = true;
                    changed = true;
                }

                var sample = imp.defaultSampleSettings;
                if (sample.loadType != AudioClipLoadType.CompressedInMemory || sample.compressionFormat != AudioCompressionFormat.Vorbis || Mathf.Abs(sample.quality - 0.70f) > 0.02f)
                {
                    sample.loadType = AudioClipLoadType.CompressedInMemory;
                    sample.compressionFormat = AudioCompressionFormat.Vorbis;
                    sample.quality = 0.70f;
                    imp.defaultSampleSettings = sample;
                    changed = true;
                }

                if (changed)
                {
                    imp.SaveAndReimport();
                }
            }
        }
    }
}

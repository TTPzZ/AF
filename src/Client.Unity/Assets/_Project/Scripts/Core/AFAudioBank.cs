using UnityEngine;

namespace AF.Client.Core
{
    public enum FootstepSurface
    {
        Grass = 0,
        Dirt = 1,
        Stone = 2,
        Wood = 3
    }

    [CreateAssetMenu(fileName = "AFAudioBank", menuName = "AF/Audio Bank")]
    public class AFAudioBank : ScriptableObject
    {
        [Header("Melee & Defense")]
        public AudioClip[] swordSwings;
        public AudioClip[] heavySwings;
        public AudioClip[] hitLight;
        public AudioClip[] hitHeavy;
        public AudioClip[] riposteImpacts;
        public AudioClip[] parryClangs;
        public AudioClip[] shieldBlocks;
        public AudioClip[] guardBreaks;
        public AudioClip[] chargeStarts;
        public AudioClip[] chargeReadyChimes;
        public AudioClip[] chargedSlashes;
        public AudioClip[] dodgeWhooshes;
        public AudioClip[] weaponSwaps;
        public AudioClip[] flaskDrinks;
        public AudioClip[] flaskHeals;
        public AudioClip[] enemyDeaths;
        public AudioClip[] playerHurts;

        [Header("Ranged & Magic")]
        public AudioClip[] bowDraws;
        public AudioClip[] bowShots;
        public AudioClip[] bowImpacts;
        public AudioClip[] spellCastLight;
        public AudioClip[] spellCastMedium;
        public AudioClip[] spellCastHeavy;
        public AudioClip[] spellImpacts;

        [Header("Boss")]
        public AudioClip[] bossRoars;
        public AudioClip[] bossSlams;

        [Header("Footsteps & Armor Chain")]
        public AudioClip[] footstepGrassWalk;
        public AudioClip[] footstepGrassRun;
        public AudioClip[] footstepDirtWalk;
        public AudioClip[] footstepDirtRun;
        public AudioClip[] footstepStoneWalk;
        public AudioClip[] footstepStoneRun;
        public AudioClip[] footstepWoodWalk;
        public AudioClip[] footstepWoodRun;
        public AudioClip[] footstepChainWalk;
        public AudioClip[] footstepChainRun;

        [Header("Life & World")]
        public AudioClip[] mineHits;
        public AudioClip[] woodChops;
        public AudioClip[] chestOpens;
        public AudioClip[] teleports;
        public AudioClip[] waterSplashes;

        [Header("UI")]
        public AudioClip[] uiClicks;
        public AudioClip[] uiConfirms;
        public AudioClip[] uiDeclines;
        public AudioClip[] uiEquips;
        public AudioClip[] uiBuySells;

        [Header("Ambient Loops")]
        public AudioClip ambientForestDay;
        public AudioClip ambientForestDayRain;
        public AudioClip ambientForestNight;
        public AudioClip ambientForestNightRain;
        public AudioClip ambientArenaCave;
    }
}

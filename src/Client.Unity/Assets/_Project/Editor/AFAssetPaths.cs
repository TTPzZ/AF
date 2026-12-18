namespace AF.Client.Editor
{
    public static class AFAssetPaths
    {
        public const string ArtRoot = "Assets/Art";
        public const string CharactersRoot = ArtRoot + "/01_Characters";
        public const string ArmorRoot = ArtRoot + "/02_Armor";
        public const string WeaponsToolsRoot = ArtRoot + "/03_Weapons_Tools";
        public const string AnimationsRoot = ArtRoot + "/04_Animations";

        public const string ThirdPartyRoot = "Assets/ThirdParty";
        public const string HaonPackRoot = ThirdPartyRoot + "/Haons SD series Pack";
        public const string HaonPrefabRoot = HaonPackRoot + "/Prefab";
        public const string HaonAnimRoot = HaonPackRoot + "/Animation";
        public const string HaonWtdWalkFrontFbx = HaonAnimRoot + "/WeaponMaster Twin dagger(WTD)/WTD_Walk_Front.FBX";
        public const string HaonWtdRunFrontFbx = HaonAnimRoot + "/WeaponMaster Twin dagger(WTD)/WTD_Run_Front.FBX";
        public const string HaonWgsRunFrontFbx = HaonAnimRoot + "/WeaponMaster Greatsword(WGS)/WGS_Run_Front.FBX";

        // Characters
        public const string MainMaleDir = CharactersRoot + "/Main_Male";
        public const string MaleModularBaseFbx = MainMaleDir + "/Male_Modular_Base.fbx";
        public const string MaleModularTexture = MainMaleDir + "/Textures/Tex_Clean.png";
        public const string MainFemaleDir = CharactersRoot + "/Main_Female";
        public const string KnightDir = CharactersRoot + "/Skins/Knight";
        public const string KnightSkinAndDodgeFbx = KnightDir + "/Knight_Base_Dodge.fbx";
        public const string BossesDir = CharactersRoot + "/Bosses";

        // 7-Slot Modular Armor & Accessories
        public const string ArmorHeadDir = ArmorRoot + "/01_Head";
        public const string ArmorTorsoDir = ArmorRoot + "/02_Torso";
        public const string ArmorArmsDir = ArmorRoot + "/03_Arms";
        public const string ArmorHandsDir = ArmorRoot + "/04_Hands";
        public const string ArmorLegsDir = ArmorRoot + "/05_Legs";
        public const string ArmorFeetDir = ArmorRoot + "/06_Feet";
        public const string ArmorHairAccessoriesDir = ArmorRoot + "/07_Hair_Accessories";
        public const string HeavyArmorSetFbx = ArmorRoot + "/HeavyArmor.fbx";
        public const string HeavyArmorTexture = ArmorRoot + "/Tex_HeavyArmor.png";

        // Weapons & Life Tools
        public const string WeaponsLightSwordDir = WeaponsToolsRoot + "/LightSword";
        public const string LightSwordFbx = WeaponsLightSwordDir + "/LightSword.fbx";
        public const string LightSwordTexture = WeaponsLightSwordDir + "/Tex_LightSword.png";
        public const string WeaponsGreatWeaponDir = WeaponsToolsRoot + "/GreatWeapon";
        public const string GreatSwordFbx = WeaponsGreatWeaponDir + "/GreatSword.fbx";
        public const string GreatSwordTexture = WeaponsGreatWeaponDir + "/Tex_GreatSword.png";
        public const string WeaponsRangedStaffDir = WeaponsToolsRoot + "/RangedStaff";
        public const string StaffFbx = WeaponsRangedStaffDir + "/Staff.fbx";
        public const string StaffTexture = WeaponsRangedStaffDir + "/Tex_Staff.png";
        public const string BowFbx = WeaponsRangedStaffDir + "/Bow.fbx";
        public const string ArrowFbx = WeaponsRangedStaffDir + "/Arrow.fbx";
        public const string BowArrowTexture = WeaponsRangedStaffDir + "/Tex_BowArrow.png";
        public const string WeaponsShieldsDir = WeaponsToolsRoot + "/Shields";
        public const string ShieldFbx = WeaponsShieldsDir + "/Shield.fbx";
        public const string ShieldTexture = WeaponsShieldsDir + "/Tex_Shield.png";
        public const string WeaponsLifeToolsDir = WeaponsToolsRoot + "/LifeTools";
        public const string HoeFbx = WeaponsLifeToolsDir + "/Hoe.fbx";
        public const string HoeTexture = WeaponsLifeToolsDir + "/Tex_Hoe.png";
        public const string WateringCanFbx = WeaponsLifeToolsDir + "/WateringCan.fbx";
        public const string WateringCanTexture = WeaponsLifeToolsDir + "/Tex_WateringCan.png";
        public const string AxeFbx = WeaponsLifeToolsDir + "/Axe.fbx";
        public const string AxeTexture = WeaponsLifeToolsDir + "/Tex_Axe.png";
        public const string PickaxeFbx = WeaponsLifeToolsDir + "/Pickaxe.fbx";
        public const string PickaxeTexture = WeaponsLifeToolsDir + "/Tex_Pickaxe.png";
        public const string FishingRodFbx = WeaponsLifeToolsDir + "/FishingRod.fbx";
        public const string FishingRodTexture = WeaponsLifeToolsDir + "/Tex_FishingRod.png";

        // Environment & Homestead Override Slots
        public const string EnvironmentRoot = ArtRoot + "/06_Environment";
        public const string EnvironmentStructuresDir = EnvironmentRoot + "/Structures";
        public const string EnvironmentNatureDir = EnvironmentRoot + "/Nature";
        public const string EnvironmentCropsDir = EnvironmentRoot + "/Crops";

        // Shared Humanoid Animations (Mixamo)
        public const string AnimLocomotionDir = AnimationsRoot + "/Locomotion";
        public const string AnimCombatDir = AnimationsRoot + "/Combat";
        public const string AnimLifeDir = AnimationsRoot + "/Life";
        public const string XBotTPoseRigFbx = "Assets/_Project/Animations/XBot_TPose_Rig.fbx";

        public const string AnimWalkFbx = AnimLocomotionDir + "/Anim_Walk.fbx";
        public const string AnimSlowRunFbx = AnimLocomotionDir + "/Anim_SlowRun.fbx";
        public const string AnimFastRunFbx = AnimLocomotionDir + "/Anim_FastRun.fbx";
        public const string AnimIdleMaleFbx = AnimLocomotionDir + "/Anim_Idle_Male.fbx";
        public const string AnimIdleVariantFbx = AnimLocomotionDir + "/Anim_Idle_Variant.fbx";
        public const string AnimDodgeBackwardFbx = AnimLocomotionDir + "/Anim_DodgeBackward.fbx";

        public const string AnimBlockParryFbx = AnimCombatDir + "/Anim_Block_Parry.fbx";
        public const string AnimHeavySwingFbx = AnimCombatDir + "/Anim_HeavySwing.fbx";
        public const string AnimLightSwordComboFbx = AnimCombatDir + "/Anim_LightSword_Combo.fbx";
        public const string AnimGreatSwordIdleFbx = AnimCombatDir + "/Anim_GreatSword_Idle.fbx";
        public const string AnimGreatSwordSlashFbx = AnimCombatDir + "/Anim_GreatSword_Slash.fbx";
        public const string AnimGreatSwordBlockImpactFbx = AnimCombatDir + "/Anim_GreatSword_BlockImpact.fbx";
        public const string AnimFallingDownFbx = AnimCombatDir + "/Anim_FallingDown.fbx";
        public const string AnimGettingUpFbx = AnimCombatDir + "/Anim_GettingUp.fbx";
        public const string AnimGuardBreakStunClip = AnimCombatDir + "/Anim_GuardBreakStun.anim";
        public const string AnimChibiGuard1HClip = AnimCombatDir + "/Anim_ChibiGuard_1H.anim";
        public const string AnimChibiBlockImpact1HClip = AnimCombatDir + "/Anim_ChibiBlockImpact_1H.anim";
        public const string AnimChibiGuard2HClip = AnimCombatDir + "/Anim_ChibiGuard_2H.anim";
        public const string AnimChibiBlockImpact2HClip = AnimCombatDir + "/Anim_ChibiBlockImpact_2H.anim";
        public const string AnimChibiFingerGripClip = AnimCombatDir + "/Anim_ChibiFingerGrip.anim";
        public const string AnimGreatswordChargeWindupClip = AnimCombatDir + "/Anim_GreatswordChargeWindup.anim";
        public const string AnimGreatswordChargeHoldClip = AnimCombatDir + "/Anim_GreatswordChargeHold.anim";
        public const string AnimGreatswordChargedFbx = AnimCombatDir + "/Anim_Greatsword_Charged.fbx";
        public const string AnimBowShootFbx = AnimCombatDir + "/Anim_Bow_Shoot.fbx";
        public const string AnimCastSpellComboFbx = AnimCombatDir + "/Anim_CastSpell_Combo.fbx";
        public const string AnimDrinkFlaskFbx = AnimCombatDir + "/Anim_DrinkFlask.fbx";
        public const string AnimDeathFbx = AnimCombatDir + "/Anim_Death.fbx";

        public const string AnimFishingCastFbx = AnimLifeDir + "/Anim_FishingCast.fbx";
        public const string AnimFishingIdleFbx = AnimLifeDir + "/Anim_FishingIdle.fbx";
        public const string AnimPickHarvestFbx = AnimLifeDir + "/Anim_PickHarvest.fbx";
        public const string AnimMineChopFbx = AnimLifeDir + "/Anim_MineChop.fbx";

        // DoubleL RPG Animations Pack (Unity Humanoid FBX)
        public const string DoubleLRoot = "Assets/DoubleL";
        public const string DoubleLTPoseFbx = DoubleLRoot + "/Model/T-Pose.fbx";
        public const string DoubleLFbxUnityRoot = DoubleLRoot + "/FBX Unity";
        public const string DoubleLOneHandIdleFbx = DoubleLFbxUnityRoot + "/One Hand Up/Movement/Idle/Idle/1Hand_Up_Stand_Idle_A_2.fbx";
        public const string DoubleLOneHandWalkFbx = DoubleLFbxUnityRoot + "/One Hand Up/Movement/Walk/Base/InPlace/1Hand_Up_Walk_A_F_InPlace.fbx";
        public const string DoubleLOneHandRunFbx = DoubleLFbxUnityRoot + "/One Hand Up/Movement/Run/Base/InPlace/1Hand_Up_Run_A_F_InPlace.fbx";
        public const string DoubleLOneHandSprintFbx = DoubleLFbxUnityRoot + "/One Hand Up/Movement/Sprint/Base/InPlace/1Hand_Up_Sprint_A_F_InPlace.fbx";
        public const string DoubleLOneHandAttack1Fbx = DoubleLFbxUnityRoot + "/One Hand Up/Attack_A/InPlace/1Hand_Up_Attack_A_1_InPlace.fbx";
        public const string DoubleLOneHandAttack2Fbx = DoubleLFbxUnityRoot + "/One Hand Up/Attack_A/InPlace/1Hand_Up_Attack_A_2_InPlace.fbx";
        public const string DoubleLOneHandAttack3Fbx = DoubleLFbxUnityRoot + "/One Hand Up/Attack_A/InPlace/1Hand_Up_Attack_A_3_InPlace.fbx";
        public const string DoubleLOneHandBlockIdleFbx = DoubleLFbxUnityRoot + "/One Hand Up/Sheild/Idle/1Hand_Up_Shield_Block_Idle_1.fbx";
        public const string DoubleLOneHandBlockHitFbx = DoubleLFbxUnityRoot + "/One Hand Up/Sheild/Hit/InPlace/1Hand_Up_Shield_Block_Hit_1_InPlace.fbx";
        public const string DoubleLHitStaggerFbx = DoubleLFbxUnityRoot + "/Hit/InPlace/Hit_B_4_InPlace.fbx";
        public const string DoubleLHeavyAttack1Fbx = DoubleLFbxUnityRoot + "/One Hand Up/Attack_B/InPlace/1Hand_Up_Attack_B_1_InPlace.fbx";
        public const string DoubleLHeavyAttack2Fbx = DoubleLFbxUnityRoot + "/One Hand Up/Attack_B/InPlace/1Hand_Up_Attack_B_2_InPlace.fbx";
        public const string DoubleLHeavyAttack3Fbx = DoubleLFbxUnityRoot + "/One Hand Up/Attack_B/InPlace/1Hand_Up_Attack_B_3_InPlace.fbx";
        public const string DoubleLHeavyChargedFbx = DoubleLFbxUnityRoot + "/Enemy Attack/InPlace/Enemy_Attack_1_InPlace.fbx";

        // Kevin Iglesias Human Animations FREE
        public const string KevinRoot = "Assets/Kevin Iglesias/Human Animations";
        public const string KevinHumanMModelFbx = KevinRoot + "/Models/HumanM_Model.fbx";
        public const string KevinAnimMaleRoot = KevinRoot + "/Animations/Male";

        // Basic Motions (Idle, Variants, Walk/Run/Sprint, Strafe, Death)
        public const string KevinIdle01Fbx = KevinAnimMaleRoot + "/Idles/HumanM@Idle01.fbx";
        public const string KevinIdle02Fbx = KevinAnimMaleRoot + "/Idles/HumanM@Idle02.fbx";
        public const string KevinWalkForwardFbx = KevinAnimMaleRoot + "/Movement/Walk/HumanM@Walk01_Forward.fbx";
        public const string KevinRunForwardFbx = KevinAnimMaleRoot + "/Movement/Run/HumanM@Run01_Forward.fbx";
        public const string KevinRunBackwardFbx = KevinAnimMaleRoot + "/Movement/Run/HumanM@Run01_Backward.fbx";
        public const string KevinSprintForwardFbx = KevinAnimMaleRoot + "/Movement/Sprint/HumanM@Sprint01_Forward.fbx";
        public const string KevinStrafeLeftFbx = KevinAnimMaleRoot + "/Movement/Strafe/StrafeRun/HumanM@StrafeRun01_Left.fbx";
        public const string KevinStrafeRightFbx = KevinAnimMaleRoot + "/Movement/Strafe/StrafeRun/HumanM@StrafeRun01_Right.fbx";
        public const string KevinStrafeForwardLeftFbx = KevinAnimMaleRoot + "/Movement/Strafe/StrafeRun/HumanM@StrafeRun01_ForwardLeft.fbx";
        public const string KevinStrafeForwardRightFbx = KevinAnimMaleRoot + "/Movement/Strafe/StrafeRun/HumanM@StrafeRun01_ForwardRight.fbx";
        public const string KevinStrafeBackwardLeftFbx = KevinAnimMaleRoot + "/Movement/Strafe/StrafeRun/HumanM@StrafeRun01_BackwardLeft.fbx";
        public const string KevinStrafeBackwardRightFbx = KevinAnimMaleRoot + "/Movement/Strafe/StrafeRun/HumanM@StrafeRun01_BackwardRight.fbx";
        public const string KevinDeath01Fbx = KevinAnimMaleRoot + "/Combat/HumanM@Death01.fbx";
        public const string KevinCombatDamage01Fbx = KevinAnimMaleRoot + "/Combat/HumanM@CombatDamage01.fbx";

        // Melee Combat Idles & 2H Heavy Attack
        public const string KevinCombatIdle1HFbx = KevinAnimMaleRoot + "/Combat/1H/HumanM@CombatIdle1H01.fbx";
        public const string KevinCombatIdle2HFbx = KevinAnimMaleRoot + "/Combat/2H/HumanM@CombatIdle2H01.fbx";
        public const string KevinAttack2HFbx = KevinAnimMaleRoot + "/Combat/2H/HumanM@Attack2H01.fbx";
        public const string KevinAttackShield01Fbx = KevinAnimMaleRoot + "/Combat/Shield/HumanM@AttackShield01.fbx";
        public const string KevinWeaponHold2HFbx = KevinRoot + "/Animations/Masked Poses/HumanM@WeaponHold2H01.fbx";

        // Archer (Bow Idle + Load/Hold/Release + Bow Prop)
        public const string KevinBowIdleFbx = KevinAnimMaleRoot + "/Combat/Bow/HumanM@BowIdle01.fbx";
        public const string KevinBowLoadFbx = KevinAnimMaleRoot + "/Combat/Bow/HumanM@BowShot01 - Load.fbx";
        public const string KevinBowHoldFbx = KevinAnimMaleRoot + "/Combat/Bow/HumanM@BowShot01 - Hold.fbx";
        public const string KevinBowReleaseFbx = KevinAnimMaleRoot + "/Combat/Bow/HumanM@BowShot01 - Release.fbx";
        public const string KevinArcherBowPrefab = KevinRoot + "/Unity Demo Scenes/Human Archer Animations/Prefabs/HumanArcher_Bow.prefab";

        // Spellcasting (Bare-handed Idle + 3-Hit Combo)
        public const string KevinCastingIdleFbx = KevinAnimMaleRoot + "/Combat/Spellcasting/HumanM@CastingIdle01.fbx";
        public const string KevinMagicDirect1HRFbx = KevinAnimMaleRoot + "/Combat/Spellcasting/MagicAttacks/Directional/HumanM@MagicAttackDirect1H01_R.fbx";
        public const string KevinMagicDirect1HLFbx = KevinAnimMaleRoot + "/Combat/Spellcasting/MagicAttacks/Directional/HumanM@MagicAttackDirect1H01_L.fbx";
        public const string KevinMagicDirect2HFbx = KevinAnimMaleRoot + "/Combat/Spellcasting/MagicAttacks/Directional/HumanM@MagicAttackDirect2H01.fbx";

        // KayKit Character Animations 1.1 (CC0)
        public const string KayKitRoot = "Assets/KayKit_Character_Animations_1.1";
        public const string KayKitMannequinMediumFbx = KayKitRoot + "/Mannequin Character/characters/Mannequin_Medium.fbx";
        public const string KayKitRigMediumDir = KayKitRoot + "/Animations/fbx/Rig_Medium";
        public const string KayKitCombatMeleeFbx = KayKitRigMediumDir + "/Rig_Medium_CombatMelee.fbx";
        public const string KayKitCombatRangedFbx = KayKitRigMediumDir + "/Rig_Medium_CombatRanged.fbx";
        public const string KayKitGeneralFbx = KayKitRigMediumDir + "/Rig_Medium_General.fbx";
        public const string KayKitMovementBasicFbx = KayKitRigMediumDir + "/Rig_Medium_MovementBasic.fbx";
        public const string KayKitMovementAdvancedFbx = KayKitRigMediumDir + "/Rig_Medium_MovementAdvanced.fbx";
        public const string KayKitToolsFbx = KayKitRigMediumDir + "/Rig_Medium_Tools.fbx";

        // Universal Animation Library 2 [Standard] (Quaternius CC0)
        public const string Ual2Root = "Assets/Universal Animation Library 2[Standard]/Universal Animation Library 2[Standard]";
        public const string Ual2StandardFbx = Ual2Root + "/Unity/UAL2_Standard.fbx";

        // Rokoko Free Mocap Curated Clips (Assets/Art/04_Animations/Rokoko/)
        public const string AnimRokokoDir = AnimationsRoot + "/Rokoko";
        public const string RokokoWandSpellsFbx = AnimRokokoDir + "/Rokoko_WandSpells.fbx";
        public const string RokokoFireballsFbx = AnimRokokoDir + "/Rokoko_Fireballs.fbx";
        public const string RokokoGiantEnergyBlastFbx = AnimRokokoDir + "/Rokoko_GiantEnergyBlast.fbx";
        public const string RokokoHawkeyeArcheryFbx = AnimRokokoDir + "/Rokoko_HawkeyeArchery.fbx";
    }
}

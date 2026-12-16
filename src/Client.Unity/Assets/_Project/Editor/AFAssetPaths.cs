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
        public const string WeaponsShieldsDir = WeaponsToolsRoot + "/Shields";
        public const string WeaponsLifeToolsDir = WeaponsToolsRoot + "/LifeTools";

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
        public const string AnimGreatswordChargedFbx = AnimCombatDir + "/Anim_Greatsword_Charged.fbx";
        public const string AnimBowShootFbx = AnimCombatDir + "/Anim_Bow_Shoot.fbx";
        public const string AnimCastSpellComboFbx = AnimCombatDir + "/Anim_CastSpell_Combo.fbx";
        public const string AnimDrinkFlaskFbx = AnimCombatDir + "/Anim_DrinkFlask.fbx";
        public const string AnimDeathFbx = AnimCombatDir + "/Anim_Death.fbx";

        public const string AnimFishingCastFbx = AnimLifeDir + "/Anim_FishingCast.fbx";
        public const string AnimFishingIdleFbx = AnimLifeDir + "/Anim_FishingIdle.fbx";
        public const string AnimPickHarvestFbx = AnimLifeDir + "/Anim_PickHarvest.fbx";
        public const string AnimMineChopFbx = AnimLifeDir + "/Anim_MineChop.fbx";
    }
}

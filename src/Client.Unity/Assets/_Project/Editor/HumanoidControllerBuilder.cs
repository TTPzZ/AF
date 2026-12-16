using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace AF.Client.Editor
{
    public static class HumanoidControllerBuilder
    {
        public const string AnimationsDir = "Assets/_Project/Animations";
        public const string ControllerPath = AnimationsDir + "/HumanoidCombatController.controller";

        public static RuntimeAnimatorController EnsureController()
        {
            EnsureFolder("Assets/_Project", "Animations");
            EnsureModularCharacterAssetsConfigured();
            EnsureKnightMixamoAssetsConfigured();

            // Fallback procedural clips
            var fallbackIdle = CreateOrUpdateClip("Anim_Idle", 1.2f, loop: true, yOffsetPeak: 0.02f);
            var fallbackRun = CreateOrUpdateClip("Anim_Run", 0.5f, loop: true, yOffsetPeak: 0.06f);
            var fallbackAttack = CreateOrUpdateClip("Anim_Attack", 0.35f, loop: false, yOffsetPeak: -0.04f);
            var fallbackParry = CreateOrUpdateClip("Anim_Parry", 0.4f, loop: true, yOffsetPeak: -0.03f);
            var fallbackDodge = CreateOrUpdateClip("Anim_Dodge", 0.35f, loop: false, yOffsetPeak: -0.10f);
            var fallbackDeath = CreateOrUpdateClip("Anim_Death", 0.6f, loop: false, yOffsetPeak: -0.65f);

            // Male Base Idle + Locomotion + Mixamo clips from Assets/Art/
            var fallbackStand = LoadFbxClip($"{AFAssetPaths.HaonAnimRoot}/Common/StandA.FBX", "StandA@loop") ?? fallbackIdle;
            var idleClip = LoadFbxClip(AFAssetPaths.AnimIdleMaleFbx, null) ?? fallbackStand;
            var runClip = LoadFbxClip($"{AFAssetPaths.HaonAnimRoot}/Common/RunA_Front.FBX", "RunA_front@loop") ?? fallbackRun;

            var walkClip = LoadFbxClip(AFAssetPaths.AnimWalkFbx, null) ?? runClip;
            var slowRunClip = LoadFbxClip(AFAssetPaths.AnimSlowRunFbx, null) ?? runClip;
            var fastRunClip = LoadFbxClip(AFAssetPaths.AnimFastRunFbx, null) ?? slowRunClip;
            var idleVariantClip = LoadFbxClip(AFAssetPaths.AnimIdleVariantFbx, null) ?? idleClip;
            var dodgeBackClip = LoadFbxClip(AFAssetPaths.AnimDodgeBackwardFbx, null) ?? fallbackDodge;

            var wtdA1 = LoadFbxClip($"{AFAssetPaths.HaonAnimRoot}/WeaponMaster Twin dagger(WTD)/WTD_AttackA np.FBX", "WTD_AttackA1 np") ?? fallbackAttack;
            var wtdA2 = LoadFbxClip($"{AFAssetPaths.HaonAnimRoot}/WeaponMaster Twin dagger(WTD)/WTD_AttackA np.FBX", "WTD_AttackA2 np") ?? wtdA1;
            var wtdA3 = LoadFbxClip($"{AFAssetPaths.HaonAnimRoot}/WeaponMaster Twin dagger(WTD)/WTD_AttackA np.FBX", "WTD_AttackA3 np") ?? wtdA1;

            var wgsA1 = LoadFbxClip($"{AFAssetPaths.HaonAnimRoot}/WeaponMaster Greatsword(WGS)/WGS_AttackA_set.FBX", "WGS_attackA1") ?? fallbackAttack;
            var wgsA2 = LoadFbxClip($"{AFAssetPaths.HaonAnimRoot}/WeaponMaster Greatsword(WGS)/WGS_AttackA_set.FBX", "WGS_attackA2") ?? wgsA1;
            var wgsA3Haon = LoadFbxClip($"{AFAssetPaths.HaonAnimRoot}/WeaponMaster Greatsword(WGS)/WGS_AttackA_set.FBX", "WGS_attackA3") ?? wgsA1;

            // Mixamo clips from Assets/Art/
            var dodgeClip = LoadFbxClip(AFAssetPaths.KnightSkinAndDodgeFbx, null)
                            ?? LoadFbxClip($"{AFAssetPaths.HaonAnimRoot}/Action Adventure(Adv)/Jump_One-cycle-Type(root).FBX", "Jump_Small root")
                            ?? fallbackDodge;
            var parryClip = LoadFbxClip(AFAssetPaths.AnimBlockParryFbx, "Block_Parry")
                            ?? LoadFbxClip(AFAssetPaths.AnimBlockParryFbx, null)
                            ?? LoadFbxClip($"{AFAssetPaths.HaonAnimRoot}/Common/StandB.FBX", "StandB@Loop")
                            ?? fallbackParry;
            var lightGuardHoldClip = LoadFbxClip(AFAssetPaths.AnimBlockParryFbx, "LightSword_GuardHold") ?? parryClip;
            var deathClip = LoadFbxClip(AFAssetPaths.AnimDeathFbx, null) ?? fallbackDeath;
            var drinkClip = LoadFbxClip(AFAssetPaths.AnimDrinkFlaskFbx, null) ?? idleClip;
            var heavyFinisherClip = LoadFbxClip(AFAssetPaths.AnimHeavySwingFbx, null) ?? wgsA3Haon;
            var gsChargedClip = LoadFbxClip(AFAssetPaths.AnimGreatswordChargedFbx, null) ?? heavyFinisherClip;
            var bowShootClip = LoadFbxClip(AFAssetPaths.AnimBowShootFbx, null) ?? fallbackAttack;
            var cast1Clip = LoadFbxClip(AFAssetPaths.AnimCastSpellComboFbx, "CastSpell_1") ?? fallbackAttack;
            var cast2Clip = LoadFbxClip(AFAssetPaths.AnimCastSpellComboFbx, "CastSpell_2") ?? cast1Clip;
            var cast3Clip = LoadFbxClip(AFAssetPaths.AnimCastSpellComboFbx, "CastSpell_3") ?? cast1Clip;
            var sword1Clip = LoadFbxClip(AFAssetPaths.AnimLightSwordComboFbx, "SwordCombo_1") ?? wtdA1;
            var sword2Clip = LoadFbxClip(AFAssetPaths.AnimLightSwordComboFbx, "SwordCombo_2") ?? wtdA2;
            var sword3Clip = LoadFbxClip(AFAssetPaths.AnimLightSwordComboFbx, "SwordCombo_3") ?? wtdA3;
            var swordRecoverClip = LoadFbxClip(AFAssetPaths.AnimLightSwordComboFbx, "SwordCombo_Recover") ?? idleClip;
            var gsIdleClip = LoadFbxClip(AFAssetPaths.AnimGreatSwordIdleFbx, null) ?? idleClip;
            var gs1Clip = LoadFbxClip(AFAssetPaths.AnimGreatSwordSlashFbx, "GreatSword_1") ?? wgsA1;
            var gs2Clip = LoadFbxClip(AFAssetPaths.AnimGreatSwordSlashFbx, "GreatSword_2") ?? wgsA2;
            var gs3Clip = LoadFbxClip(AFAssetPaths.AnimGreatSwordSlashFbx, "GreatSword_3") ?? heavyFinisherClip;
            var gsRecoverClip = LoadFbxClip(AFAssetPaths.AnimGreatSwordSlashFbx, "GreatSword_Recover") ?? gsIdleClip;
            var gsGuardHoldClip = LoadFbxClip(AFAssetPaths.AnimGreatSwordBlockImpactFbx, "GreatSword_GuardHold") ?? parryClip;
            var gsBlockImpactClip = LoadFbxClip(AFAssetPaths.AnimGreatSwordBlockImpactFbx, "GreatSword_BlockImpact") ?? parryClip;
            var fallingDownClip = LoadFbxClip(AFAssetPaths.AnimFallingDownFbx, null) ?? deathClip;
            var gettingUpClip = LoadFbxClip(AFAssetPaths.AnimGettingUpFbx, null) ?? idleClip;
            var stunnedClip = EnsureGuardBreakStunClip();
            var fishingCastClip = LoadFbxClip(AFAssetPaths.AnimFishingCastFbx, null) ?? wtdA1;
            var fishingIdleClip = LoadFbxClip(AFAssetPaths.AnimFishingIdleFbx, null) ?? idleClip;
            var lifePickClip = LoadFbxClip(AFAssetPaths.AnimPickHarvestFbx, null) ?? wtdA1;
            var lifeMineChopClip = LoadFbxClip(AFAssetPaths.AnimMineChopFbx, null) ?? heavyFinisherClip;

            if (File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", ControllerPath))))
            {
                AssetDatabase.DeleteAsset(ControllerPath);
            }

            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Parry", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Dodge", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("IsDead", AnimatorControllerParameterType.Bool);
            controller.AddParameter("WeaponKind", AnimatorControllerParameterType.Int);
            controller.AddParameter("ComboIndex", AnimatorControllerParameterType.Int);
            controller.AddParameter("IsDrinking", AnimatorControllerParameterType.Bool);
            controller.AddParameter("FishingMode", AnimatorControllerParameterType.Int);
            controller.AddParameter("FarmAction", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("LifeActionKind", AnimatorControllerParameterType.Int);
            controller.AddParameter("IsCharged", AnimatorControllerParameterType.Bool);
            controller.AddParameter("DodgeBack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("IdleVariant", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("IsBlocking", AnimatorControllerParameterType.Bool);
            controller.AddParameter("BlockImpact", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("IsStunned", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsKnockedDown", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsGettingUp", AnimatorControllerParameterType.Bool);

            var sm = controller.layers[0].stateMachine;

            var idleState = sm.AddState("Idle", new Vector3(260, 40, 0));
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            var idleGreatSwordState = sm.AddState("IdleGreatSword", new Vector3(260, 120, 0));
            idleGreatSwordState.motion = gsIdleClip;

            var idleVariantState = sm.AddState("IdleVariant", new Vector3(260, -70, 0));
            idleVariantState.motion = idleVariantClip;

            var locomotionTree = new BlendTree
            {
                name = "LocomotionBlendTree",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "MoveSpeed",
                useAutomaticThresholds = false
            };
            locomotionTree.AddChild(idleClip, 0.0f);
            locomotionTree.AddChild(walkClip, 2.8f);
            locomotionTree.AddChild(slowRunClip, 5.8f);
            locomotionTree.AddChild(fastRunClip, 8.7f);
            AssetDatabase.AddObjectToAsset(locomotionTree, controller);

            var runState = sm.AddState("Run", new Vector3(540, 40, 0));
            runState.motion = locomotionTree;

            var parryState = sm.AddState("Parry", new Vector3(540, 150, 0));
            parryState.motion = lightGuardHoldClip;
            parryState.speed = 0f;

            var dodgeState = sm.AddState("Dodge", new Vector3(260, 260, 0));
            dodgeState.motion = dodgeClip;
            dodgeState.speed = 2.85f;

            var dodgeBackState = sm.AddState("DodgeBack", new Vector3(40, 260, 0));
            dodgeBackState.motion = dodgeBackClip;
            dodgeBackState.speed = 2.2f;

            var deathState = sm.AddState("Death", new Vector3(540, 260, 0));
            deathState.motion = deathClip;

            var drinkState = sm.AddState("Drink", new Vector3(800, 150, 0));
            drinkState.motion = drinkClip;

            var fishingCastState = sm.AddState("FishingCast", new Vector3(800, 40, 0));
            fishingCastState.motion = fishingCastClip;

            var fishingIdleState = sm.AddState("FishingIdle", new Vector3(800, -50, 0));
            fishingIdleState.motion = fishingIdleClip;

            var lifePickState = sm.AddState("LifePick", new Vector3(800, 260, 0));
            lifePickState.motion = lifePickClip;

            var lifeMineChopState = sm.AddState("LifeMineChop", new Vector3(800, 350, 0));
            lifeMineChopState.motion = lifeMineChopClip;

            // One-Hand Sword / Light Attacks (combo 0, 1, 2 + interruptible return-to-idle recovery)
            var atkLight0 = sm.AddState("AttackLight0", new Vector3(40, 360, 0));
            atkLight0.motion = sword1Clip;
            atkLight0.speed = 1.85f;
            var atkLight1 = sm.AddState("AttackLight1", new Vector3(260, 360, 0));
            atkLight1.motion = sword2Clip;
            atkLight1.speed = 1.85f;
            var atkLight2 = sm.AddState("AttackLight2", new Vector3(480, 360, 0));
            atkLight2.motion = sword3Clip;
            atkLight2.speed = 1.85f;
            var atkLightRecover = sm.AddState("AttackLightRecover", new Vector3(700, 360, 0));
            atkLightRecover.motion = swordRecoverClip;
            atkLightRecover.speed = 0.85f;

            // Greatsword Attacks (combo 0, 1, 2 + slow recovery + Charged)
            var atkHeavy0 = sm.AddState("AttackHeavy0", new Vector3(40, 450, 0));
            atkHeavy0.motion = gs1Clip;
            atkHeavy0.speed = 1.15f;
            var atkHeavy1 = sm.AddState("AttackHeavy1", new Vector3(260, 450, 0));
            atkHeavy1.motion = gs2Clip;
            atkHeavy1.speed = 1.15f;
            var atkHeavy2 = sm.AddState("AttackHeavy2", new Vector3(480, 450, 0));
            atkHeavy2.motion = gs3Clip;
            atkHeavy2.speed = 1.15f;
            var atkHeavyRecover = sm.AddState("AttackHeavyRecover", new Vector3(700, 450, 0));
            atkHeavyRecover.motion = gsRecoverClip;
            atkHeavyRecover.speed = 0.85f;

            var atkHeavyCharged = sm.AddState("AttackHeavyCharged", new Vector3(920, 450, 0));
            atkHeavyCharged.motion = gsChargedClip;
            atkHeavyCharged.speed = 1.65f;

            // Guard Hold, Block Impact, Guard Break Stun, and Knockdown (FallingDown -> GettingUp)
            var blockHoldHeavyState = sm.AddState("BlockHoldHeavy", new Vector3(40, 640, 0));
            blockHoldHeavyState.motion = gsGuardHoldClip;
            blockHoldHeavyState.speed = 0f;
            var blockHoldLightState = sm.AddState("BlockHoldLight", new Vector3(260, 640, 0));
            blockHoldLightState.motion = lightGuardHoldClip;
            blockHoldLightState.speed = 0f;
            var blockImpactState = sm.AddState("BlockImpact", new Vector3(480, 640, 0));
            blockImpactState.motion = gsBlockImpactClip;
            blockImpactState.speed = 1.15f;
            var stunnedState = sm.AddState("Stunned", new Vector3(700, 640, 0));
            stunnedState.motion = stunnedClip;
            var fallingDownState = sm.AddState("FallingDown", new Vector3(40, 720, 0));
            fallingDownState.motion = fallingDownClip;
            fallingDownState.speed = 1.38f;
            var gettingUpState = sm.AddState("GettingUp", new Vector3(260, 720, 0));
            gettingUpState.motion = gettingUpClip;

            // Cast Spell Combo (WeaponKind == 2: individual hits exit to Idle/Run; fast clicks/hold chain 0 -> 1 -> 2 -> 0)
            var atkCast0 = sm.AddState("AttackCast0", new Vector3(40, 540, 0));
            atkCast0.motion = cast1Clip;
            atkCast0.speed = 1.35f;
            var atkCast1 = sm.AddState("AttackCast1", new Vector3(260, 540, 0));
            atkCast1.motion = cast2Clip;
            atkCast1.speed = 1.25f;
            var atkCast2 = sm.AddState("AttackCast2", new Vector3(480, 540, 0));
            atkCast2.motion = cast3Clip;
            atkCast2.speed = 1.35f;

            // Bow (WeaponKind == 3)
            var atkBow = sm.AddState("AttackBow", new Vector3(700, 540, 0));
            atkBow.motion = bowShootClip;
            atkBow.speed = 1.45f;

            // Idle <-> IdleGreatSword <-> IdleVariant & Idle <-> Run
            var idleToGreatSword = idleState.AddTransition(idleGreatSwordState);
            idleToGreatSword.hasExitTime = false;
            idleToGreatSword.duration = 0.24f;
            idleToGreatSword.AddCondition(AnimatorConditionMode.Equals, 1, "WeaponKind");

            var greatSwordToIdle = idleGreatSwordState.AddTransition(idleState);
            greatSwordToIdle.hasExitTime = false;
            greatSwordToIdle.duration = 0.24f;
            greatSwordToIdle.AddCondition(AnimatorConditionMode.NotEqual, 1, "WeaponKind");

            var greatSwordToRun = idleGreatSwordState.AddTransition(runState);
            greatSwordToRun.hasExitTime = false;
            greatSwordToRun.duration = 0.18f;
            greatSwordToRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

            var toIdleVariant = idleState.AddTransition(idleVariantState);
            toIdleVariant.hasExitTime = false;
            toIdleVariant.duration = 0.26f;
            toIdleVariant.AddCondition(AnimatorConditionMode.If, 0f, "IdleVariant");
            toIdleVariant.AddCondition(AnimatorConditionMode.NotEqual, 1, "WeaponKind");

            var idleVariantToIdle = idleVariantState.AddTransition(idleState);
            idleVariantToIdle.hasExitTime = true;
            idleVariantToIdle.exitTime = 0.95f;
            idleVariantToIdle.duration = 0.28f;

            var idleVariantToRun = idleVariantState.AddTransition(runState);
            idleVariantToRun.hasExitTime = false;
            idleVariantToRun.duration = 0.16f;
            idleVariantToRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

            var toRun = idleState.AddTransition(runState);
            toRun.hasExitTime = false;
            toRun.duration = 0.18f;
            toRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

            var toIdleGreatSwordFromRun = runState.AddTransition(idleGreatSwordState);
            toIdleGreatSwordFromRun.hasExitTime = false;
            toIdleGreatSwordFromRun.duration = 0.22f;
            toIdleGreatSwordFromRun.AddCondition(AnimatorConditionMode.Less, 0.1f, "MoveSpeed");
            toIdleGreatSwordFromRun.AddCondition(AnimatorConditionMode.Equals, 1, "WeaponKind");

            var toIdle = runState.AddTransition(idleState);
            toIdle.hasExitTime = false;
            toIdle.duration = 0.22f;
            toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "MoveSpeed");
            toIdle.AddCondition(AnimatorConditionMode.NotEqual, 1, "WeaponKind");

            // Attack transitions
            ConfigureSwordComboTransitions(
                sm, atkLight0, atkLight1, atkLight2, atkLightRecover, runState, idleState, idleGreatSwordState,
                weaponKind: 0, filterNotCharged: false, recoverExitTime0: 0.88f, recoverExitTime1: 0.88f, recoverExitTime2: 0.94f);
            ConfigureSwordComboTransitions(
                sm, atkHeavy0, atkHeavy1, atkHeavy2, atkHeavyRecover, runState, idleState, idleGreatSwordState,
                weaponKind: 1, filterNotCharged: true, recoverExitTime0: 0.86f, recoverExitTime1: 0.86f, recoverExitTime2: 0.92f);

            var anyToHeavyCharged = sm.AddAnyStateTransition(atkHeavyCharged);
            anyToHeavyCharged.hasExitTime = false;
            anyToHeavyCharged.duration = 0.10f;
            anyToHeavyCharged.canTransitionToSelf = true;
            anyToHeavyCharged.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            anyToHeavyCharged.AddCondition(AnimatorConditionMode.Equals, 1, "WeaponKind");
            anyToHeavyCharged.AddCondition(AnimatorConditionMode.If, 0f, "IsCharged");

            var heavyChargedToRun = atkHeavyCharged.AddTransition(runState);
            heavyChargedToRun.hasExitTime = true;
            heavyChargedToRun.exitTime = 0.80f;
            heavyChargedToRun.duration = 0.16f;
            heavyChargedToRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

            var heavyChargedToIdle = atkHeavyCharged.AddTransition(idleGreatSwordState);
            heavyChargedToIdle.hasExitTime = true;
            heavyChargedToIdle.exitTime = 0.90f;
            heavyChargedToIdle.duration = 0.22f;

            // Cast Spell transitions (WeaponKind == 2)
            AddAttackExits(sm, atkCast0, runState, idleState, comboIdx: 0, weaponKind: 2, runExitTime: 0.86f, idleExitTime: 0.94f);
            AddAttackExits(sm, atkCast1, runState, idleState, comboIdx: 1, weaponKind: 2, runExitTime: 0.86f, idleExitTime: 0.94f);
            AddAttackExits(sm, atkCast2, runState, idleState, comboIdx: 2, weaponKind: 2, runExitTime: 0.86f, idleExitTime: 0.94f);

            var cast0ToCast1 = atkCast0.AddTransition(atkCast1);
            cast0ToCast1.hasExitTime = false;
            cast0ToCast1.duration = 0.10f;
            cast0ToCast1.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            cast0ToCast1.AddCondition(AnimatorConditionMode.Equals, 2, "WeaponKind");
            cast0ToCast1.AddCondition(AnimatorConditionMode.Equals, 1, "ComboIndex");

            var cast1ToCast2 = atkCast1.AddTransition(atkCast2);
            cast1ToCast2.hasExitTime = false;
            cast1ToCast2.duration = 0.10f;
            cast1ToCast2.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            cast1ToCast2.AddCondition(AnimatorConditionMode.Equals, 2, "WeaponKind");
            cast1ToCast2.AddCondition(AnimatorConditionMode.Equals, 2, "ComboIndex");

            var cast2ToCast0 = atkCast2.AddTransition(atkCast0);
            cast2ToCast0.hasExitTime = false;
            cast2ToCast0.duration = 0.10f;
            cast2ToCast0.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            cast2ToCast0.AddCondition(AnimatorConditionMode.Equals, 2, "WeaponKind");
            cast2ToCast0.AddCondition(AnimatorConditionMode.Equals, 0, "ComboIndex");

            // Bow transitions (WeaponKind == 3)
            var anyToBow = sm.AddAnyStateTransition(atkBow);
            anyToBow.hasExitTime = false;
            anyToBow.duration = 0.10f;
            anyToBow.canTransitionToSelf = true;
            anyToBow.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            anyToBow.AddCondition(AnimatorConditionMode.Equals, 3, "WeaponKind");

            var bowToRun = atkBow.AddTransition(runState);
            bowToRun.hasExitTime = true;
            bowToRun.exitTime = 0.78f;
            bowToRun.duration = 0.16f;
            bowToRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

            var bowToIdle = atkBow.AddTransition(idleState);
            bowToIdle.hasExitTime = true;
            bowToIdle.exitTime = 0.88f;
            bowToIdle.duration = 0.22f;

            // Parry (raises static guard pose unless already blocking)
            var anyToParry = sm.AddAnyStateTransition(parryState);
            anyToParry.hasExitTime = false;
            anyToParry.duration = 0.10f;
            anyToParry.canTransitionToSelf = false;
            anyToParry.AddCondition(AnimatorConditionMode.If, 0f, "Parry");
            anyToParry.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsBlocking");

            AddReturnToIdleTransitions(parryState, idleState, idleGreatSwordState, hasExitTime: false, exitTime: 0.9f, duration: 0.18f, AnimatorConditionMode.IfNot, 0f, "Parry");

            // Continuous Hold-Guard & Block Impact
            var guardSources = new[] { idleState, idleGreatSwordState, idleVariantState, runState, atkLightRecover, atkHeavyRecover, parryState };
            foreach (var src in guardSources)
            {
                var toHeavyBlock = src.AddTransition(blockHoldHeavyState);
                toHeavyBlock.hasExitTime = false;
                toHeavyBlock.duration = 0.14f;
                toHeavyBlock.AddCondition(AnimatorConditionMode.If, 0f, "IsBlocking");
                toHeavyBlock.AddCondition(AnimatorConditionMode.Equals, 1, "WeaponKind");
                toHeavyBlock.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsStunned");
                toHeavyBlock.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsKnockedDown");
                toHeavyBlock.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGettingUp");
                toHeavyBlock.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");

                var toLightBlock = src.AddTransition(blockHoldLightState);
                toLightBlock.hasExitTime = false;
                toLightBlock.duration = 0.14f;
                toLightBlock.AddCondition(AnimatorConditionMode.If, 0f, "IsBlocking");
                toLightBlock.AddCondition(AnimatorConditionMode.NotEqual, 1, "WeaponKind");
                toLightBlock.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsStunned");
                toLightBlock.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsKnockedDown");
                toLightBlock.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGettingUp");
                toLightBlock.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");
            }

            var heavyBlockSwitchToLight = blockHoldHeavyState.AddTransition(blockHoldLightState);
            heavyBlockSwitchToLight.hasExitTime = false;
            heavyBlockSwitchToLight.duration = 0.16f;
            heavyBlockSwitchToLight.AddCondition(AnimatorConditionMode.If, 0f, "IsBlocking");
            heavyBlockSwitchToLight.AddCondition(AnimatorConditionMode.NotEqual, 1, "WeaponKind");

            var lightBlockSwitchToHeavy = blockHoldLightState.AddTransition(blockHoldHeavyState);
            lightBlockSwitchToHeavy.hasExitTime = false;
            lightBlockSwitchToHeavy.duration = 0.16f;
            lightBlockSwitchToHeavy.AddCondition(AnimatorConditionMode.If, 0f, "IsBlocking");
            lightBlockSwitchToHeavy.AddCondition(AnimatorConditionMode.Equals, 1, "WeaponKind");

            foreach (var holdState in new[] { blockHoldHeavyState, blockHoldLightState })
            {
                var toImpact = holdState.AddTransition(blockImpactState);
                toImpact.hasExitTime = false;
                toImpact.duration = 0.06f;
                toImpact.AddCondition(AnimatorConditionMode.If, 0f, "BlockImpact");

                var toRunOnRelease = holdState.AddTransition(runState);
                toRunOnRelease.hasExitTime = false;
                toRunOnRelease.duration = 0.16f;
                toRunOnRelease.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsBlocking");
                toRunOnRelease.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

                AddReturnToIdleTransitions(holdState, idleState, idleGreatSwordState, hasExitTime: false, exitTime: 0.9f, duration: 0.20f, AnimatorConditionMode.IfNot, 0f, "IsBlocking");
            }

            var impactSelf = blockImpactState.AddTransition(blockImpactState);
            impactSelf.hasExitTime = false;
            impactSelf.duration = 0.04f;
            impactSelf.AddCondition(AnimatorConditionMode.If, 0f, "BlockImpact");

            var impactToHeavyHold = blockImpactState.AddTransition(blockHoldHeavyState);
            impactToHeavyHold.hasExitTime = true;
            impactToHeavyHold.exitTime = 0.90f;
            impactToHeavyHold.duration = 0.16f;
            impactToHeavyHold.AddCondition(AnimatorConditionMode.If, 0f, "IsBlocking");
            impactToHeavyHold.AddCondition(AnimatorConditionMode.Equals, 1, "WeaponKind");

            var impactToLightHold = blockImpactState.AddTransition(blockHoldLightState);
            impactToLightHold.hasExitTime = true;
            impactToLightHold.exitTime = 0.90f;
            impactToLightHold.duration = 0.16f;
            impactToLightHold.AddCondition(AnimatorConditionMode.If, 0f, "IsBlocking");
            impactToLightHold.AddCondition(AnimatorConditionMode.NotEqual, 1, "WeaponKind");

            var impactToRun = blockImpactState.AddTransition(runState);
            impactToRun.hasExitTime = true;
            impactToRun.exitTime = 0.85f;
            impactToRun.duration = 0.20f;
            impactToRun.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsBlocking");
            impactToRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

            AddReturnToIdleTransitions(blockImpactState, idleState, idleGreatSwordState, hasExitTime: true, exitTime: 0.88f, duration: 0.20f, AnimatorConditionMode.IfNot, 0f, "IsBlocking");

            // Guard Break Stun
            var anyToStunned = sm.AddAnyStateTransition(stunnedState);
            anyToStunned.hasExitTime = false;
            anyToStunned.duration = 0.12f;
            anyToStunned.canTransitionToSelf = false;
            anyToStunned.AddCondition(AnimatorConditionMode.If, 0f, "IsStunned");
            anyToStunned.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");

            var stunnedToRun = stunnedState.AddTransition(runState);
            stunnedToRun.hasExitTime = false;
            stunnedToRun.duration = 0.20f;
            stunnedToRun.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsStunned");
            stunnedToRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

            AddReturnToIdleTransitions(stunnedState, idleState, idleGreatSwordState, hasExitTime: false, exitTime: 0.9f, duration: 0.22f, AnimatorConditionMode.IfNot, 0f, "IsStunned");

            // Knockdown: FallingDown (immune, no dodge-cancel) -> GettingUp (vulnerable, dodge-cancellable)
            var anyToFallingDown = sm.AddAnyStateTransition(fallingDownState);
            anyToFallingDown.hasExitTime = false;
            anyToFallingDown.duration = 0.10f;
            anyToFallingDown.canTransitionToSelf = false;
            anyToFallingDown.AddCondition(AnimatorConditionMode.If, 0f, "IsKnockedDown");
            anyToFallingDown.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");

            var fallingToGettingUp = fallingDownState.AddTransition(gettingUpState);
            fallingToGettingUp.hasExitTime = false;
            fallingToGettingUp.duration = 0.34f;
            fallingToGettingUp.AddCondition(AnimatorConditionMode.If, 0f, "IsGettingUp");

            var fallingToIdle = fallingDownState.AddTransition(idleState);
            fallingToIdle.hasExitTime = false;
            fallingToIdle.duration = 0.24f;
            fallingToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsKnockedDown");
            fallingToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGettingUp");

            var gettingUpToRun = gettingUpState.AddTransition(runState);
            gettingUpToRun.hasExitTime = false;
            gettingUpToRun.duration = 0.20f;
            gettingUpToRun.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGettingUp");
            gettingUpToRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

            AddReturnToIdleTransitions(gettingUpState, idleState, idleGreatSwordState, hasExitTime: false, exitTime: 0.9f, duration: 0.24f, AnimatorConditionMode.IfNot, 0f, "IsGettingUp");

            // Dodge (Roll forward/sideways vs Backstep)
            var anyToDodge = sm.AddAnyStateTransition(dodgeState);
            anyToDodge.hasExitTime = false;
            anyToDodge.duration = 0.08f;
            anyToDodge.canTransitionToSelf = false;
            anyToDodge.AddCondition(AnimatorConditionMode.If, 0f, "Dodge");

            var dodgeToRun = dodgeState.AddTransition(runState);
            dodgeToRun.hasExitTime = true;
            dodgeToRun.exitTime = 0.78f;
            dodgeToRun.duration = 0.16f;
            dodgeToRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

            AddReturnToIdleTransitions(dodgeState, idleState, idleGreatSwordState, hasExitTime: true, exitTime: 0.88f, duration: 0.18f);

            var anyToDodgeBack = sm.AddAnyStateTransition(dodgeBackState);
            anyToDodgeBack.hasExitTime = false;
            anyToDodgeBack.duration = 0.08f;
            anyToDodgeBack.canTransitionToSelf = false;
            anyToDodgeBack.AddCondition(AnimatorConditionMode.If, 0f, "DodgeBack");

            var dodgeBackToRun = dodgeBackState.AddTransition(runState);
            dodgeBackToRun.hasExitTime = true;
            dodgeBackToRun.exitTime = 0.78f;
            dodgeBackToRun.duration = 0.16f;
            dodgeBackToRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

            AddReturnToIdleTransitions(dodgeBackState, idleState, idleGreatSwordState, hasExitTime: true, exitTime: 0.88f, duration: 0.18f);

            // Drink Flask
            var anyToDrink = sm.AddAnyStateTransition(drinkState);
            anyToDrink.hasExitTime = false;
            anyToDrink.duration = 0.16f;
            anyToDrink.canTransitionToSelf = false;
            anyToDrink.AddCondition(AnimatorConditionMode.If, 0f, "IsDrinking");

            AddReturnToIdleTransitions(drinkState, idleState, idleGreatSwordState, hasExitTime: false, exitTime: 0.9f, duration: 0.18f, AnimatorConditionMode.IfNot, 0f, "IsDrinking");

            // Fishing transitions (non-retriggering state flow)
            var idleToFishCast = idleState.AddTransition(fishingCastState);
            idleToFishCast.hasExitTime = false;
            idleToFishCast.duration = 0.16f;
            idleToFishCast.AddCondition(AnimatorConditionMode.Equals, 1, "FishingMode");

            var idleToFishWait = idleState.AddTransition(fishingIdleState);
            idleToFishWait.hasExitTime = false;
            idleToFishWait.duration = 0.18f;
            idleToFishWait.AddCondition(AnimatorConditionMode.Greater, 1, "FishingMode");

            var runToFishWait = runState.AddTransition(fishingIdleState);
            runToFishWait.hasExitTime = false;
            runToFishWait.duration = 0.18f;
            runToFishWait.AddCondition(AnimatorConditionMode.Greater, 1, "FishingMode");

            var fishCastToWait = fishingCastState.AddTransition(fishingIdleState);
            fishCastToWait.hasExitTime = true;
            fishCastToWait.exitTime = 0.85f;
            fishCastToWait.duration = 0.20f;

            var fishCastCancel = fishingCastState.AddTransition(idleState);
            fishCastCancel.hasExitTime = false;
            fishCastCancel.duration = 0.18f;
            fishCastCancel.AddCondition(AnimatorConditionMode.Equals, 0, "FishingMode");

            var fishWaitToIdle = fishingIdleState.AddTransition(idleState);
            fishWaitToIdle.hasExitTime = false;
            fishWaitToIdle.duration = 0.20f;
            fishWaitToIdle.AddCondition(AnimatorConditionMode.Equals, 0, "FishingMode");

            // Life skill actions (Pick vs Mine/Chop)
            var anyToPick = sm.AddAnyStateTransition(lifePickState);
            anyToPick.hasExitTime = false;
            anyToPick.duration = 0.14f;
            anyToPick.canTransitionToSelf = true;
            anyToPick.AddCondition(AnimatorConditionMode.If, 0f, "FarmAction");
            anyToPick.AddCondition(AnimatorConditionMode.Equals, 0, "LifeActionKind");

            var pickToIdle = lifePickState.AddTransition(idleState);
            pickToIdle.hasExitTime = true;
            pickToIdle.exitTime = 0.85f;
            pickToIdle.duration = 0.20f;

            var anyToMineChop = sm.AddAnyStateTransition(lifeMineChopState);
            anyToMineChop.hasExitTime = false;
            anyToMineChop.duration = 0.14f;
            anyToMineChop.canTransitionToSelf = true;
            anyToMineChop.AddCondition(AnimatorConditionMode.If, 0f, "FarmAction");
            anyToMineChop.AddCondition(AnimatorConditionMode.Equals, 1, "LifeActionKind");

            var mineToIdle = lifeMineChopState.AddTransition(idleState);
            mineToIdle.hasExitTime = true;
            mineToIdle.exitTime = 0.85f;
            mineToIdle.duration = 0.20f;

            // Death
            var anyToDeath = sm.AddAnyStateTransition(deathState);
            anyToDeath.hasExitTime = false;
            anyToDeath.duration = 0.18f;
            anyToDeath.canTransitionToSelf = false;
            anyToDeath.AddCondition(AnimatorConditionMode.If, 0f, "IsDead");

            var deathToIdle = deathState.AddTransition(idleState);
            deathToIdle.hasExitTime = false;
            deathToIdle.duration = 0.22f;
            deathToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static void EnsureKnightMixamoAssetsConfigured()
        {
            string dodgePath = AFAssetPaths.KnightSkinAndDodgeFbx;
            string blockingPath = AFAssetPaths.AnimBlockParryFbx;
            if (!File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", dodgePath)))) return;

            Avatar sourceAvatar = LoadHumanoidAvatar(blockingPath);
            if (AssetImporter.GetAtPath(dodgePath) is ModelImporter dodgeImp)
            {
                bool dirty = false;
                if (!AssetDatabase.IsValidFolder($"{AFAssetPaths.KnightDir}/Textures"))
                {
                    AssetDatabase.CreateFolder(AFAssetPaths.KnightDir, "Textures");
                    dodgeImp.ExtractTextures($"{AFAssetPaths.KnightDir}/Textures");
                    dirty = true;
                }

                Avatar dodgeAvatar = LoadHumanoidAvatar(dodgePath);
                if ((dodgeAvatar == null || !dodgeAvatar.isHuman || !dodgeAvatar.isValid) && sourceAvatar != null)
                {
                    dodgeImp.animationType = ModelImporterAnimationType.Human;
                    dodgeImp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                    dodgeImp.sourceAvatar = sourceAvatar;
                    dirty = true;
                }

                const float DodgeFirstFrame = 18f;
                const float DodgeLastFrame = 56f;
                var defaults = dodgeImp.defaultClipAnimations;
                bool needsClipUpdate = defaults != null && defaults.Length > 0
                    && (dodgeImp.clipAnimations == null
                        || dodgeImp.clipAnimations.Length == 0
                        || !dodgeImp.clipAnimations[0].lockRootPositionXZ
                        || Mathf.Abs(dodgeImp.clipAnimations[0].firstFrame - DodgeFirstFrame) > 0.5f
                        || Mathf.Abs(dodgeImp.clipAnimations[0].lastFrame - DodgeLastFrame) > 0.5f);
                if (needsClipUpdate)
                {
                    for (int i = 0; i < defaults.Length; i++)
                    {
                        defaults[i].firstFrame = Mathf.Min(DodgeFirstFrame, defaults[i].lastFrame - 5f);
                        defaults[i].lastFrame = Mathf.Min(DodgeLastFrame, defaults[i].lastFrame);
                        defaults[i].lockRootPositionXZ = true;
                        defaults[i].lockRootHeightY = true;
                        defaults[i].lockRootRotation = true;
                        defaults[i].keepOriginalPositionY = true;
                    }
                    dodgeImp.clipAnimations = defaults;
                    dirty = true;
                }

                if (dirty)
                {
                    dodgeImp.SaveAndReimport();
                }
            }

            ConfigureLightSwordBlockClips(blockingPath);
            ConfigureLoopingClip(AFAssetPaths.AnimFishingIdleFbx);

            Avatar xBotAvatar = EnsureXBotTPoseAvatar();
            ConfigureSingleMixamoClip(AFAssetPaths.AnimWalkFbx, xBotAvatar, 0f, 31f, loopTime: true, lockRoot: true);
            ConfigureSingleMixamoClip(AFAssetPaths.AnimSlowRunFbx, xBotAvatar, 0f, 22f, loopTime: true, lockRoot: true);
            ConfigureSingleMixamoClip(AFAssetPaths.AnimFastRunFbx, xBotAvatar, 0f, 16f, loopTime: true, lockRoot: true);
            ConfigureSingleMixamoClip(AFAssetPaths.AnimIdleVariantFbx, xBotAvatar, 8f, 162f, loopTime: false, lockRoot: true);
            ConfigureSingleMixamoClip(AFAssetPaths.AnimDodgeBackwardFbx, xBotAvatar, 1f, 28f, loopTime: false, lockRoot: true);
            ConfigureSingleMixamoClip(AFAssetPaths.AnimGreatswordChargedFbx, null, 36f, 148f, loopTime: false, lockRoot: true);
            ConfigureSingleMixamoClip(AFAssetPaths.AnimBowShootFbx, xBotAvatar, 2f, 19f, loopTime: false, lockRoot: true);
            ConfigureCastSpellComboClips(AFAssetPaths.AnimCastSpellComboFbx, xBotAvatar);

            Avatar maleAvatar = LoadHumanoidAvatar(AFAssetPaths.MaleModularBaseFbx) ?? xBotAvatar;
            ConfigureLightSwordComboClips(AFAssetPaths.AnimLightSwordComboFbx, maleAvatar);
            ConfigureSingleMixamoClip(AFAssetPaths.AnimIdleMaleFbx, null, 0f, 106f, loopTime: true, lockRoot: true);
            ConfigureSingleMixamoClip(AFAssetPaths.AnimGreatSwordIdleFbx, null, 0f, 226f, loopTime: true, lockRoot: true);
            ConfigureGreatSwordComboClips(AFAssetPaths.AnimGreatSwordSlashFbx, null);
            ConfigureGreatSwordBlockClips(AFAssetPaths.AnimGreatSwordBlockImpactFbx, null);
            ConfigureSingleMixamoClip(AFAssetPaths.AnimFallingDownFbx, null, 4f, 64f, loopTime: false, lockRoot: true);
            ConfigureSingleMixamoClip(AFAssetPaths.AnimGettingUpFbx, null, 6f, 62f, loopTime: false, lockRoot: true, rotationOffsetY: 45f);
            EnsureGuardBreakStunClip();
        }

        private static Avatar EnsureXBotTPoseAvatar()
        {
            string rigFullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", AFAssetPaths.XBotTPoseRigFbx));
            if (!File.Exists(rigFullPath))
            {
                string srcFullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", AFAssetPaths.AnimWalkFbx));
                if (!File.Exists(srcFullPath)) return null;
                File.Copy(srcFullPath, rigFullPath, overwrite: true);
                AssetDatabase.ImportAsset(AFAssetPaths.XBotTPoseRigFbx, ImportAssetOptions.ForceUpdate);
            }

            if (AssetImporter.GetAtPath(AFAssetPaths.XBotTPoseRigFbx) is ModelImporter imp)
            {
                if (imp.animationType != ModelImporterAnimationType.Human
                    || imp.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel
                    || imp.importAnimation)
                {
                    imp.animationType = ModelImporterAnimationType.Human;
                    imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    imp.sourceAvatar = null;
                    imp.importAnimation = false;
                    imp.SaveAndReimport();
                }
            }

            return LoadHumanoidAvatar(AFAssetPaths.XBotTPoseRigFbx);
        }

        private static void ConfigureSingleMixamoClip(
            string fbxPath,
            Avatar xBotAvatar,
            float firstFrame,
            float lastFrame,
            bool loopTime,
            bool lockRoot,
            float rotationOffsetY = 0f)
        {
            if (!File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", fbxPath)))) return;
            if (AssetImporter.GetAtPath(fbxPath) is not ModelImporter imp) return;

            bool dirty = EnsureHumanoidAvatarSetup(imp, xBotAvatar);

            var defaults = imp.defaultClipAnimations;
            if (defaults != null && defaults.Length > 0)
            {
                float clampedFirst = Mathf.Clamp(firstFrame, 0f, Mathf.Max(0f, defaults[0].lastFrame - 2f));
                float clampedLast = Mathf.Clamp(lastFrame, clampedFirst + 2f, defaults[0].lastFrame);
                bool needsClipUpdate = imp.clipAnimations == null
                    || imp.clipAnimations.Length != 1
                    || imp.clipAnimations[0].loopTime != loopTime
                    || imp.clipAnimations[0].lockRootPositionXZ != lockRoot
                    || imp.clipAnimations[0].lockRootHeightY != lockRoot
                    || imp.clipAnimations[0].lockRootRotation != lockRoot
                    || imp.clipAnimations[0].heightFromFeet != lockRoot
                    || imp.clipAnimations[0].keepOriginalPositionY
                    || imp.clipAnimations[0].keepOriginalPositionXZ
                    || !imp.clipAnimations[0].keepOriginalOrientation
                    || Mathf.Abs(imp.clipAnimations[0].rotationOffset - rotationOffsetY) > 0.5f
                    || Mathf.Abs(imp.clipAnimations[0].firstFrame - clampedFirst) > 0.5f
                    || Mathf.Abs(imp.clipAnimations[0].lastFrame - clampedLast) > 0.5f;

                if (needsClipUpdate)
                {
                    var clip = defaults[0];
                    clip.firstFrame = clampedFirst;
                    clip.lastFrame = clampedLast;
                    clip.loopTime = loopTime;
                    clip.lockRootPositionXZ = lockRoot;
                    clip.lockRootHeightY = lockRoot;
                    clip.lockRootRotation = lockRoot;
                    clip.heightFromFeet = lockRoot;
                    clip.keepOriginalPositionY = false;
                    clip.keepOriginalPositionXZ = false;
                    clip.keepOriginalOrientation = true;
                    clip.rotationOffset = rotationOffsetY;
                    imp.clipAnimations = new[] { clip };
                    dirty = true;
                }
            }

            if (dirty)
            {
                imp.SaveAndReimport();
            }
        }

        private static void ConfigureCastSpellComboClips(string fbxPath, Avatar xBotAvatar)
        {
            ConfigureMultiClipMixamoFbx(
                fbxPath,
                xBotAvatar,
                new[]
                {
                    ("CastSpell_1", 4f, 31f),
                    ("CastSpell_2", 32f, 54f),
                    ("CastSpell_3", 55f, 88f)
                });
        }

        private static void ConfigureLightSwordComboClips(string fbxPath, Avatar sourceAvatar)
        {
            ConfigureMultiClipMixamoFbx(
                fbxPath,
                sourceAvatar,
                new[]
                {
                    ("SwordCombo_1", 12f, 40f, false),
                    ("SwordCombo_2", 41f, 70f, false),
                    ("SwordCombo_3", 71f, 100f, false),
                    ("SwordCombo_Recover", 100f, 134f, false)
                });
        }

        private static void ConfigureGreatSwordComboClips(string fbxPath, Avatar sourceAvatar)
        {
            ConfigureMultiClipMixamoFbx(
                fbxPath,
                sourceAvatar,
                new[]
                {
                    ("GreatSword_1", 0f, 31f, false),
                    ("GreatSword_2", 31f, 56f, false),
                    ("GreatSword_3", 56f, 80f, false),
                    ("GreatSword_Recover", 80f, 98f, false)
                });
        }

        private static void ConfigureLightSwordBlockClips(string fbxPath)
        {
            if (!File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", fbxPath)))) return;
            if (AssetImporter.GetAtPath(fbxPath) is not ModelImporter imp) return;

            var defaults = imp.defaultClipAnimations;
            if (defaults == null || defaults.Length == 0) return;

            string takeName = defaults[0].takeName;
            float maxFrame = defaults[0].lastFrame;
            var specs = new[]
            {
                ("Block_Parry", 0f, Mathf.Min(40f, maxFrame), false),
                ("LightSword_GuardHold", 27f, Mathf.Min(28f, maxFrame), true)
            };

            bool needsClipUpdate = imp.clipAnimations == null || imp.clipAnimations.Length != specs.Length;
            if (!needsClipUpdate)
            {
                for (int i = 0; i < specs.Length; i++)
                {
                    var existing = imp.clipAnimations[i];
                    if (!string.Equals(existing.name, specs[i].Item1, System.StringComparison.Ordinal)
                        || existing.loopTime != specs[i].Item4
                        || !existing.lockRootPositionXZ
                        || !existing.lockRootHeightY
                        || !existing.lockRootRotation
                        || !existing.heightFromFeet
                        || existing.keepOriginalPositionY
                        || existing.keepOriginalPositionXZ
                        || !existing.keepOriginalOrientation
                        || Mathf.Abs(existing.firstFrame - specs[i].Item2) > 0.5f
                        || Mathf.Abs(existing.lastFrame - specs[i].Item3) > 0.5f)
                    {
                        needsClipUpdate = true;
                        break;
                    }
                }
            }

            if (needsClipUpdate)
            {
                var clips = new ModelImporterClipAnimation[specs.Length];
                for (int i = 0; i < specs.Length; i++)
                {
                    clips[i] = new ModelImporterClipAnimation
                    {
                        name = specs[i].Item1,
                        takeName = takeName,
                        firstFrame = specs[i].Item2,
                        lastFrame = specs[i].Item3,
                        loopTime = specs[i].Item4,
                        lockRootPositionXZ = true,
                        lockRootHeightY = true,
                        lockRootRotation = true,
                        heightFromFeet = true,
                        keepOriginalPositionY = false,
                        keepOriginalPositionXZ = false,
                        keepOriginalOrientation = true
                    };
                }
                imp.clipAnimations = clips;
                imp.SaveAndReimport();
            }
        }

        private static void ConfigureGreatSwordBlockClips(string fbxPath, Avatar sourceAvatar)
        {
            ConfigureMultiClipMixamoFbx(
                fbxPath,
                sourceAvatar,
                new[]
                {
                    ("GreatSword_GuardHold", 0f, 1f, true),
                    ("GreatSword_BlockImpact", 0f, 20f, false)
                });
        }

        private static void ConfigureMultiClipMixamoFbx(
            string fbxPath,
            Avatar sourceAvatar,
            (string name, float first, float last)[] specs)
        {
            var expanded = new (string name, float first, float last, bool loopTime)[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                expanded[i] = (specs[i].name, specs[i].first, specs[i].last, false);
            }
            ConfigureMultiClipMixamoFbx(fbxPath, sourceAvatar, expanded);
        }

        private static bool EnsureHumanoidAvatarSetup(ModelImporter imp, Avatar sourceAvatar)
        {
            if (sourceAvatar != null)
            {
                if (imp.animationType != ModelImporterAnimationType.Human
                    || imp.avatarSetup != ModelImporterAvatarSetup.CopyFromOther
                    || imp.sourceAvatar != sourceAvatar)
                {
                    imp.animationType = ModelImporterAnimationType.Human;
                    imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                    imp.sourceAvatar = sourceAvatar;
                    return true;
                }
                return false;
            }

            if (imp.animationType != ModelImporterAnimationType.Human
                || imp.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel
                || imp.sourceAvatar != null)
            {
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.sourceAvatar = null;
                return true;
            }
            return false;
        }

        private static void ConfigureMultiClipMixamoFbx(
            string fbxPath,
            Avatar sourceAvatar,
            (string name, float first, float last, bool loopTime)[] specs)
        {
            if (!File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", fbxPath)))) return;
            if (AssetImporter.GetAtPath(fbxPath) is not ModelImporter imp) return;

            bool dirty = EnsureHumanoidAvatarSetup(imp, sourceAvatar);

            var defaults = imp.defaultClipAnimations;
            if (defaults != null && defaults.Length > 0)
            {
                string takeName = defaults[0].takeName;
                float maxFrame = defaults[0].lastFrame;

                bool needsClipUpdate = imp.clipAnimations == null || imp.clipAnimations.Length != specs.Length;
                if (!needsClipUpdate)
                {
                    for (int i = 0; i < specs.Length; i++)
                    {
                        var existing = imp.clipAnimations[i];
                        float clampedLast = Mathf.Min(specs[i].last, maxFrame);
                        if (!string.Equals(existing.name, specs[i].name, System.StringComparison.Ordinal)
                            || existing.loopTime != specs[i].loopTime
                            || !existing.lockRootPositionXZ
                            || !existing.lockRootHeightY
                            || !existing.lockRootRotation
                            || !existing.heightFromFeet
                            || existing.keepOriginalPositionY
                            || !existing.keepOriginalOrientation
                            || Mathf.Abs(existing.firstFrame - specs[i].first) > 0.5f
                            || Mathf.Abs(existing.lastFrame - clampedLast) > 0.5f)
                        {
                            needsClipUpdate = true;
                            break;
                        }
                    }
                }

                if (needsClipUpdate)
                {
                    var clips = new ModelImporterClipAnimation[specs.Length];
                    for (int i = 0; i < specs.Length; i++)
                    {
                        clips[i] = new ModelImporterClipAnimation
                        {
                            name = specs[i].name,
                            takeName = takeName,
                            firstFrame = specs[i].first,
                            lastFrame = Mathf.Min(specs[i].last, maxFrame),
                            loopTime = specs[i].loopTime,
                            lockRootPositionXZ = true,
                            lockRootHeightY = true,
                            lockRootRotation = true,
                            heightFromFeet = true,
                            keepOriginalPositionY = false,
                            keepOriginalOrientation = true
                        };
                    }
                    imp.clipAnimations = clips;
                    dirty = true;
                }
            }

            if (dirty)
            {
                imp.SaveAndReimport();
            }
        }

        private static void EnsureModularCharacterAssetsConfigured()
        {
            string maleModularPath = AFAssetPaths.MaleModularBaseFbx;
            if (!File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", maleModularPath)))) return;

            if (AssetImporter.GetAtPath(maleModularPath) is ModelImporter imp)
            {
                if (imp.animationType != ModelImporterAnimationType.Human
                    || imp.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel
                    || imp.importAnimation)
                {
                    imp.animationType = ModelImporterAnimationType.Human;
                    imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    imp.importAnimation = false;
                    imp.SaveAndReimport();
                }
            }

            string heavyArmorPath = AFAssetPaths.HeavyArmorSetFbx;
            if (File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", heavyArmorPath)))
                && AssetImporter.GetAtPath(heavyArmorPath) is ModelImporter armorImp)
            {
                if (armorImp.animationType != ModelImporterAnimationType.Generic
                    || armorImp.importAnimation)
                {
                    armorImp.animationType = ModelImporterAnimationType.Generic;
                    armorImp.importAnimation = false;
                    armorImp.SaveAndReimport();
                }
            }

            ConfigureWeaponPropFbx(AFAssetPaths.LightSwordFbx);
            ConfigureWeaponPropFbx(AFAssetPaths.GreatSwordFbx);
        }

        private static void ConfigureWeaponPropFbx(string fbxPath)
        {
            if (File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", fbxPath)))
                && AssetImporter.GetAtPath(fbxPath) is ModelImporter swordImp)
            {
                if (swordImp.animationType != ModelImporterAnimationType.None
                    || swordImp.importAnimation)
                {
                    swordImp.animationType = ModelImporterAnimationType.None;
                    swordImp.importAnimation = false;
                    swordImp.SaveAndReimport();
                }
            }
        }

        private static void ConfigureLoopingClip(string fbxPath)
        {
            if (AssetImporter.GetAtPath(fbxPath) is not ModelImporter imp) return;
            var defaults = imp.defaultClipAnimations;
            if (defaults == null || defaults.Length == 0) return;

            bool needsReimport = imp.clipAnimations == null || imp.clipAnimations.Length == 0 || !imp.clipAnimations[0].loopTime;
            if (!needsReimport) return;

            for (int i = 0; i < defaults.Length; i++)
            {
                defaults[i].loopTime = true;
            }
            imp.clipAnimations = defaults;
            imp.SaveAndReimport();
        }

        public static Avatar LoadHumanoidAvatar(string fbxPath)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            if (assets == null) return null;
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Avatar av && av.isHuman && av.isValid)
                {
                    return av;
                }
            }
            return null;
        }

        private static void ConfigureSwordComboTransitions(
            AnimatorStateMachine sm,
            AnimatorState atk0,
            AnimatorState atk1,
            AnimatorState atk2,
            AnimatorState atkRecover,
            AnimatorState runState,
            AnimatorState idleState,
            AnimatorState idleGreatSwordState,
            int weaponKind,
            bool filterNotCharged,
            float recoverExitTime0,
            float recoverExitTime1,
            float recoverExitTime2)
        {
            AddWeaponComboAnyTransition(sm, atk0, weaponKind, comboIdx: 0, canTransitionToSelf: true, filterNotCharged);
            AddWeaponComboAnyTransition(sm, atk1, weaponKind, comboIdx: 1, canTransitionToSelf: false, filterNotCharged);
            AddWeaponComboAnyTransition(sm, atk2, weaponKind, comboIdx: 2, canTransitionToSelf: false, filterNotCharged);

            AddWeaponComboChainTransition(atk0, atk1, weaponKind, comboIdx: 1, duration: 0.10f, filterNotCharged);
            AddWeaponComboChainTransition(atk1, atk2, weaponKind, comboIdx: 2, duration: 0.10f, filterNotCharged);
            AddWeaponComboChainTransition(atk2, atk0, weaponKind, comboIdx: 0, duration: 0.10f, filterNotCharged);

            var r0 = atk0.AddTransition(atkRecover);
            r0.hasExitTime = true;
            r0.exitTime = recoverExitTime0;
            r0.duration = 0.16f;

            var r1 = atk1.AddTransition(atkRecover);
            r1.hasExitTime = true;
            r1.exitTime = recoverExitTime1;
            r1.duration = 0.16f;

            var r2 = atk2.AddTransition(atkRecover);
            r2.hasExitTime = true;
            r2.exitTime = recoverExitTime2;
            r2.duration = 0.12f;

            var recoverToRun = atkRecover.AddTransition(runState);
            recoverToRun.hasExitTime = false;
            recoverToRun.duration = 0.16f;
            recoverToRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

            var recoverToIdle = atkRecover.AddTransition(weaponKind == 1 ? idleGreatSwordState : idleState);
            recoverToIdle.hasExitTime = true;
            recoverToIdle.exitTime = 0.92f;
            recoverToIdle.duration = 0.24f;
        }

        private static void AddWeaponComboAnyTransition(
            AnimatorStateMachine sm,
            AnimatorState dest,
            int weaponKind,
            int comboIdx,
            bool canTransitionToSelf,
            bool filterNotCharged)
        {
            var t = sm.AddAnyStateTransition(dest);
            t.hasExitTime = false;
            t.duration = 0.10f;
            t.canTransitionToSelf = canTransitionToSelf;
            t.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            t.AddCondition(AnimatorConditionMode.Equals, weaponKind, "WeaponKind");
            t.AddCondition(AnimatorConditionMode.Equals, comboIdx, "ComboIndex");
            if (filterNotCharged)
            {
                t.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsCharged");
            }
        }

        private static void AddWeaponComboChainTransition(
            AnimatorState src,
            AnimatorState dest,
            int weaponKind,
            int comboIdx,
            float duration,
            bool filterNotCharged)
        {
            var t = src.AddTransition(dest);
            t.hasExitTime = false;
            t.duration = duration;
            t.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            t.AddCondition(AnimatorConditionMode.Equals, weaponKind, "WeaponKind");
            t.AddCondition(AnimatorConditionMode.Equals, comboIdx, "ComboIndex");
            if (filterNotCharged)
            {
                t.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsCharged");
            }
        }

        private static void AddReturnToIdleTransitions(
            AnimatorState src,
            AnimatorState idleState,
            AnimatorState idleGreatSwordState,
            bool hasExitTime,
            float exitTime,
            float duration,
            AnimatorConditionMode? extraMode = null,
            float extraThreshold = 0f,
            string extraParam = null)
        {
            var toGs = src.AddTransition(idleGreatSwordState);
            toGs.hasExitTime = hasExitTime;
            toGs.exitTime = exitTime;
            toGs.duration = duration;
            toGs.AddCondition(AnimatorConditionMode.Equals, 1, "WeaponKind");
            if (extraMode.HasValue && !string.IsNullOrEmpty(extraParam))
            {
                toGs.AddCondition(extraMode.Value, extraThreshold, extraParam);
            }

            var toDefault = src.AddTransition(idleState);
            toDefault.hasExitTime = hasExitTime;
            toDefault.exitTime = exitTime;
            toDefault.duration = duration;
            toDefault.AddCondition(AnimatorConditionMode.NotEqual, 1, "WeaponKind");
            if (extraMode.HasValue && !string.IsNullOrEmpty(extraParam))
            {
                toDefault.AddCondition(extraMode.Value, extraThreshold, extraParam);
            }
        }

        private static AnimationClip EnsureGuardBreakStunClip()
        {
            EnsureFolder("Assets/Art/04_Animations", "Combat");
            string path = AFAssetPaths.AnimGuardBreakStunClip;
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }
            else
            {
                clip.ClearCurves();
            }

            clip.name = "Anim_GuardBreakStun";
            const float dur = 1.0f;

            void SetMuscleCurve(string muscleName, params (float t, float v)[] keys)
            {
                var kfs = new Keyframe[keys.Length];
                for (int i = 0; i < keys.Length; i++) kfs[i] = new Keyframe(keys[i].t, keys[i].v);
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), muscleName), new AnimationCurve(kfs));
            }

            // Reeling backward with dizzy head sway and open lowered arms (Humanoid muscle space)
            SetMuscleCurve("Spine Front-Back", (0f, -0.35f), (0.25f, -0.22f), (0.5f, -0.42f), (0.75f, -0.25f), (dur, -0.35f));
            SetMuscleCurve("Spine Left-Right", (0f, -0.24f), (0.5f, 0.24f), (dur, -0.24f));
            SetMuscleCurve("Chest Front-Back", (0f, -0.28f), (0.5f, -0.38f), (dur, -0.28f));
            SetMuscleCurve("Chest Left-Right", (0f, 0.20f), (0.5f, -0.20f), (dur, 0.20f));
            SetMuscleCurve("Neck Nod Down-Up", (0f, -0.25f), (0.5f, -0.35f), (dur, -0.25f));
            SetMuscleCurve("Head Nod Down-Up", (0f, -0.30f), (0.5f, -0.18f), (dur, -0.30f));
            SetMuscleCurve("Head Tilt Left-Right", (0f, -0.28f), (0.5f, 0.28f), (dur, -0.28f));
            SetMuscleCurve("Left Arm Down-Up", (0f, -0.15f), (0.5f, 0.05f), (dur, -0.15f));
            SetMuscleCurve("Right Arm Down-Up", (0f, -0.15f), (0.5f, 0.05f), (dur, -0.15f));
            SetMuscleCurve("Left Forearm Stretch", (0f, 0.20f), (0.5f, 0.35f), (dur, 0.20f));
            SetMuscleCurve("Right Forearm Stretch", (0f, 0.20f), (0.5f, 0.35f), (dur, 0.20f));

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            settings.stopTime = dur;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            EditorUtility.SetDirty(clip);
            AssetDatabase.SaveAssets();
            return clip;
        }

        private static void AddAttackTransition(
            AnimatorStateMachine sm,
            AnimatorState atkState,
            AnimatorState idleState,
            int? weaponEquals,
            int? weaponNotEqual,
            int comboIdx,
            bool? isChargedEquals = null)
        {
            var t = sm.AddAnyStateTransition(atkState);
            t.hasExitTime = false;
            t.duration = 0.04f;
            t.canTransitionToSelf = true;
            t.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            if (weaponEquals.HasValue)
            {
                t.AddCondition(AnimatorConditionMode.Equals, weaponEquals.Value, "WeaponKind");
            }
            if (weaponNotEqual.HasValue)
            {
                t.AddCondition(AnimatorConditionMode.NotEqual, weaponNotEqual.Value, "WeaponKind");
            }
            t.AddCondition(AnimatorConditionMode.Equals, comboIdx, "ComboIndex");
            if (isChargedEquals.HasValue)
            {
                t.AddCondition(isChargedEquals.Value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, "IsCharged");
            }

            var back = atkState.AddTransition(idleState);
            back.hasExitTime = true;
            back.exitTime = 0.84f;
            back.duration = 0.08f;
        }

        private static void AddAttackExits(
            AnimatorStateMachine sm,
            AnimatorState atkState,
            AnimatorState runState,
            AnimatorState idleState,
            int comboIdx,
            int weaponKind,
            float runExitTime,
            float idleExitTime)
        {
            var t = sm.AddAnyStateTransition(atkState);
            t.hasExitTime = false;
            t.duration = 0.10f;
            t.canTransitionToSelf = true;
            t.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            t.AddCondition(AnimatorConditionMode.Equals, weaponKind, "WeaponKind");
            t.AddCondition(AnimatorConditionMode.Equals, comboIdx, "ComboIndex");

            var toRun = atkState.AddTransition(runState);
            toRun.hasExitTime = true;
            toRun.exitTime = runExitTime;
            toRun.duration = 0.16f;
            toRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

            var toIdle = atkState.AddTransition(idleState);
            toIdle.hasExitTime = true;
            toIdle.exitTime = idleExitTime;
            toIdle.duration = 0.22f;
        }

        private static AnimationClip LoadFbxClip(string fbxPath, string preferredName)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            if (assets == null) return null;

            AnimationClip fallback = null;
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is AnimationClip clip && !clip.name.StartsWith("__preview__", System.StringComparison.Ordinal))
                {
                    if (fallback == null) fallback = clip;
                    if (!string.IsNullOrEmpty(preferredName) && string.Equals(clip.name, preferredName, System.StringComparison.OrdinalIgnoreCase))
                    {
                        return clip;
                    }
                }
            }
            return fallback;
        }

        private static AnimationClip CreateOrUpdateClip(string clipName, float duration, bool loop, float yOffsetPeak)
        {
            string path = $"{AnimationsDir}/{clipName}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }
            else
            {
                clip.ClearCurves();
            }

            clip.name = clipName;
            var curve = new AnimationCurve(
                new Keyframe(0f, 0.90f),
                new Keyframe(duration * 0.5f, 0.90f + yOffsetPeak),
                new Keyframe(duration, loop ? 0.90f : (yOffsetPeak < -0.2f ? 0.25f : 0.90f)));
            clip.SetCurve("Hips", typeof(Transform), "localPosition.y", curve);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            settings.stopTime = duration;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static void EnsureFolder(string parent, string folderName)
        {
            string full = parent + "/" + folderName;
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }
    }
}

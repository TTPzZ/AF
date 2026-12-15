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
            EnsureKnightMixamoAssetsConfigured();
            EnsureModularCharacterAssetsConfigured();

            // Fallback procedural clips
            var fallbackIdle = CreateOrUpdateClip("Anim_Idle", 1.2f, loop: true, yOffsetPeak: 0.02f);
            var fallbackRun = CreateOrUpdateClip("Anim_Run", 0.5f, loop: true, yOffsetPeak: 0.06f);
            var fallbackAttack = CreateOrUpdateClip("Anim_Attack", 0.35f, loop: false, yOffsetPeak: -0.04f);
            var fallbackParry = CreateOrUpdateClip("Anim_Parry", 0.4f, loop: true, yOffsetPeak: -0.03f);
            var fallbackDodge = CreateOrUpdateClip("Anim_Dodge", 0.35f, loop: false, yOffsetPeak: -0.10f);
            var fallbackDeath = CreateOrUpdateClip("Anim_Death", 0.6f, loop: false, yOffsetPeak: -0.65f);

            // Real Haon SD Humanoid AnimationClips
            var idleClip = LoadFbxClip($"{AFAssetPaths.HaonAnimRoot}/Common/StandA.FBX", "StandA@loop") ?? fallbackIdle;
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
            var parryClip = LoadFbxClip(AFAssetPaths.AnimBlockParryFbx, null)
                            ?? LoadFbxClip($"{AFAssetPaths.HaonAnimRoot}/Common/StandB.FBX", "StandB@Loop")
                            ?? fallbackParry;
            var deathClip = LoadFbxClip(AFAssetPaths.AnimDeathFbx, null) ?? fallbackDeath;
            var drinkClip = LoadFbxClip(AFAssetPaths.AnimDrinkFlaskFbx, null) ?? idleClip;
            var heavyFinisherClip = LoadFbxClip(AFAssetPaths.AnimHeavySwingFbx, null) ?? wgsA3Haon;
            var gsChargedClip = LoadFbxClip(AFAssetPaths.AnimGreatswordChargedFbx, null) ?? heavyFinisherClip;
            var bowShootClip = LoadFbxClip(AFAssetPaths.AnimBowShootFbx, null) ?? fallbackAttack;
            var cast1Clip = LoadFbxClip(AFAssetPaths.AnimCastSpellComboFbx, "CastSpell_1") ?? fallbackAttack;
            var cast2Clip = LoadFbxClip(AFAssetPaths.AnimCastSpellComboFbx, "CastSpell_2") ?? cast1Clip;
            var cast3Clip = LoadFbxClip(AFAssetPaths.AnimCastSpellComboFbx, "CastSpell_3") ?? cast1Clip;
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

            var sm = controller.layers[0].stateMachine;

            var idleState = sm.AddState("Idle", new Vector3(260, 40, 0));
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            var idleVariantState = sm.AddState("IdleVariant", new Vector3(260, -70, 0));
            idleVariantState.motion = idleVariantClip;

            var locomotionTree = new BlendTree
            {
                name = "LocomotionBlendTree",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "MoveSpeed",
                useAutomaticThresholds = false
            };
            locomotionTree.AddChild(walkClip, 2.8f);
            locomotionTree.AddChild(slowRunClip, 5.8f);
            locomotionTree.AddChild(fastRunClip, 8.7f);
            AssetDatabase.AddObjectToAsset(locomotionTree, controller);

            var runState = sm.AddState("Run", new Vector3(540, 40, 0));
            runState.motion = locomotionTree;

            var parryState = sm.AddState("Parry", new Vector3(540, 150, 0));
            parryState.motion = parryClip;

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

            // Dual Dagger / Light Attacks (combo 0, 1, 2)
            var atkLight0 = sm.AddState("AttackLight0", new Vector3(40, 360, 0));
            atkLight0.motion = wtdA1;
            var atkLight1 = sm.AddState("AttackLight1", new Vector3(260, 360, 0));
            atkLight1.motion = wtdA2;
            var atkLight2 = sm.AddState("AttackLight2", new Vector3(480, 360, 0));
            atkLight2.motion = wtdA3;

            // Greatsword Attacks (combo 0, 1, 2 + Charged)
            var atkHeavy0 = sm.AddState("AttackHeavy0", new Vector3(40, 450, 0));
            atkHeavy0.motion = wgsA1;
            var atkHeavy1 = sm.AddState("AttackHeavy1", new Vector3(260, 450, 0));
            atkHeavy1.motion = wgsA2;
            var atkHeavy2 = sm.AddState("AttackHeavy2", new Vector3(480, 450, 0));
            atkHeavy2.motion = heavyFinisherClip;

            var atkHeavyCharged = sm.AddState("AttackHeavyCharged", new Vector3(700, 450, 0));
            atkHeavyCharged.motion = gsChargedClip;
            atkHeavyCharged.speed = 2.65f;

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

            // Idle <-> IdleVariant & Idle <-> Run
            var toIdleVariant = idleState.AddTransition(idleVariantState);
            toIdleVariant.hasExitTime = false;
            toIdleVariant.duration = 0.20f;
            toIdleVariant.AddCondition(AnimatorConditionMode.If, 0f, "IdleVariant");

            var idleVariantToIdle = idleVariantState.AddTransition(idleState);
            idleVariantToIdle.hasExitTime = true;
            idleVariantToIdle.exitTime = 0.95f;
            idleVariantToIdle.duration = 0.22f;

            var idleVariantToRun = idleVariantState.AddTransition(runState);
            idleVariantToRun.hasExitTime = false;
            idleVariantToRun.duration = 0.08f;
            idleVariantToRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

            var toRun = idleState.AddTransition(runState);
            toRun.hasExitTime = false;
            toRun.duration = 0.08f;
            toRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

            var toIdle = runState.AddTransition(idleState);
            toIdle.hasExitTime = false;
            toIdle.duration = 0.10f;
            toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "MoveSpeed");

            // Attack transitions
            AddAttackTransition(sm, atkLight0, idleState, weaponEquals: 0, weaponNotEqual: null, comboIdx: 0);
            AddAttackTransition(sm, atkLight1, idleState, weaponEquals: 0, weaponNotEqual: null, comboIdx: 1);
            AddAttackTransition(sm, atkLight2, idleState, weaponEquals: 0, weaponNotEqual: null, comboIdx: 2);
            AddAttackTransition(sm, atkHeavy0, idleState, weaponEquals: 1, weaponNotEqual: null, comboIdx: 0, isChargedEquals: false);
            AddAttackTransition(sm, atkHeavy1, idleState, weaponEquals: 1, weaponNotEqual: null, comboIdx: 1, isChargedEquals: false);
            AddAttackTransition(sm, atkHeavy2, idleState, weaponEquals: 1, weaponNotEqual: null, comboIdx: 2, isChargedEquals: false);

            var anyToHeavyCharged = sm.AddAnyStateTransition(atkHeavyCharged);
            anyToHeavyCharged.hasExitTime = false;
            anyToHeavyCharged.duration = 0.04f;
            anyToHeavyCharged.canTransitionToSelf = true;
            anyToHeavyCharged.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            anyToHeavyCharged.AddCondition(AnimatorConditionMode.Equals, 1, "WeaponKind");
            anyToHeavyCharged.AddCondition(AnimatorConditionMode.If, 0f, "IsCharged");

            var heavyChargedToRun = atkHeavyCharged.AddTransition(runState);
            heavyChargedToRun.hasExitTime = true;
            heavyChargedToRun.exitTime = 0.80f;
            heavyChargedToRun.duration = 0.10f;
            heavyChargedToRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

            var heavyChargedToIdle = atkHeavyCharged.AddTransition(idleState);
            heavyChargedToIdle.hasExitTime = true;
            heavyChargedToIdle.exitTime = 0.90f;
            heavyChargedToIdle.duration = 0.10f;

            // Cast Spell transitions (WeaponKind == 2)
            AddAttackExits(sm, atkCast0, runState, idleState, comboIdx: 0, weaponKind: 2, runExitTime: 0.86f, idleExitTime: 0.94f);
            AddAttackExits(sm, atkCast1, runState, idleState, comboIdx: 1, weaponKind: 2, runExitTime: 0.86f, idleExitTime: 0.94f);
            AddAttackExits(sm, atkCast2, runState, idleState, comboIdx: 2, weaponKind: 2, runExitTime: 0.86f, idleExitTime: 0.94f);

            var cast0ToCast1 = atkCast0.AddTransition(atkCast1);
            cast0ToCast1.hasExitTime = false;
            cast0ToCast1.duration = 0.04f;
            cast0ToCast1.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            cast0ToCast1.AddCondition(AnimatorConditionMode.Equals, 2, "WeaponKind");
            cast0ToCast1.AddCondition(AnimatorConditionMode.Equals, 1, "ComboIndex");

            var cast1ToCast2 = atkCast1.AddTransition(atkCast2);
            cast1ToCast2.hasExitTime = false;
            cast1ToCast2.duration = 0.04f;
            cast1ToCast2.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            cast1ToCast2.AddCondition(AnimatorConditionMode.Equals, 2, "WeaponKind");
            cast1ToCast2.AddCondition(AnimatorConditionMode.Equals, 2, "ComboIndex");

            var cast2ToCast0 = atkCast2.AddTransition(atkCast0);
            cast2ToCast0.hasExitTime = false;
            cast2ToCast0.duration = 0.06f;
            cast2ToCast0.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            cast2ToCast0.AddCondition(AnimatorConditionMode.Equals, 2, "WeaponKind");
            cast2ToCast0.AddCondition(AnimatorConditionMode.Equals, 0, "ComboIndex");

            // Bow transitions (WeaponKind == 3)
            var anyToBow = sm.AddAnyStateTransition(atkBow);
            anyToBow.hasExitTime = false;
            anyToBow.duration = 0.03f;
            anyToBow.canTransitionToSelf = true;
            anyToBow.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            anyToBow.AddCondition(AnimatorConditionMode.Equals, 3, "WeaponKind");

            var bowToRun = atkBow.AddTransition(runState);
            bowToRun.hasExitTime = true;
            bowToRun.exitTime = 0.78f;
            bowToRun.duration = 0.08f;
            bowToRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

            var bowToIdle = atkBow.AddTransition(idleState);
            bowToIdle.hasExitTime = true;
            bowToIdle.exitTime = 0.88f;
            bowToIdle.duration = 0.08f;

            // Parry
            var anyToParry = sm.AddAnyStateTransition(parryState);
            anyToParry.hasExitTime = false;
            anyToParry.duration = 0.05f;
            anyToParry.canTransitionToSelf = false;
            anyToParry.AddCondition(AnimatorConditionMode.If, 0f, "Parry");

            var parryToIdle = parryState.AddTransition(idleState);
            parryToIdle.hasExitTime = false;
            parryToIdle.duration = 0.08f;
            parryToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "Parry");

            // Dodge (Roll forward/sideways vs Backstep)
            var anyToDodge = sm.AddAnyStateTransition(dodgeState);
            anyToDodge.hasExitTime = false;
            anyToDodge.duration = 0.02f;
            anyToDodge.canTransitionToSelf = false;
            anyToDodge.AddCondition(AnimatorConditionMode.If, 0f, "Dodge");

            var dodgeToRun = dodgeState.AddTransition(runState);
            dodgeToRun.hasExitTime = true;
            dodgeToRun.exitTime = 0.78f;
            dodgeToRun.duration = 0.08f;
            dodgeToRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

            var dodgeToIdle = dodgeState.AddTransition(idleState);
            dodgeToIdle.hasExitTime = true;
            dodgeToIdle.exitTime = 0.88f;
            dodgeToIdle.duration = 0.08f;

            var anyToDodgeBack = sm.AddAnyStateTransition(dodgeBackState);
            anyToDodgeBack.hasExitTime = false;
            anyToDodgeBack.duration = 0.03f;
            anyToDodgeBack.canTransitionToSelf = false;
            anyToDodgeBack.AddCondition(AnimatorConditionMode.If, 0f, "DodgeBack");

            var dodgeBackToRun = dodgeBackState.AddTransition(runState);
            dodgeBackToRun.hasExitTime = true;
            dodgeBackToRun.exitTime = 0.78f;
            dodgeBackToRun.duration = 0.08f;
            dodgeBackToRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

            var dodgeBackToIdle = dodgeBackState.AddTransition(idleState);
            dodgeBackToIdle.hasExitTime = true;
            dodgeBackToIdle.exitTime = 0.88f;
            dodgeBackToIdle.duration = 0.08f;

            // Drink Flask
            var anyToDrink = sm.AddAnyStateTransition(drinkState);
            anyToDrink.hasExitTime = false;
            anyToDrink.duration = 0.08f;
            anyToDrink.canTransitionToSelf = false;
            anyToDrink.AddCondition(AnimatorConditionMode.If, 0f, "IsDrinking");

            var drinkToIdle = drinkState.AddTransition(idleState);
            drinkToIdle.hasExitTime = false;
            drinkToIdle.duration = 0.10f;
            drinkToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDrinking");

            // Fishing transitions (non-retriggering state flow)
            var idleToFishCast = idleState.AddTransition(fishingCastState);
            idleToFishCast.hasExitTime = false;
            idleToFishCast.duration = 0.08f;
            idleToFishCast.AddCondition(AnimatorConditionMode.Equals, 1, "FishingMode");

            var idleToFishWait = idleState.AddTransition(fishingIdleState);
            idleToFishWait.hasExitTime = false;
            idleToFishWait.duration = 0.10f;
            idleToFishWait.AddCondition(AnimatorConditionMode.Greater, 1, "FishingMode");

            var runToFishWait = runState.AddTransition(fishingIdleState);
            runToFishWait.hasExitTime = false;
            runToFishWait.duration = 0.10f;
            runToFishWait.AddCondition(AnimatorConditionMode.Greater, 1, "FishingMode");

            var fishCastToWait = fishingCastState.AddTransition(fishingIdleState);
            fishCastToWait.hasExitTime = true;
            fishCastToWait.exitTime = 0.85f;
            fishCastToWait.duration = 0.10f;

            var fishCastCancel = fishingCastState.AddTransition(idleState);
            fishCastCancel.hasExitTime = false;
            fishCastCancel.duration = 0.08f;
            fishCastCancel.AddCondition(AnimatorConditionMode.Equals, 0, "FishingMode");

            var fishWaitToIdle = fishingIdleState.AddTransition(idleState);
            fishWaitToIdle.hasExitTime = false;
            fishWaitToIdle.duration = 0.10f;
            fishWaitToIdle.AddCondition(AnimatorConditionMode.Equals, 0, "FishingMode");

            // Life skill actions (Pick vs Mine/Chop)
            var anyToPick = sm.AddAnyStateTransition(lifePickState);
            anyToPick.hasExitTime = false;
            anyToPick.duration = 0.06f;
            anyToPick.canTransitionToSelf = true;
            anyToPick.AddCondition(AnimatorConditionMode.If, 0f, "FarmAction");
            anyToPick.AddCondition(AnimatorConditionMode.Equals, 0, "LifeActionKind");

            var pickToIdle = lifePickState.AddTransition(idleState);
            pickToIdle.hasExitTime = true;
            pickToIdle.exitTime = 0.85f;
            pickToIdle.duration = 0.08f;

            var anyToMineChop = sm.AddAnyStateTransition(lifeMineChopState);
            anyToMineChop.hasExitTime = false;
            anyToMineChop.duration = 0.06f;
            anyToMineChop.canTransitionToSelf = true;
            anyToMineChop.AddCondition(AnimatorConditionMode.If, 0f, "FarmAction");
            anyToMineChop.AddCondition(AnimatorConditionMode.Equals, 1, "LifeActionKind");

            var mineToIdle = lifeMineChopState.AddTransition(idleState);
            mineToIdle.hasExitTime = true;
            mineToIdle.exitTime = 0.85f;
            mineToIdle.duration = 0.08f;

            // Death
            var anyToDeath = sm.AddAnyStateTransition(deathState);
            anyToDeath.hasExitTime = false;
            anyToDeath.duration = 0.08f;
            anyToDeath.canTransitionToSelf = false;
            anyToDeath.AddCondition(AnimatorConditionMode.If, 0f, "IsDead");

            var deathToIdle = deathState.AddTransition(idleState);
            deathToIdle.hasExitTime = false;
            deathToIdle.duration = 0.12f;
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

            ConfigureLoopingClip(blockingPath);
            ConfigureLoopingClip(AFAssetPaths.AnimFishingIdleFbx);

            Avatar xBotAvatar = EnsureXBotTPoseAvatar();
            ConfigureSingleMixamoClip(AFAssetPaths.AnimWalkFbx, xBotAvatar, 0f, 31f, loopTime: true, lockRoot: true);
            ConfigureSingleMixamoClip(AFAssetPaths.AnimSlowRunFbx, xBotAvatar, 0f, 22f, loopTime: true, lockRoot: true);
            ConfigureSingleMixamoClip(AFAssetPaths.AnimFastRunFbx, xBotAvatar, 0f, 16f, loopTime: true, lockRoot: true);
            ConfigureSingleMixamoClip(AFAssetPaths.AnimIdleVariantFbx, xBotAvatar, 8f, 162f, loopTime: false, lockRoot: true);
            ConfigureSingleMixamoClip(AFAssetPaths.AnimDodgeBackwardFbx, xBotAvatar, 1f, 28f, loopTime: false, lockRoot: true);
            ConfigureSingleMixamoClip(AFAssetPaths.AnimGreatswordChargedFbx, xBotAvatar, 35f, 122f, loopTime: false, lockRoot: true);
            ConfigureSingleMixamoClip(AFAssetPaths.AnimBowShootFbx, xBotAvatar, 2f, 19f, loopTime: false, lockRoot: true);
            ConfigureCastSpellComboClips(AFAssetPaths.AnimCastSpellComboFbx, xBotAvatar);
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
            bool lockRoot)
        {
            if (!File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", fbxPath)))) return;
            if (AssetImporter.GetAtPath(fbxPath) is not ModelImporter imp) return;

            bool dirty = false;
            if (xBotAvatar != null && (imp.animationType != ModelImporterAnimationType.Human
                || imp.avatarSetup != ModelImporterAvatarSetup.CopyFromOther
                || imp.sourceAvatar != xBotAvatar))
            {
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                imp.sourceAvatar = xBotAvatar;
                dirty = true;
            }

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
                    || !imp.clipAnimations[0].keepOriginalOrientation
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
                    clip.keepOriginalOrientation = true;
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
            if (!File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", fbxPath)))) return;
            if (AssetImporter.GetAtPath(fbxPath) is not ModelImporter imp) return;

            bool dirty = false;
            if (xBotAvatar != null && (imp.animationType != ModelImporterAnimationType.Human
                || imp.avatarSetup != ModelImporterAvatarSetup.CopyFromOther
                || imp.sourceAvatar != xBotAvatar))
            {
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                imp.sourceAvatar = xBotAvatar;
                dirty = true;
            }

            var defaults = imp.defaultClipAnimations;
            if (defaults != null && defaults.Length > 0)
            {
                string takeName = defaults[0].takeName;
                float maxFrame = defaults[0].lastFrame;
                var specs = new (string name, float first, float last)[]
                {
                    ("CastSpell_1", 4f, Mathf.Min(31f, maxFrame)),
                    ("CastSpell_2", 32f, Mathf.Min(54f, maxFrame)),
                    ("CastSpell_3", 55f, Mathf.Min(88f, maxFrame))
                };

                bool needsClipUpdate = imp.clipAnimations == null || imp.clipAnimations.Length != specs.Length;
                if (!needsClipUpdate)
                {
                    for (int i = 0; i < specs.Length; i++)
                    {
                        var existing = imp.clipAnimations[i];
                        if (!string.Equals(existing.name, specs[i].name, System.StringComparison.Ordinal)
                            || existing.loopTime
                            || !existing.lockRootPositionXZ
                            || !existing.lockRootHeightY
                            || !existing.lockRootRotation
                            || !existing.heightFromFeet
                            || existing.keepOriginalPositionY
                            || !existing.keepOriginalOrientation
                            || Mathf.Abs(existing.firstFrame - specs[i].first) > 0.5f
                            || Mathf.Abs(existing.lastFrame - specs[i].last) > 0.5f)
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
                            lastFrame = specs[i].last,
                            loopTime = false,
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
            t.duration = 0.04f;
            t.canTransitionToSelf = true;
            t.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            t.AddCondition(AnimatorConditionMode.Equals, weaponKind, "WeaponKind");
            t.AddCondition(AnimatorConditionMode.Equals, comboIdx, "ComboIndex");

            var toRun = atkState.AddTransition(runState);
            toRun.hasExitTime = true;
            toRun.exitTime = runExitTime;
            toRun.duration = 0.08f;
            toRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

            var toIdle = atkState.AddTransition(idleState);
            toIdle.hasExitTime = true;
            toIdle.exitTime = idleExitTime;
            toIdle.duration = 0.08f;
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

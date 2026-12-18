using System.Collections.Generic;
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

            // Hybrid Best-of-3-Packs:
            // - Kevin Iglesias: Walk/Run/Sprint/Strafe, 1H Combat Idle, Bow, Mage, Mirrored Parry (AttackShield01)
            // - DoubleL: LightSword combo (Attack_A_1..3 + Recover) & Heavy 1H GreatSword combo (Attack_B_1..3 + Enemy_Attack_1 + Recover)
            // - KayKit Rig_Medium: Horizontal Weapon Guard Hold (Melee_2H_Idle without 2H IK), Block Impact (Melee_Block_Hit), Reactions/Death/Flask/Fishing/Tools
            // - Original Mixamo: Roll Dodge & Backstep
            var fallbackStand = LoadFbxClip($"{AFAssetPaths.HaonAnimRoot}/Common/StandA.FBX", "StandA@loop") ?? fallbackIdle;
            var idleClip = LoadFbxClip(AFAssetPaths.KevinCombatIdle1HFbx, null)
                           ?? LoadFbxClip(AFAssetPaths.DoubleLOneHandIdleFbx, null)
                           ?? LoadKayKitClip(AFAssetPaths.KayKitGeneralFbx, "Idle_A")
                           ?? fallbackStand;
            var locoIdleClip = LoadFbxClip(AFAssetPaths.KevinIdle01Fbx, null) ?? idleClip;
            var runClip = LoadFbxClip($"{AFAssetPaths.HaonAnimRoot}/Common/RunA_Front.FBX", "RunA_front@loop") ?? fallbackRun;

            var walkClip = LoadKayKitClip(AFAssetPaths.KayKitMovementBasicFbx, "Walking_A")
                           ?? LoadFbxClip(AFAssetPaths.HaonWtdWalkFrontFbx, "WTD_Walk_Front@Loop")
                           ?? LoadFbxClip(AFAssetPaths.KevinWalkForwardFbx, null)
                           ?? runClip;
            var slowRunClip = LoadKayKitClip(AFAssetPaths.KayKitMovementBasicFbx, "Running_A")
                              ?? LoadFbxClip(AFAssetPaths.HaonWtdRunFrontFbx, "WTD_Run_Front@Loop")
                              ?? LoadFbxClip(AFAssetPaths.KevinRunForwardFbx, null)
                              ?? runClip;
            var fastRunClip = LoadKayKitClip(AFAssetPaths.KayKitMovementBasicFbx, "Running_B")
                              ?? LoadFbxClip(AFAssetPaths.HaonWtdRunFrontFbx, "WTD_Run_Front@Loop")
                              ?? LoadFbxClip(AFAssetPaths.KevinSprintForwardFbx, null)
                              ?? slowRunClip;
            var runBackClip = LoadFbxClip(AFAssetPaths.KevinRunBackwardFbx, null)
                              ?? LoadKayKitClip(AFAssetPaths.KayKitMovementAdvancedFbx, "Walking_Backwards")
                              ?? slowRunClip;
            var strafeLeftClip = LoadFbxClip(AFAssetPaths.KevinStrafeLeftFbx, null)
                                 ?? LoadKayKitClip(AFAssetPaths.KayKitMovementAdvancedFbx, "Running_Strafe_Left")
                                 ?? slowRunClip;
            var strafeRightClip = LoadFbxClip(AFAssetPaths.KevinStrafeRightFbx, null)
                                  ?? LoadKayKitClip(AFAssetPaths.KayKitMovementAdvancedFbx, "Running_Strafe_Right")
                                  ?? slowRunClip;
            var strafeFwdLeftClip = LoadFbxClip(AFAssetPaths.KevinStrafeForwardLeftFbx, null) ?? strafeLeftClip;
            var strafeFwdRightClip = LoadFbxClip(AFAssetPaths.KevinStrafeForwardRightFbx, null) ?? strafeRightClip;
            var strafeBackLeftClip = LoadFbxClip(AFAssetPaths.KevinStrafeBackwardLeftFbx, null) ?? runBackClip;
            var strafeBackRightClip = LoadFbxClip(AFAssetPaths.KevinStrafeBackwardRightFbx, null) ?? runBackClip;

            var idleVariantClip = LoadFbxClip(AFAssetPaths.KevinIdle02Fbx, null)
                                  ?? LoadKayKitClip(AFAssetPaths.KayKitGeneralFbx, "Idle_B")
                                  ?? idleClip;
            var dodgeClip = LoadFbxClip(AFAssetPaths.KnightSkinAndDodgeFbx, null)
                            ?? LoadKayKitClip(AFAssetPaths.KayKitMovementAdvancedFbx, "Dodge_Forward")
                            ?? fallbackDodge;
            var dodgeBackClip = LoadFbxClip(AFAssetPaths.AnimDodgeBackwardFbx, null)
                                ?? LoadKayKitClip(AFAssetPaths.KayKitMovementAdvancedFbx, "Dodge_Backward")
                                ?? fallbackDodge;
            var dodgeLeftClip = dodgeClip;
            var dodgeRightClip = dodgeClip;

            var wtdA1 = LoadFbxClip($"{AFAssetPaths.HaonAnimRoot}/WeaponMaster Twin dagger(WTD)/WTD_AttackA np.FBX", "WTD_AttackA1 np") ?? fallbackAttack;
            var wgsA1 = LoadFbxClip($"{AFAssetPaths.HaonAnimRoot}/WeaponMaster Greatsword(WGS)/WGS_AttackA_set.FBX", "WGS_attackA1") ?? fallbackAttack;

            // Ensure procedural chibi clips remain valid assets on disk; wire user-requested Parry & Guard clips.
            var fallbackChibiGuard1H = EnsureChibiGuardClip(AFAssetPaths.AnimChibiGuard1HClip, "Anim_ChibiGuard_1H", 0.8f, loop: true, isTwoHanded: false, isImpact: false);
            var fallbackChibiImpact1H = EnsureChibiGuardClip(AFAssetPaths.AnimChibiBlockImpact1HClip, "Anim_ChibiBlockImpact_1H", 0.34f, loop: false, isTwoHanded: false, isImpact: true);
            EnsureChibiGuardClip(AFAssetPaths.AnimChibiGuard2HClip, "Anim_ChibiGuard_2H", 0.8f, loop: true, isTwoHanded: true, isImpact: false);
            EnsureChibiGuardClip(AFAssetPaths.AnimChibiBlockImpact2HClip, "Anim_ChibiBlockImpact_2H", 0.38f, loop: false, isTwoHanded: true, isImpact: true);

            var parryActionClip = LoadFbxClip(AFAssetPaths.KevinAttackShield01Fbx, null) ?? fallbackParry;
            var shieldGuardHoldClip = LoadKayKitClip(AFAssetPaths.KayKitCombatMeleeFbx, "Melee_Blocking")
                                      ?? LoadFbxClip(AFAssetPaths.DoubleLOneHandBlockIdleFbx, null)
                                      ?? fallbackParry;
            var shieldBlockImpactClip = LoadKayKitClip(AFAssetPaths.KayKitCombatMeleeFbx, "Melee_Block_Hit")
                                        ?? LoadFbxClip(AFAssetPaths.DoubleLOneHandBlockHitFbx, null)
                                        ?? fallbackParry;
            var lightGuardHoldClip = shieldGuardHoldClip;
            var lightBlockImpactClip = shieldBlockImpactClip;
            var gsGuardHoldClip = shieldGuardHoldClip;
            var gsBlockImpactClip = shieldBlockImpactClip;
            var fingerGripClip = EnsureChibiFingerGripClip();

            var deathClip = LoadKayKitClip(AFAssetPaths.KayKitGeneralFbx, "Death_A")
                            ?? LoadFbxClip(AFAssetPaths.KevinDeath01Fbx, null)
                            ?? fallbackDeath;
            var drinkClip = LoadUal2Clip("Consume")
                            ?? LoadKayKitClip(AFAssetPaths.KayKitGeneralFbx, "Use_Item")
                            ?? LoadFbxClip(AFAssetPaths.AnimDrinkFlaskFbx, null)
                            ?? idleClip;
            var heavyFinisherClip = LoadFbxClip(AFAssetPaths.AnimHeavySwingFbx, null) ?? wgsA1;
            var gsChargedClip = LoadUal2Clip("Sword_Dash")
                                ?? LoadFbxClip(AFAssetPaths.DoubleLHeavyChargedFbx, null)
                                ?? LoadFbxClip(AFAssetPaths.KevinAttack2HFbx, "Kevin_Attack2H_Charged")
                                ?? heavyFinisherClip;
            EnsureGreatswordChargeClips(idleClip, gsChargedClip, out var gsChargeWindupClip, out var gsChargeHoldClip);
            var hitFlinchClip = LoadKayKitClip(AFAssetPaths.KayKitGeneralFbx, "Hit_A")
                                ?? LoadFbxClip(AFAssetPaths.KevinCombatDamage01Fbx, null)
                                ?? fallbackParry;
            var mageIdleClip = LoadFbxClip(AFAssetPaths.KevinCastingIdleFbx, null)
                               ?? LoadKayKitClip(AFAssetPaths.KayKitCombatMeleeFbx, "Melee_Unarmed_Idle")
                               ?? idleClip;
            var bowIdleClip = LoadFbxClip(AFAssetPaths.KevinBowIdleFbx, null)
                              ?? LoadKayKitClip(AFAssetPaths.KayKitCombatRangedFbx, "Ranged_Bow_Idle")
                              ?? idleClip;
            var bowLoadClip = LoadFbxClip(AFAssetPaths.RokokoHawkeyeArcheryFbx, "Rokoko_Hawkeye_DrawLoad")
                              ?? LoadFbxClip(AFAssetPaths.KevinBowLoadFbx, null)
                              ?? LoadKayKitClip(AFAssetPaths.KayKitCombatRangedFbx, "Ranged_Bow_Draw")
                              ?? fallbackAttack;
            var bowHoldClip = LoadFbxClip(AFAssetPaths.RokokoHawkeyeArcheryFbx, "Rokoko_Hawkeye_DrawHold")
                              ?? LoadFbxClip(AFAssetPaths.KevinBowHoldFbx, null)
                              ?? LoadKayKitClip(AFAssetPaths.KayKitCombatRangedFbx, "Ranged_Bow_Aiming_Idle")
                              ?? bowIdleClip;
            var bowShootClip = LoadFbxClip(AFAssetPaths.RokokoHawkeyeArcheryFbx, "Rokoko_Hawkeye_Shoot")
                               ?? LoadFbxClip(AFAssetPaths.KevinBowReleaseFbx, null)
                               ?? LoadKayKitClip(AFAssetPaths.KayKitCombatRangedFbx, "Ranged_Bow_Release")
                               ?? fallbackAttack;
            var bowRunHoldClip = LoadKayKitClip(AFAssetPaths.KayKitMovementAdvancedFbx, "Running_HoldingBow") ?? bowIdleClip;
            var cast1Clip = LoadFbxClip(AFAssetPaths.RokokoWandSpellsFbx, "Rokoko_Cast1_Wand")
                            ?? LoadFbxClip(AFAssetPaths.KevinMagicDirect1HRFbx, null)
                            ?? LoadKayKitClip(AFAssetPaths.KayKitCombatRangedFbx, "Ranged_Magic_Shoot")
                            ?? fallbackAttack;
            var cast2Clip = LoadFbxClip(AFAssetPaths.RokokoFireballsFbx, "Rokoko_Cast2_Fireball")
                            ?? LoadFbxClip(AFAssetPaths.KevinMagicDirect1HLFbx, null)
                            ?? LoadKayKitClip(AFAssetPaths.KayKitCombatRangedFbx, "Ranged_Magic_Spellcasting")
                            ?? cast1Clip;
            var cast3Clip = LoadFbxClip(AFAssetPaths.RokokoGiantEnergyBlastFbx, "Rokoko_Cast3_EnergyBlast")
                            ?? LoadFbxClip(AFAssetPaths.KevinMagicDirect2HFbx, null)
                            ?? LoadKayKitClip(AFAssetPaths.KayKitCombatRangedFbx, "Ranged_Magic_Raise")
                            ?? cast1Clip;
            var sword1Clip = LoadUal2Clip("Sword_Regular_A")
                             ?? LoadFbxClip(AFAssetPaths.DoubleLOneHandAttack1Fbx, "DoubleL_LightSlash_1")
                             ?? LoadKayKitClip(AFAssetPaths.KayKitCombatMeleeFbx, "Melee_1H_Attack_Slice_Diagonal")
                             ?? wtdA1;
            var sword2Clip = LoadUal2Clip("Sword_Regular_B")
                             ?? LoadFbxClip(AFAssetPaths.DoubleLOneHandAttack2Fbx, "DoubleL_LightSlash_2")
                             ?? LoadKayKitClip(AFAssetPaths.KayKitCombatMeleeFbx, "Melee_1H_Attack_Slice_Horizontal")
                             ?? sword1Clip;
            var sword3Clip = LoadUal2Clip("Sword_Regular_C")
                             ?? LoadFbxClip(AFAssetPaths.DoubleLOneHandAttack3Fbx, "DoubleL_LightSlash_3")
                             ?? LoadKayKitClip(AFAssetPaths.KayKitCombatMeleeFbx, "Melee_1H_Attack_Chop")
                             ?? sword1Clip;
            var swordRecoverClip = LoadUal2Clip("Sword_Regular_A_Rec")
                                   ?? LoadFbxClip(AFAssetPaths.DoubleLOneHandAttack1Fbx, "DoubleL_LightRecover")
                                   ?? idleClip;
            var swordRecoverBClip = LoadUal2Clip("Sword_Regular_B_Rec") ?? swordRecoverClip;
            var gsIdleClip = idleClip;
            var weaponHold2HClip = LoadFbxClip(AFAssetPaths.HaonWgsRunFrontFbx, "WGS_Run_Front@Loop") ?? gsIdleClip;
            var gs1Clip = LoadUal2Clip("UAL2_HeavySlash_1")
                          ?? LoadFbxClip(AFAssetPaths.DoubleLHeavyAttack1Fbx, "DoubleL_HeavySlash_1")
                          ?? wgsA1;
            var gs2Clip = LoadUal2Clip("UAL2_HeavySlash_2")
                          ?? LoadFbxClip(AFAssetPaths.DoubleLHeavyAttack2Fbx, "DoubleL_HeavySlash_2")
                          ?? gs1Clip;
            var gs3Clip = LoadUal2Clip("UAL2_HeavySlash_3")
                          ?? LoadFbxClip(AFAssetPaths.DoubleLHeavyAttack3Fbx, "DoubleL_HeavySlash_3")
                          ?? gs1Clip;
            var gsRecoverClip = LoadUal2Clip("UAL2_HeavyRecover")
                                ?? LoadFbxClip(AFAssetPaths.DoubleLHeavyAttack1Fbx, "DoubleL_HeavyRecover")
                                ?? gsIdleClip;
            var fallingDownClip = LoadFbxClip(AFAssetPaths.AnimFallingDownFbx, null) ?? deathClip;
            var gettingUpClip = LoadFbxClip(AFAssetPaths.AnimGettingUpFbx, null) ?? idleClip;
            var stunnedClip = LoadUal2Clip("Idle_Shield_Break")
                              ?? LoadKayKitClip(AFAssetPaths.KayKitGeneralFbx, "Hit_B")
                              ?? LoadFbxClip(AFAssetPaths.DoubleLHitStaggerFbx, null)
                              ?? EnsureGuardBreakStunClip();
            var fishingCastClip = LoadKayKitClip(AFAssetPaths.KayKitToolsFbx, "Fishing_Cast")
                                  ?? LoadFbxClip(AFAssetPaths.AnimFishingCastFbx, null)
                                  ?? wtdA1;
            var fishingIdleClip = LoadKayKitClip(AFAssetPaths.KayKitToolsFbx, "Fishing_Idle")
                                  ?? LoadFbxClip(AFAssetPaths.AnimFishingIdleFbx, null)
                                  ?? idleClip;
            var fishingReelClip = LoadKayKitClip(AFAssetPaths.KayKitToolsFbx, "Fishing_Reeling") ?? fishingIdleClip;
            var fishingCatchClip = LoadKayKitClip(AFAssetPaths.KayKitToolsFbx, "Fishing_Catch") ?? fishingCastClip;
            var lifePickClip = LoadKayKitClip(AFAssetPaths.KayKitGeneralFbx, "PickUp")
                               ?? LoadFbxClip(AFAssetPaths.AnimPickHarvestFbx, null)
                               ?? wtdA1;
            var lifeFarmPlantClip = LoadUal2Clip("Farm_PlantSeed") ?? lifePickClip;
            var lifeFarmWaterClip = LoadUal2Clip("Farm_Watering") ?? lifePickClip;
            var lifeFarmHarvestClip = LoadUal2Clip("Farm_Harvest") ?? lifePickClip;
            var lifeMineChopClip = LoadUal2Clip("TreeChopping_Loop")
                                   ?? LoadKayKitClip(AFAssetPaths.KayKitToolsFbx, "Chopping")
                                   ?? LoadFbxClip(AFAssetPaths.AnimMineChopFbx, null)
                                   ?? heavyFinisherClip;
            var lifeMinePickaxeClip = LoadKayKitClip(AFAssetPaths.KayKitToolsFbx, "Pickaxing") ?? lifeMineChopClip;
            var lifeChestOpenClip = LoadUal2Clip("Chest_Open") ?? lifePickClip;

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
            controller.AddParameter("IsDrawingBow", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsLockedOn", AnimatorControllerParameterType.Bool);
            controller.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            controller.AddParameter("MoveY", AnimatorControllerParameterType.Float);
            controller.AddParameter(new AnimatorControllerParameter
            {
                name = "LocomotionSpeedMult",
                type = AnimatorControllerParameterType.Float,
                defaultFloat = 1f
            });
            controller.AddParameter("IsAttacking", AnimatorControllerParameterType.Bool);
            controller.AddParameter("HitFlinch", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("DodgeLeft", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("DodgeRight", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("IsCharging", AnimatorControllerParameterType.Bool);
            controller.AddParameter("ChargeProgress", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsChargeReady", AnimatorControllerParameterType.Bool);

            var armsHoldMask = CreateOrUpdateHumanoidMask($"{AnimationsDir}/ArmsHoldMask.mask", includeBody: false, includeHead: false, includeArms: true);
            var upperBodyMask = CreateOrUpdateHumanoidMask($"{AnimationsDir}/UpperBodyMask.mask", includeBody: true, includeHead: true, includeArms: true);
            var handsGripMask = CreateOrUpdateFingerMask($"{AnimationsDir}/HandsGripMask.mask");

            controller.AddLayer("ArmsHold");
            controller.AddLayer("UpperBody");
            controller.AddLayer("HandsGrip");
            var allLayers = controller.layers;
            allLayers[1].defaultWeight = 1f;
            allLayers[1].avatarMask = armsHoldMask;
            allLayers[1].blendingMode = AnimatorLayerBlendingMode.Override;
            allLayers[1].iKPass = false;

            allLayers[2].defaultWeight = 1f;
            allLayers[2].avatarMask = upperBodyMask;
            allLayers[2].blendingMode = AnimatorLayerBlendingMode.Override;
            allLayers[2].iKPass = true;

            allLayers[3].defaultWeight = 1f;
            allLayers[3].avatarMask = handsGripMask;
            allLayers[3].blendingMode = AnimatorLayerBlendingMode.Override;
            allLayers[3].iKPass = false;
            controller.layers = allLayers;

            var sm = controller.layers[0].stateMachine;

            var idleState = sm.AddState("Idle", new Vector3(260, 40, 0));
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            var idleGreatSwordState = sm.AddState("IdleGreatSword", new Vector3(260, 120, 0));
            idleGreatSwordState.motion = gsIdleClip;

            var idleMageState = sm.AddState("IdleMage", new Vector3(40, 40, 0));
            idleMageState.motion = mageIdleClip;

            var idleBowState = sm.AddState("IdleBow", new Vector3(40, 120, 0));
            idleBowState.motion = bowIdleClip;

            var idleVariantState = sm.AddState("IdleVariant", new Vector3(260, -70, 0));
            idleVariantState.motion = idleVariantClip;

            var locomotionTree = new BlendTree
            {
                name = "LocomotionBlendTree",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "MoveSpeed",
                useAutomaticThresholds = false
            };
            locomotionTree.AddChild(locoIdleClip, 0.0f);
            locomotionTree.AddChild(walkClip, 2.2f);
            locomotionTree.AddChild(slowRunClip, 5.2f);
            locomotionTree.AddChild(fastRunClip, 7.6f);
            AssetDatabase.AddObjectToAsset(locomotionTree, controller);

            var runState = sm.AddState("Run", new Vector3(540, 40, 0));
            runState.motion = locomotionTree;
            runState.speedParameterActive = true;
            runState.speedParameter = "LocomotionSpeedMult";

            var strafeTree = new BlendTree
            {
                name = "StrafeRunBlendTree",
                blendType = BlendTreeType.FreeformDirectional2D,
                blendParameter = "MoveX",
                blendParameterY = "MoveY",
                useAutomaticThresholds = false
            };
            strafeTree.AddChild(locoIdleClip, new Vector2(0f, 0f));
            strafeTree.AddChild(slowRunClip, new Vector2(0f, 1f));
            strafeTree.AddChild(runBackClip, new Vector2(0f, -1f));
            strafeTree.AddChild(strafeLeftClip, new Vector2(-1f, 0f));
            strafeTree.AddChild(strafeRightClip, new Vector2(1f, 0f));
            strafeTree.AddChild(strafeFwdLeftClip, new Vector2(-0.707f, 0.707f));
            strafeTree.AddChild(strafeFwdRightClip, new Vector2(0.707f, 0.707f));
            strafeTree.AddChild(strafeBackLeftClip, new Vector2(-0.707f, -0.707f));
            strafeTree.AddChild(strafeBackRightClip, new Vector2(0.707f, -0.707f));
            AssetDatabase.AddObjectToAsset(strafeTree, controller);

            var strafeRunState = sm.AddState("StrafeRun", new Vector3(540, -50, 0));
            strafeRunState.motion = strafeTree;
            strafeRunState.speedParameterActive = true;
            strafeRunState.speedParameter = "LocomotionSpeedMult";

            var dodgeState = sm.AddState("Dodge", new Vector3(260, 260, 0));
            dodgeState.motion = dodgeClip;
            dodgeState.speed = 2.85f;

            var dodgeBackState = sm.AddState("DodgeBack", new Vector3(40, 260, 0));
            dodgeBackState.motion = dodgeBackClip;
            dodgeBackState.speed = 2.20f;

            var dodgeLeftState = sm.AddState("DodgeLeft", new Vector3(260, 310, 0));
            dodgeLeftState.motion = dodgeLeftClip;
            dodgeLeftState.speed = 2.85f;

            var dodgeRightState = sm.AddState("DodgeRight", new Vector3(40, 310, 0));
            dodgeRightState.motion = dodgeRightClip;
            dodgeRightState.speed = 2.85f;

            var deathState = sm.AddState("Death", new Vector3(540, 260, 0));
            deathState.motion = deathClip;

            var drinkState = sm.AddState("Drink", new Vector3(800, 150, 0));
            drinkState.motion = drinkClip;
            drinkState.speed = 1.45f;

            var fishingCastState = sm.AddState("FishingCast", new Vector3(800, 40, 0));
            fishingCastState.motion = fishingCastClip;
            fishingCastState.speed = 1.55f;

            var fishingIdleState = sm.AddState("FishingIdle", new Vector3(800, -50, 0));
            fishingIdleState.motion = fishingIdleClip;

            var fishingReelState = sm.AddState("FishingReel", new Vector3(1020, -50, 0));
            fishingReelState.motion = fishingReelClip;

            var fishingCatchState = sm.AddState("FishingCatch", new Vector3(1020, 40, 0));
            fishingCatchState.motion = fishingCatchClip;
            fishingCatchState.speed = 1.60f;

            var lifeFarmPlantState = sm.AddState("LifeFarmPlant", new Vector3(800, 210, 0));
            lifeFarmPlantState.motion = lifeFarmPlantClip;
            lifeFarmPlantState.speed = 1.25f;

            var lifeFarmWaterState = sm.AddState("LifeFarmWater", new Vector3(1020, 210, 0));
            lifeFarmWaterState.motion = lifeFarmWaterClip;
            lifeFarmWaterState.speed = 1.35f;

            var lifeFarmHarvestState = sm.AddState("LifeFarmHarvest", new Vector3(800, 280, 0));
            lifeFarmHarvestState.motion = lifeFarmHarvestClip;
            lifeFarmHarvestState.speed = 1.25f;

            var lifeMineChopState = sm.AddState("LifeMineChop", new Vector3(800, 350, 0));
            lifeMineChopState.motion = lifeMineChopClip;
            lifeMineChopState.speed = 1.05f;

            var lifeMinePickaxeState = sm.AddState("LifeMinePickaxe", new Vector3(1020, 350, 0));
            lifeMinePickaxeState.motion = lifeMinePickaxeClip;
            lifeMinePickaxeState.speed = 1.65f;

            var lifeChestOpenState = sm.AddState("LifeChestOpen", new Vector3(1020, 280, 0));
            lifeChestOpenState.motion = lifeChestOpenClip;
            lifeChestOpenState.speed = 1.20f;

            var lifePickState = sm.AddState("LifePick", new Vector3(1240, 260, 0));
            lifePickState.motion = lifePickClip;
            lifePickState.speed = 1.25f;

            // One-Hand Sword / Light Attacks (UAL2 Sword_Regular_A/B/C + A_Rec/B_Rec)
            var atkLight0 = sm.AddState("AttackLight0", new Vector3(40, 360, 0));
            atkLight0.motion = sword1Clip;
            atkLight0.speed = 1.15f;
            var atkLight1 = sm.AddState("AttackLight1", new Vector3(260, 360, 0));
            atkLight1.motion = sword2Clip;
            atkLight1.speed = 1.15f;
            var atkLight2 = sm.AddState("AttackLight2", new Vector3(480, 360, 0));
            atkLight2.motion = sword3Clip;
            atkLight2.speed = 1.30f;
            var atkLightRecover = sm.AddState("AttackLightRecover", new Vector3(700, 360, 0));
            atkLightRecover.motion = swordRecoverClip;
            atkLightRecover.speed = 0.85f;
            var atkLightRecoverB = sm.AddState("AttackLightRecoverB", new Vector3(920, 360, 0));
            atkLightRecoverB.motion = swordRecoverBClip;
            atkLightRecoverB.speed = 0.85f;

            // Greatsword 1H Heavy Attacks (UAL2 Sword_Heavy_Combo contiguous slices + Sword_Dash Charged)
            var atkHeavy0 = sm.AddState("AttackHeavy0", new Vector3(40, 450, 0));
            atkHeavy0.motion = gs1Clip;
            atkHeavy0.speed = 1.10f;
            atkHeavy0.mirror = false;
            var atkHeavy1 = sm.AddState("AttackHeavy1", new Vector3(260, 450, 0));
            atkHeavy1.motion = gs2Clip;
            atkHeavy1.speed = 1.30f;
            atkHeavy1.mirror = false;
            var atkHeavy2 = sm.AddState("AttackHeavy2", new Vector3(480, 450, 0));
            atkHeavy2.motion = gs3Clip;
            atkHeavy2.speed = 1.12f;
            atkHeavy2.mirror = false;
            var atkHeavyRecover = sm.AddState("AttackHeavyRecover", new Vector3(700, 450, 0));
            atkHeavyRecover.motion = gsRecoverClip;
            atkHeavyRecover.speed = 0.85f;

            var atkHeavyCharged = sm.AddState("AttackHeavyCharged", new Vector3(920, 450, 0));
            atkHeavyCharged.motion = gsChargedClip;
            atkHeavyCharged.speed = 1.35f;

            // Standing full-body Bow draw/shoot states on Base Layer (Rokoko Hawkeye Archery)
            var baseBowLoadState = sm.AddState("BowLoad", new Vector3(40, 620, 0));
            baseBowLoadState.motion = bowLoadClip;
            baseBowLoadState.speed = 2.40f;
            var baseBowHoldState = sm.AddState("BowHold", new Vector3(260, 620, 0));
            baseBowHoldState.motion = bowHoldClip;
            baseBowHoldState.speed = 0.35f;
            var atkBowState = sm.AddState("AttackBow", new Vector3(480, 620, 0));
            atkBowState.motion = bowShootClip;
            atkBowState.speed = 2.20f;

            // Guard Break Stun & Knockdown (FallingDown -> GettingUp) on Base Layer;
            // Guard/Parry/BowDraw/HitFlinch live on UpperBody Layer so legs keep stepping naturally.
            var stunnedState = sm.AddState("Stunned", new Vector3(700, 640, 0));
            stunnedState.motion = stunnedClip;
            stunnedState.speed = 1.10f;
            var fallingDownState = sm.AddState("FallingDown", new Vector3(40, 720, 0));
            fallingDownState.motion = fallingDownClip;
            fallingDownState.speed = 1.38f;
            var gettingUpState = sm.AddState("GettingUp", new Vector3(260, 720, 0));
            gettingUpState.motion = gettingUpClip;

            // Cast Spell Combo (WeaponKind == 2: Rokoko 3-hit spellcasting combo)
            var atkCast0 = sm.AddState("AttackCast0", new Vector3(40, 540, 0));
            atkCast0.motion = cast1Clip;
            atkCast0.speed = 1.85f;
            var atkCast1 = sm.AddState("AttackCast1", new Vector3(260, 540, 0));
            atkCast1.motion = cast2Clip;
            atkCast1.speed = 1.85f;
            var atkCast2 = sm.AddState("AttackCast2", new Vector3(480, 540, 0));
            atkCast2.motion = cast3Clip;
            atkCast2.speed = 2.15f;

            // Idle <-> IdleGreatSword <-> IdleMage <-> IdleBow & Idle <-> Run / StrafeRun
            var weaponIdles = new (AnimatorState state, int kind)[]
            {
                (idleState, 0),
                (idleGreatSwordState, 1),
                (idleMageState, 2),
                (idleBowState, 3)
            };
            foreach (var src in weaponIdles)
            {
                foreach (var dst in weaponIdles)
                {
                    if (src.kind == dst.kind) continue;
                    var sw = src.state.AddTransition(dst.state);
                    sw.hasExitTime = false;
                    sw.duration = 0.22f;
                    sw.AddCondition(AnimatorConditionMode.Equals, dst.kind, "WeaponKind");
                }
                AddMoveTransitions(src.state, runState, strafeRunState, hasExitTime: false, exitTime: 0f, duration: 0.18f);
            }

            var toIdleVariant = idleState.AddTransition(idleVariantState);
            toIdleVariant.hasExitTime = false;
            toIdleVariant.duration = 0.26f;
            toIdleVariant.AddCondition(AnimatorConditionMode.If, 0f, "IdleVariant");
            toIdleVariant.AddCondition(AnimatorConditionMode.Equals, 0, "WeaponKind");

            var idleVariantToIdle = idleVariantState.AddTransition(idleState);
            idleVariantToIdle.hasExitTime = true;
            idleVariantToIdle.exitTime = 0.95f;
            idleVariantToIdle.duration = 0.28f;

            AddMoveTransitions(idleVariantState, runState, strafeRunState, hasExitTime: false, exitTime: 0f, duration: 0.16f);

            var runToStrafe = runState.AddTransition(strafeRunState);
            runToStrafe.hasExitTime = false;
            runToStrafe.duration = 0.14f;
            runToStrafe.AddCondition(AnimatorConditionMode.If, 0f, "IsLockedOn");

            var strafeToRun = strafeRunState.AddTransition(runState);
            strafeToRun.hasExitTime = false;
            strafeToRun.duration = 0.14f;
            strafeToRun.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsLockedOn");

            AddReturnToIdleTransitions(runState, idleState, idleGreatSwordState, idleMageState, idleBowState, hasExitTime: false, exitTime: 0f, duration: 0.22f, AnimatorConditionMode.Less, 0.1f, "MoveSpeed");
            AddReturnToIdleTransitions(strafeRunState, idleState, idleGreatSwordState, idleMageState, idleBowState, hasExitTime: false, exitTime: 0f, duration: 0.22f, AnimatorConditionMode.Less, 0.1f, "MoveSpeed");

            // Attack transitions
            ConfigureSwordComboTransitions(
                sm, atkLight0, atkLight1, atkLight2, atkLightRecover, runState, strafeRunState, idleState, idleGreatSwordState, idleMageState, idleBowState,
                weaponKind: 0, filterNotCharged: false, recoverExitTime0: 0.88f, recoverExitTime1: 0.88f, recoverExitTime2: 0.94f,
                atkRecover1: atkLightRecoverB, atk2HasBuiltInRecover: true);
            ConfigureSwordComboTransitions(
                sm, atkHeavy0, atkHeavy1, atkHeavy2, atkHeavyRecover, runState, strafeRunState, idleState, idleGreatSwordState, idleMageState, idleBowState,
                weaponKind: 1, filterNotCharged: true, recoverExitTime0: 0.86f, recoverExitTime1: 0.86f, recoverExitTime2: 0.92f);

            var anyToHeavyCharged = sm.AddAnyStateTransition(atkHeavyCharged);
            anyToHeavyCharged.hasExitTime = false;
            anyToHeavyCharged.duration = 0.10f;
            anyToHeavyCharged.canTransitionToSelf = true;
            anyToHeavyCharged.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            anyToHeavyCharged.AddCondition(AnimatorConditionMode.Equals, 1, "WeaponKind");
            anyToHeavyCharged.AddCondition(AnimatorConditionMode.If, 0f, "IsCharged");

            AddMoveTransitions(atkHeavyCharged, runState, strafeRunState, hasExitTime: false, exitTime: 0f, duration: 0.12f, AnimatorConditionMode.IfNot, 0f, "IsAttacking");

            var heavyChargedToIdle = atkHeavyCharged.AddTransition(idleGreatSwordState);
            heavyChargedToIdle.hasExitTime = true;
            heavyChargedToIdle.exitTime = 0.90f;
            heavyChargedToIdle.duration = 0.22f;

            // Cast Spell transitions (WeaponKind == 2)
            AddAttackExits(sm, atkCast0, runState, strafeRunState, idleMageState, comboIdx: 0, weaponKind: 2, runExitTime: 0.86f, idleExitTime: 0.94f);
            AddAttackExits(sm, atkCast1, runState, strafeRunState, idleMageState, comboIdx: 1, weaponKind: 2, runExitTime: 0.86f, idleExitTime: 0.94f);
            AddAttackExits(sm, atkCast2, runState, strafeRunState, idleMageState, comboIdx: 2, weaponKind: 2, runExitTime: 0.86f, idleExitTime: 0.94f);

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

            // Standing Full-Body Bow Draw & Shoot (WeaponKind == 3, MoveSpeed < 0.1f)
            foreach (var bowSrcIdle in new[] { idleBowState, idleState })
            {
                var toBaseBowLoad = bowSrcIdle.AddTransition(baseBowLoadState);
                toBaseBowLoad.hasExitTime = false;
                toBaseBowLoad.duration = 0.10f;
                toBaseBowLoad.AddCondition(AnimatorConditionMode.If, 0f, "IsDrawingBow");
                toBaseBowLoad.AddCondition(AnimatorConditionMode.Equals, 3, "WeaponKind");
                toBaseBowLoad.AddCondition(AnimatorConditionMode.Less, 0.1f, "MoveSpeed");
            }

            var baseBowLoadToHold = baseBowLoadState.AddTransition(baseBowHoldState);
            baseBowLoadToHold.hasExitTime = true;
            baseBowLoadToHold.exitTime = 0.88f;
            baseBowLoadToHold.duration = 0.08f;
            baseBowLoadToHold.AddCondition(AnimatorConditionMode.If, 0f, "IsDrawingBow");

            foreach (var baseDrawState in new[] { baseBowLoadState, baseBowHoldState })
            {
                var baseDrawToShoot = baseDrawState.AddTransition(atkBowState);
                baseDrawToShoot.hasExitTime = false;
                baseDrawToShoot.duration = 0.03f;
                baseDrawToShoot.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
                baseDrawToShoot.AddCondition(AnimatorConditionMode.Equals, 3, "WeaponKind");

                AddMoveTransitions(baseDrawState, runState, strafeRunState, hasExitTime: false, exitTime: 0f, duration: 0.14f);

                var cancelBaseDraw = baseDrawState.AddTransition(idleBowState);
                cancelBaseDraw.hasExitTime = false;
                cancelBaseDraw.duration = 0.14f;
                cancelBaseDraw.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDrawingBow");
                cancelBaseDraw.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsAttacking");
            }

            var anyToBaseBow = sm.AddAnyStateTransition(atkBowState);
            anyToBaseBow.hasExitTime = false;
            anyToBaseBow.duration = 0.04f;
            anyToBaseBow.canTransitionToSelf = true;
            anyToBaseBow.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            anyToBaseBow.AddCondition(AnimatorConditionMode.Equals, 3, "WeaponKind");
            anyToBaseBow.AddCondition(AnimatorConditionMode.Less, 0.1f, "MoveSpeed");

            var atkBowToDraw = atkBowState.AddTransition(baseBowLoadState);
            atkBowToDraw.hasExitTime = false;
            atkBowToDraw.duration = 0.08f;
            atkBowToDraw.AddCondition(AnimatorConditionMode.If, 0f, "IsDrawingBow");
            atkBowToDraw.AddCondition(AnimatorConditionMode.Equals, 3, "WeaponKind");
            atkBowToDraw.AddCondition(AnimatorConditionMode.Less, 0.1f, "MoveSpeed");
            atkBowToDraw.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsAttacking");

            AddMoveTransitions(atkBowState, runState, strafeRunState, hasExitTime: false, exitTime: 0f, duration: 0.12f, AnimatorConditionMode.IfNot, 0f, "IsAttacking");

            var baseBowToIdle = atkBowState.AddTransition(idleBowState);
            baseBowToIdle.hasExitTime = true;
            baseBowToIdle.exitTime = 0.88f;
            baseBowToIdle.duration = 0.16f;

            // Guard Break Stun
            var anyToStunned = sm.AddAnyStateTransition(stunnedState);
            anyToStunned.hasExitTime = false;
            anyToStunned.duration = 0.12f;
            anyToStunned.canTransitionToSelf = false;
            anyToStunned.AddCondition(AnimatorConditionMode.If, 0f, "IsStunned");
            anyToStunned.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");

            AddMoveTransitions(stunnedState, runState, strafeRunState, hasExitTime: false, exitTime: 0f, duration: 0.20f, AnimatorConditionMode.IfNot, 0f, "IsStunned");
            AddReturnToIdleTransitions(stunnedState, idleState, idleGreatSwordState, idleMageState, idleBowState, hasExitTime: false, exitTime: 0.9f, duration: 0.22f, AnimatorConditionMode.IfNot, 0f, "IsStunned");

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

            AddMoveTransitions(gettingUpState, runState, strafeRunState, hasExitTime: false, exitTime: 0f, duration: 0.20f, AnimatorConditionMode.IfNot, 0f, "IsGettingUp");
            AddReturnToIdleTransitions(gettingUpState, idleState, idleGreatSwordState, idleMageState, idleBowState, hasExitTime: false, exitTime: 0.9f, duration: 0.24f, AnimatorConditionMode.IfNot, 0f, "IsGettingUp");

            // 4-Directional Dodge (Forward / Backstep / Left / Right)
            foreach (var (dState, dTrigger) in new[]
            {
                (dodgeState, "Dodge"),
                (dodgeBackState, "DodgeBack"),
                (dodgeLeftState, "DodgeLeft"),
                (dodgeRightState, "DodgeRight")
            })
            {
                var anyToD = sm.AddAnyStateTransition(dState);
                anyToD.hasExitTime = false;
                anyToD.duration = 0.08f;
                anyToD.canTransitionToSelf = false;
                anyToD.AddCondition(AnimatorConditionMode.If, 0f, dTrigger);

                AddMoveTransitions(dState, runState, strafeRunState, hasExitTime: true, exitTime: 0.78f, duration: 0.16f);
                AddReturnToIdleTransitions(dState, idleState, idleGreatSwordState, idleMageState, idleBowState, hasExitTime: true, exitTime: 0.88f, duration: 0.18f);
            }

            // Drink Flask
            var anyToDrink = sm.AddAnyStateTransition(drinkState);
            anyToDrink.hasExitTime = false;
            anyToDrink.duration = 0.16f;
            anyToDrink.canTransitionToSelf = false;
            anyToDrink.AddCondition(AnimatorConditionMode.If, 0f, "IsDrinking");

            AddReturnToIdleTransitions(drinkState, idleState, idleGreatSwordState, idleMageState, idleBowState, hasExitTime: false, exitTime: 0.9f, duration: 0.18f, AnimatorConditionMode.IfNot, 0f, "IsDrinking");

            // Fishing transitions (non-retriggering state flow: Idle/Cast -> Wait -> Reeling -> Catch)
            foreach (var fishIdleSrc in new[] { idleState, idleGreatSwordState, idleMageState, idleBowState })
            {
                var toFishCast = fishIdleSrc.AddTransition(fishingCastState);
                toFishCast.hasExitTime = false;
                toFishCast.duration = 0.16f;
                toFishCast.AddCondition(AnimatorConditionMode.Equals, 1, "FishingMode");

                var toFishWait = fishIdleSrc.AddTransition(fishingIdleState);
                toFishWait.hasExitTime = false;
                toFishWait.duration = 0.18f;
                toFishWait.AddCondition(AnimatorConditionMode.Greater, 1, "FishingMode");
            }

            var runToFishWait = runState.AddTransition(fishingIdleState);
            runToFishWait.hasExitTime = false;
            runToFishWait.duration = 0.18f;
            runToFishWait.AddCondition(AnimatorConditionMode.Greater, 1, "FishingMode");

            var fishCastToWait = fishingCastState.AddTransition(fishingIdleState);
            fishCastToWait.hasExitTime = true;
            fishCastToWait.exitTime = 0.85f;
            fishCastToWait.duration = 0.20f;

            var fishWaitToReel = fishingIdleState.AddTransition(fishingReelState);
            fishWaitToReel.hasExitTime = false;
            fishWaitToReel.duration = 0.14f;
            fishWaitToReel.AddCondition(AnimatorConditionMode.Equals, 3, "FishingMode");

            var fishReelToWait = fishingReelState.AddTransition(fishingIdleState);
            fishReelToWait.hasExitTime = false;
            fishReelToWait.duration = 0.14f;
            fishReelToWait.AddCondition(AnimatorConditionMode.Equals, 2, "FishingMode");

            foreach (var fishActiveSrc in new[] { fishingIdleState, fishingReelState })
            {
                var toCatch = fishActiveSrc.AddTransition(fishingCatchState);
                toCatch.hasExitTime = false;
                toCatch.duration = 0.12f;
                toCatch.AddCondition(AnimatorConditionMode.Equals, 4, "FishingMode");
            }

            foreach (var fishExitSrc in new[] { fishingCastState, fishingIdleState, fishingReelState, fishingCatchState })
            {
                AddReturnToIdleTransitions(fishExitSrc, idleState, idleGreatSwordState, idleMageState, idleBowState, hasExitTime: false, exitTime: 0f, duration: 0.18f, AnimatorConditionMode.Equals, 0, "FishingMode");
            }
            AddReturnToIdleTransitions(fishingCatchState, idleState, idleGreatSwordState, idleMageState, idleBowState, hasExitTime: true, exitTime: 0.90f, duration: 0.18f);

            // Life skill actions (0=Plant, 1=Water, 2=Harvest, 3=Chop, 4=Pickaxe Mine, 5=ChestOpen, 6=GenericPick)
            foreach (var (lifeState, lifeKind) in new[]
            {
                (lifeFarmPlantState, 0),
                (lifeFarmWaterState, 1),
                (lifeFarmHarvestState, 2),
                (lifeMineChopState, 3),
                (lifeMinePickaxeState, 4),
                (lifeChestOpenState, 5),
                (lifePickState, 6)
            })
            {
                var anyToLife = sm.AddAnyStateTransition(lifeState);
                anyToLife.hasExitTime = false;
                anyToLife.duration = 0.14f;
                anyToLife.canTransitionToSelf = true;
                anyToLife.AddCondition(AnimatorConditionMode.If, 0f, "FarmAction");
                anyToLife.AddCondition(AnimatorConditionMode.Equals, lifeKind, "LifeActionKind");

                // Full-lock until life action finishes (no move-cancel during animation)
                AddReturnToIdleTransitions(lifeState, idleState, idleGreatSwordState, idleMageState, idleBowState, hasExitTime: true, exitTime: 0.90f, duration: 0.18f);
            }

            // Death
            var anyToDeath = sm.AddAnyStateTransition(deathState);
            anyToDeath.hasExitTime = false;
            anyToDeath.duration = 0.18f;
            anyToDeath.canTransitionToSelf = false;
            anyToDeath.AddCondition(AnimatorConditionMode.If, 0f, "IsDead");

            AddReturnToIdleTransitions(deathState, idleState, idleGreatSwordState, idleMageState, idleBowState, hasExitTime: false, exitTime: 0f, duration: 0.22f, AnimatorConditionMode.IfNot, 0f, "IsDead");

            BuildArmsHoldLayer(controller.layers[1].stateMachine, weaponHold2HClip, bowRunHoldClip);
            BuildUpperBodyLayer(
                controller.layers[2].stateMachine,
                parryActionClip,
                lightGuardHoldClip,
                lightBlockImpactClip,
                gsGuardHoldClip,
                gsBlockImpactClip,
                bowLoadClip,
                bowHoldClip,
                bowShootClip,
                hitFlinchClip,
                gsChargeWindupClip,
                gsChargeHoldClip);
            BuildHandsGripLayer(controller.layers[3].stateMachine, fingerGripClip);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static AvatarMask CreateOrUpdateFingerMask(string assetPath)
        {
            return CreateOrUpdateHumanoidMask(assetPath, includeBody: false, includeHead: false, includeArms: false, includeFingers: true);
        }

        private static AvatarMask CreateOrUpdateHumanoidMask(string assetPath, bool includeBody, bool includeHead, bool includeArms, bool? includeFingers = null)
        {
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(assetPath);
            if (mask == null)
            {
                mask = new AvatarMask();
                AssetDatabase.CreateAsset(mask, assetPath);
            }

            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            {
                mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
            }

            if (includeBody) mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body, true);
            if (includeHead) mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);
            if (includeArms)
            {
                mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
                mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
            }
            if (includeFingers ?? includeArms)
            {
                mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
                mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
            }

            EditorUtility.SetDirty(mask);
            return mask;
        }

        private static void BuildArmsHoldLayer(AnimatorStateMachine armsSm, AnimationClip weaponHold2HClip, AnimationClip bowRunHoldClip)
        {
            var emptyState = armsSm.AddState("ArmsEmpty", new Vector3(240, 40, 0));
            armsSm.defaultState = emptyState;

            var hold2HState = armsSm.AddState("HoldGreatSword2H", new Vector3(520, 10, 0));
            hold2HState.motion = weaponHold2HClip;

            var holdBowRunState = armsSm.AddState("HoldBowRun", new Vector3(520, 100, 0));
            holdBowRunState.motion = bowRunHoldClip;

            var enterHold = emptyState.AddTransition(hold2HState);
            enterHold.hasExitTime = false;
            enterHold.duration = 0.14f;
            enterHold.AddCondition(AnimatorConditionMode.Equals, 1, "WeaponKind");
            enterHold.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");
            AddArmsHoldEligibleConditions(enterHold);

            var enterBowRunHold = emptyState.AddTransition(holdBowRunState);
            enterBowRunHold.hasExitTime = false;
            enterBowRunHold.duration = 0.14f;
            enterBowRunHold.AddCondition(AnimatorConditionMode.Equals, 3, "WeaponKind");
            enterBowRunHold.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");
            enterBowRunHold.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDrawingBow");
            AddArmsHoldEligibleConditions(enterBowRunHold);

            var commonExitConds = new (AnimatorConditionMode mode, float threshold, string param)[]
            {
                (AnimatorConditionMode.Less, 0.1f, "MoveSpeed"),
                (AnimatorConditionMode.If, 0f, "IsBlocking"),
                (AnimatorConditionMode.If, 0f, "Parry"),
                (AnimatorConditionMode.If, 0f, "IsCharging"),
                (AnimatorConditionMode.If, 0f, "IsAttacking"),
                (AnimatorConditionMode.If, 0f, "IsDead"),
                (AnimatorConditionMode.If, 0f, "IsStunned"),
                (AnimatorConditionMode.If, 0f, "IsKnockedDown"),
                (AnimatorConditionMode.If, 0f, "IsGettingUp"),
                (AnimatorConditionMode.If, 0f, "IsDrinking")
            };

            foreach (var c in commonExitConds)
            {
                var exit2H = hold2HState.AddTransition(emptyState);
                exit2H.hasExitTime = false;
                exit2H.duration = 0.12f;
                exit2H.AddCondition(c.mode, c.threshold, c.param);

                var exitBow = holdBowRunState.AddTransition(emptyState);
                exitBow.hasExitTime = false;
                exitBow.duration = 0.12f;
                exitBow.AddCondition(c.mode, c.threshold, c.param);
            }

            var exit2HWeapon = hold2HState.AddTransition(emptyState);
            exit2HWeapon.hasExitTime = false;
            exit2HWeapon.duration = 0.12f;
            exit2HWeapon.AddCondition(AnimatorConditionMode.NotEqual, 1f, "WeaponKind");

            var exitBowWeapon = holdBowRunState.AddTransition(emptyState);
            exitBowWeapon.hasExitTime = false;
            exitBowWeapon.duration = 0.12f;
            exitBowWeapon.AddCondition(AnimatorConditionMode.NotEqual, 3f, "WeaponKind");

            var exitBowDraw = holdBowRunState.AddTransition(emptyState);
            exitBowDraw.hasExitTime = false;
            exitBowDraw.duration = 0.10f;
            exitBowDraw.AddCondition(AnimatorConditionMode.If, 0f, "IsDrawingBow");
        }

        private static void AddArmsHoldEligibleConditions(AnimatorStateTransition tr)
        {
            tr.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsBlocking");
            tr.AddCondition(AnimatorConditionMode.IfNot, 0f, "Parry");
            tr.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsCharging");
            tr.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsAttacking");
            tr.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");
            tr.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsStunned");
            tr.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsKnockedDown");
            tr.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGettingUp");
            tr.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDrinking");
        }

        private static void BuildHandsGripLayer(AnimatorStateMachine handsSm, AnimationClip fingerGripClip)
        {
            var emptyState = handsSm.AddState("HandsEmpty", new Vector3(240, 40, 0));
            handsSm.defaultState = emptyState;

            var gripState = handsSm.AddState("HandsWeaponGrip", new Vector3(520, 40, 0));
            gripState.motion = fingerGripClip;

            var toGrip = emptyState.AddTransition(gripState);
            toGrip.hasExitTime = false;
            toGrip.duration = 0.12f;
            toGrip.AddCondition(AnimatorConditionMode.NotEqual, 2, "WeaponKind");
            toGrip.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");
            toGrip.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsStunned");

            foreach (var (mode, val, param) in new[]
            {
                (AnimatorConditionMode.Equals, 2f, "WeaponKind"),
                (AnimatorConditionMode.If, 0f, "IsDead"),
                (AnimatorConditionMode.If, 0f, "IsStunned")
            })
            {
                var exitGrip = gripState.AddTransition(emptyState);
                exitGrip.hasExitTime = false;
                exitGrip.duration = 0.12f;
                exitGrip.AddCondition(mode, val, param);
            }
        }

        private static void BuildUpperBodyLayer(
            AnimatorStateMachine upperSm,
            AnimationClip parryActionClip,
            AnimationClip lightGuardHoldClip,
            AnimationClip lightBlockImpactClip,
            AnimationClip gsGuardHoldClip,
            AnimationClip gsBlockImpactClip,
            AnimationClip bowLoadClip,
            AnimationClip bowHoldClip,
            AnimationClip bowShootClip,
            AnimationClip hitFlinchClip,
            AnimationClip gsChargeWindupClip,
            AnimationClip gsChargeHoldClip)
        {
            var emptyState = upperSm.AddState("UpperEmpty", new Vector3(260, 40, 0));
            upperSm.defaultState = emptyState;

            var parryState = upperSm.AddState("Parry", new Vector3(540, -60, 0));
            parryState.motion = parryActionClip;
            parryState.speed = 1.95f;
            parryState.mirror = false;

            var parryHeavyState = upperSm.AddState("ParryHeavy", new Vector3(760, -60, 0));
            parryHeavyState.motion = parryActionClip;
            parryHeavyState.speed = 1.85f;
            parryHeavyState.mirror = false;

            var blockHoldHeavyState = upperSm.AddState("BlockHoldHeavy", new Vector3(40, 220, 0));
            blockHoldHeavyState.motion = gsGuardHoldClip;
            blockHoldHeavyState.speed = 1.0f;

            var blockHoldLightState = upperSm.AddState("BlockHoldLight", new Vector3(260, 220, 0));
            blockHoldLightState.motion = lightGuardHoldClip;
            blockHoldLightState.speed = 1.0f;

            var blockImpactState = upperSm.AddState("BlockImpact", new Vector3(40, 340, 0));
            blockImpactState.motion = gsBlockImpactClip;
            blockImpactState.speed = 1.35f;

            var blockImpactLightState = upperSm.AddState("BlockImpactLight", new Vector3(260, 340, 0));
            blockImpactLightState.motion = lightBlockImpactClip;
            blockImpactLightState.speed = 1.45f;

            var bowMoveLoadState = upperSm.AddState("BowMoveLoad", new Vector3(540, 140, 0));
            bowMoveLoadState.motion = bowLoadClip;
            bowMoveLoadState.speed = 2.40f;

            var bowMoveHoldState = upperSm.AddState("BowMoveHold", new Vector3(760, 140, 0));
            bowMoveHoldState.motion = bowHoldClip;
            bowMoveHoldState.speed = 0.35f;

            var bowMoveShootState = upperSm.AddState("BowMoveShoot", new Vector3(540, 240, 0));
            bowMoveShootState.motion = bowShootClip;
            bowMoveShootState.speed = 2.20f;

            var hitFlinchState = upperSm.AddState("HitFlinch", new Vector3(260, -100, 0));
            hitFlinchState.motion = hitFlinchClip;
            hitFlinchState.speed = 1.65f;

            var chargeWindupHeavyState = upperSm.AddState("ChargeWindupHeavy", new Vector3(540, 340, 0));
            chargeWindupHeavyState.motion = gsChargeWindupClip;
            chargeWindupHeavyState.timeParameterActive = true;
            chargeWindupHeavyState.timeParameter = "ChargeProgress";

            var chargeHoldHeavyState = upperSm.AddState("ChargeHoldHeavy", new Vector3(760, 340, 0));
            chargeHoldHeavyState.motion = gsChargeHoldClip;
            chargeHoldHeavyState.speed = 1.0f;

            // UpperEmpty -> Parry / ParryHeavy (fires first on RMB tap) or BlockHold (once parry window hands off)
            var toHeavyBlock = emptyState.AddTransition(blockHoldHeavyState);
            toHeavyBlock.hasExitTime = false;
            toHeavyBlock.duration = 0.10f;
            toHeavyBlock.AddCondition(AnimatorConditionMode.If, 0f, "IsBlocking");
            toHeavyBlock.AddCondition(AnimatorConditionMode.IfNot, 0f, "Parry");
            toHeavyBlock.AddCondition(AnimatorConditionMode.Equals, 1, "WeaponKind");
            AddUpperBodyAliveConditions(toHeavyBlock);

            var toLightBlock = emptyState.AddTransition(blockHoldLightState);
            toLightBlock.hasExitTime = false;
            toLightBlock.duration = 0.10f;
            toLightBlock.AddCondition(AnimatorConditionMode.If, 0f, "IsBlocking");
            toLightBlock.AddCondition(AnimatorConditionMode.IfNot, 0f, "Parry");
            toLightBlock.AddCondition(AnimatorConditionMode.NotEqual, 1, "WeaponKind");
            AddUpperBodyAliveConditions(toLightBlock);

            var toParryHeavy = emptyState.AddTransition(parryHeavyState);
            toParryHeavy.hasExitTime = false;
            toParryHeavy.duration = 0.06f;
            toParryHeavy.AddCondition(AnimatorConditionMode.If, 0f, "Parry");
            toParryHeavy.AddCondition(AnimatorConditionMode.Equals, 1, "WeaponKind");
            AddUpperBodyAliveConditions(toParryHeavy);

            var toParry = emptyState.AddTransition(parryState);
            toParry.hasExitTime = false;
            toParry.duration = 0.06f;
            toParry.AddCondition(AnimatorConditionMode.If, 0f, "Parry");
            toParry.AddCondition(AnimatorConditionMode.NotEqual, 1, "WeaponKind");
            AddUpperBodyAliveConditions(toParry);

            foreach (var pState in new[] { parryState, parryHeavyState })
            {
                var pRelease = pState.AddTransition(emptyState);
                pRelease.hasExitTime = false;
                pRelease.duration = 0.14f;
                pRelease.AddCondition(AnimatorConditionMode.IfNot, 0f, "Parry");
                pRelease.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsBlocking");

                var pToHeavyHold = pState.AddTransition(blockHoldHeavyState);
                pToHeavyHold.hasExitTime = false;
                pToHeavyHold.duration = 0.10f;
                pToHeavyHold.AddCondition(AnimatorConditionMode.If, 0f, "IsBlocking");
                pToHeavyHold.AddCondition(AnimatorConditionMode.IfNot, 0f, "Parry");
                pToHeavyHold.AddCondition(AnimatorConditionMode.Equals, 1, "WeaponKind");

                var pToLightHold = pState.AddTransition(blockHoldLightState);
                pToLightHold.hasExitTime = false;
                pToLightHold.duration = 0.10f;
                pToLightHold.AddCondition(AnimatorConditionMode.If, 0f, "IsBlocking");
                pToLightHold.AddCondition(AnimatorConditionMode.IfNot, 0f, "Parry");
                pToLightHold.AddCondition(AnimatorConditionMode.NotEqual, 1, "WeaponKind");

                var pImpact = pState.AddTransition(pState == parryHeavyState ? blockImpactState : blockImpactLightState);
                pImpact.hasExitTime = false;
                pImpact.duration = 0.05f;
                pImpact.AddCondition(AnimatorConditionMode.If, 0f, "BlockImpact");
            }

            var heavyToLightHold = blockHoldHeavyState.AddTransition(blockHoldLightState);
            heavyToLightHold.hasExitTime = false;
            heavyToLightHold.duration = 0.14f;
            heavyToLightHold.AddCondition(AnimatorConditionMode.If, 0f, "IsBlocking");
            heavyToLightHold.AddCondition(AnimatorConditionMode.NotEqual, 1, "WeaponKind");

            var lightToHeavyHold = blockHoldLightState.AddTransition(blockHoldHeavyState);
            lightToHeavyHold.hasExitTime = false;
            lightToHeavyHold.duration = 0.14f;
            lightToHeavyHold.AddCondition(AnimatorConditionMode.If, 0f, "IsBlocking");
            lightToHeavyHold.AddCondition(AnimatorConditionMode.Equals, 1, "WeaponKind");

            foreach (var holdState in new[] { blockHoldHeavyState, blockHoldLightState })
            {
                var impactDest = holdState == blockHoldHeavyState ? blockImpactState : blockImpactLightState;
                var toImpact = holdState.AddTransition(impactDest);
                toImpact.hasExitTime = false;
                toImpact.duration = 0.05f;
                toImpact.AddCondition(AnimatorConditionMode.If, 0f, "BlockImpact");

                var releaseHold = holdState.AddTransition(emptyState);
                releaseHold.hasExitTime = false;
                releaseHold.duration = 0.14f;
                releaseHold.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsBlocking");
            }

            foreach (var impactState in new[] { blockImpactState, blockImpactLightState })
            {
                var self = impactState.AddTransition(impactState);
                self.hasExitTime = false;
                self.duration = 0.04f;
                self.AddCondition(AnimatorConditionMode.If, 0f, "BlockImpact");

                var toHeavy = impactState.AddTransition(blockHoldHeavyState);
                toHeavy.hasExitTime = true;
                toHeavy.exitTime = 0.88f;
                toHeavy.duration = 0.14f;
                toHeavy.AddCondition(AnimatorConditionMode.If, 0f, "IsBlocking");
                toHeavy.AddCondition(AnimatorConditionMode.Equals, 1, "WeaponKind");

                var toLight = impactState.AddTransition(blockHoldLightState);
                toLight.hasExitTime = true;
                toLight.exitTime = 0.88f;
                toLight.duration = 0.14f;
                toLight.AddCondition(AnimatorConditionMode.If, 0f, "IsBlocking");
                toLight.AddCondition(AnimatorConditionMode.NotEqual, 1, "WeaponKind");

                var toEmpty = impactState.AddTransition(emptyState);
                toEmpty.hasExitTime = true;
                toEmpty.exitTime = 0.88f;
                toEmpty.duration = 0.16f;
                toEmpty.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsBlocking");
            }

            // Bow Draw & Release on UpperBody ONLY when moving (standing Bow runs full-body on Base Layer)
            var toBowMoveLoad = emptyState.AddTransition(bowMoveLoadState);
            toBowMoveLoad.hasExitTime = false;
            toBowMoveLoad.duration = 0.10f;
            toBowMoveLoad.AddCondition(AnimatorConditionMode.If, 0f, "IsDrawingBow");
            toBowMoveLoad.AddCondition(AnimatorConditionMode.Equals, 3, "WeaponKind");
            toBowMoveLoad.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");
            AddUpperBodyAliveConditions(toBowMoveLoad);

            var bowMoveLoadToHold = bowMoveLoadState.AddTransition(bowMoveHoldState);
            bowMoveLoadToHold.hasExitTime = true;
            bowMoveLoadToHold.exitTime = 0.88f;
            bowMoveLoadToHold.duration = 0.08f;
            bowMoveLoadToHold.AddCondition(AnimatorConditionMode.If, 0f, "IsDrawingBow");

            foreach (var drawState in new[] { bowMoveLoadState, bowMoveHoldState })
            {
                var drawToShoot = drawState.AddTransition(bowMoveShootState);
                drawToShoot.hasExitTime = false;
                drawToShoot.duration = 0.03f;
                drawToShoot.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
                drawToShoot.AddCondition(AnimatorConditionMode.Equals, 3, "WeaponKind");

                var cancelDraw = drawState.AddTransition(emptyState);
                cancelDraw.hasExitTime = false;
                cancelDraw.duration = 0.12f;
                cancelDraw.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDrawingBow");
                cancelDraw.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsAttacking");

                var stopMoveToBaseBow = drawState.AddTransition(emptyState);
                stopMoveToBaseBow.hasExitTime = false;
                stopMoveToBaseBow.duration = 0.12f;
                stopMoveToBaseBow.AddCondition(AnimatorConditionMode.Less, 0.1f, "MoveSpeed");
            }

            var anyToBowMoveShoot = upperSm.AddAnyStateTransition(bowMoveShootState);
            anyToBowMoveShoot.hasExitTime = false;
            anyToBowMoveShoot.duration = 0.04f;
            anyToBowMoveShoot.canTransitionToSelf = true;
            anyToBowMoveShoot.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            anyToBowMoveShoot.AddCondition(AnimatorConditionMode.Equals, 3, "WeaponKind");
            anyToBowMoveShoot.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

            var bowMoveShootToDraw = bowMoveShootState.AddTransition(bowMoveLoadState);
            bowMoveShootToDraw.hasExitTime = false;
            bowMoveShootToDraw.duration = 0.08f;
            bowMoveShootToDraw.AddCondition(AnimatorConditionMode.If, 0f, "IsDrawingBow");
            bowMoveShootToDraw.AddCondition(AnimatorConditionMode.Equals, 3, "WeaponKind");
            bowMoveShootToDraw.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");
            bowMoveShootToDraw.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsAttacking");

            var bowMoveToEmpty = bowMoveShootState.AddTransition(emptyState);
            bowMoveToEmpty.hasExitTime = true;
            bowMoveToEmpty.exitTime = 0.88f;
            bowMoveToEmpty.duration = 0.14f;

            // Light Hit Flinch on UpperBody
            var anyToFlinch = upperSm.AddAnyStateTransition(hitFlinchState);
            anyToFlinch.hasExitTime = false;
            anyToFlinch.duration = 0.05f;
            anyToFlinch.canTransitionToSelf = true;
            anyToFlinch.AddCondition(AnimatorConditionMode.If, 0f, "HitFlinch");
            AddUpperBodyAliveConditions(anyToFlinch);
            anyToFlinch.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsBlocking");

            var flinchToEmpty = hitFlinchState.AddTransition(emptyState);
            flinchToEmpty.hasExitTime = true;
            flinchToEmpty.exitTime = 0.85f;
            flinchToEmpty.duration = 0.14f;

            // Greatsword UpperBody Charge Stance (legs remain free on Base Layer)
            var emptyToChargeWindup = emptyState.AddTransition(chargeWindupHeavyState);
            emptyToChargeWindup.hasExitTime = false;
            emptyToChargeWindup.duration = 0.08f;
            emptyToChargeWindup.AddCondition(AnimatorConditionMode.If, 0f, "IsCharging");
            emptyToChargeWindup.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsChargeReady");
            emptyToChargeWindup.AddCondition(AnimatorConditionMode.Equals, 1, "WeaponKind");
            emptyToChargeWindup.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsAttacking");
            emptyToChargeWindup.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsBlocking");
            emptyToChargeWindup.AddCondition(AnimatorConditionMode.IfNot, 0f, "Parry");
            AddUpperBodyAliveConditions(emptyToChargeWindup);

            var emptyToChargeHold = emptyState.AddTransition(chargeHoldHeavyState);
            emptyToChargeHold.hasExitTime = false;
            emptyToChargeHold.duration = 0.08f;
            emptyToChargeHold.AddCondition(AnimatorConditionMode.If, 0f, "IsCharging");
            emptyToChargeHold.AddCondition(AnimatorConditionMode.If, 0f, "IsChargeReady");
            emptyToChargeHold.AddCondition(AnimatorConditionMode.Equals, 1, "WeaponKind");
            emptyToChargeHold.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsAttacking");
            emptyToChargeHold.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsBlocking");
            emptyToChargeHold.AddCondition(AnimatorConditionMode.IfNot, 0f, "Parry");
            AddUpperBodyAliveConditions(emptyToChargeHold);

            var windupToChargeHold = chargeWindupHeavyState.AddTransition(chargeHoldHeavyState);
            windupToChargeHold.hasExitTime = false;
            windupToChargeHold.duration = 0.06f;
            windupToChargeHold.AddCondition(AnimatorConditionMode.If, 0f, "IsCharging");
            windupToChargeHold.AddCondition(AnimatorConditionMode.If, 0f, "IsChargeReady");

            foreach (var chargeState in new[] { chargeWindupHeavyState, chargeHoldHeavyState })
            {
                var cancelPartialCharge = chargeState.AddTransition(emptyState);
                cancelPartialCharge.hasExitTime = false;
                cancelPartialCharge.duration = 0.14f;
                cancelPartialCharge.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsCharging");
                cancelPartialCharge.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsAttacking");

                var releaseAttackExit = chargeState.AddTransition(emptyState);
                releaseAttackExit.hasExitTime = false;
                releaseAttackExit.duration = 0.04f;
                releaseAttackExit.AddCondition(AnimatorConditionMode.If, 0f, "IsAttacking");

                var weaponSwitchExit = chargeState.AddTransition(emptyState);
                weaponSwitchExit.hasExitTime = false;
                weaponSwitchExit.duration = 0.10f;
                weaponSwitchExit.AddCondition(AnimatorConditionMode.NotEqual, 1, "WeaponKind");

                var parryInterruptExit = chargeState.AddTransition(emptyState);
                parryInterruptExit.hasExitTime = false;
                parryInterruptExit.duration = 0.06f;
                parryInterruptExit.AddCondition(AnimatorConditionMode.If, 0f, "Parry");

                var blockInterruptExit = chargeState.AddTransition(emptyState);
                blockInterruptExit.hasExitTime = false;
                blockInterruptExit.duration = 0.06f;
                blockInterruptExit.AddCondition(AnimatorConditionMode.If, 0f, "IsBlocking");
            }

            // Cancel non-empty UpperBody states cleanly on incapacitation, death, or melee/cast attack
            var activeUpperStates = new[]
            {
                parryState, parryHeavyState, blockHoldHeavyState, blockHoldLightState, blockImpactState, blockImpactLightState,
                bowMoveLoadState, bowMoveHoldState, bowMoveShootState, hitFlinchState,
                chargeWindupHeavyState, chargeHoldHeavyState
            };
            var hardCancelParams = new[] { "IsDead", "IsStunned", "IsKnockedDown", "IsGettingUp" };
            foreach (var src in activeUpperStates)
            {
                foreach (var p in hardCancelParams)
                {
                    var cancel = src.AddTransition(emptyState);
                    cancel.hasExitTime = false;
                    cancel.duration = 0.08f;
                    cancel.AddCondition(AnimatorConditionMode.If, 0f, p);
                }

                if (src != bowMoveShootState)
                {
                    var cancelAtk = src.AddTransition(emptyState);
                    cancelAtk.hasExitTime = false;
                    cancelAtk.duration = 0.08f;
                    cancelAtk.AddCondition(AnimatorConditionMode.If, 0f, "IsAttacking");
                    cancelAtk.AddCondition(AnimatorConditionMode.NotEqual, 3, "WeaponKind");
                }
            }
        }

        private static void AddUpperBodyAliveConditions(AnimatorStateTransition tr)
        {
            tr.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");
            tr.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsStunned");
            tr.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsKnockedDown");
            tr.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGettingUp");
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
            ConfigureSingleMixamoClip(AFAssetPaths.AnimDodgeBackwardFbx, xBotAvatar, 4f, 28f, loopTime: false, lockRoot: true);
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
            EnsureDoubleLAssetsConfigured();
        }

        private static void EnsureDoubleLAssetsConfigured()
        {
            string tPoseFullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", AFAssetPaths.DoubleLTPoseFbx));
            if (!File.Exists(tPoseFullPath)) return;

            if (AssetImporter.GetAtPath(AFAssetPaths.DoubleLTPoseFbx) is ModelImporter tPoseImp)
            {
                if (EnsureHumanoidAvatarSetup(tPoseImp, null))
                {
                    tPoseImp.SaveAndReimport();
                }
            }

            Avatar doubleLAvatar = LoadHumanoidAvatar(AFAssetPaths.DoubleLTPoseFbx);
            if (doubleLAvatar == null) return;

            ConfigureSingleDoubleLClip(AFAssetPaths.DoubleLOneHandIdleFbx, doubleLAvatar, 0f, 60f, loopTime: true);
            ConfigureSingleDoubleLClip(AFAssetPaths.DoubleLOneHandWalkFbx, doubleLAvatar, 0f, 32f, loopTime: true);
            ConfigureSingleDoubleLClip(AFAssetPaths.DoubleLOneHandRunFbx, doubleLAvatar, 0f, 20f, loopTime: true);
            ConfigureSingleDoubleLClip(AFAssetPaths.DoubleLOneHandSprintFbx, doubleLAvatar, 0f, 20f, loopTime: true);

            ConfigureMultiClipDoubleLFbx(
                AFAssetPaths.DoubleLOneHandAttack1Fbx,
                doubleLAvatar,
                new[]
                {
                    ("DoubleL_LightSlash_1", 6f, 30f, false),
                    ("DoubleL_LightRecover", 36f, 66f, false)
                });
            ConfigureMultiClipDoubleLFbx(
                AFAssetPaths.DoubleLOneHandAttack2Fbx,
                doubleLAvatar,
                new[]
                {
                    ("DoubleL_LightSlash_2", 10f, 38f, false)
                });
            ConfigureMultiClipDoubleLFbx(
                AFAssetPaths.DoubleLOneHandAttack3Fbx,
                doubleLAvatar,
                new[]
                {
                    ("DoubleL_LightSlash_3", 6f, 34f, false)
                });

            ConfigureSingleDoubleLClip(AFAssetPaths.DoubleLOneHandBlockIdleFbx, doubleLAvatar, 0f, 105f, loopTime: true);
            ConfigureSingleDoubleLClip(AFAssetPaths.DoubleLOneHandBlockHitFbx, doubleLAvatar, 0f, 24f, loopTime: false);
            ConfigureSingleDoubleLClip(AFAssetPaths.DoubleLHitStaggerFbx, doubleLAvatar, 0f, 55f, loopTime: false);

            ConfigureMultiClipDoubleLFbx(
                AFAssetPaths.DoubleLHeavyAttack1Fbx,
                doubleLAvatar,
                new[]
                {
                    ("DoubleL_HeavySlash_1", 22f, 48f, false),
                    ("DoubleL_HeavyRecover", 48f, 84f, false)
                });
            ConfigureMultiClipDoubleLFbx(
                AFAssetPaths.DoubleLHeavyAttack2Fbx,
                doubleLAvatar,
                new[]
                {
                    ("DoubleL_HeavySlash_2", 8f, 38f, false)
                });
            ConfigureMultiClipDoubleLFbx(
                AFAssetPaths.DoubleLHeavyAttack3Fbx,
                doubleLAvatar,
                new[]
                {
                    ("DoubleL_HeavySlash_3", 14f, 42f, false)
                });
            ConfigureSingleDoubleLClip(AFAssetPaths.DoubleLHeavyChargedFbx, doubleLAvatar, 0f, 34f, loopTime: false);
            EnsureKevinIglesiasAssetsConfigured();
            EnsureUal2AssetsConfigured();
            EnsureRokokoAssetsConfigured();
        }

        private static void EnsureKevinIglesiasAssetsConfigured()
        {
            string modelFullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", AFAssetPaths.KevinHumanMModelFbx));
            if (!File.Exists(modelFullPath)) return;

            if (AssetImporter.GetAtPath(AFAssetPaths.KevinHumanMModelFbx) is ModelImporter modelImp)
            {
                if (EnsureHumanoidAvatarSetup(modelImp, null))
                {
                    modelImp.SaveAndReimport();
                }
            }

            Avatar kevinAvatar = LoadHumanoidAvatar(AFAssetPaths.KevinHumanMModelFbx);
            if (kevinAvatar == null) return;

            ConfigureSingleKevinClip(AFAssetPaths.KevinIdle01Fbx, kevinAvatar, loopTime: true);
            ConfigureSingleKevinClip(AFAssetPaths.KevinIdle02Fbx, kevinAvatar, loopTime: true);
            ConfigureSingleKevinClip(AFAssetPaths.KevinWalkForwardFbx, kevinAvatar, loopTime: true);
            ConfigureSingleKevinClip(AFAssetPaths.KevinRunForwardFbx, kevinAvatar, loopTime: true);
            ConfigureSingleKevinClip(AFAssetPaths.KevinRunBackwardFbx, kevinAvatar, loopTime: true);
            ConfigureSingleKevinClip(AFAssetPaths.KevinSprintForwardFbx, kevinAvatar, loopTime: true);
            ConfigureSingleKevinClip(AFAssetPaths.KevinStrafeLeftFbx, kevinAvatar, loopTime: true);
            ConfigureSingleKevinClip(AFAssetPaths.KevinStrafeRightFbx, kevinAvatar, loopTime: true);
            ConfigureSingleKevinClip(AFAssetPaths.KevinStrafeForwardLeftFbx, kevinAvatar, loopTime: true);
            ConfigureSingleKevinClip(AFAssetPaths.KevinStrafeForwardRightFbx, kevinAvatar, loopTime: true);
            ConfigureSingleKevinClip(AFAssetPaths.KevinStrafeBackwardLeftFbx, kevinAvatar, loopTime: true);
            ConfigureSingleKevinClip(AFAssetPaths.KevinStrafeBackwardRightFbx, kevinAvatar, loopTime: true);
            ConfigureSingleKevinClip(AFAssetPaths.KevinDeath01Fbx, kevinAvatar, loopTime: false);
            ConfigureSingleKevinClip(AFAssetPaths.KevinCombatDamage01Fbx, kevinAvatar, loopTime: false);

            ConfigureSingleKevinClip(AFAssetPaths.KevinCombatIdle1HFbx, kevinAvatar, loopTime: true);
            ConfigureSingleKevinClip(AFAssetPaths.KevinCombatIdle2HFbx, kevinAvatar, loopTime: true);
            ConfigureSingleKevinClip(AFAssetPaths.KevinAttack2HFbx, kevinAvatar, loopTime: false);
            ConfigureSingleKevinClip(AFAssetPaths.KevinAttackShield01Fbx, kevinAvatar, loopTime: false);
            ConfigureSingleKevinClip(AFAssetPaths.KevinWeaponHold2HFbx, kevinAvatar, loopTime: true);

            ConfigureSingleKevinClip(AFAssetPaths.KevinBowIdleFbx, kevinAvatar, loopTime: true);
            ConfigureSingleKevinClip(AFAssetPaths.KevinBowLoadFbx, kevinAvatar, loopTime: false);
            ConfigureSingleKevinClip(AFAssetPaths.KevinBowHoldFbx, kevinAvatar, loopTime: true);
            ConfigureSingleKevinClip(AFAssetPaths.KevinBowReleaseFbx, kevinAvatar, loopTime: false);

            ConfigureSingleKevinClip(AFAssetPaths.KevinCastingIdleFbx, kevinAvatar, loopTime: true);
            ConfigureSingleKevinClip(AFAssetPaths.KevinMagicDirect1HRFbx, kevinAvatar, loopTime: false);
            ConfigureSingleKevinClip(AFAssetPaths.KevinMagicDirect1HLFbx, kevinAvatar, loopTime: false);
            ConfigureSingleKevinClip(AFAssetPaths.KevinMagicDirect2HFbx, kevinAvatar, loopTime: false);
            EnsureKayKitAssetsConfigured();
        }

        private static void EnsureKayKitAssetsConfigured()
        {
            string modelFullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", AFAssetPaths.KayKitMannequinMediumFbx));
            if (!File.Exists(modelFullPath)) return;

            if (AssetImporter.GetAtPath(AFAssetPaths.KayKitMannequinMediumFbx) is ModelImporter kImp)
            {
                if (EnsureHumanoidAvatarSetup(kImp, null) || kImp.importAnimation)
                {
                    kImp.importAnimation = false;
                    kImp.SaveAndReimport();
                }

                var desiredMap = new Dictionary<string, string>(System.StringComparer.Ordinal)
                {
                    { "LeftUpperArm", "upperarm.l" },
                    { "LeftLowerArm", "lowerarm.l" },
                    { "LeftHand", "hand.l" },
                    { "RightUpperArm", "upperarm.r" },
                    { "RightLowerArm", "lowerarm.r" },
                    { "RightHand", "hand.r" }
                };

                var desc = kImp.humanDescription;
                var list = desc.human != null ? new List<HumanBone>(desc.human) : new List<HumanBone>();
                var seen = new HashSet<string>(System.StringComparer.Ordinal);
                bool descChanged = false;

                for (int i = 0; i < list.Count; i++)
                {
                    var hb = list[i];
                    seen.Add(hb.humanName);
                    if (desiredMap.TryGetValue(hb.humanName, out string targetBone) && !string.Equals(hb.boneName, targetBone, System.StringComparison.Ordinal))
                    {
                        hb.boneName = targetBone;
                        list[i] = hb;
                        descChanged = true;
                    }
                }

                foreach (var kv in desiredMap)
                {
                    if (!seen.Contains(kv.Key))
                    {
                        list.Add(new HumanBone
                        {
                            humanName = kv.Key,
                            boneName = kv.Value,
                            limit = new HumanLimit { useDefaultValues = true }
                        });
                        descChanged = true;
                    }
                }

                if (descChanged)
                {
                    desc.human = list.ToArray();
                    kImp.humanDescription = desc;
                    kImp.SaveAndReimport();
                }
            }

            Avatar kayKitAvatar = LoadHumanoidAvatar(AFAssetPaths.KayKitMannequinMediumFbx);
            if (kayKitAvatar == null)
            {
                Debug.LogWarning("[HumanoidControllerBuilder] Failed to load valid Humanoid Avatar for KayKit Mannequin_Medium.");
                return;
            }

            ConfigureKayKitAnimationFbx(AFAssetPaths.KayKitGeneralFbx, kayKitAvatar, new HashSet<string>(System.StringComparer.OrdinalIgnoreCase)
            {
                "Idle_A", "Idle_B", "Hit_B"
            });
            ConfigureKayKitAnimationFbx(AFAssetPaths.KayKitMovementBasicFbx, kayKitAvatar, new HashSet<string>(System.StringComparer.OrdinalIgnoreCase)
            {
                "Walking_A", "Walking_B", "Walking_C", "Running_A", "Running_B", "Jump_Idle"
            });
            ConfigureKayKitAnimationFbx(AFAssetPaths.KayKitMovementAdvancedFbx, kayKitAvatar, new HashSet<string>(System.StringComparer.OrdinalIgnoreCase)
            {
                "Walking_Backwards", "Running_Strafe_Left", "Running_Strafe_Right", "Running_HoldingBow", "Running_HoldingRifle", "Sneaking", "Crouching", "Crawling"
            });
            ConfigureKayKitAnimationFbx(AFAssetPaths.KayKitCombatMeleeFbx, kayKitAvatar, new HashSet<string>(System.StringComparer.OrdinalIgnoreCase)
            {
                "Melee_2H_Idle", "Melee_Unarmed_Idle", "Melee_Blocking", "Melee_2H_Attack_Spinning"
            });
            ConfigureKayKitAnimationFbx(AFAssetPaths.KayKitCombatRangedFbx, kayKitAvatar, new HashSet<string>(System.StringComparer.OrdinalIgnoreCase)
            {
                "Ranged_Bow_Idle", "Ranged_Bow_Aiming_Idle", "Ranged_1H_Aiming", "Ranged_2H_Aiming"
            });
            ConfigureKayKitAnimationFbx(AFAssetPaths.KayKitToolsFbx, kayKitAvatar, new HashSet<string>(System.StringComparer.OrdinalIgnoreCase)
            {
                "Fishing_Idle", "Fishing_Reeling", "Fishing_Struggling", "Holding_A", "Holding_B", "Holding_C"
            });
        }

        private static bool HasStaleUnbakedUal2Skeleton(ModelImporter imp)
        {
            var sk = imp.humanDescription.skeleton;
            if (sk == null || sk.Length == 0) return true;
            for (int i = 0; i < sk.Length; i++)
            {
                if (string.Equals(sk[i].name, "Armature", System.StringComparison.Ordinal)
                    && Quaternion.Angle(sk[i].rotation, Quaternion.identity) > 5f)
                {
                    return true;
                }
                if (string.Equals(sk[i].name, "pelvis", System.StringComparison.Ordinal)
                    && Mathf.Abs(sk[i].position.z) > 0.4f)
                {
                    return true;
                }
            }
            return false;
        }

        private static void EnsureUal2AssetsConfigured()
        {
            if (!File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", AFAssetPaths.Ual2StandardFbx)))) return;

            if (AssetImporter.GetAtPath(AFAssetPaths.Ual2StandardFbx) is ModelImporter ual2Imp
                && (!ual2Imp.bakeAxisConversion
                    || ual2Imp.animationType != ModelImporterAnimationType.Human
                    || HasStaleUnbakedUal2Skeleton(ual2Imp)))
            {
                // Pass 1: bake Blender axes cleanly while Generic so no stale unbaked humanDescription skeleton persists.
                ual2Imp.bakeAxisConversion = true;
                ual2Imp.animationType = ModelImporterAnimationType.Generic;
                ual2Imp.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                ual2Imp.humanDescription = new HumanDescription();
                ual2Imp.SaveAndReimport();

                // Pass 2: rebuild a fresh upright Humanoid Avatar from the baked hierarchy.
                ual2Imp.animationType = ModelImporterAnimationType.Human;
                ual2Imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                ual2Imp.SaveAndReimport();
            }

            var loopingClips = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase)
            {
                "Idle_FoldArms_Loop", "Idle_Lantern_Loop", "Idle_No_Loop", "Idle_Rail_Loop",
                "Idle_Shield_Loop", "Idle_TalkingPhone_Loop", "NinjaJump_Idle_Loop", "Slide_Loop",
                "Walk_Carry_Loop", "Zombie_Idle_Loop", "Zombie_Walk_Fwd_Loop"
            };
            var extraSlices = new (string sourceClipName, string sliceName, float first, float last, bool loopTime)[]
            {
                ("Sword_Heavy_Combo", "UAL2_HeavySlash_1", 0f, 22f, false),
                ("Sword_Heavy_Combo", "UAL2_HeavySlash_2", 22f, 60f, false),
                ("Sword_Heavy_Combo", "UAL2_HeavySlash_3", 60f, 96f, false),
                ("Sword_Heavy_Combo", "UAL2_HeavyRecover", 96f, 122f, false)
            };
            ConfigureKayKitAnimationFbx(
                AFAssetPaths.Ual2StandardFbx,
                null,
                loopingClips,
                extraSlices,
                bakeAxisConversion: true,
                keepOriginalOrientation: true);
        }

        private static string ExtractKayKitClipName(string rawName)
        {
            if (string.IsNullOrEmpty(rawName)) return rawName;
            int pipeIdx = rawName.LastIndexOf('|');
            return pipeIdx >= 0 && pipeIdx + 1 < rawName.Length ? rawName.Substring(pipeIdx + 1) : rawName;
        }

        private static void EnsureRokokoAssetsConfigured()
        {
            ConfigureRokokoFbx(AFAssetPaths.RokokoWandSpellsFbx, new[]
            {
                ("Rokoko_Cast1_Wand", 592f, 640f, false, 0f)
            });
            ConfigureRokokoFbx(AFAssetPaths.RokokoFireballsFbx, new[]
            {
                ("Rokoko_Cast2_Fireball", 192f, 238f, false, 0f)
            });
            ConfigureRokokoFbx(AFAssetPaths.RokokoGiantEnergyBlastFbx, new[]
            {
                ("Rokoko_Cast3_EnergyBlast", 284f, 348f, false, 0f)
            });
            ConfigureRokokoFbx(AFAssetPaths.RokokoHawkeyeArcheryFbx, new[]
            {
                ("Rokoko_Hawkeye_DrawLoad", 304f, 327f, false, 0f),
                ("Rokoko_Hawkeye_DrawHold", 326f, 328f, true, 0f),
                ("Rokoko_Hawkeye_Shoot", 328f, 342f, false, 0f)
            });
        }

        private static void ConfigureRokokoFbx(
            string fbxPath,
            (string name, float first, float last, bool loopTime, float rotationOffsetY)[] specs)
        {
            if (!File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", fbxPath)))) return;
            if (AssetImporter.GetAtPath(fbxPath) is not ModelImporter imp) return;

            bool dirty = false;
            if (imp.animationType != ModelImporterAnimationType.Human
                || imp.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel
                || imp.sourceAvatar != null)
            {
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.sourceAvatar = null;
                dirty = true;
            }
            if (!imp.importAnimation)
            {
                imp.importAnimation = true;
                dirty = true;
            }
            if (imp.animationCompression != ModelImporterAnimationCompression.Off)
            {
                imp.animationCompression = ModelImporterAnimationCompression.Off;
                dirty = true;
            }

            var defaults = imp.defaultClipAnimations;
            if (defaults != null && defaults.Length > 0)
            {
                string takeName = defaults[0].takeName;
                float minFrame = defaults[0].firstFrame;
                float maxFrame = defaults[0].lastFrame;

                bool needsClipUpdate = imp.clipAnimations == null || imp.clipAnimations.Length != specs.Length;
                if (!needsClipUpdate)
                {
                    for (int i = 0; i < specs.Length; i++)
                    {
                        float clampedFirst = Mathf.Clamp(specs[i].first, minFrame, Mathf.Max(minFrame, maxFrame - 2f));
                        float clampedLast = Mathf.Clamp(specs[i].last, clampedFirst + 1f, maxFrame);
                        var ex = imp.clipAnimations[i];
                        if (!IsRootLockedClipMatching(ex, specs[i].name, clampedFirst, clampedLast, specs[i].loopTime, expectedKeepOriginalOrientation: true)
                            || ex.loopPose != specs[i].loopTime
                            || Mathf.Abs(ex.rotationOffset - specs[i].rotationOffsetY) > 0.5f)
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
                        float clampedFirst = Mathf.Clamp(specs[i].first, minFrame, Mathf.Max(minFrame, maxFrame - 2f));
                        float clampedLast = Mathf.Clamp(specs[i].last, clampedFirst + 1f, maxFrame);
                        var clip = new ModelImporterClipAnimation
                        {
                            name = specs[i].name,
                            takeName = takeName
                        };
                        ApplyLockedRootSettings(clip, clampedFirst, clampedLast, specs[i].loopTime, keepOriginalOrientation: true);
                        clip.loopPose = specs[i].loopTime;
                        clip.rotationOffset = specs[i].rotationOffsetY;
                        clips[i] = clip;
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

        private static void ConfigureKayKitAnimationFbx(
            string fbxPath,
            Avatar kayKitAvatar,
            HashSet<string> loopingClipNames,
            (string sourceClipName, string sliceName, float first, float last, bool loopTime)[] extraSlices = null,
            bool bakeAxisConversion = false,
            bool keepOriginalOrientation = true)
        {
            if (!File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", fbxPath)))) return;
            if (AssetImporter.GetAtPath(fbxPath) is not ModelImporter imp) return;

            bool dirty = EnsureHumanoidAvatarSetup(imp, kayKitAvatar);
            if (bakeAxisConversion && !imp.bakeAxisConversion)
            {
                imp.bakeAxisConversion = true;
                dirty = true;
            }
            if (imp.animationCompression != ModelImporterAnimationCompression.Off)
            {
                imp.animationCompression = ModelImporterAnimationCompression.Off;
                dirty = true;
            }

            var defaults = imp.defaultClipAnimations;
            if (defaults != null && defaults.Length > 0)
            {
                var targetSpecs = new List<(string name, string takeName, float first, float last, bool loopTime, bool hasDur)>(defaults.Length + (extraSlices?.Length ?? 0));
                var defaultsByName = new Dictionary<string, ModelImporterClipAnimation>(System.StringComparer.OrdinalIgnoreCase);

                for (int i = 0; i < defaults.Length; i++)
                {
                    var def = defaults[i];
                    string normalizedName = ExtractKayKitClipName(def.name);
                    defaultsByName[normalizedName] = def;
                    bool hasDur = def.lastFrame > def.firstFrame + 0.01f;
                    targetSpecs.Add((normalizedName, def.takeName, def.firstFrame, def.lastFrame, loopingClipNames.Contains(normalizedName), hasDur));
                }

                if (extraSlices != null)
                {
                    for (int s = 0; s < extraSlices.Length; s++)
                    {
                        var sl = extraSlices[s];
                        if (!defaultsByName.TryGetValue(sl.sourceClipName, out var srcDef)) continue;
                        float clampedFirst = Mathf.Clamp(sl.first, srcDef.firstFrame, srcDef.lastFrame - 2f);
                        float clampedLast = Mathf.Clamp(sl.last, clampedFirst + 1f, srcDef.lastFrame);
                        targetSpecs.Add((sl.sliceName, srcDef.takeName, clampedFirst, clampedLast, sl.loopTime, true));
                    }
                }

                bool needsClipUpdate = imp.clipAnimations == null || imp.clipAnimations.Length != targetSpecs.Count;
                if (!needsClipUpdate)
                {
                    for (int i = 0; i < targetSpecs.Count; i++)
                    {
                        var existing = imp.clipAnimations[i];
                        var sp = targetSpecs[i];
                        if (sp.hasDur && !IsRootLockedClipMatching(existing, sp.name, sp.first, sp.last, sp.loopTime, keepOriginalOrientation))
                        {
                            needsClipUpdate = true;
                            break;
                        }
                    }
                }

                if (needsClipUpdate)
                {
                    var clips = new ModelImporterClipAnimation[targetSpecs.Count];
                    for (int i = 0; i < targetSpecs.Count; i++)
                    {
                        var sp = targetSpecs[i];
                        var clip = new ModelImporterClipAnimation
                        {
                            name = sp.name,
                            takeName = sp.takeName
                        };
                        if (sp.hasDur)
                        {
                            ApplyLockedRootSettings(clip, sp.first, sp.last, sp.loopTime, keepOriginalOrientation);
                        }
                        else
                        {
                            clip.firstFrame = sp.first;
                            clip.lastFrame = sp.last;
                        }
                        clips[i] = clip;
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

        private static void ConfigureSingleKevinClip(string fbxPath, Avatar kevinAvatar, bool loopTime)
        {
            if (!File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", fbxPath)))) return;
            if (AssetImporter.GetAtPath(fbxPath) is not ModelImporter imp) return;

            bool dirty = EnsureHumanoidAvatarSetup(imp, kevinAvatar);
            if (imp.animationCompression != ModelImporterAnimationCompression.Off)
            {
                imp.animationCompression = ModelImporterAnimationCompression.Off;
                dirty = true;
            }

            var defaults = imp.defaultClipAnimations;
            if (defaults != null && defaults.Length > 0)
            {
                float firstFrame = 0f;
                float lastFrame = defaults[0].lastFrame;
                bool needsClipUpdate = imp.clipAnimations == null
                    || imp.clipAnimations.Length != 1
                    || !IsRootLockedClipMatching(imp.clipAnimations[0], imp.clipAnimations[0].name, firstFrame, lastFrame, loopTime);

                if (needsClipUpdate)
                {
                    var clip = defaults[0];
                    ApplyLockedRootSettings(clip, firstFrame, lastFrame, loopTime);
                    imp.clipAnimations = new[] { clip };
                    dirty = true;
                }
            }

            if (dirty)
            {
                imp.SaveAndReimport();
            }
        }

        private static void ConfigureMultiClipKevinFbx(
            string fbxPath,
            Avatar kevinAvatar,
            (string name, float first, float last, bool loopTime)[] specs)
        {
            if (!File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", fbxPath)))) return;
            if (AssetImporter.GetAtPath(fbxPath) is not ModelImporter imp) return;

            bool dirty = EnsureHumanoidAvatarSetup(imp, kevinAvatar);
            if (imp.animationCompression != ModelImporterAnimationCompression.Off)
            {
                imp.animationCompression = ModelImporterAnimationCompression.Off;
                dirty = true;
            }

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
                        float clampedFirst = Mathf.Min(specs[i].first, Mathf.Max(0f, maxFrame - 2f));
                        float clampedLast = Mathf.Min(specs[i].last, maxFrame);
                        if (!IsRootLockedClipMatching(imp.clipAnimations[i], specs[i].name, clampedFirst, clampedLast, specs[i].loopTime))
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
                        float clampedFirst = Mathf.Min(specs[i].first, Mathf.Max(0f, maxFrame - 2f));
                        float clampedLast = Mathf.Min(specs[i].last, maxFrame);
                        var clip = new ModelImporterClipAnimation
                        {
                            name = specs[i].name,
                            takeName = takeName
                        };
                        ApplyLockedRootSettings(clip, clampedFirst, clampedLast, specs[i].loopTime);
                        clips[i] = clip;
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

        private static void ConfigureSingleDoubleLClip(
            string fbxPath,
            Avatar doubleLAvatar,
            float firstFrame,
            float lastFrame,
            bool loopTime)
        {
            if (!File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", fbxPath)))) return;
            if (AssetImporter.GetAtPath(fbxPath) is not ModelImporter imp) return;

            bool dirty = EnsureHumanoidAvatarSetup(imp, doubleLAvatar);
            if (imp.animationCompression != ModelImporterAnimationCompression.Off)
            {
                imp.animationCompression = ModelImporterAnimationCompression.Off;
                dirty = true;
            }

            var defaults = imp.defaultClipAnimations;
            if (defaults != null && defaults.Length > 0)
            {
                float clampedFirst = Mathf.Clamp(firstFrame, 0f, Mathf.Max(0f, defaults[0].lastFrame - 2f));
                float clampedLast = Mathf.Clamp(lastFrame, clampedFirst + 2f, defaults[0].lastFrame);
                bool needsClipUpdate = imp.clipAnimations == null
                    || imp.clipAnimations.Length != 1
                    || !IsRootLockedClipMatching(imp.clipAnimations[0], imp.clipAnimations[0].name, clampedFirst, clampedLast, loopTime);

                if (needsClipUpdate)
                {
                    var clip = defaults[0];
                    ApplyLockedRootSettings(clip, clampedFirst, clampedLast, loopTime);
                    imp.clipAnimations = new[] { clip };
                    dirty = true;
                }
            }

            if (dirty)
            {
                imp.SaveAndReimport();
            }
        }

        private static void ConfigureMultiClipDoubleLFbx(
            string fbxPath,
            Avatar doubleLAvatar,
            (string name, float first, float last, bool loopTime)[] specs)
        {
            if (!File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", fbxPath)))) return;
            if (AssetImporter.GetAtPath(fbxPath) is not ModelImporter imp) return;

            bool dirty = EnsureHumanoidAvatarSetup(imp, doubleLAvatar);
            if (imp.animationCompression != ModelImporterAnimationCompression.Off)
            {
                imp.animationCompression = ModelImporterAnimationCompression.Off;
                dirty = true;
            }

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
                        float clampedLast = Mathf.Min(specs[i].last, maxFrame);
                        if (!IsRootLockedClipMatching(imp.clipAnimations[i], specs[i].name, specs[i].first, clampedLast, specs[i].loopTime))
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
                        var clip = new ModelImporterClipAnimation
                        {
                            name = specs[i].name,
                            takeName = takeName
                        };
                        ApplyLockedRootSettings(clip, specs[i].first, Mathf.Min(specs[i].last, maxFrame), specs[i].loopTime);
                        clips[i] = clip;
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

        private static bool IsRootLockedClipMatching(
            ModelImporterClipAnimation existing,
            string expectedName,
            float expectedFirst,
            float expectedLast,
            bool expectedLoop,
            bool expectedKeepOriginalOrientation = true)
        {
            return string.Equals(existing.name, expectedName, System.StringComparison.Ordinal)
                && existing.loopTime == expectedLoop
                && existing.lockRootPositionXZ
                && existing.lockRootHeightY
                && existing.lockRootRotation
                && existing.heightFromFeet
                && !existing.keepOriginalPositionY
                && !existing.keepOriginalPositionXZ
                && existing.keepOriginalOrientation == expectedKeepOriginalOrientation
                && Mathf.Abs(existing.firstFrame - expectedFirst) <= 0.5f
                && Mathf.Abs(existing.lastFrame - expectedLast) <= 0.5f;
        }

        private static void ApplyLockedRootSettings(
            ModelImporterClipAnimation clip,
            float firstFrame,
            float lastFrame,
            bool loopTime,
            bool keepOriginalOrientation = true)
        {
            clip.firstFrame = firstFrame;
            clip.lastFrame = lastFrame;
            clip.loopTime = loopTime;
            clip.lockRootPositionXZ = true;
            clip.lockRootHeightY = true;
            clip.lockRootRotation = true;
            clip.heightFromFeet = true;
            clip.keepOriginalPositionY = false;
            clip.keepOriginalPositionXZ = false;
            clip.keepOriginalOrientation = keepOriginalOrientation;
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
            AnimatorState strafeRunState,
            AnimatorState idleState,
            AnimatorState idleGreatSwordState,
            AnimatorState idleMageState,
            AnimatorState idleBowState,
            int weaponKind,
            bool filterNotCharged,
            float recoverExitTime0,
            float recoverExitTime1,
            float recoverExitTime2,
            AnimatorState atkRecover1 = null,
            bool atk2HasBuiltInRecover = false)
        {
            AddWeaponComboAnyTransition(sm, atk0, weaponKind, comboIdx: 0, canTransitionToSelf: true, filterNotCharged);
            AddWeaponComboAnyTransition(sm, atk1, weaponKind, comboIdx: 1, canTransitionToSelf: false, filterNotCharged);
            AddWeaponComboAnyTransition(sm, atk2, weaponKind, comboIdx: 2, canTransitionToSelf: false, filterNotCharged);

            AddWeaponComboChainTransition(atk0, atk1, weaponKind, comboIdx: 1, duration: 0.10f, filterNotCharged);
            AddWeaponComboChainTransition(atk1, atk2, weaponKind, comboIdx: 2, duration: 0.10f, filterNotCharged);
            AddWeaponComboChainTransition(atk2, atk0, weaponKind, comboIdx: 0, duration: 0.10f, filterNotCharged);

            AddMoveTransitions(atk0, runState, strafeRunState, hasExitTime: false, exitTime: 0f, duration: 0.12f, AnimatorConditionMode.IfNot, 0f, "IsAttacking");
            AddMoveTransitions(atk1, runState, strafeRunState, hasExitTime: false, exitTime: 0f, duration: 0.12f, AnimatorConditionMode.IfNot, 0f, "IsAttacking");
            AddMoveTransitions(atk2, runState, strafeRunState, hasExitTime: false, exitTime: 0f, duration: 0.12f, AnimatorConditionMode.IfNot, 0f, "IsAttacking");

            var r0 = atk0.AddTransition(atkRecover);
            r0.hasExitTime = true;
            r0.exitTime = recoverExitTime0;
            r0.duration = 0.16f;

            var recoverTarget1 = atkRecover1 ?? atkRecover;
            var r1 = atk1.AddTransition(recoverTarget1);
            r1.hasExitTime = true;
            r1.exitTime = recoverExitTime1;
            r1.duration = 0.16f;

            var idleTarget = weaponKind == 1 ? idleGreatSwordState : (weaponKind == 2 ? idleMageState : (weaponKind == 3 ? idleBowState : idleState));
            if (atk2HasBuiltInRecover)
            {
                var atk2ToIdle = atk2.AddTransition(idleTarget);
                atk2ToIdle.hasExitTime = true;
                atk2ToIdle.exitTime = 0.90f;
                atk2ToIdle.duration = 0.22f;
            }
            else
            {
                var r2 = atk2.AddTransition(atkRecover);
                r2.hasExitTime = true;
                r2.exitTime = recoverExitTime2;
                r2.duration = 0.12f;
            }

            foreach (var rec in atkRecover1 != null ? new[] { atkRecover, atkRecover1 } : new[] { atkRecover })
            {
                AddMoveTransitions(rec, runState, strafeRunState, hasExitTime: false, exitTime: 0f, duration: 0.16f);

                var recoverToIdle = rec.AddTransition(idleTarget);
                recoverToIdle.hasExitTime = true;
                recoverToIdle.exitTime = 0.92f;
                recoverToIdle.duration = 0.24f;
            }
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

        private static void AddMoveTransitions(
            AnimatorState src,
            AnimatorState runState,
            AnimatorState strafeRunState,
            bool hasExitTime,
            float exitTime,
            float duration,
            AnimatorConditionMode? extraMode = null,
            float extraThreshold = 0f,
            string extraParam = null)
        {
            var toRun = src.AddTransition(runState);
            toRun.hasExitTime = hasExitTime;
            toRun.exitTime = exitTime;
            toRun.duration = duration;
            toRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");
            toRun.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsLockedOn");
            if (extraMode.HasValue && !string.IsNullOrEmpty(extraParam))
            {
                toRun.AddCondition(extraMode.Value, extraThreshold, extraParam);
            }

            var toStrafe = src.AddTransition(strafeRunState);
            toStrafe.hasExitTime = hasExitTime;
            toStrafe.exitTime = exitTime;
            toStrafe.duration = duration;
            toStrafe.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");
            toStrafe.AddCondition(AnimatorConditionMode.If, 0f, "IsLockedOn");
            if (extraMode.HasValue && !string.IsNullOrEmpty(extraParam))
            {
                toStrafe.AddCondition(extraMode.Value, extraThreshold, extraParam);
            }
        }

        private static void AddReturnToIdleTransitions(
            AnimatorState src,
            AnimatorState idleState,
            AnimatorState idleGreatSwordState,
            AnimatorState idleMageState,
            AnimatorState idleBowState,
            bool hasExitTime,
            float exitTime,
            float duration,
            AnimatorConditionMode? extraMode = null,
            float extraThreshold = 0f,
            string extraParam = null)
        {
            var targets = new (AnimatorState state, int kind)[]
            {
                (idleState, 0),
                (idleGreatSwordState, 1),
                (idleMageState, 2),
                (idleBowState, 3)
            };
            foreach (var target in targets)
            {
                var tr = src.AddTransition(target.state);
                tr.hasExitTime = hasExitTime;
                tr.exitTime = exitTime;
                tr.duration = duration;
                tr.AddCondition(AnimatorConditionMode.Equals, target.kind, "WeaponKind");
                if (extraMode.HasValue && !string.IsNullOrEmpty(extraParam))
                {
                    tr.AddCondition(extraMode.Value, extraThreshold, extraParam);
                }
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

        private static AnimationClip EnsureChibiGuardClip(
            string path,
            string clipName,
            float duration,
            bool loop,
            bool isTwoHanded,
            bool isImpact)
        {
            EnsureFolder("Assets/Art/04_Animations", "Combat");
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
            var allMuscles = HumanTrait.MuscleName;

            void SetMuscleCurve(string muscleName, params (float t, float v)[] keys)
            {
                if (System.Array.IndexOf(allMuscles, muscleName) < 0)
                {
                    throw new System.InvalidOperationException($"Unknown Humanoid muscle '{muscleName}' for {clipName}.");
                }
                var kfs = new Keyframe[keys.Length];
                for (int i = 0; i < keys.Length; i++) kfs[i] = new Keyframe(keys[i].t, keys[i].v);
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), muscleName), new AnimationCurve(kfs));
            }

            void SetHoldOrPulse(string muscleName, float baseVal, float midDelta, float impactVal)
            {
                if (isImpact)
                {
                    float impactT = Mathf.Clamp(duration * 0.27f, 0.06f, 0.12f);
                    SetMuscleCurve(muscleName, (0f, baseVal), (impactT, impactVal), (duration, baseVal));
                }
                else
                {
                    SetMuscleCurve(muscleName, (0f, baseVal), (duration * 0.5f, baseVal + midDelta), (duration, baseVal));
                }
            }

            if (isTwoHanded)
            {
                // 2H Chibi Guard: pommel stays waist/chest-low; blade points diagonally UP & FORWARD-LEFT clear of head.
                SetHoldOrPulse("Spine Front-Back", 0.10f, 0.02f, -0.20f);
                SetHoldOrPulse("Spine Twist Left-Right", -0.14f, 0f, -0.06f);
                SetHoldOrPulse("Chest Front-Back", 0.06f, 0.02f, -0.22f);
                SetHoldOrPulse("Chest Twist Left-Right", -0.12f, 0f, -0.04f);
                SetHoldOrPulse("Neck Nod Down-Up", 0.04f, 0f, -0.10f);
                SetHoldOrPulse("Head Turn Left-Right", 0.22f, 0f, 0.14f);

                SetHoldOrPulse("Right Shoulder Down-Up", 0.08f, 0.01f, 0.12f);
                SetHoldOrPulse("Right Shoulder Front-Back", 0.30f, 0.01f, 0.18f);
                SetHoldOrPulse("Right Arm Down-Up", 0.05f, 0.02f, 0.14f);
                SetHoldOrPulse("Right Arm Front-Back", 0.64f, 0.02f, 0.44f);
                SetHoldOrPulse("Right Arm Twist In-Out", 0.16f, 0f, 0.08f);
                SetHoldOrPulse("Right Forearm Stretch", 0.36f, 0.02f, 0.14f);
                SetHoldOrPulse("Right Forearm Twist In-Out", -0.16f, 0f, -0.10f);
                SetHoldOrPulse("Right Hand Down-Up", -0.04f, 0f, 0.10f);
                SetHoldOrPulse("Right Hand In-Out", -0.14f, 0f, -0.08f);

                SetHoldOrPulse("Left Shoulder Front-Back", 0.28f, 0.01f, 0.16f);
                SetHoldOrPulse("Left Arm Down-Up", -0.10f, 0.02f, 0.02f);
                SetHoldOrPulse("Left Arm Front-Back", 0.56f, 0.02f, 0.38f);
                SetHoldOrPulse("Left Arm Twist In-Out", 0.08f, 0f, 0.04f);
                SetHoldOrPulse("Left Forearm Stretch", 0.32f, 0.02f, 0.16f);
                SetHoldOrPulse("Left Forearm Twist In-Out", 0.0f, 0f, 0f);
                SetHoldOrPulse("Left Hand Down-Up", 0.0f, 0f, 0.06f);
                SetHoldOrPulse("Left Hand In-Out", 0.0f, 0f, 0f);
            }
            else
            {
                // 1H Chibi Guard: sword extended cleanly in front of chest/shoulder with natural neutral wrist.
                SetHoldOrPulse("Spine Front-Back", 0.08f, 0.02f, -0.16f);
                SetHoldOrPulse("Spine Twist Left-Right", -0.18f, 0f, -0.08f);
                SetHoldOrPulse("Chest Front-Back", 0.05f, 0.02f, -0.18f);
                SetHoldOrPulse("Chest Twist Left-Right", -0.15f, 0f, -0.06f);
                SetHoldOrPulse("Neck Nod Down-Up", 0.03f, 0f, -0.08f);
                SetHoldOrPulse("Head Turn Left-Right", 0.24f, 0f, 0.16f);

                SetHoldOrPulse("Right Shoulder Down-Up", 0.06f, 0.01f, 0.10f);
                SetHoldOrPulse("Right Shoulder Front-Back", 0.26f, 0.01f, 0.14f);
                SetHoldOrPulse("Right Arm Down-Up", 0.10f, 0.02f, 0.18f);
                SetHoldOrPulse("Right Arm Front-Back", 0.58f, 0.02f, 0.36f);
                SetHoldOrPulse("Right Arm Twist In-Out", 0.28f, 0f, 0.18f);
                SetHoldOrPulse("Right Forearm Stretch", 0.26f, 0.02f, 0.02f);
                SetHoldOrPulse("Right Forearm Twist In-Out", 0.08f, 0f, 0.04f);
                SetHoldOrPulse("Right Hand Down-Up", 0.04f, 0f, 0.12f);
                SetHoldOrPulse("Right Hand In-Out", -0.12f, 0f, -0.08f);

                SetHoldOrPulse("Left Shoulder Front-Back", 0.14f, 0.01f, 0.04f);
                SetHoldOrPulse("Left Arm Down-Up", -0.22f, 0.02f, -0.12f);
                SetHoldOrPulse("Left Arm Front-Back", 0.32f, 0.02f, 0.16f);
                SetHoldOrPulse("Left Arm Twist In-Out", 0.15f, 0f, 0.08f);
                SetHoldOrPulse("Left Forearm Stretch", 0.12f, 0.02f, 0.02f);
                SetHoldOrPulse("Left Forearm Twist In-Out", 0.0f, 0f, 0f);
                SetHoldOrPulse("Left Hand Down-Up", 0.0f, 0f, 0f);
                SetHoldOrPulse("Left Hand In-Out", 0.0f, 0f, 0f);
            }

            // Curled natural weapon grip on fingers (resolves exact HumanTrait finger muscle names across Unity versions)
            ApplyCurledFingerCurves(clip, duration);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            settings.stopTime = duration;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            EditorUtility.SetDirty(clip);
            AssetDatabase.SaveAssets();
            return clip;
        }

        private static void EnsureGreatswordChargeClips(
            AnimationClip idleClip,
            AnimationClip chargedClip,
            out AnimationClip windupClip,
            out AnimationClip holdClip)
        {
            EnsureFolder("Assets/Art/04_Animations", "Combat");

            windupClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AFAssetPaths.AnimGreatswordChargeWindupClip);
            if (windupClip == null)
            {
                windupClip = new AnimationClip();
                AssetDatabase.CreateAsset(windupClip, AFAssetPaths.AnimGreatswordChargeWindupClip);
            }
            else
            {
                windupClip.ClearCurves();
            }
            windupClip.name = "Anim_GreatswordChargeWindup";

            holdClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AFAssetPaths.AnimGreatswordChargeHoldClip);
            if (holdClip == null)
            {
                holdClip = new AnimationClip();
                AssetDatabase.CreateAsset(holdClip, AFAssetPaths.AnimGreatswordChargeHoldClip);
            }
            else
            {
                holdClip.ClearCurves();
            }
            holdClip.name = "Anim_GreatswordChargeHold";

            string[] upperPrefixes =
            {
                "Spine", "Chest", "UpperChest", "Neck", "Head",
                "Left Shoulder", "Left Arm", "Left Forearm", "Left Hand",
                "Right Shoulder", "Right Arm", "Right Forearm", "Right Hand"
            };

            static bool IsUpperBodyMuscle(string muscleName, string[] prefixes)
            {
                for (int p = 0; p < prefixes.Length; p++)
                {
                    if (muscleName.StartsWith(prefixes[p], System.StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
                return false;
            }

            static float SampleClipMuscleAtTime(AnimationClip src, string muscleName, float timeSec)
            {
                if (src == null) return 0f;
                var binding = EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), muscleName);
                var curve = AnimationUtility.GetEditorCurve(src, binding);
                return curve != null ? curve.Evaluate(timeSec) : 0f;
            }

            static float GetTremorAmplitude(string muscleName)
            {
                if (muscleName.StartsWith("Right Arm", System.StringComparison.Ordinal) || muscleName.StartsWith("Right Forearm", System.StringComparison.Ordinal)) return 0.010f;
                if (muscleName.StartsWith("Right Hand", System.StringComparison.Ordinal) || muscleName.StartsWith("Right Shoulder", System.StringComparison.Ordinal)) return 0.008f;
                if (muscleName.StartsWith("Left ", System.StringComparison.Ordinal)) return 0.005f;
                if (muscleName.StartsWith("Spine", System.StringComparison.Ordinal) || muscleName.StartsWith("Chest", System.StringComparison.Ordinal) || muscleName.StartsWith("UpperChest", System.StringComparison.Ordinal)) return 0.004f;
                return 0.002f;
            }

            const float windupDuration = 1.0f;
            const float holdDuration = 0.36f;
            float[] holdTimes = { 0.00f, 0.06f, 0.12f, 0.18f, 0.24f, 0.30f, 0.36f };
            float targetSampleTime = chargedClip != null ? Mathf.Min(0.50f, chargedClip.length * 0.45f) : 0f;
            float[][] patterns =
            {
                new[] { 0f, 1.00f, -0.85f, 0.95f, -1.00f, 0.75f, 0f },
                new[] { 0f, -0.85f, 1.00f, -0.90f, 0.85f, -1.00f, 0f },
                new[] { 0f, 0.75f, 1.00f, -0.95f, -0.80f, 0.90f, 0f }
            };

            int muscleIdx = 0;
            foreach (string muscleName in HumanTrait.MuscleName)
            {
                if (!IsUpperBodyMuscle(muscleName, upperPrefixes)) continue;

                float idleVal = SampleClipMuscleAtTime(idleClip, muscleName, 0f);
                float targetVal = SampleClipMuscleAtTime(chargedClip, muscleName, targetSampleTime);

                var windupKfs = new[]
                {
                    new Keyframe(0.0f, idleVal, 0f, 0.45f * (targetVal - idleVal)),
                    new Keyframe(0.5f, Mathf.Lerp(idleVal, targetVal, 0.48f)),
                    new Keyframe(windupDuration, targetVal, 0.35f * (targetVal - idleVal), 0f)
                };
                var windupCurve = new AnimationCurve(windupKfs);
                AnimationUtility.SetEditorCurve(windupClip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), muscleName), windupCurve);

                float amp = GetTremorAmplitude(muscleName);
                float[] pat = patterns[muscleIdx % patterns.Length];
                var holdKfs = new Keyframe[holdTimes.Length];
                for (int i = 0; i < holdTimes.Length; i++)
                {
                    holdKfs[i] = new Keyframe(holdTimes[i], Mathf.Clamp(targetVal + amp * pat[i], -1f, 1f));
                }
                var holdCurve = new AnimationCurve(holdKfs);
                for (int i = 0; i < holdKfs.Length; i++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(holdCurve, i, AnimationUtility.TangentMode.Auto);
                    AnimationUtility.SetKeyRightTangentMode(holdCurve, i, AnimationUtility.TangentMode.Auto);
                }
                AnimationUtility.SetEditorCurve(holdClip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), muscleName), holdCurve);
                muscleIdx++;
            }

            var windupSettings = AnimationUtility.GetAnimationClipSettings(windupClip);
            windupSettings.loopTime = false;
            windupSettings.stopTime = windupDuration;
            AnimationUtility.SetAnimationClipSettings(windupClip, windupSettings);

            var holdSettings = AnimationUtility.GetAnimationClipSettings(holdClip);
            holdSettings.loopTime = true;
            holdSettings.stopTime = holdDuration;
            AnimationUtility.SetAnimationClipSettings(holdClip, holdSettings);

            EditorUtility.SetDirty(windupClip);
            EditorUtility.SetDirty(holdClip);
            AssetDatabase.SaveAssets();
        }

        private static AnimationClip EnsureChibiFingerGripClip()
        {
            EnsureFolder("Assets/Art/04_Animations", "Combat");
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AFAssetPaths.AnimChibiFingerGripClip);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, AFAssetPaths.AnimChibiFingerGripClip);
            }
            else
            {
                clip.ClearCurves();
            }

            clip.name = "Anim_ChibiFingerGrip";
            const float dur = 0.5f;
            ApplyCurledFingerCurves(clip, dur);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            settings.stopTime = dur;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            EditorUtility.SetDirty(clip);
            AssetDatabase.SaveAssets();
            return clip;
        }

        private static void ApplyCurledFingerCurves(AnimationClip clip, float duration)
        {
            foreach (string muscleName in HumanTrait.MuscleName)
            {
                bool isFinger = muscleName.Contains("Index")
                                || muscleName.Contains("Middle")
                                || muscleName.Contains("Ring")
                                || muscleName.Contains("Little")
                                || muscleName.Contains("Thumb");
                if (!isFinger) continue;

                float? val = null;
                if (muscleName.Contains("Stretched"))
                {
                    val = muscleName.Contains("Thumb") ? -0.35f : -0.72f;
                }
                else if (muscleName.Contains("Thumb") && muscleName.Contains("Spread"))
                {
                    val = 0.25f;
                }

                if (val.HasValue)
                {
                    var curve = new AnimationCurve(new Keyframe(0f, val.Value), new Keyframe(duration, val.Value));
                    AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), muscleName), curve);
                }
            }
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
            AnimatorState strafeRunState,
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

            AddMoveTransitions(atkState, runState, strafeRunState, hasExitTime: false, exitTime: 0f, duration: 0.12f, AnimatorConditionMode.IfNot, 0f, "IsAttacking");

            var toIdle = atkState.AddTransition(idleState);
            toIdle.hasExitTime = true;
            toIdle.exitTime = idleExitTime;
            toIdle.duration = 0.22f;
        }

        private static AnimationClip LoadKayKitClip(string fbxPath, string preferredName)
        {
            var clip = LoadFbxClip(fbxPath, preferredName, strict: true);
            if (clip == null)
            {
                Debug.LogWarning($"[HumanoidControllerBuilder] Missing KayKit clip '{preferredName}' inside '{fbxPath}'.");
            }
            return clip;
        }

        private static AnimationClip LoadUal2Clip(string preferredName)
        {
            var clip = LoadFbxClip(AFAssetPaths.Ual2StandardFbx, preferredName, strict: true);
            if (clip == null)
            {
                Debug.LogWarning($"[HumanoidControllerBuilder] Missing UAL2 clip '{preferredName}' inside '{AFAssetPaths.Ual2StandardFbx}'.");
            }
            return clip;
        }

        private static AnimationClip LoadFbxClip(string fbxPath, string preferredName, bool strict = false)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            if (assets == null) return null;

            AnimationClip fallback = null;
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is AnimationClip clip && !clip.name.StartsWith("__preview__", System.StringComparison.Ordinal))
                {
                    if (fallback == null) fallback = clip;
                    if (!string.IsNullOrEmpty(preferredName)
                        && (string.Equals(clip.name, preferredName, System.StringComparison.OrdinalIgnoreCase)
                            || clip.name.EndsWith("|" + preferredName, System.StringComparison.OrdinalIgnoreCase)))
                    {
                        return clip;
                    }
                }
            }
            return strict && !string.IsNullOrEmpty(preferredName) ? null : fallback;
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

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
        private const string HaonAnimRoot = "Assets/Haons SD series Pack/Animation";
        private const string KnightRoot = "Assets/Knight";

        public static RuntimeAnimatorController EnsureController()
        {
            EnsureFolder("Assets/_Project", "Animations");
            EnsureKnightMixamoAssetsConfigured();

            // Fallback procedural clips
            var fallbackIdle = CreateOrUpdateClip("Anim_Idle", 1.2f, loop: true, yOffsetPeak: 0.02f);
            var fallbackRun = CreateOrUpdateClip("Anim_Run", 0.5f, loop: true, yOffsetPeak: 0.06f);
            var fallbackAttack = CreateOrUpdateClip("Anim_Attack", 0.35f, loop: false, yOffsetPeak: -0.04f);
            var fallbackParry = CreateOrUpdateClip("Anim_Parry", 0.4f, loop: true, yOffsetPeak: -0.03f);
            var fallbackDodge = CreateOrUpdateClip("Anim_Dodge", 0.35f, loop: false, yOffsetPeak: -0.10f);
            var fallbackDeath = CreateOrUpdateClip("Anim_Death", 0.6f, loop: false, yOffsetPeak: -0.65f);

            // Real Haon SD Humanoid AnimationClips
            var idleClip = LoadFbxClip($"{HaonAnimRoot}/Common/StandA.FBX", "StandA@loop") ?? fallbackIdle;
            var runClip = LoadFbxClip($"{HaonAnimRoot}/Common/RunA_Front.FBX", "RunA_front@loop") ?? fallbackRun;

            var wtdA1 = LoadFbxClip($"{HaonAnimRoot}/WeaponMaster Twin dagger(WTD)/WTD_AttackA np.FBX", "WTD_AttackA1 np") ?? fallbackAttack;
            var wtdA2 = LoadFbxClip($"{HaonAnimRoot}/WeaponMaster Twin dagger(WTD)/WTD_AttackA np.FBX", "WTD_AttackA2 np") ?? wtdA1;
            var wtdA3 = LoadFbxClip($"{HaonAnimRoot}/WeaponMaster Twin dagger(WTD)/WTD_AttackA np.FBX", "WTD_AttackA3 np") ?? wtdA1;

            var wgsA1 = LoadFbxClip($"{HaonAnimRoot}/WeaponMaster Greatsword(WGS)/WGS_AttackA_set.FBX", "WGS_attackA1") ?? fallbackAttack;
            var wgsA2 = LoadFbxClip($"{HaonAnimRoot}/WeaponMaster Greatsword(WGS)/WGS_AttackA_set.FBX", "WGS_attackA2") ?? wgsA1;
            var wgsA3Haon = LoadFbxClip($"{HaonAnimRoot}/WeaponMaster Greatsword(WGS)/WGS_AttackA_set.FBX", "WGS_attackA3") ?? wgsA1;

            // Mixamo clips from Assets/Knight/
            var dodgeClip = LoadFbxClip($"{KnightRoot}/dodge.fbx", null)
                            ?? LoadFbxClip($"{HaonAnimRoot}/Action Adventure(Adv)/Jump_One-cycle-Type(root).FBX", "Jump_Small root")
                            ?? fallbackDodge;
            var parryClip = LoadFbxClip($"{KnightRoot}/textures@Blocking.fbx", null)
                            ?? LoadFbxClip($"{HaonAnimRoot}/Common/StandB.FBX", "StandB@Loop")
                            ?? fallbackParry;
            var deathClip = LoadFbxClip($"{KnightRoot}/textures@Standing Death Left 01.fbx", null) ?? fallbackDeath;
            var drinkClip = LoadFbxClip($"{KnightRoot}/textures@Drinking.fbx", null) ?? idleClip;
            var heavyFinisherClip = LoadFbxClip($"{KnightRoot}/textures@Heavy Weapon Swing.fbx", null) ?? wgsA3Haon;
            var fishingCastClip = LoadFbxClip($"{KnightRoot}/textures@Fishing Cast.fbx", null) ?? wtdA1;
            var fishingIdleClip = LoadFbxClip($"{KnightRoot}/textures@Fishing Idle.fbx", null) ?? idleClip;
            var lifePickClip = LoadFbxClip($"{KnightRoot}/textures@Pick .fbx", null) ?? wtdA1;
            var lifeMineChopClip = LoadFbxClip($"{KnightRoot}/textures@Standing Melee Attack Downward.fbx", null) ?? heavyFinisherClip;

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

            var sm = controller.layers[0].stateMachine;

            var idleState = sm.AddState("Idle", new Vector3(260, 40, 0));
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            var runState = sm.AddState("Run", new Vector3(540, 40, 0));
            runState.motion = runClip;

            var parryState = sm.AddState("Parry", new Vector3(540, 150, 0));
            parryState.motion = parryClip;

            var dodgeState = sm.AddState("Dodge", new Vector3(260, 260, 0));
            dodgeState.motion = dodgeClip;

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

            // Greatsword Attacks (combo 0, 1, 2)
            var atkHeavy0 = sm.AddState("AttackHeavy0", new Vector3(40, 450, 0));
            atkHeavy0.motion = wgsA1;
            var atkHeavy1 = sm.AddState("AttackHeavy1", new Vector3(260, 450, 0));
            atkHeavy1.motion = wgsA2;
            var atkHeavy2 = sm.AddState("AttackHeavy2", new Vector3(480, 450, 0));
            atkHeavy2.motion = heavyFinisherClip;

            // Idle <-> Run
            var toRun = idleState.AddTransition(runState);
            toRun.hasExitTime = false;
            toRun.duration = 0.08f;
            toRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

            var toIdle = runState.AddTransition(idleState);
            toIdle.hasExitTime = false;
            toIdle.duration = 0.10f;
            toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "MoveSpeed");

            // Attack transitions
            AddAttackTransition(sm, atkLight0, idleState, weaponEquals: null, weaponNotEqual: 1, comboIdx: 0);
            AddAttackTransition(sm, atkLight1, idleState, weaponEquals: null, weaponNotEqual: 1, comboIdx: 1);
            AddAttackTransition(sm, atkLight2, idleState, weaponEquals: null, weaponNotEqual: 1, comboIdx: 2);
            AddAttackTransition(sm, atkHeavy0, idleState, weaponEquals: 1, weaponNotEqual: null, comboIdx: 0);
            AddAttackTransition(sm, atkHeavy1, idleState, weaponEquals: 1, weaponNotEqual: null, comboIdx: 1);
            AddAttackTransition(sm, atkHeavy2, idleState, weaponEquals: 1, weaponNotEqual: null, comboIdx: 2);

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

            // Dodge
            var anyToDodge = sm.AddAnyStateTransition(dodgeState);
            anyToDodge.hasExitTime = false;
            anyToDodge.duration = 0.04f;
            anyToDodge.canTransitionToSelf = false;
            anyToDodge.AddCondition(AnimatorConditionMode.If, 0f, "Dodge");

            var dodgeToIdle = dodgeState.AddTransition(idleState);
            dodgeToIdle.hasExitTime = true;
            dodgeToIdle.exitTime = 0.82f;
            dodgeToIdle.duration = 0.08f;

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
            string dodgePath = $"{KnightRoot}/dodge.fbx";
            string blockingPath = $"{KnightRoot}/textures@Blocking.fbx";
            if (!File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", dodgePath)))) return;

            Avatar sourceAvatar = LoadHumanoidAvatar(blockingPath);
            if (AssetImporter.GetAtPath(dodgePath) is ModelImporter dodgeImp)
            {
                bool dirty = false;
                if (!AssetDatabase.IsValidFolder($"{KnightRoot}/Textures"))
                {
                    AssetDatabase.CreateFolder(KnightRoot, "Textures");
                    dodgeImp.ExtractTextures($"{KnightRoot}/Textures");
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

                var defaults = dodgeImp.defaultClipAnimations;
                if (defaults != null && defaults.Length > 0 && (dodgeImp.clipAnimations == null || dodgeImp.clipAnimations.Length == 0 || !dodgeImp.clipAnimations[0].lockRootPositionXZ))
                {
                    for (int i = 0; i < defaults.Length; i++)
                    {
                        defaults[i].lockRootPositionXZ = true;
                        defaults[i].lockRootHeightY = true;
                        defaults[i].lockRootRotation = true;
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
            ConfigureLoopingClip($"{KnightRoot}/textures@Fishing Idle.fbx");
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

        private static Avatar LoadHumanoidAvatar(string fbxPath)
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
            int comboIdx)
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

            var back = atkState.AddTransition(idleState);
            back.hasExitTime = true;
            back.exitTime = 0.84f;
            back.duration = 0.08f;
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

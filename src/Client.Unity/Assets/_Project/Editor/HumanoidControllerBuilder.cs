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

            var idleClip = CreateOrUpdateClip("Anim_Idle", 1.2f, loop: true, yOffsetPeak: 0.02f);
            var runClip = CreateOrUpdateClip("Anim_Run", 0.5f, loop: true, yOffsetPeak: 0.06f);
            var attackClip = CreateOrUpdateClip("Anim_Attack", 0.35f, loop: false, yOffsetPeak: -0.04f);
            var parryClip = CreateOrUpdateClip("Anim_Parry", 0.4f, loop: true, yOffsetPeak: -0.03f);
            var dodgeClip = CreateOrUpdateClip("Anim_Dodge", 0.35f, loop: false, yOffsetPeak: -0.10f);
            var deathClip = CreateOrUpdateClip("Anim_Death", 0.6f, loop: false, yOffsetPeak: -0.65f);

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

            var sm = controller.layers[0].stateMachine;

            var idleState = sm.AddState("Idle", new Vector3(260, 40, 0));
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            var runState = sm.AddState("Run", new Vector3(520, 40, 0));
            runState.motion = runClip;

            var attackState = sm.AddState("Attack", new Vector3(260, 170, 0));
            attackState.motion = attackClip;

            var parryState = sm.AddState("Parry", new Vector3(520, 170, 0));
            parryState.motion = parryClip;

            var dodgeState = sm.AddState("Dodge", new Vector3(260, 270, 0));
            dodgeState.motion = dodgeClip;

            var deathState = sm.AddState("Death", new Vector3(520, 270, 0));
            deathState.motion = deathClip;

            // Idle <-> Run
            var toRun = idleState.AddTransition(runState);
            toRun.hasExitTime = false;
            toRun.duration = 0.1f;
            toRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "MoveSpeed");

            var toIdle = runState.AddTransition(idleState);
            toIdle.hasExitTime = false;
            toIdle.duration = 0.1f;
            toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "MoveSpeed");

            // Attack
            var anyToAttack = sm.AddAnyStateTransition(attackState);
            anyToAttack.hasExitTime = false;
            anyToAttack.duration = 0.05f;
            anyToAttack.canTransitionToSelf = false;
            anyToAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");

            var attackToIdle = attackState.AddTransition(idleState);
            attackToIdle.hasExitTime = true;
            attackToIdle.exitTime = 0.85f;
            attackToIdle.duration = 0.1f;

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
            dodgeToIdle.exitTime = 0.85f;
            dodgeToIdle.duration = 0.1f;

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

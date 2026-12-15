using System;
using System.Collections;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.UI;
using AF.Client.Visuals;
using AF.Shared.Enums;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AF.Client.Tests.PlayMode
{
    public class Milestone11VisualOverhaulPlayModeTests
    {
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (RpgMenuController.Instance != null)
            {
                RpgMenuController.Instance.SetOpen(false);
            }

            ClientRuntimeConfig.SaveShowGroundIndicator(true);
            ClientRuntimeConfig.SaveCameraSensitivity(ClientRuntimeConfig.DefaultCameraSensitivity);

            if (NetworkManager.Singleton != null)
            {
                if (NetworkManager.Singleton.IsListening)
                {
                    NetworkManager.Singleton.Shutdown();
                }
                UnityEngine.Object.DestroyImmediate(NetworkManager.Singleton.gameObject);
            }

            foreach (var objName in new[] { "AFUIRoot", "EventSystem", "AFAudioSfxHost", "GameSessionState", "AFCombatFeedbackManager" })
            {
                var obj = GameObject.Find(objName);
                if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
            }

            foreach (var sceneName in new[] { AFSceneNames.HomesteadScene, AFSceneNames.BossArenaScene })
            {
                var sc = SceneManager.GetSceneByName(sceneName);
                if (sc.IsValid() && sc.isLoaded)
                {
                    var clean = SceneManager.CreateScene("CleanAfterM11_" + Guid.NewGuid().ToString("N"));
                    SceneManager.SetActiveScene(clean);
                    var unloadOp = SceneManager.UnloadSceneAsync(sc);
                    while (unloadOp != null && !unloadOp.isDone) yield return null;
                }
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator HomesteadScene_SpawnsHaonChibiAvatar_SwapsWeaponsAndSkins_AndBuildsMobaHud()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.HomesteadScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            var solo = GameObject.Find("LocalSoloPlayer");
            Assert.IsNotNull(solo, "LocalSoloPlayer missing in HomesteadScene.");

            var haon = solo.GetComponent<HaonAvatarController>();
            Assert.IsNotNull(haon);
            Assert.IsNotNull(haon.ActiveAvatarRoot, "HaonAvatarRoot must spawn in PlayMode.");
            Assert.IsNotNull(haon.ActiveAnimator, "ActiveAnimator missing on HaonAvatarRoot.");
            Assert.IsTrue(haon.ActiveAnimator.isHuman, "Haon SD Animator must be Humanoid.");

            var legacyRig = solo.transform.Find("ModelSlot/ProceduralHeroRig");
            Assert.IsNotNull(legacyRig);
            Assert.IsFalse(legacyRig.gameObject.activeSelf, "ProceduralHeroRig should be hidden when Haon avatar is active.");

            var cosmetic = solo.GetComponent<PlayerCosmeticController>();
            Assert.IsNotNull(cosmetic);
            cosmetic.ApplySkinById("skin_royal_chef");
            yield return null;
            Assert.IsNotNull(haon.ActiveAvatarRoot, "HaonAvatarRoot must remain active after skin swap.");

            haon.SetWeaponArchetype(WeaponArchetype.HeavyGreatsword);
            haon.SetWeaponArchetype(WeaponArchetype.RangedBowStaff);
            haon.SetWeaponArchetype(WeaponArchetype.LightSword);

            var indicator = solo.GetComponent<GroundSkillIndicator>();
            Assert.IsNotNull(indicator);
            var indicatorVisual = solo.transform.Find("SkillIndicatorVisual");
            Assert.IsNotNull(indicatorVisual);
            ClientRuntimeConfig.SaveShowGroundIndicator(false);
            yield return null;
            Assert.IsFalse(indicatorVisual.gameObject.activeSelf, "GroundSkillIndicator must hide when disabled in settings.");
            ClientRuntimeConfig.SaveShowGroundIndicator(true);
            ClientRuntimeConfig.SaveCameraSensitivity(ClientRuntimeConfig.DefaultCameraSensitivity);
            yield return null;
            Assert.IsTrue(indicatorVisual.gameObject.activeSelf, "GroundSkillIndicator must show when enabled in settings.");

            var nameplate = solo.transform.Find("OverheadNameplate");
            Assert.IsNotNull(nameplate, "Player OverheadNameplate missing.");
            Assert.IsTrue(nameplate.gameObject.activeSelf, "Player OverheadNameplate must be visible in Solo mode.");
            Assert.IsNotNull(nameplate.Find("LevelBadge/LevelText"));
            Assert.IsNotNull(nameplate.Find("HpTrack/Seg_1"));

            Assert.IsNotNull(GameplayHudController.Instance);
            for (int i = 0; i < 6; i++)
            {
                Assert.IsNotNull(GameplayHudController.Instance.transform.Find($"HudRoot/ActionSkillBar/SkillSlot_{i}"), $"Missing SkillSlot_{i}");
            }

            Assert.IsNotNull(GameplayHudController.Instance.transform.Find("HudRoot/StatusFeedPanel/HeaderRow/OpenSkinButton"), "Missing OpenSkinButton on HUD.");
            Assert.IsNotNull(SkinSwitcherModalUI.Instance, "SkinSwitcherModalUI missing in HomesteadScene.");
            SkinSwitcherModalUI.Instance.SetOpen(true);
            yield return null;
            Assert.IsTrue(SkinSwitcherModalUI.Instance.IsOpen);
            Assert.IsNotNull(SkinSwitcherModalUI.Instance.transform.Find("SkinSwitcherModal/Window/SkinScroll/Viewport/Content/Skin_skin_chibi_knight"));

            Assert.IsTrue(GameSessionState.Instance.EquipSkinOffline("skin_chibi_knight", out string equipErr), equipErr);
            yield return null;
            Assert.IsNotNull(haon.ActiveAvatarRoot, "Knight avatar must spawn when equipping skin_chibi_knight.");
            Assert.IsTrue(haon.ActiveAnimator != null && haon.ActiveAnimator.isHuman, "Knight avatar must have a Humanoid Animator.");

            Assert.IsNotNull(SkinSwitcherModalUI.Instance.transform.Find("SkinSwitcherModal/Window/SkinScroll/Viewport/Content/Skin_skin_main_male"));
            Assert.IsTrue(GameSessionState.Instance.EquipSkinOffline("skin_main_male", out string maleEquipErr), maleEquipErr);
            yield return null;
            Assert.IsNotNull(haon.ActiveAvatarRoot, "Male modular avatar must spawn when equipping skin_main_male.");
            Assert.IsTrue(haon.ActiveAnimator != null && haon.ActiveAnimator.isHuman, "Male modular avatar must have a Humanoid Animator.");
            Assert.IsNotNull(haon.ActiveModularRig, "ModularCharacterRig must be initialized on skin_main_male.");
            Assert.AreEqual(7, haon.ActiveModularRig.DetectedSlotCount, "Male modular base must expose 7 body slots.");

            var maleRenderers = haon.ActiveAvatarRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            int basePartCount = 0;
            foreach (var smr in maleRenderers)
            {
                if (!smr.gameObject.name.StartsWith("base_", StringComparison.OrdinalIgnoreCase)) continue;
                basePartCount++;
                foreach (var mat in smr.sharedMaterials)
                {
                    Assert.IsNotNull(mat);
                    Assert.AreEqual("AF/StylizedToon", mat.shader.name, $"Expected AF/StylizedToon on {smr.name}.");
                    Assert.IsTrue(mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") != null, $"Missing _BaseMap on {smr.name}.");
                }
            }
            Assert.AreEqual(7, basePartCount, "Expected exactly 7 modular base_* SkinnedMeshRenderers.");

            var modularSection = SkinSwitcherModalUI.Instance.transform.Find("SkinSwitcherModal/Window/ModularDemoSection");
            Assert.IsNotNull(modularSection);
            Assert.IsTrue(modularSection.gameObject.activeSelf, "ModularDemoSection must be visible while skin_main_male is equipped.");
            Assert.IsNotNull(modularSection.Find("ArmorHeaderRow/EquipFullHeavyBtn"), "Missing EquipFullHeavyBtn.");
            Assert.IsNotNull(modularSection.Find("ArmorHeaderRow/UnequipHeavyBtn"), "Missing UnequipHeavyBtn.");
            foreach (var btnName in new[] { "HeavyArmorBtn_Head", "HeavyArmorBtn_Chest", "HeavyArmorBtn_Gloves", "HeavyArmorBtn_Pants", "HeavyArmorBtn_Boots" })
            {
                Assert.IsNotNull(modularSection.Find($"ArmorButtonRow/{btnName}"), $"Missing {btnName}.");
            }

            haon.ActiveModularRig.SetSlotVisible(ModularBodySlot.Torso, false);
            Assert.IsFalse(haon.ActiveModularRig.IsSlotVisible(ModularBodySlot.Torso));
            haon.ActiveModularRig.ResetAllSlotsVisible();
            Assert.IsTrue(haon.ActiveModularRig.IsSlotVisible(ModularBodySlot.Torso));

            var chestObj = haon.EquipModularArmorPiece(ArmorEquipmentSlot.Chest);
            Assert.IsNotNull(chestObj, "Equipping Heavy_Chest must instantiate an armor piece.");
            AssertArmorPieceValid(chestObj, haon.ActiveAvatarRoot.transform, "Heavy_Chest");
            Assert.IsFalse(haon.ActiveModularRig.IsSlotVisible(ModularBodySlot.Torso));
            Assert.IsFalse(haon.ActiveModularRig.IsSlotVisible(ModularBodySlot.Arms));
            Assert.IsTrue(haon.ActiveModularRig.IsSlotVisible(ModularBodySlot.Head));
            Assert.IsTrue(haon.ActiveModularRig.IsSlotVisible(ModularBodySlot.Hands));
            Assert.IsTrue(haon.ActiveModularRig.IsSlotVisible(ModularBodySlot.Pelvis));
            Assert.IsTrue(haon.ActiveModularRig.IsSlotVisible(ModularBodySlot.Legs));
            Assert.IsTrue(haon.ActiveModularRig.IsSlotVisible(ModularBodySlot.Feet));

            var pantsObj = haon.EquipModularArmorPiece(ArmorEquipmentSlot.Pants);
            Assert.IsNotNull(pantsObj, "Equipping Heavy_Pants must instantiate an armor piece.");
            Assert.IsFalse(haon.ActiveModularRig.IsSlotVisible(ModularBodySlot.Pelvis));
            Assert.IsTrue(haon.ActiveModularRig.IsSlotVisible(ModularBodySlot.Legs), "Legs must stay visible until Boots are also equipped.");

            var bootsObj = haon.EquipModularArmorPiece(ArmorEquipmentSlot.Boots);
            Assert.IsNotNull(bootsObj, "Equipping Heavy_Boots must instantiate an armor piece.");
            Assert.IsFalse(haon.ActiveModularRig.IsSlotVisible(ModularBodySlot.Feet));
            Assert.IsFalse(haon.ActiveModularRig.IsSlotVisible(ModularBodySlot.Legs), "Legs must hide once both Pants and Boots are equipped.");

            haon.EquipFullModularArmorSet();
            Assert.AreEqual(5, haon.ActiveModularRig.EquippedArmorCount, "Full Heavy Armor set must equip all 5 slots.");
            Assert.AreEqual(AnimatorCullingMode.AlwaysAnimate, haon.ActiveAnimator.cullingMode, "Modular avatar Animator must use AlwaysAnimate so full armor does not cull bones.");
            foreach (ModularBodySlot baseSlot in Enum.GetValues(typeof(ModularBodySlot)))
            {
                Assert.IsFalse(haon.ActiveModularRig.IsSlotVisible(baseSlot), $"Base slot {baseSlot} should be hidden when full Heavy Armor is equipped.");
            }
            foreach (ArmorEquipmentSlot armorSlot in Enum.GetValues(typeof(ArmorEquipmentSlot)))
            {
                var pieceGo = haon.ActiveModularRig.GetEquippedArmorPart(armorSlot);
                AssertArmorPieceValid(pieceGo, haon.ActiveAvatarRoot.transform, armorSlot.ToString());
            }

            // Verify bone transforms continue animating even with all 7 base renderers hidden
            var animDriver = solo.GetComponent<PlayerAnimationDriver>();
            Assert.IsNotNull(animDriver);
            var leftThigh = haon.ActiveAnimator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            var rightThigh = haon.ActiveAnimator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            var chestBone = haon.ActiveAnimator.GetBoneTransform(HumanBodyBones.UpperChest) ?? haon.ActiveAnimator.GetBoneTransform(HumanBodyBones.Chest);
            Assert.IsNotNull(leftThigh);
            Quaternion thighBeforeL = leftThigh.localRotation;
            Quaternion thighBeforeR = rightThigh != null ? rightThigh.localRotation : Quaternion.identity;
            Quaternion chestBefore = chestBone != null ? chestBone.localRotation : Quaternion.identity;

            animDriver.SetMovementSpeed(8.5f);
            for (int f = 0; f < 10; f++) yield return null;
            float maxAngleDelta = Quaternion.Angle(thighBeforeL, leftThigh.localRotation);
            if (rightThigh != null) maxAngleDelta = Mathf.Max(maxAngleDelta, Quaternion.Angle(thighBeforeR, rightThigh.localRotation));
            if (chestBone != null) maxAngleDelta = Mathf.Max(maxAngleDelta, Quaternion.Angle(chestBefore, chestBone.localRotation));
            animDriver.SetMovementSpeed(0f);
            Assert.Greater(maxAngleDelta, 1.0f, "Full Heavy Armor avatar must keep animating bones when all base_* meshes are hidden.");

            // Verify dodge no longer spawns dash afterimage or impact burst primitives
            var combat = solo.GetComponent<PlayerCombatController>();
            Assert.IsNotNull(combat);
            Assert.IsTrue(combat.TriggerDodge(), "TriggerDodge should succeed when idle with full stamina.");
            for (int f = 0; f < 4; f++) yield return null;
            Assert.IsNull(GameObject.Find("VFX_DashAfterimage"), "Dodge must not spawn VFX_DashAfterimage.");
            Assert.IsNull(GameObject.Find("VFX_Burst"), "Dodge must not spawn VFX_Burst.");
            for (int f = 0; f < 25; f++) yield return null;

            haon.UnequipAllModularArmor();
            yield return null;
            Assert.AreEqual(0, haon.ActiveModularRig.EquippedArmorCount, "UnequipAllModularArmor must clear all equipped pieces.");
            foreach (ModularBodySlot baseSlot in Enum.GetValues(typeof(ModularBodySlot)))
            {
                Assert.IsTrue(haon.ActiveModularRig.IsSlotVisible(baseSlot), $"Base slot {baseSlot} must be visible after unequipping all armor.");
            }

            Assert.IsTrue(GameSessionState.Instance.EquipSkinOffline("skin_classic_farmer", out string restoreErr), restoreErr);
            yield return null;
            SkinSwitcherModalUI.Instance.SetOpen(false);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BossArenaScene_HasStylizedSwordFloor_AndBossOverheadNameplate()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.BossArenaScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            var boss = GameObject.Find("ArenaSentinelBoss");
            Assert.IsNotNull(boss, "ArenaSentinelBoss missing in BossArenaScene.");
            Assert.IsNotNull(boss.GetComponent<BossOverheadNameplate>(), "BossOverheadNameplate missing on Boss.");
            Assert.IsNotNull(boss.transform.Find("BossOverheadNameplate/HpTrack/Seg_1"), "Segmented HP bar missing on Boss nameplate.");

            var ground = GameObject.Find("Ground");
            Assert.IsNotNull(ground);
            var mr = ground.GetComponent<MeshRenderer>();
            Assert.IsNotNull(mr);
            Assert.IsNotNull(mr.sharedMaterial);
            var tex = mr.sharedMaterial.HasProperty("_BaseMap") ? mr.sharedMaterial.GetTexture("_BaseMap") : mr.sharedMaterial.mainTexture;
            Assert.IsNotNull(tex, "BossArena ground must have stylized floor texture.");
            Assert.AreEqual("Tex_StylizedArenaFloor", tex.name);
        }

        [UnityTest]
        public IEnumerator SoulsCamera_SupportsFreeOrbitZoomLimitsReset_LockOn_AndCameraRelativeBasis()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.BossArenaScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            var cam = TopDownCameraFollow.Instance;
            Assert.IsNotNull(cam, "TopDownCameraFollow must exist in BossArenaScene.");
            Assert.IsNotNull(cam.Target, "Camera must resolve local player target.");

            // Default Souls framing (~6m distance, ~20 deg pitch)
            Assert.GreaterOrEqual(cam.CurrentDistance, cam.MinDistance);
            Assert.LessOrEqual(cam.CurrentDistance, 7.0f);
            Assert.AreEqual(20f, cam.CurrentPitch, 2.5f);

            // Zoom clamp limits (4.8m Souls close-up .. 23m top-down overview)
            cam.SetZoomDistance(1.0f);
            Assert.AreEqual(cam.MinDistance, cam.CurrentDistance, 0.01f);
            cam.SetZoomDistance(99.0f);
            Assert.AreEqual(cam.MaxDistance, cam.CurrentDistance, 0.01f);
            cam.SetZoomDistance(6.0f);

            // Free orbit & pitch limits (8..72 deg) + camera-relative forward basis
            cam.AdjustOrbit(90f, 100f, immediate: true);
            Assert.AreEqual(cam.MaxPitch, cam.CurrentPitch, 0.01f);
            Vector3 rotatedFwd = cam.GetCameraForwardXZ();
            Assert.Greater(rotatedFwd.x, 0.95f, "90-deg yaw orbit must point CameraForwardXZ along +X.");

            cam.AdjustOrbit(0f, -200f, immediate: true);
            Assert.Less(cam.MinPitch, -60f, "Camera must allow looking steeply up at the sky.");
            Assert.AreEqual(cam.MinPitch, cam.CurrentPitch, 0.01f);
            yield return null;
            Assert.Greater(cam.transform.forward.y, 0.8f, "Negative pitch must genuinely aim camera upward toward the sky.");
            Assert.GreaterOrEqual(cam.transform.position.y, cam.Target.position.y + 0.2f, "Camera must stay above ground when looking up.");

            // Smart MMB/V toggle: locks onto ArenaSentinelBoss then unlocks cleanly
            var boss = GameObject.Find("ArenaSentinelBoss");
            Assert.IsNotNull(boss);
            bool locked = cam.TryToggleLockOnOrReset();
            Assert.IsTrue(locked, "TryToggleLockOnOrReset should lock onto ArenaSentinelBoss.");
            Assert.IsTrue(cam.IsLockedOn);
            Assert.AreEqual(boss.transform, cam.LockOnTarget);

            yield return null;
            bool unlocked = cam.TryToggleLockOnOrReset();
            Assert.IsFalse(unlocked, "Second toggle must clear lock-on.");
            Assert.IsFalse(cam.IsLockedOn);

            // Explicit reset aligns camera behind player facing direction
            cam.Target.rotation = Quaternion.Euler(0f, 180f, 0f);
            cam.ResetCameraBehindTarget(immediate: true);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(180f, cam.CurrentYaw)), 1.0f);

            // Verify CameraSensitivityRow exists in Settings tab
            Assert.IsNotNull(RpgMenuController.Instance);
            const string sensRowPath = "RpgMenuModal/Window/Body/Content_Settings/SettingsScroll/Viewport/Content/AudioCard/CameraSensitivityRow";
            var sensRow = RpgMenuController.Instance.transform.Find(sensRowPath);
            if (sensRow == null)
            {
                RpgMenuController.Instance.SetOpen(true);
                yield return null;
                sensRow = RpgMenuController.Instance.transform.Find(sensRowPath);
                RpgMenuController.Instance.SetOpen(false);
            }
            Assert.IsNotNull(sensRow, "Settings tab must include CameraSensitivityRow.");
        }

        private static void AssertArmorPieceValid(GameObject pieceGo, Transform avatarRoot, string label)
        {
            Assert.IsNotNull(pieceGo, $"Missing equipped armor GameObject for {label}.");
            var renderers = pieceGo.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Assert.AreEqual(1, renderers.Length, $"Expected exactly 1 isolated SkinnedMeshRenderer for {label}.");
            var smr = renderers[0];
            Assert.IsNotNull(smr.sharedMaterial, $"Missing material on {label}.");
            Assert.AreEqual("AF/StylizedToon", smr.sharedMaterial.shader.name, $"Expected AF/StylizedToon on {label}.");
            Assert.IsTrue(smr.sharedMaterial.HasProperty("_BaseMap") && smr.sharedMaterial.GetTexture("_BaseMap") != null, $"Missing _BaseMap on {label}.");
            Assert.IsNotNull(smr.rootBone, $"Null rootBone on {label}.");
            Assert.IsTrue(smr.rootBone.IsChildOf(avatarRoot), $"rootBone on {label} must belong to ActiveAvatarRoot.");
            Assert.IsNotNull(smr.bones);
            Assert.Greater(smr.bones.Length, 0, $"Empty bones array on {label}.");
            for (int i = 0; i < smr.bones.Length; i++)
            {
                Assert.IsNotNull(smr.bones[i], $"Null bone at index {i} on {label}.");
                Assert.IsTrue(smr.bones[i].IsChildOf(avatarRoot), $"Bone {i} ({smr.bones[i].name}) on {label} must be remapped onto ActiveAvatarRoot.");
            }
        }
    }
}

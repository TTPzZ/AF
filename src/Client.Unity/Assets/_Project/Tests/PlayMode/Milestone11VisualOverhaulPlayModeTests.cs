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
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace AF.Client.Tests.PlayMode
{
    public class Milestone11VisualOverhaulPlayModeTests : InputTestFixture
    {
        private Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
#if UNITY_EDITOR
            currentTime = Math.Max(EditorApplication.timeSinceStartup, Time.realtimeSinceStartupAsDouble) + 1000.0;
#endif
            _keyboard = InputSystem.AddDevice<Keyboard>();
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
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
            ClientRuntimeConfig.SaveShowGroundIndicator(true);
            ClientRuntimeConfig.SaveCameraSensitivity(ClientRuntimeConfig.DefaultCameraSensitivity);
            yield return null;
            Assert.IsFalse(indicatorVisual.gameObject.activeSelf, "GroundSkillIndicator must remain hidden (replaced by center crosshair).");

            var diegeticRing = solo.transform.Find("DiegeticStaminaRing")?.GetComponent<LineRenderer>();
            if (diegeticRing != null)
            {
                Assert.IsFalse(diegeticRing.enabled, "DiegeticStaminaRing under feet must remain disabled.");
            }

            var nameplate = solo.transform.Find("OverheadNameplate");
            Assert.IsNotNull(nameplate, "Player OverheadNameplate missing.");
            Assert.IsFalse(nameplate.gameObject.activeSelf, "Local player OverheadNameplate must remain hidden (no duplicate HP bar).");
            Assert.IsNotNull(nameplate.Find("LevelBadge/LevelText"));
            Assert.IsNotNull(nameplate.Find("HpTrack/Seg_1"));

            Assert.IsNotNull(GameplayHudController.Instance);
            for (int i = 0; i < 6; i++)
            {
                Assert.IsNotNull(GameplayHudController.Instance.transform.Find($"HudRoot/ActionSkillBar/SkillSlot_{i}"), $"Missing SkillSlot_{i}");
            }
            var actionBar = GameplayHudController.Instance.transform.Find("HudRoot/ActionSkillBar");
            Assert.IsNotNull(actionBar);
            Assert.IsFalse(actionBar.gameObject.activeSelf, "ActionSkillBar should stay hidden for minimalist Elden Ring HUD.");
            var hotkeysPanel = GameplayHudController.Instance.transform.Find("HudRoot/HotkeysLegendPanel");
            Assert.IsNotNull(hotkeysPanel);
            Assert.IsFalse(hotkeysPanel.gameObject.activeSelf, "HotkeysLegendPanel should stay hidden for minimalist Elden Ring HUD.");

            var crosshair = GameplayHudController.Instance.transform.Find("HudRoot/RangedCrosshair");
            Assert.IsNotNull(crosshair, "RangedCrosshair missing from HudRoot.");
            var soloCombat = solo.GetComponent<PlayerCombatController>();
            Assert.IsNotNull(soloCombat);
            soloCombat.CombatModel.SetWeaponArchetype(WeaponArchetype.LightSword);
            yield return null;
            Assert.IsFalse(crosshair.gameObject.activeSelf, "RangedCrosshair must hide for melee LightSword.");
            soloCombat.CombatModel.SetWeaponArchetype(WeaponArchetype.RangedBowStaff);
            yield return null;
            Assert.IsTrue(crosshair.gameObject.activeSelf, "RangedCrosshair must show when RangedBowStaff is equipped.");
            soloCombat.CombatModel.SetWeaponArchetype(WeaponArchetype.LightSword);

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

            GameObject propLightSword = null;
            GameObject propTwinDaggerL = null;
            foreach (var t in haon.ActiveAvatarRoot.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Prop_LightSword") propLightSword = t.gameObject;
                if (t.name == "Prop_TwinDaggerL") propTwinDaggerL = t.gameObject;
            }
            Assert.IsNotNull(propLightSword, "skin_main_male must spawn custom Prop_LightSword.");
            Assert.IsTrue(propLightSword.activeInHierarchy, "Prop_LightSword must be active while LightSword archetype is equipped.");
            Assert.IsNull(propTwinDaggerL, "Custom 1-handed LightSword must replace Prop_TwinDaggerL.");
            var swordMr = propLightSword.GetComponentInChildren<MeshRenderer>(true);
            Assert.IsNotNull(swordMr);
            Assert.IsNotNull(swordMr.sharedMaterial);
            Assert.AreEqual("AF/StylizedToon", swordMr.sharedMaterial.shader.name);
            Assert.IsTrue(swordMr.sharedMaterial.HasProperty("_BaseMap") && swordMr.sharedMaterial.GetTexture("_BaseMap") != null, "Prop_LightSword must bind Tex_LightSword _BaseMap.");
            float swordWorldLen = Mathf.Max(swordMr.bounds.size.x, Mathf.Max(swordMr.bounds.size.y, swordMr.bounds.size.z));
            Assert.Greater(swordWorldLen, 0.55f, $"Prop_LightSword world bounds too small ({swordWorldLen:F3}m); check prefab scale preservation.");
            Assert.Less(swordWorldLen, 1.45f, $"Prop_LightSword world bounds too large ({swordWorldLen:F3}m).");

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
            Assert.IsFalse(haon.ActiveModularRig.IsSlotVisible(ModularBodySlot.Legs), "Full-length Pants must hide Legs along with Pelvis.");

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
            float waitElapsed = 0f;
            while (combat.CombatModel.IsInvulnerable && waitElapsed < 2.0f)
            {
                waitElapsed += Time.deltaTime;
                yield return null;
            }
            yield return null;

            // Verify WASD movement is locked during active attack swings (using RangedBowStaff with zero lunge)
            SkinSwitcherModalUI.Instance.SetOpen(false);
            yield return null;
            combat.CombatModel.SetWeaponArchetype(WeaponArchetype.RangedBowStaff);
            var cmDiag = combat.CombatModel;
            Assert.IsTrue(
                combat.TriggerAttack(),
                $"TriggerAttack must succeed for WASD attack lock verification (invuln={cmDiag.IsInvulnerable}, cd={cmDiag.AttackCooldownTimer:F3}, parryRec={cmDiag.IsInParryRecovery}, blk={cmDiag.IsBlocking}, stam={cmDiag.CurrentStamina:F1}, dead={cmDiag.IsDead}).");
            Assert.IsTrue(combat.CombatModel.IsAttacking, "CombatModel.IsAttacking must be true during active attack.");
            Vector3 attackStartPos = solo.transform.position;
            Press(_keyboard.wKey);
            for (int f = 0; f < 6; f++) yield return null;
            Release(_keyboard.wKey);
            float horizDrift = Vector2.Distance(
                new Vector2(attackStartPos.x, attackStartPos.z),
                new Vector2(solo.transform.position.x, solo.transform.position.z));
            Assert.Less(horizDrift, 0.05f, $"Player should not move via WASD during active attack (drift={horizDrift:F3}m).");
            waitElapsed = 0f;
            while (combat.CombatModel.IsAttacking && waitElapsed < 2.0f)
            {
                waitElapsed += Time.deltaTime;
                yield return null;
            }
            combat.CombatModel.SetWeaponArchetype(WeaponArchetype.LightSword);

            haon.UnequipAllModularArmor();
            yield return null;
            Assert.AreEqual(0, haon.ActiveModularRig.EquippedArmorCount, "UnequipAllModularArmor must clear all equipped pieces.");
            foreach (ModularBodySlot baseSlot in Enum.GetValues(typeof(ModularBodySlot)))
            {
                Assert.IsTrue(haon.ActiveModularRig.IsSlotVisible(baseSlot), $"Base slot {baseSlot} must be visible after unequipping all armor.");
            }

            Assert.IsTrue(GameSessionState.Instance.EquipSkinOffline("skin_classic_farmer", out string restoreErr), restoreErr);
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

            // Default Elden Ring framing (~4.0m distance, ~12 deg pitch)
            Assert.GreaterOrEqual(cam.CurrentDistance, cam.MinDistance);
            Assert.LessOrEqual(cam.CurrentDistance, 5.0f);
            Assert.AreEqual(12f, cam.CurrentPitch, 2.5f);

            // Zoom clamp limits (2.2m Elden Ring close-up .. 20m overview)
            cam.SetZoomDistance(1.0f);
            Assert.AreEqual(cam.MinDistance, cam.CurrentDistance, 0.01f);
            cam.SetZoomDistance(99.0f);
            Assert.AreEqual(cam.MaxDistance, cam.CurrentDistance, 0.01f);
            cam.SetZoomDistance(4.0f);

            // First-person mode hides ModelSlot renderers cleanly and restores them on exit
            cam.SetFirstPerson(true);
            yield return null;
            Assert.IsTrue(cam.IsFirstPerson, "SetFirstPerson(true) must activate first-person mode.");
            var modelSlot = cam.Target.Find("ModelSlot");
            if (modelSlot != null)
            {
                foreach (var r in modelSlot.GetComponentsInChildren<Renderer>(true))
                {
                    Assert.IsTrue(r.forceRenderingOff, $"Renderer {r.name} under ModelSlot must be hidden in first-person.");
                }
            }
            cam.SetFirstPerson(false);
            yield return null;
            Assert.IsFalse(cam.IsFirstPerson, "SetFirstPerson(false) must exit first-person mode.");
            if (modelSlot != null)
            {
                foreach (var r in modelSlot.GetComponentsInChildren<Renderer>(true))
                {
                    Assert.IsFalse(r.forceRenderingOff, $"Renderer {r.name} under ModelSlot must restore rendering on exiting first-person.");
                }
            }

            // Full 3D (360 deg) projectile aiming preserves positive Y pitch
            Vector3 projOrigin = cam.Target.position + Vector3.up * 1.2f;
            var pitchedProj = CombatProjectile.Spawn(
                projOrigin,
                new Vector3(0f, 0.7f, 0.7f),
                12f,
                10f,
                fromPlayer: true,
                Color.cyan,
                hasAuthority: false);
            Assert.Greater(pitchedProj.Direction.y, 0.5f, "CombatProjectile must preserve 3D vertical pitch for 360-degree aiming.");
            yield return null;
            yield return null;
            Assert.Greater(pitchedProj.transform.position.y, projOrigin.y, "Upward-pitched projectile must ascend over frames.");
            UnityEngine.Object.Destroy(pitchedProj.gameObject);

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
            Assert.GreaterOrEqual(cam.transform.position.y, cam.Target.position.y - 0.80f, "Camera must stay above ground when looking up.");
            Assert.GreaterOrEqual(cam.transform.position.y, 0.20f, "Camera world height must stay cleanly above terrain.");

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

        [UnityTest]
        public IEnumerator GreatSword_PropAttachment_And_StunKnockdownDriver_PlayMode()
        {
#if UNITY_EDITOR
            var playerPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/PlayerNetworkPrefab.prefab");
#else
            GameObject playerPrefab = null;
#endif
            Assert.IsNotNull(playerPrefab, "Missing Assets/_Project/Prefabs/PlayerNetworkPrefab.prefab.");

            var playerGo = UnityEngine.Object.Instantiate(playerPrefab);
            yield return null;

            try
            {
                var haon = playerGo.GetComponent<HaonAvatarController>();
                var driver = playerGo.GetComponent<PlayerAnimationDriver>();
                var combatCtrl = playerGo.GetComponent<PlayerCombatController>();
                Assert.IsNotNull(haon);
                Assert.IsNotNull(driver);

                haon.ApplySkin("skin_main_male");
                combatCtrl?.CombatModel.SetWeaponArchetype(WeaponArchetype.HeavyGreatsword);
                haon.SetWeaponArchetype(WeaponArchetype.HeavyGreatsword);
                driver.SetActiveWeaponKind(WeaponArchetype.HeavyGreatsword);
                yield return null;

                Assert.IsNotNull(haon.ActiveAvatarRoot, "Main male avatar root must exist.");
                var animator = haon.ActiveAvatarRoot.GetComponentInChildren<Animator>(true);
                Assert.IsNotNull(animator);
                Assert.AreEqual(1, animator.GetInteger("WeaponKind"), "WeaponKind should be 1 for HeavyGreatsword.");

                Transform gsProp = null;
                foreach (var tr in haon.ActiveAvatarRoot.GetComponentsInChildren<Transform>(true))
                {
                    if (tr.name == "Prop_GreatSword")
                    {
                        gsProp = tr;
                        break;
                    }
                }
                Assert.IsNotNull(gsProp, "Prop_GreatSword must be mounted onto the character hand.");
                Assert.IsTrue(gsProp.gameObject.activeInHierarchy, "Prop_GreatSword must be active when HeavyGreatsword equipped.");

                var rend = gsProp.GetComponentInChildren<Renderer>(true);
                Assert.IsNotNull(rend, "Prop_GreatSword must have a MeshRenderer.");
                Assert.IsNotNull(rend.sharedMaterial);
                Assert.AreEqual("AF/StylizedToon", rend.sharedMaterial.shader.name);
                Assert.IsTrue(rend.sharedMaterial.HasProperty("_BaseMap") && rend.sharedMaterial.GetTexture("_BaseMap") != null, "GreatSword must have extracted _BaseMap.");
                float gsLen = Mathf.Max(rend.bounds.size.x, Mathf.Max(rend.bounds.size.y, rend.bounds.size.z));
                Assert.IsTrue(gsLen >= 1.15f && gsLen <= 2.10f, $"Prop_GreatSword world length {gsLen:F2}m out of expected two-handed range.");

                var gsTrail = gsProp.GetComponent<WeaponBladeTrail>();
                Assert.IsNotNull(gsTrail, "Prop_GreatSword must attach a WeaponBladeTrail component.");
                Assert.IsNotNull(haon.GreatSwordLeftHandGrip, "Prop_GreatSword must expose LeftHandGrip for 2-hand lower grip IK.");
                float leftGripDist = Vector3.Distance(gsProp.position, haon.GreatSwordLeftHandGrip.position);
                Assert.IsTrue(leftGripDist >= 0.04f && leftGripDist <= 0.20f, $"GreatSword LeftHandGrip distance {leftGripDist:F3}m should sit tightly below right hand on handle.");
                Assert.IsNotNull(animator.GetComponent<TwoHandWeaponGripIK>(), "Humanoid Animator must attach TwoHandWeaponGripIK.");

                Transform lsProp = null;
                foreach (var tr in haon.ActiveAvatarRoot.GetComponentsInChildren<Transform>(true))
                {
                    if (tr.name == "Prop_LightSword")
                    {
                        lsProp = tr;
                        break;
                    }
                }
                Assert.IsNotNull(lsProp, "Prop_LightSword must be mounted onto the character hand.");
                Assert.IsNotNull(lsProp.GetComponent<WeaponBladeTrail>(), "Prop_LightSword must attach a WeaponBladeTrail component.");

                haon.SetActiveWeaponTrailEmitting(true);
                Assert.IsTrue(gsTrail.IsEmitting, "SetActiveWeaponTrailEmitting(true) must activate GreatSword WeaponBladeTrail.");
                haon.SetActiveWeaponTrailEmitting(false);
                Assert.IsFalse(gsTrail.IsEmitting, "SetActiveWeaponTrailEmitting(false) must stop WeaponBladeTrail.");

                if (combatCtrl != null) combatCtrl.enabled = false;
                driver.SetBlocking(true);
                driver.TriggerBlockImpact();
                driver.SetStunned(true);
                driver.SetKnockdownState(true, false);
                yield return null;
                Assert.IsTrue(animator.GetBool("IsBlocking"));
                Assert.IsTrue(animator.GetBool("IsStunned"));
                Assert.IsTrue(animator.GetBool("IsKnockedDown"));
                Assert.IsFalse(animator.GetBool("IsGettingUp"));

                driver.SetBlocking(false);
                driver.SetStunned(false);
                driver.SetKnockdownState(false, true);
                yield return null;
                Assert.IsFalse(animator.GetBool("IsKnockedDown"));
                Assert.IsTrue(animator.GetBool("IsGettingUp"));

                driver.SetKnockdownState(false, false);
                driver.TriggerDodge(2);
                driver.TriggerDodge(3);
                driver.SetMovementSpeed(5.2f);
                driver.TriggerHitFlinch();
                float strideMult = animator.GetFloat("LocomotionSpeedMult");
                Assert.IsTrue(strideMult >= 1.2f && strideMult <= 1.65f, $"Expected calibrated stride multiplier near 1.49x for 5.2m/s, got {strideMult:F3}.");
                driver.SetMovementSpeed(0f);

                haon.SetWeaponArchetype(WeaponArchetype.RangedBowStaff, isBow: true);
                driver.SetActiveWeaponKind(WeaponArchetype.RangedBowStaff, isBow: true);
                driver.SetDrawingBow(true);
                float strafeRamp = 0f;
                while (strafeRamp < 0.14f)
                {
                    driver.SetStrafeState(true, 1f, 0f);
                    yield return null;
                    strafeRamp += Time.deltaTime;
                }

                Transform bowProp = null;
                Transform staffProp = null;
                foreach (var tr in haon.ActiveAvatarRoot.GetComponentsInChildren<Transform>(true))
                {
                    if (tr.name == "Prop_ArcherBow") bowProp = tr;
                    if (tr.name == "Prop_ArcaneStaff") staffProp = tr;
                }
                Assert.IsNotNull(bowProp, "Prop_ArcherBow must be mounted onto LeftHand.");
                Assert.IsTrue(bowProp.gameObject.activeInHierarchy, "Prop_ArcherBow must be active when Bow is equipped.");
                if (staffProp != null) Assert.IsFalse(staffProp.gameObject.activeSelf, "Prop_ArcaneStaff must remain hidden.");
                Assert.IsTrue(animator.GetBool("IsDrawingBow"));
                Assert.IsTrue(animator.GetBool("IsLockedOn"));
                Assert.Greater(animator.GetFloat("MoveX"), 0.1f);

                haon.SetWeaponArchetype(WeaponArchetype.RangedBowStaff, isBow: false);
                driver.SetActiveWeaponKind(WeaponArchetype.RangedBowStaff, isBow: false);
                driver.SetDrawingBow(false);
                driver.SetStrafeState(false, 0f, 0f);
                yield return null;
                Assert.IsFalse(bowProp.gameObject.activeSelf, "Prop_ArcherBow must hide when bare-handed Mage is active.");
                if (staffProp != null) Assert.IsFalse(staffProp.gameObject.activeSelf, "Mage casts bare-handed with Prop_ArcaneStaff hidden.");
                haon.SetWeaponArchetype(WeaponArchetype.LightSword, isBow: false);
                driver.SetActiveWeaponKind(WeaponArchetype.LightSword, isBow: false);
                yield return null;

                // Verify standing melee attack rotates character toward camera-forward XZ
                if (combatCtrl != null)
                {
                    var camGo = new GameObject("TempSlashAimCam");
                    camGo.AddComponent<Camera>();
                    var camFollow = camGo.AddComponent<TopDownCameraFollow>();
                    try
                    {
                        camFollow.AdjustOrbit(90f, 0f, immediate: true);
                        combatCtrl.enabled = true;
                        combatCtrl.CombatModel.ConfigureStats(200f, 200f, 10, 0, 1f, 1f, resetVitals: true);
                        combatCtrl.CombatModel.SetWeaponArchetype(WeaponArchetype.LightSword);
                        playerGo.transform.forward = Vector3.back;
                        yield return null;
                        Assert.IsTrue(combatCtrl.TriggerAttack(), "Standing LightSword TriggerAttack must succeed.");
                        Assert.Greater(Vector3.Dot(playerGo.transform.forward.normalized, Vector3.right), 0.7f,
                            "Standing melee slash should align player forward toward active camera direction.");

                        float elapsed = 0f;
                        while (elapsed < 0.25f)
                        {
                            yield return null;
                            elapsed += Time.deltaTime;
                        }
                        Assert.IsNull(GameObject.Find("VFX_CrescentSlash"), "Player melee attack must not spawn HAON VFX_CrescentSlash.");
                        Assert.IsNull(GameObject.Find("VFX_WhirlwindSpin"), "Player melee attack must not spawn HAON VFX_WhirlwindSpin.");
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(camGo);
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(playerGo);
            }
        }
    }
}

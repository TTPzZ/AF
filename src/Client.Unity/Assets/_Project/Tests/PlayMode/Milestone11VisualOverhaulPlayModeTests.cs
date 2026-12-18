using System;
using System.Collections;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.Homestead;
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
        private Mouse _mouse;

        public override void Setup()
        {
            base.Setup();
#if UNITY_EDITOR
            currentTime = Math.Max(EditorApplication.timeSinceStartup, Time.realtimeSinceStartupAsDouble) + 1000.0;
#endif
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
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

            // Wait for CharacterController + Animator + LateUpdate foot grounding to settle on Ground (y = 0)
            float groundSettle = 0f;
            for (int f = 0; f < 6 || groundSettle < 0.15f; f++)
            {
                groundSettle += Time.deltaTime;
                yield return null;
            }
            var cc = solo.GetComponent<CharacterController>();
            Assert.IsNotNull(cc);
            Assert.IsTrue(cc.isGrounded, "Player CharacterController must be grounded on Homestead Ground.");
            float maleFeetMinY = MeasureLowestSkinnedVertexY(haon.ActiveAvatarRoot, "base_feet");
            var maleModelSlot = solo.transform.Find("ModelSlot");
            Assert.LessOrEqual(
                Mathf.Abs(maleFeetMinY),
                0.03f,
                $"skin_main_male feet must rest on ground y=0 (actual minY={maleFeetMinY:F4}, rootY={solo.transform.position.y:F4}, slotY={(maleModelSlot != null ? maleModelSlot.position.y : 0f):F4}, avatarLocalY={haon.ActiveAvatarRoot.transform.localPosition.y:F4}).");
            var blobShadow = solo.transform.Find("ModelSlot/GroundBlobShadow");
            Assert.IsNotNull(blobShadow, "GroundBlobShadow must exist under ModelSlot.");
            Assert.IsTrue(
                blobShadow.position.y >= 0.005f && blobShadow.position.y <= 0.035f,
                $"GroundBlobShadow must sit flush near ground (actual y={blobShadow.position.y:F4}).");

            GameObject propLightSword = null;
            GameObject propTwinDaggerL = null;
            GameObject propShield = null;
            foreach (var t in haon.ActiveAvatarRoot.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Prop_LightSword") propLightSword = t.gameObject;
                if (t.name == "Prop_TwinDaggerL") propTwinDaggerL = t.gameObject;
                if (t.name == "Prop_Shield") propShield = t.gameObject;
            }
            Assert.IsNotNull(propLightSword, "skin_main_male must spawn custom Prop_LightSword.");
            Assert.IsTrue(propLightSword.activeInHierarchy, "Prop_LightSword must be active while LightSword archetype is equipped.");
            Assert.IsNull(propTwinDaggerL, "Custom 1-handed LightSword must replace Prop_TwinDaggerL.");
            Assert.IsNotNull(propShield, "skin_main_male must spawn custom Prop_Shield on LeftHand.");
            Assert.IsTrue(propShield.activeInHierarchy, "Prop_Shield must be active while LightSword is equipped.");
            var shieldMr = propShield.GetComponentInChildren<MeshRenderer>(true);
            Assert.IsNotNull(shieldMr);
            Assert.IsNotNull(shieldMr.sharedMaterial);
            Assert.AreEqual("AF/StylizedToon", shieldMr.sharedMaterial.shader.name);
            Assert.IsTrue(shieldMr.sharedMaterial.HasProperty("_BaseMap") && shieldMr.sharedMaterial.GetTexture("_BaseMap") != null, "Prop_Shield must bind Tex_Shield _BaseMap.");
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

            for (int f = 0; f < 10; f++)
            {
                animDriver.SetMovementSpeedImmediate(8.5f);
                yield return null;
            }
            float maxAngleDelta = Quaternion.Angle(thighBeforeL, leftThigh.localRotation);
            if (rightThigh != null) maxAngleDelta = Mathf.Max(maxAngleDelta, Quaternion.Angle(thighBeforeR, rightThigh.localRotation));
            if (chestBone != null) maxAngleDelta = Mathf.Max(maxAngleDelta, Quaternion.Angle(chestBefore, chestBone.localRotation));
            animDriver.SetMovementSpeedImmediate(0f);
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

            // Verify UAL2 combat (Sword_Regular_A) and farm (Farm_PlantSeed) keep chibi upright and facing forward
            var maleHeadBone = haon.ActiveAnimator.GetBoneTransform(HumanBodyBones.Head);
            var maleHipsBone = haon.ActiveAnimator.GetBoneTransform(HumanBodyBones.Hips);
            var maleLeftShoulder = haon.ActiveAnimator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            var maleRightShoulder = haon.ActiveAnimator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            Assert.IsNotNull(maleHeadBone);
            Assert.IsNotNull(maleHipsBone);
            Assert.IsNotNull(maleLeftShoulder);
            Assert.IsNotNull(maleRightShoulder);

            void AssertChibiUpright(string animLabel)
            {
                Assert.Greater(maleHeadBone.position.y, maleHipsBone.position.y + 0.10f, $"{animLabel}: chibi must stay upright (head above hips).");
            }

            void AssertChibiUprightAndForward(string animLabel)
            {
                AssertChibiUpright(animLabel);
                Vector3 rightVec = maleRightShoulder.position - maleLeftShoulder.position;
                rightVec.y = 0f;
                Assert.Greater(rightVec.sqrMagnitude, 0.001f, $"{animLabel}: shoulder width collapsed.");
                Vector3 bodyFwd = Vector3.Cross(rightVec.normalized, Vector3.up).normalized;
                float facingDot = Vector3.Dot(bodyFwd, solo.transform.forward);
                Assert.Greater(facingDot, 0.20f, $"{animLabel}: chibi shoulders must face forward along player forward (dot={facingDot:F3}).");
            }

            combat.CombatModel.SetWeaponArchetype(WeaponArchetype.LightSword);
            Assert.IsTrue(combat.TriggerAttack(), "LightSword hit 1 must start for orientation check.");
            waitElapsed = 0f;
            while (waitElapsed < 0.14f) { waitElapsed += Time.deltaTime; yield return null; }
            AssertChibiUprightAndForward($"UAL2 Sword_Regular_A (t={waitElapsed:F2}s)");
            waitElapsed = 0f;
            while (combat.CombatModel.AttackCooldownTimer > 0f && waitElapsed < 2.0f)
            {
                waitElapsed += Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(combat.TriggerAttack(), "LightSword hit 2 must chain for orientation check.");
            waitElapsed = 0f;
            while (waitElapsed < 0.30f) { waitElapsed += Time.deltaTime; yield return null; }
            AssertChibiUprightAndForward($"UAL2 Sword_Regular_B (t={waitElapsed:F2}s)");
            waitElapsed = 0f;
            while ((combat.CombatModel.IsAttacking || combat.CombatModel.AttackCooldownTimer > 0f) && waitElapsed < 2.0f)
            {
                waitElapsed += Time.deltaTime;
                yield return null;
            }

            combat.CombatModel.SetWeaponArchetype(WeaponArchetype.HeavyGreatsword);
            Assert.IsTrue(combat.TriggerAttack(), "GreatSword hit 1 must start.");
            waitElapsed = 0f;
            while (combat.CombatModel.AttackCooldownTimer > 0f && waitElapsed < 2.5f)
            {
                waitElapsed += Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(combat.TriggerAttack(), "GreatSword hit 2 must chain.");
            waitElapsed = 0f;
            while (waitElapsed < 0.22f) { waitElapsed += Time.deltaTime; yield return null; }
            AssertChibiUpright($"UAL2 HeavySlash_2 (t={waitElapsed:F2}s)");
            waitElapsed = 0f;
            while ((combat.CombatModel.IsAttacking || combat.CombatModel.AttackCooldownTimer > 0f) && waitElapsed < 2.5f)
            {
                waitElapsed += Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(combat.CombatModel.TryBeginGuardOrParry(), "Guard/Parry must start for UAL2 SwordBlock_Hold check.");
            waitElapsed = 0f;
            while (waitElapsed < 0.85f)
            {
                var st2 = haon.ActiveAnimator.GetCurrentAnimatorStateInfo(2);
                if (combat.CombatModel.IsBlocking && st2.IsName("BlockHoldHeavy") && !haon.ActiveAnimator.IsInTransition(2))
                {
                    break;
                }
                waitElapsed += Time.deltaTime;
                yield return null;
            }
            float holdSettle = 0f;
            while (holdSettle < 0.08f) { holdSettle += Time.deltaTime; yield return null; }
            Assert.IsTrue(combat.CombatModel.IsBlocking, "Player must enter BlockHold after parry window.");
            AssertChibiUprightAndForward($"BlockHoldHeavy (t={waitElapsed + holdSettle:F2}s)");
            combat.CombatModel.ReleaseGuard();
            yield return null;

            animDriver.TriggerFarmAction(0);
            waitElapsed = 0f;
            while (waitElapsed < 0.25f) { waitElapsed += Time.deltaTime; yield return null; }
            AssertChibiUprightAndForward($"UAL2 Farm_PlantSeed (t={waitElapsed:F2}s)");

            Assert.IsTrue(GameSessionState.Instance.EquipSkinOffline("skin_classic_farmer", out string restoreErr), restoreErr);
            float haonGroundSettle = 0f;
            for (int f = 0; f < 6 || haonGroundSettle < 0.15f; f++)
            {
                haonGroundSettle += Time.deltaTime;
                yield return null;
            }
            float haonMinY = MeasureLowestSkinnedVertexY(haon.ActiveAvatarRoot);
            Assert.LessOrEqual(
                Mathf.Abs(haonMinY),
                0.04f,
                $"Haon SD skin feet must rest on ground y=0 (actual minY={haonMinY:F4}).");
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

            // Default Elden Ring framing (~4.5m distance, ~14 deg pitch, character below/left of center crosshair)
            Assert.GreaterOrEqual(cam.CurrentDistance, cam.MinDistance);
            Assert.LessOrEqual(cam.CurrentDistance, 5.0f);
            Assert.AreEqual(12f, cam.CurrentPitch, 2.5f);

            for (int f = 0; f < 3; f++) yield return null;
            var unityCam = cam.GetComponent<Camera>();
            Assert.IsNotNull(unityCam);
            Vector3 headTopWorld = new Vector3(cam.Target.position.x, cam.Target.position.y - 1.08f + 1.58f, cam.Target.position.z);
            Vector3 feetWorld = new Vector3(cam.Target.position.x, cam.Target.position.y - 1.08f, cam.Target.position.z);
            Vector3 headVp = unityCam.WorldToViewportPoint(headTopWorld);
            Vector3 feetVp = unityCam.WorldToViewportPoint(feetWorld);
            Assert.Greater(headVp.z, 0f, "Target head must be in front of camera.");
            Assert.Less(headVp.y, 0.48f, $"Character head must sit below the center crosshair for unobstructed forward sightline (headVp.y={headVp.y:F3}).");
            Assert.Less(headVp.x, 0.49f, $"Over-the-shoulder offset must place character left of center crosshair (headVp.x={headVp.x:F3}).");
            Assert.Greater(feetVp.y, 0.05f, $"Character feet must remain clearly inside frame (feetVp.y={feetVp.y:F3}).");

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
                Assert.IsTrue(strideMult >= 1.0f && strideMult <= 1.30f, $"Expected tuned hero stride multiplier near 1.12x for 5.2m/s, got {strideMult:F3}.");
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
                Transform shieldProp = null;
                Transform nockedArrowProp = null;
                foreach (var tr in haon.ActiveAvatarRoot.GetComponentsInChildren<Transform>(true))
                {
                    if (tr.name == "Prop_ArcherBow") bowProp = tr;
                    if (tr.name == "Prop_ArcaneStaff") staffProp = tr;
                    if (tr.name == "Prop_Shield") shieldProp = tr;
                    if (tr.name == "Prop_NockedArrow") nockedArrowProp = tr;
                }
                Assert.IsNotNull(bowProp, "Prop_ArcherBow must be mounted onto LeftHand.");
                Assert.IsTrue(bowProp.gameObject.activeInHierarchy, "Prop_ArcherBow must be active when Bow is equipped.");
                Assert.IsNotNull(shieldProp, "Prop_Shield must exist on LeftHand.");
                Assert.IsTrue(shieldProp.gameObject.activeInHierarchy, "Prop_Shield must stay visible across weapons while equipped.");
                if (staffProp != null) Assert.IsFalse(staffProp.gameObject.activeSelf, "Prop_ArcaneStaff must remain hidden when Bow is active.");
                var bowMr = bowProp.GetComponentInChildren<MeshRenderer>(true);
                Assert.IsNotNull(bowMr);
                Assert.IsNotNull(bowMr.sharedMaterial);
                Assert.AreEqual("AF/StylizedToon", bowMr.sharedMaterial.shader.name);
                Assert.IsTrue(bowMr.sharedMaterial.HasProperty("_BaseMap") && bowMr.sharedMaterial.GetTexture("_BaseMap") != null, "Prop_ArcherBow must bind Tex_BowArrow _BaseMap.");
                var bowStringCtrl = bowProp.GetComponent<BowStringController>();
                Assert.IsNotNull(bowStringCtrl, "Prop_ArcherBow must attach BowStringController.");
                Assert.IsNotNull(bowStringCtrl.StringRenderer, "BowStringController must own a LineRenderer.");
                Assert.IsTrue(bowStringCtrl.StringRenderer.enabled, "Bowstring LineRenderer must be enabled when Bow is active.");
                Assert.AreEqual(3, bowStringCtrl.StringRenderer.positionCount, "Bowstring LineRenderer must use 3 vertices.");
                Assert.IsNotNull(nockedArrowProp, "Prop_NockedArrow must exist under Prop_ArcherBow.");
                Assert.IsTrue(nockedArrowProp.gameObject.activeInHierarchy, "Prop_NockedArrow must appear while IsDrawingBow is true.");
                Assert.IsTrue(animator.GetBool("IsDrawingBow"));
                Assert.IsTrue(animator.GetBool("IsLockedOn"));
                Assert.Greater(animator.GetFloat("MoveX"), 0.1f);

                Assert.IsNotNull(haon.CustomArrowPrefab, "CustomArrowPrefab must be wired for bow projectiles.");
                var arrowProj = CombatProjectile.Spawn(
                    Vector3.up * 1.2f,
                    new Vector3(0f, 0.35f, 0.93f),
                    14f,
                    12f,
                    fromPlayer: true,
                    Color.cyan,
                    hasAuthority: false,
                    visualPrefab: haon.CustomArrowPrefab,
                    visualBaseMap: haon.CustomArrowTexture);
                try
                {
                    Assert.AreEqual("PlayerArrowProjectile", arrowProj.gameObject.name);
                    Assert.Greater(arrowProj.Direction.y, 0.25f);
                    var projMr = arrowProj.GetComponentInChildren<MeshRenderer>(true);
                    Assert.IsNotNull(projMr, "Flying arrow projectile must render Arrow.fbx MeshRenderer.");
                    Assert.IsNotNull(projMr.sharedMaterial);
                    Assert.AreEqual("AF/StylizedToon", projMr.sharedMaterial.shader.name);
                    Assert.IsTrue(projMr.sharedMaterial.HasProperty("_BaseMap") && projMr.sharedMaterial.GetTexture("_BaseMap") != null, "Flying arrow must bind Tex_BowArrow _BaseMap.");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(arrowProj.gameObject);
                }

                haon.SetWeaponArchetype(WeaponArchetype.RangedBowStaff, isBow: false);
                driver.SetActiveWeaponKind(WeaponArchetype.RangedBowStaff, isBow: false);
                driver.SetDrawingBow(false);
                driver.SetStrafeState(false, 0f, 0f);
                yield return null;
                Assert.IsFalse(bowProp.gameObject.activeSelf, "Prop_ArcherBow must hide when Mage Staff is active.");
                Assert.IsFalse(bowStringCtrl.StringRenderer.enabled, "Bowstring LineRenderer must disable when Bow is hidden.");
                Assert.IsFalse(nockedArrowProp.gameObject.activeSelf, "Prop_NockedArrow must hide when Bow is hidden.");
                Assert.IsNotNull(staffProp, "Prop_ArcaneStaff must spawn on RightHand.");
                Assert.IsTrue(staffProp.gameObject.activeInHierarchy, "Prop_ArcaneStaff must be active when Mage uses Staff.");
                var staffMr = staffProp.GetComponentInChildren<MeshRenderer>(true);
                Assert.IsNotNull(staffMr);
                Assert.IsNotNull(staffMr.sharedMaterial);
                Assert.AreEqual("AF/StylizedToon", staffMr.sharedMaterial.shader.name);
                Assert.IsTrue(staffMr.sharedMaterial.HasProperty("_BaseMap") && staffMr.sharedMaterial.GetTexture("_BaseMap") != null, "Prop_ArcaneStaff must bind Tex_Staff _BaseMap.");
                haon.SetWeaponArchetype(WeaponArchetype.LightSword, isBow: false);
                driver.SetActiveWeaponKind(WeaponArchetype.LightSword, isBow: false);
                yield return null;
                Assert.IsFalse(staffProp.gameObject.activeSelf, "Prop_ArcaneStaff must hide when LightSword is equipped.");
                Assert.IsTrue(shieldProp.gameObject.activeInHierarchy, "Prop_Shield must stay active while equipped.");
                haon.SetShieldEquipped(false);
                Assert.IsFalse(shieldProp.gameObject.activeSelf, "Prop_Shield must hide when unequipped.");
                haon.SetShieldEquipped(true);
                Assert.IsTrue(shieldProp.gameObject.activeInHierarchy, "Prop_Shield must reappear when equipped.");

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

        [UnityTest]
        public IEnumerator DodgeBackstep_BackwardRoll_And_PostComboAttackToRun_TransitionCleanlyWithoutSliding()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.HomesteadScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            var solo = GameObject.Find("LocalSoloPlayer");
            Assert.IsNotNull(solo, "LocalSoloPlayer missing in HomesteadScene.");
            var combatCtrl = solo.GetComponent<PlayerCombatController>();
            var haon = solo.GetComponent<HaonAvatarController>();
            Assert.IsNotNull(combatCtrl);
            Assert.IsNotNull(haon);

            haon.ApplySkin("skin_main_male");
            yield return null;
            var animator = haon.ActiveAnimator;
            Assert.IsNotNull(animator, "ActiveAnimator missing on LocalSoloPlayer.");

            combatCtrl.CombatModel.ConfigureStats(500f, 500f, 10, 0, 1f, 1f, resetVitals: true);
            combatCtrl.CombatModel.SetWeaponArchetype(WeaponArchetype.LightSword);
            yield return null;

            try
            {
                // Case A: Standing Space backstep keeps MoveSpeed == 0 and never flashes Run/StrafeRun afterward
                Release(_keyboard.wKey);
                Release(_keyboard.aKey);
                Release(_keyboard.sKey);
                Release(_keyboard.dKey);
                for (int i = 0; i < 4; i++) yield return null;

                Assert.IsTrue(combatCtrl.TriggerDodge(), "Standing TriggerDodge must succeed.");
                bool enteredDodgeBack = false;
                bool enteredRunDuringOrAfterBackstep = false;
                float maxMoveSpeed = 0f;
                float backstepWindow = 0f;
                while (backstepWindow < 0.75f)
                {
                    yield return null;
                    backstepWindow += Time.deltaTime;

                    var cur = animator.GetCurrentAnimatorStateInfo(0);
                    var nxt = animator.GetNextAnimatorStateInfo(0);
                    if (cur.IsName("DodgeBack") || nxt.IsName("DodgeBack")) enteredDodgeBack = true;
                    if (cur.IsName("Run") || nxt.IsName("Run") || cur.IsName("StrafeRun") || nxt.IsName("StrafeRun"))
                    {
                        enteredRunDuringOrAfterBackstep = true;
                    }
                    float spd = animator.GetFloat("MoveSpeed");
                    if (spd > maxMoveSpeed) maxMoveSpeed = spd;
                }

                Assert.IsTrue(enteredDodgeBack, "Standing TriggerDodge must enter DodgeBack.");
                Assert.IsFalse(enteredRunDuringOrAfterBackstep, "Standing DodgeBack must never transition into Run/StrafeRun after hopping.");
                Assert.Less(maxMoveSpeed, 0.05f, $"Standing DodgeBack must keep MoveSpeed near 0 (max observed={maxMoveSpeed:F3}).");

                // Case B: Holding S + Space must perform a backward-facing Dodge roll, NOT DodgeBack
                Vector3 camFwd = TopDownCameraFollow.Instance != null
                    ? TopDownCameraFollow.Instance.GetCameraForwardXZ()
                    : Vector3.forward;
                camFwd.y = 0f;
                if (camFwd.sqrMagnitude < 0.01f) camFwd = Vector3.forward;
                camFwd.Normalize();

                solo.transform.forward = camFwd;
                Press(_keyboard.sKey);
                for (int i = 0; i < 3; i++) yield return null;

                Assert.IsTrue(combatCtrl.TriggerDodge(), "S+Space TriggerDodge must succeed.");
                bool enteredRollDodge = false;
                bool enteredDodgeBackOnS = false;
                float rollWindow = 0f;
                while (rollWindow < 0.14f)
                {
                    yield return null;
                    rollWindow += Time.deltaTime;
                    var cur = animator.GetCurrentAnimatorStateInfo(0);
                    var nxt = animator.GetNextAnimatorStateInfo(0);
                    if (cur.IsName("Dodge") || nxt.IsName("Dodge")) enteredRollDodge = true;
                    if (cur.IsName("DodgeBack") || nxt.IsName("DodgeBack")) enteredDodgeBackOnS = true;
                }

                Assert.IsTrue(enteredRollDodge, "Holding S + Space must enter forward roll state Dodge.");
                Assert.IsFalse(enteredDodgeBackOnS, "Holding S + Space must NOT enter standing DodgeBack.");
                Assert.Greater(
                    Vector3.Dot(solo.transform.forward.normalized, -camFwd),
                    0.7f,
                    "Holding S + Space must turn the character toward the backward roll direction.");

                Release(_keyboard.sKey);
                float clearWait = 0f;
                while ((combatCtrl.CombatModel.IsInvulnerable || !animator.GetCurrentAnimatorStateInfo(0).IsName("Idle")) && clearWait < 1.0f)
                {
                    yield return null;
                    clearWait += Time.deltaTime;
                }

                // Case C: Holding W at the end of a 3-hit combo immediately enters Run (no post-attack slide)
                foreach (var arch in new[] { WeaponArchetype.LightSword, WeaponArchetype.HeavyGreatsword })
                {
                    combatCtrl.CombatModel.ConfigureStats(500f, 500f, 10, 0, 1f, 1f, resetVitals: true);
                    combatCtrl.CombatModel.SetWeaponArchetype(arch);
                    for (int i = 0; i < 3; i++) yield return null;

                    for (int hit = 0; hit < 3; hit++)
                    {
                        float readyWait = 0f;
                        while ((combatCtrl.CombatModel.IsAttackLocked || combatCtrl.CombatModel.AttackCooldownTimer > 0f) && readyWait < 1.5f)
                        {
                            yield return null;
                            readyWait += Time.deltaTime;
                        }
                        Assert.IsTrue(combatCtrl.TriggerAttack(), $"Expected hit #{hit + 1} for {arch} to start.");
                        yield return null;
                    }

                    Assert.AreEqual(2, combatCtrl.CombatModel.LastAttackComboIndex, $"Expected 3rd combo hit for {arch}.");
                    Press(_keyboard.wKey);

                    float atkWait = 0f;
                    while (combatCtrl.CombatModel.IsAttacking && atkWait < 2.0f)
                    {
                        yield return null;
                        atkWait += Time.deltaTime;
                    }
                    Assert.IsFalse(combatCtrl.CombatModel.IsAttacking, $"{arch} final combo attack lock timed out.");
                    Assert.IsFalse(animator.GetBool("IsAttacking"), $"Animator IsAttacking must clear immediately when {arch} attack ends.");

                    bool transitionedToRun = false;
                    float runCheckWindow = 0f;
                    while (runCheckWindow < 0.18f)
                    {
                        yield return null;
                        runCheckWindow += Time.deltaTime;
                        var cur = animator.GetCurrentAnimatorStateInfo(0);
                        var nxt = animator.GetNextAnimatorStateInfo(0);
                        if (cur.IsName("Run") || nxt.IsName("Run") || cur.IsName("StrafeRun") || nxt.IsName("StrafeRun"))
                        {
                            transitionedToRun = true;
                            break;
                        }
                    }

                    Assert.IsTrue(
                        transitionedToRun,
                        $"Holding W after {arch} combo finisher must transition immediately into Run instead of sliding in attack/recover state (curHash={animator.GetCurrentAnimatorStateInfo(0).shortNameHash}).");

                    Release(_keyboard.wKey);
                    float settle = 0f;
                    while (settle < 0.35f)
                    {
                        yield return null;
                        settle += Time.deltaTime;
                    }
                }
            }
            finally
            {
                Release(_keyboard.wKey);
                Release(_keyboard.aKey);
                Release(_keyboard.sKey);
                Release(_keyboard.dKey);
            }
        }

        [UnityTest]
        public IEnumerator RokokoClips_RetargetCleanlyAndFaceForwardOnMainMaleAvatar()
        {
            var playerPrefab = Resources.Load<GameObject>("PlayerNetworkPrefab");
            if (playerPrefab == null)
            {
#if UNITY_EDITOR
                playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/PlayerNetworkPrefab.prefab");
#endif
            }
            Assert.IsNotNull(playerPrefab, "Missing PlayerNetworkPrefab.");

            var playerGo = UnityEngine.Object.Instantiate(playerPrefab);
            playerGo.transform.position = Vector3.zero;
            playerGo.transform.rotation = Quaternion.identity;
            yield return null;

            try
            {
                var haon = playerGo.GetComponent<HaonAvatarController>();
                var driver = playerGo.GetComponent<PlayerAnimationDriver>();
                var combat = playerGo.GetComponent<PlayerCombatController>();
                Assert.IsNotNull(haon);
                haon.ApplySkin("skin_main_male");
                if (driver != null) driver.enabled = false;
                if (combat != null) combat.enabled = false;
                yield return null;

                var animator = haon.ActiveAnimator;
                Assert.IsNotNull(animator, "ActiveAnimator missing on skin_main_male.");
                Assert.IsTrue(animator.isHuman);

                var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                var head = animator.GetBoneTransform(HumanBodyBones.Head);
                var lArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                var rArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                var lHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                Assert.IsNotNull(hips);
                Assert.IsNotNull(head);
                Assert.IsNotNull(lArm);
                Assert.IsNotNull(rArm);
                Assert.IsNotNull(lHand);

                Vector3 playerFwd = playerGo.transform.forward;

                void EvaluateState(string stateName, float normTime, out float chestDot, out float leftArmDot, out bool headAboveHips)
                {
                    animator.Play(stateName, 0, normTime);
                    animator.Update(0.01f);
                    Vector3 chestFwd = Vector3.Cross(rArm.position - lArm.position, head.position - hips.position);
                    chestFwd.y = 0f;
                    chestDot = chestFwd.sqrMagnitude > 0.0001f ? Vector3.Dot(chestFwd.normalized, playerFwd) : 0f;
                    Vector3 leftArmDir = lHand.position - lArm.position;
                    leftArmDir.y = 0f;
                    leftArmDot = leftArmDir.sqrMagnitude > 0.0001f ? Vector3.Dot(leftArmDir.normalized, playerFwd) : 0f;
                    headAboveHips = head.position.y > hips.position.y;
                    Debug.Log($"[RokokoCheck] state={stateName}@{normTime:F2} chestDot={chestDot:F3} leftArmDot={leftArmDot:F3} headAboveHips={headAboveHips}");
                }

                EvaluateState("Idle", 0.50f, out float idleDot, out _, out bool idleUp);
                Assert.IsTrue(idleUp, "Idle must keep head above hips.");
                Assert.Greater(idleDot, 0.35f, $"Idle must face player forward (dot={idleDot:F3}).");

                EvaluateState("AttackCast0", 0.30f, out float cast0Dot, out _, out bool cast0Up);
                Assert.IsTrue(cast0Up, "Rokoko WandSpells must keep head above hips.");
                Assert.Greater(cast0Dot, 0.25f, $"Rokoko WandSpells should face mostly forward (dot={cast0Dot:F3}).");

                EvaluateState("AttackCast1", 0.35f, out float cast1Dot, out _, out bool cast1Up);
                Assert.IsTrue(cast1Up, "Rokoko Fireballs must keep head above hips.");
                Assert.Greater(cast1Dot, 0.25f, $"Rokoko Fireballs should face mostly forward (dot={cast1Dot:F3}).");

                EvaluateState("AttackCast2", 0.35f, out float cast2Dot, out _, out bool cast2Up);
                Assert.IsTrue(cast2Up, "Rokoko GiantEnergyBlast must keep head above hips.");
                Assert.Greater(cast2Dot, 0.35f, $"Rokoko GiantEnergyBlast must face player forward (dot={cast2Dot:F3}).");

                EvaluateState("BowLoad", 0.70f, out _, out float bowLoadLeftDot, out bool bowLoadUp);
                Assert.IsTrue(bowLoadUp, "Rokoko Hawkeye BowLoad must keep head above hips.");
                Assert.Greater(bowLoadLeftDot, 0.50f, $"Rokoko Hawkeye BowLoad left bow arm should aim forward (dot={bowLoadLeftDot:F3}).");

                EvaluateState("BowHold", 0.50f, out _, out float bowLeftDot, out bool bowUp);
                Assert.IsTrue(bowUp, "Rokoko Hawkeye BowHold must keep head above hips.");
                Assert.Greater(bowLeftDot, 0.65f, $"Rokoko Hawkeye BowHold must extend left bow arm straight toward aim forward (dot={bowLeftDot:F3}).");

                EvaluateState("AttackBow", 0.25f, out _, out float bowShootLeftDot, out bool bowShootUp);
                Assert.IsTrue(bowShootUp, "Rokoko Hawkeye AttackBow must keep head above hips.");
                Assert.Greater(bowShootLeftDot, 0.50f, $"Rokoko Hawkeye AttackBow should keep bow aimed forward on release (dot={bowShootLeftDot:F3}).");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(playerGo);
            }
        }

        [UnityTest]
        public IEnumerator BowDrawHoldRelease_And_RapidSpam_SyncsAnimatorAndArrowsToInput()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.HomesteadScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            var solo = GameObject.Find("LocalSoloPlayer");
            Assert.IsNotNull(solo, "LocalSoloPlayer missing in HomesteadScene.");
            var combatCtrl = solo.GetComponent<PlayerCombatController>();
            var haon = solo.GetComponent<HaonAvatarController>();
            Assert.IsNotNull(combatCtrl);
            Assert.IsNotNull(haon);

            haon.ApplySkin("skin_main_male");
            yield return null;
            var animator = haon.ActiveAnimator;
            Assert.IsNotNull(animator, "ActiveAnimator missing on LocalSoloPlayer.");

            GameSessionState.Instance.ApplyOfflineDevTestKit(DevTestKitType.AllWeapons);
            var bowEq = GameSessionState.Instance.Profile.Equipment.Find(e => e != null && e.ItemId == "equip_hunter_bow");
            Assert.IsNotNull(bowEq, "Expected equip_hunter_bow in DevTestKitType.AllWeapons.");
            Assert.IsTrue(GameSessionState.Instance.EquipOffline(bowEq.Id, EquippedSlotKind.PrimaryWeapon), "Failed to equip Hunter Bow.");
            combatCtrl.CombatModel.ConfigureStats(500f, 500f, 20, 0, 1f, 1f, resetVitals: true);
            for (int i = 0; i < 4; i++) yield return null;

            Transform nockedArrow = null;
            foreach (var tr in haon.ActiveAvatarRoot.GetComponentsInChildren<Transform>(true))
            {
                if (tr.name == "Prop_NockedArrow")
                {
                    nockedArrow = tr;
                    break;
                }
            }
            Assert.IsNotNull(nockedArrow, "Prop_NockedArrow must exist when Bow is equipped.");

            try
            {
                // Place virtual cursor at center of screen where no HUD panels block LMB input
                Set(_mouse.position, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
                Release(_mouse.leftButton);
                for (int i = 0; i < 3; i++) yield return null;

                // 1) Hold LMB for 0.60s: must draw & stay in BowHold with nocked arrow, NEVER fire AttackBow before LMB release
                Press(_mouse.leftButton);
                bool enteredAttackBowEarly = false;
                bool reachedBowHold = false;
                float holdTime = 0f;
                while (holdTime < 0.60f)
                {
                    yield return null;
                    holdTime += Time.deltaTime;
                    var cur = animator.GetCurrentAnimatorStateInfo(0);
                    var nxt = animator.GetNextAnimatorStateInfo(0);
                    if (cur.IsName("BowHold") || nxt.IsName("BowHold")) reachedBowHold = true;
                    if (cur.IsName("AttackBow") || nxt.IsName("AttackBow")) enteredAttackBowEarly = true;
                }

                Assert.IsTrue(combatCtrl.IsDrawingBow, "PlayerCombatController must keep IsDrawingBow true while LMB is held.");
                Assert.IsTrue(reachedBowHold, "Holding LMB past 0.4s must reach BowHold state.");
                Assert.IsFalse(enteredAttackBowEarly, "Holding LMB must NEVER release into AttackBow prematurely before releasing LMB.");
                Assert.IsTrue(nockedArrow.gameObject.activeInHierarchy, "Prop_NockedArrow must remain visible while holding bow draw.");
                Assert.IsNull(GameObject.Find("PlayerArrowProjectile"), "No arrow projectile may spawn while still holding LMB.");

                // 2) Release LMB: must trigger AttackBow + spawn PlayerArrowProjectile + hide nocked arrow
                Release(_mouse.leftButton);
                bool enteredAttackBowOnRelease = false;
                bool arrowSpawnedOnRelease = false;
                float releaseWindow = 0f;
                while (releaseWindow < 0.25f)
                {
                    yield return null;
                    releaseWindow += Time.deltaTime;
                    var cur = animator.GetCurrentAnimatorStateInfo(0);
                    var nxt = animator.GetNextAnimatorStateInfo(0);
                    if (cur.IsName("AttackBow") || nxt.IsName("AttackBow")) enteredAttackBowOnRelease = true;
                    if (GameObject.Find("PlayerArrowProjectile") != null) arrowSpawnedOnRelease = true;
                    if (enteredAttackBowOnRelease && arrowSpawnedOnRelease) break;
                }

                Assert.IsFalse(combatCtrl.IsDrawingBow, "IsDrawingBow must clear immediately on LMB release.");
                Assert.IsFalse(nockedArrow.gameObject.activeSelf, "Prop_NockedArrow must hide as soon as the arrow is released.");
                Assert.IsTrue(enteredAttackBowOnRelease, "Releasing LMB must trigger AttackBow immediately.");
                Assert.IsTrue(arrowSpawnedOnRelease, "Releasing LMB must spawn PlayerArrowProjectile.");

                foreach (var p in UnityEngine.Object.FindObjectsByType<CombatProjectile>(FindObjectsSortMode.None))
                {
                    if (p != null) UnityEngine.Object.DestroyImmediate(p.gameObject);
                }

                // Wait for first shot cooldown/lock to settle before testing rapid spam
                float clearWait = 0f;
                while ((combatCtrl.CombatModel.IsAttackLocked || combatCtrl.CombatModel.AttackCooldownTimer > 0f) && clearWait < 1.2f)
                {
                    yield return null;
                    clearWait += Time.deltaTime;
                }

                // 3) Rapid-spam 3 quick clicks: every click-release cycle must fire an arrow and re-trigger AttackBow in rhythm
                int arrowsFired = 0;
                int attackBowTriggers = 0;
                for (int shot = 0; shot < 3; shot++)
                {
                    Press(_mouse.leftButton);
                    for (int f = 0; f < 4; f++) yield return null;
                    Release(_mouse.leftButton);

                    bool sawShotAnim = false;
                    bool sawProj = false;
                    float wait = 0f;
                    while (wait < 0.48f)
                    {
                        yield return null;
                        wait += Time.deltaTime;
                        var cur = animator.GetCurrentAnimatorStateInfo(0);
                        var nxt = animator.GetNextAnimatorStateInfo(0);
                        if (cur.IsName("AttackBow") || nxt.IsName("AttackBow")) sawShotAnim = true;
                        var projs = UnityEngine.Object.FindObjectsByType<CombatProjectile>(FindObjectsSortMode.None);
                        if (projs != null && projs.Length > 0)
                        {
                            sawProj = true;
                            for (int pi = 0; pi < projs.Length; pi++)
                            {
                                if (projs[pi] != null) UnityEngine.Object.DestroyImmediate(projs[pi].gameObject);
                            }
                            break;
                        }
                    }
                    if (sawShotAnim) attackBowTriggers++;
                    if (sawProj) arrowsFired++;

                    // Small buffer clear wait if remaining cooldown is active
                    float subWait = 0f;
                    while ((combatCtrl.CombatModel.IsAttackLocked || combatCtrl.CombatModel.AttackCooldownTimer > 0.08f) && subWait < 0.45f)
                    {
                        yield return null;
                        subWait += Time.deltaTime;
                    }
                }

                Assert.AreEqual(3, arrowsFired, "Rapidly spamming LMB 3 times must fire all 3 arrows without dropping clicks.");
                Assert.GreaterOrEqual(attackBowTriggers, 2, "Rapidly spamming LMB must trigger AttackBow cleanly in rhythm.");
            }
            finally
            {
                Release(_mouse.leftButton);
                foreach (var p in UnityEngine.Object.FindObjectsByType<CombatProjectile>(FindObjectsSortMode.None))
                {
                    if (p != null) UnityEngine.Object.DestroyImmediate(p.gameObject);
                }
            }
        }

        [UnityTest]
        public IEnumerator GreatswordChargeStance_WalksWhileCharging_CancelsPartial_AndTremblesWhenReady()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.HomesteadScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            var solo = GameObject.Find("LocalSoloPlayer");
            Assert.IsNotNull(solo, "LocalSoloPlayer missing in HomesteadScene.");
            var combatCtrl = solo.GetComponent<PlayerCombatController>();
            var haon = solo.GetComponent<HaonAvatarController>();
            Assert.IsNotNull(combatCtrl);
            Assert.IsNotNull(haon);

            haon.ApplySkin("skin_main_male");
            yield return null;
            var animator = haon.ActiveAnimator;
            Assert.IsNotNull(animator, "ActiveAnimator missing on LocalSoloPlayer.");

            GameSessionState.Instance.ApplyOfflineDevTestKit(DevTestKitType.AllWeapons);
            var gsEq = GameSessionState.Instance.Profile.Equipment.Find(e => e != null && e.ItemId == "equip_sentinel_greatsword");
            Assert.IsNotNull(gsEq, "Expected equip_sentinel_greatsword in DevTestKitType.AllWeapons.");
            Assert.IsTrue(GameSessionState.Instance.EquipOffline(gsEq.Id, EquippedSlotKind.PrimaryWeapon), "Failed to equip Sentinel Greatsword.");
            combatCtrl.CombatModel.ConfigureStats(500f, 500f, 20, 0, 1f, 1f, resetVitals: true);
            for (int i = 0; i < 4; i++) yield return null;

            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            var rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            Assert.IsNotNull(hips);
            Assert.IsNotNull(chest);
            Assert.IsNotNull(rightHand);

            try
            {
                Set(_mouse.position, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
                Release(_mouse.leftButton);
                Release(_keyboard.wKey);
                for (int i = 0; i < 3; i++) yield return null;

                // 1) Partial hold (0.42s < 0.70s) while walking: legs Run on Base Layer, UpperBody winds up via ChargeProgress, releasing cancels cleanly
                Press(_keyboard.wKey);
                Press(_mouse.leftButton);
                bool sawWalkRunDuringCharge = false;
                bool sawWindupState = false;
                float partialElapsed = 0f;
                while (partialElapsed < 0.42f)
                {
                    yield return null;
                    partialElapsed += Time.deltaTime;
                    var baseCur = animator.GetCurrentAnimatorStateInfo(0);
                    var upperCur = animator.GetCurrentAnimatorStateInfo(2);
                    var upperNxt = animator.GetNextAnimatorStateInfo(2);
                    if (baseCur.IsName("Run") || baseCur.IsName("StrafeRun")) sawWalkRunDuringCharge = true;
                    if (upperCur.IsName("ChargeWindupHeavy") || upperNxt.IsName("ChargeWindupHeavy")) sawWindupState = true;
                }

                float midProgress = animator.GetFloat("ChargeProgress");
                Assert.IsTrue(combatCtrl.CombatModel.IsCharging && !combatCtrl.CombatModel.IsChargeReady, "Greatsword must still be charging (not ready) at 0.42s.");
                Assert.IsTrue(sawWalkRunDuringCharge, "Base Layer legs must stay able to walk/run while charging Greatsword.");
                Assert.IsTrue(sawWindupState, "UpperBody Layer must enter ChargeWindupHeavy after tap threshold.");
                Assert.IsTrue(midProgress > 0.15f && midProgress < 0.85f, $"ChargeProgress at 0.42s should be mid-windup (actual={midProgress:F3}).");

                Release(_mouse.leftButton);
                yield return null;
                Assert.IsFalse(combatCtrl.CombatModel.IsCharging, "Releasing partial Greatsword charge must clear IsCharging.");
                Assert.IsFalse(combatCtrl.CombatModel.IsAttacking, "Releasing partial Greatsword charge (<0.70s) must cancel without swinging.");

                float cancelSettle = 0f;
                while (cancelSettle < 0.25f)
                {
                    yield return null;
                    cancelSettle += Time.deltaTime;
                }
                Assert.IsFalse(animator.GetBool("IsCharging"), "Animator IsCharging must turn false after partial-charge cancel.");
                Assert.IsFalse(animator.GetCurrentAnimatorStateInfo(2).IsName("ChargeWindupHeavy"), "UpperBody must leave ChargeWindupHeavy when charge cancels.");

                // 2) Full hold (>= 0.70s) while walking: reaches ChargeHoldHeavy with measurable hand trembling, releasing launches AttackHeavyCharged
                Press(_mouse.leftButton);
                bool reachedChargeHold = false;
                bool keptWalkingWhileReady = false;
                float fullWait = 0f;
                while (fullWait < 0.90f)
                {
                    yield return null;
                    fullWait += Time.deltaTime;
                    var upperCur = animator.GetCurrentAnimatorStateInfo(2);
                    var upperNxt = animator.GetNextAnimatorStateInfo(2);
                    if (upperCur.IsName("ChargeHoldHeavy") || upperNxt.IsName("ChargeHoldHeavy"))
                    {
                        reachedChargeHold = true;
                        break;
                    }
                }
                Assert.IsTrue(reachedChargeHold, "Holding LMB >= 0.70s must enter ChargeHoldHeavy tremble state.");
                Assert.IsTrue(combatCtrl.CombatModel.IsChargeReady, "CombatModel.IsChargeReady must be true when ChargeHoldHeavy is reached.");

                float crossfadeSettle = 0f;
                while (crossfadeSettle < 0.08f)
                {
                    yield return null;
                    crossfadeSettle += Time.deltaTime;
                }

                Vector3 minHand = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
                Vector3 maxHand = new Vector3(float.MinValue, float.MinValue, float.MinValue);
                float sampleWindow = 0f;
                while (sampleWindow < 0.26f)
                {
                    yield return null;
                    sampleWindow += Time.deltaTime;
                    var baseCur = animator.GetCurrentAnimatorStateInfo(0);
                    if (baseCur.IsName("Run") || baseCur.IsName("StrafeRun")) keptWalkingWhileReady = true;
                    Vector3 rel = chest.InverseTransformPoint(rightHand.position);
                    minHand = Vector3.Min(minHand, rel);
                    maxHand = Vector3.Max(maxHand, rel);
                }
                float tremorSpan = (maxHand - minHand).magnitude;
                Assert.IsTrue(keptWalkingWhileReady, "Player legs must keep walking/running smoothly even at full charge ready.");
                Assert.IsTrue(tremorSpan > 0.0004f && tremorSpan < 0.05f, $"Right hand must tremble subtly in ChargeHoldHeavy (observed span={tremorSpan:F5}m).");

                Release(_keyboard.wKey);
                Release(_mouse.leftButton);
                bool launchedCharged = false;
                float launchWait = 0f;
                while (launchWait < 0.25f)
                {
                    yield return null;
                    launchWait += Time.deltaTime;
                    var cur = animator.GetCurrentAnimatorStateInfo(0);
                    var nxt = animator.GetNextAnimatorStateInfo(0);
                    if (cur.IsName("AttackHeavyCharged") || nxt.IsName("AttackHeavyCharged"))
                    {
                        launchedCharged = true;
                        break;
                    }
                }
                Assert.IsTrue(launchedCharged, "Releasing fully charged Greatsword stance must launch AttackHeavyCharged.");

                // 3) Quick tap (<0.16s): launches regular combo hit AttackHeavy0 cleanly
                float cooldownWait = 0f;
                while ((combatCtrl.CombatModel.IsAttacking || combatCtrl.CombatModel.IsAttackLocked) && cooldownWait < 2.0f)
                {
                    yield return null;
                    cooldownWait += Time.deltaTime;
                }
                Press(_mouse.leftButton);
                for (int f = 0; f < 3; f++) yield return null;
                Release(_mouse.leftButton);
                bool sawLightComboSwing = false;
                float tapWait = 0f;
                while (tapWait < 0.25f)
                {
                    yield return null;
                    tapWait += Time.deltaTime;
                    var cur = animator.GetCurrentAnimatorStateInfo(0);
                    var nxt = animator.GetNextAnimatorStateInfo(0);
                    if (cur.IsName("AttackHeavy0") || nxt.IsName("AttackHeavy0"))
                    {
                        sawLightComboSwing = true;
                        break;
                    }
                }
                Assert.IsTrue(sawLightComboSwing, "Quick Greatsword tap (<0.16s) must launch AttackHeavy0.");
            }
            finally
            {
                Release(_mouse.leftButton);
                Release(_keyboard.wKey);
            }
        }

        [UnityTest]
        public IEnumerator EldenRingLockOnSwitchAutoRetarget_HitstopFreeze_And_MeleeCleave_WorkCleanly()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.BossArenaScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;
            yield return null;

            var cam = TopDownCameraFollow.Instance;
            var solo = GameObject.Find("LocalSoloPlayer");
            var bossObj = GameObject.Find("ArenaSentinelBoss");
            var guardEastObj = GameObject.Find("ArenaGuard_East");
            var guardWestObj = GameObject.Find("ArenaGuard_West");
            Assert.IsNotNull(cam, "TopDownCameraFollow missing in BossArenaScene.");
            Assert.IsNotNull(solo, "LocalSoloPlayer missing in BossArenaScene.");
            Assert.IsNotNull(bossObj, "ArenaSentinelBoss missing in BossArenaScene.");
            Assert.IsNotNull(guardEastObj, "ArenaGuard_East missing in BossArenaScene.");
            Assert.IsNotNull(guardWestObj, "ArenaGuard_West missing in BossArenaScene.");

            var combatCtrl = solo.GetComponent<PlayerCombatController>();
            var guardEast = guardEastObj.GetComponent<ArenaGuardAI>();
            var guardWest = guardWestObj.GetComponent<ArenaGuardAI>();
            Assert.IsNotNull(combatCtrl);
            Assert.IsNotNull(guardEast);
            Assert.IsNotNull(guardWest);

            try
            {
                GameSessionState.Instance.ApplyOfflineDevTestKit(DevTestKitType.AllWeapons);
                var gsEq = GameSessionState.Instance.Profile.Equipment.Find(e => e != null && e.ItemId == "equip_sentinel_greatsword");
                Assert.IsNotNull(gsEq, "Expected equip_sentinel_greatsword in DevTestKitType.AllWeapons.");
                Assert.IsTrue(GameSessionState.Instance.EquipOffline(gsEq.Id, EquippedSlotKind.PrimaryWeapon));
                combatCtrl.CombatModel.ConfigureStats(9999f, 500f, 45, 0, 1f, 1f, resetVitals: true);
                yield return null;

                // 1) Initial lock-on shows screen-space reticle (no legacy 3D CameraLockOnReticle) and switches targets cleanly
                bool locked = cam.TryToggleLockOnOrReset();
                Assert.IsTrue(locked, "TryToggleLockOnOrReset must acquire target.");
                yield return null;
                Assert.IsTrue(cam.IsLockedOn, "Camera must be locked on.");
                Assert.IsTrue(cam.IsLockOnReticleVisible, "Screen-space glowing white lock-on reticle must be visible.");
                Assert.IsNull(GameObject.Find("CameraLockOnReticle"), "Legacy 3D sphere CameraLockOnReticle must not exist.");

                Transform firstTarget = cam.LockOnTarget;
                bool switchedRight = cam.TrySwitchLockOnTarget(1, allowWrap: true);
                Assert.IsTrue(switchedRight, "TrySwitchLockOnTarget(+1, allowWrap: true) must switch to another enemy.");
                Assert.AreNotSame(firstTarget, cam.LockOnTarget, "Switched lock-on target must differ from previous target.");
                bool switchedLeft = cam.TrySwitchLockOnTarget(-1, allowWrap: true);
                Assert.IsTrue(switchedLeft, "TrySwitchLockOnTarget(-1, allowWrap: true) must switch back/left cleanly.");

                cam.ClearLockOn();
                Assert.IsFalse(cam.IsLockedOn);
                Assert.IsFalse(cam.IsLockOnReticleVisible);

                // 2) Close-threat priority + auto-retarget when locked-on Guard dies
                Vector3 pPos = solo.transform.position;
                guardEast.transform.position = pPos + Vector3.forward * 2.5f;
                guardWest.transform.position = pPos + Vector3.forward * 2.6f + Vector3.right * 1.4f;
                Physics.SyncTransforms();
                cam.AdjustOrbit(-cam.CurrentYaw, 14f - cam.CurrentPitch, immediate: true);

                Assert.IsTrue(cam.TryToggleLockOnOrReset(), "Must lock onto nearby guard directly ahead.");
                Assert.AreEqual(guardEast.transform, cam.LockOnTarget, "Close-threat priority must prefer guard directly in front.");

                guardEast.ApplyPlayerHit(9999f);
                yield return null;
                Assert.IsTrue(guardEast.IsDefeated, "Guard must be defeated.");
                Assert.IsTrue(cam.IsLockedOn, "Lock-on must auto-retarget next valid enemy instead of clearing.");
                Assert.AreNotSame(guardEast.transform, cam.LockOnTarget, "Auto-retarget must leave defeated guard.");

                cam.ClearLockOn();

                // 3) Multi-target cleave hits both guards inside Greatsword arc + triggers white flash & knockback
                guardEast.ResetGuard();
                guardWest.ResetGuard();
                yield return null;

                pPos = solo.transform.position;
                guardEast.transform.position = pPos + Vector3.forward * 2.1f - Vector3.right * 0.45f;
                guardWest.transform.position = pPos + Vector3.forward * 2.1f + Vector3.right * 0.45f;
                Physics.SyncTransforms();
                cam.AdjustOrbit(-cam.CurrentYaw, 14f - cam.CurrentPitch, immediate: true);
                solo.transform.forward = Vector3.forward;

                float hpEastBefore = guardEast.CurrentHp;
                float hpWestBefore = guardWest.CurrentHp;
                Vector3 posEastBefore = guardEast.transform.position;
                Vector3 posWestBefore = guardWest.transform.position;

                Assert.IsTrue(combatCtrl.TriggerAttack(), "Greatsword attack must start cleanly.");
                float swingWait = 0f;
                while ((guardEast.CurrentHp >= hpEastBefore || guardWest.CurrentHp >= hpWestBefore) && swingWait < 0.70f)
                {
                    yield return null;
                    swingWait += Time.deltaTime;
                }
                Assert.Less(guardEast.CurrentHp, hpEastBefore, "Multi-target cleave must damage left guard inside swing arc.");
                Assert.Less(guardWest.CurrentHp, hpWestBefore, "Multi-target cleave must damage right guard inside swing arc.");

                yield return null;
                yield return null;
                Assert.Greater((guardEast.transform.position - posEastBefore).sqrMagnitude, 0.0001f, "Cleaved guard East must receive micro-knockback.");
                Assert.Greater((guardWest.transform.position - posWestBefore).sqrMagnitude, 0.0001f, "Cleaved guard West must receive micro-knockback.");

                // Wait for swing recovery before testing Hitstop freeze & directional shake
                float settle = 0f;
                while ((combatCtrl.CombatModel.IsAttacking || combatCtrl.CombatModel.IsAttackLocked) && settle < 1.5f)
                {
                    yield return null;
                    settle += Time.deltaTime;
                }

                // 4) Hitstop freezes player movement; clearing restores movement; directional shake stays finite
                CombatFeedbackManager.TriggerHitstopForceForTest(0.15f);
                Vector3 posBeforeHitstop = solo.transform.position;
                Press(_keyboard.wKey);
                for (int i = 0; i < 3; i++) yield return null;
                Assert.Less((solo.transform.position - posBeforeHitstop).magnitude, 0.005f, "Player movement must freeze while Hitstop is active.");

                CombatFeedbackManager.ClearHitstopForTest();
                float resumeWait = 0f;
                while (resumeWait < 0.18f)
                {
                    yield return null;
                    resumeWait += Time.deltaTime;
                }
                Assert.Greater((solo.transform.position - posBeforeHitstop).magnitude, 0.05f, "Player movement must resume smoothly once Hitstop ends.");

                cam.AddDirectionalShake(Vector3.forward, 0.35f, 0.20f);
                for (int i = 0; i < 3; i++) yield return null;
                Assert.IsFalse(float.IsNaN(cam.transform.position.x) || float.IsNaN(cam.transform.position.y) || float.IsNaN(cam.transform.position.z),
                    "Directional camera shake position must stay finite.");
            }
            finally
            {
                CombatFeedbackManager.ClearHitstopForTest();
                Release(_keyboard.wKey);
                cam?.ClearLockOn();
            }
        }

        [UnityTest]
        public IEnumerator AudioBank_FootstepSurfaceAndNaturalAmbient_ResolveInBothScenes()
        {
            var opHome = SceneManager.LoadSceneAsync(AFSceneNames.HomesteadScene, LoadSceneMode.Single);
            while (!opHome.isDone) yield return null;
            yield return null;
            yield return null;

            var homeSolo = GameObject.Find("LocalSoloPlayer");
            Assert.IsNotNull(homeSolo, "LocalSoloPlayer missing in HomesteadScene.");
            var homeSteps = homeSolo.GetComponent<PlayerFootstepController>();
            Assert.IsNotNull(homeSteps, "PlayerFootstepController must auto-attach in PlayerCombatController.Awake.");
            Assert.IsNotNull(CozyFarmBgmPlayer.Instance, "CozyFarmBgmPlayer missing in HomesteadScene.");
            Assert.IsNotNull(AudioSettingsManager.Bank, "AudioSettingsManager.Bank must load AFAudioBank.");
            Assert.AreSame(AudioSettingsManager.Bank.ambientForestDay, CozyFarmBgmPlayer.Instance.ActiveAmbientClip,
                "HomesteadScene default daytime Sunny ambient must be Forest Day.");

            var opArena = SceneManager.LoadSceneAsync(AFSceneNames.BossArenaScene, LoadSceneMode.Single);
            while (!opArena.isDone) yield return null;
            yield return null;
            yield return null;

            var arenaSolo = GameObject.Find("LocalSoloPlayer");
            Assert.IsNotNull(arenaSolo, "LocalSoloPlayer missing in BossArenaScene.");
            var arenaSteps = arenaSolo.GetComponent<PlayerFootstepController>();
            Assert.IsNotNull(arenaSteps, "PlayerFootstepController must auto-attach in BossArenaScene.");
            Assert.AreEqual(FootstepSurface.Stone, arenaSteps.DetectSurface(), "BossArenaScene ground surface must resolve to Stone.");
            Assert.IsNotNull(CozyFarmBgmPlayer.Instance, "CozyFarmBgmPlayer missing in BossArenaScene.");
            Assert.AreSame(AudioSettingsManager.Bank.ambientArenaCave, CozyFarmBgmPlayer.Instance.ActiveAmbientClip,
                "BossArenaScene ambient must resolve to Cave.");
        }

        [UnityTest]
        public IEnumerator CombatVfx_ChargeParticles_ParryClashes_And_TieredProjectiles_SpawnCleanly()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.HomesteadScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            var solo = GameObject.Find("LocalSoloPlayer");
            Assert.IsNotNull(solo, "LocalSoloPlayer missing in HomesteadScene.");
            var combatCtrl = solo.GetComponent<PlayerCombatController>();
            var chargeVfx = solo.GetComponent<GreatswordChargeVfxController>();
            Assert.IsNotNull(combatCtrl);
            Assert.IsNotNull(chargeVfx, "GreatswordChargeVfxController must auto-attach in PlayerCombatController.Awake.");

            var spawnedProjs = new System.Collections.Generic.List<CombatProjectile>();
            try
            {
                GameSessionState.Instance.ApplyOfflineDevTestKit(DevTestKitType.AllWeapons);
                var gsEq = GameSessionState.Instance.Profile.Equipment.Find(e => e != null && e.ItemId == "equip_sentinel_greatsword");
                Assert.IsNotNull(gsEq);
                Assert.IsTrue(GameSessionState.Instance.EquipOffline(gsEq.Id, EquippedSlotKind.PrimaryWeapon));
                combatCtrl.CombatModel.ConfigureStats(500f, 500f, 20, 0, 1f, 1f, resetVitals: true);
                yield return null;

                Set(_mouse.position, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
                Release(_mouse.leftButton);
                yield return null;

                // 1) Partial hold emits gather motes without ready aura; full hold emits ready aura
                Press(_mouse.leftButton);
                float elapsed = 0f;
                while (elapsed < 0.38f)
                {
                    yield return null;
                    elapsed += Time.deltaTime;
                }
                Assert.IsTrue(chargeVfx.IsGatherEmitting, "GreatswordChargeVfxController must emit gather motes while charging.");
                Assert.IsFalse(chargeVfx.IsReadyEmitting, "Ready aura must not emit before 0.70s threshold.");

                while (elapsed < 0.82f)
                {
                    yield return null;
                    elapsed += Time.deltaTime;
                }
                Assert.IsTrue(combatCtrl.CombatModel.IsChargeReady, "Greatsword must reach full charge.");
                Assert.IsTrue(chargeVfx.IsReadyEmitting, "Ready aura must emit at full charge.");

                Release(_mouse.leftButton);
                yield return null;
                Assert.IsFalse(chargeVfx.IsGatherEmitting, "Charge gather VFX must stop after release.");
                Assert.IsFalse(chargeVfx.IsReadyEmitting, "Charge ready VFX must stop after release.");

                // 2) URP CombatFeedbackManager particle & hollow-ring VFX spawn cleanly without legacy primitive spheres
                Vector3 fxPos = solo.transform.position + Vector3.forward * 2.0f + Vector3.up * 1.0f;
                CombatFeedbackManager.SpawnParryClashVfx(fxPos, Vector3.forward, isBossBreak: true);
                CombatFeedbackManager.SpawnBlockClashVfx(fxPos, Vector3.forward);
                CombatFeedbackManager.SpawnChargedSlamVfx(solo.transform.position + Vector3.forward * 2.0f, Vector3.forward);
                CombatFeedbackManager.SpawnSpellExplosionVfx(fxPos, 0, Color.cyan);
                CombatFeedbackManager.SpawnSpellExplosionVfx(fxPos, 1, new Color(1f, 0.5f, 0.14f));
                CombatFeedbackManager.SpawnSpellExplosionVfx(fxPos, 2, new Color(0.78f, 0.32f, 1f));
                CombatFeedbackManager.SpawnArrowImpactVfx(fxPos, Vector3.forward, fullDraw: true);
                yield return null;

                Assert.IsNull(GameObject.Find("VFX_Burst"), "Legacy opaque PrimitiveType.Sphere VFX_Burst must no longer be spawned.");
                Assert.IsNotNull(GameObject.Find("VFX_GlintFlare"), "URP billboard VFX_GlintFlare must exist.");
                Assert.IsNotNull(GameObject.Find("VFX_ShockwaveRing"), "URP hollow ring VFX_ShockwaveRing must exist.");
                Assert.IsNotNull(GameObject.Find("VFX_SparkBurstPS"), "URP ParticleSystem VFX_SparkBurstPS must exist.");
                Assert.IsNotNull(GameObject.Find("VFX_DustCloudPS"), "URP ParticleSystem VFX_DustCloudPS must exist.");

                // 3) Tiered Staff projectiles carry TrailRenderer + ParticleSystem
                for (int tier = 0; tier <= 2; tier++)
                {
                    var proj = CombatProjectile.Spawn(
                        fxPos,
                        Vector3.forward,
                        14f,
                        15f,
                        fromPlayer: true,
                        Color.cyan,
                        hasAuthority: false,
                        spellTier: tier);
                    spawnedProjs.Add(proj);
                    Assert.IsNotNull(proj.GetComponent<TrailRenderer>(), $"Staff tier {tier} projectile must have TrailRenderer.");
                    Assert.IsNotNull(proj.GetComponentInChildren<ParticleSystem>(), $"Staff tier {tier} projectile must have ParticleSystem.");
                }
            }
            finally
            {
                Release(_mouse.leftButton);
                for (int i = 0; i < spawnedProjs.Count; i++)
                {
                    if (spawnedProjs[i] != null) UnityEngine.Object.DestroyImmediate(spawnedProjs[i].gameObject);
                }
            }
        }

        [UnityTest]
        public IEnumerator HomesteadPhase1_CozyValleyLayout_WaterAndPathLanterns_LoadCleanly()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.HomesteadScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            var ground = GameObject.Find("Ground");
            Assert.IsNotNull(ground, "Ground missing in HomesteadScene.");
            var groundMr = ground.GetComponent<MeshRenderer>();
            Assert.IsNotNull(groundMr?.sharedMaterial?.shader);
            Assert.AreEqual("AF/CozyMeadowGround", groundMr.sharedMaterial.shader.name);

            var solo = GameObject.Find("LocalSoloPlayer");
            Assert.IsNotNull(solo, "LocalSoloPlayer missing in HomesteadScene.");
            var footsteps = solo.GetComponent<PlayerFootstepController>();
            Assert.IsNotNull(footsteps);
            Assert.AreEqual(FootstepSurface.Grass, footsteps.DetectSurface(),
                "Homestead Ground must resolve FootstepSurface.Grass.");

            Assert.IsNotNull(GameObject.Find("HomesteadValleyBackdrop"), "HomesteadValleyBackdrop missing.");
            Assert.IsNotNull(GameObject.Find("HomesteadPathsRoot"), "HomesteadPathsRoot missing.");
            Assert.IsNotNull(GameObject.Find("GateArch_South"), "GateArch_South missing.");
            Assert.IsNotNull(GameObject.Find("QuarryCliffBackdrop_0"), "QuarryCliffBackdrop_0 missing.");

            var pondWater = GameObject.Find("FishingSpot/PondWater");
            Assert.IsNotNull(pondWater, "FishingSpot/PondWater missing.");
            var pondMr = pondWater.GetComponent<MeshRenderer>();
            Assert.IsNotNull(pondMr?.sharedMaterial?.shader);
            Assert.AreEqual("AF/CozyWater", pondMr.sharedMaterial.shader.name);

            var boundary = GameObject.Find("HomesteadGridBoundary");
            Assert.IsNotNull(boundary, "HomesteadGridBoundary missing.");
            Assert.IsNotNull(boundary.transform.Find("BorderSouth_W"), "Split BorderSouth_W curb missing.");
            Assert.IsNotNull(boundary.transform.Find("BorderSouth_E"), "Split BorderSouth_E curb missing.");
            Assert.IsNull(boundary.transform.Find("BorderSouth"), "Legacy solid BorderSouth bar must not block South road.");

            Assert.IsNotNull(HomesteadDayNightController.Instance, "HomesteadDayNightController missing.");
            HomesteadDayNightController.Instance.SetTimeOfDay(0.92f); // Night
            var pathLights = new System.Collections.Generic.List<Light>();
            var allLights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < allLights.Length; i++)
            {
                var l = allLights[i];
                if (l != null && l.type == LightType.Point && l.transform.parent != null &&
                    l.transform.parent.name.StartsWith("PathLantern_", StringComparison.Ordinal))
                {
                    pathLights.Add(l);
                    Assert.Greater(l.intensity, 2.0f, $"Nighttime intensity on {l.transform.parent.name} must boost above 2.0.");
                }
            }
            Assert.GreaterOrEqual(pathLights.Count, 6, "Expected at least 6 PathLantern point lights in HomesteadScene.");
        }

        [UnityTest]
        public IEnumerator HomesteadPhase2_MultiColorStations_PlotFrame_And_5LifeTools_WorkCleanly()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.HomesteadScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            string[] cozyStations =
            {
                "FarmCottageBed",
                "FarmShopStand",
                "PortalToBossArena",
                "AlchemyCauldronStation",
                "ShippingBin",
                "VillageOrderBoard"
            };
            for (int i = 0; i < cozyStations.Length; i++)
            {
                var go = GameObject.Find(cozyStations[i]);
                Assert.IsNotNull(go, $"{cozyStations[i]} missing.");
                var mr = go.GetComponent<MeshRenderer>();
                Assert.IsNotNull(mr?.sharedMaterial?.shader, $"{cozyStations[i]} renderer/material missing.");
                Assert.AreEqual("AF/StylizedToon", mr.sharedMaterial.shader.name);
                Assert.GreaterOrEqual(mr.sharedMaterial.GetFloat("_UseVertexColor"), 0.99f,
                    $"{cozyStations[i]} must use vertex-colored AF/StylizedToon.");
            }

            Assert.IsNotNull(GameObject.Find("PortalToBossArena/PortalInnerEnergy"),
                "PortalToBossArena/PortalInnerEnergy child missing.");

            GameSessionState.Instance.EnsureOfflineStarterHomestead();
            Assert.IsNotNull(HomesteadGridManager.Instance, "HomesteadGridManager missing.");
            HomesteadGridManager.Instance.RebuildFromSession();
            yield return null;

            var plot = UnityEngine.Object.FindFirstObjectByType<HomesteadPlotInteractable>();
            Assert.IsNotNull(plot, "Starter HomesteadPlotInteractable missing.");
            Assert.IsNotNull(plot.transform.Find("PlotTimberFrame"), "FarmPlot must have separate PlotTimberFrame child.");
            var cropVisual = plot.transform.Find("CropVisual");
            Assert.IsNotNull(cropVisual, "CropVisual child missing.");
            var cropMr = cropVisual.GetComponent<MeshRenderer>();
            Assert.IsNotNull(cropMr?.sharedMaterial);
            Assert.AreEqual("AF/StylizedToon", cropMr.sharedMaterial.shader.name);
            Assert.GreaterOrEqual(cropMr.sharedMaterial.GetFloat("_UseVertexColor"), 0.99f);

            var solo = GameObject.Find("LocalSoloPlayer");
            Assert.IsNotNull(solo, "LocalSoloPlayer missing.");
            var haon = solo.GetComponent<HaonAvatarController>();
            var animDriver = solo.GetComponent<PlayerAnimationDriver>();
            Assert.IsNotNull(haon, "HaonAvatarController missing.");
            Assert.IsNotNull(animDriver, "PlayerAnimationDriver missing.");

            Assert.IsTrue(haon.HasLifeToolVisual(HaonToolKind.Shovel), "Missing Shovel/Hoe visual.");
            Assert.IsTrue(haon.HasLifeToolVisual(HaonToolKind.WateringCan), "Missing WateringCan visual.");
            Assert.IsTrue(haon.HasLifeToolVisual(HaonToolKind.Axe), "Missing Axe visual.");
            Assert.IsTrue(haon.HasLifeToolVisual(HaonToolKind.Pickaxe), "Missing Pickaxe visual.");
            Assert.IsTrue(haon.HasLifeToolVisual(HaonToolKind.FishingRod), "Missing FishingRod visual.");

            animDriver.TriggerFarmAction(0);
            Assert.AreEqual(HaonToolKind.Shovel, haon.ActiveToolKind);
            animDriver.TriggerFarmAction(1);
            Assert.AreEqual(HaonToolKind.WateringCan, haon.ActiveToolKind);
            animDriver.TriggerFarmAction(3);
            Assert.AreEqual(HaonToolKind.Axe, haon.ActiveToolKind);
            animDriver.TriggerFarmAction(4);
            Assert.AreEqual(HaonToolKind.Pickaxe, haon.ActiveToolKind);
            animDriver.SetFishingAnimMode(2);
            Assert.AreEqual(HaonToolKind.FishingRod, haon.ActiveToolKind);
            animDriver.SetFishingAnimMode(0);
        }

        [UnityTest]
        public IEnumerator HomesteadPhase3_CompactHoe_AtmosphereFireflies_RainParticles_And_LifeFeelVfx_WorkCleanly()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.HomesteadScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            var solo = GameObject.Find("LocalSoloPlayer");
            Assert.IsNotNull(solo, "LocalSoloPlayer missing.");
            var haon = solo.GetComponent<HaonAvatarController>();
            Assert.IsNotNull(haon, "HaonAvatarController missing.");

            haon.ShowTemporaryTool(HaonToolKind.Shovel, 1.0f);
            yield return null;
            var hoeObj = haon.GetLifeToolObject(HaonToolKind.Shovel);
            Assert.IsNotNull(hoeObj, "Hoe visual object missing.");
            var hoeMf = hoeObj.GetComponentInChildren<MeshFilter>(true);
            Assert.IsNotNull(hoeMf?.sharedMesh, "Hoe MeshFilter missing.");
            Assert.AreEqual("Mesh_Tool_Hoe", hoeMf.sharedMesh.name, "Planting tool must use compact procedural Mesh_Tool_Hoe rather than legacy Haon dummy.");
            var hoeMr = hoeObj.GetComponentInChildren<MeshRenderer>(true);
            Assert.IsNotNull(hoeMr, "Hoe MeshRenderer missing.");
            float hoeExtent = Mathf.Max(hoeMr.bounds.size.x, Mathf.Max(hoeMr.bounds.size.y, hoeMr.bounds.size.z));
            Assert.LessOrEqual(hoeExtent, 0.58f, $"Planting Hoe must be compact chibi-sized (actual={hoeExtent:F3}).");

            HaonToolKind[] allTools =
            {
                HaonToolKind.Shovel,
                HaonToolKind.WateringCan,
                HaonToolKind.Axe,
                HaonToolKind.Pickaxe,
                HaonToolKind.FishingRod
            };
            for (int t = 0; t < allTools.Length; t++)
            {
                var toolGo = haon.GetLifeToolObject(allTools[t]);
                Assert.IsNotNull(toolGo, $"{allTools[t]} visual object missing.");
                var toolMr = toolGo.GetComponentInChildren<MeshRenderer>(true);
                Assert.IsNotNull(toolMr?.sharedMaterial?.shader, $"{allTools[t]} material/shader missing.");
                Assert.AreEqual("AF/StylizedToon", toolMr.sharedMaterial.shader.name, $"{allTools[t]} must use AF/StylizedToon.");
                Assert.GreaterOrEqual(toolMr.sharedMaterial.GetFloat("_UseVertexColor"), 0.99f, $"{allTools[t]} must render vertex-colored Cozy tool.");
            }

            var atmo = HomesteadAtmosphereController.Instance;
            Assert.IsNotNull(atmo, "HomesteadAtmosphereController missing.");
            Assert.IsNotNull(atmo.FirefliesParticleSystem, "FirefliesParticleSystem missing.");
            Assert.IsNotNull(atmo.DayPetalsParticleSystem, "DayPetalsParticleSystem missing.");
            Assert.IsNotNull(atmo.PondRainRipplesParticleSystem, "PondRainRipplesParticleSystem missing.");
            Assert.GreaterOrEqual(atmo.ActiveStationFxCount, 4, "Expected at least 4 living station FX in HomesteadScene.");

            var dn = HomesteadDayNightController.Instance;
            Assert.IsNotNull(dn, "HomesteadDayNightController missing.");
            dn.SetTimeOfDay(0.92f); // Night
            yield return null;
            Assert.IsTrue(atmo.FirefliesParticleSystem.emission.enabled, "Fireflies must emit at night.");
            Assert.IsFalse(atmo.DayPetalsParticleSystem.emission.enabled, "Day petals must stop at night.");

            dn.SetTimeOfDay(0.45f); // Midday
            yield return null;
            Assert.IsFalse(atmo.FirefliesParticleSystem.emission.enabled, "Fireflies must stop during daytime.");
            Assert.IsTrue(atmo.DayPetalsParticleSystem.emission.enabled, "Day petals must emit during sunny daytime.");

            var weather = HomesteadWeatherController.Instance;
            Assert.IsNotNull(weather, "HomesteadWeatherController missing.");
            Assert.IsNotNull(weather.RainParticleSystem, "RainParticleSystem missing.");
            GameSessionState.Instance.EnsureOfflineStarterHomestead();
            GameSessionState.Instance.SetWeatherOffline(HomesteadWeather.Rainy);
            yield return null;
            Assert.IsTrue(weather.RainParticleSystem.emission.enabled, "RainParticleSystem must emit during Rainy weather.");
            Assert.IsTrue(atmo.PondRainRipplesParticleSystem.emission.enabled, "Pond ripples must emit during Rainy weather.");

            GameSessionState.Instance.SetWeatherOffline(HomesteadWeather.Sunny);
            yield return null;
            Assert.IsFalse(weather.RainParticleSystem.emission.enabled, "RainParticleSystem must stop during Sunny weather.");
            Assert.IsFalse(atmo.PondRainRipplesParticleSystem.emission.enabled, "Pond ripples must stop during Sunny weather.");

            FarmFeedbackVfx.SpawnDirtPuff(solo.transform.position);
            FarmFeedbackVfx.SpawnWaterSplash(solo.transform.position);
            FarmFeedbackVfx.SpawnSprinklerSpray(solo.transform.position);
            FarmFeedbackVfx.SpawnWoodChopVfx(solo.transform.position);
            FarmFeedbackVfx.SpawnOreStrikeVfx(solo.transform.position, Color.cyan);
            FarmFeedbackVfx.SpawnHarvestBurst(solo.transform.position, Color.yellow, isGold: true);
            yield return null;

            dn.SetTimeOfDay(0.29f);
        }

        [UnityTest]
        public IEnumerator FishingVisuals_UsesHandHeldRodTip_HidesFloatingRod_AndAllowsFreeCameraOrbit()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.HomesteadScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            var solo = GameObject.Find("LocalSoloPlayer");
            var spotGo = GameObject.Find("FishingSpot");
            Assert.IsNotNull(solo, "LocalSoloPlayer missing.");
            Assert.IsNotNull(spotGo, "FishingSpot missing.");

            var haon = solo.GetComponent<HaonAvatarController>();
            var spot = spotGo.GetComponent<FishingSpotInteractable>();
            var worldFx = FishingWorldVisualController.Instance;
            var cam = TopDownCameraFollow.Instance;
            Assert.IsNotNull(haon);
            Assert.IsNotNull(spot);
            Assert.IsNotNull(worldFx);
            Assert.IsNotNull(cam);

            Transform shieldTr = null;
            foreach (var tr in solo.GetComponentsInChildren<Transform>(true))
            {
                if (tr.name == "Prop_Shield")
                {
                    shieldTr = tr;
                    break;
                }
            }
            Assert.IsNotNull(shieldTr, "Prop_Shield missing.");
            Assert.IsTrue(shieldTr.gameObject.activeSelf, "Shield should be visible initially before fishing.");

            try
            {
                spot.Interact(solo);
                yield return null;

                Assert.IsTrue(FishingMinigameUI.Instance.IsOpen, "FishingMinigameUI must open.");
                Assert.IsFalse(FishingMinigameUI.Instance.RequiresCursorModal, "Active fishing CastAim must NOT lock camera as cursor modal.");
                Assert.IsFalse(cam.HasBlockingModalOpen, "TopDownCameraFollow must allow free orbit during active fishing.");

                worldFx.SetPhase(FishingVisualPhase.BobberWait, solo.transform);
                yield return null;

                Assert.IsFalse(worldFx.IsFloatingLegacyRodActive, "Duplicate floating ActiveFishingRod must stay inactive when player holds Prop_FishingRod.");
                Assert.IsFalse(shieldTr.gameObject.activeSelf, "Shield must stay hidden while holding FishingRod.");
                Assert.IsTrue(haon.TryGetFishingRodTipWorld(out Vector3 tipWorld), "Hand-held Prop_FishingRod tip missing.");
                Assert.Less(Vector3.Distance(worldFx.CurrentLineStartWorld, tipWorld), 0.06f,
                    $"Fishing line must originate from hand-held rod tip (lineStart={worldFx.CurrentLineStartWorld}, tip={tipWorld}).");

                FishingMinigameUI.Instance.ShowCatchReveal(new AF.Shared.Dtos.FishingCatchV2ResponseDto
                {
                    SpeciesId = "fish_carp",
                    Rarity = FishRarity.Common,
                    LengthCm = 35.0f,
                    WeightKg = 1.2f
                }, 1, null);
                Assert.IsTrue(FishingMinigameUI.Instance.RequiresCursorModal, "CatchReveal popup must unlock cursor as modal.");
                Assert.IsTrue(cam.HasBlockingModalOpen, "CatchReveal popup must report blocking modal.");
            }
            finally
            {
                FishingMinigameUI.Instance?.Close();
            }

            yield return null;
            Assert.IsTrue(shieldTr.gameObject.activeSelf, "Shield must restore once fishing ends.");
        }

        [UnityTest]
        public IEnumerator HomesteadPhase4_BuildMode2CameraGridDragPaint_And_HomesteadTierUpgrades_WorkCleanly()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.HomesteadScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            var solo = GameObject.Find("LocalSoloPlayer");
            var bedGo = GameObject.Find("FarmCottageBed");
            var buildCtrl = UnityEngine.Object.FindFirstObjectByType<HomesteadBuildModeController>();
            var gridMgr = UnityEngine.Object.FindFirstObjectByType<HomesteadGridManager>();
            var buildBar = HomesteadBuildBarUI.Instance ?? UnityEngine.Object.FindFirstObjectByType<HomesteadBuildBarUI>();
            var cam = TopDownCameraFollow.Instance;

            Assert.IsNotNull(solo, "LocalSoloPlayer missing.");
            Assert.IsNotNull(bedGo, "FarmCottageBed missing.");
            Assert.IsNotNull(buildCtrl, "HomesteadBuildModeController missing.");
            Assert.IsNotNull(gridMgr, "HomesteadGridManager missing.");
            Assert.IsNotNull(buildBar, "HomesteadBuildBarUI missing.");
            Assert.IsNotNull(cam, "TopDownCameraFollow missing.");

            var farmBed = bedGo.GetComponent<FarmBedInteractable>();
            var tierVisual = bedGo.GetComponent<HomesteadTierVisualController>();
            var bedMeshFilter = bedGo.GetComponent<MeshFilter>();
            Assert.IsNotNull(farmBed, "FarmBedInteractable missing.");
            Assert.IsNotNull(tierVisual, "HomesteadTierVisualController missing on FarmCottageBed.");
            Assert.IsNotNull(bedMeshFilter, "Bed MeshFilter missing.");

            var session = GameSessionState.Instance;
            session.SetHomesteadTierForTest(1);
            yield return null;

            try
            {
                // 1. Verify Homestead Tier 1 -> 2 -> 3 upgrades + Manor mesh swap + Stamina perks
                var statsT1 = session.GetEffectiveCombatStats();
                session.Profile.Gold += 2000;
                session.AddLocalInventory("mat_wood", 60);
                session.AddLocalInventory("mat_stone", 60);

                Assert.IsTrue(farmBed.TryUpgradeHomesteadFromPlayer(solo), "Tier 1->2 upgrade should succeed with resources.");
                yield return null;
                Assert.AreEqual(2, session.HomesteadTier);
                Assert.AreEqual("Mesh_BedCottage_Tier2", bedMeshFilter.sharedMesh.name);
                var statsT2 = session.GetEffectiveCombatStats();
                Assert.AreEqual(statsT1.MaxStamina + 15f, statsT2.MaxStamina, 0.01f);
                Assert.AreEqual(statsT1.StaminaRegenMultiplier + 0.10f, statsT2.StaminaRegenMultiplier, 0.001f);

                Assert.IsTrue(farmBed.TryUpgradeHomesteadFromPlayer(solo), "Tier 2->3 upgrade should succeed with resources.");
                yield return null;
                Assert.AreEqual(3, session.HomesteadTier);
                Assert.AreEqual("Mesh_BedCottage_Tier3", bedMeshFilter.sharedMesh.name);
                var statsT3 = session.GetEffectiveCombatStats();
                Assert.AreEqual(statsT1.MaxStamina + 30f, statsT3.MaxStamina, 0.01f);
                Assert.AreEqual(statsT1.StaminaRegenMultiplier + 0.20f, statsT3.StaminaRegenMultiplier, 0.001f);

                Assert.IsFalse(farmBed.TryUpgradeHomesteadFromPlayer(solo), "Cannot upgrade past Tier 3.");

                // 2. Verify Build Mode 2.0 Overhead Camera + Cursor Grid + UI + Drag-Paint + Esc exit
                float prevPitch = cam.TargetPitch;
                float prevDist = cam.TargetDistance;

                Set(_mouse.position, new Vector2(Screen.width * 0.5f, Screen.height * 0.65f));
                yield return null;

                buildCtrl.SelectStructure(HomesteadStructureType.StonePath);
                buildCtrl.SetBuildMode(true);

                int paintX = -1;
                int paintY = -1;
                for (int x = 1; x <= 18 && paintX < 0; x++)
                {
                    for (int y = 1; y <= 17; y++)
                    {
                        if (!gridMgr.IsCellOccupied(x, y) && !gridMgr.IsCellOccupied(x, y + 1))
                        {
                            paintX = x;
                            paintY = y;
                            break;
                        }
                    }
                }
                Assert.GreaterOrEqual(paintX, 0, "Expected an unoccupied adjacent grid pair for drag-paint test.");

                buildCtrl.SetTestHoverCell(paintX, paintY);
                yield return null;
                yield return null;

                Assert.IsTrue(buildCtrl.IsBuildModeActive);
                Assert.IsTrue(cam.IsBuildCameraOverrideActive, "Build Mode 2.0 camera override must activate.");
                Assert.AreEqual(52f, cam.TargetPitch, 0.5f, "Build Mode camera must tilt to 52 deg overhead.");
                Assert.AreEqual(15.5f, cam.TargetDistance, 0.5f, "Build Mode camera must zoom to 15.5m overview.");
                Assert.IsTrue(buildCtrl.IsCursorGridOverlayVisible, "Cursor local 5x5 grid overlay must be visible.");

                var barTransform = buildBar.transform.Find("HomesteadBuildBar");
                Assert.IsNotNull(barTransform);
                Assert.IsNotNull(barTransform.Find("HeaderRow/Resources"), "BuildBar HeaderRow/Resources missing.");
                Assert.IsNotNull(barTransform.Find("ToolsRow/UpgradeBaseBtn"), "BuildBar ToolsRow/UpgradeBaseBtn missing.");
                var rotBadge = barTransform.Find("HeaderRow/RotationBadge")?.GetComponent<TMPro.TextMeshProUGUI>();
                Assert.IsNotNull(rotBadge);
                StringAssert.Contains("[Kéo đặt hàng loạt]", rotBadge.text);

                // Drag-paint two adjacent StonePath cells (paintX, paintY) -> (paintX, paintY + 1)
                buildCtrl.SetTestHoverCell(paintX, paintY);
                yield return null;
                Press(_mouse.leftButton);
                yield return null;
                buildCtrl.SetTestHoverCell(paintX, paintY + 1);
                yield return null;
                Release(_mouse.leftButton);
                yield return null;

                var placed1 = gridMgr.FindStructureAtCell(paintX, paintY);
                var placed2 = gridMgr.FindStructureAtCell(paintX, paintY + 1);
                Assert.IsNotNull(placed1, $"Drag-paint start cell ({paintX},{paintY}) must place StonePath.");
                Assert.IsNotNull(placed2, $"Drag-paint dragged cell ({paintX},{paintY + 1}) must place StonePath.");
                Assert.AreEqual(HomesteadStructureType.StonePath, placed1.StructureType);
                Assert.AreEqual(HomesteadStructureType.StonePath, placed2.StructureType);

                // Exit via Escape key and verify camera & grid restore
                Press(_keyboard.escapeKey);
                yield return null;
                Release(_keyboard.escapeKey);
                yield return null;

                Assert.IsFalse(buildCtrl.IsBuildModeActive, "Escape must exit Build Mode.");
                Assert.IsFalse(buildCtrl.IsCursorGridOverlayVisible, "Cursor grid overlay must hide when Build Mode exits.");
                Assert.IsFalse(cam.IsBuildCameraOverrideActive, "Camera build override must deactivate on exit.");
                Assert.AreEqual(prevPitch, cam.TargetPitch, 0.5f, "Camera pitch must restore on Build Mode exit.");
                Assert.AreEqual(prevDist, cam.TargetDistance, 0.5f, "Camera distance must restore on Build Mode exit.");
            }
            finally
            {
                buildCtrl.ClearTestHoverCell();
                buildCtrl.SetBuildMode(false);
                session.SetHomesteadTierForTest(1);
            }
        }

        [UnityTest]
        public IEnumerator LiquidGlassUi_RpgMenuMotionSlidingTabsAndInventorySplitView_WorkCleanly()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.HomesteadScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            var rpg = RpgMenuController.Instance;
            Assert.IsNotNull(rpg, "RpgMenuController.Instance missing.");
            bool prevGlassBlur = ClientRuntimeConfig.LoadLiquidGlassBlur();

            try
            {
                rpg.SetOpen(false);
                yield return null;
                Assert.AreEqual(0, AFLiquidGlassSurface.ActiveBackdropCount,
                    "Liquid glass blur capture must stay completely off (0 active surfaces) during gameplay when all menus are closed.");

                rpg.OpenTab(RpgTab.Inventory);
                yield return null;

                Assert.IsTrue(rpg.IsOpen);
                Assert.Greater(AFLiquidGlassSurface.ActiveBackdropCount, 0,
                    "Opening RpgMenu must activate AFLiquidGlassSurface backdrop tracking.");

                var modalWindow = rpg.transform.Find("RpgMenuModal/Window");
                Assert.IsNotNull(modalWindow, "RpgMenuModal/Window missing.");
                var windowImg = modalWindow.GetComponent<UnityEngine.UI.Image>();
                Assert.IsNotNull(windowImg?.material, "RpgMenu window must use Liquid Glass material.");
                Assert.AreEqual("AF/LiquidGlassUI", windowImg.material.shader.name);
                Assert.IsNotNull(modalWindow.GetComponent<AFGlassModalAnimator>(), "Window must attach AFGlassModalAnimator.");

                var tabBar = rpg.transform.Find("RpgMenuModal/Window/TabBar");
                Assert.IsNotNull(tabBar?.GetComponent<AFSlidingTabIndicator>(), "TabBar must have AFSlidingTabIndicator.");
                Assert.IsNotNull(tabBar.Find("SlidingTabPill"), "TabBar SlidingTabPill missing.");

                // Verify minimalist 2-column Inventory layout & compact 40px filter bar
                var filterRow = rpg.transform.Find("RpgMenuModal/Window/Body/Content_Inventory/InventoryFilterRow") as RectTransform;
                var detailPanel = rpg.transform.Find("RpgMenuModal/Window/Body/Content_Inventory/InventorySplit/ItemDetailPanel") as RectTransform;
                Assert.IsNotNull(filterRow, "Compact InventoryFilterRow missing.");
                Assert.IsNotNull(detailPanel, "Inventory ItemDetailPanel missing.");
                Assert.LessOrEqual(filterRow.rect.height, 46f, "Filter bar must remain compact (~40px) with no giant wasted gap.");
                Assert.Greater(detailPanel.rect.width, 200f, "Detail inspector panel must occupy right split column.");

                // Switch tabs and verify Liquid Glass Settings toggle
                rpg.OpenTab(RpgTab.Settings);
                yield return null;

                var glassToggleBtn = rpg.transform.Find("RpgMenuModal/Window/Body/Content_Settings/SettingsScroll/Viewport/Content/AudioCard/LiquidGlassRow/LiquidGlassToggleBtn")?.GetComponent<UnityEngine.UI.Button>();
                Assert.IsNotNull(glassToggleBtn, "LiquidGlassToggleBtn missing in Settings AudioCard.");

                ClientRuntimeConfig.SaveLiquidGlassBlur(true);
                glassToggleBtn.onClick.Invoke();
                yield return null;
                Assert.IsFalse(ClientRuntimeConfig.LoadLiquidGlassBlur(), "Clicking LiquidGlassToggleBtn must disable Liquid Glass Blur.");

                glassToggleBtn.onClick.Invoke();
                yield return null;
                Assert.IsTrue(ClientRuntimeConfig.LoadLiquidGlassBlur(), "Clicking LiquidGlassToggleBtn again must re-enable Liquid Glass Blur.");

                rpg.SetOpen(false);
                yield return null;
                Assert.AreEqual(0, AFLiquidGlassSurface.ActiveBackdropCount, "Closing RpgMenu must disable backdrop blur pass.");
            }
            finally
            {
                rpg.SetOpen(false);
                ClientRuntimeConfig.SaveLiquidGlassBlur(prevGlassBlur);
            }
        }

        private static float MeasureLowestSkinnedVertexY(GameObject root, string filterPrefix = null)
        {
            float minY = float.MaxValue;
            var renderers = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var tempMesh = new Mesh();
            try
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    var smr = renderers[i];
                    if (smr == null || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
                    if (!string.IsNullOrEmpty(filterPrefix)
                        && !smr.gameObject.name.StartsWith(filterPrefix, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    smr.BakeMesh(tempMesh, false);
                    var verts = tempMesh.vertices;
                    Vector3 smrPos = smr.transform.position;
                    Quaternion smrRot = smr.transform.rotation;
                    for (int v = 0; v < verts.Length; v++)
                    {
                        float worldY = (smrPos + smrRot * verts[v]).y;
                        if (worldY < minY) minY = worldY;
                    }
                }
            }
            finally
            {
                UnityEngine.Object.Destroy(tempMesh);
            }
            return minY;
        }
    }
}

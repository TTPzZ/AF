using System.Collections.Generic;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.Editor;
using AF.Client.Homestead;
using AF.Client.UI;
using AF.Client.Visuals;
using AF.Shared.Catalog;
using AF.Shared.Enums;
using AF.Shared.Localization;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace AF.Client.Tests.EditMode
{
    public class Milestone11VisualOverhaulEditModeTests
    {
        [Test]
        public void CustomUrpShaders_AndStylizedTextures_ExistAndCompile()
        {
            Assert.IsNotNull(Shader.Find("AF/StylizedToon"), "AF/StylizedToon shader must exist and compile.");
            Assert.IsNotNull(Shader.Find("AF/GlowingSlashVfx"), "AF/GlowingSlashVfx shader must exist and compile.");

            string[] expectedTextures =
            {
                "Tex_StylizedGrass",
                "Tex_StylizedStoneRoad",
                "Tex_StylizedArenaFloor",
                "Tex_StylizedSoil",
                "Tex_SoftBlobShadow",
                "Tex_SlashEnergy",
                "Tex_CircleFill",
                "Tex_CircleRing"
            };

            foreach (var texName in expectedTextures)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Textures/{texName}.png");
                Assert.IsNotNull(tex, $"Missing stylized texture: {texName}.png");
            }
        }

        [Test]
        public void PlayerAndBossPrefabs_IncludeMilestone11HaonSdAndBossUpgrades()
        {
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/PlayerNetworkPrefab.prefab");
            Assert.IsNotNull(playerPrefab);

            var haon = playerPrefab.GetComponent<HaonAvatarController>();
            Assert.IsNotNull(haon, "PlayerNetworkPrefab must include HaonAvatarController.");
            Assert.IsTrue(haon.HasLoadedVariantPrefab, "HaonAvatarController must reference Haon SD character variant prefabs.");
            Assert.IsNotNull(playerPrefab.GetComponent<GroundSkillIndicator>(), "PlayerNetworkPrefab must include GroundSkillIndicator.");
            Assert.IsNotNull(playerPrefab.transform.Find("ModelSlot/ProceduralHeroRig"), "ProceduralHeroRig compatibility must remain intact.");

            var bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/BossNetworkPrefab.prefab");
            Assert.IsNotNull(bossPrefab);
            Assert.IsNotNull(bossPrefab.transform.Find("BossHips/BossTorso/BossRightArm/BossWeaponPivot"));
            Assert.IsNotNull(bossPrefab.transform.Find("BossHips/BossTorso/BossCape"));
            Assert.IsNotNull(bossPrefab.transform.Find("BossHips/BossTorso/BossLeftArm/BossPauldronL"));
            Assert.IsNotNull(bossPrefab.transform.Find("BossHips/BossTorso/BossRightArm/BossPauldronR"));
            Assert.IsNotNull(bossPrefab.transform.Find("BossBlobShadow"));

            Assert.IsTrue(GameCatalog.Skins.ContainsKey("skin_chibi_knight"));
            Assert.AreEqual(0, GameCatalog.Skins["skin_chibi_knight"].BuyPrice);
            Assert.IsTrue(haon.TryGetCustomBinding("skin_chibi_knight", out var knightBinding));
            Assert.IsNotNull(knightBinding.prefab);

            Assert.IsTrue(GameCatalog.Skins.ContainsKey("skin_main_male"));
            Assert.AreEqual(0, GameCatalog.Skins["skin_main_male"].BuyPrice);
            Assert.IsTrue(haon.TryGetCustomBinding("skin_main_male", out var maleBinding));
            Assert.IsNotNull(maleBinding.prefab);
            Assert.IsNotNull(maleBinding.fallbackBaseMap);
            Assert.IsNotNull(maleBinding.fallbackAvatar);
            Assert.IsTrue(maleBinding.fallbackAvatar.isHuman && maleBinding.fallbackAvatar.isValid);

            Assert.IsTrue(haon.TryGetModularArmorSet(HaonAvatarController.DefaultHeavyArmorSetId, out var heavySet), "PlayerNetworkPrefab must bind DefaultHeavyArmorSetId.");
            Assert.IsNotNull(heavySet.setPrefab, "HeavyArmor setPrefab must be assigned.");
            Assert.IsNotNull(heavySet.fallbackBaseMap, "HeavyArmor fallbackBaseMap must be assigned.");
            Assert.AreEqual(5, heavySet.pieces.Count, "HeavyArmor set must expose all 5 armor slots.");
            Assert.IsTrue(haon.HasCustomLightSword, "PlayerNetworkPrefab must bind custom LightSword.fbx.");
            Assert.IsTrue(haon.HasCustomShield, "PlayerNetworkPrefab must bind custom Shield.fbx.");
            Assert.IsTrue(haon.HasCustomStaff, "PlayerNetworkPrefab must bind custom Staff.fbx.");
            Assert.IsTrue(haon.HasCustomBow, "PlayerNetworkPrefab must bind custom Bow.fbx.");

            var heavyImp = AssetImporter.GetAtPath(AFAssetPaths.HeavyArmorSetFbx) as ModelImporter;
            Assert.IsNotNull(heavyImp, $"Missing ModelImporter for {AFAssetPaths.HeavyArmorSetFbx}");
            Assert.AreEqual(ModelImporterAnimationType.Generic, heavyImp.animationType);
            Assert.IsFalse(heavyImp.importAnimation);

            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/_Project/Animations/HumanoidCombatController.controller");
            Assert.IsNotNull(ctrl);
            var paramNames = new List<string>();
            foreach (var p in ctrl.parameters) paramNames.Add(p.name);
            Assert.Contains("IsDrinking", paramNames);
            Assert.Contains("FishingMode", paramNames);
            Assert.Contains("FarmAction", paramNames);
            Assert.Contains("LifeActionKind", paramNames);

            var dodgeImp = AssetImporter.GetAtPath(AFAssetPaths.KnightSkinAndDodgeFbx) as ModelImporter;
            Assert.IsNotNull(dodgeImp, $"{AFAssetPaths.KnightSkinAndDodgeFbx} ModelImporter must exist.");
            Assert.IsTrue(dodgeImp.clipAnimations != null && dodgeImp.clipAnimations.Length > 0, "dodge.fbx must have trimmed clipAnimations.");
            Assert.GreaterOrEqual(dodgeImp.clipAnimations[0].firstFrame, 17f, "dodge.fbx windup frames 0..17 must be trimmed.");
            Assert.LessOrEqual(dodgeImp.clipAnimations[0].lastFrame, 58f, "dodge.fbx trailing recovery frames must be trimmed.");

            AnimatorState dodgeState = null;
            foreach (var childState in ctrl.layers[0].stateMachine.states)
            {
                if (childState.state != null && childState.state.name == "Dodge")
                {
                    dodgeState = childState.state;
                    break;
                }
            }
            Assert.IsNotNull(dodgeState, "Dodge state must exist in HumanoidCombatController.");
            var dodgeClipMotion = dodgeState.motion as AnimationClip;
            Assert.IsNotNull(dodgeClipMotion, "Dodge state must have an AnimationClip.");
            float dodgePlayDuration = dodgeClipMotion.length / Mathf.Max(0.01f, dodgeState.speed);
            Assert.IsTrue(dodgePlayDuration >= 0.25f && dodgePlayDuration <= 0.45f, $"Dodge effective duration {dodgePlayDuration:F3}s must stay synced with 0.35s dash.");
        }

        [Test]
        public void LocalizationTable_IncludesMilestone11KeysInBothLanguages()
        {
            var viKeys = new List<string>(LocalizationTable.GetAllKeys(GameLanguage.Vietnamese));
            var enKeys = new List<string>(LocalizationTable.GetAllKeys(GameLanguage.English));
            Assert.AreEqual(viKeys.Count, enKeys.Count);

            string[] keys =
            {
                "ui.ground_indicator_label",
                "ui.skill_attack",
                "ui.skill_parry",
                "ui.skill_dodge",
                "ui.skill_flask",
                "ui.skill_swap",
                "ui.skill_sprint",
                "ui.hp_lv_prefix",
                "skin.skin_chibi_knight",
                "skin.skin_main_male",
                "ui.modular_demo_title",
                "ui.heavy_armor_demo_title",
                "ui.heavy_armor_equip_all",
                "ui.heavy_armor_unequip_all",
                "ui.armor_slot_head",
                "ui.armor_slot_chest",
                "ui.armor_slot_gloves",
                "ui.armor_slot_pants",
                "ui.armor_slot_boots",
                "ui.skin_switcher_btn",
                "ui.skin_switcher_title",
                "ui.camera_sensitivity_label"
            };

            foreach (var k in keys)
            {
                Assert.Contains(k, viKeys, $"Missing VI key {k}");
                Assert.Contains(k, enKeys, $"Missing EN key {k}");
            }

            float prevSens = AF.Client.Core.ClientRuntimeConfig.LoadCameraSensitivity();
            try
            {
                AF.Client.Core.ClientRuntimeConfig.SaveCameraSensitivity(10f);
                Assert.AreEqual(3.0f, AF.Client.Core.ClientRuntimeConfig.LoadCameraSensitivity(), 0.001f);
                AF.Client.Core.ClientRuntimeConfig.SaveCameraSensitivity(0.01f);
                Assert.AreEqual(0.25f, AF.Client.Core.ClientRuntimeConfig.LoadCameraSensitivity(), 0.001f);
                AF.Client.Core.ClientRuntimeConfig.SaveCameraSensitivity(1.45f);
                Assert.AreEqual(1.45f, AF.Client.Core.ClientRuntimeConfig.LoadCameraSensitivity(), 0.001f);
            }
            finally
            {
                AF.Client.Core.ClientRuntimeConfig.SaveCameraSensitivity(prevSens);
            }
        }

        [Test]
        public void OrganizedArtAndThirdPartyFolderStructure_ExistsAndResolvesAssets()
        {
            string[] expectedFolders =
            {
                AFAssetPaths.ArtRoot,
                AFAssetPaths.CharactersRoot,
                AFAssetPaths.MainMaleDir,
                AFAssetPaths.MainFemaleDir,
                AFAssetPaths.KnightDir,
                AFAssetPaths.BossesDir,
                AFAssetPaths.ArmorRoot,
                AFAssetPaths.ArmorHeadDir,
                AFAssetPaths.ArmorTorsoDir,
                AFAssetPaths.ArmorArmsDir,
                AFAssetPaths.ArmorHandsDir,
                AFAssetPaths.ArmorLegsDir,
                AFAssetPaths.ArmorFeetDir,
                AFAssetPaths.ArmorHairAccessoriesDir,
                AFAssetPaths.WeaponsToolsRoot,
                AFAssetPaths.WeaponsLightSwordDir,
                AFAssetPaths.WeaponsGreatWeaponDir,
                AFAssetPaths.WeaponsRangedStaffDir,
                AFAssetPaths.WeaponsShieldsDir,
                AFAssetPaths.WeaponsLifeToolsDir,
                AFAssetPaths.AnimationsRoot,
                AFAssetPaths.AnimLocomotionDir,
                AFAssetPaths.AnimCombatDir,
                AFAssetPaths.AnimLifeDir,
                AFAssetPaths.ThirdPartyRoot,
                AFAssetPaths.HaonPackRoot
            };

            foreach (var folder in expectedFolders)
            {
                Assert.IsTrue(AssetDatabase.IsValidFolder(folder), $"Expected organized folder: {folder}");
            }

            string[] expectedAssets =
            {
                AFAssetPaths.MaleModularBaseFbx,
                AFAssetPaths.MaleModularTexture,
                AFAssetPaths.HeavyArmorSetFbx,
                AFAssetPaths.HeavyArmorTexture,
                AFAssetPaths.LightSwordFbx,
                AFAssetPaths.LightSwordTexture,
                AFAssetPaths.AnimLightSwordComboFbx,
                AFAssetPaths.KnightSkinAndDodgeFbx,
                AFAssetPaths.AnimWalkFbx,
                AFAssetPaths.AnimSlowRunFbx,
                AFAssetPaths.AnimFastRunFbx,
                AFAssetPaths.AnimIdleVariantFbx,
                AFAssetPaths.AnimDodgeBackwardFbx,
                AFAssetPaths.AnimBlockParryFbx,
                AFAssetPaths.AnimHeavySwingFbx,
                AFAssetPaths.AnimGreatswordChargedFbx,
                AFAssetPaths.AnimBowShootFbx,
                AFAssetPaths.AnimCastSpellComboFbx,
                AFAssetPaths.AnimDrinkFlaskFbx,
                AFAssetPaths.AnimDeathFbx,
                AFAssetPaths.AnimFishingCastFbx,
                AFAssetPaths.AnimFishingIdleFbx,
                AFAssetPaths.AnimPickHarvestFbx,
                AFAssetPaths.AnimMineChopFbx
            };

            foreach (var assetPath in expectedAssets)
            {
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Object>(assetPath), $"Expected asset at organized path: {assetPath}");
            }
        }

        [Test]
        public void MixamoLocomotionCastSpellBowAndChargedClips_AreTrimmedAndWiredInAnimator()
        {
            var castImp = AssetImporter.GetAtPath(AFAssetPaths.AnimCastSpellComboFbx) as ModelImporter;
            Assert.IsNotNull(castImp);
            Assert.AreEqual(3, castImp.clipAnimations.Length, "Cast spell FBX must be split into 3 sub-clips.");
            Assert.AreEqual("CastSpell_1", castImp.clipAnimations[0].name);
            Assert.AreEqual("CastSpell_2", castImp.clipAnimations[1].name);
            Assert.AreEqual("CastSpell_3", castImp.clipAnimations[2].name);
            Assert.GreaterOrEqual(castImp.clipAnimations[0].firstFrame, 3f);
            Assert.LessOrEqual(castImp.clipAnimations[2].lastFrame, 90f);

            var dodgeBackImp = AssetImporter.GetAtPath(AFAssetPaths.AnimDodgeBackwardFbx) as ModelImporter;
            Assert.IsNotNull(dodgeBackImp);
            Assert.GreaterOrEqual(dodgeBackImp.clipAnimations[0].firstFrame, 3.5f, "Standing Dodge Backward initial crouch windup must be trimmed.");
            Assert.LessOrEqual(dodgeBackImp.clipAnimations[0].lastFrame, 30f, "Standing Dodge Backward trailing idle frames must be trimmed.");
            Assert.IsTrue(dodgeBackImp.clipAnimations[0].lockRootPositionXZ);

            var gsChargedImp = AssetImporter.GetAtPath(AFAssetPaths.AnimGreatswordChargedFbx) as ModelImporter;
            Assert.IsNotNull(gsChargedImp);
            Assert.GreaterOrEqual(gsChargedImp.clipAnimations[0].firstFrame, 34f, "Greatsword charged swing windup must be trimmed.");
            Assert.LessOrEqual(gsChargedImp.clipAnimations[0].lastFrame, 150f);

            var bowImp = AssetImporter.GetAtPath(AFAssetPaths.AnimBowShootFbx) as ModelImporter;
            Assert.IsNotNull(bowImp);
            Assert.GreaterOrEqual(bowImp.clipAnimations[0].firstFrame, 1f);
            Assert.LessOrEqual(bowImp.clipAnimations[0].lastFrame, 20f);

            var idleVarImp = AssetImporter.GetAtPath(AFAssetPaths.AnimIdleVariantFbx) as ModelImporter;
            Assert.IsNotNull(idleVarImp);
            Assert.GreaterOrEqual(idleVarImp.clipAnimations[0].firstFrame, 7f);
            Assert.LessOrEqual(idleVarImp.clipAnimations[0].lastFrame, 165f);

            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(HumanoidControllerBuilder.ControllerPath);
            Assert.IsNotNull(ctrl);

            var paramNames = new List<string>();
            foreach (var p in ctrl.parameters) paramNames.Add(p.name);
            Assert.Contains("IsCharged", paramNames);
            Assert.Contains("DodgeBack", paramNames);
            Assert.Contains("IdleVariant", paramNames);

            var states = new Dictionary<string, AnimatorState>();
            foreach (var layer in ctrl.layers)
            {
                foreach (var cs in layer.stateMachine.states)
                {
                    if (cs.state != null) states[cs.state.name] = cs.state;
                }
            }

            var swordImp = AssetImporter.GetAtPath(AFAssetPaths.AnimLightSwordComboFbx) as ModelImporter;
            Assert.IsNotNull(swordImp);
            Assert.AreEqual(4, swordImp.clipAnimations.Length, "LightSword combo FBX must be split into 4 sub-clips (3 slashes + Recover).");
            Assert.AreEqual("SwordCombo_1", swordImp.clipAnimations[0].name);
            Assert.AreEqual("SwordCombo_2", swordImp.clipAnimations[1].name);
            Assert.AreEqual("SwordCombo_3", swordImp.clipAnimations[2].name);
            Assert.AreEqual("SwordCombo_Recover", swordImp.clipAnimations[3].name);

            foreach (var expected in new[] { "IdleVariant", "Run", "DodgeBack", "AttackLight0", "AttackLight1", "AttackLight2", "AttackLightRecover", "AttackHeavyCharged", "AttackCast0", "AttackCast1", "AttackCast2", "AttackBow" })
            {
                Assert.IsTrue(states.ContainsKey(expected), $"Missing Animator state: {expected}");
            }

            foreach (var comboFinisherName in new[] { "AttackLight2", "AttackHeavy2" })
            {
                Assert.IsTrue(states.ContainsKey(comboFinisherName), $"Missing Animator state: {comboFinisherName}");
                bool hasImmediateRunExit = false;
                foreach (var tr in states[comboFinisherName].transitions)
                {
                    if (tr.destinationState == states["Run"] && !tr.hasExitTime)
                    {
                        bool checksNotAttacking = false;
                        bool checksMoveSpeed = false;
                        foreach (var c in tr.conditions)
                        {
                            if (c.parameter == "IsAttacking" && c.mode == AnimatorConditionMode.IfNot) checksNotAttacking = true;
                            if (c.parameter == "MoveSpeed" && c.mode == AnimatorConditionMode.Greater && c.threshold <= 0.2f) checksMoveSpeed = true;
                        }
                        if (checksNotAttacking && checksMoveSpeed)
                        {
                            hasImmediateRunExit = true;
                            break;
                        }
                    }
                }
                Assert.IsTrue(hasImmediateRunExit, $"{comboFinisherName} must have an immediate (!hasExitTime, !IsAttacking && MoveSpeed > 0.1) transition to Run to prevent post-attack sliding.");
            }

            var runTree = states["Run"].motion as BlendTree;
            Assert.IsNotNull(runTree, "Run state must use a 1D Locomotion BlendTree (Idle / Walk / SlowRun / FastRun).");
            Assert.AreEqual(4, runTree.children.Length, "Locomotion BlendTree must contain Idle, Walk, SlowRun, and FastRun.");

            var xBotRigImp = AssetImporter.GetAtPath(AFAssetPaths.XBotTPoseRigFbx) as ModelImporter;
            Assert.IsNotNull(xBotRigImp, $"Missing ModelImporter for {AFAssetPaths.XBotTPoseRigFbx}");
            Assert.IsFalse(xBotRigImp.importAnimation, "XBot_TPose_Rig.fbx must keep importAnimation=false so Unity uses its T-pose PreRotations instead of Frame 0.");
            Assert.AreEqual(ModelImporterAnimationType.Human, xBotRigImp.animationType);
            Assert.AreEqual(ModelImporterAvatarSetup.CreateFromThisModel, xBotRigImp.avatarSetup);
            var xBotAvatar = HumanoidControllerBuilder.LoadHumanoidAvatar(AFAssetPaths.XBotTPoseRigFbx);
            Assert.IsNotNull(xBotAvatar);
            Assert.IsTrue(xBotAvatar.isHuman && xBotAvatar.isValid);

            string[] xBotPaths =
            {
                AFAssetPaths.AnimWalkFbx,
                AFAssetPaths.AnimSlowRunFbx,
                AFAssetPaths.AnimFastRunFbx,
                AFAssetPaths.AnimIdleVariantFbx,
                AFAssetPaths.AnimDodgeBackwardFbx,
                AFAssetPaths.AnimBowShootFbx,
                AFAssetPaths.AnimCastSpellComboFbx
            };
            foreach (var p in xBotPaths)
            {
                var imp = AssetImporter.GetAtPath(p) as ModelImporter;
                Assert.IsNotNull(imp, $"Missing ModelImporter for {p}");
                Assert.AreEqual(ModelImporterAvatarSetup.CopyFromOther, imp.avatarSetup, $"{p} must copy T-pose Avatar from XBot_TPose_Rig.fbx (prevents mid-stride Frame-0 twist).");
                Assert.AreEqual(xBotAvatar, imp.sourceAvatar, $"{p} must reference XBot_TPose_RigAvatar.");
                Assert.IsTrue(imp.clipAnimations != null && imp.clipAnimations.Length > 0);
                foreach (var clip in imp.clipAnimations)
                {
                    Assert.IsTrue(clip.heightFromFeet, $"{p}/{clip.name} must ground to feet.");
                    Assert.IsFalse(clip.keepOriginalPositionY, $"{p}/{clip.name} must not use KeepOriginalPositionY.");
                    Assert.IsTrue(clip.keepOriginalOrientation, $"{p}/{clip.name} must preserve Mixamo forward orientation.");
                }
            }

            foreach (var locoPath in new[] { AFAssetPaths.AnimWalkFbx, AFAssetPaths.AnimSlowRunFbx, AFAssetPaths.AnimFastRunFbx })
            {
                AnimationClip locoClip = null;
                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(locoPath))
                {
                    if (obj is AnimationClip ac && !ac.name.StartsWith("__preview__", System.StringComparison.Ordinal))
                    {
                        locoClip = ac;
                        break;
                    }
                }
                Assert.IsNotNull(locoClip, $"Expected AnimationClip in {locoPath}");
                foreach (var b in AnimationUtility.GetCurveBindings(locoClip))
                {
                    if (b.propertyName == "Left Lower Leg Twist In-Out" || b.propertyName == "Left Foot Twist In-Out")
                    {
                        var curve = AnimationUtility.GetEditorCurve(locoClip, b);
                        Assert.IsNotNull(curve);
                        float mn = float.MaxValue, mx = float.MinValue, sum = 0f;
                        const int samples = 20;
                        for (int s = 0; s < samples; s++)
                        {
                            float v = curve.Evaluate(locoClip.length * s / (samples - 1));
                            if (v < mn) mn = v;
                            if (v > mx) mx = v;
                            sum += v;
                        }
                        float avg = sum / samples;
                        Assert.Greater(mn, -0.95f, $"{locoPath} {b.propertyName} min={mn:F3} twisted out of range");
                        Assert.Less(mx, 0.95f, $"{locoPath} {b.propertyName} max={mx:F3} twisted out of range");
                        Assert.Less(Mathf.Abs(avg), 0.45f, $"{locoPath} {b.propertyName} avg={avg:F3} biased");
                    }
                }
            }

            Assert.GreaterOrEqual(
                AF.Shared.Math.CombatMath.GetWeaponProfile(WeaponArchetype.RangedBowStaff).ComboResetSec,
                1.25f,
                "RangedBowStaff ComboResetSec must give comfortable time to chain 1 -> 2 -> 3.");
        }

        [Test]
        public void GreatSword_And_GuardMechanics_AnimatorStatesClipsAndLocalizationExist()
        {
            static AnimationClip LoadClipFromFbx(string fbxPath, string preferredName = null)
            {
                AnimationClip fallback = null;
                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
                {
                    if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__", System.StringComparison.Ordinal))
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

            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(AFAssetPaths.GreatSwordFbx), "Missing GreatSword.fbx asset.");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(AFAssetPaths.GreatSwordTexture), "Missing Tex_GreatSword.png asset.");
            Assert.IsNotNull(LoadClipFromFbx(AFAssetPaths.AnimIdleMaleFbx), "Missing Male Base Idle clip.");
            Assert.IsNotNull(LoadClipFromFbx(AFAssetPaths.AnimGreatswordChargedFbx), "Missing Male Charged GreatSword clip.");
            Assert.IsNotNull(LoadClipFromFbx(AFAssetPaths.AnimBlockParryFbx, "LightSword_GuardHold"), "Missing LightSword_GuardHold clip.");
            Assert.IsNotNull(LoadClipFromFbx(AFAssetPaths.AnimGreatSwordIdleFbx), "Missing GreatSword Idle clip.");
            Assert.IsNotNull(LoadClipFromFbx(AFAssetPaths.AnimGreatSwordSlashFbx, "GreatSword_1"), "Missing GreatSword_1 clip.");
            Assert.IsNotNull(LoadClipFromFbx(AFAssetPaths.AnimGreatSwordSlashFbx, "GreatSword_Recover"), "Missing GreatSword_Recover clip.");
            Assert.IsNotNull(LoadClipFromFbx(AFAssetPaths.AnimGreatSwordBlockImpactFbx, "GreatSword_GuardHold"), "Missing GreatSword_GuardHold clip.");
            Assert.IsNotNull(LoadClipFromFbx(AFAssetPaths.AnimGreatSwordBlockImpactFbx, "GreatSword_BlockImpact"), "Missing GreatSword_BlockImpact clip.");
            Assert.IsNotNull(LoadClipFromFbx(AFAssetPaths.AnimFallingDownFbx), "Missing Falling Down clip.");
            Assert.IsNotNull(LoadClipFromFbx(AFAssetPaths.AnimGettingUpFbx), "Missing Getting Up clip.");
            var stunClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AFAssetPaths.AnimGuardBreakStunClip);
            Assert.IsNotNull(stunClip, "Missing procedural Anim_GuardBreakStun.anim clip.");
            Assert.Greater(stunClip.length, 0.5f, "GuardBreakStun clip must have valid duration.");

            var guard1HClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AFAssetPaths.AnimChibiGuard1HClip);
            var impact1HClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AFAssetPaths.AnimChibiBlockImpact1HClip);
            var guard2HClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AFAssetPaths.AnimChibiGuard2HClip);
            var impact2HClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AFAssetPaths.AnimChibiBlockImpact2HClip);
            var fingerGripClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AFAssetPaths.AnimChibiFingerGripClip);
            Assert.IsNotNull(guard1HClip, "Missing procedural Anim_ChibiGuard_1H.anim clip.");
            Assert.IsNotNull(impact1HClip, "Missing procedural Anim_ChibiBlockImpact_1H.anim clip.");
            Assert.IsNotNull(guard2HClip, "Missing procedural Anim_ChibiGuard_2H.anim clip.");
            Assert.IsNotNull(impact2HClip, "Missing procedural Anim_ChibiBlockImpact_2H.anim clip.");
            Assert.IsNotNull(fingerGripClip, "Missing procedural Anim_ChibiFingerGrip.anim clip.");

            var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(HumanoidControllerBuilder.ControllerPath);
            Assert.IsNotNull(controller, "Missing HumanoidCombatController.controller.");

            var paramNames = new System.Collections.Generic.HashSet<string>();
            foreach (var p in controller.parameters) paramNames.Add(p.name);
            Assert.IsTrue(paramNames.Contains("IsBlocking"));
            Assert.IsTrue(paramNames.Contains("BlockImpact"));
            Assert.IsTrue(paramNames.Contains("IsStunned"));
            Assert.IsTrue(paramNames.Contains("IsKnockedDown"));
            Assert.IsTrue(paramNames.Contains("IsGettingUp"));
            Assert.IsTrue(paramNames.Contains("IsDrawingBow"));
            Assert.IsTrue(paramNames.Contains("IsLockedOn"));
            Assert.IsTrue(paramNames.Contains("MoveX"));
            Assert.IsTrue(paramNames.Contains("MoveY"));
            Assert.IsTrue(paramNames.Contains("LocomotionSpeedMult"));
            Assert.IsTrue(paramNames.Contains("IsAttacking"));
            Assert.IsTrue(paramNames.Contains("HitFlinch"));
            Assert.IsTrue(paramNames.Contains("DodgeLeft"));
            Assert.IsTrue(paramNames.Contains("DodgeRight"));
            Assert.IsTrue(paramNames.Contains("IsCharging"));
            Assert.IsTrue(paramNames.Contains("ChargeProgress"));
            Assert.IsTrue(paramNames.Contains("IsChargeReady"));

            Assert.AreEqual(4, controller.layers.Length, "HumanoidCombatController must expose Base Layer, ArmsHold, UpperBody, and HandsGrip.");
            Assert.IsNotNull(controller.layers[1].avatarMask, "ArmsHold layer must assign ArmsHoldMask.");
            Assert.IsNotNull(controller.layers[2].avatarMask, "UpperBody layer must assign UpperBodyMask.");
            Assert.IsTrue(controller.layers[2].iKPass, "UpperBody layer must enable IK Pass for TwoHandWeaponGripIK.");
            Assert.IsNotNull(controller.layers[3].avatarMask, "HandsGrip layer must assign HandsGripMask.");

            var states = new System.Collections.Generic.Dictionary<string, UnityEditor.Animations.AnimatorState>();
            foreach (var layer in controller.layers)
            {
                foreach (var child in layer.stateMachine.states)
                {
                    if (child.state != null) states[child.state.name] = child.state;
                }
            }

            var baseStates = new System.Collections.Generic.HashSet<string>();
            foreach (var child in controller.layers[0].stateMachine.states) baseStates.Add(child.state.name);
            foreach (var baseSt in new[] { "BowLoad", "BowHold", "AttackBow", "DodgeLeft", "DodgeRight", "FishingReel", "FishingCatch", "LifeMinePickaxe" })
            {
                Assert.IsTrue(baseStates.Contains(baseSt), $"Base Layer must contain '{baseSt}'.");
            }

            var armsStates = new System.Collections.Generic.HashSet<string>();
            foreach (var child in controller.layers[1].stateMachine.states) armsStates.Add(child.state.name);
            Assert.IsTrue(armsStates.Contains("HoldGreatSword2H"), "ArmsHold layer must contain HoldGreatSword2H.");
            Assert.IsTrue(armsStates.Contains("HoldBowRun"), "ArmsHold layer must contain HoldBowRun.");

            var upperStates = new System.Collections.Generic.HashSet<string>();
            foreach (var child in controller.layers[2].stateMachine.states) upperStates.Add(child.state.name);
            foreach (var upperSt in new[] { "Parry", "ParryHeavy", "BlockHoldHeavy", "BlockHoldLight", "BlockImpact", "BlockImpactLight", "BowMoveLoad", "BowMoveHold", "BowMoveShoot", "HitFlinch", "ChargeWindupHeavy", "ChargeHoldHeavy" })
            {
                Assert.IsTrue(upperStates.Contains(upperSt), $"UpperBody layer must contain '{upperSt}'.");
            }

            Assert.IsTrue(states["ChargeWindupHeavy"].timeParameterActive, "ChargeWindupHeavy must scrub normalized time via ChargeProgress parameter.");
            Assert.AreEqual("ChargeProgress", states["ChargeWindupHeavy"].timeParameter);

            var chargeWindupClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AFAssetPaths.AnimGreatswordChargeWindupClip);
            var chargeHoldClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AFAssetPaths.AnimGreatswordChargeHoldClip);
            Assert.IsNotNull(chargeWindupClip, "Missing Anim_GreatswordChargeWindup.anim.");
            Assert.IsNotNull(chargeHoldClip, "Missing Anim_GreatswordChargeHold.anim.");
            var windupBindings = AnimationUtility.GetCurveBindings(chargeWindupClip);
            Assert.GreaterOrEqual(windupBindings.Length, 20, "ChargeWindupHeavy clip must author upper-body Humanoid muscle curves.");
            var holdBindings = AnimationUtility.GetCurveBindings(chargeHoldClip);
            Assert.GreaterOrEqual(holdBindings.Length, 20, "ChargeHoldHeavy clip must author upper-body Humanoid muscle curves.");

            bool foundTremorOscillation = false;
            foreach (var b in holdBindings)
            {
                if (b.propertyName == "Right Arm Front-Back")
                {
                    var curve = AnimationUtility.GetEditorCurve(chargeHoldClip, b);
                    Assert.IsNotNull(curve);
                    float minV = float.MaxValue, maxV = float.MinValue;
                    for (int k = 0; k < curve.keys.Length; k++)
                    {
                        minV = Mathf.Min(minV, curve.keys[k].value);
                        maxV = Mathf.Max(maxV, curve.keys[k].value);
                    }
                    float delta = maxV - minV;
                    Assert.IsTrue(delta >= 0.012f && delta <= 0.030f, $"Anim_GreatswordChargeHold Right Arm Front-Back must tremble gently without shaking violently (delta={delta:F4}).");
                    foundTremorOscillation = true;
                    break;
                }
            }
            Assert.IsTrue(foundTremorOscillation, "Missing Right Arm Front-Back curve in Anim_GreatswordChargeHold.");

            float maxWindupPoseDelta = 0f;
            foreach (var b in windupBindings)
            {
                var curve = AnimationUtility.GetEditorCurve(chargeWindupClip, b);
                if (curve == null || curve.keys.Length < 2) continue;
                float d = Mathf.Abs(curve.Evaluate(chargeWindupClip.length) - curve.Evaluate(0f));
                if (d > maxWindupPoseDelta) maxWindupPoseDelta = d;
            }
            Assert.GreaterOrEqual(maxWindupPoseDelta, 0.15f, $"Anim_GreatswordChargeWindup must coil deeply into coiled Sword_Dash charge pose (maxMuscleDelta={maxWindupPoseDelta:F3}).");

            var handsStates = new System.Collections.Generic.HashSet<string>();
            foreach (var child in controller.layers[3].stateMachine.states) handsStates.Add(child.state.name);
            Assert.IsTrue(handsStates.Contains("HandsWeaponGrip"), "HandsGrip layer must contain HandsWeaponGrip.");

            string[] requiredStates =
            {
                "Idle", "IdleGreatSword", "IdleMage", "IdleBow", "StrafeRun",
                "AttackLightRecover", "AttackLightRecoverB",
                "AttackHeavy0", "AttackHeavy1", "AttackHeavy2", "AttackHeavyRecover", "AttackHeavyCharged",
                "AttackCast0", "AttackCast1", "AttackCast2", "HoldGreatSword2H", "HoldBowRun",
                "Parry", "ParryHeavy", "BlockHoldHeavy", "BlockHoldLight", "BlockImpact", "BlockImpactLight",
                "BowLoad", "BowHold", "AttackBow", "BowMoveLoad", "BowMoveHold", "BowMoveShoot", "HitFlinch",
                "ChargeWindupHeavy", "ChargeHoldHeavy",
                "Dodge", "DodgeBack", "DodgeLeft", "DodgeRight",
                "FishingCast", "FishingIdle", "FishingReel", "FishingCatch",
                "LifeFarmPlant", "LifeFarmWater", "LifeFarmHarvest", "LifeMineChop", "LifeMinePickaxe", "LifeChestOpen", "LifePick",
                "HandsWeaponGrip",
                "Stunned", "FallingDown", "GettingUp", "Death"
            };
            foreach (var st in requiredStates)
            {
                Assert.IsTrue(states.ContainsKey(st), $"Missing Animator state '{st}'.");
                Assert.IsNotNull(states[st].motion, $"Animator state '{st}' must have an AnimationClip assigned.");
            }

            Assert.AreEqual(0.85f, states["AttackLightRecover"].speed, 0.01f, "LightSword recovery should run slowly at 0.85x.");
            Assert.AreEqual(0.85f, states["AttackHeavyRecover"].speed, 0.01f, "GreatSword recovery should run slowly at 0.85x.");
            Assert.AreEqual(1.0f, states["BlockHoldHeavy"].speed, 0.001f, "BlockHoldHeavy should play breathing 2H guard clip.");
            Assert.AreEqual(1.0f, states["BlockHoldLight"].speed, 0.001f, "BlockHoldLight should play breathing 1H guard clip.");

            var kayKitModelImp = AssetImporter.GetAtPath(AFAssetPaths.KayKitMannequinMediumFbx) as ModelImporter;
            Assert.IsNotNull(kayKitModelImp, "Missing ModelImporter for KayKit Mannequin_Medium.fbx.");
            var kayKitAvatar = HumanoidControllerBuilder.LoadHumanoidAvatar(AFAssetPaths.KayKitMannequinMediumFbx);
            Assert.IsNotNull(kayKitAvatar, "Mannequin_Medium.fbx must produce a valid Humanoid Avatar.");
            string leftHandBone = null;
            string rightHandBone = null;
            foreach (var hb in kayKitModelImp.humanDescription.human)
            {
                if (hb.humanName == "LeftHand") leftHandBone = hb.boneName;
                if (hb.humanName == "RightHand") rightHandBone = hb.boneName;
            }
            Assert.AreEqual("hand.l", leftHandBone, "KayKit LeftHand must map to hand.l (wrist.l is static spacer).");
            Assert.AreEqual("hand.r", rightHandBone, "KayKit RightHand must map to hand.r (wrist.r is static spacer).");

            foreach (var kayKitFbx in new[]
            {
                AFAssetPaths.KayKitGeneralFbx,
                AFAssetPaths.KayKitMovementBasicFbx,
                AFAssetPaths.KayKitMovementAdvancedFbx,
                AFAssetPaths.KayKitCombatMeleeFbx,
                AFAssetPaths.KayKitCombatRangedFbx,
                AFAssetPaths.KayKitToolsFbx
            })
            {
                var kkImp = AssetImporter.GetAtPath(kayKitFbx) as ModelImporter;
                Assert.IsNotNull(kkImp, $"Missing ModelImporter for {kayKitFbx}");
                Assert.AreEqual(ModelImporterAnimationCompression.Off, kkImp.animationCompression, $"{kayKitFbx} must disable animationCompression.");
                Assert.IsTrue(kkImp.clipAnimations != null && kkImp.clipAnimations.Length > 0);
                foreach (var c in kkImp.clipAnimations)
                {
                    if (c.lastFrame > c.firstFrame + 0.01f)
                    {
                        Assert.IsTrue(c.heightFromFeet, $"{c.name} in {kayKitFbx} must ground to feet.");
                    }
                }
            }

            var ual2Avatar = HumanoidControllerBuilder.LoadHumanoidAvatar(AFAssetPaths.Ual2StandardFbx);
            Assert.IsNotNull(ual2Avatar, "UAL2_Standard.fbx must produce a valid Humanoid Avatar.");
            var ual2Imp = AssetImporter.GetAtPath(AFAssetPaths.Ual2StandardFbx) as ModelImporter;
            Assert.IsNotNull(ual2Imp, $"Missing ModelImporter for {AFAssetPaths.Ual2StandardFbx}");
            Assert.IsTrue(ual2Imp.bakeAxisConversion, "UAL2_Standard.fbx must enable bakeAxisConversion per Unity_Setup.png.");
            foreach (var sk in ual2Imp.humanDescription.skeleton)
            {
                if (string.Equals(sk.name, "Armature", System.StringComparison.Ordinal))
                {
                    Assert.LessOrEqual(Quaternion.Angle(sk.rotation, Quaternion.identity), 5f, "UAL2 Armature must have baked upright axis (no stale -90deg X pitch).");
                }
                if (string.Equals(sk.name, "pelvis", System.StringComparison.Ordinal))
                {
                    Assert.LessOrEqual(Mathf.Abs(sk.position.z), 0.4f, "UAL2 pelvis must use +Y up after bakeAxisConversion (no stale +Z height).");
                }
            }
            Assert.AreEqual(ModelImporterAnimationCompression.Off, ual2Imp.animationCompression, "UAL2_Standard.fbx must disable animationCompression.");
            Assert.IsTrue(ual2Imp.clipAnimations != null && ual2Imp.clipAnimations.Length >= 40, "UAL2_Standard.fbx must configure all animation clips.");
            foreach (var c in ual2Imp.clipAnimations)
            {
                if (c.lastFrame > c.firstFrame + 0.01f)
                {
                    Assert.IsTrue(c.heightFromFeet, $"{c.name} in UAL2_Standard.fbx must ground to feet.");
                    Assert.IsTrue(c.keepOriginalOrientation, $"{c.name} in UAL2_Standard.fbx must keep original orientation so combo slices preserve shared forward axis.");
                }
            }

            string[] rokokoFbxPaths =
            {
                AFAssetPaths.RokokoWandSpellsFbx,
                AFAssetPaths.RokokoFireballsFbx,
                AFAssetPaths.RokokoGiantEnergyBlastFbx,
                AFAssetPaths.RokokoHawkeyeArcheryFbx
            };
            foreach (var rPath in rokokoFbxPaths)
            {
                var rImp = AssetImporter.GetAtPath(rPath) as ModelImporter;
                Assert.IsNotNull(rImp, $"Missing ModelImporter for {rPath}");
                Assert.AreEqual(ModelImporterAnimationType.Human, rImp.animationType, $"{rPath} must use Humanoid animationType.");
                Assert.AreEqual(ModelImporterAnimationCompression.Off, rImp.animationCompression, $"{rPath} must disable animationCompression.");
                Avatar rAvatar = HumanoidControllerBuilder.LoadHumanoidAvatar(rPath);
                Assert.IsNotNull(rAvatar, $"{rPath} must produce a valid Humanoid Avatar.");
                Assert.IsTrue(rAvatar.isHuman && rAvatar.isValid, $"{rPath} Humanoid Avatar must be valid.");
                Assert.IsTrue(rImp.clipAnimations != null && rImp.clipAnimations.Length > 0, $"{rPath} must configure sliced clipAnimations.");
                foreach (var c in rImp.clipAnimations)
                {
                    Assert.IsTrue(c.heightFromFeet, $"{rPath}/{c.name} must ground to feet.");
                    Assert.IsTrue(c.lockRootPositionXZ, $"{rPath}/{c.name} must lockRootPositionXZ.");
                    Assert.IsTrue(c.lockRootHeightY, $"{rPath}/{c.name} must lockRootHeightY.");
                    Assert.IsTrue(c.lockRootRotation, $"{rPath}/{c.name} must lockRootRotation.");
                    Assert.IsTrue(c.keepOriginalOrientation, $"{rPath}/{c.name} must keepOriginalOrientation.");
                    Assert.IsFalse(c.keepOriginalPositionY, $"{rPath}/{c.name} must not use keepOriginalPositionY.");
                }
            }

            var hawkeyeImp = AssetImporter.GetAtPath(AFAssetPaths.RokokoHawkeyeArcheryFbx) as ModelImporter;
            Assert.IsNotNull(hawkeyeImp);
            Assert.AreEqual(3, hawkeyeImp.clipAnimations.Length, "Hawkeye Archery must expose DrawLoad, DrawHold, and Shoot clips.");
            Assert.LessOrEqual(hawkeyeImp.clipAnimations[0].lastFrame, 328f, "Rokoko_Hawkeye_DrawLoad must stop before finger release (frame 329).");
            Assert.LessOrEqual(hawkeyeImp.clipAnimations[1].lastFrame, 328.5f, "Rokoko_Hawkeye_DrawHold must hold pinched draw and never release prematurely.");
            Assert.GreaterOrEqual(hawkeyeImp.clipAnimations[2].firstFrame, 327.5f, "Rokoko_Hawkeye_Shoot must start right at release frame 328.");

            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.KevinCombatIdle1HFbx), states["Idle"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.KevinIdle02Fbx), states["IdleVariant"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.KevinCombatIdle1HFbx), states["IdleGreatSword"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.KevinCastingIdleFbx), states["IdleMage"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.KevinBowIdleFbx), states["IdleBow"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.HaonWgsRunFrontFbx, "WGS_Run_Front@Loop"), states["HoldGreatSword2H"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.KayKitMovementAdvancedFbx, "Running_HoldingBow"), states["HoldBowRun"].motion);
            Assert.AreSame(fingerGripClip, states["HandsWeaponGrip"].motion);

            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.Ual2StandardFbx, "Sword_Regular_A"), states["AttackLight0"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.Ual2StandardFbx, "Sword_Regular_B"), states["AttackLight1"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.Ual2StandardFbx, "Sword_Regular_C"), states["AttackLight2"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.Ual2StandardFbx, "Sword_Regular_A_Rec"), states["AttackLightRecover"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.Ual2StandardFbx, "Sword_Regular_B_Rec"), states["AttackLightRecoverB"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.Ual2StandardFbx, "UAL2_HeavySlash_1"), states["AttackHeavy0"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.Ual2StandardFbx, "UAL2_HeavySlash_2"), states["AttackHeavy1"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.Ual2StandardFbx, "UAL2_HeavySlash_3"), states["AttackHeavy2"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.Ual2StandardFbx, "UAL2_HeavyRecover"), states["AttackHeavyRecover"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.Ual2StandardFbx, "Sword_Dash"), states["AttackHeavyCharged"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.RokokoWandSpellsFbx, "Rokoko_Cast1_Wand"), states["AttackCast0"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.RokokoFireballsFbx, "Rokoko_Cast2_Fireball"), states["AttackCast1"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.RokokoGiantEnergyBlastFbx, "Rokoko_Cast3_EnergyBlast"), states["AttackCast2"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.RokokoHawkeyeArcheryFbx, "Rokoko_Hawkeye_DrawLoad"), states["BowLoad"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.RokokoHawkeyeArcheryFbx, "Rokoko_Hawkeye_DrawHold"), states["BowHold"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.RokokoHawkeyeArcheryFbx, "Rokoko_Hawkeye_Shoot"), states["AttackBow"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.KnightSkinAndDodgeFbx), states["Dodge"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.AnimDodgeBackwardFbx), states["DodgeBack"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.KnightSkinAndDodgeFbx), states["DodgeLeft"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.KnightSkinAndDodgeFbx), states["DodgeRight"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.KayKitGeneralFbx, "Death_A"), states["Death"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.AnimFallingDownFbx), states["FallingDown"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.AnimGettingUpFbx), states["GettingUp"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.Ual2StandardFbx, "Consume"), states["Drink"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.KayKitGeneralFbx, "Hit_A"), states["HitFlinch"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.Ual2StandardFbx, "Idle_Shield_Break"), states["Stunned"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.KayKitToolsFbx, "Fishing_Cast"), states["FishingCast"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.KayKitToolsFbx, "Fishing_Idle"), states["FishingIdle"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.KayKitToolsFbx, "Fishing_Reeling"), states["FishingReel"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.KayKitToolsFbx, "Fishing_Catch"), states["FishingCatch"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.Ual2StandardFbx, "Farm_PlantSeed"), states["LifeFarmPlant"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.Ual2StandardFbx, "Farm_Watering"), states["LifeFarmWater"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.Ual2StandardFbx, "Farm_Harvest"), states["LifeFarmHarvest"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.Ual2StandardFbx, "TreeChopping_Loop"), states["LifeMineChop"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.KayKitToolsFbx, "Pickaxing"), states["LifeMinePickaxe"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.Ual2StandardFbx, "Chest_Open"), states["LifeChestOpen"].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.KayKitGeneralFbx, "PickUp"), states["LifePick"].motion);
            var parryClip = LoadClipFromFbx(AFAssetPaths.KevinAttackShield01Fbx);
            var guardHoldClip = LoadClipFromFbx(AFAssetPaths.KayKitCombatMeleeFbx, "Melee_Blocking");
            var blockHitClip = LoadClipFromFbx(AFAssetPaths.KayKitCombatMeleeFbx, "Melee_Block_Hit");
            Assert.AreSame(parryClip, states["Parry"].motion);
            Assert.IsFalse(states["Parry"].mirror, "Parry must not mirror HumanM@AttackShield01 so the left shield/arm deflects forward.");
            Assert.AreSame(parryClip, states["ParryHeavy"].motion);
            Assert.IsFalse(states["ParryHeavy"].mirror, "ParryHeavy must not mirror HumanM@AttackShield01 so the left shield/arm deflects forward.");
            Assert.AreSame(guardHoldClip, states["BlockHoldHeavy"].motion);
            Assert.AreSame(guardHoldClip, states["BlockHoldLight"].motion);
            Assert.AreSame(blockHitClip, states["BlockImpact"].motion);
            Assert.AreSame(blockHitClip, states["BlockImpactLight"].motion);

            var runBlendTree = states["Run"].motion as BlendTree;
            Assert.IsNotNull(runBlendTree);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.KayKitMovementBasicFbx, "Walking_A"), runBlendTree.children[1].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.KayKitMovementBasicFbx, "Running_A"), runBlendTree.children[2].motion);
            Assert.AreSame(LoadClipFromFbx(AFAssetPaths.KayKitMovementBasicFbx, "Running_B"), runBlendTree.children[3].motion);

            var strafeTree = states["StrafeRun"].motion as BlendTree;
            Assert.IsNotNull(strafeTree, "StrafeRun must use a 2D Freeform Directional BlendTree.");
            Assert.AreEqual(9, strafeTree.children.Length, "StrafeRun BlendTree must contain Idle + 8 directional clips.");
            Assert.AreEqual(1.45f, AF.Client.Combat.CombatStateModel.DefaultKnockdownDurationSec, 0.01f, "Knockdown duration should match full FallingDown animation.");

            string[] keys = { "combat.blocked", "combat.guard_break", "combat.knockdown", "status.GUARD_BROKEN", "status.KNOCKED_DOWN" };
            var viKeys = new HashSet<string>(LocalizationTable.GetAllKeys(GameLanguage.Vietnamese));
            var enKeys = new HashSet<string>(LocalizationTable.GetAllKeys(GameLanguage.English));
            foreach (var k in keys)
            {
                Assert.IsTrue(viKeys.Contains(k), $"Missing VI localization for {k}");
                Assert.IsTrue(enKeys.Contains(k), $"Missing EN localization for {k}");
            }
        }

        [Test]
        public void AudioBank_AllCombatFootstepLifeUiAndAmbientClips_ArePopulated()
        {
            var bank = Resources.Load<AF.Client.Core.AFAudioBank>("AFAudioBank");
            Assert.IsNotNull(bank, "AFAudioBank.asset must exist under Assets/_Project/Resources/AFAudioBank.asset.");

            static void AssertClipArrayValid(AudioClip[] clips, int minCount, string label)
            {
                Assert.IsNotNull(clips, $"AudioBank array '{label}' is null.");
                Assert.GreaterOrEqual(clips.Length, minCount, $"AudioBank array '{label}' expected >= {minCount} clips (was {clips.Length}).");
                for (int i = 0; i < clips.Length; i++)
                {
                    Assert.IsNotNull(clips[i], $"AudioBank array '{label}[{i}]' is null.");
                }
            }

            AssertClipArrayValid(bank.swordSwings, 3, "swordSwings");
            AssertClipArrayValid(bank.heavySwings, 2, "heavySwings");
            AssertClipArrayValid(bank.hitLight, 2, "hitLight");
            AssertClipArrayValid(bank.hitHeavy, 2, "hitHeavy");
            AssertClipArrayValid(bank.riposteImpacts, 2, "riposteImpacts");
            AssertClipArrayValid(bank.parryClangs, 3, "parryClangs");
            AssertClipArrayValid(bank.shieldBlocks, 3, "shieldBlocks");
            AssertClipArrayValid(bank.guardBreaks, 2, "guardBreaks");
            AssertClipArrayValid(bank.chargeStarts, 1, "chargeStarts");
            AssertClipArrayValid(bank.chargeReadyChimes, 1, "chargeReadyChimes");
            AssertClipArrayValid(bank.chargedSlashes, 2, "chargedSlashes");
            AssertClipArrayValid(bank.dodgeWhooshes, 2, "dodgeWhooshes");
            AssertClipArrayValid(bank.weaponSwaps, 3, "weaponSwaps");
            AssertClipArrayValid(bank.flaskDrinks, 1, "flaskDrinks");
            AssertClipArrayValid(bank.flaskHeals, 1, "flaskHeals");
            AssertClipArrayValid(bank.enemyDeaths, 1, "enemyDeaths");
            AssertClipArrayValid(bank.playerHurts, 2, "playerHurts");

            AssertClipArrayValid(bank.bowDraws, 1, "bowDraws");
            AssertClipArrayValid(bank.bowShots, 2, "bowShots");
            AssertClipArrayValid(bank.bowImpacts, 3, "bowImpacts");
            AssertClipArrayValid(bank.spellCastLight, 2, "spellCastLight");
            AssertClipArrayValid(bank.spellCastMedium, 2, "spellCastMedium");
            AssertClipArrayValid(bank.spellCastHeavy, 2, "spellCastHeavy");
            AssertClipArrayValid(bank.spellImpacts, 3, "spellImpacts");

            AssertClipArrayValid(bank.bossRoars, 2, "bossRoars");
            AssertClipArrayValid(bank.bossSlams, 2, "bossSlams");

            AssertClipArrayValid(bank.footstepGrassWalk, 6, "footstepGrassWalk");
            AssertClipArrayValid(bank.footstepGrassRun, 6, "footstepGrassRun");
            AssertClipArrayValid(bank.footstepDirtWalk, 6, "footstepDirtWalk");
            AssertClipArrayValid(bank.footstepDirtRun, 6, "footstepDirtRun");
            AssertClipArrayValid(bank.footstepStoneWalk, 6, "footstepStoneWalk");
            AssertClipArrayValid(bank.footstepStoneRun, 6, "footstepStoneRun");
            AssertClipArrayValid(bank.footstepWoodWalk, 6, "footstepWoodWalk");
            AssertClipArrayValid(bank.footstepWoodRun, 6, "footstepWoodRun");
            AssertClipArrayValid(bank.footstepChainWalk, 6, "footstepChainWalk");
            AssertClipArrayValid(bank.footstepChainRun, 6, "footstepChainRun");

            AssertClipArrayValid(bank.mineHits, 5, "mineHits");
            AssertClipArrayValid(bank.woodChops, 4, "woodChops");
            AssertClipArrayValid(bank.chestOpens, 2, "chestOpens");
            AssertClipArrayValid(bank.teleports, 1, "teleports");
            AssertClipArrayValid(bank.waterSplashes, 2, "waterSplashes");

            AssertClipArrayValid(bank.uiClicks, 1, "uiClicks");
            AssertClipArrayValid(bank.uiConfirms, 1, "uiConfirms");
            AssertClipArrayValid(bank.uiDeclines, 2, "uiDeclines");
            AssertClipArrayValid(bank.uiEquips, 2, "uiEquips");
            AssertClipArrayValid(bank.uiBuySells, 1, "uiBuySells");

            Assert.IsNotNull(bank.ambientForestDay, "Missing ambientForestDay");
            Assert.IsNotNull(bank.ambientForestDayRain, "Missing ambientForestDayRain");
            Assert.IsNotNull(bank.ambientForestNight, "Missing ambientForestNight");
            Assert.IsNotNull(bank.ambientForestNightRain, "Missing ambientForestNightRain");
            Assert.IsNotNull(bank.ambientArenaCave, "Missing ambientArenaCave");
        }

        [Test]
        public void CombatVfx_UrpShadersAndResourceMaterials_AreValid()
        {
            Shader shSlash = Shader.Find("AF/GlowingSlashVfx");
            Shader shAdd = Shader.Find("AF/CombatParticleAdditive");
            Shader shAlpha = Shader.Find("AF/CombatParticleAlpha");

            Assert.IsNotNull(shSlash, "Missing shader AF/GlowingSlashVfx.");
            Assert.IsNotNull(shAdd, "Missing shader AF/CombatParticleAdditive.");
            Assert.IsNotNull(shAlpha, "Missing shader AF/CombatParticleAlpha.");

            Assert.IsTrue(shSlash.isSupported, "AF/GlowingSlashVfx must be supported on current URP target.");
            Assert.IsTrue(shAdd.isSupported, "AF/CombatParticleAdditive must be supported on current URP target.");
            Assert.IsTrue(shAlpha.isSupported, "AF/CombatParticleAlpha must be supported on current URP target.");

            var matSlash = Resources.Load<Material>(AF.Client.Visuals.AFVfxMaterialProvider.GlowingSlashResourcePath);
            var matAdd = Resources.Load<Material>(AF.Client.Visuals.AFVfxMaterialProvider.ParticleAdditiveResourcePath);
            var matAlpha = Resources.Load<Material>(AF.Client.Visuals.AFVfxMaterialProvider.ParticleAlphaResourcePath);

            Assert.IsNotNull(matSlash, "Missing Resources/AFVfx/Mat_AFVfx_GlowingSlash.mat.");
            Assert.IsNotNull(matAdd, "Missing Resources/AFVfx/Mat_AFVfx_ParticleAdditive.mat.");
            Assert.IsNotNull(matAlpha, "Missing Resources/AFVfx/Mat_AFVfx_ParticleAlpha.mat.");

            Assert.AreSame(shSlash, matSlash.shader);
            Assert.AreSame(shAdd, matAdd.shader);
            Assert.AreSame(shAlpha, matAlpha.shader);
        }

        [Test]
        public void HomesteadPhase1_CozyEnvironmentShadersAndValleyAssets_AreValid()
        {
            Shader shToon = Shader.Find("AF/StylizedToon");
            Shader shMeadow = Shader.Find("AF/CozyMeadowGround");
            Shader shWater = Shader.Find("AF/CozyWater");

            Assert.IsNotNull(shToon, "Missing shader AF/StylizedToon.");
            Assert.IsNotNull(shMeadow, "Missing shader AF/CozyMeadowGround.");
            Assert.IsNotNull(shWater, "Missing shader AF/CozyWater.");
            Assert.IsTrue(shToon.isSupported && shMeadow.isSupported && shWater.isSupported,
                "All Cozy Environment URP shaders must be supported.");

            var matEnvToon = Resources.Load<Material>("AFEnv/Mat_AFEnv_StylizedToon");
            var matEnvMeadow = Resources.Load<Material>("AFEnv/Mat_AFEnv_CozyMeadowGround");
            var matEnvWater = Resources.Load<Material>("AFEnv/Mat_AFEnv_CozyWater");
            Assert.IsNotNull(matEnvToon, "Missing Resources/AFEnv/Mat_AFEnv_StylizedToon.mat.");
            Assert.IsNotNull(matEnvMeadow, "Missing Resources/AFEnv/Mat_AFEnv_CozyMeadowGround.mat.");
            Assert.IsNotNull(matEnvWater, "Missing Resources/AFEnv/Mat_AFEnv_CozyWater.mat.");
            Assert.AreSame(shToon, matEnvToon.shader);
            Assert.AreSame(shMeadow, matEnvMeadow.shader);
            Assert.AreSame(shWater, matEnvWater.shader);

            string[] expectedMeshes =
            {
                "Mesh_ValleyBackdrop",
                "Mesh_ValleyTreeCluster",
                "Mesh_PondBasin",
                "Mesh_PondWaterSurface",
                "Mesh_PondReeds",
                "Mesh_QuarryCliff",
                "Mesh_PathLantern",
                "Mesh_GateArchWood",
                "Mesh_WildflowerClump",
                "Mesh_ZoneSignpost",
                "Mesh_PineTree"
            };
            for (int i = 0; i < expectedMeshes.Length; i++)
            {
                var mesh = AF.Client.Visuals.LowPolyMeshFactory.CreateMeshByName(expectedMeshes[i]);
                Assert.IsNotNull(mesh, $"Failed to create {expectedMeshes[i]}.");
                Assert.Greater(mesh.vertexCount, 0, $"{expectedMeshes[i]} has no vertices.");
                Assert.AreEqual(mesh.vertexCount, mesh.colors.Length, $"{expectedMeshes[i]} must populate vertex colors.");
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void HomesteadPhase2_ModelRegistry_MultiColorStructures_CropsAndLifeTools_AreValid()
        {
            var registry = Resources.Load<AF.Client.Homestead.AFHomesteadModelRegistry>(
                AF.Client.Homestead.AFHomesteadModelRegistry.ResourcePath);
            Assert.IsNotNull(registry, "Missing Resources/AFHomesteadModelRegistry.asset.");
            Assert.IsNotNull(registry.cozyVertexPropMaterial, "cozyVertexPropMaterial missing on AFHomesteadModelRegistry.");
            Assert.AreEqual("AF/StylizedToon", registry.cozyVertexPropMaterial.shader.name);
            Assert.GreaterOrEqual(registry.cozyVertexPropMaterial.GetFloat("_UseVertexColor"), 0.99f);

            string[] multiColorMeshes =
            {
                "Mesh_BedCottage",
                "Mesh_Forge",
                "Mesh_CookingStation",
                "Mesh_AlchemyCauldron",
                "Mesh_FarmShopStand",
                "Mesh_PortalArch",
                "Mesh_FarmPlotFrame",
                "Mesh_Crop_Strawberry",
                "Mesh_Crop_Pumpkin",
                "Mesh_Crop_Sunflower",
                "Mesh_Tool_Hoe",
                "Mesh_Tool_WateringCan",
                "Mesh_Tool_Axe",
                "Mesh_Tool_Pickaxe",
                "Mesh_FishingRod"
            };

            var uniqueColors = new System.Collections.Generic.HashSet<Color32>();
            for (int i = 0; i < multiColorMeshes.Length; i++)
            {
                var mesh = AF.Client.Visuals.LowPolyMeshFactory.CreateMeshByName(multiColorMeshes[i]);
                Assert.IsNotNull(mesh, $"Failed to create {multiColorMeshes[i]}.");
                Assert.Greater(mesh.vertexCount, 0, $"{multiColorMeshes[i]} has 0 vertices.");
                Assert.AreEqual(mesh.vertexCount, mesh.colors.Length, $"{multiColorMeshes[i]} must populate vertex colors.");

                uniqueColors.Clear();
                var cols = mesh.colors32;
                for (int c = 0; c < cols.Length; c++)
                {
                    uniqueColors.Add(cols[c]);
                }
                Assert.GreaterOrEqual(uniqueColors.Count, 2, $"{multiColorMeshes[i]} must have multi-color vertex parts.");
                UnityEngine.Object.DestroyImmediate(mesh);
            }

            var compactHoe = AF.Client.Visuals.LowPolyMeshFactory.CreateMeshByName("Mesh_Tool_Hoe");
            Assert.IsNotNull(compactHoe);
            Assert.Less(compactHoe.bounds.size.y, 0.55f, "Compact chibi Hoe mesh height must be under 0.55m.");
            UnityEngine.Object.DestroyImmediate(compactHoe);
        }

        [Test]
        public void HomesteadPhase4_ManorTierMeshes_And_Build2PaintRules_AreValid()
        {
            var dict = LowPolyMeshFactory.BuildAllMeshes();
            Assert.IsTrue(dict.ContainsKey("Mesh_BedCottage_Tier2"), "Mesh_BedCottage_Tier2 must be registered.");
            Assert.IsTrue(dict.ContainsKey("Mesh_BedCottage_Tier3"), "Mesh_BedCottage_Tier3 must be registered.");

            var tier1 = dict["Mesh_BedCottage"];
            var tier2 = dict["Mesh_BedCottage_Tier2"];
            var tier3 = dict["Mesh_BedCottage_Tier3"];
            Assert.Greater(tier2.bounds.size.x, tier1.bounds.size.x, "Tier 2 farmhouse must be wider than Tier 1 cottage.");
            Assert.Greater(tier3.bounds.size.x, tier2.bounds.size.x, "Tier 3 manor must be wider than Tier 2 farmhouse.");
            Assert.Greater(tier3.bounds.size.y, tier2.bounds.size.y, "Tier 3 manor must be taller than Tier 2 farmhouse.");

            foreach (string meshName in new[] { "Mesh_BedCottage_Tier2", "Mesh_BedCottage_Tier3" })
            {
                var mesh = dict[meshName];
                Assert.Greater(mesh.vertexCount, 20, $"{meshName} should have rich geometry.");
                Assert.AreEqual(mesh.vertexCount, mesh.colors.Length, $"{meshName} must populate vertex colors.");
                var colors = new HashSet<Color32>(mesh.colors32);
                Assert.GreaterOrEqual(colors.Count, 3, $"{meshName} must have >=3 vertex colors.");
            }

            foreach (var mesh in dict.Values)
            {
                UnityEngine.Object.DestroyImmediate(mesh);
            }

            Assert.IsTrue(HomesteadBuildModeController.IsDragPaintable(HomesteadStructureType.StonePath));
            Assert.IsTrue(HomesteadBuildModeController.IsDragPaintable(HomesteadStructureType.Fence));
            Assert.IsTrue(HomesteadBuildModeController.IsDragPaintable(HomesteadStructureType.FarmPlot));
            Assert.IsTrue(HomesteadBuildModeController.IsDragPaintable(HomesteadStructureType.FlowerBed));
            Assert.IsFalse(HomesteadBuildModeController.IsDragPaintable(HomesteadStructureType.CookingStation));
            Assert.IsFalse(HomesteadBuildModeController.IsDragPaintable(HomesteadStructureType.GloryMonument));
        }

        [Test]
        public void LiquidGlassUi_ShadersMaterialsSpritesAndUrpFeature_AreValid()
        {
            Assert.IsNotNull(Shader.Find("AF/LiquidGlassBlur"), "AF/LiquidGlassBlur shader must exist and compile.");
            Assert.IsNotNull(Shader.Find("AF/LiquidGlassUI"), "AF/LiquidGlassUI shader must exist and compile.");

            Assert.IsNotNull(AFUiTheme.GlassRectSprite, "GlassRectSprite must be generated.");
            Assert.IsNotNull(AFUiTheme.GlassPillSprite, "GlassPillSprite must be generated.");
            Assert.IsNotNull(AFUiTheme.BackdropGlassMaterial, "BackdropGlassMaterial must resolve.");
            Assert.IsNotNull(AFUiTheme.CardGlassMaterial, "CardGlassMaterial must resolve.");
            Assert.IsNotNull(AFUiTheme.PillGlassMaterial, "PillGlassMaterial must resolve.");

            var subAssets = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Materials/AF_URP_Renderer.asset");
            Assert.IsNotNull(subAssets, "AF_URP_Renderer.asset must exist.");
            bool hasFeature = false;
            foreach (var asset in subAssets)
            {
                if (asset is AFLiquidGlassCaptureFeature)
                {
                    hasFeature = true;
                    break;
                }
            }
            Assert.IsTrue(hasFeature, "AFLiquidGlassCaptureFeature must be registered on AF_URP_Renderer.");
            Assert.IsNotNull(Resources.Load<Material>("AFUI/Mat_LiquidGlassBlur"), "Mat_LiquidGlassBlur must exist in Resources/AFUI.");
            Assert.IsNotNull(Resources.Load<Material>("AFUI/Mat_LiquidGlassBackdrop"), "Mat_LiquidGlassBackdrop must exist in Resources/AFUI.");
            Assert.IsNotNull(Resources.Load<Material>("AFUI/Mat_LiquidGlassCard"), "Mat_LiquidGlassCard must exist in Resources/AFUI.");
            Assert.IsNotNull(Resources.Load<Material>("AFUI/Mat_LiquidGlassPill"), "Mat_LiquidGlassPill must exist in Resources/AFUI.");

            bool prev = ClientRuntimeConfig.LoadLiquidGlassBlur();
            try
            {
                ClientRuntimeConfig.SaveLiquidGlassBlur(false);
                Assert.IsFalse(ClientRuntimeConfig.LoadLiquidGlassBlur());
                ClientRuntimeConfig.SaveLiquidGlassBlur(true);
                Assert.IsTrue(ClientRuntimeConfig.LoadLiquidGlassBlur());
            }
            finally
            {
                ClientRuntimeConfig.SaveLiquidGlassBlur(prev);
            }
        }
    }
}

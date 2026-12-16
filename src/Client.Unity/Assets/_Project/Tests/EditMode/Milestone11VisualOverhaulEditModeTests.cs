using System.Collections.Generic;
using AF.Client.Combat;
using AF.Client.Editor;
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
            Assert.GreaterOrEqual(dodgeState.speed, 2.5f, "Dodge AnimatorState speed must stay synced with 0.35s dash.");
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

            var sm = ctrl.layers[0].stateMachine;
            var states = new Dictionary<string, AnimatorState>();
            foreach (var cs in sm.states)
            {
                if (cs.state != null) states[cs.state.name] = cs.state;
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

            var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(HumanoidControllerBuilder.ControllerPath);
            Assert.IsNotNull(controller, "Missing HumanoidCombatController.controller.");

            var paramNames = new System.Collections.Generic.HashSet<string>();
            foreach (var p in controller.parameters) paramNames.Add(p.name);
            Assert.IsTrue(paramNames.Contains("IsBlocking"));
            Assert.IsTrue(paramNames.Contains("BlockImpact"));
            Assert.IsTrue(paramNames.Contains("IsStunned"));
            Assert.IsTrue(paramNames.Contains("IsKnockedDown"));
            Assert.IsTrue(paramNames.Contains("IsGettingUp"));

            var sm = controller.layers[0].stateMachine;
            var states = new System.Collections.Generic.Dictionary<string, UnityEditor.Animations.AnimatorState>();
            foreach (var child in sm.states) states[child.state.name] = child.state;

            string[] requiredStates =
            {
                "IdleGreatSword",
                "AttackHeavy0", "AttackHeavy1", "AttackHeavy2", "AttackHeavyRecover",
                "BlockHoldHeavy", "BlockHoldLight", "BlockImpact",
                "Stunned", "FallingDown", "GettingUp"
            };
            foreach (var st in requiredStates)
            {
                Assert.IsTrue(states.ContainsKey(st), $"Missing Animator state '{st}'.");
                Assert.IsNotNull(states[st].motion, $"Animator state '{st}' must have an AnimationClip assigned.");
            }

            Assert.AreEqual(0.85f, states["AttackLightRecover"].speed, 0.01f, "LightSword recovery should run slowly at 0.85x.");
            Assert.AreEqual(0.85f, states["AttackHeavyRecover"].speed, 0.01f, "GreatSword recovery should run slowly at 0.85x.");
            Assert.AreEqual(0f, states["BlockHoldHeavy"].speed, 0.001f, "BlockHoldHeavy should freeze cleanly at guard hold pose.");
            Assert.AreEqual(0f, states["BlockHoldLight"].speed, 0.001f, "BlockHoldLight should freeze cleanly at guard hold pose.");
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
    }
}

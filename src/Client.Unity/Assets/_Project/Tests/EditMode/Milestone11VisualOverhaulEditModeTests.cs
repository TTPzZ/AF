using System.Collections.Generic;
using AF.Client.Combat;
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

            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/_Project/Animations/HumanoidCombatController.controller");
            Assert.IsNotNull(ctrl);
            var paramNames = new List<string>();
            foreach (var p in ctrl.parameters) paramNames.Add(p.name);
            Assert.Contains("IsDrinking", paramNames);
            Assert.Contains("FishingMode", paramNames);
            Assert.Contains("FarmAction", paramNames);
            Assert.Contains("LifeActionKind", paramNames);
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
                "ui.skin_switcher_btn",
                "ui.skin_switcher_title"
            };

            foreach (var k in keys)
            {
                Assert.Contains(k, viKeys, $"Missing VI key {k}");
                Assert.Contains(k, enKeys, $"Missing EN key {k}");
            }
        }
    }
}

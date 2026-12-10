using System;
using System.Collections.Generic;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.Visuals;
using AF.Shared.Catalog;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Localization;
using AF.Shared.Math;
using NUnit.Framework;
using UnityEngine;

namespace AF.Client.Tests.EditMode
{
    public class Milestone8MiningBlacksmithEditModeTests
    {
        [TearDown]
        public void TearDown()
        {
            var sessionObj = GameObject.Find("GameSessionState");
            if (sessionObj != null) UnityEngine.Object.DestroyImmediate(sessionObj);
        }

        [Test]
        public void BlacksmithAndMiningMath_ProbabilitiesPointsAggregatesAndMilestones_AreValid()
        {
            Assert.AreEqual(2, BlacksmithMath.GetSameLevelTargetForRank(1));
            Assert.AreEqual(10, BlacksmithMath.GetSameLevelTargetForRank(5));

            Assert.AreEqual(1.0f, BlacksmithMath.ComputeBaseEnhanceSuccessChance(2, 2), 0.001f);
            Assert.AreEqual(0.75f, BlacksmithMath.ComputeBaseEnhanceSuccessChance(1, 1), 0.001f);
            Assert.AreEqual(0.50f, BlacksmithMath.ComputeBaseEnhanceSuccessChance(1, 2), 0.001f);
            Assert.AreEqual(0.25f, BlacksmithMath.ComputeBaseEnhanceSuccessChance(1, 3), 0.001f);
            Assert.AreEqual(0.125f, BlacksmithMath.ComputeBaseEnhanceSuccessChance(1, 4), 0.001f);

            Assert.AreEqual(1, BlacksmithMath.ComputeRankProgressPoints(1, 2));
            Assert.AreEqual(2, BlacksmithMath.ComputeRankProgressPoints(1, 3));
            Assert.AreEqual(4, BlacksmithMath.ComputeRankProgressPoints(1, 4));
            Assert.AreEqual(0, BlacksmithMath.ComputeRankProgressPoints(1, 1));

            var mbp = new MiningBlacksmithProgressDto { BlacksmithRank = 1, RankEnhancePoints = 20, RankOverLevelSuccesses = 2 };
            Assert.IsFalse(BlacksmithMath.CanBlacksmithRankUp(mbp));
            mbp.RankOverLevelSuccesses = 3;
            Assert.IsTrue(BlacksmithMath.CanBlacksmithRankUp(mbp));

            Assert.AreEqual(15, MiningMath.AllMineralAlmanacIds.Length);
            Assert.AreEqual(3, MiningMath.GetMineralMilestones().Length);
            Assert.AreEqual(PickaxeTier.Iron, MiningMath.GetRequiredPickaxeForOre("ore_gold"));
            Assert.AreEqual(PickaxeTier.Gold, MiningMath.GetRequiredPickaxeForOre("geode_rough"));
            Assert.AreEqual(PickaxeTier.Mythril, MiningMath.GetRequiredPickaxeForOre("ore_ancient_crystal"));

            var loot = MiningMath.RollMonsterLoot(isBoss: true, isNightmare: true, () => 0.10);
            Assert.IsFalse(string.IsNullOrEmpty(loot.DroppedRuneId));
            Assert.IsFalse(string.IsNullOrEmpty(loot.DroppedWeaponId));
        }

        [Test]
        public void OfflineMiningAndBlacksmithLoop_GeodeForgeSocketEnhanceProtectShatterDismantle_Work()
        {
            var session = GameSessionState.Instance;
            session.ClearAuth();
            session.ApplyOfflineDevTestKit(DevTestKitType.MiningBlacksmithStarterKit);

            Assert.AreEqual(PickaxeTier.Gold, session.Profile.MiningBlacksmithProgress.EquippedPickaxeTier);

            // Crack Geode -> Gem
            Assert.IsTrue(session.CrackGeodeOffline("geode_rough", 0.9f, out var geodeDto, out _));
            Assert.IsTrue(geodeDto.GemItemId.StartsWith("gem_", StringComparison.Ordinal));

            // Blank Forge with Rune
            Assert.IsTrue(session.ForgeV2Offline(new ForgeV2Request
            {
                RecipeId = "recipe_iron_blade",
                HammerAccuracy = 0.95f,
                RuneItemId = "rune_lifesteal"
            }, out var forgeDto, out _));
            var sword = forgeDto.CraftedEquipment;
            Assert.NotNull(sword);
            Assert.AreEqual("rune_lifesteal", sword.RuneId);

            // Free Gem Socketing (gem_aquamarine on sword + gem_ruby)
            Assert.IsTrue(session.SocketGemOffline(sword.Id, "gem_aquamarine", out _));
            Assert.IsTrue(session.SocketGemOffline(sword.Id, "gem_ruby", out _));
            Assert.IsFalse(session.SocketGemOffline(sword.Id, "gem_obsidian", out var slotErr));
            Assert.AreEqual("GEM_SLOTS_FULL", slotErr);

            // Protected fail -> 0 penalty, no failCount increment
            Assert.IsTrue(session.EnhanceEquipmentOffline(new EnhanceEquipmentRequest
            {
                EquipmentId = sword.Id,
                HammerAccuracy = 0.5f,
                UseProtectionCharm = true
            }, out var protRes, out _, () => 0.99));
            Assert.IsFalse(protRes.Succeeded);
            Assert.IsTrue(protRes.ProtectionUsed);
            Assert.AreEqual(0, sword.FailCount);
            Assert.AreEqual(0, sword.FailurePenaltyPercent);

            // Unprotected 3x fail -> shatter & recover both gems
            int aquaBefore = session.GetInventoryQuantity("gem_aquamarine");
            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(session.EnhanceEquipmentOffline(new EnhanceEquipmentRequest
                {
                    EquipmentId = sword.Id,
                    HammerAccuracy = 0.2f,
                    UseProtectionCharm = false
                }, out var failRes, out _, () => 0.99));
                if (i == 2)
                {
                    Assert.IsTrue(failRes.Shattered);
                    Assert.AreEqual(2, failRes.RecoveredGemIds.Count);
                }
            }
            Assert.AreEqual(aquaBefore + 1, session.GetInventoryQuantity("gem_aquamarine"));
        }

        [Test]
        public void CombatStateModel_RuneAndGemAggregates_ApplyCritLifestealAndMitigation()
        {
            var model = new CombatStateModel();
            model.ConfigureStats(
                maxHp: 130f,
                maxStamina: 115f,
                weaponAttackBonus: 35,
                armorDefenseBonus: 18,
                attackDamageMultiplier: 1.0f,
                staminaRegenMultiplier: 1.0f,
                resetVitals: true,
                parryWindowBonusSeconds: 0.06f,
                chargedDamageMultiplier: 1.30f,
                critChance: 0.50f,
                critDamageMultiplier: 1.85f,
                lifestealPercent: 0.10f,
                staminaOnHit: 8f,
                damageReductionPercent: 0.20f,
                riposteDamageBonus: 0.35f);

            // Receive damage -> reduced by 20% + armor
            Assert.AreEqual(HitResolution.Damaged, model.ReceiveIncomingHit(50f, out float taken, isParryable: true));
            Assert.Less(taken, 35f);
            Assert.IsTrue(model.TryConsumeStamina(20f));

            // Outgoing hit crits & heals HP & refunds stamina
            model.ApplyOutgoingHitEffects(40f, 0.10, out bool wasCrit, out float finalDmg, out float healed);
            Assert.IsTrue(wasCrit);
            Assert.AreEqual(74f, finalDmg, 0.1f);
            Assert.AreEqual(7.4f, healed, 0.1f);
        }

        [Test]
        public void Milestone8_MeshesAndLocalizationParity_AreComplete()
        {
            var meshes = LowPolyMeshFactory.BuildAllMeshes();
            Assert.IsTrue(meshes.ContainsKey("Mesh_GeodeNode"));
            Assert.IsTrue(meshes.ContainsKey("Mesh_AncientCrystalNode"));
            Assert.IsTrue(meshes.ContainsKey("Mesh_ArenaGuardBody"));

            var viKeys = new HashSet<string>(LocalizationTable.GetAllKeys(GameLanguage.Vietnamese));
            var enKeys = new HashSet<string>(LocalizationTable.GetAllKeys(GameLanguage.English));
            Assert.IsTrue(viKeys.SetEquals(enKeys), "VI and EN localization key tables must stay in 100% parity.");
            Assert.IsTrue(viKeys.Contains("ui.forge_hub_title"));
            Assert.IsTrue(viKeys.Contains("item.equip_legend_sunblade"));
            Assert.IsTrue(viKeys.Contains("item.rune_lifesteal"));
            Assert.IsTrue(viKeys.Contains("item.gem_aquamarine"));
        }
    }
}

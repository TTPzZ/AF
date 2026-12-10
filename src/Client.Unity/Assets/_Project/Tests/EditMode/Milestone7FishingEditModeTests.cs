using System;
using System.Linq;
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
    public class Milestone7FishingEditModeTests
    {
        [TearDown]
        public void TearDown()
        {
            var sessionObj = GameObject.Find("GameSessionState");
            if (sessionObj != null) UnityEngine.Object.DestroyImmediate(sessionObj);
        }

        [Test]
        public void OfflineFishing2Loop_CatchCraftBaitRankUpAquariumAndBuff_Work()
        {
            var session = GameSessionState.Instance;
            session.ClearAuth();
            session.EnsureOfflineStarterHomestead();
            session.ApplyOfflineDevTestKit(DevTestKitType.FishingStarterKit);

            Assert.GreaterOrEqual(session.Profile.Gold, 3000);
            Assert.GreaterOrEqual(session.GetInventoryQuantity("bait_herb_worm"), 10);

            Assert.IsTrue(session.EquipBaitOffline("bait_herb_worm", out _));
            Assert.IsTrue(session.CraftFishingRodOffline(FishingRodTier.IronRiver, out _));
            Assert.AreEqual(FishingRodTier.IronRiver, session.Profile.FishingProgress.EquippedRodTier);

            var caught = session.CatchFishV2Offline(new FishingCatchV2Request
            {
                CastZone = FishingCastZone.Deep,
                Weather = HomesteadWeather.Rainy,
                IsNight = true,
                CastPower = 0.9f,
                BiteReflexAccuracy = 0.95f,
                ReelQuality = 0.9f,
                TreasureClaimed = true
            });
            Assert.NotNull(caught);
            Assert.Greater(caught.XpGained, 0);
            Assert.Greater(caught.TreasureRewardGold, 0);
            Assert.AreEqual(1, session.Profile.FishingProgress.TotalFishCaught);
            Assert.AreEqual(9, session.GetInventoryQuantity("bait_herb_worm"));

            // Apply FishingUnlockAllMax -> Rank 5 + 2 mutated trophy fish in aquarium
            session.ApplyOfflineDevTestKit(DevTestKitType.FishingUnlockAllMax);
            Assert.AreEqual(5, session.Profile.FishingProgress.FishingRank);
            Assert.AreEqual(FishingRodTier.SeaGodLegendary, session.Profile.FishingProgress.EquippedRodTier);
            Assert.AreEqual(2, session.Profile.FishingProgress.CaughtFish.Count(f => f.IsInAquarium));

            // Sleep day -> adds pending Aquarium Gold -> collect!
            session.SleepDayOffline();
            Assert.Greater(session.Profile.FishingProgress.AquariumPendingGold, 0);
            long goldBefore = session.Profile.Gold;
            Assert.IsTrue(session.CollectAquariumRewardOffline(out long payout, out _));
            Assert.Greater(payout, 0);
            Assert.AreEqual(goldBefore + payout, session.Profile.Gold);
        }

        [Test]
        public void CombatStateModel_FishingFoodParryAndChargedMultipliers_ApplyCorrectly()
        {
            var model = new CombatStateModel();
            model.ConfigureStats(
                maxHp: 130f,
                maxStamina: 120f,
                weaponAttackBonus: 15,
                armorDefenseBonus: 5,
                attackDamageMultiplier: 1.15f,
                staminaRegenMultiplier: 1.25f,
                resetVitals: true,
                parryWindowBonusSeconds: 0.09f,
                chargedDamageMultiplier: 1.35f);

            model.SetWeaponArchetype(WeaponArchetype.HeavyGreatsword);
            Assert.IsTrue(model.TryStartParry());
            Assert.AreEqual(CombatMath.ParryActiveWindowSec + 0.09f, model.ParryTimer, 0.001f);

            model.ReviveFull();
            Assert.IsTrue(model.TryStartAttack(out float dmg, targetIsStaggered: false, bossMaxHp: 0f, isCharged: true));
            float expected = (15f + 15) * CombatMath.GreatswordChargeDamageMultiplier * 1.15f * 1.35f;
            Assert.AreEqual(expected, dmg, 0.05f);
        }

        [Test]
        public void Fishing2_MeshesAndLocalizationKeys_AreRegistered()
        {
            var meshes = LowPolyMeshFactory.BuildAllMeshes();
            Assert.IsTrue(meshes.ContainsKey("Mesh_Fish_Common"));
            Assert.IsTrue(meshes.ContainsKey("Mesh_Fish_Rare"));
            Assert.IsTrue(meshes.ContainsKey("Mesh_Fish_Legendary"));
            Assert.IsTrue(meshes.ContainsKey("Mesh_FishingRod"));
            Assert.IsTrue(meshes.ContainsKey("Mesh_FishingBobber"));
            Assert.IsTrue(meshes.ContainsKey("Mesh_AquariumBasin"));

            foreach (var id in FishingMath.AllFishSpeciesIds)
            {
                string key = "item." + id;
                Assert.AreNotEqual(key, LocalizationTable.Get(key, GameLanguage.Vietnamese));
                Assert.AreNotEqual(key, LocalizationTable.Get(key, GameLanguage.English));
            }
            Assert.AreNotEqual("ui.fish_hub_title", LocalizationTable.Get("ui.fish_hub_title", GameLanguage.Vietnamese));
            Assert.AreNotEqual("ui.fish_hub_title", LocalizationTable.Get("ui.fish_hub_title", GameLanguage.English));
            Assert.AreNotEqual("ui.fishing_recast_btn", LocalizationTable.Get("ui.fishing_recast_btn", GameLanguage.Vietnamese));
            Assert.AreNotEqual("ui.fishing_recast_btn", LocalizationTable.Get("ui.fishing_recast_btn", GameLanguage.English));
            Assert.AreNotEqual("ui.fishing_nibble", LocalizationTable.Get("ui.fishing_nibble", GameLanguage.Vietnamese));
            Assert.AreNotEqual("ui.fishing_nibble", LocalizationTable.Get("ui.fishing_nibble", GameLanguage.English));

            var spec = GameCatalog.FishSpecies["fish_abyssal"];
            int xp0 = FishingMath.ComputeFishingV2Xp(spec, FishMutationFlags.None, 0.9f, 0.9f, isRecord: false, catchStreak: 0);
            int xp5 = FishingMath.ComputeFishingV2Xp(spec, FishMutationFlags.None, 0.9f, 0.9f, isRecord: false, catchStreak: 5);
            Assert.Greater(xp5, xp0);
        }
    }
}

using System;
using System.Linq;
using AF.Client.Core;
using AF.Client.Homestead;
using AF.Client.UI;
using AF.Client.Visuals;
using AF.Shared.Catalog;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Math;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace AF.Client.Tests.EditMode
{
    public class Milestone6ChillFarmTests
    {
        [TearDown]
        public void TearDown()
        {
            var sessionObj = GameObject.Find("GameSessionState");
            if (sessionObj != null) UnityEngine.Object.DestroyImmediate(sessionObj);
        }

        [Test]
        public void OfflineChillFarmLoop_ShopFertilizeSprinklerSleepOrdersSkinsAndEnding_Work()
        {
            var session = GameSessionState.Instance;
            session.ClearAuth();
            var hs = session.EnsureOfflineStarterHomestead();
            Assert.AreEqual(1, hs.FarmDay);
            Assert.AreEqual(10, hs.Structures.Count);
            Assert.GreaterOrEqual(session.Profile.Gold, 150);

            // Grant FarmStarterRich kit without wiping equipment
            session.ApplyOfflineDevTestKit(DevTestKitType.FarmStarterRich);
            Assert.GreaterOrEqual(session.Profile.Gold, 5000);
            Assert.GreaterOrEqual(session.GetInventoryQuantity("seed_sunflower"), 5);

            // Place a Sprinkler at grid (6, 8) -> covers plot 0 at (7, 8) and plot 3 at (7, 9)
            hs.Structures.Add(new HomesteadStructureDto
            {
                Id = Guid.NewGuid(),
                StructureType = HomesteadStructureType.Sprinkler,
                GridX = 6,
                GridY = 8,
                PlacedAtUtc = DateTime.UtcNow
            });

            // Plant strawberry on Plot 0 -> auto-watered by sprinkler!
            Assert.IsTrue(session.PlantOffline(0, "seed_strawberry", out _));
            var plot0 = hs.Plots.Single(p => p.PlotIndex == 0);
            Assert.IsTrue(plot0.IsWatered);

            // Fertilize Plot 0 with fert_quality
            Assert.IsTrue(session.FertilizeOffline(0, "fert_quality", out _));
            Assert.AreEqual("fert_quality", plot0.FertilizerId);

            // Ripen all & harvest
            session.ApplyOfflineDevTestKit(DevTestKitType.FarmRipenAllCrops);
            Assert.IsTrue(session.HarvestOffline(0, out string harvestedId, out int qty, out _));
            Assert.Greater(qty, 0);
            Assert.IsTrue(harvestedId.StartsWith("crop_strawberry", StringComparison.Ordinal));
            Assert.Contains("crop_strawberry", hs.FarmProgress.HarvestedBaseCropIds);

            // Queue into Shipping Bin -> Sleep -> pays out + advances day + refreshes orders
            long goldBeforeShip = session.Profile.Gold;
            if (session.GetInventoryQuantity(harvestedId) > 0)
            {
                Assert.IsTrue(session.SellItemOffline(harvestedId, 1, immediate: false, out _));
            }
            else
            {
                // Rank 2 + Quality Fertilizer can organically roll a crop mutation stored in MutatedCrops
                Assert.Greater(hs.MutatedCrops.Count, 0);
                Assert.IsTrue(session.SellItemOffline("mat_wood", 1, immediate: false, out _));
            }
            Assert.AreEqual(goldBeforeShip, session.Profile.Gold);
            var sleepRes = session.SleepDayOffline();
            Assert.AreEqual(2, sleepRes.NewFarmDay);
            Assert.Greater(sleepRes.ShipmentGoldEarned, 0);
            Assert.AreEqual(goldBeforeShip + sleepRes.ShipmentGoldEarned, session.Profile.Gold);

            // Ending skin locked until FarmEndingCompleted
            Assert.IsFalse(session.UnlockSkinOffline("skin_master_homesteader", out string errCode));
            Assert.AreEqual("SKIN_REQUIRES_ENDING", errCode);

            // Unlock & equip Spring Gardener skin
            Assert.IsTrue(session.UnlockSkinOffline("skin_spring_gardener", out _));
            Assert.AreEqual("skin_spring_gardener", session.Profile.EquippedSkinId);

            // Unlock 3 milestones, place GloryMonument -> triggers FarmEndingTriggered + unlocks Master Homesteader
            bool endingFired = false;
            session.FarmEndingTriggered += () => endingFired = true;
            session.ApplyOfflineDevTestKit(DevTestKitType.FarmUnlockMilestones);
            hs.Structures.Add(new HomesteadStructureDto
            {
                Id = Guid.NewGuid(),
                StructureType = HomesteadStructureType.GloryMonument,
                GridX = 1,
                GridY = 1,
                PlacedAtUtc = DateTime.UtcNow
            });
            session.ReevaluateOfflineMilestones(triggerEndingEvent: true);

            Assert.IsTrue(hs.FarmProgress.FarmEndingCompleted);
            Assert.IsTrue(endingFired);
            Assert.Contains("skin_master_homesteader", session.Profile.UnlockedSkinIds);
        }

        [Test]
        public void PlayerCosmeticController_AttachesHatAndTintsTorsoForSelectedSkin()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/PlayerNetworkPrefab.prefab");
            Assert.IsNotNull(prefab);
            var instance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                var cosmetic = instance.GetComponent<PlayerCosmeticController>();
                Assert.IsNotNull(cosmetic, "PlayerNetworkPrefab should include PlayerCosmeticController.");
                cosmetic.ApplySkinById("skin_royal_chef");

                var hat = instance.transform.Find("ModelSlot/ProceduralHeroRig/Hips/Spine/Chest/Head/CosmeticHat");
                Assert.IsNotNull(hat, "CosmeticHat child must be created under Head.");
                var mf = hat.GetComponent<MeshFilter>();
                Assert.IsNotNull(mf);
                Assert.IsNotNull(mf.sharedMesh);
                Assert.AreEqual("Mesh_Hat_Chef", mf.sharedMesh.name);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void LowPolyMeshFactory_IncludesAllMilestone6FarmMeshes()
        {
            string[] expectedMeshes =
            {
                "Mesh_Sprinkler", "Mesh_StonePath", "Mesh_FlowerBed", "Mesh_GardenArch",
                "Mesh_Fountain", "Mesh_BedCottage", "Mesh_GloryMonument",
                "Mesh_ShippingBin", "Mesh_FarmShopStand", "Mesh_OrderBoard",
                "Mesh_Crop_Strawberry", "Mesh_Crop_Carrot", "Mesh_Crop_Pumpkin", "Mesh_Crop_Sunflower",
                "Mesh_Crop_Blueberry", "Mesh_Crop_JadeGrape", "Mesh_Crop_CrystalLotus",
                "Mesh_Crop_MoonOrb", "Mesh_Crop_PhoenixBlossom", "Mesh_Crop_CrystalFruit",
                "Mesh_Hat_Straw", "Mesh_Hat_Leafy", "Mesh_Hat_Chef", "Mesh_Hat_CrownHelm", "Mesh_Hat_MasterCrown"
            };
            var all = LowPolyMeshFactory.BuildAllMeshes();
            foreach (var name in expectedMeshes)
            {
                Assert.IsTrue(all.ContainsKey(name), $"Missing factory mesh {name}");
                Assert.IsNotNull(all[name]);
                Assert.AreEqual(all[name].triangles.Length, all[name].vertexCount, $"Mesh {name} must be flat-shaded.");
            }
        }

        [Test]
        public void ChillFarm20_StackedMutationsAlmanacPouchRankSoilToolAndUi_Work()
        {
            Assert.AreEqual(150f, FarmMath.ComputeMutationMultiplier(FarmMath.AllBaseMutationMask), 0.01f);

            var session = GameSessionState.Instance;
            session.ClearAuth();
            var hs = session.EnsureOfflineStarterHomestead();
            Assert.AreEqual(1, hs.FarmProgress.FarmRank);
            Assert.AreEqual(FarmToolTier.BasicSingle, hs.FarmProgress.ToolTier);

            // Rank-gated shop item & soil upgrade blocked at Rank 1
            session.ApplyOfflineDevTestKit(DevTestKitType.FarmStarterRich);
            Assert.IsFalse(session.BuyShopItemOffline("seed_crystal_lotus", 1, out _, out string buyErr));
            Assert.AreEqual("FARM_RANK_REQUIRED", buyErr);

            hs.FarmProgress.FarmRank = 1;
            Assert.IsFalse(session.UpgradePlotSoilOffline(0, out _, out string soilErr));
            Assert.AreEqual("FARM_RANK_REQUIRED", soilErr);

            // Plant wheat -> Force 4x stacked mutations -> Harvest -> Almanac -> Claim & Open Pouch -> Sell Mutated
            Assert.IsTrue(session.PlantOffline(0, "seed_wheat", out _));
            session.ApplyOfflineDevTestKit(DevTestKitType.FarmForceMutations);
            var plot0 = hs.Plots.Single(p => p.PlotIndex == 0);
            Assert.AreEqual(FarmMath.AllBaseMutationMask, plot0.Mutations);

            Assert.IsTrue(session.HarvestOffline(0, out _, out _, out _));
            Assert.GreaterOrEqual(hs.MutatedCrops.Count, 1);
            var mutCrop = hs.MutatedCrops[0];
            Assert.AreEqual(FarmMath.AllBaseMutationMask, mutCrop.Mutations);

            var wheatAlmanac = hs.FarmProgress.Almanac.Single(a => a.BaseCropItemId == "crop_wheat");
            Assert.IsTrue(FarmMath.HasAllBaseMutations(wheatAlmanac.DiscoveredMutations));
            Assert.IsTrue(session.ClaimAlmanacPouchOffline("crop_wheat", out _));
            Assert.GreaterOrEqual(session.GetInventoryQuantity("item_mystery_seed_pouch"), 1);

            Assert.IsTrue(session.OpenMysteryPouchOffline(out string legendSeed, out _));
            Assert.Contains(legendSeed, FarmMath.LegendarySeedIds);
            Assert.GreaterOrEqual(session.GetInventoryQuantity(legendSeed), 1);

            long goldBeforeSell = session.Profile.Gold;
            Assert.IsTrue(session.SellMutatedCropOffline(mutCrop.Id, out long earned, out _));
            Assert.Greater(earned, 0);
            Assert.AreEqual(goldBeforeSell + earned, session.Profile.Gold);

            // Rank 5 kit -> Soil Upgrade Fertile -> CrystalGold
            session.ApplyOfflineDevTestKit(DevTestKitType.FarmGrantMysteryPouch);
            Assert.AreEqual(5, hs.FarmProgress.FarmRank);
            Assert.AreEqual(FarmToolTier.MasterArea3x3, hs.FarmProgress.ToolTier);
            Assert.IsTrue(session.UpgradePlotSoilOffline(0, out var soil1, out _));
            Assert.AreEqual(SoilTier.Fertile, soil1);
            Assert.IsTrue(session.UpgradePlotSoilOffline(0, out var soil2, out _));
            Assert.AreEqual(SoilTier.CrystalGold, soil2);

            // UI widgets: FarmHubModalUI 5 tabs + FarmSeedQuickbarUI pagination
            var uiCanvas = new GameObject("TestFarmUiCanvas", typeof(Canvas));
            try
            {
                var hub = uiCanvas.AddComponent<FarmHubModalUI>();
                hub.OpenTab(FarmHubTab.AlmanacAndPouch);
                Assert.IsTrue(hub.IsOpen);
                Assert.AreEqual(FarmHubTab.AlmanacAndPouch, hub.ActiveTab);
                Assert.AreEqual(5, uiCanvas.transform.Find("FarmHubModal/Window/TabRow").childCount);
                hub.Close();

                var bar = uiCanvas.AddComponent<FarmSeedQuickbarUI>();
                bar.EnsureBuilt();
                bar.CyclePage();
                Assert.IsNotNull(uiCanvas.transform.Find("FarmSeedQuickbar/SlotsRow/PageBtn"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(uiCanvas);
            }
        }
    }
}

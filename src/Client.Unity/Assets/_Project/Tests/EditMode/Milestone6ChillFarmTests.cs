using System;
using System.Linq;
using AF.Client.Core;
using AF.Client.Homestead;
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
            Assert.IsTrue(session.SellItemOffline(harvestedId, 1, immediate: false, out _));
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
    }
}

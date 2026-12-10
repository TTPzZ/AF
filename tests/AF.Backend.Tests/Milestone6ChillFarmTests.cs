using System;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using AF.Backend.Tests.Infrastructure;
using AF.Shared.Catalog;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Math;
using Xunit;

namespace AF.Backend.Tests
{
    [Collection("BackendIntegration")]
    public class Milestone6ChillFarmTests : IAsyncLifetime
    {
        private readonly BackendTestFixture _fixture;
        private static readonly JsonSerializerOptions JsonOptions = BackendTestFixture.SystemTextJsonOptions;

        public Milestone6ChillFarmTests(BackendTestFixture fixture)
        {
            _fixture = fixture;
        }

        public Task InitializeAsync() => _fixture.ResetStateAsync();
        public Task DisposeAsync() => Task.CompletedTask;

        [Fact]
        public void FarmMath_QualitySprinklerOrdersAndMilestones_AreDeterministic()
        {
            Assert.Equal(CropQuality.Gold, FarmMath.ComputeQualityTier(1, null, 0.01));
            Assert.Equal(CropQuality.Silver, FarmMath.ComputeQualityTier(1, null, 0.10));
            Assert.Equal(CropQuality.Normal, FarmMath.ComputeQualityTier(1, null, 0.90));
            Assert.Equal(CropQuality.Gold, FarmMath.ComputeQualityTier(1, "fert_quality", 0.18));
            Assert.Equal(CropQuality.Silver, FarmMath.ComputeQualityTier(1, "fert_quality", 0.45));

            Assert.Equal("crop_strawberry_gold", FarmMath.GetCropItemIdForQuality("crop_strawberry", CropQuality.Gold));
            Assert.Equal("crop_pumpkin", FarmMath.GetBaseCropItemId("crop_pumpkin_silver"));
            Assert.True(FarmMath.IsWithinSprinklerRange(8, 8, 9, 9));
            Assert.False(FarmMath.IsWithinSprinklerRange(8, 8, 10, 8));

            var owner = Guid.NewGuid();
            var day1A = FarmMath.GenerateDailyOrders(owner, 1);
            var day1B = FarmMath.GenerateDailyOrders(owner, 1);
            Assert.Equal(3, day1A.Count);
            Assert.Equal(day1A[0].OrderId, day1B[0].OrderId);
            Assert.All(day1A, o => Assert.All(o.Requirements, r => Assert.NotEqual(ItemCategory.BossDrop, GameCatalog.Items[r.ItemId].Category)));

            var progress = new FarmProgressDto
            {
                CompletedOrdersCount = 5,
                GoldenCropsHarvested = 1,
                HarvestedBaseCropIds = FarmMath.AllBaseCropIds.ToList()
            };
            FarmMath.EvaluateMilestones(progress, 3, 8, hasGloryMonument: true, DateTime.UtcNow);
            Assert.True(progress.MilestoneMasteryDone);
            Assert.True(progress.MilestoneOrdersDone);
            Assert.True(progress.MilestoneCollectionDone);
            Assert.True(progress.MilestoneMonumentDone);
            Assert.True(progress.FarmEndingCompleted);
        }

        [Fact]
        public async Task ChillFarm_EndToEndLoop_ShopFertilizeSprinklerSleepOrdersSkinsAndEnding_Work()
        {
            using var client = _fixture.CreateClient();
            string uname = "farmer_" + Guid.NewGuid().ToString("N")[..8];
            var regRes = await client.PostAsJsonAsync("/api/auth/register", new AuthRegisterRequest
            {
                Username = uname,
                Password = "Password123!",
                DisplayName = "Chill Farmer"
            }, JsonOptions);
            regRes.EnsureSuccessStatusCode();
            var auth = await regRes.Content.ReadFromJsonAsync<AuthResponseDto>(JsonOptions);
            Assert.NotNull(auth);
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", auth.Token);

            // 1. Grant FarmStarterRich kit via Dev Admin
            var kitRes = await client.PostAsJsonAsync("/api/players/me/dev/grant-kit", new DevTestKitRequest { Kit = DevTestKitType.FarmStarterRich }, JsonOptions);
            kitRes.EnsureSuccessStatusCode();
            var profile = await kitRes.Content.ReadFromJsonAsync<PlayerProfileDto>(JsonOptions);
            Assert.NotNull(profile);
            Assert.True(profile.Gold >= 5000);
            Assert.Contains(profile.Inventory, s => s.ItemId == "seed_sunflower" && s.Quantity >= 5);

            // 2. Place Sprinkler next to starter FarmPlots (starter plots are x=7..9, y=8..9 -> (6,8) reaches (7,8) & (7,9))
            var sprinklerRes = await client.PostAsJsonAsync("/api/homestead/me/structures/place", new PlaceStructureRequest
            {
                StructureType = HomesteadStructureType.Sprinkler,
                GridX = 6,
                GridY = 8,
                RotationDegrees = 0
            }, JsonOptions);
            sprinklerRes.EnsureSuccessStatusCode();
            var hs = await sprinklerRes.Content.ReadFromJsonAsync<HomesteadDto>(JsonOptions);
            Assert.Contains(hs.Structures, s => s.StructureType == HomesteadStructureType.Sprinkler);

            // 3. Plant seed_strawberry on Plot 0 (cell 7,8 -> auto-watered by sprinkler!), fertilize with fert_quality
            var plantRes = await client.PostAsJsonAsync("/api/homestead/me/plant", new PlantCropRequest
            {
                PlotIndex = 0,
                SeedItemId = "seed_strawberry"
            }, JsonOptions);
            plantRes.EnsureSuccessStatusCode();
            hs = await plantRes.Content.ReadFromJsonAsync<HomesteadDto>(JsonOptions);
            var plot0 = hs.Plots.Single(p => p.PlotIndex == 0);
            Assert.True(plot0.IsWatered, "Sprinkler within 3x3 should auto-water newly planted plot.");

            var fertRes = await client.PostAsJsonAsync("/api/homestead/me/fertilize", new FertilizePlotRequest
            {
                PlotIndex = 0,
                FertilizerId = "fert_quality"
            }, JsonOptions);
            fertRes.EnsureSuccessStatusCode();

            // 4. Plant wheat on Plot 2 (cell 9,8 -> out of sprinkler range from (6,8)), ripen via Dev Kit, harvest Plot 0
            await client.PostAsJsonAsync("/api/homestead/me/plant", new PlantCropRequest { PlotIndex = 2, SeedItemId = "seed_wheat" }, JsonOptions);

            var ripenRes = await client.PostAsJsonAsync("/api/players/me/dev/grant-kit", new DevTestKitRequest { Kit = DevTestKitType.FarmRipenAllCrops }, JsonOptions);
            ripenRes.EnsureSuccessStatusCode();

            var harvestRes = await client.PostAsJsonAsync("/api/homestead/me/harvest", new PlotActionRequest { PlotIndex = 0 }, JsonOptions);
            harvestRes.EnsureSuccessStatusCode();
            var harvestedHs = await harvestRes.Content.ReadFromJsonAsync<HomesteadDto>(JsonOptions);
            Assert.False(string.IsNullOrEmpty(harvestedHs.LastHarvestedItemId));
            Assert.Contains("crop_strawberry", harvestedHs.FarmProgress.HarvestedBaseCropIds);

            // Queue harvested crop into Shipping Bin (Immediate = false) & buy carrot seeds
            var buyRes = await client.PostAsJsonAsync("/api/homestead/me/shop/buy", new FarmShopBuyRequest { ItemId = "seed_carrot", Quantity = 2 }, JsonOptions);
            buyRes.EnsureSuccessStatusCode();

            var shipRes = await client.PostAsJsonAsync("/api/homestead/me/sell", new FarmSellRequest
            {
                ItemId = harvestedHs.LastHarvestedItemId,
                Quantity = 1,
                Immediate = false
            }, JsonOptions);
            shipRes.EnsureSuccessStatusCode();
            var shipAction = await shipRes.Content.ReadFromJsonAsync<FarmActionResponseDto>(JsonOptions);
            Assert.Equal(0, shipAction.GoldDelta);
            Assert.NotEmpty(shipAction.Homestead.PendingShipment);

            long goldBeforeSleep = shipAction.Profile.Gold;
            var sleepRes = await client.PostAsync("/api/homestead/me/sleep", null);
            sleepRes.EnsureSuccessStatusCode();
            var slept = await sleepRes.Content.ReadFromJsonAsync<SleepDayResponseDto>(JsonOptions);
            Assert.Equal(2, slept.NewFarmDay);
            Assert.True(slept.ShipmentGoldEarned > 0);
            Assert.Equal(goldBeforeSleep + slept.ShipmentGoldEarned, slept.Profile.Gold);
            Assert.Empty(slept.Homestead.PendingShipment);

            // Complete Day 2 Easy Order using FarmStarterRich + harvested crops
            var day2Order1 = slept.Homestead.FarmProgress.DailyOrders[0];
            foreach (var req in day2Order1.Requirements)
            {
                await client.PostAsJsonAsync("/api/players/me/gather", new GatherRequest
                {
                    ItemId = req.ItemId,
                    Quantity = req.Quantity,
                    Profession = ProfessionType.Farming
                }, JsonOptions);
            }
            var orderRes = await client.PostAsJsonAsync("/api/homestead/me/orders/complete", new CompleteOrderRequest { OrderId = day2Order1.OrderId }, JsonOptions);
            orderRes.EnsureSuccessStatusCode();
            var ordered = await orderRes.Content.ReadFromJsonAsync<FarmActionResponseDto>(JsonOptions);
            Assert.True(ordered.GoldDelta > 0);
            Assert.True(ordered.Homestead.FarmProgress.CompletedOrdersCount >= 1);

            // 5. Try to unlock ending skin early -> must fail with 409 SKIN_REQUIRES_ENDING
            var lockedSkinRes = await client.PostAsJsonAsync("/api/homestead/me/skins/unlock", new UnlockSkinRequest { SkinId = "skin_master_homesteader" }, JsonOptions);
            Assert.Equal(HttpStatusCode.Conflict, lockedSkinRes.StatusCode);

            // Buy & equip non-ending skin
            var unlockChef = await client.PostAsJsonAsync("/api/homestead/me/skins/unlock", new UnlockSkinRequest { SkinId = "skin_royal_chef" }, JsonOptions);
            unlockChef.EnsureSuccessStatusCode();
            var chefProfile = await unlockChef.Content.ReadFromJsonAsync<PlayerProfileDto>(JsonOptions);
            Assert.Equal("skin_royal_chef", chefProfile.EquippedSkinId);
            Assert.Contains("skin_royal_chef", chefProfile.UnlockedSkinIds);

            // 6. Grant FarmUnlockMilestones kit, then build GloryMonument -> triggers Ending & unlocks Master Homesteader skin!
            var unlockMilestonesRes = await client.PostAsJsonAsync("/api/players/me/dev/grant-kit", new DevTestKitRequest { Kit = DevTestKitType.FarmUnlockMilestones }, JsonOptions);
            unlockMilestonesRes.EnsureSuccessStatusCode();

            var monumentRes = await client.PostAsJsonAsync("/api/homestead/me/structures/place", new PlaceStructureRequest
            {
                StructureType = HomesteadStructureType.GloryMonument,
                GridX = 1,
                GridY = 1,
                RotationDegrees = 0
            }, JsonOptions);
            monumentRes.EnsureSuccessStatusCode();
            var endingHs = await monumentRes.Content.ReadFromJsonAsync<HomesteadDto>(JsonOptions);
            Assert.True(endingHs.FarmProgress.MilestoneMasteryDone);
            Assert.True(endingHs.FarmProgress.MilestoneOrdersDone);
            Assert.True(endingHs.FarmProgress.MilestoneCollectionDone);
            Assert.True(endingHs.FarmProgress.MilestoneMonumentDone);
            Assert.True(endingHs.FarmProgress.FarmEndingCompleted);

            var meRes = await client.GetAsync("/api/players/me");
            meRes.EnsureSuccessStatusCode();
            var finalProfile = await meRes.Content.ReadFromJsonAsync<PlayerProfileDto>(JsonOptions);
            Assert.Contains("skin_master_homesteader", finalProfile.UnlockedSkinIds);
        }
    }
}

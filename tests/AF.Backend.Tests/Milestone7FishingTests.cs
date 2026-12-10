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
    public class Milestone7FishingTests : IAsyncLifetime
    {
        private readonly BackendTestFixture _fixture;
        private static readonly JsonSerializerOptions JsonOptions = BackendTestFixture.SystemTextJsonOptions;

        public Milestone7FishingTests(BackendTestFixture fixture)
        {
            _fixture = fixture;
        }

        public Task InitializeAsync() => _fixture.ResetStateAsync();
        public Task DisposeAsync() => Task.CompletedTask;

        [Fact]
        public void FishingMath_CatalogRanksMutationsAquariumAndPrices_AreConsistent()
        {
            Assert.Equal(14, FishingMath.AllFishSpeciesIds.Length);
            foreach (var id in FishingMath.AllFishSpeciesIds)
            {
                Assert.True(GameCatalog.FishSpecies.ContainsKey(id), $"Missing fish species {id}");
                Assert.True(GameCatalog.Items.ContainsKey(id), $"Missing item definition {id}");
            }

            Assert.Equal(5, GameCatalog.FishingRods.Count);
            Assert.Equal(4, GameCatalog.FishingBaits.Count);

            var spec = GameCatalog.FishSpecies["fish_leviathan_king"];
            long basePrice = FishingMath.ComputeFishSellPrice(spec, 270f, FishMutationFlags.None, isRecord: false);
            long mutPrice = FishingMath.ComputeFishSellPrice(spec, 270f, FishMutationFlags.Giant | FishMutationFlags.Golden, isRecord: true);
            Assert.True(mutPrice > basePrice * 8);

            var (hp, stam, dailyGold) = FishingMath.ComputeAquariumPassiveBuffs(new[]
            {
                new CaughtFishInstanceDto { SpeciesId = "fish_leviathan_king", IsInAquarium = true, Mutations = FishMutationFlags.Crystal | FishMutationFlags.Golden },
                new CaughtFishInstanceDto { SpeciesId = "fish_river", IsInAquarium = false }
            });
            Assert.Equal(20, hp);
            Assert.True(stam > 0.05f);
            Assert.Equal(230, dailyGold);
        }

        [Fact]
        public async Task Fishing2_EndToEndLoop_CatchRodBaitRankAquariumAndCombatFood_Work()
        {
            using var client = _fixture.CreateClient();
            string uname = "angler_" + Guid.NewGuid().ToString("N")[..8];
            var regRes = await client.PostAsJsonAsync("/api/auth/register", new AuthRegisterRequest
            {
                Username = uname,
                Password = "Password123!",
                DisplayName = "Cozy Angler"
            }, JsonOptions);
            regRes.EnsureSuccessStatusCode();
            var auth = await regRes.Content.ReadFromJsonAsync<AuthResponseDto>(JsonOptions);
            Assert.NotNull(auth);
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", auth.Token);

            // 1. Starter Dev Kit
            var kitRes = await client.PostAsJsonAsync("/api/players/me/dev/grant-kit", new DevTestKitRequest { Kit = DevTestKitType.FishingStarterKit }, JsonOptions);
            kitRes.EnsureSuccessStatusCode();
            var profile = await kitRes.Content.ReadFromJsonAsync<PlayerProfileDto>(JsonOptions);
            Assert.NotNull(profile);
            Assert.True(profile.Gold >= 3000);
            Assert.Contains(profile.Inventory, i => i.ItemId == "bait_herb_worm" && i.Quantity >= 10);

            // 2. Equip Bait + Craft Iron River Rod (Rank 1)
            var baitRes = await client.PostAsJsonAsync("/api/fishing/bait/equip", new FishingBaitEquipRequest { BaitItemId = "bait_herb_worm" }, JsonOptions);
            baitRes.EnsureSuccessStatusCode();
            var baitAction = await baitRes.Content.ReadFromJsonAsync<FishingActionResponseDto>(JsonOptions);
            Assert.Equal("bait_herb_worm", baitAction.Profile.FishingProgress.EquippedBaitId);

            var rodRes = await client.PostAsJsonAsync("/api/fishing/rod/craft", new FishingRodActionRequest { TargetTier = FishingRodTier.IronRiver }, JsonOptions);
            rodRes.EnsureSuccessStatusCode();
            var rodAction = await rodRes.Content.ReadFromJsonAsync<FishingActionResponseDto>(JsonOptions);
            Assert.Contains(FishingRodTier.IronRiver, rodAction.Profile.FishingProgress.OwnedRodTiers);
            Assert.Equal(FishingRodTier.IronRiver, rodAction.Profile.FishingProgress.EquippedRodTier);

            // 3. Catch V2 with treasure claimed
            var catchRes = await client.PostAsJsonAsync("/api/fishing/catch", new FishingCatchV2Request
            {
                CastZone = FishingCastZone.Deep,
                Weather = HomesteadWeather.Rainy,
                IsNight = true,
                CastPower = 0.9f,
                BiteReflexAccuracy = 0.95f,
                ReelQuality = 0.92f,
                TreasureClaimed = true
            }, JsonOptions);
            catchRes.EnsureSuccessStatusCode();
            var catchDto = await catchRes.Content.ReadFromJsonAsync<FishingCatchV2ResponseDto>(JsonOptions);
            Assert.NotNull(catchDto);
            Assert.True(catchDto.XpGained >= 35);
            Assert.True(catchDto.TreasureRewardGold >= 130);
            Assert.False(string.IsNullOrEmpty(catchDto.TreasureRewardItemId));
            Assert.Equal(1, catchDto.Profile.FishingProgress.TotalFishCaught);
            Assert.Equal(1, catchDto.Profile.FishingProgress.TotalTreasuresOpened);
            Assert.Contains(catchDto.Profile.FishingProgress.Almanac, a => a.SpeciesId == catchDto.SpeciesId && a.CaughtCount == 1);

            // 4. Rank-up blocked at low progress
            var blockedRankRes = await client.PostAsync("/api/fishing/rank-up", null);
            Assert.Equal(HttpStatusCode.Conflict, blockedRankRes.StatusCode);

            // 5. Unlock Max Dev Kit -> adds Rank 5, all rods, and 2 mutated trophy fish (already auto-placed in aquarium)
            var maxKitRes = await client.PostAsJsonAsync("/api/players/me/dev/grant-kit", new DevTestKitRequest { Kit = DevTestKitType.FishingUnlockAllMax }, JsonOptions);
            maxKitRes.EnsureSuccessStatusCode();
            var maxProfile = await maxKitRes.Content.ReadFromJsonAsync<PlayerProfileDto>(JsonOptions);
            Assert.Equal(5, maxProfile.FishingProgress.FishingRank);
            Assert.Equal(FishingRodTier.SeaGodLegendary, maxProfile.FishingProgress.EquippedRodTier);
            Assert.Equal(2, maxProfile.FishingProgress.CaughtFish.Count(f => f.IsInAquarium));

            // 6. Toggle aquarium on a regular inventory fish (fish_golden_koi from starter kit)
            var toggleInvRes = await client.PostAsJsonAsync("/api/fishing/aquarium/toggle", new FishingAquariumToggleRequest { InventorySpeciesId = "fish_golden_koi" }, JsonOptions);
            toggleInvRes.EnsureSuccessStatusCode();
            var afterToggle = await toggleInvRes.Content.ReadFromJsonAsync<FishingActionResponseDto>(JsonOptions);
            Assert.Equal(3, afterToggle.Profile.FishingProgress.CaughtFish.Count(f => f.IsInAquarium));

            // 7. Sleep a farm day -> earns pending aquarium gold, then collect it!
            var sleepRes = await client.PostAsJsonAsync("/api/homestead/me/sleep", new { });
            sleepRes.EnsureSuccessStatusCode();
            var collectRes = await client.PostAsync("/api/fishing/aquarium/collect", null);
            collectRes.EnsureSuccessStatusCode();
            var collected = await collectRes.Content.ReadFromJsonAsync<FishingActionResponseDto>(JsonOptions);
            Assert.True(collected.GoldDelta >= 400);
            Assert.Equal(0, collected.Profile.FishingProgress.AquariumPendingGold);

            // 8. Cook Combat Fish Food (Abyssal Reflex Broth -> Parry Window Bonus) & Verify Buff
            await client.PostAsJsonAsync("/api/players/me/gather", new GatherRequest { ItemId = "fish_lantern_fish", Quantity = 2, Profession = ProfessionType.Fishing }, JsonOptions);
            var cookRes = await client.PostAsJsonAsync("/api/players/me/cook", new CookRequest { RecipeId = "recipe_abyssal_parry_soup" }, JsonOptions);
            cookRes.EnsureSuccessStatusCode();
            var cookDto = await cookRes.Content.ReadFromJsonAsync<CookResponseDto>(JsonOptions);
            Assert.NotNull(cookDto.ActiveBuff);
            Assert.Equal("food_abyssal_parry_soup", cookDto.ActiveBuff.SourceItemId);
            Assert.True(cookDto.ActiveBuff.ParryWindowBonusSeconds >= 0.07f);
        }
    }
}

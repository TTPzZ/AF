using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http.Headers;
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
    public class Milestone9CookingAlchemyTests : IAsyncLifetime
    {
        private readonly BackendTestFixture _fixture;
        private static readonly JsonSerializerOptions JsonOptions = BackendTestFixture.SystemTextJsonOptions;

        public Milestone9CookingAlchemyTests(BackendTestFixture fixture)
        {
            _fixture = fixture;
        }

        public Task InitializeAsync() => _fixture.ResetStateAsync();
        public Task DisposeAsync() => Task.CompletedTask;

        [Fact]
        public void CookingAlchemyMath_QualityScalingQuickCraftFlaskAndBonuses_AreExact()
        {
            Assert.Equal(CookingQuality.Normal, CookingAlchemyMath.EvaluateMinigameQuality(0.30f, 1));
            Assert.Equal(CookingQuality.Delicious, CookingAlchemyMath.EvaluateMinigameQuality(0.65f, 1));
            Assert.Equal(CookingQuality.Masterpiece, CookingAlchemyMath.EvaluateMinigameQuality(0.90f, 1));

            // Rank 5 lowers Masterpiece bar slightly from 0.85 to 0.80
            Assert.Equal(CookingQuality.Delicious, CookingAlchemyMath.EvaluateMinigameQuality(0.82f, 4));
            Assert.Equal(CookingQuality.Masterpiece, CookingAlchemyMath.EvaluateMinigameQuality(0.82f, 5));

            var cap = new CookingAlchemyProgressDto { Rank = 1 };
            Assert.False(CookingAlchemyMath.CanQuickCraft(cap, "recipe_hearty_stew"));
            CookingAlchemyMath.IncrementRecipeCraftCount(cap, "recipe_hearty_stew", 3);
            Assert.True(CookingAlchemyMath.CanQuickCraft(cap, "recipe_hearty_stew"));
            cap.RecipeCraftCounts.Clear();
            cap.Rank = 4;
            Assert.True(CookingAlchemyMath.CanQuickCraft(cap, "recipe_elixir_crit_fury"));

            var now = new DateTime(2026, 12, 11, 10, 0, 0, DateTimeKind.Utc);
            var food = CookingAlchemyMath.BuildFoodBuff(GameCatalog.Items["food_hearty_stew"], CookingQuality.Masterpiece, true, now);
            Assert.Equal(45, food.MaxHpBonus); // 30 * 1.5
            Assert.Equal(540, (int)Math.Round((food.ExpiresAtUtc - now).TotalSeconds)); // 300 * 1.5 * 1.2

            var forgeElixir = CookingAlchemyMath.BuildElixirBuff(GameCatalog.Elixirs["elixir_forge_blessing"], CookingQuality.Masterpiece, false, now);
            Assert.True(Math.Abs(forgeElixir.PrimaryValue - 0.12f) < 0.001f); // 0.08 * 1.5

            var t1 = CookingAlchemyMath.GetFlaskProfile(1);
            var t5 = CookingAlchemyMath.GetFlaskProfile(5);
            Assert.Equal((3, 35, 0), t1);
            Assert.Equal((7, 95, 25), t5);

            var expired = new ActiveElixirBuffDto { EffectKind = ElixirEffectKind.CritFury, PrimaryValue = 0.2f, ExpiresAtUtc = now.AddSeconds(-5) };
            Assert.Equal(0f, CookingAlchemyMath.ComputeActiveElixirCombatBonuses(expired, now).CritChanceBonus);
        }

        [Fact]
        public async Task CookingAlchemy_EndToEndLoop_DualBuffsQuickCraftStoreConsumeFlaskRankAlmanac_Work()
        {
            using var client = _fixture.CreateClient();
            string uname = "chef_" + Guid.NewGuid().ToString("N")[..8];
            var regRes = await client.PostAsJsonAsync("/api/auth/register", new AuthRegisterRequest
            {
                Username = uname,
                Password = "Password123!",
                DisplayName = "Royal Chef"
            }, JsonOptions);
            regRes.EnsureSuccessStatusCode();
            var auth = await regRes.Content.ReadFromJsonAsync<AuthResponseDto>(JsonOptions);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

            // Grant M9 Starter Kit
            var kitRes = await client.PostAsJsonAsync("/api/players/me/dev/grant-kit", new DevTestKitRequest
            {
                Kit = DevTestKitType.CookingAlchemyStarterKit
            }, JsonOptions);
            kitRes.EnsureSuccessStatusCode();

            // Quick craft must initially be locked for recipe_hearty_stew
            var quickLockedRes = await client.PostAsJsonAsync("/api/cooking/craft", new CookCraftV2Request
            {
                RecipeId = "recipe_hearty_stew",
                UseQuickCraft = true,
                ConsumeImmediately = true
            }, JsonOptions);
            Assert.Equal(HttpStatusCode.Forbidden, quickLockedRes.StatusCode);

            // Craft 3 times via minigame (1 Masterpiece stored, 2 activated)
            var storeRes = await client.PostAsJsonAsync("/api/cooking/craft", new CookCraftV2Request
            {
                RecipeId = "recipe_hearty_stew",
                TimingAccuracy = 0.94f,
                UseQuickCraft = false,
                ConsumeImmediately = false
            }, JsonOptions);
            storeRes.EnsureSuccessStatusCode();
            var storedDto = await storeRes.Content.ReadFromJsonAsync<CookCraftV2ResponseDto>(JsonOptions);
            Assert.Equal(CookingQuality.Masterpiece, storedDto.Quality);
            Assert.True(storedDto.IsNewAlmanacDiscovery);
            Assert.Null(storedDto.ActiveBuff);
            Assert.Contains(storedDto.Profile.Inventory, s => s.ItemId == "food_hearty_stew" && s.Quantity >= 1);

            for (int i = 0; i < 2; i++)
            {
                var cRes = await client.PostAsJsonAsync("/api/cooking/craft", new CookCraftV2Request
                {
                    RecipeId = "recipe_hearty_stew",
                    TimingAccuracy = 0.92f,
                    UseQuickCraft = false,
                    ConsumeImmediately = true
                }, JsonOptions);
                cRes.EnsureSuccessStatusCode();
            }

            // Now Quick Craft is unlocked
            var quickOkRes = await client.PostAsJsonAsync("/api/cooking/craft", new CookCraftV2Request
            {
                RecipeId = "recipe_hearty_stew",
                UseQuickCraft = true,
                ConsumeImmediately = false
            }, JsonOptions);
            quickOkRes.EnsureSuccessStatusCode();
            var quickDto = await quickOkRes.Content.ReadFromJsonAsync<CookCraftV2ResponseDto>(JsonOptions);
            Assert.True(quickDto.UsedQuickCraft);

            // Craft Combat Elixir -> BOTH ActiveBuff and ActiveElixir run simultaneously
            var elixirRes = await client.PostAsJsonAsync("/api/cooking/craft", new CookCraftV2Request
            {
                RecipeId = "recipe_elixir_crit_fury",
                TimingAccuracy = 0.95f,
                UseQuickCraft = false,
                ConsumeImmediately = true
            }, JsonOptions);
            elixirRes.EnsureSuccessStatusCode();
            var elixirDto = await elixirRes.Content.ReadFromJsonAsync<CookCraftV2ResponseDto>(JsonOptions);
            Assert.NotNull(elixirDto.ActiveBuff);
            Assert.NotNull(elixirDto.ActiveElixir);
            Assert.Equal(ElixirEffectKind.CritFury, elixirDto.ActiveElixir.EffectKind);
            Assert.Equal(CookingQuality.Masterpiece, elixirDto.ActiveElixir.Quality);

            // Consume stored Masterpiece food from inventory
            var consumeRes = await client.PostAsJsonAsync("/api/cooking/consume", new ConsumeConsumableRequest
            {
                ItemId = "food_hearty_stew",
                PreferredQuality = CookingQuality.Masterpiece
            }, JsonOptions);
            consumeRes.EnsureSuccessStatusCode();
            var consumeDto = await consumeRes.Content.ReadFromJsonAsync<ConsumeConsumableResponseDto>(JsonOptions);
            Assert.Equal(CookingQuality.Masterpiece, consumeDto.Quality);
            Assert.NotNull(consumeDto.ActiveElixir);

            // Rank up to Rank 2 (Starter Kit starts at Lv 3, >=3 crafted, >=1 Masterpiece, >=150g)
            var rankRes = await client.PostAsJsonAsync("/api/cooking/rank-up", new { });
            rankRes.EnsureSuccessStatusCode();
            var rankDto = await rankRes.Content.ReadFromJsonAsync<CookingRankUpResponseDto>(JsonOptions);
            Assert.Equal(2, rankDto.NewRank);

            // Upgrade Flask Tier 1 -> 2
            var flaskRes = await client.PostAsJsonAsync("/api/cooking/flask/upgrade", new { });
            flaskRes.EnsureSuccessStatusCode();
            var flaskDto = await flaskRes.Content.ReadFromJsonAsync<UpgradeFlaskResponseDto>(JsonOptions);
            Assert.Equal(2, flaskDto.NewFlaskTier);
            Assert.Equal(4, flaskDto.MaxCharges);
            Assert.Equal(48, flaskDto.HealAmount);

            // Grant UnlockAllMax kit -> check Rank 5, Flask 5, Almanac milestones 1..3, and Forge elixir consumption
            var maxRes = await client.PostAsJsonAsync("/api/players/me/dev/grant-kit", new DevTestKitRequest
            {
                Kit = DevTestKitType.CookingAlchemyUnlockAllMax
            }, JsonOptions);
            maxRes.EnsureSuccessStatusCode();
            var maxProfile = await maxRes.Content.ReadFromJsonAsync<PlayerProfileDto>(JsonOptions);
            Assert.Equal(5, maxProfile.CookingAlchemyProgress.Rank);
            Assert.Equal(5, maxProfile.CookingAlchemyProgress.FlaskTier);
            Assert.Contains(3, maxProfile.CookingAlchemyProgress.ClaimedAlmanacMilestones);

            // Craft Life-Skill Forge Blessing Elixir and verify ActiveElixir updates + persists on /api/players/me
            var forgeElixirRes = await client.PostAsJsonAsync("/api/cooking/craft", new CookCraftV2Request
            {
                RecipeId = "recipe_elixir_forge_blessing",
                TimingAccuracy = 0.96f,
                UseQuickCraft = false,
                ConsumeImmediately = true
            }, JsonOptions);
            forgeElixirRes.EnsureSuccessStatusCode();

            var meRes = await client.GetAsync("/api/players/me");
            meRes.EnsureSuccessStatusCode();
            var me = await meRes.Content.ReadFromJsonAsync<PlayerProfileDto>(JsonOptions);
            Assert.Equal(ElixirEffectKind.ForgeBlessing, me.ActiveElixir.EffectKind);
            Assert.True(me.ActiveElixir.PrimaryValue >= 0.119f);

            // Softcore Death Penalty clears ActiveBuff (Food) and Combat Elixir, but PRESERVES Life-Skill Elixir
            var deathRes = await client.PostAsJsonAsync("/api/players/me/death-penalty", new DeathPenaltyRequest(), JsonOptions);
            deathRes.EnsureSuccessStatusCode();
            var deathDto = await deathRes.Content.ReadFromJsonAsync<DeathPenaltyResponseDto>(JsonOptions);
            Assert.Null(deathDto.Profile.ActiveBuff);
            Assert.NotNull(deathDto.Profile.ActiveElixir);
            Assert.Equal(ElixirEffectKind.ForgeBlessing, deathDto.Profile.ActiveElixir.EffectKind);
        }
    }
}

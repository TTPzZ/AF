using System;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using AF.Backend.Tests.Infrastructure;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using Xunit;

namespace AF.Backend.Tests
{
    [Collection("BackendIntegration")]
    public class AuthAndPlayerTests : IAsyncLifetime
    {
        private readonly BackendTestFixture _fixture;

        public AuthAndPlayerTests(BackendTestFixture fixture)
        {
            _fixture = fixture;
        }

        public Task InitializeAsync() => _fixture.ResetStateAsync();
        public Task DisposeAsync() => Task.CompletedTask;

        [Fact]
        public async Task HealthAndReady_Return200Ok()
        {
            using var client = _fixture.CreateClient();
            var health = await client.GetAsync("/health");
            Assert.Equal(HttpStatusCode.OK, health.StatusCode);

            var ready = await client.GetAsync("/ready");
            Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
        }

        [Fact]
        public async Task Register_SeedsStarterInventoryGoldProfessionsAndPlots_AndRejectsDuplicates()
        {
            using var client = _fixture.CreateClient();
            var req = new AuthRegisterRequest
            {
                Username = "alice",
                Password = "Password123!",
                DisplayName = "Alice"
            };

            var resp = await client.PostAsJsonAsync("/api/auth/register", req, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);

            var auth = await resp.Content.ReadFromJsonAsync<AuthResponseDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.NotNull(auth);
            Assert.False(string.IsNullOrWhiteSpace(auth.Token));
            Assert.Equal(DateTimeKind.Utc, auth.ExpiresAtUtc.Kind);
            Assert.Equal(200, auth.Player.Gold);
            Assert.Equal(6, auth.Player.Professions.Count);
            Assert.All(auth.Player.Professions, p =>
            {
                Assert.Equal(1, p.Level);
                Assert.Equal(0, p.Xp);
            });

            Assert.Equal(5, auth.Player.Inventory.Single(i => i.ItemId == "seed_wheat").Quantity);
            Assert.Equal(3, auth.Player.Inventory.Single(i => i.ItemId == "seed_herb").Quantity);
            Assert.Equal(3, auth.Player.Inventory.Single(i => i.ItemId == "seed_fiber").Quantity);

            // Duplicate registration rejected with 409 Conflict
            var dupResp = await client.PostAsJsonAsync("/api/auth/register", req, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Conflict, dupResp.StatusCode);
            var err = await dupResp.Content.ReadFromJsonAsync<ApiErrorDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.NotNull(err);
            Assert.Equal("USERNAME_TAKEN", err.Code);
        }

        [Fact]
        public async Task Login_ValidatesCredentials_And_MeRequiresAuth()
        {
            await _fixture.RegisterPlayerAsync("bob", "Secret123!", "Bob");

            using var anon = _fixture.CreateClient();
            var unauth = await anon.GetAsync("/api/players/me");
            Assert.Equal(HttpStatusCode.Unauthorized, unauth.StatusCode);

            var badLogin = await anon.PostAsJsonAsync("/api/auth/login", new AuthLoginRequest
            {
                Username = "bob",
                Password = "WrongPassword"
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Unauthorized, badLogin.StatusCode);

            var okLogin = await anon.PostAsJsonAsync("/api/auth/login", new AuthLoginRequest
            {
                Username = "bob",
                Password = "Secret123!"
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, okLogin.StatusCode);

            var auth = await okLogin.Content.ReadFromJsonAsync<AuthResponseDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.NotNull(auth);
            using var authed = _fixture.CreateAuthorizedClient(auth.Token);
            var meResp = await authed.GetAsync("/api/players/me");
            Assert.Equal(HttpStatusCode.OK, meResp.StatusCode);
            var profile = await meResp.Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal("Bob", profile.DisplayName);
        }

        [Fact]
        public async Task Gather_ValidatesInputs_AndLevelsProfessionAcrossThresholds()
        {
            var player = await _fixture.RegisterPlayerAsync("miner");
            using var client = _fixture.CreateAuthorizedClient(player.Token);

            var badQty = await client.PostAsJsonAsync("/api/players/me/gather", new GatherRequest
            {
                ItemId = "ore_iron",
                Quantity = 0,
                Profession = ProfessionType.Mining
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.BadRequest, badQty.StatusCode);

            var badItem = await client.PostAsJsonAsync("/api/players/me/gather", new GatherRequest
            {
                ItemId = "unknown_item",
                Quantity = 1,
                Profession = ProfessionType.Mining
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.BadRequest, badItem.StatusCode);

            // 20 * 15 = 300 XP -> Level 3 (Lvl 2 = 100, Lvl 3 = 300)
            var updated = await _fixture.GatherAsync(client, "ore_iron", 20, ProfessionType.Mining);
            Assert.Equal(20, updated.Inventory.Single(i => i.ItemId == "ore_iron").Quantity);
            var mining = updated.Professions.Single(p => p.Profession == ProfessionType.Mining);
            Assert.Equal(300, mining.Xp);
            Assert.Equal(3, mining.Level);
        }

        [Fact]
        public async Task Cook_CrossLinksFarmingAndFishing_SetsActiveBuff_AndGrantsCookingXp()
        {
            var chef = await _fixture.RegisterPlayerAsync("chef");
            using var client = _fixture.CreateAuthorizedClient(chef.Token);

            // Missing mats -> 409 Conflict
            var missingResp = await client.PostAsJsonAsync("/api/players/me/cook", new CookRequest
            {
                RecipeId = "recipe_hearty_stew"
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Conflict, missingResp.StatusCode);

            // Cross-link: Farming crop_wheat x2 + Fishing fish_river x1
            await _fixture.GatherAsync(client, "crop_wheat", 2, ProfessionType.Farming);
            await _fixture.GatherAsync(client, "fish_river", 1, ProfessionType.Fishing);

            var cookResp = await client.PostAsJsonAsync("/api/players/me/cook", new CookRequest
            {
                RecipeId = "recipe_hearty_stew"
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, cookResp.StatusCode);

            var cooked = await cookResp.Content.ReadFromJsonAsync<CookResponseDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.NotNull(cooked);
            Assert.NotNull(cooked.ActiveBuff);
            Assert.Equal("food_hearty_stew", cooked.ActiveBuff.SourceItemId);
            Assert.Equal(30, cooked.ActiveBuff.MaxHpBonus);
            Assert.Equal(15, cooked.ActiveBuff.MaxStaminaBonus);
            Assert.Equal(DateTimeKind.Utc, cooked.ActiveBuff.ExpiresAtUtc.Kind);

            Assert.DoesNotContain(cooked.Inventory, i => i.ItemId == "crop_wheat");
            Assert.DoesNotContain(cooked.Inventory, i => i.ItemId == "fish_river");
            Assert.Equal(25, cooked.Professions.Single(p => p.Profession == ProfessionType.CookingAlchemy).Xp);
        }

        [Fact]
        public async Task Equip_EnforcesSlotExclusivity_AndDeathPenaltyClampsDurabilityAtZeroWithoutLosingGear()
        {
            var hero = await _fixture.RegisterPlayerAsync("hero", displayName: "Hero");
            var smith = await _fixture.RegisterPlayerAsync("smith", displayName: "Smith");

            using var heroClient = _fixture.CreateAuthorizedClient(hero.Token);
            using var smithClient = _fixture.CreateAuthorizedClient(smith.Token);

            // Craft 2 weapons and 1 armor via Escrow so Hero owns real EquipmentInstances
            await _fixture.GatherAsync(heroClient, "ore_iron", 10, ProfessionType.Mining);
            await _fixture.GatherAsync(heroClient, "ore_coal", 4, ProfessionType.Mining);
            await _fixture.GatherAsync(heroClient, "crop_fiber", 4, ProfessionType.Farming);
            await _fixture.GatherAsync(heroClient, "drop_beast_fang", 1, ProfessionType.Warrior);

            async Task<Guid> CraftForHeroAsync(string recipeId)
            {
                var create = await heroClient.PostAsJsonAsync("/api/escrow", new CreateEscrowRequest
                {
                    RecipeId = recipeId,
                    GoldFee = 10
                }, BackendTestFixture.SystemTextJsonOptions);
                create.EnsureSuccessStatusCode();
                var contract = await create.Content.ReadFromJsonAsync<EscrowContractDto>(BackendTestFixture.SystemTextJsonOptions);

                var accept = await smithClient.PostAsync($"/api/escrow/{contract.Id}/accept", null);
                accept.EnsureSuccessStatusCode();

                var complete = await smithClient.PostAsync($"/api/escrow/{contract.Id}/complete", null);
                complete.EnsureSuccessStatusCode();
                var done = await complete.Content.ReadFromJsonAsync<EscrowContractDto>(BackendTestFixture.SystemTextJsonOptions);
                return done.ResultEquipmentInstanceId.Value;
            }

            var blade1Id = await CraftForHeroAsync("recipe_iron_blade");
            var blade2Id = await CraftForHeroAsync("recipe_iron_blade");
            var armorId = await CraftForHeroAsync("recipe_guardian_mail");

            // Smith cannot equip Hero's item -> 403
            var forbiddenEquip = await smithClient.PostAsync($"/api/players/me/equipment/{blade1Id}/equip", null);
            Assert.Equal(HttpStatusCode.Forbidden, forbiddenEquip.StatusCode);

            // Equip blade1 + armor
            await (await heroClient.PostAsync($"/api/players/me/equipment/{blade1Id}/equip", null)).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            await (await heroClient.PostAsync($"/api/players/me/equipment/{armorId}/equip", null)).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);

            // Equip blade2 -> unequips blade1, keeps armor equipped
            var equip2Resp = await heroClient.PostAsync($"/api/players/me/equipment/{blade2Id}/equip", null);
            Assert.Equal(HttpStatusCode.OK, equip2Resp.StatusCode);
            var afterEquip = await equip2Resp.Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.False(afterEquip.Equipment.Single(e => e.Id == blade1Id).IsEquipped);
            Assert.True(afterEquip.Equipment.Single(e => e.Id == blade2Id).IsEquipped);
            Assert.True(afterEquip.Equipment.Single(e => e.Id == armorId).IsEquipped);

            // Cook food to set ActiveBuff
            await _fixture.GatherAsync(heroClient, "crop_wheat", 2, ProfessionType.Farming);
            await _fixture.GatherAsync(heroClient, "fish_river", 1, ProfessionType.Fishing);
            var cookResp = await heroClient.PostAsJsonAsync("/api/players/me/cook", new CookRequest { RecipeId = "recipe_hearty_stew" }, BackendTestFixture.SystemTextJsonOptions);
            cookResp.EnsureSuccessStatusCode();

            // Apply death penalty 11 times (100 durability -> 0, and once more at 0 -> stays 0 and never deleted)
            DeathPenaltyResponseDto lastPenalty = null;
            for (int i = 0; i < 11; i++)
            {
                var dpResp = await heroClient.PostAsJsonAsync("/api/players/me/death-penalty", new DeathPenaltyRequest
                {
                    DroppedItemStacksCount = 1
                }, BackendTestFixture.SystemTextJsonOptions);
                Assert.Equal(HttpStatusCode.OK, dpResp.StatusCode);
                lastPenalty = await dpResp.Content.ReadFromJsonAsync<DeathPenaltyResponseDto>(BackendTestFixture.SystemTextJsonOptions);
                if (i == 0)
                {
                    Assert.True(lastPenalty.BuffCleared);
                    Assert.Equal(90, lastPenalty.Profile.Equipment.Single(e => e.Id == blade2Id).Durability);
                    Assert.Equal(90, lastPenalty.Profile.Equipment.Single(e => e.Id == armorId).Durability);
                    Assert.Equal(100, lastPenalty.Profile.Equipment.Single(e => e.Id == blade1Id).Durability);
                }
            }

            Assert.Null(lastPenalty.Profile.ActiveBuff);
            Assert.Equal(3, lastPenalty.Profile.Equipment.Count);
            Assert.Equal(0, lastPenalty.Profile.Equipment.Single(e => e.Id == blade2Id).Durability);
            Assert.Equal(0, lastPenalty.Profile.Equipment.Single(e => e.Id == armorId).Durability);
            Assert.True(lastPenalty.Profile.Equipment.Single(e => e.Id == blade2Id).IsEquipped);
            Assert.True(lastPenalty.Profile.Equipment.Single(e => e.Id == armorId).IsEquipped);
            Assert.Equal(100, lastPenalty.Profile.Equipment.Single(e => e.Id == blade1Id).Durability);
        }
    }
}

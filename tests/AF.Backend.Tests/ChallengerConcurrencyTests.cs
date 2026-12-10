using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;
using AF.Backend.Tests.Infrastructure;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using Xunit;

namespace AF.Backend.Tests
{
    [Collection("BackendIntegration")]
    public class ChallengerConcurrencyTests : IAsyncLifetime
    {
        private readonly BackendTestFixture _fixture;

        public ChallengerConcurrencyTests(BackendTestFixture fixture)
        {
            _fixture = fixture;
        }

        public Task InitializeAsync() => _fixture.ResetStateAsync();
        public Task DisposeAsync() => Task.CompletedTask;

        [Fact]
        public async Task Escrow_ConcurrentCreateWithMatsForOne_AllowsOnlyOne_AndRejectsInvalidInputs()
        {
            var client = await _fixture.RegisterPlayerAsync("esc_race_client");
            using var http = _fixture.CreateAuthorizedClient(client.Token);

            // Invalid inputs: negative fee, unknown recipe, CookingAlchemy recipe, long.MaxValue fee
            Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsJsonAsync("/api/escrow", new CreateEscrowRequest
            {
                RecipeId = "recipe_iron_blade",
                GoldFee = -1
            }, BackendTestFixture.SystemTextJsonOptions)).StatusCode);

            Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsJsonAsync("/api/escrow", new CreateEscrowRequest
            {
                RecipeId = "recipe_does_not_exist",
                GoldFee = 10
            }, BackendTestFixture.SystemTextJsonOptions)).StatusCode);

            Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsJsonAsync("/api/escrow", new CreateEscrowRequest
            {
                RecipeId = "recipe_iron_tonic",
                GoldFee = 10
            }, BackendTestFixture.SystemTextJsonOptions)).StatusCode);

            Assert.Equal(HttpStatusCode.Conflict, (await http.PostAsJsonAsync("/api/escrow", new CreateEscrowRequest
            {
                RecipeId = "recipe_iron_blade",
                GoldFee = long.MaxValue
            }, BackendTestFixture.SystemTextJsonOptions)).StatusCode);

            // Gather exact mats for 1 iron blade
            await _fixture.GatherAsync(http, "ore_iron", 3, ProfessionType.Mining);
            await _fixture.GatherAsync(http, "ore_coal", 2, ProfessionType.Mining);
            await _fixture.GatherAsync(http, "crop_fiber", 1, ProfessionType.Farming);

            var responses = await Task.WhenAll(
                http.PostAsJsonAsync("/api/escrow", new CreateEscrowRequest { RecipeId = "recipe_iron_blade", GoldFee = 100 }, BackendTestFixture.SystemTextJsonOptions),
                http.PostAsJsonAsync("/api/escrow", new CreateEscrowRequest { RecipeId = "recipe_iron_blade", GoldFee = 100 }, BackendTestFixture.SystemTextJsonOptions));

            Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
            Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));

            var me = await (await http.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(100, me.Gold);
            Assert.DoesNotContain(me.Inventory, i => i.ItemId == "ore_iron");
        }

        [Fact]
        public async Task Escrow_BlacksmithCanCancelInProgress_RefundsClientFully()
        {
            var client = await _fixture.RegisterPlayerAsync("esc_bs_cancel_c");
            var smith = await _fixture.RegisterPlayerAsync("esc_bs_cancel_s");
            using var clientHttp = _fixture.CreateAuthorizedClient(client.Token);
            using var smithHttp = _fixture.CreateAuthorizedClient(smith.Token);

            await _fixture.GatherAsync(clientHttp, "ore_iron", 3, ProfessionType.Mining);
            await _fixture.GatherAsync(clientHttp, "ore_coal", 2, ProfessionType.Mining);
            await _fixture.GatherAsync(clientHttp, "crop_fiber", 1, ProfessionType.Farming);

            var created = await (await clientHttp.PostAsJsonAsync("/api/escrow", new CreateEscrowRequest
            {
                RecipeId = "recipe_iron_blade",
                GoldFee = 150
            }, BackendTestFixture.SystemTextJsonOptions)).Content.ReadFromJsonAsync<EscrowContractDto>(BackendTestFixture.SystemTextJsonOptions);

            (await smithHttp.PostAsync($"/api/escrow/{created.Id}/accept", null)).EnsureSuccessStatusCode();

            var cancelResp = await smithHttp.PostAsync($"/api/escrow/{created.Id}/cancel", null);
            Assert.Equal(HttpStatusCode.OK, cancelResp.StatusCode);
            var cancelled = await cancelResp.Content.ReadFromJsonAsync<EscrowContractDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(EscrowStatus.Cancelled, cancelled.Status);

            // Subsequent complete must fail 409
            Assert.Equal(HttpStatusCode.Conflict, (await smithHttp.PostAsync($"/api/escrow/{created.Id}/complete", null)).StatusCode);

            var clientProfile = await (await clientHttp.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            var smithProfile = await (await smithHttp.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(200, clientProfile.Gold);
            Assert.Equal(200, smithProfile.Gold);
            Assert.Equal(3, clientProfile.Inventory.Single(i => i.ItemId == "ore_iron").Quantity);
            Assert.Empty(clientProfile.Equipment);
        }

        [Fact]
        public async Task Trade_SameEquippedEquipmentOfferedInTwoTrades_ConcurrentConfirmAllowsOnlyOne()
        {
            var owner = await _fixture.RegisterPlayerAsync("eq_owner");
            var buyer1 = await _fixture.RegisterPlayerAsync("eq_buyer1");
            var buyer2 = await _fixture.RegisterPlayerAsync("eq_buyer2");

            using var ownerHttp = _fixture.CreateAuthorizedClient(owner.Token);
            using var b1Http = _fixture.CreateAuthorizedClient(buyer1.Token);
            using var b2Http = _fixture.CreateAuthorizedClient(buyer2.Token);

            // Craft and equip an iron blade for owner
            await _fixture.GatherAsync(ownerHttp, "ore_iron", 3, ProfessionType.Mining);
            await _fixture.GatherAsync(ownerHttp, "ore_coal", 2, ProfessionType.Mining);
            await _fixture.GatherAsync(ownerHttp, "crop_fiber", 1, ProfessionType.Farming);

            var esc = await (await ownerHttp.PostAsJsonAsync("/api/escrow", new CreateEscrowRequest
            {
                RecipeId = "recipe_iron_blade",
                GoldFee = 50
            }, BackendTestFixture.SystemTextJsonOptions)).Content.ReadFromJsonAsync<EscrowContractDto>(BackendTestFixture.SystemTextJsonOptions);
            (await b1Http.PostAsync($"/api/escrow/{esc.Id}/accept", null)).EnsureSuccessStatusCode();
            var done = await (await b1Http.PostAsync($"/api/escrow/{esc.Id}/complete", null)).Content.ReadFromJsonAsync<EscrowContractDto>(BackendTestFixture.SystemTextJsonOptions);
            var bladeId = done.ResultEquipmentInstanceId.Value;

            (await ownerHttp.PostAsync($"/api/players/me/equipment/{bladeId}/equip", null)).EnsureSuccessStatusCode();

            // Duplicate EquipmentInstanceId in single offer rejected 400
            var tDup = await (await ownerHttp.PostAsJsonAsync("/api/trades", new CreateTradeRequest { TargetPlayerId = buyer1.Player.Id }, BackendTestFixture.SystemTextJsonOptions)).Content.ReadFromJsonAsync<TradeSessionDto>(BackendTestFixture.SystemTextJsonOptions);
            var dupEqOffer = await ownerHttp.PostAsJsonAsync($"/api/trades/{tDup.Id}/offer", new TradeOfferRequest
            {
                EquipmentInstanceIds = new List<Guid> { bladeId, bladeId }
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.BadRequest, dupEqOffer.StatusCode);

            // Offer same equipped blade in trade 1 (to buyer1) and trade 2 (to buyer2)
            var t1 = tDup;
            var t2 = await (await ownerHttp.PostAsJsonAsync("/api/trades", new CreateTradeRequest { TargetPlayerId = buyer2.Player.Id }, BackendTestFixture.SystemTextJsonOptions)).Content.ReadFromJsonAsync<TradeSessionDto>(BackendTestFixture.SystemTextJsonOptions);

            (await ownerHttp.PostAsJsonAsync($"/api/trades/{t1.Id}/offer", new TradeOfferRequest { EquipmentInstanceIds = new List<Guid> { bladeId } }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();
            (await b1Http.PostAsJsonAsync($"/api/trades/{t1.Id}/offer", new TradeOfferRequest { GoldAmount = 50 }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();
            (await ownerHttp.PostAsJsonAsync($"/api/trades/{t1.Id}/lock", new TradeLockRequest { Locked = true }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();
            (await b1Http.PostAsJsonAsync($"/api/trades/{t1.Id}/lock", new TradeLockRequest { Locked = true }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();
            (await ownerHttp.PostAsync($"/api/trades/{t1.Id}/confirm", null)).EnsureSuccessStatusCode();

            (await ownerHttp.PostAsJsonAsync($"/api/trades/{t2.Id}/offer", new TradeOfferRequest { EquipmentInstanceIds = new List<Guid> { bladeId } }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();
            (await b2Http.PostAsJsonAsync($"/api/trades/{t2.Id}/offer", new TradeOfferRequest { GoldAmount = 50 }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();
            (await ownerHttp.PostAsJsonAsync($"/api/trades/{t2.Id}/lock", new TradeLockRequest { Locked = true }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();
            (await b2Http.PostAsJsonAsync($"/api/trades/{t2.Id}/lock", new TradeLockRequest { Locked = true }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();
            (await ownerHttp.PostAsync($"/api/trades/{t2.Id}/confirm", null)).EnsureSuccessStatusCode();

            var race = await Task.WhenAll(
                b1Http.PostAsync($"/api/trades/{t1.Id}/confirm", null),
                b2Http.PostAsync($"/api/trades/{t2.Id}/confirm", null));

            Assert.Equal(1, race.Count(r => r.StatusCode == HttpStatusCode.OK));
            Assert.Equal(1, race.Count(r => r.StatusCode == HttpStatusCode.Conflict));

            var pOwner = await (await ownerHttp.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            var pB1 = await (await b1Http.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            var pB2 = await (await b2Http.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);

            Assert.Empty(pOwner.Equipment);
            var allTransferred = pB1.Equipment.Concat(pB2.Equipment).ToList();
            Assert.Single(allTransferred);
            Assert.Equal(bladeId, allTransferred[0].Id);
            Assert.False(allTransferred[0].IsEquipped);
            Assert.Equal(200, pOwner.Gold); // 200 - 50 escrow + 50 trade
        }

        [Fact]
        public async Task Trade_ConfirmVsCancelRace_AndConcurrentDualConfirm_MaintainsAssetConservation()
        {
            var a = await _fixture.RegisterPlayerAsync("tr_race_a");
            var b = await _fixture.RegisterPlayerAsync("tr_race_b");
            using var aHttp = _fixture.CreateAuthorizedClient(a.Token);
            using var bHttp = _fixture.CreateAuthorizedClient(b.Token);

            // Unlock after partner confirm -> resets confirmations and rejects confirm with 409
            var t1 = await (await aHttp.PostAsJsonAsync("/api/trades", new CreateTradeRequest { TargetPlayerId = b.Player.Id }, BackendTestFixture.SystemTextJsonOptions)).Content.ReadFromJsonAsync<TradeSessionDto>(BackendTestFixture.SystemTextJsonOptions);
            (await aHttp.PostAsJsonAsync($"/api/trades/{t1.Id}/offer", new TradeOfferRequest { GoldAmount = 50 }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();
            (await aHttp.PostAsJsonAsync($"/api/trades/{t1.Id}/lock", new TradeLockRequest { Locked = true }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();
            (await bHttp.PostAsJsonAsync($"/api/trades/{t1.Id}/lock", new TradeLockRequest { Locked = true }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();
            (await bHttp.PostAsync($"/api/trades/{t1.Id}/confirm", null)).EnsureSuccessStatusCode();

            var unlocked = await (await aHttp.PostAsJsonAsync($"/api/trades/{t1.Id}/lock", new TradeLockRequest { Locked = false }, BackendTestFixture.SystemTextJsonOptions)).Content.ReadFromJsonAsync<TradeSessionDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.False(unlocked.PlayerA.Locked);
            Assert.False(unlocked.PlayerA.Confirmed);
            Assert.False(unlocked.PlayerB.Confirmed);
            Assert.Equal(HttpStatusCode.Conflict, (await aHttp.PostAsync($"/api/trades/{t1.Id}/confirm", null)).StatusCode);

            // Re-lock and confirm A, then race B's confirm against A's cancel
            (await aHttp.PostAsJsonAsync($"/api/trades/{t1.Id}/lock", new TradeLockRequest { Locked = true }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();
            (await aHttp.PostAsync($"/api/trades/{t1.Id}/confirm", null)).EnsureSuccessStatusCode();

            var race = await Task.WhenAll(
                bHttp.PostAsync($"/api/trades/{t1.Id}/confirm", null),
                aHttp.PostAsync($"/api/trades/{t1.Id}/cancel", null));

            Assert.Equal(1, race.Count(r => r.StatusCode == HttpStatusCode.OK));
            Assert.Equal(1, race.Count(r => r.StatusCode == HttpStatusCode.Conflict));

            var pa = await (await aHttp.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            var pb = await (await bHttp.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(400, pa.Gold + pb.Gold);
        }

        [Fact]
        public async Task Homestead_ConcurrentStealQuotaBoundary_SettingsToggleRace_AndPlotValidation()
        {
            var owner = await _fixture.RegisterPlayerAsync("hs_owner");
            var visitor = await _fixture.RegisterPlayerAsync("hs_visitor");
            using var ownerHttp = _fixture.CreateAuthorizedClient(owner.Token);
            using var visitorHttp = _fixture.CreateAuthorizedClient(visitor.Token);

            // Plot index boundaries (<0 and >=6) -> 400
            foreach (int badIdx in new[] { -1, 6, 99 })
            {
                Assert.Equal(HttpStatusCode.BadRequest, (await ownerHttp.PostAsJsonAsync("/api/homestead/me/plant", new PlantCropRequest { PlotIndex = badIdx, SeedItemId = "seed_wheat" }, BackendTestFixture.SystemTextJsonOptions)).StatusCode);
                Assert.Equal(HttpStatusCode.BadRequest, (await ownerHttp.PostAsJsonAsync("/api/homestead/me/water", new PlotActionRequest { PlotIndex = badIdx }, BackendTestFixture.SystemTextJsonOptions)).StatusCode);
                Assert.Equal(HttpStatusCode.BadRequest, (await ownerHttp.PostAsJsonAsync("/api/homestead/me/harvest", new PlotActionRequest { PlotIndex = badIdx }, BackendTestFixture.SystemTextJsonOptions)).StatusCode);
                Assert.Equal(HttpStatusCode.BadRequest, (await visitorHttp.PostAsJsonAsync($"/api/homestead/{owner.Player.Id}/help-water", new PlotActionRequest { PlotIndex = badIdx }, BackendTestFixture.SystemTextJsonOptions)).StatusCode);
                Assert.Equal(HttpStatusCode.BadRequest, (await visitorHttp.PostAsJsonAsync($"/api/homestead/{owner.Player.Id}/steal", new PlotActionRequest { PlotIndex = badIdx }, BackendTestFixture.SystemTextJsonOptions)).StatusCode);
            }

            // Plant 3 plots and set quota = 1
            for (int i = 0; i < 3; i++)
            {
                (await ownerHttp.PostAsJsonAsync("/api/homestead/me/plant", new PlantCropRequest { PlotIndex = i, SeedItemId = "seed_wheat" }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();
            }
            (await ownerHttp.PutAsJsonAsync("/api/homestead/me/settings", new HomesteadSettingsRequest
            {
                AllowVisitorSteal = true,
                StealQuotaPerVisitor = 1,
                StealCooldownSeconds = 300
            }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();

            // Concurrent steals across plot 0 & plot 1 when StealQuotaPerVisitor == 1 -> exactly 1 OK, 1 Conflict
            var stealRace = await Task.WhenAll(
                visitorHttp.PostAsJsonAsync($"/api/homestead/{owner.Player.Id}/steal", new PlotActionRequest { PlotIndex = 0 }, BackendTestFixture.SystemTextJsonOptions),
                visitorHttp.PostAsJsonAsync($"/api/homestead/{owner.Player.Id}/steal", new PlotActionRequest { PlotIndex = 1 }, BackendTestFixture.SystemTextJsonOptions));

            Assert.Equal(1, stealRace.Count(r => r.StatusCode == HttpStatusCode.OK));
            Assert.Equal(1, stealRace.Count(r => r.StatusCode == HttpStatusCode.Conflict));

            // Even if Redis steal key expires/is deleted early, DB HomesteadStealLogs still enforces cooldown!
            var redis = _fixture.Services.GetRequiredService<IConnectionMultiplexer>();
            await redis.GetDatabase(BackendTestFixture.TestRedisDatabaseIndex)
                .KeyDeleteAsync($"homestead:steal:{owner.Player.Id}:{visitor.Player.Id}");
            var stillBlockedByDb = await visitorHttp.PostAsJsonAsync($"/api/homestead/{owner.Player.Id}/steal", new PlotActionRequest { PlotIndex = 2 }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Conflict, stillBlockedByDb.StatusCode);

            // Advance past cooldown, then race AllowVisitorSteal=false vs Steal on plot 2
            _fixture.FakeTime.Advance(TimeSpan.FromSeconds(301));
            var toggleTask = ownerHttp.PutAsJsonAsync("/api/homestead/me/settings", new HomesteadSettingsRequest
            {
                AllowVisitorSteal = false,
                StealQuotaPerVisitor = 1,
                StealCooldownSeconds = 300
            }, BackendTestFixture.SystemTextJsonOptions);
            var stealTask = visitorHttp.PostAsJsonAsync($"/api/homestead/{owner.Player.Id}/steal", new PlotActionRequest { PlotIndex = 2 }, BackendTestFixture.SystemTextJsonOptions);

            var toggleResp = await toggleTask;
            var stealResp = await stealTask;
            Assert.Equal(HttpStatusCode.OK, toggleResp.StatusCode);
            Assert.True(stealResp.StatusCode == HttpStatusCode.OK || stealResp.StatusCode == HttpStatusCode.Forbidden);

            // After toggle settled to false, any subsequent steal MUST be 403 Forbidden
            var afterDisable = await visitorHttp.PostAsJsonAsync($"/api/homestead/{owner.Player.Id}/steal", new PlotActionRequest { PlotIndex = 2 }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Forbidden, afterDisable.StatusCode);
        }

        [Fact]
        public async Task Player_ConcurrentDeathPenalty_And_InputValidation_HandledSafely()
        {
            var hero = await _fixture.RegisterPlayerAsync("dp_hero");
            var smith = await _fixture.RegisterPlayerAsync("dp_smith");
            using var heroHttp = _fixture.CreateAuthorizedClient(hero.Token);
            using var smithHttp = _fixture.CreateAuthorizedClient(smith.Token);

            // Invalid gather inputs (negative quantity, unknown item, invalid enum value)
            Assert.Equal(HttpStatusCode.BadRequest, (await heroHttp.PostAsJsonAsync("/api/players/me/gather", new GatherRequest
            {
                ItemId = "ore_iron",
                Quantity = -5,
                Profession = ProfessionType.Mining
            }, BackendTestFixture.SystemTextJsonOptions)).StatusCode);

            Assert.Equal(HttpStatusCode.BadRequest, (await heroHttp.PostAsJsonAsync("/api/players/me/gather", new GatherRequest
            {
                ItemId = "invalid_item_xyz",
                Quantity = 1,
                Profession = ProfessionType.Mining
            }, BackendTestFixture.SystemTextJsonOptions)).StatusCode);

            var invalidProfResp = await heroHttp.PostAsync("/api/players/me/gather",
                new StringContent("{\"itemId\":\"ore_iron\",\"quantity\":1,\"profession\":999}", Encoding.UTF8, "application/json"));
            Assert.Equal(HttpStatusCode.BadRequest, invalidProfResp.StatusCode);

            // Craft and equip blade
            await _fixture.GatherAsync(heroHttp, "ore_iron", 3, ProfessionType.Mining);
            await _fixture.GatherAsync(heroHttp, "ore_coal", 2, ProfessionType.Mining);
            await _fixture.GatherAsync(heroHttp, "crop_fiber", 1, ProfessionType.Farming);
            var esc = await (await heroHttp.PostAsJsonAsync("/api/escrow", new CreateEscrowRequest { RecipeId = "recipe_iron_blade", GoldFee = 10 }, BackendTestFixture.SystemTextJsonOptions)).Content.ReadFromJsonAsync<EscrowContractDto>(BackendTestFixture.SystemTextJsonOptions);
            (await smithHttp.PostAsync($"/api/escrow/{esc.Id}/accept", null)).EnsureSuccessStatusCode();
            var done = await (await smithHttp.PostAsync($"/api/escrow/{esc.Id}/complete", null)).Content.ReadFromJsonAsync<EscrowContractDto>(BackendTestFixture.SystemTextJsonOptions);
            var bladeId = done.ResultEquipmentInstanceId.Value;

            // Smith cannot equip Hero's gear -> 403; Hero equipping unknown Guid -> 404
            Assert.Equal(HttpStatusCode.Forbidden, (await smithHttp.PostAsync($"/api/players/me/equipment/{bladeId}/equip", null)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await heroHttp.PostAsync($"/api/players/me/equipment/{Guid.NewGuid()}/equip", null)).StatusCode);

            (await heroHttp.PostAsync($"/api/players/me/equipment/{bladeId}/equip", null)).EnsureSuccessStatusCode();

            // 12 concurrent death-penalty calls -> all 200, durability clamps at 0 and gear stays equipped/owned
            var dpTasks = Enumerable.Range(0, 12)
                .Select(_ => heroHttp.PostAsJsonAsync("/api/players/me/death-penalty", new DeathPenaltyRequest { DroppedItemStacksCount = 2 }, BackendTestFixture.SystemTextJsonOptions))
                .ToArray();
            var dpResps = await Task.WhenAll(dpTasks);
            Assert.All(dpResps, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));

            var me = await (await heroHttp.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Single(me.Equipment);
            Assert.Equal(0, me.Equipment[0].Durability);
            Assert.True(me.Equipment[0].IsEquipped);
        }
    }
}

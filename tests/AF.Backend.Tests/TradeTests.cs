using System;
using System.Collections.Generic;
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
    public class TradeTests : IAsyncLifetime
    {
        private readonly BackendTestFixture _fixture;

        public TradeTests(BackendTestFixture fixture)
        {
            _fixture = fixture;
        }

        public Task InitializeAsync() => _fixture.ResetStateAsync();
        public Task DisposeAsync() => Task.CompletedTask;

        [Fact]
        public async Task Trade_AuthOfferValidation_LockReset_AndAtomicSwapClearsIsEquipped()
        {
            var a = await _fixture.RegisterPlayerAsync("trader_a", displayName: "TraderA");
            var b = await _fixture.RegisterPlayerAsync("trader_b", displayName: "TraderB");
            var c = await _fixture.RegisterPlayerAsync("outsider_c", displayName: "Outsider");

            using var clientA = _fixture.CreateAuthorizedClient(a.Token);
            using var clientB = _fixture.CreateAuthorizedClient(b.Token);
            using var clientC = _fixture.CreateAuthorizedClient(c.Token);

            // Craft an iron blade for A via Escrow with B, then A equips it
            await _fixture.GatherAsync(clientA, "ore_iron", 3, ProfessionType.Mining);
            await _fixture.GatherAsync(clientA, "ore_coal", 2, ProfessionType.Mining);
            await _fixture.GatherAsync(clientA, "crop_fiber", 1, ProfessionType.Farming);

            var escrowCreate = await (await clientA.PostAsJsonAsync("/api/escrow", new CreateEscrowRequest
            {
                RecipeId = "recipe_iron_blade",
                GoldFee = 50
            }, BackendTestFixture.SystemTextJsonOptions)).Content.ReadFromJsonAsync<EscrowContractDto>(BackendTestFixture.SystemTextJsonOptions);
            (await clientB.PostAsync($"/api/escrow/{escrowCreate.Id}/accept", null)).EnsureSuccessStatusCode();
            var escrowDone = await (await clientB.PostAsync($"/api/escrow/{escrowCreate.Id}/complete", null)).Content.ReadFromJsonAsync<EscrowContractDto>(BackendTestFixture.SystemTextJsonOptions);
            var bladeId = escrowDone.ResultEquipmentInstanceId.Value;

            // A equips the blade (A now has 150 gold, B has 250 gold)
            (await clientA.PostAsync($"/api/players/me/equipment/{bladeId}/equip", null)).EnsureSuccessStatusCode();

            // B gathers ore_iron x4 to offer
            await _fixture.GatherAsync(clientB, "ore_iron", 4, ProfessionType.Mining);

            // Self-trade rejected 400
            var selfTrade = await clientA.PostAsJsonAsync("/api/trades", new CreateTradeRequest { TargetPlayerId = a.Player.Id }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.BadRequest, selfTrade.StatusCode);

            // Create trade A -> B
            var createResp = await clientA.PostAsJsonAsync("/api/trades", new CreateTradeRequest { TargetPlayerId = b.Player.Id }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
            var trade = await createResp.Content.ReadFromJsonAsync<TradeSessionDto>(BackendTestFixture.SystemTextJsonOptions);

            // Non-participant C rejected 403 on get/offer/lock/confirm/cancel
            Assert.Equal(HttpStatusCode.Forbidden, (await clientC.GetAsync($"/api/trades/{trade.Id}")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await clientC.PostAsJsonAsync($"/api/trades/{trade.Id}/offer", new TradeOfferRequest(), BackendTestFixture.SystemTextJsonOptions)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await clientC.PostAsJsonAsync($"/api/trades/{trade.Id}/lock", new TradeLockRequest { Locked = true }, BackendTestFixture.SystemTextJsonOptions)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await clientC.PostAsync($"/api/trades/{trade.Id}/confirm", null)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await clientC.PostAsync($"/api/trades/{trade.Id}/cancel", null)).StatusCode);

            // Invalid offers rejected
            Assert.Equal(HttpStatusCode.BadRequest, (await clientA.PostAsJsonAsync($"/api/trades/{trade.Id}/offer", new TradeOfferRequest { GoldAmount = -1 }, BackendTestFixture.SystemTextJsonOptions)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await clientA.PostAsJsonAsync($"/api/trades/{trade.Id}/offer", new TradeOfferRequest { GoldAmount = 9999 }, BackendTestFixture.SystemTextJsonOptions)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await clientA.PostAsJsonAsync($"/api/trades/{trade.Id}/offer", new TradeOfferRequest
            {
                Items = new List<TradeOfferItemDto> { new TradeOfferItemDto { ItemId = "seed_wheat", Quantity = 0 } }
            }, BackendTestFixture.SystemTextJsonOptions)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await clientA.PostAsJsonAsync($"/api/trades/{trade.Id}/offer", new TradeOfferRequest
            {
                Items = new List<TradeOfferItemDto>
                {
                    new TradeOfferItemDto { ItemId = "seed_wheat", Quantity = 1 },
                    new TradeOfferItemDto { ItemId = "seed_wheat", Quantity = 1 }
                }
            }, BackendTestFixture.SystemTextJsonOptions)).StatusCode);
            // B cannot offer A's equipment -> 403
            Assert.Equal(HttpStatusCode.Forbidden, (await clientB.PostAsJsonAsync($"/api/trades/{trade.Id}/offer", new TradeOfferRequest
            {
                EquipmentInstanceIds = new List<Guid> { bladeId }
            }, BackendTestFixture.SystemTextJsonOptions)).StatusCode);

            // A offers equipped blade + 20 gold; B offers 40 gold + ore_iron x4
            var offerA = await clientA.PostAsJsonAsync($"/api/trades/{trade.Id}/offer", new TradeOfferRequest
            {
                GoldAmount = 20,
                EquipmentInstanceIds = new List<Guid> { bladeId }
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, offerA.StatusCode);

            var offerB = await clientB.PostAsJsonAsync($"/api/trades/{trade.Id}/offer", new TradeOfferRequest
            {
                GoldAmount = 40,
                Items = new List<TradeOfferItemDto> { new TradeOfferItemDto { ItemId = "ore_iron", Quantity = 4 } }
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, offerB.StatusCode);

            // Confirm before both locked -> 409 Conflict
            Assert.Equal(HttpStatusCode.Conflict, (await clientA.PostAsync($"/api/trades/{trade.Id}/confirm", null)).StatusCode);

            // Both lock
            (await clientA.PostAsJsonAsync($"/api/trades/{trade.Id}/lock", new TradeLockRequest { Locked = true }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();
            (await clientB.PostAsJsonAsync($"/api/trades/{trade.Id}/lock", new TradeLockRequest { Locked = true }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();

            // A confirms (1 of 2), then B changes offer -> MUST reset BOTH Locked and Confirmed to false!
            var partialConfirm = await (await clientA.PostAsync($"/api/trades/{trade.Id}/confirm", null)).Content.ReadFromJsonAsync<TradeSessionDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.True(partialConfirm.PlayerA.Confirmed);
            Assert.False(partialConfirm.PlayerB.Confirmed);

            var changedB = await (await clientB.PostAsJsonAsync($"/api/trades/{trade.Id}/offer", new TradeOfferRequest
            {
                GoldAmount = 45,
                Items = new List<TradeOfferItemDto> { new TradeOfferItemDto { ItemId = "ore_iron", Quantity = 4 } }
            }, BackendTestFixture.SystemTextJsonOptions)).Content.ReadFromJsonAsync<TradeSessionDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.False(changedB.PlayerA.Locked);
            Assert.False(changedB.PlayerB.Locked);
            Assert.False(changedB.PlayerA.Confirmed);
            Assert.False(changedB.PlayerB.Confirmed);

            // Confirm after offer change (unlocked) -> 409 Conflict
            Assert.Equal(HttpStatusCode.Conflict, (await clientA.PostAsync($"/api/trades/{trade.Id}/confirm", null)).StatusCode);

            // Both lock, A confirms, then B unlocks -> resets Confirmed
            await clientA.PostAsJsonAsync($"/api/trades/{trade.Id}/lock", new TradeLockRequest { Locked = true }, BackendTestFixture.SystemTextJsonOptions);
            await clientB.PostAsJsonAsync($"/api/trades/{trade.Id}/lock", new TradeLockRequest { Locked = true }, BackendTestFixture.SystemTextJsonOptions);
            await clientA.PostAsync($"/api/trades/{trade.Id}/confirm", null);
            var unlockedB = await (await clientB.PostAsJsonAsync($"/api/trades/{trade.Id}/lock", new TradeLockRequest { Locked = false }, BackendTestFixture.SystemTextJsonOptions)).Content.ReadFromJsonAsync<TradeSessionDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.False(unlockedB.PlayerA.Confirmed);
            Assert.False(unlockedB.PlayerB.Confirmed);

            // Lock both and confirm both -> Completed!
            await clientB.PostAsJsonAsync($"/api/trades/{trade.Id}/lock", new TradeLockRequest { Locked = true }, BackendTestFixture.SystemTextJsonOptions);
            await clientA.PostAsync($"/api/trades/{trade.Id}/confirm", null);
            var completedResp = await clientB.PostAsync($"/api/trades/{trade.Id}/confirm", null);
            Assert.Equal(HttpStatusCode.OK, completedResp.StatusCode);
            var completed = await completedResp.Content.ReadFromJsonAsync<TradeSessionDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(TradeStatus.Completed, completed.Status);
            Assert.NotNull(completed.CompletedAtUtc);

            // Verify atomic swap: A gold 150 - 20 + 45 = 175; B gold 250 - 45 + 20 = 225
            var profileA = await (await clientA.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            var profileB = await (await clientB.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);

            Assert.Equal(175, profileA.Gold);
            Assert.Equal(225, profileB.Gold);
            Assert.Equal(4, profileA.Inventory.Single(i => i.ItemId == "ore_iron").Quantity);
            Assert.DoesNotContain(profileB.Inventory, i => i.ItemId == "ore_iron");
            Assert.Empty(profileA.Equipment);
            Assert.Single(profileB.Equipment);
            Assert.Equal(bladeId, profileB.Equipment[0].Id);
            Assert.False(profileB.Equipment[0].IsEquipped);
        }

        [Fact]
        public async Task TradeConfirm_RevalidatesAssets_AndConcurrentDoubleSpendOnlyAllowsOneSuccess()
        {
            var spender = await _fixture.RegisterPlayerAsync("spender", displayName: "Spender");
            var receiver1 = await _fixture.RegisterPlayerAsync("recv1", displayName: "Recv1");
            var receiver2 = await _fixture.RegisterPlayerAsync("recv2", displayName: "Recv2");

            using var spenderClient = _fixture.CreateAuthorizedClient(spender.Token);
            using var recv1Client = _fixture.CreateAuthorizedClient(receiver1.Token);
            using var recv2Client = _fixture.CreateAuthorizedClient(receiver2.Token);

            // Spender starts with 200 gold. Create 2 trades each offering ALL 200 gold.
            var t1 = await (await spenderClient.PostAsJsonAsync("/api/trades", new CreateTradeRequest { TargetPlayerId = receiver1.Player.Id }, BackendTestFixture.SystemTextJsonOptions)).Content.ReadFromJsonAsync<TradeSessionDto>(BackendTestFixture.SystemTextJsonOptions);
            var t2 = await (await spenderClient.PostAsJsonAsync("/api/trades", new CreateTradeRequest { TargetPlayerId = receiver2.Player.Id }, BackendTestFixture.SystemTextJsonOptions)).Content.ReadFromJsonAsync<TradeSessionDto>(BackendTestFixture.SystemTextJsonOptions);

            (await spenderClient.PostAsJsonAsync($"/api/trades/{t1.Id}/offer", new TradeOfferRequest { GoldAmount = 200 }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();
            (await spenderClient.PostAsJsonAsync($"/api/trades/{t2.Id}/offer", new TradeOfferRequest { GoldAmount = 200 }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();

            await spenderClient.PostAsJsonAsync($"/api/trades/{t1.Id}/lock", new TradeLockRequest { Locked = true }, BackendTestFixture.SystemTextJsonOptions);
            await recv1Client.PostAsJsonAsync($"/api/trades/{t1.Id}/lock", new TradeLockRequest { Locked = true }, BackendTestFixture.SystemTextJsonOptions);
            await spenderClient.PostAsync($"/api/trades/{t1.Id}/confirm", null);

            await spenderClient.PostAsJsonAsync($"/api/trades/{t2.Id}/lock", new TradeLockRequest { Locked = true }, BackendTestFixture.SystemTextJsonOptions);
            await recv2Client.PostAsJsonAsync($"/api/trades/{t2.Id}/lock", new TradeLockRequest { Locked = true }, BackendTestFixture.SystemTextJsonOptions);
            await spenderClient.PostAsync($"/api/trades/{t2.Id}/confirm", null);

            // Concurrent confirm by recv1 and recv2 -> at most 1 succeeds (200), the other MUST fail (409)
            var results = await Task.WhenAll(
                recv1Client.PostAsync($"/api/trades/{t1.Id}/confirm", null),
                recv2Client.PostAsync($"/api/trades/{t2.Id}/confirm", null));

            Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.OK));
            Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.Conflict));

            var spenderProfile = await (await spenderClient.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            var r1Profile = await (await recv1Client.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            var r2Profile = await (await recv2Client.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);

            Assert.Equal(0, spenderProfile.Gold);
            Assert.Equal(600, spenderProfile.Gold + r1Profile.Gold + r2Profile.Gold);
        }

        [Fact]
        public async Task TradeConfirm_ConcurrentWithEscrowSpend_PreventsNegativeGoldAndDoubleSpend()
        {
            var spender = await _fixture.RegisterPlayerAsync("escrow_trader");
            var partner = await _fixture.RegisterPlayerAsync("trade_partner");

            using var spenderClient = _fixture.CreateAuthorizedClient(spender.Token);
            using var partnerClient = _fixture.CreateAuthorizedClient(partner.Token);

            // Gather mats for escrow
            await _fixture.GatherAsync(spenderClient, "ore_iron", 3, ProfessionType.Mining);
            await _fixture.GatherAsync(spenderClient, "ore_coal", 2, ProfessionType.Mining);
            await _fixture.GatherAsync(spenderClient, "crop_fiber", 1, ProfessionType.Farming);

            // Trade offers all 200 gold
            var trade = await (await spenderClient.PostAsJsonAsync("/api/trades", new CreateTradeRequest { TargetPlayerId = partner.Player.Id }, BackendTestFixture.SystemTextJsonOptions)).Content.ReadFromJsonAsync<TradeSessionDto>(BackendTestFixture.SystemTextJsonOptions);
            await spenderClient.PostAsJsonAsync($"/api/trades/{trade.Id}/offer", new TradeOfferRequest { GoldAmount = 200 }, BackendTestFixture.SystemTextJsonOptions);
            await spenderClient.PostAsJsonAsync($"/api/trades/{trade.Id}/lock", new TradeLockRequest { Locked = true }, BackendTestFixture.SystemTextJsonOptions);
            await partnerClient.PostAsJsonAsync($"/api/trades/{trade.Id}/lock", new TradeLockRequest { Locked = true }, BackendTestFixture.SystemTextJsonOptions);
            await spenderClient.PostAsync($"/api/trades/{trade.Id}/confirm", null);

            // Race partner's trade confirm against spender creating an escrow with 200 goldFee
            var confirmTask = partnerClient.PostAsync($"/api/trades/{trade.Id}/confirm", null);
            var escrowTask = spenderClient.PostAsJsonAsync("/api/escrow", new CreateEscrowRequest
            {
                RecipeId = "recipe_iron_blade",
                GoldFee = 200
            }, BackendTestFixture.SystemTextJsonOptions);

            var confirmResp = await confirmTask;
            var escrowResp = await escrowTask;

            bool confirmWon = confirmResp.StatusCode == HttpStatusCode.OK;
            bool escrowWon = escrowResp.StatusCode == HttpStatusCode.Created;

            Assert.True(confirmWon ^ escrowWon, $"Expected exactly one winner; confirm={confirmResp.StatusCode}, escrow={escrowResp.StatusCode}");

            var spenderProfile = await (await spenderClient.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            var partnerProfile = await (await partnerClient.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);

            Assert.True(spenderProfile.Gold >= 0);
            Assert.Equal(0, spenderProfile.Gold);
            if (confirmWon)
            {
                Assert.Equal(HttpStatusCode.Conflict, escrowResp.StatusCode);
                Assert.Equal(400, partnerProfile.Gold);
            }
            else
            {
                Assert.Equal(HttpStatusCode.Conflict, confirmResp.StatusCode);
                Assert.Equal(200, partnerProfile.Gold);
                var resetTrade = await (await partnerClient.GetAsync($"/api/trades/{trade.Id}")).Content.ReadFromJsonAsync<TradeSessionDto>(BackendTestFixture.SystemTextJsonOptions);
                Assert.Equal(TradeStatus.Pending, resetTrade.Status);
                Assert.False(resetTrade.PlayerA.Locked);
                Assert.False(resetTrade.PlayerB.Locked);
                Assert.False(resetTrade.PlayerA.Confirmed);
                Assert.False(resetTrade.PlayerB.Confirmed);
            }
        }
    }
}

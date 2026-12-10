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
    public class EscrowTests : IAsyncLifetime
    {
        private readonly BackendTestFixture _fixture;

        public EscrowTests(BackendTestFixture fixture)
        {
            _fixture = fixture;
        }

        public Task InitializeAsync() => _fixture.ResetStateAsync();
        public Task DisposeAsync() => Task.CompletedTask;

        [Fact]
        public async Task Escrow_CreateAcceptComplete_LocksMatsAndFee_ComputesQualityFromBlacksmithLevel_StampsCrafter_AndPaysFee()
        {
            var clientPlayer = await _fixture.RegisterPlayerAsync("client_joe", displayName: "ClientJoe");
            var smithPlayer = await _fixture.RegisterPlayerAsync("smith_anna", displayName: "MasterAnna");
            var outsider = await _fixture.RegisterPlayerAsync("outsider", displayName: "Outsider");

            using var clientHttp = _fixture.CreateAuthorizedClient(clientPlayer.Token);
            using var smithHttp = _fixture.CreateAuthorizedClient(smithPlayer.Token);
            using var outsiderHttp = _fixture.CreateAuthorizedClient(outsider.Token);

            // Invalid recipe (CookingAlchemy instead of Blacksmithing) -> 400
            var badRecipe = await clientHttp.PostAsJsonAsync("/api/escrow", new CreateEscrowRequest
            {
                RecipeId = "recipe_hearty_stew",
                GoldFee = 50
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.BadRequest, badRecipe.StatusCode);

            // Insufficient mats -> 409
            var missingMats = await clientHttp.PostAsJsonAsync("/api/escrow", new CreateEscrowRequest
            {
                RecipeId = "recipe_iron_blade",
                GoldFee = 50
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Conflict, missingMats.StatusCode);

            // Client gathers mats for recipe_iron_blade: ore_iron x3, ore_coal x2, crop_fiber x1
            await _fixture.GatherAsync(clientHttp, "ore_iron", 3, ProfessionType.Mining);
            await _fixture.GatherAsync(clientHttp, "ore_coal", 2, ProfessionType.Mining);
            await _fixture.GatherAsync(clientHttp, "crop_fiber", 1, ProfessionType.Farming);

            // Insufficient gold -> 409
            var tooExpensive = await clientHttp.PostAsJsonAsync("/api/escrow", new CreateEscrowRequest
            {
                RecipeId = "recipe_iron_blade",
                GoldFee = 201
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Conflict, tooExpensive.StatusCode);

            // Level up Smith's Blacksmithing to Level 3 (300 XP -> 20 * 15 XP via gather) => QualityTier.Fine (1.10x -> BaseAttack 25 * 1.10 = 28)
            await _fixture.GatherAsync(smithHttp, "ore_iron", 20, ProfessionType.Blacksmithing);

            // Create escrow with 120 goldFee
            var createResp = await clientHttp.PostAsJsonAsync("/api/escrow", new CreateEscrowRequest
            {
                RecipeId = "recipe_iron_blade",
                GoldFee = 120
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
            var contract = await createResp.Content.ReadFromJsonAsync<EscrowContractDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(EscrowStatus.Open, contract.Status);
            Assert.Equal(3, contract.LockedMaterials.Count);

            // Verify client's mats and gold were deducted immediately
            var clientAfterLock = await (await clientHttp.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(80, clientAfterLock.Gold);
            Assert.DoesNotContain(clientAfterLock.Inventory, i => i.ItemId == "ore_iron");
            Assert.DoesNotContain(clientAfterLock.Inventory, i => i.ItemId == "ore_coal");
            Assert.DoesNotContain(clientAfterLock.Inventory, i => i.ItemId == "crop_fiber");

            // Client cannot accept own contract -> 400
            var selfAccept = await clientHttp.PostAsync($"/api/escrow/{contract.Id}/accept", null);
            Assert.Equal(HttpStatusCode.BadRequest, selfAccept.StatusCode);

            // Complete before accept -> 403/409 (not assigned blacksmith)
            var earlyComplete = await smithHttp.PostAsync($"/api/escrow/{contract.Id}/complete", null);
            Assert.Equal(HttpStatusCode.Forbidden, earlyComplete.StatusCode);

            // List shows Open contract
            var list = await (await smithHttp.GetAsync("/api/escrow")).Content.ReadFromJsonAsync<List<EscrowContractDto>>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Single(list);

            // Smith accepts -> InProgress
            var acceptResp = await smithHttp.PostAsync($"/api/escrow/{contract.Id}/accept", null);
            Assert.Equal(HttpStatusCode.OK, acceptResp.StatusCode);
            var accepted = await acceptResp.Content.ReadFromJsonAsync<EscrowContractDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(EscrowStatus.InProgress, accepted.Status);
            Assert.Equal(smithPlayer.Player.Id, accepted.BlacksmithPlayerId);

            // Non-blacksmith (client or outsider) cannot complete -> 403 Forbidden
            Assert.Equal(HttpStatusCode.Forbidden, (await clientHttp.PostAsync($"/api/escrow/{contract.Id}/complete", null)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await outsiderHttp.PostAsync($"/api/escrow/{contract.Id}/complete", null)).StatusCode);

            // Smith completes -> creates Fine Iron Blade owned by Client, stamped with Smith's ID & name, pays 120 gold + 40 XP to Smith
            var completeResp = await smithHttp.PostAsync($"/api/escrow/{contract.Id}/complete", null);
            Assert.Equal(HttpStatusCode.OK, completeResp.StatusCode);
            var completed = await completeResp.Content.ReadFromJsonAsync<EscrowContractDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(EscrowStatus.Completed, completed.Status);
            Assert.NotNull(completed.ResultEquipment);
            Assert.Equal("equip_iron_blade", completed.ResultEquipment.ItemId);
            Assert.Equal(QualityTier.Fine, completed.ResultEquipment.QualityTier);
            Assert.Equal((int)Math.Round(25 * 1.10f), completed.ResultEquipment.AttackBonus);
            Assert.Equal((int)Math.Round(100 * 1.10f), completed.ResultEquipment.MaxDurability);
            Assert.Equal(smithPlayer.Player.Id, completed.ResultEquipment.CrafterPlayerId);
            Assert.Equal("MasterAnna", completed.ResultEquipment.CrafterName);
            Assert.Equal(DateTimeKind.Utc, completed.ResultEquipment.CraftedAtUtc.Kind);

            var clientAfterComplete = await (await clientHttp.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Single(clientAfterComplete.Equipment);
            Assert.Equal(completed.ResultEquipmentInstanceId, clientAfterComplete.Equipment[0].Id);

            var smithAfterComplete = await (await smithHttp.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(320, smithAfterComplete.Gold);
            Assert.Equal(340, smithAfterComplete.Professions.Single(p => p.Profession == ProfessionType.Blacksmithing).Xp);
        }

        [Fact]
        public async Task Escrow_ConcurrentAcceptByTwoBlacksmiths_AllowsOnlyOne()
        {
            var client = await _fixture.RegisterPlayerAsync("escrow_client");
            var smith1 = await _fixture.RegisterPlayerAsync("smith_1");
            var smith2 = await _fixture.RegisterPlayerAsync("smith_2");

            using var clientHttp = _fixture.CreateAuthorizedClient(client.Token);
            using var s1Http = _fixture.CreateAuthorizedClient(smith1.Token);
            using var s2Http = _fixture.CreateAuthorizedClient(smith2.Token);

            await _fixture.GatherAsync(clientHttp, "ore_iron", 3, ProfessionType.Mining);
            await _fixture.GatherAsync(clientHttp, "ore_coal", 2, ProfessionType.Mining);
            await _fixture.GatherAsync(clientHttp, "crop_fiber", 1, ProfessionType.Farming);

            var contract = await (await clientHttp.PostAsJsonAsync("/api/escrow", new CreateEscrowRequest
            {
                RecipeId = "recipe_iron_blade",
                GoldFee = 50
            }, BackendTestFixture.SystemTextJsonOptions)).Content.ReadFromJsonAsync<EscrowContractDto>(BackendTestFixture.SystemTextJsonOptions);

            var responses = await Task.WhenAll(
                s1Http.PostAsync($"/api/escrow/{contract.Id}/accept", null),
                s2Http.PostAsync($"/api/escrow/{contract.Id}/accept", null));

            Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
            Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        }

        [Fact]
        public async Task Escrow_CancelRefundsMatsAndGold_AndConcurrentCompleteVsCancelAllowsOnlyOneWinner()
        {
            var client = await _fixture.RegisterPlayerAsync("cancel_client");
            var smith = await _fixture.RegisterPlayerAsync("cancel_smith");
            var outsider = await _fixture.RegisterPlayerAsync("cancel_outsider");

            using var clientHttp = _fixture.CreateAuthorizedClient(client.Token);
            using var smithHttp = _fixture.CreateAuthorizedClient(smith.Token);
            using var outsiderHttp = _fixture.CreateAuthorizedClient(outsider.Token);

            // Part 1: Create -> Cancel while Open -> clean refund
            await _fixture.GatherAsync(clientHttp, "ore_iron", 3, ProfessionType.Mining);
            await _fixture.GatherAsync(clientHttp, "ore_coal", 2, ProfessionType.Mining);
            await _fixture.GatherAsync(clientHttp, "crop_fiber", 1, ProfessionType.Farming);

            var c1 = await (await clientHttp.PostAsJsonAsync("/api/escrow", new CreateEscrowRequest
            {
                RecipeId = "recipe_iron_blade",
                GoldFee = 75
            }, BackendTestFixture.SystemTextJsonOptions)).Content.ReadFromJsonAsync<EscrowContractDto>(BackendTestFixture.SystemTextJsonOptions);

            // Non-participant cancel -> 403
            Assert.Equal(HttpStatusCode.Forbidden, (await outsiderHttp.PostAsync($"/api/escrow/{c1.Id}/cancel", null)).StatusCode);

            // Client cancels c1
            var cancel1 = await clientHttp.PostAsync($"/api/escrow/{c1.Id}/cancel", null);
            Assert.Equal(HttpStatusCode.OK, cancel1.StatusCode);
            var cancelledDto = await cancel1.Content.ReadFromJsonAsync<EscrowContractDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(EscrowStatus.Cancelled, cancelledDto.Status);

            // Double cancel -> 409
            Assert.Equal(HttpStatusCode.Conflict, (await clientHttp.PostAsync($"/api/escrow/{c1.Id}/cancel", null)).StatusCode);

            var clientRefunded = await (await clientHttp.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(200, clientRefunded.Gold);
            Assert.Equal(3, clientRefunded.Inventory.Single(i => i.ItemId == "ore_iron").Quantity);
            Assert.Equal(2, clientRefunded.Inventory.Single(i => i.ItemId == "ore_coal").Quantity);
            Assert.Equal(1, clientRefunded.Inventory.Single(i => i.ItemId == "crop_fiber").Quantity);

            // Part 2: Create -> Accept -> Race Complete (Smith) vs Cancel (Client)
            var c2 = await (await clientHttp.PostAsJsonAsync("/api/escrow", new CreateEscrowRequest
            {
                RecipeId = "recipe_iron_blade",
                GoldFee = 80
            }, BackendTestFixture.SystemTextJsonOptions)).Content.ReadFromJsonAsync<EscrowContractDto>(BackendTestFixture.SystemTextJsonOptions);
            (await smithHttp.PostAsync($"/api/escrow/{c2.Id}/accept", null)).EnsureSuccessStatusCode();

            var completeTask = smithHttp.PostAsync($"/api/escrow/{c2.Id}/complete", null);
            var cancelTask = clientHttp.PostAsync($"/api/escrow/{c2.Id}/cancel", null);

            var completeResp = await completeTask;
            var cancelResp = await cancelTask;

            bool completeWon = completeResp.StatusCode == HttpStatusCode.OK;
            bool cancelWon = cancelResp.StatusCode == HttpStatusCode.OK;

            Assert.True(completeWon ^ cancelWon, $"Expected exactly one winner; complete={completeResp.StatusCode}, cancel={cancelResp.StatusCode}");

            var finalClient = await (await clientHttp.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            var finalSmith = await (await smithHttp.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);

            if (completeWon)
            {
                Assert.Equal(HttpStatusCode.Conflict, cancelResp.StatusCode);
                Assert.Equal(120, finalClient.Gold);
                Assert.Equal(280, finalSmith.Gold);
                Assert.Single(finalClient.Equipment);
                Assert.DoesNotContain(finalClient.Inventory, i => i.ItemId == "ore_iron");
            }
            else
            {
                Assert.Equal(HttpStatusCode.Conflict, completeResp.StatusCode);
                Assert.Equal(200, finalClient.Gold);
                Assert.Equal(200, finalSmith.Gold);
                Assert.Empty(finalClient.Equipment);
                Assert.Equal(3, finalClient.Inventory.Single(i => i.ItemId == "ore_iron").Quantity);
            }
        }
    }
}

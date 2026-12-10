using System;
using System.Net.Http.Json;
using System.Threading.Tasks;
using AF.Backend.Tests.Infrastructure;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using Microsoft.AspNetCore.SignalR.Client;
using Xunit;

namespace AF.Backend.Tests
{
    [Collection("BackendIntegration")]
    public class SignalRTests : IAsyncLifetime
    {
        private readonly BackendTestFixture _fixture;

        public SignalRTests(BackendTestFixture fixture)
        {
            _fixture = fixture;
        }

        public Task InitializeAsync() => _fixture.ResetStateAsync();
        public Task DisposeAsync() => Task.CompletedTask;

        [Fact]
        public async Task GameHub_Receives_LobbyUpdated_TradeUpdated_EscrowUpdated_And_HomesteadEvent()
        {
            var p1 = await _fixture.RegisterPlayerAsync("hub_p1", displayName: "HubOne");
            var p2 = await _fixture.RegisterPlayerAsync("hub_p2", displayName: "HubTwo");

            using var c1 = _fixture.CreateAuthorizedClient(p1.Token);
            using var c2 = _fixture.CreateAuthorizedClient(p2.Token);

            var lobbyTcs = new TaskCompletionSource<LobbyDto>(TaskCreationOptions.RunContinuationsAsynchronously);
            var tradeTcs = new TaskCompletionSource<TradeSessionDto>(TaskCreationOptions.RunContinuationsAsynchronously);
            var escrowTcs = new TaskCompletionSource<EscrowContractDto>(TaskCreationOptions.RunContinuationsAsynchronously);
            var homesteadTcs = new TaskCompletionSource<HomesteadNotificationDto>(TaskCreationOptions.RunContinuationsAsynchronously);

            await using var hub1 = _fixture.CreateSignalRConnection(p1.Token);
            hub1.On<LobbyDto>("LobbyUpdated", dto => lobbyTcs.TrySetResult(dto));
            hub1.On<TradeSessionDto>("TradeUpdated", dto => tradeTcs.TrySetResult(dto));
            hub1.On<EscrowContractDto>("EscrowUpdated", dto => escrowTcs.TrySetResult(dto));
            hub1.On<HomesteadNotificationDto>("HomesteadEvent", dto => homesteadTcs.TrySetResult(dto));

            await hub1.StartAsync();
            Assert.Equal(HubConnectionState.Connected, hub1.State);

            // 1. LobbyUpdated
            var lobby = await (await c1.PostAsJsonAsync("/api/lobbies", new CreateLobbyRequest
            {
                Name = "SignalR Lobby",
                MaxPlayers = 4
            }, BackendTestFixture.SystemTextJsonOptions)).Content.ReadFromJsonAsync<LobbyDto>(BackendTestFixture.SystemTextJsonOptions);

            await hub1.InvokeAsync("JoinLobbyGroup", lobby.Id.ToString());
            (await c2.PostAsync($"/api/lobbies/{lobby.Id}/join", null)).EnsureSuccessStatusCode();

            var lobbyEvt = await lobbyTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(lobby.Id, lobbyEvt.Id);
            Assert.Equal(2, lobbyEvt.Members.Count);

            // 2. TradeUpdated
            var tradeResp = await c1.PostAsJsonAsync("/api/trades", new CreateTradeRequest { TargetPlayerId = p2.Player.Id }, BackendTestFixture.SystemTextJsonOptions);
            tradeResp.EnsureSuccessStatusCode();
            var tradeEvt = await tradeTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(TradeStatus.Pending, tradeEvt.Status);
            Assert.Equal(p1.Player.Id, tradeEvt.PlayerA.PlayerId);
            Assert.Equal(p2.Player.Id, tradeEvt.PlayerB.PlayerId);

            // 3. EscrowUpdated
            await _fixture.GatherAsync(c1, "ore_iron", 3, ProfessionType.Mining);
            await _fixture.GatherAsync(c1, "ore_coal", 2, ProfessionType.Mining);
            await _fixture.GatherAsync(c1, "crop_fiber", 1, ProfessionType.Farming);

            var escrowResp = await c1.PostAsJsonAsync("/api/escrow", new CreateEscrowRequest
            {
                RecipeId = "recipe_iron_blade",
                GoldFee = 25
            }, BackendTestFixture.SystemTextJsonOptions);
            escrowResp.EnsureSuccessStatusCode();
            var escrowEvt = await escrowTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(EscrowStatus.Open, escrowEvt.Status);
            Assert.Equal("recipe_iron_blade", escrowEvt.RecipeId);

            // 4. HomesteadEvent (p1 plants on plot 0, p2 calls help-water)
            (await c1.PostAsJsonAsync("/api/homestead/me/plant", new PlantCropRequest
            {
                PlotIndex = 0,
                SeedItemId = "seed_wheat"
            }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();

            (await c2.PostAsJsonAsync($"/api/homestead/{p1.Player.Id}/help-water", new PlotActionRequest
            {
                PlotIndex = 0
            }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();

            var hsEvt = await homesteadTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(p1.Player.Id, hsEvt.OwnerPlayerId);
            Assert.Equal(p2.Player.Id, hsEvt.ActorPlayerId);
            Assert.Equal("HelpWater", hsEvt.Action);
            Assert.Equal(0, hsEvt.PlotIndex);
        }
    }
}

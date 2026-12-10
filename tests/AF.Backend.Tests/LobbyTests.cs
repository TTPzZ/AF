using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using AF.Backend.Tests.Infrastructure;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using Xunit;

namespace AF.Backend.Tests
{
    [Collection("BackendIntegration")]
    public class LobbyTests : IAsyncLifetime
    {
        private readonly BackendTestFixture _fixture;

        public LobbyTests(BackendTestFixture fixture)
        {
            _fixture = fixture;
        }

        public Task InitializeAsync() => _fixture.ResetStateAsync();
        public Task DisposeAsync() => Task.CompletedTask;

        [Fact]
        public async Task CreateLobby_ValidatesMaxPlayersRange_AndListReturnsActiveLobbies()
        {
            var host = await _fixture.RegisterPlayerAsync("host");
            using var hostClient = _fixture.CreateAuthorizedClient(host.Token);

            var tooMany = await hostClient.PostAsJsonAsync("/api/lobbies", new CreateLobbyRequest
            {
                Name = "Too Big",
                MaxPlayers = 5
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.BadRequest, tooMany.StatusCode);

            var tooFew = await hostClient.PostAsJsonAsync("/api/lobbies", new CreateLobbyRequest
            {
                Name = "Zero",
                MaxPlayers = 0
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.BadRequest, tooFew.StatusCode);

            var createResp = await hostClient.PostAsJsonAsync("/api/lobbies", new CreateLobbyRequest
            {
                Name = "Coop Boss Run",
                MaxPlayers = 4,
                HostAddress = "127.0.0.1",
                Port = 7777
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
            var lobby = await createResp.Content.ReadFromJsonAsync<LobbyDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.NotNull(lobby);
            Assert.Equal(4, lobby.MaxPlayers);
            Assert.Single(lobby.Members);
            Assert.Equal(host.Player.Id, lobby.HostPlayerId);

            var listResp = await hostClient.GetAsync("/api/lobbies");
            Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
            var list = await listResp.Content.ReadFromJsonAsync<List<LobbyDto>>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Single(list);
            Assert.Equal(lobby.Id, list[0].Id);
        }

        [Fact]
        public async Task JoinAndLeaveLobby_EnforcesMaxFourAndFreesSlotOnLeave()
        {
            var players = new List<AuthResponseDto>();
            for (int i = 0; i < 5; i++)
            {
                players.Add(await _fixture.RegisterPlayerAsync($"lobby_p{i}"));
            }

            using var hostClient = _fixture.CreateAuthorizedClient(players[0].Token);
            var createResp = await hostClient.PostAsJsonAsync("/api/lobbies", new CreateLobbyRequest
            {
                Name = "Quad Party",
                MaxPlayers = 4
            }, BackendTestFixture.SystemTextJsonOptions);
            createResp.EnsureSuccessStatusCode();
            var lobby = await createResp.Content.ReadFromJsonAsync<LobbyDto>(BackendTestFixture.SystemTextJsonOptions);

            // Players 1, 2, 3 join -> total 4
            for (int i = 1; i <= 3; i++)
            {
                using var c = _fixture.CreateAuthorizedClient(players[i].Token);
                var joinResp = await c.PostAsync($"/api/lobbies/{lobby.Id}/join", null);
                Assert.Equal(HttpStatusCode.OK, joinResp.StatusCode);
                var updated = await joinResp.Content.ReadFromJsonAsync<LobbyDto>(BackendTestFixture.SystemTextJsonOptions);
                Assert.Equal(i + 1, updated.Members.Count);
            }

            // 5th player rejected with 409 Conflict
            using var p5Client = _fixture.CreateAuthorizedClient(players[4].Token);
            var fullResp = await p5Client.PostAsync($"/api/lobbies/{lobby.Id}/join", null);
            Assert.Equal(HttpStatusCode.Conflict, fullResp.StatusCode);

            // Player 1 leaves -> frees slot, 5th player can now join
            using var p1Client = _fixture.CreateAuthorizedClient(players[1].Token);
            var leaveResp = await p1Client.PostAsync($"/api/lobbies/{lobby.Id}/leave", null);
            Assert.Equal(HttpStatusCode.OK, leaveResp.StatusCode);
            var afterLeave = await leaveResp.Content.ReadFromJsonAsync<LobbyDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(3, afterLeave.Members.Count);

            var joinAfterLeave = await p5Client.PostAsync($"/api/lobbies/{lobby.Id}/join", null);
            Assert.Equal(HttpStatusCode.OK, joinAfterLeave.StatusCode);
            var finalLobby = await joinAfterLeave.Content.ReadFromJsonAsync<LobbyDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(4, finalLobby.Members.Count);
            Assert.Contains(finalLobby.Members, m => m.PlayerId == players[4].Player.Id);
        }

        [Fact]
        public async Task ConcurrentJoinLobby_SixPlayersCompetingForMaxFour_AllowsFourAndRejectsTwo()
        {
            // Host creates max-4 lobby (1/4 occupied), then host + 5 other players (6 concurrent calls)
            // OR 6 distinct non-host players: here host + 5 newcomers = 6 concurrent Join calls -> 4 OK, 2 Conflict!
            var players = new List<AuthResponseDto>();
            for (int i = 0; i < 6; i++)
            {
                players.Add(await _fixture.RegisterPlayerAsync($"conc_p{i}"));
            }

            using var hostClient = _fixture.CreateAuthorizedClient(players[0].Token);
            var createResp = await hostClient.PostAsJsonAsync("/api/lobbies", new CreateLobbyRequest
            {
                Name = "Concurrent Arena",
                MaxPlayers = 4
            }, BackendTestFixture.SystemTextJsonOptions);
            createResp.EnsureSuccessStatusCode();
            var lobby = await createResp.Content.ReadFromJsonAsync<LobbyDto>(BackendTestFixture.SystemTextJsonOptions);

            var clients = players.Select(p => _fixture.CreateAuthorizedClient(p.Token)).ToList();
            try
            {
                var tasks = clients.Select(c => c.PostAsync($"/api/lobbies/{lobby.Id}/join", null)).ToArray();
                var responses = await Task.WhenAll(tasks);

                int okCount = responses.Count(r => r.StatusCode == HttpStatusCode.OK);
                int conflictCount = responses.Count(r => r.StatusCode == HttpStatusCode.Conflict);

                Assert.Equal(4, okCount);
                Assert.Equal(2, conflictCount);

                var listResp = await hostClient.GetAsync("/api/lobbies");
                var lobbies = await listResp.Content.ReadFromJsonAsync<List<LobbyDto>>(BackendTestFixture.SystemTextJsonOptions);
                var current = lobbies.Single(l => l.Id == lobby.Id);
                Assert.Equal(4, current.Members.Count);
                Assert.Equal(LobbyStatus.Waiting, current.Status);
            }
            finally
            {
                foreach (var c in clients) c.Dispose();
            }
        }
    }
}

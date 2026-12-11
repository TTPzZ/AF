using System;
using System.Collections.Generic;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using AF.Backend.Tests.Infrastructure;
using AF.Shared.Dtos;
using AF.Shared.Math;
using Xunit;

namespace AF.Backend.Tests
{
    [Collection("BackendIntegration")]
    public class Milestone10MultiplayerTests : IAsyncLifetime
    {
        private readonly BackendTestFixture _fixture;
        private static readonly JsonSerializerOptions JsonOptions = BackendTestFixture.SystemTextJsonOptions;

        public Milestone10MultiplayerTests(BackendTestFixture fixture)
        {
            _fixture = fixture;
        }

        public Task InitializeAsync() => _fixture.ResetStateAsync();
        public Task DisposeAsync() => Task.CompletedTask;

        [Fact]
        public void ComputeCoopBossMaxHp_ScalesCorrectlyFor1To4Players()
        {
            Assert.Equal(950f, CombatMath.ComputeCoopBossMaxHp(950f, 1), 0.1f);
            Assert.Equal(950f * 1.55f, CombatMath.ComputeCoopBossMaxHp(950f, 2), 0.1f);
            Assert.Equal(950f * 2.10f, CombatMath.ComputeCoopBossMaxHp(950f, 3), 0.1f);
            Assert.Equal(950f * 2.65f, CombatMath.ComputeCoopBossMaxHp(950f, 4), 0.1f);
            Assert.Equal(950f * 2.65f, CombatMath.ComputeCoopBossMaxHp(950f, 99), 0.1f);
        }

        [Fact]
        public async Task OnlinePlayers_And_LanLobbyHostAddress_WorkEndToEnd()
        {
            using var client1 = _fixture.CreateClient();
            using var client2 = _fixture.CreateClient();

            string u1 = "p1_" + Guid.NewGuid().ToString("N")[..8];
            string u2 = "p2_" + Guid.NewGuid().ToString("N")[..8];

            var reg1 = await client1.PostAsJsonAsync("/api/auth/register", new AuthRegisterRequest
            {
                Username = u1,
                Password = "Password123!",
                DisplayName = "Player One"
            }, JsonOptions);
            reg1.EnsureSuccessStatusCode();
            var auth1 = await reg1.Content.ReadFromJsonAsync<AuthResponseDto>(JsonOptions);
            client1.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth1.Token);

            var reg2 = await client2.PostAsJsonAsync("/api/auth/register", new AuthRegisterRequest
            {
                Username = u2,
                Password = "Password123!",
                DisplayName = "Player Two"
            }, JsonOptions);
            reg2.EnsureSuccessStatusCode();
            var auth2 = await reg2.Content.ReadFromJsonAsync<AuthResponseDto>(JsonOptions);
            client2.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth2.Token);

            var createLobbyRes = await client1.PostAsJsonAsync("/api/lobbies", new CreateLobbyRequest
            {
                Name = "LAN Duo Boss",
                HostAddress = "192.168.1.55",
                Port = 7777,
                MaxPlayers = 4
            }, JsonOptions);
            createLobbyRes.EnsureSuccessStatusCode();
            var lobby = await createLobbyRes.Content.ReadFromJsonAsync<LobbyDto>(JsonOptions);
            Assert.Equal("192.168.1.55", lobby.HostAddress);

            var onlineRes = await client2.GetAsync("/api/players/online");
            onlineRes.EnsureSuccessStatusCode();
            var online = await onlineRes.Content.ReadFromJsonAsync<List<OnlinePlayerDto>>(JsonOptions);

            Assert.Contains(online, p => p.PlayerId == auth1.Player.Id && p.IsOnline && p.ActiveLobbyName == "LAN Duo Boss");
            Assert.Contains(online, p => p.PlayerId == auth2.Player.Id && p.IsOnline);

            var joinRes = await client2.PostAsJsonAsync($"/api/lobbies/{lobby.Id}/join", new { }, JsonOptions);
            joinRes.EnsureSuccessStatusCode();
            var joinedLobby = await joinRes.Content.ReadFromJsonAsync<LobbyDto>(JsonOptions);
            Assert.Equal("192.168.1.55", joinedLobby.HostAddress);
            Assert.Equal(2, joinedLobby.Members.Count);
        }
    }
}

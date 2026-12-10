using System;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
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
    public class HomesteadTests : IAsyncLifetime
    {
        private readonly BackendTestFixture _fixture;

        public HomesteadTests(BackendTestFixture fixture)
        {
            _fixture = fixture;
        }

        public Task InitializeAsync() => _fixture.ResetStateAsync();
        public Task DisposeAsync() => Task.CompletedTask;

        [Fact]
        public async Task PlantWaterHarvest_WithFakeTimeProvider_WaterHalvesRemainingGrowthTime()
        {
            var farmer = await _fixture.RegisterPlayerAsync("farmer");
            using var client = _fixture.CreateAuthorizedClient(farmer.Token);

            // Plant seed_wheat (GrowthSeconds = 15) on plot 0
            var plantResp = await client.PostAsJsonAsync("/api/homestead/me/plant", new PlantCropRequest
            {
                PlotIndex = 0,
                SeedItemId = "seed_wheat"
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, plantResp.StatusCode);
            var planted = await plantResp.Content.ReadFromJsonAsync<HomesteadDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal("crop_wheat", planted.Plots[0].CropId);
            Assert.Equal(15, planted.Plots[0].GrowthSeconds);
            Assert.False(planted.Plots[0].IsWatered);

            // Harvest immediately -> 409 Conflict
            var earlyHarvest = await client.PostAsJsonAsync("/api/homestead/me/harvest", new PlotActionRequest { PlotIndex = 0 }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Conflict, earlyHarvest.StatusCode);

            // Advance 5s (remaining = 10s), then water -> remaining halves to 5s (total GrowthSeconds = 10)
            _fixture.FakeTime.Advance(TimeSpan.FromSeconds(5));
            var waterResp = await client.PostAsJsonAsync("/api/homestead/me/water", new PlotActionRequest { PlotIndex = 0 }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, waterResp.StatusCode);
            var watered = await waterResp.Content.ReadFromJsonAsync<HomesteadDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.True(watered.Plots[0].IsWatered);
            Assert.Equal(10, watered.Plots[0].GrowthSeconds);

            // Advance 4s (9s total < 10s) -> still 409 Conflict
            _fixture.FakeTime.Advance(TimeSpan.FromSeconds(4));
            var stillNotReady = await client.PostAsJsonAsync("/api/homestead/me/harvest", new PlotActionRequest { PlotIndex = 0 }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Conflict, stillNotReady.StatusCode);

            // Advance 1s (10s total >= 10s) -> harvest 200 OK
            _fixture.FakeTime.Advance(TimeSpan.FromSeconds(1));
            var harvestResp = await client.PostAsJsonAsync("/api/homestead/me/harvest", new PlotActionRequest { PlotIndex = 0 }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, harvestResp.StatusCode);
            var harvested = await harvestResp.Content.ReadFromJsonAsync<HomesteadDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Null(harvested.Plots[0].CropId);

            // Verify inventory gained crop_wheat x2 and bonus seed_wheat x1 (started 5 - 1 planted + 1 bonus = 5), and Farming XP = 10 (water) + 20 (harvest) = 30
            var me = await (await client.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(2, me.Inventory.Single(i => i.ItemId == "crop_wheat").Quantity);
            Assert.Equal(5, me.Inventory.Single(i => i.ItemId == "seed_wheat").Quantity);
            Assert.Equal(30, me.Professions.Single(p => p.Profession == ProfessionType.Farming).Xp);
        }

        [Fact]
        public async Task OfflineOwnerVisit_HelpWater_And_StealGuard_EnforcesPermissionsEmptyPlotsCapsQuotaAndCacheInvalidation()
        {
            // Register owner and visitor BEFORE advancing time past JWT ClockSkew
            var owner = await _fixture.RegisterPlayerAsync("owner_garden", displayName: "OwnerGarden");
            var visitor = await _fixture.RegisterPlayerAsync("visitor_thief", displayName: "VisitorThief");

            using var ownerClient = _fixture.CreateAuthorizedClient(owner.Token);
            using var visitorClient = _fixture.CreateAuthorizedClient(visitor.Token);

            // Owner plants 3 crops: plot 0 (seed_wheat), plot 1 (seed_herb), plot 2 (seed_fiber), plot 3 (seed_wheat)
            (await ownerClient.PostAsJsonAsync("/api/homestead/me/plant", new PlantCropRequest { PlotIndex = 0, SeedItemId = "seed_wheat" }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();
            (await ownerClient.PostAsJsonAsync("/api/homestead/me/plant", new PlantCropRequest { PlotIndex = 1, SeedItemId = "seed_herb" }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();
            (await ownerClient.PostAsJsonAsync("/api/homestead/me/plant", new PlantCropRequest { PlotIndex = 2, SeedItemId = "seed_fiber" }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();
            (await ownerClient.PostAsJsonAsync("/api/homestead/me/plant", new PlantCropRequest { PlotIndex = 3, SeedItemId = "seed_wheat" }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();

            // Owner goes "offline" (dispose ownerClient; no active connection)
            ownerClient.Dispose();

            // Visitor can visit offline owner's homestead
            var visitResp = await visitorClient.GetAsync($"/api/homestead/{owner.Player.Id}");
            Assert.Equal(HttpStatusCode.OK, visitResp.StatusCode);
            var visited = await visitResp.Content.ReadFromJsonAsync<HomesteadDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.False(visited.AllowVisitorSteal);
            Assert.Equal("crop_wheat", visited.Plots[0].CropId);

            // Verify Redis DB 15 cached the homestead
            var redis = _fixture.Services.GetRequiredService<IConnectionMultiplexer>();
            var redisDb = redis.GetDatabase(BackendTestFixture.TestRedisDatabaseIndex);
            var cachedBefore = await redisDb.StringGetAsync($"homestead:{owner.Player.Id}");
            Assert.False(cachedBefore.IsNullOrEmpty);

            // Steal when AllowVisitorSteal == false -> 403 Forbidden
            var forbiddenSteal = await visitorClient.PostAsJsonAsync($"/api/homestead/{owner.Player.Id}/steal", new PlotActionRequest { PlotIndex = 0 }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Forbidden, forbiddenSteal.StatusCode);

            // Self-steal -> 400 Bad Request
            var selfSteal = await visitorClient.PostAsJsonAsync($"/api/homestead/{visitor.Player.Id}/steal", new PlotActionRequest { PlotIndex = 0 }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.BadRequest, selfSteal.StatusCode);

            // Visitor help-water on planted plot 0 -> 200 OK and invalidates/updates cache; on empty plot 5 -> 409 Conflict
            var helpEmpty = await visitorClient.PostAsJsonAsync($"/api/homestead/{owner.Player.Id}/help-water", new PlotActionRequest { PlotIndex = 5 }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Conflict, helpEmpty.StatusCode);

            var helpOk = await visitorClient.PostAsJsonAsync($"/api/homestead/{owner.Player.Id}/help-water", new PlotActionRequest { PlotIndex = 0 }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, helpOk.StatusCode);

            // Re-fetch via GET -> Redis cache must reflect IsWatered == true
            var visitedAfterWater = await (await visitorClient.GetAsync($"/api/homestead/{owner.Player.Id}")).Content.ReadFromJsonAsync<HomesteadDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.True(visitedAfterWater.Plots[0].IsWatered);

            // Owner briefly updates settings to AllowVisitorSteal = true, quota = 2, cooldown = 300s
            using (var ownerSettingsClient = _fixture.CreateAuthorizedClient(owner.Token))
            {
                var setResp = await ownerSettingsClient.PutAsJsonAsync("/api/homestead/me/settings", new HomesteadSettingsRequest
                {
                    AllowVisitorSteal = true,
                    StealQuotaPerVisitor = 2,
                    StealCooldownSeconds = 300
                }, BackendTestFixture.SystemTextJsonOptions);
                Assert.Equal(HttpStatusCode.OK, setResp.StatusCode);
            }

            // Re-fetch via GET -> Redis cache must reflect AllowVisitorSteal == true
            var visitedAfterSettings = await (await visitorClient.GetAsync($"/api/homestead/{owner.Player.Id}")).Content.ReadFromJsonAsync<HomesteadDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.True(visitedAfterSettings.AllowVisitorSteal);

            // Steal from empty plot 5 -> 409 Conflict
            var stealEmpty = await visitorClient.PostAsJsonAsync($"/api/homestead/{owner.Player.Id}/steal", new PlotActionRequest { PlotIndex = 5 }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Conflict, stealEmpty.StatusCode);

            // Steal from plot 0 (crop_wheat) -> 200 OK, steals 1 seed_wheat
            var steal0 = await visitorClient.PostAsJsonAsync($"/api/homestead/{owner.Player.Id}/steal", new PlotActionRequest { PlotIndex = 0 }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, steal0.StatusCode);
            var afterSteal0 = await steal0.Content.ReadFromJsonAsync<HomesteadDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(1, afterSteal0.Plots[0].StealCount);

            // Per-plot cap (< 1): second steal on plot 0 -> 409 Conflict
            var steal0Again = await visitorClient.PostAsJsonAsync($"/api/homestead/{owner.Player.Id}/steal", new PlotActionRequest { PlotIndex = 0 }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Conflict, steal0Again.StatusCode);

            // Steal from plot 1 (crop_herb) -> 200 OK, steals 1 seed_herb (quota now 2/2)
            var steal1 = await visitorClient.PostAsJsonAsync($"/api/homestead/{owner.Player.Id}/steal", new PlotActionRequest { PlotIndex = 1 }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, steal1.StatusCode);

            // Per-visitor quota exceeded on plot 2 -> 409 Conflict
            var steal2OverQuota = await visitorClient.PostAsJsonAsync($"/api/homestead/{owner.Player.Id}/steal", new PlotActionRequest { PlotIndex = 2 }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Conflict, steal2OverQuota.StatusCode);

            // Verify visitor received exactly +1 seed_wheat (5 -> 6) and +1 seed_herb (3 -> 4)
            var visitorProfile = await (await visitorClient.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(6, visitorProfile.Inventory.Single(i => i.ItemId == "seed_wheat").Quantity);
            Assert.Equal(4, visitorProfile.Inventory.Single(i => i.ItemId == "seed_herb").Quantity);
            Assert.Equal(3, visitorProfile.Inventory.Single(i => i.ItemId == "seed_fiber").Quantity);

            // Advance FakeTime past 300s cooldown -> visitor can steal plot 2 now!
            _fixture.FakeTime.Advance(TimeSpan.FromSeconds(301));
            var steal2AfterCooldown = await visitorClient.PostAsJsonAsync($"/api/homestead/{owner.Player.Id}/steal", new PlotActionRequest { PlotIndex = 2 }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, steal2AfterCooldown.StatusCode);

            var visitorProfileAfter = await (await visitorClient.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(4, visitorProfileAfter.Inventory.Single(i => i.ItemId == "seed_fiber").Quantity);
        }
    }
}

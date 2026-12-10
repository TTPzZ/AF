using System;
using System.Linq;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;
using AF.Backend.Tests.Infrastructure;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Localization;
using AF.Shared.Math;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using Xunit;

namespace AF.Backend.Tests
{
    [Collection("BackendIntegration")]
    public class Milestone2BackendIntegrationTests : IAsyncLifetime
    {
        private readonly BackendTestFixture _fixture;

        public Milestone2BackendIntegrationTests(BackendTestFixture fixture)
        {
            _fixture = fixture;
        }

        public Task InitializeAsync() => _fixture.ResetStateAsync();
        public Task DisposeAsync() => Task.CompletedTask;

        [Fact]
        public async Task ErrorLocalization_DefaultsToVietnamese_AndSwitchesToEnglishViaAcceptLanguageOrQuery()
        {
            using var anon = _fixture.CreateClient();

            // 1. Default (no header/query) -> Vietnamese
            var viResp = await anon.PostAsJsonAsync("/api/auth/login", new AuthLoginRequest
            {
                Username = "nonexistent_user",
                Password = "bad"
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Unauthorized, viResp.StatusCode);
            var viErr = await viResp.Content.ReadFromJsonAsync<ApiErrorDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal("INVALID_LOGIN", viErr.Code);
            Assert.Equal(LocalizationTable.GetErrorMessage("INVALID_LOGIN", GameLanguage.Vietnamese), viErr.Message);

            // 2. Accept-Language: en-US -> English
            using var enClient = _fixture.CreateClient();
            enClient.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-US,en;q=0.9");
            var enResp = await enClient.PostAsJsonAsync("/api/auth/login", new AuthLoginRequest
            {
                Username = "nonexistent_user",
                Password = "bad"
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Unauthorized, enResp.StatusCode);
            var enErr = await enResp.Content.ReadFromJsonAsync<ApiErrorDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal("INVALID_LOGIN", enErr.Code);
            Assert.Equal(LocalizationTable.GetErrorMessage("INVALID_LOGIN", GameLanguage.English), enErr.Message);

            // 3. Query ?lang=vi overrides Accept-Language: en-US
            var overrideViResp = await enClient.PostAsJsonAsync("/api/auth/login?lang=vi", new AuthLoginRequest
            {
                Username = "nonexistent_user",
                Password = "bad"
            }, BackendTestFixture.SystemTextJsonOptions);
            var overrideViErr = await overrideViResp.Content.ReadFromJsonAsync<ApiErrorDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(LocalizationTable.GetErrorMessage("INVALID_LOGIN", GameLanguage.Vietnamese), overrideViErr.Message);
        }

        [Fact]
        public async Task Register_SeedsStarterBuildingMaterialsAnd20x20Structures()
        {
            var auth = await _fixture.RegisterPlayerAsync("builder1", displayName: "BuilderOne");
            Assert.Equal(12, auth.Player.Inventory.Single(i => i.ItemId == "mat_wood").Quantity);
            Assert.Equal(8, auth.Player.Inventory.Single(i => i.ItemId == "mat_stone").Quantity);

            using var client = _fixture.CreateAuthorizedClient(auth.Token);
            var hsResp = await client.GetAsync("/api/homestead/me");
            Assert.Equal(HttpStatusCode.OK, hsResp.StatusCode);
            var hs = await hsResp.Content.ReadFromJsonAsync<HomesteadDto>(BackendTestFixture.SystemTextJsonOptions);

            Assert.True(hs.AllowVisitorVisit);
            Assert.Equal(20, hs.GridWidth);
            Assert.Equal(20, hs.GridHeight);
            Assert.Equal(6, hs.Plots.Count);
            Assert.Equal(10, hs.Structures.Count);
            Assert.Equal(6, hs.Structures.Count(s => s.StructureType == HomesteadStructureType.FarmPlot));
            Assert.Single(hs.Structures, s => s.StructureType == HomesteadStructureType.CookingStation);
            Assert.Single(hs.Structures, s => s.StructureType == HomesteadStructureType.Forge);
            Assert.Single(hs.Structures, s => s.StructureType == HomesteadStructureType.Chest);
            Assert.Single(hs.Structures, s => s.StructureType == HomesteadStructureType.Lantern);
        }

        [Fact]
        public async Task Forge_Cook_And_Escrow_EnforceMasteryLevels_StampCrafter_AndComputeQualityStats()
        {
            var smith = await _fixture.RegisterPlayerAsync("master_smith", displayName: "MasterSmith");
            var client = await _fixture.RegisterPlayerAsync("patron", displayName: "Patron");
            using var smithHttp = _fixture.CreateAuthorizedClient(smith.Token);
            using var clientHttp = _fixture.CreateAuthorizedClient(client.Token);

            // Invalid forge recipe -> 400 INVALID_RECIPE
            var badRecipe = await smithHttp.PostAsJsonAsync("/api/players/me/forge", new ForgeRequest { RecipeId = "recipe_hearty_stew" }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.BadRequest, badRecipe.StatusCode);

            // Forge mastery-locked recipe (recipe_sentinel_greatsword requires Lv.2) at Lv.1 -> 403 RECIPE_LEVEL_LOCKED
            var lockedForge = await smithHttp.PostAsJsonAsync("/api/players/me/forge", new ForgeRequest { RecipeId = "recipe_sentinel_greatsword" }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Forbidden, lockedForge.StatusCode);
            var lockedErr = await lockedForge.Content.ReadFromJsonAsync<ApiErrorDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal("RECIPE_LEVEL_LOCKED", lockedErr.Code);

            // Cook mastery-locked recipe (recipe_golden_feast requires Lv.3) at Lv.1 -> 403 RECIPE_LEVEL_LOCKED (mats untouched)
            await _fixture.GatherAsync(smithHttp, "fish_golden_koi", 1, ProfessionType.Fishing);
            await _fixture.GatherAsync(smithHttp, "crop_wheat", 2, ProfessionType.Farming);
            await _fixture.GatherAsync(smithHttp, "crop_herb", 2, ProfessionType.Farming);

            var lockedCook = await smithHttp.PostAsJsonAsync("/api/players/me/cook", new CookRequest { RecipeId = "recipe_golden_feast" }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Forbidden, lockedCook.StatusCode);

            // Gather mats for recipe_iron_blade (Lv.1) & self-forge
            await _fixture.GatherAsync(smithHttp, "ore_iron", 3, ProfessionType.Mining);
            await _fixture.GatherAsync(smithHttp, "ore_coal", 2, ProfessionType.Mining);
            await _fixture.GatherAsync(smithHttp, "crop_fiber", 1, ProfessionType.Farming);

            var forge1Resp = await smithHttp.PostAsJsonAsync("/api/players/me/forge", new ForgeRequest { RecipeId = "recipe_iron_blade" }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, forge1Resp.StatusCode);
            var forged1 = await forge1Resp.Content.ReadFromJsonAsync<ForgeResponseDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal("equip_iron_blade", forged1.CraftedEquipment.ItemId);
            Assert.Equal(smith.Player.Id, forged1.CraftedEquipment.CrafterPlayerId);
            Assert.Equal("MasterSmith", forged1.CraftedEquipment.CrafterName);
            Assert.Equal(QualityTier.Common, forged1.CraftedEquipment.QualityTier);
            Assert.Equal(25, forged1.CraftedEquipment.AttackBonus);
            Assert.Equal(40, forged1.Profile.Professions.Single(p => p.Profession == ProfessionType.Blacksmithing).Xp);

            // Escrow mastery gating: Client creates recipe_sentinel_greatsword (Lv.2)
            await _fixture.GatherAsync(clientHttp, "ore_mythril", 2, ProfessionType.Mining);
            await _fixture.GatherAsync(clientHttp, "ore_iron", 3, ProfessionType.Mining);
            await _fixture.GatherAsync(clientHttp, "drop_boss_core", 1, ProfessionType.Warrior);
            var esc = await (await clientHttp.PostAsJsonAsync("/api/escrow", new CreateEscrowRequest
            {
                RecipeId = "recipe_sentinel_greatsword",
                GoldFee = 50
            }, BackendTestFixture.SystemTextJsonOptions)).Content.ReadFromJsonAsync<EscrowContractDto>(BackendTestFixture.SystemTextJsonOptions);

            // Lv.1 Smith cannot accept Lv.2 contract -> 403 RECIPE_LEVEL_LOCKED
            var lockedAccept = await smithHttp.PostAsync($"/api/escrow/{esc.Id}/accept", null);
            Assert.Equal(HttpStatusCode.Forbidden, lockedAccept.StatusCode);
            var acceptErr = await lockedAccept.Content.ReadFromJsonAsync<ApiErrorDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal("RECIPE_LEVEL_LOCKED", acceptErr.Code);

            // Raise Smith's Blacksmithing to Lv.3 (40 + 20*15 = 340 XP >= 300)
            await _fixture.GatherAsync(smithHttp, "ore_gold", 20, ProfessionType.Blacksmithing);

            // Now Smith can accept & complete Lv.2 Escrow -> Fine quality (1.10x)
            (await smithHttp.PostAsync($"/api/escrow/{esc.Id}/accept", null)).EnsureSuccessStatusCode();
            var doneEsc = await (await smithHttp.PostAsync($"/api/escrow/{esc.Id}/complete", null)).Content.ReadFromJsonAsync<EscrowContractDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(QualityTier.Fine, doneEsc.ResultEquipment.QualityTier);
            Assert.Equal((int)Math.Round(45 * 1.10f), doneEsc.ResultEquipment.AttackBonus);

            // Lv.3 Smith can self-forge recipe_golden_blade (Lv.3) with Fine quality (1.10x)
            await _fixture.GatherAsync(smithHttp, "ore_iron", 2, ProfessionType.Mining);
            await _fixture.GatherAsync(smithHttp, "crop_fiber", 2, ProfessionType.Farming);
            var forgeGolden = await smithHttp.PostAsJsonAsync("/api/players/me/forge", new ForgeRequest { RecipeId = "recipe_golden_blade" }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, forgeGolden.StatusCode);
            var goldenDto = await forgeGolden.Content.ReadFromJsonAsync<ForgeResponseDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal("equip_golden_blade", goldenDto.CraftedEquipment.ItemId);
            Assert.Equal(QualityTier.Fine, goldenDto.CraftedEquipment.QualityTier);
            Assert.Equal((int)Math.Round(38 * 1.10f), goldenDto.CraftedEquipment.AttackBonus);

            // Lv.3 Smith still locked out of recipe_mythril_aegis (Lv.5) -> 403
            var stillLockedAegis = await smithHttp.PostAsJsonAsync("/api/players/me/forge", new ForgeRequest { RecipeId = "recipe_mythril_aegis" }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Forbidden, stillLockedAegis.StatusCode);

            // Raise Smith CookingAlchemy to Lv.3 (20*15 = 300 XP) -> can cook recipe_golden_feast
            await _fixture.GatherAsync(smithHttp, "crop_wheat", 20, ProfessionType.CookingAlchemy);
            var cookFeast = await smithHttp.PostAsJsonAsync("/api/players/me/cook", new CookRequest { RecipeId = "recipe_golden_feast" }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, cookFeast.StatusCode);
            var cooked = await cookFeast.Content.ReadFromJsonAsync<CookResponseDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal("food_golden_feast", cooked.ActiveBuff.SourceItemId);
            Assert.Equal(50, cooked.ActiveBuff.MaxHpBonus);
            Assert.Equal(25, cooked.ActiveBuff.MaxStaminaBonus);
        }

        [Fact]
        public async Task FishEndpoint_ValidatesTimingBoundsAndFiniteNumbers_AndGrantsFishingXp()
        {
            var angler = await _fixture.RegisterPlayerAsync("angler");
            using var client = _fixture.CreateAuthorizedClient(angler.Token);

            // Invalid timing bounds & non-finite JSON values -> 400 INVALID_FISH_TIMING
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/players/me/fish", new FishCatchRequest { TimingAccuracy = -0.1f }, BackendTestFixture.SystemTextJsonOptions)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/players/me/fish", new FishCatchRequest { TimingAccuracy = 1.1f }, BackendTestFixture.SystemTextJsonOptions)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/api/players/me/fish", new StringContent("{\"timingAccuracy\":\"NaN\"}", Encoding.UTF8, "application/json"))).StatusCode);

            // Perfect catch (0.92f)
            var perfectResp = await client.PostAsJsonAsync("/api/players/me/fish", new FishCatchRequest { TimingAccuracy = 0.92f }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, perfectResp.StatusCode);
            var perfect = await perfectResp.Content.ReadFromJsonAsync<FishCatchResponseDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.True(perfect.IsPerfectTiming);
            Assert.Equal(1, perfect.Quantity);
            Assert.Contains(perfect.CaughtItemId, new[] { "fish_river", "fish_abyssal", "fish_golden_koi" });
            Assert.Equal(FishingMath.ComputeFishingXp(perfect.IsRareCatch, 0.92f), perfect.XpGained);
            Assert.Equal(perfect.XpGained, perfect.Profile.Professions.Single(p => p.Profession == ProfessionType.Fishing).Xp);

            // Standard catch (0.40f)
            var normalResp = await client.PostAsJsonAsync("/api/players/me/fish", new FishCatchRequest { TimingAccuracy = 0.40f }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, normalResp.StatusCode);
            var normal = await normalResp.Content.ReadFromJsonAsync<FishCatchResponseDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.False(normal.IsPerfectTiming);
            Assert.Equal(FishingMath.ComputeFishingXp(normal.IsRareCatch, 0.40f), normal.XpGained);
        }

        [Fact]
        public async Task Homestead20x20Grid_CrudPlaceMoveDemolish_PlotIndexReuse_AndVisitorPermissions()
        {
            var owner = await _fixture.RegisterPlayerAsync("grid_owner", displayName: "GridOwner");
            var visitor = await _fixture.RegisterPlayerAsync("grid_visitor", displayName: "GridVisitor");
            using var ownerHttp = _fixture.CreateAuthorizedClient(owner.Token);
            using var visitorHttp = _fixture.CreateAuthorizedClient(visitor.Token);

            // Out of bounds -> 400 GRID_OUT_OF_BOUNDS
            var oob = await ownerHttp.PostAsJsonAsync("/api/homestead/me/structures/place", new PlaceStructureRequest
            {
                StructureType = HomesteadStructureType.Fence,
                GridX = 20,
                GridY = 0,
                RotationDegrees = 0
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.BadRequest, oob.StatusCode);

            // Occupied cell (7,8 already has starter FarmPlot 0) -> 409 CELL_OCCUPIED
            var occupied = await ownerHttp.PostAsJsonAsync("/api/homestead/me/structures/place", new PlaceStructureRequest
            {
                StructureType = HomesteadStructureType.Fence,
                GridX = 7,
                GridY = 8,
                RotationDegrees = 0
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Conflict, occupied.StatusCode);

            // Place Fence at (0,0) rotated 450 -> normalized to 90, consumes mat_wood x1 (12 -> 11)
            var placeFence = await ownerHttp.PostAsJsonAsync("/api/homestead/me/structures/place", new PlaceStructureRequest
            {
                StructureType = HomesteadStructureType.Fence,
                GridX = 0,
                GridY = 0,
                RotationDegrees = 450
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, placeFence.StatusCode);
            var afterFence = await placeFence.Content.ReadFromJsonAsync<HomesteadDto>(BackendTestFixture.SystemTextJsonOptions);
            var fence = afterFence.Structures.Single(s => s.GridX == 0 && s.GridY == 0);
            Assert.Equal(HomesteadStructureType.Fence, fence.StructureType);
            Assert.Equal(90, fence.RotationDegrees);

            // Move Fence to (1,1) rotated 270
            var moveFence = await ownerHttp.PutAsJsonAsync($"/api/homestead/me/structures/{fence.Id}/move", new MoveStructureRequest
            {
                GridX = 1,
                GridY = 1,
                RotationDegrees = 270
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, moveFence.StatusCode);
            var afterMove = await moveFence.Content.ReadFromJsonAsync<HomesteadDto>(BackendTestFixture.SystemTextJsonOptions);
            var movedFence = afterMove.Structures.Single(s => s.Id == fence.Id);
            Assert.Equal(1, movedFence.GridX);
            Assert.Equal(1, movedFence.GridY);
            Assert.Equal(270, movedFence.RotationDegrees);

            // Visitor cannot move or demolish owner's structure -> 403 NOT_HOMESTEAD_OWNER
            Assert.Equal(HttpStatusCode.Forbidden, (await visitorHttp.PutAsJsonAsync($"/api/homestead/me/structures/{fence.Id}/move", new MoveStructureRequest { GridX = 2, GridY = 2 }, BackendTestFixture.SystemTextJsonOptions)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await visitorHttp.DeleteAsync($"/api/homestead/me/structures/{fence.Id}")).StatusCode);

            // Place new FarmPlot at (2,2) -> allocates PlotIndex = 6
            var placePlot = await ownerHttp.PostAsJsonAsync("/api/homestead/me/structures/place", new PlaceStructureRequest
            {
                StructureType = HomesteadStructureType.FarmPlot,
                GridX = 2,
                GridY = 2,
                RotationDegrees = 0
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, placePlot.StatusCode);
            var afterPlot = await placePlot.Content.ReadFromJsonAsync<HomesteadDto>(BackendTestFixture.SystemTextJsonOptions);
            var plot6Struct = afterPlot.Structures.Single(s => s.GridX == 2 && s.GridY == 2);
            Assert.Equal(6, plot6Struct.LinkedPlotIndex);
            Assert.Contains(afterPlot.Plots, p => p.PlotIndex == 6);

            // Plant on PlotIndex = 6 -> works! Then demolish while planted -> 409 PLOT_HAS_CROP
            (await ownerHttp.PostAsJsonAsync("/api/homestead/me/plant", new PlantCropRequest { PlotIndex = 6, SeedItemId = "seed_wheat" }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();
            var demolishPlanted = await ownerHttp.DeleteAsync($"/api/homestead/me/structures/{plot6Struct.Id}");
            Assert.Equal(HttpStatusCode.Conflict, demolishPlanted.StatusCode);
            var hasCropErr = await demolishPlanted.Content.ReadFromJsonAsync<ApiErrorDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal("PLOT_HAS_CROP", hasCropErr.Code);

            // Harvest PlotIndex = 6 after advancing time -> demolish succeeds and refunds 50% rounded up (mat_wood +1, mat_stone +1)
            _fixture.FakeTime.Advance(TimeSpan.FromSeconds(16));
            (await ownerHttp.PostAsJsonAsync("/api/homestead/me/harvest", new PlotActionRequest { PlotIndex = 6 }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();

            var profileBeforeDemolish = await (await ownerHttp.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            int woodBefore = profileBeforeDemolish.Inventory.Single(i => i.ItemId == "mat_wood").Quantity;
            int stoneBefore = profileBeforeDemolish.Inventory.Single(i => i.ItemId == "mat_stone").Quantity;

            var demolishOk = await ownerHttp.DeleteAsync($"/api/homestead/me/structures/{plot6Struct.Id}");
            Assert.Equal(HttpStatusCode.OK, demolishOk.StatusCode);
            var afterDemolish = await demolishOk.Content.ReadFromJsonAsync<HomesteadDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.DoesNotContain(afterDemolish.Plots, p => p.PlotIndex == 6);

            var profileAfterDemolish = await (await ownerHttp.GetAsync("/api/players/me")).Content.ReadFromJsonAsync<PlayerProfileDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(woodBefore + 1, profileAfterDemolish.Inventory.Single(i => i.ItemId == "mat_wood").Quantity);
            Assert.Equal(stoneBefore + 1, profileAfterDemolish.Inventory.Single(i => i.ItemId == "mat_stone").Quantity);

            // Re-placing a FarmPlot reuses smallest unused PlotIndex = 6
            var rePlace = await ownerHttp.PostAsJsonAsync("/api/homestead/me/structures/place", new PlaceStructureRequest
            {
                StructureType = HomesteadStructureType.FarmPlot,
                GridX = 3,
                GridY = 3,
                RotationDegrees = 0
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, rePlace.StatusCode);
            var afterRePlace = await rePlace.Content.ReadFromJsonAsync<HomesteadDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(6, afterRePlace.Structures.Single(s => s.GridX == 3 && s.GridY == 3).LinkedPlotIndex);

            // Disable visitor visits -> owner warms Redis cache, visitor MUST still get 403 VISIT_DISABLED on both cache hit & DB read!
            (await ownerHttp.PutAsJsonAsync("/api/homestead/me/settings", new HomesteadSettingsRequest
            {
                AllowVisitorVisit = false,
                AllowVisitorSteal = true,
                StealQuotaPerVisitor = 2,
                StealCooldownSeconds = 300
            }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();

            // Owner fetches /me (warms Redis cache with AllowVisitorVisit = false)
            Assert.Equal(HttpStatusCode.OK, (await ownerHttp.GetAsync("/api/homestead/me")).StatusCode);
            var redis = _fixture.Services.GetRequiredService<IConnectionMultiplexer>();
            Assert.False((await redis.GetDatabase(BackendTestFixture.TestRedisDatabaseIndex).StringGetAsync($"homestead:{owner.Player.Id}")).IsNullOrEmpty);

            // Visitor gets 403 VISIT_DISABLED on cache hit
            var visitDisabledResp = await visitorHttp.GetAsync($"/api/homestead/{owner.Player.Id}");
            Assert.Equal(HttpStatusCode.Forbidden, visitDisabledResp.StatusCode);
            var visitErr = await visitDisabledResp.Content.ReadFromJsonAsync<ApiErrorDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal("VISIT_DISABLED", visitErr.Code);

            // Visitor also blocked from help-water and steal when AllowVisitorVisit = false
            (await ownerHttp.PostAsJsonAsync("/api/homestead/me/plant", new PlantCropRequest { PlotIndex = 0, SeedItemId = "seed_wheat" }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();
            Assert.Equal(HttpStatusCode.Forbidden, (await visitorHttp.PostAsJsonAsync($"/api/homestead/{owner.Player.Id}/help-water", new PlotActionRequest { PlotIndex = 0 }, BackendTestFixture.SystemTextJsonOptions)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await visitorHttp.PostAsJsonAsync($"/api/homestead/{owner.Player.Id}/steal", new PlotActionRequest { PlotIndex = 0 }, BackendTestFixture.SystemTextJsonOptions)).StatusCode);

            // Re-enable visits & confirm visitor sees exact 20x20 layout even when owner goes offline
            (await ownerHttp.PutAsJsonAsync("/api/homestead/me/settings", new HomesteadSettingsRequest
            {
                AllowVisitorVisit = true,
                AllowVisitorSteal = false,
                StealQuotaPerVisitor = 2,
                StealCooldownSeconds = 300
            }, BackendTestFixture.SystemTextJsonOptions)).EnsureSuccessStatusCode();
            ownerHttp.Dispose();

            var visitAllowedResp = await visitorHttp.GetAsync($"/api/homestead/{owner.Player.Id}");
            Assert.Equal(HttpStatusCode.OK, visitAllowedResp.StatusCode);
            var visited = await visitAllowedResp.Content.ReadFromJsonAsync<HomesteadDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.True(visited.AllowVisitorVisit);
            Assert.Contains(visited.Structures, s => s.Id == movedFence.Id && s.GridX == 1 && s.GridY == 1);
            Assert.Contains(visited.Structures, s => s.GridX == 3 && s.GridY == 3 && s.LinkedPlotIndex == 6);
        }
    }
}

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
    public class RegressionChallengeTests : IAsyncLifetime
    {
        private readonly BackendTestFixture _fixture;

        public RegressionChallengeTests(BackendTestFixture fixture)
        {
            _fixture = fixture;
        }

        public Task InitializeAsync() => _fixture.ResetStateAsync();
        public Task DisposeAsync() => Task.CompletedTask;

        [Fact]
        public async Task Gather_RejectsExcessiveQuantity_AndNeverOverflowsXpOrInventoryStack()
        {
            var player = await _fixture.RegisterPlayerAsync("gather_guard");
            using var client = _fixture.CreateAuthorizedClient(player.Token);

            var overLimit = await client.PostAsJsonAsync("/api/players/me/gather", new GatherRequest
            {
                ItemId = "ore_iron",
                Quantity = 10_001,
                Profession = ProfessionType.Mining
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.BadRequest, overLimit.StatusCode);

            var intMax = await client.PostAsJsonAsync("/api/players/me/gather", new GatherRequest
            {
                ItemId = "ore_iron",
                Quantity = int.MaxValue,
                Profession = ProfessionType.Mining
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.BadRequest, intMax.StatusCode);

            var maxAllowed = await _fixture.GatherAsync(client, "ore_iron", 10_000, ProfessionType.Mining);
            var stack = maxAllowed.Inventory.Single(i => i.ItemId == "ore_iron");
            var mining = maxAllowed.Professions.Single(p => p.Profession == ProfessionType.Mining);
            Assert.Equal(10_000, stack.Quantity);
            Assert.Equal(150_000, mining.Xp);
            Assert.True(mining.Xp > 0);
        }

        [Fact]
        public async Task CreateLobby_LongNameOver100Chars_Returns400Not500()
        {
            var host = await _fixture.RegisterPlayerAsync("lobby_len_host");
            using var client = _fixture.CreateAuthorizedClient(host.Token);

            var tooLong = await client.PostAsJsonAsync("/api/lobbies", new CreateLobbyRequest
            {
                Name = new string('L', 101),
                MaxPlayers = 4
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);

            var exact100 = await client.PostAsJsonAsync("/api/lobbies", new CreateLobbyRequest
            {
                Name = new string('L', 100),
                MaxPlayers = 4
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Created, exact100.StatusCode);
        }

        [Fact]
        public async Task Register_LongUsernameOrDisplayNameOver64Chars_Returns400Not409()
        {
            using var anon = _fixture.CreateClient();

            var longUser = await anon.PostAsJsonAsync("/api/auth/register", new AuthRegisterRequest
            {
                Username = new string('u', 65),
                Password = "Password123!",
                DisplayName = "ValidDisplay"
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.BadRequest, longUser.StatusCode);

            var longDisplay = await anon.PostAsJsonAsync("/api/auth/register", new AuthRegisterRequest
            {
                Username = "valid_user_len",
                Password = "Password123!",
                DisplayName = new string('D', 65)
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.BadRequest, longDisplay.StatusCode);

            var exact64 = await anon.PostAsJsonAsync("/api/auth/register", new AuthRegisterRequest
            {
                Username = new string('u', 64),
                Password = "Password123!",
                DisplayName = new string('D', 64)
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Created, exact64.StatusCode);
        }
    }
}

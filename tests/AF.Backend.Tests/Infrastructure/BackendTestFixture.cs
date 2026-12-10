using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using AF.Backend.Data;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;
using Npgsql;
using StackExchange.Redis;
using Xunit;

namespace AF.Backend.Tests.Infrastructure
{
    public sealed class MutableTimeProvider : TimeProvider
    {
        private readonly object _gate = new object();
        private DateTimeOffset _utcNow = TruncateToSeconds(DateTimeOffset.UtcNow);

        private static DateTimeOffset TruncateToSeconds(DateTimeOffset dto)
        {
            var utc = dto.ToUniversalTime();
            return new DateTimeOffset(utc.Ticks - (utc.Ticks % TimeSpan.TicksPerSecond), TimeSpan.Zero);
        }

        public override DateTimeOffset GetUtcNow()
        {
            lock (_gate)
            {
                return _utcNow;
            }
        }

        public void SetUtcNow(DateTimeOffset utcNow)
        {
            lock (_gate)
            {
                _utcNow = TruncateToSeconds(utcNow);
            }
        }

        public void Advance(TimeSpan delta)
        {
            lock (_gate)
            {
                _utcNow = _utcNow.Add(delta);
            }
        }

        public void ResetToNow()
        {
            SetUtcNow(DateTimeOffset.UtcNow);
        }
    }

    [CollectionDefinition("BackendIntegration", DisableParallelization = true)]
    public class BackendIntegrationCollection : ICollectionFixture<BackendTestFixture>
    {
    }

    public sealed class BackendTestFixture : WebApplicationFactory<Program>, IAsyncLifetime
    {
        public const int TestRedisDatabaseIndex = 15;

        public string PostgresConnectionString { get; }
        public string RedisConnectionString { get; }
        public MutableTimeProvider FakeTime { get; } = new MutableTimeProvider();

        public static JsonSerializerOptions SystemTextJsonOptions { get; } = CreateSystemTextJsonOptions();
        public static JsonSerializerSettings UnityNewtonsoftSettings { get; } = CreateUnityNewtonsoftSettings();

        public BackendTestFixture()
        {
            PostgresConnectionString = Environment.GetEnvironmentVariable("AF_TEST_POSTGRES")
                ?? "Host=localhost;Port=5432;Database=af_test;Username=af_user;Password=af_pass";

            var rawRedis = Environment.GetEnvironmentVariable("AF_TEST_REDIS")
                ?? "localhost:6379,allowAdmin=true";

            var redisOpts = ConfigurationOptions.Parse(rawRedis, ignoreUnknown: true);
            redisOpts.AllowAdmin = true;
            redisOpts.DefaultDatabase = TestRedisDatabaseIndex;
            redisOpts.AbortOnConnectFail = false;
            RedisConnectionString = redisOpts.ToString();
        }

        private static JsonSerializerOptions CreateSystemTextJsonOptions()
        {
            var opts = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                PropertyNameCaseInsensitive = true
            };
            opts.Converters.Add(new JsonStringEnumConverter());
            return opts;
        }

        private static JsonSerializerSettings CreateUnityNewtonsoftSettings()
        {
            return new JsonSerializerSettings
            {
                ContractResolver = new CamelCasePropertyNamesContractResolver(),
                DateTimeZoneHandling = DateTimeZoneHandling.Utc,
                Converters = new List<Newtonsoft.Json.JsonConverter> { new StringEnumConverter() }
            };
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:DefaultConnection", PostgresConnectionString);
            builder.UseSetting("ConnectionStrings:Redis", RedisConnectionString);
            builder.UseSetting("Jwt:Secret", "AF_Test_SuperSecretKey_Minimum32Chars_12345!");
            builder.UseSetting("Jwt:Issuer", "AF.Backend");
            builder.UseSetting("Jwt:Audience", "AF.Client");

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(FakeTime);

                services.RemoveAll<IConnectionMultiplexer>();
                services.AddSingleton<IConnectionMultiplexer>(_ =>
                {
                    var cfg = ConfigurationOptions.Parse(RedisConnectionString, ignoreUnknown: true);
                    cfg.AllowAdmin = true;
                    cfg.DefaultDatabase = TestRedisDatabaseIndex;
                    cfg.AbortOnConnectFail = false;
                    return ConnectionMultiplexer.Connect(cfg);
                });
            });
        }

        public async Task InitializeAsync()
        {
            await EnsureTestDatabaseExistsAsync();

            // Trigger host build + DatabaseInitializer.InitializeAsync
            using var _ = CreateClient();

            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AFDbContext>();
            await db.Database.EnsureCreatedAsync();

            await ResetStateAsync();
        }

        public new async Task DisposeAsync()
        {
            await base.DisposeAsync();
        }

        private async Task EnsureTestDatabaseExistsAsync()
        {
            var targetBuilder = new NpgsqlConnectionStringBuilder(PostgresConnectionString);
            var targetDb = targetBuilder.Database;
            if (string.IsNullOrWhiteSpace(targetDb))
            {
                return;
            }

            var adminBuilder = new NpgsqlConnectionStringBuilder(PostgresConnectionString)
            {
                Database = "postgres"
            };

            await using var conn = new NpgsqlConnection(adminBuilder.ConnectionString);
            await conn.OpenAsync();

            await using var checkCmd = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @name;", conn);
            checkCmd.Parameters.AddWithValue("name", targetDb);
            var exists = await checkCmd.ExecuteScalarAsync();
            if (exists == null)
            {
                var safeName = targetDb.Replace("\"", "\"\"");
                await using var createCmd = new NpgsqlCommand($"CREATE DATABASE \"{safeName}\";", conn);
                await createCmd.ExecuteNonQueryAsync();
            }
        }

        public async Task ResetStateAsync()
        {
            FakeTime.ResetToNow();

            await using (var conn = new NpgsqlConnection(PostgresConnectionString))
            {
                await conn.OpenAsync();
                const string truncateSql = @"
                    TRUNCATE TABLE
                        ""HomesteadStealLogs"",
                        ""HomesteadStructures"",
                        ""HomesteadPlots"",
                        ""Homesteads"",
                        ""LobbyMembers"",
                        ""Lobbies"",
                        ""TradeSessions"",
                        ""EscrowContracts"",
                        ""EquipmentInstances"",
                        ""InventoryStacks"",
                        ""PlayerProfessions"",
                        ""Players""
                    RESTART IDENTITY CASCADE;";
                await using var cmd = new NpgsqlCommand(truncateSql, conn);
                await cmd.ExecuteNonQueryAsync();
            }

            var redis = Services.GetRequiredService<IConnectionMultiplexer>();
            foreach (var endpoint in redis.GetEndPoints())
            {
                var server = redis.GetServer(endpoint);
                if (!server.IsReplica)
                {
                    await server.FlushDatabaseAsync(TestRedisDatabaseIndex);
                }
            }
        }

        public HttpClient CreateAuthorizedClient(string jwt)
        {
            var client = CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
            return client;
        }

        public async Task<AuthResponseDto> RegisterPlayerAsync(
            string username,
            string password = "Password123!",
            string displayName = null)
        {
            using var client = CreateClient();
            var req = new AuthRegisterRequest
            {
                Username = username,
                Password = password,
                DisplayName = displayName ?? username
            };
            var resp = await client.PostAsJsonAsync("/api/auth/register", req, SystemTextJsonOptions);
            resp.EnsureSuccessStatusCode();
            var auth = await resp.Content.ReadFromJsonAsync<AuthResponseDto>(SystemTextJsonOptions);
            Assert.NotNull(auth);
            return auth;
        }

        public async Task<PlayerProfileDto> GatherAsync(
            HttpClient client,
            string itemId,
            int quantity,
            ProfessionType profession)
        {
            var resp = await client.PostAsJsonAsync("/api/players/me/gather", new GatherRequest
            {
                ItemId = itemId,
                Quantity = quantity,
                Profession = profession
            }, SystemTextJsonOptions);
            resp.EnsureSuccessStatusCode();
            var profile = await resp.Content.ReadFromJsonAsync<PlayerProfileDto>(SystemTextJsonOptions);
            Assert.NotNull(profile);
            return profile;
        }

        public HubConnection CreateSignalRConnection(string jwt)
        {
            var hubUri = new Uri(Server.BaseAddress, $"/hubs/game?access_token={Uri.EscapeDataString(jwt)}");
            return new HubConnectionBuilder()
                .WithUrl(hubUri, options =>
                {
                    options.HttpMessageHandlerFactory = _ => Server.CreateHandler();
                })
                .AddJsonProtocol(options =>
                {
                    options.PayloadSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                    options.PayloadSerializerOptions.PropertyNameCaseInsensitive = true;
                    options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter());
                })
                .Build();
        }
    }
}

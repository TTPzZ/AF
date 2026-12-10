using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AF.Backend.Tests.Infrastructure;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using Newtonsoft.Json;
using Xunit;
using SystemTextJson = System.Text.Json.JsonSerializer;

namespace AF.Backend.Tests
{
    public class JsonParityTests
    {
        [Fact]
        public void AllSharedDtos_ShouldNotExposeDictionaryProperties_AndHaveParameterlessCtors()
        {
            var dtoAssembly = typeof(PlayerProfileDto).Assembly;
            var dtoTypes = dtoAssembly.GetTypes()
                .Where(t => t.IsClass && t.IsPublic && t.Namespace == "AF.Shared.Dtos")
                .ToList();

            Assert.NotEmpty(dtoTypes);

            foreach (var dtoType in dtoTypes)
            {
                Assert.NotNull(dtoType.GetConstructor(Type.EmptyTypes));

                foreach (var prop in dtoType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (prop.PropertyType.IsGenericType)
                    {
                        var genericDef = prop.PropertyType.GetGenericTypeDefinition();
                        Assert.NotEqual(typeof(Dictionary<,>), genericDef);
                        Assert.NotEqual(typeof(IDictionary<,>), genericDef);
                    }
                }
            }
        }

        [Fact]
        public void SystemTextJson_And_NewtonsoftJson_RoundTrip_AllCoreDtos_WithUtcDatesAndEnumStrings()
        {
            var t0 = new DateTime(2026, 12, 10, 8, 30, 45, 123, DateTimeKind.Utc);
            var t1 = t0.AddMinutes(5);
            var playerId = Guid.NewGuid();
            var crafterId = Guid.NewGuid();
            var eqId = Guid.NewGuid();

            var authDto = new AuthResponseDto
            {
                Token = "jwt.token.value",
                ExpiresAtUtc = t1,
                Player = new PlayerProfileDto
                {
                    Id = playerId,
                    Username = "hero1",
                    DisplayName = "Hero One",
                    Gold = 500,
                    ActiveBuff = new ActiveBuffDto
                    {
                        SourceItemId = "food_hearty_stew",
                        MaxHpBonus = 30,
                        MaxStaminaBonus = 15,
                        AttackDamageMultiplier = 1.2f,
                        StaminaRegenMultiplier = 1.25f,
                        ExpiresAtUtc = t1
                    },
                    Professions = new List<ProfessionProgressDto>
                    {
                        new ProfessionProgressDto
                        {
                            Profession = ProfessionType.Blacksmithing,
                            Xp = 150,
                            Level = 2,
                            ProgressToNextLevel = 0.25f
                        }
                    },
                    Inventory = new List<InventoryStackDto>
                    {
                        new InventoryStackDto { ItemId = "ore_iron", Quantity = 12 }
                    },
                    Equipment = new List<EquipmentInstanceDto>
                    {
                        new EquipmentInstanceDto
                        {
                            Id = eqId,
                            ItemId = "equip_iron_blade",
                            QualityTier = QualityTier.Superior,
                            AttackBonus = 30,
                            DefenseBonus = 0,
                            Durability = 110,
                            MaxDurability = 120,
                            IsEquipped = true,
                            CrafterPlayerId = crafterId,
                            CrafterName = "MasterSmith",
                            CraftedAtUtc = t0
                        }
                    }
                }
            };

            // Backend (System.Text.Json) -> Unity (Newtonsoft.Json) -> Backend (System.Text.Json)
            var stjJson = SystemTextJson.Serialize(authDto, BackendTestFixture.SystemTextJsonOptions);
            Assert.Contains("\"qualityTier\":\"Superior\"", stjJson);
            Assert.Contains("\"profession\":\"Blacksmithing\"", stjJson);

            var unityParsed = JsonConvert.DeserializeObject<AuthResponseDto>(stjJson, BackendTestFixture.UnityNewtonsoftSettings);
            Assert.NotNull(unityParsed);
            Assert.Equal(DateTimeKind.Utc, unityParsed.ExpiresAtUtc.Kind);
            Assert.Equal(t1, unityParsed.ExpiresAtUtc);
            Assert.Equal(DateTimeKind.Utc, unityParsed.Player.ActiveBuff.ExpiresAtUtc.Kind);
            Assert.Equal(DateTimeKind.Utc, unityParsed.Player.Equipment[0].CraftedAtUtc.Kind);
            Assert.Equal(QualityTier.Superior, unityParsed.Player.Equipment[0].QualityTier);
            Assert.Equal(ProfessionType.Blacksmithing, unityParsed.Player.Professions[0].Profession);
            Assert.Equal("MasterSmith", unityParsed.Player.Equipment[0].CrafterName);

            var unityJson = JsonConvert.SerializeObject(unityParsed, BackendTestFixture.UnityNewtonsoftSettings);
            var stjRoundTrip = SystemTextJson.Deserialize<AuthResponseDto>(unityJson, BackendTestFixture.SystemTextJsonOptions);
            Assert.NotNull(stjRoundTrip);
            Assert.Equal(DateTimeKind.Utc, stjRoundTrip.ExpiresAtUtc.Kind);
            Assert.Equal(t1, stjRoundTrip.ExpiresAtUtc);
            Assert.Equal(DateTimeKind.Utc, stjRoundTrip.Player.Equipment[0].CraftedAtUtc.Kind);
            Assert.Equal(t0, stjRoundTrip.Player.Equipment[0].CraftedAtUtc);
        }

        [Fact]
        public void CrossSerializer_RoundTrips_Lobby_Homestead_Trade_And_Escrow_Dtos()
        {
            var now = new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);
            var p1 = Guid.NewGuid();
            var p2 = Guid.NewGuid();

            var lobby = new LobbyDto
            {
                Id = Guid.NewGuid(),
                Name = "Boss Run",
                HostPlayerId = p1,
                RelayJoinCode = "RELAY1",
                HostAddress = "127.0.0.1",
                Port = 7777,
                MaxPlayers = 4,
                Status = LobbyStatus.InGame,
                CreatedAtUtc = now,
                Members = new List<LobbyMemberDto>
                {
                    new LobbyMemberDto { PlayerId = p1, DisplayName = "P1", JoinedAtUtc = now }
                }
            };

            var homestead = new HomesteadDto
            {
                OwnerPlayerId = p1,
                OwnerDisplayName = "P1",
                AllowVisitorSteal = true,
                StealQuotaPerVisitor = 2,
                StealCooldownSeconds = 300,
                UpdatedAtUtc = now,
                Plots = new List<HomesteadPlotDto>
                {
                    new HomesteadPlotDto
                    {
                        PlotIndex = 0,
                        CropId = "crop_wheat",
                        PlantedAtUtc = now,
                        GrowthSeconds = 15,
                        IsWatered = true,
                        StealCount = 1,
                        ReadyAtUtc = now.AddSeconds(10)
                    }
                }
            };

            var trade = new TradeSessionDto
            {
                Id = Guid.NewGuid(),
                Status = TradeStatus.Completed,
                CreatedAtUtc = now,
                CompletedAtUtc = now.AddSeconds(30),
                PlayerA = new TradeParticipantOfferDto { PlayerId = p1, DisplayName = "P1", GoldAmount = 50, Locked = true, Confirmed = true },
                PlayerB = new TradeParticipantOfferDto { PlayerId = p2, DisplayName = "P2", GoldAmount = 0, Locked = true, Confirmed = true }
            };

            var escrow = new EscrowContractDto
            {
                Id = Guid.NewGuid(),
                ClientPlayerId = p1,
                ClientDisplayName = "P1",
                BlacksmithPlayerId = p2,
                BlacksmithDisplayName = "P2",
                RecipeId = "recipe_iron_blade",
                GoldFee = 100,
                Status = EscrowStatus.Completed,
                CreatedAtUtc = now,
                AcceptedAtUtc = now.AddSeconds(5),
                CompletedAtUtc = now.AddSeconds(10),
                LockedMaterials = new List<InventoryStackDto> { new InventoryStackDto { ItemId = "ore_iron", Quantity = 3 } }
            };

            var lobbyUnity = JsonConvert.DeserializeObject<LobbyDto>(
                SystemTextJson.Serialize(lobby, BackendTestFixture.SystemTextJsonOptions),
                BackendTestFixture.UnityNewtonsoftSettings);
            Assert.Equal(LobbyStatus.InGame, lobbyUnity.Status);
            Assert.Equal(DateTimeKind.Utc, lobbyUnity.CreatedAtUtc.Kind);

            var hsUnity = JsonConvert.DeserializeObject<HomesteadDto>(
                SystemTextJson.Serialize(homestead, BackendTestFixture.SystemTextJsonOptions),
                BackendTestFixture.UnityNewtonsoftSettings);
            Assert.Equal(DateTimeKind.Utc, hsUnity.UpdatedAtUtc.Kind);
            Assert.Equal(DateTimeKind.Utc, hsUnity.Plots[0].PlantedAtUtc.Value.Kind);
            Assert.Equal(DateTimeKind.Utc, hsUnity.Plots[0].ReadyAtUtc.Value.Kind);

            var tradeUnity = JsonConvert.DeserializeObject<TradeSessionDto>(
                SystemTextJson.Serialize(trade, BackendTestFixture.SystemTextJsonOptions),
                BackendTestFixture.UnityNewtonsoftSettings);
            Assert.Equal(TradeStatus.Completed, tradeUnity.Status);
            Assert.Equal(DateTimeKind.Utc, tradeUnity.CompletedAtUtc.Value.Kind);

            var escrowUnity = JsonConvert.DeserializeObject<EscrowContractDto>(
                SystemTextJson.Serialize(escrow, BackendTestFixture.SystemTextJsonOptions),
                BackendTestFixture.UnityNewtonsoftSettings);
            Assert.Equal(EscrowStatus.Completed, escrowUnity.Status);
            Assert.Equal(DateTimeKind.Utc, escrowUnity.AcceptedAtUtc.Value.Kind);
            Assert.Equal(DateTimeKind.Utc, escrowUnity.CompletedAtUtc.Value.Kind);
        }

        [Fact]
        public void CrossSerializer_RoundTrips_Milestone2_Dtos_WithStructuresAndFishingAndForge()
        {
            var now = new DateTime(2026, 12, 10, 14, 15, 30, DateTimeKind.Utc);
            var ownerId = Guid.NewGuid();
            var structId = Guid.NewGuid();
            var eqId = Guid.NewGuid();

            var homestead = new HomesteadDto
            {
                OwnerPlayerId = ownerId,
                OwnerDisplayName = "GridOwner",
                AllowVisitorVisit = false,
                AllowVisitorSteal = true,
                StealQuotaPerVisitor = 2,
                StealCooldownSeconds = 300,
                GridWidth = 20,
                GridHeight = 20,
                UpdatedAtUtc = now,
                Structures = new List<HomesteadStructureDto>
                {
                    new HomesteadStructureDto
                    {
                        Id = structId,
                        StructureType = HomesteadStructureType.Forge,
                        GridX = 12,
                        GridY = 10,
                        RotationDegrees = 90,
                        LinkedPlotIndex = null,
                        PlacedAtUtc = now
                    }
                }
            };

            var stjHs = SystemTextJson.Serialize(homestead, BackendTestFixture.SystemTextJsonOptions);
            Assert.Contains("\"structureType\":\"Forge\"", stjHs);
            var unityHs = JsonConvert.DeserializeObject<HomesteadDto>(stjHs, BackendTestFixture.UnityNewtonsoftSettings);
            Assert.False(unityHs.AllowVisitorVisit);
            Assert.Equal(20, unityHs.GridWidth);
            Assert.Single(unityHs.Structures);
            Assert.Equal(HomesteadStructureType.Forge, unityHs.Structures[0].StructureType);
            Assert.Equal(DateTimeKind.Utc, unityHs.Structures[0].PlacedAtUtc.Kind);

            var forgeResp = new ForgeResponseDto
            {
                CraftedEquipment = new EquipmentInstanceDto
                {
                    Id = eqId,
                    ItemId = "equip_golden_blade",
                    QualityTier = QualityTier.Superior,
                    AttackBonus = 46,
                    DefenseBonus = 0,
                    Durability = 138,
                    MaxDurability = 138,
                    IsEquipped = false,
                    CrafterPlayerId = ownerId,
                    CrafterName = "GridOwner",
                    CraftedAtUtc = now
                },
                Profile = new PlayerProfileDto { Id = ownerId, Username = "gridowner", DisplayName = "GridOwner", Gold = 200 }
            };

            var unityForge = JsonConvert.DeserializeObject<ForgeResponseDto>(
                SystemTextJson.Serialize(forgeResp, BackendTestFixture.SystemTextJsonOptions),
                BackendTestFixture.UnityNewtonsoftSettings);
            Assert.Equal(QualityTier.Superior, unityForge.CraftedEquipment.QualityTier);
            Assert.Equal(DateTimeKind.Utc, unityForge.CraftedEquipment.CraftedAtUtc.Kind);

            var fishResp = new FishCatchResponseDto
            {
                CaughtItemId = "fish_golden_koi",
                Quantity = 1,
                XpGained = 53,
                IsPerfectTiming = true,
                IsRareCatch = true,
                Profile = new PlayerProfileDto { Id = ownerId, Username = "gridowner", DisplayName = "GridOwner" }
            };
            var unityFish = JsonConvert.DeserializeObject<FishCatchResponseDto>(
                SystemTextJson.Serialize(fishResp, BackendTestFixture.SystemTextJsonOptions),
                BackendTestFixture.UnityNewtonsoftSettings);
            Assert.Equal("fish_golden_koi", unityFish.CaughtItemId);
            Assert.True(unityFish.IsPerfectTiming);
            Assert.True(unityFish.IsRareCatch);
            Assert.Equal(53, unityFish.XpGained);

            var settingsReq = new HomesteadSettingsRequest
            {
                AllowVisitorSteal = true,
                AllowVisitorVisit = null
            };
            var stjSettings = SystemTextJson.Serialize(settingsReq, BackendTestFixture.SystemTextJsonOptions);
            var unitySettings = JsonConvert.DeserializeObject<HomesteadSettingsRequest>(stjSettings, BackendTestFixture.UnityNewtonsoftSettings);
            Assert.Null(unitySettings.AllowVisitorVisit);
            Assert.True(unitySettings.AllowVisitorSteal);
        }
    }
}

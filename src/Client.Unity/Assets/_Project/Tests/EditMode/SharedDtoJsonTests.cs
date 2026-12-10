using System;
using System.Collections.Generic;
using AF.Client.Network;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using NUnit.Framework;

namespace AF.Client.Tests.EditMode
{
    public class SharedDtoJsonTests
    {
        [Test]
        public void AFJsonSettings_RoundTrips_AuthAndProfile_WithUtcAndEnumStrings()
        {
            var now = new DateTime(2026, 12, 10, 9, 15, 30, DateTimeKind.Utc);
            var dto = new AuthResponseDto
            {
                Token = "jwt.abc.xyz",
                ExpiresAtUtc = now.AddHours(24),
                Player = new PlayerProfileDto
                {
                    Id = Guid.NewGuid(),
                    Username = "unity_hero",
                    DisplayName = "UnityHero",
                    Gold = 350,
                    ActiveBuff = new ActiveBuffDto
                    {
                        SourceItemId = "food_iron_tonic",
                        AttackDamageMultiplier = 1.2f,
                        StaminaRegenMultiplier = 1.25f,
                        ExpiresAtUtc = now.AddMinutes(5)
                    },
                    Professions = new List<ProfessionProgressDto>
                    {
                        new ProfessionProgressDto
                        {
                            Profession = ProfessionType.Blacksmithing,
                            Xp = 600,
                            Level = 4,
                            ProgressToNextLevel = 0f
                        }
                    },
                    Equipment = new List<EquipmentInstanceDto>
                    {
                        new EquipmentInstanceDto
                        {
                            Id = Guid.NewGuid(),
                            ItemId = "equip_sentinel_greatsword",
                            QualityTier = QualityTier.Masterwork,
                            AttackBonus = 61,
                            Durability = 162,
                            MaxDurability = 162,
                            IsEquipped = true,
                            CrafterPlayerId = Guid.NewGuid(),
                            CrafterName = "GrandSmith",
                            CraftedAtUtc = now
                        }
                    }
                }
            };

            string json = AFJsonSettings.Serialize(dto);
            Assert.That(json, Does.Contain("\"qualityTier\":\"Masterwork\""));
            Assert.That(json, Does.Contain("\"profession\":\"Blacksmithing\""));
            Assert.That(json, Does.Contain("\"displayName\":\"UnityHero\""));

            var parsed = AFJsonSettings.Deserialize<AuthResponseDto>(json);
            Assert.IsNotNull(parsed);
            Assert.AreEqual(DateTimeKind.Utc, parsed.ExpiresAtUtc.Kind);
            Assert.AreEqual(dto.ExpiresAtUtc, parsed.ExpiresAtUtc);
            Assert.AreEqual(DateTimeKind.Utc, parsed.Player.ActiveBuff.ExpiresAtUtc.Kind);
            Assert.AreEqual(DateTimeKind.Utc, parsed.Player.Equipment[0].CraftedAtUtc.Kind);
            Assert.AreEqual(QualityTier.Masterwork, parsed.Player.Equipment[0].QualityTier);
            Assert.AreEqual(ProfessionType.Blacksmithing, parsed.Player.Professions[0].Profession);
            Assert.AreEqual("GrandSmith", parsed.Player.Equipment[0].CrafterName);
        }

        [Test]
        public void AFJsonSettings_RoundTrips_LobbyHomesteadTradeEscrowDtos()
        {
            var now = new DateTime(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);
            var id1 = Guid.NewGuid();
            var id2 = Guid.NewGuid();

            var lobby = new LobbyDto
            {
                Id = Guid.NewGuid(),
                Name = "Coop",
                HostPlayerId = id1,
                MaxPlayers = 4,
                Status = LobbyStatus.InGame,
                CreatedAtUtc = now,
                Members = new List<LobbyMemberDto>
                {
                    new LobbyMemberDto { PlayerId = id1, DisplayName = "Host", JoinedAtUtc = now }
                }
            };

            var parsedLobby = AFJsonSettings.Deserialize<LobbyDto>(AFJsonSettings.Serialize(lobby));
            Assert.AreEqual(LobbyStatus.InGame, parsedLobby.Status);
            Assert.AreEqual(DateTimeKind.Utc, parsedLobby.CreatedAtUtc.Kind);

            var trade = new TradeSessionDto
            {
                Id = Guid.NewGuid(),
                Status = TradeStatus.Completed,
                CreatedAtUtc = now,
                CompletedAtUtc = now.AddSeconds(12),
                PlayerA = new TradeParticipantOfferDto { PlayerId = id1, GoldAmount = 50, Locked = true, Confirmed = true },
                PlayerB = new TradeParticipantOfferDto { PlayerId = id2, GoldAmount = 0, Locked = true, Confirmed = true }
            };

            var parsedTrade = AFJsonSettings.Deserialize<TradeSessionDto>(AFJsonSettings.Serialize(trade));
            Assert.AreEqual(TradeStatus.Completed, parsedTrade.Status);
            Assert.AreEqual(DateTimeKind.Utc, parsedTrade.CompletedAtUtc.Value.Kind);

            var escrow = new EscrowContractDto
            {
                Id = Guid.NewGuid(),
                ClientPlayerId = id1,
                BlacksmithPlayerId = id2,
                RecipeId = "recipe_iron_blade",
                GoldFee = 100,
                Status = EscrowStatus.InProgress,
                CreatedAtUtc = now,
                AcceptedAtUtc = now.AddSeconds(5)
            };

            var parsedEscrow = AFJsonSettings.Deserialize<EscrowContractDto>(AFJsonSettings.Serialize(escrow));
            Assert.AreEqual(EscrowStatus.InProgress, parsedEscrow.Status);
            Assert.AreEqual(DateTimeKind.Utc, parsedEscrow.AcceptedAtUtc.Value.Kind);
        }
    }
}

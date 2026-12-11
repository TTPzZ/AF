using System;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using AF.Backend.Data;
using AF.Backend.Services;
using AF.Backend.Tests.Infrastructure;
using AF.Shared.Catalog;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Math;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AF.Backend.Tests
{
    [Collection("BackendIntegration")]
    public class Milestone8MiningBlacksmithTests : IAsyncLifetime
    {
        private readonly BackendTestFixture _fixture;
        private static readonly JsonSerializerOptions JsonOptions = BackendTestFixture.SystemTextJsonOptions;

        public Milestone8MiningBlacksmithTests(BackendTestFixture fixture)
        {
            _fixture = fixture;
        }

        public Task InitializeAsync() => _fixture.ResetStateAsync();
        public Task DisposeAsync() => Task.CompletedTask;

        [Fact]
        public void BlacksmithMath_SuccessChancesExponentialPointsAndAggregates_AreExact()
        {
            // Rank 1 same level = +2
            Assert.Equal(2, BlacksmithMath.GetSameLevelTargetForRank(1));
            Assert.Equal(1.0f, BlacksmithMath.ComputeBaseEnhanceSuccessChance(2, 2)); // Rank 2 -> +2 (delta = -2) => 100%
            Assert.Equal(0.75f, BlacksmithMath.ComputeBaseEnhanceSuccessChance(1, 1)); // delta -1 => 75%
            Assert.Equal(0.50f, BlacksmithMath.ComputeBaseEnhanceSuccessChance(1, 2)); // delta 0 => 50%
            Assert.Equal(0.25f, BlacksmithMath.ComputeBaseEnhanceSuccessChance(1, 3)); // delta +1 => 25%
            Assert.Equal(0.125f, BlacksmithMath.ComputeBaseEnhanceSuccessChance(1, 4)); // delta +2 => 12.5%

            // Exponential points: Rank 1 (+2 => +1pt, +3 => +2pt, +4 => +4pt)
            Assert.Equal(0, BlacksmithMath.ComputeRankProgressPoints(1, 1));
            Assert.Equal(1, BlacksmithMath.ComputeRankProgressPoints(1, 2));
            Assert.Equal(2, BlacksmithMath.ComputeRankProgressPoints(1, 3));
            Assert.Equal(4, BlacksmithMath.ComputeRankProgressPoints(1, 4));
            Assert.True(BlacksmithMath.IsOverLevelEnhancement(1, 3));
            Assert.False(BlacksmithMath.IsOverLevelEnhancement(1, 2));

            // Rank-up requires BOTH points AND >= 3 over-level successes
            var mbp = new MiningBlacksmithProgressDto { BlacksmithRank = 1, RankEnhancePoints = 20, RankOverLevelSuccesses = 2 };
            Assert.False(BlacksmithMath.CanBlacksmithRankUp(mbp));
            mbp.RankOverLevelSuccesses = 3;
            Assert.True(BlacksmithMath.CanBlacksmithRankUp(mbp));

            // Gear stats with enhancement, great success, failure penalty, and gems
            var sword = new EquipmentInstanceDto
            {
                ItemId = "equip_iron_blade",
                AttackBonus = 25,
                DefenseBonus = 0,
                Durability = 100,
                MaxDurability = 100,
                EnhancementLevel = 2,
                GreatSuccessBonusPercent = 20,
                FailurePenaltyPercent = 5,
                IsEquipped = true,
                SocketedGemIds = { "gem_ruby", "gem_aquamarine" },
                RuneId = "rune_lifesteal"
            };
            var eff = CombatMath.GetEffectiveEquipmentStats(sword);
            Assert.True(eff.AttackBonus > 40);

            var agg = BlacksmithMath.ComputeEquippedGearAggregates(new[] { sword });
            Assert.True(agg.FishingLuckBonus >= 0.119f);
            Assert.True(agg.LifestealPercent >= 0.079f);
        }

        [Fact]
        public async Task MiningAndBlacksmith_EndToEndLoop_MinePickaxeGeodeForgeSocketDismantleAndEscrow_Work()
        {
            using var client = _fixture.CreateClient();
            string uname = "smith_" + Guid.NewGuid().ToString("N")[..8];
            var regRes = await client.PostAsJsonAsync("/api/auth/register", new AuthRegisterRequest
            {
                Username = uname,
                Password = "Password123!",
                DisplayName = "Master Forger"
            }, JsonOptions);
            regRes.EnsureSuccessStatusCode();
            var auth = await regRes.Content.ReadFromJsonAsync<AuthResponseDto>(JsonOptions);
            Assert.NotNull(auth);
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", auth.Token);

            // 1. Mining gold with Wood Pickaxe should be blocked (requires Iron)
            var lockedMineRes = await client.PostAsJsonAsync("/api/smithing/mine/strike", new MineStrikeV2Request
            {
                OreItemId = "ore_gold",
                HitSweetSpot = true,
                DepletedNode = true
            }, JsonOptions);
            Assert.Equal(HttpStatusCode.Forbidden, lockedMineRes.StatusCode);

            // 2. Mine Iron with Wood Pickaxe (sweet spot!)
            var ironMineRes = await client.PostAsJsonAsync("/api/smithing/mine/strike", new MineStrikeV2Request
            {
                OreItemId = "ore_iron",
                HitSweetSpot = true,
                DepletedNode = true
            }, JsonOptions);
            ironMineRes.EnsureSuccessStatusCode();
            var mineDto = await ironMineRes.Content.ReadFromJsonAsync<MineStrikeV2ResponseDto>(JsonOptions);
            Assert.True(mineDto.QuantityGained >= 2);
            Assert.Equal(1, mineDto.Profile.MiningBlacksmithProgress.TotalNodesMined);
            Assert.Equal(1, mineDto.Profile.MiningBlacksmithProgress.TotalSweetSpotHits);

            // 3. Grant M8 Starter Kit (Gold pickaxe, Geodes, 8 Gems, 6 Runes, Charms, Ores)
            var starterRes = await client.PostAsJsonAsync("/api/players/me/dev/grant-kit", new DevTestKitRequest
            {
                Kit = DevTestKitType.MiningBlacksmithStarterKit
            }, JsonOptions);
            starterRes.EnsureSuccessStatusCode();
            var profile = await starterRes.Content.ReadFromJsonAsync<PlayerProfileDto>(JsonOptions);
            Assert.Equal(PickaxeTier.Gold, profile.MiningBlacksmithProgress.EquippedPickaxeTier);

            // 4. Crack Geode & Claim Milestone #0 after unlocking minerals
            var crackRes = await client.PostAsJsonAsync("/api/smithing/geode/crack", new CrackGeodeRequest
            {
                GeodeItemId = "geode_rough",
                HammerAccuracy = 0.9f
            }, JsonOptions);
            crackRes.EnsureSuccessStatusCode();
            var crackDto = await crackRes.Content.ReadFromJsonAsync<CrackGeodeResponseDto>(JsonOptions);
            Assert.StartsWith("gem_", crackDto.GemItemId);
            Assert.Equal(1, crackDto.Profile.MiningBlacksmithProgress.TotalGeodesCracked);

            // 5. Blank Forge with Rune + Free Gem Socketing (Fishing Luck gem_aquamarine on Sword)
            var forgeRes = await client.PostAsJsonAsync("/api/smithing/forge", new ForgeV2Request
            {
                RecipeId = "recipe_iron_blade",
                HammerAccuracy = 0.92f,
                RuneItemId = "rune_lifesteal"
            }, JsonOptions);
            forgeRes.EnsureSuccessStatusCode();
            var forgeDto = await forgeRes.Content.ReadFromJsonAsync<ForgeV2ResponseDto>(JsonOptions);
            Assert.NotNull(forgeDto.CraftedEquipment);
            Assert.Equal("rune_lifesteal", forgeDto.CraftedEquipment.RuneId);
            Guid swordId = forgeDto.CraftedEquipment.Id;

            var socketRes1 = await client.PostAsJsonAsync("/api/smithing/gem/socket", new SocketGemRequest
            {
                EquipmentId = swordId,
                GemItemId = "gem_aquamarine"
            }, JsonOptions);
            socketRes1.EnsureSuccessStatusCode();
            var socketRes2 = await client.PostAsJsonAsync("/api/smithing/gem/socket", new SocketGemRequest
            {
                EquipmentId = swordId,
                GemItemId = "gem_ruby"
            }, JsonOptions);
            socketRes2.EnsureSuccessStatusCode();
            var afterGems = await socketRes2.Content.ReadFromJsonAsync<PlayerProfileDto>(JsonOptions);
            var gemmedSword = afterGems.Equipment.First(e => e.Id == swordId);
            Assert.Equal(2, gemmedSword.SocketedGemIds.Count);

            // 3rd gem rejected cleanly
            var socketRes3 = await client.PostAsJsonAsync("/api/smithing/gem/socket", new SocketGemRequest
            {
                EquipmentId = swordId,
                GemItemId = "gem_obsidian"
            }, JsonOptions);
            Assert.Equal(HttpStatusCode.Conflict, socketRes3.StatusCode);

            // 6. Dismantle returns all socketed gems + ores + gold
            int aquamarinesBefore = afterGems.Inventory.FirstOrDefault(i => i.ItemId == "gem_aquamarine")?.Quantity ?? 0;
            var dismantleRes = await client.PostAsJsonAsync("/api/smithing/dismantle", new DismantleEquipmentRequest
            {
                EquipmentId = swordId
            }, JsonOptions);
            dismantleRes.EnsureSuccessStatusCode();
            var dismantleDto = await dismantleRes.Content.ReadFromJsonAsync<DismantleEquipmentResponseDto>(JsonOptions);
            Assert.Equal(2, dismantleDto.RecoveredGemIds.Count);
            Assert.DoesNotContain(dismantleDto.Profile.Equipment, e => e.Id == swordId);
            int aquamarinesAfter = dismantleDto.Profile.Inventory.FirstOrDefault(i => i.ItemId == "gem_aquamarine")?.Quantity ?? 0;
            Assert.Equal(aquamarinesBefore + 1, aquamarinesAfter);

            // 7. Monster Drop (Boss -> guaranteed Rune)
            var dropRes = await client.PostAsJsonAsync("/api/smithing/monster/drop", new MonsterDropRequest
            {
                IsBoss = true,
                IsNightmare = true
            }, JsonOptions);
            dropRes.EnsureSuccessStatusCode();
            var dropDto = await dropRes.Content.ReadFromJsonAsync<MonsterDropResponseDto>(JsonOptions);
            Assert.StartsWith("rune_", dropDto.DroppedRuneId);

            // 8. Unlock Max M8 Kit -> verify Rank 5 & Claim Mineral Milestone #0..#2
            var maxRes = await client.PostAsJsonAsync("/api/players/me/dev/grant-kit", new DevTestKitRequest
            {
                Kit = DevTestKitType.MiningBlacksmithUnlockAllMax
            }, JsonOptions);
            maxRes.EnsureSuccessStatusCode();
            var maxProfile = await maxRes.Content.ReadFromJsonAsync<PlayerProfileDto>(JsonOptions);
            Assert.Equal(5, maxProfile.MiningBlacksmithProgress.MiningRank);
            Assert.Equal(5, maxProfile.MiningBlacksmithProgress.BlacksmithRank);
            Assert.Equal(PickaxeTier.Void, maxProfile.MiningBlacksmithProgress.EquippedPickaxeTier);

            var milestoneRes = await client.PostAsJsonAsync("/api/smithing/mineral-almanac/claim", new ClaimMineralMilestoneRequest
            {
                MilestoneIndex = 2
            }, JsonOptions);
            milestoneRes.EnsureSuccessStatusCode();
            var msDto = await milestoneRes.Content.ReadFromJsonAsync<ClaimMineralMilestoneResponseDto>(JsonOptions);
            Assert.Equal("mat_legendary_blank", msDto.BonusItemId);

            // 9. Forge Cross-Profession Legendary Weapon + Create Escrow for Legendary Weapon
            var legForgeRes = await client.PostAsJsonAsync("/api/smithing/forge", new ForgeV2Request
            {
                RecipeId = "recipe_legend_sunblade",
                HammerAccuracy = 0.95f,
                RuneItemId = "rune_crit_surge"
            }, JsonOptions);
            legForgeRes.EnsureSuccessStatusCode();
            var legDto = await legForgeRes.Content.ReadFromJsonAsync<ForgeV2ResponseDto>(JsonOptions);
            Assert.Equal("equip_legend_sunblade", legDto.CraftedEquipment.ItemId);
            Assert.Equal("rune_crit_surge", legDto.CraftedEquipment.RuneId);

            var escrowRes = await client.PostAsJsonAsync("/api/escrow", new CreateEscrowRequest
            {
                RecipeId = "recipe_legend_astral_staff",
                GoldFee = 200
            }, JsonOptions);
            Assert.Equal(HttpStatusCode.Created, escrowRes.StatusCode);
        }

        [Fact]
        public async Task EnhanceService_DeterministicProtectionShatterGemRecoveryAndRankUp_Work()
        {
            using var client = _fixture.CreateClient();
            var regRes = await client.PostAsJsonAsync("/api/auth/register", new AuthRegisterRequest
            {
                Username = "rngtest_" + Guid.NewGuid().ToString("N")[..8],
                Password = "Password123!",
                DisplayName = "RNG Smith"
            }, JsonOptions);
            regRes.EnsureSuccessStatusCode();
            var auth = await regRes.Content.ReadFromJsonAsync<AuthResponseDto>(JsonOptions);
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", auth.Token);

            var starter = await client.PostAsJsonAsync("/api/players/me/dev/grant-kit", new DevTestKitRequest
            {
                Kit = DevTestKitType.MiningBlacksmithStarterKit
            }, JsonOptions);
            starter.EnsureSuccessStatusCode();

            var forgeRes = await client.PostAsJsonAsync("/api/smithing/forge", new ForgeV2Request
            {
                RecipeId = "recipe_iron_blade",
                HammerAccuracy = 0.9f
            }, JsonOptions);
            forgeRes.EnsureSuccessStatusCode();
            var forged = await forgeRes.Content.ReadFromJsonAsync<ForgeV2ResponseDto>(JsonOptions);
            Guid eqId = forged.CraftedEquipment.Id;

            await client.PostAsJsonAsync("/api/smithing/gem/socket", new SocketGemRequest
            {
                EquipmentId = eqId,
                GemItemId = "gem_topaz"
            }, JsonOptions);

            async Task<ServiceResult<EnhanceEquipmentResponseDto>> CallEnhanceAsync(Guid targetEqId, float acc, bool useCharm, Func<double> rng)
            {
                using var callScope = _fixture.Services.CreateScope();
                var svc = callScope.ServiceProvider.GetRequiredService<MiningBlacksmithService>();
                return await svc.EnhanceEquipmentAsync(auth.Player.Id, new EnhanceEquipmentRequest
                {
                    EquipmentId = targetEqId,
                    HammerAccuracy = acc,
                    UseProtectionCharm = useCharm
                }, default, rng);
            }

            // Protected fail (rng = 0.99 -> fail) -> no stat penalty, failCount remains 0
            var protFail = await CallEnhanceAsync(eqId, 0.5f, true, () => 0.99);
            Assert.True(protFail.IsSuccess, protFail.Error?.Message);
            Assert.False(protFail.Value.Succeeded);
            Assert.True(protFail.Value.ProtectionUsed);
            Assert.False(protFail.Value.Shattered);
            Assert.Equal(0, protFail.Value.Equipment.FailCount);
            Assert.Equal(0, protFail.Value.Equipment.FailurePenaltyPercent);

            // 3 unprotected fails -> -5%, -10%, then shatter on 3rd fail returning gem_topaz
            for (int f = 1; f <= 3; f++)
            {
                var failRes = await CallEnhanceAsync(eqId, 0.2f, false, () => 0.99);
                Assert.True(failRes.IsSuccess, failRes.Error?.Message);
                Assert.False(failRes.Value.Succeeded);
                if (f < 3)
                {
                    Assert.False(failRes.Value.Shattered);
                    Assert.Equal(f, failRes.Value.Equipment.FailCount);
                    Assert.Equal(f * 5, failRes.Value.Equipment.FailurePenaltyPercent);
                }
                else
                {
                    Assert.True(failRes.Value.Shattered);
                    Assert.Contains("gem_topaz", failRes.Value.RecoveredGemIds);
                    Assert.Equal(1, failRes.Value.Profile.MiningBlacksmithProgress.TotalItemsShattered);
                }
            }

            // Top up ores & gold so 3 over-level enhancement runs have sufficient mats
            await client.PostAsJsonAsync("/api/players/me/gather", new GatherRequest { ItemId = "ore_iron", Quantity = 60, Profession = ProfessionType.Mining }, JsonOptions);
            await client.PostAsJsonAsync("/api/players/me/gather", new GatherRequest { ItemId = "ore_gold", Quantity = 30, Profession = ProfessionType.Mining }, JsonOptions);
            await client.PostAsJsonAsync("/api/players/me/gather", new GatherRequest { ItemId = "ore_coal", Quantity = 20, Profession = ProfessionType.Mining }, JsonOptions);
            await client.PostAsJsonAsync("/api/players/me/gather", new GatherRequest { ItemId = "crop_fiber", Quantity = 20, Profession = ProfessionType.Farming }, JsonOptions);

            // Deterministic rank-up test: forge another sword, enhance +1 -> +2 (+1 pt), +2 -> +3 (over +2pt), +3 -> +4 (over +4pt)
            // Repeat over-level crafts to reach >=20 pts & >=3 over-level successes and verify Rank 2 promotion!
            for (int run = 0; run < 3; run++)
            {
                var fRes = await client.PostAsJsonAsync("/api/smithing/forge", new ForgeV2Request { RecipeId = "recipe_iron_blade", HammerAccuracy = 0.9f }, JsonOptions);
                fRes.EnsureSuccessStatusCode();
                var fDto = await fRes.Content.ReadFromJsonAsync<ForgeV2ResponseDto>(JsonOptions);
                Guid sId = fDto.CraftedEquipment.Id;

                for (int step = 1; step <= 4; step++)
                {
                    var enhRes = await CallEnhanceAsync(sId, 0.95f, false, () => 0.01);
                    Assert.True(enhRes.IsSuccess, $"{enhRes.Error?.Code}: {enhRes.Error?.Message}");
                    Assert.True(enhRes.Value.Succeeded);
                }
            }

            var rankUpRes = await client.PostAsync("/api/smithing/blacksmith/rank-up", null);
            rankUpRes.EnsureSuccessStatusCode();
            var rankUpProfile = await rankUpRes.Content.ReadFromJsonAsync<PlayerProfileDto>(JsonOptions);
            Assert.Equal(2, rankUpProfile.MiningBlacksmithProgress.BlacksmithRank);
        }
    }
}

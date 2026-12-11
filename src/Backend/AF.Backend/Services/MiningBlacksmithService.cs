using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AF.Backend.Data;
using AF.Shared.Catalog;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Math;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace AF.Backend.Services
{
    public class MiningBlacksmithService
    {
        private readonly AFDbContext _db;
        private readonly TimeProvider _timeProvider;

        public MiningBlacksmithService(AFDbContext db, TimeProvider timeProvider)
        {
            _db = db;
            _timeProvider = timeProvider;
        }

        public async Task<ServiceResult<MineStrikeV2ResponseDto>> MineStrikeV2Async(
            Guid playerId,
            MineStrikeV2Request req,
            CancellationToken ct,
            Func<double> rng = null)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.OreItemId) || !GameCatalog.Items.TryGetValue(req.OreItemId, out var oreDef))
            {
                return ServiceResult<MineStrikeV2ResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_GATHER", "Valid oreItemId is required.");
            }

            rng ??= () => Random.Shared.NextDouble();

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<MineStrikeV2ResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var mbp = AuthAndPlayerService.DeserializeMiningBlacksmithProgress(player.MiningBlacksmithProgressJson);
            var reqPickaxe = MiningMath.GetRequiredPickaxeForOre(req.OreItemId);
            if (mbp.EquippedPickaxeTier < reqPickaxe)
            {
                return ServiceResult<MineStrikeV2ResponseDto>.Fail(
                    StatusCodes.Status403Forbidden,
                    "PICKAXE_TIER_REQUIRED",
                    $"Requires {reqPickaxe} pickaxe or higher to mine {req.OreItemId}.");
            }

            var miningProf = EnsureProfession(player, ProfessionType.Mining);
            var pickDef = GameCatalog.Pickaxes[mbp.EquippedPickaxeTier];
            var gearAgg = BlacksmithMath.ComputeEquippedGearAggregates(player.EquipmentInstances.Select(AuthAndPlayerService.MapEquipment));
            var elixirLife = CookingAlchemyMath.ComputeActiveElixirLifeSkillBonuses(
                AuthAndPlayerService.DeserializeActiveElixir(player.ActiveElixirJson, DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime)),
                DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime));
            double totalMiningDropBonus = gearAgg.MiningDropBonus + elixirLife.MiningDropRateBonus;

            int qty = 1 + (req.HitSweetSpot ? 1 : 0) + (pickDef.MineDamage >= 3 ? 1 : 0);
            if (req.OreItemId == "geode_rough" || req.OreItemId == "geode_crystal")
            {
                qty = req.DepletedNode ? 1 : 0;
            }

            if (qty > 0)
            {
                if (!DbInventoryHelper.CanAddItem(player.InventoryStacks, req.OreItemId, qty))
                {
                    return ServiceResult<MineStrikeV2ResponseDto>.Fail(StatusCodes.Status409Conflict, "INVENTORY_OVERFLOW", "Inventory stack quantity would exceed maximum limit.");
                }
                DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, req.OreItemId, qty);
            }

            DiscoverMineral(mbp, req.OreItemId);
            if (req.HitSweetSpot) mbp.TotalSweetSpotHits++;
            if (req.DepletedNode) mbp.TotalNodesMined++;

            string bonusId = string.Empty;
            int bonusQty = 0;
            double bonusChance = MiningMath.ComputeRareOreChance(miningProf.Level) + pickDef.RareBonus + totalMiningDropBonus + (req.HitSweetSpot ? 0.14 : 0.0);
            if (req.DepletedNode && rng() < bonusChance)
            {
                double geodeRoll = rng();
                double geodeChance = 0.45 + pickDef.GeodeBonus + totalMiningDropBonus * 0.5;
                if (geodeRoll < geodeChance)
                {
                    bonusId = mbp.EquippedPickaxeTier >= PickaxeTier.Mythril && rng() < 0.35
                        ? "geode_crystal"
                        : "geode_rough";
                }
                else
                {
                    bonusId = mbp.EquippedPickaxeTier >= PickaxeTier.Mythril && rng() < 0.40
                        ? "ore_ancient_crystal"
                        : (req.OreItemId == "ore_mythril" ? "ore_gold" : "ore_mythril");
                }

                bonusQty = 1;
                if (DbInventoryHelper.CanAddItem(player.InventoryStacks, bonusId, bonusQty))
                {
                    DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, bonusId, bonusQty);
                    DiscoverMineral(mbp, bonusId);
                }
                else
                {
                    bonusId = string.Empty;
                    bonusQty = 0;
                }
            }

            int xp = 12 + (req.HitSweetSpot ? 10 : 0) + (req.DepletedNode ? 14 : 0) + (oreDef.SellPrice >= 90 ? 12 : 0);
            DbInventoryHelper.AddProfessionXp(miningProf, xp);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            player.MiningBlacksmithProgressJson = JsonSerializer.Serialize(mbp, BackendJsonOptions.Default);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<MineStrikeV2ResponseDto>.Ok(new MineStrikeV2ResponseDto
            {
                OreItemId = req.OreItemId,
                QuantityGained = qty,
                BonusItemId = bonusId,
                BonusQuantity = bonusQty,
                XpGained = xp,
                HitSweetSpot = req.HitSweetSpot,
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<PlayerProfileDto>> CraftPickaxeAsync(Guid playerId, PickaxeCraftRequest req, CancellationToken ct)
        {
            if (req == null || !GameCatalog.Pickaxes.TryGetValue(req.Tier, out var pickDef))
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_REQUEST", "Valid pickaxe tier is required.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var mbp = AuthAndPlayerService.DeserializeMiningBlacksmithProgress(player.MiningBlacksmithProgressJson);
            if (mbp.UnlockedPickaxeTiers.Contains(pickDef.Tier))
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status409Conflict, "PICKAXE_ALREADY_OWNED", "You already own this pickaxe.");
            }

            if (mbp.MiningRank < pickDef.RequiredMiningRank)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status403Forbidden, "MINING_RANK_REQUIRED", $"Requires Mining Rank {pickDef.RequiredMiningRank}.");
            }

            if (player.Gold < pickDef.GoldCost)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_GOLD", "Insufficient gold to forge pickaxe.");
            }

            foreach (var ing in pickDef.Ingredients)
            {
                if (!DbInventoryHelper.TryConsumeItem(player.InventoryStacks, ing.ItemId, ing.Quantity))
                {
                    return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_MATERIALS", $"Insufficient {ing.ItemId} to craft pickaxe.");
                }
            }

            player.Gold -= pickDef.GoldCost;
            mbp.UnlockedPickaxeTiers.Add(pickDef.Tier);
            mbp.EquippedPickaxeTier = pickDef.Tier;

            var miningProf = EnsureProfession(player, ProfessionType.Mining);
            DbInventoryHelper.AddProfessionXp(miningProf, 45);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            player.MiningBlacksmithProgressJson = JsonSerializer.Serialize(mbp, BackendJsonOptions.Default);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<PlayerProfileDto>.Ok(AuthAndPlayerService.MapProfile(player, now));
        }

        public async Task<ServiceResult<PlayerProfileDto>> EquipPickaxeAsync(Guid playerId, PickaxeEquipRequest req, CancellationToken ct)
        {
            if (req == null || !Enum.IsDefined(typeof(PickaxeTier), req.Tier))
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_REQUEST", "Valid pickaxe tier is required.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var mbp = AuthAndPlayerService.DeserializeMiningBlacksmithProgress(player.MiningBlacksmithProgressJson);
            if (!mbp.UnlockedPickaxeTiers.Contains(req.Tier))
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status403Forbidden, "PICKAXE_NOT_OWNED", "You do not own this pickaxe.");
            }

            mbp.EquippedPickaxeTier = req.Tier;
            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            player.MiningBlacksmithProgressJson = JsonSerializer.Serialize(mbp, BackendJsonOptions.Default);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<PlayerProfileDto>.Ok(AuthAndPlayerService.MapProfile(player, now));
        }

        public async Task<ServiceResult<PlayerProfileDto>> MiningRankUpAsync(Guid playerId, CancellationToken ct)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var mbp = AuthAndPlayerService.DeserializeMiningBlacksmithProgress(player.MiningBlacksmithProgressJson);
            if (!MiningMath.CanMiningRankUp(mbp))
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status409Conflict, "RANK_CONDITIONS_NOT_MET", "Mining rank-up conditions are not met yet.");
            }

            mbp.MiningRank = Math.Min(5, mbp.MiningRank + 1);
            var miningProf = EnsureProfession(player, ProfessionType.Mining);
            DbInventoryHelper.AddProfessionXp(miningProf, 90);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            player.MiningBlacksmithProgressJson = JsonSerializer.Serialize(mbp, BackendJsonOptions.Default);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<PlayerProfileDto>.Ok(AuthAndPlayerService.MapProfile(player, now));
        }

        public async Task<ServiceResult<CrackGeodeResponseDto>> CrackGeodeAsync(
            Guid playerId,
            CrackGeodeRequest req,
            CancellationToken ct,
            Func<double> rng = null)
        {
            if (req == null || (req.GeodeItemId != "geode_rough" && req.GeodeItemId != "geode_crystal"))
            {
                return ServiceResult<CrackGeodeResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_GEODE", "Valid geodeItemId (geode_rough or geode_crystal) is required.");
            }

            rng ??= () => Random.Shared.NextDouble();
            float acc = float.IsFinite(req.HammerAccuracy) ? Math.Clamp(req.HammerAccuracy, 0f, 1f) : 0.5f;

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<CrackGeodeResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            if (!DbInventoryHelper.TryConsumeItem(player.InventoryStacks, req.GeodeItemId, 1))
            {
                return ServiceResult<CrackGeodeResponseDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_MATERIALS", $"Insufficient {req.GeodeItemId} to crack.");
            }

            var mbp = AuthAndPlayerService.DeserializeMiningBlacksmithProgress(player.MiningBlacksmithProgressJson);
            var loot = MiningMath.RollGeodeLoot(req.GeodeItemId, acc, rng);

            DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, loot.GemItemId, 1);
            if (!string.IsNullOrEmpty(loot.BonusItemId) && loot.BonusQuantity > 0)
            {
                DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, loot.BonusItemId, loot.BonusQuantity);
                DiscoverMineral(mbp, loot.BonusItemId);
            }

            bool isNew = !mbp.DiscoveredMineralIds.Contains(loot.GemItemId);
            DiscoverMineral(mbp, req.GeodeItemId);
            DiscoverMineral(mbp, loot.GemItemId);
            mbp.TotalGeodesCracked++;

            var miningProf = EnsureProfession(player, ProfessionType.Mining);
            DbInventoryHelper.AddProfessionXp(miningProf, 25);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            player.MiningBlacksmithProgressJson = JsonSerializer.Serialize(mbp, BackendJsonOptions.Default);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<CrackGeodeResponseDto>.Ok(new CrackGeodeResponseDto
            {
                GemItemId = loot.GemItemId,
                BonusItemId = loot.BonusItemId,
                BonusQuantity = loot.BonusQuantity,
                IsNewDiscovery = isNew,
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<ClaimMineralMilestoneResponseDto>> ClaimMineralMilestoneAsync(
            Guid playerId,
            ClaimMineralMilestoneRequest req,
            CancellationToken ct)
        {
            if (req == null)
            {
                return ServiceResult<ClaimMineralMilestoneResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_REQUEST", "Milestone index is required.");
            }

            var milestones = MiningMath.GetMineralMilestones();
            if (req.MilestoneIndex < 0 || req.MilestoneIndex >= milestones.Length)
            {
                return ServiceResult<ClaimMineralMilestoneResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_REQUEST", "Milestone index out of range.");
            }

            var m = milestones[req.MilestoneIndex];

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<ClaimMineralMilestoneResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var mbp = AuthAndPlayerService.DeserializeMiningBlacksmithProgress(player.MiningBlacksmithProgressJson);
            if (mbp.ClaimedMineralMilestones.Contains(req.MilestoneIndex))
            {
                return ServiceResult<ClaimMineralMilestoneResponseDto>.Fail(StatusCodes.Status409Conflict, "MINERAL_MILESTONE_CLAIMED", "Mineral Almanac milestone already claimed.");
            }

            if (mbp.DiscoveredMineralIds.Count < m.RequiredMinerals)
            {
                return ServiceResult<ClaimMineralMilestoneResponseDto>.Fail(StatusCodes.Status409Conflict, "MINERAL_MILESTONE_LOCKED", $"Discover {m.RequiredMinerals} minerals first.");
            }

            mbp.ClaimedMineralMilestones.Add(req.MilestoneIndex);
            player.Gold += m.GoldReward;
            DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, m.BonusItemId, m.BonusQty);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            player.MiningBlacksmithProgressJson = JsonSerializer.Serialize(mbp, BackendJsonOptions.Default);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<ClaimMineralMilestoneResponseDto>.Ok(new ClaimMineralMilestoneResponseDto
            {
                MilestoneIndex = req.MilestoneIndex,
                GoldReward = m.GoldReward,
                BonusItemId = m.BonusItemId,
                BonusQuantity = m.BonusQty,
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<ForgeV2ResponseDto>> ForgeV2Async(
            Guid playerId,
            ForgeV2Request req,
            CancellationToken ct,
            Func<double> rng = null)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.RecipeId) ||
                !GameCatalog.Recipes.TryGetValue(req.RecipeId, out var recipe) ||
                recipe.Profession != ProfessionType.Blacksmithing)
            {
                return ServiceResult<ForgeV2ResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_RECIPE", "Valid Blacksmithing recipeId is required.");
            }

            if (!GameCatalog.Items.TryGetValue(recipe.OutputItemId, out var outputItem))
            {
                return ServiceResult<ForgeV2ResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_ITEM", "Recipe output item not found.");
            }

            bool hasRune = !string.IsNullOrWhiteSpace(req.RuneItemId);
            if (hasRune && (outputItem.Category != ItemCategory.Equipment || !GameCatalog.Runes.ContainsKey(req.RuneItemId)))
            {
                return ServiceResult<ForgeV2ResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_RUNE", "Invalid rune, or runes can only be imbued on equipment forged from blanks.");
            }

            rng ??= () => Random.Shared.NextDouble();
            float acc = float.IsFinite(req.HammerAccuracy) ? Math.Clamp(req.HammerAccuracy, 0f, 1f) : 0.5f;

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<ForgeV2ResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var bsProf = EnsureProfession(player, ProfessionType.Blacksmithing);
            if (bsProf.Level < recipe.RequiredLevel)
            {
                return ServiceResult<ForgeV2ResponseDto>.Fail(StatusCodes.Status403Forbidden, "RECIPE_LEVEL_LOCKED", $"Blacksmithing level {recipe.RequiredLevel} required.");
            }

            foreach (var ing in recipe.Ingredients)
            {
                if (!DbInventoryHelper.TryConsumeItem(player.InventoryStacks, ing.ItemId, ing.Quantity))
                {
                    return ServiceResult<ForgeV2ResponseDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_MATERIALS", $"Insufficient {ing.ItemId} to forge {recipe.Name}.");
                }
            }

            if (hasRune && !DbInventoryHelper.TryConsumeItem(player.InventoryStacks, req.RuneItemId, 1))
            {
                return ServiceResult<ForgeV2ResponseDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_MATERIALS", $"Insufficient {req.RuneItemId} rune.");
            }

            var mbp = AuthAndPlayerService.DeserializeMiningBlacksmithProgress(player.MiningBlacksmithProgressJson);
            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);

            EquipmentInstanceEntity craftedEq = null;
            string stackItemId = string.Empty;
            int stackQty = 0;
            bool wasGreat = false;
            int greatPct = 0;

            if (outputItem.Category == ItemCategory.Equipment)
            {
                var stats = BlacksmithMath.ComputeForgedStatsV2(outputItem, bsProf.Level, mbp.BlacksmithRank, acc, rng);
                wasGreat = stats.WasGreatSuccess;
                greatPct = stats.GreatBonusPercent;
                if (wasGreat) mbp.TotalGreatSuccesses++;

                craftedEq = new EquipmentInstanceEntity
                {
                    Id = Guid.NewGuid(),
                    OwnerPlayerId = player.Id,
                    ItemId = outputItem.Id,
                    QualityTier = stats.Tier,
                    AttackBonus = stats.AttackBonus,
                    DefenseBonus = stats.DefenseBonus,
                    Durability = stats.MaxDurability,
                    MaxDurability = stats.MaxDurability,
                    IsEquipped = false,
                    EquippedSlot = EquippedSlotKind.None,
                    CrafterPlayerId = player.Id,
                    CrafterName = player.DisplayName,
                    CraftedAtUtc = now,
                    GreatSuccessBonusPercent = greatPct,
                    RuneId = hasRune ? req.RuneItemId : string.Empty,
                    SocketedGemsJson = "[]"
                };
                player.EquipmentInstances.Add(craftedEq);
                _db.EquipmentInstances.Add(craftedEq);
            }
            else
            {
                if (!DbInventoryHelper.CanAddItem(player.InventoryStacks, outputItem.Id, recipe.OutputQuantity))
                {
                    return ServiceResult<ForgeV2ResponseDto>.Fail(StatusCodes.Status409Conflict, "INVENTORY_OVERFLOW", "Inventory stack quantity would exceed maximum limit.");
                }
                DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, outputItem.Id, recipe.OutputQuantity);
                stackItemId = outputItem.Id;
                stackQty = recipe.OutputQuantity;
            }

            DbInventoryHelper.AddProfessionXp(bsProf, recipe.XpReward);
            player.MiningBlacksmithProgressJson = JsonSerializer.Serialize(mbp, BackendJsonOptions.Default);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<ForgeV2ResponseDto>.Ok(new ForgeV2ResponseDto
            {
                CraftedEquipment = craftedEq != null ? AuthAndPlayerService.MapEquipment(craftedEq) : null,
                CraftedStackItemId = stackItemId,
                CraftedStackQuantity = stackQty,
                WasGreatSuccess = wasGreat,
                GreatSuccessBonusPercent = greatPct,
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<EnhanceEquipmentResponseDto>> EnhanceEquipmentAsync(
            Guid playerId,
            EnhanceEquipmentRequest req,
            CancellationToken ct,
            Func<double> rng = null)
        {
            if (req == null || req.EquipmentId == Guid.Empty)
            {
                return ServiceResult<EnhanceEquipmentResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_REQUEST", "Valid equipmentId is required.");
            }

            rng ??= () => Random.Shared.NextDouble();
            float acc = float.IsFinite(req.HammerAccuracy) ? Math.Clamp(req.HammerAccuracy, 0f, 1f) : 0.5f;

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<EnhanceEquipmentResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var eq = player.EquipmentInstances.FirstOrDefault(e => e.Id == req.EquipmentId);
            if (eq == null)
            {
                return ServiceResult<EnhanceEquipmentResponseDto>.Fail(StatusCodes.Status404NotFound, "EQUIPMENT_NOT_FOUND", "Equipment instance not found.");
            }

            if (eq.EnhancementLevel >= BlacksmithMath.MaxEnhancementLevel)
            {
                return ServiceResult<EnhanceEquipmentResponseDto>.Fail(StatusCodes.Status409Conflict, "MAX_ENHANCE_REACHED", "Equipment is already at maximum enhancement level (+10).");
            }

            int targetLevel = eq.EnhancementLevel + 1;
            var cost = BlacksmithMath.ComputeEnhanceCost(targetLevel);
            if (player.Gold < cost.GoldCost)
            {
                return ServiceResult<EnhanceEquipmentResponseDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_GOLD", "Insufficient gold for enhancement.");
            }

            if (!DbInventoryHelper.TryConsumeItem(player.InventoryStacks, cost.OreItemId, cost.OreQuantity))
            {
                return ServiceResult<EnhanceEquipmentResponseDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_MATERIALS", $"Insufficient {cost.OreItemId} for enhancement.");
            }

            if (req.UseProtectionCharm && !DbInventoryHelper.TryConsumeItem(player.InventoryStacks, "charm_forge_protection", 1))
            {
                return ServiceResult<EnhanceEquipmentResponseDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_MATERIALS", "Insufficient charm_forge_protection.");
            }

            player.Gold -= cost.GoldCost;

            var mbp = AuthAndPlayerService.DeserializeMiningBlacksmithProgress(player.MiningBlacksmithProgressJson);
            var bsProf = EnsureProfession(player, ProfessionType.Blacksmithing);
            var enhanceNow = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            var enhanceElixir = CookingAlchemyMath.ComputeActiveElixirLifeSkillBonuses(
                AuthAndPlayerService.DeserializeActiveElixir(player.ActiveElixirJson, enhanceNow),
                enhanceNow);
            float baseTotalChance = BlacksmithMath.ComputeTotalEnhanceSuccessChance(mbp.BlacksmithRank, targetLevel, acc);
            float effectiveChance = baseTotalChance >= 1.0f
                ? 1.0f
                : Math.Min(0.98f, baseTotalChance + enhanceElixir.ForgeSuccessBonus);

            bool succeeded = rng() < effectiveChance;
            bool greatSuccess = false;
            int greatBonusPct = 0;
            bool shattered = false;
            int pointsEarned = 0;
            bool wasOverLevel = false;
            var recoveredGems = new List<string>();

            if (succeeded)
            {
                eq.EnhancementLevel = targetLevel;
                mbp.TotalEnhancedSuccesses++;

                pointsEarned = BlacksmithMath.ComputeRankProgressPoints(mbp.BlacksmithRank, targetLevel);
                wasOverLevel = BlacksmithMath.IsOverLevelEnhancement(mbp.BlacksmithRank, targetLevel);
                mbp.RankEnhancePoints += pointsEarned;
                if (wasOverLevel)
                {
                    mbp.RankOverLevelSuccesses++;
                }

                if (rng() < BlacksmithMath.ComputeGreatSuccessChance(mbp.BlacksmithRank, acc))
                {
                    greatSuccess = true;
                    greatBonusPct = BlacksmithMath.RollGreatSuccessBonusPercent(acc, rng);
                    eq.GreatSuccessBonusPercent += greatBonusPct;
                    mbp.TotalGreatSuccesses++;
                }

                DbInventoryHelper.AddProfessionXp(bsProf, 25 + targetLevel * 8 + (wasOverLevel ? 20 : 0));
            }
            else if (!req.UseProtectionCharm)
            {
                eq.FailCount++;
                eq.FailurePenaltyPercent = Math.Min(45, eq.FailurePenaltyPercent + BlacksmithMath.FailStatPenaltyPercent);
                DbInventoryHelper.AddProfessionXp(bsProf, 10);

                if (eq.FailCount >= BlacksmithMath.MaxUnprotectedFailsBeforeShatter)
                {
                    shattered = true;
                    mbp.TotalItemsShattered++;
                    var dtoEq = AuthAndPlayerService.MapEquipment(eq);
                    foreach (var gemId in dtoEq.SocketedGemIds)
                    {
                        DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, gemId, 1);
                        recoveredGems.Add(gemId);
                    }
                    player.EquipmentInstances.Remove(eq);
                    _db.EquipmentInstances.Remove(eq);
                }
            }
            else
            {
                DbInventoryHelper.AddProfessionXp(bsProf, 12);
            }

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            player.MiningBlacksmithProgressJson = JsonSerializer.Serialize(mbp, BackendJsonOptions.Default);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<EnhanceEquipmentResponseDto>.Ok(new EnhanceEquipmentResponseDto
            {
                Succeeded = succeeded,
                GreatSuccess = greatSuccess,
                GreatSuccessBonusPercent = greatBonusPct,
                Shattered = shattered,
                ProtectionUsed = req.UseProtectionCharm,
                PointsEarned = pointsEarned,
                WasOverLevel = wasOverLevel,
                EffectiveSuccessRate = effectiveChance,
                RecoveredGemIds = recoveredGems,
                Equipment = shattered ? null : AuthAndPlayerService.MapEquipment(eq),
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<PlayerProfileDto>> BlacksmithRankUpAsync(Guid playerId, CancellationToken ct)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var mbp = AuthAndPlayerService.DeserializeMiningBlacksmithProgress(player.MiningBlacksmithProgressJson);
            if (!BlacksmithMath.CanBlacksmithRankUp(mbp))
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status409Conflict, "RANK_CONDITIONS_NOT_MET", "Blacksmith rank-up requirements (Points and >=3 Over-level Crafts) are not met.");
            }

            int reqPts = BlacksmithMath.GetRequiredPointsForNextRank(mbp.BlacksmithRank);
            mbp.RankEnhancePoints = Math.Max(0, mbp.RankEnhancePoints - reqPts);
            mbp.RankOverLevelSuccesses = 0;
            mbp.BlacksmithRank = Math.Min(5, mbp.BlacksmithRank + 1);

            var bsProf = EnsureProfession(player, ProfessionType.Blacksmithing);
            DbInventoryHelper.AddProfessionXp(bsProf, 110);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            player.MiningBlacksmithProgressJson = JsonSerializer.Serialize(mbp, BackendJsonOptions.Default);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<PlayerProfileDto>.Ok(AuthAndPlayerService.MapProfile(player, now));
        }

        public async Task<ServiceResult<PlayerProfileDto>> SocketGemAsync(Guid playerId, SocketGemRequest req, CancellationToken ct)
        {
            if (req == null || req.EquipmentId == Guid.Empty || string.IsNullOrWhiteSpace(req.GemItemId) || !GameCatalog.Gems.ContainsKey(req.GemItemId))
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_GEM", "Valid equipmentId and gemItemId are required.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var eq = player.EquipmentInstances.FirstOrDefault(e => e.Id == req.EquipmentId);
            if (eq == null)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status404NotFound, "EQUIPMENT_NOT_FOUND", "Equipment instance not found.");
            }

            var mapped = AuthAndPlayerService.MapEquipment(eq);
            if (mapped.SocketedGemIds.Count >= BlacksmithMath.MaxGemSlots)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status409Conflict, "GEM_SLOTS_FULL", "Equipment gem slots are full (max 2). Dismantle to recover gems.");
            }

            if (!DbInventoryHelper.TryConsumeItem(player.InventoryStacks, req.GemItemId, 1))
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_MATERIALS", $"Insufficient {req.GemItemId} in inventory.");
            }

            mapped.SocketedGemIds.Add(req.GemItemId);
            eq.SocketedGemsJson = JsonSerializer.Serialize(mapped.SocketedGemIds, BackendJsonOptions.Default);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<PlayerProfileDto>.Ok(AuthAndPlayerService.MapProfile(player, now));
        }

        public async Task<ServiceResult<PlayerProfileDto>> RepairEquipmentAsync(Guid playerId, RepairEquipmentRequest req, CancellationToken ct)
        {
            if (req == null || req.EquipmentId == Guid.Empty)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_REQUEST", "Valid equipmentId is required.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var eq = player.EquipmentInstances.FirstOrDefault(e => e.Id == req.EquipmentId);
            if (eq == null)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status404NotFound, "EQUIPMENT_NOT_FOUND", "Equipment instance not found.");
            }

            if (eq.Durability >= eq.MaxDurability)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status409Conflict, "ALREADY_FULL_DURABILITY", "Equipment is already at full durability.");
            }

            var cost = BlacksmithMath.ComputeRepairCost(AuthAndPlayerService.MapEquipment(eq));
            if (player.Gold < cost.GoldCost)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_GOLD", "Insufficient gold for repair.");
            }

            if (cost.OreQuantity > 0 && !DbInventoryHelper.TryConsumeItem(player.InventoryStacks, cost.OreItemId, cost.OreQuantity))
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_MATERIALS", $"Insufficient {cost.OreItemId} for repair.");
            }

            player.Gold -= cost.GoldCost;
            eq.Durability = eq.MaxDurability;

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<PlayerProfileDto>.Ok(AuthAndPlayerService.MapProfile(player, now));
        }

        public async Task<ServiceResult<DismantleEquipmentResponseDto>> DismantleEquipmentAsync(Guid playerId, DismantleEquipmentRequest req, CancellationToken ct)
        {
            if (req == null || req.EquipmentId == Guid.Empty)
            {
                return ServiceResult<DismantleEquipmentResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_REQUEST", "Valid equipmentId is required.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<DismantleEquipmentResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var eq = player.EquipmentInstances.FirstOrDefault(e => e.Id == req.EquipmentId);
            if (eq == null)
            {
                return ServiceResult<DismantleEquipmentResponseDto>.Fail(StatusCodes.Status404NotFound, "EQUIPMENT_NOT_FOUND", "Equipment instance not found.");
            }

            var dtoEq = AuthAndPlayerService.MapEquipment(eq);
            var yield = BlacksmithMath.ComputeDismantleYield(dtoEq);
            var recoveredGems = new List<string>();

            foreach (var gemId in dtoEq.SocketedGemIds)
            {
                DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, gemId, 1);
                recoveredGems.Add(gemId);
            }

            foreach (var mat in yield.SalvagedMaterials)
            {
                DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, mat.ItemId, mat.Quantity);
            }

            player.Gold += yield.GoldReward;
            player.EquipmentInstances.Remove(eq);
            _db.EquipmentInstances.Remove(eq);

            var bsProf = EnsureProfession(player, ProfessionType.Blacksmithing);
            DbInventoryHelper.AddProfessionXp(bsProf, 15);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<DismantleEquipmentResponseDto>.Ok(new DismantleEquipmentResponseDto
            {
                RecoveredGemIds = recoveredGems,
                SalvagedMaterials = yield.SalvagedMaterials,
                GoldRecovered = yield.GoldReward,
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<PlayerProfileDto>> BuyProtectionCharmAsync(Guid playerId, BuyProtectionCharmRequest req, CancellationToken ct)
        {
            int qty = req != null ? req.Quantity : 1;
            if (qty <= 0 || qty > 100)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_QUANTITY", "Quantity must be between 1 and 100.");
            }

            long totalCost = GameCatalog.Items["charm_forge_protection"].BuyPrice * (long)qty;

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            if (player.Gold < totalCost)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_GOLD", "Insufficient gold.");
            }

            if (!DbInventoryHelper.CanAddItem(player.InventoryStacks, "charm_forge_protection", qty))
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status409Conflict, "INVENTORY_OVERFLOW", "Inventory stack limit reached.");
            }

            player.Gold -= totalCost;
            DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, "charm_forge_protection", qty);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<PlayerProfileDto>.Ok(AuthAndPlayerService.MapProfile(player, now));
        }

        public async Task<ServiceResult<MonsterDropResponseDto>> ClaimMonsterDropAsync(
            Guid playerId,
            MonsterDropRequest req,
            CancellationToken ct,
            Func<double> rng = null)
        {
            req ??= new MonsterDropRequest();
            rng ??= () => Random.Shared.NextDouble();

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<MonsterDropResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var loot = MiningMath.RollMonsterLoot(req.IsBoss, req.IsNightmare, rng);
            if (!string.IsNullOrEmpty(loot.DroppedRuneId))
            {
                DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, loot.DroppedRuneId, 1);
            }

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            EquipmentInstanceEntity droppedEq = null;
            if (!string.IsNullOrEmpty(loot.DroppedWeaponId) && GameCatalog.Items.TryGetValue(loot.DroppedWeaponId, out var wDef))
            {
                var stats = CraftingMath.ComputeCraftedStats(wDef, req.IsBoss ? 7 : 4);
                droppedEq = new EquipmentInstanceEntity
                {
                    Id = Guid.NewGuid(),
                    OwnerPlayerId = player.Id,
                    ItemId = wDef.Id,
                    QualityTier = stats.Tier,
                    AttackBonus = stats.AttackBonus,
                    DefenseBonus = stats.DefenseBonus,
                    Durability = stats.MaxDurability,
                    MaxDurability = stats.MaxDurability,
                    IsEquipped = false,
                    EquippedSlot = EquippedSlotKind.None,
                    CrafterPlayerId = Guid.Empty,
                    CrafterName = req.IsBoss ? "Ancient Sentinel" : "Shrine Guard",
                    CraftedAtUtc = now,
                    RuneId = loot.DroppedRuneId,
                    SocketedGemsJson = "[]",
                    IsMonsterDrop = true
                };
                player.EquipmentInstances.Add(droppedEq);
                _db.EquipmentInstances.Add(droppedEq);
            }

            var warriorProf = EnsureProfession(player, ProfessionType.Warrior);
            DbInventoryHelper.AddProfessionXp(warriorProf, req.IsBoss ? 55 : 22);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<MonsterDropResponseDto>.Ok(new MonsterDropResponseDto
            {
                DroppedRuneId = loot.DroppedRuneId,
                DroppedWeapon = droppedEq != null ? AuthAndPlayerService.MapEquipment(droppedEq) : null,
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        private async Task<PlayerEntity> LoadLockedPlayerAsync(Guid playerId, CancellationToken ct)
        {
            var player = await DbInventoryHelper.LockPlayerAsync(_db, playerId, ct);
            if (player == null) return null;

            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.EquipmentInstances).LoadAsync(ct);
            return player;
        }

        private PlayerProfessionEntity EnsureProfession(PlayerEntity player, ProfessionType profType)
        {
            var prof = player.Professions.FirstOrDefault(p => p.ProfessionType == profType);
            if (prof == null)
            {
                prof = new PlayerProfessionEntity
                {
                    PlayerId = player.Id,
                    ProfessionType = profType,
                    Xp = 0,
                    Level = 1
                };
                player.Professions.Add(prof);
                _db.PlayerProfessions.Add(prof);
            }
            return prof;
        }

        private static void DiscoverMineral(MiningBlacksmithProgressDto mbp, string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || !GameCatalog.Minerals.ContainsKey(itemId)) return;
            if (!mbp.DiscoveredMineralIds.Contains(itemId))
            {
                mbp.DiscoveredMineralIds.Add(itemId);
            }
        }
    }
}

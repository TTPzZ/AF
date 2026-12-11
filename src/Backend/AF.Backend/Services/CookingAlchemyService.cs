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
    public class CookingAlchemyService
    {
        private readonly AFDbContext _db;
        private readonly TimeProvider _timeProvider;

        public CookingAlchemyService(AFDbContext db, TimeProvider timeProvider)
        {
            _db = db;
            _timeProvider = timeProvider;
        }

        public async Task<ServiceResult<CookCraftV2ResponseDto>> CraftV2Async(Guid playerId, CookCraftV2Request req, CancellationToken ct)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.RecipeId))
            {
                return ServiceResult<CookCraftV2ResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_RECIPE", "Valid recipeId is required.");
            }

            if (!GameCatalog.Recipes.TryGetValue(req.RecipeId, out var recipe) || recipe.Profession != ProfessionType.CookingAlchemy)
            {
                return ServiceResult<CookCraftV2ResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_RECIPE", "Unknown Cooking/Alchemy recipe.");
            }

            if (!GameCatalog.Items.TryGetValue(recipe.OutputItemId, out var outItem))
            {
                return ServiceResult<CookCraftV2ResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_ITEM", "Recipe output item not found.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<CookCraftV2ResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var progress = AuthAndPlayerService.DeserializeCookingAlchemyProgress(player.CookingAlchemyProgressJson);
            var cookProf = EnsureProfession(player, ProfessionType.CookingAlchemy);

            int reqRank = CookingAlchemyMath.GetRequiredCookingRankForRecipe(recipe.Id);
            if (progress.Rank < reqRank)
            {
                return ServiceResult<CookCraftV2ResponseDto>.Fail(StatusCodes.Status403Forbidden, "COOK_RANK_REQUIRED", $"Requires Chef & Alchemist Rank {reqRank}.");
            }

            if (cookProf.Level < recipe.RequiredLevel)
            {
                return ServiceResult<CookCraftV2ResponseDto>.Fail(StatusCodes.Status403Forbidden, "RECIPE_LEVEL_LOCKED", $"Requires Cooking & Alchemy level {recipe.RequiredLevel}.");
            }

            if (req.UseQuickCraft && !CookingAlchemyMath.CanQuickCraft(progress, recipe.Id))
            {
                return ServiceResult<CookCraftV2ResponseDto>.Fail(StatusCodes.Status403Forbidden, "QUICK_CRAFT_LOCKED", "Quick craft requires 3 crafts or Rank 4.");
            }

            foreach (var ing in recipe.Ingredients)
            {
                if (!DbInventoryHelper.TryConsumeItemOrQualityVariant(player.InventoryStacks, ing.ItemId, ing.Quantity))
                {
                    // TryConsumeItemOrQualityVariant consumes in-place if present; check failed means rollback tx and fail
                    return ServiceResult<CookCraftV2ResponseDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_MATERIALS", $"Insufficient {ing.ItemId}.");
                }
            }

            bool isConsumableOrElixir = outItem.Category == ItemCategory.Consumable || outItem.Category == ItemCategory.Elixir;
            bool consumeNow = isConsumableOrElixir && req.ConsumeImmediately;
            if (!consumeNow && !DbInventoryHelper.CanAddItem(player.InventoryStacks, outItem.Id, recipe.OutputQuantity))
            {
                return ServiceResult<CookCraftV2ResponseDto>.Fail(StatusCodes.Status409Conflict, "INVENTORY_OVERFLOW", "Inventory stack quantity would exceed maximum limit.");
            }

            CookingQuality quality = req.UseQuickCraft
                ? CookingAlchemyMath.EvaluateQuickCraftQuality(progress.Rank)
                : CookingAlchemyMath.EvaluateMinigameQuality(req.TimingAccuracy, progress.Rank);

            if (outItem.Category == ItemCategory.Bait)
            {
                quality = CookingQuality.Normal;
            }

            int xp = recipe.XpReward + (quality == CookingQuality.Masterpiece ? 20 : (quality == CookingQuality.Delicious ? 8 : 0));
            DbInventoryHelper.AddProfessionXp(cookProf, xp);

            progress.TotalCraftedCount++;
            if (quality == CookingQuality.Masterpiece)
            {
                progress.MasterpieceCount++;
            }
            CookingAlchemyMath.IncrementRecipeCraftCount(progress, recipe.Id, 1);

            bool isNewDiscovery = false;
            if (GameCatalog.CulinaryAlmanac.Any(a => a.RecipeId == recipe.Id) && !progress.DiscoveredRecipeIds.Contains(recipe.Id))
            {
                progress.DiscoveredRecipeIds.Add(recipe.Id);
                isNewDiscovery = true;
            }

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            bool hasPassive = CookingAlchemyMath.HasAlmanacDurationPassive(progress);

            if (consumeNow)
            {
                ApplyConsumableToPlayer(player, outItem, quality, hasPassive, now);
            }
            else
            {
                DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, outItem.Id, recipe.OutputQuantity);
                if (isConsumableOrElixir && quality != CookingQuality.Normal)
                {
                    CookingAlchemyMath.AddQualityReserve(progress, outItem.Id, quality, recipe.OutputQuantity);
                }
            }

            player.CookingAlchemyProgressJson = JsonSerializer.Serialize(progress, BackendJsonOptions.Default);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var profile = AuthAndPlayerService.MapProfile(player, now);
            return ServiceResult<CookCraftV2ResponseDto>.Ok(new CookCraftV2ResponseDto
            {
                RecipeId = recipe.Id,
                OutputItemId = outItem.Id,
                OutputQuantity = recipe.OutputQuantity,
                Quality = quality,
                UsedQuickCraft = req.UseQuickCraft,
                XpGained = xp,
                IsNewAlmanacDiscovery = isNewDiscovery,
                ActiveBuff = profile.ActiveBuff,
                ActiveElixir = profile.ActiveElixir,
                Profile = profile
            });
        }

        public async Task<ServiceResult<ConsumeConsumableResponseDto>> ConsumeAsync(Guid playerId, ConsumeConsumableRequest req, CancellationToken ct)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.ItemId) || !GameCatalog.Items.TryGetValue(req.ItemId, out var item))
            {
                return ServiceResult<ConsumeConsumableResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_ITEM", "Valid consumable itemId is required.");
            }

            if (item.Category != ItemCategory.Consumable && item.Category != ItemCategory.Elixir)
            {
                return ServiceResult<ConsumeConsumableResponseDto>.Fail(StatusCodes.Status400BadRequest, "ITEM_NOT_CONSUMABLE", "Item is not a consumable dish or elixir.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<ConsumeConsumableResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var stack = player.InventoryStacks.FirstOrDefault(s => s.ItemId == item.Id);
            if (stack == null || stack.Quantity <= 0)
            {
                return ServiceResult<ConsumeConsumableResponseDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_ITEMS", $"No {item.Id} in inventory.");
            }

            var progress = AuthAndPlayerService.DeserializeCookingAlchemyProgress(player.CookingAlchemyProgressJson);
            CookingQuality quality = ResolveAndDecrementQuality(progress, item.Id, stack.Quantity, req.PreferredQuality);
            DbInventoryHelper.TryConsumeItem(player.InventoryStacks, item.Id, 1);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            bool hasPassive = CookingAlchemyMath.HasAlmanacDurationPassive(progress);
            ApplyConsumableToPlayer(player, item, quality, hasPassive, now);

            player.CookingAlchemyProgressJson = JsonSerializer.Serialize(progress, BackendJsonOptions.Default);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var profile = AuthAndPlayerService.MapProfile(player, now);
            return ServiceResult<ConsumeConsumableResponseDto>.Ok(new ConsumeConsumableResponseDto
            {
                ConsumedItemId = item.Id,
                Quality = quality,
                ActiveBuff = profile.ActiveBuff,
                ActiveElixir = profile.ActiveElixir,
                Profile = profile
            });
        }

        public async Task<ServiceResult<UpgradeFlaskResponseDto>> UpgradeFlaskAsync(Guid playerId, CancellationToken ct)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<UpgradeFlaskResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var progress = AuthAndPlayerService.DeserializeCookingAlchemyProgress(player.CookingAlchemyProgressJson);
            if (progress.FlaskTier >= CookingAlchemyMath.MaxFlaskTier)
            {
                return ServiceResult<UpgradeFlaskResponseDto>.Fail(StatusCodes.Status409Conflict, "FLASK_MAX_TIER", "Flask is already at max tier.");
            }

            int nextTier = progress.FlaskTier + 1;
            if (!GameCatalog.FlaskUpgrades.TryGetValue(nextTier, out var tierDef))
            {
                return ServiceResult<UpgradeFlaskResponseDto>.Fail(StatusCodes.Status409Conflict, "FLASK_MAX_TIER", "Flask tier not defined.");
            }

            if (progress.Rank < tierDef.RequiredCookingRank)
            {
                return ServiceResult<UpgradeFlaskResponseDto>.Fail(StatusCodes.Status403Forbidden, "COOK_RANK_REQUIRED", $"Requires Chef & Alchemist Rank {tierDef.RequiredCookingRank}.");
            }

            if (player.Gold < tierDef.GoldCost)
            {
                return ServiceResult<UpgradeFlaskResponseDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_GOLD", "Insufficient gold for flask upgrade.");
            }

            foreach (var ing in tierDef.Ingredients)
            {
                var stack = player.InventoryStacks.FirstOrDefault(s => s.ItemId == ing.ItemId);
                if (stack == null || stack.Quantity < ing.Quantity)
                {
                    return ServiceResult<UpgradeFlaskResponseDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_MATERIALS", $"Insufficient {ing.ItemId}.");
                }
            }

            player.Gold -= tierDef.GoldCost;
            foreach (var ing in tierDef.Ingredients)
            {
                DbInventoryHelper.TryConsumeItem(player.InventoryStacks, ing.ItemId, ing.Quantity);
            }

            progress.FlaskTier = nextTier;
            var cookProf = EnsureProfession(player, ProfessionType.CookingAlchemy);
            DbInventoryHelper.AddProfessionXp(cookProf, 45 * nextTier);
            player.CookingAlchemyProgressJson = JsonSerializer.Serialize(progress, BackendJsonOptions.Default);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            return ServiceResult<UpgradeFlaskResponseDto>.Ok(new UpgradeFlaskResponseDto
            {
                NewFlaskTier = nextTier,
                MaxCharges = tierDef.MaxCharges,
                HealAmount = tierDef.HealAmount,
                StaminaRestore = tierDef.StaminaRestore,
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<CookingRankUpResponseDto>> RankUpAsync(Guid playerId, CancellationToken ct)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<CookingRankUpResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var progress = AuthAndPlayerService.DeserializeCookingAlchemyProgress(player.CookingAlchemyProgressJson);
            var cookProf = EnsureProfession(player, ProfessionType.CookingAlchemy);

            if (progress.Rank >= CookingAlchemyMath.MaxCookingRank)
            {
                return ServiceResult<CookingRankUpResponseDto>.Fail(StatusCodes.Status409Conflict, "CULINARY_RANK_CONDITIONS_NOT_MET", "Already at maximum rank 5.");
            }

            var req = CookingAlchemyMath.GetRankRequirement(progress.Rank + 1);
            if (cookProf.Level < req.RequiredLevel
                || progress.TotalCraftedCount < req.RequiredCraftedCount
                || progress.MasterpieceCount < req.RequiredMasterpieceCount)
            {
                return ServiceResult<CookingRankUpResponseDto>.Fail(StatusCodes.Status409Conflict, "CULINARY_RANK_CONDITIONS_NOT_MET", "Rank-up requirements not met yet.");
            }

            if (player.Gold < req.GoldCost)
            {
                return ServiceResult<CookingRankUpResponseDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_GOLD", "Insufficient gold for rank up.");
            }

            player.Gold = player.Gold - req.GoldCost + req.GoldReward;
            progress.Rank = req.TargetRank;
            player.CookingAlchemyProgressJson = JsonSerializer.Serialize(progress, BackendJsonOptions.Default);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            return ServiceResult<CookingRankUpResponseDto>.Ok(new CookingRankUpResponseDto
            {
                NewRank = progress.Rank,
                GoldReward = req.GoldReward,
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<ClaimCulinaryAlmanacResponseDto>> ClaimAlmanacMilestoneAsync(Guid playerId, ClaimCulinaryAlmanacRequest req, CancellationToken ct)
        {
            if (req == null || req.Milestone < 1 || req.Milestone > 3)
            {
                return ServiceResult<ClaimCulinaryAlmanacResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_REQUEST", "Milestone must be 1..3.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<ClaimCulinaryAlmanacResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var progress = AuthAndPlayerService.DeserializeCookingAlchemyProgress(player.CookingAlchemyProgressJson);
            if (progress.ClaimedAlmanacMilestones.Contains(req.Milestone))
            {
                return ServiceResult<ClaimCulinaryAlmanacResponseDto>.Fail(StatusCodes.Status409Conflict, "CULINARY_MILESTONE_CLAIMED", "Milestone already claimed.");
            }

            var def = CookingAlchemyMath.GetAlmanacMilestone(req.Milestone);
            if (progress.DiscoveredRecipeIds.Count < def.RequiredDiscovered)
            {
                return ServiceResult<ClaimCulinaryAlmanacResponseDto>.Fail(StatusCodes.Status409Conflict, "CULINARY_MILESTONE_LOCKED", $"Need {def.RequiredDiscovered} discovered recipes.");
            }

            if (!string.IsNullOrEmpty(def.BonusItemId) && def.BonusItemQuantity > 0)
            {
                DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, def.BonusItemId, def.BonusItemQuantity);
            }

            player.Gold += def.GoldReward;
            progress.ClaimedAlmanacMilestones.Add(req.Milestone);
            player.CookingAlchemyProgressJson = JsonSerializer.Serialize(progress, BackendJsonOptions.Default);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            return ServiceResult<ClaimCulinaryAlmanacResponseDto>.Ok(new ClaimCulinaryAlmanacResponseDto
            {
                Milestone = req.Milestone,
                GoldReward = def.GoldReward,
                BonusItemId = def.BonusItemId,
                BonusItemQuantity = def.BonusItemQuantity,
                DurationPassiveUnlocked = def.UnlocksDurationPassive,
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
                    Level = 1,
                    Xp = 0
                };
                player.Professions.Add(prof);
                _db.PlayerProfessions.Add(prof);
            }
            return prof;
        }

        private static CookingQuality ResolveAndDecrementQuality(
            CookingAlchemyProgressDto progress,
            string itemId,
            int totalQty,
            CookingQuality? preferred)
        {
            progress.QualityReserve ??= new List<ConsumableQualityReserveDto>();
            int masterCount = CookingAlchemyMath.GetQualityReserveCount(progress, itemId, CookingQuality.Masterpiece);
            int delCount = CookingAlchemyMath.GetQualityReserveCount(progress, itemId, CookingQuality.Delicious);
            int normalCount = Math.Max(0, totalQty - masterCount - delCount);

            if (preferred.HasValue)
            {
                if (preferred.Value == CookingQuality.Masterpiece && masterCount > 0)
                {
                    CookingAlchemyMath.AddQualityReserve(progress, itemId, CookingQuality.Masterpiece, -1);
                    return CookingQuality.Masterpiece;
                }
                if (preferred.Value == CookingQuality.Delicious && delCount > 0)
                {
                    CookingAlchemyMath.AddQualityReserve(progress, itemId, CookingQuality.Delicious, -1);
                    return CookingQuality.Delicious;
                }
                if (preferred.Value == CookingQuality.Normal && normalCount > 0)
                {
                    return CookingQuality.Normal;
                }
            }

            if (masterCount > 0)
            {
                CookingAlchemyMath.AddQualityReserve(progress, itemId, CookingQuality.Masterpiece, -1);
                return CookingQuality.Masterpiece;
            }
            if (delCount > 0)
            {
                CookingAlchemyMath.AddQualityReserve(progress, itemId, CookingQuality.Delicious, -1);
                return CookingQuality.Delicious;
            }
            return CookingQuality.Normal;
        }

        private static void ApplyConsumableToPlayer(
            PlayerEntity player,
            ItemDefinition item,
            CookingQuality quality,
            bool hasPassive,
            DateTime utcNow)
        {
            if (item.Category == ItemCategory.Elixir && GameCatalog.Elixirs.TryGetValue(item.Id, out var elixirDef))
            {
                var elixirBuff = CookingAlchemyMath.BuildElixirBuff(elixirDef, quality, hasPassive, utcNow);
                player.ActiveElixirJson = JsonSerializer.Serialize(elixirBuff, BackendJsonOptions.Default);
                return;
            }

            var foodBuff = CookingAlchemyMath.BuildFoodBuff(item, quality, hasPassive, utcNow);
            player.ActiveBuffJson = JsonSerializer.Serialize(foodBuff, BackendJsonOptions.Default);
            player.ActiveBuffParryWindowBonusSeconds = foodBuff.ParryWindowBonusSeconds;
            player.ActiveBuffChargedDamageMultiplier = foodBuff.ChargedDamageMultiplier;
        }
    }
}

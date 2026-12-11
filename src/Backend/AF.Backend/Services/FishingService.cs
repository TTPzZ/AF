using System;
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
    public class FishingService
    {
        private readonly AFDbContext _db;
        private readonly TimeProvider _timeProvider;

        public FishingService(AFDbContext db, TimeProvider timeProvider)
        {
            _db = db;
            _timeProvider = timeProvider;
        }

        public async Task<ServiceResult<FishingCatchV2ResponseDto>> CatchV2Async(Guid playerId, FishingCatchV2Request req, CancellationToken ct)
        {
            if (req == null
                || !float.IsFinite(req.CastPower) || req.CastPower < 0f || req.CastPower > 1f
                || !float.IsFinite(req.BiteReflexAccuracy) || req.BiteReflexAccuracy < 0f || req.BiteReflexAccuracy > 1f
                || !float.IsFinite(req.ReelQuality) || req.ReelQuality < 0f || req.ReelQuality > 1f)
            {
                return ServiceResult<FishingCatchV2ResponseDto>.Fail(
                    StatusCodes.Status400BadRequest,
                    "INVALID_FISHING_ACTION",
                    "Invalid fishing cast or reel values.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerWithCollectionsAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<FishingCatchV2ResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            var fp = AuthAndPlayerService.DeserializeFishingProgress(player.FishingProgressJson);
            var fishingProf = EnsureFishingProfession(player);

            string activeBaitId = fp.EquippedBaitId;
            if (!string.IsNullOrEmpty(activeBaitId))
            {
                if (!DbInventoryHelper.TryConsumeItem(player.InventoryStacks, activeBaitId, 1))
                {
                    activeBaitId = string.Empty;
                    fp.EquippedBaitId = string.Empty;
                }
                else
                {
                    var remaining = player.InventoryStacks.FirstOrDefault(s => s.ItemId == activeBaitId)?.Quantity ?? 0;
                    if (remaining <= 0)
                    {
                        fp.EquippedBaitId = string.Empty;
                    }
                }
            }

            var rng = () => Random.Shared.NextDouble();
            int streak = Math.Clamp(req.CatchStreak, 0, 10);
            var gearAgg = BlacksmithMath.ComputeEquippedGearAggregates(player.EquipmentInstances.Select(AuthAndPlayerService.MapEquipment));
            var elixirLife = CookingAlchemyMath.ComputeActiveElixirLifeSkillBonuses(
                AuthAndPlayerService.DeserializeActiveElixir(player.ActiveElixirJson, DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime)),
                DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime));
            double luckBoost = gearAgg.FishingLuckBonus + elixirLife.FishingLuckBonus;
            var effectiveRng = luckBoost > 0.001
                ? (Func<double>)(() => Math.Max(0.0, rng() - luckBoost))
                : rng;
            var spec = FishingMath.RollFishSpecies(fp.EquippedRodTier, activeBaitId, req.CastZone, req.Weather, req.IsNight, fp.FishingRank, effectiveRng);
            var mutations = FishingMath.RollFishMutations(fp.EquippedRodTier, activeBaitId, req.CastZone, req.Weather, req.IsNight, req.ReelQuality, effectiveRng, streak);
            var (lengthCm, weightKg) = FishingMath.RollFishMeasurements(spec, activeBaitId, req.CastPower, mutations, rng);

            var entry = fp.Almanac.FirstOrDefault(a => a.SpeciesId == spec.ItemId);
            bool isNewSpecies = entry == null || entry.CaughtCount == 0;
            bool isNewRecord = entry == null || lengthCm > entry.BestLengthCm;

            if (entry == null)
            {
                entry = new FishAlmanacEntryDto { SpeciesId = spec.ItemId };
                fp.Almanac.Add(entry);
            }
            entry.CaughtCount++;
            if (lengthCm > entry.BestLengthCm) entry.BestLengthCm = lengthCm;
            if (weightKg > entry.BestWeightKg) entry.BestWeightKg = weightKg;
            entry.DiscoveredMutations |= mutations;

            fp.TotalFishCaught++;
            if (isNewRecord) fp.RecordCatchCount++;

            long sellPrice = FishingMath.ComputeFishSellPrice(spec, lengthCm, mutations, isNewRecord);
            CaughtFishInstanceDto trophy = null;

            if (mutations != FishMutationFlags.None)
            {
                trophy = new CaughtFishInstanceDto
                {
                    Id = Guid.NewGuid(),
                    SpeciesId = spec.ItemId,
                    LengthCm = lengthCm,
                    WeightKg = weightKg,
                    Mutations = mutations,
                    IsRecordSize = isNewRecord,
                    IsInAquarium = false,
                    SellPrice = sellPrice,
                    CaughtAtUtc = now
                };
                fp.CaughtFish.Add(trophy);
            }
            else
            {
                if (!DbInventoryHelper.CanAddItem(player.InventoryStacks, spec.ItemId, 1))
                {
                    return ServiceResult<FishingCatchV2ResponseDto>.Fail(StatusCodes.Status409Conflict, "INVENTORY_OVERFLOW", "Inventory stack quantity would exceed maximum limit.");
                }
                DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, spec.ItemId, 1);
            }

            long recordBonusGold = isNewRecord ? Math.Max(25L, spec.BaseSellPrice / 2) : 0L;
            if (recordBonusGold > 0 && long.MaxValue - player.Gold >= recordBonusGold)
            {
                player.Gold += recordBonusGold;
                fp.TotalFishingGoldEarned += recordBonusGold;
            }

            string treasureItemId = string.Empty;
            int treasureQty = 0;
            long treasureGold = 0L;
            if (req.TreasureClaimed)
            {
                fp.TotalTreasuresOpened++;
                double tRoll = rng();
                treasureGold = 90 + Random.Shared.Next(40, 180);
                if (long.MaxValue - player.Gold >= treasureGold)
                {
                    player.Gold += treasureGold;
                    fp.TotalFishingGoldEarned += treasureGold;
                }

                if (tRoll < 0.25)
                {
                    treasureItemId = "item_mystery_seed_pouch";
                    treasureQty = 1;
                }
                else if (tRoll < 0.52)
                {
                    treasureItemId = "bait_seagod_aura";
                    treasureQty = 2;
                }
                else if (tRoll < 0.78)
                {
                    treasureItemId = "ore_gold";
                    treasureQty = 2;
                }
                else
                {
                    treasureItemId = "ore_mythril";
                    treasureQty = 1;
                }

                if (DbInventoryHelper.CanAddItem(player.InventoryStacks, treasureItemId, treasureQty))
                {
                    DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, treasureItemId, treasureQty);
                }
                else
                {
                    treasureItemId = string.Empty;
                    treasureQty = 0;
                }
            }

            int xpGained = FishingMath.ComputeFishingV2Xp(spec, mutations, req.BiteReflexAccuracy, req.ReelQuality, isNewRecord, streak);
            DbInventoryHelper.AddProfessionXp(fishingProf, xpGained);

            player.FishingProgressJson = JsonSerializer.Serialize(fp, BackendJsonOptions.Default);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<FishingCatchV2ResponseDto>.Ok(new FishingCatchV2ResponseDto
            {
                SpeciesId = spec.ItemId,
                Rarity = spec.Rarity,
                LengthCm = lengthCm,
                WeightKg = weightKg,
                Mutations = mutations,
                IsNewSpecies = isNewSpecies,
                IsNewRecord = isNewRecord,
                RecordBonusGold = recordBonusGold,
                XpGained = xpGained,
                TrophyFish = trophy,
                TreasureRewardItemId = treasureItemId,
                TreasureRewardQuantity = treasureQty,
                TreasureRewardGold = treasureGold,
                MessageKey = isNewRecord ? "status.FISHING_V2_RECORD" : "status.FISHING_V2_CAUGHT",
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<FishingActionResponseDto>> CraftRodAsync(Guid playerId, FishingRodActionRequest req, CancellationToken ct)
        {
            if (req == null || !GameCatalog.FishingRods.TryGetValue(req.TargetTier, out var rod))
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_REQUEST", "Valid fishing rod tier is required.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerWithCollectionsAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var fp = AuthAndPlayerService.DeserializeFishingProgress(player.FishingProgressJson);
            if (fp.OwnedRodTiers.Contains(req.TargetTier))
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status409Conflict, "ROD_ALREADY_OWNED", "You already own this fishing rod.");
            }
            if (fp.FishingRank < rod.RequiredFishingRank)
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status403Forbidden, "FISHING_RANK_REQUIRED", $"Fishing Rank {rod.RequiredFishingRank} required.");
            }
            if (player.Gold < rod.GoldCost)
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_GOLD", "Insufficient gold.");
            }
            foreach (var ing in rod.Ingredients)
            {
                if (!DbInventoryHelper.TryConsumeItem(player.InventoryStacks, ing.ItemId, ing.Quantity))
                {
                    return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_MATERIALS", $"Insufficient {ing.ItemId}.");
                }
            }

            player.Gold -= rod.GoldCost;
            fp.OwnedRodTiers.Add(req.TargetTier);
            fp.EquippedRodTier = req.TargetTier;
            player.FishingProgressJson = JsonSerializer.Serialize(fp, BackendJsonOptions.Default);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            return ServiceResult<FishingActionResponseDto>.Ok(new FishingActionResponseDto
            {
                GoldDelta = -rod.GoldCost,
                MessageKey = "status.FISHING_ROD_CRAFTED",
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<FishingActionResponseDto>> EquipRodAsync(Guid playerId, FishingRodActionRequest req, CancellationToken ct)
        {
            if (req == null || !GameCatalog.FishingRods.ContainsKey(req.TargetTier))
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_REQUEST", "Valid fishing rod tier is required.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerWithCollectionsAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var fp = AuthAndPlayerService.DeserializeFishingProgress(player.FishingProgressJson);
            if (!fp.OwnedRodTiers.Contains(req.TargetTier))
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status403Forbidden, "ROD_NOT_OWNED", "You do not own this fishing rod.");
            }

            fp.EquippedRodTier = req.TargetTier;
            player.FishingProgressJson = JsonSerializer.Serialize(fp, BackendJsonOptions.Default);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            return ServiceResult<FishingActionResponseDto>.Ok(new FishingActionResponseDto
            {
                GoldDelta = 0,
                MessageKey = "status.FISHING_ROD_EQUIPPED",
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<FishingActionResponseDto>> EquipBaitAsync(Guid playerId, FishingBaitEquipRequest req, CancellationToken ct)
        {
            string baitId = req?.BaitItemId ?? string.Empty;
            if (!string.IsNullOrEmpty(baitId) && !GameCatalog.FishingBaits.ContainsKey(baitId))
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_BAIT", "Invalid fishing bait.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerWithCollectionsAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            if (!string.IsNullOrEmpty(baitId))
            {
                var qty = player.InventoryStacks.FirstOrDefault(s => s.ItemId == baitId)?.Quantity ?? 0;
                if (qty <= 0)
                {
                    return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_ITEMS", "Insufficient bait in inventory.");
                }
            }

            var fp = AuthAndPlayerService.DeserializeFishingProgress(player.FishingProgressJson);
            fp.EquippedBaitId = baitId;
            player.FishingProgressJson = JsonSerializer.Serialize(fp, BackendJsonOptions.Default);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            return ServiceResult<FishingActionResponseDto>.Ok(new FishingActionResponseDto
            {
                GoldDelta = 0,
                MessageKey = string.IsNullOrEmpty(baitId) ? "status.FISHING_BAIT_REMOVED" : "status.FISHING_BAIT_EQUIPPED",
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<FishingActionResponseDto>> RankUpAsync(Guid playerId, CancellationToken ct)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerWithCollectionsAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var fp = AuthAndPlayerService.DeserializeFishingProgress(player.FishingProgressJson);
            var fishProf = EnsureFishingProfession(player);
            int discoveredSpecies = fp.Almanac.Count(a => a.CaughtCount > 0);
            int mutAndRecords = FishingMath.CountDiscoveredFishMutations(fp.Almanac) + fp.RecordCatchCount;

            if (!FishingMath.CanFishingRankUp(fp.FishingRank, fishProf.Level, fp.TotalFishCaught, discoveredSpecies, mutAndRecords, player.Gold))
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status409Conflict, "RANK_CONDITIONS_NOT_MET", "Fishing rank-up conditions are not met yet.");
            }

            var req = FishingMath.GetFishingRankRequirements(fp.FishingRank + 1);
            player.Gold -= req.GoldCost;
            fp.FishingRank++;
            player.FishingProgressJson = JsonSerializer.Serialize(fp, BackendJsonOptions.Default);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            return ServiceResult<FishingActionResponseDto>.Ok(new FishingActionResponseDto
            {
                GoldDelta = -req.GoldCost,
                MessageKey = "status.FISHING_RANK_UP",
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<FishingActionResponseDto>> ClaimAlmanacMilestoneAsync(Guid playerId, FishingAlmanacClaimRequest req, CancellationToken ct)
        {
            var milestones = FishingMath.GetAlmanacMilestones();
            if (req == null || req.MilestoneIndex < 0 || req.MilestoneIndex >= milestones.Length)
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_REQUEST", "Valid milestone index required.");
            }

            var milestone = milestones[req.MilestoneIndex];

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerWithCollectionsAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var fp = AuthAndPlayerService.DeserializeFishingProgress(player.FishingProgressJson);
            if (fp.ClaimedAlmanacMilestones.Contains(req.MilestoneIndex))
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status409Conflict, "ALMANAC_MILESTONE_CLAIMED", "Milestone already claimed.");
            }

            int discoveredSpecies = fp.Almanac.Count(a => a.CaughtCount > 0);
            if (discoveredSpecies < milestone.RequiredSpecies)
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status409Conflict, "ALMANAC_MILESTONE_LOCKED", "Need more discovered fish species.");
            }

            if (long.MaxValue - player.Gold < milestone.GoldReward)
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status409Conflict, "GOLD_OVERFLOW", "Gold balance would exceed limit.");
            }

            if (!string.IsNullOrEmpty(milestone.BonusItemId) && milestone.BonusQty > 0)
            {
                if (!DbInventoryHelper.CanAddItem(player.InventoryStacks, milestone.BonusItemId, milestone.BonusQty))
                {
                    return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status409Conflict, "INVENTORY_OVERFLOW", "Inventory stack quantity would exceed limit.");
                }
                DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, milestone.BonusItemId, milestone.BonusQty);
            }

            player.Gold += milestone.GoldReward;
            fp.ClaimedAlmanacMilestones.Add(req.MilestoneIndex);
            if (milestone.UnlocksRod.HasValue && !fp.OwnedRodTiers.Contains(milestone.UnlocksRod.Value))
            {
                fp.OwnedRodTiers.Add(milestone.UnlocksRod.Value);
            }
            player.FishingProgressJson = JsonSerializer.Serialize(fp, BackendJsonOptions.Default);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            return ServiceResult<FishingActionResponseDto>.Ok(new FishingActionResponseDto
            {
                GoldDelta = milestone.GoldReward,
                MessageKey = "status.FISH_ALMANAC_CLAIMED",
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<FishingActionResponseDto>> ToggleAquariumAsync(Guid playerId, FishingAquariumToggleRequest req, CancellationToken ct)
        {
            if (req == null || (!req.CaughtFishId.HasValue && string.IsNullOrWhiteSpace(req.InventorySpeciesId)))
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_REQUEST", "CaughtFishId or InventorySpeciesId required.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerWithCollectionsAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var fp = AuthAndPlayerService.DeserializeFishingProgress(player.FishingProgressJson);
            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);

            if (req.CaughtFishId.HasValue)
            {
                var fish = fp.CaughtFish.FirstOrDefault(f => f.Id == req.CaughtFishId.Value);
                if (fish == null)
                {
                    return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status404NotFound, "FISH_NOT_FOUND", "Caught fish instance not found.");
                }
                if (!fish.IsInAquarium)
                {
                    int inAquarium = fp.CaughtFish.Count(f => f.IsInAquarium);
                    if (inAquarium >= FishingMath.MaxAquariumSlots)
                    {
                        return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status409Conflict, "AQUARIUM_FULL", "Trophy Aquarium is full.");
                    }
                    fish.IsInAquarium = true;
                }
                else
                {
                    fish.IsInAquarium = false;
                }
            }
            else
            {
                if (!GameCatalog.FishSpecies.TryGetValue(req.InventorySpeciesId, out var spec))
                {
                    return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_ITEM", "Unknown fish species.");
                }
                int inAquarium = fp.CaughtFish.Count(f => f.IsInAquarium);
                if (inAquarium >= FishingMath.MaxAquariumSlots)
                {
                    return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status409Conflict, "AQUARIUM_FULL", "Trophy Aquarium is full.");
                }
                if (!DbInventoryHelper.TryConsumeItem(player.InventoryStacks, spec.ItemId, 1))
                {
                    return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_ITEMS", "You do not have that fish in inventory.");
                }

                float midLen = (float)Math.Round((spec.MinLengthCm + spec.MaxLengthCm) * 0.6f, 1);
                fp.CaughtFish.Add(new CaughtFishInstanceDto
                {
                    Id = Guid.NewGuid(),
                    SpeciesId = spec.ItemId,
                    LengthCm = midLen,
                    WeightKg = spec.BaseWeightKg,
                    Mutations = FishMutationFlags.None,
                    IsRecordSize = false,
                    IsInAquarium = true,
                    SellPrice = spec.BaseSellPrice,
                    CaughtAtUtc = now
                });
            }

            player.FishingProgressJson = JsonSerializer.Serialize(fp, BackendJsonOptions.Default);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<FishingActionResponseDto>.Ok(new FishingActionResponseDto
            {
                GoldDelta = 0,
                MessageKey = "status.AQUARIUM_UPDATED",
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<FishingActionResponseDto>> CollectAquariumRewardAsync(Guid playerId, CancellationToken ct)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerWithCollectionsAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var fp = AuthAndPlayerService.DeserializeFishingProgress(player.FishingProgressJson);
            if (fp.AquariumPendingGold <= 0)
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status409Conflict, "NO_AQUARIUM_REWARD", "No Aquarium gold waiting.");
            }

            long payout = fp.AquariumPendingGold;
            if (long.MaxValue - player.Gold < payout)
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status409Conflict, "GOLD_OVERFLOW", "Gold balance would exceed limit.");
            }

            player.Gold += payout;
            fp.TotalFishingGoldEarned += payout;
            fp.AquariumPendingGold = 0;
            player.FishingProgressJson = JsonSerializer.Serialize(fp, BackendJsonOptions.Default);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            return ServiceResult<FishingActionResponseDto>.Ok(new FishingActionResponseDto
            {
                GoldDelta = payout,
                MessageKey = "status.AQUARIUM_COLLECTED",
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<FishingActionResponseDto>> SellCaughtFishAsync(Guid playerId, FishingSellFishRequest req, CancellationToken ct)
        {
            if (req == null || req.CaughtFishId == Guid.Empty)
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_REQUEST", "CaughtFishId is required.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await LoadLockedPlayerWithCollectionsAsync(playerId, ct);
            if (player == null)
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var fp = AuthAndPlayerService.DeserializeFishingProgress(player.FishingProgressJson);
            var fish = fp.CaughtFish.FirstOrDefault(f => f.Id == req.CaughtFishId);
            if (fish == null)
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status404NotFound, "FISH_NOT_FOUND", "Caught fish instance not found.");
            }

            long payout = Math.Max(1L, fish.SellPrice);
            if (long.MaxValue - player.Gold < payout)
            {
                return ServiceResult<FishingActionResponseDto>.Fail(StatusCodes.Status409Conflict, "GOLD_OVERFLOW", "Gold balance would exceed limit.");
            }

            fp.CaughtFish.Remove(fish);
            player.Gold += payout;
            fp.TotalFishingGoldEarned += payout;
            player.FishingProgressJson = JsonSerializer.Serialize(fp, BackendJsonOptions.Default);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            return ServiceResult<FishingActionResponseDto>.Ok(new FishingActionResponseDto
            {
                GoldDelta = payout,
                MessageKey = "status.FISH_SOLD",
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public static void GrantDevTrophyFish(FishingProgressDto fp, string speciesId, FishMutationFlags mutations, DateTime now)
        {
            if (!GameCatalog.FishSpecies.TryGetValue(speciesId, out var spec)) return;
            float len = (float)Math.Round(spec.MaxLengthCm * ((mutations & FishMutationFlags.Giant) != 0 ? 1.4f : 0.95f), 1);
            float wt = (float)Math.Round(spec.BaseWeightKg * 1.8f, 2);
            long price = FishingMath.ComputeFishSellPrice(spec, len, mutations, isRecord: true);

            var entry = fp.Almanac.FirstOrDefault(a => a.SpeciesId == speciesId);
            if (entry == null)
            {
                entry = new FishAlmanacEntryDto { SpeciesId = speciesId };
                fp.Almanac.Add(entry);
            }
            entry.CaughtCount = Math.Max(entry.CaughtCount, 1);
            entry.BestLengthCm = Math.Max(entry.BestLengthCm, len);
            entry.BestWeightKg = Math.Max(entry.BestWeightKg, wt);
            entry.DiscoveredMutations |= mutations;

            if (!fp.CaughtFish.Any(f => f.SpeciesId == speciesId && f.Mutations == mutations))
            {
                bool autoAquarium = fp.CaughtFish.Count(f => f.IsInAquarium) < FishingMath.MaxAquariumSlots;
                fp.CaughtFish.Add(new CaughtFishInstanceDto
                {
                    Id = Guid.NewGuid(),
                    SpeciesId = speciesId,
                    LengthCm = len,
                    WeightKg = wt,
                    Mutations = mutations,
                    IsRecordSize = true,
                    IsInAquarium = autoAquarium,
                    SellPrice = price,
                    CaughtAtUtc = now
                });
            }
        }

        private async Task<PlayerEntity> LoadLockedPlayerWithCollectionsAsync(Guid playerId, CancellationToken ct)
        {
            var player = await DbInventoryHelper.LockPlayerAsync(_db, playerId, ct);
            if (player == null) return null;
            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.EquipmentInstances).LoadAsync(ct);
            return player;
        }

        private PlayerProfessionEntity EnsureFishingProfession(PlayerEntity player)
        {
            var fishingProf = player.Professions.FirstOrDefault(p => p.ProfessionType == ProfessionType.Fishing);
            if (fishingProf == null)
            {
                fishingProf = new PlayerProfessionEntity
                {
                    PlayerId = player.Id,
                    ProfessionType = ProfessionType.Fishing,
                    Xp = 0,
                    Level = 1
                };
                player.Professions.Add(fishingProf);
                _db.PlayerProfessions.Add(fishingProf);
            }
            return fishingProf;
        }
    }
}

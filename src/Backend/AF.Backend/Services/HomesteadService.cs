using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AF.Backend.Data;
using AF.Backend.Hubs;
using AF.Shared.Catalog;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Math;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace AF.Backend.Services
{
    public class HomesteadService
    {
        private readonly AFDbContext _db;
        private readonly IConnectionMultiplexer _redis;
        private readonly IHubContext<GameHub> _hub;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<HomesteadService> _logger;

        private static readonly TimeSpan HomesteadCacheTtl = TimeSpan.FromMinutes(5);

        public HomesteadService(
            AFDbContext db,
            IConnectionMultiplexer redis,
            IHubContext<GameHub> hub,
            TimeProvider timeProvider,
            ILogger<HomesteadService> logger)
        {
            _db = db;
            _redis = redis;
            _hub = hub;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        private static string HomesteadCacheKey(Guid ownerId) => $"homestead:{ownerId}";
        private static string StealRateKey(Guid ownerId, Guid visitorId) => $"homestead:steal:{ownerId}:{visitorId}";

        public async Task<ServiceResult<HomesteadDto>> GetHomesteadAsync(Guid ownerPlayerId, Guid callerPlayerId, CancellationToken ct)
        {
            var cached = await TryGetCachedHomesteadAsync(ownerPlayerId);
            if (cached != null)
            {
                if (callerPlayerId != ownerPlayerId && !cached.AllowVisitorVisit)
                {
                    return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status403Forbidden, "VISIT_DISABLED", "Owner has disabled visitor access to this homestead.");
                }

                return ServiceResult<HomesteadDto>.Ok(cached);
            }

            var homestead = await _db.Homesteads
                .Include(h => h.OwnerPlayer)
                .ThenInclude(p => p.Professions)
                .Include(h => h.Plots)
                .Include(h => h.Structures)
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.OwnerPlayerId == ownerPlayerId, ct);

            if (homestead == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");
            }

            var dto = MapHomestead(homestead);
            await TrySetCachedHomesteadAsync(dto);

            if (callerPlayerId != ownerPlayerId && !dto.AllowVisitorVisit)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status403Forbidden, "VISIT_DISABLED", "Owner has disabled visitor access to this homestead.");
            }

            return ServiceResult<HomesteadDto>.Ok(dto);
        }

        public async Task<ServiceResult<HomesteadDto>> UpdateSettingsAsync(Guid ownerPlayerId, HomesteadSettingsRequest req, CancellationToken ct)
        {
            if (req == null || req.StealQuotaPerVisitor < 0 || req.StealCooldownSeconds < 0)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_SETTINGS", "Steal quota and cooldown must be non-negative.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var homestead = await _db.Homesteads
                .FromSqlInterpolated($"SELECT * FROM \"Homesteads\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (homestead == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");
            }

            if (req.AllowVisitorVisit.HasValue)
            {
                homestead.AllowVisitorVisit = req.AllowVisitorVisit.Value;
            }
            homestead.AllowVisitorSteal = req.AllowVisitorSteal;
            homestead.StealQuotaPerVisitor = req.StealQuotaPerVisitor;
            homestead.StealCooldownSeconds = req.StealCooldownSeconds;
            homestead.UpdatedAtUtc = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            await _db.Entry(homestead).Reference(h => h.OwnerPlayer).LoadAsync(ct);
            if (homestead.OwnerPlayer != null)
            {
                await _db.Entry(homestead.OwnerPlayer).Collection(p => p.Professions).LoadAsync(ct);
            }
            await _db.Entry(homestead).Collection(h => h.Plots).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Structures).LoadAsync(ct);

            var dto = MapHomestead(homestead);
            await TryInvalidateHomesteadCacheAsync(ownerPlayerId);
            await TrySetCachedHomesteadAsync(dto);
            return ServiceResult<HomesteadDto>.Ok(dto);
        }

        public async Task<ServiceResult<HomesteadDto>> FertilizeAsync(Guid ownerPlayerId, FertilizePlotRequest req, CancellationToken ct)
        {
            const int maxPlotCount = HomesteadGridMath.GridWidth * HomesteadGridMath.GridHeight;
            if (req == null || req.PlotIndex < 0 || req.PlotIndex >= maxPlotCount)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_PLOT", "Invalid plot index.");
            }

            if (string.IsNullOrWhiteSpace(req.FertilizerId) ||
                !GameCatalog.Items.TryGetValue(req.FertilizerId, out var fertDef) ||
                fertDef.Category != ItemCategory.Fertilizer)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_FERTILIZER", "Invalid fertilizer item.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var homestead = await _db.Homesteads
                .FromSqlInterpolated($"SELECT * FROM \"Homesteads\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);
            if (homestead == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");
            }

            var plot = await _db.HomesteadPlots
                .FromSqlInterpolated($"SELECT * FROM \"HomesteadPlots\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} AND \"PlotIndex\" = {req.PlotIndex} FOR UPDATE")
                .FirstOrDefaultAsync(ct);
            if (plot == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_PLOT", "Plot not found.");
            }

            if (string.IsNullOrEmpty(plot.CropId) || !plot.PlantedAtUtc.HasValue)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "PLOT_EMPTY", "Cannot fertilize an empty plot.");
            }

            if (!string.IsNullOrEmpty(plot.FertilizerId))
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "PLOT_ALREADY_FERTILIZED", "Plot is already fertilized.");
            }

            var player = await DbInventoryHelper.LockPlayerAsync(_db, ownerPlayerId, ct);
            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);

            if (!DbInventoryHelper.TryConsumeItem(player.InventoryStacks, req.FertilizerId, 1))
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_MATERIALS", $"No {req.FertilizerId} in inventory.");
            }

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            plot.FertilizerId = req.FertilizerId;
            if (req.FertilizerId == "fert_speed")
            {
                var plantedAt = DateTimeUtcHelper.EnsureUtc(plot.PlantedAtUtc.Value);
                double elapsed = Math.Max(0.0, (now - plantedAt).TotalSeconds);
                double remaining = Math.Max(0.0, plot.GrowthSeconds - elapsed);
                if (remaining > 0)
                {
                    plot.GrowthSeconds = Math.Max(1, (int)Math.Ceiling(elapsed + remaining * 0.65));
                }
            }
            else if (req.FertilizerId == "fert_quality")
            {
                var prog = DeserializeFarmProgress(homestead.FarmProgressJson);
                plot.Mutations |= FarmMath.RollCropMutations(plot.SoilTier, req.FertilizerId, homestead.Weather, isNight: false, prog.FarmRank, () => Random.Shared.NextDouble());
            }

            var farmingProf = player.Professions.FirstOrDefault(p => p.ProfessionType == ProfessionType.Farming);
            if (farmingProf != null)
            {
                DbInventoryHelper.AddProfessionXp(farmingProf, 5);
            }

            homestead.UpdatedAtUtc = now;
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            await _db.Entry(homestead).Collection(h => h.Plots).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Structures).LoadAsync(ct);
            homestead.OwnerPlayer = player;
            var dto = MapHomestead(homestead);
            await TryInvalidateHomesteadCacheAsync(ownerPlayerId);
            await TrySetCachedHomesteadAsync(dto);
            return ServiceResult<HomesteadDto>.Ok(dto);
        }

        public async Task<ServiceResult<FarmActionResponseDto>> SellItemAsync(Guid ownerPlayerId, FarmSellRequest req, CancellationToken ct)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.ItemId) || !GameCatalog.Items.TryGetValue(req.ItemId, out var def))
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_ITEM", "Valid itemId is required.");
            }

            if (req.Quantity <= 0 || req.Quantity > 10_000)
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_QUANTITY", "Quantity must be between 1 and 10000.");
            }

            if (def.SellPrice <= 0)
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status400BadRequest, "ITEM_NOT_SELLABLE", "This item cannot be sold.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var homestead = await _db.Homesteads
                .FromSqlInterpolated($"SELECT * FROM \"Homesteads\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);
            if (homestead == null)
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");
            }

            var player = await DbInventoryHelper.LockPlayerAsync(_db, ownerPlayerId, ct);
            if (player == null)
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.EquipmentInstances).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Plots).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Structures).LoadAsync(ct);

            if (!DbInventoryHelper.TryConsumeItem(player.InventoryStacks, req.ItemId, req.Quantity))
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_ITEMS", $"Insufficient {req.ItemId} to sell.");
            }

            long earned = FarmMath.ComputeSellValue(req.ItemId, req.Quantity);
            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            long goldDelta = 0;
            string msgKey;

            if (req.Immediate)
            {
                if (long.MaxValue - player.Gold < earned)
                {
                    return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status409Conflict, "GOLD_OVERFLOW", "Gold balance would exceed maximum limit.");
                }
                player.Gold += earned;
                goldDelta = earned;
                var progress = DeserializeFarmProgress(homestead.FarmProgressJson);
                progress.TotalFarmGoldEarned += earned;
                homestead.FarmProgressJson = JsonSerializer.Serialize(progress, BackendJsonOptions.Default);
                msgKey = "status.SOLD_NOW";
            }
            else
            {
                var pending = DeserializePendingShipment(homestead.PendingShipmentJson);
                var existing = pending.FirstOrDefault(p => p.ItemId == req.ItemId);
                if (existing != null)
                {
                    existing.Quantity += req.Quantity;
                    existing.TotalGold += earned;
                }
                else
                {
                    pending.Add(new PendingShipmentItemDto
                    {
                        ItemId = req.ItemId,
                        Quantity = req.Quantity,
                        TotalGold = earned
                    });
                }
                homestead.PendingShipmentJson = JsonSerializer.Serialize(pending, BackendJsonOptions.Default);
                msgKey = "status.QUEUED_SHIPMENT";
            }

            homestead.UpdatedAtUtc = now;
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            homestead.OwnerPlayer = player;
            var hsDto = MapHomestead(homestead);
            await TryInvalidateHomesteadCacheAsync(ownerPlayerId);
            await TrySetCachedHomesteadAsync(hsDto);

            return ServiceResult<FarmActionResponseDto>.Ok(new FarmActionResponseDto
            {
                GoldDelta = goldDelta,
                MessageKey = msgKey,
                Homestead = hsDto,
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<FarmActionResponseDto>> BuyShopItemAsync(Guid ownerPlayerId, FarmShopBuyRequest req, CancellationToken ct)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.ItemId) || !GameCatalog.Items.TryGetValue(req.ItemId, out var def))
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_ITEM", "Valid itemId is required.");
            }

            if (req.Quantity <= 0 || req.Quantity > 1000)
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_QUANTITY", "Quantity must be between 1 and 1000.");
            }

            if (def.BuyPrice <= 0)
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status400BadRequest, "ITEM_NOT_BUYABLE", "This item is not sold in the Farm Shop.");
            }

            long totalCost = (long)def.BuyPrice * req.Quantity;

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var homestead = await _db.Homesteads
                .FromSqlInterpolated($"SELECT * FROM \"Homesteads\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);
            if (homestead == null)
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");
            }

            var player = await DbInventoryHelper.LockPlayerAsync(_db, ownerPlayerId, ct);
            if (player == null)
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            if (player.Gold < totalCost)
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_GOLD", "Insufficient gold.");
            }

            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.EquipmentInstances).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Plots).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Structures).LoadAsync(ct);

            var progressCheck = DeserializeFarmProgress(homestead.FarmProgressJson);
            if (def.Category == ItemCategory.Seed && def.RequiredFarmRank > Math.Max(1, progressCheck.FarmRank))
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status409Conflict, "FARM_RANK_REQUIRED", $"Farm Rank {def.RequiredFarmRank} required.");
            }

            if (!DbInventoryHelper.CanAddItem(player.InventoryStacks, req.ItemId, req.Quantity))
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status409Conflict, "INVENTORY_OVERFLOW", "Inventory stack quantity would exceed maximum limit.");
            }

            player.Gold -= totalCost;
            DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, req.ItemId, req.Quantity);
            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            homestead.UpdatedAtUtc = now;

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            homestead.OwnerPlayer = player;
            var hsDto = MapHomestead(homestead);
            return ServiceResult<FarmActionResponseDto>.Ok(new FarmActionResponseDto
            {
                GoldDelta = -totalCost,
                MessageKey = "status.BOUGHT_ITEM",
                Homestead = hsDto,
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<FarmActionResponseDto>> CompleteOrderAsync(Guid ownerPlayerId, CompleteOrderRequest req, CancellationToken ct)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.OrderId))
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status400BadRequest, "ORDER_NOT_FOUND", "Valid orderId is required.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var homestead = await _db.Homesteads
                .FromSqlInterpolated($"SELECT * FROM \"Homesteads\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);
            if (homestead == null)
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");
            }

            var farmDay = Math.Max(1, homestead.FarmDay);
            var dailyOrders = FarmMath.GenerateDailyOrders(ownerPlayerId, farmDay);
            var targetOrder = dailyOrders.FirstOrDefault(o => string.Equals(o.OrderId, req.OrderId, StringComparison.Ordinal));
            if (targetOrder == null)
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status404NotFound, "ORDER_NOT_FOUND", "Village order not found for today.");
            }

            var progress = DeserializeFarmProgress(homestead.FarmProgressJson);
            if (progress.CompletedOrderIdsToday.Contains(targetOrder.OrderId))
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status409Conflict, "ORDER_ALREADY_COMPLETED", "Order already completed today.");
            }

            var player = await DbInventoryHelper.LockPlayerAsync(_db, ownerPlayerId, ct);
            if (player == null)
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.EquipmentInstances).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Plots).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Structures).LoadAsync(ct);

            foreach (var r in targetOrder.Requirements)
            {
                if (!DbInventoryHelper.TryConsumeItemOrQualityVariant(player.InventoryStacks, r.ItemId, r.Quantity))
                {
                    return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_ITEMS", $"Insufficient {r.ItemId} for village order.");
                }
            }

            if (long.MaxValue - player.Gold < targetOrder.GoldReward)
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status409Conflict, "GOLD_OVERFLOW", "Gold balance would exceed maximum limit.");
            }

            player.Gold += targetOrder.GoldReward;
            var farmingProf = player.Professions.FirstOrDefault(p => p.ProfessionType == ProfessionType.Farming);
            if (farmingProf != null)
            {
                DbInventoryHelper.AddProfessionXp(farmingProf, targetOrder.XpReward);
            }

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            progress.CompletedOrdersCount += 1;
            progress.CompletedOrderIdsToday.Add(targetOrder.OrderId);
            progress.TotalFarmGoldEarned += targetOrder.GoldReward;

            int farmingLv = farmingProf?.Level ?? 1;
            int totalLife = player.Professions.Where(p => p.ProfessionType != ProfessionType.Warrior).Sum(p => p.Level);
            bool hasMonument = homestead.Structures.Any(s => s.StructureType == HomesteadStructureType.GloryMonument);
            FarmMath.EvaluateMilestones(progress, farmingLv, totalLife, hasMonument, now);
            if (progress.FarmEndingCompleted)
            {
                EnsureSkinUnlocked(player, "skin_master_homesteader");
            }

            homestead.FarmProgressJson = JsonSerializer.Serialize(progress, BackendJsonOptions.Default);
            homestead.UpdatedAtUtc = now;

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            homestead.OwnerPlayer = player;
            var hsDto = MapHomestead(homestead);
            await TryInvalidateHomesteadCacheAsync(ownerPlayerId);
            await TrySetCachedHomesteadAsync(hsDto);

            return ServiceResult<FarmActionResponseDto>.Ok(new FarmActionResponseDto
            {
                GoldDelta = targetOrder.GoldReward,
                MessageKey = "status.ORDER_DELIVERED",
                Homestead = hsDto,
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<SleepDayResponseDto>> SleepDayAsync(Guid ownerPlayerId, CancellationToken ct)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var homestead = await _db.Homesteads
                .FromSqlInterpolated($"SELECT * FROM \"Homesteads\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);
            if (homestead == null)
            {
                return ServiceResult<SleepDayResponseDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");
            }

            var player = await DbInventoryHelper.LockPlayerAsync(_db, ownerPlayerId, ct);
            if (player == null)
            {
                return ServiceResult<SleepDayResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.EquipmentInstances).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Plots).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Structures).LoadAsync(ct);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            homestead.FarmDay = Math.Max(1, homestead.FarmDay) + 1;
            homestead.Weather = Random.Shared.NextDouble() < 0.38 ? HomesteadWeather.Rainy : HomesteadWeather.Sunny;

            var pending = DeserializePendingShipment(homestead.PendingShipmentJson);
            long shipmentGold = pending.Sum(p => p.TotalGold);
            if (shipmentGold > 0)
            {
                if (long.MaxValue - player.Gold < shipmentGold)
                {
                    return ServiceResult<SleepDayResponseDto>.Fail(StatusCodes.Status409Conflict, "GOLD_OVERFLOW", "Gold balance would exceed maximum limit.");
                }
                player.Gold += shipmentGold;
            }
            homestead.PendingShipmentJson = "[]";

            int ripenedCount = 0;
            int rainWateredCount = 0;
            foreach (var plot in homestead.Plots)
            {
                if (!string.IsNullOrEmpty(plot.CropId) && plot.PlantedAtUtc.HasValue)
                {
                    var planted = DateTimeUtcHelper.EnsureUtc(plot.PlantedAtUtc.Value);
                    bool wasReady = now >= planted.AddSeconds(plot.GrowthSeconds);
                    plot.PlantedAtUtc = planted.AddSeconds(-FarmMath.OvernightGrowthBonusSeconds);
                    if (!wasReady && now >= plot.PlantedAtUtc.Value.AddSeconds(plot.GrowthSeconds))
                    {
                        ripenedCount++;
                    }
                    if (homestead.Weather == HomesteadWeather.Rainy)
                    {
                        if (!plot.IsWatered)
                        {
                            double elapsed = Math.Max(0.0, (now - plot.PlantedAtUtc.Value).TotalSeconds);
                            double remaining = Math.Max(0.0, plot.GrowthSeconds - elapsed);
                            plot.GrowthSeconds = remaining > 0 ? Math.Max(1, (int)Math.Ceiling(elapsed + remaining / 2.0)) : plot.GrowthSeconds;
                            plot.IsWatered = true;
                            rainWateredCount++;
                        }
                        if (Random.Shared.NextDouble() < 0.28)
                        {
                            plot.Mutations |= CropMutationFlags.Crystal;
                        }
                    }
                }
            }

            int autoWateredCount = rainWateredCount + ApplySprinklersToPlots(homestead.Structures, homestead.Plots, now, onlySingleSprinkler: null);

            var progress = DeserializeFarmProgress(homestead.FarmProgressJson);
            progress.TotalFarmGoldEarned += shipmentGold;
            progress.CompletedOrderIdsToday.Clear();
            int farmingLv = player.Professions.FirstOrDefault(p => p.ProfessionType == ProfessionType.Farming)?.Level ?? 1;
            int totalLife = player.Professions.Where(p => p.ProfessionType != ProfessionType.Warrior).Sum(p => p.Level);
            bool hasMonument = homestead.Structures.Any(s => s.StructureType == HomesteadStructureType.GloryMonument);
            FarmMath.EvaluateMilestones(progress, farmingLv, totalLife, hasMonument, now);
            homestead.FarmProgressJson = JsonSerializer.Serialize(progress, BackendJsonOptions.Default);
            homestead.UpdatedAtUtc = now;

            var fp = AuthAndPlayerService.DeserializeFishingProgress(player.FishingProgressJson);
            var aquariumPassive = FishingMath.ComputeAquariumPassiveBuffs(fp.CaughtFish);
            if (aquariumPassive.DailyGold > 0)
            {
                fp.AquariumPendingGold += aquariumPassive.DailyGold;
                player.FishingProgressJson = JsonSerializer.Serialize(fp, BackendJsonOptions.Default);
            }

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            homestead.OwnerPlayer = player;
            var hsDto = MapHomestead(homestead);
            await TryInvalidateHomesteadCacheAsync(ownerPlayerId);
            await TrySetCachedHomesteadAsync(hsDto);

            return ServiceResult<SleepDayResponseDto>.Ok(new SleepDayResponseDto
            {
                NewFarmDay = homestead.FarmDay,
                ShipmentGoldEarned = shipmentGold,
                CropsRipenedCount = ripenedCount,
                PlotsAutoWateredCount = autoWateredCount,
                Homestead = hsDto,
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<PlayerProfileDto>> UnlockSkinAsync(Guid ownerPlayerId, UnlockSkinRequest req, CancellationToken ct)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.SkinId) || !GameCatalog.Skins.TryGetValue(req.SkinId, out var skinDef))
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status404NotFound, "SKIN_NOT_FOUND", "Cosmetic skin not found.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await DbInventoryHelper.LockPlayerAsync(_db, ownerPlayerId, ct);
            if (player == null)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.EquipmentInstances).LoadAsync(ct);

            var unlocked = AuthAndPlayerService.DeserializeUnlockedSkins(player.UnlockedSkinsJson);
            if (unlocked.Contains(skinDef.Id))
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status409Conflict, "SKIN_ALREADY_UNLOCKED", "Skin already unlocked.");
            }

            if (skinDef.RequiresFarmEnding)
            {
                var homestead = await _db.Homesteads.AsNoTracking().FirstOrDefaultAsync(h => h.OwnerPlayerId == ownerPlayerId, ct);
                var progress = DeserializeFarmProgress(homestead?.FarmProgressJson);
                if (!progress.FarmEndingCompleted)
                {
                    return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status409Conflict, "SKIN_REQUIRES_ENDING", "Complete the Farm Ending to unlock this skin.");
                }
            }

            if (skinDef.BuyPrice > 0)
            {
                if (player.Gold < skinDef.BuyPrice)
                {
                    return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_GOLD", "Insufficient gold.");
                }
                player.Gold -= skinDef.BuyPrice;
            }

            EnsureSkinUnlocked(player, skinDef.Id);
            player.EquippedSkinId = skinDef.Id;
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<PlayerProfileDto>.Ok(AuthAndPlayerService.MapProfile(player, DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime)));
        }

        public async Task<ServiceResult<PlayerProfileDto>> EquipSkinAsync(Guid ownerPlayerId, EquipSkinRequest req, CancellationToken ct)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.SkinId) || !GameCatalog.Skins.ContainsKey(req.SkinId))
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status404NotFound, "SKIN_NOT_FOUND", "Cosmetic skin not found.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await DbInventoryHelper.LockPlayerAsync(_db, ownerPlayerId, ct);
            if (player == null)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.EquipmentInstances).LoadAsync(ct);

            var unlocked = AuthAndPlayerService.DeserializeUnlockedSkins(player.UnlockedSkinsJson);
            if (!unlocked.Contains(req.SkinId))
            {
                var skinDef = GameCatalog.Skins[req.SkinId];
                if (skinDef.BuyPrice <= 0 && !skinDef.RequiresFarmEnding)
                {
                    EnsureSkinUnlocked(player, req.SkinId);
                }
                else
                {
                    return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status409Conflict, "SKIN_LOCKED", "You have not unlocked this skin yet.");
                }
            }

            player.EquippedSkinId = req.SkinId;
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<PlayerProfileDto>.Ok(AuthAndPlayerService.MapProfile(player, DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime)));
        }

        public static List<PendingShipmentItemDto> DeserializePendingShipment(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new List<PendingShipmentItemDto>();
            try
            {
                return JsonSerializer.Deserialize<List<PendingShipmentItemDto>>(json, BackendJsonOptions.Default) ?? new List<PendingShipmentItemDto>();
            }
            catch
            {
                return new List<PendingShipmentItemDto>();
            }
        }

        public async Task<ServiceResult<HomesteadDto>> UpgradePlotSoilAsync(Guid ownerPlayerId, UpgradePlotSoilRequest req, CancellationToken ct)
        {
            const int maxPlotCount = HomesteadGridMath.GridWidth * HomesteadGridMath.GridHeight;
            if (req == null || req.PlotIndex < 0 || req.PlotIndex >= maxPlotCount)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_PLOT", "Invalid plot index.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var homestead = await _db.Homesteads
                .FromSqlInterpolated($"SELECT * FROM \"Homesteads\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);
            if (homestead == null) return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");

            var plot = await _db.HomesteadPlots
                .FromSqlInterpolated($"SELECT * FROM \"HomesteadPlots\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} AND \"PlotIndex\" = {req.PlotIndex} FOR UPDATE")
                .FirstOrDefaultAsync(ct);
            if (plot == null) return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_PLOT", "Plot not found.");

            if (plot.SoilTier >= SoilTier.CrystalGold)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "SOIL_MAX_TIER", "This plot soil is already at maximum tier.");
            }

            var targetTier = plot.SoilTier + 1;
            var cost = FarmMath.GetSoilUpgradeCost(targetTier);
            var progress = DeserializeFarmProgress(homestead.FarmProgressJson);
            if (Math.Max(1, progress.FarmRank) < cost.RequiredRank)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "FARM_RANK_REQUIRED", $"Farm Rank {cost.RequiredRank} required.");
            }

            var player = await DbInventoryHelper.LockPlayerAsync(_db, ownerPlayerId, ct);
            if (player.Gold < cost.GoldCost)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_GOLD", "Insufficient gold.");
            }

            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            if (DbInventoryHelper.GetItemQuantity(player.InventoryStacks, cost.Mat1Id) < cost.Mat1Qty ||
                DbInventoryHelper.GetItemQuantity(player.InventoryStacks, cost.Mat2Id) < cost.Mat2Qty)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_MATERIALS", "Insufficient materials.");
            }

            player.Gold -= cost.GoldCost;
            DbInventoryHelper.TryConsumeItem(player.InventoryStacks, cost.Mat1Id, cost.Mat1Qty);
            DbInventoryHelper.TryConsumeItem(player.InventoryStacks, cost.Mat2Id, cost.Mat2Qty);
            plot.SoilTier = targetTier;
            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            homestead.UpdatedAtUtc = now;

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            await _db.Entry(homestead).Collection(h => h.Plots).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Structures).LoadAsync(ct);
            homestead.OwnerPlayer = player;
            var dto = MapHomestead(homestead);
            await TryInvalidateHomesteadCacheAsync(ownerPlayerId);
            await TrySetCachedHomesteadAsync(dto);
            return ServiceResult<HomesteadDto>.Ok(dto);
        }

        public async Task<ServiceResult<FarmActionResponseDto>> UpgradeToolAsync(Guid ownerPlayerId, UpgradeToolRequest req, CancellationToken ct)
        {
            if (req == null || !Enum.IsDefined(typeof(FarmToolTier), req.TargetTier) || req.TargetTier <= FarmToolTier.BasicSingle)
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_REQUEST", "Valid target FarmToolTier required.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var homestead = await _db.Homesteads
                .FromSqlInterpolated($"SELECT * FROM \"Homesteads\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);
            if (homestead == null) return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");

            var progress = DeserializeFarmProgress(homestead.FarmProgressJson);
            if (progress.ToolTier >= req.TargetTier)
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status409Conflict, "TOOL_MAX_TIER", "Farm tool is already at or above this tier.");
            }

            var cost = FarmMath.GetToolUpgradeCost(req.TargetTier);
            if (Math.Max(1, progress.FarmRank) < cost.RequiredRank)
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status409Conflict, "FARM_RANK_REQUIRED", $"Farm Rank {cost.RequiredRank} required.");
            }

            var player = await DbInventoryHelper.LockPlayerAsync(_db, ownerPlayerId, ct);
            if (player.Gold < cost.GoldCost)
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_GOLD", "Insufficient gold.");
            }

            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.EquipmentInstances).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Plots).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Structures).LoadAsync(ct);

            if (DbInventoryHelper.GetItemQuantity(player.InventoryStacks, cost.Mat1Id) < cost.Mat1Qty ||
                DbInventoryHelper.GetItemQuantity(player.InventoryStacks, cost.Mat2Id) < cost.Mat2Qty)
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_MATERIALS", "Insufficient materials.");
            }

            player.Gold -= cost.GoldCost;
            DbInventoryHelper.TryConsumeItem(player.InventoryStacks, cost.Mat1Id, cost.Mat1Qty);
            DbInventoryHelper.TryConsumeItem(player.InventoryStacks, cost.Mat2Id, cost.Mat2Qty);
            progress.ToolTier = req.TargetTier;
            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            homestead.FarmProgressJson = JsonSerializer.Serialize(progress, BackendJsonOptions.Default);
            homestead.UpdatedAtUtc = now;

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            homestead.OwnerPlayer = player;
            var hsDto = MapHomestead(homestead);
            await TryInvalidateHomesteadCacheAsync(ownerPlayerId);
            await TrySetCachedHomesteadAsync(hsDto);
            return ServiceResult<FarmActionResponseDto>.Ok(new FarmActionResponseDto
            {
                GoldDelta = -cost.GoldCost,
                MessageKey = "status.TOOL_UPGRADED",
                Homestead = hsDto,
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<FarmActionResponseDto>> RankUpAsync(Guid ownerPlayerId, CancellationToken ct)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var homestead = await _db.Homesteads
                .FromSqlInterpolated($"SELECT * FROM \"Homesteads\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);
            if (homestead == null) return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");

            var player = await DbInventoryHelper.LockPlayerAsync(_db, ownerPlayerId, ct);
            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.EquipmentInstances).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Plots).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Structures).LoadAsync(ct);

            var progress = DeserializeFarmProgress(homestead.FarmProgressJson);
            int farmingLv = player.Professions.FirstOrDefault(p => p.ProfessionType == ProfessionType.Farming)?.Level ?? 1;
            int totalLife = player.Professions.Where(p => p.ProfessionType != ProfessionType.Warrior).Sum(p => p.Level);
            bool hasMonument = homestead.Structures.Any(s => s.StructureType == HomesteadStructureType.GloryMonument);
            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            FarmMath.EvaluateMilestones(progress, farmingLv, totalLife, hasMonument, now);

            if (!FarmMath.CanRankUp(progress, farmingLv, out int nextRank))
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status409Conflict, "RANK_CONDITIONS_NOT_MET", "Rank-up requirements not met yet.");
            }

            progress.FarmRank = nextRank;
            homestead.FarmProgressJson = JsonSerializer.Serialize(progress, BackendJsonOptions.Default);
            homestead.UpdatedAtUtc = now;

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            homestead.OwnerPlayer = player;
            var hsDto = MapHomestead(homestead);
            await TryInvalidateHomesteadCacheAsync(ownerPlayerId);
            await TrySetCachedHomesteadAsync(hsDto);
            return ServiceResult<FarmActionResponseDto>.Ok(new FarmActionResponseDto
            {
                GoldDelta = 0,
                MessageKey = "status.RANK_UP_SUCCESS",
                Homestead = hsDto,
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<FarmActionResponseDto>> ClaimAlmanacPouchAsync(Guid ownerPlayerId, ClaimAlmanacPouchRequest req, CancellationToken ct)
        {
            string baseCropId = FarmMath.GetBaseCropItemId(req?.BaseCropItemId);
            if (string.IsNullOrWhiteSpace(baseCropId) || !FarmMath.AllBaseCropIds.Contains(baseCropId))
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_ITEM", "Valid crop ID required.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var homestead = await _db.Homesteads
                .FromSqlInterpolated($"SELECT * FROM \"Homesteads\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);
            if (homestead == null) return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");

            var progress = DeserializeFarmProgress(homestead.FarmProgressJson);
            var entry = progress.Almanac.FirstOrDefault(a => a.BaseCropItemId == baseCropId);
            if (entry == null || !FarmMath.HasAllBaseMutations(entry.DiscoveredMutations))
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status409Conflict, "ALMANAC_INCOMPLETE", "Discover all 4 mutations for this crop first.");
            }
            if (entry.PouchRewardClaimed)
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status409Conflict, "POUCH_ALREADY_CLAIMED", "Mystery pouch reward already claimed for this crop.");
            }

            var player = await DbInventoryHelper.LockPlayerAsync(_db, ownerPlayerId, ct);
            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.EquipmentInstances).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Plots).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Structures).LoadAsync(ct);

            entry.PouchRewardClaimed = true;
            DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, "item_mystery_seed_pouch", 1);
            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            homestead.FarmProgressJson = JsonSerializer.Serialize(progress, BackendJsonOptions.Default);
            homestead.UpdatedAtUtc = now;

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            homestead.OwnerPlayer = player;
            var hsDto = MapHomestead(homestead);
            await TryInvalidateHomesteadCacheAsync(ownerPlayerId);
            await TrySetCachedHomesteadAsync(hsDto);
            return ServiceResult<FarmActionResponseDto>.Ok(new FarmActionResponseDto
            {
                GoldDelta = 0,
                MessageKey = "status.POUCH_CLAIMED",
                Homestead = hsDto,
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<OpenMysteryPouchResponseDto>> OpenMysteryPouchAsync(Guid ownerPlayerId, CancellationToken ct)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await DbInventoryHelper.LockPlayerAsync(_db, ownerPlayerId, ct);
            if (player == null) return ServiceResult<OpenMysteryPouchResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");

            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.EquipmentInstances).LoadAsync(ct);

            if (!DbInventoryHelper.TryConsumeItem(player.InventoryStacks, "item_mystery_seed_pouch", 1))
            {
                return ServiceResult<OpenMysteryPouchResponseDto>.Fail(StatusCodes.Status409Conflict, "NO_MYSTERY_POUCH", "No Mystery Seed Pouch in inventory.");
            }

            string grantedSeed = FarmMath.LegendarySeedIds[Random.Shared.Next(FarmMath.LegendarySeedIds.Length)];
            DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, grantedSeed, 1);
            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<OpenMysteryPouchResponseDto>.Ok(new OpenMysteryPouchResponseDto
            {
                GrantedSeedId = grantedSeed,
                Quantity = 1,
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<FarmActionResponseDto>> SellMutatedCropAsync(Guid ownerPlayerId, SellMutatedCropRequest req, CancellationToken ct)
        {
            if (req == null || req.MutatedCropId == Guid.Empty)
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status400BadRequest, "MUTATED_CROP_NOT_FOUND", "Valid mutatedCropId required.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var homestead = await _db.Homesteads
                .FromSqlInterpolated($"SELECT * FROM \"Homesteads\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);
            if (homestead == null) return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");

            var mutated = DeserializeMutatedCrops(homestead.MutatedCropsJson);
            var target = mutated.FirstOrDefault(m => m.Id == req.MutatedCropId);
            if (target == null)
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status404NotFound, "MUTATED_CROP_NOT_FOUND", "Mutated crop not found.");
            }

            var player = await DbInventoryHelper.LockPlayerAsync(_db, ownerPlayerId, ct);
            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.EquipmentInstances).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Plots).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Structures).LoadAsync(ct);

            if (long.MaxValue - player.Gold < target.TotalSellPrice)
            {
                return ServiceResult<FarmActionResponseDto>.Fail(StatusCodes.Status409Conflict, "GOLD_OVERFLOW", "Gold balance would exceed maximum limit.");
            }

            mutated.Remove(target);
            player.Gold += target.TotalSellPrice;
            var progress = DeserializeFarmProgress(homestead.FarmProgressJson);
            progress.TotalFarmGoldEarned += target.TotalSellPrice;
            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);

            homestead.MutatedCropsJson = JsonSerializer.Serialize(mutated, BackendJsonOptions.Default);
            homestead.FarmProgressJson = JsonSerializer.Serialize(progress, BackendJsonOptions.Default);
            homestead.UpdatedAtUtc = now;

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            homestead.OwnerPlayer = player;
            var hsDto = MapHomestead(homestead);
            await TryInvalidateHomesteadCacheAsync(ownerPlayerId);
            await TrySetCachedHomesteadAsync(hsDto);
            return ServiceResult<FarmActionResponseDto>.Ok(new FarmActionResponseDto
            {
                GoldDelta = target.TotalSellPrice,
                MessageKey = "status.MUTATED_SOLD",
                Homestead = hsDto,
                Profile = AuthAndPlayerService.MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<HomesteadDto>> SetWeatherAsync(Guid ownerPlayerId, HomesteadWeather weather, CancellationToken ct)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var homestead = await _db.Homesteads
                .FromSqlInterpolated($"SELECT * FROM \"Homesteads\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);
            if (homestead == null) return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");

            await _db.Entry(homestead).Reference(h => h.OwnerPlayer).LoadAsync(ct);
            if (homestead.OwnerPlayer != null) await _db.Entry(homestead.OwnerPlayer).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Plots).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Structures).LoadAsync(ct);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            homestead.Weather = weather;
            if (weather == HomesteadWeather.Rainy)
            {
                foreach (var plot in homestead.Plots)
                {
                    if (!string.IsNullOrEmpty(plot.CropId) && plot.PlantedAtUtc.HasValue && !plot.IsWatered)
                    {
                        var planted = DateTimeUtcHelper.EnsureUtc(plot.PlantedAtUtc.Value);
                        double elapsed = Math.Max(0.0, (now - planted).TotalSeconds);
                        double remaining = Math.Max(0.0, plot.GrowthSeconds - elapsed);
                        plot.GrowthSeconds = remaining > 0 ? Math.Max(1, (int)Math.Ceiling(elapsed + remaining / 2.0)) : plot.GrowthSeconds;
                        plot.IsWatered = true;
                    }
                }
            }
            homestead.UpdatedAtUtc = now;

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var dto = MapHomestead(homestead);
            await TryInvalidateHomesteadCacheAsync(ownerPlayerId);
            await TrySetCachedHomesteadAsync(dto);
            return ServiceResult<HomesteadDto>.Ok(dto);
        }

        public async Task<ServiceResult<BatchPlotActionResponseDto>> BatchActionAsync(Guid ownerPlayerId, BatchPlotActionRequest req, CancellationToken ct)
        {
            if (req == null || req.PlotIndices == null || req.PlotIndices.Count == 0)
            {
                return ServiceResult<BatchPlotActionResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_REQUEST", "PlotIndices required.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var homestead = await _db.Homesteads
                .FromSqlInterpolated($"SELECT * FROM \"Homesteads\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);
            if (homestead == null) return ServiceResult<BatchPlotActionResponseDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");

            var player = await DbInventoryHelper.LockPlayerAsync(_db, ownerPlayerId, ct);
            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.EquipmentInstances).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Plots).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Structures).LoadAsync(ct);

            var progress = DeserializeFarmProgress(homestead.FarmProgressJson);
            int maxTiles = progress.ToolTier switch
            {
                FarmToolTier.WideRow3 => 3,
                FarmToolTier.MasterArea3x3 => 9,
                _ => 1
            };

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            var farmingProf = player.Professions.FirstOrDefault(p => p.ProfessionType == ProfessionType.Farming);
            var mutated = DeserializeMutatedCrops(homestead.MutatedCropsJson);
            var resp = new BatchPlotActionResponseDto();

            foreach (int idx in req.PlotIndices.Distinct().Take(maxTiles))
            {
                var plot = homestead.Plots.FirstOrDefault(p => p.PlotIndex == idx);
                if (plot == null) continue;

                if (!string.IsNullOrEmpty(plot.CropId) && plot.PlantedAtUtc.HasValue)
                {
                    var readyAt = DateTimeUtcHelper.EnsureUtc(plot.PlantedAtUtc.Value).AddSeconds(plot.GrowthSeconds);
                    if (now >= readyAt && GameCatalog.TryGetCropBySeedOrCropId(plot.CropId, out var harvestCrop))
                    {
                        var harvested = HarvestPlotInternal(homestead, player, plot, harvestCrop, farmingProf, progress, mutated, now);
                        resp.HarvestedCount++;
                        if (harvested.Mutations != CropMutationFlags.None) resp.MutatedHarvestCount++;
                        resp.HarvestedMessages.Add($"{harvested.ItemId}:{harvested.Quantity}:{(int)harvested.Mutations}");
                        continue;
                    }

                    if (!plot.IsWatered)
                    {
                        var plantedAt = DateTimeUtcHelper.EnsureUtc(plot.PlantedAtUtc.Value);
                        double elapsed = Math.Max(0.0, (now - plantedAt).TotalSeconds);
                        double remaining = Math.Max(0.0, plot.GrowthSeconds - elapsed);
                        plot.GrowthSeconds = remaining > 0 ? Math.Max(1, (int)Math.Ceiling(elapsed + remaining / 2.0)) : plot.GrowthSeconds;
                        plot.IsWatered = true;
                        if (farmingProf != null) DbInventoryHelper.AddProfessionXp(farmingProf, 10);
                        resp.WateredCount++;
                        continue;
                    }
                }
                else if (!string.IsNullOrEmpty(req.SelectedItemId) &&
                         GameCatalog.Crops.TryGetValue(req.SelectedItemId, out var seedCrop) &&
                         DbInventoryHelper.TryConsumeItem(player.InventoryStacks, req.SelectedItemId, 1))
                {
                    PlantPlotInternal(homestead, plot, seedCrop, progress, now);
                    resp.PlantedCount++;
                }
            }

            int updatedFarmingLv = farmingProf?.Level ?? 1;
            int totalLife = player.Professions.Where(p => p.ProfessionType != ProfessionType.Warrior).Sum(p => p.Level);
            bool hasMonument = homestead.Structures.Any(s => s.StructureType == HomesteadStructureType.GloryMonument);
            FarmMath.EvaluateMilestones(progress, updatedFarmingLv, totalLife, hasMonument, now);
            if (progress.FarmEndingCompleted) EnsureSkinUnlocked(player, "skin_master_homesteader");

            homestead.MutatedCropsJson = JsonSerializer.Serialize(mutated, BackendJsonOptions.Default);
            homestead.FarmProgressJson = JsonSerializer.Serialize(progress, BackendJsonOptions.Default);
            homestead.UpdatedAtUtc = now;

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            homestead.OwnerPlayer = player;
            resp.Homestead = MapHomestead(homestead);
            resp.Profile = AuthAndPlayerService.MapProfile(player, now);
            await TryInvalidateHomesteadCacheAsync(ownerPlayerId);
            await TrySetCachedHomesteadAsync(resp.Homestead);
            return ServiceResult<BatchPlotActionResponseDto>.Ok(resp);
        }

        private static List<MutatedCropInstanceDto> DeserializeMutatedCrops(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new List<MutatedCropInstanceDto>();
            try
            {
                return JsonSerializer.Deserialize<List<MutatedCropInstanceDto>>(json, BackendJsonOptions.Default) ?? new List<MutatedCropInstanceDto>();
            }
            catch
            {
                return new List<MutatedCropInstanceDto>();
            }
        }

        private static void PlantPlotInternal(
            HomesteadEntity homestead,
            HomesteadPlotEntity plot,
            CropDefinition crop,
            FarmProgressDto progress,
            DateTime now)
        {
            plot.CropId = crop.CropItemId;
            plot.PlantedAtUtc = now;
            plot.GrowthSeconds = crop.GrowthSeconds;
            plot.IsWatered = false;
            plot.StealCount = 0;
            plot.FertilizerId = null;
            plot.Mutations = FarmMath.RollCropMutations(plot.SoilTier, null, homestead.Weather, isNight: false, progress.FarmRank, () => Random.Shared.NextDouble());

            var farmPlotStruct = homestead.Structures.FirstOrDefault(s => s.StructureType == HomesteadStructureType.FarmPlot && s.LinkedPlotIndex == plot.PlotIndex);
            bool hasSprinkler = farmPlotStruct != null && homestead.Structures.Any(s => s.StructureType == HomesteadStructureType.Sprinkler && FarmMath.IsWithinSprinklerRange(s.GridX, s.GridY, farmPlotStruct.GridX, farmPlotStruct.GridY));
            if (hasSprinkler || homestead.Weather == HomesteadWeather.Rainy)
            {
                plot.GrowthSeconds = Math.Max(1, (int)Math.Ceiling(plot.GrowthSeconds / 2.0));
                plot.IsWatered = true;
            }
        }

        private (string ItemId, int Quantity, CropQuality Quality, CropMutationFlags Mutations, long MutatedSellPrice) HarvestPlotInternal(
            HomesteadEntity homestead,
            PlayerEntity player,
            HomesteadPlotEntity plot,
            CropDefinition crop,
            PlayerProfessionEntity farmingProf,
            FarmProgressDto progress,
            List<MutatedCropInstanceDto> mutated,
            DateTime now)
        {
            int farmingLevel = farmingProf?.Level ?? 1;
            var quality = FarmMath.ComputeQualityTier(farmingLevel, plot.FertilizerId, Random.Shared.NextDouble());
            var gearAgg = player.EquipmentInstances != null
                ? BlacksmithMath.ComputeEquippedGearAggregates(player.EquipmentInstances.Select(AuthAndPlayerService.MapEquipment))
                : new EquipmentCombatAggregates();
            var elixirLife = CookingAlchemyMath.ComputeActiveElixirLifeSkillBonuses(
                AuthAndPlayerService.DeserializeActiveElixir(player.ActiveElixirJson, now),
                now);
            float totalYieldChance = gearAgg.FarmYieldBonus + elixirLife.FarmExtraYieldChance;
            float totalMutationBonus = gearAgg.FarmMutationBonus + elixirLife.FarmMutationBonus;
            int extraAmberYield = totalYieldChance > 0.01f && Random.Shared.NextDouble() < totalYieldChance ? 1 : 0;
            int yield = crop.HarvestYield + FarmMath.GetSoilYieldBonus(plot.SoilTier) + extraAmberYield;
            string awardedCropId = FarmMath.GetCropItemIdForQuality(crop.CropItemId, quality);
            var finalMutations = plot.Mutations | FarmMath.RollCropMutations(
                plot.SoilTier,
                plot.FertilizerId,
                homestead.Weather,
                isNight: false,
                progress.FarmRank,
                totalMutationBonus > 0.001f
                    ? (Func<double>)(() => Math.Max(0.0, Random.Shared.NextDouble() - totalMutationBonus))
                    : () => Random.Shared.NextDouble());

            long mutatedSellPrice = 0;
            if (finalMutations != CropMutationFlags.None)
            {
                long unitPrice = FarmMath.ComputeMutatedUnitPrice(awardedCropId, finalMutations);
                mutatedSellPrice = unitPrice * yield;
                mutated.Add(new MutatedCropInstanceDto
                {
                    Id = Guid.NewGuid(),
                    BaseCropItemId = crop.CropItemId,
                    Quality = quality,
                    Mutations = finalMutations,
                    Quantity = yield,
                    UnitSellPrice = unitPrice,
                    TotalSellPrice = mutatedSellPrice,
                    HarvestedAtUtc = now
                });

                progress.Almanac ??= new List<CropAlmanacEntryDto>();
                var entry = progress.Almanac.FirstOrDefault(a => a.BaseCropItemId == crop.CropItemId);
                if (entry == null)
                {
                    entry = new CropAlmanacEntryDto { BaseCropItemId = crop.CropItemId, DiscoveredMutations = finalMutations };
                    progress.Almanac.Add(entry);
                }
                else
                {
                    entry.DiscoveredMutations |= finalMutations;
                }
                progress.TotalMutationsDiscoveredCount = FarmMath.CountTotalDiscoveredMutations(progress.Almanac);
            }
            else
            {
                DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, awardedCropId, yield);
            }

            if (crop.BonusSeedChance > 0)
            {
                DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, crop.SeedItemId, crop.BonusSeedChance);
            }

            if (farmingProf != null) DbInventoryHelper.AddProfessionXp(farmingProf, 20);
            progress.TotalCropsHarvested++;
            if (!progress.HarvestedBaseCropIds.Contains(crop.CropItemId))
            {
                progress.HarvestedBaseCropIds.Add(crop.CropItemId);
            }
            if (quality == CropQuality.Gold) progress.GoldenCropsHarvested++;

            plot.CropId = null;
            plot.PlantedAtUtc = null;
            plot.GrowthSeconds = 0;
            plot.IsWatered = false;
            plot.StealCount = 0;
            plot.FertilizerId = null;
            plot.Mutations = CropMutationFlags.None;

            return (awardedCropId, yield, quality, finalMutations, mutatedSellPrice);
        }

        public static FarmProgressDto DeserializeFarmProgress(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new FarmProgressDto();
            try
            {
                var parsed = JsonSerializer.Deserialize<FarmProgressDto>(json, BackendJsonOptions.Default) ?? new FarmProgressDto();
                parsed.HarvestedBaseCropIds ??= new List<string>();
                parsed.CompletedOrderIdsToday ??= new List<string>();
                parsed.DailyOrders ??= new List<VillageOrderDto>();
                parsed.Almanac ??= new List<CropAlmanacEntryDto>();
                if (parsed.FarmRank < 1) parsed.FarmRank = 1;
                if (!Enum.IsDefined(typeof(FarmToolTier), parsed.ToolTier)) parsed.ToolTier = FarmToolTier.BasicSingle;
                return parsed;
            }
            catch
            {
                return new FarmProgressDto();
            }
        }

        public static void EnsureSkinUnlocked(PlayerEntity player, string skinId)
        {
            if (player == null || string.IsNullOrWhiteSpace(skinId)) return;
            var unlocked = AuthAndPlayerService.DeserializeUnlockedSkins(player.UnlockedSkinsJson);
            if (!unlocked.Contains(skinId))
            {
                unlocked.Add(skinId);
                player.UnlockedSkinsJson = JsonSerializer.Serialize(unlocked, BackendJsonOptions.Default);
            }
        }

        private static int ApplySprinklersToPlots(
            ICollection<HomesteadStructureEntity> structures,
            ICollection<HomesteadPlotEntity> plots,
            DateTime now,
            HomesteadStructureEntity onlySingleSprinkler)
        {
            var sprinklers = onlySingleSprinkler != null
                ? new List<HomesteadStructureEntity> { onlySingleSprinkler }
                : structures.Where(s => s.StructureType == HomesteadStructureType.Sprinkler).ToList();

            if (sprinklers.Count == 0) return 0;

            int watered = 0;
            foreach (var farmStruct in structures.Where(s => s.StructureType == HomesteadStructureType.FarmPlot && s.LinkedPlotIndex.HasValue))
            {
                bool inRange = sprinklers.Any(sp => FarmMath.IsWithinSprinklerRange(sp.GridX, sp.GridY, farmStruct.GridX, farmStruct.GridY));
                if (!inRange) continue;

                var plot = plots.FirstOrDefault(p => p.PlotIndex == farmStruct.LinkedPlotIndex.Value);
                if (plot == null || string.IsNullOrEmpty(plot.CropId) || !plot.PlantedAtUtc.HasValue || plot.IsWatered)
                {
                    continue;
                }

                var planted = DateTimeUtcHelper.EnsureUtc(plot.PlantedAtUtc.Value);
                double elapsed = Math.Max(0.0, (now - planted).TotalSeconds);
                double remaining = Math.Max(0.0, plot.GrowthSeconds - elapsed);
                plot.GrowthSeconds = remaining > 0
                    ? Math.Max(1, (int)Math.Ceiling(elapsed + remaining / 2.0))
                    : plot.GrowthSeconds;
                plot.IsWatered = true;
                watered++;
            }

            return watered;
        }

        public async Task<ServiceResult<HomesteadDto>> PlaceStructureAsync(Guid ownerPlayerId, PlaceStructureRequest req, CancellationToken ct)
        {
            if (req == null || !Enum.IsDefined(typeof(HomesteadStructureType), req.StructureType) || !GameCatalog.Structures.TryGetValue(req.StructureType, out var def))
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_STRUCTURE", "Invalid homestead structure type.");
            }

            if (!HomesteadGridMath.IsInBounds(req.GridX, req.GridY))
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "GRID_OUT_OF_BOUNDS", "Grid coordinates are outside the 20x20 homestead bounds.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var homestead = await _db.Homesteads
                .FromSqlInterpolated($"SELECT * FROM \"Homesteads\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (homestead == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");
            }

            await _db.Entry(homestead).Collection(h => h.Structures).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Plots).LoadAsync(ct);

            if (homestead.Structures.Any(s => s.GridX == req.GridX && s.GridY == req.GridY))
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "CELL_OCCUPIED", "Target grid cell is already occupied.");
            }

            var player = await DbInventoryHelper.LockPlayerAsync(_db, ownerPlayerId, ct);
            if (player == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);

            if (def.GoldCost > 0)
            {
                if (player.Gold < def.GoldCost)
                {
                    return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_GOLD", $"Insufficient gold ({def.GoldCost} required).");
                }
                player.Gold -= def.GoldCost;
            }

            foreach (var cost in def.BuildCosts)
            {
                if (!DbInventoryHelper.TryConsumeItemOrQualityVariant(player.InventoryStacks, cost.ItemId, cost.Quantity))
                {
                    return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_MATERIALS", $"Insufficient {cost.ItemId} to build {req.StructureType}.");
                }
            }

            int? linkedPlotIndex = null;
            if (req.StructureType == HomesteadStructureType.FarmPlot)
            {
                var usedIndices = homestead.Plots.Select(p => p.PlotIndex).ToHashSet();
                int maxPlots = HomesteadGridMath.GridWidth * HomesteadGridMath.GridHeight;
                int nextPlotIndex = -1;
                for (int idx = 0; idx < maxPlots; idx++)
                {
                    if (!usedIndices.Contains(idx))
                    {
                        nextPlotIndex = idx;
                        break;
                    }
                }

                if (nextPlotIndex < 0)
                {
                    return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "PLOT_LIMIT_REACHED", "Maximum number of farm plots reached.");
                }

                linkedPlotIndex = nextPlotIndex;
                var plotEntity = new HomesteadPlotEntity
                {
                    Id = Guid.NewGuid(),
                    OwnerPlayerId = ownerPlayerId,
                    PlotIndex = nextPlotIndex,
                    CropId = null,
                    PlantedAtUtc = null,
                    GrowthSeconds = 0,
                    IsWatered = false,
                    StealCount = 0
                };
                homestead.Plots.Add(plotEntity);
                _db.HomesteadPlots.Add(plotEntity);
            }

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            var structure = new HomesteadStructureEntity
            {
                Id = Guid.NewGuid(),
                OwnerPlayerId = ownerPlayerId,
                StructureType = req.StructureType,
                GridX = req.GridX,
                GridY = req.GridY,
                RotationDegrees = HomesteadGridMath.NormalizeRotation(req.RotationDegrees),
                LinkedPlotIndex = linkedPlotIndex,
                PlacedAtUtc = now
            };

            homestead.Structures.Add(structure);
            _db.HomesteadStructures.Add(structure);
            homestead.UpdatedAtUtc = now;

            if (req.StructureType == HomesteadStructureType.Sprinkler)
            {
                ApplySprinklersToPlots(homestead.Structures, homestead.Plots, now, onlySingleSprinkler: structure);
            }

            if (req.StructureType == HomesteadStructureType.GloryMonument)
            {
                var progress = DeserializeFarmProgress(homestead.FarmProgressJson);
                int farmingLv = player.Professions.FirstOrDefault(p => p.ProfessionType == ProfessionType.Farming)?.Level ?? 1;
                int totalLife = player.Professions.Where(p => p.ProfessionType != ProfessionType.Warrior).Sum(p => p.Level);
                FarmMath.EvaluateMilestones(progress, farmingLv, totalLife, hasGloryMonument: true, now);
                if (progress.FarmEndingCompleted)
                {
                    EnsureSkinUnlocked(player, "skin_master_homesteader");
                }
                homestead.FarmProgressJson = JsonSerializer.Serialize(progress, BackendJsonOptions.Default);
            }

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            homestead.OwnerPlayer = player;
            var dto = MapHomestead(homestead);
            await TryInvalidateHomesteadCacheAsync(ownerPlayerId);
            await TrySetCachedHomesteadAsync(dto);

            await BroadcastHomesteadEventAsync(ownerPlayerId, ownerPlayerId, player.DisplayName, "PlaceStructure", linkedPlotIndex ?? -1, req.StructureType.ToString(), now, ct);

            return ServiceResult<HomesteadDto>.Ok(dto);
        }

        public async Task<ServiceResult<HomesteadDto>> MoveStructureAsync(Guid ownerPlayerId, Guid structureId, MoveStructureRequest req, CancellationToken ct)
        {
            if (req == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_REQUEST", "Request body is required.");
            }

            if (!HomesteadGridMath.IsInBounds(req.GridX, req.GridY))
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "GRID_OUT_OF_BOUNDS", "Grid coordinates are outside the 20x20 homestead bounds.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var homestead = await _db.Homesteads
                .FromSqlInterpolated($"SELECT * FROM \"Homesteads\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (homestead == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");
            }

            await _db.Entry(homestead).Collection(h => h.Structures).LoadAsync(ct);

            var structure = homestead.Structures.FirstOrDefault(s => s.Id == structureId);
            if (structure == null)
            {
                bool existsElsewhere = await _db.HomesteadStructures.AsNoTracking().AnyAsync(s => s.Id == structureId, ct);
                return existsElsewhere
                    ? ServiceResult<HomesteadDto>.Fail(StatusCodes.Status403Forbidden, "NOT_HOMESTEAD_OWNER", "You are not the owner of this homestead structure.")
                    : ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "STRUCTURE_NOT_FOUND", "Structure not found.");
            }

            if (homestead.Structures.Any(s => s.Id != structureId && s.GridX == req.GridX && s.GridY == req.GridY))
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "CELL_OCCUPIED", "Target grid cell is already occupied.");
            }

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            structure.GridX = req.GridX;
            structure.GridY = req.GridY;
            structure.RotationDegrees = HomesteadGridMath.NormalizeRotation(req.RotationDegrees);
            homestead.UpdatedAtUtc = now;

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            await _db.Entry(homestead).Reference(h => h.OwnerPlayer).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Plots).LoadAsync(ct);

            var dto = MapHomestead(homestead);
            await TryInvalidateHomesteadCacheAsync(ownerPlayerId);
            await TrySetCachedHomesteadAsync(dto);

            await BroadcastHomesteadEventAsync(ownerPlayerId, ownerPlayerId, homestead.OwnerPlayer?.DisplayName ?? string.Empty, "MoveStructure", structure.LinkedPlotIndex ?? -1, structure.StructureType.ToString(), now, ct);

            return ServiceResult<HomesteadDto>.Ok(dto);
        }

        public async Task<ServiceResult<HomesteadDto>> DemolishStructureAsync(Guid ownerPlayerId, Guid structureId, CancellationToken ct)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var homestead = await _db.Homesteads
                .FromSqlInterpolated($"SELECT * FROM \"Homesteads\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (homestead == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");
            }

            await _db.Entry(homestead).Collection(h => h.Structures).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Plots).LoadAsync(ct);

            var structure = homestead.Structures.FirstOrDefault(s => s.Id == structureId);
            if (structure == null)
            {
                bool existsElsewhere = await _db.HomesteadStructures.AsNoTracking().AnyAsync(s => s.Id == structureId, ct);
                return existsElsewhere
                    ? ServiceResult<HomesteadDto>.Fail(StatusCodes.Status403Forbidden, "NOT_HOMESTEAD_OWNER", "You are not the owner of this homestead structure.")
                    : ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "STRUCTURE_NOT_FOUND", "Structure not found.");
            }

            HomesteadPlotEntity linkedPlot = null;
            if (structure.StructureType == HomesteadStructureType.FarmPlot && structure.LinkedPlotIndex.HasValue)
            {
                linkedPlot = homestead.Plots.FirstOrDefault(p => p.PlotIndex == structure.LinkedPlotIndex.Value);
                if (linkedPlot != null && !string.IsNullOrEmpty(linkedPlot.CropId))
                {
                    return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "PLOT_HAS_CROP", "Cannot demolish a farm plot that currently has a crop.");
                }
            }

            var player = await DbInventoryHelper.LockPlayerAsync(_db, ownerPlayerId, ct);
            if (player == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);

            var refunds = HomesteadGridMath.ComputeDemolishRefund(structure.StructureType);
            foreach (var r in refunds)
            {
                if (!DbInventoryHelper.CanAddItem(player.InventoryStacks, r.ItemId, r.Quantity))
                {
                    return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "INVENTORY_OVERFLOW", "Inventory stack quantity would exceed maximum limit.");
                }
            }

            var structType = structure.StructureType;
            var linkedPlotIdx = structure.LinkedPlotIndex;

            homestead.Structures.Remove(structure);
            _db.HomesteadStructures.Remove(structure);

            if (linkedPlot != null)
            {
                homestead.Plots.Remove(linkedPlot);
                _db.HomesteadPlots.Remove(linkedPlot);
            }

            foreach (var r in refunds)
            {
                DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, r.ItemId, r.Quantity);
            }

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            homestead.UpdatedAtUtc = now;

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            homestead.OwnerPlayer = player;
            var dto = MapHomestead(homestead);
            await TryInvalidateHomesteadCacheAsync(ownerPlayerId);
            await TrySetCachedHomesteadAsync(dto);

            await BroadcastHomesteadEventAsync(ownerPlayerId, ownerPlayerId, player.DisplayName, "DemolishStructure", linkedPlotIdx ?? -1, structType.ToString(), now, ct);

            return ServiceResult<HomesteadDto>.Ok(dto);
        }

        public async Task<ServiceResult<HomesteadDto>> PlantAsync(Guid ownerPlayerId, PlantCropRequest req, CancellationToken ct)
        {
            const int maxPlotCount = HomesteadGridMath.GridWidth * HomesteadGridMath.GridHeight;
            if (req == null || req.PlotIndex < 0 || req.PlotIndex >= maxPlotCount || string.IsNullOrWhiteSpace(req.SeedItemId))
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_PLANT_REQUEST", "Valid plotIndex and seedItemId are required.");
            }

            if (!GameCatalog.Crops.TryGetValue(req.SeedItemId, out var crop))
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_SEED", $"Unknown seed item '{req.SeedItemId}'.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var homestead = await _db.Homesteads
                .FromSqlInterpolated($"SELECT * FROM \"Homesteads\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (homestead == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");
            }

            var plot = await _db.HomesteadPlots
                .FromSqlInterpolated($"SELECT * FROM \"HomesteadPlots\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} AND \"PlotIndex\" = {req.PlotIndex} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (plot == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_PLOT", "Plot not found.");
            }

            if (!string.IsNullOrEmpty(plot.CropId))
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "PLOT_OCCUPIED", "Plot already has a crop.");
            }

            var player = await DbInventoryHelper.LockPlayerAsync(_db, ownerPlayerId, ct);
            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);

            if (!DbInventoryHelper.TryConsumeItem(player.InventoryStacks, req.SeedItemId, 1))
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_SEEDS", $"No {req.SeedItemId} in inventory.");
            }

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            await _db.Entry(homestead).Collection(h => h.Structures).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            var prog = DeserializeFarmProgress(homestead.FarmProgressJson);
            PlantPlotInternal(homestead, plot, crop, prog, now);

            homestead.UpdatedAtUtc = now;

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            await _db.Entry(homestead).Collection(h => h.Plots).LoadAsync(ct);
            homestead.OwnerPlayer = player;
            var dto = MapHomestead(homestead);
            await TryInvalidateHomesteadCacheAsync(ownerPlayerId);
            await TrySetCachedHomesteadAsync(dto);

            return ServiceResult<HomesteadDto>.Ok(dto);
        }

        public Task<ServiceResult<HomesteadDto>> WaterAsync(Guid ownerPlayerId, int plotIndex, CancellationToken ct) =>
            WaterInternalAsync(ownerPlayerId, ownerPlayerId, plotIndex, isVisitorHelp: false, ct);

        public Task<ServiceResult<HomesteadDto>> HelpWaterAsync(Guid visitorPlayerId, Guid ownerPlayerId, int plotIndex, CancellationToken ct) =>
            WaterInternalAsync(ownerPlayerId, visitorPlayerId, plotIndex, isVisitorHelp: true, ct);

        private async Task<ServiceResult<HomesteadDto>> WaterInternalAsync(
            Guid ownerPlayerId,
            Guid actorPlayerId,
            int plotIndex,
            bool isVisitorHelp,
            CancellationToken ct)
        {
            const int maxPlotCount = HomesteadGridMath.GridWidth * HomesteadGridMath.GridHeight;
            if (plotIndex < 0 || plotIndex >= maxPlotCount)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_PLOT", "Invalid plot index.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var homestead = await _db.Homesteads
                .FromSqlInterpolated($"SELECT * FROM \"Homesteads\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (homestead == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");
            }

            if (isVisitorHelp && !homestead.AllowVisitorVisit)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status403Forbidden, "VISIT_DISABLED", "Owner has disabled visitor access to this homestead.");
            }

            var plot = await _db.HomesteadPlots
                .FromSqlInterpolated($"SELECT * FROM \"HomesteadPlots\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} AND \"PlotIndex\" = {plotIndex} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (plot == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_PLOT", "Plot not found.");
            }

            if (string.IsNullOrEmpty(plot.CropId) || !plot.PlantedAtUtc.HasValue)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "PLOT_EMPTY", "Cannot water an empty plot.");
            }

            var actor = await DbInventoryHelper.LockPlayerAsync(_db, actorPlayerId, ct);

            if (actor == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Actor player not found.");
            }

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);

            if (!plot.IsWatered)
            {
                var plantedAt = DateTimeUtcHelper.EnsureUtc(plot.PlantedAtUtc.Value);
                double elapsed = Math.Max(0.0, (now - plantedAt).TotalSeconds);
                double remaining = Math.Max(0.0, plot.GrowthSeconds - elapsed);
                plot.GrowthSeconds = remaining > 0
                    ? Math.Max(1, (int)Math.Ceiling(elapsed + remaining / 2.0))
                    : plot.GrowthSeconds;
                plot.IsWatered = true;
                homestead.UpdatedAtUtc = now;

                await _db.Entry(actor).Collection(p => p.Professions).LoadAsync(ct);
                var farmingProf = actor.Professions.FirstOrDefault(p => p.ProfessionType == ProfessionType.Farming);
                if (farmingProf != null)
                {
                    DbInventoryHelper.AddProfessionXp(farmingProf, 10);
                }

                await _db.SaveChangesAsync(ct);
            }

            await tx.CommitAsync(ct);

            await _db.Entry(homestead).Reference(h => h.OwnerPlayer).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Plots).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Structures).LoadAsync(ct);

            var dto = MapHomestead(homestead);
            await TryInvalidateHomesteadCacheAsync(ownerPlayerId);
            await TrySetCachedHomesteadAsync(dto);

            if (isVisitorHelp)
            {
                await BroadcastHomesteadEventAsync(ownerPlayerId, actorPlayerId, actor.DisplayName, "HelpWater", plotIndex, plot.CropId ?? string.Empty, now, ct);
            }

            return ServiceResult<HomesteadDto>.Ok(dto);
        }

        public async Task<ServiceResult<HomesteadDto>> HarvestAsync(Guid ownerPlayerId, int plotIndex, CancellationToken ct)
        {
            const int maxPlotCount = HomesteadGridMath.GridWidth * HomesteadGridMath.GridHeight;
            if (plotIndex < 0 || plotIndex >= maxPlotCount)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_PLOT", "Invalid plot index.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var homestead = await _db.Homesteads
                .FromSqlInterpolated($"SELECT * FROM \"Homesteads\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (homestead == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");
            }

            var plot = await _db.HomesteadPlots
                .FromSqlInterpolated($"SELECT * FROM \"HomesteadPlots\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} AND \"PlotIndex\" = {plotIndex} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (plot == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_PLOT", "Plot not found.");
            }

            if (string.IsNullOrEmpty(plot.CropId) || !plot.PlantedAtUtc.HasValue)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "PLOT_EMPTY", "Plot is empty.");
            }

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            var readyAt = DateTimeUtcHelper.EnsureUtc(plot.PlantedAtUtc.Value).AddSeconds(plot.GrowthSeconds);
            if (now < readyAt)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "CROP_NOT_READY", $"Crop will be ready at {readyAt:O}.");
            }

            if (!GameCatalog.TryGetCropBySeedOrCropId(plot.CropId, out var crop))
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "UNKNOWN_CROP", "Crop definition missing.");
            }

            var player = await DbInventoryHelper.LockPlayerAsync(_db, ownerPlayerId, ct);
            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.EquipmentInstances).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Structures).LoadAsync(ct);

            var farmingProf = player.Professions.FirstOrDefault(p => p.ProfessionType == ProfessionType.Farming);
            var progress = DeserializeFarmProgress(homestead.FarmProgressJson);
            var mutated = DeserializeMutatedCrops(homestead.MutatedCropsJson);
            var harvestResult = HarvestPlotInternal(homestead, player, plot, crop, farmingProf, progress, mutated, now);
            int updatedFarmingLv = farmingProf?.Level ?? 1;
            int totalLife = player.Professions.Where(p => p.ProfessionType != ProfessionType.Warrior).Sum(p => p.Level);
            bool hasMonument = homestead.Structures.Any(s => s.StructureType == HomesteadStructureType.GloryMonument);
            FarmMath.EvaluateMilestones(progress, updatedFarmingLv, totalLife, hasMonument, now);
            if (progress.FarmEndingCompleted)
            {
                EnsureSkinUnlocked(player, "skin_master_homesteader");
            }
            homestead.MutatedCropsJson = JsonSerializer.Serialize(mutated, BackendJsonOptions.Default);
            homestead.FarmProgressJson = JsonSerializer.Serialize(progress, BackendJsonOptions.Default);
            homestead.UpdatedAtUtc = now;

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            await _db.Entry(homestead).Collection(h => h.Plots).LoadAsync(ct);
            homestead.OwnerPlayer = player;
            var dto = MapHomestead(homestead);
            dto.LastHarvestedItemId = harvestResult.ItemId;
            dto.LastHarvestedQuantity = harvestResult.Quantity;
            dto.LastHarvestedQuality = harvestResult.Quality;
            dto.LastHarvestedMutations = harvestResult.Mutations;
            dto.LastHarvestedMutatedSellPrice = harvestResult.MutatedSellPrice;
            await TryInvalidateHomesteadCacheAsync(ownerPlayerId);
            await TrySetCachedHomesteadAsync(dto);

            return ServiceResult<HomesteadDto>.Ok(dto);
        }

        public async Task<ServiceResult<HomesteadDto>> StealAsync(Guid visitorPlayerId, Guid ownerPlayerId, int plotIndex, CancellationToken ct)
        {
            if (visitorPlayerId == ownerPlayerId)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "SELF_STEAL_FORBIDDEN", "You cannot steal from your own homestead.");
            }

            const int maxPlotCount = HomesteadGridMath.GridWidth * HomesteadGridMath.GridHeight;
            if (plotIndex < 0 || plotIndex >= maxPlotCount)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_PLOT", "Invalid plot index.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var homestead = await _db.Homesteads
                .FromSqlInterpolated($"SELECT * FROM \"Homesteads\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (homestead == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");
            }

            if (!homestead.AllowVisitorVisit)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status403Forbidden, "VISIT_DISABLED", "Owner has disabled visitor access to this homestead.");
            }

            var plot = await _db.HomesteadPlots
                .FromSqlInterpolated($"SELECT * FROM \"HomesteadPlots\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} AND \"PlotIndex\" = {plotIndex} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (plot == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_PLOT", "Plot not found.");
            }

            if (!homestead.AllowVisitorSteal)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status403Forbidden, "STEAL_DISABLED", "Owner has disabled visitor stealing.");
            }

            if (string.IsNullOrEmpty(plot.CropId))
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "PLOT_EMPTY", "Plot is empty; nothing to steal.");
            }

            if (plot.StealCount >= 1)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "PLOT_ALREADY_STOLEN", "This plot has already been stolen from during this growth cycle.");
            }

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            var cutoff = now.AddSeconds(-homestead.StealCooldownSeconds);

            var recentStealCount = await _db.HomesteadStealLogs
                .CountAsync(l => l.OwnerPlayerId == ownerPlayerId && l.VisitorPlayerId == visitorPlayerId && l.StolenAtUtc > cutoff, ct);

            if (recentStealCount >= homestead.StealQuotaPerVisitor)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "STEAL_QUOTA_EXCEEDED", "Visitor steal quota exceeded for the current cooldown window.");
            }

            if (!GameCatalog.TryGetCropBySeedOrCropId(plot.CropId, out var crop))
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status409Conflict, "UNKNOWN_CROP", "Crop definition missing.");
            }

            var visitor = await DbInventoryHelper.LockPlayerAsync(_db, visitorPlayerId, ct);

            if (visitor == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Visitor not found.");
            }

            await _db.Entry(visitor).Collection(p => p.InventoryStacks).LoadAsync(ct);

            plot.StealCount += 1;
            homestead.UpdatedAtUtc = now;

            DbInventoryHelper.AddItem(_db, visitor.InventoryStacks, visitor.Id, crop.SeedItemId, 1);

            _db.HomesteadStealLogs.Add(new HomesteadStealLogEntity
            {
                Id = Guid.NewGuid(),
                OwnerPlayerId = ownerPlayerId,
                VisitorPlayerId = visitorPlayerId,
                PlotIndex = plotIndex,
                ItemId = crop.SeedItemId,
                StolenAtUtc = now
            });

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            await UpdateRedisStealGuardAsync(ownerPlayerId, visitorPlayerId, now, homestead.StealCooldownSeconds);

            await _db.Entry(homestead).Reference(h => h.OwnerPlayer).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Plots).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Structures).LoadAsync(ct);

            var dto = MapHomestead(homestead);
            await TryInvalidateHomesteadCacheAsync(ownerPlayerId);
            await TrySetCachedHomesteadAsync(dto);

            await BroadcastHomesteadEventAsync(ownerPlayerId, visitorPlayerId, visitor.DisplayName, "Steal", plotIndex, crop.SeedItemId, now, ct);

            return ServiceResult<HomesteadDto>.Ok(dto);
        }

        private Task BroadcastHomesteadEventAsync(
            Guid ownerPlayerId,
            Guid actorPlayerId,
            string actorDisplayName,
            string action,
            int plotIndex,
            string itemId,
            DateTime occurredAtUtc,
            CancellationToken ct)
        {
            var notification = new HomesteadNotificationDto
            {
                OwnerPlayerId = ownerPlayerId,
                ActorPlayerId = actorPlayerId,
                ActorDisplayName = actorDisplayName ?? string.Empty,
                Action = action,
                PlotIndex = plotIndex,
                ItemId = itemId ?? string.Empty,
                OccurredAtUtc = occurredAtUtc
            };
            return _hub.Clients.Group(GameHub.PlayerGroup(ownerPlayerId)).SendAsync("HomesteadEvent", notification, ct);
        }

        private async Task<HomesteadDto> TryGetCachedHomesteadAsync(Guid ownerId)
        {
            try
            {
                var db = _redis.GetDatabase();
                var raw = await db.StringGetAsync(HomesteadCacheKey(ownerId));
                if (raw.IsNullOrEmpty) return null;
                var dto = JsonSerializer.Deserialize<HomesteadDto>(raw.ToString(), BackendJsonOptions.Default);
                if (dto == null || dto.GridWidth <= 0 || dto.Structures == null)
                {
                    return null;
                }
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Redis cache read failed for homestead {OwnerId}", ownerId);
                return null;
            }
        }

        private async Task TrySetCachedHomesteadAsync(HomesteadDto dto)
        {
            try
            {
                var db = _redis.GetDatabase();
                var json = JsonSerializer.Serialize(dto, BackendJsonOptions.Default);
                await db.StringSetAsync(HomesteadCacheKey(dto.OwnerPlayerId), json, HomesteadCacheTtl);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Redis cache write failed for homestead {OwnerId}", dto.OwnerPlayerId);
            }
        }

        private async Task TryInvalidateHomesteadCacheAsync(Guid ownerId)
        {
            try
            {
                var db = _redis.GetDatabase();
                await db.KeyDeleteAsync(HomesteadCacheKey(ownerId));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Redis cache delete failed for homestead {OwnerId}", ownerId);
            }
        }

        private async Task UpdateRedisStealGuardAsync(Guid ownerId, Guid visitorId, DateTime now, int cooldownSeconds)
        {
            try
            {
                var db = _redis.GetDatabase();
                var key = StealRateKey(ownerId, visitorId);
                var raw = await db.StringGetAsync(key);
                var timestamps = new List<DateTime>();
                if (!raw.IsNullOrEmpty)
                {
                    var parsed = JsonSerializer.Deserialize<List<DateTime>>(raw.ToString(), BackendJsonOptions.Default);
                    if (parsed != null)
                    {
                        var cutoff = now.AddSeconds(-cooldownSeconds);
                        timestamps.AddRange(parsed.Where(t => DateTimeUtcHelper.EnsureUtc(t) > cutoff));
                    }
                }
                timestamps.Add(now);
                var ttl = TimeSpan.FromSeconds(Math.Max(1, cooldownSeconds));
                await db.StringSetAsync(key, JsonSerializer.Serialize(timestamps, BackendJsonOptions.Default), ttl);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Redis steal guard update failed for {OwnerId}:{VisitorId}", ownerId, visitorId);
            }
        }

        private static HomesteadDto MapHomestead(HomesteadEntity h)
        {
            int farmDay = Math.Max(1, h.FarmDay);
            var progress = DeserializeFarmProgress(h.FarmProgressJson);
            progress.DailyOrders = FarmMath.GenerateDailyOrders(h.OwnerPlayerId, farmDay);
            for (int i = 0; i < progress.DailyOrders.Count; i++)
            {
                progress.DailyOrders[i].IsCompleted = progress.CompletedOrderIdsToday.Contains(progress.DailyOrders[i].OrderId);
            }

            int farmingLv = h.OwnerPlayer?.Professions?.FirstOrDefault(p => p.ProfessionType == ProfessionType.Farming)?.Level ?? 1;
            int totalLife = h.OwnerPlayer?.Professions?.Where(p => p.ProfessionType != ProfessionType.Warrior).Sum(p => p.Level) ?? 5;
            bool hasMonument = h.Structures.Any(s => s.StructureType == HomesteadStructureType.GloryMonument);
            FarmMath.EvaluateMilestones(progress, farmingLv, totalLife, hasMonument, DateTimeUtcHelper.EnsureUtc(h.UpdatedAtUtc));

            return new HomesteadDto
            {
                OwnerPlayerId = h.OwnerPlayerId,
                OwnerDisplayName = h.OwnerPlayer?.DisplayName ?? string.Empty,
                AllowVisitorVisit = h.AllowVisitorVisit,
                AllowVisitorSteal = h.AllowVisitorSteal,
                StealQuotaPerVisitor = h.StealQuotaPerVisitor,
                StealCooldownSeconds = h.StealCooldownSeconds,
                GridWidth = HomesteadGridMath.GridWidth,
                GridHeight = HomesteadGridMath.GridHeight,
                UpdatedAtUtc = DateTimeUtcHelper.EnsureUtc(h.UpdatedAtUtc),
                FarmDay = farmDay,
                Weather = h.Weather,
                PendingShipment = DeserializePendingShipment(h.PendingShipmentJson),
                MutatedCrops = DeserializeMutatedCrops(h.MutatedCropsJson),
                FarmProgress = progress,
                Plots = h.Plots
                    .OrderBy(p => p.PlotIndex)
                    .Select(p => new HomesteadPlotDto
                    {
                        PlotIndex = p.PlotIndex,
                        CropId = p.CropId,
                        PlantedAtUtc = DateTimeUtcHelper.EnsureUtc(p.PlantedAtUtc),
                        GrowthSeconds = p.GrowthSeconds,
                        IsWatered = p.IsWatered,
                        StealCount = p.StealCount,
                        FertilizerId = p.FertilizerId,
                        SoilTier = p.SoilTier,
                        Mutations = p.Mutations,
                        ReadyAtUtc = p.PlantedAtUtc.HasValue
                            ? DateTimeUtcHelper.EnsureUtc(p.PlantedAtUtc.Value).AddSeconds(p.GrowthSeconds)
                            : null
                    })
                    .ToList(),
                Structures = h.Structures
                    .OrderBy(s => s.PlacedAtUtc)
                    .ThenBy(s => s.GridY)
                    .ThenBy(s => s.GridX)
                    .Select(s => new HomesteadStructureDto
                    {
                        Id = s.Id,
                        StructureType = s.StructureType,
                        GridX = s.GridX,
                        GridY = s.GridY,
                        RotationDegrees = s.RotationDegrees,
                        LinkedPlotIndex = s.LinkedPlotIndex,
                        PlacedAtUtc = DateTimeUtcHelper.EnsureUtc(s.PlacedAtUtc)
                    })
                    .ToList()
            };
        }
    }
}

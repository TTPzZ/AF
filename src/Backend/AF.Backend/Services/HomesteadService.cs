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

        public async Task<ServiceResult<HomesteadDto>> GetHomesteadAsync(Guid ownerPlayerId, CancellationToken ct)
        {
            var cached = await TryGetCachedHomesteadAsync(ownerPlayerId);
            if (cached != null)
            {
                return ServiceResult<HomesteadDto>.Ok(cached);
            }

            var homestead = await _db.Homesteads
                .Include(h => h.OwnerPlayer)
                .Include(h => h.Plots)
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.OwnerPlayerId == ownerPlayerId, ct);

            if (homestead == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");
            }

            var dto = MapHomestead(homestead);
            await TrySetCachedHomesteadAsync(dto);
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

            homestead.AllowVisitorSteal = req.AllowVisitorSteal;
            homestead.StealQuotaPerVisitor = req.StealQuotaPerVisitor;
            homestead.StealCooldownSeconds = req.StealCooldownSeconds;
            homestead.UpdatedAtUtc = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            await _db.Entry(homestead).Reference(h => h.OwnerPlayer).LoadAsync(ct);
            await _db.Entry(homestead).Collection(h => h.Plots).LoadAsync(ct);

            var dto = MapHomestead(homestead);
            await TrySetCachedHomesteadAsync(dto);
            return ServiceResult<HomesteadDto>.Ok(dto);
        }

        public async Task<ServiceResult<HomesteadDto>> PlantAsync(Guid ownerPlayerId, PlantCropRequest req, CancellationToken ct)
        {
            if (req == null || req.PlotIndex < 0 || req.PlotIndex > 5 || string.IsNullOrWhiteSpace(req.SeedItemId))
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_PLANT_REQUEST", "PlotIndex must be 0..5 and seedItemId is required.");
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
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "PLOT_NOT_FOUND", "Plot not found.");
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
            plot.CropId = crop.CropItemId;
            plot.PlantedAtUtc = now;
            plot.GrowthSeconds = crop.GrowthSeconds;
            plot.IsWatered = false;
            plot.StealCount = 0;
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
            if (plotIndex < 0 || plotIndex > 5)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_PLOT", "PlotIndex must be 0..5.");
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
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "PLOT_NOT_FOUND", "Plot not found.");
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

            var dto = MapHomestead(homestead);
            await TryInvalidateHomesteadCacheAsync(ownerPlayerId);
            await TrySetCachedHomesteadAsync(dto);

            if (isVisitorHelp)
            {
                var notification = new HomesteadNotificationDto
                {
                    OwnerPlayerId = ownerPlayerId,
                    ActorPlayerId = actorPlayerId,
                    ActorDisplayName = actor.DisplayName,
                    Action = "HelpWater",
                    PlotIndex = plotIndex,
                    ItemId = plot.CropId ?? string.Empty,
                    OccurredAtUtc = now
                };
                await _hub.Clients.Group(GameHub.PlayerGroup(ownerPlayerId)).SendAsync("HomesteadEvent", notification, ct);
            }

            return ServiceResult<HomesteadDto>.Ok(dto);
        }

        public async Task<ServiceResult<HomesteadDto>> HarvestAsync(Guid ownerPlayerId, int plotIndex, CancellationToken ct)
        {
            if (plotIndex < 0 || plotIndex > 5)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_PLOT", "PlotIndex must be 0..5.");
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
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "PLOT_NOT_FOUND", "Plot not found.");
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

            DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, crop.CropItemId, crop.HarvestYield);
            if (crop.BonusSeedChance > 0)
            {
                DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, crop.SeedItemId, crop.BonusSeedChance);
            }

            var farmingProf = player.Professions.FirstOrDefault(p => p.ProfessionType == ProfessionType.Farming);
            if (farmingProf != null)
            {
                DbInventoryHelper.AddProfessionXp(farmingProf, 20);
            }

            plot.CropId = null;
            plot.PlantedAtUtc = null;
            plot.GrowthSeconds = 0;
            plot.IsWatered = false;
            plot.StealCount = 0;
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

        public async Task<ServiceResult<HomesteadDto>> StealAsync(Guid visitorPlayerId, Guid ownerPlayerId, int plotIndex, CancellationToken ct)
        {
            if (visitorPlayerId == ownerPlayerId)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "SELF_STEAL_FORBIDDEN", "You cannot steal from your own homestead.");
            }

            if (plotIndex < 0 || plotIndex > 5)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_PLOT", "PlotIndex must be 0..5.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var homestead = await _db.Homesteads
                .FromSqlInterpolated($"SELECT * FROM \"Homesteads\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (homestead == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "HOMESTEAD_NOT_FOUND", "Homestead not found.");
            }

            if (!homestead.AllowVisitorSteal)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status403Forbidden, "STEAL_DISABLED", "Owner has disabled visitor stealing.");
            }

            var plot = await _db.HomesteadPlots
                .FromSqlInterpolated($"SELECT * FROM \"HomesteadPlots\" WHERE \"OwnerPlayerId\" = {ownerPlayerId} AND \"PlotIndex\" = {plotIndex} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (plot == null)
            {
                return ServiceResult<HomesteadDto>.Fail(StatusCodes.Status404NotFound, "PLOT_NOT_FOUND", "Plot not found.");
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

            var dto = MapHomestead(homestead);
            await TryInvalidateHomesteadCacheAsync(ownerPlayerId);
            await TrySetCachedHomesteadAsync(dto);

            var notification = new HomesteadNotificationDto
            {
                OwnerPlayerId = ownerPlayerId,
                ActorPlayerId = visitorPlayerId,
                ActorDisplayName = visitor.DisplayName,
                Action = "Steal",
                PlotIndex = plotIndex,
                ItemId = crop.SeedItemId,
                OccurredAtUtc = now
            };
            await _hub.Clients.Group(GameHub.PlayerGroup(ownerPlayerId)).SendAsync("HomesteadEvent", notification, ct);

            return ServiceResult<HomesteadDto>.Ok(dto);
        }

        private async Task<HomesteadDto> TryGetCachedHomesteadAsync(Guid ownerId)
        {
            try
            {
                var db = _redis.GetDatabase();
                var raw = await db.StringGetAsync(HomesteadCacheKey(ownerId));
                if (raw.IsNullOrEmpty) return null;
                return JsonSerializer.Deserialize<HomesteadDto>(raw.ToString(), BackendJsonOptions.Default);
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
            return new HomesteadDto
            {
                OwnerPlayerId = h.OwnerPlayerId,
                OwnerDisplayName = h.OwnerPlayer?.DisplayName ?? string.Empty,
                AllowVisitorSteal = h.AllowVisitorSteal,
                StealQuotaPerVisitor = h.StealQuotaPerVisitor,
                StealCooldownSeconds = h.StealCooldownSeconds,
                UpdatedAtUtc = DateTimeUtcHelper.EnsureUtc(h.UpdatedAtUtc),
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
                        ReadyAtUtc = p.PlantedAtUtc.HasValue
                            ? DateTimeUtcHelper.EnsureUtc(p.PlantedAtUtc.Value).AddSeconds(p.GrowthSeconds)
                            : null
                    })
                    .ToList()
            };
        }
    }
}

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

namespace AF.Backend.Services
{
    public class TradeService
    {
        private readonly AFDbContext _db;
        private readonly IHubContext<GameHub> _hub;
        private readonly TimeProvider _timeProvider;

        private sealed class StoredTradeOffer
        {
            public List<TradeOfferItemDto> Items { get; set; } = new();
            public List<Guid> EquipmentInstanceIds { get; set; } = new();
        }

        public TradeService(AFDbContext db, IHubContext<GameHub> hub, TimeProvider timeProvider)
        {
            _db = db;
            _hub = hub;
            _timeProvider = timeProvider;
        }

        public async Task<ServiceResult<TradeSessionDto>> CreateTradeAsync(Guid callerId, CreateTradeRequest req, CancellationToken ct)
        {
            if (req == null || req.TargetPlayerId == Guid.Empty)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_TARGET", "TargetPlayerId is required.");
            }

            if (req.TargetPlayerId == callerId)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status400BadRequest, "SELF_TRADE_FORBIDDEN", "Cannot trade with yourself.");
            }

            var players = await _db.Players
                .Where(p => p.Id == callerId || p.Id == req.TargetPlayerId)
                .AsNoTracking()
                .ToListAsync(ct);

            var playerA = players.FirstOrDefault(p => p.Id == callerId);
            var playerB = players.FirstOrDefault(p => p.Id == req.TargetPlayerId);

            if (playerA == null || playerB == null)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Target player not found.");
            }

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            var emptyOffer = JsonSerializer.Serialize(new StoredTradeOffer(), BackendJsonOptions.Default);

            var trade = new TradeSessionEntity
            {
                Id = Guid.NewGuid(),
                PlayerAId = callerId,
                PlayerBId = req.TargetPlayerId,
                Status = TradeStatus.Pending,
                PlayerAGold = 0,
                PlayerBGold = 0,
                PlayerAOfferJson = emptyOffer,
                PlayerBOfferJson = emptyOffer,
                PlayerALocked = false,
                PlayerBLocked = false,
                PlayerAConfirmed = false,
                PlayerBConfirmed = false,
                CreatedAtUtc = now,
                CompletedAtUtc = null
            };

            _db.TradeSessions.Add(trade);
            await _db.SaveChangesAsync(ct);

            var dto = MapTrade(trade, playerA.DisplayName, playerB.DisplayName);
            await BroadcastTradeAsync(dto, ct);
            return ServiceResult<TradeSessionDto>.Created(dto);
        }

        public async Task<ServiceResult<TradeSessionDto>> GetTradeAsync(Guid callerId, Guid tradeId, CancellationToken ct)
        {
            var trade = await _db.TradeSessions.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tradeId, ct);
            if (trade == null)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status404NotFound, "TRADE_NOT_FOUND", "Trade session not found.");
            }

            if (trade.PlayerAId != callerId && trade.PlayerBId != callerId)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status403Forbidden, "NOT_TRADE_PARTICIPANT", "You are not a participant in this trade.");
            }

            var names = await LoadDisplayNamesAsync(trade.PlayerAId, trade.PlayerBId, ct);
            return ServiceResult<TradeSessionDto>.Ok(MapTrade(trade, names.A, names.B));
        }

        public async Task<ServiceResult<TradeSessionDto>> UpdateOfferAsync(Guid callerId, Guid tradeId, TradeOfferRequest req, CancellationToken ct)
        {
            if (req == null || req.GoldAmount < 0)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_OFFER", "GoldAmount must be non-negative.");
            }

            var items = req.Items ?? new List<TradeOfferItemDto>();
            var eqIds = req.EquipmentInstanceIds ?? new List<Guid>();

            if (items.Any(i => i == null || i.Quantity <= 0 || string.IsNullOrWhiteSpace(i.ItemId) || !GameCatalog.Items.ContainsKey(i.ItemId)))
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_OFFER_ITEMS", "All offered items must exist in catalog and have positive quantity.");
            }

            if (items.Select(i => i.ItemId).Distinct().Count() != items.Count)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status400BadRequest, "DUPLICATE_OFFER_ITEMS", "Duplicate ItemId in trade offer.");
            }

            if (eqIds.Distinct().Count() != eqIds.Count)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status400BadRequest, "DUPLICATE_OFFER_EQUIPMENT", "Duplicate EquipmentInstanceId in trade offer.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var trade = await _db.TradeSessions
                .FromSqlInterpolated($"SELECT * FROM \"TradeSessions\" WHERE \"Id\" = {tradeId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (trade == null)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status404NotFound, "TRADE_NOT_FOUND", "Trade session not found.");
            }

            if (trade.PlayerAId != callerId && trade.PlayerBId != callerId)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status403Forbidden, "NOT_TRADE_PARTICIPANT", "You are not a participant in this trade.");
            }

            if (trade.Status != TradeStatus.Pending)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status409Conflict, "TRADE_NOT_PENDING", "Trade is no longer pending.");
            }

            var caller = await _db.Players
                .Include(p => p.InventoryStacks)
                .Include(p => p.EquipmentInstances)
                .FirstOrDefaultAsync(p => p.Id == callerId, ct);

            if (caller == null)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            if (caller.Gold < req.GoldAmount)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status400BadRequest, "INSUFFICIENT_GOLD", "Insufficient gold for offer.");
            }

            foreach (var item in items)
            {
                var stack = caller.InventoryStacks.FirstOrDefault(s => s.ItemId == item.ItemId);
                if (stack == null || stack.Quantity < item.Quantity)
                {
                    return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status400BadRequest, "INSUFFICIENT_ITEMS", $"Insufficient {item.ItemId} for offer.");
                }
            }

            if (eqIds.Count > 0)
            {
                var offeredEqs = await _db.EquipmentInstances
                    .Where(e => eqIds.Contains(e.Id))
                    .AsNoTracking()
                    .ToListAsync(ct);

                if (offeredEqs.Count != eqIds.Count)
                {
                    return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status400BadRequest, "EQUIPMENT_NOT_FOUND", "One or more offered equipment instances do not exist.");
                }

                if (offeredEqs.Any(e => e.OwnerPlayerId != callerId))
                {
                    return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status403Forbidden, "NOT_EQUIPMENT_OWNER", "You cannot offer equipment you do not own.");
                }
            }

            var storedJson = JsonSerializer.Serialize(new StoredTradeOffer
            {
                Items = items.Select(i => new TradeOfferItemDto { ItemId = i.ItemId, Quantity = i.Quantity }).ToList(),
                EquipmentInstanceIds = eqIds.ToList()
            }, BackendJsonOptions.Default);

            if (callerId == trade.PlayerAId)
            {
                trade.PlayerAGold = req.GoldAmount;
                trade.PlayerAOfferJson = storedJson;
            }
            else
            {
                trade.PlayerBGold = req.GoldAmount;
                trade.PlayerBOfferJson = storedJson;
            }

            // Reset both locks and confirmations whenever either offer changes
            trade.PlayerALocked = false;
            trade.PlayerBLocked = false;
            trade.PlayerAConfirmed = false;
            trade.PlayerBConfirmed = false;

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var names = await LoadDisplayNamesAsync(trade.PlayerAId, trade.PlayerBId, ct);
            var dto = MapTrade(trade, names.A, names.B);
            await BroadcastTradeAsync(dto, ct);
            return ServiceResult<TradeSessionDto>.Ok(dto);
        }

        public async Task<ServiceResult<TradeSessionDto>> LockAsync(Guid callerId, Guid tradeId, TradeLockRequest req, CancellationToken ct)
        {
            if (req == null)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_REQUEST", "Request body is required.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var trade = await _db.TradeSessions
                .FromSqlInterpolated($"SELECT * FROM \"TradeSessions\" WHERE \"Id\" = {tradeId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (trade == null)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status404NotFound, "TRADE_NOT_FOUND", "Trade session not found.");
            }

            if (trade.PlayerAId != callerId && trade.PlayerBId != callerId)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status403Forbidden, "NOT_TRADE_PARTICIPANT", "You are not a participant in this trade.");
            }

            if (trade.Status != TradeStatus.Pending)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status409Conflict, "TRADE_NOT_PENDING", "Trade is no longer pending.");
            }

            if (callerId == trade.PlayerAId)
            {
                trade.PlayerALocked = req.Locked;
            }
            else
            {
                trade.PlayerBLocked = req.Locked;
            }

            if (!req.Locked)
            {
                trade.PlayerAConfirmed = false;
                trade.PlayerBConfirmed = false;
            }

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var names = await LoadDisplayNamesAsync(trade.PlayerAId, trade.PlayerBId, ct);
            var dto = MapTrade(trade, names.A, names.B);
            await BroadcastTradeAsync(dto, ct);
            return ServiceResult<TradeSessionDto>.Ok(dto);
        }

        public async Task<ServiceResult<TradeSessionDto>> ConfirmAsync(Guid callerId, Guid tradeId, CancellationToken ct)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var trade = await _db.TradeSessions
                .FromSqlInterpolated($"SELECT * FROM \"TradeSessions\" WHERE \"Id\" = {tradeId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (trade == null)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status404NotFound, "TRADE_NOT_FOUND", "Trade session not found.");
            }

            if (trade.PlayerAId != callerId && trade.PlayerBId != callerId)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status403Forbidden, "NOT_TRADE_PARTICIPANT", "You are not a participant in this trade.");
            }

            if (trade.Status != TradeStatus.Pending)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status409Conflict, "TRADE_NOT_PENDING", "Trade is no longer pending.");
            }

            if (!trade.PlayerALocked || !trade.PlayerBLocked)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status409Conflict, "TRADE_NOT_LOCKED", "Both players must lock their offers before confirming.");
            }

            if (callerId == trade.PlayerAId)
            {
                trade.PlayerAConfirmed = true;
            }
            else
            {
                trade.PlayerBConfirmed = true;
            }

            if (!trade.PlayerAConfirmed || !trade.PlayerBConfirmed)
            {
                await _db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);

                var partialNames = await LoadDisplayNamesAsync(trade.PlayerAId, trade.PlayerBId, ct);
                var partialDto = MapTrade(trade, partialNames.A, partialNames.B);
                await BroadcastTradeAsync(partialDto, ct);
                return ServiceResult<TradeSessionDto>.Ok(partialDto);
            }

            // Lock both players in ascending Guid order to prevent deadlocks
            var lockedPlayers = await DbInventoryHelper.LockPlayersInOrderAsync(_db, new[] { trade.PlayerAId, trade.PlayerBId }, ct);
            var playerA = lockedPlayers.FirstOrDefault(p => p.Id == trade.PlayerAId);
            var playerB = lockedPlayers.FirstOrDefault(p => p.Id == trade.PlayerBId);

            if (playerA == null || playerB == null)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "One of the trade participants no longer exists.");
            }

            await _db.Entry(playerA).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(playerA).Collection(p => p.EquipmentInstances).LoadAsync(ct);
            await _db.Entry(playerB).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(playerB).Collection(p => p.EquipmentInstances).LoadAsync(ct);

            var offerA = DeserializeOffer(trade.PlayerAOfferJson);
            var offerB = DeserializeOffer(trade.PlayerBOfferJson);

            bool validA = ValidateParticipantAssets(playerA, trade.PlayerAGold, offerA);
            bool validB = ValidateParticipantAssets(playerB, trade.PlayerBGold, offerB);
            bool overflow = !validA || !validB
                || (playerA.Gold - trade.PlayerAGold) > long.MaxValue - trade.PlayerBGold
                || (playerB.Gold - trade.PlayerBGold) > long.MaxValue - trade.PlayerAGold
                || !CanReceiveItems(playerB, offerB.Items, offerA.Items)
                || !CanReceiveItems(playerA, offerA.Items, offerB.Items);

            if (overflow)
            {
                // Reset locks & confirmations on insufficient funds/items or overflow with zero partial swap
                trade.PlayerALocked = false;
                trade.PlayerBLocked = false;
                trade.PlayerAConfirmed = false;
                trade.PlayerBConfirmed = false;

                await _db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);

                var resetDto = MapTrade(trade, playerA.DisplayName, playerB.DisplayName);
                await BroadcastTradeAsync(resetDto, ct);
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status409Conflict, "TRADE_ASSET_VALIDATION_FAILED", "One or both players no longer have the offered gold, items, or equipment (or capacity overflow). Locks have been reset.");
            }

            // Atomic swap
            checked
            {
                playerA.Gold = playerA.Gold - trade.PlayerAGold + trade.PlayerBGold;
                playerB.Gold = playerB.Gold - trade.PlayerBGold + trade.PlayerAGold;
            }

            foreach (var item in offerA.Items)
            {
                DbInventoryHelper.TryConsumeItem(playerA.InventoryStacks, item.ItemId, item.Quantity);
            }

            foreach (var item in offerB.Items)
            {
                DbInventoryHelper.TryConsumeItem(playerB.InventoryStacks, item.ItemId, item.Quantity);
            }

            foreach (var item in offerA.Items)
            {
                DbInventoryHelper.AddItem(_db, playerB.InventoryStacks, playerB.Id, item.ItemId, item.Quantity);
            }

            foreach (var item in offerB.Items)
            {
                DbInventoryHelper.AddItem(_db, playerA.InventoryStacks, playerA.Id, item.ItemId, item.Quantity);
            }

            foreach (var eqId in offerA.EquipmentInstanceIds)
            {
                var eq = playerA.EquipmentInstances.First(e => e.Id == eqId);
                eq.OwnerPlayerId = playerB.Id;
                eq.IsEquipped = false;
                eq.EquippedSlot = EquippedSlotKind.None;
            }

            foreach (var eqId in offerB.EquipmentInstanceIds)
            {
                var eq = playerB.EquipmentInstances.First(e => e.Id == eqId);
                eq.OwnerPlayerId = playerA.Id;
                eq.IsEquipped = false;
                eq.EquippedSlot = EquippedSlotKind.None;
            }

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            trade.Status = TradeStatus.Completed;
            trade.CompletedAtUtc = now;

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var completedDto = MapTrade(trade, playerA.DisplayName, playerB.DisplayName);
            await BroadcastTradeAsync(completedDto, ct);
            return ServiceResult<TradeSessionDto>.Ok(completedDto);
        }

        public async Task<ServiceResult<TradeSessionDto>> CancelAsync(Guid callerId, Guid tradeId, CancellationToken ct)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var trade = await _db.TradeSessions
                .FromSqlInterpolated($"SELECT * FROM \"TradeSessions\" WHERE \"Id\" = {tradeId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (trade == null)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status404NotFound, "TRADE_NOT_FOUND", "Trade session not found.");
            }

            if (trade.PlayerAId != callerId && trade.PlayerBId != callerId)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status403Forbidden, "NOT_TRADE_PARTICIPANT", "You are not a participant in this trade.");
            }

            if (trade.Status != TradeStatus.Pending)
            {
                return ServiceResult<TradeSessionDto>.Fail(StatusCodes.Status409Conflict, "TRADE_ALREADY_FINALIZED", "Completed or cancelled trade cannot be cancelled.");
            }

            trade.Status = TradeStatus.Cancelled;
            trade.CompletedAtUtc = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var names = await LoadDisplayNamesAsync(trade.PlayerAId, trade.PlayerBId, ct);
            var dto = MapTrade(trade, names.A, names.B);
            await BroadcastTradeAsync(dto, ct);
            return ServiceResult<TradeSessionDto>.Ok(dto);
        }

        private static bool CanReceiveItems(PlayerEntity recipient, List<TradeOfferItemDto> outgoing, List<TradeOfferItemDto> incoming)
        {
            foreach (var item in incoming)
            {
                long current = recipient.InventoryStacks.FirstOrDefault(s => s.ItemId == item.ItemId)?.Quantity ?? 0;
                long sent = outgoing.FirstOrDefault(s => s.ItemId == item.ItemId)?.Quantity ?? 0;
                if (current - sent + item.Quantity > int.MaxValue)
                {
                    return false;
                }
            }
            return true;
        }

        private static bool ValidateParticipantAssets(PlayerEntity player, long gold, StoredTradeOffer offer)
        {
            if (gold < 0 || player.Gold < gold) return false;

            foreach (var item in offer.Items)
            {
                if (item.Quantity <= 0) return false;
                var stack = player.InventoryStacks.FirstOrDefault(s => s.ItemId == item.ItemId);
                if (stack == null || stack.Quantity < item.Quantity) return false;
            }

            foreach (var eqId in offer.EquipmentInstanceIds)
            {
                var eq = player.EquipmentInstances.FirstOrDefault(e => e.Id == eqId);
                if (eq == null || eq.OwnerPlayerId != player.Id) return false;
            }

            return true;
        }

        private static StoredTradeOffer DeserializeOffer(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new StoredTradeOffer();
            try
            {
                return JsonSerializer.Deserialize<StoredTradeOffer>(json, BackendJsonOptions.Default) ?? new StoredTradeOffer();
            }
            catch
            {
                return new StoredTradeOffer();
            }
        }

        private async Task<(string A, string B)> LoadDisplayNamesAsync(Guid playerAId, Guid playerBId, CancellationToken ct)
        {
            var players = await _db.Players
                .Where(p => p.Id == playerAId || p.Id == playerBId)
                .AsNoTracking()
                .ToListAsync(ct);

            var a = players.FirstOrDefault(p => p.Id == playerAId)?.DisplayName ?? string.Empty;
            var b = players.FirstOrDefault(p => p.Id == playerBId)?.DisplayName ?? string.Empty;
            return (a, b);
        }

        private async Task BroadcastTradeAsync(TradeSessionDto dto, CancellationToken ct)
        {
            await _hub.Clients.Group(GameHub.PlayerGroup(dto.PlayerA.PlayerId)).SendAsync("TradeUpdated", dto, ct);
            await _hub.Clients.Group(GameHub.PlayerGroup(dto.PlayerB.PlayerId)).SendAsync("TradeUpdated", dto, ct);
        }

        private static TradeSessionDto MapTrade(TradeSessionEntity t, string displayNameA, string displayNameB)
        {
            var offerA = DeserializeOffer(t.PlayerAOfferJson);
            var offerB = DeserializeOffer(t.PlayerBOfferJson);

            return new TradeSessionDto
            {
                Id = t.Id,
                Status = t.Status,
                CreatedAtUtc = DateTimeUtcHelper.EnsureUtc(t.CreatedAtUtc),
                CompletedAtUtc = DateTimeUtcHelper.EnsureUtc(t.CompletedAtUtc),
                PlayerA = new TradeParticipantOfferDto
                {
                    PlayerId = t.PlayerAId,
                    DisplayName = displayNameA,
                    GoldAmount = t.PlayerAGold,
                    Items = offerA.Items,
                    EquipmentInstanceIds = offerA.EquipmentInstanceIds,
                    Locked = t.PlayerALocked,
                    Confirmed = t.PlayerAConfirmed
                },
                PlayerB = new TradeParticipantOfferDto
                {
                    PlayerId = t.PlayerBId,
                    DisplayName = displayNameB,
                    GoldAmount = t.PlayerBGold,
                    Items = offerB.Items,
                    EquipmentInstanceIds = offerB.EquipmentInstanceIds,
                    Locked = t.PlayerBLocked,
                    Confirmed = t.PlayerBConfirmed
                }
            };
        }
    }
}

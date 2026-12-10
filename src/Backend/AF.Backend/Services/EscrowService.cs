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

namespace AF.Backend.Services
{
    public class EscrowService
    {
        private readonly AFDbContext _db;
        private readonly IHubContext<GameHub> _hub;
        private readonly TimeProvider _timeProvider;

        public EscrowService(AFDbContext db, IHubContext<GameHub> hub, TimeProvider timeProvider)
        {
            _db = db;
            _hub = hub;
            _timeProvider = timeProvider;
        }

        public async Task<ServiceResult<EscrowContractDto>> CreateAsync(Guid clientId, CreateEscrowRequest req, CancellationToken ct)
        {
            if (req == null || req.GoldFee < 0 || string.IsNullOrWhiteSpace(req.RecipeId) ||
                !GameCatalog.Recipes.TryGetValue(req.RecipeId, out var recipe) ||
                recipe.Profession != ProfessionType.Blacksmithing)
            {
                return ServiceResult<EscrowContractDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_ESCROW_RECIPE", "Valid Blacksmithing recipeId and non-negative goldFee are required.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var client = await DbInventoryHelper.LockPlayerAsync(_db, clientId, ct);

            if (client == null)
            {
                return ServiceResult<EscrowContractDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Client player not found.");
            }

            if (client.Gold < req.GoldFee)
            {
                return ServiceResult<EscrowContractDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_GOLD", "Insufficient gold for escrow fee.");
            }

            await _db.Entry(client).Collection(p => p.InventoryStacks).LoadAsync(ct);

            var lockedMats = new List<InventoryStackDto>();
            foreach (var ing in recipe.Ingredients)
            {
                if (!DbInventoryHelper.TryConsumeItem(client.InventoryStacks, ing.ItemId, ing.Quantity))
                {
                    return ServiceResult<EscrowContractDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_MATERIALS", $"Insufficient {ing.ItemId} to lock into escrow.");
                }

                lockedMats.Add(new InventoryStackDto { ItemId = ing.ItemId, Quantity = ing.Quantity });
            }

            client.Gold -= req.GoldFee;

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            var contract = new EscrowContractEntity
            {
                Id = Guid.NewGuid(),
                ClientPlayerId = clientId,
                BlacksmithPlayerId = null,
                RecipeId = recipe.Id,
                GoldFee = req.GoldFee,
                LockedMaterialsJson = JsonSerializer.Serialize(lockedMats, BackendJsonOptions.Default),
                Status = EscrowStatus.Open,
                ResultEquipmentInstanceId = null,
                CreatedAtUtc = now,
                AcceptedAtUtc = null,
                CompletedAtUtc = null
            };

            _db.EscrowContracts.Add(contract);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var dto = await BuildDtoAsync(contract, ct);
            await BroadcastEscrowAsync(dto, ct);
            return ServiceResult<EscrowContractDto>.Created(dto);
        }

        public async Task<ServiceResult<List<EscrowContractDto>>> ListAsync(Guid callerId, CancellationToken ct)
        {
            var contracts = await _db.EscrowContracts
                .AsNoTracking()
                .Where(c => c.Status == EscrowStatus.Open || c.ClientPlayerId == callerId || c.BlacksmithPlayerId == callerId)
                .OrderByDescending(c => c.CreatedAtUtc)
                .ToListAsync(ct);

            var playerIds = contracts
                .SelectMany(c => c.BlacksmithPlayerId.HasValue ? new[] { c.ClientPlayerId, c.BlacksmithPlayerId.Value } : new[] { c.ClientPlayerId })
                .Distinct()
                .ToList();

            var players = await _db.Players
                .AsNoTracking()
                .Where(p => playerIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, p => p.DisplayName, ct);

            var eqIds = contracts
                .Where(c => c.ResultEquipmentInstanceId.HasValue)
                .Select(c => c.ResultEquipmentInstanceId.Value)
                .ToList();

            var equipments = eqIds.Count > 0
                ? await _db.EquipmentInstances
                    .AsNoTracking()
                    .Where(e => eqIds.Contains(e.Id))
                    .ToDictionaryAsync(e => e.Id, ct)
                : new Dictionary<Guid, EquipmentInstanceEntity>();

            var dtos = contracts.Select(c =>
            {
                players.TryGetValue(c.ClientPlayerId, out var clientName);
                string bsName = string.Empty;
                if (c.BlacksmithPlayerId.HasValue)
                {
                    players.TryGetValue(c.BlacksmithPlayerId.Value, out bsName);
                }
                EquipmentInstanceEntity eq = null;
                if (c.ResultEquipmentInstanceId.HasValue)
                {
                    equipments.TryGetValue(c.ResultEquipmentInstanceId.Value, out eq);
                }
                return MapContract(c, clientName ?? string.Empty, bsName ?? string.Empty, eq);
            }).ToList();

            return ServiceResult<List<EscrowContractDto>>.Ok(dtos);
        }

        public async Task<ServiceResult<EscrowContractDto>> AcceptAsync(Guid blacksmithId, Guid contractId, CancellationToken ct)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var contract = await _db.EscrowContracts
                .FromSqlInterpolated($"SELECT * FROM \"EscrowContracts\" WHERE \"Id\" = {contractId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (contract == null)
            {
                return ServiceResult<EscrowContractDto>.Fail(StatusCodes.Status404NotFound, "ESCROW_NOT_FOUND", "Escrow contract not found.");
            }

            if (contract.ClientPlayerId == blacksmithId)
            {
                return ServiceResult<EscrowContractDto>.Fail(StatusCodes.Status400BadRequest, "SELF_ACCEPT_FORBIDDEN", "Client cannot accept their own crafting escrow contract.");
            }

            if (contract.Status != EscrowStatus.Open)
            {
                return ServiceResult<EscrowContractDto>.Fail(StatusCodes.Status409Conflict, "ESCROW_NOT_OPEN", "Escrow contract is no longer open.");
            }

            var players = await DbInventoryHelper.LockPlayersInOrderAsync(_db, new[] { contract.ClientPlayerId, blacksmithId }, ct);
            var blacksmith = players.FirstOrDefault(p => p.Id == blacksmithId);
            if (blacksmith == null)
            {
                return ServiceResult<EscrowContractDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Blacksmith player not found.");
            }

            if (GameCatalog.Recipes.TryGetValue(contract.RecipeId, out var recipe))
            {
                await _db.Entry(blacksmith).Collection(p => p.Professions).LoadAsync(ct);
                var bsProf = blacksmith.Professions.FirstOrDefault(p => p.ProfessionType == ProfessionType.Blacksmithing);
                int bsLevel = bsProf?.Level ?? 1;
                if (bsLevel < recipe.RequiredLevel)
                {
                    return ServiceResult<EscrowContractDto>.Fail(StatusCodes.Status403Forbidden, "RECIPE_LEVEL_LOCKED", $"Blacksmithing level {recipe.RequiredLevel} required for {recipe.Name}.");
                }
            }

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            contract.BlacksmithPlayerId = blacksmithId;
            contract.Status = EscrowStatus.InProgress;
            contract.AcceptedAtUtc = now;

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var dto = await BuildDtoAsync(contract, ct);
            await BroadcastEscrowAsync(dto, ct);
            return ServiceResult<EscrowContractDto>.Ok(dto);
        }

        public async Task<ServiceResult<EscrowContractDto>> CompleteAsync(Guid callerId, Guid contractId, CancellationToken ct)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var contract = await _db.EscrowContracts
                .FromSqlInterpolated($"SELECT * FROM \"EscrowContracts\" WHERE \"Id\" = {contractId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (contract == null)
            {
                return ServiceResult<EscrowContractDto>.Fail(StatusCodes.Status404NotFound, "ESCROW_NOT_FOUND", "Escrow contract not found.");
            }

            if (contract.BlacksmithPlayerId != callerId)
            {
                return ServiceResult<EscrowContractDto>.Fail(StatusCodes.Status403Forbidden, "NOT_ASSIGNED_BLACKSMITH", "Only the assigned blacksmith can complete this escrow contract.");
            }

            if (contract.Status != EscrowStatus.InProgress)
            {
                return ServiceResult<EscrowContractDto>.Fail(StatusCodes.Status409Conflict, "ESCROW_NOT_IN_PROGRESS", "Escrow contract is not in progress.");
            }

            if (!GameCatalog.Recipes.TryGetValue(contract.RecipeId, out var recipe) ||
                !GameCatalog.Items.TryGetValue(recipe.OutputItemId, out var outputItem))
            {
                return ServiceResult<EscrowContractDto>.Fail(StatusCodes.Status409Conflict, "INVALID_RECIPE", "Escrow recipe or output item not found.");
            }

            var lockedPlayers = await DbInventoryHelper.LockPlayersInOrderAsync(
                _db,
                new[] { contract.ClientPlayerId, contract.BlacksmithPlayerId.Value },
                ct);

            var client = lockedPlayers.FirstOrDefault(p => p.Id == contract.ClientPlayerId);
            var blacksmith = lockedPlayers.FirstOrDefault(p => p.Id == contract.BlacksmithPlayerId.Value);

            if (client == null || blacksmith == null)
            {
                return ServiceResult<EscrowContractDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Client or blacksmith player not found.");
            }

            await _db.Entry(blacksmith).Collection(p => p.Professions).LoadAsync(ct);
            var bsProf = blacksmith.Professions.FirstOrDefault(p => p.ProfessionType == ProfessionType.Blacksmithing);
            if (bsProf == null)
            {
                bsProf = new PlayerProfessionEntity
                {
                    PlayerId = blacksmith.Id,
                    ProfessionType = ProfessionType.Blacksmithing,
                    Xp = 0,
                    Level = 1
                };
                blacksmith.Professions.Add(bsProf);
                _db.PlayerProfessions.Add(bsProf);
            }

            if (bsProf.Level < recipe.RequiredLevel)
            {
                return ServiceResult<EscrowContractDto>.Fail(StatusCodes.Status403Forbidden, "RECIPE_LEVEL_LOCKED", $"Blacksmithing level {recipe.RequiredLevel} required for {recipe.Name}.");
            }

            if (blacksmith.Gold > long.MaxValue - contract.GoldFee)
            {
                return ServiceResult<EscrowContractDto>.Fail(StatusCodes.Status409Conflict, "GOLD_OVERFLOW", "Blacksmith gold balance would exceed maximum limit.");
            }

            var stats = CraftingMath.ComputeCraftedStats(outputItem, bsProf.Level);
            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);

            var equipment = new EquipmentInstanceEntity
            {
                Id = Guid.NewGuid(),
                OwnerPlayerId = client.Id,
                ItemId = outputItem.Id,
                QualityTier = stats.Tier,
                AttackBonus = stats.AttackBonus,
                DefenseBonus = stats.DefenseBonus,
                Durability = stats.MaxDurability,
                MaxDurability = stats.MaxDurability,
                IsEquipped = false,
                CrafterPlayerId = blacksmith.Id,
                CrafterName = blacksmith.DisplayName,
                CraftedAtUtc = now
            };

            _db.EquipmentInstances.Add(equipment);

            // Pay fee and grant Blacksmithing XP
            blacksmith.Gold += contract.GoldFee;
            DbInventoryHelper.AddProfessionXp(bsProf, recipe.XpReward);

            contract.Status = EscrowStatus.Completed;
            contract.ResultEquipmentInstanceId = equipment.Id;
            contract.CompletedAtUtc = now;

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var dto = MapContract(contract, client.DisplayName, blacksmith.DisplayName, equipment);
            await BroadcastEscrowAsync(dto, ct);
            return ServiceResult<EscrowContractDto>.Ok(dto);
        }

        public async Task<ServiceResult<EscrowContractDto>> CancelAsync(Guid callerId, Guid contractId, CancellationToken ct)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var contract = await _db.EscrowContracts
                .FromSqlInterpolated($"SELECT * FROM \"EscrowContracts\" WHERE \"Id\" = {contractId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (contract == null)
            {
                return ServiceResult<EscrowContractDto>.Fail(StatusCodes.Status404NotFound, "ESCROW_NOT_FOUND", "Escrow contract not found.");
            }

            bool isParticipant = callerId == contract.ClientPlayerId ||
                                 (contract.BlacksmithPlayerId.HasValue && callerId == contract.BlacksmithPlayerId.Value);
            if (!isParticipant)
            {
                return ServiceResult<EscrowContractDto>.Fail(StatusCodes.Status403Forbidden, "NOT_ESCROW_PARTICIPANT", "Only escrow participants may cancel this contract.");
            }

            if (contract.Status == EscrowStatus.Completed || contract.Status == EscrowStatus.Cancelled)
            {
                return ServiceResult<EscrowContractDto>.Fail(StatusCodes.Status409Conflict, "ESCROW_ALREADY_FINALIZED", "Completed or already cancelled escrow cannot be cancelled.");
            }

            var lockIds = contract.BlacksmithPlayerId.HasValue
                ? new[] { contract.ClientPlayerId, contract.BlacksmithPlayerId.Value }
                : new[] { contract.ClientPlayerId };

            var lockedPlayers = await DbInventoryHelper.LockPlayersInOrderAsync(_db, lockIds, ct);
            var client = lockedPlayers.FirstOrDefault(p => p.Id == contract.ClientPlayerId);

            if (client == null)
            {
                return ServiceResult<EscrowContractDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Client player not found.");
            }

            await _db.Entry(client).Collection(p => p.InventoryStacks).LoadAsync(ct);

            if (client.Gold > long.MaxValue - contract.GoldFee)
            {
                return ServiceResult<EscrowContractDto>.Fail(StatusCodes.Status409Conflict, "GOLD_OVERFLOW", "Client gold balance would exceed maximum limit.");
            }

            var lockedMats = DeserializeMats(contract.LockedMaterialsJson);
            if (lockedMats.Any(mat => !DbInventoryHelper.CanAddItem(client.InventoryStacks, mat.ItemId, mat.Quantity)))
            {
                return ServiceResult<EscrowContractDto>.Fail(StatusCodes.Status409Conflict, "INVENTORY_OVERFLOW", "Client inventory stack would exceed maximum limit.");
            }

            // Refund gold fee and locked materials to Client
            checked
            {
                client.Gold += contract.GoldFee;
            }
            foreach (var mat in lockedMats)
            {
                DbInventoryHelper.AddItem(_db, client.InventoryStacks, client.Id, mat.ItemId, mat.Quantity);
            }

            contract.Status = EscrowStatus.Cancelled;
            contract.CompletedAtUtc = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var dto = await BuildDtoAsync(contract, ct);
            await BroadcastEscrowAsync(dto, ct);
            return ServiceResult<EscrowContractDto>.Ok(dto);
        }

        private static List<InventoryStackDto> DeserializeMats(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new List<InventoryStackDto>();
            try
            {
                return JsonSerializer.Deserialize<List<InventoryStackDto>>(json, BackendJsonOptions.Default) ?? new List<InventoryStackDto>();
            }
            catch
            {
                return new List<InventoryStackDto>();
            }
        }

        private async Task<EscrowContractDto> BuildDtoAsync(EscrowContractEntity contract, CancellationToken ct)
        {
            var ids = contract.BlacksmithPlayerId.HasValue
                ? new[] { contract.ClientPlayerId, contract.BlacksmithPlayerId.Value }
                : new[] { contract.ClientPlayerId };

            var names = await _db.Players
                .AsNoTracking()
                .Where(p => ids.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, p => p.DisplayName, ct);

            names.TryGetValue(contract.ClientPlayerId, out var clientName);
            string bsName = string.Empty;
            if (contract.BlacksmithPlayerId.HasValue)
            {
                names.TryGetValue(contract.BlacksmithPlayerId.Value, out bsName);
            }

            EquipmentInstanceEntity eq = null;
            if (contract.ResultEquipmentInstanceId.HasValue)
            {
                eq = await _db.EquipmentInstances.AsNoTracking().FirstOrDefaultAsync(e => e.Id == contract.ResultEquipmentInstanceId.Value, ct);
            }

            return MapContract(contract, clientName ?? string.Empty, bsName ?? string.Empty, eq);
        }

        private async Task BroadcastEscrowAsync(EscrowContractDto dto, CancellationToken ct)
        {
            await _hub.Clients.Group(GameHub.PlayerGroup(dto.ClientPlayerId)).SendAsync("EscrowUpdated", dto, ct);
            if (dto.BlacksmithPlayerId.HasValue)
            {
                await _hub.Clients.Group(GameHub.PlayerGroup(dto.BlacksmithPlayerId.Value)).SendAsync("EscrowUpdated", dto, ct);
            }
        }

        private static EscrowContractDto MapContract(
            EscrowContractEntity c,
            string clientName,
            string blacksmithName,
            EquipmentInstanceEntity eq)
        {
            return new EscrowContractDto
            {
                Id = c.Id,
                ClientPlayerId = c.ClientPlayerId,
                ClientDisplayName = clientName,
                BlacksmithPlayerId = c.BlacksmithPlayerId,
                BlacksmithDisplayName = blacksmithName,
                RecipeId = c.RecipeId,
                GoldFee = c.GoldFee,
                LockedMaterials = DeserializeMats(c.LockedMaterialsJson),
                Status = c.Status,
                ResultEquipmentInstanceId = c.ResultEquipmentInstanceId,
                ResultEquipment = eq != null ? AuthAndPlayerService.MapEquipment(eq) : null,
                CreatedAtUtc = DateTimeUtcHelper.EnsureUtc(c.CreatedAtUtc),
                AcceptedAtUtc = DateTimeUtcHelper.EnsureUtc(c.AcceptedAtUtc),
                CompletedAtUtc = DateTimeUtcHelper.EnsureUtc(c.CompletedAtUtc)
            };
        }
    }
}

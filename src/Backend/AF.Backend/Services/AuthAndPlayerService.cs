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
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

namespace AF.Backend.Services
{
    public class AuthAndPlayerService
    {
        private readonly AFDbContext _db;
        private readonly IPasswordHasher<PlayerEntity> _passwordHasher;
        private readonly JwtTokenService _jwt;
        private readonly TimeProvider _timeProvider;
        private readonly IConnectionMultiplexer _redis;
        private readonly OnlinePlayerTracker _onlineTracker;

        public AuthAndPlayerService(
            AFDbContext db,
            IPasswordHasher<PlayerEntity> passwordHasher,
            JwtTokenService jwt,
            TimeProvider timeProvider,
            IConnectionMultiplexer redis = null,
            OnlinePlayerTracker onlineTracker = null)
        {
            _db = db;
            _passwordHasher = passwordHasher;
            _jwt = jwt;
            _timeProvider = timeProvider;
            _redis = redis;
            _onlineTracker = onlineTracker;
        }

        public async Task<ServiceResult<AuthResponseDto>> RegisterAsync(AuthRegisterRequest req, CancellationToken ct)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password))
            {
                return ServiceResult<AuthResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_REGISTRATION", "Username and password are required.");
            }

            var username = req.Username.Trim();
            if (username.Length < 3 || username.Length > 64)
            {
                return ServiceResult<AuthResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_REGISTRATION", "Username must be between 3 and 64 characters.");
            }

            var displayName = string.IsNullOrWhiteSpace(req.DisplayName) ? username : req.DisplayName.Trim();
            if (displayName.Length > 64)
            {
                return ServiceResult<AuthResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_REGISTRATION", "DisplayName must not exceed 64 characters.");
            }

            if (await _db.Players.AnyAsync(p => p.Username == username, ct))
            {
                return ServiceResult<AuthResponseDto>.Fail(StatusCodes.Status409Conflict, "USERNAME_TAKEN", "Username already exists.");
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;

            var player = new PlayerEntity
            {
                Id = Guid.NewGuid(),
                Username = username,
                DisplayName = displayName,
                Gold = 200,
                ActiveBuffJson = null
            };
            player.PasswordHash = _passwordHasher.HashPassword(player, req.Password);

            foreach (ProfessionType prof in Enum.GetValues(typeof(ProfessionType)))
            {
                player.Professions.Add(new PlayerProfessionEntity
                {
                    PlayerId = player.Id,
                    ProfessionType = prof,
                    Xp = 0,
                    Level = 1
                });
            }

            player.InventoryStacks.Add(new InventoryStackEntity { PlayerId = player.Id, ItemId = "seed_wheat", Quantity = 5 });
            player.InventoryStacks.Add(new InventoryStackEntity { PlayerId = player.Id, ItemId = "seed_herb", Quantity = 3 });
            player.InventoryStacks.Add(new InventoryStackEntity { PlayerId = player.Id, ItemId = "seed_fiber", Quantity = 3 });
            player.InventoryStacks.Add(new InventoryStackEntity { PlayerId = player.Id, ItemId = "mat_wood", Quantity = 12 });
            player.InventoryStacks.Add(new InventoryStackEntity { PlayerId = player.Id, ItemId = "mat_stone", Quantity = 8 });

            var homestead = new HomesteadEntity
            {
                OwnerPlayerId = player.Id,
                AllowVisitorVisit = true,
                AllowVisitorSteal = false,
                StealQuotaPerVisitor = 2,
                StealCooldownSeconds = 300,
                UpdatedAtUtc = DateTimeUtcHelper.EnsureUtc(now)
            };

            for (int i = 0; i < 6; i++)
            {
                homestead.Plots.Add(new HomesteadPlotEntity
                {
                    Id = Guid.NewGuid(),
                    OwnerPlayerId = player.Id,
                    PlotIndex = i,
                    CropId = null,
                    PlantedAtUtc = null,
                    GrowthSeconds = 0,
                    IsWatered = false,
                    StealCount = 0
                });
            }

            homestead.Structures.AddRange(StarterHomesteadLayout.CreateStarterStructures(player.Id, now));

            player.Homestead = homestead;
            _db.Players.Add(player);

            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                return ServiceResult<AuthResponseDto>.Fail(StatusCodes.Status409Conflict, "USERNAME_TAKEN", "Username already exists.");
            }

            _onlineTracker?.TouchPlayer(player.Id, player.Username, player.DisplayName, now);
            var (token, expiresAtUtc) = _jwt.GenerateToken(player);
            return ServiceResult<AuthResponseDto>.Created(new AuthResponseDto
            {
                Token = token,
                ExpiresAtUtc = expiresAtUtc,
                Player = MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<AuthResponseDto>> LoginAsync(AuthLoginRequest req, CancellationToken ct)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password))
            {
                return ServiceResult<AuthResponseDto>.Fail(StatusCodes.Status401Unauthorized, "INVALID_LOGIN", "Invalid username or password.");
            }

            var username = req.Username.Trim();
            var player = await LoadFullPlayerAsync(p => p.Username == username, ct);
            if (player == null)
            {
                return ServiceResult<AuthResponseDto>.Fail(StatusCodes.Status401Unauthorized, "INVALID_LOGIN", "Invalid username or password.");
            }

            var verify = _passwordHasher.VerifyHashedPassword(player, player.PasswordHash, req.Password);
            if (verify == PasswordVerificationResult.Failed)
            {
                return ServiceResult<AuthResponseDto>.Fail(StatusCodes.Status401Unauthorized, "INVALID_LOGIN", "Invalid username or password.");
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            _onlineTracker?.TouchPlayer(player.Id, player.Username, player.DisplayName, DateTimeUtcHelper.EnsureUtc(now));
            var (token, expiresAtUtc) = _jwt.GenerateToken(player);
            return ServiceResult<AuthResponseDto>.Ok(new AuthResponseDto
            {
                Token = token,
                ExpiresAtUtc = expiresAtUtc,
                Player = MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<PlayerProfileDto>> GetProfileAsync(Guid playerId, CancellationToken ct)
        {
            var player = await LoadFullPlayerAsync(p => p.Id == playerId, ct);
            if (player == null)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            _onlineTracker?.TouchPlayer(player.Id, player.Username, player.DisplayName, now);
            return ServiceResult<PlayerProfileDto>.Ok(MapProfile(player, now));
        }

        public async Task<ServiceResult<PlayerProfileDto>> GatherAsync(Guid playerId, GatherRequest req, CancellationToken ct)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.ItemId) || !GameCatalog.Items.TryGetValue(req.ItemId, out _))
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_GATHER", "Valid itemId is required.");
            }

            if (req.Quantity <= 0 || req.Quantity > 10_000)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_QUANTITY", "Quantity must be between 1 and 10000.");
            }

            if (!Enum.IsDefined(typeof(ProfessionType), req.Profession))
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_PROFESSION", "Invalid profession.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await DbInventoryHelper.LockPlayerAsync(_db, playerId, ct);

            if (player == null)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.EquipmentInstances).LoadAsync(ct);

            if (!DbInventoryHelper.CanAddItem(player.InventoryStacks, req.ItemId, req.Quantity))
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status409Conflict, "INVENTORY_OVERFLOW", "Inventory stack quantity would exceed maximum limit.");
            }

            DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, req.ItemId, req.Quantity);

            var prof = player.Professions.FirstOrDefault(p => p.ProfessionType == req.Profession);
            if (prof == null)
            {
                prof = new PlayerProfessionEntity { PlayerId = player.Id, ProfessionType = req.Profession, Xp = 0, Level = 1 };
                player.Professions.Add(prof);
                _db.PlayerProfessions.Add(prof);
            }

            long xpGain = Math.Min(int.MaxValue, 15L * req.Quantity);
            DbInventoryHelper.AddProfessionXp(prof, xpGain);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            _onlineTracker?.TouchPlayer(player.Id, player.Username, player.DisplayName, now);
            return ServiceResult<PlayerProfileDto>.Ok(MapProfile(player, now));
        }

        public async Task<ServiceResult<CookResponseDto>> CookAsync(Guid playerId, CookRequest req, CancellationToken ct)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.RecipeId) || !GameCatalog.Recipes.TryGetValue(req.RecipeId, out var recipe) || recipe.Profession != ProfessionType.CookingAlchemy)
            {
                return ServiceResult<CookResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_RECIPE", "Valid CookingAlchemy recipeId is required.");
            }

            if (!GameCatalog.Items.TryGetValue(recipe.OutputItemId, out var outputItem))
            {
                return ServiceResult<CookResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_ITEM", "Recipe output item not found.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await DbInventoryHelper.LockPlayerAsync(_db, playerId, ct);

            if (player == null)
            {
                return ServiceResult<CookResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);

            var prof = player.Professions.FirstOrDefault(p => p.ProfessionType == ProfessionType.CookingAlchemy);
            if (prof == null)
            {
                prof = new PlayerProfessionEntity { PlayerId = player.Id, ProfessionType = ProfessionType.CookingAlchemy, Xp = 0, Level = 1 };
                player.Professions.Add(prof);
                _db.PlayerProfessions.Add(prof);
            }

            if (prof.Level < recipe.RequiredLevel)
            {
                return ServiceResult<CookResponseDto>.Fail(StatusCodes.Status403Forbidden, "RECIPE_LEVEL_LOCKED", $"CookingAlchemy level {recipe.RequiredLevel} required for {recipe.Name}.");
            }

            foreach (var ing in recipe.Ingredients)
            {
                if (!DbInventoryHelper.TryConsumeItemOrQualityVariant(player.InventoryStacks, ing.ItemId, ing.Quantity))
                {
                    return ServiceResult<CookResponseDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_MATERIALS", $"Insufficient {ing.ItemId} to cook {recipe.Name}.");
                }
            }

            DbInventoryHelper.AddProfessionXp(prof, recipe.XpReward);

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            ActiveBuffDto buff = null;
            if (outputItem.Category == ItemCategory.Consumable)
            {
                buff = new ActiveBuffDto
                {
                    SourceItemId = outputItem.Id,
                    MaxHpBonus = outputItem.BuffMaxHpBonus,
                    MaxStaminaBonus = outputItem.BuffMaxStaminaBonus,
                    AttackDamageMultiplier = outputItem.BuffAttackDamageMultiplier,
                    StaminaRegenMultiplier = outputItem.BuffStaminaRegenMultiplier,
                    ParryWindowBonusSeconds = outputItem.BuffParryWindowBonusSeconds,
                    ChargedDamageMultiplier = outputItem.BuffChargedDamageMultiplier,
                    ExpiresAtUtc = DateTimeUtcHelper.EnsureUtc(now.AddSeconds(outputItem.BuffDurationSeconds))
                };

                player.ActiveBuffJson = JsonSerializer.Serialize(buff, BackendJsonOptions.Default);
                player.ActiveBuffParryWindowBonusSeconds = outputItem.BuffParryWindowBonusSeconds;
                player.ActiveBuffChargedDamageMultiplier = outputItem.BuffChargedDamageMultiplier;
            }
            else
            {
                if (!DbInventoryHelper.CanAddItem(player.InventoryStacks, outputItem.Id, recipe.OutputQuantity))
                {
                    return ServiceResult<CookResponseDto>.Fail(StatusCodes.Status409Conflict, "INVENTORY_OVERFLOW", "Inventory stack quantity would exceed maximum limit.");
                }
                DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, outputItem.Id, recipe.OutputQuantity);
            }

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<CookResponseDto>.Ok(new CookResponseDto
            {
                ActiveBuff = buff,
                Professions = MapProfessions(player.Professions),
                Inventory = MapInventory(player.InventoryStacks)
            });
        }

        public async Task<ServiceResult<ForgeResponseDto>> ForgeAsync(Guid playerId, ForgeRequest req, CancellationToken ct)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.RecipeId) ||
                !GameCatalog.Recipes.TryGetValue(req.RecipeId, out var recipe) ||
                recipe.Profession != ProfessionType.Blacksmithing)
            {
                return ServiceResult<ForgeResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_RECIPE", "Valid Blacksmithing recipeId is required.");
            }

            if (!GameCatalog.Items.TryGetValue(recipe.OutputItemId, out var outputItem))
            {
                return ServiceResult<ForgeResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_ITEM", "Recipe output item not found.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await DbInventoryHelper.LockPlayerAsync(_db, playerId, ct);

            if (player == null)
            {
                return ServiceResult<ForgeResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.EquipmentInstances).LoadAsync(ct);

            var bsProf = player.Professions.FirstOrDefault(p => p.ProfessionType == ProfessionType.Blacksmithing);
            if (bsProf == null)
            {
                bsProf = new PlayerProfessionEntity
                {
                    PlayerId = player.Id,
                    ProfessionType = ProfessionType.Blacksmithing,
                    Xp = 0,
                    Level = 1
                };
                player.Professions.Add(bsProf);
                _db.PlayerProfessions.Add(bsProf);
            }

            if (bsProf.Level < recipe.RequiredLevel)
            {
                return ServiceResult<ForgeResponseDto>.Fail(StatusCodes.Status403Forbidden, "RECIPE_LEVEL_LOCKED", $"Blacksmithing level {recipe.RequiredLevel} required for {recipe.Name}.");
            }

            foreach (var ing in recipe.Ingredients)
            {
                if (!DbInventoryHelper.TryConsumeItem(player.InventoryStacks, ing.ItemId, ing.Quantity))
                {
                    return ServiceResult<ForgeResponseDto>.Fail(StatusCodes.Status409Conflict, "INSUFFICIENT_MATERIALS", $"Insufficient {ing.ItemId} to forge {recipe.Name}.");
                }
            }

            var stats = CraftingMath.ComputeCraftedStats(outputItem, bsProf.Level);
            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);

            var equipment = new EquipmentInstanceEntity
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
                CrafterPlayerId = player.Id,
                CrafterName = player.DisplayName,
                CraftedAtUtc = now
            };

            player.EquipmentInstances.Add(equipment);
            _db.EquipmentInstances.Add(equipment);

            DbInventoryHelper.AddProfessionXp(bsProf, recipe.XpReward);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<ForgeResponseDto>.Ok(new ForgeResponseDto
            {
                CraftedEquipment = MapEquipment(equipment),
                Profile = MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<FishCatchResponseDto>> FishAsync(Guid playerId, FishCatchRequest req, CancellationToken ct)
        {
            if (req == null || !float.IsFinite(req.TimingAccuracy) || req.TimingAccuracy < 0f || req.TimingAccuracy > 1f)
            {
                return ServiceResult<FishCatchResponseDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_FISH_TIMING", "TimingAccuracy must be a finite number between 0 and 1.");
            }

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await DbInventoryHelper.LockPlayerAsync(_db, playerId, ct);

            if (player == null)
            {
                return ServiceResult<FishCatchResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.EquipmentInstances).LoadAsync(ct);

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

            float rareChance = FishingMath.ComputeRareFishChance(fishingProf.Level, req.TimingAccuracy);
            bool isPerfect = FishingMath.IsPerfectTiming(req.TimingAccuracy);
            double roll = Random.Shared.NextDouble();

            string caughtItemId;
            bool isRare;
            if (roll < rareChance * 0.65)
            {
                caughtItemId = "fish_golden_koi";
                isRare = true;
            }
            else if (roll < rareChance)
            {
                caughtItemId = "fish_abyssal";
                isRare = true;
            }
            else
            {
                caughtItemId = "fish_river";
                isRare = false;
            }

            if (!DbInventoryHelper.CanAddItem(player.InventoryStacks, caughtItemId, 1))
            {
                return ServiceResult<FishCatchResponseDto>.Fail(StatusCodes.Status409Conflict, "INVENTORY_OVERFLOW", "Inventory stack quantity would exceed maximum limit.");
            }

            DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, caughtItemId, 1);

            int xpGained = FishingMath.ComputeFishingXp(isRare, req.TimingAccuracy);
            DbInventoryHelper.AddProfessionXp(fishingProf, xpGained);

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            return ServiceResult<FishCatchResponseDto>.Ok(new FishCatchResponseDto
            {
                CaughtItemId = caughtItemId,
                Quantity = 1,
                XpGained = xpGained,
                IsPerfectTiming = isPerfect,
                IsRareCatch = isRare,
                Profile = MapProfile(player, now)
            });
        }

        public async Task<ServiceResult<PlayerProfileDto>> EquipAsync(
            Guid playerId,
            Guid equipmentInstanceId,
            EquippedSlotKind? targetSlot,
            CancellationToken ct)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await DbInventoryHelper.LockPlayerAsync(_db, playerId, ct);

            if (player == null)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            var targetEq = await _db.EquipmentInstances.FirstOrDefaultAsync(e => e.Id == equipmentInstanceId, ct);
            if (targetEq == null)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status404NotFound, "EQUIPMENT_NOT_FOUND", "Equipment instance not found.");
            }

            if (targetEq.OwnerPlayerId != playerId)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status403Forbidden, "NOT_EQUIPMENT_OWNER", "You do not own this equipment.");
            }

            if (!GameCatalog.Items.TryGetValue(targetEq.ItemId, out var targetDef) || targetDef.Slot == EquipmentSlot.None)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status400BadRequest, "NOT_EQUIPPABLE", "Item cannot be equipped.");
            }

            EquippedSlotKind resolvedSlot;
            if (targetDef.Slot == EquipmentSlot.Armor)
            {
                if (targetSlot.HasValue && targetSlot.Value != EquippedSlotKind.Armor)
                {
                    return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_EQUIP_SLOT", "Invalid equipment slot for armor.");
                }
                resolvedSlot = EquippedSlotKind.Armor;
            }
            else if (targetDef.Slot == EquipmentSlot.Weapon)
            {
                if (targetSlot.HasValue && targetSlot.Value != EquippedSlotKind.PrimaryWeapon && targetSlot.Value != EquippedSlotKind.SecondaryWeapon)
                {
                    return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status400BadRequest, "INVALID_EQUIP_SLOT", "Invalid equipment slot for weapon.");
                }
                resolvedSlot = targetSlot ?? EquippedSlotKind.PrimaryWeapon;
            }
            else
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status400BadRequest, "NOT_EQUIPPABLE", "Item cannot be equipped.");
            }

            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.EquipmentInstances).LoadAsync(ct);

            foreach (var eq in player.EquipmentInstances)
            {
                if (eq.Id == targetEq.Id)
                {
                    eq.IsEquipped = true;
                    eq.EquippedSlot = resolvedSlot;
                }
                else
                {
                    var effectiveEqSlot = ResolveEffectiveSlot(eq);
                    if (effectiveEqSlot == resolvedSlot)
                    {
                        eq.IsEquipped = false;
                        eq.EquippedSlot = EquippedSlotKind.None;
                    }
                }
            }

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);
            _onlineTracker?.TouchPlayer(player.Id, player.Username, player.DisplayName, now);
            return ServiceResult<PlayerProfileDto>.Ok(MapProfile(player, now));
        }

        private static EquippedSlotKind ResolveEffectiveSlot(EquipmentInstanceEntity eq)
        {
            if (eq == null || !eq.IsEquipped)
            {
                return EquippedSlotKind.None;
            }

            if (eq.EquippedSlot != EquippedSlotKind.None)
            {
                return eq.EquippedSlot;
            }

            if (GameCatalog.Items.TryGetValue(eq.ItemId, out var def))
            {
                if (def.Slot == EquipmentSlot.Armor) return EquippedSlotKind.Armor;
                if (def.Slot == EquipmentSlot.Weapon) return EquippedSlotKind.PrimaryWeapon;
            }

            return EquippedSlotKind.None;
        }

        public async Task<ServiceResult<DeathPenaltyResponseDto>> ApplyDeathPenaltyAsync(Guid playerId, CancellationToken ct)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await DbInventoryHelper.LockPlayerAsync(_db, playerId, ct);

            if (player == null)
            {
                return ServiceResult<DeathPenaltyResponseDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.EquipmentInstances).LoadAsync(ct);

            bool buffCleared = !string.IsNullOrEmpty(player.ActiveBuffJson);
            player.ActiveBuffJson = null;
            player.ActiveBuffParryWindowBonusSeconds = 0f;
            player.ActiveBuffChargedDamageMultiplier = 1.0f;

            var currentElixir = DeserializeActiveElixir(player.ActiveElixirJson, DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime));
            if (currentElixir != null && CookingAlchemyMath.IsCombatElixir(currentElixir.EffectKind))
            {
                player.ActiveElixirJson = null;
                buffCleared = true;
            }

            foreach (var eq in player.EquipmentInstances.Where(e => e.IsEquipped))
            {
                eq.Durability = Math.Max(0, eq.Durability - CombatMath.SoftcoreDurabilityLoss);
            }

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<DeathPenaltyResponseDto>.Ok(new DeathPenaltyResponseDto
            {
                Profile = MapProfile(player, _timeProvider.GetUtcNow().UtcDateTime),
                DurabilityLossApplied = CombatMath.SoftcoreDurabilityLoss,
                BuffCleared = buffCleared
            });
        }

        public async Task<ServiceResult<PlayerProfileDto>> GrantDevTestKitAsync(Guid playerId, DevTestKitType kit, CancellationToken ct)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var player = await DbInventoryHelper.LockPlayerAsync(_db, playerId, ct);

            if (player == null)
            {
                return ServiceResult<PlayerProfileDto>.Fail(StatusCodes.Status404NotFound, "PLAYER_NOT_FOUND", "Player not found.");
            }

            await _db.Entry(player).Collection(p => p.Professions).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.InventoryStacks).LoadAsync(ct);
            await _db.Entry(player).Collection(p => p.EquipmentInstances).LoadAsync(ct);

            var now = DateTimeUtcHelper.EnsureUtc(_timeProvider.GetUtcNow().UtcDateTime);

            bool isCombatKit = kit == DevTestKitType.ResetLevelOne
                || kit == DevTestKitType.AllWeapons
                || kit == DevTestKitType.EndgameMasterwork;
            if (isCombatKit)
            {
                foreach (var eq in player.EquipmentInstances)
                {
                    eq.IsEquipped = false;
                    eq.EquippedSlot = EquippedSlotKind.None;
                }
            }

            if (kit == DevTestKitType.ResetLevelOne)
            {
                player.ActiveBuffJson = null;
                player.ActiveElixirJson = null;
            }
            else if (kit == DevTestKitType.AllWeapons)
            {
                player.Gold = Math.Max(player.Gold, 5_000);
                GrantOrUpdateDevEquipment(player, "equip_iron_blade", 4, EquippedSlotKind.PrimaryWeapon, now);
                GrantOrUpdateDevEquipment(player, "equip_arcane_staff", 4, EquippedSlotKind.SecondaryWeapon, now);
                GrantOrUpdateDevEquipment(player, "equip_sentinel_greatsword", 4, EquippedSlotKind.None, now);
                GrantOrUpdateDevEquipment(player, "equip_hunter_bow", 4, EquippedSlotKind.None, now);
                GrantOrUpdateDevEquipment(player, "equip_guardian_mail", 4, EquippedSlotKind.Armor, now);

                EnsureMinimumInventory(player, "mat_wood", 20);
                EnsureMinimumInventory(player, "mat_stone", 20);
                EnsureMinimumInventory(player, "ore_iron", 20);
                EnsureMinimumInventory(player, "ore_coal", 15);
                EnsureMinimumInventory(player, "crop_fiber", 15);
            }
            else if (kit == DevTestKitType.EndgameMasterwork)
            {
                player.Gold = Math.Max(player.Gold, 50_000);
                int lv15Xp = ProfessionMath.GetXpRequiredForLevel(15);
                foreach (ProfessionType profType in Enum.GetValues(typeof(ProfessionType)))
                {
                    var prof = player.Professions.FirstOrDefault(p => p.ProfessionType == profType);
                    if (prof == null)
                    {
                        prof = new PlayerProfessionEntity { PlayerId = player.Id, ProfessionType = profType, Xp = lv15Xp, Level = 15 };
                        player.Professions.Add(prof);
                        _db.PlayerProfessions.Add(prof);
                    }
                    else if (prof.Level < 15)
                    {
                        prof.Xp = Math.Max(prof.Xp, lv15Xp);
                        prof.Level = 15;
                    }
                }

                GrantOrUpdateDevEquipment(player, "equip_sentinel_greatsword", 15, EquippedSlotKind.PrimaryWeapon, now);
                GrantOrUpdateDevEquipment(player, "equip_arcane_staff", 15, EquippedSlotKind.SecondaryWeapon, now);
                GrantOrUpdateDevEquipment(player, "equip_golden_blade", 15, EquippedSlotKind.None, now);
                GrantOrUpdateDevEquipment(player, "equip_hunter_bow", 15, EquippedSlotKind.None, now);
                GrantOrUpdateDevEquipment(player, "equip_mythril_aegis", 15, EquippedSlotKind.Armor, now);

                foreach (var itemId in new[] { "mat_wood", "mat_stone", "ore_iron", "ore_coal", "ore_gold", "ore_mythril", "crop_wheat", "crop_herb", "crop_fiber", "fish_river", "fish_abyssal", "fish_golden_koi", "drop_beast_fang", "drop_boss_core" })
                {
                    EnsureMinimumInventory(player, itemId, 50);
                }

                if (GameCatalog.Items.TryGetValue("food_golden_feast", out var feast))
                {
                    var buff = new ActiveBuffDto
                    {
                        SourceItemId = feast.Id,
                        MaxHpBonus = feast.BuffMaxHpBonus,
                        MaxStaminaBonus = feast.BuffMaxStaminaBonus,
                        AttackDamageMultiplier = feast.BuffAttackDamageMultiplier,
                        StaminaRegenMultiplier = feast.BuffStaminaRegenMultiplier,
                        ExpiresAtUtc = now.AddMinutes(30)
                    };
                    player.ActiveBuffJson = JsonSerializer.Serialize(buff, BackendJsonOptions.Default);
                }
            }
            else if (kit == DevTestKitType.FarmStarterRich)
            {
                player.Gold = Math.Max(player.Gold, 5_000);
                foreach (var seedId in FarmMath.AllSeedIds)
                {
                    if (GameCatalog.Items.TryGetValue(seedId, out var sDef) && sDef.RequiredFarmRank <= 4)
                    {
                        EnsureMinimumInventory(player, seedId, 5);
                    }
                }
                EnsureMinimumInventory(player, "seed_crystal_lotus", 3);
                EnsureMinimumInventory(player, "fert_speed", 5);
                EnsureMinimumInventory(player, "fert_quality", 5);
                EnsureMinimumInventory(player, "mat_wood", 30);
                EnsureMinimumInventory(player, "mat_stone", 30);
                EnsureMinimumInventory(player, "ore_iron", 10);
                EnsureMinimumInventory(player, "ore_gold", 5);

                var richHs = await _db.Homesteads.FirstOrDefaultAsync(h => h.OwnerPlayerId == player.Id, ct);
                if (richHs != null)
                {
                    var progress = HomesteadService.DeserializeFarmProgress(richHs.FarmProgressJson);
                    progress.FarmRank = Math.Max(progress.FarmRank, 2);
                    richHs.FarmProgressJson = JsonSerializer.Serialize(progress, BackendJsonOptions.Default);
                    richHs.UpdatedAtUtc = now;
                }
            }
            else if (kit == DevTestKitType.FarmForceMutations)
            {
                var homestead = await _db.Homesteads
                    .Include(h => h.Plots)
                    .FirstOrDefaultAsync(h => h.OwnerPlayerId == player.Id, ct);
                if (homestead != null)
                {
                    foreach (var plot in homestead.Plots)
                    {
                        if (!string.IsNullOrEmpty(plot.CropId))
                        {
                            plot.Mutations = FarmMath.AllBaseMutationMask;
                            plot.PlantedAtUtc = now.AddMinutes(-15);
                        }
                    }
                    homestead.UpdatedAtUtc = now;
                }
            }
            else if (kit == DevTestKitType.FarmGrantMysteryPouch)
            {
                player.Gold = Math.Max(player.Gold, 6_000);
                int lv6Xp = ProfessionMath.GetXpRequiredForLevel(6);
                var farmProf = player.Professions.FirstOrDefault(p => p.ProfessionType == ProfessionType.Farming);
                if (farmProf == null)
                {
                    farmProf = new PlayerProfessionEntity { PlayerId = player.Id, ProfessionType = ProfessionType.Farming, Xp = lv6Xp, Level = 6 };
                    player.Professions.Add(farmProf);
                    _db.PlayerProfessions.Add(farmProf);
                }
                else if (farmProf.Level < 6)
                {
                    farmProf.Xp = Math.Max(farmProf.Xp, lv6Xp);
                    farmProf.Level = 6;
                }
                EnsureMinimumInventory(player, "item_mystery_seed_pouch", 3);
                EnsureMinimumInventory(player, "mat_wood", 30);
                EnsureMinimumInventory(player, "mat_stone", 30);
                EnsureMinimumInventory(player, "ore_iron", 15);
                EnsureMinimumInventory(player, "ore_gold", 10);

                var homestead = await _db.Homesteads.FirstOrDefaultAsync(h => h.OwnerPlayerId == player.Id, ct);
                if (homestead != null)
                {
                    var progress = HomesteadService.DeserializeFarmProgress(homestead.FarmProgressJson);
                    progress.FarmRank = 5;
                    progress.ToolTier = FarmToolTier.MasterArea3x3;
                    homestead.FarmProgressJson = JsonSerializer.Serialize(progress, BackendJsonOptions.Default);
                    homestead.UpdatedAtUtc = now;
                }
            }
            else if (kit == DevTestKitType.FarmRipenAllCrops)
            {
                var homestead = await _db.Homesteads
                    .Include(h => h.Plots)
                    .FirstOrDefaultAsync(h => h.OwnerPlayerId == player.Id, ct);
                if (homestead != null)
                {
                    foreach (var plot in homestead.Plots)
                    {
                        if (!string.IsNullOrEmpty(plot.CropId))
                        {
                            plot.PlantedAtUtc = now.AddMinutes(-15);
                        }
                    }
                    homestead.UpdatedAtUtc = now;
                }
            }
            else if (kit == DevTestKitType.FarmUnlockMilestones)
            {
                player.Gold = Math.Max(player.Gold, 3_000);
                int lv4Xp = ProfessionMath.GetXpRequiredForLevel(4);
                var farmProf = player.Professions.FirstOrDefault(p => p.ProfessionType == ProfessionType.Farming);
                if (farmProf == null)
                {
                    farmProf = new PlayerProfessionEntity { PlayerId = player.Id, ProfessionType = ProfessionType.Farming, Xp = lv4Xp, Level = 4 };
                    player.Professions.Add(farmProf);
                    _db.PlayerProfessions.Add(farmProf);
                }
                else if (farmProf.Level < 4)
                {
                    farmProf.Xp = Math.Max(farmProf.Xp, lv4Xp);
                    farmProf.Level = 4;
                }

                EnsureMinimumInventory(player, "mat_wood", 20);
                EnsureMinimumInventory(player, "mat_stone", 20);
                EnsureMinimumInventory(player, "ore_gold", 6);
                EnsureMinimumInventory(player, "crop_sunflower", 6);

                var homestead = await _db.Homesteads
                    .Include(h => h.Structures)
                    .FirstOrDefaultAsync(h => h.OwnerPlayerId == player.Id, ct);
                if (homestead != null)
                {
                    var progress = HomesteadService.DeserializeFarmProgress(homestead.FarmProgressJson);
                    progress.FarmRank = Math.Max(progress.FarmRank, 4);
                    progress.CompletedOrdersCount = Math.Max(progress.CompletedOrdersCount, FarmMath.RequiredOrdersForEnding);
                    progress.GoldenCropsHarvested = Math.Max(progress.GoldenCropsHarvested, 1);
                    foreach (var baseCropId in FarmMath.AllBaseCropIds)
                    {
                        if (!progress.HarvestedBaseCropIds.Contains(baseCropId))
                        {
                            progress.HarvestedBaseCropIds.Add(baseCropId);
                        }
                    }
                    bool hasMonument = homestead.Structures.Any(s => s.StructureType == HomesteadStructureType.GloryMonument);
                    int totalLife = player.Professions.Where(p => p.ProfessionType != ProfessionType.Warrior).Sum(p => p.Level);
                    FarmMath.EvaluateMilestones(progress, farmProf.Level, totalLife, hasMonument, now);
                    if (progress.FarmEndingCompleted)
                    {
                        HomesteadService.EnsureSkinUnlocked(player, "skin_master_homesteader");
                    }
                    homestead.FarmProgressJson = JsonSerializer.Serialize(progress, BackendJsonOptions.Default);
                    homestead.UpdatedAtUtc = now;
                }
            }
            else if (kit == DevTestKitType.FishingStarterKit)
            {
                player.Gold = Math.Max(player.Gold, 3_000);
                EnsureMinimumInventory(player, "bait_wheat_bran", 10);
                EnsureMinimumInventory(player, "bait_herb_worm", 10);
                EnsureMinimumInventory(player, "bait_crystal_dust", 10);
                EnsureMinimumInventory(player, "bait_seagod_aura", 10);
                EnsureMinimumInventory(player, "mat_wood", 15);
                EnsureMinimumInventory(player, "ore_iron", 10);
                EnsureMinimumInventory(player, "ore_gold", 10);
                EnsureMinimumInventory(player, "ore_mythril", 8);
                EnsureMinimumInventory(player, "crop_herb", 5);
                EnsureMinimumInventory(player, "crop_sunflower", 5);
                EnsureMinimumInventory(player, "crop_crystal_lotus", 4);
                EnsureMinimumInventory(player, "fish_abyssal", 3);
                EnsureMinimumInventory(player, "fish_golden_koi", 3);
            }
            else if (kit == DevTestKitType.FishingUnlockAllMax)
            {
                player.Gold = Math.Max(player.Gold, 8_000);
                int lv8Xp = ProfessionMath.GetXpRequiredForLevel(8);
                var fishProf = player.Professions.FirstOrDefault(p => p.ProfessionType == ProfessionType.Fishing);
                if (fishProf == null)
                {
                    fishProf = new PlayerProfessionEntity { PlayerId = player.Id, ProfessionType = ProfessionType.Fishing, Xp = lv8Xp, Level = 8 };
                    player.Professions.Add(fishProf);
                    _db.PlayerProfessions.Add(fishProf);
                }
                else if (fishProf.Level < 8)
                {
                    fishProf.Xp = Math.Max(fishProf.Xp, lv8Xp);
                    fishProf.Level = 8;
                }

                EnsureMinimumInventory(player, "bait_seagod_aura", 15);
                var fp = DeserializeFishingProgress(player.FishingProgressJson);
                fp.FishingRank = FishingMath.MaxFishingRank;
                foreach (FishingRodTier t in Enum.GetValues(typeof(FishingRodTier)))
                {
                    if (!fp.OwnedRodTiers.Contains(t)) fp.OwnedRodTiers.Add(t);
                }
                fp.EquippedRodTier = FishingRodTier.SeaGodLegendary;
                fp.EquippedBaitId = "bait_seagod_aura";
                fp.TotalFishCaught = Math.Max(fp.TotalFishCaught, 50);
                fp.RecordCatchCount = Math.Max(fp.RecordCatchCount, 10);

                FishingService.GrantDevTrophyFish(fp, "fish_crystal_arowana", FishMutationFlags.Crystal | FishMutationFlags.Golden, now);
                FishingService.GrantDevTrophyFish(fp, "fish_leviathan_king", FishMutationFlags.Moonlit | FishMutationFlags.Giant, now);
                player.FishingProgressJson = JsonSerializer.Serialize(fp, BackendJsonOptions.Default);
            }
            else if (kit == DevTestKitType.MiningBlacksmithStarterKit)
            {
                player.Gold = Math.Max(player.Gold, 4_000);
                EnsureMinimumInventory(player, "ore_coal", 20);
                EnsureMinimumInventory(player, "ore_iron", 25);
                EnsureMinimumInventory(player, "ore_gold", 16);
                EnsureMinimumInventory(player, "ore_mythril", 12);
                EnsureMinimumInventory(player, "ore_ancient_crystal", 8);
                EnsureMinimumInventory(player, "geode_rough", 5);
                EnsureMinimumInventory(player, "geode_crystal", 3);
                EnsureMinimumInventory(player, "charm_forge_protection", 5);
                EnsureMinimumInventory(player, "mat_wood", 20);
                EnsureMinimumInventory(player, "crop_fiber", 10);
                EnsureMinimumInventory(player, "drop_beast_fang", 4);
                EnsureMinimumInventory(player, "drop_boss_core", 3);
                foreach (var gemId in GameCatalog.Gems.Keys) EnsureMinimumInventory(player, gemId, 2);
                foreach (var runeId in GameCatalog.Runes.Keys) EnsureMinimumInventory(player, runeId, 1);

                var mbp = DeserializeMiningBlacksmithProgress(player.MiningBlacksmithProgressJson);
                if (!mbp.UnlockedPickaxeTiers.Contains(PickaxeTier.Iron)) mbp.UnlockedPickaxeTiers.Add(PickaxeTier.Iron);
                if (!mbp.UnlockedPickaxeTiers.Contains(PickaxeTier.Gold)) mbp.UnlockedPickaxeTiers.Add(PickaxeTier.Gold);
                mbp.EquippedPickaxeTier = PickaxeTier.Gold;
                mbp.MiningRank = Math.Max(mbp.MiningRank, 2);
                player.MiningBlacksmithProgressJson = JsonSerializer.Serialize(mbp, BackendJsonOptions.Default);
            }
            else if (kit == DevTestKitType.MiningBlacksmithUnlockAllMax)
            {
                player.Gold = Math.Max(player.Gold, 15_000);
                foreach (var pType in new[] { ProfessionType.Mining, ProfessionType.Blacksmithing })
                {
                    int lv12Xp = ProfessionMath.GetXpRequiredForLevel(12);
                    var prof = player.Professions.FirstOrDefault(p => p.ProfessionType == pType);
                    if (prof == null)
                    {
                        prof = new PlayerProfessionEntity { PlayerId = player.Id, ProfessionType = pType, Xp = lv12Xp, Level = 12 };
                        player.Professions.Add(prof);
                        _db.PlayerProfessions.Add(prof);
                    }
                    else if (prof.Level < 12)
                    {
                        prof.Xp = Math.Max(prof.Xp, lv12Xp);
                        prof.Level = 12;
                    }
                }

                EnsureMinimumInventory(player, "ore_iron", 30);
                EnsureMinimumInventory(player, "ore_gold", 25);
                EnsureMinimumInventory(player, "ore_mythril", 25);
                EnsureMinimumInventory(player, "ore_ancient_crystal", 20);
                EnsureMinimumInventory(player, "geode_crystal", 6);
                EnsureMinimumInventory(player, "mat_legendary_blank", 3);
                EnsureMinimumInventory(player, "charm_forge_protection", 12);
                EnsureMinimumInventory(player, "crop_crystal_lotus", 3);
                EnsureMinimumInventory(player, "crop_sunflower", 4);
                EnsureMinimumInventory(player, "crop_jade_grape", 4);
                EnsureMinimumInventory(player, "fish_golden_koi", 2);
                EnsureMinimumInventory(player, "fish_storm_marlin", 2);
                EnsureMinimumInventory(player, "fish_moon_stingray", 2);
                EnsureMinimumInventory(player, "drop_boss_core", 5);
                foreach (var gemId in GameCatalog.Gems.Keys) EnsureMinimumInventory(player, gemId, 3);
                foreach (var runeId in GameCatalog.Runes.Keys) EnsureMinimumInventory(player, runeId, 2);

                var mbp = DeserializeMiningBlacksmithProgress(player.MiningBlacksmithProgressJson);
                mbp.MiningRank = 5;
                mbp.BlacksmithRank = 5;
                mbp.RankEnhancePoints = 50;
                mbp.RankOverLevelSuccesses = 3;
                foreach (PickaxeTier tier in Enum.GetValues(typeof(PickaxeTier)))
                {
                    if (!mbp.UnlockedPickaxeTiers.Contains(tier)) mbp.UnlockedPickaxeTiers.Add(tier);
                }
                mbp.EquippedPickaxeTier = PickaxeTier.Void;
                foreach (var mId in MiningMath.AllMineralAlmanacIds)
                {
                    if (!mbp.DiscoveredMineralIds.Contains(mId)) mbp.DiscoveredMineralIds.Add(mId);
                }
                player.MiningBlacksmithProgressJson = JsonSerializer.Serialize(mbp, BackendJsonOptions.Default);
            }
            else if (kit == DevTestKitType.CookingAlchemyStarterKit)
            {
                player.Gold = Math.Max(player.Gold, 2500L);
                var cookProf = player.Professions.FirstOrDefault(p => p.ProfessionType == ProfessionType.CookingAlchemy);
                if (cookProf != null && cookProf.Level < 3)
                {
                    cookProf.Level = 3;
                    cookProf.Xp = Math.Max(cookProf.Xp, ProfessionMath.GetXpRequiredForLevel(3));
                }

                EnsureMinimumInventory(player, "crop_wheat", 15);
                EnsureMinimumInventory(player, "crop_herb", 15);
                EnsureMinimumInventory(player, "crop_strawberry", 12);
                EnsureMinimumInventory(player, "crop_pumpkin", 8);
                EnsureMinimumInventory(player, "crop_crystal_lotus", 4);
                EnsureMinimumInventory(player, "fish_river", 6);
                EnsureMinimumInventory(player, "fish_rain_carp", 5);
                EnsureMinimumInventory(player, "fish_golden_koi", 4);
                EnsureMinimumInventory(player, "ore_iron", 10);
                EnsureMinimumInventory(player, "ore_gold", 6);
                EnsureMinimumInventory(player, "ore_ancient_crystal", 6);
                EnsureMinimumInventory(player, "gem_ruby", 2);
                EnsureMinimumInventory(player, "gem_emerald", 2);
                EnsureMinimumInventory(player, "gem_citrine", 2);
            }
            else if (kit == DevTestKitType.CookingAlchemyUnlockAllMax)
            {
                player.Gold = Math.Max(player.Gold, 8000L);
                var cookProf = player.Professions.FirstOrDefault(p => p.ProfessionType == ProfessionType.CookingAlchemy);
                if (cookProf != null && cookProf.Level < 10)
                {
                    cookProf.Level = 10;
                    cookProf.Xp = Math.Max(cookProf.Xp, 4500);
                }

                var cap = DeserializeCookingAlchemyProgress(player.CookingAlchemyProgressJson);
                cap.Rank = 5;
                cap.FlaskTier = 5;
                cap.TotalCraftedCount = Math.Max(cap.TotalCraftedCount, 30);
                cap.MasterpieceCount = Math.Max(cap.MasterpieceCount, 12);
                for (int i = 0; i < GameCatalog.CulinaryAlmanac.Count; i++)
                {
                    var rid = GameCatalog.CulinaryAlmanac[i].RecipeId;
                    if (!cap.DiscoveredRecipeIds.Contains(rid)) cap.DiscoveredRecipeIds.Add(rid);
                    if (CookingAlchemyMath.GetRecipeCraftCount(cap, rid) < 5)
                    {
                        CookingAlchemyMath.IncrementRecipeCraftCount(cap, rid, 5 - CookingAlchemyMath.GetRecipeCraftCount(cap, rid));
                    }
                }
                if (!cap.ClaimedAlmanacMilestones.Contains(1)) cap.ClaimedAlmanacMilestones.Add(1);
                if (!cap.ClaimedAlmanacMilestones.Contains(2)) cap.ClaimedAlmanacMilestones.Add(2);
                if (!cap.ClaimedAlmanacMilestones.Contains(3)) cap.ClaimedAlmanacMilestones.Add(3);
                player.CookingAlchemyProgressJson = JsonSerializer.Serialize(cap, BackendJsonOptions.Default);

                EnsureMinimumInventory(player, "food_dragon_sovereign_feast", 3);
                EnsureMinimumInventory(player, "elixir_crit_fury", 3);
                EnsureMinimumInventory(player, "elixir_forge_blessing", 3);
                EnsureMinimumInventory(player, "elixir_farm_mutation", 3);
                EnsureMinimumInventory(player, "crop_herb", 20);
                EnsureMinimumInventory(player, "fish_leviathan_king", 3);
                EnsureMinimumInventory(player, "crop_crystal_lotus", 6);
                EnsureMinimumInventory(player, "ore_ancient_crystal", 10);
            }

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            if (!isCombatKit && _redis != null)
            {
                try
                {
                    await _redis.GetDatabase().KeyDeleteAsync($"homestead:{player.Id}");
                }
                catch
                {
                    // Best-effort cache invalidation
                }
            }

            return ServiceResult<PlayerProfileDto>.Ok(MapProfile(player, now));
        }

        private void GrantOrUpdateDevEquipment(
            PlayerEntity player,
            string itemId,
            int blacksmithLevel,
            EquippedSlotKind slot,
            DateTime now)
        {
            if (!GameCatalog.Items.TryGetValue(itemId, out var def)) return;
            var stats = CraftingMath.ComputeCraftedStats(def, blacksmithLevel);

            var existing = player.EquipmentInstances.FirstOrDefault(e => e.ItemId == itemId && e.QualityTier == stats.Tier);
            if (existing == null)
            {
                existing = new EquipmentInstanceEntity
                {
                    Id = Guid.NewGuid(),
                    OwnerPlayerId = player.Id,
                    ItemId = itemId,
                    QualityTier = stats.Tier,
                    AttackBonus = stats.AttackBonus,
                    DefenseBonus = stats.DefenseBonus,
                    Durability = stats.MaxDurability,
                    MaxDurability = stats.MaxDurability,
                    IsEquipped = slot != EquippedSlotKind.None,
                    EquippedSlot = slot,
                    CrafterPlayerId = player.Id,
                    CrafterName = "Admin",
                    CraftedAtUtc = now
                };
                player.EquipmentInstances.Add(existing);
                _db.EquipmentInstances.Add(existing);
            }
            else
            {
                existing.Durability = existing.MaxDurability;
                existing.IsEquipped = slot != EquippedSlotKind.None;
                existing.EquippedSlot = slot;
            }
        }

        private void EnsureMinimumInventory(PlayerEntity player, string itemId, int minQty)
        {
            var stack = player.InventoryStacks.FirstOrDefault(s => s.ItemId == itemId);
            int current = stack?.Quantity ?? 0;
            if (current < minQty)
            {
                DbInventoryHelper.AddItem(_db, player.InventoryStacks, player.Id, itemId, minQty - current);
            }
        }

        private async Task<PlayerEntity> LoadFullPlayerAsync(System.Linq.Expressions.Expression<Func<PlayerEntity, bool>> predicate, CancellationToken ct)
        {
            return await _db.Players
                .Include(p => p.Professions)
                .Include(p => p.InventoryStacks)
                .Include(p => p.EquipmentInstances)
                .FirstOrDefaultAsync(predicate, ct);
        }

        public static PlayerProfileDto MapProfile(PlayerEntity player, DateTime utcNow)
        {
            ActiveBuffDto activeBuff = null;
            if (!string.IsNullOrWhiteSpace(player.ActiveBuffJson))
            {
                try
                {
                    var parsed = JsonSerializer.Deserialize<ActiveBuffDto>(player.ActiveBuffJson, BackendJsonOptions.Default);
                    if (parsed != null)
                    {
                        parsed.ExpiresAtUtc = DateTimeUtcHelper.EnsureUtc(parsed.ExpiresAtUtc);
                        if (parsed.ExpiresAtUtc > utcNow)
                        {
                            activeBuff = parsed;
                        }
                    }
                }
                catch
                {
                    activeBuff = null;
                }
            }

            List<string> unlockedSkins = DeserializeUnlockedSkins(player.UnlockedSkinsJson);
            string equippedSkin = string.IsNullOrWhiteSpace(player.EquippedSkinId) || !GameCatalog.Skins.ContainsKey(player.EquippedSkinId)
                ? "skin_classic_farmer"
                : player.EquippedSkinId;

            return new PlayerProfileDto
            {
                Id = player.Id,
                Username = player.Username,
                DisplayName = player.DisplayName,
                Gold = player.Gold,
                EquippedSkinId = equippedSkin,
                UnlockedSkinIds = unlockedSkins,
                ActiveBuff = activeBuff,
                ActiveElixir = DeserializeActiveElixir(player.ActiveElixirJson, utcNow),
                Professions = MapProfessions(player.Professions),
                Inventory = MapInventory(player.InventoryStacks),
                Equipment = player.EquipmentInstances
                    .OrderBy(e => e.CraftedAtUtc)
                    .Select(MapEquipment)
                    .ToList(),
                FishingProgress = DeserializeFishingProgress(player.FishingProgressJson),
                MiningBlacksmithProgress = DeserializeMiningBlacksmithProgress(player.MiningBlacksmithProgressJson),
                CookingAlchemyProgress = DeserializeCookingAlchemyProgress(player.CookingAlchemyProgressJson)
            };
        }

        public static ActiveElixirBuffDto DeserializeActiveElixir(string json, DateTime utcNow)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                var parsed = JsonSerializer.Deserialize<ActiveElixirBuffDto>(json, BackendJsonOptions.Default);
                if (parsed != null)
                {
                    parsed.ExpiresAtUtc = DateTimeUtcHelper.EnsureUtc(parsed.ExpiresAtUtc);
                    if (parsed.ExpiresAtUtc > utcNow)
                    {
                        return parsed;
                    }
                }
            }
            catch
            {
                // ignore malformed json
            }
            return null;
        }

        public static CookingAlchemyProgressDto DeserializeCookingAlchemyProgress(string json)
        {
            CookingAlchemyProgressDto p = null;
            if (!string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    p = JsonSerializer.Deserialize<CookingAlchemyProgressDto>(json, BackendJsonOptions.Default);
                }
                catch
                {
                    p = null;
                }
            }
            return EnsureNormalizedCookingAlchemyProgress(p);
        }

        public static CookingAlchemyProgressDto EnsureNormalizedCookingAlchemyProgress(CookingAlchemyProgressDto p)
        {
            p ??= new CookingAlchemyProgressDto();
            p.Rank = Math.Clamp(p.Rank, 1, CookingAlchemyMath.MaxCookingRank);
            p.FlaskTier = Math.Clamp(p.FlaskTier, 1, CookingAlchemyMath.MaxFlaskTier);
            p.RecipeCraftCounts ??= new List<RecipeCraftCountDto>();
            p.DiscoveredRecipeIds ??= new List<string>();
            p.ClaimedAlmanacMilestones ??= new List<int>();
            p.QualityReserve ??= new List<ConsumableQualityReserveDto>();
            return p;
        }

        public static MiningBlacksmithProgressDto DeserializeMiningBlacksmithProgress(string json)
        {
            MiningBlacksmithProgressDto mbp = null;
            if (!string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    mbp = JsonSerializer.Deserialize<MiningBlacksmithProgressDto>(json, BackendJsonOptions.Default);
                }
                catch
                {
                    mbp = null;
                }
            }
            return EnsureNormalizedMiningBlacksmithProgress(mbp);
        }

        public static MiningBlacksmithProgressDto EnsureNormalizedMiningBlacksmithProgress(MiningBlacksmithProgressDto p)
        {
            p ??= new MiningBlacksmithProgressDto();
            p.MiningRank = Math.Clamp(p.MiningRank, 1, 5);
            p.BlacksmithRank = Math.Clamp(p.BlacksmithRank, 1, 5);
            p.UnlockedPickaxeTiers ??= new List<PickaxeTier>();
            if (!p.UnlockedPickaxeTiers.Contains(PickaxeTier.Wood)) p.UnlockedPickaxeTiers.Add(PickaxeTier.Wood);
            if (!Enum.IsDefined(typeof(PickaxeTier), p.EquippedPickaxeTier) || !p.UnlockedPickaxeTiers.Contains(p.EquippedPickaxeTier))
            {
                p.EquippedPickaxeTier = PickaxeTier.Wood;
            }
            p.DiscoveredMineralIds ??= new List<string>();
            p.ClaimedMineralMilestones ??= new List<int>();
            return p;
        }

        public static FishingProgressDto DeserializeFishingProgress(string json)
        {
            FishingProgressDto fp = null;
            if (!string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    fp = JsonSerializer.Deserialize<FishingProgressDto>(json, BackendJsonOptions.Default);
                }
                catch
                {
                    fp = null;
                }
            }
            return FishingMath.EnsureNormalizedProgress(fp);
        }

        public static List<string> DeserializeUnlockedSkins(string json)
        {
            var result = new List<string>();
            if (!string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    var parsed = JsonSerializer.Deserialize<List<string>>(json, BackendJsonOptions.Default);
                    if (parsed != null)
                    {
                        foreach (var id in parsed)
                        {
                            if (!string.IsNullOrWhiteSpace(id) && !result.Contains(id))
                            {
                                result.Add(id);
                            }
                        }
                    }
                }
                catch
                {
                    // Fallback below
                }
            }
            if (!result.Contains("skin_classic_farmer"))
            {
                result.Insert(0, "skin_classic_farmer");
            }
            foreach (var kvp in GameCatalog.Skins)
            {
                if (kvp.Value.BuyPrice <= 0 && !kvp.Value.RequiresFarmEnding && !result.Contains(kvp.Key))
                {
                    result.Add(kvp.Key);
                }
            }
            return result;
        }

        public static List<ProfessionProgressDto> MapProfessions(IEnumerable<PlayerProfessionEntity> professions)
        {
            return professions
                .OrderBy(p => (int)p.ProfessionType)
                .Select(p => new ProfessionProgressDto
                {
                    Profession = p.ProfessionType,
                    Xp = p.Xp,
                    Level = p.Level,
                    ProgressToNextLevel = ProfessionMath.GetLevelProgress(p.Xp)
                })
                .ToList();
        }

        public static List<InventoryStackDto> MapInventory(IEnumerable<InventoryStackEntity> stacks)
        {
            return stacks
                .Where(s => s.Quantity > 0)
                .OrderBy(s => s.ItemId)
                .Select(s => new InventoryStackDto
                {
                    ItemId = s.ItemId,
                    Quantity = s.Quantity
                })
                .ToList();
        }

        public static EquipmentInstanceDto MapEquipment(EquipmentInstanceEntity e)
        {
            var gems = new List<string>();
            if (!string.IsNullOrWhiteSpace(e.SocketedGemsJson))
            {
                try
                {
                    var parsed = JsonSerializer.Deserialize<List<string>>(e.SocketedGemsJson, BackendJsonOptions.Default);
                    if (parsed != null) gems.AddRange(parsed.Where(g => !string.IsNullOrWhiteSpace(g)));
                }
                catch
                {
                    // ignore malformed json
                }
            }

            return new EquipmentInstanceDto
            {
                Id = e.Id,
                ItemId = e.ItemId,
                QualityTier = e.QualityTier,
                AttackBonus = e.AttackBonus,
                DefenseBonus = e.DefenseBonus,
                Durability = e.Durability,
                MaxDurability = e.MaxDurability,
                IsEquipped = e.IsEquipped,
                EquippedSlot = ResolveEffectiveSlot(e),
                CrafterPlayerId = e.CrafterPlayerId,
                CrafterName = e.CrafterName,
                CraftedAtUtc = DateTimeUtcHelper.EnsureUtc(e.CraftedAtUtc),
                EnhancementLevel = e.EnhancementLevel,
                FailCount = e.FailCount,
                GreatSuccessBonusPercent = e.GreatSuccessBonusPercent,
                FailurePenaltyPercent = e.FailurePenaltyPercent,
                RuneId = e.RuneId ?? string.Empty,
                SocketedGemIds = gems,
                IsMonsterDrop = e.IsMonsterDrop
            };
        }
    }
}

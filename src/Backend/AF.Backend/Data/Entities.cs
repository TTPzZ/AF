using System;
using System.Collections.Generic;
using AF.Shared.Enums;

namespace AF.Backend.Data
{
    public class PlayerEntity
    {
        public Guid Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public long Gold { get; set; }
        public string ActiveBuffJson { get; set; }
        public string EquippedSkinId { get; set; } = "skin_classic_farmer";
        public string UnlockedSkinsJson { get; set; } = "[\"skin_classic_farmer\"]";
        public string FishingProgressJson { get; set; } = "{}";
        public string MiningBlacksmithProgressJson { get; set; } = "{}";
        public string CookingAlchemyProgressJson { get; set; } = "{}";
        public string ActiveElixirJson { get; set; }
        public float ActiveBuffParryWindowBonusSeconds { get; set; }
        public float ActiveBuffChargedDamageMultiplier { get; set; } = 1.0f;

        public List<PlayerProfessionEntity> Professions { get; set; } = new();
        public List<InventoryStackEntity> InventoryStacks { get; set; } = new();
        public List<EquipmentInstanceEntity> EquipmentInstances { get; set; } = new();
        public HomesteadEntity Homestead { get; set; }
    }

    public class PlayerProfessionEntity
    {
        public Guid PlayerId { get; set; }
        public ProfessionType ProfessionType { get; set; }
        public int Xp { get; set; }
        public int Level { get; set; }

        public PlayerEntity Player { get; set; }
    }

    public class InventoryStackEntity
    {
        public Guid PlayerId { get; set; }
        public string ItemId { get; set; } = string.Empty;
        public int Quantity { get; set; }

        public PlayerEntity Player { get; set; }
    }

    public class EquipmentInstanceEntity
    {
        public Guid Id { get; set; }
        public Guid OwnerPlayerId { get; set; }
        public string ItemId { get; set; } = string.Empty;
        public QualityTier QualityTier { get; set; }
        public int AttackBonus { get; set; }
        public int DefenseBonus { get; set; }
        public int Durability { get; set; }
        public int MaxDurability { get; set; }
        public bool IsEquipped { get; set; }
        public EquippedSlotKind EquippedSlot { get; set; } = EquippedSlotKind.None;
        public Guid CrafterPlayerId { get; set; }
        public string CrafterName { get; set; } = string.Empty;
        public DateTime CraftedAtUtc { get; set; }
        public int EnhancementLevel { get; set; }
        public int FailCount { get; set; }
        public int GreatSuccessBonusPercent { get; set; }
        public int FailurePenaltyPercent { get; set; }
        public string RuneId { get; set; } = string.Empty;
        public string SocketedGemsJson { get; set; } = "[]";
        public bool IsMonsterDrop { get; set; }

        public PlayerEntity OwnerPlayer { get; set; }
    }

    public class LobbyEntity
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public Guid HostPlayerId { get; set; }
        public string RelayJoinCode { get; set; } = string.Empty;
        public string HostAddress { get; set; } = string.Empty;
        public int Port { get; set; }
        public int MaxPlayers { get; set; }
        public LobbyStatus Status { get; set; }
        public DateTime CreatedAtUtc { get; set; }

        public List<LobbyMemberEntity> Members { get; set; } = new();
    }

    public class LobbyMemberEntity
    {
        public Guid LobbyId { get; set; }
        public Guid PlayerId { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public DateTime JoinedAtUtc { get; set; }

        public LobbyEntity Lobby { get; set; }
    }

    public class HomesteadEntity
    {
        public Guid OwnerPlayerId { get; set; }
        public bool AllowVisitorVisit { get; set; } = true;
        public bool AllowVisitorSteal { get; set; }
        public int StealQuotaPerVisitor { get; set; } = 2;
        public int StealCooldownSeconds { get; set; } = 300;
        public DateTime UpdatedAtUtc { get; set; }
        public int FarmDay { get; set; } = 1;
        public HomesteadWeather Weather { get; set; } = HomesteadWeather.Sunny;
        public string PendingShipmentJson { get; set; } = "[]";
        public string FarmProgressJson { get; set; } = "{}";
        public string MutatedCropsJson { get; set; } = "[]";

        public PlayerEntity OwnerPlayer { get; set; }
        public List<HomesteadPlotEntity> Plots { get; set; } = new();
        public List<HomesteadStructureEntity> Structures { get; set; } = new();
    }

    public class HomesteadStructureEntity
    {
        public Guid Id { get; set; }
        public Guid OwnerPlayerId { get; set; }
        public HomesteadStructureType StructureType { get; set; }
        public int GridX { get; set; }
        public int GridY { get; set; }
        public int RotationDegrees { get; set; }
        public int? LinkedPlotIndex { get; set; }
        public DateTime PlacedAtUtc { get; set; }

        public HomesteadEntity Homestead { get; set; }
    }

    public class HomesteadPlotEntity
    {
        public Guid Id { get; set; }
        public Guid OwnerPlayerId { get; set; }
        public int PlotIndex { get; set; }
        public string CropId { get; set; }
        public DateTime? PlantedAtUtc { get; set; }
        public int GrowthSeconds { get; set; }
        public bool IsWatered { get; set; }
        public int StealCount { get; set; }
        public string FertilizerId { get; set; }
        public SoilTier SoilTier { get; set; } = SoilTier.Normal;
        public CropMutationFlags Mutations { get; set; } = CropMutationFlags.None;

        public HomesteadEntity Homestead { get; set; }
    }

    public class HomesteadStealLogEntity
    {
        public Guid Id { get; set; }
        public Guid OwnerPlayerId { get; set; }
        public Guid VisitorPlayerId { get; set; }
        public int PlotIndex { get; set; }
        public string ItemId { get; set; } = string.Empty;
        public DateTime StolenAtUtc { get; set; }
    }

    public class TradeSessionEntity
    {
        public Guid Id { get; set; }
        public Guid PlayerAId { get; set; }
        public Guid PlayerBId { get; set; }
        public TradeStatus Status { get; set; }
        public long PlayerAGold { get; set; }
        public long PlayerBGold { get; set; }
        public string PlayerAOfferJson { get; set; } = "{}";
        public string PlayerBOfferJson { get; set; } = "{}";
        public bool PlayerALocked { get; set; }
        public bool PlayerBLocked { get; set; }
        public bool PlayerAConfirmed { get; set; }
        public bool PlayerBConfirmed { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? CompletedAtUtc { get; set; }
    }

    public class EscrowContractEntity
    {
        public Guid Id { get; set; }
        public Guid ClientPlayerId { get; set; }
        public Guid? BlacksmithPlayerId { get; set; }
        public string RecipeId { get; set; } = string.Empty;
        public long GoldFee { get; set; }
        public string LockedMaterialsJson { get; set; } = "[]";
        public EscrowStatus Status { get; set; }
        public Guid? ResultEquipmentInstanceId { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? AcceptedAtUtc { get; set; }
        public DateTime? CompletedAtUtc { get; set; }
    }

    public static class StarterHomesteadLayout
    {
        public static List<HomesteadStructureEntity> CreateStarterStructures(Guid ownerPlayerId, DateTime utcNow)
        {
            var placedAt = utcNow.Kind == DateTimeKind.Utc ? utcNow : DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
            return new List<HomesteadStructureEntity>
            {
                new HomesteadStructureEntity { Id = Guid.NewGuid(), OwnerPlayerId = ownerPlayerId, StructureType = HomesteadStructureType.FarmPlot, GridX = 7, GridY = 8, RotationDegrees = 0, LinkedPlotIndex = 0, PlacedAtUtc = placedAt },
                new HomesteadStructureEntity { Id = Guid.NewGuid(), OwnerPlayerId = ownerPlayerId, StructureType = HomesteadStructureType.FarmPlot, GridX = 8, GridY = 8, RotationDegrees = 0, LinkedPlotIndex = 1, PlacedAtUtc = placedAt },
                new HomesteadStructureEntity { Id = Guid.NewGuid(), OwnerPlayerId = ownerPlayerId, StructureType = HomesteadStructureType.FarmPlot, GridX = 9, GridY = 8, RotationDegrees = 0, LinkedPlotIndex = 2, PlacedAtUtc = placedAt },
                new HomesteadStructureEntity { Id = Guid.NewGuid(), OwnerPlayerId = ownerPlayerId, StructureType = HomesteadStructureType.FarmPlot, GridX = 7, GridY = 9, RotationDegrees = 0, LinkedPlotIndex = 3, PlacedAtUtc = placedAt },
                new HomesteadStructureEntity { Id = Guid.NewGuid(), OwnerPlayerId = ownerPlayerId, StructureType = HomesteadStructureType.FarmPlot, GridX = 8, GridY = 9, RotationDegrees = 0, LinkedPlotIndex = 4, PlacedAtUtc = placedAt },
                new HomesteadStructureEntity { Id = Guid.NewGuid(), OwnerPlayerId = ownerPlayerId, StructureType = HomesteadStructureType.FarmPlot, GridX = 9, GridY = 9, RotationDegrees = 0, LinkedPlotIndex = 5, PlacedAtUtc = placedAt },
                new HomesteadStructureEntity { Id = Guid.NewGuid(), OwnerPlayerId = ownerPlayerId, StructureType = HomesteadStructureType.CookingStation, GridX = 12, GridY = 8, RotationDegrees = 0, LinkedPlotIndex = null, PlacedAtUtc = placedAt },
                new HomesteadStructureEntity { Id = Guid.NewGuid(), OwnerPlayerId = ownerPlayerId, StructureType = HomesteadStructureType.Forge, GridX = 12, GridY = 10, RotationDegrees = 0, LinkedPlotIndex = null, PlacedAtUtc = placedAt },
                new HomesteadStructureEntity { Id = Guid.NewGuid(), OwnerPlayerId = ownerPlayerId, StructureType = HomesteadStructureType.Chest, GridX = 11, GridY = 7, RotationDegrees = 0, LinkedPlotIndex = null, PlacedAtUtc = placedAt },
                new HomesteadStructureEntity { Id = Guid.NewGuid(), OwnerPlayerId = ownerPlayerId, StructureType = HomesteadStructureType.Lantern, GridX = 10, GridY = 7, RotationDegrees = 0, LinkedPlotIndex = null, PlacedAtUtc = placedAt }
            };
        }
    }
}

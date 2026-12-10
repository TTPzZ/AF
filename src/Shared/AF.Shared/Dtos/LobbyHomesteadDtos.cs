using System;
using System.Collections.Generic;
using AF.Shared.Enums;

namespace AF.Shared.Dtos
{
    public class CreateLobbyRequest
    {
        public string Name { get; set; } = string.Empty;
        public string RelayJoinCode { get; set; } = string.Empty;
        public string HostAddress { get; set; } = "127.0.0.1";
        public int Port { get; set; } = 7777;
        public int MaxPlayers { get; set; } = 4;
    }

    public class LobbyMemberDto
    {
        public Guid PlayerId { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public DateTime JoinedAtUtc { get; set; }
    }

    public class LobbyDto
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
        public List<LobbyMemberDto> Members { get; set; } = new List<LobbyMemberDto>();
    }

    public class HomesteadPlotDto
    {
        public int PlotIndex { get; set; }
        public string CropId { get; set; }
        public DateTime? PlantedAtUtc { get; set; }
        public int GrowthSeconds { get; set; }
        public bool IsWatered { get; set; }
        public int StealCount { get; set; }
        public DateTime? ReadyAtUtc { get; set; }
        public string FertilizerId { get; set; }
        public SoilTier SoilTier { get; set; } = SoilTier.Normal;
        public CropMutationFlags Mutations { get; set; } = CropMutationFlags.None;
    }

    public class HomesteadStructureDto
    {
        public Guid Id { get; set; }
        public HomesteadStructureType StructureType { get; set; }
        public int GridX { get; set; }
        public int GridY { get; set; }
        public int RotationDegrees { get; set; }
        public int? LinkedPlotIndex { get; set; }
        public DateTime PlacedAtUtc { get; set; }
    }

    public class HomesteadDto
    {
        public Guid OwnerPlayerId { get; set; }
        public string OwnerDisplayName { get; set; } = string.Empty;
        public bool AllowVisitorVisit { get; set; } = true;
        public bool AllowVisitorSteal { get; set; }
        public int StealQuotaPerVisitor { get; set; }
        public int StealCooldownSeconds { get; set; }
        public int GridWidth { get; set; } = 20;
        public int GridHeight { get; set; } = 20;
        public DateTime UpdatedAtUtc { get; set; }
        public int FarmDay { get; set; } = 1;
        public HomesteadWeather Weather { get; set; } = HomesteadWeather.Sunny;
        public List<PendingShipmentItemDto> PendingShipment { get; set; } = new List<PendingShipmentItemDto>();
        public List<MutatedCropInstanceDto> MutatedCrops { get; set; } = new List<MutatedCropInstanceDto>();
        public FarmProgressDto FarmProgress { get; set; } = new FarmProgressDto();
        public string LastHarvestedItemId { get; set; } = string.Empty;
        public int LastHarvestedQuantity { get; set; }
        public CropQuality LastHarvestedQuality { get; set; } = CropQuality.Normal;
        public CropMutationFlags LastHarvestedMutations { get; set; } = CropMutationFlags.None;
        public long LastHarvestedMutatedSellPrice { get; set; }
        public List<HomesteadPlotDto> Plots { get; set; } = new List<HomesteadPlotDto>();
        public List<HomesteadStructureDto> Structures { get; set; } = new List<HomesteadStructureDto>();
    }

    public class HomesteadSettingsRequest
    {
        public bool? AllowVisitorVisit { get; set; }
        public bool AllowVisitorSteal { get; set; }
        public int StealQuotaPerVisitor { get; set; } = 2;
        public int StealCooldownSeconds { get; set; } = 300;
    }

    public class PlaceStructureRequest
    {
        public HomesteadStructureType StructureType { get; set; }
        public int GridX { get; set; }
        public int GridY { get; set; }
        public int RotationDegrees { get; set; }
    }

    public class MoveStructureRequest
    {
        public int GridX { get; set; }
        public int GridY { get; set; }
        public int RotationDegrees { get; set; }
    }

    public class PlantCropRequest
    {
        public int PlotIndex { get; set; }
        public string SeedItemId { get; set; } = string.Empty;
    }

    public class PlotActionRequest
    {
        public int PlotIndex { get; set; }
    }

    public class HomesteadNotificationDto
    {
        public Guid OwnerPlayerId { get; set; }
        public Guid ActorPlayerId { get; set; }
        public string ActorDisplayName { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public int PlotIndex { get; set; }
        public string ItemId { get; set; } = string.Empty;
        public DateTime OccurredAtUtc { get; set; }
    }

    public class PendingShipmentItemDto
    {
        public string ItemId { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public long TotalGold { get; set; }
    }

    public class OrderRequirementDto
    {
        public string ItemId { get; set; } = string.Empty;
        public int Quantity { get; set; }
    }

    public class VillageOrderDto
    {
        public string OrderId { get; set; } = string.Empty;
        public string TitleKey { get; set; } = string.Empty;
        public int GoldReward { get; set; }
        public int XpReward { get; set; }
        public bool IsCompleted { get; set; }
        public List<OrderRequirementDto> Requirements { get; set; } = new List<OrderRequirementDto>();
    }

    public class FarmProgressDto
    {
        public long TotalFarmGoldEarned { get; set; }
        public int CompletedOrdersCount { get; set; }
        public int FarmRank { get; set; } = 1;
        public FarmToolTier ToolTier { get; set; } = FarmToolTier.BasicSingle;
        public int TotalCropsHarvested { get; set; }
        public int TotalMutationsDiscoveredCount { get; set; }
        public List<CropAlmanacEntryDto> Almanac { get; set; } = new List<CropAlmanacEntryDto>();
        public List<string> CompletedOrderIdsToday { get; set; } = new List<string>();
        public List<string> HarvestedBaseCropIds { get; set; } = new List<string>();
        public int GoldenCropsHarvested { get; set; }
        public bool MilestoneMasteryDone { get; set; }
        public bool MilestoneOrdersDone { get; set; }
        public bool MilestoneCollectionDone { get; set; }
        public bool MilestoneMonumentDone { get; set; }
        public bool FarmEndingCompleted { get; set; }
        public DateTime? FarmEndingCompletedAtUtc { get; set; }
        public List<VillageOrderDto> DailyOrders { get; set; } = new List<VillageOrderDto>();
    }

    public class FertilizePlotRequest
    {
        public int PlotIndex { get; set; }
        public string FertilizerId { get; set; } = string.Empty;
    }

    public class FarmShopBuyRequest
    {
        public string ItemId { get; set; } = string.Empty;
        public int Quantity { get; set; } = 1;
    }

    public class FarmSellRequest
    {
        public string ItemId { get; set; } = string.Empty;
        public int Quantity { get; set; } = 1;
        public bool Immediate { get; set; } = true;
    }

    public class CompleteOrderRequest
    {
        public string OrderId { get; set; } = string.Empty;
    }

    public class UnlockSkinRequest
    {
        public string SkinId { get; set; } = string.Empty;
    }

    public class EquipSkinRequest
    {
        public string SkinId { get; set; } = string.Empty;
    }

    public class SleepDayResponseDto
    {
        public int NewFarmDay { get; set; }
        public long ShipmentGoldEarned { get; set; }
        public int CropsRipenedCount { get; set; }
        public int PlotsAutoWateredCount { get; set; }
        public HomesteadDto Homestead { get; set; } = new HomesteadDto();
        public PlayerProfileDto Profile { get; set; } = new PlayerProfileDto();
    }

    public class FarmActionResponseDto
    {
        public long GoldDelta { get; set; }
        public string MessageKey { get; set; } = string.Empty;
        public HomesteadDto Homestead { get; set; } = new HomesteadDto();
        public PlayerProfileDto Profile { get; set; } = new PlayerProfileDto();
    }

    public class MutatedCropInstanceDto
    {
        public Guid Id { get; set; }
        public string BaseCropItemId { get; set; } = string.Empty;
        public CropQuality Quality { get; set; } = CropQuality.Normal;
        public CropMutationFlags Mutations { get; set; } = CropMutationFlags.None;
        public int Quantity { get; set; } = 1;
        public long UnitSellPrice { get; set; }
        public long TotalSellPrice { get; set; }
        public DateTime HarvestedAtUtc { get; set; }
    }

    public class CropAlmanacEntryDto
    {
        public string BaseCropItemId { get; set; } = string.Empty;
        public CropMutationFlags DiscoveredMutations { get; set; } = CropMutationFlags.None;
        public bool PouchRewardClaimed { get; set; }
    }

    public class UpgradePlotSoilRequest
    {
        public int PlotIndex { get; set; }
    }

    public class UpgradeToolRequest
    {
        public FarmToolTier TargetTier { get; set; }
    }

    public class ClaimAlmanacPouchRequest
    {
        public string BaseCropItemId { get; set; } = string.Empty;
    }

    public class OpenMysteryPouchResponseDto
    {
        public string GrantedSeedId { get; set; } = string.Empty;
        public int Quantity { get; set; } = 1;
        public PlayerProfileDto Profile { get; set; } = new PlayerProfileDto();
    }

    public class SellMutatedCropRequest
    {
        public Guid MutatedCropId { get; set; }
    }

    public class BatchPlotActionRequest
    {
        public List<int> PlotIndices { get; set; } = new List<int>();
        public string SelectedItemId { get; set; } = string.Empty;
    }

    public class BatchPlotActionResponseDto
    {
        public int PlantedCount { get; set; }
        public int WateredCount { get; set; }
        public int HarvestedCount { get; set; }
        public int MutatedHarvestCount { get; set; }
        public List<string> HarvestedMessages { get; set; } = new List<string>();
        public HomesteadDto Homestead { get; set; } = new HomesteadDto();
        public PlayerProfileDto Profile { get; set; } = new PlayerProfileDto();
    }

    public class SetWeatherRequest
    {
        public HomesteadWeather Weather { get; set; }
    }
}

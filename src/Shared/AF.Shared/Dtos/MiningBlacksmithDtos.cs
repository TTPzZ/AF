using System;
using System.Collections.Generic;
using AF.Shared.Enums;

namespace AF.Shared.Dtos
{
    public class MiningBlacksmithProgressDto
    {
        public int MiningRank { get; set; } = 1;
        public PickaxeTier EquippedPickaxeTier { get; set; } = PickaxeTier.Wood;
        public List<PickaxeTier> UnlockedPickaxeTiers { get; set; } = new List<PickaxeTier> { PickaxeTier.Wood };
        public int TotalNodesMined { get; set; }
        public int TotalSweetSpotHits { get; set; }
        public int TotalGeodesCracked { get; set; }
        public List<string> DiscoveredMineralIds { get; set; } = new List<string>();
        public List<int> ClaimedMineralMilestones { get; set; } = new List<int>();

        public int BlacksmithRank { get; set; } = 1;
        public int RankEnhancePoints { get; set; }
        public int RankOverLevelSuccesses { get; set; }
        public int TotalEnhancedSuccesses { get; set; }
        public int TotalGreatSuccesses { get; set; }
        public int TotalItemsShattered { get; set; }
    }

    public class MineStrikeV2Request
    {
        public string OreItemId { get; set; } = string.Empty;
        public bool HitSweetSpot { get; set; }
        public bool DepletedNode { get; set; }
    }

    public class MineStrikeV2ResponseDto
    {
        public string OreItemId { get; set; } = string.Empty;
        public int QuantityGained { get; set; }
        public string BonusItemId { get; set; } = string.Empty;
        public int BonusQuantity { get; set; }
        public int XpGained { get; set; }
        public bool HitSweetSpot { get; set; }
        public PlayerProfileDto Profile { get; set; } = new PlayerProfileDto();
    }

    public class PickaxeCraftRequest
    {
        public PickaxeTier Tier { get; set; } = PickaxeTier.Iron;
    }

    public class PickaxeEquipRequest
    {
        public PickaxeTier Tier { get; set; } = PickaxeTier.Wood;
    }

    public class CrackGeodeRequest
    {
        public string GeodeItemId { get; set; } = "geode_rough";
        public float HammerAccuracy { get; set; } = 0.5f;
    }

    public class CrackGeodeResponseDto
    {
        public string GemItemId { get; set; } = string.Empty;
        public string BonusItemId { get; set; } = string.Empty;
        public int BonusQuantity { get; set; }
        public bool IsNewDiscovery { get; set; }
        public PlayerProfileDto Profile { get; set; } = new PlayerProfileDto();
    }

    public class ClaimMineralMilestoneRequest
    {
        public int MilestoneIndex { get; set; }
    }

    public class ClaimMineralMilestoneResponseDto
    {
        public int MilestoneIndex { get; set; }
        public long GoldReward { get; set; }
        public string BonusItemId { get; set; } = string.Empty;
        public int BonusQuantity { get; set; }
        public PlayerProfileDto Profile { get; set; } = new PlayerProfileDto();
    }

    public class ForgeV2Request
    {
        public string RecipeId { get; set; } = string.Empty;
        public float HammerAccuracy { get; set; } = 0.5f;
        public string RuneItemId { get; set; } = string.Empty;
    }

    public class ForgeV2ResponseDto
    {
        public EquipmentInstanceDto CraftedEquipment { get; set; }
        public string CraftedStackItemId { get; set; } = string.Empty;
        public int CraftedStackQuantity { get; set; }
        public bool WasGreatSuccess { get; set; }
        public int GreatSuccessBonusPercent { get; set; }
        public PlayerProfileDto Profile { get; set; } = new PlayerProfileDto();
    }

    public class EnhanceEquipmentRequest
    {
        public Guid EquipmentId { get; set; }
        public float HammerAccuracy { get; set; } = 0.5f;
        public bool UseProtectionCharm { get; set; }
    }

    public class EnhanceEquipmentResponseDto
    {
        public bool Succeeded { get; set; }
        public bool GreatSuccess { get; set; }
        public int GreatSuccessBonusPercent { get; set; }
        public bool Shattered { get; set; }
        public bool ProtectionUsed { get; set; }
        public int PointsEarned { get; set; }
        public bool WasOverLevel { get; set; }
        public float EffectiveSuccessRate { get; set; }
        public List<string> RecoveredGemIds { get; set; } = new List<string>();
        public EquipmentInstanceDto Equipment { get; set; }
        public PlayerProfileDto Profile { get; set; } = new PlayerProfileDto();
    }

    public class SocketGemRequest
    {
        public Guid EquipmentId { get; set; }
        public string GemItemId { get; set; } = string.Empty;
    }

    public class RepairEquipmentRequest
    {
        public Guid EquipmentId { get; set; }
    }

    public class DismantleEquipmentRequest
    {
        public Guid EquipmentId { get; set; }
    }

    public class DismantleEquipmentResponseDto
    {
        public List<string> RecoveredGemIds { get; set; } = new List<string>();
        public List<InventoryStackDto> SalvagedMaterials { get; set; } = new List<InventoryStackDto>();
        public long GoldRecovered { get; set; }
        public PlayerProfileDto Profile { get; set; } = new PlayerProfileDto();
    }

    public class BuyProtectionCharmRequest
    {
        public int Quantity { get; set; } = 1;
    }

    public class MonsterDropRequest
    {
        public bool IsBoss { get; set; }
        public bool IsNightmare { get; set; }
    }

    public class MonsterDropResponseDto
    {
        public string DroppedRuneId { get; set; } = string.Empty;
        public EquipmentInstanceDto DroppedWeapon { get; set; }
        public PlayerProfileDto Profile { get; set; } = new PlayerProfileDto();
    }
}

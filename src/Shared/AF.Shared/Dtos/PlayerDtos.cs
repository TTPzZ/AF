using System;
using System.Collections.Generic;
using AF.Shared.Enums;

namespace AF.Shared.Dtos
{
    public class ApiErrorDto
    {
        public string Code { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }

    public class AuthRegisterRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
    }

    public class AuthLoginRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class AuthResponseDto
    {
        public string Token { get; set; } = string.Empty;
        public DateTime ExpiresAtUtc { get; set; }
        public PlayerProfileDto Player { get; set; } = new PlayerProfileDto();
    }

    public class ProfessionProgressDto
    {
        public ProfessionType Profession { get; set; }
        public int Xp { get; set; }
        public int Level { get; set; }
        public float ProgressToNextLevel { get; set; }
    }

    public class InventoryStackDto
    {
        public string ItemId { get; set; } = string.Empty;
        public int Quantity { get; set; }
    }

    public class EquipmentInstanceDto
    {
        public Guid Id { get; set; }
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
        public List<string> SocketedGemIds { get; set; } = new List<string>();
        public bool IsMonsterDrop { get; set; }
    }

    public class ActiveBuffDto
    {
        public string SourceItemId { get; set; } = string.Empty;
        public int MaxHpBonus { get; set; }
        public int MaxStaminaBonus { get; set; }
        public float AttackDamageMultiplier { get; set; } = 1.0f;
        public float StaminaRegenMultiplier { get; set; } = 1.0f;
        public float ParryWindowBonusSeconds { get; set; }
        public float ChargedDamageMultiplier { get; set; } = 1.0f;
        public CookingQuality Quality { get; set; } = CookingQuality.Normal;
        public DateTime ExpiresAtUtc { get; set; }
    }

    public class PlayerProfileDto
    {
        public Guid Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public long Gold { get; set; }
        public string EquippedSkinId { get; set; } = "skin_classic_farmer";
        public List<string> UnlockedSkinIds { get; set; } = new List<string> { "skin_classic_farmer" };
        public ActiveBuffDto ActiveBuff { get; set; }
        public ActiveElixirBuffDto ActiveElixir { get; set; }
        public List<ProfessionProgressDto> Professions { get; set; } = new List<ProfessionProgressDto>();
        public List<InventoryStackDto> Inventory { get; set; } = new List<InventoryStackDto>();
        public List<EquipmentInstanceDto> Equipment { get; set; } = new List<EquipmentInstanceDto>();
        public FishingProgressDto FishingProgress { get; set; } = new FishingProgressDto();
        public MiningBlacksmithProgressDto MiningBlacksmithProgress { get; set; } = new MiningBlacksmithProgressDto();
        public CookingAlchemyProgressDto CookingAlchemyProgress { get; set; } = new CookingAlchemyProgressDto();
    }

    public class GatherRequest
    {
        public string ItemId { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public ProfessionType Profession { get; set; }
    }

    public class CookRequest
    {
        public string RecipeId { get; set; } = string.Empty;
    }

    public class CookResponseDto
    {
        public ActiveBuffDto ActiveBuff { get; set; }
        public List<ProfessionProgressDto> Professions { get; set; } = new List<ProfessionProgressDto>();
        public List<InventoryStackDto> Inventory { get; set; } = new List<InventoryStackDto>();
    }

    public class DeathPenaltyRequest
    {
        public int DroppedItemStacksCount { get; set; }
    }

    public class DeathPenaltyResponseDto
    {
        public PlayerProfileDto Profile { get; set; } = new PlayerProfileDto();
        public int DurabilityLossApplied { get; set; }
        public bool BuffCleared { get; set; }
    }

    public class ForgeRequest
    {
        public string RecipeId { get; set; } = string.Empty;
    }

    public class EquipRequest
    {
        public EquippedSlotKind? TargetSlot { get; set; }
    }

    public class DevTestKitRequest
    {
        public DevTestKitType Kit { get; set; }
    }

    public class ForgeResponseDto
    {
        public EquipmentInstanceDto CraftedEquipment { get; set; } = new EquipmentInstanceDto();
        public PlayerProfileDto Profile { get; set; } = new PlayerProfileDto();
    }

    public class FishCatchRequest
    {
        public float TimingAccuracy { get; set; }
    }

    public class FishCatchResponseDto
    {
        public string CaughtItemId { get; set; } = string.Empty;
        public int Quantity { get; set; } = 1;
        public int XpGained { get; set; }
        public bool IsPerfectTiming { get; set; }
        public bool IsRareCatch { get; set; }
        public PlayerProfileDto Profile { get; set; } = new PlayerProfileDto();
    }

    public class OnlinePlayerDto
    {
        public Guid PlayerId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public bool IsOnline { get; set; }
        public Guid? ActiveLobbyId { get; set; }
        public string ActiveLobbyName { get; set; } = string.Empty;
        public DateTime LastSeenUtc { get; set; }
    }
}

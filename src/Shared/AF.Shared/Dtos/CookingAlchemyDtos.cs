using System;
using System.Collections.Generic;
using AF.Shared.Enums;

namespace AF.Shared.Dtos
{
    public class ActiveElixirBuffDto
    {
        public string SourceItemId { get; set; } = string.Empty;
        public ElixirEffectKind EffectKind { get; set; } = ElixirEffectKind.None;
        public CookingQuality Quality { get; set; } = CookingQuality.Normal;
        public float PrimaryValue { get; set; }
        public float SecondaryValue { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
    }

    public class RecipeCraftCountDto
    {
        public string RecipeId { get; set; } = string.Empty;
        public int CraftCount { get; set; }
    }

    public class ConsumableQualityReserveDto
    {
        public string ItemId { get; set; } = string.Empty;
        public CookingQuality Quality { get; set; } = CookingQuality.Delicious;
        public int Quantity { get; set; }
    }

    public class CookingAlchemyProgressDto
    {
        public int Rank { get; set; } = 1;
        public int TotalCraftedCount { get; set; }
        public int MasterpieceCount { get; set; }
        public int FlaskTier { get; set; } = 1;
        public List<RecipeCraftCountDto> RecipeCraftCounts { get; set; } = new List<RecipeCraftCountDto>();
        public List<string> DiscoveredRecipeIds { get; set; } = new List<string>();
        public List<int> ClaimedAlmanacMilestones { get; set; } = new List<int>();
        public List<ConsumableQualityReserveDto> QualityReserve { get; set; } = new List<ConsumableQualityReserveDto>();
    }

    public class CookCraftV2Request
    {
        public string RecipeId { get; set; } = string.Empty;
        public float TimingAccuracy { get; set; }
        public bool UseQuickCraft { get; set; }
        public bool ConsumeImmediately { get; set; } = true;
    }

    public class CookCraftV2ResponseDto
    {
        public string RecipeId { get; set; } = string.Empty;
        public string OutputItemId { get; set; } = string.Empty;
        public int OutputQuantity { get; set; } = 1;
        public CookingQuality Quality { get; set; } = CookingQuality.Normal;
        public bool UsedQuickCraft { get; set; }
        public int XpGained { get; set; }
        public bool IsNewAlmanacDiscovery { get; set; }
        public ActiveBuffDto ActiveBuff { get; set; }
        public ActiveElixirBuffDto ActiveElixir { get; set; }
        public PlayerProfileDto Profile { get; set; } = new PlayerProfileDto();
    }

    public class ConsumeConsumableRequest
    {
        public string ItemId { get; set; } = string.Empty;
        public CookingQuality? PreferredQuality { get; set; }
    }

    public class ConsumeConsumableResponseDto
    {
        public string ConsumedItemId { get; set; } = string.Empty;
        public CookingQuality Quality { get; set; } = CookingQuality.Normal;
        public ActiveBuffDto ActiveBuff { get; set; }
        public ActiveElixirBuffDto ActiveElixir { get; set; }
        public PlayerProfileDto Profile { get; set; } = new PlayerProfileDto();
    }

    public class UpgradeFlaskResponseDto
    {
        public int NewFlaskTier { get; set; } = 1;
        public int MaxCharges { get; set; } = 3;
        public int HealAmount { get; set; } = 35;
        public int StaminaRestore { get; set; }
        public PlayerProfileDto Profile { get; set; } = new PlayerProfileDto();
    }

    public class CookingRankUpResponseDto
    {
        public int NewRank { get; set; } = 1;
        public long GoldReward { get; set; }
        public PlayerProfileDto Profile { get; set; } = new PlayerProfileDto();
    }

    public class ClaimCulinaryAlmanacRequest
    {
        public int Milestone { get; set; }
    }

    public class ClaimCulinaryAlmanacResponseDto
    {
        public int Milestone { get; set; }
        public long GoldReward { get; set; }
        public string BonusItemId { get; set; } = string.Empty;
        public int BonusItemQuantity { get; set; }
        public bool DurationPassiveUnlocked { get; set; }
        public PlayerProfileDto Profile { get; set; } = new PlayerProfileDto();
    }
}

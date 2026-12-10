using System;
using System.Collections.Generic;
using AF.Shared.Enums;

namespace AF.Shared.Dtos
{
    public class CaughtFishInstanceDto
    {
        public Guid Id { get; set; }
        public string SpeciesId { get; set; } = string.Empty;
        public float LengthCm { get; set; }
        public float WeightKg { get; set; }
        public FishMutationFlags Mutations { get; set; } = FishMutationFlags.None;
        public bool IsRecordSize { get; set; }
        public bool IsInAquarium { get; set; }
        public long SellPrice { get; set; }
        public DateTime CaughtAtUtc { get; set; }
    }

    public class FishAlmanacEntryDto
    {
        public string SpeciesId { get; set; } = string.Empty;
        public int CaughtCount { get; set; }
        public float BestLengthCm { get; set; }
        public float BestWeightKg { get; set; }
        public FishMutationFlags DiscoveredMutations { get; set; } = FishMutationFlags.None;
    }

    public class FishingProgressDto
    {
        public int FishingRank { get; set; } = 1;
        public List<FishingRodTier> OwnedRodTiers { get; set; } = new List<FishingRodTier> { FishingRodTier.Bamboo };
        public FishingRodTier EquippedRodTier { get; set; } = FishingRodTier.Bamboo;
        public string EquippedBaitId { get; set; } = string.Empty;
        public int TotalFishCaught { get; set; }
        public int TotalTreasuresOpened { get; set; }
        public long TotalFishingGoldEarned { get; set; }
        public int RecordCatchCount { get; set; }
        public List<FishAlmanacEntryDto> Almanac { get; set; } = new List<FishAlmanacEntryDto>();
        public List<CaughtFishInstanceDto> CaughtFish { get; set; } = new List<CaughtFishInstanceDto>();
        public List<int> ClaimedAlmanacMilestones { get; set; } = new List<int>();
        public int AquariumLastCollectedFarmDay { get; set; }
        public long AquariumPendingGold { get; set; }
    }

    public class FishingCatchV2Request
    {
        public FishingCastZone CastZone { get; set; } = FishingCastZone.Shallow;
        public HomesteadWeather Weather { get; set; } = HomesteadWeather.Sunny;
        public bool IsNight { get; set; }
        public float CastPower { get; set; } = 0.5f;
        public float BiteReflexAccuracy { get; set; } = 0.5f;
        public float ReelQuality { get; set; } = 0.7f;
        public bool TreasureClaimed { get; set; }
        public int CatchStreak { get; set; }
    }

    public class FishingCatchV2ResponseDto
    {
        public string SpeciesId { get; set; } = string.Empty;
        public FishRarity Rarity { get; set; } = FishRarity.Common;
        public float LengthCm { get; set; }
        public float WeightKg { get; set; }
        public FishMutationFlags Mutations { get; set; } = FishMutationFlags.None;
        public bool IsNewSpecies { get; set; }
        public bool IsNewRecord { get; set; }
        public long RecordBonusGold { get; set; }
        public int XpGained { get; set; }
        public CaughtFishInstanceDto TrophyFish { get; set; }
        public string TreasureRewardItemId { get; set; } = string.Empty;
        public int TreasureRewardQuantity { get; set; }
        public long TreasureRewardGold { get; set; }
        public string MessageKey { get; set; } = string.Empty;
        public PlayerProfileDto Profile { get; set; } = new PlayerProfileDto();
    }

    public class FishingRodActionRequest
    {
        public FishingRodTier TargetTier { get; set; } = FishingRodTier.Bamboo;
    }

    public class FishingBaitEquipRequest
    {
        public string BaitItemId { get; set; } = string.Empty;
    }

    public class FishingAlmanacClaimRequest
    {
        public int MilestoneIndex { get; set; }
    }

    public class FishingAquariumToggleRequest
    {
        public Guid? CaughtFishId { get; set; }
        public string InventorySpeciesId { get; set; } = string.Empty;
    }

    public class FishingSellFishRequest
    {
        public Guid CaughtFishId { get; set; }
    }

    public class FishingActionResponseDto
    {
        public long GoldDelta { get; set; }
        public string MessageKey { get; set; } = string.Empty;
        public PlayerProfileDto Profile { get; set; } = new PlayerProfileDto();
    }
}

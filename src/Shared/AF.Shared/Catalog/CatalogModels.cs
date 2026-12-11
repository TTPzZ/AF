using System.Collections.Generic;
using AF.Shared.Enums;

namespace AF.Shared.Catalog
{
    public class ItemDefinition
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public ItemCategory Category { get; set; }
        public EquipmentSlot Slot { get; set; } = EquipmentSlot.None;
        public WeaponArchetype WeaponArchetype { get; set; } = WeaponArchetype.LightSword;
        public int BaseAttack { get; set; }
        public int BaseDefense { get; set; }
        public int MaxDurability { get; set; }
        public int BuffMaxHpBonus { get; set; }
        public int BuffMaxStaminaBonus { get; set; }
        public float BuffAttackDamageMultiplier { get; set; } = 1.0f;
        public float BuffStaminaRegenMultiplier { get; set; } = 1.0f;
        public float BuffParryWindowBonusSeconds { get; set; }
        public float BuffChargedDamageMultiplier { get; set; } = 1.0f;
        public int BuffDurationSeconds { get; set; }
        public int SellPrice { get; set; }
        public int BuyPrice { get; set; }
        public CropQuality CropQuality { get; set; } = CropQuality.Normal;
        public string BaseCropItemId { get; set; } = string.Empty;
        public int RequiredFarmRank { get; set; } = 1;
        public bool IsLegendaryCrop { get; set; }
        public bool IsLegendaryEquipment { get; set; }
    }

    public class CropDefinition
    {
        public string SeedItemId { get; set; } = string.Empty;
        public string CropItemId { get; set; } = string.Empty;
        public int GrowthSeconds { get; set; }
        public int HarvestYield { get; set; }
        public int BonusSeedChance { get; set; }
        public int RequiredFarmRank { get; set; } = 1;
        public bool IsLegendaryCrop { get; set; }
        public bool IsLegendaryEquipment { get; set; }
    }

    public class RecipeIngredient
    {
        public string ItemId { get; set; } = string.Empty;
        public int Quantity { get; set; }
    }

    public class RecipeDefinition
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public ProfessionType Profession { get; set; }
        public int RequiredLevel { get; set; } = 1;
        public string OutputItemId { get; set; } = string.Empty;
        public int OutputQuantity { get; set; } = 1;
        public int XpReward { get; set; }
        public List<RecipeIngredient> Ingredients { get; set; } = new List<RecipeIngredient>();
    }

    public class StructureDefinition
    {
        public HomesteadStructureType Type { get; set; }
        public int FootprintWidth { get; set; } = 1;
        public int FootprintHeight { get; set; } = 1;
        public int GoldCost { get; set; }
        public List<RecipeIngredient> BuildCosts { get; set; } = new List<RecipeIngredient>();
    }

    public class CosmeticSkinDefinition
    {
        public string Id { get; set; } = string.Empty;
        public int BuyPrice { get; set; }
        public bool RequiresFarmEnding { get; set; }
        public string TorsoColorHex { get; set; } = "#3B6EA5";
        public string LimbColorHex { get; set; } = "#5A4231";
        public string AccentColorHex { get; set; } = "#D9A441";
        public string HatMeshName { get; set; } = "Mesh_Hat_Straw";
        public string HatColorHex { get; set; } = "#E5C168";
    }

    public class FishSpeciesDefinition
    {
        public string ItemId { get; set; } = string.Empty;
        public FishRarity Rarity { get; set; } = FishRarity.Common;
        public float MinLengthCm { get; set; } = 20f;
        public float MaxLengthCm { get; set; } = 60f;
        public float BaseWeightKg { get; set; } = 0.8f;
        public int BaseSellPrice { get; set; } = 30;
        public FishingRodTier RequiredRodTier { get; set; } = FishingRodTier.Bamboo;
        public FishWeatherWindow WeatherWindow { get; set; } = FishWeatherWindow.Any;
        public FishTimeWindow TimeWindow { get; set; } = FishTimeWindow.Any;
        public FishingCastZone PreferredZone { get; set; } = FishingCastZone.Shallow;
        public float AiSpeed { get; set; } = 0.55f;
        public float AiErraticness { get; set; } = 0.25f;
        public int BaseXp { get; set; } = 15;
    }

    public class FishingRodDefinition
    {
        public FishingRodTier Tier { get; set; } = FishingRodTier.Bamboo;
        public string Id { get; set; } = string.Empty;
        public int RequiredFishingRank { get; set; } = 1;
        public int GoldCost { get; set; }
        public List<RecipeIngredient> Ingredients { get; set; } = new List<RecipeIngredient>();
        public float GreenBarWidth { get; set; } = 0.24f;
        public float CatchFillSpeed { get; set; } = 0.26f;
        public float LineDecayMultiplier { get; set; } = 1.0f;
        public float RareBonus { get; set; }
        public float MutationBonus { get; set; }
        public float TreasureBonus { get; set; }
    }

    public class FishingBaitDefinition
    {
        public string ItemId { get; set; } = string.Empty;
        public int RequiredFishingRank { get; set; } = 1;
        public int BuyPrice { get; set; }
        public float BiteTimeMultiplier { get; set; } = 1.0f;
        public float RareBonus { get; set; }
        public float SizeBonus { get; set; }
        public float MutationBonus { get; set; }
        public float TreasureBonus { get; set; }
        public float EpicLegendaryBonus { get; set; }
    }

    public class PickaxeDefinition
    {
        public PickaxeTier Tier { get; set; } = PickaxeTier.Wood;
        public string Id { get; set; } = string.Empty;
        public int RequiredMiningRank { get; set; } = 1;
        public int GoldCost { get; set; }
        public List<RecipeIngredient> Ingredients { get; set; } = new List<RecipeIngredient>();
        public int MineDamage { get; set; } = 1;
        public float RareBonus { get; set; }
        public float GeodeBonus { get; set; }
    }

    public class GemDefinition
    {
        public string ItemId { get; set; } = string.Empty;
        public GemStatKind StatKind { get; set; }
        public float PrimaryValue { get; set; }
        public float SecondaryValue { get; set; }
        public int SellPrice { get; set; } = 120;
        public string ColorHex { get; set; } = "#FFFFFF";
    }

    public class RuneDefinition
    {
        public string ItemId { get; set; } = string.Empty;
        public RuneEffectKind EffectKind { get; set; }
        public float Value { get; set; }
        public float SecondaryValue { get; set; }
        public int SellPrice { get; set; } = 180;
        public string ColorHex { get; set; } = "#FFAA33";
    }

    public class MineralAlmanacDefinition
    {
        public string ItemId { get; set; } = string.Empty;
        public PickaxeTier MinPickaxeTier { get; set; } = PickaxeTier.Wood;
        public bool IsGeodeDrop { get; set; }
        public FishRarity Rarity { get; set; } = FishRarity.Common;
        public int BaseSellPrice { get; set; } = 20;
    }

    public class ElixirDefinition
    {
        public string ItemId { get; set; } = string.Empty;
        public ElixirEffectKind EffectKind { get; set; } = ElixirEffectKind.None;
        public float PrimaryValue { get; set; }
        public float SecondaryValue { get; set; }
        public int DurationSeconds { get; set; } = 600;
        public int RequiredCookingRank { get; set; } = 1;
        public int SellPrice { get; set; } = 180;
        public string ColorHex { get; set; } = "#4FC3F7";
    }

    public class FlaskUpgradeDefinition
    {
        public int Tier { get; set; } = 1;
        public int MaxCharges { get; set; } = 3;
        public int HealAmount { get; set; } = 35;
        public int StaminaRestore { get; set; }
        public int RequiredCookingRank { get; set; } = 1;
        public int GoldCost { get; set; }
        public List<RecipeIngredient> Ingredients { get; set; } = new List<RecipeIngredient>();
    }

    public class CulinaryAlmanacEntry
    {
        public string RecipeId { get; set; } = string.Empty;
        public string OutputItemId { get; set; } = string.Empty;
        public bool IsElixir { get; set; }
        public int RequiredCookingRank { get; set; } = 1;
        public FishRarity Rarity { get; set; } = FishRarity.Common;
    }
}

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
        public int BuffDurationSeconds { get; set; }
    }

    public class CropDefinition
    {
        public string SeedItemId { get; set; } = string.Empty;
        public string CropItemId { get; set; } = string.Empty;
        public int GrowthSeconds { get; set; }
        public int HarvestYield { get; set; }
        public int BonusSeedChance { get; set; }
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
        public List<RecipeIngredient> BuildCosts { get; set; } = new List<RecipeIngredient>();
    }
}

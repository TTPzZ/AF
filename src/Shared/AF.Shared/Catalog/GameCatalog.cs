using System.Collections.Generic;
using AF.Shared.Enums;

namespace AF.Shared.Catalog
{
    public static class GameCatalog
    {
        private static readonly Dictionary<string, ItemDefinition> _items = new Dictionary<string, ItemDefinition>();
        private static readonly Dictionary<string, CropDefinition> _crops = new Dictionary<string, CropDefinition>();
        private static readonly Dictionary<string, CropDefinition> _cropsByCropItem = new Dictionary<string, CropDefinition>();
        private static readonly Dictionary<string, RecipeDefinition> _recipes = new Dictionary<string, RecipeDefinition>();
        private static readonly Dictionary<HomesteadStructureType, StructureDefinition> _structures = new Dictionary<HomesteadStructureType, StructureDefinition>();

        public static IReadOnlyDictionary<string, ItemDefinition> Items => _items;
        public static IReadOnlyDictionary<string, CropDefinition> Crops => _crops;
        public static IReadOnlyDictionary<string, RecipeDefinition> Recipes => _recipes;
        public static IReadOnlyDictionary<HomesteadStructureType, StructureDefinition> Structures => _structures;

        static GameCatalog()
        {
            RegisterItems();
            RegisterCrops();
            RegisterRecipes();
            RegisterStructures();
        }

        public static bool TryGetCropBySeedOrCropId(string id, out CropDefinition crop)
        {
            if (string.IsNullOrEmpty(id))
            {
                crop = null;
                return false;
            }

            if (_crops.TryGetValue(id, out crop))
            {
                return true;
            }

            return _cropsByCropItem.TryGetValue(id, out crop);
        }

        private static void RegisterItems()
        {
            AddItem(new ItemDefinition { Id = "seed_wheat", Name = "Wheat Seed", Category = ItemCategory.Seed });
            AddItem(new ItemDefinition { Id = "seed_herb", Name = "Herb Seed", Category = ItemCategory.Seed });
            AddItem(new ItemDefinition { Id = "seed_fiber", Name = "Fiber Seed", Category = ItemCategory.Seed });

            AddItem(new ItemDefinition { Id = "crop_wheat", Name = "Golden Wheat", Category = ItemCategory.Crop });
            AddItem(new ItemDefinition { Id = "crop_herb", Name = "Moon Herb", Category = ItemCategory.Crop });
            AddItem(new ItemDefinition { Id = "crop_fiber", Name = "Tough Fiber", Category = ItemCategory.Crop });

            AddItem(new ItemDefinition { Id = "fish_river", Name = "River Trout", Category = ItemCategory.Fish });
            AddItem(new ItemDefinition { Id = "fish_abyssal", Name = "Abyssal Eel", Category = ItemCategory.Fish });
            AddItem(new ItemDefinition { Id = "fish_golden_koi", Name = "Golden Koi", Category = ItemCategory.Fish });

            AddItem(new ItemDefinition { Id = "ore_iron", Name = "Iron Ore", Category = ItemCategory.Ore });
            AddItem(new ItemDefinition { Id = "ore_coal", Name = "Coal", Category = ItemCategory.Ore });
            AddItem(new ItemDefinition { Id = "ore_gold", Name = "Gold Ore", Category = ItemCategory.Ore });
            AddItem(new ItemDefinition { Id = "ore_mythril", Name = "Mythril Ore", Category = ItemCategory.Ore });

            AddItem(new ItemDefinition { Id = "mat_wood", Name = "Pine Wood", Category = ItemCategory.Material });
            AddItem(new ItemDefinition { Id = "mat_stone", Name = "Rough Stone", Category = ItemCategory.Material });

            AddItem(new ItemDefinition { Id = "drop_beast_fang", Name = "Beast Fang", Category = ItemCategory.BossDrop });
            AddItem(new ItemDefinition { Id = "drop_boss_core", Name = "Sentinel Core", Category = ItemCategory.BossDrop });

            AddItem(new ItemDefinition
            {
                Id = "food_hearty_stew",
                Name = "Hearty Stew",
                Category = ItemCategory.Consumable,
                BuffMaxHpBonus = 30,
                BuffMaxStaminaBonus = 15,
                BuffAttackDamageMultiplier = 1.0f,
                BuffStaminaRegenMultiplier = 1.0f,
                BuffDurationSeconds = 300
            });

            AddItem(new ItemDefinition
            {
                Id = "food_iron_tonic",
                Name = "Iron Tonic",
                Category = ItemCategory.Consumable,
                BuffMaxHpBonus = 0,
                BuffMaxStaminaBonus = 0,
                BuffAttackDamageMultiplier = 1.20f,
                BuffStaminaRegenMultiplier = 1.25f,
                BuffDurationSeconds = 300
            });

            AddItem(new ItemDefinition
            {
                Id = "food_golden_feast",
                Name = "Golden Feast",
                Category = ItemCategory.Consumable,
                BuffMaxHpBonus = 50,
                BuffMaxStaminaBonus = 25,
                BuffAttackDamageMultiplier = 1.30f,
                BuffStaminaRegenMultiplier = 1.30f,
                BuffDurationSeconds = 360
            });

            AddItem(new ItemDefinition
            {
                Id = "equip_iron_blade",
                Name = "Iron Blade",
                Category = ItemCategory.Equipment,
                Slot = EquipmentSlot.Weapon,
                WeaponArchetype = WeaponArchetype.LightSword,
                BaseAttack = 25,
                BaseDefense = 0,
                MaxDurability = 100
            });

            AddItem(new ItemDefinition
            {
                Id = "equip_guardian_mail",
                Name = "Guardian Mail",
                Category = ItemCategory.Equipment,
                Slot = EquipmentSlot.Armor,
                BaseAttack = 0,
                BaseDefense = 15,
                MaxDurability = 100
            });

            AddItem(new ItemDefinition
            {
                Id = "equip_sentinel_greatsword",
                Name = "Sentinel Greatsword",
                Category = ItemCategory.Equipment,
                Slot = EquipmentSlot.Weapon,
                WeaponArchetype = WeaponArchetype.HeavyGreatsword,
                BaseAttack = 45,
                BaseDefense = 0,
                MaxDurability = 120
            });

            AddItem(new ItemDefinition
            {
                Id = "equip_golden_blade",
                Name = "Golden Blade",
                Category = ItemCategory.Equipment,
                Slot = EquipmentSlot.Weapon,
                WeaponArchetype = WeaponArchetype.LightSword,
                BaseAttack = 38,
                BaseDefense = 0,
                MaxDurability = 115
            });

            AddItem(new ItemDefinition
            {
                Id = "equip_mythril_aegis",
                Name = "Mythril Aegis",
                Category = ItemCategory.Equipment,
                Slot = EquipmentSlot.Armor,
                BaseAttack = 0,
                BaseDefense = 30,
                MaxDurability = 140
            });

            AddItem(new ItemDefinition
            {
                Id = "equip_hunter_bow",
                Name = "Hunter's Bow",
                Category = ItemCategory.Equipment,
                Slot = EquipmentSlot.Weapon,
                WeaponArchetype = WeaponArchetype.RangedBowStaff,
                BaseAttack = 22,
                BaseDefense = 0,
                MaxDurability = 100
            });

            AddItem(new ItemDefinition
            {
                Id = "equip_arcane_staff",
                Name = "Arcane Staff",
                Category = ItemCategory.Equipment,
                Slot = EquipmentSlot.Weapon,
                WeaponArchetype = WeaponArchetype.RangedBowStaff,
                BaseAttack = 40,
                BaseDefense = 0,
                MaxDurability = 125
            });
        }

        private static void RegisterCrops()
        {
            AddCrop(new CropDefinition
            {
                SeedItemId = "seed_wheat",
                CropItemId = "crop_wheat",
                GrowthSeconds = 15,
                HarvestYield = 2,
                BonusSeedChance = 1
            });

            AddCrop(new CropDefinition
            {
                SeedItemId = "seed_herb",
                CropItemId = "crop_herb",
                GrowthSeconds = 20,
                HarvestYield = 2,
                BonusSeedChance = 1
            });

            AddCrop(new CropDefinition
            {
                SeedItemId = "seed_fiber",
                CropItemId = "crop_fiber",
                GrowthSeconds = 15,
                HarvestYield = 2,
                BonusSeedChance = 1
            });
        }

        private static void RegisterRecipes()
        {
            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_hearty_stew",
                Name = "Hearty Stew",
                Profession = ProfessionType.CookingAlchemy,
                OutputItemId = "food_hearty_stew",
                OutputQuantity = 1,
                XpReward = 25,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "crop_wheat", Quantity = 2 },
                    new RecipeIngredient { ItemId = "fish_river", Quantity = 1 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_iron_tonic",
                Name = "Iron Tonic",
                Profession = ProfessionType.CookingAlchemy,
                OutputItemId = "food_iron_tonic",
                OutputQuantity = 1,
                XpReward = 35,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "crop_herb", Quantity = 2 },
                    new RecipeIngredient { ItemId = "fish_abyssal", Quantity = 1 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_golden_feast",
                Name = "Golden Feast",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 3,
                OutputItemId = "food_golden_feast",
                OutputQuantity = 1,
                XpReward = 60,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "fish_golden_koi", Quantity = 1 },
                    new RecipeIngredient { ItemId = "crop_wheat", Quantity = 2 },
                    new RecipeIngredient { ItemId = "crop_herb", Quantity = 2 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_iron_blade",
                Name = "Iron Blade",
                Profession = ProfessionType.Blacksmithing,
                RequiredLevel = 1,
                OutputItemId = "equip_iron_blade",
                OutputQuantity = 1,
                XpReward = 40,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "ore_iron", Quantity = 3 },
                    new RecipeIngredient { ItemId = "ore_coal", Quantity = 2 },
                    new RecipeIngredient { ItemId = "crop_fiber", Quantity = 1 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_guardian_mail",
                Name = "Guardian Mail",
                Profession = ProfessionType.Blacksmithing,
                RequiredLevel = 1,
                OutputItemId = "equip_guardian_mail",
                OutputQuantity = 1,
                XpReward = 50,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "ore_iron", Quantity = 4 },
                    new RecipeIngredient { ItemId = "crop_fiber", Quantity = 2 },
                    new RecipeIngredient { ItemId = "drop_beast_fang", Quantity = 1 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_sentinel_greatsword",
                Name = "Sentinel Greatsword",
                Profession = ProfessionType.Blacksmithing,
                RequiredLevel = 2,
                OutputItemId = "equip_sentinel_greatsword",
                OutputQuantity = 1,
                XpReward = 80,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "ore_mythril", Quantity = 2 },
                    new RecipeIngredient { ItemId = "ore_iron", Quantity = 3 },
                    new RecipeIngredient { ItemId = "drop_boss_core", Quantity = 1 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_golden_blade",
                Name = "Golden Blade",
                Profession = ProfessionType.Blacksmithing,
                RequiredLevel = 3,
                OutputItemId = "equip_golden_blade",
                OutputQuantity = 1,
                XpReward = 95,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "ore_gold", Quantity = 3 },
                    new RecipeIngredient { ItemId = "ore_iron", Quantity = 2 },
                    new RecipeIngredient { ItemId = "crop_fiber", Quantity = 2 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_mythril_aegis",
                Name = "Mythril Aegis",
                Profession = ProfessionType.Blacksmithing,
                RequiredLevel = 5,
                OutputItemId = "equip_mythril_aegis",
                OutputQuantity = 1,
                XpReward = 130,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "ore_mythril", Quantity = 3 },
                    new RecipeIngredient { ItemId = "ore_gold", Quantity = 2 },
                    new RecipeIngredient { ItemId = "drop_boss_core", Quantity = 1 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_hunter_bow",
                Name = "Hunter's Bow",
                Profession = ProfessionType.Blacksmithing,
                RequiredLevel = 1,
                OutputItemId = "equip_hunter_bow",
                OutputQuantity = 1,
                XpReward = 40,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "mat_wood", Quantity = 3 },
                    new RecipeIngredient { ItemId = "crop_fiber", Quantity = 2 },
                    new RecipeIngredient { ItemId = "ore_iron", Quantity = 1 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_arcane_staff",
                Name = "Arcane Staff",
                Profession = ProfessionType.Blacksmithing,
                RequiredLevel = 4,
                OutputItemId = "equip_arcane_staff",
                OutputQuantity = 1,
                XpReward = 110,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "ore_gold", Quantity = 2 },
                    new RecipeIngredient { ItemId = "ore_mythril", Quantity = 2 },
                    new RecipeIngredient { ItemId = "drop_boss_core", Quantity = 1 }
                }
            });
        }

        private static void RegisterStructures()
        {
            AddStructure(new StructureDefinition
            {
                Type = HomesteadStructureType.FarmPlot,
                FootprintWidth = 1,
                FootprintHeight = 1,
                BuildCosts = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "mat_wood", Quantity = 2 },
                    new RecipeIngredient { ItemId = "mat_stone", Quantity = 1 }
                }
            });

            AddStructure(new StructureDefinition
            {
                Type = HomesteadStructureType.CookingStation,
                FootprintWidth = 1,
                FootprintHeight = 1,
                BuildCosts = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "mat_stone", Quantity = 3 },
                    new RecipeIngredient { ItemId = "ore_coal", Quantity = 1 }
                }
            });

            AddStructure(new StructureDefinition
            {
                Type = HomesteadStructureType.Forge,
                FootprintWidth = 1,
                FootprintHeight = 1,
                BuildCosts = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "mat_stone", Quantity = 4 },
                    new RecipeIngredient { ItemId = "ore_iron", Quantity = 2 }
                }
            });

            AddStructure(new StructureDefinition
            {
                Type = HomesteadStructureType.Chest,
                FootprintWidth = 1,
                FootprintHeight = 1,
                BuildCosts = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "mat_wood", Quantity = 3 },
                    new RecipeIngredient { ItemId = "ore_iron", Quantity = 1 }
                }
            });

            AddStructure(new StructureDefinition
            {
                Type = HomesteadStructureType.Lantern,
                FootprintWidth = 1,
                FootprintHeight = 1,
                BuildCosts = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "mat_wood", Quantity = 1 },
                    new RecipeIngredient { ItemId = "ore_coal", Quantity = 1 }
                }
            });

            AddStructure(new StructureDefinition
            {
                Type = HomesteadStructureType.Fence,
                FootprintWidth = 1,
                FootprintHeight = 1,
                BuildCosts = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "mat_wood", Quantity = 1 }
                }
            });
        }

        private static void AddItem(ItemDefinition item) => _items[item.Id] = item;

        private static void AddCrop(CropDefinition crop)
        {
            _crops[crop.SeedItemId] = crop;
            _cropsByCropItem[crop.CropItemId] = crop;
        }

        private static void AddRecipe(RecipeDefinition recipe) => _recipes[recipe.Id] = recipe;

        private static void AddStructure(StructureDefinition structure) => _structures[structure.Type] = structure;
    }
}

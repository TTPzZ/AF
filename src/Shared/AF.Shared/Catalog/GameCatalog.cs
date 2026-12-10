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
        private static readonly Dictionary<string, CosmeticSkinDefinition> _skins = new Dictionary<string, CosmeticSkinDefinition>();

        public static IReadOnlyDictionary<string, ItemDefinition> Items => _items;
        public static IReadOnlyDictionary<string, CropDefinition> Crops => _crops;
        public static IReadOnlyDictionary<string, RecipeDefinition> Recipes => _recipes;
        public static IReadOnlyDictionary<HomesteadStructureType, StructureDefinition> Structures => _structures;
        public static IReadOnlyDictionary<string, CosmeticSkinDefinition> Skins => _skins;

        static GameCatalog()
        {
            RegisterItems();
            RegisterCrops();
            RegisterRecipes();
            RegisterStructures();
            RegisterSkins();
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

            if (_cropsByCropItem.TryGetValue(id, out crop))
            {
                return true;
            }

            if (_items.TryGetValue(id, out var def) && !string.IsNullOrEmpty(def.BaseCropItemId))
            {
                return _cropsByCropItem.TryGetValue(def.BaseCropItemId, out crop);
            }

            return false;
        }

        private static void RegisterItems()
        {
            AddItem(new ItemDefinition { Id = "seed_wheat", Name = "Wheat Seed", Category = ItemCategory.Seed, BuyPrice = 10, SellPrice = 5, RequiredFarmRank = 1 });
            AddItem(new ItemDefinition { Id = "seed_herb", Name = "Herb Seed", Category = ItemCategory.Seed, BuyPrice = 15, SellPrice = 7, RequiredFarmRank = 1 });
            AddItem(new ItemDefinition { Id = "seed_fiber", Name = "Fiber Seed", Category = ItemCategory.Seed, BuyPrice = 12, SellPrice = 6, RequiredFarmRank = 1 });
            AddItem(new ItemDefinition { Id = "seed_carrot", Name = "Carrot Seed", Category = ItemCategory.Seed, BuyPrice = 25, SellPrice = 12, RequiredFarmRank = 2 });
            AddItem(new ItemDefinition { Id = "seed_strawberry", Name = "Strawberry Seed", Category = ItemCategory.Seed, BuyPrice = 35, SellPrice = 17, RequiredFarmRank = 2 });
            AddItem(new ItemDefinition { Id = "seed_pumpkin", Name = "Pumpkin Seed", Category = ItemCategory.Seed, BuyPrice = 55, SellPrice = 27, RequiredFarmRank = 3 });
            AddItem(new ItemDefinition { Id = "seed_blueberry", Name = "Frost Blueberry Seed", Category = ItemCategory.Seed, BuyPrice = 65, SellPrice = 32, RequiredFarmRank = 3 });
            AddItem(new ItemDefinition { Id = "seed_sunflower", Name = "Sunflower Seed", Category = ItemCategory.Seed, BuyPrice = 80, SellPrice = 40, RequiredFarmRank = 4 });
            AddItem(new ItemDefinition { Id = "seed_jade_grape", Name = "Jade Grape Seed", Category = ItemCategory.Seed, BuyPrice = 110, SellPrice = 55, RequiredFarmRank = 4 });
            AddItem(new ItemDefinition { Id = "seed_crystal_lotus", Name = "Crystal Lotus Seed", Category = ItemCategory.Seed, BuyPrice = 180, SellPrice = 90, RequiredFarmRank = 5 });

            // Exclusive Legendary Seeds (Mystery Pouch only, BuyPrice = 0)
            AddItem(new ItemDefinition { Id = "seed_moon_orb", Name = "Moon Orb Seed", Category = ItemCategory.Seed, BuyPrice = 0, SellPrice = 120, RequiredFarmRank = 1, IsLegendaryCrop = true });
            AddItem(new ItemDefinition { Id = "seed_phoenix_blossom", Name = "Phoenix Blossom Seed", Category = ItemCategory.Seed, BuyPrice = 0, SellPrice = 150, RequiredFarmRank = 1, IsLegendaryCrop = true });
            AddItem(new ItemDefinition { Id = "seed_crystal_fruit", Name = "Ancient Crystal Fruit Seed", Category = ItemCategory.Seed, BuyPrice = 0, SellPrice = 180, RequiredFarmRank = 1, IsLegendaryCrop = true });

            AddItem(new ItemDefinition { Id = "item_mystery_seed_pouch", Name = "Legendary Mystery Seed Pouch", Category = ItemCategory.Material, BuyPrice = 0, SellPrice = 0, IsLegendaryCrop = true });

            AddCropWithQualities("crop_wheat", "Golden Wheat", 18);
            AddCropWithQualities("crop_herb", "Moon Herb", 24);
            AddCropWithQualities("crop_fiber", "Tough Fiber", 20);
            AddCropWithQualities("crop_carrot", "Silver Carrot", 36);
            AddCropWithQualities("crop_strawberry", "Sweet Strawberry", 42);
            AddCropWithQualities("crop_pumpkin", "Giant Pumpkin", 85);
            AddCropWithQualities("crop_blueberry", "Frost Blueberry", 78);
            AddCropWithQualities("crop_sunflower", "Golden Sunflower", 125);
            AddCropWithQualities("crop_jade_grape", "Jade Grape", 135);
            AddCropWithQualities("crop_crystal_lotus", "Crystal Lotus", 280);
            AddCropWithQualities("crop_moon_orb", "Moon Orb", 420);
            AddCropWithQualities("crop_phoenix_blossom", "Phoenix Blossom", 520);
            AddCropWithQualities("crop_crystal_fruit", "Ancient Crystal Fruit", 650);

            AddItem(new ItemDefinition { Id = "fert_speed", Name = "Speed-Gro Fertilizer", Category = ItemCategory.Fertilizer, BuyPrice = 25, SellPrice = 10 });
            AddItem(new ItemDefinition { Id = "fert_quality", Name = "Quality Fertilizer", Category = ItemCategory.Fertilizer, BuyPrice = 40, SellPrice = 15 });

            AddItem(new ItemDefinition { Id = "fish_river", Name = "River Trout", Category = ItemCategory.Fish, SellPrice = 30 });
            AddItem(new ItemDefinition { Id = "fish_abyssal", Name = "Abyssal Eel", Category = ItemCategory.Fish, SellPrice = 75 });
            AddItem(new ItemDefinition { Id = "fish_golden_koi", Name = "Golden Koi", Category = ItemCategory.Fish, SellPrice = 180 });

            AddItem(new ItemDefinition { Id = "ore_iron", Name = "Iron Ore", Category = ItemCategory.Ore, SellPrice = 18 });
            AddItem(new ItemDefinition { Id = "ore_coal", Name = "Coal", Category = ItemCategory.Ore, SellPrice = 12 });
            AddItem(new ItemDefinition { Id = "ore_gold", Name = "Gold Ore", Category = ItemCategory.Ore, SellPrice = 55 });
            AddItem(new ItemDefinition { Id = "ore_mythril", Name = "Mythril Ore", Category = ItemCategory.Ore, SellPrice = 95 });

            AddItem(new ItemDefinition { Id = "mat_wood", Name = "Pine Wood", Category = ItemCategory.Material, BuyPrice = 15, SellPrice = 6 });
            AddItem(new ItemDefinition { Id = "mat_stone", Name = "Rough Stone", Category = ItemCategory.Material, BuyPrice = 18, SellPrice = 8 });

            AddItem(new ItemDefinition { Id = "drop_beast_fang", Name = "Beast Fang", Category = ItemCategory.BossDrop });
            AddItem(new ItemDefinition { Id = "drop_boss_core", Name = "Sentinel Core", Category = ItemCategory.BossDrop });

            AddItem(new ItemDefinition
            {
                Id = "food_hearty_stew",
                Name = "Hearty Stew",
                Category = ItemCategory.Consumable,
                SellPrice = 95,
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
                SellPrice = 145,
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
                SellPrice = 320,
                BuffMaxHpBonus = 50,
                BuffMaxStaminaBonus = 25,
                BuffAttackDamageMultiplier = 1.30f,
                BuffStaminaRegenMultiplier = 1.30f,
                BuffDurationSeconds = 360
            });

            AddItem(new ItemDefinition
            {
                Id = "food_berry_jam",
                Name = "Sweet Berry Jam",
                Category = ItemCategory.Consumable,
                SellPrice = 180,
                BuffMaxHpBonus = 25,
                BuffMaxStaminaBonus = 20,
                BuffAttackDamageMultiplier = 1.0f,
                BuffStaminaRegenMultiplier = 1.10f,
                BuffDurationSeconds = 300
            });

            AddItem(new ItemDefinition
            {
                Id = "food_pumpkin_pie",
                Name = "Spiced Pumpkin Pie",
                Category = ItemCategory.Consumable,
                SellPrice = 260,
                BuffMaxHpBonus = 40,
                BuffMaxStaminaBonus = 25,
                BuffAttackDamageMultiplier = 1.15f,
                BuffStaminaRegenMultiplier = 1.15f,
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

            AddCrop(new CropDefinition
            {
                SeedItemId = "seed_carrot",
                CropItemId = "crop_carrot",
                GrowthSeconds = 28,
                HarvestYield = 2,
                BonusSeedChance = 1,
                RequiredFarmRank = 2
            });

            AddCrop(new CropDefinition
            {
                SeedItemId = "seed_strawberry",
                CropItemId = "crop_strawberry",
                GrowthSeconds = 35,
                HarvestYield = 3,
                BonusSeedChance = 1,
                RequiredFarmRank = 2
            });

            AddCrop(new CropDefinition
            {
                SeedItemId = "seed_pumpkin",
                CropItemId = "crop_pumpkin",
                GrowthSeconds = 50,
                HarvestYield = 2,
                BonusSeedChance = 1,
                RequiredFarmRank = 3
            });

            AddCrop(new CropDefinition
            {
                SeedItemId = "seed_blueberry",
                CropItemId = "crop_blueberry",
                GrowthSeconds = 42,
                HarvestYield = 3,
                BonusSeedChance = 1,
                RequiredFarmRank = 3
            });

            AddCrop(new CropDefinition
            {
                SeedItemId = "seed_sunflower",
                CropItemId = "crop_sunflower",
                GrowthSeconds = 65,
                HarvestYield = 2,
                BonusSeedChance = 1,
                RequiredFarmRank = 4
            });

            AddCrop(new CropDefinition
            {
                SeedItemId = "seed_jade_grape",
                CropItemId = "crop_jade_grape",
                GrowthSeconds = 60,
                HarvestYield = 3,
                BonusSeedChance = 1,
                RequiredFarmRank = 4
            });

            AddCrop(new CropDefinition
            {
                SeedItemId = "seed_crystal_lotus",
                CropItemId = "crop_crystal_lotus",
                GrowthSeconds = 75,
                HarvestYield = 2,
                BonusSeedChance = 1,
                RequiredFarmRank = 5
            });

            AddCrop(new CropDefinition
            {
                SeedItemId = "seed_moon_orb",
                CropItemId = "crop_moon_orb",
                GrowthSeconds = 60,
                HarvestYield = 2,
                BonusSeedChance = 1,
                RequiredFarmRank = 1,
                IsLegendaryCrop = true
            });

            AddCrop(new CropDefinition
            {
                SeedItemId = "seed_phoenix_blossom",
                CropItemId = "crop_phoenix_blossom",
                GrowthSeconds = 70,
                HarvestYield = 2,
                BonusSeedChance = 1,
                RequiredFarmRank = 1,
                IsLegendaryCrop = true
            });

            AddCrop(new CropDefinition
            {
                SeedItemId = "seed_crystal_fruit",
                CropItemId = "crop_crystal_fruit",
                GrowthSeconds = 80,
                HarvestYield = 2,
                BonusSeedChance = 1,
                RequiredFarmRank = 1,
                IsLegendaryCrop = true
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
                Id = "recipe_berry_jam",
                Name = "Sweet Berry Jam",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 1,
                OutputItemId = "food_berry_jam",
                OutputQuantity = 1,
                XpReward = 35,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "crop_strawberry", Quantity = 3 },
                    new RecipeIngredient { ItemId = "crop_wheat", Quantity = 1 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_pumpkin_pie",
                Name = "Spiced Pumpkin Pie",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 2,
                OutputItemId = "food_pumpkin_pie",
                OutputQuantity = 1,
                XpReward = 50,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "crop_pumpkin", Quantity = 2 },
                    new RecipeIngredient { ItemId = "crop_wheat", Quantity = 2 },
                    new RecipeIngredient { ItemId = "crop_herb", Quantity = 1 }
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

            AddStructure(new StructureDefinition
            {
                Type = HomesteadStructureType.Sprinkler,
                FootprintWidth = 1,
                FootprintHeight = 1,
                BuildCosts = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "ore_iron", Quantity = 2 },
                    new RecipeIngredient { ItemId = "mat_stone", Quantity = 2 }
                }
            });

            AddStructure(new StructureDefinition
            {
                Type = HomesteadStructureType.StonePath,
                FootprintWidth = 1,
                FootprintHeight = 1,
                BuildCosts = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "mat_stone", Quantity = 1 }
                }
            });

            AddStructure(new StructureDefinition
            {
                Type = HomesteadStructureType.FlowerBed,
                FootprintWidth = 1,
                FootprintHeight = 1,
                BuildCosts = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "mat_wood", Quantity = 1 },
                    new RecipeIngredient { ItemId = "crop_herb", Quantity = 1 }
                }
            });

            AddStructure(new StructureDefinition
            {
                Type = HomesteadStructureType.GardenArch,
                FootprintWidth = 1,
                FootprintHeight = 1,
                BuildCosts = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "mat_wood", Quantity = 4 },
                    new RecipeIngredient { ItemId = "crop_fiber", Quantity = 2 }
                }
            });

            AddStructure(new StructureDefinition
            {
                Type = HomesteadStructureType.Fountain,
                FootprintWidth = 1,
                FootprintHeight = 1,
                BuildCosts = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "mat_stone", Quantity = 6 },
                    new RecipeIngredient { ItemId = "ore_gold", Quantity = 1 }
                }
            });

            AddStructure(new StructureDefinition
            {
                Type = HomesteadStructureType.BedCottage,
                FootprintWidth = 1,
                FootprintHeight = 1,
                BuildCosts = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "mat_wood", Quantity = 6 },
                    new RecipeIngredient { ItemId = "mat_stone", Quantity = 4 },
                    new RecipeIngredient { ItemId = "crop_fiber", Quantity = 2 }
                }
            });

            AddStructure(new StructureDefinition
            {
                Type = HomesteadStructureType.GloryMonument,
                FootprintWidth = 1,
                FootprintHeight = 1,
                GoldCost = 1500,
                BuildCosts = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "mat_stone", Quantity = 10 },
                    new RecipeIngredient { ItemId = "ore_gold", Quantity = 3 },
                    new RecipeIngredient { ItemId = "crop_sunflower", Quantity = 3 }
                }
            });
        }

        private static void RegisterSkins()
        {
            AddSkin(new CosmeticSkinDefinition
            {
                Id = "skin_classic_farmer",
                BuyPrice = 0,
                RequiresFarmEnding = false,
                TorsoColorHex = "#3B6EA5",
                LimbColorHex = "#5A4231",
                AccentColorHex = "#D9A441",
                HatMeshName = "Mesh_Hat_Straw",
                HatColorHex = "#E5C168"
            });

            AddSkin(new CosmeticSkinDefinition
            {
                Id = "skin_spring_gardener",
                BuyPrice = 350,
                RequiresFarmEnding = false,
                TorsoColorHex = "#3E8E5A",
                LimbColorHex = "#4C3B2B",
                AccentColorHex = "#A3E063",
                HatMeshName = "Mesh_Hat_Leafy",
                HatColorHex = "#4EA854"
            });

            AddSkin(new CosmeticSkinDefinition
            {
                Id = "skin_royal_chef",
                BuyPrice = 650,
                RequiresFarmEnding = false,
                TorsoColorHex = "#E6E4DF",
                LimbColorHex = "#353B48",
                AccentColorHex = "#D95F43",
                HatMeshName = "Mesh_Hat_Chef",
                HatColorHex = "#F7F6F2"
            });

            AddSkin(new CosmeticSkinDefinition
            {
                Id = "skin_golden_knight",
                BuyPrice = 1200,
                RequiresFarmEnding = false,
                TorsoColorHex = "#C9932B",
                LimbColorHex = "#4B4F5A",
                AccentColorHex = "#FFE270",
                HatMeshName = "Mesh_Hat_CrownHelm",
                HatColorHex = "#E6B83A"
            });

            AddSkin(new CosmeticSkinDefinition
            {
                Id = "skin_master_homesteader",
                BuyPrice = 3500,
                RequiresFarmEnding = true,
                TorsoColorHex = "#6E3AA8",
                LimbColorHex = "#3D2B56",
                AccentColorHex = "#FFD54F",
                HatMeshName = "Mesh_Hat_MasterCrown",
                HatColorHex = "#FFD84D"
            });
        }

        private static void AddCropWithQualities(string baseId, string baseName, int baseSellPrice)
        {
            AddItem(new ItemDefinition
            {
                Id = baseId,
                Name = baseName,
                Category = ItemCategory.Crop,
                SellPrice = baseSellPrice,
                CropQuality = CropQuality.Normal,
                BaseCropItemId = baseId
            });

            AddItem(new ItemDefinition
            {
                Id = baseId + "_silver",
                Name = baseName + " (Silver)",
                Category = ItemCategory.Crop,
                SellPrice = (int)System.Math.Round(baseSellPrice * 1.5, System.MidpointRounding.AwayFromZero),
                CropQuality = CropQuality.Silver,
                BaseCropItemId = baseId
            });

            AddItem(new ItemDefinition
            {
                Id = baseId + "_gold",
                Name = baseName + " (Gold)",
                Category = ItemCategory.Crop,
                SellPrice = (int)System.Math.Round(baseSellPrice * 2.2, System.MidpointRounding.AwayFromZero),
                CropQuality = CropQuality.Gold,
                BaseCropItemId = baseId
            });
        }

        private static void AddSkin(CosmeticSkinDefinition skin) => _skins[skin.Id] = skin;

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

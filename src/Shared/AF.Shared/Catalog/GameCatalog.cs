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
        private static readonly Dictionary<string, FishSpeciesDefinition> _fishSpecies = new Dictionary<string, FishSpeciesDefinition>();
        private static readonly Dictionary<FishingRodTier, FishingRodDefinition> _fishingRods = new Dictionary<FishingRodTier, FishingRodDefinition>();
        private static readonly Dictionary<string, FishingBaitDefinition> _fishingBaits = new Dictionary<string, FishingBaitDefinition>();
        private static readonly Dictionary<PickaxeTier, PickaxeDefinition> _pickaxes = new Dictionary<PickaxeTier, PickaxeDefinition>();
        private static readonly Dictionary<string, GemDefinition> _gems = new Dictionary<string, GemDefinition>();
        private static readonly Dictionary<string, RuneDefinition> _runes = new Dictionary<string, RuneDefinition>();
        private static readonly Dictionary<string, MineralAlmanacDefinition> _minerals = new Dictionary<string, MineralAlmanacDefinition>();
        private static readonly Dictionary<string, ElixirDefinition> _elixirs = new Dictionary<string, ElixirDefinition>();
        private static readonly Dictionary<int, FlaskUpgradeDefinition> _flaskUpgrades = new Dictionary<int, FlaskUpgradeDefinition>();
        private static readonly List<CulinaryAlmanacEntry> _culinaryAlmanac = new List<CulinaryAlmanacEntry>();

        public static IReadOnlyDictionary<string, ItemDefinition> Items => _items;
        public static IReadOnlyDictionary<string, CropDefinition> Crops => _crops;
        public static IReadOnlyDictionary<string, RecipeDefinition> Recipes => _recipes;
        public static IReadOnlyDictionary<HomesteadStructureType, StructureDefinition> Structures => _structures;
        public static IReadOnlyDictionary<string, CosmeticSkinDefinition> Skins => _skins;
        public static IReadOnlyDictionary<string, FishSpeciesDefinition> FishSpecies => _fishSpecies;
        public static IReadOnlyDictionary<FishingRodTier, FishingRodDefinition> FishingRods => _fishingRods;
        public static IReadOnlyDictionary<string, FishingBaitDefinition> FishingBaits => _fishingBaits;
        public static IReadOnlyDictionary<PickaxeTier, PickaxeDefinition> Pickaxes => _pickaxes;
        public static IReadOnlyDictionary<string, GemDefinition> Gems => _gems;
        public static IReadOnlyDictionary<string, RuneDefinition> Runes => _runes;
        public static IReadOnlyDictionary<string, MineralAlmanacDefinition> Minerals => _minerals;
        public static IReadOnlyDictionary<string, ElixirDefinition> Elixirs => _elixirs;
        public static IReadOnlyDictionary<int, FlaskUpgradeDefinition> FlaskUpgrades => _flaskUpgrades;
        public static IReadOnlyList<CulinaryAlmanacEntry> CulinaryAlmanac => _culinaryAlmanac;

        static GameCatalog()
        {
            RegisterItems();
            RegisterCrops();
            RegisterRecipes();
            RegisterStructures();
            RegisterSkins();
            RegisterFishingCatalog();
            RegisterMiningAndBlacksmithCatalog();
            RegisterCookingAndAlchemyCatalog();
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
            AddItem(new ItemDefinition { Id = "fish_sun_perch", Name = "Sunburst Perch", Category = ItemCategory.Fish, SellPrice = 35 });
            AddItem(new ItemDefinition { Id = "fish_mud_catfish", Name = "Dusk Catfish", Category = ItemCategory.Fish, SellPrice = 40 });
            AddItem(new ItemDefinition { Id = "fish_silver_dace", Name = "Silver Dace", Category = ItemCategory.Fish, SellPrice = 32 });
            AddItem(new ItemDefinition { Id = "fish_rain_carp", Name = "Raindrop Carp", Category = ItemCategory.Fish, SellPrice = 80 });
            AddItem(new ItemDefinition { Id = "fish_jade_snapper", Name = "Jade Snapper", Category = ItemCategory.Fish, SellPrice = 95 });
            AddItem(new ItemDefinition { Id = "fish_lantern_fish", Name = "Abyssal Lanternfish", Category = ItemCategory.Fish, SellPrice = 100 });
            AddItem(new ItemDefinition { Id = "fish_storm_marlin", Name = "Storm Marlin", Category = ItemCategory.Fish, SellPrice = 220 });
            AddItem(new ItemDefinition { Id = "fish_moon_stingray", Name = "Moonlit Stingray", Category = ItemCategory.Fish, SellPrice = 250 });
            AddItem(new ItemDefinition { Id = "fish_crystal_arowana", Name = "Crystal Arowana", Category = ItemCategory.Fish, SellPrice = 420 });
            AddItem(new ItemDefinition { Id = "fish_phoenix_betta", Name = "Phoenix Betta", Category = ItemCategory.Fish, SellPrice = 480 });
            AddItem(new ItemDefinition { Id = "fish_leviathan_king", Name = "Abyssal Leviathan", Category = ItemCategory.Fish, SellPrice = 620 });

            AddItem(new ItemDefinition { Id = "bait_wheat_bran", Name = "Wheat Bran Bait", Category = ItemCategory.Bait, BuyPrice = 25, SellPrice = 8, RequiredFarmRank = 1 });
            AddItem(new ItemDefinition { Id = "bait_herb_worm", Name = "Herb Glowworm Bait", Category = ItemCategory.Bait, BuyPrice = 60, SellPrice = 20, RequiredFarmRank = 1 });
            AddItem(new ItemDefinition { Id = "bait_crystal_dust", Name = "Crystal Shimmer Bait", Category = ItemCategory.Bait, BuyPrice = 140, SellPrice = 45, RequiredFarmRank = 2 });
            AddItem(new ItemDefinition { Id = "bait_seagod_aura", Name = "Sea-God Aura Bait", Category = ItemCategory.Bait, BuyPrice = 300, SellPrice = 95, RequiredFarmRank = 4 });

            AddItem(new ItemDefinition { Id = "ore_iron", Name = "Iron Ore", Category = ItemCategory.Ore, SellPrice = 18 });
            AddItem(new ItemDefinition { Id = "ore_coal", Name = "Coal", Category = ItemCategory.Ore, SellPrice = 12 });
            AddItem(new ItemDefinition { Id = "ore_gold", Name = "Gold Ore", Category = ItemCategory.Ore, SellPrice = 55 });
            AddItem(new ItemDefinition { Id = "ore_mythril", Name = "Mythril Ore", Category = ItemCategory.Ore, SellPrice = 95 });
            AddItem(new ItemDefinition { Id = "ore_ancient_crystal", Name = "Ancient Crystal Ore", Category = ItemCategory.Ore, SellPrice = 140 });

            AddItem(new ItemDefinition { Id = "geode_rough", Name = "Rough Geode", Category = ItemCategory.Geode, SellPrice = 65 });
            AddItem(new ItemDefinition { Id = "geode_crystal", Name = "Crystal Geode", Category = ItemCategory.Geode, SellPrice = 180 });

            AddItem(new ItemDefinition { Id = "mat_wood", Name = "Pine Wood", Category = ItemCategory.Material, BuyPrice = 15, SellPrice = 6 });
            AddItem(new ItemDefinition { Id = "mat_stone", Name = "Rough Stone", Category = ItemCategory.Material, BuyPrice = 18, SellPrice = 8 });
            AddItem(new ItemDefinition { Id = "mat_legendary_blank", Name = "Legendary Ore Blank", Category = ItemCategory.Material, BuyPrice = 0, SellPrice = 300 });
            AddItem(new ItemDefinition { Id = "charm_forge_protection", Name = "Forge Protection Charm", Category = ItemCategory.ProtectionCharm, BuyPrice = 260, SellPrice = 100 });

            AddItem(new ItemDefinition { Id = "gem_ruby", Name = "Crimson Ruby", Category = ItemCategory.Gem, SellPrice = 160 });
            AddItem(new ItemDefinition { Id = "gem_sapphire", Name = "Azure Sapphire", Category = ItemCategory.Gem, SellPrice = 160 });
            AddItem(new ItemDefinition { Id = "gem_emerald", Name = "Verdant Emerald", Category = ItemCategory.Gem, SellPrice = 160 });
            AddItem(new ItemDefinition { Id = "gem_topaz", Name = "Sunlit Topaz", Category = ItemCategory.Gem, SellPrice = 175 });
            AddItem(new ItemDefinition { Id = "gem_obsidian", Name = "Shadow Obsidian", Category = ItemCategory.Gem, SellPrice = 190 });
            AddItem(new ItemDefinition { Id = "gem_aquamarine", Name = "Tide Aquamarine", Category = ItemCategory.Gem, SellPrice = 155 });
            AddItem(new ItemDefinition { Id = "gem_amber", Name = "Verdant Amber", Category = ItemCategory.Gem, SellPrice = 155 });
            AddItem(new ItemDefinition { Id = "gem_citrine", Name = "Deep Citrine", Category = ItemCategory.Gem, SellPrice = 155 });

            AddItem(new ItemDefinition { Id = "rune_lifesteal", Name = "Bloodthirst Rune", Category = ItemCategory.Rune, SellPrice = 220 });
            AddItem(new ItemDefinition { Id = "rune_crit_surge", Name = "Precision Surge Rune", Category = ItemCategory.Rune, SellPrice = 220 });
            AddItem(new ItemDefinition { Id = "rune_stamina_siphon", Name = "Wind Siphon Rune", Category = ItemCategory.Rune, SellPrice = 210 });
            AddItem(new ItemDefinition { Id = "rune_charged_mastery", Name = "Titan Charge Rune", Category = ItemCategory.Rune, SellPrice = 230 });
            AddItem(new ItemDefinition { Id = "rune_parry_execution", Name = "Riposte Edge Rune", Category = ItemCategory.Rune, SellPrice = 240 });
            AddItem(new ItemDefinition { Id = "rune_iron_bulwark", Name = "Iron Bulwark Rune", Category = ItemCategory.Rune, SellPrice = 220 });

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
                Id = "food_crystal_sashimi",
                Name = "Crystal Sashimi",
                Category = ItemCategory.Consumable,
                SellPrice = 220,
                BuffMaxHpBonus = 0,
                BuffMaxStaminaBonus = 25,
                BuffAttackDamageMultiplier = 1.0f,
                BuffStaminaRegenMultiplier = 1.45f,
                BuffDurationSeconds = 240
            });

            AddItem(new ItemDefinition
            {
                Id = "food_abyssal_parry_soup",
                Name = "Abyssal Reflex Broth",
                Category = ItemCategory.Consumable,
                SellPrice = 260,
                BuffMaxHpBonus = 30,
                BuffMaxStaminaBonus = 0,
                BuffAttackDamageMultiplier = 1.0f,
                BuffStaminaRegenMultiplier = 1.10f,
                BuffParryWindowBonusSeconds = 0.08f,
                BuffDurationSeconds = 240
            });

            AddItem(new ItemDefinition
            {
                Id = "food_golden_ginger_koi",
                Name = "Ginger Golden Koi",
                Category = ItemCategory.Consumable,
                SellPrice = 340,
                BuffMaxHpBonus = 20,
                BuffMaxStaminaBonus = 15,
                BuffAttackDamageMultiplier = 1.15f,
                BuffStaminaRegenMultiplier = 1.10f,
                BuffChargedDamageMultiplier = 1.35f,
                BuffDurationSeconds = 240
            });

            AddItem(new ItemDefinition
            {
                Id = "food_storm_marlin_steak",
                Name = "Storm Marlin Steak",
                Category = ItemCategory.Consumable,
                SellPrice = 420,
                BuffMaxHpBonus = 25,
                BuffMaxStaminaBonus = 20,
                BuffAttackDamageMultiplier = 1.25f,
                BuffStaminaRegenMultiplier = 1.30f,
                BuffChargedDamageMultiplier = 1.20f,
                BuffDurationSeconds = 300
            });

            AddItem(new ItemDefinition
            {
                Id = "food_seagod_hotpot",
                Name = "Sea-God Hotpot",
                Category = ItemCategory.Consumable,
                SellPrice = 650,
                BuffMaxHpBonus = 50,
                BuffMaxStaminaBonus = 35,
                BuffAttackDamageMultiplier = 1.28f,
                BuffStaminaRegenMultiplier = 1.40f,
                BuffParryWindowBonusSeconds = 0.09f,
                BuffChargedDamageMultiplier = 1.35f,
                BuffDurationSeconds = 360
            });

            // Milestone 9: 3 New Cross-Profession Dishes + 8 Alchemy Elixirs
            AddItem(new ItemDefinition
            {
                Id = "food_crystal_herb_risotto",
                Name = "Crystal Herb Risotto",
                Category = ItemCategory.Consumable,
                SellPrice = 380,
                BuffMaxHpBonus = 40,
                BuffMaxStaminaBonus = 20,
                BuffAttackDamageMultiplier = 1.12f,
                BuffStaminaRegenMultiplier = 1.15f,
                BuffDurationSeconds = 600
            });

            AddItem(new ItemDefinition
            {
                Id = "food_moonlit_koi_banquet",
                Name = "Moonlit Koi Banquet",
                Category = ItemCategory.Consumable,
                SellPrice = 580,
                BuffMaxHpBonus = 70,
                BuffMaxStaminaBonus = 35,
                BuffAttackDamageMultiplier = 1.20f,
                BuffStaminaRegenMultiplier = 1.22f,
                BuffParryWindowBonusSeconds = 0.06f,
                BuffDurationSeconds = 720
            });

            AddItem(new ItemDefinition
            {
                Id = "food_dragon_sovereign_feast",
                Name = "Dragon Sovereign Feast",
                Category = ItemCategory.Consumable,
                SellPrice = 980,
                BuffMaxHpBonus = 110,
                BuffMaxStaminaBonus = 50,
                BuffAttackDamageMultiplier = 1.30f,
                BuffStaminaRegenMultiplier = 1.30f,
                BuffParryWindowBonusSeconds = 0.08f,
                BuffChargedDamageMultiplier = 1.22f,
                BuffDurationSeconds = 900
            });

            AddItem(new ItemDefinition { Id = "elixir_crit_fury", Name = "Elixir of Crit Fury", Category = ItemCategory.Elixir, SellPrice = 180, BuffDurationSeconds = 600 });
            AddItem(new ItemDefinition { Id = "elixir_parry_focus", Name = "Elixir of Parry Focus", Category = ItemCategory.Elixir, SellPrice = 220, BuffDurationSeconds = 600 });
            AddItem(new ItemDefinition { Id = "elixir_vampiric", Name = "Vampiric Blood Elixir", Category = ItemCategory.Elixir, SellPrice = 320, BuffDurationSeconds = 600 });
            AddItem(new ItemDefinition { Id = "elixir_iron_skin", Name = "Iron Bastion Elixir", Category = ItemCategory.Elixir, SellPrice = 390, BuffDurationSeconds = 600 });
            AddItem(new ItemDefinition { Id = "elixir_farm_mutation", Name = "Verdant Mutation Elixir", Category = ItemCategory.Elixir, SellPrice = 175, BuffDurationSeconds = 600 });
            AddItem(new ItemDefinition { Id = "elixir_fishing_luck", Name = "Tidecaller Luck Elixir", Category = ItemCategory.Elixir, SellPrice = 230, BuffDurationSeconds = 600 });
            AddItem(new ItemDefinition { Id = "elixir_mining_fortune", Name = "Deepvein Fortune Elixir", Category = ItemCategory.Elixir, SellPrice = 290, BuffDurationSeconds = 600 });
            AddItem(new ItemDefinition { Id = "elixir_forge_blessing", Name = "Anvil Blessing Elixir", Category = ItemCategory.Elixir, SellPrice = 420, BuffDurationSeconds = 600 });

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

            AddItem(new ItemDefinition
            {
                Id = "equip_legend_sunblade",
                Name = "Solaris Dawnblade",
                Category = ItemCategory.Equipment,
                Slot = EquipmentSlot.Weapon,
                WeaponArchetype = WeaponArchetype.LightSword,
                BaseAttack = 62,
                BaseDefense = 8,
                MaxDurability = 180,
                IsLegendaryEquipment = true
            });

            AddItem(new ItemDefinition
            {
                Id = "equip_legend_leviathan_greatsword",
                Name = "Leviathan Abyssbreaker",
                Category = ItemCategory.Equipment,
                Slot = EquipmentSlot.Weapon,
                WeaponArchetype = WeaponArchetype.HeavyGreatsword,
                BaseAttack = 88,
                BaseDefense = 10,
                MaxDurability = 210,
                IsLegendaryEquipment = true
            });

            AddItem(new ItemDefinition
            {
                Id = "equip_legend_astral_staff",
                Name = "Astral Moonspire Staff",
                Category = ItemCategory.Equipment,
                Slot = EquipmentSlot.Weapon,
                WeaponArchetype = WeaponArchetype.RangedBowStaff,
                BaseAttack = 74,
                BaseDefense = 6,
                MaxDurability = 190,
                IsLegendaryEquipment = true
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
                Id = "recipe_crystal_sashimi",
                Name = "Crystal Sashimi",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 1,
                OutputItemId = "food_crystal_sashimi",
                OutputQuantity = 1,
                XpReward = 40,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "fish_jade_snapper", Quantity = 1 },
                    new RecipeIngredient { ItemId = "fish_rain_carp", Quantity = 1 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_abyssal_parry_soup",
                Name = "Abyssal Reflex Broth",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 1,
                OutputItemId = "food_abyssal_parry_soup",
                OutputQuantity = 1,
                XpReward = 55,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "fish_abyssal", Quantity = 1 },
                    new RecipeIngredient { ItemId = "fish_lantern_fish", Quantity = 1 },
                    new RecipeIngredient { ItemId = "crop_herb", Quantity = 2 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_golden_ginger_koi",
                Name = "Ginger Golden Koi",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 2,
                OutputItemId = "food_golden_ginger_koi",
                OutputQuantity = 1,
                XpReward = 70,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "fish_golden_koi", Quantity = 1 },
                    new RecipeIngredient { ItemId = "crop_pumpkin", Quantity = 1 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_storm_marlin_steak",
                Name = "Storm Marlin Steak",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 3,
                OutputItemId = "food_storm_marlin_steak",
                OutputQuantity = 1,
                XpReward = 85,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "fish_storm_marlin", Quantity = 1 },
                    new RecipeIngredient { ItemId = "crop_wheat", Quantity = 2 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_seagod_hotpot",
                Name = "Sea-God Hotpot",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 4,
                OutputItemId = "food_seagod_hotpot",
                OutputQuantity = 1,
                XpReward = 120,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "fish_moon_stingray", Quantity = 1 },
                    new RecipeIngredient { ItemId = "fish_golden_koi", Quantity = 1 },
                    new RecipeIngredient { ItemId = "crop_herb", Quantity = 2 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_bait_wheat_bran",
                Name = "Wheat Bran Bait",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 1,
                OutputItemId = "bait_wheat_bran",
                OutputQuantity = 5,
                XpReward = 15,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "crop_wheat", Quantity = 2 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_bait_herb_worm",
                Name = "Herb Glowworm Bait",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 1,
                OutputItemId = "bait_herb_worm",
                OutputQuantity = 5,
                XpReward = 25,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "crop_herb", Quantity = 2 },
                    new RecipeIngredient { ItemId = "crop_carrot", Quantity = 1 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_bait_crystal_dust",
                Name = "Crystal Shimmer Bait",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 2,
                OutputItemId = "bait_crystal_dust",
                OutputQuantity = 5,
                XpReward = 45,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "ore_gold", Quantity = 1 },
                    new RecipeIngredient { ItemId = "crop_blueberry", Quantity = 2 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_bait_seagod_aura",
                Name = "Sea-God Aura Bait",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 3,
                OutputItemId = "bait_seagod_aura",
                OutputQuantity = 5,
                XpReward = 75,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "ore_mythril", Quantity = 1 },
                    new RecipeIngredient { ItemId = "crop_crystal_lotus", Quantity = 1 }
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

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_charm_protection",
                Name = "Forge Protection Charm",
                Profession = ProfessionType.Blacksmithing,
                RequiredLevel = 1,
                OutputItemId = "charm_forge_protection",
                OutputQuantity = 1,
                XpReward = 45,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "ore_ancient_crystal", Quantity = 2 },
                    new RecipeIngredient { ItemId = "ore_gold", Quantity = 2 },
                    new RecipeIngredient { ItemId = "ore_coal", Quantity = 2 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_legend_sunblade",
                Name = "Solaris Dawnblade",
                Profession = ProfessionType.Blacksmithing,
                RequiredLevel = 4,
                OutputItemId = "equip_legend_sunblade",
                OutputQuantity = 1,
                XpReward = 220,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "mat_legendary_blank", Quantity = 1 },
                    new RecipeIngredient { ItemId = "ore_mythril", Quantity = 4 },
                    new RecipeIngredient { ItemId = "ore_ancient_crystal", Quantity = 3 },
                    new RecipeIngredient { ItemId = "crop_crystal_lotus", Quantity = 1 },
                    new RecipeIngredient { ItemId = "fish_golden_koi", Quantity = 1 },
                    new RecipeIngredient { ItemId = "drop_boss_core", Quantity = 1 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_legend_leviathan_greatsword",
                Name = "Leviathan Abyssbreaker",
                Profession = ProfessionType.Blacksmithing,
                RequiredLevel = 5,
                OutputItemId = "equip_legend_leviathan_greatsword",
                OutputQuantity = 1,
                XpReward = 280,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "mat_legendary_blank", Quantity = 1 },
                    new RecipeIngredient { ItemId = "ore_mythril", Quantity = 5 },
                    new RecipeIngredient { ItemId = "ore_ancient_crystal", Quantity = 4 },
                    new RecipeIngredient { ItemId = "fish_storm_marlin", Quantity = 1 },
                    new RecipeIngredient { ItemId = "crop_sunflower", Quantity = 2 },
                    new RecipeIngredient { ItemId = "drop_boss_core", Quantity = 2 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_legend_astral_staff",
                Name = "Astral Moonspire Staff",
                Profession = ProfessionType.Blacksmithing,
                RequiredLevel = 4,
                OutputItemId = "equip_legend_astral_staff",
                OutputQuantity = 1,
                XpReward = 240,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "mat_legendary_blank", Quantity = 1 },
                    new RecipeIngredient { ItemId = "ore_gold", Quantity = 4 },
                    new RecipeIngredient { ItemId = "ore_ancient_crystal", Quantity = 3 },
                    new RecipeIngredient { ItemId = "fish_moon_stingray", Quantity = 1 },
                    new RecipeIngredient { ItemId = "crop_jade_grape", Quantity = 2 },
                    new RecipeIngredient { ItemId = "drop_boss_core", Quantity = 1 }
                }
            });

            // Milestone 9: New Dishes & 8 Alchemy Elixirs
            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_crystal_herb_risotto",
                Name = "Crystal Herb Risotto",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 2,
                OutputItemId = "food_crystal_herb_risotto",
                OutputQuantity = 1,
                XpReward = 75,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "crop_herb", Quantity = 2 },
                    new RecipeIngredient { ItemId = "crop_wheat", Quantity = 2 },
                    new RecipeIngredient { ItemId = "ore_ancient_crystal", Quantity = 1 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_moonlit_koi_banquet",
                Name = "Moonlit Koi Banquet",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 4,
                OutputItemId = "food_moonlit_koi_banquet",
                OutputQuantity = 1,
                XpReward = 135,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "fish_golden_koi", Quantity = 1 },
                    new RecipeIngredient { ItemId = "crop_pumpkin", Quantity = 2 },
                    new RecipeIngredient { ItemId = "ore_gold", Quantity = 1 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_dragon_sovereign_feast",
                Name = "Dragon Sovereign Feast",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 5,
                OutputItemId = "food_dragon_sovereign_feast",
                OutputQuantity = 1,
                XpReward = 200,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "fish_leviathan_king", Quantity = 1 },
                    new RecipeIngredient { ItemId = "crop_crystal_lotus", Quantity = 1 },
                    new RecipeIngredient { ItemId = "ore_ancient_crystal", Quantity = 2 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_elixir_crit_fury",
                Name = "Elixir of Crit Fury",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 1,
                OutputItemId = "elixir_crit_fury",
                OutputQuantity = 1,
                XpReward = 45,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "crop_strawberry", Quantity = 2 },
                    new RecipeIngredient { ItemId = "ore_iron", Quantity = 1 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_elixir_parry_focus",
                Name = "Elixir of Parry Focus",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 2,
                OutputItemId = "elixir_parry_focus",
                OutputQuantity = 1,
                XpReward = 65,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "crop_herb", Quantity = 2 },
                    new RecipeIngredient { ItemId = "fish_river", Quantity = 1 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_elixir_vampiric",
                Name = "Vampiric Blood Elixir",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 3,
                OutputItemId = "elixir_vampiric",
                OutputQuantity = 1,
                XpReward = 95,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "crop_strawberry", Quantity = 3 },
                    new RecipeIngredient { ItemId = "gem_ruby", Quantity = 1 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_elixir_iron_skin",
                Name = "Iron Bastion Elixir",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 4,
                OutputItemId = "elixir_iron_skin",
                OutputQuantity = 1,
                XpReward = 130,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "crop_pumpkin", Quantity = 2 },
                    new RecipeIngredient { ItemId = "ore_mythril", Quantity = 1 },
                    new RecipeIngredient { ItemId = "gem_emerald", Quantity = 1 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_elixir_farm_mutation",
                Name = "Verdant Mutation Elixir",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 1,
                OutputItemId = "elixir_farm_mutation",
                OutputQuantity = 1,
                XpReward = 45,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "crop_herb", Quantity = 2 },
                    new RecipeIngredient { ItemId = "crop_wheat", Quantity = 2 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_elixir_fishing_luck",
                Name = "Tidecaller Luck Elixir",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 2,
                OutputItemId = "elixir_fishing_luck",
                OutputQuantity = 1,
                XpReward = 65,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "fish_rain_carp", Quantity = 1 },
                    new RecipeIngredient { ItemId = "crop_herb", Quantity = 2 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_elixir_mining_fortune",
                Name = "Deepvein Fortune Elixir",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 3,
                OutputItemId = "elixir_mining_fortune",
                OutputQuantity = 1,
                XpReward = 95,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "ore_iron", Quantity = 2 },
                    new RecipeIngredient { ItemId = "ore_gold", Quantity = 1 },
                    new RecipeIngredient { ItemId = "crop_herb", Quantity = 2 }
                }
            });

            AddRecipe(new RecipeDefinition
            {
                Id = "recipe_elixir_forge_blessing",
                Name = "Anvil Blessing Elixir",
                Profession = ProfessionType.CookingAlchemy,
                RequiredLevel = 4,
                OutputItemId = "elixir_forge_blessing",
                OutputQuantity = 1,
                XpReward = 140,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "ore_ancient_crystal", Quantity = 1 },
                    new RecipeIngredient { ItemId = "gem_citrine", Quantity = 1 },
                    new RecipeIngredient { ItemId = "crop_herb", Quantity = 2 }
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

            AddStructure(new StructureDefinition
            {
                Type = HomesteadStructureType.AlchemyCauldron,
                FootprintWidth = 1,
                FootprintHeight = 1,
                GoldCost = 180,
                BuildCosts = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "mat_wood", Quantity = 4 },
                    new RecipeIngredient { ItemId = "ore_iron", Quantity = 3 }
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

            AddSkin(new CosmeticSkinDefinition
            {
                Id = "skin_chibi_knight",
                BuyPrice = 0,
                RequiresFarmEnding = false,
                TorsoColorHex = "#4B5672",
                LimbColorHex = "#34394A",
                AccentColorHex = "#E8C054",
                HatMeshName = "Mesh_Hat_CrownHelm",
                HatColorHex = "#C4CBD8"
            });

            AddSkin(new CosmeticSkinDefinition
            {
                Id = "skin_main_male",
                BuyPrice = 0,
                RequiresFarmEnding = false,
                TorsoColorHex = "#3D7AD6",
                LimbColorHex = "#3A4458",
                AccentColorHex = "#F5C85B",
                HatMeshName = "Mesh_Hat_Straw",
                HatColorHex = "#D8B064"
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

        private static void RegisterFishingCatalog()
        {
            void AddFish(FishSpeciesDefinition spec) => _fishSpecies[spec.ItemId] = spec;
            void AddRod(FishingRodDefinition rod) => _fishingRods[rod.Tier] = rod;
            void AddBait(FishingBaitDefinition bait) => _fishingBaits[bait.ItemId] = bait;

            // 4 Common
            AddFish(new FishSpeciesDefinition { ItemId = "fish_river", Rarity = FishRarity.Common, MinLengthCm = 24f, MaxLengthCm = 54f, BaseWeightKg = 0.8f, BaseSellPrice = 30, RequiredRodTier = FishingRodTier.Bamboo, WeatherWindow = FishWeatherWindow.Any, TimeWindow = FishTimeWindow.Any, PreferredZone = FishingCastZone.Shallow, AiSpeed = 0.42f, AiErraticness = 0.18f, BaseXp = 15 });
            AddFish(new FishSpeciesDefinition { ItemId = "fish_sun_perch", Rarity = FishRarity.Common, MinLengthCm = 18f, MaxLengthCm = 42f, BaseWeightKg = 0.6f, BaseSellPrice = 35, RequiredRodTier = FishingRodTier.Bamboo, WeatherWindow = FishWeatherWindow.SunnyOnly, TimeWindow = FishTimeWindow.DayOnly, PreferredZone = FishingCastZone.Shallow, AiSpeed = 0.48f, AiErraticness = 0.22f, BaseXp = 18 });
            AddFish(new FishSpeciesDefinition { ItemId = "fish_mud_catfish", Rarity = FishRarity.Common, MinLengthCm = 35f, MaxLengthCm = 75f, BaseWeightKg = 1.6f, BaseSellPrice = 40, RequiredRodTier = FishingRodTier.Bamboo, WeatherWindow = FishWeatherWindow.Any, TimeWindow = FishTimeWindow.NightOnly, PreferredZone = FishingCastZone.Shallow, AiSpeed = 0.46f, AiErraticness = 0.24f, BaseXp = 20 });
            AddFish(new FishSpeciesDefinition { ItemId = "fish_silver_dace", Rarity = FishRarity.Common, MinLengthCm = 16f, MaxLengthCm = 36f, BaseWeightKg = 0.45f, BaseSellPrice = 32, RequiredRodTier = FishingRodTier.Bamboo, WeatherWindow = FishWeatherWindow.Any, TimeWindow = FishTimeWindow.Any, PreferredZone = FishingCastZone.Shallow, AiSpeed = 0.50f, AiErraticness = 0.20f, BaseXp = 16 });

            // 4 Rare
            AddFish(new FishSpeciesDefinition { ItemId = "fish_abyssal", Rarity = FishRarity.Rare, MinLengthCm = 55f, MaxLengthCm = 120f, BaseWeightKg = 3.2f, BaseSellPrice = 75, RequiredRodTier = FishingRodTier.Bamboo, WeatherWindow = FishWeatherWindow.Any, TimeWindow = FishTimeWindow.NightOnly, PreferredZone = FishingCastZone.Deep, AiSpeed = 0.68f, AiErraticness = 0.42f, BaseXp = 35 });
            AddFish(new FishSpeciesDefinition { ItemId = "fish_rain_carp", Rarity = FishRarity.Rare, MinLengthCm = 40f, MaxLengthCm = 85f, BaseWeightKg = 2.4f, BaseSellPrice = 80, RequiredRodTier = FishingRodTier.Bamboo, WeatherWindow = FishWeatherWindow.RainyOnly, TimeWindow = FishTimeWindow.Any, PreferredZone = FishingCastZone.Shallow, AiSpeed = 0.64f, AiErraticness = 0.36f, BaseXp = 38 });
            AddFish(new FishSpeciesDefinition { ItemId = "fish_jade_snapper", Rarity = FishRarity.Rare, MinLengthCm = 38f, MaxLengthCm = 80f, BaseWeightKg = 2.1f, BaseSellPrice = 95, RequiredRodTier = FishingRodTier.IronRiver, WeatherWindow = FishWeatherWindow.Any, TimeWindow = FishTimeWindow.DayOnly, PreferredZone = FishingCastZone.Deep, AiSpeed = 0.72f, AiErraticness = 0.44f, BaseXp = 42 });
            AddFish(new FishSpeciesDefinition { ItemId = "fish_lantern_fish", Rarity = FishRarity.Rare, MinLengthCm = 28f, MaxLengthCm = 62f, BaseWeightKg = 1.4f, BaseSellPrice = 100, RequiredRodTier = FishingRodTier.IronRiver, WeatherWindow = FishWeatherWindow.Any, TimeWindow = FishTimeWindow.NightOnly, PreferredZone = FishingCastZone.Deep, AiSpeed = 0.74f, AiErraticness = 0.46f, BaseXp = 45 });

            // 3 Epic
            AddFish(new FishSpeciesDefinition { ItemId = "fish_golden_koi", Rarity = FishRarity.Epic, MinLengthCm = 50f, MaxLengthCm = 105f, BaseWeightKg = 4.2f, BaseSellPrice = 180, RequiredRodTier = FishingRodTier.IronRiver, WeatherWindow = FishWeatherWindow.SunnyOnly, TimeWindow = FishTimeWindow.Any, PreferredZone = FishingCastZone.Deep, AiSpeed = 0.88f, AiErraticness = 0.62f, BaseXp = 70 });
            AddFish(new FishSpeciesDefinition { ItemId = "fish_storm_marlin", Rarity = FishRarity.Epic, MinLengthCm = 110f, MaxLengthCm = 220f, BaseWeightKg = 12.5f, BaseSellPrice = 220, RequiredRodTier = FishingRodTier.MoonCrystal, WeatherWindow = FishWeatherWindow.RainyOnly, TimeWindow = FishTimeWindow.Any, PreferredZone = FishingCastZone.Deep, AiSpeed = 0.94f, AiErraticness = 0.68f, BaseXp = 85 });
            AddFish(new FishSpeciesDefinition { ItemId = "fish_moon_stingray", Rarity = FishRarity.Epic, MinLengthCm = 90f, MaxLengthCm = 175f, BaseWeightKg = 8.4f, BaseSellPrice = 250, RequiredRodTier = FishingRodTier.MoonCrystal, WeatherWindow = FishWeatherWindow.Any, TimeWindow = FishTimeWindow.NightOnly, PreferredZone = FishingCastZone.Whirlpool, AiSpeed = 0.96f, AiErraticness = 0.70f, BaseXp = 92 });

            // 3 Legendary
            AddFish(new FishSpeciesDefinition { ItemId = "fish_crystal_arowana", Rarity = FishRarity.Legendary, MinLengthCm = 120f, MaxLengthCm = 240f, BaseWeightKg = 15.0f, BaseSellPrice = 420, RequiredRodTier = FishingRodTier.MoonCrystal, WeatherWindow = FishWeatherWindow.RainyOnly, TimeWindow = FishTimeWindow.Any, PreferredZone = FishingCastZone.Whirlpool, AiSpeed = 1.12f, AiErraticness = 0.82f, BaseXp = 140 });
            AddFish(new FishSpeciesDefinition { ItemId = "fish_phoenix_betta", Rarity = FishRarity.Legendary, MinLengthCm = 75f, MaxLengthCm = 155f, BaseWeightKg = 6.8f, BaseSellPrice = 480, RequiredRodTier = FishingRodTier.EpicCoral, WeatherWindow = FishWeatherWindow.SunnyOnly, TimeWindow = FishTimeWindow.DayOnly, PreferredZone = FishingCastZone.Whirlpool, AiSpeed = 1.18f, AiErraticness = 0.85f, BaseXp = 160 });
            AddFish(new FishSpeciesDefinition { ItemId = "fish_leviathan_king", Rarity = FishRarity.Legendary, MinLengthCm = 180f, MaxLengthCm = 360f, BaseWeightKg = 42.0f, BaseSellPrice = 620, RequiredRodTier = FishingRodTier.EpicCoral, WeatherWindow = FishWeatherWindow.Any, TimeWindow = FishTimeWindow.NightOnly, PreferredZone = FishingCastZone.Whirlpool, AiSpeed = 1.24f, AiErraticness = 0.90f, BaseXp = 210 });

            // 5 Rods
            AddRod(new FishingRodDefinition
            {
                Tier = FishingRodTier.Bamboo,
                Id = "rod_bamboo",
                RequiredFishingRank = 1,
                GoldCost = 0,
                GreenBarWidth = 0.24f,
                CatchFillSpeed = 0.26f,
                LineDecayMultiplier = 1.0f,
                RareBonus = 0f,
                MutationBonus = 0f,
                TreasureBonus = 0f
            });
            AddRod(new FishingRodDefinition
            {
                Tier = FishingRodTier.IronRiver,
                Id = "rod_iron",
                RequiredFishingRank = 1,
                GoldCost = 250,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "mat_wood", Quantity = 6 },
                    new RecipeIngredient { ItemId = "ore_iron", Quantity = 4 }
                },
                GreenBarWidth = 0.29f,
                CatchFillSpeed = 0.29f,
                LineDecayMultiplier = 0.88f,
                RareBonus = 0.06f,
                MutationBonus = 0.03f,
                TreasureBonus = 0.04f
            });
            AddRod(new FishingRodDefinition
            {
                Tier = FishingRodTier.MoonCrystal,
                Id = "rod_crystal",
                RequiredFishingRank = 2,
                GoldCost = 750,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "mat_wood", Quantity = 8 },
                    new RecipeIngredient { ItemId = "ore_gold", Quantity = 4 },
                    new RecipeIngredient { ItemId = "crop_herb", Quantity = 4 }
                },
                GreenBarWidth = 0.34f,
                CatchFillSpeed = 0.33f,
                LineDecayMultiplier = 0.78f,
                RareBonus = 0.12f,
                MutationBonus = 0.08f,
                TreasureBonus = 0.08f
            });
            AddRod(new FishingRodDefinition
            {
                Tier = FishingRodTier.EpicCoral,
                Id = "rod_coral",
                RequiredFishingRank = 4,
                GoldCost = 1800,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "ore_mythril", Quantity = 4 },
                    new RecipeIngredient { ItemId = "fish_abyssal", Quantity = 2 },
                    new RecipeIngredient { ItemId = "crop_sunflower", Quantity = 3 }
                },
                GreenBarWidth = 0.39f,
                CatchFillSpeed = 0.37f,
                LineDecayMultiplier = 0.68f,
                RareBonus = 0.20f,
                MutationBonus = 0.15f,
                TreasureBonus = 0.14f
            });
            AddRod(new FishingRodDefinition
            {
                Tier = FishingRodTier.SeaGodLegendary,
                Id = "rod_seagod",
                RequiredFishingRank = 5,
                GoldCost = 3500,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "ore_mythril", Quantity = 6 },
                    new RecipeIngredient { ItemId = "fish_golden_koi", Quantity = 2 },
                    new RecipeIngredient { ItemId = "crop_crystal_lotus", Quantity = 2 }
                },
                GreenBarWidth = 0.45f,
                CatchFillSpeed = 0.42f,
                LineDecayMultiplier = 0.55f,
                RareBonus = 0.30f,
                MutationBonus = 0.24f,
                TreasureBonus = 0.22f
            });

            // 4 Baits
            AddBait(new FishingBaitDefinition { ItemId = "bait_wheat_bran", RequiredFishingRank = 1, BuyPrice = 25, BiteTimeMultiplier = 0.68f, RareBonus = 0.03f, SizeBonus = 0.04f, MutationBonus = 0f, TreasureBonus = 0.03f, EpicLegendaryBonus = 0f });
            AddBait(new FishingBaitDefinition { ItemId = "bait_herb_worm", RequiredFishingRank = 1, BuyPrice = 60, BiteTimeMultiplier = 0.80f, RareBonus = 0.14f, SizeBonus = 0.16f, MutationBonus = 0.04f, TreasureBonus = 0.06f, EpicLegendaryBonus = 0.05f });
            AddBait(new FishingBaitDefinition { ItemId = "bait_crystal_dust", RequiredFishingRank = 2, BuyPrice = 140, BiteTimeMultiplier = 0.78f, RareBonus = 0.18f, SizeBonus = 0.12f, MutationBonus = 0.18f, TreasureBonus = 0.18f, EpicLegendaryBonus = 0.10f });
            AddBait(new FishingBaitDefinition { ItemId = "bait_seagod_aura", RequiredFishingRank = 4, BuyPrice = 300, BiteTimeMultiplier = 0.72f, RareBonus = 0.26f, SizeBonus = 0.22f, MutationBonus = 0.24f, TreasureBonus = 0.22f, EpicLegendaryBonus = 0.28f });
        }

        private static void AddItem(ItemDefinition item) => _items[item.Id] = item;

        private static void AddCrop(CropDefinition crop)
        {
            _crops[crop.SeedItemId] = crop;
            _cropsByCropItem[crop.CropItemId] = crop;
        }

        private static void AddRecipe(RecipeDefinition recipe) => _recipes[recipe.Id] = recipe;

        private static void AddStructure(StructureDefinition structure) => _structures[structure.Type] = structure;

        private static void RegisterMiningAndBlacksmithCatalog()
        {
            void AddPickaxe(PickaxeDefinition p) => _pickaxes[p.Tier] = p;
            void AddGem(GemDefinition g) => _gems[g.ItemId] = g;
            void AddRune(RuneDefinition r) => _runes[r.ItemId] = r;
            void AddMineral(MineralAlmanacDefinition m) => _minerals[m.ItemId] = m;

            // 5 Pickaxes
            AddPickaxe(new PickaxeDefinition
            {
                Tier = PickaxeTier.Wood,
                Id = "pickaxe_wood",
                RequiredMiningRank = 1,
                GoldCost = 0,
                MineDamage = 1,
                RareBonus = 0f,
                GeodeBonus = 0f
            });
            AddPickaxe(new PickaxeDefinition
            {
                Tier = PickaxeTier.Iron,
                Id = "pickaxe_iron",
                RequiredMiningRank = 1,
                GoldCost = 220,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "mat_wood", Quantity = 4 },
                    new RecipeIngredient { ItemId = "ore_iron", Quantity = 5 }
                },
                MineDamage = 2,
                RareBonus = 0.08f,
                GeodeBonus = 0.06f
            });
            AddPickaxe(new PickaxeDefinition
            {
                Tier = PickaxeTier.Gold,
                Id = "pickaxe_gold",
                RequiredMiningRank = 2,
                GoldCost = 650,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "mat_wood", Quantity = 5 },
                    new RecipeIngredient { ItemId = "ore_gold", Quantity = 5 },
                    new RecipeIngredient { ItemId = "ore_coal", Quantity = 4 }
                },
                MineDamage = 2,
                RareBonus = 0.16f,
                GeodeBonus = 0.14f
            });
            AddPickaxe(new PickaxeDefinition
            {
                Tier = PickaxeTier.Mythril,
                Id = "pickaxe_mythril",
                RequiredMiningRank = 3,
                GoldCost = 1500,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "ore_mythril", Quantity = 6 },
                    new RecipeIngredient { ItemId = "ore_gold", Quantity = 4 }
                },
                MineDamage = 3,
                RareBonus = 0.25f,
                GeodeBonus = 0.22f
            });
            AddPickaxe(new PickaxeDefinition
            {
                Tier = PickaxeTier.Void,
                Id = "pickaxe_void",
                RequiredMiningRank = 4,
                GoldCost = 3200,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "ore_mythril", Quantity = 8 },
                    new RecipeIngredient { ItemId = "ore_ancient_crystal", Quantity = 5 },
                    new RecipeIngredient { ItemId = "drop_boss_core", Quantity = 1 }
                },
                MineDamage = 4,
                RareBonus = 0.36f,
                GeodeBonus = 0.32f
            });

            // 8 Socketable Gems
            AddGem(new GemDefinition { ItemId = "gem_ruby", StatKind = GemStatKind.AttackBonus, PrimaryValue = 10f, SecondaryValue = 0f, SellPrice = 160, ColorHex = "#E53935" });
            AddGem(new GemDefinition { ItemId = "gem_sapphire", StatKind = GemStatKind.StaminaAndCharged, PrimaryValue = 15f, SecondaryValue = 0.12f, SellPrice = 160, ColorHex = "#1E88E5" });
            AddGem(new GemDefinition { ItemId = "gem_emerald", StatKind = GemStatKind.HpAndDefense, PrimaryValue = 30f, SecondaryValue = 8f, SellPrice = 160, ColorHex = "#43A047" });
            AddGem(new GemDefinition { ItemId = "gem_topaz", StatKind = GemStatKind.ParryWindow, PrimaryValue = 0.06f, SecondaryValue = 0f, SellPrice = 175, ColorHex = "#FDD835" });
            AddGem(new GemDefinition { ItemId = "gem_obsidian", StatKind = GemStatKind.CritChance, PrimaryValue = 0.12f, SecondaryValue = 0.20f, SellPrice = 190, ColorHex = "#7E57C2" });
            AddGem(new GemDefinition { ItemId = "gem_aquamarine", StatKind = GemStatKind.FishingLuck, PrimaryValue = 0.12f, SecondaryValue = 0f, SellPrice = 155, ColorHex = "#00ACC1" });
            AddGem(new GemDefinition { ItemId = "gem_amber", StatKind = GemStatKind.FarmMutationAndYield, PrimaryValue = 0.10f, SecondaryValue = 0.15f, SellPrice = 155, ColorHex = "#FB8C00" });
            AddGem(new GemDefinition { ItemId = "gem_citrine", StatKind = GemStatKind.MiningDropRate, PrimaryValue = 0.18f, SecondaryValue = 0f, SellPrice = 155, ColorHex = "#FFD54F" });

            // 6 Blank-Forge Runes (Dropped by Boss & Arena Guards)
            AddRune(new RuneDefinition { ItemId = "rune_lifesteal", EffectKind = RuneEffectKind.Lifesteal, Value = 0.08f, SecondaryValue = 0f, SellPrice = 220, ColorHex = "#EF5350" });
            AddRune(new RuneDefinition { ItemId = "rune_crit_surge", EffectKind = RuneEffectKind.CritSurge, Value = 0.15f, SecondaryValue = 0.35f, SellPrice = 220, ColorHex = "#FFA726" });
            AddRune(new RuneDefinition { ItemId = "rune_stamina_siphon", EffectKind = RuneEffectKind.StaminaSiphon, Value = 8f, SecondaryValue = 0f, SellPrice = 210, ColorHex = "#4FC3F7" });
            AddRune(new RuneDefinition { ItemId = "rune_charged_mastery", EffectKind = RuneEffectKind.ChargedMastery, Value = 0.30f, SecondaryValue = 0f, SellPrice = 230, ColorHex = "#FF7043" });
            AddRune(new RuneDefinition { ItemId = "rune_parry_execution", EffectKind = RuneEffectKind.ParryExecution, Value = 0.35f, SecondaryValue = 0.04f, SellPrice = 240, ColorHex = "#FFEE58" });
            AddRune(new RuneDefinition { ItemId = "rune_iron_bulwark", EffectKind = RuneEffectKind.IronBulwark, Value = 14f, SecondaryValue = 0.12f, SellPrice = 220, ColorHex = "#90A4AE" });

            // 15 Almanac Minerals (5 Ores + 2 Geodes + 8 Gems)
            AddMineral(new MineralAlmanacDefinition { ItemId = "ore_coal", MinPickaxeTier = PickaxeTier.Wood, IsGeodeDrop = false, Rarity = FishRarity.Common, BaseSellPrice = 12 });
            AddMineral(new MineralAlmanacDefinition { ItemId = "ore_iron", MinPickaxeTier = PickaxeTier.Wood, IsGeodeDrop = false, Rarity = FishRarity.Common, BaseSellPrice = 18 });
            AddMineral(new MineralAlmanacDefinition { ItemId = "ore_gold", MinPickaxeTier = PickaxeTier.Iron, IsGeodeDrop = false, Rarity = FishRarity.Rare, BaseSellPrice = 55 });
            AddMineral(new MineralAlmanacDefinition { ItemId = "ore_mythril", MinPickaxeTier = PickaxeTier.Gold, IsGeodeDrop = false, Rarity = FishRarity.Epic, BaseSellPrice = 95 });
            AddMineral(new MineralAlmanacDefinition { ItemId = "ore_ancient_crystal", MinPickaxeTier = PickaxeTier.Mythril, IsGeodeDrop = false, Rarity = FishRarity.Legendary, BaseSellPrice = 140 });
            AddMineral(new MineralAlmanacDefinition { ItemId = "geode_rough", MinPickaxeTier = PickaxeTier.Gold, IsGeodeDrop = false, Rarity = FishRarity.Rare, BaseSellPrice = 65 });
            AddMineral(new MineralAlmanacDefinition { ItemId = "geode_crystal", MinPickaxeTier = PickaxeTier.Mythril, IsGeodeDrop = false, Rarity = FishRarity.Legendary, BaseSellPrice = 180 });
            AddMineral(new MineralAlmanacDefinition { ItemId = "gem_ruby", MinPickaxeTier = PickaxeTier.Gold, IsGeodeDrop = true, Rarity = FishRarity.Rare, BaseSellPrice = 160 });
            AddMineral(new MineralAlmanacDefinition { ItemId = "gem_sapphire", MinPickaxeTier = PickaxeTier.Gold, IsGeodeDrop = true, Rarity = FishRarity.Rare, BaseSellPrice = 160 });
            AddMineral(new MineralAlmanacDefinition { ItemId = "gem_emerald", MinPickaxeTier = PickaxeTier.Gold, IsGeodeDrop = true, Rarity = FishRarity.Rare, BaseSellPrice = 160 });
            AddMineral(new MineralAlmanacDefinition { ItemId = "gem_topaz", MinPickaxeTier = PickaxeTier.Gold, IsGeodeDrop = true, Rarity = FishRarity.Epic, BaseSellPrice = 175 });
            AddMineral(new MineralAlmanacDefinition { ItemId = "gem_obsidian", MinPickaxeTier = PickaxeTier.Mythril, IsGeodeDrop = true, Rarity = FishRarity.Epic, BaseSellPrice = 190 });
            AddMineral(new MineralAlmanacDefinition { ItemId = "gem_aquamarine", MinPickaxeTier = PickaxeTier.Gold, IsGeodeDrop = true, Rarity = FishRarity.Rare, BaseSellPrice = 155 });
            AddMineral(new MineralAlmanacDefinition { ItemId = "gem_amber", MinPickaxeTier = PickaxeTier.Gold, IsGeodeDrop = true, Rarity = FishRarity.Rare, BaseSellPrice = 155 });
            AddMineral(new MineralAlmanacDefinition { ItemId = "gem_citrine", MinPickaxeTier = PickaxeTier.Gold, IsGeodeDrop = true, Rarity = FishRarity.Rare, BaseSellPrice = 155 });
        }

        private static void RegisterCookingAndAlchemyCatalog()
        {
            void AddElixir(ElixirDefinition e) => _elixirs[e.ItemId] = e;
            void AddFlask(FlaskUpgradeDefinition f) => _flaskUpgrades[f.Tier] = f;
            void AddAlmanac(string recipeId, string itemId, bool isElixir, int rank, FishRarity rarity)
                => _culinaryAlmanac.Add(new CulinaryAlmanacEntry
                {
                    RecipeId = recipeId,
                    OutputItemId = itemId,
                    IsElixir = isElixir,
                    RequiredCookingRank = rank,
                    Rarity = rarity
                });

            // 4 Combat Elixirs + 4 Life-Skill Elixirs
            AddElixir(new ElixirDefinition { ItemId = "elixir_crit_fury", EffectKind = ElixirEffectKind.CritFury, PrimaryValue = 0.12f, SecondaryValue = 0.25f, DurationSeconds = 600, RequiredCookingRank = 1, SellPrice = 180, ColorHex = "#FF7043" });
            AddElixir(new ElixirDefinition { ItemId = "elixir_parry_focus", EffectKind = ElixirEffectKind.ParryFocus, PrimaryValue = 0.25f, SecondaryValue = 18f, DurationSeconds = 600, RequiredCookingRank = 2, SellPrice = 220, ColorHex = "#FFEE58" });
            AddElixir(new ElixirDefinition { ItemId = "elixir_vampiric", EffectKind = ElixirEffectKind.Vampiric, PrimaryValue = 0.08f, SecondaryValue = 0f, DurationSeconds = 600, RequiredCookingRank = 3, SellPrice = 320, ColorHex = "#E53935" });
            AddElixir(new ElixirDefinition { ItemId = "elixir_iron_skin", EffectKind = ElixirEffectKind.IronSkin, PrimaryValue = 0.14f, SecondaryValue = 0.20f, DurationSeconds = 600, RequiredCookingRank = 4, SellPrice = 390, ColorHex = "#78909C" });

            AddElixir(new ElixirDefinition { ItemId = "elixir_farm_mutation", EffectKind = ElixirEffectKind.FarmMutation, PrimaryValue = 0.15f, SecondaryValue = 0.25f, DurationSeconds = 600, RequiredCookingRank = 1, SellPrice = 175, ColorHex = "#66BB6A" });
            AddElixir(new ElixirDefinition { ItemId = "elixir_fishing_luck", EffectKind = ElixirEffectKind.FishingLuck, PrimaryValue = 0.18f, SecondaryValue = 0.04f, DurationSeconds = 600, RequiredCookingRank = 2, SellPrice = 230, ColorHex = "#26C6DA" });
            AddElixir(new ElixirDefinition { ItemId = "elixir_mining_fortune", EffectKind = ElixirEffectKind.MiningFortune, PrimaryValue = 0.22f, SecondaryValue = 0f, DurationSeconds = 600, RequiredCookingRank = 3, SellPrice = 290, ColorHex = "#FFCA28" });
            AddElixir(new ElixirDefinition { ItemId = "elixir_forge_blessing", EffectKind = ElixirEffectKind.ForgeBlessing, PrimaryValue = 0.08f, SecondaryValue = 0f, DurationSeconds = 600, RequiredCookingRank = 4, SellPrice = 420, ColorHex = "#AB47BC" });

            // 5-Tier Healing Flask [F] Upgrades
            AddFlask(new FlaskUpgradeDefinition { Tier = 1, MaxCharges = 3, HealAmount = 35, StaminaRestore = 0, RequiredCookingRank = 1, GoldCost = 0 });
            AddFlask(new FlaskUpgradeDefinition
            {
                Tier = 2, MaxCharges = 4, HealAmount = 48, StaminaRestore = 0, RequiredCookingRank = 2, GoldCost = 250,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "crop_herb", Quantity = 3 },
                    new RecipeIngredient { ItemId = "crop_strawberry", Quantity = 3 }
                }
            });
            AddFlask(new FlaskUpgradeDefinition
            {
                Tier = 3, MaxCharges = 5, HealAmount = 62, StaminaRestore = 10, RequiredCookingRank = 3, GoldCost = 600,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "crop_herb", Quantity = 5 },
                    new RecipeIngredient { ItemId = "ore_ancient_crystal", Quantity = 2 },
                    new RecipeIngredient { ItemId = "fish_rain_carp", Quantity = 2 }
                }
            });
            AddFlask(new FlaskUpgradeDefinition
            {
                Tier = 4, MaxCharges = 6, HealAmount = 78, StaminaRestore = 18, RequiredCookingRank = 4, GoldCost = 1200,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "crop_pumpkin", Quantity = 4 },
                    new RecipeIngredient { ItemId = "gem_emerald", Quantity = 1 },
                    new RecipeIngredient { ItemId = "ore_ancient_crystal", Quantity = 3 }
                }
            });
            AddFlask(new FlaskUpgradeDefinition
            {
                Tier = 5, MaxCharges = 7, HealAmount = 95, StaminaRestore = 25, RequiredCookingRank = 5, GoldCost = 2400,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "gem_ruby", Quantity = 1 },
                    new RecipeIngredient { ItemId = "gem_emerald", Quantity = 1 },
                    new RecipeIngredient { ItemId = "ore_ancient_crystal", Quantity = 5 },
                    new RecipeIngredient { ItemId = "fish_golden_koi", Quantity = 2 }
                }
            });

            // 21 Culinary & Alchemy Almanac Entries (13 Dishes + 8 Elixirs)
            AddAlmanac("recipe_hearty_stew", "food_hearty_stew", false, 1, FishRarity.Common);
            AddAlmanac("recipe_iron_tonic", "food_iron_tonic", false, 1, FishRarity.Common);
            AddAlmanac("recipe_berry_jam", "food_berry_jam", false, 1, FishRarity.Common);
            AddAlmanac("recipe_crystal_sashimi", "food_crystal_sashimi", false, 1, FishRarity.Common);
            AddAlmanac("recipe_abyssal_parry_soup", "food_abyssal_parry_soup", false, 1, FishRarity.Rare);
            AddAlmanac("recipe_pumpkin_pie", "food_pumpkin_pie", false, 2, FishRarity.Rare);
            AddAlmanac("recipe_crystal_herb_risotto", "food_crystal_herb_risotto", false, 2, FishRarity.Rare);
            AddAlmanac("recipe_golden_ginger_koi", "food_golden_ginger_koi", false, 2, FishRarity.Rare);
            AddAlmanac("recipe_golden_feast", "food_golden_feast", false, 3, FishRarity.Epic);
            AddAlmanac("recipe_storm_marlin_steak", "food_storm_marlin_steak", false, 3, FishRarity.Epic);
            AddAlmanac("recipe_seagod_hotpot", "food_seagod_hotpot", false, 4, FishRarity.Epic);
            AddAlmanac("recipe_moonlit_koi_banquet", "food_moonlit_koi_banquet", false, 4, FishRarity.Epic);
            AddAlmanac("recipe_dragon_sovereign_feast", "food_dragon_sovereign_feast", false, 5, FishRarity.Legendary);

            AddAlmanac("recipe_elixir_crit_fury", "elixir_crit_fury", true, 1, FishRarity.Common);
            AddAlmanac("recipe_elixir_farm_mutation", "elixir_farm_mutation", true, 1, FishRarity.Common);
            AddAlmanac("recipe_elixir_parry_focus", "elixir_parry_focus", true, 2, FishRarity.Rare);
            AddAlmanac("recipe_elixir_fishing_luck", "elixir_fishing_luck", true, 2, FishRarity.Rare);
            AddAlmanac("recipe_elixir_vampiric", "elixir_vampiric", true, 3, FishRarity.Epic);
            AddAlmanac("recipe_elixir_mining_fortune", "elixir_mining_fortune", true, 3, FishRarity.Epic);
            AddAlmanac("recipe_elixir_iron_skin", "elixir_iron_skin", true, 4, FishRarity.Legendary);
            AddAlmanac("recipe_elixir_forge_blessing", "elixir_forge_blessing", true, 4, FishRarity.Legendary);
        }
    }
}

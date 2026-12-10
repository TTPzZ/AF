using System;
using System.Collections.Generic;
using AF.Shared.Catalog;
using AF.Shared.Dtos;
using AF.Shared.Enums;

namespace AF.Shared.Math
{
    public static class ProfessionMath
    {
        public const int MaxLevel = 50;

        public static int GetXpRequiredForLevel(int level)
        {
            if (level <= 1)
            {
                return 0;
            }

            if (level > MaxLevel)
            {
                level = MaxLevel;
            }

            return 100 * level * (level - 1) / 2;
        }

        public static int GetLevelFromXp(int totalXp)
        {
            if (totalXp <= 0)
            {
                return 1;
            }

            for (int level = MaxLevel; level >= 1; level--)
            {
                if (totalXp >= GetXpRequiredForLevel(level))
                {
                    return level;
                }
            }

            return 1;
        }

        public static float GetLevelProgress(int totalXp)
        {
            int level = GetLevelFromXp(totalXp);
            if (level >= MaxLevel)
            {
                return 1f;
            }

            int currentLevelXp = GetXpRequiredForLevel(level);
            int nextLevelXp = GetXpRequiredForLevel(level + 1);
            int span = nextLevelXp - currentLevelXp;
            if (span <= 0)
            {
                return 1f;
            }

            float progress = (float)(totalXp - currentLevelXp) / span;
            if (progress < 0f) return 0f;
            if (progress > 1f) return 1f;
            return progress;
        }
    }

    public static class CraftingMath
    {
        public static QualityTier GetQualityTier(int blacksmithLevel)
        {
            if (blacksmithLevel >= 11) return QualityTier.Masterwork;
            if (blacksmithLevel >= 6) return QualityTier.Superior;
            if (blacksmithLevel >= 3) return QualityTier.Fine;
            return QualityTier.Common;
        }

        public static float GetQualityMultiplier(QualityTier tier)
        {
            switch (tier)
            {
                case QualityTier.Masterwork: return 1.35f;
                case QualityTier.Superior: return 1.20f;
                case QualityTier.Fine: return 1.10f;
                default: return 1.00f;
            }
        }

        public static (QualityTier Tier, int AttackBonus, int DefenseBonus, int MaxDurability) ComputeCraftedStats(
            ItemDefinition item,
            int blacksmithLevel)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            var tier = GetQualityTier(blacksmithLevel);
            float mult = GetQualityMultiplier(tier);

            int attackBonus = item.BaseAttack > 0 ? (int)System.Math.Round(item.BaseAttack * mult) : 0;
            int defenseBonus = item.BaseDefense > 0 ? (int)System.Math.Round(item.BaseDefense * mult) : 0;
            int maxDurability = item.MaxDurability > 0 ? (int)System.Math.Round(item.MaxDurability * mult) : 0;

            return (tier, attackBonus, defenseBonus, maxDurability);
        }
    }

    public class SoftcoreDeathResult
    {
        public bool ActiveBuffCleared { get; set; }
        public int GearDamagedCount { get; set; }
        public List<InventoryStackDto> DroppedLootBag { get; set; } = new List<InventoryStackDto>();
    }

    public class WeaponProfile
    {
        public WeaponArchetype Archetype { get; set; }
        public float[] ComboMultipliers { get; set; } = new float[3];
        public float[] ComboStaminaCosts { get; set; } = new float[3];
        public float AttackLockSec { get; set; }
        public float AttackCooldownSec { get; set; }
        public float ComboResetSec { get; set; }
        public float Range { get; set; }
        public float ArcDegrees { get; set; }
        public float LungeSpeed { get; set; }
        public float ProjectileSpeed { get; set; }
        public bool SupportsCharge { get; set; }
    }

    public static class CombatMath
    {
        public const float MaxHp = 100f;
        public const float MaxStamina = 100f;
        public const float StaminaRegenPerSec = 30f;
        public const float StaminaRegenDelaySec = 0.55f;
        public const float DodgeStaminaCost = 15f;
        public const float DodgeIFrameDurationSec = 0.35f;
        public const float SprintStaminaPerSec = 14f;
        public const float SprintSpeedMultiplier = 1.50f;
        public const float AttackStaminaCost = 18f;
        public const float ParryStaminaCost = 15f;
        public const float ParryWindowDurationSec = 0.22f;
        public const float ParryActiveWindowSec = 0.22f;
        public const float ParryWhiffRecoverySec = 0.25f;
        public const float ParryStaminaRefund = 12f;
        public const float ParryStaggerDurationSec = 2.0f;
        public const float InputBufferWindowSec = 0.15f;
        public const int MaxFlaskCharges = 3;
        public const float FlaskHealAmount = 55f;
        public const float FlaskDrinkDurationSec = 0.55f;
        public const float RiposteDamageMultiplier = 1.85f;
        public const float RiposteBossMaxHpPercent = 0.085f;
        public const float ParryReflectBossMaxHpPercent = 0.025f;
        public const float GreatswordChargeThresholdSec = 0.35f;
        public const float GreatswordChargeDamageMultiplier = 1.95f;
        public const float GreatswordChargeStaminaCost = 32f;
        public const float ArmorMitigationFactor = 0.65f;
        public const int SoftcoreDurabilityLoss = 10;

        public static WeaponProfile GetWeaponProfile(WeaponArchetype archetype)
        {
            switch (archetype)
            {
                case WeaponArchetype.HeavyGreatsword:
                    return new WeaponProfile
                    {
                        Archetype = WeaponArchetype.HeavyGreatsword,
                        ComboMultipliers = new[] { 1.35f, 1.55f, 2.05f },
                        ComboStaminaCosts = new[] { 20f, 22f, 26f },
                        AttackLockSec = 0.20f,
                        AttackCooldownSec = 0.52f,
                        ComboResetSec = 1.0f,
                        Range = 3.6f,
                        ArcDegrees = 155f,
                        LungeSpeed = 2.6f,
                        ProjectileSpeed = 0f,
                        SupportsCharge = true
                    };
                case WeaponArchetype.RangedBowStaff:
                    return new WeaponProfile
                    {
                        Archetype = WeaponArchetype.RangedBowStaff,
                        ComboMultipliers = new[] { 0.85f, 0.90f, 1.20f },
                        ComboStaminaCosts = new[] { 11f, 11f, 14f },
                        AttackLockSec = 0.08f,
                        AttackCooldownSec = 0.30f,
                        ComboResetSec = 0.70f,
                        Range = 16.0f,
                        ArcDegrees = 30f,
                        LungeSpeed = 0f,
                        ProjectileSpeed = 22.0f,
                        SupportsCharge = false
                    };
                default:
                    return new WeaponProfile
                    {
                        Archetype = WeaponArchetype.LightSword,
                        ComboMultipliers = new[] { 1.0f, 1.12f, 1.38f },
                        ComboStaminaCosts = new[] { AttackStaminaCost, 12f, 14f },
                        AttackLockSec = 0.11f,
                        AttackCooldownSec = 0.28f,
                        ComboResetSec = 0.75f,
                        Range = 2.8f,
                        ArcDegrees = 120f,
                        LungeSpeed = 3.5f,
                        ProjectileSpeed = 0f,
                        SupportsCharge = false
                    };
            }
        }

        public static (int AttackBonus, int DefenseBonus) GetEffectiveEquipmentStats(EquipmentInstanceDto gear)
        {
            if (gear == null)
            {
                return (0, 0);
            }

            if (gear.Durability > 0)
            {
                return (gear.AttackBonus, gear.DefenseBonus);
            }

            int atk = gear.AttackBonus > 0 ? System.Math.Max(1, gear.AttackBonus / 2) : 0;
            int def = gear.DefenseBonus > 0 ? System.Math.Max(1, gear.DefenseBonus / 2) : 0;
            return (atk, def);
        }

        public static SoftcoreDeathResult ApplySoftcoreDeath(
            IList<EquipmentInstanceDto> equippedGear,
            IList<InventoryStackDto> tripLoot,
            ActiveBuffDto activeBuff)
        {
            var result = new SoftcoreDeathResult();

            if (activeBuff != null)
            {
                result.ActiveBuffCleared = true;
                activeBuff.SourceItemId = string.Empty;
                activeBuff.MaxHpBonus = 0;
                activeBuff.MaxStaminaBonus = 0;
                activeBuff.AttackDamageMultiplier = 1.0f;
                activeBuff.StaminaRegenMultiplier = 1.0f;
                activeBuff.ExpiresAtUtc = DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc);
            }

            if (equippedGear != null)
            {
                for (int i = 0; i < equippedGear.Count; i++)
                {
                    var gear = equippedGear[i];
                    if (gear == null) continue;
                    gear.Durability = System.Math.Max(0, gear.Durability - SoftcoreDurabilityLoss);
                    result.GearDamagedCount++;
                }
            }

            if (tripLoot != null)
            {
                for (int i = 0; i < tripLoot.Count; i++)
                {
                    var stack = tripLoot[i];
                    if (stack == null || stack.Quantity <= 0) continue;
                    result.DroppedLootBag.Add(new InventoryStackDto
                    {
                        ItemId = stack.ItemId,
                        Quantity = stack.Quantity
                    });
                }

                if (!tripLoot.IsReadOnly)
                {
                    tripLoot.Clear();
                }
            }

            return result;
        }
    }

    public static class HomesteadGridMath
    {
        public const int GridWidth = 20;
        public const int GridHeight = 20;
        public const float CellSize = 2.0f;

        public static bool IsInBounds(int gridX, int gridY)
        {
            return gridX >= 0 && gridX < GridWidth && gridY >= 0 && gridY < GridHeight;
        }

        public static int NormalizeRotation(int degrees)
        {
            int normalized = ((degrees % 360) + 360) % 360;
            return (normalized / 90) * 90;
        }

        public static (float WorldX, float WorldZ) GridToWorldCenter(int gridX, int gridY)
        {
            float worldX = (gridX - GridWidth * 0.5f + 0.5f) * CellSize;
            float worldZ = (gridY - GridHeight * 0.5f + 0.5f) * CellSize;
            return (worldX, worldZ);
        }

        public static (int GridX, int GridY) WorldToGrid(float worldX, float worldZ)
        {
            int gridX = (int)System.Math.Floor(worldX / CellSize + GridWidth * 0.5f);
            int gridY = (int)System.Math.Floor(worldZ / CellSize + GridHeight * 0.5f);
            return (gridX, gridY);
        }

        public static List<RecipeIngredient> ComputeDemolishRefund(HomesteadStructureType type)
        {
            var refunds = new List<RecipeIngredient>();
            if (!GameCatalog.Structures.TryGetValue(type, out var def) || def.BuildCosts == null)
            {
                return refunds;
            }

            for (int i = 0; i < def.BuildCosts.Count; i++)
            {
                var cost = def.BuildCosts[i];
                if (cost == null || cost.Quantity <= 0 || string.IsNullOrEmpty(cost.ItemId))
                {
                    continue;
                }

                refunds.Add(new RecipeIngredient
                {
                    ItemId = cost.ItemId,
                    Quantity = (cost.Quantity + 1) / 2
                });
            }

            return refunds;
        }
    }

    public static class FishingMath
    {
        private static float ClampTimingAccuracy(float timingAccuracy)
        {
            if (float.IsNaN(timingAccuracy) || float.IsInfinity(timingAccuracy))
            {
                return 0f;
            }

            if (timingAccuracy < 0f) return 0f;
            if (timingAccuracy > 1f) return 1f;
            return timingAccuracy;
        }

        public static float ComputeRareFishChance(int fishingLevel, float timingAccuracy)
        {
            int clampedLevel = System.Math.Max(1, fishingLevel);
            float clampedAcc = ClampTimingAccuracy(timingAccuracy);

            float baseChance = 0.08f + System.Math.Min(0.32f, (clampedLevel - 1) * 0.02f);
            float timingBonus = clampedAcc >= 0.85f ? 0.35f : clampedAcc * 0.25f;
            return System.Math.Min(0.85f, baseChance + timingBonus);
        }

        public static int ComputeFishingXp(bool isRare, float timingAccuracy)
        {
            float clampedAcc = ClampTimingAccuracy(timingAccuracy);
            int baseXp = isRare ? 35 : 15;
            float mult = clampedAcc >= 0.85f ? 1.5f : 1.0f + System.Math.Max(0f, clampedAcc) * 0.25f;
            return (int)System.Math.Round(baseXp * mult);
        }

        public static bool IsPerfectTiming(float timingAccuracy)
        {
            return !float.IsNaN(timingAccuracy) && !float.IsInfinity(timingAccuracy) && timingAccuracy >= 0.85f;
        }
    }

    public static class MiningMath
    {
        public const int NodeMaxHits = 3;
        public const float NodeRespawnSeconds = 12f;

        public static float ComputeRareOreChance(int miningLevel)
        {
            return System.Math.Min(0.65f, 0.08f + System.Math.Max(0, miningLevel - 1) * 0.03f);
        }
    }

    public static class FarmMath
    {
        public const int OvernightGrowthBonusSeconds = 120;
        public const int RequiredOrdersForEnding = 5;
        public const int RequiredFarmingLevelForEnding = 3;
        public const int RequiredTotalLifeLevelsForEnding = 8;
        public const CropMutationFlags AllBaseMutationMask =
            CropMutationFlags.Giant | CropMutationFlags.Crystal | CropMutationFlags.Golden | CropMutationFlags.Moonlit;

        public static readonly string[] AllBaseCropIds =
        {
            "crop_wheat",
            "crop_herb",
            "crop_fiber",
            "crop_carrot",
            "crop_strawberry",
            "crop_pumpkin",
            "crop_blueberry",
            "crop_sunflower",
            "crop_jade_grape",
            "crop_crystal_lotus",
            "crop_moon_orb",
            "crop_phoenix_blossom",
            "crop_crystal_fruit"
        };

        public static readonly string[] EndingCollectionCropIds =
        {
            "crop_wheat",
            "crop_herb",
            "crop_fiber",
            "crop_carrot",
            "crop_strawberry",
            "crop_pumpkin",
            "crop_sunflower"
        };

        public static readonly string[] AllSeedIds =
        {
            "seed_wheat",
            "seed_herb",
            "seed_fiber",
            "seed_carrot",
            "seed_strawberry",
            "seed_pumpkin",
            "seed_blueberry",
            "seed_sunflower",
            "seed_jade_grape",
            "seed_crystal_lotus"
        };

        public static readonly string[] LegendarySeedIds =
        {
            "seed_moon_orb",
            "seed_phoenix_blossom",
            "seed_crystal_fruit"
        };

        public static readonly string[] AllFertilizerIds =
        {
            "fert_speed",
            "fert_quality"
        };

        public sealed class RankRequirementSpec
        {
            public int TargetRank;
            public int RequiredFarmingLevel;
            public int RequiredHarvests;
            public int RequiredMutations;
            public int RequiredOrders;
            public long RequiredFarmGold;
        }

        public static RankRequirementSpec GetRankRequirements(int targetRank)
        {
            return targetRank switch
            {
                2 => new RankRequirementSpec { TargetRank = 2, RequiredFarmingLevel = 2, RequiredHarvests = 6, RequiredMutations = 1, RequiredOrders = 1, RequiredFarmGold = 150 },
                3 => new RankRequirementSpec { TargetRank = 3, RequiredFarmingLevel = 3, RequiredHarvests = 15, RequiredMutations = 4, RequiredOrders = 2, RequiredFarmGold = 600 },
                4 => new RankRequirementSpec { TargetRank = 4, RequiredFarmingLevel = 4, RequiredHarvests = 30, RequiredMutations = 8, RequiredOrders = 4, RequiredFarmGold = 1800 },
                5 => new RankRequirementSpec { TargetRank = 5, RequiredFarmingLevel = 5, RequiredHarvests = 50, RequiredMutations = 14, RequiredOrders = 5, RequiredFarmGold = 4000 },
                _ => null
            };
        }

        public static bool CanRankUp(FarmProgressDto progress, int farmingLevel, out int nextRank)
        {
            int cur = progress != null ? System.Math.Max(1, progress.FarmRank) : 1;
            nextRank = cur + 1;
            var spec = GetRankRequirements(nextRank);
            if (spec == null || progress == null) return false;
            return farmingLevel >= spec.RequiredFarmingLevel
                && progress.TotalCropsHarvested >= spec.RequiredHarvests
                && progress.TotalMutationsDiscoveredCount >= spec.RequiredMutations
                && progress.CompletedOrdersCount >= spec.RequiredOrders
                && progress.TotalFarmGoldEarned >= spec.RequiredFarmGold;
        }

        public static int GetSoilYieldBonus(SoilTier tier)
        {
            return tier switch
            {
                SoilTier.Fertile => 1,
                SoilTier.CrystalGold => 2,
                _ => 0
            };
        }

        public static double GetSoilMutationBonus(SoilTier tier)
        {
            return tier switch
            {
                SoilTier.Fertile => 0.12,
                SoilTier.CrystalGold => 0.28,
                _ => 0.0
            };
        }

        public static (int RequiredRank, int GoldCost, string Mat1Id, int Mat1Qty, string Mat2Id, int Mat2Qty) GetSoilUpgradeCost(SoilTier targetTier)
        {
            return targetTier switch
            {
                SoilTier.Fertile => (2, 150, "mat_wood", 3, "mat_stone", 2),
                SoilTier.CrystalGold => (4, 500, "ore_gold", 2, "mat_stone", 4),
                _ => (99, 0, string.Empty, 0, string.Empty, 0)
            };
        }

        public static (int RequiredRank, int GoldCost, string Mat1Id, int Mat1Qty, string Mat2Id, int Mat2Qty) GetToolUpgradeCost(FarmToolTier targetTier)
        {
            return targetTier switch
            {
                FarmToolTier.WideRow3 => (2, 350, "ore_iron", 4, "mat_wood", 6),
                FarmToolTier.MasterArea3x3 => (4, 1200, "ore_gold", 4, "ore_iron", 6),
                _ => (99, 0, string.Empty, 0, string.Empty, 0)
            };
        }

        public static float ComputeMutationMultiplier(CropMutationFlags flags)
        {
            float mult = 1.0f;
            if ((flags & CropMutationFlags.Giant) != 0) mult *= 2.5f;
            if ((flags & CropMutationFlags.Crystal) != 0) mult *= 3.0f;
            if ((flags & CropMutationFlags.Golden) != 0) mult *= 4.0f;
            if ((flags & CropMutationFlags.Moonlit) != 0) mult *= 5.0f;
            return mult;
        }

        public static int CountMutationBits(CropMutationFlags flags)
        {
            int count = 0;
            if ((flags & CropMutationFlags.Giant) != 0) count++;
            if ((flags & CropMutationFlags.Crystal) != 0) count++;
            if ((flags & CropMutationFlags.Golden) != 0) count++;
            if ((flags & CropMutationFlags.Moonlit) != 0) count++;
            return count;
        }

        public static bool HasAllBaseMutations(CropMutationFlags flags) =>
            (flags & AllBaseMutationMask) == AllBaseMutationMask;

        public static CropMutationFlags RollCropMutations(
            SoilTier soil,
            string fertilizerId,
            HomesteadWeather weather,
            bool isNight,
            int farmRank,
            Func<double> nextRoll01)
        {
            if (nextRoll01 == null) return CropMutationFlags.None;
            bool hasBoostCondition = soil > SoilTier.Normal
                || fertilizerId == "fert_quality"
                || weather == HomesteadWeather.Rainy
                || isNight
                || farmRank >= 2;
            if (!hasBoostCondition) return CropMutationFlags.None;

            double bonus = GetSoilMutationBonus(soil) + (fertilizerId == "fert_quality" ? 0.14 : 0.0) + System.Math.Max(0, farmRank - 1) * 0.02;

            CropMutationFlags result = CropMutationFlags.None;
            if (nextRoll01() < System.Math.Min(0.55, 0.12 + bonus)) result |= CropMutationFlags.Giant;
            double crystalChance = 0.06 + bonus + (weather == HomesteadWeather.Rainy ? 0.24 : 0.0);
            if (nextRoll01() < System.Math.Min(0.65, crystalChance)) result |= CropMutationFlags.Crystal;
            double goldChance = 0.04 + bonus + (soil == SoilTier.CrystalGold ? 0.12 : 0.0);
            if (nextRoll01() < System.Math.Min(0.55, goldChance)) result |= CropMutationFlags.Golden;
            double moonChance = 0.04 + bonus + (isNight ? 0.26 : 0.0);
            if (nextRoll01() < System.Math.Min(0.65, moonChance)) result |= CropMutationFlags.Moonlit;
            return result;
        }

        public static int CountTotalDiscoveredMutations(List<CropAlmanacEntryDto> almanac)
        {
            if (almanac == null) return 0;
            int total = 0;
            for (int i = 0; i < almanac.Count; i++)
            {
                if (almanac[i] != null)
                {
                    total += CountMutationBits(almanac[i].DiscoveredMutations);
                }
            }
            return total;
        }

        public static long ComputeMutatedUnitPrice(string qualityAdjustedCropId, CropMutationFlags mutations)
        {
            if (!GameCatalog.Items.TryGetValue(qualityAdjustedCropId, out var def) || def.SellPrice <= 0) return 0;
            float mult = ComputeMutationMultiplier(mutations);
            return System.Math.Max(1, (long)System.Math.Round(def.SellPrice * mult, System.MidpointRounding.AwayFromZero));
        }

        public static CropQuality ComputeQualityTier(int farmingLevel, string fertilizerId, double roll01)
        {
            double roll = double.IsNaN(roll01) || double.IsInfinity(roll01)
                ? 1.0
                : System.Math.Max(0.0, System.Math.Min(1.0, roll01));
            int lvl = System.Math.Max(1, farmingLevel);
            if (lvl <= 1 && fertilizerId != "fert_quality")
            {
                return CropQuality.Normal;
            }

            double goldChance = System.Math.Min(0.60, 0.04 + (lvl - 1) * 0.015 + (fertilizerId == "fert_quality" ? 0.15 : 0.0));
            double silverChance = System.Math.Min(0.38, 0.12 + (lvl - 1) * 0.025 + (fertilizerId == "fert_quality" ? 0.25 : 0.0));

            if (roll < goldChance)
            {
                return CropQuality.Gold;
            }
            if (roll < goldChance + silverChance)
            {
                return CropQuality.Silver;
            }
            return CropQuality.Normal;
        }

        public static string GetCropItemIdForQuality(string baseCropId, CropQuality quality)
        {
            string normalized = GetBaseCropItemId(baseCropId);
            if (string.IsNullOrEmpty(normalized)) return string.Empty;
            switch (quality)
            {
                case CropQuality.Silver: return normalized + "_silver";
                case CropQuality.Gold: return normalized + "_gold";
                default: return normalized;
            }
        }

        public static string GetBaseCropItemId(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return string.Empty;
            if (GameCatalog.Items.TryGetValue(itemId, out var def) && !string.IsNullOrEmpty(def.BaseCropItemId))
            {
                return def.BaseCropItemId;
            }
            if (itemId.EndsWith("_silver", StringComparison.Ordinal))
            {
                return itemId.Substring(0, itemId.Length - "_silver".Length);
            }
            if (itemId.EndsWith("_gold", StringComparison.Ordinal))
            {
                return itemId.Substring(0, itemId.Length - "_gold".Length);
            }
            return itemId;
        }

        public static long ComputeSellValue(string itemId, int quantity)
        {
            if (quantity <= 0 || string.IsNullOrEmpty(itemId)) return 0;
            if (!GameCatalog.Items.TryGetValue(itemId, out var def) || def.SellPrice <= 0) return 0;
            return (long)def.SellPrice * quantity;
        }

        public static bool IsWithinSprinklerRange(int sprinklerX, int sprinklerY, int plotX, int plotY)
        {
            return System.Math.Abs(sprinklerX - plotX) <= 1 && System.Math.Abs(sprinklerY - plotY) <= 1;
        }

        public static List<VillageOrderDto> GenerateDailyOrders(Guid ownerId, int farmDay)
        {
            int day = System.Math.Max(1, farmDay);
            int seed = ownerId.GetHashCode() ^ (day * 397);

            int easyIdx = System.Math.Abs(seed) % 4;
            string easyCrop = easyIdx switch
            {
                0 => "crop_wheat",
                1 => "crop_herb",
                2 => "crop_fiber",
                _ => "crop_carrot"
            };

            int midIdx = System.Math.Abs(seed >> 3) % 3;
            var midReq = midIdx switch
            {
                0 => new OrderRequirementDto { ItemId = "crop_strawberry", Quantity = 4 },
                1 => new OrderRequirementDto { ItemId = "crop_carrot", Quantity = 4 },
                _ => new OrderRequirementDto { ItemId = "fish_river", Quantity = 2 }
            };

            int hardIdx = System.Math.Abs(seed >> 6) % 4;
            List<OrderRequirementDto> hardReqs = hardIdx switch
            {
                0 => new List<OrderRequirementDto>
                {
                    new OrderRequirementDto { ItemId = "crop_pumpkin", Quantity = 2 },
                    new OrderRequirementDto { ItemId = "food_berry_jam", Quantity = 1 }
                },
                1 => new List<OrderRequirementDto>
                {
                    new OrderRequirementDto { ItemId = "crop_sunflower", Quantity = 2 },
                    new OrderRequirementDto { ItemId = "food_hearty_stew", Quantity = 1 }
                },
                2 => new List<OrderRequirementDto>
                {
                    new OrderRequirementDto { ItemId = "food_pumpkin_pie", Quantity = 1 },
                    new OrderRequirementDto { ItemId = "crop_strawberry", Quantity = 3 }
                },
                _ => new List<OrderRequirementDto>
                {
                    new OrderRequirementDto { ItemId = "crop_sunflower", Quantity = 2 },
                    new OrderRequirementDto { ItemId = "fish_abyssal", Quantity = 1 }
                }
            };

            return new List<VillageOrderDto>
            {
                new VillageOrderDto
                {
                    OrderId = $"day{day}_order1",
                    TitleKey = "ui.order_title_harvest",
                    GoldReward = 140,
                    XpReward = 35,
                    Requirements = new List<OrderRequirementDto>
                    {
                        new OrderRequirementDto { ItemId = easyCrop, Quantity = 4 }
                    }
                },
                new VillageOrderDto
                {
                    OrderId = $"day{day}_order2",
                    TitleKey = "ui.order_title_market",
                    GoldReward = 260,
                    XpReward = 60,
                    Requirements = new List<OrderRequirementDto>
                    {
                        midReq,
                        new OrderRequirementDto { ItemId = "crop_wheat", Quantity = 3 }
                    }
                },
                new VillageOrderDto
                {
                    OrderId = $"day{day}_order3",
                    TitleKey = "ui.order_title_festival",
                    GoldReward = 450,
                    XpReward = 100,
                    Requirements = hardReqs
                }
            };
        }

        public static void EvaluateMilestones(
            FarmProgressDto progress,
            int farmingLevel,
            int totalLifeSkillLevels,
            bool hasGloryMonument,
            DateTime utcNow)
        {
            if (progress == null) return;
            if (progress.HarvestedBaseCropIds == null) progress.HarvestedBaseCropIds = new List<string>();
            if (progress.CompletedOrderIdsToday == null) progress.CompletedOrderIdsToday = new List<string>();
            if (progress.Almanac == null) progress.Almanac = new List<CropAlmanacEntryDto>();
            progress.TotalMutationsDiscoveredCount = CountTotalDiscoveredMutations(progress.Almanac);

            progress.MilestoneMasteryDone = farmingLevel >= RequiredFarmingLevelForEnding || totalLifeSkillLevels >= RequiredTotalLifeLevelsForEnding;
            progress.MilestoneOrdersDone = progress.CompletedOrdersCount >= RequiredOrdersForEnding;

            int uniqueCount = 0;
            for (int i = 0; i < EndingCollectionCropIds.Length; i++)
            {
                if (progress.HarvestedBaseCropIds.Contains(EndingCollectionCropIds[i]))
                {
                    uniqueCount++;
                }
            }
            progress.MilestoneCollectionDone = uniqueCount >= EndingCollectionCropIds.Length && progress.GoldenCropsHarvested >= 1;
            progress.MilestoneMonumentDone = hasGloryMonument;

            if (progress.MilestoneMasteryDone
                && progress.MilestoneOrdersDone
                && progress.MilestoneCollectionDone
                && progress.MilestoneMonumentDone)
            {
                progress.FarmEndingCompleted = true;
                if (!progress.FarmEndingCompletedAtUtc.HasValue)
                {
                    progress.FarmEndingCompletedAtUtc = utcNow.Kind == DateTimeKind.Utc
                        ? utcNow
                        : DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
                }
            }
        }
    }
}

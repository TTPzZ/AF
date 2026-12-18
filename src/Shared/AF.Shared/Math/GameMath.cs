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
        public const float GreatswordChargeThresholdSec = 0.70f;
        public const float GreatswordChargeDamageMultiplier = 1.95f;
        public const float GreatswordChargeStaminaCost = 32f;
        public const float ArmorMitigationFactor = 0.65f;
        public const int SoftcoreDurabilityLoss = 10;
        public const float CoopBossHpScalePerExtraPlayer = 0.55f;

        public static float ComputeCoopBossMaxHp(float baseMaxHp, int playerCount)
        {
            int clamped = System.Math.Max(1, System.Math.Min(4, playerCount));
            return baseMaxHp * (1.0f + (clamped - 1) * CoopBossHpScalePerExtraPlayer);
        }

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
                        AttackLockSec = 0.24f,
                        AttackCooldownSec = 0.68f,
                        ComboResetSec = 1.25f,
                        Range = 3.6f,
                        ArcDegrees = 155f,
                        LungeSpeed = 3.6f,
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
                        AttackCooldownSec = 0.36f,
                        ComboResetSec = 1.35f,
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
                        AttackCooldownSec = 0.42f,
                        ComboResetSec = 1.15f,
                        Range = 2.8f,
                        ArcDegrees = 120f,
                        LungeSpeed = 4.2f,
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

            float atkF = gear.AttackBonus;
            float defF = gear.DefenseBonus;

            int enh = System.Math.Max(0, gear.EnhancementLevel);
            if (enh > 0)
            {
                if (atkF > 0f) atkF = atkF * (1f + enh * 0.12f) + enh * 2f;
                if (defF > 0f) defF = defF * (1f + enh * 0.12f) + enh;
            }

            if (gear.GreatSuccessBonusPercent > 0)
            {
                float greatMult = 1f + gear.GreatSuccessBonusPercent / 100f;
                atkF *= greatMult;
                defF *= greatMult;
            }

            if (gear.FailurePenaltyPercent > 0)
            {
                float penMult = System.Math.Max(0.50f, 1f - gear.FailurePenaltyPercent / 100f);
                atkF *= penMult;
                defF *= penMult;
            }

            if (gear.SocketedGemIds != null)
            {
                for (int i = 0; i < gear.SocketedGemIds.Count; i++)
                {
                    string gid = gear.SocketedGemIds[i];
                    if (gid == "gem_ruby") atkF += 10f;
                    else if (gid == "gem_emerald") defF += 8f;
                }
            }

            if (gear.RuneId == "rune_iron_bulwark")
            {
                defF += 14f;
            }

            int atk = gear.AttackBonus > 0 || atkF > 0.5f ? (int)System.Math.Round(atkF) : 0;
            int def = gear.DefenseBonus > 0 || defF > 0.5f ? (int)System.Math.Round(defF) : 0;

            if (gear.Durability > 0)
            {
                return (atk, def);
            }

            int brokenAtk = atk > 0 ? System.Math.Max(1, atk / 2) : 0;
            int brokenDef = def > 0 ? System.Math.Max(1, def / 2) : 0;
            return (brokenAtk, brokenDef);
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

        public const int MaxFishingRank = 5;
        public const int MaxAquariumSlots = 6;
        public const FishMutationFlags AllFishMutationMask =
            FishMutationFlags.Giant | FishMutationFlags.Crystal | FishMutationFlags.Moonlit | FishMutationFlags.Golden;

        public static readonly string[] AllFishSpeciesIds =
        {
            "fish_river",
            "fish_sun_perch",
            "fish_mud_catfish",
            "fish_silver_dace",
            "fish_abyssal",
            "fish_rain_carp",
            "fish_jade_snapper",
            "fish_lantern_fish",
            "fish_golden_koi",
            "fish_storm_marlin",
            "fish_moon_stingray",
            "fish_crystal_arowana",
            "fish_phoenix_betta",
            "fish_leviathan_king"
        };

        public static FishingProgressDto EnsureNormalizedProgress(FishingProgressDto progress)
        {
            progress ??= new FishingProgressDto();
            if (progress.FishingRank < 1) progress.FishingRank = 1;
            if (progress.FishingRank > MaxFishingRank) progress.FishingRank = MaxFishingRank;
            if (progress.OwnedRodTiers == null) progress.OwnedRodTiers = new List<FishingRodTier>();
            if (!progress.OwnedRodTiers.Contains(FishingRodTier.Bamboo))
            {
                progress.OwnedRodTiers.Add(FishingRodTier.Bamboo);
            }
            if (!progress.OwnedRodTiers.Contains(progress.EquippedRodTier))
            {
                progress.EquippedRodTier = FishingRodTier.Bamboo;
            }
            progress.EquippedBaitId ??= string.Empty;
            progress.Almanac ??= new List<FishAlmanacEntryDto>();
            progress.CaughtFish ??= new List<CaughtFishInstanceDto>();
            progress.ClaimedAlmanacMilestones ??= new List<int>();
            return progress;
        }

        public static (int RequiredLevel, int RequiredCatches, int RequiredSpecies, int RequiredMutationsOrRecords, int GoldCost) GetFishingRankRequirements(int targetRank)
        {
            return targetRank switch
            {
                2 => (2, 6, 3, 1, 180),
                3 => (4, 15, 6, 3, 550),
                4 => (6, 28, 9, 6, 1300),
                5 => (8, 45, 12, 10, 2800),
                _ => (1, 0, 0, 0, 0)
            };
        }

        public static int CountDiscoveredFishMutations(IEnumerable<FishAlmanacEntryDto> almanac)
        {
            int total = 0;
            if (almanac == null) return 0;
            foreach (var entry in almanac)
            {
                if (entry == null) continue;
                int mask = (int)(entry.DiscoveredMutations & AllFishMutationMask);
                while (mask != 0)
                {
                    total += mask & 1;
                    mask >>= 1;
                }
            }
            return total;
        }

        public static bool CanFishingRankUp(
            int currentRank,
            int fishingLevel,
            int totalCaught,
            int discoveredSpecies,
            int mutationsAndRecords,
            long playerGold)
        {
            if (currentRank < 1 || currentRank >= MaxFishingRank) return false;
            var req = GetFishingRankRequirements(currentRank + 1);
            return fishingLevel >= req.RequiredLevel
                   && totalCaught >= req.RequiredCatches
                   && discoveredSpecies >= req.RequiredSpecies
                   && mutationsAndRecords >= req.RequiredMutationsOrRecords
                   && playerGold >= req.GoldCost;
        }

        public static bool IsSpeciesEligible(
            FishSpeciesDefinition spec,
            FishingRodTier rodTier,
            FishingCastZone zone,
            HomesteadWeather weather,
            bool isNight,
            int fishingRank,
            string baitId)
        {
            if (spec == null) return false;
            bool highRodBypass = (int)rodTier >= (int)FishingRodTier.SeaGodLegendary || baitId == "bait_seagod_aura";
            if ((int)rodTier < (int)spec.RequiredRodTier && zone != FishingCastZone.Whirlpool && fishingRank < 5)
            {
                return false;
            }

            if (spec.WeatherWindow == FishWeatherWindow.SunnyOnly && weather != HomesteadWeather.Sunny && !(zone == FishingCastZone.Whirlpool && highRodBypass))
            {
                return false;
            }
            if (spec.WeatherWindow == FishWeatherWindow.RainyOnly && weather != HomesteadWeather.Rainy && !(zone == FishingCastZone.Whirlpool && highRodBypass))
            {
                return false;
            }
            if (spec.TimeWindow == FishTimeWindow.DayOnly && isNight && !(zone == FishingCastZone.Whirlpool && highRodBypass))
            {
                return false;
            }
            if (spec.TimeWindow == FishTimeWindow.NightOnly && !isNight && !(zone == FishingCastZone.Whirlpool && highRodBypass))
            {
                return false;
            }
            if (spec.Rarity == FishRarity.Legendary && zone == FishingCastZone.Shallow && !highRodBypass)
            {
                return false;
            }

            return true;
        }

        public static FishSpeciesDefinition RollFishSpecies(
            FishingRodTier rodTier,
            string baitId,
            FishingCastZone zone,
            HomesteadWeather weather,
            bool isNight,
            int fishingRank,
            Func<double> rng)
        {
            GameCatalog.FishingRods.TryGetValue(rodTier, out var rod);
            FishingBaitDefinition bait = null;
            if (!string.IsNullOrEmpty(baitId))
            {
                GameCatalog.FishingBaits.TryGetValue(baitId, out bait);
            }

            var candidates = new List<(FishSpeciesDefinition Spec, double Weight)>();
            double totalWeight = 0.0;

            foreach (var kv in GameCatalog.FishSpecies)
            {
                var spec = kv.Value;
                if (!IsSpeciesEligible(spec, rodTier, zone, weather, isNight, fishingRank, baitId))
                {
                    continue;
                }

                double w = spec.Rarity switch
                {
                    FishRarity.Common => 100.0,
                    FishRarity.Rare => 38.0 + (rod != null ? rod.RareBonus * 140.0 : 0.0) + (bait != null ? bait.RareBonus * 160.0 : 0.0),
                    FishRarity.Epic => 14.0 + (rod != null ? rod.RareBonus * 90.0 : 0.0) + (bait != null ? bait.EpicLegendaryBonus * 120.0 : 0.0),
                    FishRarity.Legendary => 4.5 + (rod != null ? rod.RareBonus * 55.0 : 0.0) + (bait != null ? bait.EpicLegendaryBonus * 95.0 : 0.0),
                    _ => 50.0
                };

                if (zone == FishingCastZone.Deep)
                {
                    if (spec.Rarity == FishRarity.Rare) w *= 1.35;
                    else if (spec.Rarity == FishRarity.Epic) w *= 1.65;
                    else if (spec.Rarity == FishRarity.Legendary) w *= 1.45;
                }
                else if (zone == FishingCastZone.Whirlpool)
                {
                    if (spec.Rarity == FishRarity.Common) w *= 0.35;
                    else if (spec.Rarity == FishRarity.Rare) w *= 1.65;
                    else if (spec.Rarity == FishRarity.Epic) w *= 2.60;
                    else if (spec.Rarity == FishRarity.Legendary) w *= 4.20;
                }

                if (spec.PreferredZone == zone) w *= 1.25;
                if (spec.WeatherWindow != FishWeatherWindow.Any) w *= 1.25;
                if (spec.TimeWindow != FishTimeWindow.Any) w *= 1.20;

                candidates.Add((spec, w));
                totalWeight += w;
            }

            if (candidates.Count == 0 || totalWeight <= 0.0)
            {
                return GameCatalog.FishSpecies["fish_river"];
            }

            double roll = rng() * totalWeight;
            double acc = 0.0;
            for (int i = 0; i < candidates.Count; i++)
            {
                acc += candidates[i].Weight;
                if (roll <= acc)
                {
                    return candidates[i].Spec;
                }
            }

            return candidates[candidates.Count - 1].Spec;
        }

        public static (float LengthCm, float WeightKg) RollFishMeasurements(
            FishSpeciesDefinition spec,
            string baitId,
            float castPower,
            FishMutationFlags mutations,
            Func<double> rng)
        {
            if (spec == null) return (30f, 1.0f);

            double sizeBoost = (baitId == "bait_herb_worm" ? 0.16 : (baitId == "bait_seagod_aura" ? 0.22 : 0.0))
                               + System.Math.Max(0f, System.Math.Min(1f, castPower)) * 0.14;
            double t = System.Math.Min(1.0, rng() * 0.85 + sizeBoost);
            float length = spec.MinLengthCm + (float)((spec.MaxLengthCm - spec.MinLengthCm) * t);
            if ((mutations & FishMutationFlags.Giant) != 0)
            {
                length *= 1.45f;
            }

            float mid = (spec.MinLengthCm + spec.MaxLengthCm) * 0.5f;
            float ratio = mid > 0.1f ? length / mid : 1.0f;
            float weight = spec.BaseWeightKg * ratio * ratio;

            length = (float)System.Math.Round(length, 1);
            weight = (float)System.Math.Round(System.Math.Max(0.1f, weight), 2);
            return (length, weight);
        }

        public static FishMutationFlags RollFishMutations(
            FishingRodTier rodTier,
            string baitId,
            FishingCastZone zone,
            HomesteadWeather weather,
            bool isNight,
            float reelQuality,
            Func<double> rng,
            int catchStreak = 0)
        {
            GameCatalog.FishingRods.TryGetValue(rodTier, out var rod);
            FishingBaitDefinition bait = null;
            if (!string.IsNullOrEmpty(baitId))
            {
                GameCatalog.FishingBaits.TryGetValue(baitId, out bait);
            }

            int clampedStreak = System.Math.Max(0, System.Math.Min(10, catchStreak));
            double baseBonus = (rod != null ? rod.MutationBonus : 0.0)
                               + (bait != null ? bait.MutationBonus : 0.0)
                               + (zone == FishingCastZone.Whirlpool ? 0.14 : (zone == FishingCastZone.Deep ? 0.05 : 0.0))
                               + (reelQuality >= 0.85f ? 0.08 : 0.0)
                               + clampedStreak * 0.025;

            FishMutationFlags result = FishMutationFlags.None;
            if (rng() < 0.08 + baseBonus * 0.70) result |= FishMutationFlags.Giant;
            if (rng() < (weather == HomesteadWeather.Rainy ? 0.14 : 0.05) + baseBonus * 0.65) result |= FishMutationFlags.Crystal;
            if (rng() < (isNight ? 0.16 : 0.04) + baseBonus * 0.65) result |= FishMutationFlags.Moonlit;
            if (rng() < 0.035 + baseBonus * 0.50) result |= FishMutationFlags.Golden;
            return result;
        }

        public static long ComputeFishSellPrice(
            FishSpeciesDefinition spec,
            float lengthCm,
            FishMutationFlags mutations,
            bool isRecord)
        {
            if (spec == null) return 30;
            double mult = 1.0;
            if ((mutations & FishMutationFlags.Giant) != 0) mult *= 2.2;
            if ((mutations & FishMutationFlags.Crystal) != 0) mult *= 2.8;
            if ((mutations & FishMutationFlags.Moonlit) != 0) mult *= 3.2;
            if ((mutations & FishMutationFlags.Golden) != 0) mult *= 4.0;
            if (isRecord) mult *= 1.25;

            double sizeScale = spec.MaxLengthCm > 0f ? System.Math.Max(0.85, lengthCm / ((spec.MinLengthCm + spec.MaxLengthCm) * 0.5f)) : 1.0;
            return System.Math.Max(1L, (long)System.Math.Round(spec.BaseSellPrice * sizeScale * mult));
        }

        public static float ComputeTreasureChance(FishingRodTier rodTier, string baitId, FishingCastZone zone)
        {
            GameCatalog.FishingRods.TryGetValue(rodTier, out var rod);
            FishingBaitDefinition bait = null;
            if (!string.IsNullOrEmpty(baitId)) GameCatalog.FishingBaits.TryGetValue(baitId, out bait);

            float chance = 0.14f
                           + (rod != null ? rod.TreasureBonus : 0f)
                           + (bait != null ? bait.TreasureBonus : 0f)
                           + (zone == FishingCastZone.Whirlpool ? 0.18f : (zone == FishingCastZone.Deep ? 0.07f : 0f));
            return System.Math.Min(0.75f, chance);
        }

        public static (int MaxHpBonus, float StaminaRegenBonus, long DailyGold) ComputeAquariumPassiveBuffs(IEnumerable<CaughtFishInstanceDto> fishList)
        {
            int hp = 0;
            float stamRegen = 0f;
            long dailyGold = 0;
            if (fishList == null) return (0, 0f, 0L);

            int count = 0;
            foreach (var fish in fishList)
            {
                if (fish == null || !fish.IsInAquarium) continue;
                count++;
                if (count > MaxAquariumSlots) break;

                GameCatalog.FishSpecies.TryGetValue(fish.SpeciesId, out var spec);
                FishRarity rarity = spec != null ? spec.Rarity : FishRarity.Common;
                int mutCount = 0;
                int m = (int)(fish.Mutations & AllFishMutationMask);
                while (m != 0) { mutCount += m & 1; m >>= 1; }

                hp += rarity switch
                {
                    FishRarity.Legendary => 14,
                    FishRarity.Epic => 10,
                    FishRarity.Rare => 6,
                    _ => 3
                } + mutCount * 3;

                stamRegen += rarity switch
                {
                    FishRarity.Legendary => 0.06f,
                    FishRarity.Epic => 0.04f,
                    FishRarity.Rare => 0.025f,
                    _ => 0.015f
                } + mutCount * 0.01f;

                long baseDaily = rarity switch
                {
                    FishRarity.Legendary => 160,
                    FishRarity.Epic => 95,
                    FishRarity.Rare => 50,
                    _ => 25
                };
                dailyGold += baseDaily + mutCount * 35L;
            }

            return (hp, (float)System.Math.Round(stamRegen, 3), dailyGold);
        }

        public static (int MilestoneIndex, int RequiredSpecies, int GoldReward, string BonusItemId, int BonusQty, FishingRodTier? UnlocksRod)[] GetAlmanacMilestones()
        {
            return new (int, int, int, string, int, FishingRodTier?)[]
            {
                (0, 4, 400, "bait_crystal_dust", 5, null),
                (1, 8, 1200, "bait_seagod_aura", 5, null),
                (2, 12, 2500, "item_mystery_seed_pouch", 2, FishingRodTier.SeaGodLegendary)
            };
        }

        public static int ComputeFishingV2Xp(FishSpeciesDefinition spec, FishMutationFlags mutations, float biteAcc, float reelQuality, bool isRecord, int catchStreak = 0)
        {
            int xp = spec != null ? spec.BaseXp : 15;
            if (mutations != FishMutationFlags.None) xp = (int)System.Math.Round(xp * 1.45);
            if (isRecord) xp += 20;
            if (biteAcc >= 0.8f) xp += 10;
            if (reelQuality >= 0.85f) xp += 12;
            int clampedStreak = System.Math.Max(0, System.Math.Min(10, catchStreak));
            if (clampedStreak > 0)
            {
                xp = (int)System.Math.Round(xp * (1.0 + clampedStreak * 0.10));
            }
            return xp;
        }
    }

    public static class MiningMath
    {
        public const int NodeMaxHits = 3;
        public const float NodeRespawnSeconds = 12f;

        public static readonly string[] AllMineralAlmanacIds =
        {
            "ore_coal", "ore_iron", "ore_gold", "ore_mythril", "ore_ancient_crystal",
            "geode_rough", "geode_crystal",
            "gem_ruby", "gem_sapphire", "gem_emerald", "gem_topaz",
            "gem_obsidian", "gem_aquamarine", "gem_amber", "gem_citrine"
        };

        public static float ComputeRareOreChance(int miningLevel)
        {
            return System.Math.Min(0.65f, 0.08f + System.Math.Max(0, miningLevel - 1) * 0.03f);
        }

        public static PickaxeTier GetRequiredPickaxeForOre(string oreItemId)
        {
            switch (oreItemId)
            {
                case "ore_gold":
                    return PickaxeTier.Iron;
                case "ore_mythril":
                case "geode_rough":
                    return PickaxeTier.Gold;
                case "ore_ancient_crystal":
                case "geode_crystal":
                    return PickaxeTier.Mythril;
                default:
                    return PickaxeTier.Wood;
            }
        }

        public static int GetBaseNodeHp(string oreItemId)
        {
            switch (oreItemId)
            {
                case "ore_gold": return 4;
                case "ore_mythril":
                case "geode_rough": return 5;
                case "ore_ancient_crystal":
                case "geode_crystal": return 7;
                default: return NodeMaxHits;
            }
        }

        public static int GetNodeMaxHits(string oreItemId, PickaxeTier pickaxe)
        {
            int dmg = GameCatalog.Pickaxes.TryGetValue(pickaxe, out var def) ? System.Math.Max(1, def.MineDamage) : 1;
            int baseHp = GetBaseNodeHp(oreItemId);
            return System.Math.Max(1, (baseHp + dmg - 1) / dmg);
        }

        public static int GetStrikeDamage(PickaxeTier pickaxe, bool hitSweetSpot)
        {
            int dmg = GameCatalog.Pickaxes.TryGetValue(pickaxe, out var def) ? System.Math.Max(1, def.MineDamage) : 1;
            return hitSweetSpot ? dmg * 2 : dmg;
        }

        public static (int RequiredNodes, int RequiredSweetSpots, int RequiredGeodes, int RequiredMinerals, PickaxeTier RequiredPickaxe) GetMiningRankRequirements(int currentRank)
        {
            switch (currentRank)
            {
                case 1: return (4, 2, 0, 2, PickaxeTier.Wood);
                case 2: return (10, 5, 1, 5, PickaxeTier.Iron);
                case 3: return (18, 9, 3, 9, PickaxeTier.Gold);
                case 4: return (30, 15, 6, 12, PickaxeTier.Mythril);
                default: return (int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue, PickaxeTier.Void);
            }
        }

        public static bool CanMiningRankUp(MiningBlacksmithProgressDto p)
        {
            if (p == null || p.MiningRank >= 5) return false;
            var req = GetMiningRankRequirements(p.MiningRank);
            int minerals = p.DiscoveredMineralIds != null ? p.DiscoveredMineralIds.Count : 0;
            return p.TotalNodesMined >= req.RequiredNodes
                && p.TotalSweetSpotHits >= req.RequiredSweetSpots
                && p.TotalGeodesCracked >= req.RequiredGeodes
                && minerals >= req.RequiredMinerals
                && p.EquippedPickaxeTier >= req.RequiredPickaxe;
        }

        public static (string GemItemId, string BonusItemId, int BonusQuantity) RollGeodeLoot(
            string geodeItemId,
            float hammerAccuracy,
            Func<double> rng)
        {
            string[] commonCombatGems = { "gem_ruby", "gem_sapphire", "gem_emerald", "gem_aquamarine", "gem_amber", "gem_citrine" };
            string[] rareGems = { "gem_topaz", "gem_obsidian" };
            bool isCrystal = geodeItemId == "geode_crystal";
            double rareChance = (isCrystal ? 0.45 : 0.20) + System.Math.Max(0f, System.Math.Min(1f, hammerAccuracy)) * 0.15;

            string gemId = rng() < rareChance
                ? rareGems[System.Math.Min(rareGems.Length - 1, (int)(rng() * rareGems.Length))]
                : commonCombatGems[System.Math.Min(commonCombatGems.Length - 1, (int)(rng() * commonCombatGems.Length))];

            string bonusId = string.Empty;
            int bonusQty = 0;
            if (isCrystal)
            {
                if (rng() < 0.35 + hammerAccuracy * 0.15)
                {
                    bonusId = "mat_legendary_blank";
                    bonusQty = 1;
                }
                else
                {
                    bonusId = "ore_ancient_crystal";
                    bonusQty = rng() < 0.5 ? 2 : 1;
                }
            }
            else if (rng() < 0.30 + hammerAccuracy * 0.15)
            {
                bonusId = "ore_ancient_crystal";
                bonusQty = 1;
            }

            return (gemId, bonusId, bonusQty);
        }

        public static (int MilestoneIndex, int RequiredMinerals, int GoldReward, string BonusItemId, int BonusQty)[] GetMineralMilestones()
        {
            return new (int, int, int, string, int)[]
            {
                (0, 4, 350, "charm_forge_protection", 2),
                (1, 9, 950, "charm_forge_protection", 3),
                (2, 15, 2200, "mat_legendary_blank", 1)
            };
        }

        public static (string DroppedRuneId, string DroppedWeaponId) RollMonsterLoot(
            bool isBoss,
            bool isNightmare,
            Func<double> rng)
        {
            string[] runes =
            {
                "rune_lifesteal",
                "rune_crit_surge",
                "rune_stamina_siphon",
                "rune_charged_mastery",
                "rune_parry_execution",
                "rune_iron_bulwark"
            };
            string[] weapons =
            {
                "equip_iron_blade",
                "equip_hunter_bow",
                "equip_golden_blade",
                "equip_sentinel_greatsword",
                "equip_arcane_staff"
            };

            double runeChance = isBoss ? 1.0 : 0.45;
            double weaponChance = isBoss ? (isNightmare ? 0.65 : 0.35) : 0.20;

            string runeId = rng() < runeChance
                ? runes[System.Math.Min(runes.Length - 1, (int)(rng() * runes.Length))]
                : string.Empty;

            string weaponId = rng() < weaponChance
                ? weapons[System.Math.Min(weapons.Length - 1, (int)(rng() * weapons.Length))]
                : string.Empty;

            if (!string.IsNullOrEmpty(weaponId) && string.IsNullOrEmpty(runeId))
            {
                runeId = runes[System.Math.Min(runes.Length - 1, (int)(rng() * runes.Length))];
            }

            return (runeId, weaponId);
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

    public class EquipmentCombatAggregates
    {
        public int ExtraMaxHp { get; set; }
        public int ExtraMaxStamina { get; set; }
        public float ParryWindowBonus { get; set; }
        public float ChargedDamageBonus { get; set; }
        public float CritChanceBonus { get; set; }
        public float CritDamageBonus { get; set; }
        public float LifestealPercent { get; set; }
        public float StaminaOnHit { get; set; }
        public float DamageReductionPercent { get; set; }
        public float RiposteDamageBonus { get; set; }
        public float FishingLuckBonus { get; set; }
        public float FarmMutationBonus { get; set; }
        public float FarmYieldBonus { get; set; }
        public float MiningDropBonus { get; set; }
    }

    public static class BlacksmithMath
    {
        public const int MaxEnhancementLevel = 10;
        public const int MaxGemSlots = 2;
        public const int MaxUnprotectedFailsBeforeShatter = 3;
        public const int FailStatPenaltyPercent = 5;
        public const int RequiredOverLevelCountForRankUp = 3;

        public static int GetSameLevelTargetForRank(int blacksmithRank)
        {
            return System.Math.Max(1, System.Math.Min(5, blacksmithRank)) * 2;
        }

        public static int GetRequiredPointsForNextRank(int currentRank)
        {
            switch (currentRank)
            {
                case 1: return 20;
                case 2: return 30;
                case 3: return 40;
                case 4: return 50;
                default: return int.MaxValue;
            }
        }

        public static float ComputeBaseEnhanceSuccessChance(int blacksmithRank, int targetEnhancementLevel)
        {
            int sameTarget = GetSameLevelTargetForRank(blacksmithRank);
            int delta = targetEnhancementLevel - sameTarget;

            if (delta <= -2) return 1.0f;
            if (delta == -1) return 0.75f;
            if (delta == 0) return 0.50f;
            return 0.50f / (float)System.Math.Pow(2.0, delta);
        }

        public static float ComputeHammerSuccessBonus(float hammerAccuracy)
        {
            float acc = System.Math.Max(0f, System.Math.Min(1f, hammerAccuracy));
            return 0.05f + 0.10f * acc;
        }

        public static float ComputeTotalEnhanceSuccessChance(int blacksmithRank, int targetEnhancementLevel, float hammerAccuracy)
        {
            float baseChance = ComputeBaseEnhanceSuccessChance(blacksmithRank, targetEnhancementLevel);
            if (baseChance >= 1.0f) return 1.0f;
            return System.Math.Min(0.98f, baseChance + ComputeHammerSuccessBonus(hammerAccuracy));
        }

        public static float ComputeGreatSuccessChance(int blacksmithRank, float hammerAccuracy)
        {
            float acc = System.Math.Max(0f, System.Math.Min(1f, hammerAccuracy));
            return System.Math.Min(0.45f, 0.08f + System.Math.Max(0, blacksmithRank - 1) * 0.02f + acc * 0.12f);
        }

        public static int RollGreatSuccessBonusPercent(float hammerAccuracy, Func<double> rng)
        {
            float acc = System.Math.Max(0f, System.Math.Min(1f, hammerAccuracy));
            int minBonus = acc >= 0.80f ? 15 : 10;
            int span = 25 - minBonus + 1;
            int offset = System.Math.Min(span - 1, (int)(rng() * span));
            return minBonus + offset;
        }

        public static int ComputeRankProgressPoints(int blacksmithRank, int targetEnhancementLevel)
        {
            int sameTarget = GetSameLevelTargetForRank(blacksmithRank);
            int delta = targetEnhancementLevel - sameTarget;
            if (delta < 0) return 0;
            return 1 << System.Math.Min(6, delta);
        }

        public static bool IsOverLevelEnhancement(int blacksmithRank, int targetEnhancementLevel)
        {
            return targetEnhancementLevel > GetSameLevelTargetForRank(blacksmithRank);
        }

        public static bool CanBlacksmithRankUp(MiningBlacksmithProgressDto p)
        {
            if (p == null || p.BlacksmithRank >= 5) return false;
            int reqPts = GetRequiredPointsForNextRank(p.BlacksmithRank);
            return p.RankEnhancePoints >= reqPts && p.RankOverLevelSuccesses >= RequiredOverLevelCountForRankUp;
        }

        public static (QualityTier Tier, int AttackBonus, int DefenseBonus, int MaxDurability, bool WasGreatSuccess, int GreatBonusPercent) ComputeForgedStatsV2(
            ItemDefinition item,
            int blacksmithLevel,
            int blacksmithRank,
            float hammerAccuracy,
            Func<double> rng)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            int effectiveLevel = blacksmithLevel + (hammerAccuracy >= 0.85f ? 3 : (hammerAccuracy >= 0.60f ? 1 : 0));
            var baseStats = CraftingMath.ComputeCraftedStats(item, effectiveLevel);

            bool great = rng() < ComputeGreatSuccessChance(blacksmithRank, hammerAccuracy);
            int greatPct = great ? RollGreatSuccessBonusPercent(hammerAccuracy, rng) : 0;
            return (baseStats.Tier, baseStats.AttackBonus, baseStats.DefenseBonus, baseStats.MaxDurability, great, greatPct);
        }

        public static (int GoldCost, string OreItemId, int OreQuantity) ComputeEnhanceCost(int targetLevel)
        {
            int lvl = System.Math.Max(1, System.Math.Min(MaxEnhancementLevel, targetLevel));
            int gold = 70 * lvl;
            if (lvl <= 3) return (gold, "ore_iron", 2 + lvl);
            if (lvl <= 6) return (gold + 80, "ore_gold", 1 + (lvl - 3));
            if (lvl <= 8) return (gold + 220, "ore_mythril", 1 + (lvl - 6));
            return (gold + 450, "ore_ancient_crystal", 1 + (lvl - 8));
        }

        public static (int GoldCost, string OreItemId, int OreQuantity) ComputeRepairCost(EquipmentInstanceDto eq)
        {
            if (eq == null) return (0, "ore_iron", 1);
            int missing = System.Math.Max(0, eq.MaxDurability - eq.Durability);
            if (missing == 0) return (0, "ore_iron", 0);
            int gold = System.Math.Max(25, missing * 2);
            return (gold, "ore_iron", System.Math.Max(1, missing / 35));
        }

        public static (long GoldReward, List<InventoryStackDto> SalvagedMaterials) ComputeDismantleYield(EquipmentInstanceDto eq)
        {
            var mats = new List<InventoryStackDto>();
            if (eq == null) return (0, mats);

            long gold = 45 + eq.EnhancementLevel * 40 + (int)eq.QualityTier * 30;
            mats.Add(new InventoryStackDto { ItemId = "ore_iron", Quantity = 2 + eq.EnhancementLevel });
            if (eq.EnhancementLevel >= 4)
            {
                mats.Add(new InventoryStackDto { ItemId = "ore_gold", Quantity = 1 + (eq.EnhancementLevel - 3) / 2 });
            }
            if (eq.EnhancementLevel >= 7)
            {
                mats.Add(new InventoryStackDto { ItemId = "ore_mythril", Quantity = 1 + (eq.EnhancementLevel - 6) / 2 });
            }
            return (gold, mats);
        }

        public static EquipmentCombatAggregates ComputeEquippedGearAggregates(IEnumerable<EquipmentInstanceDto> equippedGear)
        {
            var agg = new EquipmentCombatAggregates();
            if (equippedGear == null) return agg;

            foreach (var gear in equippedGear)
            {
                if (gear == null || !gear.IsEquipped) continue;

                if (gear.SocketedGemIds != null)
                {
                    for (int i = 0; i < gear.SocketedGemIds.Count; i++)
                    {
                        string gemId = gear.SocketedGemIds[i];
                        if (string.IsNullOrEmpty(gemId) || !GameCatalog.Gems.TryGetValue(gemId, out var g)) continue;
                        switch (g.StatKind)
                        {
                            case GemStatKind.HpAndDefense:
                                agg.ExtraMaxHp += (int)System.Math.Round(g.PrimaryValue);
                                break;
                            case GemStatKind.StaminaAndCharged:
                                agg.ExtraMaxStamina += (int)System.Math.Round(g.PrimaryValue);
                                agg.ChargedDamageBonus += g.SecondaryValue;
                                break;
                            case GemStatKind.ParryWindow:
                                agg.ParryWindowBonus += g.PrimaryValue;
                                break;
                            case GemStatKind.CritChance:
                                agg.CritChanceBonus += g.PrimaryValue;
                                agg.CritDamageBonus += g.SecondaryValue;
                                break;
                            case GemStatKind.FishingLuck:
                                agg.FishingLuckBonus += g.PrimaryValue;
                                break;
                            case GemStatKind.FarmMutationAndYield:
                                agg.FarmMutationBonus += g.PrimaryValue;
                                agg.FarmYieldBonus += g.SecondaryValue;
                                break;
                            case GemStatKind.MiningDropRate:
                                agg.MiningDropBonus += g.PrimaryValue;
                                break;
                        }
                    }
                }

                if (!string.IsNullOrEmpty(gear.RuneId) && GameCatalog.Runes.TryGetValue(gear.RuneId, out var rune))
                {
                    switch (rune.EffectKind)
                    {
                        case RuneEffectKind.Lifesteal:
                            agg.LifestealPercent += rune.Value;
                            break;
                        case RuneEffectKind.CritSurge:
                            agg.CritChanceBonus += rune.Value;
                            agg.CritDamageBonus += rune.SecondaryValue;
                            break;
                        case RuneEffectKind.StaminaSiphon:
                            agg.StaminaOnHit += rune.Value;
                            break;
                        case RuneEffectKind.ChargedMastery:
                            agg.ChargedDamageBonus += rune.Value;
                            break;
                        case RuneEffectKind.ParryExecution:
                            agg.RiposteDamageBonus += rune.Value;
                            agg.ParryWindowBonus += rune.SecondaryValue;
                            break;
                        case RuneEffectKind.IronBulwark:
                            agg.DamageReductionPercent = System.Math.Min(0.40f, agg.DamageReductionPercent + rune.SecondaryValue);
                            break;
                    }
                }
            }

            return agg;
        }
    }

    public struct ElixirCombatBonuses
    {
        public float CritChanceBonus;
        public float CritDamageBonus;
        public float RiposteDamageBonus;
        public float ParryStaminaRestore;
        public float LifestealBonus;
        public float DamageReductionBonus;
        public float StaminaRegenBonus;
    }

    public struct ElixirLifeSkillBonuses
    {
        public float FarmMutationBonus;
        public float FarmExtraYieldChance;
        public float FishingLuckBonus;
        public float FishingGreenBarBonus;
        public float MiningDropRateBonus;
        public float ForgeSuccessBonus;
    }

    public struct CookingRankRequirement
    {
        public int TargetRank;
        public int RequiredLevel;
        public int RequiredCraftedCount;
        public int RequiredMasterpieceCount;
        public long GoldCost;
        public long GoldReward;
    }

    public struct CulinaryAlmanacMilestoneDef
    {
        public int Milestone;
        public int RequiredDiscovered;
        public long GoldReward;
        public string BonusItemId;
        public int BonusItemQuantity;
        public bool UnlocksDurationPassive;
    }

    public static class CookingAlchemyMath
    {
        public const int MaxCookingRank = 5;
        public const int MaxFlaskTier = 5;
        public const int QuickCraftUnlockCrafts = 3;
        public const int QuickCraftUnlockRank = 4;
        public const float AlmanacDurationPassiveMultiplier = 1.20f;

        public static float GetQualityMultiplier(CookingQuality quality)
        {
            switch (quality)
            {
                case CookingQuality.Delicious: return 1.25f;
                case CookingQuality.Masterpiece: return 1.50f;
                default: return 1.0f;
            }
        }

        public static CookingQuality EvaluateMinigameQuality(float timingAccuracy, int rank)
        {
            float acc = System.Math.Max(0f, System.Math.Min(1f, timingAccuracy));
            float masterpieceThreshold = rank >= 5 ? 0.80f : 0.85f;
            if (acc >= masterpieceThreshold) return CookingQuality.Masterpiece;
            if (acc >= 0.55f) return CookingQuality.Delicious;
            return CookingQuality.Normal;
        }

        public static int GetRecipeCraftCount(CookingAlchemyProgressDto progress, string recipeId)
        {
            if (progress?.RecipeCraftCounts == null || string.IsNullOrEmpty(recipeId)) return 0;
            for (int i = 0; i < progress.RecipeCraftCounts.Count; i++)
            {
                var entry = progress.RecipeCraftCounts[i];
                if (entry != null && entry.RecipeId == recipeId)
                {
                    return entry.CraftCount;
                }
            }
            return 0;
        }

        public static void IncrementRecipeCraftCount(CookingAlchemyProgressDto progress, string recipeId, int delta = 1)
        {
            if (progress == null || string.IsNullOrEmpty(recipeId) || delta <= 0) return;
            if (progress.RecipeCraftCounts == null) progress.RecipeCraftCounts = new List<RecipeCraftCountDto>();
            for (int i = 0; i < progress.RecipeCraftCounts.Count; i++)
            {
                if (progress.RecipeCraftCounts[i].RecipeId == recipeId)
                {
                    progress.RecipeCraftCounts[i].CraftCount += delta;
                    return;
                }
            }
            progress.RecipeCraftCounts.Add(new RecipeCraftCountDto { RecipeId = recipeId, CraftCount = delta });
        }

        public static int GetQualityReserveCount(CookingAlchemyProgressDto progress, string itemId, CookingQuality quality)
        {
            if (progress?.QualityReserve == null || string.IsNullOrEmpty(itemId)) return 0;
            for (int i = 0; i < progress.QualityReserve.Count; i++)
            {
                var r = progress.QualityReserve[i];
                if (r != null && r.ItemId == itemId && r.Quality == quality)
                {
                    return r.Quantity;
                }
            }
            return 0;
        }

        public static void AddQualityReserve(CookingAlchemyProgressDto progress, string itemId, CookingQuality quality, int delta)
        {
            if (progress == null || string.IsNullOrEmpty(itemId) || quality == CookingQuality.Normal || delta == 0) return;
            if (progress.QualityReserve == null) progress.QualityReserve = new List<ConsumableQualityReserveDto>();
            for (int i = 0; i < progress.QualityReserve.Count; i++)
            {
                var r = progress.QualityReserve[i];
                if (r != null && r.ItemId == itemId && r.Quality == quality)
                {
                    r.Quantity = System.Math.Max(0, r.Quantity + delta);
                    if (r.Quantity == 0) progress.QualityReserve.RemoveAt(i);
                    return;
                }
            }
            if (delta > 0)
            {
                progress.QualityReserve.Add(new ConsumableQualityReserveDto { ItemId = itemId, Quality = quality, Quantity = delta });
            }
        }

        public static bool CanQuickCraft(CookingAlchemyProgressDto progress, string recipeId)
        {
            if (progress == null || string.IsNullOrEmpty(recipeId)) return false;
            if (progress.Rank >= QuickCraftUnlockRank) return true;
            return GetRecipeCraftCount(progress, recipeId) >= QuickCraftUnlockCrafts;
        }

        public static CookingQuality EvaluateQuickCraftQuality(int rank)
        {
            return rank >= QuickCraftUnlockRank ? CookingQuality.Delicious : CookingQuality.Normal;
        }

        public static bool HasAlmanacDurationPassive(CookingAlchemyProgressDto progress)
        {
            return progress != null
                && progress.ClaimedAlmanacMilestones != null
                && progress.ClaimedAlmanacMilestones.Contains(3);
        }

        public static int GetRequiredCookingRankForRecipe(string recipeId)
        {
            if (string.IsNullOrEmpty(recipeId)) return 1;
            for (int i = 0; i < GameCatalog.CulinaryAlmanac.Count; i++)
            {
                if (GameCatalog.CulinaryAlmanac[i].RecipeId == recipeId)
                {
                    return System.Math.Max(1, GameCatalog.CulinaryAlmanac[i].RequiredCookingRank);
                }
            }
            if (GameCatalog.Recipes.TryGetValue(recipeId, out var r))
            {
                return System.Math.Max(1, System.Math.Min(MaxCookingRank, r.RequiredLevel));
            }
            return 1;
        }

        public static ActiveBuffDto BuildFoodBuff(
            ItemDefinition item,
            CookingQuality quality,
            bool hasDurationPassive,
            DateTime utcNow)
        {
            if (item == null) return null;
            float qMult = GetQualityMultiplier(quality);
            float durMult = qMult * (hasDurationPassive ? AlmanacDurationPassiveMultiplier : 1.0f);
            int baseDur = item.BuffDurationSeconds > 0 ? item.BuffDurationSeconds : 300;
            int totalSec = System.Math.Max(30, (int)System.Math.Round(baseDur * durMult));

            float ScaleMultiplier(float baseMult)
            {
                if (baseMult <= 1.0f) return 1.0f;
                return 1.0f + (baseMult - 1.0f) * qMult;
            }

            return new ActiveBuffDto
            {
                SourceItemId = item.Id,
                Quality = quality,
                MaxHpBonus = (int)System.Math.Round(item.BuffMaxHpBonus * qMult),
                MaxStaminaBonus = (int)System.Math.Round(item.BuffMaxStaminaBonus * qMult),
                AttackDamageMultiplier = (float)System.Math.Round(ScaleMultiplier(item.BuffAttackDamageMultiplier), 3),
                StaminaRegenMultiplier = (float)System.Math.Round(ScaleMultiplier(item.BuffStaminaRegenMultiplier), 3),
                ParryWindowBonusSeconds = (float)System.Math.Round(item.BuffParryWindowBonusSeconds * qMult, 4),
                ChargedDamageMultiplier = (float)System.Math.Round(ScaleMultiplier(item.BuffChargedDamageMultiplier), 3),
                ExpiresAtUtc = utcNow.AddSeconds(totalSec)
            };
        }

        public static ActiveElixirBuffDto BuildElixirBuff(
            ElixirDefinition def,
            CookingQuality quality,
            bool hasDurationPassive,
            DateTime utcNow)
        {
            if (def == null) return null;
            float qMult = GetQualityMultiplier(quality);
            float durMult = qMult * (hasDurationPassive ? AlmanacDurationPassiveMultiplier : 1.0f);
            int baseDur = def.DurationSeconds > 0 ? def.DurationSeconds : 600;
            int totalSec = System.Math.Max(60, (int)System.Math.Round(baseDur * durMult));

            return new ActiveElixirBuffDto
            {
                SourceItemId = def.ItemId,
                EffectKind = def.EffectKind,
                Quality = quality,
                PrimaryValue = (float)System.Math.Round(def.PrimaryValue * qMult, 4),
                SecondaryValue = (float)System.Math.Round(def.SecondaryValue * qMult, 4),
                ExpiresAtUtc = utcNow.AddSeconds(totalSec)
            };
        }

        public static (int MaxCharges, int HealAmount, int StaminaRestore) GetFlaskProfile(int flaskTier)
        {
            int tier = System.Math.Max(1, System.Math.Min(MaxFlaskTier, flaskTier));
            if (GameCatalog.FlaskUpgrades.TryGetValue(tier, out var def))
            {
                return (def.MaxCharges, def.HealAmount, def.StaminaRestore);
            }
            return (CombatMath.MaxFlaskCharges, (int)CombatMath.FlaskHealAmount, 0);
        }

        public static CookingRankRequirement GetRankRequirement(int targetRank)
        {
            switch (targetRank)
            {
                case 2: return new CookingRankRequirement { TargetRank = 2, RequiredLevel = 2, RequiredCraftedCount = 3, RequiredMasterpieceCount = 1, GoldCost = 150, GoldReward = 250 };
                case 3: return new CookingRankRequirement { TargetRank = 3, RequiredLevel = 4, RequiredCraftedCount = 8, RequiredMasterpieceCount = 3, GoldCost = 400, GoldReward = 650 };
                case 4: return new CookingRankRequirement { TargetRank = 4, RequiredLevel = 6, RequiredCraftedCount = 15, RequiredMasterpieceCount = 6, GoldCost = 900, GoldReward = 1400 };
                case 5: return new CookingRankRequirement { TargetRank = 5, RequiredLevel = 8, RequiredCraftedCount = 25, RequiredMasterpieceCount = 10, GoldCost = 1800, GoldReward = 3000 };
                default: return new CookingRankRequirement { TargetRank = 1, RequiredLevel = 1, RequiredCraftedCount = 0, RequiredMasterpieceCount = 0, GoldCost = 0, GoldReward = 0 };
            }
        }

        public static bool CanRankUp(CookingAlchemyProgressDto progress, int professionLevel, long gold)
        {
            if (progress == null || progress.Rank >= MaxCookingRank) return false;
            var req = GetRankRequirement(progress.Rank + 1);
            return professionLevel >= req.RequiredLevel
                && progress.TotalCraftedCount >= req.RequiredCraftedCount
                && progress.MasterpieceCount >= req.RequiredMasterpieceCount
                && gold >= req.GoldCost;
        }

        public static CulinaryAlmanacMilestoneDef GetAlmanacMilestone(int milestone)
        {
            switch (milestone)
            {
                case 1: return new CulinaryAlmanacMilestoneDef { Milestone = 1, RequiredDiscovered = 5, GoldReward = 300, BonusItemId = "crop_herb", BonusItemQuantity = 6, UnlocksDurationPassive = false };
                case 2: return new CulinaryAlmanacMilestoneDef { Milestone = 2, RequiredDiscovered = 12, GoldReward = 800, BonusItemId = "ore_ancient_crystal", BonusItemQuantity = 3, UnlocksDurationPassive = false };
                case 3: return new CulinaryAlmanacMilestoneDef { Milestone = 3, RequiredDiscovered = 18, GoldReward = 2000, BonusItemId = "charm_forge_protection", BonusItemQuantity = 2, UnlocksDurationPassive = true };
                default: return default(CulinaryAlmanacMilestoneDef);
            }
        }

        public static bool IsCombatElixir(ElixirEffectKind kind)
        {
            return kind == ElixirEffectKind.CritFury
                || kind == ElixirEffectKind.ParryFocus
                || kind == ElixirEffectKind.Vampiric
                || kind == ElixirEffectKind.IronSkin;
        }

        public static ElixirCombatBonuses ComputeActiveElixirCombatBonuses(ActiveElixirBuffDto elixir, DateTime utcNow)
        {
            var result = new ElixirCombatBonuses();
            if (elixir == null || elixir.ExpiresAtUtc <= utcNow) return result;

            switch (elixir.EffectKind)
            {
                case ElixirEffectKind.CritFury:
                    result.CritChanceBonus = elixir.PrimaryValue;
                    result.CritDamageBonus = elixir.SecondaryValue;
                    break;
                case ElixirEffectKind.ParryFocus:
                    result.RiposteDamageBonus = elixir.PrimaryValue;
                    result.ParryStaminaRestore = elixir.SecondaryValue;
                    break;
                case ElixirEffectKind.Vampiric:
                    result.LifestealBonus = elixir.PrimaryValue;
                    break;
                case ElixirEffectKind.IronSkin:
                    result.DamageReductionBonus = elixir.PrimaryValue;
                    result.StaminaRegenBonus = elixir.SecondaryValue;
                    break;
            }
            return result;
        }

        public static ElixirLifeSkillBonuses ComputeActiveElixirLifeSkillBonuses(ActiveElixirBuffDto elixir, DateTime utcNow)
        {
            var result = new ElixirLifeSkillBonuses();
            if (elixir == null || elixir.ExpiresAtUtc <= utcNow) return result;

            switch (elixir.EffectKind)
            {
                case ElixirEffectKind.FarmMutation:
                    result.FarmMutationBonus = elixir.PrimaryValue;
                    result.FarmExtraYieldChance = elixir.SecondaryValue;
                    break;
                case ElixirEffectKind.FishingLuck:
                    result.FishingLuckBonus = elixir.PrimaryValue;
                    result.FishingGreenBarBonus = elixir.SecondaryValue;
                    break;
                case ElixirEffectKind.MiningFortune:
                    result.MiningDropRateBonus = elixir.PrimaryValue;
                    break;
                case ElixirEffectKind.ForgeBlessing:
                    result.ForgeSuccessBonus = elixir.PrimaryValue;
                    break;
            }
            return result;
        }
    }
}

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
}

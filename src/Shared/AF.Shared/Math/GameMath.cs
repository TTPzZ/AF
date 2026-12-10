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

    public static class CombatMath
    {
        public const float MaxHp = 100f;
        public const float MaxStamina = 100f;
        public const float StaminaRegenPerSec = 22f;
        public const float StaminaRegenDelaySec = 0.8f;
        public const float DodgeStaminaCost = 25f;
        public const float DodgeIFrameDurationSec = 0.35f;
        public const float AttackStaminaCost = 18f;
        public const float ParryStaminaCost = 15f;
        public const float ParryWindowDurationSec = 0.28f;
        public const float ParryStaggerDurationSec = 2.0f;
        public const int SoftcoreDurabilityLoss = 10;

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
}

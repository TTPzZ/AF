using System;
using AF.Shared.Math;

namespace AF.Client.Combat
{
    public enum HitResolution
    {
        Dodged,
        Parried,
        Damaged,
        Died
    }

    public class CombatStateModel
    {
        public float MaxHp { get; private set; } = CombatMath.MaxHp;
        public float CurrentHp { get; private set; } = CombatMath.MaxHp;
        public float MaxStamina { get; private set; } = CombatMath.MaxStamina;
        public float CurrentStamina { get; private set; } = CombatMath.MaxStamina;

        public int WeaponAttackBonus { get; private set; }
        public int ArmorDefenseBonus { get; private set; }
        public float AttackDamageMultiplier { get; private set; } = 1.0f;
        public float StaminaRegenMultiplier { get; private set; } = 1.0f;

        public float DodgeTimer { get; private set; }
        public float ParryTimer { get; private set; }
        public float AttackCooldownTimer { get; private set; }
        public float StaminaRegenDelayTimer { get; private set; }

        public bool IsInvulnerable => DodgeTimer > 0f;
        public bool IsParrying => ParryTimer > 0f;
        public bool IsDead => CurrentHp <= 0f;

        public void ConfigureStats(
            float maxHp,
            float maxStamina,
            int weaponAttackBonus,
            int armorDefenseBonus,
            float attackDamageMultiplier,
            float staminaRegenMultiplier,
            bool resetVitals = false)
        {
            MaxHp = Math.Max(1f, maxHp);
            MaxStamina = Math.Max(1f, maxStamina);
            WeaponAttackBonus = Math.Max(0, weaponAttackBonus);
            ArmorDefenseBonus = Math.Max(0, armorDefenseBonus);
            AttackDamageMultiplier = attackDamageMultiplier > 0f ? attackDamageMultiplier : 1.0f;
            StaminaRegenMultiplier = staminaRegenMultiplier > 0f ? staminaRegenMultiplier : 1.0f;

            if (resetVitals)
            {
                CurrentHp = MaxHp;
                CurrentStamina = MaxStamina;
            }
            else
            {
                CurrentHp = Math.Min(CurrentHp, MaxHp);
                CurrentStamina = Math.Min(CurrentStamina, MaxStamina);
            }
        }

        public void ReviveFull()
        {
            CurrentHp = MaxHp;
            CurrentStamina = MaxStamina;
            DodgeTimer = 0f;
            ParryTimer = 0f;
            AttackCooldownTimer = 0f;
            StaminaRegenDelayTimer = 0f;
        }

        public bool TryConsumeStamina(float cost)
        {
            if (IsDead || CurrentStamina < cost)
            {
                return false;
            }

            CurrentStamina -= cost;
            StaminaRegenDelayTimer = CombatMath.StaminaRegenDelaySec;
            return true;
        }

        public bool TryStartDodge()
        {
            if (IsDead || IsInvulnerable)
            {
                return false;
            }

            if (!TryConsumeStamina(CombatMath.DodgeStaminaCost))
            {
                return false;
            }

            DodgeTimer = CombatMath.DodgeIFrameDurationSec;
            ParryTimer = 0f;
            return true;
        }

        public bool TryStartParry()
        {
            if (IsDead || IsParrying || IsInvulnerable)
            {
                return false;
            }

            if (!TryConsumeStamina(CombatMath.ParryStaminaCost))
            {
                return false;
            }

            ParryTimer = CombatMath.ParryWindowDurationSec;
            return true;
        }

        public bool TryStartAttack(out float computedDamage)
        {
            computedDamage = 0f;
            if (IsDead || AttackCooldownTimer > 0f)
            {
                return false;
            }

            if (!TryConsumeStamina(CombatMath.AttackStaminaCost))
            {
                return false;
            }

            AttackCooldownTimer = 0.4f;
            float baseDmg = 15f + WeaponAttackBonus;
            computedDamage = baseDmg * AttackDamageMultiplier;
            return true;
        }

        public HitResolution ReceiveIncomingHit(float rawDamage, out float damageTaken)
        {
            damageTaken = 0f;
            if (IsDead)
            {
                return HitResolution.Died;
            }

            if (IsInvulnerable)
            {
                return HitResolution.Dodged;
            }

            if (IsParrying)
            {
                ParryTimer = 0f;
                return HitResolution.Parried;
            }

            float mitigated = Math.Max(1f, rawDamage - ArmorDefenseBonus * 0.5f);
            damageTaken = mitigated;
            CurrentHp = Math.Max(0f, CurrentHp - mitigated);

            return CurrentHp <= 0f ? HitResolution.Died : HitResolution.Damaged;
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return;

            if (DodgeTimer > 0f)
            {
                DodgeTimer = Math.Max(0f, DodgeTimer - deltaTime);
            }

            if (ParryTimer > 0f)
            {
                ParryTimer = Math.Max(0f, ParryTimer - deltaTime);
            }

            if (AttackCooldownTimer > 0f)
            {
                AttackCooldownTimer = Math.Max(0f, AttackCooldownTimer - deltaTime);
            }

            if (StaminaRegenDelayTimer > 0f)
            {
                StaminaRegenDelayTimer = Math.Max(0f, StaminaRegenDelayTimer - deltaTime);
            }
            else if (!IsDead && CurrentStamina < MaxStamina)
            {
                float regen = CombatMath.StaminaRegenPerSec * StaminaRegenMultiplier * deltaTime;
                CurrentStamina = Math.Min(MaxStamina, CurrentStamina + regen);
            }
        }
    }
}

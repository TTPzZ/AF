using System;
using AF.Shared.Enums;
using AF.Shared.Math;

namespace AF.Client.Combat
{
    public enum HitResolution
    {
        Dodged,
        Parried,
        Damaged,
        Died,
        Blocked,
        Immune
    }

    public enum BufferedCombatAction
    {
        None = 0,
        Attack = 1,
        Dodge = 2,
        Parry = 3,
        Flask = 4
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
        public float ParryWindowBonusSeconds { get; private set; }
        public float ChargedDamageMultiplier { get; private set; } = 1.0f;
        public float CritChance { get; private set; }
        public float CritDamageMultiplier { get; private set; } = 1.5f;
        public float LifestealPercent { get; private set; }
        public float StaminaOnHit { get; private set; }
        public float DamageReductionPercent { get; private set; }
        public float RiposteDamageBonus { get; private set; }
        public float ParryStaminaRestore { get; private set; }
        public float FlaskHealAmount { get; private set; } = CombatMath.FlaskHealAmount;
        public float FlaskStaminaRestore { get; private set; }

        public WeaponArchetype ActiveArchetype { get; private set; } = WeaponArchetype.LightSword;
        public int ComboStep { get; private set; }
        public int LastAttackComboIndex { get; private set; }
        public float ComboResetTimer { get; private set; }

        public const float DefaultGuardBreakStunDurationSec = 1.05f;
        public const float DefaultKnockdownDurationSec = 1.45f;
        public const float DefaultGettingUpDurationSec = 1.35f;
        public const float GuardHoldStaminaDrainRatio = 0.85f;
        public const float GuardHoldStaminaDrainMin = 18f;
        public const float GuardHoldStaminaDrainMax = 45f;

        public float DodgeTimer { get; private set; }
        public float ParryTimer { get; private set; }
        public float ParryRecoveryTimer { get; private set; }
        public float AttackLockTimer { get; private set; }
        public float AttackCooldownTimer { get; private set; }
        public float StaminaRegenDelayTimer { get; private set; }
        public bool IsBlocking { get; private set; }
        public float StunTimer { get; private set; }
        public float KnockdownDownTimer { get; private set; }
        public float GettingUpTimer { get; private set; }
        private bool _guardHoldRequested;

        public BufferedCombatAction BufferedAction { get; private set; } = BufferedCombatAction.None;
        public float InputBufferTimer { get; private set; }

        public bool IsCharging { get; private set; }
        public float ChargeElapsed { get; private set; }
        public bool IsChargeReady => IsCharging && ChargeElapsed >= CombatMath.GreatswordChargeThresholdSec;
        public bool IsSprinting { get; private set; }

        public int MaxFlaskCharges { get; private set; } = CombatMath.MaxFlaskCharges;
        public int FlaskCharges { get; private set; } = CombatMath.MaxFlaskCharges;
        public float FlaskDrinkTimer { get; private set; }
        public bool IsDrinkingFlask => FlaskDrinkTimer > 0f;
        public bool FlaskCompletedThisTick { get; private set; }
        public bool FlaskInterruptedThisTick { get; private set; }

        public bool LastAttackWasRiposte { get; private set; }
        public bool LastAttackWasCharged { get; private set; }
        public bool LastHitWasUnparryable { get; private set; }
        public bool LastHitCausedGuardBreak { get; private set; }
        public bool LastHitCausedKnockdown { get; private set; }

        public bool IsInvulnerable => DodgeTimer > 0f;
        public bool IsParrying => ParryTimer > 0f;
        public bool IsInParryRecovery => ParryRecoveryTimer > 0f;
        public bool IsAttackLocked => AttackLockTimer > 0f;
        public bool IsAttacking => AttackLockTimer > 0f || AttackCooldownTimer > 0f;
        public bool IsStunned => StunTimer > 0f;
        public bool IsKnockedDown => KnockdownDownTimer > 0f;
        public bool IsGettingUp => GettingUpTimer > 0f;
        public bool IsIncapacitated => IsStunned || IsKnockedDown;
        public bool IsDead => CurrentHp <= 0f;

        public void ConfigureStats(
            float maxHp,
            float maxStamina,
            int weaponAttackBonus,
            int armorDefenseBonus,
            float attackDamageMultiplier,
            float staminaRegenMultiplier,
            bool resetVitals = false,
            float parryWindowBonusSeconds = 0f,
            float chargedDamageMultiplier = 1.0f,
            float critChance = 0f,
            float critDamageMultiplier = 1.5f,
            float lifestealPercent = 0f,
            float staminaOnHit = 0f,
            float damageReductionPercent = 0f,
            float riposteDamageBonus = 0f,
            float parryStaminaRestore = 0f)
        {
            MaxHp = Math.Max(1f, maxHp);
            MaxStamina = Math.Max(1f, maxStamina);
            WeaponAttackBonus = Math.Max(0, weaponAttackBonus);
            ArmorDefenseBonus = Math.Max(0, armorDefenseBonus);
            AttackDamageMultiplier = attackDamageMultiplier > 0f ? attackDamageMultiplier : 1.0f;
            StaminaRegenMultiplier = staminaRegenMultiplier > 0f ? staminaRegenMultiplier : 1.0f;
            ParryWindowBonusSeconds = Math.Max(0f, parryWindowBonusSeconds);
            ChargedDamageMultiplier = chargedDamageMultiplier > 0f ? chargedDamageMultiplier : 1.0f;
            CritChance = Math.Clamp(critChance, 0f, 0.90f);
            CritDamageMultiplier = critDamageMultiplier >= 1.25f ? critDamageMultiplier : 1.5f;
            LifestealPercent = Math.Clamp(lifestealPercent, 0f, 0.40f);
            StaminaOnHit = Math.Max(0f, staminaOnHit);
            DamageReductionPercent = Math.Clamp(damageReductionPercent, 0f, 0.50f);
            RiposteDamageBonus = Math.Max(0f, riposteDamageBonus);
            ParryStaminaRestore = Math.Max(0f, parryStaminaRestore);

            if (resetVitals)
            {
                CurrentHp = MaxHp;
                CurrentStamina = MaxStamina;
                _guardHoldRequested = false;
                IsBlocking = false;
                StunTimer = 0f;
                KnockdownDownTimer = 0f;
                GettingUpTimer = 0f;
            }
            else
            {
                CurrentHp = Math.Min(CurrentHp, MaxHp);
                CurrentStamina = Math.Min(CurrentStamina, MaxStamina);
            }
        }

        public void SetWeaponArchetype(WeaponArchetype archetype)
        {
            if (ActiveArchetype != archetype)
            {
                ActiveArchetype = archetype;
                ComboStep = 0;
                ComboResetTimer = 0f;
                IsCharging = false;
                ChargeElapsed = 0f;
            }
        }

        public void ReviveFull()
        {
            CurrentHp = MaxHp;
            CurrentStamina = MaxStamina;
            DodgeTimer = 0f;
            ParryTimer = 0f;
            ParryRecoveryTimer = 0f;
            _guardHoldRequested = false;
            IsBlocking = false;
            StunTimer = 0f;
            KnockdownDownTimer = 0f;
            GettingUpTimer = 0f;
            AttackLockTimer = 0f;
            AttackCooldownTimer = 0f;
            StaminaRegenDelayTimer = 0f;
            ComboStep = 0;
            ComboResetTimer = 0f;
            BufferedAction = BufferedCombatAction.None;
            InputBufferTimer = 0f;
            IsCharging = false;
            ChargeElapsed = 0f;
            IsSprinting = false;
            FlaskDrinkTimer = 0f;
            FlaskCompletedThisTick = false;
            FlaskInterruptedThisTick = false;
            RefillFlasks();
        }

        public void ConfigureFlask(int maxCharges, float healAmount, float staminaRestore, bool refillIfIncreased = true)
        {
            int newMax = Math.Max(1, maxCharges);
            int delta = newMax - MaxFlaskCharges;
            MaxFlaskCharges = newMax;
            FlaskHealAmount = Math.Max(1f, healAmount);
            FlaskStaminaRestore = Math.Max(0f, staminaRestore);
            if (refillIfIncreased && delta > 0)
            {
                FlaskCharges = Math.Min(MaxFlaskCharges, FlaskCharges + delta);
            }
            else
            {
                FlaskCharges = Math.Min(MaxFlaskCharges, FlaskCharges);
            }
        }

        public void RefillFlasks()
        {
            MaxFlaskCharges = Math.Max(1, MaxFlaskCharges);
            FlaskCharges = MaxFlaskCharges;
            FlaskDrinkTimer = 0f;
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

        public void BufferAction(BufferedCombatAction action)
        {
            if (action == BufferedCombatAction.None || IsDead)
            {
                return;
            }

            BufferedAction = action;
            InputBufferTimer = CombatMath.InputBufferWindowSec;
        }

        public BufferedCombatAction ConsumeBufferedAction()
        {
            if (InputBufferTimer <= 0f || BufferedAction == BufferedCombatAction.None)
            {
                return BufferedCombatAction.None;
            }

            var action = BufferedAction;
            BufferedAction = BufferedCombatAction.None;
            InputBufferTimer = 0f;
            return action;
        }

        public bool TryBeginCharge()
        {
            var profile = CombatMath.GetWeaponProfile(ActiveArchetype);
            if (!profile.SupportsCharge || IsDead || IsInvulnerable || IsParrying || IsBlocking || IsDrinkingFlask || IsIncapacitated || IsGettingUp || AttackLockTimer > 0f || AttackCooldownTimer > 0f)
            {
                return false;
            }

            IsCharging = true;
            ChargeElapsed = 0f;
            IsSprinting = false;
            return true;
        }

        public void CancelCharge()
        {
            IsCharging = false;
            ChargeElapsed = 0f;
        }

        public bool TryStartDodge()
        {
            // Hades-style emergency dash-cancel: allowed anytime when not dead, invulnerable, stunned, or lying flat.
            // Specifically allowed during IsGettingUp to dodge-cancel getting up.
            if (IsDead || IsInvulnerable || IsStunned || IsKnockedDown)
            {
                return false;
            }

            if (!TryConsumeStamina(CombatMath.DodgeStaminaCost))
            {
                return false;
            }

            DodgeTimer = CombatMath.DodgeIFrameDurationSec;
            ParryTimer = 0f;
            ParryRecoveryTimer = 0f;
            _guardHoldRequested = false;
            IsBlocking = false;
            GettingUpTimer = 0f;
            AttackLockTimer = 0f;
            AttackCooldownTimer = 0f;
            IsCharging = false;
            ChargeElapsed = 0f;
            IsSprinting = false;
            FlaskDrinkTimer = 0f;
            return true;
        }

        public bool TryBeginGuardOrParry()
        {
            if (IsDead || IsParrying || IsBlocking || IsInvulnerable || IsInParryRecovery || AttackLockTimer > 0f || IsIncapacitated || IsGettingUp || CurrentStamina <= 0f)
            {
                return false;
            }

            AttackCooldownTimer = 0f;
            IsCharging = false;
            ChargeElapsed = 0f;
            IsSprinting = false;
            FlaskDrinkTimer = 0f;
            _guardHoldRequested = true;

            if (TryConsumeStamina(CombatMath.ParryStaminaCost))
            {
                ParryTimer = CombatMath.ParryActiveWindowSec + ParryWindowBonusSeconds;
                IsBlocking = false;
            }
            else
            {
                IsBlocking = true;
            }

            return true;
        }

        public bool ReleaseGuard(bool triggerTapParry = false)
        {
            if (!_guardHoldRequested && !IsBlocking)
            {
                return false;
            }

            _guardHoldRequested = false;
            IsBlocking = false;
            return IsParrying;
        }

        public bool TryStartParry()
        {
            if (IsDead || IsParrying || IsBlocking || IsInvulnerable || IsInParryRecovery || AttackLockTimer > 0f || IsIncapacitated || IsGettingUp)
            {
                return false;
            }

            if (!TryConsumeStamina(CombatMath.ParryStaminaCost))
            {
                return false;
            }

            ParryTimer = CombatMath.ParryActiveWindowSec + ParryWindowBonusSeconds;
            AttackCooldownTimer = 0f;
            IsCharging = false;
            ChargeElapsed = 0f;
            IsSprinting = false;
            FlaskDrinkTimer = 0f;
            return true;
        }

        public bool UpdateSprint(bool wantsSprint, bool isMoving, float deltaTime)
        {
            if (!wantsSprint || !isMoving || deltaTime <= 0f || IsDead ||
                IsInvulnerable || IsParrying || IsInParryRecovery || IsBlocking || IsIncapacitated || IsGettingUp || IsAttacking || IsCharging || IsDrinkingFlask)
            {
                IsSprinting = false;
                return false;
            }

            if (CurrentStamina <= 0f)
            {
                IsSprinting = false;
                return false;
            }

            float cost = CombatMath.SprintStaminaPerSec * deltaTime;
            StaminaRegenDelayTimer = CombatMath.StaminaRegenDelaySec;

            if (CurrentStamina <= cost)
            {
                CurrentStamina = 0f;
                IsSprinting = false;
                return false;
            }

            CurrentStamina -= cost;
            IsSprinting = true;
            return true;
        }

        public bool TryStartAttack(out float computedDamage)
        {
            return TryStartAttack(out computedDamage, targetIsStaggered: false, bossMaxHp: 0f, isCharged: false);
        }

        public bool TryStartAttack(out float computedDamage, bool targetIsStaggered, float bossMaxHp, bool isCharged = false)
        {
            computedDamage = 0f;
            LastAttackWasRiposte = false;
            LastAttackWasCharged = false;

            if (IsDead || AttackCooldownTimer > 0f || IsInParryRecovery || IsBlocking || IsDrinkingFlask || IsInvulnerable || IsIncapacitated || IsGettingUp)
            {
                return false;
            }

            var profile = CombatMath.GetWeaponProfile(ActiveArchetype);
            int stepIndex = Math.Clamp(ComboStep, 0, 2);

            bool executeCharged = isCharged && profile.SupportsCharge;
            float stamCost = executeCharged
                ? CombatMath.GreatswordChargeStaminaCost
                : profile.ComboStaminaCosts[stepIndex];

            if (!TryConsumeStamina(stamCost))
            {
                return false;
            }

            float stepMult = executeCharged
                ? CombatMath.GreatswordChargeDamageMultiplier
                : profile.ComboMultipliers[stepIndex];

            float rawDmg = (15f + WeaponAttackBonus) * stepMult * AttackDamageMultiplier;
            if (executeCharged)
            {
                rawDmg *= ChargedDamageMultiplier;
            }

            if (targetIsStaggered && ActiveArchetype != WeaponArchetype.RangedBowStaff)
            {
                float maxHpPct = bossMaxHp > 0f ? bossMaxHp * CombatMath.RiposteBossMaxHpPercent : 0f;
                rawDmg = rawDmg * CombatMath.RiposteDamageMultiplier * (1f + RiposteDamageBonus) + maxHpPct;
                LastAttackWasRiposte = true;
            }

            computedDamage = rawDmg;
            LastAttackWasCharged = executeCharged;
            LastAttackComboIndex = executeCharged ? 2 : stepIndex;

            AttackLockTimer = executeCharged ? profile.AttackLockSec * 1.15f : profile.AttackLockSec;
            AttackCooldownTimer = executeCharged ? profile.AttackCooldownSec * 1.1f : profile.AttackCooldownSec;
            ComboStep = executeCharged ? 0 : (stepIndex + 1) % 3;
            ComboResetTimer = profile.ComboResetSec;
            ParryTimer = 0f;
            ParryRecoveryTimer = 0f;
            _guardHoldRequested = false;
            IsCharging = false;
            ChargeElapsed = 0f;
            IsSprinting = false;
            return true;
        }

        public bool TryStartFlask()
        {
            if (IsDead || IsDrinkingFlask || IsInvulnerable || IsParrying || IsInParryRecovery || IsBlocking || AttackLockTimer > 0f || IsIncapacitated || IsGettingUp)
            {
                return false;
            }

            if (FlaskCharges <= 0 || CurrentHp >= MaxHp - 0.01f)
            {
                return false;
            }

            FlaskDrinkTimer = CombatMath.FlaskDrinkDurationSec;
            IsCharging = false;
            ChargeElapsed = 0f;
            IsSprinting = false;
            return true;
        }

        public HitResolution ReceiveIncomingHit(float rawDamage, out float damageTaken)
        {
            return ReceiveIncomingHit(rawDamage, out damageTaken, isParryable: true, causesKnockdown: false);
        }

        public HitResolution ReceiveIncomingHit(float rawDamage, out float damageTaken, bool isParryable)
        {
            return ReceiveIncomingHit(rawDamage, out damageTaken, isParryable, causesKnockdown: false);
        }

        public HitResolution ReceiveIncomingHit(float rawDamage, out float damageTaken, bool isParryable, bool causesKnockdown)
        {
            damageTaken = 0f;
            LastHitWasUnparryable = false;
            LastHitCausedGuardBreak = false;
            LastHitCausedKnockdown = false;

            if (IsDead)
            {
                return HitResolution.Died;
            }

            if (IsKnockedDown)
            {
                return HitResolution.Immune;
            }

            if (IsInvulnerable)
            {
                return HitResolution.Dodged;
            }

            if (IsParrying)
            {
                if (isParryable)
                {
                    ParryTimer = 0f;
                    ParryRecoveryTimer = 0f;
                    _guardHoldRequested = false;
                    CurrentStamina = Math.Min(MaxStamina, CurrentStamina + CombatMath.ParryStaminaRefund + ParryStaminaRestore);
                    return HitResolution.Parried;
                }

                // Unparryable red attack breaks through Parry attempt!
                ParryTimer = 0f;
                _guardHoldRequested = false;
                LastHitWasUnparryable = true;
            }

            if (IsBlocking)
            {
                if (isParryable)
                {
                    float drain = Math.Clamp(rawDamage * GuardHoldStaminaDrainRatio, GuardHoldStaminaDrainMin, GuardHoldStaminaDrainMax);
                    StaminaRegenDelayTimer = CombatMath.StaminaRegenDelaySec;
                    if (CurrentStamina > drain)
                    {
                        CurrentStamina = Math.Max(0f, CurrentStamina - drain);
                        return HitResolution.Blocked;
                    }

                    CurrentStamina = 0f;
                    _guardHoldRequested = false;
                    IsBlocking = false;
                    StunTimer = DefaultGuardBreakStunDurationSec;
                    LastHitCausedGuardBreak = true;
                }
                else
                {
                    _guardHoldRequested = false;
                    IsBlocking = false;
                    LastHitWasUnparryable = true;
                }
            }

            if (IsDrinkingFlask)
            {
                FlaskDrinkTimer = 0f;
                FlaskInterruptedThisTick = true;
            }

            IsCharging = false;
            ChargeElapsed = 0f;
            GettingUpTimer = 0f;

            float floor = rawDamage >= 4f ? 4f : 1f;
            float reducedRaw = rawDamage * (1f - DamageReductionPercent);
            float mitigated = Math.Max(floor, reducedRaw - ArmorDefenseBonus * CombatMath.ArmorMitigationFactor);
            damageTaken = mitigated;
            CurrentHp = Math.Max(0f, CurrentHp - mitigated);

            if (CurrentHp <= 0f)
            {
                _guardHoldRequested = false;
                IsBlocking = false;
                StunTimer = 0f;
                KnockdownDownTimer = 0f;
                GettingUpTimer = 0f;
                return HitResolution.Died;
            }

            if (causesKnockdown)
            {
                StunTimer = 0f;
                KnockdownDownTimer = DefaultKnockdownDurationSec;
                GettingUpTimer = 0f;
                AttackLockTimer = 0f;
                AttackCooldownTimer = 0f;
                LastHitCausedKnockdown = true;
            }

            return HitResolution.Damaged;
        }

        public void ApplyOutgoingHitEffects(float baseDamage, double critRoll01, out bool wasCrit, out float finalDamage, out float lifestealHp)
        {
            wasCrit = CritChance > 0f && critRoll01 < CritChance;
            finalDamage = wasCrit ? baseDamage * CritDamageMultiplier : baseDamage;
            lifestealHp = 0f;
            if (!IsDead)
            {
                if (LifestealPercent > 0f && finalDamage > 0f)
                {
                    lifestealHp = finalDamage * LifestealPercent;
                    CurrentHp = Math.Min(MaxHp, CurrentHp + lifestealHp);
                }
                if (StaminaOnHit > 0f)
                {
                    CurrentStamina = Math.Min(MaxStamina, CurrentStamina + StaminaOnHit);
                }
            }
        }

        public void Tick(float deltaTime)
        {
            FlaskCompletedThisTick = false;
            FlaskInterruptedThisTick = false;

            if (deltaTime <= 0f) return;

            if (DodgeTimer > 0f)
            {
                DodgeTimer = Math.Max(0f, DodgeTimer - deltaTime);
            }

            if (ParryTimer > 0f)
            {
                ParryTimer = Math.Max(0f, ParryTimer - deltaTime);
                if (ParryTimer <= 0f)
                {
                    if (_guardHoldRequested && !IsDead && !IsIncapacitated && !IsInvulnerable)
                    {
                        IsBlocking = true;
                        ParryRecoveryTimer = 0f;
                    }
                    else
                    {
                        // Natural expiration without holding guard triggers brief whiff recovery
                        ParryRecoveryTimer = CombatMath.ParryWhiffRecoverySec;
                    }
                }
            }
            else if (ParryRecoveryTimer > 0f)
            {
                ParryRecoveryTimer = Math.Max(0f, ParryRecoveryTimer - deltaTime);
            }

            if (StunTimer > 0f)
            {
                StunTimer = Math.Max(0f, StunTimer - deltaTime);
            }

            if (KnockdownDownTimer > 0f)
            {
                KnockdownDownTimer = Math.Max(0f, KnockdownDownTimer - deltaTime);
                if (KnockdownDownTimer <= 0f && !IsDead)
                {
                    GettingUpTimer = DefaultGettingUpDurationSec;
                }
            }
            else if (GettingUpTimer > 0f)
            {
                GettingUpTimer = Math.Max(0f, GettingUpTimer - deltaTime);
            }

            if (AttackLockTimer > 0f)
            {
                AttackLockTimer = Math.Max(0f, AttackLockTimer - deltaTime);
            }

            if (AttackCooldownTimer > 0f)
            {
                AttackCooldownTimer = Math.Max(0f, AttackCooldownTimer - deltaTime);
            }

            if (ComboResetTimer > 0f)
            {
                ComboResetTimer = Math.Max(0f, ComboResetTimer - deltaTime);
                if (ComboResetTimer <= 0f)
                {
                    ComboStep = 0;
                }
            }

            if (InputBufferTimer > 0f)
            {
                InputBufferTimer = Math.Max(0f, InputBufferTimer - deltaTime);
                if (InputBufferTimer <= 0f)
                {
                    BufferedAction = BufferedCombatAction.None;
                }
            }

            if (IsCharging)
            {
                ChargeElapsed += deltaTime;
            }

            if (FlaskDrinkTimer > 0f)
            {
                FlaskDrinkTimer = Math.Max(0f, FlaskDrinkTimer - deltaTime);
                if (FlaskDrinkTimer <= 0f && FlaskCharges > 0 && !IsDead)
                {
                    FlaskCharges--;
                    CurrentHp = Math.Min(MaxHp, CurrentHp + FlaskHealAmount);
                    if (FlaskStaminaRestore > 0f)
                    {
                        CurrentStamina = Math.Min(MaxStamina, CurrentStamina + FlaskStaminaRestore);
                    }
                    FlaskCompletedThisTick = true;
                }
            }

            if (StaminaRegenDelayTimer > 0f)
            {
                StaminaRegenDelayTimer = Math.Max(0f, StaminaRegenDelayTimer - deltaTime);
            }
            else if (!IsDead && !IsSprinting && !IsCharging && !IsBlocking && !IsStunned && !IsKnockedDown && CurrentStamina < MaxStamina)
            {
                float regen = CombatMath.StaminaRegenPerSec * StaminaRegenMultiplier * deltaTime;
                CurrentStamina = Math.Min(MaxStamina, CurrentStamina + regen);
            }
        }
    }
}

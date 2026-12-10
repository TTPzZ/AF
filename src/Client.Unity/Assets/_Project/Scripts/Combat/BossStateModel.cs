using System;
using AF.Shared.Math;

namespace AF.Client.Combat
{
    public enum BossPhase
    {
        Idle = 0,
        Telegraph = 1,
        Attack = 2,
        Recover = 3,
        Staggered = 4,
        Defeated = 5
    }

    public enum BossAttackKind
    {
        MeleeCombo = 0,
        ChargeDash = 1,
        GroundSlamAoE = 2,
        BulletBarrage = 3
    }

    public class BossTickResult
    {
        public bool PhaseChanged { get; set; }
        public bool AttackHitTriggered { get; set; }
        public BossPhase NewPhase { get; set; }
        public BossAttackKind AttackKind { get; set; }
        public bool PhaseTwoTriggered { get; set; }
    }

    public class BossStateModel
    {
        public float MaxHp { get; private set; } = 250f;
        public float CurrentHp { get; private set; } = 250f;
        public float AttackDamage { get; set; } = 28f;

        public float IdleDuration { get; set; } = 1.4f;
        public float TelegraphDuration { get; set; } = 1.1f;
        public float AttackDuration { get; set; } = 0.35f;
        public float RecoverDuration { get; set; } = 1.0f;

        public bool EnableAdvancedMoveset { get; set; } = false;
        public BossAttackKind CurrentAttackKind { get; private set; } = BossAttackKind.MeleeCombo;
        public bool IsCurrentAttackParryable => CurrentAttackKind == BossAttackKind.MeleeCombo || CurrentAttackKind == BossAttackKind.ChargeDash;
        public bool IsPhaseTwo => CurrentHp <= MaxHp * 0.5f && !IsDefeated;
        public bool HasEnteredPhaseTwo { get; private set; }
        public int RemainingComboHits { get; private set; }
        public float SpeedMultiplier => (EnableAdvancedMoveset && HasEnteredPhaseTwo) ? 1.28f : 1.0f;

        public BossPhase Phase { get; private set; } = BossPhase.Idle;
        public float PhaseTimer { get; private set; }
        public float PhaseDuration { get; private set; }
        public float PhaseProgress => PhaseDuration > 0f ? Math.Clamp(1f - (PhaseTimer / PhaseDuration), 0f, 1f) : 1f;
        public bool AttackStrikeFired { get; private set; }

        public bool IsDefeated => Phase == BossPhase.Defeated || CurrentHp <= 0f;

        private int _attackCycleCounter;
        private bool _pendingPhaseTwoNotify;

        public float CurrentAttackDamage
        {
            get
            {
                if (!EnableAdvancedMoveset)
                {
                    return AttackDamage;
                }

                float phaseMult = HasEnteredPhaseTwo ? 1.15f : 1.0f;
                switch (CurrentAttackKind)
                {
                    case BossAttackKind.ChargeDash:
                        return 42f * phaseMult;
                    case BossAttackKind.GroundSlamAoE:
                        return 48f * phaseMult;
                    case BossAttackKind.BulletBarrage:
                        return 24f * phaseMult;
                    default:
                        return 38f * phaseMult;
                }
            }
        }

        public BossStateModel(float maxHp = 250f)
        {
            MaxHp = Math.Max(1f, maxHp);
            CurrentHp = MaxHp;
            Phase = BossPhase.Idle;
            PhaseDuration = IdleDuration;
            PhaseTimer = IdleDuration;
        }

        public void ResetBoss()
        {
            CurrentHp = MaxHp;
            Phase = BossPhase.Idle;
            float idleDur = EnableAdvancedMoveset ? 0.95f : IdleDuration;
            PhaseDuration = idleDur;
            PhaseTimer = idleDur;
            AttackStrikeFired = false;
            CurrentAttackKind = BossAttackKind.MeleeCombo;
            HasEnteredPhaseTwo = false;
            RemainingComboHits = 0;
            _attackCycleCounter = 0;
            _pendingPhaseTwoNotify = false;
        }

        public BossTickResult Tick(float deltaTime, bool hasTargetInRange = true, float targetDistance = 3.0f)
        {
            var result = new BossTickResult
            {
                NewPhase = Phase,
                AttackKind = CurrentAttackKind
            };

            if (_pendingPhaseTwoNotify)
            {
                _pendingPhaseTwoNotify = false;
                result.PhaseTwoTriggered = true;
            }

            if (IsDefeated || deltaTime <= 0f)
            {
                return result;
            }

            PhaseTimer -= deltaTime;
            if (Phase == BossPhase.Attack && !AttackStrikeFired)
            {
                AttackStrikeFired = true;
                result.AttackHitTriggered = true;
            }

            if (PhaseTimer > 0f)
            {
                return result;
            }

            float spd = SpeedMultiplier;

            switch (Phase)
            {
                case BossPhase.Idle:
                    if (EnableAdvancedMoveset)
                    {
                        bool canStart = hasTargetInRange || targetDistance <= 14.0f;
                        if (canStart)
                        {
                            CurrentAttackKind = ChooseNextAttackKind(targetDistance);
                            RemainingComboHits = (CurrentAttackKind == BossAttackKind.MeleeCombo && HasEnteredPhaseTwo) ? 1 : 0;
                            float teleDur = GetTelegraphDuration(CurrentAttackKind) / spd;
                            result.AttackKind = CurrentAttackKind;
                            SetPhase(BossPhase.Telegraph, teleDur, result);
                        }
                        else
                        {
                            PhaseTimer = 0.20f;
                        }
                    }
                    else
                    {
                        if (hasTargetInRange)
                        {
                            SetPhase(BossPhase.Telegraph, TelegraphDuration, result);
                        }
                        else
                        {
                            PhaseTimer = 0.25f;
                        }
                    }
                    break;

                case BossPhase.Telegraph:
                    AttackStrikeFired = false;
                    float atkDur = EnableAdvancedMoveset ? GetAttackDuration(CurrentAttackKind) : AttackDuration;
                    SetPhase(BossPhase.Attack, atkDur, result);
                    result.AttackHitTriggered = true;
                    result.AttackKind = CurrentAttackKind;
                    AttackStrikeFired = true;
                    break;

                case BossPhase.Attack:
                    if (EnableAdvancedMoveset && RemainingComboHits > 0)
                    {
                        RemainingComboHits--;
                        AttackStrikeFired = false;
                        // Rapid follow-up telegraph in Phase 2
                        SetPhase(BossPhase.Telegraph, 0.48f / spd, result);
                        result.AttackKind = CurrentAttackKind;
                    }
                    else
                    {
                        float recDur = (EnableAdvancedMoveset ? GetRecoverDuration(CurrentAttackKind) : RecoverDuration) / spd;
                        SetPhase(BossPhase.Recover, recDur, result);
                    }
                    break;

                case BossPhase.Recover:
                case BossPhase.Staggered:
                    float idleDur = (EnableAdvancedMoveset ? 0.95f : IdleDuration) / spd;
                    SetPhase(BossPhase.Idle, idleDur, result);
                    break;
            }

            return result;
        }

        private BossAttackKind ChooseNextAttackKind(float targetDistance)
        {
            int idx = _attackCycleCounter++;
            if (targetDistance > 5.2f)
            {
                // Alternate between Gap-closer ChargeDash and Soul Knight BulletBarrage at range
                return (idx % 2 == 0) ? BossAttackKind.ChargeDash : BossAttackKind.BulletBarrage;
            }

            // Close-range cycle ensures all 4 signature moves appear cleanly
            switch (idx % 4)
            {
                case 0: return BossAttackKind.MeleeCombo;
                case 1: return BossAttackKind.GroundSlamAoE;
                case 2: return BossAttackKind.MeleeCombo;
                default: return BossAttackKind.BulletBarrage;
            }
        }

        private static float GetTelegraphDuration(BossAttackKind kind)
        {
            switch (kind)
            {
                case BossAttackKind.ChargeDash: return 0.90f;
                case BossAttackKind.GroundSlamAoE: return 1.15f;
                case BossAttackKind.BulletBarrage: return 0.95f;
                default: return 0.85f;
            }
        }

        private static float GetAttackDuration(BossAttackKind kind)
        {
            switch (kind)
            {
                case BossAttackKind.ChargeDash: return 0.45f;
                case BossAttackKind.GroundSlamAoE: return 0.40f;
                case BossAttackKind.BulletBarrage: return 0.45f;
                default: return 0.30f;
            }
        }

        private static float GetRecoverDuration(BossAttackKind kind)
        {
            switch (kind)
            {
                case BossAttackKind.ChargeDash: return 0.95f;
                case BossAttackKind.GroundSlamAoE: return 1.15f;
                case BossAttackKind.BulletBarrage: return 0.90f;
                default: return 0.80f;
            }
        }

        public void ForceNextAttackKind(BossAttackKind kind)
        {
            CurrentAttackKind = kind;
            RemainingComboHits = (kind == BossAttackKind.MeleeCombo && HasEnteredPhaseTwo) ? 1 : 0;
        }

        public void ApplyParryStagger(float reflectDamage = 20f)
        {
            if (IsDefeated) return;
            Phase = BossPhase.Staggered;
            PhaseDuration = CombatMath.ParryStaggerDurationSec;
            PhaseTimer = CombatMath.ParryStaggerDurationSec;
            AttackStrikeFired = false;
            RemainingComboHits = 0;
            if (reflectDamage > 0f)
            {
                TakeDamage(reflectDamage);
            }
        }

        public void ApplyParryStaggerWithSkillBonus(float baseReflect = 25f)
        {
            float bonus = baseReflect + MaxHp * CombatMath.ParryReflectBossMaxHpPercent;
            ApplyParryStagger(bonus);
        }

        public bool TakeDamage(float amount)
        {
            if (IsDefeated || amount <= 0f)
            {
                return false;
            }

            float mult = Phase == BossPhase.Staggered ? 1.5f : 1.0f;
            CurrentHp = Math.Max(0f, CurrentHp - amount * mult);

            if (EnableAdvancedMoveset && !HasEnteredPhaseTwo && CurrentHp > 0f && CurrentHp <= MaxHp * 0.5f)
            {
                HasEnteredPhaseTwo = true;
                _pendingPhaseTwoNotify = true;
            }

            if (CurrentHp <= 0f)
            {
                Phase = BossPhase.Defeated;
                PhaseTimer = 0f;
                return true;
            }

            return false;
        }

        private void SetPhase(BossPhase next, float duration, BossTickResult result)
        {
            Phase = next;
            PhaseDuration = duration;
            PhaseTimer = duration;
            result.PhaseChanged = true;
            result.NewPhase = next;
        }
    }
}

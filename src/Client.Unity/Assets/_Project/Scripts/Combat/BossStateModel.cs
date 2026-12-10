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

    public class BossTickResult
    {
        public bool PhaseChanged { get; set; }
        public bool AttackHitTriggered { get; set; }
        public BossPhase NewPhase { get; set; }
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

        public BossPhase Phase { get; private set; } = BossPhase.Idle;
        public float PhaseTimer { get; private set; }
        public bool AttackStrikeFired { get; private set; }

        public bool IsDefeated => Phase == BossPhase.Defeated || CurrentHp <= 0f;

        public BossStateModel(float maxHp = 250f)
        {
            MaxHp = Math.Max(1f, maxHp);
            CurrentHp = MaxHp;
            Phase = BossPhase.Idle;
            PhaseTimer = IdleDuration;
        }

        public void ResetBoss()
        {
            CurrentHp = MaxHp;
            Phase = BossPhase.Idle;
            PhaseTimer = IdleDuration;
            AttackStrikeFired = false;
        }

        public BossTickResult Tick(float deltaTime, bool hasTargetInRange = true)
        {
            var result = new BossTickResult { NewPhase = Phase };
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

            switch (Phase)
            {
                case BossPhase.Idle:
                    if (hasTargetInRange)
                    {
                        SetPhase(BossPhase.Telegraph, TelegraphDuration, result);
                    }
                    else
                    {
                        PhaseTimer = 0.25f;
                    }
                    break;

                case BossPhase.Telegraph:
                    AttackStrikeFired = false;
                    SetPhase(BossPhase.Attack, AttackDuration, result);
                    result.AttackHitTriggered = true;
                    AttackStrikeFired = true;
                    break;

                case BossPhase.Attack:
                    SetPhase(BossPhase.Recover, RecoverDuration, result);
                    break;

                case BossPhase.Recover:
                case BossPhase.Staggered:
                    SetPhase(BossPhase.Idle, IdleDuration, result);
                    break;
            }

            return result;
        }

        public void ApplyParryStagger(float reflectDamage = 20f)
        {
            if (IsDefeated) return;
            Phase = BossPhase.Staggered;
            PhaseTimer = CombatMath.ParryStaggerDurationSec;
            AttackStrikeFired = false;
            if (reflectDamage > 0f)
            {
                TakeDamage(reflectDamage);
            }
        }

        public bool TakeDamage(float amount)
        {
            if (IsDefeated || amount <= 0f)
            {
                return false;
            }

            float mult = Phase == BossPhase.Staggered ? 1.5f : 1.0f;
            CurrentHp = Math.Max(0f, CurrentHp - amount * mult);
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
            PhaseTimer = duration;
            result.PhaseChanged = true;
            result.NewPhase = next;
        }
    }
}

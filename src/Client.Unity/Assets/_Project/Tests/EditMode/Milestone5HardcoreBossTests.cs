using AF.Client.Combat;
using AF.Shared.Math;
using NUnit.Framework;

namespace AF.Client.Tests.EditMode
{
    public class Milestone5HardcoreBossTests
    {
        [Test]
        public void CombatStateModel_LowerDodgeStaminaAllowsSixConsecutiveDodges()
        {
            var model = new CombatStateModel();
            model.ConfigureStats(100f, CombatMath.MaxStamina, 0, 0, 1f, 1f, resetVitals: true);
            Assert.AreEqual(15f, CombatMath.DodgeStaminaCost, 0.01f);

            int dodges = 0;
            for (int i = 0; i < 6; i++)
            {
                Assert.IsTrue(model.TryStartDodge(), $"Dodge #{i + 1} should succeed with 100 Stamina.");
                dodges++;
                model.Tick(CombatMath.DodgeIFrameDurationSec + 0.01f);
            }

            Assert.AreEqual(6, dodges);
            Assert.Less(model.CurrentStamina, CombatMath.DodgeStaminaCost);
        }

        [Test]
        public void BossStateModel_PhaseTwoDeflectVsStanceBreak_AndThreeHitDelayedCombo()
        {
            var boss = new BossStateModel();
            boss.ConfigureEncounter(950f, nightmareMode: false);

            // Phase 1: 1 Parry immediately Staggers
            boss.Tick(1.0f, true, 3.0f);
            Assert.AreEqual(BossPhase.Telegraph, boss.Phase);
            Assert.AreEqual(BossParryOutcome.Staggered, boss.ApplyParryHit(18f));
            Assert.AreEqual(BossPhase.Staggered, boss.Phase);

            // Drop below 50% -> Phase 2 Enrage
            boss.TakeDamage(500f);
            boss.Tick(0.01f, true, 3.0f);
            Assert.IsTrue(boss.HasEnteredPhaseTwo);

            // Recover out of Staggered -> Idle -> Phase 2 MeleeCombo (3-hit chain)
            boss.Tick(CombatMath.ParryStaggerDurationSec + 0.1f, true, 3.0f);
            boss.Tick(0.5f, true, 3.0f); // Fast Phase 2 Idle -> MeleeCombo Telegraph #1
            Assert.AreEqual(BossAttackKind.MeleeCombo, boss.CurrentAttackKind);
            Assert.AreEqual(2, boss.RemainingComboHits);
            Assert.IsFalse(boss.IsCurrentStrikeDelayedFinisher);

            // Hit #1 Parry in Phase 2 -> Deflected (NOT Staggered yet, progress 1/2!)
            Assert.AreEqual(BossParryOutcome.Deflected, boss.ApplyParryHit(18f));
            Assert.AreEqual(1, boss.PhaseTwoParryProgress);
            Assert.AreNotEqual(BossPhase.Staggered, boss.Phase);

            // Advance through chain to Hit #3 -> Delayed Heavy Finisher
            boss.Tick(1.0f, true, 3.0f); // Telegraph 1 -> Attack 1
            boss.Tick(0.5f, true, 3.0f); // Attack 1 -> Telegraph 2
            boss.Tick(0.6f, true, 3.0f); // Telegraph 2 -> Attack 2
            boss.Tick(0.5f, true, 3.0f); // Attack 2 -> Telegraph 3 (Delayed Finisher!)
            Assert.IsTrue(boss.IsCurrentStrikeDelayedFinisher);

            // Second Parry (or Delayed Finisher Parry) breaks Stance -> Staggered!
            Assert.AreEqual(BossParryOutcome.Staggered, boss.ApplyParryHit(18f));
            Assert.AreEqual(BossPhase.Staggered, boss.Phase);
            Assert.AreEqual(0, boss.PhaseTwoParryProgress);
        }

        [Test]
        public void BossStateModel_PhaseTwoFarTargetTriggersLeapSlam_AndNightmareScalesStats()
        {
            var boss = new BossStateModel();
            boss.ConfigureEncounter(1350f, nightmareMode: true);
            Assert.IsTrue(boss.IsNightmareMode);
            Assert.AreEqual(1350f, boss.MaxHp, 0.01f);

            boss.TakeDamage(800f);
            boss.Tick(0.01f, true, 3.0f);
            Assert.IsTrue(boss.HasEnteredPhaseTwo);
            Assert.AreEqual(1.50f, boss.SpeedMultiplier, 0.01f);

            // Phase 1 initial Idle (0.83s in Nightmare) with far target (11m) -> Phase 2 Idle->Telegraph triggers LeapSlam
            boss.Tick(0.95f, false, 11f);
            Assert.AreEqual(BossPhase.Telegraph, boss.Phase);
            Assert.AreEqual(BossAttackKind.LeapSlam, boss.CurrentAttackKind);
            Assert.IsFalse(boss.IsCurrentAttackParryable);
        }

        [Test]
        public void CombatStateModel_SprintConsumesStaminaWhileMoving_AndStopsWhenDepleted()
        {
            var model = new CombatStateModel();
            Assert.AreEqual(CombatMath.MaxStamina, model.CurrentStamina, 0.01f);

            // Stationary while holding Sprint does not activate sprint or consume stamina
            Assert.IsFalse(model.UpdateSprint(wantsSprint: true, isMoving: false, deltaTime: 0.5f));
            Assert.IsFalse(model.IsSprinting);
            Assert.AreEqual(CombatMath.MaxStamina, model.CurrentStamina, 0.01f);

            // Moving while holding Sprint consumes SprintStaminaPerSec * dt
            Assert.IsTrue(model.UpdateSprint(wantsSprint: true, isMoving: true, deltaTime: 0.5f));
            Assert.IsTrue(model.IsSprinting);
            Assert.AreEqual(CombatMath.MaxStamina - CombatMath.SprintStaminaPerSec * 0.5f, model.CurrentStamina, 0.05f);

            // Tick while sprinting does not regenerate stamina
            float staminaBeforeTick = model.CurrentStamina;
            model.Tick(0.2f);
            Assert.AreEqual(staminaBeforeTick, model.CurrentStamina, 0.01f);

            // Drain stamina until depleted
            for (int i = 0; i < 20; i++)
            {
                model.UpdateSprint(wantsSprint: true, isMoving: true, deltaTime: 0.5f);
            }

            Assert.IsFalse(model.IsSprinting);
            Assert.AreEqual(0f, model.CurrentStamina, 0.01f);

            // Releasing Sprint allows stamina to regenerate after StaminaRegenDelaySec
            Assert.IsFalse(model.UpdateSprint(wantsSprint: false, isMoving: true, deltaTime: 0.1f));
            model.Tick(CombatMath.StaminaRegenDelaySec + 0.05f);
            model.Tick(0.25f);
            Assert.Greater(model.CurrentStamina, 0f);
        }
    }
}

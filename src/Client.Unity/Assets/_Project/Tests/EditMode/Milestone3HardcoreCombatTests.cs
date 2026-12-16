using System;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Math;
using NUnit.Framework;
using UnityEngine;

namespace AF.Client.Tests.EditMode
{
    public class Milestone3HardcoreCombatTests
    {
        [Test]
        public void CombatStateModel_ThreeHitCombo_DodgeCancel_AndInputBufferWorkDeterministically()
        {
            var model = new CombatStateModel();
            model.ConfigureStats(100f, 150f, weaponAttackBonus: 25, armorDefenseBonus: 0, attackDamageMultiplier: 1.0f, staminaRegenMultiplier: 1.0f, resetVitals: true);
            model.SetWeaponArchetype(WeaponArchetype.LightSword);

            // Hit 1
            Assert.IsTrue(model.TryStartAttack(out float dmg1, false, 0f));
            Assert.AreEqual(40f, dmg1, 0.01f);
            Assert.IsTrue(model.IsAttackLocked);
            Assert.AreEqual(1, model.ComboStep);

            // Mid-swing lock blocks parry, so buffering parry preserves it across the swing lock
            Assert.IsFalse(model.TryStartParry());
            model.BufferAction(BufferedCombatAction.Parry);
            Assert.AreEqual(BufferedCombatAction.Parry, model.BufferedAction);

            // Advance past AttackLockSec (0.11s) while AttackCooldownSec (0.28s) is still > 0 -> Parry-cancel succeeds!
            model.Tick(0.12f);
            Assert.IsFalse(model.IsAttackLocked);
            Assert.Greater(model.AttackCooldownTimer, 0f);
            Assert.AreEqual(BufferedCombatAction.Parry, model.ConsumeBufferedAction());
            Assert.IsTrue(model.TryStartParry());
            Assert.IsTrue(model.IsParrying);
            Assert.AreEqual(0f, model.AttackCooldownTimer);

            // Emergency Dodge also cancels out cleanly
            Assert.IsTrue(model.TryStartDodge());
            Assert.IsTrue(model.IsInvulnerable);
        }

        [Test]
        public void CombatStateModel_ParryWhiffPenalty_StaminaRefund_AndUnparryableHitBypass()
        {
            var model = new CombatStateModel();
            model.ConfigureStats(100f, 100f, weaponAttackBonus: 0, armorDefenseBonus: 0, attackDamageMultiplier: 1.0f, staminaRegenMultiplier: 1.0f, resetVitals: true);

            // 1. Whiffed parry enters recovery penalty (0.25s)
            Assert.IsTrue(model.TryStartParry());
            model.Tick(CombatMath.ParryActiveWindowSec + 0.02f);
            Assert.IsFalse(model.IsParrying);
            Assert.IsTrue(model.IsInParryRecovery);
            Assert.IsFalse(model.TryStartParry(), "Spam parry must be blocked during whiff recovery.");

            model.Tick(CombatMath.ParryWhiffRecoverySec + 0.05f);
            Assert.IsFalse(model.IsInParryRecovery);

            // 2. Perfect parry against parryable hit refunds stamina
            Assert.IsTrue(model.TryStartParry());
            float stamBeforeParry = model.CurrentStamina;
            var parryRes = model.ReceiveIncomingHit(40f, out _, isParryable: true);
            Assert.AreEqual(HitResolution.Parried, parryRes);
            Assert.AreEqual(stamBeforeParry + CombatMath.ParryStaminaRefund, model.CurrentStamina, 0.01f);
            Assert.IsFalse(model.IsInParryRecovery);

            // 3. Unparryable attack breaks through Parry, yet Dodge i-frames avoid it cleanly
            Assert.IsTrue(model.TryStartParry());
            var breakRes = model.ReceiveIncomingHit(45f, out float taken, isParryable: false);
            Assert.AreEqual(HitResolution.Damaged, breakRes);
            Assert.IsTrue(model.LastHitWasUnparryable);
            Assert.Greater(taken, 0f);

            Assert.IsTrue(model.TryStartDodge());
            var dodgeRes = model.ReceiveIncomingHit(45f, out float dodgedDmg, isParryable: false);
            Assert.AreEqual(HitResolution.Dodged, dodgeRes);
            Assert.AreEqual(0f, dodgedDmg);
        }

        [Test]
        public void CombatStateModel_RiposteBonusAndPowerProgression_Level1SkillVsMasterwork()
        {
            const float bossMaxHp = 520f;

            // Level 1 Unarmed/Starter: dies in 3 boss hits (38/42/48), yet Riposte deals massive % MaxHP burst!
            var lv1 = new CombatStateModel();
            lv1.ConfigureStats(100f, 100f, weaponAttackBonus: 0, armorDefenseBonus: 0, attackDamageMultiplier: 1.0f, staminaRegenMultiplier: 1.0f, resetVitals: true);
            Assert.IsTrue(lv1.TryStartAttack(out float riposteDmg, targetIsStaggered: true, bossMaxHp: bossMaxHp));
            Assert.IsTrue(lv1.LastAttackWasRiposte);
            Assert.GreaterOrEqual(riposteDmg, 70f, "SL1 Riposte must deal heavy skill reward damage.");

            // Masterwork Greatsword + Mythril Aegis + Golden Feast: ~4-5x DPS & tanks ~9-10+ hits
            var endgame = new CombatStateModel();
            endgame.ConfigureStats(150f, 125f, weaponAttackBonus: 61, armorDefenseBonus: 41, attackDamageMultiplier: 1.30f, staminaRegenMultiplier: 1.30f, resetVitals: true);
            endgame.SetWeaponArchetype(WeaponArchetype.HeavyGreatsword);

            Assert.IsTrue(endgame.TryStartAttack(out float chargedDmg, targetIsStaggered: false, bossMaxHp: bossMaxHp, isCharged: true));
            Assert.Greater(chargedDmg, 180f);

            int hitsSurvived = 0;
            while (!endgame.IsDead && hitsSurvived < 20)
            {
                endgame.ReceiveIncomingHit(40f, out _);
                hitsSurvived++;
            }
            Assert.GreaterOrEqual(hitsSurvived, 9, "Endgame tank gear should absorb 9+ boss hits.");
        }

        [Test]
        public void CombatStateModel_HealingFlask_HealsInterruptsAndRefills()
        {
            var model = new CombatStateModel();
            model.ConfigureStats(120f, 100f, 0, 0, 1f, 1f, resetVitals: true);
            model.ReceiveIncomingHit(70f, out _);
            Assert.AreEqual(50f, model.CurrentHp, 0.01f);

            // Successful flask drink
            Assert.IsTrue(model.TryStartFlask());
            Assert.IsTrue(model.IsDrinkingFlask);
            model.Tick(CombatMath.FlaskDrinkDurationSec + 0.02f);
            Assert.IsTrue(model.FlaskCompletedThisTick);
            Assert.AreEqual(2, model.FlaskCharges);
            Assert.AreEqual(50f + CombatMath.FlaskHealAmount, model.CurrentHp, 0.01f);

            // Interrupted flask drink on hit
            Assert.IsTrue(model.TryStartFlask());
            model.ReceiveIncomingHit(10f, out _);
            Assert.IsTrue(model.FlaskInterruptedThisTick);
            Assert.IsFalse(model.IsDrinkingFlask);
            Assert.AreEqual(2, model.FlaskCharges);

            model.RefillFlasks();
            Assert.AreEqual(CombatMath.MaxFlaskCharges, model.FlaskCharges);
        }

        [Test]
        public void BossStateModel_AdvancedMoveset_CoversAllFourMovesAndPhaseTwoEnrage()
        {
            var boss = new BossStateModel(520f)
            {
                EnableAdvancedMoveset = true
            };
            boss.ResetBoss();

            // Close range cycles MeleeCombo -> GroundSlamAoE -> MeleeCombo -> BulletBarrage
            boss.Tick(1.0f, true, 3.0f); // Idle (0.95s) -> Telegraph (MeleeCombo, 0.85s)
            Assert.AreEqual(BossPhase.Telegraph, boss.Phase);
            Assert.AreEqual(BossAttackKind.MeleeCombo, boss.CurrentAttackKind);
            Assert.IsTrue(boss.IsCurrentAttackParryable);

            boss.Tick(0.90f, true, 3.0f); // Telegraph -> Attack (0.30s)
            Assert.AreEqual(BossPhase.Attack, boss.Phase);
            boss.Tick(0.35f, true, 3.0f); // Attack -> Recover (0.80s)
            Assert.AreEqual(BossPhase.Recover, boss.Phase);
            boss.Tick(0.85f, true, 3.0f); // Recover -> Idle (0.95s)
            Assert.AreEqual(BossPhase.Idle, boss.Phase);
            boss.Tick(1.0f, true, 3.0f); // Idle -> Telegraph (GroundSlamAoE)
            Assert.AreEqual(BossPhase.Telegraph, boss.Phase);
            Assert.AreEqual(BossAttackKind.GroundSlamAoE, boss.CurrentAttackKind);
            Assert.IsFalse(boss.IsCurrentAttackParryable);

            // Long range triggers ChargeDash
            boss.ResetBoss();
            boss.Tick(1.0f, false, 8.0f);
            Assert.AreEqual(BossAttackKind.ChargeDash, boss.CurrentAttackKind);
            Assert.IsTrue(boss.IsCurrentAttackParryable);

            // Drop below 50% HP -> Phase 2 Enrage triggered
            boss.TakeDamage(300f);
            Assert.IsTrue(boss.IsPhaseTwo);
            Assert.IsTrue(boss.HasEnteredPhaseTwo);
            var tick = boss.Tick(0.01f, true, 3.0f);
            Assert.IsTrue(tick.PhaseTwoTriggered);
            Assert.Greater(boss.SpeedMultiplier, 1.1f);
        }

        [Test]
        public void GameSessionState_ActiveWeaponSwap_UsesActiveWeaponStatsWithoutStackingOffhand()
        {
            var sessionObj = new GameObject("TestSession_M3");
            var session = sessionObj.AddComponent<GameSessionState>();
            try
            {
                session.SetProfile(new PlayerProfileDto
                {
                    Equipment = new System.Collections.Generic.List<EquipmentInstanceDto>
                    {
                        new EquipmentInstanceDto
                        {
                            Id = Guid.NewGuid(),
                            ItemId = "equip_iron_blade",
                            AttackBonus = 25,
                            Durability = 100,
                            MaxDurability = 100,
                            IsEquipped = true,
                            EquippedSlot = EquippedSlotKind.PrimaryWeapon
                        },
                        new EquipmentInstanceDto
                        {
                            Id = Guid.NewGuid(),
                            ItemId = "equip_arcane_staff",
                            AttackBonus = 48,
                            Durability = 100,
                            MaxDurability = 100,
                            IsEquipped = true,
                            EquippedSlot = EquippedSlotKind.SecondaryWeapon
                        },
                        new EquipmentInstanceDto
                        {
                            Id = Guid.NewGuid(),
                            ItemId = "equip_mythril_aegis",
                            DefenseBonus = 30,
                            Durability = 100,
                            MaxDurability = 100,
                            IsEquipped = true,
                            EquippedSlot = EquippedSlotKind.Armor
                        }
                    }
                });

                Assert.AreEqual(EquippedSlotKind.PrimaryWeapon, session.ActiveWeaponSlot);
                Assert.AreEqual(WeaponArchetype.LightSword, session.GetActiveWeaponArchetype());
                var s1 = session.GetEffectiveCombatStats();
                Assert.AreEqual(25, s1.AttackBonus);
                Assert.AreEqual(30, s1.DefenseBonus);

                Assert.AreEqual(EquippedSlotKind.SecondaryWeapon, session.SwapActiveWeaponSlot());
                Assert.AreEqual(WeaponArchetype.RangedBowStaff, session.GetActiveWeaponArchetype());
                var s2 = session.GetEffectiveCombatStats();
                Assert.AreEqual(48, s2.AttackBonus);
                Assert.AreEqual(30, s2.DefenseBonus);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(sessionObj);
            }
        }

        [Test]
        public void CombatStateModel_TapParryVsHoldGuard_BlocksDamageDrainsStaminaAndBreaksGuard()
        {
            var model = new CombatStateModel();
            model.ConfigureStats(100f, 100f, 0, 0, 1.0f, 1.0f, resetVitals: true);

            // Tap parry: immediate Sekiro deflect window on press, stays active after fast release
            Assert.IsTrue(model.TryBeginGuardOrParry());
            Assert.IsTrue(model.IsParrying);
            Assert.IsFalse(model.IsBlocking);
            Assert.IsTrue(model.ReleaseGuard());
            Assert.IsFalse(model.IsBlocking);
            Assert.IsTrue(model.IsParrying);
            Assert.AreEqual(HitResolution.Parried, model.ReceiveIncomingHit(25f, out float parriedDmg, isParryable: true));
            Assert.AreEqual(0f, parriedDmg, 0.001f);

            // Hold guard: holding past ParryActiveWindowSec transitions smoothly into continuous IsBlocking without whiff recovery
            Assert.IsTrue(model.TryBeginGuardOrParry());
            model.Tick(CombatMath.ParryActiveWindowSec + 0.05f);
            Assert.IsFalse(model.IsParrying);
            Assert.IsFalse(model.IsInParryRecovery);
            Assert.IsTrue(model.IsBlocking);
            float stamBeforeBlock = model.CurrentStamina;
            Assert.AreEqual(HitResolution.Blocked, model.ReceiveIncomingHit(30f, out float blockedDmg, isParryable: true));
            Assert.AreEqual(0f, blockedDmg, 0.001f);
            Assert.AreEqual(100f, model.CurrentHp, 0.001f);
            Assert.Less(model.CurrentStamina, stamBeforeBlock);
            Assert.IsTrue(model.IsBlocking);

            // Wait longer than StaminaRegenDelaySec while still holding guard -> stamina must NOT regen
            float stamAfterFirstBlock = model.CurrentStamina;
            model.Tick(CombatMath.StaminaRegenDelaySec + 0.4f);
            Assert.AreEqual(stamAfterFirstBlock, model.CurrentStamina, 0.001f);

            // Deplete stamina on blocked hit -> Guard Break + Stun
            HitResolution finalRes = HitResolution.Blocked;
            for (int i = 0; i < 6 && finalRes == HitResolution.Blocked; i++)
            {
                finalRes = model.ReceiveIncomingHit(50f, out _, isParryable: true);
            }

            Assert.AreEqual(HitResolution.Damaged, finalRes);
            Assert.IsTrue(model.LastHitCausedGuardBreak);
            Assert.IsFalse(model.IsBlocking);
            Assert.IsTrue(model.IsStunned);
            Assert.IsTrue(model.IsIncapacitated);
            Assert.Less(model.CurrentHp, 100f);
            Assert.IsFalse(model.TryStartAttack(out _));
            Assert.IsFalse(model.TryStartDodge());
            Assert.IsFalse(model.TryBeginGuardOrParry());

            // Recover from Guard Break Stun after duration
            model.Tick(CombatStateModel.DefaultGuardBreakStunDurationSec + 0.05f);
            Assert.IsFalse(model.IsStunned);
            Assert.IsFalse(model.IsIncapacitated);
            model.Tick(CombatMath.StaminaRegenDelaySec + 0.5f);
            Assert.IsTrue(model.TryStartDodge());
        }

        [Test]
        public void CombatStateModel_Knockdown_ImmuneWhileLyingDown_VulnerableAndDodgeCancellableWhenGettingUp()
        {
            var model = new CombatStateModel();
            model.ConfigureStats(200f, 100f, 0, 0, 1.0f, 1.0f, resetVitals: true);

            // Unparryable heavy hit triggers knockdown
            var firstHit = model.ReceiveIncomingHit(25f, out float firstTaken, isParryable: false, causesKnockdown: true);
            Assert.AreEqual(HitResolution.Damaged, firstHit);
            Assert.Greater(firstTaken, 0f);
            Assert.IsTrue(model.LastHitCausedKnockdown);
            Assert.IsTrue(model.IsKnockedDown);
            Assert.IsFalse(model.IsGettingUp);
            Assert.IsFalse(model.TryStartDodge(), "Cannot dodge-cancel FallingDown state.");
            Assert.IsFalse(model.TryStartAttack(out _));

            // Further hits while lying flat are completely immune
            float hpBeforeFollowup = model.CurrentHp;
            var whileDownRes = model.ReceiveIncomingHit(40f, out float immuneDmg, isParryable: true, causesKnockdown: false);
            Assert.AreEqual(HitResolution.Immune, whileDownRes);
            Assert.AreEqual(0f, immuneDmg, 0.001f);
            Assert.AreEqual(hpBeforeFollowup, model.CurrentHp, 0.001f);

            // Transition to GettingUp: NO LONGER immune, CAN dodge-cancel
            model.Tick(CombatStateModel.DefaultKnockdownDurationSec + 0.02f);
            Assert.IsFalse(model.IsKnockedDown);
            Assert.IsTrue(model.IsGettingUp);

            var hitWhileGettingUp = model.ReceiveIncomingHit(20f, out float getUpDmg, isParryable: true, causesKnockdown: false);
            Assert.AreEqual(HitResolution.Damaged, hitWhileGettingUp);
            Assert.Greater(getUpDmg, 0f);

            // Test dodge-cancel specifically during GettingUp
            model.ReceiveIncomingHit(10f, out _, isParryable: false, causesKnockdown: true);
            model.Tick(CombatStateModel.DefaultKnockdownDurationSec + 0.02f);
            Assert.IsTrue(model.IsGettingUp);
            Assert.IsTrue(model.TryStartDodge(), "Must be able to dodge-cancel GettingUp animation.");
            Assert.IsFalse(model.IsGettingUp);
            Assert.IsTrue(model.IsInvulnerable);
        }
    }
}

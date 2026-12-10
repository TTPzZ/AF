using System;
using System.Collections.Generic;
using AF.Client.Combat;
using AF.Shared.Catalog;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Math;
using NUnit.Framework;

namespace AF.Client.Tests.EditMode
{
    public class CombatAndBossModelTests
    {
        [Test]
        public void CombatStateModel_DodgeIFrames_ParryWindow_AndStaminaRegenWorkDeterministically()
        {
            var model = new CombatStateModel();
            model.ConfigureStats(130f, 115f, weaponAttackBonus: 25, armorDefenseBonus: 10, attackDamageMultiplier: 1.2f, staminaRegenMultiplier: 1.25f, resetVitals: true);

            Assert.AreEqual(130f, model.CurrentHp);
            Assert.AreEqual(115f, model.CurrentStamina);

            // Attack consumes stamina and scales by weapon + buff multiplier: (15 + 25) * 1.2 = 48
            Assert.IsTrue(model.TryStartAttack(out float dmg));
            Assert.AreEqual(48f, dmg, 0.01f);
            Assert.AreEqual(115f - CombatMath.AttackStaminaCost, model.CurrentStamina, 0.01f);

            // Dodge grants i-frames and negates incoming hit
            Assert.IsTrue(model.TryStartDodge());
            Assert.IsTrue(model.IsInvulnerable);
            Assert.AreEqual(HitResolution.Dodged, model.ReceiveIncomingHit(40f, out float dodgedDmg));
            Assert.AreEqual(0f, dodgedDmg);
            Assert.AreEqual(130f, model.CurrentHp);

            // Advance past dodge i-frames (0.35s), start parry
            model.Tick(0.40f);
            Assert.IsFalse(model.IsInvulnerable);

            Assert.IsTrue(model.TryStartParry());
            Assert.IsTrue(model.IsParrying);
            Assert.AreEqual(HitResolution.Parried, model.ReceiveIncomingHit(40f, out float parriedDmg));
            Assert.AreEqual(0f, parriedDmg);
            Assert.IsFalse(model.IsParrying);

            // During StaminaRegenDelaySec (0.8s) stamina shouldn't regen, then regens on subsequent ticks
            float stamBefore = model.CurrentStamina;
            model.Tick(0.4f);
            Assert.AreEqual(stamBefore, model.CurrentStamina, 0.01f);

            model.Tick(0.45f); // finishes remaining 0.4s delay
            model.Tick(0.5f);  // regens stamina
            Assert.Greater(model.CurrentStamina, stamBefore);
        }

        [Test]
        public void BossStateModel_TelegraphAttackRecover_AndParryStaggerLifecycle()
        {
            var boss = new BossStateModel(200f)
            {
                IdleDuration = 1.0f,
                TelegraphDuration = 1.0f,
                AttackDuration = 0.5f,
                RecoverDuration = 1.0f
            };
            boss.ResetBoss();

            Assert.AreEqual(BossPhase.Idle, boss.Phase);

            // Idle -> Telegraph
            var t1 = boss.Tick(1.0f, hasTargetInRange: true);
            Assert.IsTrue(t1.PhaseChanged);
            Assert.AreEqual(BossPhase.Telegraph, boss.Phase);

            // Telegraph -> Attack (fires hit)
            var t2 = boss.Tick(1.0f, hasTargetInRange: true);
            Assert.AreEqual(BossPhase.Attack, boss.Phase);
            Assert.IsTrue(t2.AttackHitTriggered);

            // Attack -> Recover -> Idle
            boss.Tick(0.5f, hasTargetInRange: true);
            Assert.AreEqual(BossPhase.Recover, boss.Phase);
            boss.Tick(1.0f, hasTargetInRange: true);
            Assert.AreEqual(BossPhase.Idle, boss.Phase);

            // Parry stagger sets Staggered first, so reflectDamage (20) also gets 1.5x stagger mult => 200 - 30 = 170
            boss.ApplyParryStagger(20f);
            Assert.AreEqual(BossPhase.Staggered, boss.Phase);
            Assert.AreEqual(170f, boss.CurrentHp, 0.01f);

            boss.TakeDamage(120f); // 120 * 1.5 = 180 -> defeated!
            Assert.IsTrue(boss.IsDefeated);
            Assert.AreEqual(BossPhase.Defeated, boss.Phase);
        }

        [Test]
        public void SoftcoreDeath_ClearsBuff_DropsTripLoot_ReducesDurabilityWithoutRemovingZeroDurabilityGear()
        {
            var weapon = new EquipmentInstanceDto
            {
                Id = Guid.NewGuid(),
                ItemId = "equip_iron_blade",
                QualityTier = QualityTier.Fine,
                AttackBonus = 28,
                Durability = 5,
                MaxDurability = 110,
                IsEquipped = true
            };

            var tripLoot = new List<InventoryStackDto>
            {
                new InventoryStackDto { ItemId = "ore_iron", Quantity = 4 },
                new InventoryStackDto { ItemId = "drop_boss_core", Quantity = 1 }
            };

            var buff = new ActiveBuffDto
            {
                SourceItemId = "food_hearty_stew",
                MaxHpBonus = 30,
                ExpiresAtUtc = DateTime.UtcNow.AddMinutes(5)
            };

            var equipped = new List<EquipmentInstanceDto> { weapon };
            var result = CombatMath.ApplySoftcoreDeath(equipped, tripLoot, buff);

            Assert.IsTrue(result.ActiveBuffCleared);
            Assert.AreEqual(string.Empty, buff.SourceItemId);
            Assert.AreEqual(0, buff.MaxHpBonus);
            Assert.AreEqual(1, result.GearDamagedCount);
            Assert.AreEqual(1, equipped.Count);
            Assert.AreEqual(0, weapon.Durability);
            Assert.IsEmpty(tripLoot);
            Assert.AreEqual(2, result.DroppedLootBag.Count);

            // Zero-durability crafted gear stays owned and retains reduced stats (50% = 14)
            var eff = CombatMath.GetEffectiveEquipmentStats(weapon);
            Assert.AreEqual(14, eff.AttackBonus);

            // Verify CraftingMath tier progression
            var bladeItem = GameCatalog.Items["equip_iron_blade"];
            Assert.AreEqual(QualityTier.Common, CraftingMath.ComputeCraftedStats(bladeItem, 1).Tier);
            Assert.AreEqual(QualityTier.Fine, CraftingMath.ComputeCraftedStats(bladeItem, 3).Tier);
            Assert.AreEqual(QualityTier.Superior, CraftingMath.ComputeCraftedStats(bladeItem, 6).Tier);
            Assert.AreEqual(QualityTier.Masterwork, CraftingMath.ComputeCraftedStats(bladeItem, 11).Tier);
        }
    }
}

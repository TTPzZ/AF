using System;
using System.Collections;
using System.Collections.Generic;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Math;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace AF.Client.Tests.PlayMode
{
    public class Milestone3CombatPlayModeTests : InputTestFixture
    {
        private readonly List<GameObject> _createdObjects = new List<GameObject>();
        private Keyboard _keyboard;
        private Mouse _mouse;

        public override void Setup()
        {
            base.Setup();
#if UNITY_EDITOR
            currentTime = Math.Max(EditorApplication.timeSinceStartup, Time.realtimeSinceStartupAsDouble) + 1000.0;
#endif
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            for (int i = CombatProjectile.ActiveProjectiles.Count - 1; i >= 0; i--)
            {
                if (CombatProjectile.ActiveProjectiles[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(CombatProjectile.ActiveProjectiles[i].gameObject);
                }
            }

            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();

            var feedback = GameObject.Find("AFCombatFeedbackManager");
            if (feedback != null) UnityEngine.Object.DestroyImmediate(feedback);

            var uiRoot = GameObject.Find("AFUIRoot");
            if (uiRoot != null) UnityEngine.Object.DestroyImmediate(uiRoot);

            var es = GameObject.Find("EventSystem");
            if (es != null) UnityEngine.Object.DestroyImmediate(es);

            var sessionObj = GameObject.Find("GameSessionState");
            if (sessionObj != null) UnityEngine.Object.DestroyImmediate(sessionObj);

            base.TearDown();
            yield return null;
        }

        private static InputActionAsset LoadPlayerControls()
        {
#if UNITY_EDITOR
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Project/InputActions/PlayerControls.inputactions");
            if (asset != null) return UnityEngine.Object.Instantiate(asset);
#endif
            throw new InvalidOperationException("Could not load PlayerControls.inputactions");
        }

        [UnityTest]
        public IEnumerator SwapWeapon_QKey_And_RangedProjectile_And_HealingFlask_WorkInArena()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "ArenaFloor";
            ground.transform.localScale = new Vector3(5f, 1f, 5f);
            _createdObjects.Add(ground);

            var camObj = new GameObject("ArenaCamera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            camObj.transform.position = new Vector3(0f, 16f, 0f);
            camObj.transform.LookAt(Vector3.zero, Vector3.forward);
            _createdObjects.Add(camObj);

            var session = GameSessionState.Instance;
            session.ClearAuth();
            session.SetProfile(new PlayerProfileDto
            {
                Id = Guid.NewGuid(),
                DisplayName = "CombatTester",
                Equipment = new List<EquipmentInstanceDto>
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
                        AttackBonus = 40,
                        Durability = 100,
                        MaxDurability = 100,
                        IsEquipped = true,
                        EquippedSlot = EquippedSlotKind.SecondaryWeapon
                    }
                }
            });

            var playerGo = new GameObject("Hero");
            playerGo.tag = "Player";
            playerGo.transform.position = new Vector3(0f, 1f, -4f);
            playerGo.AddComponent<CharacterController>();
            var player = playerGo.AddComponent<PlayerCombatController>();
            player.SetInputActionAsset(LoadPlayerControls());
            _createdObjects.Add(playerGo);

            var bossGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bossGo.name = "SentinelBoss";
            bossGo.tag = "Boss";
            bossGo.transform.position = new Vector3(0f, 1f, 5f);
            var boss = bossGo.AddComponent<BossTelegraphAI>();
            _createdObjects.Add(bossGo);

            yield return null;

            // Aim at distant boss (9m away -> melee would miss, ranged must hit)
            Vector3 bossScreen = cam.WorldToScreenPoint(bossGo.transform.position);
            Set(_mouse.position, new Vector2(bossScreen.x, bossScreen.y));
            yield return null;

            Assert.AreEqual(WeaponArchetype.LightSword, player.CombatModel.ActiveArchetype);

            // Press Q -> swap to Arcane Staff (RangedBowStaff)
            Press(_keyboard.qKey);
            yield return null;
            Release(_keyboard.qKey);
            Assert.AreEqual(WeaponArchetype.RangedBowStaff, player.CombatModel.ActiveArchetype);

            // Left click -> fires CombatProjectile toward boss and damages boss!
            float bossHpBefore = boss.Model.CurrentHp;
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);

            float waitElapsed = 0f;
            while (boss.Model.CurrentHp >= bossHpBefore && waitElapsed < 1.2f)
            {
                waitElapsed += Time.deltaTime;
                yield return null;
            }
            Assert.Less(boss.Model.CurrentHp, bossHpBefore, "Ranged projectile fired by Arcane Staff must damage distant boss.");

            // Take unparryable damage while parrying, then drink Healing Flask with F
            Press(_mouse.rightButton);
            yield return null;
            bool rbtnDuringHold = _mouse.rightButton.isPressed;
            Release(_mouse.rightButton);
            Assert.IsTrue(
                player.CombatModel.IsParrying,
                $"Expected IsParrying=true after RMB parry press (rbtnHold={rbtnDuringHold}, inputTime={currentTime:F3}).");

            var unparryableRes = player.ReceiveBossAttack(45f, boss, isParryable: false);
            Assert.AreEqual(HitResolution.Damaged, unparryableRes);
            float hpAfterHit = player.CombatModel.CurrentHp;
            Assert.Less(hpAfterHit, CombatMath.MaxHp);
            Assert.IsTrue(player.CombatModel.IsKnockedDown, "Unparryable boss hit should knock player down.");
            player.CombatModel.Tick(CombatStateModel.DefaultKnockdownDurationSec + 0.02f);
            player.CombatModel.Tick(CombatStateModel.DefaultGettingUpDurationSec + 0.02f);
            yield return null;

            Press(_keyboard.fKey);
            yield return null;
            Release(_keyboard.fKey);

            float flaskElapsed = 0f;
            while (flaskElapsed < CombatMath.FlaskDrinkDurationSec + 0.12f)
            {
                flaskElapsed += Time.deltaTime;
                yield return null;
            }
            Assert.Greater(player.CombatModel.CurrentHp, hpAfterHit, "Pressing F should complete flask drink and restore HP.");
            Assert.AreEqual(CombatMath.MaxFlaskCharges - 1, player.CombatModel.FlaskCharges);

            // Damage boss past 50% -> enters Phase 2 Enraged
            boss.ApplyPlayerHit(boss.Model.CurrentHp * 0.6f);
            yield return null;
            Assert.IsTrue(boss.Model.HasEnteredPhaseTwo);
        }
    }
}

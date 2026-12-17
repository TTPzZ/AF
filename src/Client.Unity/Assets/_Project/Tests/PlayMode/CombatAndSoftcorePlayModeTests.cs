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
    public class CombatAndSoftcorePlayModeTests : InputTestFixture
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
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();

            var bags = UnityEngine.Object.FindObjectsByType<DeathLootBag>(FindObjectsSortMode.None);
            foreach (var bag in bags)
            {
                if (bag != null) UnityEngine.Object.DestroyImmediate(bag.gameObject);
            }

            var sessionObj = GameObject.Find("GameSessionState");
            if (sessionObj != null)
            {
                UnityEngine.Object.DestroyImmediate(sessionObj);
            }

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
        public IEnumerator InputActions_DriveWasdMove_MouseAim_DodgeIFrames_ParryStagger_AndAttackOnBoss()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "TestGround";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(5f, 1f, 5f);
            _createdObjects.Add(ground);

            var camObj = new GameObject("TestCamera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            camObj.transform.position = new Vector3(0f, 14f, 0f);
            camObj.transform.LookAt(Vector3.zero, Vector3.forward);
            _createdObjects.Add(camObj);

            var playerGo = new GameObject("TestPlayer");
            playerGo.tag = "Player";
            playerGo.transform.position = new Vector3(0f, 1f, 0f);
            playerGo.AddComponent<CharacterController>();
            var player = playerGo.AddComponent<PlayerCombatController>();
            player.SetInputActionAsset(LoadPlayerControls());
            _createdObjects.Add(playerGo);

            var bossGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bossGo.name = "TestBoss";
            bossGo.tag = "Boss";
            bossGo.transform.position = new Vector3(0f, 1f, 2.2f);
            var boss = bossGo.AddComponent<BossTelegraphAI>();
            _createdObjects.Add(bossGo);

            yield return null;

            // 0a. Verify WASD Move input displaces player along +X and +Z
            Vector3 startPos = playerGo.transform.position;
            Vector3 bossScreenPos = cam.WorldToScreenPoint(bossGo.transform.position);
            Set(_mouse.position, new Vector2(bossScreenPos.x, bossScreenPos.y));
            Press(_keyboard.wKey);
            Press(_keyboard.dKey);
            for (int i = 0; i < 4; i++)
            {
                yield return null;
            }
            Release(_keyboard.wKey);
            Release(_keyboard.dKey);

            Assert.Greater(playerGo.transform.position.z, startPos.z + 0.05f, "W key should move player toward +Z.");
            Assert.Greater(playerGo.transform.position.x, startPos.x + 0.05f, "D key should move player toward +X.");

            // Reposition near boss and verify <Mouse>/position aims facing direction toward mouse raycast
            var cc = playerGo.GetComponent<CharacterController>();
            cc.enabled = false;
            playerGo.transform.position = new Vector3(0f, 1f, 0f);
            Physics.SyncTransforms();
            cc.enabled = true;

            Vector3 rightTargetScreen = cam.WorldToScreenPoint(new Vector3(4f, 1f, 0f));
            Set(_mouse.position, new Vector2(rightTargetScreen.x, rightTargetScreen.y));
            yield return null;
            Assert.Greater(playerGo.transform.forward.x, 0.7f, "Mouse position to the right should aim player toward +X.");

            // Aim back at boss before dodge/parry/attack
            bossScreenPos = cam.WorldToScreenPoint(bossGo.transform.position);
            Set(_mouse.position, new Vector2(bossScreenPos.x, bossScreenPos.y));
            yield return null;

            // 1. Trigger Dodge via Spacebar -> IsInvulnerable = true -> boss attack dodged
            Press(_keyboard.spaceKey);
            yield return null;
            Release(_keyboard.spaceKey);

            Assert.IsTrue(player.CombatModel.IsInvulnerable, "Spacebar should trigger Dodge i-frames.");
            var dodgeRes = player.ReceiveBossAttack(40f, boss);
            Assert.AreEqual(HitResolution.Dodged, dodgeRes);
            Assert.AreEqual(CombatMath.MaxHp, player.CombatModel.CurrentHp, 0.01f);

            // Wait for dodge i-frame duration (0.35s) to expire
            float elapsed = 0f;
            while (elapsed < 0.42f)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
            Assert.IsFalse(player.CombatModel.IsInvulnerable);

            // 2. Trigger Parry via Right Mouse Button -> negates boss attack & staggers boss
            Press(_mouse.rightButton);
            yield return null;
            Release(_mouse.rightButton);

            Assert.IsTrue(player.CombatModel.IsParrying, "Right mouse button should activate Parry window.");
            var parryRes = player.ReceiveBossAttack(40f, boss);
            Assert.AreEqual(HitResolution.Parried, parryRes);
            Assert.AreEqual(BossPhase.Staggered, boss.Model.Phase);
            Assert.Less(boss.Model.CurrentHp, boss.Model.MaxHp);

            // 3. Trigger Attack via Left Mouse Button -> synchronized melee impact hits staggered boss
            float hpBeforeAttack = boss.Model.CurrentHp;
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);

            float hitWaitElapsed = 0f;
            while (boss.Model.CurrentHp >= hpBeforeAttack && hitWaitElapsed < 0.35f)
            {
                hitWaitElapsed += Time.deltaTime;
                yield return null;
            }
            Assert.Less(boss.Model.CurrentHp, hpBeforeAttack, "Left mouse attack should damage boss in front of player.");
        }

        [UnityTest]
        public IEnumerator SoftcoreDeath_SpawnsRecoverableLootBag_ClearsBuff_ReducesDurability_AndKeepsCraftedGear()
        {
            var session = GameSessionState.Instance;
            session.ClearAuth();

            var craftedSword = new EquipmentInstanceDto
            {
                Id = Guid.NewGuid(),
                ItemId = "equip_iron_blade",
                QualityTier = QualityTier.Superior,
                AttackBonus = 30,
                Durability = 100,
                MaxDurability = 120,
                IsEquipped = true,
                CrafterName = "MasterSmith"
            };

            session.SetProfile(new PlayerProfileDto
            {
                Id = Guid.NewGuid(),
                Username = "play_hero",
                DisplayName = "PlayHero",
                ActiveBuff = new ActiveBuffDto
                {
                    SourceItemId = "food_hearty_stew",
                    MaxHpBonus = 30,
                    MaxStaminaBonus = 15,
                    ExpiresAtUtc = DateTime.UtcNow.AddMinutes(5)
                },
                Equipment = new List<EquipmentInstanceDto> { craftedSword }
            });
            session.AddTripLoot("ore_iron", 3);
            session.AddTripLoot("drop_boss_core", 1);

            var survivalObj = new GameObject("SoftcoreSurvival");
            var survival = survivalObj.AddComponent<SoftcoreSurvivalSystem>();
            _createdObjects.Add(survivalObj);

            var playerGo = new GameObject("TestPlayer");
            playerGo.tag = "Player";
            playerGo.transform.position = new Vector3(5f, 1f, 6f);
            var cc = playerGo.AddComponent<CharacterController>();
            var player = playerGo.AddComponent<PlayerCombatController>();
            _createdObjects.Add(playerGo);

            yield return null;

            Assert.AreEqual(130f, player.CombatModel.MaxHp, 0.01f);

            // Inflict lethal boss hit
            var res = player.ReceiveBossAttack(999f);
            Assert.AreEqual(HitResolution.Died, res);
            yield return null;
            yield return null;

            // Player with active CharacterController must be teleported to SoftcoreSurvivalSystem respawnPosition (0, 1, -8)
            Vector3 expectedRespawn = new Vector3(0f, 1f, -8f);
            Assert.IsTrue(cc.enabled, "CharacterController must remain enabled after death teleport.");
            Assert.Less(Vector3.Distance(playerGo.transform.position, expectedRespawn), 0.5f,
                $"Expected player teleported to {expectedRespawn}, actual {playerGo.transform.position}");

            // Buff cleared, trip loot moved to DeathLootBag, crafted gear preserved with -10 durability
            Assert.IsNull(session.Profile.ActiveBuff);
            Assert.AreEqual(0, session.TripLoot.Count);
            Assert.AreEqual(1, session.Profile.Equipment.Count);
            Assert.IsTrue(session.Profile.Equipment[0].IsEquipped);
            Assert.AreEqual(90, session.Profile.Equipment[0].Durability);

            var bag = UnityEngine.Object.FindFirstObjectByType<DeathLootBag>();
            Assert.IsNotNull(bag, "Softcore death must drop a recoverable DeathLootBag.");
            Assert.AreEqual(2, bag.Contents.Count);

            // Recover loot bag via Interact
            bag.Interact(playerGo);
            yield return null;
            Assert.AreEqual(2, session.TripLoot.Count);
        }
    }
}

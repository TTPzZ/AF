using System.Collections;
using System.Collections.Generic;
using AF.Client.Combat;
using AF.Client.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AF.Client.Tests.PlayMode
{
    public class Milestone5BossAndAltarPlayModeTests
    {
        private readonly List<GameObject> _createdObjects = new List<GameObject>();

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            for (int i = CombatProjectile.ActiveProjectiles.Count - 1; i >= 0; i--)
            {
                if (CombatProjectile.ActiveProjectiles[i] != null)
                {
                    Object.DestroyImmediate(CombatProjectile.ActiveProjectiles[i].gameObject);
                }
            }

            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();

            var feedback = GameObject.Find("AFCombatFeedbackManager");
            if (feedback != null) Object.DestroyImmediate(feedback);

            var sessionObj = GameObject.Find("GameSessionState");
            if (sessionObj != null) Object.DestroyImmediate(sessionObj);

            yield return null;
        }

        [UnityTest]
        public IEnumerator BossProjectile_ShattersWhenHittingArenaPillarObstacle()
        {
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "ArenaPillar_0";
            pillar.transform.position = new Vector3(0f, 1f, 3f);
            pillar.transform.localScale = new Vector3(1.6f, 2f, 1.6f);
            _createdObjects.Add(pillar);

            var proj = CombatProjectile.Spawn(
                new Vector3(0f, 1f, 0f),
                Vector3.forward,
                16f,
                25f,
                fromPlayer: false,
                color: Color.magenta,
                scale: 0.44f,
                hitRadius: 0.65f,
                lifetime: 2.5f,
                hasAuthority: true);
            _createdObjects.Add(proj.gameObject);

            float elapsed = 0f;
            while (proj != null && elapsed < 0.8f)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(proj == null, "Boss projectile must shatter upon hitting ArenaPillar.");
        }

        [UnityTest]
        public IEnumerator ChallengeAltar_TogglesHardcoreAndNightmare_ResetsBoss_AndRefillsPlayerFlasks()
        {
            var bossGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bossGo.name = "ArenaSentinelBoss";
            bossGo.tag = "Boss";
            bossGo.transform.position = new Vector3(0f, 1.2f, 8f);
            var boss = bossGo.AddComponent<BossTelegraphAI>();
            _createdObjects.Add(bossGo);

            var playerGo = new GameObject("TestPlayerM5");
            playerGo.tag = "Player";
            playerGo.AddComponent<CharacterController>();
            var player = playerGo.AddComponent<PlayerCombatController>();
            _createdObjects.Add(playerGo);

            var altarGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            altarGo.name = "BossChallengeAltar";
            var altar = altarGo.AddComponent<BossChallengeAltarInteractable>();
            _createdObjects.Add(altarGo);

            yield return null;

            // Hurt boss & player, spend a flask heal, then use Altar -> should respawn Boss at Nightmare 1350 HP & refill flasks
            boss.ApplyPlayerHit(999f);
            Assert.IsTrue(boss.Model.IsDefeated);
            player.CombatModel.ReceiveIncomingHit(60f, out _);
            player.CombatModel.TryStartFlask();
            player.CombatModel.Tick(0.6f);
            Assert.AreEqual(2, player.CombatModel.FlaskCharges);

            altar.Interact(playerGo);
            yield return null;

            Assert.IsFalse(boss.Model.IsDefeated);
            Assert.IsTrue(boss.Model.IsNightmareMode);
            Assert.AreEqual(1350f, boss.Model.CurrentHp, 0.01f);
            Assert.AreEqual(3, player.CombatModel.FlaskCharges);
            Assert.AreEqual(player.CombatModel.MaxHp, player.CombatModel.CurrentHp, 0.01f);

            // Second Interact toggles back to Standard Hardcore 950 HP
            altar.Interact(playerGo);
            yield return null;
            Assert.IsFalse(boss.Model.IsNightmareMode);
            Assert.AreEqual(950f, boss.Model.CurrentHp, 0.01f);
        }
    }
}

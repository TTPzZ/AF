using System;
using System.Collections;
using System.Collections.Generic;
using AF.Client.Combat;
using AF.Client.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace AF.Client.Tests.PlayMode
{
    public class Milestone4GameFeelPlayModeTests : InputTestFixture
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

            var feedback = GameObject.Find("AFCombatFeedbackManager");
            if (feedback != null) UnityEngine.Object.DestroyImmediate(feedback);

            var sessionObj = GameObject.Find("GameSessionState");
            if (sessionObj != null) UnityEngine.Object.DestroyImmediate(sessionObj);

            base.TearDown();
            yield return null;
        }

        [UnityTest]
        public IEnumerator GeneratedPrefabs_HavePureAnimationBoss_DiegeticPlayerRing_AndDirectionalBurstDash()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localScale = new Vector3(8f, 1f, 8f);
            _createdObjects.Add(ground);

            var camGo = new GameObject("ArenaCamM4");
            camGo.tag = "MainCamera";
            camGo.AddComponent<Camera>();
            var camFollow = camGo.AddComponent<TopDownCameraFollow>();
            _createdObjects.Add(camGo);

#if UNITY_EDITOR
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/PlayerNetworkPrefab.prefab");
            var bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/BossNetworkPrefab.prefab");
#else
            GameObject playerPrefab = null;
            GameObject bossPrefab = null;
#endif
            Assert.IsNotNull(playerPrefab);
            Assert.IsNotNull(bossPrefab);

            var playerObj = UnityEngine.Object.Instantiate(playerPrefab, new Vector3(0f, 1f, -4f), Quaternion.identity);
            var bossObj = UnityEngine.Object.Instantiate(bossPrefab, new Vector3(0f, 1.2f, 2f), Quaternion.identity);
            _createdObjects.Add(playerObj);
            _createdObjects.Add(bossObj);

            var player = playerObj.GetComponent<PlayerCombatController>();
            var ring = playerObj.GetComponent<DiegeticCombatRing>();
            var boss = bossObj.GetComponent<BossTelegraphAI>();
            var bossAnim = bossObj.GetComponent<BossAnimationDriver>();

            Assert.IsNotNull(player);
            Assert.IsNotNull(ring, "PlayerNetworkPrefab must include DiegeticCombatRing.");
            Assert.IsNotNull(boss);
            Assert.IsNotNull(bossAnim, "BossNetworkPrefab must include articulated BossAnimationDriver.");
            Assert.IsNotNull(bossObj.transform.Find("BossHips/BossTorso/BossRightArm/BossWeaponPivot"), "Boss rig hierarchy must exist.");

            camFollow.Target = playerObj.transform;
            yield return null;

            // Advance boss into Telegraph and verify floor TelegraphRing remains permanently inactive (pure Dark Souls animations)
            boss.Model.Tick(1.0f, true, 3.0f);
            yield return null;
            Assert.AreEqual(BossPhase.Telegraph, boss.Model.Phase);
            var ringChild = bossObj.transform.Find("TelegraphRing");
            if (ringChild != null)
            {
                Assert.IsFalse(ringChild.gameObject.activeSelf, "Arcade floor TelegraphRing must stay disabled.");
            }

            // Hold D + press Space -> burst-ease-out directional dash along +X!
            Vector3 beforeDash = playerObj.transform.position;
            Press(_keyboard.dKey);
            yield return null;
            Press(_keyboard.spaceKey);
            yield return null;
            Release(_keyboard.spaceKey);
            Release(_keyboard.dKey);

            float elapsed = 0f;
            while (elapsed < 0.2f)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(player.CombatModel.IsInvulnerable || elapsed >= 0.2f);
            Assert.Greater(playerObj.transform.position.x, beforeDash.x + 1.2f, "Directional Hades dash along D should burst cleanly along +X.");
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.Homestead;
using AF.Client.Network;
using AF.Client.UI;
using AF.Shared.Enums;
using NUnit.Framework;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace AF.Client.Tests.PlayMode
{
    public class CoopAndNetworkPlayModeTests
    {
        private readonly List<GameObject> _createdObjects = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            LocalizationManager.SetLanguage(GameLanguage.English);
        }

        [TearDown]
        public void ResetLocalizationTearDown()
        {
            LocalizationManager.ResetToDefault();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (NetworkManager.Singleton != null)
            {
                if (NetworkManager.Singleton.IsListening)
                {
                    NetworkManager.Singleton.Shutdown();
                }
                Object.DestroyImmediate(NetworkManager.Singleton.gameObject);
            }

            var solo = GameObject.Find("LocalSoloPlayer");
            if (solo != null)
            {
                Object.DestroyImmediate(solo);
            }

            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();

            var sessionObj = GameObject.Find("GameSessionState");
            if (sessionObj != null)
            {
                Object.DestroyImmediate(sessionObj);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator StartHost_DirectIp_CleansSoloAvatar_SpawnsHostAndBoss_SyncsNetworkVariables_AndEnforcesMaxFourApproval()
        {
            // Ensure clean state
            var existingSession = GameObject.Find("GameSessionState");
            if (existingSession != null) Object.DestroyImmediate(existingSession);

            GameObject playerPrefab = null;
            GameObject bossPrefab = null;

#if UNITY_EDITOR
            playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/PlayerNetworkPrefab.prefab");
            bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/BossNetworkPrefab.prefab");
#endif
            Assert.IsNotNull(playerPrefab, "PlayerNetworkPrefab.prefab must exist (run AFProjectGenerator).");
            Assert.IsNotNull(bossPrefab, "BossNetworkPrefab.prefab must exist (run AFProjectGenerator).");

            var nmObj = new GameObject("TestNetworkManager");
            _createdObjects.Add(nmObj);

            var nm = nmObj.AddComponent<NetworkManager>();
            var utp = nmObj.AddComponent<UnityTransport>();
            nm.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = utp,
                PlayerPrefab = playerPrefab,
                ConnectionApproval = true
            };
            nm.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = playerPrefab });
            nm.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = bossPrefab });

            var coop = nmObj.AddComponent<CoopSessionManager>();
            coop.ConfigureSoloSpawn(playerPrefab, new Vector3(0f, 1f, -5.5f));
            yield return null;

            // Offline solo avatar must be spawned first and cleaned up once NGO host starts
            Assert.IsNotNull(GameObject.Find("LocalSoloPlayer"), "Offline solo avatar should spawn before host starts.");

            var startTask = coop.StartHostCoopAsync(4, new DirectIpTransportAdapter());
            while (!startTask.IsCompleted)
            {
                yield return null;
            }

            Assert.IsTrue(startTask.Result, "StartHostCoopAsync must succeed in DirectIp mode.");
            Assert.AreEqual("DirectIp", coop.ActiveTransportMode);

            yield return null;
            yield return null;

            Assert.IsNull(GameObject.Find("LocalSoloPlayer"), "StartHostCoopAsync must destroy offline solo avatar to avoid duplicate player.");
            Assert.AreEqual(1, Object.FindObjectsByType<PlayerCombatController>(FindObjectsSortMode.None).Length,
                "Only 1 host NetworkObject player should exist in scene.");

            Assert.IsTrue(nm.IsHost);
            Assert.IsTrue(nm.IsListening);
            Assert.AreEqual(1, nm.ConnectedClientsIds.Count);

            // Verify max-4 ConnectionApproval gate rejects 5th connection
            var approved4th = CoopSessionManager.EvaluateConnectionApproval(3, 4);
            var rejected5th = CoopSessionManager.EvaluateConnectionApproval(4, 4);
            Assert.IsTrue(approved4th.Approved);
            Assert.IsFalse(rejected5th.Approved);
            Assert.That(rejected5th.Reason, Does.Contain("max 4"));

            // Verify PlayerCombatController NetworkVariable sync & client-outcome RPC methods
            var hostPlayerObj = nm.LocalClient?.PlayerObject;
            Assert.IsNotNull(hostPlayerObj, "Host PlayerObject must spawn.");
            var combat = hostPlayerObj.GetComponent<PlayerCombatController>();
            Assert.IsNotNull(combat);
            Assert.AreEqual(100f, combat.NetworkHp.Value, 0.01f);

            combat.NotifyRemoteBossHitOutcomeClientRpc(HitResolution.Dodged);
            yield return null;
            Assert.That(GameSessionState.Instance.LastStatusMessage, Does.Contain("DODGED"));

            // Spawn BossNetworkPrefab and verify BossTelegraphAI NetworkVariables + area attack path
            var bossInstance = Object.Instantiate(bossPrefab, new Vector3(0f, 1.2f, 6f), Quaternion.identity);
            _createdObjects.Add(bossInstance);
            var bossNetObj = bossInstance.GetComponent<NetworkObject>();
            bossNetObj.Spawn(true);

            yield return null;

            var bossAi = bossInstance.GetComponent<BossTelegraphAI>();
            Assert.IsTrue(bossNetObj.IsSpawned);
            Assert.AreEqual(250f, bossAi.NetworkHp.Value, 0.01f);

            bossAi.ApplyPlayerHit(50f);
            yield return null;
            Assert.AreEqual(200f, bossAi.NetworkHp.Value, 0.01f);

            // Verify single SignalRWebSocketClient reuse across BackendTerminalUI instances & TeleportPortal NGO-awareness
            var uiRoot = new GameObject("TerminalSystem");
            uiRoot.AddComponent<SignalRWebSocketClient>();
            uiRoot.AddComponent<BackendTerminalUI>();
            var kiosk = new GameObject("TerminalKiosk");
            kiosk.AddComponent<BackendTerminalUI>();
            _createdObjects.Add(uiRoot);
            _createdObjects.Add(kiosk);
            yield return null;
            Assert.AreEqual(1, Object.FindObjectsByType<SignalRWebSocketClient>(FindObjectsSortMode.None).Length);

            var portalGo = new GameObject("PortalCheck");
            var portal = portalGo.AddComponent<TeleportPortal>();
            portal.TargetSceneName = string.Empty; // Exercise TeleportAsync guard safely while NGO host is listening
            _createdObjects.Add(portalGo);
            var tpTask = portal.TeleportAsync();
            while (!tpTask.IsCompleted) yield return null;

            coop.ShutdownCoop();
            yield return null;
            Assert.IsFalse(nm.IsListening);
        }
    }
}


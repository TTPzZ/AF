using System;
using System.Collections;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.Network;
using AF.Client.UI;
using AF.Shared.Dtos;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AF.Client.Tests.PlayMode
{
    public class Milestone10MultiplayerPlayModeTests
    {
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (RpgMenuController.Instance != null)
            {
                RpgMenuController.Instance.SetOpen(false);
            }

            if (NetworkManager.Singleton != null)
            {
                if (NetworkManager.Singleton.IsListening)
                {
                    NetworkManager.Singleton.Shutdown();
                }
                UnityEngine.Object.DestroyImmediate(NetworkManager.Singleton.gameObject);
            }
            CoopSessionManager.ClearLastLocalPlayerPosition();

            foreach (var objName in new[] { "AFUIRoot", "EventSystem", "AFAudioSfxHost", "GameSessionState" })
            {
                var obj = GameObject.Find(objName);
                if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
            }

            var homestead = SceneManager.GetSceneByName(AFSceneNames.HomesteadScene);
            if (homestead.IsValid() && homestead.isLoaded)
            {
                var cleanScene = SceneManager.CreateScene("CleanAfterM10_" + Guid.NewGuid().ToString("N"));
                SceneManager.SetActiveScene(cleanScene);
                var unloadOp = SceneManager.UnloadSceneAsync(homestead);
                while (unloadOp != null && !unloadOp.isDone) yield return null;
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator HomesteadScene_RpgMenuHasHostIpQuickLoginAndOnlinePlayersUi()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.HomesteadScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;

            Assert.IsNotNull(RpgMenuController.Instance, "RpgMenuController missing in HomesteadScene.");
            RpgMenuController.Instance.OpenTab(RpgTab.LobbyHomestead);
            yield return null;

            var modal = GameObject.Find("RpgMenuModal");
            Assert.IsNotNull(modal);
            Assert.IsNotNull(modal.transform.Find("Window/Body/Content_LobbyHomestead/LobbyHomesteadScroll/Viewport/Content/AuthCard/QuickLoginRow"));
            Assert.IsNotNull(modal.transform.Find("Window/Body/Content_LobbyHomestead/LobbyHomesteadScroll/Viewport/Content/LobbyCard/HostIpRow"));

            RpgMenuController.Instance.SetOpen(false);
            yield return null;
        }

        [UnityTest]
        public IEnumerator LiveBackend_TwoPlayersOnlineDiscoveryAndLanLobbyRoundTrip()
        {
            string liveUrl = Environment.GetEnvironmentVariable("AF_LIVE_BACKEND_URL");
            if (string.IsNullOrWhiteSpace(liveUrl))
            {
                Assert.Ignore("AF_LIVE_BACKEND_URL not set; skipping live backend M10 PlayMode test.");
                yield break;
            }

            string baseUrl = liveUrl.TrimEnd('/');
            var c1 = new BackendRestClient(baseUrl);
            var c2 = new BackendRestClient(baseUrl);

            string u1 = "m10p1_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            string u2 = "m10p2_" + Guid.NewGuid().ToString("N").Substring(0, 8);

            var r1 = c1.RegisterAsync(u1, "Password123!", "M10 Hero 1");
            var r2 = c2.RegisterAsync(u2, "Password123!", "M10 Hero 2");
            while (!r1.IsCompleted || !r2.IsCompleted) yield return null;

            Assert.IsTrue(r1.Result.Success, r1.Result.RawBody);
            Assert.IsTrue(r2.Result.Success, r2.Result.RawBody);
            c1.SetAuthToken(r1.Result.Data.Token);
            c2.SetAuthToken(r2.Result.Data.Token);

            var lobbyTask = c1.CreateLobbyAsync(new CreateLobbyRequest
            {
                Name = "M10 Unity LAN",
                HostAddress = "192.168.1.99",
                Port = 7777,
                MaxPlayers = 4
            });
            while (!lobbyTask.IsCompleted) yield return null;
            Assert.IsTrue(lobbyTask.Result.Success, lobbyTask.Result.RawBody);
            Assert.AreEqual("192.168.1.99", lobbyTask.Result.Data.HostAddress);

            var onlineTask = c2.GetOnlinePlayersAsync();
            while (!onlineTask.IsCompleted) yield return null;
            Assert.IsTrue(onlineTask.Result.Success, onlineTask.Result.RawBody);
            Assert.IsTrue(onlineTask.Result.Data.Exists(p => p.PlayerId == r1.Result.Data.Player.Id && p.ActiveLobbyName == "M10 Unity LAN"));
        }

        [UnityTest]
        public IEnumerator StartHost_ThenShutdownCoop_SyncsPoseAndRespawnsSoloPlayerWithCamera()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.HomesteadScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;

            var coop = UnityEngine.Object.FindFirstObjectByType<CoopSessionManager>();
            Assert.IsNotNull(coop, "CoopSessionManager missing in HomesteadScene.");
            Assert.IsNotNull(GameObject.Find("LocalSoloPlayer"), "Solo player should exist initially.");

            var hostTask = coop.StartHostCoopAsync(hostAddressOverride: "127.0.0.1", portOverride: 7789);
            while (!hostTask.IsCompleted) yield return null;
            Assert.IsTrue(hostTask.Result, "NGO Host must start cleanly.");
            yield return null;
            yield return null;

            Assert.IsNull(GameObject.Find("LocalSoloPlayer"), "Solo avatar should be destroyed during active NGO session.");
            var localPlayerObj = NetworkManager.Singleton.LocalClient?.PlayerObject;
            Assert.IsNotNull(localPlayerObj, "Owned NetworkObject player should spawn for Host.");
            var combat = localPlayerObj.GetComponent<PlayerCombatController>();
            Assert.IsNotNull(combat);
            Assert.IsTrue(combat.NetworkHasInitialPose.Value, "NetworkHasInitialPose must be true for spawned owner.");

            Vector3 movedPos = new Vector3(4.25f, 1.0f, -2.5f);
            var cc = localPlayerObj.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            localPlayerObj.transform.position = movedPos;
            localPlayerObj.transform.rotation = Quaternion.Euler(0f, 135f, 0f);
            if (cc != null) cc.enabled = true;
            yield return null;
            yield return new WaitForSeconds(0.15f);

            Assert.Less(Vector3.Distance(localPlayerObj.transform.position, combat.NetworkPosition.Value), 0.15f, "NetworkPosition must match owner transform position.");
            Assert.Less(Vector2.Distance(new Vector2(movedPos.x, movedPos.z), new Vector2(combat.NetworkPosition.Value.x, combat.NetworkPosition.Value.z)), 0.8f, "NetworkPosition XZ must sync moved coordinates.");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(135f, combat.NetworkYaw.Value)), 5f, "NetworkYaw must sync owner rotation.");

            Vector3 lastCoopPos = localPlayerObj.transform.position;
            coop.ShutdownCoop();
            for (int i = 0; i < 15 && GameObject.Find("LocalSoloPlayer") == null; i++)
            {
                yield return null;
            }

            var respawnedSolo = GameObject.Find("LocalSoloPlayer");
            Assert.IsNotNull(respawnedSolo, "LocalSoloPlayer must respawn after ShutdownCoop instead of disappearing.");
            Assert.Less(Vector2.Distance(new Vector2(lastCoopPos.x, lastCoopPos.z), new Vector2(respawnedSolo.transform.position.x, respawnedSolo.transform.position.z)), 0.5f, "Solo avatar should respawn near last co-op position.");
            var cam = TopDownCameraFollow.Instance;
            Assert.IsNotNull(cam);
            Assert.AreEqual(respawnedSolo.transform, cam.Target, "Camera must rebind to respawned solo player.");
        }
    }
}

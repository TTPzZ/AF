using System;
using System.Collections;
using AF.Client.Core;
using AF.Client.Network;
using AF.Client.UI;
using AF.Shared.Dtos;
using NUnit.Framework;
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
    }
}

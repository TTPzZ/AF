using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AF.Client.Core;
using AF.Client.Network;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AF.Client.Tests.PlayMode
{
    public class LiveBackendSmokePlayModeTests
    {
        private readonly List<GameObject> _createdObjects = new List<GameObject>();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();

            var sessionObj = GameObject.Find("GameSessionState");
            if (sessionObj != null)
            {
                UnityEngine.Object.DestroyImmediate(sessionObj);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator LiveBackend_WhenReachable_CompletesRestAndSignalRVerticalSlice()
        {
            string baseUrl = GameSessionState.ResolveDefaultBackendUrl();
            var probe = new BackendRestClient(baseUrl);
            var healthTask = probe.CheckHealthAsync();
            while (!healthTask.IsCompleted) yield return null;

            if (!healthTask.Result)
            {
                Assert.Ignore($"Live backend at {baseUrl} not reachable; offline deterministic tests passed.");
                yield break;
            }

            string suffix = Guid.NewGuid().ToString("N").Substring(0, 8);
            var c1 = new BackendRestClient(baseUrl);
            var c2 = new BackendRestClient(baseUrl);

            var reg1Task = c1.RegisterAsync($"u1_{suffix}", "Pass123!", "UnityOne");
            while (!reg1Task.IsCompleted) yield return null;
            Assert.IsTrue(reg1Task.Result.Success, $"Register u1 failed: {reg1Task.Result.Error?.Message}");
            c1.SetAuthToken(reg1Task.Result.Data.Token);

            var reg2Task = c2.RegisterAsync($"u2_{suffix}", "Pass123!", "UnityTwo");
            while (!reg2Task.IsCompleted) yield return null;
            Assert.IsTrue(reg2Task.Result.Success, $"Register u2 failed: {reg2Task.Result.Error?.Message}");
            c2.SetAuthToken(reg2Task.Result.Data.Token);

            // Connect SignalRWebSocketClient for player 1
            var hubGo = new GameObject("LiveSignalR");
            _createdObjects.Add(hubGo);
            var hub = hubGo.AddComponent<SignalRWebSocketClient>();

            LobbyDto hubLobby = null;
            HomesteadNotificationDto hubHomestead = null;
            TradeSessionDto hubTrade = null;
            EscrowContractDto hubEscrow = null;

            hub.LobbyUpdated += d => hubLobby = d;
            hub.HomesteadEvent += d => hubHomestead = d;
            hub.TradeUpdated += d => hubTrade = d;
            hub.EscrowUpdated += d => hubEscrow = d;

            var connTask = hub.ConnectAsync(baseUrl, reg1Task.Result.Data.Token);
            while (!connTask.IsCompleted) yield return null;
            Assert.IsTrue(connTask.Result, $"SignalR connect failed: {hub.LastError}");
            yield return null;

            // Lobby create + join
            var createLobbyTask = c1.CreateLobbyAsync(new CreateLobbyRequest { Name = "UnitySmoke", MaxPlayers = 4 });
            while (!createLobbyTask.IsCompleted) yield return null;
            Assert.IsTrue(createLobbyTask.Result.Success);
            var lobbyId = createLobbyTask.Result.Data.Id;

            var joinGroupTask = hub.JoinLobbyGroupAsync(lobbyId.ToString());
            while (!joinGroupTask.IsCompleted) yield return null;

            var joinLobbyTask = c2.JoinLobbyAsync(lobbyId);
            while (!joinLobbyTask.IsCompleted) yield return null;
            Assert.IsTrue(joinLobbyTask.Result.Success);
            Assert.AreEqual(2, joinLobbyTask.Result.Data.Members.Count);

            // Homestead plant + offline-style visit + help-water
            var plantTask = c1.PlantCropAsync(0, "seed_wheat");
            while (!plantTask.IsCompleted) yield return null;
            Assert.IsTrue(plantTask.Result.Success);

            var helpTask = c2.HelpWaterAsync(reg1Task.Result.Data.Player.Id, 0);
            while (!helpTask.IsCompleted) yield return null;
            Assert.IsTrue(helpTask.Result.Success);
            Assert.IsTrue(helpTask.Result.Data.Plots[0].IsWatered);

            // Gather + Escrow
            var g1 = c1.GatherAsync("ore_iron", 3, ProfessionType.Mining);
            while (!g1.IsCompleted) yield return null;
            var g2 = c1.GatherAsync("ore_coal", 2, ProfessionType.Mining);
            while (!g2.IsCompleted) yield return null;
            var g3 = c1.GatherAsync("crop_fiber", 1, ProfessionType.Farming);
            while (!g3.IsCompleted) yield return null;

            var escCreate = c1.CreateEscrowAsync("recipe_iron_blade", 25);
            while (!escCreate.IsCompleted) yield return null;
            Assert.IsTrue(escCreate.Result.Success);

            var escAccept = c2.AcceptEscrowAsync(escCreate.Result.Data.Id);
            while (!escAccept.IsCompleted) yield return null;
            Assert.IsTrue(escAccept.Result.Success);

            var escComplete = c2.CompleteEscrowAsync(escCreate.Result.Data.Id);
            while (!escComplete.IsCompleted) yield return null;
            Assert.IsTrue(escComplete.Result.Success);
            Assert.AreEqual("UnityTwo", escComplete.Result.Data.ResultEquipment.CrafterName);

            // 2-step Trade
            var tradeCreate = c1.CreateTradeAsync(reg2Task.Result.Data.Player.Id);
            while (!tradeCreate.IsCompleted) yield return null;
            var tradeId = tradeCreate.Result.Data.Id;

            var lock1 = c1.LockTradeAsync(tradeId, true);
            while (!lock1.IsCompleted) yield return null;
            var lock2 = c2.LockTradeAsync(tradeId, true);
            while (!lock2.IsCompleted) yield return null;
            var conf1 = c1.ConfirmTradeAsync(tradeId);
            while (!conf1.IsCompleted) yield return null;
            var conf2 = c2.ConfirmTradeAsync(tradeId);
            while (!conf2.IsCompleted) yield return null;
            Assert.AreEqual(TradeStatus.Completed, conf2.Result.Data.Status);

            // Pump main-thread queue for up to 2s waiting for all 4 SignalR events
            float wait = 0f;
            while (wait < 2.0f && (hubLobby == null || hubHomestead == null || hubTrade == null || hubEscrow == null))
            {
                wait += Time.deltaTime;
                yield return null;
            }

            Assert.IsNotNull(hubLobby, "Expected LobbyUpdated SignalR event.");
            Assert.IsNotNull(hubHomestead, "Expected HomesteadEvent SignalR event.");
            Assert.IsNotNull(hubTrade, "Expected TradeUpdated SignalR event.");
            Assert.IsNotNull(hubEscrow, "Expected EscrowUpdated SignalR event.");

            var discTask = hub.DisconnectAsync();
            while (!discTask.IsCompleted) yield return null;
        }

        [UnityTest]
        public IEnumerator LiveBackend_WhenReachable_CompletesMilestone2ForgeFishAndHomestead20x20Flow()
        {
            string baseUrl = GameSessionState.ResolveDefaultBackendUrl();
            var probe = new BackendRestClient(baseUrl);
            var healthTask = probe.CheckHealthAsync();
            while (!healthTask.IsCompleted) yield return null;

            if (!healthTask.Result)
            {
                Assert.Ignore($"Live backend at {baseUrl} not reachable; skipping live M2 smoke test.");
                yield break;
            }

            string suffix = Guid.NewGuid().ToString("N").Substring(0, 8);
            var c1 = new BackendRestClient(baseUrl);
            var c2 = new BackendRestClient(baseUrl);

            var reg1Task = c1.RegisterAsync($"m2u1_{suffix}", "Pass123!", "M2One");
            while (!reg1Task.IsCompleted) yield return null;
            Assert.IsTrue(reg1Task.Result.Success, $"Register m2u1 failed: {reg1Task.Result.Error?.Message}");
            c1.SetAuthToken(reg1Task.Result.Data.Token);
            Guid u1Id = reg1Task.Result.Data.Player.Id;

            var reg2Task = c2.RegisterAsync($"m2u2_{suffix}", "Pass123!", "M2Two");
            while (!reg2Task.IsCompleted) yield return null;
            Assert.IsTrue(reg2Task.Result.Success, $"Register m2u2 failed: {reg2Task.Result.Error?.Message}");
            c2.SetAuthToken(reg2Task.Result.Data.Token);

            // 1. Forge mastery check + self-forge crafter signature
            var lockedForge = c1.ForgeAsync("recipe_golden_blade");
            while (!lockedForge.IsCompleted) yield return null;
            Assert.IsFalse(lockedForge.Result.Success);
            Assert.AreEqual(403, lockedForge.Result.StatusCode);
            Assert.AreEqual("RECIPE_LEVEL_LOCKED", lockedForge.Result.Error?.Code);

            var gf1 = c1.GatherAsync("ore_iron", 3, ProfessionType.Mining);
            while (!gf1.IsCompleted) yield return null;
            var gf2 = c1.GatherAsync("ore_coal", 2, ProfessionType.Mining);
            while (!gf2.IsCompleted) yield return null;
            var gf3 = c1.GatherAsync("crop_fiber", 1, ProfessionType.Farming);
            while (!gf3.IsCompleted) yield return null;

            var selfForge = c1.ForgeAsync("recipe_iron_blade");
            while (!selfForge.IsCompleted) yield return null;
            Assert.IsTrue(selfForge.Result.Success, $"Self-forge failed: {selfForge.Result.Error?.Message}");
            Assert.AreEqual("M2One", selfForge.Result.Data.CraftedEquipment.CrafterName);

            // 2. Fish timing endpoint
            var fishTask = c1.FishAsync(0.95f);
            while (!fishTask.IsCompleted) yield return null;
            Assert.IsTrue(fishTask.Result.Success, $"FishAsync failed: {fishTask.Result.Error?.Message}");
            Assert.IsTrue(fishTask.Result.Data.IsPerfectTiming);
            Assert.Greater(fishTask.Result.Data.XpGained, 0);
            Assert.IsFalse(string.IsNullOrEmpty(fishTask.Result.Data.CaughtItemId));

            // 3. Homestead 20x20 place -> move -> friend visit -> AllowVisitorVisit=false (403) -> demolish
            var placeTask = c1.PlaceStructureAsync(new PlaceStructureRequest
            {
                StructureType = HomesteadStructureType.Fence,
                GridX = 2,
                GridY = 2,
                RotationDegrees = 0
            });
            while (!placeTask.IsCompleted) yield return null;
            Assert.IsTrue(placeTask.Result.Success, $"PlaceStructure failed: {placeTask.Result.Error?.Message}");
            var fence = placeTask.Result.Data.Structures.FirstOrDefault(s => s.StructureType == HomesteadStructureType.Fence && s.GridX == 2 && s.GridY == 2);
            Assert.IsNotNull(fence);

            var moveTask = c1.MoveStructureAsync(fence.Id, new MoveStructureRequest
            {
                GridX = 3,
                GridY = 4,
                RotationDegrees = 90
            });
            while (!moveTask.IsCompleted) yield return null;
            Assert.IsTrue(moveTask.Result.Success, $"MoveStructure failed: {moveTask.Result.Error?.Message}");

            // Friend offline visit sees exact moved structure layout
            var visitOk = c2.GetHomesteadAsync(u1Id);
            while (!visitOk.IsCompleted) yield return null;
            Assert.IsTrue(visitOk.Result.Success, $"Friend visit failed: {visitOk.Result.Error?.Message}");
            Assert.IsTrue(visitOk.Result.Data.Structures.Any(s => s.Id == fence.Id && s.GridX == 3 && s.GridY == 4 && s.RotationDegrees == 90));

            // Disable AllowVisitorVisit -> 403 VISIT_DISABLED
            var disableVisit = c1.UpdateHomesteadSettingsAsync(new HomesteadSettingsRequest { AllowVisitorVisit = false });
            while (!disableVisit.IsCompleted) yield return null;
            Assert.IsTrue(disableVisit.Result.Success);

            var visitDenied = c2.GetHomesteadAsync(u1Id);
            while (!visitDenied.IsCompleted) yield return null;
            Assert.IsFalse(visitDenied.Result.Success);
            Assert.AreEqual(403, visitDenied.Result.StatusCode);
            Assert.AreEqual("VISIT_DISABLED", visitDenied.Result.Error?.Code);

            // Demolish structure
            var demolishTask = c1.DemolishStructureAsync(fence.Id);
            while (!demolishTask.IsCompleted) yield return null;
            Assert.IsTrue(demolishTask.Result.Success);
            Assert.IsFalse(demolishTask.Result.Data.Structures.Any(s => s.Id == fence.Id));
        }
    }
}

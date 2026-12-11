using System;
using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.Homestead;
using AF.Client.UI;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AF.Client.Tests.PlayMode
{
    public class Milestone8MiningBlacksmithPlayModeTests
    {
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var sessionObj = GameObject.Find("GameSessionState");
            if (sessionObj != null) UnityEngine.Object.DestroyImmediate(sessionObj);
            yield return null;
        }

        [UnityTest]
        public IEnumerator HomesteadScene_QuarryV2ForgeHubMinigameAndStation_Work()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.HomesteadScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;

            Assert.IsNotNull(ForgeHubModalUI.Instance, "ForgeHubModalUI missing in HomesteadScene.");
            Assert.IsNotNull(ForgeMinigameUI.Instance, "ForgeMinigameUI missing in HomesteadScene.");

            var goldNodeObj = GameObject.Find("Quarry_Gold");
            Assert.IsNotNull(goldNodeObj, "Quarry_Gold node missing in HomesteadScene.");
            var goldNode = goldNodeObj.GetComponent<MiningNodeInteractable>();
            Assert.IsNotNull(goldNode);
            Assert.IsTrue(goldNode.UseMiningV2);

            var session = GameSessionState.Instance;
            session.ClearAuth();

            // Locked with Wood pickaxe for ore_gold
            int goldBefore = session.GetInventoryQuantity("ore_gold");
            goldNode.Interact(null);
            yield return null;
            Assert.AreEqual(goldBefore, session.GetInventoryQuantity("ore_gold"));

            // Grant M8 Starter Kit (Gold Pickaxe) -> Sweet-spot / V2 mining works!
            session.ApplyOfflineDevTestKit(DevTestKitType.MiningBlacksmithStarterKit);
            var coalNode = GameObject.Find("Quarry_Coal")?.GetComponent<MiningNodeInteractable>();
            Assert.IsNotNull(coalNode);
            int coalBefore = session.GetInventoryQuantity("ore_coal");
            coalNode.Interact(null);
            yield return null;
            Assert.Greater(session.GetInventoryQuantity("ore_coal"), coalBefore);

            // Open ForgeHubModalUI across all 5 tabs
            ForgeHubModalUI.Instance.Open(ForgeHubTab.BlankForge);
            yield return null;
            Assert.IsTrue(ForgeHubModalUI.Instance.IsOpen);
            ForgeHubModalUI.Instance.SelectTab(ForgeHubTab.EnhanceAndRepair);
            ForgeHubModalUI.Instance.SelectTab(ForgeHubTab.GemsAndGeodes);
            ForgeHubModalUI.Instance.SelectTab(ForgeHubTab.MiningAndPickaxes);
            ForgeHubModalUI.Instance.SelectTab(ForgeHubTab.MineralAlmanac);
            yield return null;
            Assert.AreEqual(ForgeHubTab.MineralAlmanac, ForgeHubModalUI.Instance.ActiveTab);
            ForgeHubModalUI.Instance.Close();
            yield return null;
            Assert.IsFalse(ForgeHubModalUI.Instance.IsOpen);

            // ForgeMinigameUI OpenSession + Instant Complete callback
            float capturedAccuracy = -1f;
            ForgeMinigameUI.Instance.OpenSession(3, acc => capturedAccuracy = acc, "Test Sword");
            yield return null;
            Assert.IsTrue(ForgeMinigameUI.Instance.IsOpen);
            ForgeMinigameUI.Instance.TriggerInstantCompleteForTest(0.92f);
            yield return null;
            Assert.IsFalse(ForgeMinigameUI.Instance.IsOpen);
            Assert.AreEqual(0.92f, capturedAccuracy, 0.001f);
        }

        [UnityTest]
        public IEnumerator BossArenaScene_ArenaGuardsSpawnAndDropRuneOrWeapon()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.BossArenaScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;

            var session = GameSessionState.Instance;
            session.ClearAuth();

            var guards = UnityEngine.Object.FindObjectsByType<ArenaGuardAI>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(guards.Length, 3, "BossArenaScene should spawn 3 ArenaGuardAI enemies.");

            var guard = guards[0];
            guard.ApplyPlayerHit(guard.MaxHp + 50f);
            yield return null;
            Assert.IsTrue(guard.IsDefeated);
            Assert.Greater(session.TripLoot.Count(s => s.ItemId == "ore_iron"), 0);
        }

        [UnityTest]
        public IEnumerator LiveBackend_MiningForgeSocketAndDismantle_RoundTrip()
        {
            string liveUrl = Environment.GetEnvironmentVariable("AF_LIVE_BACKEND_URL");
            if (string.IsNullOrWhiteSpace(liveUrl))
            {
                Assert.Ignore("AF_LIVE_BACKEND_URL not set; skipping live backend M8 PlayMode test.");
                yield break;
            }

            var session = GameSessionState.Instance;
            session.ClearAuth();
            session.BackendBaseUrl = liveUrl.TrimEnd('/');

            var client = new AF.Client.Network.BackendRestClient(session.BackendBaseUrl);
            string uname = "m8unity_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            var regTask = client.RegisterAsync(uname, "Password123!", "Unity Forger");
            while (!regTask.IsCompleted) yield return null;
            Assert.IsTrue(regTask.Result.Success, regTask.Result.RawBody);
            session.SetAuth(regTask.Result.Data);
            client.SetAuthToken(regTask.Result.Data.Token);

            var kitTask = client.GrantDevTestKitAsync(DevTestKitType.MiningBlacksmithStarterKit);
            while (!kitTask.IsCompleted) yield return null;
            Assert.IsTrue(kitTask.Result.Success, kitTask.Result.RawBody);
            session.SetProfile(kitTask.Result.Data);

            Task<AF.Client.Network.BackendApiResult<MineStrikeV2ResponseDto>> mineTask = session.MineStrikeV2Async("ore_gold", true, true);
            while (!mineTask.IsCompleted) yield return null;
            Assert.IsTrue(mineTask.Result.Success, mineTask.Result.RawBody);

            Task<AF.Client.Network.BackendApiResult<ForgeV2ResponseDto>> forgeTask = session.ForgeV2Async("recipe_iron_blade", 0.92f, "rune_lifesteal");
            while (!forgeTask.IsCompleted) yield return null;
            Assert.IsTrue(forgeTask.Result.Success, forgeTask.Result.RawBody);
            Guid swordId = forgeTask.Result.Data.CraftedEquipment.Id;

            Task<AF.Client.Network.BackendApiResult<PlayerProfileDto>> socketTask = session.SocketGemAsync(swordId, "gem_aquamarine");
            while (!socketTask.IsCompleted) yield return null;
            Assert.IsTrue(socketTask.Result.Success, socketTask.Result.RawBody);

            Task<AF.Client.Network.BackendApiResult<DismantleEquipmentResponseDto>> dismantleTask = session.DismantleEquipmentAsync(swordId);
            while (!dismantleTask.IsCompleted) yield return null;
            Assert.IsTrue(dismantleTask.Result.Success, dismantleTask.Result.RawBody);
            Assert.Contains("gem_aquamarine", dismantleTask.Result.Data.RecoveredGemIds);
        }
    }
}

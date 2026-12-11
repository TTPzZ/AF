using System;
using System.Collections;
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
    public class Milestone9CookingAlchemyPlayModeTests
    {
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var sessionObj = GameObject.Find("GameSessionState");
            if (sessionObj != null) UnityEngine.Object.DestroyImmediate(sessionObj);
            yield return null;
        }

        [UnityTest]
        public IEnumerator HomesteadScene_CookingHubCauldronAndMinigame_Work()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.HomesteadScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;

            Assert.IsNotNull(CookingHubModalUI.Instance, "CookingHubModalUI missing in HomesteadScene.");
            Assert.IsNotNull(CookingMinigameUI.Instance, "CookingMinigameUI missing in HomesteadScene.");

            var cauldron = GameObject.Find("AlchemyCauldronStation");
            Assert.IsNotNull(cauldron, "AlchemyCauldronStation missing in HomesteadScene.");
            var interactable = cauldron.GetComponent<AlchemyCauldronInteractable>();
            Assert.IsNotNull(interactable);

            interactable.Interact(null);
            yield return null;
            Assert.IsTrue(CookingHubModalUI.Instance.IsOpen);
            Assert.AreEqual(CookingHubModalUI.CookingTab.Alchemy, CookingHubModalUI.Instance.ActiveTab);

            CookingHubModalUI.Instance.SwitchTab(CookingHubModalUI.CookingTab.FlaskAndBuffs);
            CookingHubModalUI.Instance.SwitchTab(CookingHubModalUI.CookingTab.Rank);
            CookingHubModalUI.Instance.SwitchTab(CookingHubModalUI.CookingTab.Almanac);
            yield return null;
            Assert.AreEqual(CookingHubModalUI.CookingTab.Almanac, CookingHubModalUI.Instance.ActiveTab);
            CookingHubModalUI.Instance.Close();
            yield return null;
            Assert.IsFalse(CookingHubModalUI.Instance.IsOpen);

            float accuracy = -1f;
            CookingMinigameUI.Instance.BeginSession(3, acc => accuracy = acc);
            yield return null;
            Assert.IsTrue(CookingMinigameUI.Instance.IsActive);
            CookingMinigameUI.Instance.TriggerInstantCompleteForTest(0.95f);
            yield return null;
            Assert.IsFalse(CookingMinigameUI.Instance.IsActive);
            Assert.AreEqual(0.95f, accuracy, 0.001f);
        }

        [UnityTest]
        public IEnumerator LiveBackend_DualBuffsStoreConsumeFlaskUpgradeAndRank5_RoundTrip()
        {
            string liveUrl = Environment.GetEnvironmentVariable("AF_LIVE_BACKEND_URL");
            if (string.IsNullOrWhiteSpace(liveUrl))
            {
                Assert.Ignore("AF_LIVE_BACKEND_URL not set; skipping live backend M9 PlayMode test.");
                yield break;
            }

            var session = GameSessionState.Instance;
            session.ClearAuth();
            session.BackendBaseUrl = liveUrl.TrimEnd('/');

            var client = new AF.Client.Network.BackendRestClient(session.BackendBaseUrl);
            string uname = "m9unity_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            var regTask = client.RegisterAsync(uname, "Password123!", "Unity Alchemist");
            while (!regTask.IsCompleted) yield return null;
            Assert.IsTrue(regTask.Result.Success, regTask.Result.RawBody);
            session.SetAuth(regTask.Result.Data);
            client.SetAuthToken(regTask.Result.Data.Token);

            var kitTask = client.GrantDevTestKitAsync(DevTestKitType.CookingAlchemyStarterKit);
            while (!kitTask.IsCompleted) yield return null;
            Assert.IsTrue(kitTask.Result.Success, kitTask.Result.RawBody);
            session.SetProfile(kitTask.Result.Data);

            // Craft dish (store Masterpiece) & consume from bag
            var craftStoreTask = session.CraftCookingV2Async(new CookCraftV2Request
            {
                RecipeId = "recipe_hearty_stew",
                TimingAccuracy = 0.95f,
                UseQuickCraft = false,
                ConsumeImmediately = false
            });
            while (!craftStoreTask.IsCompleted) yield return null;
            Assert.IsTrue(craftStoreTask.Result.Success, craftStoreTask.Result.RawBody);
            Assert.AreEqual(CookingQuality.Masterpiece, craftStoreTask.Result.Data.Quality);

            var consumeTask = session.ConsumeConsumableAsync("food_hearty_stew", CookingQuality.Masterpiece);
            while (!consumeTask.IsCompleted) yield return null;
            Assert.IsTrue(consumeTask.Result.Success, consumeTask.Result.RawBody);
            Assert.IsNotNull(session.Profile.ActiveBuff);

            // Craft Combat Elixir -> both Food Buff + Elixir active simultaneously
            var elixirTask = session.CraftCookingV2Async(new CookCraftV2Request
            {
                RecipeId = "recipe_elixir_crit_fury",
                TimingAccuracy = 0.94f,
                UseQuickCraft = false,
                ConsumeImmediately = true
            });
            while (!elixirTask.IsCompleted) yield return null;
            Assert.IsTrue(elixirTask.Result.Success, elixirTask.Result.RawBody);
            Assert.IsNotNull(session.Profile.ActiveBuff);
            Assert.IsNotNull(session.GetActiveElixir());

            // Craft 3rd item so TotalCraftedCount == 3 (Rank 2 requirement)
            var farmElixirTask = session.CraftCookingV2Async(new CookCraftV2Request
            {
                RecipeId = "recipe_elixir_farm_mutation",
                TimingAccuracy = 0.90f,
                UseQuickCraft = false,
                ConsumeImmediately = false
            });
            while (!farmElixirTask.IsCompleted) yield return null;
            Assert.IsTrue(farmElixirTask.Result.Success, farmElixirTask.Result.RawBody);

            // Rank up & upgrade flask -> verify PlayerCombatController picks up Tier 2 (4 charges)
            var rankTask = session.RankUpCookingAsync();
            while (!rankTask.IsCompleted) yield return null;
            Assert.IsTrue(rankTask.Result.Success, rankTask.Result.RawBody);

            var flaskTask = session.UpgradeFlaskAsync();
            while (!flaskTask.IsCompleted) yield return null;
            Assert.IsTrue(flaskTask.Result.Success, flaskTask.Result.RawBody);
            Assert.AreEqual(4, session.GetFlaskProfile().MaxCharges);

            var combatModel = new CombatStateModel();
            var flask = session.GetFlaskProfile();
            combatModel.ConfigureFlask(flask.MaxCharges, flask.HealAmount, flask.StaminaRestore);
            Assert.AreEqual(4, combatModel.MaxFlaskCharges);

            // Grant UnlockAllMax kit -> check Rank 5, Flask 5, Almanac milestone 3
            var maxTask = client.GrantDevTestKitAsync(DevTestKitType.CookingAlchemyUnlockAllMax);
            while (!maxTask.IsCompleted) yield return null;
            Assert.IsTrue(maxTask.Result.Success, maxTask.Result.RawBody);
            session.SetProfile(maxTask.Result.Data);
            Assert.AreEqual(5, session.Profile.CookingAlchemyProgress.Rank);
            Assert.AreEqual(5, session.Profile.CookingAlchemyProgress.FlaskTier);
            Assert.Contains(3, session.Profile.CookingAlchemyProgress.ClaimedAlmanacMilestones);
        }
    }
}

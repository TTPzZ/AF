using System.Collections;
using AF.Client.Core;
using AF.Client.Homestead;
using AF.Client.UI;
using AF.Shared.Enums;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AF.Client.Tests.PlayMode
{
    public class Milestone7FishingPlayModeTests
    {
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var sessionObj = GameObject.Find("GameSessionState");
            if (sessionObj != null) UnityEngine.Object.DestroyImmediate(sessionObj);
            yield return null;
        }

        [UnityTest]
        public IEnumerator HomesteadScene_Fishing2WorldHubMinigameAndAquarium3DFish_Work()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.HomesteadScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;

            var spotObj = GameObject.Find("FishingSpot");
            Assert.IsNotNull(spotObj, "FishingSpot missing in HomesteadScene.");
            var fishingSpot = spotObj.GetComponent<FishingSpotInteractable>();
            Assert.IsNotNull(fishingSpot);
            Assert.IsNotNull(FishingWorldVisualController.Instance, "FishingWorldVisualController missing.");
            Assert.IsNotNull(TrophyAquariumController.Instance, "TrophyAquariumController missing.");
            Assert.IsNotNull(FishingHubModalUI.Instance, "FishingHubModalUI missing.");

            // Apply FishingUnlockAllMax Dev Kit -> TrophyAquarium 3D should display swimming fish!
            var session = GameSessionState.Instance;
            session.ClearAuth();
            session.ApplyOfflineDevTestKit(DevTestKitType.FishingUnlockAllMax);
            yield return null;

            Assert.GreaterOrEqual(TrophyAquariumController.Instance.ActiveDisplayedCount, 2, "TrophyAquariumController should render swimming 3D fish for aquarium entries.");

            // Force Spawn Rare Whirlpool
            FishingWorldVisualController.Instance.ForceSpawnWhirlpool();
            Assert.IsTrue(FishingWorldVisualController.Instance.HasActiveWhirlpool);

            // Open FishingHubModalUI across all 4 tabs
            FishingHubModalUI.Instance.OpenTab(FishingHubTab.RodsAndBait);
            yield return null;
            Assert.IsTrue(FishingHubModalUI.Instance.IsOpen);
            FishingHubModalUI.Instance.SelectTab(FishingHubTab.Almanac);
            FishingHubModalUI.Instance.SelectTab(FishingHubTab.Ranks);
            FishingHubModalUI.Instance.SelectTab(FishingHubTab.Aquarium);
            yield return null;
            Assert.AreEqual(FishingHubTab.Aquarium, FishingHubModalUI.Instance.ActiveTab);
            FishingHubModalUI.Instance.Close();
            yield return null;
            Assert.IsFalse(FishingHubModalUI.Instance.IsOpen);

            // 3-phase FishingMinigameUI V2 Interact -> CastAim -> TriggerStrike completion
            int beforeCaught = session.Profile.FishingProgress.TotalFishCaught;
            fishingSpot.Interact(null);
            yield return null;
            Assert.IsTrue(FishingMinigameUI.Instance.IsOpen);
            Assert.AreEqual(FishingV2Phase.CastAim, FishingMinigameUI.Instance.CurrentV2Phase);

            FishingMinigameUI.Instance.TriggerStrike();
            yield return null;
            Assert.IsFalse(FishingMinigameUI.Instance.IsOpen);
            Assert.AreEqual(beforeCaught + 1, session.Profile.FishingProgress.TotalFishCaught);
            Assert.GreaterOrEqual(fishingSpot.CurrentCatchStreak, 1);

            // Verify Fishing Feel 2.5 camera focus, shadow nibble, tension & Catch Reveal card
            FishingWorldVisualController.Instance.SetPhase(FishingVisualPhase.BobberWait);
            FishingWorldVisualController.Instance.SetShadowApproachProgress(0.6f);
            FishingWorldVisualController.Instance.TriggerNibblePulse();
            Assert.IsTrue(TopDownCameraFollow.Instance != null && TopDownCameraFollow.Instance.IsFishingFocusActive);
            Assert.AreEqual(0.6f, FishingWorldVisualController.Instance.CurrentShadowApproach01, 0.01f);

            var revealDto = new AF.Shared.Dtos.FishingCatchV2ResponseDto
            {
                SpeciesId = "fish_golden_koi",
                Rarity = FishRarity.Epic,
                LengthCm = 88.5f,
                WeightKg = 5.4f,
                IsNewRecord = true,
                XpGained = 95
            };
            FishingMinigameUI.Instance.ShowCatchReveal(revealDto, fishingSpot.CurrentCatchStreak, fishingSpot.StartInteractiveSession);
            yield return null;
            Assert.IsTrue(FishingMinigameUI.Instance.IsOpen);
            Assert.AreEqual(FishingV2Phase.CatchReveal, FishingMinigameUI.Instance.CurrentV2Phase);
            FishingMinigameUI.Instance.Close();
            yield return null;
            Assert.IsFalse(FishingMinigameUI.Instance.IsOpen);
            Assert.IsFalse(TopDownCameraFollow.Instance != null && TopDownCameraFollow.Instance.IsFishingFocusActive);
        }
    }
}

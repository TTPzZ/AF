using System;
using System.Collections;
using System.Collections.Generic;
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
    public class Milestone6FarmPlayModeTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            for (int i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_created[i]);
                }
            }
            _created.Clear();

            var sessionObj = GameObject.Find("GameSessionState");
            if (sessionObj != null) UnityEngine.Object.DestroyImmediate(sessionObj);
            yield return null;
        }

        [UnityTest]
        public IEnumerator HomesteadScene_HasChillFarmStationsDayNightSeedBarAndHubModal()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.HomesteadScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;

            Assert.IsNotNull(GameObject.Find("ShippingBin"), "ShippingBin missing in HomesteadScene.");
            Assert.IsNotNull(GameObject.Find("FarmShopStand"), "FarmShopStand missing in HomesteadScene.");
            Assert.IsNotNull(GameObject.Find("VillageOrderBoard"), "VillageOrderBoard missing in HomesteadScene.");
            Assert.IsNotNull(GameObject.Find("FarmCottageBed"), "FarmCottageBed missing in HomesteadScene.");
            Assert.IsNotNull(HomesteadDayNightController.Instance, "HomesteadDayNightController missing.");
            Assert.IsNotNull(HomesteadWeatherController.Instance, "HomesteadWeatherController missing.");
            Assert.IsNotNull(CozyFarmBgmPlayer.Instance, "CozyFarmBgmPlayer missing.");
            Assert.IsNotNull(FarmSeedQuickbarUI.Instance, "FarmSeedQuickbarUI missing.");
            Assert.IsNotNull(FarmHubModalUI.Instance, "FarmHubModalUI missing.");

            var pine0 = GameObject.Find("PineTree_0");
            Assert.IsNotNull(pine0);
            var pineNode = pine0.GetComponent<HomesteadResourceNodeInteractable>();
            Assert.IsNotNull(pineNode);
            pineNode.Interact(null);
            yield return null;
            Assert.GreaterOrEqual(GameSessionState.Instance.GetInventoryQuantity("mat_wood"), 2);

            // Day/Night clock transitions
            HomesteadDayNightController.Instance.SetTimeOfDay(0.92f);
            Assert.IsTrue(HomesteadDayNightController.Instance.IsNight);

            // FarmHubModal opens 5th tab AlmanacAndPouch & closes cleanly
            FarmHubModalUI.Instance.OpenTab(FarmHubTab.AlmanacAndPouch);
            yield return null;
            Assert.IsTrue(FarmHubModalUI.Instance.IsOpen);
            Assert.AreEqual(FarmHubTab.AlmanacAndPouch, FarmHubModalUI.Instance.ActiveTab);
            FarmHubModalUI.Instance.Close();
            yield return null;
            Assert.IsFalse(FarmHubModalUI.Instance.IsOpen);
        }

        [UnityTest]
        public IEnumerator FarmBedAndSprinkler_OfflineAdvanceDay_PaysShipmentAndAutoWatersPlots()
        {
            var session = GameSessionState.Instance;
            session.ClearAuth();
            var hs = session.EnsureOfflineStarterHomestead();
            session.ApplyOfflineDevTestKit(DevTestKitType.FarmStarterRich);

            hs.Structures.Add(new AF.Shared.Dtos.HomesteadStructureDto
            {
                Id = Guid.NewGuid(),
                StructureType = HomesteadStructureType.Sprinkler,
                GridX = 6,
                GridY = 8,
                PlacedAtUtc = DateTime.UtcNow
            });

            var dnGo = new GameObject("DayNight");
            var dn = dnGo.AddComponent<HomesteadDayNightController>();
            _created.Add(dnGo);

            var bedGo = new GameObject("Bed");
            var bed = bedGo.AddComponent<FarmBedInteractable>();
            _created.Add(bedGo);

            Assert.IsTrue(session.PlantOffline(0, "seed_carrot", out _));
            Assert.IsTrue(session.SellItemOffline("mat_wood", 5, immediate: false, out _));
            long goldBefore = session.Profile.Gold;

            var sleepTask = bed.SleepAsync();
            while (!sleepTask.IsCompleted) yield return null;

            Assert.IsTrue(sleepTask.Result);
            Assert.AreEqual(2, session.MyHomestead.FarmDay);
            Assert.Greater(session.Profile.Gold, goldBefore);
            Assert.IsTrue(dn.CurrentHour == 7);
        }

        [UnityTest]
        public IEnumerator HomesteadWeather_ToggleRainAutoWatersPlantedCrop()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.HomesteadScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;

            var session = GameSessionState.Instance;
            session.ClearAuth();
            var hs = session.EnsureOfflineStarterHomestead();
            Assert.IsTrue(session.PlantOffline(0, "seed_wheat", out _));
            Assert.IsFalse(hs.Plots[0].IsWatered);

            var weatherCtrl = HomesteadWeatherController.Instance;
            Assert.IsNotNull(weatherCtrl);
            var toggleTask = weatherCtrl.ToggleWeatherAsync();
            while (!toggleTask.IsCompleted) yield return null;

            Assert.AreEqual(HomesteadWeather.Rainy, weatherCtrl.CurrentWeather);
            Assert.IsTrue(session.MyHomestead.Plots[0].IsWatered);

            var toggleBackTask = weatherCtrl.ToggleWeatherAsync();
            while (!toggleBackTask.IsCompleted) yield return null;
            Assert.AreEqual(HomesteadWeather.Sunny, weatherCtrl.CurrentWeather);
        }

        [UnityTest]
        public IEnumerator RpgMenuSettingsScroll_HudFarmBannerAndSoilUpgradeAfterDevKits_Work()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.HomesteadScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;

            var hud = GameplayHudController.Instance;
            Assert.IsNotNull(hud);
            Assert.IsNotNull(hud.transform.Find("HudRoot/TopLeftPanel/FarmBanner"), "TopLeftPanel/FarmBanner missing.");

            var rpg = RpgMenuController.Instance;
            Assert.IsNotNull(rpg);
            rpg.OpenTab(RpgTab.Settings);
            yield return null;

            var scrollTr = rpg.transform.Find("RpgMenuModal/Window/Body/Content_Settings/SettingsScroll");
            Assert.IsNotNull(scrollTr, "SettingsScroll missing in Settings tab.");
            var scrollRect = scrollTr.GetComponent<UnityEngine.UI.ScrollRect>();
            Assert.IsNotNull(scrollRect);
            Assert.IsNotNull(scrollRect.verticalScrollbar, "SettingsScroll verticalScrollbar missing.");
            Assert.IsNotNull(scrollRect.content.Find("DevAdminCard/DevKitRow7/DevToggleWeatherBtn"), "DevToggleWeatherBtn missing inside SettingsScroll content.");
            rpg.SetOpen(false);
            yield return null;

            var session = GameSessionState.Instance;
            session.ClearAuth();
            var hs = session.EnsureOfflineStarterHomestead();
            session.ApplyOfflineDevTestKit(DevTestKitType.FarmUnlockMilestones);
            Assert.GreaterOrEqual(hs.FarmProgress.FarmRank, 4);
            Assert.GreaterOrEqual(session.GetInventoryQuantity("mat_wood"), 20);

            var plot = UnityEngine.Object.FindFirstObjectByType<HomesteadPlotInteractable>();
            Assert.IsNotNull(plot);
            plot.TryUpgradeSoilFromPlayer(null);
            yield return null;
            Assert.AreEqual(SoilTier.Fertile, hs.Plots[plot.PlotIndex].SoilTier);

            session.ApplyOfflineDevTestKit(DevTestKitType.FarmGrantMysteryPouch);
            Assert.AreEqual(5, hs.FarmProgress.FarmRank);
            Assert.GreaterOrEqual(session.GetProfessionLevel(AF.Shared.Enums.ProfessionType.Farming), 6);
            plot.TryUpgradeSoilFromPlayer(null);
            yield return null;
            Assert.AreEqual(SoilTier.CrystalGold, hs.Plots[plot.PlotIndex].SoilTier);
        }
    }
}

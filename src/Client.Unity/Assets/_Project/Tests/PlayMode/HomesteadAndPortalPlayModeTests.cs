using System;
using System.Collections;
using System.Collections.Generic;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.Homestead;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AF.Client.Tests.PlayMode
{
    public class HomesteadAndPortalPlayModeTests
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
        public IEnumerator MiningNode_FishingSpot_PortalExtract_AndFoodBuffApplyToPlayerStats()
        {
            var session = GameSessionState.Instance;
            session.ClearAuth();

            var playerGo = new GameObject("Player");
            playerGo.AddComponent<CharacterController>();
            var combat = playerGo.AddComponent<PlayerCombatController>();
            _createdObjects.Add(playerGo);

            var nodeGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var mining = nodeGo.AddComponent<MiningNodeInteractable>();
            mining.OreItemId = "ore_mythril";
            _createdObjects.Add(nodeGo);

            var fishGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var fishing = fishGo.AddComponent<FishingSpotInteractable>();
            _createdObjects.Add(fishGo);

            var plotGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var plot = plotGo.AddComponent<HomesteadPlotInteractable>();
            plot.PlotIndex = 2;
            _createdObjects.Add(plotGo);
            Assert.That(plot.InteractionPrompt, Does.Contain("Plot #3"));

            var portalGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var portal = portalGo.AddComponent<TeleportPortal>();
            portal.TargetSceneName = AFSceneNames.HomesteadScene;
            portal.ExtractTripLootOnUse = true;
            _createdObjects.Add(portalGo);

            yield return null;

            // Mine ore into TripLoot
            mining.Interact(playerGo);
            Assert.AreEqual(1, session.TripLoot.Count);
            Assert.AreEqual("ore_mythril", session.TripLoot[0].ItemId);

            // Offline fishing gather into local inventory
            var fishTask = fishing.CatchFishAsync();
            while (!fishTask.IsCompleted) yield return null;
            Assert.IsTrue(fishTask.Result);
            Assert.AreEqual(1, session.Profile.Inventory.Count);
            Assert.AreEqual("fish_river", session.Profile.Inventory[0].ItemId);

            // Extract TripLoot via Portal helper (without triggering LoadScene)
            var extractTask = TeleportPortal.ExtractTripLootAsync();
            while (!extractTask.IsCompleted) yield return null;
            Assert.AreEqual(0, session.TripLoot.Count);
            Assert.AreEqual(2, session.Profile.Inventory.Count);

            // Apply cooked meal buff -> PlayerCombatController MaxHp/MaxStamina increase
            session.UpdateBuffAndInventory(new CookResponseDto
            {
                ActiveBuff = new ActiveBuffDto
                {
                    SourceItemId = "food_hearty_stew",
                    MaxHpBonus = 30,
                    MaxStaminaBonus = 15,
                    AttackDamageMultiplier = 1.0f,
                    StaminaRegenMultiplier = 1.0f,
                    ExpiresAtUtc = DateTime.UtcNow.AddMinutes(5)
                },
                Inventory = session.Profile.Inventory,
                Professions = session.Profile.Professions
            });
            combat.RefreshStatsFromSession(resetVitals: true);

            Assert.AreEqual(130f, combat.CombatModel.MaxHp, 0.01f);
            Assert.AreEqual(115f, combat.CombatModel.MaxStamina, 0.01f);
        }
    }
}

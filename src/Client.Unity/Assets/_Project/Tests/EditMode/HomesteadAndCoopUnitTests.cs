using System;
using System.Linq;
using AF.Client.Homestead;
using AF.Client.Network;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.InputSystem;

namespace AF.Client.Tests.EditMode
{
    public class HomesteadAndCoopUnitTests
    {
        [Test]
        public void HomesteadSimulationModel_PlantWaterTwoXSpeed_Harvest_Steal_AndCrossLinkedCooking()
        {
            var ownerId = Guid.NewGuid();
            var visitorId = Guid.NewGuid();
            var model = new HomesteadSimulationModel(ownerId, "Farmer");
            var t0 = new DateTime(2026, 12, 10, 8, 0, 0, DateTimeKind.Utc);

            // Plant seed_wheat (15s) on plot 0
            Assert.IsTrue(model.Plant(0, "seed_wheat", t0));
            Assert.AreEqual(4, model.GetItemCount("seed_wheat"));
            Assert.IsFalse(model.IsPlotReady(0, t0.AddSeconds(14)));

            // Water at t0 + 5s -> remaining 10s halves to 5s -> ready at t0 + 10s
            Assert.IsTrue(model.Water(0, t0.AddSeconds(5)));
            Assert.IsFalse(model.IsPlotReady(0, t0.AddSeconds(9)));
            Assert.IsTrue(model.IsPlotReady(0, t0.AddSeconds(10)));

            // Steal blocked when AllowVisitorSteal == false
            Assert.IsFalse(model.TryStealSeed(visitorId, 0, out _));

            // Steal succeeds when enabled, capped at 1 per plot
            model.State.AllowVisitorSteal = true;
            Assert.IsFalse(model.TryStealSeed(ownerId, 0, out _));
            Assert.IsTrue(model.TryStealSeed(visitorId, 0, out string stolen));
            Assert.AreEqual("seed_wheat", stolen);
            Assert.IsFalse(model.TryStealSeed(visitorId, 0, out _));

            // Harvest yields 2 crop_wheat + 1 bonus seed_wheat
            Assert.IsTrue(model.Harvest(0, t0.AddSeconds(10), out string cropId, out int qty));
            Assert.AreEqual("crop_wheat", cropId);
            Assert.AreEqual(2, qty);
            Assert.AreEqual(2, model.GetItemCount("crop_wheat"));
            Assert.AreEqual(5, model.GetItemCount("seed_wheat"));

            // Cross-linked cooking: crop_wheat x2 + fish_river x1 -> Hearty Stew buff
            model.AddItem("fish_river", 1);
            Assert.IsTrue(model.TryCook("recipe_hearty_stew", t0.AddSeconds(20), out var buff));
            Assert.NotNull(buff);
            Assert.AreEqual("food_hearty_stew", buff.SourceItemId);
            Assert.AreEqual(30, buff.MaxHpBonus);
            Assert.AreEqual(15, buff.MaxStaminaBonus);
            Assert.AreEqual(25, model.CookingXp);
        }

        [Test]
        public void CoopSessionManager_EvaluateConnectionApproval_EnforcesMaxFourPlayers()
        {
            for (int count = 0; count < 4; count++)
            {
                var decision = CoopSessionManager.EvaluateConnectionApproval(count, 4);
                Assert.IsTrue(decision.Approved, $"Expected count {count} to be approved");
                Assert.IsTrue(decision.CreatePlayerObject);
            }

            var fifth = CoopSessionManager.EvaluateConnectionApproval(4, 4);
            Assert.IsFalse(fifth.Approved);
            Assert.IsFalse(fifth.CreatePlayerObject);
            Assert.That(fifth.Reason, Does.Contain("max 4 players"));

            var customCap = CoopSessionManager.EvaluateConnectionApproval(2, 2);
            Assert.IsFalse(customCap.Approved);
        }

        [Test]
        public void PlayerControlsInputActions_DefinesRequiredPcAndGamepadBindings()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Project/InputActions/PlayerControls.inputactions");
            Assert.IsNotNull(asset, "PlayerControls.inputactions asset must exist.");

            var map = asset.FindActionMap("Gameplay", throwIfNotFound: false);
            Assert.IsNotNull(map, "Gameplay action map must exist.");

            var move = map.FindAction("Move", false);
            var aim = map.FindAction("Aim", false);
            var attack = map.FindAction("Attack", false);
            var parry = map.FindAction("Parry", false);
            var dodge = map.FindAction("Dodge", false);
            var interact = map.FindAction("Interact", false);

            Assert.IsNotNull(move);
            Assert.IsNotNull(aim);
            Assert.IsNotNull(attack);
            Assert.IsNotNull(parry);
            Assert.IsNotNull(dodge);
            Assert.IsNotNull(interact);

            Assert.IsTrue(move.bindings.Any(b => b.path == "<Keyboard>/w"));
            Assert.IsTrue(move.bindings.Any(b => b.path == "<Keyboard>/a"));
            Assert.IsTrue(move.bindings.Any(b => b.path == "<Keyboard>/s"));
            Assert.IsTrue(move.bindings.Any(b => b.path == "<Keyboard>/d"));
            Assert.IsTrue(move.bindings.Any(b => b.path == "<Gamepad>/leftStick"));

            Assert.IsTrue(aim.bindings.Any(b => b.path == "<Mouse>/position"));
            Assert.IsTrue(aim.bindings.Any(b => b.path == "<Gamepad>/rightStick"));
            Assert.IsTrue(attack.bindings.Any(b => b.path == "<Mouse>/leftButton"));
            Assert.IsTrue(parry.bindings.Any(b => b.path == "<Mouse>/rightButton"));
            Assert.IsTrue(dodge.bindings.Any(b => b.path == "<Keyboard>/space"));
            Assert.IsTrue(interact.bindings.Any(b => b.path == "<Keyboard>/e"));
        }
    }
}

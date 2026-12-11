using System;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Shared.Catalog;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Localization;
using AF.Shared.Math;
using NUnit.Framework;
using UnityEngine;

namespace AF.Client.Tests.EditMode
{
    public class Milestone9CookingAlchemyEditModeTests
    {
        [TearDown]
        public void TearDown()
        {
            var sessionObj = GameObject.Find("GameSessionState");
            if (sessionObj != null) UnityEngine.Object.DestroyImmediate(sessionObj);
        }

        [Test]
        public void CookingAlchemyMath_And_CombatFlaskUpgrades_WorkCorrectly()
        {
            Assert.AreEqual(CookingQuality.Normal, CookingAlchemyMath.EvaluateMinigameQuality(0.25f, 1));
            Assert.AreEqual(CookingQuality.Delicious, CookingAlchemyMath.EvaluateMinigameQuality(0.60f, 1));
            Assert.AreEqual(CookingQuality.Masterpiece, CookingAlchemyMath.EvaluateMinigameQuality(0.90f, 1));

            var model = new CombatStateModel();
            model.ConfigureStats(120f, 100f, 10, 5, 1f, 1f, resetVitals: true, parryStaminaRestore: 18f);
            model.ConfigureFlask(5, 62f, 10f, refillIfIncreased: true);
            Assert.AreEqual(5, model.MaxFlaskCharges);
            Assert.AreEqual(5, model.FlaskCharges);

            Assert.AreEqual(HitResolution.Damaged, model.ReceiveIncomingHit(90f, out _, isParryable: false));
            Assert.IsTrue(model.TryConsumeStamina(40f));
            float hpBefore = model.CurrentHp;
            float stamBefore = model.CurrentStamina;

            Assert.IsTrue(model.TryStartFlask());
            model.Tick(CombatMath.FlaskDrinkDurationSec + 0.05f);
            Assert.IsTrue(model.FlaskCompletedThisTick);
            Assert.AreEqual(4, model.FlaskCharges);
            Assert.AreEqual(Mathf.Min(120f, hpBefore + 62f), model.CurrentHp, 0.1f);
            Assert.GreaterOrEqual(model.CurrentStamina, stamBefore + 9.5f);

            // Parry stamina restore bonus
            float stamPreParry = model.CurrentStamina;
            Assert.IsTrue(model.TryStartParry());
            Assert.AreEqual(HitResolution.Parried, model.ReceiveIncomingHit(25f, out _, isParryable: true));
            Assert.GreaterOrEqual(model.CurrentStamina, Mathf.Min(100f, stamPreParry - CombatMath.ParryStaminaCost + CombatMath.ParryStaminaRefund + 17f));
        }

        [Test]
        public void OfflineCookingAlchemyLoop_DualBuffQuickCraftStoreConsumeAndRankUp_Work()
        {
            var session = GameSessionState.Instance;
            session.ClearAuth();
            session.ApplyOfflineDevTestKit(DevTestKitType.CookingAlchemyStarterKit);

            Assert.IsFalse(session.CraftCookingV2Offline(new CookCraftV2Request
            {
                RecipeId = "recipe_hearty_stew",
                UseQuickCraft = true
            }, out _, out var quickErr));
            Assert.AreEqual("QUICK_CRAFT_LOCKED", quickErr);

            // Store Masterpiece stew in bag
            Assert.IsTrue(session.CraftCookingV2Offline(new CookCraftV2Request
            {
                RecipeId = "recipe_hearty_stew",
                TimingAccuracy = 0.96f,
                ConsumeImmediately = false
            }, out var storedDto, out _));
            Assert.AreEqual(CookingQuality.Masterpiece, storedDto.Quality);
            Assert.IsNull(session.Profile.ActiveBuff);

            // Craft 2 more times -> Quick craft unlocked & Dish buff active
            for (int i = 0; i < 2; i++)
            {
                Assert.IsTrue(session.CraftCookingV2Offline(new CookCraftV2Request
                {
                    RecipeId = "recipe_hearty_stew",
                    TimingAccuracy = 0.90f,
                    ConsumeImmediately = true
                }, out _, out _));
            }
            Assert.IsTrue(CookingAlchemyMath.CanQuickCraft(session.Profile.CookingAlchemyProgress, "recipe_hearty_stew"));
            Assert.IsNotNull(session.Profile.ActiveBuff);

            // Craft Combat Elixir -> Dual Buff active simultaneously!
            Assert.IsTrue(session.CraftCookingV2Offline(new CookCraftV2Request
            {
                RecipeId = "recipe_elixir_crit_fury",
                TimingAccuracy = 0.92f,
                ConsumeImmediately = true
            }, out _, out _));
            Assert.IsNotNull(session.Profile.ActiveBuff);
            Assert.IsNotNull(session.GetActiveElixir());
            Assert.Greater(session.GetEffectiveElixirCombatBonuses().CritChanceBonus, 0.15f);

            // Rank Up & Upgrade Flask
            Assert.IsTrue(session.RankUpCookingOffline(out var rankDto, out _));
            Assert.AreEqual(2, rankDto.NewRank);
            Assert.IsTrue(session.UpgradeFlaskOffline(out var flaskDto, out _));
            Assert.AreEqual(2, flaskDto.NewFlaskTier);
            Assert.AreEqual(4, session.GetFlaskProfile().MaxCharges);
        }

        [Test]
        public void LocalizationTable_VietnameseAndEnglishParity_RemainsExactWithM9Keys()
        {
            var viKeys = LocalizationTable.GetAllKeys(GameLanguage.Vietnamese);
            var enKeys = LocalizationTable.GetAllKeys(GameLanguage.English);
            Assert.AreEqual(viKeys.Count, enKeys.Count);
            Assert.Contains("ui.cook_hub_btn", new System.Collections.Generic.List<string>(viKeys));
            Assert.Contains("prompt.alchemy_cauldron", new System.Collections.Generic.List<string>(viKeys));
            Assert.Contains("status.COOK_V2_ACTIVATED", new System.Collections.Generic.List<string>(enKeys));
            Assert.AreEqual(21, GameCatalog.CulinaryAlmanac.Count);
        }
    }
}

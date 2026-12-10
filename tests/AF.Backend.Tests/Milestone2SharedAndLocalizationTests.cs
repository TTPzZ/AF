using System;
using System.Collections.Generic;
using System.Linq;
using AF.Shared.Catalog;
using AF.Shared.Enums;
using AF.Shared.Localization;
using AF.Shared.Math;
using Xunit;

namespace AF.Backend.Tests
{
    public class Milestone2SharedAndLocalizationTests
    {
        [Fact]
        public void LocalizationTable_HasExactKeyParity_BetweenVietnameseAndEnglish()
        {
            var viKeys = new HashSet<string>(LocalizationTable.GetAllKeys(GameLanguage.Vietnamese), StringComparer.Ordinal);
            var enKeys = new HashSet<string>(LocalizationTable.GetAllKeys(GameLanguage.English), StringComparer.Ordinal);

            Assert.NotEmpty(viKeys);
            Assert.Equal(viKeys.Count, enKeys.Count);
            Assert.True(viKeys.SetEquals(enKeys),
                $"Key mismatch. Missing in EN: [{string.Join(", ", viKeys.Except(enKeys))}]; Missing in VI: [{string.Join(", ", enKeys.Except(viKeys))}]");

            foreach (var key in viKeys)
            {
                Assert.False(string.IsNullOrWhiteSpace(LocalizationTable.Get(key, GameLanguage.Vietnamese)), $"Empty VI value for {key}");
                Assert.False(string.IsNullOrWhiteSpace(LocalizationTable.Get(key, GameLanguage.English)), $"Empty EN value for {key}");
            }
        }

        [Fact]
        public void LocalizationTable_CoversAllCatalogItemsRecipesProfessionsQualitiesStructuresAndErrors()
        {
            var viKeys = new HashSet<string>(LocalizationTable.GetAllKeys(GameLanguage.Vietnamese), StringComparer.Ordinal);

            foreach (var itemId in GameCatalog.Items.Keys)
            {
                Assert.Contains("item." + itemId, viKeys);
                Assert.NotEqual("item." + itemId, LocalizationTable.GetItemName(itemId, GameLanguage.Vietnamese));
                Assert.NotEqual("item." + itemId, LocalizationTable.GetItemName(itemId, GameLanguage.English));
            }

            foreach (var recipeId in GameCatalog.Recipes.Keys)
            {
                Assert.Contains("recipe." + recipeId, viKeys);
                Assert.NotEqual("recipe." + recipeId, LocalizationTable.GetRecipeName(recipeId, GameLanguage.Vietnamese));
                Assert.NotEqual("recipe." + recipeId, LocalizationTable.GetRecipeName(recipeId, GameLanguage.English));
            }

            foreach (ProfessionType prof in Enum.GetValues(typeof(ProfessionType)))
            {
                Assert.Contains("prof." + prof, viKeys);
            }

            foreach (QualityTier tier in Enum.GetValues(typeof(QualityTier)))
            {
                Assert.Contains("quality." + tier, viKeys);
            }

            foreach (HomesteadStructureType st in Enum.GetValues(typeof(HomesteadStructureType)))
            {
                Assert.Contains("struct." + st, viKeys);
                Assert.True(GameCatalog.Structures.ContainsKey(st));
            }

            string[] requiredErrorCodes =
            {
                "INVALID_REGISTRATION", "USERNAME_TAKEN", "INVALID_LOGIN", "PLAYER_NOT_FOUND",
                "INVALID_GATHER", "INVALID_QUANTITY", "INVALID_PROFESSION", "INVENTORY_OVERFLOW",
                "INVALID_RECIPE", "INVALID_ITEM", "INSUFFICIENT_MATERIALS", "RECIPE_LEVEL_LOCKED",
                "INVALID_FISH_TIMING", "EQUIPMENT_NOT_FOUND", "NOT_EQUIPMENT_OWNER", "NOT_EQUIPPABLE",
                "INVALID_ESCROW_RECIPE", "INSUFFICIENT_GOLD", "ESCROW_NOT_FOUND", "SELF_ACCEPT_FORBIDDEN",
                "ESCROW_NOT_OPEN", "NOT_ASSIGNED_BLACKSMITH", "ESCROW_NOT_IN_PROGRESS", "GOLD_OVERFLOW",
                "NOT_ESCROW_PARTICIPANT", "ESCROW_ALREADY_FINALIZED",
                "HOMESTEAD_NOT_FOUND", "INVALID_SETTINGS", "INVALID_PLANT_REQUEST", "INVALID_SEED",
                "PLOT_NOT_FOUND", "PLOT_OCCUPIED", "INSUFFICIENT_SEEDS", "INVALID_PLOT",
                "PLOT_EMPTY", "CROP_NOT_READY", "UNKNOWN_CROP", "SELF_STEAL_FORBIDDEN",
                "STEAL_DISABLED", "PLOT_ALREADY_STOLEN", "STEAL_QUOTA_EXCEEDED",
                "GRID_OUT_OF_BOUNDS", "INVALID_STRUCTURE", "CELL_OCCUPIED", "STRUCTURE_NOT_FOUND",
                "NOT_HOMESTEAD_OWNER", "PLOT_HAS_CROP", "PLOT_LIMIT_REACHED",
                "VISIT_DISABLED", "VISITOR_BUILD_FORBIDDEN"
            };

            foreach (var code in requiredErrorCodes)
            {
                Assert.Contains("err." + code, viKeys);
            }
        }

        [Fact]
        public void HomesteadGridMath_BoundsRotationWorldRoundTrip_AndDemolishRefund_AreDeterministic()
        {
            Assert.True(HomesteadGridMath.IsInBounds(0, 0));
            Assert.True(HomesteadGridMath.IsInBounds(19, 19));
            Assert.False(HomesteadGridMath.IsInBounds(-1, 0));
            Assert.False(HomesteadGridMath.IsInBounds(0, -1));
            Assert.False(HomesteadGridMath.IsInBounds(20, 0));
            Assert.False(HomesteadGridMath.IsInBounds(0, 20));

            Assert.Equal(0, HomesteadGridMath.NormalizeRotation(0));
            Assert.Equal(90, HomesteadGridMath.NormalizeRotation(90));
            Assert.Equal(180, HomesteadGridMath.NormalizeRotation(180));
            Assert.Equal(270, HomesteadGridMath.NormalizeRotation(270));
            Assert.Equal(0, HomesteadGridMath.NormalizeRotation(360));
            Assert.Equal(270, HomesteadGridMath.NormalizeRotation(-90));
            Assert.Equal(90, HomesteadGridMath.NormalizeRotation(450));

            for (int gx = 0; gx < HomesteadGridMath.GridWidth; gx++)
            {
                for (int gy = 0; gy < HomesteadGridMath.GridHeight; gy++)
                {
                    var (wx, wz) = HomesteadGridMath.GridToWorldCenter(gx, gy);
                    var (rx, ry) = HomesteadGridMath.WorldToGrid(wx, wz);
                    Assert.Equal(gx, rx);
                    Assert.Equal(gy, ry);
                }
            }

            // FarmPlot costs mat_wood x2, mat_stone x1 -> 50% rounded up: mat_wood x1, mat_stone x1
            var farmRefund = HomesteadGridMath.ComputeDemolishRefund(HomesteadStructureType.FarmPlot);
            Assert.Equal(1, farmRefund.Single(r => r.ItemId == "mat_wood").Quantity);
            Assert.Equal(1, farmRefund.Single(r => r.ItemId == "mat_stone").Quantity);

            // Forge costs mat_stone x4, ore_iron x2 -> mat_stone x2, ore_iron x1
            var forgeRefund = HomesteadGridMath.ComputeDemolishRefund(HomesteadStructureType.Forge);
            Assert.Equal(2, forgeRefund.Single(r => r.ItemId == "mat_stone").Quantity);
            Assert.Equal(1, forgeRefund.Single(r => r.ItemId == "ore_iron").Quantity);
        }

        [Fact]
        public void FishingAndMiningMath_ScaleWithLevelAndTiming_AndClampSafely()
        {
            Assert.True(FishingMath.IsPerfectTiming(0.85f));
            Assert.True(FishingMath.IsPerfectTiming(1.0f));
            Assert.False(FishingMath.IsPerfectTiming(0.849f));
            Assert.False(FishingMath.IsPerfectTiming(float.NaN));

            float baseLvl1 = FishingMath.ComputeRareFishChance(1, 0f);
            float perfectLvl1 = FishingMath.ComputeRareFishChance(1, 0.90f);
            float highLvl = FishingMath.ComputeRareFishChance(30, 0.95f);
            Assert.Equal(0.08f, baseLvl1, 3);
            Assert.True(perfectLvl1 > baseLvl1);
            Assert.True(highLvl <= 0.85f);

            Assert.Equal(15, FishingMath.ComputeFishingXp(false, 0f));
            Assert.Equal(22, FishingMath.ComputeFishingXp(false, 0.90f));
            Assert.Equal(52, FishingMath.ComputeFishingXp(true, 0.90f));

            Assert.Equal(3, MiningMath.NodeMaxHits);
            Assert.Equal(12f, MiningMath.NodeRespawnSeconds);
            Assert.Equal(0.08f, MiningMath.ComputeRareOreChance(1), 3);
            Assert.True(MiningMath.ComputeRareOreChance(5) > MiningMath.ComputeRareOreChance(1));
            Assert.Equal(0.65f, MiningMath.ComputeRareOreChance(50), 3);
        }
    }
}

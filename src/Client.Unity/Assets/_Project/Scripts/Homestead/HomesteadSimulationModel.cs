using System;
using System.Collections.Generic;
using AF.Shared.Catalog;
using AF.Shared.Dtos;
using AF.Shared.Enums;

namespace AF.Client.Homestead
{
    public class HomesteadSimulationModel
    {
        public HomesteadDto State { get; }
        public Dictionary<string, int> OwnerInventory { get; } = new Dictionary<string, int>();
        public int FarmingXp { get; private set; }
        public int CookingXp { get; private set; }
        public ActiveBuffDto ActiveBuff { get; private set; }

        public HomesteadSimulationModel(Guid ownerPlayerId, string ownerName = "Player")
        {
            State = new HomesteadDto
            {
                OwnerPlayerId = ownerPlayerId,
                OwnerDisplayName = ownerName,
                AllowVisitorSteal = false,
                StealQuotaPerVisitor = 2,
                StealCooldownSeconds = 300,
                UpdatedAtUtc = DateTime.UtcNow
            };

            for (int i = 0; i < 6; i++)
            {
                State.Plots.Add(new HomesteadPlotDto { PlotIndex = i });
            }

            OwnerInventory["seed_wheat"] = 5;
            OwnerInventory["seed_herb"] = 3;
            OwnerInventory["seed_fiber"] = 3;
        }

        public void AddItem(string itemId, int quantity)
        {
            if (string.IsNullOrEmpty(itemId) || quantity <= 0) return;
            OwnerInventory[itemId] = GetItemCount(itemId) + quantity;
        }

        public int GetItemCount(string itemId) =>
            OwnerInventory.TryGetValue(itemId, out int count) ? count : 0;

        public bool TryConsumeItem(string itemId, int quantity)
        {
            int cur = GetItemCount(itemId);
            if (cur < quantity) return false;
            OwnerInventory[itemId] = cur - quantity;
            return true;
        }

        public bool Plant(int plotIndex, string seedItemId, DateTime utcNow)
        {
            if (plotIndex < 0 || plotIndex >= State.Plots.Count) return false;
            if (!GameCatalog.Crops.TryGetValue(seedItemId, out var crop)) return false;

            var plot = State.Plots[plotIndex];
            if (!string.IsNullOrEmpty(plot.CropId)) return false;
            if (!TryConsumeItem(seedItemId, 1)) return false;

            utcNow = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
            plot.CropId = crop.CropItemId;
            plot.PlantedAtUtc = utcNow;
            plot.GrowthSeconds = crop.GrowthSeconds;
            plot.IsWatered = false;
            plot.StealCount = 0;
            plot.ReadyAtUtc = utcNow.AddSeconds(crop.GrowthSeconds);
            State.UpdatedAtUtc = utcNow;
            return true;
        }

        public bool Water(int plotIndex, DateTime utcNow)
        {
            if (plotIndex < 0 || plotIndex >= State.Plots.Count) return false;
            var plot = State.Plots[plotIndex];
            if (string.IsNullOrEmpty(plot.CropId) || !plot.PlantedAtUtc.HasValue) return false;

            if (!plot.IsWatered)
            {
                utcNow = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
                double elapsed = Math.Max(0.0, (utcNow - plot.PlantedAtUtc.Value).TotalSeconds);
                double remaining = Math.Max(0.0, plot.GrowthSeconds - elapsed);
                plot.GrowthSeconds = remaining > 0
                    ? Math.Max(1, (int)Math.Ceiling(elapsed + remaining / 2.0))
                    : plot.GrowthSeconds;
                plot.IsWatered = true;
                plot.ReadyAtUtc = plot.PlantedAtUtc.Value.AddSeconds(plot.GrowthSeconds);
                FarmingXp += 10;
                State.UpdatedAtUtc = utcNow;
            }

            return true;
        }

        public bool IsPlotReady(int plotIndex, DateTime utcNow)
        {
            if (plotIndex < 0 || plotIndex >= State.Plots.Count) return false;
            var plot = State.Plots[plotIndex];
            if (string.IsNullOrEmpty(plot.CropId) || !plot.ReadyAtUtc.HasValue) return false;
            return DateTime.SpecifyKind(utcNow, DateTimeKind.Utc) >= plot.ReadyAtUtc.Value;
        }

        public bool Harvest(int plotIndex, DateTime utcNow, out string harvestedCropId, out int harvestedQuantity)
        {
            harvestedCropId = string.Empty;
            harvestedQuantity = 0;
            if (!IsPlotReady(plotIndex, utcNow)) return false;

            var plot = State.Plots[plotIndex];
            if (!GameCatalog.TryGetCropBySeedOrCropId(plot.CropId, out var crop)) return false;

            AddItem(crop.CropItemId, crop.HarvestYield);
            if (crop.BonusSeedChance > 0)
            {
                AddItem(crop.SeedItemId, crop.BonusSeedChance);
            }

            harvestedCropId = crop.CropItemId;
            harvestedQuantity = crop.HarvestYield;
            FarmingXp += 20;

            plot.CropId = null;
            plot.PlantedAtUtc = null;
            plot.GrowthSeconds = 0;
            plot.IsWatered = false;
            plot.StealCount = 0;
            plot.ReadyAtUtc = null;
            State.UpdatedAtUtc = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
            return true;
        }

        public bool TryStealSeed(Guid visitorId, int plotIndex, out string stolenSeedId)
        {
            stolenSeedId = string.Empty;
            if (visitorId == State.OwnerPlayerId) return false;
            if (!State.AllowVisitorSteal) return false;
            if (plotIndex < 0 || plotIndex >= State.Plots.Count) return false;

            var plot = State.Plots[plotIndex];
            if (string.IsNullOrEmpty(plot.CropId) || plot.StealCount >= 1) return false;
            if (!GameCatalog.TryGetCropBySeedOrCropId(plot.CropId, out var crop)) return false;

            plot.StealCount += 1;
            stolenSeedId = crop.SeedItemId;
            return true;
        }

        public bool TryCook(string recipeId, DateTime utcNow, out ActiveBuffDto buff)
        {
            buff = null;
            if (!GameCatalog.Recipes.TryGetValue(recipeId, out var recipe) || recipe.Profession != ProfessionType.CookingAlchemy)
            {
                return false;
            }

            if (!GameCatalog.Items.TryGetValue(recipe.OutputItemId, out var output))
            {
                return false;
            }

            for (int i = 0; i < recipe.Ingredients.Count; i++)
            {
                if (GetItemCount(recipe.Ingredients[i].ItemId) < recipe.Ingredients[i].Quantity)
                {
                    return false;
                }
            }

            for (int i = 0; i < recipe.Ingredients.Count; i++)
            {
                TryConsumeItem(recipe.Ingredients[i].ItemId, recipe.Ingredients[i].Quantity);
            }

            utcNow = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
            CookingXp += recipe.XpReward;
            buff = new ActiveBuffDto
            {
                SourceItemId = output.Id,
                MaxHpBonus = output.BuffMaxHpBonus,
                MaxStaminaBonus = output.BuffMaxStaminaBonus,
                AttackDamageMultiplier = output.BuffAttackDamageMultiplier,
                StaminaRegenMultiplier = output.BuffStaminaRegenMultiplier,
                ExpiresAtUtc = utcNow.AddSeconds(output.BuffDurationSeconds)
            };
            ActiveBuff = buff;
            return true;
        }
    }
}

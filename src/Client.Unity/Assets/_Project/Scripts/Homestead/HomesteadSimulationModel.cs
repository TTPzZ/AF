using System;
using System.Collections.Generic;
using AF.Shared.Catalog;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Math;

namespace AF.Client.Homestead
{
    public class HomesteadSimulationModel
    {
        private const int MaxPlots = HomesteadGridMath.GridWidth * HomesteadGridMath.GridHeight;

        public HomesteadDto State { get; }
        public List<HomesteadStructureDto> Structures => State.Structures;
        public Dictionary<string, int> OwnerInventory { get; } = new Dictionary<string, int>();
        public int FarmingXp { get; private set; }
        public int CookingXp { get; private set; }
        public ActiveBuffDto ActiveBuff { get; private set; }

        public HomesteadSimulationModel(Guid ownerPlayerId, string ownerName = "Player")
        {
            DateTime now = DateTime.UtcNow;
            State = new HomesteadDto
            {
                OwnerPlayerId = ownerPlayerId,
                OwnerDisplayName = ownerName,
                AllowVisitorVisit = true,
                AllowVisitorSteal = false,
                StealQuotaPerVisitor = 2,
                StealCooldownSeconds = 300,
                GridWidth = HomesteadGridMath.GridWidth,
                GridHeight = HomesteadGridMath.GridHeight,
                UpdatedAtUtc = now
            };

            int plotIdx = 0;
            for (int y = 8; y <= 9; y++)
            {
                for (int x = 7; x <= 9; x++)
                {
                    State.Plots.Add(new HomesteadPlotDto { PlotIndex = plotIdx });
                    State.Structures.Add(new HomesteadStructureDto
                    {
                        Id = Guid.NewGuid(),
                        StructureType = HomesteadStructureType.FarmPlot,
                        GridX = x,
                        GridY = y,
                        RotationDegrees = 0,
                        LinkedPlotIndex = plotIdx,
                        PlacedAtUtc = now
                    });
                    plotIdx++;
                }
            }

            State.Structures.Add(new HomesteadStructureDto
            {
                Id = Guid.NewGuid(),
                StructureType = HomesteadStructureType.CookingStation,
                GridX = 12,
                GridY = 8,
                RotationDegrees = 0,
                PlacedAtUtc = now
            });
            State.Structures.Add(new HomesteadStructureDto
            {
                Id = Guid.NewGuid(),
                StructureType = HomesteadStructureType.Forge,
                GridX = 12,
                GridY = 10,
                RotationDegrees = 0,
                PlacedAtUtc = now
            });
            State.Structures.Add(new HomesteadStructureDto
            {
                Id = Guid.NewGuid(),
                StructureType = HomesteadStructureType.Chest,
                GridX = 11,
                GridY = 7,
                RotationDegrees = 0,
                PlacedAtUtc = now
            });
            State.Structures.Add(new HomesteadStructureDto
            {
                Id = Guid.NewGuid(),
                StructureType = HomesteadStructureType.Lantern,
                GridX = 10,
                GridY = 7,
                RotationDegrees = 0,
                PlacedAtUtc = now
            });

            OwnerInventory["seed_wheat"] = 5;
            OwnerInventory["seed_herb"] = 3;
            OwnerInventory["seed_fiber"] = 3;
            OwnerInventory["mat_wood"] = 12;
            OwnerInventory["mat_stone"] = 8;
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

        public bool PlaceStructure(
            HomesteadStructureType type,
            int gridX,
            int gridY,
            int rotationDegrees,
            DateTime utcNow,
            out HomesteadStructureDto placed)
        {
            placed = null;
            if (!HomesteadGridMath.IsInBounds(gridX, gridY)) return false;
            if (!GameCatalog.Structures.TryGetValue(type, out var def)) return false;

            for (int i = 0; i < State.Structures.Count; i++)
            {
                var existing = State.Structures[i];
                if (existing.GridX == gridX && existing.GridY == gridY)
                {
                    return false;
                }
            }

            if (def.BuildCosts != null)
            {
                for (int i = 0; i < def.BuildCosts.Count; i++)
                {
                    var cost = def.BuildCosts[i];
                    if (cost != null && cost.Quantity > 0 && GetItemCount(cost.ItemId) < cost.Quantity)
                    {
                        return false;
                    }
                }
            }

            int? linkedPlotIndex = null;
            if (type == HomesteadStructureType.FarmPlot)
            {
                int nextPlot = AllocateSmallestUnusedPlotIndex();
                if (nextPlot < 0)
                {
                    return false;
                }
                linkedPlotIndex = nextPlot;
            }

            if (def.BuildCosts != null)
            {
                for (int i = 0; i < def.BuildCosts.Count; i++)
                {
                    var cost = def.BuildCosts[i];
                    if (cost != null && cost.Quantity > 0)
                    {
                        TryConsumeItem(cost.ItemId, cost.Quantity);
                    }
                }
            }

            utcNow = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
            if (linkedPlotIndex.HasValue)
            {
                State.Plots.Add(new HomesteadPlotDto { PlotIndex = linkedPlotIndex.Value });
            }

            placed = new HomesteadStructureDto
            {
                Id = Guid.NewGuid(),
                StructureType = type,
                GridX = gridX,
                GridY = gridY,
                RotationDegrees = HomesteadGridMath.NormalizeRotation(rotationDegrees),
                LinkedPlotIndex = linkedPlotIndex,
                PlacedAtUtc = utcNow
            };
            State.Structures.Add(placed);
            State.UpdatedAtUtc = utcNow;
            return true;
        }

        public bool MoveStructure(Guid structureId, int gridX, int gridY, int rotationDegrees, DateTime utcNow)
        {
            if (!HomesteadGridMath.IsInBounds(gridX, gridY)) return false;

            HomesteadStructureDto target = null;
            for (int i = 0; i < State.Structures.Count; i++)
            {
                var s = State.Structures[i];
                if (s.Id == structureId)
                {
                    target = s;
                }
                else if (s.GridX == gridX && s.GridY == gridY)
                {
                    return false;
                }
            }

            if (target == null) return false;

            target.GridX = gridX;
            target.GridY = gridY;
            target.RotationDegrees = HomesteadGridMath.NormalizeRotation(rotationDegrees);
            State.UpdatedAtUtc = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
            return true;
        }

        public bool DemolishStructure(Guid structureId, DateTime utcNow)
        {
            int structureIndex = -1;
            HomesteadStructureDto target = null;
            for (int i = 0; i < State.Structures.Count; i++)
            {
                if (State.Structures[i].Id == structureId)
                {
                    structureIndex = i;
                    target = State.Structures[i];
                    break;
                }
            }

            if (target == null) return false;

            int plotListIndex = -1;
            if (target.StructureType == HomesteadStructureType.FarmPlot && target.LinkedPlotIndex.HasValue)
            {
                int linkedIdx = target.LinkedPlotIndex.Value;
                for (int i = 0; i < State.Plots.Count; i++)
                {
                    if (State.Plots[i].PlotIndex == linkedIdx)
                    {
                        if (!string.IsNullOrEmpty(State.Plots[i].CropId))
                        {
                            return false;
                        }
                        plotListIndex = i;
                        break;
                    }
                }
            }

            if (plotListIndex >= 0)
            {
                State.Plots.RemoveAt(plotListIndex);
            }

            State.Structures.RemoveAt(structureIndex);

            var refunds = HomesteadGridMath.ComputeDemolishRefund(target.StructureType);
            for (int i = 0; i < refunds.Count; i++)
            {
                AddItem(refunds[i].ItemId, refunds[i].Quantity);
            }

            State.UpdatedAtUtc = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
            return true;
        }

        public bool Plant(int plotIndex, string seedItemId, DateTime utcNow)
        {
            var plot = FindPlot(plotIndex);
            if (plot == null) return false;
            if (!GameCatalog.Crops.TryGetValue(seedItemId, out var crop)) return false;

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
            var plot = FindPlot(plotIndex);
            if (plot == null) return false;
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
            var plot = FindPlot(plotIndex);
            if (plot == null) return false;
            if (string.IsNullOrEmpty(plot.CropId) || !plot.ReadyAtUtc.HasValue) return false;
            return DateTime.SpecifyKind(utcNow, DateTimeKind.Utc) >= plot.ReadyAtUtc.Value;
        }

        public bool Harvest(int plotIndex, DateTime utcNow, out string harvestedCropId, out int harvestedQuantity)
        {
            harvestedCropId = string.Empty;
            harvestedQuantity = 0;
            if (!IsPlotReady(plotIndex, utcNow)) return false;

            var plot = FindPlot(plotIndex);
            if (plot == null) return false;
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

            var plot = FindPlot(plotIndex);
            if (plot == null) return false;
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

        private HomesteadPlotDto FindPlot(int plotIndex)
        {
            if (plotIndex < 0) return null;
            for (int i = 0; i < State.Plots.Count; i++)
            {
                if (State.Plots[i].PlotIndex == plotIndex)
                {
                    return State.Plots[i];
                }
            }
            return null;
        }

        private int AllocateSmallestUnusedPlotIndex()
        {
            var used = new HashSet<int>();
            for (int i = 0; i < State.Plots.Count; i++)
            {
                used.Add(State.Plots[i].PlotIndex);
            }

            for (int idx = 0; idx < MaxPlots; idx++)
            {
                if (!used.Contains(idx))
                {
                    return idx;
                }
            }

            return -1;
        }
    }
}

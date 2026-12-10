using System;
using System.Collections.Generic;
using AF.Shared.Catalog;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Math;
using UnityEngine;

namespace AF.Client.Core
{
    public class GameSessionState : MonoBehaviour
    {
        private static GameSessionState _instance;
        public static GameSessionState Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("GameSessionState");
                    _instance = go.AddComponent<GameSessionState>();
                    if (Application.isPlaying) DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        public string BackendBaseUrl { get; set; } = ResolveDefaultBackendUrl();
        public string JwtToken { get; private set; } = string.Empty;
        public DateTime TokenExpiresAtUtc { get; private set; }
        public PlayerProfileDto Profile { get; private set; } = new PlayerProfileDto();
        public HomesteadDto MyHomestead { get; set; }
        public HomesteadDto VisitedHomestead { get; set; }
        public LobbyDto ActiveLobby { get; set; }
        public TradeSessionDto ActiveTrade { get; set; }
        public List<EscrowContractDto> EscrowContracts { get; } = new List<EscrowContractDto>();
        public List<InventoryStackDto> TripLoot { get; } = new List<InventoryStackDto>();

        public EquippedSlotKind ActiveWeaponSlot { get; private set; } = EquippedSlotKind.PrimaryWeapon;
        public string SelectedFarmItemId { get; private set; } = "seed_wheat";

        public string LastStatusMessage { get; private set; } = "Ready";

        public event Action ProfileUpdated;
        public event Action<string> StatusChanged;
        public event Action TripLootUpdated;
        public event Action HomesteadUpdated;
        public event Action<bool> BuildModeChanged;
        public event Action<string> ToastRequested;
        public event Action ActiveWeaponChanged;
        public event Action SelectedFarmItemChanged;
        public event Action FarmEndingTriggered;

        public bool IsAuthenticated => !string.IsNullOrEmpty(JwtToken) && Profile != null && Profile.Id != Guid.Empty;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);
            BackendBaseUrl = ResolveDefaultBackendUrl();
        }

        public static string ResolveDefaultBackendUrl()
        {
            var env = Environment.GetEnvironmentVariable("AF_LIVE_BACKEND_URL");
            if (!string.IsNullOrWhiteSpace(env))
            {
                return env.TrimEnd('/');
            }

            return "http://localhost:8080";
        }

        public void SetAuth(AuthResponseDto auth)
        {
            if (auth == null) return;
            JwtToken = auth.Token ?? string.Empty;
            TokenExpiresAtUtc = auth.ExpiresAtUtc;
            SetProfile(auth.Player);
            SetStatus($"Signed in as {Profile.DisplayName}");
        }

        public void ClearAuth()
        {
            JwtToken = string.Empty;
            TokenExpiresAtUtc = DateTime.MinValue;
            Profile = new PlayerProfileDto();
            MyHomestead = null;
            VisitedHomestead = null;
            ActiveLobby = null;
            ActiveTrade = null;
            EscrowContracts.Clear();
            TripLoot.Clear();
            ActiveWeaponSlot = EquippedSlotKind.PrimaryWeapon;
            SelectedFarmItemId = "seed_wheat";
            ProfileUpdated?.Invoke();
            ActiveWeaponChanged?.Invoke();
            SelectedFarmItemChanged?.Invoke();
            TripLootUpdated?.Invoke();
            HomesteadUpdated?.Invoke();
            SetStatus("Signed out");
        }

        public void SetProfile(PlayerProfileDto profile)
        {
            Profile = profile ?? new PlayerProfileDto();
            ProfileUpdated?.Invoke();
        }

        public void SetMyHomestead(HomesteadDto homestead)
        {
            MyHomestead = homestead;
            HomesteadUpdated?.Invoke();
        }

        public void SetVisitedHomestead(HomesteadDto homestead)
        {
            VisitedHomestead = homestead;
            HomesteadUpdated?.Invoke();
        }

        public void NotifyBuildModeChanged(bool active)
        {
            BuildModeChanged?.Invoke(active);
        }

        public void PushToast(string message)
        {
            ToastRequested?.Invoke(message ?? string.Empty);
        }

        public void SetSelectedFarmItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return;
            SelectedFarmItemId = itemId;
            SelectedFarmItemChanged?.Invoke();
        }

        public void TriggerFarmEndingCelebration()
        {
            FarmEndingTriggered?.Invoke();
        }

        public HomesteadDto EnsureOfflineStarterHomestead()
        {
            if (MyHomestead != null)
            {
                return MyHomestead;
            }

            DateTime now = DateTime.UtcNow;
            var ownerId = Profile != null ? Profile.Id : Guid.Empty;
            var ownerName = Profile != null && !string.IsNullOrWhiteSpace(Profile.DisplayName)
                ? Profile.DisplayName
                : "Player";

            var homestead = new HomesteadDto
            {
                OwnerPlayerId = ownerId,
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
                    homestead.Plots.Add(new HomesteadPlotDto { PlotIndex = plotIdx });
                    homestead.Structures.Add(new HomesteadStructureDto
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

            homestead.Structures.Add(new HomesteadStructureDto
            {
                Id = Guid.NewGuid(),
                StructureType = HomesteadStructureType.CookingStation,
                GridX = 12,
                GridY = 8,
                RotationDegrees = 0,
                PlacedAtUtc = now
            });
            homestead.Structures.Add(new HomesteadStructureDto
            {
                Id = Guid.NewGuid(),
                StructureType = HomesteadStructureType.Forge,
                GridX = 12,
                GridY = 10,
                RotationDegrees = 0,
                PlacedAtUtc = now
            });
            homestead.Structures.Add(new HomesteadStructureDto
            {
                Id = Guid.NewGuid(),
                StructureType = HomesteadStructureType.Chest,
                GridX = 11,
                GridY = 7,
                RotationDegrees = 0,
                PlacedAtUtc = now
            });
            homestead.Structures.Add(new HomesteadStructureDto
            {
                Id = Guid.NewGuid(),
                StructureType = HomesteadStructureType.Lantern,
                GridX = 10,
                GridY = 7,
                RotationDegrees = 0,
                PlacedAtUtc = now
            });

            if (Profile == null) Profile = new PlayerProfileDto();
            if (Profile.Professions == null || Profile.Professions.Count == 0)
            {
                Profile.Professions = new List<ProfessionProgressDto>();
                foreach (ProfessionType pt in Enum.GetValues(typeof(ProfessionType)))
                {
                    Profile.Professions.Add(new ProfessionProgressDto { Profession = pt, Level = 1, Xp = 0 });
                }
            }
            if (!IsAuthenticated && Profile.Inventory.Count == 0)
            {
                if (Profile.Gold < 150) Profile.Gold = 150;
                Profile.Inventory.Add(new InventoryStackDto { ItemId = "seed_wheat", Quantity = 6 });
                Profile.Inventory.Add(new InventoryStackDto { ItemId = "seed_herb", Quantity = 3 });
                Profile.Inventory.Add(new InventoryStackDto { ItemId = "seed_fiber", Quantity = 3 });
                Profile.Inventory.Add(new InventoryStackDto { ItemId = "seed_carrot", Quantity = 2 });
                Profile.Inventory.Add(new InventoryStackDto { ItemId = "fert_speed", Quantity = 2 });
                Profile.Inventory.Add(new InventoryStackDto { ItemId = "mat_wood", Quantity = 12 });
                Profile.Inventory.Add(new InventoryStackDto { ItemId = "mat_stone", Quantity = 8 });
            }

            homestead.FarmDay = 1;
            homestead.FarmProgress = new FarmProgressDto
            {
                DailyOrders = FarmMath.GenerateDailyOrders(ownerId, 1)
            };
            if (Profile.UnlockedSkinIds == null || Profile.UnlockedSkinIds.Count == 0)
            {
                Profile.UnlockedSkinIds = new List<string> { "skin_classic_farmer" };
            }
            if (string.IsNullOrEmpty(Profile.EquippedSkinId))
            {
                Profile.EquippedSkinId = "skin_classic_farmer";
            }

            SetMyHomestead(homestead);
            return homestead;
        }

        public int GetInventoryQuantity(string itemId)
        {
            if (Profile?.Inventory == null || string.IsNullOrEmpty(itemId)) return 0;
            for (int i = 0; i < Profile.Inventory.Count; i++)
            {
                if (Profile.Inventory[i].ItemId == itemId) return Profile.Inventory[i].Quantity;
            }
            return 0;
        }

        public int GetProfessionLevel(ProfessionType prof)
        {
            var profs = Profile?.Professions;
            if (profs != null)
            {
                for (int i = 0; i < profs.Count; i++)
                {
                    if (profs[i].Profession == prof) return System.Math.Max(1, profs[i].Level);
                }
            }
            return 1;
        }

        public void AddOfflineProfessionXp(ProfessionType profType, int xpDelta)
        {
            if (xpDelta <= 0) return;
            if (Profile == null) Profile = new PlayerProfileDto();
            if (Profile.Professions == null) Profile.Professions = new List<ProfessionProgressDto>();

            ProfessionProgressDto found = null;
            for (int i = 0; i < Profile.Professions.Count; i++)
            {
                if (Profile.Professions[i].Profession == profType)
                {
                    found = Profile.Professions[i];
                    break;
                }
            }

            if (found == null)
            {
                found = new ProfessionProgressDto { Profession = profType, Level = 1, Xp = 0 };
                Profile.Professions.Add(found);
            }

            found.Xp += xpDelta;
            found.Level = ProfessionMath.GetLevelFromXp(found.Xp);
            found.ProgressToNextLevel = ProfessionMath.GetLevelProgress(found.Xp);
            ProfileUpdated?.Invoke();
        }

        public bool TryConsumeItemOrQualityOffline(string itemId, int quantity)
        {
            if (quantity <= 0 || string.IsNullOrEmpty(itemId)) return false;
            if (GetInventoryQuantity(itemId) >= quantity)
            {
                AddLocalInventory(itemId, -quantity);
                return true;
            }

            if (!GameCatalog.Items.TryGetValue(itemId, out var def) ||
                def.Category != ItemCategory.Crop ||
                def.CropQuality != CropQuality.Normal)
            {
                return false;
            }

            string normalId = itemId;
            string silverId = itemId + "_silver";
            string goldId = itemId + "_gold";
            int total = GetInventoryQuantity(normalId) + GetInventoryQuantity(silverId) + GetInventoryQuantity(goldId);
            if (total < quantity) return false;

            int remaining = quantity;
            foreach (var cid in new[] { normalId, silverId, goldId })
            {
                if (remaining <= 0) break;
                int owned = GetInventoryQuantity(cid);
                if (owned > 0)
                {
                    int take = System.Math.Min(remaining, owned);
                    AddLocalInventory(cid, -take);
                    remaining -= take;
                }
            }
            return remaining == 0;
        }

        public bool PlantOffline(int plotIndex, string seedItemId, out string errorCode)
        {
            errorCode = string.Empty;
            var homestead = EnsureOfflineStarterHomestead();
            if (!GameCatalog.Crops.TryGetValue(seedItemId, out var crop))
            {
                errorCode = "INVALID_SEED";
                return false;
            }

            HomesteadPlotDto plot = null;
            for (int i = 0; i < homestead.Plots.Count; i++)
            {
                if (homestead.Plots[i].PlotIndex == plotIndex) { plot = homestead.Plots[i]; break; }
            }
            if (plot == null) { errorCode = "INVALID_PLOT"; return false; }
            if (!string.IsNullOrEmpty(plot.CropId)) { errorCode = "PLOT_OCCUPIED"; return false; }
            if (GetInventoryQuantity(seedItemId) < 1) { errorCode = "INSUFFICIENT_SEEDS"; return false; }

            AddLocalInventory(seedItemId, -1);
            DateTime now = DateTime.UtcNow;
            bool isNight = AF.Client.Homestead.HomesteadDayNightController.Instance != null && AF.Client.Homestead.HomesteadDayNightController.Instance.IsNight;
            homestead.FarmProgress ??= new FarmProgressDto();
            plot.CropId = crop.CropItemId;
            plot.PlantedAtUtc = now;
            plot.GrowthSeconds = crop.GrowthSeconds;
            plot.IsWatered = false;
            plot.StealCount = 0;
            plot.FertilizerId = null;
            plot.Mutations = FarmMath.RollCropMutations(plot.SoilTier, null, homestead.Weather, isNight, homestead.FarmProgress.FarmRank, () => UnityEngine.Random.value);

            if (IsPlotCoveredBySprinkler(homestead, plotIndex) || homestead.Weather == HomesteadWeather.Rainy)
            {
                plot.GrowthSeconds = System.Math.Max(1, (int)System.Math.Ceiling(plot.GrowthSeconds / 2.0));
                plot.IsWatered = true;
            }

            plot.ReadyAtUtc = now.AddSeconds(plot.GrowthSeconds);
            homestead.UpdatedAtUtc = now;
            SetMyHomestead(homestead);
            return true;
        }

        public bool WaterOffline(int plotIndex)
        {
            var homestead = EnsureOfflineStarterHomestead();
            HomesteadPlotDto plot = null;
            for (int i = 0; i < homestead.Plots.Count; i++)
            {
                if (homestead.Plots[i].PlotIndex == plotIndex) { plot = homestead.Plots[i]; break; }
            }
            if (plot == null || string.IsNullOrEmpty(plot.CropId) || !plot.PlantedAtUtc.HasValue) return false;

            DateTime now = DateTime.UtcNow;
            if (!plot.IsWatered)
            {
                double elapsed = System.Math.Max(0.0, (now - plot.PlantedAtUtc.Value).TotalSeconds);
                double remaining = System.Math.Max(0.0, plot.GrowthSeconds - elapsed);
                plot.GrowthSeconds = remaining > 0
                    ? System.Math.Max(1, (int)System.Math.Ceiling(elapsed + remaining / 2.0))
                    : plot.GrowthSeconds;
                plot.IsWatered = true;
                plot.ReadyAtUtc = plot.PlantedAtUtc.Value.AddSeconds(plot.GrowthSeconds);
                AddOfflineProfessionXp(ProfessionType.Farming, 10);
                homestead.UpdatedAtUtc = now;
                SetMyHomestead(homestead);
            }
            return true;
        }

        public bool FertilizeOffline(int plotIndex, string fertilizerId, out string errorCode)
        {
            errorCode = string.Empty;
            var homestead = EnsureOfflineStarterHomestead();
            if (string.IsNullOrEmpty(fertilizerId) ||
                !GameCatalog.Items.TryGetValue(fertilizerId, out var fertDef) ||
                fertDef.Category != ItemCategory.Fertilizer)
            {
                errorCode = "INVALID_FERTILIZER";
                return false;
            }

            HomesteadPlotDto plot = null;
            for (int i = 0; i < homestead.Plots.Count; i++)
            {
                if (homestead.Plots[i].PlotIndex == plotIndex) { plot = homestead.Plots[i]; break; }
            }
            if (plot == null) { errorCode = "INVALID_PLOT"; return false; }
            if (string.IsNullOrEmpty(plot.CropId) || !plot.PlantedAtUtc.HasValue) { errorCode = "PLOT_EMPTY"; return false; }
            if (!string.IsNullOrEmpty(plot.FertilizerId)) { errorCode = "PLOT_ALREADY_FERTILIZED"; return false; }
            if (GetInventoryQuantity(fertilizerId) < 1) { errorCode = "INSUFFICIENT_MATERIALS"; return false; }

            AddLocalInventory(fertilizerId, -1);
            DateTime now = DateTime.UtcNow;
            plot.FertilizerId = fertilizerId;
            if (fertilizerId == "fert_speed")
            {
                double elapsed = System.Math.Max(0.0, (now - plot.PlantedAtUtc.Value).TotalSeconds);
                double remaining = System.Math.Max(0.0, plot.GrowthSeconds - elapsed);
                if (remaining > 0)
                {
                    plot.GrowthSeconds = System.Math.Max(1, (int)System.Math.Ceiling(elapsed + remaining * 0.65));
                    plot.ReadyAtUtc = plot.PlantedAtUtc.Value.AddSeconds(plot.GrowthSeconds);
                }
            }
            else if (fertilizerId == "fert_quality")
            {
                bool isNight = AF.Client.Homestead.HomesteadDayNightController.Instance != null && AF.Client.Homestead.HomesteadDayNightController.Instance.IsNight;
                homestead.FarmProgress ??= new FarmProgressDto();
                plot.Mutations |= FarmMath.RollCropMutations(plot.SoilTier, fertilizerId, homestead.Weather, isNight, homestead.FarmProgress.FarmRank, () => UnityEngine.Random.value);
            }
            AddOfflineProfessionXp(ProfessionType.Farming, 5);
            homestead.UpdatedAtUtc = now;
            SetMyHomestead(homestead);
            return true;
        }

        public bool HarvestOffline(int plotIndex, out string harvestedItemId, out int quantity, out CropQuality quality)
        {
            return HarvestOffline(plotIndex, out harvestedItemId, out quantity, out quality, out _, out _);
        }

        public bool HarvestOffline(
            int plotIndex,
            out string harvestedItemId,
            out int quantity,
            out CropQuality quality,
            out CropMutationFlags finalMutations,
            out long mutatedSellPrice)
        {
            harvestedItemId = string.Empty;
            quantity = 0;
            quality = CropQuality.Normal;
            finalMutations = CropMutationFlags.None;
            mutatedSellPrice = 0;
            var homestead = EnsureOfflineStarterHomestead();

            HomesteadPlotDto plot = null;
            for (int i = 0; i < homestead.Plots.Count; i++)
            {
                if (homestead.Plots[i].PlotIndex == plotIndex) { plot = homestead.Plots[i]; break; }
            }
            if (plot == null || string.IsNullOrEmpty(plot.CropId) || !plot.ReadyAtUtc.HasValue) return false;
            DateTime now = DateTime.UtcNow;
            if (now < plot.ReadyAtUtc.Value) return false;
            if (!GameCatalog.TryGetCropBySeedOrCropId(plot.CropId, out var crop)) return false;

            homestead.FarmProgress ??= new FarmProgressDto();
            homestead.MutatedCrops ??= new List<MutatedCropInstanceDto>();
            bool isNight = AF.Client.Homestead.HomesteadDayNightController.Instance != null && AF.Client.Homestead.HomesteadDayNightController.Instance.IsNight;
            int farmingLv = GetProfessionLevel(ProfessionType.Farming);
            quality = FarmMath.ComputeQualityTier(farmingLv, plot.FertilizerId, UnityEngine.Random.value);
            quantity = crop.HarvestYield + FarmMath.GetSoilYieldBonus(plot.SoilTier);
            harvestedItemId = FarmMath.GetCropItemIdForQuality(crop.CropItemId, quality);
            finalMutations = plot.Mutations | FarmMath.RollCropMutations(plot.SoilTier, plot.FertilizerId, homestead.Weather, isNight, homestead.FarmProgress.FarmRank, () => UnityEngine.Random.value);

            if (finalMutations != CropMutationFlags.None)
            {
                long unitPrice = FarmMath.ComputeMutatedUnitPrice(harvestedItemId, finalMutations);
                mutatedSellPrice = unitPrice * quantity;
                homestead.MutatedCrops.Add(new MutatedCropInstanceDto
                {
                    Id = Guid.NewGuid(),
                    BaseCropItemId = crop.CropItemId,
                    Quality = quality,
                    Mutations = finalMutations,
                    Quantity = quantity,
                    UnitSellPrice = unitPrice,
                    TotalSellPrice = mutatedSellPrice,
                    HarvestedAtUtc = now
                });

                homestead.FarmProgress.Almanac ??= new List<CropAlmanacEntryDto>();
                CropAlmanacEntryDto entry = null;
                for (int i = 0; i < homestead.FarmProgress.Almanac.Count; i++)
                {
                    if (homestead.FarmProgress.Almanac[i].BaseCropItemId == crop.CropItemId)
                    {
                        entry = homestead.FarmProgress.Almanac[i];
                        break;
                    }
                }
                if (entry == null)
                {
                    homestead.FarmProgress.Almanac.Add(new CropAlmanacEntryDto
                    {
                        BaseCropItemId = crop.CropItemId,
                        DiscoveredMutations = finalMutations
                    });
                }
                else
                {
                    entry.DiscoveredMutations |= finalMutations;
                }
                homestead.FarmProgress.TotalMutationsDiscoveredCount = FarmMath.CountTotalDiscoveredMutations(homestead.FarmProgress.Almanac);
            }
            else
            {
                AddLocalInventory(harvestedItemId, quantity);
            }

            if (crop.BonusSeedChance > 0)
            {
                AddLocalInventory(crop.SeedItemId, crop.BonusSeedChance);
            }
            AddOfflineProfessionXp(ProfessionType.Farming, 20);

            homestead.FarmProgress.TotalCropsHarvested++;
            homestead.FarmProgress.HarvestedBaseCropIds ??= new List<string>();
            if (!homestead.FarmProgress.HarvestedBaseCropIds.Contains(crop.CropItemId))
            {
                homestead.FarmProgress.HarvestedBaseCropIds.Add(crop.CropItemId);
            }
            if (quality == CropQuality.Gold)
            {
                homestead.FarmProgress.GoldenCropsHarvested++;
            }

            plot.CropId = null;
            plot.PlantedAtUtc = null;
            plot.GrowthSeconds = 0;
            plot.IsWatered = false;
            plot.StealCount = 0;
            plot.FertilizerId = null;
            plot.Mutations = CropMutationFlags.None;
            plot.ReadyAtUtc = null;
            homestead.LastHarvestedItemId = harvestedItemId;
            homestead.LastHarvestedQuantity = quantity;
            homestead.LastHarvestedQuality = quality;
            homestead.LastHarvestedMutations = finalMutations;
            homestead.LastHarvestedMutatedSellPrice = mutatedSellPrice;
            homestead.UpdatedAtUtc = now;

            ReevaluateOfflineMilestones(triggerEndingEvent: true);
            SetMyHomestead(homestead);
            return true;
        }

        public bool SellItemOffline(string itemId, int quantity, bool immediate, out long goldEarned)
        {
            goldEarned = 0;
            var homestead = EnsureOfflineStarterHomestead();
            if (quantity <= 0 || !GameCatalog.Items.TryGetValue(itemId, out var def) || def.SellPrice <= 0) return false;
            if (GetInventoryQuantity(itemId) < quantity) return false;

            AddLocalInventory(itemId, -quantity);
            goldEarned = FarmMath.ComputeSellValue(itemId, quantity);
            homestead.FarmProgress ??= new FarmProgressDto();
            homestead.PendingShipment ??= new List<PendingShipmentItemDto>();

            if (immediate)
            {
                Profile.Gold += goldEarned;
                homestead.FarmProgress.TotalFarmGoldEarned += goldEarned;
                ProfileUpdated?.Invoke();
            }
            else
            {
                PendingShipmentItemDto existing = null;
                for (int i = 0; i < homestead.PendingShipment.Count; i++)
                {
                    if (homestead.PendingShipment[i].ItemId == itemId) { existing = homestead.PendingShipment[i]; break; }
                }
                if (existing != null)
                {
                    existing.Quantity += quantity;
                    existing.TotalGold += goldEarned;
                }
                else
                {
                    homestead.PendingShipment.Add(new PendingShipmentItemDto { ItemId = itemId, Quantity = quantity, TotalGold = goldEarned });
                }
            }

            SetMyHomestead(homestead);
            return true;
        }

        public bool BuyShopItemOffline(string itemId, int quantity, out long goldCost, out string errorCode)
        {
            goldCost = 0;
            errorCode = string.Empty;
            var homestead = EnsureOfflineStarterHomestead();
            if (quantity <= 0 || !GameCatalog.Items.TryGetValue(itemId, out var def) || def.BuyPrice <= 0)
            {
                errorCode = "ITEM_NOT_BUYABLE";
                return false;
            }
            int curRank = homestead.FarmProgress != null ? System.Math.Max(1, homestead.FarmProgress.FarmRank) : 1;
            if (def.Category == ItemCategory.Seed && def.RequiredFarmRank > curRank)
            {
                errorCode = "FARM_RANK_REQUIRED";
                return false;
            }
            goldCost = (long)def.BuyPrice * quantity;
            if (Profile.Gold < goldCost)
            {
                errorCode = "INSUFFICIENT_GOLD";
                return false;
            }

            Profile.Gold -= goldCost;
            AddLocalInventory(itemId, quantity);
            homestead.UpdatedAtUtc = DateTime.UtcNow;
            ProfileUpdated?.Invoke();
            SetMyHomestead(homestead);
            return true;
        }

        public bool CompleteOrderOffline(string orderId, out int goldReward, out int xpReward, out string errorCode)
        {
            goldReward = 0;
            xpReward = 0;
            errorCode = string.Empty;
            var homestead = EnsureOfflineStarterHomestead();
            homestead.FarmProgress ??= new FarmProgressDto();
            homestead.FarmProgress.DailyOrders ??= FarmMath.GenerateDailyOrders(homestead.OwnerPlayerId, homestead.FarmDay);
            homestead.FarmProgress.CompletedOrderIdsToday ??= new List<string>();

            VillageOrderDto order = null;
            for (int i = 0; i < homestead.FarmProgress.DailyOrders.Count; i++)
            {
                if (homestead.FarmProgress.DailyOrders[i].OrderId == orderId) { order = homestead.FarmProgress.DailyOrders[i]; break; }
            }
            if (order == null) { errorCode = "ORDER_NOT_FOUND"; return false; }
            if (order.IsCompleted || homestead.FarmProgress.CompletedOrderIdsToday.Contains(orderId))
            {
                errorCode = "ORDER_ALREADY_COMPLETED";
                return false;
            }

            for (int i = 0; i < order.Requirements.Count; i++)
            {
                var r = order.Requirements[i];
                int available = GetInventoryQuantity(r.ItemId);
                if (GameCatalog.Items.TryGetValue(r.ItemId, out var d) && d.Category == ItemCategory.Crop && d.CropQuality == CropQuality.Normal)
                {
                    available += GetInventoryQuantity(r.ItemId + "_silver") + GetInventoryQuantity(r.ItemId + "_gold");
                }
                if (available < r.Quantity)
                {
                    errorCode = "INSUFFICIENT_ITEMS";
                    return false;
                }
            }

            for (int i = 0; i < order.Requirements.Count; i++)
            {
                TryConsumeItemOrQualityOffline(order.Requirements[i].ItemId, order.Requirements[i].Quantity);
            }

            goldReward = order.GoldReward;
            xpReward = order.XpReward;
            Profile.Gold += goldReward;
            AddOfflineProfessionXp(ProfessionType.Farming, xpReward);

            homestead.FarmProgress.CompletedOrdersCount += 1;
            homestead.FarmProgress.CompletedOrderIdsToday.Add(order.OrderId);
            order.IsCompleted = true;
            homestead.FarmProgress.TotalFarmGoldEarned += goldReward;

            ReevaluateOfflineMilestones(triggerEndingEvent: true);
            ProfileUpdated?.Invoke();
            SetMyHomestead(homestead);
            return true;
        }

        public SleepDayResponseDto SleepDayOffline()
        {
            var homestead = EnsureOfflineStarterHomestead();
            DateTime now = DateTime.UtcNow;
            homestead.FarmDay = System.Math.Max(1, homestead.FarmDay) + 1;
            homestead.Weather = UnityEngine.Random.value < 0.38f ? HomesteadWeather.Rainy : HomesteadWeather.Sunny;

            long shipmentGold = 0;
            if (homestead.PendingShipment != null)
            {
                for (int i = 0; i < homestead.PendingShipment.Count; i++)
                {
                    shipmentGold += homestead.PendingShipment[i].TotalGold;
                }
                homestead.PendingShipment.Clear();
            }
            Profile.Gold += shipmentGold;

            int ripened = 0;
            int rainWatered = 0;
            for (int i = 0; i < homestead.Plots.Count; i++)
            {
                var p = homestead.Plots[i];
                if (!string.IsNullOrEmpty(p.CropId) && p.PlantedAtUtc.HasValue)
                {
                    bool wasReady = p.ReadyAtUtc.HasValue && now >= p.ReadyAtUtc.Value;
                    p.PlantedAtUtc = p.PlantedAtUtc.Value.AddSeconds(-FarmMath.OvernightGrowthBonusSeconds);
                    p.ReadyAtUtc = p.PlantedAtUtc.Value.AddSeconds(p.GrowthSeconds);
                    if (!wasReady && now >= p.ReadyAtUtc.Value) ripened++;
                    if (homestead.Weather == HomesteadWeather.Rainy)
                    {
                        if (!p.IsWatered)
                        {
                            double elapsed = System.Math.Max(0.0, (now - p.PlantedAtUtc.Value).TotalSeconds);
                            double remaining = System.Math.Max(0.0, p.GrowthSeconds - elapsed);
                            p.GrowthSeconds = remaining > 0 ? System.Math.Max(1, (int)System.Math.Ceiling(elapsed + remaining / 2.0)) : p.GrowthSeconds;
                            p.IsWatered = true;
                            p.ReadyAtUtc = p.PlantedAtUtc.Value.AddSeconds(p.GrowthSeconds);
                            rainWatered++;
                        }
                        if (UnityEngine.Random.value < 0.28f)
                        {
                            p.Mutations |= CropMutationFlags.Crystal;
                        }
                    }
                }
            }

            int autoWatered = rainWatered + WaterPlotsUnderSprinklersOffline(homestead, now);

            homestead.FarmProgress ??= new FarmProgressDto();
            homestead.FarmProgress.TotalFarmGoldEarned += shipmentGold;
            homestead.FarmProgress.CompletedOrderIdsToday.Clear();
            homestead.FarmProgress.DailyOrders = FarmMath.GenerateDailyOrders(homestead.OwnerPlayerId, homestead.FarmDay);
            homestead.UpdatedAtUtc = now;

            var fp = EnsureOfflineFishingProgress();
            var aq = FishingMath.ComputeAquariumPassiveBuffs(fp.CaughtFish);
            if (aq.DailyGold > 0)
            {
                fp.AquariumPendingGold += aq.DailyGold;
            }

            ReevaluateOfflineMilestones(triggerEndingEvent: false);
            ProfileUpdated?.Invoke();
            SetMyHomestead(homestead);

            return new SleepDayResponseDto
            {
                NewFarmDay = homestead.FarmDay,
                ShipmentGoldEarned = shipmentGold,
                CropsRipenedCount = ripened,
                PlotsAutoWateredCount = autoWatered,
                Homestead = homestead,
                Profile = Profile
            };
        }

        public bool UpgradePlotSoilOffline(int plotIndex, out SoilTier newTier, out string errorCode)
        {
            newTier = SoilTier.Normal;
            errorCode = string.Empty;
            var homestead = EnsureOfflineStarterHomestead();
            HomesteadPlotDto plot = null;
            for (int i = 0; i < homestead.Plots.Count; i++)
            {
                if (homestead.Plots[i].PlotIndex == plotIndex) { plot = homestead.Plots[i]; break; }
            }
            if (plot == null) { errorCode = "INVALID_PLOT"; return false; }
            if (plot.SoilTier >= SoilTier.CrystalGold) { errorCode = "SOIL_MAX_TIER"; return false; }

            var target = plot.SoilTier + 1;
            var cost = FarmMath.GetSoilUpgradeCost(target);
            homestead.FarmProgress ??= new FarmProgressDto();
            if (System.Math.Max(1, homestead.FarmProgress.FarmRank) < cost.RequiredRank)
            {
                errorCode = "FARM_RANK_REQUIRED";
                return false;
            }
            if (Profile.Gold < cost.GoldCost) { errorCode = "INSUFFICIENT_GOLD"; return false; }
            if (GetInventoryQuantity(cost.Mat1Id) < cost.Mat1Qty || GetInventoryQuantity(cost.Mat2Id) < cost.Mat2Qty)
            {
                errorCode = "INSUFFICIENT_MATERIALS";
                return false;
            }

            Profile.Gold -= cost.GoldCost;
            AddLocalInventory(cost.Mat1Id, -cost.Mat1Qty);
            AddLocalInventory(cost.Mat2Id, -cost.Mat2Qty);
            plot.SoilTier = target;
            newTier = target;
            homestead.UpdatedAtUtc = DateTime.UtcNow;
            ProfileUpdated?.Invoke();
            SetMyHomestead(homestead);
            return true;
        }

        public bool UpgradeToolOffline(FarmToolTier targetTier, out string errorCode)
        {
            errorCode = string.Empty;
            var homestead = EnsureOfflineStarterHomestead();
            homestead.FarmProgress ??= new FarmProgressDto();
            if (targetTier <= FarmToolTier.BasicSingle || homestead.FarmProgress.ToolTier >= targetTier)
            {
                errorCode = "TOOL_MAX_TIER";
                return false;
            }
            var cost = FarmMath.GetToolUpgradeCost(targetTier);
            if (System.Math.Max(1, homestead.FarmProgress.FarmRank) < cost.RequiredRank)
            {
                errorCode = "FARM_RANK_REQUIRED";
                return false;
            }
            if (Profile.Gold < cost.GoldCost) { errorCode = "INSUFFICIENT_GOLD"; return false; }
            if (GetInventoryQuantity(cost.Mat1Id) < cost.Mat1Qty || GetInventoryQuantity(cost.Mat2Id) < cost.Mat2Qty)
            {
                errorCode = "INSUFFICIENT_MATERIALS";
                return false;
            }

            Profile.Gold -= cost.GoldCost;
            AddLocalInventory(cost.Mat1Id, -cost.Mat1Qty);
            AddLocalInventory(cost.Mat2Id, -cost.Mat2Qty);
            homestead.FarmProgress.ToolTier = targetTier;
            homestead.UpdatedAtUtc = DateTime.UtcNow;
            ProfileUpdated?.Invoke();
            SetMyHomestead(homestead);
            return true;
        }

        public bool TryRankUpOffline(out int newRank, out string errorCode)
        {
            newRank = 1;
            errorCode = string.Empty;
            var homestead = EnsureOfflineStarterHomestead();
            ReevaluateOfflineMilestones(triggerEndingEvent: false);
            int farmingLv = GetProfessionLevel(ProfessionType.Farming);
            if (!FarmMath.CanRankUp(homestead.FarmProgress, farmingLv, out int nextRank))
            {
                errorCode = "RANK_CONDITIONS_NOT_MET";
                return false;
            }
            homestead.FarmProgress.FarmRank = nextRank;
            newRank = nextRank;
            homestead.UpdatedAtUtc = DateTime.UtcNow;
            ProfileUpdated?.Invoke();
            SetMyHomestead(homestead);
            return true;
        }

        public bool ClaimAlmanacPouchOffline(string baseCropItemId, out string errorCode)
        {
            errorCode = string.Empty;
            string normalized = FarmMath.GetBaseCropItemId(baseCropItemId);
            var homestead = EnsureOfflineStarterHomestead();
            homestead.FarmProgress ??= new FarmProgressDto();
            homestead.FarmProgress.Almanac ??= new List<CropAlmanacEntryDto>();
            CropAlmanacEntryDto entry = null;
            for (int i = 0; i < homestead.FarmProgress.Almanac.Count; i++)
            {
                if (homestead.FarmProgress.Almanac[i].BaseCropItemId == normalized) { entry = homestead.FarmProgress.Almanac[i]; break; }
            }
            if (entry == null || !FarmMath.HasAllBaseMutations(entry.DiscoveredMutations))
            {
                errorCode = "ALMANAC_INCOMPLETE";
                return false;
            }
            if (entry.PouchRewardClaimed)
            {
                errorCode = "POUCH_ALREADY_CLAIMED";
                return false;
            }
            entry.PouchRewardClaimed = true;
            AddLocalInventory("item_mystery_seed_pouch", 1);
            SetMyHomestead(homestead);
            return true;
        }

        public bool OpenMysteryPouchOffline(out string grantedSeedId, out string errorCode)
        {
            grantedSeedId = string.Empty;
            errorCode = string.Empty;
            if (GetInventoryQuantity("item_mystery_seed_pouch") < 1)
            {
                errorCode = "NO_MYSTERY_POUCH";
                return false;
            }
            AddLocalInventory("item_mystery_seed_pouch", -1);
            grantedSeedId = FarmMath.LegendarySeedIds[UnityEngine.Random.Range(0, FarmMath.LegendarySeedIds.Length)];
            AddLocalInventory(grantedSeedId, 1);
            return true;
        }

        public bool SellMutatedCropOffline(Guid mutatedCropId, out long goldEarned, out string itemNameId)
        {
            goldEarned = 0;
            itemNameId = string.Empty;
            var homestead = EnsureOfflineStarterHomestead();
            if (homestead.MutatedCrops == null) return false;
            for (int i = 0; i < homestead.MutatedCrops.Count; i++)
            {
                var m = homestead.MutatedCrops[i];
                if (m.Id == mutatedCropId)
                {
                    goldEarned = m.TotalSellPrice;
                    itemNameId = m.BaseCropItemId;
                    homestead.MutatedCrops.RemoveAt(i);
                    Profile.Gold += goldEarned;
                    homestead.FarmProgress ??= new FarmProgressDto();
                    homestead.FarmProgress.TotalFarmGoldEarned += goldEarned;
                    ProfileUpdated?.Invoke();
                    SetMyHomestead(homestead);
                    return true;
                }
            }
            return false;
        }

        public void WaterAllPlantedOfflineInRain(HomesteadDto homestead)
        {
            if (homestead?.Plots == null || homestead.Weather != HomesteadWeather.Rainy) return;
            DateTime now = DateTime.UtcNow;
            bool changed = false;
            for (int i = 0; i < homestead.Plots.Count; i++)
            {
                var p = homestead.Plots[i];
                if (!string.IsNullOrEmpty(p.CropId) && p.PlantedAtUtc.HasValue && !p.IsWatered)
                {
                    double elapsed = System.Math.Max(0.0, (now - p.PlantedAtUtc.Value).TotalSeconds);
                    double remaining = System.Math.Max(0.0, p.GrowthSeconds - elapsed);
                    p.GrowthSeconds = remaining > 0 ? System.Math.Max(1, (int)System.Math.Ceiling(elapsed + remaining / 2.0)) : p.GrowthSeconds;
                    p.IsWatered = true;
                    p.ReadyAtUtc = p.PlantedAtUtc.Value.AddSeconds(p.GrowthSeconds);
                    changed = true;
                }
            }
            if (changed) SetMyHomestead(homestead);
        }

        public void SetWeatherOffline(HomesteadWeather weather)
        {
            var homestead = EnsureOfflineStarterHomestead();
            homestead.Weather = weather;
            if (weather == HomesteadWeather.Rainy) WaterAllPlantedOfflineInRain(homestead);
            SetMyHomestead(homestead);
        }

        public int WaterPlotsUnderSprinklersOffline(HomesteadDto homestead, DateTime now)
        {
            if (homestead?.Structures == null || homestead.Plots == null) return 0;
            int count = 0;
            for (int i = 0; i < homestead.Plots.Count; i++)
            {
                var plot = homestead.Plots[i];
                if (string.IsNullOrEmpty(plot.CropId) || !plot.PlantedAtUtc.HasValue || plot.IsWatered) continue;
                if (!IsPlotCoveredBySprinkler(homestead, plot.PlotIndex)) continue;

                double elapsed = System.Math.Max(0.0, (now - plot.PlantedAtUtc.Value).TotalSeconds);
                double remaining = System.Math.Max(0.0, plot.GrowthSeconds - elapsed);
                plot.GrowthSeconds = remaining > 0
                    ? System.Math.Max(1, (int)System.Math.Ceiling(elapsed + remaining / 2.0))
                    : plot.GrowthSeconds;
                plot.IsWatered = true;
                plot.ReadyAtUtc = plot.PlantedAtUtc.Value.AddSeconds(plot.GrowthSeconds);
                count++;
            }
            return count;
        }

        public static bool IsPlotCoveredBySprinkler(HomesteadDto homestead, int plotIndex)
        {
            if (homestead?.Structures == null) return false;
            HomesteadStructureDto plotStruct = null;
            for (int i = 0; i < homestead.Structures.Count; i++)
            {
                var s = homestead.Structures[i];
                if (s != null && s.StructureType == HomesteadStructureType.FarmPlot && s.LinkedPlotIndex == plotIndex)
                {
                    plotStruct = s;
                    break;
                }
            }
            if (plotStruct == null) return false;

            for (int i = 0; i < homestead.Structures.Count; i++)
            {
                var s = homestead.Structures[i];
                if (s != null && s.StructureType == HomesteadStructureType.Sprinkler &&
                    FarmMath.IsWithinSprinklerRange(s.GridX, s.GridY, plotStruct.GridX, plotStruct.GridY))
                {
                    return true;
                }
            }
            return false;
        }

        public bool UnlockSkinOffline(string skinId, out string errorCode)
        {
            errorCode = string.Empty;
            if (string.IsNullOrEmpty(skinId) || !GameCatalog.Skins.TryGetValue(skinId, out var skin))
            {
                errorCode = "SKIN_NOT_FOUND";
                return false;
            }
            Profile.UnlockedSkinIds ??= new List<string> { "skin_classic_farmer" };
            if (Profile.UnlockedSkinIds.Contains(skinId))
            {
                errorCode = "SKIN_ALREADY_UNLOCKED";
                return false;
            }
            if (skin.RequiresFarmEnding && (MyHomestead?.FarmProgress == null || !MyHomestead.FarmProgress.FarmEndingCompleted))
            {
                errorCode = "SKIN_REQUIRES_ENDING";
                return false;
            }
            if (skin.BuyPrice > 0 && Profile.Gold < skin.BuyPrice)
            {
                errorCode = "INSUFFICIENT_GOLD";
                return false;
            }
            Profile.Gold -= skin.BuyPrice;
            Profile.UnlockedSkinIds.Add(skinId);
            Profile.EquippedSkinId = skinId;
            ProfileUpdated?.Invoke();
            return true;
        }

        public bool EquipSkinOffline(string skinId, out string errorCode)
        {
            errorCode = string.Empty;
            if (string.IsNullOrEmpty(skinId) || !GameCatalog.Skins.ContainsKey(skinId))
            {
                errorCode = "SKIN_NOT_FOUND";
                return false;
            }
            Profile.UnlockedSkinIds ??= new List<string> { "skin_classic_farmer" };
            if (!Profile.UnlockedSkinIds.Contains(skinId))
            {
                errorCode = "SKIN_LOCKED";
                return false;
            }
            Profile.EquippedSkinId = skinId;
            ProfileUpdated?.Invoke();
            return true;
        }

        public void ReevaluateOfflineMilestones(bool triggerEndingEvent)
        {
            if (MyHomestead == null) return;
            MyHomestead.FarmProgress ??= new FarmProgressDto();
            bool wasCompleted = MyHomestead.FarmProgress.FarmEndingCompleted;

            int farmingLv = GetProfessionLevel(ProfessionType.Farming);
            int totalLife = 0;
            if (Profile?.Professions != null)
            {
                for (int i = 0; i < Profile.Professions.Count; i++)
                {
                    if (Profile.Professions[i].Profession != ProfessionType.Warrior)
                    {
                        totalLife += Profile.Professions[i].Level;
                    }
                }
            }
            bool hasMonument = false;
            if (MyHomestead.Structures != null)
            {
                for (int i = 0; i < MyHomestead.Structures.Count; i++)
                {
                    if (MyHomestead.Structures[i].StructureType == HomesteadStructureType.GloryMonument)
                    {
                        hasMonument = true;
                        break;
                    }
                }
            }

            FarmMath.EvaluateMilestones(MyHomestead.FarmProgress, farmingLv, totalLife, hasMonument, DateTime.UtcNow);
            if (MyHomestead.FarmProgress.FarmEndingCompleted)
            {
                Profile.UnlockedSkinIds ??= new List<string> { "skin_classic_farmer" };
                if (!Profile.UnlockedSkinIds.Contains("skin_master_homesteader"))
                {
                    Profile.UnlockedSkinIds.Add("skin_master_homesteader");
                }
                if (triggerEndingEvent && !wasCompleted)
                {
                    FarmEndingTriggered?.Invoke();
                }
            }
        }

        public bool ApplyDevTestKitLocalOrCacheFarm(DevTestKitType kit)
        {
            // Keep Sync parity after Online DevTestKit too when needed
            ApplyOfflineDevTestKit(kit);
            return true;
        }

        public void UpdateBuffAndInventory(CookResponseDto cookResponse)
        {
            if (cookResponse == null) return;
            if (Profile == null) Profile = new PlayerProfileDto();
            Profile.ActiveBuff = cookResponse.ActiveBuff;
            Profile.Professions = cookResponse.Professions ?? Profile.Professions;
            Profile.Inventory = cookResponse.Inventory ?? Profile.Inventory;
            ProfileUpdated?.Invoke();
        }

        public void SetStatus(string message)
        {
            LastStatusMessage = message ?? string.Empty;
            StatusChanged?.Invoke(LastStatusMessage);
        }

        public void AddTripLoot(string itemId, int quantity)
        {
            if (string.IsNullOrEmpty(itemId) || quantity <= 0) return;

            for (int i = 0; i < TripLoot.Count; i++)
            {
                if (TripLoot[i].ItemId == itemId)
                {
                    TripLoot[i].Quantity += quantity;
                    TripLootUpdated?.Invoke();
                    return;
                }
            }

            TripLoot.Add(new InventoryStackDto { ItemId = itemId, Quantity = quantity });
            TripLootUpdated?.Invoke();
        }

        public void RestoreTripLoot(IEnumerable<InventoryStackDto> stacks)
        {
            if (stacks == null) return;
            foreach (var stack in stacks)
            {
                if (stack != null && stack.Quantity > 0)
                {
                    AddTripLoot(stack.ItemId, stack.Quantity);
                }
            }
        }

        public void ClearTripLoot()
        {
            TripLoot.Clear();
            TripLootUpdated?.Invoke();
        }

        public void AddLocalInventory(string itemId, int quantity)
        {
            if (string.IsNullOrEmpty(itemId) || quantity == 0) return;
            if (Profile == null) Profile = new PlayerProfileDto();

            for (int i = 0; i < Profile.Inventory.Count; i++)
            {
                if (Profile.Inventory[i].ItemId == itemId)
                {
                    Profile.Inventory[i].Quantity = System.Math.Max(0, Profile.Inventory[i].Quantity + quantity);
                    if (Profile.Inventory[i].Quantity == 0)
                    {
                        Profile.Inventory.RemoveAt(i);
                    }
                    ProfileUpdated?.Invoke();
                    return;
                }
            }

            if (quantity > 0)
            {
                Profile.Inventory.Add(new InventoryStackDto { ItemId = itemId, Quantity = quantity });
                ProfileUpdated?.Invoke();
            }
        }

        public static EquippedSlotKind ResolveEffectiveSlot(EquipmentInstanceDto gear)
        {
            if (gear == null || !gear.IsEquipped)
            {
                return EquippedSlotKind.None;
            }

            if (gear.EquippedSlot != EquippedSlotKind.None)
            {
                return gear.EquippedSlot;
            }

            if (GameCatalog.Items.TryGetValue(gear.ItemId, out var def))
            {
                if (def.Slot == EquipmentSlot.Armor) return EquippedSlotKind.Armor;
                if (def.Slot == EquipmentSlot.Weapon) return EquippedSlotKind.PrimaryWeapon;
            }

            return EquippedSlotKind.None;
        }

        public EquipmentInstanceDto GetEquippedInSlot(EquippedSlotKind slot)
        {
            if (Profile == null || Profile.Equipment == null || slot == EquippedSlotKind.None)
            {
                return null;
            }

            for (int i = 0; i < Profile.Equipment.Count; i++)
            {
                var gear = Profile.Equipment[i];
                if (ResolveEffectiveSlot(gear) == slot)
                {
                    return gear;
                }
            }

            return null;
        }

        public EquipmentInstanceDto GetActiveWeapon()
        {
            var active = GetEquippedInSlot(ActiveWeaponSlot);
            if (active != null)
            {
                return active;
            }

            var otherSlot = ActiveWeaponSlot == EquippedSlotKind.PrimaryWeapon
                ? EquippedSlotKind.SecondaryWeapon
                : EquippedSlotKind.PrimaryWeapon;
            return GetEquippedInSlot(otherSlot);
        }

        public EquipmentInstanceDto GetOffhandWeapon()
        {
            var otherSlot = ActiveWeaponSlot == EquippedSlotKind.PrimaryWeapon
                ? EquippedSlotKind.SecondaryWeapon
                : EquippedSlotKind.PrimaryWeapon;
            return GetEquippedInSlot(otherSlot);
        }

        public WeaponArchetype GetActiveWeaponArchetype()
        {
            var active = GetActiveWeapon();
            if (active != null && GameCatalog.Items.TryGetValue(active.ItemId, out var def))
            {
                return def.WeaponArchetype;
            }

            return WeaponArchetype.LightSword;
        }

        public EquippedSlotKind SwapActiveWeaponSlot()
        {
            ActiveWeaponSlot = ActiveWeaponSlot == EquippedSlotKind.PrimaryWeapon
                ? EquippedSlotKind.SecondaryWeapon
                : EquippedSlotKind.PrimaryWeapon;
            ActiveWeaponChanged?.Invoke();
            ProfileUpdated?.Invoke();
            return ActiveWeaponSlot;
        }

        public (float MaxHp, float MaxStamina, int AttackBonus, int DefenseBonus, float AttackDamageMultiplier, float StaminaRegenMultiplier) GetEffectiveCombatStats()
        {
            float maxHp = CombatMath.MaxHp;
            float maxStamina = CombatMath.MaxStamina;
            int atk = 0;
            int def = 0;
            float atkMult = 1.0f;
            float stamRegenMult = 1.0f;

            if (Profile != null)
            {
                if (Profile.Equipment != null)
                {
                    var activeWeapon = GetEquippedInSlot(ActiveWeaponSlot);
                    if (activeWeapon == null)
                    {
                        var fallbackSlot = ActiveWeaponSlot == EquippedSlotKind.PrimaryWeapon
                            ? EquippedSlotKind.SecondaryWeapon
                            : EquippedSlotKind.PrimaryWeapon;
                        var otherWeapon = GetEquippedInSlot(fallbackSlot);
                        if (otherWeapon != null && GetEquippedInSlot(ActiveWeaponSlot) == null)
                        {
                            // Fallback only if primary/secondary isn't explicitly populated
                            activeWeapon = otherWeapon;
                        }
                    }

                    if (activeWeapon != null)
                    {
                        var effW = CombatMath.GetEffectiveEquipmentStats(activeWeapon);
                        atk += effW.AttackBonus;
                    }

                    var armor = GetEquippedInSlot(EquippedSlotKind.Armor);
                    if (armor != null)
                    {
                        var effA = CombatMath.GetEffectiveEquipmentStats(armor);
                        def += effA.DefenseBonus;
                    }
                }

                var buff = Profile.ActiveBuff;
                if (buff != null && !string.IsNullOrEmpty(buff.SourceItemId) && buff.ExpiresAtUtc > DateTime.UtcNow)
                {
                    maxHp += buff.MaxHpBonus;
                    maxStamina += buff.MaxStaminaBonus;
                    atkMult = buff.AttackDamageMultiplier > 0f ? buff.AttackDamageMultiplier : 1.0f;
                    stamRegenMult = buff.StaminaRegenMultiplier > 0f ? buff.StaminaRegenMultiplier : 1.0f;
                }

                var fp = Profile.FishingProgress;
                if (fp != null && fp.CaughtFish != null)
                {
                    var aq = FishingMath.ComputeAquariumPassiveBuffs(fp.CaughtFish);
                    maxHp += aq.MaxHpBonus;
                    stamRegenMult += aq.StaminaRegenBonus;
                }
            }

            return (maxHp, maxStamina, atk, def, atkMult, stamRegenMult);
        }

        public (float ParryWindowBonusSeconds, float ChargedDamageMultiplier) GetEffectiveFishingCombatBonuses()
        {
            var buff = Profile != null ? Profile.ActiveBuff : null;
            if (buff != null && !string.IsNullOrEmpty(buff.SourceItemId) && buff.ExpiresAtUtc > DateTime.UtcNow)
            {
                float parry = System.Math.Max(0f, buff.ParryWindowBonusSeconds);
                float charged = buff.ChargedDamageMultiplier > 0f ? buff.ChargedDamageMultiplier : 1.0f;
                return (parry, charged);
            }
            return (0f, 1.0f);
        }

        public static ProfessionType GetProfessionForItem(string itemId)
        {
            if (GameCatalog.Items.TryGetValue(itemId, out var def))
            {
                switch (def.Category)
                {
                    case ItemCategory.Fish:
                        return ProfessionType.Fishing;
                    case ItemCategory.Ore:
                        return ProfessionType.Mining;
                    case ItemCategory.Seed:
                    case ItemCategory.Crop:
                        return ProfessionType.Farming;
                    case ItemCategory.BossDrop:
                        return ProfessionType.Warrior;
                }
            }

            return ProfessionType.Warrior;
        }

        public bool EquipOffline(Guid equipmentInstanceId, EquippedSlotKind targetSlot)
        {
            if (Profile == null || Profile.Equipment == null) return false;
            EquipmentInstanceDto target = null;
            for (int i = 0; i < Profile.Equipment.Count; i++)
            {
                if (Profile.Equipment[i] != null && Profile.Equipment[i].Id == equipmentInstanceId)
                {
                    target = Profile.Equipment[i];
                    break;
                }
            }
            if (target == null || !GameCatalog.Items.TryGetValue(target.ItemId, out var def)) return false;

            if (def.Slot == EquipmentSlot.Armor) targetSlot = EquippedSlotKind.Armor;
            else if (def.Slot == EquipmentSlot.Weapon && targetSlot != EquippedSlotKind.PrimaryWeapon && targetSlot != EquippedSlotKind.SecondaryWeapon)
                targetSlot = EquippedSlotKind.PrimaryWeapon;

            for (int i = 0; i < Profile.Equipment.Count; i++)
            {
                var eq = Profile.Equipment[i];
                if (eq == null) continue;
                if (eq.Id == target.Id)
                {
                    eq.IsEquipped = true;
                    eq.EquippedSlot = targetSlot;
                }
                else if (ResolveEffectiveSlot(eq) == targetSlot)
                {
                    eq.IsEquipped = false;
                    eq.EquippedSlot = EquippedSlotKind.None;
                }
            }

            ProfileUpdated?.Invoke();
            ActiveWeaponChanged?.Invoke();
            return true;
        }

        public void ApplyOfflineDevTestKit(DevTestKitType kit)
        {
            if (Profile == null) Profile = new PlayerProfileDto();
            if (string.IsNullOrWhiteSpace(Profile.DisplayName)) Profile.DisplayName = "DevTester";
            if (Profile.Equipment == null) Profile.Equipment = new List<EquipmentInstanceDto>();
            if (Profile.Professions == null) Profile.Professions = new List<ProfessionProgressDto>();

            DateTime now = DateTime.UtcNow;
            bool isCombatKit = kit == DevTestKitType.ResetLevelOne
                || kit == DevTestKitType.AllWeapons
                || kit == DevTestKitType.EndgameMasterwork;
            if (isCombatKit)
            {
                for (int i = 0; i < Profile.Equipment.Count; i++)
                {
                    var eq = Profile.Equipment[i];
                    if (eq == null) continue;
                    eq.IsEquipped = false;
                    eq.EquippedSlot = EquippedSlotKind.None;
                }
            }

            if (kit == DevTestKitType.ResetLevelOne)
            {
                Profile.ActiveBuff = null;
            }
            else if (kit == DevTestKitType.AllWeapons)
            {
                Profile.Gold = System.Math.Max(Profile.Gold, 5000);
                GrantOrUpdateOfflineEquipment("equip_iron_blade", 4, EquippedSlotKind.PrimaryWeapon, now);
                GrantOrUpdateOfflineEquipment("equip_arcane_staff", 4, EquippedSlotKind.SecondaryWeapon, now);
                GrantOrUpdateOfflineEquipment("equip_sentinel_greatsword", 4, EquippedSlotKind.None, now);
                GrantOrUpdateOfflineEquipment("equip_hunter_bow", 4, EquippedSlotKind.None, now);
                GrantOrUpdateOfflineEquipment("equip_guardian_mail", 4, EquippedSlotKind.Armor, now);
            }
            else if (kit == DevTestKitType.EndgameMasterwork)
            {
                Profile.Gold = System.Math.Max(Profile.Gold, 50000);
                int lv15Xp = ProfessionMath.GetXpRequiredForLevel(15);
                foreach (ProfessionType profType in Enum.GetValues(typeof(ProfessionType)))
                {
                    ProfessionProgressDto found = null;
                    for (int i = 0; i < Profile.Professions.Count; i++)
                    {
                        if (Profile.Professions[i].Profession == profType) { found = Profile.Professions[i]; break; }
                    }
                    if (found == null)
                    {
                        Profile.Professions.Add(new ProfessionProgressDto { Profession = profType, Level = 15, Xp = lv15Xp, ProgressToNextLevel = 0f });
                    }
                    else if (found.Level < 15)
                    {
                        found.Level = 15;
                        found.Xp = System.Math.Max(found.Xp, lv15Xp);
                    }
                }

                GrantOrUpdateOfflineEquipment("equip_sentinel_greatsword", 15, EquippedSlotKind.PrimaryWeapon, now);
                GrantOrUpdateOfflineEquipment("equip_arcane_staff", 15, EquippedSlotKind.SecondaryWeapon, now);
                GrantOrUpdateOfflineEquipment("equip_golden_blade", 15, EquippedSlotKind.None, now);
                GrantOrUpdateOfflineEquipment("equip_hunter_bow", 15, EquippedSlotKind.None, now);
                GrantOrUpdateOfflineEquipment("equip_mythril_aegis", 15, EquippedSlotKind.Armor, now);

                if (GameCatalog.Items.TryGetValue("food_golden_feast", out var feast))
                {
                    Profile.ActiveBuff = new ActiveBuffDto
                    {
                        SourceItemId = feast.Id,
                        MaxHpBonus = feast.BuffMaxHpBonus,
                        MaxStaminaBonus = feast.BuffMaxStaminaBonus,
                        AttackDamageMultiplier = feast.BuffAttackDamageMultiplier,
                        StaminaRegenMultiplier = feast.BuffStaminaRegenMultiplier,
                        ExpiresAtUtc = now.AddMinutes(30)
                    };
                }
            }
            else if (kit == DevTestKitType.FarmStarterRich)
            {
                var homestead = EnsureOfflineStarterHomestead();
                Profile.Gold = System.Math.Max(Profile.Gold, 5000);
                for (int i = 0; i < FarmMath.AllSeedIds.Length; i++)
                {
                    EnsureMinimumOfflineInventory(FarmMath.AllSeedIds[i], 5);
                }
                EnsureMinimumOfflineInventory("fert_speed", 5);
                EnsureMinimumOfflineInventory("fert_quality", 5);
                EnsureMinimumOfflineInventory("mat_wood", 30);
                EnsureMinimumOfflineInventory("mat_stone", 30);
                EnsureMinimumOfflineInventory("ore_iron", 10);
                EnsureMinimumOfflineInventory("ore_gold", 5);
                homestead.FarmProgress ??= new FarmProgressDto();
                homestead.FarmProgress.FarmRank = System.Math.Max(homestead.FarmProgress.FarmRank, 2);
                SetMyHomestead(homestead);
            }
            else if (kit == DevTestKitType.FarmForceMutations)
            {
                var homestead = EnsureOfflineStarterHomestead();
                for (int i = 0; i < homestead.Plots.Count; i++)
                {
                    var plot = homestead.Plots[i];
                    if (!string.IsNullOrEmpty(plot.CropId))
                    {
                        plot.Mutations = FarmMath.AllBaseMutationMask;
                        plot.PlantedAtUtc = now.AddMinutes(-15);
                        plot.ReadyAtUtc = now.AddSeconds(-1);
                    }
                }
                SetMyHomestead(homestead);
            }
            else if (kit == DevTestKitType.FarmGrantMysteryPouch)
            {
                var homestead = EnsureOfflineStarterHomestead();
                Profile.Gold = System.Math.Max(Profile.Gold, 6000);
                EnsureMinimumOfflineProfessionLevel(ProfessionType.Farming, 6);
                EnsureMinimumOfflineInventory("item_mystery_seed_pouch", 3);
                EnsureMinimumOfflineInventory("mat_wood", 30);
                EnsureMinimumOfflineInventory("mat_stone", 30);
                EnsureMinimumOfflineInventory("ore_iron", 15);
                EnsureMinimumOfflineInventory("ore_gold", 10);
                homestead.FarmProgress ??= new FarmProgressDto();
                homestead.FarmProgress.FarmRank = 5;
                homestead.FarmProgress.ToolTier = FarmToolTier.MasterArea3x3;
                SetMyHomestead(homestead);
            }
            else if (kit == DevTestKitType.FarmRipenAllCrops)
            {
                var homestead = EnsureOfflineStarterHomestead();
                for (int i = 0; i < homestead.Plots.Count; i++)
                {
                    var plot = homestead.Plots[i];
                    if (!string.IsNullOrEmpty(plot.CropId))
                    {
                        plot.PlantedAtUtc = now.AddMinutes(-15);
                        plot.ReadyAtUtc = now.AddSeconds(-1);
                    }
                }
                SetMyHomestead(homestead);
            }
            else if (kit == DevTestKitType.FarmUnlockMilestones)
            {
                var homestead = EnsureOfflineStarterHomestead();
                Profile.Gold = System.Math.Max(Profile.Gold, 3000);
                EnsureMinimumOfflineProfessionLevel(ProfessionType.Farming, 4);
                EnsureMinimumOfflineInventory("mat_wood", 20);
                EnsureMinimumOfflineInventory("mat_stone", 20);
                EnsureMinimumOfflineInventory("ore_gold", 6);
                EnsureMinimumOfflineInventory("crop_sunflower", 6);

                homestead.FarmProgress ??= new FarmProgressDto();
                homestead.FarmProgress.FarmRank = System.Math.Max(homestead.FarmProgress.FarmRank, 4);
                homestead.FarmProgress.CompletedOrdersCount = System.Math.Max(homestead.FarmProgress.CompletedOrdersCount, FarmMath.RequiredOrdersForEnding);
                homestead.FarmProgress.GoldenCropsHarvested = System.Math.Max(homestead.FarmProgress.GoldenCropsHarvested, 1);
                homestead.FarmProgress.HarvestedBaseCropIds ??= new List<string>();
                for (int i = 0; i < FarmMath.AllBaseCropIds.Length; i++)
                {
                    if (!homestead.FarmProgress.HarvestedBaseCropIds.Contains(FarmMath.AllBaseCropIds[i]))
                    {
                        homestead.FarmProgress.HarvestedBaseCropIds.Add(FarmMath.AllBaseCropIds[i]);
                    }
                }
                ReevaluateOfflineMilestones(triggerEndingEvent: true);
                SetMyHomestead(homestead);
            }
            else if (kit == DevTestKitType.FishingStarterKit)
            {
                Profile.Gold = System.Math.Max(Profile.Gold, 3000);
                EnsureMinimumOfflineInventory("bait_wheat_bran", 10);
                EnsureMinimumOfflineInventory("bait_herb_worm", 10);
                EnsureMinimumOfflineInventory("bait_crystal_dust", 10);
                EnsureMinimumOfflineInventory("bait_seagod_aura", 10);
                EnsureMinimumOfflineInventory("mat_wood", 15);
                EnsureMinimumOfflineInventory("ore_iron", 10);
                EnsureMinimumOfflineInventory("ore_gold", 10);
                EnsureMinimumOfflineInventory("ore_mythril", 8);
                EnsureMinimumOfflineInventory("crop_herb", 5);
                EnsureMinimumOfflineInventory("crop_sunflower", 5);
                EnsureMinimumOfflineInventory("crop_crystal_lotus", 4);
                EnsureMinimumOfflineInventory("fish_abyssal", 3);
                EnsureMinimumOfflineInventory("fish_golden_koi", 3);
            }
            else if (kit == DevTestKitType.FishingUnlockAllMax)
            {
                Profile.Gold = System.Math.Max(Profile.Gold, 8000);
                EnsureMinimumOfflineProfessionLevel(ProfessionType.Fishing, 8);
                EnsureMinimumOfflineInventory("bait_seagod_aura", 15);
                var fp = EnsureOfflineFishingProgress();
                fp.FishingRank = FishingMath.MaxFishingRank;
                foreach (FishingRodTier t in Enum.GetValues(typeof(FishingRodTier)))
                {
                    if (!fp.OwnedRodTiers.Contains(t)) fp.OwnedRodTiers.Add(t);
                }
                fp.EquippedRodTier = FishingRodTier.SeaGodLegendary;
                fp.EquippedBaitId = "bait_seagod_aura";
                fp.TotalFishCaught = System.Math.Max(fp.TotalFishCaught, 50);
                fp.RecordCatchCount = System.Math.Max(fp.RecordCatchCount, 10);
                GrantOfflineTrophyFish(fp, "fish_crystal_arowana", FishMutationFlags.Crystal | FishMutationFlags.Golden, now);
                GrantOfflineTrophyFish(fp, "fish_leviathan_king", FishMutationFlags.Moonlit | FishMutationFlags.Giant, now);
            }

            if (isCombatKit)
            {
                ActiveWeaponSlot = EquippedSlotKind.PrimaryWeapon;
                ActiveWeaponChanged?.Invoke();
            }
            ProfileUpdated?.Invoke();
        }

        private void EnsureMinimumOfflineProfessionLevel(ProfessionType profession, int minLevel)
        {
            int targetXp = ProfessionMath.GetXpRequiredForLevel(minLevel);
            ProfessionProgressDto found = null;
            for (int i = 0; i < Profile.Professions.Count; i++)
            {
                if (Profile.Professions[i].Profession == profession) { found = Profile.Professions[i]; break; }
            }
            if (found == null)
            {
                Profile.Professions.Add(new ProfessionProgressDto { Profession = profession, Level = minLevel, Xp = targetXp });
            }
            else if (found.Level < minLevel)
            {
                found.Level = minLevel;
                found.Xp = System.Math.Max(found.Xp, targetXp);
            }
        }

        private void EnsureMinimumOfflineInventory(string itemId, int minQty)
        {
            int cur = GetInventoryQuantity(itemId);
            if (cur < minQty)
            {
                AddLocalInventory(itemId, minQty - cur);
            }
        }

        private void GrantOrUpdateOfflineEquipment(string itemId, int blacksmithLevel, EquippedSlotKind slot, DateTime now)
        {
            if (!GameCatalog.Items.TryGetValue(itemId, out var def)) return;
            var stats = CraftingMath.ComputeCraftedStats(def, blacksmithLevel);

            EquipmentInstanceDto existing = null;
            for (int i = 0; i < Profile.Equipment.Count; i++)
            {
                var eq = Profile.Equipment[i];
                if (eq != null && eq.ItemId == itemId && eq.QualityTier == stats.Tier)
                {
                    existing = eq;
                    break;
                }
            }

            if (existing == null)
            {
                existing = new EquipmentInstanceDto
                {
                    Id = Guid.NewGuid(),
                    ItemId = itemId,
                    QualityTier = stats.Tier,
                    AttackBonus = stats.AttackBonus,
                    DefenseBonus = stats.DefenseBonus,
                    Durability = stats.MaxDurability,
                    MaxDurability = stats.MaxDurability,
                    IsEquipped = slot != EquippedSlotKind.None,
                    EquippedSlot = slot,
                    CrafterPlayerId = Profile.Id,
                    CrafterName = "Admin",
                    CraftedAtUtc = now
                };
                Profile.Equipment.Add(existing);
            }
            else
            {
                existing.Durability = existing.MaxDurability;
                existing.IsEquipped = slot != EquippedSlotKind.None;
                existing.EquippedSlot = slot;
            }
        }

        // ====== Milestone 7: Fishing 2.0 Offline Parity ======

        public FishingProgressDto EnsureOfflineFishingProgress()
        {
            if (Profile == null) Profile = new PlayerProfileDto();
            Profile.FishingProgress = FishingMath.EnsureNormalizedProgress(Profile.FishingProgress);
            return Profile.FishingProgress;
        }

        private static void GrantOfflineTrophyFish(FishingProgressDto fp, string speciesId, FishMutationFlags mutations, DateTime now)
        {
            if (!GameCatalog.FishSpecies.TryGetValue(speciesId, out var spec)) return;
            float len = (float)System.Math.Round(spec.MaxLengthCm * ((mutations & FishMutationFlags.Giant) != 0 ? 1.4f : 0.95f), 1);
            float wt = (float)System.Math.Round(spec.BaseWeightKg * 1.8f, 2);
            long price = FishingMath.ComputeFishSellPrice(spec, len, mutations, isRecord: true);

            FishAlmanacEntryDto entry = null;
            for (int i = 0; i < fp.Almanac.Count; i++)
            {
                if (fp.Almanac[i].SpeciesId == speciesId) { entry = fp.Almanac[i]; break; }
            }
            if (entry == null)
            {
                entry = new FishAlmanacEntryDto { SpeciesId = speciesId };
                fp.Almanac.Add(entry);
            }
            entry.CaughtCount = System.Math.Max(entry.CaughtCount, 1);
            entry.BestLengthCm = System.Math.Max(entry.BestLengthCm, len);
            entry.BestWeightKg = System.Math.Max(entry.BestWeightKg, wt);
            entry.DiscoveredMutations |= mutations;

            bool exists = false;
            for (int i = 0; i < fp.CaughtFish.Count; i++)
            {
                if (fp.CaughtFish[i].SpeciesId == speciesId && fp.CaughtFish[i].Mutations == mutations)
                {
                    exists = true;
                    break;
                }
            }
            if (!exists)
            {
                int aqCount = 0;
                for (int i = 0; i < fp.CaughtFish.Count; i++)
                {
                    if (fp.CaughtFish[i].IsInAquarium) aqCount++;
                }
                fp.CaughtFish.Add(new CaughtFishInstanceDto
                {
                    Id = Guid.NewGuid(),
                    SpeciesId = speciesId,
                    LengthCm = len,
                    WeightKg = wt,
                    Mutations = mutations,
                    IsRecordSize = true,
                    IsInAquarium = aqCount < FishingMath.MaxAquariumSlots,
                    SellPrice = price,
                    CaughtAtUtc = now
                });
            }
        }

        public FishingCatchV2ResponseDto CatchFishV2Offline(FishingCatchV2Request req)
        {
            if (req == null) req = new FishingCatchV2Request();
            var fp = EnsureOfflineFishingProgress();
            var now = DateTime.UtcNow;

            string activeBaitId = fp.EquippedBaitId;
            if (!string.IsNullOrEmpty(activeBaitId))
            {
                if (!TryConsumeItemOrQualityOffline(activeBaitId, 1))
                {
                    activeBaitId = string.Empty;
                    fp.EquippedBaitId = string.Empty;
                }
                else if (GetInventoryQuantity(activeBaitId) <= 0)
                {
                    fp.EquippedBaitId = string.Empty;
                }
            }

            double Rng() => UnityEngine.Random.value;
            int streak = System.Math.Max(0, System.Math.Min(10, req.CatchStreak));
            var spec = FishingMath.RollFishSpecies(fp.EquippedRodTier, activeBaitId, req.CastZone, req.Weather, req.IsNight, fp.FishingRank, Rng);
            var mutations = FishingMath.RollFishMutations(fp.EquippedRodTier, activeBaitId, req.CastZone, req.Weather, req.IsNight, req.ReelQuality, Rng, streak);
            var (lengthCm, weightKg) = FishingMath.RollFishMeasurements(spec, activeBaitId, req.CastPower, mutations, Rng);

            FishAlmanacEntryDto entry = null;
            for (int i = 0; i < fp.Almanac.Count; i++)
            {
                if (fp.Almanac[i].SpeciesId == spec.ItemId) { entry = fp.Almanac[i]; break; }
            }
            bool isNewSpecies = entry == null || entry.CaughtCount == 0;
            bool isNewRecord = entry == null || lengthCm > entry.BestLengthCm;

            if (entry == null)
            {
                entry = new FishAlmanacEntryDto { SpeciesId = spec.ItemId };
                fp.Almanac.Add(entry);
            }
            entry.CaughtCount++;
            if (lengthCm > entry.BestLengthCm) entry.BestLengthCm = lengthCm;
            if (weightKg > entry.BestWeightKg) entry.BestWeightKg = weightKg;
            entry.DiscoveredMutations |= mutations;

            fp.TotalFishCaught++;
            if (isNewRecord) fp.RecordCatchCount++;

            long sellPrice = FishingMath.ComputeFishSellPrice(spec, lengthCm, mutations, isNewRecord);
            CaughtFishInstanceDto trophy = null;
            if (mutations != FishMutationFlags.None)
            {
                trophy = new CaughtFishInstanceDto
                {
                    Id = Guid.NewGuid(),
                    SpeciesId = spec.ItemId,
                    LengthCm = lengthCm,
                    WeightKg = weightKg,
                    Mutations = mutations,
                    IsRecordSize = isNewRecord,
                    IsInAquarium = false,
                    SellPrice = sellPrice,
                    CaughtAtUtc = now
                };
                fp.CaughtFish.Add(trophy);
            }
            else
            {
                AddLocalInventory(spec.ItemId, 1);
            }

            long recordBonusGold = isNewRecord ? System.Math.Max(25L, spec.BaseSellPrice / 2) : 0L;
            Profile.Gold += recordBonusGold;
            fp.TotalFishingGoldEarned += recordBonusGold;

            string treasureItemId = string.Empty;
            int treasureQty = 0;
            long treasureGold = 0L;
            if (req.TreasureClaimed)
            {
                fp.TotalTreasuresOpened++;
                double tRoll = Rng();
                treasureGold = 90 + UnityEngine.Random.Range(40, 180);
                Profile.Gold += treasureGold;
                fp.TotalFishingGoldEarned += treasureGold;
                if (tRoll < 0.25) { treasureItemId = "item_mystery_seed_pouch"; treasureQty = 1; }
                else if (tRoll < 0.52) { treasureItemId = "bait_seagod_aura"; treasureQty = 2; }
                else if (tRoll < 0.78) { treasureItemId = "ore_gold"; treasureQty = 2; }
                else { treasureItemId = "ore_mythril"; treasureQty = 1; }
                AddLocalInventory(treasureItemId, treasureQty);
            }

            int xp = FishingMath.ComputeFishingV2Xp(spec, mutations, req.BiteReflexAccuracy, req.ReelQuality, isNewRecord, streak);
            AddOfflineProfessionXp(ProfessionType.Fishing, xp);
            ProfileUpdated?.Invoke();

            return new FishingCatchV2ResponseDto
            {
                SpeciesId = spec.ItemId,
                Rarity = spec.Rarity,
                LengthCm = lengthCm,
                WeightKg = weightKg,
                Mutations = mutations,
                IsNewSpecies = isNewSpecies,
                IsNewRecord = isNewRecord,
                RecordBonusGold = recordBonusGold,
                XpGained = xp,
                TrophyFish = trophy,
                TreasureRewardItemId = treasureItemId,
                TreasureRewardQuantity = treasureQty,
                TreasureRewardGold = treasureGold,
                MessageKey = isNewRecord ? "status.FISHING_V2_RECORD" : "status.FISHING_V2_CAUGHT",
                Profile = Profile
            };
        }

        public bool CraftFishingRodOffline(FishingRodTier tier, out string errorCode)
        {
            errorCode = string.Empty;
            if (!GameCatalog.FishingRods.TryGetValue(tier, out var rod)) { errorCode = "INVALID_REQUEST"; return false; }
            var fp = EnsureOfflineFishingProgress();
            if (fp.OwnedRodTiers.Contains(tier)) { errorCode = "ROD_ALREADY_OWNED"; return false; }
            if (fp.FishingRank < rod.RequiredFishingRank) { errorCode = "FISHING_RANK_REQUIRED"; return false; }
            if (Profile.Gold < rod.GoldCost) { errorCode = "INSUFFICIENT_GOLD"; return false; }
            for (int i = 0; i < rod.Ingredients.Count; i++)
            {
                if (GetInventoryQuantity(rod.Ingredients[i].ItemId) < rod.Ingredients[i].Quantity)
                {
                    errorCode = "INSUFFICIENT_MATERIALS";
                    return false;
                }
            }
            for (int i = 0; i < rod.Ingredients.Count; i++)
            {
                TryConsumeItemOrQualityOffline(rod.Ingredients[i].ItemId, rod.Ingredients[i].Quantity);
            }
            Profile.Gold -= rod.GoldCost;
            fp.OwnedRodTiers.Add(tier);
            fp.EquippedRodTier = tier;
            ProfileUpdated?.Invoke();
            return true;
        }

        public bool EquipFishingRodOffline(FishingRodTier tier, out string errorCode)
        {
            errorCode = string.Empty;
            var fp = EnsureOfflineFishingProgress();
            if (!fp.OwnedRodTiers.Contains(tier)) { errorCode = "ROD_NOT_OWNED"; return false; }
            fp.EquippedRodTier = tier;
            ProfileUpdated?.Invoke();
            return true;
        }

        public bool EquipBaitOffline(string baitId, out string errorCode)
        {
            errorCode = string.Empty;
            baitId = baitId ?? string.Empty;
            if (!string.IsNullOrEmpty(baitId) && !GameCatalog.FishingBaits.ContainsKey(baitId)) { errorCode = "INVALID_BAIT"; return false; }
            if (!string.IsNullOrEmpty(baitId) && GetInventoryQuantity(baitId) <= 0) { errorCode = "INSUFFICIENT_ITEMS"; return false; }
            var fp = EnsureOfflineFishingProgress();
            fp.EquippedBaitId = baitId;
            ProfileUpdated?.Invoke();
            return true;
        }

        public bool RankUpFishingOffline(out int newRank, out string errorCode)
        {
            errorCode = string.Empty;
            var fp = EnsureOfflineFishingProgress();
            newRank = fp.FishingRank;
            int fishLv = GetProfessionLevel(ProfessionType.Fishing);
            int discovered = 0;
            for (int i = 0; i < fp.Almanac.Count; i++)
            {
                if (fp.Almanac[i].CaughtCount > 0) discovered++;
            }
            int mutAndRec = FishingMath.CountDiscoveredFishMutations(fp.Almanac) + fp.RecordCatchCount;
            if (!FishingMath.CanFishingRankUp(fp.FishingRank, fishLv, fp.TotalFishCaught, discovered, mutAndRec, Profile.Gold))
            {
                errorCode = "RANK_CONDITIONS_NOT_MET";
                return false;
            }
            var req = FishingMath.GetFishingRankRequirements(fp.FishingRank + 1);
            Profile.Gold -= req.GoldCost;
            fp.FishingRank++;
            newRank = fp.FishingRank;
            ProfileUpdated?.Invoke();
            return true;
        }

        public bool ClaimFishingAlmanacMilestoneOffline(int milestoneIndex, out int goldReward, out string errorCode)
        {
            goldReward = 0;
            errorCode = string.Empty;
            var milestones = FishingMath.GetAlmanacMilestones();
            if (milestoneIndex < 0 || milestoneIndex >= milestones.Length) { errorCode = "INVALID_REQUEST"; return false; }
            var m = milestones[milestoneIndex];
            var fp = EnsureOfflineFishingProgress();
            if (fp.ClaimedAlmanacMilestones.Contains(milestoneIndex)) { errorCode = "ALMANAC_MILESTONE_CLAIMED"; return false; }
            int discovered = 0;
            for (int i = 0; i < fp.Almanac.Count; i++)
            {
                if (fp.Almanac[i].CaughtCount > 0) discovered++;
            }
            if (discovered < m.RequiredSpecies) { errorCode = "ALMANAC_MILESTONE_LOCKED"; return false; }

            Profile.Gold += m.GoldReward;
            goldReward = m.GoldReward;
            if (!string.IsNullOrEmpty(m.BonusItemId) && m.BonusQty > 0)
            {
                AddLocalInventory(m.BonusItemId, m.BonusQty);
            }
            fp.ClaimedAlmanacMilestones.Add(milestoneIndex);
            if (m.UnlocksRod.HasValue && !fp.OwnedRodTiers.Contains(m.UnlocksRod.Value))
            {
                fp.OwnedRodTiers.Add(m.UnlocksRod.Value);
            }
            ProfileUpdated?.Invoke();
            return true;
        }

        public bool ToggleAquariumFishOffline(Guid? caughtFishId, string inventorySpeciesId, out string errorCode)
        {
            errorCode = string.Empty;
            var fp = EnsureOfflineFishingProgress();
            int inAq = 0;
            for (int i = 0; i < fp.CaughtFish.Count; i++)
            {
                if (fp.CaughtFish[i].IsInAquarium) inAq++;
            }

            if (caughtFishId.HasValue)
            {
                CaughtFishInstanceDto fish = null;
                for (int i = 0; i < fp.CaughtFish.Count; i++)
                {
                    if (fp.CaughtFish[i].Id == caughtFishId.Value) { fish = fp.CaughtFish[i]; break; }
                }
                if (fish == null) { errorCode = "FISH_NOT_FOUND"; return false; }
                if (!fish.IsInAquarium && inAq >= FishingMath.MaxAquariumSlots) { errorCode = "AQUARIUM_FULL"; return false; }
                fish.IsInAquarium = !fish.IsInAquarium;
            }
            else
            {
                if (string.IsNullOrEmpty(inventorySpeciesId) || !GameCatalog.FishSpecies.TryGetValue(inventorySpeciesId, out var spec))
                {
                    errorCode = "INVALID_ITEM";
                    return false;
                }
                if (inAq >= FishingMath.MaxAquariumSlots) { errorCode = "AQUARIUM_FULL"; return false; }
                if (!TryConsumeItemOrQualityOffline(spec.ItemId, 1)) { errorCode = "INSUFFICIENT_ITEMS"; return false; }
                fp.CaughtFish.Add(new CaughtFishInstanceDto
                {
                    Id = Guid.NewGuid(),
                    SpeciesId = spec.ItemId,
                    LengthCm = (float)System.Math.Round((spec.MinLengthCm + spec.MaxLengthCm) * 0.6f, 1),
                    WeightKg = spec.BaseWeightKg,
                    Mutations = FishMutationFlags.None,
                    IsRecordSize = false,
                    IsInAquarium = true,
                    SellPrice = spec.BaseSellPrice,
                    CaughtAtUtc = DateTime.UtcNow
                });
            }

            ProfileUpdated?.Invoke();
            return true;
        }

        public bool CollectAquariumRewardOffline(out long payout, out string errorCode)
        {
            errorCode = string.Empty;
            var fp = EnsureOfflineFishingProgress();
            payout = fp.AquariumPendingGold;
            if (payout <= 0) { errorCode = "NO_AQUARIUM_REWARD"; return false; }
            Profile.Gold += payout;
            fp.TotalFishingGoldEarned += payout;
            fp.AquariumPendingGold = 0;
            ProfileUpdated?.Invoke();
            return true;
        }

        public bool SellCaughtFishOffline(Guid caughtFishId, out string speciesId, out long payout, out string errorCode)
        {
            speciesId = string.Empty;
            payout = 0;
            errorCode = string.Empty;
            var fp = EnsureOfflineFishingProgress();
            CaughtFishInstanceDto fish = null;
            int idx = -1;
            for (int i = 0; i < fp.CaughtFish.Count; i++)
            {
                if (fp.CaughtFish[i].Id == caughtFishId) { fish = fp.CaughtFish[i]; idx = i; break; }
            }
            if (fish == null) { errorCode = "FISH_NOT_FOUND"; return false; }

            speciesId = fish.SpeciesId;
            payout = System.Math.Max(1L, fish.SellPrice);
            fp.CaughtFish.RemoveAt(idx);
            Profile.Gold += payout;
            fp.TotalFishingGoldEarned += payout;
            ProfileUpdated?.Invoke();
            return true;
        }
    }
}

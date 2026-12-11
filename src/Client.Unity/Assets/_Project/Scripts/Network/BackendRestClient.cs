using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

namespace AF.Client.Network
{
    public class BackendApiResult<T>
    {
        public bool Success { get; set; }
        public long StatusCode { get; set; }
        public T Data { get; set; }
        public ApiErrorDto Error { get; set; }
        public string RawBody { get; set; } = string.Empty;
    }

    public class BackendRestClient
    {
        public static GameLanguage DefaultLanguage { get; set; } = GameLanguage.Vietnamese;

        public string BaseUrl { get; set; }
        public string AuthToken { get; set; } = string.Empty;

        public BackendRestClient(string baseUrl = "http://localhost:8080")
        {
            BaseUrl = string.IsNullOrWhiteSpace(baseUrl) ? "http://localhost:8080" : baseUrl.TrimEnd('/');
        }

        public void SetAuthToken(string token)
        {
            AuthToken = token ?? string.Empty;
        }

        // Health
        public async Task<bool> CheckHealthAsync(CancellationToken ct = default)
        {
            var res = await SendRawAsync("GET", "/health", null, includeAuth: false, ct);
            return res.StatusCode >= 200 && res.StatusCode < 300;
        }

        // Auth
        public Task<BackendApiResult<AuthResponseDto>> RegisterAsync(string username, string password, string displayName, CancellationToken ct = default) =>
            SendAsync<AuthRegisterRequest, AuthResponseDto>(
                "POST",
                "/api/auth/register",
                new AuthRegisterRequest { Username = username, Password = password, DisplayName = displayName },
                includeAuth: false,
                ct);

        public Task<BackendApiResult<AuthResponseDto>> LoginAsync(string username, string password, CancellationToken ct = default) =>
            SendAsync<AuthLoginRequest, AuthResponseDto>(
                "POST",
                "/api/auth/login",
                new AuthLoginRequest { Username = username, Password = password },
                includeAuth: false,
                ct);

        // Player
        public Task<BackendApiResult<PlayerProfileDto>> GetMyProfileAsync(CancellationToken ct = default) =>
            SendAsync<object, PlayerProfileDto>("GET", "/api/players/me", null, includeAuth: true, ct);

        public Task<BackendApiResult<PlayerProfileDto>> GatherAsync(string itemId, int quantity, ProfessionType profession, CancellationToken ct = default) =>
            SendAsync<GatherRequest, PlayerProfileDto>(
                "POST",
                "/api/players/me/gather",
                new GatherRequest { ItemId = itemId, Quantity = quantity, Profession = profession },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<CookResponseDto>> CookAsync(string recipeId, CancellationToken ct = default) =>
            SendAsync<CookRequest, CookResponseDto>(
                "POST",
                "/api/players/me/cook",
                new CookRequest { RecipeId = recipeId },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<ForgeResponseDto>> ForgeAsync(string recipeId, CancellationToken ct = default) =>
            SendAsync<ForgeRequest, ForgeResponseDto>(
                "POST",
                "/api/players/me/forge",
                new ForgeRequest { RecipeId = recipeId },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<FishCatchResponseDto>> FishAsync(float timingAccuracy, CancellationToken ct = default) =>
            SendAsync<FishCatchRequest, FishCatchResponseDto>(
                "POST",
                "/api/players/me/fish",
                new FishCatchRequest { TimingAccuracy = timingAccuracy },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<PlayerProfileDto>> EquipAsync(Guid equipmentInstanceId, EquippedSlotKind? targetSlot = null, CancellationToken ct = default) =>
            SendAsync<object, PlayerProfileDto>(
                "POST",
                $"/api/players/me/equipment/{equipmentInstanceId}/equip",
                targetSlot.HasValue ? new EquipRequest { TargetSlot = targetSlot.Value } : null,
                includeAuth: true,
                ct);

        public Task<BackendApiResult<DeathPenaltyResponseDto>> ApplyDeathPenaltyAsync(int droppedItemStacksCount, CancellationToken ct = default) =>
            SendAsync<DeathPenaltyRequest, DeathPenaltyResponseDto>(
                "POST",
                "/api/players/me/death-penalty",
                new DeathPenaltyRequest { DroppedItemStacksCount = droppedItemStacksCount },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<PlayerProfileDto>> GrantDevTestKitAsync(DevTestKitType kit, CancellationToken ct = default) =>
            SendAsync<DevTestKitRequest, PlayerProfileDto>(
                "POST",
                "/api/players/me/dev/grant-kit",
                new DevTestKitRequest { Kit = kit },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<List<OnlinePlayerDto>>> GetOnlinePlayersAsync(CancellationToken ct = default) =>
            SendAsync<object, List<OnlinePlayerDto>>("GET", "/api/players/online", null, includeAuth: true, ct);

        // Lobby
        public Task<BackendApiResult<LobbyDto>> CreateLobbyAsync(CreateLobbyRequest request, CancellationToken ct = default) =>
            SendAsync<CreateLobbyRequest, LobbyDto>("POST", "/api/lobbies", request, includeAuth: true, ct);

        public Task<BackendApiResult<List<LobbyDto>>> ListLobbiesAsync(CancellationToken ct = default) =>
            SendAsync<object, List<LobbyDto>>("GET", "/api/lobbies", null, includeAuth: true, ct);

        public Task<BackendApiResult<LobbyDto>> JoinLobbyAsync(Guid lobbyId, CancellationToken ct = default) =>
            SendAsync<object, LobbyDto>("POST", $"/api/lobbies/{lobbyId}/join", null, includeAuth: true, ct);

        public Task<BackendApiResult<LobbyDto>> LeaveLobbyAsync(Guid lobbyId, CancellationToken ct = default) =>
            SendAsync<object, LobbyDto>("POST", $"/api/lobbies/{lobbyId}/leave", null, includeAuth: true, ct);

        // Homestead
        public Task<BackendApiResult<HomesteadDto>> GetMyHomesteadAsync(CancellationToken ct = default) =>
            SendAsync<object, HomesteadDto>("GET", "/api/homestead/me", null, includeAuth: true, ct);

        public Task<BackendApiResult<HomesteadDto>> UpdateHomesteadSettingsAsync(HomesteadSettingsRequest req, CancellationToken ct = default) =>
            SendAsync<HomesteadSettingsRequest, HomesteadDto>("PUT", "/api/homestead/me/settings", req, includeAuth: true, ct);

        public Task<BackendApiResult<HomesteadDto>> PlaceStructureAsync(PlaceStructureRequest req, CancellationToken ct = default) =>
            SendAsync<PlaceStructureRequest, HomesteadDto>("POST", "/api/homestead/me/structures/place", req, includeAuth: true, ct);

        public Task<BackendApiResult<HomesteadDto>> MoveStructureAsync(Guid structureId, MoveStructureRequest req, CancellationToken ct = default) =>
            SendAsync<MoveStructureRequest, HomesteadDto>("PUT", $"/api/homestead/me/structures/{structureId}/move", req, includeAuth: true, ct);

        public Task<BackendApiResult<HomesteadDto>> DemolishStructureAsync(Guid structureId, CancellationToken ct = default) =>
            SendAsync<object, HomesteadDto>("DELETE", $"/api/homestead/me/structures/{structureId}", null, includeAuth: true, ct);

        public Task<BackendApiResult<HomesteadDto>> PlantCropAsync(int plotIndex, string seedItemId, CancellationToken ct = default) =>
            SendAsync<PlantCropRequest, HomesteadDto>(
                "POST",
                "/api/homestead/me/plant",
                new PlantCropRequest { PlotIndex = plotIndex, SeedItemId = seedItemId },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<HomesteadDto>> WaterPlotAsync(int plotIndex, CancellationToken ct = default) =>
            SendAsync<PlotActionRequest, HomesteadDto>(
                "POST",
                "/api/homestead/me/water",
                new PlotActionRequest { PlotIndex = plotIndex },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<HomesteadDto>> HarvestPlotAsync(int plotIndex, CancellationToken ct = default) =>
            SendAsync<PlotActionRequest, HomesteadDto>(
                "POST",
                "/api/homestead/me/harvest",
                new PlotActionRequest { PlotIndex = plotIndex },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<HomesteadDto>> GetHomesteadAsync(Guid ownerPlayerId, CancellationToken ct = default) =>
            SendAsync<object, HomesteadDto>("GET", $"/api/homestead/{ownerPlayerId}", null, includeAuth: true, ct);

        public Task<BackendApiResult<HomesteadDto>> HelpWaterAsync(Guid ownerPlayerId, int plotIndex, CancellationToken ct = default) =>
            SendAsync<PlotActionRequest, HomesteadDto>(
                "POST",
                $"/api/homestead/{ownerPlayerId}/help-water",
                new PlotActionRequest { PlotIndex = plotIndex },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<HomesteadDto>> StealFromHomesteadAsync(Guid ownerPlayerId, int plotIndex, CancellationToken ct = default) =>
            SendAsync<PlotActionRequest, HomesteadDto>(
                "POST",
                $"/api/homestead/{ownerPlayerId}/steal",
                new PlotActionRequest { PlotIndex = plotIndex },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<HomesteadDto>> FertilizePlotAsync(int plotIndex, string fertilizerId, CancellationToken ct = default) =>
            SendAsync<FertilizePlotRequest, HomesteadDto>(
                "POST",
                "/api/homestead/me/fertilize",
                new FertilizePlotRequest { PlotIndex = plotIndex, FertilizerId = fertilizerId },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<FarmActionResponseDto>> SellFarmItemAsync(string itemId, int quantity, bool immediate, CancellationToken ct = default) =>
            SendAsync<FarmSellRequest, FarmActionResponseDto>(
                "POST",
                "/api/homestead/me/sell",
                new FarmSellRequest { ItemId = itemId, Quantity = quantity, Immediate = immediate },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<FarmActionResponseDto>> BuyFarmShopItemAsync(string itemId, int quantity, CancellationToken ct = default) =>
            SendAsync<FarmShopBuyRequest, FarmActionResponseDto>(
                "POST",
                "/api/homestead/me/shop/buy",
                new FarmShopBuyRequest { ItemId = itemId, Quantity = quantity },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<FarmActionResponseDto>> CompleteVillageOrderAsync(string orderId, CancellationToken ct = default) =>
            SendAsync<CompleteOrderRequest, FarmActionResponseDto>(
                "POST",
                "/api/homestead/me/orders/complete",
                new CompleteOrderRequest { OrderId = orderId },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<SleepDayResponseDto>> SleepHomesteadDayAsync(CancellationToken ct = default) =>
            SendAsync<object, SleepDayResponseDto>(
                "POST",
                "/api/homestead/me/sleep",
                null,
                includeAuth: true,
                ct);

        public Task<BackendApiResult<PlayerProfileDto>> UnlockSkinAsync(string skinId, CancellationToken ct = default) =>
            SendAsync<UnlockSkinRequest, PlayerProfileDto>(
                "POST",
                "/api/homestead/me/skins/unlock",
                new UnlockSkinRequest { SkinId = skinId },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<PlayerProfileDto>> EquipSkinAsync(string skinId, CancellationToken ct = default) =>
            SendAsync<EquipSkinRequest, PlayerProfileDto>(
                "POST",
                "/api/homestead/me/skins/equip",
                new EquipSkinRequest { SkinId = skinId },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<HomesteadDto>> UpgradePlotSoilAsync(int plotIndex, CancellationToken ct = default) =>
            SendAsync<UpgradePlotSoilRequest, HomesteadDto>(
                "POST",
                "/api/homestead/me/plots/upgrade-soil",
                new UpgradePlotSoilRequest { PlotIndex = plotIndex },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<FarmActionResponseDto>> UpgradeToolAsync(AF.Shared.Enums.FarmToolTier targetTier, CancellationToken ct = default) =>
            SendAsync<UpgradeToolRequest, FarmActionResponseDto>(
                "POST",
                "/api/homestead/me/tools/upgrade",
                new UpgradeToolRequest { TargetTier = targetTier },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<FarmActionResponseDto>> RankUpAsync(CancellationToken ct = default) =>
            SendAsync<object, FarmActionResponseDto>(
                "POST",
                "/api/homestead/me/rank-up",
                null,
                includeAuth: true,
                ct);

        public Task<BackendApiResult<FarmActionResponseDto>> ClaimAlmanacPouchAsync(string baseCropItemId, CancellationToken ct = default) =>
            SendAsync<ClaimAlmanacPouchRequest, FarmActionResponseDto>(
                "POST",
                "/api/homestead/me/almanac/claim-pouch",
                new ClaimAlmanacPouchRequest { BaseCropItemId = baseCropItemId },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<OpenMysteryPouchResponseDto>> OpenMysteryPouchAsync(CancellationToken ct = default) =>
            SendAsync<object, OpenMysteryPouchResponseDto>(
                "POST",
                "/api/homestead/me/pouch/open",
                null,
                includeAuth: true,
                ct);

        public Task<BackendApiResult<FarmActionResponseDto>> SellMutatedCropAsync(Guid mutatedCropId, CancellationToken ct = default) =>
            SendAsync<SellMutatedCropRequest, FarmActionResponseDto>(
                "POST",
                "/api/homestead/me/sell-mutated",
                new SellMutatedCropRequest { MutatedCropId = mutatedCropId },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<BatchPlotActionResponseDto>> BatchPlotActionAsync(List<int> plotIndices, string selectedItemId, CancellationToken ct = default) =>
            SendAsync<BatchPlotActionRequest, BatchPlotActionResponseDto>(
                "POST",
                "/api/homestead/me/batch-action",
                new BatchPlotActionRequest { PlotIndices = plotIndices, SelectedItemId = selectedItemId },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<HomesteadDto>> SetWeatherAsync(AF.Shared.Enums.HomesteadWeather weather, CancellationToken ct = default) =>
            SendAsync<SetWeatherRequest, HomesteadDto>(
                "POST",
                "/api/homestead/me/weather",
                new SetWeatherRequest { Weather = weather },
                includeAuth: true,
                ct);

        // Trade
        public Task<BackendApiResult<TradeSessionDto>> CreateTradeAsync(Guid targetPlayerId, CancellationToken ct = default) =>
            SendAsync<CreateTradeRequest, TradeSessionDto>(
                "POST",
                "/api/trades",
                new CreateTradeRequest { TargetPlayerId = targetPlayerId },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<TradeSessionDto>> GetTradeAsync(Guid tradeId, CancellationToken ct = default) =>
            SendAsync<object, TradeSessionDto>("GET", $"/api/trades/{tradeId}", null, includeAuth: true, ct);

        public Task<BackendApiResult<TradeSessionDto>> UpdateTradeOfferAsync(Guid tradeId, TradeOfferRequest req, CancellationToken ct = default) =>
            SendAsync<TradeOfferRequest, TradeSessionDto>("POST", $"/api/trades/{tradeId}/offer", req, includeAuth: true, ct);

        public Task<BackendApiResult<TradeSessionDto>> LockTradeAsync(Guid tradeId, bool locked, CancellationToken ct = default) =>
            SendAsync<TradeLockRequest, TradeSessionDto>(
                "POST",
                $"/api/trades/{tradeId}/lock",
                new TradeLockRequest { Locked = locked },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<TradeSessionDto>> ConfirmTradeAsync(Guid tradeId, CancellationToken ct = default) =>
            SendAsync<object, TradeSessionDto>("POST", $"/api/trades/{tradeId}/confirm", null, includeAuth: true, ct);

        public Task<BackendApiResult<TradeSessionDto>> CancelTradeAsync(Guid tradeId, CancellationToken ct = default) =>
            SendAsync<object, TradeSessionDto>("POST", $"/api/trades/{tradeId}/cancel", null, includeAuth: true, ct);

        // Escrow
        public Task<BackendApiResult<EscrowContractDto>> CreateEscrowAsync(string recipeId, long goldFee, CancellationToken ct = default) =>
            SendAsync<CreateEscrowRequest, EscrowContractDto>(
                "POST",
                "/api/escrow",
                new CreateEscrowRequest { RecipeId = recipeId, GoldFee = goldFee },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<List<EscrowContractDto>>> ListEscrowAsync(CancellationToken ct = default) =>
            SendAsync<object, List<EscrowContractDto>>("GET", "/api/escrow", null, includeAuth: true, ct);

        public Task<BackendApiResult<EscrowContractDto>> AcceptEscrowAsync(Guid contractId, CancellationToken ct = default) =>
            SendAsync<object, EscrowContractDto>("POST", $"/api/escrow/{contractId}/accept", null, includeAuth: true, ct);

        public Task<BackendApiResult<EscrowContractDto>> CompleteEscrowAsync(Guid contractId, CancellationToken ct = default) =>
            SendAsync<object, EscrowContractDto>("POST", $"/api/escrow/{contractId}/complete", null, includeAuth: true, ct);

        public Task<BackendApiResult<EscrowContractDto>> CancelEscrowAsync(Guid contractId, CancellationToken ct = default) =>
            SendAsync<object, EscrowContractDto>("POST", $"/api/escrow/{contractId}/cancel", null, includeAuth: true, ct);

        // Fishing 2.0
        public Task<BackendApiResult<FishingCatchV2ResponseDto>> CatchFishV2Async(FishingCatchV2Request request, CancellationToken ct = default) =>
            SendAsync<FishingCatchV2Request, FishingCatchV2ResponseDto>("POST", "/api/fishing/catch", request, includeAuth: true, ct);

        public Task<BackendApiResult<FishingActionResponseDto>> CraftFishingRodAsync(FishingRodTier tier, CancellationToken ct = default) =>
            SendAsync<FishingRodActionRequest, FishingActionResponseDto>("POST", "/api/fishing/rod/craft", new FishingRodActionRequest { TargetTier = tier }, includeAuth: true, ct);

        public Task<BackendApiResult<FishingActionResponseDto>> EquipFishingRodAsync(FishingRodTier tier, CancellationToken ct = default) =>
            SendAsync<FishingRodActionRequest, FishingActionResponseDto>("POST", "/api/fishing/rod/equip", new FishingRodActionRequest { TargetTier = tier }, includeAuth: true, ct);

        public Task<BackendApiResult<FishingActionResponseDto>> EquipBaitAsync(string baitItemId, CancellationToken ct = default) =>
            SendAsync<FishingBaitEquipRequest, FishingActionResponseDto>("POST", "/api/fishing/bait/equip", new FishingBaitEquipRequest { BaitItemId = baitItemId ?? string.Empty }, includeAuth: true, ct);

        public Task<BackendApiResult<FishingActionResponseDto>> RankUpFishingAsync(CancellationToken ct = default) =>
            SendAsync<object, FishingActionResponseDto>("POST", "/api/fishing/rank-up", null, includeAuth: true, ct);

        public Task<BackendApiResult<FishingActionResponseDto>> ClaimFishingAlmanacMilestoneAsync(int milestoneIndex, CancellationToken ct = default) =>
            SendAsync<FishingAlmanacClaimRequest, FishingActionResponseDto>("POST", "/api/fishing/almanac/claim", new FishingAlmanacClaimRequest { MilestoneIndex = milestoneIndex }, includeAuth: true, ct);

        public Task<BackendApiResult<FishingActionResponseDto>> ToggleAquariumFishAsync(Guid? caughtFishId, string inventorySpeciesId = null, CancellationToken ct = default) =>
            SendAsync<FishingAquariumToggleRequest, FishingActionResponseDto>(
                "POST",
                "/api/fishing/aquarium/toggle",
                new FishingAquariumToggleRequest { CaughtFishId = caughtFishId, InventorySpeciesId = inventorySpeciesId ?? string.Empty },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<FishingActionResponseDto>> CollectAquariumRewardAsync(CancellationToken ct = default) =>
            SendAsync<object, FishingActionResponseDto>("POST", "/api/fishing/aquarium/collect", null, includeAuth: true, ct);

        public Task<BackendApiResult<FishingActionResponseDto>> SellCaughtFishAsync(Guid caughtFishId, CancellationToken ct = default) =>
            SendAsync<FishingSellFishRequest, FishingActionResponseDto>("POST", "/api/fishing/sell", new FishingSellFishRequest { CaughtFishId = caughtFishId }, includeAuth: true, ct);

        // Milestone 8: Mining & Blacksmithing 2.0
        public Task<BackendApiResult<MineStrikeV2ResponseDto>> MineStrikeV2Async(MineStrikeV2Request request, CancellationToken ct = default) =>
            SendAsync<MineStrikeV2Request, MineStrikeV2ResponseDto>("POST", "/api/smithing/mine/strike", request, includeAuth: true, ct);

        public Task<BackendApiResult<PlayerProfileDto>> CraftPickaxeAsync(PickaxeTier tier, CancellationToken ct = default) =>
            SendAsync<PickaxeCraftRequest, PlayerProfileDto>("POST", "/api/smithing/pickaxe/craft", new PickaxeCraftRequest { Tier = tier }, includeAuth: true, ct);

        public Task<BackendApiResult<PlayerProfileDto>> EquipPickaxeAsync(PickaxeTier tier, CancellationToken ct = default) =>
            SendAsync<PickaxeEquipRequest, PlayerProfileDto>("POST", "/api/smithing/pickaxe/equip", new PickaxeEquipRequest { Tier = tier }, includeAuth: true, ct);

        public Task<BackendApiResult<PlayerProfileDto>> MiningRankUpAsync(CancellationToken ct = default) =>
            SendAsync<object, PlayerProfileDto>("POST", "/api/smithing/mine/rank-up", null, includeAuth: true, ct);

        public Task<BackendApiResult<CrackGeodeResponseDto>> CrackGeodeAsync(string geodeItemId, float hammerAccuracy, CancellationToken ct = default) =>
            SendAsync<CrackGeodeRequest, CrackGeodeResponseDto>("POST", "/api/smithing/geode/crack", new CrackGeodeRequest { GeodeItemId = geodeItemId, HammerAccuracy = hammerAccuracy }, includeAuth: true, ct);

        public Task<BackendApiResult<ClaimMineralMilestoneResponseDto>> ClaimMineralMilestoneAsync(int milestoneIndex, CancellationToken ct = default) =>
            SendAsync<ClaimMineralMilestoneRequest, ClaimMineralMilestoneResponseDto>("POST", "/api/smithing/mineral-almanac/claim", new ClaimMineralMilestoneRequest { MilestoneIndex = milestoneIndex }, includeAuth: true, ct);

        public Task<BackendApiResult<ForgeV2ResponseDto>> ForgeV2Async(ForgeV2Request request, CancellationToken ct = default) =>
            SendAsync<ForgeV2Request, ForgeV2ResponseDto>("POST", "/api/smithing/forge", request, includeAuth: true, ct);

        public Task<BackendApiResult<EnhanceEquipmentResponseDto>> EnhanceEquipmentAsync(EnhanceEquipmentRequest request, CancellationToken ct = default) =>
            SendAsync<EnhanceEquipmentRequest, EnhanceEquipmentResponseDto>("POST", "/api/smithing/enhance", request, includeAuth: true, ct);

        public Task<BackendApiResult<PlayerProfileDto>> BlacksmithRankUpAsync(CancellationToken ct = default) =>
            SendAsync<object, PlayerProfileDto>("POST", "/api/smithing/blacksmith/rank-up", null, includeAuth: true, ct);

        public Task<BackendApiResult<PlayerProfileDto>> SocketGemAsync(Guid equipmentId, string gemItemId, CancellationToken ct = default) =>
            SendAsync<SocketGemRequest, PlayerProfileDto>("POST", "/api/smithing/gem/socket", new SocketGemRequest { EquipmentId = equipmentId, GemItemId = gemItemId }, includeAuth: true, ct);

        public Task<BackendApiResult<PlayerProfileDto>> RepairEquipmentAsync(Guid equipmentId, CancellationToken ct = default) =>
            SendAsync<RepairEquipmentRequest, PlayerProfileDto>("POST", "/api/smithing/repair", new RepairEquipmentRequest { EquipmentId = equipmentId }, includeAuth: true, ct);

        public Task<BackendApiResult<DismantleEquipmentResponseDto>> DismantleEquipmentAsync(Guid equipmentId, CancellationToken ct = default) =>
            SendAsync<DismantleEquipmentRequest, DismantleEquipmentResponseDto>("POST", "/api/smithing/dismantle", new DismantleEquipmentRequest { EquipmentId = equipmentId }, includeAuth: true, ct);

        public Task<BackendApiResult<PlayerProfileDto>> BuyProtectionCharmAsync(int quantity = 1, CancellationToken ct = default) =>
            SendAsync<BuyProtectionCharmRequest, PlayerProfileDto>("POST", "/api/smithing/charm/buy", new BuyProtectionCharmRequest { Quantity = quantity }, includeAuth: true, ct);

        public Task<BackendApiResult<MonsterDropResponseDto>> ClaimMonsterDropAsync(bool isBoss, bool isNightmare, CancellationToken ct = default) =>
            SendAsync<MonsterDropRequest, MonsterDropResponseDto>("POST", "/api/smithing/monster/drop", new MonsterDropRequest { IsBoss = isBoss, IsNightmare = isNightmare }, includeAuth: true, ct);

        // Milestone 9: Cooking & Alchemy 2.0
        public Task<BackendApiResult<CookCraftV2ResponseDto>> CraftCookingV2Async(CookCraftV2Request request, CancellationToken ct = default) =>
            SendAsync<CookCraftV2Request, CookCraftV2ResponseDto>("POST", "/api/cooking/craft", request, includeAuth: true, ct);

        public Task<BackendApiResult<ConsumeConsumableResponseDto>> ConsumeConsumableAsync(string itemId, CookingQuality? preferredQuality = null, CancellationToken ct = default) =>
            SendAsync<ConsumeConsumableRequest, ConsumeConsumableResponseDto>(
                "POST",
                "/api/cooking/consume",
                new ConsumeConsumableRequest { ItemId = itemId, PreferredQuality = preferredQuality },
                includeAuth: true,
                ct);

        public Task<BackendApiResult<UpgradeFlaskResponseDto>> UpgradeFlaskAsync(CancellationToken ct = default) =>
            SendAsync<object, UpgradeFlaskResponseDto>("POST", "/api/cooking/flask/upgrade", null, includeAuth: true, ct);

        public Task<BackendApiResult<CookingRankUpResponseDto>> RankUpCookingAsync(CancellationToken ct = default) =>
            SendAsync<object, CookingRankUpResponseDto>("POST", "/api/cooking/rank-up", null, includeAuth: true, ct);

        public Task<BackendApiResult<ClaimCulinaryAlmanacResponseDto>> ClaimCulinaryAlmanacAsync(int milestone, CancellationToken ct = default) =>
            SendAsync<ClaimCulinaryAlmanacRequest, ClaimCulinaryAlmanacResponseDto>(
                "POST",
                "/api/cooking/almanac/claim",
                new ClaimCulinaryAlmanacRequest { Milestone = milestone },
                includeAuth: true,
                ct);

        private async Task<BackendApiResult<TResponse>> SendAsync<TRequest, TResponse>(
            string method,
            string path,
            TRequest body,
            bool includeAuth,
            CancellationToken ct)
        {
            string jsonBody = null;
            if (body != null)
            {
                jsonBody = AFJsonSettings.Serialize(body);
            }
            else if (method == "POST" || method == "PUT")
            {
                jsonBody = "{}";
            }

            var raw = await SendRawAsync(method, path, jsonBody, includeAuth, ct);
            var result = new BackendApiResult<TResponse>
            {
                Success = raw.Success,
                StatusCode = raw.StatusCode,
                RawBody = raw.RawBody
            };

            if (raw.Success)
            {
                if (!string.IsNullOrWhiteSpace(raw.RawBody))
                {
                    try
                    {
                        result.Data = AFJsonSettings.Deserialize<TResponse>(raw.RawBody);
                    }
                    catch (Exception ex)
                    {
                        result.Success = false;
                        result.Error = new ApiErrorDto
                        {
                            Code = "DESERIALIZE_ERROR",
                            Message = ex.Message
                        };
                    }
                }
            }
            else
            {
                result.Error = TryParseError(raw.RawBody, raw.ErrorMessage, raw.StatusCode);
            }

            return result;
        }

        private async Task<(bool Success, long StatusCode, string RawBody, string ErrorMessage)> SendRawAsync(
            string method,
            string path,
            string jsonBody,
            bool includeAuth,
            CancellationToken ct)
        {
            var url = $"{BaseUrl}{path}";
            using var req = new UnityWebRequest(url, method);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.timeout = 10;
            req.SetRequestHeader("Accept-Language", DefaultLanguage == GameLanguage.English ? "en" : "vi");

            if (jsonBody != null && method != "GET")
            {
                byte[] bytes = Encoding.UTF8.GetBytes(jsonBody);
                req.uploadHandler = new UploadHandlerRaw(bytes);
                req.SetRequestHeader("Content-Type", "application/json");
            }

            if (includeAuth && !string.IsNullOrEmpty(AuthToken))
            {
                req.SetRequestHeader("Authorization", $"Bearer {AuthToken}");
            }

            var op = req.SendWebRequest();
            var tcs = new TaskCompletionSource<bool>();
            using var reg = ct.Register(() =>
            {
                req.Abort();
                tcs.TrySetCanceled(ct);
            });

            op.completed += _ => tcs.TrySetResult(true);
            await tcs.Task;

            long status = req.responseCode;
            string body = req.downloadHandler?.text ?? string.Empty;
            bool ok = req.result == UnityWebRequest.Result.Success && status >= 200 && status < 300;
            return (ok, status, body, req.error ?? string.Empty);
        }

        private static ApiErrorDto TryParseError(string body, string transportError, long statusCode)
        {
            if (!string.IsNullOrWhiteSpace(body))
            {
                try
                {
                    var err = AFJsonSettings.Deserialize<ApiErrorDto>(body);
                    if (err != null && (!string.IsNullOrEmpty(err.Code) || !string.IsNullOrEmpty(err.Message)))
                    {
                        return err;
                    }
                }
                catch
                {
                    // Fall through to generic wrapper
                }
            }

            return new ApiErrorDto
            {
                Code = $"HTTP_{statusCode}",
                Message = string.IsNullOrEmpty(transportError) ? body : transportError
            };
        }
    }
}

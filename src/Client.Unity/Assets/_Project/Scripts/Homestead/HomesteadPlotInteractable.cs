using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.Network;
using AF.Client.Visuals;
using AF.Shared.Catalog;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Math;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class HomesteadPlotInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private int plotIndex;
        [SerializeField] private string defaultSeedId = "seed_wheat";
        [SerializeField] private Renderer soilRenderer;
        [SerializeField] private Transform cropVisual;

        public int PlotIndex
        {
            get => plotIndex;
            set => plotIndex = value;
        }

        private MeshFilter _cropMeshFilter;
        private Renderer _cropRenderer;
        private Mesh _sproutMesh;
        private Mesh _growingMesh;
        private Mesh _readyMesh;
        private int _lastCropStage = -1;
        private string _lastRenderedCropId = string.Empty;
        private CropMutationFlags _lastRenderedMutations = CropMutationFlags.None;
        private int _lastWateredState = -1;
        private SoilTier _lastSoilTier = (SoilTier)(-1);
        private float _bounceTimer;
        private float _swayPhaseOffset;

        public string InteractionPrompt => BuildLocalizedPrompt();

        private void Awake()
        {
            if (soilRenderer == null) soilRenderer = GetComponent<Renderer>();
            if (cropVisual == null) cropVisual = transform.Find("CropVisual");
            if (cropVisual != null)
            {
                _cropMeshFilter = cropVisual.GetComponent<MeshFilter>();
                _cropRenderer = cropVisual.GetComponent<Renderer>();
            }
            _swayPhaseOffset = (plotIndex % 7) * 0.85f;
        }

        private void Update()
        {
            UpdatePlotVisual();
            UpdateCropJuiceAnimation();
        }

        public void Interact(GameObject interactor)
        {
            _ = InteractAsync(interactor);
        }

        public void TryUpgradeSoilFromPlayer(GameObject interactor)
        {
            _ = UpgradeSoilAsync(interactor);
        }

        private HomesteadDto GetActiveHomestead(out bool isVisitor)
        {
            var session = GameSessionState.Instance;
            if (session.VisitedHomestead != null)
            {
                Guid myId = session.Profile != null ? session.Profile.Id : Guid.Empty;
                isVisitor = session.VisitedHomestead.OwnerPlayerId != myId;
                return session.VisitedHomestead;
            }

            isVisitor = false;
            return session.MyHomestead;
        }

        private HomesteadPlotDto FindPlot(HomesteadDto homestead)
        {
            if (homestead?.Plots == null) return null;
            return homestead.Plots.FirstOrDefault(p => p != null && p.PlotIndex == plotIndex);
        }

        private string BuildLocalizedPrompt()
        {
            var session = GameSessionState.Instance;
            var homestead = GetActiveHomestead(out bool isVisitor);
            var plot = FindPlot(homestead);

            string mainPrompt;
            if (plot == null || string.IsNullOrEmpty(plot.CropId))
            {
                string seedId = PickSelectedOrOwnedSeed(session);
                mainPrompt = $"{LocalizationManager.Format("prompt.plot_plant_seed", LocalizationManager.GetItemName(seedId), plotIndex + 1)} [E]";
            }
            else
            {
                string cropName = LocalizationManager.GetItemName(plot.CropId);
                string mutTag = plot.Mutations != CropMutationFlags.None ? $" [{LocalizationManager.FormatMutationLabel(plot.Mutations)}]" : string.Empty;

                if (isVisitor)
                {
                    if (!plot.IsWatered) mainPrompt = $"{LocalizationManager.Format("prompt.plot_visitor_water", cropName)} [E]";
                    else if (homestead.AllowVisitorSteal && plot.StealCount < 1) mainPrompt = $"{LocalizationManager.Format("prompt.plot_visitor_steal", cropName)} [E]";
                    else mainPrompt = $"{LocalizationManager.Format("prompt.plot_watered", cropName, 0)} [E]";
                }
                else
                {
                    bool ready = plot.ReadyAtUtc.HasValue && DateTime.UtcNow >= plot.ReadyAtUtc.Value;
                    if (ready)
                    {
                        mainPrompt = $"{LocalizationManager.Format("prompt.plot_ready", cropName + mutTag)} [E]";
                    }
                    else
                    {
                        int secsLeft = plot.ReadyAtUtc.HasValue
                            ? Mathf.CeilToInt((float)Math.Max(0.0, (plot.ReadyAtUtc.Value - DateTime.UtcNow).TotalSeconds))
                            : 0;
                        string selectedId = session.SelectedFarmItemId;
                        if (string.IsNullOrEmpty(plot.FertilizerId) &&
                            !string.IsNullOrEmpty(selectedId) &&
                            GameCatalog.Items.TryGetValue(selectedId, out var selDef) &&
                            selDef.Category == ItemCategory.Fertilizer &&
                            session.GetInventoryQuantity(selectedId) > 0)
                        {
                            mainPrompt = $"{LocalizationManager.Format("prompt.plot_fertilize", LocalizationManager.GetItemName(selectedId), cropName + mutTag, secsLeft)} [E]";
                        }
                        else
                        {
                            mainPrompt = plot.IsWatered
                                ? $"{LocalizationManager.Format("prompt.plot_watered", cropName + mutTag, secsLeft)} [E]"
                                : $"{LocalizationManager.Format("prompt.plot_growing", cropName + mutTag, secsLeft)} [E]";
                        }
                    }
                }
            }

            if (!isVisitor && plot != null && plot.SoilTier < SoilTier.CrystalGold)
            {
                var nextSoil = plot.SoilTier + 1;
                var cost = FarmMath.GetSoilUpgradeCost(nextSoil);
                string matsLabel = $"{LocalizationManager.GetItemName(cost.Mat1Id)} x{cost.Mat1Qty}, {LocalizationManager.GetItemName(cost.Mat2Id)} x{cost.Mat2Qty}";
                mainPrompt += "  |  " + LocalizationManager.Format("prompt.upgrade_soil", LocalizationManager.Get($"soil.{nextSoil}"), cost.RequiredRank, cost.GoldCost, matsLabel);
            }

            return mainPrompt;
        }

        private async Task UpgradeSoilAsync(GameObject interactor)
        {
            var session = GameSessionState.Instance;
            var homestead = GetActiveHomestead(out bool isVisitor);
            if (isVisitor || homestead == null) return;

            TriggerPlayerFarmAnimation(interactor, 0);

            if (session.IsAuthenticated)
            {
                var client = new BackendRestClient(session.BackendBaseUrl);
                client.SetAuthToken(session.JwtToken);
                var res = await client.UpgradePlotSoilAsync(plotIndex);
                if (res.Success && res.Data != null)
                {
                    session.SetMyHomestead(res.Data);
                    var profRes = await client.GetMyProfileAsync();
                    if (profRes.Success && profRes.Data != null) session.SetProfile(profRes.Data);
                    var upgraded = FindPlot(res.Data);
                    SoilTier tier = upgraded != null ? upgraded.SoilTier : SoilTier.Fertile;
                    FarmFeedbackVfx.SpawnSoilUpgradeRing(transform.position, tier);
                    AudioSettingsManager.PlaySoilUpgrade();
                    string msg = LocalizationManager.Format("status.SOIL_UPGRADED", plotIndex + 1, LocalizationManager.Get($"soil.{tier}"));
                    session.SetStatus(msg);
                    session.PushToast(msg);
                }
                else
                {
                    string errMsg = FormatDetailedSoilUpgradeError(res.Error?.Code, res.Error?.Message, session, homestead);
                    session.SetStatus(errMsg);
                    session.PushToast(errMsg);
                }
                return;
            }

            if (session.UpgradePlotSoilOffline(plotIndex, out SoilTier offlineTier, out string errCode))
            {
                FarmFeedbackVfx.SpawnSoilUpgradeRing(transform.position, offlineTier);
                AudioSettingsManager.PlaySoilUpgrade();
                string msg = LocalizationManager.Format("status.SOIL_UPGRADED", plotIndex + 1, LocalizationManager.Get($"soil.{offlineTier}"));
                session.SetStatus(msg);
                session.PushToast(msg);
            }
            else
            {
                string errMsg = FormatDetailedSoilUpgradeError(errCode, null, session, homestead);
                session.SetStatus(errMsg);
                session.PushToast(errMsg);
            }
        }

        private string FormatDetailedSoilUpgradeError(string errCode, string fallbackMessage, GameSessionState session, HomesteadDto homestead)
        {
            var plot = FindPlot(homestead);
            if (plot != null && plot.SoilTier < SoilTier.CrystalGold)
            {
                var nextSoil = plot.SoilTier + 1;
                var cost = FarmMath.GetSoilUpgradeCost(nextSoil);
                if (errCode == "FARM_RANK_REQUIRED")
                {
                    int curRank = homestead?.FarmProgress != null ? Math.Max(1, homestead.FarmProgress.FarmRank) : 1;
                    return LocalizationManager.Format("err.SOIL_RANK_DETAIL", cost.RequiredRank, curRank, LocalizationManager.Get($"soil.{nextSoil}"));
                }
                if (errCode == "INSUFFICIENT_MATERIALS")
                {
                    int curMat1 = session != null ? session.GetInventoryQuantity(cost.Mat1Id) : 0;
                    int curMat2 = session != null ? session.GetInventoryQuantity(cost.Mat2Id) : 0;
                    return LocalizationManager.Format(
                        "err.SOIL_MATS_DETAIL",
                        LocalizationManager.GetItemName(cost.Mat1Id),
                        curMat1,
                        cost.Mat1Qty,
                        LocalizationManager.GetItemName(cost.Mat2Id),
                        curMat2,
                        cost.Mat2Qty);
                }
            }
            return !string.IsNullOrEmpty(errCode)
                ? LocalizationManager.GetErrorMessage(errCode)
                : (fallbackMessage ?? string.Empty);
        }

        private async Task InteractAsync(GameObject interactor)
        {
            var session = GameSessionState.Instance;
            var homestead = GetActiveHomestead(out bool isVisitor);

            if (session.IsAuthenticated)
            {
                var client = new BackendRestClient(session.BackendBaseUrl);
                client.SetAuthToken(session.JwtToken);

                if (homestead == null && !isVisitor)
                {
                    var loadRes = await client.GetMyHomesteadAsync();
                    if (loadRes.Success && loadRes.Data != null)
                    {
                        homestead = loadRes.Data;
                        session.SetMyHomestead(homestead);
                    }
                }

                if (homestead == null) return;
                var plot = FindPlot(homestead);
                if (plot == null) return;

                if (isVisitor)
                {
                    await HandleVisitorInteractionAsync(client, session, homestead, plot);
                    return;
                }

                await HandleOwnerOnlineAsync(client, session, homestead, plot, interactor);
                return;
            }

            if (isVisitor)
            {
                session.SetStatus(LocalizationManager.Get("status.VISITOR_READONLY"));
                return;
            }

            homestead = session.EnsureOfflineStarterHomestead();
            var offlinePlot = FindPlot(homestead);
            if (offlinePlot == null) return;
            HandleOwnerOffline(session, homestead, offlinePlot, interactor);
        }

        private List<int> GetTargetPlotIndicesForTool(HomesteadDto homestead)
        {
            var result = new List<int> { plotIndex };
            FarmToolTier toolTier = homestead?.FarmProgress?.ToolTier ?? FarmToolTier.BasicSingle;
            if (toolTier <= FarmToolTier.BasicSingle || homestead?.Structures == null) return result;

            HomesteadStructureDto origin = null;
            for (int i = 0; i < homestead.Structures.Count; i++)
            {
                var s = homestead.Structures[i];
                if (s != null && s.StructureType == HomesteadStructureType.FarmPlot && s.LinkedPlotIndex == plotIndex)
                {
                    origin = s;
                    break;
                }
            }
            if (origin == null) return result;

            int maxCount = toolTier == FarmToolTier.MasterArea3x3 ? 9 : 3;
            var candidates = new List<(int idx, int distSq)>();
            for (int i = 0; i < homestead.Structures.Count; i++)
            {
                var s = homestead.Structures[i];
                if (s == null || s.StructureType != HomesteadStructureType.FarmPlot || !s.LinkedPlotIndex.HasValue) continue;
                int pIdx = s.LinkedPlotIndex.Value;
                if (pIdx == plotIndex) continue;

                int dx = Math.Abs(s.GridX - origin.GridX);
                int dy = Math.Abs(s.GridY - origin.GridY);
                if (toolTier == FarmToolTier.WideRow3)
                {
                    if ((dy == 0 && dx <= 1) || (dx == 0 && dy <= 1))
                    {
                        candidates.Add((pIdx, dx * dx + dy * dy));
                    }
                }
                else if (dx <= 1 && dy <= 1)
                {
                    candidates.Add((pIdx, dx * dx + dy * dy));
                }
            }

            candidates.Sort((a, b) => a.distSq.CompareTo(b.distSq));
            for (int i = 0; i < candidates.Count && result.Count < maxCount; i++)
            {
                result.Add(candidates[i].idx);
            }
            return result;
        }

        private async Task HandleOwnerOnlineAsync(
            BackendRestClient client,
            GameSessionState session,
            HomesteadDto homestead,
            HomesteadPlotDto plot,
            GameObject interactor)
        {
            string selectedId = session.SelectedFarmItemId;
            bool holdingFertilizer = !string.IsNullOrEmpty(selectedId) &&
                GameCatalog.Items.TryGetValue(selectedId, out var fertDef) &&
                fertDef.Category == ItemCategory.Fertilizer &&
                session.GetInventoryQuantity(selectedId) > 0;

            bool plotGrowingNotReady = !string.IsNullOrEmpty(plot.CropId) && (!plot.ReadyAtUtc.HasValue || DateTime.UtcNow < plot.ReadyAtUtc.Value);
            if (plotGrowingNotReady && string.IsNullOrEmpty(plot.FertilizerId) && holdingFertilizer)
            {
                TriggerPlayerFarmAnimation(interactor, 0);
                var fertRes = await client.FertilizePlotAsync(plotIndex, selectedId);
                if (fertRes.Success && fertRes.Data != null)
                {
                    session.SetMyHomestead(fertRes.Data);
                    var profRes = await client.GetMyProfileAsync();
                    if (profRes.Success && profRes.Data != null) session.SetProfile(profRes.Data);
                    session.SetStatus(LocalizationManager.Format("status.FERTILIZED", LocalizationManager.GetItemName(selectedId), plotIndex + 1));
                    AudioSettingsManager.PlayPlantSeed();
                    _bounceTimer = 0.35f;
                }
                else
                {
                    session.SetStatus(fertRes.Error?.Message ?? LocalizationManager.GetErrorMessage(fertRes.Error?.Code));
                }
                return;
            }

            var targetIndices = GetTargetPlotIndicesForTool(homestead);
            if (targetIndices.Count > 1)
            {
                string seedToUse = PickSelectedOrOwnedSeed(session);
                bool isHarvest = !string.IsNullOrEmpty(plot.CropId) && plot.ReadyAtUtc.HasValue && DateTime.UtcNow >= plot.ReadyAtUtc.Value;
                bool isWater = plotGrowingNotReady && !plot.IsWatered;
                TriggerPlayerFarmAnimation(interactor, isHarvest ? 2 : (isWater ? 1 : 0));

                var batchRes = await client.BatchPlotActionAsync(targetIndices, seedToUse);
                if (batchRes.Success && batchRes.Data != null)
                {
                    bool wasEnded = session.MyHomestead?.FarmProgress?.FarmEndingCompleted ?? false;
                    session.SetMyHomestead(batchRes.Data.Homestead);
                    session.SetProfile(batchRes.Data.Profile);
                    EmitBatchEffects(batchRes.Data, interactor);
                    if (!wasEnded && (batchRes.Data.Homestead?.FarmProgress?.FarmEndingCompleted ?? false))
                    {
                        session.TriggerFarmEndingCelebration();
                    }
                    return;
                }
            }

            // Single-plot fallback
            if (string.IsNullOrEmpty(plot.CropId))
            {
                TriggerPlayerFarmAnimation(interactor, 0);
                string seedToPlant = PickSelectedOrOwnedSeed(session);
                var res = await client.PlantCropAsync(plotIndex, seedToPlant);
                if (res.Success && res.Data != null)
                {
                    session.SetMyHomestead(res.Data);
                    var profRes = await client.GetMyProfileAsync();
                    if (profRes.Success && profRes.Data != null) session.SetProfile(profRes.Data);
                    session.SetStatus(LocalizationManager.Format("status.PLANTED", plotIndex + 1));
                    FarmFeedbackVfx.SpawnDirtPuff(transform.position);
                    AudioSettingsManager.PlayPlantSeed();
                    _bounceTimer = 0.30f;
                }
                else
                {
                    session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
                }
                return;
            }

            if (plot.ReadyAtUtc.HasValue && DateTime.UtcNow >= plot.ReadyAtUtc.Value)
            {
                TriggerPlayerFarmAnimation(interactor, 2);
                bool wasEnded = session.MyHomestead?.FarmProgress?.FarmEndingCompleted ?? false;
                var res = await client.HarvestPlotAsync(plotIndex);
                if (res.Success && res.Data != null)
                {
                    session.SetMyHomestead(res.Data);
                    var profRes = await client.GetMyProfileAsync();
                    if (profRes.Success && profRes.Data != null) session.SetProfile(profRes.Data);
                    EmitHarvestFeedback(
                        session,
                        res.Data.LastHarvestedItemId,
                        res.Data.LastHarvestedQuantity,
                        res.Data.LastHarvestedQuality,
                        res.Data.LastHarvestedMutations,
                        res.Data.LastHarvestedMutatedSellPrice,
                        interactor,
                        comboStep: 0);
                    if (!wasEnded && (res.Data.FarmProgress?.FarmEndingCompleted ?? false))
                    {
                        session.TriggerFarmEndingCelebration();
                    }
                }
                else
                {
                    session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
                }
                return;
            }

            if (!plot.IsWatered)
            {
                TriggerPlayerFarmAnimation(interactor, 1);
                var res = await client.WaterPlotAsync(plotIndex);
                if (res.Success && res.Data != null)
                {
                    session.SetMyHomestead(res.Data);
                    session.SetStatus(LocalizationManager.Format("status.WATERED", plotIndex + 1));
                    FarmFeedbackVfx.SpawnWaterSplash(transform.position);
                    AudioSettingsManager.PlayWaterSplash();
                    _bounceTimer = 0.32f;
                }
                return;
            }

            double secs = plot.ReadyAtUtc.HasValue ? Math.Max(0, (plot.ReadyAtUtc.Value - DateTime.UtcNow).TotalSeconds) : 0;
            string cropName = LocalizationManager.GetItemName(plot.CropId);
            session.SetStatus(LocalizationManager.Format("prompt.plot_watered", cropName, $"{secs:0}"));
        }

        private void HandleOwnerOffline(
            GameSessionState session,
            HomesteadDto homestead,
            HomesteadPlotDto plot,
            GameObject interactor)
        {
            string selectedId = session.SelectedFarmItemId;
            bool holdingFertilizer = !string.IsNullOrEmpty(selectedId) &&
                GameCatalog.Items.TryGetValue(selectedId, out var fertDef) &&
                fertDef.Category == ItemCategory.Fertilizer &&
                session.GetInventoryQuantity(selectedId) > 0;

            bool plotGrowingNotReady = !string.IsNullOrEmpty(plot.CropId) && (!plot.ReadyAtUtc.HasValue || DateTime.UtcNow < plot.ReadyAtUtc.Value);
            if (plotGrowingNotReady && string.IsNullOrEmpty(plot.FertilizerId) && holdingFertilizer)
            {
                TriggerPlayerFarmAnimation(interactor, 0);
                if (session.FertilizeOffline(plotIndex, selectedId, out string err))
                {
                    session.SetStatus(LocalizationManager.Format("status.FERTILIZED", LocalizationManager.GetItemName(selectedId), plotIndex + 1));
                    AudioSettingsManager.PlayPlantSeed();
                    _bounceTimer = 0.35f;
                }
                else
                {
                    session.SetStatus(LocalizationManager.GetErrorMessage(err));
                }
                return;
            }

            var targetIndices = GetTargetPlotIndicesForTool(homestead);

            if (string.IsNullOrEmpty(plot.CropId))
            {
                TriggerPlayerFarmAnimation(interactor, 0);
                string seedToPlant = PickSelectedOrOwnedSeed(session);
                int planted = 0;
                string lastErr = string.Empty;
                for (int i = 0; i < targetIndices.Count; i++)
                {
                    if (session.PlantOffline(targetIndices[i], seedToPlant, out string err))
                    {
                        planted++;
                    }
                    else if (i == 0)
                    {
                        lastErr = err;
                    }
                }
                if (planted > 0)
                {
                    session.SetStatus(LocalizationManager.Format("status.PLANTED", plotIndex + 1));
                    FarmFeedbackVfx.SpawnDirtPuff(transform.position);
                    AudioSettingsManager.PlayPlantSeed();
                    _bounceTimer = 0.30f;
                }
                else if (!string.IsNullOrEmpty(lastErr))
                {
                    session.SetStatus(LocalizationManager.GetErrorMessage(lastErr));
                }
                return;
            }

            if (plot.ReadyAtUtc.HasValue && DateTime.UtcNow >= plot.ReadyAtUtc.Value)
            {
                TriggerPlayerFarmAnimation(interactor, 2);
                int combo = 0;
                for (int i = 0; i < targetIndices.Count; i++)
                {
                    if (session.HarvestOffline(targetIndices[i], out string itemId, out int qty, out CropQuality q, out CropMutationFlags muts, out long mutPrice))
                    {
                        EmitHarvestFeedback(session, itemId, qty, q, muts, mutPrice, interactor, combo);
                        combo++;
                    }
                }
                return;
            }

            if (!plot.IsWatered)
            {
                TriggerPlayerFarmAnimation(interactor, 1);
                int watered = 0;
                for (int i = 0; i < targetIndices.Count; i++)
                {
                    if (session.WaterOffline(targetIndices[i])) watered++;
                }
                if (watered > 0)
                {
                    session.SetStatus(LocalizationManager.Format("status.WATERED", plotIndex + 1));
                    FarmFeedbackVfx.SpawnWaterSplash(transform.position);
                    AudioSettingsManager.PlayWaterSplash();
                    _bounceTimer = 0.32f;
                }
                return;
            }

            double secs = plot.ReadyAtUtc.HasValue ? Math.Max(0, (plot.ReadyAtUtc.Value - DateTime.UtcNow).TotalSeconds) : 0;
            string cropName = LocalizationManager.GetItemName(plot.CropId);
            session.SetStatus(LocalizationManager.Format("prompt.plot_watered", cropName, $"{secs:0}"));
        }

        private void EmitBatchEffects(BatchPlotActionResponseDto batch, GameObject interactor)
        {
            var session = GameSessionState.Instance;
            Transform playerTf = interactor != null ? interactor.transform : null;
            if (batch.HarvestedCount > 0)
            {
                for (int i = 0; i < batch.HarvestedMessages.Count; i++)
                {
                    var parts = batch.HarvestedMessages[i].Split(':');
                    string itemId = parts.Length > 0 ? parts[0] : string.Empty;
                    int qty = parts.Length > 1 && int.TryParse(parts[1], out int parsedQty) ? parsedQty : 1;
                    CropMutationFlags muts = parts.Length > 2 && int.TryParse(parts[2], out int parsedMuts) ? (CropMutationFlags)parsedMuts : CropMutationFlags.None;
                    EmitHarvestFeedback(session, itemId, qty, CropQuality.Normal, muts, 0, interactor, i);
                }
                _bounceTimer = 0.35f;
            }
            else if (batch.WateredCount > 0)
            {
                FarmFeedbackVfx.SpawnWaterSplash(transform.position);
                AudioSettingsManager.PlayWaterSplash();
                session.SetStatus(LocalizationManager.Format("status.WATERED", plotIndex + 1));
                _bounceTimer = 0.32f;
            }
            else if (batch.PlantedCount > 0)
            {
                AudioSettingsManager.PlayPlantSeed();
                session.SetStatus(LocalizationManager.Format("status.PLANTED", plotIndex + 1));
                _bounceTimer = 0.30f;
            }
            _ = playerTf;
        }

        private void EmitHarvestFeedback(
            GameSessionState session,
            string harvestedItemId,
            int qty,
            CropQuality quality,
            CropMutationFlags mutations,
            long mutatedSellPrice,
            GameObject interactor,
            int comboStep)
        {
            bool isMutated = mutations != CropMutationFlags.None;
            bool isGold = quality == CropQuality.Gold || (mutations & CropMutationFlags.Golden) != 0;
            Color col = GetCropReadyColor(FarmMath.GetBaseCropItemId(harvestedItemId));
            Transform playerTf = interactor != null ? interactor.transform : null;

            FarmFeedbackVfx.SpawnHarvestBurst(transform.position, col, isGold);
            if (isMutated) FarmFeedbackVfx.SpawnMutationAuraBurst(transform.position, mutations);
            FarmFeedbackVfx.SpawnMagnetHarvestOrbs(transform.position, playerTf, isMutated ? new Color(1f, 0.85f, 0.25f) : col, Mathf.Max(2, qty + (isMutated ? 2 : 0)), isMutated);
            AudioSettingsManager.PlayHarvestComboPop(comboStep, isMutated);

            string baseCropId = FarmMath.GetBaseCropItemId(harvestedItemId);
            string baseName = LocalizationManager.GetItemName(baseCropId);
            string mutTag = isMutated ? $" [{LocalizationManager.FormatMutationLabel(mutations)}]" : string.Empty;
            string floatMsg = $"+{Mathf.Max(1, qty)} {baseName}{mutTag}" + (mutatedSellPrice > 0 ? $" ({mutatedSellPrice}g!)" : string.Empty);
            FarmFeedbackVfx.SpawnFloatingFarmText(transform.position, floatMsg, isMutated ? new Color(1f, 0.86f, 0.25f) : new Color(0.32f, 0.92f, 0.48f), isMutated ? 24f : 19f);

            if (comboStep == 0 || isMutated)
            {
                string qualityLabel = quality == CropQuality.Gold
                    ? LocalizationManager.Get("ui.crop_quality_gold")
                    : (quality == CropQuality.Silver ? LocalizationManager.Get("ui.crop_quality_silver") : LocalizationManager.Get("quality.Common"));
                string msg = LocalizationManager.Format("status.HARVESTED_QUALITY", baseName + mutTag, Mathf.Max(1, qty), qualityLabel, 20);
                session.SetStatus(msg);
                session.PushToast(msg);
            }
        }

        private static void TriggerPlayerFarmAnimation(GameObject interactor, int actionType)
        {
            if (interactor == null) return;
            var anim = interactor.GetComponent<PlayerAnimationDriver>();
            if (anim != null) anim.TriggerFarmAction(actionType);
        }

        private async Task HandleVisitorInteractionAsync(
            BackendRestClient client,
            GameSessionState session,
            HomesteadDto homestead,
            HomesteadPlotDto plot)
        {
            if (string.IsNullOrEmpty(plot.CropId))
            {
                session.SetStatus(LocalizationManager.Get("status.VISITOR_READONLY"));
                return;
            }

            if (!plot.IsWatered)
            {
                var res = await client.HelpWaterAsync(homestead.OwnerPlayerId, plotIndex);
                if (res.Success && res.Data != null)
                {
                    session.SetVisitedHomestead(res.Data);
                    session.SetStatus(LocalizationManager.Format("status.HELP_WATERED", plotIndex + 1));
                    FarmFeedbackVfx.SpawnWaterSplash(transform.position);
                    AudioSettingsManager.PlayWaterSplash();
                }
                else
                {
                    session.SetStatus(res.Error?.Message ?? LocalizationManager.Get("status.VISITOR_READONLY"));
                }
                return;
            }

            if (homestead.AllowVisitorSteal && plot.StealCount < 1)
            {
                var res = await client.StealFromHomesteadAsync(homestead.OwnerPlayerId, plotIndex);
                if (res.Success && res.Data != null)
                {
                    session.SetVisitedHomestead(res.Data);
                    var profRes = await client.GetMyProfileAsync();
                    if (profRes.Success && profRes.Data != null) session.SetProfile(profRes.Data);
                    session.SetStatus(LocalizationManager.Format("status.STOLEN", plotIndex + 1));
                    AudioSettingsManager.PlayFishCatch();
                }
                else
                {
                    session.SetStatus(res.Error?.Message ?? LocalizationManager.Get("status.VISITOR_READONLY"));
                }
                return;
            }

            session.SetStatus(LocalizationManager.Get("status.VISITOR_READONLY"));
        }

        private string PickSelectedOrOwnedSeed(GameSessionState session)
        {
            string selected = session?.SelectedFarmItemId;
            if (!string.IsNullOrEmpty(selected) &&
                GameCatalog.Crops.ContainsKey(selected) &&
                session.GetInventoryQuantity(selected) > 0)
            {
                return selected;
            }

            for (int c = 0; c < FarmMath.LegendarySeedIds.Length; c++)
            {
                if (session != null && session.GetInventoryQuantity(FarmMath.LegendarySeedIds[c]) > 0)
                {
                    return FarmMath.LegendarySeedIds[c];
                }
            }
            for (int c = 0; c < FarmMath.AllSeedIds.Length; c++)
            {
                if (session != null && session.GetInventoryQuantity(FarmMath.AllSeedIds[c]) > 0)
                {
                    return FarmMath.AllSeedIds[c];
                }
            }

            if (!string.IsNullOrEmpty(selected) && GameCatalog.Crops.ContainsKey(selected))
            {
                return selected;
            }
            return defaultSeedId;
        }

        private void UpdatePlotVisual()
        {
            var homestead = GetActiveHomestead(out _);
            var plot = FindPlot(homestead);

            if (cropVisual != null)
            {
                bool hasCrop = plot != null && !string.IsNullOrEmpty(plot.CropId);
                cropVisual.gameObject.SetActive(hasCrop);
                if (hasCrop)
                {
                    int stage = ComputeCropStage(plot);
                    string cropId = plot.CropId ?? string.Empty;
                    if (stage != _lastCropStage ||
                        !string.Equals(_lastRenderedCropId, cropId, StringComparison.Ordinal) ||
                        plot.Mutations != _lastRenderedMutations)
                    {
                        _lastCropStage = stage;
                        _lastRenderedCropId = cropId;
                        _lastRenderedMutations = plot.Mutations;
                        _bounceTimer = 0.35f;
                        ApplyCropStageVisual(stage, cropId, plot.Mutations);
                    }
                }
                else
                {
                    _lastCropStage = -1;
                    _lastRenderedCropId = string.Empty;
                    _lastRenderedMutations = CropMutationFlags.None;
                }
            }

            if (soilRenderer != null)
            {
                int wateredState = (plot != null && plot.IsWatered) ? 1 : 0;
                SoilTier soilTier = plot != null ? plot.SoilTier : SoilTier.Normal;
                if (wateredState != _lastWateredState || soilTier != _lastSoilTier)
                {
                    _lastWateredState = wateredState;
                    _lastSoilTier = soilTier;
                    Color soilColor = ResolveSoilColor(soilTier, wateredState == 1);
                    var mat = soilRenderer.material;
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", soilColor);
                    mat.color = soilColor;
                    if (mat.HasProperty("_EmissionColor"))
                    {
                        if (soilTier == SoilTier.CrystalGold)
                        {
                            mat.EnableKeyword("_EMISSION");
                            mat.SetColor("_EmissionColor", new Color(0.28f, 0.21f, 0.04f));
                        }
                        else if (soilTier == SoilTier.Fertile)
                        {
                            mat.EnableKeyword("_EMISSION");
                            mat.SetColor("_EmissionColor", new Color(0.03f, 0.09f, 0.04f));
                        }
                        else
                        {
                            mat.SetColor("_EmissionColor", Color.black);
                        }
                    }
                }
            }
        }

        private void UpdateCropJuiceAnimation()
        {
            if (cropVisual == null || !cropVisual.gameObject.activeSelf) return;

            float baseScale = (_lastRenderedMutations & CropMutationFlags.Giant) != 0 ? 1.75f : 1.0f;
            float sway = Mathf.Sin(Time.time * 2.2f + _swayPhaseOffset) * 4.5f;
            float pulse = _lastCropStage == 2 ? (1f + Mathf.Sin(Time.time * 4.2f + _swayPhaseOffset) * 0.05f) : 1f;

            float bounceY = 1f;
            float bounceXZ = 1f;
            if (_bounceTimer > 0f)
            {
                _bounceTimer = Mathf.Max(0f, _bounceTimer - Time.deltaTime);
                float k = _bounceTimer / 0.35f;
                float wave = Mathf.Sin((1f - k) * Mathf.PI * 2f) * k * 0.26f;
                bounceY = 1f + wave;
                bounceXZ = 1f - wave * 0.5f;
            }

            cropVisual.localScale = new Vector3(baseScale * pulse * bounceXZ, baseScale * pulse * bounceY, baseScale * pulse * bounceXZ);
            cropVisual.localRotation = Quaternion.Euler(sway, 0f, sway * 0.6f);
        }

        private static Color ResolveSoilColor(SoilTier tier, bool watered)
        {
            return tier switch
            {
                SoilTier.Fertile => watered ? new Color(0.16f, 0.14f, 0.08f) : new Color(0.28f, 0.24f, 0.12f),
                SoilTier.CrystalGold => watered ? new Color(0.45f, 0.32f, 0.10f) : new Color(0.62f, 0.46f, 0.16f),
                _ => watered ? new Color(0.24f, 0.16f, 0.10f) : new Color(0.42f, 0.28f, 0.18f)
            };
        }

        private static int ComputeCropStage(HomesteadPlotDto plot)
        {
            if (plot.ReadyAtUtc.HasValue && DateTime.UtcNow >= plot.ReadyAtUtc.Value)
            {
                return 2; // Ready
            }

            if (plot.PlantedAtUtc.HasValue && plot.ReadyAtUtc.HasValue)
            {
                double total = Math.Max(1.0, (plot.ReadyAtUtc.Value - plot.PlantedAtUtc.Value).TotalSeconds);
                double elapsed = Math.Max(0.0, (DateTime.UtcNow - plot.PlantedAtUtc.Value).TotalSeconds);
                if (elapsed / total >= 0.45)
                {
                    return 1; // Growing
                }
            }

            return 0; // Sprout
        }

        private void ApplyCropStageVisual(int stage, string cropId, CropMutationFlags mutations)
        {
            string baseCrop = FarmMath.GetBaseCropItemId(cropId);
            if (_cropMeshFilter != null)
            {
                if (stage == 0)
                {
                    if (_sproutMesh == null) _sproutMesh = LowPolyMeshFactory.CreateMeshByName("Mesh_Crop_Sprout");
                    _cropMeshFilter.sharedMesh = _sproutMesh;
                }
                else if (stage == 1)
                {
                    if (_growingMesh == null) _growingMesh = LowPolyMeshFactory.CreateMeshByName("Mesh_Crop_Growing");
                    _cropMeshFilter.sharedMesh = _growingMesh;
                }
                else
                {
                    string meshName = baseCrop switch
                    {
                        "crop_strawberry" => "Mesh_Crop_Strawberry",
                        "crop_carrot" => "Mesh_Crop_Carrot",
                        "crop_pumpkin" => "Mesh_Crop_Pumpkin",
                        "crop_blueberry" => "Mesh_Crop_Blueberry",
                        "crop_sunflower" => "Mesh_Crop_Sunflower",
                        "crop_jade_grape" => "Mesh_Crop_JadeGrape",
                        "crop_crystal_lotus" => "Mesh_Crop_CrystalLotus",
                        "crop_moon_orb" => "Mesh_Crop_MoonOrb",
                        "crop_phoenix_blossom" => "Mesh_Crop_PhoenixBlossom",
                        "crop_crystal_fruit" => "Mesh_Crop_CrystalFruit",
                        _ => "Mesh_Crop_Ready"
                    };
                    _readyMesh = LowPolyMeshFactory.CreateMeshByName(meshName);
                    _cropMeshFilter.sharedMesh = _readyMesh;
                }
            }

            if (_cropRenderer != null)
            {
                var mat = _cropRenderer.material;
                bool usesVertexColor = mat.HasProperty("_UseVertexColor") && mat.GetFloat("_UseVertexColor") > 0.5f;

                Color col;
                if (usesVertexColor)
                {
                    col = (stage == 2 && (baseCrop == "crop_herb" || baseCrop == "crop_fiber"))
                        ? Color.Lerp(Color.white, GetCropReadyColor(baseCrop), 0.45f)
                        : Color.white;
                }
                else
                {
                    col = stage switch
                    {
                        0 => new Color(0.36f, 0.84f, 0.34f),
                        1 => new Color(0.22f, 0.72f, 0.28f),
                        _ => GetCropReadyColor(baseCrop)
                    };
                }

                if ((mutations & CropMutationFlags.Golden) != 0) col = Color.Lerp(col, new Color(1.0f, 0.85f, 0.18f), 0.65f);
                if ((mutations & CropMutationFlags.Crystal) != 0) col = Color.Lerp(col, new Color(0.32f, 0.92f, 1.0f), 0.50f);
                if ((mutations & CropMutationFlags.Moonlit) != 0) col = Color.Lerp(col, new Color(0.75f, 0.45f, 1.0f), 0.48f);

                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                mat.color = col;

                if (mat.HasProperty("_EmissionColor"))
                {
                    Color em = Color.black;
                    if ((mutations & CropMutationFlags.Crystal) != 0) em += new Color(0.18f, 0.55f, 0.70f);
                    if ((mutations & CropMutationFlags.Golden) != 0) em += new Color(0.65f, 0.50f, 0.08f);
                    if ((mutations & CropMutationFlags.Moonlit) != 0) em += new Color(0.45f, 0.20f, 0.72f);
                    if (em.maxColorComponent > 0.01f)
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", em);
                    }
                    else
                    {
                        mat.SetColor("_EmissionColor", Color.black);
                    }
                }
            }
        }

        private static Color GetCropReadyColor(string baseCrop)
        {
            return baseCrop switch
            {
                "crop_herb" => new Color(0.38f, 0.85f, 0.80f),
                "crop_fiber" => new Color(0.76f, 0.86f, 0.44f),
                "crop_carrot" => new Color(0.95f, 0.52f, 0.16f),
                "crop_strawberry" => new Color(0.94f, 0.24f, 0.32f),
                "crop_pumpkin" => new Color(0.92f, 0.46f, 0.10f),
                "crop_blueberry" => new Color(0.32f, 0.56f, 0.96f),
                "crop_sunflower" => new Color(1.0f, 0.86f, 0.16f),
                "crop_jade_grape" => new Color(0.36f, 0.88f, 0.56f),
                "crop_crystal_lotus" => new Color(0.48f, 0.88f, 1.0f),
                "crop_moon_orb" => new Color(0.76f, 0.62f, 1.0f),
                "crop_phoenix_blossom" => new Color(1.0f, 0.40f, 0.16f),
                "crop_crystal_fruit" => new Color(0.28f, 0.96f, 0.86f),
                _ => new Color(0.95f, 0.82f, 0.22f)
            };
        }
    }
}

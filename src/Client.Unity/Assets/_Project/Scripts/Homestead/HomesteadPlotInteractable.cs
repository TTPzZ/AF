using System;
using System.Linq;
using System.Threading.Tasks;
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
        private int _lastWateredState = -1;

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
        }

        private void Update()
        {
            UpdatePlotVisual();
        }

        public void Interact(GameObject interactor)
        {
            _ = InteractAsync();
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

            if (plot == null || string.IsNullOrEmpty(plot.CropId))
            {
                string seedId = PickSelectedOrOwnedSeed(session);
                return $"{LocalizationManager.Format("prompt.plot_plant_seed", LocalizationManager.GetItemName(seedId), plotIndex + 1)} [E]";
            }

            string cropName = LocalizationManager.GetItemName(plot.CropId);
            if (isVisitor)
            {
                if (!plot.IsWatered)
                {
                    return $"{LocalizationManager.Format("prompt.plot_visitor_water", cropName)} [E]";
                }
                if (homestead.AllowVisitorSteal && plot.StealCount < 1)
                {
                    return $"{LocalizationManager.Format("prompt.plot_visitor_steal", cropName)} [E]";
                }
                return $"{LocalizationManager.Format("prompt.plot_watered", cropName, 0)} [E]";
            }

            bool ready = plot.ReadyAtUtc.HasValue && DateTime.UtcNow >= plot.ReadyAtUtc.Value;
            if (ready)
            {
                return $"{LocalizationManager.Format("prompt.plot_ready", cropName)} [E]";
            }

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
                return $"{LocalizationManager.Format("prompt.plot_fertilize", LocalizationManager.GetItemName(selectedId), cropName, secsLeft)} [E]";
            }

            return plot.IsWatered
                ? $"{LocalizationManager.Format("prompt.plot_watered", cropName, secsLeft)} [E]"
                : $"{LocalizationManager.Format("prompt.plot_growing", cropName, secsLeft)} [E]";
        }

        private async Task InteractAsync()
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

                await HandleOwnerOnlineAsync(client, session, plot);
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
            HandleOwnerOffline(session, offlinePlot);
        }

        private async Task HandleOwnerOnlineAsync(BackendRestClient client, GameSessionState session, HomesteadPlotDto plot)
        {
            if (string.IsNullOrEmpty(plot.CropId))
            {
                string seedToPlant = PickSelectedOrOwnedSeed(session);
                var res = await client.PlantCropAsync(plotIndex, seedToPlant);
                if (res.Success && res.Data != null)
                {
                    session.SetMyHomestead(res.Data);
                    var profRes = await client.GetMyProfileAsync();
                    if (profRes.Success && profRes.Data != null) session.SetProfile(profRes.Data);
                    session.SetStatus(LocalizationManager.Format("status.PLANTED", plotIndex + 1));
                    AudioSettingsManager.PlayPlantSeed();
                }
                else
                {
                    session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
                }
                return;
            }

            if (plot.ReadyAtUtc.HasValue && DateTime.UtcNow >= plot.ReadyAtUtc.Value)
            {
                bool wasEnded = session.MyHomestead?.FarmProgress?.FarmEndingCompleted ?? false;
                var res = await client.HarvestPlotAsync(plotIndex);
                if (res.Success && res.Data != null)
                {
                    session.SetMyHomestead(res.Data);
                    var profRes = await client.GetMyProfileAsync();
                    if (profRes.Success && profRes.Data != null) session.SetProfile(profRes.Data);
                    EmitHarvestFeedback(session, res.Data.LastHarvestedItemId, res.Data.LastHarvestedQuantity, res.Data.LastHarvestedQuality);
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

            string selectedId = session.SelectedFarmItemId;
            if (string.IsNullOrEmpty(plot.FertilizerId) &&
                !string.IsNullOrEmpty(selectedId) &&
                GameCatalog.Items.TryGetValue(selectedId, out var fertDef) &&
                fertDef.Category == ItemCategory.Fertilizer &&
                session.GetInventoryQuantity(selectedId) > 0)
            {
                var fertRes = await client.FertilizePlotAsync(plotIndex, selectedId);
                if (fertRes.Success && fertRes.Data != null)
                {
                    session.SetMyHomestead(fertRes.Data);
                    var profRes = await client.GetMyProfileAsync();
                    if (profRes.Success && profRes.Data != null) session.SetProfile(profRes.Data);
                    session.SetStatus(LocalizationManager.Format("status.FERTILIZED", LocalizationManager.GetItemName(selectedId), plotIndex + 1));
                    AudioSettingsManager.PlayPlantSeed();
                }
                else
                {
                    session.SetStatus(fertRes.Error?.Message ?? LocalizationManager.GetErrorMessage(fertRes.Error?.Code));
                }
                return;
            }

            if (!plot.IsWatered)
            {
                var res = await client.WaterPlotAsync(plotIndex);
                if (res.Success && res.Data != null)
                {
                    session.SetMyHomestead(res.Data);
                    session.SetStatus(LocalizationManager.Format("status.WATERED", plotIndex + 1));
                    FarmFeedbackVfx.SpawnWaterSplash(transform.position);
                    AudioSettingsManager.PlayWaterSplash();
                }
                return;
            }

            double secs = plot.ReadyAtUtc.HasValue ? Math.Max(0, (plot.ReadyAtUtc.Value - DateTime.UtcNow).TotalSeconds) : 0;
            string cropName = LocalizationManager.GetItemName(plot.CropId);
            session.SetStatus(LocalizationManager.Format("prompt.plot_watered", cropName, $"{secs:0}"));
        }

        private void HandleOwnerOffline(GameSessionState session, HomesteadPlotDto plot)
        {
            if (string.IsNullOrEmpty(plot.CropId))
            {
                string seedToPlant = PickSelectedOrOwnedSeed(session);
                if (session.PlantOffline(plotIndex, seedToPlant, out string err))
                {
                    session.SetStatus(LocalizationManager.Format("status.PLANTED", plotIndex + 1));
                    AudioSettingsManager.PlayPlantSeed();
                }
                else
                {
                    session.SetStatus(LocalizationManager.GetErrorMessage(err));
                }
                return;
            }

            if (plot.ReadyAtUtc.HasValue && DateTime.UtcNow >= plot.ReadyAtUtc.Value)
            {
                if (session.HarvestOffline(plotIndex, out string itemId, out int qty, out CropQuality q))
                {
                    EmitHarvestFeedback(session, itemId, qty, q);
                }
                return;
            }

            string selectedId = session.SelectedFarmItemId;
            if (string.IsNullOrEmpty(plot.FertilizerId) &&
                !string.IsNullOrEmpty(selectedId) &&
                GameCatalog.Items.TryGetValue(selectedId, out var fertDef) &&
                fertDef.Category == ItemCategory.Fertilizer &&
                session.GetInventoryQuantity(selectedId) > 0)
            {
                if (session.FertilizeOffline(plotIndex, selectedId, out string err))
                {
                    session.SetStatus(LocalizationManager.Format("status.FERTILIZED", LocalizationManager.GetItemName(selectedId), plotIndex + 1));
                    AudioSettingsManager.PlayPlantSeed();
                }
                else
                {
                    session.SetStatus(LocalizationManager.GetErrorMessage(err));
                }
                return;
            }

            if (!plot.IsWatered)
            {
                if (session.WaterOffline(plotIndex))
                {
                    session.SetStatus(LocalizationManager.Format("status.WATERED", plotIndex + 1));
                    FarmFeedbackVfx.SpawnWaterSplash(transform.position);
                    AudioSettingsManager.PlayWaterSplash();
                }
                return;
            }

            double secs = plot.ReadyAtUtc.HasValue ? Math.Max(0, (plot.ReadyAtUtc.Value - DateTime.UtcNow).TotalSeconds) : 0;
            string cropName = LocalizationManager.GetItemName(plot.CropId);
            session.SetStatus(LocalizationManager.Format("prompt.plot_watered", cropName, $"{secs:0}"));
        }

        private void EmitHarvestFeedback(GameSessionState session, string harvestedItemId, int qty, CropQuality quality)
        {
            bool isGold = quality == CropQuality.Gold;
            Color col = GetCropReadyColor(FarmMath.GetBaseCropItemId(harvestedItemId));
            FarmFeedbackVfx.SpawnHarvestBurst(transform.position, col, isGold);
            AudioSettingsManager.PlayHarvestPop(isGold);

            if (string.IsNullOrEmpty(harvestedItemId))
            {
                session.SetStatus(LocalizationManager.Format("status.HARVESTED", plotIndex + 1));
                return;
            }

            string qualityLabel = quality == CropQuality.Gold
                ? LocalizationManager.Get("ui.crop_quality_gold")
                : (quality == CropQuality.Silver ? LocalizationManager.Get("ui.crop_quality_silver") : LocalizationManager.Get("quality.Common"));
            string msg = LocalizationManager.Format(
                "status.HARVESTED_QUALITY",
                LocalizationManager.GetItemName(FarmMath.GetBaseCropItemId(harvestedItemId)),
                Mathf.Max(1, qty),
                qualityLabel,
                20);
            session.SetStatus(msg);
            session.PushToast(msg);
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
                    AudioSettingsManager.PlayClick();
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
                    if (stage != _lastCropStage || !string.Equals(_lastRenderedCropId, cropId, StringComparison.Ordinal))
                    {
                        _lastCropStage = stage;
                        _lastRenderedCropId = cropId;
                        _readyMesh = null;
                        ApplyCropStageVisual(stage, cropId);
                    }
                }
                else
                {
                    _lastCropStage = -1;
                    _lastRenderedCropId = string.Empty;
                }
            }

            if (soilRenderer != null)
            {
                int wateredState = (plot != null && plot.IsWatered) ? 1 : 0;
                if (wateredState != _lastWateredState)
                {
                    _lastWateredState = wateredState;
                    Color soilColor = wateredState == 1
                        ? new Color(0.24f, 0.16f, 0.10f)
                        : new Color(0.42f, 0.28f, 0.18f);
                    var mat = soilRenderer.material;
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", soilColor);
                    mat.color = soilColor;
                }
            }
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

        private void ApplyCropStageVisual(int stage, string cropId)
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
                        "crop_sunflower" => "Mesh_Crop_Sunflower",
                        _ => "Mesh_Crop_Ready"
                    };
                    _readyMesh = LowPolyMeshFactory.CreateMeshByName(meshName);
                    _cropMeshFilter.sharedMesh = _readyMesh;
                }
            }

            if (_cropRenderer != null)
            {
                Color col = stage switch
                {
                    0 => new Color(0.36f, 0.84f, 0.34f),
                    1 => new Color(0.22f, 0.72f, 0.28f),
                    _ => GetCropReadyColor(baseCrop)
                };
                var mat = _cropRenderer.material;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                mat.color = col;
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
                "crop_sunflower" => new Color(1.0f, 0.86f, 0.16f),
                _ => new Color(0.95f, 0.82f, 0.22f)
            };
        }
    }
}

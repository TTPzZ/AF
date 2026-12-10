using System;
using System.Linq;
using System.Threading.Tasks;
using AF.Client.Core;
using AF.Client.Network;
using AF.Client.Visuals;
using AF.Shared.Dtos;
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
            var homestead = GetActiveHomestead(out bool isVisitor);
            var plot = FindPlot(homestead);

            if (plot == null || string.IsNullOrEmpty(plot.CropId))
            {
                return $"{LocalizationManager.Format("prompt.plot_empty", plotIndex + 1)} [E]";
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

            return plot.IsWatered
                ? $"{LocalizationManager.Format("prompt.plot_watered", cropName, secsLeft)} [E]"
                : $"{LocalizationManager.Format("prompt.plot_growing", cropName, secsLeft)} [E]";
        }

        private async Task InteractAsync()
        {
            var session = GameSessionState.Instance;
            if (!session.IsAuthenticated)
            {
                session.SetStatus(LocalizationManager.Get("ui.not_logged_in"));
                return;
            }

            var client = new BackendRestClient(session.BackendBaseUrl);
            client.SetAuthToken(session.JwtToken);

            var homestead = GetActiveHomestead(out bool isVisitor);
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

            if (string.IsNullOrEmpty(plot.CropId))
            {
                string seedToPlant = PickOwnedSeedOrDefault(session);
                var res = await client.PlantCropAsync(plotIndex, seedToPlant);
                if (res.Success && res.Data != null)
                {
                    session.SetMyHomestead(res.Data);
                    session.SetStatus(LocalizationManager.Format("status.PLANTED", plotIndex + 1));
                    AudioSettingsManager.PlayClick();
                }
                else
                {
                    session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
                }
            }
            else if (plot.ReadyAtUtc.HasValue && DateTime.UtcNow >= plot.ReadyAtUtc.Value)
            {
                var res = await client.HarvestPlotAsync(plotIndex);
                if (res.Success && res.Data != null)
                {
                    session.SetMyHomestead(res.Data);
                    var profRes = await client.GetMyProfileAsync();
                    if (profRes.Success && profRes.Data != null) session.SetProfile(profRes.Data);
                    session.SetStatus(LocalizationManager.Format("status.HARVESTED", plotIndex + 1));
                    AudioSettingsManager.PlayCraftSuccess();
                }
                else
                {
                    session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
                }
            }
            else if (!plot.IsWatered)
            {
                var res = await client.WaterPlotAsync(plotIndex);
                if (res.Success && res.Data != null)
                {
                    session.SetMyHomestead(res.Data);
                    session.SetStatus(LocalizationManager.Format("status.WATERED", plotIndex + 1));
                    AudioSettingsManager.PlayClick();
                }
            }
            else
            {
                double secs = plot.ReadyAtUtc.HasValue ? Math.Max(0, (plot.ReadyAtUtc.Value - DateTime.UtcNow).TotalSeconds) : 0;
                string cropName = LocalizationManager.GetItemName(plot.CropId);
                session.SetStatus(LocalizationManager.Format("prompt.plot_watered", cropName, $"{secs:0}"));
            }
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

        private string PickOwnedSeedOrDefault(GameSessionState session)
        {
            string[] candidates = { "seed_wheat", "seed_herb", "seed_fiber" };
            var inv = session.Profile?.Inventory;
            if (inv != null)
            {
                for (int c = 0; c < candidates.Length; c++)
                {
                    for (int i = 0; i < inv.Count; i++)
                    {
                        if (inv[i].ItemId == candidates[c] && inv[i].Quantity > 0)
                        {
                            return candidates[c];
                        }
                    }
                }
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
                    if (stage != _lastCropStage)
                    {
                        _lastCropStage = stage;
                        ApplyCropStageVisual(stage);
                    }
                }
                else
                {
                    _lastCropStage = -1;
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

        private void ApplyCropStageVisual(int stage)
        {
            if (_cropMeshFilter != null)
            {
                if (stage == 0)
                {
                    _sproutMesh ??= LowPolyMeshFactory.CreateMeshByName("Mesh_Crop_Sprout");
                    _cropMeshFilter.sharedMesh = _sproutMesh;
                }
                else if (stage == 1)
                {
                    _growingMesh ??= LowPolyMeshFactory.CreateMeshByName("Mesh_Crop_Growing");
                    _cropMeshFilter.sharedMesh = _growingMesh;
                }
                else
                {
                    _readyMesh ??= LowPolyMeshFactory.CreateMeshByName("Mesh_Crop_Ready");
                    _cropMeshFilter.sharedMesh = _readyMesh;
                }
            }

            if (_cropRenderer != null)
            {
                Color col = stage switch
                {
                    0 => new Color(0.36f, 0.84f, 0.34f),
                    1 => new Color(0.22f, 0.72f, 0.28f),
                    _ => new Color(0.95f, 0.82f, 0.22f)
                };
                var mat = _cropRenderer.material;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                mat.color = col;
            }
        }
    }
}

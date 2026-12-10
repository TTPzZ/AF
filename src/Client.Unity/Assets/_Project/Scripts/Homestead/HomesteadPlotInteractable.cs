using System;
using System.Threading.Tasks;
using AF.Client.Core;
using AF.Client.Network;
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

        private Renderer _cropRenderer;

        public string InteractionPrompt => $"Plot #{plotIndex + 1} (Plant/Water/Harvest) [E]";

        private void Awake()
        {
            if (soilRenderer == null) soilRenderer = GetComponent<Renderer>();
            if (cropVisual == null) cropVisual = transform.Find("CropVisual");
            if (cropVisual != null) _cropRenderer = cropVisual.GetComponent<Renderer>();
        }

        private void Update()
        {
            UpdatePlotVisual();
        }

        public void Interact(GameObject interactor)
        {
            _ = InteractAsync();
        }

        private async Task InteractAsync()
        {
            var session = GameSessionState.Instance;
            if (!session.IsAuthenticated)
            {
                session.SetStatus("Sign in via Backend Terminal [Tab] to persist Homestead plots.");
                return;
            }

            var client = new BackendRestClient(session.BackendBaseUrl);
            client.SetAuthToken(session.JwtToken);

            var homestead = session.MyHomestead;
            if (homestead == null)
            {
                var loadRes = await client.GetMyHomesteadAsync();
                if (loadRes.Success)
                {
                    homestead = loadRes.Data;
                    session.MyHomestead = homestead;
                }
            }

            if (homestead == null || plotIndex < 0 || plotIndex >= homestead.Plots.Count)
            {
                return;
            }

            var plot = homestead.Plots[plotIndex];
            if (string.IsNullOrEmpty(plot.CropId))
            {
                var res = await client.PlantCropAsync(plotIndex, defaultSeedId);
                if (res.Success)
                {
                    session.MyHomestead = res.Data;
                    session.SetStatus($"Planted {defaultSeedId} on Plot #{plotIndex + 1}");
                }
                else
                {
                    session.SetStatus(res.Error?.Message ?? "Plant failed");
                }
            }
            else if (plot.ReadyAtUtc.HasValue && DateTime.UtcNow >= plot.ReadyAtUtc.Value)
            {
                var res = await client.HarvestPlotAsync(plotIndex);
                if (res.Success)
                {
                    session.MyHomestead = res.Data;
                    var profRes = await client.GetMyProfileAsync();
                    if (profRes.Success) session.SetProfile(profRes.Data);
                    session.SetStatus($"Harvested Plot #{plotIndex + 1}!");
                }
                else
                {
                    session.SetStatus(res.Error?.Message ?? "Harvest failed");
                }
            }
            else if (!plot.IsWatered)
            {
                var res = await client.WaterPlotAsync(plotIndex);
                if (res.Success)
                {
                    session.MyHomestead = res.Data;
                    session.SetStatus($"Watered Plot #{plotIndex + 1} (2x growth speed!)");
                }
            }
            else
            {
                double secs = plot.ReadyAtUtc.HasValue ? Math.Max(0, (plot.ReadyAtUtc.Value - DateTime.UtcNow).TotalSeconds) : 0;
                session.SetStatus($"Plot #{plotIndex + 1} growing ({secs:0}s left)");
            }
        }

        private void UpdatePlotVisual()
        {
            HomesteadPlotDto plot = null;
            var plots = GameSessionState.Instance.MyHomestead?.Plots;
            if (plots != null && plotIndex >= 0 && plotIndex < plots.Count)
            {
                plot = plots[plotIndex];
            }

            if (cropVisual != null)
            {
                bool hasCrop = plot != null && !string.IsNullOrEmpty(plot.CropId);
                cropVisual.gameObject.SetActive(hasCrop);
                if (hasCrop)
                {
                    bool ready = plot.ReadyAtUtc.HasValue && DateTime.UtcNow >= plot.ReadyAtUtc.Value;
                    cropVisual.localScale = ready ? new Vector3(0.75f, 1.1f, 0.75f) : new Vector3(0.45f, 0.55f, 0.45f);
                    if (_cropRenderer != null)
                    {
                        _cropRenderer.material.color = ready
                            ? new Color(0.95f, 0.85f, 0.2f)
                            : new Color(0.25f, 0.8f, 0.3f);
                    }
                }
            }

            if (soilRenderer != null)
            {
                bool watered = plot != null && plot.IsWatered;
                soilRenderer.material.color = watered
                    ? new Color(0.24f, 0.16f, 0.10f)
                    : new Color(0.42f, 0.28f, 0.18f);
            }
        }
    }
}

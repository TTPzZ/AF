using System.Collections.Generic;
using AF.Client.Core;
using AF.Client.UI;
using AF.Client.Visuals;
using AF.Shared.Catalog;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class TrophyAquariumController : MonoBehaviour
    {
        public static TrophyAquariumController Instance { get; private set; }

        private sealed class SwimmingFishVisual
        {
            public GameObject Root;
            public Material Mat;
            public float Phase;
            public float Speed;
            public float RadiusX;
            public float RadiusZ;
            public float BaseY;
        }

        private readonly List<SwimmingFishVisual> _fishVisuals = new List<SwimmingFishVisual>();

        public int ActiveDisplayedCount => _fishVisuals.Count;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            if (GameSessionState.Instance != null)
            {
                GameSessionState.Instance.ProfileUpdated += RefreshAquariumVisuals;
            }
            RefreshAquariumVisuals();
        }

        private void OnDisable()
        {
            if (GameSessionState.Instance != null)
            {
                GameSessionState.Instance.ProfileUpdated -= RefreshAquariumVisuals;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            ClearVisuals();
        }

        private void Update()
        {
            for (int i = 0; i < _fishVisuals.Count; i++)
            {
                var v = _fishVisuals[i];
                if (v.Root == null) continue;
                float t = Time.time * v.Speed + v.Phase;
                float x = Mathf.Sin(t) * v.RadiusX;
                float z = Mathf.Sin(t * 2f) * v.RadiusZ * 0.65f;
                float dx = Mathf.Cos(t) * v.Speed * v.RadiusX;
                float dz = Mathf.Cos(t * 2f) * 2f * v.Speed * v.RadiusZ * 0.65f;
                float y = v.BaseY + Mathf.Sin(t * 2.5f) * 0.04f;

                v.Root.transform.localPosition = new Vector3(x, y, z);
                if (dx * dx + dz * dz > 0.0001f)
                {
                    float yaw = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
                    float tailWiggle = Mathf.Sin(Time.time * 8f + v.Phase) * 8f;
                    v.Root.transform.localRotation = Quaternion.Euler(0f, yaw + tailWiggle, 0f);
                }
            }
        }

        public void RefreshAquariumVisuals()
        {
            ClearVisuals();

            var fp = GameSessionState.Instance?.Profile?.FishingProgress;
            if (fp == null || fp.CaughtFish == null) return;

            int idx = 0;
            for (int i = 0; i < fp.CaughtFish.Count && idx < 6; i++)
            {
                var fish = fp.CaughtFish[i];
                if (fish == null || !fish.IsInAquarium) continue;

                GameCatalog.FishSpecies.TryGetValue(fish.SpeciesId, out var spec);
                FishRarity rarity = spec != null ? spec.Rarity : FishRarity.Common;
                string meshName = rarity switch
                {
                    FishRarity.Legendary => "Mesh_Fish_Legendary",
                    FishRarity.Epic or FishRarity.Rare => "Mesh_Fish_Rare",
                    _ => "Mesh_Fish_Common"
                };

                var go = new GameObject($"AquariumFish_{idx}_{fish.SpeciesId}");
                go.transform.SetParent(transform, false);

                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = LowPolyMeshFactory.CreateMeshByName(meshName);
                var mr = go.AddComponent<MeshRenderer>();

                Color c = rarity switch
                {
                    FishRarity.Legendary => new Color(0.95f, 0.42f, 0.92f),
                    FishRarity.Epic => new Color(0.98f, 0.78f, 0.20f),
                    FishRarity.Rare => new Color(0.24f, 0.82f, 0.95f),
                    _ => new Color(0.55f, 0.78f, 0.92f)
                };
                if ((fish.Mutations & FishMutationFlags.Golden) != 0) c = new Color(1.0f, 0.86f, 0.22f);
                else if ((fish.Mutations & FishMutationFlags.Crystal) != 0) c = new Color(0.45f, 0.96f, 1.0f);
                else if ((fish.Mutations & FishMutationFlags.Moonlit) != 0) c = new Color(0.72f, 0.46f, 1.0f);

                Shader sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) sh = Shader.Find("Standard");
                var mat = new Material(sh);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                mat.color = c;
                mr.sharedMaterial = mat;

                float scale = 0.72f + (int)rarity * 0.14f;
                if ((fish.Mutations & FishMutationFlags.Giant) != 0) scale *= 1.32f;
                go.transform.localScale = Vector3.one * scale;

                _fishVisuals.Add(new SwimmingFishVisual
                {
                    Root = go,
                    Mat = mat,
                    Phase = idx * 1.15f,
                    Speed = 0.75f + (idx % 3) * 0.18f,
                    RadiusX = 1.1f + (idx % 2) * 0.35f,
                    RadiusZ = 0.95f + ((idx + 1) % 2) * 0.30f,
                    BaseY = 0.16f + (idx % 3) * 0.05f
                });
                idx++;
            }
        }

        private void ClearVisuals()
        {
            for (int i = 0; i < _fishVisuals.Count; i++)
            {
                if (_fishVisuals[i].Root != null)
                {
                    Destroy(_fishVisuals[i].Root);
                }
                if (_fishVisuals[i].Mat != null)
                {
                    Destroy(_fishVisuals[i].Mat);
                }
            }
            _fishVisuals.Clear();
        }
    }

    public class TrophyAquariumInteractable : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => $"{LocalizationManager.Get("prompt.aquarium")}";

        public void Interact(GameObject interactor)
        {
            if (FishingHubModalUI.Instance != null)
            {
                FishingHubModalUI.Instance.OpenTab(FishingHubTab.Aquarium);
            }
        }
    }
}

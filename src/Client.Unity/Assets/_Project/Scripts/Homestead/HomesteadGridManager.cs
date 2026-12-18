using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AF.Client.Core;
using AF.Client.Network;
using AF.Client.Visuals;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Math;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class HomesteadGridManager : MonoBehaviour
    {
        public static HomesteadGridManager Instance { get; private set; }

        private readonly Dictionary<Guid, GameObject> _spawnedStructures = new Dictionary<Guid, GameObject>();
        private readonly Dictionary<string, Mesh> _meshCache = new Dictionary<string, Mesh>(StringComparer.Ordinal);
        private readonly Dictionary<string, Material> _materialCache = new Dictionary<string, Material>(StringComparer.Ordinal);

        private Transform _structuresRoot;
        private Transform _gridBoundaryRoot;
        private bool _initialLoadStarted;

        public HomesteadDto ActiveHomestead
        {
            get
            {
                var session = GameSessionState.Instance;
                return session.VisitedHomestead ?? session.MyHomestead;
            }
        }

        public bool IsVisitorMode
        {
            get
            {
                var session = GameSessionState.Instance;
                if (session.VisitedHomestead == null) return false;
                Guid myId = session.Profile != null ? session.Profile.Id : Guid.Empty;
                return session.VisitedHomestead.OwnerPlayerId != myId;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            EnsureRoots();
            BuildGridBoundaryVisual();
        }

        private void OnEnable()
        {
            var session = GameSessionState.Instance;
            session.HomesteadUpdated += RebuildFromSession;
            session.ProfileUpdated += OnProfileUpdated;
            LocalizationManager.LanguageChanged += OnLanguageChanged;
        }

        private void OnDisable()
        {
            if (GameSessionState.Instance != null)
            {
                GameSessionState.Instance.HomesteadUpdated -= RebuildFromSession;
                GameSessionState.Instance.ProfileUpdated -= OnProfileUpdated;
            }
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
        }

        private void Start()
        {
            _ = EnsureInitialHomesteadLoadedAsync();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnProfileUpdated()
        {
            var session = GameSessionState.Instance;
            if (session.IsAuthenticated && session.MyHomestead == null && !_initialLoadStarted)
            {
                _ = EnsureInitialHomesteadLoadedAsync();
            }
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            // Prompts resolve dynamically; no full rebuild needed unless labels exist.
        }

        public async Task EnsureInitialHomesteadLoadedAsync()
        {
            var session = GameSessionState.Instance;
            if (session.VisitedHomestead != null)
            {
                RebuildFromSession();
                return;
            }

            if (session.IsAuthenticated)
            {
                if (session.MyHomestead != null)
                {
                    RebuildFromSession();
                    return;
                }

                _initialLoadStarted = true;
                var client = new BackendRestClient(session.BackendBaseUrl);
                client.SetAuthToken(session.JwtToken);
                var res = await client.GetMyHomesteadAsync();
                if (res.Success && res.Data != null)
                {
                    session.SetMyHomestead(res.Data);
                    return;
                }
            }

            if (session.MyHomestead == null)
            {
                session.EnsureOfflineStarterHomestead();
            }
            else
            {
                RebuildFromSession();
            }
        }

        public void RebuildFromSession()
        {
            EnsureRoots();

            foreach (var kvp in _spawnedStructures)
            {
                if (kvp.Value != null)
                {
                    Destroy(kvp.Value);
                }
            }
            _spawnedStructures.Clear();

            var homestead = ActiveHomestead;
            if (homestead == null || homestead.Structures == null) return;

            for (int i = 0; i < homestead.Structures.Count; i++)
            {
                var s = homestead.Structures[i];
                if (s == null) continue;
                SpawnStructureVisual(s);
            }

            if (HomesteadAtmosphereController.Instance != null)
            {
                HomesteadAtmosphereController.Instance.RefreshStationAtmosphereFx();
            }
        }

        public HomesteadStructureDto FindStructureAtCell(int gridX, int gridY)
        {
            var homestead = ActiveHomestead;
            if (homestead?.Structures == null) return null;
            for (int i = 0; i < homestead.Structures.Count; i++)
            {
                var s = homestead.Structures[i];
                if (s != null && s.GridX == gridX && s.GridY == gridY)
                {
                    return s;
                }
            }
            return null;
        }

        public bool IsCellOccupied(int gridX, int gridY, Guid? ignoreStructureId = null)
        {
            var homestead = ActiveHomestead;
            if (homestead?.Structures == null) return false;
            for (int i = 0; i < homestead.Structures.Count; i++)
            {
                var s = homestead.Structures[i];
                if (s == null) continue;
                if (ignoreStructureId.HasValue && s.Id == ignoreStructureId.Value) continue;
                if (s.GridX == gridX && s.GridY == gridY) return true;
            }
            return false;
        }

        public Mesh GetMesh(string meshName)
        {
            if (_meshCache.TryGetValue(meshName, out var cached) && cached != null)
            {
                return cached;
            }

            Mesh created = LowPolyMeshFactory.CreateMeshByName(meshName);
            _meshCache[meshName] = created;
            return created;
        }

        public Material GetCozyVertexMaterial()
        {
            return AFHomesteadModelRegistry.GetCozyVertexPropMaterial();
        }

        public Material GetMaterial(string key, Color color, bool emissive = false)
        {
            if (_materialCache.TryGetValue(key, out var mat) && mat != null)
            {
                return mat;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            mat.name = key;
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }
            mat.color = color;
            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", 0.2f);
            }
            if (emissive && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 2.0f);
            }
            _materialCache[key] = mat;
            return mat;
        }

        private void EnsureRoots()
        {
            if (_structuresRoot == null)
            {
                var existing = transform.Find("HomesteadStructuresRoot");
                if (existing != null)
                {
                    _structuresRoot = existing;
                }
                else
                {
                    var go = new GameObject("HomesteadStructuresRoot");
                    go.transform.SetParent(transform, false);
                    _structuresRoot = go.transform;
                }
            }

            if (_gridBoundaryRoot == null)
            {
                var existing = transform.Find("HomesteadGridBoundary");
                if (existing != null)
                {
                    _gridBoundaryRoot = existing;
                }
                else
                {
                    var go = new GameObject("HomesteadGridBoundary");
                    go.transform.SetParent(transform, false);
                    _gridBoundaryRoot = go.transform;
                }
            }
        }

        private void BuildGridBoundaryVisual()
        {
            if (_gridBoundaryRoot == null || _gridBoundaryRoot.childCount > 0) return;

            float halfWidth = HomesteadGridMath.GridWidth * HomesteadGridMath.CellSize * 0.5f;
            float halfHeight = HomesteadGridMath.GridHeight * HomesteadGridMath.CellSize * 0.5f;
            var curbMat = GetMaterial("GridBorder", new Color(0.56f, 0.52f, 0.46f));
            var postMat = GetMaterial("GridBorderPost", new Color(0.46f, 0.29f, 0.17f));

            const float gapHalf = 2.30f;
            float segLenX = (halfWidth + 0.10f) - gapHalf;
            float segCenterX = gapHalf + segLenX * 0.5f;
            float segLenZ = (halfHeight + 0.10f) - gapHalf;
            float segCenterZ = gapHalf + segLenZ * 0.5f;

            CreateBoundaryStrip("BorderNorth_W", new Vector3(-segCenterX, 0.04f, halfHeight), new Vector3(segLenX, 0.08f, 0.18f), curbMat);
            CreateBoundaryStrip("BorderNorth_E", new Vector3(segCenterX, 0.04f, halfHeight), new Vector3(segLenX, 0.08f, 0.18f), curbMat);
            CreateBoundaryStrip("BorderSouth_W", new Vector3(-segCenterX, 0.04f, -halfHeight), new Vector3(segLenX, 0.08f, 0.18f), curbMat);
            CreateBoundaryStrip("BorderSouth_E", new Vector3(segCenterX, 0.04f, -halfHeight), new Vector3(segLenX, 0.08f, 0.18f), curbMat);

            CreateBoundaryStrip("BorderEast_S", new Vector3(halfWidth, 0.04f, -segCenterZ), new Vector3(0.18f, 0.08f, segLenZ), curbMat);
            CreateBoundaryStrip("BorderEast_N", new Vector3(halfWidth, 0.04f, segCenterZ), new Vector3(0.18f, 0.08f, segLenZ), curbMat);
            CreateBoundaryStrip("BorderWest_S", new Vector3(-halfWidth, 0.04f, -segCenterZ), new Vector3(0.18f, 0.08f, segLenZ), curbMat);
            CreateBoundaryStrip("BorderWest_N", new Vector3(-halfWidth, 0.04f, segCenterZ), new Vector3(0.18f, 0.08f, segLenZ), curbMat);

            // Corner & road-gateway timber posts (visual only, no colliders)
            CreateBoundaryStrip("CornerPost_NW", new Vector3(-halfWidth, 0.30f, halfHeight), new Vector3(0.26f, 0.60f, 0.26f), postMat);
            CreateBoundaryStrip("CornerPost_NE", new Vector3(halfWidth, 0.30f, halfHeight), new Vector3(0.26f, 0.60f, 0.26f), postMat);
            CreateBoundaryStrip("CornerPost_SW", new Vector3(-halfWidth, 0.30f, -halfHeight), new Vector3(0.26f, 0.60f, 0.26f), postMat);
            CreateBoundaryStrip("CornerPost_SE", new Vector3(halfWidth, 0.30f, -halfHeight), new Vector3(0.26f, 0.60f, 0.26f), postMat);

            CreateBoundaryStrip("GatePost_N_W", new Vector3(-gapHalf, 0.26f, halfHeight), new Vector3(0.22f, 0.52f, 0.22f), postMat);
            CreateBoundaryStrip("GatePost_N_E", new Vector3(gapHalf, 0.26f, halfHeight), new Vector3(0.22f, 0.52f, 0.22f), postMat);
            CreateBoundaryStrip("GatePost_S_W", new Vector3(-gapHalf, 0.26f, -halfHeight), new Vector3(0.22f, 0.52f, 0.22f), postMat);
            CreateBoundaryStrip("GatePost_S_E", new Vector3(gapHalf, 0.26f, -halfHeight), new Vector3(0.22f, 0.52f, 0.22f), postMat);
            CreateBoundaryStrip("GatePost_E_S", new Vector3(halfWidth, 0.26f, -gapHalf), new Vector3(0.22f, 0.52f, 0.22f), postMat);
            CreateBoundaryStrip("GatePost_E_N", new Vector3(halfWidth, 0.26f, gapHalf), new Vector3(0.22f, 0.52f, 0.22f), postMat);
            CreateBoundaryStrip("GatePost_W_S", new Vector3(-halfWidth, 0.26f, -gapHalf), new Vector3(0.22f, 0.52f, 0.22f), postMat);
            CreateBoundaryStrip("GatePost_W_N", new Vector3(-halfWidth, 0.26f, gapHalf), new Vector3(0.22f, 0.52f, 0.22f), postMat);
        }

        private void CreateBoundaryStrip(string stripName, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = stripName;
            go.transform.SetParent(_gridBoundaryRoot, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }

        private void SpawnStructureVisual(HomesteadStructureDto s)
        {
            var (worldX, worldZ) = HomesteadGridMath.GridToWorldCenter(s.GridX, s.GridY);
            int rotDeg = HomesteadGridMath.NormalizeRotation(s.RotationDegrees);

            var root = new GameObject($"Struct_{s.StructureType}_{s.GridX}_{s.GridY}");
            root.transform.SetParent(_structuresRoot, false);
            root.transform.position = new Vector3(worldX, 0f, worldZ);
            root.transform.rotation = Quaternion.Euler(0f, rotDeg, 0f);

            var marker = root.AddComponent<HomesteadStructureMarker>();
            marker.StructureId = s.Id;
            marker.StructureType = s.StructureType;
            marker.GridX = s.GridX;
            marker.GridY = s.GridY;
            marker.RotationDegrees = rotDeg;
            marker.LinkedPlotIndex = s.LinkedPlotIndex;

            var mf = root.AddComponent<MeshFilter>();
            var mr = root.AddComponent<MeshRenderer>();
            var col = root.AddComponent<BoxCollider>();

            switch (s.StructureType)
            {
                case HomesteadStructureType.FarmPlot:
                    root.tag = "Interactable";
                    mf.sharedMesh = GetMesh("Mesh_FarmPlot");
                    mr.sharedMaterial = GetMaterial("Struct_Soil", new Color(0.42f, 0.28f, 0.18f));
                    col.center = new Vector3(0f, 0.14f, 0f);
                    col.size = new Vector3(1.85f, 0.28f, 1.85f);

                    var timberFrame = new GameObject("PlotTimberFrame");
                    timberFrame.transform.SetParent(root.transform, false);
                    timberFrame.AddComponent<MeshFilter>().sharedMesh = GetMesh("Mesh_FarmPlotFrame");
                    timberFrame.AddComponent<MeshRenderer>().sharedMaterial = GetCozyVertexMaterial();

                    var cropObj = new GameObject("CropVisual");
                    cropObj.transform.SetParent(root.transform, false);
                    cropObj.transform.localPosition = new Vector3(0f, 0.20f, 0f);
                    var cropMf = cropObj.AddComponent<MeshFilter>();
                    cropMf.sharedMesh = GetMesh("Mesh_Crop_Sprout");
                    var cropMr = cropObj.AddComponent<MeshRenderer>();
                    cropMr.sharedMaterial = GetCozyVertexMaterial();
                    cropObj.SetActive(false);

                    var plot = root.AddComponent<HomesteadPlotInteractable>();
                    plot.PlotIndex = s.LinkedPlotIndex ?? 0;
                    break;

                case HomesteadStructureType.CookingStation:
                    root.tag = "Interactable";
                    mf.sharedMesh = GetMesh("Mesh_CookingStation");
                    mr.sharedMaterial = GetCozyVertexMaterial();
                    col.center = new Vector3(0f, 0.70f, 0f);
                    col.size = new Vector3(1.55f, 1.40f, 1.25f);
                    root.AddComponent<CookingStationInteractable>();
                    break;

                case HomesteadStructureType.Forge:
                    root.tag = "Interactable";
                    mf.sharedMesh = GetMesh("Mesh_Forge");
                    mr.sharedMaterial = GetCozyVertexMaterial();
                    col.center = new Vector3(0f, 0.85f, 0f);
                    col.size = new Vector3(1.75f, 1.70f, 1.35f);
                    root.AddComponent<ForgeStationInteractable>();
                    break;

                case HomesteadStructureType.Chest:
                    root.tag = "Interactable";
                    mf.sharedMesh = GetMesh("Mesh_Chest");
                    mr.sharedMaterial = GetCozyVertexMaterial();
                    col.center = new Vector3(0f, 0.42f, 0f);
                    col.size = new Vector3(1.25f, 0.84f, 0.85f);
                    root.AddComponent<ChestInteractable>();
                    break;

                case HomesteadStructureType.Lantern:
                    mf.sharedMesh = GetMesh("Mesh_Lantern");
                    mr.sharedMaterial = GetCozyVertexMaterial();
                    col.center = new Vector3(0f, 1.05f, 0f);
                    col.size = new Vector3(0.75f, 2.10f, 0.65f);

                    var core = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    core.name = "LanternCore";
                    core.transform.SetParent(root.transform, false);
                    core.transform.localPosition = new Vector3(0.46f, 1.72f, 0f);
                    core.transform.localScale = new Vector3(0.18f, 0.24f, 0.18f);
                    var coreCol = core.GetComponent<Collider>();
                    if (coreCol != null) Destroy(coreCol);
                    core.GetComponent<Renderer>().sharedMaterial = GetMaterial("Struct_LanternCore", new Color(1.0f, 0.75f, 0.42f), emissive: true);

                    var lightObj = new GameObject("LanternLight");
                    lightObj.transform.SetParent(root.transform, false);
                    lightObj.transform.localPosition = new Vector3(0.46f, 1.72f, 0f);
                    var ptLight = lightObj.AddComponent<Light>();
                    ptLight.type = LightType.Point;
                    ptLight.color = new Color(1.0f, 0.745f, 0.42f); // #FFBE6B
                    ptLight.intensity = 1.8f;
                    ptLight.range = 8.0f;
                    ptLight.shadows = LightShadows.None;
                    break;

                case HomesteadStructureType.Fence:
                    mf.sharedMesh = GetMesh("Mesh_Fence");
                    mr.sharedMaterial = GetCozyVertexMaterial();
                    col.center = new Vector3(0f, 0.56f, 0f);
                    col.size = new Vector3(1.88f, 1.12f, 0.28f);
                    break;

                case HomesteadStructureType.Sprinkler:
                    mf.sharedMesh = GetMesh("Mesh_Sprinkler");
                    mr.sharedMaterial = GetCozyVertexMaterial();
                    col.center = new Vector3(0f, 0.45f, 0f);
                    col.size = new Vector3(0.75f, 0.90f, 0.75f);
                    root.AddComponent<HomesteadSprinklerTick>();
                    break;

                case HomesteadStructureType.StonePath:
                    mf.sharedMesh = GetMesh("Mesh_StonePath");
                    mr.sharedMaterial = GetCozyVertexMaterial();
                    col.enabled = false;
                    break;

                case HomesteadStructureType.FlowerBed:
                    mf.sharedMesh = GetMesh("Mesh_FlowerBed");
                    mr.sharedMaterial = GetCozyVertexMaterial();
                    col.center = new Vector3(0f, 0.25f, 0f);
                    col.size = new Vector3(1.55f, 0.50f, 1.55f);
                    break;

                case HomesteadStructureType.GardenArch:
                    mf.sharedMesh = GetMesh("Mesh_GardenArch");
                    mr.sharedMaterial = GetCozyVertexMaterial();
                    col.enabled = false;
                    break;

                case HomesteadStructureType.Fountain:
                    mf.sharedMesh = GetMesh("Mesh_Fountain");
                    mr.sharedMaterial = GetCozyVertexMaterial();
                    col.center = new Vector3(0f, 0.75f, 0f);
                    col.size = new Vector3(1.80f, 1.50f, 1.80f);
                    break;

                case HomesteadStructureType.BedCottage:
                    root.tag = "Interactable";
                    mf.sharedMesh = GetMesh("Mesh_BedCottage");
                    mr.sharedMaterial = GetCozyVertexMaterial();
                    col.center = new Vector3(0f, 0.95f, 0f);
                    col.size = new Vector3(1.65f, 1.90f, 1.80f);
                    root.AddComponent<FarmBedInteractable>();
                    break;

                case HomesteadStructureType.GloryMonument:
                    root.tag = "Interactable";
                    mf.sharedMesh = GetMesh("Mesh_GloryMonument");
                    mr.sharedMaterial = GetCozyVertexMaterial();
                    col.center = new Vector3(0f, 1.25f, 0f);
                    col.size = new Vector3(1.75f, 2.50f, 1.75f);
                    root.AddComponent<GloryMonumentInteractable>();
                    break;

                case HomesteadStructureType.AlchemyCauldron:
                    root.tag = "Interactable";
                    mf.sharedMesh = GetMesh("Mesh_AlchemyCauldron");
                    mr.sharedMaterial = GetCozyVertexMaterial();
                    col.center = new Vector3(0f, 0.55f, 0f);
                    col.size = new Vector3(1.40f, 1.15f, 1.40f);
                    root.AddComponent<AlchemyCauldronInteractable>();
                    break;
            }

            if (AFHomesteadModelRegistry.Instance != null &&
                AFHomesteadModelRegistry.Instance.InstantiateOverride(s.StructureType.ToString(), root.transform) != null)
            {
                mr.enabled = false;
            }

            _spawnedStructures[s.Id] = root;
        }
    }
}

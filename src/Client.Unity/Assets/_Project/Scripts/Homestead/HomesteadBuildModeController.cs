using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AF.Client.Core;
using AF.Client.Network;
using AF.Client.UI;
using AF.Client.Visuals;
using AF.Shared.Catalog;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Math;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AF.Client.Homestead
{
    public enum HomesteadBuildTool
    {
        Place = 0,
        Move = 1,
        Demolish = 2
    }

    public class HomesteadBuildModeController : MonoBehaviour
    {
        private HomesteadGridManager _gridManager;
        private GameObject _ghostPreview;
        private MeshFilter _ghostMeshFilter;
        private MeshRenderer _ghostMeshRenderer;
        private Material _ghostMaterial;
        private HomesteadStructureType _ghostRenderedType = (HomesteadStructureType)(-1);
        private Guid? _movingStructureId;
        private HomesteadStructureType _movingStructureType;

        private int _hoverGridX = -1;
        private int _hoverGridY = -1;
        private bool _hasHoverCell;
        private bool _hoverValid;
        private bool _hasTestHoverOverride;
        private bool _isRequestInFlight;
        private bool _isDragPainting;
        private int _lastDragPaintX = int.MinValue;
        private int _lastDragPaintY = int.MinValue;

        private GameObject _gridOverlayRoot;
        private Material _gridLineMaterial;
        private readonly List<LineRenderer> _gridLines = new List<LineRenderer>(12);
        private int _lastOverlayGridX = int.MinValue;
        private int _lastOverlayGridY = int.MinValue;

        public bool IsBuildModeActive { get; private set; }
        public HomesteadStructureType SelectedStructure { get; private set; } = HomesteadStructureType.FarmPlot;
        public HomesteadBuildTool SelectedMode { get; private set; } = HomesteadBuildTool.Place;
        public int CurrentRotationDegrees { get; private set; }
        public bool IsCursorGridOverlayVisible => _gridOverlayRoot != null && _gridOverlayRoot.activeSelf;

        public static bool IsDragPaintable(HomesteadStructureType type)
        {
            return type == HomesteadStructureType.StonePath
                   || type == HomesteadStructureType.Fence
                   || type == HomesteadStructureType.FarmPlot
                   || type == HomesteadStructureType.FlowerBed;
        }

        public event Action StateChanged;

        private void Awake()
        {
            _gridManager = GetComponent<HomesteadGridManager>() ?? FindFirstObjectByType<HomesteadGridManager>();
            EnsureGhostPreview();
            EnsureCursorGridOverlay();
            SetGhostVisible(false);
            SetCursorGridVisible(false);
        }

        private void OnDestroy()
        {
            if (_ghostPreview != null)
            {
                Destroy(_ghostPreview);
            }
            if (_ghostMaterial != null)
            {
                Destroy(_ghostMaterial);
            }
            if (_gridOverlayRoot != null)
            {
                Destroy(_gridOverlayRoot);
            }
            if (_gridLineMaterial != null)
            {
                Destroy(_gridLineMaterial);
            }
        }

        public void SetBuildMode(bool active)
        {
            if (_gridManager == null)
            {
                _gridManager = GetComponent<HomesteadGridManager>() ?? FindFirstObjectByType<HomesteadGridManager>();
            }

            if (active && _gridManager != null && _gridManager.IsVisitorMode)
            {
                string msg = LocalizationManager.Get("status.VISITOR_READONLY");
                GameSessionState.Instance.SetStatus(msg);
                GameSessionState.Instance.PushToast(msg);
                active = false;
            }

            if (IsBuildModeActive == active)
            {
                return;
            }

            IsBuildModeActive = active;
            if (!active)
            {
                _movingStructureId = null;
                _isDragPainting = false;
                _hasTestHoverOverride = false;
                SetGhostVisible(false);
                SetCursorGridVisible(false);
            }
            else
            {
                GameSessionState.Instance.EnsureOfflineStarterHomestead();
                UpdateGhostMesh();
                UpdateCursorGridOverlay();
            }

            GameSessionState.Instance.NotifyBuildModeChanged(active);
            StateChanged?.Invoke();
        }

        public void SelectStructure(HomesteadStructureType type)
        {
            SelectedStructure = type;
            SelectedMode = HomesteadBuildTool.Place;
            _movingStructureId = null;
            UpdateGhostMesh();
            StateChanged?.Invoke();
        }

        public void SetTool(HomesteadBuildTool tool)
        {
            SelectedMode = tool;
            if (tool != HomesteadBuildTool.Move)
            {
                _movingStructureId = null;
            }
            UpdateGhostMesh();
            StateChanged?.Invoke();
        }

        public void RotateSelected()
        {
            CurrentRotationDegrees = HomesteadGridMath.NormalizeRotation(CurrentRotationDegrees + 90);
            StateChanged?.Invoke();
        }

        public void ExitBuildMode()
        {
            SetBuildMode(false);
        }

        private void Update()
        {
            if (IsUiBlockingHotkeys())
            {
                return;
            }

            var kb = Keyboard.current;
            if (kb != null && kb.bKey.wasPressedThisFrame)
            {
                SetBuildMode(!IsBuildModeActive);
            }

            if (!IsBuildModeActive)
            {
                _isDragPainting = false;
                SetGhostVisible(false);
                SetCursorGridVisible(false);
                return;
            }

            if (_gridManager != null && _gridManager.IsVisitorMode)
            {
                ExitBuildMode();
                return;
            }

            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    ExitBuildMode();
                    return;
                }

                if (kb.rKey.wasPressedThisFrame)
                {
                    RotateSelected();
                }

                if (kb.xKey.wasPressedThisFrame)
                {
                    UpdateHoverCellFromCursor();
                    var target = _hasHoverCell ? _gridManager?.FindStructureAtCell(_hoverGridX, _hoverGridY) : null;
                    if (target != null)
                    {
                        _ = DemolishStructureAsync(target.Id);
                    }
                    else
                    {
                        SetTool(HomesteadBuildTool.Demolish);
                    }
                }
            }

            if (!_hasTestHoverOverride)
            {
                UpdateHoverCellFromCursor();
            }
            else
            {
                RefreshHoverValidity(_hoverGridX, _hoverGridY);
            }
            UpdateGhostVisual();
            UpdateCursorGridOverlay();

            var mouse = Mouse.current;
            bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (mouse == null || !mouse.leftButton.isPressed)
            {
                _isDragPainting = false;
            }

            if (!_isRequestInFlight && !pointerOverUi && mouse != null && _hasHoverCell)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    HandlePrimaryClick();
                    if (SelectedMode == HomesteadBuildTool.Place && IsDragPaintable(SelectedStructure))
                    {
                        _isDragPainting = true;
                        _lastDragPaintX = _hoverGridX;
                        _lastDragPaintY = _hoverGridY;
                    }
                }
                else if (_isDragPainting
                         && mouse.leftButton.isPressed
                         && SelectedMode == HomesteadBuildTool.Place
                         && IsDragPaintable(SelectedStructure)
                         && (_hoverGridX != _lastDragPaintX || _hoverGridY != _lastDragPaintY))
                {
                    _lastDragPaintX = _hoverGridX;
                    _lastDragPaintY = _hoverGridY;
                    if (_hoverValid)
                    {
                        _ = PlaceStructureAsync(SelectedStructure, _hoverGridX, _hoverGridY, CurrentRotationDegrees);
                    }
                }
            }
        }

        private static bool IsUiBlockingHotkeys()
        {
            if (RpgMenuController.Instance != null && RpgMenuController.Instance.IsOpen) return true;
            if (FarmHubModalUI.Instance != null && FarmHubModalUI.Instance.IsOpen) return true;
            if (FishingHubModalUI.Instance != null && FishingHubModalUI.Instance.IsOpen) return true;
            if (FishingMinigameUI.Instance != null && (FishingMinigameUI.Instance.IsOpen || FishingMinigameUI.Instance.LastClosedFrame == Time.frameCount)) return true;
            if (ForgeHubModalUI.Instance != null && ForgeHubModalUI.Instance.IsOpen) return true;
            if (ForgeMinigameUI.Instance != null && ForgeMinigameUI.Instance.IsOpen) return true;
            if (CookingHubModalUI.Instance != null && CookingHubModalUI.Instance.IsOpen) return true;
            if (CookingMinigameUI.Instance != null && CookingMinigameUI.Instance.IsActive) return true;
            if (RpgMenuController.IsAnyInputFocused()) return true;
            return false;
        }

        public void SetTestHoverCell(int gridX, int gridY)
        {
            _hasTestHoverOverride = true;
            _hoverGridX = gridX;
            _hoverGridY = gridY;
            _hasHoverCell = true;
            RefreshHoverValidity(gridX, gridY);
            UpdateGhostVisual();
            UpdateCursorGridOverlay();
        }

        public void ClearTestHoverCell()
        {
            _hasTestHoverOverride = false;
        }

        private void UpdateHoverCellFromCursor()
        {
            _hasHoverCell = false;
            _hoverValid = false;

            var cam = Camera.main;
            var mouse = Mouse.current;
            if (cam == null || mouse == null) return;

            Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            Plane groundPlane = new Plane(Vector3.up, Vector3.zero);
            if (!groundPlane.Raycast(ray, out float enter)) return;

            Vector3 hit = ray.GetPoint(enter);
            var (gx, gy) = HomesteadGridMath.WorldToGrid(hit.x, hit.z);
            _hoverGridX = gx;
            _hoverGridY = gy;
            _hasHoverCell = true;
            RefreshHoverValidity(gx, gy);
        }

        private void RefreshHoverValidity(int gx, int gy)
        {
            bool inBounds = HomesteadGridMath.IsInBounds(gx, gy);
            if (!inBounds)
            {
                _hoverValid = false;
                return;
            }

            if (SelectedMode == HomesteadBuildTool.Place)
            {
                bool occupied = _gridManager != null && _gridManager.IsCellOccupied(gx, gy);
                bool hasMats = HasBuildMaterials(SelectedStructure);
                _hoverValid = !occupied && hasMats;
            }
            else if (SelectedMode == HomesteadBuildTool.Move)
            {
                if (_movingStructureId.HasValue)
                {
                    bool occupied = _gridManager != null && _gridManager.IsCellOccupied(gx, gy, _movingStructureId);
                    _hoverValid = !occupied;
                }
                else
                {
                    _hoverValid = _gridManager != null && _gridManager.FindStructureAtCell(gx, gy) != null;
                }
            }
            else if (SelectedMode == HomesteadBuildTool.Demolish)
            {
                _hoverValid = _gridManager != null && _gridManager.FindStructureAtCell(gx, gy) != null;
            }
        }

        private void HandlePrimaryClick()
        {
            if (!HomesteadGridMath.IsInBounds(_hoverGridX, _hoverGridY))
            {
                return;
            }

            if (SelectedMode == HomesteadBuildTool.Place)
            {
                _ = PlaceStructureAsync(SelectedStructure, _hoverGridX, _hoverGridY, CurrentRotationDegrees);
            }
            else if (SelectedMode == HomesteadBuildTool.Move)
            {
                if (!_movingStructureId.HasValue)
                {
                    var picked = _gridManager?.FindStructureAtCell(_hoverGridX, _hoverGridY);
                    if (picked != null)
                    {
                        _movingStructureId = picked.Id;
                        _movingStructureType = picked.StructureType;
                        CurrentRotationDegrees = HomesteadGridMath.NormalizeRotation(picked.RotationDegrees);
                        UpdateGhostMesh();
                        StateChanged?.Invoke();
                    }
                }
                else
                {
                    Guid id = _movingStructureId.Value;
                    _ = MoveStructureAsync(id, _hoverGridX, _hoverGridY, CurrentRotationDegrees);
                }
            }
            else if (SelectedMode == HomesteadBuildTool.Demolish)
            {
                var target = _gridManager?.FindStructureAtCell(_hoverGridX, _hoverGridY);
                if (target != null)
                {
                    _ = DemolishStructureAsync(target.Id);
                }
            }
        }

        public async Task<bool> PlaceStructureAsync(HomesteadStructureType type, int gridX, int gridY, int rotationDegrees)
        {
            var session = GameSessionState.Instance;
            if (_gridManager != null && _gridManager.IsVisitorMode)
            {
                session.SetStatus(LocalizationManager.Get("status.VISITOR_READONLY"));
                return false;
            }

            if (!HomesteadGridMath.IsInBounds(gridX, gridY))
            {
                session.SetStatus(LocalizationManager.GetErrorMessage("GRID_OUT_OF_BOUNDS"));
                return false;
            }

            int normRot = HomesteadGridMath.NormalizeRotation(rotationDegrees);

            if (session.IsAuthenticated)
            {
                _isRequestInFlight = true;
                try
                {
                    var client = new BackendRestClient(session.BackendBaseUrl);
                    client.SetAuthToken(session.JwtToken);
                    var res = await client.PlaceStructureAsync(new PlaceStructureRequest
                    {
                        StructureType = type,
                        GridX = gridX,
                        GridY = gridY,
                        RotationDegrees = normRot
                    });

                    if (res.Success && res.Data != null)
                    {
                        bool wasEnded = session.MyHomestead?.FarmProgress?.FarmEndingCompleted ?? false;
                        session.SetMyHomestead(res.Data);
                        var profRes = await client.GetMyProfileAsync();
                        if (profRes.Success && profRes.Data != null)
                        {
                            session.SetProfile(profRes.Data);
                        }
                        string msg = LocalizationManager.Format("status.PLACED", LocalizationManager.GetStructureName(type), gridX, gridY);
                        session.SetStatus(msg);
                        AudioSettingsManager.PlayCraftSuccess();
                        var (placeWx, placeWz) = HomesteadGridMath.GridToWorldCenter(gridX, gridY);
                        FarmFeedbackVfx.SpawnDirtPuff(new Vector3(placeWx, 0.08f, placeWz));
                        if (!wasEnded && (res.Data.FarmProgress?.FarmEndingCompleted ?? false))
                        {
                            var (wx, wz) = HomesteadGridMath.GridToWorldCenter(gridX, gridY);
                            FarmFeedbackVfx.SpawnFireworks(new Vector3(wx, 0.5f, wz));
                            AudioSettingsManager.PlayEndingFanfare();
                            session.TriggerFarmEndingCelebration();
                        }
                        return true;
                    }

                    session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code ?? "CELL_OCCUPIED"));
                    return false;
                }
                finally
                {
                    _isRequestInFlight = false;
                }
            }

            // Offline simulation fallback
            var homestead = session.EnsureOfflineStarterHomestead();
            if (_gridManager != null && _gridManager.IsCellOccupied(gridX, gridY))
            {
                session.SetStatus(LocalizationManager.GetErrorMessage("CELL_OCCUPIED"));
                return false;
            }

            if (!TryConsumeBuildMaterialsOffline(type))
            {
                session.SetStatus(LocalizationManager.GetErrorMessage("INSUFFICIENT_MATERIALS"));
                return false;
            }

            int? linkedPlot = null;
            if (type == HomesteadStructureType.FarmPlot)
            {
                linkedPlot = AllocateSmallestUnusedPlotIndex(homestead.Plots);
                if (linkedPlot.Value < 0)
                {
                    session.SetStatus(LocalizationManager.GetErrorMessage("PLOT_LIMIT_REACHED"));
                    return false;
                }
                homestead.Plots.Add(new HomesteadPlotDto { PlotIndex = linkedPlot.Value });
            }

            homestead.Structures.Add(new HomesteadStructureDto
            {
                Id = Guid.NewGuid(),
                StructureType = type,
                GridX = gridX,
                GridY = gridY,
                RotationDegrees = normRot,
                LinkedPlotIndex = linkedPlot,
                PlacedAtUtc = DateTime.UtcNow
            });
            if (type == HomesteadStructureType.Sprinkler)
            {
                session.WaterPlotsUnderSprinklersOffline(homestead, DateTime.UtcNow);
            }
            session.SetMyHomestead(homestead);
            if (type == HomesteadStructureType.GloryMonument)
            {
                session.ReevaluateOfflineMilestones(triggerEndingEvent: true);
                if (homestead.FarmProgress != null && homestead.FarmProgress.FarmEndingCompleted)
                {
                    var (wx, wz) = HomesteadGridMath.GridToWorldCenter(gridX, gridY);
                    FarmFeedbackVfx.SpawnFireworks(new Vector3(wx, 0.5f, wz));
                    AudioSettingsManager.PlayEndingFanfare();
                }
            }
            session.SetStatus(LocalizationManager.Format("status.PLACED", LocalizationManager.GetStructureName(type), gridX, gridY));
            AudioSettingsManager.PlayCraftSuccess();
            var (offlineWx, offlineWz) = HomesteadGridMath.GridToWorldCenter(gridX, gridY);
            FarmFeedbackVfx.SpawnDirtPuff(new Vector3(offlineWx, 0.08f, offlineWz));
            return true;
        }

        public async Task<bool> MoveStructureAsync(Guid structureId, int gridX, int gridY, int rotationDegrees)
        {
            var session = GameSessionState.Instance;
            if (_gridManager != null && _gridManager.IsVisitorMode)
            {
                session.SetStatus(LocalizationManager.Get("status.VISITOR_READONLY"));
                return false;
            }

            int normRot = HomesteadGridMath.NormalizeRotation(rotationDegrees);

            if (session.IsAuthenticated)
            {
                _isRequestInFlight = true;
                try
                {
                    var client = new BackendRestClient(session.BackendBaseUrl);
                    client.SetAuthToken(session.JwtToken);
                    var res = await client.MoveStructureAsync(structureId, new MoveStructureRequest
                    {
                        GridX = gridX,
                        GridY = gridY,
                        RotationDegrees = normRot
                    });

                    if (res.Success && res.Data != null)
                    {
                        _movingStructureId = null;
                        session.SetMyHomestead(res.Data);
                        var moved = FindStructureById(res.Data, structureId);
                        string sName = moved != null ? LocalizationManager.GetStructureName(moved.StructureType) : string.Empty;
                        session.SetStatus(LocalizationManager.Format("status.MOVED", sName, gridX, gridY));
                        AudioSettingsManager.PlayClick();
                        StateChanged?.Invoke();
                        return true;
                    }

                    session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage("CELL_OCCUPIED"));
                    return false;
                }
                finally
                {
                    _isRequestInFlight = false;
                }
            }

            var homestead = session.EnsureOfflineStarterHomestead();
            if (!HomesteadGridMath.IsInBounds(gridX, gridY))
            {
                session.SetStatus(LocalizationManager.GetErrorMessage("GRID_OUT_OF_BOUNDS"));
                return false;
            }

            if (_gridManager != null && _gridManager.IsCellOccupied(gridX, gridY, structureId))
            {
                session.SetStatus(LocalizationManager.GetErrorMessage("CELL_OCCUPIED"));
                return false;
            }

            var target = FindStructureById(homestead, structureId);
            if (target == null)
            {
                session.SetStatus(LocalizationManager.GetErrorMessage("STRUCTURE_NOT_FOUND"));
                return false;
            }

            target.GridX = gridX;
            target.GridY = gridY;
            target.RotationDegrees = normRot;
            _movingStructureId = null;
            session.SetMyHomestead(homestead);
            session.SetStatus(LocalizationManager.Format("status.MOVED", LocalizationManager.GetStructureName(target.StructureType), gridX, gridY));
            AudioSettingsManager.PlayClick();
            StateChanged?.Invoke();
            return true;
        }

        public async Task<bool> DemolishStructureAsync(Guid structureId)
        {
            var session = GameSessionState.Instance;
            if (_gridManager != null && _gridManager.IsVisitorMode)
            {
                session.SetStatus(LocalizationManager.Get("status.VISITOR_READONLY"));
                return false;
            }

            if (session.IsAuthenticated)
            {
                _isRequestInFlight = true;
                try
                {
                    var before = FindStructureById(session.MyHomestead, structureId);
                    var client = new BackendRestClient(session.BackendBaseUrl);
                    client.SetAuthToken(session.JwtToken);
                    var res = await client.DemolishStructureAsync(structureId);

                    if (res.Success && res.Data != null)
                    {
                        if (_movingStructureId == structureId) _movingStructureId = null;
                        session.SetMyHomestead(res.Data);
                        var profRes = await client.GetMyProfileAsync();
                        if (profRes.Success && profRes.Data != null)
                        {
                            session.SetProfile(profRes.Data);
                        }
                        string sName = before != null ? LocalizationManager.GetStructureName(before.StructureType) : string.Empty;
                        session.SetStatus(LocalizationManager.Format("status.DEMOLISHED", sName));
                        AudioSettingsManager.PlayMineHit();
                        return true;
                    }

                    session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code ?? "STRUCTURE_NOT_FOUND"));
                    return false;
                }
                finally
                {
                    _isRequestInFlight = false;
                }
            }

            var homestead = session.EnsureOfflineStarterHomestead();
            int idx = -1;
            HomesteadStructureDto target = null;
            for (int i = 0; i < homestead.Structures.Count; i++)
            {
                if (homestead.Structures[i].Id == structureId)
                {
                    idx = i;
                    target = homestead.Structures[i];
                    break;
                }
            }

            if (target == null)
            {
                session.SetStatus(LocalizationManager.GetErrorMessage("STRUCTURE_NOT_FOUND"));
                return false;
            }

            if (target.StructureType == HomesteadStructureType.FarmPlot && target.LinkedPlotIndex.HasValue)
            {
                int linkedIdx = target.LinkedPlotIndex.Value;
                for (int i = 0; i < homestead.Plots.Count; i++)
                {
                    if (homestead.Plots[i].PlotIndex == linkedIdx)
                    {
                        if (!string.IsNullOrEmpty(homestead.Plots[i].CropId))
                        {
                            session.SetStatus(LocalizationManager.GetErrorMessage("PLOT_HAS_CROP"));
                            return false;
                        }
                        homestead.Plots.RemoveAt(i);
                        break;
                    }
                }
            }

            homestead.Structures.RemoveAt(idx);
            if (_movingStructureId == structureId) _movingStructureId = null;

            var refunds = HomesteadGridMath.ComputeDemolishRefund(target.StructureType);
            for (int i = 0; i < refunds.Count; i++)
            {
                session.AddLocalInventory(refunds[i].ItemId, refunds[i].Quantity);
            }

            session.SetMyHomestead(homestead);
            session.SetStatus(LocalizationManager.Format("status.DEMOLISHED", LocalizationManager.GetStructureName(target.StructureType)));
            AudioSettingsManager.PlayMineHit();
            return true;
        }

        private bool HasBuildMaterials(HomesteadStructureType type)
        {
            if (!GameCatalog.Structures.TryGetValue(type, out var def) || def.BuildCosts == null)
            {
                return true;
            }

            var session = GameSessionState.Instance;
            if (def.GoldCost > 0 && (session.Profile == null || session.Profile.Gold < def.GoldCost))
            {
                return false;
            }
            if (!session.IsAuthenticated && (session.Profile == null || session.Profile.Inventory.Count == 0))
            {
                // Offline starter allowance before explicit materials are gathered
                return def.GoldCost <= 0;
            }

            for (int i = 0; i < def.BuildCosts.Count; i++)
            {
                var cost = def.BuildCosts[i];
                if (cost == null || cost.Quantity <= 0) continue;
                int owned = GetOwnedQuantityIncludingCropQuality(cost.ItemId);
                if (owned < cost.Quantity)
                {
                    return false;
                }
            }
            return true;
        }

        private bool TryConsumeBuildMaterialsOffline(HomesteadStructureType type)
        {
            if (!GameCatalog.Structures.TryGetValue(type, out var def) || def.BuildCosts == null)
            {
                return true;
            }

            var session = GameSessionState.Instance;
            if (def.GoldCost > 0 && (session.Profile == null || session.Profile.Gold < def.GoldCost))
            {
                return false;
            }
            if (session.Profile == null || session.Profile.Inventory.Count == 0)
            {
                // Seed starter offline materials on first offline build
                session.AddLocalInventory("mat_wood", 12);
                session.AddLocalInventory("mat_stone", 8);
                session.AddLocalInventory("ore_iron", 4);
                session.AddLocalInventory("ore_coal", 4);
            }

            for (int i = 0; i < def.BuildCosts.Count; i++)
            {
                var cost = def.BuildCosts[i];
                if (cost != null && cost.Quantity > 0 && GetOwnedQuantityIncludingCropQuality(cost.ItemId) < cost.Quantity)
                {
                    return false;
                }
            }

            if (def.GoldCost > 0)
            {
                session.Profile.Gold -= def.GoldCost;
            }
            for (int i = 0; i < def.BuildCosts.Count; i++)
            {
                var cost = def.BuildCosts[i];
                if (cost != null && cost.Quantity > 0)
                {
                    session.TryConsumeItemOrQualityOffline(cost.ItemId, cost.Quantity);
                }
            }

            return true;
        }

        private static int GetOwnedQuantityIncludingCropQuality(string itemId)
        {
            int total = GetOwnedQuantity(itemId);
            if (GameCatalog.Items.TryGetValue(itemId, out var def) &&
                def.Category == ItemCategory.Crop &&
                def.CropQuality == CropQuality.Normal)
            {
                total += GetOwnedQuantity(itemId + "_silver") + GetOwnedQuantity(itemId + "_gold");
            }
            return total;
        }

        private static int GetOwnedQuantity(string itemId)
        {
            var inv = GameSessionState.Instance.Profile?.Inventory;
            if (inv == null) return 0;
            for (int i = 0; i < inv.Count; i++)
            {
                if (inv[i].ItemId == itemId) return inv[i].Quantity;
            }
            return 0;
        }

        private static int AllocateSmallestUnusedPlotIndex(List<HomesteadPlotDto> plots)
        {
            var used = new HashSet<int>();
            if (plots != null)
            {
                for (int i = 0; i < plots.Count; i++)
                {
                    used.Add(plots[i].PlotIndex);
                }
            }

            int max = HomesteadGridMath.GridWidth * HomesteadGridMath.GridHeight;
            for (int idx = 0; idx < max; idx++)
            {
                if (!used.Contains(idx)) return idx;
            }
            return -1;
        }

        private static HomesteadStructureDto FindStructureById(HomesteadDto homestead, Guid id)
        {
            if (homestead?.Structures == null) return null;
            for (int i = 0; i < homestead.Structures.Count; i++)
            {
                if (homestead.Structures[i].Id == id) return homestead.Structures[i];
            }
            return null;
        }

        private void EnsureGhostPreview()
        {
            if (_ghostPreview != null) return;

            _ghostPreview = new GameObject("HomesteadBuildGhost");
            _ghostMeshFilter = _ghostPreview.AddComponent<MeshFilter>();
            _ghostMeshRenderer = _ghostPreview.AddComponent<MeshRenderer>();

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _ghostMaterial = new Material(shader);
            if (_ghostMaterial.HasProperty("_Surface"))
            {
                _ghostMaterial.SetFloat("_Surface", 1f); // Transparent
            }
            _ghostMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _ghostMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _ghostMaterial.SetInt("_ZWrite", 0);
            _ghostMaterial.renderQueue = 3000;
            _ghostMeshRenderer.sharedMaterial = _ghostMaterial;
        }

        private void UpdateGhostMesh()
        {
            EnsureGhostPreview();
            HomesteadStructureType previewType = (SelectedMode == HomesteadBuildTool.Move && _movingStructureId.HasValue)
                ? _movingStructureType
                : SelectedStructure;

            if (_ghostRenderedType == previewType && _ghostMeshFilter.sharedMesh != null)
            {
                return;
            }

            _ghostRenderedType = previewType;
            _ghostMeshFilter.sharedMesh = LowPolyMeshFactory.CreateMeshByName(GetMeshNameForStructure(previewType));
        }

        private void UpdateGhostVisual()
        {
            if (!IsBuildModeActive || !_hasHoverCell)
            {
                SetGhostVisible(false);
                return;
            }

            if (SelectedMode == HomesteadBuildTool.Demolish || (SelectedMode == HomesteadBuildTool.Move && !_movingStructureId.HasValue))
            {
                var existing = _gridManager?.FindStructureAtCell(_hoverGridX, _hoverGridY);
                if (existing == null)
                {
                    SetGhostVisible(false);
                    return;
                }
                _ghostMeshFilter.sharedMesh = LowPolyMeshFactory.CreateMeshByName(GetMeshNameForStructure(existing.StructureType));
                _ghostRenderedType = existing.StructureType;
                var (wx, wz) = HomesteadGridMath.GridToWorldCenter(existing.GridX, existing.GridY);
                _ghostPreview.transform.position = new Vector3(wx, 0.04f, wz);
                _ghostPreview.transform.rotation = Quaternion.Euler(0f, existing.RotationDegrees, 0f);
                SetGhostColor(SelectedMode == HomesteadBuildTool.Demolish
                    ? new Color(1f, 0.25f, 0.25f, 0.55f)
                    : new Color(0.25f, 0.95f, 0.4f, 0.55f));
                SetGhostVisible(true);
                return;
            }

            UpdateGhostMesh();
            var (worldX, worldZ) = HomesteadGridMath.GridToWorldCenter(_hoverGridX, _hoverGridY);
            _ghostPreview.transform.position = new Vector3(worldX, 0.04f, worldZ);
            _ghostPreview.transform.rotation = Quaternion.Euler(0f, CurrentRotationDegrees, 0f);

            Color tint = _hoverValid
                ? new Color(0.20f, 0.92f, 0.35f, 0.52f)
                : new Color(0.95f, 0.22f, 0.22f, 0.52f);
            SetGhostColor(tint);
            SetGhostVisible(true);
        }

        private void SetGhostColor(Color color)
        {
            if (_ghostMaterial == null) return;
            if (_ghostMaterial.HasProperty("_BaseColor"))
            {
                _ghostMaterial.SetColor("_BaseColor", color);
            }
            _ghostMaterial.color = color;
        }

        private void EnsureCursorGridOverlay()
        {
            if (_gridOverlayRoot != null) return;

            _gridOverlayRoot = new GameObject("HomesteadCursorGridOverlay");
            Shader shader = Shader.Find("Sprites/Default")
                            ?? Shader.Find("Universal Render Pipeline/Unlit")
                            ?? Shader.Find("Standard");
            _gridLineMaterial = new Material(shader);
            var lineColor = new Color(0.70f, 0.96f, 0.85f, 0.50f);
            if (_gridLineMaterial.HasProperty("_BaseColor"))
            {
                _gridLineMaterial.SetColor("_BaseColor", lineColor);
            }
            _gridLineMaterial.color = lineColor;

            _gridLines.Clear();
            for (int i = 0; i < 12; i++)
            {
                var lineGo = new GameObject($"GridLine_{i}");
                lineGo.transform.SetParent(_gridOverlayRoot.transform, false);
                var lr = lineGo.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.positionCount = 2;
                lr.startWidth = 0.045f;
                lr.endWidth = 0.045f;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.sharedMaterial = _gridLineMaterial;
                lr.startColor = lineColor;
                lr.endColor = lineColor;
                _gridLines.Add(lr);
            }
        }

        private void SetCursorGridVisible(bool visible)
        {
            if (_gridOverlayRoot != null && _gridOverlayRoot.activeSelf != visible)
            {
                _gridOverlayRoot.SetActive(visible);
            }
        }

        private void UpdateCursorGridOverlay()
        {
            if (!IsBuildModeActive || !_hasHoverCell)
            {
                SetCursorGridVisible(false);
                return;
            }

            EnsureCursorGridOverlay();
            SetCursorGridVisible(true);

            if (_lastOverlayGridX == _hoverGridX && _lastOverlayGridY == _hoverGridY)
            {
                return;
            }

            _lastOverlayGridX = _hoverGridX;
            _lastOverlayGridY = _hoverGridY;

            var (x0, z0) = HomesteadGridMath.GridToWorldCenter(0, 0);
            var (x1, z1) = HomesteadGridMath.GridToWorldCenter(1, 1);
            float cellX = Mathf.Max(0.25f, Mathf.Abs(x1 - x0));
            float cellZ = Mathf.Max(0.25f, Mathf.Abs(z1 - z0));

            var (cx, cz) = HomesteadGridMath.GridToWorldCenter(_hoverGridX, _hoverGridY);
            float minX = cx - 2.5f * cellX;
            float maxX = cx + 2.5f * cellX;
            float minZ = cz - 2.5f * cellZ;
            float maxZ = cz + 2.5f * cellZ;
            const float y = 0.03f;

            for (int i = 0; i < 6; i++)
            {
                float x = minX + i * cellX;
                _gridLines[i].SetPosition(0, new Vector3(x, y, minZ));
                _gridLines[i].SetPosition(1, new Vector3(x, y, maxZ));

                float z = minZ + i * cellZ;
                _gridLines[6 + i].SetPosition(0, new Vector3(minX, y, z));
                _gridLines[6 + i].SetPosition(1, new Vector3(maxX, y, z));
            }
        }

        private void SetGhostVisible(bool visible)
        {
            if (_ghostPreview != null && _ghostPreview.activeSelf != visible)
            {
                _ghostPreview.SetActive(visible);
            }
        }

        private static string GetMeshNameForStructure(HomesteadStructureType type)
        {
            switch (type)
            {
                case HomesteadStructureType.CookingStation: return "Mesh_CookingStation";
                case HomesteadStructureType.Forge: return "Mesh_Forge";
                case HomesteadStructureType.Chest: return "Mesh_Chest";
                case HomesteadStructureType.Lantern: return "Mesh_Lantern";
                case HomesteadStructureType.Fence: return "Mesh_Fence";
                case HomesteadStructureType.Sprinkler: return "Mesh_Sprinkler";
                case HomesteadStructureType.StonePath: return "Mesh_StonePath";
                case HomesteadStructureType.FlowerBed: return "Mesh_FlowerBed";
                case HomesteadStructureType.GardenArch: return "Mesh_GardenArch";
                case HomesteadStructureType.Fountain: return "Mesh_Fountain";
                case HomesteadStructureType.BedCottage: return "Mesh_BedCottage";
                case HomesteadStructureType.GloryMonument: return "Mesh_GloryMonument";
                case HomesteadStructureType.AlchemyCauldron: return "Mesh_AlchemyCauldron";
                default: return "Mesh_FarmPlot";
            }
        }
    }
}

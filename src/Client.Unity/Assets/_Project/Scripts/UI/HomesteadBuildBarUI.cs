using System;
using System.Collections.Generic;
using System.Text;
using AF.Client.Core;
using AF.Client.Homestead;
using AF.Shared.Catalog;
using AF.Shared.Enums;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AF.Client.UI
{
    public class HomesteadBuildBarUI : MonoBehaviour
    {
        public static HomesteadBuildBarUI Instance { get; private set; }

        private struct StructureButtonWidgets
        {
            public HomesteadStructureType StructureType;
            public Button Button;
            public Image Background;
            public TextMeshProUGUI NameLabel;
            public TextMeshProUGUI CostLabel;
        }

        private GameObject _barRoot;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _resourcesText;
        private TextMeshProUGUI _rotationBadgeText;
        private TextMeshProUGUI _refundHintText;

        private Button _rotateBtn;
        private TextMeshProUGUI _rotateBtnLabel;
        private Button _moveBtn;
        private Image _moveBtnBg;
        private TextMeshProUGUI _moveBtnLabel;
        private Button _demolishBtn;
        private Image _demolishBtnBg;
        private TextMeshProUGUI _demolishBtnLabel;
        private Button _upgradeBaseBtn;
        private TextMeshProUGUI _upgradeBaseBtnLabel;
        private Button _exitBtn;
        private TextMeshProUGUI _exitBtnLabel;

        private readonly List<StructureButtonWidgets> _structureButtons = new List<StructureButtonWidgets>(6);
        private HomesteadBuildModeController _controller;
        private float _nextControllerScanTime;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            EnsureBuilt();
        }

        private void Start()
        {
            TryAutoBindController();
            RefreshState();
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            if (GameSessionState.Instance != null)
            {
                GameSessionState.Instance.ProfileUpdated += OnProfileUpdated;
                GameSessionState.Instance.HomesteadTierChanged += OnHomesteadTierChanged;
            }
            TryAutoBindController();
            RefreshState();
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
            if (GameSessionState.Instance != null)
            {
                GameSessionState.Instance.ProfileUpdated -= OnProfileUpdated;
                GameSessionState.Instance.HomesteadTierChanged -= OnHomesteadTierChanged;
            }
            if (_controller != null)
            {
                _controller.StateChanged -= RefreshState;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (_controller == null && Time.unscaledTime >= _nextControllerScanTime)
            {
                _nextControllerScanTime = Time.unscaledTime + 0.5f;
                TryAutoBindController();
            }
        }

        public void BindController(HomesteadBuildModeController controller)
        {
            if (_controller == controller)
            {
                RefreshState();
                return;
            }

            if (_controller != null)
            {
                _controller.StateChanged -= RefreshState;
            }

            _controller = controller;

            if (_controller != null && isActiveAndEnabled)
            {
                _controller.StateChanged += RefreshState;
            }

            RefreshState();
        }

        private void TryAutoBindController()
        {
            if (_controller != null) return;
            var found = FindFirstObjectByType<HomesteadBuildModeController>();
            if (found != null)
            {
                BindController(found);
            }
        }

        public void EnsureBuilt()
        {
            var existing = transform.Find("HomesteadBuildBar")?.gameObject;
            int expectedStructCount = Enum.GetValues(typeof(HomesteadStructureType)).Length;
            if (existing != null)
            {
                _barRoot = existing;
                BindExistingWidgets();
                if (_structureButtons.Count == expectedStructCount
                    && _rotateBtn != null
                    && _exitBtn != null
                    && _upgradeBaseBtn != null
                    && _resourcesText != null)
                {
                    RefreshState();
                    return;
                }
                if (Application.isPlaying)
                {
                    _barRoot.name = "HomesteadBuildBar_Obsolete";
                    Destroy(_barRoot);
                }
                else
                {
                    DestroyImmediate(_barRoot);
                }
            }

            BuildLayout();
            RefreshState();
        }

        private void BindExistingWidgets()
        {
            _structureButtons.Clear();
            _titleText = _barRoot.transform.Find("HeaderRow/Title")?.GetComponent<TextMeshProUGUI>();
            _resourcesText = _barRoot.transform.Find("HeaderRow/Resources")?.GetComponent<TextMeshProUGUI>();
            _rotationBadgeText = _barRoot.transform.Find("HeaderRow/RotationBadge")?.GetComponent<TextMeshProUGUI>();
            _refundHintText = _barRoot.transform.Find("FooterHint")?.GetComponent<TextMeshProUGUI>();

            var structRow = _barRoot.transform.Find("StructuresRow");
            if (structRow != null)
            {
                var types = (HomesteadStructureType[])Enum.GetValues(typeof(HomesteadStructureType));
                for (int i = 0; i < types.Length; i++)
                {
                    var st = types[i];
                    var child = structRow.Find($"Struct_{st}");
                    if (child == null) continue;
                    var btn = child.GetComponent<Button>();
                    var bg = child.GetComponent<Image>();
                    var nameLbl = child.Find("Name")?.GetComponent<TextMeshProUGUI>();
                    var costLbl = child.Find("Cost")?.GetComponent<TextMeshProUGUI>();
                    if (btn != null && bg != null && nameLbl != null && costLbl != null)
                    {
                        var captured = st;
                        btn.onClick.RemoveAllListeners();
                        btn.onClick.AddListener(() => OnStructureClicked(captured));
                        _structureButtons.Add(new StructureButtonWidgets
                        {
                            StructureType = captured,
                            Button = btn,
                            Background = bg,
                            NameLabel = nameLbl,
                            CostLabel = costLbl
                        });
                    }
                }
            }

            var toolsRow = _barRoot.transform.Find("ToolsRow");
            if (toolsRow != null)
            {
                _rotateBtn = toolsRow.Find("RotateBtn")?.GetComponent<Button>();
                _rotateBtnLabel = toolsRow.Find("RotateBtn/Label")?.GetComponent<TextMeshProUGUI>();
                if (_rotateBtn != null)
                {
                    _rotateBtn.onClick.RemoveAllListeners();
                    _rotateBtn.onClick.AddListener(OnRotateClicked);
                }

                _moveBtn = toolsRow.Find("MoveBtn")?.GetComponent<Button>();
                _moveBtnBg = toolsRow.Find("MoveBtn")?.GetComponent<Image>();
                _moveBtnLabel = toolsRow.Find("MoveBtn/Label")?.GetComponent<TextMeshProUGUI>();
                if (_moveBtn != null)
                {
                    _moveBtn.onClick.RemoveAllListeners();
                    _moveBtn.onClick.AddListener(OnMoveClicked);
                }

                _demolishBtn = toolsRow.Find("DemolishBtn")?.GetComponent<Button>();
                _demolishBtnBg = toolsRow.Find("DemolishBtn")?.GetComponent<Image>();
                _demolishBtnLabel = toolsRow.Find("DemolishBtn/Label")?.GetComponent<TextMeshProUGUI>();
                if (_demolishBtn != null)
                {
                    _demolishBtn.onClick.RemoveAllListeners();
                    _demolishBtn.onClick.AddListener(OnDemolishClicked);
                }

                _upgradeBaseBtn = toolsRow.Find("UpgradeBaseBtn")?.GetComponent<Button>();
                _upgradeBaseBtnLabel = toolsRow.Find("UpgradeBaseBtn/Label")?.GetComponent<TextMeshProUGUI>();
                if (_upgradeBaseBtn != null)
                {
                    _upgradeBaseBtn.onClick.RemoveAllListeners();
                    _upgradeBaseBtn.onClick.AddListener(OnUpgradeBaseClicked);
                }

                _exitBtn = toolsRow.Find("ExitBtn")?.GetComponent<Button>();
                _exitBtnLabel = toolsRow.Find("ExitBtn/Label")?.GetComponent<TextMeshProUGUI>();
                if (_exitBtn != null)
                {
                    _exitBtn.onClick.RemoveAllListeners();
                    _exitBtn.onClick.AddListener(OnExitClicked);
                }
            }
        }

        private void BuildLayout()
        {
            var bar = AFUiTheme.CreatePanel(transform, "HomesteadBuildBar", AFUiTheme.PanelBackground, true, AFUiTheme.BorderGold);
            _barRoot = bar.gameObject;
            bar.anchorMin = new Vector2(0.5f, 0f);
            bar.anchorMax = new Vector2(0.5f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = new Vector2(0f, 56f);
            bar.sizeDelta = new Vector2(1140f, 232f);

            var vlg = bar.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 10, 10);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var headerRow = AFUiTheme.CreateRect(bar, "HeaderRow");
            headerRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
            var headerHlg = headerRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerHlg.spacing = 10f;
            headerHlg.childControlWidth = true;
            headerHlg.childControlHeight = true;
            headerHlg.childForceExpandWidth = false;

            _titleText = AFUiTheme.CreateText(headerRow, "Title", "HOMESTEAD BUILD MODE", 15f, true, AFUiTheme.TextGold);
            _titleText.gameObject.AddComponent<LayoutElement>().minWidth = 220f;

            _resourcesText = AFUiTheme.CreateText(headerRow, "Resources", string.Empty, 13f, false, AFUiTheme.TextPrimary, TextAlignmentOptions.Center);
            _resourcesText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            _rotationBadgeText = AFUiTheme.CreateText(headerRow, "RotationBadge", "0°", 13.5f, true, AFUiTheme.TextPrimary, TextAlignmentOptions.MidlineRight);
            _rotationBadgeText.gameObject.AddComponent<LayoutElement>().minWidth = 270f;

            var structRow = AFUiTheme.CreateRect(bar, "StructuresRow");
            structRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 114f;
            var structGrid = structRow.gameObject.AddComponent<GridLayoutGroup>();
            structGrid.cellSize = new Vector2(152f, 54f);
            structGrid.spacing = new Vector2(6f, 6f);
            structGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            structGrid.constraintCount = 7;

            _structureButtons.Clear();
            var types = (HomesteadStructureType[])Enum.GetValues(typeof(HomesteadStructureType));
            for (int i = 0; i < types.Length; i++)
            {
                var st = types[i];
                var cardRt = AFUiTheme.CreatePanel(structRow, $"Struct_{st}", AFUiTheme.CardBackground, true, AFUiTheme.BorderSubtle);
                var bg = cardRt.GetComponent<Image>();
                var btn = cardRt.gameObject.AddComponent<Button>();
                btn.targetGraphic = bg;
                var captured = st;
                btn.onClick.AddListener(() => OnStructureClicked(captured));

                var cardVlg = cardRt.gameObject.AddComponent<VerticalLayoutGroup>();
                cardVlg.padding = new RectOffset(6, 6, 4, 4);
                cardVlg.spacing = 2f;
                cardVlg.childControlWidth = true;
                cardVlg.childControlHeight = true;
                cardVlg.childForceExpandWidth = true;

                var nameLbl = AFUiTheme.CreateText(cardRt, "Name", st.ToString(), 13f, true, AFUiTheme.TextPrimary, TextAlignmentOptions.Center);
                nameLbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;

                var costLbl = AFUiTheme.CreateText(cardRt, "Cost", string.Empty, 11.5f, false, AFUiTheme.TextSecondary, TextAlignmentOptions.Center);
                costLbl.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

                _structureButtons.Add(new StructureButtonWidgets
                {
                    StructureType = captured,
                    Button = btn,
                    Background = bg,
                    NameLabel = nameLbl,
                    CostLabel = costLbl
                });
            }

            var toolsRow = AFUiTheme.CreateRect(bar, "ToolsRow");
            toolsRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
            var toolsHlg = toolsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            toolsHlg.spacing = 10f;
            toolsHlg.childControlWidth = true;
            toolsHlg.childControlHeight = true;
            toolsHlg.childForceExpandWidth = true;

            (_rotateBtn, _rotateBtnLabel, _) = AFUiTheme.CreateButton(toolsRow, "RotateBtn", "Rotate [R]", AFUiTheme.ButtonDefault, OnRotateClicked, height: 34f, fontSize: 13.5f);
            (_moveBtn, _moveBtnLabel, _moveBtnBg) = AFUiTheme.CreateButton(toolsRow, "MoveBtn", "Move", AFUiTheme.ButtonDefault, OnMoveClicked, height: 34f, fontSize: 13.5f);
            (_demolishBtn, _demolishBtnLabel, _demolishBtnBg) = AFUiTheme.CreateButton(toolsRow, "DemolishBtn", "Demolish [X]", AFUiTheme.ButtonDanger, OnDemolishClicked, height: 34f, fontSize: 13.5f);
            (_upgradeBaseBtn, _upgradeBaseBtnLabel, _) = AFUiTheme.CreateButton(toolsRow, "UpgradeBaseBtn", "Nâng Cấp Nhà", AFUiTheme.ButtonActive, OnUpgradeBaseClicked, height: 34f, fontSize: 13f);
            (_exitBtn, _exitBtnLabel, _) = AFUiTheme.CreateButton(toolsRow, "ExitBtn", "Exit [B]", AFUiTheme.ButtonMuted, OnExitClicked, height: 34f, fontSize: 13.5f);

            _refundHintText = AFUiTheme.CreateText(bar, "FooterHint", string.Empty, 12f, false, AFUiTheme.TextSecondary, TextAlignmentOptions.Center);
            _refundHintText.gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;

            _barRoot.SetActive(false);
        }

        private void OnStructureClicked(HomesteadStructureType structureType)
        {
            AudioSettingsManager.PlayClick();
            if (_controller == null) return;
            _controller.SelectStructure(structureType);
            _controller.SetTool(HomesteadBuildTool.Place);
            RefreshState();
        }

        private void OnRotateClicked()
        {
            AudioSettingsManager.PlayClick();
            _controller?.RotateSelected();
            RefreshState();
        }

        private void OnMoveClicked()
        {
            AudioSettingsManager.PlayClick();
            _controller?.SetTool(HomesteadBuildTool.Move);
            RefreshState();
        }

        private void OnDemolishClicked()
        {
            AudioSettingsManager.PlayClick();
            _controller?.SetTool(HomesteadBuildTool.Demolish);
            RefreshState();
        }

        private void OnUpgradeBaseClicked()
        {
            AudioSettingsManager.PlayClick();
            var session = GameSessionState.Instance;
            if (session.TryUpgradeHomesteadTier(out int newTier, out string errorCode))
            {
                AudioSettingsManager.PlayCraftSuccess();
                session.SetStatus($"Đã nâng cấp Căn Cứ lên Cấp {newTier}!");
            }
            else
            {
                string errMsg = errorCode == "MAX_TIER_REACHED"
                    ? "Căn Cứ đã đạt cấp tối đa (Cấp 3)!"
                    : LocalizationManager.GetErrorMessage(errorCode);
                session.SetStatus(errMsg);
                session.PushToast(errMsg);
            }
            RefreshState();
        }

        private void OnExitClicked()
        {
            AudioSettingsManager.PlayClick();
            _controller?.ExitBuildMode();
            RefreshState();
        }

        private void OnLanguageChanged(GameLanguage _) => RefreshState();
        private void OnProfileUpdated() => RefreshState();
        private void OnHomesteadTierChanged(int _) => RefreshState();

        public void RefreshState()
        {
            if (_barRoot == null) return;

            bool active = _controller != null && _controller.IsBuildModeActive;
            if (_barRoot.activeSelf != active)
            {
                _barRoot.SetActive(active);
            }

            if (_titleText != null) _titleText.text = LocalizationManager.Get("ui.build_mode_active");
            if (_rotateBtnLabel != null) _rotateBtnLabel.text = LocalizationManager.Get("ui.rotate");
            if (_moveBtnLabel != null) _moveBtnLabel.text = LocalizationManager.Get("ui.move");
            if (_demolishBtnLabel != null) _demolishBtnLabel.text = LocalizationManager.Get("ui.demolish");
            if (_exitBtnLabel != null) _exitBtnLabel.text = LocalizationManager.Get("ui.exit_build");
            if (_refundHintText != null) _refundHintText.text = LocalizationManager.Get("ui.refund_half");

            var session = GameSessionState.HasInstance ? GameSessionState.Instance : null;
            int currentTier = session != null ? session.HomesteadTier : 1;
            if (_resourcesText != null)
            {
                long gold = session?.Profile?.Gold ?? 0;
                int wood = GetOwnedItemCount("mat_wood");
                int stone = GetOwnedItemCount("mat_stone");
                _resourcesText.text = $"Vàng: {gold}G  |  Gỗ: {wood}  |  Đá: {stone}  |  Căn Cứ Cấp {currentTier}/{GameSessionState.MaxHomesteadTier}";
            }

            if (_upgradeBaseBtn != null && _upgradeBaseBtnLabel != null)
            {
                if (currentTier < GameSessionState.MaxHomesteadTier && session != null)
                {
                    var cost = session.GetHomesteadTierCost(currentTier + 1);
                    _upgradeBaseBtnLabel.text = $"Nâng Nhà Cấp {cost.TargetTier} ({cost.GoldCost}G/{cost.WoodCost}Gỗ/{cost.StoneCost}Đá)";
                    _upgradeBaseBtn.interactable = true;
                }
                else
                {
                    _upgradeBaseBtnLabel.text = $"Trang Viên Cấp {currentTier} (Tối Đa)";
                    _upgradeBaseBtn.interactable = false;
                }
            }

            if (_controller != null && _rotationBadgeText != null)
            {
                string modeLabel = _controller.SelectedMode == HomesteadBuildTool.Move
                    ? LocalizationManager.Get("ui.move")
                    : (_controller.SelectedMode == HomesteadBuildTool.Demolish
                        ? LocalizationManager.Get("ui.demolish")
                        : LocalizationManager.Get("ui.place"));
                string dragBadge = _controller.SelectedMode == HomesteadBuildTool.Place
                                   && HomesteadBuildModeController.IsDragPaintable(_controller.SelectedStructure)
                    ? "  •  [Kéo đặt hàng loạt]"
                    : string.Empty;
                _rotationBadgeText.text = $"{modeLabel}  •  {_controller.CurrentRotationDegrees}°{dragBadge}";
            }

            if (_moveBtnBg != null)
            {
                _moveBtnBg.color = (_controller != null && _controller.SelectedMode == HomesteadBuildTool.Move)
                    ? AFUiTheme.ButtonActive
                    : AFUiTheme.ButtonDefault;
            }
            if (_demolishBtnBg != null)
            {
                _demolishBtnBg.color = (_controller != null && _controller.SelectedMode == HomesteadBuildTool.Demolish)
                    ? AFUiTheme.ButtonActive
                    : AFUiTheme.ButtonDanger;
            }

            for (int i = 0; i < _structureButtons.Count; i++)
            {
                var item = _structureButtons[i];
                item.NameLabel.text = LocalizationManager.GetStructureName(item.StructureType);

                bool isSelected = _controller != null
                                  && _controller.SelectedMode == HomesteadBuildTool.Place
                                  && _controller.SelectedStructure == item.StructureType;
                item.Background.color = isSelected ? AFUiTheme.ButtonActive : AFUiTheme.CardBackground;

                bool canAfford = BuildCostSummary(item.StructureType, out string costText);
                item.CostLabel.text = costText;
                item.CostLabel.color = canAfford ? AFUiTheme.TextSecondary : AFUiTheme.TextDanger;
            }
        }

        private static bool BuildCostSummary(HomesteadStructureType type, out string summary)
        {
            if (!GameCatalog.Structures.TryGetValue(type, out var def))
            {
                summary = "-";
                return true;
            }

            bool allMet = true;
            var sb = new StringBuilder();
            if (def.GoldCost > 0)
            {
                long ownedGold = GameSessionState.Instance?.Profile?.Gold ?? 0;
                if (ownedGold < def.GoldCost) allMet = false;
                sb.Append($"{def.GoldCost}g");
            }

            if (def.BuildCosts != null)
            {
                for (int i = 0; i < def.BuildCosts.Count; i++)
                {
                    var cost = def.BuildCosts[i];
                    int owned = GetOwnedItemCount(cost.ItemId);
                    if (GameCatalog.Items.TryGetValue(cost.ItemId, out var d) && d.Category == ItemCategory.Crop && d.CropQuality == CropQuality.Normal)
                    {
                        owned += GetOwnedItemCount(cost.ItemId + "_silver") + GetOwnedItemCount(cost.ItemId + "_gold");
                    }
                    if (owned < cost.Quantity) allMet = false;
                    if (sb.Length > 0) sb.Append(" | ");
                    sb.Append($"{LocalizationManager.GetItemName(cost.ItemId)} {owned}/{cost.Quantity}");
                }
            }

            summary = sb.Length > 0 ? sb.ToString() : "-";
            return allMet;
        }

        private static int GetOwnedItemCount(string itemId)
        {
            var inv = GameSessionState.Instance?.Profile?.Inventory;
            if (inv == null) return 0;
            for (int i = 0; i < inv.Count; i++)
            {
                if (inv[i].ItemId == itemId)
                {
                    return inv[i].Quantity;
                }
            }
            return 0;
        }
    }
}

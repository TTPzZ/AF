using System.Collections.Generic;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.Homestead;
using AF.Shared.Enums;
using AF.Shared.Math;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AF.Client.UI
{
    public class FarmSeedQuickbarUI : MonoBehaviour
    {
        public static FarmSeedQuickbarUI Instance { get; private set; }

        private struct SlotWidget
        {
            public string ItemId;
            public int SlotNumber;
            public Button Button;
            public Image Background;
            public TextMeshProUGUI Label;
        }

        private const int SlotsPerPage = 9;

        private GameObject _barRoot;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _pageButtonLabel;
        private readonly List<SlotWidget> _slots = new List<SlotWidget>(SlotsPerPage);
        private readonly string[] _orderedItems = BuildOrderedFarmItems();
        private int _pageIndex;
        private HomesteadBuildModeController _cachedBuildMode;
        private float _nextBuildScanTime;
        private HomesteadPlotInteractable[] _cachedPlots;
        private float _nextPlotScanTime;
        private PlayerCombatController _cachedPlayer;
        private float _nextPlayerScanTime;
        private const float PlotProximityRadius = 4.2f;

        public bool IsBarVisible => _barRoot != null && _barRoot.activeSelf;

        private int TotalPages => Mathf.Max(1, (_orderedItems.Length + SlotsPerPage - 1) / SlotsPerPage);

        private static string[] BuildOrderedFarmItems()
        {
            var list = new List<string>(FarmMath.AllSeedIds.Length + FarmMath.LegendarySeedIds.Length + FarmMath.AllFertilizerIds.Length);
            list.AddRange(FarmMath.AllSeedIds);
            list.AddRange(FarmMath.LegendarySeedIds);
            list.AddRange(FarmMath.AllFertilizerIds);
            return list.ToArray();
        }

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

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            if (GameSessionState.Instance != null)
            {
                GameSessionState.Instance.ProfileUpdated += RefreshSlots;
                GameSessionState.Instance.SelectedFarmItemChanged += RefreshSlots;
                GameSessionState.Instance.BuildModeChanged += OnBuildModeChanged;
            }
            SceneManager.sceneLoaded += OnSceneLoaded;
            RefreshVisibilityAndSlots();
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
            if (GameSessionState.Instance != null)
            {
                GameSessionState.Instance.ProfileUpdated -= RefreshSlots;
                GameSessionState.Instance.SelectedFarmItemChanged -= RefreshSlots;
                GameSessionState.Instance.BuildModeChanged -= OnBuildModeChanged;
            }
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            RefreshVisibilityOnly();
            if (_barRoot == null || !_barRoot.activeSelf) return;
            if (RpgMenuController.IsAnyInputFocused()) return;

            var kb = Keyboard.current;
            if (kb == null) return;

            Key[] numberKeys =
            {
                Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
                Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
            };
            for (int i = 0; i < numberKeys.Length; i++)
            {
                if (kb[numberKeys[i]].wasPressedThisFrame)
                {
                    int idx = _pageIndex * SlotsPerPage + i;
                    if (idx < _orderedItems.Length)
                    {
                        SelectSlotItem(_orderedItems[idx]);
                    }
                    break;
                }
            }
        }

        public void CyclePage()
        {
            _pageIndex = (_pageIndex + 1) % TotalPages;
            AudioSettingsManager.PlayClick();
            RefreshSlots();
        }

        public void EnsureBuilt()
        {
            var existing = transform.Find("FarmSeedQuickbar")?.gameObject;
            if (existing != null)
            {
                _barRoot = existing;
                BindExistingWidgets();
                if (_slots.Count == SlotsPerPage && _pageButtonLabel != null)
                {
                    RefreshVisibilityAndSlots();
                    return;
                }
                if (Application.isPlaying)
                {
                    _barRoot.name = "FarmSeedQuickbar_Obsolete";
                    Destroy(_barRoot);
                }
                else
                {
                    DestroyImmediate(_barRoot);
                }
            }

            BuildLayout();
            RefreshVisibilityAndSlots();
        }

        private void BindExistingWidgets()
        {
            _slots.Clear();
            _titleText = _barRoot.transform.Find("Title")?.GetComponent<TextMeshProUGUI>();
            var row = _barRoot.transform.Find("SlotsRow");
            if (row == null) return;

            for (int i = 0; i < SlotsPerPage; i++)
            {
                var child = row.Find($"Slot_{i}");
                if (child == null) continue;
                var btn = child.GetComponent<Button>();
                var bg = child.GetComponent<Image>();
                var lbl = child.Find("Label")?.GetComponent<TextMeshProUGUI>();
                if (btn != null && bg != null && lbl != null)
                {
                    int capturedSlot = i;
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() => SelectVisibleSlot(capturedSlot));
                    _slots.Add(new SlotWidget
                    {
                        ItemId = string.Empty,
                        SlotNumber = i + 1,
                        Button = btn,
                        Background = bg,
                        Label = lbl
                    });
                }
            }

            var pageChild = row.Find("PageBtn");
            if (pageChild != null)
            {
                var pageBtn = pageChild.GetComponent<Button>();
                _pageButtonLabel = pageChild.Find("Label")?.GetComponent<TextMeshProUGUI>();
                if (pageBtn != null)
                {
                    pageBtn.onClick.RemoveAllListeners();
                    pageBtn.onClick.AddListener(CyclePage);
                }
            }
        }

        private void BuildLayout()
        {
            var bar = AFUiTheme.CreatePanel(transform, "FarmSeedQuickbar", new Color(0.07f, 0.09f, 0.13f, 0.90f), true, AFUiTheme.BorderSubtle);
            _barRoot = bar.gameObject;
            bar.anchorMin = new Vector2(1f, 0f);
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(1f, 0f);
            bar.anchoredPosition = new Vector2(-16f, 16f);
            bar.sizeDelta = new Vector2(1060f, 76f);

            var vlg = bar.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(10, 10, 5, 6);
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;

            _titleText = AFUiTheme.CreateText(bar, "Title", string.Empty, 12f, true, AFUiTheme.TextGold);
            _titleText.gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;

            var row = AFUiTheme.CreateRect(bar, "SlotsRow");
            row.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 5f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            _slots.Clear();
            for (int i = 0; i < SlotsPerPage; i++)
            {
                int capturedSlot = i;
                var (btn, lbl, bg) = AFUiTheme.CreateButton(
                    row,
                    $"Slot_{i}",
                    string.Empty,
                    AFUiTheme.CardBackground,
                    () => SelectVisibleSlot(capturedSlot),
                    height: 40f,
                    fontSize: 11f);
                _slots.Add(new SlotWidget
                {
                    ItemId = string.Empty,
                    SlotNumber = i + 1,
                    Button = btn,
                    Background = bg,
                    Label = lbl
                });
            }

            var (pageBtn, pageLbl, _) = AFUiTheme.CreateButton(
                row,
                "PageBtn",
                "Page",
                AFUiTheme.ButtonDefault,
                CyclePage,
                height: 40f,
                fontSize: 11f);
            var pageLe = pageBtn.gameObject.AddComponent<LayoutElement>();
            pageLe.preferredWidth = 86f;
            pageLe.flexibleWidth = 0f;
            _pageButtonLabel = pageLbl;
        }

        private void SelectVisibleSlot(int slotIdx)
        {
            int idx = _pageIndex * SlotsPerPage + slotIdx;
            if (idx >= 0 && idx < _orderedItems.Length)
            {
                SelectSlotItem(_orderedItems[idx]);
            }
        }

        private void SelectSlotItem(string itemId)
        {
            AudioSettingsManager.PlayClick();
            GameSessionState.Instance.SetSelectedFarmItem(itemId);
            RefreshSlots();
        }

        private void OnLanguageChanged(GameLanguage _) => RefreshSlots();
        private void OnBuildModeChanged(bool _) => RefreshVisibilityOnly();
        private void OnSceneLoaded(Scene _, LoadSceneMode __) => RefreshVisibilityAndSlots();

        public void RefreshVisibilityAndSlots()
        {
            RefreshVisibilityOnly();
            RefreshSlots();
        }

        private void RefreshVisibilityOnly()
        {
            if (_barRoot == null) return;
            bool isHomestead = SceneManager.GetActiveScene().name == AFSceneNames.HomesteadScene;
            if (!isHomestead)
            {
                if (_barRoot.activeSelf) _barRoot.SetActive(false);
                return;
            }

            if (_cachedBuildMode == null && Time.unscaledTime >= _nextBuildScanTime)
            {
                _nextBuildScanTime = Time.unscaledTime + 0.5f;
                _cachedBuildMode = FindFirstObjectByType<HomesteadBuildModeController>();
            }
            bool buildMode = _cachedBuildMode != null && _cachedBuildMode.IsBuildModeActive;
            bool modalOpen = (RpgMenuController.Instance != null && RpgMenuController.Instance.IsOpen)
                             || (FarmHubModalUI.Instance != null && FarmHubModalUI.Instance.IsOpen)
                             || (FishingHubModalUI.Instance != null && FishingHubModalUI.Instance.IsOpen)
                             || (FishingMinigameUI.Instance != null && FishingMinigameUI.Instance.IsOpen)
                             || (ForgeHubModalUI.Instance != null && ForgeHubModalUI.Instance.IsOpen)
                             || (ForgeMinigameUI.Instance != null && ForgeMinigameUI.Instance.IsOpen)
                             || (CookingHubModalUI.Instance != null && CookingHubModalUI.Instance.IsOpen)
                             || (CookingMinigameUI.Instance != null && CookingMinigameUI.Instance.IsActive)
                             || (SkinSwitcherModalUI.Instance != null && SkinSwitcherModalUI.Instance.IsOpen);

            bool nearPlot = IsPlayerNearAnyFarmPlot();
            bool visible = !buildMode && !modalOpen && nearPlot;
            if (_barRoot.activeSelf != visible)
            {
                _barRoot.SetActive(visible);
            }
        }

        private bool IsPlayerNearAnyFarmPlot()
        {
            if ((_cachedPlayer == null || !_cachedPlayer.IsLocalControlActive) && Time.unscaledTime >= _nextPlayerScanTime)
            {
                _nextPlayerScanTime = Time.unscaledTime + 0.5f;
                var players = FindObjectsByType<PlayerCombatController>(FindObjectsSortMode.None);
                _cachedPlayer = null;
                for (int i = 0; i < players.Length; i++)
                {
                    if (players[i] != null && players[i].IsLocalControlActive)
                    {
                        _cachedPlayer = players[i];
                        break;
                    }
                }
            }
            if (_cachedPlayer == null) return false;

            if ((_cachedPlots == null || _cachedPlots.Length == 0) && Time.unscaledTime >= _nextPlotScanTime)
            {
                _nextPlotScanTime = Time.unscaledTime + 0.75f;
                _cachedPlots = FindObjectsByType<HomesteadPlotInteractable>(FindObjectsSortMode.None);
            }
            if (_cachedPlots == null || _cachedPlots.Length == 0) return false;

            Vector3 pPos = _cachedPlayer.transform.position;
            float maxSqr = PlotProximityRadius * PlotProximityRadius;
            for (int i = 0; i < _cachedPlots.Length; i++)
            {
                var plot = _cachedPlots[i];
                if (plot == null || !plot.gameObject.activeInHierarchy) continue;
                Vector3 d = plot.transform.position - pPos;
                d.y = 0f;
                if (d.sqrMagnitude <= maxSqr)
                {
                    return true;
                }
            }
            return false;
        }

        public void RefreshSlots()
        {
            if (_barRoot == null) return;
            var session = GameSessionState.Instance;
            string selected = session != null ? session.SelectedFarmItemId : "seed_wheat";

            if (_titleText != null)
            {
                _titleText.text = LocalizationManager.Format("ui.seed_bar_title", LocalizationManager.GetItemName(selected));
            }

            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                int itemIdx = _pageIndex * SlotsPerPage + i;
                if (itemIdx >= _orderedItems.Length)
                {
                    slot.ItemId = string.Empty;
                    slot.Button.interactable = false;
                    slot.Label.text = $"[{slot.SlotNumber}] —";
                    slot.Label.color = AFUiTheme.TextSecondary;
                    slot.Background.color = AFUiTheme.ButtonMuted;
                    _slots[i] = slot;
                    continue;
                }

                string itemId = _orderedItems[itemIdx];
                slot.ItemId = itemId;
                slot.Button.interactable = true;
                int qty = session != null ? session.GetInventoryQuantity(itemId) : 0;
                bool isSelected = itemId == selected;
                string shortName = ShortenName(LocalizationManager.GetItemName(itemId));
                slot.Label.text = $"[{slot.SlotNumber}] {shortName}\nx{qty}";
                slot.Label.color = qty > 0 ? AFUiTheme.TextPrimary : AFUiTheme.TextSecondary;
                slot.Background.color = isSelected
                    ? AFUiTheme.ButtonActive
                    : (qty > 0 ? AFUiTheme.CardBackground : AFUiTheme.ButtonMuted);
                _slots[i] = slot;
            }

            if (_pageButtonLabel != null)
            {
                _pageButtonLabel.text = LocalizationManager.Format("ui.seed_page_btn", _pageIndex + 1, TotalPages);
            }
        }

        private static string ShortenName(string full)
        {
            if (string.IsNullOrEmpty(full)) return string.Empty;
            string s = full.Replace("Hạt ", "").Replace("Phân Bón ", "Phân ").Replace(" Seed", "").Replace(" Fertilizer", "");
            return s.Length > 13 ? s.Substring(0, 12) + "…" : s;
        }
    }
}

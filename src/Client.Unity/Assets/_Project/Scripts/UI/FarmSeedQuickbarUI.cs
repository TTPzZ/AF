using System.Collections.Generic;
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

        private GameObject _barRoot;
        private TextMeshProUGUI _titleText;
        private readonly List<SlotWidget> _slots = new List<SlotWidget>(9);
        private readonly string[] _orderedItems = BuildOrderedFarmItems();
        private HomesteadBuildModeController _cachedBuildMode;
        private float _nextBuildScanTime;

        private static string[] BuildOrderedFarmItems()
        {
            var list = new List<string>(FarmMath.AllSeedIds.Length + FarmMath.AllFertilizerIds.Length);
            list.AddRange(FarmMath.AllSeedIds);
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
            for (int i = 0; i < numberKeys.Length && i < _orderedItems.Length; i++)
            {
                if (kb[numberKeys[i]].wasPressedThisFrame)
                {
                    SelectSlotItem(_orderedItems[i]);
                    break;
                }
            }
        }

        public void EnsureBuilt()
        {
            var existing = transform.Find("FarmSeedQuickbar")?.gameObject;
            if (existing != null)
            {
                _barRoot = existing;
                BindExistingWidgets();
                if (_slots.Count == _orderedItems.Length)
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

            for (int i = 0; i < _orderedItems.Length; i++)
            {
                string itemId = _orderedItems[i];
                var child = row.Find($"Slot_{itemId}");
                if (child == null) continue;
                var btn = child.GetComponent<Button>();
                var bg = child.GetComponent<Image>();
                var lbl = child.Find("Label")?.GetComponent<TextMeshProUGUI>();
                if (btn != null && bg != null && lbl != null)
                {
                    string captured = itemId;
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() => SelectSlotItem(captured));
                    _slots.Add(new SlotWidget
                    {
                        ItemId = captured,
                        SlotNumber = i + 1,
                        Button = btn,
                        Background = bg,
                        Label = lbl
                    });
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
            for (int i = 0; i < _orderedItems.Length; i++)
            {
                string itemId = _orderedItems[i];
                string captured = itemId;
                var (btn, lbl, bg) = AFUiTheme.CreateButton(
                    row,
                    $"Slot_{itemId}",
                    string.Empty,
                    AFUiTheme.CardBackground,
                    () => SelectSlotItem(captured),
                    height: 40f,
                    fontSize: 11f);
                _slots.Add(new SlotWidget
                {
                    ItemId = itemId,
                    SlotNumber = i + 1,
                    Button = btn,
                    Background = bg,
                    Label = lbl
                });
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
            if (isHomestead && _cachedBuildMode == null && Time.unscaledTime >= _nextBuildScanTime)
            {
                _nextBuildScanTime = Time.unscaledTime + 0.5f;
                _cachedBuildMode = FindFirstObjectByType<HomesteadBuildModeController>();
            }
            bool buildMode = _cachedBuildMode != null && _cachedBuildMode.IsBuildModeActive;
            bool modalOpen = (RpgMenuController.Instance != null && RpgMenuController.Instance.IsOpen)
                             || (FarmHubModalUI.Instance != null && FarmHubModalUI.Instance.IsOpen)
                             || (FishingMinigameUI.Instance != null && FishingMinigameUI.Instance.IsOpen);
            bool visible = isHomestead && !buildMode && !modalOpen;
            if (_barRoot.activeSelf != visible)
            {
                _barRoot.SetActive(visible);
            }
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
                int qty = session != null ? session.GetInventoryQuantity(slot.ItemId) : 0;
                bool isSelected = slot.ItemId == selected;
                string shortName = ShortenName(LocalizationManager.GetItemName(slot.ItemId));
                slot.Label.text = $"[{slot.SlotNumber}] {shortName}\nx{qty}";
                slot.Label.color = qty > 0 ? AFUiTheme.TextPrimary : AFUiTheme.TextSecondary;
                slot.Background.color = isSelected
                    ? AFUiTheme.ButtonActive
                    : (qty > 0 ? AFUiTheme.CardBackground : AFUiTheme.ButtonMuted);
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

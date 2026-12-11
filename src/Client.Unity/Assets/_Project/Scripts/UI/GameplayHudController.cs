using System;
using System.Collections.Generic;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.Homestead;
using AF.Client.Network;
using AF.Shared.Enums;
using AF.Shared.Math;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AF.Client.UI
{
    public class GameplayHudController : MonoBehaviour
    {
        public static GameplayHudController Instance { get; private set; }

        private struct ToastEntry
        {
            public string Message;
            public float ExpiresAtRealtime;
        }

        private RectTransform _hudRoot;

        // Top-Left
        private TextMeshProUGUI _farmBannerText;
        private TextMeshProUGUI _playerHeaderText;
        private TextMeshProUGUI _networkBadgeText;
        private Image _hpFill;
        private TextMeshProUGUI _hpLabel;
        private Image _staminaFill;
        private TextMeshProUGUI _staminaLabel;
        private TextMeshProUGUI _buffText;
        private TextMeshProUGUI _tripLootText;
        private TextMeshProUGUI _weaponLoadoutText;
        private TextMeshProUGUI _flaskStatusText;

        // Top-Center Boss + Visitor Banner
        private GameObject _bossPanel;
        private TextMeshProUGUI _bossNameText;
        private TextMeshProUGUI _bossPhaseBadge;
        private Image _bossHpFill;
        private TextMeshProUGUI _bossHpLabel;
        private GameObject _visitorBanner;
        private TextMeshProUGUI _visitorBannerText;

        // Bottom-Center Interact Prompt
        private GameObject _interactPill;
        private TextMeshProUGUI _interactText;

        // Top-Right Status & Toast Feed
        private TextMeshProUGUI _statusHeaderTitle;
        private TextMeshProUGUI _statusCurrentText;
        private TextMeshProUGUI _toastFeedText;
        private TextMeshProUGUI _openRpgBtnLabel;
        private GameObject _openFarmBtn;
        private TextMeshProUGUI _openFarmBtnLabel;
        private TextMeshProUGUI _openFishBtnLabel;
        private TextMeshProUGUI _openForgeBtnLabel;
        private TextMeshProUGUI _openCookBtnLabel;

        // Bottom-Left Hotkeys Legend
        private TextMeshProUGUI _hotkeysText;

        private readonly List<ToastEntry> _toasts = new List<ToastEntry>(6);
        private readonly Collider[] _overlapBuffer = new Collider[32];
        private SignalRWebSocketClient _cachedSignalR;
        private PlayerCombatController _cachedPlayer;
        private BossTelegraphAI _cachedBoss;
        private float _nextFindTimer;
        private float _nextPromptScanTimer;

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
                GameSessionState.Instance.ProfileUpdated += OnSessionChanged;
                GameSessionState.Instance.StatusChanged += OnStatusChanged;
                GameSessionState.Instance.ToastRequested += OnToastRequested;
                GameSessionState.Instance.TripLootUpdated += OnSessionChanged;
                GameSessionState.Instance.HomesteadUpdated += OnSessionChanged;
                GameSessionState.Instance.ActiveWeaponChanged += OnSessionChanged;
            }
            RefreshLocalization();
            RefreshDynamicHud();
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
            if (GameSessionState.Instance != null)
            {
                GameSessionState.Instance.ProfileUpdated -= OnSessionChanged;
                GameSessionState.Instance.StatusChanged -= OnStatusChanged;
                GameSessionState.Instance.ToastRequested -= OnToastRequested;
                GameSessionState.Instance.TripLootUpdated -= OnSessionChanged;
                GameSessionState.Instance.HomesteadUpdated -= OnSessionChanged;
                GameSessionState.Instance.ActiveWeaponChanged -= OnSessionChanged;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void EnsureBuilt()
        {
            var existing = transform.Find("HudRoot") as RectTransform;
            if (existing != null)
            {
                _hudRoot = existing;
                BindExistingWidgets();
                if (_farmBannerText != null && _playerHeaderText != null && _hpFill != null && _bossPanel != null && _interactPill != null && _openFishBtnLabel != null && _openForgeBtnLabel != null && _openCookBtnLabel != null)
                {
                    return;
                }
                AFUiTheme.ClearChildren(_hudRoot);
            }
            else
            {
                _hudRoot = AFUiTheme.CreateRect(transform, "HudRoot");
                AFUiTheme.Stretch(_hudRoot);
            }

            BuildTopLeftPanel();
            BuildTopCenterBossAndVisitor();
            BuildBottomCenterInteractPrompt();
            BuildTopRightStatusFeed();
            BuildBottomLeftHotkeys();
            RefreshLocalization();
        }

        private void BindExistingWidgets()
        {
            _farmBannerText = _hudRoot.Find("TopLeftPanel/FarmBanner")?.GetComponent<TextMeshProUGUI>();
            _playerHeaderText = _hudRoot.Find("TopLeftPanel/PlayerHeader")?.GetComponent<TextMeshProUGUI>();
            _networkBadgeText = _hudRoot.Find("TopLeftPanel/NetworkBadge")?.GetComponent<TextMeshProUGUI>();
            _hpFill = _hudRoot.Find("TopLeftPanel/HpBar/Fill")?.GetComponent<Image>();
            _hpLabel = _hudRoot.Find("TopLeftPanel/HpBar/Label")?.GetComponent<TextMeshProUGUI>();
            _staminaFill = _hudRoot.Find("TopLeftPanel/StaminaBar/Fill")?.GetComponent<Image>();
            _staminaLabel = _hudRoot.Find("TopLeftPanel/StaminaBar/Label")?.GetComponent<TextMeshProUGUI>();
            _buffText = _hudRoot.Find("TopLeftPanel/BuffRow/BuffLabel")?.GetComponent<TextMeshProUGUI>();
            _tripLootText = _hudRoot.Find("TopLeftPanel/BuffRow/TripLootLabel")?.GetComponent<TextMeshProUGUI>();
            _weaponLoadoutText = _hudRoot.Find("TopLeftPanel/CombatLoadoutRow/WeaponLabel")?.GetComponent<TextMeshProUGUI>();
            _flaskStatusText = _hudRoot.Find("TopLeftPanel/CombatLoadoutRow/FlaskLabel")?.GetComponent<TextMeshProUGUI>();

            _bossPanel = _hudRoot.Find("BossHudPanel")?.gameObject;
            if (_bossPanel != null)
            {
                _bossNameText = _bossPanel.transform.Find("HeaderRow/BossName")?.GetComponent<TextMeshProUGUI>();
                _bossPhaseBadge = _bossPanel.transform.Find("HeaderRow/BossPhaseBadge")?.GetComponent<TextMeshProUGUI>();
                _bossHpFill = _bossPanel.transform.Find("BossHpBar/Fill")?.GetComponent<Image>();
                _bossHpLabel = _bossPanel.transform.Find("BossHpBar/Label")?.GetComponent<TextMeshProUGUI>();
            }

            _visitorBanner = _hudRoot.Find("VisitorBanner")?.gameObject;
            if (_visitorBanner != null)
            {
                _visitorBannerText = _visitorBanner.transform.Find("VisitorLabel")?.GetComponent<TextMeshProUGUI>();
            }

            _interactPill = _hudRoot.Find("InteractPromptPill")?.gameObject;
            if (_interactPill != null)
            {
                _interactText = _interactPill.transform.Find("InteractLabel")?.GetComponent<TextMeshProUGUI>();
            }

            _statusHeaderTitle = _hudRoot.Find("StatusFeedPanel/HeaderRow/Title")?.GetComponent<TextMeshProUGUI>();
            _openFarmBtn = _hudRoot.Find("StatusFeedPanel/HeaderRow/OpenFarmButton")?.gameObject;
            _openFarmBtnLabel = _hudRoot.Find("StatusFeedPanel/HeaderRow/OpenFarmButton/Label")?.GetComponent<TextMeshProUGUI>();
            var farmBtn = _openFarmBtn != null ? _openFarmBtn.GetComponent<Button>() : null;
            if (farmBtn != null)
            {
                farmBtn.onClick.RemoveAllListeners();
                farmBtn.onClick.AddListener(OnOpenFarmClicked);
            }
            _openFishBtnLabel = _hudRoot.Find("StatusFeedPanel/HeaderRow/OpenFishButton/Label")?.GetComponent<TextMeshProUGUI>();
            var fishBtn = _hudRoot.Find("StatusFeedPanel/HeaderRow/OpenFishButton")?.GetComponent<Button>();
            if (fishBtn != null)
            {
                fishBtn.onClick.RemoveAllListeners();
                fishBtn.onClick.AddListener(OnOpenFishClicked);
            }
            _openForgeBtnLabel = _hudRoot.Find("StatusFeedPanel/HeaderRow/OpenForgeButton/Label")?.GetComponent<TextMeshProUGUI>();
            var forgeBtn = _hudRoot.Find("StatusFeedPanel/HeaderRow/OpenForgeButton")?.GetComponent<Button>();
            if (forgeBtn != null)
            {
                forgeBtn.onClick.RemoveAllListeners();
                forgeBtn.onClick.AddListener(OnOpenForgeClicked);
            }
            _openCookBtnLabel = _hudRoot.Find("StatusFeedPanel/HeaderRow/OpenCookButton/Label")?.GetComponent<TextMeshProUGUI>();
            var cookBtn = _hudRoot.Find("StatusFeedPanel/HeaderRow/OpenCookButton")?.GetComponent<Button>();
            if (cookBtn != null)
            {
                cookBtn.onClick.RemoveAllListeners();
                cookBtn.onClick.AddListener(OnOpenCookClicked);
            }
            _openRpgBtnLabel = _hudRoot.Find("StatusFeedPanel/HeaderRow/OpenRpgButton/Label")?.GetComponent<TextMeshProUGUI>();
            var openBtn = _hudRoot.Find("StatusFeedPanel/HeaderRow/OpenRpgButton")?.GetComponent<Button>();
            if (openBtn != null)
            {
                openBtn.onClick.RemoveAllListeners();
                openBtn.onClick.AddListener(OnOpenRpgClicked);
            }
            _statusCurrentText = _hudRoot.Find("StatusFeedPanel/CurrentStatus")?.GetComponent<TextMeshProUGUI>();
            _toastFeedText = _hudRoot.Find("StatusFeedPanel/ToastFeed")?.GetComponent<TextMeshProUGUI>();

            _hotkeysText = _hudRoot.Find("HotkeysLegendPanel/HotkeysLabel")?.GetComponent<TextMeshProUGUI>();
        }

        private void BuildTopLeftPanel()
        {
            var panel = AFUiTheme.CreatePanel(_hudRoot, "TopLeftPanel", AFUiTheme.PanelBackground, true, AFUiTheme.BorderGold);
            panel.anchorMin = new Vector2(0f, 1f);
            panel.anchorMax = new Vector2(0f, 1f);
            panel.pivot = new Vector2(0f, 1f);
            panel.anchoredPosition = new Vector2(16f, -16f);
            panel.sizeDelta = new Vector2(460f, 190f);

            var vlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(12, 12, 10, 10);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = panel.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _farmBannerText = AFUiTheme.CreateText(panel, "FarmBanner", string.Empty, 13f, bold: true, color: AFUiTheme.TextGold);
            _farmBannerText.textWrappingMode = TextWrappingModes.NoWrap;
            _farmBannerText.enableAutoSizing = true;
            _farmBannerText.fontSizeMin = 10f;
            _farmBannerText.fontSizeMax = 13f;
            _farmBannerText.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;
            _farmBannerText.gameObject.SetActive(false);

            _playerHeaderText = AFUiTheme.CreateText(panel, "PlayerHeader", "Player | Gold: 0", 15f, bold: true, color: AFUiTheme.TextGold);
            _playerHeaderText.textWrappingMode = TextWrappingModes.NoWrap;
            _playerHeaderText.enableAutoSizing = true;
            _playerHeaderText.fontSizeMin = 11.5f;
            _playerHeaderText.fontSizeMax = 15.5f;
            _playerHeaderText.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            _networkBadgeText = AFUiTheme.CreateText(panel, "NetworkBadge", "Offline | SignalR: Off", 13f, bold: false, color: AFUiTheme.TextSecondary);
            _networkBadgeText.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

            (_hpFill, _hpLabel) = AFUiTheme.CreateProgressBar(panel, "HpBar", AFUiTheme.HpFill, 22f, 13f);
            (_staminaFill, _staminaLabel) = AFUiTheme.CreateProgressBar(panel, "StaminaBar", AFUiTheme.StaminaFill, 20f, 13f);

            var buffRow = AFUiTheme.CreateRect(panel, "BuffRow");
            buffRow.gameObject.AddComponent<LayoutElement>().minHeight = 22f;
            var hlg = buffRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            _buffText = AFUiTheme.CreateText(buffRow, "BuffLabel", string.Empty, 12.5f, false, AFUiTheme.TextSuccess);
            _buffText.textWrappingMode = TextWrappingModes.Normal;
            var buffLe = _buffText.gameObject.AddComponent<LayoutElement>();
            buffLe.flexibleWidth = 1f;

            _tripLootText = AFUiTheme.CreateText(buffRow, "TripLootLabel", string.Empty, 13f, true, AFUiTheme.TextWarning, TextAlignmentOptions.MidlineRight);
            var lootLe = _tripLootText.gameObject.AddComponent<LayoutElement>();
            lootLe.minWidth = 115f;

            var loadoutRow = AFUiTheme.CreateRect(panel, "CombatLoadoutRow");
            loadoutRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;
            var loadoutHlg = loadoutRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            loadoutHlg.spacing = 8f;
            loadoutHlg.childControlWidth = true;
            loadoutHlg.childControlHeight = true;
            loadoutHlg.childForceExpandWidth = false;

            _weaponLoadoutText = AFUiTheme.CreateText(loadoutRow, "WeaponLabel", string.Empty, 13f, true, AFUiTheme.TextGold);
            _weaponLoadoutText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            _flaskStatusText = AFUiTheme.CreateText(loadoutRow, "FlaskLabel", string.Empty, 13f, true, AFUiTheme.TextSuccess, TextAlignmentOptions.MidlineRight);
            _flaskStatusText.gameObject.AddComponent<LayoutElement>().minWidth = 130f;
        }

        private void BuildTopCenterBossAndVisitor()
        {
            var bossRt = AFUiTheme.CreatePanel(_hudRoot, "BossHudPanel", AFUiTheme.PanelBackground, true, AFUiTheme.BossHpFill);
            _bossPanel = bossRt.gameObject;
            bossRt.anchorMin = new Vector2(0.5f, 1f);
            bossRt.anchorMax = new Vector2(0.5f, 1f);
            bossRt.pivot = new Vector2(0.5f, 1f);
            bossRt.anchoredPosition = new Vector2(0f, -16f);
            bossRt.sizeDelta = new Vector2(540f, 76f);

            var vlg = bossRt.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 8, 10);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;

            var headerRow = AFUiTheme.CreateRect(bossRt, "HeaderRow");
            headerRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
            var hlg = headerRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            _bossNameText = AFUiTheme.CreateText(headerRow, "BossName", "Boss", 17f, true, AFUiTheme.TextPrimary);
            _bossNameText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            _bossPhaseBadge = AFUiTheme.CreateText(headerRow, "BossPhaseBadge", string.Empty, 14f, true, AFUiTheme.TextWarning, TextAlignmentOptions.MidlineRight);
            _bossPhaseBadge.gameObject.AddComponent<LayoutElement>().minWidth = 150f;

            (_bossHpFill, _bossHpLabel) = AFUiTheme.CreateProgressBar(bossRt, "BossHpBar", AFUiTheme.BossHpFill, 22f, 13f);
            _bossPanel.SetActive(false);

            var visitorRt = AFUiTheme.CreatePanel(_hudRoot, "VisitorBanner", new Color(0.16f, 0.24f, 0.36f, 0.94f), true, AFUiTheme.BorderGold);
            _visitorBanner = visitorRt.gameObject;
            visitorRt.anchorMin = new Vector2(0.5f, 1f);
            visitorRt.anchorMax = new Vector2(0.5f, 1f);
            visitorRt.pivot = new Vector2(0.5f, 1f);
            visitorRt.anchoredPosition = new Vector2(0f, -16f);
            visitorRt.sizeDelta = new Vector2(520f, 38f);
            _visitorBannerText = AFUiTheme.CreateText(visitorRt, "VisitorLabel", string.Empty, 14f, true, AFUiTheme.TextGold, TextAlignmentOptions.Center);
            AFUiTheme.Stretch(_visitorBannerText.rectTransform, 10f, 10f, 2f, 2f);
            _visitorBanner.SetActive(false);
        }

        private void BuildBottomCenterInteractPrompt()
        {
            var pill = AFUiTheme.CreatePanel(_hudRoot, "InteractPromptPill", new Color(0.07f, 0.09f, 0.13f, 0.95f), true, AFUiTheme.BorderGold);
            _interactPill = pill.gameObject;
            pill.anchorMin = new Vector2(0.5f, 0f);
            pill.anchorMax = new Vector2(0.5f, 0f);
            pill.pivot = new Vector2(0.5f, 0f);
            pill.anchoredPosition = new Vector2(0f, 96f);
            pill.sizeDelta = new Vector2(440f, 42f);

            _interactText = AFUiTheme.CreateText(pill, "InteractLabel", string.Empty, 16f, true, AFUiTheme.TextGold, TextAlignmentOptions.Center);
            AFUiTheme.Stretch(_interactText.rectTransform, 14f, 14f, 4f, 4f);
            _interactPill.SetActive(false);
        }

        private void BuildTopRightStatusFeed()
        {
            var panel = AFUiTheme.CreatePanel(_hudRoot, "StatusFeedPanel", AFUiTheme.PanelBackground, true, AFUiTheme.BorderSubtle);
            panel.anchorMin = new Vector2(1f, 1f);
            panel.anchorMax = new Vector2(1f, 1f);
            panel.pivot = new Vector2(1f, 1f);
            panel.anchoredPosition = new Vector2(-16f, -16f);
            panel.sizeDelta = new Vector2(680f, 160f);

            var vlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(12, 12, 10, 10);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = panel.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var headerRow = AFUiTheme.CreateRect(panel, "HeaderRow");
            headerRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 30f;
            var hlg = headerRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            _statusHeaderTitle = AFUiTheme.CreateText(headerRow, "Title", "Status", 14f, true, AFUiTheme.TextGold);
            _statusHeaderTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var (farmBtn, farmBtnLbl, _) = AFUiTheme.CreateButton(headerRow, "OpenFarmButton", "Farm [G]", AFUiTheme.ButtonSuccess, OnOpenFarmClicked, width: 98f, height: 28f, fontSize: 12f);
            _openFarmBtn = farmBtn.gameObject;
            _openFarmBtnLabel = farmBtnLbl;

            var (_, fishBtnLbl, _) = AFUiTheme.CreateButton(headerRow, "OpenFishButton", "Fishing [K]", AFUiTheme.ButtonDefault, OnOpenFishClicked, width: 96f, height: 28f, fontSize: 12f);
            _openFishBtnLabel = fishBtnLbl;

            var (_, forgeBtnLbl, _) = AFUiTheme.CreateButton(headerRow, "OpenForgeButton", "Forge [H]", AFUiTheme.ButtonDefault, OnOpenForgeClicked, width: 102f, height: 28f, fontSize: 12f);
            _openForgeBtnLabel = forgeBtnLbl;

            var (_, cookBtnLbl, _) = AFUiTheme.CreateButton(headerRow, "OpenCookButton", "Cook [J]", AFUiTheme.ButtonDefault, OnOpenCookClicked, width: 106f, height: 28f, fontSize: 12f);
            _openCookBtnLabel = cookBtnLbl;
            if (_openCookBtnLabel != null)
            {
                _openCookBtnLabel.enableAutoSizing = true;
                _openCookBtnLabel.fontSizeMin = 9.5f;
                _openCookBtnLabel.fontSizeMax = 12f;
            }

            var (_, btnLabel, _) = AFUiTheme.CreateButton(headerRow, "OpenRpgButton", "RPG [Tab]", AFUiTheme.ButtonActive, OnOpenRpgClicked, width: 88f, height: 28f, fontSize: 12f);
            _openRpgBtnLabel = btnLabel;

            _statusCurrentText = AFUiTheme.CreateText(panel, "CurrentStatus", "Ready", 14f, false, AFUiTheme.TextPrimary);
            var curLe = _statusCurrentText.gameObject.AddComponent<LayoutElement>();
            curLe.minHeight = 20f;

            _toastFeedText = AFUiTheme.CreateText(panel, "ToastFeed", string.Empty, 13f, false, AFUiTheme.TextSecondary);
            var toastLe = _toastFeedText.gameObject.AddComponent<LayoutElement>();
            toastLe.minHeight = 0f;
        }

        private void BuildBottomLeftHotkeys()
        {
            var panel = AFUiTheme.CreatePanel(_hudRoot, "HotkeysLegendPanel", new Color(0.06f, 0.08f, 0.11f, 0.86f), true, AFUiTheme.BorderSubtle);
            panel.anchorMin = new Vector2(0f, 0f);
            panel.anchorMax = new Vector2(0f, 0f);
            panel.pivot = new Vector2(0f, 0f);
            panel.anchoredPosition = new Vector2(16f, 16f);
            panel.sizeDelta = new Vector2(760f, 34f);

            _hotkeysText = AFUiTheme.CreateText(panel, "HotkeysLabel", string.Empty, 13f, false, AFUiTheme.TextSecondary, TextAlignmentOptions.MidlineLeft);
            AFUiTheme.Stretch(_hotkeysText.rectTransform, 12f, 12f, 2f, 2f);
        }

        private void OnOpenRpgClicked()
        {
            AudioSettingsManager.PlayClick();
            RpgMenuController.Instance?.Toggle();
        }

        private void OnOpenFarmClicked()
        {
            AudioSettingsManager.PlayClick();
            FarmHubModalUI.Instance?.Toggle();
        }

        private void OnOpenFishClicked()
        {
            AudioSettingsManager.PlayClick();
            FishingHubModalUI.Instance?.Toggle();
        }

        private void OnOpenForgeClicked()
        {
            AudioSettingsManager.PlayClick();
            ForgeHubModalUI.Instance?.Toggle();
        }

        private void OnOpenCookClicked()
        {
            AudioSettingsManager.PlayClick();
            CookingHubModalUI.Instance?.Toggle();
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            RefreshLocalization();
            RefreshDynamicHud();
            ScanInteractablePrompt();
        }

        private void OnSessionChanged()
        {
            RefreshDynamicHud();
        }

        private void OnStatusChanged(string msg)
        {
            if (_statusCurrentText != null)
            {
                _statusCurrentText.text = msg ?? string.Empty;
            }
        }

        private void OnToastRequested(string msg)
        {
            if (string.IsNullOrWhiteSpace(msg)) return;
            _toasts.Add(new ToastEntry
            {
                Message = msg,
                ExpiresAtRealtime = Time.realtimeSinceStartup + 6f
            });
            while (_toasts.Count > 4)
            {
                _toasts.RemoveAt(0);
            }
            UpdateToastText();
        }

        public void RefreshLocalization()
        {
            if (_statusHeaderTitle != null)
            {
                _statusHeaderTitle.text = LocalizationManager.Get("ui.status_feed");
            }
            if (_openRpgBtnLabel != null)
            {
                _openRpgBtnLabel.text = "[Tab] RPG";
            }
            if (_openFarmBtnLabel != null)
            {
                _openFarmBtnLabel.text = LocalizationManager.Get("ui.farm_hub_btn");
            }
            if (_openFishBtnLabel != null)
            {
                _openFishBtnLabel.text = LocalizationManager.Get("ui.fish_hub_btn");
            }
            if (_openForgeBtnLabel != null)
            {
                _openForgeBtnLabel.text = LocalizationManager.Get("ui.forge_hub_btn");
            }
            if (_openCookBtnLabel != null)
            {
                _openCookBtnLabel.text = LocalizationManager.Get("ui.cook_hub_btn");
            }
            if (_hotkeysText != null)
            {
                _hotkeysText.text = LocalizationManager.Get("ui.hotkeys_hint");
            }
            if (_bossNameText != null)
            {
                _bossNameText.text = LocalizationManager.Get("ui.boss_name");
            }
        }

        private void Update()
        {
            if (Time.unscaledTime >= _nextFindTimer)
            {
                _nextFindTimer = Time.unscaledTime + 0.5f;
                if (_cachedSignalR == null) _cachedSignalR = FindFirstObjectByType<SignalRWebSocketClient>();
                if (_cachedPlayer == null || !_cachedPlayer.IsLocalControlActive)
                {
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
                if (_cachedBoss == null) _cachedBoss = FindFirstObjectByType<BossTelegraphAI>();
            }

            RefreshDynamicHud();

            if (Time.unscaledTime >= _nextPromptScanTimer)
            {
                _nextPromptScanTimer = Time.unscaledTime + 0.1f;
                ScanInteractablePrompt();
            }

            if (_toasts.Count > 0)
            {
                bool removed = false;
                float now = Time.realtimeSinceStartup;
                for (int i = _toasts.Count - 1; i >= 0; i--)
                {
                    if (now >= _toasts[i].ExpiresAtRealtime)
                    {
                        _toasts.RemoveAt(i);
                        removed = true;
                    }
                }
                if (removed) UpdateToastText();
            }
        }

        private void RefreshDynamicHud()
        {
            var session = GameSessionState.Instance;
            if (session == null) return;

            string sceneName = SceneManager.GetActiveScene().name;
            string sceneLabel = sceneName == AFSceneNames.HomesteadScene
                ? LocalizationManager.Get("ui.scene_homestead")
                : (sceneName == AFSceneNames.BossArenaScene ? LocalizationManager.Get("ui.scene_boss") : sceneName);

            string playerName = session.IsAuthenticated && !string.IsNullOrWhiteSpace(session.Profile?.DisplayName)
                ? session.Profile.DisplayName
                : LocalizationManager.Get("ui.offline");
            long gold = session.Profile?.Gold ?? 0;

            bool showFarmBanner = sceneName == AFSceneNames.HomesteadScene && HomesteadDayNightController.Instance != null;
            if (_farmBannerText != null)
            {
                if (_farmBannerText.gameObject.activeSelf != showFarmBanner)
                {
                    _farmBannerText.gameObject.SetActive(showFarmBanner);
                }
                if (showFarmBanner)
                {
                    int day = session.MyHomestead != null ? Mathf.Max(1, session.MyHomestead.FarmDay) : 1;
                    string clock = HomesteadDayNightController.Instance.FormattedClock;
                    string phase = LocalizationManager.Get(HomesteadDayNightController.Instance.DayPhaseKey);
                    var weather = HomesteadWeatherController.Instance != null
                        ? HomesteadWeatherController.Instance.CurrentWeather
                        : (session.MyHomestead != null ? session.MyHomestead.Weather : AF.Shared.Enums.HomesteadWeather.Sunny);
                    string weatherLabel = LocalizationManager.Get($"weather.{weather}");
                    int farmRank = session.MyHomestead?.FarmProgress != null ? Mathf.Clamp(session.MyHomestead.FarmProgress.FarmRank, 1, 5) : 1;
                    string rankLabel = LocalizationManager.Get($"rank.{farmRank}");
                    _farmBannerText.text = $"{LocalizationManager.Format("ui.day_clock", day, clock, phase)}  •  {weatherLabel}  •  {rankLabel}";
                }
            }

            if (_playerHeaderText != null)
            {
                _playerHeaderText.text = $"{playerName}  •  {LocalizationManager.Get("ui.gold")}: {gold}  •  [{sceneLabel}]";
            }

            if (_openFarmBtn != null)
            {
                bool showFarmBtn = sceneName == AFSceneNames.HomesteadScene;
                if (_openFarmBtn.activeSelf != showFarmBtn) _openFarmBtn.SetActive(showFarmBtn);
            }

            if (_networkBadgeText != null)
            {
                var nm = NetworkManager.Singleton;
                string ngoStatus = (nm != null && nm.IsListening)
                    ? (nm.IsHost ? "Host" : "Client")
                    : LocalizationManager.Get("ui.offline");
                string srStatus = (_cachedSignalR != null && _cachedSignalR.IsConnected)
                    ? LocalizationManager.Get("ui.connected")
                    : LocalizationManager.Get("ui.disconnected");
                _networkBadgeText.text = $"NGO: {ngoStatus}  |  SignalR: {srStatus}";
            }

            float curHp = 100f;
            float maxHp = 100f;
            float curStam = 100f;
            float maxStam = 100f;
            if (_cachedPlayer != null)
            {
                curHp = _cachedPlayer.CombatModel.CurrentHp;
                maxHp = Mathf.Max(1f, _cachedPlayer.CombatModel.MaxHp);
                curStam = _cachedPlayer.CombatModel.CurrentStamina;
                maxStam = Mathf.Max(1f, _cachedPlayer.CombatModel.MaxStamina);
            }
            else
            {
                var eff = session.GetEffectiveCombatStats();
                maxHp = eff.MaxHp;
                curHp = maxHp;
                maxStam = eff.MaxStamina;
                curStam = maxStam;
            }

            if (_hpFill != null) _hpFill.fillAmount = Mathf.Clamp01(curHp / maxHp);
            if (_hpLabel != null) _hpLabel.text = $"{LocalizationManager.Get("ui.hp")}: {curHp:0}/{maxHp:0}";

            if (_staminaFill != null) _staminaFill.fillAmount = Mathf.Clamp01(curStam / maxStam);
            if (_staminaLabel != null) _staminaLabel.text = $"{LocalizationManager.Get("ui.stamina")}: {curStam:0}/{maxStam:0}";

            if (_buffText != null)
            {
                var buff = session.Profile?.ActiveBuff;
                var elixir = session.GetActiveElixir();
                bool hasFood = buff != null && !string.IsNullOrEmpty(buff.SourceItemId) && buff.ExpiresAtUtc > DateTime.UtcNow;
                bool hasElixir = elixir != null;

                if (hasFood || hasElixir)
                {
                    var parts = new List<string>(2);
                    if (hasFood)
                    {
                        TimeSpan remaining = buff.ExpiresAtUtc - DateTime.UtcNow;
                        string itemName = LocalizationManager.GetItemName(buff.SourceItemId);
                        parts.Add(LocalizationManager.Format("ui.buff_active", itemName, $"{Mathf.Max(0, (int)remaining.TotalMinutes):00}:{Mathf.Max(0, remaining.Seconds):00}"));
                    }
                    if (hasElixir)
                    {
                        TimeSpan remE = elixir.ExpiresAtUtc - DateTime.UtcNow;
                        parts.Add(LocalizationManager.Format("ui.cook_elixir_active", LocalizationManager.GetItemName(elixir.SourceItemId), LocalizationManager.Get($"ui.cook_quality_{elixir.Quality}"), $"{Mathf.Max(0, (int)remE.TotalMinutes):00}:{Mathf.Max(0, remE.Seconds):00}"));
                    }
                    _buffText.text = string.Join("\n", parts);
                    _buffText.color = AFUiTheme.TextSuccess;
                }
                else
                {
                    _buffText.text = LocalizationManager.Get("ui.buff_none");
                    _buffText.color = AFUiTheme.TextSecondary;
                }
            }

            if (_tripLootText != null)
            {
                _tripLootText.text = $"{LocalizationManager.Get("ui.trip_loot")}: {session.TripLoot.Count}";
            }

            if (_weaponLoadoutText != null)
            {
                var activeEq = session.GetActiveWeapon();
                var offhandEq = session.GetOffhandWeapon();
                var arch = session.GetActiveWeaponArchetype();
                string activeName = activeEq != null
                    ? LocalizationManager.GetItemName(activeEq.ItemId)
                    : LocalizationManager.Get("ui.weapon_starter_blade");
                string offhandName = offhandEq != null
                    ? LocalizationManager.GetItemName(offhandEq.ItemId)
                    : LocalizationManager.Get("ui.weapon_none");

                if (_cachedPlayer != null && _cachedPlayer.CombatModel.IsCharging)
                {
                    int pct = Mathf.Clamp(Mathf.RoundToInt((_cachedPlayer.CombatModel.ChargeElapsed / CombatMath.GreatswordChargeThresholdSec) * 100f), 0, 100);
                    string chargeTxt = _cachedPlayer.CombatModel.IsChargeReady
                        ? LocalizationManager.Get("ui.charge_ready")
                        : LocalizationManager.Format("ui.charging_pct", pct);
                    _weaponLoadoutText.text = $"{activeName}  •  {chargeTxt}";
                    _weaponLoadoutText.color = AFUiTheme.TextWarning;
                }
                else
                {
                    _weaponLoadoutText.text = $"{activeName} [{LocalizationManager.GetWeaponArchetypeName(arch)}]  •  {LocalizationManager.Format("ui.weapon_secondary_hint", offhandName)}";
                    _weaponLoadoutText.color = AFUiTheme.TextGold;
                }
            }

            if (_flaskStatusText != null)
            {
                int defMax = session.GetFlaskProfile().MaxCharges;
                int charges = _cachedPlayer != null ? _cachedPlayer.CombatModel.FlaskCharges : defMax;
                int maxCharges = _cachedPlayer != null ? _cachedPlayer.CombatModel.MaxFlaskCharges : defMax;
                if (_cachedPlayer != null && _cachedPlayer.CombatModel.IsDrinkingFlask)
                {
                    _flaskStatusText.text = LocalizationManager.Get("ui.flask_drinking");
                    _flaskStatusText.color = AFUiTheme.TextWarning;
                }
                else
                {
                    _flaskStatusText.text = LocalizationManager.Format("ui.flask_label", charges, maxCharges);
                    _flaskStatusText.color = charges > 0 ? AFUiTheme.TextSuccess : AFUiTheme.TextDanger;
                }
            }

            if (_statusCurrentText != null && string.IsNullOrEmpty(_statusCurrentText.text))
            {
                _statusCurrentText.text = session.LastStatusMessage;
            }

            UpdateBossHud(sceneName);
            UpdateVisitorBanner(session);
        }

        private void UpdateBossHud(string sceneName)
        {
            if (_bossPanel == null) return;

            bool showBoss = false;
            if (_cachedBoss != null && (sceneName == AFSceneNames.BossArenaScene || _cachedBoss.gameObject.activeInHierarchy))
            {
                float hp = (_cachedBoss.IsSpawned && !_cachedBoss.IsServer)
                    ? _cachedBoss.NetworkHp.Value
                    : _cachedBoss.Model.CurrentHp;
                float maxHp = (_cachedBoss.IsSpawned && !_cachedBoss.IsServer)
                    ? Mathf.Max(1f, _cachedBoss.NetworkMaxHp.Value)
                    : Mathf.Max(1f, _cachedBoss.Model.MaxHp);
                BossPhase phase = (_cachedBoss.IsSpawned && !_cachedBoss.IsServer)
                    ? (BossPhase)_cachedBoss.NetworkPhase.Value
                    : _cachedBoss.Model.Phase;
                bool isPhaseTwo = (_cachedBoss.IsSpawned && !_cachedBoss.IsServer)
                    ? _cachedBoss.NetworkIsPhaseTwo.Value
                    : _cachedBoss.Model.HasEnteredPhaseTwo;
                bool defeated = (!_cachedBoss.IsSpawned || _cachedBoss.IsServer)
                    ? _cachedBoss.Model.IsDefeated
                    : (phase == BossPhase.Defeated || hp <= 0f);

                if (!defeated && phase != BossPhase.Defeated && hp > 0f)
                {
                    showBoss = true;
                    if (_bossNameText != null)
                    {
                        string phaseLabel = LocalizationManager.Get(isPhaseTwo ? "ui.boss_phase2" : "ui.boss_phase1");
                        _bossNameText.text = $"{LocalizationManager.Get("ui.boss_name")}  •  {phaseLabel}";
                        _bossNameText.color = isPhaseTwo ? AFUiTheme.TextDanger : AFUiTheme.TextPrimary;
                    }
                    if (_bossHpFill != null) _bossHpFill.fillAmount = Mathf.Clamp01(hp / maxHp);
                    if (_bossHpLabel != null) _bossHpLabel.text = $"{hp:0}/{maxHp:0}";

                    if (_bossPhaseBadge != null)
                    {
                        if (phase == BossPhase.Staggered)
                        {
                            _bossPhaseBadge.text = LocalizationManager.Get("ui.boss_staggered");
                            _bossPhaseBadge.color = AFUiTheme.TextSuccess;
                        }
                        else
                        {
                            // Pure Dark Souls HUD: players read Boss weapon wind-up & glint instead of arcade HUD spoilers
                            _bossPhaseBadge.text = string.Empty;
                        }
                    }
                }
            }

            if (_bossPanel.activeSelf != showBoss)
            {
                _bossPanel.SetActive(showBoss);
            }
        }

        private void UpdateVisitorBanner(GameSessionState session)
        {
            if (_visitorBanner == null) return;
            var visited = session.VisitedHomestead;
            Guid myId = session.Profile != null ? session.Profile.Id : Guid.Empty;
            bool isVisiting = visited != null && visited.OwnerPlayerId != myId && (_bossPanel == null || !_bossPanel.activeSelf);

            if (_visitorBanner.activeSelf != isVisiting)
            {
                _visitorBanner.SetActive(isVisiting);
            }

            if (isVisiting && _visitorBannerText != null)
            {
                string ownerName = string.IsNullOrWhiteSpace(visited.OwnerDisplayName)
                    ? visited.OwnerPlayerId.ToString("N").Substring(0, 8)
                    : visited.OwnerDisplayName;
                _visitorBannerText.text = LocalizationManager.Format("ui.visitor_mode_banner", ownerName);
            }
        }

        private void ScanInteractablePrompt()
        {
            if (_interactPill == null || _interactText == null) return;

            bool modalBlocking = (RpgMenuController.Instance != null && RpgMenuController.Instance.IsOpen)
                                 || (FarmHubModalUI.Instance != null && FarmHubModalUI.Instance.IsOpen)
                                 || (FishingHubModalUI.Instance != null && FishingHubModalUI.Instance.IsOpen)
                                 || (FishingMinigameUI.Instance != null && FishingMinigameUI.Instance.IsOpen)
                                 || (ForgeHubModalUI.Instance != null && ForgeHubModalUI.Instance.IsOpen)
                                 || (ForgeMinigameUI.Instance != null && ForgeMinigameUI.Instance.IsOpen)
                                 || (CookingHubModalUI.Instance != null && CookingHubModalUI.Instance.IsOpen)
                                 || (CookingMinigameUI.Instance != null && CookingMinigameUI.Instance.IsActive);

            if (modalBlocking || _cachedPlayer == null)
            {
                if (_interactPill.activeSelf) _interactPill.SetActive(false);
                return;
            }

            int count = Physics.OverlapSphereNonAlloc(_cachedPlayer.transform.position, 2.8f, _overlapBuffer);
            IInteractable closest = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                var col = _overlapBuffer[i];
                if (col == null) continue;
                var interactable = col.GetComponentInParent<IInteractable>();
                if (interactable == null) continue;
                float d = Vector3.Distance(_cachedPlayer.transform.position, col.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    closest = interactable;
                }
            }

            if (closest == null || string.IsNullOrWhiteSpace(closest.InteractionPrompt))
            {
                if (_interactPill.activeSelf) _interactPill.SetActive(false);
                return;
            }

            string prompt = closest.InteractionPrompt;
            if (!prompt.StartsWith("[E]", StringComparison.OrdinalIgnoreCase))
            {
                prompt = LocalizationManager.Get("ui.interact_prefix") + prompt;
            }

            _interactText.text = prompt;
            if (!_interactPill.activeSelf) _interactPill.SetActive(true);
        }

        private void UpdateToastText()
        {
            if (_toastFeedText == null) return;
            if (_toasts.Count == 0)
            {
                _toastFeedText.text = string.Empty;
                return;
            }

            var lines = new string[_toasts.Count];
            for (int i = 0; i < _toasts.Count; i++)
            {
                lines[i] = "• " + _toasts[_toasts.Count - 1 - i].Message;
            }
            _toastFeedText.text = string.Join("\n", lines);
        }
    }
}

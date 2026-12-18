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
        private Image _topLeftPanelImage;
        private Outline _topLeftPanelOutline;
        private TextMeshProUGUI _farmBannerText;
        private TextMeshProUGUI _playerHeaderText;
        private GameObject _networkBadgeGo;
        private TextMeshProUGUI _networkBadgeText;
        private GameObject _hpBarGo;
        private Image _hpFill;
        private TextMeshProUGUI _hpLabel;
        private GameObject _staminaBarGo;
        private Image _staminaFill;
        private TextMeshProUGUI _staminaLabel;
        private GameObject _buffRowGo;
        private TextMeshProUGUI _buffText;
        private TextMeshProUGUI _tripLootText;
        private GameObject _combatLoadoutRowGo;
        private TextMeshProUGUI _weaponLoadoutText;
        private TextMeshProUGUI _flaskStatusText;
        private float _combatHudKeepAliveTimer;
        private const float CombatHudFadeDelaySec = 4.0f;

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
        private RectTransform _interactPillRect;
        private TextMeshProUGUI _interactText;

        // Top-Right Status & Toast Feed
        private RectTransform _statusPanelRect;
        private Image _statusPanelImage;
        private Outline _statusPanelOutline;
        private GameObject _statusHeaderRowGo;
        private TextMeshProUGUI _statusHeaderTitle;
        private TextMeshProUGUI _statusCurrentText;
        private TextMeshProUGUI _toastFeedText;
        private TextMeshProUGUI _openRpgBtnLabel;
        private GameObject _openFarmBtn;
        private TextMeshProUGUI _openFarmBtnLabel;
        private TextMeshProUGUI _openFishBtnLabel;
        private TextMeshProUGUI _openForgeBtnLabel;
        private TextMeshProUGUI _openCookBtnLabel;
        private TextMeshProUGUI _openSkinBtnLabel;

        // Bottom-Left Hotkeys Legend
        private GameObject _hotkeysPanelGo;
        private TextMeshProUGUI _hotkeysText;

        // Center Ranged Crosshair
        private GameObject _crosshairGo;
        private RectTransform _crosshairTopTick;
        private RectTransform _crosshairBottomTick;
        private RectTransform _crosshairLeftTick;
        private RectTransform _crosshairRightTick;
        private Image[] _crosshairImages;
        private HomesteadBuildModeController _cachedBuildMode;

        // Bottom-Center MOBA Circular Skill Bar
        private struct SkillSlotWidget
        {
            public RectTransform Root;
            public Image FillBg;
            public Image CooldownOverlay;
            public Image Rim;
            public TextMeshProUGUI KeyBadge;
            public TextMeshProUGUI SubLabel;
            public TextMeshProUGUI ChargeBadge;
        }

        private RectTransform _skillBarRect;
        private readonly SkillSlotWidget[] _skillSlots = new SkillSlotWidget[6];
        private static Sprite _circleFillSprite;
        private static Sprite _circleRingSprite;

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
            UpdateRangedCrosshair();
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
                if (_farmBannerText != null && _playerHeaderText != null && _hpFill != null && _bossPanel != null && _interactPill != null && _openFishBtnLabel != null && _openForgeBtnLabel != null && _openCookBtnLabel != null && _openSkinBtnLabel != null && _skillBarRect != null)
                {
                    if (_crosshairGo == null)
                    {
                        BuildRangedCrosshair();
                    }
                    ApplyCleanHudDefaults();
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
            BuildBottomCenterSkillBar();
            BuildRangedCrosshair();
            ApplyCleanHudDefaults();
            RefreshLocalization();
        }

        private void ApplyCleanHudDefaults()
        {
            if (_statusHeaderRowGo != null) _statusHeaderRowGo.SetActive(false);
            if (_statusCurrentText != null) _statusCurrentText.gameObject.SetActive(false);
            if (_statusPanelRect != null)
            {
                _statusPanelRect.sizeDelta = new Vector2(420f, 96f);
            }
            if (_hotkeysPanelGo != null) _hotkeysPanelGo.SetActive(false);
            if (_skillBarRect != null) _skillBarRect.gameObject.SetActive(false);
            if (_crosshairGo != null) _crosshairGo.SetActive(false);
            UpdateToastText();
        }

        private void BindExistingWidgets()
        {
            var topLeftRt = _hudRoot.Find("TopLeftPanel") as RectTransform;
            _topLeftPanelImage = topLeftRt != null ? topLeftRt.GetComponent<Image>() : null;
            _topLeftPanelOutline = topLeftRt != null ? topLeftRt.GetComponent<Outline>() : null;
            _farmBannerText = _hudRoot.Find("TopLeftPanel/FarmBanner")?.GetComponent<TextMeshProUGUI>();
            _playerHeaderText = _hudRoot.Find("TopLeftPanel/PlayerHeader")?.GetComponent<TextMeshProUGUI>();
            _networkBadgeText = _hudRoot.Find("TopLeftPanel/NetworkBadge")?.GetComponent<TextMeshProUGUI>();
            _networkBadgeGo = _networkBadgeText != null ? _networkBadgeText.gameObject : null;
            _hpBarGo = _hudRoot.Find("TopLeftPanel/HpBar")?.gameObject;
            _hpFill = _hudRoot.Find("TopLeftPanel/HpBar/Fill")?.GetComponent<Image>();
            _hpLabel = _hudRoot.Find("TopLeftPanel/HpBar/Label")?.GetComponent<TextMeshProUGUI>();
            _staminaBarGo = _hudRoot.Find("TopLeftPanel/StaminaBar")?.gameObject;
            _staminaFill = _hudRoot.Find("TopLeftPanel/StaminaBar/Fill")?.GetComponent<Image>();
            _staminaLabel = _hudRoot.Find("TopLeftPanel/StaminaBar/Label")?.GetComponent<TextMeshProUGUI>();
            _buffRowGo = _hudRoot.Find("TopLeftPanel/BuffRow")?.gameObject;
            _buffText = _hudRoot.Find("TopLeftPanel/BuffRow/BuffLabel")?.GetComponent<TextMeshProUGUI>();
            _tripLootText = _hudRoot.Find("TopLeftPanel/BuffRow/TripLootLabel")?.GetComponent<TextMeshProUGUI>();
            _combatLoadoutRowGo = _hudRoot.Find("TopLeftPanel/CombatLoadoutRow")?.gameObject;
            _weaponLoadoutText = _hudRoot.Find("TopLeftPanel/CombatLoadoutRow/WeaponLabel")?.GetComponent<TextMeshProUGUI>();
            _flaskStatusText = _hudRoot.Find("TopLeftPanel/CombatLoadoutRow/FlaskLabel")?.GetComponent<TextMeshProUGUI>();

            var interactRt = _hudRoot.Find("InteractPromptPill") as RectTransform;
            _interactPillRect = interactRt;
            _statusPanelRect = _hudRoot.Find("StatusFeedPanel") as RectTransform;
            _statusPanelImage = _statusPanelRect != null ? _statusPanelRect.GetComponent<Image>() : null;
            _statusPanelOutline = _statusPanelRect != null ? _statusPanelRect.GetComponent<Outline>() : null;
            _statusHeaderRowGo = _hudRoot.Find("StatusFeedPanel/HeaderRow")?.gameObject;
            _hotkeysPanelGo = _hudRoot.Find("HotkeysLegendPanel")?.gameObject;

            var existingCrosshair = _hudRoot.Find("RangedCrosshair") as RectTransform;
            if (existingCrosshair != null)
            {
                _crosshairGo = existingCrosshair.gameObject;
                _crosshairTopTick = existingCrosshair.Find("TickTop") as RectTransform;
                _crosshairBottomTick = existingCrosshair.Find("TickBottom") as RectTransform;
                _crosshairLeftTick = existingCrosshair.Find("TickLeft") as RectTransform;
                _crosshairRightTick = existingCrosshair.Find("TickRight") as RectTransform;
                _crosshairImages = existingCrosshair.GetComponentsInChildren<Image>(true);
            }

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
            _openSkinBtnLabel = _hudRoot.Find("StatusFeedPanel/HeaderRow/OpenSkinButton/Label")?.GetComponent<TextMeshProUGUI>();
            var skinBtn = _hudRoot.Find("StatusFeedPanel/HeaderRow/OpenSkinButton")?.GetComponent<Button>();
            if (skinBtn != null)
            {
                skinBtn.onClick.RemoveAllListeners();
                skinBtn.onClick.AddListener(OnOpenSkinClicked);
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
            _skillBarRect = _hudRoot.Find("ActionSkillBar") as RectTransform;
            if (_skillBarRect != null)
            {
                for (int i = 0; i < _skillSlots.Length; i++)
                {
                    var slotRt = _skillBarRect.Find($"SkillSlot_{i}") as RectTransform;
                    if (slotRt == null) continue;
                    _skillSlots[i] = new SkillSlotWidget
                    {
                        Root = slotRt,
                        FillBg = slotRt.Find("CircleBg")?.GetComponent<Image>(),
                        CooldownOverlay = slotRt.Find("CooldownOverlay")?.GetComponent<Image>(),
                        Rim = slotRt.Find("Rim")?.GetComponent<Image>(),
                        KeyBadge = slotRt.Find("KeyBadge/Label")?.GetComponent<TextMeshProUGUI>(),
                        SubLabel = slotRt.Find("SubLabel")?.GetComponent<TextMeshProUGUI>(),
                        ChargeBadge = slotRt.Find("ChargeBadge/Label")?.GetComponent<TextMeshProUGUI>()
                    };
                }
            }
        }

        private void BuildTopLeftPanel()
        {
            var panel = AFUiTheme.CreatePanel(_hudRoot, "TopLeftPanel", AFUiTheme.PanelBackground, true, AFUiTheme.BorderGold);
            _topLeftPanelImage = panel.GetComponent<Image>();
            _topLeftPanelOutline = panel.GetComponent<Outline>();
            panel.anchorMin = new Vector2(0f, 1f);
            panel.anchorMax = new Vector2(0f, 1f);
            panel.pivot = new Vector2(0f, 1f);
            panel.anchoredPosition = new Vector2(16f, -16f);
            panel.sizeDelta = new Vector2(420f, 190f);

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
            _networkBadgeGo = _networkBadgeText.gameObject;
            _networkBadgeGo.AddComponent<LayoutElement>().preferredHeight = 20f;

            (_hpFill, _hpLabel) = AFUiTheme.CreateProgressBar(panel, "HpBar", AFUiTheme.HpFill, 22f, 13f);
            _hpBarGo = _hpFill != null ? _hpFill.transform.parent.gameObject : null;
            (_staminaFill, _staminaLabel) = AFUiTheme.CreateProgressBar(panel, "StaminaBar", AFUiTheme.StaminaFill, 20f, 13f);
            _staminaBarGo = _staminaFill != null ? _staminaFill.transform.parent.gameObject : null;

            var buffRow = AFUiTheme.CreateRect(panel, "BuffRow");
            _buffRowGo = buffRow.gameObject;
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
            _combatLoadoutRowGo = loadoutRow.gameObject;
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
            _interactPillRect = pill;
            pill.anchorMin = new Vector2(0.5f, 0f);
            pill.anchorMax = new Vector2(0.5f, 0f);
            pill.pivot = new Vector2(0.5f, 0f);
            pill.anchoredPosition = new Vector2(0f, 28f);
            pill.sizeDelta = new Vector2(440f, 42f);

            _interactText = AFUiTheme.CreateText(pill, "InteractLabel", string.Empty, 16f, true, AFUiTheme.TextGold, TextAlignmentOptions.Center);
            AFUiTheme.Stretch(_interactText.rectTransform, 14f, 14f, 4f, 4f);
            _interactPill.SetActive(false);
        }

        private void BuildTopRightStatusFeed()
        {
            var panel = AFUiTheme.CreatePanel(_hudRoot, "StatusFeedPanel", new Color(0.06f, 0.08f, 0.12f, 0.72f), true, AFUiTheme.BorderSubtle);
            _statusPanelRect = panel;
            _statusPanelImage = panel.GetComponent<Image>();
            _statusPanelOutline = panel.GetComponent<Outline>();
            panel.anchorMin = new Vector2(1f, 1f);
            panel.anchorMax = new Vector2(1f, 1f);
            panel.pivot = new Vector2(1f, 1f);
            panel.anchoredPosition = new Vector2(-16f, -16f);
            panel.sizeDelta = new Vector2(420f, 96f);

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
            _statusHeaderRowGo = headerRow.gameObject;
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

            var (_, skinBtnLbl, _) = AFUiTheme.CreateButton(headerRow, "OpenSkinButton", "Skins [C]", AFUiTheme.ButtonDefault, OnOpenSkinClicked, width: 102f, height: 28f, fontSize: 12f);
            _openSkinBtnLabel = skinBtnLbl;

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
            _hotkeysPanelGo = panel.gameObject;
            panel.anchorMin = new Vector2(0f, 0f);
            panel.anchorMax = new Vector2(0f, 0f);
            panel.pivot = new Vector2(0f, 0f);
            panel.anchoredPosition = new Vector2(16f, 16f);
            panel.sizeDelta = new Vector2(620f, 32f);

            _hotkeysText = AFUiTheme.CreateText(panel, "HotkeysLabel", string.Empty, 12f, false, AFUiTheme.TextSecondary, TextAlignmentOptions.MidlineLeft);
            AFUiTheme.Stretch(_hotkeysText.rectTransform, 10f, 10f, 2f, 2f);
            _hotkeysPanelGo.SetActive(false);
        }

        private void BuildRangedCrosshair()
        {
            if (_crosshairGo != null) return;

            var root = AFUiTheme.CreateRect(_hudRoot, "RangedCrosshair");
            _crosshairGo = root.gameObject;
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = Vector2.zero;
            root.sizeDelta = new Vector2(36f, 36f);

            Image CreatePart(string partName, Vector2 size, Vector2 pos, out RectTransform rt)
            {
                rt = AFUiTheme.CreateRect(root, partName);
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = pos;
                rt.sizeDelta = size;
                var img = rt.gameObject.AddComponent<Image>();
                img.color = new Color(1f, 1f, 1f, 0.42f);
                img.raycastTarget = false;
                return img;
            }

            var dot = CreatePart("CenterDot", new Vector2(3f, 3f), Vector2.zero, out _);
            var top = CreatePart("TickTop", new Vector2(1.5f, 6f), new Vector2(0f, 8.5f), out _crosshairTopTick);
            var bot = CreatePart("TickBottom", new Vector2(1.5f, 6f), new Vector2(0f, -8.5f), out _crosshairBottomTick);
            var left = CreatePart("TickLeft", new Vector2(6f, 1.5f), new Vector2(-8.5f, 0f), out _crosshairLeftTick);
            var right = CreatePart("TickRight", new Vector2(6f, 1.5f), new Vector2(8.5f, 0f), out _crosshairRightTick);
            _crosshairImages = new[] { dot, top, bot, left, right };
            _crosshairGo.SetActive(false);
        }

        private void BuildBottomCenterSkillBar()
        {
            EnsureCircleSprites();

            var bar = AFUiTheme.CreatePanel(_hudRoot, "ActionSkillBar", new Color(0.05f, 0.07f, 0.11f, 0.82f), true, AFUiTheme.BorderGold);
            _skillBarRect = bar;
            bar.anchorMin = new Vector2(0.5f, 0f);
            bar.anchorMax = new Vector2(0.5f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = new Vector2(0f, 22f);
            bar.sizeDelta = new Vector2(468f, 84f);

            var hlg = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 14, 6, 16);
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            (string key, Color col, Action onClick, bool hasCharge)[] defs =
            {
                ("LMB", new Color(0.20f, 0.56f, 0.84f, 0.96f), () => _cachedPlayer?.TriggerAttack(false), false),
                ("RMB", new Color(0.56f, 0.42f, 0.22f, 0.96f), () => _cachedPlayer?.TriggerParry(), false),
                ("SPC", new Color(0.18f, 0.52f, 0.62f, 0.96f), () => _cachedPlayer?.TriggerDodge(), false),
                ("F", new Color(0.18f, 0.60f, 0.32f, 0.96f), () => _cachedPlayer?.TriggerFlask(), true),
                ("Q", new Color(0.42f, 0.28f, 0.68f, 0.96f), () => _cachedPlayer?.TriggerSwapWeapon(), false),
                ("SHF", new Color(0.54f, 0.46f, 0.20f, 0.96f), null, false)
            };

            for (int i = 0; i < defs.Length; i++)
            {
                var def = defs[i];
                var slotRt = AFUiTheme.CreateRect(bar, $"SkillSlot_{i}");
                slotRt.sizeDelta = new Vector2(60f, 60f);

                var circleGo = new GameObject("CircleBg");
                circleGo.transform.SetParent(slotRt, false);
                var bgImg = circleGo.AddComponent<Image>();
                bgImg.sprite = _circleFillSprite;
                bgImg.color = def.col;
                AFUiTheme.Stretch(bgImg.rectTransform);

                var cdGo = new GameObject("CooldownOverlay");
                cdGo.transform.SetParent(slotRt, false);
                var cdImg = cdGo.AddComponent<Image>();
                cdImg.sprite = _circleFillSprite;
                cdImg.color = new Color(0.02f, 0.03f, 0.06f, 0.72f);
                cdImg.type = Image.Type.Filled;
                cdImg.fillMethod = Image.FillMethod.Radial360;
                cdImg.fillOrigin = (int)Image.Origin360.Top;
                cdImg.fillClockwise = false;
                cdImg.fillAmount = 0f;
                cdImg.raycastTarget = false;
                AFUiTheme.Stretch(cdImg.rectTransform);

                var rimGo = new GameObject("Rim");
                rimGo.transform.SetParent(slotRt, false);
                var rimImg = rimGo.AddComponent<Image>();
                rimImg.sprite = _circleRingSprite;
                rimImg.color = new Color(0.82f, 0.74f, 0.48f, 0.95f);
                rimImg.raycastTarget = false;
                AFUiTheme.Stretch(rimImg.rectTransform);

                var keyBadge = AFUiTheme.CreatePanel(slotRt, "KeyBadge", new Color(0.08f, 0.10f, 0.16f, 0.95f), true, AFUiTheme.BorderSubtle);
                keyBadge.anchorMin = new Vector2(0.5f, 0f);
                keyBadge.anchorMax = new Vector2(0.5f, 0f);
                keyBadge.pivot = new Vector2(0.5f, 0.5f);
                keyBadge.anchoredPosition = new Vector2(0f, 4f);
                keyBadge.sizeDelta = new Vector2(36f, 16f);
                var keyLbl = AFUiTheme.CreateText(keyBadge, "Label", def.key, 10f, true, AFUiTheme.TextGold, TextAlignmentOptions.Center);
                AFUiTheme.Stretch(keyLbl.rectTransform);

                var subLbl = AFUiTheme.CreateText(slotRt, "SubLabel", string.Empty, 10.5f, true, Color.white, TextAlignmentOptions.Center);
                subLbl.rectTransform.anchorMin = new Vector2(0f, 0.25f);
                subLbl.rectTransform.anchorMax = new Vector2(1f, 0.85f);
                subLbl.rectTransform.offsetMin = new Vector2(2f, 0f);
                subLbl.rectTransform.offsetMax = new Vector2(-2f, 0f);

                TextMeshProUGUI chargeLbl = null;
                if (def.hasCharge)
                {
                    var badge = AFUiTheme.CreatePanel(slotRt, "ChargeBadge", new Color(0.12f, 0.48f, 0.24f, 0.98f), true, AFUiTheme.BorderGold);
                    badge.anchorMin = new Vector2(1f, 1f);
                    badge.anchorMax = new Vector2(1f, 1f);
                    badge.pivot = new Vector2(0.5f, 0.5f);
                    badge.anchoredPosition = new Vector2(-6f, -6f);
                    badge.sizeDelta = new Vector2(20f, 20f);
                    chargeLbl = AFUiTheme.CreateText(badge, "Label", "3", 11f, true, Color.white, TextAlignmentOptions.Center);
                    AFUiTheme.Stretch(chargeLbl.rectTransform);
                }

                if (def.onClick != null)
                {
                    var btn = slotRt.gameObject.AddComponent<Button>();
                    btn.targetGraphic = bgImg;
                    var captured = def.onClick;
                    btn.onClick.AddListener(() => captured());
                }

                _skillSlots[i] = new SkillSlotWidget
                {
                    Root = slotRt,
                    FillBg = bgImg,
                    CooldownOverlay = cdImg,
                    Rim = rimImg,
                    KeyBadge = keyLbl,
                    SubLabel = subLbl,
                    ChargeBadge = chargeLbl
                };
            }
        }

        private static void EnsureCircleSprites()
        {
            if (_circleFillSprite != null && _circleRingSprite != null) return;
            const int size = 64;

            if (_circleFillSprite == null)
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var px = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    float ny = ((float)y / (size - 1)) * 2f - 1f;
                    for (int x = 0; x < size; x++)
                    {
                        float nx = ((float)x / (size - 1)) * 2f - 1f;
                        float r = Mathf.Sqrt(nx * nx + ny * ny);
                        float a = 1f - Mathf.SmoothStep(0.90f, 0.98f, r);
                        px[y * size + x] = new Color(1f, 1f, 1f, a);
                    }
                }
                tex.SetPixels(px);
                tex.Apply();
                _circleFillSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            }

            if (_circleRingSprite == null)
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var px = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    float ny = ((float)y / (size - 1)) * 2f - 1f;
                    for (int x = 0; x < size; x++)
                    {
                        float nx = ((float)x / (size - 1)) * 2f - 1f;
                        float r = Mathf.Sqrt(nx * nx + ny * ny);
                        float outer = 1f - Mathf.SmoothStep(0.92f, 0.99f, r);
                        float inner = Mathf.SmoothStep(0.78f, 0.85f, r);
                        px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(outer * inner));
                    }
                }
                tex.SetPixels(px);
                tex.Apply();
                _circleRingSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            }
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

        private void OnOpenSkinClicked()
        {
            AudioSettingsManager.PlayClick();
            if (SkinSwitcherModalUI.Instance == null)
            {
                var uiRoot = GameObject.Find("AFUIRoot");
                if (uiRoot != null) uiRoot.AddComponent<SkinSwitcherModalUI>();
            }
            SkinSwitcherModalUI.Instance?.Toggle();
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            RefreshLocalization();
            RefreshDynamicHud();
            UpdateRangedCrosshair();
            ScanInteractablePrompt();
        }

        private void OnSessionChanged()
        {
            RefreshDynamicHud();
            UpdateRangedCrosshair();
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
                ExpiresAtRealtime = Time.realtimeSinceStartup + 3.5f
            });
            while (_toasts.Count > 3)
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
            if (_openSkinBtnLabel != null)
            {
                _openSkinBtnLabel.text = LocalizationManager.Get("ui.skin_switcher_btn");
            }
            if (_hotkeysText != null)
            {
                _hotkeysText.text = LocalizationManager.Get("ui.hotkeys_hint");
            }
            if (_bossNameText != null)
            {
                _bossNameText.text = LocalizationManager.Get("ui.boss_name");
            }
            string[] skillKeys = { "ui.skill_attack", "ui.skill_parry", "ui.skill_dodge", "ui.skill_flask", "ui.skill_swap", "ui.skill_sprint" };
            for (int i = 0; i < skillKeys.Length && i < _skillSlots.Length; i++)
            {
                if (_skillSlots[i].SubLabel != null)
                {
                    _skillSlots[i].SubLabel.text = LocalizationManager.Get(skillKeys[i]);
                }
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
            UpdateRangedCrosshair();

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
                bool ngoActive = nm != null && nm.IsListening;
                bool srConnected = _cachedSignalR != null && _cachedSignalR.IsConnected;
                bool showNet = ngoActive || srConnected;
                if (_networkBadgeGo != null && _networkBadgeGo.activeSelf != showNet)
                {
                    _networkBadgeGo.SetActive(showNet);
                }
                if (showNet)
                {
                    string ngoStatus = ngoActive
                        ? (nm.IsHost ? "Host" : "Client")
                        : LocalizationManager.Get("ui.offline");
                    string srStatus = srConnected
                        ? LocalizationManager.Get("ui.connected")
                        : LocalizationManager.Get("ui.disconnected");
                    _networkBadgeText.text = $"NGO: {ngoStatus}  |  SignalR: {srStatus}";
                }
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

            // Elden Ring Auto-HUD: always visible in BossArenaScene; in HomesteadScene fades out 4s after combat ends
            bool isBossScene = sceneName == AFSceneNames.BossArenaScene;
            bool isInCombatAction = _cachedPlayer != null && (
                _cachedPlayer.CombatModel.IsAttacking
                || _cachedPlayer.CombatModel.IsParrying
                || _cachedPlayer.CombatModel.IsBlocking
                || _cachedPlayer.CombatModel.IsInvulnerable
                || _cachedPlayer.CombatModel.IsSprinting
                || _cachedPlayer.CombatModel.IsCharging
                || _cachedPlayer.CombatModel.IsDrinkingFlask
                || _cachedPlayer.CombatModel.IsIncapacitated
                || _cachedPlayer.CombatModel.IsGettingUp
                || _cachedPlayer.IsDrawingBow
                || curHp < maxHp - 0.5f
                || curStam < maxStam - 0.5f);

            if (isBossScene || isInCombatAction)
            {
                _combatHudKeepAliveTimer = CombatHudFadeDelaySec;
            }
            else if (_combatHudKeepAliveTimer > 0f)
            {
                _combatHudKeepAliveTimer = Mathf.Max(0f, _combatHudKeepAliveTimer - Time.unscaledDeltaTime);
            }

            bool showCombatHud = isBossScene || _combatHudKeepAliveTimer > 0f;
            if (_hpBarGo != null && _hpBarGo.activeSelf != showCombatHud) _hpBarGo.SetActive(showCombatHud);
            if (_staminaBarGo != null && _staminaBarGo.activeSelf != showCombatHud) _staminaBarGo.SetActive(showCombatHud);
            if (_buffRowGo != null && _buffRowGo.activeSelf != showCombatHud) _buffRowGo.SetActive(showCombatHud);
            if (_combatLoadoutRowGo != null && _combatLoadoutRowGo.activeSelf != showCombatHud) _combatLoadoutRowGo.SetActive(showCombatHud);

            if (_topLeftPanelImage != null)
            {
                _topLeftPanelImage.color = showCombatHud
                    ? AFUiTheme.PanelBackground
                    : new Color(0.06f, 0.08f, 0.12f, 0.52f);
            }
            if (_topLeftPanelOutline != null)
            {
                _topLeftPanelOutline.enabled = showCombatHud;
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

        private void UpdateRangedCrosshair()
        {
            if (_crosshairGo == null) return;

            if (_cachedBuildMode == null)
            {
                _cachedBuildMode = FindFirstObjectByType<HomesteadBuildModeController>();
            }
            bool buildActive = _cachedBuildMode != null && _cachedBuildMode.IsBuildModeActive;
            bool modalOpen = IsAnyUiModalBlocking();
            bool isRanged = _cachedPlayer != null
                && _cachedPlayer.IsLocalControlActive
                && !_cachedPlayer.CombatModel.IsDead
                && _cachedPlayer.CombatModel.ActiveArchetype == WeaponArchetype.RangedBowStaff
                && !modalOpen
                && !buildActive;

            if (_crosshairGo.activeSelf != isRanged)
            {
                _crosshairGo.SetActive(isRanged);
            }
            if (!isRanged) return;

            float charge01 = _cachedPlayer.BowDrawCharge01;
            float spread = _cachedPlayer.IsDrawingBow ? Mathf.Lerp(8.5f, 4.5f, charge01) : 8.5f;
            if (_crosshairTopTick != null) _crosshairTopTick.anchoredPosition = new Vector2(0f, spread);
            if (_crosshairBottomTick != null) _crosshairBottomTick.anchoredPosition = new Vector2(0f, -spread);
            if (_crosshairLeftTick != null) _crosshairLeftTick.anchoredPosition = new Vector2(-spread, 0f);
            if (_crosshairRightTick != null) _crosshairRightTick.anchoredPosition = new Vector2(spread, 0f);

            Color col = _cachedPlayer.IsDrawingBow
                ? Color.Lerp(new Color(1f, 1f, 1f, 0.65f), new Color(1f, 0.90f, 0.40f, 0.88f), charge01)
                : new Color(1f, 1f, 1f, 0.42f);
            if (_crosshairImages != null)
            {
                for (int i = 0; i < _crosshairImages.Length; i++)
                {
                    if (_crosshairImages[i] != null)
                    {
                        _crosshairImages[i].color = col;
                    }
                }
            }
        }

        private static bool IsAnyUiModalBlocking()
        {
            return (RpgMenuController.Instance != null && RpgMenuController.Instance.IsOpen)
                   || (FarmHubModalUI.Instance != null && FarmHubModalUI.Instance.IsOpen)
                   || (FishingHubModalUI.Instance != null && FishingHubModalUI.Instance.IsOpen)
                   || (FishingMinigameUI.Instance != null && FishingMinigameUI.Instance.IsOpen)
                   || (ForgeHubModalUI.Instance != null && ForgeHubModalUI.Instance.IsOpen)
                   || (ForgeMinigameUI.Instance != null && ForgeMinigameUI.Instance.IsOpen)
                   || (CookingHubModalUI.Instance != null && CookingHubModalUI.Instance.IsOpen)
                   || (CookingMinigameUI.Instance != null && CookingMinigameUI.Instance.IsActive)
                   || (SkinSwitcherModalUI.Instance != null && SkinSwitcherModalUI.Instance.IsOpen);
        }

        private void UpdateSkillActionBar(string sceneName)
        {
            if (_skillBarRect == null) return;

            // Keep clear above bottom-right FarmSeedQuickbar when in HomesteadScene
            float targetY = sceneName == AFSceneNames.HomesteadScene ? 104f : 22f;
            if (Mathf.Abs(_skillBarRect.anchoredPosition.y - targetY) > 0.5f)
            {
                _skillBarRect.anchoredPosition = new Vector2(0f, targetY);
            }

            if (_cachedPlayer == null) return;
            var cm = _cachedPlayer.CombatModel;

            // 0: Attack
            if (_skillSlots[0].CooldownOverlay != null)
            {
                float maxCd = Mathf.Max(0.15f, CombatMath.GetWeaponProfile(cm.ActiveArchetype).AttackCooldownSec);
                _skillSlots[0].CooldownOverlay.fillAmount = Mathf.Clamp01(cm.AttackCooldownTimer / maxCd);
                _skillSlots[0].Rim.color = cm.IsChargeReady
                    ? new Color(1.0f, 0.90f, 0.25f, 1f)
                    : (cm.IsCharging ? new Color(1.0f, 0.62f, 0.18f, 1f) : AFUiTheme.BorderGold);
            }

            // 1: Parry
            if (_skillSlots[1].CooldownOverlay != null)
            {
                _skillSlots[1].CooldownOverlay.fillAmount = cm.IsParrying ? 0f : (cm.IsInParryRecovery ? 0.65f : 0f);
                _skillSlots[1].Rim.color = cm.IsParrying ? new Color(1.0f, 0.88f, 0.25f, 1f) : AFUiTheme.BorderGold;
            }

            // 2: Dodge
            if (_skillSlots[2].CooldownOverlay != null)
            {
                bool enoughStam = cm.CurrentStamina >= CombatMath.DodgeStaminaCost;
                _skillSlots[2].CooldownOverlay.fillAmount = enoughStam ? 0f : Mathf.Clamp01(1f - cm.CurrentStamina / CombatMath.DodgeStaminaCost);
                _skillSlots[2].Rim.color = cm.IsInvulnerable ? new Color(0.35f, 0.95f, 1.0f, 1f) : AFUiTheme.BorderGold;
            }

            // 3: Flask
            if (_skillSlots[3].ChargeBadge != null)
            {
                _skillSlots[3].ChargeBadge.text = cm.FlaskCharges.ToString();
            }
            if (_skillSlots[3].CooldownOverlay != null)
            {
                _skillSlots[3].CooldownOverlay.fillAmount = cm.FlaskCharges <= 0 ? 1f : (cm.IsDrinkingFlask ? 0.5f : 0f);
            }

            // 4: Weapon Swap
            if (_skillSlots[4].FillBg != null)
            {
                _skillSlots[4].FillBg.color = cm.ActiveArchetype switch
                {
                    WeaponArchetype.HeavyGreatsword => new Color(0.68f, 0.44f, 0.16f, 0.96f),
                    WeaponArchetype.RangedBowStaff => new Color(0.18f, 0.56f, 0.72f, 0.96f),
                    _ => new Color(0.32f, 0.42f, 0.72f, 0.96f)
                };
            }

            // 5: Sprint
            if (_skillSlots[5].Rim != null)
            {
                _skillSlots[5].Rim.color = cm.IsSprinting ? new Color(0.45f, 0.95f, 0.48f, 1f) : AFUiTheme.BorderGold;
            }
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
                                 || (CookingMinigameUI.Instance != null && CookingMinigameUI.Instance.IsActive)
                                 || (SkinSwitcherModalUI.Instance != null && SkinSwitcherModalUI.Instance.IsOpen);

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

            if (_interactPillRect != null)
            {
                bool quickbarVisible = FarmSeedQuickbarUI.Instance != null && FarmSeedQuickbarUI.Instance.IsBarVisible;
                float targetY = quickbarVisible ? 104f : 28f;
                if (Mathf.Abs(_interactPillRect.anchoredPosition.y - targetY) > 0.5f)
                {
                    _interactPillRect.anchoredPosition = new Vector2(0f, targetY);
                }
            }

            _interactText.text = prompt;
            if (!_interactPill.activeSelf) _interactPill.SetActive(true);
        }

        private void UpdateToastText()
        {
            bool hasToasts = _toasts.Count > 0;
            if (_statusPanelImage != null)
            {
                _statusPanelImage.enabled = hasToasts;
            }
            if (_statusPanelOutline != null)
            {
                _statusPanelOutline.enabled = hasToasts;
            }
            if (_toastFeedText != null && _toastFeedText.gameObject.activeSelf != hasToasts)
            {
                _toastFeedText.gameObject.SetActive(hasToasts);
            }
            if (_toastFeedText == null) return;
            if (!hasToasts)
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

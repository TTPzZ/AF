using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.Homestead;
using AF.Client.Network;
using AF.Shared.Catalog;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Math;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AF.Client.UI
{
    public enum RpgTab
    {
        Inventory = 0,
        Professions = 1,
        Crafting = 2,
        Trade = 3,
        Escrow = 4,
        LobbyHomestead = 5,
        Settings = 6
    }

    public class RpgMenuController : MonoBehaviour
    {
        private enum CraftingFilter
        {
            All = 0,
            Cooking = 1,
            Forge = 2
        }

        private enum InventoryFilter
        {
            All = 0,
            Equipment = 1,
            Farm = 2,
            Materials = 3
        }

        public static RpgMenuController Instance { get; private set; }

        public bool IsOpen { get; private set; }
        public RpgTab ActiveTab { get; private set; } = RpgTab.Inventory;

        private GameObject _modalRoot;
        private TextMeshProUGUI _headerTitleText;
        private TextMeshProUGUI _headerPlayerText;
        private TextMeshProUGUI _footerStatusText;
        private TextMeshProUGUI _closeBtnLabel;
        private AFSlidingTabIndicator _tabSlideIndicator;
        private int _lastTabIndex = (int)RpgTab.Inventory;

        private readonly Dictionary<RpgTab, Button> _tabButtons = new Dictionary<RpgTab, Button>();
        private readonly Dictionary<RpgTab, Image> _tabButtonBgs = new Dictionary<RpgTab, Image>();
        private readonly Dictionary<RpgTab, TextMeshProUGUI> _tabButtonLabels = new Dictionary<RpgTab, TextMeshProUGUI>();
        private readonly Dictionary<RpgTab, GameObject> _tabContainers = new Dictionary<RpgTab, GameObject>();
        private readonly Dictionary<RpgTab, AFTabSlideTransition> _tabSlideTransitions = new Dictionary<RpgTab, AFTabSlideTransition>();

        // Tab 0: Inventory
        private InventoryFilter _inventoryFilter = InventoryFilter.All;
        private AFSlidingTabIndicator _invFilterSlideIndicator;
        private readonly Dictionary<InventoryFilter, Button> _invFilterButtons = new Dictionary<InventoryFilter, Button>();
        private readonly Dictionary<InventoryFilter, Image> _invFilterBgs = new Dictionary<InventoryFilter, Image>();
        private readonly Dictionary<InventoryFilter, TextMeshProUGUI> _invFilterLabels = new Dictionary<InventoryFilter, TextMeshProUGUI>();
        private RectTransform _invListContent;
        private RectTransform _invDetailRoot;
        private TextMeshProUGUI _invSummaryText;
        private TextMeshProUGUI _invRefreshBtnLabel;
        private string _selectedItemId = string.Empty;
        private Guid _selectedEquipId = Guid.Empty;

        // Tab 1: Professions
        private RectTransform _profListContent;

        // Tab 2: Crafting
        private CraftingFilter _craftingFilter = CraftingFilter.All;
        private RectTransform _craftListContent;
        private Image _craftAllBg;
        private TextMeshProUGUI _craftAllLabel;
        private Image _craftCookBg;
        private TextMeshProUGUI _craftCookLabel;
        private Image _craftForgeBg;
        private TextMeshProUGUI _craftForgeLabel;

        // Tab 3: Trade
        private TMP_InputField _tradeTargetInput;
        private TMP_InputField _tradeGoldInput;
        private TMP_InputField _tradeItemInput;
        private TMP_InputField _tradeQtyInput;
        private TextMeshProUGUI _tradeFormLabels;
        private TextMeshProUGUI _tradeCreateBtnLabel;
        private TextMeshProUGUI _tradeOfferBtnLabel;
        private TextMeshProUGUI _tradeLockBtnLabel;
        private TextMeshProUGUI _tradeUnlockBtnLabel;
        private TextMeshProUGUI _tradeConfirmBtnLabel;
        private TextMeshProUGUI _tradeCancelBtnLabel;
        private RectTransform _tradeDynamicContent;
        private readonly HashSet<Guid> _selectedTradeEquipmentIds = new HashSet<Guid>();

        // Tab 4: Escrow
        private TMP_Dropdown _escrowRecipeDropdown;
        private TMP_InputField _escrowFeeInput;
        private TextMeshProUGUI _escrowRecipeLabel;
        private TextMeshProUGUI _escrowFeeLabel;
        private TextMeshProUGUI _escrowCreateBtnLabel;
        private TextMeshProUGUI _escrowRefreshBtnLabel;
        private RectTransform _escrowListContent;
        private readonly List<string> _blacksmithRecipeIds = new List<string>();

        // Tab 5: Lobby & Homestead
        private TMP_InputField _backendUrlInput;
        private TMP_InputField _usernameInput;
        private TMP_InputField _passwordInput;
        private TMP_InputField _displayNameInput;
        private TMP_InputField _playerIdCopyInput;
        private TMP_InputField _lobbyNameInput;
        private TMP_InputField _hostIpInput;
        private TMP_InputField _visitOwnerIdInput;
        private TMP_InputField _stealQuotaInput;
        private TMP_InputField _stealCooldownInput;
        private Toggle _allowVisitToggle;
        private TextMeshProUGUI _allowVisitToggleLabel;
        private Toggle _allowStealToggle;
        private TextMeshProUGUI _allowStealToggleLabel;

        private TextMeshProUGUI _authSectionTitle;
        private TextMeshProUGUI _urlLabel;
        private TextMeshProUGUI _credsLabel;
        private TextMeshProUGUI _registerBtnLabel;
        private TextMeshProUGUI _loginBtnLabel;
        private TextMeshProUGUI _refreshProfBtnLabel;
        private TextMeshProUGUI _logoutBtnLabel;
        private TextMeshProUGUI _quickP1BtnLabel;
        private TextMeshProUGUI _quickP2BtnLabel;
        private TextMeshProUGUI _lobbySectionTitle;
        private TextMeshProUGUI _lobbyNameLabel;
        private TextMeshProUGUI _hostIpLabel;
        private TextMeshProUGUI _hostIpLocalBtnLabel;
        private TextMeshProUGUI _hostIpLanBtnLabel;
        private TextMeshProUGUI _createLobbyBtnLabel;
        private TextMeshProUGUI _listLobbiesBtnLabel;
        private TextMeshProUGUI _leaveLobbyBtnLabel;
        private TextMeshProUGUI _startHostBtnLabel;
        private TextMeshProUGUI _shutdownNetBtnLabel;
        private TextMeshProUGUI _goSceneBtnLabel;
        private TextMeshProUGUI _homesteadSectionTitle;
        private TextMeshProUGUI _loadHomeBtnLabel;
        private TextMeshProUGUI _saveHomeBtnLabel;
        private TextMeshProUGUI _visitIdLabel;
        private TextMeshProUGUI _visitBtnLabel;
        private TextMeshProUGUI _returnHomeBtnLabel;
        private RectTransform _lobbyDynamicContent;
        private List<LobbyDto> _lobbies = new List<LobbyDto>();
        private List<OnlinePlayerDto> _onlinePlayers = new List<OnlinePlayerDto>();

        // Tab 6: Settings
        private TextMeshProUGUI _settingsLangTitle;
        private Image _langViBg;
        private TextMeshProUGUI _langViLabel;
        private Image _langEnBg;
        private TextMeshProUGUI _langEnLabel;
        private TextMeshProUGUI _masterVolLabel;
        private Slider _masterVolSlider;
        private TextMeshProUGUI _masterVolPct;
        private TextMeshProUGUI _sfxVolLabel;
        private Slider _sfxVolSlider;
        private TextMeshProUGUI _sfxVolPct;
        private TextMeshProUGUI _musicToggleLabel;
        private Image _musicToggleBg;
        private TextMeshProUGUI _musicToggleBtnLabel;
        private TextMeshProUGUI _groundIndicatorLabel;
        private Image _groundIndicatorBg;
        private TextMeshProUGUI _groundIndicatorBtnLabel;
        private TextMeshProUGUI _camSensLabel;
        private Slider _camSensSlider;
        private TextMeshProUGUI _camSensPct;
        private TextMeshProUGUI _liquidGlassLabel;
        private Image _liquidGlassToggleBg;
        private TextMeshProUGUI _liquidGlassBtnLabel;
        private TextMeshProUGUI _devAdminTitle;
        private TextMeshProUGUI _devAdminHint;
        private TextMeshProUGUI _devKitWeaponsLabel;
        private TextMeshProUGUI _devKitMasterworkLabel;
        private TextMeshProUGUI _devKitSl1Label;
        private TextMeshProUGUI _devRefillVitalsLabel;
        private TextMeshProUGUI _devResetBossLabel;
        private TextMeshProUGUI _devFarmRichLabel;
        private TextMeshProUGUI _devFarmRipenLabel;
        private TextMeshProUGUI _devFarmMilestonesLabel;
        private TextMeshProUGUI _devFarmMutationsLabel;
        private TextMeshProUGUI _devFarmPouchLabel;
        private TextMeshProUGUI _devToggleWeatherLabel;
        private TextMeshProUGUI _devFishStarterLabel;
        private TextMeshProUGUI _devFishMaxLabel;
        private TextMeshProUGUI _devFishWhirlpoolLabel;
        private TextMeshProUGUI _devM8StarterLabel;
        private TextMeshProUGUI _devM8MaxLabel;
        private TextMeshProUGUI _devM9StarterLabel;
        private TextMeshProUGUI _devM9MaxLabel;

        private string _backendUrl = ClientRuntimeConfig.DefaultBackendUrl;
        private string _hostIp = ClientRuntimeConfig.DefaultHostAddress;
        private string _username = "hero1";
        private string _password = "Password123!";
        private string _displayName = "Hero One";
        private string _lobbyName = "Coop Boss Run";
        private string _visitOwnerId = string.Empty;
        private string _tradeTargetId = string.Empty;
        private string _tradeGold = "25";
        private string _tradeItemId = "crop_wheat";
        private string _tradeItemQty = "1";
        private string _escrowFee = "50";
        private bool _syncingHomesteadToggles;

        private CoopSessionManager _coop;
        private SignalRWebSocketClient _signalR;
        private readonly List<TMP_InputField> _trackedInputs = new List<TMP_InputField>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (GameSessionState.Instance != null)
            {
                _backendUrl = GameSessionState.Instance.BackendBaseUrl;
            }
            _hostIp = ClientRuntimeConfig.LoadHostAddress();

            EnsureBuilt();
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            if (GameSessionState.Instance != null)
            {
                GameSessionState.Instance.ProfileUpdated += OnSessionDataChanged;
                GameSessionState.Instance.TripLootUpdated += OnSessionDataChanged;
                GameSessionState.Instance.HomesteadUpdated += OnHomesteadUpdated;
                GameSessionState.Instance.StatusChanged += OnStatusChanged;
            }
            RefreshAll();
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
            if (GameSessionState.Instance != null)
            {
                GameSessionState.Instance.ProfileUpdated -= OnSessionDataChanged;
                GameSessionState.Instance.TripLootUpdated -= OnSessionDataChanged;
                GameSessionState.Instance.HomesteadUpdated -= OnHomesteadUpdated;
                GameSessionState.Instance.StatusChanged -= OnStatusChanged;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public static bool IsAnyInputFocused()
        {
            var es = EventSystem.current;
            if (es != null && es.currentSelectedGameObject != null)
            {
                var selectedInput = es.currentSelectedGameObject.GetComponent<TMP_InputField>();
                if (selectedInput != null && selectedInput.isFocused)
                {
                    return true;
                }
            }

            if (Instance != null)
            {
                for (int i = 0; i < Instance._trackedInputs.Count; i++)
                {
                    var inp = Instance._trackedInputs[i];
                    if (inp != null && inp.gameObject.activeInHierarchy && inp.isFocused)
                    {
                        return true;
                    }
                }
            }

            var allInputs = FindObjectsByType<TMP_InputField>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < allInputs.Length; i++)
            {
                if (allInputs[i] != null && allInputs[i].isFocused)
                {
                    return true;
                }
            }

            return false;
        }

        public void Toggle() => SetOpen(!IsOpen);

        public void SetOpen(bool open)
        {
            EnsureBuilt();
            IsOpen = open;
            if (_modalRoot != null)
            {
                _modalRoot.SetActive(open);
                if (open) _modalRoot.transform.SetAsLastSibling();
            }
            if (open)
            {
                RefreshAll();
                if (ActiveTab == RpgTab.LobbyHomestead && GameSessionState.Instance != null && GameSessionState.Instance.IsAuthenticated)
                {
                    _ = RefreshLobbyAndOnlinePlayersAsync();
                }
            }
            AudioSettingsManager.PlayClick();
        }

        public void OpenTab(RpgTab tab)
        {
            ActiveTab = tab;
            EnsureBuilt();
            SwitchTabVisuals();
            if (!IsOpen)
            {
                SetOpen(true);
            }
            else
            {
                RefreshActiveTab();
                if (tab == RpgTab.LobbyHomestead && GameSessionState.Instance != null && GameSessionState.Instance.IsAuthenticated)
                {
                    _ = RefreshLobbyAndOnlinePlayersAsync();
                }
            }
        }

        public void OpenCrafting(bool focusBlacksmithing)
        {
            _craftingFilter = focusBlacksmithing ? CraftingFilter.Forge : CraftingFilter.Cooking;
            OpenTab(RpgTab.Crafting);
        }

        private void Update()
        {
            if (Keyboard.current == null) return;

            if (FishingMinigameUI.Instance != null && FishingMinigameUI.Instance.IsOpen)
            {
                return;
            }
            if (FishingHubModalUI.Instance != null && FishingHubModalUI.Instance.IsOpen)
            {
                return;
            }
            if ((ForgeHubModalUI.Instance != null && ForgeHubModalUI.Instance.IsOpen)
                || (ForgeMinigameUI.Instance != null && ForgeMinigameUI.Instance.IsOpen))
            {
                return;
            }
            if ((CookingHubModalUI.Instance != null && CookingHubModalUI.Instance.IsOpen)
                || (CookingMinigameUI.Instance != null && CookingMinigameUI.Instance.IsActive))
            {
                return;
            }

            if (Keyboard.current.tabKey.wasPressedThisFrame && !IsAnyInputFocused())
            {
                Toggle();
                return;
            }

            if (Keyboard.current.f9Key.wasPressedThisFrame && !IsAnyInputFocused())
            {
                if (IsOpen && ActiveTab == RpgTab.Settings)
                {
                    SetOpen(false);
                }
                else
                {
                    OpenTab(RpgTab.Settings);
                }
                return;
            }

            if (IsOpen && Keyboard.current.escapeKey.wasPressedThisFrame && !IsAnyInputFocused())
            {
                SetOpen(false);
            }
        }

        public void EnsureBuilt()
        {
            var existing = transform.Find("RpgMenuModal")?.gameObject;
            if (existing != null)
            {
                bool hasSettingsScroll = existing.transform.Find("Window/Body/Content_Settings/SettingsScroll/Viewport/Content/DevAdminCard/DevKitRow8") != null
                                         && existing.transform.Find("Window/Body/Content_Settings/SettingsScroll/Viewport/Content/AudioCard/GroundIndicatorRow") != null
                                         && existing.transform.Find("Window/Body/Content_Settings/SettingsScroll/Viewport/Content/AudioCard/CameraSensitivityRow") != null
                                         && existing.transform.Find("Window/Body/Content_Settings/SettingsScroll/Viewport/Content/AudioCard/LiquidGlassRow") != null
                                         && existing.transform.Find("Window/Body/Content_Inventory/InventoryFilterRow") != null
                                         && existing.transform.Find("Window/Body/Content_Inventory/InventorySplit/ItemDetailPanel") != null
                                         && existing.transform.Find("Window/Body/Content_LobbyHomestead/LobbyHomesteadScroll/Viewport/Content/LobbyCard/HostIpRow") != null;
                if (_modalRoot == existing && _tabContainers.Count == 7 && _invListContent != null && hasSettingsScroll)
                {
                    return;
                }
                if (Application.isPlaying)
                {
                    existing.name = "RpgMenuModal_Obsolete";
                    Destroy(existing);
                }
                else
                {
                    DestroyImmediate(existing);
                }
            }

            BuildLayout();
            SwitchTabVisuals();
            RefreshAll();
            _modalRoot.SetActive(IsOpen);
        }

        private void BuildLayout()
        {
            _tabButtons.Clear();
            _tabButtonBgs.Clear();
            _tabButtonLabels.Clear();
            _tabContainers.Clear();
            _tabSlideTransitions.Clear();
            _invFilterButtons.Clear();
            _invFilterBgs.Clear();
            _invFilterLabels.Clear();
            _trackedInputs.Clear();

            var overlay = AFUiTheme.CreatePanel(transform, "RpgMenuModal", new Color(0f, 0f, 0f, 0.34f), addBorder: false);
            AFUiTheme.Stretch(overlay);
            _modalRoot = overlay.gameObject;

            var window = AFUiTheme.CreatePanel(overlay, "Window", AFUiTheme.PanelBackground, true, AFUiTheme.BorderGold);
            window.anchorMin = new Vector2(0.5f, 0.5f);
            window.anchorMax = new Vector2(0.5f, 0.5f);
            window.pivot = new Vector2(0.5f, 0.5f);
            window.sizeDelta = new Vector2(1120f, 720f);

            var vlg = window.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(16, 16, 14, 14);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Header
            var header = AFUiTheme.CreatePanel(window, "Header", AFUiTheme.HeaderBackground, true, AFUiTheme.BorderSubtle);
            var headerLe = header.gameObject.AddComponent<LayoutElement>();
            headerLe.preferredHeight = 48f;
            headerLe.minHeight = 48f;
            headerLe.flexibleHeight = 0f;
            var headerHlg = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerHlg.padding = new RectOffset(14, 10, 6, 6);
            headerHlg.spacing = 12f;
            headerHlg.childControlWidth = true;
            headerHlg.childControlHeight = true;
            headerHlg.childForceExpandWidth = false;

            _headerTitleText = AFUiTheme.CreateText(header, "Title", "AF RPG", 19f, true, AFUiTheme.TextGold);
            _headerTitleText.gameObject.AddComponent<LayoutElement>().minWidth = 200f;

            _headerPlayerText = AFUiTheme.CreateText(header, "PlayerInfo", string.Empty, 14f, false, AFUiTheme.TextPrimary, TextAlignmentOptions.MidlineRight);
            _headerPlayerText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var (_, closeLbl, _) = AFUiTheme.CreateButton(header, "CloseBtn", "Close", AFUiTheme.ButtonDanger, () => SetOpen(false), width: 92f, height: 34f, fontSize: 14f);
            _closeBtnLabel = closeLbl;

            // Sliding Glass TabBar
            var tabBar = AFUiTheme.CreatePanel(window, "TabBar", AFUiTheme.SubCardBackground, true, AFUiTheme.BorderSubtle);
            var tabBarLe = tabBar.gameObject.AddComponent<LayoutElement>();
            tabBarLe.preferredHeight = 42f;
            tabBarLe.minHeight = 42f;
            tabBarLe.flexibleHeight = 0f;
            var tabHlg = tabBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabHlg.padding = new RectOffset(5, 5, 4, 4);
            tabHlg.spacing = 5f;
            tabHlg.childControlWidth = true;
            tabHlg.childControlHeight = true;
            tabHlg.childForceExpandWidth = true;
            tabHlg.childForceExpandHeight = true;

            _tabSlideIndicator = AFUiTheme.CreateSlidingTabIndicator(tabBar);

            var tabs = (RpgTab[])Enum.GetValues(typeof(RpgTab));
            for (int i = 0; i < tabs.Length; i++)
            {
                var tab = tabs[i];
                var (btn, lbl, bg) = AFUiTheme.CreateButton(tabBar, $"Tab_{tab}", tab.ToString(), AFUiTheme.ButtonDefault, () =>
                {
                    AudioSettingsManager.PlayClick();
                    OpenTab(tab);
                }, height: 34f, fontSize: 14f);
                _tabButtons[tab] = btn;
                _tabButtonLabels[tab] = lbl;
                _tabButtonBgs[tab] = bg;
            }

            // Content body
            var body = AFUiTheme.CreateRect(window, "Body");
            var bodyLe = body.gameObject.AddComponent<LayoutElement>();
            bodyLe.flexibleHeight = 1f;
            bodyLe.preferredHeight = 0f;
            bodyLe.minHeight = 460f;

            BuildTabInventory(body);
            BuildTabProfessions(body);
            BuildTabCrafting(body);
            BuildTabTrade(body);
            BuildTabEscrow(body);
            BuildTabLobbyHomestead(body);
            BuildTabSettings(body);

            // Footer status
            var footer = AFUiTheme.CreatePanel(window, "Footer", AFUiTheme.HeaderBackground, true, AFUiTheme.BorderSubtle);
            var footerLe = footer.gameObject.AddComponent<LayoutElement>();
            footerLe.preferredHeight = 30f;
            footerLe.minHeight = 30f;
            footerLe.flexibleHeight = 0f;
            _footerStatusText = AFUiTheme.CreateText(footer, "FooterStatus", string.Empty, 13f, false, AFUiTheme.TextSecondary);
            AFUiTheme.Stretch(_footerStatusText.rectTransform, 12f, 12f, 2f, 2f);
        }

        private GameObject CreateTabRoot(RectTransform parent, RpgTab tab)
        {
            var rt = AFUiTheme.CreateRect(parent, $"Content_{tab}");
            AFUiTheme.Stretch(rt);
            var vlg = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            _tabContainers[tab] = rt.gameObject;
            var trans = rt.gameObject.AddComponent<AFTabSlideTransition>();
            _tabSlideTransitions[tab] = trans;
            return rt.gameObject;
        }

        private void BuildTabInventory(RectTransform body)
        {
            var root = CreateTabRoot(body, RpgTab.Inventory).GetComponent<RectTransform>();

            // Compact filter & quick stats bar (fixed 40px, never stretches!)
            var filterRow = AFUiTheme.CreatePanel(root, "InventoryFilterRow", AFUiTheme.SubCardBackground, true, AFUiTheme.BorderSubtle);
            var filterLe = filterRow.gameObject.AddComponent<LayoutElement>();
            filterLe.preferredHeight = 40f;
            filterLe.minHeight = 40f;
            filterLe.flexibleHeight = 0f;
            var filterHlg = filterRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            filterHlg.padding = new RectOffset(6, 8, 4, 4);
            filterHlg.spacing = 6f;
            filterHlg.childControlWidth = true;
            filterHlg.childControlHeight = true;
            filterHlg.childForceExpandWidth = false;

            _invFilterSlideIndicator = AFUiTheme.CreateSlidingTabIndicator(filterRow, pillName: "InvFilterPill");

            var filters = (InventoryFilter[])Enum.GetValues(typeof(InventoryFilter));
            for (int i = 0; i < filters.Length; i++)
            {
                var f = filters[i];
                var (btn, lbl, bg) = AFUiTheme.CreateButton(filterRow, $"Filter_{f}", f.ToString(), AFUiTheme.ButtonDefault, () =>
                {
                    AudioSettingsManager.PlayClick();
                    _inventoryFilter = f;
                    RefreshTabInventory();
                }, width: 102f, height: 32f, fontSize: 13f);
                _invFilterButtons[f] = btn;
                _invFilterLabels[f] = lbl;
                _invFilterBgs[f] = bg;
            }

            _invSummaryText = AFUiTheme.CreateText(filterRow, "Summary", string.Empty, 13.5f, true, AFUiTheme.TextGold, TextAlignmentOptions.MidlineRight);
            var sumLe = _invSummaryText.gameObject.AddComponent<LayoutElement>();
            sumLe.flexibleWidth = 1f;
            sumLe.minWidth = 160f;

            var (_, refLbl, _) = AFUiTheme.CreateButton(filterRow, "RefreshBtn", "Refresh", AFUiTheme.ButtonDefault, () => _ = RefreshProfileAsync(), width: 96f, height: 32f, fontSize: 13f);
            _invRefreshBtnLabel = refLbl;

            // Minimalist 2-column split: Left scrollable items | Right action inspector
            var split = AFUiTheme.CreateRect(root, "InventorySplit");
            var splitLe = split.gameObject.AddComponent<LayoutElement>();
            splitLe.flexibleHeight = 1f;
            splitLe.preferredHeight = 0f;
            var splitHlg = split.gameObject.AddComponent<HorizontalLayoutGroup>();
            splitHlg.spacing = 10f;
            splitHlg.childControlWidth = true;
            splitHlg.childControlHeight = true;
            splitHlg.childForceExpandWidth = false;
            splitHlg.childForceExpandHeight = true;

            var (scroll, content) = AFUiTheme.CreateScrollView(split, "InventoryScroll");
            var scrollLe = scroll.gameObject.AddComponent<LayoutElement>();
            scrollLe.flexibleWidth = 0.63f;
            scrollLe.preferredWidth = 0f;
            scrollLe.flexibleHeight = 1f;
            _invListContent = content;

            var detailPanel = AFUiTheme.CreatePanel(split, "ItemDetailPanel", AFUiTheme.CardBackground, true, AFUiTheme.BorderSubtle);
            var detailLe = detailPanel.gameObject.AddComponent<LayoutElement>();
            detailLe.flexibleWidth = 0.37f;
            detailLe.preferredWidth = 0f;
            detailLe.flexibleHeight = 1f;
            var detailVlg = detailPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            detailVlg.padding = new RectOffset(14, 14, 14, 14);
            detailVlg.spacing = 8f;
            detailVlg.childControlWidth = true;
            detailVlg.childControlHeight = true;
            detailVlg.childForceExpandWidth = true;
            detailVlg.childForceExpandHeight = false;
            _invDetailRoot = detailPanel;
        }

        private void BuildTabProfessions(RectTransform body)
        {
            var root = CreateTabRoot(body, RpgTab.Professions).GetComponent<RectTransform>();
            var (scroll, content) = AFUiTheme.CreateScrollView(root, "ProfessionsScroll");
            scroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            _profListContent = content;
        }

        private void BuildTabCrafting(RectTransform body)
        {
            var root = CreateTabRoot(body, RpgTab.Crafting).GetComponent<RectTransform>();

            var filterRow = AFUiTheme.CreateRect(root, "CraftingFilterRow");
            filterRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 38f;
            var hlg = filterRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;

            (_, _craftAllLabel, _craftAllBg) = AFUiTheme.CreateButton(filterRow, "AllBtn", "All", AFUiTheme.ButtonActive, () =>
            {
                AudioSettingsManager.PlayClick();
                _craftingFilter = CraftingFilter.All;
                RefreshTabCrafting();
            }, height: 36f);

            (_, _craftCookLabel, _craftCookBg) = AFUiTheme.CreateButton(filterRow, "CookBtn", "Cooking", AFUiTheme.ButtonDefault, () =>
            {
                AudioSettingsManager.PlayClick();
                _craftingFilter = CraftingFilter.Cooking;
                RefreshTabCrafting();
            }, height: 36f);

            (_, _craftForgeLabel, _craftForgeBg) = AFUiTheme.CreateButton(filterRow, "ForgeBtn", "Forge", AFUiTheme.ButtonDefault, () =>
            {
                AudioSettingsManager.PlayClick();
                _craftingFilter = CraftingFilter.Forge;
                RefreshTabCrafting();
            }, height: 36f);

            var (scroll, content) = AFUiTheme.CreateScrollView(root, "CraftingScroll");
            scroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            _craftListContent = content;
        }

        private void BuildTabTrade(RectTransform body)
        {
            var root = CreateTabRoot(body, RpgTab.Trade).GetComponent<RectTransform>();

            var formCard = AFUiTheme.CreatePanel(root, "TradeForm", AFUiTheme.CardBackground, true, AFUiTheme.BorderSubtle);
            var formVlg = formCard.gameObject.AddComponent<VerticalLayoutGroup>();
            formVlg.padding = new RectOffset(10, 10, 8, 8);
            formVlg.spacing = 6f;
            formVlg.childControlWidth = true;
            formVlg.childControlHeight = true;
            formVlg.childForceExpandWidth = true;
            formVlg.childForceExpandHeight = false;

            _tradeFormLabels = AFUiTheme.CreateText(formCard, "FormLabel", "Target PlayerId / Gold / ItemId / Qty", 13f, true, AFUiTheme.TextGold);
            _tradeFormLabels.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

            var row1 = CreateHorizontalRow(formCard, "Row1", 36f);
            _tradeTargetInput = RegisterInput(AFUiTheme.CreateInputField(row1, "TargetIdInput", "Target PlayerId (GUID)", _tradeTargetId, width: 380f));
            _tradeTargetInput.onValueChanged.AddListener(v => _tradeTargetId = v);
            _tradeGoldInput = RegisterInput(AFUiTheme.CreateInputField(row1, "GoldInput", "Gold", _tradeGold, width: 120f));
            _tradeGoldInput.onValueChanged.AddListener(v => _tradeGold = v);
            _tradeItemInput = RegisterInput(AFUiTheme.CreateInputField(row1, "ItemInput", "ItemId", _tradeItemId, width: 220f));
            _tradeItemInput.onValueChanged.AddListener(v => _tradeItemId = v);
            _tradeQtyInput = RegisterInput(AFUiTheme.CreateInputField(row1, "QtyInput", "Qty", _tradeItemQty, width: 90f));
            _tradeQtyInput.onValueChanged.AddListener(v => _tradeItemQty = v);

            var row2 = CreateHorizontalRow(formCard, "Row2", 36f);
            (_, _tradeCreateBtnLabel, _) = AFUiTheme.CreateButton(row2, "CreateTradeBtn", "Create", AFUiTheme.ButtonActive, () => _ = CreateTradeAsync(), height: 34f);
            (_, _tradeOfferBtnLabel, _) = AFUiTheme.CreateButton(row2, "OfferTradeBtn", "Update Offer", AFUiTheme.ButtonDefault, () => _ = UpdateTradeOfferAsync(), height: 34f);
            (_, _tradeLockBtnLabel, _) = AFUiTheme.CreateButton(row2, "LockTradeBtn", "Lock", AFUiTheme.ButtonDefault, () => _ = LockTradeAsync(true), height: 34f);
            (_, _tradeUnlockBtnLabel, _) = AFUiTheme.CreateButton(row2, "UnlockTradeBtn", "Unlock", AFUiTheme.ButtonDefault, () => _ = LockTradeAsync(false), height: 34f);
            (_, _tradeConfirmBtnLabel, _) = AFUiTheme.CreateButton(row2, "ConfirmTradeBtn", "Confirm", AFUiTheme.ButtonSuccess, () => _ = ConfirmTradeAsync(), height: 34f);
            (_, _tradeCancelBtnLabel, _) = AFUiTheme.CreateButton(row2, "CancelTradeBtn", "Cancel", AFUiTheme.ButtonDanger, () => _ = CancelTradeAsync(), height: 34f);

            var (scroll, content) = AFUiTheme.CreateScrollView(root, "TradeScroll");
            scroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            _tradeDynamicContent = content;
        }

        private void BuildTabEscrow(RectTransform body)
        {
            var root = CreateTabRoot(body, RpgTab.Escrow).GetComponent<RectTransform>();

            var formCard = AFUiTheme.CreatePanel(root, "EscrowForm", AFUiTheme.CardBackground, true, AFUiTheme.BorderSubtle);
            var formVlg = formCard.gameObject.AddComponent<VerticalLayoutGroup>();
            formVlg.padding = new RectOffset(10, 10, 8, 8);
            formVlg.spacing = 6f;
            formVlg.childControlWidth = true;
            formVlg.childControlHeight = true;
            formVlg.childForceExpandWidth = true;

            var lblRow = CreateHorizontalRow(formCard, "LblRow", 20f);
            _escrowRecipeLabel = AFUiTheme.CreateText(lblRow, "RecipeLbl", "Recipe", 13f, true, AFUiTheme.TextGold);
            _escrowRecipeLabel.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _escrowFeeLabel = AFUiTheme.CreateText(lblRow, "FeeLbl", "Fee", 13f, true, AFUiTheme.TextGold);
            _escrowFeeLabel.gameObject.AddComponent<LayoutElement>().minWidth = 340f;

            var row = CreateHorizontalRow(formCard, "InputRow", 36f);
            _escrowRecipeDropdown = AFUiTheme.CreateDropdown(row, "RecipeDropdown", new List<string> { "recipe_iron_blade" });
            _escrowRecipeDropdown.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _escrowFeeInput = RegisterInput(AFUiTheme.CreateInputField(row, "FeeInput", "50", _escrowFee, width: 130f));
            _escrowFeeInput.onValueChanged.AddListener(v => _escrowFee = v);
            (_, _escrowCreateBtnLabel, _) = AFUiTheme.CreateButton(row, "CreateEscrowBtn", "Create Escrow", AFUiTheme.ButtonActive, () => _ = CreateEscrowAsync(), width: 170f, height: 36f);
            (_, _escrowRefreshBtnLabel, _) = AFUiTheme.CreateButton(row, "RefreshEscrowBtn", "Refresh", AFUiTheme.ButtonDefault, () => _ = RefreshEscrowAsync(), width: 110f, height: 36f);

            var (scroll, content) = AFUiTheme.CreateScrollView(root, "EscrowScroll");
            scroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            _escrowListContent = content;
        }

        private void BuildTabLobbyHomestead(RectTransform body)
        {
            var root = CreateTabRoot(body, RpgTab.LobbyHomestead).GetComponent<RectTransform>();
            var (scroll, mainContent) = AFUiTheme.CreateScrollView(root, "LobbyHomesteadScroll");
            scroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            // Section 1: Auth
            var authCard = AFUiTheme.CreatePanel(mainContent, "AuthCard", AFUiTheme.CardBackground, true, AFUiTheme.BorderSubtle);
            var authVlg = authCard.gameObject.AddComponent<VerticalLayoutGroup>();
            authVlg.padding = new RectOffset(10, 10, 8, 8);
            authVlg.spacing = 6f;
            authVlg.childControlWidth = true;
            authVlg.childControlHeight = true;
            authVlg.childForceExpandWidth = true;

            _authSectionTitle = AFUiTheme.CreateText(authCard, "Title", "Auth", 15f, true, AFUiTheme.TextGold);
            _authSectionTitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            var urlRow = CreateHorizontalRow(authCard, "UrlRow", 34f);
            _urlLabel = AFUiTheme.CreateText(urlRow, "UrlLbl", "URL", 13f, false, AFUiTheme.TextSecondary);
            _urlLabel.gameObject.AddComponent<LayoutElement>().minWidth = 140f;
            _backendUrlInput = RegisterInput(AFUiTheme.CreateInputField(urlRow, "UrlInput", "http://localhost:18080", _backendUrl, height: 34f));
            _backendUrlInput.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;
            _backendUrlInput.onValueChanged.AddListener(v =>
            {
                _backendUrl = v;
                ClientRuntimeConfig.SaveBackendUrl(v);
                if (GameSessionState.Instance != null) GameSessionState.Instance.BackendBaseUrl = ClientRuntimeConfig.NormalizeUrl(v);
            });

            _credsLabel = AFUiTheme.CreateText(authCard, "CredsLbl", "Username / Password / Display Name", 13f, false, AFUiTheme.TextSecondary);
            _credsLabel.gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;

            var credRow = CreateHorizontalRow(authCard, "CredRow", 34f);
            _usernameInput = RegisterInput(AFUiTheme.CreateInputField(credRow, "UsernameInput", "Username", _username, height: 34f));
            _usernameInput.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;
            _usernameInput.onValueChanged.AddListener(v => _username = v);

            _passwordInput = RegisterInput(AFUiTheme.CreateInputField(credRow, "PasswordInput", "Password", _password, isPassword: true, height: 34f));
            _passwordInput.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;
            _passwordInput.onValueChanged.AddListener(v => _password = v);

            _displayNameInput = RegisterInput(AFUiTheme.CreateInputField(credRow, "DisplayNameInput", "Display Name", _displayName, height: 34f));
            _displayNameInput.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;
            _displayNameInput.onValueChanged.AddListener(v => _displayName = v);

            var authBtnRow = CreateHorizontalRow(authCard, "AuthBtnRow", 34f);
            (_, _registerBtnLabel, _) = AFUiTheme.CreateButton(authBtnRow, "RegisterBtn", "Register", AFUiTheme.ButtonActive, () => _ = RegisterAsync(), height: 34f);
            (_, _loginBtnLabel, _) = AFUiTheme.CreateButton(authBtnRow, "LoginBtn", "Login", AFUiTheme.ButtonSuccess, () => _ = LoginAsync(), height: 34f);
            (_, _refreshProfBtnLabel, _) = AFUiTheme.CreateButton(authBtnRow, "RefreshProfBtn", "Refresh", AFUiTheme.ButtonDefault, () => _ = RefreshProfileAsync(), height: 34f);
            (_, _logoutBtnLabel, _) = AFUiTheme.CreateButton(authBtnRow, "LogoutBtn", "Sign Out", AFUiTheme.ButtonDanger, OnLogoutClicked, height: 34f);

            var quickLoginRow = CreateHorizontalRow(authCard, "QuickLoginRow", 32f);
            (_, _quickP1BtnLabel, _) = AFUiTheme.CreateButton(quickLoginRow, "QuickP1Btn", "Quick P1 (hero1)", AFUiTheme.ButtonDefault, () => _ = QuickLoginAsync("hero1", "Hero 1"), height: 32f, fontSize: 13f);
            (_, _quickP2BtnLabel, _) = AFUiTheme.CreateButton(quickLoginRow, "QuickP2Btn", "Quick P2 (hero2)", AFUiTheme.ButtonDefault, () => _ = QuickLoginAsync("hero2", "Hero 2"), height: 32f, fontSize: 13f);

            _playerIdCopyInput = RegisterInput(AFUiTheme.CreateInputField(authCard, "PlayerIdReadOnly", "PlayerId", string.Empty, height: 30f));
            _playerIdCopyInput.readOnly = true;

            // Section 2: Lobby & NGO
            var lobbyCard = AFUiTheme.CreatePanel(mainContent, "LobbyCard", AFUiTheme.CardBackground, true, AFUiTheme.BorderSubtle);
            var lobbyVlg = lobbyCard.gameObject.AddComponent<VerticalLayoutGroup>();
            lobbyVlg.padding = new RectOffset(10, 10, 8, 8);
            lobbyVlg.spacing = 6f;
            lobbyVlg.childControlWidth = true;
            lobbyVlg.childControlHeight = true;
            lobbyVlg.childForceExpandWidth = true;

            _lobbySectionTitle = AFUiTheme.CreateText(lobbyCard, "Title", "Co-op Lobby & NGO", 15f, true, AFUiTheme.TextGold);
            _lobbySectionTitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            var lobbyNameRow = CreateHorizontalRow(lobbyCard, "LobbyNameRow", 34f);
            _lobbyNameLabel = AFUiTheme.CreateText(lobbyNameRow, "LobbyNameLbl", "Lobby", 13f, false, AFUiTheme.TextSecondary);
            _lobbyNameLabel.gameObject.AddComponent<LayoutElement>().minWidth = 140f;
            _lobbyNameInput = RegisterInput(AFUiTheme.CreateInputField(lobbyNameRow, "LobbyNameInput", "Lobby Name", _lobbyName, height: 34f));
            _lobbyNameInput.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;
            _lobbyNameInput.onValueChanged.AddListener(v => _lobbyName = v);

            var hostIpRow = CreateHorizontalRow(lobbyCard, "HostIpRow", 34f);
            _hostIpLabel = AFUiTheme.CreateText(hostIpRow, "HostIpLbl", "NGO Host IP", 13f, false, AFUiTheme.TextSecondary);
            _hostIpLabel.gameObject.AddComponent<LayoutElement>().minWidth = 140f;
            _hostIpInput = RegisterInput(AFUiTheme.CreateInputField(hostIpRow, "HostIpInput", "127.0.0.1 or LAN IP", _hostIp, height: 34f));
            _hostIpInput.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;
            _hostIpInput.onValueChanged.AddListener(v =>
            {
                _hostIp = v;
                ClientRuntimeConfig.SaveHostAddress(v);
            });
            (_, _hostIpLocalBtnLabel, _) = AFUiTheme.CreateButton(hostIpRow, "LocalIpBtn", "127.0.0.1", AFUiTheme.ButtonDefault, () => SetHostIpValue("127.0.0.1"), width: 145f, height: 34f, fontSize: 12.5f);
            (_, _hostIpLanBtnLabel, _) = AFUiTheme.CreateButton(hostIpRow, "AutoLanIpBtn", "Auto LAN IP", AFUiTheme.ButtonActive, () => SetHostIpValue(ClientRuntimeConfig.DetectLocalLanIpv4()), width: 145f, height: 34f, fontSize: 12.5f);

            var lobbyBtnRow = CreateHorizontalRow(lobbyCard, "LobbyBtnRow", 34f);
            (_, _createLobbyBtnLabel, _) = AFUiTheme.CreateButton(lobbyBtnRow, "CreateLobbyBtn", "Create Lobby", AFUiTheme.ButtonActive, () => _ = CreateLobbyAndHostAsync(), height: 34f);
            (_, _listLobbiesBtnLabel, _) = AFUiTheme.CreateButton(lobbyBtnRow, "ListLobbyBtn", "Refresh", AFUiTheme.ButtonDefault, () => _ = RefreshLobbyAndOnlinePlayersAsync(), height: 34f);
            (_, _leaveLobbyBtnLabel, _) = AFUiTheme.CreateButton(lobbyBtnRow, "LeaveLobbyBtn", "Leave", AFUiTheme.ButtonMuted, () => _ = LeaveActiveLobbyAsync(), height: 34f);
            (_, _startHostBtnLabel, _) = AFUiTheme.CreateButton(lobbyBtnRow, "StartHostBtn", "Start NGO Host", AFUiTheme.ButtonSuccess, () => _ = StartLocalHostAsync(), height: 34f);
            (_, _shutdownNetBtnLabel, _) = AFUiTheme.CreateButton(lobbyBtnRow, "ShutdownNetBtn", "Shutdown NGO", AFUiTheme.ButtonDanger, ShutdownNgo, height: 34f);
            (_, _goSceneBtnLabel, _) = AFUiTheme.CreateButton(lobbyBtnRow, "GoSceneBtn", "Boss Arena", AFUiTheme.ButtonDefault, ToggleBossArenaScene, height: 34f);

            // Section 3: Homestead Settings & Visit
            var homeCard = AFUiTheme.CreatePanel(mainContent, "HomesteadCard", AFUiTheme.CardBackground, true, AFUiTheme.BorderSubtle);
            var homeVlg = homeCard.gameObject.AddComponent<VerticalLayoutGroup>();
            homeVlg.padding = new RectOffset(10, 10, 8, 8);
            homeVlg.spacing = 6f;
            homeVlg.childControlWidth = true;
            homeVlg.childControlHeight = true;
            homeVlg.childForceExpandWidth = true;

            _homesteadSectionTitle = AFUiTheme.CreateText(homeCard, "Title", "Homestead Privacy & Visit", 15f, true, AFUiTheme.TextGold);
            _homesteadSectionTitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            var homeToggleRow = CreateHorizontalRow(homeCard, "HomeToggleRow", 32f);
            (_allowVisitToggle, _allowVisitToggleLabel) = AFUiTheme.CreateToggle(homeToggleRow, "AllowVisitToggle", "Allow Visitor Visits", true, null);
            _allowVisitToggle.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;
            (_allowStealToggle, _allowStealToggleLabel) = AFUiTheme.CreateToggle(homeToggleRow, "AllowStealToggle", "Allow Visitor Steal", false, null);
            _allowStealToggle.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;

            var homeSetRow = CreateHorizontalRow(homeCard, "HomeSettingsRow", 34f);
            _stealQuotaInput = RegisterInput(AFUiTheme.CreateInputField(homeSetRow, "QuotaInput", "Quota (2)", "2", height: 34f, width: 120f));
            _stealCooldownInput = RegisterInput(AFUiTheme.CreateInputField(homeSetRow, "CooldownInput", "Cooldown (300)", "300", height: 34f, width: 140f));
            (_, _loadHomeBtnLabel, _) = AFUiTheme.CreateButton(homeSetRow, "LoadHomeBtn", "Refresh", AFUiTheme.ButtonDefault, () => _ = LoadMyHomesteadAsync(), height: 34f);
            (_, _saveHomeBtnLabel, _) = AFUiTheme.CreateButton(homeSetRow, "SaveHomeBtn", "Save Settings", AFUiTheme.ButtonActive, () => _ = SaveHomesteadSettingsAsync(), height: 34f);

            var visitRow = CreateHorizontalRow(homeCard, "VisitRow", 34f);
            _visitIdLabel = AFUiTheme.CreateText(visitRow, "VisitIdLbl", "Owner Id", 13f, false, AFUiTheme.TextSecondary);
            _visitIdLabel.gameObject.AddComponent<LayoutElement>().minWidth = 120f;
            _visitOwnerIdInput = RegisterInput(AFUiTheme.CreateInputField(visitRow, "VisitIdInput", "Owner PlayerId (GUID)", _visitOwnerId, height: 34f));
            _visitOwnerIdInput.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;
            _visitOwnerIdInput.onValueChanged.AddListener(v => _visitOwnerId = v);
            (_, _visitBtnLabel, _) = AFUiTheme.CreateButton(visitRow, "VisitBtn", "Visit", AFUiTheme.ButtonSuccess, () => _ = VisitHomesteadAsync(), width: 130f, height: 34f);
            (_, _returnHomeBtnLabel, _) = AFUiTheme.CreateButton(visitRow, "ReturnHomeBtn", "Return Home", AFUiTheme.ButtonDefault, ReturnHome, width: 140f, height: 34f);

            // Dynamic list container (Active Lobby + Open Lobbies)
            var dynRt = AFUiTheme.CreateRect(mainContent, "DynamicLobbyList");
            var dynVlg = dynRt.gameObject.AddComponent<VerticalLayoutGroup>();
            dynVlg.spacing = 6f;
            dynVlg.childControlWidth = true;
            dynVlg.childControlHeight = true;
            dynVlg.childForceExpandWidth = true;
            dynVlg.childForceExpandHeight = false;
            _lobbyDynamicContent = dynRt;
        }

        private void BuildTabSettings(RectTransform body)
        {
            var root = CreateTabRoot(body, RpgTab.Settings).GetComponent<RectTransform>();
            var (scroll, content) = AFUiTheme.CreateScrollView(root, "SettingsScroll");
            scroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            var langCard = AFUiTheme.CreatePanel(content, "LanguageCard", AFUiTheme.CardBackground, true, AFUiTheme.BorderSubtle);
            var langVlg = langCard.gameObject.AddComponent<VerticalLayoutGroup>();
            langVlg.padding = new RectOffset(14, 14, 12, 12);
            langVlg.spacing = 10f;
            langVlg.childControlWidth = true;
            langVlg.childControlHeight = true;
            langVlg.childForceExpandWidth = true;
            langVlg.childForceExpandHeight = false;

            _settingsLangTitle = AFUiTheme.CreateText(langCard, "LangTitle", "Ngôn ngữ / Language", 17f, true, AFUiTheme.TextGold);
            _settingsLangTitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

            var langRow = CreateHorizontalRow(langCard, "LangRow", 42f);
            (_, _langViLabel, _langViBg) = AFUiTheme.CreateButton(langRow, "ViBtn", "Tiếng Việt", AFUiTheme.ButtonActive, () =>
            {
                LocalizationManager.SetLanguage(GameLanguage.Vietnamese);
                AudioSettingsManager.PlayClick();
            }, height: 40f, fontSize: 16f);

            (_, _langEnLabel, _langEnBg) = AFUiTheme.CreateButton(langRow, "EnBtn", "English", AFUiTheme.ButtonDefault, () =>
            {
                LocalizationManager.SetLanguage(GameLanguage.English);
                AudioSettingsManager.PlayClick();
            }, height: 40f, fontSize: 16f);

            var audioCard = AFUiTheme.CreatePanel(content, "AudioCard", AFUiTheme.CardBackground, true, AFUiTheme.BorderSubtle);
            var audioVlg = audioCard.gameObject.AddComponent<VerticalLayoutGroup>();
            audioVlg.padding = new RectOffset(14, 14, 12, 12);
            audioVlg.spacing = 10f;
            audioVlg.childControlWidth = true;
            audioVlg.childControlHeight = true;
            audioVlg.childForceExpandWidth = true;
            audioVlg.childForceExpandHeight = false;

            var masterRow = CreateHorizontalRow(audioCard, "MasterRow", 32f);
            _masterVolLabel = AFUiTheme.CreateText(masterRow, "MasterLabel", "Master Volume", 15f, true, AFUiTheme.TextPrimary);
            _masterVolLabel.gameObject.AddComponent<LayoutElement>().minWidth = 220f;
            _masterVolSlider = AFUiTheme.CreateSlider(masterRow, "MasterSlider", 0f, 1f, AudioSettingsManager.MasterVolume, v =>
            {
                AudioSettingsManager.SetMasterVolume(v);
                if (_masterVolPct != null) _masterVolPct.text = $"{Mathf.RoundToInt(v * 100f)}%";
            });
            _masterVolSlider.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;
            _masterVolPct = AFUiTheme.CreateText(masterRow, "MasterPct", $"{Mathf.RoundToInt(AudioSettingsManager.MasterVolume * 100f)}%", 14f, true, AFUiTheme.TextGold, TextAlignmentOptions.MidlineRight);
            _masterVolPct.gameObject.AddComponent<LayoutElement>().minWidth = 60f;

            var sfxRow = CreateHorizontalRow(audioCard, "SfxRow", 32f);
            _sfxVolLabel = AFUiTheme.CreateText(sfxRow, "SfxLabel", "SFX Volume", 15f, true, AFUiTheme.TextPrimary);
            _sfxVolLabel.gameObject.AddComponent<LayoutElement>().minWidth = 220f;
            _sfxVolSlider = AFUiTheme.CreateSlider(sfxRow, "SfxSlider", 0f, 1f, AudioSettingsManager.SfxVolume, v =>
            {
                AudioSettingsManager.SetSfxVolume(v);
                if (_sfxVolPct != null) _sfxVolPct.text = $"{Mathf.RoundToInt(v * 100f)}%";
            });
            _sfxVolSlider.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;
            _sfxVolPct = AFUiTheme.CreateText(sfxRow, "SfxPct", $"{Mathf.RoundToInt(AudioSettingsManager.SfxVolume * 100f)}%", 14f, true, AFUiTheme.TextGold, TextAlignmentOptions.MidlineRight);
            _sfxVolPct.gameObject.AddComponent<LayoutElement>().minWidth = 60f;

            var musicRow = CreateHorizontalRow(audioCard, "MusicRow", 36f);
            _musicToggleLabel = AFUiTheme.CreateText(musicRow, "MusicLabel", "Cozy Farm BGM", 15f, true, AFUiTheme.TextPrimary);
            _musicToggleLabel.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            (_, _musicToggleBtnLabel, _musicToggleBg) = AFUiTheme.CreateButton(musicRow, "MusicToggleBtn", "ON", AFUiTheme.ButtonSuccess, () =>
            {
                AudioSettingsManager.MusicEnabled = !AudioSettingsManager.MusicEnabled;
                AudioSettingsManager.PlayClick();
                RefreshMusicToggleVisual();
            }, width: 160f, height: 34f, fontSize: 14f);
            RefreshMusicToggleVisual();

            var indicatorRow = CreateHorizontalRow(audioCard, "GroundIndicatorRow", 36f);
            _groundIndicatorLabel = AFUiTheme.CreateText(indicatorRow, "GroundIndicatorLabel", "Ground Range Indicator", 15f, true, AFUiTheme.TextPrimary);
            _groundIndicatorLabel.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            (_, _groundIndicatorBtnLabel, _groundIndicatorBg) = AFUiTheme.CreateButton(indicatorRow, "GroundIndicatorToggleBtn", "ON", AFUiTheme.ButtonSuccess, () =>
            {
                bool next = !ClientRuntimeConfig.LoadShowGroundIndicator();
                ClientRuntimeConfig.SaveShowGroundIndicator(next);
                AudioSettingsManager.PlayClick();
                RefreshGroundIndicatorToggleVisual();
            }, width: 160f, height: 34f, fontSize: 14f);
            RefreshGroundIndicatorToggleVisual();

            var camSensRow = CreateHorizontalRow(audioCard, "CameraSensitivityRow", 32f);
            _camSensLabel = AFUiTheme.CreateText(camSensRow, "CameraSensitivityLabel", "Camera Mouse Sensitivity", 15f, true, AFUiTheme.TextPrimary);
            _camSensLabel.gameObject.AddComponent<LayoutElement>().minWidth = 220f;
            float savedSens = ClientRuntimeConfig.LoadCameraSensitivity();
            _camSensSlider = AFUiTheme.CreateSlider(camSensRow, "CameraSensitivitySlider", 0.25f, 3.0f, savedSens, v =>
            {
                ClientRuntimeConfig.SaveCameraSensitivity(v);
                if (_camSensPct != null) _camSensPct.text = $"{Mathf.RoundToInt(v * 100f)}%";
            });
            _camSensSlider.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;
            _camSensPct = AFUiTheme.CreateText(camSensRow, "CameraSensitivityPct", $"{Mathf.RoundToInt(savedSens * 100f)}%", 14f, true, AFUiTheme.TextGold, TextAlignmentOptions.MidlineRight);
            _camSensPct.gameObject.AddComponent<LayoutElement>().minWidth = 60f;

            var glassRow = CreateHorizontalRow(audioCard, "LiquidGlassRow", 36f);
            _liquidGlassLabel = AFUiTheme.CreateText(glassRow, "LiquidGlassLabel", "Kính lỏng (Làm mờ nền)", 15f, true, AFUiTheme.TextPrimary);
            _liquidGlassLabel.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            (_, _liquidGlassBtnLabel, _liquidGlassToggleBg) = AFUiTheme.CreateButton(glassRow, "LiquidGlassToggleBtn", "Đang Bật", AFUiTheme.ButtonSuccess, () =>
            {
                bool next = !ClientRuntimeConfig.LoadLiquidGlassBlur();
                ClientRuntimeConfig.SaveLiquidGlassBlur(next);
                AudioSettingsManager.PlayClick();
                RefreshLiquidGlassToggleVisual();
            }, width: 160f, height: 34f, fontSize: 14f);
            RefreshLiquidGlassToggleVisual();

            var devCard = AFUiTheme.CreatePanel(content, "DevAdminCard", AFUiTheme.CardBackground, true, AFUiTheme.BorderGold);
            var devVlg = devCard.gameObject.AddComponent<VerticalLayoutGroup>();
            devVlg.padding = new RectOffset(14, 14, 12, 12);
            devVlg.spacing = 8f;
            devVlg.childControlWidth = true;
            devVlg.childControlHeight = true;
            devVlg.childForceExpandWidth = true;
            devVlg.childForceExpandHeight = false;

            _devAdminTitle = AFUiTheme.CreateText(devCard, "DevAdminTitle", "Admin / Dev Test Kit [F9]", 16f, true, AFUiTheme.TextGold);
            _devAdminTitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

            _devAdminHint = AFUiTheme.CreateText(devCard, "DevAdminHint", string.Empty, 13f, false, AFUiTheme.TextSecondary);
            _devAdminHint.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;

            var devRow = CreateHorizontalRow(devCard, "DevKitRow1", 38f);
            (_, _devKitWeaponsLabel, _) = AFUiTheme.CreateButton(devRow, "DevKitWeaponsBtn", "All Weapons", AFUiTheme.ButtonActive, () => _ = GrantDevKitAsync(DevTestKitType.AllWeapons), height: 36f);
            (_, _devKitMasterworkLabel, _) = AFUiTheme.CreateButton(devRow, "DevKitMasterworkBtn", "Masterwork", AFUiTheme.ButtonSuccess, () => _ = GrantDevKitAsync(DevTestKitType.EndgameMasterwork), height: 36f);

            var devRow2 = CreateHorizontalRow(devCard, "DevKitRow2", 38f);
            (_, _devKitSl1Label, _) = AFUiTheme.CreateButton(devRow2, "DevKitSl1Btn", "Reset SL1", AFUiTheme.ButtonDanger, () => _ = GrantDevKitAsync(DevTestKitType.ResetLevelOne), height: 36f);
            (_, _devRefillVitalsLabel, _) = AFUiTheme.CreateButton(devRow2, "DevRefillBtn", "Refill HP/Flask", AFUiTheme.ButtonDefault, RefillLocalVitals, height: 36f);

            var devRow3 = CreateHorizontalRow(devCard, "DevKitRow3", 38f);
            (_, _devResetBossLabel, _) = AFUiTheme.CreateButton(devRow3, "DevResetBossBtn", "Reset Boss / Nightmare", AFUiTheme.ButtonActive, ToggleArenaBossEncounter, height: 36f);

            var devRow4 = CreateHorizontalRow(devCard, "DevKitRow4", 38f);
            (_, _devFarmRichLabel, _) = AFUiTheme.CreateButton(devRow4, "DevFarmRichBtn", "Farm Rich", AFUiTheme.ButtonSuccess, () => _ = GrantDevKitAsync(DevTestKitType.FarmStarterRich), height: 36f);
            (_, _devFarmRipenLabel, _) = AFUiTheme.CreateButton(devRow4, "DevFarmRipenBtn", "Ripen Crops", AFUiTheme.ButtonActive, () => _ = GrantDevKitAsync(DevTestKitType.FarmRipenAllCrops), height: 36f);

            var devRow5 = CreateHorizontalRow(devCard, "DevKitRow5", 38f);
            (_, _devFarmMilestonesLabel, _) = AFUiTheme.CreateButton(devRow5, "DevFarmMilestonesBtn", "Unlock Farm Milestones", AFUiTheme.ButtonActive, () => _ = GrantDevKitAsync(DevTestKitType.FarmUnlockMilestones), height: 36f);

            var devRow6 = CreateHorizontalRow(devCard, "DevKitRow6", 38f);
            (_, _devFarmMutationsLabel, _) = AFUiTheme.CreateButton(devRow6, "DevFarmMutationsBtn", "Force Farm Mutations", AFUiTheme.ButtonSuccess, () => _ = GrantDevKitAsync(DevTestKitType.FarmForceMutations), height: 36f);
            (_, _devFarmPouchLabel, _) = AFUiTheme.CreateButton(devRow6, "DevFarmPouchBtn", "Grant Mystery Pouches", AFUiTheme.ButtonActive, () => _ = GrantDevKitAsync(DevTestKitType.FarmGrantMysteryPouch), height: 36f);

            var devRow7 = CreateHorizontalRow(devCard, "DevKitRow7", 38f);
            (_, _devToggleWeatherLabel, _) = AFUiTheme.CreateButton(devRow7, "DevToggleWeatherBtn", "Toggle Farm Weather", AFUiTheme.ButtonDefault, () => _ = ToggleWeatherFromDevAsync(), height: 36f);

            var devRow8 = CreateHorizontalRow(devCard, "DevKitRow8", 38f);
            (_, _devFishStarterLabel, _) = AFUiTheme.CreateButton(devRow8, "DevFishStarterBtn", "Fish Starter", AFUiTheme.ButtonSuccess, () => _ = GrantDevKitAsync(DevTestKitType.FishingStarterKit), height: 36f);
            (_, _devFishMaxLabel, _) = AFUiTheme.CreateButton(devRow8, "DevFishMaxBtn", "Fish Max", AFUiTheme.ButtonActive, () => _ = GrantDevKitAsync(DevTestKitType.FishingUnlockAllMax), height: 36f);

            var devRow9 = CreateHorizontalRow(devCard, "DevKitRow9", 38f);
            (_, _devFishWhirlpoolLabel, _) = AFUiTheme.CreateButton(devRow9, "DevFishWhirlpoolBtn", "Spawn Whirlpool", AFUiTheme.ButtonDefault, () => FishingWorldVisualController.Instance?.ForceSpawnWhirlpool(), height: 36f);

            var devRow10 = CreateHorizontalRow(devCard, "DevKitRow10", 38f);
            (_, _devM8StarterLabel, _) = AFUiTheme.CreateButton(devRow10, "DevM8StarterBtn", "Mine & Forge Starter", AFUiTheme.ButtonSuccess, () => _ = GrantDevKitAsync(DevTestKitType.MiningBlacksmithStarterKit), height: 36f);
            (_, _devM8MaxLabel, _) = AFUiTheme.CreateButton(devRow10, "DevM8MaxBtn", "Mine & Forge Rank 5", AFUiTheme.ButtonActive, () => _ = GrantDevKitAsync(DevTestKitType.MiningBlacksmithUnlockAllMax), height: 36f);

            var devRow11 = CreateHorizontalRow(devCard, "DevKitRow11", 38f);
            (_, _devM9StarterLabel, _) = AFUiTheme.CreateButton(devRow11, "DevM9StarterBtn", "Cook & Alch Starter", AFUiTheme.ButtonSuccess, () => _ = GrantDevKitAsync(DevTestKitType.CookingAlchemyStarterKit), height: 36f);
            (_, _devM9MaxLabel, _) = AFUiTheme.CreateButton(devRow11, "DevM9MaxBtn", "Cook & Alch Rank 5", AFUiTheme.ButtonActive, () => _ = GrantDevKitAsync(DevTestKitType.CookingAlchemyUnlockAllMax), height: 36f);
        }

        private RectTransform CreateHorizontalRow(Transform parent, string name, float height)
        {
            var rt = AFUiTheme.CreateRect(parent, name);
            rt.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            var hlg = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = false;
            return rt;
        }

        private TMP_InputField RegisterInput(TMP_InputField input)
        {
            if (input != null && !_trackedInputs.Contains(input))
            {
                _trackedInputs.Add(input);
            }
            return input;
        }

        private void SwitchTabVisuals()
        {
            int newIndex = (int)ActiveTab;
            int dir = newIndex >= _lastTabIndex ? 1 : -1;
            _lastTabIndex = newIndex;

            foreach (var kvp in _tabContainers)
            {
                if (kvp.Value != null)
                {
                    bool isActive = kvp.Key == ActiveTab;
                    kvp.Value.SetActive(isActive);
                    if (isActive && _tabSlideTransitions.TryGetValue(kvp.Key, out var trans) && trans != null)
                    {
                        trans.PlaySlideIn(dir);
                    }
                }
            }

            foreach (var kvp in _tabButtonBgs)
            {
                if (kvp.Value != null)
                {
                    kvp.Value.color = kvp.Key == ActiveTab
                        ? new Color(0.95f, 0.78f, 0.35f, 0.24f)
                        : new Color(0.14f, 0.20f, 0.30f, 0.42f);
                }
            }

            if (_tabSlideIndicator != null && _tabButtons.TryGetValue(ActiveTab, out var activeBtn) && activeBtn != null)
            {
                _tabSlideIndicator.SetTarget(activeBtn.GetComponent<RectTransform>());
            }
        }

        private void OnLanguageChanged(GameLanguage _) => RefreshAll();
        private void OnSessionDataChanged()
        {
            RefreshHeaderAndFooter();
            if (IsOpen) RefreshActiveTab();
        }
        private void OnHomesteadUpdated()
        {
            SyncHomesteadSettingsInputs();
            if (IsOpen && ActiveTab == RpgTab.LobbyHomestead) RefreshTabLobbyHomestead();
        }
        private void OnStatusChanged(string msg)
        {
            if (_footerStatusText != null) _footerStatusText.text = msg ?? string.Empty;
        }

        public void RefreshAll()
        {
            RefreshStaticLocalization();
            RefreshHeaderAndFooter();
            RefreshActiveTab();
        }

        private void RefreshStaticLocalization()
        {
            if (_closeBtnLabel != null) _closeBtnLabel.text = LocalizationManager.Get("ui.close");

            SetTabLabel(RpgTab.Inventory, "ui.tab_inventory");
            SetTabLabel(RpgTab.Professions, "ui.tab_professions");
            SetTabLabel(RpgTab.Crafting, "ui.tab_crafting");
            SetTabLabel(RpgTab.Trade, "ui.tab_trade");
            SetTabLabel(RpgTab.Escrow, "ui.tab_escrow");
            SetTabLabel(RpgTab.LobbyHomestead, "ui.tab_lobby");
            SetTabLabel(RpgTab.Settings, "ui.tab_settings");

            if (_invRefreshBtnLabel != null) _invRefreshBtnLabel.text = LocalizationManager.Get("ui.refresh");
            bool isVi = LocalizationManager.CurrentLanguage != GameLanguage.English;
            if (_invFilterLabels.TryGetValue(InventoryFilter.All, out var fAll)) fAll.text = isVi ? "Tất cả" : "All";
            if (_invFilterLabels.TryGetValue(InventoryFilter.Equipment, out var fEq)) fEq.text = isVi ? "Trang bị" : "Gear";
            if (_invFilterLabels.TryGetValue(InventoryFilter.Farm, out var fFarm)) fFarm.text = isVi ? "Nông trại" : "Farm";
            if (_invFilterLabels.TryGetValue(InventoryFilter.Materials, out var fMat)) fMat.text = isVi ? "Nguyên liệu" : "Materials";

            if (_craftAllLabel != null) _craftAllLabel.text = LocalizationManager.CurrentLanguage == GameLanguage.English ? "All" : "Tất cả";
            if (_craftCookLabel != null) _craftCookLabel.text = LocalizationManager.Get("ui.cooking_section");
            if (_craftForgeLabel != null) _craftForgeLabel.text = LocalizationManager.Get("ui.forge_section");

            if (_tradeFormLabels != null)
            {
                _tradeFormLabels.text = $"{LocalizationManager.Get("ui.target_player")}  •  {LocalizationManager.Get("ui.gold_amount")}";
            }
            if (_tradeCreateBtnLabel != null) _tradeCreateBtnLabel.text = LocalizationManager.Get("ui.create_trade");
            if (_tradeOfferBtnLabel != null) _tradeOfferBtnLabel.text = LocalizationManager.Get("ui.update_offer");
            if (_tradeLockBtnLabel != null) _tradeLockBtnLabel.text = LocalizationManager.Get("ui.lock");
            if (_tradeUnlockBtnLabel != null) _tradeUnlockBtnLabel.text = LocalizationManager.Get("ui.unlock");
            if (_tradeConfirmBtnLabel != null) _tradeConfirmBtnLabel.text = LocalizationManager.Get("ui.confirm");
            if (_tradeCancelBtnLabel != null) _tradeCancelBtnLabel.text = LocalizationManager.Get("ui.cancel");

            if (_escrowRecipeLabel != null) _escrowRecipeLabel.text = LocalizationManager.Get("ui.recipe");
            if (_escrowFeeLabel != null) _escrowFeeLabel.text = LocalizationManager.Get("ui.gold_fee");
            if (_escrowCreateBtnLabel != null) _escrowCreateBtnLabel.text = LocalizationManager.Get("ui.create_escrow");
            if (_escrowRefreshBtnLabel != null) _escrowRefreshBtnLabel.text = LocalizationManager.Get("ui.refresh");
            PopulateEscrowDropdown();

            if (_authSectionTitle != null) _authSectionTitle.text = $"{LocalizationManager.Get("ui.login")} / {LocalizationManager.Get("ui.register")}";
            if (_urlLabel != null) _urlLabel.text = LocalizationManager.Get("ui.backend_url");
            if (_credsLabel != null) _credsLabel.text = $"{LocalizationManager.Get("ui.username")} / {LocalizationManager.Get("ui.password")} / {LocalizationManager.Get("ui.display_name")}";
            if (_registerBtnLabel != null) _registerBtnLabel.text = LocalizationManager.Get("ui.register");
            if (_loginBtnLabel != null) _loginBtnLabel.text = LocalizationManager.Get("ui.login");
            if (_refreshProfBtnLabel != null) _refreshProfBtnLabel.text = LocalizationManager.Get("ui.refresh");
            if (_logoutBtnLabel != null) _logoutBtnLabel.text = LocalizationManager.Get("ui.logout");
            if (_quickP1BtnLabel != null) _quickP1BtnLabel.text = LocalizationManager.Get("ui.quick_login_p1");
            if (_quickP2BtnLabel != null) _quickP2BtnLabel.text = LocalizationManager.Get("ui.quick_login_p2");
            if (_lobbySectionTitle != null) _lobbySectionTitle.text = LocalizationManager.Get("ui.tab_lobby");
            if (_lobbyNameLabel != null) _lobbyNameLabel.text = LocalizationManager.Get("ui.lobby_name");
            if (_hostIpLabel != null) _hostIpLabel.text = LocalizationManager.Get("ui.host_ip_label");
            if (_hostIpLocalBtnLabel != null) _hostIpLocalBtnLabel.text = LocalizationManager.Get("ui.host_ip_local_btn");
            if (_hostIpLanBtnLabel != null) _hostIpLanBtnLabel.text = LocalizationManager.Get("ui.host_ip_lan_btn");
            if (_createLobbyBtnLabel != null) _createLobbyBtnLabel.text = LocalizationManager.Get("ui.create_lobby");
            if (_listLobbiesBtnLabel != null) _listLobbiesBtnLabel.text = LocalizationManager.Get("ui.refresh");
            if (_leaveLobbyBtnLabel != null) _leaveLobbyBtnLabel.text = LocalizationManager.Get("ui.leave_lobby");
            if (_startHostBtnLabel != null) _startHostBtnLabel.text = LocalizationManager.Get("ui.start_host");
            if (_shutdownNetBtnLabel != null) _shutdownNetBtnLabel.text = LocalizationManager.Get("ui.shutdown_net");
            if (_goSceneBtnLabel != null)
            {
                bool inBoss = SceneManager.GetActiveScene().name == AFSceneNames.BossArenaScene;
                _goSceneBtnLabel.text = LocalizationManager.Get(inBoss ? "ui.scene_homestead" : "ui.scene_boss");
            }
            if (_homesteadSectionTitle != null) _homesteadSectionTitle.text = LocalizationManager.Get("ui.scene_homestead");
            if (_allowVisitToggleLabel != null) _allowVisitToggleLabel.text = LocalizationManager.Get("ui.allow_visit");
            if (_allowStealToggleLabel != null) _allowStealToggleLabel.text = LocalizationManager.Get("ui.allow_steal");
            if (_loadHomeBtnLabel != null) _loadHomeBtnLabel.text = LocalizationManager.Get("ui.refresh");
            if (_saveHomeBtnLabel != null) _saveHomeBtnLabel.text = LocalizationManager.Get("ui.save_settings");
            if (_visitIdLabel != null) _visitIdLabel.text = LocalizationManager.Get("ui.owner_player_id");
            if (_visitBtnLabel != null) _visitBtnLabel.text = LocalizationManager.Get("ui.visit");
            if (_returnHomeBtnLabel != null) _returnHomeBtnLabel.text = LocalizationManager.Get("ui.return_home");

            if (_settingsLangTitle != null) _settingsLangTitle.text = "Ngôn ngữ / Language";
            if (_langViLabel != null) _langViLabel.text = LocalizationManager.Get("ui.lang_vi");
            if (_langEnLabel != null) _langEnLabel.text = LocalizationManager.Get("ui.lang_en");
            if (_langViBg != null) _langViBg.color = LocalizationManager.CurrentLanguage == GameLanguage.Vietnamese ? AFUiTheme.ButtonActive : AFUiTheme.ButtonDefault;
            if (_langEnBg != null) _langEnBg.color = LocalizationManager.CurrentLanguage == GameLanguage.English ? AFUiTheme.ButtonActive : AFUiTheme.ButtonDefault;
            if (_masterVolLabel != null) _masterVolLabel.text = LocalizationManager.Get("ui.master_volume");
            if (_sfxVolLabel != null) _sfxVolLabel.text = LocalizationManager.Get("ui.sfx_volume");
            if (_musicToggleLabel != null) _musicToggleLabel.text = LocalizationManager.Get("ui.chill_music_toggle");
            RefreshMusicToggleVisual();
            if (_groundIndicatorLabel != null) _groundIndicatorLabel.text = LocalizationManager.Get("ui.ground_indicator_label");
            RefreshGroundIndicatorToggleVisual();
            if (_camSensLabel != null) _camSensLabel.text = LocalizationManager.Get("ui.camera_sensitivity_label");
            if (_liquidGlassLabel != null)
            {
                _liquidGlassLabel.text = LocalizationManager.CurrentLanguage == GameLanguage.English
                    ? "Liquid Glass Blur (Frost Effect)"
                    : "Kính lỏng (Làm mờ nền)";
            }
            RefreshLiquidGlassToggleVisual();
            if (_devAdminTitle != null) _devAdminTitle.text = LocalizationManager.Get("ui.dev_admin_title");
            if (_devAdminHint != null) _devAdminHint.text = LocalizationManager.Get("ui.dev_admin_hint");
            if (_devKitWeaponsLabel != null) _devKitWeaponsLabel.text = LocalizationManager.Get("ui.dev_kit_weapons");
            if (_devKitMasterworkLabel != null) _devKitMasterworkLabel.text = LocalizationManager.Get("ui.dev_kit_masterwork");
            if (_devKitSl1Label != null) _devKitSl1Label.text = LocalizationManager.Get("ui.dev_kit_sl1");
            if (_devRefillVitalsLabel != null) _devRefillVitalsLabel.text = LocalizationManager.Get("ui.dev_refill_vitals");
            if (_devResetBossLabel != null) _devResetBossLabel.text = LocalizationManager.Get("ui.dev_reset_boss");
            if (_devFarmRichLabel != null) _devFarmRichLabel.text = LocalizationManager.Get("ui.dev_kit_farm_rich");
            if (_devFarmRipenLabel != null) _devFarmRipenLabel.text = LocalizationManager.Get("ui.dev_kit_farm_ripen");
            if (_devFarmMilestonesLabel != null) _devFarmMilestonesLabel.text = LocalizationManager.Get("ui.dev_kit_farm_milestones");
            if (_devFarmMutationsLabel != null) _devFarmMutationsLabel.text = LocalizationManager.Get("ui.dev_kit_farm_mutations");
            if (_devFarmPouchLabel != null) _devFarmPouchLabel.text = LocalizationManager.Get("ui.dev_kit_farm_pouch");
            if (_devToggleWeatherLabel != null) _devToggleWeatherLabel.text = LocalizationManager.Get("ui.dev_toggle_weather");
            if (_devFishStarterLabel != null) _devFishStarterLabel.text = LocalizationManager.Get("ui.dev_fish_starter");
            if (_devFishMaxLabel != null) _devFishMaxLabel.text = LocalizationManager.Get("ui.dev_fish_max");
            if (_devFishWhirlpoolLabel != null) _devFishWhirlpoolLabel.text = LocalizationManager.Get("ui.dev_fish_whirlpool");
            if (_devM8StarterLabel != null) _devM8StarterLabel.text = LocalizationManager.Get("ui.dev_m8_starter");
            if (_devM8MaxLabel != null) _devM8MaxLabel.text = LocalizationManager.Get("ui.dev_m8_max");
            if (_devM9StarterLabel != null) _devM9StarterLabel.text = LocalizationManager.Get("ui.dev_m9_starter");
            if (_devM9MaxLabel != null) _devM9MaxLabel.text = LocalizationManager.Get("ui.dev_m9_max");
        }

        private void SetTabLabel(RpgTab tab, string key)
        {
            if (_tabButtonLabels.TryGetValue(tab, out var lbl) && lbl != null)
            {
                lbl.text = LocalizationManager.Get(key);
            }
        }

        private void RefreshHeaderAndFooter()
        {
            var session = GameSessionState.Instance;
            if (session == null) return;

            if (_headerTitleText != null)
            {
                _headerTitleText.text = $"AF  •  {LocalizationManager.Get("ui.tab_" + TabToKeySuffix(ActiveTab))}";
            }

            if (_headerPlayerText != null)
            {
                string name = session.IsAuthenticated && !string.IsNullOrWhiteSpace(session.Profile?.DisplayName)
                    ? session.Profile.DisplayName
                    : LocalizationManager.Get("ui.not_logged_in");
                long gold = session.Profile?.Gold ?? 0;
                _headerPlayerText.text = $"{name}  |  {LocalizationManager.Get("ui.gold")}: {gold}";
            }

            if (_footerStatusText != null)
            {
                _footerStatusText.text = session.LastStatusMessage;
            }
        }

        private static string TabToKeySuffix(RpgTab tab)
        {
            switch (tab)
            {
                case RpgTab.Inventory: return "inventory";
                case RpgTab.Professions: return "professions";
                case RpgTab.Crafting: return "crafting";
                case RpgTab.Trade: return "trade";
                case RpgTab.Escrow: return "escrow";
                case RpgTab.LobbyHomestead: return "lobby";
                case RpgTab.Settings: return "settings";
                default: return "inventory";
            }
        }

        public void RefreshActiveTab()
        {
            RefreshHeaderAndFooter();
            switch (ActiveTab)
            {
                case RpgTab.Inventory: RefreshTabInventory(); break;
                case RpgTab.Professions: RefreshTabProfessions(); break;
                case RpgTab.Crafting: RefreshTabCrafting(); break;
                case RpgTab.Trade: RefreshTabTrade(); break;
                case RpgTab.Escrow: RefreshTabEscrow(); break;
                case RpgTab.LobbyHomestead: RefreshTabLobbyHomestead(); break;
                case RpgTab.Settings: RefreshTabSettings(); break;
            }
        }

        private void RefreshTabInventory()
        {
            if (_invListContent == null) return;
            AFUiTheme.ClearChildren(_invListContent);

            bool vi = LocalizationManager.CurrentLanguage != GameLanguage.English;
            var session = GameSessionState.Instance;
            var profile = session?.Profile;
            long gold = profile?.Gold ?? 0;
            int lootCount = session?.TripLoot.Count ?? 0;

            foreach (var kvp in _invFilterBgs)
            {
                if (kvp.Value != null)
                {
                    kvp.Value.color = kvp.Key == _inventoryFilter
                        ? new Color(0.95f, 0.78f, 0.35f, 0.24f)
                        : new Color(0.14f, 0.20f, 0.30f, 0.42f);
                }
            }
            if (_invFilterSlideIndicator != null && _invFilterButtons.TryGetValue(_inventoryFilter, out var activeFilterBtn) && activeFilterBtn != null)
            {
                _invFilterSlideIndicator.SetTarget(activeFilterBtn.GetComponent<RectTransform>());
            }

            if (_invSummaryText != null)
            {
                _invSummaryText.text = $"{LocalizationManager.Get("ui.gold")}: {gold}G   •   {LocalizationManager.Get("ui.trip_loot")}: {lootCount}";
            }

            if (_inventoryFilter == InventoryFilter.All && session != null && session.TripLoot.Count > 0)
            {
                var lootHeader = AFUiTheme.CreateText(_invListContent, "LootHeader", LocalizationManager.Get("ui.trip_loot"), 15f, true, AFUiTheme.TextWarning);
                lootHeader.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
                for (int i = 0; i < session.TripLoot.Count; i++)
                {
                    var s = session.TripLoot[i];
                    var card = AFUiTheme.CreatePanel(_invListContent, $"Loot_{i}", AFUiTheme.SubCardBackground, true, AFUiTheme.BorderSubtle);
                    card.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
                    var txt = AFUiTheme.CreateText(card, "Txt", $"{LocalizationManager.GetItemName(s.ItemId)}  x{s.Quantity}", 14f, false, AFUiTheme.TextPrimary);
                    AFUiTheme.Stretch(txt.rectTransform, 10f, 10f, 2f, 2f);
                }
            }

            // Equipment section
            var equipList = profile?.Equipment;
            if (_inventoryFilter == InventoryFilter.All || _inventoryFilter == InventoryFilter.Equipment)
            {
                var equipHeader = AFUiTheme.CreateText(_invListContent, "EquipHeader",
                    $"{LocalizationManager.Get("ui.equip")} ({equipList?.Count ?? 0})", 16f, true, AFUiTheme.TextGold);
                equipHeader.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

                if (equipList == null || equipList.Count == 0)
                {
                    var emptyEq = AFUiTheme.CreateText(_invListContent, "NoEquip", LocalizationManager.Get("ui.no_equipment"), 14f, false, AFUiTheme.TextSecondary);
                    emptyEq.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
                }
                else
                {
                    for (int i = 0; i < equipList.Count; i++)
                    {
                        var eq = equipList[i];
                        bool isSelected = _selectedEquipId == eq.Id;
                        var cardColor = isSelected ? new Color(0.24f, 0.30f, 0.44f, 0.78f) : AFUiTheme.CardBackground;
                        var card = AFUiTheme.CreatePanel(_invListContent, $"EquipCard_{i}", cardColor, true, AFUiTheme.GetQualityColor(eq.QualityTier));
                        card.gameObject.AddComponent<LayoutElement>().preferredHeight = 68f;
                        var cardBtn = card.gameObject.AddComponent<Button>();
                        cardBtn.targetGraphic = card.GetComponent<Image>();
                        var hlg = card.gameObject.AddComponent<HorizontalLayoutGroup>();
                        hlg.padding = new RectOffset(12, 12, 8, 8);
                        hlg.spacing = 10f;
                        hlg.childControlWidth = true;
                        hlg.childControlHeight = true;
                        hlg.childForceExpandWidth = false;

                        var infoCol = AFUiTheme.CreateRect(card, "Info");
                        infoCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                        var infoVlg = infoCol.gameObject.AddComponent<VerticalLayoutGroup>();
                        infoVlg.spacing = 2f;
                        infoVlg.childControlWidth = true;
                        infoVlg.childControlHeight = true;
                        infoVlg.childForceExpandWidth = true;

                        bool isWeapon = GameCatalog.Items.TryGetValue(eq.ItemId, out var eqDef) && eqDef.Slot == EquipmentSlot.Weapon;
                        string archTag = isWeapon ? $" ({LocalizationManager.GetWeaponArchetypeName(eqDef.WeaponArchetype)})" : string.Empty;
                        string enhTag = eq.EnhancementLevel > 0 ? $" +{eq.EnhancementLevel}" : string.Empty;
                        string runeTag = !string.IsNullOrEmpty(eq.RuneId) ? $" ★{LocalizationManager.GetItemName(eq.RuneId)}" : string.Empty;
                        string title = $"{LocalizationManager.GetItemName(eq.ItemId)}{enhTag}{archTag}  [{LocalizationManager.GetQualityName(eq.QualityTier)}]{runeTag}";
                        var titleTxt = AFUiTheme.CreateText(infoCol, "Title", title, 14.5f, true, AFUiTheme.GetQualityColor(eq.QualityTier));
                        titleTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;

                        var eff = CombatMath.GetEffectiveEquipmentStats(eq);
                        string crafter = string.IsNullOrWhiteSpace(eq.CrafterName) ? "-" : eq.CrafterName;
                        string statsLine = $"{LocalizationManager.Get("ui.attack")}: +{eff.AttackBonus}  |  " +
                                           $"{LocalizationManager.Get("ui.defense")}: +{eff.DefenseBonus}  |  " +
                                           $"{LocalizationManager.Get("ui.durability")}: {eq.Durability}/{eq.MaxDurability}  •  " +
                                           $"{LocalizationManager.Format("ui.crafter_by", crafter)}";
                        var statsTxt = AFUiTheme.CreateText(infoCol, "Stats", statsLine, 12.5f, false, AFUiTheme.TextSecondary);
                        statsTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

                        Guid capturedId = eq.Id;
                        cardBtn.onClick.AddListener(() =>
                        {
                            AudioSettingsManager.PlayClick();
                            _selectedEquipId = capturedId;
                            _selectedItemId = string.Empty;
                            RefreshTabInventory();
                        });

                        var resolvedSlot = GameSessionState.ResolveEffectiveSlot(eq);

                        if (isWeapon)
                        {
                            bool inPrimary = resolvedSlot == EquippedSlotKind.PrimaryWeapon;
                            bool inSecondary = resolvedSlot == EquippedSlotKind.SecondaryWeapon;

                            var (pBtn, _, _) = AFUiTheme.CreateButton(
                                card,
                                "EquipPrimaryBtn",
                                LocalizationManager.Get(inPrimary ? "ui.equipped_primary" : "ui.equip_primary"),
                                inPrimary ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonActive,
                                () => _ = EquipEquipmentAsync(capturedId, EquippedSlotKind.PrimaryWeapon),
                                width: 96f,
                                height: 36f,
                                fontSize: 12.5f);
                            pBtn.interactable = !inPrimary;

                            var (sBtn, _, _) = AFUiTheme.CreateButton(
                                card,
                                "EquipSecondaryBtn",
                                LocalizationManager.Get(inSecondary ? "ui.equipped_secondary" : "ui.equip_secondary"),
                                inSecondary ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonDefault,
                                () => _ = EquipEquipmentAsync(capturedId, EquippedSlotKind.SecondaryWeapon),
                                width: 96f,
                                height: 36f,
                                fontSize: 12.5f);
                            sBtn.interactable = !inSecondary;
                        }
                        else
                        {
                            string btnLabel = LocalizationManager.Get(eq.IsEquipped ? "ui.equipped" : "ui.equip");
                            Color btnColor = eq.IsEquipped ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonActive;
                            var (btn, _, _) = AFUiTheme.CreateButton(card, "EquipBtn", btnLabel, btnColor, () => _ = EquipEquipmentAsync(capturedId, EquippedSlotKind.Armor), width: 112f, height: 38f, fontSize: 13f);
                            btn.interactable = !eq.IsEquipped;
                        }
                    }
                }
            }

            // Inventory stacks (filtered cleanly)
            var invList = profile?.Inventory;
            if (_inventoryFilter != InventoryFilter.Equipment)
            {
                var filteredStacks = new List<InventoryStackDto>();
                if (invList != null)
                {
                    for (int i = 0; i < invList.Count; i++)
                    {
                        var st = invList[i];
                        if (_inventoryFilter == InventoryFilter.All
                            || (_inventoryFilter == InventoryFilter.Farm && IsFarmCategoryItem(st.ItemId))
                            || (_inventoryFilter == InventoryFilter.Materials && !IsFarmCategoryItem(st.ItemId)))
                        {
                            filteredStacks.Add(st);
                        }
                    }
                }

                var stackHeader = AFUiTheme.CreateText(_invListContent, "StackHeader",
                    $"{LocalizationManager.Get("ui.tab_inventory")} ({filteredStacks.Count})", 16f, true, AFUiTheme.TextGold);
                stackHeader.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

                if (filteredStacks.Count == 0)
                {
                    var emptyInv = AFUiTheme.CreateText(_invListContent, "NoItems", LocalizationManager.Get("ui.no_items"), 14f, false, AFUiTheme.TextSecondary);
                    emptyInv.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
                }
                else
                {
                    for (int i = 0; i < filteredStacks.Count; i++)
                    {
                        var stack = filteredStacks[i];
                        bool isSelected = _selectedEquipId == Guid.Empty && string.Equals(_selectedItemId, stack.ItemId, StringComparison.Ordinal);
                        Color rowColor = isSelected ? new Color(0.24f, 0.34f, 0.50f, 0.78f) : AFUiTheme.SubCardBackground;
                        var card = AFUiTheme.CreatePanel(_invListContent, $"Stack_{i}", rowColor, true, isSelected ? AFUiTheme.BorderGold : AFUiTheme.BorderSubtle);
                        card.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
                        var btn = card.gameObject.AddComponent<Button>();
                        btn.targetGraphic = card.GetComponent<Image>();
                        if (card.gameObject.GetComponent<AFGlassInteractiveButton>() == null)
                        {
                            card.gameObject.AddComponent<AFGlassInteractiveButton>();
                        }

                        var hlg = card.gameObject.AddComponent<HorizontalLayoutGroup>();
                        hlg.padding = new RectOffset(12, 12, 4, 4);
                        hlg.spacing = 8f;
                        hlg.childControlWidth = true;
                        hlg.childControlHeight = true;
                        hlg.childForceExpandWidth = false;

                        var nameTxt = AFUiTheme.CreateText(card, "Name", LocalizationManager.GetItemName(stack.ItemId), 14f, true, AFUiTheme.TextPrimary);
                        nameTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                        string catTag = GetShortItemCategoryTag(stack.ItemId, vi);
                        var catTxt = AFUiTheme.CreateText(card, "Category", catTag, 12f, false, AFUiTheme.TextSecondary, TextAlignmentOptions.MidlineRight);
                        catTxt.gameObject.AddComponent<LayoutElement>().minWidth = 96f;

                        var qtyTxt = AFUiTheme.CreateText(card, "Qty", $"x{stack.Quantity}", 14f, true, AFUiTheme.TextGold, TextAlignmentOptions.MidlineRight);
                        qtyTxt.gameObject.AddComponent<LayoutElement>().minWidth = 64f;

                        string capturedItemId = stack.ItemId;
                        btn.onClick.AddListener(() =>
                        {
                            AudioSettingsManager.PlayClick();
                            _selectedItemId = capturedItemId;
                            _selectedEquipId = Guid.Empty;
                            RefreshTabInventory();
                        });
                    }
                }
            }

            RefreshInventoryDetailPanel(vi, session);
        }

        private static bool IsFarmCategoryItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            return itemId.StartsWith("seed_", StringComparison.Ordinal)
                   || itemId.StartsWith("crop_", StringComparison.Ordinal)
                   || itemId.StartsWith("fish_", StringComparison.Ordinal)
                   || itemId.StartsWith("fert_", StringComparison.Ordinal)
                   || itemId.StartsWith("bait_", StringComparison.Ordinal)
                   || itemId.StartsWith("mystery_pouch", StringComparison.Ordinal);
        }

        private static string GetShortItemCategoryTag(string itemId, bool vi)
        {
            if (string.IsNullOrEmpty(itemId)) return "-";
            if (itemId.StartsWith("seed_", StringComparison.Ordinal)) return vi ? "Hạt giống" : "Seed";
            if (itemId.StartsWith("crop_", StringComparison.Ordinal)) return vi ? "Nông sản" : "Crop";
            if (itemId.StartsWith("fert_", StringComparison.Ordinal)) return vi ? "Phân bón" : "Fertilizer";
            if (itemId.StartsWith("fish_", StringComparison.Ordinal)) return vi ? "Cá câu" : "Fish";
            if (itemId.StartsWith("mat_", StringComparison.Ordinal) || itemId.StartsWith("ore_", StringComparison.Ordinal) || itemId.StartsWith("ingot_", StringComparison.Ordinal))
                return vi ? "Vật liệu" : "Material";
            if (itemId.StartsWith("gem_", StringComparison.Ordinal) || itemId.StartsWith("geode_", StringComparison.Ordinal))
                return vi ? "Đá quý" : "Gem";
            if (itemId.StartsWith("food_", StringComparison.Ordinal) || itemId.StartsWith("elixir_", StringComparison.Ordinal))
                return vi ? "Thực phẩm" : "Consumable";
            return vi ? "Vật phẩm" : "Item";
        }

        private void RefreshInventoryDetailPanel(bool vi, GameSessionState session)
        {
            if (_invDetailRoot == null) return;
            AFUiTheme.ClearChildren(_invDetailRoot);

            var profile = session?.Profile;
            EquipmentInstanceDto selectedEq = null;
            if (_selectedEquipId != Guid.Empty && profile?.Equipment != null)
            {
                for (int i = 0; i < profile.Equipment.Count; i++)
                {
                    if (profile.Equipment[i].Id == _selectedEquipId)
                    {
                        selectedEq = profile.Equipment[i];
                        break;
                    }
                }
            }

            if (selectedEq != null)
            {
                bool isWeapon = GameCatalog.Items.TryGetValue(selectedEq.ItemId, out var eqDef) && eqDef.Slot == EquipmentSlot.Weapon;
                var eff = CombatMath.GetEffectiveEquipmentStats(selectedEq);
                string title = $"{LocalizationManager.GetItemName(selectedEq.ItemId)}";
                if (selectedEq.EnhancementLevel > 0) title += $" +{selectedEq.EnhancementLevel}";

                var titleTxt = AFUiTheme.CreateText(_invDetailRoot, "DetailTitle", title, 18f, true, AFUiTheme.GetQualityColor(selectedEq.QualityTier));
                titleTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;

                string sub = $"[{LocalizationManager.GetQualityName(selectedEq.QualityTier)}]";
                if (isWeapon) sub += $"  •  {LocalizationManager.GetWeaponArchetypeName(eqDef.WeaponArchetype)}";
                var subTxt = AFUiTheme.CreateText(_invDetailRoot, "DetailSub", sub, 13.5f, false, AFUiTheme.TextSecondary);
                subTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

                var statsCard = AFUiTheme.CreatePanel(_invDetailRoot, "DetailStats", AFUiTheme.SubCardBackground, true, AFUiTheme.BorderSubtle);
                statsCard.gameObject.AddComponent<LayoutElement>().preferredHeight = 104f;
                string crafter = string.IsNullOrWhiteSpace(selectedEq.CrafterName) ? "-" : selectedEq.CrafterName;
                string statsBody = $"{LocalizationManager.Get("ui.attack")}: +{eff.AttackBonus}\n" +
                                   $"{LocalizationManager.Get("ui.defense")}: +{eff.DefenseBonus}\n" +
                                   $"{LocalizationManager.Get("ui.durability")}: {selectedEq.Durability}/{selectedEq.MaxDurability}\n" +
                                   $"{LocalizationManager.Format("ui.crafter_by", crafter)}";
                var sbTxt = AFUiTheme.CreateText(statsCard, "Body", statsBody, 13.5f, false, AFUiTheme.TextPrimary, TextAlignmentOptions.TopLeft);
                AFUiTheme.Stretch(sbTxt.rectTransform, 12f, 12f, 10f, 10f);

                string tip = vi
                    ? "Mẹo: Trang bị vào ô Chính [1] / Phụ [2] hoặc mang ra Lò Rèn để cường hóa + khảm Ngọc."
                    : "Tip: Equip to Primary [1] / Secondary [2] or bring to the Forge to enhance & socket gems.";
                var tipTxt = AFUiTheme.CreateText(_invDetailRoot, "DetailTip", tip, 13f, false, AFUiTheme.TextSecondary, TextAlignmentOptions.TopLeft);
                tipTxt.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

                Guid capId = selectedEq.Id;
                if (isWeapon)
                {
                    var row = CreateHorizontalRow(_invDetailRoot, "DetailActions", 38f);
                    AFUiTheme.CreateButton(row, "DetailEquip1", LocalizationManager.Get("ui.equip_primary"), AFUiTheme.ButtonActive, () => _ = EquipEquipmentAsync(capId, EquippedSlotKind.PrimaryWeapon), height: 36f, fontSize: 13f);
                    AFUiTheme.CreateButton(row, "DetailEquip2", LocalizationManager.Get("ui.equip_secondary"), AFUiTheme.ButtonDefault, () => _ = EquipEquipmentAsync(capId, EquippedSlotKind.SecondaryWeapon), height: 36f, fontSize: 13f);
                }
                else
                {
                    AFUiTheme.CreateButton(_invDetailRoot, "DetailEquipArmor", LocalizationManager.Get("ui.equip"), AFUiTheme.ButtonActive, () => _ = EquipEquipmentAsync(capId, EquippedSlotKind.Armor), height: 38f, fontSize: 14f);
                }
                return;
            }

            if (!string.IsNullOrEmpty(_selectedItemId) && session != null && session.GetInventoryQuantity(_selectedItemId) > 0)
            {
                int qty = session.GetInventoryQuantity(_selectedItemId);
                var titleTxt = AFUiTheme.CreateText(_invDetailRoot, "DetailTitle", LocalizationManager.GetItemName(_selectedItemId), 18f, true, AFUiTheme.TextGold);
                titleTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;

                var qtyBadge = AFUiTheme.CreateText(_invDetailRoot, "DetailQty",
                    $"{GetShortItemCategoryTag(_selectedItemId, vi)}  •  x{qty}", 14f, true, AFUiTheme.TextSuccess);
                qtyBadge.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

                string guide = BuildItemActionGuide(_selectedItemId, vi);
                var descCard = AFUiTheme.CreatePanel(_invDetailRoot, "DetailDesc", AFUiTheme.SubCardBackground, true, AFUiTheme.BorderSubtle);
                descCard.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
                var descTxt = AFUiTheme.CreateText(descCard, "Body", guide, 13.5f, false, AFUiTheme.TextPrimary, TextAlignmentOptions.TopLeft);
                AFUiTheme.Stretch(descTxt.rectTransform, 12f, 12f, 10f, 10f);

                if (_selectedItemId.StartsWith("seed_", StringComparison.Ordinal))
                {
                    string capturedSeed = _selectedItemId;
                    AFUiTheme.CreateButton(_invDetailRoot, "QuickSelectSeedBtn",
                        vi ? "Chọn gieo nhanh trên ruộng" : "Select for Quick Planting",
                        AFUiTheme.ButtonSuccess,
                        () =>
                        {
                            AudioSettingsManager.PlayClick();
                            session.SetSelectedFarmItem(capturedSeed);
                            session.PushToast(vi ? $"Đã chọn {LocalizationManager.GetItemName(capturedSeed)} để gieo!" : $"Selected {LocalizationManager.GetItemName(capturedSeed)}!");
                        }, height: 38f, fontSize: 13.5f);
                }
                else if (_selectedItemId.StartsWith("ore_", StringComparison.Ordinal) || _selectedItemId.StartsWith("ingot_", StringComparison.Ordinal))
                {
                    AFUiTheme.CreateButton(_invDetailRoot, "OpenForgeTabBtn",
                        vi ? "Mở Chế Tác / Lò Rèn" : "Open Crafting / Forge",
                        AFUiTheme.ButtonActive,
                        () =>
                        {
                            AudioSettingsManager.PlayClick();
                            OpenCrafting(focusBlacksmithing: true);
                        }, height: 38f, fontSize: 13.5f);
                }
                else if (_selectedItemId.StartsWith("crop_", StringComparison.Ordinal) || _selectedItemId.StartsWith("fish_", StringComparison.Ordinal))
                {
                    AFUiTheme.CreateButton(_invDetailRoot, "OpenCookTabBtn",
                        vi ? "Mở Nấu Ăn / Chế Tác" : "Open Cooking / Crafting",
                        AFUiTheme.ButtonActive,
                        () =>
                        {
                            AudioSettingsManager.PlayClick();
                            OpenCrafting(focusBlacksmithing: false);
                        }, height: 38f, fontSize: 13.5f);
                }
                return;
            }

            // Default intuitive overview when nothing is selected
            var ovTitle = AFUiTheme.CreateText(_invDetailRoot, "OverviewTitle",
                vi ? "Tổng Quan Nhanh" : "Quick Overview", 18f, true, AFUiTheme.TextGold);
            ovTitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;

            int tier = session != null ? session.HomesteadTier : 1;
            var perks = session != null ? session.GetHomesteadTierPerks(tier) : default;
            var homeCard = AFUiTheme.CreatePanel(_invDetailRoot, "HomeTierCard", AFUiTheme.SubCardBackground, true, AFUiTheme.BorderSubtle);
            homeCard.gameObject.AddComponent<LayoutElement>().preferredHeight = 96f;
            string homeSummary = vi
                ? $"Căn Cứ Cấp {tier}: {perks.Title}\n• Vàng hiện có: {profile?.Gold ?? 0}G\n• Thể lực cộng thêm: +{perks.MaxStaminaBonus:0} (Hồi +{perks.StaminaRegenBonus * 100f:0}%)"
                : $"Homestead Tier {tier}: {perks.Title}\n• Gold: {profile?.Gold ?? 0}G\n• Stamina Bonus: +{perks.MaxStaminaBonus:0} (+{perks.StaminaRegenBonus * 100f:0}% Regen)";
            var homeTxt = AFUiTheme.CreateText(homeCard, "Body", homeSummary, 13.5f, false, AFUiTheme.TextPrimary, TextAlignmentOptions.TopLeft);
            AFUiTheme.Stretch(homeTxt.rectTransform, 12f, 12f, 10f, 10f);

            var guideCard = AFUiTheme.CreatePanel(_invDetailRoot, "QuickGuideCard", AFUiTheme.SubCardBackground, true, AFUiTheme.BorderSubtle);
            guideCard.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            string quickGuide = vi
                ? "Hướng dẫn thao tác nhanh:\n\n• Bấm vào từng vật phẩm bên trái để xem công dụng và nút dùng nhanh.\n• Phím [B]: Mở chế độ xây dựng căn cứ 2.0.\n• Phím [U]: Nâng cấp nhà (gần giường) hoặc nâng cấp đất.\n• Phím [F]: Đứng gần đài Nấu / Rèn / Hồ câu / Thùng bán để tương tác."
                : "Quick Tips:\n\n• Click any item on the left to inspect its details and quick actions.\n• [B]: Enter Homestead Build Mode 2.0.\n• [U]: Upgrade Manor (near bed) or Farm Soil.\n• [E]: Interact with stations around your homestead.";
            var gTxt = AFUiTheme.CreateText(guideCard, "Body", quickGuide, 13f, false, AFUiTheme.TextSecondary, TextAlignmentOptions.TopLeft);
            AFUiTheme.Stretch(gTxt.rectTransform, 12f, 12f, 10f, 10f);
        }

        private static string BuildItemActionGuide(string itemId, bool vi)
        {
            if (itemId.StartsWith("seed_", StringComparison.Ordinal))
            {
                return vi
                    ? "Hạt giống trồng trọt.\n\nCách dùng:\n1. Bấm 'Chọn gieo nhanh' bên dưới hoặc nhấn phím [1..5] ở thanh hạt giống.\n2. Lại gần ô đất nông trại và nhấn [E] để gieo + tưới nước."
                    : "Farming Seed.\n\nHow to use:\n1. Click 'Select for Quick Planting' below or use quickbar keys.\n2. Walk to a farm plot and press [E] to plant.";
            }
            if (itemId.StartsWith("mat_", StringComparison.Ordinal))
            {
                return vi
                    ? "Nguyên liệu xây dựng & nâng cấp.\n\nCách dùng:\n• Nhấn [B] để xây công trình mới cho căn cứ.\n• Đứng cạnh Giường hoặc bấm nút 'Nâng Nhà' trong Build Mode để nâng cấp Trang Viên Cấp 2 & 3."
                    : "Building & Upgrade Material.\n\nHow to use:\n• Press [B] to place homestead structures.\n• Stand near Bed or click 'Upgrade Base' in Build Mode to upgrade to Manor Tier 2 & 3.";
            }
            if (itemId.StartsWith("ore_", StringComparison.Ordinal) || itemId.StartsWith("ingot_", StringComparison.Ordinal))
            {
                return vi
                    ? "Khoáng sản luyện kim.\n\nCách dùng:\n• Nung thỏi hoặc chế tạo vũ khí/giáp ở Lò Rèn.\n• Dùng để cường hóa trang bị (+1..+5)."
                    : "Metal Ore / Ingot.\n\nHow to use:\n• Smelt or forge weapons/armor at the Forge.\n• Enhance equipment (+1..+5).";
            }
            if (itemId.StartsWith("crop_", StringComparison.Ordinal) || itemId.StartsWith("fish_", StringComparison.Ordinal))
            {
                return vi
                    ? "Nông sản / Hải sản thu hoạch.\n\nCách dùng:\n• Bỏ vào Thùng Xuất Hàng để bán lấy Vàng mỗi ngày.\n• Hoặc nấu ăn / chế thuốc tăng buff trước khi đánh Boss."
                    : "Harvested Crop / Catch.\n\nHow to use:\n• Ship in the Shipping Bin for Gold.\n• Or cook dishes & brew buffs before Boss runs.";
            }
            return vi
                ? "Vật phẩm dùng trong chế tác, giao dịch hoặc nâng cấp tại căn cứ."
                : "Item usable for crafting, trading, or homestead upgrades.";
        }

        private void RefreshTabProfessions()
        {
            if (_profListContent == null) return;
            AFUiTheme.ClearChildren(_profListContent);

            var allProfs = (ProfessionType[])Enum.GetValues(typeof(ProfessionType));
            for (int i = 0; i < allProfs.Length; i++)
            {
                var prof = allProfs[i];
                int level = GetProfessionLevel(prof);
                int xp = GetProfessionXp(prof);
                float progress = ProfessionMath.GetLevelProgress(xp);

                var card = AFUiTheme.CreatePanel(_profListContent, $"Prof_{prof}", AFUiTheme.CardBackground, true, AFUiTheme.BorderSubtle);
                var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.padding = new RectOffset(12, 12, 10, 10);
                vlg.spacing = 6f;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;

                var topRow = CreateHorizontalRow(card, "TopRow", 26f);
                var nameTxt = AFUiTheme.CreateText(topRow, "Name", LocalizationManager.GetProfessionName(prof), 16f, true, AFUiTheme.TextGold);
                nameTxt.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;

                var lvlTxt = AFUiTheme.CreateText(topRow, "Lvl",
                    $"{LocalizationManager.Format("ui.level", level)}  •  {LocalizationManager.Format("ui.xp", xp)}",
                    14f, true, AFUiTheme.TextPrimary, TextAlignmentOptions.MidlineRight);
                lvlTxt.gameObject.GetComponent<LayoutElement>().minWidth = 200f;

                var (xpFill, xpLabel) = AFUiTheme.CreateProgressBar(card, "XpBar", AFUiTheme.XpFill, 18f, 12f);
                xpFill.fillAmount = progress;
                xpLabel.text = $"{Mathf.RoundToInt(progress * 100f)}%";

                var recipes = GetRecipesForProfession(prof);
                for (int r = 0; r < recipes.Count; r++)
                {
                    var rec = recipes[r];
                    bool unlocked = level >= rec.RequiredLevel;
                    var recRow = CreateHorizontalRow(card, $"Rec_{rec.Id}", 24f);
                    var recName = AFUiTheme.CreateText(recRow, "Name",
                        $"• {LocalizationManager.GetRecipeName(rec.Id)} ({LocalizationManager.Format("ui.level_req", rec.RequiredLevel)})",
                        13.5f, false, unlocked ? AFUiTheme.TextPrimary : AFUiTheme.TextSecondary);
                    recName.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;

                    string statusText = unlocked
                        ? LocalizationManager.Get("ui.unlocked")
                        : LocalizationManager.Format("ui.locked_level", rec.RequiredLevel);
                    var recStatus = AFUiTheme.CreateText(recRow, "Status", statusText, 13f, true,
                        unlocked ? AFUiTheme.TextSuccess : AFUiTheme.TextDanger, TextAlignmentOptions.MidlineRight);
                    recStatus.gameObject.GetComponent<LayoutElement>().minWidth = 140f;
                }
            }
        }

        private void RefreshTabCrafting()
        {
            if (_craftAllBg != null) _craftAllBg.color = _craftingFilter == CraftingFilter.All ? AFUiTheme.ButtonActive : AFUiTheme.ButtonDefault;
            if (_craftCookBg != null) _craftCookBg.color = _craftingFilter == CraftingFilter.Cooking ? AFUiTheme.ButtonActive : AFUiTheme.ButtonDefault;
            if (_craftForgeBg != null) _craftForgeBg.color = _craftingFilter == CraftingFilter.Forge ? AFUiTheme.ButtonActive : AFUiTheme.ButtonDefault;

            if (_craftListContent == null) return;
            AFUiTheme.ClearChildren(_craftListContent);

            bool isAuth = GameSessionState.Instance != null && GameSessionState.Instance.IsAuthenticated;

            if (_craftingFilter == CraftingFilter.All || _craftingFilter == CraftingFilter.Cooking)
            {
                var cookHeader = AFUiTheme.CreateText(_craftListContent, "CookHeader", LocalizationManager.Get("ui.cooking_section"), 16f, true, AFUiTheme.TextGold);
                cookHeader.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;
                BuildCraftingCards(ProfessionType.CookingAlchemy, isAuth);
            }

            if (_craftingFilter == CraftingFilter.All || _craftingFilter == CraftingFilter.Forge)
            {
                var forgeHeader = AFUiTheme.CreateText(_craftListContent, "ForgeHeader", LocalizationManager.Get("ui.forge_section"), 16f, true, AFUiTheme.TextGold);
                forgeHeader.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;
                BuildCraftingCards(ProfessionType.Blacksmithing, isAuth);
            }
        }

        private void BuildCraftingCards(ProfessionType profession, bool isAuth)
        {
            int myLevel = GetProfessionLevel(profession);
            var recipes = GetRecipesForProfession(profession);

            for (int i = 0; i < recipes.Count; i++)
            {
                var rec = recipes[i];
                bool levelMet = myLevel >= rec.RequiredLevel;
                bool hasMaterials = CheckRecipeMaterials(rec, out string ingSummary);

                var card = AFUiTheme.CreatePanel(_craftListContent, $"Craft_{rec.Id}", AFUiTheme.CardBackground, true,
                    levelMet ? AFUiTheme.BorderSubtle : AFUiTheme.ButtonDanger);
                card.gameObject.AddComponent<LayoutElement>().preferredHeight = 76f;
                var hlg = card.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(12, 12, 8, 8);
                hlg.spacing = 12f;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;

                var infoCol = AFUiTheme.CreateRect(card, "Info");
                infoCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                var infoVlg = infoCol.gameObject.AddComponent<VerticalLayoutGroup>();
                infoVlg.spacing = 3f;
                infoVlg.childControlWidth = true;
                infoVlg.childControlHeight = true;
                infoVlg.childForceExpandWidth = true;

                string lvlStatus = levelMet
                    ? LocalizationManager.Get("ui.unlocked")
                    : LocalizationManager.Format("ui.locked_level", rec.RequiredLevel);
                string titleText = $"{LocalizationManager.GetRecipeName(rec.Id)}   [{LocalizationManager.Format("ui.level_req", rec.RequiredLevel)} • {lvlStatus}]";
                var titleTxt = AFUiTheme.CreateText(infoCol, "Title", titleText, 15f, true, levelMet ? AFUiTheme.TextGold : AFUiTheme.TextWarning);
                titleTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;

                string outputNote = BuildRecipeOutputPreview(rec);
                var ingTxt = AFUiTheme.CreateText(infoCol, "Ing", $"{LocalizationManager.Get("ui.ingredients")}: {ingSummary}  |  {outputNote}",
                    13f, false, hasMaterials ? AFUiTheme.TextPrimary : AFUiTheme.TextDanger);
                ingTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

                string capturedId = rec.Id;
                bool isForge = profession == ProfessionType.Blacksmithing;
                string btnText = isForge ? LocalizationManager.Get("ui.forge") : LocalizationManager.Get("ui.cook");
                Color btnColor = levelMet && hasMaterials ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonMuted;
                var (btn, _, _) = AFUiTheme.CreateButton(card, "CraftBtn", btnText, btnColor, () =>
                {
                    if (isForge) _ = ForgeRecipeAsync(capturedId);
                    else _ = CookRecipeAsync(capturedId);
                }, width: 130f, height: 42f);
                btn.interactable = isAuth && levelMet;
            }
        }

        private void RefreshTabTrade()
        {
            if (_tradeDynamicContent == null) return;
            AFUiTheme.ClearChildren(_tradeDynamicContent);

            var session = GameSessionState.Instance;
            var lobby = session?.ActiveLobby;
            Guid myId = session?.Profile?.Id ?? Guid.Empty;

            if (lobby != null && lobby.Members != null && lobby.Members.Count > 0)
            {
                var quickHeader = AFUiTheme.CreateText(_tradeDynamicContent, "QuickPickHeader", LocalizationManager.Get("ui.tab_lobby"), 14f, true, AFUiTheme.TextGold);
                quickHeader.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;
                for (int i = 0; i < lobby.Members.Count; i++)
                {
                    var m = lobby.Members[i];
                    if (m.PlayerId == myId) continue;
                    var captured = m.PlayerId.ToString();
                    AFUiTheme.CreateButton(_tradeDynamicContent, $"Pick_{i}", $"{m.DisplayName} ({captured})", AFUiTheme.ButtonDefault, () =>
                    {
                        _tradeTargetId = captured;
                        if (_tradeTargetInput != null) _tradeTargetInput.text = captured;
                    }, height: 30f, fontSize: 13f);
                }
            }

            var equipList = session?.Profile?.Equipment;
            if (equipList != null && equipList.Count > 0)
            {
                var gearHeader = AFUiTheme.CreateText(_tradeDynamicContent, "GearHeader", LocalizationManager.Get("ui.equip"), 14f, true, AFUiTheme.TextGold);
                gearHeader.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;
                for (int i = 0; i < equipList.Count; i++)
                {
                    var eq = equipList[i];
                    if (eq.IsEquipped) continue;
                    bool selected = _selectedTradeEquipmentIds.Contains(eq.Id);
                    string lbl = $"{LocalizationManager.GetItemName(eq.ItemId)} [{LocalizationManager.GetQualityName(eq.QualityTier)}] — {eq.CrafterName}";
                    Guid capturedEqId = eq.Id;
                    AFUiTheme.CreateToggle(_tradeDynamicContent, $"TradeEq_{i}", lbl, selected, isOn =>
                    {
                        if (isOn) _selectedTradeEquipmentIds.Add(capturedEqId);
                        else _selectedTradeEquipmentIds.Remove(capturedEqId);
                    }, height: 28f);
                }
            }

            var trade = session?.ActiveTrade;
            if (trade != null)
            {
                var tradeCard = AFUiTheme.CreatePanel(_tradeDynamicContent, "ActiveTradeCard", AFUiTheme.CardBackground, true, AFUiTheme.BorderGold);
                var vlg = tradeCard.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.padding = new RectOffset(12, 12, 10, 10);
                vlg.spacing = 6f;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;

                var statusTxt = AFUiTheme.CreateText(tradeCard, "TradeStatus",
                    $"{LocalizationManager.Get("ui.status")}: {trade.Status}  ({trade.Id})", 15f, true, AFUiTheme.TextGold);
                statusTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;

                var cols = CreateHorizontalRow(tradeCard, "Cols", 90f);
                BuildTradeParticipantBox(cols, LocalizationManager.Get("ui.player_a"), trade.PlayerA);
                BuildTradeParticipantBox(cols, LocalizationManager.Get("ui.player_b"), trade.PlayerB);
            }
        }

        private void BuildTradeParticipantBox(RectTransform parent, string roleLabel, TradeParticipantOfferDto offer)
        {
            var box = AFUiTheme.CreatePanel(parent, $"Box_{roleLabel}", AFUiTheme.SubCardBackground, true, AFUiTheme.BorderSubtle);
            box.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var vlg = box.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(8, 8, 6, 6);
            vlg.spacing = 3f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;

            string lockBadge = offer.Locked ? $"[{LocalizationManager.Get("ui.locked")}]" : string.Empty;
            string confBadge = offer.Confirmed ? $"[{LocalizationManager.Get("ui.confirmed")}]" : string.Empty;
            var header = AFUiTheme.CreateText(box, "Header", $"{roleLabel}: {offer.DisplayName} {lockBadge} {confBadge}", 14f, true, AFUiTheme.TextPrimary);
            header.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            var sb = new StringBuilder();
            sb.Append($"{LocalizationManager.Get("ui.gold")}: {offer.GoldAmount}");
            if (offer.Items != null)
            {
                for (int i = 0; i < offer.Items.Count; i++)
                {
                    sb.Append($"  •  {LocalizationManager.GetItemName(offer.Items[i].ItemId)} x{offer.Items[i].Quantity}");
                }
            }
            if (offer.EquipmentInstanceIds != null && offer.EquipmentInstanceIds.Count > 0)
            {
                sb.Append($"  •  Gear x{offer.EquipmentInstanceIds.Count}");
            }

            var detail = AFUiTheme.CreateText(box, "Detail", sb.ToString(), 13f, false, AFUiTheme.TextSecondary);
            detail.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
        }

        private void RefreshTabEscrow()
        {
            if (_escrowListContent == null) return;
            AFUiTheme.ClearChildren(_escrowListContent);

            var contracts = GameSessionState.Instance?.EscrowContracts;
            if (contracts == null || contracts.Count == 0)
            {
                var empty = AFUiTheme.CreateText(_escrowListContent, "NoEscrow", LocalizationManager.Get("ui.no_escrows"), 14f, false, AFUiTheme.TextSecondary);
                empty.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
                return;
            }

            Guid myId = GameSessionState.Instance?.Profile?.Id ?? Guid.Empty;
            for (int i = 0; i < contracts.Count; i++)
            {
                var c = contracts[i];
                var card = AFUiTheme.CreatePanel(_escrowListContent, $"Escrow_{i}", AFUiTheme.CardBackground, true, AFUiTheme.BorderSubtle);
                var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.padding = new RectOffset(12, 12, 8, 8);
                vlg.spacing = 4f;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;

                var row = CreateHorizontalRow(card, "Row", 36f);
                string summary = $"{LocalizationManager.GetRecipeName(c.RecipeId)}  •  {c.GoldFee} {LocalizationManager.Get("ui.gold")}  •  [{c.Status}]  " +
                                 $"({LocalizationManager.Get("ui.client")}: {c.ClientDisplayName}" +
                                 (string.IsNullOrEmpty(c.BlacksmithDisplayName) ? ")" : $", {LocalizationManager.Get("ui.blacksmith")}: {c.BlacksmithDisplayName})");
                var lbl = AFUiTheme.CreateText(row, "Label", summary, 14f, true, AFUiTheme.TextPrimary);
                lbl.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;

                Guid capturedId = c.Id;
                if (c.Status == EscrowStatus.Open && c.ClientPlayerId != myId)
                {
                    AFUiTheme.CreateButton(row, "AcceptBtn", LocalizationManager.Get("ui.accept"), AFUiTheme.ButtonActive, () => _ = AcceptEscrowAsync(capturedId), width: 110f, height: 32f);
                }
                if (c.Status == EscrowStatus.InProgress && c.BlacksmithPlayerId == myId)
                {
                    AFUiTheme.CreateButton(row, "CompleteBtn", LocalizationManager.Get("ui.complete"), AFUiTheme.ButtonSuccess, () => _ = CompleteEscrowAsync(capturedId), width: 120f, height: 32f);
                }
                if ((c.Status == EscrowStatus.Open || c.Status == EscrowStatus.InProgress) && (c.ClientPlayerId == myId || c.BlacksmithPlayerId == myId))
                {
                    AFUiTheme.CreateButton(row, "CancelBtn", LocalizationManager.Get("ui.cancel"), AFUiTheme.ButtonDanger, () => _ = CancelEscrowAsync(capturedId), width: 95f, height: 32f);
                }

                if (c.ResultEquipment != null)
                {
                    string resLine = $"{LocalizationManager.GetItemName(c.ResultEquipment.ItemId)} [{LocalizationManager.GetQualityName(c.ResultEquipment.QualityTier)}] " +
                                     $"{LocalizationManager.Get("ui.attack")}+{c.ResultEquipment.AttackBonus} {LocalizationManager.Get("ui.defense")}+{c.ResultEquipment.DefenseBonus} • " +
                                     $"{LocalizationManager.Format("ui.crafter_by", c.ResultEquipment.CrafterName)}";
                    var resTxt = AFUiTheme.CreateText(card, "ResultEquip", resLine, 13f, false, AFUiTheme.TextSuccess);
                    resTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;
                }
            }
        }

        private void RefreshTabLobbyHomestead()
        {
            var session = GameSessionState.Instance;
            if (_playerIdCopyInput != null)
            {
                _playerIdCopyInput.text = session != null && session.IsAuthenticated
                    ? $"PlayerId: {session.Profile.Id}"
                    : LocalizationManager.Get("ui.not_logged_in");
            }
            SyncHomesteadSettingsInputs();

            if (_lobbyDynamicContent == null) return;
            AFUiTheme.ClearChildren(_lobbyDynamicContent);

            if (session?.ActiveLobby != null)
            {
                var l = session.ActiveLobby;
                var activeTxt = AFUiTheme.CreateText(_lobbyDynamicContent, "ActiveLobby",
                    $"Active Lobby: {l.Name} ({l.Members.Count}/{l.MaxPlayers}) [{l.HostAddress}:{l.Port}]",
                    14f, true, AFUiTheme.TextSuccess);
                activeTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
            }

            if (_lobbies == null || _lobbies.Count == 0)
            {
                var empty = AFUiTheme.CreateText(_lobbyDynamicContent, "NoLobbies", LocalizationManager.Get("ui.no_lobbies"), 13.5f, false, AFUiTheme.TextSecondary);
                empty.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
            }
            else
            {
                for (int i = 0; i < _lobbies.Count; i++)
                {
                    var lobby = _lobbies[i];
                    var row = AFUiTheme.CreatePanel(_lobbyDynamicContent, $"Lobby_{i}", AFUiTheme.SubCardBackground, true, AFUiTheme.BorderSubtle);
                    row.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
                    var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                    hlg.padding = new RectOffset(10, 10, 4, 4);
                    hlg.spacing = 8f;
                    hlg.childControlWidth = true;
                    hlg.childControlHeight = true;
                    hlg.childForceExpandWidth = false;

                    var info = AFUiTheme.CreateText(row, "Info", $"{lobby.Name} ({lobby.Members.Count}/{lobby.MaxPlayers}) [{lobby.HostAddress}:{lobby.Port}]", 14f, false, AFUiTheme.TextPrimary);
                    info.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                    var captured = lobby;
                    AFUiTheme.CreateButton(row, "JoinBtn", LocalizationManager.Get("ui.join_lobby"), AFUiTheme.ButtonSuccess, () => _ = JoinLobbyAndClientAsync(captured), width: 120f, height: 32f);
                }
            }

            // Online & Recent Players section (1-click Trade & Visit Homestead)
            var onlineHdr = AFUiTheme.CreateText(_lobbyDynamicContent, "OnlineHeader", LocalizationManager.Get("ui.online_players_title"), 15f, true, AFUiTheme.TextGold);
            onlineHdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;

            Guid myId = session?.Profile != null ? session.Profile.Id : Guid.Empty;
            if (_onlinePlayers == null || _onlinePlayers.Count == 0)
            {
                var emptyPl = AFUiTheme.CreateText(_lobbyDynamicContent, "NoOnline", LocalizationManager.Get("ui.online_players_empty"), 13.5f, false, AFUiTheme.TextSecondary);
                emptyPl.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;
            }
            else
            {
                for (int i = 0; i < _onlinePlayers.Count; i++)
                {
                    var p = _onlinePlayers[i];
                    if (p == null) continue;
                    bool isMe = p.PlayerId == myId;
                    var pRow = AFUiTheme.CreatePanel(_lobbyDynamicContent, $"OnlinePlayer_{i}", AFUiTheme.SubCardBackground, true, isMe ? AFUiTheme.BorderGold : AFUiTheme.BorderSubtle);
                    pRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
                    var pHlg = pRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                    pHlg.padding = new RectOffset(10, 10, 4, 4);
                    pHlg.spacing = 8f;
                    pHlg.childControlWidth = true;
                    pHlg.childControlHeight = true;
                    pHlg.childForceExpandWidth = false;

                    string statusTag = LocalizationManager.Get(p.IsOnline ? "ui.online_badge" : "ui.recent_badge");
                    string youTag = isMe ? (" " + LocalizationManager.Get("ui.you_tag")) : string.Empty;
                    string lobbyTag = !string.IsNullOrWhiteSpace(p.ActiveLobbyName) ? $"  •  [{p.ActiveLobbyName}]" : string.Empty;
                    var pInfo = AFUiTheme.CreateText(pRow, "PlayerInfo", $"{p.DisplayName}{youTag} (@{p.Username})  •  {statusTag}{lobbyTag}", 13.5f, isMe, p.IsOnline ? AFUiTheme.TextSuccess : AFUiTheme.TextSecondary);
                    pInfo.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                    if (!isMe)
                    {
                        var capturedId = p.PlayerId;
                        AFUiTheme.CreateButton(pRow, "QuickTradeBtn", LocalizationManager.Get("ui.quick_trade_btn"), AFUiTheme.ButtonActive, () => _ = QuickStartTradeWithPlayerAsync(capturedId), width: 105f, height: 30f, fontSize: 12.5f);
                        AFUiTheme.CreateButton(pRow, "QuickVisitBtn", LocalizationManager.Get("ui.quick_visit_btn"), AFUiTheme.ButtonSuccess, () => _ = VisitHomesteadByIdAsync(capturedId), width: 105f, height: 30f, fontSize: 12.5f);
                    }
                }
            }
        }

        private void RefreshTabSettings()
        {
            if (_masterVolSlider != null)
            {
                _masterVolSlider.SetValueWithoutNotify(AudioSettingsManager.MasterVolume);
                if (_masterVolPct != null) _masterVolPct.text = $"{Mathf.RoundToInt(AudioSettingsManager.MasterVolume * 100f)}%";
            }
            if (_sfxVolSlider != null)
            {
                _sfxVolSlider.SetValueWithoutNotify(AudioSettingsManager.SfxVolume);
                if (_sfxVolPct != null) _sfxVolPct.text = $"{Mathf.RoundToInt(AudioSettingsManager.SfxVolume * 100f)}%";
            }
        }

        private void SyncHomesteadSettingsInputs()
        {
            var myH = GameSessionState.Instance?.MyHomestead;
            if (myH == null || _syncingHomesteadToggles) return;
            _syncingHomesteadToggles = true;
            if (_allowVisitToggle != null) _allowVisitToggle.SetIsOnWithoutNotify(myH.AllowVisitorVisit);
            if (_allowStealToggle != null) _allowStealToggle.SetIsOnWithoutNotify(myH.AllowVisitorSteal);
            if (_stealQuotaInput != null && !_stealQuotaInput.isFocused) _stealQuotaInput.text = myH.StealQuotaPerVisitor.ToString();
            if (_stealCooldownInput != null && !_stealCooldownInput.isFocused) _stealCooldownInput.text = myH.StealCooldownSeconds.ToString();
            _syncingHomesteadToggles = false;
        }

        private void PopulateEscrowDropdown()
        {
            if (_escrowRecipeDropdown == null) return;
            int prevIdx = _escrowRecipeDropdown.value;
            _blacksmithRecipeIds.Clear();
            var labels = new List<string>();
            foreach (var kvp in GameCatalog.Recipes)
            {
                if (kvp.Value.Profession == ProfessionType.Blacksmithing)
                {
                    _blacksmithRecipeIds.Add(kvp.Value.Id);
                    labels.Add($"{LocalizationManager.GetRecipeName(kvp.Value.Id)} ({LocalizationManager.Format("ui.level_req", kvp.Value.RequiredLevel)})");
                }
            }
            _escrowRecipeDropdown.ClearOptions();
            _escrowRecipeDropdown.AddOptions(labels);
            if (labels.Count > 0)
            {
                _escrowRecipeDropdown.value = Mathf.Clamp(prevIdx, 0, labels.Count - 1);
                _escrowRecipeDropdown.RefreshShownValue();
            }
        }

        private int GetProfessionLevel(ProfessionType prof)
        {
            var list = GameSessionState.Instance?.Profile?.Professions;
            if (list != null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].Profession == prof) return list[i].Level;
                }
            }
            return 1;
        }

        private int GetProfessionXp(ProfessionType prof)
        {
            var list = GameSessionState.Instance?.Profile?.Professions;
            if (list != null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].Profession == prof) return list[i].Xp;
                }
            }
            return 0;
        }

        private static List<RecipeDefinition> GetRecipesForProfession(ProfessionType prof)
        {
            var list = new List<RecipeDefinition>();
            foreach (var kvp in GameCatalog.Recipes)
            {
                if (kvp.Value.Profession == prof)
                {
                    list.Add(kvp.Value);
                }
            }
            list.Sort((a, b) => a.RequiredLevel.CompareTo(b.RequiredLevel));
            return list;
        }

        private static int GetOwnedItemCount(string itemId)
        {
            var inv = GameSessionState.Instance?.Profile?.Inventory;
            if (inv == null) return 0;
            for (int i = 0; i < inv.Count; i++)
            {
                if (inv[i].ItemId == itemId) return inv[i].Quantity;
            }
            return 0;
        }

        private static bool CheckRecipeMaterials(RecipeDefinition rec, out string summary)
        {
            bool allMet = true;
            var sb = new StringBuilder();
            for (int i = 0; i < rec.Ingredients.Count; i++)
            {
                var ing = rec.Ingredients[i];
                int owned = GetOwnedItemCount(ing.ItemId);
                if (owned < ing.Quantity) allMet = false;
                if (i > 0) sb.Append(", ");
                sb.Append($"{LocalizationManager.GetItemName(ing.ItemId)} {owned}/{ing.Quantity}");
            }
            summary = sb.ToString();
            return allMet;
        }

        private static string BuildRecipeOutputPreview(RecipeDefinition rec)
        {
            if (!GameCatalog.Items.TryGetValue(rec.OutputItemId, out var outItem))
            {
                return rec.OutputItemId;
            }
            if (outItem.Category == ItemCategory.Equipment)
            {
                return $"{LocalizationManager.Get("ui.attack")}+{outItem.BaseAttack} {LocalizationManager.Get("ui.defense")}+{outItem.BaseDefense}";
            }
            if (outItem.Category == ItemCategory.Consumable)
            {
                return $"+{outItem.BuffMaxHpBonus} HP, x{outItem.BuffAttackDamageMultiplier:0.00} ATK";
            }
            return LocalizationManager.GetItemName(outItem.Id);
        }

        private BackendRestClient CreateClient()
        {
            var c = new BackendRestClient(GameSessionState.Instance.BackendBaseUrl);
            c.SetAuthToken(GameSessionState.Instance.JwtToken);
            return c;
        }

        private void EnsureNetworkRefs()
        {
            if (_signalR == null) _signalR = FindFirstObjectByType<SignalRWebSocketClient>();
            if (_coop == null) _coop = FindFirstObjectByType<CoopSessionManager>();
        }

        private async Task RegisterAsync()
        {
            EnsureNetworkRefs();
            var res = await CreateClient().RegisterAsync(_username, _password, _displayName);
            if (res.Success && res.Data != null)
            {
                GameSessionState.Instance.SetAuth(res.Data);
                if (_signalR != null) await _signalR.ConnectAsync(GameSessionState.Instance.BackendBaseUrl, res.Data.Token);
                await LoadMyHomesteadAsync();
                await RefreshLobbyAndOnlinePlayersAsync();
                GameSessionState.Instance.SetStatus(LocalizationManager.Format("status.REGISTERED", res.Data.Player.DisplayName));
            }
            else
            {
                GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Register failed");
            }
        }

        private async Task LoginAsync()
        {
            EnsureNetworkRefs();
            var res = await CreateClient().LoginAsync(_username, _password);
            if (res.Success && res.Data != null)
            {
                GameSessionState.Instance.SetAuth(res.Data);
                if (_signalR != null) await _signalR.ConnectAsync(GameSessionState.Instance.BackendBaseUrl, res.Data.Token);
                await LoadMyHomesteadAsync();
                await RefreshLobbyAndOnlinePlayersAsync();
                GameSessionState.Instance.SetStatus(LocalizationManager.Format("status.LOGGED_IN", res.Data.Player.DisplayName));
            }
            else
            {
                GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Login failed");
            }
        }

        public async Task QuickLoginAsync(string username, string displayName)
        {
            _username = username;
            _password = "Password123!";
            _displayName = displayName;
            if (_usernameInput != null) _usernameInput.SetTextWithoutNotify(_username);
            if (_passwordInput != null) _passwordInput.SetTextWithoutNotify(_password);
            if (_displayNameInput != null) _displayNameInput.SetTextWithoutNotify(_displayName);

            EnsureNetworkRefs();
            var client = CreateClient();
            var res = await client.LoginAsync(_username, _password);
            if (!res.Success)
            {
                res = await client.RegisterAsync(_username, _password, _displayName);
            }

            if (res.Success && res.Data != null)
            {
                GameSessionState.Instance.SetAuth(res.Data);
                if (_signalR != null) await _signalR.ConnectAsync(GameSessionState.Instance.BackendBaseUrl, res.Data.Token);
                await LoadMyHomesteadAsync();
                await RefreshLobbyAndOnlinePlayersAsync();
                string msg = LocalizationManager.Format("status.QUICK_LOGIN_OK", res.Data.Player.DisplayName);
                GameSessionState.Instance.SetStatus(msg);
                GameSessionState.Instance.PushToast(msg);
                AudioSettingsManager.PlayClick();
                if (IsOpen) RefreshActiveTab();
            }
            else
            {
                GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Quick login failed");
            }
        }

        private void SetHostIpValue(string ip)
        {
            _hostIp = string.IsNullOrWhiteSpace(ip) ? ClientRuntimeConfig.DefaultHostAddress : ip.Trim();
            ClientRuntimeConfig.SaveHostAddress(_hostIp);
            if (_hostIpInput != null) _hostIpInput.SetTextWithoutNotify(_hostIp);
            AudioSettingsManager.PlayClick();
        }

        private void OnLogoutClicked()
        {
            EnsureNetworkRefs();
            if (_signalR != null && _signalR.IsConnected)
            {
                _ = _signalR.DisconnectAsync();
            }
            GameSessionState.Instance.ClearAuth();
            GameSessionState.Instance.SetStatus(LocalizationManager.Get("status.SIGNED_OUT"));
        }

        private async Task RefreshProfileAsync()
        {
            var res = await CreateClient().GetMyProfileAsync();
            if (res.Success && res.Data != null)
            {
                GameSessionState.Instance.SetProfile(res.Data);
            }
        }

        private async Task EquipEquipmentAsync(Guid equipmentId, EquippedSlotKind? targetSlot = null)
        {
            if (!GameSessionState.Instance.IsAuthenticated)
            {
                if (GameSessionState.Instance.EquipOffline(equipmentId, targetSlot ?? EquippedSlotKind.PrimaryWeapon))
                {
                    AudioSettingsManager.PlayClick();
                    RefreshActiveTab();
                }
                return;
            }

            var res = await CreateClient().EquipAsync(equipmentId, targetSlot);
            if (res.Success && res.Data != null)
            {
                GameSessionState.Instance.SetProfile(res.Data);
                AudioSettingsManager.PlayClick();
            }
            else
            {
                GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Equip failed");
            }
        }

        private void RefreshMusicToggleVisual()
        {
            bool enabled = AudioSettingsManager.MusicEnabled;
            if (_musicToggleBtnLabel != null)
            {
                bool vi = LocalizationManager.CurrentLanguage == GameLanguage.Vietnamese;
                _musicToggleBtnLabel.text = vi ? (enabled ? "Đang Bật ✓" : "Đang Tắt") : (enabled ? "ON ✓" : "OFF");
            }
            if (_musicToggleBg != null)
            {
                _musicToggleBg.color = enabled ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonMuted;
            }
        }

        private void RefreshGroundIndicatorToggleVisual()
        {
            bool enabled = ClientRuntimeConfig.LoadShowGroundIndicator();
            if (_groundIndicatorBtnLabel != null)
            {
                bool vi = LocalizationManager.CurrentLanguage == GameLanguage.Vietnamese;
                _groundIndicatorBtnLabel.text = vi ? (enabled ? "Đang Bật ✓" : "Đang Tắt") : (enabled ? "ON ✓" : "OFF");
            }
            if (_groundIndicatorBg != null)
            {
                _groundIndicatorBg.color = enabled ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonMuted;
            }
        }

        private void RefreshLiquidGlassToggleVisual()
        {
            bool enabled = ClientRuntimeConfig.LoadLiquidGlassBlur();
            if (_liquidGlassBtnLabel != null)
            {
                bool vi = LocalizationManager.CurrentLanguage == GameLanguage.Vietnamese;
                _liquidGlassBtnLabel.text = vi ? (enabled ? "Đang Bật ✓" : "Đang Tắt") : (enabled ? "ON ✓" : "OFF");
            }
            if (_liquidGlassToggleBg != null)
            {
                _liquidGlassToggleBg.color = enabled ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonMuted;
            }
        }

        private async Task ToggleWeatherFromDevAsync()
        {
            if (HomesteadWeatherController.Instance != null)
            {
                await HomesteadWeatherController.Instance.ToggleWeatherAsync();
            }
            else
            {
                var session = GameSessionState.Instance;
                var current = session.MyHomestead != null ? session.MyHomestead.Weather : HomesteadWeather.Sunny;
                var next = current == HomesteadWeather.Sunny ? HomesteadWeather.Rainy : HomesteadWeather.Sunny;
                if (session.IsAuthenticated)
                {
                    var res = await CreateClient().SetWeatherAsync(next);
                    if (res.Success && res.Data != null) session.SetMyHomestead(res.Data);
                }
                else
                {
                    session.SetWeatherOffline(next);
                }
                string weatherName = LocalizationManager.Get(next == HomesteadWeather.Rainy ? "weather.Rainy" : "weather.Sunny");
                string msg = LocalizationManager.Format("status.WEATHER_CHANGED", weatherName);
                session.SetStatus(msg);
                session.PushToast(msg);
            }
            RefreshActiveTab();
        }

        private async Task GrantDevKitAsync(DevTestKitType kit)
        {
            bool applied = false;
            bool isLifeKit = kit == DevTestKitType.FarmStarterRich
                || kit == DevTestKitType.FarmRipenAllCrops
                || kit == DevTestKitType.FarmUnlockMilestones
                || kit == DevTestKitType.FarmForceMutations
                || kit == DevTestKitType.FarmGrantMysteryPouch
                || kit == DevTestKitType.FishingStarterKit
                || kit == DevTestKitType.FishingUnlockAllMax
                || kit == DevTestKitType.MiningBlacksmithStarterKit
                || kit == DevTestKitType.MiningBlacksmithUnlockAllMax;

            if (GameSessionState.Instance.IsAuthenticated)
            {
                var client = CreateClient();
                var res = await client.GrantDevTestKitAsync(kit);
                if (res.Success && res.Data != null)
                {
                    GameSessionState.Instance.SetProfile(res.Data);
                    if (kit == DevTestKitType.FarmStarterRich
                        || kit == DevTestKitType.FarmRipenAllCrops
                        || kit == DevTestKitType.FarmUnlockMilestones
                        || kit == DevTestKitType.FarmForceMutations
                        || kit == DevTestKitType.FarmGrantMysteryPouch)
                    {
                        var hsRes = await client.GetMyHomesteadAsync();
                        if (hsRes.Success && hsRes.Data != null)
                        {
                            GameSessionState.Instance.SetMyHomestead(hsRes.Data);
                        }
                    }
                    applied = true;
                }
                else
                {
                    GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Admin kit failed");
                }
            }
            else
            {
                GameSessionState.Instance.ApplyOfflineDevTestKit(kit);
                applied = true;
            }

            if (!applied) return;

            if (!isLifeKit) RefillLocalPlayerCombat();
            string statusKey = kit switch
            {
                DevTestKitType.AllWeapons => "status.DEV_KIT_WEAPONS",
                DevTestKitType.EndgameMasterwork => "status.DEV_KIT_MASTERWORK",
                DevTestKitType.ResetLevelOne => "status.DEV_KIT_SL1",
                DevTestKitType.FarmStarterRich => "status.DEV_KIT_FARM_RICH",
                DevTestKitType.FarmRipenAllCrops => "status.DEV_KIT_FARM_RIPEN",
                DevTestKitType.FarmUnlockMilestones => "status.DEV_KIT_FARM_MILESTONES",
                DevTestKitType.FarmForceMutations => "status.DEV_KIT_FARM_MUTATIONS",
                DevTestKitType.FarmGrantMysteryPouch => "status.DEV_KIT_FARM_POUCH",
                DevTestKitType.FishingStarterKit => "status.DEV_KIT_FISH_STARTER",
                DevTestKitType.FishingUnlockAllMax => "status.DEV_KIT_FISH_MAX",
                DevTestKitType.MiningBlacksmithStarterKit => "status.DEV_KIT_M8_STARTER",
                DevTestKitType.MiningBlacksmithUnlockAllMax => "status.DEV_KIT_M8_MAX",
                DevTestKitType.CookingAlchemyStarterKit => "status.DEV_KIT_M9_STARTER",
                DevTestKitType.CookingAlchemyUnlockAllMax => "status.DEV_KIT_M9_MAX",
                _ => "status.DEV_KIT_WEAPONS"
            };
            string msg = LocalizationManager.Get(statusKey);
            GameSessionState.Instance.SetStatus(msg);
            GameSessionState.Instance.PushToast(msg);
            AudioSettingsManager.PlayCraftSuccess();
            RefreshActiveTab();
        }

        private void RefillLocalVitals()
        {
            RefillLocalPlayerCombat();
            string msg = LocalizationManager.Get("status.DEV_VITALS_REFILLED");
            GameSessionState.Instance.SetStatus(msg);
            GameSessionState.Instance.PushToast(msg);
            AudioSettingsManager.PlayFlaskDrink();
        }

        private void ToggleArenaBossEncounter()
        {
            var boss = FindFirstObjectByType<BossTelegraphAI>();
            if (boss != null)
            {
                bool nextNightmare = boss.Model != null && !boss.Model.IsNightmareMode;
                boss.ResetEncounter(nextNightmare);
                RefillLocalPlayerCombat();
            }
            else
            {
                GameSessionState.Instance.SetStatus(LocalizationManager.Get("ui.scene_boss"));
                AudioSettingsManager.PlayClick();
            }
        }

        private static void RefillLocalPlayerCombat()
        {
            var players = FindObjectsByType<PlayerCombatController>(FindObjectsSortMode.None);
            for (int i = 0; i < players.Length; i++)
            {
                if (players[i] != null && players[i].IsLocalControlActive)
                {
                    players[i].CombatModel.ReviveFull();
                    players[i].RefreshStatsFromSession(resetVitals: true);
                    break;
                }
            }
        }

        private async Task CookRecipeAsync(string recipeId)
        {
            var session = GameSessionState.Instance;
            if (!session.IsAuthenticated)
            {
                if (!GameCatalog.Recipes.TryGetValue(recipeId, out var recipe) || recipe.Profession != ProfessionType.CookingAlchemy) return;
                if (session.GetProfessionLevel(ProfessionType.CookingAlchemy) < recipe.RequiredLevel)
                {
                    session.SetStatus(LocalizationManager.GetErrorMessage("RECIPE_LEVEL_LOCKED"));
                    return;
                }
                for (int i = 0; i < recipe.Ingredients.Count; i++)
                {
                    var ing = recipe.Ingredients[i];
                    int avail = session.GetInventoryQuantity(ing.ItemId);
                    if (GameCatalog.Items.TryGetValue(ing.ItemId, out var d) && d.Category == ItemCategory.Crop && d.CropQuality == CropQuality.Normal)
                    {
                        avail += session.GetInventoryQuantity(ing.ItemId + "_silver") + session.GetInventoryQuantity(ing.ItemId + "_gold");
                    }
                    if (avail < ing.Quantity)
                    {
                        session.SetStatus(LocalizationManager.GetErrorMessage("INSUFFICIENT_MATERIALS"));
                        return;
                    }
                }
                for (int i = 0; i < recipe.Ingredients.Count; i++)
                {
                    session.TryConsumeItemOrQualityOffline(recipe.Ingredients[i].ItemId, recipe.Ingredients[i].Quantity);
                }
                if (GameCatalog.Items.TryGetValue(recipe.OutputItemId, out var outItem))
                {
                    if (outItem.Category == ItemCategory.Consumable)
                    {
                        session.Profile.ActiveBuff = new ActiveBuffDto
                        {
                            SourceItemId = outItem.Id,
                            MaxHpBonus = outItem.BuffMaxHpBonus,
                            MaxStaminaBonus = outItem.BuffMaxStaminaBonus,
                            AttackDamageMultiplier = outItem.BuffAttackDamageMultiplier,
                            StaminaRegenMultiplier = outItem.BuffStaminaRegenMultiplier,
                            ParryWindowBonusSeconds = outItem.BuffParryWindowBonusSeconds,
                            ChargedDamageMultiplier = outItem.BuffChargedDamageMultiplier,
                            ExpiresAtUtc = DateTime.UtcNow.AddSeconds(outItem.BuffDurationSeconds)
                        };
                    }
                    else
                    {
                        session.AddLocalInventory(outItem.Id, recipe.OutputQuantity);
                    }
                }
                session.AddOfflineProfessionXp(ProfessionType.CookingAlchemy, recipe.XpReward);
                session.SetMyHomestead(session.EnsureOfflineStarterHomestead());
                session.ReevaluateOfflineMilestones(triggerEndingEvent: true);
                AudioSettingsManager.PlayCraftSuccess();
                string okMsg = LocalizationManager.Format("status.COOKED", LocalizationManager.GetRecipeName(recipeId));
                session.SetStatus(okMsg);
                session.PushToast(okMsg);
                RefreshActiveTab();
                return;
            }

            var res = await CreateClient().CookAsync(recipeId);
            if (res.Success && res.Data != null)
            {
                GameSessionState.Instance.UpdateBuffAndInventory(res.Data);
                AudioSettingsManager.PlayCraftSuccess();
                string msg = LocalizationManager.Format("status.COOKED", LocalizationManager.GetRecipeName(recipeId));
                GameSessionState.Instance.SetStatus(msg);
                GameSessionState.Instance.PushToast(msg);
            }
            else
            {
                GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Cook failed");
            }
        }

        private async Task ForgeRecipeAsync(string recipeId)
        {
            var res = await CreateClient().ForgeAsync(recipeId);
            if (res.Success && res.Data != null)
            {
                GameSessionState.Instance.SetProfile(res.Data.Profile);
                AudioSettingsManager.PlayCraftSuccess();
                var eq = res.Data.CraftedEquipment;
                string itemName = LocalizationManager.GetItemName(eq.ItemId);
                string qualityName = LocalizationManager.GetQualityName(eq.QualityTier);
                string msg = LocalizationManager.Format("status.FORGED", itemName, qualityName) +
                             $" ({LocalizationManager.Format("ui.crafter_by", eq.CrafterName)})";
                GameSessionState.Instance.SetStatus(msg);
                GameSessionState.Instance.PushToast(msg);
            }
            else
            {
                GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Forge failed");
            }
        }

        private async Task CreateTradeAsync()
        {
            if (!Guid.TryParse(_tradeTargetId?.Trim(), out var targetId)) return;
            var res = await CreateClient().CreateTradeAsync(targetId);
            if (res.Success && res.Data != null)
            {
                GameSessionState.Instance.ActiveTrade = res.Data;
                RefreshTabTrade();
            }
            else
            {
                GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Trade create failed");
            }
        }

        private async Task UpdateTradeOfferAsync()
        {
            var trade = GameSessionState.Instance.ActiveTrade;
            if (trade == null) return;
            long.TryParse(_tradeGold, out long gold);
            int.TryParse(_tradeItemQty, out int qty);
            var req = new TradeOfferRequest { GoldAmount = gold };
            if (!string.IsNullOrWhiteSpace(_tradeItemId) && qty > 0)
            {
                req.Items.Add(new TradeOfferItemDto { ItemId = _tradeItemId.Trim(), Quantity = qty });
            }
            foreach (var eqId in _selectedTradeEquipmentIds)
            {
                req.EquipmentInstanceIds.Add(eqId);
            }
            var res = await CreateClient().UpdateTradeOfferAsync(trade.Id, req);
            if (res.Success && res.Data != null)
            {
                GameSessionState.Instance.ActiveTrade = res.Data;
                RefreshTabTrade();
            }
            else
            {
                GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Offer update failed");
            }
        }

        private async Task LockTradeAsync(bool locked)
        {
            var trade = GameSessionState.Instance.ActiveTrade;
            if (trade == null) return;
            var res = await CreateClient().LockTradeAsync(trade.Id, locked);
            if (res.Success && res.Data != null)
            {
                GameSessionState.Instance.ActiveTrade = res.Data;
                RefreshTabTrade();
            }
            else
            {
                GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Trade lock failed");
            }
        }

        private async Task ConfirmTradeAsync()
        {
            var trade = GameSessionState.Instance.ActiveTrade;
            if (trade == null) return;
            var res = await CreateClient().ConfirmTradeAsync(trade.Id);
            if (res.Success && res.Data != null)
            {
                GameSessionState.Instance.ActiveTrade = res.Data;
                await RefreshProfileAsync();
                RefreshTabTrade();
            }
            else
            {
                GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Trade confirm failed");
            }
        }

        private async Task CancelTradeAsync()
        {
            var trade = GameSessionState.Instance.ActiveTrade;
            if (trade == null) return;
            var res = await CreateClient().CancelTradeAsync(trade.Id);
            if (res.Success && res.Data != null)
            {
                GameSessionState.Instance.ActiveTrade = res.Data;
                RefreshTabTrade();
            }
        }

        private async Task CreateEscrowAsync()
        {
            string recipeId = (_escrowRecipeDropdown != null && _escrowRecipeDropdown.value >= 0 && _escrowRecipeDropdown.value < _blacksmithRecipeIds.Count)
                ? _blacksmithRecipeIds[_escrowRecipeDropdown.value]
                : "recipe_iron_blade";
            long.TryParse(_escrowFee, out long fee);
            var res = await CreateClient().CreateEscrowAsync(recipeId, fee);
            if (res.Success)
            {
                await RefreshEscrowAsync();
            }
            else
            {
                GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Escrow create failed");
            }
        }

        public async Task RefreshEscrowAsync()
        {
            var res = await CreateClient().ListEscrowAsync();
            if (res.Success && res.Data != null)
            {
                GameSessionState.Instance.EscrowContracts.Clear();
                GameSessionState.Instance.EscrowContracts.AddRange(res.Data);
                if (IsOpen && ActiveTab == RpgTab.Escrow) RefreshTabEscrow();
            }
        }

        private async Task AcceptEscrowAsync(Guid id)
        {
            var res = await CreateClient().AcceptEscrowAsync(id);
            if (res.Success) await RefreshEscrowAsync();
            else GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Accept failed");
        }

        private async Task CompleteEscrowAsync(Guid id)
        {
            var res = await CreateClient().CompleteEscrowAsync(id);
            if (res.Success)
            {
                await RefreshEscrowAsync();
                await RefreshProfileAsync();
            }
            else
            {
                GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Complete failed");
            }
        }

        private async Task CancelEscrowAsync(Guid id)
        {
            var res = await CreateClient().CancelEscrowAsync(id);
            if (res.Success) await RefreshEscrowAsync();
            else GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Cancel failed");
        }

        private async Task StartLocalHostAsync()
        {
            EnsureNetworkRefs();
            if (_coop == null) return;
            string effectiveIp = string.IsNullOrWhiteSpace(_hostIp) ? ClientRuntimeConfig.DefaultHostAddress : _hostIp.Trim();
            bool ok = await _coop.StartHostCoopAsync(hostAddressOverride: effectiveIp, portOverride: 7777);
            GameSessionState.Instance.SetStatus(ok
                ? LocalizationManager.Format("status.NETWORK_HOSTING", 7777)
                : "NGO Host failed");
        }

        private async Task CreateLobbyAndHostAsync()
        {
            EnsureNetworkRefs();
            string effectiveIp = string.IsNullOrWhiteSpace(_hostIp) ? ClientRuntimeConfig.DefaultHostAddress : _hostIp.Trim();
            ClientRuntimeConfig.SaveHostAddress(effectiveIp);

            string joinCode = string.Empty;
            if (_coop != null)
            {
                await _coop.StartHostCoopAsync(hostAddressOverride: effectiveIp, portOverride: 7777);
                joinCode = _coop.ActiveJoinCode;
            }

            var res = await CreateClient().CreateLobbyAsync(new CreateLobbyRequest
            {
                Name = _lobbyName,
                RelayJoinCode = joinCode,
                HostAddress = effectiveIp,
                Port = 7777,
                MaxPlayers = 4
            });
            if (res.Success && res.Data != null)
            {
                GameSessionState.Instance.ActiveLobby = res.Data;
                if (_signalR != null && _signalR.IsConnected) await _signalR.JoinLobbyGroupAsync(res.Data.Id.ToString());
                await RefreshLobbyAndOnlinePlayersAsync();
            }
            else
            {
                GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Create lobby failed");
            }
        }

        private async Task RefreshLobbyAndOnlinePlayersAsync()
        {
            await ListLobbiesAsync();
            await ListOnlinePlayersAsync();
        }

        private async Task ListOnlinePlayersAsync()
        {
            if (!GameSessionState.Instance.IsAuthenticated) return;
            var res = await CreateClient().GetOnlinePlayersAsync();
            if (res.Success && res.Data != null)
            {
                _onlinePlayers = res.Data;
                if (IsOpen && ActiveTab == RpgTab.LobbyHomestead) RefreshTabLobbyHomestead();
            }
        }

        private async Task QuickStartTradeWithPlayerAsync(Guid targetPlayerId)
        {
            _tradeTargetId = targetPlayerId.ToString();
            if (_tradeTargetInput != null) _tradeTargetInput.SetTextWithoutNotify(_tradeTargetId);
            await CreateTradeAsync();
            OpenTab(RpgTab.Trade);
        }

        private async Task VisitHomesteadByIdAsync(Guid ownerId)
        {
            _visitOwnerId = ownerId.ToString();
            if (_visitOwnerIdInput != null) _visitOwnerIdInput.SetTextWithoutNotify(_visitOwnerId);
            await VisitHomesteadAsync();
        }

        private async Task ListLobbiesAsync()
        {
            var res = await CreateClient().ListLobbiesAsync();
            if (res.Success && res.Data != null)
            {
                _lobbies = res.Data;
                if (IsOpen && ActiveTab == RpgTab.LobbyHomestead) RefreshTabLobbyHomestead();
            }
        }

        private async Task LeaveActiveLobbyAsync()
        {
            var active = GameSessionState.Instance.ActiveLobby;
            if (active == null) return;
            var res = await CreateClient().LeaveLobbyAsync(active.Id);
            if (res.Success)
            {
                if (_signalR != null && _signalR.IsConnected) await _signalR.LeaveLobbyGroupAsync(active.Id.ToString());
                GameSessionState.Instance.ActiveLobby = null;
                await ListLobbiesAsync();
            }
        }

        private async Task JoinLobbyAndClientAsync(LobbyDto lobby)
        {
            EnsureNetworkRefs();
            var res = await CreateClient().JoinLobbyAsync(lobby.Id);
            if (res.Success && res.Data != null)
            {
                GameSessionState.Instance.ActiveLobby = res.Data;
                if (_signalR != null && _signalR.IsConnected) await _signalR.JoinLobbyGroupAsync(res.Data.Id.ToString());
                if (_coop != null) await _coop.StartClientCoopAsync(res.Data.HostAddress, (ushort)res.Data.Port, res.Data.RelayJoinCode);
                GameSessionState.Instance.SetStatus(LocalizationManager.Format("status.NETWORK_CONNECTED", res.Data.HostAddress, res.Data.Port));
            }
            else
            {
                GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Join lobby failed");
            }
        }

        private void ShutdownNgo()
        {
            EnsureNetworkRefs();
            _coop?.ShutdownCoop();
            if (GameSessionState.Instance != null && GameSessionState.Instance.ActiveLobby != null)
            {
                _ = LeaveActiveLobbyAsync();
            }
            GameSessionState.Instance.SetStatus(LocalizationManager.Get("status.NETWORK_STOPPED"));
        }

        private void ToggleBossArenaScene()
        {
            string target = SceneManager.GetActiveScene().name == AFSceneNames.BossArenaScene
                ? AFSceneNames.HomesteadScene
                : AFSceneNames.BossArenaScene;

            var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsListening)
            {
                if (nm.IsServer) nm.SceneManager.LoadScene(target, LoadSceneMode.Single);
                else GameSessionState.Instance.SetStatus("Only the Co-op Host can trigger networked scene transitions.");
            }
            else
            {
                SceneManager.LoadScene(target);
            }
            SetOpen(false);
        }

        private async Task LoadMyHomesteadAsync()
        {
            var res = await CreateClient().GetMyHomesteadAsync();
            if (res.Success && res.Data != null)
            {
                GameSessionState.Instance.SetMyHomestead(res.Data);
            }
        }

        private async Task SaveHomesteadSettingsAsync()
        {
            int.TryParse(_stealQuotaInput?.text, out int quota);
            int.TryParse(_stealCooldownInput?.text, out int cooldown);
            var req = new HomesteadSettingsRequest
            {
                AllowVisitorVisit = _allowVisitToggle != null ? _allowVisitToggle.isOn : true,
                AllowVisitorSteal = _allowStealToggle != null && _allowStealToggle.isOn,
                StealQuotaPerVisitor = Mathf.Max(0, quota),
                StealCooldownSeconds = Mathf.Max(0, cooldown)
            };

            var res = await CreateClient().UpdateHomesteadSettingsAsync(req);
            if (res.Success && res.Data != null)
            {
                GameSessionState.Instance.SetMyHomestead(res.Data);
                AudioSettingsManager.PlayClick();
            }
            else
            {
                GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Save settings failed");
            }
        }

        private async Task VisitHomesteadAsync()
        {
            if (!Guid.TryParse(_visitOwnerId?.Trim(), out var ownerId)) return;
            var res = await CreateClient().GetHomesteadAsync(ownerId);
            if (res.Success && res.Data != null)
            {
                GameSessionState.Instance.SetVisitedHomestead(res.Data);
                string msg = LocalizationManager.Format("status.VISITING_HOMESTEAD", res.Data.OwnerDisplayName);
                GameSessionState.Instance.SetStatus(msg);
                GameSessionState.Instance.PushToast(msg);
            }
            else
            {
                GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Visit failed");
            }
        }

        private void ReturnHome()
        {
            GameSessionState.Instance.SetVisitedHomestead(null);
            string msg = LocalizationManager.Get("status.RETURNED_HOME");
            GameSessionState.Instance.SetStatus(msg);
            GameSessionState.Instance.PushToast(msg);
        }
    }
}

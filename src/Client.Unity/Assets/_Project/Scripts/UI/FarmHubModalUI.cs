using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using AF.Client.Core;
using AF.Client.Homestead;
using AF.Client.Network;
using AF.Client.Visuals;
using AF.Shared.Catalog;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Math;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AF.Client.UI
{
    public enum FarmHubTab
    {
        ShippingBin = 0,
        Shop = 1,
        Orders = 2,
        MilestonesAndSkins = 3
    }

    public class FarmHubModalUI : MonoBehaviour
    {
        public static FarmHubModalUI Instance { get; private set; }

        public bool IsOpen { get; private set; }
        public FarmHubTab ActiveTab { get; private set; } = FarmHubTab.ShippingBin;

        private GameObject _modalRoot;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _goldHeaderText;
        private TextMeshProUGUI _closeBtnLabel;
        private RectTransform _contentRoot;

        private readonly Dictionary<FarmHubTab, Image> _tabBgs = new Dictionary<FarmHubTab, Image>();
        private readonly Dictionary<FarmHubTab, TextMeshProUGUI> _tabLabels = new Dictionary<FarmHubTab, TextMeshProUGUI>();

        private GameObject _endingOverlayRoot;
        private TextMeshProUGUI _endingTitleText;
        private TextMeshProUGUI _endingSubtitleText;
        private TextMeshProUGUI _endingStatsText;
        private TextMeshProUGUI _endingContinueLabel;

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
                GameSessionState.Instance.ProfileUpdated += OnDataChanged;
                GameSessionState.Instance.HomesteadUpdated += OnDataChanged;
                GameSessionState.Instance.FarmEndingTriggered += ShowEndingCelebration;
            }
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
            if (GameSessionState.Instance != null)
            {
                GameSessionState.Instance.ProfileUpdated -= OnDataChanged;
                GameSessionState.Instance.HomesteadUpdated -= OnDataChanged;
                GameSessionState.Instance.FarmEndingTriggered -= ShowEndingCelebration;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (RpgMenuController.IsAnyInputFocused()) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.gKey.wasPressedThisFrame)
            {
                if (RpgMenuController.Instance != null && RpgMenuController.Instance.IsOpen) return;
                if (FishingMinigameUI.Instance != null && FishingMinigameUI.Instance.IsOpen) return;
                Toggle();
            }
            else if (IsOpen && kb.escapeKey.wasPressedThisFrame)
            {
                Close();
            }
        }

        public void EnsureBuilt()
        {
            var existing = transform.Find("FarmHubModal")?.gameObject;
            var existingEnding = transform.Find("FarmEndingOverlay")?.gameObject;
            if (existing != null && existingEnding != null)
            {
                _modalRoot = existing;
                _endingOverlayRoot = existingEnding;
                BindExistingWidgets();
                if (_contentRoot != null && _endingTitleText != null)
                {
                    return;
                }
                Destroy(_modalRoot);
                Destroy(_endingOverlayRoot);
            }
            else
            {
                if (existing != null) Destroy(existing);
                if (existingEnding != null) Destroy(existingEnding);
            }

            BuildModalLayout();
            BuildEndingOverlay();
        }

        private void BindExistingWidgets()
        {
            _tabBgs.Clear();
            _tabLabels.Clear();
            _titleText = _modalRoot.transform.Find("Window/HeaderRow/Title")?.GetComponent<TextMeshProUGUI>();
            _goldHeaderText = _modalRoot.transform.Find("Window/HeaderRow/GoldLabel")?.GetComponent<TextMeshProUGUI>();
            _closeBtnLabel = _modalRoot.transform.Find("Window/HeaderRow/CloseBtn/Label")?.GetComponent<TextMeshProUGUI>();
            var closeBtn = _modalRoot.transform.Find("Window/HeaderRow/CloseBtn")?.GetComponent<Button>();
            if (closeBtn != null)
            {
                closeBtn.onClick.RemoveAllListeners();
                closeBtn.onClick.AddListener(Close);
            }

            var tabRow = _modalRoot.transform.Find("Window/TabRow");
            if (tabRow != null)
            {
                foreach (FarmHubTab tab in Enum.GetValues(typeof(FarmHubTab)))
                {
                    var tBtn = tabRow.Find($"Tab_{tab}")?.GetComponent<Button>();
                    var tBg = tabRow.Find($"Tab_{tab}")?.GetComponent<Image>();
                    var tLbl = tabRow.Find($"Tab_{tab}/Label")?.GetComponent<TextMeshProUGUI>();
                    if (tBtn != null && tBg != null && tLbl != null)
                    {
                        var captured = tab;
                        tBtn.onClick.RemoveAllListeners();
                        tBtn.onClick.AddListener(() => SelectTab(captured));
                        _tabBgs[captured] = tBg;
                        _tabLabels[captured] = tLbl;
                    }
                }
            }

            _contentRoot = _modalRoot.transform.Find("Window/ScrollView/Viewport/Content")?.GetComponent<RectTransform>();
            _endingTitleText = _endingOverlayRoot.transform.Find("Card/Title")?.GetComponent<TextMeshProUGUI>();
            _endingSubtitleText = _endingOverlayRoot.transform.Find("Card/Subtitle")?.GetComponent<TextMeshProUGUI>();
            _endingStatsText = _endingOverlayRoot.transform.Find("Card/Stats")?.GetComponent<TextMeshProUGUI>();
            _endingContinueLabel = _endingOverlayRoot.transform.Find("Card/ContinueBtn/Label")?.GetComponent<TextMeshProUGUI>();
            var contBtn = _endingOverlayRoot.transform.Find("Card/ContinueBtn")?.GetComponent<Button>();
            if (contBtn != null)
            {
                contBtn.onClick.RemoveAllListeners();
                contBtn.onClick.AddListener(HideEndingCelebration);
            }
        }

        private void BuildModalLayout()
        {
            var backdrop = AFUiTheme.CreatePanel(transform, "FarmHubModal", new Color(0f, 0f, 0f, 0.72f), false);
            AFUiTheme.Stretch(backdrop);
            _modalRoot = backdrop.gameObject;

            var win = AFUiTheme.CreatePanel(backdrop, "Window", AFUiTheme.PanelBackground, true, AFUiTheme.BorderGold);
            win.anchorMin = new Vector2(0.5f, 0.5f);
            win.anchorMax = new Vector2(0.5f, 0.5f);
            win.pivot = new Vector2(0.5f, 0.5f);
            win.sizeDelta = new Vector2(1040f, 680f);

            var vlg = win.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(16, 16, 14, 14);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;

            var headerRow = AFUiTheme.CreateRect(win, "HeaderRow");
            headerRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
            var hHlg = headerRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hHlg.spacing = 10f;
            hHlg.childControlWidth = true;
            hHlg.childControlHeight = true;
            hHlg.childForceExpandWidth = false;

            _titleText = AFUiTheme.CreateText(headerRow, "Title", "FARM HUB", 20f, true, AFUiTheme.TextGold);
            _titleText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            _goldHeaderText = AFUiTheme.CreateText(headerRow, "GoldLabel", "0 Gold", 16f, true, AFUiTheme.TextWarning, TextAlignmentOptions.MidlineRight);
            _goldHeaderText.gameObject.AddComponent<LayoutElement>().minWidth = 180f;

            var (_, closeLbl, _) = AFUiTheme.CreateButton(headerRow, "CloseBtn", "Close", AFUiTheme.ButtonDanger, Close, width: 100f, height: 32f);
            _closeBtnLabel = closeLbl;

            var tabRow = AFUiTheme.CreateRect(win, "TabRow");
            tabRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 38f;
            var tabHlg = tabRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabHlg.spacing = 8f;
            tabHlg.childControlWidth = true;
            tabHlg.childControlHeight = true;
            tabHlg.childForceExpandWidth = true;

            _tabBgs.Clear();
            _tabLabels.Clear();
            foreach (FarmHubTab tab in Enum.GetValues(typeof(FarmHubTab)))
            {
                var captured = tab;
                var (_, lbl, bg) = AFUiTheme.CreateButton(tabRow, $"Tab_{tab}", tab.ToString(), AFUiTheme.ButtonDefault, () => SelectTab(captured), height: 36f);
                _tabBgs[tab] = bg;
                _tabLabels[tab] = lbl;
            }

            var (scroll, content) = AFUiTheme.CreateScrollView(win, "ScrollView");
            scroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            _contentRoot = content;

            _modalRoot.SetActive(false);
        }

        private void BuildEndingOverlay()
        {
            var backdrop = AFUiTheme.CreatePanel(transform, "FarmEndingOverlay", new Color(0.02f, 0.03f, 0.06f, 0.88f), false);
            AFUiTheme.Stretch(backdrop);
            _endingOverlayRoot = backdrop.gameObject;

            var card = AFUiTheme.CreatePanel(backdrop, "Card", new Color(0.11f, 0.13f, 0.20f, 0.98f), true, AFUiTheme.BorderGold);
            card.anchorMin = new Vector2(0.5f, 0.5f);
            card.anchorMax = new Vector2(0.5f, 0.5f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(760f, 380f);

            var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(28, 28, 24, 24);
            vlg.spacing = 16f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;

            _endingTitleText = AFUiTheme.CreateText(card, "Title", string.Empty, 26f, true, AFUiTheme.TextGold, TextAlignmentOptions.Center);
            _endingTitleText.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;

            _endingSubtitleText = AFUiTheme.CreateText(card, "Subtitle", string.Empty, 16f, false, AFUiTheme.TextPrimary, TextAlignmentOptions.Center);
            _endingSubtitleText.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            _endingStatsText = AFUiTheme.CreateText(card, "Stats", string.Empty, 15f, true, AFUiTheme.TextSuccess, TextAlignmentOptions.Center);
            _endingStatsText.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;

            var (_, contLbl, _) = AFUiTheme.CreateButton(card, "ContinueBtn", "Continue", AFUiTheme.ButtonSuccess, HideEndingCelebration, height: 46f, fontSize: 17f);
            _endingContinueLabel = contLbl;

            _endingOverlayRoot.SetActive(false);
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else OpenTab(ActiveTab);
        }

        public void OpenTab(FarmHubTab tab)
        {
            EnsureBuilt();
            GameSessionState.Instance.EnsureOfflineStarterHomestead();
            ActiveTab = tab;
            IsOpen = true;
            _modalRoot.SetActive(true);
            RefreshContent();
            if (FarmSeedQuickbarUI.Instance != null) FarmSeedQuickbarUI.Instance.RefreshVisibilityAndSlots();
        }

        public void Close()
        {
            IsOpen = false;
            if (_modalRoot != null) _modalRoot.SetActive(false);
            if (FarmSeedQuickbarUI.Instance != null) FarmSeedQuickbarUI.Instance.RefreshVisibilityAndSlots();
        }

        public void SelectTab(FarmHubTab tab)
        {
            AudioSettingsManager.PlayClick();
            ActiveTab = tab;
            RefreshContent();
        }

        public void ShowEndingCelebration()
        {
            EnsureBuilt();
            if (_endingOverlayRoot == null) return;
            var session = GameSessionState.Instance;
            var hs = session.MyHomestead;
            var prog = hs?.FarmProgress;

            _endingTitleText.text = LocalizationManager.Get("ui.ending_title");
            _endingSubtitleText.text = LocalizationManager.Get("ui.ending_subtitle");
            _endingStatsText.text = LocalizationManager.Format(
                "ui.ending_stats",
                hs != null ? hs.FarmDay : 1,
                prog != null ? prog.TotalFarmGoldEarned : 0,
                prog != null ? prog.CompletedOrdersCount : 0,
                prog != null ? prog.GoldenCropsHarvested : 0);
            _endingContinueLabel.text = LocalizationManager.Get("ui.ending_continue");
            _endingOverlayRoot.SetActive(true);
            AudioSettingsManager.PlayEndingFanfare();
        }

        public void HideEndingCelebration()
        {
            AudioSettingsManager.PlayClick();
            if (_endingOverlayRoot != null) _endingOverlayRoot.SetActive(false);
            RefreshContent();
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            if (IsOpen) RefreshContent();
        }

        private void OnDataChanged()
        {
            if (IsOpen) RefreshContent();
        }

        public void RefreshContent()
        {
            if (_modalRoot == null || _contentRoot == null) return;
            var session = GameSessionState.Instance;
            var homestead = session.MyHomestead ?? session.EnsureOfflineStarterHomestead();

            _titleText.text = LocalizationManager.Get("ui.farm_hub_title");
            _goldHeaderText.text = $"{LocalizationManager.Get("ui.gold")}: {session.Profile?.Gold ?? 0}";
            _closeBtnLabel.text = LocalizationManager.Get("ui.close");

            SetTabLabel(FarmHubTab.ShippingBin, "ui.farm_tab_bin");
            SetTabLabel(FarmHubTab.Shop, "ui.farm_tab_shop");
            SetTabLabel(FarmHubTab.Orders, "ui.farm_tab_orders");
            SetTabLabel(FarmHubTab.MilestonesAndSkins, "ui.farm_tab_progress");

            foreach (var kvp in _tabBgs)
            {
                kvp.Value.color = kvp.Key == ActiveTab ? AFUiTheme.ButtonActive : AFUiTheme.ButtonDefault;
            }

            AFUiTheme.ClearChildren(_contentRoot);
            switch (ActiveTab)
            {
                case FarmHubTab.ShippingBin: BuildShippingBinTab(session, homestead); break;
                case FarmHubTab.Shop: BuildShopTab(session); break;
                case FarmHubTab.Orders: BuildOrdersTab(session, homestead); break;
                case FarmHubTab.MilestonesAndSkins: BuildMilestonesAndSkinsTab(session, homestead); break;
            }
        }

        private void SetTabLabel(FarmHubTab tab, string key)
        {
            if (_tabLabels.TryGetValue(tab, out var lbl) && lbl != null)
            {
                lbl.text = LocalizationManager.Get(key);
            }
        }

        private void BuildShippingBinTab(GameSessionState session, HomesteadDto hs)
        {
            long pendingTotal = 0;
            int pendingStacks = hs.PendingShipment != null ? hs.PendingShipment.Count : 0;
            if (hs.PendingShipment != null)
            {
                for (int i = 0; i < hs.PendingShipment.Count; i++) pendingTotal += hs.PendingShipment[i].TotalGold;
            }

            var summaryCard = AFUiTheme.CreatePanel(_contentRoot, "PendingSummary", AFUiTheme.SubCardBackground, true, AFUiTheme.BorderGold);
            summaryCard.gameObject.AddComponent<LayoutElement>().preferredHeight = 42f;
            var summaryTxt = AFUiTheme.CreateText(summaryCard, "Txt", LocalizationManager.Format("ui.pending_shipment_header", pendingStacks, pendingTotal), 15f, true, AFUiTheme.TextGold);
            AFUiTheme.Stretch(summaryTxt.rectTransform, 12f, 12f, 4f, 4f);

            int rendered = 0;
            var inv = session.Profile?.Inventory;
            if (inv != null)
            {
                for (int i = 0; i < inv.Count; i++)
                {
                    var stack = inv[i];
                    if (stack == null || stack.Quantity <= 0) continue;
                    if (!GameCatalog.Items.TryGetValue(stack.ItemId, out var def) || def.SellPrice <= 0) continue;
                    if (def.Category == ItemCategory.Seed || def.Category == ItemCategory.Fertilizer) continue;

                    rendered++;
                    var row = AFUiTheme.CreatePanel(_contentRoot, $"Sell_{stack.ItemId}", AFUiTheme.CardBackground, true, AFUiTheme.BorderSubtle);
                    row.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
                    var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                    hlg.padding = new RectOffset(10, 10, 6, 6);
                    hlg.spacing = 8f;
                    hlg.childControlWidth = true;
                    hlg.childControlHeight = true;
                    hlg.childForceExpandWidth = false;

                    var nameLbl = AFUiTheme.CreateText(row, "Name", $"{LocalizationManager.GetItemName(stack.ItemId)} x{stack.Quantity}  ({def.SellPrice}g)", 15f, true, AFUiTheme.TextPrimary);
                    nameLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                    string capturedId = stack.ItemId;
                    int qtyNow = stack.Quantity;
                    AFUiTheme.CreateButton(row, "Sell1", LocalizationManager.Format("ui.sell_now", def.SellPrice), AFUiTheme.ButtonSuccess, () => _ = SellAsync(capturedId, 1, true), width: 170f, height: 34f, fontSize: 13f);
                    if (qtyNow > 1)
                    {
                        AFUiTheme.CreateButton(row, "SellAll", LocalizationManager.Format("ui.sell_now", def.SellPrice * qtyNow), AFUiTheme.ButtonActive, () => _ = SellAsync(capturedId, qtyNow, true), width: 170f, height: 34f, fontSize: 13f);
                    }
                    AFUiTheme.CreateButton(row, "ShipBtn", LocalizationManager.Format("ui.ship_overnight", def.SellPrice), AFUiTheme.ButtonDefault, () => _ = SellAsync(capturedId, 1, false), width: 170f, height: 34f, fontSize: 13f);
                }
            }

            if (rendered == 0)
            {
                var emptyTxt = AFUiTheme.CreateText(_contentRoot, "EmptySell", LocalizationManager.Get("ui.no_sellable_items"), 15f, false, AFUiTheme.TextSecondary);
                emptyTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
            }
        }

        private void BuildShopTab(GameSessionState session)
        {
            var shopIds = new List<string>(FarmMath.AllSeedIds.Length + FarmMath.AllFertilizerIds.Length + 2);
            shopIds.AddRange(FarmMath.AllSeedIds);
            shopIds.AddRange(FarmMath.AllFertilizerIds);
            shopIds.Add("mat_wood");
            shopIds.Add("mat_stone");

            for (int i = 0; i < shopIds.Count; i++)
            {
                string itemId = shopIds[i];
                if (!GameCatalog.Items.TryGetValue(itemId, out var def) || def.BuyPrice <= 0) continue;

                int owned = session.GetInventoryQuantity(itemId);
                var row = AFUiTheme.CreatePanel(_contentRoot, $"Buy_{itemId}", AFUiTheme.CardBackground, true, AFUiTheme.BorderSubtle);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
                var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(10, 10, 6, 6);
                hlg.spacing = 8f;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;

                var lbl = AFUiTheme.CreateText(row, "Name", $"{LocalizationManager.GetItemName(itemId)}  ({LocalizationManager.Get("ui.gold")}: {def.BuyPrice})  •  x{owned}", 15f, true, AFUiTheme.TextPrimary);
                lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                string captured = itemId;
                AFUiTheme.CreateButton(row, "Buy1", LocalizationManager.Format("ui.buy_one", def.BuyPrice), AFUiTheme.ButtonActive, () => _ = BuyAsync(captured, 1), width: 150f, height: 34f, fontSize: 13f);
                AFUiTheme.CreateButton(row, "Buy5", LocalizationManager.Format("ui.buy_five", def.BuyPrice * 5), AFUiTheme.ButtonSuccess, () => _ = BuyAsync(captured, 5), width: 150f, height: 34f, fontSize: 13f);
            }
        }

        private void BuildOrdersTab(GameSessionState session, HomesteadDto hs)
        {
            var orders = hs.FarmProgress?.DailyOrders;
            if (orders == null || orders.Count == 0)
            {
                orders = FarmMath.GenerateDailyOrders(hs.OwnerPlayerId, hs.FarmDay);
            }

            for (int i = 0; i < orders.Count; i++)
            {
                var order = orders[i];
                var card = AFUiTheme.CreatePanel(_contentRoot, $"Order_{order.OrderId}", AFUiTheme.CardBackground, true, order.IsCompleted ? AFUiTheme.TextSuccess : AFUiTheme.BorderGold);
                card.gameObject.AddComponent<LayoutElement>().preferredHeight = 82f;
                var hlg = card.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(12, 12, 8, 8);
                hlg.spacing = 10f;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;

                var sb = new StringBuilder();
                sb.Append(LocalizationManager.Get(order.TitleKey)).Append('\n');
                bool canDeliver = !order.IsCompleted;
                for (int r = 0; r < order.Requirements.Count; r++)
                {
                    var req = order.Requirements[r];
                    int owned = session.GetInventoryQuantity(req.ItemId);
                    if (GameCatalog.Items.TryGetValue(req.ItemId, out var d) && d.Category == ItemCategory.Crop && d.CropQuality == CropQuality.Normal)
                    {
                        owned += session.GetInventoryQuantity(req.ItemId + "_silver") + session.GetInventoryQuantity(req.ItemId + "_gold");
                    }
                    if (owned < req.Quantity) canDeliver = false;
                    if (r > 0) sb.Append("  |  ");
                    sb.Append($"{LocalizationManager.GetItemName(req.ItemId)}: {owned}/{req.Quantity}");
                }

                var lbl = AFUiTheme.CreateText(card, "Desc", sb.ToString(), 14f, true, AFUiTheme.TextPrimary);
                lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                if (order.IsCompleted)
                {
                    var (btn, _, _) = AFUiTheme.CreateButton(card, "DoneBtn", LocalizationManager.Get("ui.order_completed"), AFUiTheme.ButtonMuted, null, width: 220f, height: 38f, fontSize: 13f);
                    btn.interactable = false;
                }
                else
                {
                    string capturedOrderId = order.OrderId;
                    var (btn, _, _) = AFUiTheme.CreateButton(
                        card,
                        "DeliverBtn",
                        LocalizationManager.Format("ui.deliver_order", order.GoldReward, order.XpReward),
                        canDeliver ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonMuted,
                        () => _ = CompleteOrderAsync(capturedOrderId),
                        width: 240f,
                        height: 38f,
                        fontSize: 13f);
                    btn.interactable = canDeliver;
                }
            }
        }

        private void BuildMilestonesAndSkinsTab(GameSessionState session, HomesteadDto hs)
        {
            var prog = hs.FarmProgress ?? new FarmProgressDto();
            var mHeader = AFUiTheme.CreateText(_contentRoot, "MTitle", LocalizationManager.Get("ui.milestones_title"), 16f, true, AFUiTheme.TextGold);
            mHeader.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;

            AddMilestoneRow("M1", LocalizationManager.Get("ui.milestone_1"), prog.MilestoneMasteryDone);
            AddMilestoneRow("M2", LocalizationManager.Format("ui.milestone_2", prog.CompletedOrdersCount), prog.MilestoneOrdersDone);
            AddMilestoneRow("M3", LocalizationManager.Format("ui.milestone_3", prog.HarvestedBaseCropIds?.Count ?? 0, prog.GoldenCropsHarvested), prog.MilestoneCollectionDone);
            AddMilestoneRow("M4", LocalizationManager.Get("ui.milestone_4"), prog.MilestoneMonumentDone);

            if (prog.FarmEndingCompleted)
            {
                AFUiTheme.CreateButton(_contentRoot, "ViewEndingBtn", LocalizationManager.Get("ui.view_ending"), AFUiTheme.ButtonActive, ShowEndingCelebration, height: 40f, fontSize: 15f);
            }

            var sHeader = AFUiTheme.CreateText(_contentRoot, "STitle", LocalizationManager.Get("ui.skins_title"), 16f, true, AFUiTheme.TextGold);
            sHeader.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;

            var unlocked = session.Profile?.UnlockedSkinIds ?? new List<string> { "skin_classic_farmer" };
            string equipped = session.Profile?.EquippedSkinId ?? "skin_classic_farmer";

            foreach (var kvp in GameCatalog.Skins)
            {
                var skin = kvp.Value;
                bool isUnlocked = unlocked.Contains(skin.Id);
                bool isEquipped = equipped == skin.Id;

                var row = AFUiTheme.CreatePanel(_contentRoot, $"Skin_{skin.Id}", AFUiTheme.CardBackground, true, isEquipped ? AFUiTheme.BorderGold : AFUiTheme.BorderSubtle);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 56f;
                var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(10, 10, 6, 6);
                hlg.spacing = 10f;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;

                var lbl = AFUiTheme.CreateText(row, "Name", $"{LocalizationManager.GetSkinName(skin.Id)}\n<size=12><color=#B8C4D4>{LocalizationManager.GetSkinDescription(skin.Id)}</color></size>", 14f, true, AFUiTheme.TextPrimary);
                lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                string capturedSkin = skin.Id;
                if (isEquipped)
                {
                    var (btn, _, _) = AFUiTheme.CreateButton(row, "Act", LocalizationManager.Get("ui.skin_equipped"), AFUiTheme.ButtonSuccess, null, width: 170f, height: 36f, fontSize: 13f);
                    btn.interactable = false;
                }
                else if (isUnlocked)
                {
                    AFUiTheme.CreateButton(row, "Act", LocalizationManager.Get("ui.equip_skin"), AFUiTheme.ButtonActive, () => _ = EquipSkinAsync(capturedSkin), width: 170f, height: 36f, fontSize: 13f);
                }
                else if (skin.RequiresFarmEnding && !prog.FarmEndingCompleted)
                {
                    var (btn, _, _) = AFUiTheme.CreateButton(row, "Act", LocalizationManager.Get("ui.skin_ending_lock"), AFUiTheme.ButtonMuted, null, width: 190f, height: 36f, fontSize: 12f);
                    btn.interactable = false;
                }
                else
                {
                    AFUiTheme.CreateButton(row, "Act", LocalizationManager.Format("ui.unlock_skin", skin.BuyPrice), AFUiTheme.ButtonDefault, () => _ = UnlockSkinAsync(capturedSkin), width: 180f, height: 36f, fontSize: 13f);
                }
            }
        }

        private void AddMilestoneRow(string rowName, string labelText, bool done)
        {
            var row = AFUiTheme.CreatePanel(_contentRoot, rowName, AFUiTheme.SubCardBackground, true, done ? AFUiTheme.TextSuccess : AFUiTheme.BorderSubtle);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(10, 10, 4, 4);
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            var lbl = AFUiTheme.CreateText(row, "Label", labelText, 13.5f, false, AFUiTheme.TextPrimary);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var statusLbl = AFUiTheme.CreateText(row, "Badge", LocalizationManager.Get(done ? "ui.milestone_done" : "ui.milestone_pending"), 13f, true, done ? AFUiTheme.TextSuccess : AFUiTheme.TextWarning, TextAlignmentOptions.MidlineRight);
            statusLbl.gameObject.AddComponent<LayoutElement>().minWidth = 120f;
        }

        private async Task SellAsync(string itemId, int qty, bool immediate)
        {
            var session = GameSessionState.Instance;
            if (session.IsAuthenticated)
            {
                var client = new BackendRestClient(session.BackendBaseUrl);
                client.SetAuthToken(session.JwtToken);
                var res = await client.SellFarmItemAsync(itemId, qty, immediate);
                if (res.Success && res.Data != null)
                {
                    session.SetProfile(res.Data.Profile);
                    session.SetMyHomestead(res.Data.Homestead);
                    AudioSettingsManager.PlayGoldCoin();
                    long val = FarmMath.ComputeSellValue(itemId, qty);
                    string msg = LocalizationManager.Format(immediate ? "status.SOLD_NOW" : "status.QUEUED_SHIPMENT", LocalizationManager.GetItemName(itemId), qty, val);
                    session.SetStatus(msg);
                    session.PushToast(msg);
                }
                else
                {
                    session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
                }
            }
            else if (session.SellItemOffline(itemId, qty, immediate, out long goldEarned))
            {
                AudioSettingsManager.PlayGoldCoin();
                string msg = LocalizationManager.Format(immediate ? "status.SOLD_NOW" : "status.QUEUED_SHIPMENT", LocalizationManager.GetItemName(itemId), qty, goldEarned);
                session.SetStatus(msg);
                session.PushToast(msg);
            }
            RefreshContent();
        }

        private async Task BuyAsync(string itemId, int qty)
        {
            var session = GameSessionState.Instance;
            if (session.IsAuthenticated)
            {
                var client = new BackendRestClient(session.BackendBaseUrl);
                client.SetAuthToken(session.JwtToken);
                var res = await client.BuyFarmShopItemAsync(itemId, qty);
                if (res.Success && res.Data != null)
                {
                    session.SetProfile(res.Data.Profile);
                    session.SetMyHomestead(res.Data.Homestead);
                    AudioSettingsManager.PlayGoldCoin();
                    string msg = LocalizationManager.Format("status.BOUGHT_ITEM", LocalizationManager.GetItemName(itemId), qty, Math.Abs(res.Data.GoldDelta));
                    session.SetStatus(msg);
                    session.PushToast(msg);
                }
                else
                {
                    session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
                }
            }
            else if (session.BuyShopItemOffline(itemId, qty, out long cost, out string err))
            {
                AudioSettingsManager.PlayGoldCoin();
                string msg = LocalizationManager.Format("status.BOUGHT_ITEM", LocalizationManager.GetItemName(itemId), qty, cost);
                session.SetStatus(msg);
                session.PushToast(msg);
            }
            else
            {
                session.SetStatus(LocalizationManager.GetErrorMessage(err));
            }
            RefreshContent();
        }

        private async Task CompleteOrderAsync(string orderId)
        {
            var session = GameSessionState.Instance;
            if (session.IsAuthenticated)
            {
                bool wasEnded = session.MyHomestead?.FarmProgress?.FarmEndingCompleted ?? false;
                var client = new BackendRestClient(session.BackendBaseUrl);
                client.SetAuthToken(session.JwtToken);
                var res = await client.CompleteVillageOrderAsync(orderId);
                if (res.Success && res.Data != null)
                {
                    session.SetProfile(res.Data.Profile);
                    session.SetMyHomestead(res.Data.Homestead);
                    AudioSettingsManager.PlayGoldCoin();
                    string msg = LocalizationManager.Format("status.ORDER_DELIVERED", res.Data.GoldDelta, 40);
                    session.SetStatus(msg);
                    session.PushToast(msg);
                    if (!wasEnded && (res.Data.Homestead?.FarmProgress?.FarmEndingCompleted ?? false))
                    {
                        ShowEndingCelebration();
                    }
                }
                else
                {
                    session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
                }
            }
            else if (session.CompleteOrderOffline(orderId, out int goldReward, out int xpReward, out string err))
            {
                AudioSettingsManager.PlayGoldCoin();
                string msg = LocalizationManager.Format("status.ORDER_DELIVERED", goldReward, xpReward);
                session.SetStatus(msg);
                session.PushToast(msg);
            }
            else
            {
                session.SetStatus(LocalizationManager.GetErrorMessage(err));
            }
            RefreshContent();
        }

        private async Task UnlockSkinAsync(string skinId)
        {
            var session = GameSessionState.Instance;
            if (session.IsAuthenticated)
            {
                var client = new BackendRestClient(session.BackendBaseUrl);
                client.SetAuthToken(session.JwtToken);
                var res = await client.UnlockSkinAsync(skinId);
                if (res.Success && res.Data != null)
                {
                    session.SetProfile(res.Data);
                    AudioSettingsManager.PlayCraftSuccess();
                    string msg = LocalizationManager.Format("status.SKIN_UNLOCKED", LocalizationManager.GetSkinName(skinId));
                    session.SetStatus(msg);
                    session.PushToast(msg);
                }
                else
                {
                    session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
                }
            }
            else if (session.UnlockSkinOffline(skinId, out string err))
            {
                AudioSettingsManager.PlayCraftSuccess();
                string msg = LocalizationManager.Format("status.SKIN_UNLOCKED", LocalizationManager.GetSkinName(skinId));
                session.SetStatus(msg);
                session.PushToast(msg);
            }
            else
            {
                session.SetStatus(LocalizationManager.GetErrorMessage(err));
            }
            RefreshContent();
        }

        private async Task EquipSkinAsync(string skinId)
        {
            var session = GameSessionState.Instance;
            if (session.IsAuthenticated)
            {
                var client = new BackendRestClient(session.BackendBaseUrl);
                client.SetAuthToken(session.JwtToken);
                var res = await client.EquipSkinAsync(skinId);
                if (res.Success && res.Data != null)
                {
                    session.SetProfile(res.Data);
                    AudioSettingsManager.PlayClick();
                    session.SetStatus(LocalizationManager.Format("status.SKIN_EQUIPPED", LocalizationManager.GetSkinName(skinId)));
                }
                else
                {
                    session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
                }
            }
            else if (session.EquipSkinOffline(skinId, out string err))
            {
                AudioSettingsManager.PlayClick();
                session.SetStatus(LocalizationManager.Format("status.SKIN_EQUIPPED", LocalizationManager.GetSkinName(skinId)));
            }
            else
            {
                session.SetStatus(LocalizationManager.GetErrorMessage(err));
            }
            RefreshContent();
        }
    }
}

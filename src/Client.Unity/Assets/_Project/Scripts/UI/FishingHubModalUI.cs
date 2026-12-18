using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using AF.Client.Core;
using AF.Client.Homestead;
using AF.Client.Network;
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
    public enum FishingHubTab
    {
        RodsAndBait = 0,
        Almanac = 1,
        Ranks = 2,
        Aquarium = 3
    }

    public class FishingHubModalUI : MonoBehaviour
    {
        public static FishingHubModalUI Instance { get; private set; }

        public bool IsOpen { get; private set; }
        public FishingHubTab ActiveTab { get; private set; } = FishingHubTab.RodsAndBait;

        private GameObject _modalRoot;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _goldHeaderText;
        private TextMeshProUGUI _closeBtnLabel;
        private RectTransform _contentRoot;

        private readonly Dictionary<FishingHubTab, Image> _tabBgs = new Dictionary<FishingHubTab, Image>();
        private readonly Dictionary<FishingHubTab, TextMeshProUGUI> _tabLabels = new Dictionary<FishingHubTab, TextMeshProUGUI>();
        private AFSlidingTabIndicator _tabSlideIndicator;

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
            }
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
            if (GameSessionState.Instance != null)
            {
                GameSessionState.Instance.ProfileUpdated -= OnDataChanged;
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

            if (kb.kKey.wasPressedThisFrame)
            {
                if (RpgMenuController.Instance != null && RpgMenuController.Instance.IsOpen) return;
                if (FarmHubModalUI.Instance != null && FarmHubModalUI.Instance.IsOpen) return;
                if (FishingMinigameUI.Instance != null && FishingMinigameUI.Instance.IsOpen) return;
                if (ForgeHubModalUI.Instance != null && ForgeHubModalUI.Instance.IsOpen) return;
                if (ForgeMinigameUI.Instance != null && ForgeMinigameUI.Instance.IsOpen) return;
                if (CookingHubModalUI.Instance != null && CookingHubModalUI.Instance.IsOpen) return;
                if (CookingMinigameUI.Instance != null && CookingMinigameUI.Instance.IsActive) return;
                Toggle();
            }
            else if (IsOpen && kb.escapeKey.wasPressedThisFrame)
            {
                Close();
            }
        }

        public void EnsureBuilt()
        {
            var existing = transform.Find("FishingHubModal")?.gameObject;
            if (existing != null)
            {
                _modalRoot = existing;
                BindExistingWidgets();
                int expectedTabs = Enum.GetValues(typeof(FishingHubTab)).Length;
                if (_contentRoot != null && _tabLabels.Count == expectedTabs)
                {
                    return;
                }
                if (Application.isPlaying) Destroy(_modalRoot);
                else DestroyImmediate(_modalRoot);
            }

            BuildLayout();
        }

        private void BindExistingWidgets()
        {
            _titleText = _modalRoot.transform.Find("Window/HeaderRow/Title")?.GetComponent<TextMeshProUGUI>();
            _goldHeaderText = _modalRoot.transform.Find("Window/HeaderRow/GoldLabel")?.GetComponent<TextMeshProUGUI>();
            _closeBtnLabel = _modalRoot.transform.Find("Window/HeaderRow/CloseBtn/Label")?.GetComponent<TextMeshProUGUI>();
            _contentRoot = _modalRoot.transform.Find("Window/ScrollView/Viewport/Content") as RectTransform;

            var closeBtn = _modalRoot.transform.Find("Window/HeaderRow/CloseBtn")?.GetComponent<Button>();
            if (closeBtn != null)
            {
                closeBtn.onClick.RemoveAllListeners();
                closeBtn.onClick.AddListener(Close);
            }

            _tabBgs.Clear();
            _tabLabels.Clear();
            foreach (FishingHubTab tab in Enum.GetValues(typeof(FishingHubTab)))
            {
                var tabTr = _modalRoot.transform.Find($"Window/TabRow/Tab_{tab}");
                if (tabTr != null)
                {
                    _tabBgs[tab] = tabTr.GetComponent<Image>();
                    _tabLabels[tab] = tabTr.Find("Label")?.GetComponent<TextMeshProUGUI>();
                    var btn = tabTr.GetComponent<Button>();
                    if (btn != null)
                    {
                        var captured = tab;
                        btn.onClick.RemoveAllListeners();
                        btn.onClick.AddListener(() => SelectTab(captured));
                    }
                }
            }
        }

        private void BuildLayout()
        {
            var overlay = AFUiTheme.CreatePanel(transform, "FishingHubModal", new Color(0f, 0f, 0f, 0.58f), false);
            AFUiTheme.Stretch(overlay);
            _modalRoot = overlay.gameObject;

            var win = AFUiTheme.CreatePanel(overlay, "Window", AFUiTheme.PanelBackground, true, AFUiTheme.BorderGold);
            win.anchorMin = new Vector2(0.08f, 0.08f);
            win.anchorMax = new Vector2(0.92f, 0.92f);
            win.offsetMin = Vector2.zero;
            win.offsetMax = Vector2.zero;

            var winVlg = win.gameObject.AddComponent<VerticalLayoutGroup>();
            winVlg.padding = new RectOffset(16, 16, 14, 14);
            winVlg.spacing = 10f;
            winVlg.childControlWidth = true;
            winVlg.childControlHeight = true;
            winVlg.childForceExpandWidth = true;
            winVlg.childForceExpandHeight = false;

            var headerRow = AFUiTheme.CreateRect(win, "HeaderRow");
            headerRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
            var hHlg = headerRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hHlg.spacing = 10f;
            hHlg.childControlWidth = true;
            hHlg.childControlHeight = true;
            hHlg.childForceExpandWidth = false;

            _titleText = AFUiTheme.CreateText(headerRow, "Title", "FISHING HUB", 20f, true, AFUiTheme.TextGold);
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
            foreach (FishingHubTab tab in Enum.GetValues(typeof(FishingHubTab)))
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

        public void Toggle()
        {
            if (IsOpen) Close();
            else OpenTab(ActiveTab);
        }

        public void OpenTab(FishingHubTab tab)
        {
            EnsureBuilt();
            GameSessionState.Instance?.EnsureOfflineFishingProgress();
            ActiveTab = tab;
            IsOpen = true;
            _modalRoot.SetActive(true);
            _modalRoot.transform.SetAsLastSibling();
            RefreshContent();
        }

        public void Close()
        {
            IsOpen = false;
            if (_modalRoot != null) _modalRoot.SetActive(false);
        }

        public void SelectTab(FishingHubTab tab)
        {
            AudioSettingsManager.PlayClick();
            ActiveTab = tab;
            RefreshContent();
        }

        private void EnsureAndMoveTabIndicator()
        {
            if (_modalRoot == null) return;
            if (_tabSlideIndicator == null)
            {
                var win = _modalRoot.transform.Find("Window") as RectTransform;
                var tabRow = _modalRoot.transform.Find("Window/TabRow") as RectTransform;
                if (win != null && tabRow != null)
                {
                    _tabSlideIndicator = AFUiTheme.CreateSlidingTabIndicator(tabRow, win, "SlidingTabPill");
                    _tabSlideIndicator.PillRect.SetSiblingIndex(tabRow.GetSiblingIndex());
                }
            }
            if (_tabSlideIndicator != null && _tabBgs.TryGetValue(ActiveTab, out var activeImg) && activeImg != null)
            {
                _tabSlideIndicator.SetTarget(activeImg.rectTransform);
            }
        }

        private void OnDataChanged()
        {
            if (IsOpen) RefreshContent();
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            if (IsOpen) RefreshContent();
        }

        public void RefreshContent()
        {
            EnsureBuilt();
            var session = GameSessionState.Instance;
            if (session == null) return;
            var fp = session.EnsureOfflineFishingProgress();
            bool en = LocalizationManager.CurrentLanguage == GameLanguage.English;

            if (_titleText != null) _titleText.text = LocalizationManager.Get("ui.fish_hub_title");
            if (_closeBtnLabel != null) _closeBtnLabel.text = LocalizationManager.Get("ui.close");
            if (_goldHeaderText != null) _goldHeaderText.text = $"{session.Profile?.Gold ?? 0} {LocalizationManager.Get("ui.gold")}";

            foreach (var kv in _tabBgs)
            {
                if (kv.Value != null)
                {
                    kv.Value.color = kv.Key == ActiveTab
                        ? new Color(0.95f, 0.78f, 0.35f, 0.24f)
                        : new Color(0.14f, 0.20f, 0.30f, 0.42f);
                }
            }
            EnsureAndMoveTabIndicator();
            SetTabLabel(FishingHubTab.RodsAndBait, "ui.fish_tab_gear");
            SetTabLabel(FishingHubTab.Almanac, "ui.fish_tab_almanac");
            SetTabLabel(FishingHubTab.Ranks, "ui.fish_tab_rank");
            SetTabLabel(FishingHubTab.Aquarium, "ui.fish_tab_aquarium");

            ClearContent();
            switch (ActiveTab)
            {
                case FishingHubTab.RodsAndBait:
                    BuildRodsAndBaitTab(fp, session, en);
                    break;
                case FishingHubTab.Almanac:
                    BuildAlmanacTab(fp, en);
                    break;
                case FishingHubTab.Ranks:
                    BuildRanksTab(fp, session, en);
                    break;
                case FishingHubTab.Aquarium:
                    BuildAquariumTab(fp, session, en);
                    break;
            }

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_contentRoot);
        }

        private void SetTabLabel(FishingHubTab tab, string key)
        {
            if (_tabLabels.TryGetValue(tab, out var lbl) && lbl != null)
            {
                lbl.text = LocalizationManager.Get(key);
            }
        }

        private void ClearContent()
        {
            if (_contentRoot == null) return;
            for (int i = _contentRoot.childCount - 1; i >= 0; i--)
            {
                var c = _contentRoot.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
        }

        private void BuildRodsAndBaitTab(FishingProgressDto fp, GameSessionState session, bool en)
        {
            string rankName = LocalizationManager.Get($"fishrank.{fp.FishingRank}");
            string rodName = LocalizationManager.Get($"rod.{fp.EquippedRodTier}");
            string baitName = string.IsNullOrEmpty(fp.EquippedBaitId) ? (en ? "None" : "Không có") : LocalizationManager.GetItemName(fp.EquippedBaitId);

            bool isRain = HomesteadWeatherController.Instance != null && HomesteadWeatherController.Instance.CurrentWeather == HomesteadWeather.Rainy;
            bool isNight = HomesteadDayNightController.Instance != null && HomesteadDayNightController.Instance.IsNight;
            bool hasWhirlpool = FishingWorldVisualController.Instance != null && FishingWorldVisualController.Instance.HasActiveWhirlpool;

            var summaryCard = CreateCard("SummaryCard", new Color(0.11f, 0.17f, 0.24f, 0.94f));
            AddHeader(summaryCard, LocalizationManager.Format("ui.fish_rank_header", rankName, rodName, baitName), AFUiTheme.TextGold);
            AddSubtext(summaryCard, en
                ? $"Conditions: {(isRain ? "Rainy" : "Sunny")} • {(isNight ? "Night" : "Day")} • Whirlpool: {(hasWhirlpool ? "ACTIVE!" : "Calm")}"
                : $"Mặt hồ hiện tại: {(isRain ? "Trời Mưa" : "Trời Nắng")} • {(isNight ? "Ban Đêm" : "Ban Ngày")} • Xoáy Nước Hiếm: {(hasWhirlpool ? "ĐANG XUẤT HIỆN!" : "Yên ả")}",
                hasWhirlpool ? AFUiTheme.TextSuccess : AFUiTheme.TextSecondary);

            AddSectionTitle(en ? "Fishing Rods (Craft & Equip)" : "Cần Câu Cá (Chế Tạo & Trang Bị)");
            foreach (FishingRodTier tier in Enum.GetValues(typeof(FishingRodTier)))
            {
                if (!GameCatalog.FishingRods.TryGetValue(tier, out var rod)) continue;
                bool owned = fp.OwnedRodTiers != null && fp.OwnedRodTiers.Contains(tier);
                bool equipped = fp.EquippedRodTier == tier;

                var card = CreateCard($"Rod_{tier}", equipped ? new Color(0.14f, 0.24f, 0.18f, 0.95f) : AFUiTheme.SubCardBackground);
                var row = CreateHorizontalRow(card, 52f);
                CreateLeftTextBlock(row,
                    LocalizationManager.Get($"rod.{tier}"),
                    $"{(en ? "Bar" : "Thanh xanh")}: {rod.GreenBarWidth:P0} • {(en ? "Rare" : "Cá hiếm")} +{rod.RareBonus:P0} • {(en ? "Mut" : "ĐB")} +{rod.MutationBonus:P0} • {(en ? "Rank" : "Hạng")} {rod.RequiredFishingRank}\n{FormatIngredients(rod.Ingredients, session)}");

                if (equipped)
                {
                    AFUiTheme.CreateButton(row, "Btn", LocalizationManager.Get("ui.fish_rod_equipped"), AFUiTheme.ButtonActive, () => { }, width: 150f, height: 36f);
                }
                else if (owned)
                {
                    var tCaptured = tier;
                    AFUiTheme.CreateButton(row, "Btn", LocalizationManager.Get("ui.fish_equip_rod"), AFUiTheme.ButtonSuccess, () => { _ = EquipRodAsync(tCaptured); }, width: 150f, height: 36f);
                }
                else
                {
                    var tCaptured = tier;
                    AFUiTheme.CreateButton(row, "Btn", LocalizationManager.Format("ui.fish_craft_rod", rod.GoldCost), AFUiTheme.ButtonDefault, () => { _ = CraftRodAsync(tCaptured); }, width: 150f, height: 36f);
                }
            }

            AddSectionTitle(en ? "Fishing Baits (Craft via [Tab] Cooking or Buy/Admin)" : "Mồi Câu Đặc Biệt (Chế ở Bếp/Tab Nấu Ăn & Gắn)");
            foreach (var kv in GameCatalog.FishingBaits)
            {
                var bait = kv.Value;
                int qty = session.GetInventoryQuantity(bait.ItemId);
                bool isEq = fp.EquippedBaitId == bait.ItemId;

                var card = CreateCard($"Bait_{bait.ItemId}", isEq ? new Color(0.14f, 0.22f, 0.28f, 0.95f) : AFUiTheme.SubCardBackground);
                var row = CreateHorizontalRow(card, 48f);
                CreateLeftTextBlock(row,
                    $"{LocalizationManager.GetItemName(bait.ItemId)}  (x{qty})",
                    en
                        ? $"Bite x{bait.BiteTimeMultiplier:0.00} • Rare +{bait.RareBonus:P0} • Mut +{bait.MutationBonus:P0} • Treasure +{bait.TreasureBonus:P0}"
                        : $"Cắn nhanh x{bait.BiteTimeMultiplier:0.00} • Hiếm +{bait.RareBonus:P0} • Đột biến +{bait.MutationBonus:P0} • Rương +{bait.TreasureBonus:P0}");

                if (isEq)
                {
                    AFUiTheme.CreateButton(row, "Btn", LocalizationManager.Get("ui.fish_unequip_bait"), AFUiTheme.ButtonDanger, () => { _ = EquipBaitAsync(string.Empty); }, width: 150f, height: 36f);
                }
                else
                {
                    string capturedId = bait.ItemId;
                    AFUiTheme.CreateButton(row, "Btn", LocalizationManager.Format("ui.fish_equip_bait", qty), qty > 0 ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonMuted, () => { _ = EquipBaitAsync(capturedId); }, width: 150f, height: 36f);
                }
            }
        }

        private void BuildAlmanacTab(FishingProgressDto fp, bool en)
        {
            int discoveredSpecies = 0;
            if (fp.Almanac != null)
            {
                for (int i = 0; i < fp.Almanac.Count; i++)
                {
                    if (fp.Almanac[i].CaughtCount > 0) discoveredSpecies++;
                }
            }

            AddSectionTitle(en ? $"Almanac Milestones ({discoveredSpecies}/{FishingMath.AllFishSpeciesIds.Length} species caught)" : $"Mốc Thưởng Bách Khoa Cá ({discoveredSpecies}/{FishingMath.AllFishSpeciesIds.Length} loài)");
            var milestones = FishingMath.GetAlmanacMilestones();
            for (int i = 0; i < milestones.Length; i++)
            {
                var m = milestones[i];
                bool claimed = fp.ClaimedAlmanacMilestones != null && fp.ClaimedAlmanacMilestones.Contains(m.MilestoneIndex);
                bool ready = !claimed && discoveredSpecies >= m.RequiredSpecies;

                var card = CreateCard($"Milestone_{m.MilestoneIndex}", claimed ? AFUiTheme.SubCardBackground : (ready ? new Color(0.14f, 0.26f, 0.16f, 0.95f) : AFUiTheme.SubCardBackground));
                var row = CreateHorizontalRow(card, 44f);
                string bonusTxt = string.IsNullOrEmpty(m.BonusItemId) ? string.Empty : $" + {LocalizationManager.GetItemName(m.BonusItemId)} x{m.BonusQty}";
                string rodTxt = m.UnlocksRod.HasValue ? $" + {LocalizationManager.Get($"rod.{m.UnlocksRod.Value}")}" : string.Empty;
                CreateLeftTextBlock(row,
                    en ? $"Milestone #{i + 1}: Catch {m.RequiredSpecies} unique species" : $"Mốc #{i + 1}: Sưu tầm {m.RequiredSpecies} loài cá khác nhau",
                    $"+{m.GoldReward}g{bonusTxt}{rodTxt} ({discoveredSpecies}/{m.RequiredSpecies})");

                if (claimed)
                {
                    AFUiTheme.CreateButton(row, "Btn", LocalizationManager.Get("ui.fish_almanac_done"), AFUiTheme.ButtonMuted, () => { }, width: 165f, height: 36f);
                }
                else
                {
                    int idxCaptured = m.MilestoneIndex;
                    AFUiTheme.CreateButton(row, "Btn", LocalizationManager.Format("ui.fish_almanac_claim", i + 1, m.GoldReward), ready ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonDefault, () => { _ = ClaimAlmanacAsync(idxCaptured); }, width: 165f, height: 36f);
                }
            }

            AddSectionTitle(en ? "All 14 Fish Species, Records & Mutations" : "Bách Khoa 14 Loài Cá, Kỷ Lục & Đột Biến [K/P/T/V]");
            for (int i = 0; i < FishingMath.AllFishSpeciesIds.Length; i++)
            {
                string id = FishingMath.AllFishSpeciesIds[i];
                if (!GameCatalog.FishSpecies.TryGetValue(id, out var spec)) continue;

                FishAlmanacEntryDto entry = null;
                if (fp.Almanac != null)
                {
                    for (int j = 0; j < fp.Almanac.Count; j++)
                    {
                        if (fp.Almanac[j].SpeciesId == id) { entry = fp.Almanac[j]; break; }
                    }
                }

                bool found = entry != null && entry.CaughtCount > 0;
                var card = CreateCard($"Spec_{id}", found ? new Color(0.12f, 0.16f, 0.22f, 0.94f) : AFUiTheme.SubCardBackground);
                var row = CreateHorizontalRow(card, 48f);

                string rarityTag = LocalizationManager.Get($"rarity.{spec.Rarity}");
                string cond = $"{LocalizationManager.Get($"zone.{spec.PreferredZone}")} • "
                              + (spec.WeatherWindow == FishWeatherWindow.RainyOnly ? (en ? "Rain" : "Mưa") : (spec.WeatherWindow == FishWeatherWindow.SunnyOnly ? (en ? "Sun" : "Nắng") : (en ? "Any Weather" : "Mọi thời tiết")))
                              + " • "
                              + (spec.TimeWindow == FishTimeWindow.NightOnly ? (en ? "Night" : "Đêm") : (spec.TimeWindow == FishTimeWindow.DayOnly ? (en ? "Day" : "Ngày") : (en ? "Day/Night" : "Cả ngày")));

                string rec = found
                    ? $"{(en ? "Caught" : "Đã câu")}: {entry.CaughtCount} • {(en ? "Best" : "Kỷ lục")}: {entry.BestLengthCm:0.0}cm / {entry.BestWeightKg:0.00}kg • [{FormatMutationFlags(entry.DiscoveredMutations)}]"
                    : $"{(en ? "Not caught yet" : "Chưa bắt được")} • {(en ? "Min Rod" : "Cần")}: {LocalizationManager.Get($"rod.{spec.RequiredRodTier}")}";

                CreateLeftTextBlock(row, $"[{rarityTag}] {LocalizationManager.GetItemName(id)}", $"{cond}\n{rec}");
            }
        }

        private void BuildRanksTab(FishingProgressDto fp, GameSessionState session, bool en)
        {
            int fishLv = session.GetProfessionLevel(ProfessionType.Fishing);
            int discovered = 0;
            if (fp.Almanac != null)
            {
                for (int i = 0; i < fp.Almanac.Count; i++)
                {
                    if (fp.Almanac[i].CaughtCount > 0) discovered++;
                }
            }
            int mutAndRec = FishingMath.CountDiscoveredFishMutations(fp.Almanac) + fp.RecordCatchCount;

            var topCard = CreateCard("RankHeader", new Color(0.12f, 0.17f, 0.25f, 0.95f));
            AddHeader(topCard, $"{LocalizationManager.Get($"fishrank.{fp.FishingRank}")}  •  Fishing Lv.{fishLv}", AFUiTheme.TextGold);
            AddSubtext(topCard, en
                ? $"Total Caught: {fp.TotalFishCaught} • Species: {discovered}/14 • Records: {fp.RecordCatchCount} • Mutations+Records: {mutAndRec} • Treasures: {fp.TotalTreasuresOpened}"
                : $"Tổng cá bắt: {fp.TotalFishCaught} • Loài đã mở: {discovered}/14 • Kỷ lục: {fp.RecordCatchCount} • Đột biến+Kỷ lục: {mutAndRec} • Rương kho báu: {fp.TotalTreasuresOpened}",
                AFUiTheme.TextSecondary);

            if (fp.FishingRank >= FishingMath.MaxFishingRank)
            {
                var maxCard = CreateCard("MaxRankCard", new Color(0.14f, 0.25f, 0.16f, 0.95f));
                AddHeader(maxCard, en ? "Maximum Fishing Rank Reached ✓" : "Đã đạt Hạng Câu Cá Tối Đa (Thần Câu Biển Cả) ✓", AFUiTheme.TextSuccess);
                return;
            }

            int nextRank = fp.FishingRank + 1;
            var req = FishingMath.GetFishingRankRequirements(nextRank);
            bool canPromote = FishingMath.CanFishingRankUp(fp.FishingRank, fishLv, fp.TotalFishCaught, discovered, mutAndRec, session.Profile?.Gold ?? 0);

            var nextCard = CreateCard("NextRankCard", canPromote ? new Color(0.15f, 0.26f, 0.17f, 0.95f) : AFUiTheme.SubCardBackground);
            AddHeader(nextCard, LocalizationManager.Format("ui.rank_up_title", LocalizationManager.Get($"fishrank.{nextRank}")), AFUiTheme.TextGold);
            AddSubtext(nextCard, LocalizationManager.Format(
                "ui.fish_rank_req",
                req.RequiredLevel,
                fishLv,
                fp.TotalFishCaught,
                req.RequiredCatches,
                discovered,
                req.RequiredSpecies,
                mutAndRec,
                req.RequiredMutationsOrRecords,
                session.Profile?.Gold ?? 0,
                req.GoldCost),
                canPromote ? AFUiTheme.TextSuccess : AFUiTheme.TextPrimary);

            var btnRow = CreateHorizontalRow(nextCard, 40f);
            AFUiTheme.CreateButton(btnRow, "PromoteBtn", LocalizationManager.Get("ui.rank_up_btn"), canPromote ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonMuted, () => { _ = RankUpAsync(); }, width: 240f, height: 38f);
        }

        private void BuildAquariumTab(FishingProgressDto fp, GameSessionState session, bool en)
        {
            var aqBuff = FishingMath.ComputeAquariumPassiveBuffs(fp.CaughtFish);
            int aqCount = 0;
            if (fp.CaughtFish != null)
            {
                for (int i = 0; i < fp.CaughtFish.Count; i++)
                {
                    if (fp.CaughtFish[i].IsInAquarium) aqCount++;
                }
            }

            var topCard = CreateCard("AquariumSummary", new Color(0.10f, 0.20f, 0.26f, 0.95f));
            var topRow = CreateHorizontalRow(topCard, 56f);
            CreateLeftTextBlock(topRow,
                LocalizationManager.Format("ui.aquarium_header", aqCount, aqBuff.MaxHpBonus, Mathf.RoundToInt(aqBuff.StaminaRegenBonus * 100f), fp.AquariumPendingGold),
                en
                    ? $"Daily passive income at dawn: +{aqBuff.DailyGold}g/day (display up to 6 rare/mutated fish!)"
                    : $"Thu nhập thụ động mỗi sáng khi đi ngủ: +{aqBuff.DailyGold}g/ngày (trưng tối đa 6 con cá 3D bơi lội!)");

            AFUiTheme.CreateButton(topRow, "CollectBtn", LocalizationManager.Format("ui.aquarium_collect_btn", fp.AquariumPendingGold), fp.AquariumPendingGold > 0 ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonMuted, () => { _ = CollectAquariumAsync(); }, width: 220f, height: 38f);

            AddSectionTitle(en ? "Caught Mutated / Trophy Fish" : "Cá Đột Biến & Cá Trưng Bày Hiện Có");
            if (fp.CaughtFish == null || fp.CaughtFish.Count == 0)
            {
                var emptyCard = CreateCard("EmptyTrophies", AFUiTheme.SubCardBackground);
                AddSubtext(emptyCard, en ? "Catch mutated fish or place fish from your backpack below!" : "Chưa có cá đột biến — hãy câu cá ở hồ hoặc thả cá từ túi đồ bên dưới!", AFUiTheme.TextSecondary);
            }
            else
            {
                for (int i = 0; i < fp.CaughtFish.Count; i++)
                {
                    var f = fp.CaughtFish[i];
                    var card = CreateCard($"Caught_{f.Id}", f.IsInAquarium ? new Color(0.12f, 0.24f, 0.26f, 0.95f) : AFUiTheme.SubCardBackground);
                    var row = CreateHorizontalRow(card, 48f);
                    string mutTxt = FormatMutationLabels(f.Mutations);
                    string recTag = f.IsRecordSize ? (en ? " ★RECORD" : " ★KỶ LỤC") : string.Empty;
                    CreateLeftTextBlock(row,
                        $"{LocalizationManager.GetItemName(f.SpeciesId)} [{mutTxt}]{recTag}",
                        $"{f.LengthCm:0.0}cm • {f.WeightKg:0.00}kg • {(f.IsInAquarium ? (en ? "In 3D Pond ✓" : "Đang bơi trong Hồ 3D ✓") : (en ? "In Tank Bag" : "Trong kho cá"))}");

                    Guid idCaptured = f.Id;
                    AFUiTheme.CreateButton(
                        row,
                        "AqBtn",
                        LocalizationManager.Get(f.IsInAquarium ? "ui.aquarium_remove_btn" : "ui.aquarium_put_btn"),
                        f.IsInAquarium ? AFUiTheme.ButtonDefault : AFUiTheme.ButtonSuccess,
                        () => { _ = ToggleAquariumAsync(idCaptured, null); },
                        width: 120f,
                        height: 36f);

                    AFUiTheme.CreateButton(
                        row,
                        "SellBtn",
                        LocalizationManager.Format("ui.fish_sell_btn", f.SellPrice),
                        AFUiTheme.ButtonDanger,
                        () => { _ = SellFishAsync(idCaptured); },
                        width: 125f,
                        height: 36f);
                }
            }

            AddSectionTitle(en ? "Backpack Fish (Place into 3D Aquarium)" : "Cá Thường Trong Túi Đồ (Thả Vào Hồ Trưng Bày)");
            bool anyInvFish = false;
            if (session.Profile?.Inventory != null)
            {
                for (int i = 0; i < session.Profile.Inventory.Count; i++)
                {
                    var stack = session.Profile.Inventory[i];
                    if (stack.Quantity <= 0 || !GameCatalog.FishSpecies.TryGetValue(stack.ItemId, out var spec)) continue;
                    anyInvFish = true;
                    var card = CreateCard($"InvFish_{stack.ItemId}", AFUiTheme.SubCardBackground);
                    var row = CreateHorizontalRow(card, 44f);
                    CreateLeftTextBlock(row,
                        $"{LocalizationManager.GetItemName(stack.ItemId)} x{stack.Quantity}",
                        $"{LocalizationManager.Get($"rarity.{spec.Rarity}")} • {spec.BaseSellPrice}g");
                    string spId = stack.ItemId;
                    AFUiTheme.CreateButton(row, "PutBtn", LocalizationManager.Get("ui.aquarium_put_btn"), AFUiTheme.ButtonSuccess, () => { _ = ToggleAquariumAsync(null, spId); }, width: 145f, height: 34f);
                }
            }
            if (!anyInvFish)
            {
                var noInv = CreateCard("NoInvFish", AFUiTheme.SubCardBackground);
                AddSubtext(noInv, en ? "No fish in backpack right now." : "Túi đồ hiện chưa có con cá nào.", AFUiTheme.TextSecondary);
            }
        }

        private async Task CraftRodAsync(FishingRodTier tier)
        {
            var session = GameSessionState.Instance;
            if (!session.IsAuthenticated)
            {
                if (session.CraftFishingRodOffline(tier, out string err))
                {
                    AudioSettingsManager.PlayCraftSuccess();
                    string msg = LocalizationManager.Format("status.FISHING_ROD_CRAFTED", LocalizationManager.Get($"rod.{tier}"));
                    session.SetStatus(msg);
                    session.PushToast(msg);
                }
                else
                {
                    session.SetStatus(LocalizationManager.GetErrorMessage(err));
                }
                RefreshContent();
                return;
            }

            var client = CreateAuthedClient(session);
            var res = await client.CraftFishingRodAsync(tier);
            if (res.Success && res.Data?.Profile != null)
            {
                session.SetProfile(res.Data.Profile);
                AudioSettingsManager.PlayCraftSuccess();
                string msg = LocalizationManager.Format("status.FISHING_ROD_CRAFTED", LocalizationManager.Get($"rod.{tier}"));
                session.SetStatus(msg);
                session.PushToast(msg);
            }
            else
            {
                session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
            }
            RefreshContent();
        }

        private async Task EquipRodAsync(FishingRodTier tier)
        {
            var session = GameSessionState.Instance;
            if (!session.IsAuthenticated)
            {
                if (session.EquipFishingRodOffline(tier, out string err))
                {
                    AudioSettingsManager.PlayClick();
                    session.SetStatus(LocalizationManager.Format("status.FISHING_ROD_EQUIPPED", LocalizationManager.Get($"rod.{tier}")));
                }
                else
                {
                    session.SetStatus(LocalizationManager.GetErrorMessage(err));
                }
                RefreshContent();
                return;
            }

            var res = await CreateAuthedClient(session).EquipFishingRodAsync(tier);
            if (res.Success && res.Data?.Profile != null)
            {
                session.SetProfile(res.Data.Profile);
                AudioSettingsManager.PlayClick();
                session.SetStatus(LocalizationManager.Format("status.FISHING_ROD_EQUIPPED", LocalizationManager.Get($"rod.{tier}")));
            }
            else
            {
                session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
            }
            RefreshContent();
        }

        private async Task EquipBaitAsync(string baitId)
        {
            var session = GameSessionState.Instance;
            if (!session.IsAuthenticated)
            {
                if (session.EquipBaitOffline(baitId, out string err))
                {
                    AudioSettingsManager.PlayClick();
                    string msg = string.IsNullOrEmpty(baitId)
                        ? LocalizationManager.Get("status.FISHING_BAIT_REMOVED")
                        : LocalizationManager.Format("status.FISHING_BAIT_EQUIPPED", LocalizationManager.GetItemName(baitId));
                    session.SetStatus(msg);
                }
                else
                {
                    session.SetStatus(LocalizationManager.GetErrorMessage(err));
                }
                RefreshContent();
                return;
            }

            var res = await CreateAuthedClient(session).EquipBaitAsync(baitId);
            if (res.Success && res.Data?.Profile != null)
            {
                session.SetProfile(res.Data.Profile);
                AudioSettingsManager.PlayClick();
                string msg = string.IsNullOrEmpty(baitId)
                    ? LocalizationManager.Get("status.FISHING_BAIT_REMOVED")
                    : LocalizationManager.Format("status.FISHING_BAIT_EQUIPPED", LocalizationManager.GetItemName(baitId));
                session.SetStatus(msg);
            }
            else
            {
                session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
            }
            RefreshContent();
        }

        private async Task RankUpAsync()
        {
            var session = GameSessionState.Instance;
            if (!session.IsAuthenticated)
            {
                if (session.RankUpFishingOffline(out int rank, out string err))
                {
                    AudioSettingsManager.PlayRankUpFanfare();
                    string msg = LocalizationManager.Format("status.FISHING_RANK_UP", LocalizationManager.Get($"fishrank.{rank}"));
                    session.SetStatus(msg);
                    session.PushToast(msg);
                }
                else
                {
                    session.SetStatus(LocalizationManager.GetErrorMessage(err));
                }
                RefreshContent();
                return;
            }

            var res = await CreateAuthedClient(session).RankUpFishingAsync();
            if (res.Success && res.Data?.Profile != null)
            {
                session.SetProfile(res.Data.Profile);
                AudioSettingsManager.PlayRankUpFanfare();
                string msg = LocalizationManager.Format("status.FISHING_RANK_UP", LocalizationManager.Get($"fishrank.{res.Data.Profile.FishingProgress.FishingRank}"));
                session.SetStatus(msg);
                session.PushToast(msg);
            }
            else
            {
                session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
            }
            RefreshContent();
        }

        private async Task ClaimAlmanacAsync(int milestoneIndex)
        {
            var session = GameSessionState.Instance;
            if (!session.IsAuthenticated)
            {
                if (session.ClaimFishingAlmanacMilestoneOffline(milestoneIndex, out int gold, out string err))
                {
                    AudioSettingsManager.PlayGachaReveal();
                    string msg = LocalizationManager.Format("status.FISH_ALMANAC_CLAIMED", gold);
                    session.SetStatus(msg);
                    session.PushToast(msg);
                }
                else
                {
                    session.SetStatus(LocalizationManager.GetErrorMessage(err));
                }
                RefreshContent();
                return;
            }

            var res = await CreateAuthedClient(session).ClaimFishingAlmanacMilestoneAsync(milestoneIndex);
            if (res.Success && res.Data?.Profile != null)
            {
                session.SetProfile(res.Data.Profile);
                AudioSettingsManager.PlayGachaReveal();
                string msg = LocalizationManager.Format("status.FISH_ALMANAC_CLAIMED", res.Data.GoldDelta);
                session.SetStatus(msg);
                session.PushToast(msg);
            }
            else
            {
                session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
            }
            RefreshContent();
        }

        private async Task ToggleAquariumAsync(Guid? caughtFishId, string inventorySpeciesId)
        {
            var session = GameSessionState.Instance;
            if (!session.IsAuthenticated)
            {
                if (session.ToggleAquariumFishOffline(caughtFishId, inventorySpeciesId, out string err))
                {
                    AudioSettingsManager.PlayWaterSplash();
                    session.SetStatus(LocalizationManager.Get("status.AQUARIUM_UPDATED"));
                }
                else
                {
                    session.SetStatus(LocalizationManager.GetErrorMessage(err));
                }
                RefreshContent();
                return;
            }

            var res = await CreateAuthedClient(session).ToggleAquariumFishAsync(caughtFishId, inventorySpeciesId);
            if (res.Success && res.Data?.Profile != null)
            {
                session.SetProfile(res.Data.Profile);
                AudioSettingsManager.PlayWaterSplash();
                session.SetStatus(LocalizationManager.Get("status.AQUARIUM_UPDATED"));
            }
            else
            {
                session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
            }
            RefreshContent();
        }

        private async Task CollectAquariumAsync()
        {
            var session = GameSessionState.Instance;
            if (!session.IsAuthenticated)
            {
                if (session.CollectAquariumRewardOffline(out long payout, out string err))
                {
                    AudioSettingsManager.PlayGoldCoin();
                    string msg = LocalizationManager.Format("status.AQUARIUM_COLLECTED", payout);
                    session.SetStatus(msg);
                    session.PushToast(msg);
                }
                else
                {
                    session.SetStatus(LocalizationManager.GetErrorMessage(err));
                }
                RefreshContent();
                return;
            }

            var res = await CreateAuthedClient(session).CollectAquariumRewardAsync();
            if (res.Success && res.Data?.Profile != null)
            {
                session.SetProfile(res.Data.Profile);
                AudioSettingsManager.PlayGoldCoin();
                string msg = LocalizationManager.Format("status.AQUARIUM_COLLECTED", res.Data.GoldDelta);
                session.SetStatus(msg);
                session.PushToast(msg);
            }
            else
            {
                session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
            }
            RefreshContent();
        }

        private async Task SellFishAsync(Guid caughtFishId)
        {
            var session = GameSessionState.Instance;
            if (!session.IsAuthenticated)
            {
                if (session.SellCaughtFishOffline(caughtFishId, out string speciesId, out long payout, out string err))
                {
                    AudioSettingsManager.PlayGoldCoin();
                    string msg = LocalizationManager.Format("status.FISH_SOLD", LocalizationManager.GetItemName(speciesId), payout);
                    session.SetStatus(msg);
                    session.PushToast(msg);
                }
                else
                {
                    session.SetStatus(LocalizationManager.GetErrorMessage(err));
                }
                RefreshContent();
                return;
            }

            var res = await CreateAuthedClient(session).SellCaughtFishAsync(caughtFishId);
            if (res.Success && res.Data?.Profile != null)
            {
                session.SetProfile(res.Data.Profile);
                AudioSettingsManager.PlayGoldCoin();
                string msg = LocalizationManager.Format("status.FISH_SOLD", string.Empty, res.Data.GoldDelta);
                session.SetStatus(msg);
                session.PushToast(msg);
            }
            else
            {
                session.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
            }
            RefreshContent();
        }

        private static BackendRestClient CreateAuthedClient(GameSessionState session)
        {
            var client = new BackendRestClient(session.BackendBaseUrl);
            client.SetAuthToken(session.JwtToken);
            return client;
        }

        private RectTransform CreateCard(string name, Color bg)
        {
            var card = AFUiTheme.CreatePanel(_contentRoot, name, bg, true, AFUiTheme.BorderSubtle);
            var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(12, 12, 8, 8);
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            return card;
        }

        private RectTransform CreateHorizontalRow(Transform parent, float height)
        {
            var row = AFUiTheme.CreateRect(parent, "Row");
            row.gameObject.AddComponent<LayoutElement>().minHeight = height;
            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            return row;
        }

        private void CreateLeftTextBlock(Transform row, string title, string sub)
        {
            var col = AFUiTheme.CreateRect(row, "Info");
            col.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var vlg = col.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 2f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            AFUiTheme.CreateText(col, "Title", title, 15f, true, AFUiTheme.TextPrimary);
            AFUiTheme.CreateText(col, "Sub", sub, 13f, false, AFUiTheme.TextSecondary);
        }

        private void AddSectionTitle(string text)
        {
            var t = AFUiTheme.CreateText(_contentRoot, "SectionHeader", text, 16f, true, AFUiTheme.TextGold);
            t.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
        }

        private void AddHeader(Transform parent, string text, Color col)
        {
            var t = AFUiTheme.CreateText(parent, "Header", text, 16f, true, col);
            t.gameObject.AddComponent<LayoutElement>().minHeight = 24f;
        }

        private void AddSubtext(Transform parent, string text, Color col)
        {
            var t = AFUiTheme.CreateText(parent, "Subtext", text, 13.5f, false, col);
            t.gameObject.AddComponent<LayoutElement>().minHeight = 22f;
        }

        private static string FormatIngredients(List<RecipeIngredient> list, GameSessionState session)
        {
            if (list == null || list.Count == 0) return LocalizationManager.CurrentLanguage == GameLanguage.English ? "Free starter" : "Miễn phí mặc định";
            var sb = new StringBuilder();
            for (int i = 0; i < list.Count; i++)
            {
                if (i > 0) sb.Append(" • ");
                int have = session != null ? session.GetInventoryQuantity(list[i].ItemId) : 0;
                sb.Append($"{LocalizationManager.GetItemName(list[i].ItemId)} {have}/{list[i].Quantity}");
            }
            return sb.ToString();
        }

        private static string FormatMutationFlags(FishMutationFlags m)
        {
            return $"{((m & FishMutationFlags.Giant) != 0 ? "K" : "-")}{((m & FishMutationFlags.Crystal) != 0 ? "P" : "-")}{((m & FishMutationFlags.Moonlit) != 0 ? "T" : "-")}{((m & FishMutationFlags.Golden) != 0 ? "V" : "-")}";
        }

        private static string FormatMutationLabels(FishMutationFlags m)
        {
            if (m == FishMutationFlags.None) return LocalizationManager.CurrentLanguage == GameLanguage.English ? "Normal" : "Thường";
            var parts = new List<string>();
            if ((m & FishMutationFlags.Giant) != 0) parts.Add(LocalizationManager.Get("fishmut.Giant"));
            if ((m & FishMutationFlags.Crystal) != 0) parts.Add(LocalizationManager.Get("fishmut.Crystal"));
            if ((m & FishMutationFlags.Moonlit) != 0) parts.Add(LocalizationManager.Get("fishmut.Moonlit"));
            if ((m & FishMutationFlags.Golden) != 0) parts.Add(LocalizationManager.Get("fishmut.Golden"));
            return string.Join(" + ", parts);
        }
    }
}

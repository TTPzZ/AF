using System;
using System.Collections.Generic;
using System.Text;
using AF.Client.Core;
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
    public class CookingHubModalUI : MonoBehaviour
    {
        public static CookingHubModalUI Instance { get; private set; }

        public enum CookingTab
        {
            Cooking = 0,
            Alchemy = 1,
            FlaskAndBuffs = 2,
            Rank = 3,
            Almanac = 4
        }

        public bool IsOpen { get; private set; }
        public CookingTab ActiveTab { get; private set; } = CookingTab.Cooking;

        private GameObject _modalRoot;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _goldHeaderText;
        private TextMeshProUGUI _closeBtnLabel;
        private TextMeshProUGUI _consumeToggleLabel;
        private Toggle _consumeNowToggle;
        private RectTransform _contentRoot;

        private readonly Dictionary<CookingTab, TextMeshProUGUI> _tabLabels = new Dictionary<CookingTab, TextMeshProUGUI>();
        private readonly Dictionary<CookingTab, Image> _tabBgs = new Dictionary<CookingTab, Image>();
        private AFSlidingTabIndicator _tabSlideIndicator;

        private bool _consumeImmediately = true;
        private bool _isBusy;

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
                GameSessionState.Instance.ProfileUpdated += OnSessionUpdated;
            }
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
            if (GameSessionState.Instance != null)
            {
                GameSessionState.Instance.ProfileUpdated -= OnSessionUpdated;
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

            if (kb.jKey.wasPressedThisFrame)
            {
                if (RpgMenuController.Instance != null && RpgMenuController.Instance.IsOpen) return;
                if (FarmHubModalUI.Instance != null && FarmHubModalUI.Instance.IsOpen) return;
                if (FishingHubModalUI.Instance != null && FishingHubModalUI.Instance.IsOpen) return;
                if (FishingMinigameUI.Instance != null && FishingMinigameUI.Instance.IsOpen) return;
                if (ForgeHubModalUI.Instance != null && ForgeHubModalUI.Instance.IsOpen) return;
                if (ForgeMinigameUI.Instance != null && ForgeMinigameUI.Instance.IsOpen) return;
                if (CookingMinigameUI.Instance != null && CookingMinigameUI.Instance.IsActive) return;
                Toggle();
            }
            else if (IsOpen && kb.escapeKey.wasPressedThisFrame)
            {
                if (CookingMinigameUI.Instance == null || !CookingMinigameUI.Instance.IsActive)
                {
                    Close();
                }
            }
        }

        public void EnsureBuilt()
        {
            var existing = transform.Find("CookingHubModal")?.gameObject;
            if (existing != null)
            {
                _modalRoot = existing;
                BindExistingWidgets();
                int expectedTabs = Enum.GetValues(typeof(CookingTab)).Length;
                if (_contentRoot != null && _tabLabels.Count == expectedTabs) return;
                if (Application.isPlaying) Destroy(_modalRoot);
                else DestroyImmediate(_modalRoot);
            }

            BuildLayout();
        }

        private void BindExistingWidgets()
        {
            var win = _modalRoot.transform.Find("Window");
            if (win == null) return;

            _titleText = win.Find("Header/Title")?.GetComponent<TextMeshProUGUI>();
            _goldHeaderText = win.Find("Header/GoldInfo")?.GetComponent<TextMeshProUGUI>();
            var closeBtn = win.Find("Header/CloseBtn")?.GetComponent<Button>();
            if (closeBtn != null)
            {
                closeBtn.onClick.RemoveAllListeners();
                closeBtn.onClick.AddListener(Close);
                _closeBtnLabel = closeBtn.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
            }

            _consumeNowToggle = win.Find("OptionsBar/ConsumeNowToggle")?.GetComponent<Toggle>();
            _consumeToggleLabel = win.Find("OptionsBar/ConsumeNowToggle/Label")?.GetComponent<TextMeshProUGUI>();
            if (_consumeNowToggle != null)
            {
                _consumeNowToggle.onValueChanged.RemoveAllListeners();
                _consumeNowToggle.isOn = _consumeImmediately;
                _consumeNowToggle.onValueChanged.AddListener(v => _consumeImmediately = v);
            }

            _tabLabels.Clear();
            _tabBgs.Clear();
            var tabBar = win.Find("TabBar");
            if (tabBar != null)
            {
                var tabs = (CookingTab[])Enum.GetValues(typeof(CookingTab));
                for (int i = 0; i < tabs.Length; i++)
                {
                    var t = tabs[i];
                    var btnTr = tabBar.Find($"Tab_{t}");
                    if (btnTr == null) continue;
                    var btn = btnTr.GetComponent<Button>();
                    var bg = btnTr.GetComponent<Image>();
                    var lbl = btnTr.Find("Label")?.GetComponent<TextMeshProUGUI>();
                    if (btn != null && bg != null && lbl != null)
                    {
                        var captured = t;
                        btn.onClick.RemoveAllListeners();
                        btn.onClick.AddListener(() => { AudioSettingsManager.PlayClick(); SwitchTab(captured); });
                        _tabLabels[captured] = lbl;
                        _tabBgs[captured] = bg;
                    }
                }
            }

            _contentRoot = win.Find("BodyScroll/Viewport/Content") as RectTransform;
        }

        private void BuildLayout()
        {
            var overlay = AFUiTheme.CreatePanel(transform, "CookingHubModal", new Color(0f, 0f, 0f, 0.58f), false);
            AFUiTheme.Stretch(overlay);
            _modalRoot = overlay.gameObject;

            var window = AFUiTheme.CreatePanel(overlay, "Window", AFUiTheme.PanelBackground, true, AFUiTheme.BorderGold);
            window.anchorMin = new Vector2(0.08f, 0.06f);
            window.anchorMax = new Vector2(0.92f, 0.94f);
            window.offsetMin = Vector2.zero;
            window.offsetMax = Vector2.zero;

            var vlg = window.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(16, 16, 14, 14);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var header = AFUiTheme.CreatePanel(window, "Header", AFUiTheme.HeaderBackground, true, AFUiTheme.BorderSubtle);
            header.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;
            var hHlg = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            hHlg.padding = new RectOffset(12, 12, 6, 6);
            hHlg.spacing = 10f;
            hHlg.childControlWidth = true;
            hHlg.childControlHeight = true;
            hHlg.childForceExpandWidth = false;

            _titleText = AFUiTheme.CreateText(header, "Title", "CULINARY & ALCHEMY 2.0", 19f, true, AFUiTheme.TextGold);
            _titleText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            _goldHeaderText = AFUiTheme.CreateText(header, "GoldInfo", string.Empty, 14f, true, AFUiTheme.TextPrimary, TextAlignmentOptions.MidlineRight);
            _goldHeaderText.gameObject.AddComponent<LayoutElement>().minWidth = 260f;

            var (_, closeLbl, _) = AFUiTheme.CreateButton(header, "CloseBtn", "Close", AFUiTheme.ButtonDanger, Close, width: 96f, height: 32f, fontSize: 14f);
            _closeBtnLabel = closeLbl;

            var optBar = AFUiTheme.CreatePanel(window, "OptionsBar", AFUiTheme.CardBackground, true, AFUiTheme.BorderSubtle);
            optBar.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
            var optHlg = optBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            optHlg.padding = new RectOffset(10, 10, 4, 4);
            optHlg.spacing = 8f;
            optHlg.childControlWidth = true;
            optHlg.childControlHeight = true;
            optHlg.childForceExpandWidth = true;

            (_consumeNowToggle, _consumeToggleLabel) = AFUiTheme.CreateToggle(optBar, "ConsumeNowToggle", "Auto-consume", _consumeImmediately, v => _consumeImmediately = v);

            var tabBar = AFUiTheme.CreateRect(window, "TabBar");
            tabBar.gameObject.AddComponent<LayoutElement>().preferredHeight = 38f;
            var tabHlg = tabBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabHlg.spacing = 8f;
            tabHlg.childControlWidth = true;
            tabHlg.childControlHeight = true;
            tabHlg.childForceExpandWidth = true;
            tabHlg.childForceExpandHeight = true;

            var tabs = (CookingTab[])Enum.GetValues(typeof(CookingTab));
            for (int i = 0; i < tabs.Length; i++)
            {
                var t = tabs[i];
                var (_, lbl, bg) = AFUiTheme.CreateButton(tabBar, $"Tab_{t}", t.ToString(), AFUiTheme.ButtonDefault, () =>
                {
                    AudioSettingsManager.PlayClick();
                    SwitchTab(t);
                }, height: 36f, fontSize: 14f);
                _tabLabels[t] = lbl;
                _tabBgs[t] = bg;
            }

            var (scroll, content) = AFUiTheme.CreateScrollView(window, "BodyScroll");
            scroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            _contentRoot = content;

            _modalRoot.SetActive(false);
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open(ActiveTab);
        }

        public void Open(CookingTab tab = CookingTab.Cooking)
        {
            EnsureBuilt();
            IsOpen = true;
            ActiveTab = tab;
            _modalRoot.SetActive(true);
            _modalRoot.transform.SetAsLastSibling();
            AudioSettingsManager.PlayClick();
            RefreshAll();
        }

        public void Close()
        {
            IsOpen = false;
            if (_modalRoot != null) _modalRoot.SetActive(false);
            AudioSettingsManager.PlayClick();
        }

        public void SwitchTab(CookingTab tab)
        {
            ActiveTab = tab;
            RefreshAll();
        }

        private void EnsureAndMoveTabIndicator()
        {
            if (_modalRoot == null) return;
            if (_tabSlideIndicator == null)
            {
                var win = _modalRoot.transform.Find("Window") as RectTransform;
                var tabBar = _modalRoot.transform.Find("Window/TabBar") as RectTransform;
                if (win != null && tabBar != null)
                {
                    _tabSlideIndicator = AFUiTheme.CreateSlidingTabIndicator(tabBar, win, "SlidingTabPill");
                    _tabSlideIndicator.PillRect.SetSiblingIndex(tabBar.GetSiblingIndex());
                }
            }
            if (_tabSlideIndicator != null && _tabBgs.TryGetValue(ActiveTab, out var activeImg) && activeImg != null)
            {
                _tabSlideIndicator.SetTarget(activeImg.rectTransform);
            }
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            if (IsOpen) RefreshAll();
        }

        private void OnSessionUpdated()
        {
            if (IsOpen) RefreshAll();
        }

        private void RefreshAll()
        {
            EnsureBuilt();
            var session = GameSessionState.Instance;
            if (session == null) return;
            var progress = session.EnsureOfflineCookingAlchemyProgress();

            if (_titleText != null) _titleText.text = LocalizationManager.Get("ui.cook_hub_title");
            if (_closeBtnLabel != null) _closeBtnLabel.text = LocalizationManager.Get("ui.close");
            if (_consumeToggleLabel != null) _consumeToggleLabel.text = LocalizationManager.Get("ui.cook_consume_now_toggle");
            if (_goldHeaderText != null)
            {
                string rankName = LocalizationManager.Get($"cookrank.{progress.Rank}");
                _goldHeaderText.text = $"{rankName}  •  {LocalizationManager.Get("ui.gold")}: {session.Profile?.Gold ?? 0}";
            }

            foreach (var kvp in _tabLabels)
            {
                string key = kvp.Key switch
                {
                    CookingTab.Cooking => "ui.cook_tab_cooking",
                    CookingTab.Alchemy => "ui.cook_tab_alchemy",
                    CookingTab.FlaskAndBuffs => "ui.cook_tab_flask",
                    CookingTab.Rank => "ui.cook_tab_rank",
                    CookingTab.Almanac => "ui.cook_tab_almanac",
                    _ => "ui.cook_tab_cooking"
                };
                if (kvp.Value != null) kvp.Value.text = LocalizationManager.Get(key);
            }
            foreach (var kvp in _tabBgs)
            {
                if (kvp.Value != null)
                {
                    kvp.Value.color = kvp.Key == ActiveTab
                        ? new Color(0.95f, 0.78f, 0.35f, 0.24f)
                        : new Color(0.14f, 0.20f, 0.30f, 0.42f);
                }
            }
            EnsureAndMoveTabIndicator();

            if (_contentRoot == null) return;
            AFUiTheme.ClearChildren(_contentRoot);

            switch (ActiveTab)
            {
                case CookingTab.Cooking:
                    BuildRecipesTab(isAlchemy: false, session, progress);
                    break;
                case CookingTab.Alchemy:
                    BuildRecipesTab(isAlchemy: true, session, progress);
                    break;
                case CookingTab.FlaskAndBuffs:
                    BuildFlaskAndBuffsTab(session, progress);
                    break;
                case CookingTab.Rank:
                    BuildRankTab(session, progress);
                    break;
                case CookingTab.Almanac:
                    BuildAlmanacTab(session, progress);
                    break;
            }
        }

        private void BuildRecipesTab(bool isAlchemy, GameSessionState session, CookingAlchemyProgressDto progress)
        {
            int cookLv = session.GetProfessionLevel(ProfessionType.CookingAlchemy);

            foreach (var kvp in GameCatalog.Recipes)
            {
                var r = kvp.Value;
                if (r.Profession != ProfessionType.CookingAlchemy) continue;
                if (!GameCatalog.Items.TryGetValue(r.OutputItemId, out var outItem)) continue;

                bool recipeIsElixir = outItem.Category == ItemCategory.Elixir;
                if (isAlchemy != recipeIsElixir) continue;

                int reqRank = CookingAlchemyMath.GetRequiredCookingRankForRecipe(r.Id);
                bool rankOk = progress.Rank >= reqRank;
                bool lvOk = cookLv >= r.RequiredLevel;
                bool hasMats = HasIngredientsForRecipe(session, r);
                int craftedCount = CookingAlchemyMath.GetRecipeCraftCount(progress, r.Id);
                bool quickOk = CookingAlchemyMath.CanQuickCraft(progress, r.Id);

                var card = CreateCard();
                var hlg = card.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(12, 12, 8, 8);
                hlg.spacing = 10f;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;

                var infoCol = AFUiTheme.CreateRect(card, "InfoCol");
                infoCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                var colVlg = infoCol.gameObject.AddComponent<VerticalLayoutGroup>();
                colVlg.spacing = 3f;
                colVlg.childControlWidth = true;
                colVlg.childControlHeight = true;
                colVlg.childForceExpandWidth = true;

                string badge = recipeIsElixir && GameCatalog.Elixirs.TryGetValue(outItem.Id, out var edef)
                    ? $" [{LocalizationManager.Get(CookingAlchemyMath.IsCombatElixir(edef.EffectKind) ? "ui.cook_elixir_combat_badge" : "ui.cook_elixir_lifeskill_badge")}]"
                    : string.Empty;

                string title = $"{LocalizationManager.GetRecipeName(r.Id)}{badge}  (x{r.OutputQuantity})  •  Hạng {reqRank} • Cấp {r.RequiredLevel}";
                var titleLbl = AFUiTheme.CreateText(infoCol, "Title", title, 15f, true, (rankOk && lvOk) ? AFUiTheme.TextGold : AFUiTheme.TextSecondary);
                titleLbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

                var sb = new StringBuilder();
                sb.Append(LocalizationManager.Get("ui.ingredients")).Append(": ");
                for (int i = 0; i < r.Ingredients.Count; i++)
                {
                    if (i > 0) sb.Append(" • ");
                    var ing = r.Ingredients[i];
                    int owned = GetOwnedCropAware(session, ing.ItemId);
                    sb.Append($"{LocalizationManager.GetItemName(ing.ItemId)} ({owned}/{ing.Quantity})");
                }
                if (recipeIsElixir || outItem.Category == ItemCategory.Consumable)
                {
                    sb.Append($"  |  {LocalizationManager.GetItemName(outItem.Id)}");
                }
                var detailLbl = AFUiTheme.CreateText(infoCol, "Detail", sb.ToString(), 13f, false, AFUiTheme.TextPrimary);
                detailLbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

                var capturedId = r.Id;
                bool canCraftNow = rankOk && lvOk && hasMats && !_isBusy;
                var (mgBtn, _, _) = AFUiTheme.CreateButton(
                    card,
                    "CraftMinigameBtn",
                    LocalizationManager.Get("ui.cook_craft_minigame"),
                    canCraftNow ? AFUiTheme.ButtonActive : AFUiTheme.ButtonDefault,
                    () => StartMinigameCraft(capturedId),
                    width: 175f,
                    height: 36f,
                    fontSize: 13f);
                mgBtn.interactable = canCraftNow;

                string quickLabel = quickOk
                    ? LocalizationManager.Get("ui.cook_quick_craft")
                    : LocalizationManager.Format("ui.cook_quick_locked", craftedCount);
                var (qBtn, _, _) = AFUiTheme.CreateButton(
                    card,
                    "QuickCraftBtn",
                    quickLabel,
                    (canCraftNow && quickOk) ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonDefault,
                    () => _ = ExecuteCraftV2Async(capturedId, 0.5f, useQuickCraft: true),
                    width: 215f,
                    height: 36f,
                    fontSize: 12.5f);
                qBtn.interactable = canCraftNow && quickOk;
            }
        }

        private void BuildFlaskAndBuffsTab(GameSessionState session, CookingAlchemyProgressDto progress)
        {
            var flaskProfile = session.GetFlaskProfile();
            var flaskCard = CreateCard();
            var fv = flaskCard.gameObject.AddComponent<VerticalLayoutGroup>();
            fv.padding = new RectOffset(14, 14, 12, 12);
            fv.spacing = 8f;
            fv.childControlWidth = true;
            fv.childControlHeight = true;
            fv.childForceExpandWidth = true;

            var fHeader = AFUiTheme.CreateText(
                flaskCard,
                "FlaskHeader",
                LocalizationManager.Format("ui.cook_flask_current", progress.FlaskTier, flaskProfile.MaxCharges, flaskProfile.HealAmount, flaskProfile.StaminaRestore),
                16f,
                true,
                AFUiTheme.TextGold);
            fHeader.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

            if (progress.FlaskTier < CookingAlchemyMath.MaxFlaskTier && GameCatalog.FlaskUpgrades.TryGetValue(progress.FlaskTier + 1, out var nextTier))
            {
                var sb = new StringBuilder();
                sb.Append($"Hạng {nextTier.RequiredCookingRank} • +{nextTier.MaxCharges} bình • +{nextTier.HealAmount} HP");
                if (nextTier.StaminaRestore > 0) sb.Append($" / +{nextTier.StaminaRestore} TL");
                sb.Append("  |  ");
                for (int i = 0; i < nextTier.Ingredients.Count; i++)
                {
                    if (i > 0) sb.Append(" • ");
                    var ing = nextTier.Ingredients[i];
                    sb.Append($"{LocalizationManager.GetItemName(ing.ItemId)} ({session.GetInventoryQuantity(ing.ItemId)}/{ing.Quantity})");
                }
                var reqLbl = AFUiTheme.CreateText(flaskCard, "FlaskReq", sb.ToString(), 13.5f, false, AFUiTheme.TextPrimary);
                reqLbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

                bool canUp = progress.Rank >= nextTier.RequiredCookingRank && (session.Profile?.Gold ?? 0) >= nextTier.GoldCost && !_isBusy;
                for (int i = 0; i < nextTier.Ingredients.Count && canUp; i++)
                {
                    if (session.GetInventoryQuantity(nextTier.Ingredients[i].ItemId) < nextTier.Ingredients[i].Quantity) canUp = false;
                }
                var (upBtn, _, _) = AFUiTheme.CreateButton(
                    flaskCard,
                    "UpgradeFlaskBtn",
                    LocalizationManager.Format("ui.cook_flask_upgrade_btn", nextTier.Tier, nextTier.GoldCost),
                    canUp ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonDefault,
                    () => _ = ExecuteUpgradeFlaskAsync(),
                    height: 36f,
                    fontSize: 14f);
                upBtn.interactable = canUp;
            }
            else
            {
                var maxLbl = AFUiTheme.CreateText(flaskCard, "FlaskMax", LocalizationManager.Get("ui.cook_flask_max"), 14f, true, AFUiTheme.TextSuccess);
                maxLbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
            }

            // Active Dual Buffs card
            var buffCard = CreateCard();
            var bv = buffCard.gameObject.AddComponent<VerticalLayoutGroup>();
            bv.padding = new RectOffset(14, 14, 10, 10);
            bv.spacing = 6f;
            bv.childControlWidth = true;
            bv.childControlHeight = true;
            bv.childForceExpandWidth = true;

            var foodBuff = session.Profile?.ActiveBuff;
            string foodLine = (foodBuff != null && !string.IsNullOrEmpty(foodBuff.SourceItemId) && foodBuff.ExpiresAtUtc > DateTime.UtcNow)
                ? LocalizationManager.Format("ui.buff_active", $"{LocalizationManager.GetItemName(foodBuff.SourceItemId)} [{LocalizationManager.Get($"ui.cook_quality_{foodBuff.Quality}")}]", FormatRemaining(foodBuff.ExpiresAtUtc))
                : LocalizationManager.Get("ui.buff_none");
            var fBuffLbl = AFUiTheme.CreateText(buffCard, "ActiveFoodLbl", foodLine, 14f, true, (foodBuff != null && foodBuff.ExpiresAtUtc > DateTime.UtcNow) ? AFUiTheme.TextSuccess : AFUiTheme.TextSecondary);
            fBuffLbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            var elixir = session.GetActiveElixir();
            string elixirLine = elixir != null
                ? LocalizationManager.Format("ui.cook_elixir_active", LocalizationManager.GetItemName(elixir.SourceItemId), LocalizationManager.Get($"ui.cook_quality_{elixir.Quality}"), FormatRemaining(elixir.ExpiresAtUtc))
                : LocalizationManager.Get("ui.cook_elixir_none");
            var eBuffLbl = AFUiTheme.CreateText(buffCard, "ActiveElixirLbl", elixirLine, 14f, true, elixir != null ? AFUiTheme.TextGold : AFUiTheme.TextSecondary);
            eBuffLbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            // Consumables in Bag (Quick-Consume)
            var inv = session.Profile?.Inventory;
            if (inv != null)
            {
                for (int i = 0; i < inv.Count; i++)
                {
                    var stack = inv[i];
                    if (stack == null || stack.Quantity <= 0) continue;
                    if (!GameCatalog.Items.TryGetValue(stack.ItemId, out var def)) continue;
                    if (def.Category != ItemCategory.Consumable && def.Category != ItemCategory.Elixir) continue;

                    var row = CreateCard();
                    var rHlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                    rHlg.padding = new RectOffset(12, 12, 8, 8);
                    rHlg.spacing = 10f;
                    rHlg.childControlWidth = true;
                    rHlg.childControlHeight = true;
                    rHlg.childForceExpandWidth = false;

                    int mCount = CookingAlchemyMath.GetQualityReserveCount(progress, stack.ItemId, CookingQuality.Masterpiece);
                    int dCount = CookingAlchemyMath.GetQualityReserveCount(progress, stack.ItemId, CookingQuality.Delicious);
                    string qHint = (mCount > 0 || dCount > 0) ? $"  (Tuyệt Phẩm: {mCount}, Ngon: {dCount})" : string.Empty;
                    var itemLbl = AFUiTheme.CreateText(row, "ItemLbl", $"{LocalizationManager.GetItemName(stack.ItemId)} x{stack.Quantity}{qHint}", 14f, true, AFUiTheme.TextPrimary);
                    itemLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                    var capturedItemId = stack.ItemId;
                    var (cBtn, _, _) = AFUiTheme.CreateButton(
                        row,
                        "ConsumeBtn",
                        LocalizationManager.Format("ui.cook_consume_btn", stack.Quantity),
                        AFUiTheme.ButtonActive,
                        () => _ = ExecuteConsumeAsync(capturedItemId),
                        width: 170f,
                        height: 34f,
                        fontSize: 13f);
                    cBtn.interactable = !_isBusy;
                }
            }
        }

        private void BuildRankTab(GameSessionState session, CookingAlchemyProgressDto progress)
        {
            int cookLv = session.GetProfessionLevel(ProfessionType.CookingAlchemy);
            var card = CreateCard();
            var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 12, 12);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;

            var hdr = AFUiTheme.CreateText(
                card,
                "RankHdr",
                LocalizationManager.Format("ui.cook_rank_header", LocalizationManager.Get($"cookrank.{progress.Rank}"), progress.TotalCraftedCount, progress.MasterpieceCount, progress.FlaskTier),
                15.5f,
                true,
                AFUiTheme.TextGold);
            hdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

            if (progress.Rank < CookingAlchemyMath.MaxCookingRank)
            {
                var req = CookingAlchemyMath.GetRankRequirement(progress.Rank + 1);
                var reqTxt = AFUiTheme.CreateText(
                    card,
                    "RankReq",
                    LocalizationManager.Format("ui.cook_rank_req", req.TargetRank, cookLv, req.RequiredLevel, progress.TotalCraftedCount, req.RequiredCraftedCount, progress.MasterpieceCount, req.RequiredMasterpieceCount, req.GoldCost, req.GoldReward),
                    14f,
                    false,
                    AFUiTheme.TextPrimary);
                reqTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

                bool canUp = CookingAlchemyMath.CanRankUp(progress, cookLv, session.Profile?.Gold ?? 0) && !_isBusy;
                var (btn, _, _) = AFUiTheme.CreateButton(
                    card,
                    "RankUpBtn",
                    LocalizationManager.Format("ui.cook_rank_up_btn", req.TargetRank, req.GoldReward),
                    canUp ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonDefault,
                    () => _ = ExecuteRankUpAsync(),
                    height: 38f,
                    fontSize: 15f);
                btn.interactable = canUp;
            }
        }

        private void BuildAlmanacTab(GameSessionState session, CookingAlchemyProgressDto progress)
        {
            bool hasPassive = CookingAlchemyMath.HasAlmanacDurationPassive(progress);
            var hdrCard = CreateCard();
            var hv = hdrCard.gameObject.AddComponent<VerticalLayoutGroup>();
            hv.padding = new RectOffset(14, 14, 10, 10);
            hv.spacing = 8f;
            hv.childControlWidth = true;
            hv.childControlHeight = true;
            hv.childForceExpandWidth = true;

            var hdr = AFUiTheme.CreateText(
                hdrCard,
                "AlmanacHdr",
                LocalizationManager.Format("ui.cook_almanac_header", progress.DiscoveredRecipeIds.Count, GameCatalog.CulinaryAlmanac.Count, hasPassive ? "✓" : "✗"),
                15f,
                true,
                AFUiTheme.TextGold);
            hdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;

            var msRow = AFUiTheme.CreateRect(hdrCard, "MilestonesRow");
            msRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
            var msHlg = msRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            msHlg.spacing = 8f;
            msHlg.childControlWidth = true;
            msHlg.childControlHeight = true;
            msHlg.childForceExpandWidth = true;

            for (int m = 1; m <= 3; m++)
            {
                var def = CookingAlchemyMath.GetAlmanacMilestone(m);
                bool claimed = progress.ClaimedAlmanacMilestones.Contains(m);
                bool eligible = !claimed && progress.DiscoveredRecipeIds.Count >= def.RequiredDiscovered && !_isBusy;
                int capturedM = m;
                string lbl = claimed
                    ? $"Mốc {m} ✓"
                    : $"{LocalizationManager.Format("ui.cook_almanac_claim", m, progress.DiscoveredRecipeIds.Count, def.RequiredDiscovered)} (+{def.GoldReward}g)";
                var (btn, _, _) = AFUiTheme.CreateButton(
                    msRow,
                    $"AlmanacClaimBtn_{m}",
                    lbl,
                    eligible ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonDefault,
                    () => _ = ExecuteClaimAlmanacAsync(capturedM),
                    height: 34f,
                    fontSize: 12.5f);
                btn.interactable = eligible;
            }

            for (int i = 0; i < GameCatalog.CulinaryAlmanac.Count; i++)
            {
                var entry = GameCatalog.CulinaryAlmanac[i];
                bool disc = progress.DiscoveredRecipeIds.Contains(entry.RecipeId);
                int count = CookingAlchemyMath.GetRecipeCraftCount(progress, entry.RecipeId);

                var row = CreateCard();
                var rh = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                rh.padding = new RectOffset(12, 12, 6, 6);
                rh.spacing = 10f;
                rh.childControlWidth = true;
                rh.childControlHeight = true;
                rh.childForceExpandWidth = false;

                string name = LocalizationManager.GetRecipeName(entry.RecipeId);
                string kindTag = entry.IsElixir ? LocalizationManager.Get("ui.cook_tab_alchemy") : LocalizationManager.Get("ui.cook_tab_cooking");
                var lbl = AFUiTheme.CreateText(row, "EntryLbl", $"{(disc ? "✓" : "○")} {name} [{kindTag}] • Hạng {entry.RequiredCookingRank} • Đã chế: {count}", 14f, disc, disc ? AFUiTheme.TextSuccess : AFUiTheme.TextSecondary);
                lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            }
        }

        private RectTransform CreateCard()
        {
            return AFUiTheme.CreatePanel(_contentRoot, "Card", AFUiTheme.CardBackground, true, AFUiTheme.BorderSubtle);
        }

        private static int GetOwnedCropAware(GameSessionState session, string itemId)
        {
            int total = session.GetInventoryQuantity(itemId);
            if (GameCatalog.Items.TryGetValue(itemId, out var def) && def.Category == ItemCategory.Crop && def.CropQuality == CropQuality.Normal)
            {
                total += session.GetInventoryQuantity(itemId + "_silver") + session.GetInventoryQuantity(itemId + "_gold");
            }
            return total;
        }

        private static bool HasIngredientsForRecipe(GameSessionState session, RecipeDefinition recipe)
        {
            for (int i = 0; i < recipe.Ingredients.Count; i++)
            {
                if (GetOwnedCropAware(session, recipe.Ingredients[i].ItemId) < recipe.Ingredients[i].Quantity) return false;
            }
            return true;
        }

        private static string FormatRemaining(DateTime expiresAtUtc)
        {
            var rem = expiresAtUtc - DateTime.UtcNow;
            int mins = Mathf.Max(0, (int)rem.TotalMinutes);
            int secs = Mathf.Max(0, rem.Seconds);
            return $"{mins:00}:{secs:00}";
        }

        private void StartMinigameCraft(string recipeId)
        {
            AudioSettingsManager.PlayClick();
            if (CookingMinigameUI.Instance != null)
            {
                CookingMinigameUI.Instance.BeginSession(3, acc => _ = ExecuteCraftV2Async(recipeId, acc, useQuickCraft: false));
            }
            else
            {
                _ = ExecuteCraftV2Async(recipeId, 0.90f, useQuickCraft: false);
            }
        }

        private async System.Threading.Tasks.Task ExecuteCraftV2Async(string recipeId, float timingAcc, bool useQuickCraft)
        {
            if (_isBusy) return;
            _isBusy = true;
            try
            {
                var res = await GameSessionState.Instance.CraftCookingV2Async(new CookCraftV2Request
                {
                    RecipeId = recipeId,
                    TimingAccuracy = timingAcc,
                    UseQuickCraft = useQuickCraft,
                    ConsumeImmediately = _consumeImmediately
                });
                if (res.Success && res.Data != null)
                {
                    string qLabel = LocalizationManager.Get($"ui.cook_quality_{res.Data.Quality}");
                    string itemName = LocalizationManager.GetItemName(res.Data.OutputItemId);
                    bool activated = res.Data.ActiveBuff != null || res.Data.ActiveElixir != null;
                    string msg = (_consumeImmediately && activated)
                        ? LocalizationManager.Format("status.COOK_V2_ACTIVATED", itemName, qLabel)
                        : LocalizationManager.Format("status.COOK_V2_STORED", itemName, res.Data.OutputQuantity, qLabel);
                    GameSessionState.Instance.SetStatus(msg);
                    GameSessionState.Instance.PushToast(msg);
                    if (res.Data.Quality == CookingQuality.Masterpiece) AudioSettingsManager.PlayMasterpieceChime();
                    else AudioSettingsManager.PlayCraftSuccess();
                }
                else
                {
                    GameSessionState.Instance.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
                }
            }
            finally
            {
                _isBusy = false;
                if (IsOpen) RefreshAll();
            }
        }

        private async System.Threading.Tasks.Task ExecuteConsumeAsync(string itemId)
        {
            if (_isBusy) return;
            _isBusy = true;
            try
            {
                var res = await GameSessionState.Instance.ConsumeConsumableAsync(itemId);
                if (res.Success && res.Data != null)
                {
                    string msg = LocalizationManager.Format("status.CONSUMABLE_USED", LocalizationManager.GetItemName(res.Data.ConsumedItemId), LocalizationManager.Get($"ui.cook_quality_{res.Data.Quality}"));
                    GameSessionState.Instance.SetStatus(msg);
                    GameSessionState.Instance.PushToast(msg);
                    AudioSettingsManager.PlayPotionBrewComplete();
                }
                else
                {
                    GameSessionState.Instance.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
                }
            }
            finally
            {
                _isBusy = false;
                if (IsOpen) RefreshAll();
            }
        }

        private async System.Threading.Tasks.Task ExecuteUpgradeFlaskAsync()
        {
            if (_isBusy) return;
            _isBusy = true;
            try
            {
                var res = await GameSessionState.Instance.UpgradeFlaskAsync();
                if (res.Success && res.Data != null)
                {
                    var d = res.Data;
                    string msg = LocalizationManager.Format("status.FLASK_UPGRADED", d.NewFlaskTier, d.MaxCharges, d.HealAmount, d.StaminaRestore);
                    GameSessionState.Instance.SetStatus(msg);
                    GameSessionState.Instance.PushToast(msg);
                    AudioSettingsManager.PlayGreatSuccessFanfare();
                }
                else
                {
                    GameSessionState.Instance.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
                }
            }
            finally
            {
                _isBusy = false;
                if (IsOpen) RefreshAll();
            }
        }

        private async System.Threading.Tasks.Task ExecuteRankUpAsync()
        {
            if (_isBusy) return;
            _isBusy = true;
            try
            {
                var res = await GameSessionState.Instance.RankUpCookingAsync();
                if (res.Success && res.Data != null)
                {
                    string msg = LocalizationManager.Format("status.COOK_RANK_UP", LocalizationManager.Get($"cookrank.{res.Data.NewRank}"), res.Data.GoldReward);
                    GameSessionState.Instance.SetStatus(msg);
                    GameSessionState.Instance.PushToast(msg);
                    AudioSettingsManager.PlayRankUpFanfare();
                }
                else
                {
                    GameSessionState.Instance.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
                }
            }
            finally
            {
                _isBusy = false;
                if (IsOpen) RefreshAll();
            }
        }

        private async System.Threading.Tasks.Task ExecuteClaimAlmanacAsync(int milestone)
        {
            if (_isBusy) return;
            _isBusy = true;
            try
            {
                var res = await GameSessionState.Instance.ClaimCulinaryAlmanacAsync(milestone);
                if (res.Success && res.Data != null)
                {
                    string msg = LocalizationManager.Format("status.CULINARY_ALMANAC_CLAIMED", res.Data.Milestone, res.Data.GoldReward);
                    GameSessionState.Instance.SetStatus(msg);
                    GameSessionState.Instance.PushToast(msg);
                    AudioSettingsManager.PlayGoldCoin();
                }
                else
                {
                    GameSessionState.Instance.SetStatus(res.Error?.Message ?? LocalizationManager.GetErrorMessage(res.Error?.Code));
                }
            }
            finally
            {
                _isBusy = false;
                if (IsOpen) RefreshAll();
            }
        }
    }
}

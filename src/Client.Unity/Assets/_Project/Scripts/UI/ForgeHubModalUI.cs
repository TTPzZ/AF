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
    public enum ForgeHubTab
    {
        BlankForge = 0,
        EnhanceAndRepair = 1,
        GemsAndGeodes = 2,
        MiningAndPickaxes = 3,
        MineralAlmanac = 4
    }

    public class ForgeHubModalUI : MonoBehaviour
    {
        public static ForgeHubModalUI Instance { get; private set; }

        public bool IsOpen { get; private set; }
        public ForgeHubTab ActiveTab { get; private set; } = ForgeHubTab.BlankForge;

        private GameObject _modalRoot;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _goldHeaderText;
        private TextMeshProUGUI _closeBtnLabel;
        private RectTransform _contentRoot;

        private string _selectedBlankRuneId = string.Empty;
        private bool _useProtectionCharm;
        private Guid _selectedGemTargetEquipId = Guid.Empty;

        private readonly Dictionary<ForgeHubTab, Image> _tabBgs = new Dictionary<ForgeHubTab, Image>();
        private readonly Dictionary<ForgeHubTab, TextMeshProUGUI> _tabLabels = new Dictionary<ForgeHubTab, TextMeshProUGUI>();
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

            if (kb.hKey.wasPressedThisFrame)
            {
                if (RpgMenuController.Instance != null && RpgMenuController.Instance.IsOpen) return;
                if (FarmHubModalUI.Instance != null && FarmHubModalUI.Instance.IsOpen) return;
                if (FishingHubModalUI.Instance != null && FishingHubModalUI.Instance.IsOpen) return;
                if (FishingMinigameUI.Instance != null && FishingMinigameUI.Instance.IsOpen) return;
                if (ForgeMinigameUI.Instance != null && ForgeMinigameUI.Instance.IsOpen) return;
                if (CookingHubModalUI.Instance != null && CookingHubModalUI.Instance.IsOpen) return;
                if (CookingMinigameUI.Instance != null && CookingMinigameUI.Instance.IsActive) return;
                Toggle();
            }
            else if (IsOpen && kb.escapeKey.wasPressedThisFrame)
            {
                if (ForgeMinigameUI.Instance == null || !ForgeMinigameUI.Instance.IsOpen)
                {
                    Close();
                }
            }
        }

        public void EnsureBuilt()
        {
            var existing = transform.Find("ForgeHubModal")?.gameObject;
            if (existing != null)
            {
                _modalRoot = existing;
                BindExistingWidgets();
                int expectedTabs = Enum.GetValues(typeof(ForgeHubTab)).Length;
                if (_contentRoot != null && _tabLabels.Count == expectedTabs) return;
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
            foreach (ForgeHubTab tab in Enum.GetValues(typeof(ForgeHubTab)))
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
            var overlay = AFUiTheme.CreatePanel(transform, "ForgeHubModal", new Color(0f, 0f, 0f, 0.58f), false);
            AFUiTheme.Stretch(overlay);
            _modalRoot = overlay.gameObject;

            var win = AFUiTheme.CreatePanel(overlay, "Window", AFUiTheme.PanelBackground, true, AFUiTheme.BorderGold);
            win.anchorMin = new Vector2(0.07f, 0.07f);
            win.anchorMax = new Vector2(0.93f, 0.93f);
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

            _titleText = AFUiTheme.CreateText(headerRow, "Title", "FORGE & MINE HUB", 20f, true, AFUiTheme.TextGold);
            _titleText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            _goldHeaderText = AFUiTheme.CreateText(headerRow, "GoldLabel", "0 Gold", 16f, true, AFUiTheme.TextWarning, TextAlignmentOptions.MidlineRight);
            _goldHeaderText.gameObject.AddComponent<LayoutElement>().minWidth = 180f;

            var (_, closeLbl, _) = AFUiTheme.CreateButton(headerRow, "CloseBtn", "Close", AFUiTheme.ButtonDanger, Close, width: 100f, height: 32f);
            _closeBtnLabel = closeLbl;

            var tabRow = AFUiTheme.CreateRect(win, "TabRow");
            tabRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 38f;
            var tabHlg = tabRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabHlg.spacing = 6f;
            tabHlg.childControlWidth = true;
            tabHlg.childControlHeight = true;
            tabHlg.childForceExpandWidth = true;

            _tabBgs.Clear();
            _tabLabels.Clear();
            foreach (ForgeHubTab tab in Enum.GetValues(typeof(ForgeHubTab)))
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
            else Open(ActiveTab);
        }

        public void Open(ForgeHubTab tab = ForgeHubTab.BlankForge)
        {
            EnsureBuilt();
            GameSessionState.Instance?.EnsureOfflineMiningBlacksmithProgress();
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

        public void SelectTab(ForgeHubTab tab)
        {
            AudioSettingsManager.PlayClick();
            ActiveTab = tab;
            RefreshContent();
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
            var mbp = session.EnsureOfflineMiningBlacksmithProgress();

            if (_titleText != null) _titleText.text = LocalizationManager.Get("ui.forge_hub_title");
            if (_closeBtnLabel != null) _closeBtnLabel.text = LocalizationManager.Get("ui.close");
            if (_goldHeaderText != null) _goldHeaderText.text = $"{session.Profile?.Gold ?? 0} {LocalizationManager.Get("ui.gold")}";

            UpdateTabLabelsAndColors();
            ClearChildren(_contentRoot);

            switch (ActiveTab)
            {
                case ForgeHubTab.BlankForge:
                    BuildBlankForgeTab(session, mbp);
                    break;
                case ForgeHubTab.EnhanceAndRepair:
                    BuildEnhanceTab(session, mbp);
                    break;
                case ForgeHubTab.GemsAndGeodes:
                    BuildGemsAndGeodesTab(session, mbp);
                    break;
                case ForgeHubTab.MiningAndPickaxes:
                    BuildMiningTab(session, mbp);
                    break;
                case ForgeHubTab.MineralAlmanac:
                    BuildAlmanacTab(session, mbp);
                    break;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_contentRoot);
        }

        private void UpdateTabLabelsAndColors()
        {
            var keys = new Dictionary<ForgeHubTab, string>
            {
                [ForgeHubTab.BlankForge] = "ui.forge_tab_craft",
                [ForgeHubTab.EnhanceAndRepair] = "ui.forge_tab_enhance",
                [ForgeHubTab.GemsAndGeodes] = "ui.forge_tab_gems",
                [ForgeHubTab.MiningAndPickaxes] = "ui.forge_tab_mining",
                [ForgeHubTab.MineralAlmanac] = "ui.forge_tab_almanac"
            };

            foreach (var kv in keys)
            {
                if (_tabLabels.TryGetValue(kv.Key, out var lbl) && lbl != null) lbl.text = LocalizationManager.Get(kv.Value);
                if (_tabBgs.TryGetValue(kv.Key, out var bg) && bg != null)
                {
                    bg.color = kv.Key == ActiveTab
                        ? new Color(0.95f, 0.78f, 0.35f, 0.24f)
                        : new Color(0.14f, 0.20f, 0.30f, 0.42f);
                }
            }
            EnsureAndMoveTabIndicator();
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

        private void BuildBlankForgeTab(GameSessionState session, MiningBlacksmithProgressDto mbp)
        {
            BuildBlacksmithRankCard(mbp);

            // Rune attachment selector for Blank Forging
            var runeCard = CreateCard("BlankRuneCard");
            var runeTitle = AFUiTheme.CreateText(runeCard, "RuneTitle", LocalizationManager.Get("ui.forge_blank_rune_label"), 14f, true, AFUiTheme.TextGold);
            runeTitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            var runeRow = CreateHRow(runeCard, 34f);
            AFUiTheme.CreateButton(
                runeRow,
                "NoRuneBtn",
                LocalizationManager.Get("ui.forge_no_rune"),
                string.IsNullOrEmpty(_selectedBlankRuneId) ? AFUiTheme.ButtonActive : AFUiTheme.ButtonDefault,
                () => { _selectedBlankRuneId = string.Empty; RefreshContent(); },
                height: 32f);

            foreach (var rId in GameCatalog.Runes.Keys)
            {
                int count = session.GetInventoryQuantity(rId);
                string captured = rId;
                bool selected = _selectedBlankRuneId == rId;
                Color bg = selected ? AFUiTheme.ButtonActive : (count > 0 ? AFUiTheme.ButtonDefault : AFUiTheme.ButtonMuted);
                var (btn, _, _) = AFUiTheme.CreateButton(
                    runeRow,
                    "RuneBtn_" + rId,
                    $"{LocalizationManager.GetItemName(rId)} (x{count})",
                    bg,
                    () => { _selectedBlankRuneId = captured; RefreshContent(); },
                    height: 32f);
                btn.interactable = count > 0 || selected;
            }

            if (!string.IsNullOrEmpty(_selectedBlankRuneId) && session.GetInventoryQuantity(_selectedBlankRuneId) <= 0)
            {
                _selectedBlankRuneId = string.Empty;
            }

            int bsLv = session.GetProfessionLevel(ProfessionType.Blacksmithing);
            foreach (var recipe in GameCatalog.Recipes.Values)
            {
                if (recipe.Profession != ProfessionType.Blacksmithing) continue;
                GameCatalog.Items.TryGetValue(recipe.OutputItemId, out var outDef);
                bool unlocked = bsLv >= recipe.RequiredLevel;
                bool canAfford = unlocked;

                var sb = new StringBuilder();
                for (int i = 0; i < recipe.Ingredients.Count; i++)
                {
                    var ing = recipe.Ingredients[i];
                    int have = session.GetInventoryQuantity(ing.ItemId);
                    if (have < ing.Quantity) canAfford = false;
                    if (i > 0) sb.Append(" | ");
                    sb.Append($"{LocalizationManager.GetItemName(ing.ItemId)} {have}/{ing.Quantity}");
                }

                var card = CreateCard("Recipe_" + recipe.Id);
                var row = CreateHRow(card, 38f);
                string titleStr = $"{LocalizationManager.GetRecipeName(recipe.Id)} ({LocalizationManager.Format("ui.level_req", recipe.RequiredLevel)})";
                var info = AFUiTheme.CreateText(row, "Info", $"{titleStr}\n<size=12>{sb}</size>", 14f, true, outDef != null && outDef.IsLegendaryEquipment ? AFUiTheme.TextGold : AFUiTheme.TextPrimary);
                info.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                var capturedRecipe = recipe;
                var (craftBtn, _, _) = AFUiTheme.CreateButton(
                    row,
                    "ForgeBtn",
                    LocalizationManager.Get("ui.forge"),
                    canAfford ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonMuted,
                    () => StartForgeWithMinigame(capturedRecipe),
                    width: 130f,
                    height: 34f);
                craftBtn.interactable = canAfford;
            }
        }

        private void BuildEnhanceTab(GameSessionState session, MiningBlacksmithProgressDto mbp)
        {
            BuildBlacksmithRankCard(mbp);

            // Protection Charm bar
            int charmCount = session.GetInventoryQuantity("charm_forge_protection");
            if (charmCount <= 0) _useProtectionCharm = false;

            var charmCard = CreateCard("CharmCard");
            var charmRow = CreateHRow(charmCard, 36f);
            AFUiTheme.CreateButton(
                charmRow,
                "ToggleCharmBtn",
                (_useProtectionCharm ? "[✓] " : "[ ] ") + LocalizationManager.Format("ui.forge_use_protection", charmCount),
                _useProtectionCharm ? AFUiTheme.ButtonSuccess : (charmCount > 0 ? AFUiTheme.ButtonDefault : AFUiTheme.ButtonMuted),
                () =>
                {
                    if (session.GetInventoryQuantity("charm_forge_protection") > 0)
                    {
                        _useProtectionCharm = !_useProtectionCharm;
                        RefreshContent();
                    }
                },
                height: 34f);

            int charmBuyPrice = GameCatalog.Items["charm_forge_protection"].BuyPrice;
            AFUiTheme.CreateButton(
                charmRow,
                "BuyCharmBtn",
                LocalizationManager.Format("ui.forge_buy_charm", charmBuyPrice),
                session.Profile.Gold >= charmBuyPrice ? AFUiTheme.ButtonActive : AFUiTheme.ButtonMuted,
                async () =>
                {
                    var res = await session.BuyProtectionCharmAsync(1);
                    if (res.Success)
                    {
                        AudioSettingsManager.PlayGoldCoin();
                        session.PushToast(LocalizationManager.Format("status.CHARM_BOUGHT", LocalizationManager.GetItemName("charm_forge_protection"), 1));
                    }
                    else if (res.Error != null)
                    {
                        session.SetStatus(LocalizationManager.GetErrorMessage(res.Error.Code, res.Error.Message));
                    }
                },
                width: 220f,
                height: 34f);

            var equipList = session.Profile?.Equipment;
            if (equipList == null || equipList.Count == 0)
            {
                AFUiTheme.CreateText(CreateCard("NoEq"), "Lbl", LocalizationManager.Get("ui.no_equipment"), 15f, false, AFUiTheme.TextSecondary);
                return;
            }

            for (int i = 0; i < equipList.Count; i++)
            {
                var eq = equipList[i];
                if (eq == null) continue;
                var eff = CombatMath.GetEffectiveEquipmentStats(eq);
                string gemsStr = (eq.SocketedGemIds != null && eq.SocketedGemIds.Count > 0)
                    ? string.Join(", ", eq.SocketedGemIds.ConvertAll(LocalizationManager.GetItemName))
                    : "-";
                string runeStr = !string.IsNullOrEmpty(eq.RuneId) ? LocalizationManager.GetItemName(eq.RuneId) : "-";
                string metaStr = LocalizationManager.Format(
                    "ui.equip_meta_detail",
                    eq.EnhancementLevel,
                    eq.FailCount,
                    eq.GreatSuccessBonusPercent,
                    runeStr,
                    eq.SocketedGemIds != null ? eq.SocketedGemIds.Count : 0,
                    gemsStr);

                var card = CreateCard("EquipCard_" + eq.Id);
                Color nameCol = AFUiTheme.GetQualityColor(eq.QualityTier);
                var headerLbl = AFUiTheme.CreateText(
                    card,
                    "EqTitle",
                    $"{LocalizationManager.GetItemName(eq.ItemId)} +{eq.EnhancementLevel}  [{LocalizationManager.GetQualityName(eq.QualityTier)}]  •  {LocalizationManager.Get("ui.attack")}:{eff.AttackBonus} {LocalizationManager.Get("ui.defense")}:{eff.DefenseBonus}  •  {LocalizationManager.Get("ui.durability")}: {eq.Durability}/{eq.MaxDurability}",
                    14f,
                    true,
                    nameCol);
                headerLbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

                var metaLbl = AFUiTheme.CreateText(card, "EqMeta", metaStr, 12f, false, eq.FailCount >= 2 ? AFUiTheme.TextDanger : AFUiTheme.TextSecondary);
                metaLbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

                var btnRow = CreateHRow(card, 34f);

                // Enhance button
                if (eq.EnhancementLevel < BlacksmithMath.MaxEnhancementLevel)
                {
                    int targetLvl = eq.EnhancementLevel + 1;
                    var cost = BlacksmithMath.ComputeEnhanceCost(targetLvl);
                    float previewPct = BlacksmithMath.ComputeTotalEnhanceSuccessChance(mbp.BlacksmithRank, targetLvl, 0.75f) * 100f;
                    bool canEnh = session.Profile.Gold >= cost.GoldCost
                        && session.GetInventoryQuantity(cost.OreItemId) >= cost.OreQuantity
                        && (!_useProtectionCharm || session.GetInventoryQuantity("charm_forge_protection") >= 1);

                    var capturedEq = eq;
                    var (enhBtn, _, _) = AFUiTheme.CreateButton(
                        btnRow,
                        "EnhanceBtn",
                        LocalizationManager.Format("ui.forge_enhance_btn", targetLvl, $"{previewPct:0.#}") + $" ({cost.GoldCost}g + {LocalizationManager.GetItemName(cost.OreItemId)} x{cost.OreQuantity})",
                        canEnh ? AFUiTheme.ButtonActive : AFUiTheme.ButtonMuted,
                        () => StartEnhanceWithMinigame(capturedEq),
                        height: 32f);
                    enhBtn.interactable = canEnh;
                }

                // Repair button
                if (eq.Durability < eq.MaxDurability)
                {
                    var repCost = BlacksmithMath.ComputeRepairCost(eq);
                    bool canRep = session.Profile.Gold >= repCost.GoldCost && (repCost.OreQuantity == 0 || session.GetInventoryQuantity(repCost.OreItemId) >= repCost.OreQuantity);
                    var capturedEq = eq;
                    var (repBtn, _, _) = AFUiTheme.CreateButton(
                        btnRow,
                        "RepairBtn",
                        LocalizationManager.Format("ui.forge_repair_btn", repCost.GoldCost),
                        canRep ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonMuted,
                        async () =>
                        {
                            var res = await session.RepairEquipmentAsync(capturedEq.Id);
                            if (res.Success)
                            {
                                AudioSettingsManager.PlayCraftSuccess();
                                session.PushToast(LocalizationManager.Format("status.EQUIPMENT_REPAIRED", LocalizationManager.GetItemName(capturedEq.ItemId)));
                            }
                            else if (res.Error != null)
                            {
                                session.SetStatus(LocalizationManager.GetErrorMessage(res.Error.Code, res.Error.Message));
                            }
                        },
                        width: 180f,
                        height: 32f);
                    repBtn.interactable = canRep;
                }

                // Dismantle button
                var capturedDismantle = eq;
                AFUiTheme.CreateButton(
                    btnRow,
                    "DismantleBtn",
                    LocalizationManager.Get("ui.forge_dismantle_btn"),
                    AFUiTheme.ButtonDanger,
                    async () =>
                    {
                        var res = await session.DismantleEquipmentAsync(capturedDismantle.Id);
                        if (res.Success && res.Data != null)
                        {
                            AudioSettingsManager.PlayMineHit();
                            session.PushToast(LocalizationManager.Format("status.EQUIPMENT_DISMANTLED", LocalizationManager.GetItemName(capturedDismantle.ItemId), res.Data.RecoveredGemIds.Count, res.Data.GoldRecovered));
                        }
                        else if (res.Error != null)
                        {
                            session.SetStatus(LocalizationManager.GetErrorMessage(res.Error.Code, res.Error.Message));
                        }
                    },
                    width: 220f,
                    height: 32f);
            }
        }

        private void BuildGemsAndGeodesTab(GameSessionState session, MiningBlacksmithProgressDto mbp)
        {
            // Section 1: Crack Geodes
            var geodeCard = CreateCard("GeodeSection");
            var geodeRow = CreateHRow(geodeCard, 36f);
            foreach (var gId in new[] { "geode_rough", "geode_crystal" })
            {
                int qty = session.GetInventoryQuantity(gId);
                string captured = gId;
                var (btn, _, _) = AFUiTheme.CreateButton(
                    geodeRow,
                    "Crack_" + gId,
                    $"{LocalizationManager.Get("ui.forge_crack_geode_btn")}: {LocalizationManager.GetItemName(gId)} (x{qty})",
                    qty > 0 ? AFUiTheme.ButtonActive : AFUiTheme.ButtonMuted,
                    () => StartCrackGeodeWithMinigame(captured),
                    height: 34f);
                btn.interactable = qty > 0;
            }

            // Section 2: Free Gem Socketing
            var equipList = session.Profile?.Equipment;
            if (equipList == null || equipList.Count == 0)
            {
                AFUiTheme.CreateText(CreateCard("NoEqGem"), "Lbl", LocalizationManager.Get("ui.no_equipment"), 14f, false, AFUiTheme.TextSecondary);
                return;
            }

            var eqPickCard = CreateCard("GemTargetEquipCard");
            var eqPickRow = CreateHRow(eqPickCard, 34f);
            EquipmentInstanceDto selectedEq = null;
            for (int i = 0; i < equipList.Count; i++)
            {
                var eq = equipList[i];
                if (eq == null) continue;
                if (_selectedGemTargetEquipId == Guid.Empty) _selectedGemTargetEquipId = eq.Id;
                bool sel = eq.Id == _selectedGemTargetEquipId;
                if (sel) selectedEq = eq;

                var captured = eq;
                AFUiTheme.CreateButton(
                    eqPickRow,
                    "SelEq_" + eq.Id,
                    $"{LocalizationManager.GetItemName(eq.ItemId)} +{eq.EnhancementLevel} ({eq.SocketedGemIds?.Count ?? 0}/2)",
                    sel ? AFUiTheme.ButtonActive : AFUiTheme.ButtonDefault,
                    () => { _selectedGemTargetEquipId = captured.Id; RefreshContent(); },
                    height: 32f);
            }
            if (selectedEq == null && equipList.Count > 0)
            {
                selectedEq = equipList[0];
                _selectedGemTargetEquipId = selectedEq.Id;
            }

            if (selectedEq != null)
            {
                var gemListCard = CreateCard("SocketGemButtonsCard");
                bool slotsAvailable = (selectedEq.SocketedGemIds?.Count ?? 0) < BlacksmithMath.MaxGemSlots;
                foreach (var gemId in GameCatalog.Gems.Keys)
                {
                    int count = session.GetInventoryQuantity(gemId);
                    var row = CreateHRow(gemListCard, 34f);
                    var lbl = AFUiTheme.CreateText(row, "GemLbl", $"{LocalizationManager.GetItemName(gemId)} (x{count})", 14f, true, AFUiTheme.TextPrimary);
                    lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                    string capturedGem = gemId;
                    var capturedTarget = selectedEq;
                    var (sBtn, _, _) = AFUiTheme.CreateButton(
                        row,
                        "SocketBtn_" + gemId,
                        LocalizationManager.Format("ui.forge_socket_gem_btn", LocalizationManager.GetItemName(gemId)),
                        slotsAvailable && count > 0 ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonMuted,
                        async () =>
                        {
                            var res = await session.SocketGemAsync(capturedTarget.Id, capturedGem);
                            if (res.Success)
                            {
                                AudioSettingsManager.PlayCraftSuccess();
                                session.PushToast(LocalizationManager.Format("status.GEM_SOCKETED", LocalizationManager.GetItemName(capturedGem), LocalizationManager.GetItemName(capturedTarget.ItemId)));
                            }
                            else if (res.Error != null)
                            {
                                session.SetStatus(LocalizationManager.GetErrorMessage(res.Error.Code, res.Error.Message));
                            }
                        },
                        width: 240f,
                        height: 32f);
                    sBtn.interactable = slotsAvailable && count > 0;
                }
            }
        }

        private void BuildMiningTab(GameSessionState session, MiningBlacksmithProgressDto mbp)
        {
            var rankCard = CreateCard("MineRankCard");
            string rankName = LocalizationManager.Get("minerank." + mbp.MiningRank);
            string pickName = LocalizationManager.Get("pickaxe." + mbp.EquippedPickaxeTier);
            var hLbl = AFUiTheme.CreateText(
                rankCard,
                "MineHeader",
                LocalizationManager.Format("ui.mine_rank_header", rankName, pickName, mbp.TotalNodesMined, mbp.TotalSweetSpotHits, mbp.TotalGeodesCracked),
                15f,
                true,
                AFUiTheme.TextGold);
            hLbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;

            if (mbp.MiningRank < 5)
            {
                var req = MiningMath.GetMiningRankRequirements(mbp.MiningRank);
                string reqStr = LocalizationManager.Format(
                    "ui.mine_rank_req",
                    mbp.TotalNodesMined, req.RequiredNodes,
                    mbp.TotalSweetSpotHits, req.RequiredSweetSpots,
                    mbp.TotalGeodesCracked, req.RequiredGeodes,
                    mbp.DiscoveredMineralIds?.Count ?? 0, req.RequiredMinerals,
                    LocalizationManager.Get("pickaxe." + req.RequiredPickaxe));
                var rLbl = AFUiTheme.CreateText(rankCard, "MineReq", reqStr, 13f, false, AFUiTheme.TextSecondary);
                rLbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

                bool canPromote = MiningMath.CanMiningRankUp(mbp);
                var (upBtn, _, _) = AFUiTheme.CreateButton(
                    rankCard,
                    "MineRankUpBtn",
                    LocalizationManager.Get("ui.rank_up_btn"),
                    canPromote ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonMuted,
                    async () =>
                    {
                        var res = await session.MiningRankUpAsync();
                        if (res.Success)
                        {
                            AudioSettingsManager.PlayRankUpFanfare();
                            session.PushToast(LocalizationManager.Format("status.MINING_RANK_UP", LocalizationManager.Get("minerank." + res.Data.MiningBlacksmithProgress.MiningRank)));
                        }
                    },
                    height: 34f);
                upBtn.interactable = canPromote;
            }

            foreach (PickaxeTier tier in Enum.GetValues(typeof(PickaxeTier)))
            {
                if (!GameCatalog.Pickaxes.TryGetValue(tier, out var pDef)) continue;
                bool owned = mbp.UnlockedPickaxeTiers.Contains(tier);
                bool equipped = mbp.EquippedPickaxeTier == tier;

                var sb = new StringBuilder();
                for (int i = 0; i < pDef.Ingredients.Count; i++)
                {
                    var ing = pDef.Ingredients[i];
                    if (i > 0) sb.Append(" | ");
                    sb.Append($"{LocalizationManager.GetItemName(ing.ItemId)} {session.GetInventoryQuantity(ing.ItemId)}/{ing.Quantity}");
                }

                var card = CreateCard("Pickaxe_" + tier);
                var row = CreateHRow(card, 38f);
                var lbl = AFUiTheme.CreateText(
                    row,
                    "Lbl",
                    $"{LocalizationManager.Get("pickaxe." + tier)} (DMG:{pDef.MineDamage} • +{pDef.RareBonus * 100f:0}% Rare • +{pDef.GeodeBonus * 100f:0}% Geode • Req {LocalizationManager.Get("minerank." + pDef.RequiredMiningRank)})\n<size=12>{sb}</size>",
                    13f,
                    true,
                    equipped ? AFUiTheme.TextGold : AFUiTheme.TextPrimary);
                lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                if (equipped)
                {
                    AFUiTheme.CreateText(row, "EquippedTag", LocalizationManager.Get("ui.equipped"), 14f, true, AFUiTheme.TextSuccess, TextAlignmentOptions.MidlineRight).gameObject.AddComponent<LayoutElement>().minWidth = 120f;
                }
                else if (owned)
                {
                    var capTier = tier;
                    AFUiTheme.CreateButton(row, "EquipPickBtn", LocalizationManager.Get("ui.forge_equip_pickaxe"), AFUiTheme.ButtonDefault, async () =>
                    {
                        var res = await session.EquipPickaxeAsync(capTier);
                        if (res.Success)
                        {
                            AudioSettingsManager.PlayClick();
                            session.PushToast(LocalizationManager.Format("status.PICKAXE_EQUIPPED", LocalizationManager.Get("pickaxe." + capTier)));
                        }
                    }, width: 140f, height: 32f);
                }
                else
                {
                    bool canCraft = mbp.MiningRank >= pDef.RequiredMiningRank && session.Profile.Gold >= pDef.GoldCost;
                    for (int i = 0; canCraft && i < pDef.Ingredients.Count; i++)
                    {
                        if (session.GetInventoryQuantity(pDef.Ingredients[i].ItemId) < pDef.Ingredients[i].Quantity) canCraft = false;
                    }
                    var capTier = tier;
                    var (craftBtn, _, _) = AFUiTheme.CreateButton(
                        row,
                        "CraftPickBtn",
                        LocalizationManager.Format("ui.forge_craft_pickaxe", pDef.GoldCost),
                        canCraft ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonMuted,
                        async () =>
                        {
                            var res = await session.CraftPickaxeAsync(capTier);
                            if (res.Success)
                            {
                                AudioSettingsManager.PlayCraftSuccess();
                                session.PushToast(LocalizationManager.Format("status.PICKAXE_CRAFTED", LocalizationManager.Get("pickaxe." + capTier)));
                            }
                            else if (res.Error != null)
                            {
                                session.SetStatus(LocalizationManager.GetErrorMessage(res.Error.Code, res.Error.Message));
                            }
                        },
                        width: 160f,
                        height: 32f);
                    craftBtn.interactable = canCraft;
                }
            }
        }

        private void BuildAlmanacTab(GameSessionState session, MiningBlacksmithProgressDto mbp)
        {
            var msCard = CreateCard("MineralMilestonesCard");
            int discoveredCount = mbp.DiscoveredMineralIds?.Count ?? 0;
            var msRow = CreateHRow(msCard, 38f);
            var milestones = MiningMath.GetMineralMilestones();
            for (int i = 0; i < milestones.Length; i++)
            {
                var m = milestones[i];
                bool claimed = mbp.ClaimedMineralMilestones.Contains(m.MilestoneIndex);
                bool ready = !claimed && discoveredCount >= m.RequiredMinerals;
                int capIdx = m.MilestoneIndex;
                string label = claimed
                    ? $"{m.RequiredMinerals}/15 ✓"
                    : $"{m.RequiredMinerals}/15 → +{m.GoldReward}g & {LocalizationManager.GetItemName(m.BonusItemId)} x{m.BonusQty}";
                var (btn, _, _) = AFUiTheme.CreateButton(
                    msRow,
                    "MineralMs_" + i,
                    label,
                    claimed ? AFUiTheme.ButtonMuted : (ready ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonDefault),
                    async () =>
                    {
                        var res = await session.ClaimMineralMilestoneAsync(capIdx);
                        if (res.Success && res.Data != null)
                        {
                            AudioSettingsManager.PlayGreatSuccessFanfare();
                            session.PushToast(LocalizationManager.Format("status.MINERAL_ALMANAC_CLAIMED", res.Data.GoldReward, LocalizationManager.GetItemName(res.Data.BonusItemId), res.Data.BonusQuantity));
                        }
                    },
                    height: 34f);
                btn.interactable = ready;
            }

            foreach (var mId in MiningMath.AllMineralAlmanacIds)
            {
                if (!GameCatalog.Minerals.TryGetValue(mId, out var mDef)) continue;
                bool found = mbp.DiscoveredMineralIds != null && mbp.DiscoveredMineralIds.Contains(mId);
                var card = CreateCard("Almanac_" + mId);
                var row = CreateHRow(card, 30f);
                string title = found ? LocalizationManager.GetItemName(mId) : "???";
                string detail = $"{LocalizationManager.Get("rarity." + mDef.Rarity)} • {LocalizationManager.Get("pickaxe." + mDef.MinPickaxeTier)} • {mDef.BaseSellPrice}g";
                var lbl = AFUiTheme.CreateText(row, "Lbl", $"{(found ? "✓ " : "○ ")}{title}   <size=12>({detail})</size>", 14f, found, found ? AFUiTheme.TextPrimary : AFUiTheme.TextSecondary);
                lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            }
        }

        private void BuildBlacksmithRankCard(MiningBlacksmithProgressDto mbp)
        {
            var card = CreateCard("BlacksmithRankCard");
            int reqPts = BlacksmithMath.GetRequiredPointsForNextRank(mbp.BlacksmithRank);
            string rankName = LocalizationManager.Get("smithrank." + mbp.BlacksmithRank);
            var hLbl = AFUiTheme.CreateText(
                card,
                "BsHeader",
                LocalizationManager.Format("ui.forge_rank_header", rankName, mbp.RankEnhancePoints, reqPts == int.MaxValue ? 0 : reqPts, mbp.RankOverLevelSuccesses, mbp.TotalGreatSuccesses),
                14f,
                true,
                AFUiTheme.TextGold);
            hLbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            if (mbp.BlacksmithRank < 5)
            {
                var reqLbl = AFUiTheme.CreateText(
                    card,
                    "BsReq",
                    LocalizationManager.Format("ui.forge_rank_req", mbp.RankEnhancePoints, reqPts, mbp.RankOverLevelSuccesses),
                    13f,
                    false,
                    AFUiTheme.TextSecondary);
                reqLbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

                bool canUp = BlacksmithMath.CanBlacksmithRankUp(mbp);
                var (upBtn, _, _) = AFUiTheme.CreateButton(
                    card,
                    "BsRankUpBtn",
                    LocalizationManager.Get("ui.rank_up_btn"),
                    canUp ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonMuted,
                    async () =>
                    {
                        var res = await GameSessionState.Instance.BlacksmithRankUpAsync();
                        if (res.Success)
                        {
                            AudioSettingsManager.PlayRankUpFanfare();
                            GameSessionState.Instance.PushToast(LocalizationManager.Format("status.BLACKSMITH_RANK_UP", LocalizationManager.Get("smithrank." + res.Data.MiningBlacksmithProgress.BlacksmithRank)));
                        }
                    },
                    height: 32f);
                upBtn.interactable = canUp;
            }
        }

        private void StartForgeWithMinigame(RecipeDefinition recipe)
        {
            var mg = ForgeMinigameUI.Instance;
            int strikes = GameCatalog.Items.TryGetValue(recipe.OutputItemId, out var def) && def.IsLegendaryEquipment ? 4 : 3;
            string runeSnapshot = _selectedBlankRuneId;
            if (mg != null)
            {
                mg.OpenSession(strikes, acc => ExecuteForgeAsync(recipe.Id, acc, runeSnapshot), LocalizationManager.GetRecipeName(recipe.Id));
            }
            else
            {
                ExecuteForgeAsync(recipe.Id, 0.8f, runeSnapshot);
            }
        }

        private async void ExecuteForgeAsync(string recipeId, float accuracy, string runeId)
        {
            var res = await GameSessionState.Instance.ForgeV2Async(recipeId, accuracy, runeId);
            if (res.Success && res.Data != null)
            {
                if (res.Data.CraftedEquipment != null)
                {
                    if (res.Data.WasGreatSuccess)
                    {
                        AudioSettingsManager.PlayGreatSuccessFanfare();
                        GameSessionState.Instance.PushToast(LocalizationManager.Format(
                            "status.FORGED_GREAT",
                            LocalizationManager.GetItemName(res.Data.CraftedEquipment.ItemId),
                            LocalizationManager.GetQualityName(res.Data.CraftedEquipment.QualityTier),
                            res.Data.GreatSuccessBonusPercent));
                    }
                    else
                    {
                        AudioSettingsManager.PlayCraftSuccess();
                        GameSessionState.Instance.PushToast(LocalizationManager.Format(
                            "status.FORGED",
                            LocalizationManager.GetItemName(res.Data.CraftedEquipment.ItemId),
                            LocalizationManager.GetQualityName(res.Data.CraftedEquipment.QualityTier)));
                    }
                }
                else
                {
                    AudioSettingsManager.PlayCraftSuccess();
                    GameSessionState.Instance.PushToast(LocalizationManager.Format(
                        "status.FORGED",
                        LocalizationManager.GetItemName(res.Data.CraftedStackItemId),
                        "x" + res.Data.CraftedStackQuantity));
                }
            }
            else if (res.Error != null)
            {
                GameSessionState.Instance.SetStatus(LocalizationManager.GetErrorMessage(res.Error.Code, res.Error.Message));
            }
        }

        private void StartEnhanceWithMinigame(EquipmentInstanceDto eq)
        {
            var mg = ForgeMinigameUI.Instance;
            bool protectSnapshot = _useProtectionCharm;
            int strikes = eq.EnhancementLevel >= 5 ? 4 : 3;
            if (mg != null)
            {
                mg.OpenSession(strikes, acc => ExecuteEnhanceAsync(eq, acc, protectSnapshot), $"{LocalizationManager.GetItemName(eq.ItemId)} → +{eq.EnhancementLevel + 1}");
            }
            else
            {
                ExecuteEnhanceAsync(eq, 0.8f, protectSnapshot);
            }
        }

        private async void ExecuteEnhanceAsync(EquipmentInstanceDto eq, float accuracy, bool useProtection)
        {
            var res = await GameSessionState.Instance.EnhanceEquipmentAsync(eq.Id, accuracy, useProtection);
            if (res.Success && res.Data != null)
            {
                var d = res.Data;
                string eqName = LocalizationManager.GetItemName(eq.ItemId);
                if (d.Shattered)
                {
                    AudioSettingsManager.PlayItemShatter();
                    GameSessionState.Instance.PushToast(LocalizationManager.Format("status.ENHANCE_SHATTERED", eqName, d.RecoveredGemIds.Count));
                }
                else if (d.Succeeded && d.GreatSuccess)
                {
                    AudioSettingsManager.PlayGreatSuccessFanfare();
                    GameSessionState.Instance.PushToast(LocalizationManager.Format("status.ENHANCE_GREAT", eqName, d.Equipment.EnhancementLevel, d.GreatSuccessBonusPercent));
                }
                else if (d.Succeeded)
                {
                    AudioSettingsManager.PlayCraftSuccess();
                    GameSessionState.Instance.PushToast(LocalizationManager.Format("status.ENHANCE_SUCCESS", eqName, d.Equipment.EnhancementLevel, d.PointsEarned));
                }
                else if (d.ProtectionUsed)
                {
                    AudioSettingsManager.PlayAlert();
                    GameSessionState.Instance.PushToast(LocalizationManager.Format("status.ENHANCE_FAIL_PROTECTED", eqName));
                }
                else
                {
                    AudioSettingsManager.PlayAlert();
                    GameSessionState.Instance.PushToast(LocalizationManager.Format("status.ENHANCE_FAIL_DAMAGED", eqName, d.Equipment.FailCount));
                }
            }
            else if (res.Error != null)
            {
                GameSessionState.Instance.SetStatus(LocalizationManager.GetErrorMessage(res.Error.Code, res.Error.Message));
            }
        }

        private void StartCrackGeodeWithMinigame(string geodeId)
        {
            var mg = ForgeMinigameUI.Instance;
            if (mg != null)
            {
                mg.OpenSession(3, acc => ExecuteCrackGeodeAsync(geodeId, acc), LocalizationManager.GetItemName(geodeId));
            }
            else
            {
                ExecuteCrackGeodeAsync(geodeId, 0.85f);
            }
        }

        private async void ExecuteCrackGeodeAsync(string geodeId, float accuracy)
        {
            var res = await GameSessionState.Instance.CrackGeodeAsync(geodeId, accuracy);
            if (res.Success && res.Data != null)
            {
                AudioSettingsManager.PlayGreatSuccessFanfare();
                GameSessionState.Instance.PushToast(LocalizationManager.Format("status.GEODE_CRACKED", LocalizationManager.GetItemName(res.Data.GemItemId)));
            }
            else if (res.Error != null)
            {
                GameSessionState.Instance.SetStatus(LocalizationManager.GetErrorMessage(res.Error.Code, res.Error.Message));
            }
        }

        private RectTransform CreateCard(string name)
        {
            var card = AFUiTheme.CreatePanel(_contentRoot, name, AFUiTheme.CardBackground, true, AFUiTheme.BorderSubtle);
            var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(12, 12, 8, 8);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            return card;
        }

        private static RectTransform CreateHRow(Transform parent, float height)
        {
            var rt = AFUiTheme.CreateRect(parent, "Row");
            rt.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            var hlg = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            return rt;
        }

        private static void ClearChildren(RectTransform root)
        {
            if (root == null) return;
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                var child = root.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
        }
    }
}

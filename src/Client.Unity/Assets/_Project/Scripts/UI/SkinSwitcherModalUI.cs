using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.Network;
using AF.Client.Visuals;
using AF.Shared.Catalog;
using AF.Shared.Enums;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AF.Client.UI
{
    public class SkinSwitcherModalUI : MonoBehaviour
    {
        public static SkinSwitcherModalUI Instance { get; private set; }

        private struct ModularSlotButtonBinding
        {
            public ModularBodySlot Slot;
            public string LocKey;
            public Button Button;
            public TextMeshProUGUI Label;
            public Image Background;
        }

        private struct ArmorSlotButtonBinding
        {
            public ArmorEquipmentSlot Slot;
            public string LocKey;
            public Button Button;
            public TextMeshProUGUI Label;
            public Image Background;
        }

        private GameObject _modalRoot;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _hintText;
        private Button _shieldToggleBtn;
        private TextMeshProUGUI _shieldToggleLabel;
        private Image _shieldToggleBg;
        private TextMeshProUGUI _closeBtnLabel;
        private RectTransform _listContent;
        private GameObject _modularDemoSection;
        private TextMeshProUGUI _heavyArmorTitleText;
        private Button _equipFullHeavyBtn;
        private TextMeshProUGUI _equipFullHeavyLabel;
        private Button _unequipHeavyBtn;
        private TextMeshProUGUI _unequipHeavyLabel;
        private TextMeshProUGUI _modularTitleText;
        private TextMeshProUGUI _modularResetLabel;
        private readonly List<ArmorSlotButtonBinding> _armorButtons = new List<ArmorSlotButtonBinding>();
        private readonly List<ModularSlotButtonBinding> _modularButtons = new List<ModularSlotButtonBinding>();

        public bool IsOpen => _modalRoot != null && _modalRoot.activeSelf;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            EnsureBuilt();
            SetOpen(false);
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            HaonAvatarController.AvatarApplied += OnAvatarApplied;
            if (GameSessionState.Instance != null)
            {
                GameSessionState.Instance.ProfileUpdated += OnProfileUpdated;
                GameSessionState.Instance.HomesteadUpdated += OnProfileUpdated;
                GameSessionState.Instance.ModularArmorChanged += OnModularArmorChanged;
                GameSessionState.Instance.ShieldEquippedChanged += OnShieldEquippedChanged;
            }
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
            HaonAvatarController.AvatarApplied -= OnAvatarApplied;
            if (GameSessionState.Instance != null)
            {
                GameSessionState.Instance.ProfileUpdated -= OnProfileUpdated;
                GameSessionState.Instance.HomesteadUpdated -= OnProfileUpdated;
                GameSessionState.Instance.ModularArmorChanged -= OnModularArmorChanged;
                GameSessionState.Instance.ShieldEquippedChanged -= OnShieldEquippedChanged;
            }
        }

        private void OnAvatarApplied(HaonAvatarController _)
        {
            if (IsOpen)
            {
                RefreshModularDemoSection();
                RefreshShieldToggleVisual();
            }
        }

        private void OnModularArmorChanged()
        {
            if (IsOpen) RefreshModularDemoSection();
        }

        private void OnShieldEquippedChanged()
        {
            if (IsOpen) RefreshShieldToggleVisual();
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

            if (kb.cKey.wasPressedThisFrame)
            {
                if (IsOpen || !IsAnyOtherModalBlocking())
                {
                    Toggle();
                }
            }
            else if (IsOpen && kb.escapeKey.wasPressedThisFrame)
            {
                SetOpen(false);
            }
        }

        private static bool IsAnyOtherModalBlocking()
        {
            return (RpgMenuController.Instance != null && RpgMenuController.Instance.IsOpen)
                   || (FarmHubModalUI.Instance != null && FarmHubModalUI.Instance.IsOpen)
                   || (FishingHubModalUI.Instance != null && FishingHubModalUI.Instance.IsOpen)
                   || (FishingMinigameUI.Instance != null && FishingMinigameUI.Instance.IsOpen)
                   || (ForgeHubModalUI.Instance != null && ForgeHubModalUI.Instance.IsOpen)
                   || (ForgeMinigameUI.Instance != null && ForgeMinigameUI.Instance.IsOpen)
                   || (CookingHubModalUI.Instance != null && CookingHubModalUI.Instance.IsOpen)
                   || (CookingMinigameUI.Instance != null && CookingMinigameUI.Instance.IsActive);
        }

        public void EnsureBuilt()
        {
            var existing = transform.Find("SkinSwitcherModal")?.gameObject;
            if (existing != null)
            {
                _modalRoot = existing;
                _titleText = existing.transform.Find("Window/Header/Title")?.GetComponent<TextMeshProUGUI>();
                _shieldToggleBtn = existing.transform.Find("Window/Header/ShieldToggleBtn")?.GetComponent<Button>();
                _shieldToggleLabel = existing.transform.Find("Window/Header/ShieldToggleBtn/Label")?.GetComponent<TextMeshProUGUI>();
                _shieldToggleBg = existing.transform.Find("Window/Header/ShieldToggleBtn")?.GetComponent<Image>();
                _hintText = existing.transform.Find("Window/HintLabel")?.GetComponent<TextMeshProUGUI>();
                _closeBtnLabel = existing.transform.Find("Window/Header/CloseBtn/Label")?.GetComponent<TextMeshProUGUI>();
                _listContent = existing.transform.Find("Window/SkinScroll/Viewport/Content") as RectTransform;
                _modularDemoSection = existing.transform.Find("Window/ModularDemoSection")?.gameObject;
                if (_listContent != null && _modularDemoSection != null && _shieldToggleBtn != null && _modularButtons.Count == 7 && _armorButtons.Count == 5) return;
                Destroy(existing);
            }

            var overlay = AFUiTheme.CreatePanel(transform, "SkinSwitcherModal", new Color(0f, 0f, 0f, 0.62f), addBorder: false);
            AFUiTheme.Stretch(overlay);
            _modalRoot = overlay.gameObject;

            var win = AFUiTheme.CreatePanel(overlay, "Window", AFUiTheme.PanelBackground, true, AFUiTheme.BorderGold);
            win.anchorMin = new Vector2(0.5f, 0.5f);
            win.anchorMax = new Vector2(0.5f, 0.5f);
            win.pivot = new Vector2(0.5f, 0.5f);
            win.sizeDelta = new Vector2(760f, 640f);

            var vlg = win.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(16, 16, 14, 14);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var header = AFUiTheme.CreateRect(win, "Header");
            header.gameObject.AddComponent<LayoutElement>().preferredHeight = 38f;
            var hlg = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            _titleText = AFUiTheme.CreateText(header, "Title", "Characters & Skins", 19f, true, AFUiTheme.TextGold);
            _titleText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            (_shieldToggleBtn, _shieldToggleLabel, _shieldToggleBg) = AFUiTheme.CreateButton(header, "ShieldToggleBtn", string.Empty, AFUiTheme.ButtonSuccess, OnShieldToggleClicked, width: 156f, height: 34f, fontSize: 12f);

            (_, _closeBtnLabel, _) = AFUiTheme.CreateButton(header, "CloseBtn", "Close", AFUiTheme.ButtonDanger, () => SetOpen(false), width: 100f, height: 34f, fontSize: 13f);

            _hintText = AFUiTheme.CreateText(win, "HintLabel", string.Empty, 13f, false, AFUiTheme.TextSecondary);
            _hintText.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            BuildModularDemoSection(win);

            var (scroll, content) = AFUiTheme.CreateScrollView(win, "SkinScroll");
            scroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            _listContent = content;

            RefreshLocalization();
        }

        private void BuildModularDemoSection(Transform win)
        {
            var panel = AFUiTheme.CreatePanel(win, "ModularDemoSection", AFUiTheme.SubCardBackground, true, AFUiTheme.BorderGold);
            panel.gameObject.AddComponent<LayoutElement>().preferredHeight = 164f;
            var secVlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            secVlg.padding = new RectOffset(10, 10, 6, 8);
            secVlg.spacing = 6f;
            secVlg.childControlWidth = true;
            secVlg.childControlHeight = true;
            secVlg.childForceExpandWidth = true;
            secVlg.childForceExpandHeight = false;

            var armorHeaderRow = AFUiTheme.CreateRect(panel, "ArmorHeaderRow");
            armorHeaderRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;
            var armorHeaderHlg = armorHeaderRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            armorHeaderHlg.spacing = 8f;
            armorHeaderHlg.childControlWidth = true;
            armorHeaderHlg.childControlHeight = true;
            armorHeaderHlg.childForceExpandWidth = false;

            _heavyArmorTitleText = AFUiTheme.CreateText(armorHeaderRow, "ArmorTitle", string.Empty, 13f, true, AFUiTheme.TextGold);
            _heavyArmorTitleText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            (_equipFullHeavyBtn, _equipFullHeavyLabel, _) = AFUiTheme.CreateButton(
                armorHeaderRow,
                "EquipFullHeavyBtn",
                string.Empty,
                AFUiTheme.ButtonActive,
                OnEquipFullHeavyClicked,
                width: 118f,
                height: 26f,
                fontSize: 12f);

            (_unequipHeavyBtn, _unequipHeavyLabel, _) = AFUiTheme.CreateButton(
                armorHeaderRow,
                "UnequipHeavyBtn",
                string.Empty,
                AFUiTheme.ButtonDefault,
                OnUnequipAllHeavyClicked,
                width: 112f,
                height: 26f,
                fontSize: 12f);

            var armorBtnRow = AFUiTheme.CreateRect(panel, "ArmorButtonRow");
            armorBtnRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;
            var armorBtnHlg = armorBtnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            armorBtnHlg.spacing = 6f;
            armorBtnHlg.childControlWidth = true;
            armorBtnHlg.childControlHeight = true;
            armorBtnHlg.childForceExpandWidth = true;
            armorBtnHlg.childForceExpandHeight = true;

            _armorButtons.Clear();
            var armorSlots = new (ArmorEquipmentSlot Slot, string Name, string LocKey)[]
            {
                (ArmorEquipmentSlot.Head, "HeavyArmorBtn_Head", "ui.armor_slot_head"),
                (ArmorEquipmentSlot.Chest, "HeavyArmorBtn_Chest", "ui.armor_slot_chest"),
                (ArmorEquipmentSlot.Gloves, "HeavyArmorBtn_Gloves", "ui.armor_slot_gloves"),
                (ArmorEquipmentSlot.Pants, "HeavyArmorBtn_Pants", "ui.armor_slot_pants"),
                (ArmorEquipmentSlot.Boots, "HeavyArmorBtn_Boots", "ui.armor_slot_boots")
            };

            for (int i = 0; i < armorSlots.Length; i++)
            {
                var entry = armorSlots[i];
                var capturedSlot = entry.Slot;
                var (btn, label, bg) = AFUiTheme.CreateButton(
                    armorBtnRow,
                    entry.Name,
                    string.Empty,
                    AFUiTheme.ButtonDefault,
                    () => OnArmorSlotClicked(capturedSlot),
                    width: -1f,
                    height: 30f,
                    fontSize: 12f);
                var le = btn.GetComponent<LayoutElement>();
                if (le != null) le.flexibleWidth = 1f;

                _armorButtons.Add(new ArmorSlotButtonBinding
                {
                    Slot = entry.Slot,
                    LocKey = entry.LocKey,
                    Button = btn,
                    Label = label,
                    Background = bg
                });
            }

            var topRow = AFUiTheme.CreateRect(panel, "HeaderRow");
            topRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;
            var topHlg = topRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            topHlg.spacing = 8f;
            topHlg.childControlWidth = true;
            topHlg.childControlHeight = true;
            topHlg.childForceExpandWidth = false;

            _modularTitleText = AFUiTheme.CreateText(topRow, "ModularTitle", string.Empty, 13f, true, AFUiTheme.TextGold);
            _modularTitleText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            (_, _modularResetLabel, _) = AFUiTheme.CreateButton(
                topRow,
                "ResetModularBtn",
                string.Empty,
                AFUiTheme.ButtonDefault,
                OnResetModularClicked,
                width: 148f,
                height: 26f,
                fontSize: 12f);

            var btnRow = AFUiTheme.CreateRect(panel, "ButtonRow");
            btnRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;
            var btnHlg = btnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            btnHlg.spacing = 6f;
            btnHlg.childControlWidth = true;
            btnHlg.childControlHeight = true;
            btnHlg.childForceExpandWidth = true;
            btnHlg.childForceExpandHeight = true;

            _modularButtons.Clear();
            var slots = new (ModularBodySlot Slot, string Name, string LocKey)[]
            {
                (ModularBodySlot.Head, "ModularBtn_Head", "ui.modular_slot_head"),
                (ModularBodySlot.Torso, "ModularBtn_Torso", "ui.modular_slot_torso"),
                (ModularBodySlot.Arms, "ModularBtn_Arms", "ui.modular_slot_arms"),
                (ModularBodySlot.Hands, "ModularBtn_Hands", "ui.modular_slot_hands"),
                (ModularBodySlot.Pelvis, "ModularBtn_Pelvis", "ui.modular_slot_pelvis"),
                (ModularBodySlot.Legs, "ModularBtn_Legs", "ui.modular_slot_legs"),
                (ModularBodySlot.Feet, "ModularBtn_Feet", "ui.modular_slot_feet")
            };

            for (int i = 0; i < slots.Length; i++)
            {
                var entry = slots[i];
                var capturedSlot = entry.Slot;
                var (btn, label, bg) = AFUiTheme.CreateButton(
                    btnRow,
                    entry.Name,
                    string.Empty,
                    AFUiTheme.ButtonSuccess,
                    () => OnModularSlotClicked(capturedSlot),
                    width: -1f,
                    height: 30f,
                    fontSize: 12f);
                var le = btn.GetComponent<LayoutElement>();
                if (le != null) le.flexibleWidth = 1f;

                _modularButtons.Add(new ModularSlotButtonBinding
                {
                    Slot = entry.Slot,
                    LocKey = entry.LocKey,
                    Button = btn,
                    Label = label,
                    Background = bg
                });
            }

            _modularDemoSection = panel.gameObject;
            _modularDemoSection.SetActive(false);
        }

        private void OnArmorSlotClicked(ArmorEquipmentSlot slot)
        {
            var haon = FindActiveLocalHaonAvatar();
            if (haon == null) return;
            haon.ToggleModularArmorPiece(slot);
            AudioSettingsManager.PlayClick();
            RefreshModularDemoSection();
            RefreshShieldToggleVisual();
        }

        private void OnEquipFullHeavyClicked()
        {
            var haon = FindActiveLocalHaonAvatar();
            if (haon == null) return;
            haon.EquipFullModularArmorSet();
            AudioSettingsManager.PlayClick();
            RefreshModularDemoSection();
            RefreshShieldToggleVisual();
        }

        private void OnUnequipAllHeavyClicked()
        {
            var haon = FindActiveLocalHaonAvatar();
            if (haon == null) return;
            haon.UnequipAllModularArmor();
            AudioSettingsManager.PlayClick();
            RefreshModularDemoSection();
            RefreshShieldToggleVisual();
        }

        private void OnModularSlotClicked(ModularBodySlot slot)
        {
            var rig = FindActiveModularRig();
            if (rig == null || !rig.HasSlot(slot)) return;
            rig.SetSlotVisible(slot, !rig.IsSlotVisible(slot));
            AudioSettingsManager.PlayClick();
            RefreshModularDemoSection();
            RefreshShieldToggleVisual();
        }

        private void OnShieldToggleClicked()
        {
            var haon = FindActiveLocalHaonAvatar();
            if (haon != null)
            {
                haon.ToggleShieldEquipped();
            }
            else if (GameSessionState.HasInstance)
            {
                GameSessionState.Instance.ToggleShieldEquipped();
            }
            AudioSettingsManager.PlayClick();
            RefreshShieldToggleVisual();
        }

        private void RefreshShieldToggleVisual()
        {
            if (_shieldToggleBtn == null) return;
            var haon = FindActiveLocalHaonAvatar();
            bool equipped = haon != null
                ? haon.IsShieldEquipped
                : (!GameSessionState.HasInstance || GameSessionState.Instance.IsShieldEquipped);
            if (_shieldToggleLabel != null)
            {
                _shieldToggleLabel.text = LocalizationManager.Get(equipped ? "ui.shield_equipped_btn" : "ui.shield_unequipped_btn");
            }
            if (_shieldToggleBg != null)
            {
                _shieldToggleBg.color = equipped ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonDefault;
            }
        }

        private void OnResetModularClicked()
        {
            var haon = FindActiveLocalHaonAvatar();
            var rig = haon != null ? haon.ActiveModularRig : null;
            if (rig == null) return;
            haon.UnequipAllModularArmor();
            rig.ResetAllSlotsVisible();
            AudioSettingsManager.PlayClick();
            RefreshModularDemoSection();
            RefreshShieldToggleVisual();
        }

        private static HaonAvatarController FindActiveLocalHaonAvatar()
        {
            var players = FindObjectsByType<PlayerCombatController>(FindObjectsSortMode.None);
            for (int i = 0; i < players.Length; i++)
            {
                if (players[i] != null && players[i].IsLocalControlActive && players[i].TryGetComponent<HaonAvatarController>(out var haon))
                {
                    return haon;
                }
            }

            var solo = GameObject.Find("LocalSoloPlayer");
            if (solo != null && solo.TryGetComponent<HaonAvatarController>(out var soloHaon))
            {
                return soloHaon;
            }
            return null;
        }

        private static ModularCharacterRig FindActiveModularRig()
        {
            return FindActiveLocalHaonAvatar()?.ActiveModularRig;
        }

        public void Toggle() => SetOpen(!IsOpen);

        public void SetOpen(bool open)
        {
            EnsureBuilt();
            if (_modalRoot == null) return;
            _modalRoot.SetActive(open);
            if (open)
            {
                _modalRoot.transform.SetAsLastSibling();
                RefreshLocalization();
                RefreshList();
            }
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            RefreshLocalization();
            if (IsOpen) RefreshList();
        }

        private void OnProfileUpdated()
        {
            if (IsOpen) RefreshList();
        }

        public void RefreshLocalization()
        {
            if (_titleText != null) _titleText.text = LocalizationManager.Get("ui.skin_switcher_title");
            if (_hintText != null) _hintText.text = LocalizationManager.Get("ui.skin_switcher_hint");
            if (_closeBtnLabel != null) _closeBtnLabel.text = LocalizationManager.Get("ui.close");
            if (_heavyArmorTitleText != null) _heavyArmorTitleText.text = LocalizationManager.Get("ui.heavy_armor_demo_title");
            if (_equipFullHeavyLabel != null) _equipFullHeavyLabel.text = LocalizationManager.Get("ui.heavy_armor_equip_all");
            if (_unequipHeavyLabel != null) _unequipHeavyLabel.text = LocalizationManager.Get("ui.heavy_armor_unequip_all");
            if (_modularTitleText != null) _modularTitleText.text = LocalizationManager.Get("ui.modular_demo_title");
            if (_modularResetLabel != null) _modularResetLabel.text = LocalizationManager.Get("ui.modular_reset");
            RefreshModularDemoSection();
            RefreshShieldToggleVisual();
        }

        public void RefreshModularDemoSection()
        {
            if (_modularDemoSection == null) return;

            var haon = FindActiveLocalHaonAvatar();
            var rig = haon != null ? haon.ActiveModularRig : null;
            bool visible = rig != null && rig.DetectedSlotCount > 0;
            _modularDemoSection.SetActive(visible);
            if (!visible) return;

            bool hasHeavySet = haon.TryGetModularArmorSet(HaonAvatarController.DefaultHeavyArmorSetId, out _);
            if (_heavyArmorTitleText != null) _heavyArmorTitleText.text = LocalizationManager.Get("ui.heavy_armor_demo_title");
            if (_equipFullHeavyLabel != null) _equipFullHeavyLabel.text = LocalizationManager.Get("ui.heavy_armor_equip_all");
            if (_unequipHeavyLabel != null) _unequipHeavyLabel.text = LocalizationManager.Get("ui.heavy_armor_unequip_all");
            if (_equipFullHeavyBtn != null) _equipFullHeavyBtn.interactable = hasHeavySet;
            if (_unequipHeavyBtn != null) _unequipHeavyBtn.interactable = hasHeavySet && rig.EquippedArmorCount > 0;

            for (int i = 0; i < _armorButtons.Count; i++)
            {
                var armorBinding = _armorButtons[i];
                bool equipped = hasHeavySet && rig.IsArmorSlotEquipped(armorBinding.Slot, HaonAvatarController.DefaultHeavyArmorSetId);
                if (armorBinding.Button != null) armorBinding.Button.interactable = hasHeavySet;
                if (armorBinding.Label != null) armorBinding.Label.text = LocalizationManager.Get(armorBinding.LocKey);
                if (armorBinding.Background != null)
                {
                    armorBinding.Background.color = !hasHeavySet
                        ? AFUiTheme.ButtonMuted
                        : (equipped ? AFUiTheme.ButtonActive : AFUiTheme.ButtonDefault);
                }
            }

            if (_modularTitleText != null) _modularTitleText.text = LocalizationManager.Get("ui.modular_demo_title");
            if (_modularResetLabel != null) _modularResetLabel.text = LocalizationManager.Get("ui.modular_reset");

            for (int i = 0; i < _modularButtons.Count; i++)
            {
                var binding = _modularButtons[i];
                bool hasSlot = rig.HasSlot(binding.Slot);
                bool isOn = hasSlot && rig.IsSlotVisible(binding.Slot);
                if (binding.Button != null) binding.Button.interactable = hasSlot;
                if (binding.Label != null) binding.Label.text = LocalizationManager.Get(binding.LocKey);
                if (binding.Background != null)
                {
                    binding.Background.color = !hasSlot
                        ? AFUiTheme.ButtonMuted
                        : (isOn ? AFUiTheme.ButtonSuccess : AFUiTheme.ButtonMuted);
                }
            }
        }

        public void RefreshList()
        {
            if (_listContent == null) return;
            RefreshModularDemoSection();
            RefreshShieldToggleVisual();
            AFUiTheme.ClearChildren(_listContent);

            var session = GameSessionState.Instance;
            if (session == null) return;

            var unlocked = session.Profile?.UnlockedSkinIds ?? new List<string> { "skin_classic_farmer" };
            string equipped = session.Profile?.EquippedSkinId ?? "skin_classic_farmer";
            bool endingDone = session.MyHomestead?.FarmProgress?.FarmEndingCompleted ?? false;

            foreach (var kvp in GameCatalog.Skins)
            {
                var skin = kvp.Value;
                bool isFree = skin.BuyPrice <= 0 && !skin.RequiresFarmEnding;
                bool isUnlocked = unlocked.Contains(skin.Id) || isFree;
                bool isEquipped = string.Equals(equipped, skin.Id, StringComparison.Ordinal);

                var card = AFUiTheme.CreatePanel(_listContent, $"Skin_{skin.Id}", AFUiTheme.CardBackground, true, isEquipped ? AFUiTheme.BorderGold : AFUiTheme.BorderSubtle);
                card.gameObject.AddComponent<LayoutElement>().preferredHeight = 68f;
                var row = card.gameObject.AddComponent<HorizontalLayoutGroup>();
                row.padding = new RectOffset(12, 12, 8, 8);
                row.spacing = 12f;
                row.childControlWidth = true;
                row.childControlHeight = true;
                row.childForceExpandWidth = false;

                Color swatchCol = AFUiTheme.ButtonActive;
                if (ColorUtility.TryParseHtmlString(skin.TorsoColorHex, out var parsedCol))
                {
                    swatchCol = parsedCol;
                }
                var swatch = AFUiTheme.CreatePanel(card, "Swatch", swatchCol, true, AFUiTheme.BorderGold);
                var swLe = swatch.gameObject.AddComponent<LayoutElement>();
                swLe.minWidth = 42f;
                swLe.preferredWidth = 42f;

                var infoCol = AFUiTheme.CreateRect(card, "Info");
                infoCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                var infoVlg = infoCol.gameObject.AddComponent<VerticalLayoutGroup>();
                infoVlg.spacing = 2f;
                infoVlg.childControlWidth = true;
                infoVlg.childControlHeight = true;
                infoVlg.childForceExpandWidth = true;

                string title = LocalizationManager.GetSkinName(skin.Id);
                if (isFree) title += $"  [{LocalizationManager.Get("ui.skin_free_tag")}]";
                var nameTxt = AFUiTheme.CreateText(infoCol, "Name", title, 15f, true, isEquipped ? AFUiTheme.TextGold : AFUiTheme.TextPrimary);
                nameTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

                string desc = LocalizationManager.Get($"skin.{skin.Id}.desc");
                var descTxt = AFUiTheme.CreateText(infoCol, "Desc", desc, 12f, false, AFUiTheme.TextSecondary);
                descTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

                string capturedId = skin.Id;
                if (isEquipped)
                {
                    AFUiTheme.CreateButton(card, "ActionBtn", LocalizationManager.Get("ui.skin_equipped"), AFUiTheme.ButtonSuccess, null, width: 170f, height: 40f, fontSize: 13f);
                }
                else if (isUnlocked)
                {
                    AFUiTheme.CreateButton(card, "ActionBtn", LocalizationManager.Get("ui.equip_skin"), AFUiTheme.ButtonActive, () => _ = EquipSkinAsync(capturedId), width: 170f, height: 40f, fontSize: 13f);
                }
                else if (skin.RequiresFarmEnding && !endingDone)
                {
                    AFUiTheme.CreateButton(card, "ActionBtn", LocalizationManager.Get("ui.skin_ending_lock"), AFUiTheme.ButtonMuted, null, width: 170f, height: 40f, fontSize: 12f);
                }
                else
                {
                    string buyText = $"{LocalizationManager.Get("ui.buy")} ({skin.BuyPrice}g)";
                    AFUiTheme.CreateButton(card, "ActionBtn", buyText, AFUiTheme.ButtonDefault, () => _ = UnlockAndEquipSkinAsync(capturedId), width: 170f, height: 40f, fontSize: 13f);
                }
            }
        }

        private async Task EquipSkinAsync(string skinId)
        {
            var session = GameSessionState.Instance;
            if (session == null) return;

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
                    session.SetStatus(res.Error?.Message ?? "Failed to equip skin");
                }
            }
            else if (session.EquipSkinOffline(skinId, out string err))
            {
                AudioSettingsManager.PlayClick();
                session.SetStatus(LocalizationManager.Format("status.SKIN_EQUIPPED", LocalizationManager.GetSkinName(skinId)));
            }
            else
            {
                session.SetStatus(err);
            }

            if (IsOpen) RefreshList();
        }

        private async Task UnlockAndEquipSkinAsync(string skinId)
        {
            var session = GameSessionState.Instance;
            if (session == null) return;

            if (session.IsAuthenticated)
            {
                var client = new BackendRestClient(session.BackendBaseUrl);
                client.SetAuthToken(session.JwtToken);
                var res = await client.UnlockSkinAsync(skinId);
                if (res.Success && res.Data != null)
                {
                    session.SetProfile(res.Data);
                    AudioSettingsManager.PlayCraftSuccess();
                    session.SetStatus(LocalizationManager.Format("status.SKIN_UNLOCKED", LocalizationManager.GetSkinName(skinId)));
                }
                else
                {
                    session.SetStatus(res.Error?.Message ?? "Failed to unlock skin");
                }
            }
            else if (session.UnlockSkinOffline(skinId, out string err))
            {
                AudioSettingsManager.PlayCraftSuccess();
                session.SetStatus(LocalizationManager.Format("status.SKIN_UNLOCKED", LocalizationManager.GetSkinName(skinId)));
            }
            else
            {
                session.SetStatus(LocalizationManager.GetErrorMessage(err));
            }

            if (IsOpen) RefreshList();
        }
    }
}

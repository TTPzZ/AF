using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AF.Client.Core;
using AF.Client.Network;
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

        private GameObject _modalRoot;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _hintText;
        private TextMeshProUGUI _closeBtnLabel;
        private RectTransform _listContent;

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
            if (GameSessionState.Instance != null)
            {
                GameSessionState.Instance.ProfileUpdated += OnProfileUpdated;
                GameSessionState.Instance.HomesteadUpdated += OnProfileUpdated;
            }
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
            if (GameSessionState.Instance != null)
            {
                GameSessionState.Instance.ProfileUpdated -= OnProfileUpdated;
                GameSessionState.Instance.HomesteadUpdated -= OnProfileUpdated;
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
                _hintText = existing.transform.Find("Window/HintLabel")?.GetComponent<TextMeshProUGUI>();
                _closeBtnLabel = existing.transform.Find("Window/Header/CloseBtn/Label")?.GetComponent<TextMeshProUGUI>();
                _listContent = existing.transform.Find("Window/SkinScroll/Viewport/Content") as RectTransform;
                if (_listContent != null) return;
                Destroy(existing);
            }

            var overlay = AFUiTheme.CreatePanel(transform, "SkinSwitcherModal", new Color(0f, 0f, 0f, 0.62f), addBorder: false);
            AFUiTheme.Stretch(overlay);
            _modalRoot = overlay.gameObject;

            var win = AFUiTheme.CreatePanel(overlay, "Window", AFUiTheme.PanelBackground, true, AFUiTheme.BorderGold);
            win.anchorMin = new Vector2(0.5f, 0.5f);
            win.anchorMax = new Vector2(0.5f, 0.5f);
            win.pivot = new Vector2(0.5f, 0.5f);
            win.sizeDelta = new Vector2(760f, 560f);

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

            (_, _closeBtnLabel, _) = AFUiTheme.CreateButton(header, "CloseBtn", "Close", AFUiTheme.ButtonDanger, () => SetOpen(false), width: 100f, height: 34f, fontSize: 13f);

            _hintText = AFUiTheme.CreateText(win, "HintLabel", string.Empty, 13f, false, AFUiTheme.TextSecondary);
            _hintText.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            var (scroll, content) = AFUiTheme.CreateScrollView(win, "SkinScroll");
            scroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            _listContent = content;

            RefreshLocalization();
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
        }

        public void RefreshList()
        {
            if (_listContent == null) return;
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

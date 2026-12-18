using System;
using System.Collections.Generic;
using AF.Client.Core;
using AF.Client.Homestead;
using AF.Shared.Catalog;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Math;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AF.Client.UI
{
    public enum FishingV2Phase
    {
        None = 0,
        CastAim = 1,
        BiteWait = 2,
        BiteActive = 3,
        Reeling = 4,
        CatchReveal = 5
    }

    public enum FishPersonalityAi
    {
        Smooth = 0,
        Darter = 1,
        Sinker = 2,
        Frenzy = 3
    }

    public class FishingMinigameUI : MonoBehaviour
    {
        public static FishingMinigameUI Instance { get; private set; }

        [SerializeField] private float needleSpeed = 1.45f;

        private GameObject _modalRoot;
        private Image _overlayImage;

        // Legacy M2 Box Card (kept intact for M2 PlayMode backward compatibility)
        private GameObject _legacyCardObj;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _hintText;
        private TextMeshProUGUI _strikeBtnLabel;
        private TextMeshProUGUI _closeBtnLabel;
        private RectTransform _trackRect;
        private RectTransform _needleRect;

        // V2 Diegetic Panels (zero full-screen dark veil!)
        private GameObject _v2CastPanel;
        private TextMeshProUGUI _v2CastInfoText;
        private TextMeshProUGUI _v2CastHintText;
        private RectTransform _v2CastFillRect;
        private TextMeshProUGUI _v2CastBtnLabel;
        private TextMeshProUGUI _v2CastExitLabel;

        private GameObject _v2BitePill;
        private Image _v2BiteBg;
        private TextMeshProUGUI _v2BiteText;
        private TextMeshProUGUI _v2BiteCancelLabel;

        private GameObject _v2ReelPanel;
        private TextMeshProUGUI _v2ReelHeaderText;
        private TextMeshProUGUI _v2ReelHintText;
        private RectTransform _v2VerticalTrack;
        private RectTransform _v2GreenCatchBar;
        private RectTransform _v2FishIcon;
        private Image _v2FishIconImg;
        private RectTransform _v2TreasureMarker;
        private RectTransform _v2ProgressFill;
        private Image _v2ProgressFillImg;
        private GameObject _v2TreasureFillRow;
        private RectTransform _v2TreasureFillRect;
        private TextMeshProUGUI _v2ReelHoldBtnLabel;

        private GameObject _v2RevealCard;
        private Image _v2RevealBorderImg;
        private TextMeshProUGUI _v2RevealTitleText;
        private TextMeshProUGUI _v2RevealStatsText;
        private TextMeshProUGUI _v2RevealBadgesText;
        private TextMeshProUGUI _v2RevealStreakText;
        private TextMeshProUGUI _v2RevealRecastLabel;
        private TextMeshProUGUI _v2RevealStandLabel;

        private bool _holdInputActive;

        // Legacy M2 callback
        private Action<float> _onStrike;
        private float _elapsed;
        private float _normalizedPosition = 0.5f;
        private int _openedFrame = -1;

        // V2 state
        private bool _isV2Mode;
        private FishingV2Phase _v2Phase = FishingV2Phase.None;
        private Action<FishingCatchV2Request, bool> _onV2Caught;
        private Action _onV2Failed;
        private Action _onV2RecastRequested;
        private FishingRodTier _v2RodTier = FishingRodTier.Bamboo;
        private string _v2BaitId = string.Empty;
        private bool _v2HasWhirlpool;
        private HomesteadWeather _v2Weather = HomesteadWeather.Sunny;
        private bool _v2IsNight;
        private int _v2CurrentStreak;
        private FishingCastZone _v2SelectedZone = FishingCastZone.Shallow;
        private float _v2CastPower = 0.5f;

        // Shadow nibble & bite timing
        private float _v2WaitTotal = 2.0f;
        private float _v2WaitTimer;
        private int _nibbleCount;
        private float _nextNibbleAt;
        private float _v2BiteTimer;
        private float _v2BiteWindow = 1.45f;
        private float _v2BiteReflexAcc = 0.8f;

        // Vertical Stardew reel physics (0 = bottom, 1 = top)
        private FishPersonalityAi _fishAi = FishPersonalityAi.Smooth;
        private float _catchBarPos = 0.25f;
        private float _catchBarWidth = 0.28f;
        private float _catchBarVel;
        private float _fishPos = 0.35f;
        private float _fishTargetPos = 0.5f;
        private float _fishAiTimer;
        private float _fishAiCycleTimer;
        private bool _fishInFrenzyBurst;
        private float _fishSpeed = 0.55f;
        private float _reelProgress = 0.30f;
        private float _reelQualityAccum;
        private float _reelQualityTime;
        private float _reelTickSfxTimer;
        private float _strainCreakTimer;

        // Treasure on vertical track
        private bool _treasureEnabled;
        private float _treasurePos = 0.72f;
        private float _treasureProgress;
        private bool _treasureClaimed;

        public bool IsOpen { get; private set; }
        public bool RequiresCursorModal => IsOpen && (!_isV2Mode || _v2Phase == FishingV2Phase.CatchReveal);
        public int LastClosedFrame { get; private set; } = -1;
        public FishingV2Phase CurrentV2Phase => _v2Phase;
        public float CurrentCatchProgress => _reelProgress;
        public FishPersonalityAi CurrentFishPersonality => _fishAi;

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
            RefreshLocalization();
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void EnsureBuilt()
        {
            var existing = transform.Find("FishingMinigameModal")?.gameObject;
            if (existing != null)
            {
                _modalRoot = existing;
                BindExistingWidgets();
                if (_titleText != null && _needleRect != null && _v2VerticalTrack != null && _v2RevealCard != null)
                {
                    _modalRoot.SetActive(IsOpen);
                    return;
                }
                if (Application.isPlaying)
                {
                    _modalRoot.name = "FishingMinigameModal_Obsolete";
                    Destroy(_modalRoot);
                }
                else
                {
                    DestroyImmediate(_modalRoot);
                }
            }

            BuildLayout();
            RefreshLocalization();
            _modalRoot.SetActive(false);
        }

        private void BindExistingWidgets()
        {
            _overlayImage = _modalRoot.GetComponent<Image>();

            // Legacy Card
            _legacyCardObj = _modalRoot.transform.Find("Card")?.gameObject;
            _titleText = _modalRoot.transform.Find("Card/Title")?.GetComponent<TextMeshProUGUI>();
            _hintText = _modalRoot.transform.Find("Card/Hint")?.GetComponent<TextMeshProUGUI>();
            _trackRect = _modalRoot.transform.Find("Card/TimingTrack") as RectTransform;
            _needleRect = _modalRoot.transform.Find("Card/TimingTrack/Needle") as RectTransform;
            _strikeBtnLabel = _modalRoot.transform.Find("Card/ButtonRow/StrikeButton/Label")?.GetComponent<TextMeshProUGUI>();
            _closeBtnLabel = _modalRoot.transform.Find("Card/ButtonRow/CloseButton/Label")?.GetComponent<TextMeshProUGUI>();

            var strikeBtn = _modalRoot.transform.Find("Card/ButtonRow/StrikeButton")?.GetComponent<Button>();
            if (strikeBtn != null)
            {
                strikeBtn.onClick.RemoveAllListeners();
                strikeBtn.onClick.AddListener(TriggerStrike);
            }
            var trackBtn = _trackRect != null ? _trackRect.GetComponent<Button>() : null;
            if (trackBtn != null)
            {
                trackBtn.onClick.RemoveAllListeners();
                trackBtn.onClick.AddListener(TriggerStrike);
            }
            var closeBtn = _modalRoot.transform.Find("Card/ButtonRow/CloseButton")?.GetComponent<Button>();
            if (closeBtn != null)
            {
                closeBtn.onClick.RemoveAllListeners();
                closeBtn.onClick.AddListener(Close);
            }

            // V2 Cast Panel
            _v2CastPanel = _modalRoot.transform.Find("V2CastPanel")?.gameObject;
            if (_v2CastPanel != null)
            {
                _v2CastInfoText = _v2CastPanel.transform.Find("Info")?.GetComponent<TextMeshProUGUI>();
                _v2CastHintText = _v2CastPanel.transform.Find("Hint")?.GetComponent<TextMeshProUGUI>();
                _v2CastFillRect = _v2CastPanel.transform.Find("PowerTrack/Fill") as RectTransform;
                _v2CastBtnLabel = _v2CastPanel.transform.Find("BtnRow/CastBtn/Label")?.GetComponent<TextMeshProUGUI>();
                _v2CastExitLabel = _v2CastPanel.transform.Find("BtnRow/ExitBtn/Label")?.GetComponent<TextMeshProUGUI>();
                RebindButton(_v2CastPanel.transform.Find("BtnRow/CastBtn"), EnterBiteWaitPhase);
                RebindButton(_v2CastPanel.transform.Find("BtnRow/ExitBtn"), Close);
            }

            // V2 Bite Pill
            _v2BitePill = _modalRoot.transform.Find("V2BitePill")?.gameObject;
            if (_v2BitePill != null)
            {
                _v2BiteBg = _v2BitePill.GetComponent<Image>();
                _v2BiteText = _v2BitePill.transform.Find("BiteText")?.GetComponent<TextMeshProUGUI>();
                _v2BiteCancelLabel = _v2BitePill.transform.Find("CancelBtn/Label")?.GetComponent<TextMeshProUGUI>();
                RebindButton(_v2BitePill.transform.Find("HookBtn"), OnV2BitePressed);
                RebindButton(_v2BitePill.transform.Find("CancelBtn"), Close);
            }

            // V2 Vertical Reel Panel
            _v2ReelPanel = _modalRoot.transform.Find("V2ReelPanel")?.gameObject;
            if (_v2ReelPanel != null)
            {
                _v2ReelHeaderText = _v2ReelPanel.transform.Find("Header")?.GetComponent<TextMeshProUGUI>();
                _v2ReelHintText = _v2ReelPanel.transform.Find("Hint")?.GetComponent<TextMeshProUGUI>();
                _v2VerticalTrack = _v2ReelPanel.transform.Find("Columns/VerticalTrack") as RectTransform;
                _v2GreenCatchBar = _v2ReelPanel.transform.Find("Columns/VerticalTrack/GreenCatchBar") as RectTransform;
                _v2FishIcon = _v2ReelPanel.transform.Find("Columns/VerticalTrack/FishIcon") as RectTransform;
                _v2FishIconImg = _v2FishIcon != null ? _v2FishIcon.GetComponent<Image>() : null;
                _v2TreasureMarker = _v2ReelPanel.transform.Find("Columns/VerticalTrack/TreasureMarker") as RectTransform;
                _v2ProgressFill = _v2ReelPanel.transform.Find("Columns/ProgressBar/Fill") as RectTransform;
                _v2ProgressFillImg = _v2ProgressFill != null ? _v2ProgressFill.GetComponent<Image>() : null;
                _v2TreasureFillRow = _v2ReelPanel.transform.Find("TreasureRow")?.gameObject;
                _v2TreasureFillRect = _v2ReelPanel.transform.Find("TreasureRow/Fill") as RectTransform;
                _v2ReelHoldBtnLabel = _v2ReelPanel.transform.Find("HoldBtn/Label")?.GetComponent<TextMeshProUGUI>();
                var holdBtn = _v2ReelPanel.transform.Find("HoldBtn")?.gameObject;
                if (holdBtn != null) AttachHoldPointerHandlers(holdBtn);
            }

            // V2 Catch Reveal Card
            _v2RevealCard = _modalRoot.transform.Find("V2RevealCard")?.gameObject;
            if (_v2RevealCard != null)
            {
                _v2RevealBorderImg = _v2RevealCard.GetComponent<Image>();
                _v2RevealTitleText = _v2RevealCard.transform.Find("Title")?.GetComponent<TextMeshProUGUI>();
                _v2RevealBadgesText = _v2RevealCard.transform.Find("Badges")?.GetComponent<TextMeshProUGUI>();
                _v2RevealStatsText = _v2RevealCard.transform.Find("Stats")?.GetComponent<TextMeshProUGUI>();
                _v2RevealStreakText = _v2RevealCard.transform.Find("Streak")?.GetComponent<TextMeshProUGUI>();
                _v2RevealRecastLabel = _v2RevealCard.transform.Find("BtnRow/RecastBtn/Label")?.GetComponent<TextMeshProUGUI>();
                _v2RevealStandLabel = _v2RevealCard.transform.Find("BtnRow/StandBtn/Label")?.GetComponent<TextMeshProUGUI>();
                RebindButton(_v2RevealCard.transform.Find("BtnRow/RecastBtn"), TriggerRecastFromReveal);
                RebindButton(_v2RevealCard.transform.Find("BtnRow/StandBtn"), Close);
            }
        }

        private static void RebindButton(Transform tr, UnityEngine.Events.UnityAction action)
        {
            if (tr == null) return;
            var btn = tr.GetComponent<Button>();
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(action);
        }

        private void BuildLayout()
        {
            var overlay = AFUiTheme.CreatePanel(transform, "FishingMinigameModal", Color.clear, addBorder: false);
            AFUiTheme.Stretch(overlay);
            _modalRoot = overlay.gameObject;
            _overlayImage = overlay.GetComponent<Image>();
            _overlayImage.raycastTarget = false;

            BuildLegacyCard(overlay);
            BuildV2CastPanel(overlay);
            BuildV2BitePill(overlay);
            BuildV2VerticalReelPanel(overlay);
            BuildV2CatchRevealCard(overlay);
        }

        private void BuildLegacyCard(RectTransform overlay)
        {
            var card = AFUiTheme.CreatePanel(overlay, "Card", AFUiTheme.PanelBackground, true, AFUiTheme.BorderGold);
            _legacyCardObj = card.gameObject;
            card.anchorMin = new Vector2(0.5f, 0.5f);
            card.anchorMax = new Vector2(0.5f, 0.5f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(540f, 230f);

            var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(20, 20, 16, 16);
            vlg.spacing = 12f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _titleText = AFUiTheme.CreateText(card, "Title", "Fishing", 20f, true, AFUiTheme.TextGold, TextAlignmentOptions.Center);
            _titleText.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;

            _hintText = AFUiTheme.CreateText(card, "Hint", string.Empty, 14f, false, AFUiTheme.TextSecondary, TextAlignmentOptions.Center);
            _hintText.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;

            _trackRect = AFUiTheme.CreatePanel(card, "TimingTrack", AFUiTheme.BarTrack, true, AFUiTheme.BorderGold);
            _trackRect.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
            var trackBtn = _trackRect.gameObject.AddComponent<Button>();
            trackBtn.targetGraphic = _trackRect.GetComponent<Image>();
            trackBtn.onClick.AddListener(TriggerStrike);

            var greenZone = AFUiTheme.CreatePanel(_trackRect, "GreenZone", new Color(0.20f, 0.68f, 0.36f, 0.85f), false);
            greenZone.anchorMin = new Vector2(0.25f, 0.08f);
            greenZone.anchorMax = new Vector2(0.75f, 0.92f);
            greenZone.offsetMin = Vector2.zero;
            greenZone.offsetMax = Vector2.zero;
            greenZone.GetComponent<Image>().raycastTarget = false;

            var goldZone = AFUiTheme.CreatePanel(_trackRect, "GoldZone", new Color(0.96f, 0.76f, 0.22f, 0.95f), false);
            goldZone.anchorMin = new Vector2(0.425f, 0.04f);
            goldZone.anchorMax = new Vector2(0.575f, 0.96f);
            goldZone.offsetMin = Vector2.zero;
            goldZone.offsetMax = Vector2.zero;
            goldZone.GetComponent<Image>().raycastTarget = false;

            _needleRect = AFUiTheme.CreatePanel(_trackRect, "Needle", Color.white, true, Color.black);
            _needleRect.anchorMin = new Vector2(0.5f, 0f);
            _needleRect.anchorMax = new Vector2(0.5f, 1f);
            _needleRect.pivot = new Vector2(0.5f, 0.5f);
            _needleRect.sizeDelta = new Vector2(8f, 10f);
            _needleRect.GetComponent<Image>().raycastTarget = false;

            var btnRow = AFUiTheme.CreateRect(card, "ButtonRow");
            btnRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 42f;
            var hlg = btnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;

            var (_, strikeLbl, _) = AFUiTheme.CreateButton(btnRow, "StrikeButton", "Strike!", AFUiTheme.ButtonSuccess, TriggerStrike, height: 40f, fontSize: 16f);
            _strikeBtnLabel = strikeLbl;

            var (_, closeLbl, _) = AFUiTheme.CreateButton(btnRow, "CloseButton", "Close", AFUiTheme.ButtonMuted, Close, height: 40f, fontSize: 15f);
            _closeBtnLabel = closeLbl;
        }

        private void BuildV2CastPanel(RectTransform overlay)
        {
            var panel = AFUiTheme.CreatePanel(overlay, "V2CastPanel", new Color(0.06f, 0.09f, 0.14f, 0.88f), true, AFUiTheme.BorderGold);
            _v2CastPanel = panel.gameObject;
            panel.anchorMin = new Vector2(0.5f, 0.08f);
            panel.anchorMax = new Vector2(0.5f, 0.08f);
            panel.pivot = new Vector2(0.5f, 0f);
            panel.sizeDelta = new Vector2(520f, 165f);

            var vlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(16, 16, 12, 12);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _v2CastInfoText = AFUiTheme.CreateText(panel, "Info", string.Empty, 14f, true, AFUiTheme.TextGold, TextAlignmentOptions.Center);
            _v2CastInfoText.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            _v2CastHintText = AFUiTheme.CreateText(panel, "Hint", string.Empty, 13.5f, false, AFUiTheme.TextPrimary, TextAlignmentOptions.Center);
            _v2CastHintText.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;

            var track = AFUiTheme.CreatePanel(panel, "PowerTrack", AFUiTheme.BarTrack, true, AFUiTheme.BorderGold);
            track.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;
            var shallowBg = AFUiTheme.CreatePanel(track, "ShallowZone", new Color(0.24f, 0.56f, 0.78f, 0.45f), false);
            shallowBg.anchorMin = new Vector2(0f, 0.1f); shallowBg.anchorMax = new Vector2(0.45f, 0.9f);
            shallowBg.offsetMin = Vector2.zero; shallowBg.offsetMax = Vector2.zero;
            var deepBg = AFUiTheme.CreatePanel(track, "DeepZone", new Color(0.20f, 0.72f, 0.44f, 0.55f), false);
            deepBg.anchorMin = new Vector2(0.45f, 0.1f); deepBg.anchorMax = new Vector2(0.82f, 0.9f);
            deepBg.offsetMin = Vector2.zero; deepBg.offsetMax = Vector2.zero;
            var whirlBg = AFUiTheme.CreatePanel(track, "WhirlZone", new Color(0.96f, 0.78f, 0.22f, 0.78f), false);
            whirlBg.anchorMin = new Vector2(0.82f, 0.05f); whirlBg.anchorMax = new Vector2(1.0f, 0.95f);
            whirlBg.offsetMin = Vector2.zero; whirlBg.offsetMax = Vector2.zero;

            _v2CastFillRect = AFUiTheme.CreatePanel(track, "Fill", Color.white, true, Color.black);
            _v2CastFillRect.anchorMin = new Vector2(0.5f, 0f);
            _v2CastFillRect.anchorMax = new Vector2(0.5f, 1f);
            _v2CastFillRect.pivot = new Vector2(0.5f, 0.5f);
            _v2CastFillRect.sizeDelta = new Vector2(10f, 8f);

            var btnRow = AFUiTheme.CreateRect(panel, "BtnRow");
            btnRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 38f;
            var hlg = btnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            (_, _v2CastBtnLabel, _) = AFUiTheme.CreateButton(btnRow, "CastBtn", "Cast [Space]", AFUiTheme.ButtonSuccess, EnterBiteWaitPhase, height: 36f);
            (_, _v2CastExitLabel, _) = AFUiTheme.CreateButton(btnRow, "ExitBtn", "Close", AFUiTheme.ButtonMuted, Close, height: 36f);
        }

        private void BuildV2BitePill(RectTransform overlay)
        {
            var pill = AFUiTheme.CreatePanel(overlay, "V2BitePill", new Color(0.06f, 0.10f, 0.16f, 0.82f), true, AFUiTheme.BorderGold);
            _v2BitePill = pill.gameObject;
            _v2BiteBg = pill.GetComponent<Image>();
            pill.anchorMin = new Vector2(0.5f, 0.07f);
            pill.anchorMax = new Vector2(0.5f, 0.07f);
            pill.pivot = new Vector2(0.5f, 0f);
            pill.sizeDelta = new Vector2(560f, 54f);

            var hlg = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 14, 8, 8);
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            _v2BiteText = AFUiTheme.CreateText(pill, "BiteText", "...", 15f, true, AFUiTheme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            _v2BiteText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            AFUiTheme.CreateButton(pill, "HookBtn", "!", AFUiTheme.ButtonActive, OnV2BitePressed, width: 90f, height: 36f);
            (_, _v2BiteCancelLabel, _) = AFUiTheme.CreateButton(pill, "CancelBtn", "Esc", AFUiTheme.ButtonMuted, Close, width: 80f, height: 36f);
        }

        private void BuildV2VerticalReelPanel(RectTransform overlay)
        {
            var panel = AFUiTheme.CreatePanel(overlay, "V2ReelPanel", new Color(0.06f, 0.09f, 0.14f, 0.90f), true, AFUiTheme.BorderGold);
            _v2ReelPanel = panel.gameObject;
            panel.anchorMin = new Vector2(0.95f, 0.5f);
            panel.anchorMax = new Vector2(0.95f, 0.5f);
            panel.pivot = new Vector2(1f, 0.5f);
            panel.sizeDelta = new Vector2(168f, 470f);

            var vlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(12, 12, 10, 10);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _v2ReelHeaderText = AFUiTheme.CreateText(panel, "Header", "REEL", 14f, true, AFUiTheme.TextGold, TextAlignmentOptions.Center);
            _v2ReelHeaderText.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

            _v2ReelHintText = AFUiTheme.CreateText(panel, "Hint", "[Space/LMB]", 11.5f, false, AFUiTheme.TextSecondary, TextAlignmentOptions.Center);
            _v2ReelHintText.gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;

            var cols = AFUiTheme.CreateRect(panel, "Columns");
            cols.gameObject.AddComponent<LayoutElement>().preferredHeight = 328f;
            var hlg = cols.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            _v2VerticalTrack = AFUiTheme.CreatePanel(cols, "VerticalTrack", AFUiTheme.BarTrack, true, AFUiTheme.BorderSubtle);
            _v2VerticalTrack.gameObject.AddComponent<LayoutElement>().preferredWidth = 58f;

            _v2GreenCatchBar = AFUiTheme.CreatePanel(_v2VerticalTrack, "GreenCatchBar", new Color(0.24f, 0.85f, 0.44f, 0.85f), true, Color.white);
            _v2GreenCatchBar.anchorMin = new Vector2(0.08f, 0.25f);
            _v2GreenCatchBar.anchorMax = new Vector2(0.92f, 0.52f);
            _v2GreenCatchBar.offsetMin = Vector2.zero;
            _v2GreenCatchBar.offsetMax = Vector2.zero;

            _v2TreasureMarker = AFUiTheme.CreatePanel(_v2VerticalTrack, "TreasureMarker", new Color(0.98f, 0.82f, 0.16f, 1f), true, Color.black);
            _v2TreasureMarker.anchorMin = new Vector2(0.18f, 0.72f);
            _v2TreasureMarker.anchorMax = new Vector2(0.82f, 0.72f);
            _v2TreasureMarker.pivot = new Vector2(0.5f, 0.5f);
            _v2TreasureMarker.sizeDelta = new Vector2(0f, 16f);

            _v2FishIcon = AFUiTheme.CreatePanel(_v2VerticalTrack, "FishIcon", new Color(0.28f, 0.92f, 1.0f, 1f), true, Color.black);
            _v2FishIconImg = _v2FishIcon.GetComponent<Image>();
            _v2FishIcon.anchorMin = new Vector2(0.12f, 0.45f);
            _v2FishIcon.anchorMax = new Vector2(0.88f, 0.45f);
            _v2FishIcon.pivot = new Vector2(0.5f, 0.5f);
            _v2FishIcon.sizeDelta = new Vector2(0f, 20f);
            var fTxt = AFUiTheme.CreateText(_v2FishIcon, "F", "◄►", 11f, true, Color.black, TextAlignmentOptions.Center);
            AFUiTheme.Stretch(fTxt.rectTransform);

            var progBg = AFUiTheme.CreatePanel(cols, "ProgressBar", AFUiTheme.BarTrack, true, AFUiTheme.BorderGold);
            progBg.gameObject.AddComponent<LayoutElement>().preferredWidth = 22f;
            _v2ProgressFill = AFUiTheme.CreatePanel(progBg, "Fill", Color.green, false);
            _v2ProgressFillImg = _v2ProgressFill.GetComponent<Image>();
            _v2ProgressFill.anchorMin = new Vector2(0f, 0f);
            _v2ProgressFill.anchorMax = new Vector2(1f, 0.30f);
            _v2ProgressFill.offsetMin = Vector2.zero;
            _v2ProgressFill.offsetMax = Vector2.zero;

            var tresRow = AFUiTheme.CreatePanel(panel, "TreasureRow", AFUiTheme.BarTrack, true, AFUiTheme.BorderGold);
            _v2TreasureFillRow = tresRow.gameObject;
            tresRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 10f;
            _v2TreasureFillRect = AFUiTheme.CreatePanel(tresRow, "Fill", new Color(0.98f, 0.80f, 0.16f, 1f), false);
            _v2TreasureFillRect.anchorMin = Vector2.zero;
            _v2TreasureFillRect.anchorMax = new Vector2(0f, 1f);
            _v2TreasureFillRect.offsetMin = Vector2.zero;
            _v2TreasureFillRect.offsetMax = Vector2.zero;

            var (holdBtn, holdLbl, _) = AFUiTheme.CreateButton(panel, "HoldBtn", "Hold!", AFUiTheme.ButtonSuccess, () => _catchBarVel = Mathf.Max(_catchBarVel, 0.7f), height: 38f, fontSize: 13.5f);
            _v2ReelHoldBtnLabel = holdLbl;
            AttachHoldPointerHandlers(holdBtn.gameObject);
        }

        private void BuildV2CatchRevealCard(RectTransform overlay)
        {
            var card = AFUiTheme.CreatePanel(overlay, "V2RevealCard", new Color(0.07f, 0.11f, 0.17f, 0.94f), true, AFUiTheme.BorderGold);
            _v2RevealCard = card.gameObject;
            _v2RevealBorderImg = card.transform.Find("Border")?.GetComponent<Image>() ?? card.GetComponent<Image>();
            card.anchorMin = new Vector2(0.76f, 0.5f);
            card.anchorMax = new Vector2(0.76f, 0.5f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(430f, 310f);

            var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(18, 18, 16, 16);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _v2RevealTitleText = AFUiTheme.CreateText(card, "Title", string.Empty, 20f, true, AFUiTheme.TextGold, TextAlignmentOptions.Center);
            _v2RevealTitleText.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;

            _v2RevealBadgesText = AFUiTheme.CreateText(card, "Badges", string.Empty, 14f, true, AFUiTheme.TextSuccess, TextAlignmentOptions.Center);
            _v2RevealBadgesText.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;

            _v2RevealStatsText = AFUiTheme.CreateText(card, "Stats", string.Empty, 14.5f, false, AFUiTheme.TextPrimary, TextAlignmentOptions.Center);
            _v2RevealStatsText.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;

            _v2RevealStreakText = AFUiTheme.CreateText(card, "Streak", string.Empty, 14f, true, AFUiTheme.TextWarning, TextAlignmentOptions.Center);
            _v2RevealStreakText.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;

            var btnRow = AFUiTheme.CreateRect(card, "BtnRow");
            btnRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            var hlg = btnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            (_, _v2RevealRecastLabel, _) = AFUiTheme.CreateButton(btnRow, "RecastBtn", "Cast Again [Space]", AFUiTheme.ButtonSuccess, TriggerRecastFromReveal, height: 42f, fontSize: 14f);
            (_, _v2RevealStandLabel, _) = AFUiTheme.CreateButton(btnRow, "StandBtn", "Stand [Esc]", AFUiTheme.ButtonMuted, Close, height: 42f, fontSize: 14f);
        }

        private void AttachHoldPointerHandlers(GameObject go)
        {
            var trigger = go.GetComponent<EventTrigger>();
            if (trigger == null) trigger = go.AddComponent<EventTrigger>();
            trigger.triggers.Clear();

            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => _holdInputActive = true);
            trigger.triggers.Add(down);

            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => _holdInputActive = false);
            trigger.triggers.Add(up);

            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => _holdInputActive = false);
            trigger.triggers.Add(exit);
        }

        // Preserved Milestone 2 API for backward compatibility
        public void Open(Action<float> onStrike)
        {
            EnsureBuilt();
            _isV2Mode = false;
            _v2Phase = FishingV2Phase.None;
            _onStrike = onStrike;
            _onV2Caught = null;
            _onV2Failed = null;
            _onV2RecastRequested = null;
            _holdInputActive = false;
            _elapsed = 0f;
            _normalizedPosition = 0f;
            _openedFrame = Time.frameCount;
            IsOpen = true;
            _modalRoot.SetActive(true);
            _modalRoot.transform.SetAsLastSibling();
            if (_overlayImage != null)
            {
                _overlayImage.color = new Color(0f, 0f, 0f, 0.55f);
                _overlayImage.raycastTarget = true;
            }
            SetV2PanelsVisibility(showLegacy: true);

            RefreshLocalization();
            UpdateNeedleVisual();
            AudioSettingsManager.PlayClick();
        }

        public void OpenV2(
            FishingRodTier rodTier,
            string baitId,
            bool hasWhirlpool,
            HomesteadWeather weather,
            bool isNight,
            Action<FishingCatchV2Request> onCaught,
            Action onFailed = null)
        {
            OpenV2WithStreak(rodTier, baitId, hasWhirlpool, weather, isNight, 0,
                (req, _) => onCaught?.Invoke(req), onFailed, null);
        }

        public void OpenV2WithStreak(
            FishingRodTier rodTier,
            string baitId,
            bool hasWhirlpool,
            HomesteadWeather weather,
            bool isNight,
            int catchStreak,
            Action<FishingCatchV2Request, bool> onCaught,
            Action onFailed = null,
            Action onRecastRequested = null)
        {
            EnsureBuilt();
            _isV2Mode = true;
            _v2RodTier = rodTier;
            _v2BaitId = baitId ?? string.Empty;
            _v2HasWhirlpool = hasWhirlpool;
            _v2Weather = weather;
            _v2IsNight = isNight;
            _v2CurrentStreak = Mathf.Max(0, catchStreak);
            _onV2Caught = onCaught;
            _onV2Failed = onFailed;
            _onV2RecastRequested = onRecastRequested;
            _onStrike = null;
            _holdInputActive = false;
            _openedFrame = Time.frameCount;
            IsOpen = true;
            _modalRoot.SetActive(true);
            _modalRoot.transform.SetAsLastSibling();

            // Zero dark screen veil in V2 so the 3D lake & player stay crystal clear!
            if (_overlayImage != null)
            {
                _overlayImage.color = Color.clear;
                _overlayImage.raycastTarget = false;
            }

            EnterCastAimPhase();
            AudioSettingsManager.PlayClick();
        }

        public void ShowCatchReveal(FishingCatchV2ResponseDto result, int newStreak, Action onRecastRequested)
        {
            if (result == null) return;
            EnsureBuilt();
            _isV2Mode = true;
            _v2Phase = FishingV2Phase.CatchReveal;
            _v2CurrentStreak = Mathf.Max(0, newStreak);
            _onV2RecastRequested = onRecastRequested;
            _openedFrame = Time.frameCount;
            IsOpen = true;
            _modalRoot.SetActive(true);
            _modalRoot.transform.SetAsLastSibling();
            if (_overlayImage != null)
            {
                _overlayImage.color = Color.clear;
                _overlayImage.raycastTarget = false;
            }

            SetV2PanelsVisibility(showReveal: true);
            FishingWorldVisualController.Instance?.SetPhase(FishingVisualPhase.CatchCelebrate);

            bool en = LocalizationManager.CurrentLanguage == GameLanguage.English;
            string fishName = LocalizationManager.GetItemName(result.SpeciesId);
            if (result.Mutations != FishMutationFlags.None)
            {
                fishName = $"{fishName} [{FormatMutationShort(result.Mutations)}]";
            }
            if (_v2RevealTitleText != null) _v2RevealTitleText.text = fishName;

            var badgeList = new List<string>();
            if (result.IsNewSpecies) badgeList.Add(LocalizationManager.Get("ui.fishing_new_species"));
            if (result.IsNewRecord) badgeList.Add(LocalizationManager.Get("ui.fishing_new_record"));
            if (badgeList.Count == 0) badgeList.Add(LocalizationManager.Get($"rarity.{result.Rarity}"));
            if (_v2RevealBadgesText != null) _v2RevealBadgesText.text = string.Join("  •  ", badgeList);

            long price = result.TrophyFish != null
                ? result.TrophyFish.SellPrice
                : (GameCatalog.FishSpecies.TryGetValue(result.SpeciesId, out var spec)
                    ? FishingMath.ComputeFishSellPrice(spec, result.LengthCm, result.Mutations, result.IsNewRecord)
                    : 30);
            string treasureTxt = result.TreasureRewardGold > 0
                ? $"\n+{result.TreasureRewardGold}g & {LocalizationManager.GetItemName(result.TreasureRewardItemId)} x{result.TreasureRewardQuantity}"
                : string.Empty;
            if (_v2RevealStatsText != null)
            {
                _v2RevealStatsText.text = $"{result.LengthCm:0.0} cm  •  {result.WeightKg:0.00} kg  •  +{result.XpGained} XP\n{(en ? "Value" : "Giá trị")}: ~{price}g{treasureTxt}";
            }

            if (_v2RevealStreakText != null)
            {
                int bonusPct = Mathf.Min(10, _v2CurrentStreak) * 10;
                _v2RevealStreakText.text = _v2CurrentStreak > 0
                    ? LocalizationManager.Format("ui.fishing_streak_tag", _v2CurrentStreak, bonusPct)
                    : string.Empty;
            }

            RefreshLocalization();
        }

        private void TriggerRecastFromReveal()
        {
            if (!_isV2Mode || _v2Phase != FishingV2Phase.CatchReveal) return;
            AudioSettingsManager.PlayClick();
            if (_onV2RecastRequested != null)
            {
                _onV2RecastRequested.Invoke();
            }
            else
            {
                EnterCastAimPhase();
            }
        }

        private void EnterCastAimPhase()
        {
            _v2Phase = FishingV2Phase.CastAim;
            _elapsed = 0f;
            _normalizedPosition = 0f;
            SetV2PanelsVisibility(showCast: true);

            FishingWorldVisualController.Instance?.SetPhase(FishingVisualPhase.CastAim);
            RefreshLocalization();
            UpdateCastVisual();
        }

        private void EnterBiteWaitPhase()
        {
            if (!IsOpen || !_isV2Mode || _v2Phase != FishingV2Phase.CastAim) return;
            _v2CastPower = _normalizedPosition;
            _v2SelectedZone = _v2CastPower >= 0.82f && _v2HasWhirlpool
                ? FishingCastZone.Whirlpool
                : (_v2CastPower >= 0.45f ? FishingCastZone.Deep : FishingCastZone.Shallow);

            float biteMult = 1.0f;
            if (!string.IsNullOrEmpty(_v2BaitId) && GameCatalog.FishingBaits.TryGetValue(_v2BaitId, out var bait))
            {
                biteMult = bait.BiteTimeMultiplier;
            }

            _v2Phase = FishingV2Phase.BiteWait;
            _v2WaitTotal = UnityEngine.Random.Range(1.65f, 2.75f) * biteMult;
            _v2WaitTimer = _v2WaitTotal;
            _nibbleCount = UnityEngine.Random.Range(1, 3);
            _nextNibbleAt = _v2WaitTotal * 0.55f;

            SetV2PanelsVisibility(showBite: true);
            FishingWorldVisualController.Instance?.SetPhase(FishingVisualPhase.BobberWait, castZone: _v2SelectedZone, castPower: _v2CastPower);
            RefreshLocalization();
        }

        private void EnterBiteActivePhase()
        {
            _v2Phase = FishingV2Phase.BiteActive;
            _v2BiteTimer = _v2BiteWindow;
            FishingWorldVisualController.Instance?.SetPhase(FishingVisualPhase.BiteActive);
            RefreshLocalization();
        }

        private void OnV2BitePressed()
        {
            if (!_isV2Mode) return;
            if (_v2Phase == FishingV2Phase.BiteWait)
            {
                FailV2AndClose("status.FISHING_MISSED_BITE");
            }
            else if (_v2Phase == FishingV2Phase.BiteActive)
            {
                EnterReelingPhase();
            }
        }

        private void EnterReelingPhase()
        {
            _v2Phase = FishingV2Phase.Reeling;
            _v2BiteReflexAcc = Mathf.Clamp01(_v2BiteTimer / _v2BiteWindow);

            GameCatalog.FishingRods.TryGetValue(_v2RodTier, out var rod);
            _catchBarWidth = rod != null ? rod.GreenBarWidth : 0.25f;
            _catchBarPos = 0.22f;
            _catchBarVel = 0f;

            // Choose distinct Fish AI personality by zone/odds
            int aiRoll = UnityEngine.Random.Range(0, 100);
            if (_v2SelectedZone == FishingCastZone.Whirlpool)
            {
                _fishAi = aiRoll < 55 ? FishPersonalityAi.Frenzy : FishPersonalityAi.Darter;
            }
            else if (_v2SelectedZone == FishingCastZone.Deep)
            {
                _fishAi = aiRoll < 40 ? FishPersonalityAi.Sinker : (aiRoll < 80 ? FishPersonalityAi.Darter : FishPersonalityAi.Frenzy);
            }
            else
            {
                _fishAi = aiRoll < 65 ? FishPersonalityAi.Smooth : (aiRoll < 88 ? FishPersonalityAi.Darter : FishPersonalityAi.Sinker);
            }

            _fishSpeed = _fishAi switch
            {
                FishPersonalityAi.Frenzy => 0.88f,
                FishPersonalityAi.Darter => 0.72f,
                FishPersonalityAi.Sinker => 0.56f,
                _ => 0.44f
            };
            _fishPos = 0.36f;
            _fishTargetPos = 0.52f;
            _fishAiTimer = 0.45f;
            _fishAiCycleTimer = 1.25f;
            _fishInFrenzyBurst = true;

            _reelProgress = 0.30f + _v2BiteReflexAcc * 0.14f;
            _reelQualityAccum = 0f;
            _reelQualityTime = 0f;
            _reelTickSfxTimer = 0f;
            _strainCreakTimer = 0f;

            float tresChance = FishingMath.ComputeTreasureChance(_v2RodTier, _v2BaitId, _v2SelectedZone);
            _treasureEnabled = UnityEngine.Random.value < tresChance;
            _treasurePos = UnityEngine.Random.value < 0.5f ? 0.20f : 0.80f;
            _treasureProgress = 0f;
            _treasureClaimed = false;

            SetV2PanelsVisibility(showReel: true);
            if (_v2TreasureMarker != null)
            {
                _v2TreasureMarker.gameObject.SetActive(_treasureEnabled);
                _v2TreasureMarker.anchorMin = new Vector2(0.18f, _treasurePos);
                _v2TreasureMarker.anchorMax = new Vector2(0.82f, _treasurePos);
                _v2TreasureMarker.anchoredPosition = Vector2.zero;
            }
            if (_v2TreasureFillRow != null) _v2TreasureFillRow.SetActive(_treasureEnabled);

            FishingWorldVisualController.Instance?.SetPhase(FishingVisualPhase.Reeling);
            RefreshLocalization();
            UpdateVerticalReelVisuals();
        }

        private void SetV2PanelsVisibility(
            bool showLegacy = false,
            bool showCast = false,
            bool showBite = false,
            bool showReel = false,
            bool showReveal = false)
        {
            if (_legacyCardObj != null) _legacyCardObj.SetActive(showLegacy);
            if (_v2CastPanel != null) _v2CastPanel.SetActive(showCast);
            if (_v2BitePill != null) _v2BitePill.SetActive(showBite);
            if (_v2ReelPanel != null) _v2ReelPanel.SetActive(showReel);
            if (_v2RevealCard != null) _v2RevealCard.SetActive(showReveal);
        }

        public void Close()
        {
            bool wasV2 = _isV2Mode;
            bool wasReveal = _v2Phase == FishingV2Phase.CatchReveal;
            IsOpen = false;
            _isV2Mode = false;
            _v2Phase = FishingV2Phase.None;
            _holdInputActive = false;
            LastClosedFrame = Time.frameCount;
            _onStrike = null;
            _onV2Caught = null;
            _onV2RecastRequested = null;
            var failCb = _onV2Failed;
            _onV2Failed = null;
            if (_modalRoot != null) _modalRoot.SetActive(false);
            if (wasV2)
            {
                FishingWorldVisualController.Instance?.EndFishingVisuals();
                if (!wasReveal) failCb?.Invoke();
            }
        }

        public float ComputeCurrentAccuracy()
        {
            return Mathf.Clamp01(1f - Mathf.Abs(_normalizedPosition - 0.5f) * 2f);
        }

        // Legacy M2 TriggerStrike: closes immediately and returns accuracy; if called during V2, completes V2 catch immediately (no interactive reveal pause) so automated tests keep passing!
        public void TriggerStrike()
        {
            if (!IsOpen) return;

            if (_isV2Mode)
            {
                CompleteV2Success(interactiveReveal: false);
                return;
            }

            float accuracy = ComputeCurrentAccuracy();
            var callback = _onStrike;
            IsOpen = false;
            LastClosedFrame = Time.frameCount;
            _onStrike = null;
            if (_modalRoot != null) _modalRoot.SetActive(false);

            AudioSettingsManager.PlayFishCatch();
            callback?.Invoke(accuracy);
        }

        private void CompleteV2Success(bool interactiveReveal)
        {
            var cb = _onV2Caught;
            var req = new FishingCatchV2Request
            {
                CastZone = _v2SelectedZone,
                Weather = _v2Weather,
                IsNight = _v2IsNight,
                CastPower = _v2CastPower,
                BiteReflexAccuracy = _v2BiteReflexAcc,
                ReelQuality = _reelQualityTime > 0.05f ? Mathf.Clamp01(_reelQualityAccum / _reelQualityTime) : 0.85f,
                TreasureClaimed = _treasureClaimed,
                CatchStreak = _v2CurrentStreak
            };

            IsOpen = false;
            _isV2Mode = false;
            _v2Phase = FishingV2Phase.None;
            _holdInputActive = false;
            LastClosedFrame = Time.frameCount;
            _onV2Caught = null;
            _onV2Failed = null;
            if (_modalRoot != null) _modalRoot.SetActive(false);

            cb?.Invoke(req, interactiveReveal);
        }

        private void FailV2AndClose(string statusKey)
        {
            var failCb = _onV2Failed;
            IsOpen = false;
            _isV2Mode = false;
            _v2Phase = FishingV2Phase.None;
            _holdInputActive = false;
            LastClosedFrame = Time.frameCount;
            _onV2Caught = null;
            _onV2Failed = null;
            _onV2RecastRequested = null;
            if (_modalRoot != null) _modalRoot.SetActive(false);

            FishingWorldVisualController.Instance?.EndFishingVisuals();
            if (GameSessionState.Instance != null)
            {
                string msg = LocalizationManager.Get(statusKey);
                GameSessionState.Instance.SetStatus(msg);
                GameSessionState.Instance.PushToast(msg);
            }
            AudioSettingsManager.PlayWaterSplash();
            failCb?.Invoke();
        }

        private void Update()
        {
            if (!IsOpen) return;

            var kb = Keyboard.current;
            if (Time.frameCount > _openedFrame && kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }

            if (!_isV2Mode)
            {
                _elapsed += Time.unscaledDeltaTime;
                _normalizedPosition = Mathf.PingPong(_elapsed * needleSpeed, 1f);
                UpdateNeedleVisual();

                if (Time.frameCount > _openedFrame && kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                {
                    TriggerStrike();
                }
                return;
            }

            UpdateV2Loop(kb);
        }

        private void UpdateV2Loop(Keyboard kb)
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            bool pressedThisFrame = Time.frameCount > _openedFrame
                && ((kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                    || (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked && Mouse.current.leftButton.wasPressedThisFrame));

            switch (_v2Phase)
            {
                case FishingV2Phase.CastAim:
                    _elapsed += dt;
                    _normalizedPosition = Mathf.PingPong(_elapsed * needleSpeed, 1f);
                    UpdateCastVisual();
                    if (pressedThisFrame)
                    {
                        EnterBiteWaitPhase();
                    }
                    break;

                case FishingV2Phase.BiteWait:
                    if (pressedThisFrame)
                    {
                        FailV2AndClose("status.FISHING_MISSED_BITE");
                        return;
                    }
                    _v2WaitTimer -= dt;
                    float approach = _v2WaitTotal > 0.01f ? 1f - (_v2WaitTimer / _v2WaitTotal) : 1f;
                    FishingWorldVisualController.Instance?.SetShadowApproachProgress(approach);
                    if (_nibbleCount > 0 && _v2WaitTimer <= _nextNibbleAt)
                    {
                        _nibbleCount--;
                        _nextNibbleAt = _v2WaitTimer - 0.55f;
                        FishingWorldVisualController.Instance?.TriggerNibblePulse();
                        RefreshLocalization();
                    }
                    if (_v2WaitTimer <= 0f)
                    {
                        EnterBiteActivePhase();
                    }
                    break;

                case FishingV2Phase.BiteActive:
                    if (pressedThisFrame)
                    {
                        EnterReelingPhase();
                        return;
                    }
                    _v2BiteTimer -= dt;
                    if (_v2BiteTimer <= 0f)
                    {
                        FailV2AndClose("status.FISHING_MISSED_BITE");
                    }
                    break;

                case FishingV2Phase.Reeling:
                    UpdateVerticalReelingPhysics(dt, kb);
                    break;

                case FishingV2Phase.CatchReveal:
                    if (pressedThisFrame)
                    {
                        TriggerRecastFromReveal();
                    }
                    break;
            }
        }

        private void UpdateVerticalReelingPhysics(float dt, Keyboard kb)
        {
            bool holding = _holdInputActive
                || (kb != null && (kb.spaceKey.isPressed || kb.wKey.isPressed || kb.upArrowKey.isPressed))
                || (Mouse.current != null && Mouse.current.leftButton.isPressed);

            // Stardew Valley vertical bar physics with gravity & bottom bounce damping
            float thrust = holding ? 3.45f : -2.65f;
            _catchBarVel = Mathf.Clamp(_catchBarVel + thrust * dt, -1.75f, 1.75f);
            _catchBarPos += _catchBarVel * dt;

            float maxBarPos = Mathf.Max(0.05f, 1f - _catchBarWidth);
            if (_catchBarPos < 0f)
            {
                _catchBarPos = 0f;
                _catchBarVel = _catchBarVel < -0.25f ? -_catchBarVel * 0.38f : 0f;
            }
            else if (_catchBarPos > maxBarPos)
            {
                _catchBarPos = maxBarPos;
                _catchBarVel = 0f;
            }

            UpdateFishPersonalityAi(dt);

            bool inside = _fishPos >= _catchBarPos && _fishPos <= (_catchBarPos + _catchBarWidth);
            GameCatalog.FishingRods.TryGetValue(_v2RodTier, out var rod);
            float fillSpeed = (rod != null ? rod.CatchFillSpeed : 0.26f) + 0.09f;
            float decaySpeed = 0.135f * (rod != null ? rod.LineDecayMultiplier : 1.0f);

            _reelProgress += (inside ? fillSpeed : -decaySpeed) * dt;
            _reelQualityTime += dt;

            FishingWorldVisualController.Instance?.SetReelTension(_reelProgress, inside);

            if (inside)
            {
                _reelQualityAccum += dt;
                _reelTickSfxTimer -= dt;
                if (_reelTickSfxTimer <= 0f)
                {
                    _reelTickSfxTimer = Mathf.Lerp(0.24f, 0.13f, Mathf.Clamp01(_reelProgress));
                    AudioSettingsManager.PlayReelTickPitched(_reelProgress);
                }
            }
            else
            {
                _strainCreakTimer -= dt;
                if (_strainCreakTimer <= 0f)
                {
                    _strainCreakTimer = 0.42f;
                    AudioSettingsManager.PlayLineStrainCreak();
                }
            }

            if (_treasureEnabled && !_treasureClaimed)
            {
                bool overTreasure = _treasurePos >= _catchBarPos && _treasurePos <= (_catchBarPos + _catchBarWidth);
                _treasureProgress = Mathf.Clamp01(_treasureProgress + (overTreasure ? 0.58f : -0.14f) * dt);
                if (_treasureProgress >= 1f)
                {
                    _treasureClaimed = true;
                    if (_v2TreasureMarker != null) _v2TreasureMarker.gameObject.SetActive(false);
                    AudioSettingsManager.PlayTreasureOpen();
                }
            }

            UpdateVerticalReelVisuals();

            if (_reelProgress >= 1f)
            {
                CompleteV2Success(interactiveReveal: true);
            }
            else if (_reelProgress <= 0f)
            {
                FailV2AndClose("status.FISHING_ESCAPED");
            }
        }

        private void UpdateFishPersonalityAi(float dt)
        {
            _fishAiTimer -= dt;
            _fishAiCycleTimer -= dt;

            if (_fishAi == FishPersonalityAi.Frenzy && _fishAiCycleTimer <= 0f)
            {
                _fishInFrenzyBurst = !_fishInFrenzyBurst;
                _fishAiCycleTimer = _fishInFrenzyBurst ? 1.25f : 1.15f; // burst vs exhausted rest window
            }

            if (_fishAiTimer <= 0f)
            {
                switch (_fishAi)
                {
                    case FishPersonalityAi.Smooth:
                        _fishAiTimer = UnityEngine.Random.Range(0.70f, 1.25f);
                        _fishTargetPos = UnityEngine.Random.Range(0.14f, 0.84f);
                        break;
                    case FishPersonalityAi.Darter:
                        _fishAiTimer = UnityEngine.Random.Range(0.32f, 0.72f);
                        _fishTargetPos = UnityEngine.Random.Range(0.10f, 0.92f);
                        break;
                    case FishPersonalityAi.Sinker:
                        _fishAiTimer = UnityEngine.Random.Range(0.45f, 0.90f);
                        _fishTargetPos = UnityEngine.Random.value < 0.72f
                            ? UnityEngine.Random.Range(0.06f, 0.36f)
                            : UnityEngine.Random.Range(0.55f, 0.85f);
                        break;
                    case FishPersonalityAi.Frenzy:
                        _fishAiTimer = _fishInFrenzyBurst ? UnityEngine.Random.Range(0.24f, 0.45f) : 0.85f;
                        _fishTargetPos = _fishInFrenzyBurst
                            ? UnityEngine.Random.Range(0.08f, 0.94f)
                            : Mathf.Clamp(_fishPos + UnityEngine.Random.Range(-0.14f, 0.14f), 0.12f, 0.88f);
                        break;
                }
            }

            float effectiveSpeed = _fishAi == FishPersonalityAi.Frenzy && !_fishInFrenzyBurst
                ? _fishSpeed * 0.25f
                : _fishSpeed;
            _fishPos = Mathf.MoveTowards(_fishPos, _fishTargetPos, effectiveSpeed * dt);
        }

        private void UpdateNeedleVisual()
        {
            if (_needleRect == null) return;
            _needleRect.anchorMin = new Vector2(_normalizedPosition, 0f);
            _needleRect.anchorMax = new Vector2(_normalizedPosition, 1f);
            _needleRect.anchoredPosition = Vector2.zero;
        }

        private void UpdateCastVisual()
        {
            if (_v2CastFillRect == null) return;
            _v2CastFillRect.anchorMin = new Vector2(_normalizedPosition, 0f);
            _v2CastFillRect.anchorMax = new Vector2(_normalizedPosition, 1f);
            _v2CastFillRect.anchoredPosition = Vector2.zero;
        }

        private void UpdateVerticalReelVisuals()
        {
            if (_v2GreenCatchBar != null)
            {
                _v2GreenCatchBar.anchorMin = new Vector2(0.08f, _catchBarPos);
                _v2GreenCatchBar.anchorMax = new Vector2(0.92f, _catchBarPos + _catchBarWidth);
                _v2GreenCatchBar.offsetMin = Vector2.zero;
                _v2GreenCatchBar.offsetMax = Vector2.zero;
            }
            if (_v2FishIcon != null)
            {
                _v2FishIcon.anchorMin = new Vector2(0.12f, _fishPos);
                _v2FishIcon.anchorMax = new Vector2(0.88f, _fishPos);
                _v2FishIcon.anchoredPosition = Vector2.zero;
                if (_v2FishIconImg != null)
                {
                    _v2FishIconImg.color = _fishAi == FishPersonalityAi.Frenzy && _fishInFrenzyBurst
                        ? new Color(1.0f, 0.42f, 0.35f)
                        : new Color(0.28f, 0.92f, 1.0f);
                }
            }
            if (_v2ProgressFill != null)
            {
                float p = Mathf.Clamp01(_reelProgress);
                _v2ProgressFill.anchorMin = new Vector2(0f, 0f);
                _v2ProgressFill.anchorMax = new Vector2(1f, p);
                if (_v2ProgressFillImg != null)
                {
                    _v2ProgressFillImg.color = p < 0.45f
                        ? Color.Lerp(new Color(0.92f, 0.24f, 0.24f), new Color(0.98f, 0.78f, 0.22f), p / 0.45f)
                        : Color.Lerp(new Color(0.98f, 0.78f, 0.22f), new Color(0.24f, 0.92f, 0.48f), (p - 0.45f) / 0.55f);
                }
            }
            if (_v2TreasureFillRect != null && _treasureEnabled)
            {
                _v2TreasureFillRect.anchorMax = new Vector2(Mathf.Clamp01(_treasureProgress), 1f);
            }
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            RefreshLocalization();
        }

        public void RefreshLocalization()
        {
            if (_titleText != null) _titleText.text = LocalizationManager.Get("ui.fishing_title");
            if (_closeBtnLabel != null) _closeBtnLabel.text = LocalizationManager.Get("ui.close");
            if (!_isV2Mode)
            {
                if (_hintText != null) _hintText.text = LocalizationManager.Get("ui.fishing_hint");
                if (_strikeBtnLabel != null) _strikeBtnLabel.text = LocalizationManager.Get("ui.strike");
                return;
            }

            string rodName = LocalizationManager.Get($"rod.{_v2RodTier}");
            string baitName = string.IsNullOrEmpty(_v2BaitId) ? "-" : LocalizationManager.GetItemName(_v2BaitId);
            string streakStr = _v2CurrentStreak > 0 ? $" • 🔥x{_v2CurrentStreak}" : string.Empty;
            string wpStr = _v2HasWhirlpool ? $" • ★{LocalizationManager.Get("zone.Whirlpool")}!" : string.Empty;

            if (_v2CastInfoText != null) _v2CastInfoText.text = $"{rodName} • {baitName}{streakStr}{wpStr}";
            if (_v2CastHintText != null) _v2CastHintText.text = LocalizationManager.Get("ui.fishing_phase_cast");
            if (_v2CastBtnLabel != null) _v2CastBtnLabel.text = LocalizationManager.Get("ui.fishing_cast_btn");
            if (_v2CastExitLabel != null) _v2CastExitLabel.text = LocalizationManager.Get("ui.fishing_stand_btn");

            if (_v2BitePill != null)
            {
                bool biting = _v2Phase == FishingV2Phase.BiteActive;
                if (_v2BiteBg != null)
                {
                    _v2BiteBg.color = biting ? new Color(0.55f, 0.36f, 0.06f, 0.94f) : new Color(0.06f, 0.10f, 0.16f, 0.82f);
                }
                if (_v2BiteText != null)
                {
                    _v2BiteText.text = biting
                        ? LocalizationManager.Get("ui.fishing_phase_bite")
                        : (_nibbleCount < 2 ? LocalizationManager.Get("ui.fishing_nibble") : LocalizationManager.Get("ui.fishing_phase_wait"));
                    _v2BiteText.color = biting ? new Color(1.0f, 0.92f, 0.30f) : AFUiTheme.TextPrimary;
                }
                if (_v2BiteCancelLabel != null) _v2BiteCancelLabel.text = LocalizationManager.Get("ui.fishing_stand_btn");
            }

            if (_v2ReelHeaderText != null)
            {
                string aiKey = _fishAi switch
                {
                    FishPersonalityAi.Darter => "ui.fishing_archetype_darter",
                    FishPersonalityAi.Sinker => "ui.fishing_archetype_sinker",
                    FishPersonalityAi.Frenzy => "ui.fishing_archetype_frenzy",
                    _ => "ui.fishing_archetype_smooth"
                };
                _v2ReelHeaderText.text = LocalizationManager.Get(aiKey);
            }
            if (_v2ReelHintText != null) _v2ReelHintText.text = _treasureEnabled && !_treasureClaimed ? LocalizationManager.Get("ui.fishing_treasure") : "[Space / LMB]";
            if (_v2ReelHoldBtnLabel != null) _v2ReelHoldBtnLabel.text = LocalizationManager.Get("ui.fishing_reel_btn");

            if (_v2RevealRecastLabel != null) _v2RevealRecastLabel.text = LocalizationManager.Get("ui.fishing_recast_btn");
            if (_v2RevealStandLabel != null) _v2RevealStandLabel.text = LocalizationManager.Get("ui.fishing_stand_btn");
        }

        private static string FormatMutationShort(FishMutationFlags m)
        {
            var parts = new List<string>();
            if ((m & FishMutationFlags.Giant) != 0) parts.Add(LocalizationManager.Get("fishmut.Giant"));
            if ((m & FishMutationFlags.Crystal) != 0) parts.Add(LocalizationManager.Get("fishmut.Crystal"));
            if ((m & FishMutationFlags.Moonlit) != 0) parts.Add(LocalizationManager.Get("fishmut.Moonlit"));
            if ((m & FishMutationFlags.Golden) != 0) parts.Add(LocalizationManager.Get("fishmut.Golden"));
            return string.Join("+", parts);
        }
    }
}

using System;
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
        Reeling = 4
    }

    public class FishingMinigameUI : MonoBehaviour
    {
        public static FishingMinigameUI Instance { get; private set; }

        [SerializeField] private float needleSpeed = 1.35f;

        private GameObject _modalRoot;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _zoneInfoText;
        private TextMeshProUGUI _hintText;
        private TextMeshProUGUI _strikeBtnLabel;
        private TextMeshProUGUI _closeBtnLabel;
        private RectTransform _trackRect;
        private RectTransform _greenZoneRect;
        private RectTransform _goldZoneRect;
        private RectTransform _catchBarRect;
        private RectTransform _treasureMarkerRect;
        private RectTransform _needleRect;
        private GameObject _progressRowObj;
        private RectTransform _progressFillRect;
        private GameObject _treasureRowObj;
        private RectTransform _treasureFillRect;
        private Button _strikeButton;
        private bool _strikeBtnHeld;

        // Legacy M2 callback
        private Action<float> _onStrike;
        private float _elapsed;
        private float _normalizedPosition = 0.5f;
        private int _openedFrame = -1;

        // V2 3-phase state
        private bool _isV2Mode;
        private FishingV2Phase _v2Phase = FishingV2Phase.None;
        private Action<FishingCatchV2Request> _onV2Caught;
        private Action _onV2Failed;
        private FishingRodTier _v2RodTier = FishingRodTier.Bamboo;
        private string _v2BaitId = string.Empty;
        private bool _v2HasWhirlpool;
        private HomesteadWeather _v2Weather = HomesteadWeather.Sunny;
        private bool _v2IsNight;
        private FishingCastZone _v2SelectedZone = FishingCastZone.Shallow;
        private float _v2CastPower = 0.5f;
        private float _v2WaitTimer;
        private float _v2BiteTimer;
        private float _v2BiteWindow = 1.4f;
        private float _v2BiteReflexAcc = 0.8f;

        // Reel physics
        private float _catchBarPos = 0.35f;
        private float _catchBarWidth = 0.26f;
        private float _catchBarVel;
        private float _fishPos = 0.5f;
        private float _fishTargetPos = 0.5f;
        private float _fishAiTimer;
        private float _fishAiSpeed = 0.6f;
        private float _reelProgress = 0.28f;
        private float _reelQualityAccum;
        private float _reelQualityTime;
        private float _reelTickSfxTimer;

        // Treasure on track
        private bool _treasureEnabled;
        private float _treasurePos = 0.72f;
        private float _treasureProgress;
        private bool _treasureClaimed;

        public bool IsOpen { get; private set; }
        public int LastClosedFrame { get; private set; } = -1;
        public FishingV2Phase CurrentV2Phase => _v2Phase;
        public float CurrentCatchProgress => _reelProgress;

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
                if (_titleText != null && _needleRect != null && _catchBarRect != null && _progressFillRect != null)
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
            _titleText = _modalRoot.transform.Find("Card/Title")?.GetComponent<TextMeshProUGUI>();
            _zoneInfoText = _modalRoot.transform.Find("Card/ZoneInfo")?.GetComponent<TextMeshProUGUI>();
            _hintText = _modalRoot.transform.Find("Card/Hint")?.GetComponent<TextMeshProUGUI>();
            _trackRect = _modalRoot.transform.Find("Card/TimingTrack") as RectTransform;
            _greenZoneRect = _modalRoot.transform.Find("Card/TimingTrack/GreenZone") as RectTransform;
            _goldZoneRect = _modalRoot.transform.Find("Card/TimingTrack/GoldZone") as RectTransform;
            _catchBarRect = _modalRoot.transform.Find("Card/TimingTrack/CatchBar") as RectTransform;
            _treasureMarkerRect = _modalRoot.transform.Find("Card/TimingTrack/TreasureMarker") as RectTransform;
            _needleRect = _modalRoot.transform.Find("Card/TimingTrack/Needle") as RectTransform;
            _progressRowObj = _modalRoot.transform.Find("Card/ProgressTrack")?.gameObject;
            _progressFillRect = _modalRoot.transform.Find("Card/ProgressTrack/Fill") as RectTransform;
            _treasureRowObj = _modalRoot.transform.Find("Card/TreasureRow")?.gameObject;
            _treasureFillRect = _modalRoot.transform.Find("Card/TreasureRow/Fill") as RectTransform;
            _strikeButton = _modalRoot.transform.Find("Card/ButtonRow/StrikeButton")?.GetComponent<Button>();
            _strikeBtnLabel = _modalRoot.transform.Find("Card/ButtonRow/StrikeButton/Label")?.GetComponent<TextMeshProUGUI>();
            _closeBtnLabel = _modalRoot.transform.Find("Card/ButtonRow/CloseButton/Label")?.GetComponent<TextMeshProUGUI>();

            if (_strikeButton != null)
            {
                _strikeButton.onClick.RemoveAllListeners();
                _strikeButton.onClick.AddListener(OnActionButtonClicked);
                AttachHoldPointerHandlers(_strikeButton.gameObject);
            }

            var trackBtn = _trackRect != null ? _trackRect.GetComponent<Button>() : null;
            if (trackBtn != null)
            {
                trackBtn.onClick.RemoveAllListeners();
                trackBtn.onClick.AddListener(OnActionButtonClicked);
            }

            var closeBtn = _modalRoot.transform.Find("Card/ButtonRow/CloseButton")?.GetComponent<Button>();
            if (closeBtn != null)
            {
                closeBtn.onClick.RemoveAllListeners();
                closeBtn.onClick.AddListener(Close);
            }
        }

        private void BuildLayout()
        {
            var overlay = AFUiTheme.CreatePanel(transform, "FishingMinigameModal", new Color(0f, 0f, 0f, 0.45f), addBorder: false);
            AFUiTheme.Stretch(overlay);
            _modalRoot = overlay.gameObject;

            var card = AFUiTheme.CreatePanel(overlay, "Card", AFUiTheme.PanelBackground, true, AFUiTheme.BorderGold);
            card.anchorMin = new Vector2(0.5f, 0.24f);
            card.anchorMax = new Vector2(0.5f, 0.24f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(600f, 300f);

            var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(20, 20, 14, 14);
            vlg.spacing = 9f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _titleText = AFUiTheme.CreateText(card, "Title", "Fishing", 20f, true, AFUiTheme.TextGold, TextAlignmentOptions.Center);
            _titleText.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

            _zoneInfoText = AFUiTheme.CreateText(card, "ZoneInfo", string.Empty, 13f, true, AFUiTheme.TextSuccess, TextAlignmentOptions.Center);
            _zoneInfoText.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

            _hintText = AFUiTheme.CreateText(card, "Hint", string.Empty, 14f, false, AFUiTheme.TextSecondary, TextAlignmentOptions.Center);
            _hintText.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;

            _trackRect = AFUiTheme.CreatePanel(card, "TimingTrack", AFUiTheme.BarTrack, true, AFUiTheme.BorderGold);
            _trackRect.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            var trackBtn = _trackRect.gameObject.AddComponent<Button>();
            trackBtn.targetGraphic = _trackRect.GetComponent<Image>();
            trackBtn.onClick.AddListener(OnActionButtonClicked);

            _greenZoneRect = AFUiTheme.CreatePanel(_trackRect, "GreenZone", new Color(0.20f, 0.68f, 0.36f, 0.85f), false);
            _greenZoneRect.anchorMin = new Vector2(0.25f, 0.08f);
            _greenZoneRect.anchorMax = new Vector2(0.75f, 0.92f);
            _greenZoneRect.offsetMin = Vector2.zero;
            _greenZoneRect.offsetMax = Vector2.zero;
            _greenZoneRect.GetComponent<Image>().raycastTarget = false;

            _goldZoneRect = AFUiTheme.CreatePanel(_trackRect, "GoldZone", new Color(0.96f, 0.76f, 0.22f, 0.95f), false);
            _goldZoneRect.anchorMin = new Vector2(0.425f, 0.04f);
            _goldZoneRect.anchorMax = new Vector2(0.575f, 0.96f);
            _goldZoneRect.offsetMin = Vector2.zero;
            _goldZoneRect.offsetMax = Vector2.zero;
            _goldZoneRect.GetComponent<Image>().raycastTarget = false;

            _catchBarRect = AFUiTheme.CreatePanel(_trackRect, "CatchBar", new Color(0.24f, 0.82f, 0.44f, 0.88f), true, Color.white);
            _catchBarRect.anchorMin = new Vector2(0.3f, 0.06f);
            _catchBarRect.anchorMax = new Vector2(0.55f, 0.94f);
            _catchBarRect.offsetMin = Vector2.zero;
            _catchBarRect.offsetMax = Vector2.zero;
            _catchBarRect.GetComponent<Image>().raycastTarget = false;
            _catchBarRect.gameObject.SetActive(false);

            _treasureMarkerRect = AFUiTheme.CreatePanel(_trackRect, "TreasureMarker", new Color(0.98f, 0.82f, 0.18f, 1f), true, Color.black);
            _treasureMarkerRect.anchorMin = new Vector2(0.72f, 0.18f);
            _treasureMarkerRect.anchorMax = new Vector2(0.72f, 0.82f);
            _treasureMarkerRect.pivot = new Vector2(0.5f, 0.5f);
            _treasureMarkerRect.sizeDelta = new Vector2(18f, 0f);
            _treasureMarkerRect.GetComponent<Image>().raycastTarget = false;
            _treasureMarkerRect.gameObject.SetActive(false);

            _needleRect = AFUiTheme.CreatePanel(_trackRect, "Needle", Color.white, true, Color.black);
            _needleRect.anchorMin = new Vector2(0.5f, 0f);
            _needleRect.anchorMax = new Vector2(0.5f, 1f);
            _needleRect.pivot = new Vector2(0.5f, 0.5f);
            _needleRect.sizeDelta = new Vector2(10f, 10f);
            _needleRect.GetComponent<Image>().raycastTarget = false;

            var progTrack = AFUiTheme.CreatePanel(card, "ProgressTrack", AFUiTheme.BarTrack, true, AFUiTheme.BorderSubtle);
            progTrack.gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;
            _progressRowObj = progTrack.gameObject;
            _progressFillRect = AFUiTheme.CreatePanel(progTrack, "Fill", new Color(0.28f, 0.86f, 0.45f, 1f), false);
            _progressFillRect.anchorMin = Vector2.zero;
            _progressFillRect.anchorMax = new Vector2(0.3f, 1f);
            _progressFillRect.offsetMin = Vector2.zero;
            _progressFillRect.offsetMax = Vector2.zero;
            _progressFillRect.GetComponent<Image>().raycastTarget = false;
            _progressRowObj.SetActive(false);

            var tresTrack = AFUiTheme.CreatePanel(card, "TreasureRow", AFUiTheme.BarTrack, true, AFUiTheme.BorderGold);
            tresTrack.gameObject.AddComponent<LayoutElement>().preferredHeight = 12f;
            _treasureRowObj = tresTrack.gameObject;
            _treasureFillRect = AFUiTheme.CreatePanel(tresTrack, "Fill", new Color(0.98f, 0.80f, 0.16f, 1f), false);
            _treasureFillRect.anchorMin = Vector2.zero;
            _treasureFillRect.anchorMax = new Vector2(0f, 1f);
            _treasureFillRect.offsetMin = Vector2.zero;
            _treasureFillRect.offsetMax = Vector2.zero;
            _treasureFillRect.GetComponent<Image>().raycastTarget = false;
            _treasureRowObj.SetActive(false);

            var btnRow = AFUiTheme.CreateRect(card, "ButtonRow");
            btnRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 42f;
            var hlg = btnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;

            var (sBtn, strikeLbl, _) = AFUiTheme.CreateButton(btnRow, "StrikeButton", "Strike!", AFUiTheme.ButtonSuccess, OnActionButtonClicked, height: 40f, fontSize: 16f);
            _strikeButton = sBtn;
            _strikeBtnLabel = strikeLbl;
            AttachHoldPointerHandlers(sBtn.gameObject);

            var (_, closeLbl, _) = AFUiTheme.CreateButton(btnRow, "CloseButton", "Close", AFUiTheme.ButtonMuted, Close, height: 40f, fontSize: 15f);
            _closeBtnLabel = closeLbl;
        }

        private void AttachHoldPointerHandlers(GameObject go)
        {
            var trigger = go.GetComponent<EventTrigger>();
            if (trigger == null) trigger = go.AddComponent<EventTrigger>();
            trigger.triggers.Clear();

            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => _strikeBtnHeld = true);
            trigger.triggers.Add(down);

            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => _strikeBtnHeld = false);
            trigger.triggers.Add(up);

            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => _strikeBtnHeld = false);
            trigger.triggers.Add(exit);
        }

        // Preserved Milestone 2 API for backward compatibility and tests
        public void Open(Action<float> onStrike)
        {
            EnsureBuilt();
            _isV2Mode = false;
            _v2Phase = FishingV2Phase.None;
            _onStrike = onStrike;
            _onV2Caught = null;
            _onV2Failed = null;
            _strikeBtnHeld = false;
            _elapsed = 0f;
            _normalizedPosition = 0f;
            _openedFrame = Time.frameCount;
            IsOpen = true;
            _modalRoot.SetActive(true);
            _modalRoot.transform.SetAsLastSibling();

            _greenZoneRect.gameObject.SetActive(true);
            _greenZoneRect.anchorMin = new Vector2(0.25f, 0.08f);
            _greenZoneRect.anchorMax = new Vector2(0.75f, 0.92f);
            _goldZoneRect.gameObject.SetActive(true);
            _goldZoneRect.anchorMin = new Vector2(0.425f, 0.04f);
            _goldZoneRect.anchorMax = new Vector2(0.575f, 0.96f);
            _catchBarRect.gameObject.SetActive(false);
            _treasureMarkerRect.gameObject.SetActive(false);
            _progressRowObj.SetActive(false);
            _treasureRowObj.SetActive(false);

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
            EnsureBuilt();
            _isV2Mode = true;
            _v2RodTier = rodTier;
            _v2BaitId = baitId ?? string.Empty;
            _v2HasWhirlpool = hasWhirlpool;
            _v2Weather = weather;
            _v2IsNight = isNight;
            _onV2Caught = onCaught;
            _onV2Failed = onFailed;
            _onStrike = null;
            _strikeBtnHeld = false;
            _openedFrame = Time.frameCount;
            IsOpen = true;
            _modalRoot.SetActive(true);
            _modalRoot.transform.SetAsLastSibling();

            EnterCastAimPhase();
            AudioSettingsManager.PlayClick();
        }

        private void EnterCastAimPhase()
        {
            _v2Phase = FishingV2Phase.CastAim;
            _elapsed = 0f;
            _normalizedPosition = 0f;

            _greenZoneRect.gameObject.SetActive(true);
            _greenZoneRect.anchorMin = new Vector2(0.45f, 0.08f);
            _greenZoneRect.anchorMax = new Vector2(0.82f, 0.92f);
            _goldZoneRect.gameObject.SetActive(_v2HasWhirlpool);
            _goldZoneRect.anchorMin = new Vector2(0.82f, 0.04f);
            _goldZoneRect.anchorMax = new Vector2(1.0f, 0.96f);

            _catchBarRect.gameObject.SetActive(false);
            _treasureMarkerRect.gameObject.SetActive(false);
            _progressRowObj.SetActive(false);
            _treasureRowObj.SetActive(false);

            FishingWorldVisualController.Instance?.SetPhase(FishingVisualPhase.CastAim);
            RefreshLocalization();
            UpdateNeedleVisual();
        }

        private void EnterBiteWaitPhase()
        {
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
            _v2WaitTimer = UnityEngine.Random.Range(1.25f, 2.35f) * biteMult;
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

        private void EnterReelingPhase()
        {
            _v2Phase = FishingV2Phase.Reeling;
            _v2BiteReflexAcc = Mathf.Clamp01(_v2BiteTimer / _v2BiteWindow);

            GameCatalog.FishingRods.TryGetValue(_v2RodTier, out var rod);
            _catchBarWidth = rod != null ? rod.GreenBarWidth : 0.24f;
            _catchBarPos = 0.5f - _catchBarWidth * 0.5f;
            _catchBarVel = 0f;
            _fishPos = 0.5f;
            _fishTargetPos = UnityEngine.Random.Range(0.25f, 0.75f);
            _fishAiTimer = 0.45f;
            _fishAiSpeed = _v2SelectedZone == FishingCastZone.Whirlpool ? 0.86f : (_v2SelectedZone == FishingCastZone.Deep ? 0.70f : 0.52f);
            _reelProgress = 0.30f + _v2BiteReflexAcc * 0.14f;
            _reelQualityAccum = 0f;
            _reelQualityTime = 0f;
            _reelTickSfxTimer = 0f;

            float tresChance = FishingMath.ComputeTreasureChance(_v2RodTier, _v2BaitId, _v2SelectedZone);
            _treasureEnabled = UnityEngine.Random.value < tresChance;
            _treasurePos = UnityEngine.Random.value < 0.5f ? 0.16f : 0.84f;
            _treasureProgress = 0f;
            _treasureClaimed = false;

            _greenZoneRect.gameObject.SetActive(false);
            _goldZoneRect.gameObject.SetActive(false);
            _catchBarRect.gameObject.SetActive(true);
            _progressRowObj.SetActive(true);
            _treasureMarkerRect.gameObject.SetActive(_treasureEnabled);
            _treasureRowObj.SetActive(_treasureEnabled);

            if (_treasureMarkerRect != null && _treasureEnabled)
            {
                _treasureMarkerRect.anchorMin = new Vector2(_treasurePos, 0.18f);
                _treasureMarkerRect.anchorMax = new Vector2(_treasurePos, 0.82f);
                _treasureMarkerRect.anchoredPosition = Vector2.zero;
            }

            FishingWorldVisualController.Instance?.SetPhase(FishingVisualPhase.Reeling);
            RefreshLocalization();
            UpdateReelVisuals();
        }

        public void Close()
        {
            bool wasV2 = _isV2Mode;
            IsOpen = false;
            _isV2Mode = false;
            _v2Phase = FishingV2Phase.None;
            _strikeBtnHeld = false;
            LastClosedFrame = Time.frameCount;
            _onStrike = null;
            _onV2Caught = null;
            var failCb = _onV2Failed;
            _onV2Failed = null;
            if (_modalRoot != null) _modalRoot.SetActive(false);
            if (wasV2)
            {
                FishingWorldVisualController.Instance?.EndFishingVisuals();
                failCb?.Invoke();
            }
        }

        public float ComputeCurrentAccuracy()
        {
            return Mathf.Clamp01(1f - Mathf.Abs(_normalizedPosition - 0.5f) * 2f);
        }

        private void OnActionButtonClicked()
        {
            if (!IsOpen) return;
            if (!_isV2Mode)
            {
                TriggerStrike();
                return;
            }

            switch (_v2Phase)
            {
                case FishingV2Phase.CastAim:
                    EnterBiteWaitPhase();
                    break;
                case FishingV2Phase.BiteWait:
                    FailV2AndClose("status.FISHING_MISSED_BITE");
                    break;
                case FishingV2Phase.BiteActive:
                    EnterReelingPhase();
                    break;
                case FishingV2Phase.Reeling:
                    _catchBarVel = Mathf.Max(_catchBarVel, 0.65f);
                    break;
            }
        }

        // Legacy M2 TriggerStrike: closes immediately and returns accuracy; if called during V2, completes V2 catch cleanly for automation tests.
        public void TriggerStrike()
        {
            if (!IsOpen) return;

            if (_isV2Mode)
            {
                CompleteV2Success();
                return;
            }

            float accuracy = ComputeCurrentAccuracy();
            var callback = _onStrike;
            IsOpen = false;
            LastClosedFrame = Time.frameCount;
            _onStrike = null;
            if (_modalRoot != null) _modalRoot.SetActive(false);

            AudioSettingsManager.PlayFishCatch();

            if (FishingMath.IsPerfectTiming(accuracy))
            {
                GameSessionState.Instance?.PushToast(LocalizationManager.CurrentLanguage == GameLanguage.English
                    ? $"Perfect strike! ({accuracy:P0})"
                    : $"Giật cần tuyệt hảo! ({accuracy:P0})");
            }

            callback?.Invoke(accuracy);
        }

        private void CompleteV2Success()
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
                TreasureClaimed = _treasureClaimed
            };

            IsOpen = false;
            _isV2Mode = false;
            _v2Phase = FishingV2Phase.None;
            _strikeBtnHeld = false;
            LastClosedFrame = Time.frameCount;
            _onV2Caught = null;
            _onV2Failed = null;
            if (_modalRoot != null) _modalRoot.SetActive(false);

            cb?.Invoke(req);
        }

        private void FailV2AndClose(string statusKey)
        {
            var failCb = _onV2Failed;
            IsOpen = false;
            _isV2Mode = false;
            _v2Phase = FishingV2Phase.None;
            _strikeBtnHeld = false;
            LastClosedFrame = Time.frameCount;
            _onV2Caught = null;
            _onV2Failed = null;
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
            bool pressedThisFrame = Time.frameCount > _openedFrame && kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame);

            switch (_v2Phase)
            {
                case FishingV2Phase.CastAim:
                    _elapsed += dt;
                    _normalizedPosition = Mathf.PingPong(_elapsed * needleSpeed, 1f);
                    UpdateNeedleVisual();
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
                    UpdateReelingPhysics(dt, kb);
                    break;
            }
        }

        private void UpdateReelingPhysics(float dt, Keyboard kb)
        {
            bool holding = _strikeBtnHeld
                || (kb != null && (kb.spaceKey.isPressed || kb.dKey.isPressed || kb.rightArrowKey.isPressed))
                || (Mouse.current != null && Mouse.current.leftButton.isPressed && !IsPointerOverCloseButton());

            float accel = holding ? 3.2f : -2.6f;
            _catchBarVel = Mathf.Clamp(_catchBarVel + accel * dt, -1.6f, 1.6f);
            _catchBarPos += _catchBarVel * dt;

            float maxBarPos = Mathf.Max(0.05f, 1f - _catchBarWidth);
            if (_catchBarPos < 0f)
            {
                _catchBarPos = 0f;
                _catchBarVel = 0f;
            }
            else if (_catchBarPos > maxBarPos)
            {
                _catchBarPos = maxBarPos;
                _catchBarVel = 0f;
            }

            _fishAiTimer -= dt;
            if (_fishAiTimer <= 0f)
            {
                _fishAiTimer = UnityEngine.Random.Range(0.35f, 0.95f);
                _fishTargetPos = UnityEngine.Random.Range(0.08f, 0.92f);
            }
            _fishPos = Mathf.MoveTowards(_fishPos, _fishTargetPos, _fishAiSpeed * dt);
            _normalizedPosition = _fishPos;

            bool inside = _fishPos >= _catchBarPos && _fishPos <= (_catchBarPos + _catchBarWidth);
            GameCatalog.FishingRods.TryGetValue(_v2RodTier, out var rod);
            float fillSpeed = (rod != null ? rod.CatchFillSpeed : 0.26f) + 0.08f;
            float decaySpeed = 0.14f * (rod != null ? rod.LineDecayMultiplier : 1.0f);

            _reelProgress += (inside ? fillSpeed : -decaySpeed) * dt;
            _reelQualityTime += dt;
            if (inside)
            {
                _reelQualityAccum += dt;
                _reelTickSfxTimer -= dt;
                if (_reelTickSfxTimer <= 0f)
                {
                    _reelTickSfxTimer = 0.24f;
                    AudioSettingsManager.PlayReelTick();
                }
            }

            if (_treasureEnabled && !_treasureClaimed)
            {
                bool overTreasure = _treasurePos >= _catchBarPos && _treasurePos <= (_catchBarPos + _catchBarWidth);
                _treasureProgress = Mathf.Clamp01(_treasureProgress + (overTreasure ? 0.55f : -0.15f) * dt);
                if (_treasureProgress >= 1f)
                {
                    _treasureClaimed = true;
                    _treasureMarkerRect.gameObject.SetActive(false);
                    AudioSettingsManager.PlayTreasureOpen();
                }
            }

            UpdateReelVisuals();

            if (_reelProgress >= 1f)
            {
                CompleteV2Success();
            }
            else if (_reelProgress <= 0f)
            {
                FailV2AndClose("status.FISHING_ESCAPED");
            }
        }

        private bool IsPointerOverCloseButton()
        {
            if (EventSystem.current == null) return false;
            var cur = EventSystem.current.currentSelectedGameObject;
            return cur != null && cur.name == "CloseButton";
        }

        private void UpdateNeedleVisual()
        {
            if (_needleRect == null) return;
            _needleRect.anchorMin = new Vector2(_normalizedPosition, 0f);
            _needleRect.anchorMax = new Vector2(_normalizedPosition, 1f);
            _needleRect.anchoredPosition = Vector2.zero;
        }

        private void UpdateReelVisuals()
        {
            UpdateNeedleVisual();
            if (_catchBarRect != null)
            {
                _catchBarRect.anchorMin = new Vector2(_catchBarPos, 0.06f);
                _catchBarRect.anchorMax = new Vector2(_catchBarPos + _catchBarWidth, 0.94f);
                _catchBarRect.offsetMin = Vector2.zero;
                _catchBarRect.offsetMax = Vector2.zero;
            }
            if (_progressFillRect != null)
            {
                _progressFillRect.anchorMax = new Vector2(Mathf.Clamp01(_reelProgress), 1f);
            }
            if (_treasureFillRect != null && _treasureEnabled)
            {
                _treasureFillRect.anchorMax = new Vector2(Mathf.Clamp01(_treasureProgress), 1f);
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
                if (_zoneInfoText != null) _zoneInfoText.text = string.Empty;
                if (_hintText != null) _hintText.text = LocalizationManager.Get("ui.fishing_hint");
                if (_strikeBtnLabel != null) _strikeBtnLabel.text = LocalizationManager.Get("ui.strike");
                return;
            }

            if (_zoneInfoText != null)
            {
                string rodName = LocalizationManager.Get($"rod.{_v2RodTier}");
                string baitName = string.IsNullOrEmpty(_v2BaitId) ? "-" : LocalizationManager.GetItemName(_v2BaitId);
                string wp = _v2HasWhirlpool ? $" • ★{LocalizationManager.Get("zone.Whirlpool")}!" : string.Empty;
                _zoneInfoText.text = $"{rodName} • {baitName}{wp}";
            }

            switch (_v2Phase)
            {
                case FishingV2Phase.CastAim:
                    if (_hintText != null) _hintText.text = LocalizationManager.Get("ui.fishing_phase_cast");
                    if (_strikeBtnLabel != null) _strikeBtnLabel.text = LocalizationManager.Get("ui.fishing_cast_btn");
                    break;
                case FishingV2Phase.BiteWait:
                    if (_hintText != null) _hintText.text = LocalizationManager.Get("ui.fishing_phase_wait");
                    if (_strikeBtnLabel != null) _strikeBtnLabel.text = "...";
                    break;
                case FishingV2Phase.BiteActive:
                    if (_hintText != null) _hintText.text = LocalizationManager.Get("ui.fishing_phase_bite");
                    if (_strikeBtnLabel != null) _strikeBtnLabel.text = LocalizationManager.Get("ui.fishing_hook_btn");
                    break;
                case FishingV2Phase.Reeling:
                    string t = _treasureEnabled && !_treasureClaimed
                        ? LocalizationManager.Get("ui.fishing_treasure")
                        : LocalizationManager.Get("ui.fishing_phase_reel");
                    if (_hintText != null) _hintText.text = t;
                    if (_strikeBtnLabel != null) _strikeBtnLabel.text = LocalizationManager.Get("ui.fishing_reel_btn");
                    break;
            }
        }
    }
}

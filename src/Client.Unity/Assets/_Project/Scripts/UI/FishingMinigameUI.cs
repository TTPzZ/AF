using System;
using AF.Client.Core;
using AF.Shared.Enums;
using AF.Shared.Math;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AF.Client.UI
{
    public class FishingMinigameUI : MonoBehaviour
    {
        public static FishingMinigameUI Instance { get; private set; }

        [SerializeField] private float needleSpeed = 1.35f;

        private GameObject _modalRoot;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _hintText;
        private TextMeshProUGUI _strikeBtnLabel;
        private TextMeshProUGUI _closeBtnLabel;
        private RectTransform _trackRect;
        private RectTransform _needleRect;

        private Action<float> _onStrike;
        private float _elapsed;
        private float _normalizedPosition = 0.5f;
        private int _openedFrame = -1;

        public bool IsOpen { get; private set; }
        public int LastClosedFrame { get; private set; } = -1;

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
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void EnsureBuilt()
        {
            var existing = transform.Find("FishingMinigameModal")?.gameObject;
            if (existing != null)
            {
                _modalRoot = existing;
                BindExistingWidgets();
                if (_titleText != null && _needleRect != null)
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
        }

        private void BuildLayout()
        {
            var overlay = AFUiTheme.CreatePanel(transform, "FishingMinigameModal", new Color(0f, 0f, 0f, 0.55f), addBorder: false);
            AFUiTheme.Stretch(overlay);
            _modalRoot = overlay.gameObject;

            var card = AFUiTheme.CreatePanel(overlay, "Card", AFUiTheme.PanelBackground, true, AFUiTheme.BorderGold);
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

            // Green good zone: [0.25 .. 0.75] (accuracy >= 0.50)
            var greenZone = AFUiTheme.CreatePanel(_trackRect, "GreenZone", new Color(0.20f, 0.68f, 0.36f, 0.85f), false);
            greenZone.anchorMin = new Vector2(0.25f, 0.08f);
            greenZone.anchorMax = new Vector2(0.75f, 0.92f);
            greenZone.offsetMin = Vector2.zero;
            greenZone.offsetMax = Vector2.zero;
            greenZone.GetComponent<Image>().raycastTarget = false;

            // Gold perfect zone: [0.425 .. 0.575] (accuracy >= 0.85, matches FishingMath.IsPerfectTiming)
            var goldZone = AFUiTheme.CreatePanel(_trackRect, "GoldZone", new Color(0.96f, 0.76f, 0.22f, 0.95f), false);
            goldZone.anchorMin = new Vector2(0.425f, 0.04f);
            goldZone.anchorMax = new Vector2(0.575f, 0.96f);
            goldZone.offsetMin = Vector2.zero;
            goldZone.offsetMax = Vector2.zero;
            goldZone.GetComponent<Image>().raycastTarget = false;

            // Needle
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

        public void Open(Action<float> onStrike)
        {
            EnsureBuilt();
            _onStrike = onStrike;
            _elapsed = 0f;
            _normalizedPosition = 0f;
            _openedFrame = Time.frameCount;
            IsOpen = true;
            _modalRoot.SetActive(true);
            RefreshLocalization();
            UpdateNeedleVisual();
            AudioSettingsManager.PlayClick();
        }

        public void Close()
        {
            IsOpen = false;
            LastClosedFrame = Time.frameCount;
            _onStrike = null;
            if (_modalRoot != null)
            {
                _modalRoot.SetActive(false);
            }
        }

        public float ComputeCurrentAccuracy()
        {
            return Mathf.Clamp01(1f - Mathf.Abs(_normalizedPosition - 0.5f) * 2f);
        }

        public void TriggerStrike()
        {
            if (!IsOpen) return;

            float accuracy = ComputeCurrentAccuracy();
            var callback = _onStrike;
            IsOpen = false;
            LastClosedFrame = Time.frameCount;
            _onStrike = null;
            if (_modalRoot != null)
            {
                _modalRoot.SetActive(false);
            }

            AudioSettingsManager.PlayFishCatch();

            if (FishingMath.IsPerfectTiming(accuracy))
            {
                GameSessionState.Instance?.PushToast(LocalizationManager.CurrentLanguage == GameLanguage.English
                    ? $"Perfect strike! ({accuracy:P0})"
                    : $"Giật cần tuyệt hảo! ({accuracy:P0})");
            }

            callback?.Invoke(accuracy);
        }

        private void Update()
        {
            if (!IsOpen) return;

            _elapsed += Time.unscaledDeltaTime;
            _normalizedPosition = Mathf.PingPong(_elapsed * needleSpeed, 1f);
            UpdateNeedleVisual();

            if (Time.frameCount > _openedFrame && Keyboard.current != null)
            {
                if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)
                {
                    TriggerStrike();
                }
                else if (Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    Close();
                }
            }
        }

        private void UpdateNeedleVisual()
        {
            if (_needleRect == null) return;
            _needleRect.anchorMin = new Vector2(_normalizedPosition, 0f);
            _needleRect.anchorMax = new Vector2(_normalizedPosition, 1f);
            _needleRect.anchoredPosition = Vector2.zero;
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            RefreshLocalization();
        }

        public void RefreshLocalization()
        {
            if (_titleText != null) _titleText.text = LocalizationManager.Get("ui.fishing_title");
            if (_hintText != null) _hintText.text = LocalizationManager.Get("ui.fishing_hint");
            if (_strikeBtnLabel != null) _strikeBtnLabel.text = LocalizationManager.Get("ui.strike");
            if (_closeBtnLabel != null) _closeBtnLabel.text = LocalizationManager.Get("ui.close");
        }
    }
}

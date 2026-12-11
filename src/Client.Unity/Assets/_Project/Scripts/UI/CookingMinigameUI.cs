using System;
using System.Collections.Generic;
using AF.Client.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AF.Client.UI
{
    public class CookingMinigameUI : MonoBehaviour
    {
        public static CookingMinigameUI Instance { get; private set; }

        public bool IsActive { get; private set; }

        private GameObject _panelRoot;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _hintText;
        private TextMeshProUGUI _feedbackText;
        private TextMeshProUGUI _stirBtnLabel;
        private RectTransform _ladleHead;
        private RectTransform _heatMarker;
        private Image _potionGlow;

        private int _totalBeats = 3;
        private int _currentBeat;
        private readonly List<float> _beatScores = new List<float>();
        private Action<float> _onCompleted;
        private float _needlePos = 0.2f;
        private float _needleDir = 1f;
        private float _ladleBobTimer;
        private float _glowTimer;
        private int _openedFrame = -1;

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

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void EnsureBuilt()
        {
            var existing = transform.Find("CookingMinigamePanel")?.gameObject;
            if (existing != null)
            {
                _panelRoot = existing;
                BindExistingWidgets();
                if (_heatMarker != null && _ladleHead != null && _stirBtnLabel != null) return;
                if (Application.isPlaying) Destroy(_panelRoot);
                else DestroyImmediate(_panelRoot);
            }

            BuildLayout();
        }

        private void BindExistingWidgets()
        {
            _titleText = _panelRoot.transform.Find("Title")?.GetComponent<TextMeshProUGUI>();
            _hintText = _panelRoot.transform.Find("Hint")?.GetComponent<TextMeshProUGUI>();
            _feedbackText = _panelRoot.transform.Find("Feedback")?.GetComponent<TextMeshProUGUI>();
            _ladleHead = _panelRoot.transform.Find("CauldronStage/LadleHead") as RectTransform;
            _potionGlow = _panelRoot.transform.Find("CauldronStage/PotionGlow")?.GetComponent<Image>();
            _heatMarker = _panelRoot.transform.Find("HeatTrack/Marker") as RectTransform;

            var btn = _panelRoot.transform.Find("ActionRow/StirBtn")?.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(StirOnce);
                _stirBtnLabel = btn.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
            }
            var cancelBtn = _panelRoot.transform.Find("ActionRow/CancelBtn")?.GetComponent<Button>();
            if (cancelBtn != null)
            {
                cancelBtn.onClick.RemoveAllListeners();
                cancelBtn.onClick.AddListener(Cancel);
            }
        }

        private void BuildLayout()
        {
            var panel = AFUiTheme.CreatePanel(transform, "CookingMinigamePanel", AFUiTheme.PanelBackground, true, AFUiTheme.BorderGold);
            panel.anchorMin = new Vector2(0.30f, 0.14f);
            panel.anchorMax = new Vector2(0.70f, 0.48f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            _panelRoot = panel.gameObject;

            var vlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(18, 18, 14, 14);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _titleText = AFUiTheme.CreateText(panel, "Title", "HEAT & STIR", 20f, true, AFUiTheme.TextGold, TextAlignmentOptions.Center);
            _titleText.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;

            _hintText = AFUiTheme.CreateText(panel, "Hint", "Stop inside gold heat zone!", 14f, false, AFUiTheme.TextSecondary, TextAlignmentOptions.Center);
            _hintText.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            var stage = AFUiTheme.CreatePanel(panel, "CauldronStage", AFUiTheme.SubCardBackground, true, AFUiTheme.BorderSubtle);
            stage.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;

            var pot = AFUiTheme.CreatePanel(stage, "CauldronBody", new Color(0.22f, 0.25f, 0.30f, 1f), false);
            pot.anchorMin = new Vector2(0.40f, 0.10f);
            pot.anchorMax = new Vector2(0.60f, 0.48f);
            pot.offsetMin = Vector2.zero;
            pot.offsetMax = Vector2.zero;

            var glow = AFUiTheme.CreatePanel(stage, "PotionGlow", new Color(0.32f, 0.92f, 0.65f, 0.15f), false);
            glow.anchorMin = new Vector2(0.37f, 0.38f);
            glow.anchorMax = new Vector2(0.63f, 0.78f);
            glow.offsetMin = Vector2.zero;
            glow.offsetMax = Vector2.zero;
            _potionGlow = glow.GetComponent<Image>();

            _ladleHead = AFUiTheme.CreatePanel(stage, "LadleHead", AFUiTheme.ButtonActive, true, AFUiTheme.BorderGold);
            _ladleHead.anchorMin = new Vector2(0.47f, 0.58f);
            _ladleHead.anchorMax = new Vector2(0.53f, 0.92f);
            _ladleHead.offsetMin = Vector2.zero;
            _ladleHead.offsetMax = Vector2.zero;

            var track = AFUiTheme.CreatePanel(panel, "HeatTrack", AFUiTheme.BarTrack, true, AFUiTheme.BorderGold);
            track.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
            var goodZone = AFUiTheme.CreatePanel(track, "DeliciousZone", new Color(0.24f, 0.65f, 0.38f, 0.75f), false);
            goodZone.anchorMin = new Vector2(0.28f, 0.10f);
            goodZone.anchorMax = new Vector2(0.72f, 0.90f);
            goodZone.offsetMin = Vector2.zero;
            goodZone.offsetMax = Vector2.zero;

            var perfectZone = AFUiTheme.CreatePanel(track, "MasterpieceZone", new Color(0.95f, 0.78f, 0.18f, 0.92f), false);
            perfectZone.anchorMin = new Vector2(0.41f, 0.08f);
            perfectZone.anchorMax = new Vector2(0.59f, 0.92f);
            perfectZone.offsetMin = Vector2.zero;
            perfectZone.offsetMax = Vector2.zero;

            _heatMarker = AFUiTheme.CreatePanel(track, "Marker", Color.white, false);
            _heatMarker.anchorMin = new Vector2(0.5f, 0f);
            _heatMarker.anchorMax = new Vector2(0.5f, 1f);
            _heatMarker.sizeDelta = new Vector2(8f, 0f);

            _feedbackText = AFUiTheme.CreateText(panel, "Feedback", string.Empty, 15f, true, AFUiTheme.TextGold, TextAlignmentOptions.Center);
            _feedbackText.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            var actionRow = AFUiTheme.CreateRect(panel, "ActionRow");
            actionRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
            var hlg = actionRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;

            (_, _stirBtnLabel, _) = AFUiTheme.CreateButton(actionRow, "StirBtn", "Stir! [Space]", AFUiTheme.ButtonActive, StirOnce, height: 38f, fontSize: 16f);
            AFUiTheme.CreateButton(actionRow, "CancelBtn", LocalizationManager.Get("ui.cancel"), AFUiTheme.ButtonDanger, Cancel, width: 120f, height: 38f, fontSize: 14f);

            _panelRoot.SetActive(false);
        }

        public void BeginSession(int beats, Action<float> onCompleted)
        {
            EnsureBuilt();
            _totalBeats = Mathf.Clamp(beats, 3, 4);
            _currentBeat = 0;
            _beatScores.Clear();
            _onCompleted = onCompleted;
            _needlePos = 0.25f;
            _needleDir = 1f;
            _ladleBobTimer = 0f;
            _glowTimer = 0f;
            _openedFrame = Time.frameCount;

            if (_feedbackText != null) _feedbackText.text = string.Empty;
            RefreshTexts();
            IsActive = true;
            _panelRoot.SetActive(true);
            _panelRoot.transform.SetAsLastSibling();
        }

        public void Cancel()
        {
            IsActive = false;
            _onCompleted = null;
            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        public void TriggerInstantCompleteForTest(float accuracy)
        {
            if (!IsActive) return;
            float clamped = Mathf.Clamp01(accuracy);
            var cb = _onCompleted;
            IsActive = false;
            _onCompleted = null;
            if (_panelRoot != null) _panelRoot.SetActive(false);
            cb?.Invoke(clamped);
        }

        private void RefreshTexts()
        {
            if (_titleText != null)
            {
                _titleText.text = LocalizationManager.Format("ui.cook_minigame_title", Mathf.Min(_totalBeats, _currentBeat + 1), _totalBeats);
            }
            if (_hintText != null)
            {
                _hintText.text = LocalizationManager.Get("ui.cook_minigame_hint");
            }
            if (_stirBtnLabel != null)
            {
                _stirBtnLabel.text = LocalizationManager.Get("ui.cook_minigame_btn");
            }
        }

        private void Update()
        {
            if (!IsActive) return;

            float dt = Time.unscaledDeltaTime;
            float speed = 1.10f + _currentBeat * 0.20f;
            _needlePos += _needleDir * speed * dt;
            if (_needlePos >= 1f) { _needlePos = 1f; _needleDir = -1f; }
            else if (_needlePos <= 0f) { _needlePos = 0f; _needleDir = 1f; }

            if (_heatMarker != null)
            {
                _heatMarker.anchorMin = new Vector2(_needlePos, 0f);
                _heatMarker.anchorMax = new Vector2(_needlePos, 1f);
            }

            if (_ladleHead != null)
            {
                float xShift = Mathf.Sin(Time.unscaledTime * 4.5f) * 0.04f;
                if (_ladleBobTimer > 0f)
                {
                    _ladleBobTimer = Mathf.Max(0f, _ladleBobTimer - dt);
                    float yDip = (_ladleBobTimer / 0.16f) * 0.18f;
                    _ladleHead.anchorMin = new Vector2(0.47f + xShift, 0.42f - yDip);
                    _ladleHead.anchorMax = new Vector2(0.53f + xShift, 0.76f - yDip);
                }
                else
                {
                    _ladleHead.anchorMin = new Vector2(0.47f + xShift, 0.58f);
                    _ladleHead.anchorMax = new Vector2(0.53f + xShift, 0.92f);
                }
            }

            if (_potionGlow != null)
            {
                if (_glowTimer > 0f)
                {
                    _glowTimer = Mathf.Max(0f, _glowTimer - dt);
                    _potionGlow.color = new Color(1.0f, 0.88f, 0.30f, 0.18f + (_glowTimer / 0.25f) * 0.65f);
                }
                else
                {
                    _potionGlow.color = new Color(0.30f, 0.88f, 0.62f, 0.22f);
                }
            }

            if (Time.frameCount > _openedFrame)
            {
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.spaceKey.wasPressedThisFrame) StirOnce();
                    else if (kb.escapeKey.wasPressedThisFrame) Cancel();
                }
            }
        }

        public void StirOnce()
        {
            if (!IsActive) return;

            float dist = Mathf.Abs(_needlePos - 0.50f);
            float score;
            bool isMaster = dist <= 0.095f;
            if (isMaster)
            {
                score = 0.96f;
                if (_feedbackText != null) _feedbackText.text = LocalizationManager.Get("ui.cook_quality_Masterpiece");
            }
            else if (dist <= 0.22f)
            {
                score = 0.72f;
                if (_feedbackText != null) _feedbackText.text = LocalizationManager.Get("ui.cook_quality_Delicious");
            }
            else
            {
                score = Mathf.Clamp01(0.48f - dist * 0.5f);
                if (_feedbackText != null) _feedbackText.text = LocalizationManager.Get("ui.cook_quality_Normal");
            }

            _beatScores.Add(score);
            _ladleBobTimer = 0.16f;
            _glowTimer = 0.25f;
            AudioSettingsManager.PlaySimmerBubbleTick(_currentBeat, isMaster);
            _currentBeat++;

            if (_currentBeat >= _totalBeats)
            {
                float sum = 0f;
                for (int i = 0; i < _beatScores.Count; i++) sum += _beatScores[i];
                float avg = _beatScores.Count > 0 ? Mathf.Clamp01(sum / _beatScores.Count) : 0.5f;
                if (avg >= 0.85f) AudioSettingsManager.PlayMasterpieceChime();
                else AudioSettingsManager.PlayPotionBrewComplete();

                var cb = _onCompleted;
                IsActive = false;
                _onCompleted = null;
                _panelRoot.SetActive(false);
                cb?.Invoke(avg);
                return;
            }

            RefreshTexts();
        }
    }
}

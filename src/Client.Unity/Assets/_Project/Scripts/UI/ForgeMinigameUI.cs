using System;
using System.Collections.Generic;
using AF.Client.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AF.Client.UI
{
    public class ForgeMinigameUI : MonoBehaviour
    {
        public static ForgeMinigameUI Instance { get; private set; }

        public bool IsOpen { get; private set; }

        private GameObject _panelRoot;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _hintText;
        private TextMeshProUGUI _strikeFeedbackText;
        private TextMeshProUGUI _buttonLabel;
        private RectTransform _hammerHead;
        private RectTransform _heatMarker;
        private RectTransform _rhythmMarker;
        private RectTransform _rhythmTrack;
        private RectTransform _heatTrack;
        private Image _flashOverlay;

        private int _totalStrikes = 3;
        private int _currentStrike;
        private readonly List<float> _strikeScores = new List<float>();
        private Action<float> _onCompleted;
        private float _rhythmPos = 0.1f;
        private float _rhythmDir = 1f;
        private float _heatPhase;
        private float _hammerBounceTimer;
        private float _flashTimer;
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
            var existing = transform.Find("ForgeMinigamePanel")?.gameObject;
            if (existing != null)
            {
                _panelRoot = existing;
                BindExistingWidgets();
                if (_rhythmMarker != null && _heatMarker != null && _hammerHead != null) return;
                if (Application.isPlaying) Destroy(_panelRoot);
                else DestroyImmediate(_panelRoot);
            }

            BuildLayout();
        }

        private void BindExistingWidgets()
        {
            _titleText = _panelRoot.transform.Find("Title")?.GetComponent<TextMeshProUGUI>();
            _hintText = _panelRoot.transform.Find("Hint")?.GetComponent<TextMeshProUGUI>();
            _strikeFeedbackText = _panelRoot.transform.Find("Feedback")?.GetComponent<TextMeshProUGUI>();
            _hammerHead = _panelRoot.transform.Find("AnvilStage/HammerHead") as RectTransform;
            _heatTrack = _panelRoot.transform.Find("HeatTrack") as RectTransform;
            _heatMarker = _panelRoot.transform.Find("HeatTrack/Marker") as RectTransform;
            _rhythmTrack = _panelRoot.transform.Find("RhythmTrack") as RectTransform;
            _rhythmMarker = _panelRoot.transform.Find("RhythmTrack/Marker") as RectTransform;
            _flashOverlay = _panelRoot.transform.Find("AnvilStage/SparkFlash")?.GetComponent<Image>();
            var btn = _panelRoot.transform.Find("ActionRow/StrikeBtn")?.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(StrikeOnce);
                _buttonLabel = btn.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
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
            var panel = AFUiTheme.CreatePanel(transform, "ForgeMinigamePanel", AFUiTheme.PanelBackground, true, AFUiTheme.BorderGold);
            panel.anchorMin = new Vector2(0.28f, 0.08f);
            panel.anchorMax = new Vector2(0.72f, 0.44f);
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

            _titleText = AFUiTheme.CreateText(panel, "Title", "FORGE HAMMER", 20f, true, AFUiTheme.TextGold, TextAlignmentOptions.Center);
            _titleText.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;

            _hintText = AFUiTheme.CreateText(panel, "Hint", "Keep heat orange & hit gold!", 14f, false, AFUiTheme.TextSecondary, TextAlignmentOptions.Center);
            _hintText.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            // Anvil stage visual
            var stage = AFUiTheme.CreatePanel(panel, "AnvilStage", AFUiTheme.SubCardBackground, true, AFUiTheme.BorderSubtle);
            stage.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;

            var anvil = AFUiTheme.CreatePanel(stage, "AnvilBlock", new Color(0.25f, 0.28f, 0.34f, 1f), false);
            anvil.anchorMin = new Vector2(0.42f, 0.12f);
            anvil.anchorMax = new Vector2(0.58f, 0.45f);
            anvil.offsetMin = Vector2.zero;
            anvil.offsetMax = Vector2.zero;

            var flashPanel = AFUiTheme.CreatePanel(stage, "SparkFlash", new Color(1f, 0.85f, 0.25f, 0f), false);
            flashPanel.anchorMin = new Vector2(0.38f, 0.35f);
            flashPanel.anchorMax = new Vector2(0.62f, 0.78f);
            flashPanel.offsetMin = Vector2.zero;
            flashPanel.offsetMax = Vector2.zero;
            _flashOverlay = flashPanel.GetComponent<Image>();

            _hammerHead = AFUiTheme.CreatePanel(stage, "HammerHead", AFUiTheme.ButtonActive, true, AFUiTheme.BorderGold);
            _hammerHead.anchorMin = new Vector2(0.46f, 0.62f);
            _hammerHead.anchorMax = new Vector2(0.54f, 0.92f);
            _hammerHead.offsetMin = Vector2.zero;
            _hammerHead.offsetMax = Vector2.zero;

            // Heat Temperature Track (optimal zone 0.40..0.85)
            _heatTrack = AFUiTheme.CreatePanel(panel, "HeatTrack", AFUiTheme.BarTrack, true, AFUiTheme.BorderSubtle);
            _heatTrack.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;
            var heatZone = AFUiTheme.CreatePanel(_heatTrack, "OptimalHeatZone", new Color(0.92f, 0.34f, 0.14f, 0.80f), false);
            heatZone.anchorMin = new Vector2(0.40f, 0.08f);
            heatZone.anchorMax = new Vector2(0.85f, 0.92f);
            heatZone.offsetMin = Vector2.zero;
            heatZone.offsetMax = Vector2.zero;
            _heatMarker = AFUiTheme.CreatePanel(_heatTrack, "Marker", Color.white, false);
            _heatMarker.anchorMin = new Vector2(0.50f, 0f);
            _heatMarker.anchorMax = new Vector2(0.50f, 1f);
            _heatMarker.sizeDelta = new Vector2(6f, 0f);

            // Hammer Timing Track (Fine 0.28..0.72, Gold Perfect 0.40..0.60)
            _rhythmTrack = AFUiTheme.CreatePanel(panel, "RhythmTrack", AFUiTheme.BarTrack, true, AFUiTheme.BorderGold);
            _rhythmTrack.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
            var fineZone = AFUiTheme.CreatePanel(_rhythmTrack, "FineZone", new Color(0.24f, 0.62f, 0.34f, 0.72f), false);
            fineZone.anchorMin = new Vector2(0.28f, 0.10f);
            fineZone.anchorMax = new Vector2(0.72f, 0.90f);
            fineZone.offsetMin = Vector2.zero;
            fineZone.offsetMax = Vector2.zero;
            var goldZone = AFUiTheme.CreatePanel(_rhythmTrack, "PerfectGoldZone", new Color(0.98f, 0.80f, 0.22f, 0.92f), false);
            goldZone.anchorMin = new Vector2(0.40f, 0.06f);
            goldZone.anchorMax = new Vector2(0.60f, 0.94f);
            goldZone.offsetMin = Vector2.zero;
            goldZone.offsetMax = Vector2.zero;
            _rhythmMarker = AFUiTheme.CreatePanel(_rhythmTrack, "Marker", Color.white, false);
            _rhythmMarker.anchorMin = new Vector2(0.10f, 0f);
            _rhythmMarker.anchorMax = new Vector2(0.10f, 1f);
            _rhythmMarker.sizeDelta = new Vector2(8f, 0f);

            _strikeFeedbackText = AFUiTheme.CreateText(panel, "Feedback", "", 15f, true, AFUiTheme.TextGold, TextAlignmentOptions.Center);
            _strikeFeedbackText.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;

            var actionRow = AFUiTheme.CreateRect(panel, "ActionRow");
            actionRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
            var hlg = actionRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;

            var (_, btnLbl, _) = AFUiTheme.CreateButton(actionRow, "StrikeBtn", "Strike! [Space]", AFUiTheme.ButtonActive, StrikeOnce, height: 38f);
            _buttonLabel = btnLbl;
            AFUiTheme.CreateButton(actionRow, "CancelBtn", "Cancel", AFUiTheme.ButtonMuted, Cancel, width: 110f, height: 38f);

            _panelRoot.SetActive(false);
        }

        public void OpenSession(int strikesCount, Action<float> onCompleted, string customTitle = null)
        {
            EnsureBuilt();
            _totalStrikes = Mathf.Clamp(strikesCount, 1, 5);
            _currentStrike = 0;
            _strikeScores.Clear();
            _onCompleted = onCompleted;
            _rhythmPos = 0.12f;
            _rhythmDir = 1f;
            _heatPhase = 0.35f;
            _hammerBounceTimer = 0f;
            _flashTimer = 0f;
            _openedFrame = Time.frameCount;

            if (_strikeFeedbackText != null)
            {
                _strikeFeedbackText.text = string.IsNullOrEmpty(customTitle) ? string.Empty : customTitle;
            }
            if (_hintText != null) _hintText.text = LocalizationManager.Get("ui.forge_minigame_hint");
            if (_buttonLabel != null) _buttonLabel.text = LocalizationManager.Get("ui.forge_hammer_btn");

            IsOpen = true;
            _panelRoot.SetActive(true);
            _panelRoot.transform.SetAsLastSibling();
            UpdateLabels();
        }

        public void Cancel()
        {
            IsOpen = false;
            _onCompleted = null;
            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        public void TriggerInstantCompleteForTest(float accuracy)
        {
            float clamped = Mathf.Clamp01(accuracy);
            var cb = _onCompleted;
            IsOpen = false;
            _onCompleted = null;
            if (_panelRoot != null) _panelRoot.SetActive(false);
            cb?.Invoke(clamped);
        }

        private void Update()
        {
            if (!IsOpen) return;

            float speed = 1.15f + _currentStrike * 0.18f;
            _rhythmPos += _rhythmDir * speed * Time.deltaTime;
            if (_rhythmPos >= 1f) { _rhythmPos = 1f; _rhythmDir = -1f; }
            else if (_rhythmPos <= 0f) { _rhythmPos = 0f; _rhythmDir = 1f; }

            _heatPhase += Time.deltaTime * 1.65f;
            float heatPos = 0.25f + 0.65f * (0.5f + 0.5f * Mathf.Sin(_heatPhase));

            if (_rhythmMarker != null)
            {
                _rhythmMarker.anchorMin = new Vector2(_rhythmPos, 0f);
                _rhythmMarker.anchorMax = new Vector2(_rhythmPos, 1f);
            }
            if (_heatMarker != null)
            {
                _heatMarker.anchorMin = new Vector2(heatPos, 0f);
                _heatMarker.anchorMax = new Vector2(heatPos, 1f);
            }

            if (_hammerHead != null)
            {
                if (_hammerBounceTimer > 0f)
                {
                    _hammerBounceTimer = Mathf.Max(0f, _hammerBounceTimer - Time.deltaTime);
                    float down = Mathf.Sin((_hammerBounceTimer / 0.18f) * Mathf.PI);
                    float yMin = Mathf.Lerp(0.62f, 0.34f, down);
                    _hammerHead.anchorMin = new Vector2(0.46f, yMin);
                    _hammerHead.anchorMax = new Vector2(0.54f, yMin + 0.30f);
                }
                else
                {
                    _hammerHead.anchorMin = new Vector2(0.46f, 0.62f);
                    _hammerHead.anchorMax = new Vector2(0.54f, 0.92f);
                }
            }

            if (_flashOverlay != null)
            {
                _flashTimer = Mathf.Max(0f, _flashTimer - Time.deltaTime);
                float alpha = Mathf.Clamp01(_flashTimer / 0.20f) * 0.75f;
                _flashOverlay.color = new Color(1f, 0.86f, 0.28f, alpha);
            }

            var kb = Keyboard.current;
            if (kb != null && Time.frameCount > _openedFrame)
            {
                if (kb.spaceKey.wasPressedThisFrame)
                {
                    StrikeOnce();
                }
                else if (kb.escapeKey.wasPressedThisFrame)
                {
                    Cancel();
                }
            }
        }

        public void StrikeOnce()
        {
            if (!IsOpen) return;

            float heatPos = 0.25f + 0.65f * (0.5f + 0.5f * Mathf.Sin(_heatPhase));
            bool heatOptimal = heatPos >= 0.40f && heatPos <= 0.85f;
            float distFromCenter = Mathf.Abs(_rhythmPos - 0.50f);
            bool perfectRhythm = distFromCenter <= 0.10f;
            bool fineRhythm = distFromCenter <= 0.22f;

            float score = perfectRhythm ? 1.0f : (fineRhythm ? 0.72f : Mathf.Clamp01(1f - distFromCenter * 1.9f));
            if (!heatOptimal) score *= 0.82f;

            _strikeScores.Add(score);
            _currentStrike++;
            _hammerBounceTimer = 0.18f;
            _flashTimer = perfectRhythm ? 0.22f : 0.12f;

            AudioSettingsManager.PlayAnvilStrikePitched(_currentStrike, perfectRhythm);
            if (_strikeFeedbackText != null)
            {
                _strikeFeedbackText.text = perfectRhythm
                    ? $"PERFECT! ({Mathf.RoundToInt(score * 100f)}%)"
                    : (fineRhythm ? $"GOOD ({Mathf.RoundToInt(score * 100f)}%)" : $"HIT ({Mathf.RoundToInt(score * 100f)}%)");
                _strikeFeedbackText.color = perfectRhythm ? AFUiTheme.TextGold : (fineRhythm ? AFUiTheme.TextSuccess : AFUiTheme.TextWarning);
            }

            if (_currentStrike >= _totalStrikes)
            {
                float sum = 0f;
                for (int i = 0; i < _strikeScores.Count; i++) sum += _strikeScores[i];
                float avg = _strikeScores.Count > 0 ? Mathf.Clamp01(sum / _strikeScores.Count) : 0.5f;

                var cb = _onCompleted;
                IsOpen = false;
                _onCompleted = null;
                if (_panelRoot != null) _panelRoot.SetActive(false);
                cb?.Invoke(avg);
                return;
            }

            UpdateLabels();
        }

        private void UpdateLabels()
        {
            if (_titleText != null)
            {
                _titleText.text = LocalizationManager.Format("ui.forge_minigame_title", Mathf.Min(_currentStrike + 1, _totalStrikes), _totalStrikes);
            }
        }
    }
}

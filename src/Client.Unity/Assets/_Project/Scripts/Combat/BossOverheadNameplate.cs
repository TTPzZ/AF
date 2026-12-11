using AF.Client.Core;
using AF.Client.UI;
using AF.Shared.Math;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AF.Client.Combat
{
    public class BossOverheadNameplate : MonoBehaviour
    {
        private BossTelegraphAI _boss;
        private GameObject _rootGo;
        private TextMeshProUGUI _nameText;
        private TextMeshProUGUI _phaseBadgeText;
        private Image _hpFill;
        private Camera _cachedCam;

        private void Awake()
        {
            EnsureBuilt();
        }

        public void EnsureBuilt()
        {
            if (_rootGo != null) return;
            _boss = GetComponent<BossTelegraphAI>();

            var canvasGo = new GameObject("BossOverheadNameplate");
            canvasGo.transform.SetParent(transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 3.15f, 0f);
            canvasGo.transform.localScale = new Vector3(0.012f, 0.012f, 0.012f);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 18;

            var rt = canvasGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(240f, 52f);

            var bg = canvasGo.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.05f, 0.09f, 0.86f);

            var badgePanel = AFUiTheme.CreatePanel(rt, "PhaseBadge", new Color(0.58f, 0.14f, 0.22f, 1f), addBorder: false);
            badgePanel.anchorMin = new Vector2(0.03f, 0.16f);
            badgePanel.anchorMax = new Vector2(0.18f, 0.84f);
            badgePanel.offsetMin = Vector2.zero;
            badgePanel.offsetMax = Vector2.zero;

            _phaseBadgeText = AFUiTheme.CreateText(badgePanel, "PhaseText", "I", 17f, true, Color.white, TextAlignmentOptions.Center);
            AFUiTheme.Stretch(_phaseBadgeText.rectTransform);

            _nameText = AFUiTheme.CreateText(rt, "BossName", "Sentinel", 16f, true, new Color(1.0f, 0.84f, 0.42f), TextAlignmentOptions.Left);
            var nRt = _nameText.rectTransform;
            nRt.anchorMin = new Vector2(0.21f, 0.46f);
            nRt.anchorMax = new Vector2(0.97f, 0.94f);
            nRt.offsetMin = Vector2.zero;
            nRt.offsetMax = Vector2.zero;

            var track = AFUiTheme.CreatePanel(rt, "HpTrack", new Color(0.16f, 0.10f, 0.12f, 0.96f), addBorder: false);
            track.anchorMin = new Vector2(0.21f, 0.14f);
            track.anchorMax = new Vector2(0.97f, 0.40f);
            track.offsetMin = Vector2.zero;
            track.offsetMax = Vector2.zero;

            var fill = AFUiTheme.CreatePanel(track, "Fill", new Color(0.92f, 0.22f, 0.24f, 1f), addBorder: false);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            _hpFill = fill.GetComponent<Image>();
            _hpFill.type = Image.Type.Filled;
            _hpFill.fillMethod = Image.FillMethod.Horizontal;

            // Segmented tick dividers (5 crisp HP bars)
            for (int s = 1; s < 5; s++)
            {
                float x = s / 5f;
                var tick = AFUiTheme.CreatePanel(track, $"Seg_{s}", new Color(0.05f, 0.04f, 0.08f, 0.85f), addBorder: false);
                tick.anchorMin = new Vector2(x, 0f);
                tick.anchorMax = new Vector2(x, 1f);
                tick.pivot = new Vector2(0.5f, 0.5f);
                tick.sizeDelta = new Vector2(2f, 0f);
            }

            _rootGo = canvasGo;
        }

        private void LateUpdate()
        {
            if (_boss == null || _rootGo == null || _boss.Model == null) return;

            bool defeated = _boss.Model.IsDefeated;
            if (_rootGo.activeSelf == defeated)
            {
                _rootGo.SetActive(!defeated);
            }
            if (defeated) return;

            if (_cachedCam == null) _cachedCam = Camera.main;
            if (_cachedCam != null)
            {
                _rootGo.transform.rotation = _cachedCam.transform.rotation;
            }

            bool isP2 = (_boss.IsSpawned && !_boss.IsServer) ? _boss.NetworkIsPhaseTwo.Value : _boss.Model.HasEnteredPhaseTwo;
            float maxHp = Mathf.Max(1f, (_boss.IsSpawned && !_boss.IsServer) ? _boss.NetworkMaxHp.Value : _boss.Model.MaxHp);
            float curHp = (_boss.IsSpawned && !_boss.IsServer) ? _boss.NetworkHp.Value : _boss.Model.CurrentHp;

            if (_phaseBadgeText != null)
            {
                _phaseBadgeText.text = isP2 ? "II" : "I";
            }
            if (_nameText != null)
            {
                _nameText.text = LocalizationManager.Get("ui.boss_name");
            }
            if (_hpFill != null)
            {
                _hpFill.fillAmount = Mathf.Clamp01(curHp / maxHp);
            }
        }
    }
}

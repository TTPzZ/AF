using System.Collections.Generic;
using AF.Client.Core;
using AF.Client.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AF.Client.Combat
{
    public class PlayerOverheadNameplate : MonoBehaviour
    {
        private PlayerCombatController _player;
        private GameObject _rootGo;
        private TextMeshProUGUI _nameText;
        private TextMeshProUGUI _levelText;
        private Image _hpFill;
        private Image _badgeBg;
        private Camera _cachedCam;

        private void Awake()
        {
            EnsureBuilt();
        }

        public void EnsureBuilt()
        {
            if (_rootGo != null) return;
            _player = GetComponent<PlayerCombatController>();
            BuildUi();
        }

        private void BuildUi()
        {
            var canvasGo = new GameObject("OverheadNameplate");
            canvasGo.transform.SetParent(transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 2.48f, 0f);
            canvasGo.transform.localScale = new Vector3(0.01f, 0.01f, 0.01f);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 16;

            var rt = canvasGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(204f, 48f);

            var bg = canvasGo.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.08f, 0.13f, 0.84f);

            var lvPanel = AFUiTheme.CreatePanel(rt, "LevelBadge", new Color(0.18f, 0.24f, 0.36f, 1f), addBorder: false);
            lvPanel.anchorMin = new Vector2(0.03f, 0.14f);
            lvPanel.anchorMax = new Vector2(0.20f, 0.86f);
            lvPanel.offsetMin = Vector2.zero;
            lvPanel.offsetMax = Vector2.zero;
            _badgeBg = lvPanel.GetComponent<Image>();

            _levelText = AFUiTheme.CreateText(lvPanel, "LevelText", "1", 16f, true, Color.white, TextAlignmentOptions.Center);
            AFUiTheme.Stretch(_levelText.rectTransform);

            _nameText = AFUiTheme.CreateText(rt, "PlayerName", "Hero", 16f, true, Color.white, TextAlignmentOptions.Left);
            var nRt = _nameText.rectTransform;
            nRt.anchorMin = new Vector2(0.23f, 0.44f);
            nRt.anchorMax = new Vector2(0.97f, 0.96f);
            nRt.offsetMin = Vector2.zero;
            nRt.offsetMax = Vector2.zero;

            var track = AFUiTheme.CreatePanel(rt, "HpTrack", new Color(0.12f, 0.14f, 0.18f, 0.96f), addBorder: false);
            track.anchorMin = new Vector2(0.23f, 0.14f);
            track.anchorMax = new Vector2(0.97f, 0.40f);
            track.offsetMin = Vector2.zero;
            track.offsetMax = Vector2.zero;

            var fill = AFUiTheme.CreatePanel(track, "Fill", new Color(0.24f, 0.88f, 0.42f, 1f), addBorder: false);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            _hpFill = fill.GetComponent<Image>();
            _hpFill.type = Image.Type.Filled;
            _hpFill.fillMethod = Image.FillMethod.Horizontal;

            // Segmented ticks (4 clean divisions matching top-down MOBA/RPG style)
            for (int s = 1; s < 4; s++)
            {
                float x = s / 4f;
                var tick = AFUiTheme.CreatePanel(track, $"Seg_{s}", new Color(0.04f, 0.05f, 0.08f, 0.88f), addBorder: false);
                tick.anchorMin = new Vector2(x, 0f);
                tick.anchorMax = new Vector2(x, 1f);
                tick.pivot = new Vector2(0.5f, 0.5f);
                tick.sizeDelta = new Vector2(2f, 0f);
            }

            _rootGo = canvasGo;
        }

        private void LateUpdate()
        {
            if (_player == null || _rootGo == null) return;

            bool isLocal = _player.IsLocalControlActive;
            if (isLocal)
            {
                if (_rootGo.activeSelf) _rootGo.SetActive(false);
                return;
            }

            bool isDead = _player.IsSpawned && !_player.IsOwner
                ? _player.NetworkHp.Value <= 0f
                : _player.CombatModel.IsDead;
            bool show = !isDead;
            if (_rootGo.activeSelf != show)
            {
                _rootGo.SetActive(show);
            }
            if (!show) return;

            if (_cachedCam == null) _cachedCam = Camera.main;
            if (_cachedCam != null)
            {
                _rootGo.transform.rotation = _cachedCam.transform.rotation;
            }

            if (_nameText != null)
            {
                string netName = _player.IsSpawned ? _player.NetworkDisplayName.Value.ToString() : string.Empty;
                if (string.IsNullOrWhiteSpace(netName))
                {
                    netName = isLocal
                        ? (GameSessionState.Instance?.Profile?.DisplayName ?? "Hero")
                        : "Teammate";
                }
                _nameText.text = netName;
                _nameText.color = isLocal ? new Color(1.0f, 0.90f, 0.45f) : new Color(0.55f, 0.92f, 1.0f);
            }

            if (_levelText != null)
            {
                int displayLv = isLocal ? ComputeLocalHeroLevel() : 1;
                _levelText.text = displayLv.ToString();
            }

            if (_badgeBg != null)
            {
                _badgeBg.color = isLocal ? new Color(0.20f, 0.34f, 0.54f, 1f) : new Color(0.18f, 0.42f, 0.52f, 1f);
            }

            if (_hpFill != null)
            {
                float maxHp = Mathf.Max(1f, _player.CombatModel.MaxHp);
                float curHp = (_player.IsSpawned && !_player.IsOwner)
                    ? _player.NetworkHp.Value
                    : _player.CombatModel.CurrentHp;
                _hpFill.fillAmount = Mathf.Clamp01(curHp / maxHp);
                _hpFill.color = isLocal ? new Color(0.24f, 0.88f, 0.42f, 1f) : new Color(0.28f, 0.78f, 1.0f, 1f);
            }
        }

        private static int ComputeLocalHeroLevel()
        {
            var profs = GameSessionState.Instance?.Profile?.Professions;
            if (profs == null || profs.Count == 0) return 1;
            int sum = 0;
            for (int i = 0; i < profs.Count; i++)
            {
                sum += Mathf.Max(1, profs[i].Level);
            }
            return Mathf.Max(1, 1 + (sum - profs.Count));
        }
    }
}

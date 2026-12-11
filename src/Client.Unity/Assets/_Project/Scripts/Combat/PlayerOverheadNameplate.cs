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
        private Image _hpFill;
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
            canvasGo.transform.localPosition = new Vector3(0f, 2.35f, 0f);
            canvasGo.transform.localScale = new Vector3(0.01f, 0.01f, 0.01f);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 15;

            var rt = canvasGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(180f, 44f);

            var bg = canvasGo.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.08f, 0.12f, 0.78f);

            _nameText = AFUiTheme.CreateText(rt, "PlayerName", "Hero", 17f, true, Color.white, TextAlignmentOptions.Center);
            var nRt = _nameText.rectTransform;
            nRt.anchorMin = new Vector2(0f, 0.38f);
            nRt.anchorMax = new Vector2(1f, 1f);
            nRt.offsetMin = new Vector2(4f, 0f);
            nRt.offsetMax = new Vector2(-4f, 0f);

            var track = AFUiTheme.CreatePanel(rt, "HpTrack", new Color(0.14f, 0.16f, 0.20f, 0.95f), addBorder: false);
            track.anchorMin = new Vector2(0.08f, 0.10f);
            track.anchorMax = new Vector2(0.92f, 0.30f);
            track.offsetMin = Vector2.zero;
            track.offsetMax = Vector2.zero;

            var fill = AFUiTheme.CreatePanel(track, "Fill", new Color(0.24f, 0.85f, 0.42f, 1f), addBorder: false);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            _hpFill = fill.GetComponent<Image>();
            _hpFill.type = Image.Type.Filled;
            _hpFill.fillMethod = Image.FillMethod.Horizontal;

            _rootGo = canvasGo;
            _rootGo.SetActive(false);
        }

        private void LateUpdate()
        {
            if (_player == null || _rootGo == null) return;

            bool show = _player.IsSpawned;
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
                string netName = _player.NetworkDisplayName.Value.ToString();
                if (string.IsNullOrWhiteSpace(netName))
                {
                    netName = _player.IsOwner
                        ? (GameSessionState.Instance?.Profile?.DisplayName ?? "Hero")
                        : "Teammate";
                }
                _nameText.text = netName;
                _nameText.color = _player.IsOwner ? new Color(1.0f, 0.88f, 0.42f) : new Color(0.55f, 0.90f, 1.0f);
            }

            if (_hpFill != null)
            {
                float maxHp = Mathf.Max(1f, _player.CombatModel.MaxHp);
                float curHp = (_player.IsSpawned && !_player.IsOwner)
                    ? _player.NetworkHp.Value
                    : _player.CombatModel.CurrentHp;
                _hpFill.fillAmount = Mathf.Clamp01(curHp / maxHp);
            }
        }
    }
}

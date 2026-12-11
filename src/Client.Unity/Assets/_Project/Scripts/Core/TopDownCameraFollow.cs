using AF.Client.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AF.Client.Core
{
    public class TopDownCameraFollow : MonoBehaviour
    {
        public static TopDownCameraFollow Instance { get; private set; }

        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 18.5f, -13.5f);
        [SerializeField] private float followSpeed = 9f;
        [SerializeField] private float cursorLookAheadMax = 2.0f;
        [SerializeField] private float bossFramingBias = 0.24f;
        [SerializeField] private float bossMaxRange = 22f;

        private float _shakeIntensity;
        private float _shakeTimer;
        private float _shakeDuration;
        private float _zoomPunchAmount;
        private float _zoomPunchTimer;
        private float _zoomPunchDuration;
        private Vector3 _smoothedAnchorOffset;
        private float _smoothedDistanceScale = 1f;
        private BossTelegraphAI _cachedBoss;
        private float _nextBossScanTime;
        private bool _fishingFocusActive;
        private Vector3 _fishingFocusPoint;

        public bool IsFishingFocusActive => _fishingFocusActive;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            if (TryGetComponent<Camera>(out var cam))
            {
                cam.fieldOfView = 36f;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetFishingFocus(bool active, Vector3 worldFocusPoint = default)
        {
            _fishingFocusActive = active;
            _fishingFocusPoint = worldFocusPoint;
        }

        public Transform Target
        {
            get => target;
            set => target = value;
        }

        public void AddShake(float intensity, float duration)
        {
            if (intensity <= 0f || duration <= 0f) return;
            if (intensity >= _shakeIntensity || _shakeTimer <= 0f)
            {
                _shakeIntensity = intensity;
                _shakeDuration = duration;
                _shakeTimer = duration;
            }
            else
            {
                _shakeTimer = Mathf.Max(_shakeTimer, duration);
            }
        }

        public void AddZoomPunch(float amount, float duration)
        {
            if (Mathf.Abs(amount) <= 0.01f || duration <= 0f) return;
            _zoomPunchAmount = Mathf.Clamp(amount, -4f, 4f);
            _zoomPunchDuration = duration;
            _zoomPunchTimer = duration;
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                var players = FindObjectsByType<PlayerCombatController>(FindObjectsSortMode.None);
                for (int i = 0; i < players.Length; i++)
                {
                    if (players[i] != null && players[i].IsLocalControlActive)
                    {
                        target = players[i].transform;
                        break;
                    }
                }
                if (target == null)
                {
                    var playerObj = GameObject.FindWithTag("Player");
                    if (playerObj != null)
                    {
                        target = playerObj.transform;
                    }
                }
            }

            if (target == null) return;

            if (Time.unscaledTime >= _nextBossScanTime)
            {
                _nextBossScanTime = Time.unscaledTime + 0.5f;
                if (_cachedBoss == null) _cachedBoss = FindFirstObjectByType<BossTelegraphAI>();
            }

            Vector3 desiredAnchorOffset = Vector3.zero;
            float targetDistScale = 1f;

            // 1. Fishing scenic focus (overrides look-ahead & zooms cleanly closer to pier + pond)
            if (_fishingFocusActive)
            {
                Vector3 toPond = _fishingFocusPoint - target.position;
                toPond.y = 0f;
                desiredAnchorOffset = Vector3.ClampMagnitude(toPond * 0.55f, 5.5f);
                targetDistScale = 0.62f;
            }
            else if (!Application.isBatchMode && Mouse.current != null && TryGetComponent<Camera>(out var cam))
            {
                Vector2 mousePos = Mouse.current.position.ReadValue();
                if (mousePos.x >= 0f && mousePos.y >= 0f && mousePos.x <= Screen.width && mousePos.y <= Screen.height)
                {
                    Ray ray = cam.ScreenPointToRay(mousePos);
                    Plane ground = new Plane(Vector3.up, target.position);
                    if (ground.Raycast(ray, out float enter))
                    {
                        Vector3 hit = ray.GetPoint(enter) - target.position;
                        hit.y = 0f;
                        desiredAnchorOffset += Vector3.ClampMagnitude(hit * 0.22f, cursorLookAheadMax);
                    }
                }
            }

            // 2. Boss encounter dynamic framing: bias slightly toward Boss & pull camera back to see telegraphs clearly
            if (!_fishingFocusActive && _cachedBoss != null && _cachedBoss.gameObject.activeInHierarchy && _cachedBoss.Model != null && !_cachedBoss.Model.IsDefeated)
            {
                Vector3 toBoss = _cachedBoss.transform.position - target.position;
                toBoss.y = 0f;
                float bossDist = toBoss.magnitude;
                if (bossDist <= bossMaxRange)
                {
                    desiredAnchorOffset += toBoss * bossFramingBias;
                    targetDistScale = Mathf.Lerp(1.04f, 1.28f, Mathf.Clamp01(bossDist / 16f));
                }
            }

            _smoothedAnchorOffset = Vector3.Lerp(_smoothedAnchorOffset, desiredAnchorOffset, Mathf.Clamp01(Time.deltaTime * 6f));
            _smoothedDistanceScale = Mathf.Lerp(_smoothedDistanceScale, targetDistScale, Mathf.Clamp01(Time.deltaTime * 4f));

            float zoomDelta = 0f;
            if (_zoomPunchTimer > 0f)
            {
                _zoomPunchTimer = Mathf.Max(0f, _zoomPunchTimer - Time.unscaledDeltaTime);
                float t = _zoomPunchDuration > 0f ? (_zoomPunchTimer / _zoomPunchDuration) : 0f;
                zoomDelta = _zoomPunchAmount * Mathf.Sin(t * Mathf.PI);
            }

            Vector3 scaledOffset = offset.normalized * Mathf.Max(8f, offset.magnitude * _smoothedDistanceScale - zoomDelta);
            Vector3 focusPoint = target.position + _smoothedAnchorOffset;
            Vector3 desiredPos = focusPoint + scaledOffset;
            transform.position = Vector3.Lerp(transform.position, desiredPos, Mathf.Clamp01(followSpeed * Time.deltaTime));

            Vector3 lookTarget = focusPoint + Vector3.up * 0.8f;
            if (_shakeTimer > 0f)
            {
                _shakeTimer = Mathf.Max(0f, _shakeTimer - Time.unscaledDeltaTime);
                float damper = _shakeDuration > 0f ? (_shakeTimer / _shakeDuration) : 0f;
                Vector3 shakeOffset = Random.insideUnitSphere * (_shakeIntensity * damper);
                transform.position += shakeOffset;
                lookTarget += shakeOffset * 0.35f;
            }

            transform.LookAt(lookTarget);
        }
    }
}

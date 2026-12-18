using System.Collections.Generic;
using AF.Client.Combat;
using AF.Client.Homestead;
using AF.Client.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AF.Client.Core
{
    /// <summary>
    /// Elden Ring third-person free-orbit camera with smooth zoom (2.2m Elden Ring close-up to 20m overview),
    /// seamless transition to First-Person mode (scroll in &lt; 1.55m or press P / F5),
    /// free vertical pitch, SphereCast collision avoidance, cursor lock management, smart MMB/V lock-on or reset,
    /// fishing scenic focus, and screen-shake/zoom-punch combat feedback.
    /// </summary>
    public class TopDownCameraFollow : MonoBehaviour
    {
        public static TopDownCameraFollow Instance { get; private set; }

        [Header("Target & Elden Ring Orbit Framing")]
        [SerializeField] private Transform target;
        [SerializeField] private float defaultDistance = 4.5f;
        [SerializeField] private float minDistance = 2.2f;
        [SerializeField] private float maxDistance = 20.0f;
        [SerializeField] private float defaultPitch = 14f;
        [SerializeField] private float minPitch = -78f;
        [SerializeField] private float maxPitch = 82f;
        [SerializeField] private float closeFov = 62f;
        [SerializeField] private float farFov = 46f;
        [SerializeField] private float closePivotHeight = 0.82f;
        [SerializeField] private float farPivotHeight = 0.10f;
        [SerializeField] private float shoulderOffsetX = 0.42f;
        [SerializeField] private float bowAimExtraShoulderX = 0.20f;
        [SerializeField] private float bowAimZoomOffset = 0.55f;

        [Header("First-Person Mode")]
        [SerializeField] private float firstPersonFov = 68f;
        [SerializeField] private float firstPersonEnterThreshold = 1.55f;
        [SerializeField] private float firstPersonExitDistance = 2.6f;
        [SerializeField] private float firstPersonEyeHeight = 0.30f;

        [Header("Input & Smoothing")]
        [SerializeField] private float mouseOrbitSpeed = 0.16f;
        [SerializeField] private float orbitSmoothing = 14f;
        [SerializeField] private float zoomSmoothing = 10f;
        [SerializeField] private float resetYawSpeed = 10f;
        [SerializeField] private float followSpeed = 16f;

        [Header("Lock-on & Collision")]
        [SerializeField] private float lockOnMaxRange = 24f;
        [SerializeField] private float lockOnBreakRange = 30f;
        [SerializeField] private float collisionRadius = 0.25f;

        private Camera _cam;
        private float _currentYaw;
        private float _targetYaw;
        private float _currentPitch;
        private float _targetPitch;
        private float _currentDistance;
        private float _targetDistance;
        private bool _isResettingYaw;

        private float _shakeIntensity;
        private float _shakeTimer;
        private float _shakeDuration;
        private Vector3 _shakeDirection;
        private float _shakeSeed;
        private float _zoomPunchAmount;
        private float _zoomPunchTimer;
        private float _zoomPunchDuration;

        private Vector3 _smoothedFocusOffset;
        private bool _fishingFocusActive;
        private Vector3 _fishingFocusPoint;
        private HomesteadBuildModeController _cachedBuildMode;
        private bool _buildCameraOverrideActive;
        private float _preBuildCameraPitch = 14f;
        private float _preBuildCameraDistance = 4.5f;
        private bool _preBuildFirstPerson;
        private const float BuildModeOverheadPitch = 52f;
        private const float BuildModeOverheadDistance = 15.5f;

        private Transform _lockOnTarget;
        private RectTransform _lockOnReticleRoot;
        private RectTransform _lockOnReticleRingRect;
        private Image _lockOnReticleCore;
        private Image _lockOnReticleHalo;
        private Image _lockOnReticleRing;
        private static Sprite _reticleDotSprite;
        private static Sprite _reticleRingSprite;
        private float _nextReticlePulse;
        private float _reticleAcquireAnim;
        private readonly List<Transform> _lockCandidateBuffer = new List<Transform>(16);
        private float _lockSwitchAccumX;
        private float _lockSwitchWindowTimer;
        private float _lockSwitchCooldown;
        private float _lockOnManualPitchTimer;

        private bool _isFirstPerson;
        private float _preFirstPersonDistance = 4.5f;
        private Animator _cachedTargetAnimator;
        private PlayerCombatController _cachedTargetCombat;
        private float _bowAimBlend;
        private readonly HashSet<Renderer> _fpHiddenRenderers = new HashSet<Renderer>();
        private readonly List<Renderer> _fpTempRenderers = new List<Renderer>();

        public float CurrentDistance => _currentDistance;
        public float TargetDistance => _targetDistance;
        public float MinDistance => minDistance;
        public float MaxDistance => maxDistance;
        public float CurrentYaw => _currentYaw;
        public float TargetYaw => _targetYaw;
        public float CurrentPitch => _currentPitch;
        public float TargetPitch => _targetPitch;
        public float MinPitch => minPitch;
        public float MaxPitch => maxPitch;
        public Transform LockOnTarget => _lockOnTarget;
        public bool IsLockedOn => _lockOnTarget != null;
        public bool IsLockOnReticleVisible => _lockOnReticleRoot != null && _lockOnReticleRoot.gameObject.activeSelf;
        public bool IsFirstPerson => _isFirstPerson;
        public bool IsFishingFocusActive => _fishingFocusActive;
        public bool IsBuildCameraOverrideActive => _buildCameraOverrideActive;
        public bool HasBlockingModalOpen => IsAnyUiModalOpen();
        public bool IsCursorLockedGameplay => !Application.isBatchMode && Cursor.lockState == CursorLockMode.Locked;
        public bool IsAltCursorHeld { get; private set; }
        public bool IsFreeCursorHeld => IsAltCursorHeld;

        public Transform Target
        {
            get => target;
            set => target = value;
        }

        private void Awake()
        {
            if (Instance == null) Instance = this;

            _currentYaw = 0f;
            _targetYaw = 0f;
            _currentPitch = Mathf.Clamp(defaultPitch, minPitch, maxPitch);
            _targetPitch = _currentPitch;
            _currentDistance = Mathf.Clamp(defaultDistance, minDistance, maxDistance);
            _targetDistance = _currentDistance;

            if (TryGetComponent<Camera>(out _cam))
            {
                _cam.fieldOfView = closeFov;
            }
        }

        private void OnDisable()
        {
            RestoreFirstPersonRenderers();
        }

        private void OnDestroy()
        {
            RestoreFirstPersonRenderers();

            if (_lockOnReticleRoot != null)
            {
                Destroy(_lockOnReticleRoot.gameObject);
                _lockOnReticleRoot = null;
                _lockOnReticleRingRect = null;
                _lockOnReticleCore = null;
                _lockOnReticleHalo = null;
                _lockOnReticleRing = null;
            }

            if (!Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (Instance == this) Instance = null;
        }

        public void SetFishingFocus(bool active, Vector3 worldFocusPoint = default)
        {
            _fishingFocusActive = active;
            _fishingFocusPoint = worldFocusPoint;
        }

        public void AddShake(float intensity, float duration)
        {
            if (intensity <= 0f || duration <= 0f) return;
            if (intensity >= _shakeIntensity || _shakeTimer <= 0f)
            {
                _shakeDirection = Vector3.zero;
                _shakeSeed = Random.Range(0f, 100f);
                _shakeIntensity = intensity;
                _shakeDuration = duration;
                _shakeTimer = duration;
            }
            else
            {
                _shakeTimer = Mathf.Max(_shakeTimer, duration);
            }
        }

        public void AddDirectionalShake(Vector3 worldImpulseDir, float intensity, float duration)
        {
            if (intensity <= 0f || duration <= 0f) return;
            Vector3 normDir = worldImpulseDir.sqrMagnitude > 0.0001f ? worldImpulseDir.normalized : Vector3.zero;
            if (intensity >= _shakeIntensity || _shakeTimer <= 0f)
            {
                _shakeDirection = normDir;
                _shakeSeed = Random.Range(0f, 100f);
                _shakeIntensity = intensity;
                _shakeDuration = duration;
                _shakeTimer = duration;
            }
            else
            {
                if (normDir.sqrMagnitude > 0.0001f)
                {
                    _shakeDirection = normDir;
                }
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

        public Vector3 GetCameraForwardXZ()
        {
            Vector3 fwd = Quaternion.Euler(0f, _currentYaw, 0f) * Vector3.forward;
            fwd.y = 0f;
            return fwd.sqrMagnitude > 0.0001f ? fwd.normalized : Vector3.forward;
        }

        public Vector3 GetCameraRightXZ()
        {
            Vector3 right = Quaternion.Euler(0f, _currentYaw, 0f) * Vector3.right;
            right.y = 0f;
            return right.sqrMagnitude > 0.0001f ? right.normalized : Vector3.right;
        }

        public Vector3 GetCameraForward3D()
        {
            return (Quaternion.Euler(_currentPitch, _currentYaw, 0f) * Vector3.forward).normalized;
        }

        public void SetFirstPerson(bool enabled)
        {
            if (_isFirstPerson == enabled) return;

            if (enabled)
            {
                _preFirstPersonDistance = Mathf.Clamp(_targetDistance, minDistance, maxDistance);
                _isFirstPerson = true;
                EnsureFirstPersonRenderersHidden();
            }
            else
            {
                _isFirstPerson = false;
                RestoreFirstPersonRenderers();
                float restoreDist = Mathf.Clamp(
                    _preFirstPersonDistance > minDistance + 0.05f ? _preFirstPersonDistance : firstPersonExitDistance,
                    minDistance,
                    maxDistance);
                _targetDistance = restoreDist;
                _currentDistance = Mathf.Min(_currentDistance, restoreDist);
            }
        }

        public void ToggleFirstPerson()
        {
            SetFirstPerson(!_isFirstPerson);
        }

        public void SetZoomDistance(float distance)
        {
            if (_isFirstPerson && distance >= minDistance)
            {
                SetFirstPerson(false);
            }
            float clamped = Mathf.Clamp(distance, minDistance, maxDistance);
            _targetDistance = clamped;
            _currentDistance = clamped;
        }

        public void AdjustZoom(float delta)
        {
            _targetDistance = Mathf.Clamp(_targetDistance + delta, minDistance, maxDistance);
        }

        public void AdjustOrbit(float deltaYaw, float deltaPitch, bool immediate = false)
        {
            _isResettingYaw = false;
            _targetYaw = Mathf.Repeat(_targetYaw + deltaYaw, 360f);
            _targetPitch = Mathf.Clamp(_targetPitch + deltaPitch, minPitch, maxPitch);
            if (immediate)
            {
                _currentYaw = _targetYaw;
                _currentPitch = _targetPitch;
            }
        }

        public void ResetCameraBehindTarget(bool immediate = false)
        {
            ClearLockOn();
            float desiredYaw = target != null ? target.eulerAngles.y : 0f;
            _targetYaw = desiredYaw;
            _isResettingYaw = !immediate;
            if (immediate)
            {
                _currentYaw = desiredYaw;
            }
        }

        public bool TryToggleLockOnOrReset()
        {
            if (_lockOnTarget != null)
            {
                ClearLockOn();
                return false;
            }

            Transform found = FindBestLockOnTarget();
            if (found != null)
            {
                _lockOnTarget = found;
                _isResettingYaw = false;
                _reticleAcquireAnim = 1f;
                _lockSwitchAccumX = 0f;
                _lockSwitchWindowTimer = 0f;
                UpdateLockOnReticle(visible: true);
                return true;
            }

            ResetCameraBehindTarget(immediate: false);
            return false;
        }

        public void ClearLockOn()
        {
            _lockOnTarget = null;
            UpdateLockOnReticle(visible: false);
        }

        private void LateUpdate()
        {
            ResolveTargetIfNeeded();
            if (target == null) return;

            bool anyModalOpen = IsAnyUiModalOpen();
            bool buildModeActive = IsBuildModeActive();
            SyncBuildCameraMode(buildModeActive);
            bool freeCursorHeld = Keyboard.current != null && Keyboard.current.leftCtrlKey.isPressed;
            IsAltCursorHeld = freeCursorHeld;

            UpdateCursorLockState(anyModalOpen, buildModeActive, freeCursorHeld);

            if (!Application.isBatchMode)
            {
                HandleZoomInput(anyModalOpen);
                HandleOrbitInput(anyModalOpen, buildModeActive, freeCursorHeld);
                HandleLockOnAndResetInput(anyModalOpen, buildModeActive, freeCursorHeld);
                HandleFirstPersonToggleInput(anyModalOpen);
            }

            ValidateAndTrackLockOn();

            float dt = Time.unscaledDeltaTime;
            float yawRate = _isResettingYaw ? resetYawSpeed : orbitSmoothing;
            _currentYaw = Mathf.LerpAngle(_currentYaw, _targetYaw, Mathf.Clamp01(dt * yawRate));
            if (_isResettingYaw && Mathf.Abs(Mathf.DeltaAngle(_currentYaw, _targetYaw)) < 0.4f)
            {
                _currentYaw = _targetYaw;
                _isResettingYaw = false;
            }

            _currentPitch = Mathf.Lerp(_currentPitch, _targetPitch, Mathf.Clamp01(dt * orbitSmoothing));

            if (_isFirstPerson)
            {
                EnsureFirstPersonRenderersHidden();
                if (_cam != null || TryGetComponent<Camera>(out _cam))
                {
                    _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, firstPersonFov, Mathf.Clamp01(dt * 12f));
                }

                Vector3 eyePos = ResolveFirstPersonEyePosition();
                Vector3 fpShake = ComputeShakeOffset(dt, 0.65f);

                transform.position = eyePos + fpShake;
                transform.rotation = Quaternion.Euler(_currentPitch, _currentYaw, 0f);
                if (IsLockedOn)
                {
                    UpdateLockOnReticle(visible: true);
                }
                return;
            }

            _currentDistance = Mathf.Lerp(_currentDistance, _targetDistance, Mathf.Clamp01(dt * zoomSmoothing));

            float zoomT = Mathf.InverseLerp(minDistance, maxDistance, _currentDistance);
            if (_cam != null || TryGetComponent<Camera>(out _cam))
            {
                _cam.fieldOfView = Mathf.Lerp(closeFov, farFov, zoomT);
            }

            if (_cachedTargetCombat == null || _cachedTargetCombat.transform != target)
            {
                target.TryGetComponent(out _cachedTargetCombat);
            }
            bool bowAiming = _cachedTargetCombat != null && _cachedTargetCombat.IsDrawingBow;
            _bowAimBlend = Mathf.Lerp(_bowAimBlend, bowAiming ? 1f : 0f, Mathf.Clamp01(dt * 10f));

            Vector3 desiredFocusOffset = Vector3.zero;
            float effectiveDist = _currentDistance;

            if (_fishingFocusActive)
            {
                Vector3 toPond = _fishingFocusPoint - target.position;
                toPond.y = 0f;
                desiredFocusOffset = Vector3.ClampMagnitude(toPond * 0.30f, 3.0f);
                effectiveDist = Mathf.Min(_currentDistance, 14.0f);
            }
            else if (IsLockedOn)
            {
                Vector3 toEnemy = _lockOnTarget.position - target.position;
                toEnemy.y = 0f;
                desiredFocusOffset = Vector3.ClampMagnitude(toEnemy * 0.22f, 2.8f);
            }

            _smoothedFocusOffset = Vector3.Lerp(_smoothedFocusOffset, desiredFocusOffset, Mathf.Clamp01(Time.deltaTime * 6f));

            float zoomDelta = 0f;
            if (_zoomPunchTimer > 0f)
            {
                _zoomPunchTimer = Mathf.Max(0f, _zoomPunchTimer - dt);
                float t = _zoomPunchDuration > 0f ? (_zoomPunchTimer / _zoomPunchDuration) : 0f;
                zoomDelta = _zoomPunchAmount * Mathf.Sin(t * Mathf.PI);
            }

            float pivotHeight = Mathf.Lerp(closePivotHeight, farPivotHeight, zoomT);
            float dynamicShoulderX = (shoulderOffsetX + bowAimExtraShoulderX * _bowAimBlend) * (1f - zoomT);
            Vector3 shoulderVec = (_fishingFocusActive || _buildCameraOverrideActive)
                ? Vector3.zero
                : (Quaternion.Euler(0f, _currentYaw, 0f) * Vector3.right) * dynamicShoulderX;
            Vector3 focusPoint = target.position + Vector3.up * pivotHeight + shoulderVec + _smoothedFocusOffset;
            Quaternion orbitRot = Quaternion.Euler(_currentPitch, _currentYaw, 0f);
            Vector3 dirFromFocus = orbitRot * Vector3.back;

            float desiredDist = Mathf.Clamp(effectiveDist - bowAimZoomOffset * _bowAimBlend - zoomDelta, minDistance, maxDistance + 2f);
            float safeDist = ResolveCollisionDistance(focusPoint, dirFromFocus, desiredDist);

            float minCameraY = target.position.y - 0.75f;
            Vector3 desiredCamPos = focusPoint + dirFromFocus * safeDist;
            desiredCamPos.y = Mathf.Max(desiredCamPos.y, minCameraY);

            float posLerp = followSpeed > 0f ? Mathf.Clamp01(followSpeed * Time.deltaTime) : 1f;
            Vector3 finalPos = Vector3.Lerp(transform.position, desiredCamPos, posLerp);
            if ((finalPos - desiredCamPos).sqrMagnitude > 64f)
            {
                finalPos = desiredCamPos;
            }
            finalPos.y = Mathf.Max(finalPos.y, minCameraY);

            Vector3 lookTarget = focusPoint;
            Vector3 shakeOffset = ComputeShakeOffset(dt, 1.0f);
            if (shakeOffset.sqrMagnitude > 0f)
            {
                finalPos += shakeOffset;
                lookTarget += shakeOffset * 0.35f;
            }

            transform.position = finalPos;
            Vector3 toLookTarget = lookTarget - finalPos;
            Quaternion lookAtRot = toLookTarget.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(toLookTarget.normalized, Vector3.up)
                : orbitRot;
            float skyLookBlend = Mathf.InverseLerp(0f, -12f, _currentPitch);
            transform.rotation = Quaternion.Slerp(lookAtRot, orbitRot, skyLookBlend);

            if (IsLockedOn)
            {
                UpdateLockOnReticle(visible: true);
            }
        }

        private void ResolveTargetIfNeeded()
        {
            if (target != null) return;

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

        private void UpdateCursorLockState(bool anyModalOpen, bool buildModeActive, bool altHeld)
        {
            if (Application.isBatchMode) return;

            if (anyModalOpen || buildModeActive || altHeld)
            {
                if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
                if (!Cursor.visible) Cursor.visible = true;
                return;
            }

            if (!Application.isFocused) return;

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                bool clickedGameplay = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !pointerOverUi;
                if (clickedGameplay || !pointerOverUi)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }
            else if (Cursor.visible)
            {
                Cursor.visible = false;
            }
        }

        private void HandleZoomInput(bool anyModalOpen)
        {
            if (anyModalOpen || Mouse.current == null) return;

            float scrollY = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scrollY) <= 0.01f) return;

            float step = Mathf.Sign(scrollY) * Mathf.Clamp(Mathf.Abs(scrollY) / 120f, 0.35f, 2.5f);
            float zoomFraction = Mathf.InverseLerp(minDistance, maxDistance, _targetDistance);
            float delta = -step * Mathf.Lerp(1.1f, 3.2f, zoomFraction);

            if (_isFirstPerson)
            {
                if (delta > 0f)
                {
                    SetFirstPerson(false);
                    _targetDistance = Mathf.Clamp(firstPersonExitDistance, minDistance, maxDistance);
                }
                return;
            }

            if (delta < 0f && (_targetDistance <= minDistance + 0.08f || _targetDistance + delta < firstPersonEnterThreshold))
            {
                SetFirstPerson(true);
                return;
            }

            AdjustZoom(delta);
        }

        private void HandleFirstPersonToggleInput(bool anyModalOpen)
        {
            if (anyModalOpen || Keyboard.current == null) return;
            if (RpgMenuController.IsAnyInputFocused()) return;

            if (Keyboard.current.pKey.wasPressedThisFrame || Keyboard.current.f5Key.wasPressedThisFrame)
            {
                ToggleFirstPerson();
            }
        }

        private Vector3 ResolveFirstPersonEyePosition()
        {
            if (target == null) return transform.position;
            if (_cachedTargetAnimator == null || _cachedTargetAnimator.gameObject != target.gameObject)
            {
                _cachedTargetAnimator = target.GetComponentInChildren<Animator>();
            }
            if (_cachedTargetAnimator != null && _cachedTargetAnimator.isHuman)
            {
                Transform head = _cachedTargetAnimator.GetBoneTransform(HumanBodyBones.Head);
                if (head != null)
                {
                    return head.position + Vector3.up * 0.08f;
                }
            }
            return target.position + Vector3.up * firstPersonEyeHeight;
        }

        private void EnsureFirstPersonRenderersHidden()
        {
            if (target == null) return;
            Transform modelSlot = target.Find("ModelSlot");
            Transform root = modelSlot != null ? modelSlot : target;
            _fpTempRenderers.Clear();
            root.GetComponentsInChildren(true, _fpTempRenderers);
            for (int i = 0; i < _fpTempRenderers.Count; i++)
            {
                Renderer r = _fpTempRenderers[i];
                if (r == null) continue;
                if (modelSlot == null && (r.gameObject.name.StartsWith("SkillIndicator", System.StringComparison.Ordinal) ||
                                          r.gameObject.name.StartsWith("Diegetic", System.StringComparison.Ordinal) ||
                                          r.gameObject.name.StartsWith("Overhead", System.StringComparison.Ordinal)))
                {
                    continue;
                }
                if (!r.forceRenderingOff)
                {
                    r.forceRenderingOff = true;
                }
                _fpHiddenRenderers.Add(r);
            }
        }

        private void RestoreFirstPersonRenderers()
        {
            if (_fpHiddenRenderers.Count == 0) return;
            foreach (Renderer r in _fpHiddenRenderers)
            {
                if (r != null)
                {
                    r.forceRenderingOff = false;
                }
            }
            _fpHiddenRenderers.Clear();
        }

        private void HandleOrbitInput(bool anyModalOpen, bool buildModeActive, bool altHeld)
        {
            float unscaledDt = Time.unscaledDeltaTime;
            if (_lockSwitchCooldown > 0f) _lockSwitchCooldown = Mathf.Max(0f, _lockSwitchCooldown - unscaledDt);
            if (_lockSwitchWindowTimer > 0f)
            {
                _lockSwitchWindowTimer = Mathf.Max(0f, _lockSwitchWindowTimer - unscaledDt);
                if (_lockSwitchWindowTimer <= 0f) _lockSwitchAccumX = 0f;
            }
            if (_lockOnManualPitchTimer > 0f) _lockOnManualPitchTimer = Mathf.Max(0f, _lockOnManualPitchTimer - unscaledDt);

            if (anyModalOpen || altHeld || Mouse.current == null) return;

            bool canOrbit = Cursor.lockState == CursorLockMode.Locked
                            || (buildModeActive && (Mouse.current.rightButton.isPressed || Mouse.current.middleButton.isPressed));
            if (!canOrbit) return;

            Vector2 delta = Mouse.current.delta.ReadValue();
            if (delta.sqrMagnitude <= 0.0001f) return;

            float sens = ClientRuntimeConfig.LoadCameraSensitivity();
            _isResettingYaw = false;
            if (!IsLockedOn)
            {
                _targetYaw = Mathf.Repeat(_targetYaw + delta.x * mouseOrbitSpeed * sens, 360f);
            }
            else
            {
                if (Mathf.Abs(delta.x) > 0.5f)
                {
                    if (delta.x * _lockSwitchAccumX < 0f) _lockSwitchAccumX = 0f;
                    _lockSwitchAccumX += delta.x;
                    _lockSwitchWindowTimer = 0.18f;
                    float switchThreshold = 22f * Mathf.Max(0.5f, sens);
                    if (_lockSwitchCooldown <= 0f && Mathf.Abs(_lockSwitchAccumX) >= switchThreshold)
                    {
                        int dir = _lockSwitchAccumX > 0f ? 1 : -1;
                        _lockSwitchAccumX = 0f;
                        _lockSwitchWindowTimer = 0f;
                        _lockSwitchCooldown = 0.28f;
                        TrySwitchLockOnTarget(dir, allowWrap: false);
                    }
                }
                if (Mathf.Abs(delta.y) > 0.5f)
                {
                    _lockOnManualPitchTimer = 0.65f;
                }
            }
            _targetPitch = Mathf.Clamp(_targetPitch - delta.y * mouseOrbitSpeed * sens, minPitch, maxPitch);
        }

        private void HandleLockOnAndResetInput(bool anyModalOpen, bool buildModeActive, bool altHeld)
        {
            if (anyModalOpen || altHeld) return;

            bool mmbPressed = !buildModeActive && Mouse.current != null && Mouse.current.middleButton.wasPressedThisFrame;
            bool vPressed = Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame;
            if (mmbPressed || vPressed)
            {
                TryToggleLockOnOrReset();
                return;
            }

            if (IsLockedOn && Keyboard.current != null && !RpgMenuController.IsAnyInputFocused())
            {
                if (Keyboard.current.leftBracketKey.wasPressedThisFrame)
                {
                    TrySwitchLockOnTarget(-1, allowWrap: true);
                }
                else if (Keyboard.current.rightBracketKey.wasPressedThisFrame)
                {
                    TrySwitchLockOnTarget(1, allowWrap: true);
                }
            }
        }

        private void ValidateAndTrackLockOn()
        {
            if (_lockOnTarget == null) return;

            if (IsTargetDefeatedOrInactive(_lockOnTarget))
            {
                Transform nextTarget = FindBestLockOnTarget(_lockOnTarget);
                if (nextTarget != null)
                {
                    _lockOnTarget = nextTarget;
                    _reticleAcquireAnim = 1f;
                    _lockSwitchAccumX = 0f;
                    _lockSwitchWindowTimer = 0f;
                }
                else
                {
                    ClearLockOn();
                    return;
                }
            }
            else if (!IsTargetValidForLockOn(_lockOnTarget, lockOnBreakRange))
            {
                ClearLockOn();
                return;
            }

            Vector3 toEnemy = _lockOnTarget.position - target.position;
            toEnemy.y = 0f;
            float horizDist = toEnemy.magnitude;
            if (horizDist > 0.2f)
            {
                float desiredYaw = Mathf.Atan2(toEnemy.x, toEnemy.z) * Mathf.Rad2Deg;
                _targetYaw = Mathf.LerpAngle(_targetYaw, desiredYaw, Mathf.Clamp01(Time.unscaledDeltaTime * 10f));
            }

            if (_lockOnManualPitchTimer <= 0f && !_isFirstPerson)
            {
                Vector3 anchorPos = GetLockOnAnchorWorldPosition(_lockOnTarget);
                float desiredPitch = Mathf.Clamp(
                    Mathf.Lerp(20f, 11f, Mathf.InverseLerp(3f, 16f, horizDist))
                    - Mathf.Clamp((anchorPos.y - target.position.y - 1.2f) * 3.5f, -6f, 8f),
                    6f,
                    30f);
                _targetPitch = Mathf.Lerp(_targetPitch, desiredPitch, Mathf.Clamp01(Time.unscaledDeltaTime * 3.5f));
            }
        }

        public bool TrySwitchLockOnTarget(int direction, bool allowWrap = false)
        {
            if (_lockOnTarget == null || target == null || direction == 0) return false;

            CollectLockOnCandidates(_lockCandidateBuffer, lockOnMaxRange);
            if (_lockCandidateBuffer.Count <= 1) return false;

            bool hasCam = _cam != null || TryGetComponent<Camera>(out _cam);
            Vector3 currentAnchor = GetLockOnAnchorWorldPosition(_lockOnTarget);
            float currentX = hasCam ? _cam.WorldToViewportPoint(currentAnchor).x : 0.5f;
            Vector3 camRight = GetCameraRightXZ();

            Transform bestForward = null;
            float bestForwardOffset = float.MaxValue;
            Transform wrapCandidate = null;
            float wrapExtremeOffset = float.MinValue;

            int sign = direction > 0 ? 1 : -1;
            for (int i = 0; i < _lockCandidateBuffer.Count; i++)
            {
                Transform candidate = _lockCandidateBuffer[i];
                if (candidate == null || candidate == _lockOnTarget) continue;

                float horizontalDelta;
                if (hasCam)
                {
                    Vector3 vp = _cam.WorldToViewportPoint(GetLockOnAnchorWorldPosition(candidate));
                    if (vp.z > 0.05f)
                    {
                        horizontalDelta = vp.x - currentX;
                    }
                    else
                    {
                        Vector3 rel = candidate.position - _lockOnTarget.position;
                        rel.y = 0f;
                        horizontalDelta = Vector3.Dot(rel, camRight);
                    }
                }
                else
                {
                    Vector3 rel = candidate.position - _lockOnTarget.position;
                    rel.y = 0f;
                    horizontalDelta = Vector3.Dot(rel, camRight);
                }

                float signedOffset = horizontalDelta * sign;
                if (signedOffset > 0.005f && signedOffset < bestForwardOffset)
                {
                    bestForwardOffset = signedOffset;
                    bestForward = candidate;
                }

                if (allowWrap && -signedOffset > wrapExtremeOffset)
                {
                    wrapExtremeOffset = -signedOffset;
                    wrapCandidate = candidate;
                }
            }

            Transform chosen = bestForward != null ? bestForward : (allowWrap ? wrapCandidate : null);
            if (chosen == null) return false;

            _lockOnTarget = chosen;
            _reticleAcquireAnim = 1f;
            _isResettingYaw = false;
            UpdateLockOnReticle(visible: true);
            return true;
        }

        public Vector3 GetLockOnAnchorWorldPosition(Transform lockTarget)
        {
            if (lockTarget == null) return Vector3.zero;

            var anim = lockTarget.GetComponentInChildren<Animator>();
            if (anim != null && anim.isHuman)
            {
                Transform chest = anim.GetBoneTransform(HumanBodyBones.Chest);
                if (chest != null) return chest.position;
            }

            var col = lockTarget.GetComponentInChildren<Collider>();
            if (col != null)
            {
                return col.bounds.center + Vector3.up * 0.15f;
            }

            bool isBoss = lockTarget.GetComponent<BossTelegraphAI>() != null;
            return lockTarget.position + Vector3.up * (isBoss ? 1.75f : 1.20f);
        }

        private void CollectLockOnCandidates(List<Transform> outList, float maxRange)
        {
            outList.Clear();
            if (target == null) return;

            var bosses = FindObjectsByType<BossTelegraphAI>(FindObjectsSortMode.None);
            for (int i = 0; i < bosses.Length; i++)
            {
                var boss = bosses[i];
                if (boss != null && IsTargetValidForLockOn(boss.transform, maxRange))
                {
                    outList.Add(boss.transform);
                }
            }

            var guards = FindObjectsByType<ArenaGuardAI>(FindObjectsSortMode.None);
            for (int i = 0; i < guards.Length; i++)
            {
                var guard = guards[i];
                if (guard != null && IsTargetValidForLockOn(guard.transform, maxRange))
                {
                    outList.Add(guard.transform);
                }
            }
        }

        private Transform FindBestLockOnTarget(Transform exclude = null)
        {
            if (target == null) return null;

            CollectLockOnCandidates(_lockCandidateBuffer, lockOnMaxRange);
            if (_lockCandidateBuffer.Count == 0) return null;

            Vector3 camFwd = GetCameraForwardXZ();

            // Pass 1: Close-threat priority (guard/enemy directly in front within 9.5m)
            Transform bestClose = null;
            float bestCloseScore = float.MaxValue;
            for (int i = 0; i < _lockCandidateBuffer.Count; i++)
            {
                Transform candidate = _lockCandidateBuffer[i];
                if (candidate == null || candidate == exclude) continue;

                Vector3 delta = candidate.position - target.position;
                delta.y = 0f;
                float dist = delta.magnitude;
                float dot = dist > 0.01f ? Vector3.Dot(camFwd, delta / dist) : 1f;
                if (dist <= 9.5f && dot >= 0.60f)
                {
                    float score = ScoreLockOnCandidate(candidate, camFwd);
                    if (score < bestCloseScore)
                    {
                        bestCloseScore = score;
                        bestClose = candidate;
                    }
                }
            }
            if (bestClose != null) return bestClose;

            // Pass 2: Boss priority fallback
            Transform bestBoss = null;
            float bestBossScore = float.MaxValue;
            for (int i = 0; i < _lockCandidateBuffer.Count; i++)
            {
                Transform candidate = _lockCandidateBuffer[i];
                if (candidate == null || candidate == exclude) continue;
                if (candidate.GetComponent<BossTelegraphAI>() == null) continue;

                float score = ScoreLockOnCandidate(candidate, camFwd);
                if (score < bestBossScore)
                {
                    bestBossScore = score;
                    bestBoss = candidate;
                }
            }
            if (bestBoss != null) return bestBoss;

            // Pass 3: Remaining enemies fallback
            Transform bestAny = null;
            float bestAnyScore = float.MaxValue;
            for (int i = 0; i < _lockCandidateBuffer.Count; i++)
            {
                Transform candidate = _lockCandidateBuffer[i];
                if (candidate == null || candidate == exclude) continue;

                float score = ScoreLockOnCandidate(candidate, camFwd);
                if (score < bestAnyScore)
                {
                    bestAnyScore = score;
                    bestAny = candidate;
                }
            }

            return bestAny;
        }

        private float ScoreLockOnCandidate(Transform candidate, Vector3 camFwd)
        {
            Vector3 delta = candidate.position - target.position;
            delta.y = 0f;
            float dist = delta.magnitude;
            float anglePenalty = dist > 0.01f ? (1f - Vector3.Dot(camFwd, delta / dist)) * 6f : 0f;
            return dist + anglePenalty;
        }

        private bool IsTargetDefeatedOrInactive(Transform candidate)
        {
            if (candidate == null || !candidate.gameObject.activeInHierarchy) return true;
            if (candidate.TryGetComponent<BossTelegraphAI>(out var boss))
            {
                return boss.Model == null || boss.Model.IsDefeated;
            }
            if (candidate.TryGetComponent<ArenaGuardAI>(out var guard))
            {
                return guard.IsDefeated;
            }
            return true;
        }

        private bool IsTargetValidForLockOn(Transform candidate, float maxRange)
        {
            if (candidate == null || !candidate.gameObject.activeInHierarchy || target == null) return false;
            if (Vector3.Distance(target.position, candidate.position) > maxRange) return false;

            if (candidate.TryGetComponent<BossTelegraphAI>(out var boss))
            {
                return boss.Model != null && !boss.Model.IsDefeated;
            }
            if (candidate.TryGetComponent<ArenaGuardAI>(out var guard))
            {
                return !guard.IsDefeated;
            }
            return false;
        }

        private float ResolveCollisionDistance(Vector3 focusPoint, Vector3 dirFromFocus, float desiredDist)
        {
            var hits = Physics.SphereCastAll(focusPoint, collisionRadius, dirFromFocus, desiredDist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearest = desiredDist;
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i].collider;
                if (col == null || ShouldIgnoreCollisionCollider(col)) continue;
                float hitDist = Mathf.Max(0.9f, hits[i].distance - 0.15f);
                if (hitDist < nearest)
                {
                    nearest = hitDist;
                }
            }
            return nearest;
        }

        private bool ShouldIgnoreCollisionCollider(Collider col)
        {
            if (target != null && (col.transform == target || col.transform.IsChildOf(target))) return true;
            if (col.GetComponentInParent<PlayerCombatController>() != null) return true;
            if (col.GetComponentInParent<BossTelegraphAI>() != null) return true;
            if (col.GetComponentInParent<ArenaGuardAI>() != null) return true;
            return false;
        }

        private Vector3 ComputeShakeOffset(float dt, float ampScale)
        {
            if (_shakeTimer <= 0f) return Vector3.zero;
            _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);
            float damper = _shakeDuration > 0f ? (_shakeTimer / _shakeDuration) : 0f;
            float progress = _shakeDuration > 0f ? (1f - damper) : 1f;
            float sampleT = Time.unscaledTime * 38f + _shakeSeed;
            Vector3 perlin = new Vector3(
                Mathf.PerlinNoise(sampleT, 13.7f) - 0.5f,
                Mathf.PerlinNoise(sampleT + 27.3f, 5.1f) - 0.5f,
                Mathf.PerlinNoise(51.9f, sampleT) - 0.5f) * 2f;
            bool hasDir = _shakeDirection.sqrMagnitude > 0.01f;
            Vector3 sway = perlin * (_shakeIntensity * (hasDir ? 0.55f : 0.90f) * damper);
            Vector3 recoil = hasDir ? _shakeDirection * (_shakeIntensity * 0.65f * Mathf.Sin(progress * Mathf.PI) * damper) : Vector3.zero;
            return (recoil + sway) * ampScale;
        }

        private void EnsureLockOnReticleUI()
        {
            if (_lockOnReticleRoot != null) return;

            var uiRoot = GameObject.Find("AFUIRoot");
            if (uiRoot == null)
            {
                uiRoot = AFUiTheme.BuildUIRoot();
            }
            if (uiRoot == null) return;

            var existingLayer = uiRoot.transform.Find("LockOnReticleLayer") as RectTransform;
            RectTransform layerRect;
            if (existingLayer != null)
            {
                layerRect = existingLayer;
            }
            else
            {
                layerRect = AFUiTheme.CreateRect(uiRoot.transform as RectTransform, "LockOnReticleLayer");
                AFUiTheme.Stretch(layerRect);
                layerRect.SetAsFirstSibling();
            }

            var cg = layerRect.GetComponent<CanvasGroup>();
            if (cg == null) cg = layerRect.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            var existingRoot = layerRect.Find("LockOnReticleRoot") as RectTransform;
            if (existingRoot != null)
            {
                Destroy(existingRoot.gameObject);
            }

            _lockOnReticleRoot = AFUiTheme.CreateRect(layerRect, "LockOnReticleRoot");
            _lockOnReticleRoot.anchorMin = new Vector2(0f, 0f);
            _lockOnReticleRoot.anchorMax = new Vector2(0f, 0f);
            _lockOnReticleRoot.pivot = new Vector2(0.5f, 0.5f);
            _lockOnReticleRoot.sizeDelta = new Vector2(40f, 40f);

            Sprite dotSprite = GetOrCreateReticleDotSprite();
            Sprite ringSprite = GetOrCreateReticleRingSprite();

            var haloRect = AFUiTheme.CreateRect(_lockOnReticleRoot, "Halo");
            haloRect.anchorMin = new Vector2(0.5f, 0.5f);
            haloRect.anchorMax = new Vector2(0.5f, 0.5f);
            haloRect.pivot = new Vector2(0.5f, 0.5f);
            haloRect.sizeDelta = new Vector2(26f, 26f);
            _lockOnReticleHalo = haloRect.gameObject.AddComponent<Image>();
            _lockOnReticleHalo.sprite = dotSprite;
            _lockOnReticleHalo.color = new Color(1f, 0.98f, 0.92f, 0.34f);
            _lockOnReticleHalo.raycastTarget = false;

            _lockOnReticleRingRect = AFUiTheme.CreateRect(_lockOnReticleRoot, "Ring");
            _lockOnReticleRingRect.anchorMin = new Vector2(0.5f, 0.5f);
            _lockOnReticleRingRect.anchorMax = new Vector2(0.5f, 0.5f);
            _lockOnReticleRingRect.pivot = new Vector2(0.5f, 0.5f);
            _lockOnReticleRingRect.sizeDelta = new Vector2(30f, 30f);
            _lockOnReticleRing = _lockOnReticleRingRect.gameObject.AddComponent<Image>();
            _lockOnReticleRing.sprite = ringSprite;
            _lockOnReticleRing.color = new Color(1f, 1f, 1f, 0.58f);
            _lockOnReticleRing.raycastTarget = false;

            var coreRect = AFUiTheme.CreateRect(_lockOnReticleRoot, "Core");
            coreRect.anchorMin = new Vector2(0.5f, 0.5f);
            coreRect.anchorMax = new Vector2(0.5f, 0.5f);
            coreRect.pivot = new Vector2(0.5f, 0.5f);
            coreRect.sizeDelta = new Vector2(14f, 14f);
            _lockOnReticleCore = coreRect.gameObject.AddComponent<Image>();
            _lockOnReticleCore.sprite = dotSprite;
            _lockOnReticleCore.color = new Color(1f, 1f, 1f, 0.96f);
            _lockOnReticleCore.raycastTarget = false;
        }

        private static Sprite GetOrCreateReticleDotSprite()
        {
            if (_reticleDotSprite != null) return _reticleDotSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = (size - 1) * 0.5f;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    a = a * a * (0.45f + 0.55f * Mathf.Clamp01(1f - r * 1.4f));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            _reticleDotSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _reticleDotSprite;
        }

        private static Sprite GetOrCreateReticleRingSprite()
        {
            if (_reticleRingSprite != null) return _reticleRingSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = (size - 1) * 0.5f;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float distFromRing = Mathf.Abs(r - 0.78f);
                    float a = Mathf.Clamp01(1f - distFromRing / 0.14f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            _reticleRingSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _reticleRingSprite;
        }

        private void UpdateLockOnReticle(bool visible)
        {
            if (!visible || _lockOnTarget == null)
            {
                if (_lockOnReticleRoot != null) _lockOnReticleRoot.gameObject.SetActive(false);
                return;
            }

            EnsureLockOnReticleUI();
            if (_lockOnReticleRoot == null) return;

            if (_reticleAcquireAnim > 0f)
            {
                _reticleAcquireAnim = Mathf.Max(0f, _reticleAcquireAnim - Time.unscaledDeltaTime * 5.5f);
            }

            bool hasCam = _cam != null || TryGetComponent<Camera>(out _cam);
            if (!hasCam)
            {
                _lockOnReticleRoot.gameObject.SetActive(false);
                return;
            }

            Vector3 anchorWorld = GetLockOnAnchorWorldPosition(_lockOnTarget);
            Vector3 screenPos = _cam.WorldToScreenPoint(anchorWorld);
            if (screenPos.z <= 0.05f && _reticleAcquireAnim < 0.90f)
            {
                _lockOnReticleRoot.gameObject.SetActive(false);
                return;
            }

            _lockOnReticleRoot.gameObject.SetActive(true);
            _lockOnReticleRoot.position = new Vector3(screenPos.x, screenPos.y, 0f);

            _nextReticlePulse += Time.unscaledDeltaTime * 4.2f;
            float idlePulse = 1f + Mathf.Sin(_nextReticlePulse) * 0.06f;
            float acquireScale = Mathf.Lerp(1f, 1.45f, _reticleAcquireAnim);
            if (_lockOnReticleRingRect != null)
            {
                _lockOnReticleRingRect.localScale = Vector3.one * (idlePulse * acquireScale);
            }
            _lockOnReticleRoot.localScale = Vector3.one * (1f + Mathf.Sin(_nextReticlePulse) * 0.03f);
        }

        private void SyncBuildCameraMode(bool buildModeActive)
        {
            if (buildModeActive && !_buildCameraOverrideActive)
            {
                _buildCameraOverrideActive = true;
                _preBuildCameraPitch = _targetPitch;
                _preBuildCameraDistance = _targetDistance;
                _preBuildFirstPerson = _isFirstPerson;
                if (_isFirstPerson)
                {
                    _isFirstPerson = false;
                    RestoreFirstPersonRenderers();
                }
                _targetPitch = Mathf.Clamp(BuildModeOverheadPitch, minPitch, maxPitch);
                _targetDistance = Mathf.Clamp(BuildModeOverheadDistance, minDistance, maxDistance);
            }
            else if (!buildModeActive && _buildCameraOverrideActive)
            {
                _buildCameraOverrideActive = false;
                _targetPitch = Mathf.Clamp(_preBuildCameraPitch, minPitch, maxPitch);
                _targetDistance = Mathf.Clamp(_preBuildCameraDistance, minDistance, maxDistance);
                if (_preBuildFirstPerson)
                {
                    _isFirstPerson = true;
                }
            }
        }

        private bool IsBuildModeActive()
        {
            if (_cachedBuildMode == null)
            {
                _cachedBuildMode = FindFirstObjectByType<HomesteadBuildModeController>();
            }
            return _cachedBuildMode != null && _cachedBuildMode.IsBuildModeActive;
        }

        private static bool IsAnyUiModalOpen()
        {
            return (RpgMenuController.Instance != null && RpgMenuController.Instance.IsOpen)
                   || (FarmHubModalUI.Instance != null && FarmHubModalUI.Instance.IsOpen)
                   || (FishingHubModalUI.Instance != null && FishingHubModalUI.Instance.IsOpen)
                   || (FishingMinigameUI.Instance != null && FishingMinigameUI.Instance.RequiresCursorModal)
                   || (ForgeHubModalUI.Instance != null && ForgeHubModalUI.Instance.IsOpen)
                   || (ForgeMinigameUI.Instance != null && ForgeMinigameUI.Instance.IsOpen)
                   || (CookingHubModalUI.Instance != null && CookingHubModalUI.Instance.IsOpen)
                   || (CookingMinigameUI.Instance != null && CookingMinigameUI.Instance.IsActive)
                   || (SkinSwitcherModalUI.Instance != null && SkinSwitcherModalUI.Instance.IsOpen)
                   || RpgMenuController.IsAnyInputFocused();
        }
    }
}

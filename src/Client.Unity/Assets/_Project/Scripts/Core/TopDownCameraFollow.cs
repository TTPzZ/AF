using System.Collections.Generic;
using AF.Client.Combat;
using AF.Client.Homestead;
using AF.Client.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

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
        private float _zoomPunchAmount;
        private float _zoomPunchTimer;
        private float _zoomPunchDuration;

        private Vector3 _smoothedFocusOffset;
        private bool _fishingFocusActive;
        private Vector3 _fishingFocusPoint;
        private HomesteadBuildModeController _cachedBuildMode;

        private Transform _lockOnTarget;
        private GameObject _lockOnReticle;
        private float _nextReticlePulse;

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
        public bool IsFirstPerson => _isFirstPerson;
        public bool IsFishingFocusActive => _fishingFocusActive;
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

            if (_lockOnReticle != null)
            {
                Destroy(_lockOnReticle);
                _lockOnReticle = null;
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
                Vector3 fpShake = Vector3.zero;
                if (_shakeTimer > 0f)
                {
                    _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);
                    float damper = _shakeDuration > 0f ? (_shakeTimer / _shakeDuration) : 0f;
                    fpShake = Random.insideUnitSphere * (_shakeIntensity * damper * 0.65f);
                }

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
                desiredFocusOffset = Vector3.ClampMagnitude(toPond * 0.45f, 4.5f);
                effectiveDist = Mathf.Min(_currentDistance, 8.5f);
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
            Vector3 shoulderVec = _fishingFocusActive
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
            if (_shakeTimer > 0f)
            {
                _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);
                float damper = _shakeDuration > 0f ? (_shakeTimer / _shakeDuration) : 0f;
                Vector3 shakeOffset = Random.insideUnitSphere * (_shakeIntensity * damper);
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
            if (anyModalOpen || altHeld || Mouse.current == null) return;

            bool canOrbit = Cursor.lockState == CursorLockMode.Locked
                            || (buildModeActive && Mouse.current.middleButton.isPressed);
            if (!canOrbit) return;

            Vector2 delta = Mouse.current.delta.ReadValue();
            if (delta.sqrMagnitude <= 0.0001f) return;

            float sens = ClientRuntimeConfig.LoadCameraSensitivity();
            _isResettingYaw = false;
            if (!IsLockedOn)
            {
                _targetYaw = Mathf.Repeat(_targetYaw + delta.x * mouseOrbitSpeed * sens, 360f);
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
            }
        }

        private void ValidateAndTrackLockOn()
        {
            if (_lockOnTarget == null) return;
            if (!IsTargetValidForLockOn(_lockOnTarget, lockOnBreakRange))
            {
                ClearLockOn();
                return;
            }

            Vector3 toEnemy = _lockOnTarget.position - target.position;
            toEnemy.y = 0f;
            if (toEnemy.sqrMagnitude > 0.04f)
            {
                float desiredYaw = Mathf.Atan2(toEnemy.x, toEnemy.z) * Mathf.Rad2Deg;
                _targetYaw = Mathf.LerpAngle(_targetYaw, desiredYaw, Mathf.Clamp01(Time.deltaTime * 10f));
            }
        }

        private Transform FindBestLockOnTarget()
        {
            if (target == null) return null;

            Transform best = null;
            float bestScore = float.MaxValue;
            Vector3 camFwd = GetCameraForwardXZ();

            var bosses = FindObjectsByType<BossTelegraphAI>(FindObjectsSortMode.None);
            for (int i = 0; i < bosses.Length; i++)
            {
                var boss = bosses[i];
                if (boss == null || !IsTargetValidForLockOn(boss.transform, lockOnMaxRange)) continue;
                float score = ScoreLockOnCandidate(boss.transform, camFwd);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = boss.transform;
                }
            }

            if (best != null) return best;

            var guards = FindObjectsByType<ArenaGuardAI>(FindObjectsSortMode.None);
            for (int i = 0; i < guards.Length; i++)
            {
                var guard = guards[i];
                if (guard == null || !IsTargetValidForLockOn(guard.transform, lockOnMaxRange)) continue;
                float score = ScoreLockOnCandidate(guard.transform, camFwd);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = guard.transform;
                }
            }

            return best;
        }

        private float ScoreLockOnCandidate(Transform candidate, Vector3 camFwd)
        {
            Vector3 delta = candidate.position - target.position;
            delta.y = 0f;
            float dist = delta.magnitude;
            float anglePenalty = dist > 0.01f ? (1f - Vector3.Dot(camFwd, delta / dist)) * 6f : 0f;
            return dist + anglePenalty;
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

        private void UpdateLockOnReticle(bool visible)
        {
            if (!visible || _lockOnTarget == null)
            {
                if (_lockOnReticle != null) _lockOnReticle.SetActive(false);
                return;
            }

            if (_lockOnReticle == null)
            {
                _lockOnReticle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                _lockOnReticle.name = "CameraLockOnReticle";
                if (_lockOnReticle.TryGetComponent<Collider>(out var col))
                {
                    Destroy(col);
                }
                if (_lockOnReticle.TryGetComponent<Renderer>(out var rend))
                {
                    rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    rend.receiveShadows = false;
                    var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                    if (shader != null)
                    {
                        var mat = new Material(shader);
                        mat.color = new Color(1f, 0.88f, 0.35f, 0.95f);
                        rend.sharedMaterial = mat;
                    }
                }
            }

            _lockOnReticle.SetActive(true);
            _nextReticlePulse += Time.unscaledDeltaTime * 5f;
            float pulse = 0.24f + Mathf.Sin(_nextReticlePulse) * 0.04f;
            _lockOnReticle.transform.localScale = Vector3.one * pulse;
            _lockOnReticle.transform.position = _lockOnTarget.position + Vector3.up * 1.45f;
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
                   || (FishingMinigameUI.Instance != null && FishingMinigameUI.Instance.IsOpen)
                   || (ForgeHubModalUI.Instance != null && ForgeHubModalUI.Instance.IsOpen)
                   || (ForgeMinigameUI.Instance != null && ForgeMinigameUI.Instance.IsOpen)
                   || (CookingHubModalUI.Instance != null && CookingHubModalUI.Instance.IsOpen)
                   || (CookingMinigameUI.Instance != null && CookingMinigameUI.Instance.IsActive)
                   || (SkinSwitcherModalUI.Instance != null && SkinSwitcherModalUI.Instance.IsOpen)
                   || RpgMenuController.IsAnyInputFocused();
        }
    }
}

using System.Collections.Generic;
using AF.Client.Core;
using AF.Client.Homestead;
using AF.Client.UI;
using AF.Shared.Enums;
using AF.Shared.Math;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace AF.Client.Combat
{
    public struct CoopPlayerLabel : INetworkSerializable, System.IEquatable<CoopPlayerLabel>
    {
        public string Value;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            Value ??= string.Empty;
            serializer.SerializeValue(ref Value);
        }

        public bool Equals(CoopPlayerLabel other) => string.Equals(Value, other.Value, System.StringComparison.Ordinal);
        public override string ToString() => Value ?? string.Empty;
    }

    [RequireComponent(typeof(CharacterController))]
    public class PlayerCombatController : NetworkBehaviour
    {
        [SerializeField] private float moveSpeed = 5.2f;
        [SerializeField] private float moveAccel = 95f;
        [SerializeField] private float moveDecel = 75f;
        [SerializeField] private float dashStartSpeed = 21f;
        [SerializeField] private float dashEndSpeed = 7.5f;
        [SerializeField] private float attackRange = 2.8f;
        [SerializeField] private float interactRange = 2.8f;
        [SerializeField] private InputActionAsset inputActions;

        public NetworkVariable<float> NetworkHp = new NetworkVariable<float>(
            CombatMath.MaxHp,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        public NetworkVariable<bool> NetworkIsInvulnerable = new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        public NetworkVariable<bool> NetworkIsParrying = new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        public NetworkVariable<CoopPlayerLabel> NetworkDisplayName = new NetworkVariable<CoopPlayerLabel>(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        public NetworkVariable<bool> NetworkHasInitialPose = new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        public NetworkVariable<Vector3> NetworkPosition = new NetworkVariable<Vector3>(
            Vector3.zero,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        public NetworkVariable<float> NetworkYaw = new NetworkVariable<float>(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        public NetworkVariable<float> NetworkMoveSpeed = new NetworkVariable<float>(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        public NetworkVariable<byte> NetworkStateFlags = new NetworkVariable<byte>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        public NetworkVariable<int> NetworkWeaponArchetype = new NetworkVariable<int>(
            (int)WeaponArchetype.LightSword,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        public NetworkVariable<CoopPlayerLabel> NetworkSkinId = new NetworkVariable<CoopPlayerLabel>(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        public NetworkVariable<int> NetworkActionEvent = new NetworkVariable<int>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        public CombatStateModel CombatModel { get; } = new CombatStateModel();

        private CharacterController _cc;
        private PlayerAnimationDriver _animDriver;
        private HomesteadBuildModeController _buildModeController;
        private InputAction _moveAction;
        private InputAction _aimAction;
        private InputAction _attackAction;
        private InputAction _parryAction;
        private InputAction _dodgeAction;
        private InputAction _interactAction;
        private InputAction _swapWeaponAction;
        private InputAction _useFlaskAction;
        private InputAction _sprintAction;
        private Vector2 _moveInput;
        private bool _wantsSprint;
        private bool _wantsWalk;
        private bool _parryPressedLatch;
        private bool _rmbHoldActive;
        private Vector3 _facingDirection = Vector3.forward;

        private readonly List<Renderer> _bodyRenderers = new List<Renderer>();
        private readonly List<Color> _originalBodyColors = new List<Color>();
        private Transform _swordVisualTransform;
        private Renderer _swordVisualRenderer;
        private Vector3 _baseSwordScale = Vector3.one;
        private int _lastTintState = -1;

        private struct PendingMeleeSwing
        {
            public bool Active;
            public float Elapsed;
            public float TrailStartSec;
            public float HitSec;
            public float TrailEndSec;
            public bool TrailStarted;
            public bool HitFired;
            public float Damage;
            public int ComboIndex;
            public WeaponArchetype Archetype;
            public bool IsCharged;
            public bool IsRiposte;
            public float Range;
            public float LungeSpeed;
            public Color SlashColor;
        }

        private PendingMeleeSwing _pendingSwing;
        private AF.Client.Visuals.HaonAvatarController _haonAvatar;
        private AF.Client.Visuals.GreatswordChargeVfxController _chargeVfx;
        private bool _isBuildModeActive;
        private bool _isDrawingBow;
        private float _bowDrawElapsed;
        private float _hitFlinchTimer;
        private float _lastServerAttackTime = -10f;
        private float _lastServerParryTime = -10f;
        private float _lungeTimer;
        private float _lungeSpeed;
        private Vector3 _currentMoveVelocity;
        private Vector3 _dashDirection = Vector3.forward;
        private float _dashElapsed;
        private const float GreatswordTapAttackThresholdSec = 0.16f;

        private bool _wasAttackingLastFrame;
        private bool _wasInvulnerableLastFrame;
        private float _hitFlashTimer;
        private Vector3 _knockbackVelocity;
        private bool _bossCollisionsIgnored;
        private bool _isSprintingActive;
        private bool _chargeStartSfxPlayed;
        private bool _chargeReadySfxPlayed;
        private readonly List<Collider> _ignoredBossColliders = new List<Collider>();
        private readonly List<BossTelegraphAI> _meleeHitBosses = new List<BossTelegraphAI>(4);
        private readonly List<ArenaGuardAI> _meleeHitGuards = new List<ArenaGuardAI>(8);
        private AF.Client.Visuals.PlayerCosmeticController _cosmeticController;
        private bool _remotePoseInitialized;
        private float _lifeActionLockTimer;
        private int _actionSeq;
        private int _lastAppliedActionEvent;
        private Vector3 _lastSentPos;
        private float _lastSentYaw;
        private float _lastSyncTime = -10f;

        public Vector3 AimDirection => _facingDirection;
        public bool IsLocalControlActive => !IsSpawned || IsOwner;
        public bool IsPerformingLifeAction => _lifeActionLockTimer > 0f;
        public bool IsDrawingBow => _isDrawingBow;
        public float BowDrawCharge01 => _isDrawingBow ? Mathf.Clamp01(_bowDrawElapsed / 0.35f) : 0f;
        public float HorizontalMoveSpeed => _currentMoveVelocity.magnitude;
        public bool IsSprintingActive => _isSprintingActive;
        public bool IsWalkingActive => _wantsWalk;

        public void LockForLifeAction(float durationSec)
        {
            if (durationSec <= 0f) return;
            _lifeActionLockTimer = Mathf.Max(_lifeActionLockTimer, durationSec);
            _moveInput = Vector2.zero;
            _wantsSprint = false;
            _wantsWalk = false;
            _currentMoveVelocity = Vector3.zero;
            CombatModel.UpdateSprint(false, false, 0f);
            _animDriver?.SetMovementSpeedImmediate(0f);
        }

        private void Awake()
        {
            if (inputActions != null)
            {
                inputActions = Instantiate(inputActions);
            }
            _cc = GetComponent<CharacterController>();
            if (_cc != null) _cc.minMoveDistance = 0f;
            _animDriver = GetComponent<PlayerAnimationDriver>();
            _buildModeController = FindFirstObjectByType<HomesteadBuildModeController>();
            if (GetComponent<DiegeticCombatRing>() == null)
            {
                gameObject.AddComponent<DiegeticCombatRing>();
            }
            _cosmeticController = GetComponent<AF.Client.Visuals.PlayerCosmeticController>();
            if (_cosmeticController == null)
            {
                _cosmeticController = gameObject.AddComponent<AF.Client.Visuals.PlayerCosmeticController>();
            }
            if (GetComponent<PlayerOverheadNameplate>() == null)
            {
                gameObject.AddComponent<PlayerOverheadNameplate>();
            }
            if (GetComponent<PlayerFootstepController>() == null)
            {
                gameObject.AddComponent<PlayerFootstepController>();
            }
            _chargeVfx = GetComponent<AF.Client.Visuals.GreatswordChargeVfxController>();
            if (_chargeVfx == null)
            {
                _chargeVfx = gameObject.AddComponent<AF.Client.Visuals.GreatswordChargeVfxController>();
            }
            CacheBodyRenderers();
            RefreshStatsFromSession(resetVitals: true);
            BindInputActions();
        }

        private void OnEnable()
        {
            GameSessionState.Instance.ProfileUpdated += OnProfileUpdated;
            GameSessionState.Instance.ActiveWeaponChanged += OnActiveWeaponChanged;
            GameSessionState.Instance.BuildModeChanged += OnBuildModeChanged;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnableInputActions(true);
        }

        private void OnDisable()
        {
            _parryPressedLatch = false;
            _wantsSprint = false;
            _wantsWalk = false;
            if (GameSessionState.Instance != null)
            {
                GameSessionState.Instance.ProfileUpdated -= OnProfileUpdated;
                GameSessionState.Instance.ActiveWeaponChanged -= OnActiveWeaponChanged;
                GameSessionState.Instance.BuildModeChanged -= OnBuildModeChanged;
            }
            SceneManager.sceneLoaded -= OnSceneLoaded;
            EnableInputActions(false);
        }

        public override void OnDestroy()
        {
            UnbindInputCallbacks();
            base.OnDestroy();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == AFSceneNames.HomesteadScene)
            {
                CombatModel.RefillFlasks();
                RefreshStatsFromSession(resetVitals: true);
            }
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (IsOwner)
            {
                _lastSentPos = transform.position;
                _lastSentYaw = transform.eulerAngles.y;
                _lastSyncTime = Time.unscaledTime;
                NetworkPosition.Value = transform.position;
                NetworkYaw.Value = transform.eulerAngles.y;
                NetworkMoveSpeed.Value = 0f;
                NetworkStateFlags.Value = 0;
                NetworkHasInitialPose.Value = true;
                NetworkHp.Value = CombatModel.CurrentHp;
                SyncNetworkDisplayName();
                SyncNetworkSkinAndWeapon();
                var cam = Camera.main != null ? Camera.main.GetComponent<TopDownCameraFollow>() : null;
                if (cam != null)
                {
                    cam.Target = transform;
                }
            }
            else
            {
                if (_cc != null) _cc.enabled = false;
                _remotePoseInitialized = false;
                _lastAppliedActionEvent = NetworkActionEvent.Value;
                if (NetworkHasInitialPose.Value)
                {
                    transform.SetPositionAndRotation(NetworkPosition.Value, Quaternion.Euler(0f, NetworkYaw.Value, 0f));
                    _remotePoseInitialized = true;
                }
                ApplyRemoteWeapon(NetworkWeaponArchetype.Value);
                ApplyRemoteSkin(NetworkSkinId.Value);

                NetworkWeaponArchetype.OnValueChanged += OnRemoteWeaponChanged;
                NetworkSkinId.OnValueChanged += OnRemoteSkinChanged;
                NetworkActionEvent.OnValueChanged += OnRemoteActionEventChanged;
            }
        }

        public override void OnNetworkDespawn()
        {
            NetworkWeaponArchetype.OnValueChanged -= OnRemoteWeaponChanged;
            NetworkSkinId.OnValueChanged -= OnRemoteSkinChanged;
            NetworkActionEvent.OnValueChanged -= OnRemoteActionEventChanged;

            if (IsOwner)
            {
                AF.Client.Network.CoopSessionManager.RecordLastLocalPlayerPosition(transform.position);
            }
            else if (_cc != null)
            {
                _cc.enabled = true;
            }
            base.OnNetworkDespawn();
        }

        public void SetInputActionAsset(InputActionAsset asset)
        {
            inputActions = asset;
            BindInputActions();
            if (enabled) EnableInputActions(true);
        }

        private void CacheBodyRenderers()
        {
            _bodyRenderers.Clear();
            _originalBodyColors.Clear();
            _swordVisualTransform = null;
            _swordVisualRenderer = null;

            var renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                string n = r.gameObject.name;
                if (n == "Sword")
                {
                    _swordVisualTransform = r.transform;
                    _swordVisualRenderer = r;
                    _baseSwordScale = r.transform.localScale;
                    continue;
                }
                if (n == "Shield" || n == "WeaponSocket" || n == "CosmeticHat")
                {
                    continue;
                }
                _bodyRenderers.Add(r);
                Color baseCol = r.sharedMaterial != null
                    ? (r.sharedMaterial.HasProperty("_BaseColor") ? r.sharedMaterial.GetColor("_BaseColor") : r.sharedMaterial.color)
                    : new Color(0.25f, 0.65f, 0.95f);
                _originalBodyColors.Add(baseCol);
            }
        }

        private void BindInputActions()
        {
            UnbindInputCallbacks();
            if (inputActions == null) return;
            var map = inputActions.FindActionMap("Gameplay", false);
            if (map == null) return;

            _moveAction = map.FindAction("Move", false);
            _aimAction = map.FindAction("Aim", false);
            _attackAction = map.FindAction("Attack", false);
            _parryAction = map.FindAction("Parry", false);
            if (_parryAction != null)
            {
                _parryAction.performed += OnParryActionPerformed;
            }
            _dodgeAction = map.FindAction("Dodge", false);
            _interactAction = map.FindAction("Interact", false);
            _swapWeaponAction = map.FindAction("SwapWeapon", false);
            _useFlaskAction = map.FindAction("UseFlask", false);
            _sprintAction = map.FindAction("Sprint", false);
        }

        private void UnbindInputCallbacks()
        {
            if (_parryAction != null)
            {
                _parryAction.performed -= OnParryActionPerformed;
            }
        }

        private void OnParryActionPerformed(InputAction.CallbackContext _)
        {
            if (enabled && gameObject.activeInHierarchy)
            {
                _parryPressedLatch = true;
            }
        }

        private void EnableInputActions(bool enable)
        {
            if (inputActions == null) return;
            var map = inputActions.FindActionMap("Gameplay", false);
            if (map == null) return;

            if (enable)
            {
                map.Enable();
            }
            else
            {
                map.Disable();
            }
        }

        private void OnProfileUpdated()
        {
            if (IsSpawned && !IsOwner) return;
            RefreshStatsFromSession(resetVitals: false);
            SyncNetworkDisplayName();
            SyncNetworkSkinAndWeapon();
        }

        private void SyncNetworkDisplayName()
        {
            if (!IsSpawned || !IsOwner) return;
            string displayName = GameSessionState.Instance?.Profile?.DisplayName;
            if (string.IsNullOrWhiteSpace(displayName))
            {
                displayName = "Hero";
            }
            displayName = displayName.Trim();
            while (System.Text.Encoding.UTF8.GetByteCount(displayName) > 60 && displayName.Length > 1)
            {
                displayName = displayName.Substring(0, displayName.Length - 1);
            }
            NetworkDisplayName.Value = new CoopPlayerLabel { Value = displayName };
        }

        private void SyncNetworkSkinAndWeapon()
        {
            if (!IsSpawned || !IsOwner) return;
            NetworkWeaponArchetype.Value = (int)CombatModel.ActiveArchetype;
            string skinId = GameSessionState.Instance?.Profile?.EquippedSkinId;
            if (string.IsNullOrWhiteSpace(skinId))
            {
                skinId = "skin_classic_farmer";
            }
            NetworkSkinId.Value = new CoopPlayerLabel { Value = skinId.Trim() };
        }

        private void PublishNetworkAction(int actionKind, int comboIndex, bool isCharged = false, bool isBow = false)
        {
            if (!IsSpawned || !IsOwner) return;
            _actionSeq = (_actionSeq + 1) & 0x7FFF;
            if (_actionSeq == 0) _actionSeq = 1;
            byte flags = (byte)(NetworkStateFlags.Value & ~(8 | 16));
            if (isCharged) flags |= 8;
            if (isBow) flags |= 16;
            NetworkStateFlags.Value = flags;
            NetworkActionEvent.Value = (_actionSeq << 8) | ((actionKind & 0xF) << 4) | (comboIndex & 0xF);
        }

        private void OnRemoteWeaponChanged(int prev, int next) => ApplyRemoteWeapon(next);

        private void ApplyRemoteWeapon(int archetypeVal)
        {
            if (!IsSpawned || IsOwner) return;
            var archetype = System.Enum.IsDefined(typeof(WeaponArchetype), archetypeVal)
                ? (WeaponArchetype)archetypeVal
                : WeaponArchetype.LightSword;
            CombatModel.SetWeaponArchetype(archetype);
            UpdateWeaponVisual(archetype, (NetworkStateFlags.Value & 16) != 0);
        }

        private void OnRemoteSkinChanged(CoopPlayerLabel prev, CoopPlayerLabel next) => ApplyRemoteSkin(next);

        private void ApplyRemoteSkin(CoopPlayerLabel label)
        {
            if (!IsSpawned || IsOwner) return;
            string skinId = label.ToString();
            if (string.IsNullOrWhiteSpace(skinId)) skinId = "skin_classic_farmer";
            if (_cosmeticController == null)
            {
                _cosmeticController = GetComponent<AF.Client.Visuals.PlayerCosmeticController>();
            }
            _cosmeticController?.ApplySkinById(skinId);
        }

        private void OnRemoteActionEventChanged(int prev, int next)
        {
            if (!IsSpawned || IsOwner || next == 0 || next == _lastAppliedActionEvent) return;
            _lastAppliedActionEvent = next;

            int actionKind = (next >> 4) & 0xF;
            int comboIndex = next & 0xF;
            var archetype = System.Enum.IsDefined(typeof(WeaponArchetype), NetworkWeaponArchetype.Value)
                ? (WeaponArchetype)NetworkWeaponArchetype.Value
                : WeaponArchetype.LightSword;
            bool isCharged = (NetworkStateFlags.Value & 8) != 0;
            bool isBow = (NetworkStateFlags.Value & 16) != 0;

            switch (actionKind)
            {
                case 1:
                    UpdateWeaponVisual(archetype, isBow);
                    _animDriver?.TriggerAttack(comboIndex, archetype, isCharged, isBow);
                    break;
                case 2:
                    _animDriver?.TriggerDodge(comboIndex);
                    break;
                case 3:
                    _animDriver?.SetParrying(true);
                    break;
            }
        }

        private void OnActiveWeaponChanged()
        {
            if (IsSpawned && !IsOwner) return;
            RefreshStatsFromSession(resetVitals: false);
        }

        private void OnBuildModeChanged(bool active)
        {
            _isBuildModeActive = active;
        }

        public void RefreshStatsFromSession(bool resetVitals)
        {
            var stats = GameSessionState.Instance.GetEffectiveCombatStats();
            var fishBonuses = GameSessionState.Instance.GetEffectiveFishingCombatBonuses();
            var gearAgg = GameSessionState.Instance.GetEffectiveGearAggregates();
            var elixirCombat = GameSessionState.Instance.GetEffectiveElixirCombatBonuses();
            var flask = GameSessionState.Instance.GetFlaskProfile();

            CombatModel.ConfigureStats(
                stats.MaxHp,
                stats.MaxStamina,
                stats.AttackBonus,
                stats.DefenseBonus,
                stats.AttackDamageMultiplier,
                stats.StaminaRegenMultiplier + elixirCombat.StaminaRegenBonus,
                resetVitals,
                fishBonuses.ParryWindowBonusSeconds,
                fishBonuses.ChargedDamageMultiplier,
                gearAgg.CritChanceBonus + elixirCombat.CritChanceBonus,
                1.5f + gearAgg.CritDamageBonus + elixirCombat.CritDamageBonus,
                gearAgg.LifestealPercent + elixirCombat.LifestealBonus,
                gearAgg.StaminaOnHit,
                gearAgg.DamageReductionPercent + elixirCombat.DamageReductionBonus,
                gearAgg.RiposteDamageBonus + elixirCombat.RiposteDamageBonus,
                elixirCombat.ParryStaminaRestore);
            CombatModel.ConfigureFlask(flask.MaxCharges, flask.HealAmount, flask.StaminaRestore, refillIfIncreased: true);

            var archetype = GameSessionState.Instance.GetActiveWeaponArchetype();
            CombatModel.SetWeaponArchetype(archetype);
            UpdateWeaponVisual(archetype);

            if (IsSpawned && IsOwner)
            {
                NetworkHp.Value = CombatModel.CurrentHp;
                SyncNetworkSkinAndWeapon();
            }
        }

        private bool IsActiveWeaponBow(WeaponArchetype archetype)
        {
            if (archetype != WeaponArchetype.RangedBowStaff) return false;
            var activeWeapon = GameSessionState.HasInstance ? GameSessionState.Instance.GetActiveWeapon() : null;
            return activeWeapon != null
                && !string.IsNullOrEmpty(activeWeapon.ItemId)
                && activeWeapon.ItemId.IndexOf("bow", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void UpdateWeaponVisual(WeaponArchetype archetype, bool? bowOverride = null)
        {
            bool isBow = bowOverride ?? IsActiveWeaponBow(archetype);
            if (TryGetComponent<AF.Client.Visuals.HaonAvatarController>(out var haonAvatar))
            {
                haonAvatar.SetWeaponArchetype(archetype, isBow);
            }

            if (_swordVisualTransform == null) return;

            switch (archetype)
            {
                case WeaponArchetype.HeavyGreatsword:
                    _swordVisualTransform.localScale = new Vector3(_baseSwordScale.x * 1.65f, _baseSwordScale.y * 1.45f, _baseSwordScale.z * 1.55f);
                    SetSwordColor(new Color(0.95f, 0.72f, 0.24f));
                    break;
                case WeaponArchetype.RangedBowStaff:
                    _swordVisualTransform.localScale = new Vector3(_baseSwordScale.x * 0.9f, _baseSwordScale.y * 1.35f, _baseSwordScale.z * 0.9f);
                    SetSwordColor(new Color(0.28f, 0.92f, 0.95f));
                    break;
                default:
                    _swordVisualTransform.localScale = _baseSwordScale;
                    SetSwordColor(new Color(0.82f, 0.86f, 0.92f));
                    break;
            }
        }

        private void SetSwordColor(Color col)
        {
            if (_swordVisualRenderer == null) return;
            var mat = _swordVisualRenderer.material;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            mat.color = col;
        }

        private void Update()
        {
            if (!IsLocalControlActive)
            {
                ApplyRemoteTransformAndAnimation();
                return;
            }

            if (CombatFeedbackManager.IsHitstopActive)
            {
                BufferInputsDuringHitstop();
                return;
            }

            if (_lungeTimer > 0f)
            {
                _lungeTimer = Mathf.Max(0f, _lungeTimer - Time.deltaTime);
            }
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer = Mathf.Max(0f, _hitFlashTimer - Time.deltaTime);
            }
            if (_hitFlinchTimer > 0f)
            {
                _hitFlinchTimer = Mathf.Max(0f, _hitFlinchTimer - Time.deltaTime);
            }
            if (_lifeActionLockTimer > 0f)
            {
                _lifeActionLockTimer = Mathf.Max(0f, _lifeActionLockTimer - Time.deltaTime);
            }

            CombatModel.Tick(Time.deltaTime);
            HandlePostTickEvents();

            HandleInputs();
            TryExecuteBufferedAction();
            UpdatePendingMeleeSwing(Time.deltaTime);
            MoveCharacter();

            if (_animDriver != null)
            {
                bool hasMoveInput = _moveInput.sqrMagnitude > 0.01f;
                bool isDodgeNoMoveInput = CombatModel.IsInvulnerable && !hasMoveInput;
                bool justEndedDodgeNoMove = _wasInvulnerableLastFrame && !CombatModel.IsInvulnerable && !hasMoveInput;
                float horizSpeed;
                if (_lifeActionLockTimer > 0f || (CombatModel.IsAttacking && !CombatModel.IsInvulnerable) || isDodgeNoMoveInput || justEndedDodgeNoMove)
                {
                    horizSpeed = 0f;
                }
                else if (CombatModel.IsInvulnerable)
                {
                    horizSpeed = moveSpeed;
                }
                else
                {
                    horizSpeed = _currentMoveVelocity.magnitude;
                }
                bool isBow = IsActiveWeaponBow(CombatModel.ActiveArchetype);
                bool isLockedOn = TopDownCameraFollow.Instance != null && TopDownCameraFollow.Instance.IsLockedOn;
                float moveX = 0f;
                float moveY = 0f;
                if (_currentMoveVelocity.sqrMagnitude > 0.001f && moveSpeed > 0.01f)
                {
                    Vector3 localVel = transform.InverseTransformDirection(_currentMoveVelocity) / moveSpeed;
                    moveX = Mathf.Clamp(localVel.x, -1f, 1f);
                    moveY = Mathf.Clamp(localVel.z, -1f, 1f);
                }

                _animDriver.SetActiveWeaponKind(CombatModel.ActiveArchetype, isBow);
                _animDriver.SetAttacking(CombatModel.IsAttacking);
                if (isDodgeNoMoveInput || justEndedDodgeNoMove)
                {
                    _animDriver.SetMovementSpeedImmediate(0f);
                }
                else if (_wasAttackingLastFrame && !CombatModel.IsAttacking && horizSpeed > 0.15f)
                {
                    _animDriver.SetMovementSpeedImmediate(horizSpeed);
                }
                else
                {
                    _animDriver.SetMovementSpeed(horizSpeed);
                }
                _animDriver.SetStrafeState((isLockedOn && !_isSprintingActive) || _isDrawingBow, moveX, moveY);
                _animDriver.SetDrawingBow(_isDrawingBow);
                _animDriver.SetParrying(CombatModel.IsParrying);
                _animDriver.SetBlocking(CombatModel.IsBlocking);
                _animDriver.SetStunned(CombatModel.IsStunned);
                _animDriver.SetKnockdownState(CombatModel.IsKnockedDown, CombatModel.IsGettingUp);
                bool showChargeStance = CombatModel.IsCharging
                                        && !CombatModel.IsAttacking
                                        && CombatModel.ChargeElapsed >= GreatswordTapAttackThresholdSec;
                float chargeProgress01 = showChargeStance
                    ? Mathf.Clamp01((CombatModel.ChargeElapsed - GreatswordTapAttackThresholdSec)
                                    / Mathf.Max(0.05f, CombatMath.GreatswordChargeThresholdSec - GreatswordTapAttackThresholdSec))
                    : 0f;
                _animDriver.SetCharging(showChargeStance, chargeProgress01, CombatModel.IsChargeReady);
                _animDriver.SetDrinkingFlask(CombatModel.IsDrinkingFlask);
                _animDriver.SetDead(CombatModel.IsDead);
            }

            bool trackingChargeSfx = CombatModel.IsCharging
                                     && !CombatModel.IsAttacking
                                     && CombatModel.ChargeElapsed >= GreatswordTapAttackThresholdSec;
            float vfxChargeProgress = trackingChargeSfx
                ? Mathf.Clamp01((CombatModel.ChargeElapsed - GreatswordTapAttackThresholdSec)
                                / Mathf.Max(0.05f, CombatMath.GreatswordChargeThresholdSec - GreatswordTapAttackThresholdSec))
                : 0f;
            _chargeVfx?.UpdateChargeVisuals(trackingChargeSfx, vfxChargeProgress, CombatModel.IsChargeReady);
            if (trackingChargeSfx)
            {
                if (!_chargeStartSfxPlayed)
                {
                    _chargeStartSfxPlayed = true;
                    AudioSettingsManager.PlayChargeStart();
                }
                if (CombatModel.IsChargeReady && !_chargeReadySfxPlayed)
                {
                    _chargeReadySfxPlayed = true;
                    AudioSettingsManager.PlayChargeReady();
                    _chargeVfx?.TriggerChargeReadyFlash();
                }
            }
            else
            {
                _chargeStartSfxPlayed = false;
                _chargeReadySfxPlayed = false;
            }

            _wasAttackingLastFrame = CombatModel.IsAttacking;
            _wasInvulnerableLastFrame = CombatModel.IsInvulnerable;

            if (CombatModel.IsCharging && _swordVisualRenderer != null)
            {
                Color c = CombatModel.IsChargeReady ? new Color(1f, 0.92f, 0.35f) : new Color(0.95f, 0.65f, 0.18f);
                SetSwordColor(c);
            }

            if (IsSpawned && IsOwner)
            {
                NetworkHp.Value = CombatModel.CurrentHp;
                NetworkIsInvulnerable.Value = CombatModel.IsInvulnerable;
                NetworkIsParrying.Value = CombatModel.IsParrying;

                float curYaw = transform.eulerAngles.y;
                if (Vector3.SqrMagnitude(transform.position - _lastSentPos) > 0.0004f
                    || Mathf.Abs(Mathf.DeltaAngle(curYaw, _lastSentYaw)) > 0.5f
                    || Time.unscaledTime - _lastSyncTime >= 0.1f)
                {
                    NetworkPosition.Value = transform.position;
                    NetworkYaw.Value = curYaw;
                    _lastSentPos = transform.position;
                    _lastSentYaw = curYaw;
                    _lastSyncTime = Time.unscaledTime;
                }

                float netHorizSpeed = CombatModel.IsInvulnerable
                    ? dashStartSpeed
                    : (CombatModel.IsAttacking ? 0f : _currentMoveVelocity.magnitude);
                NetworkMoveSpeed.Value = netHorizSpeed;

                byte newFlags = (byte)(
                    (CombatModel.IsCharging ? 1 : 0)
                    | (CombatModel.IsDrinkingFlask ? 2 : 0)
                    | (CombatModel.IsDead ? 4 : 0)
                    | (NetworkStateFlags.Value & (8 | 16)));
                if (NetworkStateFlags.Value != newFlags)
                {
                    NetworkStateFlags.Value = newFlags;
                }
            }

            UpdateVisualTint(CombatModel.IsInvulnerable, CombatModel.IsParrying, CombatModel.IsDrinkingFlask, _hitFlashTimer > 0f);
        }

        private void HandlePostTickEvents()
        {
            if (CombatModel.FlaskCompletedThisTick)
            {
                AudioSettingsManager.PlayFlaskDrink();
                CombatFeedbackManager.SpawnImpactBurst(transform.position + Vector3.up * 0.9f, new Color(0.32f, 0.95f, 0.48f), 1.5f, 0.3f);
                CombatFeedbackManager.SpawnFloatingText(
                    transform.position,
                    LocalizationManager.Format("combat.heal", $"{CombatModel.FlaskHealAmount:0}"),
                    AFUiTheme.TextSuccess,
                    22f);
                GameSessionState.Instance.SetStatus(
                    LocalizationManager.Format("status.FLASK_USED", $"{CombatModel.FlaskHealAmount:0}", CombatModel.FlaskCharges));
            }
            else if (CombatModel.FlaskInterruptedThisTick)
            {
                GameSessionState.Instance.SetStatus(LocalizationManager.Get("status.FLASK_INTERRUPTED"));
            }
        }

        private void TryExecuteBufferedAction()
        {
            var buffered = CombatModel.BufferedAction;
            if (buffered == BufferedCombatAction.None) return;

            bool executed = false;
            switch (buffered)
            {
                case BufferedCombatAction.Dodge:
                    executed = ExecuteDodgeInternal();
                    break;
                case BufferedCombatAction.Parry:
                    executed = ExecuteParryInternal();
                    break;
                case BufferedCombatAction.Flask:
                    executed = ExecuteFlaskInternal();
                    break;
                case BufferedCombatAction.Attack:
                    if (!CombatModel.IsAttackLocked && CombatModel.AttackCooldownTimer <= 0f && !CombatModel.IsInParryRecovery && !CombatModel.IsInvulnerable)
                    {
                        executed = ExecuteAttackInternal(isCharged: false);
                    }
                    break;
            }

            if (executed)
            {
                CombatModel.ConsumeBufferedAction();
            }
        }

        private void BufferInputsDuringHitstop()
        {
            if (IsModalBlockingInput() || _lifeActionLockTimer > 0f) return;

            bool freeCursorHeld = TopDownCameraFollow.Instance != null && TopDownCameraFollow.Instance.IsFreeCursorHeld;
            bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (_dodgeAction != null && _dodgeAction.WasPressedThisFrame())
            {
                CombatModel.BufferAction(BufferedCombatAction.Dodge);
                return;
            }

            if (freeCursorHeld || pointerOverUi) return;

            bool rmbPressed = _parryPressedLatch
                || (_parryAction != null && _parryAction.WasPressedThisFrame())
                || (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame);
            _parryPressedLatch = false;

            if (rmbPressed)
            {
                CombatModel.BufferAction(BufferedCombatAction.Parry);
            }
            else if (!IsBuildModeBlockingAttack() && _attackAction != null && _attackAction.WasPressedThisFrame())
            {
                CombatModel.BufferAction(BufferedCombatAction.Attack);
            }
        }

        private bool IsModalBlockingInput()
        {
            if (RpgMenuController.Instance != null && RpgMenuController.Instance.IsOpen) return true;
            if (FarmHubModalUI.Instance != null && FarmHubModalUI.Instance.IsOpen) return true;
            if (FishingHubModalUI.Instance != null && FishingHubModalUI.Instance.IsOpen) return true;
            if (FishingMinigameUI.Instance != null && (FishingMinigameUI.Instance.IsOpen || FishingMinigameUI.Instance.LastClosedFrame == Time.frameCount)) return true;
            if (ForgeHubModalUI.Instance != null && ForgeHubModalUI.Instance.IsOpen) return true;
            if (ForgeMinigameUI.Instance != null && ForgeMinigameUI.Instance.IsOpen) return true;
            if (CookingHubModalUI.Instance != null && CookingHubModalUI.Instance.IsOpen) return true;
            if (CookingMinigameUI.Instance != null && CookingMinigameUI.Instance.IsActive) return true;
            if (SkinSwitcherModalUI.Instance != null && SkinSwitcherModalUI.Instance.IsOpen) return true;
            if (RpgMenuController.IsAnyInputFocused()) return true;
            return false;
        }

        private bool IsBuildModeBlockingAttack()
        {
            if (_isBuildModeActive) return true;
            if (_buildModeController == null)
            {
                _buildModeController = FindFirstObjectByType<HomesteadBuildModeController>();
            }
            return _buildModeController != null && _buildModeController.IsBuildModeActive;
        }

        private void HandleInputs()
        {
            if (IsModalBlockingInput() || _lifeActionLockTimer > 0f)
            {
                _moveInput = Vector2.zero;
                _wantsSprint = false;
                _isSprintingActive = false;
                _wantsWalk = false;
                _parryPressedLatch = false;
                _rmbHoldActive = false;
                _isDrawingBow = false;
                _bowDrawElapsed = 0f;
                CombatModel.ReleaseGuard();
                CombatModel.CancelCharge();
                CombatModel.UpdateSprint(false, false, 0f);
                return;
            }

            if (_moveAction != null)
            {
                _moveInput = _moveAction.ReadValue<Vector2>();
            }
            else if (Keyboard.current != null)
            {
                float x = (Keyboard.current.dKey.isPressed ? 1f : 0f) - (Keyboard.current.aKey.isPressed ? 1f : 0f);
                float y = (Keyboard.current.wKey.isPressed ? 1f : 0f) - (Keyboard.current.sKey.isPressed ? 1f : 0f);
                _moveInput = new Vector2(x, y).normalized;
            }

            bool sprintActionPressed = _sprintAction != null && _sprintAction.IsPressed();
            bool shiftKeyPressed = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
            _wantsSprint = sprintActionPressed || shiftKeyPressed;
            _wantsWalk = Keyboard.current != null && (Keyboard.current.leftAltKey.isPressed || Keyboard.current.rightAltKey.isPressed);

            UpdateAimDirection();

            bool swapPressed = _swapWeaponAction != null && _swapWeaponAction.WasPressedThisFrame();
            if (swapPressed)
            {
                _isDrawingBow = false;
                _bowDrawElapsed = 0f;
                TriggerSwapWeapon();
            }

            if (Keyboard.current != null && GameSessionState.Instance != null)
            {
                if (Keyboard.current.digit1Key.wasPressedThisFrame
                    && GameSessionState.Instance.ActiveWeaponSlot != EquippedSlotKind.PrimaryWeapon)
                {
                    _isDrawingBow = false;
                    _bowDrawElapsed = 0f;
                    TriggerSwapWeapon();
                }
                else if (Keyboard.current.digit2Key.wasPressedThisFrame
                         && GameSessionState.Instance.ActiveWeaponSlot != EquippedSlotKind.SecondaryWeapon)
                {
                    _isDrawingBow = false;
                    _bowDrawElapsed = 0f;
                    TriggerSwapWeapon();
                }
            }

            bool freeCursorHeld = TopDownCameraFollow.Instance != null && TopDownCameraFollow.Instance.IsFreeCursorHeld;
            bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (_useFlaskAction != null && _useFlaskAction.WasPressedThisFrame())
            {
                TriggerFlask();
            }

            if (_dodgeAction != null && _dodgeAction.WasPressedThisFrame())
            {
                _isDrawingBow = false;
                _bowDrawElapsed = 0f;
                TriggerDodge();
            }

            bool rmbPressedThisFrame = _parryPressedLatch
                || (_parryAction != null && _parryAction.WasPressedThisFrame())
                || (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame);
            _parryPressedLatch = false;

            bool rmbHeldNow = (_parryAction != null && _parryAction.IsPressed())
                || (Mouse.current != null && Mouse.current.rightButton.isPressed);

            if (freeCursorHeld || CombatModel.IsDead || CombatModel.IsIncapacitated || CombatModel.IsGettingUp || CombatModel.IsInvulnerable)
            {
                _isDrawingBow = false;
                _bowDrawElapsed = 0f;
                if (_rmbHoldActive || CombatModel.IsBlocking)
                {
                    _rmbHoldActive = false;
                    CombatModel.ReleaseGuard();
                }
            }
            else
            {
                if (!pointerOverUi && rmbPressedThisFrame)
                {
                    _isDrawingBow = false;
                    _bowDrawElapsed = 0f;
                    CombatModel.CancelCharge();
                    OrientFacingForDefense();
                    if (CombatModel.TryBeginGuardOrParry())
                    {
                        _rmbHoldActive = true;
                        PublishNetworkAction(3, 0);
                    }
                    else
                    {
                        CombatModel.BufferAction(BufferedCombatAction.Parry);
                    }
                }

                if (_rmbHoldActive)
                {
                    if (!rmbHeldNow)
                    {
                        _rmbHoldActive = false;
                        CombatModel.ReleaseGuard();
                    }
                    else if (!CombatModel.IsParrying && !CombatModel.IsBlocking)
                    {
                        _rmbHoldActive = false;
                    }
                }
            }

            if (!freeCursorHeld && !IsBuildModeBlockingAttack() && !pointerOverUi && _attackAction != null)
            {
                var profile = CombatMath.GetWeaponProfile(CombatModel.ActiveArchetype);
                bool isBow = IsActiveWeaponBow(profile.Archetype);
                if (profile.SupportsCharge)
                {
                    if (_attackAction.WasPressedThisFrame())
                    {
                        if (!CombatModel.TryBeginCharge())
                        {
                            CombatModel.BufferAction(BufferedCombatAction.Attack);
                        }
                    }
                    else if (!CombatModel.IsCharging && _attackAction.IsPressed())
                    {
                        CombatModel.TryBeginCharge();
                    }

                    if (CombatModel.IsCharging && (_attackAction.WasReleasedThisFrame() || !_attackAction.IsPressed()))
                    {
                        float heldSec = CombatModel.ChargeElapsed;
                        bool charged = CombatModel.IsChargeReady;
                        CombatModel.CancelCharge();
                        if (charged)
                        {
                            TriggerAttack(isCharged: true);
                        }
                        else if (heldSec < GreatswordTapAttackThresholdSec)
                        {
                            TriggerAttack(isCharged: false);
                        }
                    }
                }
                else if (isBow)
                {
                    bool canUseBow = !CombatModel.IsDead
                                     && !CombatModel.IsIncapacitated
                                     && !CombatModel.IsGettingUp
                                     && !CombatModel.IsInvulnerable
                                     && !CombatModel.IsParrying
                                     && !CombatModel.IsBlocking
                                     && !CombatModel.IsDrinkingFlask;

                    if (_attackAction.WasPressedThisFrame() && canUseBow)
                    {
                        if (!CombatModel.IsAttackLocked && CombatModel.AttackCooldownTimer <= 0f)
                        {
                            _isDrawingBow = true;
                            _bowDrawElapsed = 0f;
                            AudioSettingsManager.PlayBowDraw();
                        }
                        else
                        {
                            CombatModel.BufferAction(BufferedCombatAction.Attack);
                        }
                    }
                    else if (!_isDrawingBow
                             && canUseBow
                             && _attackAction.IsPressed()
                             && !CombatModel.IsAttackLocked
                             && CombatModel.AttackCooldownTimer <= 0f)
                    {
                        _isDrawingBow = true;
                        _bowDrawElapsed = 0f;
                        AudioSettingsManager.PlayBowDraw();
                    }

                    if (_isDrawingBow)
                    {
                        if (!canUseBow)
                        {
                            _isDrawingBow = false;
                            _bowDrawElapsed = 0f;
                        }
                        else if (_attackAction.WasReleasedThisFrame() || !_attackAction.IsPressed())
                        {
                            bool fullDraw = _bowDrawElapsed >= 0.35f;
                            _isDrawingBow = false;
                            _bowDrawElapsed = 0f;
                            TriggerAttack(isCharged: fullDraw);
                        }
                        else
                        {
                            _bowDrawElapsed += Time.deltaTime;
                        }
                    }
                }
                else if (_attackAction.WasPressedThisFrame())
                {
                    TriggerAttack();
                }
                else if (profile.Archetype == WeaponArchetype.RangedBowStaff
                         && _attackAction.IsPressed()
                         && !CombatModel.IsAttackLocked
                         && CombatModel.AttackCooldownTimer <= 0f
                         && !CombatModel.IsInParryRecovery
                         && !CombatModel.IsInvulnerable)
                {
                    TriggerAttack();
                }
            }
            else if (_isDrawingBow)
            {
                _isDrawingBow = false;
                _bowDrawElapsed = 0f;
            }

            if (_interactAction != null && _interactAction.WasPressedThisFrame())
            {
                TriggerInteract();
            }

            if (Keyboard.current != null && Keyboard.current.uKey.wasPressedThisFrame && !IsBuildModeBlockingAttack())
            {
                TriggerNearestPlotSoilUpgrade();
            }
        }

        private Vector3 GetCameraRelativeMoveDir()
        {
            if (_moveInput.sqrMagnitude <= 0.0001f) return Vector3.zero;
            var camFollow = TopDownCameraFollow.Instance;
            Vector3 camFwd = camFollow != null ? camFollow.GetCameraForwardXZ() : Vector3.forward;
            Vector3 camRight = camFollow != null ? camFollow.GetCameraRightXZ() : Vector3.right;
            Vector3 dir = camFwd * _moveInput.y + camRight * _moveInput.x;
            return dir.sqrMagnitude > 1f ? dir.normalized : dir;
        }

        private void UpdateAimDirection()
        {
            if (CombatModel.IsDead || CombatModel.IsIncapacitated || CombatModel.IsGettingUp || _lifeActionLockTimer > 0f)
            {
                return;
            }

            var camFollow = TopDownCameraFollow.Instance;
            Vector3 moveDir = GetCameraRelativeMoveDir();
            bool combatActionLockFacing = CombatModel.IsAttacking || CombatModel.IsParrying || CombatModel.IsCharging || _isDrawingBow;

            if (camFollow != null && camFollow.IsLockedOn)
            {
                if (_isSprintingActive && !combatActionLockFacing && !CombatModel.IsBlocking && moveDir.sqrMagnitude > 0.01f)
                {
                    _facingDirection = moveDir.normalized;
                    if (!CombatModel.IsInvulnerable)
                    {
                        transform.forward = Vector3.RotateTowards(transform.forward, _facingDirection, 14f * Time.deltaTime, 0f);
                    }
                    return;
                }

                Vector3 toLock = camFollow.LockOnTarget.position - transform.position;
                toLock.y = 0f;
                if (toLock.sqrMagnitude > 0.01f)
                {
                    _facingDirection = toLock.normalized;
                }
                if (!CombatModel.IsInvulnerable)
                {
                    transform.forward = combatActionLockFacing
                        ? _facingDirection
                        : Vector3.RotateTowards(transform.forward, _facingDirection, 16f * Time.deltaTime, 0f);
                }
                return;
            }

            bool aimUpdated = false;
            if (camFollow == null && _aimAction != null && Camera.main != null)
            {
                Vector2 aimVal = _aimAction.ReadValue<Vector2>();
                if (aimVal.sqrMagnitude > 1.1f)
                {
                    Ray ray = Camera.main.ScreenPointToRay(aimVal);
                    Plane ground = new Plane(Vector3.up, transform.position);
                    if (ground.Raycast(ray, out float dist))
                    {
                        Vector3 hit = ray.GetPoint(dist);
                        Vector3 dir = hit - transform.position;
                        dir.y = 0f;
                        if (dir.sqrMagnitude > 0.01f)
                        {
                            _facingDirection = dir.normalized;
                            aimUpdated = true;
                        }
                    }
                }
                else if (aimVal.sqrMagnitude > 0.05f)
                {
                    _facingDirection = new Vector3(aimVal.x, 0f, aimVal.y).normalized;
                    aimUpdated = true;
                }
            }

            if (camFollow != null
                && ((CombatModel.ActiveArchetype == WeaponArchetype.RangedBowStaff
                     && (CombatModel.IsCharging || CombatModel.IsAttacking || _isDrawingBow))
                    || (camFollow.IsFirstPerson && !CombatModel.IsInvulnerable)))
            {
                _facingDirection = camFollow.GetCameraForwardXZ();
                transform.forward = _facingDirection;
                return;
            }

            if (moveDir.sqrMagnitude > 0.01f && !combatActionLockFacing && !CombatModel.IsInvulnerable)
            {
                Vector3 moveFwd = moveDir.normalized;
                if (!aimUpdated)
                {
                    _facingDirection = moveFwd;
                }
                transform.forward = Vector3.RotateTowards(transform.forward, moveFwd, 14f * Time.deltaTime, 0f);
            }
            else if (aimUpdated || combatActionLockFacing)
            {
                if (camFollow != null && CombatModel.IsCharging && moveDir.sqrMagnitude > 0.01f)
                {
                    _facingDirection = moveDir.normalized;
                }
                transform.forward = _facingDirection;
            }
        }

        private void MoveCharacter()
        {
            if (CombatModel.IsInvulnerable)
            {
                _isSprintingActive = false;
                CombatModel.UpdateSprint(false, false, Time.deltaTime);
                SetBossCollisionIgnored(true);
                _dashElapsed += Time.deltaTime;
                float dashT = Mathf.Clamp01(_dashElapsed / CombatMath.DodgeIFrameDurationSec);
                float easeOut = 1f - Mathf.Pow(1f - dashT, 2.2f);
                float dashSpd = Mathf.Lerp(dashStartSpeed, dashEndSpeed, easeOut);

                _currentMoveVelocity = _dashDirection * dashSpd;
                Vector3 dashVel = _currentMoveVelocity;
                dashVel.y = _cc.isGrounded ? -2f : -9.81f;
                _cc.Move(dashVel * Time.deltaTime);
                return;
            }

            SetBossCollisionIgnored(false);

            Vector3 moveDir = GetCameraRelativeMoveDir();
            if (_wasInvulnerableLastFrame && moveDir.sqrMagnitude <= 0.01f)
            {
                _currentMoveVelocity = Vector3.zero;
            }

            if (CombatModel.IsAttacking)
            {
                _isSprintingActive = false;
                CombatModel.UpdateSprint(false, false, Time.deltaTime);
                _currentMoveVelocity = Vector3.MoveTowards(_currentMoveVelocity, Vector3.zero, moveDecel * 2.5f * Time.deltaTime);

                Vector3 attackVel = _currentMoveVelocity;
                if (_lungeTimer > 0f)
                {
                    attackVel += _facingDirection * _lungeSpeed;
                }
                if (_knockbackVelocity.sqrMagnitude > 0.01f)
                {
                    attackVel += _knockbackVelocity;
                    _knockbackVelocity = Vector3.MoveTowards(_knockbackVelocity, Vector3.zero, 28f * Time.deltaTime);
                }

                attackVel.y = _cc.isGrounded ? -2f : -9.81f;
                _cc.Move(attackVel * Time.deltaTime);
                return;
            }

            if (CombatModel.IsIncapacitated || CombatModel.IsGettingUp || _lifeActionLockTimer > 0f)
            {
                _isSprintingActive = false;
                CombatModel.UpdateSprint(false, false, Time.deltaTime);
                _currentMoveVelocity = _lifeActionLockTimer > 0f
                    ? Vector3.zero
                    : Vector3.MoveTowards(_currentMoveVelocity, Vector3.zero, moveDecel * 2.5f * Time.deltaTime);

                Vector3 lockedVel = _currentMoveVelocity;
                if (_knockbackVelocity.sqrMagnitude > 0.01f)
                {
                    lockedVel += _knockbackVelocity;
                    _knockbackVelocity = Vector3.MoveTowards(_knockbackVelocity, Vector3.zero, 28f * Time.deltaTime);
                }

                lockedVel.y = _cc.isGrounded ? -2f : -9.81f;
                _cc.Move(lockedVel * Time.deltaTime);
                return;
            }

            bool isMoving = moveDir.sqrMagnitude > 0.01f;
            bool isSprinting = CombatModel.UpdateSprint(_wantsSprint && !_wantsWalk && !_isDrawingBow && !CombatModel.IsBlocking && !CombatModel.IsDrinkingFlask && !CombatModel.IsCharging, isMoving, Time.deltaTime);
            _isSprintingActive = isSprinting;

            float targetMaxSpeed = (CombatModel.IsDrinkingFlask || CombatModel.IsBlocking || _isDrawingBow)
                ? moveSpeed * 0.45f
                : (CombatModel.IsCharging
                    ? moveSpeed * 0.45f
                    : (_wantsWalk
                        ? moveSpeed * 0.42f
                        : (isSprinting ? moveSpeed * CombatMath.SprintSpeedMultiplier : moveSpeed)));
            if (_hitFlinchTimer > 0f)
            {
                targetMaxSpeed = Mathf.Min(targetMaxSpeed, moveSpeed * 0.25f);
            }

            Vector3 desiredVel = moveDir * targetMaxSpeed;
            if (moveDir.sqrMagnitude > 0.01f && _currentMoveVelocity.sqrMagnitude < 0.04f)
            {
                // Instant Hades-like initial kick from standstill so tap movement never feels sluggish
                _currentMoveVelocity = moveDir * (targetMaxSpeed * 0.65f);
            }
            float accelRate = moveDir.sqrMagnitude > 0.01f ? moveAccel : moveDecel;
            _currentMoveVelocity = Vector3.MoveTowards(_currentMoveVelocity, desiredVel, accelRate * Time.deltaTime);

            Vector3 totalVel = _currentMoveVelocity;
            if (_lungeTimer > 0f)
            {
                totalVel += _facingDirection * _lungeSpeed;
            }
            if (_knockbackVelocity.sqrMagnitude > 0.01f)
            {
                totalVel += _knockbackVelocity;
                _knockbackVelocity = Vector3.MoveTowards(_knockbackVelocity, Vector3.zero, 28f * Time.deltaTime);
            }

            totalVel.y = _cc.isGrounded ? -2f : -9.81f;
            _cc.Move(totalVel * Time.deltaTime);
        }

        private void SetBossCollisionIgnored(bool ignore)
        {
            if (ignore == _bossCollisionsIgnored) return;
            _bossCollisionsIgnored = ignore;

            if (ignore)
            {
                _ignoredBossColliders.Clear();
                var bosses = FindObjectsByType<BossTelegraphAI>(FindObjectsSortMode.None);
                for (int i = 0; i < bosses.Length; i++)
                {
                    if (bosses[i] == null) continue;
                    var cols = bosses[i].GetComponentsInChildren<Collider>(true);
                    for (int c = 0; c < cols.Length; c++)
                    {
                        if (cols[c] != null && cols[c].enabled)
                        {
                            Physics.IgnoreCollision(_cc, cols[c], true);
                            _ignoredBossColliders.Add(cols[c]);
                        }
                    }
                }
            }
            else
            {
                for (int i = 0; i < _ignoredBossColliders.Count; i++)
                {
                    if (_ignoredBossColliders[i] != null && _cc != null)
                    {
                        Physics.IgnoreCollision(_cc, _ignoredBossColliders[i], false);
                    }
                }
                _ignoredBossColliders.Clear();
            }
        }

        public EquippedSlotKind TriggerSwapWeapon()
        {
            var newSlot = GameSessionState.Instance.SwapActiveWeaponSlot();
            var activeEq = GameSessionState.Instance.GetActiveWeapon();
            string wName = activeEq != null
                ? LocalizationManager.GetItemName(activeEq.ItemId)
                : LocalizationManager.Get("ui.weapon_starter_blade");
            AudioSettingsManager.PlayWeaponSwap();
            GameSessionState.Instance.SetStatus(LocalizationManager.Format("status.WEAPON_SWAPPED", wName));
            return newSlot;
        }

        public bool TriggerFlask()
        {
            if (ExecuteFlaskInternal())
            {
                return true;
            }

            if (CombatModel.FlaskCharges <= 0)
            {
                GameSessionState.Instance.SetStatus(LocalizationManager.Get("status.FLASK_EMPTY"));
                return false;
            }

            CombatModel.BufferAction(BufferedCombatAction.Flask);
            return false;
        }

        private bool ExecuteFlaskInternal()
        {
            bool started = CombatModel.TryStartFlask();
            if (started)
            {
                AudioSettingsManager.PlayClick();
            }
            return started;
        }

        public bool TriggerDodge()
        {
            if (ExecuteDodgeInternal())
            {
                return true;
            }
            CombatModel.BufferAction(BufferedCombatAction.Dodge);
            return false;
        }

        private bool ExecuteDodgeInternal()
        {
            bool started = CombatModel.TryStartDodge();
            if (started)
            {
                _hitFlinchTimer = 0f;
                Vector3 moveDir = GetCameraRelativeMoveDir();
                bool isBackstep = _moveInput.sqrMagnitude < 0.01f;

                int dodgeDir;
                if (isBackstep)
                {
                    Vector3 fwd = _facingDirection.sqrMagnitude > 0.01f ? _facingDirection.normalized : transform.forward;
                    if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                    _facingDirection = fwd;
                    _dashDirection = -fwd;
                    transform.forward = _facingDirection;
                    dodgeDir = 1;
                    _animDriver?.SetMovementSpeedImmediate(0f);
                }
                else
                {
                    _dashDirection = moveDir.sqrMagnitude > 0.01f ? moveDir.normalized : transform.forward;
                    _facingDirection = _dashDirection;
                    transform.forward = _dashDirection;
                    dodgeDir = 0;
                }

                _dashElapsed = 0f;
                _animDriver?.TriggerDodge(dodgeDir);
                PublishNetworkAction(2, dodgeDir);

                AudioSettingsManager.PlayDodgeWhoosh();
            }
            return started;
        }

        public bool TriggerParry()
        {
            if (ExecuteParryInternal())
            {
                return true;
            }
            CombatModel.BufferAction(BufferedCombatAction.Parry);
            return false;
        }

        private void OrientFacingForDefense()
        {
            var camFollow = TopDownCameraFollow.Instance;
            if (camFollow != null)
            {
                if (camFollow.IsLockedOn)
                {
                    Vector3 toLock = camFollow.LockOnTarget.position - transform.position;
                    toLock.y = 0f;
                    if (toLock.sqrMagnitude > 0.01f) _facingDirection = toLock.normalized;
                }
                else
                {
                    Vector3 moveDir = GetCameraRelativeMoveDir();
                    if (moveDir.sqrMagnitude > 0.01f) _facingDirection = moveDir.normalized;
                }
            }
            transform.forward = _facingDirection;
        }

        private bool ExecuteParryInternal()
        {
            OrientFacingForDefense();
            bool started = CombatModel.TryStartParry();
            if (started)
            {
                PublishNetworkAction(3, 0);
            }
            return started;
        }

        public bool TriggerAttack()
        {
            return TriggerAttack(isCharged: false);
        }

        public bool TriggerAttack(bool isCharged)
        {
            if (ExecuteAttackInternal(isCharged))
            {
                return true;
            }

            CombatModel.BufferAction(BufferedCombatAction.Attack);
            return false;
        }

        private bool ExecuteAttackInternal(bool isCharged)
        {
            var profile = CombatMath.GetWeaponProfile(CombatModel.ActiveArchetype);
            var camFollow = TopDownCameraFollow.Instance;
            if (camFollow != null)
            {
                if (camFollow.IsLockedOn)
                {
                    Vector3 toLock = camFollow.LockOnTarget.position - transform.position;
                    toLock.y = 0f;
                    if (toLock.sqrMagnitude > 0.01f) _facingDirection = toLock.normalized;
                }
                else if (profile.Archetype == WeaponArchetype.RangedBowStaff)
                {
                    _facingDirection = camFollow.GetCameraForwardXZ();
                }
                else
                {
                    Vector3 moveDir = GetCameraRelativeMoveDir();
                    if (moveDir.sqrMagnitude > 0.01f)
                    {
                        _facingDirection = moveDir.normalized;
                    }
                    else
                    {
                        Vector3 camFwd = camFollow.GetCameraForwardXZ();
                        if (camFwd.sqrMagnitude > 0.01f) _facingDirection = camFwd.normalized;
                    }
                }
            }
            BossTelegraphAI targetBoss = null;
            ArenaGuardAI targetGuard = null;
            bool targetIsStaggered = false;
            float bossMaxHp = 0f;

            if (profile.Archetype != WeaponArchetype.RangedBowStaff)
            {
                targetBoss = FindMeleeTargetBoss(profile);
                if (targetBoss != null && !targetBoss.Model.IsDefeated)
                {
                    BossPhase p = (targetBoss.IsSpawned && !targetBoss.IsServer)
                        ? (BossPhase)targetBoss.NetworkPhase.Value
                        : targetBoss.Model.Phase;
                    targetIsStaggered = p == BossPhase.Staggered;
                    bossMaxHp = targetBoss.Model.MaxHp;
                }
                else
                {
                    targetGuard = FindMeleeTargetGuard(profile);
                    if (targetGuard != null && !targetGuard.IsDefeated)
                    {
                        targetIsStaggered = targetGuard.IsStaggered;
                        bossMaxHp = targetGuard.MaxHp;
                    }
                }
            }

            if (!CombatModel.TryStartAttack(out float damage, targetIsStaggered, bossMaxHp, isCharged))
            {
                return false;
            }

            bool isBow = IsActiveWeaponBow(profile.Archetype);

            transform.forward = _facingDirection;
            _currentMoveVelocity = Vector3.zero;
            UpdateWeaponVisual(profile.Archetype, isBow);
            if (isBow && _animDriver != null)
            {
                _animDriver.SetDrawingBow(false);
                _animDriver.SetAttacking(true);
            }
            else if (isCharged && _animDriver != null)
            {
                _animDriver.SetCharging(false, 0f, false);
                _animDriver.SetAttacking(true);
            }
            _animDriver?.TriggerAttack(CombatModel.LastAttackComboIndex, profile.Archetype, CombatModel.LastAttackWasCharged, isBow);
            PublishNetworkAction(1, CombatModel.LastAttackComboIndex, CombatModel.LastAttackWasCharged, isBow);

            if (profile.Archetype == WeaponArchetype.RangedBowStaff)
            {
                if (profile.LungeSpeed > 0f)
                {
                    _lungeSpeed = profile.LungeSpeed * (CombatModel.LastAttackComboIndex == 2 ? 1.3f : 1.0f);
                    _lungeTimer = 0.15f;
                }

                if (isBow)
                {
                    AudioSettingsManager.PlayBowShot(isCharged);
                }
                else
                {
                    AudioSettingsManager.PlaySpellCast(CombatModel.LastAttackComboIndex);
                }
                bool isStaff = !isBow;
                float projSpeed = (isBow && isCharged) ? profile.ProjectileSpeed * 1.25f : profile.ProjectileSpeed;
                float rangedDamage = (isBow && isCharged) ? damage * 1.45f : damage;
                Vector3 spawnOrigin = isBow
                    ? transform.position + _facingDirection * 0.90f + Vector3.up * 0.14f
                    : transform.position + _facingDirection * 0.85f + Vector3.up * 0.06f;
                Vector3 shotDir3D = ComputeRangedAimDirection3D(spawnOrigin);

                var fpCamFollow = TopDownCameraFollow.Instance;
                if (fpCamFollow != null && fpCamFollow.IsFirstPerson && Camera.main != null)
                {
                    spawnOrigin = Camera.main.transform.position + shotDir3D * 0.65f - Vector3.up * 0.12f;
                    shotDir3D = ComputeRangedAimDirection3D(spawnOrigin);
                }

                Vector3 flatShot = new Vector3(shotDir3D.x, 0f, shotDir3D.z);
                if (flatShot.sqrMagnitude > 0.0025f)
                {
                    _facingDirection = flatShot.normalized;
                    transform.forward = _facingDirection;
                }

                Color boltColor = isStaff
                    ? (CombatModel.LastAttackComboIndex == 0
                        ? new Color(0.35f, 0.90f, 1.0f)
                        : (CombatModel.LastAttackComboIndex == 1
                            ? new Color(1.0f, 0.50f, 0.14f)
                            : new Color(0.78f, 0.32f, 1.0f)))
                    : (isCharged ? new Color(1.0f, 0.88f, 0.32f) : new Color(0.35f, 0.92f, 1.0f));
                float boltScale = isStaff
                    ? (CombatModel.LastAttackComboIndex == 2 ? 0.56f : (CombatModel.LastAttackComboIndex == 1 ? 0.42f : 0.38f))
                    : (isCharged ? 0.38f : 0.30f);

                var rangedAvatar = ResolveHaonAvatar();
                CombatProjectile.Spawn(
                    spawnOrigin,
                    shotDir3D,
                    projSpeed,
                    rangedDamage,
                    fromPlayer: true,
                    color: boltColor,
                    scale: boltScale,
                    hitRadius: 0.75f,
                    lifetime: 2.2f,
                    hasAuthority: true,
                    ownerPlayer: this,
                    visualPrefab: isBow && rangedAvatar != null ? rangedAvatar.CustomArrowPrefab : null,
                    visualBaseMap: isBow && rangedAvatar != null ? rangedAvatar.CustomArrowTexture : null,
                    visualWorldLength: 0.78f,
                    spellTier: isStaff ? CombatModel.LastAttackComboIndex : 0);
                return true;
            }

            bool heavyVisual = profile.Archetype == WeaponArchetype.HeavyGreatsword || CombatModel.LastAttackWasCharged;
            Color slashCol = CombatModel.LastAttackWasRiposte
                ? new Color(1.0f, 0.86f, 0.22f, 0.92f)
                : (heavyVisual ? new Color(1.0f, 0.56f, 0.18f, 0.90f) : new Color(0.85f, 0.95f, 1.0f, 0.86f));

            float trailStartSec;
            float hitSec;
            float trailEndSec;
            if (profile.Archetype == WeaponArchetype.HeavyGreatsword)
            {
                if (CombatModel.LastAttackWasCharged)
                {
                    trailStartSec = 0.16f;
                    hitSec = 0.34f;
                    trailEndSec = 0.60f;
                }
                else if (CombatModel.LastAttackComboIndex == 1)
                {
                    trailStartSec = 0.12f;
                    hitSec = 0.25f;
                    trailEndSec = 0.48f;
                }
                else if (CombatModel.LastAttackComboIndex == 2)
                {
                    trailStartSec = 0.13f;
                    hitSec = 0.26f;
                    trailEndSec = 0.50f;
                }
                else
                {
                    trailStartSec = 0.13f;
                    hitSec = 0.27f;
                    trailEndSec = 0.50f;
                }
            }
            else if (CombatModel.LastAttackComboIndex == 1)
            {
                trailStartSec = 0.10f;
                hitSec = 0.22f;
                trailEndSec = 0.38f;
            }
            else if (CombatModel.LastAttackComboIndex == 2)
            {
                trailStartSec = 0.10f;
                hitSec = 0.23f;
                trailEndSec = 0.40f;
            }
            else
            {
                trailStartSec = 0.08f;
                hitSec = 0.19f;
                trailEndSec = 0.34f;
            }

            float lungeMult = profile.Archetype == WeaponArchetype.HeavyGreatsword
                ? ((CombatModel.LastAttackComboIndex == 2 || CombatModel.LastAttackWasCharged) ? 1.85f : 1.45f)
                : (CombatModel.LastAttackComboIndex == 2 ? 1.32f : 1.0f);

            _pendingSwing = new PendingMeleeSwing
            {
                Active = true,
                Elapsed = 0f,
                TrailStartSec = trailStartSec,
                HitSec = hitSec,
                TrailEndSec = trailEndSec,
                TrailStarted = false,
                HitFired = false,
                Damage = damage,
                ComboIndex = CombatModel.LastAttackComboIndex,
                Archetype = profile.Archetype,
                IsCharged = CombatModel.LastAttackWasCharged,
                IsRiposte = CombatModel.LastAttackWasRiposte,
                Range = profile.Range,
                LungeSpeed = profile.LungeSpeed * lungeMult,
                SlashColor = slashCol
            };

            return true;
        }

        private AF.Client.Visuals.HaonAvatarController ResolveHaonAvatar()
        {
            if (_haonAvatar == null)
            {
                TryGetComponent(out _haonAvatar);
            }
            return _haonAvatar;
        }

        private void CancelPendingMeleeSwing()
        {
            if (!_pendingSwing.Active) return;
            _pendingSwing.Active = false;
            ResolveHaonAvatar()?.SetActiveWeaponTrailEmitting(false);
        }

        private static readonly RaycastHit[] RangedAimRaycastBuffer = new RaycastHit[16];

        private Vector3 ComputeRangedAimDirection3D(Vector3 spawnOrigin)
        {
            var camFollow = TopDownCameraFollow.Instance;
            if (camFollow == null)
            {
                return _facingDirection.sqrMagnitude > 0.0001f ? _facingDirection.normalized : Vector3.forward;
            }

            if (camFollow.IsLockedOn && camFollow.LockOnTarget != null)
            {
                Vector3 lockDir = (camFollow.LockOnTarget.position + Vector3.up * 1.1f) - spawnOrigin;
                if (lockDir.sqrMagnitude > 0.0001f)
                {
                    return lockDir.normalized;
                }
            }

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                Ray ray = mainCam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                int hitCount = Physics.RaycastNonAlloc(ray, RangedAimRaycastBuffer, 90f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float bestDist = float.MaxValue;
                Vector3 bestPoint = Vector3.zero;
                bool hasHit = false;

                for (int i = 0; i < hitCount; i++)
                {
                    RaycastHit hit = RangedAimRaycastBuffer[i];
                    if (hit.collider == null) continue;
                    Transform hitTf = hit.collider.transform;
                    if (hitTf == transform || hitTf.IsChildOf(transform)) continue;
                    if (hit.collider.GetComponentInParent<PlayerCombatController>() == this) continue;
                    if (Vector3.Dot(hit.point - spawnOrigin, ray.direction) <= 0.25f) continue;

                    if (hit.distance < bestDist)
                    {
                        bestDist = hit.distance;
                        bestPoint = hit.point;
                        hasHit = true;
                    }
                }

                Vector3 targetPoint = hasHit ? bestPoint : ray.GetPoint(80f);
                Vector3 dir3D = targetPoint - spawnOrigin;
                if (dir3D.sqrMagnitude > 0.0001f)
                {
                    return dir3D.normalized;
                }
                if (ray.direction.sqrMagnitude > 0.0001f)
                {
                    return ray.direction.normalized;
                }
            }

            return _facingDirection.sqrMagnitude > 0.0001f ? _facingDirection.normalized : Vector3.forward;
        }

        private void UpdatePendingMeleeSwing(float deltaTime)
        {
            if (!_pendingSwing.Active) return;

            if (CombatModel.IsDead
                || CombatModel.IsInvulnerable
                || CombatModel.IsStunned
                || CombatModel.IsKnockedDown
                || CombatModel.IsBlocking
                || CombatModel.IsParrying)
            {
                CancelPendingMeleeSwing();
                return;
            }

            _pendingSwing.Elapsed += deltaTime;

            if (!_pendingSwing.TrailStarted && _pendingSwing.Elapsed >= _pendingSwing.TrailStartSec)
            {
                _pendingSwing.TrailStarted = true;
                ResolveHaonAvatar()?.SetActiveWeaponTrailEmitting(true, _pendingSwing.SlashColor);
                if (_pendingSwing.LungeSpeed > 0f)
                {
                    _lungeSpeed = _pendingSwing.LungeSpeed;
                    _lungeTimer = _pendingSwing.Archetype == WeaponArchetype.HeavyGreatsword
                        ? (_pendingSwing.IsCharged ? 0.22f : 0.18f)
                        : 0.14f;
                }
                if (_pendingSwing.Archetype == WeaponArchetype.HeavyGreatsword)
                {
                    CombatFeedbackManager.ShakeCameraDirectional(
                        _facingDirection,
                        _pendingSwing.IsCharged ? 0.14f : 0.08f,
                        _pendingSwing.IsCharged ? 0.14f : 0.09f);
                }
            }

            if (!_pendingSwing.HitFired && _pendingSwing.Elapsed >= _pendingSwing.HitSec)
            {
                _pendingSwing.HitFired = true;
                ExecuteSynchronizedMeleeImpact();
            }

            if (_pendingSwing.Elapsed >= _pendingSwing.TrailEndSec)
            {
                _pendingSwing.Active = false;
                ResolveHaonAvatar()?.SetActiveWeaponTrailEmitting(false);
            }
        }

        private void ExecuteSynchronizedMeleeImpact()
        {
            bool heavyVisual = _pendingSwing.Archetype == WeaponArchetype.HeavyGreatsword || _pendingSwing.IsCharged;

            if (heavyVisual)
            {
                if (_pendingSwing.IsCharged)
                {
                    AudioSettingsManager.PlayChargedSlash();
                    CombatFeedbackManager.SpawnChargedSlamVfx(transform.position + _facingDirection * 1.45f, _facingDirection);
                }
                else
                {
                    AudioSettingsManager.PlayHeavySwing();
                }
                CombatFeedbackManager.ShakeCameraDirectional(_facingDirection, _pendingSwing.IsCharged ? 0.16f : 0.09f, 0.10f);
            }
            else
            {
                AudioSettingsManager.PlaySwordSwing();
            }

            var profile = CombatMath.GetWeaponProfile(_pendingSwing.Archetype);
            FindMeleeTargetBosses(profile, _meleeHitBosses);
            FindMeleeTargetGuards(profile, _meleeHitGuards);

            bool anyHit = false;
            bool anyCrit = false;

            for (int i = 0; i < _meleeHitBosses.Count; i++)
            {
                var hitBoss = _meleeHitBosses[i];
                if (hitBoss == null || hitBoss.Model.IsDefeated) continue;
                anyHit = true;
                ApplyHitToBoss(hitBoss, _pendingSwing.Damage, hitBoss.transform.position, _pendingSwing.IsRiposte, _pendingSwing.IsCharged, heavyVisual, out bool bossCrit, triggerPrimaryFeedback: false);
                if (bossCrit) anyCrit = true;
            }

            for (int i = 0; i < _meleeHitGuards.Count; i++)
            {
                var hitGuard = _meleeHitGuards[i];
                if (hitGuard == null || hitGuard.IsDefeated) continue;
                anyHit = true;
                ApplyHitToGuard(hitGuard, _pendingSwing.Damage, hitGuard.transform.position, _pendingSwing.IsRiposte, _pendingSwing.IsCharged, heavyVisual, out bool guardCrit, triggerPrimaryFeedback: false);
                if (guardCrit) anyCrit = true;
            }

            if (anyHit)
            {
                PlayPrimaryHitImpactFeedback(_pendingSwing.IsRiposte, _pendingSwing.IsCharged, anyCrit, heavyVisual);
            }
        }

        private void FindMeleeTargetGuards(WeaponProfile profile, List<ArenaGuardAI> results)
        {
            results.Clear();
            float range = Mathf.Max(attackRange, profile.Range);
            Vector3 probeCenter = transform.position + _facingDirection * (range * 0.45f);
            var hits = Physics.OverlapSphere(probeCenter, range);
            float minDot = Mathf.Cos(profile.ArcDegrees * 0.5f * Mathf.Deg2Rad);

            for (int i = 0; i < hits.Length; i++)
            {
                var guard = hits[i].GetComponentInParent<ArenaGuardAI>();
                if (guard == null || guard.IsDefeated || results.Contains(guard)) continue;
                Vector3 toGuard = guard.transform.position - transform.position;
                toGuard.y = 0f;
                float dist = toGuard.magnitude;
                if (dist <= 2.4f || (dist > 0.01f && Vector3.Dot(_facingDirection, toGuard / dist) >= minDot))
                {
                    results.Add(guard);
                }
            }
        }

        private void FindMeleeTargetBosses(WeaponProfile profile, List<BossTelegraphAI> results)
        {
            results.Clear();
            float range = Mathf.Max(attackRange, profile.Range);
            Vector3 probeCenter = transform.position + _facingDirection * (range * 0.45f);
            var hits = Physics.OverlapSphere(probeCenter, range);
            float minDot = Mathf.Cos(profile.ArcDegrees * 0.5f * Mathf.Deg2Rad);

            for (int i = 0; i < hits.Length; i++)
            {
                var boss = hits[i].GetComponentInParent<BossTelegraphAI>();
                if (boss == null || boss.Model.IsDefeated || results.Contains(boss)) continue;

                Vector3 toBoss = boss.transform.position - transform.position;
                toBoss.y = 0f;
                float dist = toBoss.magnitude;
                if (dist <= 2.4f || (dist > 0.01f && Vector3.Dot(_facingDirection, toBoss / dist) >= minDot))
                {
                    results.Add(boss);
                }
            }
        }

        private ArenaGuardAI FindMeleeTargetGuard(WeaponProfile profile)
        {
            FindMeleeTargetGuards(profile, _meleeHitGuards);
            return _meleeHitGuards.Count > 0 ? _meleeHitGuards[0] : null;
        }

        private BossTelegraphAI FindMeleeTargetBoss(WeaponProfile profile)
        {
            FindMeleeTargetBosses(profile, _meleeHitBosses);
            return _meleeHitBosses.Count > 0 ? _meleeHitBosses[0] : null;
        }

        internal void NotifyRangedProjectileHitBoss(BossTelegraphAI boss, float damage, Vector3 hitPos)
        {
            if (boss == null || boss.Model.IsDefeated) return;
            ApplyHitToBoss(boss, damage, hitPos, isRiposte: false, isCharged: false, heavyHit: false, out _, triggerPrimaryFeedback: true);
        }

        internal void NotifyRangedProjectileHitGuard(ArenaGuardAI guard, float damage, Vector3 hitPos)
        {
            if (guard == null || guard.IsDefeated) return;
            ApplyHitToGuard(guard, damage, hitPos, isRiposte: false, isCharged: false, heavyHit: false, out _, triggerPrimaryFeedback: true);
        }

        private void ApplyHitToGuard(ArenaGuardAI guard, float damage, Vector3 hitPos, bool isRiposte, bool isCharged, bool heavyHit, out bool wasCrit, bool triggerPrimaryFeedback = true)
        {
            CombatModel.ApplyOutgoingHitEffects(damage, UnityEngine.Random.value, out wasCrit, out float finalDamage, out float lifestealHp);
            Vector3 kbDir = guard.transform.position - transform.position;
            float kbStrength = (isRiposte || isCharged) ? 7.5f : (heavyHit ? 5.2f : 2.8f);
            guard.ApplyPlayerHit(finalDamage, kbDir, kbStrength);
            PlayOutgoingHitFeedback(hitPos, finalDamage, isRiposte, isCharged, wasCrit, lifestealHp, heavyHit, triggerPrimaryFeedback);
        }

        private void ApplyHitToBoss(BossTelegraphAI boss, float damage, Vector3 hitPos, bool isRiposte, bool isCharged, bool heavyHit, out bool wasCrit, bool triggerPrimaryFeedback = true)
        {
            CombatModel.ApplyOutgoingHitEffects(damage, UnityEngine.Random.value, out wasCrit, out float finalDamage, out float lifestealHp);

            if (!IsSpawned || IsServer)
            {
                boss.ApplyPlayerHit(finalDamage);
            }
            else if (boss.IsSpawned)
            {
                RequestAttackBossServerRpc(boss.NetworkObjectId, finalDamage);
            }

            PlayOutgoingHitFeedback(hitPos, finalDamage, isRiposte, isCharged, wasCrit, lifestealHp, heavyHit, triggerPrimaryFeedback);
        }

        private void PlayOutgoingHitFeedback(Vector3 hitPos, float damage, bool isRiposte, bool isCharged, bool wasCrit, float lifestealHp, bool heavyHit, bool isPrimaryImpact = true)
        {
            if (lifestealHp >= 0.8f)
            {
                CombatFeedbackManager.SpawnFloatingText(transform.position + Vector3.up * 0.4f, LocalizationManager.Format("ui.combat_lifesteal", $"{lifestealHp:0}"), AFUiTheme.TextSuccess, 18f);
            }

            if (isPrimaryImpact)
            {
                PlayPrimaryHitImpactFeedback(isRiposte, isCharged, wasCrit, heavyHit);
            }

            if (isRiposte)
            {
                CombatFeedbackManager.SpawnSparkBurst(hitPos + Vector3.up * 1.0f, _facingDirection, new Color(1f, 0.88f, 0.22f), 16, 12f, 0.32f);
                CombatFeedbackManager.SpawnImpactBurst(hitPos + Vector3.up * 0.9f, new Color(1f, 0.85f, 0.2f), 2.1f, 0.30f);
                CombatFeedbackManager.SpawnFloatingText(
                    hitPos,
                    LocalizationManager.Format("combat.riposte", $"{damage:0}"),
                    AFUiTheme.TextGold,
                    26f);
            }
            else if (wasCrit)
            {
                CombatFeedbackManager.SpawnSparkBurst(hitPos + Vector3.up * 1.0f, _facingDirection, new Color(1f, 0.84f, 0.18f), 14, 10f, 0.26f);
                CombatFeedbackManager.SpawnFloatingText(hitPos, LocalizationManager.Format("ui.combat_crit", $"{damage:0}"), AFUiTheme.TextGold, 25f);
            }
            else if (isCharged)
            {
                CombatFeedbackManager.SpawnSparkBurst(hitPos + Vector3.up * 1.0f, _facingDirection, new Color(1f, 0.62f, 0.18f), 14, 10f, 0.28f);
                CombatFeedbackManager.SpawnImpactBurst(hitPos + Vector3.up * 0.9f, new Color(1f, 0.58f, 0.15f), 1.7f, 0.24f);
                CombatFeedbackManager.SpawnFloatingText(
                    hitPos,
                    LocalizationManager.Format("combat.charged", $"{damage:0}"),
                    AFUiTheme.TextWarning,
                    24f);
            }
            else if (heavyHit)
            {
                CombatFeedbackManager.SpawnSparkBurst(hitPos + Vector3.up * 1.0f, -_facingDirection, new Color(1f, 0.78f, 0.35f), 14, 10f, 0.24f);
                CombatFeedbackManager.SpawnImpactBurst(hitPos + Vector3.up * 0.9f, new Color(1f, 0.65f, 0.24f), 1.45f, 0.22f);
                CombatFeedbackManager.SpawnFloatingText(hitPos, $"-{damage:0}", AFUiTheme.TextWarning, 22f);
            }
            else
            {
                CombatFeedbackManager.SpawnSparkBurst(hitPos + Vector3.up * 0.95f, -_facingDirection, new Color(0.95f, 0.92f, 0.78f), 9, 8.5f, 0.22f);
                CombatFeedbackManager.SpawnGlintFlash(hitPos + Vector3.up * 0.95f, new Color(0.95f, 0.96f, 1.0f), 1.0f, 0.15f);
                CombatFeedbackManager.SpawnFloatingText(hitPos, $"-{damage:0}", AFUiTheme.TextPrimary, 20f);
            }
        }

        private void PlayPrimaryHitImpactFeedback(bool isRiposte, bool isCharged, bool wasCrit, bool heavyHit)
        {
            if (isRiposte)
            {
                AudioSettingsManager.PlayRiposteImpact();
                CombatFeedbackManager.TriggerHitstop(0.100f);
                CombatFeedbackManager.ShakeCameraDirectional(_facingDirection, 0.42f, 0.26f);
                CombatFeedbackManager.PulseCameraZoom(2.2f, 0.24f);
            }
            else if (isCharged)
            {
                AudioSettingsManager.PlayHitImpact(heavy: true);
                CombatFeedbackManager.TriggerHitstop(0.090f);
                CombatFeedbackManager.ShakeCameraDirectional(_facingDirection, 0.36f, 0.24f);
                CombatFeedbackManager.PulseCameraZoom(1.55f, 0.20f);
            }
            else if (wasCrit)
            {
                AudioSettingsManager.PlayHitImpact(heavy: true);
                CombatFeedbackManager.TriggerHitstop(heavyHit ? 0.080f : 0.055f);
                CombatFeedbackManager.ShakeCameraDirectional(_facingDirection, heavyHit ? 0.30f : 0.22f, 0.16f);
            }
            else if (heavyHit)
            {
                AudioSettingsManager.PlayHitImpact(heavy: true);
                CombatFeedbackManager.TriggerHitstop(0.065f);
                CombatFeedbackManager.ShakeCameraDirectional(_facingDirection, 0.26f, 0.18f);
                CombatFeedbackManager.PulseCameraZoom(0.85f, 0.14f);
            }
            else
            {
                AudioSettingsManager.PlayHitImpact(heavy: false);
                CombatFeedbackManager.TriggerHitstop(0.035f);
                CombatFeedbackManager.ShakeCameraDirectional(_facingDirection, 0.13f, 0.11f);
            }
        }

        [ServerRpc]
        private void RequestAttackBossServerRpc(ulong bossNetworkObjectId, float requestedDamage)
        {
            if (Time.time < _lastServerAttackTime + 0.20f)
            {
                return;
            }

            if (NetworkManager == null || !NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(bossNetworkObjectId, out var bossNetObj))
            {
                return;
            }

            var boss = bossNetObj.GetComponent<BossTelegraphAI>();
            if (boss == null || boss.Model.IsDefeated)
            {
                return;
            }

            // Allow ranged attacks (up to 18f) as well as melee
            if (Vector3.Distance(transform.position, boss.transform.position) > 20f)
            {
                return;
            }

            _lastServerAttackTime = Time.time;
            float clampedDamage = Mathf.Clamp(requestedDamage, 1f, 650f);
            boss.ApplyPlayerHit(clampedDamage);
        }

        [ServerRpc]
        private void RequestBossParryStaggerServerRpc(ulong bossNetworkObjectId)
        {
            if (Time.time < _lastServerParryTime + 0.2f)
            {
                return;
            }

            if (NetworkManager == null || !NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(bossNetworkObjectId, out var bossNetObj))
            {
                return;
            }

            var boss = bossNetObj.GetComponent<BossTelegraphAI>();
            if (boss == null || boss.Model.IsDefeated)
            {
                return;
            }

            if (Vector3.Distance(transform.position, boss.transform.position) <= 8.5f)
            {
                _lastServerParryTime = Time.time;
                boss.OnParriedByPlayer();
            }
        }

        [ClientRpc]
        public void ApplyBossHitClientRpc(float rawDamage, bool isParryable, ulong bossNetworkObjectId, ClientRpcParams clientRpcParams = default)
        {
            if (!IsOwner) return;

            BossTelegraphAI sourceBoss = null;
            if (NetworkManager != null && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(bossNetworkObjectId, out var bossNetObj))
            {
                sourceBoss = bossNetObj.GetComponent<BossTelegraphAI>();
            }

            ReceiveBossAttack(rawDamage, sourceBoss, isParryable);
        }

        [ClientRpc]
        public void NotifyRemoteBossHitOutcomeClientRpc(HitResolution resolution, ClientRpcParams clientRpcParams = default)
        {
            if (!IsOwner) return;

            if (resolution == HitResolution.Parried)
            {
                GameSessionState.Instance.SetStatus(LocalizationManager.Get("status.PARRIED"));
                AudioSettingsManager.PlayParryClang();
                Vector3 clashPos = ResolveHaonAvatar() != null
                    ? ResolveHaonAvatar().GetLeftGuardWorldPosition()
                    : (transform.position + _facingDirection * 0.8f + Vector3.up * 1.0f);
                CombatFeedbackManager.SpawnParryClashVfx(clashPos, _facingDirection, isBossBreak: false);
                CombatFeedbackManager.TriggerHitstop(0.085f);
                CombatFeedbackManager.ShakeCameraDirectional(-_facingDirection, 0.32f, 0.22f);
                CombatFeedbackManager.PulseCameraZoom(1.5f, 0.18f);
                CombatFeedbackManager.SpawnFloatingText(transform.position, LocalizationManager.Get("combat.parry"), AFUiTheme.TextGold, 25f);
            }
            else if (resolution == HitResolution.Dodged)
            {
                GameSessionState.Instance.SetStatus(LocalizationManager.Get("status.DODGED"));
                CombatFeedbackManager.SpawnFloatingText(transform.position, LocalizationManager.Get("combat.dodged"), AFUiTheme.TextSuccess, 20f);
            }
        }

        public void TriggerInteract()
        {
            var hits = Physics.OverlapSphere(transform.position, interactRange);
            IInteractable closest = null;
            Transform closestTarget = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                var interactable = hits[i].GetComponentInParent<IInteractable>();
                if (interactable == null) continue;
                float dist = Vector3.Distance(transform.position, hits[i].transform.position);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    closest = interactable;
                    closestTarget = interactable is Component comp ? comp.transform : hits[i].transform;
                }
            }

            if (closest != null)
            {
                if (closestTarget != null)
                {
                    Vector3 toTarget = closestTarget.position - transform.position;
                    toTarget.y = 0f;
                    if (toTarget.sqrMagnitude > 0.0025f)
                    {
                        _facingDirection = toTarget.normalized;
                        transform.forward = _facingDirection;
                    }
                }
                closest.Interact(gameObject);
            }
        }

        private void TriggerNearestPlotSoilUpgrade()
        {
            var hits = Physics.OverlapSphere(transform.position, interactRange);
            AF.Client.Homestead.HomesteadPlotInteractable closestPlot = null;
            float bestPlotDist = float.MaxValue;
            AF.Client.Homestead.FarmBedInteractable closestBed = null;
            float bestBedDist = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                var plot = hits[i].GetComponentInParent<AF.Client.Homestead.HomesteadPlotInteractable>();
                if (plot != null)
                {
                    float dist = Vector3.Distance(transform.position, plot.transform.position);
                    if (dist < bestPlotDist)
                    {
                        bestPlotDist = dist;
                        closestPlot = plot;
                    }
                    continue;
                }

                var bed = hits[i].GetComponentInParent<AF.Client.Homestead.FarmBedInteractable>();
                if (bed != null)
                {
                    float dist = Vector3.Distance(transform.position, hits[i].ClosestPoint(transform.position));
                    if (dist < bestBedDist)
                    {
                        bestBedDist = dist;
                        closestBed = bed;
                    }
                }
            }

            if (closestBed != null && (closestPlot == null || bestBedDist <= bestPlotDist))
            {
                closestBed.TryUpgradeHomesteadFromPlayer(gameObject);
            }
            else if (closestPlot != null)
            {
                closestPlot.TryUpgradeSoilFromPlayer(gameObject);
            }
        }

        public HitResolution ReceiveGuardAttack(float rawDamage, ArenaGuardAI sourceGuard)
        {
            var res = CombatModel.ReceiveIncomingHit(rawDamage, out float taken, isParryable: true);
            if (res == HitResolution.Parried)
            {
                _animDriver?.TriggerBlockImpact();
                AudioSettingsManager.PlayParryClang();
                Vector3 clashPos = ResolveHaonAvatar() != null
                    ? ResolveHaonAvatar().GetLeftGuardWorldPosition()
                    : (transform.position + _facingDirection * 0.8f + Vector3.up * 1.0f);
                CombatFeedbackManager.SpawnParryClashVfx(clashPos, _facingDirection, isBossBreak: false);
                CombatFeedbackManager.TriggerHitstop(0.085f);
                CombatFeedbackManager.ShakeCameraDirectional(-_facingDirection, 0.32f, 0.22f);
                CombatFeedbackManager.PulseCameraZoom(1.5f, 0.18f);
                CombatFeedbackManager.SpawnFloatingText(transform.position, LocalizationManager.Get("combat.parry"), AFUiTheme.TextGold, 24f);
            }
            else if (res == HitResolution.Blocked)
            {
                ApplyBlockedHitFeedback(sourceGuard != null ? sourceGuard.transform.position : (Vector3?)null);
            }
            else if (res == HitResolution.Immune)
            {
                // Immune while lying flat on the ground
            }
            else if (res == HitResolution.Dodged)
            {
                CombatFeedbackManager.SpawnFloatingText(transform.position, LocalizationManager.Get("combat.dodged"), AFUiTheme.TextSuccess, 20f);
            }
            else if (res == HitResolution.Died)
            {
                _rmbHoldActive = false;
                SetBossCollisionIgnored(false);
                CombatFeedbackManager.ShakeCamera(0.42f, 0.35f);
                var survival = FindFirstObjectByType<SoftcoreSurvivalSystem>();
                if (survival != null) survival.HandleLocalPlayerDeath(transform.position, gameObject);
                CombatModel.ReviveFull();
                RefreshStatsFromSession(resetVitals: true);
            }
            else if (taken > 0f)
            {
                ApplyDamagedHitFeedback(taken, sourceGuard != null ? sourceGuard.transform.position : (Vector3?)null, pushStrength: 6.0f, setStatusLog: false);
            }

            if (IsSpawned && IsOwner) NetworkHp.Value = CombatModel.CurrentHp;
            return res;
        }

        public HitResolution ReceiveBossAttack(float rawDamage, BossTelegraphAI sourceBoss = null)
        {
            return ReceiveBossAttack(rawDamage, sourceBoss, isParryable: true);
        }

        public HitResolution ReceiveBossAttack(float rawDamage, BossTelegraphAI sourceBoss, bool isParryable)
        {
            var res = CombatModel.ReceiveIncomingHit(rawDamage, out float taken, isParryable, causesKnockdown: !isParryable);
            if (res == HitResolution.Parried)
            {
                BossParryOutcome parryOutcome = BossParryOutcome.Staggered;
                if (!IsSpawned || IsServer)
                {
                    if (sourceBoss != null)
                    {
                        parryOutcome = sourceBoss.OnParriedByPlayer();
                    }
                }
                else if (IsOwner && sourceBoss != null && sourceBoss.IsSpawned)
                {
                    RequestBossParryStaggerServerRpc(sourceBoss.NetworkObjectId);
                }

                AudioSettingsManager.PlayParryClang();
                _animDriver?.TriggerBlockImpact();
                Vector3 clashPos = ResolveHaonAvatar() != null
                    ? ResolveHaonAvatar().GetLeftGuardWorldPosition()
                    : (transform.position + _facingDirection * 0.8f + Vector3.up * 1.0f);

                if (parryOutcome == BossParryOutcome.Deflected && sourceBoss != null)
                {
                    string deflectMsg = LocalizationManager.Format(
                        "combat.deflect",
                        sourceBoss.Model.PhaseTwoParryProgress,
                        sourceBoss.Model.PhaseTwoParryHitsRequired);
                    GameSessionState.Instance.SetStatus(deflectMsg);
                    CombatFeedbackManager.SpawnParryClashVfx(clashPos, _facingDirection, isBossBreak: false);
                    CombatFeedbackManager.TriggerHitstop(0.060f);
                    CombatFeedbackManager.ShakeCameraDirectional(-_facingDirection, 0.22f, 0.17f);
                    CombatFeedbackManager.SpawnFloatingText(transform.position, deflectMsg, AFUiTheme.TextWarning, 23f);
                }
                else
                {
                    bool phaseTwoBreak = sourceBoss != null && sourceBoss.Model.HasEnteredPhaseTwo;
                    string label = LocalizationManager.Get(phaseTwoBreak ? "combat.stance_broken" : "combat.parry");
                    GameSessionState.Instance.SetStatus(LocalizationManager.Get("status.PARRIED"));
                    CombatFeedbackManager.SpawnParryClashVfx(clashPos, _facingDirection, isBossBreak: true);
                    CombatFeedbackManager.TriggerHitstop(0.095f);
                    CombatFeedbackManager.ShakeCameraDirectional(-_facingDirection, 0.36f, 0.24f);
                    CombatFeedbackManager.PulseCameraZoom(2.0f, 0.22f);
                    CombatFeedbackManager.SpawnFloatingText(transform.position, label, AFUiTheme.TextGold, 26f);
                }
            }
            else if (res == HitResolution.Blocked)
            {
                ApplyBlockedHitFeedback(sourceBoss != null ? sourceBoss.transform.position : (Vector3?)null);
            }
            else if (res == HitResolution.Immune)
            {
                // Immune while lying flat on the ground
            }
            else if (res == HitResolution.Dodged)
            {
                GameSessionState.Instance.SetStatus(LocalizationManager.Get("status.DODGED"));
                CombatFeedbackManager.SpawnFloatingText(transform.position, LocalizationManager.Get("combat.dodged"), AFUiTheme.TextSuccess, 20f);
            }
            else if (res == HitResolution.Died)
            {
                _rmbHoldActive = false;
                SetBossCollisionIgnored(false);
                CombatFeedbackManager.ShakeCamera(0.42f, 0.35f);
                var survival = FindFirstObjectByType<SoftcoreSurvivalSystem>();
                if (survival != null)
                {
                    survival.HandleLocalPlayerDeath(transform.position, gameObject);
                }
                CombatModel.ReviveFull();
                RefreshStatsFromSession(resetVitals: true);
            }
            else if (taken > 0f)
            {
                ApplyDamagedHitFeedback(taken, sourceBoss != null ? sourceBoss.transform.position : (Vector3?)null, pushStrength: 7.5f, setStatusLog: true);
            }

            if (IsSpawned && IsOwner)
            {
                NetworkHp.Value = CombatModel.CurrentHp;
                SyncNetworkSkinAndWeapon();
            }

            return res;
        }

        private void ApplyBlockedHitFeedback(Vector3? attackerPos)
        {
            _animDriver?.TriggerBlockImpact();
            Vector3 pushDir = -_facingDirection;
            if (attackerPos.HasValue)
            {
                Vector3 rawPush = transform.position - attackerPos.Value;
                rawPush.y = 0f;
                if (rawPush.sqrMagnitude > 0.01f)
                {
                    pushDir = rawPush.normalized;
                    _knockbackVelocity = pushDir * 3.5f;
                }
            }
            AudioSettingsManager.PlayShieldBlock();
            CombatFeedbackManager.TriggerHitstop(0.035f);
            Vector3 guardClashPos = ResolveHaonAvatar() != null
                ? ResolveHaonAvatar().GetLeftGuardWorldPosition()
                : (transform.position + _facingDirection * 0.7f + Vector3.up * 1.0f);
            CombatFeedbackManager.SpawnBlockClashVfx(guardClashPos, _facingDirection);
            CombatFeedbackManager.ShakeCameraDirectional(pushDir, 0.16f, 0.12f);
            CombatFeedbackManager.SpawnFloatingText(transform.position, LocalizationManager.Get("combat.blocked"), AFUiTheme.TextSecondary, 19f);
        }

        private void ApplyDamagedHitFeedback(float taken, Vector3? attackerPos, float pushStrength, bool setStatusLog)
        {
            _rmbHoldActive = false;
            _hitFlashTimer = 0.13f;
            if (attackerPos.HasValue)
            {
                Vector3 pushDir = transform.position - attackerPos.Value;
                pushDir.y = 0f;
                if (pushDir.sqrMagnitude > 0.01f)
                {
                    _knockbackVelocity = pushDir.normalized * pushStrength;
                }
            }

            if (CombatModel.LastHitCausedGuardBreak)
            {
                AudioSettingsManager.PlayGuardBreak();
                GameSessionState.Instance.SetStatus(LocalizationManager.Get("status.GUARD_BROKEN"));
                CombatFeedbackManager.ShakeCamera(0.32f, 0.25f);
                CombatFeedbackManager.SpawnFloatingText(transform.position, LocalizationManager.Get("combat.guard_break"), AFUiTheme.TextDanger, 25f);
            }
            else if (CombatModel.LastHitCausedKnockdown)
            {
                AudioSettingsManager.PlayPlayerHurt();
                GameSessionState.Instance.SetStatus(LocalizationManager.Get("status.KNOCKED_DOWN"));
                CombatFeedbackManager.ShakeCamera(0.36f, 0.28f);
                CombatFeedbackManager.SpawnFloatingText(transform.position, LocalizationManager.Get("combat.knockdown"), AFUiTheme.TextDanger, 24f);
            }
            else
            {
                AudioSettingsManager.PlayPlayerHurt();
                _hitFlinchTimer = 0.20f;
                _isDrawingBow = false;
                _bowDrawElapsed = 0f;
                CancelPendingMeleeSwing();
                _animDriver?.TriggerHitFlinch();
                if (setStatusLog)
                {
                    GameSessionState.Instance.SetStatus(LocalizationManager.Format("status.HIT", $"{taken:0}"));
                }
                CombatFeedbackManager.ShakeCamera(0.24f, 0.18f);
                if (CombatModel.LastHitWasUnparryable)
                {
                    CombatFeedbackManager.SpawnFloatingText(transform.position, LocalizationManager.Get("combat.unparryable"), AFUiTheme.TextDanger, 22f);
                }
                else
                {
                    CombatFeedbackManager.SpawnFloatingText(transform.position, $"-{taken:0}", AFUiTheme.TextDanger, 21f);
                }
            }
        }

        private void ApplyRemoteTransformAndAnimation()
        {
            if (NetworkHasInitialPose.Value)
            {
                Vector3 targetPos = NetworkPosition.Value;
                Quaternion targetRot = Quaternion.Euler(0f, NetworkYaw.Value, 0f);
                if (!_remotePoseInitialized || Vector3.SqrMagnitude(targetPos - transform.position) > 36f)
                {
                    transform.SetPositionAndRotation(targetPos, targetRot);
                    _remotePoseInitialized = true;
                }
                else
                {
                    float t = Mathf.Clamp01(18f * Time.deltaTime);
                    transform.position = Vector3.Lerp(transform.position, targetPos, t);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, t);
                }
            }

            byte flags = NetworkStateFlags.Value;
            bool isCharging = (flags & 1) != 0;
            bool isDrinking = (flags & 2) != 0;
            bool isDead = (flags & 4) != 0;

            if (_animDriver != null)
            {
                _animDriver.SetMovementSpeed(NetworkMoveSpeed.Value);
                _animDriver.SetParrying(NetworkIsParrying.Value);
                _animDriver.SetCharging(isCharging);
                _animDriver.SetDrinkingFlask(isDrinking);
                _animDriver.SetDead(isDead);
            }

            UpdateVisualTint(NetworkIsInvulnerable.Value, NetworkIsParrying.Value, isDrinking, false);
        }

        private void UpdateVisualTint(bool invuln, bool parrying, bool drinking, bool hitFlashing)
        {
            int state = hitFlashing ? 4 : (parrying ? 2 : (invuln ? 1 : (drinking ? 3 : 0)));
            if (state == _lastTintState || _bodyRenderers.Count == 0)
            {
                return;
            }
            _lastTintState = state;

            for (int i = 0; i < _bodyRenderers.Count; i++)
            {
                var r = _bodyRenderers[i];
                if (r == null) continue;

                Color target = _originalBodyColors[i];
                if (hitFlashing)
                {
                    target = Color.Lerp(target, new Color(1.0f, 0.24f, 0.24f), 0.82f);
                }
                else if (parrying)
                {
                    target = Color.Lerp(target, new Color(1.0f, 0.88f, 0.25f), 0.72f);
                }
                else if (invuln)
                {
                    target = Color.Lerp(target, new Color(0.4f, 0.95f, 1.0f), 0.72f);
                }
                else if (drinking)
                {
                    target = Color.Lerp(target, new Color(0.35f, 0.95f, 0.45f), 0.60f);
                }

                var mat = r.material;
                if (mat.HasProperty("_BaseColor"))
                {
                    mat.SetColor("_BaseColor", target);
                }
                mat.color = target;
            }
        }
    }
}

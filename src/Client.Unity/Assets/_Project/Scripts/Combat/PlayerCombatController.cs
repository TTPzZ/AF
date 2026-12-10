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
    [RequireComponent(typeof(CharacterController))]
    public class PlayerCombatController : NetworkBehaviour
    {
        [SerializeField] private float moveSpeed = 6.5f;
        [SerializeField] private float dodgeSpeed = 14.5f;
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
        private Vector2 _moveInput;
        private Vector3 _facingDirection = Vector3.forward;

        private readonly List<Renderer> _bodyRenderers = new List<Renderer>();
        private readonly List<Color> _originalBodyColors = new List<Color>();
        private Transform _swordVisualTransform;
        private Renderer _swordVisualRenderer;
        private Vector3 _baseSwordScale = Vector3.one;
        private int _lastTintState = -1;

        private bool _isBuildModeActive;
        private float _lastServerAttackTime = -10f;
        private float _lastServerParryTime = -10f;
        private float _lungeTimer;
        private float _lungeSpeed;

        public bool IsLocalControlActive => !IsSpawned || IsOwner;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _animDriver = GetComponent<PlayerAnimationDriver>();
            _buildModeController = FindFirstObjectByType<HomesteadBuildModeController>();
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
            if (GameSessionState.Instance != null)
            {
                GameSessionState.Instance.ProfileUpdated -= OnProfileUpdated;
                GameSessionState.Instance.ActiveWeaponChanged -= OnActiveWeaponChanged;
                GameSessionState.Instance.BuildModeChanged -= OnBuildModeChanged;
            }
            SceneManager.sceneLoaded -= OnSceneLoaded;
            EnableInputActions(false);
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
                NetworkHp.Value = CombatModel.CurrentHp;
                var cam = Camera.main != null ? Camera.main.GetComponent<TopDownCameraFollow>() : null;
                if (cam != null)
                {
                    cam.Target = transform;
                }
            }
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
                if (n == "Shield" || n == "WeaponSocket")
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
            if (inputActions == null) return;
            var map = inputActions.FindActionMap("Gameplay", false);
            if (map == null) return;

            _moveAction = map.FindAction("Move", false);
            _aimAction = map.FindAction("Aim", false);
            _attackAction = map.FindAction("Attack", false);
            _parryAction = map.FindAction("Parry", false);
            _dodgeAction = map.FindAction("Dodge", false);
            _interactAction = map.FindAction("Interact", false);
            _swapWeaponAction = map.FindAction("SwapWeapon", false);
            _useFlaskAction = map.FindAction("UseFlask", false);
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
            RefreshStatsFromSession(resetVitals: false);
        }

        private void OnActiveWeaponChanged()
        {
            RefreshStatsFromSession(resetVitals: false);
        }

        private void OnBuildModeChanged(bool active)
        {
            _isBuildModeActive = active;
        }

        public void RefreshStatsFromSession(bool resetVitals)
        {
            var stats = GameSessionState.Instance.GetEffectiveCombatStats();
            CombatModel.ConfigureStats(
                stats.MaxHp,
                stats.MaxStamina,
                stats.AttackBonus,
                stats.DefenseBonus,
                stats.AttackDamageMultiplier,
                stats.StaminaRegenMultiplier,
                resetVitals);

            var archetype = GameSessionState.Instance.GetActiveWeaponArchetype();
            CombatModel.SetWeaponArchetype(archetype);
            UpdateWeaponVisual(archetype);

            if (IsSpawned && IsOwner)
            {
                NetworkHp.Value = CombatModel.CurrentHp;
            }
        }

        private void UpdateWeaponVisual(WeaponArchetype archetype)
        {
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
                UpdateVisualTint(NetworkIsInvulnerable.Value, NetworkIsParrying.Value, false);
                return;
            }

            if (_lungeTimer > 0f)
            {
                _lungeTimer = Mathf.Max(0f, _lungeTimer - Time.deltaTime);
            }

            CombatModel.Tick(Time.deltaTime);
            HandlePostTickEvents();

            HandleInputs();
            TryExecuteBufferedAction();
            MoveCharacter();

            if (_animDriver != null)
            {
                float horizSpeed = _moveInput.magnitude * (CombatModel.IsInvulnerable ? dodgeSpeed : moveSpeed);
                if (CombatModel.IsInvulnerable && _moveInput.sqrMagnitude < 0.01f)
                {
                    horizSpeed = dodgeSpeed;
                }
                _animDriver.SetMovementSpeed(horizSpeed);
                _animDriver.SetParrying(CombatModel.IsParrying);
                _animDriver.SetCharging(CombatModel.IsCharging);
                _animDriver.SetDrinkingFlask(CombatModel.IsDrinkingFlask);
                _animDriver.SetDead(CombatModel.IsDead);
            }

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
            }

            UpdateVisualTint(CombatModel.IsInvulnerable, CombatModel.IsParrying, CombatModel.IsDrinkingFlask);
        }

        private void HandlePostTickEvents()
        {
            if (CombatModel.FlaskCompletedThisTick)
            {
                AudioSettingsManager.PlayFlaskDrink();
                CombatFeedbackManager.SpawnImpactBurst(transform.position + Vector3.up * 0.9f, new Color(0.32f, 0.95f, 0.48f), 1.5f, 0.3f);
                CombatFeedbackManager.SpawnFloatingText(
                    transform.position,
                    LocalizationManager.Format("combat.heal", $"{CombatMath.FlaskHealAmount:0}"),
                    AFUiTheme.TextSuccess,
                    22f);
                GameSessionState.Instance.SetStatus(
                    LocalizationManager.Format("status.FLASK_USED", $"{CombatMath.FlaskHealAmount:0}", CombatModel.FlaskCharges));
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

        private bool IsModalBlockingInput()
        {
            if (RpgMenuController.Instance != null && RpgMenuController.Instance.IsOpen) return true;
            if (FishingMinigameUI.Instance != null && (FishingMinigameUI.Instance.IsOpen || FishingMinigameUI.Instance.LastClosedFrame == Time.frameCount)) return true;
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
            if (IsModalBlockingInput())
            {
                _moveInput = Vector2.zero;
                CombatModel.CancelCharge();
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

            UpdateAimDirection();

            bool swapPressed = (_swapWeaponAction != null && _swapWeaponAction.WasPressedThisFrame())
                               || (Mouse.current != null && Mathf.Abs(Mouse.current.scroll.ReadValue().y) > 0.1f);
            if (swapPressed)
            {
                TriggerSwapWeapon();
            }

            if (_useFlaskAction != null && _useFlaskAction.WasPressedThisFrame())
            {
                TriggerFlask();
            }

            if (_dodgeAction != null && _dodgeAction.WasPressedThisFrame())
            {
                TriggerDodge();
            }

            if (_parryAction != null && _parryAction.WasPressedThisFrame())
            {
                TriggerParry();
            }

            bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (!IsBuildModeBlockingAttack() && !pointerOverUi && _attackAction != null)
            {
                var profile = CombatMath.GetWeaponProfile(CombatModel.ActiveArchetype);
                if (profile.SupportsCharge)
                {
                    if (_attackAction.WasPressedThisFrame())
                    {
                        if (!CombatModel.TryBeginCharge())
                        {
                            CombatModel.BufferAction(BufferedCombatAction.Attack);
                        }
                    }
                    else if (_attackAction.WasReleasedThisFrame() && CombatModel.IsCharging)
                    {
                        bool charged = CombatModel.IsChargeReady;
                        CombatModel.CancelCharge();
                        TriggerAttack(isCharged: charged);
                    }
                }
                else if (_attackAction.WasPressedThisFrame())
                {
                    TriggerAttack();
                }
            }

            if (_interactAction != null && _interactAction.WasPressedThisFrame())
            {
                TriggerInteract();
            }
        }

        private void UpdateAimDirection()
        {
            if (_aimAction != null && Camera.main != null)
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
                            transform.forward = _facingDirection;
                            return;
                        }
                    }
                }
                else if (aimVal.sqrMagnitude > 0.05f)
                {
                    _facingDirection = new Vector3(aimVal.x, 0f, aimVal.y).normalized;
                    transform.forward = _facingDirection;
                    return;
                }
            }

            if (_moveInput.sqrMagnitude > 0.01f)
            {
                _facingDirection = new Vector3(_moveInput.x, 0f, _moveInput.y).normalized;
                transform.forward = _facingDirection;
            }
        }

        private void MoveCharacter()
        {
            Vector3 moveDir = new Vector3(_moveInput.x, 0f, _moveInput.y);
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

            float speed = CombatModel.IsInvulnerable
                ? dodgeSpeed
                : (CombatModel.IsDrinkingFlask ? moveSpeed * 0.45f : (CombatModel.IsCharging ? moveSpeed * 0.55f : moveSpeed));

            Vector3 velocity = (CombatModel.IsInvulnerable && moveDir.sqrMagnitude < 0.01f ? _facingDirection : moveDir) * speed;
            if (_lungeTimer > 0f && !CombatModel.IsInvulnerable)
            {
                velocity += _facingDirection * _lungeSpeed;
            }
            else if (CombatModel.IsAttackLocked)
            {
                velocity *= 0.35f;
            }

            velocity.y = _cc.isGrounded ? -1f : -9.81f;
            _cc.Move(velocity * Time.deltaTime);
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
                _animDriver?.TriggerDodge();
                AudioSettingsManager.PlayDodgeWhoosh();
                CombatFeedbackManager.SpawnImpactBurst(transform.position + Vector3.up * 0.4f, new Color(0.95f, 0.92f, 0.45f, 0.5f), 1.0f, 0.16f);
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

        private bool ExecuteParryInternal()
        {
            return CombatModel.TryStartParry();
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
            BossTelegraphAI targetBoss = null;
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
            }

            if (!CombatModel.TryStartAttack(out float damage, targetIsStaggered, bossMaxHp, isCharged))
            {
                return false;
            }

            UpdateWeaponVisual(profile.Archetype);
            _animDriver?.TriggerAttack(CombatModel.LastAttackComboIndex, profile.Archetype, CombatModel.LastAttackWasCharged);

            if (profile.LungeSpeed > 0f)
            {
                _lungeSpeed = profile.LungeSpeed;
                _lungeTimer = 0.11f;
            }

            if (profile.Archetype == WeaponArchetype.RangedBowStaff)
            {
                AudioSettingsManager.PlayRangedShot();
                Vector3 spawnOrigin = transform.position + _facingDirection * 0.9f + Vector3.up * 0.85f;
                var activeWeapon = GameSessionState.Instance.GetActiveWeapon();
                bool isStaff = activeWeapon != null && activeWeapon.ItemId == "equip_arcane_staff";
                Color boltColor = isStaff ? new Color(0.65f, 0.35f, 1.0f) : new Color(0.35f, 0.92f, 1.0f);
                CombatProjectile.Spawn(
                    spawnOrigin,
                    _facingDirection,
                    profile.ProjectileSpeed,
                    damage,
                    fromPlayer: true,
                    color: boltColor,
                    scale: isStaff ? 0.42f : 0.30f,
                    hitRadius: 0.75f,
                    lifetime: 2.2f,
                    hasAuthority: true,
                    ownerPlayer: this);
                return true;
            }

            bool heavyVisual = profile.Archetype == WeaponArchetype.HeavyGreatsword || CombatModel.LastAttackWasCharged;
            Color slashCol = CombatModel.LastAttackWasRiposte
                ? new Color(1.0f, 0.86f, 0.22f, 0.85f)
                : (heavyVisual ? new Color(1.0f, 0.56f, 0.18f, 0.8f) : new Color(0.85f, 0.95f, 1.0f, 0.75f));

            CombatFeedbackManager.SpawnSlashArc(transform.position, _facingDirection, profile.Range, slashCol, heavyVisual);
            if (heavyVisual)
            {
                AudioSettingsManager.PlayHeavySwing();
            }
            else
            {
                AudioSettingsManager.PlaySwordSwing();
            }

            if (targetBoss != null && !targetBoss.Model.IsDefeated)
            {
                ApplyHitToBoss(targetBoss, damage, targetBoss.transform.position, CombatModel.LastAttackWasRiposte, CombatModel.LastAttackWasCharged);
            }

            return true;
        }

        private BossTelegraphAI FindMeleeTargetBoss(WeaponProfile profile)
        {
            float range = Mathf.Max(attackRange, profile.Range);
            Vector3 probeCenter = transform.position + _facingDirection * (range * 0.45f);
            var hits = Physics.OverlapSphere(probeCenter, range);
            float minDot = Mathf.Cos(profile.ArcDegrees * 0.5f * Mathf.Deg2Rad);

            for (int i = 0; i < hits.Length; i++)
            {
                var boss = hits[i].GetComponentInParent<BossTelegraphAI>();
                if (boss == null) continue;

                Vector3 toBoss = boss.transform.position - transform.position;
                toBoss.y = 0f;
                float dist = toBoss.magnitude;
                if (dist <= 2.4f)
                {
                    return boss;
                }

                if (dist > 0.01f && Vector3.Dot(_facingDirection, toBoss / dist) >= minDot)
                {
                    return boss;
                }
            }
            return null;
        }

        internal void NotifyRangedProjectileHitBoss(BossTelegraphAI boss, float damage, Vector3 hitPos)
        {
            if (boss == null || boss.Model.IsDefeated) return;
            ApplyHitToBoss(boss, damage, hitPos, isRiposte: false, isCharged: false);
        }

        private void ApplyHitToBoss(BossTelegraphAI boss, float damage, Vector3 hitPos, bool isRiposte, bool isCharged)
        {
            if (!IsSpawned || IsServer)
            {
                boss.ApplyPlayerHit(damage);
            }
            else if (boss.IsSpawned)
            {
                RequestAttackBossServerRpc(boss.NetworkObjectId, damage);
            }

            if (isRiposte)
            {
                AudioSettingsManager.PlayRiposteImpact();
                CombatFeedbackManager.TriggerHitstop(0.07f);
                CombatFeedbackManager.ShakeCamera(0.36f, 0.25f);
                CombatFeedbackManager.SpawnImpactBurst(hitPos + Vector3.up * 0.9f, new Color(1f, 0.85f, 0.2f), 2.1f, 0.30f);
                CombatFeedbackManager.SpawnFloatingText(
                    hitPos,
                    LocalizationManager.Format("combat.riposte", $"{damage:0}"),
                    AFUiTheme.TextGold,
                    26f);
            }
            else if (isCharged)
            {
                CombatFeedbackManager.TriggerHitstop(0.06f);
                CombatFeedbackManager.ShakeCamera(0.28f, 0.20f);
                CombatFeedbackManager.SpawnImpactBurst(hitPos + Vector3.up * 0.9f, new Color(1f, 0.58f, 0.15f), 1.7f, 0.24f);
                CombatFeedbackManager.SpawnFloatingText(
                    hitPos,
                    LocalizationManager.Format("combat.charged", $"{damage:0}"),
                    AFUiTheme.TextWarning,
                    24f);
            }
            else
            {
                CombatFeedbackManager.TriggerHitstop(0.04f);
                CombatFeedbackManager.ShakeCamera(0.12f, 0.10f);
                CombatFeedbackManager.SpawnImpactBurst(hitPos + Vector3.up * 0.9f, new Color(1f, 0.95f, 0.8f), 1.1f, 0.18f);
                CombatFeedbackManager.SpawnFloatingText(hitPos, $"-{damage:0}", AFUiTheme.TextPrimary, 20f);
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
                CombatFeedbackManager.TriggerHitstop(0.075f);
                CombatFeedbackManager.ShakeCamera(0.30f, 0.22f);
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
                }
            }

            if (closest != null)
            {
                closest.Interact(gameObject);
            }
        }

        public HitResolution ReceiveBossAttack(float rawDamage, BossTelegraphAI sourceBoss = null)
        {
            return ReceiveBossAttack(rawDamage, sourceBoss, isParryable: true);
        }

        public HitResolution ReceiveBossAttack(float rawDamage, BossTelegraphAI sourceBoss, bool isParryable)
        {
            var res = CombatModel.ReceiveIncomingHit(rawDamage, out float taken, isParryable);
            if (res == HitResolution.Parried)
            {
                if (!IsSpawned || IsServer)
                {
                    sourceBoss?.OnParriedByPlayer();
                }
                else if (IsOwner && sourceBoss != null && sourceBoss.IsSpawned)
                {
                    RequestBossParryStaggerServerRpc(sourceBoss.NetworkObjectId);
                }

                GameSessionState.Instance.SetStatus(LocalizationManager.Get("status.PARRIED"));
                AudioSettingsManager.PlayParryClang();
                CombatFeedbackManager.TriggerHitstop(0.075f);
                CombatFeedbackManager.ShakeCamera(0.30f, 0.22f);
                CombatFeedbackManager.SpawnShockwaveRing(transform.position + _facingDirection * 0.8f, new Color(1f, 0.85f, 0.2f), 2.2f, 0.25f);
                CombatFeedbackManager.SpawnFloatingText(transform.position, LocalizationManager.Get("combat.parry"), AFUiTheme.TextGold, 26f);
            }
            else if (res == HitResolution.Dodged)
            {
                GameSessionState.Instance.SetStatus(LocalizationManager.Get("status.DODGED"));
                CombatFeedbackManager.SpawnFloatingText(transform.position, LocalizationManager.Get("combat.dodged"), AFUiTheme.TextSuccess, 20f);
            }
            else if (res == HitResolution.Died)
            {
                CombatFeedbackManager.ShakeCamera(0.40f, 0.35f);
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
                GameSessionState.Instance.SetStatus(LocalizationManager.Format("status.HIT", $"{taken:0}"));
                AudioSettingsManager.PlayAlert();
                CombatFeedbackManager.ShakeCamera(0.22f, 0.18f);
                if (CombatModel.LastHitWasUnparryable)
                {
                    CombatFeedbackManager.SpawnFloatingText(transform.position, LocalizationManager.Get("combat.unparryable"), AFUiTheme.TextDanger, 22f);
                }
                else
                {
                    CombatFeedbackManager.SpawnFloatingText(transform.position, $"-{taken:0}", AFUiTheme.TextDanger, 21f);
                }
            }

            if (IsSpawned && IsOwner)
            {
                NetworkHp.Value = CombatModel.CurrentHp;
            }

            return res;
        }

        private void UpdateVisualTint(bool invuln, bool parrying, bool drinking)
        {
            int state = parrying ? 2 : (invuln ? 1 : (drinking ? 3 : 0));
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
                if (parrying)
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

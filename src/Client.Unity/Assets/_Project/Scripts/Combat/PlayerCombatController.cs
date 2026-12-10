using System.Collections.Generic;
using AF.Client.Core;
using AF.Client.Homestead;
using AF.Client.UI;
using AF.Shared.Math;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AF.Client.Combat
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerCombatController : NetworkBehaviour
    {
        [SerializeField] private float moveSpeed = 6.5f;
        [SerializeField] private float dodgeSpeed = 14f;
        [SerializeField] private float attackRange = 2.6f;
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
        private Vector2 _moveInput;
        private Vector3 _facingDirection = Vector3.forward;

        private readonly List<Renderer> _bodyRenderers = new List<Renderer>();
        private readonly List<Color> _originalBodyColors = new List<Color>();
        private int _lastTintState = -1;

        private bool _isBuildModeActive;
        private float _lastServerAttackTime = -10f;
        private float _lastServerParryTime = -10f;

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
            GameSessionState.Instance.BuildModeChanged += OnBuildModeChanged;
            EnableInputActions(true);
        }

        private void OnDisable()
        {
            if (GameSessionState.Instance != null)
            {
                GameSessionState.Instance.ProfileUpdated -= OnProfileUpdated;
                GameSessionState.Instance.BuildModeChanged -= OnBuildModeChanged;
            }
            EnableInputActions(false);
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

            var renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                string n = r.gameObject.name;
                if (n == "Sword" || n == "Shield" || n == "WeaponSocket")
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

            if (IsSpawned && IsOwner)
            {
                NetworkHp.Value = CombatModel.CurrentHp;
            }
        }

        private void Update()
        {
            if (!IsLocalControlActive)
            {
                UpdateVisualTint(NetworkIsInvulnerable.Value, NetworkIsParrying.Value);
                return;
            }

            CombatModel.Tick(Time.deltaTime);
            HandleInputs();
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
                _animDriver.SetDead(CombatModel.IsDead);
            }

            if (IsSpawned && IsOwner)
            {
                NetworkHp.Value = CombatModel.CurrentHp;
                NetworkIsInvulnerable.Value = CombatModel.IsInvulnerable;
                NetworkIsParrying.Value = CombatModel.IsParrying;
            }

            UpdateVisualTint(CombatModel.IsInvulnerable, CombatModel.IsParrying);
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

            if (_dodgeAction != null && _dodgeAction.WasPressedThisFrame())
            {
                TriggerDodge();
            }

            if (_parryAction != null && _parryAction.WasPressedThisFrame())
            {
                TriggerParry();
            }

            bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (!IsBuildModeBlockingAttack() && !pointerOverUi && _attackAction != null && _attackAction.WasPressedThisFrame())
            {
                TriggerAttack();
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

            float speed = CombatModel.IsInvulnerable ? dodgeSpeed : moveSpeed;
            Vector3 velocity = (CombatModel.IsInvulnerable && moveDir.sqrMagnitude < 0.01f ? _facingDirection : moveDir) * speed;
            velocity.y = _cc.isGrounded ? -1f : -9.81f;
            _cc.Move(velocity * Time.deltaTime);
        }

        public bool TriggerDodge()
        {
            bool started = CombatModel.TryStartDodge();
            if (started)
            {
                _animDriver?.TriggerDodge();
            }
            return started;
        }

        public bool TriggerParry()
        {
            return CombatModel.TryStartParry();
        }

        public bool TriggerAttack()
        {
            if (!CombatModel.TryStartAttack(out float damage))
            {
                return false;
            }

            _animDriver?.TriggerAttack();
            AudioSettingsManager.PlayClick();

            var hits = Physics.OverlapSphere(transform.position + _facingDirection * 1.2f, attackRange);
            for (int i = 0; i < hits.Length; i++)
            {
                var boss = hits[i].GetComponentInParent<BossTelegraphAI>();
                if (boss != null)
                {
                    if (!IsSpawned || IsServer)
                    {
                        boss.ApplyPlayerHit(damage);
                    }
                    else if (boss.IsSpawned)
                    {
                        RequestAttackBossServerRpc(boss.NetworkObjectId, damage);
                    }
                    break;
                }
            }

            return true;
        }

        [ServerRpc]
        private void RequestAttackBossServerRpc(ulong bossNetworkObjectId, float requestedDamage)
        {
            if (Time.time < _lastServerAttackTime + 0.25f)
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

            if (Vector3.Distance(transform.position, boss.transform.position) > attackRange + 3.5f)
            {
                return;
            }

            _lastServerAttackTime = Time.time;
            float clampedDamage = Mathf.Clamp(requestedDamage, 1f, 250f);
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

            if (Vector3.Distance(transform.position, boss.transform.position) <= 7.5f)
            {
                _lastServerParryTime = Time.time;
                boss.OnParriedByPlayer();
            }
        }

        [ClientRpc]
        public void ApplyBossHitClientRpc(float rawDamage, ulong bossNetworkObjectId, ClientRpcParams clientRpcParams = default)
        {
            if (!IsOwner) return;

            BossTelegraphAI sourceBoss = null;
            if (NetworkManager != null && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(bossNetworkObjectId, out var bossNetObj))
            {
                sourceBoss = bossNetObj.GetComponent<BossTelegraphAI>();
            }

            ReceiveBossAttack(rawDamage, sourceBoss);
        }

        [ClientRpc]
        public void NotifyRemoteBossHitOutcomeClientRpc(HitResolution resolution, ClientRpcParams clientRpcParams = default)
        {
            if (!IsOwner) return;

            if (resolution == HitResolution.Parried)
            {
                GameSessionState.Instance.SetStatus(LocalizationManager.Get("status.PARRIED"));
                AudioSettingsManager.PlayCraftSuccess();
            }
            else if (resolution == HitResolution.Dodged)
            {
                GameSessionState.Instance.SetStatus(LocalizationManager.Get("status.DODGED"));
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
            var res = CombatModel.ReceiveIncomingHit(rawDamage, out float taken);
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
                AudioSettingsManager.PlayCraftSuccess();
            }
            else if (res == HitResolution.Dodged)
            {
                GameSessionState.Instance.SetStatus(LocalizationManager.Get("status.DODGED"));
            }
            else if (res == HitResolution.Died)
            {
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
            }

            if (IsSpawned && IsOwner)
            {
                NetworkHp.Value = CombatModel.CurrentHp;
            }

            return res;
        }

        private void UpdateVisualTint(bool invuln, bool parrying)
        {
            int state = parrying ? 2 : (invuln ? 1 : 0);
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
                    target = Color.Lerp(target, new Color(0.2f, 0.95f, 1f), 0.72f);
                }
                else if (invuln)
                {
                    target = Color.Lerp(target, new Color(1f, 0.95f, 0.3f), 0.72f);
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

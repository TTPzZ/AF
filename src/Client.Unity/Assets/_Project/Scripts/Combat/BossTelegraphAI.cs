using System.Collections.Generic;
using AF.Client.Core;
using AF.Client.UI;
using Unity.Netcode;
using UnityEngine;

namespace AF.Client.Combat
{
    public class BossTelegraphAI : NetworkBehaviour
    {
        [SerializeField] private float bossMaxHp = 250f;
        [SerializeField] private float aggroRange = 16f;
        [SerializeField] private float attackRadius = 4.5f;
        [SerializeField] private float slamRadius = 5.4f;
        [SerializeField] private float moveSpeed = 3.5f;
        [SerializeField] private float chargeDashSpeed = 16.5f;
        [SerializeField] private Transform telegraphRingTransform;

        public NetworkVariable<int> NetworkPhase = new NetworkVariable<int>(
            (int)BossPhase.Idle,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public NetworkVariable<float> NetworkHp = new NetworkVariable<float>(
            250f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public NetworkVariable<float> NetworkMaxHp = new NetworkVariable<float>(
            250f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public NetworkVariable<int> NetworkAttackKind = new NetworkVariable<int>(
            (int)BossAttackKind.MeleeCombo,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public NetworkVariable<bool> NetworkIsPhaseTwo = new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public NetworkVariable<float> NetworkPhaseProgress = new NetworkVariable<float>(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public BossStateModel Model { get; private set; }

        private BossAnimationDriver _animDriver;
        private BossPhase _lastCuePhase = (BossPhase)(-1);
        private bool _parryCueFiredThisTelegraph;
        private bool _unparryableCueFiredThisTelegraph;
        private bool _lootGranted;
        private Vector3 _dashDirection = Vector3.forward;
        private bool _dashHitDealt;
        private float _spiralAngleOffset;
        private int _comboSwingCount;
        private float _dashAfterimageTimer;

        private void Awake()
        {
            Model = new BossStateModel(bossMaxHp)
            {
                EnableAdvancedMoveset = true
            };
            Model.ResetBoss();

            _animDriver = GetComponent<BossAnimationDriver>();
            if (_animDriver == null)
            {
                _animDriver = gameObject.AddComponent<BossAnimationDriver>();
            }

            // Dark Souls pure-animation telegraph: permanently disable arcade floor TelegraphRing
            if (telegraphRingTransform == null)
            {
                telegraphRingTransform = transform.Find("TelegraphRing");
            }
            if (telegraphRingTransform != null)
            {
                telegraphRingTransform.gameObject.SetActive(false);
            }
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (IsServer)
            {
                NetworkMaxHp.Value = Model.MaxHp;
                NetworkHp.Value = Model.CurrentHp;
                NetworkPhase.Value = (int)Model.Phase;
                NetworkAttackKind.Value = (int)Model.CurrentAttackKind;
                NetworkIsPhaseTwo.Value = Model.HasEnteredPhaseTwo;
                NetworkPhaseProgress.Value = Model.PhaseProgress;
            }
        }

        private void Update()
        {
            if (CombatFeedbackManager.IsHitstopActive)
            {
                return;
            }

            bool runSimulation = !IsSpawned || IsServer;
            if (runSimulation && !Model.IsDefeated)
            {
                var target = FindClosestPlayer();
                bool inAttackRange = false;
                float targetDist = 999f;

                if (target != null)
                {
                    Vector3 toTarget = target.transform.position - transform.position;
                    toTarget.y = 0f;
                    targetDist = toTarget.magnitude;

                    if (targetDist <= aggroRange && Model.Phase == BossPhase.Idle)
                    {
                        float spd = moveSpeed * Model.SpeedMultiplier;
                        if (targetDist > attackRadius * 0.7f && toTarget.sqrMagnitude > 0.01f)
                        {
                            Vector3 dir = toTarget / targetDist;
                            transform.position += dir * (spd * Time.deltaTime);
                            transform.forward = Vector3.RotateTowards(transform.forward, dir, 7f * Time.deltaTime, 0f);
                        }
                    }
                    else if (Model.Phase == BossPhase.Telegraph && toTarget.sqrMagnitude > 0.01f)
                    {
                        _dashDirection = toTarget.normalized;
                        transform.forward = Vector3.RotateTowards(transform.forward, _dashDirection, 10f * Time.deltaTime, 0f);
                    }

                    inAttackRange = targetDist <= attackRadius;
                }

                if (Model.Phase == BossPhase.Attack && Model.CurrentAttackKind == BossAttackKind.ChargeDash)
                {
                    transform.position += _dashDirection * (chargeDashSpeed * Model.SpeedMultiplier * Time.deltaTime);
                    _dashAfterimageTimer -= Time.deltaTime;
                    if (_dashAfterimageTimer <= 0f)
                    {
                        _dashAfterimageTimer = 0.07f;
                        CombatFeedbackManager.SpawnDashAfterimage(
                            transform.position,
                            transform.rotation,
                            new Color(0.95f, 0.45f, 0.15f, 0.50f),
                            0.22f);
                    }
                    if (!_dashHitDealt && target != null && Vector3.Distance(transform.position, target.transform.position) <= 2.9f)
                    {
                        _dashHitDealt = true;
                        DeliverHitToPlayersInRadius(2.9f, Model.CurrentAttackDamage, isParryable: true);
                    }
                }

                var tick = Model.Tick(Time.deltaTime, inAttackRange, targetDist);
                if (tick.PhaseChanged)
                {
                    if (tick.NewPhase == BossPhase.Telegraph)
                    {
                        _parryCueFiredThisTelegraph = false;
                        _unparryableCueFiredThisTelegraph = false;
                    }
                    else if (tick.NewPhase == BossPhase.Attack)
                    {
                        _dashHitDealt = false;
                        _dashAfterimageTimer = 0f;
                    }
                }

                if (tick.PhaseTwoTriggered)
                {
                    if (IsSpawned && IsServer)
                    {
                        NotifyPhaseTwoClientRpc();
                    }
                    else
                    {
                        PlayPhaseTwoFeedback();
                    }
                }

                if (tick.AttackHitTriggered)
                {
                    ExecuteBossAttack(tick.AttackKind);
                }

                if (IsSpawned && IsServer)
                {
                    NetworkPhase.Value = (int)Model.Phase;
                    NetworkHp.Value = Model.CurrentHp;
                    NetworkAttackKind.Value = (int)Model.CurrentAttackKind;
                    NetworkIsPhaseTwo.Value = Model.HasEnteredPhaseTwo;
                    NetworkPhaseProgress.Value = Model.PhaseProgress;
                }
            }

            BossPhase displayPhase = (IsSpawned && !IsServer)
                ? (BossPhase)NetworkPhase.Value
                : Model.Phase;
            BossAttackKind displayKind = (IsSpawned && !IsServer)
                ? (BossAttackKind)NetworkAttackKind.Value
                : Model.CurrentAttackKind;
            bool displayPhaseTwo = (IsSpawned && !IsServer)
                ? NetworkIsPhaseTwo.Value
                : Model.HasEnteredPhaseTwo;
            float displayProgress = (IsSpawned && !IsServer)
                ? NetworkPhaseProgress.Value
                : Model.PhaseProgress;

            UpdateAnimationAndTelegraphCues(displayPhase, displayKind, displayProgress, displayPhaseTwo);
        }

        private PlayerCombatController FindClosestPlayer()
        {
            var players = FindObjectsByType<PlayerCombatController>(FindObjectsSortMode.None);
            PlayerCombatController best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < players.Length; i++)
            {
                var p = players[i];
                if (p == null) continue;
                bool isDead = (p.IsSpawned && !p.IsOwner) ? p.NetworkHp.Value <= 0f : p.CombatModel.IsDead;
                if (isDead) continue;

                float d = Vector3.Distance(transform.position, p.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = p;
                }
            }
            return best;
        }

        private void ExecuteBossAttack(BossAttackKind kind)
        {
            float dmg = Model.CurrentAttackDamage;
            switch (kind)
            {
                case BossAttackKind.MeleeCombo:
                    AudioSettingsManager.PlayHeavySwing();
                    _comboSwingCount++;
                    CombatFeedbackManager.SpawnSlashArc(
                        transform.position,
                        transform.forward,
                        attackRadius,
                        new Color(1f, 0.72f, 0.14f, 0.90f),
                        heavy: true,
                        reverseSweep: (_comboSwingCount % 2) == 0);
                    DeliverHitToPlayersInRadius(attackRadius, dmg, isParryable: true);
                    break;

                case BossAttackKind.ChargeDash:
                    AudioSettingsManager.PlayHeavySwing();
                    if (!_dashHitDealt)
                    {
                        DeliverHitToPlayersInRadius(3.1f, dmg, isParryable: true);
                        _dashHitDealt = true;
                    }
                    break;

                case BossAttackKind.GroundSlamAoE:
                    AudioSettingsManager.PlayBossSlam();
                    CombatFeedbackManager.ShakeCamera(0.38f, 0.28f);
                    CombatFeedbackManager.SpawnShockwaveRing(transform.position, new Color(0.96f, 0.14f, 0.16f, 0.85f), slamRadius, 0.38f);
                    CombatFeedbackManager.SpawnSparkBurst(transform.position + Vector3.up * 0.25f, Vector3.up, new Color(1f, 0.28f, 0.14f), 14, 11f, 0.35f);
                    DeliverHitToPlayersInRadius(slamRadius, dmg, isParryable: false);
                    break;

                case BossAttackKind.BulletBarrage:
                    int count = Model.HasEnteredPhaseTwo ? 14 : 8;
                    float orbSpeed = Model.HasEnteredPhaseTwo ? 12.5f : 10.0f;
                    float baseAngle = _spiralAngleOffset;
                    _spiralAngleOffset += Model.HasEnteredPhaseTwo ? 25f : 18f;

                    if (IsSpawned && IsServer)
                    {
                        SpawnBossBarrageClientRpc(transform.position, count, orbSpeed, dmg, baseAngle);
                    }
                    else
                    {
                        SpawnBossBarrageLocal(transform.position, count, orbSpeed, dmg, baseAngle);
                    }
                    break;
            }
        }

        private void DeliverHitToPlayersInRadius(float radius, float damage, bool isParryable)
        {
            var players = FindObjectsByType<PlayerCombatController>(FindObjectsSortMode.None);
            for (int i = 0; i < players.Length; i++)
            {
                var player = players[i];
                if (player == null) continue;
                float d = Vector3.Distance(transform.position, player.transform.position);
                if (d > radius) continue;

                if (!IsSpawned || !player.IsSpawned || player.IsOwner)
                {
                    player.ReceiveBossAttack(damage, this, isParryable);
                }
                else
                {
                    var targetParams = new ClientRpcParams
                    {
                        Send = new ClientRpcSendParams
                        {
                            TargetClientIds = new[] { player.OwnerClientId }
                        }
                    };

                    if (player.NetworkIsInvulnerable.Value)
                    {
                        player.NotifyRemoteBossHitOutcomeClientRpc(HitResolution.Dodged, targetParams);
                    }
                    else if (player.NetworkIsParrying.Value && isParryable)
                    {
                        OnParriedByPlayer();
                        player.NotifyRemoteBossHitOutcomeClientRpc(HitResolution.Parried, targetParams);
                    }
                    else
                    {
                        player.ApplyBossHitClientRpc(damage, isParryable, NetworkObjectId, targetParams);
                    }
                }
            }
        }

        [ClientRpc]
        private void SpawnBossBarrageClientRpc(Vector3 origin, int count, float speed, float damage, float startAngleDeg)
        {
            SpawnBossBarrageLocal(origin, count, speed, damage, startAngleDeg);
        }

        private void SpawnBossBarrageLocal(Vector3 origin, int count, float speed, float damage, float startAngleDeg)
        {
            AudioSettingsManager.PlayRangedShot();
            bool authority = !IsSpawned || IsServer;
            Vector3 spawnCenter = origin + Vector3.up * 0.9f;
            Color orbCol = Model.HasEnteredPhaseTwo
                ? new Color(1.0f, 0.12f, 0.45f)
                : new Color(0.88f, 0.22f, 0.85f);

            for (int i = 0; i < count; i++)
            {
                float angle = startAngleDeg + (360f / count) * i;
                float rad = angle * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                CombatProjectile.Spawn(
                    spawnCenter + dir * 1.1f,
                    dir,
                    speed,
                    damage,
                    fromPlayer: false,
                    color: orbCol,
                    scale: 0.44f,
                    hitRadius: 0.65f,
                    lifetime: 2.8f,
                    hasAuthority: authority,
                    ownerPlayer: null,
                    sourceBoss: this);
            }
        }

        [ClientRpc]
        private void NotifyPhaseTwoClientRpc()
        {
            PlayPhaseTwoFeedback();
        }

        private void PlayPhaseTwoFeedback()
        {
            AudioSettingsManager.PlayBossRoar();
            CombatFeedbackManager.ShakeCamera(0.48f, 0.38f);
            CombatFeedbackManager.PulseCameraZoom(-1.6f, 0.35f);
            CombatFeedbackManager.SpawnShockwaveRing(transform.position, new Color(0.95f, 0.10f, 0.20f, 0.9f), 6.8f, 0.42f);
            CombatFeedbackManager.SpawnSparkBurst(transform.position + Vector3.up * 1.4f, Vector3.up, new Color(1f, 0.15f, 0.25f), 18, 12f, 0.40f);
            string msg = LocalizationManager.Get("status.BOSS_PHASE2");
            GameSessionState.Instance.SetStatus(msg);
            GameSessionState.Instance.PushToast(msg);
        }

        public void OnParriedByPlayer()
        {
            Model.ApplyParryStaggerWithSkillBonus(25f);
            if (IsSpawned && IsServer)
            {
                NetworkPhase.Value = (int)Model.Phase;
                NetworkHp.Value = Model.CurrentHp;
                NetworkIsPhaseTwo.Value = Model.HasEnteredPhaseTwo;
                NetworkPhaseProgress.Value = 0f;
            }
            _animDriver?.TriggerParryRecoil();
            CombatFeedbackManager.SpawnSparkBurst(
                _animDriver != null ? _animDriver.WeaponTipWorldPosition : transform.position + Vector3.up * 1.0f,
                -transform.forward,
                new Color(1f, 0.88f, 0.25f),
                16,
                11f,
                0.32f);
            CombatFeedbackManager.SpawnImpactBurst(transform.position + Vector3.up * 1.0f, new Color(1f, 0.85f, 0.2f), 2.1f, 0.28f);
            CheckBossDefeatedRewards();
        }

        public void ApplyPlayerHit(float damage)
        {
            if (Model.IsDefeated) return;
            Model.TakeDamage(damage);
            if (IsSpawned && IsServer)
            {
                NetworkPhase.Value = (int)Model.Phase;
                NetworkHp.Value = Model.CurrentHp;
                NetworkIsPhaseTwo.Value = Model.HasEnteredPhaseTwo;
            }
            _animDriver?.TriggerHitFlash();
            CheckBossDefeatedRewards();
        }

        private void CheckBossDefeatedRewards()
        {
            if (!Model.IsDefeated || _lootGranted) return;
            _lootGranted = true;
            if (IsSpawned && IsServer)
            {
                GrantBossRewardsClientRpc();
            }
            else
            {
                GrantLocalBossRewards();
            }
        }

        [ClientRpc]
        private void GrantBossRewardsClientRpc()
        {
            GrantLocalBossRewards();
        }

        private static void GrantLocalBossRewards()
        {
            GameSessionState.Instance.AddTripLoot("drop_beast_fang", 1);
            GameSessionState.Instance.AddTripLoot("drop_boss_core", 1);
            string msg = LocalizationManager.Get("status.BOSS_DEFEATED");
            GameSessionState.Instance.SetStatus(msg);
            GameSessionState.Instance.PushToast(msg);
            AudioSettingsManager.PlayCraftSuccess();
        }

        private void UpdateAnimationAndTelegraphCues(BossPhase phase, BossAttackKind kind, float progress, bool isPhaseTwo)
        {
            if (telegraphRingTransform != null && telegraphRingTransform.gameObject.activeSelf)
            {
                telegraphRingTransform.gameObject.SetActive(false);
            }

            if (phase != _lastCuePhase)
            {
                _lastCuePhase = phase;
                if (phase != BossPhase.Telegraph)
                {
                    _parryCueFiredThisTelegraph = false;
                    _unparryableCueFiredThisTelegraph = false;
                }
            }

            if (phase == BossPhase.Telegraph)
            {
                bool parryable = kind == BossAttackKind.MeleeCombo || kind == BossAttackKind.ChargeDash;
                if (parryable && !_parryCueFiredThisTelegraph && progress >= 0.72f)
                {
                    _parryCueFiredThisTelegraph = true;
                    AudioSettingsManager.PlayParryCueGlint();
                    Vector3 glintPos = _animDriver != null ? _animDriver.WeaponTipWorldPosition : transform.position + Vector3.up * 1.4f;
                    CombatFeedbackManager.SpawnGlintFlash(glintPos, new Color(1.0f, 0.88f, 0.16f), 1.8f, 0.22f);
                    if (_animDriver != null)
                    {
                        CombatFeedbackManager.SpawnGlintFlash(_animDriver.HeadWorldPosition, new Color(1.0f, 0.92f, 0.30f), 1.0f, 0.18f);
                    }
                }
                else if (!parryable && !_unparryableCueFiredThisTelegraph && progress >= 0.18f)
                {
                    _unparryableCueFiredThisTelegraph = true;
                    AudioSettingsManager.PlayUnparryableCue();
                    Vector3 warnPos = _animDriver != null ? _animDriver.WeaponTipWorldPosition : transform.position + Vector3.up * 2.1f;
                    CombatFeedbackManager.SpawnGlintFlash(warnPos, new Color(1.0f, 0.12f, 0.22f), 2.1f, 0.28f);
                }
            }

            _animDriver?.SetBossState(phase, kind, progress, isPhaseTwo, (_comboSwingCount % 2) == 1);
        }
    }
}

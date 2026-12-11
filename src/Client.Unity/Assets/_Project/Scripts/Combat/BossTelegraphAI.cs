using System.Collections;
using AF.Client.Core;
using AF.Shared.Math;
using Unity.Netcode;
using UnityEngine;

namespace AF.Client.Combat
{
    public class BossTelegraphAI : NetworkBehaviour
    {
        [SerializeField] private float bossMaxHp = 250f;
        [SerializeField] private float aggroRange = 20f;
        [SerializeField] private float attackRadius = 4.6f;
        [SerializeField] private float slamRadius = 5.4f;
        [SerializeField] private float moveSpeed = 4.6f;
        [SerializeField] private float chargeDashSpeed = 17.5f;
        [SerializeField] private float meleeLungeSpeed = 11.5f;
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

        public NetworkVariable<bool> NetworkIsDelayedFinisher = new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public NetworkVariable<bool> NetworkHasInitialPose = new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public NetworkVariable<Vector3> NetworkPosition = new NetworkVariable<Vector3>(
            Vector3.zero,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public NetworkVariable<float> NetworkYaw = new NetworkVariable<float>(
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
        private Vector3 _leapStartPos;
        private Vector3 _leapTargetPos;
        private bool _leapLandImpactDone;
        private float _meleeLungeTimer;
        private float _spiralAngleOffset;
        private int _comboSwingCount;
        private float _dashAfterimageTimer;
        private Vector3 _spawnPosition;
        private bool _spawnRecorded;
        private Coroutine _barrageCoroutine;
        private float _baseEncounterMaxHp;
        private int _scaledPlayerCount = 1;

        private void Awake()
        {
            if (!_spawnRecorded)
            {
                _spawnPosition = transform.position;
                _spawnRecorded = true;
            }

            _baseEncounterMaxHp = bossMaxHp;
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

            if (GetComponent<BossOverheadNameplate>() == null)
            {
                gameObject.AddComponent<BossOverheadNameplate>();
            }
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (IsServer)
            {
                ApplyCoopHpScalingIfNeeded(pushToast: false);
                SyncNetworkVariables();
            }
            else if (NetworkHasInitialPose.Value)
            {
                transform.SetPositionAndRotation(NetworkPosition.Value, Quaternion.Euler(0f, NetworkYaw.Value, 0f));
            }
        }

        private static int GetCoopPlayerCount()
        {
            var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsListening && nm.ConnectedClientsIds != null)
            {
                return Mathf.Clamp(nm.ConnectedClientsIds.Count, 1, 4);
            }
            return 1;
        }

        private void ApplyCoopHpScalingIfNeeded(bool pushToast)
        {
            if (_baseEncounterMaxHp <= 0f) _baseEncounterMaxHp = Model != null ? Model.MaxHp : bossMaxHp;
            int count = GetCoopPlayerCount();
            if (count <= _scaledPlayerCount) return;

            _scaledPlayerCount = count;
            float scaledHp = CombatMath.ComputeCoopBossMaxHp(_baseEncounterMaxHp, count);
            Model.ScaleMaxHpKeepingRatio(scaledHp);
            bossMaxHp = scaledHp;
            SyncNetworkVariables();

            if (pushToast)
            {
                string msg = LocalizationManager.Format("status.COOP_BOSS_SCALED", count, $"{scaledHp:0}");
                GameSessionState.Instance.SetStatus(msg);
                GameSessionState.Instance.PushToast(msg);
            }
        }

        private void SyncNetworkVariables()
        {
            if (!IsSpawned || !IsServer) return;
            NetworkMaxHp.Value = Model.MaxHp;
            NetworkHp.Value = Model.CurrentHp;
            NetworkPhase.Value = (int)Model.Phase;
            NetworkAttackKind.Value = (int)Model.CurrentAttackKind;
            NetworkIsPhaseTwo.Value = Model.HasEnteredPhaseTwo;
            NetworkPhaseProgress.Value = Model.PhaseProgress;
            NetworkIsDelayedFinisher.Value = Model.IsCurrentStrikeDelayedFinisher;
            NetworkPosition.Value = transform.position;
            NetworkYaw.Value = transform.eulerAngles.y;
            NetworkHasInitialPose.Value = true;
        }

        public void ResetEncounter(bool nightmareMode)
        {
            if (_barrageCoroutine != null)
            {
                StopCoroutine(_barrageCoroutine);
                _barrageCoroutine = null;
            }

            _baseEncounterMaxHp = nightmareMode ? 1350f : 950f;
            _scaledPlayerCount = GetCoopPlayerCount();
            float targetHp = CombatMath.ComputeCoopBossMaxHp(_baseEncounterMaxHp, _scaledPlayerCount);
            bossMaxHp = targetHp;
            Model.ConfigureEncounter(targetHp, nightmareMode);
            _lootGranted = false;
            _parryCueFiredThisTelegraph = false;
            _unparryableCueFiredThisTelegraph = false;
            _dashHitDealt = false;
            _leapLandImpactDone = false;
            _meleeLungeTimer = 0f;

            if (_spawnRecorded)
            {
                transform.position = _spawnPosition;
            }

            if (IsSpawned && IsServer)
            {
                SyncNetworkVariables();
            }

            string modeLabel = LocalizationManager.Get(nightmareMode ? "ui.difficulty_nightmare" : "ui.difficulty_hardcore");
            string msg = LocalizationManager.Format("status.BOSS_RESET_DIFFICULTY", modeLabel, $"{targetHp:0}");
            GameSessionState.Instance.SetStatus(msg);
            GameSessionState.Instance.PushToast(msg);
            AudioSettingsManager.PlayBossRoar();
            CombatFeedbackManager.ShakeCamera(0.30f, 0.25f);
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
                if (IsSpawned && IsServer)
                {
                    ApplyCoopHpScalingIfNeeded(pushToast: true);
                }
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
                        if (targetDist > attackRadius * 0.65f && toTarget.sqrMagnitude > 0.01f)
                        {
                            Vector3 dir = toTarget / targetDist;
                            transform.position += dir * (spd * Time.deltaTime);
                            transform.forward = Vector3.RotateTowards(transform.forward, dir, 8f * Time.deltaTime, 0f);
                        }
                    }
                    else if (Model.Phase == BossPhase.Telegraph && toTarget.sqrMagnitude > 0.01f)
                    {
                        _dashDirection = toTarget.normalized;
                        float trackSpeed = Model.IsCurrentStrikeDelayedFinisher ? 5.5f : 11f;
                        transform.forward = Vector3.RotateTowards(transform.forward, _dashDirection, trackSpeed * Time.deltaTime, 0f);
                    }

                    inAttackRange = targetDist <= attackRadius;
                }

                if (_meleeLungeTimer > 0f)
                {
                    _meleeLungeTimer = Mathf.Max(0f, _meleeLungeTimer - Time.deltaTime);
                    transform.position += transform.forward * (meleeLungeSpeed * Model.SpeedMultiplier * Time.deltaTime);
                }

                if (Model.Phase == BossPhase.Attack && Model.CurrentAttackKind == BossAttackKind.ChargeDash)
                {
                    transform.position += _dashDirection * (chargeDashSpeed * Model.SpeedMultiplier * Time.deltaTime);
                    _dashAfterimageTimer -= Time.deltaTime;
                    if (_dashAfterimageTimer <= 0f)
                    {
                        _dashAfterimageTimer = 0.065f;
                        CombatFeedbackManager.SpawnDashAfterimage(
                            transform.position,
                            transform.rotation,
                            new Color(0.95f, 0.45f, 0.15f, 0.50f),
                            0.22f);
                    }
                    if (!_dashHitDealt && target != null && Vector3.Distance(transform.position, target.transform.position) <= 3.0f)
                    {
                        _dashHitDealt = true;
                        DeliverHitToPlayersInRadius(3.0f, Model.CurrentAttackDamage, isParryable: true);
                    }
                }
                else if (Model.Phase == BossPhase.Attack && Model.CurrentAttackKind == BossAttackKind.LeapSlam)
                {
                    float leapT = Mathf.Clamp01(Model.PhaseProgress / 0.88f);
                    Vector3 xz = Vector3.Lerp(_leapStartPos, _leapTargetPos, leapT);
                    xz.y = transform.position.y;
                    transform.position = xz;

                    if (!_leapLandImpactDone && Model.PhaseProgress >= 0.86f)
                    {
                        _leapLandImpactDone = true;
                        AudioSettingsManager.PlayBossSlam();
                        CombatFeedbackManager.ShakeCamera(0.45f, 0.32f);
                        CombatFeedbackManager.SpawnShockwaveRing(transform.position, new Color(1.0f, 0.16f, 0.14f, 0.90f), slamRadius, 0.40f);
                        CombatFeedbackManager.SpawnSparkBurst(transform.position + Vector3.up * 0.25f, Vector3.up, new Color(1f, 0.28f, 0.14f), 16, 12f, 0.36f);
                        DeliverHitToPlayersInRadius(slamRadius, Model.CurrentAttackDamage, isParryable: false);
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
                    ExecuteBossAttack(tick.AttackKind, target);
                }

                if (IsSpawned && IsServer)
                {
                    SyncNetworkVariables();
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
            bool displayDelayed = (IsSpawned && !IsServer)
                ? NetworkIsDelayedFinisher.Value
                : Model.IsCurrentStrikeDelayedFinisher;

            if (IsSpawned && !IsServer && NetworkHasInitialPose.Value)
            {
                Vector3 targetPos = NetworkPosition.Value;
                Quaternion targetRot = Quaternion.Euler(0f, NetworkYaw.Value, 0f);
                if (Vector3.SqrMagnitude(targetPos - transform.position) > 64f)
                {
                    transform.SetPositionAndRotation(targetPos, targetRot);
                }
                else
                {
                    float t = Mathf.Clamp01(16f * Time.deltaTime);
                    transform.position = Vector3.Lerp(transform.position, targetPos, t);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, t);
                }
            }

            UpdateAnimationAndTelegraphCues(displayPhase, displayKind, displayProgress, displayPhaseTwo, displayDelayed);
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

        private void ExecuteBossAttack(BossAttackKind kind, PlayerCombatController target)
        {
            float dmg = Model.CurrentAttackDamage;
            switch (kind)
            {
                case BossAttackKind.MeleeCombo:
                    AudioSettingsManager.PlayHeavySwing();
                    _meleeLungeTimer = Model.IsCurrentStrikeDelayedFinisher ? 0.22f : 0.16f;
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

                case BossAttackKind.LeapSlam:
                    _leapStartPos = transform.position;
                    _leapLandImpactDone = false;
                    if (target != null)
                    {
                        Vector3 delta = target.transform.position - transform.position;
                        delta.y = 0f;
                        _leapTargetPos = transform.position + Vector3.ClampMagnitude(delta, 16f);
                        _leapTargetPos.y = transform.position.y;
                    }
                    else
                    {
                        _leapTargetPos = transform.position + transform.forward * 8f;
                    }
                    break;

                case BossAttackKind.BulletBarrage:
                    if (_barrageCoroutine != null)
                    {
                        StopCoroutine(_barrageCoroutine);
                    }
                    _barrageCoroutine = StartCoroutine(FireBulletBarrageWavesCoroutine(dmg));
                    break;
            }
        }

        private IEnumerator FireBulletBarrageWavesCoroutine(float dmg)
        {
            bool phaseTwo = Model.HasEnteredPhaseTwo;
            if (!phaseTwo)
            {
                // Phase 1 Wave 1: Aimed 5-orb fan directly toward closest player
                var target = FindClosestPlayer();
                Vector3 aimDir = target != null ? (target.transform.position - transform.position) : transform.forward;
                aimDir.y = 0f;
                if (aimDir.sqrMagnitude < 0.01f) aimDir = transform.forward;
                aimDir.Normalize();

                FireFanWave(transform.position, aimDir, 5, 52f, 13.5f, dmg);
                yield return new WaitForSeconds(0.36f);

                if (Model.IsDefeated || Model.Phase == BossPhase.Staggered)
                {
                    _barrageCoroutine = null;
                    yield break;
                }

                // Phase 1 Wave 2: 10-orb radial ring
                FireRadialWave(transform.position, 10, 11.5f, dmg, _spiralAngleOffset);
                _spiralAngleOffset += 18f;
            }
            else
            {
                // Phase 2: 3 rapid rotating spiral waves!
                int[] counts = { 10, 12, 14 };
                float orbSpeed = Model.IsNightmareMode ? 16.0f : 14.5f;
                for (int w = 0; w < counts.Length; w++)
                {
                    if (Model.IsDefeated || Model.Phase == BossPhase.Staggered)
                    {
                        _barrageCoroutine = null;
                        yield break;
                    }

                    FireRadialWave(transform.position, counts[w], orbSpeed, dmg, _spiralAngleOffset);
                    _spiralAngleOffset += 20f;
                    if (w < counts.Length - 1)
                    {
                        yield return new WaitForSeconds(0.25f);
                    }
                }
            }

            _barrageCoroutine = null;
        }

        private void FireFanWave(Vector3 origin, Vector3 forward, int count, float spreadDeg, float speed, float damage)
        {
            if (IsSpawned && IsServer)
            {
                SpawnBossFanClientRpc(origin, forward, count, spreadDeg, speed, damage);
            }
            else
            {
                SpawnBossFanLocal(origin, forward, count, spreadDeg, speed, damage);
            }
        }

        private void FireRadialWave(Vector3 origin, int count, float speed, float damage, float startAngleDeg)
        {
            if (IsSpawned && IsServer)
            {
                SpawnBossBarrageClientRpc(origin, count, speed, damage, startAngleDeg);
            }
            else
            {
                SpawnBossBarrageLocal(origin, count, speed, damage, startAngleDeg);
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
        private void SpawnBossFanClientRpc(Vector3 origin, Vector3 forward, int count, float spreadDeg, float speed, float damage)
        {
            SpawnBossFanLocal(origin, forward, count, spreadDeg, speed, damage);
        }

        private void SpawnBossFanLocal(Vector3 origin, Vector3 forward, int count, float spreadDeg, float speed, float damage)
        {
            AudioSettingsManager.PlayRangedShot();
            bool authority = !IsSpawned || IsServer;
            Vector3 spawnCenter = origin + Vector3.up * 0.9f;
            float baseYaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            Color orbCol = new Color(0.95f, 0.25f, 0.80f);

            for (int i = 0; i < count; i++)
            {
                float t = count > 1 ? ((float)i / (count - 1) - 0.5f) : 0f;
                float angleRad = (baseYaw + t * spreadDeg) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(angleRad), 0f, Mathf.Cos(angleRad));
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

        public BossParryOutcome OnParriedByPlayer()
        {
            var outcome = Model.ApplyParryHit(18f);
            if (outcome == BossParryOutcome.Staggered && _barrageCoroutine != null)
            {
                StopCoroutine(_barrageCoroutine);
                _barrageCoroutine = null;
            }

            if (IsSpawned && IsServer)
            {
                SyncNetworkVariables();
            }

            Vector3 tip = _animDriver != null ? _animDriver.WeaponTipWorldPosition : transform.position + Vector3.up * 1.0f;
            if (outcome == BossParryOutcome.Deflected)
            {
                _animDriver?.TriggerDeflectRecoil();
                CombatFeedbackManager.SpawnSparkBurst(tip, -transform.forward, new Color(1f, 0.92f, 0.35f), 10, 9f, 0.24f);
            }
            else if (outcome == BossParryOutcome.Staggered)
            {
                _animDriver?.TriggerParryRecoil();
                CombatFeedbackManager.SpawnSparkBurst(tip, -transform.forward, new Color(1f, 0.88f, 0.25f), 16, 11f, 0.32f);
                CombatFeedbackManager.SpawnImpactBurst(transform.position + Vector3.up * 1.0f, new Color(1f, 0.85f, 0.2f), 2.1f, 0.28f);
            }

            CheckBossDefeatedRewards();
            return outcome;
        }

        public void ApplyPlayerHit(float damage)
        {
            if (Model.IsDefeated) return;
            Model.TakeDamage(damage);
            if (IsSpawned && IsServer)
            {
                SyncNetworkVariables();
            }
            _animDriver?.TriggerHitFlash();
            CheckBossDefeatedRewards();
        }

        private void CheckBossDefeatedRewards()
        {
            if (!Model.IsDefeated || _lootGranted) return;
            _lootGranted = true;
            if (_barrageCoroutine != null)
            {
                StopCoroutine(_barrageCoroutine);
                _barrageCoroutine = null;
            }
            if (IsSpawned && IsServer)
            {
                GrantBossRewardsClientRpc();
            }
            else
            {
                GrantLocalBossRewards(Model.IsNightmareMode);
            }
        }

        [ClientRpc]
        private void GrantBossRewardsClientRpc()
        {
            GrantLocalBossRewards(Model != null && Model.IsNightmareMode);
        }

        private static async void GrantLocalBossRewards(bool isNightmare)
        {
            GameSessionState.Instance.AddTripLoot("drop_beast_fang", 1);
            GameSessionState.Instance.AddTripLoot("drop_boss_core", 1);
            string msg = LocalizationManager.Get("status.BOSS_DEFEATED");
            GameSessionState.Instance.SetStatus(msg);
            GameSessionState.Instance.PushToast(msg);
            AudioSettingsManager.PlayCraftSuccess();

            var res = await GameSessionState.Instance.ClaimMonsterDropAsync(isBoss: true, isNightmare: isNightmare);
            if (res.Success && res.Data != null)
            {
                if (res.Data.DroppedWeapon != null)
                {
                    string dropMsg = LocalizationManager.Format(
                        "status.MONSTER_DROP_WEAPON",
                        LocalizationManager.GetItemName(res.Data.DroppedWeapon.ItemId),
                        LocalizationManager.GetItemName(res.Data.DroppedWeapon.RuneId));
                    GameSessionState.Instance.PushToast(dropMsg);
                    AudioSettingsManager.PlayGreatSuccessFanfare();
                }
                else if (!string.IsNullOrEmpty(res.Data.DroppedRuneId))
                {
                    string runeMsg = LocalizationManager.Format(
                        "status.MONSTER_DROP_RUNE",
                        LocalizationManager.GetItemName(res.Data.DroppedRuneId));
                    GameSessionState.Instance.PushToast(runeMsg);
                }
            }
        }

        private void UpdateAnimationAndTelegraphCues(BossPhase phase, BossAttackKind kind, float progress, bool isPhaseTwo, bool isDelayedFinisher)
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
                float triggerThreshold = isDelayedFinisher ? 0.78f : 0.72f;
                if (parryable && !_parryCueFiredThisTelegraph && progress >= triggerThreshold)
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

            _animDriver?.SetBossState(phase, kind, progress, isPhaseTwo, (_comboSwingCount % 2) == 1, isDelayedFinisher);
        }
    }
}

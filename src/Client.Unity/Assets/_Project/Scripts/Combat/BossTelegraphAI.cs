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
        [SerializeField] private float chargeDashSpeed = 16f;
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private Renderer telegraphRingRenderer;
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

        public BossStateModel Model { get; private set; }

        private readonly List<Renderer> _bodyRenderers = new List<Renderer>();
        private readonly List<Color> _originalBodyColors = new List<Color>();
        private BossPhase _lastVisualPhase = (BossPhase)(-1);
        private BossAttackKind _lastVisualAttackKind = (BossAttackKind)(-1);
        private bool _lastVisualPhaseTwo;
        private bool _lootGranted;
        private Vector3 _dashDirection = Vector3.forward;
        private bool _dashHitDealt;
        private float _spiralAngleOffset;

        private void Awake()
        {
            Model = new BossStateModel(bossMaxHp)
            {
                EnableAdvancedMoveset = true
            };

            if (telegraphRingTransform == null)
            {
                var ring = transform.Find("TelegraphRing");
                if (ring != null)
                {
                    telegraphRingTransform = ring;
                    telegraphRingRenderer = ring.GetComponent<Renderer>();
                }
            }
            else if (telegraphRingRenderer == null)
            {
                telegraphRingRenderer = telegraphRingTransform.GetComponent<Renderer>();
            }

            _bodyRenderers.Clear();
            _originalBodyColors.Clear();
            var allRenderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < allRenderers.Length; i++)
            {
                var r = allRenderers[i];
                if (r == null) continue;
                if (r == telegraphRingRenderer) continue;
                if (telegraphRingTransform != null && r.transform.IsChildOf(telegraphRingTransform)) continue;

                _bodyRenderers.Add(r);
                Color baseCol = r.sharedMaterial != null
                    ? (r.sharedMaterial.HasProperty("_BaseColor") ? r.sharedMaterial.GetColor("_BaseColor") : r.sharedMaterial.color)
                    : new Color(0.55f, 0.18f, 0.65f);
                _originalBodyColors.Add(baseCol);
            }

            if (bodyRenderer == null && _bodyRenderers.Count > 0)
            {
                bodyRenderer = _bodyRenderers[0];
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
            }
        }

        private void Update()
        {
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
                            transform.forward = dir;
                        }
                    }
                    else if (Model.Phase == BossPhase.Telegraph && toTarget.sqrMagnitude > 0.01f)
                    {
                        _dashDirection = toTarget.normalized;
                        transform.forward = _dashDirection;
                    }

                    inAttackRange = targetDist <= attackRadius;
                }

                if (Model.Phase == BossPhase.Attack && Model.CurrentAttackKind == BossAttackKind.ChargeDash)
                {
                    transform.position += _dashDirection * (chargeDashSpeed * Model.SpeedMultiplier * Time.deltaTime);
                    if (!_dashHitDealt && target != null && Vector3.Distance(transform.position, target.transform.position) <= 2.9f)
                    {
                        _dashHitDealt = true;
                        DeliverHitToPlayersInRadius(2.9f, Model.CurrentAttackDamage, isParryable: true);
                    }
                }

                var tick = Model.Tick(Time.deltaTime, inAttackRange, targetDist);
                if (tick.PhaseChanged && tick.NewPhase == BossPhase.Attack)
                {
                    _dashHitDealt = false;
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

            UpdateVisualCues(displayPhase, displayKind, displayPhaseTwo);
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
                    CombatFeedbackManager.SpawnSlashArc(transform.position, transform.forward, attackRadius, new Color(1f, 0.72f, 0.12f, 0.85f), heavy: true);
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
                    CombatFeedbackManager.ShakeCamera(0.32f, 0.24f);
                    CombatFeedbackManager.SpawnShockwaveRing(transform.position, new Color(0.96f, 0.14f, 0.16f, 0.85f), slamRadius, 0.36f);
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
            CombatFeedbackManager.ShakeCamera(0.45f, 0.35f);
            CombatFeedbackManager.SpawnShockwaveRing(transform.position, new Color(0.95f, 0.10f, 0.20f, 0.9f), 6.2f, 0.42f);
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
            }
            CombatFeedbackManager.SpawnImpactBurst(transform.position + Vector3.up * 1.0f, new Color(1f, 0.85f, 0.2f), 2.0f, 0.28f);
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

        private void UpdateVisualCues(BossPhase phase, BossAttackKind kind, bool isPhaseTwo)
        {
            if (phase != _lastVisualPhase || kind != _lastVisualAttackKind || isPhaseTwo != _lastVisualPhaseTwo)
            {
                _lastVisualPhase = phase;
                _lastVisualAttackKind = kind;
                _lastVisualPhaseTwo = isPhaseTwo;

                bool parryable = kind == BossAttackKind.MeleeCombo || kind == BossAttackKind.ChargeDash;
                for (int i = 0; i < _bodyRenderers.Count; i++)
                {
                    var r = _bodyRenderers[i];
                    if (r == null) continue;

                    Color target = isPhaseTwo
                        ? Color.Lerp(_originalBodyColors[i], new Color(0.85f, 0.14f, 0.22f), 0.35f)
                        : _originalBodyColors[i];

                    switch (phase)
                    {
                        case BossPhase.Telegraph:
                            target = Color.Lerp(target, parryable ? new Color(1f, 0.72f, 0.10f) : new Color(0.95f, 0.12f, 0.28f), 0.74f);
                            break;
                        case BossPhase.Attack:
                            target = Color.Lerp(target, parryable ? new Color(1f, 0.45f, 0.08f) : new Color(1f, 0.06f, 0.14f), 0.82f);
                            break;
                        case BossPhase.Staggered:
                            target = Color.Lerp(target, new Color(0.25f, 0.9f, 0.95f), 0.78f);
                            break;
                        case BossPhase.Defeated:
                            target = new Color(0.32f, 0.32f, 0.34f);
                            break;
                    }

                    var mat = r.material;
                    if (mat.HasProperty("_BaseColor"))
                    {
                        mat.SetColor("_BaseColor", target);
                    }
                    mat.color = target;
                }
            }

            if (telegraphRingTransform != null)
            {
                bool showRing = phase == BossPhase.Telegraph || phase == BossPhase.Attack;
                telegraphRingTransform.gameObject.SetActive(showRing);
                if (showRing)
                {
                    float ringRadius = kind == BossAttackKind.GroundSlamAoE ? slamRadius : attackRadius;
                    float diameter = ringRadius * 2f;
                    telegraphRingTransform.localScale = new Vector3(diameter, 0.04f, diameter);

                    if (telegraphRingRenderer != null)
                    {
                        bool parryable = kind == BossAttackKind.MeleeCombo || kind == BossAttackKind.ChargeDash;
                        Color ringColor = parryable
                            ? (phase == BossPhase.Telegraph ? new Color(1f, 0.76f, 0.08f, 0.72f) : new Color(1f, 0.50f, 0.08f, 0.90f))
                            : (phase == BossPhase.Telegraph ? new Color(0.98f, 0.14f, 0.22f, 0.75f) : new Color(1f, 0.05f, 0.12f, 0.92f));
                        var mat = telegraphRingRenderer.material;
                        if (mat.HasProperty("_BaseColor"))
                        {
                            mat.SetColor("_BaseColor", ringColor);
                        }
                        mat.color = ringColor;
                    }
                }
            }
        }
    }
}

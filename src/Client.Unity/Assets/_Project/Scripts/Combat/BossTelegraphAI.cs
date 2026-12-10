using System.Collections.Generic;
using AF.Client.Core;
using Unity.Netcode;
using UnityEngine;

namespace AF.Client.Combat
{
    public class BossTelegraphAI : NetworkBehaviour
    {
        [SerializeField] private float aggroRange = 14f;
        [SerializeField] private float attackRadius = 4.2f;
        [SerializeField] private float moveSpeed = 3.2f;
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

        public BossStateModel Model { get; } = new BossStateModel(250f);

        private readonly List<Renderer> _bodyRenderers = new List<Renderer>();
        private readonly List<Color> _originalBodyColors = new List<Color>();
        private BossPhase _lastVisualPhase = (BossPhase)(-1);
        private bool _lootGranted;

        private void Awake()
        {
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
                NetworkHp.Value = Model.CurrentHp;
                NetworkPhase.Value = (int)Model.Phase;
            }
        }

        private void Update()
        {
            bool runSimulation = !IsSpawned || IsServer;
            if (runSimulation && !Model.IsDefeated)
            {
                var target = FindClosestPlayer();
                bool inAttackRange = false;

                if (target != null)
                {
                    float dist = Vector3.Distance(transform.position, target.transform.position);
                    if (dist <= aggroRange && dist > attackRadius * 0.7f && Model.Phase == BossPhase.Idle)
                    {
                        Vector3 dir = target.transform.position - transform.position;
                        dir.y = 0f;
                        if (dir.sqrMagnitude > 0.01f)
                        {
                            transform.position += dir.normalized * (moveSpeed * Time.deltaTime);
                            transform.forward = dir.normalized;
                        }
                    }

                    inAttackRange = dist <= attackRadius;
                }

                var tick = Model.Tick(Time.deltaTime, inAttackRange);
                if (tick.AttackHitTriggered)
                {
                    ExecuteAreaAttack();
                }

                if (IsSpawned && IsServer)
                {
                    NetworkPhase.Value = (int)Model.Phase;
                    NetworkHp.Value = Model.CurrentHp;
                }
            }

            BossPhase displayPhase = (IsSpawned && !IsServer)
                ? (BossPhase)NetworkPhase.Value
                : Model.Phase;

            UpdateVisualCues(displayPhase);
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

        private void ExecuteAreaAttack()
        {
            var players = FindObjectsByType<PlayerCombatController>(FindObjectsSortMode.None);
            for (int i = 0; i < players.Length; i++)
            {
                var player = players[i];
                if (player == null) continue;
                float d = Vector3.Distance(transform.position, player.transform.position);
                if (d > attackRadius) continue;

                if (!IsSpawned || !player.IsSpawned || player.IsOwner)
                {
                    player.ReceiveBossAttack(Model.AttackDamage, this);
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
                    else if (player.NetworkIsParrying.Value)
                    {
                        OnParriedByPlayer();
                        player.NotifyRemoteBossHitOutcomeClientRpc(HitResolution.Parried, targetParams);
                    }
                    else
                    {
                        player.ApplyBossHitClientRpc(Model.AttackDamage, NetworkObjectId, targetParams);
                    }
                }
            }
        }

        public void OnParriedByPlayer()
        {
            Model.ApplyParryStagger(25f);
            if (IsSpawned && IsServer)
            {
                NetworkPhase.Value = (int)Model.Phase;
                NetworkHp.Value = Model.CurrentHp;
            }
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

        private void UpdateVisualCues(BossPhase phase)
        {
            if (phase != _lastVisualPhase)
            {
                _lastVisualPhase = phase;

                for (int i = 0; i < _bodyRenderers.Count; i++)
                {
                    var r = _bodyRenderers[i];
                    if (r == null) continue;

                    Color target = _originalBodyColors[i];
                    switch (phase)
                    {
                        case BossPhase.Telegraph:
                            target = Color.Lerp(target, new Color(1f, 0.55f, 0.1f), 0.72f);
                            break;
                        case BossPhase.Attack:
                            target = Color.Lerp(target, new Color(0.95f, 0.12f, 0.12f), 0.78f);
                            break;
                        case BossPhase.Staggered:
                            target = Color.Lerp(target, new Color(0.25f, 0.9f, 0.95f), 0.75f);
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
                if (showRing && telegraphRingRenderer != null)
                {
                    Color ringColor = phase == BossPhase.Telegraph
                        ? new Color(1f, 0.6f, 0.05f, 0.65f)
                        : new Color(1f, 0.1f, 0.1f, 0.85f);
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

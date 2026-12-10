using AF.Client.Core;
using AF.Client.UI;
using UnityEngine;

namespace AF.Client.Combat
{
    public class ArenaGuardAI : MonoBehaviour
    {
        [SerializeField] private float guardMaxHp = 160f;
        [SerializeField] private float aggroRange = 9.5f;
        [SerializeField] private float attackRange = 2.8f;
        [SerializeField] private float moveSpeed = 4.2f;
        [SerializeField] private float attackDamage = 22f;
        [SerializeField] private bool isElite;

        public float MaxHp => guardMaxHp;
        public float CurrentHp { get; private set; }
        public bool IsDefeated => CurrentHp <= 0f;
        public bool IsElite => isElite;
        public bool IsStaggered => _staggerTimer > 0f;

        private enum GuardPhase
        {
            Idle,
            Chase,
            Telegraph,
            Cooldown
        }

        private GuardPhase _phase = GuardPhase.Idle;
        private float _phaseTimer;
        private float _staggerTimer;
        private float _hitFlashTimer;
        private bool _parryCueFired;
        private bool _lootDropped;
        private Vector3 _spawnPosition;
        private Renderer[] _renderers;
        private Color _baseColor = new Color(0.28f, 0.30f, 0.36f);

        private void Awake()
        {
            _spawnPosition = transform.position;
            CurrentHp = guardMaxHp;
            _renderers = GetComponentsInChildren<Renderer>(true);
            if (_renderers != null && _renderers.Length > 0 && _renderers[0].sharedMaterial != null)
            {
                var m = _renderers[0].sharedMaterial;
                _baseColor = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
            }
        }

        public void Configure(bool elite, float hp)
        {
            isElite = elite;
            guardMaxHp = Mathf.Max(40f, hp);
            attackDamage = elite ? 32f : 22f;
            CurrentHp = guardMaxHp;
        }

        public void ResetGuard()
        {
            transform.position = _spawnPosition;
            gameObject.SetActive(true);
            CurrentHp = guardMaxHp;
            _phase = GuardPhase.Idle;
            _phaseTimer = 0f;
            _staggerTimer = 0f;
            _hitFlashTimer = 0f;
            _parryCueFired = false;
            _lootDropped = false;
            ApplyColor(_baseColor);
        }

        private void Update()
        {
            if (IsDefeated || CombatFeedbackManager.IsHitstopActive) return;

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer = Mathf.Max(0f, _hitFlashTimer - Time.deltaTime);
                if (_hitFlashTimer <= 0f) ApplyColor(_baseColor);
            }

            if (_staggerTimer > 0f)
            {
                _staggerTimer = Mathf.Max(0f, _staggerTimer - Time.deltaTime);
                if (_staggerTimer <= 0f)
                {
                    ApplyColor(_baseColor);
                    _phase = GuardPhase.Cooldown;
                    _phaseTimer = 0.65f;
                }
                return;
            }

            var target = FindClosestPlayer();
            if (target == null)
            {
                _phase = GuardPhase.Idle;
                return;
            }

            Vector3 toTarget = target.transform.position - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;

            switch (_phase)
            {
                case GuardPhase.Idle:
                    if (dist <= aggroRange) _phase = GuardPhase.Chase;
                    break;

                case GuardPhase.Chase:
                    if (dist > aggroRange * 1.4f)
                    {
                        _phase = GuardPhase.Idle;
                        break;
                    }
                    if (toTarget.sqrMagnitude > 0.01f)
                    {
                        Vector3 dir = toTarget / dist;
                        transform.forward = Vector3.RotateTowards(transform.forward, dir, 9f * Time.deltaTime, 0f);
                        if (dist > attackRange * 0.8f)
                        {
                            transform.position += dir * (moveSpeed * Time.deltaTime);
                        }
                    }
                    if (dist <= attackRange)
                    {
                        _phase = GuardPhase.Telegraph;
                        _phaseTimer = isElite ? 0.52f : 0.62f;
                        _parryCueFired = false;
                        ApplyColor(new Color(0.95f, 0.72f, 0.22f));
                    }
                    break;

                case GuardPhase.Telegraph:
                    if (toTarget.sqrMagnitude > 0.01f)
                    {
                        transform.forward = Vector3.RotateTowards(transform.forward, toTarget.normalized, 6f * Time.deltaTime, 0f);
                    }
                    _phaseTimer -= Time.deltaTime;
                    if (!_parryCueFired && _phaseTimer <= 0.22f)
                    {
                        _parryCueFired = true;
                        AudioSettingsManager.PlayParryCueGlint();
                        CombatFeedbackManager.SpawnGlintFlash(transform.position + Vector3.up * 1.45f, new Color(1f, 0.90f, 0.22f), 1.3f, 0.18f);
                    }
                    if (_phaseTimer <= 0f)
                    {
                        ExecuteAttack(target);
                        ApplyColor(_baseColor);
                        _phase = GuardPhase.Cooldown;
                        _phaseTimer = isElite ? 0.95f : 1.25f;
                    }
                    break;

                case GuardPhase.Cooldown:
                    _phaseTimer -= Time.deltaTime;
                    if (_phaseTimer <= 0f) _phase = GuardPhase.Chase;
                    break;
            }
        }

        private void ExecuteAttack(PlayerCombatController target)
        {
            AudioSettingsManager.PlaySwordSwing();
            CombatFeedbackManager.SpawnSlashArc(transform.position, transform.forward, attackRange, new Color(1f, 0.65f, 0.22f, 0.85f), heavy: isElite);
            if (target == null || target.CombatModel.IsDead) return;
            if (Vector3.Distance(transform.position, target.transform.position) <= attackRange + 0.45f)
            {
                var res = target.ReceiveGuardAttack(attackDamage, this);
                if (res == HitResolution.Parried)
                {
                    _staggerTimer = 2.0f;
                    ApplyColor(new Color(0.45f, 0.85f, 1.0f));
                }
            }
        }

        public void ApplyPlayerHit(float damage)
        {
            if (IsDefeated) return;
            CurrentHp = Mathf.Max(0f, CurrentHp - damage);
            _hitFlashTimer = 0.12f;
            ApplyColor(new Color(1f, 0.30f, 0.30f));

            if (IsDefeated && !_lootDropped)
            {
                _lootDropped = true;
                CombatFeedbackManager.SpawnImpactBurst(transform.position + Vector3.up * 1.0f, new Color(1f, 0.82f, 0.28f), 1.6f, 0.32f);
                CombatFeedbackManager.SpawnSparkBurst(transform.position + Vector3.up * 1.0f, Vector3.up, new Color(1f, 0.88f, 0.32f), 14, 10f, 0.30f);
                GrantGuardDrops();
                gameObject.SetActive(false);
            }
        }

        private async void GrantGuardDrops()
        {
            GameSessionState.Instance.AddTripLoot("ore_iron", isElite ? 3 : 2);
            if (isElite) GameSessionState.Instance.AddTripLoot("ore_gold", 1);

            var res = await GameSessionState.Instance.ClaimMonsterDropAsync(isBoss: false, isNightmare: isElite);
            if (res.Success && res.Data != null)
            {
                if (res.Data.DroppedWeapon != null)
                {
                    string wName = LocalizationManager.GetItemName(res.Data.DroppedWeapon.ItemId);
                    string rName = LocalizationManager.GetItemName(res.Data.DroppedWeapon.RuneId);
                    string msg = LocalizationManager.Format("status.MONSTER_DROP_WEAPON", wName, rName);
                    GameSessionState.Instance.SetStatus(msg);
                    GameSessionState.Instance.PushToast(msg);
                    AudioSettingsManager.PlayGreatSuccessFanfare();
                }
                else if (!string.IsNullOrEmpty(res.Data.DroppedRuneId))
                {
                    string rName = LocalizationManager.GetItemName(res.Data.DroppedRuneId);
                    string msg = LocalizationManager.Format("status.MONSTER_DROP_RUNE", rName);
                    GameSessionState.Instance.SetStatus(msg);
                    GameSessionState.Instance.PushToast(msg);
                    AudioSettingsManager.PlayCraftSuccess();
                }
            }
        }

        private PlayerCombatController FindClosestPlayer()
        {
            var players = FindObjectsByType<PlayerCombatController>(FindObjectsSortMode.None);
            PlayerCombatController best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < players.Length; i++)
            {
                var p = players[i];
                if (p == null || p.CombatModel.IsDead) continue;
                float d = Vector3.Distance(transform.position, p.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = p;
                }
            }
            return best;
        }

        private void ApplyColor(Color c)
        {
            if (_renderers == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                var r = _renderers[i];
                if (r == null) continue;
                var m = r.material;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                m.color = c;
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace AF.Client.Combat
{
    public class CombatProjectile : MonoBehaviour
    {
        public static readonly List<CombatProjectile> ActiveProjectiles = new List<CombatProjectile>();

        private Vector3 _direction = Vector3.forward;
        private float _speed = 16f;
        private float _damage = 20f;
        private float _hitRadius = 0.65f;
        private float _lifetime = 2.6f;
        private bool _fromPlayer;
        private bool _hasAuthority = true;
        private PlayerCombatController _ownerPlayer;
        private BossTelegraphAI _sourceBoss;
        private readonly Collider[] _hitBuffer = new Collider[12];
        private float _age;

        public bool FromPlayer => _fromPlayer;
        public Vector3 Direction => _direction;

        public static CombatProjectile Spawn(
            Vector3 origin,
            Vector3 direction,
            float speed,
            float damage,
            bool fromPlayer,
            Color color,
            float scale = 0.38f,
            float hitRadius = 0.7f,
            float lifetime = 2.6f,
            bool hasAuthority = true,
            PlayerCombatController ownerPlayer = null,
            BossTelegraphAI sourceBoss = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = fromPlayer ? "PlayerProjectile" : "BossEnergyOrb";
            go.transform.position = origin;
            go.transform.localScale = Vector3.one * scale;

            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                var mat = renderer.material;
                if (mat.HasProperty("_BaseColor"))
                {
                    mat.SetColor("_BaseColor", color);
                }
                mat.color = color;
            }

            var proj = go.AddComponent<CombatProjectile>();
            Vector3 normDir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            proj._direction = normDir;
            proj._speed = Mathf.Max(2f, speed);
            proj._damage = Mathf.Max(1f, damage);
            proj._hitRadius = Mathf.Max(0.25f, hitRadius);
            proj._lifetime = Mathf.Max(0.2f, lifetime);
            proj._fromPlayer = fromPlayer;
            proj._hasAuthority = hasAuthority;
            proj._ownerPlayer = ownerPlayer;
            proj._sourceBoss = sourceBoss;
            go.transform.forward = proj._direction;
            return proj;
        }

        private void OnEnable()
        {
            if (!ActiveProjectiles.Contains(this))
            {
                ActiveProjectiles.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveProjectiles.Remove(this);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age >= _lifetime)
            {
                Destroy(gameObject);
                return;
            }

            transform.position += _direction * (_speed * dt);
            float pulse = 1f + Mathf.Sin(_age * 18f) * 0.12f;
            transform.localScale = Vector3.one * ((_fromPlayer ? 0.34f : 0.44f) * pulse);

            if (transform.position.y <= 0.05f && _direction.y < -0.05f)
            {
                if (_hasAuthority)
                {
                    CombatFeedbackManager.SpawnImpactBurst(
                        new Vector3(transform.position.x, 0.08f, transform.position.z),
                        _fromPlayer ? new Color(0.35f, 0.92f, 1f) : new Color(0.95f, 0.22f, 0.45f),
                        0.5f,
                        0.15f);
                }
                Destroy(gameObject);
                return;
            }

            if (!_hasAuthority)
            {
                return;
            }

            int count = Physics.OverlapSphereNonAlloc(transform.position, _hitRadius, _hitBuffer);
            for (int i = 0; i < count; i++)
            {
                var c = _hitBuffer[i];
                if (c == null) continue;

                // Arena pillars & boulders block both Boss & Player projectiles
                string objName = c.gameObject.name;
                if (!c.isTrigger && (objName.StartsWith("ArenaPillar", System.StringComparison.Ordinal) ||
                                     objName.StartsWith("ArenaBoulder", System.StringComparison.Ordinal) ||
                                     objName.StartsWith("Obstacle", System.StringComparison.Ordinal)))
                {
                    CombatFeedbackManager.SpawnImpactBurst(
                        transform.position,
                        _fromPlayer ? new Color(0.35f, 0.92f, 1f) : new Color(0.95f, 0.22f, 0.45f),
                        0.65f,
                        0.18f);
                    Destroy(gameObject);
                    return;
                }

                if (_fromPlayer)
                {
                    var boss = c.GetComponentInParent<BossTelegraphAI>();
                    if (boss != null && !boss.Model.IsDefeated)
                    {
                        if (_ownerPlayer != null)
                        {
                            _ownerPlayer.NotifyRangedProjectileHitBoss(boss, _damage, transform.position);
                        }
                        else
                        {
                            boss.ApplyPlayerHit(_damage);
                        }
                        CombatFeedbackManager.SpawnImpactBurst(transform.position, new Color(0.35f, 0.92f, 1f), 0.7f);
                        Destroy(gameObject);
                        return;
                    }

                    var guard = c.GetComponentInParent<ArenaGuardAI>();
                    if (guard != null && !guard.IsDefeated)
                    {
                        if (_ownerPlayer != null)
                        {
                            _ownerPlayer.NotifyRangedProjectileHitGuard(guard, _damage, transform.position);
                        }
                        else
                        {
                            guard.ApplyPlayerHit(_damage);
                        }
                        CombatFeedbackManager.SpawnImpactBurst(transform.position, new Color(0.35f, 0.92f, 1f), 0.7f);
                        Destroy(gameObject);
                        return;
                    }
                }
                else
                {
                    var player = c.GetComponentInParent<PlayerCombatController>();
                    if (player != null)
                    {
                        bool allowHit = player.IsLocalControlActive && !player.CombatModel.IsDead;
                        if (allowHit)
                        {
                            // Boss projectiles are unparryable (must be Dodged with i-frames or sidestepped)
                            player.ReceiveBossAttack(_damage, _sourceBoss, isParryable: false);
                            CombatFeedbackManager.SpawnImpactBurst(transform.position, new Color(0.95f, 0.18f, 0.42f), 0.75f);
                            Destroy(gameObject);
                            return;
                        }
                    }
                }
            }
        }
    }
}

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
        private bool _useCustomMesh;
        private int _spellTier;
        private Color _color = Color.cyan;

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
            BossTelegraphAI sourceBoss = null,
            GameObject visualPrefab = null,
            Texture2D visualBaseMap = null,
            float visualWorldLength = 0.78f,
            int spellTier = 0)
        {
            GameObject go;
            bool useCustomMesh = visualPrefab != null;
            if (useCustomMesh)
            {
                go = new GameObject(fromPlayer ? "PlayerArrowProjectile" : "BossProjectile");
                go.transform.position = origin;

                var visualWrapper = new GameObject("VisualWrapper");
                visualWrapper.transform.SetParent(go.transform, false);
                visualWrapper.transform.localPosition = Vector3.zero;
                visualWrapper.transform.localRotation = Quaternion.identity;
                visualWrapper.transform.localScale = Vector3.one;

                var visual = Instantiate(visualPrefab, visualWrapper.transform, false);
                visual.transform.localPosition = Vector3.zero;

                var anims = visual.GetComponentsInChildren<Animator>(true);
                for (int i = 0; i < anims.Length; i++)
                {
                    if (anims[i] != null) Destroy(anims[i]);
                }
                var vCols = visual.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < vCols.Length; i++)
                {
                    if (vCols[i] != null) Destroy(vCols[i]);
                }

                AF.Client.Visuals.HaonAvatarController.UpgradeCustomMaterialsToUrp(visual, visualBaseMap);

                var mr = visual.GetComponentInChildren<Renderer>(true);
                if (mr != null)
                {
                    float curLen = Mathf.Max(mr.bounds.size.x, Mathf.Max(mr.bounds.size.y, mr.bounds.size.z));
                    if (curLen > 0.0001f)
                    {
                        float s = Mathf.Clamp(visualWorldLength / curLen, 0.01f, 200f);
                        visualWrapper.transform.localScale = Vector3.one * s;
                    }
                }

                var trail = go.AddComponent<TrailRenderer>();
                trail.time = 0.16f;
                trail.startWidth = scale > 0.34f ? 0.055f : 0.035f;
                trail.endWidth = 0f;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trail.receiveShadows = false;
                trail.sharedMaterial = AF.Client.Visuals.AFVfxMaterialProvider.CreateAdditiveTrailMaterial(color, 2.0f);
                var grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(Color.Lerp(color, Color.white, 0.45f), 0f), new GradientColorKey(color, 1f) },
                    new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
                trail.colorGradient = grad;

                AttachProjectileParticles(go, "WindTrailPS", color, rateOverTime: 18f, startSize: scale > 0.34f ? 0.08f : 0.05f, radius: 0.04f);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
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
                    Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("AF/CombatParticleAdditive");
                    Material coreMat = urpUnlit != null ? new Material(urpUnlit) : renderer.material;
                    Color coreCol = Color.Lerp(color, Color.white, 0.25f);
                    if (coreMat.HasProperty("_BaseColor")) coreMat.SetColor("_BaseColor", coreCol);
                    if (coreMat.HasProperty("_Color")) coreMat.SetColor("_Color", coreCol);
                    if (coreMat.HasProperty("_GlowIntensity")) coreMat.SetFloat("_GlowIntensity", 1.8f);
                    coreMat.color = coreCol;
                    renderer.sharedMaterial = coreMat;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }

                if (fromPlayer)
                {
                    var trail = go.AddComponent<TrailRenderer>();
                    trail.time = 0.20f;
                    trail.startWidth = 0.14f + Mathf.Clamp(spellTier, 0, 2) * 0.07f;
                    trail.endWidth = 0f;
                    trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    trail.receiveShadows = false;
                    trail.sharedMaterial = AF.Client.Visuals.AFVfxMaterialProvider.CreateAdditiveTrailMaterial(color, 2.2f);
                    var grad = new Gradient();
                    grad.SetKeys(
                        new[] { new GradientColorKey(Color.Lerp(color, Color.white, 0.4f), 0f), new GradientColorKey(color, 1f) },
                        new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
                    trail.colorGradient = grad;

                    int clampedTier = Mathf.Clamp(spellTier, 0, 2);
                    AttachProjectileParticles(
                        go,
                        "StaffOrbPS",
                        color,
                        rateOverTime: 18f + clampedTier * 12f,
                        startSize: 0.08f + clampedTier * 0.04f,
                        radius: 0.10f + clampedTier * 0.04f);
                }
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
            proj._useCustomMesh = useCustomMesh;
            proj._spellTier = Mathf.Clamp(spellTier, 0, 2);
            proj._color = color;
            go.transform.forward = proj._direction;
            return proj;
        }

        private static void AttachProjectileParticles(GameObject parentGo, string childName, Color color, float rateOverTime, float startSize, float radius)
        {
            var psGo = new GameObject(childName);
            psGo.transform.SetParent(parentGo.transform, false);
            var ps = psGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 0.22f;
            main.startSpeed = 0.35f;
            main.startSize = new ParticleSystem.MinMaxCurve(startSize * 0.7f, startSize * 1.2f);
            main.startColor = Color.Lerp(color, Color.white, 0.3f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 48;

            var emission = ps.emission;
            emission.rateOverTime = rateOverTime;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(color, 0.5f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = grad;

            var psRend = psGo.GetComponent<ParticleSystemRenderer>();
            psRend.renderMode = ParticleSystemRenderMode.Billboard;
            psRend.sharedMaterial = AF.Client.Visuals.AFVfxMaterialProvider.GetAdditiveParticleMaterial(AF.Client.Visuals.AFVfxMaterialProvider.SoftGlowTexture, 2.0f);
            psRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            psRend.receiveShadows = false;
            ps.Play(false);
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
            if (!_useCustomMesh)
            {
                float pulse = 1f + Mathf.Sin(_age * 18f) * 0.12f;
                transform.localScale = Vector3.one * ((_fromPlayer ? 0.34f : 0.44f) * pulse);
            }

            if (transform.position.y <= 0.05f && _direction.y < -0.05f)
            {
                if (_hasAuthority)
                {
                    if (_fromPlayer)
                    {
                        SpawnPlayerProjectileImpactFeedback(new Vector3(transform.position.x, 0.08f, transform.position.z));
                    }
                    else
                    {
                        CombatFeedbackManager.SpawnImpactBurst(
                            new Vector3(transform.position.x, 0.08f, transform.position.z),
                            new Color(0.95f, 0.22f, 0.45f),
                            0.5f,
                            0.15f);
                    }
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
                    if (_fromPlayer)
                    {
                        SpawnPlayerProjectileImpactFeedback(transform.position);
                    }
                    else
                    {
                        CombatFeedbackManager.SpawnImpactBurst(
                            transform.position,
                            new Color(0.95f, 0.22f, 0.45f),
                            0.65f,
                            0.18f);
                    }
                    Destroy(gameObject);
                    return;
                }

                if (_fromPlayer)
                {
                    var boss = c.GetComponentInParent<BossTelegraphAI>();
                    if (boss != null && !boss.Model.IsDefeated)
                    {
                        SpawnPlayerProjectileImpactFeedback(transform.position);
                        if (_ownerPlayer != null)
                        {
                            _ownerPlayer.NotifyRangedProjectileHitBoss(boss, _damage, transform.position);
                        }
                        else
                        {
                            boss.ApplyPlayerHit(_damage);
                        }
                        Destroy(gameObject);
                        return;
                    }

                    var guard = c.GetComponentInParent<ArenaGuardAI>();
                    if (guard != null && !guard.IsDefeated)
                    {
                        SpawnPlayerProjectileImpactFeedback(transform.position);
                        if (_ownerPlayer != null)
                        {
                            _ownerPlayer.NotifyRangedProjectileHitGuard(guard, _damage, transform.position);
                        }
                        else
                        {
                            guard.ApplyPlayerHit(_damage);
                        }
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

        private void SpawnPlayerProjectileImpactFeedback(Vector3 impactPos)
        {
            if (_useCustomMesh)
            {
                AF.Client.Core.AudioSettingsManager.PlayBowImpact();
                CombatFeedbackManager.SpawnArrowImpactVfx(impactPos, _direction, _speed > 20f);
            }
            else
            {
                AF.Client.Core.AudioSettingsManager.PlaySpellImpact();
                CombatFeedbackManager.SpawnSpellExplosionVfx(impactPos, _spellTier, _color);
            }
        }
    }
}

using AF.Client.Combat;
using AF.Shared.Enums;
using UnityEngine;

namespace AF.Client.Visuals
{
    public static class FarmFeedbackVfx
    {
        public static void SpawnDirtPuff(Vector3 worldPos)
        {
            if (!Application.isPlaying) return;
            SpawnBurst(worldPos + new Vector3(0f, 0.22f, 0f), 5, new Color(0.46f, 0.30f, 0.16f), 1.9f, 3.2f, 0.45f);
            var ps = CreateOneShotParticleSystem("FarmDirtPuffPS", worldPos + new Vector3(0f, 0.22f, 0f),
                new Color(0.56f, 0.40f, 0.24f, 0.72f), 8, 0.38f, 0.55f, 1.4f, 0.35f,
                AFVfxMaterialProvider.GetAlphaParticleMaterial(AFVfxMaterialProvider.DustPuffTexture),
                ParticleSystemRenderMode.Billboard, gravity: 0.35f);
            ps.Play();
        }

        public static void SpawnWaterSplash(Vector3 worldPos)
        {
            if (!Application.isPlaying) return;
            SpawnBurst(worldPos + new Vector3(0f, 0.35f, 0f), 6, new Color(0.32f, 0.78f, 1.0f), 2.2f, 3.8f, 0.48f);

            var dropPs = CreateOneShotParticleSystem("FarmWaterDropletsPS", worldPos + new Vector3(0f, 0.30f, 0f),
                new Color(0.56f, 0.90f, 1.0f, 0.92f), 14, 0.16f, 0.48f, 3.2f, 0.25f,
                AFVfxMaterialProvider.GetAdditiveParticleMaterial(AFVfxMaterialProvider.SparkStreakTexture, 1.6f),
                ParticleSystemRenderMode.Stretch, gravity: 1.4f);
            var pr = dropPs.GetComponent<ParticleSystemRenderer>();
            pr.velocityScale = 0.06f;
            pr.lengthScale = 1.6f;
            dropPs.Play();

            var ringPs = CreateOneShotParticleSystem("FarmWaterRingPS", worldPos + new Vector3(0f, 0.22f, 0f),
                new Color(0.45f, 0.88f, 1.0f, 0.75f), 1, 0.75f, 0.42f, 0.05f, 0.05f,
                AFVfxMaterialProvider.GetAdditiveParticleMaterial(AFVfxMaterialProvider.SoftRingTexture, 1.3f),
                ParticleSystemRenderMode.HorizontalBillboard, gravity: 0f);
            var size = ringPs.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.35f, 1f, 2.2f));
            ringPs.Play();
        }

        public static void SpawnSprinklerSpray(Vector3 worldPos)
        {
            if (!Application.isPlaying) return;
            var ps = CreateOneShotParticleSystem("SprinklerSprayPS", worldPos + new Vector3(0f, 0.78f, 0f),
                new Color(0.48f, 0.90f, 1.0f, 0.88f), 20, 0.18f, 0.65f, 3.4f, 0.12f,
                AFVfxMaterialProvider.GetAdditiveParticleMaterial(AFVfxMaterialProvider.SoftGlowTexture, 1.5f),
                ParticleSystemRenderMode.Billboard, gravity: 0.95f);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.22f;
            ps.Play();
        }

        public static void SpawnWoodChopVfx(Vector3 worldPos)
        {
            if (!Application.isPlaying) return;
            SpawnBurst(worldPos + new Vector3(0f, 0.85f, 0f), 6, new Color(0.62f, 0.40f, 0.20f), 2.8f, 4.4f, 0.55f);
            var leavesPs = CreateOneShotParticleSystem("TreeLeafFlutterPS", worldPos + new Vector3(0f, 1.95f, 0f),
                new Color(0.28f, 0.72f, 0.32f, 0.88f), 10, 0.26f, 0.95f, 1.8f, 0.55f,
                AFVfxMaterialProvider.GetAlphaParticleMaterial(AFVfxMaterialProvider.DustPuffTexture),
                ParticleSystemRenderMode.Billboard, gravity: 0.45f);
            leavesPs.Play();
        }

        public static void SpawnOreStrikeVfx(Vector3 worldPos, Color oreColor)
        {
            if (!Application.isPlaying) return;
            var sparkPs = CreateOneShotParticleSystem("OrePickaxeSparksPS", worldPos + new Vector3(0f, 0.58f, 0f),
                Color.Lerp(new Color(1.0f, 0.86f, 0.36f), oreColor, 0.35f), 14, 0.14f, 0.36f, 4.2f, 0.18f,
                AFVfxMaterialProvider.GetAdditiveParticleMaterial(AFVfxMaterialProvider.SparkStreakTexture, 2.2f),
                ParticleSystemRenderMode.Stretch, gravity: 0.8f);
            var pr = sparkPs.GetComponent<ParticleSystemRenderer>();
            pr.velocityScale = 0.065f;
            pr.lengthScale = 1.8f;
            sparkPs.Play();

            var dustPs = CreateOneShotParticleSystem("OreDustPuffPS", worldPos + new Vector3(0f, 0.42f, 0f),
                new Color(oreColor.r, oreColor.g, oreColor.b, 0.60f), 6, 0.42f, 0.55f, 1.4f, 0.30f,
                AFVfxMaterialProvider.GetAlphaParticleMaterial(AFVfxMaterialProvider.DustPuffTexture),
                ParticleSystemRenderMode.Billboard, gravity: 0.20f);
            dustPs.Play();
        }

        public static void SpawnHarvestBurst(Vector3 worldPos, Color cropColor, bool isGold)
        {
            if (!Application.isPlaying) return;
            Color primary = isGold ? new Color(1.0f, 0.86f, 0.22f) : cropColor;
            SpawnBurst(worldPos + new Vector3(0f, 0.55f, 0f), isGold ? 12 : 8, primary, 2.8f, 5.2f, 0.75f);
            var flarePs = CreateOneShotParticleSystem("HarvestSparklesPS", worldPos + new Vector3(0f, 0.60f, 0f),
                isGold ? new Color(1.0f, 0.90f, 0.30f, 0.95f) : primary, isGold ? 14 : 9, 0.24f, 0.70f, 2.4f, 0.25f,
                AFVfxMaterialProvider.GetAdditiveParticleMaterial(AFVfxMaterialProvider.StarFlare4PtTexture, 2.1f),
                ParticleSystemRenderMode.Billboard, gravity: -0.25f);
            flarePs.Play();
        }

        public static void SpawnMutationAuraBurst(Vector3 worldPos, CropMutationFlags mutations)
        {
            if (Application.isBatchMode && !Application.isPlaying) return;
            if (mutations == CropMutationFlags.None) return;

            if ((mutations & CropMutationFlags.Crystal) != 0)
                SpawnBurst(worldPos + Vector3.up * 0.75f, 8, new Color(0.32f, 0.90f, 1.0f), 3.4f, 6.0f, 0.90f);
            if ((mutations & CropMutationFlags.Golden) != 0)
                SpawnBurst(worldPos + Vector3.up * 0.85f, 10, new Color(1.0f, 0.86f, 0.16f), 3.6f, 6.4f, 0.95f);
            if ((mutations & CropMutationFlags.Moonlit) != 0)
                SpawnBurst(worldPos + Vector3.up * 0.95f, 10, new Color(0.76f, 0.42f, 1.0f), 3.8f, 6.8f, 1.00f);
        }

        public static void SpawnSoilUpgradeRing(Vector3 worldPos, SoilTier tier)
        {
            if (Application.isBatchMode && !Application.isPlaying) return;
            Color c = tier == SoilTier.CrystalGold ? new Color(1.0f, 0.84f, 0.22f) : new Color(0.42f, 0.90f, 0.48f);
            SpawnBurst(worldPos + Vector3.up * 0.25f, 12, c, 3.0f, 4.5f, 0.70f);
        }

        public static void SpawnMagnetHarvestOrbs(Vector3 startPos, Transform targetPlayer, Color orbColor, int count, bool isMutated)
        {
            if (Application.isBatchMode && !Application.isPlaying) return;
            Mesh orbMesh = LowPolyMeshFactory.CreateRockChipMesh();
            int n = Mathf.Clamp(count, 2, 10);
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("MagnetHarvestOrb");
                go.transform.position = startPos + new Vector3(Random.Range(-0.3f, 0.3f), 0.35f, Random.Range(-0.3f, 0.3f));
                float scale = isMutated ? 1.55f : 1.15f;
                go.transform.localScale = new Vector3(scale, scale, scale);
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = orbMesh;
                var mr = go.AddComponent<MeshRenderer>();
                var mat = mr.material;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", orbColor);
                mat.color = orbColor;
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", orbColor * (isMutated ? 1.4f : 0.6f));
                }

                var orb = go.AddComponent<MagnetHarvestOrbBehaviour>();
                float ang = (i / (float)n) * Mathf.PI * 2f;
                orb.Launch(
                    new Vector3(Mathf.Cos(ang) * 2.4f, Random.Range(3.6f, 5.4f), Mathf.Sin(ang) * 2.4f),
                    targetPlayer,
                    0.18f + i * 0.04f);
            }
        }

        public static void SpawnFloatingFarmText(Vector3 worldPos, string text, Color color, float fontSize = 20f)
        {
            if (Application.isBatchMode && !Application.isPlaying) return;
            CombatFeedbackManager.SpawnFloatingText(worldPos + Vector3.up * 1.1f, text, color, fontSize);
        }

        public static void SpawnFireworks(Vector3 worldPos)
        {
            if (Application.isBatchMode && !Application.isPlaying) return;
            Color[] palette =
            {
                new Color(1.0f, 0.84f, 0.20f),
                new Color(0.35f, 0.92f, 0.52f),
                new Color(0.38f, 0.78f, 1.0f),
                new Color(1.0f, 0.42f, 0.65f)
            };
            for (int c = 0; c < palette.Length; c++)
            {
                Vector3 offset = new Vector3((c - 1.5f) * 1.1f, 1.8f + (c % 2) * 0.6f, (c % 2 == 0 ? 0.5f : -0.5f));
                SpawnBurst(worldPos + offset, 10, palette[c], 3.8f, 6.8f, 1.15f);
            }
        }

        private static void SpawnBurst(Vector3 origin, int count, Color color, float spreadSpeed, float liftSpeed, float lifetime)
        {
            Mesh chipMesh = LowPolyMeshFactory.CreateRockChipMesh();
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("FarmFxChip");
                go.transform.position = origin + new Vector3(
                    Random.Range(-0.25f, 0.25f),
                    Random.Range(-0.08f, 0.20f),
                    Random.Range(-0.25f, 0.25f));
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = chipMesh;
                var mr = go.AddComponent<MeshRenderer>();
                var mat = mr.material;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                mat.color = color;
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", color * 0.45f);
                }

                var chip = go.AddComponent<LowPolyFractureChip>();
                float ang = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.3f, 0.3f);
                float horiz = Random.Range(spreadSpeed * 0.4f, spreadSpeed);
                Vector3 vel = new Vector3(Mathf.Cos(ang) * horiz, Random.Range(liftSpeed * 0.6f, liftSpeed), Mathf.Sin(ang) * horiz);
                Vector3 angVel = new Vector3(Random.Range(-280f, 280f), Random.Range(-280f, 280f), Random.Range(-280f, 280f));
                chip.Launch(vel, angVel, lifetime);
            }
        }

        private static ParticleSystem CreateOneShotParticleSystem(
            string name,
            Vector3 worldPos,
            Color color,
            int burstCount,
            float size,
            float lifetime,
            float speed,
            float radius,
            Material material,
            ParticleSystemRenderMode renderMode,
            float gravity)
        {
            var go = new GameObject(name);
            go.transform.position = worldPos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = lifetime + 0.1f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.75f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.55f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.15f);
            main.gravityModifier = gravity;
            main.maxParticles = Mathf.Max(4, burstCount + 4);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = color;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burstCount) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 38f;
            shape.radius = radius;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(color.a, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            var pr = ps.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = renderMode;
            if (material != null) pr.sharedMaterial = material;

            Object.Destroy(go, lifetime + 0.35f);
            return ps;
        }
    }

    public class MagnetHarvestOrbBehaviour : MonoBehaviour
    {
        private Vector3 _vel;
        private Transform _target;
        private float _popDelay;
        private float _age;

        public void Launch(Vector3 initialVel, Transform target, float popDelay)
        {
            _vel = initialVel;
            _target = target;
            _popDelay = popDelay;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age > 2.0f)
            {
                Destroy(gameObject);
                return;
            }

            if (_age < _popDelay || _target == null)
            {
                _vel.y -= 14f * dt;
                transform.position += _vel * dt;
                transform.Rotate(0f, 240f * dt, 0f);
                if (transform.position.y < 0.15f)
                {
                    var p = transform.position;
                    p.y = 0.15f;
                    transform.position = p;
                    _vel.y = Mathf.Abs(_vel.y) * 0.3f;
                }
                return;
            }

            Vector3 goal = _target.position + Vector3.up * 0.9f;
            Vector3 toGoal = goal - transform.position;
            float dist = toGoal.magnitude;
            if (dist < 0.45f)
            {
                Destroy(gameObject);
                return;
            }

            float pullSpeed = Mathf.Lerp(9f, 26f, Mathf.Clamp01((_age - _popDelay) * 2.2f));
            transform.position = Vector3.MoveTowards(transform.position, goal, pullSpeed * dt);
            transform.Rotate(0f, 420f * dt, 0f);
        }
    }
}

using AF.Client.Combat;
using AF.Shared.Enums;
using UnityEngine;

namespace AF.Client.Visuals
{
    public static class FarmFeedbackVfx
    {
        public static void SpawnWaterSplash(Vector3 worldPos)
        {
            if (Application.isBatchMode && !Application.isPlaying) return;
            SpawnBurst(worldPos + new Vector3(0f, 0.35f, 0f), 8, new Color(0.28f, 0.72f, 0.98f), 2.2f, 4.0f, 0.55f);
        }

        public static void SpawnHarvestBurst(Vector3 worldPos, Color cropColor, bool isGold)
        {
            if (Application.isBatchMode && !Application.isPlaying) return;
            Color primary = isGold ? new Color(1.0f, 0.86f, 0.22f) : cropColor;
            SpawnBurst(worldPos + new Vector3(0f, 0.55f, 0f), isGold ? 14 : 9, primary, 2.8f, 5.2f, 0.75f);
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

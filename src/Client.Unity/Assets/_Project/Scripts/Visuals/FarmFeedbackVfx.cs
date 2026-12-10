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
}

using System.Collections.Generic;
using AF.Client.Core;
using AF.Client.UI;
using AF.Client.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AF.Client.Combat
{
    public class CombatFeedbackManager : MonoBehaviour
    {
        private class FloatingTextEntry
        {
            public TextMeshProUGUI Label;
            public RectTransform Rect;
            public Vector3 WorldPos;
            public float Age;
            public float Duration;
            public Color BaseColor;
        }

        private class TransientVfxEntry
        {
            public GameObject Go;
            public Renderer Renderer;
            public float Age;
            public float Duration;
            public Vector3 StartScale;
            public Vector3 EndScale;
            public float StartYaw;
            public float EndYaw;
            public Vector3 Velocity;
            public float Gravity;
            public Color BaseColor;
            public bool FaceCamera;
            public bool DestroyMeshOnEnd;
        }

        private static CombatFeedbackManager _instance;
        private static Mesh _crescentLightMesh;
        private static Mesh _crescentHeavyMesh;
        private static Mesh _whirlwindMesh;
        private static Mesh _hollowRingMesh;
        private static Mesh _billboardQuadMesh;

        public static CombatFeedbackManager Instance
        {
            get
            {
                if (_instance == null && Application.isPlaying)
                {
                    var go = new GameObject("AFCombatFeedbackManager");
                    DontDestroyOnLoad(go);
                    _instance = go.AddComponent<CombatFeedbackManager>();
                }
                return _instance;
            }
        }

        private float _hitstopTimer;
        private RectTransform _floatingLayer;
        private readonly List<FloatingTextEntry> _texts = new List<FloatingTextEntry>(24);
        private readonly List<TransientVfxEntry> _vfxList = new List<TransientVfxEntry>(48);

        public static bool IsHitstopActive => _instance != null && _instance._hitstopTimer > 0f;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        public static void TriggerHitstop(float duration)
        {
            if (!Application.isPlaying || Application.isBatchMode || duration <= 0f) return;
            var mgr = Instance;
            if (mgr != null)
            {
                mgr._hitstopTimer = Mathf.Max(mgr._hitstopTimer, Mathf.Min(duration, 0.12f));
            }
        }

        public static void TriggerHitstopForceForTest(float duration)
        {
            if (!Application.isPlaying || duration <= 0f) return;
            var mgr = Instance;
            if (mgr != null)
            {
                mgr._hitstopTimer = Mathf.Max(mgr._hitstopTimer, Mathf.Min(duration, 0.50f));
            }
        }

        public static void ClearHitstopForTest()
        {
            if (_instance != null)
            {
                _instance._hitstopTimer = 0f;
            }
        }

        public static void ShakeCamera(float intensity, float duration)
        {
            if (!Application.isPlaying || Camera.main == null) return;
            var camFollow = Camera.main.GetComponent<TopDownCameraFollow>();
            if (camFollow != null)
            {
                camFollow.AddShake(intensity, duration);
            }
        }

        public static void ShakeCameraDirectional(Vector3 worldImpulseDir, float intensity, float duration)
        {
            if (!Application.isPlaying || Camera.main == null) return;
            var camFollow = Camera.main.GetComponent<TopDownCameraFollow>();
            if (camFollow != null)
            {
                camFollow.AddDirectionalShake(worldImpulseDir, intensity, duration);
            }
        }

        public static void PulseCameraZoom(float amount, float duration)
        {
            if (!Application.isPlaying || Camera.main == null) return;
            var camFollow = Camera.main.GetComponent<TopDownCameraFollow>();
            if (camFollow != null)
            {
                camFollow.AddZoomPunch(amount, duration);
            }
        }

        public static void SpawnFloatingText(Vector3 worldPos, string text, Color color, float fontSize = 22f, float duration = 0.78f)
        {
            if (!Application.isPlaying || string.IsNullOrWhiteSpace(text)) return;
            var mgr = Instance;
            if (mgr == null) return;
            mgr.CreateFloatingTextInternal(worldPos, text, color, fontSize, duration);
        }

        public static Mesh BuildCrescentArcMesh(float innerRadius, float outerRadius, float arcDegrees, int segments = 18)
        {
            segments = Mathf.Max(6, segments);
            int vertCount = (segments + 1) * 2;
            var vertices = new Vector3[vertCount];
            var normals = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var triangles = new int[segments * 12]; // double-sided for crisp top-down visibility

            float halfRad = Mathf.Deg2Rad * Mathf.Clamp(arcDegrees, 20f, 220f) * 0.5f;
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float angle = Mathf.Lerp(-halfRad, halfRad, t);
                float sin = Mathf.Sin(angle);
                float cos = Mathf.Cos(angle);

                // Taper crescent width smoothly toward both tips (clamp >= 0 so Sin(PI) float epsilon never makes Pow NaN)
                float taper = Mathf.Max(0f, Mathf.Sin(t * Mathf.PI));
                float localOuter = Mathf.Lerp(innerRadius + 0.05f, outerRadius, Mathf.Pow(taper, 0.55f));

                int vIdx = i * 2;
                vertices[vIdx] = new Vector3(sin * innerRadius, 0f, cos * innerRadius);
                vertices[vIdx + 1] = new Vector3(sin * localOuter, 0f, cos * localOuter);
                normals[vIdx] = Vector3.up;
                normals[vIdx + 1] = Vector3.up;
                uvs[vIdx] = new Vector2(t, 0f);
                uvs[vIdx + 1] = new Vector2(t, 1f);
            }

            int triIdx = 0;
            for (int i = 0; i < segments; i++)
            {
                int a = i * 2;
                int b = a + 1;
                int c = a + 2;
                int d = a + 3;

                // Top face
                triangles[triIdx++] = a;
                triangles[triIdx++] = b;
                triangles[triIdx++] = c;
                triangles[triIdx++] = b;
                triangles[triIdx++] = d;
                triangles[triIdx++] = c;

                // Bottom face
                triangles[triIdx++] = a;
                triangles[triIdx++] = c;
                triangles[triIdx++] = b;
                triangles[triIdx++] = b;
                triangles[triIdx++] = c;
                triangles[triIdx++] = d;
            }

            var mesh = new Mesh { name = "AFCrescentSlashArc" };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh GetCrescentMesh(bool heavy)
        {
            if (heavy)
            {
                if (_crescentHeavyMesh == null) _crescentHeavyMesh = BuildCrescentArcMesh(0.45f, 1.0f, 155f, 20);
                return _crescentHeavyMesh;
            }

            if (_crescentLightMesh == null) _crescentLightMesh = BuildCrescentArcMesh(0.55f, 1.0f, 125f, 16);
            return _crescentLightMesh;
        }

        private static Mesh GetWhirlwindMesh()
        {
            if (_whirlwindMesh == null) _whirlwindMesh = BuildCrescentArcMesh(0.40f, 1.0f, 218f, 26);
            return _whirlwindMesh;
        }

        private static Material CreateGlowingSlashMaterial(Color color, float glowIntensity)
        {
            return AFVfxMaterialProvider.CreateGlowingSlashMaterial(color, glowIntensity);
        }

        public static Mesh BuildHollowRingMesh(float innerRatio = 0.72f, int segments = 32)
        {
            segments = Mathf.Max(12, segments);
            float inner = Mathf.Clamp(innerRatio, 0.15f, 0.94f);
            int vertCount = (segments + 1) * 2;
            var vertices = new Vector3[vertCount];
            var normals = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var triangles = new int[segments * 12];

            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float angle = t * Mathf.PI * 2f;
                float sin = Mathf.Sin(angle);
                float cos = Mathf.Cos(angle);

                int vi = i * 2;
                vertices[vi] = new Vector3(sin * inner, 0f, cos * inner);
                vertices[vi + 1] = new Vector3(sin, 0f, cos);
                normals[vi] = Vector3.up;
                normals[vi + 1] = Vector3.up;
                uvs[vi] = new Vector2(0.5f, 0f);
                uvs[vi + 1] = new Vector2(0.5f, 1f);
            }

            int ti = 0;
            for (int i = 0; i < segments; i++)
            {
                int a = i * 2;
                int b = a + 1;
                int c = a + 2;
                int d = a + 3;

                triangles[ti++] = a;
                triangles[ti++] = b;
                triangles[ti++] = c;
                triangles[ti++] = b;
                triangles[ti++] = d;
                triangles[ti++] = c;

                triangles[ti++] = a;
                triangles[ti++] = c;
                triangles[ti++] = b;
                triangles[ti++] = b;
                triangles[ti++] = c;
                triangles[ti++] = d;
            }

            var mesh = new Mesh { name = "AFHollowRing" };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh GetHollowRingMesh()
        {
            if (_hollowRingMesh == null) _hollowRingMesh = BuildHollowRingMesh(0.72f, 32);
            return _hollowRingMesh;
        }

        private static Mesh GetBillboardQuadMesh()
        {
            if (_billboardQuadMesh != null) return _billboardQuadMesh;
            var mesh = new Mesh { name = "AFBillboardQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f)
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0f, 1f)
            };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            _billboardQuadMesh = mesh;
            return _billboardQuadMesh;
        }

        public static void SpawnSlashArc(Vector3 origin, Vector3 forward, float radius, Color color, bool heavy = false, bool reverseSweep = false, int comboIndex = 0)
        {
            if (!Application.isPlaying) return;
            var mgr = Instance;
            if (mgr == null) return;

            Vector3 flatFwd = new Vector3(forward.x, 0f, forward.z);
            if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.forward;
            flatFwd.Normalize();

            var go = new GameObject("VFX_CrescentSlash");
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = GetCrescentMesh(heavy);
            var mr = go.AddComponent<MeshRenderer>();

            float baseYaw = Quaternion.LookRotation(flatFwd, Vector3.up).eulerAngles.y;
            float sweepOffset = heavy ? 46f : 34f;
            float startYaw = reverseSweep ? baseYaw + sweepOffset : baseYaw - sweepOffset;
            float endYaw = reverseSweep ? baseYaw - sweepOffset : baseYaw + sweepOffset;
            float rollDeg = comboIndex == 1 ? 20f : (comboIndex == 2 ? -8f : -22f);
            float heightY = comboIndex == 2 ? 1.02f : 0.94f;

            go.transform.position = origin + flatFwd * 0.16f + Vector3.up * heightY;
            go.transform.rotation = Quaternion.Euler(heavy ? 6f : 4f, startYaw, rollDeg);

            var glowMat = CreateGlowingSlashMaterial(color, heavy ? 2.4f : 1.9f);
            if (glowMat != null)
            {
                mr.sharedMaterial = glowMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            float arcScale = Mathf.Max(1.25f, radius * 0.86f);
            mgr.RegisterVfx(
                go,
                mr,
                color,
                new Vector3(arcScale * 0.84f, 1f, arcScale * 0.84f),
                new Vector3(arcScale * 1.15f, 1f, arcScale * 1.15f),
                heavy ? 0.21f : 0.14f,
                startYaw,
                endYaw);
        }

        public static void SpawnWhirlwindSpin(Vector3 origin, float radius, Color color, float duration = 0.28f)
        {
            if (!Application.isPlaying) return;
            var mgr = Instance;
            if (mgr == null) return;

            for (int ring = 0; ring < 2; ring++)
            {
                var go = new GameObject("VFX_WhirlwindSpin");
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = GetWhirlwindMesh();
                var mr = go.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;

                var glowMat = CreateGlowingSlashMaterial(color, 2.75f);
                if (glowMat != null) mr.sharedMaterial = glowMat;

                float startYaw = ring * 180f;
                go.transform.position = origin + Vector3.up * (0.88f + ring * 0.12f);
                go.transform.rotation = Quaternion.Euler(0f, startYaw, ring == 0 ? 8f : -8f);

                float scale = Mathf.Max(1.8f, radius * 1.12f);
                mgr.RegisterVfx(
                    go,
                    mr,
                    color,
                    new Vector3(scale * 0.85f, 1f, scale * 0.85f),
                    new Vector3(scale * 1.25f, 1f, scale * 1.25f),
                    duration,
                    startYaw,
                    startYaw + 310f);
            }
        }

        public static void SpawnSparkBurst(Vector3 pos, Vector3 direction, Color color, int count = 10, float speed = 8.5f, float duration = 0.26f)
        {
            if (!Application.isPlaying) return;
            var mgr = Instance;
            if (mgr == null) return;

            Vector3 baseDir = direction.sqrMagnitude > 0.01f ? direction.normalized : Vector3.up;
            var go = new GameObject("VFX_SparkBurstPS");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(baseDir, Vector3.up);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = Mathf.Max(0.15f, duration);
            main.startLifetime = new ParticleSystem.MinMaxCurve(duration * 0.72f, duration * 1.12f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.55f, speed * 1.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.gravityModifier = 1.4f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(32, count + 8);

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Max(1, count)) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = 0.06f;
            shape.angle = 52f;

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(color, 0.35f), new GradientColorKey(color * 0.7f, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.55f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = grad;

            var psRend = go.GetComponent<ParticleSystemRenderer>();
            psRend.renderMode = ParticleSystemRenderMode.Stretch;
            psRend.lengthScale = 2.4f;
            psRend.velocityScale = 0.14f;
            psRend.sharedMaterial = AFVfxMaterialProvider.GetAdditiveParticleMaterial(AFVfxMaterialProvider.SparkStreakTexture, 2.2f);
            psRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            psRend.receiveShadows = false;

            ps.Play(false);
            mgr.RegisterTransientCleanup(go, duration * 1.25f + 0.08f);
        }

        public static void SpawnDashAfterimage(Vector3 pos, Quaternion rot, Color tint, float duration = 0.22f)
        {
            if (!Application.isPlaying) return;
            var mgr = Instance;
            if (mgr == null) return;

            var go = new GameObject("VFX_DashAfterimageRing");
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = GetHollowRingMesh();
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sharedMaterial = CreateGlowingSlashMaterial(tint, 1.8f);
            go.transform.position = pos + Vector3.up * 0.12f;
            go.transform.rotation = rot;

            mgr.RegisterVfx(go, mr, tint, new Vector3(0.55f, 1f, 0.55f), new Vector3(1.15f, 1f, 1.15f), duration);
        }

        public static void SpawnGlintFlash(Vector3 pos, Color color, float maxScale = 1.6f, float duration = 0.20f)
        {
            if (!Application.isPlaying) return;
            var mgr = Instance;
            if (mgr == null) return;

            var go = new GameObject("VFX_GlintFlare");
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = GetBillboardQuadMesh();
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            Material mat = new Material(AFVfxMaterialProvider.GetAdditiveParticleMaterial(AFVfxMaterialProvider.StarFlare4PtTexture, 2.6f));
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            mat.color = color;
            mr.sharedMaterial = mat;

            go.transform.position = pos;
            OrientToMainCamera(go.transform);
            mgr.RegisterVfx(
                go,
                mr,
                color,
                Vector3.one * 0.25f,
                Vector3.one * (maxScale * 1.35f),
                duration,
                faceCamera: true);
        }

        public static void SpawnImpactBurst(Vector3 pos, Color color, float maxScale = 1.4f, float duration = 0.25f)
        {
            if (!Application.isPlaying) return;
            var mgr = Instance;
            if (mgr == null) return;

            // 1. Soft additive radial glow flash
            var flashGo = new GameObject("VFX_ImpactFlash");
            var mf = flashGo.AddComponent<MeshFilter>();
            mf.sharedMesh = GetBillboardQuadMesh();
            var mr = flashGo.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            Material mat = new Material(AFVfxMaterialProvider.GetAdditiveParticleMaterial(AFVfxMaterialProvider.SoftGlowTexture, 2.4f));
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            mat.color = color;
            mr.sharedMaterial = mat;

            flashGo.transform.position = pos;
            OrientToMainCamera(flashGo.transform);
            mgr.RegisterVfx(
                flashGo,
                mr,
                color,
                Vector3.one * (maxScale * 0.35f),
                Vector3.one * (maxScale * 1.25f),
                duration * 0.72f,
                faceCamera: true);

            // 2. Outward ember burst particle system
            var emberGo = new GameObject("VFX_ImpactEmbersPS");
            emberGo.transform.position = pos;
            var ps = emberGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = Mathf.Max(0.14f, duration);
            main.startLifetime = new ParticleSystem.MinMaxCurve(duration * 0.65f, duration);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.2f * maxScale, 6.2f * maxScale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f * Mathf.Clamp(maxScale, 0.8f, 1.8f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 24;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(Mathf.RoundToInt(8f * maxScale), 8, 16)) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.08f;

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(color, 0.4f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = grad;

            var psRend = emberGo.GetComponent<ParticleSystemRenderer>();
            psRend.renderMode = ParticleSystemRenderMode.Billboard;
            psRend.sharedMaterial = AFVfxMaterialProvider.GetAdditiveParticleMaterial(AFVfxMaterialProvider.SoftGlowTexture, 2.0f);
            psRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            psRend.receiveShadows = false;

            ps.Play(false);
            mgr.RegisterTransientCleanup(emberGo, duration + 0.08f);
        }

        public static void SpawnShockwaveRing(Vector3 pos, Color color, float radius, float duration = 0.34f, bool alignToGround = true)
        {
            if (!Application.isPlaying) return;
            var mgr = Instance;
            if (mgr == null) return;

            var go = new GameObject("VFX_ShockwaveRing");
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = GetHollowRingMesh();
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sharedMaterial = CreateGlowingSlashMaterial(color, 2.4f);

            go.transform.position = alignToGround ? new Vector3(pos.x, 0.08f, pos.z) : pos;
            if (!alignToGround && Camera.main != null)
            {
                Vector3 toCam = (Camera.main.transform.position - pos).normalized;
                if (toCam.sqrMagnitude > 0.001f)
                {
                    go.transform.rotation = Quaternion.FromToRotation(Vector3.up, toCam);
                }
            }

            Vector3 startScale = Vector3.one * Mathf.Max(0.25f, radius * 0.45f);
            Vector3 endScale = Vector3.one * Mathf.Max(0.50f, radius * 1.35f);
            mgr.RegisterVfx(go, mr, color, startScale, endScale, duration);
        }

        public static void SpawnParryClashVfx(Vector3 pos, Vector3 forward, bool isBossBreak)
        {
            if (!Application.isPlaying) return;
            SpawnGlintFlash(pos, new Color(1f, 0.96f, 0.65f, 1f), isBossBreak ? 2.2f : 1.75f, 0.22f);
            SpawnShockwaveRing(pos, new Color(1f, 0.85f, 0.26f, 0.95f), isBossBreak ? 2.35f : 1.45f, 0.26f, alignToGround: false);
            SpawnSparkBurst(pos, forward, new Color(1f, 0.86f, 0.24f, 1f), isBossBreak ? 28 : 16, isBossBreak ? 13f : 10.5f, 0.32f);
        }

        public static void SpawnBlockClashVfx(Vector3 pos, Vector3 forward)
        {
            if (!Application.isPlaying) return;
            SpawnShockwaveRing(pos, new Color(0.72f, 0.90f, 1f, 0.85f), 0.95f, 0.18f, alignToGround: false);
            SpawnSparkBurst(pos, forward, new Color(0.78f, 0.92f, 1f, 1f), 12, 8.5f, 0.22f);
        }

        public static void SpawnChargedSlamVfx(Vector3 pos, Vector3 forward)
        {
            if (!Application.isPlaying) return;
            SpawnShockwaveRing(pos, new Color(1f, 0.66f, 0.18f, 0.95f), 3.1f, 0.36f, alignToGround: true);
            SpawnShockwaveRing(pos, new Color(1f, 0.92f, 0.45f, 0.95f), 1.8f, 0.24f, alignToGround: true);
            SpawnDustCloudPS(pos + Vector3.up * 0.15f, new Color(0.78f, 0.72f, 0.64f, 0.52f), 14, 4.5f, 0.45f);
            SpawnSparkBurst(pos + Vector3.up * 0.30f, Vector3.up + forward * 0.4f, new Color(1f, 0.72f, 0.20f, 1f), 22, 10f, 0.36f);
        }

        public static void SpawnSpellExplosionVfx(Vector3 pos, int spellTier, Color color)
        {
            if (!Application.isPlaying) return;
            if (spellTier <= 0)
            {
                SpawnImpactBurst(pos, color, 1.35f, 0.22f);
                SpawnGlintFlash(pos, Color.Lerp(color, Color.white, 0.5f), 1.35f, 0.18f);
                SpawnSparkBurst(pos, Vector3.up, color, 12, 7.5f, 0.24f);
            }
            else if (spellTier == 1)
            {
                SpawnImpactBurst(pos, color, 1.85f, 0.28f);
                SpawnShockwaveRing(pos, color, 1.55f, 0.24f, alignToGround: false);
                SpawnDustCloudPS(pos, new Color(0.45f, 0.38f, 0.34f, 0.55f), 10, 3.8f, 0.38f);
                SpawnSparkBurst(pos, Vector3.up, color, 18, 9.5f, 0.30f);
            }
            else
            {
                SpawnImpactBurst(pos, color, 2.35f, 0.32f);
                SpawnShockwaveRing(pos, color, 2.4f, 0.32f, alignToGround: true);
                SpawnShockwaveRing(pos, Color.Lerp(color, Color.white, 0.4f), 1.7f, 0.26f, alignToGround: false);
                SpawnGlintFlash(pos, Color.white, 2.1f, 0.24f);
                SpawnSparkBurst(pos, Vector3.up, color, 26, 11.5f, 0.36f);
            }
        }

        public static void SpawnArrowImpactVfx(Vector3 pos, Vector3 hitDir, bool fullDraw)
        {
            if (!Application.isPlaying) return;
            SpawnDustCloudPS(pos, new Color(0.82f, 0.80f, 0.76f, 0.48f), fullDraw ? 8 : 5, 2.8f, 0.26f);
            SpawnSparkBurst(
                pos,
                -hitDir,
                fullDraw ? new Color(1f, 0.90f, 0.45f, 1f) : new Color(0.85f, 0.95f, 1f, 1f),
                fullDraw ? 12 : 7,
                fullDraw ? 9f : 6.5f,
                0.20f);
        }

        private static void SpawnDustCloudPS(Vector3 pos, Color color, int count, float speed, float duration)
        {
            var mgr = Instance;
            if (mgr == null) return;

            var go = new GameObject("VFX_DustCloudPS");
            go.transform.position = pos;

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = Mathf.Max(0.15f, duration);
            main.startLifetime = new ParticleSystem.MinMaxCurve(duration * 0.70f, duration * 1.10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.56f);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(20, count + 4);

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Max(1, count)) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.25f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(1f, 1.55f)));

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(color.a, 0f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = grad;

            var psRend = go.GetComponent<ParticleSystemRenderer>();
            psRend.renderMode = ParticleSystemRenderMode.Billboard;
            psRend.sharedMaterial = AFVfxMaterialProvider.GetAlphaParticleMaterial(AFVfxMaterialProvider.DustPuffTexture);
            psRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            psRend.receiveShadows = false;

            ps.Play(false);
            mgr.RegisterTransientCleanup(go, duration * 1.15f + 0.08f);
        }

        private static void OrientToMainCamera(Transform t)
        {
            if (t == null || Camera.main == null) return;
            Vector3 toCam = Camera.main.transform.position - t.position;
            if (toCam.sqrMagnitude > 0.0001f)
            {
                t.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up);
            }
        }

        private void RegisterTransientCleanup(GameObject go, float duration)
        {
            _vfxList.Add(new TransientVfxEntry
            {
                Go = go,
                Renderer = null,
                Age = 0f,
                Duration = Mathf.Max(0.05f, duration),
                StartScale = go.transform.localScale,
                EndScale = go.transform.localScale,
                BaseColor = Color.white
            });
        }

        private void RegisterVfx(
            GameObject go,
            Renderer r,
            Color color,
            Vector3 startScale,
            Vector3 endScale,
            float duration,
            float startYaw = 0f,
            float endYaw = 0f,
            Vector3 velocity = default,
            float gravity = 0f,
            bool faceCamera = false)
        {
            go.transform.localScale = startScale;
            if (r != null)
            {
                var sharedMat = r.sharedMaterial;
                string shaderName = sharedMat != null && sharedMat.shader != null ? sharedMat.shader.name : string.Empty;
                if (sharedMat == null
                    || string.IsNullOrEmpty(shaderName)
                    || string.Equals(shaderName, "Standard", System.StringComparison.Ordinal)
                    || string.Equals(shaderName, "Hidden/InternalErrorShader", System.StringComparison.Ordinal))
                {
                    Shader urpShader = Shader.Find("Universal Render Pipeline/Unlit")
                                       ?? Shader.Find("Universal Render Pipeline/Lit")
                                       ?? Shader.Find("AF/StylizedToon");
                    if (urpShader != null)
                    {
                        r.sharedMaterial = new Material(urpShader);
                    }
                }

                var mat = r.material;
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", color * 1.4f);
                }
                mat.color = color;
            }

            _vfxList.Add(new TransientVfxEntry
            {
                Go = go,
                Renderer = r,
                Age = 0f,
                Duration = Mathf.Max(0.05f, duration),
                StartScale = startScale,
                EndScale = endScale,
                StartYaw = startYaw,
                EndYaw = endYaw,
                Velocity = velocity,
                Gravity = gravity,
                BaseColor = color,
                FaceCamera = faceCamera
            });
        }

        private void CreateFloatingTextInternal(Vector3 worldPos, string text, Color color, float fontSize, float duration)
        {
            EnsureFloatingLayer();
            if (_floatingLayer == null) return;

            var go = new GameObject("FloatingCombatText");
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(_floatingLayer, false);
            rt.sizeDelta = new Vector2(280f, 44f);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            var font = AFUiTheme.GetBoldFont();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;

            _texts.Add(new FloatingTextEntry
            {
                Label = tmp,
                Rect = rt,
                WorldPos = worldPos + Vector3.up * 1.4f,
                Age = 0f,
                Duration = Mathf.Max(0.2f, duration),
                BaseColor = color
            });
        }

        private void EnsureFloatingLayer()
        {
            if (_floatingLayer != null) return;

            var uiRoot = GameObject.Find("AFUIRoot");
            if (uiRoot == null)
            {
                uiRoot = AFUiTheme.BuildUIRoot();
            }

            if (uiRoot == null) return;

            var existing = uiRoot.transform.Find("FloatingCombatTextLayer") as RectTransform;
            if (existing != null)
            {
                _floatingLayer = existing;
                return;
            }

            var layer = AFUiTheme.CreateRect(uiRoot.transform as RectTransform, "FloatingCombatTextLayer");
            AFUiTheme.Stretch(layer);
            layer.SetAsFirstSibling();
            _floatingLayer = layer;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_hitstopTimer > 0f)
            {
                _hitstopTimer = Mathf.Max(0f, _hitstopTimer - dt);
            }

            for (int i = _vfxList.Count - 1; i >= 0; i--)
            {
                var v = _vfxList[i];
                if (v.Go == null)
                {
                    _vfxList.RemoveAt(i);
                    continue;
                }

                v.Age += dt;
                float t = Mathf.Clamp01(v.Age / v.Duration);
                float easeT = 1f - Mathf.Pow(1f - t, 2.2f);
                v.Go.transform.localScale = Vector3.Lerp(v.StartScale, v.EndScale, easeT);

                if (Mathf.Abs(v.EndYaw - v.StartYaw) > 0.01f)
                {
                    Vector3 euler = v.Go.transform.eulerAngles;
                    euler.y = Mathf.LerpAngle(v.StartYaw, v.EndYaw, easeT);
                    v.Go.transform.eulerAngles = euler;
                }

                if (v.Velocity.sqrMagnitude > 0.001f || v.Gravity > 0f)
                {
                    v.Velocity.y -= v.Gravity * dt;
                    v.Velocity *= Mathf.Clamp01(1f - dt * 2.2f);
                    v.Go.transform.position += v.Velocity * dt;
                    if (v.Velocity.sqrMagnitude > 0.01f)
                    {
                        v.Go.transform.rotation = Quaternion.LookRotation(v.Velocity.normalized, Vector3.up);
                    }
                }

                if (v.FaceCamera)
                {
                    OrientToMainCamera(v.Go.transform);
                }

                if (v.Renderer != null)
                {
                    Color c = v.BaseColor;
                    c.a = Mathf.Lerp(v.BaseColor.a, 0f, t);
                    var mat = v.Renderer.material;
                    if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                    mat.color = c;
                }

                if (v.Age >= v.Duration)
                {
                    Destroy(v.Go);
                    _vfxList.RemoveAt(i);
                }
            }

            var cam = Camera.main;
            for (int i = _texts.Count - 1; i >= 0; i--)
            {
                var entry = _texts[i];
                if (entry.Label == null || entry.Rect == null)
                {
                    _texts.RemoveAt(i);
                    continue;
                }

                entry.Age += dt;
                if (entry.Age >= entry.Duration)
                {
                    Destroy(entry.Label.gameObject);
                    _texts.RemoveAt(i);
                    continue;
                }

                float t = Mathf.Clamp01(entry.Age / entry.Duration);
                Vector3 pos = entry.WorldPos + Vector3.up * (t * 1.4f);
                if (cam != null)
                {
                    Vector3 screenPos = cam.WorldToScreenPoint(pos);
                    if (screenPos.z > 0f)
                    {
                        entry.Rect.position = screenPos;
                    }
                }
                Color c = entry.BaseColor;
                c.a = Mathf.Clamp01(1f - Mathf.Pow(t, 1.8f));
                entry.Label.color = c;
            }
        }

        private static void DestroyImmediateSafeCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
        }
    }
}

using System.Collections.Generic;
using AF.Client.Core;
using AF.Client.UI;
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
            public bool DestroyMeshOnEnd;
        }

        private static CombatFeedbackManager _instance;
        private static Mesh _crescentLightMesh;
        private static Mesh _crescentHeavyMesh;
        private static Mesh _whirlwindMesh;
        private static Mesh _sparkQuadMesh;
        private static Texture2D _slashEnergyTex;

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

        public static void ShakeCamera(float intensity, float duration)
        {
            if (!Application.isPlaying || Camera.main == null) return;
            var camFollow = Camera.main.GetComponent<TopDownCameraFollow>();
            if (camFollow != null)
            {
                camFollow.AddShake(intensity, duration);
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

        private static Texture2D GetSlashEnergyTexture()
        {
            if (_slashEnergyTex != null) return _slashEnergyTex;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
            var pixels = new Color[s * s];
            for (int y = 0; y < s; y++)
            {
                float ny = (float)y / s;
                float core = Mathf.Sin(ny * Mathf.PI);
                for (int x = 0; x < s; x++)
                {
                    float nx = (float)x / s;
                    float streak = Mathf.PerlinNoise(nx * 3.5f + 2.1f, ny * 10f + 5.7f);
                    float a = Mathf.Clamp01(core * (0.45f + 0.55f * streak));
                    pixels[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            _slashEnergyTex = tex;
            return _slashEnergyTex;
        }

        private static Material CreateGlowingSlashMaterial(Color color, float glowIntensity)
        {
            Shader glowShader = Shader.Find("AF/GlowingSlashVfx");
            if (glowShader != null)
            {
                var mat = new Material(glowShader);
                mat.SetTexture("_MainTex", GetSlashEnergyTexture());
                mat.SetColor("_Color", color);
                mat.SetVector("_ScrollSpeed", new Vector4(-2.4f, 0.35f, 0f, 0f));
                mat.SetFloat("_GlowIntensity", glowIntensity);
                return mat;
            }
            return null;
        }

        private static Mesh GetSparkShardMesh()
        {
            if (_sparkQuadMesh != null) return _sparkQuadMesh;
            var mesh = new Mesh { name = "AFSparkShard" };
            mesh.vertices = new[]
            {
                new Vector3(0f, 0f, 0.5f),
                new Vector3(0.09f, 0f, 0f),
                new Vector3(0f, 0f, -0.3f),
                new Vector3(-0.09f, 0f, 0f),
                new Vector3(0f, 0.08f, 0f),
                new Vector3(0f, -0.08f, 0f)
            };
            mesh.triangles = new[]
            {
                0, 1, 4,  1, 2, 4,  2, 3, 4,  3, 0, 4,
                0, 4, 1,  1, 5, 2,  2, 5, 3,  3, 5, 0
            };
            mesh.RecalculateNormals();
            _sparkQuadMesh = mesh;
            return _sparkQuadMesh;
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
            var shardMesh = GetSparkShardMesh();

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("VFX_Spark");
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = shardMesh;
                var mr = go.AddComponent<MeshRenderer>();

                Vector3 jitter = Random.insideUnitSphere;
                jitter.y = Mathf.Abs(jitter.y) * 0.8f + 0.15f;
                Vector3 vel = (baseDir * 0.55f + jitter).normalized * Random.Range(speed * 0.55f, speed * 1.25f);

                go.transform.position = pos;
                go.transform.rotation = Quaternion.LookRotation(vel, Vector3.up);

                mgr.RegisterVfx(
                    go,
                    mr,
                    color,
                    new Vector3(1.1f, 1.1f, 1.5f),
                    new Vector3(0.05f, 0.05f, 0.15f),
                    duration * Random.Range(0.75f, 1.15f),
                    velocity: vel,
                    gravity: 16f);
            }
        }

        public static void SpawnDashAfterimage(Vector3 pos, Quaternion rot, Color tint, float duration = 0.22f)
        {
            if (!Application.isPlaying) return;
            var mgr = Instance;
            if (mgr == null) return;

            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "VFX_DashAfterimage";
            DestroyImmediateSafeCollider(go);
            go.transform.position = pos;
            go.transform.rotation = rot;

            var mr = go.GetComponent<Renderer>();
            mgr.RegisterVfx(
                go,
                mr,
                tint,
                new Vector3(0.72f, 0.88f, 0.72f),
                new Vector3(0.45f, 0.78f, 0.45f),
                duration);
        }

        public static void SpawnGlintFlash(Vector3 pos, Color color, float maxScale = 1.6f, float duration = 0.20f)
        {
            if (!Application.isPlaying) return;
            var mgr = Instance;
            if (mgr == null) return;

            // Crossed 4-point star glint for Dark Souls parry / unparryable timing signal
            for (int bar = 0; bar < 2; bar++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "VFX_GlintStar";
                DestroyImmediateSafeCollider(go);
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(0f, 0f, bar == 0 ? 0f : 90f);

                var mr = go.GetComponent<Renderer>();
                Vector3 startS = new Vector3(0.12f, 0.10f, 0.12f);
                Vector3 endS = new Vector3(maxScale, 0.07f, 0.12f);
                mgr.RegisterVfx(go, mr, color, startS, endS, duration);
            }
        }

        public static void SpawnImpactBurst(Vector3 pos, Color color, float maxScale = 1.4f, float duration = 0.25f)
        {
            if (!Application.isPlaying) return;
            var mgr = Instance;
            if (mgr == null) return;

            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "VFX_Burst";
            DestroyImmediateSafeCollider(go);
            go.transform.position = pos;
            var mr = go.GetComponent<Renderer>();
            mgr.RegisterVfx(go, mr, color, Vector3.one * 0.25f, Vector3.one * maxScale, duration);
        }

        public static void SpawnShockwaveRing(Vector3 pos, Color color, float radius, float duration = 0.34f)
        {
            if (!Application.isPlaying) return;
            var mgr = Instance;
            if (mgr == null) return;

            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "VFX_Shockwave";
            DestroyImmediateSafeCollider(go);
            go.transform.position = new Vector3(pos.x, 0.08f, pos.z);
            float diameter = radius * 2f;
            var mr = go.GetComponent<Renderer>();
            mgr.RegisterVfx(go, mr, color, new Vector3(0.8f, 0.04f, 0.8f), new Vector3(diameter, 0.02f, diameter), duration);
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
            float gravity = 0f)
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
                BaseColor = color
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

                if (v.Renderer != null)
                {
                    Color c = v.BaseColor;
                    c.a = Mathf.Lerp(v.BaseColor.a, 0f, t);
                    var mat = v.Renderer.material;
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

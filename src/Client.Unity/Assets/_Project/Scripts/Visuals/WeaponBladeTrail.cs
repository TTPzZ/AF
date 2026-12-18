using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AF.Client.Visuals
{
    /// <summary>
    /// Renders a smooth world-space ribbon trail directly from the weapon's real hilt and blade tip transforms.
    /// </summary>
    public class WeaponBladeTrail : MonoBehaviour
    {
        private struct TrailSlice
        {
            public Vector3 BasePos;
            public Vector3 TipPos;
            public float SpawnTime;
        }

        private const int MaxSlices = 36;
        private const float MinTipMoveDistance = 0.015f;

        private readonly List<TrailSlice> _slices = new List<TrailSlice>(MaxSlices);

        private Vector3 _localBase = new Vector3(0f, 0.12f, 0f);
        private Vector3 _localTip = new Vector3(0f, 0.88f, 0f);
        private Color _baseColor = new Color(0.85f, 0.95f, 1.0f, 0.9f);
        private float _trailLifetimeSec = 0.16f;
        private bool _isEmitting;

        private GameObject _meshGo;
        private Mesh _mesh;
        private MeshRenderer _meshRenderer;
        private Material _material;
        private Texture2D _fallbackTex;

        public bool IsEmitting => _isEmitting;

        public void ConfigureBlade(Vector3 localBase, Vector3 localTip, Color color, float trailLifetimeSec = 0.16f)
        {
            _localBase = localBase;
            _localTip = localTip;
            _baseColor = color;
            _trailLifetimeSec = Mathf.Clamp(trailLifetimeSec, 0.06f, 0.45f);
            ApplyMaterialColor(_baseColor);
        }

        public void SetEmitting(bool emitting, Color? overrideColor = null)
        {
            if (overrideColor.HasValue)
            {
                _baseColor = overrideColor.Value;
                ApplyMaterialColor(_baseColor);
            }

            if (_isEmitting == emitting)
            {
                if (emitting) EnsureMeshObjects();
                return;
            }

            _isEmitting = emitting;
            if (emitting)
            {
                EnsureMeshObjects();
                AppendCurrentSlice(force: true);
            }
        }

        public void ClearTrail()
        {
            _isEmitting = false;
            _slices.Clear();
            if (_mesh != null)
            {
                _mesh.Clear();
            }
            if (_meshRenderer != null)
            {
                _meshRenderer.enabled = false;
            }
        }

        private void OnDisable()
        {
            ClearTrail();
        }

        private void OnDestroy()
        {
            if (_meshGo != null)
            {
                Destroy(_meshGo);
                _meshGo = null;
            }
            if (_mesh != null)
            {
                Destroy(_mesh);
                _mesh = null;
            }
            if (_material != null)
            {
                Destroy(_material);
                _material = null;
            }
            if (_fallbackTex != null)
            {
                Destroy(_fallbackTex);
                _fallbackTex = null;
            }
        }

        private void LateUpdate()
        {
            if (_slices.Count == 0 && !_isEmitting)
            {
                return;
            }

            float now = Time.time;
            for (int i = _slices.Count - 1; i >= 0; i--)
            {
                if (now - _slices[i].SpawnTime > _trailLifetimeSec)
                {
                    _slices.RemoveAt(i);
                }
            }

            if (_isEmitting && gameObject.activeInHierarchy)
            {
                AppendCurrentSlice(force: false);
            }

            RebuildMesh(now);
        }

        private void AppendCurrentSlice(bool force)
        {
            Vector3 worldBase = transform.TransformPoint(_localBase);
            Vector3 worldTip = transform.TransformPoint(_localTip);

            if (!force && _slices.Count > 0)
            {
                var prev = _slices[_slices.Count - 1];
                if (Vector3.SqrMagnitude(worldTip - prev.TipPos) < MinTipMoveDistance * MinTipMoveDistance
                    && Vector3.SqrMagnitude(worldBase - prev.BasePos) < MinTipMoveDistance * MinTipMoveDistance)
                {
                    return;
                }
            }

            if (_slices.Count >= MaxSlices)
            {
                _slices.RemoveAt(0);
            }

            _slices.Add(new TrailSlice
            {
                BasePos = worldBase,
                TipPos = worldTip,
                SpawnTime = Time.time
            });
        }

        private void EnsureMeshObjects()
        {
            if (_meshGo != null) return;

            _meshGo = new GameObject($"BladeTrailMesh_{gameObject.name}");
            var mf = _meshGo.AddComponent<MeshFilter>();
            _mesh = new Mesh { name = $"TrailMesh_{gameObject.name}" };
            _mesh.MarkDynamic();
            mf.sharedMesh = _mesh;

            _meshRenderer = _meshGo.AddComponent<MeshRenderer>();
            _meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _meshRenderer.receiveShadows = false;
            _meshRenderer.enabled = false;

            Shader shader = Shader.Find("AF/GlowingSlashVfx")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Sprites/Default");
            if (shader != null)
            {
                _material = new Material(shader);
                if (_material.HasProperty("_MainTex"))
                {
                    _material.SetTexture("_MainTex", CreateStreakTexture());
                }
                if (_material.HasProperty("_ScrollSpeed"))
                {
                    _material.SetVector("_ScrollSpeed", new Vector4(-1.8f, 0.1f, 0f, 0f));
                }
                if (_material.HasProperty("_GlowIntensity"))
                {
                    _material.SetFloat("_GlowIntensity", 2.35f);
                }
                ApplyMaterialColor(_baseColor);
                _meshRenderer.sharedMaterial = _material;
            }
        }

        private void ApplyMaterialColor(Color col)
        {
            if (_material == null) return;
            if (_material.HasProperty("_Color")) _material.SetColor("_Color", col);
            if (_material.HasProperty("_BaseColor")) _material.SetColor("_BaseColor", col);
            _material.color = col;
        }

        private Texture2D CreateStreakTexture()
        {
            if (_fallbackTex != null) return _fallbackTex;
            const int w = 32;
            const int h = 32;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var cols = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                float tipBias = Mathf.Lerp(0.32f, 1.0f, Mathf.Pow(v, 0.7f));
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / (w - 1);
                    float edge = Mathf.Sin(u * Mathf.PI);
                    float a = Mathf.Clamp01(tipBias * (0.35f + 0.65f * edge));
                    cols[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            _fallbackTex = tex;
            return _fallbackTex;
        }

        private void RebuildMesh(float now)
        {
            if (_mesh == null || _meshRenderer == null) return;
            int count = _slices.Count;
            if (count < 2)
            {
                _meshRenderer.enabled = false;
                _mesh.Clear();
                return;
            }

            _meshRenderer.enabled = true;

            int vertCount = count * 2;
            var vertices = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var colors = new Color[vertCount];
            var triangles = new int[(count - 1) * 12];

            for (int i = 0; i < count; i++)
            {
                var s = _slices[i];
                float age01 = Mathf.Clamp01((now - s.SpawnTime) / _trailLifetimeSec);
                float fade = Mathf.Pow(1f - age01, 1.35f);
                float u = (float)i / (count - 1);

                int vi = i * 2;
                vertices[vi] = s.BasePos;
                vertices[vi + 1] = s.TipPos;
                uvs[vi] = new Vector2(u, 0f);
                uvs[vi + 1] = new Vector2(u, 1f);

                Color baseCol = _baseColor;
                baseCol.a *= fade * 0.42f;
                Color tipCol = _baseColor;
                tipCol.a *= fade;
                colors[vi] = baseCol;
                colors[vi + 1] = tipCol;
            }

            int ti = 0;
            for (int i = 0; i < count - 1; i++)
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

            _mesh.Clear();
            _mesh.vertices = vertices;
            _mesh.uv = uvs;
            _mesh.colors = colors;
            _mesh.triangles = triangles;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
        }
    }
}

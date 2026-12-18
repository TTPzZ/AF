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
        private readonly List<TrailSlice> _ribbonSamples = new List<TrailSlice>(MaxSlices * 2);

        private Vector3 _localBase = new Vector3(0f, 0.12f, 0f);
        private Vector3 _localTip = new Vector3(0f, 0.88f, 0f);
        private Color _baseColor = new Color(0.85f, 0.95f, 1.0f, 0.9f);
        private float _trailLifetimeSec = 0.16f;
        private bool _isEmitting;

        private GameObject _meshGo;
        private Mesh _mesh;
        private MeshRenderer _meshRenderer;
        private Material _material;

        public bool IsEmitting => _isEmitting;

        public void GetBladeWorldSegment(out Vector3 baseWorld, out Vector3 tipWorld)
        {
            baseWorld = transform.TransformPoint(_localBase);
            tipWorld = transform.TransformPoint(_localTip);
        }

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

            _material = AFVfxMaterialProvider.CreateGlowingSlashMaterial(_baseColor, 2.25f);
            if (_material != null)
            {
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

        private static Vector3 EvalCatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                (2f * p1)
                + (-p0 + p2) * t
                + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
                + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        private void RebuildMesh(float now)
        {
            if (_mesh == null || _meshRenderer == null) return;
            int rawCount = _slices.Count;
            if (rawCount < 2)
            {
                _meshRenderer.enabled = false;
                _mesh.Clear();
                return;
            }

            _ribbonSamples.Clear();
            if (rawCount >= 3)
            {
                for (int i = 0; i < rawCount - 1; i++)
                {
                    var s0 = _slices[Mathf.Max(0, i - 1)];
                    var s1 = _slices[i];
                    var s2 = _slices[i + 1];
                    var s3 = _slices[Mathf.Min(rawCount - 1, i + 2)];

                    _ribbonSamples.Add(s1);
                    _ribbonSamples.Add(new TrailSlice
                    {
                        BasePos = EvalCatmullRom(s0.BasePos, s1.BasePos, s2.BasePos, s3.BasePos, 0.5f),
                        TipPos = EvalCatmullRom(s0.TipPos, s1.TipPos, s2.TipPos, s3.TipPos, 0.5f),
                        SpawnTime = Mathf.Lerp(s1.SpawnTime, s2.SpawnTime, 0.5f)
                    });
                }
                _ribbonSamples.Add(_slices[rawCount - 1]);
            }
            else
            {
                for (int i = 0; i < rawCount; i++) _ribbonSamples.Add(_slices[i]);
            }

            int count = _ribbonSamples.Count;
            _meshRenderer.enabled = true;

            int vertCount = count * 2;
            var vertices = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var colors = new Color[vertCount];
            var triangles = new int[(count - 1) * 12];

            for (int i = 0; i < count; i++)
            {
                var s = _ribbonSamples[i];
                float age01 = Mathf.Clamp01((now - s.SpawnTime) / _trailLifetimeSec);
                float fade = Mathf.Pow(1f - age01, 1.45f);
                float u = (float)i / (count - 1);
                float endTaper = Mathf.Clamp01(u / 0.15f) * Mathf.Clamp01((1f - u) / 0.10f);
                float arcFade = fade * Mathf.Lerp(0.18f, 1.0f, endTaper);

                int vi = i * 2;
                vertices[vi] = s.BasePos;
                vertices[vi + 1] = s.TipPos;
                uvs[vi] = new Vector2(u, 0f);
                uvs[vi + 1] = new Vector2(u, 1f);

                Color baseCol = _baseColor;
                baseCol.a *= arcFade * 0.20f;
                Color tipCol = _baseColor;
                tipCol.a *= arcFade * 0.95f;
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

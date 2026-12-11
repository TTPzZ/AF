using AF.Client.Core;
using AF.Client.Homestead;
using AF.Shared.Enums;
using UnityEngine;

namespace AF.Client.Combat
{
    public class GroundSkillIndicator : MonoBehaviour
    {
        private PlayerCombatController _player;
        private HomesteadBuildModeController _buildMode;
        private GameObject _meshGo;
        private MeshFilter _mf;
        private MeshRenderer _mr;
        private Material _mat;
        private Mesh _arcLightMesh;
        private Mesh _arcHeavyMesh;
        private Mesh _laneArrowMesh;
        private WeaponArchetype _lastArchetype = (WeaponArchetype)(-1);
        private bool _settingEnabled = true;

        private void Awake()
        {
            EnsureBuilt();
        }

        private void OnEnable()
        {
            _settingEnabled = ClientRuntimeConfig.LoadShowGroundIndicator();
            ClientRuntimeConfig.GroundIndicatorSettingChanged += OnSettingChanged;
        }

        private void OnDisable()
        {
            ClientRuntimeConfig.GroundIndicatorSettingChanged -= OnSettingChanged;
        }

        private void OnDestroy()
        {
            if (_arcLightMesh != null) Destroy(_arcLightMesh);
            if (_arcHeavyMesh != null) Destroy(_arcHeavyMesh);
            if (_laneArrowMesh != null) Destroy(_laneArrowMesh);
            if (_mat != null) Destroy(_mat);
        }

        private void OnSettingChanged(bool enabled)
        {
            _settingEnabled = enabled;
        }

        public void EnsureBuilt()
        {
            if (_meshGo != null) return;

            _player = GetComponent<PlayerCombatController>();
            _meshGo = new GameObject("SkillIndicatorVisual");
            _meshGo.transform.SetParent(transform, false);
            _meshGo.transform.localPosition = Vector3.zero;

            _mf = _meshGo.AddComponent<MeshFilter>();
            _mr = _meshGo.AddComponent<MeshRenderer>();
            _mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _mr.receiveShadows = false;

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Standard");
            if (shader != null)
            {
                _mat = new Material(shader);
                if (_mat.HasProperty("_Surface")) _mat.SetFloat("_Surface", 1f);
                _mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _mat.SetInt("_ZWrite", 0);
                _mat.renderQueue = 2990;
                _mr.sharedMaterial = _mat;
            }

            _arcLightMesh = BuildSectorMesh(0.45f, 2.95f, 95f, 18);
            _arcHeavyMesh = BuildSectorMesh(0.50f, 3.55f, 138f, 22);
            _laneArrowMesh = BuildSkillshotLaneMesh(0.88f, 9.4f);
            _meshGo.SetActive(false);
        }

        private void LateUpdate()
        {
            if (_meshGo == null || _player == null) return;

            if (_buildMode == null) _buildMode = FindFirstObjectByType<HomesteadBuildModeController>();
            bool buildActive = _buildMode != null && _buildMode.IsBuildModeActive;
            bool shouldShow = _settingEnabled && _player.IsLocalControlActive && !_player.CombatModel.IsDead && !buildActive;

            if (_meshGo.activeSelf != shouldShow)
            {
                _meshGo.SetActive(shouldShow);
            }
            if (!shouldShow) return;

            Vector3 flatAim = _player.AimDirection;
            flatAim.y = 0f;
            if (flatAim.sqrMagnitude < 0.01f) flatAim = transform.forward;
            flatAim.y = 0f;
            if (flatAim.sqrMagnitude < 0.01f) flatAim = Vector3.forward;

            Vector3 worldGroundPos = transform.position;
            worldGroundPos.y = 0.06f;
            _meshGo.transform.SetPositionAndRotation(worldGroundPos, Quaternion.LookRotation(flatAim.normalized, Vector3.up));

            var archetype = _player.CombatModel.ActiveArchetype;
            if (archetype != _lastArchetype)
            {
                _lastArchetype = archetype;
                _mf.sharedMesh = archetype switch
                {
                    WeaponArchetype.HeavyGreatsword => _arcHeavyMesh,
                    WeaponArchetype.RangedBowStaff => _laneArrowMesh,
                    _ => _arcLightMesh
                };
            }

            if (_mat != null)
            {
                Color col = archetype switch
                {
                    WeaponArchetype.HeavyGreatsword => _player.CombatModel.IsCharging
                        ? new Color(1.0f, 0.72f, 0.16f, _player.CombatModel.IsChargeReady ? 0.56f : 0.44f)
                        : new Color(1.0f, 0.62f, 0.18f, 0.28f),
                    WeaponArchetype.RangedBowStaff => new Color(0.24f, 0.92f, 1.0f, 0.34f),
                    _ => new Color(0.32f, 0.88f, 1.0f, 0.26f)
                };
                if (_mat.HasProperty("_BaseColor")) _mat.SetColor("_BaseColor", col);
                _mat.color = col;
            }
        }

        private static Mesh BuildSectorMesh(float innerRadius, float outerRadius, float arcDegrees, int segments)
        {
            var mesh = new Mesh { name = $"SkillIndicatorSector_{arcDegrees}" };
            int vertCount = (segments + 1) * 2;
            var verts = new Vector3[vertCount];
            var tris = new int[segments * 6];
            float halfRad = Mathf.Deg2Rad * arcDegrees * 0.5f;

            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float a = Mathf.Lerp(-halfRad, halfRad, t);
                float sin = Mathf.Sin(a);
                float cos = Mathf.Cos(a);
                verts[i * 2] = new Vector3(sin * innerRadius, 0f, cos * innerRadius);
                verts[i * 2 + 1] = new Vector3(sin * outerRadius, 0f, cos * outerRadius);
            }

            int idx = 0;
            for (int i = 0; i < segments; i++)
            {
                int a = i * 2;
                tris[idx++] = a;
                tris[idx++] = a + 1;
                tris[idx++] = a + 2;
                tris[idx++] = a + 2;
                tris[idx++] = a + 1;
                tris[idx++] = a + 3;
            }

            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildSkillshotLaneMesh(float width, float length)
        {
            var mesh = new Mesh { name = "SkillIndicatorLane" };
            float hw = width * 0.5f;
            float tipBase = Mathf.Max(1.0f, length - 1.35f);
            float headHw = hw * 1.75f;

            var verts = new[]
            {
                new Vector3(-hw, 0f, 0.45f),
                new Vector3(hw, 0f, 0.45f),
                new Vector3(hw, 0f, tipBase),
                new Vector3(-hw, 0f, tipBase),
                new Vector3(-headHw, 0f, tipBase),
                new Vector3(headHw, 0f, tipBase),
                new Vector3(0f, 0f, length)
            };

            var tris = new[]
            {
                0, 2, 1,
                0, 3, 2,
                4, 6, 5
            };

            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

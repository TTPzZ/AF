using System.Collections.Generic;
using AF.Client.Core;
using AF.Shared.Catalog;
using UnityEngine;

namespace AF.Client.Visuals
{
    public class PlayerCosmeticController : MonoBehaviour
    {
        private static readonly Dictionary<string, Material> _materialCache = new Dictionary<string, Material>();

        private Transform _chest;
        private Transform _head;
        private Transform _leftArm;
        private Transform _rightArm;
        private Transform _leftLeg;
        private Transform _rightLeg;
        private GameObject _hatObj;
        private MeshFilter _hatMeshFilter;
        private MeshRenderer _hatRenderer;
        private string _lastAppliedSkinId;
        private bool _partsResolved;

        private void Awake()
        {
            ResolveParts();
        }

        private void OnEnable()
        {
            if (GameSessionState.Instance != null)
            {
                GameSessionState.Instance.ProfileUpdated += ApplyCurrentSkin;
            }
            ApplyCurrentSkin();
        }

        private void OnDisable()
        {
            if (GameSessionState.Instance != null)
            {
                GameSessionState.Instance.ProfileUpdated -= ApplyCurrentSkin;
            }
        }

        public void ResolveParts()
        {
            var modelSlot = transform.Find("ModelSlot");
            Transform root = modelSlot != null ? modelSlot : transform;
            _chest = FindDeepChild(root, "Chest");
            _head = FindDeepChild(root, "Head");
            _leftArm = FindDeepChild(root, "LeftArm");
            _rightArm = FindDeepChild(root, "RightArm");
            _leftLeg = FindDeepChild(root, "LeftLeg");
            _rightLeg = FindDeepChild(root, "RightLeg");
            _partsResolved = true;
        }

        public void ApplyCurrentSkin()
        {
            if (TryGetComponent<AF.Client.Combat.PlayerCombatController>(out var combat) && combat.IsSpawned && !combat.IsOwner)
            {
                return;
            }
            if (!_partsResolved) ResolveParts();
            string skinId = GameSessionState.Instance?.Profile?.EquippedSkinId;
            if (string.IsNullOrEmpty(skinId) || !GameCatalog.Skins.ContainsKey(skinId))
            {
                skinId = "skin_classic_farmer";
            }

            ApplySkinById(skinId);
        }

        public void ApplySkinById(string skinId)
        {
            if (!_partsResolved) ResolveParts();
            if (!GameCatalog.Skins.TryGetValue(skinId, out var skin))
            {
                if (!GameCatalog.Skins.TryGetValue("skin_classic_farmer", out skin)) return;
            }

            if (_lastAppliedSkinId == skin.Id && _hatObj != null) return;
            _lastAppliedSkinId = skin.Id;

            Color torsoColor = ParseHexOrDefault(skin.TorsoColorHex, new Color(0.24f, 0.56f, 0.88f));
            Color limbColor = ParseHexOrDefault(skin.LimbColorHex, new Color(0.45f, 0.32f, 0.22f));
            Color hatColor = ParseHexOrDefault(skin.HatColorHex, new Color(0.90f, 0.76f, 0.42f));

            ApplyColorToRenderer(_chest, torsoColor, $"Skin_{skin.Id}_Torso");
            ApplyColorToRenderer(_leftArm, torsoColor, $"Skin_{skin.Id}_Torso");
            ApplyColorToRenderer(_rightArm, torsoColor, $"Skin_{skin.Id}_Torso");
            ApplyColorToRenderer(_leftLeg, limbColor, $"Skin_{skin.Id}_Limb");
            ApplyColorToRenderer(_rightLeg, limbColor, $"Skin_{skin.Id}_Limb");

            if (_head != null)
            {
                EnsureHatObject();
                if (_hatMeshFilter != null)
                {
                    _hatMeshFilter.sharedMesh = LowPolyMeshFactory.CreateMeshByName(skin.HatMeshName);
                }
                if (_hatRenderer != null)
                {
                    _hatRenderer.sharedMaterial = GetOrCreateMaterial($"Skin_{skin.Id}_Hat", hatColor);
                }
            }

            if (TryGetComponent<HaonAvatarController>(out var haonAvatar))
            {
                haonAvatar.ApplySkin(skin.Id);
            }
        }

        private void EnsureHatObject()
        {
            if (_hatObj == null)
            {
                var existing = _head.Find("CosmeticHat");
                if (existing != null)
                {
                    _hatObj = existing.gameObject;
                }
                else
                {
                    _hatObj = new GameObject("CosmeticHat");
                    _hatObj.transform.SetParent(_head, false);
                    _hatObj.transform.localPosition = new Vector3(0f, 0.34f, 0f);
                }
            }

            _hatMeshFilter = _hatObj.GetComponent<MeshFilter>();
            if (_hatMeshFilter == null) _hatMeshFilter = _hatObj.AddComponent<MeshFilter>();

            _hatRenderer = _hatObj.GetComponent<MeshRenderer>();
            if (_hatRenderer == null) _hatRenderer = _hatObj.AddComponent<MeshRenderer>();
        }

        private static void ApplyColorToRenderer(Transform target, Color color, string cacheKey)
        {
            if (target == null) return;
            var mr = target.GetComponent<Renderer>();
            if (mr == null) return;
            mr.sharedMaterial = GetOrCreateMaterial(cacheKey, color);
        }

        private static Material GetOrCreateMaterial(string key, Color color)
        {
            if (_materialCache.TryGetValue(key, out var mat) && mat != null)
            {
                return mat;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            mat.name = key;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);
            _materialCache[key] = mat;
            return mat;
        }

        private static Color ParseHexOrDefault(string hex, Color fallback)
        {
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out var parsed))
            {
                return parsed;
            }
            return fallback;
        }

        private static Transform FindDeepChild(Transform parent, string targetName)
        {
            if (parent == null) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child.name == targetName) return child;
                var nested = FindDeepChild(child, targetName);
                if (nested != null) return nested;
            }
            return null;
        }
    }
}

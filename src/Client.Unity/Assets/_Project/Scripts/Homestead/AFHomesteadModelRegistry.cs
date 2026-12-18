using System;
using System.Collections.Generic;
using AF.Client.Visuals;
using UnityEngine;

namespace AF.Client.Homestead
{
    [Serializable]
    public class HomesteadModelOverrideEntry
    {
        public string slotKey;
        public GameObject prefab;
        public Texture2D fallbackTexture;
        public float targetScale = 1f;
    }

    public class AFHomesteadModelRegistry : ScriptableObject
    {
        public const string ResourcePath = "AFHomesteadModelRegistry";

        public Material cozyVertexPropMaterial;
        public List<HomesteadModelOverrideEntry> entries = new List<HomesteadModelOverrideEntry>();

        private static AFHomesteadModelRegistry _cachedInstance;
        private static Material _runtimeFallbackCozyMat;
        private Dictionary<string, HomesteadModelOverrideEntry> _lookup;

        public static AFHomesteadModelRegistry Instance
        {
            get
            {
                if (_cachedInstance == null)
                {
                    _cachedInstance = Resources.Load<AFHomesteadModelRegistry>(ResourcePath);
                }
                return _cachedInstance;
            }
        }

        public static void ResetCacheForEditor()
        {
            _cachedInstance = null;
        }

        public static Material GetCozyVertexPropMaterial()
        {
            var reg = Instance;
            if (reg != null && reg.cozyVertexPropMaterial != null)
            {
                return reg.cozyVertexPropMaterial;
            }

            if (_runtimeFallbackCozyMat == null)
            {
                Shader sh = Shader.Find("AF/StylizedToon") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                _runtimeFallbackCozyMat = new Material(sh);
                _runtimeFallbackCozyMat.name = "Mat_RuntimeCozyVertexProp";
                if (_runtimeFallbackCozyMat.HasProperty("_BaseColor")) _runtimeFallbackCozyMat.SetColor("_BaseColor", Color.white);
                _runtimeFallbackCozyMat.color = Color.white;
                if (_runtimeFallbackCozyMat.HasProperty("_ShadowColor")) _runtimeFallbackCozyMat.SetColor("_ShadowColor", new Color(0.38f, 0.42f, 0.56f, 1f));
                if (_runtimeFallbackCozyMat.HasProperty("_RimColor")) _runtimeFallbackCozyMat.SetColor("_RimColor", new Color(1.0f, 0.96f, 0.86f, 1f));
                if (_runtimeFallbackCozyMat.HasProperty("_RimStrength")) _runtimeFallbackCozyMat.SetFloat("_RimStrength", 0.22f);
                if (_runtimeFallbackCozyMat.HasProperty("_GradientBottom")) _runtimeFallbackCozyMat.SetColor("_GradientBottom", new Color(0.88f, 0.90f, 0.92f, 1f));
                if (_runtimeFallbackCozyMat.HasProperty("_UseVertexColor")) _runtimeFallbackCozyMat.SetFloat("_UseVertexColor", 1f);
            }
            return _runtimeFallbackCozyMat;
        }

        public bool TryGetOverride(string slotKey, out HomesteadModelOverrideEntry entry)
        {
            entry = null;
            if (string.IsNullOrWhiteSpace(slotKey)) return false;

            EnsureLookup();
            if (_lookup.TryGetValue(slotKey, out var found) && found != null && found.prefab != null)
            {
                entry = found;
                return true;
            }
            return false;
        }

        public GameObject InstantiateOverride(string slotKey, Transform parent)
        {
            if (!TryGetOverride(slotKey, out var entry)) return null;

            var instance = Instantiate(entry.prefab, parent, false);
            instance.name = "CustomModelOverride";
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            float s = entry.targetScale > 0.01f ? entry.targetScale : 1f;
            instance.transform.localScale = Vector3.one * s;

            var anims = instance.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < anims.Length; i++)
            {
                if (anims[i] != null) DestroyImmediate(anims[i]);
            }

            var cols = instance.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null) DestroyImmediate(cols[i]);
            }

            HaonAvatarController.UpgradeCustomMaterialsToUrp(instance, entry.fallbackTexture);
            return instance;
        }

        private void EnsureLookup()
        {
            if (_lookup != null && _lookup.Count == (entries != null ? entries.Count : 0))
            {
                return;
            }

            _lookup = new Dictionary<string, HomesteadModelOverrideEntry>(StringComparer.OrdinalIgnoreCase);
            if (entries == null) return;
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e != null && !string.IsNullOrWhiteSpace(e.slotKey) && e.prefab != null)
                {
                    _lookup[e.slotKey] = e;
                }
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace AF.Client.Visuals
{
    public enum ModularBodySlot
    {
        Head = 0,
        Torso = 1,
        Arms = 2,
        Hands = 3,
        Pelvis = 4,
        Legs = 5,
        Feet = 6
    }

    public enum ArmorEquipmentSlot
    {
        Head = 0,
        Chest = 1,
        Gloves = 2,
        Pants = 3,
        Boots = 4
    }

    /// <summary>
    /// Manages modular base body slot visibility, skinned armor bone remapping,
    /// and rigid bone-mounted accessories on a rigged character avatar.
    /// </summary>
    public class ModularCharacterRig : MonoBehaviour
    {
        private class EquippedArmorEntry
        {
            public GameObject Instance;
            public string SetId;
            public string MeshName;
            public ModularBodySlot[] HiddenBaseSlots;
        }

        private static readonly Dictionary<string, ModularBodySlot> BaseMeshSlotMap =
            new Dictionary<string, ModularBodySlot>(StringComparer.OrdinalIgnoreCase)
            {
                { "base_head", ModularBodySlot.Head },
                { "base_torso", ModularBodySlot.Torso },
                { "base_arms", ModularBodySlot.Arms },
                { "base_hands", ModularBodySlot.Hands },
                { "base_pelvis", ModularBodySlot.Pelvis },
                { "base_legs", ModularBodySlot.Legs },
                { "base_feet", ModularBodySlot.Feet }
            };

        private readonly Dictionary<string, Transform> _bonesByName =
            new Dictionary<string, Transform>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<ModularBodySlot, SkinnedMeshRenderer> _baseSlotRenderers =
            new Dictionary<ModularBodySlot, SkinnedMeshRenderer>();

        private readonly Dictionary<ModularBodySlot, GameObject> _equippedParts =
            new Dictionary<ModularBodySlot, GameObject>();

        private readonly Dictionary<ArmorEquipmentSlot, EquippedArmorEntry> _equippedArmor =
            new Dictionary<ArmorEquipmentSlot, EquippedArmorEntry>();

        private readonly HashSet<ModularBodySlot> _manualHiddenSlots =
            new HashSet<ModularBodySlot>();

        private readonly HashSet<ModularBodySlot> _partHiddenSlots =
            new HashSet<ModularBodySlot>();

        private readonly Dictionary<string, GameObject> _attachedAccessories =
            new Dictionary<string, GameObject>(StringComparer.Ordinal);

        private GameObject _avatarRoot;
        private Animator _animator;

        public int DetectedSlotCount => _baseSlotRenderers.Count;
        public int EquippedArmorCount => _equippedArmor.Count;

        /// <summary>
        /// Indexes avatar bones and detects standard modular base_* SkinnedMeshRenderers.
        /// </summary>
        public void Initialize(GameObject avatarRoot, Animator animator)
        {
            _avatarRoot = avatarRoot != null ? avatarRoot : gameObject;
            _animator = animator != null ? animator : _avatarRoot.GetComponentInChildren<Animator>(true);
            if (_animator != null)
            {
                _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            _bonesByName.Clear();
            _baseSlotRenderers.Clear();
            _manualHiddenSlots.Clear();
            _partHiddenSlots.Clear();
            _equippedArmor.Clear();

            var transforms = _avatarRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                var t = transforms[i];
                if (t == null || string.IsNullOrEmpty(t.name)) continue;
                if (!_bonesByName.ContainsKey(t.name))
                {
                    _bonesByName[t.name] = t;
                }
            }

            var renderers = _avatarRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var smr = renderers[i];
                if (smr == null) continue;
                if (BaseMeshSlotMap.TryGetValue(smr.gameObject.name.Trim(), out var slot) && !_baseSlotRenderers.ContainsKey(slot))
                {
                    _baseSlotRenderers[slot] = smr;
                }
            }
        }

        public bool HasSlot(ModularBodySlot slot)
        {
            return _baseSlotRenderers.TryGetValue(slot, out var smr) && smr != null;
        }

        public bool IsSlotVisible(ModularBodySlot slot)
        {
            return _baseSlotRenderers.TryGetValue(slot, out var smr)
                   && smr != null
                   && smr.enabled
                   && smr.gameObject.activeSelf;
        }

        public void SetSlotVisible(ModularBodySlot slot, bool visible)
        {
            if (visible)
            {
                _manualHiddenSlots.Remove(slot);
            }
            else
            {
                _manualHiddenSlots.Add(slot);
            }
            RefreshBaseSlotVisibility();
        }

        public void ResetAllSlotsVisible()
        {
            _manualHiddenSlots.Clear();
            _partHiddenSlots.Clear();
            UnequipAllArmor();

            var equippedSlots = new List<ModularBodySlot>(_equippedParts.Keys);
            for (int i = 0; i < equippedSlots.Count; i++)
            {
                UnequipModularPart(equippedSlots[i]);
            }

            RefreshBaseSlotVisibility();
        }

        public bool IsArmorSlotEquipped(ArmorEquipmentSlot slot, string setId = null)
        {
            if (!_equippedArmor.TryGetValue(slot, out var entry) || entry == null || entry.Instance == null)
            {
                return false;
            }
            return string.IsNullOrEmpty(setId) || string.Equals(entry.SetId, setId, StringComparison.Ordinal);
        }

        public GameObject GetEquippedArmorPart(ArmorEquipmentSlot slot)
        {
            return _equippedArmor.TryGetValue(slot, out var entry) ? entry?.Instance : null;
        }

        /// <summary>
        /// Instantiates a multi-mesh armor set prefab, isolates the target piece SkinnedMeshRenderer,
        /// remaps its bones to this character's skeleton, upgrades its material to URP Toon,
        /// and hides the covered base body slots.
        /// </summary>
        public GameObject EquipArmorPieceFromSet(
            ArmorEquipmentSlot slot,
            GameObject armorSetPrefab,
            string targetMeshName,
            string setId,
            Texture fallbackBaseMap = null,
            ModularBodySlot[] hideBaseSlots = null)
        {
            UnequipArmorPiece(slot);
            if (armorSetPrefab == null || _avatarRoot == null || string.IsNullOrWhiteSpace(targetMeshName))
            {
                return null;
            }

            var partInstance = Instantiate(armorSetPrefab, _avatarRoot.transform, false);
            partInstance.name = $"Armor_{slot}_{targetMeshName}";
            partInstance.transform.localPosition = Vector3.zero;
            partInstance.transform.localRotation = Quaternion.identity;
            partInstance.transform.localScale = Vector3.one;

            var animators = partInstance.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < animators.Length; i++)
            {
                if (animators[i] != null) DestroyImmediate(animators[i]);
            }

            var colliders = partInstance.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null) DestroyImmediate(colliders[i]);
            }

            SkinnedMeshRenderer targetSmr = null;
            string expectedName = targetMeshName.Trim();
            var allSkinned = partInstance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < allSkinned.Length; i++)
            {
                var smr = allSkinned[i];
                if (smr != null && string.Equals(smr.gameObject.name.Trim(), expectedName, StringComparison.OrdinalIgnoreCase))
                {
                    targetSmr = smr;
                    break;
                }
            }

            if (targetSmr == null)
            {
                DestroyImmediate(partInstance);
                return null;
            }

            var allRenderers = partInstance.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < allRenderers.Length; i++)
            {
                var r = allRenderers[i];
                if (r == null || r == targetSmr) continue;
                if (targetSmr.transform.IsChildOf(r.transform)) continue;
                DestroyImmediate(r.gameObject);
            }

            RemapSkinnedRendererBones(targetSmr);
            targetSmr.updateWhenOffscreen = true;

            CleanupDuplicateBoneRoots(partInstance, targetSmr.transform);
            HaonAvatarController.UpgradeCustomMaterialsToUrp(partInstance, fallbackBaseMap);

            _equippedArmor[slot] = new EquippedArmorEntry
            {
                Instance = partInstance,
                SetId = setId ?? string.Empty,
                MeshName = expectedName,
                HiddenBaseSlots = hideBaseSlots ?? GetDefaultHiddenSlotsForArmor(slot)
            };

            RefreshBaseSlotVisibility();
            return partInstance;
        }

        public void UnequipArmorPiece(ArmorEquipmentSlot slot)
        {
            if (_equippedArmor.TryGetValue(slot, out var existing) && existing?.Instance != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(existing.Instance);
                }
                else
                {
                    DestroyImmediate(existing.Instance);
                }
            }
            _equippedArmor.Remove(slot);
            RefreshBaseSlotVisibility();
        }

        public void UnequipAllArmor()
        {
            var slots = new List<ArmorEquipmentSlot>(_equippedArmor.Keys);
            for (int i = 0; i < slots.Count; i++)
            {
                UnequipArmorPiece(slots[i]);
            }
            RefreshBaseSlotVisibility();
        }

        /// <summary>
        /// Instantiates a rigged modular armor prefab, remaps its SkinnedMeshRenderer bones
        /// to match this character's skeleton, and optionally hides the underlying base body slot.
        /// </summary>
        public GameObject EquipModularPart(ModularBodySlot slot, GameObject armorPrefab, bool hideBaseSlot = true)
        {
            UnequipModularPart(slot);
            if (armorPrefab == null || _avatarRoot == null) return null;

            var partInstance = Instantiate(armorPrefab, _avatarRoot.transform, false);
            partInstance.name = $"ModularPart_{slot}";
            partInstance.transform.localPosition = Vector3.zero;
            partInstance.transform.localRotation = Quaternion.identity;
            partInstance.transform.localScale = Vector3.one;

            var skinnedRenderers = partInstance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < skinnedRenderers.Length; i++)
            {
                RemapSkinnedRendererBones(skinnedRenderers[i]);
            }

            Transform keepTransform = skinnedRenderers.Length > 0 && skinnedRenderers[0] != null ? skinnedRenderers[0].transform : null;
            CleanupDuplicateBoneRoots(partInstance, keepTransform);
            _equippedParts[slot] = partInstance;

            if (hideBaseSlot)
            {
                _partHiddenSlots.Add(slot);
            }
            RefreshBaseSlotVisibility();

            return partInstance;
        }

        public void UnequipModularPart(ModularBodySlot slot)
        {
            if (_equippedParts.TryGetValue(slot, out var existing) && existing != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(existing);
                }
                else
                {
                    DestroyImmediate(existing);
                }
            }
            _equippedParts.Remove(slot);
            _partHiddenSlots.Remove(slot);
            RefreshBaseSlotVisibility();
        }

        /// <summary>
        /// Attaches a rigid accessory prefab (hat, hair, pauldron, cape, etc.) directly to a Humanoid bone.
        /// </summary>
        public GameObject AttachBoneAccessory(
            HumanBodyBones bone,
            GameObject accessoryPrefab,
            string key,
            Vector3 localOffset,
            Vector3 localEuler,
            Vector3 localScale)
        {
            if (string.IsNullOrWhiteSpace(key)) return null;
            DetachBoneAccessory(key);
            if (accessoryPrefab == null || _animator == null || !_animator.isHuman) return null;

            Transform mount = _animator.GetBoneTransform(bone);
            if (mount == null) return null;

            var acc = Instantiate(accessoryPrefab, mount, false);
            acc.name = $"Accessory_{key}";
            acc.transform.localPosition = localOffset;
            acc.transform.localRotation = Quaternion.Euler(localEuler);
            acc.transform.localScale = localScale == Vector3.zero ? Vector3.one : localScale;

            var cols = acc.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null) Destroy(cols[i]);
            }

            _attachedAccessories[key] = acc;
            return acc;
        }

        public void DetachBoneAccessory(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return;
            if (_attachedAccessories.TryGetValue(key, out var existing) && existing != null)
            {
                Destroy(existing);
            }
            _attachedAccessories.Remove(key);
        }

        private void RemapSkinnedRendererBones(SkinnedMeshRenderer smr)
        {
            if (smr == null) return;

            Transform fallbackRoot = ResolveFallbackRootBone();
            var srcBones = smr.bones;
            if (srcBones != null && srcBones.Length > 0)
            {
                var mappedBones = new Transform[srcBones.Length];
                for (int i = 0; i < srcBones.Length; i++)
                {
                    mappedBones[i] = ResolveTargetBone(srcBones[i], fallbackRoot);
                }
                smr.bones = mappedBones;
            }

            smr.rootBone = ResolveTargetBone(smr.rootBone, fallbackRoot);
        }

        private Transform ResolveFallbackRootBone()
        {
            if (_bonesByName.TryGetValue("mixamorig:Hips", out var hips) && hips != null)
            {
                return hips;
            }
            foreach (var kvp in _bonesByName)
            {
                if (kvp.Value != null) return kvp.Value;
            }
            return _avatarRoot != null ? _avatarRoot.transform : transform;
        }

        private Transform ResolveTargetBone(Transform srcBone, Transform fallbackRoot)
        {
            if (srcBone == null) return fallbackRoot;

            if (_bonesByName.TryGetValue(srcBone.name, out var exact) && exact != null)
            {
                return exact;
            }

            // Blender exports leaf bones with an "_end" suffix that do not exist on base Mixamo rigs.
            if (srcBone.name.EndsWith("_end", StringComparison.OrdinalIgnoreCase) && srcBone.name.Length > 4)
            {
                string trimmed = srcBone.name.Substring(0, srcBone.name.Length - 4);
                if (_bonesByName.TryGetValue(trimmed, out var baseMatch) && baseMatch != null)
                {
                    return baseMatch;
                }
            }

            var cur = srcBone.parent;
            while (cur != null)
            {
                if (_bonesByName.TryGetValue(cur.name, out var parentMatch) && parentMatch != null)
                {
                    return parentMatch;
                }
                cur = cur.parent;
            }

            return fallbackRoot;
        }

        private void RefreshBaseSlotVisibility()
        {
            if (_animator != null && _animator.cullingMode != AnimatorCullingMode.AlwaysAnimate)
            {
                _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            var hidden = new HashSet<ModularBodySlot>(_manualHiddenSlots);
            foreach (var partSlot in _partHiddenSlots)
            {
                hidden.Add(partSlot);
            }

            bool hasPants = false;
            bool hasBoots = false;
            foreach (var kvp in _equippedArmor)
            {
                var entry = kvp.Value;
                if (entry == null || entry.Instance == null) continue;
                if (kvp.Key == ArmorEquipmentSlot.Pants) hasPants = true;
                if (kvp.Key == ArmorEquipmentSlot.Boots) hasBoots = true;
                if (entry.HiddenBaseSlots != null)
                {
                    for (int i = 0; i < entry.HiddenBaseSlots.Length; i++)
                    {
                        hidden.Add(entry.HiddenBaseSlots[i]);
                    }
                }
            }

            // Hide lower legs only when both Pants and Boots are equipped so single pieces do not expose gaps.
            if (hasPants && hasBoots)
            {
                hidden.Add(ModularBodySlot.Legs);
            }

            foreach (var kvp in _baseSlotRenderers)
            {
                if (kvp.Value != null)
                {
                    kvp.Value.enabled = !hidden.Contains(kvp.Key);
                }
            }
        }

        private static ModularBodySlot[] GetDefaultHiddenSlotsForArmor(ArmorEquipmentSlot slot)
        {
            switch (slot)
            {
                case ArmorEquipmentSlot.Head:
                    return new[] { ModularBodySlot.Head };
                case ArmorEquipmentSlot.Chest:
                    return new[] { ModularBodySlot.Torso, ModularBodySlot.Arms };
                case ArmorEquipmentSlot.Gloves:
                    return new[] { ModularBodySlot.Hands };
                case ArmorEquipmentSlot.Pants:
                    return new[] { ModularBodySlot.Pelvis, ModularBodySlot.Legs };
                case ArmorEquipmentSlot.Boots:
                    return new[] { ModularBodySlot.Feet };
                default:
                    return Array.Empty<ModularBodySlot>();
            }
        }

        private static void CleanupDuplicateBoneRoots(GameObject partInstance, Transform keepTransform)
        {
            if (partInstance == null) return;
            for (int i = partInstance.transform.childCount - 1; i >= 0; i--)
            {
                var child = partInstance.transform.GetChild(i);
                if (keepTransform != null && (keepTransform == child || keepTransform.IsChildOf(child)))
                {
                    continue;
                }
                if (child.GetComponentInChildren<Renderer>(true) == null)
                {
                    DestroyImmediate(child.gameObject);
                }
            }
        }
    }
}

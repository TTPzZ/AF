using System;
using System.Collections.Generic;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Shared.Enums;
using UnityEngine;

namespace AF.Client.Visuals
{
    public enum HaonToolKind
    {
        None = 0,
        FishingRod = 1,
        Pickaxe = 2,
        Axe = 3,
        Shovel = 4
    }

    [Serializable]
    public class CustomCharacterSkinBinding
    {
        public string skinId;
        public GameObject prefab;
        public float targetHeight = 1.55f;
        public Avatar fallbackAvatar;
        public Texture2D fallbackBaseMap;
    }

    [Serializable]
    public class ModularArmorPieceBinding
    {
        public ArmorEquipmentSlot slot;
        public string meshName;
    }

    [Serializable]
    public class ModularArmorSetBinding
    {
        public string setId;
        public GameObject setPrefab;
        public Texture2D fallbackBaseMap;
        public List<ModularArmorPieceBinding> pieces = new List<ModularArmorPieceBinding>();
    }

    public class HaonAvatarController : MonoBehaviour
    {
        public const string DefaultHeavyArmorSetId = "armor_heavy_iron";

        [Header("Character Variants by Skin")]
        [SerializeField] private GameObject utcDefaultPrefab;
        [SerializeField] private GameObject yukoGardenPrefab;
        [SerializeField] private GameObject misakiChefPrefab;
        [SerializeField] private GameObject utcKnightPrefab;
        [SerializeField] private GameObject yukoMasterPrefab;
        [SerializeField] private List<CustomCharacterSkinBinding> customCharacters = new List<CustomCharacterSkinBinding>();
        [SerializeField] private List<ModularArmorSetBinding> modularArmorSets = new List<ModularArmorSetBinding>();

        [Header("Combat & Profession Props")]
        [SerializeField] private GameObject greatSwordPrefab;
        [SerializeField] private GameObject twinDaggerRightPrefab;
        [SerializeField] private GameObject twinDaggerLeftPrefab;
        [SerializeField] private GameObject fishingRodPrefab;
        [SerializeField] private GameObject pickaxePrefab;
        [SerializeField] private GameObject axePrefab;
        [SerializeField] private GameObject shovelPrefab;
        [SerializeField] private GameObject customLightSwordPrefab;
        [SerializeField] private Texture2D customLightSwordTexture;
        [SerializeField] private GameObject customGreatSwordPrefab;
        [SerializeField] private Texture2D customGreatSwordTexture;

        [Header("Animation & Ground Shadow")]
        [SerializeField] private RuntimeAnimatorController humanoidController;
        [SerializeField] private Material blobShadowMaterial;
        [SerializeField] private float avatarScale = 1.32f;

        private GameObject _avatarInstance;
        private Animator _avatarAnimator;
        private ModularCharacterRig _activeModularRig;
        private Transform _propRightMount;
        private Transform _propLeftMount;
        private GameObject _rightDaggerObj;
        private GameObject _leftDaggerObj;
        private GameObject _greatSwordObj;
        private GameObject _arcaneStaffObj;
        private GameObject _rodObj;
        private GameObject _pickaxeObj;
        private GameObject _axeObj;
        private GameObject _shovelObj;

        private string _activeSkinId = string.Empty;
        private WeaponArchetype _activeWeapon = WeaponArchetype.LightSword;
        private HaonToolKind _persistentTool = HaonToolKind.None;
        private HaonToolKind _tempTool = HaonToolKind.None;
        private float _tempToolTimer;

        public GameObject ActiveAvatarRoot => _avatarInstance;
        public Animator ActiveAnimator => _avatarAnimator;
        public ModularCharacterRig ActiveModularRig => _activeModularRig;
        public bool HasCustomLightSword => customLightSwordPrefab != null;
        public bool HasLoadedVariantPrefab => utcDefaultPrefab != null || yukoGardenPrefab != null || misakiChefPrefab != null || customCharacters.Count > 0;

        public static event Action<HaonAvatarController> AvatarApplied;

        public void ConfigureAssets(
            GameObject utcDefault,
            GameObject yukoGarden,
            GameObject misakiChef,
            GameObject utcKnight,
            GameObject yukoMaster,
            GameObject greatSword,
            GameObject twinDaggerR,
            GameObject twinDaggerL,
            GameObject fishingRod,
            GameObject pickaxe,
            GameObject axe,
            GameObject shovel,
            RuntimeAnimatorController controller,
            Material shadowMat)
        {
            utcDefaultPrefab = utcDefault;
            yukoGardenPrefab = yukoGarden;
            misakiChefPrefab = misakiChef;
            utcKnightPrefab = utcKnight;
            yukoMasterPrefab = yukoMaster;
            greatSwordPrefab = greatSword;
            twinDaggerRightPrefab = twinDaggerR;
            twinDaggerLeftPrefab = twinDaggerL;
            fishingRodPrefab = fishingRod;
            pickaxePrefab = pickaxe;
            axePrefab = axe;
            shovelPrefab = shovel;
            humanoidController = controller;
            blobShadowMaterial = shadowMat;
        }

        public void ConfigureCustomCharacters(List<CustomCharacterSkinBinding> bindings)
        {
            customCharacters = bindings ?? new List<CustomCharacterSkinBinding>();
        }

        public void ConfigureLightSwordAsset(GameObject swordPrefab, Texture2D swordBaseMap)
        {
            customLightSwordPrefab = swordPrefab;
            customLightSwordTexture = swordBaseMap;
        }

        public void ConfigureGreatSwordAsset(GameObject swordPrefab, Texture2D swordBaseMap)
        {
            customGreatSwordPrefab = swordPrefab;
            customGreatSwordTexture = swordBaseMap;
        }

        public void ConfigureModularArmorSets(List<ModularArmorSetBinding> sets)
        {
            modularArmorSets = sets ?? new List<ModularArmorSetBinding>();
        }

        public bool TryGetModularArmorSet(string setId, out ModularArmorSetBinding binding)
        {
            if (!string.IsNullOrWhiteSpace(setId) && modularArmorSets != null)
            {
                for (int i = 0; i < modularArmorSets.Count; i++)
                {
                    var s = modularArmorSets[i];
                    if (s != null && string.Equals(s.setId, setId, StringComparison.Ordinal) && s.setPrefab != null)
                    {
                        binding = s;
                        return true;
                    }
                }
            }
            binding = null;
            return false;
        }

        public bool TryGetCustomBinding(string skinId, out CustomCharacterSkinBinding binding)
        {
            if (!string.IsNullOrWhiteSpace(skinId) && customCharacters != null)
            {
                for (int i = 0; i < customCharacters.Count; i++)
                {
                    var b = customCharacters[i];
                    if (b != null && string.Equals(b.skinId, skinId, StringComparison.Ordinal) && b.prefab != null)
                    {
                        binding = b;
                        return true;
                    }
                }
            }
            binding = null;
            return false;
        }

        private void Awake()
        {
            if (Application.isPlaying)
            {
                EnsureBlobShadow();
                ApplySkin(GameSessionState.Instance != null && GameSessionState.Instance.Profile != null
                    ? GameSessionState.Instance.Profile.EquippedSkinId
                    : "skin_classic_farmer");
            }
        }

        private void Update()
        {
            if (_tempTool != HaonToolKind.None && _tempToolTimer > 0f)
            {
                _tempToolTimer -= Time.deltaTime;
                if (_tempToolTimer <= 0f)
                {
                    _tempTool = HaonToolKind.None;
                    RefreshEquippedPropsVisibility();
                }
            }
        }

        public void ApplySkin(string skinId)
        {
            if (!Application.isPlaying) return;

            EnsureBlobShadow();
            string resolvedSkin = string.IsNullOrWhiteSpace(skinId) ? "skin_classic_farmer" : skinId.Trim();
            if (_avatarInstance != null && string.Equals(_activeSkinId, resolvedSkin, StringComparison.Ordinal))
            {
                return;
            }

            bool isCustom = TryGetCustomBinding(resolvedSkin, out var customBinding);
            GameObject variantPrefab = isCustom ? customBinding.prefab : ResolvePrefabForSkin(resolvedSkin);
            if (variantPrefab == null) return;

            _activeSkinId = resolvedSkin;
            Transform modelSlot = transform.Find("ModelSlot") ?? transform;
            Transform legacyRig = modelSlot.Find("ProceduralHeroRig");
            if (legacyRig != null)
            {
                legacyRig.gameObject.SetActive(false);
            }

            if (_avatarInstance != null)
            {
                Destroy(_avatarInstance);
                _avatarInstance = null;
            }
            _activeModularRig = null;

            _avatarInstance = Instantiate(variantPrefab, modelSlot, false);
            _avatarInstance.name = "HaonAvatarRoot";
            _avatarInstance.transform.localPosition = Vector3.zero;
            _avatarInstance.transform.localRotation = Quaternion.identity;
            if (!isCustom)
            {
                _avatarInstance.transform.localScale = Vector3.one * avatarScale;
            }

            StripVisualColliders(_avatarInstance);

            _avatarAnimator = _avatarInstance.GetComponentInChildren<Animator>(true);
            if (_avatarAnimator == null)
            {
                _avatarAnimator = _avatarInstance.AddComponent<Animator>();
            }

            if (isCustom && (_avatarAnimator.avatar == null || !_avatarAnimator.isHuman) && customBinding.fallbackAvatar != null)
            {
                _avatarAnimator.avatar = customBinding.fallbackAvatar;
            }
            if (humanoidController != null)
            {
                _avatarAnimator.runtimeAnimatorController = humanoidController;
            }
            _avatarAnimator.applyRootMotion = false;
            _avatarAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            if (isCustom)
            {
                UpgradeCustomMaterialsToUrp(_avatarInstance, customBinding.fallbackBaseMap);
                NormalizeAndGroundAvatar(_avatarInstance, modelSlot, customBinding.targetHeight > 0.2f ? customBinding.targetHeight : 1.58f);

                if (HasModularBaseSlots(_avatarInstance))
                {
                    _activeModularRig = _avatarInstance.AddComponent<ModularCharacterRig>();
                    _activeModularRig.Initialize(_avatarInstance, _avatarAnimator);
                    ReapplySessionModularArmor();
                }
            }

            ResolvePropMounts();
            BuildAttachedProps();
            RefreshEquippedPropsVisibility();

            if (TryGetComponent<PlayerAnimationDriver>(out var animDriver))
            {
                animDriver.ResolveAnimatorAndRig();
            }

            AvatarApplied?.Invoke(this);
        }

        public void SetWeaponArchetype(WeaponArchetype archetype)
        {
            _activeWeapon = archetype;
            RefreshEquippedPropsVisibility();
        }

        public bool IsModularArmorPieceEquipped(ArmorEquipmentSlot slot, string setId = DefaultHeavyArmorSetId)
        {
            return _activeModularRig != null && _activeModularRig.IsArmorSlotEquipped(slot, setId);
        }

        public GameObject EquipModularArmorPiece(ArmorEquipmentSlot slot, string setId = DefaultHeavyArmorSetId)
        {
            if (_activeModularRig == null) return null;
            if (!TryGetModularArmorSet(setId, out var armorSet) || armorSet.pieces == null) return null;

            string meshName = null;
            for (int i = 0; i < armorSet.pieces.Count; i++)
            {
                var p = armorSet.pieces[i];
                if (p != null && p.slot == slot && !string.IsNullOrWhiteSpace(p.meshName))
                {
                    meshName = p.meshName;
                    break;
                }
            }
            if (string.IsNullOrEmpty(meshName)) return null;

            var equipped = _activeModularRig.EquipArmorPieceFromSet(
                slot,
                armorSet.setPrefab,
                meshName,
                armorSet.setId,
                armorSet.fallbackBaseMap);

            if (equipped != null && ShouldSyncModularArmorWithSession())
            {
                GameSessionState.Instance.SetEquippedModularArmorSlot((int)slot, armorSet.setId);
            }
            return equipped;
        }

        public void UnequipModularArmorPiece(ArmorEquipmentSlot slot)
        {
            _activeModularRig?.UnequipArmorPiece(slot);
            if (ShouldSyncModularArmorWithSession() && GameSessionState.HasInstance)
            {
                GameSessionState.Instance.SetEquippedModularArmorSlot((int)slot, null);
            }
        }

        public bool ToggleModularArmorPiece(ArmorEquipmentSlot slot, string setId = DefaultHeavyArmorSetId)
        {
            if (IsModularArmorPieceEquipped(slot, setId))
            {
                UnequipModularArmorPiece(slot);
                return false;
            }
            return EquipModularArmorPiece(slot, setId) != null;
        }

        public void EquipFullModularArmorSet(string setId = DefaultHeavyArmorSetId)
        {
            if (_activeModularRig == null) return;
            if (!TryGetModularArmorSet(setId, out var armorSet) || armorSet.pieces == null) return;
            for (int i = 0; i < armorSet.pieces.Count; i++)
            {
                var p = armorSet.pieces[i];
                if (p != null)
                {
                    EquipModularArmorPiece(p.slot, armorSet.setId);
                }
            }
        }

        public void UnequipAllModularArmor()
        {
            _activeModularRig?.UnequipAllArmor();
            if (ShouldSyncModularArmorWithSession() && GameSessionState.HasInstance)
            {
                GameSessionState.Instance.ClearAllEquippedModularArmorSlots();
            }
        }

        private bool ShouldSyncModularArmorWithSession()
        {
            return !TryGetComponent<PlayerCombatController>(out var combat) || !combat.IsSpawned || combat.IsOwner;
        }

        private void ReapplySessionModularArmor()
        {
            if (_activeModularRig == null || !ShouldSyncModularArmorWithSession() || !GameSessionState.HasInstance)
            {
                return;
            }

            var snapshot = GameSessionState.Instance.GetEquippedModularArmorSnapshot();
            foreach (var kvp in snapshot)
            {
                if (Enum.IsDefined(typeof(ArmorEquipmentSlot), kvp.Key) && !string.IsNullOrWhiteSpace(kvp.Value))
                {
                    EquipModularArmorPiece((ArmorEquipmentSlot)kvp.Key, kvp.Value);
                }
            }
        }

        public void SetPersistentTool(HaonToolKind tool)
        {
            _persistentTool = tool;
            RefreshEquippedPropsVisibility();
        }

        public void ShowTemporaryTool(HaonToolKind tool, float duration = 0.65f)
        {
            _tempTool = tool;
            _tempToolTimer = Mathf.Max(0.15f, duration);
            RefreshEquippedPropsVisibility();
        }

        private GameObject ResolvePrefabForSkin(string skinId)
        {
            switch (skinId)
            {
                case "skin_spring_gardener":
                    return yukoGardenPrefab ?? utcDefaultPrefab;
                case "skin_royal_chef":
                    return misakiChefPrefab ?? utcDefaultPrefab;
                case "skin_golden_knight":
                    return utcKnightPrefab ?? utcDefaultPrefab;
                case "skin_master_homesteader":
                    return yukoMasterPrefab ?? utcDefaultPrefab;
                default:
                    return utcDefaultPrefab ?? yukoGardenPrefab ?? misakiChefPrefab;
            }
        }

        private static bool HasModularBaseSlots(GameObject root)
        {
            if (root == null) return false;
            var renderers = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].gameObject.name.StartsWith("base_", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public static void UpgradeCustomMaterialsToUrp(GameObject root, Texture fallbackBaseMap)
        {
            Shader toonShader = Shader.Find("AF/StylizedToon") ?? Shader.Find("Universal Render Pipeline/Lit");
            if (toonShader == null) return;

            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                var mats = r.materials;
                bool changed = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    var mat = mats[m];
                    if (mat == null) continue;
                    string sName = mat.shader != null ? mat.shader.name : string.Empty;
                    if (sName.StartsWith("AF/", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    Texture mainTex = (mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null) ?? mat.mainTexture ?? fallbackBaseMap;
                    Color baseCol = mainTex != null
                        ? Color.white
                        : (mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.color);
                    if (baseCol.a <= 0.01f) baseCol = Color.white;

                    var upgraded = new Material(toonShader);
                    upgraded.name = mat.name + "_Toon";
                    if (upgraded.HasProperty("_BaseMap")) upgraded.SetTexture("_BaseMap", mainTex);
                    if (upgraded.HasProperty("_BaseColor")) upgraded.SetColor("_BaseColor", baseCol);
                    upgraded.color = baseCol;
                    if (upgraded.HasProperty("_RimStrength")) upgraded.SetFloat("_RimStrength", 0.32f);
                    mats[m] = upgraded;
                    changed = true;
                }
                if (changed) r.materials = mats;
            }
        }

        private static void NormalizeAndGroundAvatar(GameObject avatarRoot, Transform modelSlot, float targetHeight)
        {
            if (avatarRoot == null || modelSlot == null) return;
            if (!TryComputeWorldBounds(avatarRoot, out var b))
            {
                avatarRoot.transform.localScale = Vector3.one;
                return;
            }

            float curHeight = b.size.y;
            if (curHeight > 0.1f && curHeight < 50f)
            {
                float ratio = Mathf.Clamp(targetHeight / curHeight, 0.01f, 5f);
                avatarRoot.transform.localScale = Vector3.one * ratio;
                if (TryComputeWorldBounds(avatarRoot, out var scaledBounds))
                {
                    float deltaY = modelSlot.position.y - scaledBounds.min.y;
                    Vector3 lp = avatarRoot.transform.localPosition;
                    lp.y += Mathf.Clamp(deltaY, -targetHeight, targetHeight);
                    avatarRoot.transform.localPosition = lp;
                }
            }
        }

        private static bool TryComputeWorldBounds(GameObject root, out Bounds bounds)
        {
            bounds = default;
            bool hasBounds = false;
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                if (!hasBounds)
                {
                    bounds = renderers[i].bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }
            }
            return hasBounds;
        }

        private void EnsureBlobShadow()
        {
            Transform modelSlot = transform.Find("ModelSlot") ?? transform;
            if (modelSlot.Find("GroundBlobShadow") != null) return;

            var shadowGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            shadowGo.name = "GroundBlobShadow";
            shadowGo.transform.SetParent(modelSlot, false);
            shadowGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            shadowGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadowGo.transform.localScale = new Vector3(1.45f, 1.45f, 1f);
            if (shadowGo.TryGetComponent<Collider>(out var col))
            {
                Destroy(col);
            }

            var mr = shadowGo.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                if (blobShadowMaterial != null)
                {
                    mr.sharedMaterial = blobShadowMaterial;
                }
                else
                {
                    var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                    if (shader != null)
                    {
                        var mat = new Material(shader);
                        mat.color = new Color(0.08f, 0.08f, 0.16f, 0.42f);
                        mr.sharedMaterial = mat;
                    }
                }
            }
        }

        private void ResolvePropMounts()
        {
            _propRightMount = FindDeepChild(_avatarInstance.transform, "GuideDummy Prop_R");
            _propLeftMount = FindDeepChild(_avatarInstance.transform, "GuideDummy Prop_L");

            if (_avatarAnimator != null && _avatarAnimator.isHuman)
            {
                if (_propRightMount == null) _propRightMount = _avatarAnimator.GetBoneTransform(HumanBodyBones.RightHand);
                if (_propLeftMount == null) _propLeftMount = _avatarAnimator.GetBoneTransform(HumanBodyBones.LeftHand);
            }
        }

        private void BuildAttachedProps()
        {
            if (customLightSwordPrefab != null)
            {
                _rightDaggerObj = AttachCustomSwordProp(customLightSwordPrefab, customLightSwordTexture, _propRightMount, "Prop_LightSword", 0.88f);
                _leftDaggerObj = null;
            }
            else
            {
                _rightDaggerObj = AttachPropPrefab(twinDaggerRightPrefab, _propRightMount, "Prop_TwinDaggerR");
                _leftDaggerObj = AttachPropPrefab(twinDaggerLeftPrefab, _propLeftMount, "Prop_TwinDaggerL");
            }

            if (customGreatSwordPrefab != null)
            {
                _greatSwordObj = AttachCustomSwordProp(customGreatSwordPrefab, customGreatSwordTexture, _propRightMount, "Prop_GreatSword", 1.52f);
            }
            else
            {
                _greatSwordObj = AttachPropPrefab(greatSwordPrefab, _propRightMount, "Prop_GreatSword");
            }

            _arcaneStaffObj = BuildArcaneStaffProp(_propRightMount);
            _rodObj = AttachPropPrefab(fishingRodPrefab, _propRightMount, "Prop_FishingRod");
            _pickaxeObj = AttachPropPrefab(pickaxePrefab, _propRightMount, "Prop_Pickaxe");
            _axeObj = AttachPropPrefab(axePrefab, _propRightMount, "Prop_Axe");
            _shovelObj = AttachPropPrefab(shovelPrefab, _propRightMount, "Prop_Shovel");
        }

        private GameObject AttachCustomSwordProp(
            GameObject prefab,
            Texture2D baseMap,
            Transform mount,
            string propName,
            float targetWorldLength)
        {
            if (prefab == null || mount == null) return null;

            var pivot = new GameObject(propName);
            pivot.transform.SetParent(mount, false);
            pivot.transform.localPosition = Vector3.zero;
            pivot.transform.localRotation = Quaternion.identity;
            pivot.transform.localScale = Vector3.one;

            // Preserve imported FBX root rotation and scale (100, 100, 100) on the child instance.
            var model = Instantiate(prefab, pivot.transform, false);
            model.transform.localPosition = Vector3.zero;

            var anims = model.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < anims.Length; i++)
            {
                if (anims[i] != null) DestroyImmediate(anims[i]);
            }
            StripVisualColliders(model);
            UpgradeCustomMaterialsToUrp(model, baseMap);

            bool isGuideDummy = mount.name.StartsWith("GuideDummy", StringComparison.Ordinal);
            if (isGuideDummy)
            {
                pivot.transform.localPosition = Vector3.zero;
                pivot.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            else
            {
                Transform indexProx = _avatarAnimator != null && _avatarAnimator.isHuman
                    ? (_avatarAnimator.GetBoneTransform(HumanBodyBones.RightIndexProximal)
                        ?? _avatarAnimator.GetBoneTransform(HumanBodyBones.RightMiddleProximal))
                    : null;
                Transform thumbProx = _avatarAnimator != null && _avatarAnimator.isHuman
                    ? _avatarAnimator.GetBoneTransform(HumanBodyBones.RightThumbProximal)
                    : null;

                bool oriented = false;
                if (indexProx != null && thumbProx != null)
                {
                    Vector3 handVec = indexProx.position - mount.position;
                    float handSpan = handVec.magnitude;
                    if (handSpan > 0.0001f)
                    {
                        Vector3 fingerDir = handVec / handSpan;
                        Vector3 thumbDir = (thumbProx.position - mount.position).normalized;
                        Vector3 bladeDir = Vector3.ProjectOnPlane(thumbDir, fingerDir).normalized;
                        if (bladeDir.sqrMagnitude > 0.01f)
                        {
                            // In Unity's left-handed basis, Cross(fingerDir, bladeDir) points out of the right palm into curled fingers.
                            Vector3 palmDir = Vector3.Cross(fingerDir, bladeDir).normalized;
                            pivot.transform.position = mount.position + fingerDir * (handSpan * 0.95f) + palmDir * (handSpan * 0.55f);
                            pivot.transform.rotation = Quaternion.LookRotation(fingerDir, bladeDir);
                            oriented = true;
                        }
                    }
                }

                if (!oriented)
                {
                    pivot.transform.localPosition = new Vector3(0f, 0.05f, 0.01f);
                    pivot.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
                }
            }

            var mr = model.GetComponentInChildren<Renderer>(true);
            if (mr != null)
            {
                float curWorldLen = Mathf.Max(mr.bounds.size.x, Mathf.Max(mr.bounds.size.y, mr.bounds.size.z));
                if (curWorldLen > 0.0001f)
                {
                    float scaleFactor = Mathf.Clamp(targetWorldLength / curWorldLen, 0.01f, 200f);
                    pivot.transform.localScale = Vector3.one * scaleFactor;
                }
            }

            return pivot;
        }

        private static GameObject AttachPropPrefab(GameObject prefab, Transform mount, string nameOverride)
        {
            if (prefab == null || mount == null) return null;
            var go = Instantiate(prefab, mount, false);
            go.name = nameOverride;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            if (mount.lossyScale.x > 0.0001f && mount.lossyScale.x < 0.1f)
            {
                go.transform.localScale = Vector3.one * (1f / mount.lossyScale.x);
            }
            StripVisualColliders(go);
            return go;
        }

        private static GameObject BuildArcaneStaffProp(Transform mount)
        {
            if (mount == null) return null;
            var root = new GameObject("Prop_ArcaneStaff");
            root.transform.SetParent(mount, false);
            root.transform.localPosition = new Vector3(0f, 0.04f, 0.05f);
            root.transform.localRotation = Quaternion.Euler(85f, 0f, 0f);

            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shaft.name = "StaffShaft";
            shaft.transform.SetParent(root.transform, false);
            shaft.transform.localPosition = new Vector3(0f, 0.42f, 0f);
            shaft.transform.localScale = new Vector3(0.05f, 0.52f, 0.05f);
            Destroy(shaft.GetComponent<Collider>());

            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "StaffCrystal";
            orb.transform.SetParent(root.transform, false);
            orb.transform.localPosition = new Vector3(0f, 0.98f, 0f);
            orb.transform.localScale = new Vector3(0.18f, 0.22f, 0.18f);
            Destroy(orb.GetComponent<Collider>());

            var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (lit != null)
            {
                var woodMat = new Material(lit);
                woodMat.color = new Color(0.38f, 0.24f, 0.14f);
                if (woodMat.HasProperty("_BaseColor")) woodMat.SetColor("_BaseColor", woodMat.color);
                shaft.GetComponent<Renderer>().sharedMaterial = woodMat;

                var orbMat = new Material(lit);
                var glowCol = new Color(0.28f, 0.92f, 1.0f);
                orbMat.color = glowCol;
                if (orbMat.HasProperty("_BaseColor")) orbMat.SetColor("_BaseColor", glowCol);
                if (orbMat.HasProperty("_EmissionColor"))
                {
                    orbMat.EnableKeyword("_EMISSION");
                    orbMat.SetColor("_EmissionColor", glowCol * 2.2f);
                }
                orb.GetComponent<Renderer>().sharedMaterial = orbMat;
            }
            return root;
        }

        private void RefreshEquippedPropsVisibility()
        {
            HaonToolKind activeTool = _tempTool != HaonToolKind.None ? _tempTool : _persistentTool;
            bool showTool = activeTool != HaonToolKind.None;

            if (_rightDaggerObj != null) _rightDaggerObj.SetActive(!showTool && _activeWeapon == WeaponArchetype.LightSword);
            if (_leftDaggerObj != null) _leftDaggerObj.SetActive(!showTool && _activeWeapon == WeaponArchetype.LightSword);
            if (_greatSwordObj != null) _greatSwordObj.SetActive(!showTool && _activeWeapon == WeaponArchetype.HeavyGreatsword);
            if (_arcaneStaffObj != null) _arcaneStaffObj.SetActive(!showTool && _activeWeapon == WeaponArchetype.RangedBowStaff);

            if (_rodObj != null) _rodObj.SetActive(activeTool == HaonToolKind.FishingRod);
            if (_pickaxeObj != null) _pickaxeObj.SetActive(activeTool == HaonToolKind.Pickaxe);
            if (_axeObj != null) _axeObj.SetActive(activeTool == HaonToolKind.Axe);
            if (_shovelObj != null) _shovelObj.SetActive(activeTool == HaonToolKind.Shovel);
        }

        private static void StripVisualColliders(GameObject root)
        {
            if (root == null) return;
            var cols = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null) Destroy(cols[i]);
            }
        }

        private static Transform FindDeepChild(Transform parent, string name)
        {
            if (parent == null) return null;
            if (string.Equals(parent.name, name, StringComparison.Ordinal)) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindDeepChild(parent.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }
    }
}

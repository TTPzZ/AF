using System;
using System.Collections.Generic;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.Homestead;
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
        Shovel = 4,
        WateringCan = 5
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
        [SerializeField] private GameObject customShieldPrefab;
        [SerializeField] private Texture2D customShieldTexture;
        [SerializeField] private GameObject customStaffPrefab;
        [SerializeField] private Texture2D customStaffTexture;
        [SerializeField] private GameObject customBowPrefab;
        [SerializeField] private Texture2D customBowTexture;
        [SerializeField] private GameObject customArrowPrefab;
        [SerializeField] private Texture2D customArrowTexture;
        [SerializeField] private GameObject customHoePrefab;
        [SerializeField] private Texture2D customHoeTexture;
        [SerializeField] private GameObject customWateringCanPrefab;
        [SerializeField] private Texture2D customWateringCanTexture;
        [SerializeField] private GameObject customAxePrefab;
        [SerializeField] private Texture2D customAxeTexture;
        [SerializeField] private GameObject customPickaxePrefab;
        [SerializeField] private Texture2D customPickaxeTexture;
        [SerializeField] private GameObject customFishingRodPrefab;
        [SerializeField] private Texture2D customFishingRodTexture;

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
        private WeaponBladeTrail _lightSwordTrail;
        private WeaponBladeTrail _greatSwordTrail;
        private Transform _greatSwordLeftHandGrip;
        private TwoHandWeaponGripIK _twoHandGripIk;
        private PlayerCombatController _cachedCombatCtrl;
        private Transform _modelSlot;
        private CharacterController _cachedCharacterController;
        private Transform _leftFootBone;
        private Transform _rightFootBone;
        private Transform _leftToesBone;
        private Transform _rightToesBone;
        private float _ankleToSoleOffset = 0.06f;
        private float _toeToSoleOffset = 0.025f;
        private float _baseAvatarLocalY;
        private bool _hasFootCalibration;
        private bool _groundingInitialized;
        private GameObject _arcaneStaffObj;
        private GameObject _bowObj;
        private BowStringController _bowStringController;
        private GameObject _shieldObj;
        private GameObject _rodObj;
        private Transform _fishingRodTip;
        private GameObject _pickaxeObj;
        private GameObject _axeObj;
        private GameObject _shovelObj;
        private GameObject _wateringCanObj;

        private string _activeSkinId = string.Empty;
        private WeaponArchetype _activeWeapon = WeaponArchetype.LightSword;
        private bool _isRangedBow;
        private bool _isShieldEquipped = true;
        private HaonToolKind _persistentTool = HaonToolKind.None;
        private HaonToolKind _tempTool = HaonToolKind.None;
        private float _tempToolTimer;

        public GameObject ActiveAvatarRoot => _avatarInstance;
        public Animator ActiveAnimator => _avatarAnimator;
        public ModularCharacterRig ActiveModularRig => _activeModularRig;
        public Transform GreatSwordLeftHandGrip => _greatSwordLeftHandGrip;
        public bool HasCustomLightSword => customLightSwordPrefab != null;
        public bool HasCustomShield => customShieldPrefab != null;
        public bool HasCustomStaff => customStaffPrefab != null;
        public bool IsShieldEquipped => _isShieldEquipped;
        public bool HasCustomBow => customBowPrefab != null;
        public GameObject CustomArrowPrefab => customArrowPrefab;
        public Texture2D CustomArrowTexture => customArrowTexture;
        public HaonToolKind ActiveToolKind => _tempTool != HaonToolKind.None ? _tempTool : _persistentTool;
        public bool HasLoadedVariantPrefab => utcDefaultPrefab != null || yukoGardenPrefab != null || misakiChefPrefab != null || customCharacters.Count > 0;

        public bool HasLifeToolVisual(HaonToolKind tool)
        {
            return GetLifeToolObject(tool) != null;
        }

        public GameObject GetLifeToolObject(HaonToolKind tool)
        {
            return tool switch
            {
                HaonToolKind.FishingRod => _rodObj,
                HaonToolKind.Pickaxe => _pickaxeObj,
                HaonToolKind.Axe => _axeObj,
                HaonToolKind.Shovel => _shovelObj,
                HaonToolKind.WateringCan => _wateringCanObj,
                _ => null
            };
        }

        public bool TryGetFishingRodTipWorld(out Vector3 tipWorld)
        {
            if (_rodObj != null)
            {
                if (_fishingRodTip != null)
                {
                    tipWorld = _fishingRodTip.position;
                    return true;
                }
                tipWorld = _rodObj.transform.TransformPoint(new Vector3(0f, 1.26f, 0.06f));
                return true;
            }

            tipWorld = Vector3.zero;
            return false;
        }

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

        public void ConfigureShieldAsset(GameObject shieldPrefab, Texture2D shieldBaseMap)
        {
            customShieldPrefab = shieldPrefab;
            customShieldTexture = shieldBaseMap;
        }

        public void ConfigureStaffAsset(GameObject staffPrefab, Texture2D staffBaseMap)
        {
            customStaffPrefab = staffPrefab;
            customStaffTexture = staffBaseMap;
        }

        public void ConfigureBowAsset(
            GameObject bowPrefab,
            Texture2D bowBaseMap = null,
            GameObject arrowPrefab = null,
            Texture2D arrowBaseMap = null)
        {
            customBowPrefab = bowPrefab;
            customBowTexture = bowBaseMap;
            customArrowPrefab = arrowPrefab;
            customArrowTexture = arrowBaseMap;
        }

        public void ConfigureLifeToolAssets(
            GameObject hoePrefab = null, Texture2D hoeTex = null,
            GameObject wateringCanPrefab = null, Texture2D wateringCanTex = null,
            GameObject axePrefabCustom = null, Texture2D axeTex = null,
            GameObject pickaxePrefabCustom = null, Texture2D pickaxeTex = null,
            GameObject fishingRodPrefabCustom = null, Texture2D fishingRodTex = null)
        {
            customHoePrefab = hoePrefab;
            customHoeTexture = hoeTex;
            customWateringCanPrefab = wateringCanPrefab;
            customWateringCanTexture = wateringCanTex;
            customAxePrefab = axePrefabCustom;
            customAxeTexture = axeTex;
            customPickaxePrefab = pickaxePrefabCustom;
            customPickaxeTexture = pickaxeTex;
            customFishingRodPrefab = fishingRodPrefabCustom;
            customFishingRodTexture = fishingRodTex;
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
            _modelSlot = modelSlot;
            if (_cachedCharacterController == null) TryGetComponent(out _cachedCharacterController);
            if (_cachedCombatCtrl == null) TryGetComponent(out _cachedCombatCtrl);
            _baseAvatarLocalY = 0f;
            _hasFootCalibration = false;
            _groundingInitialized = false;
            _leftFootBone = null;
            _rightFootBone = null;
            _leftToesBone = null;
            _rightToesBone = null;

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
                bool applyBindPoseGroundOffset = _avatarAnimator == null || !_avatarAnimator.isHuman;
                NormalizeAndGroundAvatar(
                    _avatarInstance,
                    modelSlot,
                    customBinding.targetHeight > 0.2f ? customBinding.targetHeight : 1.58f,
                    applyBindPoseGroundOffset);
                _baseAvatarLocalY = _avatarInstance.transform.localPosition.y;

                if (HasModularBaseSlots(_avatarInstance))
                {
                    _activeModularRig = _avatarInstance.AddComponent<ModularCharacterRig>();
                    _activeModularRig.Initialize(_avatarInstance, _avatarAnimator);
                    ReapplySessionModularArmor();
                }
            }

            CalibrateFootSoleMetrics();
            ResolvePropMounts();
            BuildAttachedProps();
            _isShieldEquipped = !ShouldSyncModularArmorWithSession() || !GameSessionState.HasInstance || GameSessionState.Instance.IsShieldEquipped;
            RefreshEquippedPropsVisibility();

            if (TryGetComponent<PlayerAnimationDriver>(out var animDriver))
            {
                animDriver.ResolveAnimatorAndRig();
            }

            AvatarApplied?.Invoke(this);
        }

        public void SetWeaponArchetype(WeaponArchetype archetype, bool isBow = false)
        {
            bool nextIsBow = archetype == WeaponArchetype.RangedBowStaff && isBow;
            if (_activeWeapon != archetype || _isRangedBow != nextIsBow)
            {
                SetActiveWeaponTrailEmitting(false);
            }
            _activeWeapon = archetype;
            _isRangedBow = nextIsBow;
            RefreshEquippedPropsVisibility();
        }

        public void SetShieldEquipped(bool equipped)
        {
            _isShieldEquipped = equipped;
            if (ShouldSyncModularArmorWithSession() && GameSessionState.HasInstance)
            {
                GameSessionState.Instance.SetShieldEquipped(equipped);
            }
            RefreshEquippedPropsVisibility();
        }

        public bool ToggleShieldEquipped()
        {
            SetShieldEquipped(!_isShieldEquipped);
            return _isShieldEquipped;
        }

        public void SetActiveWeaponTrailEmitting(bool emitting, Color? colorOverride = null)
        {
            if (!emitting)
            {
                if (_lightSwordTrail != null) _lightSwordTrail.SetEmitting(false);
                if (_greatSwordTrail != null) _greatSwordTrail.SetEmitting(false);
                return;
            }

            if (_activeWeapon == WeaponArchetype.HeavyGreatsword)
            {
                if (_lightSwordTrail != null) _lightSwordTrail.SetEmitting(false);
                if (_greatSwordTrail != null) _greatSwordTrail.SetEmitting(true, colorOverride);
            }
            else if (_activeWeapon == WeaponArchetype.LightSword)
            {
                if (_greatSwordTrail != null) _greatSwordTrail.SetEmitting(false);
                if (_lightSwordTrail != null) _lightSwordTrail.SetEmitting(true, colorOverride);
            }
        }

        public bool TryGetActiveBladeWorldSegment(out Vector3 baseWorld, out Vector3 tipWorld)
        {
            if (_activeWeapon == WeaponArchetype.HeavyGreatsword && _greatSwordTrail != null)
            {
                _greatSwordTrail.GetBladeWorldSegment(out baseWorld, out tipWorld);
                return true;
            }

            if (_activeWeapon == WeaponArchetype.LightSword && _lightSwordTrail != null)
            {
                _lightSwordTrail.GetBladeWorldSegment(out baseWorld, out tipWorld);
                return true;
            }

            if (_propRightMount != null)
            {
                baseWorld = _propRightMount.position;
                tipWorld = baseWorld + transform.forward * 0.95f + Vector3.up * 0.25f;
                return true;
            }

            baseWorld = transform.position + Vector3.up * 1.0f;
            tipWorld = baseWorld + transform.forward * 0.9f;
            return false;
        }

        public Vector3 GetLeftGuardWorldPosition()
        {
            if (_shieldObj != null && _shieldObj.activeInHierarchy)
            {
                var r = _shieldObj.GetComponentInChildren<Renderer>(true);
                if (r != null) return r.bounds.center;
                return _shieldObj.transform.position;
            }

            if (_propLeftMount != null)
            {
                return _propLeftMount.position + transform.forward * 0.15f;
            }

            return transform.position + transform.forward * 0.65f + Vector3.up * 1.0f;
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
            if (tool != HaonToolKind.None)
            {
                _tempTool = HaonToolKind.None;
                _tempToolTimer = 0f;
            }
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

        private static void NormalizeAndGroundAvatar(
            GameObject avatarRoot,
            Transform modelSlot,
            float targetHeight,
            bool applyBindPoseGroundOffset = true)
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
                if (applyBindPoseGroundOffset && TryComputeWorldBounds(avatarRoot, out var scaledBounds))
                {
                    float deltaY = modelSlot.position.y - scaledBounds.min.y;
                    Vector3 lp = avatarRoot.transform.localPosition;
                    lp.y += Mathf.Clamp(deltaY, -targetHeight, targetHeight);
                    avatarRoot.transform.localPosition = lp;
                }
            }
        }

        private void CalibrateFootSoleMetrics()
        {
            if (_avatarInstance == null || _avatarAnimator == null || !_avatarAnimator.isHuman) return;

            _leftFootBone = _avatarAnimator.GetBoneTransform(HumanBodyBones.LeftFoot);
            _rightFootBone = _avatarAnimator.GetBoneTransform(HumanBodyBones.RightFoot);
            _leftToesBone = _avatarAnimator.GetBoneTransform(HumanBodyBones.LeftToes);
            _rightToesBone = _avatarAnimator.GetBoneTransform(HumanBodyBones.RightToes);
            if (_leftFootBone == null || _rightFootBone == null) return;

            float lowestVertexY;
            if (!TryComputeExactLowestMeshY(_avatarInstance, out lowestVertexY))
            {
                if (!TryComputeWorldBounds(_avatarInstance, out var b)) return;
                lowestVertexY = b.min.y;
            }

            float bindAnkleY = Mathf.Min(_leftFootBone.position.y, _rightFootBone.position.y);
            _ankleToSoleOffset = Mathf.Clamp(bindAnkleY - lowestVertexY, 0.01f, 0.25f);
            if (_leftToesBone != null && _rightToesBone != null)
            {
                float bindToeY = Mathf.Min(_leftToesBone.position.y, _rightToesBone.position.y);
                _toeToSoleOffset = Mathf.Clamp(bindToeY - lowestVertexY, 0.005f, 0.15f);
            }
            else
            {
                _toeToSoleOffset = Mathf.Clamp(_ankleToSoleOffset * 0.45f, 0.005f, 0.08f);
            }
            _hasFootCalibration = true;
        }

        private static bool TryComputeExactLowestMeshY(GameObject root, out float minY)
        {
            minY = float.MaxValue;
            bool found = false;
            var skinnedRenderers = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var tempMesh = new Mesh();
            try
            {
                for (int i = 0; i < skinnedRenderers.Length; i++)
                {
                    var smr = skinnedRenderers[i];
                    if (smr == null || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
                    smr.BakeMesh(tempMesh, false);
                    var verts = tempMesh.vertices;
                    Vector3 smrPos = smr.transform.position;
                    Quaternion smrRot = smr.transform.rotation;
                    for (int v = 0; v < verts.Length; v++)
                    {
                        float worldY = (smrPos + smrRot * verts[v]).y;
                        if (worldY < minY)
                        {
                            minY = worldY;
                            found = true;
                        }
                    }
                }
            }
            finally
            {
                Destroy(tempMesh);
            }
            return found;
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying
                || _avatarInstance == null
                || !_hasFootCalibration
                || _modelSlot == null
                || _leftFootBone == null
                || _rightFootBone == null)
            {
                return;
            }

            bool isGrounded = _cachedCharacterController == null || _cachedCharacterController.isGrounded;
            bool isNonStandingPose = _cachedCombatCtrl != null
                && (_cachedCombatCtrl.CombatModel.IsDead
                    || _cachedCombatCtrl.CombatModel.IsKnockedDown
                    || _cachedCombatCtrl.CombatModel.IsGettingUp
                    || _cachedCombatCtrl.CombatModel.IsInvulnerable);

            Vector3 lp = _avatarInstance.transform.localPosition;
            if (isGrounded && !isNonStandingPose)
            {
                float lowestSoleY = Mathf.Min(
                    _leftFootBone.position.y - _ankleToSoleOffset,
                    _rightFootBone.position.y - _ankleToSoleOffset);
                if (_leftToesBone != null)
                {
                    lowestSoleY = Mathf.Min(lowestSoleY, _leftToesBone.position.y - _toeToSoleOffset);
                }
                if (_rightToesBone != null)
                {
                    lowestSoleY = Mathf.Min(lowestSoleY, _rightToesBone.position.y - _toeToSoleOffset);
                }

                float currentLocalY = lp.y;
                float errorY = _modelSlot.position.y - lowestSoleY;
                float targetLocalY = Mathf.Clamp(currentLocalY + errorY, -0.35f, 0.25f);

                if (!_groundingInitialized)
                {
                    lp.y = targetLocalY;
                    _groundingInitialized = true;
                }
                else
                {
                    float blend = 1f - Mathf.Exp(-24f * Mathf.Max(Time.deltaTime, 0.001f));
                    lp.y = Mathf.Lerp(currentLocalY, targetLocalY, blend);
                }
                _avatarInstance.transform.localPosition = lp;
            }
            else
            {
                float blend = 1f - Mathf.Exp(-14f * Mathf.Max(Time.deltaTime, 0.001f));
                lp.y = Mathf.Lerp(lp.y, _baseAvatarLocalY, blend);
                _avatarInstance.transform.localPosition = lp;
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
            shadowGo.transform.localPosition = new Vector3(0f, 0.015f, 0f);
            shadowGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadowGo.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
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
            _lightSwordTrail = null;
            _greatSwordTrail = null;
            _greatSwordLeftHandGrip = null;
            if (_cachedCombatCtrl == null)
            {
                TryGetComponent(out _cachedCombatCtrl);
            }

            if (customLightSwordPrefab != null)
            {
                _rightDaggerObj = AttachCustomSwordProp(
                    customLightSwordPrefab,
                    customLightSwordTexture,
                    _propRightMount,
                    "Prop_LightSword",
                    targetWorldLength: 0.88f,
                    forwardTiltRatio: 0.18f,
                    outwardTiltRatio: 0.36f,
                    trailColor: new Color(0.86f, 0.95f, 1.0f, 0.90f),
                    trailLifetimeSec: 0.14f,
                    out _lightSwordTrail,
                    createLeftHandGrip: false,
                    out _);
                _leftDaggerObj = null;
            }
            else
            {
                _rightDaggerObj = AttachPropPrefab(twinDaggerRightPrefab, _propRightMount, "Prop_TwinDaggerR");
                _leftDaggerObj = AttachPropPrefab(twinDaggerLeftPrefab, _propLeftMount, "Prop_TwinDaggerL");
            }

            if (customGreatSwordPrefab != null)
            {
                _greatSwordObj = AttachCustomSwordProp(
                    customGreatSwordPrefab,
                    customGreatSwordTexture,
                    _propRightMount,
                    "Prop_GreatSword",
                    targetWorldLength: 1.52f,
                    forwardTiltRatio: 0.15f,
                    outwardTiltRatio: 0.40f,
                    trailColor: new Color(1.0f, 0.62f, 0.22f, 0.92f),
                    trailLifetimeSec: 0.20f,
                    out _greatSwordTrail,
                    createLeftHandGrip: true,
                    out _greatSwordLeftHandGrip);
            }
            else
            {
                _greatSwordObj = AttachPropPrefab(greatSwordPrefab, _propRightMount, "Prop_GreatSword");
            }

            if (_avatarAnimator != null)
            {
                _twoHandGripIk = _avatarAnimator.GetComponent<TwoHandWeaponGripIK>()
                                 ?? _avatarAnimator.gameObject.AddComponent<TwoHandWeaponGripIK>();
                _twoHandGripIk.Configure(_greatSwordLeftHandGrip, ShouldApplyGreatSwordLeftHandIk);
            }

            _shieldObj = customShieldPrefab != null
                ? AttachCustomShieldProp(customShieldPrefab, customShieldTexture, _propLeftMount, "Prop_Shield", targetWorldDiameter: 0.52f)
                : null;
            _arcaneStaffObj = customStaffPrefab != null
                ? AttachCustomStaffProp(customStaffPrefab, customStaffTexture, _propRightMount, "Prop_ArcaneStaff", targetWorldLength: 1.48f, forwardTiltRatio: 0.12f, outwardTiltRatio: 0.32f)
                : BuildArcaneStaffProp(_propRightMount);
            _fishingRodTip = null;
            _bowObj = AttachCustomBowProp(customBowPrefab, customBowTexture, _propLeftMount, "Prop_ArcherBow", targetWorldHeight: 1.05f);
            _rodObj = AttachLifeToolProp(customFishingRodPrefab, customFishingRodTexture, "Mesh_FishingRod", _propRightMount, "Prop_FishingRod", 1.15f, isWateringCan: false);
            _pickaxeObj = AttachLifeToolProp(customPickaxePrefab, customPickaxeTexture, "Mesh_Tool_Pickaxe", _propRightMount, "Prop_Pickaxe", 0.62f, isWateringCan: false);
            _axeObj = AttachLifeToolProp(customAxePrefab, customAxeTexture, "Mesh_Tool_Axe", _propRightMount, "Prop_Axe", 0.58f, isWateringCan: false);
            _shovelObj = AttachLifeToolProp(customHoePrefab, customHoeTexture, "Mesh_Tool_Hoe", _propRightMount, "Prop_Shovel", 0.44f, isWateringCan: false);
            _wateringCanObj = AttachLifeToolProp(customWateringCanPrefab, customWateringCanTexture, "Mesh_Tool_WateringCan", _propRightMount, "Prop_WateringCan", 0.42f, isWateringCan: true);
        }

        private bool ShouldApplyGreatSwordLeftHandIk()
        {
            // Temporarily keep GreatSword one-handed so the left arm stays natural on 1H Attack_B combos and horizontal Block Hold.
            return false;
        }

        private GameObject AttachCustomSwordProp(
            GameObject prefab,
            Texture2D baseMap,
            Transform mount,
            string propName,
            float targetWorldLength,
            float forwardTiltRatio,
            float outwardTiltRatio,
            Color trailColor,
            float trailLifetimeSec,
            out WeaponBladeTrail bladeTrail,
            bool createLeftHandGrip,
            out Transform leftHandGrip)
        {
            bladeTrail = null;
            leftHandGrip = null;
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
                            // In Unity's left-handed basis, Cross(fingerDir, bladeDir) points out of the right palm (inward toward chest/head).
                            Vector3 palmDir = Vector3.Cross(fingerDir, bladeDir).normalized;
                            // Tilt forward along fingerDir and outward away from palmDir so the blade never clips the chibi head or torso.
                            Vector3 tiltedBladeDir = (bladeDir + fingerDir * forwardTiltRatio - palmDir * outwardTiltRatio).normalized;
                            Vector3 orthoForward = Vector3.ProjectOnPlane(fingerDir, tiltedBladeDir).normalized;
                            if (orthoForward.sqrMagnitude < 0.01f) orthoForward = fingerDir;
                            pivot.transform.position = mount.position + fingerDir * (handSpan * 0.92f) + palmDir * (handSpan * 0.50f);
                            pivot.transform.rotation = Quaternion.LookRotation(orthoForward, tiltedBladeDir);
                            oriented = true;
                        }
                    }
                }

                if (!oriented)
                {
                    pivot.transform.localPosition = new Vector3(0f, 0.05f, 0.01f);
                    pivot.transform.localRotation = Quaternion.Euler(0f, 0f, -62f);
                }
            }

            Vector3 localBase = new Vector3(0f, 0.14f, 0f);
            Vector3 localTip = new Vector3(0f, targetWorldLength * 0.85f, 0f);

            var mr = model.GetComponentInChildren<Renderer>(true);
            if (mr != null)
            {
                float curWorldLen = Mathf.Max(mr.bounds.size.x, Mathf.Max(mr.bounds.size.y, mr.bounds.size.z));
                if (curWorldLen > 0.0001f)
                {
                    float scaleFactor = Mathf.Clamp(targetWorldLength / curWorldLen, 0.01f, 200f);
                    pivot.transform.localScale = Vector3.one * scaleFactor;
                }

                Bounds b = mr.bounds;
                Vector3 upWorld = pivot.transform.up.normalized;
                Vector3 pivPos = pivot.transform.position;
                Vector3 c = b.center;
                Vector3 e = b.extents;
                float minProj = float.MaxValue;
                float maxProj = float.MinValue;
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sy = -1; sy <= 1; sy += 2)
                    {
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            Vector3 corner = new Vector3(c.x + sx * e.x, c.y + sy * e.y, c.z + sz * e.z);
                            float proj = Vector3.Dot(corner - pivPos, upWorld);
                            if (proj < minProj) minProj = proj;
                            if (proj > maxProj) maxProj = proj;
                        }
                    }
                }

                if (maxProj > minProj + 0.05f)
                {
                    float baseWorldDist = Mathf.Lerp(minProj, maxProj, 0.24f);
                    Vector3 worldBase = pivPos + upWorld * baseWorldDist;
                    Vector3 worldTip = pivPos + upWorld * maxProj;
                    localBase = pivot.transform.InverseTransformPoint(worldBase);
                    localTip = pivot.transform.InverseTransformPoint(worldTip);

                    if (createLeftHandGrip)
                    {
                        float rightHandSpan = 0.055f;
                        Transform rightIndex = _avatarAnimator != null && _avatarAnimator.isHuman
                            ? (_avatarAnimator.GetBoneTransform(HumanBodyBones.RightIndexProximal)
                                ?? _avatarAnimator.GetBoneTransform(HumanBodyBones.RightMiddleProximal))
                            : null;
                        if (rightIndex != null)
                        {
                            float span = Vector3.Distance(rightIndex.position, mount.position);
                            if (span > 0.01f) rightHandSpan = span;
                        }

                        float desiredGap = Mathf.Clamp(rightHandSpan * 2.1f, 0.085f, 0.135f);
                        float lowerHiltDist = Mathf.Max(minProj + 0.055f, -desiredGap);
                        Vector3 lowerHiltWorldPos = pivPos + upWorld * lowerHiltDist;

                        var gripGo = new GameObject("LeftHandGrip");
                        gripGo.transform.SetParent(pivot.transform, false);

                        Transform leftHand = _avatarAnimator != null && _avatarAnimator.isHuman
                            ? _avatarAnimator.GetBoneTransform(HumanBodyBones.LeftHand)
                            : null;
                        Transform leftIndexProx = _avatarAnimator != null && _avatarAnimator.isHuman
                            ? (_avatarAnimator.GetBoneTransform(HumanBodyBones.LeftIndexProximal)
                                ?? _avatarAnimator.GetBoneTransform(HumanBodyBones.LeftMiddleProximal))
                            : null;
                        Transform leftThumbProx = _avatarAnimator != null && _avatarAnimator.isHuman
                            ? _avatarAnimator.GetBoneTransform(HumanBodyBones.LeftThumbProximal)
                            : null;

                        bool gripCalibrated = false;
                        if (!isGuideDummy && leftHand != null && leftIndexProx != null && leftThumbProx != null)
                        {
                            Vector3 lHandVec = leftIndexProx.position - leftHand.position;
                            float lHandSpan = lHandVec.magnitude;
                            if (lHandSpan > 0.0001f)
                            {
                                Vector3 lFingerDir = lHandVec / lHandSpan;
                                Vector3 lThumbDir = (leftThumbProx.position - leftHand.position).normalized;
                                Vector3 lUpDir = Vector3.ProjectOnPlane(lThumbDir, lFingerDir).normalized;
                                if (lUpDir.sqrMagnitude > 0.01f)
                                {
                                    Vector3 lPalmDir = Vector3.Cross(lUpDir, lFingerDir).normalized;
                                    Quaternion leftGripBasisWorld = Quaternion.LookRotation(lFingerDir, lUpDir);
                                    Quaternion gripToWristLocalRot = Quaternion.Inverse(leftGripBasisWorld) * leftHand.rotation;
                                    Vector3 palmToWristWorld = -(lFingerDir * (lHandSpan * 0.90f) + lPalmDir * (lHandSpan * 0.45f));
                                    Vector3 gripToWristLocalPos = Quaternion.Inverse(leftGripBasisWorld) * palmToWristWorld;

                                    Quaternion targetGripBasis = pivot.transform.rotation;
                                    gripGo.transform.position = lowerHiltWorldPos + targetGripBasis * gripToWristLocalPos;
                                    gripGo.transform.rotation = targetGripBasis * gripToWristLocalRot;
                                    gripCalibrated = true;
                                }
                            }
                        }

                        if (!gripCalibrated)
                        {
                            gripGo.transform.localPosition = pivot.transform.InverseTransformPoint(lowerHiltWorldPos);
                            gripGo.transform.localRotation = Quaternion.identity;
                        }

                        leftHandGrip = gripGo.transform;
                    }
                }
            }

            if (createLeftHandGrip && leftHandGrip == null)
            {
                var gripGo = new GameObject("LeftHandGrip");
                gripGo.transform.SetParent(pivot.transform, false);
                gripGo.transform.localPosition = new Vector3(0f, -0.10f, 0f);
                gripGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                leftHandGrip = gripGo.transform;
            }

            bladeTrail = pivot.AddComponent<WeaponBladeTrail>();
            bladeTrail.ConfigureBlade(localBase, localTip, trailColor, trailLifetimeSec);

            return pivot;
        }

        private GameObject AttachCustomBowProp(
            GameObject prefab,
            Texture2D bowBaseMap,
            Transform mount,
            string propName,
            float targetWorldHeight)
        {
            _bowStringController = null;
            if (prefab == null || mount == null) return null;

            var pivot = new GameObject(propName);
            pivot.transform.SetParent(mount, false);
            pivot.transform.localPosition = Vector3.zero;
            pivot.transform.localRotation = Quaternion.identity;
            pivot.transform.localScale = Vector3.one;

            var model = Instantiate(prefab, pivot.transform, false);
            model.transform.localPosition = Vector3.zero;
            if (bowBaseMap == null)
            {
                model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            }

            StripChildAnimators(model);
            StripVisualColliders(model);
            UpgradeCustomMaterialsToUrp(model, bowBaseMap);

            OrientLeftHandProp(pivot.transform, mount, guideDummyEuler: new Vector3(90f, 0f, 0f), fallbackPos: new Vector3(0f, 0.04f, 0.01f), fallbackEuler: new Vector3(0f, 0f, 90f), posForwardRatio: 0.85f, posPalmRatio: 0.35f, useOutwardNormal: false);

            TryExtractBowTipsLocal(pivot.transform, model, out Vector3 topTipLocal, out Vector3 botTipLocal);

            Renderer mr = model.GetComponentInChildren<MeshRenderer>(true) as Renderer ?? model.GetComponentInChildren<Renderer>(true);
            if (mr != null)
            {
                float curWorldLen = Mathf.Max(mr.bounds.size.x, Mathf.Max(mr.bounds.size.y, mr.bounds.size.z));
                if (curWorldLen > 0.0001f)
                {
                    float scaleFactor = Mathf.Clamp(targetWorldHeight / curWorldLen, 0.01f, 200f);
                    pivot.transform.localScale = Vector3.one * scaleFactor;
                }
            }

            GameObject nockedArrowObj = null;
            if (customArrowPrefab != null)
            {
                nockedArrowObj = new GameObject("Prop_NockedArrow");
                nockedArrowObj.transform.SetParent(pivot.transform, false);
                nockedArrowObj.transform.localPosition = Vector3.zero;
                nockedArrowObj.transform.localRotation = Quaternion.identity;
                nockedArrowObj.transform.localScale = Vector3.one;

                var arrowModel = Instantiate(customArrowPrefab, nockedArrowObj.transform, false);
                arrowModel.transform.localPosition = Vector3.zero;
                StripChildAnimators(arrowModel);
                StripVisualColliders(arrowModel);
                UpgradeCustomMaterialsToUrp(arrowModel, customArrowTexture);

                var arrowMr = arrowModel.GetComponentInChildren<Renderer>(true);
                if (arrowMr != null)
                {
                    float curArrowLen = Mathf.Max(arrowMr.bounds.size.x, Mathf.Max(arrowMr.bounds.size.y, arrowMr.bounds.size.z));
                    if (curArrowLen > 0.0001f)
                    {
                        float arrowScale = Mathf.Clamp(0.72f / curArrowLen, 0.01f, 200f);
                        nockedArrowObj.transform.localScale = Vector3.one * arrowScale;
                    }
                }
                nockedArrowObj.SetActive(false);
            }

            _bowStringController = pivot.AddComponent<BowStringController>();
            _bowStringController.Configure(pivot.transform, topTipLocal, botTipLocal, _propRightMount, IsBowDrawingActive, nockedArrowObj);

            return pivot;
        }

        private GameObject AttachCustomShieldProp(
            GameObject prefab,
            Texture2D baseMap,
            Transform mount,
            string propName,
            float targetWorldDiameter)
        {
            if (prefab == null || mount == null) return null;

            var pivot = new GameObject(propName);
            pivot.transform.SetParent(mount, false);
            pivot.transform.localPosition = Vector3.zero;
            pivot.transform.localRotation = Quaternion.identity;
            pivot.transform.localScale = Vector3.one;

            var model = Instantiate(prefab, pivot.transform, false);
            model.transform.localPosition = Vector3.zero;
            StripChildAnimators(model);
            StripVisualColliders(model);
            UpgradeCustomMaterialsToUrp(model, baseMap);

            OrientLeftHandProp(pivot.transform, mount, guideDummyEuler: new Vector3(0f, -90f, 0f), fallbackPos: new Vector3(-0.04f, 0.02f, 0f), fallbackEuler: new Vector3(0f, -90f, 0f), posForwardRatio: 0.35f, posPalmRatio: -0.65f, useOutwardNormal: true);

            var mr = model.GetComponentInChildren<Renderer>(true);
            if (mr != null)
            {
                float curWorldLen = Mathf.Max(mr.bounds.size.x, Mathf.Max(mr.bounds.size.y, mr.bounds.size.z));
                if (curWorldLen > 0.0001f)
                {
                    float scaleFactor = Mathf.Clamp(targetWorldDiameter / curWorldLen, 0.01f, 200f);
                    pivot.transform.localScale = Vector3.one * scaleFactor;
                }
            }

            return pivot;
        }

        private GameObject AttachCustomStaffProp(
            GameObject prefab,
            Texture2D baseMap,
            Transform mount,
            string propName,
            float targetWorldLength,
            float forwardTiltRatio,
            float outwardTiltRatio)
        {
            if (prefab == null || mount == null) return null;

            var pivot = new GameObject(propName);
            pivot.transform.SetParent(mount, false);
            pivot.transform.localPosition = Vector3.zero;
            pivot.transform.localRotation = Quaternion.identity;
            pivot.transform.localScale = Vector3.one;

            var model = Instantiate(prefab, pivot.transform, false);
            model.transform.localPosition = Vector3.zero;
            StripChildAnimators(model);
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
                        Vector3 staffDir = Vector3.ProjectOnPlane(thumbDir, fingerDir).normalized;
                        if (staffDir.sqrMagnitude > 0.01f)
                        {
                            Vector3 palmDir = Vector3.Cross(fingerDir, staffDir).normalized;
                            Vector3 tiltedDir = (staffDir + fingerDir * forwardTiltRatio - palmDir * outwardTiltRatio).normalized;
                            Vector3 orthoForward = Vector3.ProjectOnPlane(fingerDir, tiltedDir).normalized;
                            if (orthoForward.sqrMagnitude < 0.01f) orthoForward = fingerDir;
                            pivot.transform.position = mount.position + fingerDir * (handSpan * 0.92f) + palmDir * (handSpan * 0.50f);
                            pivot.transform.rotation = Quaternion.LookRotation(orthoForward, tiltedDir);
                            oriented = true;
                        }
                    }
                }

                if (!oriented)
                {
                    pivot.transform.localPosition = new Vector3(0f, 0.05f, 0.01f);
                    pivot.transform.localRotation = Quaternion.Euler(0f, 0f, -62f);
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

        private void OrientLeftHandProp(
            Transform pivotTf,
            Transform mount,
            Vector3 guideDummyEuler,
            Vector3 fallbackPos,
            Vector3 fallbackEuler,
            float posForwardRatio,
            float posPalmRatio,
            bool useOutwardNormal)
        {
            bool isGuideDummy = mount.name.StartsWith("GuideDummy", StringComparison.Ordinal);
            if (isGuideDummy)
            {
                pivotTf.localPosition = Vector3.zero;
                pivotTf.localRotation = Quaternion.Euler(guideDummyEuler);
                return;
            }

            Transform indexProx = _avatarAnimator != null && _avatarAnimator.isHuman
                ? (_avatarAnimator.GetBoneTransform(HumanBodyBones.LeftIndexProximal)
                    ?? _avatarAnimator.GetBoneTransform(HumanBodyBones.LeftMiddleProximal))
                : null;
            Transform thumbProx = _avatarAnimator != null && _avatarAnimator.isHuman
                ? _avatarAnimator.GetBoneTransform(HumanBodyBones.LeftThumbProximal)
                : null;

            if (indexProx != null && thumbProx != null)
            {
                Vector3 handVec = indexProx.position - mount.position;
                float handSpan = handVec.magnitude;
                if (handSpan > 0.0001f)
                {
                    Vector3 fingerDir = handVec / handSpan;
                    Vector3 thumbDir = (thumbProx.position - mount.position).normalized;
                    Vector3 upDir = Vector3.ProjectOnPlane(thumbDir, fingerDir).normalized;
                    if (upDir.sqrMagnitude > 0.01f)
                    {
                        Vector3 palmDir = Vector3.Cross(upDir, fingerDir).normalized;
                        pivotTf.position = mount.position + fingerDir * (handSpan * posForwardRatio) + palmDir * (handSpan * posPalmRatio);
                        pivotTf.rotation = Quaternion.LookRotation(useOutwardNormal ? -palmDir : fingerDir, upDir);
                        return;
                    }
                }
            }

            pivotTf.localPosition = fallbackPos;
            pivotTf.localRotation = Quaternion.Euler(fallbackEuler);
        }

        private bool IsBowDrawingActive()
        {
            if (_cachedCombatCtrl != null && _cachedCombatCtrl.IsDrawingBow) return true;
            return _avatarAnimator != null && _avatarAnimator.GetBool("IsDrawingBow");
        }

        private static bool TryExtractBowTipsLocal(Transform pivot, GameObject bowModel, out Vector3 topTipLocal, out Vector3 botTipLocal)
        {
            topTipLocal = new Vector3(0f, 0.395f, -0.180f);
            botTipLocal = new Vector3(0f, -0.391f, -0.170f);
            if (pivot == null || bowModel == null) return false;

            var mf = bowModel.GetComponentInChildren<MeshFilter>(true);
            if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable || mf.sharedMesh.vertexCount == 0) return false;

            var verts = mf.sharedMesh.vertices;
            var pts = new Vector3[verts.Length];
            float minY = float.MaxValue;
            float maxY = float.MinValue;
            Transform meshTf = mf.transform;

            Vector3 savedScale = pivot.localScale;
            pivot.localScale = Vector3.one;
            try
            {
                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 p = pivot.InverseTransformPoint(meshTf.TransformPoint(verts[i]));
                    pts[i] = p;
                    if (p.y < minY) minY = p.y;
                    if (p.y > maxY) maxY = p.y;
                }
            }
            finally
            {
                pivot.localScale = savedScale;
            }

            float height = maxY - minY;
            if (height < 0.05f) return false;

            float threshold = height * 0.03f;
            Vector3 topSum = Vector3.zero;
            Vector3 botSum = Vector3.zero;
            int topCount = 0;
            int botCount = 0;
            for (int i = 0; i < pts.Length; i++)
            {
                if (pts[i].y >= maxY - threshold)
                {
                    topSum += pts[i];
                    topCount++;
                }
                if (pts[i].y <= minY + threshold)
                {
                    botSum += pts[i];
                    botCount++;
                }
            }

            if (topCount > 0) topTipLocal = topSum / topCount;
            if (botCount > 0) botTipLocal = botSum / botCount;
            return topCount > 0 && botCount > 0;
        }

        private static void StripChildAnimators(GameObject root)
        {
            if (root == null) return;
            var anims = root.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < anims.Length; i++)
            {
                if (anims[i] != null) DestroyImmediate(anims[i]);
            }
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

        private GameObject AttachLifeToolProp(
            GameObject customPrefab,
            Texture2D baseMap,
            string fallbackMeshName,
            Transform mount,
            string propName,
            float targetWorldLength,
            bool isWateringCan)
        {
            if (mount == null) return null;

            var pivot = new GameObject(propName);
            pivot.transform.SetParent(mount, false);
            pivot.transform.localPosition = Vector3.zero;
            pivot.transform.localRotation = Quaternion.identity;
            pivot.transform.localScale = Vector3.one;

            GameObject model;
            if (customPrefab != null)
            {
                model = Instantiate(customPrefab, pivot.transform, false);
                model.transform.localPosition = Vector3.zero;
                StripChildAnimators(model);
                StripVisualColliders(model);
                UpgradeCustomMaterialsToUrp(model, baseMap);
            }
            else
            {
                model = new GameObject($"{propName}_Mesh");
                model.transform.SetParent(pivot.transform, false);
                var mf = model.AddComponent<MeshFilter>();
                mf.sharedMesh = LowPolyMeshFactory.CreateMeshByName(fallbackMeshName);
                var mr = model.AddComponent<MeshRenderer>();
                mr.sharedMaterial = AFHomesteadModelRegistry.GetCozyVertexPropMaterial();
            }

            bool isGuideDummy = mount.name.StartsWith("GuideDummy", StringComparison.Ordinal);
            if (isGuideDummy)
            {
                pivot.transform.localPosition = Vector3.zero;
                pivot.transform.localRotation = isWateringCan ? Quaternion.identity : Quaternion.Euler(90f, 0f, 0f);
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
                            Vector3 palmDir = Vector3.Cross(fingerDir, bladeDir).normalized;
                            pivot.transform.position = mount.position + fingerDir * (handSpan * 0.90f) + palmDir * (handSpan * 0.45f);
                            if (isWateringCan)
                            {
                                Vector3 upDir = (bladeDir - palmDir * 0.25f).normalized;
                                Vector3 spoutForward = Vector3.ProjectOnPlane(fingerDir, upDir).normalized;
                                if (spoutForward.sqrMagnitude < 0.01f) spoutForward = fingerDir;
                                pivot.transform.rotation = Quaternion.LookRotation(spoutForward, upDir);
                            }
                            else
                            {
                                Vector3 tiltedDir = (bladeDir + fingerDir * 0.22f - palmDir * 0.30f).normalized;
                                Vector3 orthoForward = Vector3.ProjectOnPlane(fingerDir, tiltedDir).normalized;
                                if (orthoForward.sqrMagnitude < 0.01f) orthoForward = fingerDir;
                                pivot.transform.rotation = Quaternion.LookRotation(orthoForward, tiltedDir);
                            }
                            oriented = true;
                        }
                    }
                }

                if (!oriented)
                {
                    pivot.transform.localPosition = new Vector3(0f, 0.04f, 0.01f);
                    pivot.transform.localRotation = isWateringCan ? Quaternion.identity : Quaternion.Euler(0f, 0f, -62f);
                }
            }

            float curWorldLen = 0f;
            var mfCheck = model.GetComponentInChildren<MeshFilter>(true);
            if (mfCheck != null && mfCheck.sharedMesh != null)
            {
                Vector3 meshSize = mfCheck.sharedMesh.bounds.size;
                Vector3 lossy = mfCheck.transform.lossyScale;
                Vector3 unrotatedWorld = new Vector3(
                    meshSize.x * Mathf.Abs(lossy.x),
                    meshSize.y * Mathf.Abs(lossy.y),
                    meshSize.z * Mathf.Abs(lossy.z));
                curWorldLen = Mathf.Max(unrotatedWorld.x, Mathf.Max(unrotatedWorld.y, unrotatedWorld.z));
            }

            if (curWorldLen <= 0.0001f)
            {
                var mrCheck = model.GetComponentInChildren<Renderer>(true);
                if (mrCheck != null)
                {
                    curWorldLen = Mathf.Max(mrCheck.bounds.size.x, Mathf.Max(mrCheck.bounds.size.y, mrCheck.bounds.size.z));
                }
            }

            if (curWorldLen > 0.0001f)
            {
                float scaleFactor = Mathf.Clamp(targetWorldLength / curWorldLen, 0.01f, 200f);
                pivot.transform.localScale = Vector3.one * scaleFactor;
            }

            if (string.Equals(propName, "Prop_FishingRod", StringComparison.Ordinal))
            {
                var tipObj = new GameObject("FishingRodTip");
                tipObj.transform.SetParent(model.transform, false);
                if (customPrefab == null)
                {
                    tipObj.transform.localPosition = new Vector3(0f, 1.26f, 0.06f);
                }
                else if (mfCheck != null && mfCheck.sharedMesh != null)
                {
                    Vector3 maxBounds = mfCheck.sharedMesh.bounds.max;
                    tipObj.transform.localPosition = new Vector3(0f, maxBounds.y, 0f);
                }
                else
                {
                    tipObj.transform.localPosition = new Vector3(0f, 1.20f, 0f);
                }
                _fishingRodTip = tipObj.transform;
            }

            return pivot;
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
            if (_shieldObj != null) _shieldObj.SetActive(!showTool && _isShieldEquipped);
            if (_greatSwordObj != null) _greatSwordObj.SetActive(!showTool && _activeWeapon == WeaponArchetype.HeavyGreatsword);
            if (_bowObj != null) _bowObj.SetActive(!showTool && _activeWeapon == WeaponArchetype.RangedBowStaff && _isRangedBow);
            if (_arcaneStaffObj != null) _arcaneStaffObj.SetActive(!showTool && _activeWeapon == WeaponArchetype.RangedBowStaff && !_isRangedBow);

            if (_rodObj != null) _rodObj.SetActive(activeTool == HaonToolKind.FishingRod);
            if (_pickaxeObj != null) _pickaxeObj.SetActive(activeTool == HaonToolKind.Pickaxe);
            if (_axeObj != null) _axeObj.SetActive(activeTool == HaonToolKind.Axe);
            if (_shovelObj != null) _shovelObj.SetActive(activeTool == HaonToolKind.Shovel);
            if (_wateringCanObj != null) _wateringCanObj.SetActive(activeTool == HaonToolKind.WateringCan);

            if (showTool)
            {
                SetActiveWeaponTrailEmitting(false);
            }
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

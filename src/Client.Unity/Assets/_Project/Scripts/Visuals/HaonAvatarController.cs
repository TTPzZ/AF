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

    public class HaonAvatarController : MonoBehaviour
    {
        [Header("Character Variants by Skin")]
        [SerializeField] private GameObject utcDefaultPrefab;
        [SerializeField] private GameObject yukoGardenPrefab;
        [SerializeField] private GameObject misakiChefPrefab;
        [SerializeField] private GameObject utcKnightPrefab;
        [SerializeField] private GameObject yukoMasterPrefab;

        [Header("Combat & Profession Props")]
        [SerializeField] private GameObject greatSwordPrefab;
        [SerializeField] private GameObject twinDaggerRightPrefab;
        [SerializeField] private GameObject twinDaggerLeftPrefab;
        [SerializeField] private GameObject fishingRodPrefab;
        [SerializeField] private GameObject pickaxePrefab;
        [SerializeField] private GameObject axePrefab;
        [SerializeField] private GameObject shovelPrefab;

        [Header("Animation & Ground Shadow")]
        [SerializeField] private RuntimeAnimatorController humanoidController;
        [SerializeField] private Material blobShadowMaterial;
        [SerializeField] private float avatarScale = 1.32f;

        private GameObject _avatarInstance;
        private Animator _avatarAnimator;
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
        public bool HasLoadedVariantPrefab => utcDefaultPrefab != null || yukoGardenPrefab != null || misakiChefPrefab != null;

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
            if (_avatarInstance != null && string.Equals(_activeSkinId, resolvedSkin, System.StringComparison.Ordinal))
            {
                return;
            }

            GameObject variantPrefab = ResolvePrefabForSkin(resolvedSkin);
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

            _avatarInstance = Instantiate(variantPrefab, modelSlot, false);
            _avatarInstance.name = "HaonAvatarRoot";
            _avatarInstance.transform.localPosition = Vector3.zero;
            _avatarInstance.transform.localRotation = Quaternion.identity;
            _avatarInstance.transform.localScale = Vector3.one * avatarScale;

            StripVisualColliders(_avatarInstance);

            _avatarAnimator = _avatarInstance.GetComponentInChildren<Animator>(true);
            if (_avatarAnimator != null)
            {
                if (humanoidController != null)
                {
                    _avatarAnimator.runtimeAnimatorController = humanoidController;
                }
                _avatarAnimator.applyRootMotion = false;
            }

            ResolvePropMounts();
            BuildAttachedProps();
            RefreshEquippedPropsVisibility();

            if (TryGetComponent<PlayerAnimationDriver>(out var animDriver))
            {
                animDriver.ResolveAnimatorAndRig();
            }
        }

        public void SetWeaponArchetype(WeaponArchetype archetype)
        {
            _activeWeapon = archetype;
            RefreshEquippedPropsVisibility();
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
            _rightDaggerObj = AttachPropPrefab(twinDaggerRightPrefab, _propRightMount, "Prop_TwinDaggerR");
            _leftDaggerObj = AttachPropPrefab(twinDaggerLeftPrefab, _propLeftMount, "Prop_TwinDaggerL");
            _greatSwordObj = AttachPropPrefab(greatSwordPrefab, _propRightMount, "Prop_GreatSword");
            _arcaneStaffObj = BuildArcaneStaffProp(_propRightMount);
            _rodObj = AttachPropPrefab(fishingRodPrefab, _propRightMount, "Prop_FishingRod");
            _pickaxeObj = AttachPropPrefab(pickaxePrefab, _propRightMount, "Prop_Pickaxe");
            _axeObj = AttachPropPrefab(axePrefab, _propRightMount, "Prop_Axe");
            _shovelObj = AttachPropPrefab(shovelPrefab, _propRightMount, "Prop_Shovel");
        }

        private static GameObject AttachPropPrefab(GameObject prefab, Transform mount, string nameOverride)
        {
            if (prefab == null || mount == null) return null;
            var go = Instantiate(prefab, mount, false);
            go.name = nameOverride;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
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
            if (string.Equals(parent.name, name, System.StringComparison.Ordinal)) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindDeepChild(parent.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }
    }
}

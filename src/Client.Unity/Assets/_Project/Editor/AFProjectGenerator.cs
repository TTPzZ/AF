using System;
using System.Collections.Generic;
using System.IO;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.Homestead;
using AF.Client.Network;
using AF.Client.UI;
using AF.Client.Visuals;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AF.Client.Editor
{
    public static class AFProjectGenerator
    {
        private const string RootAssets = "Assets/_Project";
        private const string MeshesDir = RootAssets + "/Meshes";
        private const string AnimationsDir = RootAssets + "/Animations";
        private const string MaterialsDir = RootAssets + "/Materials";
        private const string InputActionsDir = RootAssets + "/InputActions";
        private const string PrefabsDir = RootAssets + "/Prefabs";
        private const string ScenesDir = RootAssets + "/Scenes";

        private const string UrpRendererPath = MaterialsDir + "/AF_URP_Renderer.asset";
        private const string UrpAssetPath = MaterialsDir + "/AF_URP_Asset.asset";
        private const string VolumeProfilePath = MaterialsDir + "/AF_VolumeProfile.asset";
        private const string InputActionsPath = InputActionsDir + "/PlayerControls.inputactions";
        private const string NetworkPrefabsListPath = PrefabsDir + "/AF_NetworkPrefabs.asset";

        [MenuItem("AF/Generate Vertical Slice Project")]
        public static void GenerateAllMenu()
        {
            GenerateAllInternal();
        }

        public static void GenerateAllFromCli()
        {
            try
            {
                GenerateAllInternal();
                Debug.Log("[AFProjectGenerator] GenerateAllFromCli completed successfully.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AFProjectGenerator] Failed: {ex}");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
            }
        }

        private static void GenerateAllInternal()
        {
            EnsureFolders();
            EnsureActiveInputHandlerBoth();

            // 0. Ensure Vietnamese OFL fonts and TMP Essential Resources are ready
            FontAndTmpSetup.EnsureReady();

            // 1. Create and assign URP pipeline & post-processing volume profile BEFORE creating materials
            EnsureUrpPipeline();
            var volumeProfile = EnsureVolumeProfile();

            // 2. Generate and persist all 3D Low-Poly Stylized Meshes
            var meshes = EnsureLowPolyMeshes();

            // 3. Generate Mixamo-ready Humanoid Animator Controller & Clips
            var humanoidController = HumanoidControllerBuilder.EnsureController();

            // 4. Create URP Lit materials
            var matGroundGrass = CreateOrUpdateMaterial("Mat_GroundGrass", new Color(0.28f, 0.48f, 0.24f), 0.15f);
            var matGroundArena = CreateOrUpdateMaterial("Mat_GroundArena", new Color(0.22f, 0.20f, 0.25f), 0.20f);
            var matPlayer = CreateOrUpdateMaterial("Mat_Player", new Color(0.24f, 0.56f, 0.88f), 0.28f);
            var matPlayerSkin = CreateOrUpdateMaterial("Mat_PlayerSkin", new Color(0.91f, 0.72f, 0.58f), 0.20f);
            var matPlayerMetal = CreateOrUpdateMaterial("Mat_PlayerMetal", new Color(0.75f, 0.80f, 0.86f), 0.55f, metallic: 0.65f);
            var matWood = CreateOrUpdateMaterial("Mat_Wood", new Color(0.48f, 0.31f, 0.18f), 0.20f);
            var matBoss = CreateOrUpdateMaterial("Mat_Boss", new Color(0.46f, 0.16f, 0.58f), 0.42f, metallic: 0.35f);
            var matBossWeapon = CreateOrUpdateMaterial("Mat_BossWeapon", new Color(0.25f, 0.12f, 0.20f), 0.50f, metallic: 0.55f);
            var matTelegraph = CreateOrUpdateTransparentMaterial("Mat_TelegraphRing", new Color(1.0f, 0.55f, 0.08f, 0.65f));
            var matLootBag = CreateOrUpdateMaterial("Mat_LootBag", new Color(0.88f, 0.68f, 0.20f), 0.25f);
            var matSoil = CreateOrUpdateMaterial("Mat_Soil", new Color(0.42f, 0.28f, 0.18f), 0.12f);
            var matCrop = CreateOrUpdateMaterial("Mat_Crop", new Color(0.25f, 0.80f, 0.30f), 0.22f);
            var matCooking = CreateOrUpdateMaterial("Mat_CookingStation", new Color(0.82f, 0.40f, 0.18f), 0.25f);
            var matAlchemyCauldron = CreateOrUpdateMaterial("Mat_AlchemyCauldron", new Color(0.24f, 0.72f, 0.52f), 0.50f, metallic: 0.35f, emissionColor: new Color(0.10f, 0.32f, 0.22f));
            var matWater = CreateOrUpdateMaterial("Mat_FishingWater", new Color(0.14f, 0.48f, 0.82f), 0.75f);
            var matOreIron = CreateOrUpdateMaterial("Mat_OreIron", new Color(0.55f, 0.58f, 0.62f), 0.35f, metallic: 0.35f);
            var matOreCoal = CreateOrUpdateMaterial("Mat_OreCoal", new Color(0.18f, 0.18f, 0.20f), 0.20f);
            var matOreGold = CreateOrUpdateMaterial("Mat_OreGold", new Color(0.95f, 0.76f, 0.18f), 0.55f, metallic: 0.60f);
            var matOreMythril = CreateOrUpdateMaterial("Mat_OreMythril", new Color(0.24f, 0.86f, 0.92f), 0.55f, metallic: 0.40f);
            var matOreAncient = CreateOrUpdateMaterial("Mat_OreAncientCrystal", new Color(0.32f, 0.78f, 0.96f), 0.72f, metallic: 0.35f, emissionColor: new Color(0.14f, 0.38f, 0.56f));
            var matOreGeode = CreateOrUpdateMaterial("Mat_OreGeode", new Color(0.54f, 0.32f, 0.78f), 0.60f, metallic: 0.25f, emissionColor: new Color(0.18f, 0.08f, 0.32f));
            var matArenaGuard = CreateOrUpdateMaterial("Mat_ArenaGuard", new Color(0.34f, 0.20f, 0.22f), 0.45f, metallic: 0.45f);
            var matPortal = CreateOrUpdateMaterial("Mat_Portal", new Color(0.56f, 0.24f, 0.88f), 0.45f, emissionColor: new Color(0.32f, 0.12f, 0.55f));
            var matTerminal = CreateOrUpdateMaterial("Mat_Terminal", new Color(0.18f, 0.72f, 0.64f), 0.30f);
            var matPineFoliage = CreateOrUpdateMaterial("Mat_PineFoliage", new Color(0.17f, 0.38f, 0.20f), 0.15f);
            var matRock = CreateOrUpdateMaterial("Mat_Rock", new Color(0.42f, 0.44f, 0.47f), 0.15f);

            // 5. Generate InputActions
            var inputAsset = EnsureInputActionsAsset();

            // 6. Generate Networked Prefabs + NetworkPrefabsList
            var playerPrefab = CreatePlayerPrefab(
                meshes,
                humanoidController,
                matPlayer,
                matPlayerSkin,
                matPlayerMetal,
                matWood,
                inputAsset);

            var bossPrefab = CreateBossPrefab(meshes, matBoss, matBossWeapon, matTelegraph);
            var lootBagPrefab = CreateLootBagPrefab(meshes, matLootBag);
            var networkPrefabsList = EnsureNetworkPrefabsList(playerPrefab, bossPrefab, lootBagPrefab);

            // 7. Generate Scenes
            string homesteadScenePath = ScenesDir + "/" + AFSceneNames.HomesteadScene + ".unity";
            string bossArenaScenePath = ScenesDir + "/" + AFSceneNames.BossArenaScene + ".unity";

            BuildHomesteadScene(
                homesteadScenePath,
                playerPrefab,
                networkPrefabsList,
                volumeProfile,
                meshes,
                matGroundGrass,
                matWood,
                matWater,
                matPortal,
                matTerminal,
                matPineFoliage,
                matRock,
                matOreIron,
                matOreCoal,
                matOreGold,
                matOreMythril,
                matOreAncient,
                matOreGeode,
                matAlchemyCauldron);

            BuildBossArenaScene(
                bossArenaScenePath,
                playerPrefab,
                bossPrefab,
                lootBagPrefab,
                networkPrefabsList,
                volumeProfile,
                meshes,
                matGroundArena,
                matOreIron,
                matOreCoal,
                matOreGold,
                matOreMythril,
                matPortal,
                matPineFoliage,
                matRock,
                matArenaGuard);

            // Keep unused material references clean (referenced by assets)
            _ = matSoil;
            _ = matCrop;
            _ = matCooking;

            // 8. Update EditorBuildSettings
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(homesteadScenePath, true),
                new EditorBuildSettingsScene(bossArenaScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EnsureActiveInputHandlerBoth();
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets", "_Project");
            EnsureFolder(RootAssets, "Meshes");
            EnsureFolder(RootAssets, "Animations");
            EnsureFolder(RootAssets, "Materials");
            EnsureFolder(RootAssets, "InputActions");
            EnsureFolder(RootAssets, "Prefabs");
            EnsureFolder(RootAssets, "Scenes");
        }

        private static void EnsureFolder(string parent, string folderName)
        {
            string full = parent + "/" + folderName;
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }

        private static void EnsureActiveInputHandlerBoth()
        {
            var settingsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (settingsAssets != null && settingsAssets.Length > 0 && settingsAssets[0] != null)
            {
                var so = new SerializedObject(settingsAssets[0]);
                var prop = so.FindProperty("activeInputHandler");
                if (prop != null && prop.intValue != 2)
                {
                    prop.intValue = 2;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    AssetDatabase.SaveAssets();
                }
            }

            string settingsPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ProjectSettings", "ProjectSettings.asset"));
            if (File.Exists(settingsPath))
            {
                string content = File.ReadAllText(settingsPath);
                string updated = System.Text.RegularExpressions.Regex.Replace(
                    content,
                    @"activeInputHandler:\s*-?\d+",
                    "activeInputHandler: 2");
                if (updated != content)
                {
                    File.WriteAllText(settingsPath, updated);
                }
            }
        }

        private static void EnsureUrpPipeline()
        {
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(UrpRendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, UrpRendererPath);
            }

            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urpAsset == null)
            {
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urpAsset, UrpAssetPath);
            }

            urpAsset.shadowDistance = 50f;
            urpAsset.shadowCascadeCount = 2;
            urpAsset.msaaSampleCount = 4;

            using (var so = new SerializedObject(urpAsset))
            {
                SetBoolProp(so, "m_MainLightShadowsSupported", true);
                SetBoolProp(so, "m_SoftShadowsSupported", true);
                SetIntProp(so, "m_SoftShadowQuality", 2);
                SetIntProp(so, "m_MainLightShadowmapResolution", 2048);
                SetFloatProp(so, "m_ShadowDistance", 50f);
                SetIntProp(so, "m_ShadowCascadeCount", 2);
                SetIntProp(so, "m_MSAA", 4);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            QualitySettings.renderPipeline = urpAsset;
            QualitySettings.shadows = UnityEngine.ShadowQuality.All;
            QualitySettings.shadowDistance = 50f;
            QualitySettings.shadowCascades = 2;

            EditorUtility.SetDirty(rendererData);
            EditorUtility.SetDirty(urpAsset);
            AssetDatabase.SaveAssets();
        }

        private static void SetBoolProp(SerializedObject so, string name, bool val)
        {
            var p = so.FindProperty(name);
            if (p != null) p.boolValue = val;
        }

        private static void SetIntProp(SerializedObject so, string name, int val)
        {
            var p = so.FindProperty(name);
            if (p != null) p.intValue = val;
        }

        private static void SetFloatProp(SerializedObject so, string name, float val)
        {
            var p = so.FindProperty(name);
            if (p != null) p.floatValue = val;
        }

        private static ScriptableObject EnsureVolumeProfile()
        {
            var volumeProfileType = Type.GetType("UnityEngine.Rendering.VolumeProfile, Unity.RenderPipelines.Core.Runtime");
            if (volumeProfileType == null)
            {
                Debug.LogWarning("[AFProjectGenerator] VolumeProfile type not found; skipping post-process profile.");
                return null;
            }

            var profile = AssetDatabase.LoadAssetAtPath(VolumeProfilePath, volumeProfileType) as ScriptableObject;
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance(volumeProfileType);
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            ConfigureVolumeOverride(profile, volumeProfileType, "UnityEngine.Rendering.Universal.Bloom, Unity.RenderPipelines.Universal.Runtime", comp =>
            {
                SetVolumeParam(comp, "threshold", 0.95f);
                SetVolumeParam(comp, "intensity", 0.35f);
                SetVolumeParam(comp, "scatter", 0.60f);
            });

            var tonemappingModeType = Type.GetType("UnityEngine.Rendering.Universal.TonemappingMode, Unity.RenderPipelines.Universal.Runtime");
            object acesMode = tonemappingModeType != null ? Enum.Parse(tonemappingModeType, "ACES") : 2;
            ConfigureVolumeOverride(profile, volumeProfileType, "UnityEngine.Rendering.Universal.Tonemapping, Unity.RenderPipelines.Universal.Runtime", comp =>
            {
                SetVolumeParam(comp, "mode", acesMode);
            });

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static void ConfigureVolumeOverride(ScriptableObject profile, Type profileType, string componentTypeName, Action<ScriptableObject> configure)
        {
            var compType = Type.GetType(componentTypeName);
            if (compType == null) return;

            var tryGetMethod = profileType.GetMethod("TryGet", new[] { typeof(Type), Type.GetType("UnityEngine.Rendering.VolumeComponent, Unity.RenderPipelines.Core.Runtime").MakeByRefType() });
            ScriptableObject comp = null;

            // Find existing component in profile.components list
            var componentsField = profileType.GetField("components");
            var componentsList = componentsField?.GetValue(profile) as System.Collections.IList;
            if (componentsList != null)
            {
                for (int i = 0; i < componentsList.Count; i++)
                {
                    if (componentsList[i] != null && compType.IsInstanceOfType(componentsList[i]))
                    {
                        comp = componentsList[i] as ScriptableObject;
                        break;
                    }
                }
            }

            if (comp == null)
            {
                var addMethod = profileType.GetMethod("Add", new[] { typeof(Type), typeof(bool) });
                comp = addMethod?.Invoke(profile, new object[] { compType, true }) as ScriptableObject;
            }

            if (comp != null)
            {
                var activeProp = comp.GetType().GetProperty("active");
                activeProp?.SetValue(comp, true);
                configure?.Invoke(comp);
                if (!AssetDatabase.IsSubAsset(comp) && AssetDatabase.GetAssetPath(comp) != VolumeProfilePath)
                {
                    AssetDatabase.AddObjectToAsset(comp, profile);
                }
                EditorUtility.SetDirty(comp);
            }
        }

        private static void SetVolumeParam(object volumeComponent, string fieldName, object value)
        {
            var field = volumeComponent.GetType().GetField(fieldName);
            var param = field?.GetValue(volumeComponent);
            if (param == null) return;

            var overrideMethod = param.GetType().GetMethod("Override");
            overrideMethod?.Invoke(param, new[] { value });
        }

        private static Dictionary<string, Mesh> EnsureLowPolyMeshes()
        {
            var built = LowPolyMeshFactory.BuildAllMeshes();
            var persisted = new Dictionary<string, Mesh>(StringComparer.Ordinal);

            foreach (var kvp in built)
            {
                string path = $"{MeshesDir}/{kvp.Key}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing == null)
                {
                    AssetDatabase.CreateAsset(kvp.Value, path);
                    persisted[kvp.Key] = kvp.Value;
                }
                else
                {
                    EditorUtility.CopySerialized(kvp.Value, existing);
                    existing.name = kvp.Key;
                    EditorUtility.SetDirty(existing);
                    UnityEngine.Object.DestroyImmediate(kvp.Value);
                    persisted[kvp.Key] = existing;
                }
            }

            AssetDatabase.SaveAssets();
            return persisted;
        }

        private static Material CreateOrUpdateMaterial(
            string matName,
            Color color,
            float smoothness = 0.25f,
            float metallic = 0f,
            Color? emissionColor = null)
        {
            string path = $"{MaterialsDir}/{matName}.mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader && shader != null)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            if (emissionColor.HasValue && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionColor.Value);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateTransparentMaterial(string matName, Color color)
        {
            var mat = CreateOrUpdateMaterial(matName, color, 0.2f);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static InputActionAsset EnsureInputActionsAsset()
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", InputActionsPath));
            const string json = @"{
    ""name"": ""PlayerControls"",
    ""maps"": [
        {
            ""name"": ""Gameplay"",
            ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0001"",
            ""actions"": [
                { ""name"": ""Move"", ""type"": ""Value"", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0002"", ""expectedControlType"": ""Vector2"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": true },
                { ""name"": ""Aim"", ""type"": ""Value"", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0003"", ""expectedControlType"": ""Vector2"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": true },
                { ""name"": ""Attack"", ""type"": ""Button"", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0004"", ""expectedControlType"": ""Button"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": false },
                { ""name"": ""Parry"", ""type"": ""Button"", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0005"", ""expectedControlType"": ""Button"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": false },
                { ""name"": ""Dodge"", ""type"": ""Button"", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0006"", ""expectedControlType"": ""Button"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": false },
                { ""name"": ""Interact"", ""type"": ""Button"", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0007"", ""expectedControlType"": ""Button"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": false },
                { ""name"": ""SwapWeapon"", ""type"": ""Button"", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0008"", ""expectedControlType"": ""Button"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": false },
                { ""name"": ""UseFlask"", ""type"": ""Button"", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0009"", ""expectedControlType"": ""Button"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": false },
                { ""name"": ""Sprint"", ""type"": ""Button"", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a000a"", ""expectedControlType"": ""Button"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": false }
            ],
            ""bindings"": [
                { ""name"": ""WASD"", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0010"", ""path"": ""2DVector"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Move"", ""isComposite"": true, ""isPartOfComposite"": false },
                { ""name"": ""up"", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0011"", ""path"": ""<Keyboard>/w"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Move"", ""isComposite"": false, ""isPartOfComposite"": true },
                { ""name"": ""down"", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0012"", ""path"": ""<Keyboard>/s"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Move"", ""isComposite"": false, ""isPartOfComposite"": true },
                { ""name"": ""left"", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0013"", ""path"": ""<Keyboard>/a"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Move"", ""isComposite"": false, ""isPartOfComposite"": true },
                { ""name"": ""right"", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0014"", ""path"": ""<Keyboard>/d"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Move"", ""isComposite"": false, ""isPartOfComposite"": true },
                { ""name"": """", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0015"", ""path"": ""<Gamepad>/leftStick"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Move"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0016"", ""path"": ""<Mouse>/position"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Aim"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0017"", ""path"": ""<Gamepad>/rightStick"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Aim"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0018"", ""path"": ""<Mouse>/leftButton"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Attack"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0019"", ""path"": ""<Gamepad>/buttonWest"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Attack"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0020"", ""path"": ""<Mouse>/rightButton"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Parry"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0021"", ""path"": ""<Gamepad>/leftShoulder"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Parry"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0022"", ""path"": ""<Keyboard>/space"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Dodge"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0023"", ""path"": ""<Gamepad>/buttonSouth"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Dodge"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0024"", ""path"": ""<Keyboard>/e"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Interact"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0025"", ""path"": ""<Gamepad>/buttonNorth"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Interact"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0026"", ""path"": ""<Keyboard>/q"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""SwapWeapon"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0027"", ""path"": ""<Gamepad>/buttonEast"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""SwapWeapon"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0028"", ""path"": ""<Keyboard>/f"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""UseFlask"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0029"", ""path"": ""<Gamepad>/dpad/up"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""UseFlask"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a002a"", ""path"": ""<Keyboard>/leftShift"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Sprint"", ""isComposite"": false, ""isPartOfComposite"": false },
                { ""name"": """", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a002b"", ""path"": ""<Gamepad>/leftStickPress"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Sprint"", ""isComposite"": false, ""isPartOfComposite"": false }
            ]
        }
    ],
    ""controlSchemes"": []
}";
            File.WriteAllText(fullPath, json.Replace("\r\n", "\n"));
            AssetDatabase.ImportAsset(InputActionsPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
        }

        private static GameObject CreateMeshPart(
            string partName,
            Transform parent,
            Mesh mesh,
            Material material,
            Vector3 localPosition,
            Vector3 localEuler = default)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            return go;
        }

        private static GameObject CreatePlayerPrefab(
            Dictionary<string, Mesh> meshes,
            RuntimeAnimatorController humanoidController,
            Material matPlayer,
            Material matSkin,
            Material matMetal,
            Material matWood,
            InputActionAsset inputAsset)
        {
            string path = PrefabsDir + "/PlayerNetworkPrefab.prefab";
            var root = new GameObject("PlayerNetworkPrefab");
            root.tag = "Player";

            var cc = root.AddComponent<CharacterController>();
            cc.height = 2f;
            cc.radius = 0.5f;
            cc.center = Vector3.zero;

            root.AddComponent<NetworkObject>();
            var combat = root.AddComponent<PlayerCombatController>();
            combat.SetInputActionAsset(inputAsset);
            root.AddComponent<PlayerAnimationDriver>();
            root.AddComponent<DiegeticCombatRing>();
            root.AddComponent<PlayerCosmeticController>();

            // ModelSlot (Transform only — NO Animator on ModelSlot itself for Mixamo drag-and-drop)
            var modelSlot = new GameObject("ModelSlot");
            modelSlot.transform.SetParent(root.transform, false);
            modelSlot.transform.localPosition = new Vector3(0f, -1.0f, 0f);

            // ProceduralHeroRig (default child with HumanoidCombatController)
            var rig = new GameObject("ProceduralHeroRig");
            rig.transform.SetParent(modelSlot.transform, false);
            var animator = rig.AddComponent<Animator>();
            animator.runtimeAnimatorController = humanoidController;
            animator.applyRootMotion = false;

            var hips = new GameObject("Hips");
            hips.transform.SetParent(rig.transform, false);
            hips.transform.localPosition = new Vector3(0f, 0.90f, 0f);

            var spine = new GameObject("Spine");
            spine.transform.SetParent(hips.transform, false);
            spine.transform.localPosition = new Vector3(0f, 0.14f, 0f);

            var chest = CreateMeshPart("Chest", spine.transform, meshes["Mesh_Hero_Torso"], matPlayer, new Vector3(0f, 0.10f, 0f));

            CreateMeshPart("Head", chest.transform, meshes["Mesh_Hero_Head"], matSkin, new Vector3(0f, 0.48f, 0f));

            var leftArm = CreateMeshPart("LeftArm", chest.transform, meshes["Mesh_Hero_Limb"], matPlayer, new Vector3(-0.34f, 0.36f, 0f));
            CreateMeshPart("Shield", leftArm.transform, meshes["Mesh_Hero_Shield"], matWood, new Vector3(-0.14f, -0.32f, 0.10f), new Vector3(0f, 90f, 0f));

            var rightArm = CreateMeshPart("RightArm", chest.transform, meshes["Mesh_Hero_Limb"], matPlayer, new Vector3(0.34f, 0.36f, 0f));
            var weaponSocket = new GameObject("WeaponSocket");
            weaponSocket.transform.SetParent(rightArm.transform, false);
            weaponSocket.transform.localPosition = new Vector3(0f, -0.50f, 0.12f);
            weaponSocket.transform.localRotation = Quaternion.Euler(80f, 0f, 0f);
            CreateMeshPart("Sword", weaponSocket.transform, meshes["Mesh_Hero_Sword"], matMetal, Vector3.zero);

            CreateMeshPart("LeftLeg", hips.transform, meshes["Mesh_Hero_Limb"], matWood, new Vector3(-0.15f, -0.05f, 0f));
            CreateMeshPart("RightLeg", hips.transform, meshes["Mesh_Hero_Limb"], matWood, new Vector3(0.15f, -0.05f, 0f));

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateBossPrefab(
            Dictionary<string, Mesh> meshes,
            Material matBoss,
            Material matBossWeapon,
            Material matTelegraph)
        {
            string path = PrefabsDir + "/BossNetworkPrefab.prefab";
            var root = new GameObject("BossNetworkPrefab");
            root.tag = "Boss";

            var col = root.AddComponent<BoxCollider>();
            col.center = Vector3.zero;
            col.size = new Vector3(2.2f, 2.6f, 2.2f);

            // Articulated Dark Souls Sentinel Rig for pure-animation telegraphs
            var bossHips = new GameObject("BossHips");
            bossHips.transform.SetParent(root.transform, false);

            var bossTorso = CreateMeshPart("BossTorso", bossHips.transform, meshes["Mesh_Boss_SentinelBody"], matBoss, new Vector3(0f, 0.1f, 0f));

            var bossCore = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bossCore.name = "BossCore";
            bossCore.transform.SetParent(bossTorso.transform, false);
            bossCore.transform.localPosition = new Vector3(0f, 0.12f, 0.72f);
            bossCore.transform.localScale = new Vector3(0.42f, 0.42f, 0.28f);
            bossCore.GetComponent<Renderer>().sharedMaterial = matTelegraph;
            UnityEngine.Object.DestroyImmediate(bossCore.GetComponent<Collider>());

            var bossHead = CreateMeshPart("BossHead", bossTorso.transform, meshes["Mesh_Hero_Head"], matBoss, new Vector3(0f, 1.15f, 0.10f));
            bossHead.transform.localScale = new Vector3(1.25f, 1.25f, 1.25f);

            var eyeL = GameObject.CreatePrimitive(PrimitiveType.Cube);
            eyeL.name = "BossEyeL";
            eyeL.transform.SetParent(bossHead.transform, false);
            eyeL.transform.localPosition = new Vector3(-0.16f, 0.05f, 0.24f);
            eyeL.transform.localScale = new Vector3(0.11f, 0.06f, 0.08f);
            eyeL.GetComponent<Renderer>().sharedMaterial = matTelegraph;
            UnityEngine.Object.DestroyImmediate(eyeL.GetComponent<Collider>());

            var eyeR = GameObject.CreatePrimitive(PrimitiveType.Cube);
            eyeR.name = "BossEyeR";
            eyeR.transform.SetParent(bossHead.transform, false);
            eyeR.transform.localPosition = new Vector3(0.16f, 0.05f, 0.24f);
            eyeR.transform.localScale = new Vector3(0.11f, 0.06f, 0.08f);
            eyeR.GetComponent<Renderer>().sharedMaterial = matTelegraph;
            UnityEngine.Object.DestroyImmediate(eyeR.GetComponent<Collider>());

            var leftArm = CreateMeshPart("BossLeftArm", bossTorso.transform, meshes["Mesh_Hero_Limb"], matBoss, new Vector3(-0.88f, 0.58f, 0.05f));
            leftArm.transform.localScale = new Vector3(1.55f, 1.45f, 1.55f);

            var rightArm = CreateMeshPart("BossRightArm", bossTorso.transform, meshes["Mesh_Hero_Limb"], matBoss, new Vector3(0.88f, 0.58f, 0.05f));
            rightArm.transform.localScale = new Vector3(1.55f, 1.45f, 1.55f);

            var weaponPivot = new GameObject("BossWeaponPivot");
            weaponPivot.transform.SetParent(rightArm.transform, false);
            weaponPivot.transform.localPosition = new Vector3(0f, -0.58f, 0.14f);
            weaponPivot.transform.localRotation = Quaternion.Euler(68f, 0f, -8f);

            var greatblade = CreateMeshPart("BossGreatblade", weaponPivot.transform, meshes["Mesh_Boss_SentinelWeapon"], matBossWeapon, Vector3.zero);
            greatblade.transform.localScale = new Vector3(1.15f, 1.25f, 1.15f);

            var weaponTip = new GameObject("WeaponTip");
            weaponTip.transform.SetParent(weaponPivot.transform, false);
            weaponTip.transform.localPosition = new Vector3(0f, 1.85f, 0f);

            // Inactive compatibility ring (pure-animation telegraphs disable floor circles at runtime)
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "TelegraphRing";
            ring.transform.SetParent(root.transform, false);
            ring.transform.localPosition = new Vector3(0f, -1.12f, 0f);
            ring.transform.localScale = new Vector3(8.4f, 0.04f, 8.4f);
            ring.GetComponent<Renderer>().sharedMaterial = matTelegraph;
            UnityEngine.Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.SetActive(false);

            root.AddComponent<NetworkObject>();
            root.AddComponent<BossAnimationDriver>();
            root.AddComponent<BossTelegraphAI>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateLootBagPrefab(Dictionary<string, Mesh> meshes, Material matLootBag)
        {
            string path = PrefabsDir + "/LootBagNetworkPrefab.prefab";
            var root = new GameObject("LootBagNetworkPrefab");
            root.tag = "LootBag";

            var mf = root.AddComponent<MeshFilter>();
            mf.sharedMesh = meshes["Mesh_LootBag"];
            var mr = root.AddComponent<MeshRenderer>();
            mr.sharedMaterial = matLootBag;

            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.30f, 0f);
            col.size = new Vector3(0.8f, 0.6f, 0.8f);

            root.AddComponent<NetworkObject>();
            root.AddComponent<DeathLootBag>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static NetworkPrefabsList EnsureNetworkPrefabsList(params GameObject[] prefabs)
        {
            var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(NetworkPrefabsListPath);
            if (list == null)
            {
                list = ScriptableObject.CreateInstance<NetworkPrefabsList>();
                AssetDatabase.CreateAsset(list, NetworkPrefabsListPath);
            }

            var existing = new HashSet<GameObject>();
            foreach (var entry in list.PrefabList)
            {
                if (entry.Prefab != null) existing.Add(entry.Prefab);
            }

            for (int i = 0; i < prefabs.Length; i++)
            {
                if (prefabs[i] != null && !existing.Contains(prefabs[i]))
                {
                    list.Add(new NetworkPrefab { Prefab = prefabs[i] });
                }
            }

            EditorUtility.SetDirty(list);
            AssetDatabase.SaveAssets();
            return list;
        }

        private static void SetupCommonSceneObjects(
            GameObject playerPrefab,
            NetworkPrefabsList prefabsList,
            ScriptableObject volumeProfile,
            Material groundMaterial,
            Vector3 groundScale,
            out CoopSessionManager coopManager)
        {
            // Camera
            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            camObj.AddComponent<AudioListener>();
            var urpCam = camObj.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            camObj.AddComponent<TopDownCameraFollow>();
            camObj.transform.position = new Vector3(0f, 14f, -10f);
            camObj.transform.LookAt(Vector3.zero);

            // Light
            var lightObj = new GameObject("Directional Light");
            var light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.color = new Color(1.0f, 0.96f, 0.88f);
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.78f;
            lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Ambient & Atmospheric Fog
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.68f, 0.84f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.50f, 0.45f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.22f, 0.18f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.70f, 0.78f, 0.86f);
            RenderSettings.fogStartDistance = 38f;
            RenderSettings.fogEndDistance = 105f;

            // Global Post-Processing Volume
            var volumeType = Type.GetType("UnityEngine.Rendering.Volume, Unity.RenderPipelines.Core.Runtime");
            if (volumeType != null && volumeProfile != null)
            {
                var volumeObj = new GameObject("Global Volume");
                var volume = volumeObj.AddComponent(volumeType);
                volumeType.GetProperty("isGlobal")?.SetValue(volume, true);
                volumeType.GetProperty("sharedProfile")?.SetValue(volume, volumeProfile);
            }

            // Ground
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = groundScale;
            ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;

            // NetworkManager + CoopSessionManager
            var netObj = new GameObject("NetworkManager");
            var nm = netObj.AddComponent<NetworkManager>();
            var utp = netObj.AddComponent<UnityTransport>();
            nm.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = utp,
                PlayerPrefab = playerPrefab,
                ConnectionApproval = true
            };
            nm.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = playerPrefab });
            if (prefabsList != null)
            {
                nm.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(prefabsList);
            }
            coopManager = netObj.AddComponent<CoopSessionManager>();

            // UGUI + TMP Canvas Root & EventSystem + BackendTerminalUI + SignalR
            var uiRoot = new GameObject("AFUIRoot");
            var canvas = uiRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            var scaler = uiRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            uiRoot.AddComponent<GraphicRaycaster>();
            uiRoot.AddComponent<GameplayHudController>();
            uiRoot.AddComponent<RpgMenuController>();
            uiRoot.AddComponent<HomesteadBuildBarUI>();
            uiRoot.AddComponent<FishingMinigameUI>();
            uiRoot.AddComponent<FarmSeedQuickbarUI>();
            uiRoot.AddComponent<FarmHubModalUI>();
            uiRoot.AddComponent<FishingHubModalUI>();
            uiRoot.AddComponent<ForgeMinigameUI>();
            uiRoot.AddComponent<ForgeHubModalUI>();
            uiRoot.AddComponent<CookingMinigameUI>();
            uiRoot.AddComponent<CookingHubModalUI>();
            uiRoot.AddComponent<SignalRWebSocketClient>();
            uiRoot.AddComponent<BackendTerminalUI>();

            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var esObj = new GameObject("EventSystem");
                esObj.AddComponent<EventSystem>();
                esObj.AddComponent<InputSystemUIInputModule>();
            }
        }

        private static void BuildHomesteadScene(
            string scenePath,
            GameObject playerPrefab,
            NetworkPrefabsList prefabsList,
            ScriptableObject volumeProfile,
            Dictionary<string, Mesh> meshes,
            Material matGround,
            Material matWood,
            Material matWater,
            Material matPortal,
            Material matTerminal,
            Material matPineFoliage,
            Material matRock,
            Material matOreIron,
            Material matOreCoal,
            Material matOreGold,
            Material matOreMythril,
            Material matOreAncient,
            Material matOreGeode,
            Material matAlchemyCauldron)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupCommonSceneObjects(playerPrefab, prefabsList, volumeProfile, matGround, new Vector3(6f, 1f, 6f), out var coopManager);

            // Homestead 20x20 Grid & Free-Build Controller (grid occupies [-20, +20] on X and Z)
            var homesteadMgrObj = new GameObject("HomesteadManager");
            homesteadMgrObj.AddComponent<HomesteadGridManager>();
            homesteadMgrObj.AddComponent<HomesteadBuildModeController>();
            homesteadMgrObj.AddComponent<HomesteadDayNightController>();
            homesteadMgrObj.AddComponent<HomesteadWeatherController>();
            homesteadMgrObj.AddComponent<CozyFarmBgmPlayer>();

            // Fishing Spot cleanly outside [-20, +20] with expanded pond + 3D visual controller
            var fish = new GameObject("FishingSpot");
            fish.tag = "Interactable";
            fish.transform.position = new Vector3(-25.8f, 0.05f, 0f);
            var waterPlane = GameObject.CreatePrimitive(PrimitiveType.Cube);
            waterPlane.name = "PondWater";
            waterPlane.transform.SetParent(fish.transform, false);
            waterPlane.transform.localScale = new Vector3(7.5f, 0.10f, 10.5f);
            waterPlane.GetComponent<Renderer>().sharedMaterial = matWater;
            UnityEngine.Object.DestroyImmediate(waterPlane.GetComponent<Collider>());
            var deepPlane = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deepPlane.name = "DeepWater";
            deepPlane.transform.SetParent(fish.transform, false);
            deepPlane.transform.localPosition = new Vector3(-1.8f, 0.015f, 0f);
            deepPlane.transform.localScale = new Vector3(3.6f, 0.10f, 6.2f);
            deepPlane.GetComponent<Renderer>().sharedMaterial = CreateOrUpdateMaterial("Mat_DeepWater", new Color(0.06f, 0.24f, 0.54f), 0.85f);
            UnityEngine.Object.DestroyImmediate(deepPlane.GetComponent<Collider>());
            CreateMeshPart("PierVisual", fish.transform, meshes["Mesh_FishingPier"], matWood, new Vector3(3.4f, 0f, 0f));
            var fishCol = fish.AddComponent<BoxCollider>();
            fishCol.center = new Vector3(2.8f, 0.35f, 0f);
            fishCol.size = new Vector3(6.2f, 0.9f, 7.5f);
            fish.AddComponent<FishingWorldVisualController>();
            fish.AddComponent<FishingSpotInteractable>();

            // Trophy Aquarium Pond beside the fishing dock cleanly outside [-20, +20]
            var aquarium = new GameObject("TrophyAquarium");
            aquarium.tag = "Interactable";
            aquarium.transform.position = new Vector3(-24.2f, 0.05f, -8.2f);
            CreateMeshPart("AquariumBasin", aquarium.transform, meshes["Mesh_AquariumBasin"], matRock, Vector3.zero);
            var aqWater = GameObject.CreatePrimitive(PrimitiveType.Cube);
            aqWater.name = "AquariumWater";
            aqWater.transform.SetParent(aquarium.transform, false);
            aqWater.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            aqWater.transform.localScale = new Vector3(3.75f, 0.08f, 3.45f);
            aqWater.GetComponent<Renderer>().sharedMaterial = matWater;
            UnityEngine.Object.DestroyImmediate(aqWater.GetComponent<Collider>());
            var aqCol = aquarium.AddComponent<BoxCollider>();
            aqCol.center = new Vector3(0.4f, 0.4f, 0f);
            aqCol.size = new Vector3(4.8f, 1.0f, 4.4f);
            aquarium.AddComponent<TrophyAquariumController>();
            aquarium.AddComponent<TrophyAquariumInteractable>();

            // Backend Terminal Kiosk cleanly outside [-20, +20]
            var kiosk = new GameObject("BackendTerminalKiosk");
            kiosk.tag = "Interactable";
            kiosk.transform.position = new Vector3(23f, 0f, -4f);
            kiosk.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            var kioskMf = kiosk.AddComponent<MeshFilter>();
            kioskMf.sharedMesh = meshes["Mesh_TerminalBoard"];
            var kioskMr = kiosk.AddComponent<MeshRenderer>();
            kioskMr.sharedMaterial = matTerminal;
            var kioskCol = kiosk.AddComponent<BoxCollider>();
            kioskCol.center = new Vector3(0f, 0.95f, 0f);
            kioskCol.size = new Vector3(1.5f, 1.9f, 0.8f);
            kiosk.AddComponent<BackendTerminalKioskInteractable>();

            // Teleport Portal -> BossArenaScene cleanly outside [-20, +20]
            var portal = new GameObject("PortalToBossArena");
            portal.tag = "Interactable";
            portal.transform.position = new Vector3(0f, 0f, 23.5f);
            var portalMf = portal.AddComponent<MeshFilter>();
            portalMf.sharedMesh = meshes["Mesh_PortalArch"];
            var portalMr = portal.AddComponent<MeshRenderer>();
            portalMr.sharedMaterial = matPortal;
            var portalCol = portal.AddComponent<BoxCollider>();
            portalCol.center = new Vector3(0f, 1.5f, 0f);
            portalCol.size = new Vector3(2.8f, 3.0f, 1.2f);
            var portalComp = portal.AddComponent<TeleportPortal>();
            portalComp.TargetSceneName = AFSceneNames.BossArenaScene;
            portalComp.ExtractTripLootOnUse = false;

            // Chill Farm World Stations cleanly outside [-20, +20]
            CreateHomesteadStation<ShippingBinInteractable>(
                "ShippingBin",
                new Vector3(10f, 0f, -22f),
                Vector3.zero,
                meshes["Mesh_ShippingBin"],
                matWood,
                new Vector3(0f, 0.48f, 0f),
                new Vector3(1.65f, 0.96f, 1.25f));

            CreateHomesteadStation<FarmShopInteractable>(
                "FarmShopStand",
                new Vector3(-10f, 0f, -22f),
                Vector3.zero,
                meshes["Mesh_FarmShopStand"],
                matTerminal,
                new Vector3(0f, 1.10f, 0f),
                new Vector3(2.10f, 2.20f, 1.25f));

            CreateHomesteadStation<VillageOrderBoardInteractable>(
                "VillageOrderBoard",
                new Vector3(22.5f, 0f, 4f),
                new Vector3(0f, -90f, 0f),
                meshes["Mesh_OrderBoard"],
                matWood,
                new Vector3(0f, 1.00f, 0f),
                new Vector3(1.50f, 2.00f, 0.80f));

            CreateHomesteadStation<FarmBedInteractable>(
                "FarmCottageBed",
                new Vector3(-22.5f, 0f, -12f),
                new Vector3(0f, 90f, 0f),
                meshes["Mesh_BedCottage"],
                matWood,
                new Vector3(0f, 0.95f, 0f),
                new Vector3(1.75f, 1.90f, 1.85f));

            CreateHomesteadStation<AlchemyCauldronInteractable>(
                "AlchemyCauldronStation",
                new Vector3(4.5f, 0f, -22.0f),
                Vector3.zero,
                meshes["Mesh_AlchemyCauldron"],
                matAlchemyCauldron,
                new Vector3(0f, 0.55f, 0f),
                new Vector3(1.40f, 1.15f, 1.40f));

            // Harvestable low-poly pine trees & boulders outside [-20, +20]
            Vector3[] treePositions =
            {
                new Vector3(-25f, 0f, -18f),
                new Vector3(-23f, 0f, 16f),
                new Vector3(-16f, 0f, 24f),
                new Vector3(16f, 0f, 24f),
                new Vector3(24f, 0f, 14f),
                new Vector3(25f, 0f, -18f),
                new Vector3(-16f, 0f, -24f),
                new Vector3(16f, 0f, -24f)
            };
            for (int i = 0; i < treePositions.Length; i++)
            {
                var tree = CreateMeshPart($"PineTree_{i}", null, meshes["Mesh_PineTree"], matPineFoliage, treePositions[i], new Vector3(0f, i * 47f, 0f));
                tree.tag = "Interactable";
                var treeCol = tree.AddComponent<CapsuleCollider>();
                treeCol.center = new Vector3(0f, 1.8f, 0f);
                treeCol.radius = 0.75f;
                treeCol.height = 3.6f;
                var treeNode = tree.AddComponent<HomesteadResourceNodeInteractable>();
                treeNode.ItemId = "mat_wood";
                treeNode.Profession = AF.Shared.Enums.ProfessionType.Farming;
            }

            Vector3[] boulderPositions =
            {
                new Vector3(-24f, 0f, -10f),
                new Vector3(24f, 0f, 8f),
                new Vector3(-10f, 0f, 25f),
                new Vector3(12f, 0f, -24f)
            };
            for (int i = 0; i < boulderPositions.Length; i++)
            {
                var rock = CreateMeshPart($"PerimeterBoulder_{i}", null, meshes["Mesh_RockBoulders"], matRock, boulderPositions[i], new Vector3(0f, i * 65f, 0f));
                rock.tag = "Interactable";
                var rockCol = rock.AddComponent<BoxCollider>();
                rockCol.center = new Vector3(0f, 0.45f, 0f);
                rockCol.size = new Vector3(1.8f, 0.9f, 1.6f);
                var rockNode = rock.AddComponent<HomesteadResourceNodeInteractable>();
                rockNode.ItemId = "mat_stone";
                rockNode.Profession = AF.Shared.Enums.ProfessionType.Mining;
            }

            // Tiered Homestead Quarry (Mining 2.0 V2 Veins & Geodes) cleanly outside [-20, +20] East/NE flank
            CreateMiningNode("Quarry_Coal", new Vector3(25.5f, 0f, 11f), "ore_coal", meshes["Mesh_OreNode"], matOreCoal, useMiningV2: true);
            CreateMiningNode("Quarry_Iron_1", new Vector3(27.5f, 0f, 13f), "ore_iron", meshes["Mesh_OreNode"], matOreIron, useMiningV2: true);
            CreateMiningNode("Quarry_Iron_2", new Vector3(25.5f, 0f, 15.5f), "ore_iron", meshes["Mesh_OreNode"], matOreIron, useMiningV2: true);
            CreateMiningNode("Quarry_Gold", new Vector3(29.0f, 0f, 15.5f), "ore_gold", meshes["Mesh_OreNode"], matOreGold, useMiningV2: true);
            CreateMiningNode("Quarry_Mythril", new Vector3(28.5f, 0f, 18.5f), "ore_mythril", meshes["Mesh_OreNode"], matOreMythril, useMiningV2: true);
            CreateMiningNode("Quarry_Geode_Rough", new Vector3(25.5f, 0f, 19.0f), "geode_rough", meshes["Mesh_GeodeNode"], matOreGeode, useMiningV2: true);
            CreateMiningNode("Quarry_AncientCrystal", new Vector3(30.5f, 0f, 20.5f), "ore_ancient_crystal", meshes["Mesh_AncientCrystalNode"], matOreAncient, useMiningV2: true);
            CreateMiningNode("Quarry_Geode_Crystal", new Vector3(27.5f, 0f, 21.5f), "geode_crystal", meshes["Mesh_GeodeNode"], matOreGeode, useMiningV2: true);

            // PlayerSpawnPoint outside [-20, +20]
            var spawnPos = new Vector3(0f, 1.0f, -22f);
            var spawnPoint = new GameObject("PlayerSpawnPoint");
            spawnPoint.transform.position = spawnPos;
            coopManager.ConfigureSoloSpawn(playerPrefab, spawnPos);
            EditorUtility.SetDirty(coopManager);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildBossArenaScene(
            string scenePath,
            GameObject playerPrefab,
            GameObject bossPrefab,
            GameObject lootBagPrefab,
            NetworkPrefabsList prefabsList,
            ScriptableObject volumeProfile,
            Dictionary<string, Mesh> meshes,
            Material matGround,
            Material matOreIron,
            Material matOreCoal,
            Material matOreGold,
            Material matOreMythril,
            Material matPortal,
            Material matPineFoliage,
            Material matRock,
            Material matArenaGuard)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupCommonSceneObjects(playerPrefab, prefabsList, volumeProfile, matGround, new Vector3(9f, 1f, 9f), out var coopManager);

            // Softcore Survival System
            var survivalObj = new GameObject("SoftcoreSurvivalSystem");
            var survival = survivalObj.AddComponent<SoftcoreSurvivalSystem>();
            var so = new SerializedObject(survival);
            so.FindProperty("lootBagPrefab").objectReferenceValue = lootBagPrefab;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Boss Instance (950 HP Standard Hardcore 2-Phase Arena encounter)
            var boss = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab);
            boss.name = "ArenaSentinelBoss";
            boss.transform.position = new Vector3(0f, 1.2f, 8.5f);
            var bossAi = boss.GetComponent<BossTelegraphAI>();
            if (bossAi != null)
            {
                var bossSo = new SerializedObject(bossAi);
                bossSo.FindProperty("bossMaxHp").floatValue = 950f;
                bossSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // Challenge Altar (Replay Boss / Toggle Hardcore <-> Nightmare + Refill Flasks)
            var altar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            altar.name = "BossChallengeAltar";
            altar.tag = "Interactable";
            altar.transform.position = new Vector3(-5.2f, 0.65f, -12f);
            altar.transform.localScale = new Vector3(1.1f, 1.3f, 1.1f);
            altar.GetComponent<Renderer>().sharedMaterial = matPortal;
            var altarOrb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            altarOrb.name = "AltarCrystal";
            altarOrb.transform.SetParent(altar.transform, false);
            altarOrb.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            altarOrb.transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);
            altarOrb.GetComponent<Renderer>().sharedMaterial = matOreMythril;
            UnityEngine.Object.DestroyImmediate(altarOrb.GetComponent<Collider>());
            altar.AddComponent<BossChallengeAltarInteractable>();

            // Mining Ore Nodes spaced cleanly along wide arena flanks
            CreateMiningNode("MiningNode_Iron", new Vector3(-16f, 0f, -2f), "ore_iron", meshes["Mesh_OreNode"], matOreIron);
            CreateMiningNode("MiningNode_Coal", new Vector3(16f, 0f, -2f), "ore_coal", meshes["Mesh_OreNode"], matOreCoal);
            CreateMiningNode("MiningNode_Mythril", new Vector3(16f, 0f, 12f), "ore_mythril", meshes["Mesh_OreNode"], matOreMythril);
            CreateMiningNode("MiningNode_Gold", new Vector3(-16f, 0f, 12f), "ore_gold", meshes["Mesh_OreNode"], matOreGold);

            // 3 Soul-like Arena Guards along flanks (drop Runes & pre-enchanted Weapons)
            CreateArenaGuard("ArenaGuard_West", new Vector3(-11.5f, 1.0f, -6.5f), elite: false, hp: 160f, meshes["Mesh_ArenaGuardBody"], matArenaGuard);
            CreateArenaGuard("ArenaGuard_East", new Vector3(11.5f, 1.0f, -6.5f), elite: false, hp: 160f, meshes["Mesh_ArenaGuardBody"], matArenaGuard);
            CreateArenaGuard("ArenaGuard_Elite", new Vector3(11.5f, 1.0f, 4.5f), elite: true, hp: 240f, meshes["Mesh_ArenaGuardBody"], matArenaGuard);

            // Return Portal -> HomesteadScene (Extracts TripLoot!)
            var returnPortal = new GameObject("ReturnPortalToHomestead");
            returnPortal.tag = "Interactable";
            returnPortal.transform.position = new Vector3(0f, 0f, -18f);
            var portalMf = returnPortal.AddComponent<MeshFilter>();
            portalMf.sharedMesh = meshes["Mesh_PortalArch"];
            var portalMr = returnPortal.AddComponent<MeshRenderer>();
            portalMr.sharedMaterial = matPortal;
            var portalCol = returnPortal.AddComponent<BoxCollider>();
            portalCol.center = new Vector3(0f, 1.5f, 0f);
            portalCol.size = new Vector3(2.8f, 3.0f, 1.2f);
            var portalComp = returnPortal.AddComponent<TeleportPortal>();
            portalComp.TargetSceneName = AFSceneNames.HomesteadScene;
            portalComp.ExtractTripLootOnUse = true;

            // 6 Tactical Arena Pillars (wide ring r = 13.5m for Soulslike & bullet-hell cover)
            for (int p = 0; p < 6; p++)
            {
                float angle = (p * 60f + 30f) * Mathf.Deg2Rad;
                Vector3 pillarPos = new Vector3(Mathf.Cos(angle) * 13.5f, 0f, Mathf.Sin(angle) * 13.5f + 2f);
                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pillar.name = $"ArenaPillar_{p}";
                pillar.transform.position = new Vector3(pillarPos.x, 2.2f, pillarPos.z);
                pillar.transform.localScale = new Vector3(1.6f, 2.2f, 1.6f);
                pillar.GetComponent<Renderer>().sharedMaterial = matRock;
            }

            // Perimeter Arena Boulders & Trees along expanded bounds
            Vector3[] arenaRocks =
            {
                new Vector3(-26f, 0f, -16f),
                new Vector3(26f, 0f, -16f),
                new Vector3(-26f, 0f, 24f),
                new Vector3(26f, 0f, 24f),
                new Vector3(0f, 0f, 29f)
            };
            for (int i = 0; i < arenaRocks.Length; i++)
            {
                var rock = CreateMeshPart($"ArenaBoulder_{i}", null, meshes["Mesh_RockBoulders"], matRock, arenaRocks[i], new Vector3(0f, i * 72f, 0f));
                var rockCol = rock.AddComponent<BoxCollider>();
                rockCol.center = new Vector3(0f, 0.45f, 0f);
                rockCol.size = new Vector3(1.8f, 0.9f, 1.6f);
            }
            CreateMeshPart("ArenaPine_0", null, meshes["Mesh_PineTree"], matPineFoliage, new Vector3(-30f, 0f, 4f));
            CreateMeshPart("ArenaPine_1", null, meshes["Mesh_PineTree"], matPineFoliage, new Vector3(30f, 0f, 4f));

            // Runtime offline solo avatar spawn point
            var spawnPos = new Vector3(0f, 1.0f, -12f);
            var spawnPoint = new GameObject("PlayerSpawnPoint");
            spawnPoint.transform.position = spawnPos;
            coopManager.ConfigureSoloSpawn(playerPrefab, spawnPos);
            EditorUtility.SetDirty(coopManager);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void CreateMiningNode(string nodeName, Vector3 position, string oreItemId, Mesh oreMesh, Material mat, bool useMiningV2 = false)
        {
            var node = new GameObject(nodeName);
            node.tag = "Interactable";
            node.transform.position = position;
            node.transform.localScale = new Vector3(1.3f, 1.3f, 1.3f);

            var mf = node.AddComponent<MeshFilter>();
            mf.sharedMesh = oreMesh;
            var mr = node.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;

            var col = node.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.55f, 0f);
            col.size = new Vector3(1.4f, 1.1f, 1.3f);

            var comp = node.AddComponent<MiningNodeInteractable>();
            comp.OreItemId = oreItemId;
            comp.UseMiningV2 = useMiningV2;
        }

        private static void CreateArenaGuard(string guardName, Vector3 position, bool elite, float hp, Mesh guardMesh, Material mat)
        {
            var go = new GameObject(guardName);
            go.transform.position = position;
            if (elite) go.transform.localScale = new Vector3(1.22f, 1.22f, 1.22f);

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = guardMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;

            var col = go.AddComponent<BoxCollider>();
            col.center = Vector3.zero;
            col.size = new Vector3(1.3f, 1.9f, 1.3f);

            var ai = go.AddComponent<ArenaGuardAI>();
            ai.Configure(elite, hp);
        }

        private static void CreateHomesteadStation<T>(
            string stationName,
            Vector3 position,
            Vector3 euler,
            Mesh mesh,
            Material material,
            Vector3 colliderCenter,
            Vector3 colliderSize) where T : MonoBehaviour
        {
            var go = new GameObject(stationName);
            go.tag = "Interactable";
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(euler);

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            var col = go.AddComponent<BoxCollider>();
            col.center = colliderCenter;
            col.size = colliderSize;
            go.AddComponent<T>();
        }
    }
}

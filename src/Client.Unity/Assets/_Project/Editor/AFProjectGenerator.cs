using System;
using System.Collections.Generic;
using System.IO;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.Homestead;
using AF.Client.Network;
using AF.Client.UI;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace AF.Client.Editor
{
    public static class AFProjectGenerator
    {
        private const string RootAssets = "Assets/_Project";
        private const string MaterialsDir = RootAssets + "/Materials";
        private const string InputActionsDir = RootAssets + "/InputActions";
        private const string PrefabsDir = RootAssets + "/Prefabs";
        private const string ScenesDir = RootAssets + "/Scenes";

        private const string UrpRendererPath = MaterialsDir + "/AF_URP_Renderer.asset";
        private const string UrpAssetPath = MaterialsDir + "/AF_URP_Asset.asset";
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

            // 1. Create and assign URP pipeline BEFORE creating materials
            EnsureUrpPipeline();

            // 2. Create URP Lit materials (with Standard fallback)
            var matGroundGrass = CreateOrUpdateMaterial("Mat_GroundGrass", new Color(0.24f, 0.44f, 0.22f));
            var matGroundArena = CreateOrUpdateMaterial("Mat_GroundArena", new Color(0.22f, 0.20f, 0.25f));
            var matPlayer = CreateOrUpdateMaterial("Mat_Player", new Color(0.25f, 0.65f, 0.95f));
            var matBoss = CreateOrUpdateMaterial("Mat_Boss", new Color(0.55f, 0.18f, 0.65f));
            var matTelegraph = CreateOrUpdateMaterial("Mat_TelegraphRing", new Color(1.0f, 0.55f, 0.08f));
            var matLootBag = CreateOrUpdateMaterial("Mat_LootBag", new Color(0.95f, 0.78f, 0.18f));
            var matSoil = CreateOrUpdateMaterial("Mat_Soil", new Color(0.42f, 0.28f, 0.18f));
            var matCrop = CreateOrUpdateMaterial("Mat_Crop", new Color(0.25f, 0.80f, 0.30f));
            var matCooking = CreateOrUpdateMaterial("Mat_CookingStation", new Color(0.85f, 0.42f, 0.18f));
            var matWater = CreateOrUpdateMaterial("Mat_FishingWater", new Color(0.14f, 0.48f, 0.82f));
            var matOreIron = CreateOrUpdateMaterial("Mat_OreIron", new Color(0.55f, 0.58f, 0.62f));
            var matOreCoal = CreateOrUpdateMaterial("Mat_OreCoal", new Color(0.18f, 0.18f, 0.20f));
            var matOreMythril = CreateOrUpdateMaterial("Mat_OreMythril", new Color(0.25f, 0.88f, 0.92f));
            var matPortal = CreateOrUpdateMaterial("Mat_Portal", new Color(0.62f, 0.22f, 0.95f));
            var matTerminal = CreateOrUpdateMaterial("Mat_Terminal", new Color(0.16f, 0.78f, 0.68f));

            // 3. Generate InputActions
            var inputAsset = EnsureInputActionsAsset();

            // 4. Generate Networked Prefabs + NetworkPrefabsList
            var playerPrefab = CreatePlayerPrefab(matPlayer, inputAsset);
            var bossPrefab = CreateBossPrefab(matBoss, matTelegraph);
            var lootBagPrefab = CreateLootBagPrefab(matLootBag);
            var networkPrefabsList = EnsureNetworkPrefabsList(playerPrefab, bossPrefab, lootBagPrefab);

            // 5. Generate Scenes
            string homesteadScenePath = ScenesDir + "/" + AFSceneNames.HomesteadScene + ".unity";
            string bossArenaScenePath = ScenesDir + "/" + AFSceneNames.BossArenaScene + ".unity";

            BuildHomesteadScene(
                homesteadScenePath,
                playerPrefab,
                networkPrefabsList,
                matGroundGrass,
                matSoil,
                matCrop,
                matCooking,
                matWater,
                matPortal,
                matTerminal);

            BuildBossArenaScene(
                bossArenaScenePath,
                playerPrefab,
                bossPrefab,
                lootBagPrefab,
                networkPrefabsList,
                matGroundArena,
                matOreIron,
                matOreCoal,
                matOreMythril,
                matPortal);

            // 6. Update EditorBuildSettings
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

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            QualitySettings.renderPipeline = urpAsset;
            EditorUtility.SetDirty(rendererData);
            EditorUtility.SetDirty(urpAsset);
            AssetDatabase.SaveAssets();
        }

        private static Material CreateOrUpdateMaterial(string matName, Color color)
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

            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }
            mat.color = color;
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
                { ""name"": ""Interact"", ""type"": ""Button"", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0007"", ""expectedControlType"": ""Button"", ""processors"": """", ""interactions"": """", ""initialStateCheck"": false }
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
                { ""name"": """", ""id"": ""7c5178c6-1234-4a51-9b1c-8c1e9d1a0025"", ""path"": ""<Gamepad>/buttonNorth"", ""interactions"": """", ""processors"": """", ""groups"": """", ""action"": ""Interact"", ""isComposite"": false, ""isPartOfComposite"": false }
            ]
        }
    ],
    ""controlSchemes"": []
}";
            File.WriteAllText(fullPath, json.Replace("\r\n", "\n"));
            AssetDatabase.ImportAsset(InputActionsPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
        }

        private static GameObject CreatePlayerPrefab(Material matPlayer, InputActionAsset inputAsset)
        {
            string path = PrefabsDir + "/PlayerNetworkPrefab.prefab";
            var root = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            root.name = "PlayerNetworkPrefab";
            root.tag = "Player";
            root.GetComponent<Renderer>().sharedMaterial = matPlayer;
            UnityEngine.Object.DestroyImmediate(root.GetComponent<CapsuleCollider>());

            var visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visor.name = "FacingVisor";
            visor.transform.SetParent(root.transform, false);
            visor.transform.localPosition = new Vector3(0f, 0.35f, 0.4f);
            visor.transform.localScale = new Vector3(0.45f, 0.2f, 0.3f);
            UnityEngine.Object.DestroyImmediate(visor.GetComponent<Collider>());

            var cc = root.AddComponent<CharacterController>();
            cc.height = 2f;
            cc.radius = 0.5f;

            root.AddComponent<NetworkObject>();
            var combat = root.AddComponent<PlayerCombatController>();
            combat.SetInputActionAsset(inputAsset);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateBossPrefab(Material matBoss, Material matTelegraph)
        {
            string path = PrefabsDir + "/BossNetworkPrefab.prefab";
            var root = GameObject.CreatePrimitive(PrimitiveType.Cube);
            root.name = "BossNetworkPrefab";
            root.tag = "Boss";
            root.transform.localScale = new Vector3(2.2f, 2.4f, 2.2f);
            root.GetComponent<Renderer>().sharedMaterial = matBoss;

            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "TelegraphRing";
            ring.transform.SetParent(root.transform, false);
            ring.transform.localPosition = new Vector3(0f, -0.45f, 0f);
            ring.transform.localScale = new Vector3(3.8f, 0.04f, 3.8f);
            ring.GetComponent<Renderer>().sharedMaterial = matTelegraph;
            UnityEngine.Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.SetActive(false);

            root.AddComponent<NetworkObject>();
            root.AddComponent<BossTelegraphAI>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateLootBagPrefab(Material matLootBag)
        {
            string path = PrefabsDir + "/LootBagNetworkPrefab.prefab";
            var root = GameObject.CreatePrimitive(PrimitiveType.Cube);
            root.name = "LootBagNetworkPrefab";
            root.tag = "LootBag";
            root.transform.localScale = new Vector3(0.7f, 0.5f, 0.7f);
            root.GetComponent<Renderer>().sharedMaterial = matLootBag;
            var col = root.GetComponent<BoxCollider>();
            if (col != null) col.isTrigger = true;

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
            camObj.AddComponent<UniversalAdditionalCameraData>();
            camObj.AddComponent<TopDownCameraFollow>();
            camObj.transform.position = new Vector3(0f, 14f, -10f);
            camObj.transform.LookAt(Vector3.zero);

            // Light
            var lightObj = new GameObject("Directional Light");
            var light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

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

            // Backend UI & SignalR
            var uiObj = new GameObject("BackendTerminalSystem");
            uiObj.AddComponent<SignalRWebSocketClient>();
            uiObj.AddComponent<BackendTerminalUI>();
        }

        private static void BuildHomesteadScene(
            string scenePath,
            GameObject playerPrefab,
            NetworkPrefabsList prefabsList,
            Material matGround,
            Material matSoil,
            Material matCrop,
            Material matCooking,
            Material matWater,
            Material matPortal,
            Material matTerminal)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupCommonSceneObjects(playerPrefab, prefabsList, matGround, new Vector3(3f, 1f, 3f), out var coopManager);

            // 6 Farm Plots (2x3 grid)
            for (int i = 0; i < 6; i++)
            {
                int row = i / 3;
                int col = i % 3;
                var plot = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plot.name = $"FarmPlot_{i}";
                plot.tag = "Interactable";
                plot.transform.position = new Vector3(-4f + col * 2.4f, 0.1f, -2f + row * 2.4f);
                plot.transform.localScale = new Vector3(1.8f, 0.2f, 1.8f);
                plot.GetComponent<Renderer>().sharedMaterial = matSoil;

                var crop = GameObject.CreatePrimitive(PrimitiveType.Cube);
                crop.name = "CropVisual";
                crop.transform.SetParent(plot.transform, false);
                crop.transform.localPosition = new Vector3(0f, 1.5f, 0f);
                crop.transform.localScale = new Vector3(0.45f, 0.55f, 0.45f);
                crop.GetComponent<Renderer>().sharedMaterial = matCrop;
                UnityEngine.Object.DestroyImmediate(crop.GetComponent<Collider>());
                crop.SetActive(false);

                var comp = plot.AddComponent<HomesteadPlotInteractable>();
                comp.PlotIndex = i;
            }

            // Cooking Station
            var cook = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cook.name = "CookingStation";
            cook.tag = "Interactable";
            cook.transform.position = new Vector3(5.5f, 0.6f, -1f);
            cook.transform.localScale = new Vector3(1.5f, 0.6f, 1.5f);
            cook.GetComponent<Renderer>().sharedMaterial = matCooking;
            cook.AddComponent<CookingStationInteractable>();

            // Fishing Spot
            var fish = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fish.name = "FishingSpot";
            fish.tag = "Interactable";
            fish.transform.position = new Vector3(-8.5f, 0.05f, 2f);
            fish.transform.localScale = new Vector3(4.0f, 0.15f, 6.0f);
            fish.GetComponent<Renderer>().sharedMaterial = matWater;
            fish.AddComponent<FishingSpotInteractable>();

            // Physical Backend Terminal Kiosk (routes Interact to the single BackendTerminalUI)
            var kiosk = GameObject.CreatePrimitive(PrimitiveType.Cube);
            kiosk.name = "BackendTerminalKiosk";
            kiosk.tag = "Interactable";
            kiosk.transform.position = new Vector3(5.5f, 0.9f, -4.5f);
            kiosk.transform.localScale = new Vector3(1.2f, 1.8f, 1.2f);
            kiosk.GetComponent<Renderer>().sharedMaterial = matTerminal;
            kiosk.AddComponent<BackendTerminalKioskInteractable>();

            // Teleport Portal -> BossArenaScene
            var portal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            portal.name = "PortalToBossArena";
            portal.tag = "Interactable";
            portal.transform.position = new Vector3(0f, 1.2f, 7.5f);
            portal.transform.localScale = new Vector3(2.2f, 1.2f, 2.2f);
            portal.GetComponent<Renderer>().sharedMaterial = matPortal;
            var portalComp = portal.AddComponent<TeleportPortal>();
            portalComp.TargetSceneName = AFSceneNames.BossArenaScene;
            portalComp.ExtractTripLootOnUse = false;

            // Runtime offline solo avatar spawn point (avoid in-scene NetworkObject duplicate player on StartHost)
            var spawnPos = new Vector3(0f, 1.0f, -5.5f);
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
            Material matGround,
            Material matOreIron,
            Material matOreCoal,
            Material matOreMythril,
            Material matPortal)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupCommonSceneObjects(playerPrefab, prefabsList, matGround, new Vector3(4f, 1f, 4f), out var coopManager);

            // Softcore Survival System
            var survivalObj = new GameObject("SoftcoreSurvivalSystem");
            var survival = survivalObj.AddComponent<SoftcoreSurvivalSystem>();
            var so = new SerializedObject(survival);
            so.FindProperty("lootBagPrefab").objectReferenceValue = lootBagPrefab;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Boss Instance
            var boss = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab);
            boss.name = "ArenaSentinelBoss";
            boss.transform.position = new Vector3(0f, 1.2f, 6.5f);

            // Mining Ore Nodes
            CreateMiningNode("MiningNode_Iron", new Vector3(-9f, 0.7f, 2f), "ore_iron", matOreIron);
            CreateMiningNode("MiningNode_Coal", new Vector3(9f, 0.7f, 2f), "ore_coal", matOreCoal);
            CreateMiningNode("MiningNode_Mythril", new Vector3(9f, 0.7f, 9f), "ore_mythril", matOreMythril);

            // Return Portal -> HomesteadScene (Extracts TripLoot!)
            var returnPortal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            returnPortal.name = "ReturnPortalToHomestead";
            returnPortal.tag = "Interactable";
            returnPortal.transform.position = new Vector3(0f, 1.2f, -12f);
            returnPortal.transform.localScale = new Vector3(2.2f, 1.2f, 2.2f);
            returnPortal.GetComponent<Renderer>().sharedMaterial = matPortal;
            var portalComp = returnPortal.AddComponent<TeleportPortal>();
            portalComp.TargetSceneName = AFSceneNames.HomesteadScene;
            portalComp.ExtractTripLootOnUse = true;

            // Runtime offline solo avatar spawn point (avoid in-scene NetworkObject duplicate player on StartHost)
            var spawnPos = new Vector3(0f, 1.0f, -8.5f);
            var spawnPoint = new GameObject("PlayerSpawnPoint");
            spawnPoint.transform.position = spawnPos;
            coopManager.ConfigureSoloSpawn(playerPrefab, spawnPos);
            EditorUtility.SetDirty(coopManager);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void CreateMiningNode(string nodeName, Vector3 position, string oreItemId, Material mat)
        {
            var node = GameObject.CreatePrimitive(PrimitiveType.Cube);
            node.name = nodeName;
            node.tag = "Interactable";
            node.transform.position = position;
            node.transform.localScale = new Vector3(1.4f, 1.4f, 1.4f);
            node.GetComponent<Renderer>().sharedMaterial = mat;
            var comp = node.AddComponent<MiningNodeInteractable>();
            comp.OreItemId = oreItemId;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using AF.Client.Homestead;
using UnityEditor;
using UnityEngine;

namespace AF.Client.Editor
{
    public static class AFHomesteadModelRegistryBuilder
    {
        private const string RegistryAssetPath = "Assets/_Project/Resources/AFHomesteadModelRegistry.asset";
        private const string ReadmePath = AFAssetPaths.EnvironmentRoot + "/README_ENVIRONMENT_SLOTS.md";

        private static readonly (string slotKey, string subFolder)[] SlotDefinitions =
        {
            // Structures & World Stations (06_Environment/Structures)
            ("BedCottage", "Structures"),
            ("Forge", "Structures"),
            ("CookingStation", "Structures"),
            ("AlchemyCauldron", "Structures"),
            ("Chest", "Structures"),
            ("ShippingBin", "Structures"),
            ("FarmShopStand", "Structures"),
            ("OrderBoard", "Structures"),
            ("TerminalBoard", "Structures"),
            ("PortalArch", "Structures"),
            ("Lantern", "Structures"),
            ("Fence", "Structures"),
            ("Sprinkler", "Structures"),
            ("StonePath", "Structures"),
            ("FlowerBed", "Structures"),
            ("GardenArch", "Structures"),
            ("Fountain", "Structures"),
            ("GloryMonument", "Structures"),
            ("FarmPlot", "Structures"),
            ("FishingPier", "Structures"),
            ("AquariumBasin", "Structures"),
            // Nature (06_Environment/Nature)
            ("PineTree", "Nature"),
            ("RockBoulders", "Nature"),
            // Crops (06_Environment/Crops)
            ("Crop_Sprout", "Crops"),
            ("Crop_Growing", "Crops"),
            ("Crop_Ready", "Crops"),
            ("Crop_Strawberry", "Crops"),
            ("Crop_Carrot", "Crops"),
            ("Crop_Pumpkin", "Crops"),
            ("Crop_Sunflower", "Crops"),
            ("Crop_Blueberry", "Crops"),
            ("Crop_JadeGrape", "Crops"),
            ("Crop_CrystalLotus", "Crops"),
            ("Crop_MoonOrb", "Crops"),
            ("Crop_PhoenixBlossom", "Crops"),
            ("Crop_CrystalFruit", "Crops")
        };

        public static AFHomesteadModelRegistry BuildOrUpdateRegistry(Material cozyVertexPropMaterial)
        {
            EnsureEnvironmentFolders();

            AFHomesteadModelRegistry registry = AssetDatabase.LoadAssetAtPath<AFHomesteadModelRegistry>(RegistryAssetPath);
            if (registry == null)
            {
                registry = ScriptableObject.CreateInstance<AFHomesteadModelRegistry>();
                AssetDatabase.CreateAsset(registry, RegistryAssetPath);
            }

            registry.cozyVertexPropMaterial = cozyVertexPropMaterial;
            if (registry.entries == null)
            {
                registry.entries = new List<HomesteadModelOverrideEntry>();
            }
            else
            {
                registry.entries.Clear();
            }

            for (int i = 0; i < SlotDefinitions.Length; i++)
            {
                string slotKey = SlotDefinitions[i].slotKey;
                string folder = $"{AFAssetPaths.EnvironmentRoot}/{SlotDefinitions[i].subFolder}";

                GameObject prefab = LoadModelAsset(folder, slotKey);
                if (prefab == null) continue;

                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/Tex_{slotKey}.png")
                    ?? AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{slotKey}.png");

                registry.entries.Add(new HomesteadModelOverrideEntry
                {
                    slotKey = slotKey,
                    prefab = prefab,
                    fallbackTexture = tex,
                    targetScale = 1f
                });
            }

            EditorUtility.SetDirty(registry);
            AFHomesteadModelRegistry.ResetCacheForEditor();
            AssetDatabase.SaveAssets();
            return registry;
        }

        public static bool TryApplySceneOverride(GameObject targetRoot, string slotKey, AFHomesteadModelRegistry registry)
        {
            if (targetRoot == null || registry == null || !registry.TryGetOverride(slotKey, out _))
            {
                return false;
            }

            Transform existing = targetRoot.transform.Find("CustomModelOverride");
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }

            GameObject spawned = registry.InstantiateOverride(slotKey, targetRoot.transform);
            if (spawned == null) return false;

            if (targetRoot.TryGetComponent<MeshRenderer>(out var fallbackMr))
            {
                fallbackMr.enabled = false;
            }
            return true;
        }

        private static GameObject LoadModelAsset(string folder, string slotKey)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{slotKey}.prefab")
                ?? AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{slotKey}.fbx")
                ?? AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{slotKey}.glb");
        }

        private static void EnsureEnvironmentFolders()
        {
            if (!AssetDatabase.IsValidFolder(AFAssetPaths.EnvironmentRoot))
            {
                AssetDatabase.CreateFolder(AFAssetPaths.ArtRoot, "06_Environment");
            }
            string[] subFolders = { "Structures", "Nature", "Crops" };
            for (int i = 0; i < subFolders.Length; i++)
            {
                string full = $"{AFAssetPaths.EnvironmentRoot}/{subFolders[i]}";
                if (!AssetDatabase.IsValidFolder(full))
                {
                    AssetDatabase.CreateFolder(AFAssetPaths.EnvironmentRoot, subFolders[i]);
                }
            }

            string diskReadme = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ReadmePath));
            if (!File.Exists(diskReadme))
            {
                File.WriteAllText(diskReadme,
@"# Homestead 3D Override Slots (Blender Drop-In)

Drop any `.fbx` / `.prefab` (plus optional `Tex_<SlotKey>.png`) into the matching subfolder and run `AF/Generate Project` (`AFProjectGenerator.GenerateAllFromCli`) to replace the procedural mesh automatically:

## `Structures/`
- `BedCottage.fbx`, `Forge.fbx`, `CookingStation.fbx`, `AlchemyCauldron.fbx`
- `Chest.fbx`, `ShippingBin.fbx`, `FarmShopStand.fbx`, `OrderBoard.fbx`, `TerminalBoard.fbx`
- `PortalArch.fbx`, `Lantern.fbx`, `Fence.fbx`, `Sprinkler.fbx`, `StonePath.fbx`
- `FlowerBed.fbx`, `GardenArch.fbx`, `Fountain.fbx`, `GloryMonument.fbx`, `FarmPlot.fbx`
- `FishingPier.fbx`, `AquariumBasin.fbx`

## `Nature/`
- `PineTree.fbx`, `RockBoulders.fbx`

## `Crops/`
- `Crop_Sprout.fbx`, `Crop_Growing.fbx`, `Crop_Ready.fbx`, `Crop_Strawberry.fbx`, `Crop_Carrot.fbx`, `Crop_Pumpkin.fbx`, `Crop_Sunflower.fbx`, `Crop_Blueberry.fbx`, `Crop_JadeGrape.fbx`, `Crop_CrystalLotus.fbx`, `Crop_MoonOrb.fbx`, `Crop_PhoenixBlossom.fbx`, `Crop_CrystalFruit.fbx`

## `../03_Weapons_Tools/LifeTools/`
- `Hoe.fbx`, `WateringCan.fbx`, `Axe.fbx`, `Pickaxe.fbx`, `FishingRod.fbx` (optional `Tex_<Name>.png`)
");
            }
        }
    }
}

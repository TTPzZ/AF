using System;
using System.Collections.Generic;
using UnityEngine;

namespace AF.Client.Visuals
{
    public static class LowPolyMeshFactory
    {
        public static Dictionary<string, Mesh> BuildAllMeshes()
        {
            var dict = new Dictionary<string, Mesh>(StringComparer.Ordinal)
            {
                ["Mesh_Hero_Torso"] = CreateHeroTorso(),
                ["Mesh_Hero_Head"] = CreateHeroHead(),
                ["Mesh_Hero_Limb"] = CreateHeroLimb(),
                ["Mesh_Hero_Shield"] = CreateHeroShield(),
                ["Mesh_Hero_Sword"] = CreateHeroSword(),
                ["Mesh_Greatsword"] = CreateGreatsword(),
                ["Mesh_Crop_Sprout"] = CreateCropSprout(),
                ["Mesh_Crop_Growing"] = CreateCropGrowing(),
                ["Mesh_Crop_Ready"] = CreateCropReady(),
                ["Mesh_FarmPlot"] = CreateFarmPlot(),
                ["Mesh_CookingStation"] = CreateCookingStation(),
                ["Mesh_Forge"] = CreateForge(),
                ["Mesh_Chest"] = CreateChest(),
                ["Mesh_Lantern"] = CreateLantern(),
                ["Mesh_Fence"] = CreateFence(),
                ["Mesh_FishingPier"] = CreateFishingPier(),
                ["Mesh_OreNode"] = CreateOreNode(),
                ["Mesh_PortalArch"] = CreatePortalArch(),
                ["Mesh_TerminalBoard"] = CreateTerminalBoard(),
                ["Mesh_LootBag"] = CreateLootBag(),
                ["Mesh_PineTree"] = CreatePineTree(),
                ["Mesh_RockBoulders"] = CreateRockBoulders(),
                ["Mesh_Boss_SentinelBody"] = CreateBossSentinelBody(),
                ["Mesh_Boss_SentinelWeapon"] = CreateBossSentinelWeapon(),
                // Milestone 6: Structures, Stations, Crops & Hats
                ["Mesh_Sprinkler"] = CreateSprinkler(),
                ["Mesh_StonePath"] = CreateStonePath(),
                ["Mesh_FlowerBed"] = CreateFlowerBed(),
                ["Mesh_GardenArch"] = CreateGardenArch(),
                ["Mesh_Fountain"] = CreateFountain(),
                ["Mesh_BedCottage"] = CreateBedCottage(),
                ["Mesh_GloryMonument"] = CreateGloryMonument(),
                ["Mesh_ShippingBin"] = CreateShippingBin(),
                ["Mesh_FarmShopStand"] = CreateFarmShopStand(),
                ["Mesh_OrderBoard"] = CreateOrderBoard(),
                ["Mesh_Crop_Strawberry"] = CreateCropStrawberry(),
                ["Mesh_Crop_Carrot"] = CreateCropCarrot(),
                ["Mesh_Crop_Pumpkin"] = CreateCropPumpkin(),
                ["Mesh_Crop_Sunflower"] = CreateCropSunflower(),
                ["Mesh_Crop_Blueberry"] = CreateCropBlueberry(),
                ["Mesh_Crop_JadeGrape"] = CreateCropJadeGrape(),
                ["Mesh_Crop_CrystalLotus"] = CreateCropCrystalLotus(),
                ["Mesh_Crop_MoonOrb"] = CreateCropMoonOrb(),
                ["Mesh_Crop_PhoenixBlossom"] = CreateCropPhoenixBlossom(),
                ["Mesh_Crop_CrystalFruit"] = CreateCropCrystalFruit(),
                ["Mesh_Hat_Straw"] = CreateHatStraw(),
                ["Mesh_Hat_Leafy"] = CreateHatLeafy(),
                ["Mesh_Hat_Chef"] = CreateHatChef(),
                ["Mesh_Hat_CrownHelm"] = CreateHatCrownHelm(),
                ["Mesh_Hat_MasterCrown"] = CreateHatMasterCrown(),
                // Milestone 7: Fishing 2.0 Meshes
                ["Mesh_Fish_Common"] = CreateFishCommon(),
                ["Mesh_Fish_Rare"] = CreateFishRare(),
                ["Mesh_Fish_Legendary"] = CreateFishLegendary(),
                ["Mesh_FishingRod"] = CreateFishingRod(),
                ["Mesh_FishingBobber"] = CreateFishingBobber(),
                ["Mesh_AquariumBasin"] = CreateAquariumBasin(),
                // Milestone 8: Mining & Arena Guard Meshes
                ["Mesh_GeodeNode"] = CreateGeodeNode(),
                ["Mesh_AncientCrystalNode"] = CreateAncientCrystalNode(),
                ["Mesh_ArenaGuardBody"] = CreateArenaGuardBody(),
                ["Mesh_AlchemyCauldron"] = CreateAlchemyCauldron()
            };
            return dict;
        }

        public static Mesh CreateMeshByName(string meshName)
        {
            switch (meshName)
            {
                case "Mesh_Hero_Torso": return CreateHeroTorso();
                case "Mesh_Hero_Head": return CreateHeroHead();
                case "Mesh_Hero_Limb": return CreateHeroLimb();
                case "Mesh_Hero_Shield": return CreateHeroShield();
                case "Mesh_Hero_Sword": return CreateHeroSword();
                case "Mesh_Greatsword": return CreateGreatsword();
                case "Mesh_Crop_Sprout": return CreateCropSprout();
                case "Mesh_Crop_Growing": return CreateCropGrowing();
                case "Mesh_Crop_Ready": return CreateCropReady();
                case "Mesh_FarmPlot": return CreateFarmPlot();
                case "Mesh_CookingStation": return CreateCookingStation();
                case "Mesh_Forge": return CreateForge();
                case "Mesh_Chest": return CreateChest();
                case "Mesh_Lantern": return CreateLantern();
                case "Mesh_Fence": return CreateFence();
                case "Mesh_FishingPier": return CreateFishingPier();
                case "Mesh_OreNode": return CreateOreNode();
                case "Mesh_PortalArch": return CreatePortalArch();
                case "Mesh_TerminalBoard": return CreateTerminalBoard();
                case "Mesh_LootBag": return CreateLootBag();
                case "Mesh_PineTree": return CreatePineTree();
                case "Mesh_RockBoulders": return CreateRockBoulders();
                case "Mesh_Boss_SentinelBody": return CreateBossSentinelBody();
                case "Mesh_Boss_SentinelWeapon": return CreateBossSentinelWeapon();
                case "Mesh_Sprinkler": return CreateSprinkler();
                case "Mesh_StonePath": return CreateStonePath();
                case "Mesh_FlowerBed": return CreateFlowerBed();
                case "Mesh_GardenArch": return CreateGardenArch();
                case "Mesh_Fountain": return CreateFountain();
                case "Mesh_BedCottage": return CreateBedCottage();
                case "Mesh_GloryMonument": return CreateGloryMonument();
                case "Mesh_ShippingBin": return CreateShippingBin();
                case "Mesh_FarmShopStand": return CreateFarmShopStand();
                case "Mesh_OrderBoard": return CreateOrderBoard();
                case "Mesh_Crop_Strawberry": return CreateCropStrawberry();
                case "Mesh_Crop_Carrot": return CreateCropCarrot();
                case "Mesh_Crop_Pumpkin": return CreateCropPumpkin();
                case "Mesh_Crop_Sunflower": return CreateCropSunflower();
                case "Mesh_Crop_Blueberry": return CreateCropBlueberry();
                case "Mesh_Crop_JadeGrape": return CreateCropJadeGrape();
                case "Mesh_Crop_CrystalLotus": return CreateCropCrystalLotus();
                case "Mesh_Crop_MoonOrb": return CreateCropMoonOrb();
                case "Mesh_Crop_PhoenixBlossom": return CreateCropPhoenixBlossom();
                case "Mesh_Crop_CrystalFruit": return CreateCropCrystalFruit();
                case "Mesh_Hat_Straw": return CreateHatStraw();
                case "Mesh_Hat_Leafy": return CreateHatLeafy();
                case "Mesh_Hat_Chef": return CreateHatChef();
                case "Mesh_Hat_CrownHelm": return CreateHatCrownHelm();
                case "Mesh_Hat_MasterCrown": return CreateHatMasterCrown();
                case "Mesh_Fish_Common": return CreateFishCommon();
                case "Mesh_Fish_Rare": return CreateFishRare();
                case "Mesh_Fish_Legendary": return CreateFishLegendary();
                case "Mesh_FishingRod": return CreateFishingRod();
                case "Mesh_FishingBobber": return CreateFishingBobber();
                case "Mesh_AquariumBasin": return CreateAquariumBasin();
                case "Mesh_GeodeNode": return CreateGeodeNode();
                case "Mesh_AncientCrystalNode": return CreateAncientCrystalNode();
                case "Mesh_ArenaGuardBody": return CreateArenaGuardBody();
                case "Mesh_AlchemyCauldron": return CreateAlchemyCauldron();
                default: return CreateRockChipMesh();
            }
        }

        public static Mesh CreateRockChipMesh()
        {
            var builder = new MeshBuilder();
            builder.AddOctahedron(Vector3.zero, new Vector3(0.14f, 0.11f, 0.12f), new Vector3(22f, 35f, 15f));
            return builder.ToFlatShadedMesh("Mesh_RockChip");
        }

        private static Mesh CreateHeroTorso()
        {
            var b = new MeshBuilder();
            // Tapered tunic torso (wider at chest/shoulders)
            b.AddTaperedBox(new Vector3(0f, 0.22f, 0f), new Vector3(0.46f, 0.56f, 0.28f), 1.24f, 1.15f);
            // Waist belt ridge
            b.AddBox(new Vector3(0f, -0.02f, 0f), new Vector3(0.50f, 0.10f, 0.32f), Vector3.zero);
            // Shoulder pauldrons
            b.AddTaperedBox(new Vector3(-0.30f, 0.42f, 0f), new Vector3(0.18f, 0.14f, 0.28f), 0.78f, 0.85f);
            b.AddTaperedBox(new Vector3(0.30f, 0.42f, 0f), new Vector3(0.18f, 0.14f, 0.28f), 0.78f, 0.85f);
            // Tunic hem
            b.AddTaperedBox(new Vector3(0f, -0.14f, 0f), new Vector3(0.54f, 0.16f, 0.34f), 0.88f, 0.90f);
            return b.ToFlatShadedMesh("Mesh_Hero_Torso");
        }

        private static Mesh CreateHeroHead()
        {
            var b = new MeshBuilder();
            // Stylized faceted head
            b.AddTaperedBox(new Vector3(0f, 0.16f, 0f), new Vector3(0.30f, 0.32f, 0.30f), 0.95f, 0.95f);
            // Helmet cap & brow ridge
            b.AddTaperedBox(new Vector3(0f, 0.30f, 0f), new Vector3(0.34f, 0.14f, 0.34f), 0.72f, 0.75f);
            b.AddBox(new Vector3(0f, 0.22f, 0.15f), new Vector3(0.28f, 0.06f, 0.08f), new Vector3(12f, 0f, 0f));
            // Crest plume
            b.AddTaperedBox(new Vector3(0f, 0.40f, -0.04f), new Vector3(0.08f, 0.12f, 0.26f), 0.6f, 0.8f);
            return b.ToFlatShadedMesh("Mesh_Hero_Head");
        }

        private static Mesh CreateHeroLimb()
        {
            var b = new MeshBuilder();
            // Limb pivoted near top (0, 0, 0) extending downward to -0.62
            b.AddTaperedBox(new Vector3(0f, -0.28f, 0f), new Vector3(0.16f, 0.56f, 0.16f), 1.15f, 1.15f);
            // Cuff / boot accent
            b.AddBox(new Vector3(0f, -0.52f, 0.02f), new Vector3(0.18f, 0.12f, 0.20f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Hero_Limb");
        }

        private static Mesh CreateHeroShield()
        {
            var b = new MeshBuilder();
            // Kite/heater shield plate
            b.AddTaperedBox(new Vector3(0f, 0f, 0f), new Vector3(0.40f, 0.52f, 0.06f), 1.15f, 1.0f);
            // Lower shield point
            b.AddTaperedBox(new Vector3(0f, -0.34f, 0f), new Vector3(0.24f, 0.18f, 0.055f), 1.65f, 1.0f);
            // Center boss
            b.AddOctahedron(new Vector3(0f, 0.04f, -0.05f), new Vector3(0.10f, 0.10f, 0.06f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Hero_Shield");
        }

        private static Mesh CreateHeroSword()
        {
            var b = new MeshBuilder();
            // Grip
            b.AddCylinder(new Vector3(0f, 0.06f, 0f), 0.03f, 0.03f, 0.22f, 6, Vector3.zero);
            // Pommel
            b.AddOctahedron(new Vector3(0f, -0.06f, 0f), new Vector3(0.05f, 0.05f, 0.05f), Vector3.zero);
            // Crossguard
            b.AddBox(new Vector3(0f, 0.18f, 0f), new Vector3(0.26f, 0.05f, 0.07f), Vector3.zero);
            // Blade
            b.AddTaperedBox(new Vector3(0f, 0.54f, 0f), new Vector3(0.08f, 0.68f, 0.035f), 0.65f, 0.65f);
            // Tip
            b.AddCylinder(new Vector3(0f, 0.96f, 0f), 0.042f, 0.002f, 0.18f, 4, new Vector3(0f, 45f, 0f));
            return b.ToFlatShadedMesh("Mesh_Hero_Sword");
        }

        private static Mesh CreateGreatsword()
        {
            var b = new MeshBuilder();
            b.AddCylinder(new Vector3(0f, 0.10f, 0f), 0.038f, 0.038f, 0.34f, 6, Vector3.zero);
            b.AddOctahedron(new Vector3(0f, -0.08f, 0f), new Vector3(0.07f, 0.07f, 0.07f), Vector3.zero);
            b.AddBox(new Vector3(0f, 0.28f, 0f), new Vector3(0.42f, 0.07f, 0.09f), Vector3.zero);
            b.AddTaperedBox(new Vector3(0f, 0.86f, 0f), new Vector3(0.14f, 1.12f, 0.045f), 0.72f, 0.65f);
            b.AddCylinder(new Vector3(0f, 1.54f, 0f), 0.07f, 0.002f, 0.26f, 4, new Vector3(0f, 45f, 0f));
            return b.ToFlatShadedMesh("Mesh_Greatsword");
        }

        private static Mesh CreateCropSprout()
        {
            var b = new MeshBuilder();
            b.AddCylinder(new Vector3(0f, 0.12f, 0f), 0.04f, 0.025f, 0.24f, 5, Vector3.zero);
            b.AddBox(new Vector3(-0.08f, 0.22f, 0f), new Vector3(0.16f, 0.04f, 0.09f), new Vector3(0f, 0f, 28f));
            b.AddBox(new Vector3(0.08f, 0.24f, 0f), new Vector3(0.16f, 0.04f, 0.09f), new Vector3(0f, 0f, -25f));
            return b.ToFlatShadedMesh("Mesh_Crop_Sprout");
        }

        private static Mesh CreateCropGrowing()
        {
            var b = new MeshBuilder();
            Vector3[] offsets =
            {
                new Vector3(-0.18f, 0f, -0.14f),
                new Vector3(0.18f, 0f, -0.14f),
                new Vector3(-0.14f, 0f, 0.18f),
                new Vector3(0.16f, 0f, 0.16f),
                new Vector3(0f, 0f, 0f)
            };
            for (int i = 0; i < offsets.Length; i++)
            {
                float h = 0.42f + (i % 2) * 0.12f;
                b.AddCylinder(offsets[i] + new Vector3(0f, h * 0.5f, 0f), 0.045f, 0.02f, h, 5, new Vector3((i - 2) * 4f, i * 45f, (i % 2 == 0 ? 5f : -5f)));
                b.AddBox(offsets[i] + new Vector3(0.08f, h * 0.72f, 0f), new Vector3(0.18f, 0.05f, 0.10f), new Vector3(0f, i * 65f, -30f));
            }
            return b.ToFlatShadedMesh("Mesh_Crop_Growing");
        }

        private static Mesh CreateCropReady()
        {
            var b = new MeshBuilder();
            for (int x = -1; x <= 1; x++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    if (x == 0 && z == 0) continue;
                    Vector3 pos = new Vector3(x * 0.24f, 0f, z * 0.24f);
                    float h = 0.72f + ((x + z) & 1) * 0.10f;
                    b.AddCylinder(pos + new Vector3(0f, h * 0.5f, 0f), 0.04f, 0.02f, h, 5, new Vector3(z * 6f, 0f, -x * 6f));
                    b.AddTaperedBox(pos + new Vector3(0f, h + 0.08f, 0f), new Vector3(0.10f, 0.22f, 0.10f), 0.55f, 0.55f);
                }
            }
            // Center tall cluster
            b.AddCylinder(new Vector3(0f, 0.46f, 0f), 0.055f, 0.03f, 0.92f, 6, Vector3.zero);
            b.AddTaperedBox(new Vector3(0f, 0.98f, 0f), new Vector3(0.14f, 0.26f, 0.14f), 0.55f, 0.55f);
            return b.ToFlatShadedMesh("Mesh_Crop_Ready");
        }

        private static Mesh CreateFarmPlot()
        {
            var b = new MeshBuilder();
            // Raised soil bed
            b.AddTaperedBox(new Vector3(0f, 0.09f, 0f), new Vector3(1.66f, 0.18f, 1.66f), 0.94f, 0.94f);
            // Furrow ridges
            b.AddBox(new Vector3(0f, 0.18f, -0.42f), new Vector3(1.38f, 0.05f, 0.18f), Vector3.zero);
            b.AddBox(new Vector3(0f, 0.18f, 0.00f), new Vector3(1.38f, 0.05f, 0.18f), Vector3.zero);
            b.AddBox(new Vector3(0f, 0.18f, 0.42f), new Vector3(1.38f, 0.05f, 0.18f), Vector3.zero);
            // 4 wooden timber border rails
            b.AddBox(new Vector3(0f, 0.12f, -0.84f), new Vector3(1.82f, 0.22f, 0.14f), Vector3.zero);
            b.AddBox(new Vector3(0f, 0.12f, 0.84f), new Vector3(1.82f, 0.22f, 0.14f), Vector3.zero);
            b.AddBox(new Vector3(-0.84f, 0.12f, 0f), new Vector3(0.14f, 0.22f, 1.56f), Vector3.zero);
            b.AddBox(new Vector3(0.84f, 0.12f, 0f), new Vector3(0.14f, 0.22f, 1.56f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_FarmPlot");
        }

        private static Mesh CreateCookingStation()
        {
            var b = new MeshBuilder();
            // Stone hearth base
            b.AddTaperedBox(new Vector3(0f, 0.38f, 0f), new Vector3(1.45f, 0.76f, 1.15f), 0.92f, 0.92f);
            // Top stone slab
            b.AddBox(new Vector3(0f, 0.80f, 0f), new Vector3(1.56f, 0.10f, 1.24f), Vector3.zero);
            // Iron cauldron
            b.AddCylinder(new Vector3(-0.22f, 1.05f, 0.06f), 0.26f, 0.34f, 0.42f, 8, Vector3.zero);
            b.AddCylinder(new Vector3(-0.22f, 1.28f, 0.06f), 0.36f, 0.32f, 0.08f, 8, Vector3.zero);
            // Chimney stack
            b.AddTaperedBox(new Vector3(0.45f, 1.35f, -0.25f), new Vector3(0.36f, 1.10f, 0.36f), 0.75f, 0.75f);
            return b.ToFlatShadedMesh("Mesh_CookingStation");
        }

        private static Mesh CreateForge()
        {
            var b = new MeshBuilder();
            // Stone furnace base
            b.AddTaperedBox(new Vector3(-0.28f, 0.55f, -0.15f), new Vector3(1.00f, 1.10f, 0.95f), 0.86f, 0.86f);
            // Chimney
            b.AddTaperedBox(new Vector3(-0.28f, 1.48f, -0.22f), new Vector3(0.48f, 0.92f, 0.48f), 0.72f, 0.72f);
            // Anvil stump
            b.AddCylinder(new Vector3(0.50f, 0.30f, 0.25f), 0.24f, 0.20f, 0.60f, 7, Vector3.zero);
            // Anvil body & horn
            b.AddBox(new Vector3(0.50f, 0.68f, 0.25f), new Vector3(0.46f, 0.18f, 0.24f), Vector3.zero);
            b.AddTaperedBox(new Vector3(0.80f, 0.70f, 0.25f), new Vector3(0.24f, 0.12f, 0.16f), 0.45f, 0.45f, new Vector3(0f, 0f, -90f));
            return b.ToFlatShadedMesh("Mesh_Forge");
        }

        private static Mesh CreateChest()
        {
            var b = new MeshBuilder();
            // Lower wooden body
            b.AddTaperedBox(new Vector3(0f, 0.28f, 0f), new Vector3(1.16f, 0.56f, 0.76f), 1.06f, 1.04f);
            // Beveled lid
            b.AddTaperedBox(new Vector3(0f, 0.68f, 0f), new Vector3(1.22f, 0.26f, 0.80f), 0.84f, 0.75f);
            // Iron bands & front clasp
            b.AddBox(new Vector3(-0.38f, 0.48f, 0f), new Vector3(0.10f, 0.68f, 0.82f), Vector3.zero);
            b.AddBox(new Vector3(0.38f, 0.48f, 0f), new Vector3(0.10f, 0.68f, 0.82f), Vector3.zero);
            b.AddBox(new Vector3(0f, 0.56f, 0.41f), new Vector3(0.16f, 0.20f, 0.06f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Chest");
        }

        private static Mesh CreateLantern()
        {
            var b = new MeshBuilder();
            // Stone base
            b.AddCylinder(new Vector3(0f, 0.12f, 0f), 0.26f, 0.20f, 0.24f, 6, Vector3.zero);
            // Timber post
            b.AddBox(new Vector3(0f, 1.15f, 0f), new Vector3(0.16f, 1.95f, 0.16f), Vector3.zero);
            // Top arm
            b.AddBox(new Vector3(0.24f, 2.02f, 0f), new Vector3(0.54f, 0.12f, 0.14f), Vector3.zero);
            // Lantern cap + cage
            b.AddCylinder(new Vector3(0.46f, 1.72f, 0f), 0.18f, 0.14f, 0.34f, 6, Vector3.zero);
            b.AddCylinder(new Vector3(0.46f, 1.93f, 0f), 0.22f, 0.04f, 0.12f, 6, Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Lantern");
        }

        private static Mesh CreateFence()
        {
            var b = new MeshBuilder();
            // Left & right posts
            b.AddTaperedBox(new Vector3(-0.72f, 0.56f, 0f), new Vector3(0.18f, 1.12f, 0.18f), 0.85f, 0.85f);
            b.AddTaperedBox(new Vector3(0.72f, 0.56f, 0f), new Vector3(0.18f, 1.12f, 0.18f), 0.85f, 0.85f);
            // Two horizontal rails
            b.AddBox(new Vector3(0f, 0.82f, 0f), new Vector3(1.88f, 0.13f, 0.10f), Vector3.zero);
            b.AddBox(new Vector3(0f, 0.42f, 0f), new Vector3(1.88f, 0.13f, 0.10f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Fence");
        }

        private static Mesh CreateFishingPier()
        {
            var b = new MeshBuilder();
            // 4 wooden pilings
            b.AddCylinder(new Vector3(-0.95f, 0.25f, -0.75f), 0.12f, 0.10f, 0.80f, 6, Vector3.zero);
            b.AddCylinder(new Vector3(0.95f, 0.25f, -0.75f), 0.12f, 0.10f, 0.80f, 6, Vector3.zero);
            b.AddCylinder(new Vector3(-0.95f, 0.25f, 0.75f), 0.12f, 0.10f, 0.80f, 6, Vector3.zero);
            b.AddCylinder(new Vector3(0.95f, 0.25f, 0.75f), 0.12f, 0.10f, 0.80f, 6, Vector3.zero);
            // Planks
            for (int i = -2; i <= 2; i++)
            {
                b.AddBox(new Vector3(i * 0.42f, 0.48f, 0f), new Vector3(0.36f, 0.08f, 1.75f), Vector3.zero);
            }
            // Mooring post
            b.AddCylinder(new Vector3(0.95f, 0.78f, 0.75f), 0.11f, 0.09f, 0.52f, 6, Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_FishingPier");
        }

        private static Mesh CreateOreNode()
        {
            var b = new MeshBuilder();
            // Jagged rock mound
            b.AddOctahedron(new Vector3(0f, 0.35f, 0f), new Vector3(0.75f, 0.55f, 0.68f), new Vector3(8f, 15f, -5f));
            b.AddOctahedron(new Vector3(-0.36f, 0.25f, 0.24f), new Vector3(0.45f, 0.35f, 0.42f), new Vector3(-12f, 40f, 10f));
            b.AddOctahedron(new Vector3(0.38f, 0.24f, -0.18f), new Vector3(0.44f, 0.32f, 0.40f), new Vector3(14f, -20f, -15f));
            // Protruding ore crystal spikes
            b.AddCylinder(new Vector3(0.05f, 0.78f, 0.04f), 0.18f, 0.02f, 0.68f, 5, new Vector3(12f, 10f, -14f));
            b.AddCylinder(new Vector3(-0.24f, 0.66f, -0.14f), 0.14f, 0.02f, 0.52f, 5, new Vector3(-18f, 35f, 22f));
            b.AddCylinder(new Vector3(0.28f, 0.62f, 0.18f), 0.13f, 0.02f, 0.48f, 5, new Vector3(20f, -25f, -18f));
            return b.ToFlatShadedMesh("Mesh_OreNode");
        }

        private static Mesh CreatePortalArch()
        {
            var b = new MeshBuilder();
            // Stepped plinth
            b.AddTaperedBox(new Vector3(0f, 0.15f, 0f), new Vector3(2.8f, 0.30f, 1.1f), 0.92f, 0.92f);
            // Left & right carved pillars
            b.AddTaperedBox(new Vector3(-1.05f, 1.45f, 0f), new Vector3(0.48f, 2.35f, 0.55f), 0.85f, 0.85f);
            b.AddTaperedBox(new Vector3(1.05f, 1.45f, 0f), new Vector3(0.48f, 2.35f, 0.55f), 0.85f, 0.85f);
            // Arch lintel & keystone
            b.AddTaperedBox(new Vector3(0f, 2.75f, 0f), new Vector3(2.65f, 0.42f, 0.60f), 0.82f, 0.90f);
            b.AddOctahedron(new Vector3(0f, 3.06f, 0f), new Vector3(0.28f, 0.30f, 0.28f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_PortalArch");
        }

        private static Mesh CreateTerminalBoard()
        {
            var b = new MeshBuilder();
            // Base & two posts
            b.AddBox(new Vector3(0f, 0.10f, 0f), new Vector3(1.4f, 0.20f, 0.7f), Vector3.zero);
            b.AddBox(new Vector3(-0.55f, 0.95f, 0f), new Vector3(0.14f, 1.7f, 0.14f), Vector3.zero);
            b.AddBox(new Vector3(0.55f, 0.95f, 0f), new Vector3(0.14f, 1.7f, 0.14f), Vector3.zero);
            // Board panel
            b.AddBox(new Vector3(0f, 1.15f, 0f), new Vector3(1.18f, 0.88f, 0.12f), new Vector3(-8f, 0f, 0f));
            // Sloped awning roof
            b.AddTaperedBox(new Vector3(0f, 1.82f, 0f), new Vector3(1.50f, 0.24f, 0.55f), 0.65f, 0.60f);
            return b.ToFlatShadedMesh("Mesh_TerminalBoard");
        }

        private static Mesh CreateLootBag()
        {
            var b = new MeshBuilder();
            // Plump tied pouch
            b.AddOctahedron(new Vector3(0f, 0.26f, 0f), new Vector3(0.36f, 0.30f, 0.34f), new Vector3(0f, 18f, 0f));
            // Cinched neck collar
            b.AddCylinder(new Vector3(0f, 0.48f, 0f), 0.16f, 0.10f, 0.12f, 6, Vector3.zero);
            // Flared top ruffle
            b.AddCylinder(new Vector3(0f, 0.59f, 0f), 0.10f, 0.20f, 0.14f, 6, Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_LootBag");
        }

        private static Mesh CreatePineTree()
        {
            var b = new MeshBuilder();
            // Trunk
            b.AddCylinder(new Vector3(0f, 0.85f, 0f), 0.24f, 0.15f, 1.7f, 6, Vector3.zero);
            // 3 conical foliage tiers
            b.AddCylinder(new Vector3(0f, 1.95f, 0f), 1.30f, 0.22f, 1.45f, 6, new Vector3(0f, 0f, 0f));
            b.AddCylinder(new Vector3(0f, 2.85f, 0f), 1.02f, 0.18f, 1.25f, 6, new Vector3(0f, 30f, 0f));
            b.AddCylinder(new Vector3(0f, 3.65f, 0f), 0.68f, 0.03f, 1.05f, 6, new Vector3(0f, 15f, 0f));
            return b.ToFlatShadedMesh("Mesh_PineTree");
        }

        private static Mesh CreateRockBoulders()
        {
            var b = new MeshBuilder();
            b.AddOctahedron(new Vector3(0f, 0.42f, 0f), new Vector3(0.85f, 0.62f, 0.78f), new Vector3(10f, 24f, -8f));
            b.AddOctahedron(new Vector3(-0.62f, 0.26f, 0.34f), new Vector3(0.52f, 0.38f, 0.46f), new Vector3(-16f, 50f, 12f));
            b.AddOctahedron(new Vector3(0.58f, 0.22f, -0.28f), new Vector3(0.46f, 0.34f, 0.42f), new Vector3(18f, -35f, -14f));
            return b.ToFlatShadedMesh("Mesh_RockBoulders");
        }

        private static Mesh CreateBossSentinelBody()
        {
            var b = new MeshBuilder();
            // Massive torso armor
            b.AddTaperedBox(new Vector3(0f, 0.15f, 0f), new Vector3(1.15f, 1.05f, 0.78f), 1.32f, 1.25f);
            // Shoulder armor plates + spikes
            b.AddTaperedBox(new Vector3(-0.82f, 0.56f, 0f), new Vector3(0.48f, 0.42f, 0.72f), 0.80f, 0.85f, new Vector3(0f, 0f, 15f));
            b.AddTaperedBox(new Vector3(0.82f, 0.56f, 0f), new Vector3(0.48f, 0.42f, 0.72f), 0.80f, 0.85f, new Vector3(0f, 0f, -15f));
            b.AddCylinder(new Vector3(-0.92f, 0.92f, 0f), 0.12f, 0.02f, 0.42f, 5, new Vector3(0f, 0f, 18f));
            b.AddCylinder(new Vector3(0.92f, 0.92f, 0f), 0.12f, 0.02f, 0.42f, 5, new Vector3(0f, 0f, -18f));
            // Crested sentinel helm
            b.AddTaperedBox(new Vector3(0f, 0.92f, 0.06f), new Vector3(0.48f, 0.48f, 0.48f), 0.85f, 0.85f);
            b.AddCylinder(new Vector3(-0.24f, 1.24f, 0.06f), 0.09f, 0.02f, 0.36f, 4, new Vector3(0f, 0f, 20f));
            b.AddCylinder(new Vector3(0.24f, 1.24f, 0.06f), 0.09f, 0.02f, 0.36f, 4, new Vector3(0f, 0f, -20f));
            // Heavy pillar legs
            b.AddTaperedBox(new Vector3(-0.36f, -0.72f, 0f), new Vector3(0.36f, 0.82f, 0.42f), 1.15f, 1.15f);
            b.AddTaperedBox(new Vector3(0.36f, -0.72f, 0f), new Vector3(0.36f, 0.82f, 0.42f), 1.15f, 1.15f);
            return b.ToFlatShadedMesh("Mesh_Boss_SentinelBody");
        }

        private static Mesh CreateBossSentinelWeapon()
        {
            var b = new MeshBuilder();
            // Long haft
            b.AddCylinder(new Vector3(0f, 0.40f, 0f), 0.055f, 0.055f, 2.10f, 6, Vector3.zero);
            // Massive hammer/halberd head
            b.AddBox(new Vector3(0f, 1.32f, 0f), new Vector3(0.34f, 0.42f, 0.68f), Vector3.zero);
            b.AddCylinder(new Vector3(0f, 1.68f, 0f), 0.14f, 0.02f, 0.42f, 4, new Vector3(0f, 45f, 0f));
            return b.ToFlatShadedMesh("Mesh_Boss_SentinelWeapon");
        }

        private static Mesh CreateSprinkler()
        {
            var b = new MeshBuilder();
            b.AddCylinder(new Vector3(0f, 0.12f, 0f), 0.34f, 0.24f, 0.24f, 6, Vector3.zero);
            b.AddCylinder(new Vector3(0f, 0.46f, 0f), 0.12f, 0.10f, 0.48f, 6, Vector3.zero);
            b.AddBox(new Vector3(0f, 0.70f, 0f), new Vector3(0.56f, 0.10f, 0.12f), Vector3.zero);
            b.AddBox(new Vector3(0f, 0.70f, 0f), new Vector3(0.12f, 0.10f, 0.56f), Vector3.zero);
            b.AddOctahedron(new Vector3(0f, 0.84f, 0f), new Vector3(0.14f, 0.14f, 0.14f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Sprinkler");
        }

        private static Mesh CreateStonePath()
        {
            var b = new MeshBuilder();
            b.AddBox(new Vector3(-0.42f, 0.04f, -0.35f), new Vector3(0.75f, 0.08f, 0.72f), new Vector3(0f, 4f, 0f));
            b.AddBox(new Vector3(0.40f, 0.045f, -0.38f), new Vector3(0.72f, 0.09f, 0.68f), new Vector3(0f, -6f, 0f));
            b.AddBox(new Vector3(-0.36f, 0.045f, 0.40f), new Vector3(0.70f, 0.09f, 0.72f), new Vector3(0f, -3f, 0f));
            b.AddBox(new Vector3(0.42f, 0.04f, 0.38f), new Vector3(0.76f, 0.08f, 0.70f), new Vector3(0f, 5f, 0f));
            return b.ToFlatShadedMesh("Mesh_StonePath");
        }

        private static Mesh CreateFlowerBed()
        {
            var b = new MeshBuilder();
            b.AddTaperedBox(new Vector3(0f, 0.16f, 0f), new Vector3(1.55f, 0.32f, 1.55f), 0.94f, 0.94f);
            b.AddCylinder(new Vector3(-0.35f, 0.44f, -0.25f), 0.05f, 0.18f, 0.24f, 5, Vector3.zero);
            b.AddCylinder(new Vector3(0.35f, 0.46f, 0.20f), 0.05f, 0.18f, 0.26f, 5, Vector3.zero);
            b.AddCylinder(new Vector3(-0.15f, 0.48f, 0.36f), 0.05f, 0.18f, 0.28f, 5, Vector3.zero);
            b.AddCylinder(new Vector3(0.25f, 0.43f, -0.32f), 0.05f, 0.16f, 0.22f, 5, Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_FlowerBed");
        }

        private static Mesh CreateGardenArch()
        {
            var b = new MeshBuilder();
            b.AddBox(new Vector3(-0.78f, 1.10f, 0f), new Vector3(0.22f, 2.20f, 0.26f), Vector3.zero);
            b.AddBox(new Vector3(0.78f, 1.10f, 0f), new Vector3(0.22f, 2.20f, 0.26f), Vector3.zero);
            b.AddTaperedBox(new Vector3(0f, 2.28f, 0f), new Vector3(1.98f, 0.26f, 0.38f), 0.85f, 0.85f);
            b.AddBox(new Vector3(0f, 2.48f, 0f), new Vector3(1.30f, 0.18f, 0.42f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_GardenArch");
        }

        private static Mesh CreateFountain()
        {
            var b = new MeshBuilder();
            b.AddCylinder(new Vector3(0f, 0.22f, 0f), 0.92f, 0.86f, 0.44f, 8, Vector3.zero);
            b.AddCylinder(new Vector3(0f, 0.72f, 0f), 0.24f, 0.20f, 0.68f, 6, Vector3.zero);
            b.AddCylinder(new Vector3(0f, 1.12f, 0f), 0.48f, 0.56f, 0.18f, 8, Vector3.zero);
            b.AddOctahedron(new Vector3(0f, 1.42f, 0f), new Vector3(0.18f, 0.24f, 0.18f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Fountain");
        }

        private static Mesh CreateBedCottage()
        {
            var b = new MeshBuilder();
            b.AddBox(new Vector3(0f, 0.18f, 0f), new Vector3(1.55f, 0.36f, 1.75f), Vector3.zero);
            b.AddBox(new Vector3(0f, 0.46f, -0.05f), new Vector3(1.18f, 0.24f, 1.45f), Vector3.zero);
            b.AddBox(new Vector3(0f, 0.66f, 0.54f), new Vector3(0.95f, 0.22f, 0.36f), Vector3.zero);
            b.AddBox(new Vector3(-0.68f, 0.88f, -0.74f), new Vector3(0.14f, 1.75f, 0.14f), Vector3.zero);
            b.AddBox(new Vector3(0.68f, 0.88f, -0.74f), new Vector3(0.14f, 1.75f, 0.14f), Vector3.zero);
            b.AddBox(new Vector3(-0.68f, 0.88f, 0.74f), new Vector3(0.14f, 1.75f, 0.14f), Vector3.zero);
            b.AddBox(new Vector3(0.68f, 0.88f, 0.74f), new Vector3(0.14f, 1.75f, 0.14f), Vector3.zero);
            b.AddTaperedBox(new Vector3(0f, 1.92f, 0f), new Vector3(1.75f, 0.42f, 1.88f), 0.45f, 0.60f);
            return b.ToFlatShadedMesh("Mesh_BedCottage");
        }

        private static Mesh CreateGloryMonument()
        {
            var b = new MeshBuilder();
            b.AddTaperedBox(new Vector3(0f, 0.18f, 0f), new Vector3(1.75f, 0.36f, 1.75f), 0.85f, 0.85f);
            b.AddTaperedBox(new Vector3(0f, 0.52f, 0f), new Vector3(1.32f, 0.34f, 1.32f), 0.82f, 0.82f);
            b.AddCylinder(new Vector3(0f, 1.32f, 0f), 0.42f, 0.28f, 1.28f, 6, Vector3.zero);
            b.AddOctahedron(new Vector3(0f, 2.36f, 0f), new Vector3(0.44f, 0.56f, 0.44f), new Vector3(0f, 45f, 0f));
            return b.ToFlatShadedMesh("Mesh_GloryMonument");
        }

        private static Mesh CreateShippingBin()
        {
            var b = new MeshBuilder();
            b.AddTaperedBox(new Vector3(0f, 0.36f, 0f), new Vector3(1.55f, 0.72f, 1.15f), 1.08f, 1.08f);
            b.AddTaperedBox(new Vector3(0f, 0.80f, 0f), new Vector3(1.66f, 0.16f, 1.24f), 0.90f, 0.90f, new Vector3(-6f, 0f, 0f));
            b.AddBox(new Vector3(0f, 0.40f, 0.58f), new Vector3(0.32f, 0.22f, 0.08f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_ShippingBin");
        }

        private static Mesh CreateFarmShopStand()
        {
            var b = new MeshBuilder();
            b.AddBox(new Vector3(0f, 0.45f, 0f), new Vector3(1.90f, 0.90f, 1.05f), Vector3.zero);
            b.AddBox(new Vector3(-0.84f, 1.35f, -0.40f), new Vector3(0.14f, 1.80f, 0.14f), Vector3.zero);
            b.AddBox(new Vector3(0.84f, 1.35f, -0.40f), new Vector3(0.14f, 1.80f, 0.14f), Vector3.zero);
            b.AddTaperedBox(new Vector3(0f, 2.25f, 0.10f), new Vector3(2.20f, 0.36f, 1.35f), 0.78f, 0.72f, new Vector3(12f, 0f, 0f));
            return b.ToFlatShadedMesh("Mesh_FarmShopStand");
        }

        private static Mesh CreateOrderBoard()
        {
            var b = new MeshBuilder();
            b.AddBox(new Vector3(-0.58f, 0.92f, 0f), new Vector3(0.16f, 1.84f, 0.16f), Vector3.zero);
            b.AddBox(new Vector3(0.58f, 0.92f, 0f), new Vector3(0.16f, 1.84f, 0.16f), Vector3.zero);
            b.AddBox(new Vector3(0f, 1.25f, 0f), new Vector3(1.36f, 0.92f, 0.12f), Vector3.zero);
            b.AddBox(new Vector3(-0.34f, 1.32f, 0.08f), new Vector3(0.28f, 0.36f, 0.03f), new Vector3(0f, 0f, 4f));
            b.AddBox(new Vector3(0.04f, 1.24f, 0.08f), new Vector3(0.28f, 0.36f, 0.03f), new Vector3(0f, 0f, -3f));
            b.AddBox(new Vector3(0.38f, 1.30f, 0.08f), new Vector3(0.26f, 0.34f, 0.03f), Vector3.zero);
            b.AddTaperedBox(new Vector3(0f, 1.85f, 0f), new Vector3(1.60f, 0.24f, 0.45f), 0.65f, 0.65f);
            return b.ToFlatShadedMesh("Mesh_OrderBoard");
        }

        private static Mesh CreateCropStrawberry()
        {
            var b = new MeshBuilder();
            b.AddOctahedron(new Vector3(0f, 0.18f, 0f), new Vector3(0.42f, 0.20f, 0.42f), Vector3.zero);
            b.AddOctahedron(new Vector3(-0.20f, 0.28f, 0.16f), new Vector3(0.14f, 0.16f, 0.14f), Vector3.zero);
            b.AddOctahedron(new Vector3(0.22f, 0.26f, -0.14f), new Vector3(0.14f, 0.16f, 0.14f), Vector3.zero);
            b.AddOctahedron(new Vector3(0.08f, 0.32f, 0.20f), new Vector3(0.15f, 0.18f, 0.15f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Crop_Strawberry");
        }

        private static Mesh CreateCropCarrot()
        {
            var b = new MeshBuilder();
            b.AddCylinder(new Vector3(0f, 0.16f, 0f), 0.06f, 0.22f, 0.26f, 6, Vector3.zero);
            b.AddCylinder(new Vector3(-0.10f, 0.42f, 0.05f), 0.05f, 0.16f, 0.36f, 5, new Vector3(14f, 0f, 12f));
            b.AddCylinder(new Vector3(0.10f, 0.44f, -0.05f), 0.05f, 0.16f, 0.38f, 5, new Vector3(-12f, 0f, -14f));
            b.AddCylinder(new Vector3(0f, 0.48f, 0f), 0.05f, 0.14f, 0.42f, 5, Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Crop_Carrot");
        }

        private static Mesh CreateCropPumpkin()
        {
            var b = new MeshBuilder();
            b.AddOctahedron(new Vector3(0f, 0.28f, 0f), new Vector3(0.46f, 0.32f, 0.46f), Vector3.zero);
            b.AddOctahedron(new Vector3(0f, 0.28f, 0f), new Vector3(0.46f, 0.32f, 0.46f), new Vector3(0f, 45f, 0f));
            b.AddCylinder(new Vector3(0f, 0.62f, 0f), 0.08f, 0.04f, 0.22f, 5, new Vector3(10f, 0f, 8f));
            return b.ToFlatShadedMesh("Mesh_Crop_Pumpkin");
        }

        private static Mesh CreateCropSunflower()
        {
            var b = new MeshBuilder();
            b.AddCylinder(new Vector3(0f, 0.45f, 0f), 0.07f, 0.05f, 0.90f, 5, Vector3.zero);
            b.AddCylinder(new Vector3(0f, 0.92f, 0.08f), 0.38f, 0.34f, 0.10f, 8, new Vector3(72f, 0f, 0f));
            b.AddOctahedron(new Vector3(0f, 0.94f, 0.14f), new Vector3(0.18f, 0.18f, 0.10f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Crop_Sunflower");
        }

        private static Mesh CreateHatStraw()
        {
            var b = new MeshBuilder();
            b.AddCylinder(new Vector3(0f, 0.04f, 0f), 0.40f, 0.36f, 0.05f, 8, Vector3.zero);
            b.AddCylinder(new Vector3(0f, 0.16f, 0f), 0.22f, 0.17f, 0.22f, 8, Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Hat_Straw");
        }

        private static Mesh CreateHatLeafy()
        {
            var b = new MeshBuilder();
            b.AddCylinder(new Vector3(0f, 0.08f, 0f), 0.24f, 0.14f, 0.18f, 7, Vector3.zero);
            b.AddOctahedron(new Vector3(0.18f, 0.18f, 0.08f), new Vector3(0.12f, 0.05f, 0.08f), new Vector3(15f, 20f, -20f));
            b.AddOctahedron(new Vector3(-0.18f, 0.17f, -0.06f), new Vector3(0.11f, 0.05f, 0.07f), new Vector3(-12f, -15f, 18f));
            return b.ToFlatShadedMesh("Mesh_Hat_Leafy");
        }

        private static Mesh CreateHatChef()
        {
            var b = new MeshBuilder();
            b.AddCylinder(new Vector3(0f, 0.08f, 0f), 0.20f, 0.20f, 0.16f, 8, Vector3.zero);
            b.AddOctahedron(new Vector3(0f, 0.28f, 0f), new Vector3(0.26f, 0.18f, 0.26f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Hat_Chef");
        }

        private static Mesh CreateHatCrownHelm()
        {
            var b = new MeshBuilder();
            b.AddCylinder(new Vector3(0f, 0.06f, 0f), 0.22f, 0.24f, 0.12f, 6, Vector3.zero);
            b.AddCylinder(new Vector3(-0.14f, 0.20f, 0f), 0.06f, 0.01f, 0.20f, 4, Vector3.zero);
            b.AddCylinder(new Vector3(0.14f, 0.20f, 0f), 0.06f, 0.01f, 0.20f, 4, Vector3.zero);
            b.AddCylinder(new Vector3(0f, 0.22f, 0.14f), 0.07f, 0.01f, 0.24f, 4, Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Hat_CrownHelm");
        }

        private static Mesh CreateHatMasterCrown()
        {
            var b = new MeshBuilder();
            b.AddCylinder(new Vector3(0f, 0.08f, 0f), 0.24f, 0.27f, 0.16f, 8, Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                float ang = i * 90f * Mathf.Deg2Rad;
                b.AddCylinder(new Vector3(Mathf.Cos(ang) * 0.20f, 0.24f, Mathf.Sin(ang) * 0.20f), 0.06f, 0.01f, 0.24f, 4, Vector3.zero);
            }
            b.AddOctahedron(new Vector3(0f, 0.26f, 0f), new Vector3(0.10f, 0.14f, 0.10f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Hat_MasterCrown");
        }

        private static Mesh CreateCropBlueberry()
        {
            var b = new MeshBuilder();
            b.AddOctahedron(new Vector3(0f, 0.28f, 0f), new Vector3(0.45f, 0.30f, 0.45f), Vector3.zero);
            b.AddOctahedron(new Vector3(-0.22f, 0.42f, 0.14f), new Vector3(0.12f, 0.12f, 0.12f), Vector3.zero);
            b.AddOctahedron(new Vector3(0.20f, 0.44f, -0.14f), new Vector3(0.12f, 0.12f, 0.12f), Vector3.zero);
            b.AddOctahedron(new Vector3(0.04f, 0.50f, 0.20f), new Vector3(0.11f, 0.11f, 0.11f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Crop_Blueberry");
        }

        private static Mesh CreateCropJadeGrape()
        {
            var b = new MeshBuilder();
            b.AddBox(new Vector3(-0.36f, 0.45f, 0f), new Vector3(0.09f, 0.90f, 0.09f), Vector3.zero);
            b.AddBox(new Vector3(0.36f, 0.45f, 0f), new Vector3(0.09f, 0.90f, 0.09f), Vector3.zero);
            b.AddBox(new Vector3(0f, 0.86f, 0f), new Vector3(0.84f, 0.09f, 0.12f), Vector3.zero);
            b.AddOctahedron(new Vector3(-0.14f, 0.62f, 0.10f), new Vector3(0.14f, 0.24f, 0.14f), Vector3.zero);
            b.AddOctahedron(new Vector3(0.16f, 0.58f, -0.08f), new Vector3(0.14f, 0.24f, 0.14f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Crop_JadeGrape");
        }

        private static Mesh CreateCropCrystalLotus()
        {
            var b = new MeshBuilder();
            b.AddCylinder(new Vector3(0f, 0.08f, 0f), 0.48f, 0.50f, 0.08f, 7, Vector3.zero);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad;
                b.AddCylinder(new Vector3(Mathf.Cos(a) * 0.22f, 0.28f, Mathf.Sin(a) * 0.22f), 0.16f, 0.03f, 0.42f, 4, new Vector3(Mathf.Sin(a) * 26f, 0f, -Mathf.Cos(a) * 26f));
            }
            b.AddOctahedron(new Vector3(0f, 0.42f, 0f), new Vector3(0.16f, 0.24f, 0.16f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Crop_CrystalLotus");
        }

        private static Mesh CreateCropMoonOrb()
        {
            var b = new MeshBuilder();
            b.AddCylinder(new Vector3(0f, 0.30f, 0f), 0.12f, 0.07f, 0.58f, 6, Vector3.zero);
            b.AddOctahedron(new Vector3(0f, 0.78f, 0f), new Vector3(0.32f, 0.34f, 0.32f), new Vector3(0f, 25f, 0f));
            b.AddBox(new Vector3(0f, 0.78f, 0f), new Vector3(0.86f, 0.05f, 0.86f), new Vector3(18f, 35f, -15f));
            return b.ToFlatShadedMesh("Mesh_Crop_MoonOrb");
        }

        private static Mesh CreateCropPhoenixBlossom()
        {
            var b = new MeshBuilder();
            b.AddCylinder(new Vector3(0f, 0.32f, 0f), 0.14f, 0.08f, 0.64f, 6, Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90f + 45f) * Mathf.Deg2Rad;
                b.AddCylinder(new Vector3(Mathf.Cos(a) * 0.24f, 0.72f, Mathf.Sin(a) * 0.24f), 0.18f, 0.02f, 0.56f, 4, new Vector3(Mathf.Sin(a) * 35f, 0f, -Mathf.Cos(a) * 35f));
            }
            b.AddOctahedron(new Vector3(0f, 0.82f, 0f), new Vector3(0.20f, 0.30f, 0.20f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Crop_PhoenixBlossom");
        }

        private static Mesh CreateCropCrystalFruit()
        {
            var b = new MeshBuilder();
            b.AddCylinder(new Vector3(0f, 0.42f, 0f), 0.18f, 0.12f, 0.84f, 6, Vector3.zero);
            b.AddOctahedron(new Vector3(-0.24f, 0.78f, 0.16f), new Vector3(0.22f, 0.32f, 0.22f), new Vector3(15f, 0f, 20f));
            b.AddOctahedron(new Vector3(0.24f, 0.84f, -0.14f), new Vector3(0.22f, 0.34f, 0.22f), new Vector3(-12f, 30f, -18f));
            b.AddOctahedron(new Vector3(0f, 0.96f, 0.04f), new Vector3(0.26f, 0.38f, 0.26f), new Vector3(0f, 45f, 0f));
            return b.ToFlatShadedMesh("Mesh_Crop_CrystalFruit");
        }

        private static Mesh CreateFishCommon()
        {
            var b = new MeshBuilder();
            // Streamlined trout body facing +Z, tail at -Z
            b.AddOctahedron(Vector3.zero, new Vector3(0.11f, 0.14f, 0.32f), Vector3.zero);
            b.AddTaperedBox(new Vector3(0f, 0f, -0.34f), new Vector3(0.04f, 0.22f, 0.18f), 0.7f, 1.2f, Vector3.zero);
            b.AddBox(new Vector3(0f, 0.14f, -0.02f), new Vector3(0.03f, 0.09f, 0.16f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Fish_Common");
        }

        private static Mesh CreateFishRare()
        {
            var b = new MeshBuilder();
            b.AddOctahedron(Vector3.zero, new Vector3(0.13f, 0.18f, 0.38f), Vector3.zero);
            b.AddTaperedBox(new Vector3(0f, 0f, -0.42f), new Vector3(0.04f, 0.28f, 0.22f), 0.8f, 1.3f, Vector3.zero);
            b.AddBox(new Vector3(0f, 0.19f, 0f), new Vector3(0.03f, 0.14f, 0.24f), new Vector3(-12f, 0f, 0f));
            b.AddBox(new Vector3(0.14f, -0.04f, 0.05f), new Vector3(0.12f, 0.03f, 0.14f), new Vector3(0f, -20f, -15f));
            b.AddBox(new Vector3(-0.14f, -0.04f, 0.05f), new Vector3(0.12f, 0.03f, 0.14f), new Vector3(0f, 20f, 15f));
            return b.ToFlatShadedMesh("Mesh_Fish_Rare");
        }

        private static Mesh CreateFishLegendary()
        {
            var b = new MeshBuilder();
            // Crowned Leviathan/Arowana silhouette
            b.AddOctahedron(new Vector3(0f, 0f, 0.06f), new Vector3(0.16f, 0.22f, 0.46f), Vector3.zero);
            b.AddTaperedBox(new Vector3(0f, 0.02f, -0.48f), new Vector3(0.05f, 0.38f, 0.28f), 0.7f, 1.3f, new Vector3(10f, 0f, 0f));
            b.AddBox(new Vector3(0f, 0.24f, -0.02f), new Vector3(0.04f, 0.18f, 0.36f), new Vector3(-8f, 0f, 0f));
            b.AddOctahedron(new Vector3(0f, 0.16f, 0.32f), new Vector3(0.09f, 0.12f, 0.09f), Vector3.zero);
            b.AddBox(new Vector3(0.18f, -0.03f, 0.10f), new Vector3(0.18f, 0.03f, 0.22f), new Vector3(0f, -28f, -18f));
            b.AddBox(new Vector3(-0.18f, -0.03f, 0.10f), new Vector3(0.18f, 0.03f, 0.22f), new Vector3(0f, 28f, 18f));
            return b.ToFlatShadedMesh("Mesh_Fish_Legendary");
        }

        private static Mesh CreateFishingRod()
        {
            var b = new MeshBuilder();
            // Handle + tapered shaft along +Y/+Z forward angle
            b.AddCylinder(new Vector3(0f, 0.18f, 0f), 0.035f, 0.028f, 0.36f, 6, Vector3.zero);
            b.AddCylinder(new Vector3(0f, 0.92f, 0.18f), 0.024f, 0.009f, 1.35f, 6, new Vector3(15f, 0f, 0f));
            b.AddBox(new Vector3(0f, 0.34f, 0.06f), new Vector3(0.06f, 0.08f, 0.08f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_FishingRod");
        }

        private static Mesh CreateFishingBobber()
        {
            var b = new MeshBuilder();
            b.AddOctahedron(Vector3.zero, new Vector3(0.10f, 0.13f, 0.10f), Vector3.zero);
            b.AddCylinder(new Vector3(0f, 0.16f, 0f), 0.02f, 0.015f, 0.14f, 5, Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_FishingBobber");
        }

        private static Mesh CreateAquariumBasin()
        {
            var b = new MeshBuilder();
            // Decorative stone rimmed pond basin (water plane sits inside)
            b.AddBox(new Vector3(0f, 0.10f, -1.85f), new Vector3(4.3f, 0.36f, 0.34f), Vector3.zero);
            b.AddBox(new Vector3(0f, 0.10f,  1.85f), new Vector3(4.3f, 0.36f, 0.34f), Vector3.zero);
            b.AddBox(new Vector3(-2.0f, 0.10f, 0f), new Vector3(0.34f, 0.36f, 3.4f), Vector3.zero);
            b.AddBox(new Vector3( 2.0f, 0.10f, 0f), new Vector3(0.34f, 0.36f, 3.4f), Vector3.zero);
            // Corner lanterns/posts
            b.AddCylinder(new Vector3(-1.95f, 0.42f, -1.85f), 0.16f, 0.13f, 0.65f, 6, Vector3.zero);
            b.AddCylinder(new Vector3( 1.95f, 0.42f, -1.85f), 0.16f, 0.13f, 0.65f, 6, Vector3.zero);
            b.AddCylinder(new Vector3(-1.95f, 0.42f,  1.85f), 0.16f, 0.13f, 0.65f, 6, Vector3.zero);
            b.AddCylinder(new Vector3( 1.95f, 0.42f,  1.85f), 0.16f, 0.13f, 0.65f, 6, Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_AquariumBasin");
        }

        private static Mesh CreateGeodeNode()
        {
            var b = new MeshBuilder();
            b.AddOctahedron(new Vector3(0f, 0.48f, 0f), new Vector3(0.68f, 0.58f, 0.65f), new Vector3(12f, 20f, -8f));
            b.AddOctahedron(new Vector3(-0.34f, 0.72f, 0.18f), new Vector3(0.22f, 0.42f, 0.22f), new Vector3(16f, 10f, 24f));
            b.AddOctahedron(new Vector3(0.32f, 0.76f, -0.14f), new Vector3(0.20f, 0.38f, 0.20f), new Vector3(-14f, 35f, -20f));
            b.AddOctahedron(new Vector3(0.05f, 0.88f, 0.06f), new Vector3(0.24f, 0.46f, 0.24f), new Vector3(6f, 45f, -5f));
            return b.ToFlatShadedMesh("Mesh_GeodeNode");
        }

        private static Mesh CreateAncientCrystalNode()
        {
            var b = new MeshBuilder();
            b.AddTaperedBox(new Vector3(0f, 0.22f, 0f), new Vector3(1.15f, 0.44f, 1.05f), 0.85f, 0.85f);
            b.AddCylinder(new Vector3(0f, 0.85f, 0f), 0.28f, 0.04f, 1.10f, 6, Vector3.zero);
            b.AddCylinder(new Vector3(-0.38f, 0.68f, 0.22f), 0.20f, 0.03f, 0.82f, 5, new Vector3(14f, 20f, 18f));
            b.AddCylinder(new Vector3(0.36f, 0.72f, -0.18f), 0.20f, 0.03f, 0.86f, 5, new Vector3(-12f, -15f, -18f));
            return b.ToFlatShadedMesh("Mesh_AncientCrystalNode");
        }

        private static Mesh CreateArenaGuardBody()
        {
            var b = new MeshBuilder();
            b.AddTaperedBox(new Vector3(0f, 0.12f, 0f), new Vector3(0.76f, 0.78f, 0.52f), 1.24f, 1.18f);
            b.AddTaperedBox(new Vector3(-0.52f, 0.42f, 0f), new Vector3(0.30f, 0.28f, 0.46f), 0.85f, 0.85f, new Vector3(0f, 0f, 14f));
            b.AddTaperedBox(new Vector3(0.52f, 0.42f, 0f), new Vector3(0.30f, 0.28f, 0.46f), 0.85f, 0.85f, new Vector3(0f, 0f, -14f));
            b.AddTaperedBox(new Vector3(0f, 0.72f, 0.04f), new Vector3(0.34f, 0.36f, 0.34f), 0.88f, 0.88f);
            b.AddTaperedBox(new Vector3(-0.22f, -0.52f, 0f), new Vector3(0.24f, 0.58f, 0.28f), 1.10f, 1.10f);
            b.AddTaperedBox(new Vector3(0.22f, -0.52f, 0f), new Vector3(0.24f, 0.58f, 0.28f), 1.10f, 1.10f);
            return b.ToFlatShadedMesh("Mesh_ArenaGuardBody");
        }

        private static Mesh CreateAlchemyCauldron()
        {
            var b = new MeshBuilder();
            // Wooden tripod legs
            b.AddCylinder(new Vector3(-0.34f, 0.16f, -0.24f), 0.06f, 0.04f, 0.34f, 6, new Vector3(12f, 0f, -12f));
            b.AddCylinder(new Vector3(0.34f, 0.16f, -0.24f), 0.06f, 0.04f, 0.34f, 6, new Vector3(12f, 0f, 12f));
            b.AddCylinder(new Vector3(0f, 0.16f, 0.36f), 0.06f, 0.04f, 0.34f, 6, new Vector3(-14f, 0f, 0f));
            // Cast-iron cauldron bowl + rim + bubbling core
            b.AddCylinder(new Vector3(0f, 0.54f, 0f), 0.42f, 0.52f, 0.52f, 8, Vector3.zero);
            b.AddCylinder(new Vector3(0f, 0.84f, 0f), 0.54f, 0.48f, 0.12f, 8, Vector3.zero);
            b.AddOctahedron(new Vector3(0f, 0.94f, 0f), new Vector3(0.28f, 0.10f, 0.28f), Vector3.zero);
            // Handles
            b.AddBox(new Vector3(-0.56f, 0.68f, 0f), new Vector3(0.14f, 0.08f, 0.18f), Vector3.zero);
            b.AddBox(new Vector3(0.56f, 0.68f, 0f), new Vector3(0.14f, 0.08f, 0.18f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_AlchemyCauldron");
        }

        private sealed class MeshBuilder
        {
            private readonly List<Vector3> _verts = new List<Vector3>();
            private readonly List<int> _tris = new List<int>();
            private readonly List<Vector2> _uvs = new List<Vector2>();

            public void AddBox(Vector3 center, Vector3 size, Vector3 euler)
            {
                AddTaperedBox(center, size, 1f, 1f, euler);
            }

            public void AddTaperedBox(Vector3 center, Vector3 size, float topScaleX, float topScaleZ, Vector3 euler = default)
            {
                Quaternion rot = Quaternion.Euler(euler);
                float hx = size.x * 0.5f;
                float hy = size.y * 0.5f;
                float hz = size.z * 0.5f;
                float tx = hx * topScaleX;
                float tz = hz * topScaleZ;

                Vector3[] p =
                {
                    new Vector3(-hx, -hy, -hz), // 0: bottom back left
                    new Vector3( hx, -hy, -hz), // 1: bottom back right
                    new Vector3( hx, -hy,  hz), // 2: bottom front right
                    new Vector3(-hx, -hy,  hz), // 3: bottom front left
                    new Vector3(-tx,  hy, -tz), // 4: top back left
                    new Vector3( tx,  hy, -tz), // 5: top back right
                    new Vector3( tx,  hy,  tz), // 6: top front right
                    new Vector3(-tx,  hy,  tz)  // 7: top front left
                };

                for (int i = 0; i < 8; i++)
                {
                    p[i] = center + rot * p[i];
                }

                // Bottom
                AddQuad(p[0], p[1], p[2], p[3]);
                // Top
                AddQuad(p[7], p[6], p[5], p[4]);
                // Front (+Z)
                AddQuad(p[3], p[2], p[6], p[7]);
                // Back (-Z)
                AddQuad(p[1], p[0], p[4], p[5]);
                // Left (-X)
                AddQuad(p[0], p[3], p[7], p[4]);
                // Right (+X)
                AddQuad(p[2], p[1], p[5], p[6]);
            }

            public void AddCylinder(Vector3 center, float radiusBottom, float radiusTop, float height, int sides, Vector3 euler)
            {
                sides = Mathf.Max(3, sides);
                Quaternion rot = Quaternion.Euler(euler);
                float hy = height * 0.5f;

                Vector3 bottomCenter = center + rot * new Vector3(0f, -hy, 0f);
                Vector3 topCenter = center + rot * new Vector3(0f, hy, 0f);

                var bRing = new Vector3[sides];
                var tRing = new Vector3[sides];

                for (int i = 0; i < sides; i++)
                {
                    float ang = (i / (float)sides) * Mathf.PI * 2f;
                    float cos = Mathf.Cos(ang);
                    float sin = Mathf.Sin(ang);
                    bRing[i] = center + rot * new Vector3(cos * radiusBottom, -hy, sin * radiusBottom);
                    tRing[i] = center + rot * new Vector3(cos * radiusTop, hy, sin * radiusTop);
                }

                for (int i = 0; i < sides; i++)
                {
                    int next = (i + 1) % sides;
                    // Side face (outward normal)
                    AddQuad(bRing[next], bRing[i], tRing[i], tRing[next]);

                    if (radiusBottom > 0.001f)
                    {
                        AddTri(bottomCenter, bRing[i], bRing[next]);
                    }
                    if (radiusTop > 0.001f)
                    {
                        AddTri(topCenter, tRing[next], tRing[i]);
                    }
                }
            }

            public void AddOctahedron(Vector3 center, Vector3 radii, Vector3 euler)
            {
                Quaternion rot = Quaternion.Euler(euler);
                Vector3 top = center + rot * new Vector3(0f, radii.y, 0f);
                Vector3 bottom = center + rot * new Vector3(0f, -radii.y, 0f);
                Vector3 right = center + rot * new Vector3(radii.x, 0f, 0f);
                Vector3 left = center + rot * new Vector3(-radii.x, 0f, 0f);
                Vector3 front = center + rot * new Vector3(0f, 0f, radii.z);
                Vector3 back = center + rot * new Vector3(0f, 0f, -radii.z);

                // Upper 4 faces
                AddTri(top, front, right);
                AddTri(top, right, back);
                AddTri(top, back, left);
                AddTri(top, left, front);

                // Lower 4 faces
                AddTri(bottom, right, front);
                AddTri(bottom, back, right);
                AddTri(bottom, left, back);
                AddTri(bottom, front, left);
            }

            private void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                AddTri(a, b, c);
                AddTri(a, c, d);
            }

            private void AddTri(Vector3 a, Vector3 b, Vector3 c)
            {
                int baseIdx = _verts.Count;
                _verts.Add(a);
                _verts.Add(b);
                _verts.Add(c);
                _tris.Add(baseIdx);
                _tris.Add(baseIdx + 1);
                _tris.Add(baseIdx + 2);
                _uvs.Add(new Vector2(0f, 0f));
                _uvs.Add(new Vector2(1f, 0f));
                _uvs.Add(new Vector2(0.5f, 1f));
            }

            public Mesh ToFlatShadedMesh(string meshName)
            {
                var mesh = new Mesh
                {
                    name = meshName
                };
                mesh.SetVertices(_verts);
                mesh.SetTriangles(_tris, 0);
                mesh.SetUVs(0, _uvs);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}

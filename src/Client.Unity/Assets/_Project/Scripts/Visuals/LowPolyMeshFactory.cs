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
                ["Mesh_AlchemyCauldron"] = CreateAlchemyCauldron(),
                // Homestead Phase 1: Cozy Fantasy Valley, Pond & Crossroads Architecture
                ["Mesh_ValleyBackdrop"] = CreateValleyBackdrop(),
                ["Mesh_ValleyTreeCluster"] = CreateValleyTreeCluster(),
                ["Mesh_PondBasin"] = CreatePondBasin(),
                ["Mesh_PondWaterSurface"] = CreatePondWaterSurface(),
                ["Mesh_PondReeds"] = CreatePondReeds(),
                ["Mesh_QuarryCliff"] = CreateQuarryCliff(),
                ["Mesh_PathLantern"] = CreatePathLantern(),
                ["Mesh_GateArchWood"] = CreateGateArchWood(),
                ["Mesh_WildflowerClump"] = CreateWildflowerClump(),
                ["Mesh_ZoneSignpost"] = CreateZoneSignpost(),
                // Homestead Phase 2: Plot Frame & 5 Hand-Held 3D LifeTools
                ["Mesh_FarmPlotFrame"] = CreateFarmPlotFrame(),
                ["Mesh_Tool_Hoe"] = CreateToolHoe(),
                ["Mesh_Tool_WateringCan"] = CreateToolWateringCan(),
                ["Mesh_Tool_Axe"] = CreateToolAxe(),
                ["Mesh_Tool_Pickaxe"] = CreateToolPickaxe(),
                // Homestead Phase 4: Manor Upgrade Tiers (Tier 2 & Tier 3)
                ["Mesh_BedCottage_Tier2"] = CreateBedCottageTier2(),
                ["Mesh_BedCottage_Tier3"] = CreateBedCottageTier3()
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
                case "Mesh_ValleyBackdrop": return CreateValleyBackdrop();
                case "Mesh_ValleyTreeCluster": return CreateValleyTreeCluster();
                case "Mesh_PondBasin": return CreatePondBasin();
                case "Mesh_PondWaterSurface": return CreatePondWaterSurface();
                case "Mesh_PondReeds": return CreatePondReeds();
                case "Mesh_QuarryCliff": return CreateQuarryCliff();
                case "Mesh_PathLantern": return CreatePathLantern();
                case "Mesh_GateArchWood": return CreateGateArchWood();
                case "Mesh_WildflowerClump": return CreateWildflowerClump();
                case "Mesh_ZoneSignpost": return CreateZoneSignpost();
                case "Mesh_FarmPlotFrame": return CreateFarmPlotFrame();
                case "Mesh_Tool_Hoe": return CreateToolHoe();
                case "Mesh_Tool_WateringCan": return CreateToolWateringCan();
                case "Mesh_Tool_Axe": return CreateToolAxe();
                case "Mesh_Tool_Pickaxe": return CreateToolPickaxe();
                case "Mesh_BedCottage_Tier2": return CreateBedCottageTier2();
                case "Mesh_BedCottage_Tier3": return CreateBedCottageTier3();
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
            b.SetColor(new Color(0.32f, 0.68f, 0.24f));
            b.AddCylinder(new Vector3(0f, 0.12f, 0f), 0.04f, 0.025f, 0.24f, 5, Vector3.zero);
            b.SetColor(new Color(0.46f, 0.86f, 0.34f));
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
                b.SetColor(new Color(0.24f, 0.58f, 0.24f));
                b.AddCylinder(offsets[i] + new Vector3(0f, h * 0.5f, 0f), 0.045f, 0.02f, h, 5, new Vector3((i - 2) * 4f, i * 45f, (i % 2 == 0 ? 5f : -5f)));
                b.SetColor(new Color(0.36f, 0.78f, 0.32f));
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
                    b.SetColor(new Color(0.62f, 0.68f, 0.26f));
                    b.AddCylinder(pos + new Vector3(0f, h * 0.5f, 0f), 0.04f, 0.02f, h, 5, new Vector3(z * 6f, 0f, -x * 6f));
                    b.SetColor(new Color(0.95f, 0.80f, 0.22f));
                    b.AddTaperedBox(pos + new Vector3(0f, h + 0.08f, 0f), new Vector3(0.10f, 0.22f, 0.10f), 0.55f, 0.55f);
                }
            }
            // Center tall cluster
            b.SetColor(new Color(0.58f, 0.66f, 0.24f));
            b.AddCylinder(new Vector3(0f, 0.46f, 0f), 0.055f, 0.03f, 0.92f, 6, Vector3.zero);
            b.SetColor(new Color(0.98f, 0.84f, 0.24f));
            b.AddTaperedBox(new Vector3(0f, 0.98f, 0f), new Vector3(0.14f, 0.26f, 0.14f), 0.55f, 0.55f);
            return b.ToFlatShadedMesh("Mesh_Crop_Ready");
        }

        private static Mesh CreateFarmPlot()
        {
            var b = new MeshBuilder();
            // Raised soil bed only (pure white vertex color so soilRenderer dry/watered/tier tint applies cleanly)
            b.SetColor(Color.white);
            b.AddTaperedBox(new Vector3(0f, 0.09f, 0f), new Vector3(1.66f, 0.18f, 1.66f), 0.94f, 0.94f);
            // Furrow ridges
            b.AddBox(new Vector3(0f, 0.18f, -0.42f), new Vector3(1.38f, 0.05f, 0.18f), Vector3.zero);
            b.AddBox(new Vector3(0f, 0.18f, 0.00f), new Vector3(1.38f, 0.05f, 0.18f), Vector3.zero);
            b.AddBox(new Vector3(0f, 0.18f, 0.42f), new Vector3(1.38f, 0.05f, 0.18f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_FarmPlot");
        }

        private static Mesh CreateFarmPlotFrame()
        {
            var b = new MeshBuilder();
            // Warm cedar border rails + corner pegs (kept separate from soil tinting)
            b.SetColor(new Color(0.56f, 0.36f, 0.20f));
            b.AddBox(new Vector3(0f, 0.12f, -0.84f), new Vector3(1.82f, 0.22f, 0.14f), Vector3.zero);
            b.AddBox(new Vector3(0f, 0.12f, 0.84f), new Vector3(1.82f, 0.22f, 0.14f), Vector3.zero);
            b.AddBox(new Vector3(-0.84f, 0.12f, 0f), new Vector3(0.14f, 0.22f, 1.56f), Vector3.zero);
            b.AddBox(new Vector3(0.84f, 0.12f, 0f), new Vector3(0.14f, 0.22f, 1.56f), Vector3.zero);

            b.SetColor(new Color(0.42f, 0.26f, 0.14f));
            b.AddTaperedBox(new Vector3(-0.84f, 0.17f, -0.84f), new Vector3(0.20f, 0.34f, 0.20f), 0.85f, 0.85f);
            b.AddTaperedBox(new Vector3( 0.84f, 0.17f, -0.84f), new Vector3(0.20f, 0.34f, 0.20f), 0.85f, 0.85f);
            b.AddTaperedBox(new Vector3(-0.84f, 0.17f,  0.84f), new Vector3(0.20f, 0.34f, 0.20f), 0.85f, 0.85f);
            b.AddTaperedBox(new Vector3( 0.84f, 0.17f,  0.84f), new Vector3(0.20f, 0.34f, 0.20f), 0.85f, 0.85f);
            return b.ToFlatShadedMesh("Mesh_FarmPlotFrame");
        }

        private static Mesh CreateCookingStation()
        {
            var b = new MeshBuilder();
            // Warm cobblestone hearth base + top slate slab
            b.SetColor(new Color(0.64f, 0.54f, 0.44f));
            b.AddTaperedBox(new Vector3(0f, 0.38f, 0f), new Vector3(1.45f, 0.76f, 1.15f), 0.92f, 0.92f);
            b.SetColor(new Color(0.48f, 0.47f, 0.45f));
            b.AddBox(new Vector3(0f, 0.80f, 0f), new Vector3(1.56f, 0.10f, 1.24f), Vector3.zero);
            // Glowing hearth ember niche
            b.SetColor(new Color(1.0f, 0.48f, 0.14f));
            b.AddBox(new Vector3(-0.22f, 0.36f, 0.54f), new Vector3(0.44f, 0.32f, 0.08f), Vector3.zero);
            // Cast-iron cauldron + golden simmering stew top
            b.SetColor(new Color(0.22f, 0.23f, 0.26f));
            b.AddCylinder(new Vector3(-0.22f, 1.05f, 0.06f), 0.26f, 0.34f, 0.42f, 8, Vector3.zero);
            b.AddCylinder(new Vector3(-0.22f, 1.28f, 0.06f), 0.36f, 0.32f, 0.08f, 8, Vector3.zero);
            b.SetColor(new Color(0.95f, 0.68f, 0.20f));
            b.AddCylinder(new Vector3(-0.22f, 1.30f, 0.06f), 0.27f, 0.27f, 0.04f, 8, Vector3.zero);
            // Terracotta brick chimney stack + warm oak cutting side shelf
            b.SetColor(new Color(0.72f, 0.38f, 0.26f));
            b.AddTaperedBox(new Vector3(0.45f, 1.35f, -0.25f), new Vector3(0.36f, 1.10f, 0.36f), 0.75f, 0.75f);
            b.SetColor(new Color(0.56f, 0.36f, 0.20f));
            b.AddBox(new Vector3(0.44f, 0.90f, 0.24f), new Vector3(0.46f, 0.06f, 0.36f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_CookingStation");
        }

        private static Mesh CreateForge()
        {
            var b = new MeshBuilder();
            // Warm slate stone furnace base + chimney
            b.SetColor(new Color(0.46f, 0.45f, 0.48f));
            b.AddTaperedBox(new Vector3(-0.28f, 0.55f, -0.15f), new Vector3(1.00f, 1.10f, 0.95f), 0.86f, 0.86f);
            b.SetColor(new Color(0.36f, 0.35f, 0.39f));
            b.AddTaperedBox(new Vector3(-0.28f, 1.48f, -0.22f), new Vector3(0.48f, 0.92f, 0.48f), 0.72f, 0.72f);
            // Glowing orange-gold forge coal pit
            b.SetColor(new Color(1.0f, 0.42f, 0.10f));
            b.AddBox(new Vector3(-0.28f, 0.62f, 0.32f), new Vector3(0.50f, 0.36f, 0.10f), Vector3.zero);
            // Oak anvil stump + dark forged steel anvil & horn
            b.SetColor(new Color(0.48f, 0.30f, 0.16f));
            b.AddCylinder(new Vector3(0.50f, 0.30f, 0.25f), 0.24f, 0.20f, 0.60f, 7, Vector3.zero);
            b.SetColor(new Color(0.24f, 0.26f, 0.30f));
            b.AddBox(new Vector3(0.50f, 0.68f, 0.25f), new Vector3(0.46f, 0.18f, 0.24f), Vector3.zero);
            b.AddTaperedBox(new Vector3(0.80f, 0.70f, 0.25f), new Vector3(0.24f, 0.12f, 0.16f), 0.45f, 0.45f, new Vector3(0f, 0f, -90f));
            return b.ToFlatShadedMesh("Mesh_Forge");
        }

        private static Mesh CreateChest()
        {
            var b = new MeshBuilder();
            // Warm oak planks + brighter beveled lid
            b.SetColor(new Color(0.58f, 0.36f, 0.18f));
            b.AddTaperedBox(new Vector3(0f, 0.28f, 0f), new Vector3(1.16f, 0.56f, 0.76f), 1.06f, 1.04f);
            b.SetColor(new Color(0.66f, 0.43f, 0.22f));
            b.AddTaperedBox(new Vector3(0f, 0.68f, 0f), new Vector3(1.22f, 0.26f, 0.80f), 0.84f, 0.75f);
            // Dark wrought-iron bands + golden brass lock clasp
            b.SetColor(new Color(0.26f, 0.28f, 0.32f));
            b.AddBox(new Vector3(-0.38f, 0.48f, 0f), new Vector3(0.10f, 0.68f, 0.82f), Vector3.zero);
            b.AddBox(new Vector3(0.38f, 0.48f, 0f), new Vector3(0.10f, 0.68f, 0.82f), Vector3.zero);
            b.SetColor(new Color(0.95f, 0.78f, 0.24f));
            b.AddBox(new Vector3(0f, 0.56f, 0.41f), new Vector3(0.16f, 0.20f, 0.06f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Chest");
        }

        private static Mesh CreateLantern()
        {
            var b = new MeshBuilder();
            b.SetColor(new Color(0.56f, 0.54f, 0.50f));
            b.AddCylinder(new Vector3(0f, 0.12f, 0f), 0.26f, 0.20f, 0.24f, 6, Vector3.zero);
            b.SetColor(new Color(0.46f, 0.28f, 0.16f));
            b.AddBox(new Vector3(0f, 1.15f, 0f), new Vector3(0.16f, 1.95f, 0.16f), Vector3.zero);
            b.AddBox(new Vector3(0.24f, 2.02f, 0f), new Vector3(0.54f, 0.12f, 0.14f), Vector3.zero);
            b.SetColor(new Color(1.0f, 0.88f, 0.50f));
            b.AddCylinder(new Vector3(0.46f, 1.72f, 0f), 0.18f, 0.14f, 0.34f, 6, Vector3.zero);
            b.SetColor(new Color(0.24f, 0.24f, 0.28f));
            b.AddCylinder(new Vector3(0.46f, 1.93f, 0f), 0.22f, 0.04f, 0.12f, 6, Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Lantern");
        }

        private static Mesh CreateFence()
        {
            var b = new MeshBuilder();
            b.SetColor(new Color(0.46f, 0.29f, 0.16f));
            b.AddTaperedBox(new Vector3(-0.72f, 0.56f, 0f), new Vector3(0.18f, 1.12f, 0.18f), 0.85f, 0.85f);
            b.AddTaperedBox(new Vector3(0.72f, 0.56f, 0f), new Vector3(0.18f, 1.12f, 0.18f), 0.85f, 0.85f);
            b.SetColor(new Color(0.62f, 0.42f, 0.24f));
            b.AddBox(new Vector3(0f, 0.82f, 0f), new Vector3(1.88f, 0.13f, 0.10f), Vector3.zero);
            b.AddBox(new Vector3(0f, 0.42f, 0f), new Vector3(1.88f, 0.13f, 0.10f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Fence");
        }

        private static Mesh CreateFishingPier()
        {
            var b = new MeshBuilder();
            // Weathered dark timber pilings
            b.SetColor(new Color(0.36f, 0.24f, 0.15f));
            b.AddCylinder(new Vector3(-0.95f, 0.25f, -0.75f), 0.12f, 0.10f, 0.80f, 6, Vector3.zero);
            b.AddCylinder(new Vector3(0.95f, 0.25f, -0.75f), 0.12f, 0.10f, 0.80f, 6, Vector3.zero);
            b.AddCylinder(new Vector3(-0.95f, 0.25f, 0.75f), 0.12f, 0.10f, 0.80f, 6, Vector3.zero);
            b.AddCylinder(new Vector3(0.95f, 0.25f, 0.75f), 0.12f, 0.10f, 0.80f, 6, Vector3.zero);
            // Warm alternating cedar planks
            for (int i = -2; i <= 2; i++)
            {
                b.SetColor((i & 1) == 0 ? new Color(0.64f, 0.44f, 0.25f) : new Color(0.56f, 0.37f, 0.21f));
                b.AddBox(new Vector3(i * 0.42f, 0.48f, 0f), new Vector3(0.36f, 0.08f, 1.75f), Vector3.zero);
            }
            // Mooring post + hemp rope collar
            b.SetColor(new Color(0.44f, 0.28f, 0.16f));
            b.AddCylinder(new Vector3(0.95f, 0.78f, 0.75f), 0.11f, 0.09f, 0.52f, 6, Vector3.zero);
            b.SetColor(new Color(0.84f, 0.76f, 0.54f));
            b.AddCylinder(new Vector3(0.95f, 0.72f, 0.75f), 0.125f, 0.125f, 0.10f, 6, Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_FishingPier");
        }

        private static Mesh CreateOreNode()
        {
            var b = new MeshBuilder();
            // Jagged rock mound
            b.SetColor(new Color(0.56f, 0.54f, 0.52f));
            b.AddOctahedron(new Vector3(0f, 0.35f, 0f), new Vector3(0.75f, 0.55f, 0.68f), new Vector3(8f, 15f, -5f));
            b.AddOctahedron(new Vector3(-0.36f, 0.25f, 0.24f), new Vector3(0.45f, 0.35f, 0.42f), new Vector3(-12f, 40f, 10f));
            b.AddOctahedron(new Vector3(0.38f, 0.24f, -0.18f), new Vector3(0.44f, 0.32f, 0.40f), new Vector3(14f, -20f, -15f));
            // Protruding ore crystal spikes
            b.SetColor(Color.white);
            b.AddCylinder(new Vector3(0.05f, 0.78f, 0.04f), 0.18f, 0.02f, 0.68f, 5, new Vector3(12f, 10f, -14f));
            b.AddCylinder(new Vector3(-0.24f, 0.66f, -0.14f), 0.14f, 0.02f, 0.52f, 5, new Vector3(-18f, 35f, 22f));
            b.AddCylinder(new Vector3(0.28f, 0.62f, 0.18f), 0.13f, 0.02f, 0.48f, 5, new Vector3(20f, -25f, -18f));
            return b.ToFlatShadedMesh("Mesh_OreNode");
        }

        private static Mesh CreatePortalArch()
        {
            var b = new MeshBuilder();
            // Stepped mossy cobblestone plinth & carved ancient pillars
            b.SetColor(new Color(0.50f, 0.50f, 0.54f));
            b.AddTaperedBox(new Vector3(0f, 0.15f, 0f), new Vector3(2.8f, 0.30f, 1.1f), 0.92f, 0.92f);
            b.SetColor(new Color(0.58f, 0.57f, 0.60f));
            b.AddTaperedBox(new Vector3(-1.05f, 1.45f, 0f), new Vector3(0.48f, 2.35f, 0.55f), 0.85f, 0.85f);
            b.AddTaperedBox(new Vector3(1.05f, 1.45f, 0f), new Vector3(0.48f, 2.35f, 0.55f), 0.85f, 0.85f);
            // Glowing carved violet rune inlays along pillars
            b.SetColor(new Color(0.68f, 0.42f, 0.98f));
            b.AddBox(new Vector3(-1.05f, 1.45f, 0.25f), new Vector3(0.14f, 1.65f, 0.08f), Vector3.zero);
            b.AddBox(new Vector3( 1.05f, 1.45f, 0.25f), new Vector3(0.14f, 1.65f, 0.08f), Vector3.zero);
            // Stone arch lintel & mossy cap
            b.SetColor(new Color(0.54f, 0.54f, 0.58f));
            b.AddTaperedBox(new Vector3(0f, 2.75f, 0f), new Vector3(2.65f, 0.42f, 0.60f), 0.82f, 0.90f);
            // Arcane keystone crystal
            b.SetColor(new Color(0.52f, 0.86f, 1.0f));
            b.AddOctahedron(new Vector3(0f, 3.12f, 0f), new Vector3(0.28f, 0.34f, 0.28f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_PortalArch");
        }

        private static Mesh CreateTerminalBoard()
        {
            var b = new MeshBuilder();
            b.SetColor(new Color(0.52f, 0.52f, 0.54f));
            b.AddBox(new Vector3(0f, 0.10f, 0f), new Vector3(1.4f, 0.20f, 0.7f), Vector3.zero);
            b.SetColor(new Color(0.46f, 0.28f, 0.16f));
            b.AddBox(new Vector3(-0.55f, 0.95f, 0f), new Vector3(0.14f, 1.7f, 0.14f), Vector3.zero);
            b.AddBox(new Vector3(0.55f, 0.95f, 0f), new Vector3(0.14f, 1.7f, 0.14f), Vector3.zero);
            // Glowing teal-cyan crystal display board
            b.SetColor(new Color(0.22f, 0.78f, 0.74f));
            b.AddBox(new Vector3(0f, 1.15f, 0f), new Vector3(1.18f, 0.88f, 0.12f), new Vector3(-8f, 0f, 0f));
            b.SetColor(new Color(0.66f, 0.36f, 0.22f));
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
            // Warm cedar trunk
            b.SetColor(new Color(0.45f, 0.28f, 0.16f));
            b.AddCylinder(new Vector3(0f, 0.85f, 0f), 0.24f, 0.15f, 1.7f, 6, Vector3.zero);
            // 3 layered cozy foliage tiers (deep forest -> vibrant pine -> sunlit tip)
            b.SetColor(new Color(0.16f, 0.44f, 0.23f));
            b.AddCylinder(new Vector3(0f, 1.95f, 0f), 1.30f, 0.22f, 1.45f, 6, Vector3.zero);
            b.SetColor(new Color(0.22f, 0.56f, 0.28f));
            b.AddCylinder(new Vector3(0f, 2.85f, 0f), 1.02f, 0.18f, 1.25f, 6, new Vector3(0f, 30f, 0f));
            b.SetColor(new Color(0.30f, 0.68f, 0.34f));
            b.AddCylinder(new Vector3(0f, 3.65f, 0f), 0.68f, 0.03f, 1.05f, 6, new Vector3(0f, 15f, 0f));
            return b.ToFlatShadedMesh("Mesh_PineTree");
        }

        private static Mesh CreateRockBoulders()
        {
            var b = new MeshBuilder();
            b.SetColor(new Color(0.54f, 0.53f, 0.50f));
            b.AddOctahedron(new Vector3(0f, 0.42f, 0f), new Vector3(0.85f, 0.62f, 0.78f), new Vector3(10f, 24f, -8f));
            b.SetColor(new Color(0.46f, 0.48f, 0.44f));
            b.AddOctahedron(new Vector3(-0.62f, 0.26f, 0.34f), new Vector3(0.52f, 0.38f, 0.46f), new Vector3(-16f, 50f, 12f));
            b.SetColor(new Color(0.60f, 0.58f, 0.52f));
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
            b.SetColor(new Color(0.54f, 0.54f, 0.52f));
            b.AddCylinder(new Vector3(0f, 0.12f, 0f), 0.34f, 0.24f, 0.24f, 6, Vector3.zero);
            b.SetColor(new Color(0.76f, 0.46f, 0.24f));
            b.AddCylinder(new Vector3(0f, 0.46f, 0f), 0.12f, 0.10f, 0.48f, 6, Vector3.zero);
            b.SetColor(new Color(0.92f, 0.74f, 0.28f));
            b.AddBox(new Vector3(0f, 0.70f, 0f), new Vector3(0.56f, 0.10f, 0.12f), Vector3.zero);
            b.AddBox(new Vector3(0f, 0.70f, 0f), new Vector3(0.12f, 0.10f, 0.56f), Vector3.zero);
            b.SetColor(new Color(0.32f, 0.86f, 0.98f));
            b.AddOctahedron(new Vector3(0f, 0.84f, 0f), new Vector3(0.14f, 0.14f, 0.14f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Sprinkler");
        }

        private static Mesh CreateStonePath()
        {
            var b = new MeshBuilder();
            b.SetColor(new Color(0.66f, 0.63f, 0.57f));
            b.AddBox(new Vector3(-0.42f, 0.04f, -0.35f), new Vector3(0.75f, 0.08f, 0.72f), new Vector3(0f, 4f, 0f));
            b.SetColor(new Color(0.58f, 0.57f, 0.54f));
            b.AddBox(new Vector3(0.40f, 0.045f, -0.38f), new Vector3(0.72f, 0.09f, 0.68f), new Vector3(0f, -6f, 0f));
            b.SetColor(new Color(0.62f, 0.60f, 0.55f));
            b.AddBox(new Vector3(-0.36f, 0.045f, 0.40f), new Vector3(0.70f, 0.09f, 0.72f), new Vector3(0f, -3f, 0f));
            b.SetColor(new Color(0.70f, 0.66f, 0.58f));
            b.AddBox(new Vector3(0.42f, 0.04f, 0.38f), new Vector3(0.76f, 0.08f, 0.70f), new Vector3(0f, 5f, 0f));
            return b.ToFlatShadedMesh("Mesh_StonePath");
        }

        private static Mesh CreateFlowerBed()
        {
            var b = new MeshBuilder();
            b.SetColor(new Color(0.54f, 0.35f, 0.19f));
            b.AddTaperedBox(new Vector3(0f, 0.16f, 0f), new Vector3(1.55f, 0.32f, 1.55f), 0.94f, 0.94f);
            b.SetColor(new Color(0.32f, 0.22f, 0.14f));
            b.AddBox(new Vector3(0f, 0.31f, 0f), new Vector3(1.30f, 0.04f, 1.30f), Vector3.zero);
            b.SetColor(new Color(0.98f, 0.48f, 0.68f));
            b.AddCylinder(new Vector3(-0.35f, 0.44f, -0.25f), 0.05f, 0.18f, 0.24f, 5, Vector3.zero);
            b.SetColor(new Color(1.0f, 0.84f, 0.24f));
            b.AddCylinder(new Vector3(0.35f, 0.46f, 0.20f), 0.05f, 0.18f, 0.26f, 5, Vector3.zero);
            b.SetColor(new Color(0.76f, 0.56f, 0.98f));
            b.AddCylinder(new Vector3(-0.15f, 0.48f, 0.36f), 0.05f, 0.18f, 0.28f, 5, Vector3.zero);
            b.SetColor(new Color(1.0f, 0.96f, 0.88f));
            b.AddCylinder(new Vector3(0.25f, 0.43f, -0.32f), 0.05f, 0.16f, 0.22f, 5, Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_FlowerBed");
        }

        private static Mesh CreateGardenArch()
        {
            var b = new MeshBuilder();
            b.SetColor(new Color(0.54f, 0.34f, 0.19f));
            b.AddBox(new Vector3(-0.78f, 1.10f, 0f), new Vector3(0.22f, 2.20f, 0.26f), Vector3.zero);
            b.AddBox(new Vector3(0.78f, 1.10f, 0f), new Vector3(0.22f, 2.20f, 0.26f), Vector3.zero);
            b.SetColor(new Color(0.64f, 0.42f, 0.24f));
            b.AddTaperedBox(new Vector3(0f, 2.28f, 0f), new Vector3(1.98f, 0.26f, 0.38f), 0.85f, 0.85f);
            b.SetColor(new Color(0.24f, 0.66f, 0.30f));
            b.AddBox(new Vector3(0f, 2.48f, 0f), new Vector3(1.30f, 0.18f, 0.42f), Vector3.zero);
            b.SetColor(new Color(0.98f, 0.58f, 0.74f));
            b.AddOctahedron(new Vector3(-0.52f, 2.48f, 0.22f), new Vector3(0.12f, 0.10f, 0.10f), Vector3.zero);
            b.AddOctahedron(new Vector3( 0.52f, 2.48f, 0.22f), new Vector3(0.12f, 0.10f, 0.10f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_GardenArch");
        }

        private static Mesh CreateFountain()
        {
            var b = new MeshBuilder();
            b.SetColor(new Color(0.78f, 0.77f, 0.74f));
            b.AddCylinder(new Vector3(0f, 0.22f, 0f), 0.92f, 0.86f, 0.44f, 8, Vector3.zero);
            b.AddCylinder(new Vector3(0f, 0.72f, 0f), 0.24f, 0.20f, 0.68f, 6, Vector3.zero);
            b.AddCylinder(new Vector3(0f, 1.12f, 0f), 0.48f, 0.56f, 0.18f, 8, Vector3.zero);
            b.SetColor(new Color(0.24f, 0.78f, 0.86f));
            b.AddCylinder(new Vector3(0f, 0.42f, 0f), 0.76f, 0.76f, 0.04f, 8, Vector3.zero);
            b.AddCylinder(new Vector3(0f, 1.20f, 0f), 0.44f, 0.44f, 0.04f, 8, Vector3.zero);
            b.SetColor(new Color(0.56f, 0.92f, 1.0f));
            b.AddOctahedron(new Vector3(0f, 1.42f, 0f), new Vector3(0.18f, 0.24f, 0.18f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Fountain");
        }

        private static Mesh CreateBedCottage()
        {
            var b = new MeshBuilder();
            // Stone base + warm timber cabin walls
            b.SetColor(new Color(0.56f, 0.54f, 0.50f));
            b.AddBox(new Vector3(0f, 0.18f, 0f), new Vector3(1.55f, 0.36f, 1.75f), Vector3.zero);
            // Warm oak posts & cozy cottage bed + terracotta blanket + white pillow inside porch
            b.SetColor(new Color(0.84f, 0.36f, 0.28f));
            b.AddBox(new Vector3(0f, 0.46f, -0.05f), new Vector3(1.18f, 0.24f, 1.45f), Vector3.zero);
            b.SetColor(new Color(0.98f, 0.95f, 0.88f));
            b.AddBox(new Vector3(0f, 0.66f, 0.54f), new Vector3(0.95f, 0.22f, 0.36f), Vector3.zero);
            b.SetColor(new Color(0.46f, 0.29f, 0.17f));
            b.AddBox(new Vector3(-0.68f, 0.88f, -0.74f), new Vector3(0.14f, 1.75f, 0.14f), Vector3.zero);
            b.AddBox(new Vector3(0.68f, 0.88f, -0.74f), new Vector3(0.14f, 1.75f, 0.14f), Vector3.zero);
            b.AddBox(new Vector3(-0.68f, 0.88f, 0.74f), new Vector3(0.14f, 1.75f, 0.14f), Vector3.zero);
            b.AddBox(new Vector3(0.68f, 0.88f, 0.74f), new Vector3(0.14f, 1.75f, 0.14f), Vector3.zero);
            // Warm cream back gable wall + golden lantern window
            b.SetColor(new Color(0.92f, 0.86f, 0.74f));
            b.AddBox(new Vector3(0f, 1.05f, -0.70f), new Vector3(1.24f, 1.25f, 0.12f), Vector3.zero);
            b.SetColor(new Color(1.0f, 0.86f, 0.42f));
            b.AddBox(new Vector3(0f, 1.15f, -0.62f), new Vector3(0.42f, 0.38f, 0.06f), Vector3.zero);
            // Cozy terracotta shingle canopy roof + stone chimney
            b.SetColor(new Color(0.74f, 0.34f, 0.22f));
            b.AddTaperedBox(new Vector3(0f, 1.92f, 0f), new Vector3(1.75f, 0.42f, 1.88f), 0.45f, 0.60f);
            b.SetColor(new Color(0.52f, 0.50f, 0.48f));
            b.AddBox(new Vector3(0.52f, 2.08f, -0.52f), new Vector3(0.28f, 0.52f, 0.28f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_BedCottage");
        }

        private static Mesh CreateGloryMonument()
        {
            var b = new MeshBuilder();
            b.SetColor(new Color(0.54f, 0.54f, 0.58f));
            b.AddTaperedBox(new Vector3(0f, 0.18f, 0f), new Vector3(1.75f, 0.36f, 1.75f), 0.85f, 0.85f);
            b.SetColor(new Color(0.76f, 0.68f, 0.54f));
            b.AddTaperedBox(new Vector3(0f, 0.52f, 0f), new Vector3(1.32f, 0.34f, 1.32f), 0.82f, 0.82f);
            b.SetColor(new Color(0.92f, 0.76f, 0.28f));
            b.AddCylinder(new Vector3(0f, 1.32f, 0f), 0.42f, 0.28f, 1.28f, 6, Vector3.zero);
            b.SetColor(new Color(1.0f, 0.90f, 0.42f));
            b.AddOctahedron(new Vector3(0f, 2.36f, 0f), new Vector3(0.44f, 0.56f, 0.44f), new Vector3(0f, 45f, 0f));
            return b.ToFlatShadedMesh("Mesh_GloryMonument");
        }

        private static Mesh CreateShippingBin()
        {
            var b = new MeshBuilder();
            // Warm cedar shipping crate + darker hinged lid + brass clasp
            b.SetColor(new Color(0.66f, 0.44f, 0.23f));
            b.AddTaperedBox(new Vector3(0f, 0.36f, 0f), new Vector3(1.55f, 0.72f, 1.15f), 1.08f, 1.08f);
            b.SetColor(new Color(0.48f, 0.30f, 0.16f));
            b.AddTaperedBox(new Vector3(0f, 0.80f, 0f), new Vector3(1.66f, 0.16f, 1.24f), 0.90f, 0.90f, new Vector3(-6f, 0f, 0f));
            b.SetColor(new Color(0.94f, 0.76f, 0.26f));
            b.AddBox(new Vector3(0f, 0.40f, 0.58f), new Vector3(0.32f, 0.22f, 0.08f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_ShippingBin");
        }

        private static Mesh CreateFarmShopStand()
        {
            var b = new MeshBuilder();
            // Warm oak counter + timber frame posts
            b.SetColor(new Color(0.62f, 0.40f, 0.22f));
            b.AddBox(new Vector3(0f, 0.45f, 0f), new Vector3(1.90f, 0.90f, 1.05f), Vector3.zero);
            b.SetColor(new Color(0.46f, 0.28f, 0.15f));
            b.AddBox(new Vector3(-0.84f, 1.35f, -0.40f), new Vector3(0.14f, 1.80f, 0.14f), Vector3.zero);
            b.AddBox(new Vector3(0.84f, 1.35f, -0.40f), new Vector3(0.14f, 1.80f, 0.14f), Vector3.zero);
            // Striped red-and-cream cozy market canopy (5 alternating slats)
            for (int s = -2; s <= 2; s++)
            {
                b.SetColor((s & 1) == 0 ? new Color(0.86f, 0.28f, 0.24f) : new Color(0.98f, 0.94f, 0.84f));
                b.AddTaperedBox(new Vector3(s * 0.44f, 2.25f, 0.10f), new Vector3(0.45f, 0.36f, 1.35f), 0.92f, 0.72f, new Vector3(12f, 0f, 0f));
            }
            // Produce display on counter (apples, pumpkins, seed sacks)
            b.SetColor(new Color(0.92f, 0.26f, 0.22f));
            b.AddOctahedron(new Vector3(-0.48f, 0.98f, 0.15f), new Vector3(0.16f, 0.12f, 0.16f), Vector3.zero);
            b.SetColor(new Color(0.94f, 0.56f, 0.14f));
            b.AddOctahedron(new Vector3( 0.00f, 1.00f, 0.15f), new Vector3(0.18f, 0.14f, 0.18f), Vector3.zero);
            b.SetColor(new Color(0.32f, 0.74f, 0.30f));
            b.AddOctahedron(new Vector3( 0.48f, 0.98f, 0.15f), new Vector3(0.17f, 0.13f, 0.17f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_FarmShopStand");
        }

        private static Mesh CreateOrderBoard()
        {
            var b = new MeshBuilder();
            b.SetColor(new Color(0.46f, 0.29f, 0.16f));
            b.AddBox(new Vector3(-0.58f, 0.92f, 0f), new Vector3(0.16f, 1.84f, 0.16f), Vector3.zero);
            b.AddBox(new Vector3(0.58f, 0.92f, 0f), new Vector3(0.16f, 1.84f, 0.16f), Vector3.zero);
            b.SetColor(new Color(0.64f, 0.45f, 0.26f));
            b.AddBox(new Vector3(0f, 1.25f, 0f), new Vector3(1.36f, 0.92f, 0.12f), Vector3.zero);
            // Cream parchment flyers
            b.SetColor(new Color(0.96f, 0.91f, 0.76f));
            b.AddBox(new Vector3(-0.34f, 1.32f, 0.08f), new Vector3(0.28f, 0.36f, 0.03f), new Vector3(0f, 0f, 4f));
            b.AddBox(new Vector3(0.04f, 1.24f, 0.08f), new Vector3(0.28f, 0.36f, 0.03f), new Vector3(0f, 0f, -3f));
            b.AddBox(new Vector3(0.38f, 1.30f, 0.08f), new Vector3(0.26f, 0.34f, 0.03f), Vector3.zero);
            // Terracotta pitched roof
            b.SetColor(new Color(0.70f, 0.35f, 0.22f));
            b.AddTaperedBox(new Vector3(0f, 1.85f, 0f), new Vector3(1.60f, 0.24f, 0.45f), 0.65f, 0.65f);
            return b.ToFlatShadedMesh("Mesh_OrderBoard");
        }

        private static Mesh CreateCropStrawberry()
        {
            var b = new MeshBuilder();
            b.SetColor(new Color(0.22f, 0.66f, 0.28f));
            b.AddOctahedron(new Vector3(0f, 0.18f, 0f), new Vector3(0.42f, 0.20f, 0.42f), Vector3.zero);
            b.SetColor(new Color(0.94f, 0.24f, 0.32f));
            b.AddOctahedron(new Vector3(-0.20f, 0.28f, 0.16f), new Vector3(0.14f, 0.16f, 0.14f), Vector3.zero);
            b.AddOctahedron(new Vector3(0.22f, 0.26f, -0.14f), new Vector3(0.14f, 0.16f, 0.14f), Vector3.zero);
            b.AddOctahedron(new Vector3(0.08f, 0.32f, 0.20f), new Vector3(0.15f, 0.18f, 0.15f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Crop_Strawberry");
        }

        private static Mesh CreateCropCarrot()
        {
            var b = new MeshBuilder();
            b.SetColor(new Color(0.95f, 0.52f, 0.14f));
            b.AddCylinder(new Vector3(0f, 0.16f, 0f), 0.06f, 0.22f, 0.26f, 6, Vector3.zero);
            b.SetColor(new Color(0.26f, 0.74f, 0.30f));
            b.AddCylinder(new Vector3(-0.10f, 0.42f, 0.05f), 0.05f, 0.16f, 0.36f, 5, new Vector3(14f, 0f, 12f));
            b.AddCylinder(new Vector3(0.10f, 0.44f, -0.05f), 0.05f, 0.16f, 0.38f, 5, new Vector3(-12f, 0f, -14f));
            b.AddCylinder(new Vector3(0f, 0.48f, 0f), 0.05f, 0.14f, 0.42f, 5, Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Crop_Carrot");
        }

        private static Mesh CreateCropPumpkin()
        {
            var b = new MeshBuilder();
            b.SetColor(new Color(0.94f, 0.48f, 0.10f));
            b.AddOctahedron(new Vector3(0f, 0.28f, 0f), new Vector3(0.46f, 0.32f, 0.46f), Vector3.zero);
            b.AddOctahedron(new Vector3(0f, 0.28f, 0f), new Vector3(0.46f, 0.32f, 0.46f), new Vector3(0f, 45f, 0f));
            b.SetColor(new Color(0.26f, 0.58f, 0.22f));
            b.AddCylinder(new Vector3(0f, 0.62f, 0f), 0.08f, 0.04f, 0.22f, 5, new Vector3(10f, 0f, 8f));
            return b.ToFlatShadedMesh("Mesh_Crop_Pumpkin");
        }

        private static Mesh CreateCropSunflower()
        {
            var b = new MeshBuilder();
            b.SetColor(new Color(0.26f, 0.66f, 0.26f));
            b.AddCylinder(new Vector3(0f, 0.45f, 0f), 0.07f, 0.05f, 0.90f, 5, Vector3.zero);
            b.SetColor(new Color(1.0f, 0.84f, 0.16f));
            b.AddCylinder(new Vector3(0f, 0.92f, 0.08f), 0.38f, 0.34f, 0.10f, 8, new Vector3(72f, 0f, 0f));
            b.SetColor(new Color(0.42f, 0.24f, 0.12f));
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
            b.SetColor(new Color(0.22f, 0.62f, 0.28f));
            b.AddOctahedron(new Vector3(0f, 0.28f, 0f), new Vector3(0.45f, 0.30f, 0.45f), Vector3.zero);
            b.SetColor(new Color(0.28f, 0.52f, 0.96f));
            b.AddOctahedron(new Vector3(-0.22f, 0.42f, 0.14f), new Vector3(0.12f, 0.12f, 0.12f), Vector3.zero);
            b.AddOctahedron(new Vector3(0.20f, 0.44f, -0.14f), new Vector3(0.12f, 0.12f, 0.12f), Vector3.zero);
            b.AddOctahedron(new Vector3(0.04f, 0.50f, 0.20f), new Vector3(0.11f, 0.11f, 0.11f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Crop_Blueberry");
        }

        private static Mesh CreateCropJadeGrape()
        {
            var b = new MeshBuilder();
            b.SetColor(new Color(0.48f, 0.30f, 0.16f));
            b.AddBox(new Vector3(-0.36f, 0.45f, 0f), new Vector3(0.09f, 0.90f, 0.09f), Vector3.zero);
            b.AddBox(new Vector3(0.36f, 0.45f, 0f), new Vector3(0.09f, 0.90f, 0.09f), Vector3.zero);
            b.AddBox(new Vector3(0f, 0.86f, 0f), new Vector3(0.84f, 0.09f, 0.12f), Vector3.zero);
            b.SetColor(new Color(0.34f, 0.88f, 0.56f));
            b.AddOctahedron(new Vector3(-0.14f, 0.62f, 0.10f), new Vector3(0.14f, 0.24f, 0.14f), Vector3.zero);
            b.AddOctahedron(new Vector3(0.16f, 0.58f, -0.08f), new Vector3(0.14f, 0.24f, 0.14f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Crop_JadeGrape");
        }

        private static Mesh CreateCropCrystalLotus()
        {
            var b = new MeshBuilder();
            b.SetColor(new Color(0.22f, 0.68f, 0.38f));
            b.AddCylinder(new Vector3(0f, 0.08f, 0f), 0.48f, 0.50f, 0.08f, 7, Vector3.zero);
            b.SetColor(new Color(0.56f, 0.90f, 1.0f));
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad;
                b.AddCylinder(new Vector3(Mathf.Cos(a) * 0.22f, 0.28f, Mathf.Sin(a) * 0.22f), 0.16f, 0.03f, 0.42f, 4, new Vector3(Mathf.Sin(a) * 26f, 0f, -Mathf.Cos(a) * 26f));
            }
            b.SetColor(new Color(1.0f, 0.86f, 0.42f));
            b.AddOctahedron(new Vector3(0f, 0.42f, 0f), new Vector3(0.16f, 0.24f, 0.16f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Crop_CrystalLotus");
        }

        private static Mesh CreateCropMoonOrb()
        {
            var b = new MeshBuilder();
            b.SetColor(new Color(0.28f, 0.52f, 0.62f));
            b.AddCylinder(new Vector3(0f, 0.30f, 0f), 0.12f, 0.07f, 0.58f, 6, Vector3.zero);
            b.SetColor(new Color(0.80f, 0.68f, 1.0f));
            b.AddOctahedron(new Vector3(0f, 0.78f, 0f), new Vector3(0.32f, 0.34f, 0.32f), new Vector3(0f, 25f, 0f));
            b.SetColor(new Color(0.96f, 0.88f, 0.52f));
            b.AddBox(new Vector3(0f, 0.78f, 0f), new Vector3(0.86f, 0.05f, 0.86f), new Vector3(18f, 35f, -15f));
            return b.ToFlatShadedMesh("Mesh_Crop_MoonOrb");
        }

        private static Mesh CreateCropPhoenixBlossom()
        {
            var b = new MeshBuilder();
            b.SetColor(new Color(0.32f, 0.56f, 0.26f));
            b.AddCylinder(new Vector3(0f, 0.32f, 0f), 0.14f, 0.08f, 0.64f, 6, Vector3.zero);
            b.SetColor(new Color(1.0f, 0.40f, 0.14f));
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90f + 45f) * Mathf.Deg2Rad;
                b.AddCylinder(new Vector3(Mathf.Cos(a) * 0.24f, 0.72f, Mathf.Sin(a) * 0.24f), 0.18f, 0.02f, 0.56f, 4, new Vector3(Mathf.Sin(a) * 35f, 0f, -Mathf.Cos(a) * 35f));
            }
            b.SetColor(new Color(1.0f, 0.84f, 0.24f));
            b.AddOctahedron(new Vector3(0f, 0.82f, 0f), new Vector3(0.20f, 0.30f, 0.20f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Crop_PhoenixBlossom");
        }

        private static Mesh CreateCropCrystalFruit()
        {
            var b = new MeshBuilder();
            b.SetColor(new Color(0.38f, 0.26f, 0.18f));
            b.AddCylinder(new Vector3(0f, 0.42f, 0f), 0.18f, 0.12f, 0.84f, 6, Vector3.zero);
            b.SetColor(new Color(0.28f, 0.96f, 0.86f));
            b.AddOctahedron(new Vector3(-0.24f, 0.78f, 0.16f), new Vector3(0.22f, 0.32f, 0.22f), new Vector3(15f, 0f, 20f));
            b.AddOctahedron(new Vector3(0.24f, 0.84f, -0.14f), new Vector3(0.22f, 0.34f, 0.22f), new Vector3(-12f, 30f, -18f));
            b.SetColor(new Color(0.62f, 1.0f, 0.94f));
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
            // Cork grip at y=0, brass reel, tapered bamboo rod, dark eyelets, and bobber lure at tip
            b.SetColor(new Color(0.68f, 0.48f, 0.28f));
            b.AddCylinder(new Vector3(0f, 0.12f, 0f), 0.032f, 0.028f, 0.26f, 6, Vector3.zero);
            b.SetColor(new Color(0.86f, 0.68f, 0.26f));
            b.AddBox(new Vector3(0f, 0.26f, 0.045f), new Vector3(0.055f, 0.075f, 0.075f), Vector3.zero);
            b.SetColor(new Color(0.56f, 0.42f, 0.22f));
            b.AddCylinder(new Vector3(0f, 0.76f, 0.03f), 0.024f, 0.008f, 1.04f, 6, new Vector3(4f, 0f, 0f));
            b.SetColor(new Color(0.22f, 0.24f, 0.28f));
            b.AddBox(new Vector3(0f, 0.62f, 0.035f), new Vector3(0.025f, 0.025f, 0.04f), Vector3.zero);
            b.AddBox(new Vector3(0f, 0.96f, 0.050f), new Vector3(0.022f, 0.022f, 0.035f), Vector3.zero);
            b.SetColor(new Color(0.75f, 0.78f, 0.84f));
            b.AddOctahedron(new Vector3(0f, 1.26f, 0.06f), new Vector3(0.024f, 0.026f, 0.024f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_FishingRod");
        }

        private static Mesh CreateFishingBobber()
        {
            var b = new MeshBuilder();
            b.SetColor(new Color(0.94f, 0.24f, 0.24f));
            b.AddOctahedron(Vector3.zero, new Vector3(0.10f, 0.13f, 0.10f), Vector3.zero);
            b.SetColor(new Color(0.98f, 0.98f, 0.98f));
            b.AddCylinder(new Vector3(0f, 0.16f, 0f), 0.02f, 0.015f, 0.14f, 5, Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_FishingBobber");
        }

        private static Mesh CreateAquariumBasin()
        {
            var b = new MeshBuilder();
            // Warm carved stone rim + mossy corner pillars
            b.SetColor(new Color(0.58f, 0.56f, 0.52f));
            b.AddBox(new Vector3(0f, 0.10f, -1.85f), new Vector3(4.3f, 0.36f, 0.34f), Vector3.zero);
            b.AddBox(new Vector3(0f, 0.10f,  1.85f), new Vector3(4.3f, 0.36f, 0.34f), Vector3.zero);
            b.AddBox(new Vector3(-2.0f, 0.10f, 0f), new Vector3(0.34f, 0.36f, 3.4f), Vector3.zero);
            b.AddBox(new Vector3( 2.0f, 0.10f, 0f), new Vector3(0.34f, 0.36f, 3.4f), Vector3.zero);
            b.SetColor(new Color(0.46f, 0.48f, 0.44f));
            b.AddCylinder(new Vector3(-1.95f, 0.42f, -1.85f), 0.16f, 0.13f, 0.65f, 6, Vector3.zero);
            b.AddCylinder(new Vector3( 1.95f, 0.42f, -1.85f), 0.16f, 0.13f, 0.65f, 6, Vector3.zero);
            b.AddCylinder(new Vector3(-1.95f, 0.42f,  1.85f), 0.16f, 0.13f, 0.65f, 6, Vector3.zero);
            b.AddCylinder(new Vector3( 1.95f, 0.42f,  1.85f), 0.16f, 0.13f, 0.65f, 6, Vector3.zero);
            b.SetColor(new Color(1.0f, 0.86f, 0.44f));
            b.AddOctahedron(new Vector3(-1.95f, 0.82f, -1.85f), new Vector3(0.11f, 0.11f, 0.11f), Vector3.zero);
            b.AddOctahedron(new Vector3( 1.95f, 0.82f, -1.85f), new Vector3(0.11f, 0.11f, 0.11f), Vector3.zero);
            b.AddOctahedron(new Vector3(-1.95f, 0.82f,  1.85f), new Vector3(0.11f, 0.11f, 0.11f), Vector3.zero);
            b.AddOctahedron(new Vector3( 1.95f, 0.82f,  1.85f), new Vector3(0.11f, 0.11f, 0.11f), Vector3.zero);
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
            // Wrought iron tripod legs & cauldron bowl + glowing emerald potion core
            b.SetColor(new Color(0.26f, 0.24f, 0.24f));
            b.AddCylinder(new Vector3(-0.34f, 0.16f, -0.24f), 0.06f, 0.04f, 0.34f, 6, new Vector3(12f, 0f, -12f));
            b.AddCylinder(new Vector3(0.34f, 0.16f, -0.24f), 0.06f, 0.04f, 0.34f, 6, new Vector3(12f, 0f, 12f));
            b.AddCylinder(new Vector3(0f, 0.16f, 0.36f), 0.06f, 0.04f, 0.34f, 6, new Vector3(-14f, 0f, 0f));
            b.SetColor(new Color(0.20f, 0.22f, 0.26f));
            b.AddCylinder(new Vector3(0f, 0.54f, 0f), 0.42f, 0.52f, 0.52f, 8, Vector3.zero);
            b.AddCylinder(new Vector3(0f, 0.84f, 0f), 0.54f, 0.48f, 0.12f, 8, Vector3.zero);
            b.AddBox(new Vector3(-0.56f, 0.68f, 0f), new Vector3(0.14f, 0.08f, 0.18f), Vector3.zero);
            b.AddBox(new Vector3(0.56f, 0.68f, 0f), new Vector3(0.14f, 0.08f, 0.18f), Vector3.zero);
            b.SetColor(new Color(0.22f, 0.92f, 0.64f));
            b.AddOctahedron(new Vector3(0f, 0.94f, 0f), new Vector3(0.28f, 0.10f, 0.28f), Vector3.zero);
            b.SetColor(new Color(0.76f, 0.48f, 0.98f));
            b.AddOctahedron(new Vector3(0.46f, 0.20f, 0.32f), new Vector3(0.10f, 0.16f, 0.10f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_AlchemyCauldron");
        }

        private static Mesh CreateValleyBackdrop()
        {
            var b = new MeshBuilder();
            const int angularSegs = 64;
            const int radialRings = 5;
            float[] radii = { 34f, 44f, 56f, 70f, 86f };
            float[] baseHeights = { -0.18f, 2.1f, 6.8f, 10.6f, 3.8f };

            var pts = new Vector3[radialRings, angularSegs];
            var cols = new Color[radialRings, angularSegs];

            for (int r = 0; r < radialRings; r++)
            {
                for (int a = 0; a < angularSegs; a++)
                {
                    float theta = (a / (float)angularSegs) * Mathf.PI * 2f;
                    float cos = Mathf.Cos(theta);
                    float sin = Mathf.Sin(theta);

                    // Leave South arrival approach (-Z, theta ~ -pi/2) gentler for vista clarity
                    float southOpen = Mathf.Clamp01(1f - Mathf.Max(0f, -sin - 0.65f) * 1.8f);
                    // Raise NE Quarry ridge slightly for rocky cliff silhouettes
                    float quarryBoost = Mathf.Clamp01((cos * 0.8f + sin * 0.6f)) * 3.2f;

                    float undulate =
                        Mathf.Sin(theta * 3f + r * 0.7f) * 1.8f +
                        Mathf.Cos(theta * 5f - r * 0.4f) * 1.15f +
                        Mathf.Sin(theta * 9f + 0.8f) * 0.55f;

                    float h = baseHeights[r];
                    if (r > 0)
                    {
                        h = (baseHeights[r] + undulate * (r == 4 ? 0.55f : 1f) + quarryBoost * (r >= 2 ? 1f : 0.4f))
                            * Mathf.Lerp(0.45f, 1.0f, southOpen);
                        h = Mathf.Max(0.35f, h);
                    }

                    pts[r, a] = new Vector3(cos * radii[r], h, sin * radii[r]);

                    Color meadowBase = new Color(0.28f, 0.56f, 0.25f);
                    Color hillMid = new Color(0.24f, 0.50f, 0.24f);
                    Color crestSunlit = new Color(0.34f, 0.62f, 0.29f);
                    Color rockyCrest = new Color(0.50f, 0.48f, 0.45f);

                    Color c = r == 0 ? meadowBase : Color.Lerp(hillMid, crestSunlit, Mathf.Clamp01((h - 2f) / 9f));
                    if (r >= 2 && cos > 0.35f && sin > 0.05f && h > 6.5f)
                    {
                        c = Color.Lerp(c, rockyCrest, 0.68f);
                    }
                    cols[r, a] = c;
                }
            }

            for (int r = 0; r < radialRings - 1; r++)
            {
                for (int a = 0; a < angularSegs; a++)
                {
                    int next = (a + 1) % angularSegs;
                    b.SetColor(cols[r, a]);
                    b.AddTri(pts[r, a], pts[r, next], pts[r + 1, next]);
                    b.SetColor(cols[r + 1, next]);
                    b.AddTri(pts[r, a], pts[r + 1, next], pts[r + 1, a]);
                }
            }

            return b.ToFlatShadedMesh("Mesh_ValleyBackdrop");
        }

        private static Mesh CreateValleyTreeCluster()
        {
            var b = new MeshBuilder();
            AddPineAt(b, new Vector3(0f, 0f, 0f), 1.35f, 0f);
            AddPineAt(b, new Vector3(-1.45f, 0f, 0.85f), 1.05f, 25f);
            AddPineAt(b, new Vector3(1.35f, 0f, 0.70f), 1.15f, -18f);
            AddPineAt(b, new Vector3(0.25f, 0f, -1.35f), 0.92f, 42f);
            return b.ToFlatShadedMesh("Mesh_ValleyTreeCluster");
        }

        private static void AddPineAt(MeshBuilder b, Vector3 offset, float scale, float yawDeg)
        {
            Quaternion rot = Quaternion.Euler(0f, yawDeg, 0f);
            b.SetColor(new Color(0.42f, 0.26f, 0.15f));
            b.AddCylinder(offset + new Vector3(0f, 0.85f * scale, 0f), 0.24f * scale, 0.14f * scale, 1.7f * scale, 6, new Vector3(0f, yawDeg, 0f));

            b.SetColor(new Color(0.15f, 0.42f, 0.22f));
            b.AddCylinder(offset + rot * new Vector3(0f, 1.95f * scale, 0f), 1.28f * scale, 0.22f * scale, 1.45f * scale, 6, new Vector3(0f, yawDeg, 0f));

            b.SetColor(new Color(0.21f, 0.54f, 0.27f));
            b.AddCylinder(offset + rot * new Vector3(0f, 2.85f * scale, 0f), 1.00f * scale, 0.18f * scale, 1.25f * scale, 6, new Vector3(0f, yawDeg + 28f, 0f));

            b.SetColor(new Color(0.29f, 0.65f, 0.33f));
            b.AddCylinder(offset + rot * new Vector3(0f, 3.65f * scale, 0f), 0.66f * scale, 0.03f * scale, 1.05f * scale, 6, new Vector3(0f, yawDeg + 14f, 0f));
        }

        private static Mesh CreatePondBasin()
        {
            var b = new MeshBuilder();
            // Warm sandy pond floor sitting just below the animated AF/CozyWater surface
            b.SetColor(new Color(0.62f, 0.55f, 0.38f));
            b.AddCylinder(new Vector3(0f, -0.14f, 0f), 4.85f, 4.45f, 0.12f, 16, Vector3.zero);

            // Organic cobblestone & mossy boulder border around the pond rim (avoiding +X Pier entrance)
            const int stones = 18;
            for (int i = 0; i < stones; i++)
            {
                float t = (i / (float)stones) * Mathf.PI * 2f;
                float cos = Mathf.Cos(t);
                float sin = Mathf.Sin(t);
                // Keep East pier opening clear
                if (cos > 0.62f && Mathf.Abs(sin) < 0.58f) continue;

                float rx = 4.45f + (i % 3) * 0.22f;
                float rz = 5.85f + ((i + 1) % 3) * 0.24f;
                Vector3 pos = new Vector3(cos * rx, 0.08f + (i % 2) * 0.05f, sin * rz);
                float s = 0.55f + (i % 4) * 0.14f;
                b.SetColor(i % 3 == 0 ? new Color(0.56f, 0.55f, 0.52f) : (i % 3 == 1 ? new Color(0.48f, 0.50f, 0.45f) : new Color(0.62f, 0.58f, 0.50f)));
                b.AddOctahedron(pos, new Vector3(0.68f * s, 0.34f * s, 0.56f * s), new Vector3(8f * (i % 3), i * 37f, -6f));
            }
            return b.ToFlatShadedMesh("Mesh_PondBasin");
        }

        private static Mesh CreatePondWaterSurface()
        {
            var b = new MeshBuilder();
            const int angularSegs = 24;
            const int radialRings = 4;
            const float radiusX = 4.35f;
            const float radiusZ = 5.75f;

            var ringPts = new Vector3[radialRings + 1, angularSegs];
            var ringUvs = new Vector2[radialRings + 1, angularSegs];

            for (int r = 0; r <= radialRings; r++)
            {
                float rNorm = r / (float)radialRings;
                for (int a = 0; a < angularSegs; a++)
                {
                    float theta = (a / (float)angularSegs) * Mathf.PI * 2f;
                    float cos = Mathf.Cos(theta);
                    float sin = Mathf.Sin(theta);
                    float organic = 1f + 0.06f * Mathf.Sin(theta * 3f + 0.5f) + 0.04f * Mathf.Cos(theta * 5f);
                    float rx = radiusX * rNorm * organic;
                    float rz = radiusZ * rNorm * organic;
                    ringPts[r, a] = new Vector3(cos * rx, 0f, sin * rz);
                    ringUvs[r, a] = new Vector2(0.5f + 0.5f * rNorm * cos, 0.5f + 0.5f * rNorm * sin);
                }
            }

            b.SetColor(Color.white);
            Vector3 centerPos = Vector3.zero;
            Vector2 centerUv = new Vector2(0.5f, 0.5f);
            for (int a = 0; a < angularSegs; a++)
            {
                int next = (a + 1) % angularSegs;
                b.AddTriWithUv(centerPos, ringPts[1, next], ringPts[1, a], centerUv, ringUvs[1, next], ringUvs[1, a]);
            }

            for (int r = 1; r < radialRings; r++)
            {
                for (int a = 0; a < angularSegs; a++)
                {
                    int next = (a + 1) % angularSegs;
                    b.AddTriWithUv(ringPts[r, a], ringPts[r, next], ringPts[r + 1, next], ringUvs[r, a], ringUvs[r, next], ringUvs[r + 1, next]);
                    b.AddTriWithUv(ringPts[r, a], ringPts[r + 1, next], ringPts[r + 1, a], ringUvs[r, a], ringUvs[r + 1, next], ringUvs[r + 1, a]);
                }
            }

            return b.ToFlatShadedMesh("Mesh_PondWaterSurface");
        }

        private static Mesh CreatePondReeds()
        {
            var b = new MeshBuilder();
            // 5 swaying reed stalks + cattail tops
            Vector3[] stalks =
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(0.22f, 0f, 0.14f),
                new Vector3(-0.18f, 0f, 0.20f),
                new Vector3(0.10f, 0f, -0.22f),
                new Vector3(-0.24f, 0f, -0.10f)
            };
            for (int i = 0; i < stalks.Length; i++)
            {
                float h = 0.95f + (i % 3) * 0.22f;
                Vector3 tilt = new Vector3((i - 2) * 5f, i * 28f, (i % 2 == 0 ? 1f : -1f) * 7f);
                b.SetColor(new Color(0.26f, 0.62f, 0.28f));
                b.AddCylinder(stalks[i] + new Vector3(0f, h * 0.5f, 0f), 0.045f, 0.025f, h, 5, tilt);
                if (i < 3)
                {
                    b.SetColor(new Color(0.42f, 0.24f, 0.12f));
                    b.AddCylinder(stalks[i] + new Vector3(0f, h * 0.85f, 0f), 0.065f, 0.055f, 0.24f, 6, tilt);
                }
            }
            // Lily pad + tiny blossom nearby
            b.SetColor(new Color(0.24f, 0.66f, 0.30f));
            b.AddCylinder(new Vector3(0.55f, 0.04f, 0.28f), 0.36f, 0.36f, 0.03f, 8, Vector3.zero);
            b.SetColor(new Color(0.98f, 0.68f, 0.78f));
            b.AddOctahedron(new Vector3(0.55f, 0.10f, 0.28f), new Vector3(0.11f, 0.08f, 0.11f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_PondReeds");
        }

        private static Mesh CreateQuarryCliff()
        {
            var b = new MeshBuilder();
            // Layered stone crags (warm granite + ochre highlights)
            b.SetColor(new Color(0.48f, 0.46f, 0.44f));
            b.AddTaperedBox(new Vector3(0f, 2.4f, 0f), new Vector3(5.6f, 4.8f, 3.8f), 0.65f, 0.62f, new Vector3(0f, 4f, 0f));
            b.SetColor(new Color(0.56f, 0.52f, 0.46f));
            b.AddTaperedBox(new Vector3(-3.2f, 1.85f, 0.55f), new Vector3(4.0f, 3.7f, 3.2f), 0.60f, 0.68f, new Vector3(0f, -14f, 3f));
            b.SetColor(new Color(0.44f, 0.42f, 0.41f));
            b.AddTaperedBox(new Vector3(3.1f, 2.10f, 0.45f), new Vector3(4.2f, 4.2f, 3.4f), 0.58f, 0.64f, new Vector3(0f, 16f, -4f));
            // Upper mossy cap
            b.SetColor(new Color(0.28f, 0.56f, 0.26f));
            b.AddTaperedBox(new Vector3(0f, 4.95f, 0f), new Vector3(3.8f, 0.55f, 2.5f), 0.72f, 0.72f);
            // Cozy timber mine beam frame in front of cliff
            b.SetColor(new Color(0.48f, 0.30f, 0.16f));
            b.AddBox(new Vector3(-1.35f, 1.25f, 2.05f), new Vector3(0.24f, 2.5f, 0.24f), new Vector3(0f, 0f, -6f));
            b.AddBox(new Vector3( 1.35f, 1.25f, 2.05f), new Vector3(0.24f, 2.5f, 0.24f), new Vector3(0f, 0f,  6f));
            b.AddBox(new Vector3( 0f,    2.45f, 2.05f), new Vector3(3.10f, 0.28f, 0.28f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_QuarryCliff");
        }

        private static Mesh CreatePathLantern()
        {
            var b = new MeshBuilder();
            // Stone base plinth
            b.SetColor(new Color(0.56f, 0.55f, 0.52f));
            b.AddTaperedBox(new Vector3(0f, 0.16f, 0f), new Vector3(0.42f, 0.32f, 0.42f), 0.76f, 0.76f);
            // Warm wooden post & cross arm
            b.SetColor(new Color(0.46f, 0.28f, 0.16f));
            b.AddCylinder(new Vector3(0f, 1.28f, 0f), 0.10f, 0.08f, 2.05f, 6, Vector3.zero);
            b.AddBox(new Vector3(0.20f, 2.26f, 0f), new Vector3(0.56f, 0.12f, 0.12f), Vector3.zero);
            b.AddBox(new Vector3(0.14f, 2.04f, 0f), new Vector3(0.30f, 0.08f, 0.08f), new Vector3(0f, 0f, 42f));
            // Iron chain & cozy lantern roof
            b.SetColor(new Color(0.22f, 0.22f, 0.26f));
            b.AddCylinder(new Vector3(0.36f, 2.18f, 0f), 0.025f, 0.025f, 0.16f, 5, Vector3.zero);
            b.AddCylinder(new Vector3(0.36f, 2.08f, 0f), 0.22f, 0.04f, 0.14f, 6, Vector3.zero);
            // Glowing cream lantern glass core
            b.SetColor(new Color(1.0f, 0.88f, 0.52f));
            b.AddBox(new Vector3(0.36f, 1.94f, 0f), new Vector3(0.22f, 0.24f, 0.22f), Vector3.zero);
            b.SetColor(new Color(0.22f, 0.22f, 0.26f));
            b.AddBox(new Vector3(0.36f, 1.80f, 0f), new Vector3(0.26f, 0.06f, 0.26f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_PathLantern");
        }

        private static Mesh CreateGateArchWood()
        {
            var b = new MeshBuilder();
            // Twin mossy stone pillar bases (clearance inner width = 4.6m for unobstructed road)
            b.SetColor(new Color(0.56f, 0.54f, 0.50f));
            b.AddTaperedBox(new Vector3(-2.60f, 0.35f, 0f), new Vector3(0.76f, 0.70f, 0.76f), 0.84f, 0.84f);
            b.AddTaperedBox(new Vector3( 2.60f, 0.35f, 0f), new Vector3(0.76f, 0.70f, 0.76f), 0.84f, 0.84f);
            // Timber posts
            b.SetColor(new Color(0.48f, 0.30f, 0.16f));
            b.AddBox(new Vector3(-2.60f, 1.95f, 0f), new Vector3(0.36f, 2.75f, 0.36f), Vector3.zero);
            b.AddBox(new Vector3( 2.60f, 1.95f, 0f), new Vector3(0.36f, 2.75f, 0.36f), Vector3.zero);
            // Crossbeam & pitched shingle roof cap
            b.AddBox(new Vector3(0f, 3.22f, 0f), new Vector3(6.10f, 0.32f, 0.42f), Vector3.zero);
            b.SetColor(new Color(0.68f, 0.32f, 0.20f));
            b.AddTaperedBox(new Vector3(0f, 3.62f, 0f), new Vector3(6.40f, 0.52f, 1.10f), 0.90f, 0.30f);
            // Cozy vine / flower garland accents
            b.SetColor(new Color(0.24f, 0.64f, 0.28f));
            b.AddOctahedron(new Vector3(-2.35f, 2.95f, 0.24f), new Vector3(0.28f, 0.24f, 0.20f), Vector3.zero);
            b.AddOctahedron(new Vector3( 2.35f, 2.95f, 0.24f), new Vector3(0.28f, 0.24f, 0.20f), Vector3.zero);
            b.SetColor(new Color(0.98f, 0.82f, 0.32f));
            b.AddOctahedron(new Vector3(-2.32f, 2.98f, 0.36f), new Vector3(0.11f, 0.11f, 0.11f), Vector3.zero);
            b.AddOctahedron(new Vector3( 2.32f, 2.98f, 0.36f), new Vector3(0.11f, 0.11f, 0.11f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_GateArchWood");
        }

        private static Mesh CreateWildflowerClump()
        {
            var b = new MeshBuilder();
            b.SetColor(new Color(0.26f, 0.62f, 0.28f));
            b.AddBox(new Vector3(-0.14f, 0.16f,  0.06f), new Vector3(0.08f, 0.34f, 0.05f), new Vector3( 12f, 20f,  18f));
            b.AddBox(new Vector3( 0.12f, 0.18f, -0.05f), new Vector3(0.08f, 0.38f, 0.05f), new Vector3(-10f, 55f, -15f));
            b.AddBox(new Vector3( 0.02f, 0.15f,  0.14f), new Vector3(0.08f, 0.30f, 0.05f), new Vector3( 16f, -30f,  6f));
            // Cheerful blossoms (buttercup yellow, soft lavender, cream white)
            b.SetColor(new Color(0.98f, 0.84f, 0.26f));
            b.AddOctahedron(new Vector3(-0.18f, 0.34f, 0.09f), new Vector3(0.09f, 0.07f, 0.09f), Vector3.zero);
            b.SetColor(new Color(0.84f, 0.64f, 0.98f));
            b.AddOctahedron(new Vector3( 0.16f, 0.37f, -0.07f), new Vector3(0.08f, 0.07f, 0.08f), Vector3.zero);
            b.SetColor(new Color(1.0f, 0.96f, 0.88f));
            b.AddOctahedron(new Vector3( 0.03f, 0.31f,  0.18f), new Vector3(0.08f, 0.06f, 0.08f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_WildflowerClump");
        }

        private static Mesh CreateZoneSignpost()
        {
            var b = new MeshBuilder();
            b.SetColor(new Color(0.46f, 0.28f, 0.16f));
            b.AddCylinder(new Vector3(0f, 0.95f, 0f), 0.10f, 0.08f, 1.90f, 6, Vector3.zero);
            b.SetColor(new Color(0.70f, 0.50f, 0.30f));
            b.AddBox(new Vector3( 0.28f, 1.62f, 0f), new Vector3(0.78f, 0.22f, 0.08f), new Vector3(0f, -18f, 0f));
            b.AddBox(new Vector3(-0.26f, 1.32f, 0f), new Vector3(0.74f, 0.22f, 0.08f), new Vector3(0f,  16f, 0f));
            b.AddBox(new Vector3( 0.02f, 1.02f, 0.10f), new Vector3(0.68f, 0.20f, 0.08f), new Vector3(0f,  4f,  0f));
            return b.ToFlatShadedMesh("Mesh_ZoneSignpost");
        }

        private static Mesh CreateToolHoe()
        {
            var b = new MeshBuilder();
            // Compact chibi garden hand-hoe / trowel (grip at y=0, total height ~0.48m)
            b.SetColor(new Color(0.56f, 0.36f, 0.20f));
            b.AddCylinder(new Vector3(0f, 0.20f, 0f), 0.020f, 0.018f, 0.44f, 6, Vector3.zero);
            b.SetColor(new Color(0.30f, 0.32f, 0.36f));
            b.AddCylinder(new Vector3(0f, 0.40f, 0f), 0.028f, 0.028f, 0.05f, 6, Vector3.zero);
            b.SetColor(new Color(0.68f, 0.72f, 0.78f));
            b.AddTaperedBox(new Vector3(0f, 0.40f, 0.075f), new Vector3(0.095f, 0.032f, 0.145f), 0.82f, 0.88f, new Vector3(22f, 0f, 0f));
            return b.ToFlatShadedMesh("Mesh_Tool_Hoe");
        }

        private static Mesh CreateToolWateringCan()
        {
            var b = new MeshBuilder();
            // Top carry handle at y=0 so hand wraps grip cleanly; copper/sage body hangs below, spout aims +Z/+Y
            b.SetColor(new Color(0.76f, 0.56f, 0.26f));
            b.AddBox(new Vector3(0f, 0.00f, 0.00f), new Vector3(0.035f, 0.035f, 0.20f), Vector3.zero);
            b.AddBox(new Vector3(0f, -0.07f, -0.09f), new Vector3(0.03f, 0.14f, 0.03f), Vector3.zero);
            b.AddBox(new Vector3(0f, -0.07f,  0.09f), new Vector3(0.03f, 0.14f, 0.03f), Vector3.zero);
            // Main sage-teal can drum + brass band
            b.SetColor(new Color(0.28f, 0.68f, 0.62f));
            b.AddCylinder(new Vector3(0f, -0.22f, 0.01f), 0.14f, 0.13f, 0.24f, 8, Vector3.zero);
            b.SetColor(new Color(0.90f, 0.72f, 0.28f));
            b.AddCylinder(new Vector3(0f, -0.11f, 0.01f), 0.142f, 0.142f, 0.03f, 8, Vector3.zero);
            // Spout & rose sprinkler head pointing forward-up
            b.SetColor(new Color(0.28f, 0.68f, 0.62f));
            b.AddCylinder(new Vector3(0f, -0.18f, 0.22f), 0.042f, 0.025f, 0.26f, 6, new Vector3(58f, 0f, 0f));
            b.SetColor(new Color(0.92f, 0.74f, 0.28f));
            b.AddCylinder(new Vector3(0f, -0.10f, 0.34f), 0.055f, 0.032f, 0.05f, 7, new Vector3(58f, 0f, 0f));
            return b.ToFlatShadedMesh("Mesh_Tool_WateringCan");
        }

        private static Mesh CreateToolAxe()
        {
            var b = new MeshBuilder();
            // Hickory shaft (grip at y=0) + dark forged axe head + bright steel bevel facing +Z
            b.SetColor(new Color(0.54f, 0.35f, 0.19f));
            b.AddCylinder(new Vector3(0f, 0.31f, 0f), 0.027f, 0.024f, 0.72f, 6, Vector3.zero);
            b.SetColor(new Color(0.32f, 0.35f, 0.40f));
            b.AddBox(new Vector3(0f, 0.60f, 0.05f), new Vector3(0.06f, 0.14f, 0.15f), Vector3.zero);
            b.SetColor(new Color(0.76f, 0.80f, 0.86f));
            b.AddTaperedBox(new Vector3(0f, 0.60f, 0.16f), new Vector3(0.04f, 0.20f, 0.12f), 0.35f, 0.90f, Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_Tool_Axe");
        }

        private static Mesh CreateToolPickaxe()
        {
            var b = new MeshBuilder();
            // Hickory shaft (grip at y=0) + iron collar + twin curved steel pick points along +-Z
            b.SetColor(new Color(0.54f, 0.35f, 0.19f));
            b.AddCylinder(new Vector3(0f, 0.33f, 0f), 0.027f, 0.025f, 0.76f, 6, Vector3.zero);
            b.SetColor(new Color(0.30f, 0.32f, 0.36f));
            b.AddBox(new Vector3(0f, 0.64f, 0f), new Vector3(0.075f, 0.10f, 0.12f), Vector3.zero);
            b.SetColor(new Color(0.68f, 0.73f, 0.80f));
            b.AddCylinder(new Vector3(0f, 0.62f, 0.16f), 0.042f, 0.008f, 0.24f, 5, new Vector3(76f, 0f, 0f));
            b.AddCylinder(new Vector3(0f, 0.62f, -0.16f), 0.042f, 0.008f, 0.24f, 5, new Vector3(-76f, 0f, 0f));
            return b.ToFlatShadedMesh("Mesh_Tool_Pickaxe");
        }

        private static Mesh CreateBedCottageTier2()
        {
            var b = new MeshBuilder();
            // Tier 2: Cozy Farmhouse with stone plinth, timber walls, warm porch, pitched terracotta roof, stone chimney, glowing windows
            b.SetColor(new Color(0.50f, 0.50f, 0.53f));
            b.AddBox(new Vector3(0f, 0.18f, 0f), new Vector3(3.40f, 0.36f, 2.80f), Vector3.zero);
            b.AddBox(new Vector3(0f, 0.12f, 1.62f), new Vector3(1.60f, 0.24f, 0.56f), Vector3.zero);
            // Main cream timber-framed cabin body
            b.SetColor(new Color(0.92f, 0.86f, 0.74f));
            b.AddBox(new Vector3(0f, 1.18f, -0.05f), new Vector3(3.10f, 1.64f, 2.45f), Vector3.zero);
            // Exposed oak corner & ridge beams
            b.SetColor(new Color(0.45f, 0.29f, 0.17f));
            b.AddBox(new Vector3(-1.52f, 1.18f, 1.14f), new Vector3(0.16f, 1.68f, 0.16f), Vector3.zero);
            b.AddBox(new Vector3(1.52f, 1.18f, 1.14f), new Vector3(0.16f, 1.68f, 0.16f), Vector3.zero);
            b.AddBox(new Vector3(-1.52f, 1.18f, -1.24f), new Vector3(0.16f, 1.68f, 0.16f), Vector3.zero);
            b.AddBox(new Vector3(1.52f, 1.18f, -1.24f), new Vector3(0.16f, 1.68f, 0.16f), Vector3.zero);
            // Porch awning posts + oak front door
            b.AddBox(new Vector3(-0.68f, 0.92f, 1.66f), new Vector3(0.14f, 1.36f, 0.14f), Vector3.zero);
            b.AddBox(new Vector3(0.68f, 0.92f, 1.66f), new Vector3(0.14f, 1.36f, 0.14f), Vector3.zero);
            b.SetColor(new Color(0.56f, 0.34f, 0.18f));
            b.AddBox(new Vector3(0f, 0.95f, 1.19f), new Vector3(0.76f, 1.18f, 0.10f), Vector3.zero);
            // Pitched warm terracotta roof (two angled slabs + porch overhang)
            b.SetColor(new Color(0.76f, 0.34f, 0.24f));
            b.AddBox(new Vector3(-0.88f, 2.34f, -0.05f), new Vector3(2.05f, 0.18f, 2.86f), new Vector3(0f, 0f, 31f));
            b.AddBox(new Vector3(0.88f, 2.34f, -0.05f), new Vector3(2.05f, 0.18f, 2.86f), new Vector3(0f, 0f, -31f));
            b.AddBox(new Vector3(0f, 1.66f, 1.48f), new Vector3(1.78f, 0.14f, 0.88f), new Vector3(16f, 0f, 0f));
            // Stone chimney
            b.SetColor(new Color(0.56f, 0.54f, 0.55f));
            b.AddBox(new Vector3(0.95f, 2.65f, -0.68f), new Vector3(0.46f, 1.30f, 0.46f), Vector3.zero);
            // Warm lantern-lit side & front windows
            b.SetColor(new Color(0.98f, 0.84f, 0.42f));
            b.AddBox(new Vector3(-0.98f, 1.24f, 1.19f), new Vector3(0.50f, 0.50f, 0.08f), Vector3.zero);
            b.AddBox(new Vector3(0.98f, 1.24f, 1.19f), new Vector3(0.50f, 0.50f, 0.08f), Vector3.zero);
            b.AddBox(new Vector3(-1.57f, 1.24f, -0.05f), new Vector3(0.08f, 0.56f, 0.68f), Vector3.zero);
            b.AddBox(new Vector3(1.57f, 1.24f, -0.05f), new Vector3(0.08f, 0.56f, 0.68f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_BedCottage_Tier2");
        }

        private static Mesh CreateBedCottageTier3()
        {
            var b = new MeshBuilder();
            // Tier 3: Legendary Cozy Manor with twin wings, dormer turret, wrap-around deck & ornate golden trim
            b.SetColor(new Color(0.48f, 0.49f, 0.54f));
            b.AddBox(new Vector3(0f, 0.22f, 0f), new Vector3(4.50f, 0.44f, 3.30f), Vector3.zero);
            b.AddBox(new Vector3(0f, 0.14f, 1.92f), new Vector3(2.20f, 0.28f, 0.72f), Vector3.zero);
            // Central manor hall + side wings
            b.SetColor(new Color(0.95f, 0.90f, 0.80f));
            b.AddBox(new Vector3(0f, 1.48f, -0.10f), new Vector3(2.70f, 2.08f, 2.70f), Vector3.zero);
            b.AddBox(new Vector3(-1.55f, 1.16f, 0.05f), new Vector3(1.10f, 1.44f, 2.10f), Vector3.zero);
            b.AddBox(new Vector3(1.55f, 1.16f, 0.05f), new Vector3(1.10f, 1.44f, 2.10f), Vector3.zero);
            // Rich walnut timber framing & porch columns
            b.SetColor(new Color(0.42f, 0.26f, 0.15f));
            b.AddBox(new Vector3(-0.92f, 1.06f, 1.98f), new Vector3(0.16f, 1.56f, 0.16f), Vector3.zero);
            b.AddBox(new Vector3(0.92f, 1.06f, 1.98f), new Vector3(0.16f, 1.56f, 0.16f), Vector3.zero);
            b.AddBox(new Vector3(-1.32f, 1.48f, 1.24f), new Vector3(0.16f, 2.12f, 0.16f), Vector3.zero);
            b.AddBox(new Vector3(1.32f, 1.48f, 1.24f), new Vector3(0.16f, 2.12f, 0.16f), Vector3.zero);
            // Double oak arched-look doorway with brass crest
            b.SetColor(new Color(0.58f, 0.34f, 0.17f));
            b.AddBox(new Vector3(0f, 1.08f, 1.27f), new Vector3(0.98f, 1.32f, 0.12f), Vector3.zero);
            b.SetColor(new Color(0.95f, 0.78f, 0.28f));
            b.AddBox(new Vector3(0f, 1.90f, 1.32f), new Vector3(0.54f, 0.24f, 0.10f), Vector3.zero);
            // Royal slate-teal manor roof + side wing roofs + turret spire
            b.SetColor(new Color(0.24f, 0.42f, 0.56f));
            b.AddBox(new Vector3(-0.78f, 2.86f, -0.10f), new Vector3(1.88f, 0.20f, 3.05f), new Vector3(0f, 0f, 34f));
            b.AddBox(new Vector3(0.78f, 2.86f, -0.10f), new Vector3(1.88f, 0.20f, 3.05f), new Vector3(0f, 0f, -34f));
            b.AddBox(new Vector3(-1.58f, 2.04f, 0.05f), new Vector3(1.36f, 0.18f, 2.42f), new Vector3(0f, 0f, 22f));
            b.AddBox(new Vector3(1.58f, 2.04f, 0.05f), new Vector3(1.36f, 0.18f, 2.42f), new Vector3(0f, 0f, -22f));
            b.AddBox(new Vector3(0f, 1.90f, 1.72f), new Vector3(2.30f, 0.16f, 0.98f), new Vector3(14f, 0f, 0f));
            // Dormer bell turret + gold finial
            b.SetColor(new Color(0.95f, 0.90f, 0.80f));
            b.AddCylinder(new Vector3(0f, 3.22f, -0.10f), 0.48f, 0.44f, 0.80f, 6, Vector3.zero);
            b.SetColor(new Color(0.24f, 0.42f, 0.56f));
            b.AddCylinder(new Vector3(0f, 3.92f, -0.10f), 0.62f, 0.05f, 0.78f, 6, Vector3.zero);
            b.SetColor(new Color(0.98f, 0.80f, 0.24f));
            b.AddOctahedron(new Vector3(0f, 4.38f, -0.10f), new Vector3(0.11f, 0.16f, 0.11f), Vector3.zero);
            // Twin stone chimneys
            b.SetColor(new Color(0.54f, 0.53f, 0.57f));
            b.AddBox(new Vector3(-1.42f, 2.66f, -0.58f), new Vector3(0.44f, 1.32f, 0.44f), Vector3.zero);
            b.AddBox(new Vector3(1.42f, 2.66f, -0.58f), new Vector3(0.44f, 1.32f, 0.44f), Vector3.zero);
            // Glowing warm stained-glass manor windows
            b.SetColor(new Color(1.00f, 0.86f, 0.46f));
            b.AddBox(new Vector3(-0.84f, 1.54f, 1.27f), new Vector3(0.48f, 0.62f, 0.08f), Vector3.zero);
            b.AddBox(new Vector3(0.84f, 1.54f, 1.27f), new Vector3(0.48f, 0.62f, 0.08f), Vector3.zero);
            b.AddBox(new Vector3(-1.58f, 1.18f, 1.12f), new Vector3(0.56f, 0.56f, 0.08f), Vector3.zero);
            b.AddBox(new Vector3(1.58f, 1.18f, 1.12f), new Vector3(0.56f, 0.56f, 0.08f), Vector3.zero);
            b.AddBox(new Vector3(-2.12f, 1.18f, 0.05f), new Vector3(0.08f, 0.56f, 0.78f), Vector3.zero);
            b.AddBox(new Vector3(2.12f, 1.18f, 0.05f), new Vector3(0.08f, 0.56f, 0.78f), Vector3.zero);
            return b.ToFlatShadedMesh("Mesh_BedCottage_Tier3");
        }

        private sealed class MeshBuilder
        {
            private readonly List<Vector3> _verts = new List<Vector3>();
            private readonly List<int> _tris = new List<int>();
            private readonly List<Vector2> _uvs = new List<Vector2>();
            private readonly List<Color> _colors = new List<Color>();
            private Color _currentColor = Color.white;

            public void SetColor(Color color)
            {
                _currentColor = color;
            }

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

            public void AddTriWithUv(Vector3 a, Vector3 b, Vector3 c, Vector2 uvA, Vector2 uvB, Vector2 uvC)
            {
                int baseIdx = _verts.Count;
                _verts.Add(a);
                _verts.Add(b);
                _verts.Add(c);
                _tris.Add(baseIdx);
                _tris.Add(baseIdx + 1);
                _tris.Add(baseIdx + 2);
                _uvs.Add(uvA);
                _uvs.Add(uvB);
                _uvs.Add(uvC);
                _colors.Add(_currentColor);
                _colors.Add(_currentColor);
                _colors.Add(_currentColor);
            }

            public void AddTri(Vector3 a, Vector3 b, Vector3 c)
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
                _colors.Add(_currentColor);
                _colors.Add(_currentColor);
                _colors.Add(_currentColor);
            }

            public Mesh ToFlatShadedMesh(string meshName)
            {
                var mesh = new Mesh
                {
                    name = meshName
                };
                if (_verts.Count > 60000)
                {
                    mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                }
                mesh.SetVertices(_verts);
                mesh.SetTriangles(_tris, 0);
                mesh.SetUVs(0, _uvs);
                mesh.SetColors(_colors);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}

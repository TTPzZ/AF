using System;
using System.Collections.Generic;
using System.Linq;
using AF.Client.Combat;
using AF.Client.Homestead;
using AF.Client.Visuals;
using AF.Shared.Catalog;
using AF.Shared.Enums;
using AF.Shared.Math;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace AF.Client.Tests.EditMode
{
    public class Milestone2GridAndVisualTests
    {
        [Test]
        public void HomesteadSimulationModel_20x20Grid_PlaceMoveDemolish_CropGuard_AndSparsePlotIndex()
        {
            var ownerId = Guid.NewGuid();
            var model = new HomesteadSimulationModel(ownerId, "Builder");
            var now = new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

            Assert.AreEqual(20, HomesteadGridMath.GridWidth);
            Assert.AreEqual(20, HomesteadGridMath.GridHeight);
            Assert.AreEqual(20, model.State.GridWidth);
            Assert.AreEqual(20, model.State.GridHeight);

            // Starter layout: 6 FarmPlots (0..5) + CookingStation + Forge + Chest + Lantern = 10 structures
            Assert.AreEqual(10, model.Structures.Count);
            Assert.AreEqual(6, model.State.Plots.Count);

            // Out-of-bounds placement rejected
            Assert.IsFalse(model.PlaceStructure(HomesteadStructureType.Fence, -1, 0, 0, now, out _));
            Assert.IsFalse(model.PlaceStructure(HomesteadStructureType.Fence, 20, 19, 0, now, out _));

            // Occupied starter cell (7,8) rejected
            Assert.IsFalse(model.PlaceStructure(HomesteadStructureType.Fence, 7, 8, 0, now, out _));

            // Place Fence at (2,3) with 270deg rotation -> consumes 1 mat_wood (12 -> 11)
            Assert.IsTrue(model.PlaceStructure(HomesteadStructureType.Fence, 2, 3, 270, now, out var fence));
            Assert.IsNotNull(fence);
            Assert.AreEqual(270, fence.RotationDegrees);
            Assert.AreEqual(11, model.GetItemCount("mat_wood"));

            // Move Fence onto occupied cell fails; move to free cell (4,5) with 450deg -> normalizes to 90
            Assert.IsFalse(model.MoveStructure(fence.Id, 7, 8, 0, now));
            Assert.IsFalse(model.MoveStructure(fence.Id, 20, 0, 0, now));
            Assert.IsTrue(model.MoveStructure(fence.Id, 4, 5, 450, now));
            Assert.AreEqual(4, fence.GridX);
            Assert.AreEqual(5, fence.GridY);
            Assert.AreEqual(90, fence.RotationDegrees);

            // Crop-occupied FarmPlot cannot be demolished
            var plot2Struct = model.Structures.First(s => s.StructureType == HomesteadStructureType.FarmPlot && s.LinkedPlotIndex == 2);
            Assert.IsTrue(model.Plant(2, "seed_wheat", now));
            Assert.IsFalse(model.DemolishStructure(plot2Struct.Id, now), "Demolishing a FarmPlot with an active crop must fail.");

            // Empty FarmPlot #1 can be demolished -> 50% rounded-up refund (mat_wood 2->+1, mat_stone 1->+1)
            var plot1Struct = model.Structures.First(s => s.StructureType == HomesteadStructureType.FarmPlot && s.LinkedPlotIndex == 1);
            int woodBefore = model.GetItemCount("mat_wood");
            int stoneBefore = model.GetItemCount("mat_stone");
            Assert.IsTrue(model.DemolishStructure(plot1Struct.Id, now));
            Assert.AreEqual(woodBefore + 1, model.GetItemCount("mat_wood"));
            Assert.AreEqual(stoneBefore + 1, model.GetItemCount("mat_stone"));
            Assert.IsFalse(model.State.Plots.Any(p => p.PlotIndex == 1), "Linked PlotIndex 1 must be removed.");

            // Placing a new FarmPlot allocates smallest unused PlotIndex (1), yielding sparse non-contiguous reuse
            Assert.IsTrue(model.PlaceStructure(HomesteadStructureType.FarmPlot, 1, 1, 90, now, out var newPlotStruct));
            Assert.AreEqual(1, newPlotStruct.LinkedPlotIndex);
            Assert.IsTrue(model.State.Plots.Any(p => p.PlotIndex == 1));
        }

        [Test]
        public void LowPolyMeshFactory_AndGeneratedMeshAssets_AreValidFlatShadedMeshes()
        {
            var generated = LowPolyMeshFactory.BuildAllMeshes();
            Assert.GreaterOrEqual(generated.Count, 24);

            foreach (var kvp in generated)
            {
                string meshName = kvp.Key;
                Mesh runtimeMesh = kvp.Value;
                Assert.IsNotNull(runtimeMesh, $"Factory mesh '{meshName}' is null.");
                Assert.Greater(runtimeMesh.vertexCount, 0, $"Factory mesh '{meshName}' has no vertices.");
                Assert.Greater(runtimeMesh.triangles.Length, 0, $"Factory mesh '{meshName}' has no triangles.");
                Assert.AreEqual(runtimeMesh.triangles.Length, runtimeMesh.vertexCount,
                    $"Factory mesh '{meshName}' should use split flat-shaded vertices per triangle.");

                string assetPath = $"Assets/_Project/Meshes/{meshName}.asset";
                Mesh assetMesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
                Assert.IsNotNull(assetMesh, $"Generated mesh asset missing at '{assetPath}'.");
                Assert.Greater(assetMesh.vertexCount, 0);
                Assert.AreEqual(assetMesh.triangles.Length, assetMesh.vertexCount,
                    $"Saved mesh asset '{assetPath}' must preserve flat-shaded split vertices.");
            }
        }

        [Test]
        public void PlayerAndWorldPrefabs_HaveMixamoReadyHumanoidModelSlot_AndColliders()
        {
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/PlayerNetworkPrefab.prefab");
            Assert.IsNotNull(playerPrefab, "PlayerNetworkPrefab.prefab must exist.");

            var modelSlot = playerPrefab.transform.Find("ModelSlot");
            Assert.IsNotNull(modelSlot, "PlayerNetworkPrefab must have a ModelSlot child transform.");
            Assert.IsNull(modelSlot.GetComponent<Animator>(), "ModelSlot itself must NOT have an Animator component.");

            var rig = modelSlot.Find("ProceduralHeroRig");
            Assert.IsNotNull(rig, "ModelSlot must contain ProceduralHeroRig.");
            var animator = rig.GetComponent<Animator>();
            Assert.IsNotNull(animator, "ProceduralHeroRig must have an Animator component.");

            var expectedController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Project/Animations/HumanoidCombatController.controller");
            Assert.IsNotNull(expectedController, "HumanoidCombatController.controller must exist.");
            Assert.AreSame(expectedController, animator.runtimeAnimatorController);

            var controllerAsset = expectedController as AnimatorController;
            Assert.IsNotNull(controllerAsset);
            var paramNames = controllerAsset.parameters.Select(p => p.name).ToHashSet();
            Assert.IsTrue(paramNames.Contains("MoveSpeed"));
            Assert.IsTrue(paramNames.Contains("Attack"));
            Assert.IsTrue(paramNames.Contains("Parry"));
            Assert.IsTrue(paramNames.Contains("Dodge"));
            Assert.IsTrue(paramNames.Contains("IsDead"));

            // Instantiate temporarily and verify PlayerAnimationDriver enforces applyRootMotion == false
            var tempPlayer = UnityEngine.Object.Instantiate(playerPrefab);
            try
            {
                var animDriver = tempPlayer.GetComponent<PlayerAnimationDriver>();
                Assert.IsNotNull(animDriver);
                var instAnimator = tempPlayer.GetComponentInChildren<Animator>();
                Assert.IsNotNull(instAnimator);
                instAnimator.applyRootMotion = true;
                animDriver.ResolveAnimatorAndRig();
                Assert.IsFalse(instAnimator.applyRootMotion, "PlayerAnimationDriver must enforce applyRootMotion == false.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempPlayer);
            }

            var bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/BossNetworkPrefab.prefab");
            Assert.IsNotNull(bossPrefab);
            Assert.IsNotNull(bossPrefab.GetComponent<Collider>(), "BossNetworkPrefab must have a Collider.");

            var lootBagPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/LootBagNetworkPrefab.prefab");
            Assert.IsNotNull(lootBagPrefab);
            Assert.IsNotNull(lootBagPrefab.GetComponent<Collider>(), "LootBagNetworkPrefab must have a Collider.");
        }
    }
}

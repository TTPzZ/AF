using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.Homestead;
using AF.Client.Network;
using AF.Client.UI;
using AF.Shared.Catalog;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Localization;
using AF.Shared.Math;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace AF.Client.Tests.PlayMode
{
    public class Milestone2UiAndGameplayPlayModeTests
    {
        private readonly List<GameObject> _createdObjects = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            LocalizationManager.ResetToDefault();
            AudioSettingsManager.ResetToDefaults();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();

            DestroyIfExists("AFUIRoot");
            DestroyIfExists("EventSystem");
            DestroyIfExists("GameSessionState");
            DestroyIfExists("AFAudioSfxHost");

            var chips = UnityEngine.Object.FindObjectsByType<AF.Client.Visuals.LowPolyFractureChip>(FindObjectsSortMode.None);
            foreach (var chip in chips)
            {
                if (chip != null) UnityEngine.Object.DestroyImmediate(chip.gameObject);
            }

            LocalizationManager.ResetToDefault();
            AudioSettingsManager.ResetToDefaults();
            yield return null;
        }

        private static void DestroyIfExists(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) UnityEngine.Object.DestroyImmediate(go);
        }

        [UnityTest]
        public IEnumerator ZeroOnGui_DefaultVietnamese_RuntimeSwitchViEn_AndRpgMenuFeatures()
        {
            // 1. Verify ZERO OnGUI methods exist in AF.Client assembly
            var clientAsm = typeof(BackendTerminalUI).Assembly;
            foreach (var type in clientAsm.GetTypes())
            {
                var onGui = type.GetMethod("OnGUI", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                Assert.IsNull(onGui, $"IMGUI OnGUI method found on {type.FullName}; all UI must be UGUI + TMP.");
            }

            // 2. Verify Vietnamese is default
            LocalizationManager.ResetToDefault();
            Assert.AreEqual(GameLanguage.Vietnamese, LocalizationManager.CurrentLanguage);

            var session = GameSessionState.Instance;
            session.ClearAuth();
            session.SetProfile(new PlayerProfileDto
            {
                Id = Guid.NewGuid(),
                Username = "viet_hero",
                DisplayName = "AnhHungViet",
                Gold = 500,
                Professions = new List<ProfessionProgressDto>
                {
                    new ProfessionProgressDto { Profession = ProfessionType.Blacksmithing, Level = 1, Xp = 0 },
                    new ProfessionProgressDto { Profession = ProfessionType.CookingAlchemy, Level = 1, Xp = 0 }
                },
                Equipment = new List<EquipmentInstanceDto>
                {
                    new EquipmentInstanceDto
                    {
                        Id = Guid.NewGuid(),
                        ItemId = "equip_iron_blade",
                        QualityTier = QualityTier.Fine,
                        AttackBonus = 18,
                        DefenseBonus = 0,
                        Durability = 95,
                        MaxDurability = 100,
                        IsEquipped = false,
                        CrafterName = "ThoRenViet"
                    }
                }
            });

            var termGo = new GameObject("TerminalFacade");
            _createdObjects.Add(termGo);
            termGo.AddComponent<BackendTerminalUI>();
            yield return null;

            var uiRoot = GameObject.Find("AFUIRoot");
            Assert.IsNotNull(uiRoot, "BackendTerminalUI must self-bootstrap AFUIRoot.");
            Assert.IsNotNull(GameplayHudController.Instance);
            Assert.IsNotNull(RpgMenuController.Instance);
            Assert.IsNotNull(FishingMinigameUI.Instance);
            Assert.IsNotNull(HomesteadBuildBarUI.Instance);

            // 3. Verify all 7 RpgTabs exist and show Vietnamese labels initially
            var rpg = RpgMenuController.Instance;
            rpg.OpenTab(RpgTab.Inventory);
            yield return null;

            var allTabs = (RpgTab[])Enum.GetValues(typeof(RpgTab));
            Assert.AreEqual(7, allTabs.Length);
            foreach (var tab in allTabs)
            {
                var tabBtn = uiRoot.transform.Find($"RpgMenuModal/Window/TabBar/Tab_{tab}/Label")?.GetComponent<TextMeshProUGUI>();
                Assert.IsNotNull(tabBtn, $"Missing TMP label for Tab_{tab}.");
                string expectedKey = tab == RpgTab.LobbyHomestead ? "ui.tab_lobby" : $"ui.tab_{tab.ToString().ToLowerInvariant()}";
                Assert.AreEqual(LocalizationTable.Get(expectedKey, GameLanguage.Vietnamese), tabBtn.text);
            }

            // Verify Crafter signature in Inventory (VI)
            var invTexts = uiRoot.GetComponentsInChildren<TextMeshProUGUI>(true).Select(t => t.text).ToList();
            Assert.IsTrue(invTexts.Any(t => t.Contains("Rèn bởi: ThoRenViet")),
                "Inventory equipment card must display Vietnamese crafter signature.");

            // Verify Mastery lock indicators in Professions / Crafting (VI)
            rpg.OpenTab(RpgTab.Crafting);
            yield return null;
            var craftTextsVi = uiRoot.GetComponentsInChildren<TextMeshProUGUI>(true).Select(t => t.text).ToList();
            Assert.IsTrue(craftTextsVi.Any(t => t.Contains("Đã mở khóa")), "Level 1 recipe should show unlocked in VI.");
            Assert.IsTrue(craftTextsVi.Any(t => t.Contains("Cần Cấp 3")), "Level 3 recipe should show locked indicator in VI.");

            // 4. Runtime switch VI -> EN updates HUD and RPG Menu TMP texts cleanly
            LocalizationManager.SetLanguage(GameLanguage.English);
            yield return null;

            var enTabLabel = uiRoot.transform.Find("RpgMenuModal/Window/TabBar/Tab_Inventory/Label")?.GetComponent<TextMeshProUGUI>();
            Assert.AreEqual(LocalizationTable.Get("ui.tab_inventory", GameLanguage.English), enTabLabel.text);

            var hotkeysLabel = uiRoot.transform.Find("HudRoot/HotkeysLegendPanel/HotkeysLabel")?.GetComponent<TextMeshProUGUI>();
            Assert.IsNotNull(hotkeysLabel);
            Assert.AreEqual(LocalizationTable.Get("ui.hotkeys_hint", GameLanguage.English), hotkeysLabel.text);

            var craftTextsEn = uiRoot.GetComponentsInChildren<TextMeshProUGUI>(true).Select(t => t.text).ToList();
            Assert.IsTrue(craftTextsEn.Any(t => t.Contains("Unlocked")), "Level 1 recipe should show Unlocked in EN.");
            Assert.IsTrue(craftTextsEn.Any(t => t.Contains("Requires Lv.3")), "Level 3 recipe should show Requires Lv.3 in EN.");

            rpg.OpenTab(RpgTab.Inventory);
            yield return null;
            var invTextsEn = uiRoot.GetComponentsInChildren<TextMeshProUGUI>(true).Select(t => t.text).ToList();
            Assert.IsTrue(invTextsEn.Any(t => t.Contains("Forged by: ThoRenViet")),
                "Inventory equipment card must update crafter signature to English on runtime language switch.");

            // Switch back EN -> VI
            LocalizationManager.SetLanguage(GameLanguage.Vietnamese);
            yield return null;
            Assert.AreEqual(LocalizationTable.Get("ui.hotkeys_hint", GameLanguage.Vietnamese), hotkeysLabel.text);
        }

        [UnityTest]
        public IEnumerator HomesteadGrid20x20_BuildMode_NonContiguousPlotBinding_AndVisitorModeRestrictions()
        {
            LocalizationManager.SetLanguage(GameLanguage.English);

            var session = GameSessionState.Instance;
            session.ClearAuth();
            var ownerId = Guid.NewGuid();
            session.SetProfile(new PlayerProfileDto
            {
                Id = ownerId,
                Username = "owner_builder",
                DisplayName = "OwnerBuilder",
                Inventory = new List<InventoryStackDto>
                {
                    new InventoryStackDto { ItemId = "mat_wood", Quantity = 12 },
                    new InventoryStackDto { ItemId = "mat_stone", Quantity = 8 },
                    new InventoryStackDto { ItemId = "ore_iron", Quantity = 4 },
                    new InventoryStackDto { ItemId = "ore_coal", Quantity = 4 }
                }
            });

            var gridGo = new GameObject("HomesteadGrid");
            _createdObjects.Add(gridGo);
            var grid = gridGo.AddComponent<HomesteadGridManager>();
            var build = gridGo.AddComponent<HomesteadBuildModeController>();
            yield return null;
            yield return null;

            // Starter homestead auto-created with 10 structures and 6 plots
            Assert.IsNotNull(session.MyHomestead);
            Assert.AreEqual(10, session.MyHomestead.Structures.Count);
            Assert.IsFalse(grid.IsVisitorMode);

            // Verify spawned starter structures have Colliders
            var markers = UnityEngine.Object.FindObjectsByType<HomesteadStructureMarker>(FindObjectsSortMode.None);
            Assert.AreEqual(10, markers.Length);
            foreach (var m in markers)
            {
                Assert.IsNotNull(m.GetComponent<Collider>(), $"Structure {m.StructureType} must have a Collider.");
            }

            // Verify Lantern has a warm PointLight
            var lantern = markers.First(m => m.StructureType == HomesteadStructureType.Lantern);
            var ptLight = lantern.GetComponentInChildren<Light>();
            Assert.IsNotNull(ptLight, "Lantern structure must include a PointLight.");
            Assert.AreEqual(LightType.Point, ptLight.type);

            // Build mode: place + rotate + move
            build.SetBuildMode(true);
            Assert.IsTrue(build.IsBuildModeActive);
            build.SelectStructure(HomesteadStructureType.Fence);
            build.RotateSelected(); // 90 deg
            Assert.AreEqual(90, build.CurrentRotationDegrees);

            var placeTask = build.PlaceStructureAsync(HomesteadStructureType.Fence, 2, 2, build.CurrentRotationDegrees);
            while (!placeTask.IsCompleted) yield return null;
            yield return null;
            Assert.IsTrue(placeTask.Result);

            var placedFence = session.MyHomestead.Structures.FirstOrDefault(s => s.StructureType == HomesteadStructureType.Fence && s.GridX == 2 && s.GridY == 2);
            Assert.IsNotNull(placedFence);
            var fenceMarker = UnityEngine.Object.FindObjectsByType<HomesteadStructureMarker>(FindObjectsSortMode.None)
                .First(m => m.StructureId == placedFence.Id);
            var (wx2, wz2) = HomesteadGridMath.GridToWorldCenter(2, 2);
            Assert.Less(Vector3.Distance(fenceMarker.transform.position, new Vector3(wx2, 0f, wz2)), 0.05f);

            var moveTask = build.MoveStructureAsync(placedFence.Id, 3, 4, 180);
            while (!moveTask.IsCompleted) yield return null;
            yield return null;
            Assert.IsTrue(moveTask.Result);
            var movedMarker = UnityEngine.Object.FindObjectsByType<HomesteadStructureMarker>(FindObjectsSortMode.None)
                .First(m => m.StructureId == placedFence.Id);
            var (wx3, wz4) = HomesteadGridMath.GridToWorldCenter(3, 4);
            Assert.Less(Vector3.Distance(movedMarker.transform.position, new Vector3(wx3, 0f, wz4)), 0.05f);
            Assert.AreEqual(180f, movedMarker.transform.eulerAngles.y, 1f);

            // Non-contiguous PlotIndex binding: demolish PlotIndex 1 so remaining plots are [0, 2, 3, 4, 5] (Count = 5)
            var plot1Struct = session.MyHomestead.Structures.First(s => s.StructureType == HomesteadStructureType.FarmPlot && s.LinkedPlotIndex == 1);
            var demPlotTask = build.DemolishStructureAsync(plot1Struct.Id);
            while (!demPlotTask.IsCompleted) yield return null;
            yield return null;
            Assert.IsTrue(demPlotTask.Result);
            Assert.AreEqual(5, session.MyHomestead.Plots.Count);

            var plot5Dto = session.MyHomestead.Plots.First(p => p.PlotIndex == 5);
            plot5Dto.CropId = "crop_wheat";
            plot5Dto.PlantedAtUtc = DateTime.UtcNow;
            plot5Dto.ReadyAtUtc = DateTime.UtcNow.AddSeconds(15);

            var plot5Interactable = UnityEngine.Object.FindObjectsByType<HomesteadPlotInteractable>(FindObjectsSortMode.None)
                .First(p => p.PlotIndex == 5);
            Assert.That(plot5Interactable.InteractionPrompt, Does.Contain("Wheat"),
                "HomesteadPlotInteractable must match PlotIndex == 5 even when Plots.Count == 5.");

            // Visitor Mode: visit friend's layout -> blocks [B] build mode, demolish, and chest; allows FarmPlot water/steal prompt
            var friendId = Guid.NewGuid();
            var friendHomestead = new HomesteadDto
            {
                OwnerPlayerId = friendId,
                OwnerDisplayName = "FriendOwner",
                AllowVisitorVisit = true,
                AllowVisitorSteal = true,
                GridWidth = 20,
                GridHeight = 20,
                Plots = new List<HomesteadPlotDto>
                {
                    new HomesteadPlotDto
                    {
                        PlotIndex = 0,
                        CropId = "crop_herb",
                        PlantedAtUtc = DateTime.UtcNow,
                        ReadyAtUtc = DateTime.UtcNow.AddSeconds(20),
                        IsWatered = false
                    }
                },
                Structures = new List<HomesteadStructureDto>
                {
                    new HomesteadStructureDto
                    {
                        Id = Guid.NewGuid(),
                        StructureType = HomesteadStructureType.FarmPlot,
                        GridX = 5,
                        GridY = 5,
                        LinkedPlotIndex = 0
                    },
                    new HomesteadStructureDto
                    {
                        Id = Guid.NewGuid(),
                        StructureType = HomesteadStructureType.Chest,
                        GridX = 6,
                        GridY = 5
                    }
                }
            };

            session.SetVisitedHomestead(friendHomestead);
            yield return null;

            Assert.IsTrue(grid.IsVisitorMode);
            Assert.AreEqual(2, UnityEngine.Object.FindObjectsByType<HomesteadStructureMarker>(FindObjectsSortMode.None).Length,
                "Grid must render the friend's exact 2-structure layout.");

            // Build mode & demolish blocked for visitor
            build.SetBuildMode(true);
            Assert.IsFalse(build.IsBuildModeActive, "Visitor Mode must block entering Build Mode.");
            var demFriendTask = build.DemolishStructureAsync(friendHomestead.Structures[0].Id);
            while (!demFriendTask.IsCompleted) yield return null;
            Assert.IsFalse(demFriendTask.Result, "Visitor Mode must block demolishing friend structures.");

            // Chest blocked for visitor
            var friendChest = UnityEngine.Object.FindFirstObjectByType<ChestInteractable>();
            Assert.IsNotNull(friendChest);
            friendChest.Interact(gridGo);
            Assert.AreEqual(LocalizationManager.Get("status.VISITOR_READONLY"), session.LastStatusMessage);

            // FarmPlot allows visitor water prompt
            var friendPlot = UnityEngine.Object.FindFirstObjectByType<HomesteadPlotInteractable>();
            Assert.IsNotNull(friendPlot);
            Assert.That(friendPlot.InteractionPrompt, Does.Contain("Help Water"));
        }

        [UnityTest]
        public IEnumerator FishingMinigame_AndMiningNodeThreeHitBreakWithFractureAndRespawn()
        {
            LocalizationManager.SetLanguage(GameLanguage.English);

            var session = GameSessionState.Instance;
            session.ClearAuth();
            session.SetProfile(new PlayerProfileDto
            {
                Id = Guid.NewGuid(),
                Username = "gatherer",
                DisplayName = "Gatherer",
                Professions = new List<ProfessionProgressDto>
                {
                    new ProfessionProgressDto { Profession = ProfessionType.Fishing, Level = 2, Xp = 100 },
                    new ProfessionProgressDto { Profession = ProfessionType.Mining, Level = 3, Xp = 300 }
                }
            });

            var termGo = new GameObject("UiBootstrap");
            _createdObjects.Add(termGo);
            termGo.AddComponent<BackendTerminalUI>();

            var fishGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _createdObjects.Add(fishGo);
            var fishing = fishGo.AddComponent<FishingSpotInteractable>();

            var oreGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _createdObjects.Add(oreGo);
            var mining = oreGo.AddComponent<MiningNodeInteractable>();
            mining.OreItemId = "ore_iron";

            // Shorten respawn timer on this test node instance so we exercise real Update() -> RespawnNode()
            var respawnField = typeof(MiningNodeInteractable).GetField("respawnSeconds", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(respawnField);
            respawnField.SetValue(mining, 0.25f);

            yield return null;

            // 1. Fishing mini-game UI opens on Interact and Strike awards fish + Fishing XP
            fishing.Interact(fishGo);
            Assert.IsTrue(FishingMinigameUI.Instance.IsOpen, "FishingSpotInteractable.Interact must open FishingMinigameUI.");
            yield return null;

            int fishingXpBefore = session.Profile.Professions.First(p => p.Profession == ProfessionType.Fishing).Xp;
            FishingMinigameUI.Instance.TriggerStrike();
            yield return null;
            Assert.IsFalse(FishingMinigameUI.Instance.IsOpen);

            var fishTask = fishing.CatchFishAsync(0.95f);
            while (!fishTask.IsCompleted) yield return null;
            Assert.IsTrue(fishTask.Result);
            int fishingXpAfter = session.Profile.Professions.First(p => p.Profession == ProfessionType.Fishing).Xp;
            Assert.Greater(fishingXpAfter, fishingXpBefore, "CatchFishAsync must award Fishing XP.");
            Assert.IsTrue(session.Profile.Inventory.Any(s => GameCatalog.Items[s.ItemId].Category == ItemCategory.Fish));

            // 2. Mining 3-hit break, fracture chips, depleted scale, and respawn
            Assert.AreEqual(MiningMath.NodeMaxHits, mining.RemainingCharges);

            mining.Interact(oreGo); // Hit 1
            Assert.AreEqual(2, mining.RemainingCharges);
            Assert.AreEqual(2, session.TripLoot.First(s => s.ItemId == "ore_iron").Quantity);
            var chips = UnityEngine.Object.FindObjectsByType<AF.Client.Visuals.LowPolyFractureChip>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(chips.Length, 1, "Mining hit must spawn LowPolyFractureChip VFX.");

            mining.Interact(oreGo); // Hit 2
            Assert.AreEqual(1, mining.RemainingCharges);
            Assert.AreEqual(4, session.TripLoot.First(s => s.ItemId == "ore_iron").Quantity);

            mining.Interact(oreGo); // Hit 3 (break & deplete)
            Assert.AreEqual(0, mining.RemainingCharges);
            Assert.AreEqual(6, session.TripLoot.First(s => s.ItemId == "ore_iron").Quantity);
            Assert.Less(oreGo.transform.localScale.x, 0.7f, "Depleted mining node must shrink visually.");

            // Additional strike while depleted does nothing
            mining.Interact(oreGo);
            Assert.AreEqual(0, mining.RemainingCharges);

            // Wait for respawn
            float waited = 0f;
            while (waited < 0.6f && mining.RemainingCharges == 0)
            {
                waited += Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(MiningMath.NodeMaxHits, mining.RemainingCharges, "Mining node must respawn after timer.");
            Assert.AreEqual(1.0f, oreGo.transform.localScale.x, 0.05f);
        }
    }
}

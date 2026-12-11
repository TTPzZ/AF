using System;
using System.Collections;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.UI;
using AF.Client.Visuals;
using AF.Shared.Enums;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AF.Client.Tests.PlayMode
{
    public class Milestone11VisualOverhaulPlayModeTests
    {
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (RpgMenuController.Instance != null)
            {
                RpgMenuController.Instance.SetOpen(false);
            }

            ClientRuntimeConfig.SaveShowGroundIndicator(true);

            if (NetworkManager.Singleton != null)
            {
                if (NetworkManager.Singleton.IsListening)
                {
                    NetworkManager.Singleton.Shutdown();
                }
                UnityEngine.Object.DestroyImmediate(NetworkManager.Singleton.gameObject);
            }

            foreach (var objName in new[] { "AFUIRoot", "EventSystem", "AFAudioSfxHost", "GameSessionState", "AFCombatFeedbackManager" })
            {
                var obj = GameObject.Find(objName);
                if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
            }

            foreach (var sceneName in new[] { AFSceneNames.HomesteadScene, AFSceneNames.BossArenaScene })
            {
                var sc = SceneManager.GetSceneByName(sceneName);
                if (sc.IsValid() && sc.isLoaded)
                {
                    var clean = SceneManager.CreateScene("CleanAfterM11_" + Guid.NewGuid().ToString("N"));
                    SceneManager.SetActiveScene(clean);
                    var unloadOp = SceneManager.UnloadSceneAsync(sc);
                    while (unloadOp != null && !unloadOp.isDone) yield return null;
                }
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator HomesteadScene_SpawnsHaonChibiAvatar_SwapsWeaponsAndSkins_AndBuildsMobaHud()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.HomesteadScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            var solo = GameObject.Find("LocalSoloPlayer");
            Assert.IsNotNull(solo, "LocalSoloPlayer missing in HomesteadScene.");

            var haon = solo.GetComponent<HaonAvatarController>();
            Assert.IsNotNull(haon);
            Assert.IsNotNull(haon.ActiveAvatarRoot, "HaonAvatarRoot must spawn in PlayMode.");
            Assert.IsNotNull(haon.ActiveAnimator, "ActiveAnimator missing on HaonAvatarRoot.");
            Assert.IsTrue(haon.ActiveAnimator.isHuman, "Haon SD Animator must be Humanoid.");

            var legacyRig = solo.transform.Find("ModelSlot/ProceduralHeroRig");
            Assert.IsNotNull(legacyRig);
            Assert.IsFalse(legacyRig.gameObject.activeSelf, "ProceduralHeroRig should be hidden when Haon avatar is active.");

            var cosmetic = solo.GetComponent<PlayerCosmeticController>();
            Assert.IsNotNull(cosmetic);
            cosmetic.ApplySkinById("skin_royal_chef");
            yield return null;
            Assert.IsNotNull(haon.ActiveAvatarRoot, "HaonAvatarRoot must remain active after skin swap.");

            haon.SetWeaponArchetype(WeaponArchetype.HeavyGreatsword);
            haon.SetWeaponArchetype(WeaponArchetype.RangedBowStaff);
            haon.SetWeaponArchetype(WeaponArchetype.LightSword);

            var indicator = solo.GetComponent<GroundSkillIndicator>();
            Assert.IsNotNull(indicator);
            var indicatorVisual = solo.transform.Find("SkillIndicatorVisual");
            Assert.IsNotNull(indicatorVisual);
            ClientRuntimeConfig.SaveShowGroundIndicator(false);
            yield return null;
            Assert.IsFalse(indicatorVisual.gameObject.activeSelf, "GroundSkillIndicator must hide when disabled in settings.");
            ClientRuntimeConfig.SaveShowGroundIndicator(true);
            yield return null;
            Assert.IsTrue(indicatorVisual.gameObject.activeSelf, "GroundSkillIndicator must show when enabled in settings.");

            var nameplate = solo.transform.Find("OverheadNameplate");
            Assert.IsNotNull(nameplate, "Player OverheadNameplate missing.");
            Assert.IsTrue(nameplate.gameObject.activeSelf, "Player OverheadNameplate must be visible in Solo mode.");
            Assert.IsNotNull(nameplate.Find("LevelBadge/LevelText"));
            Assert.IsNotNull(nameplate.Find("HpTrack/Seg_1"));

            Assert.IsNotNull(GameplayHudController.Instance);
            for (int i = 0; i < 6; i++)
            {
                Assert.IsNotNull(GameplayHudController.Instance.transform.Find($"HudRoot/ActionSkillBar/SkillSlot_{i}"), $"Missing SkillSlot_{i}");
            }

            Assert.IsNotNull(GameplayHudController.Instance.transform.Find("HudRoot/StatusFeedPanel/HeaderRow/OpenSkinButton"), "Missing OpenSkinButton on HUD.");
            Assert.IsNotNull(SkinSwitcherModalUI.Instance, "SkinSwitcherModalUI missing in HomesteadScene.");
            SkinSwitcherModalUI.Instance.SetOpen(true);
            yield return null;
            Assert.IsTrue(SkinSwitcherModalUI.Instance.IsOpen);
            Assert.IsNotNull(SkinSwitcherModalUI.Instance.transform.Find("SkinSwitcherModal/Window/SkinScroll/Viewport/Content/Skin_skin_chibi_knight"));

            Assert.IsTrue(GameSessionState.Instance.EquipSkinOffline("skin_chibi_knight", out string equipErr), equipErr);
            yield return null;
            Assert.IsNotNull(haon.ActiveAvatarRoot, "Knight avatar must spawn when equipping skin_chibi_knight.");
            Assert.IsTrue(haon.ActiveAnimator != null && haon.ActiveAnimator.isHuman, "Knight avatar must have a Humanoid Animator.");

            Assert.IsTrue(GameSessionState.Instance.EquipSkinOffline("skin_classic_farmer", out string restoreErr), restoreErr);
            yield return null;
            SkinSwitcherModalUI.Instance.SetOpen(false);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BossArenaScene_HasStylizedSwordFloor_AndBossOverheadNameplate()
        {
            var op = SceneManager.LoadSceneAsync(AFSceneNames.BossArenaScene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            var boss = GameObject.Find("ArenaSentinelBoss");
            Assert.IsNotNull(boss, "ArenaSentinelBoss missing in BossArenaScene.");
            Assert.IsNotNull(boss.GetComponent<BossOverheadNameplate>(), "BossOverheadNameplate missing on Boss.");
            Assert.IsNotNull(boss.transform.Find("BossOverheadNameplate/HpTrack/Seg_1"), "Segmented HP bar missing on Boss nameplate.");

            var ground = GameObject.Find("Ground");
            Assert.IsNotNull(ground);
            var mr = ground.GetComponent<MeshRenderer>();
            Assert.IsNotNull(mr);
            Assert.IsNotNull(mr.sharedMaterial);
            var tex = mr.sharedMaterial.HasProperty("_BaseMap") ? mr.sharedMaterial.GetTexture("_BaseMap") : mr.sharedMaterial.mainTexture;
            Assert.IsNotNull(tex, "BossArena ground must have stylized floor texture.");
            Assert.AreEqual("Tex_StylizedArenaFloor", tex.name);
        }
    }
}

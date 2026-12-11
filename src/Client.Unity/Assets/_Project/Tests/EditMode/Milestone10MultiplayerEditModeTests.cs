using System.Collections.Generic;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Shared.Enums;
using AF.Shared.Localization;
using AF.Shared.Math;
using NUnit.Framework;
using UnityEngine;

namespace AF.Client.Tests.EditMode
{
    public class Milestone10MultiplayerEditModeTests
    {
        [TearDown]
        public void TearDown()
        {
            var objs = GameObject.Find("NameplateTestPlayer");
            if (objs != null) UnityEngine.Object.DestroyImmediate(objs);
        }

        [Test]
        public void CoopBossHpScaling_And_ClientRuntimeConfig_WorkCorrectly()
        {
            Assert.AreEqual(950f, CombatMath.ComputeCoopBossMaxHp(950f, 1), 0.1f);
            Assert.AreEqual(950f * 1.55f, CombatMath.ComputeCoopBossMaxHp(950f, 2), 0.1f);
            Assert.AreEqual(950f * 2.10f, CombatMath.ComputeCoopBossMaxHp(950f, 3), 0.1f);
            Assert.AreEqual(950f * 2.65f, CombatMath.ComputeCoopBossMaxHp(950f, 4), 0.1f);

            string lanIp = ClientRuntimeConfig.DetectLocalLanIpv4();
            Assert.IsFalse(string.IsNullOrWhiteSpace(lanIp));

            ClientRuntimeConfig.SaveHostAddress("192.168.1.44");
            Assert.AreEqual("192.168.1.44", ClientRuntimeConfig.LoadHostAddress());
            ClientRuntimeConfig.SaveHostAddress("127.0.0.1");

            var playerGo = new GameObject("NameplateTestPlayer");
            playerGo.AddComponent<CharacterController>();
            playerGo.AddComponent<PlayerCombatController>();
            var nameplate = playerGo.AddComponent<PlayerOverheadNameplate>();
            nameplate.EnsureBuilt();
            Assert.IsNotNull(playerGo.GetComponent<PlayerOverheadNameplate>());
            Assert.IsNotNull(playerGo.transform.Find("OverheadNameplate"));
        }

        [Test]
        public void LocalizationTable_IncludesMilestone10MultiplayerKeysInBothLanguages()
        {
            var viKeys = new List<string>(LocalizationTable.GetAllKeys(GameLanguage.Vietnamese));
            var enKeys = new List<string>(LocalizationTable.GetAllKeys(GameLanguage.English));
            Assert.AreEqual(viKeys.Count, enKeys.Count);
            Assert.Contains("ui.online_players_title", viKeys);
            Assert.Contains("ui.host_ip_lan_btn", viKeys);
            Assert.Contains("ui.quick_login_p1", enKeys);
            Assert.Contains("status.COOP_BOSS_SCALED", enKeys);
            Assert.Contains("status.HOST_CLOSED_COOP", viKeys);
            Assert.Contains("status.HOST_CLOSED_COOP", enKeys);
        }
    }
}

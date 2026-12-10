using AF.Client.Combat;
using AF.Client.Core;
using NUnit.Framework;
using UnityEngine;

namespace AF.Client.Tests.EditMode
{
    public class Milestone4GameFeelTests
    {
        [Test]
        public void BossStateModel_PhaseProgressAdvancesSmoothlyAcrossTelegraph()
        {
            var boss = new BossStateModel(520f) { EnableAdvancedMoveset = true };
            boss.ResetBoss();

            // Advance Idle (0.95s) -> Telegraph
            boss.Tick(1.0f, true, 3.0f);
            Assert.AreEqual(BossPhase.Telegraph, boss.Phase);
            Assert.Greater(boss.PhaseDuration, 0f);
            Assert.AreEqual(0f, boss.PhaseProgress, 0.01f);

            // Halfway through Telegraph
            float halfDur = boss.PhaseDuration * 0.5f;
            boss.Tick(halfDur, true, 3.0f);
            Assert.AreEqual(0.5f, boss.PhaseProgress, 0.05f);
        }

        [Test]
        public void CombatFeedbackManager_BuildsValidCrescentSlashMesh()
        {
            var mesh = CombatFeedbackManager.BuildCrescentArcMesh(0.5f, 1.2f, 140f, 16);
            try
            {
                Assert.IsNotNull(mesh);
                Assert.GreaterOrEqual(mesh.vertexCount, 34);
                Assert.GreaterOrEqual(mesh.triangles.Length, 192);
                Assert.Greater(mesh.bounds.size.x, 0.5f);
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void BossAnimationDriver_AndCameraZoomPunch_OperateCleanlyWithoutErrors()
        {
            var bossGo = new GameObject("TestBossAnimDriver");
            var driver = bossGo.AddComponent<BossAnimationDriver>();

            var camGo = new GameObject("TestCamM4");
            var camFollow = camGo.AddComponent<TopDownCameraFollow>();

            try
            {
                driver.SetBossState(BossPhase.Telegraph, BossAttackKind.MeleeCombo, 0.8f, false, false);
                driver.TriggerHitFlash();
                driver.TriggerParryRecoil();
                driver.SetBossState(BossPhase.Telegraph, BossAttackKind.GroundSlamAoE, 0.5f, true, true);
                driver.SetBossState(BossPhase.Staggered, BossAttackKind.MeleeCombo, 0.2f, true, false);

                camFollow.AddShake(0.25f, 0.2f);
                camFollow.AddZoomPunch(2.0f, 0.22f);
                Assert.Greater(driver.WeaponTipWorldPosition.y, 0.5f);
            }
            finally
            {
                Object.DestroyImmediate(bossGo);
                Object.DestroyImmediate(camGo);
            }
        }
    }
}

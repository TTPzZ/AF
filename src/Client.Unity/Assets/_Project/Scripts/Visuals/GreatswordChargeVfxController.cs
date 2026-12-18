using AF.Client.Combat;
using UnityEngine;

namespace AF.Client.Visuals
{
    public class GreatswordChargeVfxController : MonoBehaviour
    {
        private GameObject _emitterRoot;
        private ParticleSystem _gatherPs;
        private ParticleSystem _readyPs;
        private HaonAvatarController _avatar;
        private bool _isGatherEmitting;
        private bool _isReadyEmitting;

        public bool IsGatherEmitting => _isGatherEmitting;
        public bool IsReadyEmitting => _isReadyEmitting;

        public void UpdateChargeVisuals(bool active, float chargeProgress01, bool isChargeReady)
        {
            if (!Application.isPlaying) return;

            if (!active)
            {
                SetStopped();
                return;
            }

            EnsureParticleSystems();
            if (_emitterRoot == null) return;

            Vector3 midPos = ResolveBladeMidpoint();
            _emitterRoot.transform.position = midPos;

            if (_gatherPs != null)
            {
                var emission = _gatherPs.emission;
                emission.rateOverTime = Mathf.Lerp(12f, 34f, Mathf.Clamp01(chargeProgress01));
                if (!_gatherPs.isPlaying) _gatherPs.Play(false);
                _isGatherEmitting = true;
            }

            if (_readyPs != null)
            {
                if (isChargeReady)
                {
                    if (!_readyPs.isPlaying) _readyPs.Play(false);
                    _isReadyEmitting = true;
                }
                else
                {
                    if (_readyPs.isPlaying) _readyPs.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                    _isReadyEmitting = false;
                }
            }
        }

        public void TriggerChargeReadyFlash()
        {
            if (!Application.isPlaying) return;
            Vector3 midPos = ResolveBladeMidpoint();
            CombatFeedbackManager.SpawnGlintFlash(midPos, new Color(1f, 0.96f, 0.58f, 1f), 1.65f, 0.22f);
            CombatFeedbackManager.SpawnShockwaveRing(midPos, new Color(1f, 0.84f, 0.28f, 0.95f), 1.05f, 0.22f, alignToGround: false);
            CombatFeedbackManager.SpawnSparkBurst(midPos, transform.forward, new Color(1f, 0.90f, 0.35f, 1f), 16, 6.5f, 0.28f);
        }

        private void SetStopped()
        {
            if (_gatherPs != null && _gatherPs.isPlaying)
            {
                _gatherPs.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
            if (_readyPs != null && _readyPs.isPlaying)
            {
                _readyPs.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
            _isGatherEmitting = false;
            _isReadyEmitting = false;
        }

        private Vector3 ResolveBladeMidpoint()
        {
            if (_avatar == null) TryGetComponent(out _avatar);
            if (_avatar != null && _avatar.TryGetActiveBladeWorldSegment(out Vector3 basePos, out Vector3 tipPos))
            {
                return Vector3.Lerp(basePos, tipPos, 0.55f);
            }
            return transform.position + transform.forward * 0.55f + Vector3.up * 1.25f;
        }

        private void EnsureParticleSystems()
        {
            if (_emitterRoot != null) return;

            _emitterRoot = new GameObject("GreatswordChargeVfxRoot");
            _emitterRoot.transform.SetParent(transform, false);
            _emitterRoot.transform.localPosition = new Vector3(0f, 1.25f, 0.45f);

            // 1. Gather motes (pull inward around blade midpoint)
            var gatherGo = new GameObject("ChargeGatherPS");
            gatherGo.transform.SetParent(_emitterRoot.transform, false);
            _gatherPs = gatherGo.AddComponent<ParticleSystem>();
            _gatherPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var gMain = _gatherPs.main;
            gMain.loop = true;
            gMain.playOnAwake = false;
            gMain.startLifetime = 0.36f;
            gMain.startSpeed = 0f;
            gMain.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            gMain.startColor = new Color(1.0f, 0.74f, 0.24f, 0.92f);
            gMain.simulationSpace = ParticleSystemSimulationSpace.Local;
            gMain.maxParticles = 64;

            var gEmission = _gatherPs.emission;
            gEmission.rateOverTime = 16f;

            var gShape = _gatherPs.shape;
            gShape.enabled = true;
            gShape.shapeType = ParticleSystemShapeType.Sphere;
            gShape.radius = 0.78f;

            var gVel = _gatherPs.velocityOverLifetime;
            gVel.enabled = true;
            gVel.radial = -2.6f;

            var gCol = _gatherPs.colorOverLifetime;
            gCol.enabled = true;
            var gGrad = new Gradient();
            gGrad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.76f, 0.28f), 0f), new GradientColorKey(new Color(1f, 0.95f, 0.65f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            gCol.color = gGrad;

            var gSize = _gatherPs.sizeOverLifetime;
            gSize.enabled = true;
            gSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.25f)));

            var gRend = gatherGo.GetComponent<ParticleSystemRenderer>();
            gRend.renderMode = ParticleSystemRenderMode.Billboard;
            gRend.sharedMaterial = AFVfxMaterialProvider.GetAdditiveParticleMaterial(AFVfxMaterialProvider.SoftGlowTexture, 2.0f);
            gRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            gRend.receiveShadows = false;

            // 2. Ready crackling embers along blade
            var readyGo = new GameObject("ChargeReadyPS");
            readyGo.transform.SetParent(_emitterRoot.transform, false);
            _readyPs = readyGo.AddComponent<ParticleSystem>();
            _readyPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var rMain = _readyPs.main;
            rMain.loop = true;
            rMain.playOnAwake = false;
            rMain.startLifetime = 0.32f;
            rMain.startSpeed = new ParticleSystem.MinMaxCurve(0.55f, 1.35f);
            rMain.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            rMain.startColor = new Color(1.0f, 0.92f, 0.44f, 0.96f);
            rMain.simulationSpace = ParticleSystemSimulationSpace.World;
            rMain.maxParticles = 64;

            var rEmission = _readyPs.emission;
            rEmission.rateOverTime = 24f;

            var rShape = _readyPs.shape;
            rShape.enabled = true;
            rShape.shapeType = ParticleSystemShapeType.Sphere;
            rShape.radius = 0.24f;

            var rVel = _readyPs.velocityOverLifetime;
            rVel.enabled = true;
            rVel.y = 0.9f;

            var rCol = _readyPs.colorOverLifetime;
            rCol.enabled = true;
            var rGrad = new Gradient();
            rGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.72f, 0.20f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            rCol.color = rGrad;

            var rRend = readyGo.GetComponent<ParticleSystemRenderer>();
            rRend.renderMode = ParticleSystemRenderMode.Stretch;
            rRend.lengthScale = 2.0f;
            rRend.velocityScale = 0.15f;
            rRend.sharedMaterial = AFVfxMaterialProvider.GetAdditiveParticleMaterial(AFVfxMaterialProvider.SparkStreakTexture, 2.2f);
            rRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rRend.receiveShadows = false;
        }
    }
}

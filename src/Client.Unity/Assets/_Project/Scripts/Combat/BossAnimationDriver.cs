using System.Collections.Generic;
using UnityEngine;

namespace AF.Client.Combat
{
    public class BossAnimationDriver : MonoBehaviour
    {
        private Transform _hips;
        private Transform _torso;
        private Transform _head;
        private Transform _leftArm;
        private Transform _rightArm;
        private Transform _weaponPivot;
        private Transform _weaponTip;
        private Renderer _coreRenderer;
        private Renderer _eyeLRenderer;
        private Renderer _eyeRRenderer;
        private Renderer _bladeRenderer;

        private readonly List<Renderer> _bodyRenderers = new List<Renderer>();
        private readonly List<Color> _originalBodyColors = new List<Color>();

        private BossPhase _phase = BossPhase.Idle;
        private BossAttackKind _attackKind = BossAttackKind.MeleeCombo;
        private float _phaseProgress;
        private bool _isPhaseTwo;
        private bool _reverseSweep;
        private bool _isDelayedFinisher;
        private float _hitFlashTimer;
        private float _recoilTimer;
        private float _parryRecoilTimer;
        private bool _resolved;

        public Vector3 WeaponTipWorldPosition =>
            _weaponTip != null ? _weaponTip.position : (transform.position + transform.forward * 1.4f + Vector3.up * 1.3f);

        public Vector3 HeadWorldPosition =>
            _head != null ? _head.position : (transform.position + Vector3.up * 1.7f);

        private void Awake()
        {
            ResolveRig();
        }

        public void ResolveRig()
        {
            if (_resolved) return;
            _resolved = true;

            _hips = transform.Find("BossHips");
            _torso = _hips != null ? _hips.Find("BossTorso") : null;
            _head = _torso != null ? _torso.Find("BossHead") : null;
            _leftArm = _torso != null ? _torso.Find("BossLeftArm") : null;
            _rightArm = _torso != null ? _torso.Find("BossRightArm") : null;
            _weaponPivot = _rightArm != null ? _rightArm.Find("BossWeaponPivot") : null;
            _weaponTip = _weaponPivot != null ? _weaponPivot.Find("WeaponTip") : null;

            Transform coreT = _torso != null ? _torso.Find("BossCore") : null;
            Transform eyeLT = _head != null ? _head.Find("BossEyeL") : null;
            Transform eyeRT = _head != null ? _head.Find("BossEyeR") : null;
            Transform bladeT = _weaponPivot != null ? _weaponPivot.Find("BossGreatblade") : null;

            _coreRenderer = coreT != null ? coreT.GetComponent<Renderer>() : null;
            _eyeLRenderer = eyeLT != null ? eyeLT.GetComponent<Renderer>() : null;
            _eyeRRenderer = eyeRT != null ? eyeRT.GetComponent<Renderer>() : null;
            _bladeRenderer = bladeT != null ? bladeT.GetComponent<Renderer>() : null;

            _bodyRenderers.Clear();
            _originalBodyColors.Clear();
            var allRenderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < allRenderers.Length; i++)
            {
                var r = allRenderers[i];
                if (r == null) continue;
                string n = r.gameObject.name;
                if (n == "TelegraphRing" || n == "BossEyeL" || n == "BossEyeR" || n == "BossCore")
                {
                    continue;
                }
                _bodyRenderers.Add(r);
                Color baseCol = r.sharedMaterial != null
                    ? (r.sharedMaterial.HasProperty("_BaseColor") ? r.sharedMaterial.GetColor("_BaseColor") : r.sharedMaterial.color)
                    : new Color(0.46f, 0.16f, 0.58f);
                _originalBodyColors.Add(baseCol);
            }
        }

        public void SetBossState(BossPhase phase, BossAttackKind kind, float phaseProgress, bool isPhaseTwo, bool reverseSweep = false, bool isDelayedFinisher = false)
        {
            ResolveRig();
            _phase = phase;
            _attackKind = kind;
            _phaseProgress = Mathf.Clamp01(phaseProgress);
            _isPhaseTwo = isPhaseTwo;
            _reverseSweep = reverseSweep;
            _isDelayedFinisher = isDelayedFinisher;
        }

        public void TriggerDeflectRecoil()
        {
            ResolveRig();
            _hitFlashTimer = 0.08f;
            _recoilTimer = 0.14f;
        }

        public void TriggerHitFlash()
        {
            ResolveRig();
            _hitFlashTimer = 0.09f;
            _recoilTimer = 0.12f;
        }

        public void TriggerParryRecoil()
        {
            ResolveRig();
            _hitFlashTimer = 0.14f;
            _parryRecoilTimer = 0.30f;
        }

        private void LateUpdate()
        {
            ResolveRig();
            UpdateBodyFlashColors();

            if (CombatFeedbackManager.IsHitstopActive)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (_hitFlashTimer > 0f) _hitFlashTimer = Mathf.Max(0f, _hitFlashTimer - dt);
            if (_recoilTimer > 0f) _recoilTimer = Mathf.Max(0f, _recoilTimer - dt);
            if (_parryRecoilTimer > 0f) _parryRecoilTimer = Mathf.Max(0f, _parryRecoilTimer - dt);

            UpdateAccentEmissives();

            if (_hips == null)
            {
                DriveFallbackCube();
                return;
            }

            DriveArticulatedRig();
        }

        private void DriveArticulatedRig()
        {
            float breathe = Mathf.Sin(Time.time * (_isPhaseTwo ? 4.4f : 2.3f));
            Vector3 hipsPos = new Vector3(0f, breathe * 0.05f, 0f);
            Vector3 hipsEuler = Vector3.zero;
            Vector3 torsoEuler = new Vector3(breathe * 3f, 0f, 0f);
            Vector3 headEuler = Vector3.zero;
            Vector3 leftArmEuler = new Vector3(-16f, 0f, 14f);
            Vector3 rightArmEuler = new Vector3(-24f, -10f, -12f);
            Vector3 weaponEuler = new Vector3(68f, 0f, -8f);

            switch (_phase)
            {
                case BossPhase.Idle:
                case BossPhase.Recover:
                    if (_isPhaseTwo)
                    {
                        torsoEuler = new Vector3(14f + breathe * 4f, 0f, 0f);
                        rightArmEuler = new Vector3(-35f, -20f, -18f);
                    }
                    break;

                case BossPhase.Telegraph:
                {
                    float ease = Mathf.Sin(_phaseProgress * Mathf.PI * 0.5f);
                    switch (_attackKind)
                    {
                        case BossAttackKind.MeleeCombo:
                            if (_isDelayedFinisher)
                            {
                                // Deceptive overhead hold with visible tension tremble before violent slam!
                                float holdEase = Mathf.Clamp01(_phaseProgress / 0.35f);
                                float tremble = _phaseProgress > 0.35f ? Mathf.Sin(Time.time * 48f) * 2.5f : 0f;
                                hipsPos.y = Mathf.Lerp(0f, 0.22f, holdEase);
                                torsoEuler = Vector3.Lerp(Vector3.zero, new Vector3(-22f, tremble, 0f), holdEase);
                                rightArmEuler = Vector3.Lerp(rightArmEuler, new Vector3(-168f, tremble, -8f), holdEase);
                                leftArmEuler = Vector3.Lerp(leftArmEuler, new Vector3(-148f, -tremble, 8f), holdEase);
                                weaponEuler = Vector3.Lerp(weaponEuler, new Vector3(12f, 0f, 0f), holdEase);
                            }
                            else
                            {
                                float dirSign = _reverseSweep ? -1f : 1f;
                                torsoEuler = Vector3.Lerp(Vector3.zero, new Vector3(-12f, 52f * dirSign, 0f), ease);
                                rightArmEuler = Vector3.Lerp(rightArmEuler, new Vector3(-118f, 38f * dirSign, -35f * dirSign), ease);
                                leftArmEuler = Vector3.Lerp(leftArmEuler, new Vector3(-42f, -24f * dirSign, 20f), ease);
                                weaponEuler = Vector3.Lerp(weaponEuler, new Vector3(18f, 0f, -18f * dirSign), ease);
                            }
                            break;

                        case BossAttackKind.LeapSlam:
                            // Deep coiled crouch before launching high into the air
                            hipsPos.y = Mathf.Lerp(0f, -0.45f, ease);
                            torsoEuler = Vector3.Lerp(Vector3.zero, new Vector3(34f, 0f, 0f), ease);
                            rightArmEuler = Vector3.Lerp(rightArmEuler, new Vector3(-135f, -12f, -18f), ease);
                            leftArmEuler = Vector3.Lerp(leftArmEuler, new Vector3(-110f, 12f, 18f), ease);
                            weaponEuler = Vector3.Lerp(weaponEuler, new Vector3(24f, 0f, 0f), ease);
                            break;

                        case BossAttackKind.ChargeDash:
                            // Crouch low forward like an armored bull/knight ready to lunge
                            hipsPos.y = Mathf.Lerp(0f, -0.34f, ease);
                            torsoEuler = Vector3.Lerp(Vector3.zero, new Vector3(32f, 14f, 0f), ease);
                            rightArmEuler = Vector3.Lerp(rightArmEuler, new Vector3(-86f, 8f, -4f), ease);
                            weaponEuler = Vector3.Lerp(weaponEuler, new Vector3(90f, 0f, 0f), ease);
                            leftArmEuler = Vector3.Lerp(leftArmEuler, new Vector3(-70f, -18f, 16f), ease);
                            break;

                        case BossAttackKind.GroundSlamAoE:
                            // Raise BOTH arms + giant blade straight overhead (unmistakable Crimson Red Slam wind-up!)
                            hipsPos.y = Mathf.Lerp(0f, 0.24f, ease);
                            torsoEuler = Vector3.Lerp(Vector3.zero, new Vector3(-18f, 0f, 0f), ease);
                            rightArmEuler = Vector3.Lerp(rightArmEuler, new Vector3(-164f, 0f, -6f), ease);
                            leftArmEuler = Vector3.Lerp(leftArmEuler, new Vector3(-156f, 0f, 6f), ease);
                            weaponEuler = Vector3.Lerp(weaponEuler, new Vector3(15f, 0f, 0f), ease);
                            break;

                        case BossAttackKind.BulletBarrage:
                            // Levitate & spread arms wide while core draws energy
                            hipsPos.y = Mathf.Lerp(0f, 0.42f, ease);
                            torsoEuler = Vector3.Lerp(Vector3.zero, new Vector3(-10f, 0f, 0f), ease);
                            rightArmEuler = Vector3.Lerp(rightArmEuler, new Vector3(-72f, 68f, -55f), ease);
                            leftArmEuler = Vector3.Lerp(leftArmEuler, new Vector3(-72f, -68f, 55f), ease);
                            break;
                    }
                    break;
                }

                case BossPhase.Attack:
                {
                    float snap = 1f - Mathf.Pow(1f - _phaseProgress, 3f);
                    switch (_attackKind)
                    {
                        case BossAttackKind.MeleeCombo:
                            if (_isDelayedFinisher)
                            {
                                hipsPos.y = Mathf.Lerp(0.22f, -0.28f, snap);
                                torsoEuler = Vector3.Lerp(new Vector3(-22f, 0f, 0f), new Vector3(36f, 0f, 0f), snap);
                                rightArmEuler = Vector3.Lerp(new Vector3(-168f, 0f, 0f), new Vector3(26f, 0f, 0f), snap);
                                weaponEuler = new Vector3(95f, 0f, 0f);
                            }
                            else
                            {
                                float dirSign = _reverseSweep ? -1f : 1f;
                                torsoEuler = Vector3.Lerp(new Vector3(-10f, 52f * dirSign, 0f), new Vector3(16f, -64f * dirSign, 0f), snap);
                                rightArmEuler = Vector3.Lerp(new Vector3(-118f, 38f * dirSign, -30f * dirSign), new Vector3(28f, -65f * dirSign, 20f * dirSign), snap);
                                weaponEuler = new Vector3(90f, 0f, 45f * dirSign);
                            }
                            break;

                        case BossAttackKind.LeapSlam:
                            // High parabolic leap through the air ending in violent overhead slam
                            float arc = Mathf.Sin(_phaseProgress * Mathf.PI);
                            hipsPos.y = arc * 4.2f - (_phaseProgress > 0.85f ? 0.28f : 0f);
                            float slamSnap = Mathf.Clamp01((_phaseProgress - 0.55f) / 0.45f);
                            torsoEuler = Vector3.Lerp(new Vector3(-18f, 0f, 0f), new Vector3(38f, 0f, 0f), slamSnap);
                            rightArmEuler = Vector3.Lerp(new Vector3(-168f, 0f, 0f), new Vector3(24f, 0f, 0f), slamSnap);
                            leftArmEuler = Vector3.Lerp(new Vector3(-160f, 0f, 0f), new Vector3(16f, 0f, 0f), slamSnap);
                            weaponEuler = Vector3.Lerp(new Vector3(12f, 0f, 0f), new Vector3(94f, 0f, 0f), slamSnap);
                            break;

                        case BossAttackKind.ChargeDash:
                            hipsPos.y = -0.22f;
                            torsoEuler = new Vector3(36f, 0f, 0f);
                            rightArmEuler = new Vector3(-88f, 0f, 0f);
                            weaponEuler = new Vector3(95f, 0f, 0f);
                            break;

                        case BossAttackKind.GroundSlamAoE:
                            hipsPos.y = Mathf.Lerp(0.24f, -0.32f, snap);
                            torsoEuler = Vector3.Lerp(new Vector3(-18f, 0f, 0f), new Vector3(34f, 0f, 0f), snap);
                            rightArmEuler = Vector3.Lerp(new Vector3(-164f, 0f, 0f), new Vector3(18f, 0f, 0f), snap);
                            leftArmEuler = Vector3.Lerp(new Vector3(-156f, 0f, 0f), new Vector3(12f, 0f, 0f), snap);
                            weaponEuler = Vector3.Lerp(new Vector3(15f, 0f, 0f), new Vector3(92f, 0f, 0f), snap);
                            break;

                        case BossAttackKind.BulletBarrage:
                            hipsPos.y = Mathf.Lerp(0.42f, 0.05f, snap);
                            rightArmEuler = new Vector3(-84f, 88f, -65f);
                            leftArmEuler = new Vector3(-84f, -88f, 65f);
                            break;
                    }
                    break;
                }

                case BossPhase.Staggered:
                    // Kneel/hunch broken posture with head bowed & arms dangling
                    float wobble = Mathf.Sin(Time.time * 12f) * (_parryRecoilTimer > 0f ? 8f : 2.5f);
                    hipsPos.y = -0.36f;
                    torsoEuler = new Vector3(26f + wobble, -18f, wobble * 0.5f);
                    headEuler = new Vector3(32f, 0f, 0f);
                    rightArmEuler = new Vector3(22f, -35f, -30f);
                    leftArmEuler = new Vector3(20f, 32f, 28f);
                    break;

                case BossPhase.Defeated:
                    hipsPos.y = -0.75f;
                    hipsEuler = new Vector3(82f, 0f, 0f);
                    break;
            }

            if (_recoilTimer > 0f && _phase != BossPhase.Defeated)
            {
                float kick = (_recoilTimer / 0.12f) * 9f;
                torsoEuler.x -= kick;
            }

            _hips.localPosition = hipsPos;
            _hips.localRotation = Quaternion.Euler(hipsEuler);
            if (_torso != null) _torso.localRotation = Quaternion.Euler(torsoEuler);
            if (_head != null) _head.localRotation = Quaternion.Euler(headEuler);
            if (_leftArm != null) _leftArm.localRotation = Quaternion.Euler(leftArmEuler);
            if (_rightArm != null) _rightArm.localRotation = Quaternion.Euler(rightArmEuler);
            if (_weaponPivot != null) _weaponPivot.localRotation = Quaternion.Euler(weaponEuler);
        }

        private void DriveFallbackCube()
        {
            // Minimal animation when tests instantiate a bare Cube Boss without bone hierarchy
            if (_phase == BossPhase.Staggered)
            {
                transform.localScale = new Vector3(1.1f, 0.78f, 1.1f);
            }
            else if (_phase == BossPhase.Telegraph)
            {
                float s = 1f + _phaseProgress * 0.14f;
                transform.localScale = new Vector3(s, s, s);
            }
            else
            {
                transform.localScale = Vector3.one;
            }
        }

        private void UpdateBodyFlashColors()
        {
            bool flashing = _hitFlashTimer > 0f;
            for (int i = 0; i < _bodyRenderers.Count; i++)
            {
                var r = _bodyRenderers[i];
                if (r == null) continue;

                Color target = _originalBodyColors[i];
                if (_phase == BossPhase.Defeated)
                {
                    target = new Color(0.28f, 0.28f, 0.30f);
                }
                else
                {
                    if (_isPhaseTwo)
                    {
                        target = Color.Lerp(target, new Color(0.88f, 0.14f, 0.20f), 0.38f);
                    }

                    if (_phase == BossPhase.Staggered)
                    {
                        target = Color.Lerp(target, new Color(0.22f, 0.88f, 0.96f), 0.55f);
                    }

                    if (flashing)
                    {
                        target = Color.Lerp(target, Color.white, 0.92f);
                    }
                }

                var mat = r.material;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", target);
                if (mat.HasProperty("_EmissionColor"))
                {
                    if (flashing)
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", Color.white * 0.55f);
                    }
                    else
                    {
                        mat.SetColor("_EmissionColor", Color.black);
                    }
                }
                mat.color = target;
            }
        }

        private void UpdateAccentEmissives()
        {
            bool parryable = _attackKind == BossAttackKind.MeleeCombo || _attackKind == BossAttackKind.ChargeDash;
            Color eyeColor = _isPhaseTwo ? new Color(1.0f, 0.18f, 0.18f) : new Color(0.95f, 0.65f, 0.20f);
            Color bladeTint = new Color(0.25f, 0.12f, 0.20f);
            Color coreTint = _isPhaseTwo ? new Color(1.0f, 0.20f, 0.25f) : new Color(0.55f, 0.25f, 0.92f);

            if (_phase == BossPhase.Telegraph)
            {
                if (parryable)
                {
                    eyeColor = new Color(1.0f, 0.90f, 0.18f);
                    bladeTint = Color.Lerp(bladeTint, new Color(1.0f, 0.82f, 0.15f), 0.45f + _phaseProgress * 0.55f);
                }
                else
                {
                    eyeColor = new Color(1.0f, 0.10f, 0.16f);
                    bladeTint = Color.Lerp(bladeTint, new Color(1.0f, 0.10f, 0.22f), 0.55f + _phaseProgress * 0.45f);
                    coreTint = _attackKind == BossAttackKind.BulletBarrage
                        ? new Color(0.96f, 0.18f, 0.95f)
                        : new Color(1.0f, 0.12f, 0.12f);
                }
            }
            else if (_phase == BossPhase.Staggered)
            {
                eyeColor = new Color(0.25f, 0.95f, 1.0f);
                coreTint = new Color(0.25f, 0.95f, 1.0f);
            }

            ApplyRendererGlow(_eyeLRenderer, eyeColor, 1.8f);
            ApplyRendererGlow(_eyeRRenderer, eyeColor, 1.8f);
            ApplyRendererGlow(_coreRenderer, coreTint, _phase == BossPhase.Telegraph ? 2.2f : 1.1f);
            if (_bladeRenderer != null && _hitFlashTimer <= 0f)
            {
                ApplyRendererGlow(_bladeRenderer, bladeTint, _phase == BossPhase.Telegraph ? 1.5f : 0.4f);
            }
        }

        private static void ApplyRendererGlow(Renderer r, Color col, float emissionIntensity)
        {
            if (r == null) return;
            var mat = r.material;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", col * emissionIntensity);
            }
            mat.color = col;
        }
    }
}

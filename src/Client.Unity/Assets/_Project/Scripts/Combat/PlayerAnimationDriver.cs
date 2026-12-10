using UnityEngine;

namespace AF.Client.Combat
{
    public class PlayerAnimationDriver : MonoBehaviour
    {
        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int ParryHash = Animator.StringToHash("Parry");
        private static readonly int DodgeHash = Animator.StringToHash("Dodge");
        private static readonly int IsDeadHash = Animator.StringToHash("IsDead");

        private Animator _animator;
        private Transform _hips;
        private Transform _spine;
        private Transform _leftArm;
        private Transform _rightArm;
        private Transform _leftLeg;
        private Transform _rightLeg;

        private float _moveSpeed;
        private bool _isParrying;
        private bool _isDead;
        private float _attackTimer;
        private float _dodgeTimer;
        private float _walkPhase;
        private bool _rigResolved;

        private void Awake()
        {
            ResolveAnimatorAndRig();
        }

        public void ResolveAnimatorAndRig()
        {
            _animator = null;
            var animators = GetComponentsInChildren<Animator>(false);
            for (int i = 0; i < animators.Length; i++)
            {
                var candidate = animators[i];
                if (candidate == null) continue;
                if (candidate.isHuman)
                {
                    _animator = candidate;
                    break;
                }
                if (_animator == null)
                {
                    _animator = candidate;
                }
            }

            if (_animator != null)
            {
                _animator.applyRootMotion = false;
            }

            var modelSlot = transform.Find("ModelSlot");
            Transform searchRoot = modelSlot != null ? modelSlot : transform;
            _hips = FindDeepChild(searchRoot, "Hips");
            _spine = FindDeepChild(searchRoot, "Spine");
            _leftArm = FindDeepChild(searchRoot, "LeftArm");
            _rightArm = FindDeepChild(searchRoot, "RightArm");
            _leftLeg = FindDeepChild(searchRoot, "LeftLeg");
            _rightLeg = FindDeepChild(searchRoot, "RightLeg");
            _rigResolved = true;
        }

        public void SetMovementSpeed(float speed)
        {
            _moveSpeed = Mathf.Max(0f, speed);
            EnsureResolved();
            if (_animator != null)
            {
                _animator.SetFloat(MoveSpeedHash, _moveSpeed);
            }
        }

        public void TriggerAttack()
        {
            _attackTimer = 0.28f;
            EnsureResolved();
            if (_animator != null)
            {
                _animator.SetTrigger(AttackHash);
            }
        }

        public void SetParrying(bool isParrying)
        {
            _isParrying = isParrying;
            EnsureResolved();
            if (_animator != null)
            {
                _animator.SetBool(ParryHash, isParrying);
            }
        }

        public void TriggerDodge()
        {
            _dodgeTimer = 0.35f;
            EnsureResolved();
            if (_animator != null)
            {
                _animator.SetTrigger(DodgeHash);
            }
        }

        public void SetDead(bool isDead)
        {
            _isDead = isDead;
            EnsureResolved();
            if (_animator != null)
            {
                _animator.SetBool(IsDeadHash, isDead);
            }
        }

        private void LateUpdate()
        {
            EnsureResolved();

            if (_attackTimer > 0f) _attackTimer = Mathf.Max(0f, _attackTimer - Time.deltaTime);
            if (_dodgeTimer > 0f) _dodgeTimer = Mathf.Max(0f, _dodgeTimer - Time.deltaTime);

            // When a Humanoid avatar (e.g., Mixamo .fbx) is bound inside ModelSlot,
            // let Unity's Humanoid Animator drive all skeleton transforms directly.
            if (_animator != null && _animator.isHuman)
            {
                return;
            }

            DriveProceduralRig();
        }

        private void EnsureResolved()
        {
            if (!_rigResolved || _animator == null)
            {
                ResolveAnimatorAndRig();
            }
            else if (_animator.applyRootMotion)
            {
                _animator.applyRootMotion = false;
            }
        }

        private void DriveProceduralRig()
        {
            if (_hips == null) return;

            if (_isDead)
            {
                _hips.localRotation = Quaternion.Euler(78f, 0f, 0f);
                return;
            }

            if (_moveSpeed > 0.1f)
            {
                _walkPhase += Time.deltaTime * Mathf.Clamp(_moveSpeed * 1.9f, 5f, 14f);
            }
            else
            {
                _walkPhase = Mathf.Lerp(_walkPhase, 0f, Time.deltaTime * 8f);
            }

            float swing = _moveSpeed > 0.1f ? Mathf.Sin(_walkPhase) * 34f : 0f;
            float bob = _moveSpeed > 0.1f ? Mathf.Abs(Mathf.Sin(_walkPhase)) * 0.045f : Mathf.Sin(Time.time * 2.2f) * 0.015f;

            Vector3 hipsPos = _hips.localPosition;
            hipsPos.y = 0.90f + bob;
            _hips.localPosition = hipsPos;

            if (_dodgeTimer > 0f)
            {
                float progress = 1f - (_dodgeTimer / 0.35f);
                _hips.localRotation = Quaternion.Euler(Mathf.Sin(progress * Mathf.PI) * 32f, 0f, 0f);
            }
            else
            {
                _hips.localRotation = Quaternion.identity;
            }

            if (_leftLeg != null) _leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            if (_rightLeg != null) _rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);

            if (_leftArm != null)
            {
                if (_isParrying)
                {
                    _leftArm.localRotation = Quaternion.Euler(-72f, 38f, -15f);
                }
                else
                {
                    _leftArm.localRotation = Quaternion.Euler(-swing * 0.7f, 0f, 8f);
                }
            }

            if (_rightArm != null)
            {
                if (_attackTimer > 0f)
                {
                    float t = 1f - (_attackTimer / 0.28f);
                    float slashAngle = Mathf.Lerp(-105f, 45f, t);
                    _rightArm.localRotation = Quaternion.Euler(slashAngle, -22f, -10f);
                }
                else
                {
                    _rightArm.localRotation = Quaternion.Euler(swing * 0.7f - 10f, 0f, -8f);
                }
            }

            if (_spine != null)
            {
                float torsoTwist = _attackTimer > 0f ? -18f : (_isParrying ? 14f : Mathf.Sin(_walkPhase) * 5f);
                _spine.localRotation = Quaternion.Euler(0f, torsoTwist, 0f);
            }
        }

        private static Transform FindDeepChild(Transform parent, string targetName)
        {
            if (parent == null) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child.name == targetName) return child;
                var found = FindDeepChild(child, targetName);
                if (found != null) return found;
            }
            return null;
        }
    }
}

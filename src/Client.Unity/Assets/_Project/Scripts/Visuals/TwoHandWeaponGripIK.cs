using System;
using UnityEngine;

namespace AF.Client.Visuals
{
    /// <summary>
    /// Applies Humanoid LeftHand IK onto a two-handed weapon's lower hilt grip when active.
    /// Must sit on the same GameObject as the Humanoid Animator so Unity invokes OnAnimatorIK.
    /// </summary>
    public class TwoHandWeaponGripIK : MonoBehaviour
    {
        private Animator _animator;
        private Transform _leftHandGrip;
        private Transform _leftShoulder;
        private Func<bool> _shouldApply;
        private float _weight;

        public float CurrentWeight => _weight;
        public Transform LeftHandGrip => _leftHandGrip;

        public void Configure(Transform leftHandGrip, Func<bool> shouldApply)
        {
            _leftHandGrip = leftHandGrip;
            _shouldApply = shouldApply;
            if (_animator == null)
            {
                TryGetComponent(out _animator);
            }
            ResolveLeftShoulder();
        }

        private void Awake()
        {
            TryGetComponent(out _animator);
            ResolveLeftShoulder();
        }

        private void ResolveLeftShoulder()
        {
            if (_animator != null && _animator.isHuman)
            {
                _leftShoulder = _animator.GetBoneTransform(HumanBodyBones.LeftShoulder)
                                ?? _animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            }
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (_animator == null || !_animator.isHuman || _leftHandGrip == null)
            {
                return;
            }

            bool active = _leftHandGrip.gameObject.activeInHierarchy && (_shouldApply == null || _shouldApply());
            float targetWeight = active ? 1f : 0f;
            _weight = Time.deltaTime > 0f
                ? Mathf.MoveTowards(_weight, targetWeight, Time.deltaTime * 12f)
                : targetWeight;

            _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, _weight);
            _animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, _weight);

            if (_leftShoulder != null)
            {
                _animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, _weight * 0.55f);
            }

            if (_weight > 0.001f)
            {
                _animator.SetIKPosition(AvatarIKGoal.LeftHand, _leftHandGrip.position);
                _animator.SetIKRotation(AvatarIKGoal.LeftHand, _leftHandGrip.rotation);
                if (_leftShoulder != null)
                {
                    Transform root = _animator.transform;
                    Vector3 elbowHint = _leftShoulder.position
                                        - root.right * 0.28f
                                        - root.up * 0.22f
                                        + root.forward * 0.12f;
                    _animator.SetIKHintPosition(AvatarIKHint.LeftElbow, elbowHint);
                }
            }
        }
    }
}

using AF.Client.Visuals;
using AF.Shared.Enums;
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
        private static readonly int WeaponKindHash = Animator.StringToHash("WeaponKind");
        private static readonly int ComboIndexHash = Animator.StringToHash("ComboIndex");
        private static readonly int IsDrinkingHash = Animator.StringToHash("IsDrinking");
        private static readonly int FishingModeHash = Animator.StringToHash("FishingMode");
        private static readonly int FarmActionHash = Animator.StringToHash("FarmAction");
        private static readonly int LifeActionKindHash = Animator.StringToHash("LifeActionKind");
        private static readonly int IsChargedHash = Animator.StringToHash("IsCharged");
        private static readonly int DodgeBackHash = Animator.StringToHash("DodgeBack");
        private static readonly int DodgeLeftHash = Animator.StringToHash("DodgeLeft");
        private static readonly int DodgeRightHash = Animator.StringToHash("DodgeRight");
        private static readonly int IdleVariantHash = Animator.StringToHash("IdleVariant");
        private static readonly int IsBlockingHash = Animator.StringToHash("IsBlocking");
        private static readonly int BlockImpactHash = Animator.StringToHash("BlockImpact");
        private static readonly int IsStunnedHash = Animator.StringToHash("IsStunned");
        private static readonly int IsKnockedDownHash = Animator.StringToHash("IsKnockedDown");
        private static readonly int IsGettingUpHash = Animator.StringToHash("IsGettingUp");
        private static readonly int IsDrawingBowHash = Animator.StringToHash("IsDrawingBow");
        private static readonly int IsLockedOnHash = Animator.StringToHash("IsLockedOn");
        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveYHash = Animator.StringToHash("MoveY");
        private static readonly int LocomotionSpeedMultHash = Animator.StringToHash("LocomotionSpeedMult");
        private static readonly int IsAttackingHash = Animator.StringToHash("IsAttacking");
        private static readonly int HitFlinchHash = Animator.StringToHash("HitFlinch");
        private static readonly int IsChargingHash = Animator.StringToHash("IsCharging");
        private static readonly int ChargeProgressHash = Animator.StringToHash("ChargeProgress");
        private static readonly int IsChargeReadyHash = Animator.StringToHash("IsChargeReady");

        public const float IdleVariantInitialDelaySec = 5.0f;
        public const float IdleVariantRestIntervalSec = 10.0f;
        private const float IdleVariantClipDurationSec = 5.15f;

        private Animator _animator;
        private Transform _hips;
        private Transform _spine;
        private Transform _leftArm;
        private Transform _rightArm;
        private Transform _leftLeg;
        private Transform _rightLeg;
        private Transform _humanSpine;
        private Transform _humanChest;
        private float _bowMoveYawWeight;

        private float _moveSpeed;
        private bool _isParrying;
        private bool _isBlocking;
        private bool _isStunned;
        private bool _isKnockedDown;
        private bool _isGettingUp;
        private int _activeWeaponKind;
        private bool _isDead;
        private bool _isCharging;
        private bool _isDrawingBow;
        private bool _isDrinkingFlask;
        private float _attackTimer;
        private bool _hasExternalAttackState;
        private bool _externalIsAttacking;
        private float _attackDuration = 0.28f;
        private int _comboIndex;
        private WeaponArchetype _attackArchetype = WeaponArchetype.LightSword;
        private bool _attackWasCharged;
        private float _dodgeTimer;
        private float _farmActionTimer;
        private float _farmActionDuration = 0.30f;
        private int _farmActionType; // 0=Plant, 1=Water, 2=HarvestSweep, 3=Chop
        private int _fishingAnimMode; // 0=None, 1=CastWindup, 2=WaitHold, 3=ReelStrain, 4=Celebrate
        private float _walkPhase;
        private bool _rigResolved;
        private float _idleStillTimer;
        private float _idleNextThreshold = IdleVariantInitialDelaySec;
        private float _idleVariantPlayTimer;

        public int IdleVariantTriggerCount { get; private set; }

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
                _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            var modelSlot = transform.Find("ModelSlot");
            Transform searchRoot = modelSlot != null ? modelSlot : transform;
            _hips = FindDeepChild(searchRoot, "Hips");
            _spine = FindDeepChild(searchRoot, "Spine");
            _leftArm = FindDeepChild(searchRoot, "LeftArm");
            _rightArm = FindDeepChild(searchRoot, "RightArm");
            _leftLeg = FindDeepChild(searchRoot, "LeftLeg");
            _rightLeg = FindDeepChild(searchRoot, "RightLeg");
            _humanSpine = (_animator != null && _animator.isHuman) ? _animator.GetBoneTransform(HumanBodyBones.Spine) : null;
            _humanChest = (_animator != null && _animator.isHuman)
                ? (_animator.GetBoneTransform(HumanBodyBones.UpperChest) ?? _animator.GetBoneTransform(HumanBodyBones.Chest))
                : null;
            _rigResolved = true;
        }

        public void SetMovementSpeed(float speed)
        {
            _moveSpeed = Mathf.Max(0f, speed);
            EnsureResolved();
            if (_animator != null)
            {
                float naturalSpeed = _moveSpeed <= 2.2f
                    ? 2.20f
                    : (_moveSpeed <= 5.2f
                        ? Mathf.Lerp(2.20f, 4.65f, (_moveSpeed - 2.2f) / 3.0f)
                        : Mathf.Lerp(4.65f, 5.85f, Mathf.Clamp01((_moveSpeed - 5.2f) / 2.4f)));
                float speedMult = _moveSpeed > 0.15f ? Mathf.Clamp(_moveSpeed / naturalSpeed, 0.75f, 1.38f) : 1.0f;
                _animator.SetFloat(LocomotionSpeedMultHash, speedMult);

                if (Application.isPlaying && Time.deltaTime > 0f)
                {
                    _animator.SetFloat(MoveSpeedHash, _moveSpeed, 0.14f, Time.deltaTime);
                }
                else
                {
                    _animator.SetFloat(MoveSpeedHash, _moveSpeed);
                }
            }
        }

        public void SetMovementSpeedImmediate(float speed)
        {
            _moveSpeed = Mathf.Max(0f, speed);
            EnsureResolved();
            if (_animator != null)
            {
                _animator.SetFloat(LocomotionSpeedMultHash, 1.0f);
                _animator.SetFloat(MoveSpeedHash, _moveSpeed);
            }
        }

        public void TriggerHitFlinch()
        {
            ResetIdleVariantCycle();
            EnsureResolved();
            if (_animator != null)
            {
                _animator.SetTrigger(HitFlinchHash);
            }
        }

        public void TriggerAttack()
        {
            TriggerAttack(0, WeaponArchetype.LightSword, false, false);
        }

        public void TriggerAttack(int comboIndex, WeaponArchetype archetype, bool isCharged)
        {
            TriggerAttack(comboIndex, archetype, isCharged, false);
        }

        public void TriggerAttack(int comboIndex, WeaponArchetype archetype, bool isCharged, bool isBow)
        {
            _comboIndex = Mathf.Clamp(comboIndex, 0, 2);
            _attackArchetype = archetype;
            _attackWasCharged = isCharged;
            _attackDuration = archetype == WeaponArchetype.HeavyGreatsword
                ? (isCharged ? 0.82f : 0.68f)
                : (archetype == WeaponArchetype.RangedBowStaff ? 0.32f : 0.42f);
            _attackTimer = _attackDuration;
            _externalIsAttacking = true;
            ResetIdleVariantCycle();
            EnsureResolved();
            if (_animator != null)
            {
                int weaponKind = archetype == WeaponArchetype.HeavyGreatsword
                    ? 1
                    : (archetype == WeaponArchetype.RangedBowStaff ? (isBow ? 3 : 2) : 0);
                _animator.SetInteger(WeaponKindHash, weaponKind);
                _animator.SetInteger(ComboIndexHash, _comboIndex);
                _animator.SetBool(IsChargedHash, isCharged);
                _animator.SetBool(IsAttackingHash, true);
                _animator.SetTrigger(AttackHash);
            }
        }

        public void SetAttacking(bool isAttacking)
        {
            _hasExternalAttackState = true;
            _externalIsAttacking = isAttacking;
            if (!isAttacking)
            {
                _attackTimer = 0f;
            }
            EnsureResolved();
            if (_animator != null)
            {
                _animator.SetBool(IsAttackingHash, isAttacking);
            }
        }

        public void SetCharging(bool isCharging)
        {
            SetCharging(isCharging, isCharging ? 1f : 0f, false);
        }

        public void SetCharging(bool isCharging, float chargeProgress01, bool isChargeReady)
        {
            _isCharging = isCharging;
            if (isCharging) ResetIdleVariantCycle();
            EnsureResolved();
            if (_animator != null)
            {
                _animator.SetBool(IsChargingHash, isCharging);
                _animator.SetFloat(ChargeProgressHash, Mathf.Clamp01(chargeProgress01));
                _animator.SetBool(IsChargeReadyHash, isCharging && isChargeReady);
            }
        }

        public void SetDrinkingFlask(bool isDrinking)
        {
            _isDrinkingFlask = isDrinking;
            if (isDrinking) ResetIdleVariantCycle();
            EnsureResolved();
            if (_animator != null)
            {
                _animator.SetBool(IsDrinkingHash, isDrinking);
            }
        }

        public void SetActiveWeaponKind(WeaponArchetype archetype, bool isBow = false)
        {
            int kind = archetype == WeaponArchetype.HeavyGreatsword
                ? 1
                : (archetype == WeaponArchetype.RangedBowStaff ? (isBow ? 3 : 2) : 0);
            if (kind != 0)
            {
                ResetIdleVariantCycle();
            }

            _activeWeaponKind = kind;
            EnsureResolved();
            if (_animator != null && _attackTimer <= 0f)
            {
                _animator.SetInteger(WeaponKindHash, kind);
            }
        }

        public void SetDrawingBow(bool isDrawingBow)
        {
            _isDrawingBow = isDrawingBow;
            if (isDrawingBow) ResetIdleVariantCycle();
            EnsureResolved();
            if (_animator != null)
            {
                _animator.SetBool(IsDrawingBowHash, isDrawingBow);
            }
        }

        public void SetStrafeState(bool isLockedOn, float moveX, float moveY)
        {
            EnsureResolved();
            if (_animator == null) return;
            _animator.SetBool(IsLockedOnHash, isLockedOn);
            float clampedX = Mathf.Clamp(moveX, -1f, 1f);
            float clampedY = Mathf.Clamp(moveY, -1f, 1f);
            if (Application.isPlaying && Time.deltaTime > 0f)
            {
                _animator.SetFloat(MoveXHash, clampedX, 0.12f, Time.deltaTime);
                _animator.SetFloat(MoveYHash, clampedY, 0.12f, Time.deltaTime);
            }
            else
            {
                _animator.SetFloat(MoveXHash, clampedX);
                _animator.SetFloat(MoveYHash, clampedY);
            }
        }

        public void SetParrying(bool isParrying)
        {
            _isParrying = isParrying;
            if (isParrying) ResetIdleVariantCycle();
            EnsureResolved();
            if (_animator != null)
            {
                _animator.SetBool(ParryHash, isParrying);
            }
        }

        public void SetBlocking(bool isBlocking)
        {
            _isBlocking = isBlocking;
            if (isBlocking) ResetIdleVariantCycle();
            EnsureResolved();
            if (_animator != null)
            {
                _animator.SetBool(IsBlockingHash, isBlocking);
            }
        }

        public void TriggerBlockImpact()
        {
            ResetIdleVariantCycle();
            EnsureResolved();
            if (_animator != null)
            {
                _animator.SetTrigger(BlockImpactHash);
            }
        }

        public void SetStunned(bool isStunned)
        {
            _isStunned = isStunned;
            if (isStunned) ResetIdleVariantCycle();
            EnsureResolved();
            if (_animator != null)
            {
                _animator.SetBool(IsStunnedHash, isStunned);
            }
        }

        public void SetKnockdownState(bool isKnockedDown, bool isGettingUp)
        {
            _isKnockedDown = isKnockedDown;
            _isGettingUp = isGettingUp;
            if (isKnockedDown || isGettingUp) ResetIdleVariantCycle();
            EnsureResolved();
            if (_animator != null)
            {
                _animator.SetBool(IsKnockedDownHash, isKnockedDown);
                _animator.SetBool(IsGettingUpHash, isGettingUp);
            }
        }

        public void SetFishingAnimMode(int mode)
        {
            _fishingAnimMode = Mathf.Clamp(mode, 0, 4);
            if (_fishingAnimMode > 0) ResetIdleVariantCycle();
            EnsureResolved();
            if (_animator != null)
            {
                _animator.SetInteger(FishingModeHash, _fishingAnimMode);
            }
            if (TryGetComponent<HaonAvatarController>(out var haon))
            {
                haon.SetPersistentTool(_fishingAnimMode > 0 ? HaonToolKind.FishingRod : HaonToolKind.None);
            }
        }

        public void TriggerDodge()
        {
            TriggerDodge(0);
        }

        public void TriggerDodge(bool isBackward)
        {
            TriggerDodge(isBackward ? 1 : 0);
        }

        public void TriggerDodge(int dodgeDir)
        {
            _dodgeTimer = 0.35f;
            _attackTimer = 0f;
            _externalIsAttacking = false;
            ResetIdleVariantCycle();
            EnsureResolved();
            if (_animator != null)
            {
                _animator.SetBool(IsAttackingHash, false);
                int triggerHash = dodgeDir switch
                {
                    1 => DodgeBackHash,
                    2 => DodgeLeftHash,
                    3 => DodgeRightHash,
                    _ => DodgeHash
                };
                _animator.SetTrigger(triggerHash);
            }
        }

        public void TriggerFarmAction(int actionType)
        {
            // 0=Plant, 1=Water, 2=Harvest, 3=Chop, 4=Pickaxe, 5=ChestOpen, 6=GenericPick
            _farmActionType = Mathf.Clamp(actionType, 0, 6);
            float lockDuration = _farmActionType switch
            {
                0 => 2.00f,
                1 => 2.55f,
                2 => 1.80f,
                3 => 0.85f,
                4 => 0.85f,
                5 => 0.65f,
                _ => 0.85f
            };
            _farmActionDuration = lockDuration;
            _farmActionTimer = _farmActionDuration;
            ResetIdleVariantCycle();
            SetMovementSpeedImmediate(0f);

            if (TryGetComponent<PlayerCombatController>(out var combat))
            {
                combat.LockForLifeAction(lockDuration);
            }

            if (_animator != null)
            {
                _animator.SetInteger(LifeActionKindHash, _farmActionType);
                _animator.SetTrigger(FarmActionHash);
            }

            if (TryGetComponent<HaonAvatarController>(out var haon))
            {
                if (_farmActionType == 0) haon.ShowTemporaryTool(HaonToolKind.Shovel, lockDuration);
                else if (_farmActionType == 1) haon.ShowTemporaryTool(HaonToolKind.WateringCan, lockDuration);
                else if (_farmActionType == 3) haon.ShowTemporaryTool(HaonToolKind.Axe, lockDuration);
                else if (_farmActionType == 4) haon.ShowTemporaryTool(HaonToolKind.Pickaxe, lockDuration);
            }
        }

        public void SetDead(bool isDead)
        {
            _isDead = isDead;
            if (isDead) ResetIdleVariantCycle();
            EnsureResolved();
            if (_animator != null)
            {
                _animator.SetBool(IsDeadHash, isDead);
            }
        }

        private void ResetIdleVariantCycle()
        {
            _idleStillTimer = 0f;
            _idleVariantPlayTimer = 0f;
            _idleNextThreshold = IdleVariantInitialDelaySec;
        }

        private void UpdateIdleVariantScheduler(float dt)
        {
            bool completelyIdle = _moveSpeed <= 0.1f
                                  && !_isParrying
                                  && !_isBlocking
                                  && !_isStunned
                                  && !_isKnockedDown
                                  && !_isGettingUp
                                  && _activeWeaponKind == 0
                                  && !_isDead
                                  && !_isCharging
                                  && !_isDrawingBow
                                  && !_isDrinkingFlask
                                  && _attackTimer <= 0f
                                  && _dodgeTimer <= 0f
                                  && _farmActionTimer <= 0f
                                  && _fishingAnimMode == 0;
            if (!completelyIdle)
            {
                ResetIdleVariantCycle();
                return;
            }

            if (_idleVariantPlayTimer > 0f)
            {
                _idleVariantPlayTimer = Mathf.Max(0f, _idleVariantPlayTimer - dt);
                return;
            }

            _idleStillTimer += dt;
            if (_idleStillTimer >= _idleNextThreshold)
            {
                _idleStillTimer = 0f;
                _idleNextThreshold = IdleVariantRestIntervalSec;
                _idleVariantPlayTimer = IdleVariantClipDurationSec;
                IdleVariantTriggerCount++;
                _animator?.SetTrigger(IdleVariantHash);
            }
        }

        private void LateUpdate()
        {
            EnsureResolved();

            if (CombatFeedbackManager.IsHitstopActive)
            {
                if (_animator != null) _animator.speed = 0f;
                return;
            }
            else if (_animator != null)
            {
                if (_attackTimer > 0f && _attackArchetype != WeaponArchetype.RangedBowStaff)
                {
                    float p = 1f - (_attackTimer / Mathf.Max(0.05f, _attackDuration));
                    float speedMult = _attackArchetype == WeaponArchetype.HeavyGreatsword
                        ? (p < 0.34f ? 0.68f : (p < 0.62f ? 1.58f : 0.76f))
                        : (p < 0.26f ? 0.95f : (p < 0.62f ? 1.18f : 0.92f));
                    _animator.speed = speedMult;
                }
                else if (_animator.speed != 1f)
                {
                    _animator.speed = 1f;
                }
            }

            if (_attackTimer > 0f) _attackTimer = Mathf.Max(0f, _attackTimer - Time.deltaTime);
            if (_animator != null)
            {
                bool isAttackingNow = _hasExternalAttackState ? _externalIsAttacking : (_attackTimer > 0f);
                _animator.SetBool(IsAttackingHash, isAttackingNow);
            }
            if (_dodgeTimer > 0f) _dodgeTimer = Mathf.Max(0f, _dodgeTimer - Time.deltaTime);
            if (_farmActionTimer > 0f) _farmActionTimer = Mathf.Max(0f, _farmActionTimer - Time.deltaTime);
            UpdateIdleVariantScheduler(Time.deltaTime);

            // When a Humanoid avatar (e.g., Mixamo .fbx / Kevin Iglesias) is bound inside ModelSlot,
            // align UpperBody bow aim yaw smoothly when walking+drawing (standing uses full-body Base Layer rotation).
            if (_animator != null && _animator.isHuman)
            {
                bool shouldAlignMovingBow = _activeWeaponKind == 3
                                            && _moveSpeed > 0.1f
                                            && (_isDrawingBow || (_attackTimer > 0f && _attackArchetype == WeaponArchetype.RangedBowStaff));
                float targetYawWeight = shouldAlignMovingBow ? 1f : 0f;
                _bowMoveYawWeight = Time.deltaTime > 0f
                    ? Mathf.MoveTowards(_bowMoveYawWeight, targetYawWeight, Time.deltaTime * 12f)
                    : targetYawWeight;

                if (_bowMoveYawWeight > 0.001f && _humanSpine != null)
                {
                    float totalYaw = 72f * _bowMoveYawWeight;
                    if (_humanChest != null)
                    {
                        Quaternion halfYaw = Quaternion.AngleAxis(totalYaw * 0.5f, transform.up);
                        _humanSpine.rotation = halfYaw * _humanSpine.rotation;
                        _humanChest.rotation = halfYaw * _humanChest.rotation;
                    }
                    else
                    {
                        _humanSpine.rotation = Quaternion.AngleAxis(totalYaw, transform.up) * _humanSpine.rotation;
                    }
                }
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
                _hips.localRotation = Quaternion.Euler(Mathf.Sin(progress * Mathf.PI) * 36f, 0f, 0f);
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
                    _leftArm.localRotation = Quaternion.Euler(-76f, 42f, -15f);
                }
                else if (_isDrinkingFlask)
                {
                    _leftArm.localRotation = Quaternion.Euler(-95f, 32f, 20f);
                }
                else if (_attackArchetype == WeaponArchetype.RangedBowStaff && _attackTimer > 0f)
                {
                    _leftArm.localRotation = Quaternion.Euler(-84f, 12f, 8f);
                }
                else if (_fishingAnimMode == 3)
                {
                    _leftArm.localRotation = Quaternion.Euler(-70f + Mathf.Sin(Time.unscaledTime * 16f) * 7f, 22f, 12f);
                }
                else if (_fishingAnimMode == 4)
                {
                    _leftArm.localRotation = Quaternion.Euler(-150f, 0f, 18f);
                }
                else
                {
                    _leftArm.localRotation = Quaternion.Euler(-swing * 0.7f, 0f, 8f);
                }
            }

            if (_rightArm != null)
            {
                if (_isCharging)
                {
                    _rightArm.localRotation = Quaternion.Euler(-135f, -15f, -20f);
                }
                else if (_attackTimer > 0f)
                {
                    float t = 1f - (_attackTimer / Mathf.Max(0.05f, _attackDuration));
                    if (_attackArchetype == WeaponArchetype.RangedBowStaff)
                    {
                        float recoil = Mathf.Lerp(-92f, -72f, 1f - Mathf.Pow(1f - t, 3f));
                        _rightArm.localRotation = Quaternion.Euler(recoil, -8f, -5f);
                    }
                    else
                    {
                        // Snappy ease-out-expo swing with brief anticipation
                        float snap = t < 0.18f ? 0f : 1f - Mathf.Pow(1f - ((t - 0.18f) / 0.82f), 3.2f);
                        if (_comboIndex == 1)
                        {
                            float slashAngle = Mathf.Lerp(58f, -118f, snap);
                            _rightArm.localRotation = Quaternion.Euler(slashAngle, 28f, 14f);
                        }
                        else if (_comboIndex == 2 || _attackWasCharged)
                        {
                            float slamAngle = Mathf.Lerp(-152f, 40f, snap);
                            _rightArm.localRotation = Quaternion.Euler(slamAngle, 0f, 0f);
                        }
                        else
                        {
                            float slashAngle = Mathf.Lerp(-112f, 52f, snap);
                            _rightArm.localRotation = Quaternion.Euler(slashAngle, -24f, -12f);
                        }
                    }
                }
                else if (_farmActionTimer > 0f)
                {
                    float ft = 1f - (_farmActionTimer / Mathf.Max(0.05f, _farmActionDuration));
                    float arc = Mathf.Sin(ft * Mathf.PI);
                    if (_farmActionType == 1) // Watering tilt
                    {
                        _rightArm.localRotation = Quaternion.Euler(-78f * arc, -18f, -10f);
                    }
                    else if (_farmActionType == 2) // Harvest sweep
                    {
                        _rightArm.localRotation = Quaternion.Euler(-45f, Mathf.Lerp(-55f, 75f, ft), -15f);
                    }
                    else if (_farmActionType == 3) // Chop / mine
                    {
                        _rightArm.localRotation = Quaternion.Euler(Mathf.Lerp(-125f, 35f, ft), 0f, 0f);
                    }
                    else // Plant crouch toss
                    {
                        _rightArm.localRotation = Quaternion.Euler(-52f * arc, 12f, -6f);
                    }
                }
                else if (_fishingAnimMode > 0)
                {
                    if (_fishingAnimMode == 1) _rightArm.localRotation = Quaternion.Euler(-138f, 0f, -8f);
                    else if (_fishingAnimMode == 2) _rightArm.localRotation = Quaternion.Euler(-58f + Mathf.Sin(Time.unscaledTime * 2.5f) * 3f, -8f, -6f);
                    else if (_fishingAnimMode == 3) _rightArm.localRotation = Quaternion.Euler(-74f + Mathf.Sin(Time.unscaledTime * 18f) * 9f, -12f, -10f);
                    else _rightArm.localRotation = Quaternion.Euler(-152f, 0f, -16f);
                }
                else
                {
                    _rightArm.localRotation = Quaternion.Euler(swing * 0.7f - 10f, 0f, -8f);
                }
            }

            if (_spine != null)
            {
                float torsoTwist = _attackTimer > 0f
                    ? (_comboIndex == 1 ? 22f : -22f)
                    : (_farmActionTimer > 0f ? (_farmActionType == 2 ? Mathf.Sin((1f - _farmActionTimer / _farmActionDuration) * Mathf.PI) * 28f : 0f)
                        : (_isParrying ? 16f : (_isCharging ? -14f : (_fishingAnimMode == 3 ? Mathf.Sin(Time.unscaledTime * 11f) * 6f : Mathf.Sin(_walkPhase) * 5f))));
                float farmLean = _farmActionTimer > 0f ? Mathf.Sin((1f - _farmActionTimer / _farmActionDuration) * Mathf.PI) * 18f : 0f;
                float fishLean = _fishingAnimMode == 3 ? -14f : (_fishingAnimMode == 1 ? -10f : 0f);
                float sprintLean = (_moveSpeed > 8.5f && _attackTimer <= 0f && !_isParrying && !_isCharging && !_isDrinkingFlask) ? 14f : 0f;
                float pitchLean = fishLean != 0f ? fishLean : Mathf.Max(sprintLean, farmLean);
                _spine.localRotation = Quaternion.Euler(pitchLean, torsoTwist, 0f);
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

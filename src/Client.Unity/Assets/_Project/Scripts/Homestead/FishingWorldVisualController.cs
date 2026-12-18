using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.Visuals;
using AF.Shared.Enums;
using TMPro;
using UnityEngine;

namespace AF.Client.Homestead
{
    public enum FishingVisualPhase
    {
        Idle = 0,
        CastAim = 1,
        BobberWait = 2,
        BiteActive = 3,
        Reeling = 4,
        CatchCelebrate = 5
    }

    public class FishingWorldVisualController : MonoBehaviour
    {
        public static FishingWorldVisualController Instance { get; private set; }

        [SerializeField] private Vector3 pondCenterLocal = new Vector3(-1.4f, 0.08f, 0f);
        [SerializeField] private Vector3 whirlpoolLocal = new Vector3(-2.6f, 0.09f, 1.4f);

        private GameObject _whirlpoolVisual;
        private Material _whirlpoolMat;
        private bool _whirlpoolActive;
        private float _whirlpoolTimer = 18f;
        private float _whirlpoolSpin;

        private Transform _playerTransform;
        private PlayerAnimationDriver _playerAnim;
        private HaonAvatarController _playerHaon;
        private GameObject _rodVisual;
        private GameObject _bobberVisual;
        private GameObject _fishShadowVisual;
        private GameObject _biteExclaimObj;
        private TextMeshPro _biteExclaimTmp;
        private LineRenderer _lineRenderer;
        private Material _rodMat;
        private Material _bobberMat;
        private Material _lineMat;
        private Material _shadowMat;

        private FishingVisualPhase _phase = FishingVisualPhase.Idle;
        private Vector3 _bobberBaseWorld;
        private Vector3 _castStartWorld;
        private float _phaseTimer;
        private float _nibbleDipTimer;
        private float _shadowApproach01;
        private Vector3 _shadowStartWorld;

        // Reeling tension & splashes
        private float _reelTension01;
        private bool _reelInsideBar = true;
        private float _reelSplashTimer;
        private float _celebrateTimer;

        // Leaping fish
        private GameObject _leapingFish;
        private float _leapElapsed;
        private float _leapDuration = 1.15f;
        private Vector3 _leapStart;
        private Vector3 _leapEnd;

        public bool HasActiveWhirlpool => _whirlpoolActive;
        public FishingVisualPhase CurrentPhase => _phase;
        public float CurrentShadowApproach01 => _shadowApproach01;
        public float CurrentReelTension01 => _reelTension01;
        public bool IsFloatingLegacyRodActive => _rodVisual != null && _rodVisual.activeSelf;
        public Vector3 CurrentLineStartWorld => _lineRenderer != null && _lineRenderer.positionCount > 0 ? _lineRenderer.GetPosition(0) : Vector3.zero;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                return;
            }
            Instance = this;
            EnsureWhirlpoolVisual();
            SetWhirlpoolState(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            CleanupMaterials();
        }

        private void Update()
        {
            if (!_whirlpoolActive)
            {
                _whirlpoolTimer -= Time.deltaTime;
                if (_whirlpoolTimer <= 0f)
                {
                    SetWhirlpoolState(true);
                    _whirlpoolTimer = 28f;
                }
            }
            else
            {
                _whirlpoolTimer -= Time.deltaTime;
                if (_whirlpoolTimer <= 0f)
                {
                    SetWhirlpoolState(false);
                    _whirlpoolTimer = 22f;
                }
            }

            if (_whirlpoolActive && _whirlpoolVisual != null)
            {
                _whirlpoolSpin += Time.deltaTime * 110f;
                float pulse = 1.0f + 0.14f * Mathf.Sin(Time.time * 4.2f);
                _whirlpoolVisual.transform.localRotation = Quaternion.Euler(0f, _whirlpoolSpin, 0f);
                _whirlpoolVisual.transform.localScale = new Vector3(1.5f * pulse, 0.16f, 1.5f * pulse);
            }

            UpdateActiveFishingVisuals();
            UpdateLeapingFish();
        }

        private void LateUpdate()
        {
            if (_phase != FishingVisualPhase.Idle && _phase != FishingVisualPhase.CatchCelebrate)
            {
                UpdateBezierFishingLine();
            }
        }

        public void ForceSpawnWhirlpool()
        {
            EnsureWhirlpoolVisual();
            SetWhirlpoolState(true);
            _whirlpoolTimer = 35f;
            if (GameSessionState.Instance != null)
            {
                string msg = LocalizationManager.Get("status.WHIRLPOOL_SPAWNED");
                GameSessionState.Instance.SetStatus(msg);
                GameSessionState.Instance.PushToast(msg);
            }
            AudioSettingsManager.PlayWaterSplash();
        }

        public void SetPhase(
            FishingVisualPhase phase,
            Transform playerTransform = null,
            FishingCastZone castZone = FishingCastZone.Shallow,
            float castPower = 0.5f)
        {
            ResolvePlayerRefs(playerTransform);

            _phase = phase;
            _phaseTimer = 0f;

            if (phase == FishingVisualPhase.Idle)
            {
                EndFishingVisuals();
                return;
            }

            EnsureActiveRodAndBobber();
            OrientPlayerTowardPond();

            Vector3 pondFocus = transform.TransformPoint(pondCenterLocal);
            TopDownCameraFollow.Instance?.SetFishingFocus(true, pondFocus);

            if (phase == FishingVisualPhase.CastAim)
            {
                _playerAnim?.SetFishingAnimMode(1);
                if (_bobberVisual != null) _bobberVisual.SetActive(false);
                if (_fishShadowVisual != null) _fishShadowVisual.SetActive(false);
                if (_biteExclaimObj != null) _biteExclaimObj.SetActive(false);
                if (_lineRenderer != null) _lineRenderer.enabled = false;
                _reelTension01 = 0f;
                _reelInsideBar = true;
            }
            else if (phase == FishingVisualPhase.BobberWait)
            {
                _playerAnim?.SetFishingAnimMode(2);
                Vector3 targetLocal = castZone switch
                {
                    FishingCastZone.Whirlpool when _whirlpoolActive => whirlpoolLocal,
                    FishingCastZone.Deep => pondCenterLocal + new Vector3(-1.4f, 0f, Random.Range(-1.2f, 1.2f)),
                    _ => pondCenterLocal + new Vector3(-0.35f - Mathf.Clamp01(castPower) * 0.9f, 0f, Random.Range(-0.9f, 0.9f))
                };
                _bobberBaseWorld = transform.TransformPoint(targetLocal);
                _castStartWorld = GetRodTipWorld();
                if (_bobberVisual != null)
                {
                    _bobberVisual.SetActive(true);
                    _bobberVisual.transform.position = _castStartWorld;
                }
                if (_biteExclaimObj != null) _biteExclaimObj.SetActive(false);
                if (_lineRenderer != null) _lineRenderer.enabled = true;

                // Spawn approaching fish shadow out in deeper water
                _shadowApproach01 = 0f;
                _shadowStartWorld = _bobberBaseWorld + new Vector3(-2.4f, -0.09f, Random.Range(-1.3f, 1.3f));
                if (_fishShadowVisual != null)
                {
                    _fishShadowVisual.SetActive(true);
                    _fishShadowVisual.transform.position = _shadowStartWorld;
                }
                AudioSettingsManager.PlayFishingCast();
            }
            else if (phase == FishingVisualPhase.BiteActive)
            {
                _playerAnim?.SetFishingAnimMode(2);
                _shadowApproach01 = 1f;
                if (_fishShadowVisual != null) _fishShadowVisual.SetActive(false);
                if (_biteExclaimObj != null)
                {
                    _biteExclaimObj.SetActive(true);
                    _biteExclaimObj.transform.position = _bobberBaseWorld + Vector3.up * 1.1f;
                }
                SpawnWaterSplashBurst(_bobberBaseWorld, 5, new Color(0.82f, 0.94f, 1.0f));
                SpawnWaterRing(_bobberBaseWorld, new Color(1.0f, 0.85f, 0.25f));
                TopDownCameraFollow.Instance?.AddShake(0.18f, 0.22f);
                TopDownCameraFollow.Instance?.AddZoomPunch(1.1f, 0.25f);
                AudioSettingsManager.PlayBobberBite();
            }
            else if (phase == FishingVisualPhase.Reeling)
            {
                _playerAnim?.SetFishingAnimMode(3);
                if (_fishShadowVisual != null) _fishShadowVisual.SetActive(false);
                if (_biteExclaimObj != null) _biteExclaimObj.SetActive(false);
                _reelSplashTimer = 0.05f;
                TopDownCameraFollow.Instance?.AddShake(0.12f, 0.15f);
                AudioSettingsManager.PlayReelTickPitched(0.15f);
            }
            else if (phase == FishingVisualPhase.CatchCelebrate)
            {
                _playerAnim?.SetFishingAnimMode(4);
                _celebrateTimer = 1.1f;
                if (_rodVisual != null) _rodVisual.SetActive(false);
                if (_bobberVisual != null) _bobberVisual.SetActive(false);
                if (_fishShadowVisual != null) _fishShadowVisual.SetActive(false);
                if (_biteExclaimObj != null) _biteExclaimObj.SetActive(false);
                if (_lineRenderer != null) _lineRenderer.enabled = false;
            }
        }

        public void SetShadowApproachProgress(float progress01)
        {
            _shadowApproach01 = Mathf.Clamp01(progress01);
        }

        public void TriggerNibblePulse()
        {
            if (_phase != FishingVisualPhase.BobberWait) return;
            _nibbleDipTimer = 0.28f;
            SpawnWaterRing(_bobberBaseWorld, new Color(0.68f, 0.88f, 1.0f));
            AudioSettingsManager.PlayBobberNibble();
        }

        public void SetReelTension(float tension01, bool fishInsideBar)
        {
            _reelTension01 = Mathf.Clamp01(tension01);
            _reelInsideBar = fishInsideBar;
        }

        public void TriggerCaughtFishJump(FishRarity rarity, FishMutationFlags mutations)
        {
            if (_leapingFish != null) Destroy(_leapingFish);

            string meshName = rarity switch
            {
                FishRarity.Legendary => "Mesh_Fish_Legendary",
                FishRarity.Epic or FishRarity.Rare => "Mesh_Fish_Rare",
                _ => "Mesh_Fish_Common"
            };

            _leapingFish = new GameObject("CaughtFishLeap");
            var mf = _leapingFish.AddComponent<MeshFilter>();
            mf.sharedMesh = LowPolyMeshFactory.CreateMeshByName(meshName);
            var mr = _leapingFish.AddComponent<MeshRenderer>();

            Color c = rarity switch
            {
                FishRarity.Legendary => new Color(0.95f, 0.45f, 0.95f),
                FishRarity.Epic => new Color(0.98f, 0.78f, 0.22f),
                FishRarity.Rare => new Color(0.28f, 0.85f, 0.95f),
                _ => new Color(0.55f, 0.78f, 0.92f)
            };
            if ((mutations & FishMutationFlags.Golden) != 0) c = new Color(1.0f, 0.86f, 0.22f);
            else if ((mutations & FishMutationFlags.Crystal) != 0) c = new Color(0.45f, 0.95f, 1.0f);
            else if ((mutations & FishMutationFlags.Moonlit) != 0) c = new Color(0.68f, 0.45f, 1.0f);

            var mat = CreateSolidMaterial(c);
            mr.sharedMaterial = mat;

            float scale = (mutations & FishMutationFlags.Giant) != 0 ? 1.55f : 1.12f;
            _leapingFish.transform.localScale = Vector3.one * scale;

            _leapStart = _bobberBaseWorld != Vector3.zero ? _bobberBaseWorld : transform.TransformPoint(pondCenterLocal);
            _leapEnd = _playerTransform != null ? _playerTransform.position + Vector3.up * 1.15f : transform.TransformPoint(new Vector3(3.4f, 1.15f, 0f));
            _leapingFish.transform.position = _leapStart;
            _leapElapsed = 0f;

            SpawnWaterRing(_leapStart, c);
            SpawnWaterSplashBurst(_leapStart, 8, c);
            TopDownCameraFollow.Instance?.AddZoomPunch(1.6f, 0.32f);
            TopDownCameraFollow.Instance?.AddShake(0.16f, 0.20f);
        }

        public void EndFishingVisuals()
        {
            _phase = FishingVisualPhase.Idle;
            _reelTension01 = 0f;
            _reelInsideBar = true;
            _playerAnim?.SetFishingAnimMode(0);
            TopDownCameraFollow.Instance?.SetFishingFocus(false);
            if (_rodVisual != null) _rodVisual.SetActive(false);
            if (_bobberVisual != null) _bobberVisual.SetActive(false);
            if (_fishShadowVisual != null) _fishShadowVisual.SetActive(false);
            if (_biteExclaimObj != null) _biteExclaimObj.SetActive(false);
            if (_lineRenderer != null) _lineRenderer.enabled = false;
        }

        private void ResolvePlayerRefs(Transform overridePlayer)
        {
            if (overridePlayer != null) _playerTransform = overridePlayer;
            else if (_playerTransform == null)
            {
                var p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) _playerTransform = p.transform;
            }
            if (_playerTransform != null)
            {
                if (_playerAnim == null) _playerAnim = _playerTransform.GetComponentInChildren<PlayerAnimationDriver>();
                if (_playerHaon == null) _playerHaon = _playerTransform.GetComponentInChildren<HaonAvatarController>();
            }
            if (_playerHaon == null)
            {
                _playerHaon = FindFirstObjectByType<HaonAvatarController>();
            }
        }

        private void OrientPlayerTowardPond()
        {
            if (_playerTransform == null) return;
            Vector3 pondCenter = transform.TransformPoint(pondCenterLocal);
            Vector3 dir = pondCenter - _playerTransform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
            {
                _playerTransform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }
        }

        private void EnsureWhirlpoolVisual()
        {
            if (_whirlpoolVisual != null) return;
            _whirlpoolVisual = new GameObject("RareWhirlpool");
            _whirlpoolVisual.transform.SetParent(transform, false);
            _whirlpoolVisual.transform.localPosition = whirlpoolLocal;

            var mf = _whirlpoolVisual.AddComponent<MeshFilter>();
            mf.sharedMesh = LowPolyMeshFactory.CreateMeshByName("Mesh_Hat_Leafy");
            var mr = _whirlpoolVisual.AddComponent<MeshRenderer>();
            _whirlpoolMat = CreateSolidMaterial(new Color(0.32f, 0.95f, 1.0f));
            mr.sharedMaterial = _whirlpoolMat;
        }

        private void SetWhirlpoolState(bool active)
        {
            _whirlpoolActive = active;
            if (_whirlpoolVisual != null)
            {
                _whirlpoolVisual.SetActive(active);
            }
        }

        private void EnsureActiveRodAndBobber()
        {
            bool hasHandHeldRod = _playerHaon != null && _playerHaon.HasLifeToolVisual(HaonToolKind.FishingRod);
            if (hasHandHeldRod)
            {
                if (_rodVisual != null) _rodVisual.SetActive(false);
            }
            else
            {
                if (_rodVisual == null)
                {
                    _rodVisual = new GameObject("ActiveFishingRod");
                    var mf = _rodVisual.AddComponent<MeshFilter>();
                    mf.sharedMesh = LowPolyMeshFactory.CreateMeshByName("Mesh_FishingRod");
                    var mr = _rodVisual.AddComponent<MeshRenderer>();
                    _rodMat = CreateSolidMaterial(new Color(0.68f, 0.45f, 0.22f));
                    mr.sharedMaterial = _rodMat;
                }
                _rodVisual.SetActive(true);
                UpdateRodTint();

                if (_playerTransform != null)
                {
                    _rodVisual.transform.SetParent(_playerTransform, false);
                    _rodVisual.transform.localPosition = new Vector3(0.42f, 0.95f, 0.28f);
                    _rodVisual.transform.localRotation = Quaternion.Euler(46f, 0f, 0f);
                }
                else
                {
                    _rodVisual.transform.SetParent(transform, false);
                    _rodVisual.transform.localPosition = new Vector3(3.2f, 1.15f, 0f);
                    _rodVisual.transform.localRotation = Quaternion.Euler(46f, -90f, 0f);
                }
            }

            if (_bobberVisual == null)
            {
                _bobberVisual = new GameObject("FishingBobber");
                var mf = _bobberVisual.AddComponent<MeshFilter>();
                mf.sharedMesh = LowPolyMeshFactory.CreateMeshByName("Mesh_FishingBobber");
                var mr = _bobberVisual.AddComponent<MeshRenderer>();
                _bobberMat = CreateSolidMaterial(new Color(0.95f, 0.22f, 0.22f));
                mr.sharedMaterial = _bobberMat;
            }

            if (_fishShadowVisual == null)
            {
                _fishShadowVisual = new GameObject("FishingShadow");
                var mf = _fishShadowVisual.AddComponent<MeshFilter>();
                mf.sharedMesh = LowPolyMeshFactory.CreateMeshByName("Mesh_Fish_Common");
                var mr = _fishShadowVisual.AddComponent<MeshRenderer>();
                _shadowMat = CreateSolidMaterial(new Color(0.05f, 0.11f, 0.18f));
                mr.sharedMaterial = _shadowMat;
                _fishShadowVisual.transform.localScale = new Vector3(1.1f, 0.35f, 1.35f);
            }

            if (_biteExclaimObj == null)
            {
                _biteExclaimObj = new GameObject("BiteExclaimWorld");
                _biteExclaimTmp = _biteExclaimObj.AddComponent<TextMeshPro>();
                _biteExclaimTmp.text = "!";
                _biteExclaimTmp.fontSize = 11f;
                _biteExclaimTmp.fontStyle = FontStyles.Bold;
                _biteExclaimTmp.alignment = TextAlignmentOptions.Center;
                _biteExclaimTmp.color = new Color(1.0f, 0.86f, 0.18f);
                _biteExclaimObj.SetActive(false);
            }

            if (_lineRenderer == null)
            {
                var lineObj = new GameObject("FishingLine");
                lineObj.transform.SetParent(transform, false);
                _lineRenderer = lineObj.AddComponent<LineRenderer>();
                _lineRenderer.positionCount = 14;
                _lineRenderer.startWidth = 0.028f;
                _lineRenderer.endWidth = 0.018f;
                _lineMat = CreateSolidMaterial(new Color(0.94f, 0.97f, 1.0f));
                _lineRenderer.sharedMaterial = _lineMat;
            }
        }

        private void UpdateRodTint()
        {
            if (_rodMat == null) return;
            var tier = GameSessionState.Instance?.Profile?.FishingProgress?.EquippedRodTier ?? FishingRodTier.Bamboo;
            Color col = tier switch
            {
                FishingRodTier.SeaGodLegendary => new Color(1.0f, 0.84f, 0.24f),
                FishingRodTier.EpicCoral => new Color(0.95f, 0.42f, 0.56f),
                FishingRodTier.MoonCrystal => new Color(0.45f, 0.88f, 1.0f),
                FishingRodTier.IronRiver => new Color(0.65f, 0.72f, 0.78f),
                _ => new Color(0.76f, 0.56f, 0.26f)
            };
            if (_rodMat.HasProperty("_BaseColor")) _rodMat.SetColor("_BaseColor", col);
            _rodMat.color = col;
        }

        private Vector3 GetRodTipWorld()
        {
            if (_playerHaon != null && _playerHaon.TryGetFishingRodTipWorld(out Vector3 handRodTip))
            {
                return handRodTip;
            }
            if (_rodVisual != null && _rodVisual.activeSelf)
            {
                return _rodVisual.transform.TransformPoint(new Vector3(0f, 1.55f, 0.36f));
            }
            return transform.TransformPoint(new Vector3(2.2f, 1.8f, 0f));
        }

        private void UpdateActiveFishingVisuals()
        {
            if (_phase == FishingVisualPhase.Idle) return;
            _phaseTimer += Time.unscaledDeltaTime;
            if (_nibbleDipTimer > 0f) _nibbleDipTimer = Mathf.Max(0f, _nibbleDipTimer - Time.unscaledDeltaTime);

            if (_phase == FishingVisualPhase.CatchCelebrate)
            {
                _celebrateTimer -= Time.unscaledDeltaTime;
                if (_celebrateTimer <= 0f) _playerAnim?.SetFishingAnimMode(2);
                return;
            }

            // Pose rod dynamically
            if (_rodVisual != null && _playerTransform != null)
            {
                if (_phase == FishingVisualPhase.CastAim)
                {
                    _rodVisual.transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
                }
                else if (_phase == FishingVisualPhase.Reeling)
                {
                    float strainPitch = Mathf.Lerp(54f, 78f, _reelTension01) + (_reelInsideBar ? 0f : Mathf.Sin(Time.unscaledTime * 34f) * 6f);
                    float yawWobble = Mathf.Sin(Time.unscaledTime * 16f) * (2f + _reelTension01 * 5f);
                    _rodVisual.transform.localRotation = Quaternion.Euler(strainPitch, yawWobble, 0f);
                }
                else
                {
                    _rodVisual.transform.localRotation = Quaternion.Euler(46f, 0f, 0f);
                }
            }

            if (_bobberVisual != null && _bobberVisual.activeSelf)
            {
                if (_phase == FishingVisualPhase.BobberWait && _phaseTimer < 0.38f)
                {
                    float u = _phaseTimer / 0.38f;
                    Vector3 p = Vector3.Lerp(_castStartWorld, _bobberBaseWorld, u);
                    p.y += Mathf.Sin(u * Mathf.PI) * 1.6f;
                    _bobberVisual.transform.position = p;
                }
                else if (_phase == FishingVisualPhase.BiteActive)
                {
                    float plunge = -0.22f - 0.10f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 18f));
                    _bobberVisual.transform.position = _bobberBaseWorld + new Vector3(0f, plunge, 0f);
                }
                else if (_phase == FishingVisualPhase.Reeling)
                {
                    float amp = _reelInsideBar ? 0.18f : 0.34f;
                    float jitterX = Mathf.Sin(Time.unscaledTime * 20f) * amp;
                    float jitterZ = Mathf.Cos(Time.unscaledTime * 14f) * amp;
                    _bobberVisual.transform.position = _bobberBaseWorld + new Vector3(jitterX, -0.06f, jitterZ);

                    _reelSplashTimer -= Time.unscaledDeltaTime;
                    if (_reelSplashTimer <= 0f)
                    {
                        _reelSplashTimer = _reelInsideBar ? 0.35f : 0.18f;
                        SpawnWaterSplashBurst(_bobberVisual.transform.position, _reelInsideBar ? 2 : 3, new Color(0.84f, 0.95f, 1.0f));
                        if (!_reelInsideBar)
                        {
                            TopDownCameraFollow.Instance?.AddShake(0.06f, 0.10f);
                        }
                    }
                }
                else
                {
                    float bob = Mathf.Sin(Time.unscaledTime * 3.4f) * 0.05f - (_nibbleDipTimer > 0f ? Mathf.Sin((_nibbleDipTimer / 0.28f) * Mathf.PI) * 0.14f : 0f);
                    _bobberVisual.transform.position = _bobberBaseWorld + new Vector3(0f, bob, 0f);
                }

                // Update approaching fish shadow during BobberWait
                if (_phase == FishingVisualPhase.BobberWait && _fishShadowVisual != null && _fishShadowVisual.activeSelf)
                {
                    Vector3 targetPos = _bobberBaseWorld + new Vector3(-0.22f, -0.10f, 0f);
                    Vector3 cur = Vector3.Lerp(_shadowStartWorld, targetPos, _shadowApproach01);
                    cur.x += Mathf.Sin(Time.unscaledTime * 4f) * 0.06f;
                    _fishShadowVisual.transform.position = cur;
                    Vector3 dir = targetPos - _shadowStartWorld;
                    dir.y = 0f;
                    if (dir.sqrMagnitude > 0.001f)
                    {
                        _fishShadowVisual.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                    }
                }

                if (_biteExclaimObj != null && _biteExclaimObj.activeSelf)
                {
                    _biteExclaimObj.transform.position = _bobberBaseWorld + Vector3.up * (1.15f + Mathf.Sin(Time.unscaledTime * 16f) * 0.14f);
                    if (Camera.main != null)
                    {
                        _biteExclaimObj.transform.rotation = Camera.main.transform.rotation;
                    }
                }

                UpdateBezierFishingLine();
            }
        }

        private void UpdateBezierFishingLine()
        {
            if (_lineRenderer == null || !_lineRenderer.enabled || _bobberVisual == null) return;
            Vector3 p0 = GetRodTipWorld();
            Vector3 p2 = _bobberVisual.transform.position;
            float sag = _phase == FishingVisualPhase.Reeling
                ? Mathf.Lerp(0.18f, 0.01f, _reelTension01)
                : (_phase == FishingVisualPhase.BiteActive ? 0.02f : 0.42f);

            Vector3 mid = (p0 + p2) * 0.5f;
            mid.y -= sag;

            int count = _lineRenderer.positionCount;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                Vector3 a = Vector3.Lerp(p0, mid, t);
                Vector3 b = Vector3.Lerp(mid, p2, t);
                Vector3 pt = Vector3.Lerp(a, b, t);
                if (_phase == FishingVisualPhase.Reeling && !_reelInsideBar && i > 0 && i < count - 1)
                {
                    pt += Random.insideUnitSphere * 0.03f;
                }
                _lineRenderer.SetPosition(i, pt);
            }

            if (_lineMat != null)
            {
                Color c = Color.white;
                if (_phase == FishingVisualPhase.Reeling)
                {
                    c = _reelInsideBar
                        ? Color.Lerp(new Color(0.88f, 0.96f, 1.0f), new Color(0.45f, 1.0f, 0.65f), _reelTension01)
                        : Color.Lerp(new Color(1.0f, 0.78f, 0.25f), new Color(1.0f, 0.22f, 0.22f), Mathf.PingPong(Time.unscaledTime * 8f, 1f));
                }
                if (_lineMat.HasProperty("_BaseColor")) _lineMat.SetColor("_BaseColor", c);
                _lineMat.color = c;
            }
        }

        private void UpdateLeapingFish()
        {
            if (_leapingFish == null) return;
            _leapElapsed += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(_leapElapsed / _leapDuration);
            Vector3 pos = Vector3.Lerp(_leapStart, _leapEnd, u);
            pos.y += Mathf.Sin(u * Mathf.PI) * 2.7f;
            _leapingFish.transform.position = pos;
            _leapingFish.transform.Rotate(0f, 360f * Time.unscaledDeltaTime, 130f * Time.unscaledDeltaTime);

            if (u >= 1f)
            {
                Destroy(_leapingFish);
                _leapingFish = null;
            }
        }

        private static void SpawnWaterRing(Vector3 worldPos, Color col)
        {
            if (Application.isBatchMode) return;
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "FishingSplashRing";
            Destroy(ring.GetComponent<Collider>());
            ring.transform.position = worldPos;
            ring.transform.localScale = new Vector3(0.45f, 0.03f, 0.45f);
            ring.GetComponent<MeshRenderer>().sharedMaterial = CreateSolidMaterial(col);
            var chip = ring.AddComponent<LowPolyFractureChip>();
            chip.Launch(new Vector3(0f, 0.35f, 0f), new Vector3(0f, 90f, 0f), 0.45f);
        }

        private static void SpawnWaterSplashBurst(Vector3 origin, int count, Color col)
        {
            if (Application.isBatchMode) return;
            Mesh chipMesh = LowPolyMeshFactory.CreateRockChipMesh();
            Material mat = CreateSolidMaterial(col);
            for (int i = 0; i < count; i++)
            {
                var drop = new GameObject("WaterSplashDrop");
                drop.transform.position = origin + new Vector3(0f, 0.1f, 0f);
                drop.transform.localScale = Vector3.one * Random.Range(0.28f, 0.52f);
                drop.AddComponent<MeshFilter>().sharedMesh = chipMesh;
                drop.AddComponent<MeshRenderer>().sharedMaterial = mat;
                Vector3 vel = new Vector3(Random.Range(-2.4f, 2.4f), Random.Range(2.4f, 4.4f), Random.Range(-2.4f, 2.4f));
                drop.AddComponent<LowPolyFractureChip>().Launch(vel, Random.insideUnitSphere * 240f, 0.52f);
            }
        }

        private static Material CreateSolidMaterial(Color color)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            var mat = new Material(sh);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            return mat;
        }

        private void CleanupMaterials()
        {
            if (_whirlpoolMat != null) Destroy(_whirlpoolMat);
            if (_rodMat != null) Destroy(_rodMat);
            if (_bobberMat != null) Destroy(_bobberMat);
            if (_lineMat != null) Destroy(_lineMat);
            if (_shadowMat != null) Destroy(_shadowMat);
        }
    }
}

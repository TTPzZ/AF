using AF.Client.Core;
using AF.Client.Visuals;
using AF.Shared.Enums;
using UnityEngine;

namespace AF.Client.Homestead
{
    public enum FishingVisualPhase
    {
        Idle = 0,
        CastAim = 1,
        BobberWait = 2,
        BiteActive = 3,
        Reeling = 4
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
        private GameObject _rodVisual;
        private GameObject _bobberVisual;
        private LineRenderer _lineRenderer;
        private Material _rodMat;
        private Material _bobberMat;
        private Material _lineMat;

        private FishingVisualPhase _phase = FishingVisualPhase.Idle;
        private Vector3 _bobberBaseWorld;
        private float _phaseTimer;
        private Vector3 _castStartWorld;

        // Leaping fish
        private GameObject _leapingFish;
        private float _leapElapsed;
        private float _leapDuration = 1.05f;
        private Vector3 _leapStart;
        private Vector3 _leapEnd;

        public bool HasActiveWhirlpool => _whirlpoolActive;
        public FishingVisualPhase CurrentPhase => _phase;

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

        public void SetPhase(FishingVisualPhase phase, Transform playerTransform = null, FishingCastZone castZone = FishingCastZone.Shallow, float castPower = 0.5f)
        {
            if (playerTransform != null)
            {
                _playerTransform = playerTransform;
            }
            else if (_playerTransform == null)
            {
                var p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) _playerTransform = p.transform;
            }

            _phase = phase;
            _phaseTimer = 0f;

            if (phase == FishingVisualPhase.Idle)
            {
                EndFishingVisuals();
                return;
            }

            EnsureActiveRodAndBobber();
            if (phase == FishingVisualPhase.CastAim)
            {
                if (_bobberVisual != null) _bobberVisual.SetActive(false);
                if (_lineRenderer != null) _lineRenderer.enabled = false;
            }
            else if (phase == FishingVisualPhase.BobberWait)
            {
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
                if (_lineRenderer != null) _lineRenderer.enabled = true;
                AudioSettingsManager.PlayFishingCast();
            }
            else if (phase == FishingVisualPhase.BiteActive)
            {
                AudioSettingsManager.PlayBobberBite();
                if (_bobberVisual != null)
                {
                    SpawnWaterRing(_bobberBaseWorld, new Color(1.0f, 0.85f, 0.25f));
                }
            }
            else if (phase == FishingVisualPhase.Reeling)
            {
                AudioSettingsManager.PlayReelTick();
            }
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

            float scale = (mutations & FishMutationFlags.Giant) != 0 ? 1.45f : 1.0f;
            _leapingFish.transform.localScale = Vector3.one * scale;

            _leapStart = _bobberBaseWorld != Vector3.zero ? _bobberBaseWorld : transform.TransformPoint(pondCenterLocal);
            _leapEnd = _playerTransform != null ? _playerTransform.position + Vector3.up * 0.9f : transform.TransformPoint(new Vector3(3.4f, 0.9f, 0f));
            _leapingFish.transform.position = _leapStart;
            _leapElapsed = 0f;

            SpawnWaterRing(_leapStart, c);
        }

        public void EndFishingVisuals()
        {
            _phase = FishingVisualPhase.Idle;
            if (_rodVisual != null) _rodVisual.SetActive(false);
            if (_bobberVisual != null) _bobberVisual.SetActive(false);
            if (_lineRenderer != null) _lineRenderer.enabled = false;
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
                _rodVisual.transform.localRotation = Quaternion.Euler(46f, -90f, 0f);
            }
            else
            {
                _rodVisual.transform.SetParent(transform, false);
                _rodVisual.transform.localPosition = new Vector3(3.2f, 1.15f, 0f);
                _rodVisual.transform.localRotation = Quaternion.Euler(46f, -90f, 0f);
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

            if (_lineRenderer == null)
            {
                var lineObj = new GameObject("FishingLine");
                lineObj.transform.SetParent(transform, false);
                _lineRenderer = lineObj.AddComponent<LineRenderer>();
                _lineRenderer.positionCount = 2;
                _lineRenderer.startWidth = 0.025f;
                _lineRenderer.endWidth = 0.02f;
                _lineMat = CreateSolidMaterial(new Color(0.92f, 0.96f, 1.0f));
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
            if (_rodVisual != null)
            {
                return _rodVisual.transform.TransformPoint(new Vector3(0f, 1.55f, 0.36f));
            }
            return transform.TransformPoint(new Vector3(2.2f, 1.8f, 0f));
        }

        private void UpdateActiveFishingVisuals()
        {
            if (_phase == FishingVisualPhase.Idle) return;
            _phaseTimer += Time.unscaledDeltaTime;

            if (_bobberVisual != null && _bobberVisual.activeSelf)
            {
                if (_phase == FishingVisualPhase.BobberWait && _phaseTimer < 0.38f)
                {
                    float u = _phaseTimer / 0.38f;
                    Vector3 p = Vector3.Lerp(_castStartWorld, _bobberBaseWorld, u);
                    p.y += Mathf.Sin(u * Mathf.PI) * 1.4f;
                    _bobberVisual.transform.position = p;
                }
                else if (_phase == FishingVisualPhase.BiteActive)
                {
                    float plunge = -0.18f - 0.08f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 16f));
                    _bobberVisual.transform.position = _bobberBaseWorld + new Vector3(0f, plunge, 0f);
                }
                else if (_phase == FishingVisualPhase.Reeling)
                {
                    float jitterX = Mathf.Sin(Time.unscaledTime * 19f) * 0.22f;
                    float jitterZ = Mathf.Cos(Time.unscaledTime * 13f) * 0.22f;
                    _bobberVisual.transform.position = _bobberBaseWorld + new Vector3(jitterX, -0.05f, jitterZ);
                }
                else
                {
                    float bob = Mathf.Sin(Time.unscaledTime * 3.2f) * 0.05f;
                    _bobberVisual.transform.position = _bobberBaseWorld + new Vector3(0f, bob, 0f);
                }

                if (_lineRenderer != null && _lineRenderer.enabled)
                {
                    _lineRenderer.SetPosition(0, GetRodTipWorld());
                    _lineRenderer.SetPosition(1, _bobberVisual.transform.position);
                }
            }
        }

        private void UpdateLeapingFish()
        {
            if (_leapingFish == null) return;
            _leapElapsed += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(_leapElapsed / _leapDuration);
            Vector3 pos = Vector3.Lerp(_leapStart, _leapEnd, u);
            pos.y += Mathf.Sin(u * Mathf.PI) * 2.4f;
            _leapingFish.transform.position = pos;
            _leapingFish.transform.Rotate(0f, 320f * Time.unscaledDeltaTime, 120f * Time.unscaledDeltaTime);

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
            var mr = ring.GetComponent<MeshRenderer>();
            mr.sharedMaterial = CreateSolidMaterial(col);
            var chip = ring.AddComponent<LowPolyFractureChip>();
            chip.Launch(new Vector3(0f, 0.35f, 0f), new Vector3(0f, 90f, 0f), 0.45f);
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
        }
    }
}

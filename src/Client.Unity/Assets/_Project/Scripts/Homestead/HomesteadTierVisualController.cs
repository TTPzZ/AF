using AF.Client.Core;
using AF.Client.Visuals;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class HomesteadTierVisualController : MonoBehaviour
    {
        private MeshFilter _meshFilter;
        private BoxCollider _boxCollider;
        private Mesh _tier1Mesh;
        private Mesh _tier2Mesh;
        private Mesh _tier3Mesh;
        private int _appliedTier = -1;
        private bool _subscribed;

        public int CurrentAppliedTier => _appliedTier;

        private void Awake()
        {
            _meshFilter = GetComponent<MeshFilter>();
            _boxCollider = GetComponent<BoxCollider>();
            if (_meshFilter != null)
            {
                _tier1Mesh = _meshFilter.sharedMesh;
            }
        }

        private void OnEnable()
        {
            if (Application.isPlaying && GameSessionState.HasInstance)
            {
                Subscribe();
                ApplyTierVisual(GameSessionState.Instance.HomesteadTier, celebrate: false);
            }
        }

        private void Start()
        {
            if (Application.isPlaying)
            {
                Subscribe();
                ApplyTierVisual(GameSessionState.Instance.HomesteadTier, celebrate: false);
            }
        }

        private void OnDisable()
        {
            if (_subscribed && GameSessionState.HasInstance)
            {
                GameSessionState.Instance.HomesteadTierChanged -= OnHomesteadTierChanged;
            }
            _subscribed = false;
        }

        private void OnDestroy()
        {
            if (_tier2Mesh != null) Destroy(_tier2Mesh);
            if (_tier3Mesh != null) Destroy(_tier3Mesh);
        }

        private void Subscribe()
        {
            if (_subscribed) return;
            GameSessionState.Instance.HomesteadTierChanged += OnHomesteadTierChanged;
            _subscribed = true;
        }

        private void OnHomesteadTierChanged(int newTier)
        {
            ApplyTierVisual(newTier, celebrate: newTier > 1);
        }

        public void ApplyTierVisual(int tier, bool celebrate)
        {
            int clamped = Mathf.Clamp(tier, 1, GameSessionState.MaxHomesteadTier);
            if (_meshFilter == null) _meshFilter = GetComponent<MeshFilter>();
            if (_boxCollider == null) _boxCollider = GetComponent<BoxCollider>();

            bool tierChanged = _appliedTier != clamped;
            _appliedTier = clamped;

            if (_meshFilter != null)
            {
                if (clamped == 1)
                {
                    if (_tier1Mesh == null) _tier1Mesh = LowPolyMeshFactory.CreateMeshByName("Mesh_BedCottage");
                    _meshFilter.sharedMesh = _tier1Mesh;
                }
                else if (clamped == 2)
                {
                    if (_tier2Mesh == null) _tier2Mesh = LowPolyMeshFactory.CreateMeshByName("Mesh_BedCottage_Tier2");
                    _meshFilter.sharedMesh = _tier2Mesh;
                }
                else
                {
                    if (_tier3Mesh == null) _tier3Mesh = LowPolyMeshFactory.CreateMeshByName("Mesh_BedCottage_Tier3");
                    _meshFilter.sharedMesh = _tier3Mesh;
                }
            }

            if (_boxCollider != null)
            {
                if (clamped == 1)
                {
                    _boxCollider.center = new Vector3(0f, 0.95f, 0f);
                    _boxCollider.size = new Vector3(1.75f, 1.90f, 1.85f);
                }
                else if (clamped == 2)
                {
                    _boxCollider.center = new Vector3(0f, 1.35f, 0f);
                    _boxCollider.size = new Vector3(3.40f, 2.70f, 2.80f);
                }
                else
                {
                    _boxCollider.center = new Vector3(0f, 1.75f, 0f);
                    _boxCollider.size = new Vector3(4.50f, 3.50f, 3.30f);
                }
            }

            if (celebrate && tierChanged && Application.isPlaying)
            {
                FarmFeedbackVfx.SpawnFireworks(transform.position + Vector3.up * 2.2f);
                AudioSettingsManager.PlayEndingFanfare();
            }
        }
    }
}

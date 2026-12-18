using System.Collections;
using System.Threading.Tasks;
using AF.Client.Core;
using AF.Client.Network;
using AF.Client.Visuals;
using AF.Shared.Enums;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class HomesteadResourceNodeInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string itemId = "mat_wood";
        [SerializeField] private int quantityPerStrike = 2;
        [SerializeField] private int remainingCharges = 3;
        [SerializeField] private float respawnSeconds = 20f;
        [SerializeField] private ProfessionType profession = ProfessionType.Farming;

        private Vector3 _baseLocalScale = Vector3.one;
        private Vector3 _basePosition;
        private bool _baseInitialized;
        private float _respawnTimer;
        private Coroutine _shakeCoroutine;

        public string ItemId
        {
            get => itemId;
            set => itemId = value;
        }

        public ProfessionType Profession
        {
            get => profession;
            set => profession = value;
        }

        public int RemainingCharges => remainingCharges;

        public string InteractionPrompt
        {
            get
            {
                if (remainingCharges <= 0)
                {
                    return LocalizationManager.Format("prompt.resource_depleted", Mathf.CeilToInt(Mathf.Max(0f, _respawnTimer)));
                }
                string key = itemId == "mat_wood" ? "prompt.chop_tree" : "prompt.break_rock";
                return $"{LocalizationManager.Format(key, remainingCharges)} [E]";
            }
        }

        private void Awake()
        {
            CacheBaseTransform();
        }

        private void OnEnable()
        {
            if (HomesteadDayNightController.Instance != null)
            {
                HomesteadDayNightController.Instance.DayAdvanced += RespawnNow;
            }
        }

        private void OnDisable()
        {
            if (HomesteadDayNightController.Instance != null)
            {
                HomesteadDayNightController.Instance.DayAdvanced -= RespawnNow;
            }
        }

        private void Update()
        {
            if (remainingCharges <= 0 && _respawnTimer > 0f)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                {
                    RespawnNow();
                }
            }
        }

        public void Interact(GameObject interactor)
        {
            CacheBaseTransform();
            if (remainingCharges <= 0)
            {
                GameSessionState.Instance.SetStatus(LocalizationManager.Format("prompt.resource_depleted", Mathf.CeilToInt(Mathf.Max(0f, _respawnTimer))));
                return;
            }

            remainingCharges--;
            if (interactor != null)
            {
                var anim = interactor.GetComponent<AF.Client.Combat.PlayerAnimationDriver>();
                if (anim != null) anim.TriggerFarmAction(itemId == "mat_stone" ? 4 : 3);
            }
            if (itemId == "mat_stone")
            {
                AudioSettingsManager.PlayMineHit();
                FarmFeedbackVfx.SpawnOreStrikeVfx(transform.position, new Color(0.75f, 0.78f, 0.84f));
            }
            else
            {
                AudioSettingsManager.PlayWoodChop();
                FarmFeedbackVfx.SpawnWoodChopVfx(transform.position);
            }
            SpawnChips();

            if (gameObject.activeInHierarchy)
            {
                if (_shakeCoroutine != null) StopCoroutine(_shakeCoroutine);
                _shakeCoroutine = StartCoroutine(ShakeRoutine());
            }

            _ = GrantGatherAsync();

            if (remainingCharges <= 0)
            {
                _respawnTimer = respawnSeconds;
                transform.localScale = _baseLocalScale * 0.42f;
            }
        }

        public void RespawnNow()
        {
            CacheBaseTransform();
            remainingCharges = 3;
            _respawnTimer = 0f;
            transform.localScale = _baseLocalScale;
            transform.position = _basePosition;
        }

        private async Task GrantGatherAsync()
        {
            var session = GameSessionState.Instance;
            if (session.IsAuthenticated)
            {
                var client = new BackendRestClient(session.BackendBaseUrl);
                client.SetAuthToken(session.JwtToken);
                var res = await client.GatherAsync(itemId, quantityPerStrike, profession);
                if (res.Success && res.Data != null)
                {
                    session.SetProfile(res.Data);
                }
            }
            else
            {
                session.AddLocalInventory(itemId, quantityPerStrike);
                session.AddOfflineProfessionXp(profession, 8);
            }

            string msg = LocalizationManager.Format("status.GATHERED_RESOURCE", LocalizationManager.GetItemName(itemId), quantityPerStrike);
            session.SetStatus(msg);
            session.PushToast(msg);
        }

        private void CacheBaseTransform()
        {
            if (_baseInitialized) return;
            _baseLocalScale = transform.localScale;
            _basePosition = transform.position;
            _baseInitialized = true;
        }

        private IEnumerator ShakeRoutine()
        {
            float duration = 0.20f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float strength = (1f - elapsed / duration) * 0.14f;
                transform.position = _basePosition + new Vector3(Random.Range(-strength, strength), 0f, Random.Range(-strength, strength));
                yield return null;
            }
            transform.position = _basePosition;
            _shakeCoroutine = null;
        }

        private void SpawnChips()
        {
            if (Application.isBatchMode && !Application.isPlaying) return;
            Color col = itemId == "mat_wood" ? new Color(0.46f, 0.30f, 0.16f) : new Color(0.52f, 0.54f, 0.56f);
            Mesh chipMesh = LowPolyMeshFactory.CreateRockChipMesh();
            for (int i = 0; i < 5; i++)
            {
                var chipGo = new GameObject("ResourceChip");
                chipGo.transform.position = transform.position + new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(0.45f, 1.0f), Random.Range(-0.25f, 0.25f));
                var mf = chipGo.AddComponent<MeshFilter>();
                mf.sharedMesh = chipMesh;
                var mr = chipGo.AddComponent<MeshRenderer>();
                mr.material.color = col;
                var chip = chipGo.AddComponent<LowPolyFractureChip>();
                chip.Launch(
                    new Vector3(Random.Range(-2.2f, 2.2f), Random.Range(2.5f, 4.8f), Random.Range(-2.2f, 2.2f)),
                    new Vector3(Random.Range(-260f, 260f), Random.Range(-260f, 260f), Random.Range(-260f, 260f)),
                    0.65f);
            }
        }
    }
}

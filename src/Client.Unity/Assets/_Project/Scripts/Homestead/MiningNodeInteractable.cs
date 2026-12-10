using System.Collections;
using AF.Client.Core;
using AF.Client.Visuals;
using AF.Shared.Enums;
using AF.Shared.Math;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class MiningNodeInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string oreItemId = "ore_iron";
        [SerializeField] private int quantityPerStrike = 2;
        [SerializeField] private int remainingCharges = MiningMath.NodeMaxHits;
        [SerializeField] private float respawnSeconds = MiningMath.NodeRespawnSeconds;

        private Renderer _renderer;
        private Color _originalColor = new Color(0.55f, 0.58f, 0.62f);
        private Vector3 _baseLocalScale = Vector3.one;
        private Vector3 _basePosition;
        private bool _baseInitialized;
        private float _respawnTimer;
        private Coroutine _shakeCoroutine;

        public string OreItemId
        {
            get => oreItemId;
            set => oreItemId = value;
        }

        public int RemainingCharges => remainingCharges;

        public string InteractionPrompt => remainingCharges > 0
            ? $"{LocalizationManager.Format("prompt.mining_hits", remainingCharges, MiningMath.NodeMaxHits)} ({LocalizationManager.GetItemName(oreItemId)}) [E]"
            : LocalizationManager.Format("prompt.mining_depleted", Mathf.CeilToInt(Mathf.Max(0f, _respawnTimer)));

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            if (_renderer != null && _renderer.sharedMaterial != null)
            {
                _originalColor = _renderer.sharedMaterial.HasProperty("_BaseColor")
                    ? _renderer.sharedMaterial.GetColor("_BaseColor")
                    : _renderer.sharedMaterial.color;
            }
            _baseLocalScale = transform.localScale;
            _basePosition = transform.position;
            _baseInitialized = true;
        }

        private void Update()
        {
            if (remainingCharges <= 0 && _respawnTimer > 0f)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                {
                    RespawnNode();
                }
            }
        }

        public void Interact(GameObject interactor)
        {
            if (!_baseInitialized)
            {
                _baseLocalScale = transform.localScale;
                _basePosition = transform.position;
                _baseInitialized = true;
            }

            if (remainingCharges <= 0)
            {
                GameSessionState.Instance.SetStatus(LocalizationManager.Format("status.MINING_DEPLETED", Mathf.CeilToInt(Mathf.Max(0f, _respawnTimer))));
                return;
            }

            remainingCharges--;
            var session = GameSessionState.Instance;
            session.AddTripLoot(oreItemId, quantityPerStrike);
            AudioSettingsManager.PlayMineHit();

            SpawnRockChips();
            if (gameObject.activeInHierarchy)
            {
                if (_shakeCoroutine != null) StopCoroutine(_shakeCoroutine);
                _shakeCoroutine = StartCoroutine(ShakeRoutine());
            }

            if (remainingCharges > 0)
            {
                session.SetStatus(LocalizationManager.Format(
                    "status.MINING_HIT",
                    LocalizationManager.GetItemName(oreItemId),
                    quantityPerStrike,
                    remainingCharges));
                return;
            }

            // Final hit (remainingCharges == 0): roll bonus rare ore scaled by Mining mastery level
            int miningLevel = GetMiningLevel(session);
            float rareChance = MiningMath.ComputeRareOreChance(miningLevel);
            if (Random.value < rareChance)
            {
                string bonusOre = oreItemId == "ore_mythril" ? "ore_gold" : "ore_mythril";
                session.AddTripLoot(bonusOre, 1);
                string rareMsg = LocalizationManager.Format("status.MINING_RARE", LocalizationManager.GetItemName(bonusOre));
                session.SetStatus(rareMsg);
                session.PushToast(rareMsg);
            }
            else
            {
                session.SetStatus(LocalizationManager.Format("status.MINING_DEPLETED", Mathf.CeilToInt(respawnSeconds)));
            }

            EnterDepletedState();
        }

        private void EnterDepletedState()
        {
            _respawnTimer = respawnSeconds;
            transform.localScale = _baseLocalScale * 0.55f;
            if (_renderer != null)
            {
                Color depletedColor = new Color(0.24f, 0.24f, 0.26f);
                var mat = _renderer.material;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", depletedColor);
                mat.color = depletedColor;
            }
        }

        private void RespawnNode()
        {
            remainingCharges = MiningMath.NodeMaxHits;
            _respawnTimer = 0f;
            transform.localScale = _baseLocalScale;
            transform.position = _basePosition;
            if (_renderer != null)
            {
                var mat = _renderer.material;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", _originalColor);
                mat.color = _originalColor;
            }
        }

        private IEnumerator ShakeRoutine()
        {
            float duration = 0.22f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float strength = (1f - elapsed / duration) * 0.14f;
                transform.position = _basePosition + new Vector3(
                    Random.Range(-strength, strength),
                    0f,
                    Random.Range(-strength, strength));
                yield return null;
            }
            transform.position = _basePosition;
            _shakeCoroutine = null;
        }

        private void SpawnRockChips()
        {
            Mesh chipMesh = LowPolyMeshFactory.CreateRockChipMesh();
            Material chipMat = _renderer != null ? _renderer.sharedMaterial : null;

            for (int i = 0; i < 6; i++)
            {
                var chipGo = new GameObject("RockChip");
                chipGo.transform.position = transform.position + new Vector3(
                    Random.Range(-0.25f, 0.25f),
                    Random.Range(0.25f, 0.75f),
                    Random.Range(-0.25f, 0.25f));
                var mf = chipGo.AddComponent<MeshFilter>();
                mf.sharedMesh = chipMesh;
                var mr = chipGo.AddComponent<MeshRenderer>();
                if (chipMat != null)
                {
                    mr.sharedMaterial = chipMat;
                }
                else
                {
                    mr.material.color = _originalColor;
                }

                var chip = chipGo.AddComponent<LowPolyFractureChip>();
                Vector3 vel = new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(2.8f, 5.2f), Random.Range(-2.5f, 2.5f));
                Vector3 angVel = new Vector3(Random.Range(-320f, 320f), Random.Range(-320f, 320f), Random.Range(-320f, 320f));
                chip.Launch(vel, angVel, 0.75f);
            }
        }

        private static int GetMiningLevel(GameSessionState session)
        {
            var profs = session.Profile?.Professions;
            if (profs != null)
            {
                for (int i = 0; i < profs.Count; i++)
                {
                    if (profs[i].Profession == ProfessionType.Mining)
                    {
                        return Mathf.Max(1, profs[i].Level);
                    }
                }
            }
            return 1;
        }
    }
}

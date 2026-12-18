using System.Collections;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.UI;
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
        [SerializeField] private bool useMiningV2;

        private Renderer _renderer;
        private Color _originalColor = new Color(0.55f, 0.58f, 0.62f);
        private Vector3 _baseLocalScale = Vector3.one;
        private Vector3 _basePosition;
        private bool _baseInitialized;
        private float _respawnTimer;
        private Coroutine _shakeCoroutine;
        private GameObject _sweetSpotOrb;
        private Renderer _sweetSpotRenderer;
        private float _sweetSpotAngleRad = 0.6f;

        public string OreItemId
        {
            get => oreItemId;
            set => oreItemId = value;
        }

        public bool UseMiningV2
        {
            get => useMiningV2;
            set
            {
                useMiningV2 = value;
                if (useMiningV2 && Application.isPlaying)
                {
                    RefreshV2Charges();
                    EnsureSweetSpotOrb();
                }
            }
        }

        public int RemainingCharges => remainingCharges;

        public string InteractionPrompt
        {
            get
            {
                if (remainingCharges <= 0)
                {
                    return LocalizationManager.Format("prompt.mining_depleted", Mathf.CeilToInt(Mathf.Max(0f, _respawnTimer)));
                }

                if (useMiningV2)
                {
                    var mbp = GameSessionState.Instance.EnsureOfflineMiningBlacksmithProgress();
                    var reqPick = MiningMath.GetRequiredPickaxeForOre(oreItemId);
                    if (mbp.EquippedPickaxeTier < reqPick)
                    {
                        return LocalizationManager.Format("prompt.mining_pickaxe_locked", LocalizationManager.Get("pickaxe." + reqPick), LocalizationManager.GetItemName(oreItemId));
                    }
                    int maxHits = MiningMath.GetNodeMaxHits(oreItemId, mbp.EquippedPickaxeTier);
                    return $"{LocalizationManager.Format("prompt.mining_hits", remainingCharges, maxHits)} ({LocalizationManager.GetItemName(oreItemId)}) [E]";
                }

                return $"{LocalizationManager.Format("prompt.mining_hits", remainingCharges, MiningMath.NodeMaxHits)} ({LocalizationManager.GetItemName(oreItemId)}) [E]";
            }
        }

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
            if (useMiningV2)
            {
                RefreshV2Charges();
                EnsureSweetSpotOrb();
            }
        }

        private void RefreshV2Charges()
        {
            var mbp = GameSessionState.Instance.EnsureOfflineMiningBlacksmithProgress();
            remainingCharges = MiningMath.GetBaseNodeHp(oreItemId);
            _ = mbp;
        }

        private void EnsureSweetSpotOrb()
        {
            if (_sweetSpotOrb != null) return;
            _sweetSpotOrb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _sweetSpotOrb.name = "SweetSpotMarker";
            _sweetSpotOrb.transform.SetParent(transform, false);
            _sweetSpotOrb.transform.localScale = Vector3.one * 0.28f;
            var col = _sweetSpotOrb.GetComponent<Collider>();
            if (col != null) Destroy(col);
            _sweetSpotRenderer = _sweetSpotOrb.GetComponent<Renderer>();
            RepositionSweetSpot();
        }

        private void RepositionSweetSpot()
        {
            if (_sweetSpotOrb == null) return;
            _sweetSpotAngleRad += Random.Range(1.2f, 2.6f);
            _sweetSpotOrb.transform.localPosition = new Vector3(
                Mathf.Cos(_sweetSpotAngleRad) * 0.62f,
                0.55f,
                Mathf.Sin(_sweetSpotAngleRad) * 0.62f);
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

            if (useMiningV2 && _sweetSpotOrb != null)
            {
                bool active = remainingCharges > 0;
                if (_sweetSpotOrb.activeSelf != active) _sweetSpotOrb.SetActive(active);
                if (active && _sweetSpotRenderer != null)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 5.2f);
                    Color c = Color.Lerp(new Color(0.25f, 0.85f, 1.0f), new Color(1.0f, 0.90f, 0.22f), pulse);
                    var m = _sweetSpotRenderer.material;
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                    m.color = c;
                    _sweetSpotOrb.transform.localScale = Vector3.one * Mathf.Lerp(0.22f, 0.34f, pulse);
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

            if (interactor != null)
            {
                var anim = interactor.GetComponent<AF.Client.Combat.PlayerAnimationDriver>();
                if (anim != null) anim.TriggerFarmAction(4);
            }

            if (useMiningV2)
            {
                InteractV2(interactor);
                return;
            }

            remainingCharges--;
            var session = GameSessionState.Instance;
            session.AddTripLoot(oreItemId, quantityPerStrike);
            AudioSettingsManager.PlayMineHit();

            SpawnRockChips();
            FarmFeedbackVfx.SpawnOreStrikeVfx(transform.position, _originalColor);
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

        private async void InteractV2(GameObject interactor)
        {
            var session = GameSessionState.Instance;
            var mbp = session.EnsureOfflineMiningBlacksmithProgress();
            var reqPick = MiningMath.GetRequiredPickaxeForOre(oreItemId);
            if (mbp.EquippedPickaxeTier < reqPick)
            {
                string lockMsg = LocalizationManager.Format("prompt.mining_pickaxe_locked", LocalizationManager.Get("pickaxe." + reqPick), LocalizationManager.GetItemName(oreItemId));
                session.SetStatus(lockMsg);
                session.PushToast(lockMsg);
                AudioSettingsManager.PlayAlert();
                return;
            }

            bool hitSweetSpot = false;
            if (interactor != null && _sweetSpotOrb != null)
            {
                Vector3 toInteractor = interactor.transform.position - transform.position;
                Vector3 toSpot = _sweetSpotOrb.transform.position - transform.position;
                toInteractor.y = 0f;
                toSpot.y = 0f;
                if (toInteractor.sqrMagnitude > 0.01f && toSpot.sqrMagnitude > 0.01f)
                {
                    float dot = Vector3.Dot(toInteractor.normalized, toSpot.normalized);
                    hitSweetSpot = dot >= 0.30f; // Generous 72-deg cone toward sweet-spot orb
                }
            }
            if (!hitSweetSpot)
            {
                // Golden pulse timing fallback
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 5.2f);
                if (pulse >= 0.72f) hitSweetSpot = true;
            }

            int strikeDmg = MiningMath.GetStrikeDamage(mbp.EquippedPickaxeTier, hitSweetSpot);
            remainingCharges = Mathf.Max(0, remainingCharges - strikeDmg);
            bool depleted = remainingCharges <= 0;

            SpawnRockChips();
            FarmFeedbackVfx.SpawnOreStrikeVfx(transform.position, _originalColor);
            if (gameObject.activeInHierarchy)
            {
                if (_shakeCoroutine != null) StopCoroutine(_shakeCoroutine);
                _shakeCoroutine = StartCoroutine(ShakeRoutine());
            }

            if (hitSweetSpot)
            {
                AudioSettingsManager.PlaySweetSpotMineCrit();
                Vector3 burstPos = _sweetSpotOrb != null ? _sweetSpotOrb.transform.position : transform.position + Vector3.up * 0.7f;
                CombatFeedbackManager.SpawnSparkBurst(burstPos, Vector3.up, new Color(1f, 0.88f, 0.20f), 14, 10f, 0.28f);
                CombatFeedbackManager.SpawnFloatingText(transform.position, LocalizationManager.Get("ui.mine_sweet_spot"), AFUiTheme.TextGold, 22f);
                CombatFeedbackManager.ShakeCamera(0.16f, 0.12f);
            }
            else
            {
                AudioSettingsManager.PlayMineHit();
            }

            if (!depleted) RepositionSweetSpot();
            else EnterDepletedState();

            var res = await session.MineStrikeV2Async(oreItemId, hitSweetSpot, depleted);
            if (res.Success && res.Data != null)
            {
                if (hitSweetSpot && res.Data.QuantityGained > 0)
                {
                    session.SetStatus(LocalizationManager.Format("status.MINING_SWEET_SPOT", LocalizationManager.GetItemName(oreItemId), res.Data.QuantityGained));
                }
                else if (res.Data.QuantityGained > 0)
                {
                    session.SetStatus(LocalizationManager.Format("status.MINING_HIT", LocalizationManager.GetItemName(oreItemId), res.Data.QuantityGained, remainingCharges));
                }

                if (!string.IsNullOrEmpty(res.Data.BonusItemId) && res.Data.BonusQuantity > 0)
                {
                    string rareMsg = LocalizationManager.Format("status.MINING_RARE", LocalizationManager.GetItemName(res.Data.BonusItemId));
                    session.PushToast(rareMsg);
                }
            }
            else if (res.Error != null)
            {
                session.SetStatus(LocalizationManager.GetErrorMessage(res.Error.Code, res.Error.Message));
            }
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
            remainingCharges = useMiningV2 ? MiningMath.GetBaseNodeHp(oreItemId) : MiningMath.NodeMaxHits;
            _respawnTimer = 0f;
            transform.localScale = _baseLocalScale;
            transform.position = _basePosition;
            if (useMiningV2) RepositionSweetSpot();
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

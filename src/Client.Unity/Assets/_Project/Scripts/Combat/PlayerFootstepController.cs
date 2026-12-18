using AF.Client.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AF.Client.Combat
{
    public class PlayerFootstepController : MonoBehaviour
    {
        private PlayerCombatController _combat;
        private CharacterController _cc;
        private Vector3 _lastPos;
        private float _distanceAccum;
        private float _stepCooldown;
        private bool _hasLastPos;
        private readonly RaycastHit[] _surfaceHits = new RaycastHit[6];

        private void Awake()
        {
            _combat = GetComponent<PlayerCombatController>();
            _cc = GetComponent<CharacterController>();
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            if (_combat == null) _combat = GetComponent<PlayerCombatController>();
            if (_cc == null) _cc = GetComponent<CharacterController>();
            if (_combat == null || !_combat.IsLocalControlActive) return;

            if (!_hasLastPos)
            {
                _lastPos = transform.position;
                _hasLastPos = true;
                return;
            }

            Vector3 delta = transform.position - _lastPos;
            _lastPos = transform.position;
            delta.y = 0f;

            if (_stepCooldown > 0f)
            {
                _stepCooldown = Mathf.Max(0f, _stepCooldown - Time.deltaTime);
            }

            var model = _combat.CombatModel;
            bool grounded = _cc == null || _cc.isGrounded;
            if (CombatFeedbackManager.IsHitstopActive
                || !grounded
                || model == null
                || model.IsDead
                || model.IsInvulnerable
                || model.IsAttacking
                || model.IsIncapacitated
                || model.IsGettingUp
                || _combat.IsPerformingLifeAction
                || _combat.HorizontalMoveSpeed < 0.25f)
            {
                _distanceAccum = 0f;
                return;
            }

            float dist = delta.magnitude;
            if (dist > 1.5f)
            {
                _distanceAccum = 0f;
                return;
            }

            _distanceAccum += dist;

            bool isSprinting = _combat.IsSprintingActive;
            bool isRunning = !isSprinting && !_combat.IsWalkingActive && _combat.HorizontalMoveSpeed >= 3.2f;
            float stride = isSprinting ? 1.95f : (isRunning ? 1.65f : 1.25f);

            if (_distanceAccum >= stride && _stepCooldown <= 0f)
            {
                _distanceAccum = 0f;
                _stepCooldown = 0.22f;
                AudioSettingsManager.PlayFootstep(
                    DetectSurface(),
                    isRunning || isSprinting,
                    isSprinting,
                    IsWearingHeavyArmor());
            }
        }

        public FootstepSurface DetectSurface()
        {
            int hitCount = Physics.RaycastNonAlloc(
                transform.position + Vector3.up * 0.5f,
                Vector3.down,
                _surfaceHits,
                1.8f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            Collider bestCol = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                var col = _surfaceHits[i].collider;
                if (col == null) continue;
                if (col.transform == transform || col.transform.IsChildOf(transform)) continue;
                if (_surfaceHits[i].distance < bestDist)
                {
                    bestDist = _surfaceHits[i].distance;
                    bestCol = col;
                }
            }

            if (bestCol != null)
            {
                string objName = bestCol.gameObject.name;
                string matName = bestCol.TryGetComponent<Renderer>(out var rend) && rend.sharedMaterial != null
                    ? rend.sharedMaterial.name
                    : string.Empty;

                if (ContainsAnyIgnoreCase(objName, "Wood", "Pier", "Dock", "Bridge", "Cottage")
                    || ContainsAnyIgnoreCase(matName, "Wood"))
                {
                    return FootstepSurface.Wood;
                }

                if (ContainsAnyIgnoreCase(objName, "Soil", "Plot", "Dirt")
                    || ContainsAnyIgnoreCase(matName, "Soil", "Dirt"))
                {
                    return FootstepSurface.Dirt;
                }

                if (ContainsAnyIgnoreCase(objName, "Stone", "Road", "Arena", "Curb", "Rock", "Tile", "Pillar")
                    || ContainsAnyIgnoreCase(matName, "Stone", "Arena", "Rock"))
                {
                    return FootstepSurface.Stone;
                }

                if (ContainsAnyIgnoreCase(objName, "Grass", "Lawn")
                    || ContainsAnyIgnoreCase(matName, "Grass"))
                {
                    return FootstepSurface.Grass;
                }
            }

            return SceneManager.GetActiveScene().name == AFSceneNames.BossArenaScene
                ? FootstepSurface.Stone
                : FootstepSurface.Grass;
        }

        public static bool IsWearingHeavyArmor()
        {
            var session = GameSessionState.Instance;
            if (session == null) return false;
            if (session.GetEquippedModularArmorSnapshot().Count > 0) return true;
            return session.Profile != null && session.Profile.EquippedSkinId == "skin_knight";
        }

        private static bool ContainsAnyIgnoreCase(string source, params string[] terms)
        {
            if (string.IsNullOrEmpty(source)) return false;
            for (int i = 0; i < terms.Length; i++)
            {
                if (source.IndexOf(terms[i], System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }
    }
}

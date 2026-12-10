using AF.Shared.Math;
using UnityEngine;

namespace AF.Client.Combat
{
    public class DiegeticCombatRing : MonoBehaviour
    {
        private const int Segments = 36;
        private LineRenderer _staminaLine;
        private LineRenderer _actionLine;
        private LineRenderer _aimTickLine;
        private PlayerCombatController _player;
        private float _visibilityAlpha;

        private void Awake()
        {
            _player = GetComponentInParent<PlayerCombatController>();
            EnsureLineRenderers();
        }

        private void EnsureLineRenderers()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Standard");

            if (_staminaLine == null)
            {
                _staminaLine = CreateRingLine("DiegeticStaminaRing", shader, 0.055f);
            }
            if (_actionLine == null)
            {
                _actionLine = CreateRingLine("DiegeticActionRing", shader, 0.075f);
            }
            if (_aimTickLine == null)
            {
                _aimTickLine = CreateRingLine("DiegeticAimTick", shader, 0.06f);
                _aimTickLine.positionCount = 2;
            }
        }

        private LineRenderer CreateRingLine(string childName, Shader shader, float width)
        {
            var child = transform.Find(childName);
            GameObject go;
            if (child != null)
            {
                go = child.gameObject;
            }
            else
            {
                go = new GameObject(childName);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = Vector3.zero;
            }

            var lr = go.GetComponent<LineRenderer>();
            if (lr == null)
            {
                lr = go.AddComponent<LineRenderer>();
            }
            lr.useWorldSpace = true;
            lr.loop = false;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.numCapVertices = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            if (shader != null)
            {
                lr.material = new Material(shader);
            }
            lr.enabled = false;
            return lr;
        }

        private void LateUpdate()
        {
            if (_player == null)
            {
                _player = GetComponentInParent<PlayerCombatController>();
                if (_player == null) return;
            }

            if (!_player.IsLocalControlActive)
            {
                SetAllEnabled(false);
                return;
            }

            var model = _player.CombatModel;
            float staminaRatio = model.MaxStamina > 0f ? Mathf.Clamp01(model.CurrentStamina / model.MaxStamina) : 1f;
            bool needVisible = staminaRatio < 0.99f || model.IsCharging || model.IsParrying || model.IsInvulnerable || model.IsDrinkingFlask;

            _visibilityAlpha = Mathf.MoveTowards(_visibilityAlpha, needVisible ? 0.85f : 0.18f, Time.deltaTime * 5f);

            Vector3 center = _player.transform.position;
            center.y = 0.08f;

            // 1. Stamina Ring (inner radius 0.92m)
            int activePts = Mathf.Max(2, Mathf.RoundToInt(Segments * staminaRatio) + 1);
            DrawArc(_staminaLine, center, 0.92f, activePts, Mathf.Clamp01(staminaRatio));
            Color stamCol = staminaRatio > 0.30f
                ? new Color(0.28f, 0.90f, 0.52f, _visibilityAlpha)
                : new Color(0.95f, 0.35f, 0.22f, Mathf.Max(_visibilityAlpha, 0.85f));
            ApplyColor(_staminaLine, stamCol);
            _staminaLine.enabled = true;

            // 2. Action Ring (Charge / Parry / Drink outer ring 1.08m)
            if (model.IsParrying)
            {
                DrawArc(_actionLine, center, 1.08f, Segments + 1, 1f);
                ApplyColor(_actionLine, new Color(1.0f, 0.85f, 0.18f, 0.95f));
                _actionLine.enabled = true;
            }
            else if (model.IsCharging)
            {
                float chargeRatio = Mathf.Clamp01(model.ChargeElapsed / CombatMath.GreatswordChargeThresholdSec);
                int pts = Mathf.Max(2, Mathf.RoundToInt(Segments * chargeRatio) + 1);
                DrawArc(_actionLine, center, 1.08f, pts, chargeRatio);
                Color chargeCol = model.IsChargeReady
                    ? new Color(1.0f, 0.92f, 0.30f, 0.95f)
                    : new Color(1.0f, 0.56f, 0.12f, 0.90f);
                ApplyColor(_actionLine, chargeCol);
                _actionLine.enabled = true;
            }
            else if (model.IsDrinkingFlask)
            {
                float ratio = 1f - Mathf.Clamp01(model.FlaskDrinkTimer / CombatMath.FlaskDrinkDurationSec);
                int pts = Mathf.Max(2, Mathf.RoundToInt(Segments * ratio) + 1);
                DrawArc(_actionLine, center, 1.08f, pts, ratio);
                ApplyColor(_actionLine, new Color(0.32f, 0.95f, 0.45f, 0.90f));
                _actionLine.enabled = true;
            }
            else
            {
                _actionLine.enabled = false;
            }

            // 3. Crisp forward aim tick pointer (1.02m -> 1.30m)
            Vector3 fwd = _player.AimDirection;
            if (fwd.sqrMagnitude < 0.01f) fwd = _player.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude > 0.001f)
            {
                fwd.Normalize();
                _aimTickLine.positionCount = 2;
                _aimTickLine.SetPosition(0, center + fwd * 1.02f);
                _aimTickLine.SetPosition(1, center + fwd * 1.32f);
                ApplyColor(_aimTickLine, new Color(0.96f, 0.86f, 0.48f, 0.72f));
                _aimTickLine.enabled = true;
            }
            else
            {
                _aimTickLine.enabled = false;
            }
        }

        private void SetAllEnabled(bool enabledState)
        {
            if (_staminaLine != null) _staminaLine.enabled = enabledState;
            if (_actionLine != null) _actionLine.enabled = enabledState;
            if (_aimTickLine != null) _aimTickLine.enabled = enabledState;
        }

        private static void DrawArc(LineRenderer lr, Vector3 center, float radius, int pointCount, float fraction)
        {
            lr.positionCount = pointCount;
            float maxAngle = Mathf.PI * 2f * Mathf.Clamp01(fraction);
            for (int i = 0; i < pointCount; i++)
            {
                float t = pointCount > 1 ? (float)i / (pointCount - 1) : 0f;
                float angle = maxAngle * t;
                Vector3 pos = center + new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius);
                lr.SetPosition(i, pos);
            }
        }

        private static void ApplyColor(LineRenderer lr, Color col)
        {
            lr.startColor = col;
            lr.endColor = col;
            if (lr.material != null)
            {
                if (lr.material.HasProperty("_BaseColor")) lr.material.SetColor("_BaseColor", col);
                lr.material.color = col;
            }
        }
    }
}

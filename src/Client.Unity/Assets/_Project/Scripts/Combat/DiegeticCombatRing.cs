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

            // Foot rings hidden for clean Elden Ring presentation while preserving the component.
            SetAllEnabled(false);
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

using System;
using UnityEngine;

namespace AF.Client.Visuals
{
    /// <summary>
    /// Renders a dynamic 3-point LineRenderer bowstring anchored between the upper and lower bow limbs
    /// and updates a nocked arrow while drawing.
    /// </summary>
    public class BowStringController : MonoBehaviour
    {
        private Transform _bowPivot;
        private Vector3 _topTipLocal;
        private Vector3 _botTipLocal;
        private Transform _drawHand;
        private Func<bool> _isDrawingProvider;
        private GameObject _nockedArrowObj;
        private LineRenderer _stringLine;
        private Material _stringMaterial;
        private float _drawBlend;

        public LineRenderer StringRenderer => _stringLine;
        public GameObject NockedArrowObject => _nockedArrowObj;

        public void Configure(
            Transform bowPivot,
            Vector3 topTipLocal,
            Vector3 botTipLocal,
            Transform drawHand,
            Func<bool> isDrawingProvider,
            GameObject nockedArrowObj)
        {
            _bowPivot = bowPivot;
            _topTipLocal = topTipLocal;
            _botTipLocal = botTipLocal;
            _drawHand = drawHand;
            _isDrawingProvider = isDrawingProvider;
            _nockedArrowObj = nockedArrowObj;
            _drawBlend = 0f;

            EnsureStringRenderer();
            if (_nockedArrowObj != null)
            {
                _nockedArrowObj.SetActive(false);
            }
            UpdateStringVisual(immediate: true);
        }

        private void EnsureStringRenderer()
        {
            if (_stringLine == null && !TryGetComponent(out _stringLine))
            {
                _stringLine = gameObject.AddComponent<LineRenderer>();
            }

            _stringLine.useWorldSpace = true;
            _stringLine.positionCount = 3;
            _stringLine.startWidth = 0.008f;
            _stringLine.endWidth = 0.008f;
            _stringLine.numCapVertices = 2;
            _stringLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _stringLine.receiveShadows = false;

            if (_stringMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                if (shader != null)
                {
                    _stringMaterial = new Material(shader);
                    Color stringCol = new Color(0.92f, 0.87f, 0.76f, 0.96f);
                    if (_stringMaterial.HasProperty("_BaseColor"))
                    {
                        _stringMaterial.SetColor("_BaseColor", stringCol);
                    }
                    _stringMaterial.color = stringCol;
                    _stringLine.sharedMaterial = _stringMaterial;
                }
            }
        }

        private void OnEnable()
        {
            UpdateStringVisual(immediate: true);
        }

        private void OnDisable()
        {
            if (_stringLine != null) _stringLine.enabled = false;
            if (_nockedArrowObj != null) _nockedArrowObj.SetActive(false);
            _drawBlend = 0f;
        }

        private void LateUpdate()
        {
            UpdateStringVisual(immediate: false);
        }

        private void OnDestroy()
        {
            if (_stringMaterial != null)
            {
                Destroy(_stringMaterial);
                _stringMaterial = null;
            }
        }

        private void UpdateStringVisual(bool immediate)
        {
            if (_bowPivot == null || _stringLine == null) return;

            bool bowVisible = _bowPivot.gameObject.activeInHierarchy;
            _stringLine.enabled = bowVisible;
            if (!bowVisible)
            {
                if (_nockedArrowObj != null && _nockedArrowObj.activeSelf)
                {
                    _nockedArrowObj.SetActive(false);
                }
                _drawBlend = 0f;
                return;
            }

            Vector3 topWorld = _bowPivot.TransformPoint(_topTipLocal);
            Vector3 botWorld = _bowPivot.TransformPoint(_botTipLocal);
            Vector3 restMidWorld = 0.5f * (topWorld + botWorld);
            float bowSpan = Vector3.Distance(topWorld, botWorld);

            bool isDrawing = _isDrawingProvider != null && _isDrawingProvider();
            if (isDrawing)
            {
                if (immediate)
                {
                    _drawBlend = 1f;
                }
                else
                {
                    float rate = 1f - Mathf.Exp(-24f * Mathf.Max(Time.deltaTime, 0.001f));
                    _drawBlend = Mathf.Lerp(_drawBlend, 1f, rate);
                }
            }
            else
            {
                _drawBlend = 0f;
            }

            Vector3 midWorld = restMidWorld;
            if (_drawBlend > 0.005f)
            {
                Vector3 backDir = -_bowPivot.forward;
                Vector3 pullTarget = restMidWorld + backDir * (bowSpan * 0.34f);
                if (_drawHand != null)
                {
                    Vector3 handDelta = _drawHand.position - restMidWorld;
                    float backDist = Vector3.Dot(handDelta, backDir);
                    if (backDist >= 0.06f && handDelta.sqrMagnitude > 0.0001f)
                    {
                        float pullLen = Mathf.Clamp(handDelta.magnitude, 0.08f, bowSpan * 0.46f);
                        Vector3 blendedDir = Vector3.Slerp(handDelta.normalized, backDir, 0.25f).normalized;
                        pullTarget = restMidWorld + blendedDir * pullLen;
                    }
                }
                midWorld = Vector3.Lerp(restMidWorld, pullTarget, _drawBlend);
            }

            _stringLine.SetPosition(0, topWorld);
            _stringLine.SetPosition(1, midWorld);
            _stringLine.SetPosition(2, botWorld);

            if (_nockedArrowObj != null)
            {
                _nockedArrowObj.SetActive(isDrawing);
                if (isDrawing)
                {
                    _nockedArrowObj.transform.position = midWorld;
                    Vector3 bowRestWorld = _bowPivot.position + _bowPivot.up * (bowSpan * 0.04f);
                    Vector3 arrowDir = bowRestWorld - midWorld;
                    if (arrowDir.sqrMagnitude < 0.0004f)
                    {
                        arrowDir = _bowPivot.forward;
                    }
                    _nockedArrowObj.transform.rotation = Quaternion.LookRotation(arrowDir.normalized, _bowPivot.up);
                }
            }
        }
    }
}

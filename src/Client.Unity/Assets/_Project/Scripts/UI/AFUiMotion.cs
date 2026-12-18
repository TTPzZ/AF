using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AF.Client.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public class AFGlassModalAnimator : MonoBehaviour
    {
        private CanvasGroup _canvasGroup;
        private RectTransform _rect;
        private Vector2 _restPos;
        private bool _hasRestPos;
        private float _elapsed;
        private bool _playing;

        private const float DurationSec = 0.22f;
        private const float SlideOffsetY = -24f;
        private const float StartScale = 0.945f;

        private void Awake()
        {
            CacheRefs();
        }

        private void OnEnable()
        {
            PlayOpen();
        }

        private void CacheRefs()
        {
            if (_rect == null) _rect = transform as RectTransform;
            if (_canvasGroup == null)
            {
                _canvasGroup = GetComponent<CanvasGroup>();
                if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }
            if (!_hasRestPos && _rect != null)
            {
                _restPos = _rect.anchoredPosition;
                _hasRestPos = true;
            }
        }

        public void PlayOpen()
        {
            CacheRefs();
            if (Application.isBatchMode)
            {
                SnapToRest();
                return;
            }

            _elapsed = 0f;
            _playing = true;
            ApplyProgress(0f);
        }

        public void SnapToRest()
        {
            CacheRefs();
            _playing = false;
            ApplyProgress(1f);
        }

        private void Update()
        {
            if (!_playing) return;

            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / DurationSec);
            ApplyProgress(t);

            if (t >= 1f)
            {
                _playing = false;
            }
        }

        private void ApplyProgress(float t)
        {
            float easeOutCubic = 1f - Mathf.Pow(1f - t, 3f);
            float overshoot = 1f - Mathf.Pow(1f - t, 3f) * Mathf.Cos(t * Mathf.PI * 0.75f);
            float scaleT = Mathf.LerpUnclamped(StartScale, 1f, Mathf.Lerp(easeOutCubic, overshoot, 0.35f));

            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = Mathf.Clamp01(t * 1.35f);
            }

            if (_rect != null)
            {
                _rect.localScale = new Vector3(scaleT, scaleT, 1f);
                if (_hasRestPos)
                {
                    _rect.anchoredPosition = _restPos + new Vector2(0f, SlideOffsetY * (1f - easeOutCubic));
                }
            }
        }
    }

    public class AFSlidingTabIndicator : MonoBehaviour
    {
        private RectTransform _pill;
        private RectTransform _target;
        private bool _hasTarget;
        private float _smoothSpeed = 18f;

        public RectTransform PillRect => _pill;

        public void Initialize(RectTransform pillRect, float smoothSpeed = 18f)
        {
            _pill = pillRect;
            _smoothSpeed = Mathf.Max(4f, smoothSpeed);
            if (_pill != null)
            {
                _pill.SetAsFirstSibling();
            }
        }

        public void SetTarget(RectTransform target, bool instant = false)
        {
            if (_pill == null || target == null) return;
            _target = target;
            _hasTarget = true;

            if (instant || Application.isBatchMode || !gameObject.activeInHierarchy)
            {
                SnapToTarget();
            }
        }

        public void SnapToTarget()
        {
            if (_pill == null || _target == null) return;
            if (!TryComputeLocalBounds(out Vector2 center, out Vector2 size)) return;
            _pill.anchoredPosition = center;
            _pill.sizeDelta = size;
        }

        private void LateUpdate()
        {
            if (!_hasTarget || _pill == null || _target == null) return;
            if (!TryComputeLocalBounds(out Vector2 targetCenter, out Vector2 targetSize)) return;

            if (Application.isBatchMode)
            {
                _pill.anchoredPosition = targetCenter;
                _pill.sizeDelta = targetSize;
                return;
            }

            float alpha = 1f - Mathf.Exp(-_smoothSpeed * Time.unscaledDeltaTime);
            _pill.anchoredPosition = Vector2.Lerp(_pill.anchoredPosition, targetCenter, alpha);
            _pill.sizeDelta = Vector2.Lerp(_pill.sizeDelta, targetSize, alpha);
        }

        private bool TryComputeLocalBounds(out Vector2 center, out Vector2 size)
        {
            center = Vector2.zero;
            size = Vector2.zero;
            if (_pill.parent == null || _target == null) return false;

            if (_target.rect.width > 1f && _target.rect.height > 1f)
            {
                size = _target.rect.size;
                if (_target.parent == _pill.parent)
                {
                    Vector2 localPos = _target.anchoredPosition;
                    Vector2 pivotShift = new Vector2((0.5f - _target.pivot.x) * size.x, (0.5f - _target.pivot.y) * size.y);
                    center = localPos + pivotShift;
                }
                else
                {
                    Vector3 worldCenter = _target.TransformPoint(_target.rect.center);
                    Vector3 localInParent = _pill.parent.InverseTransformPoint(worldCenter);
                    center = new Vector2(localInParent.x, localInParent.y);
                }
                return true;
            }

            return false;
        }
    }

    public class AFGlassInteractiveButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private bool _hovered;
        private bool _pressed;
        private float _currentScale = 1f;

        private const float HoverScale = 1.03f;
        private const float PressScale = 0.965f;

        private void OnDisable()
        {
            _hovered = false;
            _pressed = false;
            _currentScale = 1f;
            transform.localScale = Vector3.one;
        }

        public void OnPointerEnter(PointerEventData eventData) => _hovered = true;

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            _pressed = false;
        }

        public void OnPointerDown(PointerEventData eventData) => _pressed = true;
        public void OnPointerUp(PointerEventData eventData) => _pressed = false;

        private void Update()
        {
            if (Application.isBatchMode) return;

            float target = _pressed ? PressScale : (_hovered ? HoverScale : 1f);
            if (Mathf.Abs(_currentScale - target) < 0.0005f)
            {
                if (!Mathf.Approximately(_currentScale, target))
                {
                    _currentScale = target;
                    transform.localScale = new Vector3(target, target, 1f);
                }
                return;
            }

            float k = 1f - Mathf.Exp(-20f * Time.unscaledDeltaTime);
            _currentScale = Mathf.Lerp(_currentScale, target, k);
            transform.localScale = new Vector3(_currentScale, _currentScale, 1f);
        }
    }

    [RequireComponent(typeof(CanvasGroup))]
    public class AFTabSlideTransition : MonoBehaviour
    {
        private CanvasGroup _canvasGroup;
        private RectTransform _rect;
        private float _elapsed;
        private float _startOffsetX;
        private bool _playing;

        private const float DurationSec = 0.18f;

        private void Awake()
        {
            CacheRefs();
        }

        private void CacheRefs()
        {
            if (_rect == null) _rect = transform as RectTransform;
            if (_canvasGroup == null)
            {
                _canvasGroup = GetComponent<CanvasGroup>();
                if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }
        }

        public void PlaySlideIn(int direction)
        {
            CacheRefs();
            if (Application.isBatchMode || !gameObject.activeInHierarchy)
            {
                Snap();
                return;
            }

            _startOffsetX = Mathf.Clamp(direction, -1, 1) * 28f;
            if (Mathf.Approximately(_startOffsetX, 0f)) _startOffsetX = 16f;
            _elapsed = 0f;
            _playing = true;
            Apply(0f);
        }

        public void Snap()
        {
            CacheRefs();
            _playing = false;
            Apply(1f);
        }

        private void Update()
        {
            if (!_playing) return;
            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / DurationSec);
            Apply(t);
            if (t >= 1f) _playing = false;
        }

        private void Apply(float t)
        {
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = Mathf.Lerp(0.25f, 1f, ease);
            }
            if (_rect != null)
            {
                float x = _startOffsetX * (1f - ease);
                _rect.offsetMin = new Vector2(x, 0f);
                _rect.offsetMax = new Vector2(x, 0f);
            }
        }
    }
}

using UnityEngine;

namespace AF.Client.Core
{
    public class TopDownCameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 14f, -10f);
        [SerializeField] private float followSpeed = 8f;

        private float _shakeIntensity;
        private float _shakeTimer;
        private float _shakeDuration;

        public Transform Target
        {
            get => target;
            set => target = value;
        }

        public void AddShake(float intensity, float duration)
        {
            if (intensity <= 0f || duration <= 0f) return;
            if (intensity >= _shakeIntensity || _shakeTimer <= 0f)
            {
                _shakeIntensity = intensity;
                _shakeDuration = duration;
                _shakeTimer = duration;
            }
            else
            {
                _shakeTimer = Mathf.Max(_shakeTimer, duration);
            }
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                var playerObj = GameObject.FindWithTag("Player");
                if (playerObj != null)
                {
                    target = playerObj.transform;
                }
            }

            if (target == null) return;

            var desiredPos = target.position + offset;
            transform.position = Vector3.Lerp(transform.position, desiredPos, Mathf.Clamp01(followSpeed * Time.deltaTime));

            Vector3 lookTarget = target.position + Vector3.up * 0.8f;
            if (_shakeTimer > 0f)
            {
                _shakeTimer = Mathf.Max(0f, _shakeTimer - Time.unscaledDeltaTime);
                float damper = _shakeDuration > 0f ? (_shakeTimer / _shakeDuration) : 0f;
                Vector3 shakeOffset = Random.insideUnitSphere * (_shakeIntensity * damper);
                transform.position += shakeOffset;
                lookTarget += shakeOffset * 0.35f;
            }

            transform.LookAt(lookTarget);
        }
    }
}

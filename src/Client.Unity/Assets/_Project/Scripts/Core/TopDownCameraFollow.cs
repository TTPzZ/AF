using UnityEngine;

namespace AF.Client.Core
{
    public class TopDownCameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 14f, -10f);
        [SerializeField] private float followSpeed = 8f;

        public Transform Target
        {
            get => target;
            set => target = value;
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
            transform.LookAt(target.position + Vector3.up * 0.8f);
        }
    }
}

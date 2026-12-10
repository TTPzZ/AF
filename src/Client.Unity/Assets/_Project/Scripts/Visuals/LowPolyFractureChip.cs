using UnityEngine;

namespace AF.Client.Visuals
{
    public class LowPolyFractureChip : MonoBehaviour
    {
        private Vector3 _velocity;
        private Vector3 _angularVelocity;
        private float _lifeRemaining = 0.85f;

        public void Launch(Vector3 velocity, Vector3 angularVelocity, float lifetime = 0.85f)
        {
            _velocity = velocity;
            _angularVelocity = angularVelocity;
            _lifeRemaining = Mathf.Max(0.1f, lifetime);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _velocity.y -= 14f * dt;
            transform.position += _velocity * dt;
            transform.Rotate(_angularVelocity * dt, Space.Self);

            _lifeRemaining -= dt;
            if (_lifeRemaining <= 0f)
            {
                Destroy(gameObject);
            }
            else if (_lifeRemaining < 0.25f)
            {
                float s = Mathf.Clamp01(_lifeRemaining / 0.25f);
                transform.localScale = Vector3.one * s;
            }
        }
    }
}

using UnityEngine;

namespace WildSummit.Core.Art
{
    /// <summary>Gentle spin + bob for a pickup's visual child so items read as collectible. Visual only.</summary>
    public sealed class PickupIdle : MonoBehaviour
    {
        public float spinDegPerSec = 45f;
        public float bobHeight = 0.06f;
        public float bobSpeed = 2f;
        private Vector3 _base;
        private float _phase;

        private void Awake()
        {
            _base = transform.localPosition;
            _phase = (transform.position.x * 0.37f + transform.position.z * 0.61f) % 6.283f;
        }

        private void Update()
        {
            float t = Time.time * bobSpeed + _phase;
            transform.localPosition = _base + Vector3.up * (Mathf.Sin(t) * 0.5f + 0.5f) * bobHeight;
            transform.Rotate(0f, spinDegPerSec * Time.deltaTime, 0f, Space.World);
        }
    }
}

using UnityEngine;

namespace WildSummit.Core.Art
{
    /// <summary>Slow, gentle camera sway for the main-menu backdrop (visual only).</summary>
    public sealed class MenuCameraDrift : MonoBehaviour
    {
        public float yawAmplitude = 3f;
        public float pitchAmplitude = 0.8f;
        public float bobAmplitude = 0.08f;
        public float period = 24f;
        private Vector3 _pos;
        private Quaternion _rot;

        private void Awake() { _pos = transform.position; _rot = transform.rotation; }

        private void Update()
        {
            float t = Time.unscaledTime * Mathf.PI * 2f / Mathf.Max(1f, period);
            transform.rotation = _rot * Quaternion.Euler(Mathf.Sin(t * 0.7f) * pitchAmplitude, Mathf.Sin(t) * yawAmplitude, 0f);
            transform.position = _pos + Vector3.up * Mathf.Sin(t * 1.3f) * bobAmplitude;
        }
    }
}

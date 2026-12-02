using UnityEngine;
using UnityEngine.UI;

namespace WildSummit.UI
{
    /// <summary>
    /// Gentle grow-and-fade pulse for a UI graphic (D-83: the red ring around missing gear on the map). Uses unscaled time,
    /// because the map pauses the game.
    /// </summary>
    public sealed class UiPulse : MonoBehaviour
    {
        public float Speed = 4.5f, Grow = 0.22f;
        private Vector3 _scale;
        private Graphic _graphic;
        private float _alpha;

        private void Awake()
        {
            _scale = transform.localScale;
            _graphic = GetComponent<Graphic>();
            if (_graphic != null) _alpha = _graphic.color.a;
        }

        private void Update()
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Speed);
            transform.localScale = _scale * (1f + Grow * k);
            if (_graphic != null) { var c = _graphic.color; c.a = _alpha * (1f - 0.35f * k); _graphic.color = c; }
        }
    }
}

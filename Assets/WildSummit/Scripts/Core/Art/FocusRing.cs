using UnityEngine;

namespace WildSummit.Core.Art
{
    /// <summary>
    /// Selection ring (owner request, D-62): a pulsing gold circle under the item the player is about to pick up or read.
    /// Shown by the level runtime on the focused interactable; snaps to the surface beneath it.
    /// </summary>
    public sealed class FocusRing : MonoBehaviour
    {
        public float pulseSpeed = 4f, pulseAmount = 0.1f, spinSpeed = 40f;
        public Transform ring, pointer;
        public float pointerHeight = 1.25f;
        private Transform _target;
        private float _t;
        public Transform Target => _target;

        public void Show(Transform target, int surfaceMask)
        {
            if (_target == target && gameObject.activeSelf) return;
            _target = target;
            Vector3 p = target.position;
            if (Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out var hit, 3f, surfaceMask, QueryTriggerInteraction.Ignore)) p.y = hit.point.y + 0.03f;
            else p.y -= 0.2f;
            transform.position = p;
            _t = 0f;
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            _target = null;
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        private void Update()
        {
            _t += Time.deltaTime;
            float s = 1f + Mathf.Sin(_t * pulseSpeed) * pulseAmount + Mathf.Max(0f, 0.35f - _t) * 1.2f;   // quick pop-in, then pulse
            var r = ring != null ? ring : transform;
            r.localScale = new Vector3(s, 1f, s);
            r.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
            if (pointer != null)
            {
                pointer.localPosition = new Vector3(0f, pointerHeight + Mathf.Sin(_t * 3.2f) * 0.12f, 0f);
                pointer.Rotate(0f, spinSpeed * 2f * Time.deltaTime, 0f, Space.World);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace WildSummit.Game.Level
{
    /// <summary>
    /// Death trap (owner request, D-64): a rotten plank bridge over a ravine. When the player steps on it, it creaks and
    /// shakes for <see cref="warningSeconds"/> (never under 2 s, master §19) and then gives way; the ravine below has a
    /// reset volume (non-graphic fade back to the checkpoint). Sprinting across beats the collapse; a safe route exists.
    /// Ticked by the level runtime on the game clock (pauses with the game) and restored on every respawn.
    /// </summary>
    public sealed class CollapsingBridge : MonoBehaviour
    {
        public enum State { Intact, Warning, Collapsed }

        public float warningSeconds = 2.0f;
        public string warningKey = "trap.bridge_warning";   // HUD text shown when it starts to give way
        public float fallSeconds = 1.2f;

        public State Current { get; private set; } = State.Intact;
        public event Action<CollapsingBridge> WarningStarted;
        public event Action<CollapsingBridge> CollapsedEvent;

        private BoxCollider _solid;
        private readonly List<Transform> _visuals = new List<Transform>();
        private readonly List<Vector3> _pos = new List<Vector3>();
        private readonly List<Quaternion> _rot = new List<Quaternion>();
        private float _t;

        private void Awake()
        {
            _solid = GetComponent<BoxCollider>();
            foreach (Transform c in transform)
                if (c.GetComponent<BridgeTrigger>() == null) { _visuals.Add(c); _pos.Add(c.localPosition); _rot.Add(c.localRotation); }
        }

        /// <summary>Called by the bridge's trigger when the player steps on.</summary>
        public void PlayerStepped()
        {
            if (Current != State.Intact) return;
            Current = State.Warning; _t = 0f;
            WarningStarted?.Invoke(this);
        }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            if (Current == State.Warning)
            {
                _t += dt;
                float k = Mathf.Clamp01(_t / Mathf.Max(0.01f, warningSeconds));
                for (int i = 0; i < _visuals.Count; i++)
                {
                    if (!_visuals[i]) continue;
                    float a = 0.015f + 0.06f * k;   // shaking grows toward the collapse
                    _visuals[i].localPosition = _pos[i] + new Vector3(Mathf.Sin(_t * 47f + i) * a, Mathf.Sin(_t * 61f + i * 2f) * a * 0.6f - k * 0.08f, Mathf.Sin(_t * 53f) * a * 0.5f);
                }
                if (_t >= warningSeconds)
                {
                    Current = State.Collapsed; _t = 0f;
                    if (_solid) _solid.enabled = false;
                    CollapsedEvent?.Invoke(this);
                }
            }
            else if (Current == State.Collapsed && _t < fallSeconds)
            {
                _t += dt;
                for (int i = 0; i < _visuals.Count; i++)
                {
                    if (!_visuals[i]) continue;
                    _visuals[i].localPosition = _pos[i] + Vector3.down * (4.9f * _t * _t);
                    _visuals[i].localRotation = _rot[i] * Quaternion.Euler(_t * 35f * (i % 2 == 0 ? 1f : -1f), 0f, _t * 25f);
                    if (_t >= fallSeconds) _visuals[i].gameObject.SetActive(false);
                }
            }
        }

        /// <summary>Back to intact (respawn / checkpoint restore).</summary>
        public void ResetState()
        {
            Current = State.Intact; _t = 0f;
            if (_solid) _solid.enabled = true;
            for (int i = 0; i < _visuals.Count; i++)
            {
                if (!_visuals[i]) continue;
                _visuals[i].gameObject.SetActive(true);
                _visuals[i].localPosition = _pos[i]; _visuals[i].localRotation = _rot[i];
            }
        }
    }
}

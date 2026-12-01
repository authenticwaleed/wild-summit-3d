using System;
using UnityEngine;
using WildSummit.Core.Art;
using WildSummit.Hazards;

namespace WildSummit.Game.Level
{
    /// <summary>
    /// Death trap (owner request, D-64): a waterfall that surges on a seeded cycle. Warning (≥ 2 s): rumble, the curtain
    /// widens and speeds up, plus a HUD warning; Active: a sheet of water sweeps across the path, and anyone in the zone
    /// is swept off (non-graphic fade back to the checkpoint). Calm phases are the safe window to cross.
    /// Built on the shared <see cref="HazardCycle"/>; ticked by the level runtime on the game clock; reset on respawn.
    /// </summary>
    public sealed class SurgeHazard : MonoBehaviour
    {
        public float warningSeconds = 2.2f, activeSeconds = 1.8f, cooldownSeconds = 1.0f, idleMin = 2.6f, idleMax = 4.0f;
        public ulong seed = 7;
        public string causeKey = "fail.swept";
        public Transform curtain;
        public WaterFlow curtainFlow;
        public GameObject sweep;

        private HazardCycle _cycle;
        private BoxCollider _zone;
        private Vector3 _curtainScale;
        private Vector2 _flowVelocity;

        public HazardPhase Phase => _cycle != null ? _cycle.Phase : HazardPhase.Idle;
        public float TimeUntilActive => _cycle != null ? _cycle.TimeUntilActive : 99f;
        public Bounds Zone => _zone != null ? _zone.bounds : new Bounds(transform.position, Vector3.zero);
        public event Action<SurgeHazard> WarningStarted;

        private void Awake()
        {
            _zone = GetComponent<BoxCollider>();
            if (curtain) _curtainScale = curtain.localScale;
            if (curtainFlow) _flowVelocity = curtainFlow.velocity;
            _cycle = new HazardCycle(warningSeconds, activeSeconds, cooldownSeconds, idleMin, idleMax, seed);
            _cycle.PhaseChanged += p => { if (p == HazardPhase.Warning) WarningStarted?.Invoke(this); };
            if (sweep) sweep.SetActive(false);
        }

        public void Tick(float dt)
        {
            if (_cycle == null || dt <= 0f) return;
            _cycle.Tick(dt);
            float widen = 1f, speed = 1f;
            switch (_cycle.Phase)
            {
                case HazardPhase.Warning:
                    float k = Mathf.Clamp01(1f - _cycle.TimeUntilActive / Mathf.Max(0.01f, _cycle.WarningSeconds));
                    widen = 1f + 0.1f * k; speed = 1f + 1.5f * k; break;   // modest widening: a wide curtain reached the camera on device
                case HazardPhase.Active: widen = 1.18f; speed = 3f; break;
            }
            if (curtain) curtain.localScale = new Vector3(_curtainScale.x, _curtainScale.y * widen, _curtainScale.z);   // curtain width is its local Y (rolled quad)
            if (curtainFlow) curtainFlow.velocity = _flowVelocity * speed;
            if (sweep && sweep.activeSelf != (_cycle.Phase == HazardPhase.Active)) sweep.SetActive(_cycle.Phase == HazardPhase.Active);
        }

        /// <summary>True while active and the given feet position is inside the surge zone.</summary>
        public bool IsSweeping(Vector3 feet) => _cycle != null && _cycle.Phase == HazardPhase.Active && _zone != null && _zone.bounds.Contains(feet + Vector3.up * 0.9f);

        public void ResetState()
        {
            _cycle?.Reset(seed);
            if (curtain) curtain.localScale = _curtainScale;
            if (curtainFlow) curtainFlow.velocity = _flowVelocity;
            if (sweep) sweep.SetActive(false);
        }
    }
}

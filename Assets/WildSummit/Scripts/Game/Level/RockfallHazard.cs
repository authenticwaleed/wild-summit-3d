using System;
using UnityEngine;
using WildSummit.Hazards;

namespace WildSummit.Game.Level
{
    /// <summary>
    /// Rockfall stretch (D-60; owner tuning: 35 damage per hit, D-66). Loose rocks fall from the cliff onto one stretch
    /// of path on a seeded cycle:
    /// - Warning (at least 2 s): pebble trickle, rumble, a darkening shadow on the landing zone and a HUD warning
    ///   (never colour alone). The rocks drop during the last half second and land as the cycle turns Active.
    /// - Active: anyone inside the zone is hit once per cycle. Alcoves beside the path lie outside the zone (cover).
    /// - Cooldown: the rocks crumble away so the path is clear again.
    /// Built on the shared <see cref="HazardCycle"/>; ticked by the level runtime on the game clock; reset on respawn.
    /// </summary>
    public sealed class RockfallHazard : MonoBehaviour
    {
        public float warningSeconds = 2.4f, activeSeconds = 0.8f, cooldownSeconds = 1.6f, idleMin = 2.2f, idleMax = 3.6f;
        public ulong seed = 11;
        public float damage = 35f;
        public float dropHeight = 10f, dropSeconds = 0.5f;
        public string causeKey = "fail.rockfall";
        public Transform[] rocks;        // visual only (no colliders); their authored pose is where they land
        public Renderer shadow;          // ground shadow over the landing zone
        public ParticleSystem pebbles;   // trickle during the warning
        public ParticleSystem dust;      // burst on impact

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private HazardCycle _cycle;
        private BoxCollider _zone;
        private Vector3[] _rest, _scale;
        private Quaternion[] _rot;
        private float _phaseTime;
        private bool _hitThisCycle;
        private MaterialPropertyBlock _mpb;

        public HazardPhase Phase => _cycle != null ? _cycle.Phase : HazardPhase.Idle;
        public float TimeUntilActive => _cycle != null ? _cycle.TimeUntilActive : 99f;
        public Bounds Zone => _zone != null ? _zone.bounds : new Bounds(transform.position, Vector3.zero);
        /// <summary>Shadow opacity right now (0 = hidden); for tests and diagnostics.</summary>
        public float ShadowAlpha { get; private set; }
        public bool RocksVisible => rocks != null && rocks.Length > 0 && rocks[0] != null && rocks[0].gameObject.activeSelf;
        public event Action<RockfallHazard> WarningStarted, Landed;

        private void Awake()
        {
            _zone = GetComponent<BoxCollider>();
            int n = rocks != null ? rocks.Length : 0;
            _rest = new Vector3[n]; _scale = new Vector3[n]; _rot = new Quaternion[n];
            for (int i = 0; i < n; i++)
                if (rocks[i]) { _rest[i] = rocks[i].position; _scale[i] = rocks[i].localScale; _rot[i] = rocks[i].rotation; }
            _mpb = new MaterialPropertyBlock();
            _cycle = new HazardCycle(warningSeconds, activeSeconds, cooldownSeconds, idleMin, idleMax, seed);
            _cycle.PhaseChanged += OnPhase;
            ShowIdle();
        }

        private void OnPhase(HazardPhase p)
        {
            _phaseTime = 0f;
            switch (p)
            {
                case HazardPhase.Warning:
                    _hitThisCycle = false;
                    if (pebbles) pebbles.Play();
                    WarningStarted?.Invoke(this);
                    break;
                case HazardPhase.Active:
                    if (pebbles) pebbles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    PlaceRocks(0f, 1f, 0f);
                    if (dust) dust.Play();
                    Landed?.Invoke(this);
                    break;
                case HazardPhase.Idle:
                    ShowIdle();
                    break;
            }
        }

        public void Tick(float dt)
        {
            if (_cycle == null || dt <= 0f) return;
            _cycle.Tick(dt);
            _phaseTime += dt;
            float a = 0f;
            switch (_cycle.Phase)
            {
                case HazardPhase.Warning:
                {
                    float k = Mathf.Clamp01(1f - _cycle.TimeUntilActive / Mathf.Max(0.01f, _cycle.WarningSeconds));
                    a = Mathf.Lerp(0.12f, 0.5f, k) + 0.08f * k * Mathf.Sin(_phaseTime * 14f);   // pulsing, darkening shadow
                    float left = _cycle.TimeUntilActive;
                    if (left < dropSeconds)
                    {
                        float f = 1f - left / dropSeconds;              // 0..1 through the drop
                        PlaceRocks(dropHeight * (1f - f * f), 1f, f);     // accelerating fall with a little spin
                    }
                    break;
                }
                case HazardPhase.Active:
                    a = Mathf.Lerp(0.5f, 0.3f, _phaseTime / Mathf.Max(0.01f, activeSeconds));
                    PlaceRocks(Mathf.Max(0f, 0.18f * Mathf.Sin(_phaseTime * 18f) * Mathf.Max(0f, 1f - _phaseTime / 0.35f)), 1f, 1f);   // small settle bounce
                    break;
                case HazardPhase.Cooldown:
                {
                    float k = Mathf.Clamp01(_phaseTime / Mathf.Max(0.01f, cooldownSeconds));
                    a = 0.3f * (1f - k);
                    PlaceRocks(-0.5f * k, 1f - k, 1f);                     // crumble away, path clear again
                    break;
                }
            }
            SetShadow(a);
        }

        /// <summary>True once per cycle while active when the feet are inside the landing zone (the caller applies damage).</summary>
        public bool TryHit(Vector3 feet)
        {
            if (_cycle == null || _cycle.Phase != HazardPhase.Active || _hitThisCycle || _zone == null) return false;
            if (!_zone.bounds.Contains(feet + Vector3.up * 0.9f)) return false;
            _hitThisCycle = true;
            return true;
        }

        public void ResetState()
        {
            _cycle?.Reset(seed);
            _phaseTime = 0f;
            _hitThisCycle = false;
            if (pebbles) pebbles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (dust) dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ShowIdle();
        }

        private void ShowIdle()
        {
            if (rocks != null)
                for (int i = 0; i < rocks.Length; i++)
                    if (rocks[i]) { rocks[i].gameObject.SetActive(false); rocks[i].position = _rest[i]; rocks[i].localScale = _scale[i]; rocks[i].rotation = _rot[i]; }
            SetShadow(0f);
        }

        private void PlaceRocks(float height, float scale, float spin)
        {
            if (rocks == null) return;
            for (int i = 0; i < rocks.Length; i++)
            {
                var r = rocks[i];
                if (!r) continue;
                if (!r.gameObject.activeSelf) r.gameObject.SetActive(true);
                float stagger = 0.35f * i;                              // rocks arrive a moment apart
                r.position = _rest[i] + Vector3.up * (height > 0f ? height * (1f + stagger) : height);
                r.localScale = _scale[i] * Mathf.Max(0.01f, scale);
                r.rotation = _rot[i] * Quaternion.Euler((1f - spin) * (160f + 50f * i), (1f - spin) * 70f * i, 0f);
            }
        }

        private void SetShadow(float a)
        {
            ShadowAlpha = Mathf.Max(0f, a);
            if (!shadow) return;
            bool show = ShadowAlpha > 0.005f;
            if (shadow.enabled != show) shadow.enabled = show;
            if (!show) return;
            shadow.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColor, new Color(0.06f, 0.05f, 0.04f, ShadowAlpha));
            shadow.SetPropertyBlock(_mpb);
        }
    }
}

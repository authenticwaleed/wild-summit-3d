using System;
using WildSummit.Core;

namespace WildSummit.Hazards
{
    public enum HazardPhase { Idle, Warning, Active, Cooldown }

    /// <summary>
    /// Deterministic hazard state machine (master §7, Guide §6.5): Idle → Warning (≥ 2 s) → Active → Cooldown → Idle.
    /// The idle delay is drawn from a seeded PCG32, so restoring a checkpoint with the same seed replays the same schedule.
    /// Pure C#; a MonoBehaviour drives it with the pausable game clock.
    /// </summary>
    public sealed class HazardCycle
    {
        public const float MinimumWarningSeconds = 2f;

        private readonly float _warning, _active, _cooldown, _idleMin, _idleMax;
        private Pcg32 _rng;
        private float _phaseTime;
        private float _idleDuration;

        public HazardPhase Phase { get; private set; } = HazardPhase.Idle;
        public ulong Seed { get; private set; }
        public int CyclesCompleted { get; private set; }
        public event Action<HazardPhase> PhaseChanged;

        public HazardCycle(float warningSeconds, float activeSeconds, float cooldownSeconds, float idleMin, float idleMax, ulong seed)
        {
            _warning = Math.Max(MinimumWarningSeconds, warningSeconds); // never shorter than 2 s
            _active = Math.Max(0.1f, activeSeconds);
            _cooldown = Math.Max(0f, cooldownSeconds);
            _idleMin = Math.Max(0f, idleMin);
            _idleMax = Math.Max(_idleMin, idleMax);
            Reset(seed);
        }

        public float WarningSeconds => _warning;

        /// <summary>Seconds until the next Active phase begins (0 while active). Used by the receiver forecast.</summary>
        public float TimeUntilActive
        {
            get
            {
                switch (Phase)
                {
                    case HazardPhase.Idle: return (_idleDuration - _phaseTime) + _warning;
                    case HazardPhase.Warning: return _warning - _phaseTime;
                    case HazardPhase.Active: return 0f;
                    default: return (_cooldown - _phaseTime) + _idleDuration + _warning; // approximate: next idle not drawn yet
                }
            }
        }

        public void Reset(ulong seed)
        {
            Seed = seed;
            _rng = new Pcg32(seed);
            CyclesCompleted = 0;
            Enter(HazardPhase.Idle, notify: false);
        }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            _phaseTime += dt;
            // A large dt may cross several phases; loop until the remaining time fits.
            for (int guard = 0; guard < 8; guard++)
            {
                float limit = Phase switch
                {
                    HazardPhase.Idle => _idleDuration,
                    HazardPhase.Warning => _warning,
                    HazardPhase.Active => _active,
                    _ => _cooldown,
                };
                if (_phaseTime < limit) break;
                float overflow = _phaseTime - limit;
                switch (Phase)
                {
                    case HazardPhase.Idle: Enter(HazardPhase.Warning); break;
                    case HazardPhase.Warning: Enter(HazardPhase.Active); break;
                    case HazardPhase.Active: Enter(HazardPhase.Cooldown); break;
                    default: CyclesCompleted++; Enter(HazardPhase.Idle); break;
                }
                _phaseTime = overflow;
            }
        }

        private void Enter(HazardPhase p, bool notify = true)
        {
            Phase = p;
            _phaseTime = 0f;
            if (p == HazardPhase.Idle) _idleDuration = _rng.Range(_idleMin, _idleMax);
            if (notify) PhaseChanged?.Invoke(p);
        }
    }
}

using System;
using UnityEngine;
using WildSummit.Core.Definitions;

namespace WildSummit.Player
{
    /// <summary>What the player is doing this frame, as far as vitals care.</summary>
    public struct VitalsContext
    {
        public bool Climbing;
        public bool Sprinting;          // grounded + moving + sprint held
        public bool Grounded;
        public bool Resting;            // anchored rest point (counts as safe recovery)
        public float SurfaceDrainMultiplier;   // 1 = rock; 1.5 = moss/wet (D-27)
        public float ExtraDrainMultiplier;     // hazards/temperature (1 = none)
        public float ExtraRecoveryMultiplier;  // temperature etc. (1 = none)
    }

    /// <summary>
    /// Stamina / health / energy rules (master §6, Guide §6.3). Pure C#: driven by the motor with the game clock.
    /// Clamp policy guarantees recovery is always possible in a safe zone.
    /// </summary>
    public sealed class PlayerVitals
    {
        private readonly PlayerTuning _t;
        private float _sinceDrain;

        public float Stamina { get; private set; }
        public float Health { get; private set; }
        public float Energy { get; private set; }
        public bool EnergyEnabled { get; set; }
        public bool DamageEnabled { get; set; } = true;   // false in safe levels (WS001)

        public float StaminaMax => _t.staminaMax;
        public float HealthMax => _t.healthMax;
        public float EnergyMax => _t.energyMax;
        public bool StaminaLow => Stamina <= _t.staminaMax * _t.staminaWarningFraction;
        public bool EnergyLow => EnergyEnabled && Energy < _t.lowEnergyThreshold;
        public bool IsDead => Health <= 0f;

        public event Action Exhausted;       // stamina reached 0 while draining
        public event Action Died;            // health reached 0
        public event Action Changed;

        public PlayerVitals(PlayerTuning tuning)
        {
            _t = tuning ? tuning : throw new ArgumentNullException(nameof(tuning));
            Stamina = _t.staminaMax; Health = _t.healthMax; Energy = _t.energyMax;
        }

        public void Tick(float dt, in VitalsContext c)
        {
            if (dt <= 0f) return;
            float before = Stamina;

            float drain = 0f;
            if (c.Climbing && !c.Resting)
            {
                float mult = Mathf.Clamp(Positive(c.SurfaceDrainMultiplier) * Positive(c.ExtraDrainMultiplier), 0f, _t.maxDrainMultiplier);
                drain = _t.climbDrain * mult;
            }
            else if (c.Sprinting) drain = _t.sprintDrain;

            if (drain > 0f)
            {
                _sinceDrain = 0f;
                Stamina = Mathf.Max(0f, Stamina - drain * dt);
                if (before > 0f && Stamina <= 0f) Exhausted?.Invoke();
            }
            else
            {
                _sinceDrain += dt;
                bool safe = (c.Grounded || c.Resting) && !c.Sprinting;
                if (safe && _sinceDrain >= _t.recoveryDelay)
                {
                    float rec = Positive(c.ExtraRecoveryMultiplier) * (EnergyLow ? _t.lowEnergyRecoveryMultiplier : 1f);
                    rec = Mathf.Max(rec, _t.minRecoveryMultiplier);
                    Stamina = Mathf.Min(_t.staminaMax, Stamina + _t.recoveryRate * rec * dt);
                }
            }

            if (EnergyEnabled) Energy = Mathf.Max(0f, Energy - _t.energyDrainPerSecond * dt);
            if (!Mathf.Approximately(before, Stamina) || EnergyEnabled) Changed?.Invoke();
        }

        /// <summary>Fall damage from landing speed (positive m/s). Returns the damage applied.</summary>
        public float ApplyFallDamage(float landingSpeed)
        {
            float dmg = ComputeFallDamage(landingSpeed, _t);
            if (dmg > 0f) Damage(dmg);
            return DamageEnabled ? dmg : 0f;
        }

        public static float ComputeFallDamage(float landingSpeed, PlayerTuning t)
        {
            if (landingSpeed <= t.fallSafeSpeed) return 0f;
            return Mathf.Min(t.fallDamageCap, (landingSpeed - t.fallSafeSpeed) * t.fallDamagePerSpeed);
        }

        public void Damage(float amount)
        {
            if (!DamageEnabled || amount <= 0f || IsDead) return;
            Health = Mathf.Max(0f, Health - amount);
            Changed?.Invoke();
            if (Health <= 0f) Died?.Invoke();
        }

        public void Heal(float amount) { if (amount > 0f && !IsDead) { Health = Mathf.Min(_t.healthMax, Health + amount); Changed?.Invoke(); } }
        public void AddEnergy(float amount) { if (amount > 0f) { Energy = Mathf.Min(_t.energyMax, Energy + amount); Changed?.Invoke(); } }
        public void RefillStamina() { Stamina = _t.staminaMax; _sinceDrain = _t.recoveryDelay; Changed?.Invoke(); }

        /// <summary>Restore values (checkpoint/respawn). Health uses the respawn floor when requested (D-13).</summary>
        public void Restore(float health, float stamina, float energy, bool applyRespawnFloor)
        {
            Health = Mathf.Clamp(applyRespawnFloor ? Mathf.Max(health, _t.respawnHealthFloor) : health, 1f, _t.healthMax);
            Stamina = Mathf.Clamp(stamina, 0f, _t.staminaMax);
            Energy = Mathf.Clamp(energy, 0f, _t.energyMax);
            _sinceDrain = _t.recoveryDelay;
            Changed?.Invoke();
        }

        private static float Positive(float m) => m <= 0f ? 1f : m;
    }
}

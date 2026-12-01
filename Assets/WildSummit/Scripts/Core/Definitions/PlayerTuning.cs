using System;
using System.Collections.Generic;
using UnityEngine;

namespace WildSummit.Core.Definitions
{
    // NOTE: ScriptableObjects are read-only at runtime (master §10). Runtime state lives in plain C# objects.

    /// <summary>Player tuning (Guide §6.1–6.3). Spec values unmarked; † = developer default, tune from evidence.</summary>
    [CreateAssetMenu(menuName = "Wild Summit/Player Tuning", fileName = "PlayerTuning")]
    public sealed class PlayerTuning : ScriptableObject
    {
        [Header("Movement (master §6)")]
        public float walkSpeed = 3.5f;
        public float sprintSpeed = 5.6f;   // owner 2026-12-01: "increase the running speed a little" (was 5.0)
        public float climbSpeed = 1.8f;
        public float jumpHeight = 1f;
        public float gravity = -18f;
        [Tooltip("†")] public float airControl = 0.6f;
        [Tooltip("†")] public float terminalFallSpeed = 30f;
        [Tooltip("†")] public float coyoteTime = 0.1f;
        [Tooltip("†")] public float jumpBuffer = 0.12f;

        [Header("Body / camera (†)")]
        public float controllerHeight = 1.8f;
        public float controllerRadius = 0.3f;
        public float eyeHeight = 1.6f;
        public float pitchMin = -80f;
        public float pitchMax = 80f;

        [Header("Third person (D-57, †)")]
        [Tooltip("Seconds for the body to turn toward the movement direction (grounded).")]
        public float tpTurnSmoothTime = 0.08f;
        public float tpAirTurnSmoothTime = 0.25f;
        public float tpPitchMin = -40f;
        public float tpPitchMax = 70f;
        [Tooltip("Height of the camera follow target (shoulder) above the feet.")]
        public float tpTargetHeight = 1.5f;

        [Header("Crouch (D-57, †)")]
        public float crouchHeight = 1.15f;
        public float crouchEyeHeight = 1.0f;
        public float crouchSpeedMultiplier = 0.5f;

        [Header("Climbing (reach is spec; rest †)")]
        public float reach = 1.5f;
        public float grabSphereRadius = 0.12f;
        public float minWallAngle = 55f;
        public float maxWallAngle = 125f;
        public float grabCooldown = 0.3f;
        public float minGrabStamina = 10f;
        public float attachDuration = 0.15f;
        public float pushOffSpeed = 0.5f;
        public float wallStandoff = 0.05f;
        public float mantleMaxHeight = 1.2f;
        public float mantleDuration = 0.6f;
        public float mantleForward = 0.45f;
        [Tooltip("† Max ledge height (above feet) for a mantle started from the ground")] public float groundMantleMaxHeight = 1.6f;
        [Tooltip("† Hands height as a fraction of body height while climbing")] public float chestHeightFraction = 0.72f;

        [Header("Stamina (master §6; warning/delay †)")]
        public float staminaMax = 100f;
        public float climbDrain = 8f;
        public float sprintDrain = 5f;
        public float recoveryRate = 12f;
        public float recoveryDelay = 0.5f;
        [Range(0, 1)] public float staminaWarningFraction = 0.25f;

        [Header("Health / fall damage (master §6; values †)")]
        public float healthMax = 100f;
        public float fallSafeSpeed = 8f;
        public float fallDamagePerSpeed = 6f;
        public float fallDamageCap = 60f;
        public float respawnHealthFloor = 50f;

        [Header("Energy (D-05: on from L2; drain/effect †)")]
        public float energyMax = 100f;
        public float energyDrainPerSecond = 0.15f;
        public float lowEnergyThreshold = 25f;
        public float lowEnergyRecoveryMultiplier = 0.75f;
        public float levelEntryEnergyFloor = 25f;

        [Header("Modifier clamp (†)")]
        public float maxDrainMultiplier = 2f;
        public float minRecoveryMultiplier = 0.4f;

        public float JumpVelocity => Mathf.Sqrt(2f * jumpHeight * -gravity);
    }
}

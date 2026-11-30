using System;
using System.Collections.Generic;
using UnityEngine;

namespace WildSummit.Core.Definitions
{
    [CreateAssetMenu(menuName = "Wild Summit/Surface", fileName = "Surface")]
    public sealed class SurfaceDefinition : ScriptableObject
    {
        public string id = "surf.rock";
        public string displayNameKey = "surface.rock";
        [Tooltip("Stamina drain multiplier while climbing (D-27). Moss/wet 1.5 = 'reduced grip'.")]
        public float staminaDrainMultiplier = 1f;
        public bool verticalOnly;
        [Tooltip("Idle slip speed m/s (off by default, D-27)")] public float idleSlipSpeed;
        public Color greyboxColor = new Color(0.55f, 0.55f, 0.58f);
    }
}

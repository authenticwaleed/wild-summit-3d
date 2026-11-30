using System;
using System.Collections.Generic;
using UnityEngine;

namespace WildSummit.Core.Definitions
{
    [CreateAssetMenu(menuName = "Wild Summit/Hazard", fileName = "Hazard")]
    public sealed class HazardDefinition : ScriptableObject
    {
        public string id = "hz.rockfall";
        public string displayNameKey = "hazard.rockfall";
        [Min(2f)] public float warningSeconds = 2.5f;   // ≥ 2 s (master §7)
        public float activeSeconds = 2f;
        public float cooldownSeconds = 4f;
        public float damage = 25f;
        public bool resetsPlayer;
    }
}

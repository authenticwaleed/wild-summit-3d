using UnityEngine;
using WildSummit.Core.Definitions;

namespace WildSummit.Climbing
{
    /// <summary>Marks a collider (on the Climbable layer) as climbable and gives it a surface type (rock, moss, ice…).</summary>
    [DisallowMultipleComponent]
    public sealed class ClimbSurface : MonoBehaviour
    {
        [SerializeField] private SurfaceDefinition surface;

        public SurfaceDefinition Definition => surface;
        public float DrainMultiplier => surface != null ? surface.staminaDrainMultiplier : 1f;
        public bool VerticalOnly => surface != null && surface.verticalOnly;

        public void SetSurface(SurfaceDefinition definition) => surface = definition;
    }
}

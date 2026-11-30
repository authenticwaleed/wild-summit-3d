using UnityEngine;

namespace WildSummit.Game.Level
{
    /// <summary>
    /// Route point for the guide arrow on winding levels (D-59). The arrow points at the lowest-order waypoint the player
    /// has not reached yet, then at the objective as before. A waypoint counts as reached when the player comes within
    /// <see cref="radius"/>. Place one at each checkpoint so a respawn resumes guidance from there.
    /// </summary>
    public sealed class GuideWaypoint : MonoBehaviour
    {
        public int order;
        public float radius = 4f;
        [Tooltip("Only guide while this objective step is current (empty = while any objective is open).")]
        public string objectiveStepId;
    }
}

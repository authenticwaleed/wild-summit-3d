using UnityEngine;

namespace WildSummit.Game.Level
{
    /// <summary>Trigger volume on top of a <see cref="CollapsingBridge"/>.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class BridgeTrigger : MonoBehaviour
    {
        public CollapsingBridge bridge;
        private void OnTriggerEnter(Collider other) { if (bridge != null && LevelTrigger.IsPlayer(other)) bridge.PlayerStepped(); }
    }
}

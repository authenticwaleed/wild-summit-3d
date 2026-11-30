using System;
using UnityEngine;
using WildSummit.Player;

namespace WildSummit.Game.Level
{
    /// <summary>Volume that completes an objective step and/or awards the optional token when the player enters (e.g. signal markers, ledges, dry route).</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class ReachTrigger : MonoBehaviour
    {
        public string objectiveStepId;
        public string tokenId;
        public string toastKey;
        public event Action<ReachTrigger> Entered;
        private void OnTriggerEnter(Collider other) { if (LevelTrigger.IsPlayer(other)) Entered?.Invoke(this); }
    }
}

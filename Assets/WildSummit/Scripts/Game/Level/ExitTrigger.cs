using System;
using UnityEngine;
using WildSummit.Player;

namespace WildSummit.Game.Level
{
    /// <summary>Level exit. Counts only when all objective steps are complete (master §19).</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class ExitTrigger : MonoBehaviour
    {
        public event Action<ExitTrigger> Entered;
        private void OnTriggerEnter(Collider other) { if (LevelTrigger.IsPlayer(other)) Entered?.Invoke(this); }
    }
}

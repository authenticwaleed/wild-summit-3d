using System;
using UnityEngine;
using WildSummit.Player;

namespace WildSummit.Game.Level
{
    /// <summary>Water/crevasse/out-of-bounds volume: non-graphic fade, return to checkpoint, explain the cause (master §3, §19).</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class ResetVolume : MonoBehaviour
    {
        public string causeKey = "fail.out_of_bounds";
        public event Action<ResetVolume> Entered;
        private void OnTriggerEnter(Collider other) { if (LevelTrigger.IsPlayer(other)) Entered?.Invoke(this); }
    }
}

using System;
using UnityEngine;
using WildSummit.Player;

namespace WildSummit.Game.Level
{
    /// <summary>
    /// CP0 safe start, CP1 before the principal challenge, CP2 exit after objectives; CP1A… are assist-only (master §19, D-14).
    /// The transform is the spawn pose (feet position + facing).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class CheckpointMarker : MonoBehaviour
    {
        public string checkpointId = "CP0";
        public bool assistOnly;
        public event Action<CheckpointMarker> Entered;

        /// <summary>Ordering key: CP1 = 10, CP1A = 11, CP2 = 20.</summary>
        public int Order
        {
            get
            {
                if (string.IsNullOrEmpty(checkpointId) || checkpointId.Length < 3) return 0;
                int digit = checkpointId[2] - '0';
                int suffix = checkpointId.Length > 3 ? char.ToUpperInvariant(checkpointId[3]) - 'A' + 1 : 0;
                return digit * 10 + suffix;
            }
        }

        private void OnTriggerEnter(Collider other) { if (LevelTrigger.IsPlayer(other)) Entered?.Invoke(this); }
    }
}

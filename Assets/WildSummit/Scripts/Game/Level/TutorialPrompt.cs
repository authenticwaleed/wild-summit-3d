using System;
using UnityEngine;
using WildSummit.Player;

namespace WildSummit.Game.Level
{
    /// <summary>Shows a one-action-at-a-time onboarding prompt while the player is inside the volume (master §5).</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class TutorialPrompt : MonoBehaviour
    {
        public string textKey;
        public bool requiresReceiver;
        public event Action<TutorialPrompt, bool> Changed;   // inside?
        private void OnTriggerEnter(Collider other) { if (LevelTrigger.IsPlayer(other)) Changed?.Invoke(this, true); }
        private void OnTriggerExit(Collider other) { if (LevelTrigger.IsPlayer(other)) Changed?.Invoke(this, false); }
    }
}

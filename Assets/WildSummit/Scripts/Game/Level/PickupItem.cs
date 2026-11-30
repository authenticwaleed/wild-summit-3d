using System;
using UnityEngine;
using WildSummit.Player;

namespace WildSummit.Game.Level
{
    /// <summary>A world pickup (supply, tool or quest item). Optionally completes an objective step when collected.</summary>
    public sealed class PickupItem : Interactable
    {
        public string itemId;
        public int count = 1;
        public string objectiveStepId;
        public override string PromptKey => "prompt.pickup";
    }
}

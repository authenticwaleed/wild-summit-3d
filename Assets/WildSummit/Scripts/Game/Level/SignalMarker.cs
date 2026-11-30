using System;
using UnityEngine;
using WildSummit.Player;

namespace WildSummit.Game.Level
{
    /// <summary>Receiver signal waypoint (G-01). The receiver points at the lowest-order marker whose step is incomplete.</summary>
    public sealed class SignalMarker : MonoBehaviour
    {
        public int order;
        public string objectiveStepId;
    }
}

using System;
using UnityEngine;
using WildSummit.Player;

namespace WildSummit.Game.Level
{
    /// <summary>Shared helper: true if the collider belongs to the player rig.</summary>
    public static class LevelTrigger
    {
        public static bool IsPlayer(Collider other) => other != null && other.GetComponentInParent<PlayerMotor>() != null;
    }
}

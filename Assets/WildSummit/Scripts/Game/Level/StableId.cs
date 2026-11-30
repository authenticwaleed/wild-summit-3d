using System;
using UnityEngine;
using WildSummit.Player;

namespace WildSummit.Game.Level
{
    /// <summary>Stable per-level identity for snapshots, validation and route bots (Guide §15). Unique within a level.</summary>
    [DisallowMultipleComponent]
    public sealed class StableId : MonoBehaviour
    {
        public string id;
    }
}

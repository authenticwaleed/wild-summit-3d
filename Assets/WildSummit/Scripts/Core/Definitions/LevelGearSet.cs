using System;
using System.Collections.Generic;
using UnityEngine;

namespace WildSummit.Core.Definitions
{
    /// <summary>
    /// Collectable climbing gear for one level (owner request, D-81): every piece is required before the exit opens.
    /// Loaded at runtime from <c>Resources/Gear/{levelId}</c>; built by the editor GearArtBuilder from the owner's pictures.
    /// </summary>
    [CreateAssetMenu(menuName = "Wild Summit/Level Gear Set")]
    public sealed class LevelGearSet : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string id;            // e.g. "helmet" (saved as "gear:helmet")
            public string nameKey;       // localisation key, e.g. "gear.helmet"
            public Material card;        // the floating picture badge (unlit, alpha-clipped, double-sided)
            public Sprite icon;          // the item cut out of its background (UI)
            public Vector3 position;     // ground point under the badge (world space)
            public float height = 1.15f; // badge centre above the ground
            public float size = 0.85f;   // badge width/height in metres
            [Tooltip("Route section (guide waypoint order) the piece belongs to: the guide leads to it before that waypoint.")]
            public int section;
        }

        public List<Entry> items = new List<Entry>();

        public const string ResourcesFolder = "Gear";
        public static LevelGearSet Load(string levelId) => string.IsNullOrEmpty(levelId) ? null : Resources.Load<LevelGearSet>(ResourcesFolder + "/" + levelId);
    }
}

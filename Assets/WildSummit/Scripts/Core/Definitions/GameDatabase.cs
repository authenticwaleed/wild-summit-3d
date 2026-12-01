using System;
using System.Collections.Generic;
using UnityEngine;

namespace WildSummit.Core.Definitions
{
    /// <summary>Root content database referenced by the composition root (no Resources lookups).</summary>
    [CreateAssetMenu(menuName = "Wild Summit/Game Database", fileName = "GameDatabase")]
    public sealed class GameDatabase : ScriptableObject
    {
        public PlayerTuning tuning;
        public TextAsset stringsEnglish;
        public List<ChapterDefinition> chapters = new List<ChapterDefinition>();
        public List<ItemDefinition> items = new List<ItemDefinition>();
        public List<SurfaceDefinition> surfaces = new List<SurfaceDefinition>();
        public List<HazardDefinition> hazards = new List<HazardDefinition>();
        public List<LevelManifest> levels = new List<LevelManifest>();

        [Header("Presentation (art pass, D-48)")]
        [Tooltip("First-person arms prefab (FirstPersonArms component), parented to the gameplay camera.")]
        public GameObject firstPersonArms;
        [Tooltip("Third-person body (Animator + ThirdPersonAnimator). Temporary prototype Rowan until the production model (KI-020).")]
        public GameObject playerBody;
        [Tooltip("UI art set (shapes, glyphs, owner art). Built by Wild Summit/Art/Build UI Art.")]
        public UiTheme uiTheme;
        [Tooltip("Music + sound effects (original, synthesised). Built by Wild Summit/Audio/Build Audio Set.")]
        public AudioSet audio;
        public AdConfiguration ads;   // D-71 (test ids in the repo; real ids from .env at release build time)

        [NonSerialized] private Dictionary<string, ItemDefinition> _items;
        [NonSerialized] private Dictionary<string, LevelManifest> _levels;

        // Caches self-heal: in the editor Unity may unload/reload asset instances (e.g. on scene switches),
        // leaving destroyed objects in a stale cache. A destroyed hit triggers a rebuild.
        public ItemDefinition Item(string id)
        {
            if (id == null) return null;
            if (_items == null || (_items.TryGetValue(id, out var cached) && cached == null))
            { _items = new Dictionary<string, ItemDefinition>(); foreach (var i in items) if (i) _items[i.id] = i; }
            return _items.TryGetValue(id, out var d) ? d : null;
        }

        public LevelManifest Level(string levelId)
        {
            if (levelId == null) return null;
            if (_levels == null || (_levels.TryGetValue(levelId, out var cached) && cached == null))
            { _levels = new Dictionary<string, LevelManifest>(); foreach (var l in levels) if (l) _levels[l.levelId] = l; }
            return _levels.TryGetValue(levelId, out var m) ? m : null;
        }

        public ChapterDefinition ChapterFor(int levelNumber)
        {
            foreach (var c in chapters) if (c && c.Contains(levelNumber)) return c;
            return null;
        }

        public bool EnergyEnabledFor(LevelManifest m)
        {
            if (m == null) return false;
            if (m.energy == EnergyOverride.ForceOn) return true;
            if (m.energy == EnergyOverride.ForceOff) return false;
            var ch = ChapterFor(Ids.LevelNumber(m.levelId));
            return ch != null && ch.energyEnabled;
        }

        public void InvalidateCaches() { _items = null; _levels = null; }
    }
}

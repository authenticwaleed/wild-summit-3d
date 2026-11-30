using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using WildSummit.Core;
using WildSummit.Core.Definitions;

namespace WildSummit.EditorTools.Data
{
    /// <summary>
    /// Creates the core content assets if missing (tuning, surfaces, items, chapters, hazards) and (re)links the
    /// GameDatabase. Existing assets are never overwritten, so tuned values survive. Idempotent.
    /// Batch: -executeMethod WildSummit.EditorTools.Data.ContentBootstrap.RunBatch
    /// </summary>
    public static class ContentBootstrap
    {
        public const string Root = "Assets/WildSummit/Data";
        public const string DatabasePath = Root + "/GameDatabase.asset";
        public const string StringsPath = Root + "/Authored/Strings/en.json";

        [MenuItem("Wild Summit/Data/Bootstrap Content Assets")]
        public static void Run()
        {
            var tuning = LoadOrCreate<PlayerTuning>($"{Root}/Authored/Tuning/PlayerTuning.asset", _ => { });

            var surfaces = new[]
            {
                Surface("surf.rock", 1.0f, false, new Color(0.52f, 0.50f, 0.48f)),
                Surface("surf.moss", 1.5f, false, new Color(0.30f, 0.52f, 0.28f)),
                Surface("surf.wet_rock", 1.5f, false, new Color(0.33f, 0.40f, 0.46f)),
                Surface("surf.ice", 1.75f, false, new Color(0.70f, 0.86f, 0.95f)),
                Surface("surf.basalt", 1.5f, false, new Color(0.20f, 0.20f, 0.22f)),
                Surface("surf.metal", 1.0f, false, new Color(0.55f, 0.60f, 0.66f)),
                Surface("surf.wood", 1.0f, false, new Color(0.55f, 0.40f, 0.25f)),
                Surface("surf.ladder", 0.75f, true, new Color(0.62f, 0.52f, 0.30f)),
                Surface("surf.ground", 1.0f, false, new Color(0.78f, 0.72f, 0.56f)),
            };

            var items = new[]
            {
                Item(Ids.Items.Food, ItemCategory.Supply, 3, ItemEffect.Energy, 25f, new Color(0.95f, 0.65f, 0.20f)),
                Item(Ids.Items.Bandage, ItemCategory.Supply, 3, ItemEffect.Heal, 30f, new Color(0.90f, 0.25f, 0.25f)),
                Item(Ids.Items.Anchor, ItemCategory.Supply, 3, ItemEffect.None, 0f, new Color(0.85f, 0.85f, 0.85f)),
                Item(Ids.Items.Battery, ItemCategory.Supply, 3, ItemEffect.HeadlampCharge, 50f, new Color(0.95f, 0.85f, 0.20f)),
                Item(Ids.Items.ThermalPack, ItemCategory.Supply, 3, ItemEffect.Warmth, 60f, new Color(0.95f, 0.45f, 0.15f)),
                Item(Ids.Tools.Receiver, ItemCategory.Tool, 1, ItemEffect.None, 0f, new Color(0.35f, 0.78f, 1.00f)),
                Item(Ids.Tools.Headlamp, ItemCategory.Tool, 1, ItemEffect.None, 0f, new Color(1.00f, 0.95f, 0.70f)),
                Item(Ids.Quest.RelayFuse, ItemCategory.Quest, 1, ItemEffect.None, 0f, new Color(0.84f, 0.69f, 0.30f)),
                Item(Ids.Quest.RelayBattery, ItemCategory.Quest, 1, ItemEffect.None, 0f, new Color(0.40f, 0.95f, 0.55f)),
                Item(Ids.Quest.PowerCell, ItemCategory.Quest, 1, ItemEffect.None, 0f, new Color(0.30f, 0.60f, 1.00f)),
                Item(Ids.Quest.AccessModule, ItemCategory.Quest, 1, ItemEffect.None, 0f, new Color(0.70f, 0.40f, 1.00f)),
            };

            var chapters = new[]
            {
                Chapter(Ids.Chapters.Tutorial, "Beach Camp", 0, 1, 1, false, Hex("#F4EBD6")),
                Chapter(Ids.Chapters.LostJungle, "Lost Jungle", 1, 2, 18, true, Hex("#36B36B")),
                Chapter(Ids.Chapters.CrystalCaves, "Crystal Caves", 2, 19, 34, true, Hex("#B062FF")),
                Chapter(Ids.Chapters.FrozenHeights, "Frozen Heights", 3, 35, 50, true, Hex("#58C6FF")),
                Chapter(Ids.Chapters.AncientRuins, "Ancient Ruins", 4, 51, 66, true, Hex("#D6B04C")),
                Chapter(Ids.Chapters.BurningMountain, "Burning Mountain", 5, 67, 83, true, Hex("#E84B3C")),
                Chapter(Ids.Chapters.SkyFortress, "Sky Fortress", 6, 84, 100, true, Hex("#6F7A8C")),
            };

            var hazards = new[]
            {
                LoadOrCreate<HazardDefinition>($"{Root}/Authored/Hazards/hz.rockfall.asset", h =>
                {
                    h.id = "hz.rockfall"; h.displayNameKey = "hazard.rockfall"; h.warningSeconds = 2.5f; h.activeSeconds = 2f; h.cooldownSeconds = 4f; h.damage = 25f;
                }),
            };

            var db = LoadOrCreate<GameDatabase>(DatabasePath, _ => { });
            db.tuning = tuning;
            db.stringsEnglish = AssetDatabase.LoadAssetAtPath<TextAsset>(StringsPath);
            db.surfaces = surfaces.ToList();
            db.items = items.ToList();
            db.chapters = chapters.OrderBy(c => c.order).ToList();
            db.hazards = hazards.ToList();
            db.levels = AssetDatabase.FindAssets("t:LevelManifest", new[] { LevelCatalogImporter.ManifestFolder })
                .Select(g => AssetDatabase.LoadAssetAtPath<LevelManifest>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(m => m != null).OrderBy(m => m.levelId).ToList();
            db.InvalidateCaches();
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            Debug.Log($"[WS-BOOTSTRAP] tuning={(tuning ? "ok" : "missing")} surfaces={db.surfaces.Count} items={db.items.Count} chapters={db.chapters.Count} hazards={db.hazards.Count} levels={db.levels.Count} strings={(db.stringsEnglish ? "ok" : "MISSING")}");
        }

        public static void RunBatch() => BatchUtil.Run("ContentBootstrap", Run);

        private static SurfaceDefinition Surface(string id, float drain, bool vertical, Color c) =>
            LoadOrCreate<SurfaceDefinition>($"{Root}/Authored/Surfaces/{id}.asset", s =>
            {
                s.id = id; s.displayNameKey = "surface." + id.Substring(5); s.staminaDrainMultiplier = drain; s.verticalOnly = vertical; s.greyboxColor = c;
            });

        private static ItemDefinition Item(string id, ItemCategory cat, int stack, ItemEffect effect, float amount, Color c) =>
            LoadOrCreate<ItemDefinition>($"{Root}/Authored/Items/{id}.asset", i =>
            {
                i.id = id; i.category = cat; i.maxStack = stack; i.effect = effect; i.effectAmount = amount; i.displayNameKey = id + ".name"; i.greyboxColor = c;
            });

        private static ChapterDefinition Chapter(string id, string region, int order, int first, int last, bool energy, Color accent) =>
            LoadOrCreate<ChapterDefinition>($"{Root}/Authored/Chapters/{id}.asset", c =>
            {
                c.id = id; c.region = region; c.order = order; c.firstLevel = first; c.lastLevel = last; c.energyEnabled = energy; c.accent = accent;
                c.displayNameKey = "chapter." + id;
            });

        private static T LoadOrCreate<T>(string path, System.Action<T> init) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            a = ScriptableObject.CreateInstance<T>();
            init(a);
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.white;
    }
}

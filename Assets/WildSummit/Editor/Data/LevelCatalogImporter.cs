using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using WildSummit.Core;
using WildSummit.Core.Definitions;

namespace WildSummit.EditorTools.Data
{
    /// <summary>Structured meaning of one supply/prerequisite string from levels.json (Guide §7 mapping table).</summary>
    public sealed class SupplyMapping
    {
        public readonly List<(string itemId, int count)> Pickups = new List<(string, int)>();
        public string Note;
    }

    /// <summary>
    /// All 20 distinct "guaranteed_supply_or_prerequisite" strings → structured data. Unmapped strings fail validation.
    /// Quest prerequisites/consumption come from QuestMatrix (master §21), not from these strings.
    /// </summary>
    public static class CatalogMapping
    {
        private static readonly Dictionary<string, SupplyMapping> Map = Build();

        private static Dictionary<string, SupplyMapping> Build()
        {
            var m = new Dictionary<string, SupplyMapping>(StringComparer.Ordinal);
            void Add(string key, string note, params (string, int)[] pickups)
            {
                var s = new SupplyMapping { Note = note };
                s.Pickups.AddRange(pickups);
                m[key] = s;
            }
            Add("Food", "guaranteed pickup", (Ids.Items.Food, 1));
            Add("Bandage", "guaranteed pickup", (Ids.Items.Bandage, 1));
            Add("Anchor", "guaranteed pickup", (Ids.Items.Anchor, 1));
            Add("Thermal pack", "guaranteed pickup", (Ids.Items.ThermalPack, 1));
            Add("Battery", "guaranteed pickup (headlamp charge, not a quest battery)", (Ids.Items.Battery, 1));
            Add("Food, bandage", "guaranteed pickups", (Ids.Items.Food, 1), (Ids.Items.Bandage, 1));
            Add("Headlamp", "tool grant via objective (QuestMatrix L18)");
            Add("Headlamp charge", "guaranteed battery pickup for the headlamp", (Ids.Items.Battery, 1));
            Add("Relay battery quest item", "quest item collected by objective (QuestMatrix L23)");
            Add("Quest battery reserved from L23", "prerequisite + consumption (QuestMatrix L32)");
            Add("Fuse guaranteed from L12", "prerequisite + consumption (QuestMatrix L16)");
            Add("Power cell quest item", "quest item collected by objective (QuestMatrix L42)");
            Add("Quest power cell retained", "prerequisite, retained (QuestMatrix L48)");
            Add("Access module quest item", "quest item collected by objective (QuestMatrix L61)");
            Add("Module retained", "prerequisite, retained (QuestMatrix L63)");
            Add("Power cell and module retained", "prerequisites, retained (QuestMatrix L80)");
            Add("Quest cell from L42", "prerequisite + consumption (QuestMatrix L93)");
            Add("Quest module from L61", "prerequisite + consumption (QuestMatrix L94)");
            Add("Power and access flags required", "beacon prerequisites (QuestMatrix L97)");
            Add("All rescue flags required", "all rescue flags (QuestMatrix L100)");
            return m;
        }

        public static IReadOnlyCollection<string> KnownStrings => Map.Keys;
        public static bool TryGet(string supply, out SupplyMapping mapping) => Map.TryGetValue(supply ?? string.Empty, out mapping);

        public static string SceneName(int number, string levelName)
        {
            string pascal = string.Concat(Regex.Split(levelName ?? string.Empty, "[^A-Za-z0-9]+")
                .Where(w => w.Length > 0).Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1)));
            return $"WS{number:000}_{pascal}";
        }
    }

    /// <summary>
    /// Imports Docs/WildSummit/levels.json (unchanged canonical input) into generated LevelDefinitions and creates
    /// missing authored LevelManifests. Never overwrites an existing manifest (master §22). Dry-run supported.
    /// Batch: -executeMethod WildSummit.EditorTools.Data.LevelCatalogImporter.ImportBatch
    /// </summary>
    public static class LevelCatalogImporter
    {
        public const int ImporterVersion = 1;
        public const string GeneratedFolder = "Assets/WildSummit/Data/Generated/Levels";
        public const string ManifestFolder = "Assets/WildSummit/Data/Authored/Levels";

        [Serializable] public sealed class Row
        {
            public string id; public int number; public string region; public string name; public string start; public string finish;
            public string objective; public string hazard; public string guaranteed_supply_or_prerequisite; public string optional_discovery;
            public string predecessor; public string successor; public string[] checkpoint_ids; public int[] target_minutes;
        }
        [Serializable] public sealed class Catalog { public int schema_version; public int level_count; public Row[] levels; }

        public static string LevelsJsonPath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "WildSummit", "levels.json"));

        public static Catalog ReadCatalog(out string sha256)
        {
            var bytes = File.ReadAllBytes(LevelsJsonPath);
            using (var sha = SHA256.Create()) sha256 = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
            return JsonUtility.FromJson<Catalog>(Encoding.UTF8.GetString(bytes));
        }

        [MenuItem("Wild Summit/Data/Import Level Catalog (dry run)")]
        public static void DryRunMenu() => Debug.Log(Run(dryRun: true));

        [MenuItem("Wild Summit/Data/Import Level Catalog")]
        public static void ImportMenu() => Debug.Log(Run(dryRun: false));

        public static void ImportBatch() => BatchUtil.Run("ImportLevelCatalog", () => Debug.Log(Run(dryRun: false)));

        public static string Run(bool dryRun)
        {
            var catalog = ReadCatalog(out string sha);
            if (catalog?.levels == null || catalog.levels.Length != Ids.LevelCount)
                throw new InvalidDataException($"levels.json must contain {Ids.LevelCount} rows");

            var unmapped = catalog.levels.Where(r => !CatalogMapping.TryGet(r.guaranteed_supply_or_prerequisite, out _))
                                         .Select(r => $"{r.id}: '{r.guaranteed_supply_or_prerequisite}'").ToList();
            if (unmapped.Count > 0) throw new InvalidDataException("Unmapped supply strings:\n" + string.Join("\n", unmapped));

            int defsCreated = 0, defsUpdated = 0, defsUnchanged = 0, manifestsCreated = 0, manifestsKept = 0;
            if (!dryRun) { Directory.CreateDirectory(GeneratedFolder); Directory.CreateDirectory(ManifestFolder); }

            foreach (var r in catalog.levels)
            {
                string defPath = $"{GeneratedFolder}/{r.id}.asset";
                var def = AssetDatabase.LoadAssetAtPath<LevelDefinition>(defPath);
                bool isNew = def == null;
                if (isNew) def = ScriptableObject.CreateInstance<LevelDefinition>();
                bool changed = Fill(def, r, sha);
                if (isNew) { defsCreated++; if (!dryRun) AssetDatabase.CreateAsset(def, defPath); }
                else if (changed) { defsUpdated++; if (!dryRun) EditorUtility.SetDirty(def); }
                else defsUnchanged++;

                string manPath = $"{ManifestFolder}/{r.id}_Manifest.asset";
                if (AssetDatabase.LoadAssetAtPath<LevelManifest>(manPath) != null) { manifestsKept++; continue; }
                manifestsCreated++;
                if (dryRun) continue;
                var man = ScriptableObject.CreateInstance<LevelManifest>();
                SeedManifest(man, r, isNew ? def : AssetDatabase.LoadAssetAtPath<LevelDefinition>(defPath));
                AssetDatabase.CreateAsset(man, manPath);
            }
            if (!dryRun) AssetDatabase.SaveAssets();

            return $"[WS-IMPORT] {(dryRun ? "DRY RUN " : "")}levels.json sha256={sha} rows={catalog.levels.Length} importerVersion={ImporterVersion}\n" +
                   $"  definitions: created={defsCreated} updated={defsUpdated} unchanged={defsUnchanged}\n" +
                   $"  manifests: created={manifestsCreated} kept(existing, not overwritten)={manifestsKept}";
        }

        private static bool Fill(LevelDefinition d, Row r, string sha)
        {
            string before = JsonUtility.ToJson(d);
            d.id = r.id; d.number = r.number; d.region = r.region; d.levelName = r.name; d.start = r.start; d.finish = r.finish;
            d.objective = r.objective; d.hazard = r.hazard; d.supplyOrPrerequisite = r.guaranteed_supply_or_prerequisite;
            d.optionalDiscovery = r.optional_discovery; d.predecessor = r.predecessor ?? string.Empty; d.successor = r.successor ?? string.Empty;
            d.checkpointIds = r.checkpoint_ids ?? new string[0];
            d.targetMinutesMin = r.target_minutes != null && r.target_minutes.Length > 0 ? r.target_minutes[0] : 5;
            d.targetMinutesMax = r.target_minutes != null && r.target_minutes.Length > 1 ? r.target_minutes[1] : 8;
            d.importerVersion = ImporterVersion; d.sourceSha256 = sha;
            d.name = r.id;
            return before != JsonUtility.ToJson(d);
        }

        private static void SeedManifest(LevelManifest m, Row r, LevelDefinition def)
        {
            m.levelId = r.id;
            m.definition = def;
            m.sceneName = CatalogMapping.SceneName(r.number, r.name);
            m.checkpointIds = new List<string>(r.checkpoint_ids ?? new[] { "CP0", "CP1", "CP2" });
            m.targetMinutesMin = def.targetMinutesMin; m.targetMinutesMax = def.targetMinutesMax;
            m.optionalTokenId = Ids.OptionalToken(r.id);
            m.safeLevel = r.number == 1; // "Safe low ledge, no damage"
            CatalogMapping.TryGet(r.guaranteed_supply_or_prerequisite, out var map);
            foreach (var (item, count) in map.Pickups) m.guaranteedPickups.Add(new ItemGrant { itemId = item, count = count });
            var rule = WildSummit.Progression.QuestMatrix.ForLevel(r.number);
            if (rule != null)
            {
                m.requiredFlags.AddRange(rule.Requires);
                m.setsFlags.AddRange(rule.Sets);
                if (rule.Consumes != null) m.consumesItems.Add(rule.Consumes);
            }
            m.objectiveSteps.Add(new ObjectiveStepDef
            {
                id = Ids.Objective(r.id, "main"), kind = ObjectiveKind.Reach, targetStableId = "exit", textKey = $"level.{r.id}.objective",
            });
            m.difficulty = Mathf.Clamp(1 + (r.number - 1) / 11, 1, 10);
            m.mappingNotes = $"Seeded by importer v{ImporterVersion}. Supply '{r.guaranteed_supply_or_prerequisite}': {map.Note}. " +
                             "Objective steps are a placeholder until the level phase authors its layout.";
            m.name = $"{r.id}_Manifest";
        }
    }
}

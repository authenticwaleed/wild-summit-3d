using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using WildSummit.Core;
using WildSummit.Core.Definitions;
using WildSummit.EditorTools.Data;
using WildSummit.Progression;

namespace WildSummit.EditorTools.Validation
{
    /// <summary>
    /// Content validator (master §22, Guide §7): catalog integrity, endpoint continuity, quest graph, manifests,
    /// item/flag IDs, designated relay levels, and scenes for levels at Greybox stage or later.
    /// Batch: -executeMethod WildSummit.EditorTools.Validation.ContentValidator.ValidateBatch (exit 1 on errors)
    /// </summary>
    public static class ContentValidator
    {
        private static readonly (string region, int count)[] Regions =
        {
            ("Beach Camp", 1), ("Lost Jungle", 17), ("Crystal Caves", 16), ("Frozen Heights", 16),
            ("Ancient Ruins", 16), ("Burning Mountain", 17), ("Sky Fortress", 17),
        };

        [MenuItem("Wild Summit/Data/Validate Content")]
        public static void ValidateMenu()
        {
            var errors = Validate();
            if (errors.Count == 0) Debug.Log("[WS-VALIDATE] PASS: 0 errors");
            else Debug.LogError("[WS-VALIDATE] FAIL: " + errors.Count + " error(s)\n" + string.Join("\n", errors));
        }

        public static void ValidateBatch() => BatchUtil.Run("ValidateContent", () =>
        {
            var errors = Validate();
            if (errors.Count > 0) throw new Exception($"{errors.Count} validation error(s):\n" + string.Join("\n", errors));
            Debug.Log("[WS-VALIDATE] PASS: 0 errors");
        });

        public static List<string> Validate()
        {
            var e = new List<string>();
            ValidateCatalog(e);
            e.AddRange(QuestMatrix.Validate().Select(x => "QuestMatrix: " + x));
            ValidateManifests(e);
            return e;
        }

        private static void ValidateCatalog(List<string> e)
        {
            var cat = LevelCatalogImporter.ReadCatalog(out _);
            var rows = cat.levels ?? new LevelCatalogImporter.Row[0];
            if (cat.level_count != Ids.LevelCount || rows.Length != Ids.LevelCount) e.Add($"Catalog: expected {Ids.LevelCount} rows, got {rows.Length} (level_count {cat.level_count})");
            if (rows.Select(r => r.name).Distinct().Count() != rows.Length) e.Add("Catalog: duplicate level names");

            var expectedRegions = Regions.SelectMany(r => Enumerable.Repeat(r.region, r.count)).ToList();
            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i]; int n = i + 1;
                if (r.id != Ids.Level(n) || r.number != n) e.Add($"Catalog row {n}: id/number mismatch ({r.id}/{r.number})");
                if (i < expectedRegions.Count && r.region != expectedRegions[i]) e.Add($"{r.id}: region '{r.region}' expected '{expectedRegions[i]}'");
                string pred = n > 1 ? Ids.Level(n - 1) : null, succ = n < Ids.LevelCount ? Ids.Level(n + 1) : null;
                if (Norm(r.predecessor) != Norm(pred)) e.Add($"{r.id}: predecessor '{r.predecessor}' expected '{pred}'");
                if (Norm(r.successor) != Norm(succ)) e.Add($"{r.id}: successor '{r.successor}' expected '{succ}'");
                if (i + 1 < rows.Length && !string.Equals(r.finish?.Trim(), rows[i + 1].start?.Trim(), StringComparison.OrdinalIgnoreCase))
                    e.Add($"{r.id}: finish '{r.finish}' does not match {rows[i + 1].id} start '{rows[i + 1].start}'");
                if (!CatalogMapping.TryGet(r.guaranteed_supply_or_prerequisite, out _)) e.Add($"{r.id}: unmapped supply '{r.guaranteed_supply_or_prerequisite}'");
                if (r.checkpoint_ids == null || !new[] { "CP0", "CP1", "CP2" }.All(c => r.checkpoint_ids.Contains(c))) e.Add($"{r.id}: missing CP0/CP1/CP2");
            }
        }

        private static void ValidateManifests(List<string> e)
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(ContentBootstrap.DatabasePath);
            if (db == null) { e.Add("GameDatabase missing (run Wild Summit/Data/Bootstrap Content Assets)"); return; }
            if (db.tuning == null) e.Add("GameDatabase: tuning not assigned");
            if (db.stringsEnglish == null) e.Add("GameDatabase: English strings not assigned");
            if (db.chapters.Count != 7) e.Add($"GameDatabase: expected 7 chapters (tutorial + 6), got {db.chapters.Count}");

            var knownFlags = new HashSet<string>(typeof(Ids.Flags).GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => (string)f.GetValue(null)));
            var buildScenes = new HashSet<string>(EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => Path.GetFileNameWithoutExtension(s.path)));
            var manifests = db.levels.Where(m => m != null).ToDictionary(m => m.levelId, m => m);

            for (int n = 1; n <= Ids.LevelCount; n++)
            {
                string id = Ids.Level(n);
                if (!manifests.TryGetValue(id, out var m)) { e.Add($"{id}: manifest missing from GameDatabase"); continue; }
                if (m.definition == null || m.definition.id != id) e.Add($"{id}: definition not linked");
                if (string.IsNullOrEmpty(m.sceneName) || !m.sceneName.StartsWith(id + "_")) e.Add($"{id}: scene name '{m.sceneName}' must start with '{id}_'");
                foreach (var cp in new[] { "CP0", "CP1", "CP2" }) if (!m.checkpointIds.Contains(cp)) e.Add($"{id}: checkpoint {cp} missing");
                if (m.objectiveSteps.Count == 0) e.Add($"{id}: no objective steps");
                foreach (var s in m.objectiveSteps)
                {
                    if (string.IsNullOrEmpty(s.id) || !s.id.StartsWith(id + ".OBJ.")) e.Add($"{id}: objective id '{s.id}' must start with '{id}.OBJ.'");
                    if (s.kind == ObjectiveKind.Collect && db.Item(s.itemId) == null) e.Add($"{id}: objective {s.id} collects unknown item '{s.itemId}'");
                }
                if (m.optionalTokenId != Ids.OptionalToken(id)) e.Add($"{id}: optional token must be '{Ids.OptionalToken(id)}'");
                foreach (var p in m.guaranteedPickups) if (db.Item(p.itemId) == null) e.Add($"{id}: pickup with unknown item '{p.itemId}'");
                foreach (var f in m.requiredFlags.Concat(m.setsFlags)) if (!knownFlags.Contains(f)) e.Add($"{id}: unknown flag '{f}'");

                // Relay/finale objectives only at their designated levels (master §7): manifest flags must match §21.
                var rule = QuestMatrix.ForLevel(n);
                var expectedSets = rule?.Sets ?? new string[0];
                if (!new HashSet<string>(m.setsFlags).SetEquals(expectedSets)) e.Add($"{id}: setsFlags [{string.Join(",", m.setsFlags)}] differ from §21 [{string.Join(",", expectedSets)}]");

                if (m.stage >= LevelStage.Greybox)
                {
                    string scenePath = $"Assets/WildSummit/Scenes/Levels/{m.sceneName}.unity";
                    if (!File.Exists(scenePath)) e.Add($"{id}: stage {m.stage} but scene missing at {scenePath}");
                    if (!buildScenes.Contains(m.sceneName)) e.Add($"{id}: scene {m.sceneName} not enabled in Build Settings");
                }
            }
        }

        private static string Norm(string s) => string.IsNullOrEmpty(s) ? null : s;
    }
}

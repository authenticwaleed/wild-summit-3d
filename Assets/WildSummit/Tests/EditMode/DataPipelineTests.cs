using System.Linq;
using NUnit.Framework;
using UnityEditor;
using WildSummit.Core;
using WildSummit.Core.Definitions;
using WildSummit.EditorTools.Data;
using WildSummit.EditorTools.Validation;
using WildSummit.Progression;

namespace WildSummit.Tests.EditMode
{
    /// <summary>M1-04…06: catalog import, mapping and validation against the real project data.</summary>
    public class DataPipelineTests
    {
        [Test]
        public void EverySupplyStringInLevelsJson_IsMapped()
        {
            var cat = LevelCatalogImporter.ReadCatalog(out _);
            var unmapped = cat.levels.Where(r => !CatalogMapping.TryGet(r.guaranteed_supply_or_prerequisite, out _))
                                     .Select(r => r.id + ": " + r.guaranteed_supply_or_prerequisite).ToList();
            CollectionAssert.IsEmpty(unmapped);
            Assert.AreEqual(20, cat.levels.Select(r => r.guaranteed_supply_or_prerequisite).Distinct().Count(), "20 distinct strings");
        }

        [Test]
        public void QuestMatrix_GraphIsValid()
        {
            CollectionAssert.IsEmpty(QuestMatrix.Validate());
        }

        [Test]
        public void ContentValidator_ReportsZeroErrors()
        {
            CollectionAssert.IsEmpty(ContentValidator.Validate());
        }

        [Test]
        public void Importer_DryRun_IsIdempotent_AndNeverOverwritesManifests()
        {
            string report = LevelCatalogImporter.Run(dryRun: true);
            StringAssert.Contains("created=0 updated=0 unchanged=100", report);
            StringAssert.Contains("manifests: created=0 kept(existing, not overwritten)=100", report);
        }

        [Test]
        public void SceneNames_FollowConvention()
        {
            Assert.AreEqual("WS001_WreckedShore", CatalogMapping.SceneName(1, "Wrecked Shore"));
            Assert.AreEqual("WS016_PowerTheSignal", CatalogMapping.SceneName(16, "Power the Signal"));
            Assert.AreEqual("WS100_RescueAtDawn", CatalogMapping.SceneName(100, "Rescue at Dawn"));
        }

        [Test]
        public void GreyboxLevels_AreBuiltAndPlayable_L1toL3()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(ContentBootstrap.DatabasePath);
            Assert.IsNotNull(db);
            for (int n = 1; n <= 3; n++)
            {
                var m = db.Level(Ids.Level(n));
                Assert.GreaterOrEqual(m.stage, LevelStage.Greybox, m.levelId);
                Assert.IsNotNull(m.layout, m.levelId + " layout linked");
                Assert.Greater(m.objectiveSteps.Count, 0, m.levelId + " has objectives");
                Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.enabled && s.path.EndsWith(m.sceneName + ".unity")), m.sceneName + " in build");
            }
            Assert.IsTrue(db.Level("WS001").safeLevel, "WS001 is the no-damage tutorial");
            Assert.IsFalse(db.EnergyEnabledFor(db.Level("WS001")), "energy off in tutorial");
            Assert.IsTrue(db.EnergyEnabledFor(db.Level("WS002")), "energy on from L2 (D-05)");
        }
    }
}

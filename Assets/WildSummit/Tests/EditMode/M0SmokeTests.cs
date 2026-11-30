using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace WildSummit.Tests.EditMode
{
    /// <summary>
    /// M0-13 test-pipeline smoke tests. They prove that the Test Framework runs in batch mode and that the
    /// canonical design data is reachable from the project. They are not gameplay tests.
    /// </summary>
    public class M0SmokeTests
    {
        private static string LevelsJsonPath =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "WildSummit", "levels.json"));

        [Serializable] private class LevelRow { public string id; public int number; public string region; public string name; }
        [Serializable] private class Catalog { public int schema_version; public int level_count; public LevelRow[] levels; }

        [Test]
        public void EditorRunsExpectedUnityVersion()
        {
            StringAssert.StartsWith("6000.3.29f1", Application.unityVersion);
        }

        [Test]
        public void CanonicalLevelCatalogIsReachableAndHas100SequentialLevels()
        {
            Assert.IsTrue(File.Exists(LevelsJsonPath), $"levels.json not found at {LevelsJsonPath}");
            var catalog = JsonUtility.FromJson<Catalog>(File.ReadAllText(LevelsJsonPath));
            Assert.AreEqual(2, catalog.schema_version);
            Assert.AreEqual(100, catalog.level_count);
            Assert.AreEqual(100, catalog.levels.Length);
            for (int i = 0; i < catalog.levels.Length; i++)
            {
                Assert.AreEqual(i + 1, catalog.levels[i].number);
                Assert.AreEqual($"WS{i + 1:000}", catalog.levels[i].id);
            }
            Assert.AreEqual("Beach Camp", catalog.levels[0].region);
            Assert.AreEqual("Rescue at Dawn", catalog.levels[99].name);
        }
    }
}

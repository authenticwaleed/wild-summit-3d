using NUnit.Framework;
using UnityEditor;
using WildSummit.Core.Definitions;
using WildSummit.EditorTools.Audio;
using WildSummit.EditorTools.Data;

namespace WildSummit.Tests.EditMode
{
    /// <summary>D-52: the synthesised audio set is complete, linked and imported with mobile settings.</summary>
    public class AudioTests
    {
        [Test]
        public void AudioSet_IsLinked_AndEveryClipPresent()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(ContentBootstrap.DatabasePath);
            var set = db.audio;
            Assert.IsNotNull(set, "GameDatabase.audio");
            Assert.IsNotNull(set.music); Assert.IsNotNull(set.ambientOcean); Assert.IsNotNull(set.ambientJungle);
            Assert.IsNotNull(set.jump); Assert.IsNotNull(set.land); Assert.IsNotNull(set.pickup); Assert.IsNotNull(set.checkpoint);
            Assert.IsNotNull(set.complete); Assert.IsNotNull(set.uiClick);
            Assert.AreEqual(3, set.grab.Length);
            // D-78: the owner's walking sound (12 steps cut from the Mixkit recording) on all normal ground; D-77 wood steps on bridges/planks
            Assert.AreEqual(12, set.stepSand.Length); Assert.AreEqual(set.stepSand, set.stepGrass); Assert.AreEqual(set.stepSand, set.stepRock);
            foreach (var c in set.stepSand) { Assert.IsNotNull(c); StringAssert.StartsWith("sfx_step_walk_", c.name); Assert.Less(c.length, 0.5f); }
            Assert.AreEqual(6, set.stepWood.Length);
            foreach (var c in set.stepWood) { Assert.IsNotNull(c); Assert.Less(c.length, 0.5f, "a step is a short sound"); }
            Assert.That(set.music.length, Is.InRange(40f, 44f), "music loop ≈ 16 bars at 92 bpm");
            Assert.Less(set.jump.length, 1f, "sfx are short");
        }

        /// <summary>D-77: the surface under the player comes from what the collider is (names from the level layouts).</summary>
        [Test]
        public void FootstepSurface_ComesFromWhatIsUnderfoot()
        {
            string S(string name, string parent = null)
            {
                var root = new UnityEngine.GameObject(parent ?? "__Generated");
                var go = new UnityEngine.GameObject(name); go.transform.SetParent(root.transform);
                var c = go.AddComponent<UnityEngine.BoxCollider>();
                string s = WildSummit.Game.AudioDirector.Classify(c);
                UnityEngine.Object.DestroyImmediate(root);
                return s;
            }
            Assert.AreEqual("wood", S("rotten_bridge")); Assert.AreEqual("wood", S("dock_plank_2")); Assert.AreEqual("wood", S("deck_cracked_3"));
            Assert.AreEqual("rock", S("ledge_1")); Assert.AreEqual("rock", S("cliff_west")); Assert.AreEqual("rock", S("stone_2"));
            Assert.AreEqual("sand", S("palm_beach_1")); Assert.AreEqual("grass", S("fern_maze_1"));
            Assert.IsNull(S("ground"), "plain ground uses the chapter default (sand on the beach, grass in the jungle)");
        }

        [Test]
        public void Music_IsStreamedVorbis_SfxDecompressOnLoad()
        {
            var music = (UnityEditor.AudioImporter)AssetImporter.GetAtPath(AudioSetup.Folder + "/music_island_theme.wav");
            Assert.AreEqual(UnityEngine.AudioClipLoadType.Streaming, music.defaultSampleSettings.loadType);
            Assert.AreEqual(UnityEngine.AudioCompressionFormat.Vorbis, music.defaultSampleSettings.compressionFormat);
            var jump = (UnityEditor.AudioImporter)AssetImporter.GetAtPath(AudioSetup.Folder + "/sfx_jump.wav");
            Assert.AreEqual(UnityEngine.AudioClipLoadType.DecompressOnLoad, jump.defaultSampleSettings.loadType);
        }
    }
}

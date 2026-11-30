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
            Assert.AreEqual(3, set.grab.Length); Assert.AreEqual(4, set.stepSand.Length); Assert.AreEqual(4, set.stepGrass.Length); Assert.AreEqual(4, set.stepRock.Length);
            Assert.That(set.music.length, Is.InRange(40f, 44f), "music loop ≈ 16 bars at 92 bpm");
            Assert.Less(set.jump.length, 1f, "sfx are short");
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

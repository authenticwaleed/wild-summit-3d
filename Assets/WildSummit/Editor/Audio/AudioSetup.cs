using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using WildSummit.Core.Definitions;
using WildSummit.EditorTools.Data;

namespace WildSummit.EditorTools.Audio
{
    /// <summary>
    /// Audio pass (D-52): applies mobile import settings to the synthesised clips (tools/audio/synth_audio.py), builds the
    /// AudioSet asset and links it into the GameDatabase. Idempotent.
    /// Menu: Wild Summit/Audio/Build Audio Set · Batch: -executeMethod WildSummit.EditorTools.Audio.AudioSetup.BuildBatch
    /// </summary>
    public static class AudioSetup
    {
        public const string Folder = "Assets/WildSummit/Audio/Generated";
        /// <summary>Owner-supplied recordings (D-78): walking steps cut from the owner's Mixkit footsteps file.</summary>
        public const string ImportedFolder = "Assets/WildSummit/Audio/Imported";
        public const string SetPath = "Assets/WildSummit/Data/AudioSet.asset";

        [MenuItem("Wild Summit/Audio/Build Audio Set")]
        public static void BuildMenu() => Debug.Log(Build());

        public static void BuildBatch() => BatchUtil.Run("BuildAudioSet", () => Debug.Log(Build()));

        public static string Build()
        {
            if (!Directory.Exists(Folder)) return "[WS-AUDIO] missing " + Folder + " (run tools/audio/synth_audio.py)";
            int configured = 0;
            var files = Directory.GetFiles(Folder, "*.wav").AsEnumerable();
            if (Directory.Exists(ImportedFolder)) files = files.Concat(Directory.GetFiles(ImportedFolder, "*.wav"));
            foreach (var path in files.Select(p => p.Replace('\\', '/')))
            {
                var ai = (AudioImporter)AssetImporter.GetAtPath(path);
                if (ai == null) continue;
                string name = Path.GetFileNameWithoutExtension(path);
                var s = ai.defaultSampleSettings;
                if (name.StartsWith("music_"))
                {
                    s.loadType = AudioClipLoadType.Streaming; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.55f; s.preloadAudioData = false;
                }
                else if (name.StartsWith("amb_"))
                {
                    s.loadType = AudioClipLoadType.CompressedInMemory; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.45f; s.preloadAudioData = true;
                }
                else
                {
                    s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.ADPCM; s.preloadAudioData = true;
                }
                ai.defaultSampleSettings = s;
                ai.forceToMono = true;
                ai.loadInBackground = name.StartsWith("music_") || name.StartsWith("amb_");
                ai.SaveAndReimport();
                configured++;
            }

            var set = AssetDatabase.LoadAssetAtPath<AudioSet>(SetPath);
            if (set == null) { set = ScriptableObject.CreateInstance<AudioSet>(); AssetDatabase.CreateAsset(set, SetPath); }
            AudioClip C(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Folder}/{n}.wav");
            AudioClip[] Many(string prefix) => Enumerable.Range(1, 8).Select(i => C(prefix + i)).Where(c => c != null).ToArray();
            AudioClip[] Imported(string prefix) => Enumerable.Range(1, 16).Select(i => AssetDatabase.LoadAssetAtPath<AudioClip>($"{ImportedFolder}/{prefix}{i}.wav")).Where(c => c != null).ToArray();
            set.music = C("music_island_theme"); set.ambientOcean = C("amb_ocean"); set.ambientJungle = C("amb_jungle");
            set.jump = C("sfx_jump"); set.land = C("sfx_land");
            set.grab = Many("sfx_grab_"); set.stepWood = Many("sfx_step_wood_");
            // owner's walking sound (D-78) on all normal ground; the synthesised surface sets stay as the fallback
            var walk = Imported("sfx_step_walk_");
            set.stepSand = walk.Length > 0 ? walk : Many("sfx_step_sand_");
            set.stepGrass = walk.Length > 0 ? walk : Many("sfx_step_grass_");
            set.stepRock = walk.Length > 0 ? walk : Many("sfx_step_rock_");
            set.pickup = C("sfx_pickup"); set.checkpoint = C("sfx_checkpoint"); set.complete = C("sfx_complete"); set.uiClick = C("sfx_ui_click");
            set.trapCreak = C("sfx_trap_creak"); set.trapRumble = C("sfx_trap_rumble"); set.trapRockfall = C("sfx_trap_rockfall");
            set.stars = new[] { C("sfx_star_1"), C("sfx_star_2"), C("sfx_star_3") };
            EditorUtility.SetDirty(set);

            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(ContentBootstrap.DatabasePath);
            if (db != null && db.audio != set) { db.audio = set; EditorUtility.SetDirty(db); }
            AssetDatabase.SaveAssets();
            return $"[WS-AUDIO] {configured} clips configured; set: music={(set.music ? "ok" : "MISSING")} grab={set.grab.Length} steps={set.stepSand.Length}/{set.stepGrass.Length}/{set.stepRock.Length}/{set.stepWood.Length}";
        }
    }
}

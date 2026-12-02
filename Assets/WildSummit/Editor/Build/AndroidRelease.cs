using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace WildSummit.EditorTools.Build
{
    /// <summary>
    /// Signed release .aab for Google Play (D-71). Owner secrets come only from the git-ignored <c>.env</c> at the project root:
    /// the upload keystore path, alias and passwords (and the AdMob IDs, applied by the ads build step). Nothing secret is written
    /// to ProjectSettings: Unity never serializes keystore passwords, and the keystore path is restored after the build.
    /// Menu: Wild Summit/Build/Android Release AAB (signed). Output: Builds/Android/WildSummit-{version}-{code}.aab (git-ignored).
    /// </summary>
    public static class AndroidRelease
    {
        public const string EnvFile = ".env";

        /// <summary>Hook for other build steps (e.g. AdMob IDs) that need the .env values before the player build.</summary>
        public static event Action<IReadOnlyDictionary<string, string>> BeforeReleaseBuild;
        public static event Action AfterReleaseBuild;

        [MenuItem("Wild Summit/Build/Android Release AAB (signed)")]
        public static void BuildMenu() => Build();

        public static void BuildBatch() => BatchUtil.Run("BuildReleaseAab", () => Build());

        /// <summary>Reads KEY=VALUE lines (comments and blank lines ignored; no quotes or expansion needed).</summary>
        public static Dictionary<string, string> LoadEnv(string path = EnvFile)
        {
            var d = new Dictionary<string, string>();
            if (!File.Exists(path)) return d;
            foreach (var raw in File.ReadAllLines(path))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                d[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim().Trim('"');
            }
            return d;
        }

        public static string Build() => Build(false);

        /// <summary>
        /// Signs with the keystore set in Unity's Publishing Settings (path, alias and passwords entered in the Editor) instead of
        /// the .env keystore. AdMob ids and the privacy URL still come from .env; the version is left exactly as set.
        /// </summary>
        [MenuItem("Wild Summit/Build/Android Release AAB (Editor keystore)")]
        public static void BuildEditorKeystoreMenu() => Build(true);

        public static string Build(bool useEditorKeystore)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new InvalidOperationException("Active build target is not Android.");
            var env = LoadEnv();
            string Need(string k)
            {
                if (!env.TryGetValue(k, out var v) || string.IsNullOrEmpty(v)) throw new InvalidOperationException($"{EnvFile} is missing {k} (see .env.example)");
                return v;
            }
            string ks;
            if (useEditorKeystore)
            {
                ks = PlayerSettings.Android.keystoreName;
                if (!PlayerSettings.Android.useCustomKeystore || string.IsNullOrEmpty(ks) || !File.Exists(ks))
                    throw new FileNotFoundException("No custom keystore set in Publishing Settings (or the file is missing): " + ks);
                if (string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName) || string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
                    throw new InvalidOperationException("Enter the keystore alias and both passwords in Publishing Settings first.");
            }
            else
            {
                ks = Need("WS_KEYSTORE_PATH");
                if (!File.Exists(ks)) throw new FileNotFoundException("Upload keystore not found: " + ks);
            }

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) throw new InvalidOperationException("No enabled scenes in Build Settings.");
            string version = PlayerSettings.bundleVersion;
            int code = PlayerSettings.Android.bundleVersionCode;
            string output = Path.Combine(AndroidBuild.OutputDir, $"WildSummit-{version}-{code}.aab");
            Directory.CreateDirectory(AndroidBuild.OutputDir);

            // remember what we touch so the project files stay clean
            bool prevCustom = PlayerSettings.Android.useCustomKeystore;
            string prevKeystore = PlayerSettings.Android.keystoreName, prevAlias = PlayerSettings.Android.keyaliasName;
            bool prevBundle = EditorUserBuildSettings.buildAppBundle, prevDev = EditorUserBuildSettings.development;
            try
            {
                if (!useEditorKeystore)
                {
                    PlayerSettings.Android.useCustomKeystore = true;
                    PlayerSettings.Android.keystoreName = ks;
                    PlayerSettings.Android.keystorePass = Need("WS_KEYSTORE_PASS");
                    PlayerSettings.Android.keyaliasName = Need("WS_KEY_ALIAS");
                    PlayerSettings.Android.keyaliasPass = Need("WS_KEY_PASS");
                }
                EditorUserBuildSettings.buildAppBundle = true;
                EditorUserBuildSettings.development = false;
                BeforeReleaseBuild?.Invoke(env);

                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes, locationPathName = output, target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.StrictMode | BuildOptions.CleanBuildCache,   // never reuse stale processed scenes (D-75)
                });
                var s = report.summary;
                Debug.Log($"[WS-RELEASE] result={s.result} output={s.outputPath} version={version} code={code} " +
                          $"id={PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android)} target={PlayerSettings.Android.targetSdkVersion} " +
                          $"sizeBytes={s.totalSize} errors={s.totalErrors} warnings={s.totalWarnings}");
                if (s.result != BuildResult.Succeeded)
                {
                    foreach (var step in report.steps)
                    foreach (var m in step.messages.Where(m => m.type == LogType.Error || m.type == LogType.Exception))
                        Debug.LogError($"[WS-RELEASE] {step.name}: {m.content}");
                    throw new Exception($"Release build failed: {s.result} ({s.totalErrors} errors)");
                }
                return output;
            }
            finally
            {
                if (!useEditorKeystore)   // .env passwords never stay in memory; the owner's own Editor entries are left alone
                {
                    PlayerSettings.Android.keystorePass = string.Empty;
                    PlayerSettings.Android.keyaliasPass = string.Empty;
                }
                PlayerSettings.Android.useCustomKeystore = prevCustom;
                PlayerSettings.Android.keystoreName = prevKeystore;
                PlayerSettings.Android.keyaliasName = prevAlias;
                EditorUserBuildSettings.buildAppBundle = prevBundle;
                EditorUserBuildSettings.development = prevDev;
                AfterReleaseBuild?.Invoke();
                AssetDatabase.SaveAssets();
            }
        }
    }
}

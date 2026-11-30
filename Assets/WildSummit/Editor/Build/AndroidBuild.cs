using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace WildSummit.EditorTools.Build
{
    /// <summary>
    /// Repeatable Android build entry points with BuildReport failure handling (master §15, dev guide §18).
    /// Batch: -buildTarget Android -executeMethod WildSummit.EditorTools.Build.AndroidBuild.BuildDebugApk
    /// Output goes to Builds/Android/ (gitignored). Release AAB signing is added in M5 with owner keys only.
    /// </summary>
    public static class AndroidBuild
    {
        public const string OutputDir = "Builds/Android";
        public const string DebugApkName = "WildSummit-debug.apk";

        [MenuItem("Wild Summit/Build/Android Debug APK")]
        public static void BuildDebugApkMenu() => BuildDebug();

        public static void BuildDebugApk() => BatchUtil.Run("BuildDebugApk", BuildDebug);

        private static void BuildDebug()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new InvalidOperationException("Active build target is not Android. Run with -buildTarget Android.");

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) throw new InvalidOperationException("No enabled scenes in Build Settings.");

            Directory.CreateDirectory(OutputDir);
            EditorUserBuildSettings.buildAppBundle = false; // APK for local device testing
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(OutputDir, DebugApkName),
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.Development | BuildOptions.StrictMode,
            };

            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log($"[WS-BUILD] result={s.result} platform={s.platform} output={s.outputPath} " +
                      $"sizeBytes={s.totalSize} duration={s.totalTime} errors={s.totalErrors} warnings={s.totalWarnings} scenes=[{string.Join(", ", scenes)}]");
            if (s.result != BuildResult.Succeeded)
            {
                foreach (var step in report.steps)
                foreach (var m in step.messages.Where(m => m.type == LogType.Error || m.type == LogType.Exception))
                    Debug.LogError($"[WS-BUILD] {step.name}: {m.content}");
                throw new Exception($"Android debug build failed: {s.result} ({s.totalErrors} errors)");
            }
        }
    }
}

using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WildSummit.EditorTools.Setup
{
    /// <summary>
    /// M0-10 project baseline. Idempotent: safe to run any number of times.
    /// Batch: -executeMethod WildSummit.EditorTools.Setup.ProjectSetup.ApplyBaselineBatch
    /// Values are placeholders/defaults recorded in Docs/DECISIONS.md (D-04 app ID, D-22 version naming).
    /// </summary>
    public static class ProjectSetup
    {
        public const string CompanyName = "YourStudio";                 // placeholder until owner confirms (D-04)
        public const string ProductName = "Wild Summit 3D";             // working title, not trademark-cleared
        public const string ApplicationId = "com.yourstudio.wildsummit"; // placeholder (D-04)
        public const string VersionName = "0.1.0";                      // internal M1 line (D-22)
        public const int VersionCode = 1;
        public const string BootScenePath = "Assets/WildSummit/Scenes/Boot.unity";

        [MenuItem("Wild Summit/Setup/Apply Project Baseline")]
        public static void ApplyBaseline()
        {
            // Identity and versioning
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ApplicationId);
            PlayerSettings.bundleVersion = VersionName;
            PlayerSettings.Android.bundleVersionCode = VersionCode;

            // Landscape left + right only (master §2, §15)
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // Android: IL2CPP + ARM64, ASTC (master §15)
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            // D-49: predictive back (OnBackInvokedCallback) stops the Back key reaching scripts as Escape (verified on
            // an Android 15 emulator 2026-11-30), so the Back → Pause mapping failed. Classic back for now; implement a
            // proper predictive-back handler before release (KI-014; Android 16 opt-out is temporary).
            PlayerSettings.Android.predictiveBackSupport = false;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

            // Rendering
            PlayerSettings.colorSpace = ColorSpace.Linear;

            // Input System only (Guide §6, master §10)
            SetActiveInputHandler(1);

            // Offline / no data collection (master §11, Guide §11)
            UnityEditor.Analytics.AnalyticsSettings.enabled = false;
            UnityEditor.Analytics.PerformanceReportingSettings.enabled = false;
            UnityEditor.CrashReporting.CrashReportingSettings.enabled = false;

            // Version-control friendly serialization
            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";

            EnsureLayers();
            EnsureBootScene();
            AssetDatabase.SaveAssets();
            Debug.Log(BuildReport());
        }

        public static void ApplyBaselineBatch() => BatchUtil.Run("ApplyBaseline", ApplyBaseline);

        [MenuItem("Wild Summit/Setup/Log Project Settings Report")]
        public static void LogReport() => Debug.Log(BuildReport());

        public static void LogReportBatch() => BatchUtil.Run("LogReport", LogReport);

        /// <summary>User layers used by gameplay (Guide §6.2): 8 = Climbable, 9 = Player. Never moves existing layers.</summary>
        public static void EnsureLayers()
        {
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = so.FindProperty("layers");
            void Ensure(int index, string name)
            {
                for (int i = 0; i < layers.arraySize; i++) if (layers.GetArrayElementAtIndex(i).stringValue == name) return;
                var el = layers.GetArrayElementAtIndex(index);
                if (!string.IsNullOrEmpty(el.stringValue)) throw new IOException($"Layer {index} already used by '{el.stringValue}'");
                el.stringValue = name;
            }
            Ensure(8, "Climbable");
            Ensure(9, "Player");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>0 = Input Manager (old), 1 = Input System (new), 2 = both.</summary>
        private static void SetActiveInputHandler(int value)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) throw new IOException("ProjectSettings.asset not found");
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null) throw new IOException("activeInputHandler property not found");
            if (prop.intValue != value)
            {
                prop.intValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static int GetActiveInputHandler()
        {
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            return so.FindProperty("activeInputHandler")?.intValue ?? -1;
        }

        /// <summary>Creates an empty Boot scene (camera + light) if missing and makes it build index 0.</summary>
        private static void EnsureBootScene()
        {
            if (!File.Exists(BootScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(BootScenePath)!);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                if (!EditorSceneManager.SaveScene(scene, BootScenePath))
                    throw new IOException($"Could not save {BootScenePath}");
            }

            var others = EditorBuildSettings.scenes.Where(s => s.path != BootScenePath && s.path.StartsWith("Assets/WildSummit/"));
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BootScenePath, true) }.Concat(others).ToArray();
        }

        private static string BuildReport()
        {
            var sb = new StringBuilder("[WS-SETUP] Project settings report\n");
            sb.AppendLine($"  unityVersion={Application.unityVersion}");
            sb.AppendLine($"  activeBuildTarget={EditorUserBuildSettings.activeBuildTarget}");
            sb.AppendLine($"  company={PlayerSettings.companyName} product={PlayerSettings.productName}");
            sb.AppendLine($"  applicationId(Android)={PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)}");
            sb.AppendLine($"  versionName={PlayerSettings.bundleVersion} versionCode={PlayerSettings.Android.bundleVersionCode}");
            sb.AppendLine($"  orientation={PlayerSettings.defaultInterfaceOrientation} L={PlayerSettings.allowedAutorotateToLandscapeLeft} R={PlayerSettings.allowedAutorotateToLandscapeRight} P={PlayerSettings.allowedAutorotateToPortrait} PUD={PlayerSettings.allowedAutorotateToPortraitUpsideDown}");
            sb.AppendLine($"  scriptingBackend(Android)={PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android)} archs={PlayerSettings.Android.targetArchitectures}");
            sb.AppendLine($"  minSdk={PlayerSettings.Android.minSdkVersion} targetSdk={PlayerSettings.Android.targetSdkVersion} predictiveBack={PlayerSettings.Android.predictiveBackSupport}");
            sb.AppendLine($"  graphicsAPIs(Android) useDefault={PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android)} list={string.Join(",", PlayerSettings.GetGraphicsAPIs(BuildTarget.Android))}");
            sb.AppendLine($"  textureSubtarget={EditorUserBuildSettings.androidBuildSubtarget} colorSpace={PlayerSettings.colorSpace}");
            sb.AppendLine($"  activeInputHandler={GetActiveInputHandler()} (1 = Input System only)");
            sb.AppendLine($"  analytics={UnityEditor.Analytics.AnalyticsSettings.enabled} perfReporting={UnityEditor.Analytics.PerformanceReportingSettings.enabled} crashReporting={UnityEditor.CrashReporting.CrashReportingSettings.enabled}");
            sb.AppendLine($"  serialization={EditorSettings.serializationMode} vcs={VersionControlSettings.mode}");
            sb.AppendLine($"  buildScenes={string.Join(", ", EditorBuildSettings.scenes.Select(s => s.path + (s.enabled ? "" : "(disabled)")))}");
            sb.AppendLine($"  qualityLevels={string.Join(", ", QualitySettings.names)}");
            return sb.ToString();
        }
    }
}

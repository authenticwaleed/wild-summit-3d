using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WildSummit.EditorTools.Setup
{
    /// <summary>
    /// M0-11: Low / Medium / High quality levels, each with its own URP asset cloned from the template's
    /// Mobile_RPAsset (shared Mobile_Renderer). Android defaults to Medium; Editor/Standalone to High.
    /// All values are † starting defaults (not in the spec); M4 tunes them on real devices.
    /// Idempotent. Batch: -executeMethod WildSummit.EditorTools.Setup.QualitySetup.ApplyBatch
    /// </summary>
    public static class QualitySetup
    {
        private const string SourceAsset = "Assets/Settings/Mobile_RPAsset.asset";
        private const string Folder = "Assets/WildSummit/Settings/Quality";

        private readonly struct Tier
        {
            public readonly string Name; public readonly float RenderScale; public readonly float ShadowDistance;
            public readonly int Msaa; public readonly bool Hdr; public readonly int PixelLights;
            public Tier(string n, float rs, float sd, int msaa, bool hdr, int lights)
            { Name = n; RenderScale = rs; ShadowDistance = sd; Msaa = msaa; Hdr = hdr; PixelLights = lights; }
            public string AssetPath => $"{Folder}/WS_{Name}_RPAsset.asset";
        }

        private static readonly Tier[] Tiers =
        {
            new Tier("Low",    0.80f, 20f, 1, false, 1),
            new Tier("Medium", 0.90f, 35f, 1, false, 2),
            new Tier("High",   1.00f, 50f, 2, true,  4),
        };

        [MenuItem("Wild Summit/Setup/Apply Quality Tiers (Low/Medium/High)")]
        public static void Apply()
        {
            if (!File.Exists(SourceAsset)) throw new FileNotFoundException(SourceAsset);
            Directory.CreateDirectory(Folder);

            var assets = new UniversalRenderPipelineAsset[Tiers.Length];
            for (int i = 0; i < Tiers.Length; i++)
            {
                var t = Tiers[i];
                if (!File.Exists(t.AssetPath) && !AssetDatabase.CopyAsset(SourceAsset, t.AssetPath))
                    throw new IOException($"CopyAsset failed: {t.AssetPath}");
                var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(t.AssetPath)
                        ?? throw new IOException($"Not a URP asset: {t.AssetPath}");
                a.renderScale = t.RenderScale;
                a.shadowDistance = t.ShadowDistance;
                a.msaaSampleCount = t.Msaa;
                a.supportsHDR = t.Hdr;
                a.maxAdditionalLightsCount = t.PixelLights;
                EditorUtility.SetDirty(a);
                assets[i] = a;
            }
            AssetDatabase.SaveAssets();

            ConfigureQualityLevels(assets);
            AssetDatabase.SaveAssets();
            Debug.Log(Report());
        }

        public static void ApplyBatch() => BatchUtil.Run("QualitySetup", Apply);

        private static void ConfigureQualityLevels(UniversalRenderPipelineAsset[] assets)
        {
            var qs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0];
            var so = new SerializedObject(qs);
            var levels = so.FindProperty("m_QualitySettings") ?? throw new IOException("m_QualitySettings not found");
            if (levels.arraySize == 0) throw new IOException("No existing quality levels to base on");

            // Base every tier on the template's first (Mobile) level, then specialise.
            while (levels.arraySize < Tiers.Length) levels.InsertArrayElementAtIndex(0);
            while (levels.arraySize > Tiers.Length) levels.DeleteArrayElementAtIndex(levels.arraySize - 1);

            for (int i = 0; i < Tiers.Length; i++)
            {
                var lvl = levels.GetArrayElementAtIndex(i);
                lvl.FindPropertyRelative("name").stringValue = Tiers[i].Name;
                lvl.FindPropertyRelative("customRenderPipeline").objectReferenceValue = assets[i];
                lvl.FindPropertyRelative("pixelLightCount").intValue = Tiers[i].PixelLights;
                var excluded = lvl.FindPropertyRelative("excludedTargetPlatforms");
                if (excluded != null) excluded.ClearArray();
            }

            // Per-platform defaults: Android -> Medium (1); Standalone -> High (2).
            var defaults = so.FindProperty("m_PerPlatformDefaultQuality");
            if (defaults != null)
            {
                for (int i = 0; i < defaults.arraySize; i++)
                {
                    var pair = defaults.GetArrayElementAtIndex(i);
                    string platform = pair.FindPropertyRelative("first").stringValue;
                    pair.FindPropertyRelative("second").intValue = platform == "Android" ? 1 : 2;
                }
            }
            so.FindProperty("m_CurrentQuality").intValue = 2; // Editor works at High
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static string Report()
        {
            var sb = new StringBuilder("[WS-QUALITY] Quality tiers\n");
            var names = QualitySettings.names;
            for (int i = 0; i < names.Length; i++)
            {
                var rp = QualitySettings.GetRenderPipelineAssetAt(i) as UniversalRenderPipelineAsset;
                sb.AppendLine(rp == null
                    ? $"  [{i}] {names[i]} -> (no URP asset)"
                    : $"  [{i}] {names[i]} -> {AssetDatabase.GetAssetPath(rp)} renderScale={rp.renderScale} shadowDistance={rp.shadowDistance} msaa={rp.msaaSampleCount} hdr={rp.supportsHDR} addLights={rp.maxAdditionalLightsCount}");
            }
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var defaults = so.FindProperty("m_PerPlatformDefaultQuality");
            for (int i = 0; defaults != null && i < defaults.arraySize; i++)
            {
                var p = defaults.GetArrayElementAtIndex(i);
                string plat = p.FindPropertyRelative("first").stringValue;
                if (plat == "Android" || plat == "Standalone")
                    sb.AppendLine($"  default[{plat}]={p.FindPropertyRelative("second").intValue}");
            }
            sb.AppendLine($"  GraphicsSettings.defaultRenderPipeline={AssetDatabase.GetAssetPath(GraphicsSettings.defaultRenderPipeline)}");
            return sb.ToString();
        }
    }
}

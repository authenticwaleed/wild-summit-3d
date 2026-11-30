using System.IO;
using UnityEditor;
using UnityEngine;

namespace WildSummit.EditorTools.Setup
{
    /// <summary>
    /// Imports TextMeshPro Essential Resources (default LiberationSans SDF font, SIL OFL; TMP settings; shaders)
    /// non-interactively from the copy bundled in com.unity.ugui. Idempotent.
    /// </summary>
    public static class TmpSetup
    {
        private const string PackageRelative = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
        public const string SettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        public static bool IsImported => File.Exists(SettingsPath);

        [MenuItem("Wild Summit/Setup/Import TMP Essential Resources")]
        public static void Import()
        {
            if (IsImported) { Debug.Log("[WS-TMP] already imported"); return; }
            string full = Path.GetFullPath(PackageRelative);
            if (!File.Exists(full)) throw new FileNotFoundException("TMP Essential Resources package not found", full);
            AssetDatabase.ImportPackage(full, false);
            Debug.Log("[WS-TMP] import requested from " + full);
        }
    }
}

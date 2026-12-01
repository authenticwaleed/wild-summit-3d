using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace WildSummit.EditorTools.Build
{
    /// <summary>
    /// Children-only audience (D-74, Google Play Families policy): the app must not use the advertising ID. The ads SDK
    /// declares AD_ID and the Privacy Sandbox ad-services permissions in its own manifest; this removes them from the merged
    /// manifest with tools:node="remove" in the unityLibrary manifest (the "custom main manifest" level, which outranks
    /// the SDK libraries). Runs for every Android build; verify with `aapt dump permissions`.
    /// </summary>
    public sealed class AndroidManifestPatcher : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 10;

        public static readonly string[] RemovedPermissions =
        {
            "com.google.android.gms.permission.AD_ID",
            "android.permission.ACCESS_ADSERVICES_AD_ID",
            "android.permission.ACCESS_ADSERVICES_ATTRIBUTION",
            "android.permission.ACCESS_ADSERVICES_TOPICS",
        };

        const string AndroidNs = "http://schemas.android.com/apk/res/android";
        const string ToolsNs = "http://schemas.android.com/tools";

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string manifest = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifest)) { Debug.LogWarning("[WS-BUILD] manifest not found for patching: " + manifest); return; }
            var doc = new XmlDocument();
            doc.Load(manifest);
            var root = doc.DocumentElement;
            if (root.GetAttribute("xmlns:tools") != ToolsNs) root.SetAttribute("xmlns:tools", ToolsNs);
            foreach (var perm in RemovedPermissions)
            {
                bool exists = false;
                foreach (XmlNode n in root.SelectNodes("uses-permission"))
                    if (n is XmlElement e && e.GetAttribute("name", AndroidNs) == perm) { exists = true; e.SetAttribute("node", ToolsNs, "remove"); }
                if (exists) continue;
                var el = doc.CreateElement("uses-permission");
                el.SetAttribute("name", AndroidNs, perm);
                el.SetAttribute("node", ToolsNs, "remove");
                root.AppendChild(el);
            }
            doc.Save(manifest);
            Debug.Log("[WS-BUILD] manifest: advertising-ID permissions removed (children-only audience)");
        }
    }
}

using UnityEditor;
using UnityEngine;

namespace WildSummit.EditorTools.Setup
{
    /// <summary>
    /// M0-15: machine-local EditorPrefs for MCP for Unity (com.coplaydev.unity-mcp, pinned v10.3.0).
    /// - stdio transport: the MCP client spawns the pinned Python server; the Unity bridge auto-starts
    ///   only in the interactive Editor (it is disabled in batch mode by the package itself).
    /// - telemetry disabled (project policy: no data collection).
    /// - auto-register disabled: by default the package rewrites installed clients' MCP configs at every editor
    ///   start (Editor/Services/StartupConfigRewrite.cs), which would drop our UNITY_MCP_DISABLE_TELEMETRY env.
    ///   The MCP client entry "UnityMCP" is managed explicitly (see Docs/DECISIONS.md, D-01).
    /// Keys verified against MCPForUnity/Editor/Constants/EditorPrefKeys.cs at tag v10.3.0.
    /// Batch: -executeMethod WildSummit.EditorTools.Setup.UnityMcpPrefs.ApplyBatch
    /// </summary>
    public static class UnityMcpPrefs
    {
        private const string UseHttpTransport = "MCPForUnity.UseHttpTransport";
        private const string TelemetryDisabled = "MCPForUnity.TelemetryDisabled";
        private const string AutoRegisterEnabled = "MCPForUnity.AutoRegisterEnabled";

        [MenuItem("Wild Summit/Setup/Apply Unity MCP Preferences (stdio, no telemetry)")]
        public static void Apply()
        {
            EditorPrefs.SetBool(UseHttpTransport, false);
            EditorPrefs.SetBool(TelemetryDisabled, true);
            EditorPrefs.SetBool(AutoRegisterEnabled, false);
            Debug.Log($"[WS-MCP] {UseHttpTransport}={EditorPrefs.GetBool(UseHttpTransport, true)} " +
                      $"{TelemetryDisabled}={EditorPrefs.GetBool(TelemetryDisabled, false)} " +
                      $"{AutoRegisterEnabled}={EditorPrefs.GetBool(AutoRegisterEnabled, true)}");
        }

        public static void ApplyBatch() => BatchUtil.Run("UnityMcpPrefs", Apply);
    }
}

using System;
using UnityEditor;
using UnityEngine;

namespace WildSummit.EditorTools
{
    /// <summary>
    /// Wraps editor automation so batch-mode exit codes are meaningful (Guide §3):
    /// success => exit 0, any exception => logged + exit 1. In the interactive Editor it just runs.
    /// </summary>
    internal static class BatchUtil
    {
        public const string LogTag = "[WS-BATCH]";

        public static void Run(string label, Action action)
        {
            try
            {
                action();
                Debug.Log($"{LogTag} {label}: SUCCESS");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"{LogTag} {label}: FAILED\n{e}");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else throw;
            }
        }
    }
}

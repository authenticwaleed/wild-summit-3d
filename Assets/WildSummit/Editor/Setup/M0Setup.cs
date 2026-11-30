namespace WildSummit.EditorTools.Setup
{
    /// <summary>
    /// Runs every idempotent M0 setup step in one editor session (one batch invocation).
    /// Batch: -buildTarget Android -executeMethod WildSummit.EditorTools.Setup.M0Setup.RunAllBatch
    /// </summary>
    public static class M0Setup
    {
        public static void RunAllBatch() => BatchUtil.Run("M0Setup.RunAll", () =>
        {
            ProjectSetup.ApplyBaseline();
            QualitySetup.Apply();
            UnityMcpPrefs.Apply();
        });
    }
}

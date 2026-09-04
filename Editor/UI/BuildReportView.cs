namespace MultiPlatformBuilder
{

    /// <summary>
    /// Which breakdown of a built platform the report window is showing.
    /// </summary>
    public enum BuildReportView
    {
        ASSETS,
        FOLDERS,
        OUTPUT_FILES,
        BUILD_STEPS,
        MESSAGES // what the build logged, which for a failed build is the only place the reason is kept
    }
}

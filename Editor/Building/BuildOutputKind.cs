namespace MultiPlatformBuilder
{
    // Most platforms build to a single executable, WebGL builds to a folder that Unity
    // fills with its own layout, so the output path is resolved differently for each.
    public enum BuildOutputKind
    {
        EXECUTABLE_FILE, FOLDER
    }
}

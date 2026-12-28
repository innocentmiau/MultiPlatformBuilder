using UnityEngine;

namespace MultiPlatformBuilder
{
    /*
     * Not called BuildCompression because UnityEngine already has a struct with that name, for asset bundles.
     */
    /// <summary>
    /// How the player data of a build is compressed. WebGL ignores this, it has its own setting in Player Settings.
    /// </summary>
    public enum BuildCompressionMode
    {
        [InspectorName("None")] NONE, // whatever the platform does by itself, which is nothing at all on desktop
        [InspectorName("LZ4")] LZ4, // fast to build, for test builds
        [InspectorName("LZ4HC")] LZ4HC // smallest and slower to build, for releases
    }
}

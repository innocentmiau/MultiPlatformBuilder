using System.Collections.Generic;
using UnityEditor;

namespace MultiPlatformBuilder
{

    public static class BuildPlatformCatalog
    {

        // WebGL is flagged as needing a platform switch because its scripting symbols and
        // asset formats differ too much for a cross target build to produce a working player.
        public static readonly BuildPlatformDefinition[] PLATFORMS = new BuildPlatformDefinition[]
        {
            new BuildPlatformDefinition(BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone, "Windows", ".exe", BuildOutputKind.EXECUTABLE_FILE, false),
            new BuildPlatformDefinition(BuildTarget.StandaloneLinux64, BuildTargetGroup.Standalone, "Linux", ".x86_64", BuildOutputKind.EXECUTABLE_FILE, false),
            new BuildPlatformDefinition(BuildTarget.StandaloneOSX, BuildTargetGroup.Standalone, "macOS", ".app", BuildOutputKind.EXECUTABLE_FILE, false),
            new BuildPlatformDefinition(BuildTarget.WebGL, BuildTargetGroup.WebGL, "WebGL", string.Empty, BuildOutputKind.FOLDER, true),
            new BuildPlatformDefinition(BuildTarget.Android, BuildTargetGroup.Android, "Android", ".apk", BuildOutputKind.EXECUTABLE_FILE, true)
        };

        // Android writes an .aab instead of an .apk when App Bundle is on, and BuildPlayer
        // rejects an output path whose extension does not match what it is about to produce.
        public static string ResolveExtension(BuildPlatformDefinition platform) =>
            platform.Target == BuildTarget.Android && EditorUserBuildSettings.buildAppBundle ? ".aab" : platform.Extension;

        public static string SwitchOnlyPlatformNames()
        {
            List<string> names = new List<string>();

            foreach (BuildPlatformDefinition platform in PLATFORMS)
                if (platform.RequiresPlatformSwitch) names.Add(platform.FriendlyName);

            return string.Join(" and ", names);
        }

        public static BuildPlatformDefinition Find(BuildTarget target)
        {
            foreach (BuildPlatformDefinition platform in PLATFORMS)
                if (platform.Target == target) return platform;

            return null;
        }

        public static string FriendlyName(BuildTarget target) => Find(target)?.FriendlyName ?? target.ToString();
    }
}

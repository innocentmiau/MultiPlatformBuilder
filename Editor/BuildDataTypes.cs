using System.Collections.Generic;
using UnityEditor;

namespace MultiPlatformBuilder
{
    // Most platforms build to a single executable, WebGL builds to a folder that Unity
    // fills with its own layout, so the output path is resolved differently for each.
    public enum BuildOutputKind
    {
        EXECUTABLE_FILE, FOLDER
    }

    public class BuildPlatformDefinition
    {

        private readonly BuildTarget _target;
        private readonly BuildTargetGroup _group;
        private readonly string _friendlyName;
        private readonly string _extension;
        private readonly BuildOutputKind _outputKind;
        private readonly bool _requiresPlatformSwitch;

        public BuildTarget Target => _target;
        public BuildTargetGroup Group => _group;
        public string FriendlyName => _friendlyName;
        public string Extension => _extension;
        public BuildOutputKind OutputKind => _outputKind;
        public bool RequiresPlatformSwitch => _requiresPlatformSwitch;

        public BuildPlatformDefinition(BuildTarget target, BuildTargetGroup group, string friendlyName, string extension, BuildOutputKind outputKind, bool requiresPlatformSwitch)
        {
            _target = target;
            _group = group;
            _friendlyName = friendlyName;
            _extension = extension;
            _outputKind = outputKind;
            _requiresPlatformSwitch = requiresPlatformSwitch;
        }
    }

    public class BuildTemplateContext
    {

        private readonly string _version;
        private readonly string _product;
        private readonly string _platformToken;

        public string Version => _version;
        public string Product => _product;
        public string PlatformToken => _platformToken;

        public BuildTemplateContext(string version, string product, string platformToken)
        {
            _version = version;
            _product = product;
            _platformToken = platformToken;
        }

        public static BuildTemplateContext FromPlayerSettings(string platformToken) =>
            new BuildTemplateContext(PlayerSettings.bundleVersion.Replace('.', '_'), PlayerSettings.productName, platformToken);
    }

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

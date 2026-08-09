using System;
using System.IO;
using UnityEngine;

namespace MultiPlatformBuilder
{
    public static class BuildPathResolver
    {

        public const string VERSION_TOKEN = "%VERSION%";
        public const string PLATFORM_TOKEN = "%PLATFORM%";
        public const string PRODUCT_TOKEN = "%PRODUCT%";

        // Windows and macOS treat paths case insensitively, Linux does not. Comparing paths
        // exactly everywhere would decide that C:/Games/Builds and C:/games/builds are two
        // different folders on the one platform where they are the same one.
        private static readonly StringComparison PATH_COMPARISON =
            Application.platform == RuntimePlatform.WindowsEditor || Application.platform == RuntimePlatform.OSXEditor
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;

        // Fixed rather than Path.GetInvalidFileNameChars, which answers for the machine it is
        // running on: only "/" on Linux against a much longer list on Windows. Using the local
        // answer would give the same project different folder names on different machines, and
        // let a Linux build produce a name that cannot even be checked out on Windows.
        private static readonly char[] INVALID_SEGMENT_CHARS = { '<', '>', ':', '"', '/', '\\', '|', '?', '*' };

        public static string ProjectRoot => Path.GetDirectoryName(Application.dataPath).Replace('\\', '/');

        public static bool PathEquals(string left, string right) => string.Equals(left, right, PATH_COMPARISON);

        public static bool PathStartsWith(string path, string prefix) => path.StartsWith(prefix, PATH_COMPARISON);

        // Folder output targets build straight into the platform folder, Unity lays out its
        // own files inside it, so there is no executable name to append.
        public static string ResolveOutputPath(MultiPlatformBuilderSettings settings, BuildPlatformDefinition platform)
        {
            string platformFolderPath = ResolvePlatformFolderPath(settings, platform);
            if (platform.OutputKind == BuildOutputKind.FOLDER) return platformFolderPath;

            BuildTemplateContext context = BuildTemplateContext.FromPlayerSettings(platform.FriendlyName);
            string executableName = SanitizeSegment(ResolveTemplate(settings.ExecutableNameTemplate, context)) + BuildPlatformCatalog.ResolveExtension(platform);
            return Path.GetFullPath(Path.Combine(platformFolderPath, executableName)).Replace('\\', '/');
        }

        public static string ResolvePlatformFolderPath(MultiPlatformBuilderSettings settings, BuildPlatformDefinition platform)
        {
            BuildTemplateContext context = BuildTemplateContext.FromPlayerSettings(platform.FriendlyName);
            string platformFolder = SanitizeSegment(ResolveTemplate(settings.PlatformFolderTemplate, context));
            return Path.GetFullPath(Path.Combine(ResolveParentFolderPath(settings, context), platformFolder)).Replace('\\', '/');
        }

        public static string ResolveRootPath(MultiPlatformBuilderSettings settings)
        {
            string root = settings.RootIsRelative ? Path.Combine(ProjectRoot, settings.BuildsRoot) : settings.BuildsRoot;
            return Path.GetFullPath(root).Replace('\\', '/');
        }

        public static string ResolveParentFolderPath(MultiPlatformBuilderSettings settings, BuildTemplateContext context)
        {
            string parentFolder = SanitizeSegment(ResolveTemplate(settings.ParentFolderTemplate, context));
            return Path.GetFullPath(Path.Combine(ResolveRootPath(settings), parentFolder)).Replace('\\', '/');
        }

        public static string ResolveTemplate(string template, BuildTemplateContext context) =>
            (template ?? string.Empty)
                .Replace(VERSION_TOKEN, context.Version)
                .Replace(PLATFORM_TOKEN, context.PlatformToken)
                .Replace(PRODUCT_TOKEN, context.Product);

        public static string SanitizeSegment(string segment)
        {
            foreach (char invalid in INVALID_SEGMENT_CHARS)
                segment = segment.Replace(invalid, '_');

            return segment;
        }
    }
}

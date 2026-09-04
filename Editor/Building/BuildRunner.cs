using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace MultiPlatformBuilder
{
    public static class BuildRunner
    {

        // IsBuildTargetSupported is public API in Unity 6, so the reflection fallback is not needed.
        public static bool IsSupported(BuildPlatformDefinition platform) =>
            BuildPipeline.IsBuildTargetSupported(platform.Group, platform.Target);

        public static string[] EnabledScenePaths() =>
            EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();

        public static BuildReportPlatformEntry BuildPlatform(MultiPlatformBuilderSettings settings, BuildPlatformDefinition platform, string outputPath)
        {
            string platformFolder = BuildPathResolver.ResolvePlatformFolderPath(settings, platform);
            if (settings.CleanPlatformFolder) CleanPlatformFolder(settings, platform, platformFolder);

            Directory.CreateDirectory(platformFolder);

            BuildPlayerOptions playerOptions = new BuildPlayerOptions
            {
                scenes = EnabledScenePaths(),
                locationPathName = outputPath,
                target = platform.Target,
                targetGroup = platform.Group,
                options = settings.DevelopmentBuild ? BuildOptions.Development : BuildOptions.None
            };

            // When Switch Platform Per Build is off the active build target is left untouched
            // to avoid a domain reload between builds. Caveat: scripting defines are evaluated
            // for the ACTIVE target, so platform specific #if code may not match the target
            // actually being built here.
            try
            {
                BuildReport report = BuildPipeline.BuildPlayer(playerOptions);

                // The report is only valid right after BuildPlayer returns, the next build
                // replaces it, so the asset breakdown and everything the build logged are
                // extracted here and not later.
                return BuildReportCollector.Collect(report, platform, outputPath);
            }
            catch (Exception exception)
            {
                // The stack trace goes in as the detail rather than the summary. It is what
                // says where the failure came from, and the console it would otherwise be
                // read in does not survive the platform switch back.
                return BuildReportCollector.Failed(platform, outputPath, exception.Message, exception.ToString());
            }
        }

        // Deletes only this platform's own output folder so other platforms survive a partial rebuild.
        private static void CleanPlatformFolder(MultiPlatformBuilderSettings settings, BuildPlatformDefinition platform, string platformFolder)
        {
            if (string.IsNullOrEmpty(platformFolder) || !Directory.Exists(platformFolder)) return;

            BuildTemplateContext context = BuildTemplateContext.FromPlayerSettings(platform.FriendlyName);
            string rootPath = BuildPathResolver.ResolveRootPath(settings);
            string parentPath = BuildPathResolver.ResolveParentFolderPath(settings, context);

            // Never delete the builds root or the shared parent folder, e.g. when a template
            // resolves to empty. Compared the way the file system compares, or on Windows a
            // difference in casing alone would read as a different folder.
            bool sharedFolder = BuildPathResolver.PathEquals(platformFolder, rootPath)
                || BuildPathResolver.PathEquals(platformFolder, parentPath)
                || !BuildPathResolver.PathStartsWith(platformFolder, rootPath);
            if (sharedFolder) return;

            Directory.Delete(platformFolder, true);
        }
    }
}

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MultiPlatformBuilder
{
    public class MultiPlatformBuilderWindow : EditorWindow
    {

        private const float BROWSE_BUTTON_WIDTH = 70f;
        private const float INCREASE_BUTTON_WIDTH = 150f;
        private const float REVEAL_BUTTON_WIDTH = 60f;
        private const float BUILD_BUTTON_HEIGHT = 30f;
        private const float SWITCH_TOGGLE_WIDTH = 280f;
        private const float HELP_ICON_WIDTH = 16f;

        private const string SWITCH_EXPLANATION =
            "Unity only defines the scripting symbols of the platform the editor is currently set to, and building another platform does not change them.\n\n" +
            "That means a Windows build made while the editor is on Linux is compiled with UNITY_STANDALONE_LINUX defined and UNITY_STANDALONE_WIN missing, so any platform specific code takes the wrong branch.\n\n" +
            "With this on, the editor is switched to each platform before building it, so every build gets the code meant for it. The platform you are already on is built first, and switching only starts after that.\n\n" +
            "The cost is time. Every switch recompiles scripts and reimports assets for that platform, which can take several minutes the first time. Unity caches the imported assets per platform, so later builds are much faster.\n\n" +
            "WebGL only appears in the platform list when this is on, because a WebGL build made without switching is always broken.";

        private Vector2 _scrollPosition;

        [MenuItem("Tools/Build/Multi-Platform Builder")]
        private static void Open()
        {
            MultiPlatformBuilderWindow window = GetWindow<MultiPlatformBuilderWindow>("Multi-Platform Builder");
            window.minSize = new Vector2(440f, 480f);
        }

        private void OnEnable() => BuildSequenceRunner.Changed += Repaint;

        private void OnDisable() => BuildSequenceRunner.Changed -= Repaint;

        private void OnGUI()
        {
            MultiPlatformBuilderSettings settings = MultiPlatformBuilderSettings.instance;
            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            using (new EditorGUI.DisabledScope(BuildSequenceRunner.IsRunning))
            {
                EditorGUI.BeginChangeCheck();
                DrawPlatformSection(settings);
                EditorGUILayout.Space();
                DrawOutputSection(settings);
                EditorGUILayout.Space();
                DrawOptionsSection(settings);
                if (EditorGUI.EndChangeCheck()) settings.SaveSettings();

                EditorGUILayout.Space();
                DrawVersionSection();
                EditorGUILayout.Space();
                DrawPreviewSection(settings);
            }

            EditorGUILayout.Space();
            DrawBuildSection(settings);
            EditorGUILayout.Space();
            DrawResultsSection();

            EditorGUILayout.EndScrollView();
        }

        private static void DrawPlatformSection(MultiPlatformBuilderSettings settings)
        {
            EditorGUILayout.LabelField("Platforms", EditorStyles.boldLabel);

            foreach (BuildPlatformDefinition platform in BuildPlatformCatalog.PLATFORMS)
            {
                // Platforms that cannot survive a cross target build are hidden outright
                // rather than offered in a state that would produce a broken player.
                if (platform.RequiresPlatformSwitch && !settings.SwitchPlatformPerBuild) continue;

                bool supported = BuildRunner.IsSupported(platform);
                using (new EditorGUI.DisabledScope(!supported))
                {
                    string label = supported ? platform.FriendlyName : $"{platform.FriendlyName} (module not installed)";
                    bool selected = supported && settings.IsSelected(platform.Target);
                    bool toggled = EditorGUILayout.ToggleLeft(label, selected);
                    if (toggled != selected) settings.SetSelected(platform.Target, toggled);
                }
            }

            if (!settings.SwitchPlatformPerBuild)
                EditorGUILayout.LabelField($"Turn on Switch platform per build to also build {BuildPlatformCatalog.SwitchOnlyPlatformNames()}.", EditorStyles.miniLabel);
        }

        private static void DrawOutputSection(MultiPlatformBuilderSettings settings)
        {
            EditorGUILayout.LabelField("Output", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            settings.BuildsRoot = EditorGUILayout.TextField("Builds Root", settings.BuildsRoot);
            if (GUILayout.Button("Browse...", GUILayout.Width(BROWSE_BUTTON_WIDTH))) BrowseForRoot(settings);
            EditorGUILayout.EndHorizontal();

            settings.RootIsRelative = EditorGUILayout.Toggle("Relative To Project", settings.RootIsRelative);
            settings.ParentFolderTemplate = EditorGUILayout.TextField("Parent Folder", settings.ParentFolderTemplate);
            settings.PlatformFolderTemplate = EditorGUILayout.TextField("Platform Folder", settings.PlatformFolderTemplate);
            settings.ExecutableNameTemplate = EditorGUILayout.TextField("Executable Name", settings.ExecutableNameTemplate);
            EditorGUILayout.LabelField("Placeholders: %VERSION%, %PLATFORM%, %PRODUCT%", EditorStyles.miniLabel);
        }

        private static void DrawOptionsSection(MultiPlatformBuilderSettings settings)
        {
            EditorGUILayout.LabelField("Options", EditorStyles.boldLabel);
            settings.DevelopmentBuild = EditorGUILayout.Toggle("Development Build", settings.DevelopmentBuild);
            settings.CleanPlatformFolder = EditorGUILayout.Toggle(new GUIContent("Clean Before Build", "Deletes only this platform's output folder before building it, other platform folders are untouched."), settings.CleanPlatformFolder);
            settings.AbortOnFailure = EditorGUILayout.Toggle("Abort On Failure", settings.AbortOnFailure);
            settings.RevealWhenDone = EditorGUILayout.Toggle("Reveal When Done", settings.RevealWhenDone);
            settings.OpenReportWhenDone = EditorGUILayout.Toggle(new GUIContent("Open Report When Done", $"Opens the Build Report window after building. The report is saved after every build either way, the last {BuildReportStorage.MAX_STORED_BUILDS} are kept."), settings.OpenReportWhenDone);

            DrawSwitchPlatformOption(settings);
            DrawAndroidOptions(settings);
        }

        // buildAppBundle is Unity's own setting rather than one of ours, but it decides
        // whether the output is an .apk or an .aab, so the preview has to follow it.
        private static void DrawAndroidOptions(MultiPlatformBuilderSettings settings)
        {
            if (!settings.IsSelected(BuildTarget.Android) || !settings.SwitchPlatformPerBuild) return;

            EditorGUI.BeginChangeCheck();
            bool appBundle = EditorGUILayout.Toggle(new GUIContent("Android App Bundle (.aab)", "Builds an .aab for Google Play instead of an .apk. This is Unity's own Build Settings option, changing it here changes it there too."), EditorUserBuildSettings.buildAppBundle);
            if (EditorGUI.EndChangeCheck()) EditorUserBuildSettings.buildAppBundle = appBundle;
        }

        private static void DrawSwitchPlatformOption(MultiPlatformBuilderSettings settings)
        {
            EditorGUILayout.BeginHorizontal();
            settings.SwitchPlatformPerBuild = EditorGUILayout.ToggleLeft("Switch platform per build (slower, accurate)", settings.SwitchPlatformPerBuild, GUILayout.Width(SWITCH_TOGGLE_WIDTH));
            GUILayout.Label(new GUIContent("?", SWITCH_EXPLANATION), EditorStyles.miniButton, GUILayout.Width(HELP_ICON_WIDTH));
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();

            if (!settings.SwitchPlatformPerBuild) return;

            string activeName = BuildPlatformCatalog.FriendlyName(EditorUserBuildSettings.activeBuildTarget);
            EditorGUI.indentLevel++;
            settings.RestoreActiveTargetWhenDone = EditorGUILayout.ToggleLeft(new GUIContent($"Switch back to {activeName} when done", $"Puts the editor back on {activeName} after the last build, so you carry on where you left off. Costs one more switch and reimport."), settings.RestoreActiveTargetWhenDone);
            EditorGUI.indentLevel--;
        }

        private static void DrawVersionSection()
        {
            EditorGUILayout.LabelField("Version", EditorStyles.boldLabel);

            string currentVersion = PlayerSettings.bundleVersion;
            string bumpedVersion = BuildVersionUtility.BumpLastComponent(currentVersion);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"App Version: {currentVersion}");
            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(bumpedVersion)))
            {
                if (GUILayout.Button($"Increase to {bumpedVersion ?? "?"}", GUILayout.Width(INCREASE_BUTTON_WIDTH)))
                    ApplyBumpedVersion(bumpedVersion);
            }
            EditorGUILayout.EndHorizontal();

            if (string.IsNullOrEmpty(bumpedVersion))
                EditorGUILayout.HelpBox("The last version part is not a number, edit the version in Player Settings instead.", MessageType.Info);
        }

        private static void ApplyBumpedVersion(string newVersion)
        {
            PlayerSettings.bundleVersion = newVersion;

            // Flushes the dirty PlayerSettings to ProjectSettings.asset right away instead of
            // waiting for the next editor wide save.
            AssetDatabase.SaveAssets();
        }

        private static void DrawPreviewSection(MultiPlatformBuilderSettings settings)
        {
            List<BuildPlatformDefinition> selected = SelectedPlatforms(settings);
            if (selected.Count == 0) return;

            EditorGUILayout.LabelField("Preview", EditorStyles.boldLabel);

            foreach (BuildPlatformDefinition platform in selected)
                EditorGUILayout.LabelField(BuildPathResolver.ResolveOutputPath(settings, platform), EditorStyles.miniLabel);
        }

        private void DrawBuildSection(MultiPlatformBuilderSettings settings)
        {
            if (BuildSequenceRunner.IsRunning)
            {
                DrawRunningSection();
                return;
            }

            bool hasScenes = BuildRunner.EnabledScenePaths().Length > 0;
            if (!hasScenes) EditorGUILayout.HelpBox("No enabled scenes in Build Settings. Add scenes before building.", MessageType.Warning);

            List<BuildPlatformDefinition> selected = SelectedPlatforms(settings);
            if (settings.SwitchPlatformPerBuild && selected.Count > 0)
                EditorGUILayout.HelpBox("Each platform switch recompiles scripts and reimports assets, so this run can take a while. The editor stays open the whole time.", MessageType.Info);

            using (new EditorGUI.DisabledScope(!hasScenes || selected.Count == 0))
            {
                // Deferred so the sequence does not start inside the OnGUI callstack.
                if (GUILayout.Button("Build Selected", GUILayout.Height(BUILD_BUTTON_HEIGHT)))
                    EditorApplication.delayCall += () => BuildSequenceRunner.Start(SelectedPlatforms(MultiPlatformBuilderSettings.instance), MultiPlatformBuilderSettings.instance);
            }

            if (GUILayout.Button("Open Build Report")) BuildReportWindow.Open();
        }

        private static void DrawRunningSection()
        {
            EditorGUILayout.HelpBox($"Build in progress: {BuildSequenceRunner.CurrentStepLabel()}.\nThe editor may recompile and reload between platforms, that is expected.", MessageType.Info);

            if (GUILayout.Button("Cancel Remaining Builds", GUILayout.Height(BUILD_BUTTON_HEIGHT))) BuildSequenceRunner.Cancel();
        }

        private static void DrawResultsSection()
        {
            List<BuildResultSummary> results = BuildSequenceRunner.LastResults();
            if (results.Count == 0) return;

            EditorGUILayout.LabelField("Results", EditorStyles.boldLabel);

            foreach (BuildResultSummary entry in results)
            {
                EditorGUILayout.BeginHorizontal();
                string status = entry.Succeeded ? "Success" : $"Failed ({entry.Message})";
                EditorGUILayout.LabelField($"{entry.PlatformName}: {status} | {BuildSizeUtility.FormatSize(entry.TotalSizeBytes)} | {entry.BuildSeconds:F1}s");
                if (GUILayout.Button("Reveal", GUILayout.Width(REVEAL_BUTTON_WIDTH))) EditorUtility.RevealInFinder(entry.OutputPath);
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.LabelField(entry.OutputPath, EditorStyles.miniLabel);
            }
        }

        private static void BrowseForRoot(MultiPlatformBuilderSettings settings)
        {
            string picked = EditorUtility.OpenFolderPanel("Select Builds Root", BuildPathResolver.ProjectRoot, string.Empty);
            if (string.IsNullOrEmpty(picked)) return;

            picked = picked.Replace('\\', '/');
            string projectRoot = BuildPathResolver.ProjectRoot;
            bool underProject = picked.StartsWith(projectRoot);

            // Keep the stored path relative only when it actually lives under the project.
            settings.RootIsRelative = settings.RootIsRelative && underProject;
            settings.BuildsRoot = settings.RootIsRelative ? RelativeToProject(picked, projectRoot) : picked;
            settings.SaveSettings();
        }

        private static string RelativeToProject(string absolutePath, string projectRoot)
        {
            string relative = absolutePath.Substring(projectRoot.Length).TrimStart('/');
            return string.IsNullOrEmpty(relative) ? "." : relative;
        }

        private static List<BuildPlatformDefinition> SelectedPlatforms(MultiPlatformBuilderSettings settings)
        {
            List<BuildPlatformDefinition> selected = new List<BuildPlatformDefinition>();

            foreach (BuildPlatformDefinition platform in BuildPlatformCatalog.PLATFORMS)
            {
                if (platform.RequiresPlatformSwitch && !settings.SwitchPlatformPerBuild) continue;

                if (settings.IsSelected(platform.Target) && BuildRunner.IsSupported(platform)) selected.Add(platform);
            }

            return selected;
        }
    }
}

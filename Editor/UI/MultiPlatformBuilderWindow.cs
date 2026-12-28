using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MultiPlatformBuilder
{
    public class MultiPlatformBuilderWindow : EditorWindow
    {

        private const float PRIMARY_BUTTON_EXTRA = 8f;
        private const float SWITCH_TOGGLE_WIDTH = 280f;
        private const float HELP_ICON_WIDTH = 16f;
        private const float APPEARANCE_TOGGLE_WIDTH = 120f;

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

        private void OnEnable()
        {
            BuildSequenceRunner.Changed += Repaint;
            Undo.undoRedoPerformed += OnUndoRedo;
        }

        private void OnDisable()
        {
            BuildSequenceRunner.Changed -= Repaint;
            Undo.undoRedoPerformed -= OnUndoRedo;
        }

        // An undo restores the settings object in memory but nothing writes it back out, so
        // without this the ProjectSettings file would keep the value that was just undone.
        private void OnUndoRedo()
        {
            MultiPlatformBuilderSettings.instance.SaveSettings();
            Repaint();
        }

        private void OnGUI()
        {
            using (new BuildUi.IconScope(BuildUiSettings.IconSize))
            {
                DrawWindow();
            }
        }

        private void DrawWindow()
        {
            MultiPlatformBuilderSettings settings = MultiPlatformBuilderSettings.instance;
            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            // Holds every control off the window border, including the full width buttons at
            // the bottom which would otherwise run into both sides.
            EditorGUILayout.BeginHorizontal();
            BuildUi.Edge();
            EditorGUILayout.BeginVertical();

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

            EditorGUILayout.EndVertical();
            BuildUi.Edge();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndScrollView();
        }

        private static void DrawPlatformSection(MultiPlatformBuilderSettings settings)
        {
            BuildUi.Header("Platforms", BuildIcons.First("BuildSettings.Standalone.Small", "BuildSettings.Standalone"));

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
                    bool toggled = EditorGUILayout.ToggleLeft(BuildUi.Content(label, BuildIcons.Platform(platform.Target)), selected);
                    if (toggled != selected)
                    {
                        Undo.RecordObject(settings, $"{(toggled ? "Select" : "Deselect")} {platform.FriendlyName}");
                        settings.SetSelected(platform.Target, toggled);
                    }
                }
            }

            if (!settings.SwitchPlatformPerBuild)
                EditorGUILayout.LabelField($"Turn on Switch platform per build to also build {BuildPlatformCatalog.SwitchOnlyPlatformNames()}.", EditorStyles.miniLabel);
        }

        // Every control below goes through these three. The window assigns its settings on
        // every repaint, so recording an undo step unconditionally would push one per frame
        // and bury the rest of the editor's history. Recording only when the value actually
        // changed, and before the caller assigns it, is what makes one edit one Ctrl+Z.
        private static bool UndoableToggle(MultiPlatformBuilderSettings settings, GUIContent content, bool current, string change)
        {
            bool next = EditorGUILayout.Toggle(content, current);
            if (next != current) Undo.RecordObject(settings, change);

            return next;
        }

        private static string UndoableTextField(MultiPlatformBuilderSettings settings, string label, string current, string change)
        {
            string next = EditorGUILayout.TextField(label, current);
            if (next != current) Undo.RecordObject(settings, change);

            return next;
        }

        private static BuildCompressionMode UndoableCompressionPopup(MultiPlatformBuilderSettings settings, GUIContent content, BuildCompressionMode current, string change)
        {
            BuildCompressionMode next = (BuildCompressionMode)EditorGUILayout.EnumPopup(content, current);
            if (next != current) Undo.RecordObject(settings, change);

            return next;
        }

        private static void DrawOutputSection(MultiPlatformBuilderSettings settings)
        {
            BuildUi.Header("Output", BuildIcons.First("Folder Icon", "FolderOpened Icon"));

            EditorGUILayout.BeginHorizontal();
            settings.BuildsRoot = UndoableTextField(settings, "Builds Root", settings.BuildsRoot, "Change Builds Root");
            if (BuildUi.Button(BuildUi.Content("Browse...", BuildIcons.Named("FolderOpened Icon")), BuildUi.GENTLE)) BrowseForRoot(settings);
            EditorGUILayout.EndHorizontal();

            settings.RootIsRelative = UndoableToggle(settings, new GUIContent("Relative To Project"), settings.RootIsRelative, "Change Relative To Project");
            settings.ParentFolderTemplate = UndoableTextField(settings, "Parent Folder", settings.ParentFolderTemplate, "Change Parent Folder");
            settings.PlatformFolderTemplate = UndoableTextField(settings, "Platform Folder", settings.PlatformFolderTemplate, "Change Platform Folder");
            settings.ExecutableNameTemplate = UndoableTextField(settings, "Executable Name", settings.ExecutableNameTemplate, "Change Executable Name");
            EditorGUILayout.LabelField("Placeholders: %VERSION%, %PLATFORM%, %PRODUCT%", EditorStyles.miniLabel);
        }

        private static void DrawOptionsSection(MultiPlatformBuilderSettings settings)
        {
            BuildUi.Header("Options", BuildIcons.First("Settings", "_Popup"));
            settings.DevelopmentBuild = UndoableToggle(settings, new GUIContent("Development Build"), settings.DevelopmentBuild, "Change Development Build");
            settings.Compression = UndoableCompressionPopup(settings, new GUIContent("Compression", "None: no LZ4 compression, the largest desktop builds.\nLZ4: fast to build, for test builds.\nLZ4HC: smallest, slower to build, for releases.\n\nNot used for WebGL, which has its own Brotli or Gzip compression in Player Settings."), settings.Compression, "Change Compression");
            settings.CleanPlatformFolder = UndoableToggle(settings, new GUIContent("Clean Before Build", "Deletes only this platform's output folder before building it, other platform folders are untouched."), settings.CleanPlatformFolder, "Change Clean Before Build");
            settings.AbortOnFailure = UndoableToggle(settings, new GUIContent("Abort On Failure"), settings.AbortOnFailure, "Change Abort On Failure");
            settings.RevealWhenDone = UndoableToggle(settings, new GUIContent("Reveal When Done"), settings.RevealWhenDone, "Change Reveal When Done");
            settings.OpenReportWhenDone = UndoableToggle(settings, new GUIContent("Open Report When Done", $"Opens the Build Report window after building. The report is saved after every build either way, the last {BuildReportStorage.MAX_STORED_BUILDS} are kept."), settings.OpenReportWhenDone, "Change Open Report When Done");

            DrawSwitchPlatformOption(settings);
            DrawAndroidOptions(settings);
            DrawAppearanceOptions();
        }

        // Appearance itself lives in Preferences, this is only the way in. It changes
        // nothing about the build, so it does not belong among the build options.
        private static void DrawAppearanceOptions()
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (BuildUi.Button(BuildUi.Content("Appearance...", "Icons, colours and sizes for both windows.", BuildIcons.First("Settings", "_Popup")), BuildUi.GENTLE, EditorStyles.miniButton, GUILayout.Width(APPEARANCE_TOGGLE_WIDTH))) BuildUiSettingsProvider.Open();
            EditorGUILayout.EndHorizontal();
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
            bool nextSwitch = EditorGUILayout.ToggleLeft("Switch platform per build (slower, accurate)", settings.SwitchPlatformPerBuild, GUILayout.Width(SWITCH_TOGGLE_WIDTH));
            if (nextSwitch != settings.SwitchPlatformPerBuild) Undo.RecordObject(settings, "Change Switch Platform Per Build");
            settings.SwitchPlatformPerBuild = nextSwitch;
            GUILayout.Label(new GUIContent("?", SWITCH_EXPLANATION), EditorStyles.miniButton, GUILayout.Width(HELP_ICON_WIDTH));
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();

            if (!settings.SwitchPlatformPerBuild) return;

            string activeName = BuildPlatformCatalog.FriendlyName(EditorUserBuildSettings.activeBuildTarget);
            EditorGUI.indentLevel++;
            bool nextRestore = EditorGUILayout.ToggleLeft(new GUIContent($"Switch back to {activeName} when done", $"Puts the editor back on {activeName} after the last build, so you carry on where you left off. Costs one more switch and reimport."), settings.RestoreActiveTargetWhenDone);
            if (nextRestore != settings.RestoreActiveTargetWhenDone) Undo.RecordObject(settings, "Change Switch Back When Done");
            settings.RestoreActiveTargetWhenDone = nextRestore;
            EditorGUI.indentLevel--;
        }

        private static void DrawVersionSection()
        {
            BuildUi.Header("Version", BuildIcons.First("UnityEditor.VersionControl", "CustomTool"));

            string currentVersion = PlayerSettings.bundleVersion;
            string bumpedVersion = BuildVersionUtility.BumpLastComponent(currentVersion);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"App Version: {currentVersion}");
            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(bumpedVersion)))
            {
                // Caution rather than gentle: this writes to Player Settings, not just here.
                if (BuildUi.Button(BuildUi.Content($"Increase to {bumpedVersion ?? "?"}", "Writes the new version into Player Settings.", BuildIcons.Named("Toolbar Plus")), BuildUi.CAUTION))
                    ApplyBumpedVersion(bumpedVersion);
            }
            EditorGUILayout.EndHorizontal();

            if (string.IsNullOrEmpty(bumpedVersion))
                EditorGUILayout.HelpBox("The last version part is not a number, edit the version in Player Settings instead.", MessageType.Info);
        }

        private static void ApplyBumpedVersion(string newVersion)
        {
            // The version lives in Player Settings rather than in this package, so undoing
            // the bump means recording Unity's own object, not ours.
            PlayerSettings[] playerSettings = Resources.FindObjectsOfTypeAll<PlayerSettings>();
            if (playerSettings.Length > 0) Undo.RecordObject(playerSettings[0], "Increase App Version");

            PlayerSettings.bundleVersion = newVersion;

            // Flushes the dirty PlayerSettings to ProjectSettings.asset right away instead of
            // waiting for the next editor wide save.
            AssetDatabase.SaveAssets();
        }

        private static void DrawPreviewSection(MultiPlatformBuilderSettings settings)
        {
            List<BuildPlatformDefinition> selected = SelectedPlatforms(settings);
            if (selected.Count == 0) return;

            BuildUi.Header("Preview", BuildIcons.First("ViewToolOrbit", "Search Icon"));

            foreach (BuildPlatformDefinition platform in selected)
                EditorGUILayout.LabelField(BuildUi.Content(BuildPathResolver.ResolveOutputPath(settings, platform), BuildIcons.Platform(platform.Target)), EditorStyles.miniLabel);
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
                if (BuildUi.Button(BuildUi.Content("Build Selected", BuildIcons.First("PlayButton", "BuildSettings.Editor.Small")), BuildUi.PRIMARY, GUILayout.Height(BuildUiSettings.ButtonHeight + PRIMARY_BUTTON_EXTRA)))
                    EditorApplication.delayCall += () => BuildSequenceRunner.Start(SelectedPlatforms(MultiPlatformBuilderSettings.instance), MultiPlatformBuilderSettings.instance);
            }

            if (BuildUi.Button(BuildUi.Content("Open Build Report", BuildIcons.First("UnityEditor.ProfilerWindow", "UnityEditor.ConsoleWindow")), BuildUi.GENTLE)) BuildReportWindow.Open();
        }

        private static void DrawRunningSection()
        {
            EditorGUILayout.HelpBox($"Build in progress: {BuildSequenceRunner.CurrentStepLabel()}.\nThe editor may recompile and reload between platforms, that is expected.", MessageType.Info);

            if (BuildUi.Button(BuildUi.Content("Cancel Remaining Builds", BuildIcons.First("console.warnicon", "d_winbtn_win_close")), BuildUi.DESTRUCTIVE, GUILayout.Height(BuildUiSettings.ButtonHeight + PRIMARY_BUTTON_EXTRA))) BuildSequenceRunner.Cancel();
        }

        private static void DrawResultsSection()
        {
            List<BuildResultSummary> results = BuildSequenceRunner.LastResults();
            if (results.Count == 0) return;

            BuildUi.Header("Results", BuildIcons.First("UnityEditor.ConsoleWindow", "console.infoicon"));

            foreach (BuildResultSummary entry in results)
            {
                EditorGUILayout.BeginHorizontal();
                string status = entry.Succeeded ? "Success" : $"Failed ({entry.Message})";
                Texture statusIcon = entry.Succeeded ? BuildIcons.First("TestPassed", "console.infoicon") : BuildIcons.First("TestFailed", "console.erroricon");
                EditorGUILayout.LabelField(BuildUi.Content($"{entry.PlatformName}: {status} | {BuildSizeUtility.FormatSize(entry.TotalSizeBytes)} | {entry.BuildSeconds:F1}s", statusIcon));

                // A failed build has nothing to reveal, and what is wanted instead is the reason. The console is
                // cleared by the platform switching this window asks for, so the button goes to the stored log.
                if (entry.Succeeded)
                {
                    if (BuildUi.Button(BuildUi.Content("Reveal", BuildIcons.Named("FolderOpened Icon")), BuildUi.GENTLE)) EditorUtility.RevealInFinder(entry.OutputPath);
                }
                else if (BuildUi.Button(BuildUi.Content("Show Errors", "Open the build report on what this build logged.", BuildIcons.First("console.erroricon", "TestFailed")), BuildUi.CAUTION))
                {
                    BuildReportWindow.Open(BuildSequenceRunner.LastRecordId);
                }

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
            // The picker and Application.dataPath do not always agree on casing on Windows,
            // and an exact comparison would then store an absolute path for a folder that is
            // plainly inside the project.
            bool underProject = BuildPathResolver.PathStartsWith(picked, projectRoot);

            Undo.RecordObject(settings, "Change Builds Root");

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

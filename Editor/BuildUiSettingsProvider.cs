using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MultiPlatformBuilder
{
    // Appearance lives in Preferences rather than Project Settings because it is kept in
    // EditorPrefs: it belongs to the person, follows them between projects, and is not
    // something to commit alongside the build templates.
    public static class BuildUiSettingsProvider
    {

        public const string SETTINGS_PATH = "Preferences/Multi-Platform Builder";

        private const float LABEL_WIDTH = 190f;
        private const float PREVIEW_BUTTON_WIDTH = 150f;

        public static void Open() => SettingsService.OpenUserPreferences(SETTINGS_PATH);

        [SettingsProvider]
        public static SettingsProvider Create()
        {
            return new SettingsProvider(SETTINGS_PATH, SettingsScope.User)
            {
                label = "Multi-Platform Builder",
                guiHandler = Draw,
                keywords = new HashSet<string>(new[] { "build", "multi", "platform", "icons", "colours", "colors", "size", "appearance" })
            };
        }

        private static void Draw(string search)
        {
            using (new BuildUi.IconScope(BuildUiSettings.IconSize))
            {
                EditorGUIUtility.labelWidth = LABEL_WIDTH;
                EditorGUILayout.Space();

                DrawAppearance();
                EditorGUILayout.Space();
                DrawPreview();
                EditorGUILayout.Space();

                if (GUILayout.Button("Reset To Defaults", GUILayout.Width(PREVIEW_BUTTON_WIDTH))) BuildUiSettings.ResetToDefaults();
            }
        }

        private static void DrawAppearance()
        {
            EditorGUILayout.LabelField("Appearance", EditorStyles.boldLabel);

            BuildUiSettings.Icons = EditorGUILayout.Toggle(new GUIContent("Icons", "Show icons next to platforms, asset types and actions."), BuildUiSettings.Icons);

            using (new EditorGUI.DisabledScope(!BuildUiSettings.Icons))
            {
                BuildUiSettings.IconSize = EditorGUILayout.Slider(new GUIContent("Icon size", "How large icons are allowed to draw. Unity's own icons come in several native sizes, this caps them so they never stretch a button."), BuildUiSettings.IconSize, BuildUiSettings.SMALLEST_ICON_SIZE, BuildUiSettings.LARGEST_ICON_SIZE);
            }

            BuildUiSettings.Colours = EditorGUILayout.Toggle(new GUIContent("Button colours", "Tint buttons by what they do: blue acts, green looks, yellow changes something outside the window, red deletes."), BuildUiSettings.Colours);
            BuildUiSettings.ButtonHeight = EditorGUILayout.Slider(new GUIContent("Button height", "Height of the main action buttons, such as Build Selected."), BuildUiSettings.ButtonHeight, BuildUiSettings.SMALLEST_BUTTON_HEIGHT, BuildUiSettings.LARGEST_BUTTON_HEIGHT);

            EditorGUILayout.HelpBox("These are stored per user in EditorPrefs, so they follow you between projects and are never committed.", MessageType.None);
        }

        // Live samples of all four meanings, so the effect of every setting above is
        // visible without opening a build window to check.
        private static void DrawPreview()
        {
            EditorGUILayout.LabelField("Preview", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            BuildUi.Button(BuildUi.Content("Acts", BuildIcons.First("PlayButton", "BuildSettings.Editor.Small")), BuildUi.PRIMARY, GUILayout.Height(BuildUiSettings.ButtonHeight));
            BuildUi.Button(BuildUi.Content("Looks", BuildIcons.Named("FolderOpened Icon")), BuildUi.GENTLE, GUILayout.Height(BuildUiSettings.ButtonHeight));
            BuildUi.Button(BuildUi.Content("Changes", BuildIcons.Named("Toolbar Plus")), BuildUi.CAUTION, GUILayout.Height(BuildUiSettings.ButtonHeight));
            BuildUi.Button(BuildUi.Content("Deletes", BuildIcons.First("TreeEditor.Trash", "d_winbtn_win_close")), BuildUi.DESTRUCTIVE, GUILayout.Height(BuildUiSettings.ButtonHeight));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            foreach (BuildPlatformDefinition platform in BuildPlatformCatalog.PLATFORMS)
                EditorGUILayout.LabelField(BuildUi.Content(platform.FriendlyName, BuildIcons.Platform(platform.Target)), GUILayout.Width(PREVIEW_BUTTON_WIDTH * .6f));

            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }
    }
}

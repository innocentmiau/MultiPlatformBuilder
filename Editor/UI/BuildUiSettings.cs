using UnityEditor;
using UnityEngine;

namespace MultiPlatformBuilder
{
    // Whether the windows are drawn with their pictures and their colours. Kept in
    // EditorPrefs rather than in the project settings: these are how one person likes their
    // editor, so they belong to that person and follow them from project to project instead
    // of being committed alongside the build templates.
    public static class BuildUiSettings
    {

        private const string ICONS_KEY = "MultiPlatformBuilder.Icons";
        private const string COLOURS_KEY = "MultiPlatformBuilder.Colours";
        private const string ICON_SIZE_KEY = "MultiPlatformBuilder.IconSize";
        private const string BUTTON_HEIGHT_KEY = "MultiPlatformBuilder.ButtonHeight";

        public const float DEFAULT_ICON_SIZE = 16f;
        public const float SMALLEST_ICON_SIZE = 12f;
        public const float LARGEST_ICON_SIZE = 32f;

        public const float DEFAULT_BUTTON_HEIGHT = 22f;
        public const float SMALLEST_BUTTON_HEIGHT = 18f;
        public const float LARGEST_BUTTON_HEIGHT = 44f;

        private static bool _read;
        private static bool _icons = true;
        private static bool _colours = true;
        private static float _iconSize = DEFAULT_ICON_SIZE;
        private static float _buttonHeight = DEFAULT_BUTTON_HEIGHT;
        private static int _revision;

        // Bumped whenever anything here changes. Windows that cache built GUIContent compare
        // against it, since a cached label keeps whatever icon it was built with and would
        // otherwise survive turning icons off.
        public static int Revision
        {
            get
            {
                Read();

                return _revision;
            }
        }

        // On by default, both of them: someone who does not want them can say so once, and
        // someone who has never thought about it gets the version that is easier to read.
        public static bool Icons
        {
            get
            {
                Read();

                return _icons;
            }
            set
            {
                Read();
                if (_icons == value) return;

                _icons = value;
                _revision++;
                EditorPrefs.SetBool(ICONS_KEY, value);
            }
        }

        public static bool Colours
        {
            get
            {
                Read();

                return _colours;
            }
            set
            {
                Read();
                if (_colours == value) return;

                _colours = value;
                _revision++;
                EditorPrefs.SetBool(COLOURS_KEY, value);
            }
        }

        // Unity's editor icons come in several native sizes, and a 64 pixel one in a
        // GUIContent makes the button around it 64 pixels tall. Everything is drawn inside
        // a BuildUi.IconScope so the icon never decides how big a control is.
        public static float IconSize
        {
            get
            {
                Read();

                return _iconSize;
            }
            set
            {
                Read();

                float wanted = Mathf.Clamp(value, SMALLEST_ICON_SIZE, LARGEST_ICON_SIZE);
                if (Mathf.Approximately(_iconSize, wanted)) return;

                _iconSize = wanted;
                _revision++;
                EditorPrefs.SetFloat(ICON_SIZE_KEY, wanted);
            }
        }

        public static float ButtonHeight
        {
            get
            {
                Read();

                return _buttonHeight;
            }
            set
            {
                Read();

                float wanted = Mathf.Clamp(value, SMALLEST_BUTTON_HEIGHT, LARGEST_BUTTON_HEIGHT);
                if (Mathf.Approximately(_buttonHeight, wanted)) return;

                _buttonHeight = wanted;
                _revision++;
                EditorPrefs.SetFloat(BUTTON_HEIGHT_KEY, wanted);
            }
        }

        public static void ResetToDefaults()
        {
            Icons = true;
            Colours = true;
            IconSize = DEFAULT_ICON_SIZE;
            ButtonHeight = DEFAULT_BUTTON_HEIGHT;
        }

        private static void Read()
        {
            if (_read) return;

            _read = true;
            _icons = EditorPrefs.GetBool(ICONS_KEY, true);
            _colours = EditorPrefs.GetBool(COLOURS_KEY, true);
            _iconSize = Mathf.Clamp(EditorPrefs.GetFloat(ICON_SIZE_KEY, DEFAULT_ICON_SIZE), SMALLEST_ICON_SIZE, LARGEST_ICON_SIZE);
            _buttonHeight = Mathf.Clamp(EditorPrefs.GetFloat(BUTTON_HEIGHT_KEY, DEFAULT_BUTTON_HEIGHT), SMALLEST_BUTTON_HEIGHT, LARGEST_BUTTON_HEIGHT);
        }
    }
}

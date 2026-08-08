using System;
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

    // The pictures and the colours, in one place so every control answers to the same two
    // settings and nothing has to remember to ask.
    //
    // Colour goes on through GUI.backgroundColor, which multiplies the button's own
    // background rather than replacing it. Against the dark skin's grey that comes out as a
    // wash rather than a block, which is what is wanted: enough to say "this one deletes
    // something" while it still looks like every other button in the editor.
    public static class BuildUi
    {

        // Something that throws work or stored data away.
        public static readonly Color DESTRUCTIVE = new Color(1f, .5f, .45f);

        // The button the window exists for.
        public static readonly Color PRIMARY = new Color(.55f, .78f, 1f);

        // Something that only looks, opens or reveals.
        public static readonly Color GENTLE = new Color(.7f, .95f, .8f);

        // Changes something outside this window, so worth telling apart from the ones that
        // only look.
        public static readonly Color CAUTION = new Color(1f, .86f, .4f);

        public static GUIContent Content(string text, string tooltip, Texture icon) =>
            new GUIContent(text, BuildUiSettings.Icons ? icon : null, tooltip);

        public static GUIContent Content(string text, Texture icon) =>
            new GUIContent(text, BuildUiSettings.Icons ? icon : null);

        public static void Header(string text, Texture icon) =>
            EditorGUILayout.LabelField(Content(text, icon), EditorStyles.boldLabel);

        public static bool Button(GUIContent content, Color tint, params GUILayoutOption[] options)
        {
            using (new Tinted(tint))
            {
                return GUILayout.Button(content, options);
            }
        }

        public static bool Button(GUIContent content, Color tint, GUIStyle style, params GUILayoutOption[] options)
        {
            using (new Tinted(tint))
            {
                return GUILayout.Button(content, style, options);
            }
        }

        public static bool Button(Rect rect, GUIContent content, Color tint, GUIStyle style)
        {
            using (new Tinted(tint))
            {
                return GUI.Button(rect, content, style);
            }
        }

        // Caps how large an icon inside a GUIContent is allowed to draw. Without this a
        // control takes the icon's native size, and Unity's editor icons are commonly 64
        // pixels, which is what turns an ordinary button into a huge one. Wrap a whole
        // OnGUI in this rather than trying to pick only the small icon names, since which
        // names have a small variant is not something worth depending on.
        public readonly struct IconScope : IDisposable
        {

            private readonly Vector2 _was;

            public IconScope(float size)
            {
                _was = EditorGUIUtility.GetIconSize();
                EditorGUIUtility.SetIconSize(new Vector2(size, size));
            }

            public void Dispose() => EditorGUIUtility.SetIconSize(_was);
        }

        // Puts the colour back whatever happens in between, since GUI.backgroundColor is
        // global and one left set would tint the rest of the window.
        public readonly struct Tinted : IDisposable
        {

            private readonly Color _was;

            public Tinted(Color tint)
            {
                _was = GUI.backgroundColor;

                if (BuildUiSettings.Colours) GUI.backgroundColor = tint;
            }

            public void Dispose() => GUI.backgroundColor = _was;
        }
    }
}

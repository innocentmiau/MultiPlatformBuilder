using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MultiPlatformBuilder
{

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

        // Room to the left and right of a button's label, so the text is not touching the
        // edge it is drawn against.
        public const int TEXT_PADDING = 8;

        // Room between buttons sitting side by side, so a slip of the mouse lands on nothing
        // rather than on the button next door.
        public const int BUTTON_GAP = 3;

        // Room between the outermost control and the edge of the window.
        public const float EDGE_PADDING = 4f;

        private static readonly Dictionary<string, GUIStyle> PADDED = new Dictionary<string, GUIStyle>();

        // A copy of the given style with breathing room inside and a gap outside. Cached per
        // style and per skin, since a style belongs to the skin it came from and the built
        // in ones are replaced when the theme changes.
        public static GUIStyle Padded(GUIStyle basis)
        {
            string key = $"{basis.name}:{(EditorGUIUtility.isProSkin ? 'd' : 'l')}";
            if (PADDED.TryGetValue(key, out GUIStyle cached) && cached != null) return cached;

            GUIStyle padded = new GUIStyle(basis)
            {
                padding = new RectOffset(Mathf.Max(basis.padding.left, TEXT_PADDING), Mathf.Max(basis.padding.right, TEXT_PADDING), basis.padding.top, basis.padding.bottom),
                margin = new RectOffset(Mathf.Max(basis.margin.left, BUTTON_GAP), Mathf.Max(basis.margin.right, BUTTON_GAP), basis.margin.top, basis.margin.bottom)
            };

            PADDED[key] = padded;
            return padded;
        }

        public static void Gap() => GUILayout.Space(BUTTON_GAP);

        public static void Edge() => GUILayout.Space(EDGE_PADDING);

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
                return GUILayout.Button(content, Padded(GUI.skin.button), options);
            }
        }

        public static bool Button(GUIContent content, Color tint, GUIStyle style, params GUILayoutOption[] options)
        {
            using (new Tinted(tint))
            {
                return GUILayout.Button(content, Padded(style), options);
            }
        }

        public static bool Button(Rect rect, GUIContent content, Color tint, GUIStyle style)
        {
            using (new Tinted(tint))
            {
                return GUI.Button(rect, content, Padded(style));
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

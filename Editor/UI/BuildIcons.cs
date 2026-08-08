using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MultiPlatformBuilder
{
    // The little pictures on the buttons. All of them are Unity's own, so they match the
    // rest of the editor and there is nothing to ship alongside the package.
    //
    // Looked up through EditorGUIUtility.FindTexture rather than IconContent, which is the
    // obvious call and the wrong one: IconContent logs an error for a name it cannot find
    // instead of handing back null. Icon names are not API and do come and go between
    // versions, so one going missing has to be a button without a picture on it, not an
    // error on every repaint.
    //
    // The dark skin keeps its own copy of each icon under a "d_" name, which IconContent
    // would have handled and FindTexture does not, so that is done here.
    //
    // Everything is cached, including the failures. These are asked for on every repaint,
    // once per visible row in the asset table, so an uncached lookup is a native call and
    // a pile of garbage several thousand times a second.
    public static class BuildIcons
    {

        private static readonly Dictionary<string, Texture> BY_NAME = new Dictionary<string, Texture>();
        private static readonly Dictionary<BuildTarget, Texture> BY_PLATFORM = new Dictionary<BuildTarget, Texture>();
        private static readonly Dictionary<BuildAssetCategory, Texture> BY_CATEGORY = new Dictionary<BuildAssetCategory, Texture>();

        private static bool _wasProSkin = EditorGUIUtility.isProSkin;

        // Every cached icon is the wrong one after a theme change, and nothing else would
        // notice, so the cache watches for it itself. Because the whole cache is dropped
        // then, entries do not need to be keyed by skin, which keeps Named allocation free.
        [InitializeOnLoadMethod]
        private static void WatchSkin() => EditorApplication.update += ForgetOnSkinChange;

        private static void ForgetOnSkinChange()
        {
            if (_wasProSkin == EditorGUIUtility.isProSkin) return;

            _wasProSkin = EditorGUIUtility.isProSkin;
            Forget();
        }

        // Never throws and never logs. Null when there is no such icon, which everything
        // drawing one has to be ready for anyway.
        public static Texture Named(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;

            // TryGetValue rather than a truthiness test on the value: a name that does not
            // resolve caches as null and has to count as answered, or every repaint would
            // ask FindTexture about it again.
            if (BY_NAME.TryGetValue(name, out Texture cached)) return cached ? cached : null;

            Texture icon = EditorGUIUtility.isProSkin ? EditorGUIUtility.FindTexture($"d_{name}") : null;
            icon = icon ? icon : EditorGUIUtility.FindTexture(name);

            BY_NAME[name] = icon;
            return icon;
        }

        // The first of these that exists, so a name that has gone missing in some version of
        // Unity falls back to one that has not rather than to nothing.
        //
        // This allocates the params array on every call, so callers on a hot path should go
        // through Platform or Category, which resolve once and remember the answer.
        public static Texture First(params string[] names)
        {
            foreach (string name in names)
            {
                Texture icon = Named(name);
                if (icon) return icon;
            }

            return null;
        }

        public static void Forget()
        {
            BY_NAME.Clear();
            BY_PLATFORM.Clear();
            BY_CATEGORY.Clear();
        }

        public static Texture Platform(BuildTarget target)
        {
            if (BY_PLATFORM.TryGetValue(target, out Texture cached)) return cached ? cached : null;

            Texture icon = ResolvePlatform(target);
            BY_PLATFORM[target] = icon;
            return icon;
        }

        public static Texture Category(BuildAssetCategory category)
        {
            if (BY_CATEGORY.TryGetValue(category, out Texture cached)) return cached ? cached : null;

            Texture icon = ResolveCategory(category);
            BY_CATEGORY[category] = icon;
            return icon;
        }

        private static Texture ResolvePlatform(BuildTarget target)
        {
            switch (target)
            {
                case BuildTarget.StandaloneWindows64:
                    return First("BuildSettings.Metro.Small", "BuildSettings.Standalone.Small", "BuildSettings.Standalone");
                case BuildTarget.StandaloneLinux64:
                    return First("BuildSettings.EmbeddedLinux.Small", "BuildSettings.Standalone.Small", "BuildSettings.Standalone");
                case BuildTarget.StandaloneOSX:
                    return First("BuildSettings.OSX.Small", "BuildSettings.Standalone.Small", "BuildSettings.Standalone");
                case BuildTarget.WebGL:
                    return First("BuildSettings.WebGL.Small", "BuildSettings.WebGL");
                case BuildTarget.Android:
                    return First("BuildSettings.Android.Small", "BuildSettings.Android");
                default:
                    return First("BuildSettings.Standalone.Small", "BuildSettings.Standalone");
            }
        }

        private static Texture ResolveCategory(BuildAssetCategory category)
        {
            switch (category)
            {
                case BuildAssetCategory.TEXTURE: return First("Texture2D Icon", "RawImage Icon");
                case BuildAssetCategory.MESH: return First("Mesh Icon", "MeshFilter Icon");
                case BuildAssetCategory.MODEL: return First("PrefabModel Icon", "Mesh Icon");
                case BuildAssetCategory.MATERIAL: return First("Material Icon");
                case BuildAssetCategory.SHADER: return First("Shader Icon");
                case BuildAssetCategory.AUDIO: return First("AudioClip Icon", "AudioSource Icon");
                case BuildAssetCategory.ANIMATION: return First("AnimationClip Icon", "Animation Icon");
                case BuildAssetCategory.FONT: return First("Font Icon");
                case BuildAssetCategory.SCRIPT: return First("cs Script Icon", "TextAsset Icon");
                case BuildAssetCategory.PREFAB: return First("Prefab Icon", "GameObject Icon");
                case BuildAssetCategory.SCENE: return First("SceneAsset Icon", "UnityLogo");
                case BuildAssetCategory.VIDEO: return First("VideoClip Icon", "MovieTexture Icon");
                case BuildAssetCategory.SCRIPTABLE_OBJECT: return First("ScriptableObject Icon", "GameManager Icon");
                case BuildAssetCategory.TEXT: return First("TextAsset Icon");
                default: return First("DefaultAsset Icon");
            }
        }
    }
}

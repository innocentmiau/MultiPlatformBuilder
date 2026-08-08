using System;
using System.IO;
using UnityEngine;

namespace MultiPlatformBuilder
{
    // Which bucket an asset falls into for the report. Kept apart from the collector
    // because both the collector and the per asset accumulator need to ask.
    public static class BuildAssetCategorizer
    {

        private static readonly string[] MODEL_EXTENSIONS = new string[]
        {
            ".fbx", ".obj", ".blend", ".dae", ".3ds", ".max", ".ma", ".mb", ".c4d", ".gltf", ".glb"
        };

        // The main asset type describes the row better than whichever sub object happened
        // to be biggest, so it wins when the asset is still present in the project.
        public static BuildAssetCategory Categorize(Type mainType, Type dominantType, string assetPath)
        {
            Type type = mainType ?? dominantType;
            if (type == null) return BuildAssetCategory.OTHER;

            string typeName = type.Name;

            if (type == typeof(GameObject) && IsModelPath(assetPath)) return BuildAssetCategory.MODEL;
            if (typeof(Texture).IsAssignableFrom(type) || type == typeof(Sprite) || typeName == "SpriteAtlas") return BuildAssetCategory.TEXTURE;
            if (type == typeof(Mesh)) return BuildAssetCategory.MESH;
            if (typeof(Material).IsAssignableFrom(type) || typeName.Contains("PhysicMaterial") || typeName.Contains("PhysicsMaterial")) return BuildAssetCategory.MATERIAL;
            if (typeof(Shader).IsAssignableFrom(type) || typeName == "ComputeShader" || typeName == "ShaderVariantCollection") return BuildAssetCategory.SHADER;
            if (type == typeof(AudioClip) || typeName.StartsWith("AudioMixer")) return BuildAssetCategory.AUDIO;
            if (typeof(Motion).IsAssignableFrom(type) || typeName.Contains("AnimatorController") || typeName == "Avatar" || typeName == "AvatarMask") return BuildAssetCategory.ANIMATION;
            if (type == typeof(Font) || typeName.Contains("FontAsset")) return BuildAssetCategory.FONT;
            if (typeName == "MonoScript") return BuildAssetCategory.SCRIPT;
            if (typeName == "SceneAsset") return BuildAssetCategory.SCENE;
            if (typeName == "VideoClip") return BuildAssetCategory.VIDEO;
            if (type == typeof(TextAsset)) return BuildAssetCategory.TEXT;
            if (type == typeof(GameObject)) return BuildAssetCategory.PREFAB;
            if (typeof(ScriptableObject).IsAssignableFrom(type)) return BuildAssetCategory.SCRIPTABLE_OBJECT;

            return BuildAssetCategory.OTHER;
        }

        private static bool IsModelPath(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return false;

            string extension = Path.GetExtension(assetPath).ToLowerInvariant();
            return Array.IndexOf(MODEL_EXTENSIONS, extension) >= 0;
        }
    }
}

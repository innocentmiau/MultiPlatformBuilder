using UnityEngine;

namespace MultiPlatformBuilder
{

    public static class BuildSizeUtility
    {

        private const float BYTES_PER_KB = 1024f;
        private const float BYTES_PER_MB = 1048576f;
        private const float BYTES_PER_GB = 1073741824f;

        public static string FormatSize(long bytes)
        {
            if (bytes >= BYTES_PER_GB) return $"{bytes / BYTES_PER_GB:F2} GB";
            if (bytes >= BYTES_PER_MB) return $"{bytes / BYTES_PER_MB:F1} MB";
            if (bytes >= BYTES_PER_KB) return $"{bytes / BYTES_PER_KB:F1} KB";
            return $"{bytes} B";
        }

        public static string FriendlyName(BuildAssetCategory category)
        {
            switch (category)
            {
                case BuildAssetCategory.TEXTURE: return "Texture";
                case BuildAssetCategory.MESH: return "Mesh";
                case BuildAssetCategory.MODEL: return "Model";
                case BuildAssetCategory.MATERIAL: return "Material";
                case BuildAssetCategory.SHADER: return "Shader";
                case BuildAssetCategory.AUDIO: return "Audio";
                case BuildAssetCategory.ANIMATION: return "Animation";
                case BuildAssetCategory.FONT: return "Font";
                case BuildAssetCategory.SCRIPT: return "Script";
                case BuildAssetCategory.PREFAB: return "Prefab";
                case BuildAssetCategory.SCENE: return "Scene";
                case BuildAssetCategory.VIDEO: return "Video";
                case BuildAssetCategory.SCRIPTABLE_OBJECT: return "Asset";
                case BuildAssetCategory.TEXT: return "Text";
                default: return "Other";
            }
        }
    }
}

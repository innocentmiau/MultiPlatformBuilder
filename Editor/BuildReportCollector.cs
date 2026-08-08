using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MultiPlatformBuilder
{
    // Turns the BuildReport that BuildPipeline.BuildPlayer hands back into the
    // serializable per platform entry the report window reads later.
    public static class BuildReportCollector
    {

        private const string BUILT_IN_KEY_PREFIX = "__builtin__/";

        private static readonly string[] MODEL_EXTENSIONS = new string[]
        {
            ".fbx", ".obj", ".blend", ".dae", ".3ds", ".max", ".ma", ".mb", ".c4d", ".gltf", ".glb"
        };

        public static BuildReportPlatformEntry Collect(BuildReport report, BuildPlatformDefinition platform, string outputPath, bool succeeded, string message)
        {
            BuildSummary summary = report.summary;
            List<BuildReportAssetEntry> assets = CollectAssets(report, out long assetSizeBytes);

            return new BuildReportPlatformEntry(platform.FriendlyName, outputPath, succeeded, message, (long)summary.totalSize, assetSizeBytes, summary.totalTime.TotalSeconds, assets, CollectOutputFiles(report), CollectSteps(report));
        }

        public static BuildReportPlatformEntry Failed(BuildPlatformDefinition platform, string outputPath, string message) =>
            new BuildReportPlatformEntry(platform.FriendlyName, outputPath, false, message, 0L, 0L, 0d, new List<BuildReportAssetEntry>(), new List<BuildOutputFileEntry>(), new List<BuildStepEntry>());

        // The files Unity actually wrote, biggest first. Engine runtime and managed
        // assemblies live here, which is most of a desktop build.
        private static List<BuildOutputFileEntry> CollectOutputFiles(BuildReport report)
        {
            List<BuildOutputFileEntry> files = new List<BuildOutputFileEntry>();

            foreach (BuildFile file in report.GetFiles())
                files.Add(new BuildOutputFileEntry(file.path, file.role, (long)file.size));

            files.Sort((left, right) => right.SizeBytes.CompareTo(left.SizeBytes));
            return files;
        }

        // Steps stay in the order Unity ran them, the depth is what makes the nesting readable.
        private static List<BuildStepEntry> CollectSteps(BuildReport report)
        {
            List<BuildStepEntry> steps = new List<BuildStepEntry>();

            foreach (BuildStep step in report.steps)
            {
                int errorCount = 0;
                int warningCount = 0;

                foreach (BuildStepMessage message in step.messages)
                {
                    if (message.type == LogType.Error || message.type == LogType.Exception || message.type == LogType.Assert) errorCount++;
                    if (message.type == LogType.Warning) warningCount++;
                }

                steps.Add(new BuildStepEntry(step.name, step.depth, step.duration.TotalSeconds, errorCount, warningCount));
            }

            return steps;
        }

        // Every packed object is attributed back to the source asset it came from, so a
        // prefab reports as one row instead of one row per component it serialized.
        private static List<BuildReportAssetEntry> CollectAssets(BuildReport report, out long assetSizeBytes)
        {
            Dictionary<string, AssetAccumulator> accumulators = new Dictionary<string, AssetAccumulator>();
            assetSizeBytes = 0L;

            foreach (PackedAssets packedAssets in report.packedAssets)
            {
                foreach (PackedAssetInfo info in packedAssets.contents)
                {
                    bool isBuiltIn = string.IsNullOrEmpty(info.sourceAssetPath);
                    string typeName = info.type?.Name ?? "Unknown";
                    string key = isBuiltIn ? BUILT_IN_KEY_PREFIX + typeName : info.sourceAssetPath;

                    if (!accumulators.TryGetValue(key, out AssetAccumulator accumulator))
                    {
                        accumulator = new AssetAccumulator(isBuiltIn ? string.Empty : info.sourceAssetPath, info.sourceAssetGUID.ToString(), isBuiltIn);
                        accumulators.Add(key, accumulator);
                    }

                    accumulator.Add(info.type, typeName, (long)info.packedSize);
                    assetSizeBytes += (long)info.packedSize;
                }
            }

            List<BuildReportAssetEntry> assets = new List<BuildReportAssetEntry>(accumulators.Count);
            foreach (AssetAccumulator accumulator in accumulators.Values)
                assets.Add(accumulator.ToEntry());

            assets.Sort((left, right) => right.SizeBytes.CompareTo(left.SizeBytes));
            return assets;
        }

        // The main asset type describes the row better than whichever sub object happened
        // to be biggest, so it wins when the asset is still present in the project.
        private static BuildAssetCategory Categorize(Type mainType, Type dominantType, string assetPath)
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

        private class AssetAccumulator
        {

            private readonly string _assetPath;
            private readonly string _assetGuid;
            private readonly bool _isBuiltIn;

            private long _sizeBytes;
            private int _objectCount;
            private long _dominantSize;
            private Type _dominantType;
            private string _dominantTypeName = "Unknown";

            public AssetAccumulator(string assetPath, string assetGuid, bool isBuiltIn)
            {
                _assetPath = assetPath;
                _assetGuid = assetGuid;
                _isBuiltIn = isBuiltIn;
            }

            public void Add(Type type, string typeName, long sizeBytes)
            {
                _sizeBytes += sizeBytes;
                _objectCount++;

                if (sizeBytes < _dominantSize) return;

                _dominantSize = sizeBytes;
                _dominantType = type;
                _dominantTypeName = typeName;
            }

            public BuildReportAssetEntry ToEntry()
            {
                Type mainType = _isBuiltIn ? null : AssetDatabase.GetMainAssetTypeAtPath(_assetPath);
                string typeName = mainType?.Name ?? _dominantTypeName;
                BuildAssetCategory category = Categorize(mainType, _dominantType, _assetPath);

                return new BuildReportAssetEntry(_assetPath, _assetGuid, typeName, category, _sizeBytes, _objectCount, _isBuiltIn);
            }
        }
    }
}

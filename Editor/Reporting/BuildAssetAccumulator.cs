using System;
using UnityEditor;

namespace MultiPlatformBuilder
{
    // Sums every packed object that came from one source asset, so a prefab reports as a
    // single row rather than one row per component it serialized.
    internal class BuildAssetAccumulator
    {

        private readonly string _assetPath;
        private readonly string _assetGuid;
        private readonly bool _isBuiltIn;

        private long _sizeBytes;
        private int _objectCount;
        private long _dominantSize;
        private Type _dominantType;
        private string _dominantTypeName = "Unknown";

        public BuildAssetAccumulator(string assetPath, string assetGuid, bool isBuiltIn)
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
            BuildAssetCategory category = BuildAssetCategorizer.Categorize(mainType, _dominantType, _assetPath);

            return new BuildReportAssetEntry(_assetPath, _assetGuid, typeName, category, _sizeBytes, _objectCount, _isBuiltIn);
        }
    }
}

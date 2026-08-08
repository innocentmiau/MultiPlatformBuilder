using System;
using System.IO;
using UnityEngine;

namespace MultiPlatformBuilder
{

    // One row in the report, a single source asset with every packed object it
    // contributed to the build already summed into sizeBytes.
    [Serializable]
    public class BuildReportAssetEntry
    {

        [SerializeField] private string assetPath;
        [SerializeField] private string fileName;
        [SerializeField] private string assetGuid;
        [SerializeField] private string typeName;
        [SerializeField] private BuildAssetCategory category;
        [SerializeField] private long sizeBytes;
        [SerializeField] private int objectCount;
        [SerializeField] private bool isBuiltIn;

        public string AssetPath => assetPath;
        public string FileName => fileName;
        public string AssetGuid => assetGuid;
        public string TypeName => typeName;
        public BuildAssetCategory Category => category;
        public long SizeBytes => sizeBytes;
        public int ObjectCount => objectCount;
        public bool IsBuiltIn => isBuiltIn;

        public BuildReportAssetEntry() { }

        public BuildReportAssetEntry(string assetPath, string assetGuid, string typeName, BuildAssetCategory category, long sizeBytes, int objectCount, bool isBuiltIn)
        {
            this.assetPath = assetPath;
            this.assetGuid = assetGuid;
            this.typeName = typeName;
            this.category = category;
            this.sizeBytes = sizeBytes;
            this.objectCount = objectCount;
            this.isBuiltIn = isBuiltIn;
            fileName = isBuiltIn ? $"(built-in {typeName})" : Path.GetFileName(assetPath);
        }
    }
}

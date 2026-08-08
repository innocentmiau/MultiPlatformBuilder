using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MultiPlatformBuilder
{
    public enum BuildAssetCategory
    {
        TEXTURE, MESH, MODEL, MATERIAL, SHADER, AUDIO, ANIMATION, FONT, SCRIPT, PREFAB, SCENE, VIDEO, SCRIPTABLE_OBJECT, TEXT, OTHER
    }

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

    // A file Unity actually wrote to the output folder. This is where the engine runtime
    // and the compiled assemblies show up, which packed assets never account for.
    [Serializable]
    public class BuildOutputFileEntry
    {

        [SerializeField] private string path;
        [SerializeField] private string fileName;
        [SerializeField] private string role;
        [SerializeField] private long sizeBytes;

        public string Path => path;
        public string FileName => fileName;
        public string Role => role;
        public long SizeBytes => sizeBytes;

        public BuildOutputFileEntry() { }

        public BuildOutputFileEntry(string path, string role, long sizeBytes)
        {
            this.path = path;
            this.role = string.IsNullOrEmpty(role) ? "Other" : role;
            this.sizeBytes = sizeBytes;
            fileName = System.IO.Path.GetFileName(path);
        }
    }

    [Serializable]
    public class BuildStepEntry
    {

        [SerializeField] private string name;
        [SerializeField] private int depth;
        [SerializeField] private double seconds;
        [SerializeField] private int errorCount;
        [SerializeField] private int warningCount;

        public string Name => name;
        public int Depth => depth;
        public double Seconds => seconds;
        public int ErrorCount => errorCount;
        public int WarningCount => warningCount;

        public BuildStepEntry() { }

        public BuildStepEntry(string name, int depth, double seconds, int errorCount, int warningCount)
        {
            this.name = name;
            this.depth = depth;
            this.seconds = seconds;
            this.errorCount = errorCount;
            this.warningCount = warningCount;
        }
    }

    [Serializable]
    public class BuildReportPlatformEntry
    {

        [SerializeField] private string platformName;
        [SerializeField] private string outputPath;
        [SerializeField] private bool succeeded;
        [SerializeField] private string message;
        [SerializeField] private long totalSizeBytes;
        [SerializeField] private long assetSizeBytes;
        [SerializeField] private double buildSeconds;
        [SerializeField] private List<BuildReportAssetEntry> assets = new List<BuildReportAssetEntry>();
        [SerializeField] private List<BuildOutputFileEntry> outputFiles = new List<BuildOutputFileEntry>();
        [SerializeField] private List<BuildStepEntry> steps = new List<BuildStepEntry>();

        public string PlatformName => platformName;
        public string OutputPath => outputPath;
        public bool Succeeded => succeeded;
        public string Message => message;
        public long TotalSizeBytes => totalSizeBytes;
        public long AssetSizeBytes => assetSizeBytes;
        public double BuildSeconds => buildSeconds;
        public List<BuildReportAssetEntry> Assets => assets;
        public List<BuildOutputFileEntry> OutputFiles => outputFiles;
        public List<BuildStepEntry> Steps => steps;

        public BuildReportPlatformEntry() { }

        public BuildReportPlatformEntry(string platformName, string outputPath, bool succeeded, string message, long totalSizeBytes, long assetSizeBytes, double buildSeconds, List<BuildReportAssetEntry> assets, List<BuildOutputFileEntry> outputFiles, List<BuildStepEntry> steps)
        {
            this.platformName = platformName;
            this.outputPath = outputPath;
            this.succeeded = succeeded;
            this.message = message;
            this.totalSizeBytes = totalSizeBytes;
            this.assetSizeBytes = assetSizeBytes;
            this.buildSeconds = buildSeconds;
            this.assets = assets ?? new List<BuildReportAssetEntry>();
            this.outputFiles = outputFiles ?? new List<BuildOutputFileEntry>();
            this.steps = steps ?? new List<BuildStepEntry>();
        }
    }

    // A single press of Build Selected, holding one entry per platform that ran.
    [Serializable]
    public class BuildReportRecord
    {

        [SerializeField] private string id;
        [SerializeField] private long timestampUtcTicks;
        [SerializeField] private string productName;
        [SerializeField] private string productVersion;
        [SerializeField] private List<BuildReportPlatformEntry> platforms = new List<BuildReportPlatformEntry>();

        public string Id => id;
        public long TimestampUtcTicks => timestampUtcTicks;
        public string ProductName => productName;
        public string ProductVersion => productVersion;
        public List<BuildReportPlatformEntry> Platforms => platforms;

        public DateTime LocalTimestamp => new DateTime(timestampUtcTicks, DateTimeKind.Utc).ToLocalTime();

        public BuildReportRecord() { }

        public BuildReportRecord(string id, long timestampUtcTicks, string productName, string productVersion, List<BuildReportPlatformEntry> platforms)
        {
            this.id = id;
            this.timestampUtcTicks = timestampUtcTicks;
            this.productName = productName;
            this.productVersion = productVersion;
            this.platforms = platforms ?? new List<BuildReportPlatformEntry>();
        }
    }

    // Per platform totals kept in the index so the comparison list can size every
    // stored build without deserializing all of them.
    [Serializable]
    public class BuildReportPlatformSize
    {

        [SerializeField] private string platformName;
        [SerializeField] private long totalSizeBytes;
        [SerializeField] private long assetSizeBytes;

        public string PlatformName => platformName;
        public long TotalSizeBytes => totalSizeBytes;
        public long AssetSizeBytes => assetSizeBytes;

        public BuildReportPlatformSize() { }

        public BuildReportPlatformSize(string platformName, long totalSizeBytes, long assetSizeBytes)
        {
            this.platformName = platformName;
            this.totalSizeBytes = totalSizeBytes;
            this.assetSizeBytes = assetSizeBytes;
        }
    }

    // Lightweight header so the report window can populate its build dropdown
    // without deserializing every stored record.
    [Serializable]
    public class BuildReportIndexEntry
    {

        [SerializeField] private string id;
        [SerializeField] private long timestampUtcTicks;
        [SerializeField] private string productVersion;
        [SerializeField] private string platformSummary;
        [SerializeField] private long totalSizeBytes;
        [SerializeField] private List<BuildReportPlatformSize> platformSizes = new List<BuildReportPlatformSize>();

        public string Id => id;
        public long TimestampUtcTicks => timestampUtcTicks;
        public string ProductVersion => productVersion;
        public string PlatformSummary => platformSummary;
        public long TotalSizeBytes => totalSizeBytes;
        public List<BuildReportPlatformSize> PlatformSizes => platformSizes;

        public DateTime LocalTimestamp => new DateTime(timestampUtcTicks, DateTimeKind.Utc).ToLocalTime();

        public BuildReportIndexEntry() { }

        public BuildReportIndexEntry(string id, long timestampUtcTicks, string productVersion, string platformSummary, long totalSizeBytes, List<BuildReportPlatformSize> platformSizes)
        {
            this.id = id;
            this.timestampUtcTicks = timestampUtcTicks;
            this.productVersion = productVersion;
            this.platformSummary = platformSummary;
            this.totalSizeBytes = totalSizeBytes;
            this.platformSizes = platformSizes ?? new List<BuildReportPlatformSize>();
        }
    }

    // JsonUtility cannot serialize a bare list, so the index needs a wrapper object.
    [Serializable]
    public class BuildReportIndex
    {

        [SerializeField] private List<BuildReportIndexEntry> entries = new List<BuildReportIndexEntry>();

        public List<BuildReportIndexEntry> Entries => entries;
    }

    public class BuildCategoryTotal
    {

        private readonly BuildAssetCategory _category;
        private readonly long _sizeBytes;
        private readonly int _assetCount;

        public BuildAssetCategory Category => _category;
        public long SizeBytes => _sizeBytes;
        public int AssetCount => _assetCount;

        public BuildCategoryTotal(BuildAssetCategory category, long sizeBytes, int assetCount)
        {
            _category = category;
            _sizeBytes = sizeBytes;
            _assetCount = assetCount;
        }
    }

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

        public static string FormatSize(ulong bytes) => FormatSize((long)bytes);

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

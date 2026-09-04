using System;
using System.Collections.Generic;
using UnityEngine;

namespace MultiPlatformBuilder
{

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
        [SerializeField] private int errorCount;
        [SerializeField] private int warningCount;
        [SerializeField] private List<BuildReportAssetEntry> assets = new List<BuildReportAssetEntry>();
        [SerializeField] private List<BuildOutputFileEntry> outputFiles = new List<BuildOutputFileEntry>();
        [SerializeField] private List<BuildStepEntry> steps = new List<BuildStepEntry>();
        [SerializeField] private List<BuildMessageEntry> messages = new List<BuildMessageEntry>();

        public string PlatformName => platformName;
        public string OutputPath => outputPath;
        public bool Succeeded => succeeded;
        public string Message => message;
        public long TotalSizeBytes => totalSizeBytes;
        public long AssetSizeBytes => assetSizeBytes;
        public double BuildSeconds => buildSeconds;
        public int ErrorCount => errorCount;
        public int WarningCount => warningCount;
        public List<BuildReportAssetEntry> Assets => assets;
        public List<BuildOutputFileEntry> OutputFiles => outputFiles;
        public List<BuildStepEntry> Steps => steps;
        public List<BuildMessageEntry> Messages => messages;

        public BuildReportPlatformEntry() { }

        public BuildReportPlatformEntry(string platformName, string outputPath, bool succeeded, string message, long totalSizeBytes, long assetSizeBytes, double buildSeconds, int errorCount, int warningCount, List<BuildReportAssetEntry> assets, List<BuildOutputFileEntry> outputFiles, List<BuildStepEntry> steps, List<BuildMessageEntry> messages)
        {
            this.platformName = platformName;
            this.outputPath = outputPath;
            this.succeeded = succeeded;
            this.message = message;
            this.totalSizeBytes = totalSizeBytes;
            this.assetSizeBytes = assetSizeBytes;
            this.buildSeconds = buildSeconds;
            this.errorCount = errorCount;
            this.warningCount = warningCount;
            this.assets = assets ?? new List<BuildReportAssetEntry>();
            this.outputFiles = outputFiles ?? new List<BuildOutputFileEntry>();
            this.steps = steps ?? new List<BuildStepEntry>();
            this.messages = messages ?? new List<BuildMessageEntry>();
        }
    }
}

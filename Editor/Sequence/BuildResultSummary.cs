using System;
using UnityEngine;

namespace MultiPlatformBuilder
{

    // The window redraws this many times a second, so what it reads has to stay small.
    // The full per platform reports live in their own slot and are never touched by OnGUI.
    [Serializable]
    public class BuildResultSummary
    {

        [SerializeField] private string platformName;
        [SerializeField] private bool succeeded;
        [SerializeField] private string message;
        [SerializeField] private long totalSizeBytes;
        [SerializeField] private double buildSeconds;
        [SerializeField] private string outputPath;

        public string PlatformName => platformName;
        public bool Succeeded => succeeded;
        public string Message => message;
        public long TotalSizeBytes => totalSizeBytes;
        public double BuildSeconds => buildSeconds;
        public string OutputPath => outputPath;

        public BuildResultSummary() { }

        public BuildResultSummary(BuildReportPlatformEntry entry)
        {
            platformName = entry.PlatformName;
            succeeded = entry.Succeeded;
            message = entry.Message;
            totalSizeBytes = entry.TotalSizeBytes;
            buildSeconds = entry.BuildSeconds;
            outputPath = entry.OutputPath;
        }
    }
}

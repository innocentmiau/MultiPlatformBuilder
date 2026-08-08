using System;
using System.Collections.Generic;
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
            Dictionary<string, BuildAssetAccumulator> accumulators = new Dictionary<string, BuildAssetAccumulator>();
            assetSizeBytes = 0L;

            foreach (PackedAssets packedAssets in report.packedAssets)
            {
                foreach (PackedAssetInfo info in packedAssets.contents)
                {
                    bool isBuiltIn = string.IsNullOrEmpty(info.sourceAssetPath);
                    string typeName = info.type?.Name ?? "Unknown";
                    string key = isBuiltIn ? BUILT_IN_KEY_PREFIX + typeName : info.sourceAssetPath;

                    if (!accumulators.TryGetValue(key, out BuildAssetAccumulator accumulator))
                    {
                        accumulator = new BuildAssetAccumulator(isBuiltIn ? string.Empty : info.sourceAssetPath, info.sourceAssetGUID.ToString(), isBuiltIn);
                        accumulators.Add(key, accumulator);
                    }

                    accumulator.Add(info.type, typeName, (long)info.packedSize);
                    assetSizeBytes += (long)info.packedSize;
                }
            }

            List<BuildReportAssetEntry> assets = new List<BuildReportAssetEntry>(accumulators.Count);
            foreach (BuildAssetAccumulator accumulator in accumulators.Values)
                assets.Add(accumulator.ToEntry());

            assets.Sort((left, right) => right.SizeBytes.CompareTo(left.SizeBytes));
            return assets;
        }

    }
}

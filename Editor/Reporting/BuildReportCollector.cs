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

        // A ceiling on how many messages are written into the report. A build that goes wrong early can log
        // thousands of them, and every one is stored as text, so without a cap a single failed report could be
        // larger than everything else the tool keeps put together.
        private const int MAX_STORED_MESSAGES = 400;

        private const string BUILT_IN_KEY_PREFIX = "__builtin__/";

        // Long enough for a compiler error with its context, short enough that a stack trace per message cannot
        // run away with the file.
        private const int MAX_MESSAGE_LENGTH = 4000;

        // The failure line is read in the results list and in the report header, both of them one line high.
        private const int MAX_SUMMARY_LENGTH = 140;

        private static readonly char[] LINE_BREAKS = new char[] { '\r', '\n' };

        /// <summary>
        /// Reads everything worth keeping out of the report Unity hands back, including the text of what it logged.
        /// </summary>
        /// <param name="report">The report BuildPipeline.BuildPlayer returned, still the current one.</param>
        /// <param name="platform">The platform that was built.</param>
        /// <param name="outputPath">Where the build was written.</param>
        /// <returns>The serializable entry for this platform.</returns>
        public static BuildReportPlatformEntry Collect(BuildReport report, BuildPlatformDefinition platform, string outputPath)
        {
            BuildSummary summary = report.summary;
            List<BuildReportAssetEntry> assets = CollectAssets(report, out long assetSizeBytes);
            List<BuildMessageEntry> messages = CollectMessages(report);

            bool succeeded = summary.result == BuildResult.Succeeded;
            string message = succeeded ? string.Empty : FailureMessage(summary, messages);

            return new BuildReportPlatformEntry(platform.FriendlyName, outputPath, succeeded, message, (long)summary.totalSize, assetSizeBytes, summary.totalTime.TotalSeconds, summary.totalErrors, summary.totalWarnings, assets, CollectOutputFiles(report), CollectSteps(report), messages);
        }

        /// <summary>
        /// An entry for a build that never produced a report, such as one that threw or was skipped.
        /// </summary>
        /// <param name="platform">The platform that was going to be built.</param>
        /// <param name="outputPath">Where the build would have been written.</param>
        /// <param name="message">The one line reason, as shown in the results list.</param>
        /// <returns>A failed entry carrying the reason as its only message.</returns>
        public static BuildReportPlatformEntry Failed(BuildPlatformDefinition platform, string outputPath, string message) =>
            Failed(platform, outputPath, message, message);

        /// <summary>
        /// An entry for a build that never produced a report, with the full text kept apart from the summary line.
        /// </summary>
        /// <param name="platform">The platform that was going to be built.</param>
        /// <param name="outputPath">Where the build would have been written.</param>
        /// <param name="message">The one line reason, as shown in the results list.</param>
        /// <param name="detail">The whole reason, such as an exception with its stack trace.</param>
        /// <returns>A failed entry carrying the detail as its only message.</returns>
        public static BuildReportPlatformEntry Failed(BuildPlatformDefinition platform, string outputPath, string message, string detail)
        {
            List<BuildMessageEntry> messages = new List<BuildMessageEntry>();
            if (!string.IsNullOrEmpty(detail)) messages.Add(new BuildMessageEntry(string.Empty, LogType.Error, Truncate(detail)));

            return new BuildReportPlatformEntry(platform.FriendlyName, outputPath, false, Shorten(message), 0L, 0L, 0d, messages.Count, 0, new List<BuildReportAssetEntry>(), new List<BuildOutputFileEntry>(), new List<BuildStepEntry>(), messages);
        }

        /*
         * Errors are taken before warnings and the list is put back in log order afterwards, rather than simply
         * cutting the list at the cap. A build that logs a thousand warnings before failing on one error at the end
         * would otherwise store a thousand warnings and lose the only line anyone wants to read.
         *
         * Anything below a warning is dropped. Ordinary build chatter is what makes the file large and it is not
         * what the log is being kept for.
         */
        private static List<BuildMessageEntry> CollectMessages(BuildReport report)
        {
            List<BuildMessageEntry> all = new List<BuildMessageEntry>();

            foreach (BuildStep step in report.steps)
                foreach (BuildStepMessage message in step.messages)
                    if (BuildMessageEntry.IsErrorType(message.type) || message.type == LogType.Warning)
                        all.Add(new BuildMessageEntry(step.name, message.type, Truncate(message.content)));

            if (all.Count <= MAX_STORED_MESSAGES) return all;

            bool[] keep = new bool[all.Count];
            int budget = MAX_STORED_MESSAGES;

            for (int i = 0; i < all.Count && budget > 0; i++)
            {
                if (!all[i].IsError) continue;

                keep[i] = true;
                budget--;
            }

            for (int i = 0; i < all.Count && budget > 0; i++)
            {
                if (keep[i]) continue;

                keep[i] = true;
                budget--;
            }

            List<BuildMessageEntry> kept = new List<BuildMessageEntry>(MAX_STORED_MESSAGES);
            for (int i = 0; i < all.Count; i++)
                if (keep[i]) kept.Add(all[i]);

            return kept;
        }

        // A count on its own says nothing about what broke, and the console it was logged to is usually cleared by
        // the reload that follows the switch back, so the first error travels with the summary line.
        private static string FailureMessage(BuildSummary summary, List<BuildMessageEntry> messages)
        {
            string count = $"{summary.totalErrors} error(s)";
            string first = FirstErrorLine(messages);

            return string.IsNullOrEmpty(first) ? count : $"{count}: {first}";
        }

        private static string FirstErrorLine(List<BuildMessageEntry> messages)
        {
            foreach (BuildMessageEntry message in messages)
            {
                if (!message.IsError) continue;

                string line = Shorten(message.Content);
                if (!string.IsNullOrEmpty(line)) return line;
            }

            return string.Empty;
        }

        // The first line of the message, cut to something that fits on one row.
        private static string Shorten(string content)
        {
            if (string.IsNullOrEmpty(content)) return string.Empty;

            int lineBreak = content.IndexOfAny(LINE_BREAKS);
            string line = (lineBreak < 0 ? content : content.Substring(0, lineBreak)).Trim();

            return line.Length <= MAX_SUMMARY_LENGTH ? line : line.Substring(0, MAX_SUMMARY_LENGTH) + "...";
        }

        private static string Truncate(string content)
        {
            if (string.IsNullOrEmpty(content)) return string.Empty;

            return content.Length <= MAX_MESSAGE_LENGTH ? content : content.Substring(0, MAX_MESSAGE_LENGTH) + "\n[truncated]";
        }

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

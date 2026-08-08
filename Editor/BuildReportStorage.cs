using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace MultiPlatformBuilder
{
    // Build reports live under Library so they survive editor restarts without being
    // imported as assets or ending up in version control.
    public static class BuildReportStorage
    {

        public const int MAX_STORED_BUILDS = 10;

        private const string REPORTS_FOLDER = "Library/MultiPlatformBuilder/BuildReports";
        private const string INDEX_FILE_NAME = "index.json";
        private const string RECORD_EXTENSION = ".json";
        private const string ID_TIMESTAMP_FORMAT = "yyyyMMdd_HHmmss";

        // No byte order mark, the reports are plain JSON and external tooling should not have
        // to strip one to read them.
        private static readonly UTF8Encoding FILE_ENCODING = new UTF8Encoding(false);

        public static string ReportsPath => Path.Combine(BuildPathResolver.ProjectRoot, REPORTS_FOLDER).Replace('\\', '/');

        private static string IndexPath => Path.Combine(ReportsPath, INDEX_FILE_NAME).Replace('\\', '/');

        public static string NewRecordId() => $"report_{DateTime.Now.ToString(ID_TIMESTAMP_FORMAT)}";

        public static void Save(BuildReportRecord record)
        {
            try
            {
                Directory.CreateDirectory(ReportsPath);
                File.WriteAllText(RecordPath(record.Id), JsonUtility.ToJson(record), FILE_ENCODING);

                BuildReportIndex index = LoadIndex();
                index.Entries.RemoveAll(entry => entry.Id == record.Id);
                index.Entries.Insert(0, BuildIndexEntry(record));
                index.Entries.Sort((left, right) => right.TimestampUtcTicks.CompareTo(left.TimestampUtcTicks));

                PruneToLimit(index);
                File.WriteAllText(IndexPath, JsonUtility.ToJson(index, true), FILE_ENCODING);
            }
            catch (Exception exception)
            {
                Debug.LogError($"Multi-Platform Builder could not save the build report: {exception.Message}");
            }
        }

        public static BuildReportIndex LoadIndex()
        {
            try
            {
                if (!File.Exists(IndexPath)) return new BuildReportIndex();

                BuildReportIndex index = JsonUtility.FromJson<BuildReportIndex>(File.ReadAllText(IndexPath));
                // Drop entries whose record file was deleted by hand so the dropdown never
                // offers a build that cannot be opened.
                index?.Entries.RemoveAll(entry => !File.Exists(RecordPath(entry.Id)));
                return index ?? new BuildReportIndex();
            }
            catch (Exception exception)
            {
                Debug.LogError($"Multi-Platform Builder could not read the build report index: {exception.Message}");
                return new BuildReportIndex();
            }
        }

        public static BuildReportRecord Load(string id)
        {
            try
            {
                string path = RecordPath(id);
                if (!File.Exists(path)) return null;

                // The id round trips inside the record itself, so nothing needs patching here.
                return JsonUtility.FromJson<BuildReportRecord>(File.ReadAllText(path));
            }
            catch (Exception exception)
            {
                Debug.LogError($"Multi-Platform Builder could not read the build report '{id}': {exception.Message}");
                return null;
            }
        }

        public static void DeleteAll()
        {
            try
            {
                if (!Directory.Exists(ReportsPath)) return;

                Directory.Delete(ReportsPath, true);
            }
            catch (Exception exception)
            {
                Debug.LogError($"Multi-Platform Builder could not clear the build reports: {exception.Message}");
            }
        }

        private static void PruneToLimit(BuildReportIndex index)
        {
            while (index.Entries.Count > MAX_STORED_BUILDS)
            {
                BuildReportIndexEntry oldest = index.Entries[index.Entries.Count - 1];
                index.Entries.RemoveAt(index.Entries.Count - 1);

                string path = RecordPath(oldest.Id);
                if (File.Exists(path)) File.Delete(path);
            }
        }

        private static BuildReportIndexEntry BuildIndexEntry(BuildReportRecord record)
        {
            List<string> platformNames = new List<string>();
            List<BuildReportPlatformSize> platformSizes = new List<BuildReportPlatformSize>();
            long totalSizeBytes = 0L;

            foreach (BuildReportPlatformEntry platform in record.Platforms)
            {
                platformNames.Add(platform.PlatformName);
                platformSizes.Add(new BuildReportPlatformSize(platform.PlatformName, platform.TotalSizeBytes, platform.AssetSizeBytes));
                totalSizeBytes += platform.TotalSizeBytes;
            }

            return new BuildReportIndexEntry(record.Id, record.TimestampUtcTicks, record.ProductVersion, string.Join(", ", platformNames), totalSizeBytes, platformSizes);
        }

        private static string RecordPath(string id) => Path.Combine(ReportsPath, id + RECORD_EXTENSION).Replace('\\', '/');
    }
}

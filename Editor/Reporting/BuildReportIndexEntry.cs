using System;
using System.Collections.Generic;
using UnityEngine;

namespace MultiPlatformBuilder
{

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
}

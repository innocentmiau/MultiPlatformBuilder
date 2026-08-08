using System;
using System.Collections.Generic;
using UnityEngine;

namespace MultiPlatformBuilder
{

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
}

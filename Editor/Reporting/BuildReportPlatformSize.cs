using System;
using UnityEngine;

namespace MultiPlatformBuilder
{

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
}

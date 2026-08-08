using System;
using System.Collections.Generic;
using UnityEngine;

namespace MultiPlatformBuilder
{

    [Serializable]
    public class BuildReportPlatformSet
    {

        [SerializeField] private List<BuildReportPlatformEntry> entries = new List<BuildReportPlatformEntry>();

        public List<BuildReportPlatformEntry> Entries => entries;
    }
}

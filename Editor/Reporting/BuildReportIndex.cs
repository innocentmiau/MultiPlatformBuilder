using System;
using System.Collections.Generic;
using UnityEngine;

namespace MultiPlatformBuilder
{

    // JsonUtility cannot serialize a bare list, so the index needs a wrapper object.
    [Serializable]
    public class BuildReportIndex
    {

        [SerializeField] private List<BuildReportIndexEntry> entries = new List<BuildReportIndexEntry>();

        public List<BuildReportIndexEntry> Entries => entries;
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace MultiPlatformBuilder
{

    [Serializable]
    public class BuildResultList
    {

        [SerializeField] private List<BuildResultSummary> entries = new List<BuildResultSummary>();

        public List<BuildResultSummary> Entries => entries;
    }
}

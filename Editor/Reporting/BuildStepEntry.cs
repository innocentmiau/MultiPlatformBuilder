using System;
using UnityEngine;

namespace MultiPlatformBuilder
{

    [Serializable]
    public class BuildStepEntry
    {

        [SerializeField] private string name;
        [SerializeField] private int depth;
        [SerializeField] private double seconds;
        [SerializeField] private int errorCount;
        [SerializeField] private int warningCount;

        public string Name => name;
        public int Depth => depth;
        public double Seconds => seconds;
        public int ErrorCount => errorCount;
        public int WarningCount => warningCount;

        public BuildStepEntry() { }

        public BuildStepEntry(string name, int depth, double seconds, int errorCount, int warningCount)
        {
            this.name = name;
            this.depth = depth;
            this.seconds = seconds;
            this.errorCount = errorCount;
            this.warningCount = warningCount;
        }
    }
}

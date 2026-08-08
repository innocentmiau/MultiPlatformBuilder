using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MultiPlatformBuilder
{

    // Everything the sequence needs to pick itself back up after a domain reload. Held in
    // SessionState, which survives assembly reloads but is dropped when the editor closes,
    // so a sequence abandoned by a crash cannot resume days later.
    [Serializable]
    public class BuildSequenceState
    {

        [SerializeField] private List<int> targets = new List<int>();
        [SerializeField] private int currentIndex;
        [SerializeField] private int originalTarget;
        [SerializeField] private int originalTargetGroup;
        [SerializeField] private bool switchPerBuild;
        [SerializeField] private bool restoreWhenDone;
        [SerializeField] private long timestampUtcTicks;
        [SerializeField] private string recordId = string.Empty;
        [SerializeField] private BuildSequencePhase phase = BuildSequencePhase.BUILDING;
        [SerializeField] private int switchAttempts;

        public List<int> Targets => targets;
        public int CurrentIndex { get => currentIndex; set => currentIndex = value; }
        public int SwitchAttempts { get => switchAttempts; set => switchAttempts = value; }
        public BuildTarget OriginalTarget => (BuildTarget)originalTarget;
        public BuildTargetGroup OriginalTargetGroup => (BuildTargetGroup)originalTargetGroup;
        public bool SwitchPerBuild => switchPerBuild;
        public bool RestoreWhenDone => restoreWhenDone;
        public long TimestampUtcTicks => timestampUtcTicks;
        public string RecordId => recordId;
        public BuildSequencePhase Phase { get => phase; set => phase = value; }

        public BuildSequenceState() { }

        public BuildSequenceState(List<int> targets, BuildTarget originalTarget, BuildTargetGroup originalTargetGroup, bool switchPerBuild, bool restoreWhenDone, long timestampUtcTicks, string recordId)
        {
            this.targets = targets;
            this.originalTarget = (int)originalTarget;
            this.originalTargetGroup = (int)originalTargetGroup;
            this.switchPerBuild = switchPerBuild;
            this.restoreWhenDone = restoreWhenDone;
            this.timestampUtcTicks = timestampUtcTicks;
            this.recordId = recordId;
        }
    }
}

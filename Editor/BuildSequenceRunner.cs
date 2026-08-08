using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MultiPlatformBuilder
{
    public enum BuildSequencePhase
    {
        BUILDING, RESTORING
    }

    // The window redraws this many times a second, so what it reads has to stay small.
    // The full per platform reports live in their own slot and are never touched by OnGUI.
    [Serializable]
    public class BuildResultSummary
    {

        [SerializeField] private string platformName;
        [SerializeField] private bool succeeded;
        [SerializeField] private string message;
        [SerializeField] private long totalSizeBytes;
        [SerializeField] private double buildSeconds;
        [SerializeField] private string outputPath;

        public string PlatformName => platformName;
        public bool Succeeded => succeeded;
        public string Message => message;
        public long TotalSizeBytes => totalSizeBytes;
        public double BuildSeconds => buildSeconds;
        public string OutputPath => outputPath;

        public BuildResultSummary() { }

        public BuildResultSummary(BuildReportPlatformEntry entry)
        {
            platformName = entry.PlatformName;
            succeeded = entry.Succeeded;
            message = entry.Message;
            totalSizeBytes = entry.TotalSizeBytes;
            buildSeconds = entry.BuildSeconds;
            outputPath = entry.OutputPath;
        }
    }

    [Serializable]
    public class BuildResultList
    {

        [SerializeField] private List<BuildResultSummary> entries = new List<BuildResultSummary>();

        public List<BuildResultSummary> Entries => entries;
    }

    [Serializable]
    public class BuildReportPlatformSet
    {

        [SerializeField] private List<BuildReportPlatformEntry> entries = new List<BuildReportPlatformEntry>();

        public List<BuildReportPlatformEntry> Entries => entries;
    }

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

    // Drives the whole build queue. It lives outside the window on purpose, closing the
    // window mid sequence must not strand the project on the wrong platform.
    [InitializeOnLoad]
    public static class BuildSequenceRunner
    {

        private const string STATE_KEY = "MultiPlatformBuilder.SequenceState";
        private const string COMPLETED_KEY = "MultiPlatformBuilder.SequenceCompleted";
        private const string RESULTS_KEY = "MultiPlatformBuilder.LastResults";
        private const string PROGRESS_TITLE = "Multi-Platform Builder";

        public static event Action Changed;

        static BuildSequenceRunner()
        {
            if (!IsRunning) return;

            EditorApplication.delayCall += Resume;
        }

        public static bool IsRunning => !string.IsNullOrEmpty(SessionState.GetString(STATE_KEY, string.Empty));

        public static List<BuildResultSummary> LastResults() => LoadResults().Entries;

        public static string CurrentStepLabel()
        {
            BuildSequenceState state = LoadState();
            if (state == null) return string.Empty;
            if (state.Phase == BuildSequencePhase.RESTORING) return $"Restoring {BuildPlatformCatalog.FriendlyName(state.OriginalTarget)}";

            int step = Mathf.Min(state.CurrentIndex + 1, state.Targets.Count);
            string platformName = state.CurrentIndex < state.Targets.Count ? BuildPlatformCatalog.FriendlyName((BuildTarget)state.Targets[state.CurrentIndex]) : "final steps";
            return $"{platformName} ({step}/{state.Targets.Count})";
        }

        public static void Start(List<BuildPlatformDefinition> platforms, MultiPlatformBuilderSettings settings)
        {
            if (IsRunning || platforms.Count == 0) return;

            BuildTarget activeTarget = EditorUserBuildSettings.activeBuildTarget;
            BuildSequenceState state = new BuildSequenceState(
                OrderedTargets(platforms, settings.SwitchPlatformPerBuild, activeTarget),
                activeTarget,
                BuildPipeline.GetBuildTargetGroup(activeTarget),
                settings.SwitchPlatformPerBuild,
                settings.SwitchPlatformPerBuild && settings.RestoreActiveTargetWhenDone,
                DateTime.UtcNow.Ticks,
                BuildReportStorage.NewRecordId());

            SessionState.SetString(COMPLETED_KEY, JsonUtility.ToJson(new BuildReportPlatformSet()));
            SessionState.SetString(RESULTS_KEY, JsonUtility.ToJson(new BuildResultList()));
            SaveState(state);

            Changed?.Invoke();
            Advance();
        }

        // Cancelling still keeps whatever finished, those builds are on disk and their
        // report is worth having.
        public static void Cancel()
        {
            BuildSequenceState state = LoadState();
            EditorUtility.ClearProgressBar();

            if (state != null)
            {
                SaveRecord(state);
                if (state.RestoreWhenDone) RestoreOriginalTarget(state);
            }

            ClearState();
            Changed?.Invoke();
        }

        // Building the already active platform first saves one switch, the rest keep their
        // catalog order.
        private static List<int> OrderedTargets(List<BuildPlatformDefinition> platforms, bool switchPerBuild, BuildTarget activeTarget)
        {
            List<int> targets = new List<int>();

            if (switchPerBuild)
                foreach (BuildPlatformDefinition platform in platforms)
                    if (platform.Target == activeTarget) targets.Add((int)platform.Target);

            foreach (BuildPlatformDefinition platform in platforms)
                if (!switchPerBuild || platform.Target != activeTarget) targets.Add((int)platform.Target);

            return targets;
        }

        private static void Resume()
        {
            // A reload can land while the editor is still importing or compiling, retry until
            // it settles rather than building against a half ready project.
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += Resume;
                return;
            }

            Advance();
        }

        private static void Advance()
        {
            BuildSequenceState state = LoadState();
            if (state == null) return;

            if (state.Phase == BuildSequencePhase.RESTORING)
            {
                FinishUp(state);
                return;
            }

            MultiPlatformBuilderSettings settings = MultiPlatformBuilderSettings.instance;

            try
            {
                while (state.CurrentIndex < state.Targets.Count)
                {
                    BuildPlatformDefinition platform = BuildPlatformCatalog.Find((BuildTarget)state.Targets[state.CurrentIndex]);
                    if (platform == null)
                    {
                        state.CurrentIndex++;
                        continue;
                    }

                    if (state.SwitchPerBuild && EditorUserBuildSettings.activeBuildTarget != platform.Target)
                    {
                        // Only one switch is attempted per platform. Without this the resume
                        // path would ask for the same switch forever if it never takes effect.
                        if (state.SwitchAttempts == 0 && RequestSwitch(state, platform)) return;

                        string reason = state.SwitchAttempts == 0
                            ? $"Unity refused to switch the active platform to {platform.FriendlyName}."
                            : $"The editor was still not on {platform.FriendlyName} after switching, so this build was skipped.";

                        AppendCompleted(BuildReportCollector.Failed(platform, BuildPathResolver.ResolveOutputPath(settings, platform), reason));
                        state.CurrentIndex++;
                        state.SwitchAttempts = 0;
                        SaveState(state);
                        continue;
                    }

                    EditorUtility.DisplayProgressBar(PROGRESS_TITLE, $"Building {platform.FriendlyName} ({state.CurrentIndex + 1}/{state.Targets.Count})", (float)state.CurrentIndex / state.Targets.Count);

                    BuildReportPlatformEntry entry = BuildRunner.BuildPlatform(settings, platform, BuildPathResolver.ResolveOutputPath(settings, platform));
                    AppendCompleted(entry);
                    state.CurrentIndex++;
                    state.SwitchAttempts = 0;
                    SaveState(state);

                    if (!entry.Succeeded && settings.AbortOnFailure) break;
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            Complete(state);
        }

        // Returns true when the sequence has handed control to the reload that follows a
        // platform switch.
        private static bool RequestSwitch(BuildSequenceState state, BuildPlatformDefinition platform)
        {
            state.SwitchAttempts++;
            SaveState(state);
            EditorUtility.ClearProgressBar();
            Changed?.Invoke();

            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(platform.Group, platform.Target)) return false;

            // A switch normally recompiles and reloads, and the static constructor picks the
            // queue back up. This delayCall is the fallback for when no reload happens, if one
            // does happen the pending call dies with the old domain so it cannot double run.
            EditorApplication.delayCall += Resume;
            return true;
        }

        private static void Complete(BuildSequenceState state)
        {
            SaveRecord(state);

            if (state.RestoreWhenDone && EditorUserBuildSettings.activeBuildTarget != state.OriginalTarget)
            {
                state.Phase = BuildSequencePhase.RESTORING;
                SaveState(state);
                Changed?.Invoke();

                if (RestoreOriginalTarget(state))
                {
                    EditorApplication.delayCall += Resume;
                    return;
                }
            }

            FinishUp(state);
        }

        private static bool RestoreOriginalTarget(BuildSequenceState state) =>
            EditorUserBuildSettings.activeBuildTarget != state.OriginalTarget
            && EditorUserBuildSettings.SwitchActiveBuildTarget(state.OriginalTargetGroup, state.OriginalTarget);

        private static void FinishUp(BuildSequenceState state)
        {
            ClearState();

            MultiPlatformBuilderSettings settings = MultiPlatformBuilderSettings.instance;
            if (settings.RevealWhenDone) RevealParentFolder();
            if (settings.OpenReportWhenDone) BuildReportWindow.Open(state.RecordId);

            Changed?.Invoke();
        }

        private static void SaveRecord(BuildSequenceState state)
        {
            List<BuildReportPlatformEntry> completed = LoadCompleted().Entries;
            if (completed.Count == 0) return;

            BuildReportStorage.Save(new BuildReportRecord(state.RecordId, state.TimestampUtcTicks, PlayerSettings.productName, PlayerSettings.bundleVersion, completed));
        }

        // Opens the shared version folder that holds every per platform folder.
        private static void RevealParentFolder()
        {
            foreach (BuildResultSummary summary in LoadResults().Entries)
            {
                if (!summary.Succeeded) continue;

                string parentFolder = BuildPathResolver.ResolveParentFolderPath(MultiPlatformBuilderSettings.instance, BuildTemplateContext.FromPlayerSettings(summary.PlatformName));
                if (!string.IsNullOrEmpty(parentFolder)) EditorUtility.OpenWithDefaultApp(parentFolder);
                return;
            }
        }

        // Appends to the heavy report set and to the light summary the window reads.
        private static void AppendCompleted(BuildReportPlatformEntry entry)
        {
            BuildReportPlatformSet completed = LoadCompleted();
            completed.Entries.Add(entry);
            SessionState.SetString(COMPLETED_KEY, JsonUtility.ToJson(completed));

            BuildResultList results = LoadResults();
            results.Entries.Add(new BuildResultSummary(entry));
            SessionState.SetString(RESULTS_KEY, JsonUtility.ToJson(results));

            Changed?.Invoke();
        }

        private static BuildSequenceState LoadState() => FromJson<BuildSequenceState>(STATE_KEY);

        private static void SaveState(BuildSequenceState state) => SessionState.SetString(STATE_KEY, JsonUtility.ToJson(state));

        private static void ClearState()
        {
            SessionState.EraseString(STATE_KEY);
            SessionState.EraseString(COMPLETED_KEY);
        }

        private static BuildReportPlatformSet LoadCompleted() => FromJson<BuildReportPlatformSet>(COMPLETED_KEY) ?? new BuildReportPlatformSet();

        private static BuildResultList LoadResults() => FromJson<BuildResultList>(RESULTS_KEY) ?? new BuildResultList();

        private static T FromJson<T>(string key) where T : class
        {
            string json = SessionState.GetString(key, string.Empty);
            return string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<T>(json);
        }
    }
}

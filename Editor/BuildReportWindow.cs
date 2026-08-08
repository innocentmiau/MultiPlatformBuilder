using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MultiPlatformBuilder
{
    public enum BuildReportSortColumn
    {
        NAME, TYPE, SIZE
    }

    public enum BuildReportView
    {
        ASSETS, FOLDERS, OUTPUT_FILES, BUILD_STEPS
    }

    public class BuildReportWindow : EditorWindow
    {

        private const float ROW_HEIGHT = 20f;
        private const float TYPE_COLUMN_WIDTH = 90f;
        private const float SIZE_COLUMN_WIDTH = 90f;
        private const float FOCUS_COLUMN_WIDTH = 58f;
        private const float SCROLLBAR_WIDTH = 15f;
        private const float ROW_PADDING = 4f;
        private const float CATEGORY_LABEL_WIDTH = 90f;
        private const float CATEGORY_SIZE_WIDTH = 80f;
        private const float CATEGORY_BAR_HEIGHT = 14f;
        private const float BUILD_POPUP_WIDTH = 220f;
        private const float SEARCH_FIELD_WIDTH = 140f;
        private const float CATEGORY_FILTER_WIDTH = 90f;
        private const int ALL_CATEGORIES = -1;
        private const float MAX_LAYOUT_SIZE = 100000f;
        private const float PIN_COLUMN_WIDTH = 30f;
        private const float COMPARE_SIZE_WIDTH = 90f;
        private const float COMPARE_DELTA_WIDTH = 130f;
        private const float COMPARE_OPEN_WIDTH = 52f;
        private const float SHOW_ALL_BUTTON_WIDTH = 70f;
        private const long MISSING_PLATFORM_SIZE = -1L;

        private const float ROLE_LABEL_WIDTH = 150f;
        private const float STEP_TIME_WIDTH = 70f;
        private const float STEP_INDENT = 14f;
        private const float FOLDER_COUNT_WIDTH = 80f;
        private const float FOLDER_BAR_WIDTH = 90f;
        private const string BUILT_IN_FOLDER = "(built-in)";

        [SerializeField] private string folderPath = string.Empty;
        [SerializeField] private BuildReportView view = BuildReportView.ASSETS;
        [SerializeField] private bool compareMode = false;
        [SerializeField] private string pinnedFirst = string.Empty;
        [SerializeField] private string pinnedSecond = string.Empty;
        [SerializeField] private string comparePlatform = string.Empty;

        private readonly List<BuildReportAssetEntry> _visibleAssets = new List<BuildReportAssetEntry>();
        private readonly List<BuildCategoryTotal> _categoryTotals = new List<BuildCategoryTotal>();
        private readonly Dictionary<string, List<BuildReportPlatformSize>> _platformSizeCache = new Dictionary<string, List<BuildReportPlatformSize>>();

        private BuildReportIndex _index;
        private string[] _buildLabels = Array.Empty<string>();
        private BuildReportRecord _record;
        private int _selectedBuild;
        private int _selectedPlatform;
        private string _search = string.Empty;
        private int _categoryFilter = ALL_CATEGORIES;
        private BuildReportSortColumn _sortColumn = BuildReportSortColumn.SIZE;
        private bool _sortAscending = false;
        private bool _showCategories = true;
        private Vector2 _scrollPosition;
        private Vector2 _secondaryScrollPosition;
        private GUIStyle _rightAlignedLabel;
        private FolderNode _folderRoot;
        private List<KeyValuePair<string, long>> _roleTotals;
        private List<string> _comparePlatformNames;
        private GUIContent[] _viewTabs;
        private GUIContent[] _platformTabs;
        private int _uiRevision = -1;

        private static string[] _categoryFilterLabels;

        [MenuItem("Tools/Build/Build Report")]
        public static void Open() => Open(null);

        public static void Open(string recordId)
        {
            BuildReportWindow window = GetWindow<BuildReportWindow>("Build Report");
            window.minSize = new Vector2(620f, 420f);
            window.Reload(recordId);
        }

        private void OnEnable()
        {
            Undo.undoRedoPerformed += Repaint;

            if (_index == null) Reload(_record?.Id);
        }

        private void OnDisable() => Undo.undoRedoPerformed -= Repaint;

        private void Reload(string recordId)
        {
            _index = BuildReportStorage.LoadIndex();
            _buildLabels = BuildLabels(_index);
            _platformSizeCache.Clear();
            _comparePlatformNames = null;

            int wanted = string.IsNullOrEmpty(recordId) ? 0 : _index.Entries.FindIndex(entry => entry.Id == recordId);
            _selectedBuild = Mathf.Clamp(wanted < 0 ? 0 : wanted, 0, Mathf.Max(0, _index.Entries.Count - 1));

            LoadSelectedBuild();
        }

        private void LoadSelectedBuild()
        {
            _record = _index.Entries.Count == 0 ? null : BuildReportStorage.Load(_index.Entries[_selectedBuild].Id);
            _selectedPlatform = 0;
            _platformTabs = null;
            RebuildVisibleAssets();
        }

        private static string[] BuildLabels(BuildReportIndex index)
        {
            string[] labels = new string[index.Entries.Count];

            for (int i = 0; i < index.Entries.Count; i++)
            {
                // Short enough to fit the popup without the platform list pushing the size
                // off the end, the full detail is in the summary below anyway.
                BuildReportIndexEntry entry = index.Entries[i];
                labels[i] = $"{entry.LocalTimestamp:MMM dd HH:mm}  v{entry.ProductVersion}  {BuildSizeUtility.FormatSize(entry.TotalSizeBytes)}";
            }

            return labels;
        }

        private BuildReportPlatformEntry CurrentPlatform()
        {
            if (_record == null || _record.Platforms.Count == 0) return null;

            _selectedPlatform = Mathf.Clamp(_selectedPlatform, 0, _record.Platforms.Count - 1);
            return _record.Platforms[_selectedPlatform];
        }

        private void OnGUI()
        {
            using (new BuildUi.IconScope(BuildUiSettings.IconSize))
            {
                DrawWindow();
            }
        }

        private void DrawWindow()
        {
            _rightAlignedLabel ??= new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleRight };

            // Cached labels keep the icon they were built with, so turning icons off in
            // Preferences has to throw them away.
            if (_uiRevision != BuildUiSettings.Revision)
            {
                _uiRevision = BuildUiSettings.Revision;
                _viewTabs = null;
                _platformTabs = null;
            }

            DrawToolbar();

            if (_index.Entries.Count == 0)
            {
                EditorGUILayout.HelpBox("No build reports stored yet. Run a build from Tools > Build > Multi-Platform Builder and the report is saved automatically.", MessageType.Info);
                return;
            }

            // The comparison view reads the index only, so it still works when the selected
            // record itself failed to load.
            if (compareMode)
            {
                DrawComparison();
                return;
            }

            if (_record == null)
            {
                EditorGUILayout.HelpBox("The selected build report could not be read.", MessageType.Warning);
                return;
            }

            DrawPlatformTabs();

            BuildReportPlatformEntry platform = CurrentPlatform();
            if (platform == null) return;

            DrawPlatformSummary(platform);
            DrawViewTabs(platform);

            switch (view)
            {
                case BuildReportView.FOLDERS:
                    DrawFolders(platform);
                    break;
                case BuildReportView.OUTPUT_FILES:
                    DrawOutputFiles(platform);
                    break;
                case BuildReportView.BUILD_STEPS:
                    DrawBuildSteps(platform);
                    break;
                default:
                    DrawCategoryBreakdown();
                    DrawColumnHeader();
                    DrawAssetTable();
                    break;
            }
        }

        // The labels carry counts, so they are rebuilt when the platform or build changes
        // rather than on every repaint.
        private void DrawViewTabs(BuildReportPlatformEntry platform)
        {
            _viewTabs ??= new GUIContent[]
            {
                BuildUi.Content($"Assets ({platform.Assets.Count})", BuildIcons.First("DefaultAsset Icon", "Prefab Icon")),
                BuildUi.Content("Folders", BuildIcons.Named("Folder Icon")),
                BuildUi.Content($"Output Files ({platform.OutputFiles.Count})", BuildIcons.First("BuildSettings.Standalone.Small", "TextAsset Icon")),
                BuildUi.Content($"Build Steps ({platform.Steps.Count})", BuildIcons.First("UnityEditor.ProfilerWindow", "WaitSpin00"))
            };

            EditorGUI.BeginChangeCheck();
            view = (BuildReportView)GUILayout.Toolbar((int)view, _viewTabs);
            if (EditorGUI.EndChangeCheck()) _secondaryScrollPosition = Vector2.zero;
        }

        // A drill down rather than a folder picker. You do not know which folder is heavy
        // until you look, so the view starts at the top and you follow the biggest number
        // down until you reach whatever is actually responsible.
        private void DrawFolders(BuildReportPlatformEntry platform)
        {
            _folderRoot ??= BuildFolderTree(platform);

            FolderNode node = ResolveCurrentFolder();
            DrawBreadcrumb(node);

            EditorGUILayout.LabelField($"{BuildSizeUtility.FormatSize(node.SizeBytes)} in {node.AssetCount} assets here and below", EditorStyles.miniLabel);

            long largest = node.LargestChildSize();
            _secondaryScrollPosition = EditorGUILayout.BeginScrollView(_secondaryScrollPosition);

            foreach (FolderNode child in node.Folders)
                DrawFolderRow(child.Name + "/", child.Path, child.SizeBytes, largest, $"{child.AssetCount} assets", true, child.Path);

            foreach (BuildReportAssetEntry file in node.Files)
                DrawFolderRow(file.FileName, file.AssetPath, file.SizeBytes, largest, BuildSizeUtility.FriendlyName(file.Category), false, file.IsBuiltIn ? string.Empty : file.AssetPath);

            if (node.Folders.Count == 0 && node.Files.Count == 0)
                EditorGUILayout.LabelField("Nothing from this folder ended up in the build.", EditorStyles.miniLabel);

            EditorGUILayout.EndScrollView();
        }

        private void DrawFolderRow(string label, string tooltip, long sizeBytes, long largest, string detail, bool isFolder, string pingPath)
        {
            EditorGUILayout.BeginHorizontal();

            // Descending is the primary action for a folder, so the whole name is the button.
            if (isFolder)
            {
                if (BuildUi.Button(BuildUi.Content(label, tooltip, BuildIcons.Named("Folder Icon")), BuildUi.PRIMARY, EditorStyles.miniButtonLeft)) EnterFolder(pingPath);
            }
            else
            {
                GUILayout.Label(new GUIContent(label, tooltip));
            }

            GUILayout.Label(detail, EditorStyles.miniLabel, GUILayout.Width(FOLDER_COUNT_WIDTH));

            Rect barRect = GUILayoutUtility.GetRect(FOLDER_BAR_WIDTH, CATEGORY_BAR_HEIGHT, GUILayout.Width(FOLDER_BAR_WIDTH));
            float fill = largest <= 0L ? 0f : (float)sizeBytes / largest;
            EditorGUI.DrawRect(barRect, BarBackgroundColor());
            EditorGUI.DrawRect(new Rect(barRect.x, barRect.y, barRect.width * fill, barRect.height), BarFillColor());

            GUILayout.Label(BuildSizeUtility.FormatSize(sizeBytes), _rightAlignedLabel, GUILayout.Width(SIZE_COLUMN_WIDTH));

            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(pingPath)))
            {
                if (BuildUi.Button(BuildUi.Content("Focus", null), BuildUi.GENTLE, EditorStyles.miniButton, GUILayout.Width(FOCUS_COLUMN_WIDTH))) FocusPath(pingPath);
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawBreadcrumb(FolderNode node)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(folderPath)))
            {
                if (GUILayout.Button("Up", EditorStyles.toolbarButton, GUILayout.Width(COMPARE_OPEN_WIDTH))) EnterFolder(ParentPath(folderPath));
            }

            if (GUILayout.Button("All", EditorStyles.toolbarButton)) EnterFolder(string.Empty);

            string walked = string.Empty;
            foreach (string segment in Segments(node.Path))
            {
                walked = string.IsNullOrEmpty(walked) ? segment : $"{walked}/{segment}";
                if (GUILayout.Button(segment, EditorStyles.toolbarButton)) EnterFolder(walked);
            }

            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }

        private void EnterFolder(string path)
        {
            folderPath = path ?? string.Empty;
            _secondaryScrollPosition = Vector2.zero;
        }

        private static string ParentPath(string path)
        {
            int lastSeparator = path.LastIndexOf('/');
            return lastSeparator < 0 ? string.Empty : path.Substring(0, lastSeparator);
        }

        private static string[] Segments(string path) =>
            string.IsNullOrEmpty(path) ? Array.Empty<string>() : path.Split('/');

        // Falls back to the root when the stored path is not in this build, which happens
        // after switching to a platform or a build that never contained that folder.
        private FolderNode ResolveCurrentFolder()
        {
            FolderNode node = _folderRoot;

            foreach (string segment in Segments(folderPath))
            {
                FolderNode child = node.FindChild(segment);
                if (child == null)
                {
                    folderPath = string.Empty;
                    return _folderRoot;
                }

                node = child;
            }

            return node;
        }

        private static FolderNode BuildFolderTree(BuildReportPlatformEntry platform)
        {
            FolderNode root = new FolderNode(string.Empty, string.Empty);

            foreach (BuildReportAssetEntry asset in platform.Assets)
            {
                string path = asset.IsBuiltIn ? BUILT_IN_FOLDER : asset.AssetPath;
                string directory = asset.IsBuiltIn ? BUILT_IN_FOLDER : ParentPath(path.Replace('\\', '/'));

                FolderNode node = root;
                root.Add(asset.SizeBytes);

                foreach (string segment in Segments(directory))
                {
                    node = node.Child(segment);
                    node.Add(asset.SizeBytes);
                }

                node.Files.Add(asset);
            }

            root.SortBySize();
            return root;
        }

        private static void FocusPath(string assetPath)
        {
            UnityEngine.Object target = AssetDatabase.LoadMainAssetAtPath(assetPath);
            if (!target)
            {
                Debug.LogWarning($"'{assetPath}' is no longer in the project, it may have been moved or deleted since this build.");
                return;
            }

            Selection.activeObject = target;
            EditorGUIUtility.PingObject(target);
        }

        // Output files are what Unity actually wrote to disk, so this view is where the
        // engine runtime and the compiled assemblies finally become visible.
        private void DrawOutputFiles(BuildReportPlatformEntry platform)
        {
            if (platform.OutputFiles.Count == 0)
            {
                EditorGUILayout.HelpBox("This report has no output file list. Reports made before this was added only store assets, run a new build to get the full picture.", MessageType.Info);
                return;
            }

            DrawRoleTotals(platform);

            _secondaryScrollPosition = EditorGUILayout.BeginScrollView(_secondaryScrollPosition);

            foreach (BuildOutputFileEntry file in platform.OutputFiles)
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label(new GUIContent(file.FileName, file.Path));
                GUILayout.Label(file.Role, EditorStyles.miniLabel, GUILayout.Width(ROLE_LABEL_WIDTH));
                GUILayout.Label(BuildSizeUtility.FormatSize(file.SizeBytes), _rightAlignedLabel, GUILayout.Width(SIZE_COLUMN_WIDTH));
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawRoleTotals(BuildReportPlatformEntry platform)
        {
            // Grouped once per platform, not on every repaint.
            _roleTotals ??= BuildRoleTotals(platform);

            long total = 0L;
            foreach (KeyValuePair<string, long> pair in _roleTotals)
                total += pair.Value;

            EditorGUILayout.LabelField($"{BuildSizeUtility.FormatSize(total)} across {platform.OutputFiles.Count} files, grouped by role", EditorStyles.miniLabel);

            long largest = _roleTotals.Count == 0 ? 0L : _roleTotals[0].Value;
            foreach (KeyValuePair<string, long> pair in _roleTotals)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(pair.Key, GUILayout.Width(ROLE_LABEL_WIDTH));

                Rect barRect = GUILayoutUtility.GetRect(0f, CATEGORY_BAR_HEIGHT, GUILayout.ExpandWidth(true));
                float fill = largest <= 0L ? 0f : (float)pair.Value / largest;
                EditorGUI.DrawRect(barRect, BarBackgroundColor());
                EditorGUI.DrawRect(new Rect(barRect.x, barRect.y, barRect.width * fill, barRect.height), BarFillColor());

                EditorGUILayout.LabelField(BuildSizeUtility.FormatSize(pair.Value), _rightAlignedLabel, GUILayout.Width(CATEGORY_SIZE_WIDTH));
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space();
        }

        private static List<KeyValuePair<string, long>> BuildRoleTotals(BuildReportPlatformEntry platform)
        {
            Dictionary<string, long> sizes = new Dictionary<string, long>();

            foreach (BuildOutputFileEntry file in platform.OutputFiles)
            {
                sizes.TryGetValue(file.Role, out long size);
                sizes[file.Role] = size + file.SizeBytes;
            }

            List<KeyValuePair<string, long>> ordered = new List<KeyValuePair<string, long>>(sizes);
            ordered.Sort((left, right) => right.Value.CompareTo(left.Value));
            return ordered;
        }

        // Answers where the build time went, which matters most for the slow targets.
        private void DrawBuildSteps(BuildReportPlatformEntry platform)
        {
            if (platform.Steps.Count == 0)
            {
                EditorGUILayout.HelpBox("This report has no build steps. Reports made before this was added only store assets, run a new build to get the full picture.", MessageType.Info);
                return;
            }

            double longest = 0d;
            foreach (BuildStepEntry step in platform.Steps)
                longest = Math.Max(longest, step.Seconds);

            EditorGUILayout.LabelField($"{platform.Steps.Count} steps, {platform.BuildSeconds:F1}s total", EditorStyles.miniLabel);

            _secondaryScrollPosition = EditorGUILayout.BeginScrollView(_secondaryScrollPosition);

            foreach (BuildStepEntry step in platform.Steps)
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(step.Depth * STEP_INDENT);

                string suffix = StepIssueSuffix(step);
                GUILayout.Label(new GUIContent(step.Name + suffix, step.Name), step.Depth == 0 ? EditorStyles.boldLabel : EditorStyles.label);

                Rect barRect = GUILayoutUtility.GetRect(0f, CATEGORY_BAR_HEIGHT, GUILayout.ExpandWidth(true));
                float fill = longest <= 0d ? 0f : (float)(step.Seconds / longest);
                EditorGUI.DrawRect(barRect, BarBackgroundColor());
                EditorGUI.DrawRect(new Rect(barRect.x, barRect.y, barRect.width * fill, barRect.height), BarFillColor());

                GUILayout.Label($"{step.Seconds:F2}s", _rightAlignedLabel, GUILayout.Width(STEP_TIME_WIDTH));
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }

        private static string StepIssueSuffix(BuildStepEntry step)
        {
            if (step.ErrorCount > 0) return $"  ({step.ErrorCount} error(s), {step.WarningCount} warning(s))";
            if (step.WarningCount > 0) return $"  ({step.WarningCount} warning(s))";
            return string.Empty;
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            if (compareMode)
            {
                GUILayout.Label("All Builds", EditorStyles.toolbarButton);
            }
            else
            {
                EditorGUI.BeginChangeCheck();
                _selectedBuild = EditorGUILayout.Popup(_selectedBuild, _buildLabels, EditorStyles.toolbarPopup, GUILayout.Width(BUILD_POPUP_WIDTH));
                if (EditorGUI.EndChangeCheck()) LoadSelectedBuild();
            }

            if (BuildUi.Button(BuildUi.Content("Refresh", BuildIcons.Named("Refresh")), BuildUi.GENTLE, EditorStyles.toolbarButton)) Reload(_record?.Id);
            if (BuildUi.Button(BuildUi.Content("Clear", "Delete every stored build report.", BuildIcons.First("TreeEditor.Trash", "d_winbtn_win_close")), BuildUi.DESTRUCTIVE, EditorStyles.toolbarButton)) ClearStoredReports();

            GUILayout.FlexibleSpace();

            // The type filter and search only apply to the asset table.
            if (!compareMode && view == BuildReportView.ASSETS)
            {
                EditorGUI.BeginChangeCheck();
                _categoryFilter = EditorGUILayout.Popup(_categoryFilter + 1, CategoryFilterLabels(), EditorStyles.toolbarPopup, GUILayout.Width(CATEGORY_FILTER_WIDTH)) - 1;
                _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField, GUILayout.Width(SEARCH_FIELD_WIDTH));
                if (EditorGUI.EndChangeCheck()) RebuildVisibleAssets();
            }

            GUIContent showAll = BuildUi.Content(compareMode ? "Close" : "Show All", "Compare the stored builds against each other.", BuildIcons.First("UnityEditor.AnimationWindow", "VerticalLayoutGroup Icon"));
            if (BuildUi.Button(showAll, compareMode ? BuildUi.GENTLE : BuildUi.PRIMARY, EditorStyles.toolbarButton, GUILayout.Width(SHOW_ALL_BUTTON_WIDTH))) ToggleCompareMode();

            EditorGUILayout.EndHorizontal();
        }

        // Stored reports add up to tens of megabytes under Library, so there needs to be a
        // way to drop them without going and finding the folder by hand.
        private void ClearStoredReports()
        {
            if (!EditorUtility.DisplayDialog("Clear build reports", $"Delete all {_index.Entries.Count} stored build reports?\n\nThis only removes the reports under {BuildReportStorage.ReportsPath}, the builds themselves are untouched.", "Delete", "Cancel")) return;

            BuildReportStorage.DeleteAll();
            ClearPins();
            Reload(null);
        }

        private void ToggleCompareMode()
        {
            compareMode = !compareMode;
            _platformSizeCache.Clear();

            if (!compareMode) return;

            // Start on whichever platform the detail view was showing so the two views
            // stay talking about the same thing.
            string current = CurrentPlatform()?.PlatformName ?? string.Empty;
            List<string> platforms = ComparePlatformNames();
            comparePlatform = platforms.Contains(current) ? current : (platforms.Count > 0 ? platforms[0] : string.Empty);
        }

        // Built once, the category list never changes and this is read on every repaint.
        private static string[] CategoryFilterLabels()
        {
            if (_categoryFilterLabels != null) return _categoryFilterLabels;

            Array categories = Enum.GetValues(typeof(BuildAssetCategory));
            _categoryFilterLabels = new string[categories.Length + 1];
            _categoryFilterLabels[0] = "All Types";

            for (int i = 0; i < categories.Length; i++)
                _categoryFilterLabels[i + 1] = BuildSizeUtility.FriendlyName((BuildAssetCategory)categories.GetValue(i));

            return _categoryFilterLabels;
        }

        // Every row reports its size against the row directly below it, so pinning is just
        // a way to drag any two builds next to each other and have them compared.
        private void DrawComparison()
        {
            List<string> platforms = ComparePlatformNames();
            if (platforms.Count == 0)
            {
                EditorGUILayout.HelpBox("None of the stored builds have platform data to compare.", MessageType.Info);
                return;
            }

            DrawComparePlatformTabs(platforms);

            List<BuildReportIndexEntry> rows = CompareRows();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Comparing {comparePlatform}, each row against the one below it.", EditorStyles.miniLabel);

            DrawCompareHeader();

            for (int i = 0; i < rows.Count; i++)
                DrawCompareRow(rows[i], i, i + 1 < rows.Count ? rows[i + 1] : null);

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(pinnedFirst) && string.IsNullOrEmpty(pinnedSecond)))
            {
                if (BuildUi.Button(BuildUi.Content("Clear Pins", null), BuildUi.GENTLE)) ClearPins();
            }

            EditorGUILayout.HelpBox("Pin a build to park it at the top. The first pin stays as the baseline, pinning another build swaps it into the second slot so you can compare the baseline against each build in turn.", MessageType.None);
        }

        private void DrawComparePlatformTabs(List<string> platforms)
        {
            int current = Mathf.Max(0, platforms.IndexOf(comparePlatform));
            int picked = platforms.Count > 1 ? GUILayout.Toolbar(current, platforms.ToArray()) : current;
            comparePlatform = platforms[picked];
        }

        private void DrawCompareHeader()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label(string.Empty, EditorStyles.miniBoldLabel, GUILayout.Width(PIN_COLUMN_WIDTH));
            GUILayout.Label("Build", EditorStyles.miniBoldLabel);
            GUILayout.Label("Size", EditorStyles.miniBoldLabel, GUILayout.Width(COMPARE_SIZE_WIDTH));
            GUILayout.Label("vs Below", EditorStyles.miniBoldLabel, GUILayout.Width(COMPARE_DELTA_WIDTH));
            GUILayout.Label(string.Empty, EditorStyles.miniBoldLabel, GUILayout.Width(COMPARE_OPEN_WIDTH));
            EditorGUILayout.EndHorizontal();
        }

        private void DrawCompareRow(BuildReportIndexEntry entry, int rowIndex, BuildReportIndexEntry below)
        {
            long size = PlatformSize(entry, comparePlatform);
            long sizeBelow = below == null ? MISSING_PLATFORM_SIZE : PlatformSize(below, comparePlatform);

            EditorGUILayout.BeginHorizontal();

            string pinLabel = entry.Id == pinnedFirst ? "1" : (entry.Id == pinnedSecond ? "2" : "-");
            Color pinTint = IsPinned(entry.Id) ? BuildUi.CAUTION : Color.white;
            if (BuildUi.Button(BuildUi.Content(pinLabel, "Pin this build to the top to compare against it.", null), pinTint, EditorStyles.miniButton, GUILayout.Width(PIN_COLUMN_WIDTH))) TogglePin(entry.Id);

            GUILayout.Label($"{entry.LocalTimestamp:yyyy-MM-dd HH:mm}  v{entry.ProductVersion}", rowIndex < 2 && IsPinned(entry.Id) ? EditorStyles.boldLabel : EditorStyles.label);
            GUILayout.Label(size < 0L ? "not built" : BuildSizeUtility.FormatSize(size), _rightAlignedLabel, GUILayout.Width(COMPARE_SIZE_WIDTH));
            DrawDelta(size, sizeBelow);

            if (BuildUi.Button(BuildUi.Content("Open", null), BuildUi.GENTLE, EditorStyles.miniButton, GUILayout.Width(COMPARE_OPEN_WIDTH))) OpenBuild(entry.Id);

            EditorGUILayout.EndHorizontal();
        }

        private void DrawDelta(long size, long sizeBelow)
        {
            if (size < 0L || sizeBelow < 0L)
            {
                GUILayout.Label("-", _rightAlignedLabel, GUILayout.Width(COMPARE_DELTA_WIDTH));
                return;
            }

            long delta = size - sizeBelow;
            float percent = sizeBelow == 0L ? 0f : delta * 100f / sizeBelow;
            string text = delta == 0L ? "no change" : $"{(delta > 0L ? "+" : "-")}{BuildSizeUtility.FormatSize(Math.Abs(delta))}  ({percent:+0.0;-0.0;0.0}%)";

            Color previous = GUI.contentColor;
            GUI.contentColor = delta == 0L ? previous : (delta > 0L ? GrowthColor() : ShrinkColor());
            GUILayout.Label(text, _rightAlignedLabel, GUILayout.Width(COMPARE_DELTA_WIDTH));
            GUI.contentColor = previous;
        }

        // Pinned builds head the list in slot order, everything else stays newest first.
        private List<BuildReportIndexEntry> CompareRows()
        {
            List<BuildReportIndexEntry> rows = new List<BuildReportIndexEntry>();

            foreach (BuildReportIndexEntry entry in _index.Entries)
                if (entry.Id == pinnedFirst) rows.Add(entry);

            foreach (BuildReportIndexEntry entry in _index.Entries)
                if (entry.Id == pinnedSecond) rows.Add(entry);

            foreach (BuildReportIndexEntry entry in _index.Entries)
                if (!IsPinned(entry.Id)) rows.Add(entry);

            return rows;
        }

        private bool IsPinned(string id) => id == pinnedFirst || id == pinnedSecond;

        // Unpinning the baseline promotes the second pin so the slots never leave a hole.
        //
        // Pinning is recorded for undo, unlike sorting, searching or changing tab. Those are
        // ways of looking at the report rather than changes to it, and putting them on the
        // undo stack would bury real work behind a run of view changes.
        private void TogglePin(string id)
        {
            Undo.RecordObject(this, "Pin Build");
            if (id == pinnedFirst)
            {
                pinnedFirst = pinnedSecond;
                pinnedSecond = string.Empty;
                return;
            }

            if (id == pinnedSecond)
            {
                pinnedSecond = string.Empty;
                return;
            }

            if (string.IsNullOrEmpty(pinnedFirst))
            {
                pinnedFirst = id;
                return;
            }

            pinnedSecond = id;
        }

        private void ClearPins()
        {
            Undo.RecordObject(this, "Clear Pins");
            pinnedFirst = string.Empty;
            pinnedSecond = string.Empty;
        }

        private void OpenBuild(string id)
        {
            compareMode = false;
            _selectedBuild = Mathf.Max(0, _index.Entries.FindIndex(entry => entry.Id == id));
            LoadSelectedBuild();
        }

        // Reports store the platform name rather than the build target, so the icon is
        // matched back through the catalog by name.
        private static Texture PlatformIcon(string platformName)
        {
            foreach (BuildPlatformDefinition platform in BuildPlatformCatalog.PLATFORMS)
                if (platform.FriendlyName == platformName) return BuildIcons.Platform(platform.Target);

            return null;
        }

        // Cached because the comparison view asks for it on every repaint and answering
        // means walking every stored build.
        private List<string> ComparePlatformNames()
        {
            if (_comparePlatformNames != null) return _comparePlatformNames;

            List<string> names = new List<string>();

            foreach (BuildReportIndexEntry entry in _index.Entries)
                foreach (BuildReportPlatformSize size in PlatformSizes(entry))
                    if (!names.Contains(size.PlatformName)) names.Add(size.PlatformName);

            names.Sort(StringComparer.OrdinalIgnoreCase);
            _comparePlatformNames = names;
            return names;
        }

        private long PlatformSize(BuildReportIndexEntry entry, string platformName)
        {
            foreach (BuildReportPlatformSize size in PlatformSizes(entry))
                if (size.PlatformName == platformName) return size.TotalSizeBytes;

            return MISSING_PLATFORM_SIZE;
        }

        // Reports written before the index carried per platform sizes fall back to reading
        // the full record once, then stay cached for the rest of the session.
        private List<BuildReportPlatformSize> PlatformSizes(BuildReportIndexEntry entry)
        {
            if (entry.PlatformSizes.Count > 0) return entry.PlatformSizes;
            if (_platformSizeCache.TryGetValue(entry.Id, out List<BuildReportPlatformSize> cached)) return cached;

            List<BuildReportPlatformSize> sizes = new List<BuildReportPlatformSize>();
            BuildReportRecord record = BuildReportStorage.Load(entry.Id);

            foreach (BuildReportPlatformEntry platform in record?.Platforms ?? new List<BuildReportPlatformEntry>())
                sizes.Add(new BuildReportPlatformSize(platform.PlatformName, platform.TotalSizeBytes, platform.AssetSizeBytes));

            _platformSizeCache[entry.Id] = sizes;
            return sizes;
        }

        private void DrawPlatformTabs()
        {
            if (_record.Platforms.Count <= 1) return;

            if (_platformTabs == null)
            {
                _platformTabs = new GUIContent[_record.Platforms.Count];
                for (int i = 0; i < _record.Platforms.Count; i++)
                    _platformTabs[i] = BuildUi.Content(_record.Platforms[i].PlatformName, PlatformIcon(_record.Platforms[i].PlatformName));
            }

            EditorGUI.BeginChangeCheck();
            _selectedPlatform = GUILayout.Toolbar(_selectedPlatform, _platformTabs);
            if (EditorGUI.EndChangeCheck()) RebuildVisibleAssets();
        }

        private void DrawPlatformSummary(BuildReportPlatformEntry platform)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            if (!platform.Succeeded)
                EditorGUILayout.HelpBox($"This build failed ({platform.Message}), so it has no breakdown.", MessageType.Warning);

            EditorGUILayout.LabelField($"{platform.PlatformName} - {BuildSizeUtility.FormatSize(platform.TotalSizeBytes)} total, built in {platform.BuildSeconds:F1}s", EditorStyles.boldLabel);

            // Assets are usually a small slice of a build, the rest is the engine runtime and
            // compiled code. Saying so stops the asset total from reading as a wrong number.
            if (platform.Succeeded)
            {
                long engineBytes = Math.Max(0L, platform.TotalSizeBytes - platform.AssetSizeBytes);
                EditorGUILayout.LabelField($"{BuildSizeUtility.FormatSize(platform.AssetSizeBytes)} in {platform.Assets.Count} assets  +  {BuildSizeUtility.FormatSize(engineBytes)} engine runtime and compiled code (see Output Files)", EditorStyles.miniLabel);
            }

            EditorGUILayout.LabelField(platform.OutputPath, EditorStyles.miniLabel);

            EditorGUILayout.BeginHorizontal();
            if (BuildUi.Button(BuildUi.Content("Reveal Output", BuildIcons.Named("FolderOpened Icon")), BuildUi.GENTLE)) EditorUtility.RevealInFinder(platform.OutputPath);
            if (BuildUi.Button(BuildUi.Content("Copy List To Clipboard", BuildIcons.First("Clipboard", "TextAsset Icon")), BuildUi.GENTLE)) CopyVisibleToClipboard();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void DrawCategoryBreakdown()
        {
            _showCategories = EditorGUILayout.Foldout(_showCategories, $"Size By Type ({_categoryTotals.Count})", true);
            if (!_showCategories || _categoryTotals.Count == 0) return;

            long largest = _categoryTotals[0].SizeBytes;

            foreach (BuildCategoryTotal total in _categoryTotals)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"{BuildSizeUtility.FriendlyName(total.Category)} ({total.AssetCount})", GUILayout.Width(CATEGORY_LABEL_WIDTH));

                Rect barRect = GUILayoutUtility.GetRect(0f, CATEGORY_BAR_HEIGHT, GUILayout.ExpandWidth(true));
                float fill = largest <= 0L ? 0f : (float)total.SizeBytes / largest;
                EditorGUI.DrawRect(barRect, BarBackgroundColor());
                EditorGUI.DrawRect(new Rect(barRect.x, barRect.y, barRect.width * fill, barRect.height), BarFillColor());

                EditorGUILayout.LabelField(BuildSizeUtility.FormatSize(total.SizeBytes), _rightAlignedLabel, GUILayout.Width(CATEGORY_SIZE_WIDTH));
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space();
        }

        private void DrawColumnHeader()
        {
            Rect headerRect = GUILayoutUtility.GetRect(0f, ROW_HEIGHT, GUILayout.ExpandWidth(true));
            headerRect.width -= SCROLLBAR_WIDTH;
            ColumnRects(headerRect, out Rect nameRect, out Rect typeRect, out Rect sizeRect, out Rect focusRect);

            EditorGUI.DrawRect(headerRect, HeaderColor());

            if (GUI.Button(nameRect, HeaderLabel("File", BuildReportSortColumn.NAME), EditorStyles.miniBoldLabel)) ToggleSort(BuildReportSortColumn.NAME);
            if (GUI.Button(typeRect, HeaderLabel("Type", BuildReportSortColumn.TYPE), EditorStyles.miniBoldLabel)) ToggleSort(BuildReportSortColumn.TYPE);
            if (GUI.Button(sizeRect, HeaderLabel("Size", BuildReportSortColumn.SIZE), EditorStyles.miniBoldLabel)) ToggleSort(BuildReportSortColumn.SIZE);
            GUI.Label(focusRect, string.Empty);
        }

        private string HeaderLabel(string text, BuildReportSortColumn column) =>
            _sortColumn == column ? $"{text} {(_sortAscending ? "▲" : "▼")}" : text;

        private void ToggleSort(BuildReportSortColumn column)
        {
            // Size starts descending because the biggest offenders are what matter, the
            // text columns start ascending so they read alphabetically.
            _sortAscending = _sortColumn == column ? !_sortAscending : column != BuildReportSortColumn.SIZE;
            _sortColumn = column;
            SortVisibleAssets();
        }

        private void DrawAssetTable()
        {
            Rect tableRect = GUILayoutUtility.GetRect(0f, MAX_LAYOUT_SIZE, 0f, MAX_LAYOUT_SIZE, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (tableRect.height < 1f) return;

            Rect contentRect = new Rect(0f, 0f, tableRect.width - SCROLLBAR_WIDTH, _visibleAssets.Count * ROW_HEIGHT);
            _scrollPosition = GUI.BeginScrollView(tableRect, _scrollPosition, contentRect);

            // Only the rows inside the viewport are drawn, a full build can hold tens of
            // thousands of assets and IMGUI would choke on drawing all of them every repaint.
            int firstRow = Mathf.Max(0, Mathf.FloorToInt(_scrollPosition.y / ROW_HEIGHT));
            int lastRow = Mathf.Min(_visibleAssets.Count - 1, Mathf.CeilToInt((_scrollPosition.y + tableRect.height) / ROW_HEIGHT));

            for (int i = firstRow; i <= lastRow; i++)
                DrawAssetRow(new Rect(0f, i * ROW_HEIGHT, contentRect.width, ROW_HEIGHT), _visibleAssets[i], i);

            GUI.EndScrollView();
        }

        private void DrawAssetRow(Rect rowRect, BuildReportAssetEntry asset, int index)
        {
            if (index % 2 == 1) EditorGUI.DrawRect(rowRect, AlternateRowColor());

            ColumnRects(rowRect, out Rect nameRect, out Rect typeRect, out Rect sizeRect, out Rect focusRect);

            string tooltip = asset.IsBuiltIn ? $"{asset.TypeName}, {asset.ObjectCount} object(s) with no source asset" : $"{asset.AssetPath}\n{asset.TypeName}, {asset.ObjectCount} object(s)";
            GUI.Label(nameRect, BuildUi.Content(asset.FileName, tooltip, BuildIcons.Category(asset.Category)));
            GUI.Label(typeRect, BuildSizeUtility.FriendlyName(asset.Category), EditorStyles.miniLabel);
            GUI.Label(sizeRect, BuildSizeUtility.FormatSize(asset.SizeBytes), _rightAlignedLabel);

            using (new EditorGUI.DisabledScope(asset.IsBuiltIn))
            {
                if (BuildUi.Button(focusRect, BuildUi.Content("Focus", "Select and ping this asset in the Project window.", null), BuildUi.GENTLE, EditorStyles.miniButton)) FocusAsset(asset);
            }
        }

        private static void ColumnRects(Rect rowRect, out Rect nameRect, out Rect typeRect, out Rect sizeRect, out Rect focusRect)
        {
            float focusX = rowRect.xMax - FOCUS_COLUMN_WIDTH - ROW_PADDING;
            float sizeX = focusX - SIZE_COLUMN_WIDTH;
            float typeX = sizeX - TYPE_COLUMN_WIDTH;
            float nameX = rowRect.x + ROW_PADDING;

            nameRect = new Rect(nameX, rowRect.y, Mathf.Max(0f, typeX - nameX), rowRect.height);
            typeRect = new Rect(typeX, rowRect.y, TYPE_COLUMN_WIDTH, rowRect.height);
            sizeRect = new Rect(sizeX, rowRect.y, SIZE_COLUMN_WIDTH, rowRect.height);
            focusRect = new Rect(focusX, rowRect.y + 1f, FOCUS_COLUMN_WIDTH, rowRect.height - 2f);
        }

        // Selecting and pinging is what makes the Project window scroll to the asset and
        // highlight it, pinging on its own only flashes an already visible row.
        private static void FocusAsset(BuildReportAssetEntry asset) => FocusPath(asset.AssetPath);

        private void RebuildVisibleAssets()
        {
            _visibleAssets.Clear();
            _categoryTotals.Clear();
            _scrollPosition = Vector2.zero;
            _folderRoot = null;
            _roleTotals = null;
            _viewTabs = null;

            BuildReportPlatformEntry platform = CurrentPlatform();
            if (platform == null) return;

            string search = _search.Trim();
            foreach (BuildReportAssetEntry asset in platform.Assets)
            {
                if (_categoryFilter != ALL_CATEGORIES && (int)asset.Category != _categoryFilter) continue;
                if (search.Length > 0 && asset.FileName.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0 && asset.AssetPath.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue;

                _visibleAssets.Add(asset);
            }

            RebuildCategoryTotals(platform);
            SortVisibleAssets();
        }

        private void RebuildCategoryTotals(BuildReportPlatformEntry platform)
        {
            Dictionary<BuildAssetCategory, long> sizes = new Dictionary<BuildAssetCategory, long>();
            Dictionary<BuildAssetCategory, int> counts = new Dictionary<BuildAssetCategory, int>();

            foreach (BuildReportAssetEntry asset in platform.Assets)
            {
                sizes.TryGetValue(asset.Category, out long size);
                counts.TryGetValue(asset.Category, out int count);
                sizes[asset.Category] = size + asset.SizeBytes;
                counts[asset.Category] = count + 1;
            }

            foreach (KeyValuePair<BuildAssetCategory, long> pair in sizes)
                _categoryTotals.Add(new BuildCategoryTotal(pair.Key, pair.Value, counts[pair.Key]));

            _categoryTotals.Sort((left, right) => right.SizeBytes.CompareTo(left.SizeBytes));
        }

        private void SortVisibleAssets()
        {
            Comparison<BuildReportAssetEntry> comparison = SortComparison();
            _visibleAssets.Sort(_sortAscending ? comparison : (left, right) => comparison(right, left));
            Repaint();
        }

        private Comparison<BuildReportAssetEntry> SortComparison()
        {
            switch (_sortColumn)
            {
                case BuildReportSortColumn.NAME:
                    return (left, right) => string.Compare(left.FileName, right.FileName, StringComparison.OrdinalIgnoreCase);
                case BuildReportSortColumn.TYPE:
                    return (left, right) => string.Compare(BuildSizeUtility.FriendlyName(left.Category), BuildSizeUtility.FriendlyName(right.Category), StringComparison.OrdinalIgnoreCase);
                default:
                    return (left, right) => left.SizeBytes.CompareTo(right.SizeBytes);
            }
        }

        private void CopyVisibleToClipboard()
        {
            System.Text.StringBuilder builder = new System.Text.StringBuilder();
            builder.AppendLine("File\tType\tSize (bytes)\tPath");

            foreach (BuildReportAssetEntry asset in _visibleAssets)
                builder.AppendLine($"{asset.FileName}\t{BuildSizeUtility.FriendlyName(asset.Category)}\t{asset.SizeBytes}\t{asset.AssetPath}");

            EditorGUIUtility.systemCopyBuffer = builder.ToString();
            ShowNotification(new GUIContent($"Copied {_visibleAssets.Count} rows"));
        }

        private static Color HeaderColor() => EditorGUIUtility.isProSkin ? new Color(1f, 1f, 1f, .08f) : new Color(0f, 0f, 0f, .08f);

        private static Color AlternateRowColor() => EditorGUIUtility.isProSkin ? new Color(1f, 1f, 1f, .04f) : new Color(0f, 0f, 0f, .04f);

        private static Color BarBackgroundColor() => EditorGUIUtility.isProSkin ? new Color(0f, 0f, 0f, .25f) : new Color(0f, 0f, 0f, .12f);

        private static Color BarFillColor() => EditorGUIUtility.isProSkin ? new Color(.36f, .61f, .84f, 1f) : new Color(.24f, .48f, .74f, 1f);

        // A bigger build is the bad outcome here, so growth reads red and shrinking green.
        // These are text colours rather than button tints, so the light skin needs darker
        // versions of the same two hues the buttons use to stay readable on a pale strip.
        private static Color GrowthColor() => EditorGUIUtility.isProSkin ? BuildUi.DESTRUCTIVE : new Color(.72f, .16f, .12f, 1f);

        private static Color ShrinkColor() => EditorGUIUtility.isProSkin ? BuildUi.GENTLE : new Color(.16f, .55f, .18f, 1f);

        // One folder in the drill down. Size and count are cumulative, every asset adds its
        // bytes to each folder on the way down, so a folder always reports everything under it.
        private class FolderNode
        {

            private readonly string _name;
            private readonly string _path;
            private readonly Dictionary<string, FolderNode> _lookup = new Dictionary<string, FolderNode>();
            private readonly List<FolderNode> _folders = new List<FolderNode>();
            private readonly List<BuildReportAssetEntry> _files = new List<BuildReportAssetEntry>();

            private long _sizeBytes;
            private int _assetCount;

            public string Name => _name;
            public string Path => _path;
            public long SizeBytes => _sizeBytes;
            public int AssetCount => _assetCount;
            public List<FolderNode> Folders => _folders;
            public List<BuildReportAssetEntry> Files => _files;

            public FolderNode(string name, string path)
            {
                _name = name;
                _path = path;
            }

            public void Add(long sizeBytes)
            {
                _sizeBytes += sizeBytes;
                _assetCount++;
            }

            public FolderNode FindChild(string segment) => _lookup.TryGetValue(segment, out FolderNode child) ? child : null;

            public FolderNode Child(string segment)
            {
                if (_lookup.TryGetValue(segment, out FolderNode existing)) return existing;

                FolderNode child = new FolderNode(segment, string.IsNullOrEmpty(_path) ? segment : $"{_path}/{segment}");
                _lookup.Add(segment, child);
                _folders.Add(child);
                return child;
            }

            // Sorted once when the tree is built rather than on every repaint.
            public void SortBySize()
            {
                _folders.Sort((left, right) => right.SizeBytes.CompareTo(left.SizeBytes));
                _files.Sort((left, right) => right.SizeBytes.CompareTo(left.SizeBytes));

                foreach (FolderNode child in _folders)
                    child.SortBySize();
            }

            // Folders and files share one bar scale so a row can be compared with any other.
            public long LargestChildSize()
            {
                long largest = _folders.Count > 0 ? _folders[0].SizeBytes : 0L;
                return _files.Count > 0 ? Math.Max(largest, _files[0].SizeBytes) : largest;
            }
        }
    }
}

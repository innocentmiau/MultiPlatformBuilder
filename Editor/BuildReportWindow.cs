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
        private const float BUILD_POPUP_WIDTH = 320f;
        private const float SEARCH_FIELD_WIDTH = 220f;
        private const float CATEGORY_FILTER_WIDTH = 100f;
        private const int ALL_CATEGORIES = -1;
        private const float MAX_LAYOUT_SIZE = 100000f;

        private readonly List<BuildReportAssetEntry> _visibleAssets = new List<BuildReportAssetEntry>();
        private readonly List<BuildCategoryTotal> _categoryTotals = new List<BuildCategoryTotal>();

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
        private GUIStyle _rightAlignedLabel;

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
            if (_index == null) Reload(_record?.Id);
        }

        private void Reload(string recordId)
        {
            _index = BuildReportStorage.LoadIndex();
            _buildLabels = BuildLabels(_index);

            int wanted = string.IsNullOrEmpty(recordId) ? 0 : _index.Entries.FindIndex(entry => entry.Id == recordId);
            _selectedBuild = Mathf.Clamp(wanted < 0 ? 0 : wanted, 0, Mathf.Max(0, _index.Entries.Count - 1));

            LoadSelectedBuild();
        }

        private void LoadSelectedBuild()
        {
            _record = _index.Entries.Count == 0 ? null : BuildReportStorage.Load(_index.Entries[_selectedBuild].Id);
            _selectedPlatform = 0;
            RebuildVisibleAssets();
        }

        private static string[] BuildLabels(BuildReportIndex index)
        {
            string[] labels = new string[index.Entries.Count];

            for (int i = 0; i < index.Entries.Count; i++)
            {
                BuildReportIndexEntry entry = index.Entries[i];
                labels[i] = $"{entry.LocalTimestamp:yyyy-MM-dd HH:mm}  v{entry.ProductVersion}  [{entry.PlatformSummary}]  {BuildSizeUtility.FormatSize(entry.TotalSizeBytes)}";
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
            _rightAlignedLabel ??= new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleRight };

            DrawToolbar();

            if (_index.Entries.Count == 0)
            {
                EditorGUILayout.HelpBox("No build reports stored yet. Run a build from Tools > Build > Multi-Platform Builder and the report is saved automatically.", MessageType.Info);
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
            DrawCategoryBreakdown();
            DrawColumnHeader();
            DrawAssetTable();
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            EditorGUI.BeginChangeCheck();
            _selectedBuild = EditorGUILayout.Popup(_selectedBuild, _buildLabels, EditorStyles.toolbarPopup, GUILayout.Width(BUILD_POPUP_WIDTH));
            if (EditorGUI.EndChangeCheck()) LoadSelectedBuild();

            if (GUILayout.Button("Refresh", EditorStyles.toolbarButton)) Reload(_record?.Id);

            GUILayout.FlexibleSpace();

            EditorGUI.BeginChangeCheck();
            _categoryFilter = EditorGUILayout.Popup(_categoryFilter + 1, CategoryFilterLabels(), EditorStyles.toolbarPopup, GUILayout.Width(CATEGORY_FILTER_WIDTH)) - 1;
            _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField, GUILayout.Width(SEARCH_FIELD_WIDTH));
            if (EditorGUI.EndChangeCheck()) RebuildVisibleAssets();

            EditorGUILayout.EndHorizontal();
        }

        private static string[] CategoryFilterLabels()
        {
            Array categories = Enum.GetValues(typeof(BuildAssetCategory));
            string[] labels = new string[categories.Length + 1];
            labels[0] = "All Types";

            for (int i = 0; i < categories.Length; i++)
                labels[i + 1] = BuildSizeUtility.FriendlyName((BuildAssetCategory)categories.GetValue(i));

            return labels;
        }

        private void DrawPlatformTabs()
        {
            if (_record.Platforms.Count <= 1) return;

            string[] tabs = new string[_record.Platforms.Count];
            for (int i = 0; i < _record.Platforms.Count; i++)
                tabs[i] = _record.Platforms[i].PlatformName;

            EditorGUI.BeginChangeCheck();
            _selectedPlatform = GUILayout.Toolbar(_selectedPlatform, tabs);
            if (EditorGUI.EndChangeCheck()) RebuildVisibleAssets();
        }

        private void DrawPlatformSummary(BuildReportPlatformEntry platform)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            if (!platform.Succeeded)
                EditorGUILayout.HelpBox($"This build failed ({platform.Message}), so it has no asset breakdown.", MessageType.Warning);

            EditorGUILayout.LabelField($"{platform.PlatformName} - {BuildSizeUtility.FormatSize(platform.TotalSizeBytes)} total, {BuildSizeUtility.FormatSize(platform.AssetSizeBytes)} in {platform.Assets.Count} assets, built in {platform.BuildSeconds:F1}s", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(platform.OutputPath, EditorStyles.miniLabel);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Reveal Output")) EditorUtility.RevealInFinder(platform.OutputPath);
            if (GUILayout.Button("Copy List To Clipboard")) CopyVisibleToClipboard();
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

        private string HeaderLabel(string title, BuildReportSortColumn column) =>
            _sortColumn == column ? $"{title} {(_sortAscending ? "▲" : "▼")}" : title;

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
            GUI.Label(nameRect, new GUIContent(asset.FileName, tooltip));
            GUI.Label(typeRect, BuildSizeUtility.FriendlyName(asset.Category), EditorStyles.miniLabel);
            GUI.Label(sizeRect, BuildSizeUtility.FormatSize(asset.SizeBytes), _rightAlignedLabel);

            using (new EditorGUI.DisabledScope(asset.IsBuiltIn))
            {
                if (GUI.Button(focusRect, "Focus", EditorStyles.miniButton)) FocusAsset(asset);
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
        private static void FocusAsset(BuildReportAssetEntry asset)
        {
            UnityEngine.Object target = AssetDatabase.LoadMainAssetAtPath(asset.AssetPath);
            if (!target)
            {
                Debug.LogWarning($"'{asset.AssetPath}' is no longer in the project, it may have been moved or deleted since this build.");
                return;
            }

            Selection.activeObject = target;
            EditorGUIUtility.PingObject(target);
        }

        private void RebuildVisibleAssets()
        {
            _visibleAssets.Clear();
            _categoryTotals.Clear();
            _scrollPosition = Vector2.zero;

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
    }
}

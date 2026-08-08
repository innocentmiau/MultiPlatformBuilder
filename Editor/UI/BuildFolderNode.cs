using System;
using System.Collections.Generic;

namespace MultiPlatformBuilder
{
    // One folder in the drill down. Size and count are cumulative, every asset adds its
    // bytes to each folder on the way down, so a folder always reports everything under it.
    internal class BuildFolderNode
    {

        private readonly string _name;
        private readonly string _path;
        private readonly Dictionary<string, BuildFolderNode> _lookup = new Dictionary<string, BuildFolderNode>();
        private readonly List<BuildFolderNode> _folders = new List<BuildFolderNode>();
        private readonly List<BuildReportAssetEntry> _files = new List<BuildReportAssetEntry>();

        private long _sizeBytes;
        private int _assetCount;

        public string Name => _name;
        public string Path => _path;
        public long SizeBytes => _sizeBytes;
        public int AssetCount => _assetCount;
        public List<BuildFolderNode> Folders => _folders;
        public List<BuildReportAssetEntry> Files => _files;

        public BuildFolderNode(string name, string path)
        {
            _name = name;
            _path = path;
        }

        public void Add(long sizeBytes)
        {
            _sizeBytes += sizeBytes;
            _assetCount++;
        }

        public BuildFolderNode FindChild(string segment) => _lookup.TryGetValue(segment, out BuildFolderNode child) ? child : null;

        public BuildFolderNode Child(string segment)
        {
            if (_lookup.TryGetValue(segment, out BuildFolderNode existing)) return existing;

            BuildFolderNode child = new BuildFolderNode(segment, string.IsNullOrEmpty(_path) ? segment : $"{_path}/{segment}");
            _lookup.Add(segment, child);
            _folders.Add(child);
            return child;
        }

        // Sorted once when the tree is built rather than on every repaint.
        public void SortBySize()
        {
            _folders.Sort((left, right) => right.SizeBytes.CompareTo(left.SizeBytes));
            _files.Sort((left, right) => right.SizeBytes.CompareTo(left.SizeBytes));

            foreach (BuildFolderNode child in _folders)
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

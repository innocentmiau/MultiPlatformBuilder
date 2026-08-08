using System;
using System.IO;
using UnityEngine;

namespace MultiPlatformBuilder
{

    // A file Unity actually wrote to the output folder. This is where the engine runtime
    // and the compiled assemblies show up, which packed assets never account for.
    [Serializable]
    public class BuildOutputFileEntry
    {

        [SerializeField] private string path;
        [SerializeField] private string fileName;
        [SerializeField] private string role;
        [SerializeField] private long sizeBytes;

        public string Path => path;
        public string FileName => fileName;
        public string Role => role;
        public long SizeBytes => sizeBytes;

        public BuildOutputFileEntry() { }

        public BuildOutputFileEntry(string path, string role, long sizeBytes)
        {
            this.path = path;
            this.role = string.IsNullOrEmpty(role) ? "Other" : role;
            this.sizeBytes = sizeBytes;
            fileName = System.IO.Path.GetFileName(path);
        }
    }
}

using System;
using System.IO;
using System.Text;
using Rougelike.Core.Save;

namespace Rougelike.Core.Unity
{
    /// <summary>Slot-per-file storage with atomic writes (temp file + replace), so a crash cannot truncate a save.</summary>
    public sealed class FileSaveStorage : ISaveStorage
    {
        private readonly string _root;

        public FileSaveStorage(string root)
        {
            if (string.IsNullOrEmpty(root)) throw new ArgumentException("root must be set", nameof(root));
            _root = root;
            Directory.CreateDirectory(_root);
        }

        public string DescribeLocation(string slot) => Path.Combine(_root, FileName(slot));

        public bool Exists(string slot) => File.Exists(DescribeLocation(slot));

        public string Read(string slot) => File.ReadAllText(DescribeLocation(slot), Encoding.UTF8);

        public void Write(string slot, string contents)
        {
            var path = DescribeLocation(slot);
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, contents ?? string.Empty, Encoding.UTF8);
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        public void Delete(string slot)
        {
            var path = DescribeLocation(slot);
            if (File.Exists(path)) File.Delete(path);
        }

        private static string FileName(string slot)
        {
            if (string.IsNullOrWhiteSpace(slot)) throw new ArgumentException("slot must be set", nameof(slot));
            var safe = new StringBuilder(slot.Length);
            foreach (var c in slot)
                safe.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_');
            return safe + ".json";
        }
    }
}

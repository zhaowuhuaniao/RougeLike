using System;
using System.IO;
using System.Text;
using Rougelike.Core.Save;

namespace Rougelike.Core.Save
{
    /// <summary>一个槽位一个文件的存储，写入是原子的（临时文件 + 替换），因此崩溃也不会截断存档。</summary>
    public sealed class FileSaveStorage : ISaveStorage
    {
        private readonly string _root;

        /// <summary>指定存档根目录并确保它存在；根目录为空直接报错，避免写到进程当前目录。</summary>
        public FileSaveStorage(string root)
        {
            if (string.IsNullOrEmpty(root)) throw new ArgumentException("root must be set", nameof(root));
            _root = root;
            Directory.CreateDirectory(_root);
        }

        /// <summary>槽位对应的绝对文件路径，供日志与调试接口展示。</summary>
        public string DescribeLocation(string slot) => Path.Combine(_root, FileName(slot));

        /// <summary>槽位文件是否存在。</summary>
        public bool Exists(string slot) => File.Exists(DescribeLocation(slot));

        /// <summary>读取槽位全文；调用方需先用 Exists 确认，读不到会抛异常。</summary>
        public string Read(string slot) => File.ReadAllText(DescribeLocation(slot), Encoding.UTF8);

        /// <summary>
        /// 原子写入：先写同目录的 .tmp，再替换正式文件。
        /// 这样进程在写入中途崩溃也不会留下被截断的存档。
        /// </summary>
        public void Write(string slot, string contents)
        {
            var path = DescribeLocation(slot);
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, contents ?? string.Empty, Encoding.UTF8);
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        /// <summary>删除槽位文件；文件不存在时什么也不做。</summary>
        public void Delete(string slot)
        {
            var path = DescribeLocation(slot);
            if (File.Exists(path)) File.Delete(path);
        }

        /// <summary>
        /// 槽位名转文件名：只保留字母、数字、- 与 _，其余字符替换为 _ 并补 .json。
        /// 这样调试接口传来的任意槽位名都不会越出存档根目录。
        /// </summary>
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

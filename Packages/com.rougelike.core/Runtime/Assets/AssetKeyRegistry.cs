using System;
using System.Collections.Generic;
using System.Linq;
using Rougelike.Core.Json;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Core.Assets
{
    /// <summary>
    /// 音频/特效/贴图 key 的集中登记表（Content/keys.json）。代码只从这里取 key，
    /// 从不使用原始路径；--check 会校验每个被请求的 key 都存在，
    /// 且每个已登记的 key 都能被访问到。
    /// </summary>
    public sealed class AssetKeyRegistry
    {
        private readonly Dictionary<string, HashSet<string>> _groups =
            new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        /// <summary>解析 keys.json：每个顶层数组是一组 key，非数组字段忽略。</summary>
        public static AssetKeyRegistry Load(string json)
        {
            var registry = new AssetKeyRegistry();
            var root = J.ParseObject(json);
            foreach (var pair in root)
            {
                if (!(pair.Value is JsonArray list)) continue;
                var set = new HashSet<string>(StringComparer.Ordinal);
                foreach (var item in list)
                    if (item is string key) set.Add(key);
                registry._groups[pair.Key] = set;
            }
            return registry;
        }

        public IReadOnlyCollection<string> Groups => _groups.Keys;

        /// <summary>该组下是否登记了指定 key；组或 key 缺失都返回 false。</summary>
        public bool Has(string group, string key)
            => key != null && _groups.TryGetValue(group, out var set) && set.Contains(key);

        /// <summary>枚举某组的全部 key；组不存在时返回空序列。</summary>
        public IEnumerable<string> Keys(string group)
            => _groups.TryGetValue(group, out var set) ? set : Enumerable.Empty<string>();

        /// <summary>用于报告的、形如 "group.key" 的全部 key。</summary>
        public IEnumerable<string> AllKeys()
            => _groups.SelectMany(g => g.Value.Select(k => $"{g.Key}.{k}"));
    }
}

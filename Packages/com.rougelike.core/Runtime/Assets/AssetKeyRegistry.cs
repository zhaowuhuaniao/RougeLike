using System;
using System.Collections.Generic;
using System.Linq;
using Rougelike.Core.Json;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Core.Assets
{
    /// <summary>
    /// Central registry for audio/effect/sprite keys (Content/keys.json). Code asks for a
    /// key from this registry, never a raw path; --check verifies every requested key exists
    /// and every registered key is reachable.
    /// </summary>
    public sealed class AssetKeyRegistry
    {
        private readonly Dictionary<string, HashSet<string>> _groups =
            new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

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

        public bool Has(string group, string key)
            => key != null && _groups.TryGetValue(group, out var set) && set.Contains(key);

        public IEnumerable<string> Keys(string group)
            => _groups.TryGetValue(group, out var set) ? set : Enumerable.Empty<string>();

        /// <summary>All keys as "group.key", for reporting.</summary>
        public IEnumerable<string> AllKeys()
            => _groups.SelectMany(g => g.Value.Select(k => $"{g.Key}.{k}"));
    }
}

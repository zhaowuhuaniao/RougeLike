using System;
using System.Collections.Generic;
using Rougelike.Core.Save;

namespace Rougelike.Core.Progression
{
    /// <summary>成就通过 Content/keys.json 里的 id 来寻址；具体存放在哪里由实现决定。</summary>
    public interface IAchievements
    {
        /// <summary>该成就 id 是否已解锁；未知 id 返回 false。</summary>
        bool IsUnlocked(string id);
        /// <summary>解锁一个成就；重复解锁应当是幂等的。</summary>
        void Unlock(string id);
        /// <summary>已解锁的全部成就 id。</summary>
        IEnumerable<string> UnlockedIds { get; }
    }

    /// <summary>
    /// 云存档契约。仅本地的构建使用「不可用」的实现，
    /// 而玩法层照常工作，因为它永远看不到接口背后的平台。
    /// </summary>
    public interface ICloudSave
    {
        /// <summary>当前平台是否有可用的云存档后端。</summary>
        bool IsAvailable { get; }
        /// <summary>把槽位载荷上传到云端；失败时通过 error 返回原因。</summary>
        bool TryUpload(string slot, string payload, out string error);
        /// <summary>从云端拉取槽位载荷；失败时 payload 为 null 并通过 error 返回原因。</summary>
        bool TryDownload(string slot, out string payload, out string error);
    }

    public sealed class UnavailableCloudSave : ICloudSave
    {
        public bool IsAvailable => false;

        /// <summary>始终失败：本平台没有云存档后端。</summary>
        public bool TryUpload(string slot, string payload, out string error)
        {
            error = "cloud save is not available on this platform";
            return false;
        }

        /// <summary>始终失败并保持 payload 为 null：本平台没有云存档后端。</summary>
        public bool TryDownload(string slot, out string payload, out string error)
        {
            payload = null;
            error = "cloud save is not available on this platform";
            return false;
        }
    }

    /// <summary>解锁记录持久化在共享存档存储中，因此重启后依然保留。</summary>
    public sealed class LocalAchievements : IAchievements
    {
        public const string Slot = "achievements";
        private readonly SaveService _saves;
        private readonly HashSet<string> _ids = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>从存档槽位载入已解锁集合；槽位不存在时得到空集合。</summary>
        public LocalAchievements(SaveService saves)
        {
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            if (_saves.TryLoad(Slot, out var doc, out _))
            {
                var list = doc.Data.GetArray("unlocked");
                if (list != null)
                    foreach (var item in list)
                        if (item is string s) _ids.Add(s);
            }
        }

        public IEnumerable<string> UnlockedIds => _ids;

        /// <summary>该成就是否已在本地解锁。</summary>
        public bool IsUnlocked(string id) => id != null && _ids.Contains(id);

        /// <summary>解锁并立即落盘；重复解锁不会重复写文件。</summary>
        public void Unlock(string id)
        {
            if (string.IsNullOrEmpty(id) || !_ids.Add(id)) return;
            var array = new Rougelike.Core.Json.JsonArray();
            foreach (var item in _ids) array.Add(item);
            _saves.Save(Slot, new Rougelike.Core.Json.JsonObject { ["unlocked"] = array });
        }
    }
}

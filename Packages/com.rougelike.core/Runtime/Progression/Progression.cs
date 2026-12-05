using System;
using System.Collections.Generic;
using Rougelike.Core.Save;

namespace Rougelike.Core.Progression
{
    /// <summary>成就通过 Content/keys.json 里的 id 来寻址；具体存放在哪里由实现决定。</summary>
    public interface IAchievements
    {
        bool IsUnlocked(string id);
        void Unlock(string id);
        IEnumerable<string> UnlockedIds { get; }
    }

    /// <summary>
    /// 云存档契约。仅本地的构建使用「不可用」的实现，
    /// 而玩法层照常工作，因为它永远看不到接口背后的平台。
    /// </summary>
    public interface ICloudSave
    {
        bool IsAvailable { get; }
        bool TryUpload(string slot, string payload, out string error);
        bool TryDownload(string slot, out string payload, out string error);
    }

    public sealed class UnavailableCloudSave : ICloudSave
    {
        public bool IsAvailable => false;

        public bool TryUpload(string slot, string payload, out string error)
        {
            error = "cloud save is not available on this platform";
            return false;
        }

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

        public bool IsUnlocked(string id) => id != null && _ids.Contains(id);

        public void Unlock(string id)
        {
            if (string.IsNullOrEmpty(id) || !_ids.Add(id)) return;
            var array = new Rougelike.Core.Json.JsonArray();
            foreach (var item in _ids) array.Add(item);
            _saves.Save(Slot, new Rougelike.Core.Json.JsonObject { ["unlocked"] = array });
        }
    }
}

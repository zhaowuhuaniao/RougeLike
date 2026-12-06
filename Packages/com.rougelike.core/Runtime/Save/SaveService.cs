using System;
using System.Collections.Generic;
using Rougelike.Core.Json;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Core.Save
{
    /// <summary>原始槽位存储。Unity 实现把数据落在磁盘上；测试使用临时目录。</summary>
    public interface ISaveStorage
    {
        /// <summary>该槽位是否已有存档。</summary>
        bool Exists(string slot);
        /// <summary>读取槽位原始文本。</summary>
        string Read(string slot);
        /// <summary>写入槽位原始文本，实现应保证写入原子性。</summary>
        void Write(string slot, string contents);
        /// <summary>删除槽位。</summary>
        void Delete(string slot);
        /// <summary>返回槽位的可读位置，用于日志与调试。</summary>
        string DescribeLocation(string slot);
    }

    /// <summary>存档载荷的一次向前迁移。版本号是唯一的事实来源。</summary>
    public interface ISaveMigration
    {
        /// <summary>这条迁移把哪个版本升级到下一个版本。</summary>
        int FromVersion { get; }
        /// <summary>就地加工旧载荷并返回新载荷；返回 null 表示沿用原对象。</summary>
        JsonObject Apply(JsonObject payload);
    }

    /// <summary>一次成功读取的结果：版本、业务数据与写入时间。</summary>
    public sealed class SaveDocument
    {
        public int Version;
        public JsonObject Data;
        public DateTime SavedAtUtc;
    }

    /// <summary>
    /// 带版本号的 JSON 存档槽位。任何从磁盘读取的载荷都会在游戏看到它之前
    /// 迁移到当前版本；无法迁移的载荷会被拒绝，而不是静默加载一个只迁移了
    /// 一半的对象。
    /// </summary>
    public sealed class SaveService
    {
        private readonly ISaveStorage _storage;
        private readonly int _currentVersion;
        private readonly Dictionary<int, ISaveMigration> _migrations = new Dictionary<int, ISaveMigration>();

        /// <summary>绑定存储与当前版本；传入的迁移按 FromVersion 建成查找表。</summary>
        public SaveService(ISaveStorage storage, int currentVersion, IEnumerable<ISaveMigration> migrations = null)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _currentVersion = currentVersion;
            if (migrations != null)
                foreach (var m in migrations)
                    _migrations[m.FromVersion] = m;
        }

        public int CurrentVersion => _currentVersion;

        /// <summary>槽位是否已有存档。</summary>
        public bool Has(string slot) => _storage.Exists(slot);

        /// <summary>把业务数据包进带版本号与时间戳的信封后写入；data 为 null 时写空对象。</summary>
        public void Save(string slot, JsonObject data)
        {
            var envelope = new JsonObject
            {
                ["version"] = _currentVersion,
                ["savedAtUtc"] = DateTime.UtcNow.ToString("o"),
                ["data"] = data ?? new JsonObject()
            };
            _storage.Write(slot, J.StringifyPretty(envelope));
        }

        /// <summary>
        /// 读取并迁移槽位：拒绝来自更新版本的存档；版本落后时逐版调用迁移，
        /// 缺任何一环都整体失败，绝不加载半迁移的对象。
        /// </summary>
        public bool TryLoad(string slot, out SaveDocument document, out string error)
        {
            document = null;
            error = null;
            if (!_storage.Exists(slot))
            {
                error = $"save slot '{slot}' does not exist";
                return false;
            }

            JsonObject envelope;
            try
            {
                envelope = Json.Json.ParseObject(_storage.Read(slot));
            }
            catch (Exception ex)
            {
                error = $"save slot '{slot}' is not valid JSON: {ex.Message}";
                return false;
            }

            var version = envelope.GetInt("version", 0);
            var payload = envelope.GetObject("data") ?? new JsonObject();
            if (version > _currentVersion)
            {
                error = $"save slot '{slot}' was written by a newer version ({version} > {_currentVersion})";
                return false;
            }

            while (version < _currentVersion)
            {
                // 版本链必须连续：缺哪一版就拒绝，避免把旧字段当新字段用。
                if (!_migrations.TryGetValue(version, out var migration))
                {
                    error = $"save slot '{slot}' has no migration from version {version}";
                    return false;
                }
                try
                {
                    payload = migration.Apply(payload) ?? payload;
                }
                catch (Exception ex)
                {
                    error = $"save slot '{slot}' migration {version} failed: {ex.Message}";
                    return false;
                }
                version++;
            }

            document = new SaveDocument
            {
                Version = version,
                Data = payload,
                SavedAtUtc = DateTime.TryParse(envelope.GetString("savedAtUtc"), out var t) ? t.ToUniversalTime() : DateTime.MinValue
            };
            return true;
        }

        /// <summary>删除槽位；不存在时什么也不做。</summary>
        public void Delete(string slot)
        {
            if (_storage.Exists(slot)) _storage.Delete(slot);
        }
    }
}

using System;
using System.Collections.Generic;
using Rougelike.Core.Json;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Core.Save
{
    /// <summary>Raw slot storage. The Unity implementation lives on disk; tests use a temp dir.</summary>
    public interface ISaveStorage
    {
        bool Exists(string slot);
        string Read(string slot);
        void Write(string slot, string contents);
        void Delete(string slot);
        string DescribeLocation(string slot);
    }

    /// <summary>One forward migration of the save payload. Version numbers are the source of truth.</summary>
    public interface ISaveMigration
    {
        int FromVersion { get; }
        JsonObject Apply(JsonObject payload);
    }

    public sealed class SaveDocument
    {
        public int Version;
        public JsonObject Data;
        public DateTime SavedAtUtc;
    }

    /// <summary>
    /// Versioned JSON save slots. Any payload read from disk is migrated to the current
    /// version before the game sees it; a payload that cannot be migrated is rejected
    /// instead of silently loading a half-migrated object.
    /// </summary>
    public sealed class SaveService
    {
        private readonly ISaveStorage _storage;
        private readonly int _currentVersion;
        private readonly Dictionary<int, ISaveMigration> _migrations = new Dictionary<int, ISaveMigration>();

        public SaveService(ISaveStorage storage, int currentVersion, IEnumerable<ISaveMigration> migrations = null)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _currentVersion = currentVersion;
            if (migrations != null)
                foreach (var m in migrations)
                    _migrations[m.FromVersion] = m;
        }

        public int CurrentVersion => _currentVersion;

        public bool Has(string slot) => _storage.Exists(slot);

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

        public void Delete(string slot)
        {
            if (_storage.Exists(slot)) _storage.Delete(slot);
        }
    }
}

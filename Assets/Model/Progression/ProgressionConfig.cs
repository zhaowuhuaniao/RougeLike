using System;
using System.Collections.Generic;
using Rougelike.Core.Json;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Model
{
    /// <summary>One permanent upgrade row from Content/data/progression.json.</summary>
    public sealed class UpgradeDef
    {
        public string Id;
        public string Stat;
        public int PerLevel = 1;
        public int LevelsPerStep = 1;
        public int MaxLevel = 1;
        public int[] Prices = new int[0];

        public string Validate()
        {
            if (string.IsNullOrEmpty(Id)) return "upgrade.id is required";
            if (string.IsNullOrEmpty(Stat)) return $"{Id}: stat is required";
            if (MaxLevel < 1) return $"{Id}: maxLevel must be >= 1";
            if (Prices.Length != MaxLevel) return $"{Id}: prices length {Prices.Length} != maxLevel {MaxLevel}";
            foreach (var price in Prices)
                if (price < 1) return $"{Id}: prices must be positive";
            return null;
        }
    }

    public sealed class ProgressionConfig
    {
        public readonly List<UpgradeDef> Upgrades = new List<UpgradeDef>();
        public readonly Dictionary<string, int> UnlockPrices = new Dictionary<string, int>();

        public static ProgressionConfig Load(string json, out string error)
        {
            error = null;
            var config = new ProgressionConfig();
            JsonObject root;
            try
            {
                root = J.ParseObject(json);
            }
            catch (Exception ex)
            {
                error = $"progression.json: {ex.Message}";
                return null;
            }

            var upgrades = root.GetArray("upgrades");
            if (upgrades == null)
            {
                error = "progression.json: missing 'upgrades' array";
                return null;
            }

            foreach (var entry in upgrades)
            {
                var obj = entry as JsonObject;
                if (obj == null) continue;
                var upgrade = new UpgradeDef
                {
                    Id = obj.GetString("id"),
                    Stat = obj.GetString("stat"),
                    PerLevel = obj.GetInt("perLevel", 1),
                    LevelsPerStep = obj.GetInt("levelsPerStep", 1),
                    MaxLevel = obj.GetInt("maxLevel", 1)
                };
                var prices = obj.GetArray("prices");
                if (prices != null)
                {
                    upgrade.Prices = new int[prices.Count];
                    for (var i = 0; i < prices.Count; i++) upgrade.Prices[i] = (int)Convert.ToDouble(prices[i]);
                }

                var invalid = upgrade.Validate();
                if (invalid != null)
                {
                    error = invalid;
                    return null;
                }
                config.Upgrades.Add(upgrade);
            }

            var unlocks = root.GetObject("unlockPrices");
            if (unlocks != null)
                foreach (var pair in unlocks)
                    config.UnlockPrices[pair.Key] = (int)Convert.ToDouble(pair.Value);

            return config;
        }

        public UpgradeDef Find(string id)
        {
            foreach (var upgrade in Upgrades)
                if (upgrade.Id == id) return upgrade;
            return null;
        }
    }

    /// <summary>Persistent meta progress (save v3): gold, upgrade levels, unlock lists.</summary>
    public sealed class MetaProgression
    {
        public const int Version = 3;

        private readonly Dictionary<string, int> _upgrades = new Dictionary<string, int>();
        private readonly HashSet<string> _weapons = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _items = new HashSet<string>(StringComparer.Ordinal);

        public int MetaGold { get; private set; }

        public static MetaProgression FromJson(JsonObject root)
        {
            var meta = new MetaProgression();
            root = root ?? new JsonObject();

            meta.MetaGold = root.GetInt("metaGold", 0);
            var upgrades = root.GetObject("upgrades");
            if (upgrades != null)
                foreach (var pair in upgrades)
                    meta._upgrades[pair.Key] = (int)Convert.ToDouble(pair.Value);

            AddIds(root.GetArray("unlockedWeapons"), meta._weapons);
            AddIds(root.GetArray("unlockedItems"), meta._items);
            return meta;
        }

        public JsonObject ToJson()
        {
            var upgrades = new JsonObject();
            foreach (var pair in _upgrades) upgrades[pair.Key] = pair.Value;

            return new JsonObject
            {
                ["version"] = Version,
                ["metaGold"] = MetaGold,
                ["upgrades"] = upgrades,
                ["unlockedWeapons"] = ToArray(_weapons),
                ["unlockedItems"] = ToArray(_items)
            };
        }

        public int LevelOf(string id) => id != null && _upgrades.TryGetValue(id, out var level) ? level : 0;

        public void AddGold(int amount) => MetaGold = Math.Max(0, MetaGold + amount);

        public bool SpendGold(int amount)
        {
            if (amount <= 0 || MetaGold < amount) return false;
            MetaGold -= amount;
            return true;
        }

        public bool CanBuy(UpgradeDef def, out string error)
        {
            error = null;
            if (def == null)
            {
                error = "unknown upgrade";
                return false;
            }
            if (LevelOf(def.Id) >= def.MaxLevel)
            {
                error = $"{def.Id} is already at max level";
                return false;
            }
            var price = def.Prices[LevelOf(def.Id)];
            if (MetaGold < price)
            {
                error = $"{def.Id} costs {price}, have {MetaGold}";
                return false;
            }
            return true;
        }

        public bool TryBuy(UpgradeDef def, out string error)
        {
            if (!CanBuy(def, out error)) return false;
            var level = LevelOf(def.Id);
            MetaGold -= def.Prices[level];
            _upgrades[def.Id] = level + 1;
            return true;
        }

        public bool IsWeaponUnlocked(string id) => string.IsNullOrEmpty(id) || _weapons.Count == 0 || _weapons.Contains(id);

        public void UnlockWeapon(string id)
        {
            if (!string.IsNullOrEmpty(id)) _weapons.Add(id);
        }

        public void UnlockItem(string id)
        {
            if (!string.IsNullOrEmpty(id)) _items.Add(id);
        }

        private static void AddIds(JsonArray array, HashSet<string> target)
        {
            if (array == null) return;
            foreach (var entry in array)
                if (entry is string id && !string.IsNullOrEmpty(id)) target.Add(id);
        }

        private static JsonArray ToArray(HashSet<string> source)
        {
            var array = new JsonArray();
            foreach (var id in source) array.Add(id);
            return array;
        }
    }
}

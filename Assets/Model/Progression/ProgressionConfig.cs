using System;
using System.Collections.Generic;
using Rougelike.Core.Json;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Model
{
    /// <summary>Content/data/progression.json 中一条永久升级条目。</summary>
    public sealed class UpgradeDef
    {
        public string Id;
        public string Stat;
        public int PerLevel = 1;
        public int LevelsPerStep = 1;
        public int MaxLevel = 1;
        public int[] Prices = new int[0];

        /// <summary>校验一条升级定义；返回 null 表示通过，否则返回可直接写进日志的错误文案。</summary>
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

    /// <summary>Content/data/progression.json 的运行时表示：升级列表 + 图鉴解锁价格。</summary>
    public sealed class ProgressionConfig
    {
        public readonly List<UpgradeDef> Upgrades = new List<UpgradeDef>();
        public readonly Dictionary<string, int> UnlockPrices = new Dictionary<string, int>();

        /// <summary>
        /// 解析 progression.json。字段缺失、格式错误或单条升级校验失败都返回 null，
        /// 并通过 error 给出原因，调用方据此决定是否中止启动。
        /// </summary>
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
                    // JSON 数字可能带小数点，统一经 double 再截断成整数价格。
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

        /// <summary>按 id 查找升级定义；找不到时返回 null（调用方负责报“unknown upgrade”）。</summary>
        public UpgradeDef Find(string id)
        {
            foreach (var upgrade in Upgrades)
                if (upgrade.Id == id) return upgrade;
            return null;
        }
    }

    /// <summary>持久化的局外进度（存档 v3）：金币、升级等级、解锁列表。</summary>
    public sealed class MetaProgression
    {
        /// <summary>存档版本号：v3 起记录局外金币、升级等级与解锁列表。</summary>
        public const int Version = 3;

        private readonly Dictionary<string, int> _upgrades = new Dictionary<string, int>();
        private readonly HashSet<string> _weapons = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _items = new HashSet<string>(StringComparer.Ordinal);

        public int MetaGold { get; private set; }

        /// <summary>
        /// 从存档 JSON 恢复局外进度。旧版本存档没有这些字段，缺省按 0 / 空处理，
        /// 等价于“没买过任何升级”，不报错也不丢整份存档。
        /// </summary>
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

        /// <summary>序列化为存档 JSON：写全 version/metaGold/upgrades/解锁列表，不做增量合并。</summary>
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

        /// <summary>返回某条升级的已购等级；未购买或 id 为空时为 0。</summary>
        public int LevelOf(string id) => id != null && _upgrades.TryGetValue(id, out var level) ? level : 0;

        /// <summary>增减局外金币；传入负值即扣款，结果下限为 0，不会出现负数余额。</summary>
        public void AddGold(int amount) => MetaGold = Math.Max(0, MetaGold + amount);

        /// <summary>尝试扣款；金额非正或余额不足时返回 false，且余额保持不变。</summary>
        public bool SpendGold(int amount)
        {
            if (amount <= 0 || MetaGold < amount) return false;
            MetaGold -= amount;
            return true;
        }

        /// <summary>
        /// 判断能否购买：定义为空、已满级或金币不足都返回 false，并通过 error 说明原因，
        /// 让调试接口/UI 能直接展示失败原因。
        /// </summary>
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
            // 价格按“当前等级”下标取：0 级买第 1 级用 Prices[0]；长度等于 MaxLevel 由 Validate 保证。
            var price = def.Prices[LevelOf(def.Id)];
            if (MetaGold < price)
            {
                error = $"{def.Id} costs {price}, have {MetaGold}";
                return false;
            }
            return true;
        }

        /// <summary>购买一级：先走 CanBuy 校验，通过后扣当前等级对应的价格并提升等级。</summary>
        public bool TryBuy(UpgradeDef def, out string error)
        {
            if (!CanBuy(def, out error)) return false;
            var level = LevelOf(def.Id);
            MetaGold -= def.Prices[level];
            _upgrades[def.Id] = level + 1;
            return true;
        }

        /// <summary>
        /// 武器是否可用：id 为空视为可用；解锁列表为空时视为全部解锁，
        /// 兼容尚未写入解锁数据的老存档。
        /// </summary>
        public bool IsWeaponUnlocked(string id) => string.IsNullOrEmpty(id) || _weapons.Count == 0 || _weapons.Contains(id);

        /// <summary>记录一把已解锁武器；空 id 忽略，重复解锁无副作用。</summary>
        public void UnlockWeapon(string id)
        {
            if (!string.IsNullOrEmpty(id)) _weapons.Add(id);
        }

        /// <summary>记录一个已解锁道具；空 id 忽略，重复解锁无副作用。</summary>
        public void UnlockItem(string id)
        {
            if (!string.IsNullOrEmpty(id)) _items.Add(id);
        }

        /// <summary>把 JSON 字符串数组里的非空 id 并进目标集合；数组缺失时直接跳过。</summary>
        private static void AddIds(JsonArray array, HashSet<string> target)
        {
            if (array == null) return;
            foreach (var entry in array)
                if (entry is string id && !string.IsNullOrEmpty(id)) target.Add(id);
        }

        /// <summary>把 id 集合转成 JSON 数组；顺序不保证，仅用于写存档。</summary>
        private static JsonArray ToArray(HashSet<string> source)
        {
            var array = new JsonArray();
            foreach (var id in source) array.Add(id);
            return array;
        }
    }
}

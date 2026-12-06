using System;
using System.Collections.Generic;
using Rougelike.Core.Json;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Model
{
    /// <summary>道具效果种类；items.json 的 kind 文本会映射到这里。</summary>
    public enum ItemKind
    {
        Heal,
        ExtraAction,
        /// <summary>吃到后蛇身长度 +1（在尾部追加一节）。</summary>
        GrowBody,
        /// <summary>吃到后玩家攻击力 +amount，跨关时按数量重新加回。</summary>
        Attack
    }

    /// <summary>一件道具的定义：id、显示 key、效果种类与数值；不可变数据，运行时不修改。</summary>
    public sealed class ItemDef
    {
        public string Id;
        public string NameKey;
        public ItemKind Kind;
        public int Amount = 5;
        public int DurationTurns;

        /// <summary>资源 key；Model 只保存 key，具体贴图由表现层用后续任务补上。</summary>
        public string IconKey;

        /// <summary>从 items.json 的单条记录解析；缺省数值沿用定义里的默认值。</summary>
        public static ItemDef FromJson(JsonObject root)
        {
            return new ItemDef
            {
                Id = root.GetString("id"),
                NameKey = root.GetString("nameKey"),
                Kind = ParseKind(root.GetString("kind")),
                Amount = root.GetInt("amount", 5),
                DurationTurns = root.GetInt("durationTurns", 0),
                IconKey = root.GetString("iconKey")
            };
        }

        /// <summary>把 items.json 里的 kind 文本映射成枚举；未知值仍按治疗处理。</summary>
        private static ItemKind ParseKind(string kindText)
        {
            switch ((kindText ?? string.Empty).ToLowerInvariant())
            {
                case "heal": return ItemKind.Heal;
                case "extraaction": return ItemKind.ExtraAction;
                case "grow": return ItemKind.GrowBody;
                case "attack": return ItemKind.Attack;
                default: return ItemKind.Heal;
            }
        }

        /// <summary>校验道具定义：id/nameKey 必填，回血/增长/攻击量至少 1，持续型效果必须有回合数。</summary>
        public string Validate()
        {
            if (string.IsNullOrEmpty(Id)) return "item.id is required";
            if (string.IsNullOrEmpty(NameKey)) return $"{Id}: nameKey is required";
            if (Kind == ItemKind.Heal && Amount < 1) return $"{Id}: heal amount must be >= 1";
            if (Kind == ItemKind.GrowBody && Amount < 1) return $"{Id}: grow amount must be >= 1";
            if (Kind == ItemKind.Attack && Amount < 1) return $"{Id}: attack amount must be >= 1";
            if (Kind == ItemKind.ExtraAction && DurationTurns < 1) return $"{Id}: durationTurns must be >= 1";
            return null;
        }
    }

    /// <summary>items.json 的只读索引：按 id 查道具定义，加载时校验并拒绝重复 id。</summary>
    public sealed class ItemDatabase
    {
        private readonly Dictionary<string, ItemDef> _byId = new Dictionary<string, ItemDef>();

        /// <summary>从 items.json 文本加载；解析或校验失败时返回 null 并给出错误。</summary>
        public static ItemDatabase Load(string json, out string error)
        {
            error = null;
            var database = new ItemDatabase();
            JsonArray entries;
            try
            {
                entries = J.ParseObject(json).GetArray("items");
            }
            catch (Exception ex)
            {
                error = $"items.json: {ex.Message}";
                return null;
            }

            if (entries == null)
            {
                error = "items.json: missing 'items' array";
                return null;
            }

            foreach (var entry in entries)
            {
                var obj = entry as JsonObject;
                if (obj == null) continue;
                var def = ItemDef.FromJson(obj);
                var invalid = def.Validate();
                if (invalid != null)
                {
                    error = invalid;
                    return null;
                }
                if (database._byId.ContainsKey(def.Id))
                {
                    error = $"items.json: duplicate id '{def.Id}'";
                    return null;
                }
                database._byId[def.Id] = def;
            }
            return database;
        }

        /// <summary>按 id 查道具；id 为 null 时按空串处理。</summary>
        public bool TryGet(string id, out ItemDef def) => _byId.TryGetValue(id ?? string.Empty, out def);

        /// <summary>所有已加载的道具定义。</summary>
        public IEnumerable<ItemDef> All => _byId.Values;
    }

    /// <summary>掉在地板上的道具；蛇头走进该格即拾取。</summary>
    public sealed class Pickup
    {
        /// <summary>在指定格子上登记一件掉落道具。</summary>
        public Pickup(string itemId, Cell position)
        {
            ItemId = itemId;
            Position = position;
        }

        public string ItemId { get; }
        public Cell Position { get; }
    }
}

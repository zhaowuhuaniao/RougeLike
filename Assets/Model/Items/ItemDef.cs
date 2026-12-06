using System;
using System.Collections.Generic;
using Rougelike.Core.Json;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Model
{
    /// <summary>道具效果种类；items.json 的 kind 文本会映射到这里，同时用于旧数据合成 effects。</summary>
    public enum ItemKind
    {
        Heal,
        ExtraAction,
        /// <summary>吃到后蛇身长度 +1（在尾部追加一节）。</summary>
        GrowBody,
        /// <summary>吃到后玩家攻击力 +amount，跨关时按数量重新加回。</summary>
        Attack
    }

    /// <summary>道具的使用方式：拾取即用、进背包（当前未实现背包）或永久被动。</summary>
    public enum ItemUseMode
    {
        /// <summary>拾取时立刻执行 OnPickup 与 OnUse，消耗后不写入永久 ItemCounts。</summary>
        AutoUse,
        /// <summary>进背包，等玩家主动使用；背包系统尚未实现。</summary>
        Inventory,
        /// <summary>拾取后只执行 OnPickup（例如永久攻击加成），并登记进 ItemCounts。</summary>
        Passive
    }

    /// <summary>
    /// 一件道具的定义：id、显示 key、效果列表与使用方式；不可变数据，运行时不修改。
    /// effects 是执行真相；kind 只用于旧数据兼容与数值表结构。
    /// </summary>
    public sealed class ItemDef
    {
        public string Id;
        public string NameKey;
        public ItemKind Kind;
        public int Amount = 5;
        public int DurationTurns;

        /// <summary>资源 key；Model 只保存 key，具体贴图由表现层用后续任务补上。</summary>
        public string IconKey;

        /// <summary>数据驱动的效果列表；JSON 缺 effects 时按 kind 合成等价效果。</summary>
        public List<EffectDef> Effects = new List<EffectDef>();

        /// <summary>使用方式；缺省时攻击道具为 Passive，其余为 AutoUse。</summary>
        public ItemUseMode UseMode = ItemUseMode.AutoUse;

        /// <summary>稀有度；可空，当前不参与规则。</summary>
        public string Rarity;

        /// <summary>
        /// 每件道具提供的永久攻击加成（stat/attack 且非持续）。
        /// 跨关重建时按 ItemCounts 用它重算 <see cref="RunState.ItemAttackBonus"/>。
        /// </summary>
        public int PermanentAttackBonus
        {
            get
            {
                var total = 0;
                foreach (var effect in Effects)
                {
                    if (effect == null) continue;
                    if (!string.Equals(effect.Type, EffectTypes.Stat, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!string.Equals(effect.Stat, "attack", StringComparison.OrdinalIgnoreCase)) continue;
                    if (effect.DurationTurns > 0) continue;
                    total += effect.Amount;
                }
                return total;
            }
        }

        /// <summary>
        /// 从 items.json 的单条记录解析；缺省数值沿用定义里的默认值。
        /// effects 缺失或为空时按 kind 合成旧语义，保证旧 JSON 仍可直接运行。
        /// </summary>
        public static ItemDef FromJson(JsonObject root)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            var def = new ItemDef
            {
                Id = root.GetString("id"),
                NameKey = root.GetString("nameKey"),
                Kind = ParseKind(root.GetString("kind")),
                Amount = root.GetInt("amount", 5),
                DurationTurns = root.GetInt("durationTurns", 0),
                IconKey = root.GetString("iconKey"),
                Rarity = root.GetString("rarity")
            };
            def.UseMode = ParseUseMode(root.GetString("useMode"), def.Kind);

            var effects = root.GetArray("effects");
            if (effects != null)
            {
                foreach (var entry in effects)
                {
                    if (!(entry is JsonObject effectObject))
                        throw new FormatException("items.json: each effect must be an object");
                    def.Effects.Add(EffectDef.FromJson(effectObject));
                }
            }
            // 旧 JSON 没有 effects：按 kind 生成完全等价的旧行为。
            if (def.Effects.Count == 0) def.Effects.AddRange(CreateLegacyEffects(def));
            return def;
        }

        /// <summary>按 kind 合成旧效果：heal / extraAction / grow / attack 四种映射。</summary>
        private static IEnumerable<EffectDef> CreateLegacyEffects(ItemDef def)
        {
            switch (def.Kind)
            {
                case ItemKind.Heal:
                    yield return new EffectDef
                    {
                        Id = $"{def.Id}.heal", Type = EffectTypes.Heal, Trigger = EffectTrigger.OnUse,
                        Target = EffectTarget.Self, Amount = def.Amount
                    };
                    break;
                case ItemKind.ExtraAction:
                    yield return new EffectDef
                    {
                        Id = $"{def.Id}.grant-action", Type = EffectTypes.GrantAction, Trigger = EffectTrigger.OnUse,
                        Target = EffectTarget.Self, DurationTurns = def.DurationTurns
                    };
                    break;
                case ItemKind.GrowBody:
                    yield return new EffectDef
                    {
                        Id = $"{def.Id}.grow-body", Type = EffectTypes.GrowBody, Trigger = EffectTrigger.OnUse,
                        Target = EffectTarget.Self, Amount = def.Amount
                    };
                    break;
                case ItemKind.Attack:
                    yield return new EffectDef
                    {
                        Id = $"{def.Id}.attack", Type = EffectTypes.Stat, Trigger = EffectTrigger.OnPickup,
                        Target = EffectTarget.Self, Stat = "attack", Amount = def.Amount
                    };
                    break;
            }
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

        /// <summary>
        /// 解析 useMode；缺省时攻击道具按 Passive、其它按 AutoUse。
        /// 未知值抛 FormatException，避免拼错后默默按 AutoUse 处理。
        /// </summary>
        private static ItemUseMode ParseUseMode(string text, ItemKind kind)
        {
            if (string.IsNullOrWhiteSpace(text))
                return kind == ItemKind.Attack ? ItemUseMode.Passive : ItemUseMode.AutoUse;
            switch (text.Trim().ToLowerInvariant())
            {
                case "autouse": return ItemUseMode.AutoUse;
                case "inventory": return ItemUseMode.Inventory;
                case "passive": return ItemUseMode.Passive;
                default: throw new FormatException($"unknown item useMode '{text}'");
            }
        }

        /// <summary>
        /// 校验道具定义：id/nameKey 必填，旧 kind 的数值约束保持，effects 逐条校验。
        /// </summary>
        public string Validate()
        {
            if (string.IsNullOrEmpty(Id)) return "item.id is required";
            if (string.IsNullOrEmpty(NameKey)) return $"{Id}: nameKey is required";
            if (Kind == ItemKind.Heal && Amount < 1) return $"{Id}: heal amount must be >= 1";
            if (Kind == ItemKind.GrowBody && Amount < 1) return $"{Id}: grow amount must be >= 1";
            if (Kind == ItemKind.Attack && Amount < 1) return $"{Id}: attack amount must be >= 1";
            if (Kind == ItemKind.ExtraAction && DurationTurns < 1) return $"{Id}: durationTurns must be >= 1";
            if (Effects.Count == 0) return $"{Id}: at least one effect is required";
            for (var i = 0; i < Effects.Count; i++)
            {
                var invalid = Effects[i].Validate();
                if (invalid != null) return $"{Id}: effect {i}: {invalid}";
            }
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
                ItemDef def;
                try
                {
                    def = ItemDef.FromJson(obj);
                }
                catch (Exception ex)
                {
                    error = $"items.json: {ex.Message}";
                    return null;
                }
                var invalid = def.Validate();
                if (invalid != null)
                {
                    error = invalid;
                    return null;
                }
                // 内容加载阶段就确认 Handler 存在，避免运行到拾取时才报“未注册类型”。
                foreach (var effect in def.Effects)
                {
                    if (EffectRegistry.Default.TryGet(effect.Type, out _)) continue;
                    error = $"{def.Id}: unregistered effect type '{effect.Type}'";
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

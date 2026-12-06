using System.Collections.Generic;
using Rougelike.Core.Json;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Model
{
    /// <summary>被动装备，放置在身体某一节的装备槽中。</summary>
    public sealed class EquipmentDef
    {
        public string Id;
        public string NameKey;
        public int Attack;
        public int Defense;

        /// <summary>校验装备定义：id/nameKey 必填，攻击与防御加成不得为负。</summary>
        public string Validate()
        {
            if (string.IsNullOrEmpty(Id)) return "equipment.id is required";
            if (string.IsNullOrEmpty(NameKey)) return $"{Id}: nameKey is required";
            if (Attack < 0 || Defense < 0) return $"{Id}: bonuses must be >= 0";
            return null;
        }
    }

    /// <summary>equipment.json 的只读索引：按 id 查装备定义，加载时完成校验与去重。</summary>
    public sealed class EquipmentDatabase
    {
        private readonly Dictionary<string, EquipmentDef> _byId = new Dictionary<string, EquipmentDef>();

        /// <summary>从 equipment.json 文本加载；任何解析或校验失败都返回 null 并给出错误。</summary>
        public static EquipmentDatabase Load(string json, out string error)
        {
            error = null;
            var database = new EquipmentDatabase();
            JsonArray entries;
            try
            {
                entries = J.ParseObject(json).GetArray("equipment");
            }
            catch (System.Exception ex)
            {
                error = $"equipment.json: {ex.Message}";
                return null;
            }

            if (entries == null)
            {
                error = "equipment.json: missing 'equipment' array";
                return null;
            }

            foreach (var entry in entries)
            {
                var obj = entry as JsonObject;
                if (obj == null) continue;
                var def = new EquipmentDef
                {
                    Id = obj.GetString("id"),
                    NameKey = obj.GetString("nameKey"),
                    Attack = obj.GetInt("attack", 0),
                    Defense = obj.GetInt("defense", 0)
                };
                var invalid = def.Validate();
                if (invalid != null)
                {
                    error = invalid;
                    return null;
                }
                if (database._byId.ContainsKey(def.Id))
                {
                    error = $"equipment.json: duplicate id '{def.Id}'";
                    return null;
                }
                database._byId[def.Id] = def;
            }
            return database;
        }

        /// <summary>按 id 查装备；id 为 null 时按空串处理，查不到返回 false。</summary>
        public bool TryGet(string id, out EquipmentDef def) => _byId.TryGetValue(id ?? string.Empty, out def);

        /// <summary>所有已加载的装备定义。</summary>
        public IEnumerable<EquipmentDef> All => _byId.Values;
    }

    /// <summary>按身体节槽位装备，并重算该角色的被动加成。</summary>
    public static class EquipmentService
    {
        /// <summary>
        /// 把装备装到指定身体节：索引越界或装备不存在都返回 false；
        /// 装上后立刻重算该角色的被动加成，保证下一 tick 用的是新数值。
        /// </summary>
        public static bool Equip(Actor actor, int segmentIndex, string equipmentId, EquipmentDatabase database)
        {
            if (actor?.Body == null || database == null) return false;
            if (segmentIndex < 0 || segmentIndex >= actor.Body.Count) return false;
            if (!database.TryGet(equipmentId, out _)) return false;

            actor.Body.Segments[segmentIndex].EquipmentId = equipmentId;
            actor.RecomputeEquipment(database);
            return true;
        }

        /// <summary>按当前各节装备重算被动加成；actor 为 null 时安全地什么都不做。</summary>
        public static void RecomputeAll(Actor actor, EquipmentDatabase database)
            => actor?.RecomputeEquipment(database);
    }
}

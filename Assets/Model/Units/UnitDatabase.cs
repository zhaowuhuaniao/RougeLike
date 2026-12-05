using System;
using System.Collections.Generic;
using Rougelike.Core.Json;
using Rougelike.Model.Ai;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Model
{
    /// <summary>可选的单位定义，供需要数据驱动数值或行为的敌人使用。</summary>
    public sealed class UnitDef
    {
        public string Id;
        public string NameKey;
        public int? Hp;
        public int? Attack;
        public string Weapon;
        public int Size = 1;

        /// <summary>每回合积累的移动点数：0.5 = 两回合走一格，1.0 = 每回合走一格。</summary>
        public double MoveSpeed = 1.0;

        /// <summary>出手（命中或落空）后要待机的环境阶段数。</summary>
        public int Recovery;

        public string BehaviorId;
        public BtNode Behavior;

        public string Validate(BehaviorLibrary behaviors)
        {
            if (string.IsNullOrEmpty(Id)) return "units.json: a unit is missing 'id'";
            if (Hp.HasValue && Hp.Value < 1) return $"units.json: '{Id}' hp must be >= 1";
            if (Attack.HasValue && Attack.Value < 0) return $"units.json: '{Id}' attack must be >= 0";
            if (MoveSpeed <= 0 || MoveSpeed > 4) return $"units.json: '{Id}' moveSpeed must be > 0 and <= 4";
            if (Recovery < 0 || Recovery > 10) return $"units.json: '{Id}' recovery must be 0..10";
            if (string.IsNullOrEmpty(BehaviorId)) return $"units.json: '{Id}' needs 'behavior'";
            if (behaviors == null || !behaviors.Contains(BehaviorId))
                return $"units.json: '{Id}' references unknown behavior '{BehaviorId}'";
            return null;
        }
    }

    public sealed class UnitDatabase
    {
        private readonly Dictionary<string, UnitDef> _byId = new Dictionary<string, UnitDef>(StringComparer.Ordinal);

        public bool TryGet(string id, out UnitDef def) => _byId.TryGetValue(id ?? string.Empty, out def);

        public bool Contains(string id) => !string.IsNullOrEmpty(id) && _byId.ContainsKey(id);

        public IEnumerable<UnitDef> All => _byId.Values;

        public int Count => _byId.Count;

        public static UnitDatabase Load(string json, BehaviorLibrary behaviors, out string error)
        {
            error = null;
            var database = new UnitDatabase();
            JsonArray entries;
            try
            {
                entries = J.ParseObject(json).GetArray("units");
            }
            catch (Exception ex)
            {
                error = $"units.json: {ex.Message}";
                return null;
            }

            if (entries == null)
            {
                error = "units.json: missing 'units' array";
                return null;
            }

            foreach (var entry in entries)
            {
                if (entry is not JsonObject obj) continue;
                var def = new UnitDef
                {
                    Id = obj.GetString("id"),
                    NameKey = obj.GetString("nameKey"),
                    BehaviorId = obj.GetString("behavior"),
                    Weapon = obj.GetString("weapon"),
                    Size = Math.Max(1, obj.GetInt("size", 1)),
                    MoveSpeed = obj.GetDouble("moveSpeed", 1.0),
                    Recovery = obj.GetInt("recovery", 0)
                };
                if (obj.ContainsKey("hp")) def.Hp = obj.GetInt("hp", 0);
                if (obj.ContainsKey("attack")) def.Attack = obj.GetInt("attack", 0);

                var invalid = def.Validate(behaviors);
                if (invalid != null)
                {
                    error = invalid;
                    return null;
                }
                if (database._byId.ContainsKey(def.Id))
                {
                    error = $"units.json: duplicate unit id '{def.Id}'";
                    return null;
                }
                if (!string.IsNullOrEmpty(def.BehaviorId)) behaviors.TryGet(def.BehaviorId, out def.Behavior);
                database._byId[def.Id] = def;
            }

            return database;
        }
    }
}

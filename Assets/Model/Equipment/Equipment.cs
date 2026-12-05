using System.Collections.Generic;
using Rougelike.Core.Json;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Model
{
    /// <summary>Passive equipment that sits in a body segment's slot.</summary>
    public sealed class EquipmentDef
    {
        public string Id;
        public string NameKey;
        public int Attack;
        public int Defense;

        public string Validate()
        {
            if (string.IsNullOrEmpty(Id)) return "equipment.id is required";
            if (string.IsNullOrEmpty(NameKey)) return $"{Id}: nameKey is required";
            if (Attack < 0 || Defense < 0) return $"{Id}: bonuses must be >= 0";
            return null;
        }
    }

    public sealed class EquipmentDatabase
    {
        private readonly Dictionary<string, EquipmentDef> _byId = new Dictionary<string, EquipmentDef>();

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

        public bool TryGet(string id, out EquipmentDef def) => _byId.TryGetValue(id ?? string.Empty, out def);

        public IEnumerable<EquipmentDef> All => _byId.Values;
    }

    /// <summary>Equips by segment slot and recomputes the actor's passive bonuses.</summary>
    public static class EquipmentService
    {
        public static bool Equip(Actor actor, int segmentIndex, string equipmentId, EquipmentDatabase database)
        {
            if (actor?.Body == null || database == null) return false;
            if (segmentIndex < 0 || segmentIndex >= actor.Body.Count) return false;
            if (!database.TryGet(equipmentId, out _)) return false;

            actor.Body.Segments[segmentIndex].EquipmentId = equipmentId;
            actor.RecomputeEquipment(database);
            return true;
        }

        public static void RecomputeAll(Actor actor, EquipmentDatabase database)
            => actor?.RecomputeEquipment(database);
    }
}

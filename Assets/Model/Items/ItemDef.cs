using System;
using System.Collections.Generic;
using Rougelike.Core.Json;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Model
{
    public enum ItemKind
    {
        Heal,
        ExtraAction
    }

    public sealed class ItemDef
    {
        public string Id;
        public string NameKey;
        public ItemKind Kind;
        public int Amount = 5;
        public int DurationTurns;

        public static ItemDef FromJson(JsonObject root)
        {
            var kindText = root.GetString("kind");
            var kind = ItemKind.Heal;
            if (!string.IsNullOrEmpty(kindText) && !Enum.TryParse(kindText, true, out kind))
                kind = ItemKind.Heal;

            return new ItemDef
            {
                Id = root.GetString("id"),
                NameKey = root.GetString("nameKey"),
                Kind = kind,
                Amount = root.GetInt("amount", 5),
                DurationTurns = root.GetInt("durationTurns", 0)
            };
        }

        public string Validate()
        {
            if (string.IsNullOrEmpty(Id)) return "item.id is required";
            if (string.IsNullOrEmpty(NameKey)) return $"{Id}: nameKey is required";
            if (Kind == ItemKind.Heal && Amount < 1) return $"{Id}: heal amount must be >= 1";
            if (Kind == ItemKind.ExtraAction && DurationTurns < 1) return $"{Id}: durationTurns must be >= 1";
            return null;
        }
    }

    public sealed class ItemDatabase
    {
        private readonly Dictionary<string, ItemDef> _byId = new Dictionary<string, ItemDef>();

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

        public bool TryGet(string id, out ItemDef def) => _byId.TryGetValue(id ?? string.Empty, out def);

        public IEnumerable<ItemDef> All => _byId.Values;
    }

    /// <summary>An item lying on the floor; the head consumes it by stepping onto the cell.</summary>
    public sealed class Pickup
    {
        public Pickup(string itemId, Cell position)
        {
            ItemId = itemId;
            Position = position;
        }

        public string ItemId { get; }
        public Cell Position { get; }
    }
}

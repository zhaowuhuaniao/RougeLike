using System.Collections.Generic;
using System.IO;
using Rougelike.Core.Json;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Model
{
    /// <summary>来自 Content/data/weapons.json 的全部武器，按 id 查找。</summary>
    public sealed class WeaponDatabase
    {
        private readonly Dictionary<string, WeaponDef> _byId = new Dictionary<string, WeaponDef>();

        public static WeaponDatabase Load(string json, out string error)
        {
            error = null;
            var database = new WeaponDatabase();
            JsonArray weapons;
            try
            {
                weapons = J.ParseObject(json).GetArray("weapons");
            }
            catch (System.Exception ex)
            {
                error = $"weapons.json: {ex.Message}";
                return null;
            }

            if (weapons == null)
            {
                error = "weapons.json: missing 'weapons' array";
                return null;
            }

            foreach (var entry in weapons)
            {
                var def = WeaponDef.FromJson(entry as JsonObject);
                var invalid = def.Validate();
                if (invalid != null)
                {
                    error = invalid;
                    return null;
                }
                if (database._byId.ContainsKey(def.Id))
                {
                    error = $"weapons.json: duplicate id '{def.Id}'";
                    return null;
                }
                database._byId[def.Id] = def;
            }

            return database;
        }

        public static WeaponDatabase LoadFromFile(string path, out string error)
        {
            if (!File.Exists(path))
            {
                error = $"missing weapons file: {path}";
                return null;
            }
            return Load(File.ReadAllText(path), out error);
        }

        public bool TryGet(string id, out WeaponDef def) => _byId.TryGetValue(id ?? string.Empty, out def);

        public IEnumerable<WeaponDef> All => _byId.Values;
    }
}

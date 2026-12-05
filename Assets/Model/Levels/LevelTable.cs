using System;
using System.Collections.Generic;
using Rougelike.Core.Json;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Model
{
    public sealed class EnemySpawn
    {
        public int X;
        public int Y;
        public string WeaponId;
        public bool Boss;
        public int Size = 1;
        public string UnitId;
    }

    /// <summary>One authored map from Content/data/levels.json.</summary>
    public sealed class PickupSpawn
    {
        public string ItemId;
        public int X;
        public int Y;
    }

    public sealed class LevelDef
    {
        public string Id;
        public string Chapter;
        public bool Boss;
        public string[] Rows;
        public int PlayerX;
        public int PlayerY;
        public List<EnemySpawn> Enemies = new List<EnemySpawn>();
        public List<PickupSpawn> Items = new List<PickupSpawn>();

        public int Width => Rows.Length == 0 ? 0 : Rows[0].Length;
        public int Height => Rows.Length;

        public static LevelDef FromJson(JsonObject root)
        {
            var level = new LevelDef
            {
                Id = root.GetString("id"),
                Chapter = root.GetString("chapter"),
                Boss = root.GetBool("boss")
            };

            var rows = root.GetArray("rows");
            if (rows != null)
            {
                level.Rows = new string[rows.Count];
                for (var i = 0; i < rows.Count; i++) level.Rows[i] = rows[i] as string ?? string.Empty;
            }
            else
            {
                level.Rows = new string[0];
            }

            var player = root.GetObject("player");
            level.PlayerX = player?.GetInt("x", -1) ?? -1;
            level.PlayerY = player?.GetInt("y", -1) ?? -1;

var items = root.GetArray("items");
            if (items != null)
            {
                foreach (var entry in items)
                {
                    var spawn = entry as JsonObject;
                    if (spawn == null) continue;
                    level.Items.Add(new PickupSpawn
                    {
                        ItemId = spawn.GetString("id"),
                        X = spawn.GetInt("x", -1),
                        Y = spawn.GetInt("y", -1)
                    });
                }
            }

            var enemies = root.GetArray("enemies");
            if (enemies != null)
            {
                foreach (var entry in enemies)
                {
                    var spawn = entry as JsonObject;
                    if (spawn == null) continue;
                    level.Enemies.Add(new EnemySpawn
                    {
                        X = spawn.GetInt("x", -1),
                        Y = spawn.GetInt("y", -1),
                        WeaponId = spawn.GetString("weapon"),
                        Boss = spawn.GetBool("boss"),
                        Size = spawn.GetInt("size", 1),
                        UnitId = spawn.GetString("unit")
                    });
                }
            }

            return level;
        }

        public string Validate()
        {
            if (string.IsNullOrEmpty(Id)) return "level.id is required";
            if (string.IsNullOrEmpty(Chapter)) return $"{Id}: chapter is required";
            if (Rows == null || Rows.Length == 0) return $"{Id}: rows are required";

            var width = Rows[0].Length;
            for (var y = 0; y < Rows.Length; y++)
            {
                if (Rows[y].Length != width) return $"{Id}: row {y} is {Rows[y].Length} wide, expected {width}";
                foreach (var c in Rows[y])
                    if (c != '#' && c != '.') return $"{Id}: row {y} contains '{c}' (only '#' and '.' allowed)";
            }

            if (!IsFloor(PlayerX, PlayerY)) return $"{Id}: player spawn ({PlayerX},{PlayerY}) is not floor";
for (var i = 0; i < Items.Count; i++)
            {
                var item = Items[i];
                if (!IsFloor(item.X, item.Y)) return $"{Id}: item {i} at ({item.X},{item.Y}) is not floor";
                if (string.IsNullOrEmpty(item.ItemId)) return $"{Id}: item {i} needs an id";
            }

            for (var i = 0; i < Enemies.Count; i++)
            {
                var boss = Enemies[i];
                if (boss.Size < 1) return $"{Id}: enemy {i} size must be >= 1";
                if (!boss.Boss && boss.Size > 1) return $"{Id}: enemy {i} has size but is not a boss";
                for (var dy = 0; dy < boss.Size; dy++)
                {
                    for (var dx = 0; dx < boss.Size; dx++)
                    {
                        var cellX = boss.X + dx;
                        var cellY = boss.Y + dy;
                        if (!IsFloor(cellX, cellY)) return $"{Id}: boss footprint ({cellX},{cellY}) is not floor";
                        if (cellX == PlayerX && cellY == PlayerY) return $"{Id}: boss footprint overlaps the player spawn";
                    }
                }
            }
            for (var i = 0; i < Enemies.Count; i++)
            {
                var spawn = Enemies[i];
                if (!IsFloor(spawn.X, spawn.Y)) return $"{Id}: enemy {i} spawn ({spawn.X},{spawn.Y}) is not floor";
                if (string.IsNullOrEmpty(spawn.WeaponId)) return $"{Id}: enemy {i} needs a weapon id";
            }

            return null;
        }

        public bool IsFloor(int x, int y)
        {
            if (y < 0 || y >= Rows.Length) return false;
            if (x < 0 || x >= Rows[y].Length) return false;
            return Rows[y][x] == '.';
        }
    }

    public sealed class LevelTable
    {
        private readonly Dictionary<string, LevelDef> _byId = new Dictionary<string, LevelDef>();

        public static LevelTable Load(string json, out string error)
        {
            error = null;
            var table = new LevelTable();
            JsonArray levels;
            try
            {
                levels = J.ParseObject(json).GetArray("levels");
            }
            catch (Exception ex)
            {
                error = $"levels.json: {ex.Message}";
                return null;
            }

            if (levels == null)
            {
                error = "levels.json: missing 'levels' array";
                return null;
            }

            foreach (var entry in levels)
            {
                var level = LevelDef.FromJson(entry as JsonObject);
                var invalid = level.Validate();
                if (invalid != null)
                {
                    error = invalid;
                    return null;
                }
                if (table._byId.ContainsKey(level.Id))
                {
                    error = $"levels.json: duplicate level id '{level.Id}'";
                    return null;
                }
                table._byId[level.Id] = level;
            }

            return table;
        }

        public bool TryGet(string id, out LevelDef level) => _byId.TryGetValue(id ?? string.Empty, out level);

        public IEnumerable<LevelDef> All => _byId.Values;

        public int Count => _byId.Count;
    }

    public sealed class ChapterDef
    {
        public string Id;
        public string NameKey;
        public List<string> Levels = new List<string>();
        public List<string> Next = new List<string>();
        public bool IsFinal;
        public string EndingKey;

        public static ChapterDef FromJson(JsonObject root)
        {
            var chapter = new ChapterDef
            {
                Id = root.GetString("id"),
                NameKey = root.GetString("nameKey"),
                IsFinal = root.GetBool("isFinal"),
                EndingKey = root.GetString("endingKey")
            };

            var levels = root.GetArray("levels");
            if (levels != null)
                foreach (var entry in levels)
                    if (entry is string id) chapter.Levels.Add(id);

            var next = root.GetArray("next");
            if (next != null)
                foreach (var entry in next)
                    if (entry is string id) chapter.Next.Add(id);

            return chapter;
        }

        public string Validate()
        {
            if (string.IsNullOrEmpty(Id)) return "chapter.id is required";
            if (Levels.Count == 0) return $"{Id}: needs at least one level";
            if (IsFinal)
            {
                if (string.IsNullOrEmpty(EndingKey)) return $"{Id}: final chapter needs endingKey";
                if (Next.Count != 0) return $"{Id}: final chapter cannot have 'next'";
            }
            else if (Next.Count == 0)
            {
                return $"{Id}: non-final chapter needs a 'next'";
            }
            return null;
        }
    }

    public sealed class ChapterTable
    {
        private readonly Dictionary<string, ChapterDef> _byId = new Dictionary<string, ChapterDef>();

        public static ChapterTable Load(string json, out string error)
        {
            error = null;
            var table = new ChapterTable();
            JsonArray chapters;
            try
            {
                chapters = J.ParseObject(json).GetArray("chapters");
            }
            catch (Exception ex)
            {
                error = $"chapters.json: {ex.Message}";
                return null;
            }

            if (chapters == null)
            {
                error = "chapters.json: missing 'chapters' array";
                return null;
            }

            foreach (var entry in chapters)
            {
                var chapter = ChapterDef.FromJson(entry as JsonObject);
                var invalid = chapter.Validate();
                if (invalid != null)
                {
                    error = invalid;
                    return null;
                }
                if (table._byId.ContainsKey(chapter.Id))
                {
                    error = $"chapters.json: duplicate chapter id '{chapter.Id}'";
                    return null;
                }
                table._byId[chapter.Id] = chapter;
            }

            return table;
        }

        public bool TryGet(string id, out ChapterDef chapter) => _byId.TryGetValue(id ?? string.Empty, out chapter);

        public IEnumerable<ChapterDef> All => _byId.Values;

        public int Count => _byId.Count;
    }
}

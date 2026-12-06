using System;
using System.Collections.Generic;
using Rougelike.Core.Json;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Model
{
    /// <summary>levels.json 的一条敌人出生记录：格子坐标 + 单位 id（决定数值与行为树）。</summary>
    public sealed class EnemySpawn
    {
        public int X;
        public int Y;
        public string UnitId;
    }

    /// <summary>levels.json 的一条道具出生记录：道具 id + 格子坐标。</summary>
    public sealed class PickupSpawn
    {
        public string ItemId;
        public int X;
        public int Y;
    }

    /// <summary>levels.json 的一条地上武器记录：武器 id + 格子坐标（开局房间可捡起交换）。</summary>
    public sealed class WeaponSpawn
    {
        public string WeaponId;
        public int X;
        public int Y;
    }

    /// <summary>levels.json 里的一张手写地图：字符行、玩家出生点与敌人/道具/武器出生列表。</summary>
    public sealed class LevelDef
    {
        public string Id;
        public string Chapter;
        public string[] Rows;
        public int PlayerX;
        public int PlayerY;
        public List<EnemySpawn> Enemies = new List<EnemySpawn>();
        public List<PickupSpawn> Items = new List<PickupSpawn>();

        /// <summary>地上的武器；蛇头踩到该格时与手上武器交换。</summary>
        public List<WeaponSpawn> WeaponPickups = new List<WeaponSpawn>();

        /// <summary>传送门坐标；可空。房间靠它直接开局，不依赖击杀开门。</summary>
        public int? PortalX { get; set; }
        public int? PortalY { get; set; }

        /// <summary>是否配置了传送门；x 与 y 必须同时存在，合法性由 Validate 检查。</summary>
        public bool HasPortal => PortalX.HasValue && PortalY.HasValue;

        public int Width => Rows.Length == 0 ? 0 : Rows[0].Length;
        public int Height => Rows.Length;

        /// <summary>把一条 levels.json 记录解析成关卡定义；缺字段先填空值，合法性交给 <see cref="Validate"/>。</summary>
        public static LevelDef FromJson(JsonObject root)
        {
            var level = new LevelDef
            {
                Id = root.GetString("id"),
                Chapter = root.GetString("chapter"),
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
                        UnitId = spawn.GetString("unit")
                    });
                }
            }

            // 传送门是可选的；只要出现 portal 对象，缺 x/y 就填 -1，交给 Validate 报错，
            // 不静默当作“没有传送门”，否则房间会变成永远走不出去的死路。
            var portal = root.GetObject("portal");
            if (portal != null)
            {
                level.PortalX = portal.GetInt("x", -1);
                level.PortalY = portal.GetInt("y", -1);
            }

            var weaponPickups = root.GetArray("weaponPickups");
            if (weaponPickups != null)
            {
                foreach (var entry in weaponPickups)
                {
                    var spawn = entry as JsonObject;
                    if (spawn == null) continue;
                    level.WeaponPickups.Add(new WeaponSpawn
                    {
                        WeaponId = spawn.GetString("id"),
                        X = spawn.GetInt("x", -1),
                        Y = spawn.GetInt("y", -1)
                    });
                }
            }

            return level;
        }

        /// <summary>
        /// 校验关卡是否可用：id/章节非空、行存在且等宽、字符只有 '#' 与 '.'、
        /// 玩家/道具/敌人/地上武器出生点都落在 '.' 地板上；传送门同样必须在
        /// 地板上且不与玩家出生点重叠。返回 null 表示通过，否则返回错误文本。
        /// </summary>
        public string Validate()
        {
            if (string.IsNullOrEmpty(Id)) return "level.id is required";
            if (string.IsNullOrEmpty(Chapter)) return $"{Id}: chapter is required";
            if (Rows == null || Rows.Length == 0) return $"{Id}: rows are required";

            var width = Rows[0].Length;
            // 所有行必须等宽：宽度取自第一行，后续行用于建 Board 时不能再变。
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

            // 传送门：x/y 必须同时出现；在地板上，且不能和玩家出生点重叠。
            if (PortalX.HasValue != PortalY.HasValue)
                return $"{Id}: portal needs both x and y";
            if (HasPortal)
            {
                if (!IsFloor(PortalX.Value, PortalY.Value))
                    return $"{Id}: portal ({PortalX.Value},{PortalY.Value}) is not floor";
                if (PortalX.Value == PlayerX && PortalY.Value == PlayerY)
                    return $"{Id}: portal overlaps the player spawn";
            }

            // 地上武器：必须在地板上、id 非空，且不与玩家出生点重叠。
            for (var i = 0; i < WeaponPickups.Count; i++)
            {
                var weapon = WeaponPickups[i];
                if (!IsFloor(weapon.X, weapon.Y))
                    return $"{Id}: weapon {i} at ({weapon.X},{weapon.Y}) is not floor";
                if (string.IsNullOrEmpty(weapon.WeaponId))
                    return $"{Id}: weapon {i} needs an id";
                if (weapon.X == PlayerX && weapon.Y == PlayerY)
                    return $"{Id}: weapon {i} overlaps the player spawn";
            }

            for (var i = 0; i < Enemies.Count; i++)
            {
                var spawn = Enemies[i];
                if (!IsFloor(spawn.X, spawn.Y)) return $"{Id}: enemy {i} spawn ({spawn.X},{spawn.Y}) is not floor";
                if (string.IsNullOrEmpty(spawn.UnitId)) return $"{Id}: enemy {i} needs a unit id";
            }

            return null;
        }

        /// <summary>坐标是否在地图范围内且为可走地板（'.'）；越界按 false 处理。</summary>
        public bool IsFloor(int x, int y)
        {
            if (y < 0 || y >= Rows.Length) return false;
            if (x < 0 || x >= Rows[y].Length) return false;
            return Rows[y][x] == '.';
        }
    }

    /// <summary>按 id 索引的关卡表；加载时逐关校验，不保留非法关卡。</summary>
    public sealed class LevelTable
    {
        private readonly Dictionary<string, LevelDef> _byId = new Dictionary<string, LevelDef>();

        /// <summary>
        /// 解析并逐关校验 levels.json。任何一关非法（含重复 id）都返回 null 并写出 error，
        /// 不产出“部分可用”的表，避免内容有错却照常开局。
        /// </summary>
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

        /// <summary>按 id 取关卡；id 为 null 时按空串查表，取不到返回 false。</summary>
        public bool TryGet(string id, out LevelDef level) => _byId.TryGetValue(id ?? string.Empty, out level);

        public IEnumerable<LevelDef> All => _byId.Values;

        public int Count => _byId.Count;
    }

    /// <summary>chapters.json 里的一个章节：关卡顺序、后继章节，以及终章结局文案 key。</summary>
    public sealed class ChapterDef
    {
        public string Id;
        public string NameKey;
        public List<string> Levels = new List<string>();
        public List<string> Next = new List<string>();
        public bool IsFinal;
        public string EndingKey;

        /// <summary>把一条 chapters.json 记录解析成章节定义；levels/next 里的非字符串元素直接忽略。</summary>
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

        /// <summary>
        /// 校验章节：id 非空、至少一张关卡；终章必须有 endingKey 且不能有 next，
        /// 非终章必须有 next。返回 null 表示通过，否则返回错误文本。
        /// </summary>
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

    /// <summary>按 id 索引的章节表；加载时逐章校验，不保留非法章节。</summary>
    public sealed class ChapterTable
    {
        private readonly Dictionary<string, ChapterDef> _byId = new Dictionary<string, ChapterDef>();

        /// <summary>解析并逐章校验 chapters.json；任一章非法（含重复 id）都返回 null 并写出 error。</summary>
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

        /// <summary>按 id 取章节；id 为 null 时按空串查表，取不到返回 false。</summary>
        public bool TryGet(string id, out ChapterDef chapter) => _byId.TryGetValue(id ?? string.Empty, out chapter);

        public IEnumerable<ChapterDef> All => _byId.Values;

        public int Count => _byId.Count;
    }
}

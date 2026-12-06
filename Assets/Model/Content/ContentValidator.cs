using System;
using System.Collections.Generic;
using System.IO;
using Rougelike.Core.Json;
using Rougelike.Model.Ai;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Model.Content
{
    /// <summary>
    /// 新增 AI 内容校验的收口点（units / behaviors / 关卡对 unit 的引用）。
    /// 旧校验仍在各自类里（LevelTable、WeaponDatabase、ContentBundle 等），后续逐步迁移到这里；
    /// 这个类可以脱离整个 --check 独立调用，传入内容目录即可拿回错误列表。
    /// </summary>
    public static class ContentValidator
    {
        /// <summary>
        /// 独立校验入口：按依赖顺序加载武器、行为、单位，再检查关卡里的敌人引用。
        /// 返回累积的错误列表（空列表表示通过），不依赖 --check 的其它部分。
        /// </summary>
        public static List<string> Validate(string contentRoot)
        {
            var errors = new List<string>();
            if (string.IsNullOrEmpty(contentRoot) || !Directory.Exists(contentRoot))
            {
                errors.Add($"content root not found: {contentRoot}");
                return errors;
            }

            var weapons = LoadWeaponIds(contentRoot, errors);
            var behaviors = LoadBehaviors(contentRoot, errors);
            var units = LoadUnits(contentRoot, behaviors, weapons, errors);
            ValidateLevels(contentRoot, units, weapons, errors);
            return errors;
        }

        /// <summary>从 weapons.json 收集所有武器 id；文件或数组缺失时记一条错误并返回空集合。</summary>
        private static HashSet<string> LoadWeaponIds(string contentRoot, List<string> errors)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var path = Path.Combine(contentRoot, "data", "weapons.json");
            if (!File.Exists(path))
            {
                errors.Add($"weapons.json: missing file {path}");
                return ids;
            }

            try
            {
                var list = J.ParseObject(File.ReadAllText(path)).GetArray("weapons");
                if (list == null)
                {
                    errors.Add("weapons.json: missing 'weapons' array");
                    return ids;
                }
                foreach (var entry in list)
                    if (entry is JsonObject weapon) ids.Add(weapon.GetString("id"));
            }
            catch (Exception ex)
            {
                errors.Add($"weapons.json: {ex.Message}");
            }
            return ids;
        }

        /// <summary>加载 behaviors.json；失败时返回空库，让后续单位校验也能继续报错。</summary>
        private static BehaviorLibrary LoadBehaviors(string contentRoot, List<string> errors)
        {
            var path = Path.Combine(contentRoot, "data", "behaviors.json");
            if (!File.Exists(path))
            {
                errors.Add($"behaviors.json: missing file {path}");
                return new BehaviorLibrary();
            }

            var library = BehaviorLibrary.Load(File.ReadAllText(path), out var loadErrors);
            errors.AddRange(loadErrors);
            return library;
        }

        /// <summary>
        /// 逐条读取 units.json：跳过非对象与缺 id 的条目，收集重复 id，
        /// 并校验武器/行为引用、移速与后摇范围。
        /// </summary>
        private static Dictionary<string, UnitDef> LoadUnits(string contentRoot, BehaviorLibrary behaviors,
            HashSet<string> weapons, List<string> errors)
        {
            var units = new Dictionary<string, UnitDef>(StringComparer.Ordinal);
            var path = Path.Combine(contentRoot, "data", "units.json");
            if (!File.Exists(path))
            {
                errors.Add($"units.json: missing file {path}");
                return units;
            }

            JsonArray entries;
            try
            {
                entries = J.ParseObject(File.ReadAllText(path)).GetArray("units");
            }
            catch (Exception ex)
            {
                errors.Add($"units.json: {ex.Message}");
                return units;
            }

            if (entries == null)
            {
                errors.Add("units.json: missing 'units' array");
                return units;
            }

            for (var i = 0; i < entries.Count; i++)
            {
                if (entries[i] is not JsonObject unit)
                {
                    errors.Add($"units.json: units[{i}] is not an object");
                    continue;
                }
                var id = unit.GetString("id");
                if (string.IsNullOrEmpty(id))
                {
                    errors.Add($"units.json: units[{i}] is missing 'id'");
                    continue;
                }
                if (units.ContainsKey(id))
                {
                    errors.Add($"units.json: duplicate unit id '{id}'");
                    continue;
                }

                var def = new UnitDef
                {
                    Id = id,
                    NameKey = unit.GetString("nameKey"),
                    BehaviorId = unit.GetString("behavior"),
                    Weapon = unit.GetString("weapon"),
                    Size = Math.Max(1, unit.GetInt("size", 1)),
                    MoveSpeed = unit.GetDouble("moveSpeed", 1.0),
                    Recovery = unit.GetInt("recovery", 0)
                };
                if (unit.ContainsKey("hp")) def.Hp = unit.GetInt("hp", 0);
                if (unit.ContainsKey("attack")) def.Attack = unit.GetInt("attack", 0);
                units[id] = def;

                if (string.IsNullOrEmpty(def.Weapon))
                    errors.Add($"units.json: unit '{id}' needs 'weapon'");
                else if (!weapons.Contains(def.Weapon))
                    errors.Add($"units.json: unit '{id}' references unknown weapon '{def.Weapon}'");

                if (string.IsNullOrEmpty(def.BehaviorId))
                    errors.Add($"units.json: unit '{id}' needs 'behavior'");
                else if (!behaviors.Contains(def.BehaviorId))
                    errors.Add($"units.json: unit '{id}' references unknown behavior '{def.BehaviorId}'");

                if (def.MoveSpeed <= 0 || def.MoveSpeed > 4)
                    errors.Add($"units.json: '{id}' moveSpeed must be > 0 and <= 4");
                if (def.Recovery < 0 || def.Recovery > 10)
                    errors.Add($"units.json: '{id}' recovery must be 0..10");
            }

            return units;
        }

        /// <summary>
        /// 检查 levels.json 里每个敌人的 unit 引用与占格：禁止内联数值字段，
        /// 并按单位 size 逐格确认在地图内、是地板、且不与玩家出生点重叠。
        /// 同时校验地上的武器 id 都能在 weapons.json 里找到。
        /// </summary>
        private static void ValidateLevels(string contentRoot, Dictionary<string, UnitDef> units,
            HashSet<string> weapons, List<string> errors)
        {
            var path = Path.Combine(contentRoot, "data", "levels.json");
            if (!File.Exists(path))
            {
                errors.Add($"levels.json: missing file {path}");
                return;
            }

            JsonArray levels;
            try
            {
                levels = J.ParseObject(File.ReadAllText(path)).GetArray("levels");
            }
            catch (Exception ex)
            {
                errors.Add($"levels.json: {ex.Message}");
                return;
            }

            if (levels == null)
            {
                errors.Add("levels.json: missing 'levels' array");
                return;
            }

            foreach (var entry in levels)
            {
                if (entry is not JsonObject level) continue;
                var levelId = level.GetString("id") ?? "?";
                var player = level.GetObject("player");
                var playerX = player?.GetInt("x", -1) ?? -1;
                var playerY = player?.GetInt("y", -1) ?? -1;
                var rows = level.GetArray("rows");
                var enemies = level.GetArray("enemies");

                // 地上武器：id 必须能在 weapons.json 解析到，否则开局房间会摆出捡不起来的武器。
                var weaponPickups = level.GetArray("weaponPickups");
                if (weaponPickups != null)
                {
                    for (var i = 0; i < weaponPickups.Count; i++)
                    {
                        if (weaponPickups[i] is not JsonObject pickup) continue;
                        var where = $"levels.json: level '{levelId}' weapon {i}";
                        var weaponId = pickup.GetString("id");
                        if (string.IsNullOrEmpty(weaponId))
                            errors.Add($"{where} is missing 'id'");
                        else if (!weapons.Contains(weaponId))
                            errors.Add($"{where} references unknown weapon '{weaponId}'");
                    }
                }

                if (enemies == null) continue;

                for (var i = 0; i < enemies.Count; i++)
                {
                    if (enemies[i] is not JsonObject enemy) continue;
                    var where = $"levels.json: level '{levelId}' enemy {i}";

                    foreach (var inlineField in new[] { "weapon", "boss", "size", "hp", "attack" })
                        if (enemy.ContainsKey(inlineField))
                            errors.Add($"{where} has inline '{inlineField}'; define it in units.json instead");

                    var unitId = enemy.GetString("unit");
                    if (string.IsNullOrEmpty(unitId))
                    {
                        errors.Add($"{where} is missing 'unit'");
                        continue;
                    }
                    if (!units.TryGetValue(unitId, out var unit))
                    {
                        errors.Add($"{where} references unknown unit '{unitId}'");
                        continue;
                    }

                    var x = enemy.GetInt("x", -1);
                    var y = enemy.GetInt("y", -1);
                    // 按 size 展开足迹：2x2 的 Boss 要占满四格，任何一格非法都算错。
                    for (var dy = 0; dy < unit.Size; dy++)
                    {
                        for (var dx = 0; dx < unit.Size; dx++)
                        {
                            var cellX = x + dx;
                            var cellY = y + dy;
                            if (rows == null || cellY < 0 || cellY >= rows.Count || cellX < 0 ||
                                cellX >= (rows[cellY] as string)?.Length)
                            {
                                errors.Add($"{where} footprint ({cellX},{cellY}) is outside the map");
                                continue;
                            }
                            if ((rows[cellY] as string)[cellX] != '.')
                                errors.Add($"{where} footprint ({cellX},{cellY}) is not floor");
                            if (cellX == playerX && cellY == playerY)
                                errors.Add($"{where} footprint overlaps the player spawn");
                        }
                    }
                }
            }
        }
    }
}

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
        public static List<string> Validate(string contentRoot)
        {
            var errors = new List<string>();
            if (string.IsNullOrEmpty(contentRoot) || !Directory.Exists(contentRoot))
            {
                errors.Add($"content root not found: {contentRoot}");
                return errors;
            }

            var behaviors = LoadBehaviors(contentRoot, errors);
            var units = LoadUnits(contentRoot, behaviors, errors);
            ValidateLevels(contentRoot, units, errors);
            return errors;
        }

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

        private static HashSet<string> LoadUnits(string contentRoot, BehaviorLibrary behaviors, List<string> errors)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var path = Path.Combine(contentRoot, "data", "units.json");
            if (!File.Exists(path))
            {
                errors.Add($"units.json: missing file {path}");
                return ids;
            }

            JsonArray entries;
            try
            {
                entries = J.ParseObject(File.ReadAllText(path)).GetArray("units");
            }
            catch (Exception ex)
            {
                errors.Add($"units.json: {ex.Message}");
                return ids;
            }

            if (entries == null)
            {
                errors.Add("units.json: missing 'units' array");
                return ids;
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
                if (!ids.Add(id))
                {
                    errors.Add($"units.json: duplicate unit id '{id}'");
                    continue;
                }

                var behavior = unit.GetString("behavior");
                if (!string.IsNullOrEmpty(behavior) && !behaviors.Contains(behavior))
                    errors.Add($"units.json: unit '{id}' references unknown behavior '{behavior}'");
            }

            return ids;
        }

        private static void ValidateLevels(string contentRoot, HashSet<string> units, List<string> errors)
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
                var enemies = level.GetArray("enemies");
                if (enemies == null) continue;

                for (var i = 0; i < enemies.Count; i++)
                {
                    if (enemies[i] is not JsonObject enemy) continue;
                    var unit = enemy.GetString("unit");
                    if (string.IsNullOrEmpty(unit)) continue; // legacy inline enemy: allowed

                    if (!units.Contains(unit))
                        errors.Add($"levels.json: level '{levelId}' enemy {i} references unknown unit '{unit}'");

                    if (enemy.ContainsKey("hp") || enemy.ContainsKey("attack"))
                        errors.Add($"levels.json: level '{levelId}' enemy {i} mixes 'unit' with inline hp/attack");
                }
            }
        }
    }
}

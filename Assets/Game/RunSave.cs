using System;
using System.Collections.Generic;
using Rougelike.Core.Json;
using Rougelike.Core.Save;
using Rougelike.Model;

namespace Rougelike.Game
{
    /// <summary>
    /// 一份 run 存档的业务数据：恢复所需的最小状态（种子、关卡序号、跨关快照、本局统计）。
    /// 读取时由 <see cref="RunSave"/> 做字段校验；数据本身不访问 Unity 或存档服务。
    /// </summary>
    public sealed class RunSaveData
    {
        /// <summary>run 存档格式版本，与 SaveService 的信封版本互不替代。</summary>
        public int Version;

        /// <summary>本局种子；恢复时按“种子 + 关卡序号”重建同一张地图。</summary>
        public int Seed;

        /// <summary>当前关卡在章节编排里的序号；开局房间固定为 -1。</summary>
        public int LevelIndex;

        /// <summary>存档是否停在开局房间；为 true 时 LevelIndex 固定为 -1。</summary>
        public bool InStartRoom;

        /// <summary>跨关快照：蛇头/身体节/装备/武器/金币/香蕉/道具。</summary>
        public RunCarry Carry;

        /// <summary>本局统计：击杀、精英/Boss、道具、通关层数与局内金币。</summary>
        public RunStats Stats;

        /// <summary>存档写入时间，供 /state 摘要显示；只读信息，不参与恢复。</summary>
        public DateTime SavedAtUtc;
    }

    /// <summary>
    /// run 槽位的 JSON 序列化：只读写“继续游戏”需要的字段，不保存关卡内的
    /// 敌人/子弹/道具位置（恢复语义是从当前关开头重来）。
    ///
    /// 所有读取都走容错取值器并在失败时返回 error，绝不把坏档异常抛给游戏循环；
    /// 写失败也只返回错误，由调用方决定记录日志还是继续游戏。
    /// </summary>
    public static class RunSave
    {
        /// <summary>独立于 profile 的存档槽位名。</summary>
        public const string Slot = "run";

        /// <summary>当前 run 存档格式版本；字段不兼容时递增并在此处处理迁移。</summary>
        public const int Version = 1;

        /// <summary>把当前会话写成 run 槽位；返回 false 时 error 说明失败原因。</summary>
        public static bool TrySave(SaveService saves, CombatSession session, out string error)
        {
            error = null;
            if (saves == null)
            {
                error = "save service is not ready";
                return false;
            }
            if (session?.Run == null)
            {
                error = "no active run to save";
                return false;
            }

            try
            {
                saves.Save(Slot, ToJson(session));
                return true;
            }
            catch (Exception ex)
            {
                error = $"cannot write run save: {ex.Message}";
                return false;
            }
        }

        /// <summary>把会话序列化成可读的 JsonObject；公开给测试/调试检查字段是否齐全。</summary>
        public static JsonObject ToJson(CombatSession session)
        {
            if (session?.Run == null) throw new ArgumentNullException(nameof(session));

            var carry = RunCarry.Capture(session.Run);
            return new JsonObject
            {
                ["version"] = Version,
                ["seed"] = session.Seed,
                ["levelIndex"] = session.LevelIndex,
                // 房间存档：inStartRoom=true 且 levelIndex=-1，继续游戏时回到空房间而不是 A1。
                ["inStartRoom"] = session.InStartRoom,
                ["carry"] = new JsonObject
                {
                    ["maxHp"] = carry.MaxHp,
                    ["hp"] = carry.Hp,
                    ["bodyLength"] = carry.BodyLength,
                    ["segmentHp"] = FloatArray(carry.SegmentHp),
                    ["segmentMaxHp"] = FloatArray(carry.SegmentMaxHp),
                    ["equipment"] = StringArray(carry.Equipment),
                    ["weaponId"] = carry.WeaponId,
                    ["runGold"] = carry.RunGold,
                    ["extraActionTurns"] = carry.ExtraActionTurns,
                    ["itemCounts"] = ItemCountsJson(carry.ItemCounts)
                },
                ["stats"] = StatsJson(session.Stats)
            };
        }

        /// <summary>从 run 槽位读取并解析；槽位不存在、JSON 损坏或字段非法都返回 false。</summary>
        public static bool TryLoad(SaveService saves, out RunSaveData save, out string error)
        {
            save = null;
            error = null;
            if (saves == null)
            {
                error = "save service is not ready";
                return false;
            }

            try
            {
                if (!saves.TryLoad(Slot, out var document, out error)) return false;
                return TryParse(document.Data, document.SavedAtUtc, out save, out error);
            }
            catch (Exception ex)
            {
                // 文件存在但读不出来（权限/占用等）同样按坏档处理，不能把 IO 异常抛进游戏循环。
                error = $"cannot read run save: {ex.Message}";
                save = null;
                return false;
            }
        }

        /// <summary>解析一份 run 存档载荷；供恢复路径与检查复用。</summary>
        public static bool TryParse(JsonObject data, DateTime savedAtUtc, out RunSaveData save, out string error)
        {
            save = null;
            error = null;
            if (data == null)
            {
                error = "run save has no data object";
                return false;
            }

            var version = data.GetInt("version", -1);
            if (version < 0)
            {
                error = "run save has no version";
                return false;
            }
            if (version != Version)
            {
                error = $"unsupported run save version {version} (expected {Version})";
                return false;
            }

            if (!data.TryGetValue("seed", out var seedRaw) || !TryNumber(seedRaw, out _))
            {
                error = "run save has no numeric seed";
                return false;
            }
            if (!data.TryGetValue("levelIndex", out var levelRaw) || !TryNumber(levelRaw, out _))
            {
                error = "run save has no numeric levelIndex";
                return false;
            }
            var seed = data.GetInt("seed", 0);
            var levelIndex = data.GetInt("levelIndex", -1);
            // 旧存档没有 inStartRoom 字段，按 false 处理（旧档只可能停在正式关卡里）。
            var inStartRoom = data.GetBool("inStartRoom", false);
            if (inStartRoom)
            {
                // 房间不是章节编排里的一关，关卡序号固定为 -1。
                if (levelIndex != -1)
                {
                    error = $"run save is in the start room but levelIndex is {levelIndex}";
                    return false;
                }
            }
            else if (levelIndex < 0)
            {
                error = $"run save has invalid levelIndex {levelIndex}";
                return false;
            }

            var carryJson = data.GetObject("carry");
            if (carryJson == null)
            {
                error = "run save has no carry object";
                return false;
            }

            if (!TryReadFloat(carryJson, "maxHp", out var maxHp, out error) ||
                !TryReadFloat(carryJson, "hp", out var hp, out error) ||
                !TryReadInt(carryJson, "bodyLength", out var bodyLength, out error))
                return false;

            if (!TryReadFloatArray(carryJson, "segmentHp", out var segmentHp, out error) ||
                !TryReadFloatArray(carryJson, "segmentMaxHp", out var segmentMaxHp, out error) ||
                !TryReadStringArray(carryJson, "equipment", out var equipment, out error) ||
                !TryReadItemCounts(carryJson, out var itemCounts, out error))
                return false;

            var weaponId = carryJson.GetString("weaponId");
            var runGold = carryJson.GetInt("runGold", 0);
            var extraActionTurns = carryJson.GetInt("extraActionTurns", 0);

            RunCarry carry;
            try
            {
                // 归一化（长度下限、HP 钳制、数组补齐）全部交给 RunCarry 的构造函数。
                carry = new RunCarry(maxHp, hp, bodyLength, segmentHp, segmentMaxHp, equipment,
                    weaponId, runGold, extraActionTurns, itemCounts);
            }
            catch (Exception ex)
            {
                error = $"run save carry is invalid: {ex.Message}";
                return false;
            }

            var stats = ParseStats(data.GetObject("stats"));
            save = new RunSaveData
            {
                Version = version,
                Seed = seed,
                LevelIndex = levelIndex,
                InStartRoom = inStartRoom,
                Carry = carry,
                Stats = stats,
                SavedAtUtc = savedAtUtc
            };
            return true;
        }

        /// <summary>统计字段缺失时按 0 处理；类型错误不会被静默当成数字，避免读出假数据。</summary>
        private static RunStats ParseStats(JsonObject statsJson)
        {
            var stats = new RunStats();
            if (statsJson == null) return stats;

            stats.Kills = Math.Max(0, statsJson.GetInt("kills", 0));
            stats.EliteKills = Math.Max(0, statsJson.GetInt("eliteKills", 0));
            stats.BossKills = Math.Max(0, statsJson.GetInt("bossKills", 0));
            stats.ItemsGained = Math.Max(0, statsJson.GetInt("itemsGained", 0));
            stats.LevelsCleared = Math.Max(0, statsJson.GetInt("levelsCleared", 0));
            stats.RunGold = Math.Max(0, statsJson.GetInt("runGold", 0));
            stats.RemainingSegments = 0;
            return stats;
        }

        /// <summary>读写约定：数组元素用 float 写入，解析器返回 double，这里统一收敛成 float。</summary>
        private static JsonArray FloatArray(IReadOnlyList<float> values)
        {
            var array = new JsonArray();
            if (values != null)
                foreach (var value in values) array.Add(value);
            return array;
        }

        /// <summary>字符串数组允许 null 元素（空装备槽），原样写入。</summary>
        private static JsonArray StringArray(IReadOnlyList<string> values)
        {
            var array = new JsonArray();
            if (values != null)
                foreach (var value in values) array.Add(value);
            return array;
        }

        /// <summary>道具数量按 id 排序写入（RunCarry 已经用 SortedDictionary 保证稳定顺序）。</summary>
        private static JsonObject ItemCountsJson(IReadOnlyDictionary<string, int> counts)
        {
            var obj = new JsonObject();
            if (counts == null) return obj;
            foreach (var pair in counts) obj[pair.Key] = pair.Value;
            return obj;
        }

        /// <summary>统计只写继续游戏需要的六项；剩余蛇身由快照推导，不重复保存。</summary>
        private static JsonObject StatsJson(RunStats stats)
        {
            if (stats == null) stats = new RunStats();
            return new JsonObject
            {
                ["kills"] = stats.Kills,
                ["eliteKills"] = stats.EliteKills,
                ["bossKills"] = stats.BossKills,
                ["itemsGained"] = stats.ItemsGained,
                ["levelsCleared"] = stats.LevelsCleared,
                ["runGold"] = stats.RunGold
            };
        }

        private static bool TryReadFloat(JsonObject obj, string key, out float value, out string error)
        {
            value = 0f;
            error = null;
            if (!obj.TryGetValue(key, out var raw))
            {
                error = $"run save carry has no '{key}'";
                return false;
            }
            if (!TryNumber(raw, out value))
            {
                error = $"run save carry '{key}' is not a number";
                return false;
            }
            return true;
        }

        private static bool TryReadInt(JsonObject obj, string key, out int value, out string error)
        {
            value = 0;
            error = null;
            if (!obj.TryGetValue(key, out var raw))
            {
                error = $"run save carry has no '{key}'";
                return false;
            }
            if (!TryNumber(raw, out var number))
            {
                error = $"run save carry '{key}' is not a number";
                return false;
            }
            value = (int)number;
            return true;
        }

        /// <summary>读取数值数组；缺省视为空数组，异形元素直接报错而不是静默跳过。</summary>
        private static bool TryReadFloatArray(JsonObject obj, string key, out float[] values, out string error)
        {
            values = Array.Empty<float>();
            error = null;
            if (!obj.TryGetValue(key, out var raw))
            {
                error = $"run save carry has no '{key}'";
                return false;
            }
            if (!(raw is JsonArray array))
            {
                error = $"run save carry '{key}' is not an array";
                return false;
            }
            var result = new float[array.Count];
            for (var i = 0; i < array.Count; i++)
            {
                if (!TryNumber(array[i], out var number))
                {
                    error = $"run save carry '{key}[{i}]' is not a number";
                    return false;
                }
                result[i] = number;
            }
            values = result;
            return true;
        }

        /// <summary>读取装备数组：null 表示空槽，非空必须是字符串。</summary>
        private static bool TryReadStringArray(JsonObject obj, string key, out string[] values, out string error)
        {
            values = Array.Empty<string>();
            error = null;
            if (!obj.TryGetValue(key, out var raw))
            {
                error = $"run save carry has no '{key}'";
                return false;
            }
            if (!(raw is JsonArray array))
            {
                error = $"run save carry '{key}' is not an array";
                return false;
            }
            var result = new string[array.Count];
            for (var i = 0; i < array.Count; i++)
            {
                var item = array[i];
                if (item == null) continue;
                if (!(item is string text))
                {
                    error = $"run save carry '{key}[{i}]' is not a string or null";
                    return false;
                }
                result[i] = text;
            }
            values = result;
            return true;
        }

        /// <summary>读取道具数量对象：只保留正数；非数值条目视为坏档。</summary>
        private static bool TryReadItemCounts(JsonObject carryJson, out Dictionary<string, int> counts, out string error)
        {
            counts = new Dictionary<string, int>(StringComparer.Ordinal);
            error = null;
            if (!carryJson.TryGetValue("itemCounts", out var raw))
            {
                error = "run save carry has no 'itemCounts'";
                return false;
            }
            if (!(raw is JsonObject obj))
            {
                error = "run save carry 'itemCounts' is not an object";
                return false;
            }
            foreach (var pair in obj)
            {
                if (!TryNumber(pair.Value, out var number))
                {
                    error = $"run save carry 'itemCounts.{pair.Key}' is not a number";
                    return false;
                }
                var count = (int)number;
                if (string.IsNullOrEmpty(pair.Key) || count <= 0) continue;
                counts[pair.Key] = count;
            }
            return true;
        }

        /// <summary>严把数字类型：字符串 "3" 不当作数字，避免坏档被静默接受。</summary>
        private static bool TryNumber(object raw, out float value)
        {
            switch (raw)
            {
                case int i: value = i; return true;
                case long l: value = l; return true;
                case float f: value = f; return true;
                case double d: value = (float)d; return true;
                default: value = 0f; return false;
            }
        }
    }
}

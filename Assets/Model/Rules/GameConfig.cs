using System;
using Rougelike.Core.Json;

namespace Rougelike.Model
{
    /// <summary>
    /// 所有可调数值都来自 Content/data/game.json。默认值的存在只是为了让缺少文件时
    /// 由 --check 明确报错，而不是产出一个无法游玩的棋盘。
    /// </summary>
    public sealed class GameConfig
    {
        public int Columns = 16;
        public int Rows = 12;
        public int StartLength = 3;
        public int FoodGrowth = 1;
        public int FoodToDescend = 5;
        public double HazardChance = 0.03;
        public double WallDensity = 0.08;
        public int TurnLimit = 0;
        public string DefaultLanguage = "zh";
        public CombatConfig Combat = new CombatConfig();

        /// <summary>
        /// 从 game.json 读取：棋盘字段在 board 节点，locale 与 combat 在根节点；
        /// 没有 board 节点时退化为直接读根节点，兼容早期扁平写法。
        /// </summary>
        public static GameConfig FromJson(JsonObject root)
        {
            var o = root?.GetObject("board") ?? root ?? new JsonObject();
            return new GameConfig
            {
                Columns = o.GetInt("columns", 16),
                Rows = o.GetInt("rows", 12),
                StartLength = o.GetInt("startLength", 3),
                FoodGrowth = o.GetInt("foodGrowth", 1),
                FoodToDescend = o.GetInt("foodToDescend", 5),
                HazardChance = o.GetDouble("hazardChance", 0.03),
                WallDensity = o.GetDouble("wallDensity", 0.08),
                TurnLimit = o.GetInt("turnLimit", 0),
                DefaultLanguage = root?.GetString("locale", "zh") ?? "zh",
                Combat = CombatConfig.FromJson(root?.GetObject("combat"))
            };
        }

        /// <summary>把棋盘、语言与战斗数值写回 JSON；combat 嵌在根节点的 combat 下。</summary>
        public JsonObject ToJson()
        {
            return new JsonObject
            {
                ["columns"] = Columns,
                ["rows"] = Rows,
                ["startLength"] = StartLength,
                ["foodGrowth"] = FoodGrowth,
                ["foodToDescend"] = FoodToDescend,
                ["hazardChance"] = HazardChance,
                ["wallDensity"] = WallDensity,
                ["turnLimit"] = TurnLimit,
                ["locale"] = DefaultLanguage,
                ["combat"] = Combat.ToJson()
            };
        }

        /// <summary>只对规则本身有意义的检查，由 --check 共用。</summary>
        public string Validate()
        {
            var combatError = Combat?.Validate();
            if (combatError != null) return combatError;
            if (Columns < 8 || Columns > 64) return $"board.columns must be 8..64 (got {Columns})";
            if (Rows < 6 || Rows > 48) return $"board.rows must be 6..48 (got {Rows})";
            if (StartLength < 2 || StartLength > 20) return $"board.startLength must be 2..20 (got {StartLength})";
            if (FoodGrowth < 1 || FoodGrowth > 5) return $"board.foodGrowth must be 1..5 (got {FoodGrowth})";
            if (FoodToDescend < 1) return $"board.foodToDescend must be >= 1 (got {FoodToDescend})";
            if (HazardChance < 0 || HazardChance > 0.25) return $"board.hazardChance must be 0..0.25 (got {HazardChance})";
            if (WallDensity < 0 || WallDensity > 0.3) return $"board.wallDensity must be 0..0.3 (got {WallDensity})";
            if (TurnLimit < 0) return $"board.turnLimit must be >= 0 (got {TurnLimit})";
            return null;
        }
    }
}

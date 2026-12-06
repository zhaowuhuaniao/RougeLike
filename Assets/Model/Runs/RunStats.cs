using Rougelike.Core.Json;

namespace Rougelike.Model
{
    /// <summary>一局内累计的各项数值；结算界面只读取这里。</summary>
    public sealed class RunStats
    {
        public int Kills;
        public int EliteKills;
        public int BossKills;
        public int ItemsGained;
        public int LevelsCleared;
        public int RemainingSegments;
        public double ElapsedSeconds;
        public int RunGold;
        public int MetaGold;

        /// <summary>占位公式，只集中在这一处，调数值时不必碰调用方。</summary>
        public int ComputeScore()
            => Kills * 1 + EliteKills * 5 + BossKills * 20 + LevelsCleared * 10 + RemainingSegments * 2;

        /// <summary>输出本局统计 JSON，字段名与存档/调试接口保持一致。</summary>
        public JsonObject ToJson()
        {
            return new JsonObject
            {
                ["kills"] = Kills,
                ["eliteKills"] = EliteKills,
                ["bossKills"] = BossKills,
                ["itemsGained"] = ItemsGained,
                ["levelsCleared"] = LevelsCleared,
                ["remainingSegments"] = RemainingSegments,
                ["elapsedSeconds"] = ElapsedSeconds,
                ["runGold"] = RunGold,
                ["metaGold"] = MetaGold
            };
        }
    }

    /// <summary>局末结算：先算分数，再按存活 100%、死亡 50% 折算局外金币。</summary>
    public sealed class RunSettlement
    {
        public int Score;
        public int MetaGold;
        public bool Survived;

        /// <summary>
        /// 由局内统计生成结算：分数走 ComputeScore，局外金币按存活 100%、死亡 50% 折算。
        /// stats 为空时按 0 分处理，不抛异常。
        /// </summary>
        public static RunSettlement From(RunStats stats, bool survived)
        {
            var score = stats?.ComputeScore() ?? 0;
            return new RunSettlement
            {
                Score = score,
                // 先乘系数再截断成 int：死亡仍保留一半收益，但不会因四舍五入多给金币。
                MetaGold = (int)(score * (survived ? 1.0 : 0.5)),
                Survived = survived
            };
        }

        /// <summary>输出结算 JSON 给调试接口与结算界面。</summary>
        public JsonObject ToJson()
        {
            return new JsonObject
            {
                ["score"] = Score,
                ["metaGold"] = MetaGold,
                ["survived"] = Survived
            };
        }
    }
}

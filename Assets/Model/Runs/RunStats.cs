using Rougelike.Core.Json;

namespace Rougelike.Model
{
    /// <summary>Numbers accumulated across one run; the settlement screen only reads this.</summary>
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

        /// <summary>Placeholder formula, kept in one place so tuning never touches callers.</summary>
        public int ComputeScore()
            => Kills * 1 + EliteKills * 5 + BossKills * 20 + LevelsCleared * 10 + RemainingSegments * 2;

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

    /// <summary>End-of-run settlement: score, then meta gold at 100% (alive) or 50% (died).</summary>
    public sealed class RunSettlement
    {
        public int Score;
        public int MetaGold;
        public bool Survived;

        public static RunSettlement From(RunStats stats, bool survived)
        {
            var score = stats?.ComputeScore() ?? 0;
            return new RunSettlement
            {
                Score = score,
                MetaGold = (int)(score * (survived ? 1.0 : 0.5)),
                Survived = survived
            };
        }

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

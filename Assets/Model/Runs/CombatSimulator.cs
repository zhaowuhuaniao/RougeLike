using System;
using System.Collections.Generic;
using Rougelike.Core.Json;
using Rougelike.Model.Content;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Model
{
    public sealed class CombatSimReport
    {
        public int Runs;
        public int SeedBase;
        public int LevelsCleared;
        public int Kills;
        public int Deaths;
        public int Turns;
public int MaxLevel;
        public int BtSeedBase;

        /// <summary>How many times each behavior skill was chosen across all runs.</summary>
        public readonly Dictionary<string, int> SkillUses = new Dictionary<string, int>();

        public double AvgLevels => Runs == 0 ? 0 : LevelsCleared / (double)Runs;
        public double AvgKills => Runs == 0 ? 0 : Kills / (double)Runs;
        public double AvgTurns => Runs == 0 ? 0 : Turns / (double)Runs;

        public JsonObject ToJson()
        {
            return new JsonObject
            {
                ["runs"] = Runs,
                ["seedBase"] = SeedBase,
                ["levelsCleared"] = LevelsCleared,
                ["kills"] = Kills,
                ["deaths"] = Deaths,
                ["turns"] = Turns,
["maxLevel"] = MaxLevel,
                ["btSeedBase"] = BtSeedBase,
                ["avgLevels"] = Math.Round(AvgLevels, 2),
                ["avgKills"] = Math.Round(AvgKills, 2),
                ["avgTurns"] = Math.Round(AvgTurns, 2)
            };
        }
    }

    /// <summary>
    /// Headless runs of the actor engine: a greedy policy walks the shortest path to the
    /// nearest enemy and bumps it. Used by --simulate so balance changes are measurable.
    /// </summary>
    public static class CombatSimulator
    {
        public static CombatSimReport Run(ContentBundle content, int seedBase, int runs, int maxTurnsPerLevel = 800)
        {
            if (content == null) throw new ArgumentNullException(nameof(content));
            var report = new CombatSimReport { Runs = runs, SeedBase = seedBase, BtSeedBase = seedBase };
            var order = BuildOrder(content.Chapters);
            if (order.Count == 0) return report;

            for (var i = 0; i < runs; i++)
            {
                var seed = seedBase + i;
                var levels = 0;
                var kills = 0;
                var turns = 0;
                var hp = -1;
                var gold = 0;
                var died = false;

                for (var index = 0; index < order.Count; index++)
                {
                    if (!content.Levels.TryGet(order[index].Level, out var level)) break;
                    var run = LevelBuilder.Create(level, content.Config, content.Weapons, seed + index, hp, content.Equipment, content.Items, content.Units);
                    var engine = new TurnEngine(run);
                    var guard = 0;

                    while (run.Status == RunStatus.Playing && guard++ < maxTurnsPerLevel)
                    {
                        var result = engine.Move(ChooseDirection(run));
                        turns++;
                        if (result.EnemyKilled) kills++;
                        if (run.Status != RunStatus.Playing) break;
                    }

                    foreach (var pair in run.SkillUses)
                    {
                        report.SkillUses.TryGetValue(pair.Key, out var used);
                        report.SkillUses[pair.Key] = used + pair.Value;
                    }

                    if (run.Status == RunStatus.Cleared)
                    {
                        levels++;
                        gold += run.RunGold;
                        hp = run.Player.Hp;
                        while (gold >= 10 && hp < run.Player.MaxHp)
                        {
                            gold -= 10;
                            hp = System.Math.Min(run.Player.MaxHp, hp + 5);
                        }
                        continue;
                    }

                    died = true;
                    break;
                }

                report.LevelsCleared += levels;
                report.Kills += kills;
                report.Turns += turns;
                if (died) report.Deaths++;
                if (levels > report.MaxLevel) report.MaxLevel = levels;
            }

            return report;
        }

        public static List<(string Chapter, string Level)> BuildOrder(ChapterTable chapters)
        {
            var order = new List<(string, string)>();
            var chapterId = "A";
            while (chapters != null && chapters.TryGet(chapterId, out var chapter))
            {
                foreach (var level in chapter.Levels) order.Add((chapter.Id, level));
                if (chapter.IsFinal || chapter.Next.Count == 0) break;
                chapterId = chapter.Next[0];
            }
            return order;
        }

        public static Direction ChooseDirection(RunState run)
        {
            var target = NearestEnemy(run);
            if (target == null) return run.Player.Facing;

            var step = Pathfinder.NextStep(run.Board, run.Player.Position, target.Position,
                cell => run.IsOccupied(cell) && cell != target.Position);
            if (!step.HasValue) return run.Player.Facing;

            var deltaX = step.Value.X - run.Player.Position.X;
            var deltaY = step.Value.Y - run.Player.Position.Y;
            if (deltaX > 0) return Direction.Right;
            if (deltaX < 0) return Direction.Left;
            if (deltaY > 0) return Direction.Up;
            return Direction.Down;
        }

        private static Actor NearestEnemy(RunState run)
        {
            Actor best = null;
            var bestDistance = int.MaxValue;
            foreach (var enemy in run.Enemies)
            {
                if (!enemy.IsAlive) continue;
                var distance = Math.Abs(enemy.Position.X - run.Player.Position.X) +
                               Math.Abs(enemy.Position.Y - run.Player.Position.Y);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = enemy;
                }
            }
            return best;
        }
    }
}

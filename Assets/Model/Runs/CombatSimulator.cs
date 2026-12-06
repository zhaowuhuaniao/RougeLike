using System;
using System.Collections.Generic;
using Rougelike.Core.Json;
using Rougelike.Model.Content;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Model
{
    /// <summary>一次 --simulate 跑测的汇总：局数、通关层数、击杀、死亡与平均回合。</summary>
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

        /// <summary>所有运行中每个行为技能被选中的次数。</summary>
        public readonly Dictionary<string, int> SkillUses = new Dictionary<string, int>();

        /// <summary>平均每局通关层数；Runs 为 0 时返回 0，避免除零。</summary>
        public double AvgLevels => Runs == 0 ? 0 : LevelsCleared / (double)Runs;
        /// <summary>平均每局击杀数；Runs 为 0 时返回 0。</summary>
        public double AvgKills => Runs == 0 ? 0 : Kills / (double)Runs;
        /// <summary>平均每局总回合数；Runs 为 0 时返回 0。</summary>
        public double AvgTurns => Runs == 0 ? 0 : Turns / (double)Runs;

        /// <summary>输出给 --simulate 的 JSON 报告；平均值保留两位小数，便于跨版本比较。</summary>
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
    /// Actor 引擎的无头跑测：贪心策略沿最短路径走向最近的敌人并撞上去。供 --simulate
    /// 使用，使平衡性改动可被量化。
    /// </summary>
    public static class CombatSimulator
    {
        /// <summary>
        /// 跑 runs 局，每局按章节顺序逐关推进，每关最多 maxTurnsPerLevel 个回合。
        /// 自动玩家每回合沿最短路径走向最近的敌人；清层后把 HP/长度/装备带到下一关，
        /// 金币只用于自动买小治疗。全过程无渲染、无输入，供 --simulate 做平衡回归。
        /// </summary>
        public static CombatSimReport Run(ContentBundle content, int seedBase, int runs, int maxTurnsPerLevel = 800)
        {
            if (content == null) throw new ArgumentNullException(nameof(content));
            var report = new CombatSimReport { Runs = runs, SeedBase = seedBase, BtSeedBase = seedBase };
            var order = BuildOrder(content.Chapters);
            if (order.Count == 0) return report;

            for (var i = 0; i < runs; i++)
            {
                // 每局固定用 seedBase + i：同一批跑测可逐位复现，也避免各局地图雷同。
                var seed = seedBase + i;
                var levels = 0;
                var kills = 0;
                var turns = 0;
                var gold = 0;
                var died = false;
                RunCarry carry = null;

                for (var index = 0; index < order.Count; index++)
                {
                    if (!content.Levels.TryGet(order[index].Level, out var level)) break;
                    // 与 CombatSession 一致：清层后把蛇头 HP、总长度与各节装备带到下一关。
                    var run = LevelBuilder.Create(level, content.Config, content.Weapons, seed + index, carry?.Hp ?? -1f,
                        content.Equipment, content.Items, content.Units,
                        carry?.BodyLength ?? -1, carry?.Equipment);
                    var engine = new TurnEngine(run);
                    var guard = 0;

                    // guard 是每关的回合上限：策略卡死或地图不可达时退出，避免跑测挂住。
                    while (run.Status == RunStatus.Playing && guard++ < maxTurnsPerLevel)
                    {
                        var result = engine.Move(ChooseDirection(run));
                        turns++;
                        if (result.EnemyKilled) kills++;
                        if (run.Status != RunStatus.Playing) break;
                    }

                    // 每关的行为技能选择次数累加进整份报告：某个分支长期为 0 说明它被饿死。
                    foreach (var pair in run.SkillUses)
                    {
                        report.SkillUses.TryGetValue(pair.Key, out var used);
                        report.SkillUses[pair.Key] = used + pair.Value;
                    }

                    if (run.Status == RunStatus.Cleared)
                    {
                        levels++;
                        gold += run.RunGold;
                        carry = RunCarry.Capture(run.Player);
                        // 模拟器用金币回血：HP 也是快照的一部分，逐次重建快照，
                        // 保证“带到下一关的东西”只有一个来源。
                        while (gold >= Shop.HealSmallPrice && carry.Hp < run.Player.MaxHp)
                        {
                            gold -= Shop.HealSmallPrice;
                            carry = new RunCarry(Math.Min(run.Player.MaxHp, carry.Hp + Shop.HealSmallAmount),
                                carry.BodyLength, carry.Equipment);
                        }
                        continue;
                    }

                    // 死亡立即结束本局：剩余关卡不再跑，层数/金币按已拿到的部分计。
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

        /// <summary>
        /// 把章节表展开成一条关卡序列：从 A 章开始沿 Next 走，遇到终章或没有后继时停止。
        /// 章节缺失或 Next 断链时返回已展开的前缀；完全为空则调用方视为没有关卡可跑。
        /// </summary>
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

        /// <summary>
        /// 自动玩家每回合的决策：走向最近的存活敌人（BFS 最短路径的第一步）。
        /// 没有敌人或路径不可达时保持当前朝向，交给 TurnEngine 走“撞墙原地不动”的分支。
        /// </summary>
        public static Direction ChooseDirection(RunState run)
        {
            var target = NearestEnemy(run);
            if (target == null) return run.Player.Facing;

            // 目标格本身允许被占据：它是我们想撞上去的敌人所在格。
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

        /// <summary>按曼哈顿距离挑最近的存活敌人；距离相同则取先遍历到的那只，保证结果确定。</summary>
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

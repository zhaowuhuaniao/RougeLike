using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>
    /// A tiny, deterministic skirmish level used by the new engine until the level table
    /// (Content/data/levels.json) exists. Keeps the middle lane open so the first actor
    /// tests cannot fail on random walls.
    /// </summary>
    public static class SkirmishLevel
    {
        public static RunState Create(GameConfig config, int seed, int enemyCount = 1)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            var combat = config.Combat ?? new CombatConfig();
            var rng = new RandomSource(seed);
            var board = new Board(config.Columns, config.Rows);
            var lane = config.Rows / 2;

            foreach (var cell in board.Cells())
            {
                if (cell.Y == lane) continue;
                if (rng.Chance(config.WallDensity)) board.SetWall(cell, true);
            }

            var segments = new List<Segment>();
            for (var i = 0; i < combat.BodyLength - 1; i++)
                segments.Add(new Segment(new Cell(2 - (i + 1), lane), Direction.Right, combat.SegmentHp));

            var player = new Actor("player", ActorKind.Player,
                new Cell(2, lane), combat.PlayerHp, combat.PlayerAttack, combat.PlayerDefense,
                new SnakeBody(segments));

            var enemies = new List<Actor>();
            for (var i = 0; i < enemyCount; i++)
            {
                var x = config.Columns - 2 - i * 2;
                if (x <= 1) break;
                enemies.Add(new Actor($"enemy_{i}", ActorKind.Enemy,
                    new Cell(x, lane), combat.EnemyHp, combat.EnemyAttack, combat.EnemyDefense));
            }

            return new RunState(board, player, enemies, seed, combat);
        }
    }
}

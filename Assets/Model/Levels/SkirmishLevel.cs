using System;

namespace Rougelike.Model
{
    /// <summary>
    /// A tiny, deterministic skirmish level used by the new engine until the level table
    /// (Content/data/levels.json) exists. Keeps the middle lane open so the first actor
    /// tests cannot fail on random walls.
    /// </summary>
    public static class SkirmishLevel
    {
        public static RunState Create(GameConfig config, int seed)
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

            var player = new Actor("player", ActorKind.Player,
                new Cell(1, lane), combat.PlayerHp, combat.PlayerAttack, combat.PlayerDefense);
            var enemy = new Actor("enemy", ActorKind.Enemy,
                new Cell(config.Columns - 2, lane), combat.EnemyHp, combat.EnemyAttack, combat.EnemyDefense);

            return new RunState(board, player, new[] { enemy }, seed);
        }
    }
}

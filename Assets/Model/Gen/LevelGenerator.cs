using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>
    /// Deterministic level builder: the same (config, seed) always produces the same board,
    /// snake, hazards and food. The view, the simulator and the debug endpoint all rebuild
    /// levels through here, so a seed reported in a bug is enough to reproduce it.
    /// </summary>
    public static class LevelGenerator
    {
        public static SnakeRun CreateRun(GameConfig config, int seed)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            var rng = new RandomSource(seed);
            var board = new Board(config.Columns, config.Rows);

            var center = new Cell(config.Columns / 2, config.Rows / 2);
            var length = Math.Min(config.StartLength, config.Columns - 2);
            var body = new List<Cell>();
            for (var i = 0; i < length; i++)
                body.Add(new Cell(center.X - i, center.Y));

            // Keep the spawning strip and its surroundings clear of walls and hazards.
            var protectedCells = new HashSet<Cell>();
            foreach (var part in body)
                for (var dx = -2; dx <= 2; dx++)
                    for (var dy = -2; dy <= 2; dy++)
                        protectedCells.Add(new Cell(part.X + dx, part.Y + dy));

            foreach (var cell in board.Cells())
            {
                if (protectedCells.Contains(cell)) continue;
                if (rng.Chance(config.WallDensity)) board.SetWall(cell, true);
            }

            var run = new SnakeRun(board, config, body, Direction.Right, body[0], rng) { Seed = seed };

            foreach (var cell in board.Cells())
            {
                if (!board.IsOpen(cell)) continue;
                if (protectedCells.Contains(cell)) continue;
                if (run.Occupies(cell)) continue;
                if (rng.Chance(config.HazardChance)) run.AddHazard(cell);
            }

            var freeCells = FreeCells(run);
            if (freeCells.Count > 0) run.SetFood(rng.Pick(freeCells));

            return run;
        }

        public static List<Cell> FreeCells(SnakeRun run)
        {
            var free = new List<Cell>();
            foreach (var cell in run.Board.Cells())
            {
                if (!run.Board.IsOpen(cell)) continue;
                if (run.Occupies(cell)) continue;
                if (run.IsHazard(cell)) continue;
                free.Add(cell);
            }
            return free;
        }
    }
}

using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>
    /// Straight-line bullet resolution on the grid. Player bullets resolve inside the turn
    /// (they cross the map in milliseconds at 500 cells/second); enemy bullets are stored
    /// and advanced one cell per turn by the turn engine.
    /// </summary>
    public static class BulletResolver
    {
        /// <summary>Cells the bullet passes through, stopping before the first wall.</summary>
        public static List<Cell> Trace(Board board, Cell start, Direction direction, int range)
        {
            var cells = new List<Cell>(range);
            var current = start;
            for (var i = 0; i < range; i++)
            {
                current += direction.Delta();
                if (board == null || board.IsWall(current)) break;
                cells.Add(current);
            }
            return cells;
        }

        /// <summary>
        /// Fires one bullet and returns the number of enemies it damaged. Damage is applied
        /// to the first enemy hit on each cell; `pierce` lets it continue past a kill.
        /// </summary>
        public static int Fire(RunState run, Cell start, Direction direction, WeaponDef weapon)
        {
            if (run == null || weapon == null) return 0;
            var hits = 0;
            var remainingPierce = weapon.Pierce;

            foreach (var cell in Trace(run.Board, start, direction, weapon.Range))
            {
                var enemy = EnemyAt(run, cell);
                if (enemy == null) continue;

                enemy.TakeDamage(weapon.Damage);
                hits++;
                if (remainingPierce <= 0) return hits;
                remainingPierce--;
            }

            return hits;
        }

        private static Actor EnemyAt(RunState run, Cell cell)
        {
            foreach (var enemy in run.Enemies)
                if (enemy.IsAlive && enemy.Position == cell) return enemy;
            return null;
        }
    }

    /// <summary>An enemy bullet: one cell per turn, persists across turns until it hits or hits a wall.</summary>
    public sealed class EnemyBullet
    {
        public EnemyBullet(Cell position, Direction direction, int damage, int range)
        {
            Position = position;
            Direction = direction;
            Damage = damage;
            Range = range;
        }

        public Cell Position { get; private set; }
        public Direction Direction { get; }
        public int Damage { get; }
        public int Range { get; private set; }
        public bool Expired => Range <= 0;

        /// <summary>Moves one cell; returns true when it hits a wall or runs out of range.</summary>
        public bool Advance(Board board)
        {
            Position += Direction.Delta();
            Range--;
            return Range <= 0 || board.IsWall(Position);
        }
    }
}

using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>
    /// Bullet resolution. Player bullets are resolved inside the turn (they cross the map at
    /// ~500 cells/s); enemy bullets are entities advanced one cell per turn. Three bullet
    /// types are supported: projectile (stops on hit / pierce), laser (hits all in line),
    /// chain (jumps to nearby targets).
    /// </summary>
    public static class BulletResolver
    {
        public static List<Cell> Trace(Board board, Cell start, Direction direction, int range)
            => TraceVector(board, start, direction.Delta().X, direction.Delta().Y, range);

        public static List<Cell> TraceVector(Board board, Cell start, double dx, double dy, int range)
        {
            var cells = new List<Cell>();
            var length = Math.Sqrt(dx * dx + dy * dy);
            if (length <= 0) return cells;
            dx /= length;
            dy /= length;

            double x = start.X + 0.5;
            double y = start.Y + 0.5;
            var seen = new HashSet<Cell>();
            for (var step = 0; step < range * 4; step++)
            {
                x += dx * 0.25;
                y += dy * 0.25;
                var cell = new Cell((int)Math.Floor(x), (int)Math.Floor(y));
                if (cell == start || !seen.Add(cell)) continue;
                if (board != null && board.IsWall(cell)) break;
                cells.Add(cell);
                if (cells.Count >= range) break;
            }
            return cells;
        }

        /// <summary>Fires one shot along an angle (degrees, 0 = right, 90 = up).</summary>
        public static int FireVector(RunState run, Cell start, double angleDegrees, WeaponDef weapon)
        {
            var radians = angleDegrees * Math.PI / 180.0;
            var cells = TraceVector(run.Board, start, Math.Cos(radians), Math.Sin(radians), weapon.Range);
            return Resolve(run, cells, weapon);
        }

        public static int Fire(RunState run, Cell start, Direction direction, WeaponDef weapon)
            => FireVector(run, start, AngleOf(direction), weapon);

public static PlayerBullet Spawn(Cell start, double angleDegrees, WeaponDef weapon)
        {
            var radians = angleDegrees * Math.PI / 180.0;
            var cos = Math.Cos(radians);
            var sin = Math.Sin(radians);
            int dx = 0, dy = 0;
            if (Math.Abs(cos) >= Math.Abs(sin)) dx = cos >= 0 ? 1 : -1;
            else dy = sin >= 0 ? 1 : -1;

            return new PlayerBullet
            {
                Position = start,
                Dx = dx,
                Dy = dy,
                Damage = weapon.Damage,
                Pierce = weapon.Pierce,
                RangeLeft = weapon.Range,
                Speed = Math.Max(1, weapon.PlayerCellsPerTurn)
            };
        }

        public static double AngleOf(Direction direction)
        {
            switch (direction)
            {
                case Direction.Right: return 0;
                case Direction.Up: return 90;
                case Direction.Left: return 180;
                default: return 270;
            }
        }

        private static int Resolve(RunState run, List<Cell> cells, WeaponDef weapon)
        {
            if (weapon.Bullet == BulletType.Chain) return ResolveChain(run, cells, weapon);

            var hits = 0;
            var remainingPierce = weapon.Bullet == BulletType.Laser ? int.MaxValue : weapon.Pierce;
            var hitOnce = new HashSet<Actor>();

            foreach (var cell in cells)
            {
                var enemy = EnemyAt(run, cell);
                if (enemy == null || !hitOnce.Add(enemy)) continue;

                enemy.TakeDamage(weapon.Damage);
                hits++;
                if (remainingPierce <= 0) return hits;
                remainingPierce--;
            }
            return hits;
        }

        private static int ResolveChain(RunState run, List<Cell> cells, WeaponDef weapon)
        {
            Actor current = null;
            foreach (var cell in cells)
            {
                current = EnemyAt(run, cell);
                if (current != null) break;
            }
            if (current == null) return 0;

            var hits = 0;
            var hit = new HashSet<Actor>();
            var jumps = Math.Max(1, weapon.ChainCount);
            while (current != null && hits < jumps && hit.Add(current))
            {
                current.TakeDamage(weapon.Damage);
                hits++;
                current = NearestEnemy(run, current.Position, weapon.ChainRadius, hit);
            }
            return hits;
        }

        private static Actor NearestEnemy(RunState run, Cell from, int radius, HashSet<Actor> exclude)
        {
            Actor best = null;
            var bestDistance = int.MaxValue;
            foreach (var enemy in run.Enemies)
            {
                if (!enemy.IsAlive || exclude.Contains(enemy)) continue;
                var distance = Math.Abs(enemy.Position.X - from.X) + Math.Abs(enemy.Position.Y - from.Y);
                if (distance > radius || distance >= bestDistance) continue;
                bestDistance = distance;
                best = enemy;
            }
            return best;
        }

        private static Actor EnemyAt(RunState run, Cell cell)
        {
            foreach (var enemy in run.Enemies)
                if (enemy.IsAlive && enemy.Position == cell) return enemy;
            return null;
        }
    }

/// <summary>A player projectile that keeps flying across turns (10 cells/turn by default).</summary>
    public sealed class PlayerBullet
    {
        public Cell Position;
        public int Dx;
        public int Dy;
        public int Damage;
        public int Pierce;
        public int RangeLeft;
        public int Speed;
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

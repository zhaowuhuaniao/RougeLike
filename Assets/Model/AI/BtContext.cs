using System;

namespace Rougelike.Model.Ai
{
    /// <summary>
    /// Immutable snapshot handed to the tree for exactly one Tick. Nodes may only read it;
    /// everything the tree needs is computed up front so evaluation stays a pure function.
    /// </summary>
    public sealed class BtContext
    {
        public BtContext(RunState run, Actor enemy, int turn)
        {
            Run = run;
            Enemy = enemy;
            Player = run.Player;
            Turn = turn;
            EnemyPosition = enemy.Position;
            PlayerPosition = run.Player.Position;
            Distance = DistanceBetween(enemy, run.Player.Position);
            Adjacent = enemy.IsAdjacentTo(run.Player.Position);
            HpPercent = enemy.MaxHp <= 0 ? 0 : enemy.Hp / (double)enemy.MaxHp;
            WeaponReady = enemy.Weapon != null && enemy.Weapon.Ready;
            IsCharging = enemy.IsCharging;
            ChargeRemaining = enemy.ChargeRemaining;
            LastIntent = enemy.Intent;
            CanCharge = CanChargeNow(run, enemy);
            LineOfSight = HasLineOfSight(run, enemy);
            Random = new RandomSource(SubstreamSeed(run.Seed, enemy.Id, turn));
        }

        public RunState Run { get; }
        public Actor Enemy { get; }
        public Actor Player { get; }
        public int Turn { get; }
        public Cell EnemyPosition { get; }
        public Cell PlayerPosition { get; }
        public int Distance { get; }
        public bool Adjacent { get; }
        public double HpPercent { get; }
        public bool WeaponReady { get; }
        public bool IsCharging { get; }
        public int ChargeRemaining { get; }
        public EnemyIntent LastIntent { get; }
        public bool CanCharge { get; }
        public bool LineOfSight { get; }

        /// <summary>Per-enemy, per-turn stream derived from the run seed; never the main sequence.</summary>
        public RandomSource Random { get; }

        public int Cooldown(string skillId)
            => Enemy.SkillCooldowns.TryGetValue(skillId ?? string.Empty, out var value) ? value : 0;

        public int Consecutive(string skillId)
            => Enemy.SkillConsecutive.TryGetValue(skillId ?? string.Empty, out var value) ? value : 0;

        private static int DistanceBetween(Actor enemy, Cell target)
        {
            var best = int.MaxValue;
            foreach (var cell in enemy.Cells)
            {
                var distance = Math.Abs(cell.X - target.X) + Math.Abs(cell.Y - target.Y);
                if (distance < best) best = distance;
            }
            return best == int.MaxValue ? 0 : best;
        }

        private static bool CanChargeNow(RunState run, Actor enemy)
        {
            if (enemy.Weapon == null || !enemy.Weapon.Ready) return false;
            if (enemy.IsAdjacentTo(run.Player.Position)) return true;
            return enemy.Weapon.Def.Kind == WeaponKind.Ranged &&
                   DirectionalLine(run, enemy) is { } direction &&
                   BulletResolver.Trace(run.Board, enemy.Position, direction, enemy.Weapon.Def.Range)
                       .Contains(run.Player.Position);
        }

        private static bool HasLineOfSight(RunState run, Actor enemy)
        {
            if (enemy.Weapon == null || enemy.Weapon.Def.Kind != WeaponKind.Ranged) return false;
            var direction = DirectionalLine(run, enemy);
            if (direction == null) return false;
            return BulletResolver.Trace(run.Board, enemy.Position, direction.Value, enemy.Weapon.Def.Range)
                .Contains(run.Player.Position);
        }

        private static Direction? DirectionalLine(RunState run, Actor enemy)
        {
            var from = enemy.Position;
            var to = run.Player.Position;
            if (from.X == to.X) return to.Y > from.Y ? Direction.Up : Direction.Down;
            if (from.Y == to.Y) return to.X > from.X ? Direction.Right : Direction.Left;
            return null;
        }

        private static int SubstreamSeed(int runSeed, string enemyId, int turn)
        {
            unchecked
            {
                var hash = 2166136261u;
                foreach (var ch in enemyId ?? string.Empty)
                {
                    hash ^= ch;
                    hash *= 16777619u;
                }
                hash ^= (uint)runSeed;
                hash *= 16777619u;
                hash ^= (uint)turn;
                hash *= 16777619u;
                return (int)(hash | 1u);
            }
        }
    }
}

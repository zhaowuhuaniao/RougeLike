using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    public readonly struct CombatTurnResult
    {
        public readonly bool Moved;
        public readonly bool Attacked;
        public readonly bool EnemyKilled;
        public readonly int DamageToEnemy;
        public readonly int DamageToPlayer;
        public readonly int Turn;
        public readonly RunStatus Status;

        public CombatTurnResult(bool moved, bool attacked, bool enemyKilled, int damageToEnemy,
            int damageToPlayer, int turn, RunStatus status)
        {
            Moved = moved;
            Attacked = attacked;
            EnemyKilled = enemyKilled;
            DamageToEnemy = damageToEnemy;
            DamageToPlayer = damageToPlayer;
            Turn = turn;
            Status = status;
        }
    }

    /// <summary>
    /// The new turn loop, fixed order: player phase first, environment phase second.
    /// A blocked move (wall) consumes nothing; every accepted action advances the turn
    /// exactly once after the environment has acted.
    /// </summary>
    public sealed class TurnEngine
    {
        private readonly RunState _run;

        public TurnEngine(RunState run)
        {
            _run = run ?? throw new ArgumentNullException(nameof(run));
        }

        public RunState Run => _run;

        public CombatTurnResult Move(Direction direction)
        {
            if (_run.Status != RunStatus.Playing)
                return Snapshot(false, false, false, 0, 0);

            var moved = false;
            var attacked = false;
            var killed = false;
            var damageToEnemy = 0;
            var target = _run.Player.Position + direction.Delta();

            if (!_run.Board.IsWall(target))
            {
                var enemy = EnemyAt(target);
                if (enemy != null)
                {
                    attacked = true;
                    damageToEnemy = _run.Player.DamageAgainst(enemy);
                    enemy.TakeDamage(damageToEnemy);
                    killed = !enemy.IsAlive;
                }
                else
                {
                    _run.Player.Position = target;
                    moved = true;
                }
            }

            var damageToPlayer = 0;
            if (moved || attacked)
            {
                damageToPlayer = ResolveEnvironment();
                _run.AdvanceTurn();
            }

            if (!_run.Player.IsAlive) _run.End(RunStatus.Dead);
            else if (!HasLivingEnemies()) _run.End(RunStatus.Cleared);

            return Snapshot(moved, attacked, killed, damageToEnemy, damageToPlayer);
        }

        private CombatTurnResult Snapshot(bool moved, bool attacked, bool killed, int damageToEnemy, int damageToPlayer)
            => new CombatTurnResult(moved, attacked, killed, damageToEnemy, damageToPlayer, _run.Turn, _run.Status);

        private Actor EnemyAt(Cell cell)
        {
            foreach (var enemy in _run.Enemies)
                if (enemy.IsAlive && enemy.Position == cell) return enemy;
            return null;
        }

        private bool HasLivingEnemies()
        {
            foreach (var enemy in _run.Enemies)
                if (enemy.IsAlive) return true;
            return false;
        }

        /// <summary>Enemies act in list order; each one attacks if adjacent, otherwise steps one cell.</summary>
        private int ResolveEnvironment()
        {
            var damageToPlayer = 0;
            foreach (var enemy in _run.Enemies)
            {
                if (!enemy.IsAlive) continue;

                if (enemy.IsAdjacentTo(_run.Player.Position))
                {
                    var dealt = enemy.DamageAgainst(_run.Player);
                    damageToPlayer += _run.Player.TakeDamage(dealt);
                    if (!_run.Player.IsAlive) break;
                    continue;
                }

                var step = ChooseStep(enemy.Position, _run.Player.Position);
                if (step.HasValue) enemy.Position = step.Value;
            }
            return damageToPlayer;
        }

        /// <summary>Greedy step: axis with the larger gap first, then the other; walls block both.</summary>
        private Cell? ChooseStep(Cell from, Cell to)
        {
            var dx = Math.Sign(to.X - from.X);
            var dy = Math.Sign(to.Y - from.Y);
            var candidates = new List<Cell>(2);
            if (Math.Abs(to.X - from.X) >= Math.Abs(to.Y - from.Y))
            {
                if (dx != 0) candidates.Add(new Cell(from.X + dx, from.Y));
                if (dy != 0) candidates.Add(new Cell(from.X, from.Y + dy));
            }
            else
            {
                if (dy != 0) candidates.Add(new Cell(from.X, from.Y + dy));
                if (dx != 0) candidates.Add(new Cell(from.X + dx, from.Y));
            }

            foreach (var candidate in candidates)
                if (_run.IsWalkable(candidate)) return candidate;
            return null;
        }
    }
}

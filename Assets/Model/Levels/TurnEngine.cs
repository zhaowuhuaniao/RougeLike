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
        public readonly int ShotsFired;
        public readonly int Turn;
        public readonly RunStatus Status;

        public CombatTurnResult(bool moved, bool attacked, bool enemyKilled, int damageToEnemy,
            int damageToPlayer, int turn, RunStatus status, int shotsFired = 0)
        {
            Moved = moved;
            Attacked = attacked;
            EnemyKilled = enemyKilled;
            DamageToEnemy = damageToEnemy;
            DamageToPlayer = damageToPlayer;
            ShotsFired = shotsFired;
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
                return Snapshot(false, false, false, 0, 0, 0);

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
                    _run.Player.MoveTo(target, direction);
                    moved = true;
                }
            }

            var damageToPlayer = 0;
            var shotsFired = 0;
            if (moved || attacked)
            {
                shotsFired = FirePlayerWeapon();
                damageToPlayer = ResolveEnvironment();
                _run.AdvanceTurn();
                _run.PlayerWeapon?.Tick();
                _run.Player.Body?.Regenerate((float)(_run.Combat?.RegenPerTurn ?? 0));
            }

            if (!_run.Player.IsAlive) _run.End(RunStatus.Dead);
            else if (!HasLivingEnemies()) _run.End(RunStatus.Cleared);

            return Snapshot(moved, attacked, killed, damageToEnemy, damageToPlayer, shotsFired);
        }

        private CombatTurnResult Snapshot(bool moved, bool attacked, bool killed, int damageToEnemy, int damageToPlayer, int shotsFired)
            => new CombatTurnResult(moved, attacked, killed, damageToEnemy, damageToPlayer, _run.Turn, _run.Status, shotsFired);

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

        /// <summary>Ranged weapon fires at the end of the player phase, from the head's two sides.</summary>
        private int FirePlayerWeapon()
        {
            var weapon = _run.PlayerWeapon;
            if (weapon == null || weapon.Def.Kind != WeaponKind.Ranged || !weapon.Ready) return 0;
            if (!HasLivingEnemies()) return 0;

            weapon.Consume();
            var fired = 0;
            foreach (var direction in SideDirections(_run.Player.Facing))
            {
                for (var i = 0; i < weapon.Def.BulletCount; i++)
                {
                    BulletResolver.Fire(_run, _run.Player.Position, direction, weapon.Def);
                    fired++;
                }
            }
            return fired;
        }

        private static IEnumerable<Direction> SideDirections(Direction facing)
        {
            switch (facing)
            {
                case Direction.Up:
                case Direction.Down:
                    return new[] { Direction.Left, Direction.Right };
                default:
                    return new[] { Direction.Up, Direction.Down };
            }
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

                var step = Pathfinder.NextStep(_run.Board, enemy.Position, _run.Player.Position,
                    cell => _run.IsOccupied(cell) && cell != enemy.Position);
                if (step.HasValue) enemy.Position = step.Value;
            }
            return damageToPlayer;
        }

        
    }
}

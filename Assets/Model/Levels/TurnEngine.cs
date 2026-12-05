using System;
using System.Collections.Generic;
using Rougelike.Model.Ai;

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
        public readonly int ShotsFired;

        public CombatTurnResult(bool moved, bool attacked, bool enemyKilled, int damageToEnemy,
            int damageToPlayer, int turn, RunStatus status, int shotsFired = 0)
        {
            Moved = moved;
            Attacked = attacked;
            EnemyKilled = enemyKilled;
            DamageToEnemy = damageToEnemy;
            DamageToPlayer = damageToPlayer;
            Turn = turn;
            Status = status;
            ShotsFired = shotsFired;
        }
    }

    /// <summary>
    /// 固定的回合顺序：玩家阶段，然后是玩家的远程武器，接着是
    /// 环境（先所有敌人，再敌方子弹）。每个被接受的动作推进一个
    /// 回合；敌人命中前需蓄力两回合（GDD combat-bullets §1）。
    /// </summary>
    public sealed partial class TurnEngine
    {
        private readonly RunState _run;

        public TurnEngine(RunState run)
        {
            _run = run ?? throw new ArgumentNullException(nameof(run));
        }

        public RunState Run => _run;

        /// <summary>玩家是否还能行动：正常进行中，或清层后仍在走向传送门。</summary>
        private bool CanAct()
            => _run.Status == RunStatus.Playing
               || (_run.Status == RunStatus.Cleared && !_run.PortalEntered);

        public CombatTurnResult Move(Direction direction)
        {
            if (!CanAct() || _run.ActionsLeft <= 0)
                return Snapshot(false, false, false, 0, 0, 0);

            var aliveBefore = CountAlive();
            var action = TryPlayerAction(direction);
            var moved = action.Moved;
            var attacked = action.Attacked;
            var killed = action.Killed;
            var damageToEnemy = action.Damage;
            if (moved || attacked) _run.ConsumeAction();

            var damageToPlayer = 0;
            var shotsFired = 0;
            // 行动点用尽才进入环境阶段；香蕉回合里第一步不结算，第二步才结算。
            if ((moved || attacked) && _run.ActionsLeft <= 0)
                (damageToPlayer, shotsFired) = RunEnvironmentPhase(aliveBefore);

            return ResolveOutcome(moved, attacked, killed, damageToEnemy, damageToPlayer, shotsFired);
        }

        /// <summary>
        /// 跳过玩家阶段：本回合不移动、不攻击，一次清空剩余行动点，
        /// 然后照常走环境阶段（武器开火、敌人行动、回合 +1、行动点回满）。
        /// 不能行动时返回空快照，不推进回合。
        /// </summary>
        public CombatTurnResult Wait()
        {
            if (!CanAct() || _run.ActionsLeft <= 0)
                return Snapshot(false, false, false, 0, 0, 0);

            var aliveBefore = CountAlive();
            while (_run.ActionsLeft > 0) _run.ConsumeAction();
            var (damageToPlayer, shotsFired) = RunEnvironmentPhase(aliveBefore);
            return ResolveOutcome(false, false, false, 0, damageToPlayer, shotsFired);
        }

        /// <summary>
        /// 回合末处理：玩家武器开火、玩家子弹推进、环境阶段（敌人与敌弹）、
        /// 回合 +1、武器冷却 Tick、身体回血、击杀金币与下一回合开始。
        /// Move 与 Wait 共用这一段，保证「跳过操作」时世界照常运转。
        /// </summary>
        private (int DamageToPlayer, int ShotsFired) RunEnvironmentPhase(int aliveBefore)
        {
            var shotsFired = FirePlayerWeapon();
            AdvancePlayerBullets();
            var damageToPlayer = ResolveEnvironment();
            _run.AdvanceTurn();
            _run.PlayerWeapon?.Tick();
            foreach (var enemy in _run.Enemies) enemy.Weapon?.Tick();
            _run.Player.Body?.Regenerate((float)(_run.Combat?.RegenPerTurn ?? 0));
            var killedCount = aliveBefore - CountAlive();
            if (killedCount > 0) _run.RunGold += killedCount * (_run.Combat?.EnemyGold ?? 0);
            _run.BeginTurn();
            return (damageToPlayer, shotsFired);
        }

        /// <summary>动作结算后的统一收尾：死亡、清层开传送门、踏入传送门。</summary>
        private CombatTurnResult ResolveOutcome(bool moved, bool attacked, bool killed, int damageToEnemy,
            int damageToPlayer, int shotsFired)
        {
            if (!_run.Player.IsAlive) _run.End(RunStatus.Dead);
            else if (!HasLivingEnemies())
            {
                _run.End(RunStatus.Cleared);
                if (!_run.PortalOpen)
                {
                    var portal = PortalPlacement.Choose(_run);
                    if (portal.HasValue) _run.OpenPortal(portal.Value);
                }
            }

            if (_run.PortalOpen && _run.Player.Position == _run.Portal.Value) _run.EnterPortal();

            return Snapshot(moved, attacked, killed, damageToEnemy, damageToPlayer, shotsFired);
        }

        private CombatTurnResult Snapshot(bool moved, bool attacked, bool killed, int damageToEnemy,
            int damageToPlayer, int shotsFired)
            => new CombatTurnResult(moved, attacked, killed, damageToEnemy, damageToPlayer, _run.Turn, _run.Status, shotsFired);

        private Actor EnemyAt(Cell cell)
        {
            foreach (var enemy in _run.Enemies)
                if (enemy.IsAlive && enemy.Position == cell) return enemy;
            return null;
        }

        private int CountAlive()
        {
            var count = 0;
            foreach (var enemy in _run.Enemies) if (enemy.IsAlive) count++;
            return count;
        }

        private bool HasLivingEnemies()
        {
            foreach (var enemy in _run.Enemies)
                if (enemy.IsAlive) return true;
            return false;
        }



        private static Direction? DirectionToward(Cell from, Cell to)
        {
            if (from.Y == to.Y && from.X != to.X) return to.X > from.X ? Direction.Right : Direction.Left;
            if (from.X == to.X && from.Y != to.Y) return to.Y > from.Y ? Direction.Up : Direction.Down;
            return null;
        }
    }
}

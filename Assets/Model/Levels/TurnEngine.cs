using System;
using System.Collections.Generic;
using Rougelike.Model.Ai;

namespace Rougelike.Model
{
    /// <summary>一次 Move / Wait 的结果快照：动作是否发生、伤害、当前回合与状态，以及按序事件。</summary>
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

        /// <summary>本回合按实际结算顺序产生的只读事件，供表现层消费。</summary>
        public readonly IReadOnlyList<CombatEvent> Events;

        /// <summary>构造结果快照；events 为 null 时填空数组，调用方无需判空。</summary>
        public CombatTurnResult(bool moved, bool attacked, bool enemyKilled, int damageToEnemy,
            int damageToPlayer, int turn, RunStatus status, int shotsFired = 0,
            IReadOnlyList<CombatEvent> events = null)
        {
            Moved = moved;
            Attacked = attacked;
            EnemyKilled = enemyKilled;
            DamageToEnemy = damageToEnemy;
            DamageToPlayer = damageToPlayer;
            Turn = turn;
            Status = status;
            ShotsFired = shotsFired;
            Events = events ?? Array.Empty<CombatEvent>();
        }
    }

    /// <summary>
    /// 固定的五阶段回合流程：回合开始（状态/增益计时、行动点重置）→
    /// 玩家阶段（动作、武器自动开火、玩家子弹）→ 怪物阶段（敌人决策、蓄力、
    /// 移动、出手）→ 环境阶段（敌弹，以及未来的陷阱/毒雾/增援）→ 结算阶段
    /// （死亡/清层/传送门、金币、冷却、回合 +1、下一回合开始）。
    /// 身体节不再每回合自动回血；自动回血机制已移除，后续由道具提供。
    /// 每个被接受的动作推进一个回合。敌人先在射程外移动，站定且能打到
    /// 玩家时才起手蓄力；出手后进入数据配置的后摇，后摇结束才会重新行动。
    /// </summary>
    public sealed partial class TurnEngine
    {
        private readonly RunState _run;

        /// <summary>本回合的事件缓冲；每次 Move / Wait 开头重建，结果里持有副本。</summary>
        private List<CombatEvent> _events = new List<CombatEvent>();

        /// <summary>
        /// 玩家阶段的产出：动作结果、开火数，以及本回合是否继续进入
        /// 怪物/环境/结算阶段（行动点耗尽才继续）。
        /// </summary>
        private readonly struct PlayerPhaseResult
        {
            public readonly bool Moved;
            public readonly bool Attacked;
            public readonly bool Killed;
            public readonly int Damage;
            public readonly int ShotsFired;
            public readonly bool Resolved;

            /// <summary>构造玩家阶段结果；Resolved 为 true 表示已跑完开火/子弹推进，可进入后续阶段。</summary>
            public PlayerPhaseResult(bool moved, bool attacked, bool killed, int damage,
                int shotsFired, bool resolved)
            {
                Moved = moved;
                Attacked = attacked;
                Killed = killed;
                Damage = damage;
                ShotsFired = shotsFired;
                Resolved = resolved;
            }
        }

        /// <summary>绑定一份 RunState；回合数据都写在 RunState 上，引擎本身不另存可变状态。</summary>
        public TurnEngine(RunState run)
        {
            _run = run ?? throw new ArgumentNullException(nameof(run));
        }

        public RunState Run => _run;

        /// <summary>开始新回合的事件记录；早退路径也会得到空列表。</summary>
        private void BeginEvents() => _events = new List<CombatEvent>();

        /// <summary>向本回合缓冲追加一条事件；调用前必须已执行 BeginEvents。</summary>
        private void Emit(CombatEvent combatEvent) => _events.Add(combatEvent);

        /// <summary>玩家是否还能行动：正常进行中，或清层后仍在走向传送门。</summary>
        private bool CanAct()
            => _run.Status == RunStatus.Playing
               || (_run.Status == RunStatus.Cleared && !_run.PortalEntered);

        /// <summary>
        /// 移动 / 撞击 / 拾取。动作成立且行动点耗尽时，依次跑怪物、环境与结算阶段；
        /// 行动点还有剩余（香蕉）或动作没成立（撞墙）时，只做死亡/清层/传送门收尾，
        /// 不推进回合。
        /// </summary>
        public CombatTurnResult Move(Direction direction)
        {
            BeginEvents();
            if (!CanAct() || _run.ActionsLeft <= 0)
                return Snapshot(false, false, false, 0, 0, 0);

            var aliveBefore = CountAlive();
            var player = RunPlayerPhase(direction);
            // 行动点没用完（香蕉回合的第一步）或动作没成立（撞墙）：不推进回合，
            // 但仍要走一遍死亡/清层/传送门收尾，与拆分前一致。
            if (!player.Resolved)
            {
                ApplyOutcome();
                return Snapshot(player.Moved, player.Attacked, player.Killed, player.Damage, 0, 0);
            }

            var damageToPlayer = RunMonsterPhase();
            damageToPlayer += RunEnvironmentPhase();
            return RunSettlementPhase(player.Moved, player.Attacked, player.Killed, player.Damage,
                damageToPlayer, player.ShotsFired, aliveBefore);
        }

        /// <summary>
        /// 跳过玩家阶段：本回合不移动、不攻击，一次清空剩余行动点，
        /// 然后照常走怪物/环境/结算阶段（武器开火、敌人行动、回合 +1、行动点回满）。
        /// 不能行动时返回空快照，不推进回合。
        /// </summary>
        public CombatTurnResult Wait()
        {
            BeginEvents();
            if (!CanAct() || _run.ActionsLeft <= 0)
                return Snapshot(false, false, false, 0, 0, 0);

            var aliveBefore = CountAlive();
            var player = RunPlayerPhase();
            var damageToPlayer = RunMonsterPhase();
            damageToPlayer += RunEnvironmentPhase();
            return RunSettlementPhase(false, false, false, 0, damageToPlayer, player.ShotsFired, aliveBefore);
        }

        /// <summary>
        /// 回合开始阶段：状态/增益计时与行动点重置。目前只有 RunState.BeginTurn
        /// 的既有行为；未来新增的回合开始触发也放在这里。
        /// </summary>
        private void RunStartPhase()
        {
            _run.BeginTurn();
        }

        /// <summary>
        /// 结算与回合结束阶段：死亡/清层/传送门 → 击杀金币 → 武器冷却 -1 →
        /// 回合 +1 → 下一回合开始（RunStartPhase，行动点重置在这里）。
        /// 身体节不在这里回血：自动回血已移除，回血只由后续道具效果显式提供。
        /// </summary>
        private CombatTurnResult RunSettlementPhase(bool moved, bool attacked, bool killed,
            int damageToEnemy, int damageToPlayer, int shotsFired, int aliveBefore)
        {
            // 死亡、清层开传送门、踏入传送门：先把本回合的结果落进 RunState。
            ApplyOutcome();

            // 击杀金币：按本回合开始到现在的存活敌人差值结算。
            var killedCount = aliveBefore - CountAlive();
            if (killedCount > 0) _run.RunGold += killedCount * (_run.Combat?.EnemyGold ?? 0);

            _run.PlayerWeapon?.Tick();
            foreach (var enemy in _run.Enemies) enemy.Weapon?.Tick();

            _run.AdvanceTurn();
            RunStartPhase();

            return Snapshot(moved, attacked, killed, damageToEnemy, damageToPlayer, shotsFired);
        }

        /// <summary>动作结算后的统一收尾：死亡、清层开传送门、踏入传送门。</summary>
        private void ApplyOutcome()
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
        }

        /// <summary>把本回合累积结果与当前 RunState 打包成返回值；事件复制一份，不暴露可变缓冲。</summary>
        private CombatTurnResult Snapshot(bool moved, bool attacked, bool killed, int damageToEnemy,
            int damageToPlayer, int shotsFired)
            => new CombatTurnResult(moved, attacked, killed, damageToEnemy, damageToPlayer, _run.Turn,
                _run.Status, shotsFired, _events.ToArray());

        /// <summary>
        /// 返回占据该格的敌人。Boss 占 size×size 格，必须按足迹判定；
        /// 只比较 Position 会把 2×2 Boss 当成锚点一格，另外三格可被走进去。
        /// </summary>
        private Actor EnemyAt(Cell cell)
        {
            foreach (var enemy in _run.Enemies)
                if (enemy.IsAlive && enemy.Occupies(cell)) return enemy;
            return null;
        }

        /// <summary>当前存活敌人数；结算金币用“本回合前 - 本回合后”的差值判断击杀。</summary>
        private int CountAlive()
        {
            var count = 0;
            foreach (var enemy in _run.Enemies) if (enemy.IsAlive) count++;
            return count;
        }

        /// <summary>是否还有活着的敌人；清层判定只看它，与飞行中的敌弹无关。</summary>
        private bool HasLivingEnemies()
        {
            foreach (var enemy in _run.Enemies)
                if (enemy.IsAlive) return true;
            return false;
        }



        /// <summary>两格共线时返回从 from 指向 to 的方向；不共线返回 null。</summary>
        private static Direction? DirectionToward(Cell from, Cell to)
        {
            if (from.Y == to.Y && from.X != to.X) return to.X > from.X ? Direction.Right : Direction.Left;
            if (from.X == to.X && from.Y != to.Y) return to.Y > from.Y ? Direction.Up : Direction.Down;
            return null;
        }
    }
}

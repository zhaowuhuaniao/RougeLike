using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>
    /// 一次 Run 所拥有的全部内容：棋盘、玩家、敌人、回合计数器
    /// 以及 Run 状态。各系统接收这个对象，彼此之间不直接访问对方内部。
    /// </summary>
    public sealed class RunState
    {
        private readonly List<Actor> _enemies;

        public RunState(Board board, Actor player, IEnumerable<Actor> enemies, int seed, CombatConfig combat = null, WeaponState weapon = null)
        {
            Board = board ?? throw new ArgumentNullException(nameof(board));
            Player = player ?? throw new ArgumentNullException(nameof(player));
            _enemies = new List<Actor>(enemies ?? throw new ArgumentNullException(nameof(enemies)));
            Seed = seed;
            SpawnCell = player.Position;
            Combat = combat;
            PlayerWeapon = weapon;
        }

        public Board Board { get; }
        public Actor Player { get; }
        public IReadOnlyList<Actor> Enemies => _enemies;
        public int Turn { get; private set; }
        public RunStatus Status { get; private set; } = RunStatus.Playing;
        public int Seed { get; }

        /// <summary>关卡开始时玩家的位置；传送门距离从这里量起。</summary>
        public Cell SpawnCell { get; }
        public CombatConfig Combat { get; }

        /// <summary>本关获得的金币；CombatSession 会把它同步进 RunStats。</summary>
        public int RunGold { get; set; }
        public WeaponState PlayerWeapon { get; }
        public List<EnemyBullet> EnemyBullets { get; } = new List<EnemyBullet>();

        public List<PlayerBullet> PlayerBullets { get; } = new List<PlayerBullet>();

        public List<DroppedItem> Drops { get; } = new List<DroppedItem>();

public EquipmentDatabase Equipment { get; set; }

        public ItemDatabase Items { get; set; }

public List<Pickup> Pickups { get; } = new List<Pickup>();

        /// <summary>本局中每一种行为技能被选择的次数。</summary>
        public Dictionary<string, int> SkillUses { get; } = new Dictionary<string, int>();

        /// <summary>传送门所在的格子，清空本关后开启。</summary>
        public Cell? Portal { get; private set; }

        public bool PortalOpen => Portal.HasValue;

        public bool PortalEntered { get; private set; }

        public void OpenPortal(Cell cell)
        {
            Portal = cell;
        }

        public void EnterPortal()
        {
            if (!PortalOpen) return;
            PortalEntered = true;
        }

        /// <summary>本回合玩家剩余的行动次数（通常为 1，香蕉增益生效时为 2）。</summary>
        public int ActionsLeft { get; private set; } = 1;

        /// <summary>额外行动（香蕉）还能持续多少回合。</summary>
        public int ExtraActionTurns { get; private set; }

        /// <summary>本回合开始阶段重置出的行动点数（含额外行动），供 HUD 显示“剩余/上限”。</summary>
        public int ActionsPerTurn => _actionsAtTurnStart;

        private int _actionsAtTurnStart = 1;

        public void GrantExtraActions(int turns)
        {
            if (turns > ExtraActionTurns) ExtraActionTurns = turns;
        }

        /// <summary>每回合开始时调用：重置行动点，并让增益减少一回合。</summary>
        public void BeginTurn()
        {
            // 只有真正用掉了额外行动的回合，才会消耗一回合增益。
            if (_actionsAtTurnStart > 1 && ExtraActionTurns > 0) ExtraActionTurns--;
            _actionsAtTurnStart = BaseActionsPerTurn() + (ExtraActionTurns > 0 ? 1 : 0);
            ActionsLeft = _actionsAtTurnStart;
        }

        /// <summary>
        /// 每回合的行动点只有整数含义：移动属性是 float（百分比可能算出 1.9），
        /// 在这里向下取整并保证至少 1 点。香蕉等“额外行动”在取整之后再叠加。
        /// </summary>
        private int BaseActionsPerTurn()
        {
            var move = Combat != null ? Combat.PlayerMove : 1f;
            return Math.Max(1, (int)Math.Floor(move));
        }

        public void ConsumeAction()
        {
            if (ActionsLeft > 0) ActionsLeft--;
        }

        /// <summary>
        /// 玩家的全部占位格：活着的蛇头，加上所有存活身体节。
        /// 只读，按固定顺序枚举：头在最前，身体节从头到尾；同一格可能重复出现。
        /// </summary>
        public IEnumerable<Cell> PlayerCells
        {
            get
            {
                if (Player.IsAlive) yield return Player.Position;
                var body = Player.Body;
                if (body == null) yield break;
                foreach (var segment in body.Segments)
                    if (segment.IsAlive) yield return segment.Position;
            }
        }

        /// <summary>该格是否属于玩家占位：蛇头或任意一个存活身体节。</summary>
        public bool IsPlayerCell(Cell cell)
        {
            if (Player.IsAlive && Player.Position == cell) return true;
            var body = Player.Body;
            if (body == null) return false;
            foreach (var segment in body.Segments)
                if (segment.IsAlive && segment.Position == cell) return true;
            return false;
        }

        public Actor ActorAt(Cell cell)
        {
            if (Player.IsAlive && Player.Position == cell) return Player;
            foreach (var enemy in _enemies)
                if (enemy.IsAlive && enemy.Occupies(cell)) return enemy;
            return null;
        }

        public bool IsOccupied(Cell cell) => ActorAt(cell) != null;

        public bool IsWalkable(Cell cell) => Board.IsOpen(cell) && !IsOccupied(cell);

        public IEnumerable<Actor> AliveEnemies
        {
            get
            {
                foreach (var enemy in _enemies)
                    if (enemy.IsAlive) yield return enemy;
            }
        }

        public void AdvanceTurn() => Turn++;

        /// <summary>结束本局，只生效一次；之后的调用无法覆盖最初的结果。</summary>
        public void End(RunStatus status)
        {
            if (Status == RunStatus.Playing) Status = status;
        }
    }
}

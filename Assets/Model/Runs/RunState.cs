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

        /// <summary>
        /// 建立一局的状态：棋盘、玩家、敌人列表、种子与本关战斗数值。
        /// 敌人列表会复制一份，调用方之后再改原集合不会影响本局。
        /// </summary>
        public RunState(Board board, Actor player, IEnumerable<Actor> enemies, int seed, CombatConfig combat = null, WeaponState weapon = null)
        {
            Board = board ?? throw new ArgumentNullException(nameof(board));
            Player = player ?? throw new ArgumentNullException(nameof(player));
            _enemies = new List<Actor>(enemies ?? throw new ArgumentNullException(nameof(enemies)));
            Seed = seed;
            // 出生点是“离出生点最远”传送门规则的基准，必须在任何移动之前记录。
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
        /// <summary>本关生效的战斗数值，可能已叠加局外成长；为空时各读取点按默认值兜底。</summary>
        public CombatConfig Combat { get; }

        /// <summary>本关获得的金币；CombatSession 会把它同步进 RunStats。</summary>
        public int RunGold { get; set; }
        /// <summary>玩家当前武器；本局内不换武器，冷却记在 WeaponState 上。</summary>
        public WeaponState PlayerWeapon { get; }
        /// <summary>尚未结算的敌方子弹；环境阶段逐格推进，命中或撞墙后移除。</summary>
        public List<EnemyBullet> EnemyBullets { get; } = new List<EnemyBullet>();

        /// <summary>尚在飞行的玩家子弹；玩家阶段结束时按速度推进，跨回合保留。</summary>
        public List<PlayerBullet> PlayerBullets { get; } = new List<PlayerBullet>();

        /// <summary>掉落在地上的装备；蛇头踏入时装到空的身体槽位，没有空槽则留在地上。</summary>
        public List<DroppedItem> Drops { get; } = new List<DroppedItem>();

        /// <summary>装备数据库；为空表示本局不支持装备。</summary>
public EquipmentDatabase Equipment { get; set; }

        /// <summary>道具数据库；为空表示本局不生成道具。</summary>
        public ItemDatabase Items { get; set; }

        /// <summary>本关尚未拾取的道具；蛇头踏入时按道具类型立即生效，然后从列表移除。</summary>
public List<Pickup> Pickups { get; } = new List<Pickup>();

        /// <summary>本局中每一种行为技能被选择的次数。</summary>
        public Dictionary<string, int> SkillUses { get; } = new Dictionary<string, int>();

        /// <summary>传送门所在的格子，清空本关后开启。</summary>
        public Cell? Portal { get; private set; }

        public bool PortalOpen => Portal.HasValue;

        public bool PortalEntered { get; private set; }

        /// <summary>清层后打开传送门；只记录格子，距离/可走性由 PortalPlacement 保证。</summary>
        public void OpenPortal(Cell cell)
        {
            Portal = cell;
        }

        /// <summary>标记玩家已踏入传送门；未开启时调用无效果，重复调用也不会改状态。</summary>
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

        /// <summary>施加“额外行动”增益；已有更长持续时间时保持不变（只延长不缩短）。</summary>
        public void GrantExtraActions(int turns)
        {
            if (turns > ExtraActionTurns) ExtraActionTurns = turns;
        }

        /// <summary>每回合开始时调用：重置行动点，并让增益减少一回合。</summary>
        public void BeginTurn()
        {
            // 只有真正用掉了额外行动的回合，才会消耗一回合增益。
            // 行动点重置只在这里做；结算阶段只负责把回合计数 +1。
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

        /// <summary>消耗一点行动点；已经为 0 时保持不变，不会出现负数。</summary>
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

        /// <summary>
        /// 返回占据该格的角色：先查玩家，再查敌人（Boss 按整块足迹占格）。
        /// 空格或已死亡角色都返回 null。
        /// </summary>
        public Actor ActorAt(Cell cell)
        {
            if (Player.IsAlive && Player.Position == cell) return Player;
            foreach (var enemy in _enemies)
                if (enemy.IsAlive && enemy.Occupies(cell)) return enemy;
            return null;
        }

        /// <summary>该格是否有角色占据；等价于 ActorAt(cell) != null。</summary>
        public bool IsOccupied(Cell cell) => ActorAt(cell) != null;

        /// <summary>可通行 = 在棋盘内、不是墙，且没有角色占据。</summary>
        public bool IsWalkable(Cell cell) => Board.IsOpen(cell) && !IsOccupied(cell);

        /// <summary>当前存活敌人的只读枚举，按创建顺序产出；已死亡的敌人会被跳过。</summary>
        public IEnumerable<Actor> AliveEnemies
        {
            get
            {
                foreach (var enemy in _enemies)
                    if (enemy.IsAlive) yield return enemy;
            }
        }

        /// <summary>回合计数 +1；行动点不在这里重置，由下一回合的 BeginTurn 负责。</summary>
        public void AdvanceTurn() => Turn++;

        /// <summary>结束本局，只生效一次；之后的调用无法覆盖最初的结果。</summary>
        public void End(RunStatus status)
        {
            if (Status == RunStatus.Playing) Status = status;
        }
    }
}

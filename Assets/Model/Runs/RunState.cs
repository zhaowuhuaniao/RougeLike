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

        /// <summary>本局累计获得的金币；跨关时写入 RunCarry，下一关从快照恢复后继续累加。</summary>
        public int RunGold { get; set; }
        /// <summary>
        /// 玩家当前武器；本局内可通过踩地上的武器交换，冷却记在 WeaponState 上。
        /// 只允许 RunState 内部的交换逻辑改写。
        /// </summary>
        public WeaponState PlayerWeapon { get; private set; }
        /// <summary>尚未结算的敌方子弹；环境阶段逐格推进，命中或撞墙后移除。</summary>
        public List<EnemyBullet> EnemyBullets { get; } = new List<EnemyBullet>();

        /// <summary>尚在飞行的玩家子弹；玩家阶段结束时按速度推进，跨回合保留。</summary>
        public List<PlayerBullet> PlayerBullets { get; } = new List<PlayerBullet>();

        /// <summary>掉落在地上的装备；蛇头踏入时装到空的身体槽位，没有空槽则留在地上。</summary>
        public List<DroppedItem> Drops { get; } = new List<DroppedItem>();

        /// <summary>装备数据库；为空表示本局不支持装备。</summary>
public EquipmentDatabase Equipment { get; set; }

        /// <summary>武器数据库；交换地上的武器时用它把 id 变成运行时武器。</summary>
        public WeaponDatabase Weapons { get; set; }

        /// <summary>道具数据库；为空表示本局不生成道具。</summary>
        public ItemDatabase Items { get; set; }

        /// <summary>本关尚未拾取的道具；蛇头踏入时按道具类型立即生效，然后从列表移除。</summary>
public List<Pickup> Pickups { get; } = new List<Pickup>();

        /// <summary>
        /// 地上的武器；蛇头踩到该格时与手上的武器交换。
        /// 开局房间用它放两把可交换武器，进入 A1 后列表为空。
        /// </summary>
        public List<WeaponPickup> WeaponPickups { get; } = new List<WeaponPickup>();

        /// <summary>本局中每一种行为技能被选择的次数。</summary>
        public Dictionary<string, int> SkillUses { get; } = new Dictionary<string, int>();

        /// <summary>已获得道具的 id → 数量；按 id 稳定排序，跨关时原样带进下一关。</summary>
        private readonly SortedDictionary<string, int> _itemCounts =
            new SortedDictionary<string, int>(StringComparer.Ordinal);

        /// <summary>道具数量的只读视图；外部只能通过 <see cref="AddItem"/> 增加。</summary>
        public IReadOnlyDictionary<string, int> ItemCounts => _itemCounts;

        /// <summary>
        /// 已获得攻击道具提供的攻击加成总和（kind=attack 的 amount × 数量）。
        /// 拾取时即时累加；跨关重建时用 <see cref="RecomputeItemBonus"/> 从 ItemCounts 重算。
        /// </summary>
        public int ItemAttackBonus { get; private set; }

        /// <summary>登记一件拾取到的道具；空 id 忽略，同一 id 数量 +1。</summary>
        public void AddItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return;
            _itemCounts.TryGetValue(itemId, out var count);
            _itemCounts[itemId] = count + 1;
        }

        /// <summary>查询某件道具的累计数量；没有时返回 0。</summary>
        public int ItemCount(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return 0;
            return _itemCounts.TryGetValue(itemId, out var count) ? count : 0;
        }

        /// <summary>累加一次攻击道具加成；非正数忽略，避免回退时把加成扣成负数。</summary>
        public void AddItemAttackBonus(int amount)
        {
            if (amount > 0) ItemAttackBonus += amount;
        }

        /// <summary>用跨关快照替换道具数量；只保留正数，重建时先清空再整体覆盖。</summary>
        public void RestoreItemCounts(IReadOnlyDictionary<string, int> counts)
        {
            _itemCounts.Clear();
            if (counts == null) return;
            foreach (var pair in counts)
            {
                if (string.IsNullOrEmpty(pair.Key) || pair.Value <= 0) continue;
                _itemCounts[pair.Key] = pair.Value;
            }
        }

        /// <summary>
        /// 按当前 ItemCounts 重算攻击道具加成；道具表缺失时清零。
        /// 每件道具的加成来自 effects 里的 stat/attack（旧 kind=attack 会在加载时合成为同样的效果），
        /// 新关卡重建后调用，保证攻击加成不会因为换关而丢失。
        /// </summary>
        public void RecomputeItemBonus(ItemDatabase items)
        {
            ItemAttackBonus = 0;
            if (items == null) return;
            foreach (var pair in _itemCounts)
            {
                if (pair.Value <= 0 || !items.TryGet(pair.Key, out var def)) continue;
                ItemAttackBonus += def.PermanentAttackBonus * pair.Value;
            }
        }

        /// <summary>用本局已挂载的 ItemDatabase 重算攻击道具加成；没有道具表时清零。</summary>
        public void RecomputeItemBonus()
        {
            RecomputeItemBonus(Items);
        }

        /// <summary>
        /// 与脚下地上的武器交换：玩家拿起该格的武器，原来的武器留在同一格；
        /// 武器 id 在武器表里找不到时什么都不做并返回 false。
        /// 交换后重算攻击 base（新武器 damage + 局外加成 + 攻击道具加成），
        /// 并重算装备被动，保证 EffectiveAttack 立刻反映新武器。
        /// </summary>
        public bool TrySwapWeaponAt(Cell cell)
        {
            for (var i = 0; i < WeaponPickups.Count; i++)
            {
                var pickup = WeaponPickups[i];
                if (pickup.Position != cell) continue;
                if (Weapons == null || !Weapons.TryGet(pickup.WeaponId, out var def)) return false;

                var oldWeaponId = PlayerWeapon?.Def?.Id;
                PlayerWeapon = new WeaponState(def);
                // 装备攻击仍走 Actor.BonusAttack，这里只重算攻击 base，避免重复累加。
                Player.Attack = def.Damage + (Combat?.WeaponAttackBonus ?? 0f) + ItemAttackBonus;
                Player.RecomputeEquipment(Equipment);

                if (string.IsNullOrEmpty(oldWeaponId))
                {
                    // 手上没有武器时只捡起地上的武器，格子清空。
                    WeaponPickups.RemoveAt(i);
                }
                else
                {
                    pickup.WeaponId = oldWeaponId;
                }
                return true;
            }
            return false;
        }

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

        /// <summary>用跨关快照恢复香蕉剩余回合；新关卡初始化时调用，负数按 0 处理。</summary>
        public void RestoreExtraActions(int turns)
        {
            ExtraActionTurns = Math.Max(0, turns);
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

    /// <summary>
    /// 掉在地板上的武器。蛇头踩到该格时与手上的武器交换：
    /// 捡起这里的武器，并把原来的武器留在这张格子上，所以同一格可以反复交换。
    /// </summary>
    public sealed class WeaponPickup
    {
        /// <summary>在指定格子上登记一把可交换的武器。</summary>
        public WeaponPickup(string weaponId, Cell position)
        {
            WeaponId = weaponId;
            Position = position;
        }

        /// <summary>地上的武器 id；交换后会被替换成玩家原来的武器 id。</summary>
        public string WeaponId { get; set; }

        /// <summary>武器所在的格子；房间内不移动。</summary>
        public Cell Position { get; }
    }
}

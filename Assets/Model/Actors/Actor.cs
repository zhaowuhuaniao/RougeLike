using System;

namespace Rougelike.Model
{
    /// <summary>单位类型：玩家（蛇头，拥有身体节）或敌人（含 Boss）。</summary>
    public enum ActorKind
    {
        /// <summary>玩家蛇头。</summary>
        Player,
        /// <summary>敌人（普通小怪或 Boss）。</summary>
        Enemy
    }

    /// <summary>
    /// 棋盘上的一个单位。第一版只占一格；GDD 里的多格
    /// 蛇身与 Boss 足迹会通过 size/footprint 扩展它，而不是
    /// 新增第二种 actor 类型。
    /// </summary>
    public sealed class Actor
    {
        /// <summary>
        /// 建立一个单位：id 必填、hp 必须大于 0；body 只给玩家（挂身体节），敌人传 null。
        /// maxHp 省略（或非正数）时取初始 hp，保持旧构造语义；跨关重建时显式传入
        /// 上一关的最大 HP，这样当前 HP 不会把最大值一起改掉。
        /// </summary>
        public Actor(string id, ActorKind kind, Cell position, float hp, float attack, float defense,
            SnakeBody body = null, Direction facing = Direction.Right, float maxHp = -1f)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id must be set", nameof(id));
            if (hp <= 0f) throw new ArgumentOutOfRangeException(nameof(hp), "hp must be greater than 0");
            Id = id;
            Kind = kind;
            Position = position;
            Hp = hp;
            MaxHp = maxHp > 0f && maxHp >= hp ? maxHp : hp;
            Attack = attack;
            Defense = defense;
            Body = body;
            Facing = facing;
        }

        public string Id { get; }
        public ActorKind Kind { get; }
        public Cell Position { get; set; }
        public float Hp { get; private set; }
        public float MaxHp { get; }

        /// <summary>
        /// 攻击 base。玩家：当前武器 damage + 局外 WeaponAttackBonus + 已拾取攻击道具
        /// （见 <see cref="RunState.ItemAttackBonus"/>）；敌人：units.json / game.json 的敌人攻击。
        /// 装备攻击不进这里，走 <see cref="BonusAttack"/>。
        /// 拾取一次性攻击道具时直接加到本字段，跨关重建时按道具数量加回。
        /// </summary>
        public float Attack { get; set; }

        public float Defense { get; }

        public SnakeBody Body { get; }

        public WeaponState Weapon { get; set; }

        public int ChargeRemaining { get; set; }

        /// <summary>
        /// 移动点数累加器：每个环境阶段累加一次 MoveSpeed，攒满 1 才走一格并扣 1。
        /// 0.5 的单位因此两回合走一格；不足 1 的回合原地不动。
        /// </summary>
        public double MovePoints { get; set; }

        /// <summary>数据配置的移速（格/回合）：0.5 = 半速，1.0 = 每回合一格。</summary>
        public double MoveSpeed { get; set; } = 1.0;

        /// <summary>数据配置的攻击后摇：出手后要待机的环境阶段数。</summary>
        public int Recovery { get; set; }

        /// <summary>剩余后摇环境阶段数；大于 0 时不移动、不蓄力、不能被打断。</summary>
        public int RecoverTurns { get; set; }

        public bool IsRecovering => RecoverTurns > 0;

        /// <summary>
        /// 蓄力预警要指的方向：开始蓄力时按“敌人 → 最近的玩家格（含身体节）”写入，
        /// 出手或进入后摇时清空。表现层据此在敌人头顶画方向箭头。
        /// </summary>
        public Direction? TelegraphDirection { get; set; }

        public EnemyIntent Intent { get; set; } = EnemyIntent.Idle;

        public bool IsCharging => ChargeRemaining > 0;

        public Direction Facing { get; private set; }

        /// <summary>装备带来的固定加成；装备数值仍是整数，累加进 float 有效值。</summary>
        public float BonusAttack { get; private set; }
        public float BonusDefense { get; private set; }

        /// <summary>
        /// 有效攻防保留 float；只有最终伤害结算（<see cref="DamageAgainst"/>）才取整。
        /// 玩家：武器基础攻击 + 局外 WeaponAttackBonus + 装备攻击（BonusAttack）。
        /// </summary>
        public float EffectiveAttack => Attack + BonusAttack;
        public float EffectiveDefense => Defense + BonusDefense;

public bool IsAlive => Hp > 0;

        /// <summary>当前生命占总生命的比例；MaxHp 为 0 时按 0 处理。行为树据此判断低血量。</summary>
        public double HpPercent => MaxHp <= 0f ? 0 : Hp / (double)MaxHp;

        /// <summary>足迹边长；1 = 普通敌人，2+ = Boss，占据 size x size 个格子。</summary>
        public int Size { get; set; } = 1;

public bool IsBoss => Size > 1;

        /// <summary>可选的行为树；为 null 时走旧的敌人逻辑。</summary>
        public Rougelike.Model.Ai.BtNode Behavior;

        /// <summary>技能冷却与连续使用计数，由引擎写入、由行为树读取。</summary>
        public readonly System.Collections.Generic.Dictionary<string, int> SkillCooldowns =
            new System.Collections.Generic.Dictionary<string, int>();

        public readonly System.Collections.Generic.Dictionary<string, int> SkillConsecutive =
            new System.Collections.Generic.Dictionary<string, int>();

        /// <summary>按行优先枚举足迹覆盖的所有格子；普通敌人只有一格，Boss 为 size×size。</summary>
        public System.Collections.Generic.IEnumerable<Cell> Cells
        {
            get
            {
                for (var y = 0; y < Size; y++)
                    for (var x = 0; x < Size; x++)
                        yield return new Cell(Position.X + x, Position.Y + y);
            }
        }

        /// <summary>该格是否落在足迹矩形内；是否存活由调用方另行判断。</summary>
        public bool Occupies(Cell cell)
            => cell.X >= Position.X && cell.X < Position.X + Size &&
               cell.Y >= Position.Y && cell.Y < Position.Y + Size;

        /// <summary>根据蛇身各槽位上的装备重建被动加成。</summary>
        public void RecomputeEquipment(EquipmentDatabase database)
        {
            BonusAttack = 0;
            BonusDefense = 0;
            if (Body == null || database == null) return;
            foreach (var segment in Body.Segments)
            {
                if (string.IsNullOrEmpty(segment.EquipmentId)) continue;
                if (!database.TryGet(segment.EquipmentId, out var def)) continue;
                BonusAttack += def.Attack;
                BonusDefense += def.Defense;
            }
        }

        /// <summary>
        /// 只转向、不移动：玩家按下方向后先转头，撞墙或攻击时也生效，
        /// 这样表现层和侧向武器在动作没发生位移时也能拿到新朝向。
        /// </summary>
        public void Face(Direction direction)
        {
            Facing = direction;
        }

        /// <summary>移动蛇头并让后面的身体节跟随；没有蛇身的单位直接移动。</summary>
        public void MoveTo(Cell next, Direction facing)
        {
            if (Body != null) Body.Move(Position, next, facing);
            Position = next;
            // 蛇头自己的朝向也要跟着走，表现层据此选四向贴图、武器据此定侧向。
            Facing = facing;
        }

        /// <summary>该格是否与足迹（任一格）曼哈顿距离为 1；多格 Boss 按整块足迹算。</summary>
public bool IsAdjacentTo(Cell cell)
        {
            foreach (var own in Cells)
                if (Math.Abs(own.X - cell.X) + Math.Abs(own.Y - cell.Y) == 1) return true;
            return false;
        }

        /// <summary>
        /// 最终伤害：攻防都是 float，先相减再在结算处取整（0.5 远离零），最低 1 点。
        /// 属性为整数时结果与旧版完全一致，因此手感不变。
        /// </summary>
        public int DamageAgainst(Actor target)
        {
            var raw = EffectiveAttack - target.EffectiveDefense;
            return Math.Max(1, (int)Math.Round(raw, MidpointRounding.AwayFromZero));
        }

        /// <summary>治疗蛇头并返回实际恢复量；MaxHp 带小数时恢复量也可能带小数。</summary>
        public float Heal(int amount)
        {
            var applied = Math.Min(MaxHp - Hp, Math.Max(0, amount));
            if (applied <= 0f) return 0f;
            Hp += applied;
            return applied;
        }

        /// <summary>施加整数伤害并返回实际损失量；当前 HP 可以是小数。</summary>
        public float TakeDamage(int amount)
        {
            var applied = Math.Min(Hp, Math.Max(0, amount));
            if (applied <= 0f) return 0f;
            Hp -= applied;
            return applied;
        }
    }
}

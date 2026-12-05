namespace Rougelike.Model
{
    /// <summary>一回合内发生的战斗事件类型。</summary>
    public enum CombatEventKind
    {
        /// <summary>玩家移动了一格。</summary>
        Move,

        /// <summary>玩家跳过本回合。</summary>
        Wait,

        /// <summary>出手：谁攻击了谁、打向哪一格。</summary>
        Attack,

        /// <summary>命中：谁受到多少伤害。</summary>
        Hit,

        /// <summary>死亡：谁倒下了。</summary>
        Death,

        /// <summary>开火：谁从哪格朝哪格发射。</summary>
        ShotFired
    }

    /// <summary>
    /// 一次结算产生的只读事件。它只描述“发生了什么”，不带动画时长、
    /// 材质、资源 key 等表现信息；表现层按顺序消费即可。
    /// 字段含义随 Kind 变化：
    /// Move       ActorId=移动者，From/To=起点/终点；
    /// Wait       ActorId=等待者；
    /// Attack     ActorId=攻击者，TargetId=目标（落空为 null），To=目标格；
    /// Hit        ActorId=受伤者，TargetId=伤害来源（可为 null），Amount=实际伤害；
    /// Death      ActorId=死亡者；
    /// ShotFired  ActorId=开火者，From=开火格，To=瞄准格。
    /// </summary>
    public readonly struct CombatEvent
    {
        public readonly CombatEventKind Kind;
        public readonly string ActorId;
        public readonly string TargetId;
        public readonly Cell? From;
        public readonly Cell? To;
        public readonly int Amount;

        private CombatEvent(CombatEventKind kind, string actorId, string targetId,
            Cell? from, Cell? to, int amount)
        {
            Kind = kind;
            ActorId = actorId;
            TargetId = targetId;
            From = from;
            To = to;
            Amount = amount;
        }

        public static CombatEvent Move(string actorId, Cell from, Cell to)
            => new CombatEvent(CombatEventKind.Move, actorId, null, from, to, 0);

        public static CombatEvent Wait(string actorId)
            => new CombatEvent(CombatEventKind.Wait, actorId, null, null, null, 0);

        public static CombatEvent Attack(string actorId, string targetId, Cell? targetCell)
            => new CombatEvent(CombatEventKind.Attack, actorId, targetId, null, targetCell, 0);

        public static CombatEvent Hit(string targetId, string sourceId, int amount, Cell? cell)
            => new CombatEvent(CombatEventKind.Hit, targetId, sourceId, null, cell, amount);

        public static CombatEvent Death(string actorId)
            => new CombatEvent(CombatEventKind.Death, actorId, null, null, null, 0);

        public static CombatEvent ShotFired(string actorId, Cell from, Cell toward)
            => new CombatEvent(CombatEventKind.ShotFired, actorId, null, from, toward, 0);
    }
}

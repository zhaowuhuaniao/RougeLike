namespace Rougelike.Model
{
    /// <summary>
    /// 效果触发的时机。数据里的 effects 只在该时机被 <see cref="EffectService"/> 选中执行；
    /// 同一个效果定义可以只声明一个时机，避免“拾取即生效”和“使用才生效”混在一起。
    /// </summary>
    public enum EffectTrigger
    {
        /// <summary>拾取时（进入背包或立即生效前）。永久被动道具在这里结算。</summary>
        OnPickup,
        /// <summary>使用时（消耗品被吃掉时）。</summary>
        OnUse,
        /// <summary>命中目标时。</summary>
        OnHit,
        /// <summary>受到伤害时。</summary>
        OnDamaged,
        /// <summary>击杀目标时。</summary>
        OnKill,
        /// <summary>回合开始时。</summary>
        OnTurnStart,
        /// <summary>回合结束时。</summary>
        OnTurnEnd,
        /// <summary>装备时。</summary>
        OnEquip,
        /// <summary>卸下时。</summary>
        OnUnequip,
        /// <summary>成功移动一格后；武器触发器用它实现“每 N 步”效果。</summary>
        OnMove
    }
}

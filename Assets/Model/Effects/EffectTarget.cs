namespace Rougelike.Model
{
    /// <summary>
    /// 效果的作用对象。解析统一收口在 <see cref="EffectTargetResolver"/>，Handler 只消费解析结果，
    /// 这样以后新增“范围/链式”目标时不用改每个 Handler。
    /// </summary>
    public enum EffectTarget
    {
        /// <summary>效果来源自身（道具/武器/状态的所有者）。</summary>
        Self,
        /// <summary>触发这次效果的单位（例如伤害来源）。</summary>
        TriggerSource,
        /// <summary>当前上下文指定的主目标。</summary>
        Target,
        /// <summary>所有存活的敌人。</summary>
        AllEnemies,
        /// <summary>从存活敌人里随机选一个。</summary>
        RandomEnemy,
        /// <summary>当前上下文指定的格子；该格上的角色是最终目标。</summary>
        Cell
    }
}

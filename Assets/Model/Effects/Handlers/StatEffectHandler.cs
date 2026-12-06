namespace Rougelike.Model
{
    /// <summary>
    /// 属性效果。当前玩家只有 Attack 是可直接写的字段：加多少就加到 Player.Attack，
    /// 同时累加 RunState.ItemAttackBonus 以便跨关按道具数量恢复。
    /// 其他 CharacterStat（MaxHp/Defense/Move/BodyLength/SegmentHp）目前没有可写的玩家字段，
    /// 因此明确抛异常而不是悄悄改错地方。
    /// </summary>
    public sealed class StatEffectHandler : IEffectHandler
    {
        public string Type => EffectTypes.Stat;

        public bool CanApply(EffectDef effect, EffectContext context) => context?.Run != null;

        public void Apply(EffectDef effect, EffectContext context)
        {
            var stat = (effect.Stat ?? string.Empty).Trim().ToLowerInvariant();
            if (stat == "attack")
            {
                if (effect.Amount == 0) return;
                context.Run.Player.Attack += effect.Amount;
                // 只记录正向永久加成；负值不属于当前道具语义，避免把跨关恢复算反。
                if (effect.Amount > 0) context.Run.AddItemAttackBonus(effect.Amount);
                return;
            }
            throw new EffectException(
                $"stat effect '{EffectTargetResolver.Describe(effect)}' uses unsupported stat '{effect.Stat}'");
        }
    }
}

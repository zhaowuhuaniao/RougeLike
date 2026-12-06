namespace Rougelike.Model
{
    /// <summary>
    /// 额外行动效果：把持续回合数交给 <see cref="RunState.GrantExtraActions"/>。
    /// 旧香蕉语义是“只延长不缩短”，这里保持同一实现。
    /// </summary>
    public sealed class GrantActionEffectHandler : IEffectHandler
    {
        public string Type => EffectTypes.GrantAction;

        public bool CanApply(EffectDef effect, EffectContext context) => context?.Run != null;

        public void Apply(EffectDef effect, EffectContext context)
        {
            if (effect.DurationTurns <= 0) return;
            context.Run.GrantExtraActions(effect.DurationTurns);
        }
    }
}

namespace Rougelike.Model
{
    /// <summary>治疗效果：对解析出的目标回血，超过最大生命的部分由 <see cref="Actor.Heal"/> 自动截断。</summary>
    public sealed class HealEffectHandler : IEffectHandler
    {
        public string Type => EffectTypes.Heal;

        public bool CanApply(EffectDef effect, EffectContext context) => context?.Run != null;

        public void Apply(EffectDef effect, EffectContext context)
        {
            if (effect.Amount <= 0) return;
            foreach (var target in EffectTargetResolver.Resolve(effect, context))
            {
                if (target == null || !target.IsAlive) continue;
                target.Heal(effect.Amount);
            }
        }
    }
}

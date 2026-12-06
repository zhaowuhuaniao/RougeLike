namespace Rougelike.Model
{
    /// <summary>
    /// 伤害效果：对解析出的每个目标调用 <see cref="Actor.TakeDamage"/>。
    /// Amount 大于 0 时用 Amount；Amount 缺省（0）时退回上下文武器伤害，供以后武器效果复用。
    /// </summary>
    public sealed class DamageEffectHandler : IEffectHandler
    {
        public string Type => EffectTypes.Damage;

        public bool CanApply(EffectDef effect, EffectContext context) => context?.Run != null;

        public void Apply(EffectDef effect, EffectContext context)
        {
            var amount = effect.Amount > 0 ? effect.Amount : (context.Weapon != null ? context.Weapon.Damage : 0);
            if (amount <= 0) return;
            foreach (var target in EffectTargetResolver.Resolve(effect, context))
            {
                if (target == null || !target.IsAlive) continue;
                target.TakeDamage(amount);
            }
        }
    }
}

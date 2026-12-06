using System;

namespace Rougelike.Model
{
    /// <summary>
    /// 伤害效果：对解析出的每个目标调用 <see cref="Actor.TakeDamage"/>，真实损失大于 0 时
    /// 通过 <see cref="EffectContext.Emit"/> 补一条 Hit 事件（死亡事件由调用方统一补，避免重复）。
    /// Amount 大于 0 时用 Amount；Amount 缺省（0）时退回上下文武器伤害，供武器 on-hit 效果复用。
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
                var applied = target.TakeDamage(amount);
                if (applied <= 0f) continue;
                // 多段命中里主目标用本次攻击命中的具体格（Boss 的非锚点格也正确）；
                // 其它目标（AoE）没有统一格，退回各自坐标。
                var cell = context.Cell.HasValue && ReferenceEquals(target, context.Target)
                    ? context.Cell.Value
                    : target.Position;
                context.Emit?.Invoke(CombatEvent.Hit(target.Id, context.Source?.Id,
                    (int)Math.Round(applied, MidpointRounding.AwayFromZero), cell));
            }
        }
    }
}

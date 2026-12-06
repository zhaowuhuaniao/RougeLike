using System;
using System.Collections.Generic;
using System.Linq;

namespace Rougelike.Model
{
    /// <summary>
    /// 效果执行入口。顺序规则：先按 Trigger 过滤，再按 Order 升序稳定排序；
    /// 同一 Order 严格保持传入列表的原始顺序。概率判定只使用 EffectContext.Random。
    /// </summary>
    public static class EffectService
    {
        /// <summary>
        /// 执行指定触发时机的效果，返回实际执行条数（概率未命中的不计）。
        /// 未注册的 Type 会抛 <see cref="EffectException"/>。
        /// </summary>
        public static int Trigger(EffectTrigger trigger, IEnumerable<EffectDef> effects, EffectContext context)
            => Trigger(trigger, effects, context, EffectRegistry.Default);

        /// <summary>使用指定注册表执行指定触发时机的效果；便于自检注入记录型 Handler。</summary>
        public static int Trigger(EffectTrigger trigger, IEnumerable<EffectDef> effects, EffectContext context,
            EffectRegistry registry)
        {
            if (effects == null) return 0;
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (registry == null) throw new ArgumentNullException(nameof(registry));
            // LINQ OrderBy 是稳定排序：相同 Order 的元素保持输入相对顺序。
            return Execute(effects.Where(effect => effect != null && effect.Trigger == trigger).OrderBy(effect => effect.Order),
                context, registry);
        }

        /// <summary>执行全部效果（不看 Trigger），返回实际执行条数；顺序规则同 Trigger。</summary>
        public static int ApplyAll(IEnumerable<EffectDef> effects, EffectContext context)
            => ApplyAll(effects, context, EffectRegistry.Default);

        /// <summary>使用指定注册表执行全部效果。</summary>
        public static int ApplyAll(IEnumerable<EffectDef> effects, EffectContext context, EffectRegistry registry)
        {
            if (effects == null) return 0;
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (registry == null) throw new ArgumentNullException(nameof(registry));
            return Execute(effects.Where(effect => effect != null).OrderBy(effect => effect.Order), context, registry);
        }

        /// <summary>逐条判定概率并交给 Handler；CanApply 为 false 视为调用/数据错误。</summary>
        private static int Execute(IEnumerable<EffectDef> ordered, EffectContext context, EffectRegistry registry)
        {
            var applied = 0;
            foreach (var effect in ordered)
            {
                if (!Roll(effect, context)) continue;
                var handler = registry.Get(effect.Type);
                if (!handler.CanApply(effect, context))
                    throw new EffectException(
                        $"effect '{EffectTargetResolver.Describe(effect)}' type '{effect.Type}' cannot apply in this context");
                handler.Apply(effect, context);
                applied++;
            }
            return applied;
        }

        /// <summary>
        /// 概率判定：0 直接跳过（不消耗随机数），100 直接通过；其余用 context.Random
        /// 按百分比判定。缺少随机源时抛异常，而不是默认成功/失败。
        /// </summary>
        private static bool Roll(EffectDef effect, EffectContext context)
        {
            if (effect.ChancePercent <= 0) return false;
            if (effect.ChancePercent >= 100) return true;
            if (context.Random == null)
                throw new EffectException(
                    $"effect '{EffectTargetResolver.Describe(effect)}' has {effect.ChancePercent}% chance but EffectContext.Random is null");
            return context.Random.Chance(effect.ChancePercent / 100.0);
        }
    }
}

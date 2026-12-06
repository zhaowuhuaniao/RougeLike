using System;
using System.Collections.Generic;
using Rougelike.Core.Json;

namespace Rougelike.Model
{
    /// <summary>
    /// 武器触发器：在某个时机（当前主要是 OnMove）每 N 次执行一组效果。
    /// 数据来自 weapons.json 的 triggers 数组；字段不可变，运行时不修改。
    /// </summary>
    public sealed class TriggerDef
    {
        /// <summary>触发时机；必须是已定义的 <see cref="EffectTrigger"/>。</summary>
        public EffectTrigger On = EffectTrigger.OnUse;

        /// <summary>每触发 N 次执行一次，必须 &gt;= 1。</summary>
        public int Every = 1;

        /// <summary>触发时执行的效果列表；容器决定触发时机，效果里不必重复写 trigger。</summary>
        public IReadOnlyList<EffectDef> Effects = Array.Empty<EffectDef>();

        /// <summary>
        /// 从一条 trigger JSON 解析。缺 on、effects 不是对象数组、枚举写错时抛 FormatException；
        /// 每条效果的 Trigger 会被覆写成触发器的 On，避免数据里两处不一致。
        /// </summary>
        public static TriggerDef FromJson(JsonObject root)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            var onText = root.GetString("on");
            if (string.IsNullOrWhiteSpace(onText))
                throw new FormatException("trigger.on is required");
            var on = EffectDef.ParseTrigger(onText);

            var effects = new List<EffectDef>();
            var array = root.GetArray("effects");
            if (array != null)
            {
                foreach (var entry in array)
                {
                    if (!(entry is JsonObject effectObject))
                        throw new FormatException("trigger.effects must be objects");
                    var effect = EffectDef.FromJson(effectObject);
                    // 触发时机由容器决定：同一条效果写在哪个触发器里，就在哪个时机执行。
                    effect.Trigger = on;
                    effects.Add(effect);
                }
            }

            return new TriggerDef
            {
                On = on,
                Every = root.GetInt("every", 1),
                Effects = effects
            };
        }

        /// <summary>语义校验；返回第一条错误文本，通过返回 null。</summary>
        public string Validate()
        {
            if (!Enum.IsDefined(typeof(EffectTrigger), On))
                return $"trigger on {(int)On} is not defined";
            if (Every < 1) return "trigger.every must be >= 1";
            if (Effects == null || Effects.Count == 0)
                return "trigger needs at least one effect";
            for (var i = 0; i < Effects.Count; i++)
            {
                var invalid = Effects[i].Validate();
                if (invalid != null) return $"trigger effect {i}: {invalid}";
            }
            return null;
        }
    }
}

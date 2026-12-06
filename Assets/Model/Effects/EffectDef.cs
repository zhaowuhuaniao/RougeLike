using System;
using Rougelike.Core.Json;

namespace Rougelike.Model
{
    /// <summary>
    /// 一条数据驱动的效果定义。字段与 items.json 的 effects 数组一一对应；
    /// Type 必填，ChancePercent 默认 100，Order 默认 0，Trigger 默认 OnUse，Target 默认 Self。
    /// 解析完就是不可变数据，运行时不修改。
    /// </summary>
    public sealed class EffectDef
    {
        /// <summary>效果 id，用于日志与错误信息；不要求全局唯一。</summary>
        public string Id;

        /// <summary>效果类型；必须是 <see cref="EffectTypes"/> 里的名字且已注册 Handler。</summary>
        public string Type;

        /// <summary>触发时机。</summary>
        public EffectTrigger Trigger = EffectTrigger.OnUse;

        /// <summary>作用对象。</summary>
        public EffectTarget Target = EffectTarget.Self;

        /// <summary>同一触发里的执行顺序；升序，相同 Order 保持列表原始顺序。</summary>
        public int Order;

        /// <summary>触发概率，0–100；0 永不执行，100 必定执行。</summary>
        public int ChancePercent = 100;

        /// <summary>数值（伤害/治疗/增长/属性加成等，含义由 Handler 决定）。</summary>
        public int Amount;

        /// <summary>属性名；stat 效果使用，当前支持 attack。</summary>
        public string Stat;

        /// <summary>状态 id；留给后续状态类效果。</summary>
        public string StatusId;

        /// <summary>关联道具 id；留给后续“消耗/给予道具”类效果。</summary>
        public string ItemId;

        /// <summary>持续回合数；grant-action 等持续型效果使用。</summary>
        public int DurationTurns;

        /// <summary>自由参数袋；Handler 按需读取，避免每加一个字段就改 EffectDef。</summary>
        public JsonObject Params;

        /// <summary>
        /// 从一条 effects JSON 解析。Type 缺失、trigger/target 枚举写错时抛 FormatException；
        /// 调用方（ItemDatabase）会把错误包成 items.json 的校验错误。
        /// </summary>
        public static EffectDef FromJson(JsonObject root)
            => FromJson(root, EffectTarget.Self);

        /// <summary>
        /// 带默认作用对象的解析入口：道具效果默认 Self，武器 on-hit 效果默认命中本次目标。
        /// 显式写了 target 时仍以 JSON 为准。
        /// </summary>
        public static EffectDef FromJson(JsonObject root, EffectTarget defaultTarget)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            var type = root.GetString("type");
            if (string.IsNullOrWhiteSpace(type))
                throw new FormatException("effect.type is required");

            return new EffectDef
            {
                Id = root.GetString("id"),
                Type = type.Trim(),
                Trigger = ParseTrigger(root.GetString("trigger")),
                Target = ParseTarget(root.GetString("target"), defaultTarget),
                Order = root.GetInt("order", 0),
                ChancePercent = root.GetInt("chancePercent", 100),
                Amount = root.GetInt("amount", 0),
                Stat = root.GetString("stat"),
                StatusId = root.GetString("statusId"),
                ItemId = root.GetString("itemId"),
                DurationTurns = root.GetInt("durationTurns", 0),
                Params = root.GetObject("params")
            };
        }

        /// <summary>语义校验；返回第一条错误文本，通过返回 null。</summary>
        public string Validate()
        {
            if (string.IsNullOrWhiteSpace(Type)) return "effect.type is required";
            if (ChancePercent < 0 || ChancePercent > 100)
                return $"effect chancePercent {ChancePercent} must be between 0 and 100";
            if (!Enum.IsDefined(typeof(EffectTrigger), Trigger))
                return $"effect trigger {(int)Trigger} is not defined";
            if (!Enum.IsDefined(typeof(EffectTarget), Target))
                return $"effect target {(int)Target} is not defined";
            if (string.Equals(Type, EffectTypes.Stat, StringComparison.OrdinalIgnoreCase) &&
                string.IsNullOrWhiteSpace(Stat))
                return "stat effect requires 'stat'";
            return null;
        }

        /// <summary>解析触发时机文本；缺省为 OnUse，未知值直接报错而不是猜。</summary>
        internal static EffectTrigger ParseTrigger(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return EffectTrigger.OnUse;
            switch (text.Trim().ToLowerInvariant())
            {
                case "onpickup": return EffectTrigger.OnPickup;
                case "onuse": return EffectTrigger.OnUse;
                case "onhit": return EffectTrigger.OnHit;
                case "hit": return EffectTrigger.OnHit;
                case "ondamaged": return EffectTrigger.OnDamaged;
                case "onkill": return EffectTrigger.OnKill;
                case "onturnstart": return EffectTrigger.OnTurnStart;
                case "onturnend": return EffectTrigger.OnTurnEnd;
                case "onequip": return EffectTrigger.OnEquip;
                case "onunequip": return EffectTrigger.OnUnequip;
                case "onmove": return EffectTrigger.OnMove;
                case "move": return EffectTrigger.OnMove;
                default: throw new FormatException($"unknown effect trigger '{text}'");
            }
        }

        /// <summary>解析作用对象文本；缺省用调用方给的 defaultTarget，未知值直接报错。</summary>
        private static EffectTarget ParseTarget(string text, EffectTarget defaultTarget)
        {
            if (string.IsNullOrWhiteSpace(text)) return defaultTarget;
            switch (text.Trim().ToLowerInvariant())
            {
                case "self": return EffectTarget.Self;
                case "triggersource": return EffectTarget.TriggerSource;
                case "target": return EffectTarget.Target;
                case "allenemies": return EffectTarget.AllEnemies;
                case "randomenemy": return EffectTarget.RandomEnemy;
                case "cell": return EffectTarget.Cell;
                default: throw new FormatException($"unknown effect target '{text}'");
            }
        }
    }
}

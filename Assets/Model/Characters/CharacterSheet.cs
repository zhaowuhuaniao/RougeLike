using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Rougelike.Model
{
    /// <summary>
    /// 一套角色属性表：基础值 + 若干来源的 <see cref="StatModifier"/>。
    /// 所有属性统一按“先累加 Flat，再乘 (1 + 所有 Percent 之和)”结算，
    /// 百分比是加法叠加，不逐条复利。
    /// MaxHp 结果保留 float、不取整，下限 1f；其余五项四舍五入成 int，
    /// 并按属性下限截断（移动/身体长度/每节血量至少 1，攻击/防御至少 0）。
    /// 修正按 Priority 升序结算，同优先级严格按加入顺序稳定排列。
    /// 当前公式中 Flat 与 Percent 分别求和，先后顺序不改变数值；顺序保留给将来的分层规则与 UI。
    /// 不依赖引擎、不做 IO。
    /// </summary>
    public sealed class CharacterSheet
    {
        private readonly CharacterStats _baseStats;
        private readonly List<StatModifier> _modifiers = new List<StatModifier>();
        private readonly ReadOnlyCollection<StatModifier> _readOnlyModifiers;

        public CharacterSheet(CharacterStats baseStats)
        {
            _baseStats = baseStats;
            _readOnlyModifiers = _modifiers.AsReadOnly();
        }

        public CharacterStats BaseStats => _baseStats;

        /// <summary>按结算顺序（Priority 升序、同优先级按加入顺序）暴露的只读修正列表。</summary>
        public IReadOnlyList<StatModifier> Modifiers => _readOnlyModifiers;

        /// <summary>加入一条修正；同一属性允许来自多个来源。</summary>
        public void Add(StatModifier modifier)
        {
            if (modifier == null) throw new ArgumentNullException(nameof(modifier));

            // 稳定插入：优先级更高的排在后面；同优先级保持加入顺序。
            var index = _modifiers.Count;
            while (index > 0 && _modifiers[index - 1].Priority > modifier.Priority) index--;
            _modifiers.Insert(index, modifier.Clone());
        }

        /// <summary>结算出最终属性值。</summary>
        public CharacterStats Resolve()
        {
            return new CharacterStats(
                ResolveMaxHp(),
                ResolveIntStat(CharacterStat.Attack),
                ResolveIntStat(CharacterStat.Defense),
                ResolveIntStat(CharacterStat.Move),
                ResolveIntStat(CharacterStat.BodyLength),
                ResolveIntStat(CharacterStat.SegmentHp));
        }

        /// <summary>
        /// MaxHp 专用结算：(base + Σflat) × (1 + Σpercent)。
        /// 结果原样保留 float，不四舍五入；百分比因此可以落在 .5 甚至更细的小数上。
        /// </summary>
        private float ResolveMaxHp()
        {
            var flat = 0f;
            var percent = 0f;
            foreach (var modifier in _modifiers)
            {
                if (modifier.Stat != CharacterStat.MaxHp) continue;
                flat += modifier.Flat;
                percent += modifier.Percent;
            }

            var value = (_baseStats.MaxHp + flat) * (1f + percent);
            return value < 1f ? 1f : value;
        }

        /// <summary>其余五项保持整数结算：先加 Flat，再乘 (1 + ΣPercent)，0.5 远离零取整。</summary>
        private int ResolveIntStat(CharacterStat stat)
        {
            var flat = 0;
            var percent = 0f;
            foreach (var modifier in _modifiers)
            {
                if (modifier.Stat != stat) continue;
                flat += modifier.Flat;
                percent += modifier.Percent;
            }

            var value = ((int)_baseStats.Get(stat) + flat) * (1.0 + percent);
            var rounded = (int)Math.Round(value, MidpointRounding.AwayFromZero);
            var minimum = MinimumOf(stat);
            return rounded < minimum ? minimum : rounded;
        }

        private static int MinimumOf(CharacterStat stat)
        {
            switch (stat)
            {
                case CharacterStat.Attack:
                case CharacterStat.Defense:
                    return 0; // 攻击、防御可以为 0；负向修正最多压到 0，不产生负数
                default:
                    return 1; // 生命、移动、身体长度、每节血量至少 1
            }
        }
    }
}

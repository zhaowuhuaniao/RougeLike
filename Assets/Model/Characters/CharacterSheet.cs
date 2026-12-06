using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Rougelike.Model
{
    /// <summary>
    /// 一套角色属性表：基础值 + 若干来源的 <see cref="StatModifier"/>。
    /// 五项属性统一按“先累加 Flat，再乘 (1 + 所有 Percent 之和)”结算，
    /// 百分比是加法叠加，不逐条复利。
    /// 结果一律保留 float、不取整，只按属性下限截断
    /// （生命/移动/身体长度/每节血量至少 1f，防御至少 0f）。
    /// 离散使用点各自取整：行动点与体长节数向下取整，伤害在最终结算时取整。
    /// 修正按 Priority 升序结算，同优先级严格按加入顺序稳定排列。
    /// 当前公式中 Flat 与 Percent 分别求和，先后顺序不改变数值；顺序保留给将来的分层规则与 UI。
    /// 角色没有攻击力：武器的攻击加成不进这张表，见 <see cref="CombatConfig.WeaponAttackBonus"/>。
    /// 不依赖引擎、不做 IO。
    /// </summary>
    public sealed class CharacterSheet
    {
        private readonly CharacterStats _baseStats;
        private readonly List<StatModifier> _modifiers = new List<StatModifier>();
        private readonly ReadOnlyCollection<StatModifier> _readOnlyModifiers;

        /// <summary>用一份基础属性建表；修正列表此时为空，可继续叠加。</summary>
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

        /// <summary>结算出最终属性值：五项走同一套公式，全部保留 float。</summary>
        public CharacterStats Resolve()
        {
            return new CharacterStats(
                ResolveStat(CharacterStat.MaxHp),
                ResolveStat(CharacterStat.Defense),
                ResolveStat(CharacterStat.Move),
                ResolveStat(CharacterStat.BodyLength),
                ResolveStat(CharacterStat.SegmentHp));
        }

        /// <summary>
        /// 五项统一的结算公式：(base + 局外成长 + 道具固定值 + 装备固定值) × (1 + 百分比1 + 百分比2 + …)。
        /// Flat 全部加到 base 上、Percent 全部相加后乘一次，因此百分比是加法叠加而不是复利。
        /// 结果原样保留 float，不四舍五入；只有属性下限在这里截断。
        /// </summary>
        private float ResolveStat(CharacterStat stat)
        {
            var flat = 0f;
            var percent = 0f;
            foreach (var modifier in _modifiers)
            {
                if (modifier.Stat != stat) continue;
                flat += modifier.Flat;
                percent += modifier.Percent;
            }

            var value = (_baseStats.Get(stat) + flat) * (1f + percent);
            var minimum = MinimumOf(stat);
            return value < minimum ? minimum : value;
        }

        /// <summary>属性下限：防御可以为 0；生命、移动、身体长度、每节血量至少 1。</summary>
        private static float MinimumOf(CharacterStat stat)
        {
            switch (stat)
            {
                case CharacterStat.Defense:
                    return 0f; // 负向修正最多压到 0，不产生负数
                default:
                    return 1f;
            }
        }
    }
}

namespace Rougelike.Model
{
    /// <summary>
    /// 一条属性修正。Flat 是绝对值加成，Percent 是比例加成（0.1 = +10%），
    /// Priority 决定结算顺序（升序，数值大者最后结算），Source 只用于调试与 UI 展示。
    /// 实例不可变，加入 <see cref="CharacterSheet"/> 时还会复制一份，避免外部改动破坏顺序。
    /// </summary>
    public sealed class StatModifier
    {
        /// <summary>构造一条不可变修正；百分比用小数表示，Priority 越大越晚结算。</summary>
        public StatModifier(
            CharacterStat stat,
            int flat = 0,
            float percent = 0f,
            int priority = 0,
            string source = null)
        {
            Stat = stat;
            Flat = flat;
            Percent = percent;
            Priority = priority;
            Source = source;
        }

        public CharacterStat Stat { get; }
        public int Flat { get; }
        public float Percent { get; }
        public int Priority { get; }
        public string Source { get; }

        /// <summary>复制一条修正，供 <see cref="CharacterSheet.Add"/> 隔离外部实例。</summary>
        public StatModifier Clone() => new StatModifier(Stat, Flat, Percent, Priority, Source);
    }
}

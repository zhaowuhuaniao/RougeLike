using System;

namespace Rougelike.Model
{
    /// <summary>
    /// 角色的五项基础属性，默认全为 0。不可变值对象：所有 <c>With</c>
    /// 方法都返回新实例，因此同一份基础值可以安全地交给多条 modifier 管线共用。
    /// 五项统一为 float：百分比结算可能产生小数，四舍五入只发生在真正离散的
    /// 使用点（行动点、体长节数、伤害），这里不提前取整。
    /// 角色没有攻击力：攻击由武器基础攻击 + 局外/装备加成组成（见 Actor.Attack /
    /// CombatConfig.WeaponAttackBonus），不在这张表里。
    /// </summary>
    public readonly struct CharacterStats : IEquatable<CharacterStats>
    {
        public CharacterStats(
            float maxHp = 0f,
            float defense = 0f,
            float move = 0f,
            float bodyLength = 0f,
            float segmentHp = 0f)
        {
            MaxHp = maxHp;
            Defense = defense;
            Move = move;
            BodyLength = bodyLength;
            SegmentHp = segmentHp;
        }

        public float MaxHp { get; }
        public float Defense { get; }
        public float Move { get; }
        public float BodyLength { get; }
        public float SegmentHp { get; }

        /// <summary>按枚举取属性原始数值；五项都可能是小数。未知枚举值直接报错，避免静默算错。</summary>
        public float Get(CharacterStat stat)
        {
            switch (stat)
            {
                case CharacterStat.MaxHp: return MaxHp;
                case CharacterStat.Defense: return Defense;
                case CharacterStat.Move: return Move;
                case CharacterStat.BodyLength: return BodyLength;
                case CharacterStat.SegmentHp: return SegmentHp;
                default: throw new ArgumentOutOfRangeException(nameof(stat), stat, "未知角色属性");
            }
        }

        /// <summary>返回只替换一项属性的新实例，原实例保持不变。</summary>
        public CharacterStats With(CharacterStat stat, float value)
        {
            switch (stat)
            {
                case CharacterStat.MaxHp: return WithMaxHp(value);
                case CharacterStat.Defense: return WithDefense(value);
                case CharacterStat.Move: return WithMove(value);
                case CharacterStat.BodyLength: return WithBodyLength(value);
                case CharacterStat.SegmentHp: return WithSegmentHp(value);
                default: throw new ArgumentOutOfRangeException(nameof(stat), stat, "未知角色属性");
            }
        }

        public CharacterStats WithMaxHp(float value) => new CharacterStats(value, Defense, Move, BodyLength, SegmentHp);

        public CharacterStats WithDefense(float value) => new CharacterStats(MaxHp, value, Move, BodyLength, SegmentHp);

        public CharacterStats WithMove(float value) => new CharacterStats(MaxHp, Defense, value, BodyLength, SegmentHp);

        public CharacterStats WithBodyLength(float value) => new CharacterStats(MaxHp, Defense, Move, value, SegmentHp);

        public CharacterStats WithSegmentHp(float value) => new CharacterStats(MaxHp, Defense, Move, BodyLength, value);

        public bool Equals(CharacterStats other)
        {
            return MaxHp == other.MaxHp
                && Defense == other.Defense
                && Move == other.Move
                && BodyLength == other.BodyLength
                && SegmentHp == other.SegmentHp;
        }

        public override bool Equals(object obj) => obj is CharacterStats other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = 17;
                hash = hash * 31 + MaxHp.GetHashCode();
                hash = hash * 31 + Defense.GetHashCode();
                hash = hash * 31 + Move.GetHashCode();
                hash = hash * 31 + BodyLength.GetHashCode();
                hash = hash * 31 + SegmentHp.GetHashCode();
                return hash;
            }
        }

        public static bool operator ==(CharacterStats left, CharacterStats right) => left.Equals(right);

        public static bool operator !=(CharacterStats left, CharacterStats right) => !left.Equals(right);
    }
}

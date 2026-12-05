using System;

namespace Rougelike.Model
{
    /// <summary>
    /// 角色的六项基础属性，默认全为 0。不可变值对象：所有 <c>With</c>
    /// 方法都返回新实例，因此同一份基础值可以安全地交给多条 modifier 管线共用。
    /// </summary>
    public readonly struct CharacterStats : IEquatable<CharacterStats>
    {
        public CharacterStats(
            int maxHp = 0,
            int attack = 0,
            int defense = 0,
            int move = 0,
            int bodyLength = 0,
            int segmentHp = 0)
        {
            MaxHp = maxHp;
            Attack = attack;
            Defense = defense;
            Move = move;
            BodyLength = bodyLength;
            SegmentHp = segmentHp;
        }

        public int MaxHp { get; }
        public int Attack { get; }
        public int Defense { get; }
        public int Move { get; }
        public int BodyLength { get; }
        public int SegmentHp { get; }

        /// <summary>按枚举取属性值；未知枚举值直接报错，避免静默算错。</summary>
        public int Get(CharacterStat stat)
        {
            switch (stat)
            {
                case CharacterStat.MaxHp: return MaxHp;
                case CharacterStat.Attack: return Attack;
                case CharacterStat.Defense: return Defense;
                case CharacterStat.Move: return Move;
                case CharacterStat.BodyLength: return BodyLength;
                case CharacterStat.SegmentHp: return SegmentHp;
                default: throw new ArgumentOutOfRangeException(nameof(stat), stat, "未知角色属性");
            }
        }

        /// <summary>返回只替换一项属性的新实例，原实例保持不变。</summary>
        public CharacterStats With(CharacterStat stat, int value)
        {
            switch (stat)
            {
                case CharacterStat.MaxHp: return WithMaxHp(value);
                case CharacterStat.Attack: return WithAttack(value);
                case CharacterStat.Defense: return WithDefense(value);
                case CharacterStat.Move: return WithMove(value);
                case CharacterStat.BodyLength: return WithBodyLength(value);
                case CharacterStat.SegmentHp: return WithSegmentHp(value);
                default: throw new ArgumentOutOfRangeException(nameof(stat), stat, "未知角色属性");
            }
        }

        public CharacterStats WithMaxHp(int value) => new CharacterStats(value, Attack, Defense, Move, BodyLength, SegmentHp);

        public CharacterStats WithAttack(int value) => new CharacterStats(MaxHp, value, Defense, Move, BodyLength, SegmentHp);

        public CharacterStats WithDefense(int value) => new CharacterStats(MaxHp, Attack, value, Move, BodyLength, SegmentHp);

        public CharacterStats WithMove(int value) => new CharacterStats(MaxHp, Attack, Defense, value, BodyLength, SegmentHp);

        public CharacterStats WithBodyLength(int value) => new CharacterStats(MaxHp, Attack, Defense, Move, value, SegmentHp);

        public CharacterStats WithSegmentHp(int value) => new CharacterStats(MaxHp, Attack, Defense, Move, BodyLength, value);

        public bool Equals(CharacterStats other)
        {
            return MaxHp == other.MaxHp
                && Attack == other.Attack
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
                hash = hash * 31 + MaxHp;
                hash = hash * 31 + Attack;
                hash = hash * 31 + Defense;
                hash = hash * 31 + Move;
                hash = hash * 31 + BodyLength;
                hash = hash * 31 + SegmentHp;
                return hash;
            }
        }

        public static bool operator ==(CharacterStats left, CharacterStats right) => left.Equals(right);

        public static bool operator !=(CharacterStats left, CharacterStats right) => !left.Equals(right);
    }
}

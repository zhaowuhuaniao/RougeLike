using System;

namespace Rougelike.Model
{
    /// <summary>四方向；坐标增量见 <see cref="Directions.Delta"/>（+Y 朝上）。</summary>
    public enum Direction
    {
        /// <summary>上，+Y。</summary>
        Up,
        /// <summary>下，-Y。</summary>
        Down,
        /// <summary>左，-X。</summary>
        Left,
        /// <summary>右，+X。</summary>
        Right
    }

    /// <summary>整数网格坐标。棋盘原点在左下角，+Y 方向朝上。</summary>
    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int X;
        public readonly int Y;

        /// <summary>构造一个整数格坐标。</summary>
        public Cell(int x, int y)
        {
            X = x;
            Y = y;
        }

        /// <summary>格坐标相加；常见用法是“格子 + 方向增量”。</summary>
        public static Cell operator +(Cell a, Cell b) => new Cell(a.X + b.X, a.Y + b.Y);

        /// <summary>按值比较坐标是否相同。</summary>
        public static bool operator ==(Cell a, Cell b) => a.Equals(b);

        /// <summary>按值比较坐标是否不同。</summary>
        public static bool operator !=(Cell a, Cell b) => !a.Equals(b);

        /// <summary>按 X/Y 判等；供 HashSet/Dictionary 等集合使用。</summary>
        public bool Equals(Cell other) => X == other.X && Y == other.Y;

        /// <summary>装箱判等：只有同样是 Cell 且坐标相同才返回 true。</summary>
        public override bool Equals(object obj) => obj is Cell other && Equals(other);

        /// <summary>与 Equals 一致的哈希：397 乘子混合 X/Y。</summary>
        public override int GetHashCode() => (X * 397) ^ Y;

        /// <summary>调试文本，格式为“X,Y”。</summary>
        public override string ToString() => $"{X},{Y}";
    }

    /// <summary>Direction 的扩展方法：方向增量、反方向与文本解析。</summary>
    public static class Directions
    {
        /// <summary>方向对应的单位格增量；枚举值非法时抛异常，说明调用方传入了坏数据。</summary>
        public static Cell Delta(this Direction direction)
        {
            switch (direction)
            {
                case Direction.Up: return new Cell(0, 1);
                case Direction.Down: return new Cell(0, -1);
                case Direction.Left: return new Cell(-1, 0);
                case Direction.Right: return new Cell(1, 0);
                default: throw new ArgumentOutOfRangeException(nameof(direction));
            }
        }

        /// <summary>返回相反方向。</summary>
        public static Direction Opposite(this Direction direction)
        {
            switch (direction)
            {
                case Direction.Up: return Direction.Down;
                case Direction.Down: return Direction.Up;
                case Direction.Left: return Direction.Right;
                case Direction.Right: return Direction.Left;
                default: throw new ArgumentOutOfRangeException(nameof(direction));
            }
        }

        /// <summary>
        /// 解析方向文本：接受全称、单字母与 WASD 写法，忽略大小写与首尾空白。
        /// 失败时返回 false，direction 回落到 Up（调用方不应使用失败时的值）。
        /// </summary>
        public static bool TryParse(string text, out Direction direction)
        {
            direction = Direction.Up;
            if (string.IsNullOrEmpty(text)) return false;
            switch (text.Trim().ToLowerInvariant())
            {
                case "up": case "u": case "north": case "w": direction = Direction.Up; return true;
                case "down": case "d": case "south": case "s": direction = Direction.Down; return true;
                case "left": case "l": case "west": case "a": direction = Direction.Left; return true;
                case "right": case "r": case "east": direction = Direction.Right; return true;
                default: return false;
            }
        }
    }
}

using System;

namespace Rougelike.Model
{
    public enum Direction
    {
        Up,
        Down,
        Left,
        Right
    }

    /// <summary>Integer grid position. Board origin is bottom-left, +Y is up.</summary>
    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int X;
        public readonly int Y;

        public Cell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public static Cell operator +(Cell a, Cell b) => new Cell(a.X + b.X, a.Y + b.Y);

        public static bool operator ==(Cell a, Cell b) => a.Equals(b);

        public static bool operator !=(Cell a, Cell b) => !a.Equals(b);

        public bool Equals(Cell other) => X == other.X && Y == other.Y;

        public override bool Equals(object obj) => obj is Cell other && Equals(other);

        public override int GetHashCode() => (X * 397) ^ Y;

        public override string ToString() => $"{X},{Y}";
    }

    public static class Directions
    {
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

using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>Static level geometry: which cells are walls. Hazards and actors live on the run.</summary>
    public sealed class Board
    {
        private readonly bool[] _walls;

        public Board(int columns, int rows)
        {
            if (columns <= 0) throw new ArgumentOutOfRangeException(nameof(columns));
            if (rows <= 0) throw new ArgumentOutOfRangeException(nameof(rows));
            Columns = columns;
            Rows = rows;
            _walls = new bool[columns * rows];
        }

        public int Columns { get; }
        public int Rows { get; }
        public int CellCount => _walls.Length;

        public bool InBounds(Cell cell) => cell.X >= 0 && cell.Y >= 0 && cell.X < Columns && cell.Y < Rows;

        public bool IsWall(Cell cell) => !InBounds(cell) || _walls[Index(cell)];

        public bool IsOpen(Cell cell) => InBounds(cell) && !_walls[Index(cell)];

        public void SetWall(Cell cell, bool wall)
        {
            if (!InBounds(cell)) return;
            _walls[Index(cell)] = wall;
        }

        public int Index(Cell cell) => cell.Y * Columns + cell.X;

        public IEnumerable<Cell> Cells()
        {
            for (var y = 0; y < Rows; y++)
                for (var x = 0; x < Columns; x++)
                    yield return new Cell(x, y);
        }
    }
}

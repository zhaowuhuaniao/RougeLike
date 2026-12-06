using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>静态关卡几何：记录哪些格子是墙。陷阱与角色属于一局（run）的运行时状态。</summary>
    public sealed class Board
    {
        private readonly bool[] _walls;

        /// <summary>按 columns × rows 分配墙位图；行列必须为正，否则直接抛异常。</summary>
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

        /// <summary>坐标是否落在棋盘内；只看边界，不看是不是墙。</summary>
        public bool InBounds(Cell cell) => cell.X >= 0 && cell.Y >= 0 && cell.X < Columns && cell.Y < Rows;

        /// <summary>是否为墙；越界一律按墙处理，调用方不必先判边界。</summary>
        public bool IsWall(Cell cell) => !InBounds(cell) || _walls[Index(cell)];

        /// <summary>是否是可通行的静态格（在界内且不是墙）。</summary>
        public bool IsOpen(Cell cell) => InBounds(cell) && !_walls[Index(cell)];

        /// <summary>设置或清除墙；越界写入直接忽略，不抛异常。</summary>
        public void SetWall(Cell cell, bool wall)
        {
            if (!InBounds(cell)) return;
            _walls[Index(cell)] = wall;
        }

        /// <summary>把格坐标压成一维下标：行优先，y * Columns + x。</summary>
        public int Index(Cell cell) => cell.Y * Columns + cell.X;

        /// <summary>按行优先顺序产出全部格子（y 从 0 到 Rows-1，x 从 0 到 Columns-1）。</summary>
        public IEnumerable<Cell> Cells()
        {
            for (var y = 0; y < Rows; y++)
                for (var x = 0; x < Columns; x++)
                    yield return new Cell(x, y);
        }
    }
}

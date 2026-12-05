using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>
    /// 在四方向网格上做广度优先搜索（BFS）。邻居的遍历顺序是固定的，
    /// 因此对给定的棋盘，选出的路径是确定的；阻挡格由调用方提供
    /// （墙始终视为阻挡）。终点本身允许被阻挡，因为一个单位
    /// 常常就站在另一个单位想要抵达的格子上。
    /// </summary>
    public static class Pathfinder
    {
        private static readonly Cell[] Steps =
        {
            new Cell(0, 1), new Cell(1, 0), new Cell(0, -1), new Cell(-1, 0)
        };

        public static List<Cell> FindPath(Board board, Cell from, Cell goal, Func<Cell, bool> blocked = null)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            if (from == goal) return new List<Cell> { from };
            if (!board.IsOpen(goal)) return null;

            var visited = new HashSet<Cell> { from };
            var cameFrom = new Dictionary<Cell, Cell>();
            var queue = new Queue<Cell>();
            queue.Enqueue(from);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var step in Steps)
                {
                    var next = current + step;
                    if (!board.IsOpen(next) || visited.Contains(next)) continue;
                    if (next != goal && blocked != null && blocked(next)) continue;

                    visited.Add(next);
                    cameFrom[next] = current;

                    if (next == goal) return Reconstruct(cameFrom, from, goal);
                    queue.Enqueue(next);
                }
            }

            return null;
        }

        /// <summary>沿最短路径行走时第一步要踏上的格子；若不可达则返回 null。</summary>
        public static Cell? NextStep(Board board, Cell from, Cell goal, Func<Cell, bool> blocked = null)
        {
            var path = FindPath(board, from, goal, blocked);
            return path != null && path.Count > 1 ? path[1] : (Cell?)null;
        }

        private static List<Cell> Reconstruct(Dictionary<Cell, Cell> cameFrom, Cell from, Cell goal)
        {
            var path = new List<Cell> { goal };
            var current = goal;
            while (current != from && cameFrom.TryGetValue(current, out var previous))
            {
                path.Add(previous);
                current = previous;
            }
            path.Reverse();
            return path;
        }
    }
}

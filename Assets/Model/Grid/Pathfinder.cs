using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>
    /// Breadth-first search on the 4-direction grid. Neighbour order is fixed so the
    /// chosen path is deterministic for a given board; blocked cells are supplied by the
    /// caller (walls are always blocked). The goal itself may be blocked, because a unit
    /// usually stands on the cell another unit wants to reach.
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

        /// <summary>First cell to step onto when walking the shortest path, or null if unreachable.</summary>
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

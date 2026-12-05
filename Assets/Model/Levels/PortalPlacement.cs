using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>Picks the portal cell: farthest walkable cell from the player, not occupied.</summary>
    public static class PortalPlacement
    {
        private static readonly Cell[] Steps =
        {
            new Cell(0, 1), new Cell(1, 0), new Cell(0, -1), new Cell(-1, 0)
        };

        public static Cell? Choose(RunState run)
        {
            if (run == null) return null;
            var start = run.SpawnCell;
            var distance = new Dictionary<Cell, int> { [start] = 0 };
            var queue = new Queue<Cell>();
            queue.Enqueue(start);
            Cell best = default;
            var bestDistance = -1;

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                var currentDistance = distance[current];
                foreach (var step in Steps)
                {
                    var next = current + step;
                    if (!run.Board.IsOpen(next) || distance.ContainsKey(next)) continue;
                    distance[next] = currentDistance + 1;
                    queue.Enqueue(next);
                }
            }

            foreach (var pair in distance)
            {
                var cell = pair.Key;
                if (cell == start || cell == run.Player.Position) continue;
                if (run.IsOccupied(cell)) continue;
                var blockedByPickup = false;
                foreach (var pickup in run.Pickups)
                    if (pickup.Position == cell) { blockedByPickup = true; break; }
                if (blockedByPickup) continue;
                if (pair.Value > bestDistance)
                {
                    bestDistance = pair.Value;
                    best = cell;
                }
            }

            return bestDistance < 0 ? (Cell?)null : best;
        }
    }
}

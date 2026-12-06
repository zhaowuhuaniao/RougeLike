using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>选取传送门格子：距玩家最远、可行走且未被占用的格子。</summary>
    public static class PortalPlacement
    {
        private static readonly Cell[] Steps =
        {
            new Cell(0, 1), new Cell(1, 0), new Cell(0, -1), new Cell(-1, 0)
        };

        /// <summary>
        /// 从本关出生点做一次四向 BFS，在可达格子里挑距出生点最远的一格。
        /// 用出生点而非玩家当前位置，传送门位置才不会随玩家走动而漂移；
        /// 起点、玩家脚下、被单位占用（含 Boss 足迹）以及有道具的格子都跳过。
        /// 没有合法格时返回 null，由调用方决定不开门。
        /// </summary>
        public static Cell? Choose(RunState run)
        {
            if (run == null) return null;
            var start = run.SpawnCell;
            // 距离表同时充当已访问集合；四向顺序固定，同一张地图的结果可复现。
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

            // 只在能走到的格子里选；距离相同保留先遍历到的那个，结果稳定。
            foreach (var pair in distance)
            {
                var cell = pair.Key;
                if (cell == start || cell == run.Player.Position) continue;
                if (run.IsOccupied(cell)) continue;
                // 道具格留给玩家捡，避免传送门把道具压在下面。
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

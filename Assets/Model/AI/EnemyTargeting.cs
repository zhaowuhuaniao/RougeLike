using System;
using System.Collections.Generic;

namespace Rougelike.Model.Ai
{
    /// <summary>
    /// 敌人的索敌与占位规则。玩家占位永远是“蛇头 + 所有存活身体节”，
    /// 所以身体节既会被敌人当作目标，也挡在敌人的落点上。
    /// 所有选择都只读 RunState，顺序固定为「头 → 身体节（从头到尾）」，
    /// 平手时先取靠前者，再按坐标排序；不引入随机，同一局面结果一致。
    /// </summary>
    public static class EnemyTargeting
    {
        private static readonly Cell[] Steps =
        {
            new Cell(0, 1), new Cell(1, 0), new Cell(0, -1), new Cell(-1, 0)
        };

        /// <summary>玩家占位格的固定枚举顺序；重复格只保留第一次出现。</summary>
        public static List<Cell> PlayerCellsInOrder(RunState run)
        {
            var cells = new List<Cell>();
            if (run == null) return cells;
            var seen = new HashSet<Cell>();
            foreach (var cell in run.PlayerCells)
                if (seen.Add(cell)) cells.Add(cell);
            return cells;
        }

        /// <summary>该格是否被玩家占住（蛇头或任一存活身体节）。</summary>
        public static bool IsPlayerCell(RunState run, Cell cell)
            => run != null && run.IsPlayerCell(cell);

        /// <summary>敌人足迹（Boss 为 size x size）是否与任一玩家格曼哈顿距离为 1。</summary>
        public static bool IsAdjacentToPlayer(RunState run, Actor enemy)
        {
            if (run == null || enemy == null) return false;
            foreach (var own in enemy.Cells)
                foreach (var target in PlayerCellsInOrder(run))
                    if (Math.Abs(own.X - target.X) + Math.Abs(own.Y - target.Y) == 1) return true;
            return false;
        }

        /// <summary>玩家格是否紧贴敌人足迹（用于判断这一击是近战还是远程）。</summary>
        public static bool IsCellAdjacentToEnemy(Actor enemy, Cell cell)
        {
            if (enemy == null) return false;
            foreach (var own in enemy.Cells)
                if (Math.Abs(own.X - cell.X) + Math.Abs(own.Y - cell.Y) == 1) return true;
            return false;
        }

        /// <summary>
        /// 能否打到玩家：近战要求足迹与任意玩家格相邻；
        /// 远程要求从敌人位置朝某个玩家格能沿直线打到（目标优先最近者）。
        /// </summary>
        public static bool CanHitPlayer(RunState run, Actor enemy)
        {
            if (run == null || enemy == null || enemy.Weapon == null) return false;
            if (!run.Player.IsAlive) return false;
            return TryFindAttackTarget(run, enemy, out _);
        }

        /// <summary>
        /// 选中这一击要打的玩家格：能近身时取第一个相邻的玩家格（头优先），
        /// 否则取最近的可直线命中的玩家格。返回 false 表示本回合打不到。
        /// </summary>
        public static bool TryFindAttackTarget(RunState run, Actor enemy, out Cell target)
        {
            target = default;
            if (run == null || enemy == null || enemy.Weapon == null || !run.Player.IsAlive) return false;

            if (IsAdjacentToPlayer(run, enemy))
            {
                foreach (var cell in PlayerCellsInOrder(run))
                {
                    if (!IsCellAdjacentToEnemy(enemy, cell)) continue;
                    target = cell;
                    return true;
                }
            }

            return enemy.Weapon.Def.Kind == WeaponKind.Ranged && TryFindRangedTarget(run, enemy, out target);
        }

        /// <summary>远程：按可达距离从近到远，取第一个能沿直线打到的玩家格。</summary>
        public static bool TryFindRangedTarget(RunState run, Actor enemy, out Cell target)
        {
            target = default;
            if (run == null || enemy == null || enemy.Weapon == null) return false;
            if (enemy.Weapon.Def.Kind != WeaponKind.Ranged || !run.Player.IsAlive) return false;

            var ordered = SortedReachablePlayerCells(run, enemy, out _);
            foreach (var cell in ordered)
            {
                var direction = AxisDirection(enemy.Position, cell);
                if (direction == null) continue;
                var trace = BulletResolver.Trace(run.Board, enemy.Position, direction.Value, enemy.Weapon.Def.Range);
                if (!trace.Contains(cell)) continue;
                target = cell;
                return true;
            }
            return false;
        }

        /// <summary>
        /// 所有玩家格中“可达且最近”的一格。可达指 BFS 能走到（墙体与其他敌人挡路），
        /// 平手按“头 → 身体节 → 坐标”的固定顺序决定。
        /// </summary>
        public static bool TryFindNearestPlayerCell(RunState run, Actor enemy, out Cell target, out int distance)
        {
            target = default;
            distance = int.MaxValue;
            if (run == null || enemy == null) return false;

            var ordered = SortedReachablePlayerCells(run, enemy, out var distances);
            if (ordered.Count == 0) return false;
            target = ordered[0];
            distance = distances[target];
            return true;
        }

        /// <summary>
        /// 预警箭头该指的方向：从敌人指向最近的玩家格（含身体节）。
        /// 同一行/列时取对应轴；否则取 X/Y 差值绝对值更大的轴，正对角时取上下。
        /// </summary>
        public static Direction? TelegraphDirection(RunState run, Actor enemy)
        {
            if (run == null || enemy == null || !run.Player.IsAlive) return null;
            if (!TryFindNearestPlayerCell(run, enemy, out var target, out _))
                target = run.Player.Position;

            var dx = target.X - enemy.Position.X;
            var dy = target.Y - enemy.Position.Y;
            if (dx == 0 && dy == 0) return null;
            if (Math.Abs(dx) > Math.Abs(dy)) return dx > 0 ? Direction.Right : Direction.Left;
            if (Math.Abs(dy) > Math.Abs(dx)) return dy > 0 ? Direction.Up : Direction.Down;
            // 正对角线上两个轴一样大，固定取纵轴，和“同 X 取上下”保持一致。
            return dy > 0 ? Direction.Up : Direction.Down;
        }

        /// <summary>按 BFS 距离升序排列的可达玩家格；平手保持头→身体→坐标的固定顺序。</summary>
        private static List<Cell> SortedReachablePlayerCells(RunState run, Actor enemy, out Dictionary<Cell, int> distances)
        {
            var order = PlayerCellsInOrder(run);
            var map = CalculateDistances(run, enemy);
            distances = map;
            var reachable = new List<Cell>();
            foreach (var cell in order)
                if (map.ContainsKey(cell)) reachable.Add(cell);

            reachable.Sort((a, b) =>
            {
                var byDistance = map[a].CompareTo(map[b]);
                if (byDistance != 0) return byDistance;
                var indexA = order.IndexOf(a);
                var indexB = order.IndexOf(b);
                if (indexA != indexB) return indexA.CompareTo(indexB);
                if (a.Y != b.Y) return a.Y.CompareTo(b.Y);
                return a.X.CompareTo(b.X);
            });
            return reachable;
        }

        /// <summary>
        /// 从敌人足迹出发的 BFS 距离。墙体与其他敌人不可通行；
        /// 玩家格只记距离、不继续向外扩散——敌人不能穿过蛇身。
        /// </summary>
        private static Dictionary<Cell, int> CalculateDistances(RunState run, Actor enemy)
        {
            var distances = new Dictionary<Cell, int>();
            var queue = new Queue<Cell>();
            foreach (var cell in enemy.Cells)
            {
                if (!run.Board.IsOpen(cell) || distances.ContainsKey(cell)) continue;
                distances[cell] = 0;
                queue.Enqueue(cell);
            }

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                var nextDistance = distances[current] + 1;
                foreach (var step in Steps)
                {
                    var next = current + step;
                    if (distances.ContainsKey(next)) continue;
                    if (!run.Board.IsOpen(next)) continue;
                    if (IsOtherEnemyCell(run, enemy, next)) continue;

                    var isPlayerCell = run.IsPlayerCell(next);
                    distances[next] = nextDistance;
                    if (!isPlayerCell) queue.Enqueue(next);
                }
            }
            return distances;
        }

        /// <summary>
        /// 敌人的落点是否合法：Boss 的 size x size 足迹必须整块在地板上，
        /// 且不能压到任何玩家格（头 + 身体节）或其他活着的敌人。
        /// </summary>
        public static bool CanPlace(RunState run, Actor enemy, Cell anchor)
        {
            if (run == null || enemy == null) return false;
            for (var dy = 0; dy < enemy.Size; dy++)
            {
                for (var dx = 0; dx < enemy.Size; dx++)
                {
                    var cell = new Cell(anchor.X + dx, anchor.Y + dy);
                    if (!run.Board.IsOpen(cell)) return false;
                    if (run.IsPlayerCell(cell)) return false;
                    if (IsOtherEnemyCell(run, enemy, cell)) return false;
                }
            }
            return true;
        }

        /// <summary>
        /// 朝最近的玩家格走一步；没有可走的落点（例如目标本身是玩家格、
        /// 或 Boss 足迹放不下）时返回 null，调用方保持原地。
        /// </summary>
        public static Cell? NextStepTowardPlayer(RunState run, Actor enemy)
        {
            if (run == null || enemy == null) return null;
            if (!TryFindNearestPlayerCell(run, enemy, out var goal, out _)) return null;

            var step = Pathfinder.NextStep(run.Board, enemy.Position, goal,
                cell => !CanPlace(run, enemy, cell));
            if (!step.HasValue) return null;
            return CanPlace(run, enemy, step.Value) ? step : (Cell?)null;
        }

        /// <summary>两个格子是否在同一条横线或竖线上，以及朝哪个方向。</summary>
        public static Direction? AxisDirection(Cell from, Cell to)
        {
            if (from.Y == to.Y && from.X != to.X) return to.X > from.X ? Direction.Right : Direction.Left;
            if (from.X == to.X && from.Y != to.Y) return to.Y > from.Y ? Direction.Up : Direction.Down;
            return null;
        }

        /// <summary>该格是否被另一个活着的敌人占住（Boss 按 size×size 足迹判断）；自己不算。</summary>
        private static bool IsOtherEnemyCell(RunState run, Actor enemy, Cell cell)
        {
            foreach (var other in run.Enemies)
            {
                if (ReferenceEquals(other, enemy) || !other.IsAlive) continue;
                if (other.Occupies(cell)) return true;
            }
            return false;
        }
    }
}

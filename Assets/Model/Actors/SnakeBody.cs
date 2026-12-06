using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>
    /// 玩家蛇的尾部身体节（蛇头是拥有它的 Actor）。各节沿着蛇头先前
    /// 走过的格子跟随，彼此可以重叠；每节各自保留自己的朝向。伤害按
    /// 格子分别处理：范围伤害命中该格上的每一节，单体攻击只命中离蛇头
    /// 最近的那一节。
    /// </summary>
    public sealed class SnakeBody
    {
        private readonly List<Segment> _segments;

        /// <summary>用现成的身体节列表构造；segments 为 null 视为调用错误，直接抛异常。</summary>
        public SnakeBody(IEnumerable<Segment> segments)
        {
            _segments = new List<Segment>(segments ?? throw new ArgumentNullException(nameof(segments)));
        }

        public IReadOnlyList<Segment> Segments => _segments;
        public int Count => _segments.Count;
        public Cell Tail => _segments.Count == 0 ? default : _segments[_segments.Count - 1].Position;

        /// <summary>把每节身体移到前一节所在的格子；蛇头原来的格子交给第 0 节。</summary>
        public void Move(Cell oldHead, Cell nextHead, Direction facing)
        {
            // 必须从尾到头倒序搬：正序会让第 i 节读到已被前移覆盖的位置，蛇身会整条塌掉。
            for (var i = _segments.Count - 1; i > 0; i--)
            {
                var from = _segments[i].Position;
                _segments[i].Position = _segments[i - 1].Position;
                _segments[i].Facing = FacingBetween(from, _segments[i].Position);
            }

            if (_segments.Count > 0)
            {
                _segments[0].Position = oldHead;
                _segments[0].Facing = facing;
            }
        }

        /// <summary>
        /// 在尾部追加一节，用于吃草莓变长。位置与朝向通常传入当前蛇尾，
        /// 新节与蛇尾同格（模型允许重叠），血量直接拉满。
        /// </summary>
        public void Grow(Cell position, Direction facing, float maxHp)
        {
            _segments.Add(new Segment(position, facing, maxHp));
        }

        /// <summary>
        /// 取该格上的身体节。多节重叠时返回列表中最靠前的一节（列表从头到尾即离蛇头由近到远）；
        /// 该格没有身体节时返回 false。
        /// </summary>
        public bool TryGetNearestAt(Cell cell, out Segment segment)
        {
            foreach (var candidate in _segments)
            {
                if (candidate.Position != cell) continue;
                segment = candidate;
                return true;
            }
            segment = null;
            return false;
        }

        /// <summary>对某个格子上的身体节施加伤害，并返回实际损失的血量。</summary>
        public float DamageAt(Cell cell, float amount, bool area)
        {
            var applied = 0f;
            foreach (var segment in _segments)
            {
                if (segment.Position != cell || !segment.IsAlive) continue;
                applied += segment.TakeDamage(amount);
                if (!area) break;
            }
            return applied;
        }

        /// <summary>
        /// 移除死亡的身体节并立即重新拼接：以移除前的旧位置数组为基准，
        /// 第 i 个存活节落到 oldPositions[i]（死亡节空出的格子由后一节补上），
        /// 尾部多出的格子直接丢掉，总长度减少。多节同时死亡也按同一基准一次重排。
        /// 掉落物仍记录在死亡节死亡前的原格子上。
        /// </summary>
        public List<DroppedItem> RemoveDead()
        {
            var drops = new List<DroppedItem>();
            // 先冻结死亡前的位置数组：补位只以它为基准，边删边读会让后续节错位。
            var oldPositions = new Cell[_segments.Count];
            for (var i = 0; i < _segments.Count; i++) oldPositions[i] = _segments[i].Position;

            var survivors = new List<Segment>(_segments.Count);
            for (var i = 0; i < _segments.Count; i++)
            {
                var segment = _segments[i];
                if (segment.IsAlive)
                {
                    survivors.Add(segment);
                    continue;
                }

                if (!string.IsNullOrEmpty(segment.EquipmentId))
                    drops.Add(new DroppedItem(segment.EquipmentId, oldPositions[i]));
            }

            if (survivors.Count == _segments.Count) return drops;

            _segments.Clear();
            for (var i = 0; i < survivors.Count; i++)
            {
                var segment = survivors[i];
                var from = segment.Position;
                var to = oldPositions[i];
                if (from != to) segment.Facing = FacingBetween(from, to);
                segment.Position = to;
                _segments.Add(segment);
            }
            return drops;
        }

        /// <summary>按节序枚举所有身体节所在格；多节重叠时同一格会重复出现。</summary>
        public IEnumerable<Cell> OccupiedCells()
        {
            foreach (var segment in _segments) yield return segment.Position;
        }

        /// <summary>由位移反推朝向：X 有变化优先取左右，X 相同再按 Y 取上下（Y 增大为 Up）。</summary>
        private static Direction FacingBetween(Cell from, Cell to)
        {
            if (to.X > from.X) return Direction.Right;
            if (to.X < from.X) return Direction.Left;
            return to.Y > from.Y ? Direction.Up : Direction.Down;
        }
    }
}

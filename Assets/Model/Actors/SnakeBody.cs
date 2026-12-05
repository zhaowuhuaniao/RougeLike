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

        /// <summary>移除死亡的身体节（其余各节重新拼接），并返回它们掉落的装备。</summary>
        public List<DroppedItem> RemoveDead()
        {
            var drops = new List<DroppedItem>();
            for (var i = _segments.Count - 1; i >= 0; i--)
            {
                if (_segments[i].IsAlive) continue;
                if (!string.IsNullOrEmpty(_segments[i].EquipmentId))
                    drops.Add(new DroppedItem(_segments[i].EquipmentId, _segments[i].Position));
                _segments.RemoveAt(i);
            }
            return drops;
        }

        public void Regenerate(float perTurn)
        {
            foreach (var segment in _segments) segment.Regenerate(perTurn);
        }

        public IEnumerable<Cell> OccupiedCells()
        {
            foreach (var segment in _segments) yield return segment.Position;
        }

        private static Direction FacingBetween(Cell from, Cell to)
        {
            if (to.X > from.X) return Direction.Right;
            if (to.X < from.X) return Direction.Left;
            return to.Y > from.Y ? Direction.Up : Direction.Down;
        }
    }
}

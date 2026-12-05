using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>
    /// Trailing segments of the player snake (the head is the owning Actor). Segments
    /// follow the head's previous cells and may overlap each other; each one keeps its
    /// own facing. Damage is routed per cell: area damage hits every segment there,
    /// a single hit only the one closest to the head.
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

        /// <summary>Shift every segment onto the previous one's cell; the head's old cell feeds segment 0.</summary>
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

        /// <summary>Applies damage to segments on a cell and returns the amount actually lost.</summary>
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

        /// <summary>Removes dead segments (splicing the rest together) and returns their equipment.</summary>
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

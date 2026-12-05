using System;

namespace Rougelike.Model
{
    /// <summary>
    /// One trailing body segment. The head is the owning Actor; segments carry their own
    /// HP, facing and equipment slot, and several of them may share a cell.
    /// </summary>
    public sealed class Segment
    {
        public Segment(Cell position, Direction facing, float maxHp, string equipmentId = null)
        {
            if (maxHp <= 0) throw new ArgumentOutOfRangeException(nameof(maxHp));
            Position = position;
            Facing = facing;
            MaxHp = maxHp;
            Hp = maxHp;
            EquipmentId = equipmentId;
        }

        public Cell Position { get; set; }
        public Direction Facing { get; set; }
        public float Hp { get; private set; }
        public float MaxHp { get; }
        public string EquipmentId { get; set; }
        public bool IsAlive => Hp > 0;

        public float TakeDamage(float amount)
        {
            var applied = Math.Min(Hp, Math.Max(0, amount));
            Hp -= applied;
            return applied;
        }

        public void Regenerate(float amount)
        {
            if (amount <= 0) return;
            Hp = Math.Min(MaxHp, Hp + amount);
        }
    }

    /// <summary>Equipment that fell to the floor when its segment died.</summary>
    public sealed class DroppedItem
    {
        public DroppedItem(string equipmentId, Cell position)
        {
            EquipmentId = equipmentId;
            Position = position;
        }

        public string EquipmentId { get; }
        public Cell Position { get; }
    }
}

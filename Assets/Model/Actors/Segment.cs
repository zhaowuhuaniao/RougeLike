using System;

namespace Rougelike.Model
{
    /// <summary>
    /// 一节尾部身体。蛇头是拥有它的 Actor；每节各有自己的
    /// HP、朝向与装备槽，且多节可以共占同一格。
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

    /// <summary>所在身体节死亡时掉落在地上的装备。</summary>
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

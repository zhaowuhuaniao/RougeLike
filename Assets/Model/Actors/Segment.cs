using System;

namespace Rougelike.Model
{
    /// <summary>
    /// 一节尾部身体。蛇头是拥有它的 Actor；每节各有自己的
    /// HP、朝向与装备槽，且多节可以共占同一格。
    /// </summary>
    public sealed class Segment
    {
        /// <summary>建立一节满血身体：坐标、朝向、最大 HP，可选装备 id；maxHp 必须大于 0。</summary>
        public Segment(Cell position, Direction facing, float maxHp, string equipmentId = null)
            : this(position, facing, maxHp, maxHp, equipmentId)
        {
        }

        /// <summary>
        /// 建立一节带当前 HP 的身体：跨关重建时用来保留受伤状态。
        /// currentHp 钳在 [0, maxHp]；maxHp 必须大于 0。
        /// </summary>
        public Segment(Cell position, Direction facing, float maxHp, float currentHp, string equipmentId = null)
        {
            if (maxHp <= 0) throw new ArgumentOutOfRangeException(nameof(maxHp));
            Position = position;
            Facing = facing;
            MaxHp = maxHp;
            Hp = currentHp < 0f ? 0f : currentHp > maxHp ? maxHp : currentHp;
            EquipmentId = equipmentId;
        }

        public Cell Position { get; set; }
        public Direction Facing { get; set; }
        public float Hp { get; private set; }
        public float MaxHp { get; }
        public string EquipmentId { get; set; }
        public bool IsAlive => Hp > 0;

        /// <summary>扣血并返回实际损失量；HP 最低到 0，死亡由 <see cref="IsAlive"/> 判定。</summary>
        public float TakeDamage(float amount)
        {
            var applied = Math.Min(Hp, Math.Max(0, amount));
            Hp -= applied;
            return applied;
        }
    }

    /// <summary>所在身体节死亡时掉落在地上的装备。</summary>
    public sealed class DroppedItem
    {
        /// <summary>记录掉落的装备与它落地时的原格子（该格可能已被补位后的其他节占用）。</summary>
        public DroppedItem(string equipmentId, Cell position)
        {
            EquipmentId = equipmentId;
            Position = position;
        }

        public string EquipmentId { get; }
        public Cell Position { get; }
    }
}

using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>
    /// 跨关携带的快照：蛇头 HP、总长度（蛇头 + 身体节）与各身体节的装备 id。
    /// 纯 Model 类型，不依赖关卡会话；Capture / Rebuild 是“跨关带什么”的唯一实现，
    /// 供 LevelBuilder、CombatSession 与模拟器共用。
    ///
    /// 归一化在构造时完成，调用方不需要预先清洗：
    /// - 总长度小于 1 时按 1 处理（只剩蛇头，没有身体节）；
    /// - 装备数组长度恒为“身体节数 = 总长度 - 1”：多出的裁掉，不足的在尾部补 null；
    /// - 蛇头 HP 小于 0 时钳到 0（本关实际上限由关卡配置决定，这里不做上限钳制）；
    /// - 每节装备互相独立：允许重复，允许 null（空槽）。
    ///
    /// 不做“旧快照 + 当前玩家”的合并：每次过关都用 <see cref="Capture"/> 从当前玩家
    /// 整体重新拍快照，当前状态整体覆盖旧快照，因此不存在“只补空位”的冲突规则。
    /// </summary>
    public sealed class RunCarry
    {
        private readonly string[] _equipment;

        /// <summary>按归一化规则构造快照；所有边界修正都发生在这里。</summary>
        public RunCarry(float hp, int bodyLength, IReadOnlyList<string> segmentEquipment)
        {
            Hp = Math.Max(0f, hp);
            BodyLength = Math.Max(1, bodyLength);

            var segmentCount = BodyLength - 1;
            _equipment = new string[segmentCount];
            if (segmentEquipment == null) return;

            var copied = Math.Min(segmentCount, segmentEquipment.Count);
            for (var i = 0; i < copied; i++)
                _equipment[i] = segmentEquipment[i];
        }

        /// <summary>蛇头 HP，可能带小数；小于 0 的输入按 0 处理。</summary>
        public float Hp { get; }

        /// <summary>总长度：1（蛇头）+ 身体节数。</summary>
        public int BodyLength { get; }

        /// <summary>按节序排列的装备 id，长度恒为 BodyLength - 1；空槽为 null。</summary>
        public IReadOnlyList<string> Equipment => _equipment;

        /// <summary>
        /// 从当前玩家整体拍快照：HP 取蛇头，长度取“蛇头 + 身体节”，
        /// 每节装备取该节当前的 EquipmentId。player 为 null 时返回
        /// “0 HP、只有蛇头、无装备”的空快照。
        /// </summary>
        public static RunCarry Capture(Actor player)
        {
            if (player == null) return new RunCarry(0f, 1, null);

            var body = player.Body;
            if (body == null) return new RunCarry(player.Hp, 1, null);

            var equipment = new string[body.Count];
            for (var i = 0; i < body.Count; i++)
                equipment[i] = body.Segments[i].EquipmentId;
            return new RunCarry(player.Hp, body.Count + 1, equipment);
        }

        /// <summary>
        /// 按新出生点重建身体：沿用 LevelBuilder 原有的“玩家身后一排”布局，
        /// 即第 i 节排在蛇头左侧第 i + 1 格。靠墙或越界时不再继续外扩，
        /// 回退到上一个有效格（模型允许身体节重叠），保证每一节都落在
        /// 地板上且不会抛异常。身体节血量一律用本关配置回满。
        /// </summary>
        public static SnakeBody Rebuild(Board board, Cell head, float segmentHp, int bodyLength, IReadOnlyList<string> segmentEquipment)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));

            var count = Math.Max(0, bodyLength - 1);
            var segments = new List<Segment>(count);
            var previous = head;
            for (var i = 0; i < count; i++)
            {
                var behind = new Cell(previous.X - 1, previous.Y);
                var position = board.IsOpen(behind) ? behind : previous;
                var equipmentId = segmentEquipment != null && i < segmentEquipment.Count ? segmentEquipment[i] : null;
                segments.Add(new Segment(position, Direction.Right, segmentHp, equipmentId));
                previous = position;
            }
            return new SnakeBody(segments);
        }
    }
}

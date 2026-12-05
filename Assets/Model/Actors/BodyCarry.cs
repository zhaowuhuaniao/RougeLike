using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>
    /// 跨关携带的蛇身快照：身体总长度（蛇头 + 身体节）与各身体节的装备 id。
    /// 只描述数据、不依赖关卡会话，供 LevelBuilder 与 CombatSession 共用；
    /// 这样重建逻辑不会反向依赖 Game 层。
    /// </summary>
    public sealed class BodyCarry
    {
        private readonly string[] _equipment;

        private BodyCarry(int bodyLength, string[] equipment)
        {
            // 至少保留蛇头，长度小于 1 的输入按 1 处理，避免重建出负数的身体节。
            BodyLength = Math.Max(1, bodyLength);
            _equipment = equipment ?? new string[0];
        }

        /// <summary>总长度：1（蛇头）+ 身体节数。</summary>
        public int BodyLength { get; }

        /// <summary>按节序排列的装备 id；没有装备的节为 null。</summary>
        public IReadOnlyList<string> Equipment => _equipment;

        /// <summary>从当前蛇身拍快照；body 为 null 时只保留蛇头。</summary>
        public static BodyCarry Capture(SnakeBody body)
        {
            if (body == null) return new BodyCarry(1, new string[0]);

            var equipment = new string[body.Count];
            for (var i = 0; i < body.Count; i++)
                equipment[i] = body.Segments[i].EquipmentId;
            return new BodyCarry(body.Count + 1, equipment);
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

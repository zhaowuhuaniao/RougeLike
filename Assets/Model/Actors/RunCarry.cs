using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>
    /// 跨关携带的完整角色状态快照：蛇头当前/最大 HP、身体节数量与每节当前/最大 HP、
    /// 每节装备、当前武器 id、局内金币、香蕉剩余回合与道具数量。
    /// 纯 Model 类型，不依赖关卡会话；Capture / Rebuild 是“跨关带什么”的唯一实现，
    /// 供 LevelBuilder、CombatSession 与模拟器共用。
    ///
    /// 归一化在构造时完成，调用方不需要预先清洗：
    /// - 最大 HP 小于等于 0 时按 1 处理，当前 HP 钳在 [0, 最大 HP]；
    /// - 总长度小于 1 时按 1 处理（只剩蛇头，没有身体节）；
    /// - 每节 HP/最大 HP/装备数组长度恒为“身体节数 = 总长度 - 1”：多出的裁掉，
    ///   不足的尾部补“满血 1 点 / 空槽”，保证每节都有合法数值；
    /// - 每节装备互相独立：允许重复，允许 null（空槽）；
    /// - 金币与香蕉回合数不允许为负；道具数量只保留正数，并按 id 排序以便稳定导出。
    ///
    /// 不做“旧快照 + 当前玩家”的合并：每次过关都用 <see cref="Capture(RunState)"/> 从当前
    /// 整局状态重新拍快照，当前状态整体覆盖旧快照，因此不存在“只补空位”的冲突规则。
    /// </summary>
    public sealed class RunCarry
    {
        private readonly float[] _segmentHp;
        private readonly float[] _segmentMaxHp;
        private readonly string[] _equipment;
        private readonly SortedDictionary<string, int> _itemCounts;

        /// <summary>按完整快照构造；所有边界修正都发生在这里，非法输入不会抛异常。</summary>
        public RunCarry(float maxHp, float hp, int bodyLength,
            IReadOnlyList<float> segmentHp, IReadOnlyList<float> segmentMaxHp,
            IReadOnlyList<string> segmentEquipment, string weaponId = null,
            int runGold = 0, int extraActionTurns = 0,
            IReadOnlyDictionary<string, int> itemCounts = null)
        {
            MaxHp = maxHp > 0f ? maxHp : 1f;
            Hp = Clamp(hp, 0f, MaxHp);
            BodyLength = Math.Max(1, bodyLength);
            WeaponId = string.IsNullOrEmpty(weaponId) ? null : weaponId;
            RunGold = Math.Max(0, runGold);
            ExtraActionTurns = Math.Max(0, extraActionTurns);

            var segmentCount = BodyLength - 1;
            _segmentHp = new float[segmentCount];
            _segmentMaxHp = new float[segmentCount];
            _equipment = new string[segmentCount];
            for (var i = 0; i < segmentCount; i++)
            {
                // 缺少最大 HP 时按 1 点补齐，保证 Segment 永远有合法上限；
                // 缺少当前 HP 时按满血处理，避免旧调用方被新字段破坏。
                var segmentMax = ReadMaxHp(segmentMaxHp, i);
                _segmentMaxHp[i] = segmentMax;
                _segmentHp[i] = ReadCurrentHp(segmentHp, i, segmentMax);
                _equipment[i] = segmentEquipment != null && i < segmentEquipment.Count
                    ? segmentEquipment[i]
                    : null;
            }

            // 排序字典同时提供稳定的导出顺序与去重语义：同一 id 的多个来源只会留下一个值。
            _itemCounts = new SortedDictionary<string, int>(StringComparer.Ordinal);
            if (itemCounts == null) return;
            foreach (var pair in itemCounts)
            {
                if (string.IsNullOrEmpty(pair.Key) || pair.Value <= 0) continue;
                _itemCounts[pair.Key] = pair.Value;
            }
        }

        /// <summary>
        /// 旧的三参构造：只描述蛇头 HP、总长度与各节装备，其余字段取默认值。
        /// 单测与只需要“长度 + 装备”的旧调用方仍可使用；每节按满血 1 点补齐。
        /// </summary>
        public RunCarry(float hp, int bodyLength, IReadOnlyList<string> segmentEquipment)
            : this(hp, hp, bodyLength, null, null, segmentEquipment)
        {
        }

        /// <summary>蛇头最大 HP，始终大于 0。</summary>
        public float MaxHp { get; }

        /// <summary>蛇头当前 HP，可能带小数，钳在 [0, MaxHp]。</summary>
        public float Hp { get; }

        /// <summary>总长度：1（蛇头）+ 身体节数。</summary>
        public int BodyLength { get; }

        /// <summary>按节序排列的当前 HP，长度恒为 BodyLength - 1。</summary>
        public IReadOnlyList<float> SegmentHp => _segmentHp;

        /// <summary>按节序排列的最大 HP，长度恒为 BodyLength - 1，每项都大于 0。</summary>
        public IReadOnlyList<float> SegmentMaxHp => _segmentMaxHp;

        /// <summary>按节序排列的装备 id，长度恒为 BodyLength - 1；空槽为 null。</summary>
        public IReadOnlyList<string> Equipment => _equipment;

        /// <summary>当前武器 id；没有武器时为 null。</summary>
        public string WeaponId { get; }

        /// <summary>局内金币，跨关累加后带进下一关，不允许为负。</summary>
        public int RunGold { get; }

        /// <summary>香蕉“额外行动”的剩余回合数，不允许为负。</summary>
        public int ExtraActionTurns { get; }

        /// <summary>已获得道具的 id → 数量；按 id 排序，只读公开。</summary>
        public IReadOnlyDictionary<string, int> ItemCounts => _itemCounts;

        /// <summary>
        /// 从当前玩家整体拍快照：HP、长度、每节当前/最大 HP、每节装备与武器 id。
        /// 金币、香蕉与道具数量不在 Actor 上，因此这里取默认值；完整快照用
        /// <see cref="Capture(RunState)"/>。player 为 null 时返回“0 HP、只有蛇头”的空快照。
        /// </summary>
        public static RunCarry Capture(Actor player) => Capture(player, 0, 0, null);

        /// <summary>从整局状态拍完整快照：角色字段 + 局内金币 + 香蕉回合 + 道具数量。</summary>
        public static RunCarry Capture(RunState run)
        {
            if (run == null) return Capture((Actor)null);
            // 武器挂在 RunState.PlayerWeapon 上（Actor.Weapon 只用于敌人），
            // 因此完整快照显式传武器 id，不能只靠 Capture(Actor)。
            return Capture(run.Player, run.RunGold, run.ExtraActionTurns, run.ItemCounts,
                run.PlayerWeapon?.Def?.Id);
        }

        /// <summary>
        /// 按显式字段拍快照；供模拟器/测试在只有 Actor 时补齐局内资源。
        /// weaponId 不传时退回 Actor.Weapon（敌人或手工挂武器的单位）。
        /// </summary>
        public static RunCarry Capture(Actor player, int runGold, int extraActionTurns,
            IReadOnlyDictionary<string, int> itemCounts, string weaponId = null)
        {
            if (player == null)
                return new RunCarry(1f, 0f, 1, null, null, null, weaponId, runGold, extraActionTurns, itemCounts);

            if (string.IsNullOrEmpty(weaponId)) weaponId = player.Weapon?.Def?.Id;
            var body = player.Body;
            if (body == null)
                return new RunCarry(player.MaxHp, player.Hp, 1, null, null, null, weaponId,
                    runGold, extraActionTurns, itemCounts);

            var segmentHp = new float[body.Count];
            var segmentMaxHp = new float[body.Count];
            var equipment = new string[body.Count];
            for (var i = 0; i < body.Count; i++)
            {
                segmentHp[i] = body.Segments[i].Hp;
                segmentMaxHp[i] = body.Segments[i].MaxHp;
                equipment[i] = body.Segments[i].EquipmentId;
            }
            return new RunCarry(player.MaxHp, player.Hp, body.Count + 1,
                segmentHp, segmentMaxHp, equipment, weaponId, runGold, extraActionTurns, itemCounts);
        }

        /// <summary>复制一份快照并替换蛇头当前 HP；模拟器用金币回血时使用。</summary>
        public RunCarry WithHp(float hp)
        {
            return new RunCarry(MaxHp, hp, BodyLength, _segmentHp, _segmentMaxHp, _equipment,
                WeaponId, RunGold, ExtraActionTurns, _itemCounts);
        }

        /// <summary>复制一份快照并替换局内金币；模拟器买治疗时使用。</summary>
        public RunCarry WithRunGold(int runGold)
        {
            return new RunCarry(MaxHp, Hp, BodyLength, _segmentHp, _segmentMaxHp, _equipment,
                WeaponId, runGold, ExtraActionTurns, _itemCounts);
        }

        /// <summary>
        /// 按新出生点重建身体：沿用 LevelBuilder 原有的“玩家身后一排”布局，
        /// 即第 i 节排在蛇头左侧第 i + 1 格。靠墙或越界时不再继续外扩，
        /// 回退到上一个有效格（模型允许身体节重叠），保证每一节都落在
        /// 地板上且不会抛异常。
        ///
        /// 每节的当前/最大 HP 取自快照；数组缺失或不够长时用 fallbackSegmentHp
        /// 作为满血上限。这里不再用本关配置统一回满，跨关受伤会原样保留。
        /// </summary>
        public static SnakeBody Rebuild(Board board, Cell head, int bodyLength,
            IReadOnlyList<float> segmentHp, IReadOnlyList<float> segmentMaxHp,
            IReadOnlyList<string> segmentEquipment, float fallbackSegmentHp)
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
                var maxHp = segmentMaxHp != null && i < segmentMaxHp.Count && segmentMaxHp[i] > 0f
                    ? segmentMaxHp[i]
                    : fallbackSegmentHp;
                if (maxHp <= 0f) maxHp = 1f;
                var hp = segmentHp != null && i < segmentHp.Count && !float.IsNaN(segmentHp[i])
                    ? Clamp(segmentHp[i], 0f, maxHp)
                    : maxHp;
                segments.Add(new Segment(position, Direction.Right, maxHp, hp, equipmentId));
                previous = position;
            }
            return new SnakeBody(segments);
        }

        /// <summary>读取第 i 节的最大 HP：缺失或非正数按 1 补齐。</summary>
        private static float ReadMaxHp(IReadOnlyList<float> segmentMaxHp, int index)
        {
            if (segmentMaxHp == null || index >= segmentMaxHp.Count) return 1f;
            return segmentMaxHp[index] > 0f ? segmentMaxHp[index] : 1f;
        }

        /// <summary>读取第 i 节的当前 HP：缺失按满血，越界钳到 [0, 最大 HP]。</summary>
        private static float ReadCurrentHp(IReadOnlyList<float> segmentHp, int index, float maxHp)
        {
            if (segmentHp == null || index >= segmentHp.Count || float.IsNaN(segmentHp[index])) return maxHp;
            return Clamp(segmentHp[index], 0f, maxHp);
        }

        /// <summary>浮点钳制；不用 Math.Clamp，保持与旧运行时的兼容性。</summary>
        private static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            return value > max ? max : value;
        }
    }
}

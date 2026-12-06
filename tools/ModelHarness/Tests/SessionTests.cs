using System;
using Rougelike.Model;
using Rougelike.Model.Content;

namespace Rougelike.ModelHarness
{
    public static partial class SelfTest
    {
        /// <summary>
        /// 跨关携带规则全部在 Model 层验证：不构造 CombatSession、不编译任何 Game 代码，
        /// 直接检查 RunCarry 的拍快照、归一化与按新出生点重建。
        /// </summary>
        private static void SessionTests()
        {
            Check("carry.capture-takes-hp-length-equipment", () =>
            {
                // 快照的字段：蛇头 HP、总长度（头 + 节）、每节装备 id。
                var body = new SnakeBody(new[]
                {
                    new Segment(default, Direction.Right, 10f, "eq_spikes"),
                    new Segment(default, Direction.Right, 10f),
                    new Segment(default, Direction.Right, 10f, "eq_plate")
                });
                var player = new Actor("player", ActorKind.Player, default, 12, 2, 1, body);
                var carry = RunCarry.Capture(player);

                if (carry.Hp != 12) return $"hp {carry.Hp}, expected 12";
                if (carry.MaxHp != 12) return $"max hp {carry.MaxHp}, expected 12";
                if (carry.BodyLength != 4) return $"body length {carry.BodyLength}, expected 4 (head + 3 segments)";
                if (carry.SegmentHp.Count != 3) return $"segment hp count {carry.SegmentHp.Count}, expected 3";
                if (carry.SegmentMaxHp.Count != 3) return $"segment max hp count {carry.SegmentMaxHp.Count}, expected 3";
                if (carry.SegmentHp[0] != 10 || carry.SegmentMaxHp[0] != 10)
                    return $"segment 0 hp {carry.SegmentHp[0]}/{carry.SegmentMaxHp[0]}, expected 10/10";
                if (carry.WeaponId != null) return $"weapon id '{carry.WeaponId}', expected null";
                if (carry.Equipment.Count != 3) return $"equipment count {carry.Equipment.Count}, expected 3";
                if (carry.Equipment[0] != "eq_spikes")
                    return $"segment 0 equipment '{carry.Equipment[0]}', expected eq_spikes";
                if (carry.Equipment[1] != null)
                    return $"segment 1 equipment '{carry.Equipment[1]}', expected null";
                if (carry.Equipment[2] != "eq_plate")
                    return $"segment 2 equipment '{carry.Equipment[2]}', expected eq_plate";

                // 没有蛇身的玩家：只带蛇头，长度 1、装备 0 个，HP 照带。
                var headOnly = RunCarry.Capture(new Actor("player", ActorKind.Player, default, 7, 1, 0));
                if (headOnly.Hp != 7) return $"head-only hp {headOnly.Hp}, expected 7";
                if (headOnly.BodyLength != 1) return $"head-only length {headOnly.BodyLength}, expected 1";
                if (headOnly.Equipment.Count != 0)
                    return $"head-only equipment count {headOnly.Equipment.Count}, expected 0";
                return null;
            });

            Check("carry.normalize-length-and-equipment", () =>
            {
                // 长度 < 1 按 1 处理：只剩蛇头，任何装备都没有容身之处。
                var zero = new RunCarry(5, 0, new[] { "eq_spikes" });
                if (zero.BodyLength != 1) return $"length 0 normalized to {zero.BodyLength}, expected 1";
                if (zero.Equipment.Count != 0)
                    return $"length 0 kept {zero.Equipment.Count} equipment, expected 0";
                var negative = new RunCarry(5, -3, null);
                if (negative.BodyLength != 1) return $"length -3 normalized to {negative.BodyLength}, expected 1";

                // 长度 1 同样是“只有蛇头”，传进来的装备一律裁掉。
                var one = new RunCarry(5, 1, new[] { "eq_spikes", "eq_plate" });
                if (one.BodyLength != 1) return $"length 1 normalized to {one.BodyLength}, expected 1";
                if (one.Equipment.Count != 0) return $"length 1 kept {one.Equipment.Count} equipment, expected 0";

                // 装备多于身体节数：按节序保留前 N 个，多余裁掉。
                var extra = new RunCarry(5, 3, new[] { "a", "b", "c", "d" });
                if (extra.Equipment.Count != 2)
                    return $"length 3 kept {extra.Equipment.Count} equipment, expected 2";
                if (extra.Equipment[0] != "a" || extra.Equipment[1] != "b")
                    return $"extra equipment kept '{extra.Equipment[0]}','{extra.Equipment[1]}', expected a,b";

                // 装备少于身体节数：尾部补 null，前面的槽位保持原序。
                var shortList = new RunCarry(5, 4, new[] { "a" });
                if (shortList.Equipment.Count != 3)
                    return $"length 4 equipment count {shortList.Equipment.Count}, expected 3";
                if (shortList.Equipment[0] != "a")
                    return $"padded equipment[0] '{shortList.Equipment[0]}', expected a";
                if (shortList.Equipment[1] != null || shortList.Equipment[2] != null)
                    return "padding slots are not null";

                // 空装备 / null 装备：全部补 null，长度只由总长度决定。
                var empty = new RunCarry(5, 3, new string[0]);
                if (empty.Equipment.Count != 2) return $"empty equipment count {empty.Equipment.Count}, expected 2";
                if (empty.Equipment[0] != null || empty.Equipment[1] != null)
                    return "empty equipment list produced non-null slots";
                var nullList = new RunCarry(5, 3, null);
                if (nullList.Equipment.Count != 2) return $"null equipment count {nullList.Equipment.Count}, expected 2";

                // 每节装备互相独立：允许重复 id，也允许同一快照里既有装备又有空槽。
                var duplicates = new RunCarry(5, 3, new[] { "a", "a" });
                if (duplicates.Equipment[0] != "a" || duplicates.Equipment[1] != "a")
                    return "duplicate equipment ids were not preserved";
                var mixed = new RunCarry(5, 4, new[] { "a", null, "a" });
                if (mixed.Equipment[1] != null) return "null slot inside a list was not preserved";
                if (mixed.Equipment[0] != "a" || mixed.Equipment[2] != "a")
                    return "duplicate ids around a null slot were not preserved";
                return null;
            });

            Check("carry.normalize-hp-clamped", () =>
            {
                if (new RunCarry(-5, 1, null).Hp != 0) return "negative hp was not clamped to 0";
                if (new RunCarry(0, 1, null).Hp != 0) return "hp 0 changed";
                if (new RunCarry(9, 1, null).Hp != 9) return "positive hp changed";
                return null;
            });

            Check("carry.rebuild-keeps-segments-on-floor", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;

                // 出生点左侧是墙：身后一排排不下时回退到上一有效格，不能落到墙上。
                var walled = new LevelDef
                {
                    Id = "X1",
                    Chapter = "X",
                    Rows = new[] { "#####", "#...#", "#####" },
                    PlayerX = 1,
                    PlayerY = 1
                };
                var carry = new RunCarry(12, 6, new[] { "eq_spikes", null, "eq_plate" });
                var run = LevelBuilder.Create(walled, content.Config, content.Weapons, 1,
                    content.Equipment, content.Items, content.Units, carry);
                if (run.Player.Body.Count != 5) return $"walled body count {run.Player.Body.Count}, expected 5";
                foreach (var segment in run.Player.Body.Segments)
                    if (!run.Board.IsOpen(segment.Position))
                        return $"walled segment at {segment.Position} is not floor";

                // 各节装备按 RunCarry 的节序落到对应身体节：空槽保持 null，多余位补 null。
                var slots = run.Player.Body.Segments;
                if (slots[0].EquipmentId != "eq_spikes")
                    return $"walled segment 0 equipment '{slots[0].EquipmentId}', expected eq_spikes";
                if (slots[1].EquipmentId != null)
                    return $"walled segment 1 equipment '{slots[1].EquipmentId}', expected null";
                if (slots[2].EquipmentId != "eq_plate")
                    return $"walled segment 2 equipment '{slots[2].EquipmentId}', expected eq_plate";
                if (slots[3].EquipmentId != null)
                    return $"walled segment 3 equipment '{slots[3].EquipmentId}', expected null";

                // 不传 bodyLength 时保持旧行为：按本关 combat.BodyLength 重建。
                // 体长是 float，生成蛇身时向下取整（Content 当前是 2）。
                var legacy = LevelBuilder.Create(walled, content.Config, content.Weapons, 1);
                var expectedDefaultLength = (int)Math.Floor(content.Config.Combat.BodyLength);
                if (legacy.Player.Body.Count + 1 != expectedDefaultLength)
                    return $"default body length {legacy.Player.Body.Count + 1}, expected {expectedDefaultLength}";

                // 出生点在最左列：向左越界时回退到蛇头格，同样不能抛异常。
                var edge = new LevelDef
                {
                    Id = "X2",
                    Chapter = "X",
                    Rows = new[] { ".....", ".....", "....." },
                    PlayerX = 0,
                    PlayerY = 1
                };
                var edgeCarry = new RunCarry(9, 5, null);
                var edgeRun = LevelBuilder.Create(edge, content.Config, content.Weapons, 1,
                    content.Equipment, content.Items, content.Units, edgeCarry);
                if (edgeRun.Player.Body.Count != 4) return $"edge body count {edgeRun.Player.Body.Count}, expected 4";
                foreach (var segment in edgeRun.Player.Body.Segments)
                    if (!edgeRun.Board.IsOpen(segment.Position))
                        return $"edge segment at {segment.Position} is not floor";
                return null;
            });
        }
    }
}

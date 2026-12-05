using System;
using Rougelike.Core.Json;
using Rougelike.Game;
using Rougelike.Model;
using Rougelike.Model.Content;

namespace Rougelike.ModelHarness
{
    public static partial class SelfTest
    {
        /// <summary>
        /// 跨关蛇身：直接构造真实的 CombatSession，走 TryAdvance / LevelBuilder.Create
        /// 的正式路径，验证长度与各节装备不会在进下一关时被重置掉。
        /// </summary>
        private static void SessionTests()
        {
            Check("session.body-length-carries-across-levels", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;

                var session = new CombatSession(content, MetaProgression.FromJson(new JsonObject()), 4242);
                if (session.LevelId != "A1") return $"expected A1, got {session.LevelId}";

                var body = session.Run.Player.Body;
                if (body == null) return "A1 player has no body";
                var segmentHp = session.Run.Combat.SegmentHp;
                body.Grow(body.Tail, Direction.Right, segmentHp);
                var expectedCount = body.Count;
                if (expectedCount != 2) return $"A1 body count {expectedCount} after one grow, expected 2";

                session.Run.End(RunStatus.Cleared);
                if (!session.TryAdvance()) return "TryAdvance refused a cleared level";
                if (session.LevelId != "A2") return $"advanced to {session.LevelId}, expected A2";

                var nextBody = session.Run.Player.Body;
                if (nextBody == null) return "next level player has no body";
                if (nextBody.Count != expectedCount)
                    return $"body count {nextBody.Count}, expected {expectedCount}";
                foreach (var segment in nextBody.Segments)
                {
                    // A2 出生点左侧紧贴墙体：回退后每一节仍必须落在地板上。
                    if (!session.Run.Board.IsOpen(segment.Position))
                        return $"segment at {segment.Position} is not on the floor";
                    if (Math.Abs(segment.Hp - segmentHp) > 0.001f)
                        return $"segment hp {segment.Hp}, expected full {segmentHp}";
                }
                return null;
            });

            Check("session.segment-equipment-carries", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;

                var session = new CombatSession(content, MetaProgression.FromJson(new JsonObject()), 4243);
                var player = session.Run.Player;
                player.Body.Grow(player.Body.Tail, Direction.Right, session.Run.Combat.SegmentHp);
                if (!EquipmentService.Equip(player, 0, "eq_spikes", content.Equipment))
                    return "could not equip segment 0";
                if (!EquipmentService.Equip(player, 1, "eq_plate", content.Equipment))
                    return "could not equip segment 1";

                session.Run.End(RunStatus.Cleared);
                if (!session.TryAdvance()) return "TryAdvance refused a cleared level";
                if (session.LevelId != "A2") return $"advanced to {session.LevelId}, expected A2";

                var body = session.Run.Player.Body;
                if (body == null || body.Count < 2) return $"body count {body?.Count ?? 0}, expected at least 2";
                if (body.Segments[0].EquipmentId != "eq_spikes")
                    return $"segment 0 equipment '{body.Segments[0].EquipmentId}', expected eq_spikes";
                if (body.Segments[1].EquipmentId != "eq_plate")
                    return $"segment 1 equipment '{body.Segments[1].EquipmentId}', expected eq_plate";
                if (session.Run.Player.BonusAttack != 1 || session.Run.Player.BonusDefense != 2)
                    return $"bonuses atk {session.Run.Player.BonusAttack} / def {session.Run.Player.BonusDefense}, expected 1 / 2";
                return null;
            });

            Check("levels.body-rebuild-keeps-segments-on-floor", () =>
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
                var run = LevelBuilder.Create(walled, content.Config, content.Weapons, 1, -1,
                    content.Equipment, content.Items, content.Units, 6);
                if (run.Player.Body.Count != 5) return $"walled body count {run.Player.Body.Count}, expected 5";
                foreach (var segment in run.Player.Body.Segments)
                    if (!run.Board.IsOpen(segment.Position))
                        return $"walled segment at {segment.Position} is not floor";

                // 不传 bodyLength 时保持旧行为：按本关 combat.BodyLength 重建。
                var legacy = LevelBuilder.Create(walled, content.Config, content.Weapons, 1);
                if (legacy.Player.Body.Count != content.Config.Combat.BodyLength - 1)
                    return $"default body count {legacy.Player.Body.Count}, expected {content.Config.Combat.BodyLength - 1}";

                // 出生点在最左列：向左越界时回退到蛇头格，同样不能抛异常。
                var edge = new LevelDef
                {
                    Id = "X2",
                    Chapter = "X",
                    Rows = new[] { ".....", ".....", "....." },
                    PlayerX = 0,
                    PlayerY = 1
                };
                var edgeRun = LevelBuilder.Create(edge, content.Config, content.Weapons, 1, -1,
                    content.Equipment, content.Items, content.Units, 5);
                if (edgeRun.Player.Body.Count != 4) return $"edge body count {edgeRun.Player.Body.Count}, expected 4";
                foreach (var segment in edgeRun.Player.Body.Segments)
                    if (!edgeRun.Board.IsOpen(segment.Position))
                        return $"edge segment at {segment.Position} is not floor";
                return null;
            });
        }
    }
}

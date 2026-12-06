using System;
using Rougelike.Model;
using Rougelike.Model.Content;

namespace Rougelike.ModelHarness
{
    public static partial class SelfTest
    {
        /// <summary>
        /// 用真实内容（unit_boss_a5 + wp_sword + tree.boss_basic）搭一张近身棋盘：
        /// 玩家在 Boss 左缘，Boss 锚点 (3,2)、2×2 足迹覆盖 (3,2)-(4,3)。
        /// 三个检查都走 LevelBuilder + TurnEngine 的正式路径，不复制节奏规则。
        /// </summary>
        private static (RunState Run, TurnEngine Engine, string Error) BossRhythmRun()
        {
            var content = ContentBundle.Load(_contentRootForTests, out var error);
            if (content == null) return (null, null, error);

            var level = new LevelDef
            {
                Id = "boss_rhythm",
                Chapter = "A",
                Rows = new[]
                {
                    "..........",
                    "..........",
                    "..........",
                    "..........",
                    "..........",
                    "..........",
                    "..........",
                    ".........."
                },
                PlayerX = 2,
                PlayerY = 2
            };
            level.Enemies.Add(new EnemySpawn { X = 3, Y = 2, UnitId = "unit_boss_a5" });

            var run = LevelBuilder.Create(level, content.Config, content.Weapons, 7,
                content.Equipment, content.Items, content.Units);
            return (run, new TurnEngine(run), null);
        }

        private static void BossRhythmTests()
        {
            Check("boss.telegraph-set-during-charge", () =>
            {
                var (run, engine, error) = BossRhythmRun();
                if (run == null) return error;
                var boss = run.Enemies[0];
                if (boss.Size != 2) return $"boss size {boss.Size}, expected 2";
                if (boss.Recovery != 3) return $"boss recovery {boss.Recovery}, expected 3";

                engine.Wait(); // 站定且能打到 → 起手蓄力
                if (boss.Position != new Cell(3, 2))
                    return $"boss moved to {boss.Position} while charging";
                if (!boss.IsCharging || boss.ChargeRemaining != 1)
                    return $"charge {boss.ChargeRemaining}, expected 1";
                if (boss.Intent != EnemyIntent.Charge)
                    return $"intent {boss.Intent}, expected Charge";
                if (boss.TelegraphDirection == null)
                    return "telegraph is null during charge";
                return boss.TelegraphDirection == Direction.Left
                    ? null
                    : $"telegraph {boss.TelegraphDirection}, expected Left (player is left of the footprint)";
            });

            Check("boss.recovery-blocks-three-phases", () =>
            {
                var (run, engine, error) = BossRhythmRun();
                if (run == null) return error;
                var boss = run.Enemies[0];

                engine.Wait(); // 起手
                var hit = engine.Wait(); // 出手
                if (hit.DamageToPlayer != 3)
                    return $"boss dealt {hit.DamageToPlayer}, expected 3";
                if (boss.RecoverTurns != 3)
                    return $"recover turns {boss.RecoverTurns} after the attack, expected 3";
                if (boss.Intent != EnemyIntent.Recover)
                    return $"intent {boss.Intent} after the attack";
                if (boss.TelegraphDirection != null)
                    return $"telegraph {boss.TelegraphDirection} after the attack";
                var anchor = boss.Position;

                // 出手后的 3 个环境阶段：Intent=Recover、不移动、不蓄力、预警为空。
                for (var phase = 0; phase < 3; phase++)
                {
                    var result = engine.Wait();
                    var expected = 2 - phase;
                    if (boss.Intent != EnemyIntent.Recover)
                        return $"intent {boss.Intent} on recovery phase {phase}";
                    if (boss.RecoverTurns != expected)
                        return $"recover turns {boss.RecoverTurns} on recovery phase {phase}, expected {expected}";
                    if (boss.IsCharging)
                        return $"boss charged on recovery phase {phase}";
                    if (boss.TelegraphDirection != null)
                        return $"telegraph {boss.TelegraphDirection} on recovery phase {phase}";
                    if (boss.Position != anchor)
                        return $"boss moved to {boss.Position} on recovery phase {phase}";
                    foreach (var combatEvent in result.Events)
                        if (combatEvent.Kind == CombatEventKind.Hit && combatEvent.ActorId == boss.Id)
                            return $"boss took a Hit event on recovery phase {phase}";
                }

                // 第 4 个环境阶段才恢复决策：仍站定且能打到，于是重新蓄力并给出方向。
                engine.Wait();
                if (!boss.IsCharging || boss.ChargeRemaining != 1)
                    return $"boss did not recharge after 3 recovery phases: {boss.ChargeRemaining}";
                if (boss.Intent != EnemyIntent.Charge)
                    return $"intent {boss.Intent} after recovery, expected Charge";
                return boss.TelegraphDirection == Direction.Left
                    ? null
                    : $"telegraph {boss.TelegraphDirection} after recovery, expected Left";
            });

            Check("boss.no-hit-event-on-move", () =>
            {
                var (run, engine, error) = BossRhythmRun();
                if (run == null) return error;
                var boss = run.Enemies[0];

                // 先真实打 Boss 一次：只有这一下应该产生 Boss 的 Hit。
                var attack = engine.Move(Direction.Right);
                if (!attack.Attacked) return "player did not attack the boss";
                var realHit = false;
                foreach (var combatEvent in attack.Events)
                    if (combatEvent.Kind == CombatEventKind.Hit && combatEvent.ActorId == boss.Id)
                        realHit = true;
                if (!realHit) return "the real attack produced no boss Hit event";

                // 退两步让 Boss 必须移动；之后每次 Wait 都检查事件列表里没有 Boss 的 Hit。
                engine.Move(Direction.Left);
                engine.Move(Direction.Left);
                var moveTurns = 0;
                for (var turn = 0; turn < 10; turn++)
                {
                    var before = boss.Position;
                    var result = engine.Wait();
                    var moved = boss.Position != before;
                    foreach (var combatEvent in result.Events)
                    {
                        if (combatEvent.Kind != CombatEventKind.Hit || combatEvent.ActorId != boss.Id) continue;
                        return moved
                            ? $"boss got a Hit event on a move turn ({before}->{boss.Position})"
                            : $"boss got a Hit event on a turn where it did not move ({boss.Position})";
                    }
                    if (moved) moveTurns++;
                }

                return moveTurns > 0
                    ? null
                    : "boss never moved; the scenario did not exercise a move turn";
            });
        }
    }
}

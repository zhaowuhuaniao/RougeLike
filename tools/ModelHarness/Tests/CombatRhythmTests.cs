using System;
using System.Collections.Generic;
using Rougelike.Model;
using Rougelike.Model.Content;

namespace Rougelike.ModelHarness
{
    public static partial class SelfTest
    {
        /// <summary>
        /// 构造一个干净棋盘上的“玩家 + 单个敌人”场面，供节奏检查使用。
        /// 敌人武器可近战可远程；移速与后摇显式传入，检查里不重复实现规则。
        /// </summary>
        private static RunState RhythmRun(Cell playerCell, Cell enemyCell, int playerHp = 10,
            int enemyHp = 20, int enemyAttack = 3, WeaponKind weaponKind = WeaponKind.Melee,
            int weaponRange = 1, int recovery = 0, double moveSpeed = 1.0)
        {
            var board = new Board(10, 8);
            var player = new Actor("player", ActorKind.Player, playerCell, playerHp, 2, 0, null, Direction.Right);
            var enemy = new Actor("enemy", ActorKind.Enemy, enemyCell, enemyHp, enemyAttack, 0)
            {
                MoveSpeed = moveSpeed,
                Recovery = recovery
            };
            enemy.Weapon = new WeaponState(new WeaponDef
            {
                Id = "rhythm_weapon",
                NameKey = "weapon.sword",
                Kind = weaponKind,
                Damage = 2,
                Cooldown = 0,
                Range = weaponRange
            });
            return new RunState(board, player, new[] { enemy }, 1, new CombatConfig(), null);
        }

        /// <summary>事件列表里第一个指定类型、指定行动者的事件下标；找不到返回 -1。</summary>
        private static int EventIndex(IReadOnlyList<CombatEvent> events, CombatEventKind kind, string actorId)
        {
            for (var i = 0; i < events.Count; i++)
                if (events[i].Kind == kind && events[i].ActorId == actorId) return i;
            return -1;
        }

        private static void CombatRhythmTests()
        {
            Check("units.move-speed-and-recovery-from-data", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                var expected = new[]
                {
                    (Id: "unit_sword", Speed: 0.5, Recovery: 2),
                    (Id: "unit_bow", Speed: 0.5, Recovery: 1),
                    (Id: "unit_boss_a5", Speed: 1.0, Recovery: 3),
                    (Id: "unit_boss_b5", Speed: 1.0, Recovery: 3)
                };
                foreach (var item in expected)
                {
                    if (!content.Units.TryGet(item.Id, out var unit)) return $"'{item.Id}' missing";
                    if (Math.Abs(unit.MoveSpeed - item.Speed) > 0.0001)
                        return $"{item.Id} moveSpeed {unit.MoveSpeed}, expected {item.Speed}";
                    if (unit.Recovery != item.Recovery)
                        return $"{item.Id} recovery {unit.Recovery}, expected {item.Recovery}";
                }
                return null;
            });

            Check("enemy.half-speed-moves-every-other-turn", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;

                // 用真实 units.json：unit_sword 移速 0.5，走一条完全空旷的直线。
                var level = new LevelDef
                {
                    Id = "rhythm_half_speed",
                    Chapter = "A",
                    Rows = new[] { "..........", "..........", "..........", "..........", "..........", ".........." },
                    PlayerX = 1,
                    PlayerY = 2
                };
                level.Enemies.Add(new EnemySpawn { X = 5, Y = 2, UnitId = "unit_sword" });
                var run = LevelBuilder.Create(level, content.Config, content.Weapons, 1, -1,
                    content.Equipment, content.Items, content.Units);
                var enemy = run.Enemies[0];
                if (Math.Abs(enemy.MoveSpeed - 0.5) > 0.0001)
                    return $"enemy moveSpeed {enemy.MoveSpeed}, expected 0.5 from units.json";
                var engine = new TurnEngine(run);

                engine.Wait();
                if (enemy.Position != new Cell(5, 2))
                    return $"moved on a half point turn to {enemy.Position}";
                if (Math.Abs(enemy.MovePoints - 0.5) > 0.0001)
                    return $"move points {enemy.MovePoints}, expected 0.5";

                engine.Wait();
                if (enemy.Position != new Cell(4, 2))
                    return $"second turn ended at {enemy.Position}, expected 4,2";
                return Math.Abs(enemy.MovePoints) < 0.0001
                    ? null
                    : $"move points {enemy.MovePoints}, expected 0 after the step";
            });

            Check("enemy.charge-when-stationary-in-range", () =>
            {
                var run = RhythmRun(new Cell(2, 2), new Cell(3, 2), recovery: 2);
                var enemy = run.Enemies[0];
                var engine = new TurnEngine(run);

                engine.Wait();
                if (enemy.Position != new Cell(3, 2)) return $"stationary enemy moved to {enemy.Position}";
                if (!enemy.IsCharging || enemy.ChargeRemaining != 1)
                    return $"charge {enemy.ChargeRemaining} while stationary in range";
                if (enemy.Intent != EnemyIntent.Charge) return $"intent {enemy.Intent}, expected Charge";
                return enemy.TelegraphDirection == Direction.Left
                    ? null
                    : $"telegraph {enemy.TelegraphDirection?.ToString() ?? "null"}, expected Left";
            });

            Check("enemy.recovery-blocks-after-attack", () =>
            {
                var run = RhythmRun(new Cell(2, 2), new Cell(3, 2),
                    playerHp: 10, enemyHp: 20, enemyAttack: 3, recovery: 2);
                var enemy = run.Enemies[0];
                var engine = new TurnEngine(run);

                engine.Wait(); // 起手
                var hit = engine.Wait(); // 出手
                if (run.Player.Hp != 7) return $"player hp {run.Player.Hp} after the hit, expected 7";
                if (hit.DamageToPlayer != 3) return $"damage accumulator {hit.DamageToPlayer}, expected 3";
                if (enemy.RecoverTurns != 2) return $"recover turns {enemy.RecoverTurns}, expected 2";

                // 后摇第 1 个环境阶段：玩家可以打中它，但打不断后摇。
                var position = enemy.Position;
                var hpBefore = enemy.Hp;
                var bump = engine.Move(Direction.Right);
                if (!bump.Attacked) return "player did not bump the recovering enemy";
                if (enemy.Position != position) return $"recovering enemy moved to {enemy.Position}";
                if (enemy.Hp != hpBefore - 2) return $"recovering enemy hp {enemy.Hp}, expected {hpBefore - 2}";
                if (enemy.RecoverTurns != 1) return $"recover turns {enemy.RecoverTurns}, expected 1";
                if (enemy.Intent != EnemyIntent.Recover) return $"intent {enemy.Intent} during recovery";
                if (enemy.IsCharging) return "recovering enemy started charging";

                // 后摇第 2 个环境阶段：仍然不移动、不蓄力。
                engine.Wait();
                if (enemy.RecoverTurns != 0) return $"recover turns {enemy.RecoverTurns}, expected 0";
                if (enemy.Intent != EnemyIntent.Recover) return $"intent {enemy.Intent} on the last recovery phase";
                if (enemy.Position != position) return $"recovering enemy moved to {enemy.Position}";
                if (enemy.IsCharging) return "recovering enemy started charging on the last recovery phase";
                if (run.Player.Hp != 7) return $"player hp {run.Player.Hp} during recovery, expected 7";

                // 第 3 个环境阶段恢复决策：站着不动且能打到，于是重新起手。
                engine.Wait();
                if (!enemy.IsCharging || enemy.ChargeRemaining != 1)
                    return $"did not resume charging after recovery: {enemy.ChargeRemaining}";
                return enemy.Intent == EnemyIntent.Charge ? null : $"intent {enemy.Intent}, expected Charge";
            });

            Check("enemy.recovery-from-miss", () =>
            {
                var run = RhythmRun(new Cell(2, 2), new Cell(6, 2), playerHp: 10, enemyHp: 20,
                    enemyAttack: 3, weaponKind: WeaponKind.Ranged, weaponRange: 6, recovery: 1);
                var enemy = run.Enemies[0];
                var engine = new TurnEngine(run);

                engine.Wait(); // 起手
                var miss = engine.Move(Direction.Up); // 玩家走出同一行，敌人这一击落空
                if (miss.DamageToPlayer != 0) return $"miss dealt {miss.DamageToPlayer} damage";
                if (run.Player.Hp != 10) return $"player hp {run.Player.Hp} after the miss";
                if (run.EnemyBullets.Count != 0) return $"miss spawned {run.EnemyBullets.Count} bullets";
                if (enemy.RecoverTurns != 1) return $"recover turns {enemy.RecoverTurns} after a miss, expected 1";
                if (enemy.Intent != EnemyIntent.Recover) return $"intent {enemy.Intent} after a miss";
                if (enemy.TelegraphDirection != null) return $"telegraph {enemy.TelegraphDirection} after a miss";

                engine.Wait(); // 落空后的后摇阶段
                if (enemy.RecoverTurns != 0) return $"recover turns {enemy.RecoverTurns}, expected 0";
                if (enemy.Intent != EnemyIntent.Recover) return $"intent {enemy.Intent} on the recovery phase";
                return enemy.IsCharging ? "enemy charged during recovery" : null;
            });

            Check("enemy.recovery-clears-telegraph", () =>
            {
                var run = RhythmRun(new Cell(2, 2), new Cell(3, 2), recovery: 2);
                var enemy = run.Enemies[0];
                var engine = new TurnEngine(run);

                engine.Wait(); // 起手，预警方向 Left
                if (enemy.TelegraphDirection != Direction.Left) return "telegraph missing while charging";
                engine.Wait(); // 出手，进入后摇
                if (enemy.TelegraphDirection != null)
                    return $"telegraph {enemy.TelegraphDirection} after the attack";
                if (enemy.RecoverTurns != 2) return $"recover turns {enemy.RecoverTurns}, expected 2";

                engine.Wait(); // 后摇第 1 阶段
                if (enemy.TelegraphDirection != null)
                    return $"telegraph {enemy.TelegraphDirection} during recovery";
                if (enemy.RecoverTurns != 1) return $"recover turns {enemy.RecoverTurns}, expected 1";
                return null;
            });

            Check("boss.recovery-three-turns", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                if (!content.Units.TryGet("unit_boss_a5", out var unit)) return "unit_boss_a5 missing";

                var board = new Board(10, 8);
                var player = new Actor("player", ActorKind.Player, new Cell(2, 2), 30, 2, 0);
                var boss = new Actor("boss", ActorKind.Enemy, new Cell(3, 2),
                    unit.Hp ?? 24, unit.Attack ?? 4, 0)
                {
                    Size = Math.Max(1, unit.Size),
                    Behavior = unit.Behavior,
                    MoveSpeed = unit.MoveSpeed,
                    Recovery = unit.Recovery
                };
                boss.Weapon = new WeaponState(new WeaponDef
                {
                    Id = "boss_weapon", NameKey = "weapon.sword", Kind = WeaponKind.Melee,
                    // Boss 攻击是 float，武器伤害仍是 int：这里按伤害结算规则取整。
                    Damage = (int)Math.Round(boss.Attack), Cooldown = 0, Range = 1
                });
                var run = new RunState(board, player, new[] { boss }, 1, new CombatConfig(), null);
                var engine = new TurnEngine(run);

                engine.Wait(); // 起手
                engine.Wait(); // 出手
                if (run.Player.Hp != 26) return $"player hp {run.Player.Hp} after the boss hit, expected 26";
                if (boss.RecoverTurns != 3) return $"boss recover turns {boss.RecoverTurns}, expected 3";

                // 接下来 3 个环境阶段都待机；第 4 个阶段才恢复决策。
                for (var phase = 0; phase < 3; phase++)
                {
                    engine.Wait();
                    var expected = 2 - phase;
                    if (boss.RecoverTurns != expected)
                        return $"boss recover turns {boss.RecoverTurns} on recovery phase {phase}, expected {expected}";
                    if (boss.Intent != EnemyIntent.Recover) return $"boss intent {boss.Intent} during recovery";
                    if (boss.IsCharging) return "boss charged during recovery";
                    if (boss.Position != new Cell(3, 2)) return $"boss moved to {boss.Position} during recovery";
                    if (run.Player.Hp != 26) return $"player hp {run.Player.Hp} during recovery";
                }

                engine.Wait();
                return boss.IsCharging && boss.ChargeRemaining == 1
                    ? null
                    : $"boss did not resume charging after recovery: {boss.ChargeRemaining}/{boss.Intent}";
            });

            Check("combat.events-move-and-wait", () =>
            {
                var moveRun = RhythmRun(new Cell(2, 2), new Cell(6, 2));
                var move = new TurnEngine(moveRun).Move(Direction.Right);
                var moveIndex = EventIndex(move.Events, CombatEventKind.Move, "player");
                if (moveIndex < 0) return "no Move event for the player";
                var moveEvent = move.Events[moveIndex];
                if (moveEvent.From != new Cell(2, 2) || moveEvent.To != new Cell(3, 2))
                    return $"move event {moveEvent.From}->{moveEvent.To}, expected 2,2->3,2";

                var waitRun = RhythmRun(new Cell(2, 2), new Cell(6, 2));
                var wait = new TurnEngine(waitRun).Wait();
                return EventIndex(wait.Events, CombatEventKind.Wait, "player") >= 0
                    ? null
                    : "no Wait event for the player";
            });

            Check("combat.events-order-and-kinds", () =>
            {
                var board = new Board(8, 6);
                var player = new Actor("player", ActorKind.Player, new Cell(2, 2), 20, 2, 0, null, Direction.Right);
                var melee = new Actor("enemy_a", ActorKind.Enemy, new Cell(3, 2), 1, 2, 0)
                {
                    ChargeRemaining = 1,
                    Intent = EnemyIntent.Charge,
                    TelegraphDirection = Direction.Left,
                    Recovery = 2
                };
                melee.Weapon = new WeaponState(new WeaponDef
                {
                    Id = "a_sword", NameKey = "weapon.sword", Kind = WeaponKind.Melee,
                    Damage = 2, Cooldown = 0, Range = 1
                });
                var archer = new Actor("enemy_b", ActorKind.Enemy, new Cell(2, 5), 20, 2, 0)
                {
                    ChargeRemaining = 1,
                    Intent = EnemyIntent.Charge
                };
                archer.Weapon = new WeaponState(new WeaponDef
                {
                    Id = "b_bow", NameKey = "weapon.bow", Kind = WeaponKind.Ranged,
                    Damage = 1, Cooldown = 0, Range = 6
                });
                var bow = new WeaponState(new WeaponDef
                {
                    Id = "player_bow", NameKey = "weapon.bow", Kind = WeaponKind.Ranged,
                    Damage = 2, Cooldown = 0, Range = 6, Bullet = BulletType.Projectile,
                    PlayerCellsPerTurn = 10
                });
                var run = new RunState(board, player, new[] { melee, archer }, 1, new CombatConfig(), bow);
                // 上一回合留下的敌弹：本回合结算末尾命中玩家。
                run.EnemyBullets.Add(new EnemyBullet(new Cell(2, 3), Direction.Down, 1, 5, "enemy_b"));

                var result = new TurnEngine(run).Move(Direction.Right);
                var events = result.Events;
                if (!result.Attacked || !result.EnemyKilled) return "player bump was not resolved as a kill";
                if (result.ShotsFired != 2) return $"shots {result.ShotsFired}, expected 2";
                if (result.DamageToEnemy != 2) return $"DamageToEnemy {result.DamageToEnemy}, expected 2";
                if (result.DamageToPlayer != 1) return $"DamageToPlayer {result.DamageToPlayer}, expected 1";

                var attack = EventIndex(events, CombatEventKind.Attack, "player");
                if (attack < 0) return "no player Attack event";
                if (events[attack].TargetId != "enemy_a" || events[attack].To != new Cell(3, 2))
                    return $"player Attack target {events[attack].TargetId}@{events[attack].To}";
                if (attack + 1 >= events.Count || events[attack + 1].Kind != CombatEventKind.Hit)
                    return "player attack not followed by a Hit event";
                if (attack + 2 >= events.Count || events[attack + 2].Kind != CombatEventKind.Death)
                    return "killed enemy has no Death event";

                var playerShot = EventIndex(events, CombatEventKind.ShotFired, "player");
                if (playerShot < attack) return "player ShotFired was recorded before the player attack";

                var enemyAttack = EventIndex(events, CombatEventKind.Attack, "enemy_b");
                if (enemyAttack < playerShot) return "enemy attack was recorded before the player shot";
                if (events[enemyAttack].To != new Cell(2, 2))
                    return $"enemy attack target cell {events[enemyAttack].To}, expected 2,2";
                if (events[enemyAttack].TargetId != "player")
                    return $"enemy attack target {events[enemyAttack].TargetId}, expected player";

                var enemyShot = EventIndex(events, CombatEventKind.ShotFired, "enemy_b");
                if (enemyShot < enemyAttack) return "enemy ShotFired was recorded before its Attack";

                var last = events[events.Count - 1];
                if (last.Kind != CombatEventKind.Hit || last.ActorId != "player" || last.Amount != 1)
                    return $"last event {last.Kind}/{last.ActorId}/{last.Amount}, expected the enemy bullet Hit on the player";
                return last.TargetId == "enemy_b" ? null : $"bullet hit source {last.TargetId}, expected enemy_b";
            });
        }
    }
}

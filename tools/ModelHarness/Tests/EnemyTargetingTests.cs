using System;
using System.Collections.Generic;
using Rougelike.Model;
using Rougelike.Model.Ai;

namespace Rougelike.ModelHarness
{
    public static partial class SelfTest
    {
        /// <summary>
        /// 构造“蛇头 + 身体节 + 一个无武器的陪练敌人”的场面。
        /// 陪练敌人放在玩家下方，玩家每回合撞它一下即可推进环境阶段，
        /// 而蛇头与身体都不会移动，便于观察敌人到底打了哪一格。
        /// </summary>
        private static RunState EnemyBodyRun(Cell playerCell, Segment[] segments, Cell enemyCell,
            Cell? bagCell, int enemyAttack = 3, int enemyHp = 20, int playerHp = 10, bool armed = true,
            WeaponKind weaponKind = WeaponKind.Melee)
        {
            var board = new Board(8, 6);
            var body = segments == null || segments.Length == 0 ? null : new SnakeBody(segments);
            var player = new Actor("player", ActorKind.Player, playerCell, playerHp, 2, 0, body, Direction.Right);
            var enemies = new List<Actor>();
            var enemy = new Actor("enemy_0", ActorKind.Enemy, enemyCell, enemyHp, enemyAttack, 0);
            if (armed)
            {
                enemy.Weapon = new WeaponState(new WeaponDef
                {
                    Id = "enemy_weapon", NameKey = "weapon.sword", Kind = weaponKind,
                    Damage = enemyAttack, Cooldown = weaponKind == WeaponKind.Ranged ? 1 : 0,
                    Range = weaponKind == WeaponKind.Ranged ? 6 : 1
                });
            }
            enemies.Add(enemy);
            if (bagCell.HasValue)
                enemies.Add(new Actor("enemy_bag", ActorKind.Enemy, bagCell.Value, 100, 0, 0));
            return new RunState(board, player, enemies, 1);
        }

        private static void EnemyTargetingTests()
        {
            Check("enemy.melee-hits-body-not-head", () =>
            {
                // 蛇头在 (2,2)，身体节在 (1,2)；敌人 (1,3) 只贴住身体、够不到头。
                var segment = new Segment(new Cell(1, 2), Direction.Left, 8);
                var run = EnemyBodyRun(new Cell(2, 2), new[] { segment }, new Cell(1, 3), new Cell(2, 1));
                var enemy = run.Enemies[0];
                var engine = new TurnEngine(run);

                var first = engine.Move(Direction.Down); // 玩家撞陪练，推进环境阶段
                if (!first.Attacked) return "player did not bump the training enemy";
                if (enemy.ChargeRemaining != 1 || enemy.Intent != EnemyIntent.Charge)
                    return $"E0 charge {enemy.ChargeRemaining}/{enemy.Intent}";

                var second = engine.Move(Direction.Down); // 下一个环境阶段就出手
                if (run.Player.Hp != 10) return $"head took damage (hp {run.Player.Hp})";
                if (Math.Abs(segment.Hp - 5f) > 0.001f) return $"body hp {segment.Hp}, expected 5";
                if (second.DamageToPlayer != 3) return $"damage accumulator {second.DamageToPlayer}, expected 3";
                return null;
            });

            Check("enemy.body-death-drops-equipment", () =>
            {
                var segment = new Segment(new Cell(1, 2), Direction.Left, 2, "eq_spikes");
                var run = EnemyBodyRun(new Cell(2, 2), new[] { segment }, new Cell(1, 3), new Cell(2, 1));
                var engine = new TurnEngine(run);

                engine.Move(Direction.Down); // 起手蓄力
                var second = engine.Move(Direction.Down); // 下一个环境阶段出手

                if (run.Player.Hp != 10) return $"head took damage (hp {run.Player.Hp})";
                if (run.Player.Body.Count != 0) return $"body count {run.Player.Body.Count}";
                if (run.Drops.Count != 1) return $"drops {run.Drops.Count}";
                if (run.Drops[0].EquipmentId != "eq_spikes") return $"drop id {run.Drops[0].EquipmentId}";
                if (run.Drops[0].Position != new Cell(1, 2)) return $"drop at {run.Drops[0].Position}";
                return second.DamageToPlayer == 2 ? null : $"damage accumulator {second.DamageToPlayer}, expected 2";
            });

            Check("enemy.ranged-targets-body-in-line", () =>
            {
                // 身体节与弓手同排、蛇头不在这一排：远程目标应选最近的身体格。
                var segment = new Segment(new Cell(2, 3), Direction.Up, 8);
                var run = EnemyBodyRun(new Cell(2, 2), new[] { segment }, new Cell(5, 3), new Cell(2, 1),
                    enemyAttack: 2, weaponKind: WeaponKind.Ranged);
                var engine = new TurnEngine(run);

                engine.Move(Direction.Down); // 起手蓄力
                engine.Move(Direction.Down); // 下一个环境阶段朝身体节发射

                if (run.Player.Hp != 10) return $"head took damage (hp {run.Player.Hp})";
                if (Math.Abs(segment.Hp - 8f) > 0.001f) return $"body hp {segment.Hp}, expected 8 before the bullet arrives";
                return run.EnemyBullets.Count == 1 && run.EnemyBullets[0].Position == new Cell(4, 3)
                    ? null
                    : $"bullets {run.EnemyBullets.Count}, expected 1 in flight at 4,3";
            });

            Check("enemy.never-steps-onto-player-body", () =>
            {
                // 身体节 (1,2) 正好挡在敌人 (0,2) 与蛇头之间；没有武器时它只能移动，
                // 修复前会把身体格当成空路直接踩上去。
                var run = EnemyBodyRun(new Cell(2, 2), new[] { new Segment(new Cell(1, 2), Direction.Left, 8) },
                    new Cell(0, 2), new Cell(2, 1), armed: false);
                var enemy = run.Enemies[0];

                new TurnEngine(run).Move(Direction.Down);
                foreach (var cell in run.PlayerCells)
                    if (enemy.Occupies(cell)) return $"enemy overlaps player cell {cell}";
                return enemy.Position == new Cell(1, 2) ? "enemy stepped onto the body cell" : null;
            });

            Check("enemy.charge-rhythm-recovers-after-hit", () =>
            {
                var run = EnemyBodyRun(new Cell(2, 2), null, new Cell(3, 2), new Cell(2, 1));
                var enemy = run.Enemies[0];
                enemy.Recovery = 2;
                var engine = new TurnEngine(run);

                var first = engine.Move(Direction.Down);
                if (!first.Attacked) return "player did not bump the training enemy";
                if (enemy.ChargeRemaining != 1 || enemy.Intent != EnemyIntent.Charge)
                    return $"E0 charge {enemy.ChargeRemaining}/{enemy.Intent}";
                if (run.Player.Hp != 10) return "player was hit during the first charge turn";

                var second = engine.Move(Direction.Down);
                if (run.Player.Hp != 7) return $"head hp {run.Player.Hp} after the hit, expected 7";
                if (second.DamageToPlayer != 3) return $"damage accumulator {second.DamageToPlayer}, expected 3";
                if (enemy.IsCharging || enemy.Intent != EnemyIntent.Recover)
                    return $"no recovery after the hit: {enemy.ChargeRemaining}/{enemy.Intent}";
                if (enemy.RecoverTurns != 2) return $"recover turns {enemy.RecoverTurns}, expected 2";
                if (enemy.TelegraphDirection != null)
                    return $"telegraph not cleared after the hit: {enemy.TelegraphDirection}";

                // 后摇期间仍可被玩家攻击，且攻击不会打断后摇。
                var before = enemy.Position;
                var hpBefore = enemy.Hp;
                var third = engine.Move(Direction.Right);
                if (!third.Attacked) return "player did not bump the recovering enemy";
                if (enemy.Position != before) return $"recovering enemy moved to {enemy.Position}";
                if (enemy.Hp == hpBefore) return "player attack did not damage the recovering enemy";
                if (enemy.RecoverTurns != 1) return $"recover turns {enemy.RecoverTurns}, expected 1 after one phase";
                if (enemy.Intent != EnemyIntent.Recover) return $"intent {enemy.Intent} during recovery";
                return run.EnemyBullets.Count == 0 ? null : $"melee spawned {run.EnemyBullets.Count} bullets";
            });

            Check("enemy.charge-telegraph-direction", () =>
            {
                // 四个朝向各起手一次：预警方向必须指向最近的玩家格。
                var cases = new[]
                {
                    (Player: new Cell(2, 2), Enemy: new Cell(6, 2), Expected: Direction.Left),
                    (Player: new Cell(6, 2), Enemy: new Cell(2, 2), Expected: Direction.Right),
                    (Player: new Cell(2, 2), Enemy: new Cell(2, 5), Expected: Direction.Down),
                    (Player: new Cell(2, 5), Enemy: new Cell(2, 2), Expected: Direction.Up)
                };
                foreach (var test in cases)
                {
                    var run = EnemyRun(test.Player, test.Enemy);
                    var enemy = run.Enemies[0];
                    new TurnEngine(run).Wait();
                    if (!enemy.IsCharging || enemy.ChargeRemaining != 1)
                        return $"charge {enemy.ChargeRemaining} for expected {test.Expected}";
                    if (enemy.TelegraphDirection != test.Expected)
                        return $"telegraph {enemy.TelegraphDirection?.ToString() ?? "null"}, expected {test.Expected}";
                }

                // 蓄力后玩家移出射线：出手落空，预警方向必须清空。
                var missRun = EnemyRun(new Cell(2, 2), new Cell(6, 2));
                var missEnemy = missRun.Enemies[0];
                var missEngine = new TurnEngine(missRun);
                missEngine.Wait(); // 起手蓄力
                if (missEnemy.TelegraphDirection != Direction.Left) return "telegraph missing before the miss";
                missEngine.Move(Direction.Up); // 玩家离开同一行
                if (missEnemy.TelegraphDirection != null)
                    return $"telegraph {missEnemy.TelegraphDirection} after a miss";
                if (missEnemy.IsCharging) return "charge was not cleared after a miss";
                if (missRun.EnemyBullets.Count != 0) return $"miss spawned {missRun.EnemyBullets.Count} bullets";
                return missRun.Player.Hp == 10 ? null : $"player hp {missRun.Player.Hp} after the miss";
            });
        }
    }
}

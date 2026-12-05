using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Rougelike.Core.Assets;
using Rougelike.Core.I18n;
using Rougelike.Core.Json;
using Rougelike.Core.Save;
using Rougelike.Model;
using Rougelike.Model.Ai;
using Rougelike.Model.Content;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.ModelHarness
{
    public static partial class SelfTest
    {private static RunState MultiEnemyRun(Cell playerCell, Cell[] enemyCells)
        {
            var board = new Board(8, 6);
            var player = new Actor("player", ActorKind.Player, playerCell, 10, 2, 0);
            var enemies = new List<Actor>();
            for (var i = 0; i < enemyCells.Length; i++)
                enemies.Add(new Actor($"enemy_{i}", ActorKind.Enemy, enemyCells[i], 5, 1, 0));
            return new RunState(board, player, enemies, 1);
        }

private static Board MazeBoard()
        {
            var board = new Board(9, 7);
            for (var y = 0; y < 7; y++)
                if (y != 5) board.SetWall(new Cell(4, y), true);
            return board;
        }

private static void PathfinderTests()
        {
            Check("pathfinder.detours-around-wall", () =>
            {
                var board = MazeBoard();
                var path = Pathfinder.FindPath(board, new Cell(7, 3), new Cell(1, 3));
                if (path == null) return "no path through the gap";
                if (path.Count - 1 <= 6) return $"path of {path.Count - 1} steps is not a detour";
                return path.Contains(new Cell(4, 5)) ? null : "path did not use the gap at (4,5)";
            });

            Check("pathfinder.unreachable", () =>
            {
                var board = MazeBoard();
                board.SetWall(new Cell(0, 3), true);
                board.SetWall(new Cell(1, 2), true);
                board.SetWall(new Cell(1, 4), true);
                board.SetWall(new Cell(2, 3), true);
                return Pathfinder.NextStep(board, new Cell(7, 3), new Cell(1, 3)) == null
                    ? null
                    : "found a path into a sealed cell";
            });
        }

        private static void ActorTests()
        {
            Check("actor.facing-follows-move", () =>
            {
                var actor = new Actor("player", ActorKind.Player, new Cell(2, 2), 10, 2, 0);
                foreach (var direction in new[] { Direction.Right, Direction.Up, Direction.Left, Direction.Down })
                {
                    var next = actor.Position + direction.Delta();
                    actor.MoveTo(next, direction);
                    if (actor.Position != next) return $"position {actor.Position} after moving {direction}";
                    if (actor.Facing != direction) return $"facing {actor.Facing} after moving {direction}";
                }
                return null;
            });
        }

private static void SnakeBodyTests()
        {
            Check("snake.body-follows-head", () =>
            {
                var body = new SnakeBody(new[]
                {
                    new Segment(new Cell(4, 5), Direction.Right, 8),
                    new Segment(new Cell(3, 5), Direction.Right, 8)
                });
                body.Move(new Cell(5, 5), new Cell(6, 5), Direction.Right);
                if (body.Segments[0].Position != new Cell(5, 5)) return $"seg0 at {body.Segments[0].Position}";
                if (body.Segments[1].Position != new Cell(4, 5)) return $"seg1 at {body.Segments[1].Position}";
                return body.Segments[0].Facing == Direction.Right ? null : "seg0 facing not updated";
            });

            Check("snake.body-overlap-allowed", () =>
            {
                var body = new SnakeBody(new[]
                {
                    new Segment(new Cell(4, 5), Direction.Right, 8),
                    new Segment(new Cell(3, 5), Direction.Right, 8)
                });
                body.Move(new Cell(5, 5), new Cell(6, 5), Direction.Right);
                body.Move(new Cell(6, 5), new Cell(5, 5), Direction.Left);
                return body.Segments[1].Position == new Cell(5, 5) ? null : "reverse turn did not overlap";
            });

            Check("snake.segment-damage-nearest", () =>
            {
                var body = new SnakeBody(new[]
                {
                    new Segment(new Cell(4, 5), Direction.Right, 8),
                    new Segment(new Cell(4, 5), Direction.Right, 8)
                });
                var applied = body.DamageAt(new Cell(4, 5), 3, area: false);
                if (applied != 3) return $"applied {applied}";
                if (body.Segments[0].Hp != 5) return $"nearest hp {body.Segments[0].Hp}";
                return body.Segments[1].Hp == 8 ? null : "second segment should be untouched";
            });

            Check("snake.segment-death-splices", () =>
            {
                var body = new SnakeBody(new[]
                {
                    new Segment(new Cell(4, 5), Direction.Right, 8),
                    new Segment(new Cell(3, 5), Direction.Right, 8),
                    new Segment(new Cell(2, 5), Direction.Right, 8)
                });
                body.DamageAt(new Cell(4, 5), 8, area: false);
                body.RemoveDead();
                if (body.Count != 2) return $"count {body.Count}";
                // 死亡的第 0 节留下的格子由后一节立即补上，序列整体前移一格。
                if (body.Segments[0].Position != new Cell(4, 5)) return $"seg0 at {body.Segments[0].Position}";
                return body.Segments[1].Position == new Cell(3, 5) ? null : "segments did not splice";
            });

            Check("body.compacts-immediately-on-death", () =>
            {
                // 3 节连续身体杀死中间一节：两节剩余身体必须当次补成连续两格，
                // 尾部空出的 (2,5) 不再保留，总长度 3 -> 2。
                var body = new SnakeBody(new[]
                {
                    new Segment(new Cell(4, 5), Direction.Right, 8),
                    new Segment(new Cell(3, 5), Direction.Left, 8),
                    new Segment(new Cell(2, 5), Direction.Left, 8)
                });
                body.DamageAt(new Cell(3, 5), 8, area: false);
                body.RemoveDead();
                if (body.Count != 2) return $"count {body.Count}, expected 2";
                if (body.Segments[0].Position != new Cell(4, 5))
                    return $"seg0 at {body.Segments[0].Position}, expected 4,5";
                if (body.Segments[1].Position != new Cell(3, 5))
                    return $"seg1 at {body.Segments[1].Position}, expected 3,5";
                var gap = Math.Abs(body.Segments[0].Position.X - body.Segments[1].Position.X) +
                          Math.Abs(body.Segments[0].Position.Y - body.Segments[1].Position.Y);
                if (gap != 1) return $"segments are {gap} cells apart (hole in the body)";
                foreach (var cell in body.OccupiedCells())
                    if (cell == new Cell(2, 5)) return "old tail cell is still occupied";
                return null;
            });

            Check("body.compaction-multiple-deaths", () =>
            {
                // 连续两节同时死亡：一次按旧位置数组重排，剩余 3 节仍连续，
                // 两件装备都掉在死亡前的原格子上，不能随着补位丢失。
                var body = new SnakeBody(new[]
                {
                    new Segment(new Cell(5, 5), Direction.Right, 8),
                    new Segment(new Cell(4, 5), Direction.Right, 8, "eq_a"),
                    new Segment(new Cell(3, 5), Direction.Right, 8, "eq_b"),
                    new Segment(new Cell(2, 5), Direction.Right, 8),
                    new Segment(new Cell(1, 5), Direction.Right, 8)
                });
                body.DamageAt(new Cell(4, 5), 8, area: true);
                body.DamageAt(new Cell(3, 5), 8, area: true);
                var drops = body.RemoveDead();

                if (body.Count != 3) return $"count {body.Count}, expected 3";
                var expected = new[] { new Cell(5, 5), new Cell(4, 5), new Cell(3, 5) };
                for (var i = 0; i < expected.Length; i++)
                    if (body.Segments[i].Position != expected[i])
                        return $"seg{i} at {body.Segments[i].Position}, expected {expected[i]}";
                for (var i = 1; i < body.Count; i++)
                {
                    var gap = Math.Abs(body.Segments[i].Position.X - body.Segments[i - 1].Position.X) +
                              Math.Abs(body.Segments[i].Position.Y - body.Segments[i - 1].Position.Y);
                    if (gap != 1) return $"seg{i - 1}->seg{i} is {gap} cells apart (hole in the body)";
                }

                if (drops.Count != 2) return $"drops {drops.Count}, expected 2";
                if (drops[0].EquipmentId != "eq_a" || drops[0].Position != new Cell(4, 5))
                    return $"drop0 {drops[0].EquipmentId}@{drops[0].Position}, expected eq_a@4,5";
                return drops[1].EquipmentId == "eq_b" && drops[1].Position == new Cell(3, 5)
                    ? null
                    : $"drop1 {drops[1].EquipmentId}@{drops[1].Position}, expected eq_b@3,5";
            });
        }

private static void BodyRegenTests()
        {
            Check("body.no-auto-regen", () =>
            {
                // 自动回血已移除：身体节受伤后走完一个完整结算阶段，HP 不得自己涨回去。
                var body = new SnakeBody(new[] { new Segment(new Cell(3, 2), Direction.Left, 8) });
                var run = SkirmishRun(new Cell(2, 2), new Cell(7, 5), playerHp: 10, enemyHp: 5,
                    playerDefense: 1, body: body, combat: new CombatConfig());
                body.DamageAt(new Cell(3, 2), 3, area: false);
                var before = body.Segments[0].Hp;

                new TurnEngine(run).Wait(); // 玩家 → 怪物 → 环境 → 结算，完整一轮

                if (run.Turn != 1) return $"turn {run.Turn}, expected 1";
                return Math.Abs(body.Segments[0].Hp - before) < 0.001f
                    ? null
                    : $"segment hp {before} -> {body.Segments[0].Hp} after one settlement";
            });

            Check("body.regen-only-by-effect", () =>
            {
                // 规则层不能重新长出自动回血字段；连续多回合 HP 不涨（只有显式道具效果才能回血）。
                foreach (var field in typeof(CombatConfig).GetFields(BindingFlags.Public | BindingFlags.Instance))
                    if (field.Name.IndexOf("regen", StringComparison.OrdinalIgnoreCase) >= 0)
                        return $"CombatConfig still exposes field '{field.Name}'";
                foreach (var property in typeof(CombatConfig).GetProperties(BindingFlags.Public | BindingFlags.Instance))
                    if (property.Name.IndexOf("regen", StringComparison.OrdinalIgnoreCase) >= 0)
                        return $"CombatConfig still exposes property '{property.Name}'";

                var body = new SnakeBody(new[] { new Segment(new Cell(3, 2), Direction.Left, 8) });
                var run = SkirmishRun(new Cell(2, 2), new Cell(7, 5), playerHp: 10, enemyHp: 5,
                    playerDefense: 1, body: body, combat: new CombatConfig());
                body.DamageAt(new Cell(3, 2), 3, area: false);
                var before = body.Segments[0].Hp;

                var engine = new TurnEngine(run);
                for (var turn = 0; turn < 3; turn++) engine.Wait();

                return Math.Abs(body.Segments[0].Hp - before) < 0.001f
                    ? null
                    : $"segment hp {before} -> {body.Segments[0].Hp} after 3 turns";
            });
        }

private static RunState WeaponRun(Cell playerCell, Cell[] enemyCells, WeaponDef weapon)
        {
            var board = new Board(8, 6);
            var player = new Actor("player", ActorKind.Player, playerCell, 10, 2, 0, null, Direction.Right);
            var enemies = new List<Actor>();
            for (var i = 0; i < enemyCells.Length; i++)
                enemies.Add(new Actor($"enemy_{i}", ActorKind.Enemy, enemyCells[i], 6, 1, 0));
            return new RunState(board, player, enemies, 1, new CombatConfig(), new WeaponState(weapon));
        }

private static WeaponDef TestBow(int pierce = 0)
        {
            return new WeaponDef
            {
                Id = "test_bow",
                NameKey = "weapon.bow",
                Kind = WeaponKind.Ranged,
                Damage = 2,
                Cooldown = 1,
                Range = 6,
                Pierce = pierce,
                BulletCount = 1
            };
        }

private static void WeaponTests()
        {
            Check("weapon.database-loads", () =>
            {
                var database = WeaponDatabase.LoadFromFile(
                    Path.Combine(_contentRootForTests, "data", "weapons.json"), out var error);
                if (database == null) return error;
                if (!database.TryGet("wp_bow", out var bow)) return "wp_bow missing";
                if (bow.Kind != WeaponKind.Ranged) return "wp_bow is not ranged";
                if (bow.Range != 6) return $"range {bow.Range}";
                return bow.Damage == 2 ? null : $"damage {bow.Damage}";
            });

            Check("weapon.cooldown-cycle", () =>
            {
                var state = new WeaponState(TestBow());
                if (!state.Ready) return "weapon starts on cooldown";
                state.Consume();
                if (state.Ready) return "consume did not start cooldown";
                state.Tick();
                return state.Ready ? null : "cooldown 1 did not expire after one tick";
            });

            Check("bullet.hits-and-pierces", () =>
            {
                var run = WeaponRun(new Cell(2, 2), new[] { new Cell(2, 1), new Cell(2, 0) }, TestBow(pierce: 1));
                var hits = BulletResolver.Fire(run, new Cell(2, 2), Direction.Down, TestBow(pierce: 1));
                if (hits != 2) return $"hits {hits}";
                if (run.Enemies[0].Hp != 4 || run.Enemies[1].Hp != 4)
                    return $"hp {run.Enemies[0].Hp}/{run.Enemies[1].Hp}";
                return null;
            });

            Check("bullet.stops-at-wall", () =>
            {
                var run = WeaponRun(new Cell(2, 2), new[] { new Cell(2, 0) }, TestBow(pierce: 1));
                run.Board.SetWall(new Cell(2, 1), true);
                var hits = BulletResolver.Fire(run, new Cell(2, 2), Direction.Down, TestBow(pierce: 1));
                if (hits != 0) return $"hits {hits}";
                return run.Enemies[0].Hp == 6 ? null : "enemy behind a wall was damaged";
            });

            Check("turn.fires-from-head-sides", () =>
            {
                var run = WeaponRun(new Cell(2, 2), new[] { new Cell(3, 0) }, TestBow(pierce: 0));
                var result = new TurnEngine(run).Move(Direction.Right);
                if (result.ShotsFired == 0) return "weapon did not fire";
                return run.Enemies[0].Hp == 4 ? null : $"enemy hp {run.Enemies[0].Hp} head={run.Player.Position} facing={run.Player.Facing} enemy={run.Enemies[0].Position} shots={result.ShotsFired}";
            });

            Check("turn.no-enemies-no-fire", () =>
            {
                var run = WeaponRun(new Cell(2, 2), new Cell[0], TestBow(pierce: 0));
                var result = new TurnEngine(run).Move(Direction.Right);
                return result.ShotsFired == 0 ? null : $"fired {result.ShotsFired} shots with no enemies";
            });

            Check("bullet.laser-hits-everyone-in-line", () =>
            {
                var weapon = TestBow();
                weapon.Bullet = BulletType.Laser;
                weapon.Damage = 1;
                var run = WeaponRun(new Cell(2, 2), new[] { new Cell(2, 3), new Cell(2, 4), new Cell(2, 5) }, weapon);
                var hits = BulletResolver.FireVector(run, new Cell(2, 2), 90, weapon);
                if (hits != 3) return $"hits {hits}";
                foreach (var enemy in run.Enemies)
                    if (enemy.Hp != 5) return $"enemy hp {enemy.Hp}";
                return null;
            });

            Check("bullet.chain-jumps-to-neighbour", () =>
            {
                var weapon = TestBow();
                weapon.Bullet = BulletType.Chain;
                weapon.ChainCount = 2;
                weapon.ChainRadius = 2;
                weapon.Damage = 1;
                var run = WeaponRun(new Cell(2, 2), new[] { new Cell(2, 3), new Cell(3, 3) }, weapon);
                var hits = BulletResolver.FireVector(run, new Cell(2, 2), 90, weapon);
                if (hits != 2) return $"hits {hits}";
                return run.Enemies[0].Hp == 5 && run.Enemies[1].Hp == 5 ? null : "chain did not damage both";
            });

            Check("weapon.spread-fires-a-fan", () =>
            {
                var weapon = TestBow();
                weapon.Pattern = FirePattern.Spread;
                weapon.BulletCount = 3;
                var run = WeaponRun(new Cell(2, 2), new[] { new Cell(2, 5) }, weapon);
                var result = new TurnEngine(run).Move(Direction.Right);
                return result.ShotsFired == 6 ? null : $"shots {result.ShotsFired}";
            });

            Check("weapon.radial-ignores-facing", () =>
            {
                var weapon = TestBow();
                weapon.Pattern = FirePattern.Radial;
                weapon.BulletCount = 4;
                var run = WeaponRun(new Cell(2, 2), new[] { new Cell(2, 5) }, weapon);
                var result = new TurnEngine(run).Move(Direction.Left);
                return result.ShotsFired == 4 ? null : $"shots {result.ShotsFired}";
            });
        }

private static RunState EnemyRun(Cell playerCell, Cell enemyCell, SnakeBody body = null, int playerDefense = 0)
        {
            var board = new Board(8, 6);
            var player = new Actor("player", ActorKind.Player, playerCell, 10, 2, playerDefense, body, Direction.Right);
            var enemy = new Actor("enemy", ActorKind.Enemy, enemyCell, 6, 2, 0);
            enemy.Weapon = new WeaponState(new WeaponDef
            {
                Id = "enemy_bow",
                NameKey = "weapon.bow",
                Kind = WeaponKind.Ranged,
                Damage = 3,
                Cooldown = 1,
                Range = 6
            });
            return new RunState(board, player, new[] { enemy }, 1, new CombatConfig(), null);
        }

private static void EnemyTests()
        {
            Check("enemy.charge-one-telegraph-turn", () =>
            {
                var run = SkirmishRun(new Cell(2, 2), new Cell(3, 2), playerHp: 10, enemyHp: 20, enemyAttack: 3);
                var enemy = run.Enemies[0];
                enemy.Recovery = 2;
                var engine = new TurnEngine(run);

                // 第一个环境阶段只起手蓄力：显示预警、不移动、不伤害。
                var warning = engine.Wait();
                if (warning.DamageToPlayer != 0) return $"warning phase dealt {warning.DamageToPlayer} damage";
                if (run.Player.Hp != 10) return $"player hp {run.Player.Hp} during the warning phase";
                if (!enemy.IsCharging || enemy.ChargeRemaining != 1)
                    return $"charge {enemy.ChargeRemaining} after the warning phase";
                if (enemy.Intent != EnemyIntent.Charge) return $"intent {enemy.Intent} during the warning phase";
                if (enemy.Position != new Cell(3, 2)) return $"charging enemy moved to {enemy.Position}";

                // 下一个环境阶段就出手；出手后进入后摇，不再当场续蓄力。
                var hit = engine.Wait();
                if (run.Player.Hp != 7) return $"player hp {run.Player.Hp} after the hit, expected 7";
                if (hit.DamageToPlayer != 3) return $"damage accumulator {hit.DamageToPlayer}, expected 3";
                if (enemy.IsCharging || enemy.Intent != EnemyIntent.Recover)
                    return $"not recovering after the hit: {enemy.ChargeRemaining}/{enemy.Intent}";
                if (enemy.RecoverTurns != 2) return $"recover turns {enemy.RecoverTurns}, expected 2";
                return enemy.TelegraphDirection == null
                    ? null
                    : $"telegraph {enemy.TelegraphDirection?.ToString() ?? "null"} after the hit";
            });

            Check("enemy.no-charge-after-moving-into-range", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                if (!content.Units.TryGet("unit_sword", out var unit) || unit.Behavior == null)
                    return "unit_sword behavior missing";

                // 敌人离玩家两格：这一步走进贴身范围，但本环境阶段不蓄力；
                // 下一个阶段站着不动，才起手蓄力。
                var run = SkirmishRun(new Cell(2, 2), new Cell(4, 2), playerHp: 10, enemyHp: 20, enemyAttack: 3);
                var enemy = run.Enemies[0];
                enemy.Behavior = unit.Behavior;
                enemy.MoveSpeed = 1.0;
                enemy.Recovery = unit.Recovery;
                var engine = new TurnEngine(run);

                var moved = engine.Wait();
                if (enemy.Position != new Cell(3, 2)) return $"enemy at {enemy.Position}, expected 3,2";
                if (moved.DamageToPlayer != 0) return $"move phase dealt {moved.DamageToPlayer} damage";
                if (enemy.IsCharging || enemy.ChargeRemaining != 0)
                    return $"charged on the move turn: {enemy.ChargeRemaining}";
                if (enemy.Intent != EnemyIntent.Move) return $"intent {enemy.Intent} after moving";
                if (enemy.TelegraphDirection != null)
                    return $"telegraph {enemy.TelegraphDirection} on the move turn";

                engine.Wait();
                if (!enemy.IsCharging || enemy.ChargeRemaining != 1)                    return $"charge {enemy.ChargeRemaining} after standing still";
                if (enemy.Intent != EnemyIntent.Charge) return $"intent {enemy.Intent} after standing still";
                if (enemy.TelegraphDirection != Direction.Left)
                    return $"telegraph {enemy.TelegraphDirection?.ToString() ?? "null"} after standing still";

                engine.Wait();
                return run.Player.Hp == 7 ? null : $"player hp {run.Player.Hp} on the next phase, expected 7";
            });

            Check("enemy.bullet-moves-one-cell-per-turn", () =>
            {
                var run = EnemyRun(new Cell(2, 2), new Cell(6, 2));
                var engine = new TurnEngine(run);
                engine.Move(Direction.Right); // 起手蓄力
                engine.Move(Direction.Left);  // 出手，子弹落在敌人前一格
                var bullet = run.EnemyBullets[0];
                if (bullet.Position != new Cell(5, 2)) return $"bullet at {bullet.Position} after firing";

                engine.Move(Direction.Right);
                return bullet.Position == new Cell(4, 2) ? null : $"bullet at {bullet.Position} after one turn";
            });

            Check("enemy.body-absorbs-bullet", () =>
            {
                // 玩家防御 1，子弹伤害 3：敌弹不减防御，身体节应吃满 3 点。
                var body = new SnakeBody(new[] { new Segment(new Cell(3, 2), Direction.Left, 8) });
                var run = EnemyRun(new Cell(2, 2), new Cell(6, 2), body, playerDefense: 1);
                run.EnemyBullets.Add(new EnemyBullet(new Cell(4, 2), Direction.Left, 3, 5));
                new TurnEngine(run).AdvanceEnemyBullets();
                if (run.Player.Hp != 10) return $"head took damage (hp {run.Player.Hp})";
                return Math.Abs(body.Segments[0].Hp - 5f) < 0.001f
                    ? null
                    : $"segment hp {body.Segments[0].Hp}, expected 5 (bullet must ignore defense)";
            });

            Check("enemy.head-takes-bullet-without-body", () =>
            {
                var run = EnemyRun(new Cell(2, 2), new Cell(6, 2));
                run.EnemyBullets.Add(new EnemyBullet(new Cell(3, 2), Direction.Left, 3, 5));
                new TurnEngine(run).AdvanceEnemyBullets();
                return run.Player.Hp == 7 ? null : $"head hp {run.Player.Hp}";
            });

            Check("enemy.body-takes-full-attack", () =>
            {
                // 身体节在 (3,2)，敌人 (4,2) 只贴身体、够不到蛇头 (2,2)。
                // 玩家防御 1、敌人攻击 2：身体节没有防御，这一击应掉 2 血而不是 1。
                var body = new SnakeBody(new[] { new Segment(new Cell(3, 2), Direction.Left, 8) });
                var run = SkirmishRun(new Cell(2, 2), new Cell(4, 2), playerHp: 10, enemyHp: 5,
                    enemyAttack: 2, playerDefense: 1, body: body);
                var engine = new TurnEngine(run);

                engine.Wait();            // 第一个环境阶段：起手蓄力
                var hit = engine.Wait();  // 第二个环境阶段：出手打身体节

                if (hit.DamageToPlayer != 2) return $"body damage {hit.DamageToPlayer}, expected 2";
                if (run.Player.Hp != 10) return $"head took damage (hp {run.Player.Hp})";
                return Math.Abs(body.Segments[0].Hp - 6f) < 0.001f
                    ? null
                    : $"segment hp {body.Segments[0].Hp}, expected 6";
            });

            Check("enemy.head-still-uses-defense", () =>
            {
                // 同样的数值打蛇头：仍按玩家防御减免，2 - 1 = 1。
                var run = SkirmishRun(new Cell(2, 2), new Cell(3, 2), playerHp: 10, enemyHp: 5,
                    enemyAttack: 2, playerDefense: 1);
                var engine = new TurnEngine(run);

                engine.Wait();            // 起手蓄力
                var hit = engine.Wait();  // 出手打蛇头

                if (hit.DamageToPlayer != 1) return $"head damage {hit.DamageToPlayer}, expected 1";
                return run.Player.Hp == 9 ? null : $"head hp {run.Player.Hp}, expected 9";
            });

            Check("player.body-dies-after-eight-damage", () =>
            {
                // 身体节 8 血、无回血的测试局：玩家防御 1，敌人每次打身体 2 点，
                // 累计 4 次（8 点）后该节必须死亡，并走正式的 RemoveDead 路径移除。
                var body = new SnakeBody(new[] { new Segment(new Cell(3, 2), Direction.Left, 8) });
                var run = SkirmishRun(new Cell(2, 2), new Cell(4, 2), playerHp: 10, enemyHp: 5,
                    enemyAttack: 2, playerDefense: 1, body: body);
                var engine = new TurnEngine(run);

                for (var hit = 1; hit <= 4; hit++)
                {
                    engine.Wait(); // 起手
                    engine.Wait(); // 出手
                    if (hit < 4)
                    {
                        var expected = 8f - 2f * hit;
                        if (body.Count != 1) return $"segment removed after {hit * 2} damage";
                        if (Math.Abs(body.Segments[0].Hp - expected) > 0.001f)
                            return $"segment hp {body.Segments[0].Hp} after {hit * 2} damage, expected {expected}";
                    }
                }

                return body.Count == 0
                    ? null
                    : $"segment still present (hp {body.Segments[0].Hp}) after 8 damage";
            });
        }

private static RunState SkirmishRun(Cell playerCell, Cell enemyCell, int playerHp = 10,
            int enemyHp = 5, int playerAttack = 2, int enemyAttack = 1, IEnumerable<Cell> walls = null,
            int playerDefense = 0, SnakeBody body = null, CombatConfig combat = null)
        {
            var config = SmallConfig();
            var board = new Board(config.Columns, config.Rows);
            if (walls != null)
                foreach (var wall in walls) board.SetWall(wall, true);
            var player = new Actor("player", ActorKind.Player, playerCell, playerHp, playerAttack, playerDefense, body);
            var enemy = new Actor("enemy", ActorKind.Enemy, enemyCell, enemyHp, enemyAttack, 0);
            enemy.Weapon = new WeaponState(new WeaponDef
            {
                Id = "enemy_melee", NameKey = "weapon.sword", Kind = WeaponKind.Melee,
                Damage = 1, Cooldown = 0, Range = 1
            });
            return new RunState(board, player, new[] { enemy }, 1, combat);
        }

private static void CombatTests()
        {
            Check("combat.player-acts-then-enemy", () =>
            {
                var run = SkirmishRun(new Cell(2, 2), new Cell(6, 2), playerHp: 10);
                var engine = new TurnEngine(run);
                var result = engine.Move(Direction.Right);
                if (!result.Moved) return "player did not move";
                if (run.Player.Position != new Cell(3, 2)) return $"player at {run.Player.Position}";
                if (run.Enemies[0].Position != new Cell(5, 2)) return $"enemy at {run.Enemies[0].Position}";
                return run.Turn == 1 ? null : $"turn {run.Turn}";
            });

            Check("combat.enemy-avoids-wall", () =>
            {
                var run = SkirmishRun(new Cell(2, 2), new Cell(5, 2), playerHp: 10,
                    walls: new[] { new Cell(4, 2) });
                var engine = new TurnEngine(run);
                engine.Move(Direction.Right);
                var enemy = run.Enemies[0];
                if (run.Board.IsWall(enemy.Position)) return "enemy stepped into a wall";
                return enemy.Position == run.Player.Position ? "enemy overlapped the player" : null;
            });

            Check("combat.bump-attacks-instead-of-moving", () =>
            {
                var run = SkirmishRun(new Cell(2, 2), new Cell(3, 2), playerHp: 10, enemyHp: 5);
                var result = new TurnEngine(run).Move(Direction.Right);
                if (!result.Attacked) return "bump did not attack";
                if (result.Moved) return "bump moved the player";
                if (run.Player.Position != new Cell(2, 2)) return "player left its cell";
                if (result.DamageToEnemy != 2) return $"damage {result.DamageToEnemy}, expected 2";
                if (run.Enemies[0].Hp != 3) return $"enemy hp {run.Enemies[0].Hp}";
                return null;
            });

            Check("player.facing-turns-on-wall-bump", () =>
            {
                // 蛇头朝右，上方是墙：按上撞墙只转头，不扣行动点、不推进回合。
                var run = SkirmishRun(new Cell(2, 2), new Cell(6, 5), playerHp: 10,
                    walls: new[] { new Cell(2, 3) });
                var actionsBefore = run.ActionsLeft;
                var turnBefore = run.Turn;

                var result = new TurnEngine(run).Move(Direction.Up);

                if (run.Player.Facing != Direction.Up)
                    return $"facing {run.Player.Facing}, expected Up after a wall bump";
                if (result.Moved || result.Attacked) return "wall bump reported an action";
                if (run.ActionsLeft != actionsBefore)
                    return $"actions {run.ActionsLeft}, expected unchanged {actionsBefore}";
                return run.Turn == turnBefore ? null : $"turn {run.Turn}, expected unchanged {turnBefore}";
            });

            Check("player.facing-turns-on-attack", () =>
            {
                // 敌人站在蛇头下方、蛇头朝右：按下攻击要转头向下，并照常结算伤害。
                var run = SkirmishRun(new Cell(2, 2), new Cell(2, 1), playerHp: 10, enemyHp: 5);
                if (run.Player.Facing != Direction.Right) return $"initial facing {run.Player.Facing}";

                var result = new TurnEngine(run).Move(Direction.Down);

                if (!result.Attacked) return "bump did not attack";
                if (run.Player.Facing != Direction.Down)
                    return $"facing {run.Player.Facing}, expected Down after attacking";
                return run.Enemies[0].Hp == 3 ? null : $"enemy hp {run.Enemies[0].Hp}, expected 3";
            });

            Check("combat.death-only-once", () =>
            {
                var run = SkirmishRun(new Cell(2, 2), new Cell(3, 2), playerHp: 1, enemyHp: 10, enemyAttack: 5);
                var engine = new TurnEngine(run);
                engine.Move(Direction.Right); // 玩家攻击；敌人开始蓄力
                var second = engine.Move(Direction.Right); // 下一个环境阶段敌人出手并击杀玩家
                if (second.Status != RunStatus.Dead) return $"status {second.Status}, expected Dead";
                if (run.Turn != 2) return $"turn {run.Turn}";
                var third = engine.Move(Direction.Left);
                if (third.Moved || third.Attacked) return "a dead run accepted another action";
                return run.Turn == 2 ? null : "turn advanced after death";
            });

            Check("combat.level-deterministic", () =>
            {
                var config = SmallConfig();
                var a = SkirmishLevel.Create(config, 5);
                var b = SkirmishLevel.Create(config, 5);
                if (BoardSignature(a.Board) != BoardSignature(b.Board)) return "boards differ";
                if (a.Player.Position != b.Player.Position) return "player spawn differs";
                return a.Enemies[0].Position == b.Enemies[0].Position ? null : "enemy spawn differs";
            });

            Check("combat.multi-enemy-both-act", () =>
            {
                var run = MultiEnemyRun(new Cell(2, 2), new[] { new Cell(6, 2), new Cell(6, 4) });
                new TurnEngine(run).Move(Direction.Right);
                if (run.Enemies[0].Position != new Cell(5, 2)) return $"first enemy at {run.Enemies[0].Position}";
                if (run.Enemies[1].Position == new Cell(6, 4)) return "second enemy did not act";
                return run.Turn == 1 ? null : $"turn {run.Turn}";
            });

            Check("combat.enemy-detours-around-wall", () =>
            {
                var board = MazeBoard();
                var player = new Actor("player", ActorKind.Player, new Cell(2, 3), 10, 2, 0);
                var enemy = new Actor("enemy", ActorKind.Enemy, new Cell(6, 3), 5, 1, 0);
                var run = new RunState(board, player, new[] { enemy }, 1);
                var before = enemy.Position;
                new TurnEngine(run).Move(Direction.Right);
                if (enemy.Position == before) return "enemy stayed in front of the wall";
                return board.IsWall(enemy.Position) ? "enemy is inside a wall" : null;
            });
        }

        private static void WaitTests()
        {
            Check("turn.wait-keeps-player-and-runs-environment", () =>
            {
                // 香蕉回合带 2 个行动点：等待必须一次清空，环境阶段后重置回 2。
                var run = SkirmishRun(new Cell(2, 2), new Cell(6, 2), playerHp: 10, enemyHp: 5);
                run.GrantExtraActions(2);
                run.BeginTurn();
                var enemy = run.Enemies[0];
                var before = enemy.Position;

                var result = new TurnEngine(run).Wait();

                if (result.Moved || result.Attacked) return "wait reported a player action";
                if (run.Player.Position != new Cell(2, 2)) return $"player moved to {run.Player.Position}";
                if (run.Turn != 1) return $"turn {run.Turn}, expected 1";
                if (run.ActionsLeft != 2) return $"actions {run.ActionsLeft}, expected 2 after turn reset";
                if (enemy.Position == before) return "enemy did not act during the environment phase";
                return enemy.Intent == EnemyIntent.Move ? null : $"enemy intent {enemy.Intent}, expected Move";
            });

            Check("turn.wait-fires-player-weapon", () =>
            {
                // 敌人与蛇头同列：等待时武器照常开火，冷却被消耗、子弹命中扣血。
                var bow = TestBow();
                bow.Cooldown = 2;
                var run = WeaponRun(new Cell(2, 2), new[] { new Cell(2, 0) }, bow);
                var enemy = run.Enemies[0];
                var result = new TurnEngine(run).Wait();

                if (result.ShotsFired == 0) return "weapon did not fire while waiting";
                if (enemy.Hp != 4) return $"enemy hp {enemy.Hp}, expected 4";
                return run.PlayerWeapon.CooldownRemaining == 1
                    ? null
                    : $"cooldown {run.PlayerWeapon.CooldownRemaining}, expected 1";
            });
        }

private static void RngTests()
        {
            Check("rng.same-seed-same-sequence", () =>
            {
                var a = new RandomSource(1337);
                var b = new RandomSource(1337);
                for (var i = 0; i < 100; i++)
                    if (a.NextUInt() != b.NextUInt()) return $"differs at draw {i}";
                return null;
            });

            Check("rng.different-seed-differs", () =>
            {
                var a = new RandomSource(1);
                var b = new RandomSource(2);
                var same = 0;
                for (var i = 0; i < 20; i++) if (a.NextUInt() == b.NextUInt()) same++;
                return same == 20 ? "two seeds produced identical streams" : null;
            });
        }
    }
}

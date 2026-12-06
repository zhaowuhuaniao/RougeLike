using System;
using System.Collections.Generic;
using System.IO;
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
    {private static void LevelDataTests()
        {
            Check("levels.load-ten-unique", () =>
            {
                var table = LevelTable.Load(File.ReadAllText(Path.Combine(_contentRootForTests, "data", "levels.json")), out var error);
                if (table == null) return error;
                // 编排关卡仍是 10 张（A1..A5、B1..B5）；开局房间是不进章节顺序的额外关卡。
                if (table.Count != 11) return $"loaded {table.Count} levels";
                var ids = new HashSet<string>();
                foreach (var level in table.All)
                    if (!ids.Add(level.Id)) return $"duplicate '{level.Id}'";
                if (!ids.Contains("room.start")) return "room.start level is missing";
                if (table.TryGet("room.start", out var room))
                {
                    if (room.Chapter != "room") return $"room.start chapter is '{room.Chapter}'";
                    if (!room.HasPortal) return "room.start has no portal";
                    if (room.Enemies.Count != 0) return $"room.start has {room.Enemies.Count} enemies";
                    if (room.Items.Count != 0) return $"room.start has {room.Items.Count} items";
                    if (room.WeaponPickups.Count != 2)
                        return $"room.start has {room.WeaponPickups.Count} weapon pickups, expected 2";
                }
                return null;
            });

            Check("levels.boss-units", () =>
            {
                var table = LevelTable.Load(File.ReadAllText(Path.Combine(_contentRootForTests, "data", "levels.json")), out var error);
                if (table == null) return error;
                foreach (var id in new[] { "A5", "B5" })
                {
                    if (!table.TryGet(id, out var boss) || boss.Enemies.Count == 0 || string.IsNullOrEmpty(boss.Enemies[0].UnitId))
                        return $"{id} has no boss unit";
                }
                return null;
            });

            Check("chapters.chain", () =>
            {
                var table = ChapterTable.Load(File.ReadAllText(Path.Combine(_contentRootForTests, "data", "chapters.json")), out var error);
                if (table == null) return error;
                if (!table.TryGet("A", out var a)) return "chapter A missing";
                if (a.Next.Count != 1 || a.Next[0] != "B") return "A.next should be [B]";
                if (!table.TryGet("B", out var b)) return "chapter B missing";
                if (!b.IsFinal) return "B should be final";
                return b.EndingKey == "ending.b" ? null : $"ending key {b.EndingKey}";
            });

            Check("level.builds-runnable-run", () =>
            {
                var bundle = ContentBundle.Load(_contentRootForTests, out var error);
                if (bundle == null) return error;
                if (!bundle.Levels.TryGet("A1", out var level)) return "A1 missing";
                var run = LevelBuilder.Create(level, bundle.Config, bundle.Weapons, 42);
                if (run.Player.Position != new Cell(2, 4)) return $"player at {run.Player.Position}";
                if (run.Enemies.Count != 1) return $"enemies {run.Enemies.Count}";
                if (!run.Board.IsWall(new Cell(4, 2))) return "authored wall missing";
                return run.PlayerWeapon != null ? null : "player weapon was not equipped";
            });

            Check("levels.duplicate-id-detected", () =>
            {
                const string json = "{\"levels\":[{\"id\":\"X1\",\"chapter\":\"X\",\"rows\":[\"###\",\"#.#\",\"###\"],\"player\":{\"x\":1,\"y\":1},\"enemies\":[]},{\"id\":\"X1\",\"chapter\":\"X\",\"rows\":[\"###\",\"#.#\",\"###\"],\"player\":{\"x\":1,\"y\":1},\"enemies\":[]}]}";
                var table = LevelTable.Load(json, out var error);
                return table == null && error != null && error.Contains("duplicate")
                    ? null
                    : "duplicate level ids were accepted";
            });
        }

private static void TravelAndPickupTests()
        {
            Check("bullet.player-bullet-travels-ten-cells", () =>
            {
                var board = new Board(16, 9);
                var player = new Actor("player", ActorKind.Player, new Cell(1, 3), 10, 2, 0, null, Direction.Up);
                var enemy = new Actor("enemy", ActorKind.Enemy, new Cell(14, 4), 6, 0, 0);
                var weapon = new WeaponDef
                {
                    Id = "travel_bow", NameKey = "weapon.bow", Kind = WeaponKind.Ranged,
                    Damage = 2, Cooldown = 5, Range = 20, PlayerCellsPerTurn = 10
                };
                var run = new RunState(board, player, new[] { enemy }, 1, new CombatConfig(), new WeaponState(weapon));
                var engine = new TurnEngine(run);

                engine.Move(Direction.Up);
                if (enemy.Hp != 6) return $"hp after turn 1 was {enemy.Hp} (bullet should still be flying)";
                engine.Move(Direction.Down);
                return enemy.Hp == 4 ? null : $"hp after turn 2 was {enemy.Hp}";
            });

            Check("equipment.pickup-on-head-step", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                var board = new Board(8, 6);
                var segment = new Segment(new Cell(1, 2), Direction.Right, 8);
                var player = new Actor("player", ActorKind.Player, new Cell(2, 2), 10, 2, 0,
                    new SnakeBody(new[] { segment }), Direction.Right);
                var run = new RunState(board, player, new Actor[0], 1, new CombatConfig(), null)
                {
                    Equipment = content.Equipment
                };
                run.Drops.Add(new DroppedItem("eq_spikes", new Cell(3, 2)));

                new TurnEngine(run).Move(Direction.Right);
                if (run.Drops.Count != 0) return "drop was not consumed";
                if (segment.EquipmentId != "eq_spikes") return "segment slot was not filled";
                return player.BonusAttack == 1 ? null : $"bonus attack {player.BonusAttack}";
            });

            Check("equipment.segment-death-drops-to-floor", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                var board = new Board(8, 6);
                var segment = new Segment(new Cell(3, 2), Direction.Right, 8, "eq_spikes");
                var player = new Actor("player", ActorKind.Player, new Cell(2, 2), 10, 2, 0,
                    new SnakeBody(new[] { segment }), Direction.Right);
                var run = new RunState(board, player, new Actor[0], 1, new CombatConfig(), null)
                {
                    Equipment = content.Equipment
                };
                run.EnemyBullets.Add(new EnemyBullet(new Cell(4, 2), Direction.Left, 8, 5));
                new TurnEngine(run).AdvanceEnemyBullets();

                if (player.Body.Count != 0) return $"body count {player.Body.Count}";
                if (run.Drops.Count != 1) return $"drops {run.Drops.Count}";
                return run.Drops[0].EquipmentId == "eq_spikes" && run.Drops[0].Position == new Cell(3, 2)
                    ? null
                    : "drop has wrong id or cell";
            });
        }

private static RunState ItemsRun(ContentBundle content, Cell playerCell, Cell pickupCell, string itemId, int hp = 26, int damage = 0)
        {
            var board = new Board(8, 6);
            var player = new Actor("player", ActorKind.Player, playerCell, hp, 2, 0, null, Direction.Right);
            if (damage > 0) player.TakeDamage(damage);
            var enemy = new Actor("enemy", ActorKind.Enemy, new Cell(7, 5), 6, 0, 0);
            var run = new RunState(board, player, new[] { enemy }, 1, new CombatConfig(), null)
            {
                Items = content.Items
            };
            run.Pickups.Add(new Pickup(itemId, pickupCell));
            run.BeginTurn();
            return run;
        }

private static void ItemTests()
        {
            Check("items.database-loads", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                if (!content.Items.TryGet("item.apple", out var apple)) return "apple missing";
                if (apple.Kind != ItemKind.Heal || apple.Amount != 5) return "apple is not heal 5";
                if (!content.Items.TryGet("item.banana", out var banana)) return "banana missing";
                if (banana.Kind != ItemKind.ExtraAction || banana.DurationTurns != 5) return "banana is not 5 turns";
                if (!content.Items.TryGet("item.strawberry", out var strawberry)) return "strawberry missing";
                if (strawberry.Kind != ItemKind.GrowBody || strawberry.Amount != 1)
                    return "strawberry is not grow 1";
                if (!content.Items.TryGet("item.favicon", out var favicon)) return "favicon missing";
                if (favicon.Kind != ItemKind.Attack || favicon.Amount != 3)
                    return "favicon is not attack 3";
                return favicon.IconKey == "sprites.item_favicon"
                    ? null
                    : $"favicon iconKey '{favicon.IconKey}'";
            });

            Check("pickup.apple-heals-five", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                var run = ItemsRun(content, new Cell(2, 2), new Cell(3, 2), "item.apple", damage: 6);
                new TurnEngine(run).Move(Direction.Right);
                if (run.Player.Hp != 25) return $"hp {run.Player.Hp}";
                return run.Pickups.Count == 0 ? null : "pickup stayed on the floor";
            });

            Check("pickup.banana-grants-two-actions", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                var run = ItemsRun(content, new Cell(2, 2), new Cell(3, 2), "item.banana");
                var engine = new TurnEngine(run);

                engine.Move(Direction.Right);
                if (run.ActionsLeft != 2) return $"actions after pickup {run.ActionsLeft}";
                var turn = run.Turn;

                engine.Move(Direction.Up);
                if (run.Turn != turn) return "turn advanced after the first action";
                if (run.ActionsLeft != 1) return $"actions after first move {run.ActionsLeft}";

                engine.Move(Direction.Down);
                return run.Turn == turn + 1 ? null : "turn did not advance after the second action";
            });

            Check("item.strawberry-grows-body", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                var combat = new CombatConfig();
                var board = new Board(8, 6);
                var body = new SnakeBody(new[]
                {
                    new Segment(new Cell(1, 2), Direction.Right, combat.SegmentHp),
                    new Segment(new Cell(0, 2), Direction.Right, combat.SegmentHp)
                });
                var player = new Actor("player", ActorKind.Player, new Cell(2, 2), 26, 2, 0, body, Direction.Right);
                var run = new RunState(board, player, new Actor[0], 1, combat, null)
                {
                    Items = content.Items
                };
                run.Pickups.Add(new Pickup("item.strawberry", new Cell(3, 2)));
                run.BeginTurn();

                var countBefore = body.Count;
                new TurnEngine(run).Move(Direction.Right);

                if (body.Count != countBefore + 1) return $"body count {body.Count}, expected {countBefore + 1}";
                if (run.Pickups.Count != 0) return "strawberry stayed on the floor";
                // 吃到草莓时身体已经跟随头走了一格，新节的「原尾部」是变长前的最后一节。
                var grown = body.Segments[body.Count - 1];
                var oldTail = body.Segments[body.Count - 2];
                if (grown.Position != oldTail.Position) return $"new segment at {grown.Position}, old tail at {oldTail.Position}";
                if (grown.Facing != oldTail.Facing) return $"new segment facing {grown.Facing}, old tail facing {oldTail.Facing}";
                if (Math.Abs(grown.MaxHp - combat.SegmentHp) > 0.001f) return $"max hp {grown.MaxHp}, expected {combat.SegmentHp}";
                return Math.Abs(grown.Hp - combat.SegmentHp) < 0.001f ? null : $"hp {grown.Hp}, expected {combat.SegmentHp}";
            });

            Check("banana-expires-after-five-turns", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                var run = ItemsRun(content, new Cell(2, 2), new Cell(3, 2), "item.banana");
                var engine = new TurnEngine(run);
                engine.Move(Direction.Right);

                for (var turn = 0; turn < 5; turn++)
                {
                    if (run.ActionsLeft != 2) return $"turn {turn} had {run.ActionsLeft} actions";
                    engine.Move(Direction.Up);
                    engine.Move(Direction.Down);
                }

                if (run.ExtraActionTurns != 0) return $"buff left {run.ExtraActionTurns}";
                return run.ActionsLeft == 1 ? null : $"actions after expiry {run.ActionsLeft}";
            });
        }

private static void ItemPlacementTests()
        {
            Check("levels.items-are-placed", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                if (!content.Levels.TryGet("A1", out var level)) return "A1 missing";
                if (level.Items.Count == 0) return "A1 has no item spawns";
                var hasFavicon = false;
                foreach (var spawn in level.Items)
                    if (spawn.ItemId == "item.favicon") hasFavicon = true;
                if (!hasFavicon) return "A1 has no item.favicon test spawn";
                var run = LevelBuilder.Create(level, content.Config, content.Weapons, 1, content.Equipment, content.Items);
                return run.Pickups.Count == level.Items.Count ? null : $"pickups {run.Pickups.Count} vs spawns {level.Items.Count}";
            });

            Check("levels.have-strawberry", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                foreach (var level in content.Levels.All)
                {
                    // 开局房间是空房间：没有敌人/道具，靠 portal + weaponPickups 构成。
                    if (level.Chapter == "room")
                    {
                        if (level.Items.Count != 0) return $"{level.Id}: room should have no items";
                        continue;
                    }
                    var strawberries = 0;
                    var occupied = new HashSet<Cell>();
                    foreach (var spawn in level.Items)
                    {
                        var cell = new Cell(spawn.X, spawn.Y);
                        if (!level.IsFloor(spawn.X, spawn.Y))
                            return $"{level.Id}: item '{spawn.ItemId}' at {cell} is not floor";
                        if (!content.Items.TryGet(spawn.ItemId, out _))
                            return $"{level.Id}: unknown item '{spawn.ItemId}'";
                        if (!occupied.Add(cell))
                            return $"{level.Id}: two items share {cell}";
                        if (cell == new Cell(level.PlayerX, level.PlayerY))
                            return $"{level.Id}: item '{spawn.ItemId}' sits on the player spawn";
                        foreach (var enemy in level.Enemies)
                            if (cell == new Cell(enemy.X, enemy.Y))
                                return $"{level.Id}: item '{spawn.ItemId}' sits on enemy '{enemy.UnitId}'";
                        if (spawn.ItemId == "item.strawberry") strawberries++;
                    }
                    if (strawberries < 1) return $"{level.Id}: no item.strawberry";
                }
                return null;
            });
        }

private static void PortalTests()
        {
            Check("portal.closed-until-clear", () =>
            {
                var run = SkirmishRun(new Cell(2, 2), new Cell(6, 2));
                return run.PortalOpen ? "portal open before clearing" : null;
            });

            Check("portal.opens-far-from-spawn", () =>
            {
                var run = SkirmishRun(new Cell(2, 2), new Cell(3, 2), enemyHp: 1);
                var result = new TurnEngine(run).Move(Direction.Right);
                if (!result.EnemyKilled) return "enemy survived";
                if (!run.PortalOpen) return "portal did not open";
                var portal = run.Portal.Value;
                if (portal == run.Player.Position) return "portal spawned on the player";
                if (!run.Board.IsOpen(portal)) return "portal is inside a wall";
                var distance = Math.Abs(portal.X - run.SpawnCell.X) + Math.Abs(portal.Y - run.SpawnCell.Y);
                if (distance < 4) return $"portal only {distance} cells from spawn";
                var farthest = 0;
                foreach (var cell in run.Board.Cells())
                    if (run.Board.IsOpen(cell))
                        farthest = Math.Max(farthest, Math.Abs(cell.X - run.SpawnCell.X) + Math.Abs(cell.Y - run.SpawnCell.Y));
                return distance == farthest ? null : $"portal {distance} from spawn, farthest {farthest}";
            });

            Check("portal.entry-completes-level", () =>
            {
                var run = SkirmishRun(new Cell(2, 2), new Cell(3, 2), enemyHp: 1);
                var engine = new TurnEngine(run);
                engine.Move(Direction.Right); // 击杀，传送门在远处开启
                if (!run.PortalOpen) return "portal did not open";

                run.OpenPortal(new Cell(2, 2));
                engine.Move(Direction.Up);
                engine.Move(Direction.Down);
                return run.PortalEntered ? null : "stepping on the portal did not complete the level";
            });
        }

private static void BossTests()
        {
            Check("boss.loads-size-and-stats-from-data", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                if (!content.Levels.TryGet("A5", out var level)) return "A5 missing";
                if (level.Enemies.Count == 0) return "A5 has no enemies";
                if (level.Enemies[0].UnitId != "unit_boss_a5") return "A5 boss unit mismatch";
                if (!content.Units.TryGet("unit_boss_a5", out var unit) || unit.Size != 2) return "A5 boss unit is not 2x2";
                var run = LevelBuilder.Create(level, content.Config, content.Weapons, 1, content.Equipment, content.Items, content.Units);
                var boss = run.Enemies[0];
                if (boss.Size != 2) return $"built size {boss.Size}";
                return boss.Hp == content.Config.Combat.BossHp ? null : $"boss hp {boss.Hp}";
            });

            Check("boss.occupies-its-footprint", () =>
            {
                var board = new Board(8, 6);
                var player = new Actor("player", ActorKind.Player, new Cell(1, 1), 10, 2, 0);
                var boss = new Actor("boss", ActorKind.Enemy, new Cell(3, 3), 40, 6, 0) { Size = 2 };
                var run = new RunState(board, player, new[] { boss }, 1, new CombatConfig(), null);
                if (run.ActorAt(new Cell(3, 3)) != boss) return "anchor cell not occupied";
                if (run.ActorAt(new Cell(4, 4)) != boss) return "far corner not occupied";
                return run.ActorAt(new Cell(5, 3)) == null ? null : "cell outside footprint is occupied";
            });

            Check("boss.footprint-blocks-player-step", () =>
            {
                var board = new Board(8, 6);
                var player = new Actor("player", ActorKind.Player, new Cell(2, 3), 10, 2, 0, null, Direction.Right);
                var boss = new Actor("boss", ActorKind.Enemy, new Cell(3, 3), 40, 6, 0) { Size = 2 };
                var run = new RunState(board, player, new[] { boss }, 1, new CombatConfig(), null);
                var result = new TurnEngine(run).Move(Direction.Right);
                if (!result.Attacked) return "player did not bump the boss";
                if (player.Position != new Cell(2, 3)) return "player walked into the boss";
                return result.DamageToEnemy > 0 ? null : "boss took no damage";
            });

            Check("boss.footprint-covers-two-by-two", () =>
            {
                var boss = new Actor("boss", ActorKind.Enemy, new Cell(3, 3), 40, 6, 0) { Size = 2 };
                var expected = new[]
                {
                    new Cell(3, 3), new Cell(4, 3), new Cell(3, 4), new Cell(4, 4)
                };
                var cells = new List<Cell>(boss.Cells);
                if (cells.Count != 4) return $"Cells returned {cells.Count} cells, expected 4";
                foreach (var cell in expected)
                {
                    if (!cells.Contains(cell)) return $"Cells is missing {cell}";
                    if (!boss.Occupies(cell)) return $"Occupies({cell}) is false";
                }
                if (boss.Occupies(new Cell(5, 3)) || boss.Occupies(new Cell(3, 2)) ||
                    boss.Occupies(new Cell(5, 5)))
                    return "Occupies is true outside the 2x2 footprint";
                return null;
            });

            Check("boss.occupies-all-four-cells", () =>
            {
                var board = new Board(8, 6);
                var player = new Actor("player", ActorKind.Player, new Cell(1, 1), 10, 2, 0);
                var boss = new Actor("boss", ActorKind.Enemy, new Cell(3, 3), 40, 6, 0) { Size = 2 };
                var run = new RunState(board, player, new[] { boss }, 1, new CombatConfig(), null);
                foreach (var cell in new[] { new Cell(3, 3), new Cell(4, 3), new Cell(3, 4), new Cell(4, 4) })
                {
                    if (run.ActorAt(cell) != boss) return $"ActorAt({cell}) did not return the boss";
                    if (!run.IsOccupied(cell)) return $"IsOccupied({cell}) is false";
                    if (run.IsWalkable(cell)) return $"{cell} is walkable inside the boss footprint";
                }
                return null;
            });

            // 四格各从一个外侧相邻格撞进去：覆盖 2×2 的全部格子与四个方向。
            Check("boss.footprint-blocks-all-four-cells", () =>
            {
                var cases = new[]
                {
                    (Player: new Cell(2, 3), Target: new Cell(3, 3), Dir: Direction.Right),
                    (Player: new Cell(4, 2), Target: new Cell(4, 3), Dir: Direction.Up),
                    (Player: new Cell(3, 5), Target: new Cell(3, 4), Dir: Direction.Down),
                    (Player: new Cell(5, 4), Target: new Cell(4, 4), Dir: Direction.Left)
                };
                var errors = new List<string>();
                foreach (var testCase in cases)
                {
                    var board = new Board(8, 6);
                    var player = new Actor("player", ActorKind.Player, testCase.Player, 10, 2, 0,
                        null, testCase.Dir);
                    var boss = new Actor("boss", ActorKind.Enemy, new Cell(3, 3), 400, 6, 0) { Size = 2 };
                    var run = new RunState(board, player, new[] { boss }, 1, new CombatConfig(), null);
                    if (!boss.Occupies(testCase.Target))
                    {
                        errors.Add($"setup: {testCase.Target} is not inside the boss footprint");
                        continue;
                    }
                    var result = new TurnEngine(run).Move(testCase.Dir);
                    if (result.Moved) errors.Add($"player walked into {testCase.Target} from {testCase.Player}");
                    if (player.Position != testCase.Player)
                        errors.Add($"player moved from {testCase.Player} to {player.Position}");
                    if (!result.Attacked) errors.Add($"player did not bump the boss at {testCase.Target}");
                }
                return errors.Count == 0 ? null : string.Join("; ", errors);
            });

            Check("boss.attack-any-footprint-cell", () =>
            {
                var cases = new[]
                {
                    (Player: new Cell(2, 3), Target: new Cell(3, 3), Dir: Direction.Right),
                    (Player: new Cell(4, 2), Target: new Cell(4, 3), Dir: Direction.Up),
                    (Player: new Cell(3, 5), Target: new Cell(3, 4), Dir: Direction.Down),
                    (Player: new Cell(5, 4), Target: new Cell(4, 4), Dir: Direction.Left)
                };
                var errors = new List<string>();
                foreach (var testCase in cases)
                {
                    var board = new Board(8, 6);
                    var player = new Actor("player", ActorKind.Player, testCase.Player, 10, 2, 0,
                        null, testCase.Dir);
                    var boss = new Actor("boss", ActorKind.Enemy, new Cell(3, 3), 400, 6, 0) { Size = 2 };
                    var run = new RunState(board, player, new[] { boss }, 1, new CombatConfig(), null);
                    var result = new TurnEngine(run).Move(testCase.Dir);
                    if (result.Moved) errors.Add($"player moved instead of attacking {testCase.Target}");
                    if (!result.Attacked) errors.Add($"no attack on the boss at {testCase.Target}");
                    if (result.DamageToEnemy <= 0)
                        errors.Add($"boss took no damage from {testCase.Target}");
                    if (boss.Hp >= 400)
                        errors.Add($"boss hp stayed {boss.Hp} after a hit at {testCase.Target}");
                    var hitFound = false;
                    foreach (var combatEvent in result.Events)
                    {
                        if (combatEvent.Kind != CombatEventKind.Hit) continue;
                        if (combatEvent.ActorId != boss.Id) continue;
                        if (!combatEvent.To.HasValue || combatEvent.To.Value != testCase.Target) continue;
                        if (combatEvent.Amount <= 0) continue;
                        hitFound = true;
                        break;
                    }
                    if (!hitFound) errors.Add($"no Hit event for the boss at {testCase.Target}");
                }
                return errors.Count == 0 ? null : string.Join("; ", errors);
            });

            // 远程子弹也要按足迹命中：从下往上打，射线只经过 Boss 的非锚点格 (4,4)，
            // 不经过锚点 (3,3)；若仍按 Position 比较，这条射线会整条落空。
            Check("boss.bullet-hits-non-anchor-cell", () =>
            {
                var board = new Board(8, 8);
                var player = new Actor("player", ActorKind.Player, new Cell(4, 6), 10, 2, 0);
                var boss = new Actor("boss", ActorKind.Enemy, new Cell(3, 3), 400, 6, 0) { Size = 2 };
                var run = new RunState(board, player, new[] { boss }, 1, new CombatConfig(), null);
                var weapon = new WeaponDef
                {
                    Id = "test_bullet", NameKey = "weapon.sword", Kind = WeaponKind.Ranged,
                    Damage = 5, Cooldown = 0, Range = 2, Bullet = BulletType.Projectile
                };
                var hits = BulletResolver.Fire(run, new Cell(4, 6), Direction.Down, weapon);
                if (hits != 1) return $"bullet hit {hits} enemies, expected 1";
                return boss.Hp == 395 ? null : $"boss hp {boss.Hp}, expected 395";
            });

            Check("boss.footprint-outside-floor-fails-check", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                if (!content.Levels.TryGet("A5", out var level)) return "A5 missing";
                var original = level.Enemies[0].X;
                level.Enemies[0].X = 0;
                var invalid = level.Validate();
                level.Enemies[0].X = original;
                return invalid != null && invalid.Contains("not floor") ? null : $"validation said '{invalid}'";
            });

            Check("boss.charge-one-telegraph-turn", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                if (!content.Units.TryGet("unit_boss_a5", out var unit)) return "unit_boss_a5 missing";

                // Boss 用真实的 unit_boss_a5 行为树：走一步进射程 → 本阶段不蓄力；
                // 下一个阶段站着不动才起手，再下一个阶段出手。
                var board = new Board(10, 8);
                var player = new Actor("player", ActorKind.Player, new Cell(2, 2), 30, 2, 0);
                var boss = new Actor("boss", ActorKind.Enemy, new Cell(4, 2),
                    unit.Hp ?? content.Config.Combat.BossHp, unit.Attack ?? content.Config.Combat.BossAttack, 0)
                {
                    Size = 2,
                    Behavior = unit.Behavior,
                    MoveSpeed = unit.MoveSpeed,
                    Recovery = unit.Recovery
                };
                boss.Weapon = new WeaponState(new WeaponDef
                {
                    Id = "boss_melee", NameKey = "weapon.sword", Kind = WeaponKind.Melee,
                    // Boss 攻击是 float，武器伤害仍是 int：这里按伤害结算规则取整。
                    Damage = (int)Math.Round(boss.Attack), Cooldown = 0, Range = 1
                });
                var run = new RunState(board, player, new[] { boss }, 1, new CombatConfig(), null);
                var engine = new TurnEngine(run);

                var moved = engine.Wait();
                if (boss.Position != new Cell(3, 2)) return $"boss at {boss.Position}, expected 3,2";
                if (moved.DamageToPlayer != 0) return $"move phase dealt {moved.DamageToPlayer} damage";
                if (boss.IsCharging || boss.ChargeRemaining != 0)
                    return $"boss charged on the move turn: {boss.ChargeRemaining}";
                if (boss.Intent != EnemyIntent.Move) return $"boss intent {boss.Intent} after moving";
                if (boss.TelegraphDirection != null) return $"boss telegraph {boss.TelegraphDirection} after moving";

                var charged = engine.Wait();
                if (!boss.IsCharging || boss.ChargeRemaining != 1)
                    return $"boss charge {boss.ChargeRemaining} after standing still";
                if (boss.Intent != EnemyIntent.Charge) return $"boss intent {boss.Intent} after standing still";
                if (boss.TelegraphDirection != Direction.Left)
                    return $"boss telegraph {boss.TelegraphDirection?.ToString() ?? "null"}";

                var hit = engine.Wait();
                if (hit.DamageToPlayer != 4) return $"boss damage {hit.DamageToPlayer}, expected 4";
                if (run.Player.Hp != 26) return $"player hp {run.Player.Hp}, expected 26";
                if (boss.Intent != EnemyIntent.Recover || boss.RecoverTurns != 3)
                    return $"boss not in 3-turn recovery: {boss.Intent}/{boss.RecoverTurns}";
                return boss.TelegraphDirection == null
                    ? null
                    : $"boss telegraph {boss.TelegraphDirection} after the hit";
            });
        }
    }
}

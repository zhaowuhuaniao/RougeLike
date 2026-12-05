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
    /// <summary>
    /// Headless self-tests. They call the real Model and Core code paths (never a
    /// re-implementation), so a pass here means the game's rules pass, not a copy's.
    /// Exit code is non-zero when any test fails.
    /// </summary>
    public static class SelfTest
    {
        private static int _passed;
        private static string _contentRootForTests;
        private static int _failed;

        public static int Run(string contentRoot, string sourceRoot)
        {
            _contentRootForTests = contentRoot;
            Console.WriteLine("selftest: rules, save, i18n, json, content");

            RngTests();
            CombatTests();
            SnakeBodyTests();
            WeaponTests();
            EnemyTests();
            LevelDataTests();
            ProgressionTests();
            ShopTests();
            EquipmentTests();
            TravelAndPickupTests();
            ItemTests();
            ItemPlacementTests();
            PortalTests();
            BossTests();
            AiTests();
            PathfinderTests();
            SaveTests();
            LocalizationTests();
            JsonTests();
            AssetKeyTests();
            ContentTests(contentRoot);
            PurityTest(sourceRoot);

            Console.WriteLine(_failed == 0
                ? $"SELFTEST PASSED {_passed}"
                : $"SELFTEST FAILED {_failed} (passed {_passed})");
            return _failed == 0 ? 0 : 1;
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

            Check("combat.death-only-once", () =>
            {
                var run = SkirmishRun(new Cell(2, 2), new Cell(3, 2), playerHp: 1, enemyHp: 10, enemyAttack: 5);
                var engine = new TurnEngine(run);
                engine.Move(Direction.Right); // player hits; enemy starts charging
                engine.Move(Direction.Right); // enemy keeps charging
                var third = engine.Move(Direction.Right); // enemy fires and kills
                if (third.Status != RunStatus.Dead) return $"status {third.Status}, expected Dead";
                if (run.Turn != 3) return $"turn {run.Turn}";
                var fourth = engine.Move(Direction.Left);
                if (fourth.Moved || fourth.Attacked) return "a dead run accepted another action";
                return run.Turn == 3 ? null : "turn advanced after death";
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

        private static RunState SkirmishRun(Cell playerCell, Cell enemyCell, int playerHp = 10,
            int enemyHp = 5, int playerAttack = 2, int enemyAttack = 1, IEnumerable<Cell> walls = null)
        {
            var config = SmallConfig();
            var board = new Board(config.Columns, config.Rows);
            if (walls != null)
                foreach (var wall in walls) board.SetWall(wall, true);
            var player = new Actor("player", ActorKind.Player, playerCell, playerHp, playerAttack, 0);
            var enemy = new Actor("enemy", ActorKind.Enemy, enemyCell, enemyHp, enemyAttack, 0);
            enemy.Weapon = new WeaponState(new WeaponDef
            {
                Id = "enemy_melee", NameKey = "weapon.sword", Kind = WeaponKind.Melee,
                Damage = 1, Cooldown = 0, Range = 1
            });
            return new RunState(board, player, new[] { enemy }, 1);
        }
        private static void BossTests()
        {
            Check("boss.loads-size-and-stats-from-data", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                if (!content.Levels.TryGet("A5", out var level)) return "A5 missing";
                if (level.Enemies.Count == 0) return "A5 has no enemies";
                if (!level.Enemies[0].Boss || level.Enemies[0].Size != 2) return "A5 boss is not 2x2";
                var run = LevelBuilder.Create(level, content.Config, content.Weapons, 1, -1, content.Equipment, content.Items);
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
                engine.Move(Direction.Right); // kill, portal opens far away
                if (!run.PortalOpen) return "portal did not open";

                run.OpenPortal(new Cell(2, 2));
                engine.Move(Direction.Up);
                engine.Move(Direction.Down);
                return run.PortalEntered ? null : "stepping on the portal did not complete the level";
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
                var run = LevelBuilder.Create(level, content.Config, content.Weapons, 1, -1, content.Equipment, content.Items);
                return run.Pickups.Count == level.Items.Count ? null : $"pickups {run.Pickups.Count} vs spawns {level.Items.Count}";
            });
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
                return banana.Kind == ItemKind.ExtraAction && banana.DurationTurns == 5 ? null : "banana is not 5 turns";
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
        private static void EquipmentTests()
        {
            Check("equipment.database-loads", () =>
            {
                var db = EquipmentDatabase.Load(
                    File.ReadAllText(Path.Combine(_contentRootForTests, "data", "equipment.json")), out var error);
                if (db == null) return error;
                if (!db.TryGet("eq_spikes", out var spikes)) return "eq_spikes missing";
                return spikes.Attack == 1 ? null : $"attack {spikes.Attack}";
            });

            Check("equipment.equip-recomputes-bonus", () =>
            {
                var db = EquipmentDatabase.Load(
                    File.ReadAllText(Path.Combine(_contentRootForTests, "data", "equipment.json")), out var error);
                if (db == null) return error;
                var body = new SnakeBody(new[] { new Segment(new Cell(1, 1), Direction.Right, 8) });
                var player = new Actor("player", ActorKind.Player, new Cell(2, 1), 10, 2, 0, body);
                var enemy = new Actor("enemy", ActorKind.Enemy, new Cell(3, 1), 10, 1, 0);
                var before = player.DamageAgainst(enemy);
                if (!EquipmentService.Equip(player, 0, "eq_spikes", db)) return "equip failed";
                if (player.BonusAttack != 1) return $"bonus {player.BonusAttack}";
                return player.DamageAgainst(enemy) == before + 1 ? null : "damage did not increase";
            });

            Check("equipment.segment-death-drops", () =>
            {
                var segment = new Segment(new Cell(1, 1), Direction.Right, 8, "eq_spikes");
                var body = new SnakeBody(new[] { segment });
                body.DamageAt(new Cell(1, 1), 8, area: false);
                var drops = body.RemoveDead();
                if (drops.Count != 1) return $"drops {drops.Count}";
                return drops[0].EquipmentId == "eq_spikes" ? null : $"dropped {drops[0].EquipmentId}";
            });
        }
        private static void ShopTests()
        {
            Check("shop.buy-heal", () =>
            {
                var run = WeaponRun(new Cell(2, 2), new Cell[0], TestBow());
                run.Player.TakeDamage(6);
                var stats = new RunStats { RunGold = 25 };
                var shop = Shop.CreateDefault();
                if (!shop.TryBuy("heal_small", run, stats, out var error)) return error;
                if (stats.RunGold != 15) return $"gold {stats.RunGold}";
                return run.Player.Hp == 9 ? null : $"hp {run.Player.Hp}";
            });

            Check("shop.rejects-poor", () =>
            {
                var run = WeaponRun(new Cell(2, 2), new Cell[0], TestBow());
                var stats = new RunStats { RunGold = 0 };
                var shop = Shop.CreateDefault();
                return shop.TryBuy("heal_small", run, stats, out _) ? "bought without gold" : null;
            });

            Check("meta.applies-upgrades", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                var meta = MetaProgression.FromJson(new JsonObject
                {
                    ["upgrades"] = new JsonObject { ["hp"] = 2, ["atk"] = 2 }
                });
                var boosted = MetaBoosts.Apply(content.Config, meta, content.Progression);
                if (boosted.Combat.PlayerHp != 30) return $"hp {boosted.Combat.PlayerHp}";
                return boosted.Combat.PlayerAttack == 3 ? null : $"attack {boosted.Combat.PlayerAttack}";
            });

            Check("combat.kill-awards-gold", () =>
            {
                var run = WeaponRun(new Cell(2, 2), new[] { new Cell(3, 2) }, TestBow());
                run.Enemies[0].TakeDamage(5);
                var result = new TurnEngine(run).Move(Direction.Right);
                if (!result.EnemyKilled) return "enemy was not killed";
                return run.RunGold == run.Combat.EnemyGold ? null : $"gold {run.RunGold}";
            });
        }
        private static void ProgressionTests()
        {
            Check("progression.config-loads", () =>
            {
                var config = ProgressionConfig.Load(
                    File.ReadAllText(Path.Combine(_contentRootForTests, "data", "progression.json")), out var error);
                if (config == null) return error;
                if (config.Upgrades.Count != 5) return $"upgrades {config.Upgrades.Count}";
                var hp = config.Find("hp");
                if (hp == null) return "hp upgrade missing";
                if (hp.Prices.Length != hp.MaxLevel) return "hp prices length mismatch";
                return config.UnlockPrices.ContainsKey("wp_bow") ? null : "wp_bow unlock price missing";
            });

            Check("progression.buy-levels", () =>
            {
                var config = ProgressionConfig.Load(
                    File.ReadAllText(Path.Combine(_contentRootForTests, "data", "progression.json")), out var error);
                if (config == null) return error;
                var meta = MetaProgression.FromJson(new JsonObject { ["metaGold"] = 25 });
                var hp = config.Find("hp");
                if (!meta.TryBuy(hp, out error)) return $"first purchase failed: {error}";
                if (meta.LevelOf("hp") != 1) return "level did not increase";
                if (meta.MetaGold != 15) return $"gold {meta.MetaGold} after first purchase";
                if (!meta.TryBuy(hp, out error)) return $"second purchase failed: {error}";
                if (meta.MetaGold != 0) return $"gold {meta.MetaGold} after second purchase";
                return meta.TryBuy(hp, out _) ? "purchase succeeded without gold" : null;
            });

            Check("meta.migrates-v2-profile", () =>
            {
                var meta = MetaProgression.FromJson(new JsonObject { ["version"] = 2, ["bestScore"] = 123 });
                var json = meta.ToJson();
                if (json.GetInt("version") != 3) return $"version {json.GetInt("version")}";
                if (json.GetInt("metaGold") != 0) return "metaGold should default to 0";
                return json.GetObject("upgrades") != null ? null : "upgrades object missing";
            });

            Check("stats.score-and-settlement", () =>
            {
                var stats = new RunStats { Kills = 3, EliteKills = 1, BossKills = 1, LevelsCleared = 2, RemainingSegments = 3 };
                if (stats.ComputeScore() != 54) return $"score {stats.ComputeScore()}";
                var alive = RunSettlement.From(stats, survived: true);
                var dead = RunSettlement.From(stats, survived: false);
                if (alive.MetaGold != 54) return $"alive meta {alive.MetaGold}";
                return dead.MetaGold == 27 ? null : $"dead meta {dead.MetaGold}";
            });
        }
        private static void LevelDataTests()
        {
            Check("levels.load-ten-unique", () =>
            {
                var table = LevelTable.Load(File.ReadAllText(Path.Combine(_contentRootForTests, "data", "levels.json")), out var error);
                if (table == null) return error;
                if (table.Count != 10) return $"loaded {table.Count} levels";
                var ids = new HashSet<string>();
                foreach (var level in table.All)
                    if (!ids.Add(level.Id)) return $"duplicate '{level.Id}'";
                return null;
            });

            Check("levels.boss-flags", () =>
            {
                var table = LevelTable.Load(File.ReadAllText(Path.Combine(_contentRootForTests, "data", "levels.json")), out var error);
                if (table == null) return error;
                foreach (var id in new[] { "A5", "B5" })
                {
                    if (!table.TryGet(id, out var boss) || !boss.Boss) return $"{id} is not a boss level";
                }
                return table.TryGet("A1", out var normal) && !normal.Boss ? null : "A1 should not be a boss level";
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
        private static void EnemyTests()
        {
            Check("enemy.charges-two-turns-then-fires", () =>
            {
                var run = EnemyRun(new Cell(2, 2), new Cell(6, 2));
                var engine = new TurnEngine(run);

                engine.Move(Direction.Right);
                if (run.Enemies[0].ChargeRemaining != 2) return $"charge {run.Enemies[0].ChargeRemaining} after E0";
                if (run.Enemies[0].Intent != EnemyIntent.Charge) return $"intent {run.Enemies[0].Intent} at E0";

                engine.Move(Direction.Left);
                if (run.Enemies[0].ChargeRemaining != 1) return $"charge {run.Enemies[0].ChargeRemaining} after E1";
                if (run.EnemyBullets.Count != 0) return "fired during the warning turns";

                engine.Move(Direction.Right);
                if (run.Enemies[0].ChargeRemaining != 0) return "charge not cleared after firing";
                if (run.EnemyBullets.Count != 1) return $"bullets {run.EnemyBullets.Count} after E2";
                return run.Player.Hp == 10 ? null : $"player took damage too early (hp {run.Player.Hp})";
            });

            Check("enemy.bullet-moves-one-cell-per-turn", () =>
            {
                var run = EnemyRun(new Cell(2, 2), new Cell(6, 2));
                var engine = new TurnEngine(run);
                engine.Move(Direction.Right);
                engine.Move(Direction.Left);
                engine.Move(Direction.Right);
                var bullet = run.EnemyBullets[0];
                if (bullet.Position != new Cell(5, 2)) return $"bullet at {bullet.Position} after firing";

                engine.Move(Direction.Left);
                return bullet.Position == new Cell(4, 2) ? null : $"bullet at {bullet.Position} after one turn";
            });

            Check("enemy.body-absorbs-bullet", () =>
            {
                var body = new SnakeBody(new[] { new Segment(new Cell(3, 2), Direction.Left, 8) });
                var run = EnemyRun(new Cell(2, 2), new Cell(6, 2), body);
                run.EnemyBullets.Add(new EnemyBullet(new Cell(4, 2), Direction.Left, 3, 5));
                new TurnEngine(run).AdvanceEnemyBullets();
                if (run.Player.Hp != 10) return $"head took damage (hp {run.Player.Hp})";
                return Math.Abs(body.Segments[0].Hp - 5f) < 0.001f ? null : $"segment hp {body.Segments[0].Hp}";
            });

            Check("enemy.head-takes-bullet-without-body", () =>
            {
                var run = EnemyRun(new Cell(2, 2), new Cell(6, 2));
                run.EnemyBullets.Add(new EnemyBullet(new Cell(3, 2), Direction.Left, 3, 5));
                new TurnEngine(run).AdvanceEnemyBullets();
                return run.Player.Hp == 7 ? null : $"head hp {run.Player.Hp}";
            });
        }

        private static RunState EnemyRun(Cell playerCell, Cell enemyCell, SnakeBody body = null)
        {
            var board = new Board(8, 6);
            var player = new Actor("player", ActorKind.Player, playerCell, 10, 2, 0, body, Direction.Right);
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

        private static RunState WeaponRun(Cell playerCell, Cell[] enemyCells, WeaponDef weapon)
        {
            var board = new Board(8, 6);
            var player = new Actor("player", ActorKind.Player, playerCell, 10, 2, 0, null, Direction.Right);
            var enemies = new List<Actor>();
            for (var i = 0; i < enemyCells.Length; i++)
                enemies.Add(new Actor($"enemy_{i}", ActorKind.Enemy, enemyCells[i], 6, 1, 0));
            return new RunState(board, player, enemies, 1, new CombatConfig(), new WeaponState(weapon));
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
                return body.Segments[0].Position == new Cell(3, 5) ? null : "segments did not splice";
            });

            Check("snake.regenerate-caps-at-max", () =>
            {
                var segment = new Segment(new Cell(4, 5), Direction.Right, 8);
                segment.TakeDamage(3);
                segment.Regenerate(0.5f);
                if (Math.Abs(segment.Hp - 5.5f) > 0.001f) return $"hp {segment.Hp}";
                segment.Regenerate(100);
                return Math.Abs(segment.Hp - 8f) < 0.001f ? null : $"hp {segment.Hp} above max";
            });
        }
        private static void AiTests()
        {
            SkillRegistry.RegisterDefaults();
            BtPredicateRegistry.RegisterDefaults();

            Check("bt.selector-takes-first-success", () =>
            {
                var run = AiRun();
                var ctx = new BtContext(run, run.Enemies[0], 0);
                var tree = new SelectorNode(new BtNode[]
                {
                    new ConditionNode(_ => false, "never"),
                    new ActionNode(Skills.Move, _ => Intent.Move())
                });
                var intent = BtRunner.Tick(tree, ctx);
                return intent.Kind == EnemyIntent.Move && intent.SkillId == Skills.Move
                    ? null
                    : $"got {intent.Kind}/{intent.SkillId}";
            });

            Check("bt.sequence-stops-on-failure", () =>
            {
                var run = AiRun();
                var ctx = new BtContext(run, run.Enemies[0], 0);
                var tree = new SequenceNode(new BtNode[]
                {
                    new ConditionNode(_ => false, "never"),
                    new ActionNode(Skills.Move, _ => Intent.Move())
                });
                var intent = BtRunner.Tick(tree, ctx);
                return intent.SkillId == null ? null : $"sequence still returned {intent.SkillId}";
            });

            Check("bt.weighted-random-reproducible", () =>
            {
                var run = AiRun();
                var tree = new WeightedRandomNode(new[]
                {
                    new WeightedChild(new ActionNode(Skills.Charge, _ => Intent.Charge()), 3),
                    new WeightedChild(new ActionNode(Skills.Move, _ => Intent.Move()), 1)
                });
                var first = BtRunner.Tick(tree, new BtContext(run, run.Enemies[0], 5));
                var second = BtRunner.Tick(tree, new BtContext(run, run.Enemies[0], 5));
                return first.Kind == second.Kind && first.SkillId == second.SkillId
                    ? null
                    : $"first {first.SkillId}, second {second.SkillId}";
            });

            Check("bt.cooldown-gate-blocks", () =>
            {
                var run = AiRun();
                var enemy = run.Enemies[0];
                var tree = new CooldownGateNode(Skills.Charge,
                    new ActionNode(Skills.Charge, _ => Intent.Charge()));
                enemy.SkillCooldowns[Skills.Charge] = 1;
                var blocked = BtRunner.Tick(tree, new BtContext(run, enemy, 0));
                if (blocked.Kind != EnemyIntent.Idle) return "cooldown gate let the skill through";
                enemy.SkillCooldowns[Skills.Charge] = 0;
                var allowed = BtRunner.Tick(tree, new BtContext(run, enemy, 1));
                return allowed.Kind == EnemyIntent.Charge ? null : $"gate blocked a ready skill: {allowed.Kind}";
            });

            Check("bt.max-consecutive-blocks", () =>
            {
                SkillRegistry.Register(new SkillDef("skill.test", _ => Intent.Attack("skill.test"), maxConsecutive: 2));
                var run = AiRun();
                var enemy = run.Enemies[0];
                var tree = new MaxConsecutiveNode("skill.test",
                    new ActionNode("skill.test", _ => Intent.Attack("skill.test")));
                enemy.SkillConsecutive["skill.test"] = 2;
                var blocked = BtRunner.Tick(tree, new BtContext(run, enemy, 0));
                if (blocked.Kind != EnemyIntent.Idle) return "max-consecutive let the skill through";
                enemy.SkillConsecutive["skill.test"] = 1;
                var allowed = BtRunner.Tick(tree, new BtContext(run, enemy, 1));
                return allowed.Kind == EnemyIntent.Attack ? null : $"consecutive gate blocked too early: {allowed.Kind}";
            });

            Check("bt.loader-rejects-unknown-node-type", () =>
            {
                var json = "{\"trees\":[{\"id\":\"t\",\"root\":{\"type\":\"parallel\"}}]}";
                BehaviorLibrary.Load(json, out var errors);
                return errors.Exists(e => e.Contains("unknown node type")) ? null : "no error for unknown node type";
            });

            Check("bt.loader-detects-reference-cycle", () =>
            {
                var json = "{\"trees\":[" +
                           "{\"id\":\"a\",\"root\":{\"type\":\"ref\",\"tree\":\"b\"}}," +
                           "{\"id\":\"b\",\"root\":{\"type\":\"ref\",\"tree\":\"a\"}}]}";
                BehaviorLibrary.Load(json, out var errors);
                return errors.Exists(e => e.Contains("cycle")) ? null : "no cycle error";
            });

            Check("ai.charging-enemy-does-not-tick-tree", () =>
            {
                var run = AiRun();
                var enemy = run.Enemies[0];
                enemy.Behavior = new ActionNode(Skills.Move, _ => Intent.Move());
                enemy.ChargeRemaining = 2;
                var before = enemy.Position;
                var engine = new TurnEngine(run);
                engine.Move(Direction.Down); // player action triggers the environment phase
                if (enemy.Position != before) return "charging enemy moved: the tree was ticked";
                return run.SkillUses.ContainsKey(Skills.Move) ? "tree skill recorded while charging" : null;
            });

            Check("ai.boss-has-behavior-tree", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                if (!content.Levels.TryGet("A5", out var level)) return "A5 missing";
                var run = LevelBuilder.Create(level, content.Config, content.Weapons, 1, -1,
                    content.Equipment, content.Items, content.Units);
                var boss = run.Enemies[0];
                if (boss.Behavior == null) return "boss has no behavior tree";
                return content.Units.Contains("unit_boss_a5") ? null : "unit_boss_a5 missing";
            });

            Check("ai.boss-tree-matches-legacy", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                if (!content.Levels.TryGet("A5", out var level)) return "A5 missing";
                var withTree = LevelBuilder.Create(level, content.Config, content.Weapons, 1, -1,
                    content.Equipment, content.Items, content.Units);
                var legacy = LevelBuilder.Create(level, content.Config, content.Weapons, 1, -1,
                    content.Equipment, content.Items, content.Units);
                var withTreeBoss = withTree.Enemies[0];
                var legacyBoss = legacy.Enemies[0];
                legacyBoss.Behavior = null;

                var engineA = new TurnEngine(withTree);
                var engineB = new TurnEngine(legacy);
                for (var turn = 0; turn < 6; turn++)
                {
                    engineA.Move(Direction.Up);
                    engineB.Move(Direction.Up);
                    if (withTreeBoss.Position != legacyBoss.Position) return $"position diverged on turn {turn}";
                    if (withTreeBoss.Intent != legacyBoss.Intent) return $"intent diverged on turn {turn}";
                    if (withTreeBoss.ChargeRemaining != legacyBoss.ChargeRemaining) return $"charge diverged on turn {turn}";
                }
                return null;
            });
            Check("ai.legacy-enemy-stays-legacy", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                if (!content.Levels.TryGet("A1", out var level)) return "A1 missing";
                var run = LevelBuilder.Create(level, content.Config, content.Weapons, 1, -1,
                    content.Equipment, content.Items, content.Units);
                foreach (var enemy in run.Enemies)
                    if (enemy.Behavior != null) return "A1 enemy unexpectedly has a behavior tree";
                return null;
            });
        }

        private static RunState AiRun()
        {
            var board = new Board(8, 6);
            var player = new Actor("player", ActorKind.Player, new Cell(1, 1), 10, 2, 0, null, Direction.Right);
            var enemy = new Actor("enemy_0", ActorKind.Enemy, new Cell(5, 3), 6, 2, 0);
            return new RunState(board, player, new[] { enemy }, 7, new CombatConfig(), null);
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

        private static Board MazeBoard()
        {
            var board = new Board(9, 7);
            for (var y = 0; y < 7; y++)
                if (y != 5) board.SetWall(new Cell(4, y), true);
            return board;
        }

        private static RunState MultiEnemyRun(Cell playerCell, Cell[] enemyCells)
        {
            var board = new Board(8, 6);
            var player = new Actor("player", ActorKind.Player, playerCell, 10, 2, 0);
            var enemies = new List<Actor>();
            for (var i = 0; i < enemyCells.Length; i++)
                enemies.Add(new Actor($"enemy_{i}", ActorKind.Enemy, enemyCells[i], 5, 1, 0));
            return new RunState(board, player, enemies, 1);
        }
        private static void SaveTests()
        {
            Check("save.roundtrip-and-migrate", () =>
            {
                var dir = Path.Combine(Path.GetTempPath(), "rougelike-selftest-" + Guid.NewGuid().ToString("N"));
                try
                {
                    var storage = new FileSaveStorage(dir);
                    var service = new SaveService(storage, 2, new ISaveMigration[] { new V1ToV2() });
                    storage.Write("profile", "{\"version\":1,\"data\":{\"score\":7}}");

                    if (!service.TryLoad("profile", out var migrated, out var error)) return error;
                    if (migrated.Version != 2) return $"version {migrated.Version}, expected 2";
                    if (migrated.Data.GetInt("score") != 7) return "score lost in migration";
                    if (!migrated.Data.GetBool("migrated")) return "migration flag missing";

                    service.Save("profile", new JsonObject { ["score"] = 9, ["runs"] = 3 });
                    if (!service.TryLoad("profile", out var reloaded, out error)) return error;
                    if (reloaded.Data.GetInt("score") != 9) return "saved score did not reload";
                    return reloaded.Data.GetInt("runs") == 3 ? null : "saved runs did not reload";
                }
                finally
                {
                    if (Directory.Exists(dir)) Directory.Delete(dir, true);
                }
            });
        }

        private static void LocalizationTests()
        {
            Check("i18n.missing-column-detected", () =>
            {
                var loc = new Localization("zh");
                loc.LoadCsv("key,zh,en\nui.a,甲,A\nui.b,乙,\n");
                if (loc.KeyCount != 2) return $"key count {loc.KeyCount}";
                if (loc.MalformedRows.Count != 1) return $"malformed {loc.MalformedRows.Count}, expected 1";
                if (!loc.MalformedRows[0].Contains("ui.b")) return "wrong row reported";
                return loc.T("ui.a") == "甲" ? null : $"T(ui.a)={loc.T("ui.a")}";
            });
        }

        private static void JsonTests()
        {
            Check("json.roundtrip", () =>
            {
                const string text = "{\"a\":1,\"b\":[true,\"x\",null],\"c\":{\"d\":2.5}}";
                var first = J.ParseObject(text);
                var second = J.ParseObject(J.Stringify(first));
                return J.Stringify(first) == J.Stringify(second) ? null : "round-trip changed the document";
            });

            Check("json.typed-getters", () =>
            {
                // Regression: values stored as int used to be invisible to GetInt.
                var obj = new JsonObject { ["n"] = 3, ["big"] = 4000000000L, ["f"] = 2.5, ["b"] = true };
                if (obj.GetInt("n") != 3) return $"GetInt(n)={obj.GetInt("n")}";
                if (obj.GetDouble("f") != 2.5) return $"GetDouble(f)={obj.GetDouble("f")}";
                if (!obj.GetBool("b")) return "GetBool(b) is false";
                if (obj.GetInt("missing", 7) != 7) return "fallback not used";
                return null;
            });
        }

        private static void AssetKeyTests()
        {
            Check("keys.registry", () =>
            {
                var registry = AssetKeyRegistry.Load("{\"sfx\":[\"sfx.eat\"],\"music\":[\"music.board\"]}");
                if (!registry.Has("sfx", "sfx.eat")) return "sfx.eat not registered";
                if (registry.Has("sfx", "sfx.missing")) return "unknown key reported as present";
                return registry.Keys("music").GetEnumerator().MoveNext() ? null : "music group empty";
            });
        }

        private static void ContentTests(string contentRoot)
        {
            Check("content.loads-and-validates", () =>
            {
                var bundle = ContentBundle.Load(contentRoot, out var error);
                if (bundle == null) return error;
                var invalid = bundle.Validate();
                return invalid;
            });
        }

        /// <summary>
        /// The Model must not reference the engine. asmdef enforces it in Unity; this check
        /// enforces the same rule for anyone editing the files outside Unity.
        /// </summary>
        private static void PurityTest(string sourceRoot)
        {
            Check("model.no-engine-references", () =>
            {
                var modelDir = Path.Combine(sourceRoot, "Assets", "Model");
                if (!Directory.Exists(modelDir)) return $"missing {modelDir}";
                foreach (var file in Directory.EnumerateFiles(modelDir, "*.cs", SearchOption.AllDirectories))
                {
                    foreach (var line in File.ReadLines(file))
                    {
                        var code = line.TrimStart();
                        if (code.StartsWith("//") || code.StartsWith("*") || code.StartsWith("/*")) continue;
                        if (code.Contains("using UnityEngine") || code.Contains("UnityEngine."))
                            return $"{Path.GetFileName(file)} references UnityEngine: {code}";
                    }
                }
                return null;
            });
        }

        private static void Check(string name, Func<string> body)
        {
            try
            {
                var error = body();
                if (error == null)
                {
                    _passed++;
                    Console.WriteLine($"  PASS {name}");
                }
                else
                {
                    _failed++;
                    Console.WriteLine($"  FAIL {name}: {error}");
                }
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine($"  FAIL {name}: {ex.GetType().Name}: {ex.Message}");
            }
        }

        private static GameConfig SmallConfig()
        {
            return new GameConfig
            {
                Columns = 8,
                Rows = 6,
                StartLength = 2,
                FoodGrowth = 1,
                FoodToDescend = 5,
                HazardChance = 0,
                WallDensity = 0,
                TurnLimit = 0
            };
        }

        private static string BoardSignature(Board board)
        {
            var sb = new StringBuilder();
            foreach (var cell in board.Cells()) sb.Append(board.IsWall(cell) ? '#' : '.');
            return sb.ToString();
        }

        private sealed class V1ToV2 : ISaveMigration
        {
            public int FromVersion => 1;

            public JsonObject Apply(JsonObject payload)
            {
                payload["migrated"] = true;
                return payload;
            }
        }
    }
}

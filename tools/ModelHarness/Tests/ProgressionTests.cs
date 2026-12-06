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
    {private static void ProgressionTests()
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
                var atk = config.Find("atk");
                if (atk == null) return "atk upgrade missing";
                if (atk.Stat != MetaBoosts.WeaponAttackStat)
                    return $"atk stat '{atk.Stat}', expected '{MetaBoosts.WeaponAttackStat}'";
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
                // 局内金币必须写回 RunState，否则下次 Move 会把花掉的钱“补回来”，
                // 跨关携带也会带走未扣除的旧值。
                if (run.RunGold != 15) return $"run gold {run.RunGold}";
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
                // atk 2 级 / 每级 +1 = +2：加在武器攻击上，不再是角色属性。
                return Math.Abs(boosted.Combat.WeaponAttackBonus - 2f) < 0.0001f
                    ? null
                    : $"weaponAttackBonus {boosted.Combat.WeaponAttackBonus}";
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
    }
}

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
    {private static RunState AiRun()
        {
            var board = new Board(8, 6);
            var player = new Actor("player", ActorKind.Player, new Cell(1, 1), 10, 2, 0, null, Direction.Right);
            var enemy = new Actor("enemy_0", ActorKind.Enemy, new Cell(5, 3), 6, 2, 0);
            return new RunState(board, player, new[] { enemy }, 7, new CombatConfig(), null);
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
                engine.Move(Direction.Down); // 玩家的动作触发环境阶段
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
            Check("units.all-have-behavior-tree", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                foreach (var unit in content.Units.All)
                {
                    if (string.IsNullOrEmpty(unit.BehaviorId)) return $"unit '{unit.Id}' has no behavior id";
                    if (unit.Behavior == null) return $"unit '{unit.Id}' has no behavior tree";
                }
                foreach (var id in new[] { "unit_sword", "unit_bow" })
                {
                    if (!content.Units.TryGet(id, out var unit)) return $"'{id}' missing";
                    if (unit.BehaviorId != "tree.enemy_basic") return $"'{id}' is on '{unit.BehaviorId}'";
                    if (unit.Behavior == null) return $"'{id}' has no parsed tree";
                }
                return null;
            });
        }
    }
}

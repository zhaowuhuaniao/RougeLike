using System;
using System.Collections.Generic;
using Rougelike.Model;
using Rougelike.Model.Content;

namespace Rougelike.ModelHarness
{
    public static partial class SelfTest
    {
        /// <summary>效果系统自检：注册表、概率边界、稳定顺序、未注册类型报错。</summary>
        private static void EffectTests()
        {
            Check("effect.registry-has-builtins", () =>
            {
                var expected = new[]
                {
                    EffectTypes.Damage, EffectTypes.Heal, EffectTypes.Stat,
                    EffectTypes.GrantAction, EffectTypes.GrowBody
                };
                foreach (var type in expected)
                {
                    if (!EffectRegistry.Default.TryGet(type, out var handler) || handler == null)
                        return $"missing builtin handler '{type}'";
                    if (!string.Equals(handler.Type, type, StringComparison.OrdinalIgnoreCase))
                        return $"handler for '{type}' reports type '{handler.Type}'";
                }
                return null;
            });

            Check("effect.chance-zero-never", () =>
            {
                var run = EffectRun();
                run.Player.TakeDamage(6);
                var context = EffectContextFor(run, 12345);
                var effect = new EffectDef
                {
                    Id = "test.zero", Type = EffectTypes.Heal, Trigger = EffectTrigger.OnUse,
                    Target = EffectTarget.Self, ChancePercent = 0, Amount = 5
                };
                var applied = EffectService.ApplyAll(new[] { effect }, context);
                if (applied != 0) return $"chance 0 applied {applied} effect(s)";
                return Math.Abs(run.Player.Hp - 20f) < 0.001f ? null : $"hp {run.Player.Hp}, expected 20";
            });

            Check("effect.chance-hundred-always", () =>
            {
                var run = EffectRun();
                run.Player.TakeDamage(6);
                var context = EffectContextFor(run, 12345);
                var effect = new EffectDef
                {
                    Id = "test.hundred", Type = EffectTypes.Heal, Trigger = EffectTrigger.OnUse,
                    Target = EffectTarget.Self, ChancePercent = 100, Amount = 5
                };
                var applied = EffectService.ApplyAll(new[] { effect }, context);
                if (applied != 1) return $"chance 100 applied {applied} effect(s)";
                return Math.Abs(run.Player.Hp - 25f) < 0.001f ? null : $"hp {run.Player.Hp}, expected 25";
            });

            Check("effect.order-is-stable", () =>
            {
                var registry = new EffectRegistry();
                var recorder = new RecordingEffectHandler();
                registry.Register(recorder);
                var context = EffectContextFor(EffectRun());
                var effects = new[]
                {
                    new EffectDef { Id = "a", Type = "record", Order = 2, Trigger = EffectTrigger.OnUse },
                    new EffectDef { Id = "b", Type = "record", Order = 0, Trigger = EffectTrigger.OnUse },
                    new EffectDef { Id = "c", Type = "record", Order = 0, Trigger = EffectTrigger.OnUse },
                    new EffectDef { Id = "d", Type = "record", Order = -1, Trigger = EffectTrigger.OnUse },
                    new EffectDef { Id = "e", Type = "record", Order = 0, Trigger = EffectTrigger.OnHit }
                };

                var applied = EffectService.Trigger(EffectTrigger.OnUse, effects, context, registry);
                if (applied != 4) return $"OnUse applied {applied}, expected 4";
                var order = string.Join(",", recorder.Applied);
                if (order != "d,b,c,a") return $"OnUse order '{order}', expected 'd,b,c,a'";

                recorder.Applied.Clear();
                applied = EffectService.ApplyAll(effects, context, registry);
                if (applied != 5) return $"ApplyAll applied {applied}, expected 5";
                order = string.Join(",", recorder.Applied);
                return order == "d,b,c,e,a" ? null : $"ApplyAll order '{order}', expected 'd,b,c,e,a'";
            });

            Check("effect.unregistered-type-throws", () =>
            {
                var context = EffectContextFor(EffectRun());
                var effect = new EffectDef { Id = "test.missing", Type = "no-such-effect", Trigger = EffectTrigger.OnUse };
                try
                {
                    EffectService.ApplyAll(new[] { effect }, context);
                }
                catch (EffectException ex)
                {
                    return ex.Message.Contains("no-such-effect") ? null : $"error text missing type: {ex.Message}";
                }
                return "unregistered type was silently ignored";
            });
        }

        /// <summary>道具效果自检：JSON 解析、旧 kind 兜底、四种旧道具行为不变。</summary>
        private static void ItemEffectTests()
        {
            Check("item.effects-parse-from-json", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;

                if (!content.Items.TryGet("item.apple", out var apple)) return "apple missing";
                if (apple.UseMode != ItemUseMode.AutoUse) return $"apple useMode {apple.UseMode}";
                if (apple.Effects.Count != 1) return $"apple has {apple.Effects.Count} effects";
                var heal = apple.Effects[0];
                if (heal.Type != EffectTypes.Heal || heal.Trigger != EffectTrigger.OnUse ||
                    heal.Target != EffectTarget.Self || heal.Amount != 5)
                    return "apple effect is not heal 5 onUse self";

                if (!content.Items.TryGet("item.banana", out var banana)) return "banana missing";
                if (banana.Effects.Count != 1) return $"banana has {banana.Effects.Count} effects";
                var action = banana.Effects[0];
                if (action.Type != EffectTypes.GrantAction || action.DurationTurns != 5)
                    return "banana effect is not grant-action 5";

                if (!content.Items.TryGet("item.strawberry", out var strawberry)) return "strawberry missing";
                if (strawberry.Effects.Count != 1) return $"strawberry has {strawberry.Effects.Count} effects";
                var grow = strawberry.Effects[0];
                if (grow.Type != EffectTypes.GrowBody || grow.Amount != 1)
                    return "strawberry effect is not grow-body 1";

                if (!content.Items.TryGet("item.favicon", out var favicon)) return "favicon missing";
                if (favicon.UseMode != ItemUseMode.Passive) return $"favicon useMode {favicon.UseMode}";
                if (favicon.Effects.Count != 1) return $"favicon has {favicon.Effects.Count} effects";
                var attack = favicon.Effects[0];
                if (attack.Type != EffectTypes.Stat || attack.Trigger != EffectTrigger.OnPickup ||
                    !string.Equals(attack.Stat, "attack", StringComparison.OrdinalIgnoreCase) || attack.Amount != 3)
                    return "favicon effect is not stat attack 3 onPickup";
                return favicon.PermanentAttackBonus == 3 ? null : $"favicon permanent bonus {favicon.PermanentAttackBonus}";
            });

            Check("item.legacy-kind-fallback", () =>
            {
                const string json =
                    "{\"items\":[" +
                    "{\"id\":\"legacy.apple\",\"nameKey\":\"n\",\"kind\":\"heal\",\"amount\":7}," +
                    "{\"id\":\"legacy.banana\",\"nameKey\":\"n\",\"kind\":\"extraAction\",\"durationTurns\":4}," +
                    "{\"id\":\"legacy.strawberry\",\"nameKey\":\"n\",\"kind\":\"grow\",\"amount\":2}," +
                    "{\"id\":\"legacy.favicon\",\"nameKey\":\"n\",\"kind\":\"attack\",\"amount\":3}]}";
                var database = ItemDatabase.Load(json, out var error);
                if (database == null) return error;

                if (!database.TryGet("legacy.apple", out var apple)) return "legacy apple missing";
                if (apple.UseMode != ItemUseMode.AutoUse) return $"legacy apple useMode {apple.UseMode}";
                if (apple.Effects.Count != 1 || apple.Effects[0].Type != EffectTypes.Heal ||
                    apple.Effects[0].Amount != 7 || apple.Effects[0].Trigger != EffectTrigger.OnUse)
                    return "legacy heal did not synthesize heal 7 onUse";

                if (!database.TryGet("legacy.banana", out var banana)) return "legacy banana missing";
                if (banana.Effects.Count != 1 || banana.Effects[0].Type != EffectTypes.GrantAction ||
                    banana.Effects[0].DurationTurns != 4)
                    return "legacy extraAction did not synthesize grant-action 4";

                if (!database.TryGet("legacy.strawberry", out var strawberry)) return "legacy strawberry missing";
                if (strawberry.Effects.Count != 1 || strawberry.Effects[0].Type != EffectTypes.GrowBody ||
                    strawberry.Effects[0].Amount != 2)
                    return "legacy grow did not synthesize grow-body 2";

                if (!database.TryGet("legacy.favicon", out var favicon)) return "legacy favicon missing";
                if (favicon.UseMode != ItemUseMode.Passive) return $"legacy favicon useMode {favicon.UseMode}";
                if (favicon.Effects.Count != 1 || favicon.Effects[0].Type != EffectTypes.Stat ||
                    favicon.Effects[0].Trigger != EffectTrigger.OnPickup ||
                    !string.Equals(favicon.Effects[0].Stat, "attack", StringComparison.OrdinalIgnoreCase) ||
                    favicon.Effects[0].Amount != 3)
                    return "legacy attack did not synthesize stat attack 3 onPickup";
                return favicon.PermanentAttackBonus == 3
                    ? null
                    : $"legacy favicon permanent bonus {favicon.PermanentAttackBonus}";
            });

            Check("item.old-four-behaviors-unchanged", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;

                // 苹果：回 5 点，不进入库存。
                var appleRun = ItemsRun(content, new Cell(2, 2), new Cell(3, 2), "item.apple", damage: 6);
                new TurnEngine(appleRun).Move(Direction.Right);
                if (Math.Abs(appleRun.Player.Hp - 25f) > 0.001f) return $"apple hp {appleRun.Player.Hp}";
                if (appleRun.ItemCount("item.apple") != 0) return "apple entered ItemCounts";

                // 香蕉：额外行动 5 回合，持续消耗品不入库存。
                var bananaRun = ItemsRun(content, new Cell(2, 2), new Cell(3, 2), "item.banana");
                new TurnEngine(bananaRun).Move(Direction.Right);
                if (bananaRun.ActionsLeft != 2) return $"banana actions {bananaRun.ActionsLeft}";
                if (bananaRun.ExtraActionTurns != 5) return $"banana turns {bananaRun.ExtraActionTurns}";
                if (bananaRun.ItemCount("item.banana") != 0) return "banana entered ItemCounts";

                // 草莓：尾部 +1 节，血量取关卡 SegmentHp。
                var combat = new CombatConfig();
                var board = new Board(8, 6);
                var body = new SnakeBody(new[]
                {
                    new Segment(new Cell(1, 2), Direction.Right, combat.SegmentHp),
                    new Segment(new Cell(0, 2), Direction.Right, combat.SegmentHp)
                });
                var player = new Actor("player", ActorKind.Player, new Cell(2, 2), 26, 2, 0, body, Direction.Right);
                var strawberryRun = new RunState(board, player, new Actor[0], 1, combat, null)
                {
                    Items = content.Items
                };
                strawberryRun.Pickups.Add(new Pickup("item.strawberry", new Cell(3, 2)));
                strawberryRun.BeginTurn();
                new TurnEngine(strawberryRun).Move(Direction.Right);
                if (body.Count != 3) return $"strawberry body count {body.Count}";
                if (Math.Abs(body.Segments[2].Hp - combat.SegmentHp) > 0.001f)
                    return $"strawberry segment hp {body.Segments[2].Hp}";
                if (strawberryRun.ItemCount("item.strawberry") != 0) return "strawberry entered ItemCounts";

                // favicon：永久攻击 +3，进入库存并同步 ItemAttackBonus。
                var faviconRun = ItemsRun(content, new Cell(2, 2), new Cell(3, 2), "item.favicon");
                var attackBefore = faviconRun.Player.Attack;
                new TurnEngine(faviconRun).Move(Direction.Right);
                if (Math.Abs(faviconRun.Player.Attack - (attackBefore + 3f)) > 0.001f)
                    return $"favicon attack {faviconRun.Player.Attack}, expected {attackBefore + 3f}";
                if (faviconRun.ItemAttackBonus != 3) return $"favicon ItemAttackBonus {faviconRun.ItemAttackBonus}";
                if (faviconRun.ItemCount("item.favicon") != 1)
                    return $"favicon count {faviconRun.ItemCount("item.favicon")}";
                return faviconRun.Pickups.Count == 0 ? null : "favicon stayed on the floor";
            });
        }

        /// <summary>构造一个只有玩家的小局，供效果自检使用。</summary>
        private static RunState EffectRun(float hp = 26f)
        {
            var board = new Board(8, 6);
            var player = new Actor("player", ActorKind.Player, new Cell(2, 2), hp, 2, 0, null, Direction.Right);
            return new RunState(board, player, new Actor[0], 12345, new CombatConfig(), null);
        }

        /// <summary>构造效果上下文：固定种子，来源/目标都是玩家。</summary>
        private static EffectContext EffectContextFor(RunState run, int seed = 12345)
        {
            return new EffectContext
            {
                Run = run,
                Source = run.Player,
                Target = run.Player,
                Cell = run.Player.Position,
                Turn = run.Turn,
                Random = new RandomSource(seed)
            };
        }

        /// <summary>只记录执行顺序的测试 Handler，用于验证 Order 稳定排序。</summary>
        private sealed class RecordingEffectHandler : IEffectHandler
        {
            public string Type => "record";

            public List<string> Applied { get; } = new List<string>();

            public bool CanApply(EffectDef effect, EffectContext context) => true;

            public void Apply(EffectDef effect, EffectContext context) => Applied.Add(effect.Id);
        }
    }
}

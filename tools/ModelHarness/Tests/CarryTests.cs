using System;
using Rougelike.Model;
using Rougelike.Model.Content;

namespace Rougelike.ModelHarness
{
    public static partial class SelfTest
    {
        /// <summary>
        /// 完整跨关状态：蛇头当前/最大 HP、身体节当前/最大 HP、装备、武器、金币、
        /// 香蕉剩余回合、道具数量与攻击道具加成。全部走真实 Model 路径，不复制公式。
        /// </summary>
        private static void CarryTests()
        {
            Check("carry.head-hp-and-max-preserved", () =>
            {
                var content = LoadCarryContent();
                if (content == null) return "content load failed";
                var carry = BuildFullCarry(content, out _);
                var next = RebuildFromCarry(content, carry);
                if (next.Player.MaxHp != 30f) return $"max hp {next.Player.MaxHp}, expected 30";
                return next.Player.Hp == 17.5f ? null : $"hp {next.Player.Hp}, expected 17.5";
            });

            Check("carry.segment-hp-preserved", () =>
            {
                var content = LoadCarryContent();
                if (content == null) return "content load failed";
                var carry = BuildFullCarry(content, out _);
                var next = RebuildFromCarry(content, carry);
                if (next.Player.Body == null || next.Player.Body.Count != 2)
                    return $"body count {next.Player.Body?.Count ?? 0}, expected 2";

                var first = next.Player.Body.Segments[0];
                var second = next.Player.Body.Segments[1];
                if (first.Hp != 4.5f) return $"segment 0 hp {first.Hp}, expected 4.5";
                if (second.Hp != 6f) return $"segment 1 hp {second.Hp}, expected 6";
                // 受伤节进入下一关后必须仍然不满血，不能按本关 SegmentHp 回满。
                return first.Hp < first.MaxHp ? null : "wounded segment entered the next level at full hp";
            });

            Check("carry.segment-max-hp-preserved", () =>
            {
                var content = LoadCarryContent();
                if (content == null) return "content load failed";
                var carry = BuildFullCarry(content, out _);
                var next = RebuildFromCarry(content, carry);
                if (next.Player.Body == null || next.Player.Body.Count != 2)
                    return $"body count {next.Player.Body?.Count ?? 0}, expected 2";

                var first = next.Player.Body.Segments[0];
                var second = next.Player.Body.Segments[1];
                if (first.MaxHp != 7f) return $"segment 0 max hp {first.MaxHp}, expected 7";
                if (second.MaxHp != 11f) return $"segment 1 max hp {second.MaxHp}, expected 11";
                return null;
            });

            Check("carry.equipment-preserved", () =>
            {
                var content = LoadCarryContent();
                if (content == null) return "content load failed";
                var carry = BuildFullCarry(content, out _);
                var next = RebuildFromCarry(content, carry);
                if (next.Player.Body == null || next.Player.Body.Count != 2)
                    return $"body count {next.Player.Body?.Count ?? 0}, expected 2";

                if (next.Player.Body.Segments[0].EquipmentId != "eq_spikes")
                    return $"segment 0 equipment '{next.Player.Body.Segments[0].EquipmentId}', expected eq_spikes";
                if (next.Player.Body.Segments[1].EquipmentId != "eq_plate")
                    return $"segment 1 equipment '{next.Player.Body.Segments[1].EquipmentId}', expected eq_plate";
                // 装备被动必须跟着装备一起重建，否则换关后攻防会静默失效。
                if (next.Player.BonusAttack != 1f) return $"bonus attack {next.Player.BonusAttack}, expected 1";
                return next.Player.BonusDefense == 2f ? null : $"bonus defense {next.Player.BonusDefense}, expected 2";
            });

            Check("carry.weapon-preserved", () =>
            {
                var content = LoadCarryContent();
                if (content == null) return "content load failed";
                var carry = BuildFullCarry(content, out _);
                var next = RebuildFromCarry(content, carry);
                if (next.PlayerWeapon == null) return "player weapon was not rebuilt";
                if (next.PlayerWeapon.Def.Id != "wp_bow")
                    return $"weapon id '{next.PlayerWeapon.Def.Id}', expected wp_bow";
                return next.PlayerWeapon.Def.Kind == WeaponKind.Ranged ? null : "weapon kind was not preserved";
            });

            Check("carry.gold-and-extra-actions-preserved", () =>
            {
                var content = LoadCarryContent();
                if (content == null) return "content load failed";
                var carry = BuildFullCarry(content, out var source);
                if (source.RunGold != 17 || source.ExtraActionTurns != 3)
                    return $"source gold/turns {source.RunGold}/{source.ExtraActionTurns}, expected 17/3";

                var next = RebuildFromCarry(content, carry);
                if (next.RunGold != 17) return $"gold {next.RunGold}, expected 17";
                if (next.ExtraActionTurns != 3) return $"extra action turns {next.ExtraActionTurns}, expected 3";
                // 香蕉回合在新关卡开局就生效：基础 1 点 + 额外 1 点 = 2。
                return next.ActionsLeft == 2 ? null : $"actions {next.ActionsLeft}, expected 2";
            });

            Check("item.attack-adds-three", () =>
            {
                var content = LoadCarryContent();
                if (content == null) return "content load failed";
                var run = ItemsRun(content, new Cell(2, 2), new Cell(3, 2), "item.favicon");
                run.Pickups.Add(new Pickup("item.favicon", new Cell(4, 2)));
                var engine = new TurnEngine(run);
                var before = run.Player.Attack;

                engine.Move(Direction.Right);
                if (run.Player.Attack != before + 3f)
                    return $"attack after one item {run.Player.Attack}, expected {before + 3f}";
                if (run.ItemAttackBonus != 3) return $"item attack bonus {run.ItemAttackBonus}, expected 3";
                if (run.ItemCount("item.favicon") != 1)
                    return $"item count {run.ItemCount("item.favicon")}, expected 1";

                engine.Move(Direction.Right);
                if (run.Player.Attack != before + 6f)
                    return $"attack after two items {run.Player.Attack}, expected {before + 6f}";
                if (run.ItemAttackBonus != 6) return $"item attack bonus {run.ItemAttackBonus}, expected 6";
                if (run.ItemCount("item.favicon") != 2)
                    return $"item count {run.ItemCount("item.favicon")}, expected 2";
                return run.Pickups.Count == 0 ? null : $"pickups left {run.Pickups.Count}";
            });

            Check("item.consumables-not-in-inventory", () =>
            {
                var content = LoadCarryContent();
                if (content == null) return "content load failed";

                // 苹果/香蕉/草莓是即时消耗品：照样生效，但不应留在 ItemCounts 里；
                // 同一串拾取里放一枚永久攻击道具，用来确认它仍然计数。
                // 这里单独造一个带身体节的 RunState，保证草莓有尾巴可长。
                var board = new Board(16, 9);
                var body = new SnakeBody(new[] { new Segment(new Cell(1, 4), Direction.Right, 8f) });
                var player = new Actor("player", ActorKind.Player, new Cell(2, 4), 22f, 2f, 0f,
                    body, Direction.Right, 26f);
                var enemy = new Actor("enemy", ActorKind.Enemy, new Cell(15, 8), 6, 0, 0);
                var run = new RunState(board, player, new[] { enemy }, 1, new CombatConfig
                {
                    PlayerHp = 26f,
                    PlayerMove = 1f,
                    SegmentHp = 8f,
                    BodyLength = 2f
                }, null)
                {
                    Items = content.Items
                };
                run.Pickups.Add(new Pickup("item.apple", new Cell(3, 4)));
                run.Pickups.Add(new Pickup("item.banana", new Cell(4, 4)));
                run.Pickups.Add(new Pickup("item.strawberry", new Cell(5, 4)));
                run.Pickups.Add(new Pickup("item.favicon", new Cell(6, 4)));
                run.BeginTurn();

                var engine = new TurnEngine(run);
                var bodyBefore = run.Player.Body?.Count ?? 0;
                var attackBefore = run.Player.Attack;

                engine.Move(Direction.Right); // 苹果：回血
                engine.Move(Direction.Right); // 香蕉：额外行动
                engine.Move(Direction.Right); // 草莓：长身体
                engine.Move(Direction.Right); // 攻击徽章：永久计数

                if (run.ItemCount("item.apple") != 0) return $"apple counted as {run.ItemCount("item.apple")}";
                if (run.ItemCount("item.banana") != 0) return $"banana counted as {run.ItemCount("item.banana")}";
                if (run.ItemCount("item.strawberry") != 0)
                    return $"strawberry counted as {run.ItemCount("item.strawberry")}";
                if (run.ItemCount("item.favicon") != 1)
                    return $"favicon count {run.ItemCount("item.favicon")}, expected 1";
                if (run.ItemAttackBonus != 3) return $"item attack bonus {run.ItemAttackBonus}, expected 3";
                if (run.Player.Attack != attackBefore + 3f)
                    return $"attack {run.Player.Attack}, expected {attackBefore + 3f}";

                // 即时效果不能被“只改库存”顺手弄丢。
                if (run.Player.Hp != 26f) return $"hp {run.Player.Hp}, expected 26 after apple";
                if (run.ExtraActionTurns <= 0) return "banana buff did not apply";
                if ((run.Player.Body?.Count ?? 0) != bodyBefore + 1)
                    return $"body count {run.Player.Body?.Count ?? 0}, expected {bodyBefore + 1} after strawberry";
                return run.Pickups.Count == 0 ? null : $"pickups left {run.Pickups.Count}";
            });

            Check("carry.item-counts-and-attack-preserved", () =>
            {
                var content = LoadCarryContent();
                if (content == null) return "content load failed";
                var carry = BuildFullCarry(content, out _);
                var next = RebuildFromCarry(content, carry);
                if (next.ItemCount("item.favicon") != 2)
                    return $"item count {next.ItemCount("item.favicon")}, expected 2";
                if (next.ItemAttackBonus != 6) return $"item attack bonus {next.ItemAttackBonus}, expected 6";

                // 与“不带快照的首关”比较：新关卡必须把 6 点攻击加成重新加回 Player.Attack。
                content.Levels.TryGet("A1", out var level);
                var baseline = LevelBuilder.Create(level, content.Config, content.Weapons, 1,
                    content.Equipment, content.Items, content.Units);
                var expected = baseline.Player.Attack + 6f;
                return next.Player.Attack == expected
                    ? null
                    : $"attack {next.Player.Attack}, expected {expected}";
            });
        }

        /// <summary>加载内容；失败时返回 null，由各检查报告同一条错误。</summary>
        private static ContentBundle LoadCarryContent()
        {
            return ContentBundle.Load(_contentRootForTests, out _);
        }

        /// <summary>
        /// 构造一局“完整状态”来源：蛇头 30 上限、17.5 当前 HP；两节身体分别 7/11 上限、
        /// 受伤到 4.5/6；装备尖刺甲/铁板；武器弓；吃两枚攻击徽章；17 金币；香蕉 3 回合。
        /// </summary>
        private static RunCarry BuildFullCarry(ContentBundle content, out RunState run)
        {
            var board = new Board(16, 9);
            var first = new Segment(new Cell(1, 4), Direction.Right, 7f, "eq_spikes");
            var second = new Segment(new Cell(0, 4), Direction.Right, 11f, "eq_plate");
            first.TakeDamage(2.5f);
            second.TakeDamage(5f);

            content.Weapons.TryGet("wp_bow", out var bow);
            var player = new Actor("player", ActorKind.Player, new Cell(2, 4), 17.5f, 2f, 1f,
                new SnakeBody(new[] { first, second }), Direction.Right, 30f);
            // 留一只远处敌人，避免两回合内清层改变 RunStatus；它不会走到拾取路径上。
            var enemy = new Actor("enemy", ActorKind.Enemy, new Cell(15, 8), 6, 0, 0);
            run = new RunState(board, player, new[] { enemy }, 1, new CombatConfig
            {
                PlayerHp = 26f,
                PlayerDefense = 1f,
                PlayerMove = 1f,
                PlayerWeapon = "wp_sword",
                SegmentHp = 8f,
                BodyLength = 2f
            }, bow != null ? new WeaponState(bow) : null)
            {
                Equipment = content.Equipment,
                Items = content.Items
            };

            // 两枚攻击徽章放在蛇头右侧，用真实的移动/拾取路径叠加两次。
            run.Pickups.Add(new Pickup("item.favicon", new Cell(3, 4)));
            run.Pickups.Add(new Pickup("item.favicon", new Cell(4, 4)));
            run.BeginTurn();
            var engine = new TurnEngine(run);
            engine.Move(Direction.Right);
            engine.Move(Direction.Right);

            run.RunGold = 17;
            run.GrantExtraActions(3);
            return RunCarry.Capture(run);
        }

        /// <summary>用 A1 的新出生点按快照重建，复用与 CombatSession 相同的 LevelBuilder 入口。</summary>
        private static RunState RebuildFromCarry(ContentBundle content, RunCarry carry)
        {
            content.Levels.TryGet("A1", out var level);
            return LevelBuilder.Create(level, content.Config, content.Weapons, 1,
                content.Equipment, content.Items, content.Units, carry);
        }
    }
}

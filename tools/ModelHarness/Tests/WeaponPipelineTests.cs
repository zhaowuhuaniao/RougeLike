using System;
using System.Collections.Generic;
using System.Linq;
using Rougelike.Model;
using Rougelike.Model.Content;

namespace Rougelike.ModelHarness
{
    public static partial class SelfTest
    {
        /// <summary>
        /// 武器攻击管线自检：默认武器不变、多段命中、每段独立概率、
        /// CanAttack=false 拦截、移动触发器（每 N 步 / 确定性）与事件顺序。
        /// </summary>
        private static void WeaponPipelineTests()
        {
            Check("weapon.default-sword-single-hit", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                if (!content.Weapons.TryGet("wp_sword", out var sword)) return "wp_sword missing";

                // 默认武器没有新字段：HitCount=1、CanAttack=true、无 on-hit / triggers。
                if (!sword.CanAttack) return "default sword cannot attack";
                if (sword.HitCount != 1) return $"default sword hitCount {sword.HitCount}, expected 1";
                if (sword.OnHitEffects.Count != 0)
                    return $"default sword has {sword.OnHitEffects.Count} on-hit effect(s)";
                if (sword.Triggers.Count != 0)
                    return $"default sword has {sword.Triggers.Count} trigger(s)";

                // 走真实回合路径撞敌人：一次 Attack + 一次 Hit，伤害仍是武器 2 点。
                var run = PipelineRun(sword, 12345, new Cell(1, 1), enemyHp: 20f,
                    enemyCells: new[] { new Cell(2, 1) });
                var enemy = run.Enemies[0];
                var result = new TurnEngine(run).Move(Direction.Right);
                if (!result.Attacked) return "bump did not attack";
                if (result.DamageToEnemy != 2) return $"DamageToEnemy {result.DamageToEnemy}, expected 2";
                if (Math.Abs(enemy.Hp - 18f) > 0.001f) return $"enemy hp {enemy.Hp}, expected 18";
                if (PipelineCount(result.Events, CombatEventKind.Attack) != 1)
                    return "default sword did not emit exactly one Attack";
                if (PipelineCount(result.Events, CombatEventKind.Hit) != 1)
                    return "default sword did not emit exactly one Hit";
                if (PipelineCount(result.Events, CombatEventKind.Death) != 0)
                    return "default sword emitted a Death for a surviving enemy";
                return run.PlayerWeapon.MoveSteps == 0
                    ? null
                    : $"attack counted as a move: MoveSteps {run.PlayerWeapon.MoveSteps}";
            });

            Check("weapon.double-strike-two-hits", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                if (!content.Weapons.TryGet("wp_double_strike", out var def))
                    return "wp_double_strike missing";
                if (def.HitCount != 2) return $"hitCount {def.HitCount}, expected 2";
                if (!def.CanAttack) return "double strike cannot attack";
                if (def.OnHitEffects.Count != 1) return $"on-hit effects {def.OnHitEffects.Count}, expected 1";
                var onHit = def.OnHitEffects[0];
                if (onHit.Type != EffectTypes.Damage || onHit.ChancePercent != 50 ||
                    onHit.Target != EffectTarget.Target || onHit.Trigger != EffectTrigger.OnHit)
                    return "double strike on-hit effect is not damage 50% on the attacked target";

                // 固定 seed：两次独立重建的结算得到同样的命中段数与总伤害。
                var first = ResolveDoubleStrike(def, 777);
                var second = ResolveDoubleStrike(def, 777);
                if (first.Result.Hits.Count != second.Result.Hits.Count)
                    return $"same seed hit counts differ: {first.Result.Hits.Count} vs {second.Result.Hits.Count}";
                if (first.Result.TotalDamage != second.Result.TotalDamage)
                    return $"same seed damage differs: {first.Result.TotalDamage} vs {second.Result.TotalDamage}";

                // 把概率拉到 100% 后，两段都落地：段号 0/1，总伤害 4。
                var sure = ResolveDoubleStrike(DoubleStrikeDef(100), 777);
                if (sure.Result.Hits.Count != 2) return $"guaranteed hits {sure.Result.Hits.Count}, expected 2";
                if (sure.Result.Hits[0].HitIndex != 0 || sure.Result.Hits[1].HitIndex != 1)
                    return "hit indices are not 0,1 in order";
                if (sure.Result.TotalDamage != 4) return $"total damage {sure.Result.TotalDamage}, expected 4";
                return Math.Abs(sure.Enemy.Hp - 16f) < 0.001f
                    ? null
                    : $"enemy hp {sure.Enemy.Hp}, expected 16";
            });

            Check("weapon.double-strike-chance-per-hit", () =>
            {
                // 0%：两段都不命中，不掉血、不发 Hit。
                var never = ResolveDoubleStrike(DoubleStrikeDef(0), 5);
                if (never.Result.Hits.Count != 0) return $"0% landed {never.Result.Hits.Count} hit(s)";
                if (PipelineCount(never.Events, CombatEventKind.Hit) != 0) return "0% emitted a Hit event";
                if (Math.Abs(never.Enemy.Hp - 20f) > 0.001f) return $"0% changed hp to {never.Enemy.Hp}";

                // 100%：两段都命中。
                var always = ResolveDoubleStrike(DoubleStrikeDef(100), 5);
                if (always.Result.Hits.Count != 2) return $"100% landed {always.Result.Hits.Count} hit(s)";
                if (always.Result.TotalDamage != 4) return $"100% damage {always.Result.TotalDamage}, expected 4";

                // 50%：两段各用一条子流。若两段共用一次判定，永远只会是 0 或 2 段；
                // 在多个 seed 中必须出现“恰好 1 段命中”，才证明两下独立。
                var sawSingle = false;
                for (var seed = 1; seed <= 64; seed++)
                {
                    var run = ResolveDoubleStrike(DoubleStrikeDef(50), seed);
                    var count = run.Result.Hits.Count;
                    if (count < 0 || count > 2) return $"seed {seed}: impossible hit count {count}";
                    if (count == 1) sawSingle = true;
                }
                return sawSingle ? null : "two hits never split across 64 seeds (chance is not rolled per hit)";
            });

            Check("weapon.can-attack-false-blocks", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                if (!content.Weapons.TryGet("wp_step_bolt", out var def)) return "wp_step_bolt missing";
                if (def.CanAttack) return "wp_step_bolt should have canAttack=false";
                if (def.Kind != WeaponKind.Melee) return $"wp_step_bolt kind {def.Kind}, expected melee";

                var run = PipelineRun(def, 12345, new Cell(1, 1), enemyHp: 20f,
                    enemyCells: new[] { new Cell(2, 1) });
                var enemy = run.Enemies[0];
                var result = new TurnEngine(run).Move(Direction.Right);

                if (result.Attacked) return "canAttack=false still attacked";
                if (result.Moved) return "canAttack=false moved into the enemy";
                if (run.Player.Position != new Cell(1, 1)) return $"player moved to {run.Player.Position}";
                if (run.Player.Facing != Direction.Right) return $"player facing {run.Player.Facing}, expected Right";
                if (run.ActionsLeft != 1) return $"actions left {run.ActionsLeft}, expected 1";
                if (run.Turn != 0) return $"turn advanced to {run.Turn}, expected 0";
                if (Math.Abs(enemy.Hp - 20f) > 0.001f) return $"enemy hp {enemy.Hp}, expected 20";
                if (PipelineCount(result.Events, CombatEventKind.Attack) != 0) return "blocked bump emitted Attack";
                if (PipelineCount(result.Events, CombatEventKind.Hit) != 0) return "blocked bump emitted Hit";
                if (PipelineCount(result.Events, CombatEventKind.Death) != 0) return "blocked bump emitted Death";
                return run.Status == RunStatus.Playing ? null : $"status {run.Status}";
            });

            Check("weapon.move-trigger-every-two", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                if (!content.Weapons.TryGet("wp_step_bolt", out var def)) return "wp_step_bolt missing";
                if (def.Triggers.Count != 1) return $"triggers {def.Triggers.Count}, expected 1";
                var trigger = def.Triggers[0];
                if (trigger.On != EffectTrigger.OnMove || trigger.Every != 2)
                    return $"trigger on={trigger.On} every={trigger.Every}, expected move/2";
                if (trigger.Effects.Count != 1) return $"trigger effects {trigger.Effects.Count}, expected 1";
                var effect = trigger.Effects[0];
                if (effect.Type != EffectTypes.Damage || effect.Target != EffectTarget.RandomEnemy ||
                    effect.Amount != 3 || effect.Trigger != EffectTrigger.OnMove)
                    return "move trigger effect is not damage 3 to a random enemy on move";

                var run = PipelineRun(def, 12345, new Cell(1, 1), enemyHp: 20f,
                    enemyCells: new[] { new Cell(5, 3) });
                run.Enemies[0].MoveSpeed = 0;
                var enemy = run.Enemies[0];
                var engine = new TurnEngine(run);

                // 第 1 步：计数 +1，但不触发。
                var first = engine.Move(Direction.Right);
                if (!first.Moved) return "first move did not happen";
                if (run.PlayerWeapon.MoveSteps != 1) return $"MoveSteps {run.PlayerWeapon.MoveSteps}, expected 1";
                if (Math.Abs(enemy.Hp - 20f) > 0.001f) return $"first step triggered damage: hp {enemy.Hp}";
                if (PipelineCount(first.Events, CombatEventKind.Hit) != 0) return "first step emitted a Hit";

                // 第 2 步：计数 +1 且整除 Every，随机敌人吃 3 点伤害。
                var second = engine.Move(Direction.Right);
                if (!second.Moved) return "second move did not happen";
                if (run.PlayerWeapon.MoveSteps != 2) return $"MoveSteps {run.PlayerWeapon.MoveSteps}, expected 2";
                if (Math.Abs(enemy.Hp - 17f) > 0.001f) return $"second step hp {enemy.Hp}, expected 17";
                var hits = second.Events.Where(e => e.Kind == CombatEventKind.Hit).ToList();
                if (hits.Count != 1) return $"second step emitted {hits.Count} Hit(s), expected 1";
                if (hits[0].ActorId != enemy.Id || hits[0].Amount != 3)
                    return $"trigger Hit {hits[0].ActorId}/{hits[0].Amount}, expected {enemy.Id}/3";

                // 第 3 步：计数 +1，但 3 不被 2 整除，不再触发。
                var third = engine.Move(Direction.Right);
                if (!third.Moved) return "third move did not happen";
                if (run.PlayerWeapon.MoveSteps != 3) return $"MoveSteps {run.PlayerWeapon.MoveSteps}, expected 3";
                return Math.Abs(enemy.Hp - 17f) < 0.001f ? null : $"third step triggered damage: hp {enemy.Hp}";
            });

            Check("weapon.move-trigger-deterministic", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;
                if (!content.Weapons.TryGet("wp_step_bolt", out var def)) return "wp_step_bolt missing";

                // 两个存活敌人，随机目标才有选择空间；同 seed 必须连续两次选同一个。
                var first = MoveTwice(def, 4242);
                var second = MoveTwice(def, 4242);
                if (first.Damaged.Count != 1) return $"first run damaged {first.Damaged.Count} enemies, expected 1";
                if (second.Damaged.Count != 1) return $"second run damaged {second.Damaged.Count} enemies, expected 1";
                if (first.Damaged[0].Id != second.Damaged[0].Id)
                    return $"same seed chose {first.Damaged[0].Id} vs {second.Damaged[0].Id}";
                if (Math.Abs(first.Damaged[0].Hp - second.Damaged[0].Hp) > 0.001f)
                    return $"same seed damage differs: {first.Damaged[0].Hp} vs {second.Damaged[0].Hp}";
                return first.HitIds.SequenceEqual(second.HitIds)
                    ? null
                    : $"same seed Hit order differs: {string.Join(",", first.HitIds)} vs {string.Join(",", second.HitIds)}";
            });

            Check("weapon.attack-events-order", () =>
            {
                // 两段必定命中：事件只能是 Attack, Hit, Hit，且 Hit 顺序与 Hits 段号一致。
                var run = PipelineRun(DoubleStrikeDef(100), 9, new Cell(1, 1), enemyHp: 20f,
                    enemyCells: new[] { new Cell(2, 1) });
                var events = new List<CombatEvent>();
                var result = WeaponService.ResolveMelee(run, run.Player, run.Enemies[0],
                    run.PlayerWeapon, run.Turn, events.Add);
                if (result.Hits.Count != 2) return $"hits {result.Hits.Count}, expected 2";
                if (events.Count != 3) return $"events {events.Count}, expected Attack + 2 Hit";
                if (events[0].Kind != CombatEventKind.Attack || events[0].TargetId != run.Enemies[0].Id)
                    return $"first event {events[0].Kind}/{events[0].TargetId}, expected Attack on the enemy";
                if (events[1].Kind != CombatEventKind.Hit || events[1].Amount != result.Hits[0].Damage)
                    return $"second event {events[1].Kind}/{events[1].Amount}, expected Hit {result.Hits[0].Damage}";
                if (events[2].Kind != CombatEventKind.Hit || events[2].Amount != result.Hits[1].Damage)
                    return $"third event {events[2].Kind}/{events[2].Amount}, expected Hit {result.Hits[1].Damage}";
                if (PipelineCount(events, CombatEventKind.Attack) != 1) return "emitted more than one Attack";

                // 一击致死：Death 紧跟造成击杀的那条 Hit，且不再有第二段。
                var killRun = PipelineRun(DoubleStrikeDef(100), 9, new Cell(1, 1), enemyHp: 2f,
                    enemyCells: new[] { new Cell(2, 1) });
                var killEvents = new List<CombatEvent>();
                var kill = WeaponService.ResolveMelee(killRun, killRun.Player, killRun.Enemies[0],
                    killRun.PlayerWeapon, killRun.Turn, killEvents.Add);
                if (!kill.Killed) return "killing blow was not reported as Killed";
                if (kill.Hits.Count != 1) return $"killing run hits {kill.Hits.Count}, expected 1";
                if (killEvents.Count != 3) return $"killing run events {killEvents.Count}, expected Attack/Hit/Death";
                if (killEvents[0].Kind != CombatEventKind.Attack ||
                    killEvents[1].Kind != CombatEventKind.Hit ||
                    killEvents[2].Kind != CombatEventKind.Death)
                    return $"killing order {killEvents[0].Kind},{killEvents[1].Kind},{killEvents[2].Kind}";
                return killEvents[2].ActorId == killRun.Enemies[0].Id
                    ? null
                    : $"Death actor {killEvents[2].ActorId}, expected the enemy";
            });
        }

        /// <summary>构造一条固定 seed 的双段攻击武器定义；chance 控制每段命中概率。</summary>
        private static WeaponDef DoubleStrikeDef(int chance)
        {
            return new WeaponDef
            {
                Id = "test_double_strike",
                NameKey = "weapon.doubleStrike",
                Kind = WeaponKind.Melee,
                Damage = 2,
                Cooldown = 0,
                Range = 1,
                HitCount = 2,
                OnHitEffects = new[]
                {
                    new EffectDef
                    {
                        Id = "test_double_strike.hit",
                        Type = EffectTypes.Damage,
                        Trigger = EffectTrigger.OnHit,
                        Target = EffectTarget.Target,
                        ChancePercent = chance
                    }
                }
            };
        }

        /// <summary>对一条双段武器直接结算一次攻击，返回结果、目标与事件。</summary>
        private static (WeaponAttackResult Result, Actor Enemy, List<CombatEvent> Events) ResolveDoubleStrike(
            WeaponDef def, int seed)
        {
            var run = PipelineRun(def, seed, new Cell(1, 1), enemyHp: 20f,
                enemyCells: new[] { new Cell(2, 1) });
            var events = new List<CombatEvent>();
            var result = WeaponService.ResolveMelee(run, run.Player, run.Enemies[0],
                run.PlayerWeapon, run.Turn, events.Add);
            return (result, run.Enemies[0], events);
        }

        /// <summary>用两格远的两个静止敌人走两步，收集被打掉血的敌人与 Hit 顺序。</summary>
        private static (List<Actor> Damaged, List<string> HitIds) MoveTwice(WeaponDef def, int seed)
        {
            var run = PipelineRun(def, seed, new Cell(1, 1), enemyHp: 20f,
                enemyCells: new[] { new Cell(5, 3), new Cell(6, 4) });
            foreach (var enemy in run.Enemies) enemy.MoveSpeed = 0;
            var engine = new TurnEngine(run);
            engine.Move(Direction.Right);
            var second = engine.Move(Direction.Right);

            var damaged = run.Enemies.Where(enemy => enemy.Hp < 20f).ToList();
            var hitIds = second.Events
                .Where(combatEvent => combatEvent.Kind == CombatEventKind.Hit)
                .Select(combatEvent => combatEvent.ActorId)
                .ToList();
            return (damaged, hitIds);
        }

        /// <summary>构造一个小局：玩家在本方格，敌人按给定格摆放且默认静止、20 血。</summary>
        private static RunState PipelineRun(WeaponDef def, int seed, Cell playerAt, float playerHp = 26f,
            float enemyHp = 20f, Cell[] enemyCells = null)
        {
            var board = new Board(8, 6);
            var attack = def?.Damage ?? 2;
            var player = new Actor("player", ActorKind.Player, playerAt, playerHp, attack, 0,
                null, Direction.Right);
            var enemies = new List<Actor>();
            if (enemyCells != null)
            {
                for (var i = 0; i < enemyCells.Length; i++)
                {
                    enemies.Add(new Actor($"enemy_{i}", ActorKind.Enemy, enemyCells[i], enemyHp, 2, 0)
                    {
                        MoveSpeed = 0
                    });
                }
            }

            var weapon = def != null ? new WeaponState(def) : null;
            var run = new RunState(board, player, enemies, seed, new CombatConfig(), weapon);
            run.BeginTurn();
            return run;
        }

        /// <summary>统计本回合事件里的某种类型条数。</summary>
        private static int PipelineCount(IReadOnlyList<CombatEvent> events, CombatEventKind kind)
        {
            var count = 0;
            foreach (var combatEvent in events)
                if (combatEvent.Kind == kind) count++;
            return count;
        }
    }
}

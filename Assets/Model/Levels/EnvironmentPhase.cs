using System;
using System.Collections.Generic;
using Rougelike.Model.Ai;

namespace Rougelike.Model
{
    public sealed partial class TurnEngine
    {
        /// <summary>
        /// 怪物阶段：每个敌人按固定顺序结算——先累加移动点；蓄力中的敌人只倒计时、
        /// 到期出手并进入后摇；后摇中的敌人待机并递减剩余阶段；其余敌人先决策再执行。
        /// 敌人本回合没有真正走格且能打到玩家时，本阶段直接起手蓄力；
        /// 刚走完一格进入射程时，本阶段不蓄力，下一阶段站着不动才起手。
        /// 返回本阶段对玩家造成的即时伤害。
        /// </summary>
        private int RunMonsterPhase()
        {
            var damageToPlayer = 0;
            foreach (var enemy in _run.Enemies)
            {
                if (!enemy.IsAlive) continue;
                // 冷却每回合（怪物阶段开头）统一 -1：cooldown = N 表示接下来 N 个回合该技能不可用。
                foreach (var key in new List<string>(enemy.SkillCooldowns.Keys))
                    if (enemy.SkillCooldowns[key] > 0) enemy.SkillCooldowns[key]--;

                AccrueMovePoints(enemy);

                if (enemy.IsCharging)
                {
                    damageToPlayer += ResolveCharge(enemy);
                    continue;
                }

                if (enemy.RecoverTurns > 0)
                {
                    TickRecovery(enemy);
                    continue;
                }

                var intent = enemy.Behavior != null
                    ? BtRunner.Tick(enemy.Behavior, new BtContext(_run, enemy, _run.Turn))
                    : LegacyIntent(enemy);
                damageToPlayer += ApplyIntent(enemy, intent);
            }

            return damageToPlayer;
        }

        /// <summary>
        /// 环境阶段：敌方子弹每回合推进一格（身体先于蛇头挡弹）。
        /// 未来的陷阱、毒雾、增援也按顺序在这个方法里结算。
        /// </summary>
        private int RunEnvironmentPhase()
        {
            return AdvanceEnemyBullets();
        }

        /// <summary>
        /// 移动点数累加器：每个环境阶段加一次 moveSpeed，最多存一格，
        /// 所以 0.5 的单位两回合才走一格，且不会因为蓄力/后摇囤出多步。
        /// 真正走格时由 TryMoveEnemy 扣 1。
        /// </summary>
        private static void AccrueMovePoints(Actor enemy)
        {
            if (enemy.MoveSpeed <= 0) return;
            enemy.MovePoints = Math.Min(1.0, enemy.MovePoints + enemy.MoveSpeed);
        }

        /// <summary>蓄力倒计时；归零时清预警、出手，并进入后摇（不再立刻续蓄力）。</summary>
        private int ResolveCharge(Actor enemy)
        {
            enemy.Intent = enemy.ChargeRemaining == 1 ? EnemyIntent.Attack : EnemyIntent.Charge;
            enemy.ChargeRemaining--;
            if (enemy.ChargeRemaining > 0) return 0;

            // 出手一定先清掉预警方向；后摇期间也保持为空。
            enemy.TelegraphDirection = null;
            var damage = FireEnemyWeapon(enemy);
            BeginRecovery(enemy);
            return damage;
        }

        /// <summary>
        /// 开始（或续接）一次蓄力：剩余环境阶段数来自 CombatConfig.EnemyChargeTurns，
        /// 同时写入意图与预警方向。后摇期间禁止起手。
        /// </summary>
        private void StartCharge(Actor enemy)
        {
            if (enemy.RecoverTurns > 0) return;
            enemy.ChargeRemaining = _run.Combat?.EnemyChargeTurns ?? 1;
            if (enemy.ChargeRemaining < 1) enemy.ChargeRemaining = 1;
            enemy.Intent = EnemyIntent.Charge;
            enemy.TelegraphDirection = EnemyTargeting.TelegraphDirection(_run, enemy);
        }

        /// <summary>
        /// 后摇：每个环境阶段递减 1；期间不移动、不蓄力，预警方向保持为空。
        /// 计数归零的下一阶段才重新决策，因此 recovery N 恰好是 N 个待机阶段。
        /// </summary>
        private void TickRecovery(Actor enemy)
        {
            enemy.Intent = EnemyIntent.Recover;
            enemy.TelegraphDirection = null;
            if (enemy.RecoverTurns > 0) enemy.RecoverTurns--;
        }

        /// <summary>出手（命中或落空都算）后进入后摇：接下来 recovery 个环境阶段待机。</summary>
        private void BeginRecovery(Actor enemy)
        {
            enemy.ChargeRemaining = 0;
            enemy.TelegraphDirection = null;
            enemy.RecoverTurns = Math.Max(0, enemy.Recovery);
            enemy.Intent = enemy.RecoverTurns > 0 ? EnemyIntent.Recover : EnemyIntent.Idle;
        }

        /// <summary>引入 AI 之前的旧规则：能蓄力就准备蓄力，否则走一步。</summary>
        private Intent LegacyIntent(Actor enemy)
            => EnemyTargeting.CanHitPlayer(_run, enemy) ? Intent.Charge() : Intent.Move();

        /// <summary>决策转化为游戏状态变更的唯一位置。</summary>
        private int ApplyIntent(Actor enemy, Intent intent)
        {
            switch (intent.Kind)
            {
                case EnemyIntent.Charge:
                    if (!EnemyTargeting.CanHitPlayer(_run, enemy))
                    {
                        enemy.Intent = EnemyIntent.Idle;
                        enemy.TelegraphDirection = null;
                        return 0;
                    }
                    StartCharge(enemy);
                    RecordSkill(enemy, intent);
                    return 0;

                case EnemyIntent.Attack:
                {
                    if (enemy.Weapon == null || !enemy.Weapon.Ready)
                    {
                        enemy.Intent = EnemyIntent.Idle;
                        return 0;
                    }
                    enemy.Intent = EnemyIntent.Attack;
                    RecordSkill(enemy, intent);
                    var damage = FireEnemyWeapon(enemy);
                    // 出手后一律进入后摇，不再“打完仍能打到就当场续蓄力”。
                    BeginRecovery(enemy);
                    return damage;
                }

                case EnemyIntent.Move:
                {
                    enemy.Intent = EnemyIntent.Move;
                    var moved = TryMoveEnemy(enemy);
                    RecordSkill(enemy, intent);
                    // 只有真正走了一格才算“本回合移动过”：此时本阶段不蓄力，
                    // 下一阶段站着不动且能打到玩家才起手。
                    // 点数不足或被挡住而没走成，则等同站定，本阶段直接起手。
                    if (!moved && EnemyTargeting.CanHitPlayer(_run, enemy)) StartCharge(enemy);
                    return 0;
                }

                default:
                    enemy.Intent = EnemyIntent.Idle;
                    enemy.TelegraphDirection = null;
                    RecordSkill(enemy, intent);
                    return 0;
            }
        }

        /// <summary>只有移动点攒满 1 才尝试走一格；返回是否真的改变了位置。</summary>
        private bool TryMoveEnemy(Actor enemy)
        {
            if (enemy.MovePoints < 1.0) return false;
            var step = EnemyTargeting.NextStepTowardPlayer(_run, enemy);
            if (!step.HasValue || !EnemyTargeting.CanPlace(_run, enemy, step.Value)) return false;
            var from = enemy.Position;
            enemy.Position = step.Value;
            enemy.MovePoints -= 1.0;
            return enemy.Position != from;
        }

        /// <summary>
        /// 记录一次技能触发：连续计数只统计“当前技能连环使用”，其他技能归零；
        /// 若技能配置了冷却则写入冷却表，并累加本局技能使用统计供结算/调试读取。
        /// 冷却在怪物阶段开头每回合统一递减。
        /// </summary>
        private void RecordSkill(Actor enemy, Intent intent)
        {
            var id = intent.SkillId;
            if (string.IsNullOrEmpty(id)) return;

            // 换了别的技能就说明“连续”中断，先把其他技能的连续计数清零。
            foreach (var key in new List<string>(enemy.SkillConsecutive.Keys))
                if (key != id) enemy.SkillConsecutive[key] = 0;
            // 同一个技能连续第 N 次触发；配置了上限时，MaxConsecutive 门据此拦住连环使用。
            enemy.SkillConsecutive[id] = enemy.SkillConsecutive.TryGetValue(id, out var used) ? used + 1 : 1;

            if (SkillRegistry.TryGet(id, out var def) && def.Cooldown > 0)
                enemy.SkillCooldowns[id] = def.Cooldown;

            _run.SkillUses.TryGetValue(id, out var count);
            _run.SkillUses[id] = count + 1;
        }

        /// <summary>
        /// 敌人出手：贴身就按近战结算（打身体走 SnakeBody，打蛇头走 Actor），
        /// 否则朝目标玩家格发射一颗每回合前进一格的敌弹。
        /// 命中或落空都会记录一次 Attack 事件，后摇由调用方统一进入。
        /// </summary>
        private int FireEnemyWeapon(Actor enemy)
        {
            var weapon = enemy.Weapon;
            if (weapon == null) return 0;

            weapon.Consume();
            if (!EnemyTargeting.TryFindAttackTarget(_run, enemy, out var target))
            {
                // 落空也是一次出手：只记录“谁出手”，没有目标与目标格。
                Emit(CombatEvent.Attack(enemy.Id, null, null));
                return 0;
            }

            var targetId = target == _run.Player.Position ? _run.Player.Id : "player.body";
            Emit(CombatEvent.Attack(enemy.Id, targetId, target));

            if (EnemyTargeting.IsCellAdjacentToEnemy(enemy, target))
            {
                if (target == _run.Player.Position)
                {
                    // 蛇头：按原规则减玩家防御，最低 1 点；头部的平衡不变。
                    var damage = enemy.DamageAgainst(_run.Player);
                    var applied = _run.Player.TakeDamage(damage);
                    var appliedToHead = (int)Math.Round(applied, MidpointRounding.AwayFromZero);
                    Emit(CombatEvent.Hit(_run.Player.Id, enemy.Id, appliedToHead, target));
                    if (applied > 0f && !_run.Player.IsAlive) Emit(CombatEvent.Death(_run.Player.Id));
                    return appliedToHead;
                }

                // 身体节：每节只有独立 HP，没有防御字段（等价于防御 0），
                // 所以直接吃敌人的有效攻击，不能借蛇头的防御减伤；
                // 否则攻击 2 打身体只掉 1，8 血要挨很多下。
                // 有效攻击是 float，在最终伤害处取整；最低 1 点保底与打蛇头一致。
                var bodyDamage = Math.Max(1, (int)Math.Round(enemy.EffectiveAttack, MidpointRounding.AwayFromZero));
                var body = _run.Player.Body;
                if (body == null) return 0;
                var before = body.Count;
                var appliedFloat = body.DamageAt(target, bodyDamage, area: false);
                if (appliedFloat <= 0) return 0;
                var appliedToBody = (int)Math.Round(appliedFloat);
                Emit(CombatEvent.Hit("player.body", enemy.Id, appliedToBody, target));
                _run.Drops.AddRange(body.RemoveDead());
                if (body.Count < before) Emit(CombatEvent.Death("player.body"));
                return appliedToBody;
            }

            var direction = EnemyTargeting.AxisDirection(enemy.Position, target);
            if (direction == null) return 0;
            _run.EnemyBullets.Add(new EnemyBullet(enemy.Position, direction.Value, weapon.Def.Damage,
                weapon.Def.Range, enemy.Id));
            Emit(CombatEvent.ShotFired(enemy.Id, enemy.Position, target));
            return 0;
        }

        /// <summary>敌方子弹每回合飞一格；身体节会先于蛇头吸收一次命中。</summary>
        public int AdvanceEnemyBullets()
        {
            var damageToPlayer = 0;
            for (var i = _run.EnemyBullets.Count - 1; i >= 0; i--)
            {
                var bullet = _run.EnemyBullets[i];
                if (bullet.Advance(_run.Board))
                {
                    _run.EnemyBullets.RemoveAt(i);
                    continue;
                }

                if (bullet.Position == _run.Player.Position)
                {
                    var applied = _run.Player.TakeDamage(bullet.Damage);
                    var appliedToHead = (int)Math.Round(applied, MidpointRounding.AwayFromZero);
                    Emit(CombatEvent.Hit(_run.Player.Id, bullet.OwnerId, appliedToHead, bullet.Position));
                    if (applied > 0f && !_run.Player.IsAlive) Emit(CombatEvent.Death(_run.Player.Id));
                    damageToPlayer += appliedToHead;
                    _run.EnemyBullets.RemoveAt(i);
                    continue;
                }

                var body = _run.Player.Body;
                if (body == null) continue;
                var before = body.Count;
                // 敌弹直接用 bullet.Damage：子弹伤害本来就不减防御，
                // 身体节也没有防御字段，所以这里同样不经过玩家防御。
                var appliedFloat = body.DamageAt(bullet.Position, bullet.Damage, area: false);
                if (appliedFloat <= 0) continue;
                var appliedToBody = (int)Math.Round(appliedFloat);
                Emit(CombatEvent.Hit("player.body", bullet.OwnerId, appliedToBody, bullet.Position));
                damageToPlayer += appliedToBody;
                _run.Drops.AddRange(body.RemoveDead());
                if (body.Count < before) Emit(CombatEvent.Death("player.body"));
                _run.EnemyBullets.RemoveAt(i);
            }
            return damageToPlayer;
        }
    }
}

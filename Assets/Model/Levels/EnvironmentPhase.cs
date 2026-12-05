using System;
using System.Collections.Generic;
using Rougelike.Model.Ai;

namespace Rougelike.Model
{
    public sealed partial class TurnEngine
    {
        /// <summary>
        /// 每个环境阶段：蓄力中的敌人只倒计时、不移动，到期就出手；
        /// 其余敌人先决策再执行。能打到玩家就起手蓄力，否则朝最近玩家格走一步，
        /// 走完立刻重新判定，进射程就当场起手。出手后仍能打到则无缝续蓄力。
        /// </summary>
        private int ResolveEnvironment()
        {
            var damageToPlayer = 0;
            foreach (var enemy in _run.Enemies)
            {
                if (!enemy.IsAlive) continue;
                foreach (var key in new List<string>(enemy.SkillCooldowns.Keys))
                    if (enemy.SkillCooldowns[key] > 0) enemy.SkillCooldowns[key]--;

                if (enemy.IsCharging)
                {
                    damageToPlayer += ResolveCharge(enemy);
                    continue;
                }

                var intent = enemy.Behavior != null
                    ? BtRunner.Tick(enemy.Behavior, new BtContext(_run, enemy, _run.Turn))
                    : LegacyIntent(enemy);
                damageToPlayer += ApplyIntent(enemy, intent);
            }

            damageToPlayer += AdvanceEnemyBullets();
            return damageToPlayer;
        }

        /// <summary>蓄力倒计时；归零时清预警、出手，并判断是否立刻续蓄力。</summary>
        private int ResolveCharge(Actor enemy)
        {
            enemy.Intent = enemy.ChargeRemaining == 1 ? EnemyIntent.Attack : EnemyIntent.Charge;
            enemy.ChargeRemaining--;
            if (enemy.ChargeRemaining > 0) return 0;

            // 出手一定先清掉预警方向；落空且再也够不着时就保持为空。
            enemy.TelegraphDirection = null;
            var damage = FireEnemyWeapon(enemy);
            if (EnemyTargeting.CanHitPlayer(_run, enemy)) StartCharge(enemy);
            return damage;
        }

        /// <summary>
        /// 开始（或续接）一次蓄力：剩余环境阶段数来自 CombatConfig.EnemyChargeTurns，
        /// 同时写入意图与预警方向。起手、续蓄力、移动后判定都走这里。
        /// </summary>
        private void StartCharge(Actor enemy)
        {
            enemy.ChargeRemaining = _run.Combat?.EnemyChargeTurns ?? 1;
            if (enemy.ChargeRemaining < 1) enemy.ChargeRemaining = 1;
            enemy.Intent = EnemyIntent.Charge;
            enemy.TelegraphDirection = EnemyTargeting.TelegraphDirection(_run, enemy);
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
                    enemy.TelegraphDirection = null;
                    RecordSkill(enemy, intent);
                    var damage = FireEnemyWeapon(enemy);
                    // 打完还够得着就当场续蓄力，避免“打完空走”一回合。
                    if (EnemyTargeting.CanHitPlayer(_run, enemy)) StartCharge(enemy);
                    return damage;
                }

                case EnemyIntent.Move:
                    enemy.Intent = EnemyIntent.Move;
                    MoveEnemy(enemy);
                    // 这一步刚好走进射程时，同一次环境阶段就起手蓄力，不等下一回合。
                    if (EnemyTargeting.CanHitPlayer(_run, enemy)) StartCharge(enemy);
                    RecordSkill(enemy, intent);
                    return 0;

                default:
                    enemy.Intent = EnemyIntent.Idle;
                    RecordSkill(enemy, intent);
                    return 0;
            }
        }

        private void MoveEnemy(Actor enemy)
        {
            var step = EnemyTargeting.NextStepTowardPlayer(_run, enemy);
            if (step.HasValue && EnemyTargeting.CanPlace(_run, enemy, step.Value)) enemy.Position = step.Value;
        }

        private void RecordSkill(Actor enemy, Intent intent)
        {
            var id = intent.SkillId;
            if (string.IsNullOrEmpty(id)) return;

            foreach (var key in new List<string>(enemy.SkillConsecutive.Keys))
                if (key != id) enemy.SkillConsecutive[key] = 0;
            enemy.SkillConsecutive[id] = enemy.SkillConsecutive.TryGetValue(id, out var used) ? used + 1 : 1;

            if (SkillRegistry.TryGet(id, out var def) && def.Cooldown > 0)
                enemy.SkillCooldowns[id] = def.Cooldown;

            _run.SkillUses.TryGetValue(id, out var count);
            _run.SkillUses[id] = count + 1;
        }

        /// <summary>
        /// 敌人出手：贴身就按近战结算（打身体走 SnakeBody，打蛇头走 Actor），
        /// 否则朝目标玩家格发射一颗每回合前进一格的敌弹。
        /// </summary>
        private int FireEnemyWeapon(Actor enemy)
        {
            var weapon = enemy.Weapon;
            if (weapon == null) return 0;

            weapon.Consume();
            if (!EnemyTargeting.TryFindAttackTarget(_run, enemy, out var target)) return 0;

            if (EnemyTargeting.IsCellAdjacentToEnemy(enemy, target))
            {
                if (target == _run.Player.Position)
                    return _run.Player.TakeDamage(enemy.DamageAgainst(_run.Player));

                var body = _run.Player.Body;
                if (body == null) return 0;
                var applied = body.DamageAt(target, enemy.DamageAgainst(_run.Player), area: false);
                if (applied <= 0) return 0;
                _run.Drops.AddRange(body.RemoveDead());
                return (int)Math.Round(applied);
            }

            var direction = EnemyTargeting.AxisDirection(enemy.Position, target);
            if (direction == null) return 0;
            _run.EnemyBullets.Add(new EnemyBullet(enemy.Position, direction.Value, weapon.Def.Damage, weapon.Def.Range));
            return 0;
        }

        /// <summary>敌方子弹每回合飞一格；身体节段会先于蛇头吸收一次命中。</summary>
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
                    damageToPlayer += _run.Player.TakeDamage(bullet.Damage);
                    _run.EnemyBullets.RemoveAt(i);
                    continue;
                }

                var body = _run.Player.Body;
                if (body == null) continue;
                var applied = body.DamageAt(bullet.Position, bullet.Damage, area: false);
                if (applied <= 0) continue;
                damageToPlayer += (int)Math.Round(applied);
                _run.Drops.AddRange(body.RemoveDead());
                _run.EnemyBullets.RemoveAt(i);
            }
            return damageToPlayer;
        }
    }
}

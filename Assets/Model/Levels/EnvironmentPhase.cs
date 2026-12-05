using System;
using System.Collections.Generic;
using Rougelike.Model.Ai;

namespace Rougelike.Model
{
    public sealed partial class TurnEngine
    {
        /// <summary>
        /// E0：开始蓄力（不移动、不造成伤害）。E1：继续蓄力。E2：开火，命中或落空。
        /// 出手后立刻重新判断，仍能打到就无缝接上下一轮蓄力；
        /// 打不到玩家的敌人才会朝最近的一格玩家占位走一步。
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
                    enemy.Intent = enemy.ChargeRemaining == 1 ? EnemyIntent.Attack : EnemyIntent.Charge;
                    enemy.ChargeRemaining--;
                    if (enemy.ChargeRemaining == 0)
                    {
                        damageToPlayer += FireEnemyWeapon(enemy);

                        // 打完仍在射程/贴身范围内就立即重新蓄力，避免空走一回合。
                        if (EnemyTargeting.CanHitPlayer(_run, enemy))
                        {
                            enemy.ChargeRemaining = 2;
                            enemy.Intent = EnemyIntent.Charge;
                        }
                    }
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

        /// <summary>引入 AI 之前的旧规则：能蓄力就准备两回合蓄力，否则走一步。</summary>
        private Intent LegacyIntent(Actor enemy)
            => EnemyTargeting.CanHitPlayer(_run, enemy) ? Intent.Charge() : Intent.Move();

        /// <summary>决策转化为游戏状态变更的唯一位置。</summary>
        private int ApplyIntent(Actor enemy, Intent intent)
        {
            switch (intent.Kind)
            {
                case EnemyIntent.Charge:
                    if (!EnemyTargeting.CanHitPlayer(_run, enemy)) { enemy.Intent = EnemyIntent.Idle; return 0; }
                    enemy.ChargeRemaining = 2;
                    enemy.Intent = EnemyIntent.Charge;
                    RecordSkill(enemy, intent);
                    return 0;

                case EnemyIntent.Attack:
                    if (enemy.Weapon == null || !enemy.Weapon.Ready) { enemy.Intent = EnemyIntent.Idle; return 0; }
                    enemy.Intent = EnemyIntent.Attack;
                    RecordSkill(enemy, intent);
                    return FireEnemyWeapon(enemy);

                case EnemyIntent.Move:
                    enemy.Intent = EnemyIntent.Move;
                    MoveEnemy(enemy);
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

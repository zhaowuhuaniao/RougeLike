using System;
using System.Collections.Generic;
using Rougelike.Model.Ai;

namespace Rougelike.Model
{
    public sealed partial class TurnEngine
    {
        /// <summary>
        /// E0：开始蓄力（不移动、不造成伤害）。E1：继续蓄力。E2：开火，命中或落空。
        /// 本回合无法近身或蓄力的敌人会朝玩家沿 BFS 走一步。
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
                    if (enemy.ChargeRemaining == 0) damageToPlayer += FireEnemyWeapon(enemy);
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

        /// <summary>Boss 只有在其 size x size 足迹全部空闲时才能移动。</summary>
        private bool CanPlaceEnemy(Actor enemy, Cell anchor)
        {
            for (var dy = 0; dy < enemy.Size; dy++)
            {
                for (var dx = 0; dx < enemy.Size; dx++)
                {
                    var cell = new Cell(anchor.X + dx, anchor.Y + dy);
                    if (!_run.Board.IsOpen(cell)) return false;
                    if (cell == _run.Player.Position) return false;
                    foreach (var other in _run.Enemies)
                        if (!ReferenceEquals(other, enemy) && other.IsAlive && other.Occupies(cell)) return false;
                }
            }
            return true;
        }
        /// <summary>引入 AI 之前的旧规则：能蓄力就准备两回合蓄力，否则走一步。</summary>
        private Intent LegacyIntent(Actor enemy)
            => CanStartCharge(enemy) ? Intent.Charge() : Intent.Move();

        /// <summary>决策转化为游戏状态变更的唯一位置。</summary>
        private int ApplyIntent(Actor enemy, Intent intent)
        {
            switch (intent.Kind)
            {
                case EnemyIntent.Charge:
                    if (!CanStartCharge(enemy)) { enemy.Intent = EnemyIntent.Idle; return 0; }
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
            var step = Pathfinder.NextStep(_run.Board, enemy.Position, _run.Player.Position,
                cell => _run.IsOccupied(cell) && !enemy.Occupies(cell));
            if (step.HasValue && CanPlaceEnemy(enemy, step.Value)) enemy.Position = step.Value;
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
        private bool CanStartCharge(Actor enemy)
        {
            if (enemy.Weapon == null || !enemy.Weapon.Ready) return false;
            if (enemy.IsAdjacentTo(_run.Player.Position)) return true;
            return enemy.Weapon.Def.Kind == WeaponKind.Ranged && HasLine(enemy);
        }

        private bool HasLine(Actor enemy)
        {
            var direction = DirectionToward(enemy.Position, _run.Player.Position);
            if (direction == null) return false;
            var trace = BulletResolver.Trace(_run.Board, enemy.Position, direction.Value, enemy.Weapon.Def.Range);
            return trace.Contains(_run.Player.Position);
        }

        private int FireEnemyWeapon(Actor enemy)
        {
            var weapon = enemy.Weapon;
            if (weapon == null) return 0;

            weapon.Consume();
            if (enemy.IsAdjacentTo(_run.Player.Position))
                return _run.Player.TakeDamage(enemy.DamageAgainst(_run.Player));

            var direction = DirectionToward(enemy.Position, _run.Player.Position);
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
                if (body != null && body.DamageAt(bullet.Position, bullet.Damage, area: false) > 0)
                {
                    _run.Drops.AddRange(body.RemoveDead());
                    _run.EnemyBullets.RemoveAt(i);
                }
            }
            return damageToPlayer;
        }
    }
}

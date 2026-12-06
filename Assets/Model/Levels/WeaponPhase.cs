using System;
using System.Collections.Generic;
using Rougelike.Model.Ai;

namespace Rougelike.Model
{
    public sealed partial class TurnEngine
    {
        /// <summary>远程武器在玩家阶段结束时开火，从蛇头的两侧发出。</summary>
        private int FirePlayerWeapon()
        {
            var weapon = _run.PlayerWeapon;
            // CanAttack=false 的武器禁止一切普通攻击：近战撞不动，远程也不自动开火。
            if (weapon == null || !weapon.Def.CanAttack || weapon.Def.Kind != WeaponKind.Ranged || !weapon.Ready)
                return 0;
            if (!HasLivingEnemies()) return 0;

            weapon.Consume();
            var fired = 0;
            // 远程和近战用同一个攻击来源：武器基础攻击 + 局外 + 装备。
            // 如果这里直接用 weapon.Damage，装备与局外加成就只对近战生效。
            var damage = PlayerBulletDamage();
            var perAngle = weapon.Def.Pattern == FirePattern.Burst ? weapon.Def.BulletCount : 1;
            foreach (var angle in FireAngles(weapon.Def, _run.Player.Facing))
            {
                for (var i = 0; i < perAngle; i++)
                {
                    // 先记录开火，再结算命中；保证事件顺序是“开火 → 命中”。
                    Emit(CombatEvent.ShotFired(_run.Player.Id, _run.Player.Position, ShotTargetCell(angle)));
                    if (weapon.Def.Bullet == BulletType.Projectile)
                    {
                        _run.PlayerBullets.Add(BulletResolver.Spawn(_run.Player.Position, angle, weapon.Def, damage));
                    }
                    else
                    {
                        BulletResolver.FireVector(_run, _run.Player.Position, angle, weapon.Def, OnPlayerBulletHit, damage);
                    }
                    fired++;
                }
            }
            return fired;
        }

        /// <summary>
        /// 玩家子弹伤害 = 玩家有效攻击（武器 damage + 局外 WeaponAttackBonus + 装备 BonusAttack）。
        /// 伤害是整数，和近战最终结算一样在 0.5 处远离零取整，最低 1 点。
        /// </summary>
        private int PlayerBulletDamage()
            => Math.Max(1, (int)Math.Round(_run.Player.EffectiveAttack, MidpointRounding.AwayFromZero));

        /// <summary>开火事件里的“朝哪格”：沿射线方向能到达的最后一格。</summary>
        private Cell ShotTargetCell(double angle)
        {
            var radians = angle * Math.PI / 180.0;
            var cells = BulletResolver.TraceVector(_run.Board, _run.Player.Position,
                Math.Cos(radians), Math.Sin(radians), _run.PlayerWeapon.Def.Range);
            return cells.Count > 0 ? cells[cells.Count - 1] : _run.Player.Position;
        }

        /// <summary>玩家即时子弹（laser / chain）命中时补 Hit / Death 事件。</summary>
        private void OnPlayerBulletHit(Actor enemy, int applied)
        {
            // BulletResolver 的回调仍传整数伤害；TakeDamage 的实际损失可能是小数，这里取整给事件。
            Emit(CombatEvent.Hit(enemy.Id, _run.Player.Id, applied, enemy.Position));
            if (!enemy.IsAlive) Emit(CombatEvent.Death(enemy.Id));
        }

        /// <summary>Burst：两侧各发一次。Spread：每侧一个扇形。Radial：绕蛇头一圈，忽略朝向。</summary>
        private static IEnumerable<double> FireAngles(WeaponDef weapon, Direction facing)
        {
            if (weapon.Pattern == FirePattern.Radial)
            {
                var count = Math.Max(1, weapon.BulletCount);
                var step = weapon.RadialArc / count;
                for (var i = 0; i < count; i++)
                    yield return weapon.RadialStartAngle + step * i;
                yield break;
            }

            var sides = SideAngles(facing);
            foreach (var baseAngle in sides)
            {
                if (weapon.Pattern != FirePattern.Spread || weapon.BulletCount == 1)
                {
                    yield return baseAngle;
                    continue;
                }
                var count = weapon.BulletCount;
                for (var i = 0; i < count; i++)
                    yield return baseAngle + (i - (count - 1) * 0.5) * weapon.SpreadAngle;
            }
        }

        /// <summary>
        /// 玩家朝向对应的左右两侧发射角（度）：朝上/下时两侧是左右，取 0/180；
        /// 朝左/右时两侧是上下，取 90/270。角度按屏幕坐标，Y 轴向上为正。
        /// </summary>
        private static double[] SideAngles(Direction facing)
        {
            switch (facing)
            {
                case Direction.Up:
                case Direction.Down:
                    return new[] { 0.0, 180.0 };
                default:
                    return new[] { 90.0, 270.0 };
            }
        }
        /// <summary>侧向两边的 Direction 版本：朝上/下时取左右，朝左/右时取上下。</summary>
        private static IEnumerable<Direction> SideDirections(Direction facing)
        {
            switch (facing)
            {
                case Direction.Up:
                case Direction.Down:
                    return new[] { Direction.Left, Direction.Right };
                default:
                    return new[] { Direction.Up, Direction.Down };
            }
        }

        /// <summary>让每颗玩家子弹前进至其速度上限，并沿途结算命中。</summary>
        public int AdvancePlayerBullets()
        {
            var hits = 0;
            for (var i = _run.PlayerBullets.Count - 1; i >= 0; i--)
            {
                var bullet = _run.PlayerBullets[i];
                var consumed = false;
                // 玩家子弹一回合最多走 Speed 格（数据里的 playerCellsPerTurn，默认 10）；
                // 逐格推进才能在每一格检查墙与命中，不能一次跳到底再判定。
                // 撞墙或射程耗尽即消耗，命中后按 Pierce 决定是否继续。
                for (var step = 0; step < bullet.Speed && !consumed; step++)
                {
                    bullet.Position = new Cell(bullet.Position.X + bullet.Dx, bullet.Position.Y + bullet.Dy);
                    bullet.RangeLeft--;
                    if (_run.Board.IsWall(bullet.Position) || bullet.RangeLeft < 0)
                    {
                        consumed = true;
                        break;
                    }

                    var enemy = EnemyAt(bullet.Position);
                    if (enemy == null) continue;
                    var applied = enemy.TakeDamage(bullet.Damage);
                    Emit(CombatEvent.Hit(enemy.Id, _run.Player.Id,
                        (int)Math.Round(applied, MidpointRounding.AwayFromZero), bullet.Position));
                    if (!enemy.IsAlive) Emit(CombatEvent.Death(enemy.Id));
                    hits++;
                    if (bullet.Pierce <= 0) consumed = true;
                    else bullet.Pierce--;
                }
                if (consumed) _run.PlayerBullets.RemoveAt(i);
            }
            return hits;
        }
    }
}

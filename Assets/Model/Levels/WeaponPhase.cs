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
            if (weapon == null || weapon.Def.Kind != WeaponKind.Ranged || !weapon.Ready) return 0;
            if (!HasLivingEnemies()) return 0;

            weapon.Consume();
            var fired = 0;
            var perAngle = weapon.Def.Pattern == FirePattern.Burst ? weapon.Def.BulletCount : 1;
            foreach (var angle in FireAngles(weapon.Def, _run.Player.Facing))
            {
                for (var i = 0; i < perAngle; i++)
                {
                    if (weapon.Def.Bullet == BulletType.Projectile)
                    {
                        _run.PlayerBullets.Add(BulletResolver.Spawn(_run.Player.Position, angle, weapon.Def));
                    }
                    else
                    {
                        BulletResolver.FireVector(_run, _run.Player.Position, angle, weapon.Def);
                    }
                    fired++;
                }
            }
            return fired;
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
                    enemy.TakeDamage(bullet.Damage);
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

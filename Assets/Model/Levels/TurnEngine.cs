using System;
using System.Collections.Generic;
using Rougelike.Model.Ai;

namespace Rougelike.Model
{
    public readonly struct CombatTurnResult
    {
        public readonly bool Moved;
        public readonly bool Attacked;
        public readonly bool EnemyKilled;
        public readonly int DamageToEnemy;
        public readonly int DamageToPlayer;
        public readonly int Turn;
        public readonly RunStatus Status;
        public readonly int ShotsFired;

        public CombatTurnResult(bool moved, bool attacked, bool enemyKilled, int damageToEnemy,
            int damageToPlayer, int turn, RunStatus status, int shotsFired = 0)
        {
            Moved = moved;
            Attacked = attacked;
            EnemyKilled = enemyKilled;
            DamageToEnemy = damageToEnemy;
            DamageToPlayer = damageToPlayer;
            Turn = turn;
            Status = status;
            ShotsFired = shotsFired;
        }
    }

    /// <summary>
    /// Fixed turn order: player phase, then the player's ranged weapon, then the
    /// environment (all enemies, then enemy bullets). Every accepted action advances the
    /// turn once; enemies charge for two turns before they hit (GDD combat-bullets §1).
    /// </summary>
    public sealed class TurnEngine
    {
        private readonly RunState _run;

        public TurnEngine(RunState run)
        {
            _run = run ?? throw new ArgumentNullException(nameof(run));
        }

        public RunState Run => _run;

        public CombatTurnResult Move(Direction direction)
        {
            var canWalkToPortal = _run.Status == RunStatus.Cleared && !_run.PortalEntered;
            if ((_run.Status != RunStatus.Playing && !canWalkToPortal) || _run.ActionsLeft <= 0)
                return Snapshot(false, false, false, 0, 0, 0);

            var aliveBefore = CountAlive();
            var moved = false;
            var attacked = false;
            var killed = false;
            var damageToEnemy = 0;
            var target = _run.Player.Position + direction.Delta();

            if (!_run.Board.IsWall(target))
            {
                var enemy = EnemyAt(target);
                if (enemy != null)
                {
                    attacked = true;
                    damageToEnemy = _run.Player.DamageAgainst(enemy);
                    enemy.TakeDamage(damageToEnemy);
                    killed = !enemy.IsAlive;
                }
                else
                {
                    _run.Player.MoveTo(target, direction);
                    moved = true;
                    PickUpAt(_run.Player.Position);
                }
            }

            if (moved || attacked) _run.ConsumeAction();

            var damageToPlayer = 0;
            var shotsFired = 0;
            if ((moved || attacked) && _run.ActionsLeft <= 0)
            {
                shotsFired = FirePlayerWeapon();
                AdvancePlayerBullets();
                damageToPlayer = ResolveEnvironment();
                _run.AdvanceTurn();
                _run.PlayerWeapon?.Tick();
                foreach (var enemy in _run.Enemies) enemy.Weapon?.Tick();
                _run.Player.Body?.Regenerate((float)(_run.Combat?.RegenPerTurn ?? 0));
                var killedCount = aliveBefore - CountAlive();
                if (killedCount > 0) _run.RunGold += killedCount * (_run.Combat?.EnemyGold ?? 0);
                _run.BeginTurn();
            }

            if (!_run.Player.IsAlive) _run.End(RunStatus.Dead);
else if (!HasLivingEnemies())
            {
                _run.End(RunStatus.Cleared);
                if (!_run.PortalOpen)
                {
                    var portal = PortalPlacement.Choose(_run);
                    if (portal.HasValue) _run.OpenPortal(portal.Value);
                }
            }

            if (_run.PortalOpen && _run.Player.Position == _run.Portal.Value) _run.EnterPortal();

            return Snapshot(moved, attacked, killed, damageToEnemy, damageToPlayer, shotsFired);
        }
        /// <summary>Ranged weapon fires at the end of the player phase, from the head's two sides.</summary>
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

        /// <summary>Burst: both sides. Spread: a fan per side. Radial: around the head, facing ignored.</summary>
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

        private CombatTurnResult Snapshot(bool moved, bool attacked, bool killed, int damageToEnemy,
            int damageToPlayer, int shotsFired)
            => new CombatTurnResult(moved, attacked, killed, damageToEnemy, damageToPlayer, _run.Turn, _run.Status, shotsFired);

        private Actor EnemyAt(Cell cell)
        {
            foreach (var enemy in _run.Enemies)
                if (enemy.IsAlive && enemy.Position == cell) return enemy;
            return null;
        }

        private int CountAlive()
        {
            var count = 0;
            foreach (var enemy in _run.Enemies) if (enemy.IsAlive) count++;
            return count;
        }

        private bool HasLivingEnemies()
        {
            foreach (var enemy in _run.Enemies)
                if (enemy.IsAlive) return true;
            return false;
        }

        /// <summary>
        /// E0: start charging (no move, no damage). E1: keep charging. E2: fire, hit or miss.
        /// An enemy that cannot reach or charge this turn walks one BFS step toward the player.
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

        /// <summary>Bosses may only move when the whole size x size footprint is free.</summary>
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
        /// <summary>The pre-AI rule: arm a two-turn charge when possible, otherwise walk one step.</summary>
        private Intent LegacyIntent(Actor enemy)
            => CanStartCharge(enemy) ? Intent.Charge() : Intent.Move();

        /// <summary>The only place where a decision becomes a game-state change.</summary>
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

        /// <summary>Enemy bullets fly one cell per turn; a body segment absorbs a hit before the head.</summary>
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

        /// <summary>Moves every player bullet up to its speed and resolves hits along the way.</summary>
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

        /// <summary>Head stepping onto a drop picks it up into the first empty body slot.</summary>
        private void PickUpAt(Cell cell)
        {
            for (var i = _run.Drops.Count - 1; i >= 0; i--)
            {
                var drop = _run.Drops[i];
                if (drop.Position != cell) continue;
                if (!TryEquipToFreeSlot(drop.EquipmentId)) continue;
                _run.Drops.RemoveAt(i);
            }
            PickUpItemsAt(cell);
        }

        private void PickUpItemsAt(Cell cell)
        {
            for (var i = _run.Pickups.Count - 1; i >= 0; i--)
            {
                var pickup = _run.Pickups[i];
                if (pickup.Position != cell) continue;
                if (!ApplyItem(pickup)) continue;
                _run.Pickups.RemoveAt(i);
            }
        }

        private bool ApplyItem(Pickup pickup)
        {
            if (_run.Items == null || !_run.Items.TryGet(pickup.ItemId, out var def)) return false;
            switch (def.Kind)
            {
                case ItemKind.Heal:
                    _run.Player.Heal(def.Amount);
                    return true;
                case ItemKind.ExtraAction:
                    _run.GrantExtraActions(def.DurationTurns);
                    return true;
                default:
                    return false;
            }
        }

        private bool TryEquipToFreeSlot(string equipmentId)
        {
            var body = _run.Player.Body;
            if (body == null || _run.Equipment == null) return false;
            for (var i = 0; i < body.Count; i++)
            {
                if (!string.IsNullOrEmpty(body.Segments[i].EquipmentId)) continue;
                if (!EquipmentService.Equip(_run.Player, i, equipmentId, _run.Equipment)) continue;
                return true;
            }
            return false;
        }
        private static Direction? DirectionToward(Cell from, Cell to)
        {
            if (from.Y == to.Y && from.X != to.X) return to.X > from.X ? Direction.Right : Direction.Left;
            if (from.X == to.X && from.Y != to.Y) return to.Y > from.Y ? Direction.Up : Direction.Down;
            return null;
        }
    }
}

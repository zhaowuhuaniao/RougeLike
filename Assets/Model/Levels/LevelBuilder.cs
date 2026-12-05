using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>把手写的关卡定义变成可运行的 RunState。</summary>
    public static class LevelBuilder
    {
        public static RunState Create(LevelDef level, GameConfig config, WeaponDatabase weapons, int seed, int startHp = -1, EquipmentDatabase equipment = null, ItemDatabase items = null, UnitDatabase units = null)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            if (config == null) throw new ArgumentNullException(nameof(config));

            var combat = config.Combat ?? new CombatConfig();
            var board = new Board(level.Width, level.Height);
            for (var y = 0; y < level.Height; y++)
                for (var x = 0; x < level.Width; x++)
                    if (level.Rows[y][x] == '#') board.SetWall(new Cell(x, y), true);

            var segments = new List<Segment>();
            for (var i = 0; i < combat.BodyLength - 1; i++)
                segments.Add(new Segment(new Cell(level.PlayerX - (i + 1), level.PlayerY), Direction.Right, combat.SegmentHp));

            var player = new Actor("player", ActorKind.Player,
                new Cell(level.PlayerX, level.PlayerY), startHp > 0 ? startHp : combat.PlayerHp, combat.PlayerAttack, combat.PlayerDefense,
                new SnakeBody(segments));

            WeaponState playerWeapon = null;
            if (weapons != null && weapons.TryGet(combat.PlayerWeapon, out var playerDef))
                playerWeapon = new WeaponState(playerDef);

            var enemies = new List<Actor>();
            var index = 0;
            foreach (var spawn in level.Enemies)
            {
                UnitDef unit = null;
                if (units != null && !string.IsNullOrEmpty(spawn.UnitId)) units.TryGet(spawn.UnitId, out unit);
                var enemyHp = unit?.Hp ?? (unit?.Size > 1 ? combat.BossHp : combat.EnemyHp);
                var enemyAttack = unit?.Attack ?? (unit?.Size > 1 ? combat.BossAttack : combat.EnemyAttack);
                var enemy = new Actor($"enemy_{index++}", ActorKind.Enemy, new Cell(spawn.X, spawn.Y),
                    enemyHp, enemyAttack, combat.EnemyDefense)
                {
                    Size = Math.Max(1, unit?.Size ?? 1),
                    Behavior = unit?.Behavior
                };
                if (weapons != null && !string.IsNullOrEmpty(unit?.Weapon) && weapons.TryGet(unit.Weapon, out var weaponDef))
                    enemy.Weapon = new WeaponState(weaponDef);
                enemies.Add(enemy);
            }

            var run = new RunState(board, player, enemies, seed, combat, playerWeapon)
            {
                Equipment = equipment,
                Items = items
            };
            foreach (var spawn in level.Items)
                run.Pickups.Add(new Pickup(spawn.ItemId, new Cell(spawn.X, spawn.Y)));
            run.BeginTurn();
            return run;
        }
    }
}

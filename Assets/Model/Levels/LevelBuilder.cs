using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>把手写的关卡定义变成可运行的 RunState。</summary>
    public static class LevelBuilder
    {
        /// <summary>
        /// 构建一张可运行的关卡。bodyLength / segmentEquipment 用于跨关携带蛇身：
        /// 不传（或 bodyLength &lt;= 0）时沿用本关配置的 BodyLength，装备为空，
        /// 与本关每次重建身体的旧行为一致。
        /// </summary>
        public static RunState Create(LevelDef level, GameConfig config, WeaponDatabase weapons, int seed, float startHp = -1f, EquipmentDatabase equipment = null, ItemDatabase items = null, UnitDatabase units = null, int bodyLength = -1, IReadOnlyList<string> segmentEquipment = null)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            if (config == null) throw new ArgumentNullException(nameof(config));

            var combat = config.Combat ?? new CombatConfig();
            var board = new Board(level.Width, level.Height);
            // '#' 记为墙，其余字符一律按地板；坐标就是字符在行内的下标。
            for (var y = 0; y < level.Height; y++)
                for (var x = 0; x < level.Width; x++)
                    if (level.Rows[y][x] == '#') board.SetWall(new Cell(x, y), true);

            // 跨关时沿用上一关的总长度与各节装备；没有携带信息则取本关配置。
            // 体长是 float 属性，只有生成蛇身时才离散：向下取整、至少 1。
            var totalLength = bodyLength > 0 ? bodyLength : Math.Max(1, (int)Math.Floor(combat.BodyLength));
            var body = RunCarry.Rebuild(board, new Cell(level.PlayerX, level.PlayerY), combat.SegmentHp, totalLength, segmentEquipment);

            // 角色没有独立攻击力：武器 damage 是攻击 base，局外加成再加在它上面。
            // 找不到武器时用 1 点基础攻击保底（武器表校验要求 damage >= 1），
            // 这样旧内容或缺失引用不会让玩家完全打不出伤害。
            WeaponState playerWeapon = null;
            var weaponDamage = 1;
            if (weapons != null && weapons.TryGet(combat.PlayerWeapon, out var playerDef))
            {
                weaponDamage = playerDef.Damage;
                playerWeapon = new WeaponState(playerDef);
            }

            var playerAttack = weaponDamage + combat.WeaponAttackBonus;
            var player = new Actor("player", ActorKind.Player,
                new Cell(level.PlayerX, level.PlayerY), startHp > 0f ? startHp : combat.PlayerHp, playerAttack, combat.PlayerDefense,
                body);
            // 装备 id 已随身体节带过来，这里重建被动加成，保证跨关后攻防立即生效。
            // 装备攻击进 BonusAttack，由 Actor.EffectiveAttack 与武器攻击相加。
            player.RecomputeEquipment(equipment);

            var enemies = new List<Actor>();
            var index = 0;
            // 敌人 id 按出生顺序生成（enemy_0、enemy_1…）；行为树的随机流由 id 派生，
            // 因此同一张地图、同一回合的敌方决策可复现。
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
                    Behavior = unit?.Behavior,
                    MoveSpeed = unit?.MoveSpeed ?? 1.0,
                    Recovery = unit?.Recovery ?? 0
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
            // 开局先跑一次开始阶段：玩家第一回合就有行动点，HUD 的“剩余/上限”也正确。
            run.BeginTurn();
            return run;
        }
    }
}

using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>把手写的关卡定义变成可运行的 RunState。</summary>
    public static class LevelBuilder
    {
        /// <summary>
        /// 构建一张可运行的关卡。carry 是上一关的完整跨关快照：蛇头当前/最大 HP、
        /// 身体节数量与每节当前/最大 HP、每节装备、武器 id、局内金币、香蕉剩余回合
        /// 与道具数量都会按快照重建。首关传 null，全部沿用本关配置。
        /// </summary>
        public static RunState Create(LevelDef level, GameConfig config, WeaponDatabase weapons, int seed,
            EquipmentDatabase equipment = null, ItemDatabase items = null, UnitDatabase units = null,
            RunCarry carry = null)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            if (config == null) throw new ArgumentNullException(nameof(config));

            var combat = config.Combat ?? new CombatConfig();
            var board = new Board(level.Width, level.Height);
            // '#' 记为墙，其余字符一律按地板；坐标就是字符在行内的下标。
            for (var y = 0; y < level.Height; y++)
                for (var x = 0; x < level.Width; x++)
                    if (level.Rows[y][x] == '#') board.SetWall(new Cell(x, y), true);

            // 跨关时沿用上一关的总长度、各节当前/最大 HP 与装备；没有携带信息则取本关配置。
            // 体长是 float 属性，只有生成蛇身时才离散：向下取整、至少 1。
            var totalLength = carry != null ? carry.BodyLength : Math.Max(1, (int)Math.Floor(combat.BodyLength));
            var spawn = new Cell(level.PlayerX, level.PlayerY);
            var body = RunCarry.Rebuild(board, spawn, totalLength,
                carry?.SegmentHp, carry?.SegmentMaxHp, carry?.Equipment, combat.SegmentHp);

            // 武器也来自快照；快照里的 id 在武器表里找不到时退回本关配置，
            // 避免旧内容或缺失引用让玩家完全打不出伤害（保底 1 点基础攻击）。
            var weaponId = carry != null && !string.IsNullOrEmpty(carry.WeaponId)
                ? carry.WeaponId
                : combat.PlayerWeapon;
            WeaponState playerWeapon = null;
            var weaponDamage = 1;
            if (weapons != null && weapons.TryGet(weaponId, out var playerDef))
            {
                weaponDamage = playerDef.Damage;
                playerWeapon = new WeaponState(playerDef);
            }
            else if (weapons != null && weapons.TryGet(combat.PlayerWeapon, out var fallbackDef))
            {
                weaponDamage = fallbackDef.Damage;
                playerWeapon = new WeaponState(fallbackDef);
            }

            // 角色没有独立攻击力：武器 damage 是攻击 base，局外加成再加在它上面，
            // 已拾取攻击道具的加成在 RunState 恢复 ItemCounts 后补进 Attack。
            var playerAttack = weaponDamage + combat.WeaponAttackBonus;
            var playerMaxHp = carry != null ? carry.MaxHp : combat.PlayerHp;
            var playerHp = carry != null ? carry.Hp : combat.PlayerHp;
            // 清关后不会以 0 HP 进入下一关；这里只防非法快照触发 Actor 的构造函数校验。
            if (playerHp <= 0f) playerHp = 1f;
            if (playerMaxHp < playerHp) playerMaxHp = playerHp;
            var player = new Actor("player", ActorKind.Player, spawn,
                playerHp, playerAttack, combat.PlayerDefense, body, Direction.Right, playerMaxHp);
            // 装备 id 已随身体节带过来，这里重建被动加成，保证跨关后攻防立即生效。
            // 装备攻击进 BonusAttack，由 Actor.EffectiveAttack 与武器攻击相加。
            player.RecomputeEquipment(equipment);

            var enemies = new List<Actor>();
            var index = 0;
            // 敌人 id 按出生顺序生成（enemy_0、enemy_1…）；行为树的随机流由 id 派生，
            // 因此同一张地图、同一回合的敌方决策可复现。
            foreach (var enemySpawn in level.Enemies)
            {
                UnitDef unit = null;
                if (units != null && !string.IsNullOrEmpty(enemySpawn.UnitId)) units.TryGet(enemySpawn.UnitId, out unit);
                var enemyHp = unit?.Hp ?? (unit?.Size > 1 ? combat.BossHp : combat.EnemyHp);
                var enemyAttack = unit?.Attack ?? (unit?.Size > 1 ? combat.BossAttack : combat.EnemyAttack);
                var enemy = new Actor($"enemy_{index++}", ActorKind.Enemy, new Cell(enemySpawn.X, enemySpawn.Y),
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
                Weapons = weapons,
                Items = items
            };

            // 先从快照恢复局内资源，再按 ItemCounts 重算攻击道具加成并加回玩家攻击。
            // 顺序不能反：RecomputeItemBonus 依赖 ItemCounts，玩家攻击又依赖加成结果。
            run.RunGold = carry?.RunGold ?? 0;
            run.RestoreExtraActions(carry?.ExtraActionTurns ?? 0);
            run.RestoreItemCounts(carry?.ItemCounts);
            run.RecomputeItemBonus(items);
            player.Attack += run.ItemAttackBonus;

            foreach (var itemSpawn in level.Items)
                run.Pickups.Add(new Pickup(itemSpawn.ItemId, new Cell(itemSpawn.X, itemSpawn.Y)));

            // 地上的武器只登记 id 与格子；踩到该格时由 RunState.TrySwapWeaponAt 交换。
            foreach (var weaponSpawn in level.WeaponPickups)
                run.WeaponPickups.Add(new WeaponPickup(weaponSpawn.WeaponId, new Cell(weaponSpawn.X, weaponSpawn.Y)));

            // 关卡自带传送门（开局房间）时直接开门并置为 Cleared：房间不靠击杀开门，
            // 玩家仍然可以移动；走进传送门会由回合结算标记 PortalEntered。
            if (level.HasPortal)
            {
                run.OpenPortal(new Cell(level.PortalX.Value, level.PortalY.Value));
                run.End(RunStatus.Cleared);
            }

            // 开局先跑一次开始阶段：玩家第一回合就有行动点（香蕉回合也立即生效），
            // HUD 的“剩余/上限”也正确。
            run.BeginTurn();
            return run;
        }
    }
}

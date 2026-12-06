using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>
    /// 一张小巧、确定性的遭遇战关卡，供新引擎在关卡表
    /// (Content/data/levels.json) 就位之前使用。保持中间通道畅通，使最初的 Actor
    /// 测试不会因随机墙体而失败。
    /// </summary>
    public static class SkirmishLevel
    {
        /// <summary>
        /// 生成一张确定性的遭遇战：除中间一行外按 WallDensity 随机放墙，
        /// 玩家固定在 (2, 中线)、身体节排在蛇头左侧，敌人从右侧每隔两格一个。
        /// 同一 seed 结果完全一致；中间通道刻意留空，保证初始对局一定有路可走。
        /// </summary>
        public static RunState Create(GameConfig config, int seed, int enemyCount = 1, WeaponDatabase weapons = null)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            var combat = config.Combat ?? new CombatConfig();
            var rng = new RandomSource(seed);
            var board = new Board(config.Columns, config.Rows);
            var lane = config.Rows / 2;

            foreach (var cell in board.Cells())
            {
                if (cell.Y == lane) continue;
                if (rng.Chance(config.WallDensity)) board.SetWall(cell, true);
            }

            // 体长是 float 属性，生成蛇身时向下取整、至少 1（与 LevelBuilder 同一规则）。
            var totalLength = Math.Max(1, (int)Math.Floor(combat.BodyLength));
            var segments = new List<Segment>();
            for (var i = 0; i < totalLength - 1; i++)
                segments.Add(new Segment(new Cell(2 - (i + 1), lane), Direction.Right, combat.SegmentHp));

            // 与 LevelBuilder 同一套攻击语义：武器 damage + 局外加成；
            // 找不到武器时用 1 点基础攻击保底（本测试关卡默认不传武器表）。
            WeaponState playerWeapon = null;
            var weaponDamage = 1;
            if (weapons != null && weapons.TryGet(combat.PlayerWeapon, out var playerDef))
            {
                weaponDamage = playerDef.Damage;
                playerWeapon = new WeaponState(playerDef);
            }

            var player = new Actor("player", ActorKind.Player,
                new Cell(2, lane), combat.PlayerHp, weaponDamage + combat.WeaponAttackBonus, combat.PlayerDefense,
                new SnakeBody(segments));

            var enemies = new List<Actor>();
            for (var i = 0; i < enemyCount; i++)
            {
                var x = config.Columns - 2 - i * 2;
                if (x <= 1) break;
                enemies.Add(new Actor($"enemy_{i}", ActorKind.Enemy,
                    new Cell(x, lane), combat.EnemyHp, combat.EnemyAttack, combat.EnemyDefense));
            }

            return new RunState(board, player, enemies, seed, combat, playerWeapon);
        }
    }
}

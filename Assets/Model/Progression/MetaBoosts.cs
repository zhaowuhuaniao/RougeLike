using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>
    /// 把永久局外成长应用到基础战斗数值的副本上。基础
    /// Content 永远不会被改动，因此 --simulate（不使用局外加成）保持可复现。
    /// 局外升级走 <see cref="CharacterSheet"/> 的 modifier 管线，优先级固定最高。
    /// </summary>
    public static class MetaBoosts
    {
        /// <summary>局外成长 modifier 的优先级：数值最大，按升序结算时最后生效。</summary>
        public const int MetaBoostPriority = 1000;

        /// <summary>progression.json 的 stat 字符串 → CharacterStat。attackRange 不在表里，保持跳过。</summary>
        private static readonly Dictionary<string, CharacterStat> StatMap = new Dictionary<string, CharacterStat>(StringComparer.Ordinal)
        {
            ["playerHp"] = CharacterStat.MaxHp,
            ["playerAttack"] = CharacterStat.Attack,
            ["playerDefense"] = CharacterStat.Defense,
            ["playerMove"] = CharacterStat.Move,
            ["bodyLength"] = CharacterStat.BodyLength,
            ["segmentHp"] = CharacterStat.SegmentHp
        };

        public static GameConfig Apply(GameConfig baseConfig, MetaProgression meta, ProgressionConfig progression)
        {
            if (baseConfig == null) throw new ArgumentNullException(nameof(baseConfig));
            var combat = Clone(baseConfig.Combat ?? new CombatConfig());

            // 1) 把玩家基础值映射成 CharacterStats，2) 每条已购升级转成 modifier，
            // 3) 结算后写回副本。其余字段的复制逻辑保持不变。
            var resolved = CreateSheet(combat, meta, progression).Resolve();
            combat.PlayerHp = resolved.MaxHp;
            combat.PlayerAttack = resolved.Attack;
            combat.PlayerDefense = resolved.Defense;
            combat.PlayerMove = resolved.Move;
            combat.BodyLength = resolved.BodyLength;
            combat.SegmentHp = resolved.SegmentHp;

            return new GameConfig
            {
                Columns = baseConfig.Columns,
                Rows = baseConfig.Rows,
                StartLength = baseConfig.StartLength,
                FoodGrowth = baseConfig.FoodGrowth,
                FoodToDescend = baseConfig.FoodToDescend,
                HazardChance = baseConfig.HazardChance,
                WallDensity = baseConfig.WallDensity,
                TurnLimit = baseConfig.TurnLimit,
                DefaultLanguage = baseConfig.DefaultLanguage,
                Combat = combat
            };
        }

        /// <summary>
        /// 用 CombatConfig 的玩家基础值组装一套属性表，并把每个已购升级转成
        /// 一条 StatModifier：Flat = perLevel * steps，Priority = 1000，Source = upgrade.Id。
        /// attackRange 仍缺少范围系统，保持跳过（不产生 modifier）。
        /// </summary>
        public static CharacterSheet CreateSheet(CombatConfig baseCombat, MetaProgression meta, ProgressionConfig progression)
        {
            if (baseCombat == null) throw new ArgumentNullException(nameof(baseCombat));

            var sheet = new CharacterSheet(new CharacterStats(
                maxHp: baseCombat.PlayerHp,
                attack: baseCombat.PlayerAttack,
                defense: baseCombat.PlayerDefense,
                move: baseCombat.PlayerMove,
                bodyLength: baseCombat.BodyLength,
                segmentHp: baseCombat.SegmentHp));

            if (meta == null || progression == null) return sheet;

            foreach (var upgrade in progression.Upgrades)
            {
                var level = meta.LevelOf(upgrade.Id);
                if (level <= 0) continue;
                if (string.IsNullOrEmpty(upgrade.Stat) || !StatMap.TryGetValue(upgrade.Stat, out var stat))
                    continue; // attackRange 暂时忽略

                var steps = upgrade.LevelsPerStep <= 0 ? level : level / upgrade.LevelsPerStep;
                sheet.Add(new StatModifier(
                    stat,
                    flat: upgrade.PerLevel * steps,
                    priority: MetaBoostPriority,
                    source: upgrade.Id));
            }

            return sheet;
        }

        private static CombatConfig Clone(CombatConfig source)
        {
            return new CombatConfig
            {
                PlayerHp = source.PlayerHp,
                PlayerAttack = source.PlayerAttack,
                PlayerDefense = source.PlayerDefense,
                PlayerMove = source.PlayerMove,
                PlayerWeapon = source.PlayerWeapon,
                EnemyHp = source.EnemyHp,
                EnemyAttack = source.EnemyAttack,
                EnemyDefense = source.EnemyDefense,
                EnemyMove = source.EnemyMove,
                EnemyGold = source.EnemyGold,
                EnemyChargeTurns = source.EnemyChargeTurns,
                BodyLength = source.BodyLength,
                SegmentHp = source.SegmentHp,
                RegenPerTurn = source.RegenPerTurn
            };
        }
    }
}

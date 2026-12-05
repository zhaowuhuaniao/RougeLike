using System;

namespace Rougelike.Model
{
    /// <summary>
    /// 把永久局外成长应用到基础战斗数值的副本上。基础
    /// Content 永远不会被改动，因此 --simulate（不使用局外加成）保持可复现。
    /// </summary>
    public static class MetaBoosts
    {
        public static GameConfig Apply(GameConfig baseConfig, MetaProgression meta, ProgressionConfig progression)
        {
            if (baseConfig == null) throw new ArgumentNullException(nameof(baseConfig));
            var combat = Clone(baseConfig.Combat ?? new CombatConfig());

            if (meta != null && progression != null)
            {
                foreach (var upgrade in progression.Upgrades)
                {
                    var level = meta.LevelOf(upgrade.Id);
                    if (level <= 0) continue;
                    var steps = upgrade.LevelsPerStep <= 0 ? level : level / upgrade.LevelsPerStep;
                    var amount = upgrade.PerLevel * steps;
                    switch (upgrade.Stat)
                    {
                        case "playerHp": combat.PlayerHp += amount; break;
                        case "playerAttack": combat.PlayerAttack += amount; break;
                        case "playerDefense": combat.PlayerDefense += amount; break;
                        case "bodyLength": combat.BodyLength += amount; break;
                        default: break; // attackRange 需要范围系统，暂时忽略
                    }
                }
            }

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

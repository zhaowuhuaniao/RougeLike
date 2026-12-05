using System;

namespace Rougelike.Model
{
    /// <summary>
    /// Applies permanent meta upgrades to a copy of the base combat numbers. The base
    /// Content is never mutated, so --simulate (which uses no meta) stays reproducible.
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
                        default: break; // attackRange needs the range system; ignored for now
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
                BodyLength = source.BodyLength,
                SegmentHp = source.SegmentHp,
                RegenPerTurn = source.RegenPerTurn
            };
        }
    }
}

using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>
    /// 把永久局外成长应用到基础战斗数值的副本上。基础
    /// Content 永远不会被改动，因此 --simulate（不使用局外加成）保持可复现。
    /// 角色属性走 <see cref="CharacterSheet"/> 的 modifier 管线，优先级固定最高；
    /// 攻击不是角色属性：atk 升级累加到 <see cref="CombatConfig.WeaponAttackBonus"/>，
    /// 之后由 LevelBuilder 写进“武器基础攻击 + 局外加成”。
    /// </summary>
    public static class MetaBoosts
    {
        /// <summary>局外成长 modifier 的优先级：数值最大，按升序结算时最后生效。</summary>
        public const int MetaBoostPriority = 1000;

        /// <summary>新数据使用的攻击升级 stat：加在武器攻击上，不是 CharacterStat。</summary>
        public const string WeaponAttackStat = "weaponAttack";

        /// <summary>旧存档/旧数据里的攻击升级 stat；读取时兼容，语义同样是加武器攻击。</summary>
        public const string LegacyWeaponAttackStat = "playerAttack";

        /// <summary>progression.json 的 stat 字符串 → CharacterStat。weaponAttack / attackRange 不进这张表。</summary>
        private static readonly Dictionary<string, CharacterStat> StatMap = new Dictionary<string, CharacterStat>(StringComparer.Ordinal)
        {
            ["playerHp"] = CharacterStat.MaxHp,
            ["playerDefense"] = CharacterStat.Defense,
            ["playerMove"] = CharacterStat.Move,
            ["bodyLength"] = CharacterStat.BodyLength,
            ["segmentHp"] = CharacterStat.SegmentHp
        };

        /// <summary>
        /// 应用局外成长：先复制一份 CombatConfig，再把基础属性与已购升级一起结算，
        /// 最后把结果写回副本。baseConfig 不会被改动，重复调用也不会叠加加成。
        /// </summary>
        public static GameConfig Apply(GameConfig baseConfig, MetaProgression meta, ProgressionConfig progression)
        {
            if (baseConfig == null) throw new ArgumentNullException(nameof(baseConfig));
            var combat = Clone(baseConfig.Combat ?? new CombatConfig());

            // 1) 把玩家基础属性映射成 CharacterStats，2) 每条已购升级转成 modifier，
            // 3) 结算后写回副本。攻击单独累加到武器加成，不经过属性表。
            var resolved = CreateSheet(combat, meta, progression).Resolve();
            combat.PlayerHp = resolved.MaxHp;
            combat.PlayerDefense = resolved.Defense;
            combat.PlayerMove = resolved.Move;
            combat.BodyLength = resolved.BodyLength;
            combat.SegmentHp = resolved.SegmentHp;
            combat.WeaponAttackBonus += WeaponAttackFrom(meta, progression);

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
        /// weaponAttack（及兼容的旧 playerAttack）、attackRange 不产生 modifier：
        /// 前者直接写武器攻击，后者仍缺少范围系统。
        /// </summary>
        public static CharacterSheet CreateSheet(CombatConfig baseCombat, MetaProgression meta, ProgressionConfig progression)
        {
            if (baseCombat == null) throw new ArgumentNullException(nameof(baseCombat));

            var sheet = new CharacterSheet(new CharacterStats(
                maxHp: baseCombat.PlayerHp,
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
                    continue; // weaponAttack / attackRange 不走属性表

                // levelsPerStep 表示“每几级算一档”；档数向下取整，未满一档的等级不生效。
                var steps = upgrade.LevelsPerStep <= 0 ? level : level / upgrade.LevelsPerStep;
                // 优先级取 MetaBoostPriority（最大），在结算顺序里排在最后；
                // 当前公式 Flat 是求和，先后不改变数值，这个顺序留给分层规则与 UI 展示。
                sheet.Add(new StatModifier(
                    stat,
                    flat: upgrade.PerLevel * steps,
                    priority: MetaBoostPriority,
                    source: upgrade.Id));
            }

            return sheet;
        }

        /// <summary>
        /// 已购攻击升级带来的武器攻击加成：新 stat 是 weaponAttack，
        /// 旧数据/旧存档仍可能写 playerAttack，两者都按同一语义累加。
        /// </summary>
        public static float WeaponAttackFrom(MetaProgression meta, ProgressionConfig progression)
        {
            if (meta == null || progression == null) return 0f;

            var bonus = 0f;
            foreach (var upgrade in progression.Upgrades)
            {
                if (upgrade.Stat != WeaponAttackStat && upgrade.Stat != LegacyWeaponAttackStat) continue;
                var level = meta.LevelOf(upgrade.Id);
                if (level <= 0) continue;
                var steps = upgrade.LevelsPerStep <= 0 ? level : level / upgrade.LevelsPerStep;
                bonus += upgrade.PerLevel * steps;
            }
            return bonus;
        }

        /// <summary>复制一份 CombatConfig（逐字段拷贝），保证 Apply 只改副本、不动基础配置。</summary>
        private static CombatConfig Clone(CombatConfig source)
        {
            return new CombatConfig
            {
                PlayerHp = source.PlayerHp,
                PlayerDefense = source.PlayerDefense,
                PlayerMove = source.PlayerMove,
                PlayerWeapon = source.PlayerWeapon,
                WeaponAttackBonus = source.WeaponAttackBonus,
                EnemyHp = source.EnemyHp,
                EnemyAttack = source.EnemyAttack,
                EnemyDefense = source.EnemyDefense,
                EnemyMove = source.EnemyMove,
                EnemyGold = source.EnemyGold,
                EnemyChargeTurns = source.EnemyChargeTurns,
                BodyLength = source.BodyLength,
                SegmentHp = source.SegmentHp
            };
        }
    }
}

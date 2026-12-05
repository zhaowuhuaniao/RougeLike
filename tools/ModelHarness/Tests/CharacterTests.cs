using System;
using Rougelike.Core.Json;
using Rougelike.Model;
using Rougelike.Model.Content;

namespace Rougelike.ModelHarness
{
    public static partial class SelfTest
    {
        /// <summary>
        /// 角色基础属性 + 优先级 StatModifier 管线。检查全部调用正式代码路径，
        /// 并用一份冻结的旧 switch 实现做“行为逐字一致”的对照。
        /// </summary>
        private static void CharacterTests()
        {
            Check("character.base-stats-resolve", () =>
            {
                var baseStats = new CharacterStats(maxHp: 26, attack: 2, defense: 1, move: 1, bodyLength: 2, segmentHp: 8);
                var resolved = new CharacterSheet(baseStats).Resolve();
                if (!resolved.Equals(baseStats)) return $"resolved {resolved.MaxHp}/{resolved.Attack}/{resolved.Defense}/{resolved.Move}/{resolved.BodyLength}/{resolved.SegmentHp}";

                // 不可变值对象：With 返回新实例，原实例与其余字段都不受影响。
                var bumped = baseStats.With(CharacterStat.Attack, 9);
                if (baseStats.Attack != 2) return $"With mutated the original attack to {baseStats.Attack}";
                if (bumped.Attack != 9) return $"With attack {bumped.Attack}";
                if (!bumped.WithAttack(2).Equals(baseStats)) return "With helpers disagree";
                if (baseStats.WithMaxHp(30).MaxHp != 30) return "WithMaxHp did not replace max hp";
                return bumped.MaxHp == 26 && bumped.Defense == 1 ? null : "With dropped other fields";
            });

            Check("character.flat-modifier-adds", () =>
            {
                var sheet = new CharacterSheet(new CharacterStats(attack: 2));
                sheet.Add(new StatModifier(CharacterStat.Attack, flat: 5, source: "test.flat"));
                var resolved = sheet.Resolve();
                return resolved.Attack == 7 ? null : $"attack {resolved.Attack}, expected 7";
            });

            Check("character.percent-modifier", () =>
            {
                var sheet = new CharacterSheet(new CharacterStats(attack: 10));
                sheet.Add(new StatModifier(CharacterStat.Attack, flat: 5, priority: 0, source: "test.flat"));
                sheet.Add(new StatModifier(CharacterStat.Attack, percent: 0.1f, priority: 1000, source: "test.percent"));

                // 先加 Flat：10 + 5 = 15；再乘 1.1 = 16.5；四舍五入（远离零）→ 17。
                // 如果先乘后加会得到 16，所以这条同时锁住运算次序。
                var resolved = sheet.Resolve();
                return resolved.Attack == 17 ? null : $"attack {resolved.Attack}, expected 17";
            });

            Check("character.max-hp-fractional", () =>
            {
                // 公式：(base + 局外成长 + 道具固定值 + 装备固定值) × (1 + Σ百分比)。
                // 局外成长仍是 Flat、Priority 1000；这里用真实管线结算，不另写一份公式。
                var sheet = new CharacterSheet(new CharacterStats(maxHp: 10f));
                sheet.Add(new StatModifier(CharacterStat.MaxHp, flat: 5,
                    priority: MetaBoosts.MetaBoostPriority, source: "meta.hp"));
                sheet.Add(new StatModifier(CharacterStat.MaxHp, flat: 10, priority: 0, source: "item.flat"));
                sheet.Add(new StatModifier(CharacterStat.MaxHp, percent: 0.1f, priority: 0, source: "item.pct-a"));
                sheet.Add(new StatModifier(CharacterStat.MaxHp, percent: 1.0f, priority: 0, source: "item.pct-b"));

                var resolved = sheet.Resolve();
                // (10 + 5 + 10) × (1 + 0.1 + 1.0) = 25 × 2.1 = 52.5（不取整）。
                return Math.Abs(resolved.MaxHp - 52.5f) < 0.0001f
                    ? null
                    : $"maxHp {resolved.MaxHp}, expected 52.5";
            });

            Check("character.max-hp-percent-additive", () =>
            {
                var sheet = new CharacterSheet(new CharacterStats(maxHp: 10f));
                sheet.Add(new StatModifier(CharacterStat.MaxHp, percent: 0.1f, source: "item.pct-a"));
                sheet.Add(new StatModifier(CharacterStat.MaxHp, percent: 0.1f, source: "item.pct-b"));

                var resolved = sheet.Resolve();
                // 百分比加法叠加：10 × (1 + 0.1 + 0.1) = 12，而不是 10 × 1.1 × 1.1 = 12.1。
                if (Math.Abs(resolved.MaxHp - 12f) >= 0.0001f)
                    return $"maxHp {resolved.MaxHp}, expected 12 (additive)";
                return Math.Abs(resolved.MaxHp - 12.1f) < 0.0001f
                    ? "percent modifiers compounded to 12.1"
                    : null;
            });

            Check("combat.player-hp-json-roundtrip", () =>
            {
                var config = new CombatConfig { PlayerHp = 52.5f };
                var error = config.Validate();
                if (error != null) return error;

                var parsed = CombatConfig.FromJson(config.ToJson());
                if (Math.Abs(parsed.PlayerHp - 52.5f) >= 0.0001f)
                    return $"roundtrip playerHp {parsed.PlayerHp}, expected 52.5";

                // 现有 Content 里的 int JSON 写法（26）仍要能读。
                var legacy = CombatConfig.FromJson(new JsonObject { ["playerHp"] = 26 });
                return Math.Abs(legacy.PlayerHp - 26f) < 0.0001f
                    ? null
                    : $"legacy playerHp {legacy.PlayerHp}, expected 26";
            });

            Check("character.priority-order-is-stable", () =>
            {
                var sheet = new CharacterSheet(new CharacterStats(attack: 10));
                sheet.Add(new StatModifier(CharacterStat.Attack, flat: 2, priority: 100, source: "late"));
                sheet.Add(new StatModifier(CharacterStat.Attack, flat: 1, priority: -10, source: "early-a"));
                sheet.Add(new StatModifier(CharacterStat.Attack, flat: 3, priority: -10, source: "early-b"));

                // 高优先级最后结算；同优先级保持加入顺序。
                var order = sheet.Modifiers;
                if (order.Count != 3) return $"modifiers {order.Count}, expected 3";
                if (order[0].Source != "early-a" || order[1].Source != "early-b" || order[2].Source != "late")
                    return $"order {order[0].Source},{order[1].Source},{order[2].Source}";

                // 同一张表重复结算结果必须确定。
                var first = sheet.Resolve();
                var second = sheet.Resolve();
                if (!first.Equals(second)) return "repeated Resolve is not deterministic";
                return first.Attack == 16 ? null : $"attack {first.Attack}, expected 16";
            });

            Check("character.negative-modifiers-clamp", () =>
            {
                var sheet = new CharacterSheet(new CharacterStats(maxHp: 5, attack: 3, defense: 1, move: 2, bodyLength: 2, segmentHp: 4));
                sheet.Add(new StatModifier(CharacterStat.MaxHp, flat: -100, source: "test.curse"));
                sheet.Add(new StatModifier(CharacterStat.Attack, flat: -100, source: "test.curse"));
                sheet.Add(new StatModifier(CharacterStat.Defense, flat: -100, source: "test.curse"));

                var resolved = sheet.Resolve();
                if (resolved.MaxHp != 1) return $"hp {resolved.MaxHp}, expected floor 1";
                if (resolved.Attack != 0) return $"attack {resolved.Attack}, expected floor 0";
                if (resolved.Defense != 0) return $"defense {resolved.Defense}, expected floor 0";
                return resolved.Move == 2 && resolved.BodyLength == 2 && resolved.SegmentHp == 4
                    ? null
                    : $"untouched stats changed: {resolved.Move}/{resolved.BodyLength}/{resolved.SegmentHp}";
            });

            Check("character.meta-boost-is-highest-priority", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;

                // 用现有 progression.json 的真实条目：hp +6、atk +2、def +0（等级不够一步）、
                // bodyLength +2、attackRange 跳过。
                var meta = MetaProgression.FromJson(new JsonObject
                {
                    ["upgrades"] = new JsonObject
                    {
                        ["hp"] = 3,
                        ["atk"] = 4,
                        ["def"] = 2,
                        ["bodyLength"] = 2,
                        ["attackRange"] = 2
                    }
                });

                var sheet = MetaBoosts.CreateSheet(content.Config.Combat, meta, content.Progression);
                var expectedSources = new[] { "hp", "atk", "def", "bodyLength" };
                var expectedFlats = new[] { 6, 2, 0, 2 };
                if (sheet.Modifiers.Count != expectedSources.Length)
                    return $"modifiers {sheet.Modifiers.Count}, expected {expectedSources.Length}";
                for (var i = 0; i < expectedSources.Length; i++)
                {
                    var modifier = sheet.Modifiers[i];
                    if (modifier.Priority != 1000)
                        return $"{modifier.Source} priority {modifier.Priority}, expected 1000";
                    if (modifier.Source != expectedSources[i])
                        return $"modifier {i} source '{modifier.Source}', expected '{expectedSources[i]}'";
                    if (modifier.Flat != expectedFlats[i])
                        return $"{modifier.Source} flat {modifier.Flat}, expected {expectedFlats[i]}";
                }

                var resolved = sheet.Resolve();
                var boosted = MetaBoosts.Apply(content.Config, meta, content.Progression);
                if (boosted.Combat.PlayerHp != 32 || boosted.Combat.PlayerAttack != 4
                    || boosted.Combat.PlayerDefense != 1 || boosted.Combat.PlayerMove != 1
                    || boosted.Combat.BodyLength != 4 || boosted.Combat.SegmentHp != 8)
                    return $"resolved {boosted.Combat.PlayerHp}/{boosted.Combat.PlayerAttack}/{boosted.Combat.PlayerDefense}/"
                        + $"{boosted.Combat.PlayerMove}/{boosted.Combat.BodyLength}/{boosted.Combat.SegmentHp}, expected 32/4/1/1/4/8";
                if (!resolved.Equals(new CharacterStats(
                        maxHp: boosted.Combat.PlayerHp,
                        attack: boosted.Combat.PlayerAttack,
                        defense: boosted.Combat.PlayerDefense,
                        move: boosted.Combat.PlayerMove,
                        bodyLength: boosted.Combat.BodyLength,
                        segmentHp: boosted.Combat.SegmentHp)))
                    return "Apply did not write the resolved stats back";

                // 冻结的旧 switch 实现：逐字段对照，确认行为没有被管线改动。
                var legacy = LegacyMetaApply(content.Config, meta, content.Progression);
                return SameConfig(boosted, legacy) ? null : "resolved config differs from the legacy switch";
            });
        }

        /// <summary>改动前的 MetaBoosts.Apply（switch 版）冻结副本，只用于等价性对照。</summary>
        private static GameConfig LegacyMetaApply(GameConfig baseConfig, MetaProgression meta, ProgressionConfig progression)
        {
            var combat = LegacyCloneCombat(baseConfig.Combat ?? new CombatConfig());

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
                        default: break;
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

        private static CombatConfig LegacyCloneCombat(CombatConfig source)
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

        private static bool SameConfig(GameConfig left, GameConfig right)
        {
            return left.Columns == right.Columns
                && left.Rows == right.Rows
                && left.StartLength == right.StartLength
                && left.FoodGrowth == right.FoodGrowth
                && left.FoodToDescend == right.FoodToDescend
                && Math.Abs(left.HazardChance - right.HazardChance) < 1e-9
                && Math.Abs(left.WallDensity - right.WallDensity) < 1e-9
                && left.TurnLimit == right.TurnLimit
                && left.DefaultLanguage == right.DefaultLanguage
                && SameCombat(left.Combat, right.Combat);
        }

        private static bool SameCombat(CombatConfig left, CombatConfig right)
        {
            return left.PlayerHp == right.PlayerHp
                && left.PlayerAttack == right.PlayerAttack
                && left.PlayerDefense == right.PlayerDefense
                && left.PlayerMove == right.PlayerMove
                && left.PlayerWeapon == right.PlayerWeapon
                && left.EnemyHp == right.EnemyHp
                && left.EnemyAttack == right.EnemyAttack
                && left.EnemyDefense == right.EnemyDefense
                && left.EnemyMove == right.EnemyMove
                && left.EnemyGold == right.EnemyGold
                && left.BossHp == right.BossHp
                && left.BossAttack == right.BossAttack
                && left.EnemyChargeTurns == right.EnemyChargeTurns
                && left.BodyLength == right.BodyLength
                && left.SegmentHp == right.SegmentHp
                && Math.Abs(left.RegenPerTurn - right.RegenPerTurn) < 1e-9;
        }
    }
}

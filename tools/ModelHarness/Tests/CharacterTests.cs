using System;
using Rougelike.Core.Json;
using Rougelike.Model;
using Rougelike.Model.Content;

namespace Rougelike.ModelHarness
{
    public static partial class SelfTest
    {
        /// <summary>
        /// 角色基础属性 + 优先级 StatModifier 管线。角色没有攻击力：
        /// 攻击属于武器（武器基础攻击 + 局外/装备加成），这里只覆盖剩余五项。
        /// 检查全部调用正式代码路径，并用一份冻结的旧 switch 实现做“行为逐字一致”的对照。
        /// </summary>
        private static void CharacterTests()
        {
            Check("character.base-stats-resolve", () =>
            {
                var baseStats = new CharacterStats(maxHp: 26, defense: 1, move: 1, bodyLength: 2, segmentHp: 8);
                var resolved = new CharacterSheet(baseStats).Resolve();
                if (!resolved.Equals(baseStats))
                    return $"resolved {resolved.MaxHp}/{resolved.Defense}/{resolved.Move}/{resolved.BodyLength}/{resolved.SegmentHp}";

                // 不可变值对象：With 返回新实例，原实例与其余字段都不受影响。
                var bumped = baseStats.With(CharacterStat.Defense, 9);
                if (baseStats.Defense != 1) return $"With mutated the original defense to {baseStats.Defense}";
                if (bumped.Defense != 9) return $"With defense {bumped.Defense}";
                if (!bumped.WithDefense(1).Equals(baseStats)) return "With helpers disagree";
                if (baseStats.WithMaxHp(30).MaxHp != 30) return "WithMaxHp did not replace max hp";
                return bumped.MaxHp == 26 && bumped.SegmentHp == 8 ? null : "With dropped other fields";
            });

            Check("character.flat-modifier-adds", () =>
            {
                var sheet = new CharacterSheet(new CharacterStats(defense: 2));
                sheet.Add(new StatModifier(CharacterStat.Defense, flat: 5, source: "test.flat"));
                var resolved = sheet.Resolve();
                return resolved.Defense == 7 ? null : $"defense {resolved.Defense}, expected 7";
            });

            Check("character.percent-modifier", () =>
            {
                // 五项属性同一公式：先加 Flat，再乘 (1 + ΣPercent)。
                var sheet = new CharacterSheet(new CharacterStats(defense: 10));
                sheet.Add(new StatModifier(CharacterStat.Defense, flat: 5, priority: 0, source: "test.flat"));
                sheet.Add(new StatModifier(CharacterStat.Defense, percent: 0.1f, priority: 1000, source: "test.percent"));

                // 先加 Flat：10 + 5 = 15；再乘 1.1 = 16.5。属性保留 float、不取整，
                // 所以结果是 16.5（旧版 int 会四舍五入成 17；现在只有伤害结算才取整）。
                // 如果先乘后加会得到 16，所以这条同时锁住运算次序。
                var resolved = sheet.Resolve();
                return Math.Abs(resolved.Defense - 16.5f) < 0.0001f
                    ? null
                    : $"defense {resolved.Defense}, expected 16.5";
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
                // 玩家属性都允许小数；int JSON（现有 Content）与 float JSON 都要能读。
                // 攻击不进玩家属性，而是独立的 weaponAttackBonus（可省略，默认 0）。
                var config = new CombatConfig
                {
                    PlayerHp = 52.5f,
                    PlayerDefense = 1.5f,
                    PlayerMove = 1.9f,
                    BodyLength = 2.9f,
                    SegmentHp = 8.5f,
                    WeaponAttackBonus = 1.5f
                };
                var error = config.Validate();
                if (error != null) return error;

                var parsed = CombatConfig.FromJson(config.ToJson());
                if (Math.Abs(parsed.PlayerHp - 52.5f) >= 0.0001f)
                    return $"roundtrip playerHp {parsed.PlayerHp}, expected 52.5";
                if (Math.Abs(parsed.PlayerDefense - 1.5f) >= 0.0001f)
                    return $"roundtrip playerDefense {parsed.PlayerDefense}, expected 1.5";
                if (Math.Abs(parsed.PlayerMove - 1.9f) >= 0.0001f)
                    return $"roundtrip playerMove {parsed.PlayerMove}, expected 1.9";
                if (Math.Abs(parsed.BodyLength - 2.9f) >= 0.0001f)
                    return $"roundtrip bodyLength {parsed.BodyLength}, expected 2.9";
                if (Math.Abs(parsed.SegmentHp - 8.5f) >= 0.0001f)
                    return $"roundtrip segmentHp {parsed.SegmentHp}, expected 8.5";
                if (Math.Abs(parsed.WeaponAttackBonus - 1.5f) >= 0.0001f)
                    return $"roundtrip weaponAttackBonus {parsed.WeaponAttackBonus}, expected 1.5";

                // 现有 Content 里的 int JSON 写法仍要能读（五项齐全）；weaponAttackBonus 可省略。
                var legacy = CombatConfig.FromJson(new JsonObject
                {
                    ["playerHp"] = 26,
                    ["playerDefense"] = 1,
                    ["playerMove"] = 1,
                    ["bodyLength"] = 2,
                    ["segmentHp"] = 8
                });
                return Math.Abs(legacy.PlayerHp - 26f) < 0.0001f
                    && Math.Abs(legacy.PlayerDefense - 1f) < 0.0001f
                    && Math.Abs(legacy.PlayerMove - 1f) < 0.0001f
                    && Math.Abs(legacy.BodyLength - 2f) < 0.0001f
                    && Math.Abs(legacy.SegmentHp - 8f) < 0.0001f
                    && Math.Abs(legacy.WeaponAttackBonus) < 0.0001f
                    ? null
                    : $"legacy stats {legacy.PlayerHp}/{legacy.PlayerDefense}/{legacy.PlayerMove}/"
                        + $"{legacy.BodyLength}/{legacy.SegmentHp}/{legacy.WeaponAttackBonus}, expected 26/1/1/2/8/0";
            });

            Check("character.priority-order-is-stable", () =>
            {
                var sheet = new CharacterSheet(new CharacterStats(defense: 10));
                sheet.Add(new StatModifier(CharacterStat.Defense, flat: 2, priority: 100, source: "late"));
                sheet.Add(new StatModifier(CharacterStat.Defense, flat: 1, priority: -10, source: "early-a"));
                sheet.Add(new StatModifier(CharacterStat.Defense, flat: 3, priority: -10, source: "early-b"));

                // 高优先级最后结算；同优先级保持加入顺序。
                var order = sheet.Modifiers;
                if (order.Count != 3) return $"modifiers {order.Count}, expected 3";
                if (order[0].Source != "early-a" || order[1].Source != "early-b" || order[2].Source != "late")
                    return $"order {order[0].Source},{order[1].Source},{order[2].Source}";

                // 同一张表重复结算结果必须确定。
                var first = sheet.Resolve();
                var second = sheet.Resolve();
                if (!first.Equals(second)) return "repeated Resolve is not deterministic";
                return first.Defense == 16 ? null : $"defense {first.Defense}, expected 16";
            });

            Check("character.negative-modifiers-clamp", () =>
            {
                var sheet = new CharacterSheet(new CharacterStats(maxHp: 5, defense: 1, move: 2, bodyLength: 2, segmentHp: 4));
                sheet.Add(new StatModifier(CharacterStat.MaxHp, flat: -100, source: "test.curse"));
                sheet.Add(new StatModifier(CharacterStat.Defense, flat: -100, source: "test.curse"));

                var resolved = sheet.Resolve();
                if (resolved.MaxHp != 1) return $"hp {resolved.MaxHp}, expected floor 1";
                if (resolved.Defense != 0) return $"defense {resolved.Defense}, expected floor 0";
                return resolved.Move == 2 && resolved.BodyLength == 2 && resolved.SegmentHp == 4
                    ? null
                    : $"untouched stats changed: {resolved.Move}/{resolved.BodyLength}/{resolved.SegmentHp}";
            });

            Check("character.meta-boost-is-highest-priority", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;

                // 用现有 progression.json 的真实条目：hp +6、def +0（等级不够一步）、
                // bodyLength +2、attackRange 跳过；atk 不再生成角色属性 modifier，
                // 而是写进 combat.weaponAttackBonus（4 级 / 每 2 级一步 = +2）。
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
                var expectedSources = new[] { "hp", "def", "bodyLength" };
                var expectedFlats = new[] { 6, 0, 2 };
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
                if (boosted.Combat.PlayerHp != 32 || Math.Abs(boosted.Combat.WeaponAttackBonus - 2f) > 0.0001f
                    || boosted.Combat.PlayerDefense != 1 || boosted.Combat.PlayerMove != 1
                    || boosted.Combat.BodyLength != 4 || boosted.Combat.SegmentHp != 8)
                    return $"resolved {boosted.Combat.PlayerHp}/{boosted.Combat.WeaponAttackBonus}/{boosted.Combat.PlayerDefense}/"
                        + $"{boosted.Combat.PlayerMove}/{boosted.Combat.BodyLength}/{boosted.Combat.SegmentHp}, expected 32/2/1/1/4/8";
                if (!resolved.Equals(new CharacterStats(
                        maxHp: boosted.Combat.PlayerHp,
                        defense: boosted.Combat.PlayerDefense,
                        move: boosted.Combat.PlayerMove,
                        bodyLength: boosted.Combat.BodyLength,
                        segmentHp: boosted.Combat.SegmentHp)))
                    return "Apply did not write the resolved stats back";

                // 冻结的旧 switch 实现：逐字段对照，确认行为没有被管线改动。
                var legacy = LegacyMetaApply(content.Config, meta, content.Progression);
                return SameConfig(boosted, legacy) ? null : "resolved config differs from the legacy switch";
            });

            Check("character.all-stats-float", () =>
            {
                // 五项属性同一公式：base 各 10，+10% 后全部是 11f，不提前取整。
                var sheet = AllStatsSheet(10f);
                foreach (var stat in AllStats())
                    sheet.Add(new StatModifier(stat, percent: 0.1f, source: "test.pct"));
                var resolved = sheet.Resolve();
                foreach (var stat in AllStats())
                {
                    var value = resolved.Get(stat);
                    if (Math.Abs(value - 11f) > 0.0001f)
                        return $"{stat} {value}, expected 11 (float, not rounded)";
                }

                // 再证一次“不提前取整”：+15% 时五项都保留 11.5，而不是 11 或 12。
                var halfSheet = AllStatsSheet(10f);
                foreach (var stat in AllStats())
                    halfSheet.Add(new StatModifier(stat, percent: 0.15f, source: "test.pct"));
                var half = halfSheet.Resolve();
                foreach (var stat in AllStats())
                {
                    var value = half.Get(stat);
                    if (Math.Abs(value - 11.5f) > 0.0001f)
                        return $"{stat} {value}, expected 11.5 (must not round early)";
                }
                return null;
            });

            Check("character.percent-rounding-and-damage", () =>
            {
                // 防御 10 +10% +10%：百分比加法叠加 → 12f（不是复利 12.1），且不取整。
                var sheet = new CharacterSheet(new CharacterStats(defense: 10));
                sheet.Add(new StatModifier(CharacterStat.Defense, percent: 0.1f, source: "item.pct-a"));
                sheet.Add(new StatModifier(CharacterStat.Defense, percent: 0.1f, source: "item.pct-b"));
                var resolved = sheet.Resolve();
                if (Math.Abs(resolved.Defense - 12f) > 0.0001f)
                    return $"defense {resolved.Defense}, expected 12 (additive, not 12.1)";

                // 攻击是武器的 float 属性，伤害仍在最终结算处取整：
                // 12 攻击防御 0 → 12 点；12.6 攻击 → 13 点（0.5 远离零）。
                var target = new Actor("enemy", ActorKind.Enemy, new Cell(1, 0), 10, 0, 0);
                var attacker = new Actor("player", ActorKind.Player, new Cell(0, 0), 10, 12f, 0);
                var damage = attacker.DamageAgainst(target);
                if (damage != 12) return $"damage {damage}, expected 12 (integer settlement)";

                var fractional = new Actor("player2", ActorKind.Player, new Cell(0, 0), 10, 12.6f, 0);
                var fractionalDamage = fractional.DamageAgainst(target);
                return fractionalDamage == 13
                    ? null
                    : $"fractional damage {fractionalDamage}, expected 13";
            });

            Check("character.body-length-floor", () =>
            {
                // 体长 2.9 → 生成蛇身时 floor 成总长 2（蛇头 + 1 节），不是 3 节。
                var run = BodyLengthRun(2.9f);
                if (run.Player.Body.Count + 1 != 2)
                    return $"bodyLength 2.9 built {run.Player.Body.Count + 1} nodes, expected 2 (head + 1 segment)";

                // 下限至少 1：0.4 → 总长 1，只剩蛇头、没有身体节。
                var tiny = BodyLengthRun(0.4f);
                return tiny.Player.Body.Count == 0
                    ? null
                    : $"bodyLength 0.4 built {tiny.Player.Body.Count} segments, expected 0 (head only)";
            });

            Check("character.move-floor", () =>
            {
                // 移动 1.9 → 每回合 floor 成 1 个行动点；2.9 → 2 个（取整只在行动点重置处）。
                var slow = ActionPointRun(1.9f);
                if (slow.ActionsLeft != 1)
                    return $"move 1.9 gave {slow.ActionsLeft} actions, expected 1";

                var quick = ActionPointRun(2.9f);
                if (quick.ActionsLeft != 2)
                    return $"move 2.9 gave {quick.ActionsLeft} actions, expected 2";

                // 下限至少 1：0.4 → 仍有 1 个行动点。
                var tiny = ActionPointRun(0.4f);
                return tiny.ActionsLeft == 1 ? null : $"move 0.4 gave {tiny.ActionsLeft} actions, expected 1";
            });
        }

        private static readonly CharacterStat[] FiveStats =
        {
            CharacterStat.MaxHp, CharacterStat.Defense,
            CharacterStat.Move, CharacterStat.BodyLength, CharacterStat.SegmentHp
        };

        private static CharacterStat[] AllStats() => FiveStats;

        /// <summary>五项基础值都是同一个数的属性表，用于“五项公式一致”的检查。</summary>
        private static CharacterSheet AllStatsSheet(float value)
            => new CharacterSheet(new CharacterStats(
                maxHp: value, defense: value,
                move: value, bodyLength: value, segmentHp: value));

        /// <summary>用真实的 LevelBuilder 生成一张只有玩家的小关卡，体长取配置里的 float 值。</summary>
        private static RunState BodyLengthRun(float bodyLength)
        {
            var config = SmallConfig();
            config.Combat = new CombatConfig { BodyLength = bodyLength };
            var level = new LevelDef
            {
                Id = "T_BODY",
                Chapter = "T",
                Rows = new[] { "#####", "#...#", "#####" },
                PlayerX = 2,
                PlayerY = 1
            };
            return LevelBuilder.Create(level, config, null, 1);
        }

        /// <summary>构造一个只有玩家、没有敌人的 RunState，并跑一次回合开始（行动点重置）。</summary>
        private static RunState ActionPointRun(float move)
        {
            var board = new Board(4, 3);
            var player = new Actor("player", ActorKind.Player, new Cell(1, 1), 10, 2, 0);
            var run = new RunState(board, player, new Actor[0], 1, new CombatConfig { PlayerMove = move });
            run.BeginTurn();
            return run;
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
                        case "weaponAttack":
                        case "playerAttack": combat.WeaponAttackBonus += amount; break;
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
                && left.PlayerDefense == right.PlayerDefense
                && left.PlayerMove == right.PlayerMove
                && left.PlayerWeapon == right.PlayerWeapon
                && left.WeaponAttackBonus == right.WeaponAttackBonus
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

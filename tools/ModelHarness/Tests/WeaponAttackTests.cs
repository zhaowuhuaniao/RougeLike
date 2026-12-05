using System;
using Rougelike.Core.Json;
using Rougelike.Model;
using Rougelike.Model.Content;

namespace Rougelike.ModelHarness
{
    public static partial class SelfTest
    {
        /// <summary>
        /// 攻击来源检查：武器 damage 是攻击 base，局外 atk 与装备攻击都加在武器上；
        /// 近战与远程共用同一个有效攻击，角色属性表里不再有攻击字段。
        /// </summary>
        private static void WeaponAttackTests()
        {
            Check("weapon.player-attack-comes-from-weapon", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;

                // 初始长剑 damage = 2，无局外/装备：角色基础攻击就是武器 damage。
                var run = DuelRun(content, content.Config, content.Weapons);
                if (Math.Abs(run.Player.Attack - 2f) > 0.0001f)
                    return $"player attack {run.Player.Attack}, expected weapon damage 2";
                if (Math.Abs(run.Player.EffectiveAttack - 2f) > 0.0001f)
                    return $"effective attack {run.Player.EffectiveAttack}, expected 2";

                // 走真实近战路径：撞向相邻敌人，伤害 = 武器攻击 - 防御（0）= 2。
                var result = new TurnEngine(run).Move(Direction.Right);
                if (!result.Attacked) return "bump did not attack";
                return result.DamageToEnemy == 2 ? null : $"melee damage {result.DamageToEnemy}, expected 2";
            });

            Check("weapon.meta-attack-adds-to-weapon", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;

                // progression.json 的 atk 每 2 级 +1；升到 4 级 = 两档 = +2。
                var meta = MetaProgression.FromJson(new JsonObject
                {
                    ["upgrades"] = new JsonObject { ["atk"] = 4 }
                });
                var boosted = MetaBoosts.Apply(content.Config, meta, content.Progression);
                if (Math.Abs(boosted.Combat.WeaponAttackBonus - 2f) > 0.0001f)
                    return $"weaponAttackBonus {boosted.Combat.WeaponAttackBonus}, expected 2";

                var run = DuelRun(content, boosted, content.Weapons);
                if (Math.Abs(run.Player.Attack - 4f) > 0.0001f)
                    return $"player attack {run.Player.Attack}, expected 2 + 2 = 4";
                if (Math.Abs(run.Player.EffectiveAttack - 4f) > 0.0001f)
                    return $"effective attack {run.Player.EffectiveAttack}, expected 4";

                // 删除攻击后，角色属性表里既没有 Attack 字段，也没有 CharacterStat.Attack。
                if (typeof(CharacterStats).GetProperty("Attack") != null)
                    return "CharacterStats still exposes an Attack property";
                if (Array.IndexOf(Enum.GetNames(typeof(CharacterStat)), "Attack") >= 0)
                    return "CharacterStat still has an Attack value";
                return null;
            });

            Check("weapon.equipment-attack-adds", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;

                var meta = MetaProgression.FromJson(new JsonObject
                {
                    ["upgrades"] = new JsonObject { ["atk"] = 4 }
                });
                var boosted = MetaBoosts.Apply(content.Config, meta, content.Progression);
                var run = DuelRun(content, boosted, content.Weapons, content.Equipment);
                if (!EquipmentService.Equip(run.Player, 0, "eq_spikes", content.Equipment))
                    return "could not equip eq_spikes on the snake body";

                // 武器 2 + 局外 2 + 装备 1 = 有效攻击 5。
                if (Math.Abs(run.Player.EffectiveAttack - 5f) > 0.0001f)
                    return $"effective attack {run.Player.EffectiveAttack}, expected 5";
                var damage = run.Player.DamageAgainst(run.Enemies[0]);
                return damage == 5 ? null : $"melee damage {damage}, expected 5";
            });

            Check("weapon.ranged-uses-effective-attack", () =>
            {
                var content = ContentBundle.Load(_contentRootForTests, out var error);
                if (content == null) return error;

                // 换成弓：武器 damage 仍是 2，装备 +1 后有效攻击 3。
                // 如果远程直接用 weapon.Damage，敌人只会掉 2 血；正确结果应是 3。
                var config = MetaBoosts.Apply(content.Config, null, null);
                config.Combat.PlayerWeapon = "wp_bow";
                var run = DuelRun(content, config, content.Weapons, content.Equipment, enemyBelow: true);
                if (!EquipmentService.Equip(run.Player, 0, "eq_spikes", content.Equipment))
                    return "could not equip eq_spikes on the snake body";
                if (Math.Abs(run.Player.EffectiveAttack - 3f) > 0.0001f)
                    return $"effective attack {run.Player.EffectiveAttack}, expected 3";
                if (run.PlayerWeapon == null || run.PlayerWeapon.Def.Damage != 2)
                    return "player bow is missing or its damage is not 2";

                var enemy = run.Enemies[0];
                var before = enemy.Hp;
                var result = new TurnEngine(run).Wait();
                if (result.ShotsFired == 0) return "bow did not fire";
                var dealt = before - enemy.Hp;
                return Math.Abs(dealt - 3f) < 0.001f
                    ? null
                    : $"ranged damage {dealt}, expected effective attack 3 (weapon damage is 2)";
            });
        }

        /// <summary>用真实的 LevelBuilder 构造一场决斗：玩家 (1,1)，敌人在右或下方。</summary>
        private static RunState DuelRun(ContentBundle content, GameConfig config, WeaponDatabase weapons,
            EquipmentDatabase equipment = null, bool enemyBelow = false)
        {
            var level = new LevelDef
            {
                Id = "T_ATTACK",
                Chapter = "T",
                Rows = new[] { "#...#", "#...#", "#####" },
                PlayerX = 1,
                PlayerY = 1
            };
            level.Enemies.Add(new EnemySpawn
            {
                X = enemyBelow ? 1 : 2,
                Y = enemyBelow ? 0 : 1,
                UnitId = "unit_sword"
            });
            return LevelBuilder.Create(level, config, weapons, 1, -1f, equipment,
                content.Items, content.Units);
        }
    }
}

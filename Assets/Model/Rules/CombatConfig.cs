using System;
using System.Globalization;
using Rougelike.Core.Json;

namespace Rougelike.Model
{
    /// <summary>
    /// 属于新的基于 Actor 的规则层的数值。它们位于 Content/data/game.json 的
    /// "combat" 下，因此调数值永远不用改代码。
    /// 玩家属性全部是 float（百分比结算可能产生 52.5 / 2.9），
    /// JSON 仍兼容原来的整数写法；行动点、体长节数等离散使用点在使用处取整。
    /// 角色没有攻击力：攻击 = 当前武器 damage + WeaponAttackBonus（局外）+ 装备攻击加成，
    /// 见 <see cref="LevelBuilder"/> 与 <see cref="Actor.EffectiveAttack"/>。
    /// </summary>
    public sealed class CombatConfig
    {
        public float PlayerHp = 26f;
        public float PlayerDefense = 1f;
        public float PlayerMove = 1f;
        public string PlayerWeapon = "wp_sword";

        /// <summary>
        /// 局外攻击加成：直接加在武器基础攻击上（武器攻击 +1/级），
        /// 不进 <see cref="CharacterStats"/>。JSON key 为 weaponAttackBonus，可省略，默认 0。
        /// </summary>
        public float WeaponAttackBonus = 0f;

        public int EnemyHp = 6;
        public int EnemyAttack = 2;
        public int EnemyDefense = 0;
        public int EnemyMove = 1;
        public int EnemyGold = 1;
        public int BossHp = 40;
        public int BossAttack = 6;

        /// <summary>敌人一次蓄力要经过几个环境阶段；1 = 本回合预警、下个环境阶段出手。</summary>
        public int EnemyChargeTurns = 1;

        /// <summary>玩家蛇：总长度（蛇头 + 身体节）；生成蛇身时向下取整，拖尾节数由 floor(BodyLength) - 1 得出。</summary>
        public float BodyLength = 2f;
        public float SegmentHp = 8f;
        public double RegenPerTurn = 0.5;

        public static CombatConfig FromJson(JsonObject root)
        {
            if (root == null) return new CombatConfig();
            return new CombatConfig
            {
                // 玩家属性都用 float 读取：int JSON（26）与小数 JSON（52.5）都能解析。
                PlayerHp = ReadFloat(root, "playerHp", 26f),
                PlayerDefense = ReadFloat(root, "playerDefense", 1f),
                PlayerMove = ReadFloat(root, "playerMove", 1f),
                PlayerWeapon = root.GetString("playerWeapon", "wp_sword"),
                // 可选字段：旧 game.json 没有这一项时按 0 处理。
                WeaponAttackBonus = ReadFloat(root, "weaponAttackBonus", 0f),
                EnemyHp = root.GetInt("enemyHp", 6),
                EnemyAttack = root.GetInt("enemyAttack", 2),
                EnemyDefense = root.GetInt("enemyDefense", 0),
                EnemyMove = root.GetInt("enemyMove", 1),
                EnemyGold = root.GetInt("enemyGold", 1),
                BossHp = root.GetInt("bossHp", 40),
                BossAttack = root.GetInt("bossAttack", 6),
                EnemyChargeTurns = root.GetInt("enemyChargeTurns", 1),
                BodyLength = ReadFloat(root, "bodyLength", 2f),
                SegmentHp = ReadFloat(root, "segmentHp", 8f),
                RegenPerTurn = root.GetDouble("regenPerTurn", 0.5)
            };
        }

        /// <summary>
        /// 读取一个 float 属性：常规 JSON（int / double / 字符串数字）走 GetDouble，
        /// 同时补上 float 值（GetDouble 目前不识别 float），
        /// 保证 ToJson → FromJson 的浮点往返不丢失。
        /// </summary>
        private static float ReadFloat(JsonObject root, string key, float fallback)
        {
            if (root.TryGetValue(key, out var value) && value is float single) return single;
            return (float)root.GetDouble(key, fallback);
        }

        public JsonObject ToJson()
        {
            return new JsonObject
            {
                // 玩家属性都写成 double：JsonObject.GetDouble 识别 int/long/double/string，float 值会走 fallback。
                // 整数值仍序列化成 26，现有 int JSON 与 CSV 数值表不需要迁移。
                ["playerHp"] = (double)PlayerHp,
                ["playerDefense"] = (double)PlayerDefense,
                ["playerMove"] = (double)PlayerMove,
                ["playerWeapon"] = PlayerWeapon,
                ["weaponAttackBonus"] = (double)WeaponAttackBonus,
                ["enemyHp"] = EnemyHp,
                ["enemyAttack"] = EnemyAttack,
                ["enemyDefense"] = EnemyDefense,
                ["enemyMove"] = EnemyMove,
                ["enemyGold"] = EnemyGold,
                ["enemyChargeTurns"] = EnemyChargeTurns,
                ["bodyLength"] = (double)BodyLength,
                ["segmentHp"] = (double)SegmentHp,
                ["regenPerTurn"] = RegenPerTurn
            };
        }

        public string Validate()
        {
            if (PlayerHp < 1f || PlayerHp > 999f)
                return $"combat.playerHp must be 1..999 (got {Number(PlayerHp)})";
            if (EnemyHp < 1 || EnemyHp > 999) return $"combat.enemyHp must be 1..999 (got {EnemyHp})";
            if (WeaponAttackBonus < 0f || WeaponAttackBonus > 99f)
                return $"combat.weaponAttackBonus must be 0..99 (got {Number(WeaponAttackBonus)})";
            if (EnemyAttack < 0 || EnemyAttack > 99) return $"combat.enemyAttack must be 0..99 (got {EnemyAttack})";
            if (PlayerDefense < 0f || PlayerDefense > 99f)
                return $"combat.playerDefense must be 0..99 (got {Number(PlayerDefense)})";
            if (EnemyDefense < 0 || EnemyDefense > 99) return $"combat.enemyDefense must be 0..99 (got {EnemyDefense})";
            if (PlayerMove < 1f || PlayerMove > 4f)
                return $"combat.playerMove must be 1..4 (got {Number(PlayerMove)})";
            if (EnemyMove < 1 || EnemyMove > 4) return $"combat.enemyMove must be 1..4 (got {EnemyMove})";
            if (EnemyChargeTurns < 1 || EnemyChargeTurns > 5) return $"combat.enemyChargeTurns must be 1..5 (got {EnemyChargeTurns})";
            if (BodyLength < 2f || BodyLength > 20f)
                return $"combat.bodyLength must be 2..20 (got {Number(BodyLength)})";
            if (SegmentHp < 1f || SegmentHp > 99f)
                return $"combat.segmentHp must be 1..99 (got {Number(SegmentHp)})";
            if (RegenPerTurn < 0 || RegenPerTurn > 5) return $"combat.regenPerTurn must be 0..5 (got {RegenPerTurn})";
            return null;
        }

        /// <summary>错误信息里的数字统一用不变文化输出，避免不同区域设置下小数点/分隔符不一致。</summary>
        private static string Number(float value) => value.ToString(CultureInfo.InvariantCulture);
    }
}

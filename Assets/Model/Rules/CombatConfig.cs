using System;
using System.Globalization;
using Rougelike.Core.Json;

namespace Rougelike.Model
{
    /// <summary>
    /// 属于新的基于 Actor 的规则层的数值。它们位于 Content/data/game.json 的
    /// "combat" 下，因此调数值永远不用改代码。
    /// PlayerHp 允许小数（百分比结算可能产生 52.5），JSON 仍兼容原来的整数写法。
    /// </summary>
    public sealed class CombatConfig
    {
        public float PlayerHp = 26f;
        public int PlayerAttack = 2;
        public int PlayerDefense = 1;
        public int PlayerMove = 1;
        public string PlayerWeapon = "wp_sword";

        public int EnemyHp = 6;
        public int EnemyAttack = 2;
        public int EnemyDefense = 0;
        public int EnemyMove = 1;
        public int EnemyGold = 1;
        public int BossHp = 40;
        public int BossAttack = 6;

        /// <summary>敌人一次蓄力要经过几个环境阶段；1 = 本回合预警、下个环境阶段出手。</summary>
        public int EnemyChargeTurns = 1;

        /// <summary>玩家蛇：拖尾的身体段数由 BodyLength - 1 得出。</summary>
        public int BodyLength = 2;
        public int SegmentHp = 8;
        public double RegenPerTurn = 0.5;

        public static CombatConfig FromJson(JsonObject root)
        {
            if (root == null) return new CombatConfig();
            return new CombatConfig
            {
                // 用 double/float 读取，int JSON（26）与小数 JSON（52.5）都能解析。
                PlayerHp = ReadPlayerHp(root),
                PlayerAttack = root.GetInt("playerAttack", 2),
                PlayerDefense = root.GetInt("playerDefense", 1),
                PlayerMove = root.GetInt("playerMove", 1),
                PlayerWeapon = root.GetString("playerWeapon", "wp_sword"),
                EnemyHp = root.GetInt("enemyHp", 6),
                EnemyAttack = root.GetInt("enemyAttack", 2),
                EnemyDefense = root.GetInt("enemyDefense", 0),
                EnemyMove = root.GetInt("enemyMove", 1),
                EnemyGold = root.GetInt("enemyGold", 1),
                BossHp = root.GetInt("bossHp", 40),
                BossAttack = root.GetInt("bossAttack", 6),
                EnemyChargeTurns = root.GetInt("enemyChargeTurns", 1),
                BodyLength = root.GetInt("bodyLength", 2),
                SegmentHp = root.GetInt("segmentHp", 8),
                RegenPerTurn = root.GetDouble("regenPerTurn", 0.5)
            };
        }

        /// <summary>
        /// 读取玩家最大生命：常规 JSON 走 GetDouble，同时补上 float 值（GetDouble 目前不识别 float），
        /// 保证 ToJson → FromJson 的浮点往返不丢失。
        /// </summary>
        private static float ReadPlayerHp(JsonObject root)
        {
            if (root.TryGetValue("playerHp", out var value) && value is float single) return single;
            return (float)root.GetDouble("playerHp", 26);
        }

        public JsonObject ToJson()
        {
            return new JsonObject
            {
                // 写成 double：JsonObject.GetDouble 识别 int/long/double/string，float 值会走 fallback。
                ["playerHp"] = (double)PlayerHp,
                ["playerAttack"] = PlayerAttack,
                ["playerDefense"] = PlayerDefense,
                ["playerMove"] = PlayerMove,
                ["playerWeapon"] = PlayerWeapon,
                ["enemyHp"] = EnemyHp,
                ["enemyAttack"] = EnemyAttack,
                ["enemyDefense"] = EnemyDefense,
                ["enemyMove"] = EnemyMove,
                ["enemyGold"] = EnemyGold,
                ["enemyChargeTurns"] = EnemyChargeTurns,
                ["bodyLength"] = BodyLength,
                ["segmentHp"] = SegmentHp,
                ["regenPerTurn"] = RegenPerTurn
            };
        }

        public string Validate()
        {
            if (PlayerHp < 1f || PlayerHp > 999f)
                return $"combat.playerHp must be 1..999 (got {PlayerHp.ToString(CultureInfo.InvariantCulture)})";
            if (EnemyHp < 1 || EnemyHp > 999) return $"combat.enemyHp must be 1..999 (got {EnemyHp})";
            if (PlayerAttack < 0 || PlayerAttack > 99) return $"combat.playerAttack must be 0..99 (got {PlayerAttack})";
            if (EnemyAttack < 0 || EnemyAttack > 99) return $"combat.enemyAttack must be 0..99 (got {EnemyAttack})";
            if (PlayerDefense < 0 || PlayerDefense > 99) return $"combat.playerDefense must be 0..99 (got {PlayerDefense})";
            if (EnemyDefense < 0 || EnemyDefense > 99) return $"combat.enemyDefense must be 0..99 (got {EnemyDefense})";
            if (PlayerMove < 1 || PlayerMove > 4) return $"combat.playerMove must be 1..4 (got {PlayerMove})";
            if (EnemyMove < 1 || EnemyMove > 4) return $"combat.enemyMove must be 1..4 (got {EnemyMove})";
            if (EnemyChargeTurns < 1 || EnemyChargeTurns > 5) return $"combat.enemyChargeTurns must be 1..5 (got {EnemyChargeTurns})";
            if (BodyLength < 2 || BodyLength > 20) return $"combat.bodyLength must be 2..20 (got {BodyLength})";
            if (SegmentHp < 1 || SegmentHp > 99) return $"combat.segmentHp must be 1..99 (got {SegmentHp})";
            if (RegenPerTurn < 0 || RegenPerTurn > 5) return $"combat.regenPerTurn must be 0..5 (got {RegenPerTurn})";
            return null;
        }
    }
}

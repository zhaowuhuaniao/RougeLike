using System;
using Rougelike.Core.Json;

namespace Rougelike.Model
{
    /// <summary>
    /// 属于新的基于 Actor 的规则层的数值。它们位于 Content/data/game.json 的
    /// "combat" 下，因此调数值永远不用改代码。
    /// </summary>
    public sealed class CombatConfig
    {
        public int PlayerHp = 26;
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
                PlayerHp = root.GetInt("playerHp", 26),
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

        public JsonObject ToJson()
        {
            return new JsonObject
            {
                ["playerHp"] = PlayerHp,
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
            if (PlayerHp < 1 || PlayerHp > 999) return $"combat.playerHp must be 1..999 (got {PlayerHp})";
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

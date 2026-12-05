using System;
using Rougelike.Core.Json;

namespace Rougelike.Model
{
    /// <summary>
    /// Unit numbers that belong to the new actor-based rules. They live in
    /// Content/data/game.json under "combat" so tuning never touches code.
    /// </summary>
    public sealed class CombatConfig
    {
        public int PlayerHp = 26;
        public int PlayerAttack = 2;
        public int PlayerDefense = 1;
        public int PlayerMove = 1;

        public int EnemyHp = 6;
        public int EnemyAttack = 2;
        public int EnemyDefense = 0;
        public int EnemyMove = 1;

        public static CombatConfig FromJson(JsonObject root)
        {
            if (root == null) return new CombatConfig();
            return new CombatConfig
            {
                PlayerHp = root.GetInt("playerHp", 26),
                PlayerAttack = root.GetInt("playerAttack", 2),
                PlayerDefense = root.GetInt("playerDefense", 1),
                PlayerMove = root.GetInt("playerMove", 1),
                EnemyHp = root.GetInt("enemyHp", 6),
                EnemyAttack = root.GetInt("enemyAttack", 2),
                EnemyDefense = root.GetInt("enemyDefense", 0),
                EnemyMove = root.GetInt("enemyMove", 1)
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
                ["enemyHp"] = EnemyHp,
                ["enemyAttack"] = EnemyAttack,
                ["enemyDefense"] = EnemyDefense,
                ["enemyMove"] = EnemyMove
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
            return null;
        }
    }
}

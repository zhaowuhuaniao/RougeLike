using System;
using Rougelike.Core.Json;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Model
{
    public enum WeaponKind
    {
        Melee,
        Ranged
    }

    public enum FirePattern
    {
        Burst,
        Spread,
        Radial
    }

    public enum BulletType
    {
        Projectile,
        Laser,
        Chain
    }

    /// <summary>Weapon definition from Content/data/weapons.json. One weapon per run, carried on the head.</summary>
    public sealed class WeaponDef
    {
        public string Id;
        public string NameKey;
        public WeaponKind Kind;
        public int Damage;
        public int Cooldown;
        public int Range;
        public FirePattern Pattern = FirePattern.Burst;
        public BulletType Bullet = BulletType.Projectile;
        public int BulletCount = 1;
        public int Pierce;
        public double Speed = 500;
        public double SpreadAngle = 15;
        public double RadialStartAngle = 0;
        public double RadialArc = 360;
        public int ChainCount = 1;
        public int ChainRadius = 2;

        /// <summary>Player bullets advance this many cells per turn (GDD: 10).</summary>
        public int PlayerCellsPerTurn = 10;

        public static WeaponDef FromJson(JsonObject root)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            return new WeaponDef
            {
                Id = root.GetString("id"),
                NameKey = root.GetString("nameKey"),
                Kind = ParseEnum(root.GetString("kind"), WeaponKind.Melee),
                Damage = root.GetInt("damage", 1),
                Cooldown = root.GetInt("cooldown", 0),
                Range = root.GetInt("range", 1),
                Pattern = ParseEnum(root.GetString("firePattern"), FirePattern.Burst),
                Bullet = ParseEnum(root.GetString("bulletType"), BulletType.Projectile),
                BulletCount = root.GetInt("bulletCount", 1),
                Pierce = root.GetInt("pierce", 0),
                Speed = root.GetDouble("speed", 500),
                SpreadAngle = root.GetDouble("spreadAngle", 15),
                RadialStartAngle = root.GetDouble("radialStartAngle", 0),
                RadialArc = root.GetDouble("radialArc", 360),
                ChainCount = root.GetInt("chainCount", 1),
                ChainRadius = root.GetInt("chainRadius", 2),
                PlayerCellsPerTurn = root.GetInt("playerCellsPerTurn", 10)
            };
        }

        public string Validate()
        {
            if (string.IsNullOrEmpty(Id)) return "weapon.id is required";
            if (string.IsNullOrEmpty(NameKey)) return $"{Id}: nameKey is required";
            if (Damage < 1) return $"{Id}: damage must be >= 1";
            if (Cooldown < 0) return $"{Id}: cooldown must be >= 0";
            if (Range < 1) return $"{Id}: range must be >= 1";
            if (Kind == WeaponKind.Melee && Range != 1) return $"{Id}: melee range must be 1";
            if (Kind == WeaponKind.Ranged)
            {
                if (BulletCount < 1) return $"{Id}: bulletCount must be >= 1";
                if (Speed <= 0) return $"{Id}: speed must be > 0";
                if (Pierce < 0) return $"{Id}: pierce must be >= 0";
            }
            return null;
        }

        private static T ParseEnum<T>(string text, T fallback) where T : struct
        {
            if (string.IsNullOrEmpty(text)) return fallback;
            return Enum.TryParse<T>(text, true, out var value) ? value : fallback;
        }
    }

    /// <summary>Runtime weapon: cooldown bookkeeping plus the definition.</summary>
    public sealed class WeaponState
    {
        public WeaponState(WeaponDef def)
        {
            Def = def ?? throw new ArgumentNullException(nameof(def));
        }

        public WeaponDef Def { get; }
        public int CooldownRemaining { get; private set; }
        public bool Ready => CooldownRemaining <= 0;

        public void Consume()
        {
            CooldownRemaining = Math.Max(1, Def.Cooldown);
        }

        public void Tick()
        {
            if (CooldownRemaining > 0) CooldownRemaining--;
        }
    }
}

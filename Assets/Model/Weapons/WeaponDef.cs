using System;
using Rougelike.Core.Json;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Model
{
    /// <summary>武器大类：近战固定 1 格，远程走子弹/射线结算。</summary>
    public enum WeaponKind
    {
        /// <summary>近战：只能攻击贴身格，不生成子弹。</summary>
        Melee,
        /// <summary>远程：按弹型与发射模式生成子弹或射线。</summary>
        Ranged
    }

    /// <summary>远程武器的发射方式。</summary>
    public enum FirePattern
    {
        /// <summary>连发：蛇头两侧各一次，每次按 bulletCount 齐射。</summary>
        Burst,
        /// <summary>扇形：以两侧方向为中心，按 spreadAngle 展开 bulletCount 发。</summary>
        Spread,
        /// <summary>环形：绕蛇头按 radialStartAngle/radialArc 均匀铺 bulletCount 发，忽略朝向。</summary>
        Radial
    }

    /// <summary>子弹命中方式。</summary>
    public enum BulletType
    {
        /// <summary>实体弹：逐格飞行，可按 pierce 穿透多个目标。</summary>
        Projectile,
        /// <summary>激光：沿射线贯穿，直到射程或墙体。</summary>
        Laser,
        /// <summary>连锁：命中首个敌人后跳向附近目标，最多 chainCount 次。</summary>
        Chain
    }

    /// <summary>武器定义，来自 Content/data/weapons.json。一局只有一把武器，挂在蛇头上。</summary>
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

        /// <summary>玩家子弹每回合前进的格数（GDD：10）。</summary>
        public int PlayerCellsPerTurn = 10;

        /// <summary>从 weapons.json 的一条记录构造定义；字段缺省时用与 Validate 一致的默认值。</summary>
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

        /// <summary>
        /// 校验武器定义；返回 null 表示通过，否则返回错误文案。
        /// 近战强制 range = 1；只有远程才校验弹数、速度与穿透。
        /// </summary>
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

        /// <summary>忽略大小写解析枚举名；文本为空或无法识别时回落到 fallback，不抛异常。</summary>
        private static T ParseEnum<T>(string text, T fallback) where T : struct
        {
            if (string.IsNullOrEmpty(text)) return fallback;
            return Enum.TryParse<T>(text, true, out var value) ? value : fallback;
        }
    }

    /// <summary>运行时武器：冷却记账，外加武器定义。</summary>
    public sealed class WeaponState
    {
        /// <summary>绑定武器定义；定义不能为空，冷却从 0（就绪）开始。</summary>
        public WeaponState(WeaponDef def)
        {
            Def = def ?? throw new ArgumentNullException(nameof(def));
        }

        public WeaponDef Def { get; }
        /// <summary>剩余冷却回合数；0 表示可以开火。</summary>
        public int CooldownRemaining { get; private set; }
        /// <summary>武器是否已就绪（冷却归零）。</summary>
        public bool Ready => CooldownRemaining <= 0;

        /// <summary>
        /// 开火后进入冷却：取武器 cooldown 且至少为 1，保证 Consume 之后 Ready 立即变为 false；
        /// 之后由结算阶段的 Tick 每回合减 1。
        /// </summary>
        public void Consume()
        {
            CooldownRemaining = Math.Max(1, Def.Cooldown);
        }

        /// <summary>回合结束时冷却 -1；已就绪时保持不变，不会减成负数。</summary>
        public void Tick()
        {
            if (CooldownRemaining > 0) CooldownRemaining--;
        }
    }
}

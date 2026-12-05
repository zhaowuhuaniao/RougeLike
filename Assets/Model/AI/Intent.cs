using System;
using System.Collections.Generic;

namespace Rougelike.Model.Ai
{
    /// <summary>
    /// Decision produced by the behavior tree for one enemy and one turn.
    /// SkillId names the skill that produced it and is validated against SkillRegistry.
    /// </summary>
    public readonly struct Intent
    {
        public Intent(EnemyIntent kind, string skillId = null)
        {
            Kind = kind;
            SkillId = skillId;
        }

        public EnemyIntent Kind { get; }
        public string SkillId { get; }

        public static Intent None => new Intent(EnemyIntent.Idle);

        public static Intent Move(string skill = Skills.Move) => new Intent(EnemyIntent.Move, skill);
        public static Intent Charge(string skill = Skills.Charge) => new Intent(EnemyIntent.Charge, skill);
        public static Intent Attack(string skill = Skills.Attack) => new Intent(EnemyIntent.Attack, skill);
        public static Intent Idle(string skill = Skills.Idle) => new Intent(EnemyIntent.Idle, skill);
    }

    public static class Skills
    {
        public const string Charge = "skill.charge";
        public const string Attack = "skill.attack";
        public const string Move = "skill.move";
        public const string Idle = "skill.idle";
    }

    public sealed class SkillDef
    {
        public SkillDef(string id, Func<BtContext, Intent> decide, int cooldown = 0, int maxConsecutive = 0)
        {
            Id = id;
            Decide = decide;
            Cooldown = Math.Max(0, cooldown);
            MaxConsecutive = Math.Max(0, maxConsecutive);
        }

        public string Id { get; }
        public Func<BtContext, Intent> Decide { get; }

        /// <summary>Turns the skill is unavailable after use (0 = no gate).</summary>
        public int Cooldown { get; }

        /// <summary>How many turns in a row the skill may fire before a MaxConsecutive gate blocks it (0 = unlimited).</summary>
        public int MaxConsecutive { get; }
    }

    public static class SkillRegistry
    {
        private static readonly Dictionary<string, SkillDef> Defs = new Dictionary<string, SkillDef>(StringComparer.Ordinal);

        static SkillRegistry()
        {
            RegisterDefaults();
        }

        public static void RegisterDefaults()
        {
            Defs.Clear();
            Register(new SkillDef(Skills.Charge, _ => Intent.Charge(Skills.Charge)));
            Register(new SkillDef(Skills.Attack, _ => Intent.Attack(Skills.Attack)));
            Register(new SkillDef(Skills.Move, _ => Intent.Move(Skills.Move)));
            Register(new SkillDef(Skills.Idle, _ => Intent.Idle(Skills.Idle)));
        }

        public static void Register(SkillDef def)
        {
            if (def == null || string.IsNullOrEmpty(def.Id)) return;
            Defs[def.Id] = def;
        }

        public static bool TryGet(string id, out SkillDef def)
            => Defs.TryGetValue(id ?? string.Empty, out def);

        public static bool Contains(string id) => !string.IsNullOrEmpty(id) && Defs.ContainsKey(id);

        public static IEnumerable<SkillDef> All => Defs.Values;
    }

    public static class BtPredicateRegistry
    {
        private static readonly Dictionary<string, Func<BtContext, bool>> Defs =
            new Dictionary<string, Func<BtContext, bool>>(StringComparer.Ordinal);

        static BtPredicateRegistry()
        {
            RegisterDefaults();
        }

        public static void RegisterDefaults()
        {
            Defs.Clear();
            Defs["weapon-ready"] = ctx => ctx.WeaponReady;
            Defs["adjacent"] = ctx => ctx.Adjacent;
            Defs["can-charge"] = ctx => ctx.CanCharge;
            Defs["line-of-sight"] = ctx => ctx.LineOfSight;
            Defs["low-hp"] = ctx => ctx.HpPercent <= 0.5;
            Defs["near"] = ctx => ctx.Distance <= 2;
            Defs["far"] = ctx => ctx.Distance >= 4;
            Defs["charging"] = ctx => ctx.IsCharging;
        }

        public static void Register(string id, Func<BtContext, bool> predicate)
        {
            if (string.IsNullOrEmpty(id) || predicate == null) return;
            Defs[id] = predicate;
        }

        public static bool TryGet(string id, out Func<BtContext, bool> predicate)
            => Defs.TryGetValue(id ?? string.Empty, out predicate);

        public static bool Contains(string id) => !string.IsNullOrEmpty(id) && Defs.ContainsKey(id);
    }
}

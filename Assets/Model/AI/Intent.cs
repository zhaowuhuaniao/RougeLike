using System;
using System.Collections.Generic;

namespace Rougelike.Model.Ai
{
    /// <summary>
    /// 行为树为单个敌人、单个回合产生的决策。
    /// SkillId 指明产生它的技能，并会对照 SkillRegistry 校验。
    /// </summary>
    public readonly struct Intent
    {
        /// <summary>构造一个意图；skillId 可省略，行为树产生的意图通常带上技能 id 以便记录冷却与连击。</summary>
        public Intent(EnemyIntent kind, string skillId = null)
        {
            Kind = kind;
            SkillId = skillId;
        }

        public EnemyIntent Kind { get; }
        public string SkillId { get; }

        /// <summary>不产生任何动作的意图（行为树失败时的兜底）。</summary>
        public static Intent None => new Intent(EnemyIntent.Idle);

        /// <summary>生成“移动”意图；默认技能 id 为 skill.move。</summary>
        public static Intent Move(string skill = Skills.Move) => new Intent(EnemyIntent.Move, skill);
        /// <summary>生成“蓄力”意图；默认技能 id 为 skill.charge。</summary>
        public static Intent Charge(string skill = Skills.Charge) => new Intent(EnemyIntent.Charge, skill);
        /// <summary>生成“攻击”意图；默认技能 id 为 skill.attack。</summary>
        public static Intent Attack(string skill = Skills.Attack) => new Intent(EnemyIntent.Attack, skill);
        /// <summary>生成“待机”意图；默认技能 id 为 skill.idle。</summary>
        public static Intent Idle(string skill = Skills.Idle) => new Intent(EnemyIntent.Idle, skill);
    }

    /// <summary>内置技能 id 常量；behaviors.json 里 action.skill / cooldownGate.skill 等字段引用这些字符串。</summary>
    public static class Skills
    {
        public const string Charge = "skill.charge";
        public const string Attack = "skill.attack";
        public const string Move = "skill.move";
        public const string Idle = "skill.idle";
    }

    /// <summary>一个可注册技能的定义：决策函数 + 冷却与连续触发上限。</summary>
    public sealed class SkillDef
    {
        /// <summary>构造技能定义；cooldown / maxConsecutive 为负时按 0 处理（表示不设门）。</summary>
        public SkillDef(string id, Func<BtContext, Intent> decide, int cooldown = 0, int maxConsecutive = 0)
        {
            Id = id;
            Decide = decide;
            Cooldown = Math.Max(0, cooldown);
            MaxConsecutive = Math.Max(0, maxConsecutive);
        }

        public string Id { get; }
        public Func<BtContext, Intent> Decide { get; }

        /// <summary>技能使用后不可用的回合数（0 = 不设门）。</summary>
        public int Cooldown { get; }

        /// <summary>技能可连续触发的回合数，超过后由 MaxConsecutive 门拦下（0 = 不限制）。</summary>
        public int MaxConsecutive { get; }
    }

    /// <summary>全局技能注册表；加载 behaviors.json 时按 id 查表校验并取决策函数。</summary>
    public static class SkillRegistry
    {
        private static readonly Dictionary<string, SkillDef> Defs = new Dictionary<string, SkillDef>(StringComparer.Ordinal);

        /// <summary>静态构造：先装入内置技能，保证不额外注册时 behaviors.json 也能直接引用。</summary>
        static SkillRegistry()
        {
            RegisterDefaults();
        }

        /// <summary>（重新）注册四个内置技能：蓄力、攻击、移动、待机；会先清空，便于测试复位。</summary>
        public static void RegisterDefaults()
        {
            Defs.Clear();
            Register(new SkillDef(Skills.Charge, _ => Intent.Charge(Skills.Charge)));
            Register(new SkillDef(Skills.Attack, _ => Intent.Attack(Skills.Attack)));
            Register(new SkillDef(Skills.Move, _ => Intent.Move(Skills.Move)));
            Register(new SkillDef(Skills.Idle, _ => Intent.Idle(Skills.Idle)));
        }

        /// <summary>注册或覆盖一个技能；def 为 null 或 id 为空时忽略，不抛异常。</summary>
        public static void Register(SkillDef def)
        {
            if (def == null || string.IsNullOrEmpty(def.Id)) return;
            Defs[def.Id] = def;
        }

        /// <summary>按 id 查技能；id 为 null 时按空串查，取不到返回 false。</summary>
        public static bool TryGet(string id, out SkillDef def)
            => Defs.TryGetValue(id ?? string.Empty, out def);

        /// <summary>该技能 id 是否已注册。</summary>
        public static bool Contains(string id) => !string.IsNullOrEmpty(id) && Defs.ContainsKey(id);

        public static IEnumerable<SkillDef> All => Defs.Values;
    }

    /// <summary>行为树谓词注册表；behaviors.json 的 condition.predicate 按 id 在这里查。</summary>
    public static class BtPredicateRegistry
    {
        private static readonly Dictionary<string, Func<BtContext, bool>> Defs =
            new Dictionary<string, Func<BtContext, bool>>(StringComparer.Ordinal);

        /// <summary>静态构造：先装入内置谓词。</summary>
        static BtPredicateRegistry()
        {
            RegisterDefaults();
        }

        /// <summary>
        /// 注册内置谓词；会先清空，便于测试复位。阈值固定：low-hp 为 50% 生命，
        /// near 为 2 格内，far 为 4 格及以上。
        /// </summary>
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
            Defs["recovering"] = ctx => ctx.IsRecovering;
        }

        /// <summary>注册或覆盖一个谓词；id 为空或 predicate 为 null 时忽略。</summary>
        public static void Register(string id, Func<BtContext, bool> predicate)
        {
            if (string.IsNullOrEmpty(id) || predicate == null) return;
            Defs[id] = predicate;
        }

        /// <summary>按 id 查谓词；id 为 null 时按空串查，取不到返回 false。</summary>
        public static bool TryGet(string id, out Func<BtContext, bool> predicate)
            => Defs.TryGetValue(id ?? string.Empty, out predicate);

        /// <summary>该谓词 id 是否已注册。</summary>
        public static bool Contains(string id) => !string.IsNullOrEmpty(id) && Defs.ContainsKey(id);
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;

namespace Rougelike.Model
{
    /// <summary>一次多段攻击里“真正造成伤害”的一段结果；被概率判定落空的那一段不产生条目。</summary>
    public readonly struct WeaponHitResult
    {
        /// <summary>段序号（0 起）；概率落空也会占用序号，所以结果里的序号可能不连续。</summary>
        public readonly int HitIndex;
        /// <summary>命中的目标 id。</summary>
        public readonly string TargetId;
        /// <summary>本次命中落在哪一格（Boss 非锚点格也正确）。</summary>
        public readonly Cell TargetCell;
        /// <summary>本段实际造成的伤害（已取整）。</summary>
        public readonly int Damage;
        /// <summary>本段是否击杀目标。</summary>
        public readonly bool Killed;

        /// <summary>构造一段命中结果。</summary>
        public WeaponHitResult(int hitIndex, string targetId, Cell targetCell, int damage, bool killed)
        {
            HitIndex = hitIndex;
            TargetId = targetId;
            TargetCell = targetCell;
            Damage = damage;
            Killed = killed;
        }
    }

    /// <summary>一次攻击的汇总：命中的各段、总伤害与是否击杀目标。</summary>
    public readonly struct WeaponAttackResult
    {
        /// <summary>实际造成伤害的各段，按 hitIndex 升序。</summary>
        public readonly IReadOnlyList<WeaponHitResult> Hits;
        /// <summary>对主目标造成的总伤害。</summary>
        public readonly int TotalDamage;
        /// <summary>主目标是否在本次攻击中死亡。</summary>
        public readonly bool Killed;

        /// <summary>构造攻击汇总；hits 为 null 时填空数组。</summary>
        public WeaponAttackResult(IReadOnlyList<WeaponHitResult> hits, int totalDamage, bool killed)
        {
            Hits = hits ?? Array.Empty<WeaponHitResult>();
            TotalDamage = totalDamage;
            Killed = killed;
        }
    }

    /// <summary>
    /// 武器攻击管线：把“一次攻击”拆成一次 Attack 事件 + 若干段 Hit 事件，
    /// 并负责移动触发器的结算。这里是纯 Model 逻辑，不感知表现层，只通过 emit 回调
    /// 把事件交给调用方（TurnEngine.Emit）。
    /// 随机全部走确定性哈希子流：同一 seed / 攻击者 / 回合 / 段号得到同一条随机序列，
    /// 不使用 System.Random 或 UnityEngine.Random。
    /// </summary>
    public static class WeaponService
    {
        /// <summary>
        /// 结算一次近战攻击。一次攻击只发一条 Attack；每段命中执行一次 onHitEffects
        /// （为空时走默认伤害），命中造成的伤害由 Damage Handler 或这里统一发 Hit；
        /// 击杀在本函数里补 Death，保证事件顺序是 Attack → Hit → Death。
        /// </summary>
        public static WeaponAttackResult ResolveMelee(RunState run, Actor attacker, Actor target,
            WeaponState weapon, int turn, Action<CombatEvent> emit)
        {
            if (run == null) throw new ArgumentNullException(nameof(run));
            if (attacker == null) throw new ArgumentNullException(nameof(attacker));
            emit ??= _ => { };
            if (target == null || !target.IsAlive) return new WeaponAttackResult(null, 0, false);

            var def = weapon?.Def;
            // CanAttack=false：不能普通攻击；直接返回空结果，不产生任何事件。
            if (def != null && !def.CanAttack) return new WeaponAttackResult(null, 0, false);

            var hitCount = Math.Max(1, def?.HitCount ?? 1);
            var effects = def?.OnHitEffects;
            var hasEffects = effects != null && effects.Count > 0;
            var targetCell = MeleeTargetCell(attacker, target);

            var hits = new List<WeaponHitResult>();
            var totalDamage = 0;
            var killed = false;

            // 事件顺序：先“出手”，再逐段“命中”。
            emit(CombatEvent.Attack(attacker.Id, target.Id, targetCell));

            // 记录攻击前活着的敌人，用于补 Death（一次攻击内同一个敌人只补一次）。
            var aliveAtStart = SnapshotAlive(run);
            var deathEmitted = new HashSet<string>(StringComparer.Ordinal);

            for (var hitIndex = 0; hitIndex < hitCount; hitIndex++)
            {
                if (!target.IsAlive) break;
                var hpBefore = target.Hp;
                // 默认伤害记录“攻击者算出的伤害”，与旧近战的 DamageToEnemy 完全一致；
                // 自定义效果无法预知数值，记录目标实际掉血。
                var recordedDamage = 0;

                if (hasEffects)
                {
                    var context = new EffectContext(emit)
                    {
                        Run = run,
                        Source = attacker,
                        Target = target,
                        Cell = targetCell,
                        Weapon = def,
                        Turn = turn,
                        Random = DeriveRandom(run.Seed, attacker.Id, turn, hitIndex, "weapon"),
                        HitIndex = hitIndex
                    };
                    EffectService.Trigger(EffectTrigger.OnHit, effects, context);
                    recordedDamage = (int)Math.Round(hpBefore - target.Hp, MidpointRounding.AwayFromZero);
                }
                else
                {
                    // 没有自定义效果：每段都用默认伤害，不会与效果叠加。
                    var damage = attacker.DamageAgainst(target);
                    var applied = target.TakeDamage(damage);
                    emit(CombatEvent.Hit(target.Id, attacker.Id,
                        (int)Math.Round(applied, MidpointRounding.AwayFromZero), targetCell));
                    recordedDamage = damage;
                }

                if (recordedDamage > 0)
                {
                    hits.Add(new WeaponHitResult(hitIndex, target.Id, targetCell, recordedDamage, !target.IsAlive));
                    totalDamage += recordedDamage;
                }

                // 效果可能击杀主目标，也可能击杀 AoE 里的其它敌人；统一在这里补 Death。
                foreach (var enemy in run.Enemies)
                {
                    if (enemy.IsAlive || !aliveAtStart.Contains(enemy.Id) || deathEmitted.Contains(enemy.Id))
                        continue;
                    deathEmitted.Add(enemy.Id);
                    if (ReferenceEquals(enemy, target)) killed = true;
                    emit(CombatEvent.Death(enemy.Id));
                }

                if (!target.IsAlive) break;
            }

            return new WeaponAttackResult(hits, totalDamage, killed);
        }

        /// <summary>
        /// 玩家成功移动后结算武器移动触发器：MoveSteps 只 +1 一次；对每个 OnMove 触发器，
        /// 步数整除 Every 时执行其效果。返回本次触发造成的总伤害与是否击杀，
        /// 死亡敌人在这里补 Death（Damage Handler 只负责 Hit）。
        /// </summary>
        public static (int Damage, bool Killed) ResolveMoveTriggers(RunState run, Actor actor,
            WeaponState weapon, int turn, Action<CombatEvent> emit)
        {
            if (run == null || actor == null || weapon == null) return (0, false);
            emit ??= _ => { };

            // 只有真正改变位置的移动才会走到这里；跨触发器只累计一次。
            weapon.CountMove();

            var def = weapon.Def;
            if (def?.Triggers == null || def.Triggers.Count == 0) return (0, false);

            var hpBefore = TotalEnemyHp(run);
            var aliveAtStart = SnapshotAlive(run);
            var deathEmitted = new HashSet<string>(StringComparer.Ordinal);
            var killed = false;

            for (var triggerIndex = 0; triggerIndex < def.Triggers.Count; triggerIndex++)
            {
                var trigger = def.Triggers[triggerIndex];
                if (trigger == null || trigger.On != EffectTrigger.OnMove) continue;
                var every = Math.Max(1, trigger.Every);
                if (weapon.MoveSteps % every != 0) continue;
                if (trigger.Effects == null || trigger.Effects.Count == 0) continue;

                var context = new EffectContext(emit)
                {
                    Run = run,
                    Source = actor,
                    Target = actor,
                    Cell = actor.Position,
                    Weapon = def,
                    Turn = turn,
                    // 每个触发器派生独立子流：同 seed / 回合 / 步数下目标完全可复现。
                    Random = DeriveRandom(run.Seed, actor.Id, turn, weapon.MoveSteps,
                        "move:" + triggerIndex.ToString(CultureInfo.InvariantCulture)),
                    HitIndex = 0
                };
                EffectService.Trigger(EffectTrigger.OnMove, trigger.Effects, context);

                foreach (var enemy in run.Enemies)
                {
                    if (enemy.IsAlive || !aliveAtStart.Contains(enemy.Id) || deathEmitted.Contains(enemy.Id))
                        continue;
                    deathEmitted.Add(enemy.Id);
                    killed = true;
                    emit(CombatEvent.Death(enemy.Id));
                }
            }

            var damage = (int)Math.Round(hpBefore - TotalEnemyHp(run), MidpointRounding.AwayFromZero);
            return (Math.Max(0, damage), killed);
        }

        /// <summary>
        /// 近战实际命中的格子：多格目标（Boss）取与攻击者曼哈顿距离为 1 的那一格，
        /// 其余情况用目标锚点。这样撞 2x2 Boss 的任意一格，Hit 事件都落在被撞的格子上。
        /// </summary>
        private static Cell MeleeTargetCell(Actor attacker, Actor target)
        {
            if (target.Size > 1)
            {
                foreach (var cell in target.Cells)
                {
                    var distance = Math.Abs(cell.X - attacker.Position.X) +
                                   Math.Abs(cell.Y - attacker.Position.Y);
                    if (distance == 1) return cell;
                }
            }
            return target.Position;
        }

        /// <summary>记录当前存活敌人 id，用于区分“本次新死亡”和“早就死了”。</summary>
        private static HashSet<string> SnapshotAlive(RunState run)
        {
            var alive = new HashSet<string>(StringComparer.Ordinal);
            foreach (var enemy in run.Enemies)
                if (enemy.IsAlive) alive.Add(enemy.Id);
            return alive;
        }

        /// <summary>所有敌人当前 HP 之和，用于移动触发器统计实际伤害。</summary>
        private static float TotalEnemyHp(RunState run)
        {
            var total = 0f;
            foreach (var enemy in run.Enemies) total += enemy.Hp;
            return total;
        }

        /// <summary>
        /// 确定性随机子流：把 seed / 攻击者 / 回合 / 段号 / 用途串起来做 FNV-1a 哈希，
        /// 再用哈希结果初始化 <see cref="RandomSource"/>。不用 string.GetHashCode（跨进程不稳定）。
        /// </summary>
        private static RandomSource DeriveRandom(int seed, string actorId, int turn, int index, string tag)
        {
            var key = seed.ToString(CultureInfo.InvariantCulture) + "|" +
                      (actorId ?? string.Empty) + "|" +
                      turn.ToString(CultureInfo.InvariantCulture) + "|" +
                      index.ToString(CultureInfo.InvariantCulture) + "|" +
                      (tag ?? string.Empty);
            var hash = 2166136261u;
            foreach (var ch in key)
            {
                hash ^= ch;
                hash *= 16777619u;
            }
            return new RandomSource(unchecked((int)hash));
        }
    }
}

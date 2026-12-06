using System;

namespace Rougelike.Model.Ai
{
    /// <summary>
    /// 交给行为树、恰好用于一次 Tick 的不可变快照。各节点只能读取它；
    /// 行为树需要的一切都提前算好，因此求值始终保持为纯函数。
    /// 与玩家相关的量全部按“最近的玩家占位格（含身体节）”计算。
    /// </summary>
    public sealed class BtContext
    {
        /// <summary>
        /// 为一次 Tick 拍快照：目标格取最近的玩家占位格（含身体节），没有可达目标时退回蛇头；
        /// 同时算好距离、是否相邻、能否蓄力/远程视线，并按敌人与回合派生一条独立随机流。
        /// </summary>
        public BtContext(RunState run, Actor enemy, int turn)
        {
            Run = run;
            Enemy = enemy;
            Player = run.Player;
            Turn = turn;
            EnemyPosition = enemy.Position;
            PlayerPosition = run.Player.Position;

            var hasTarget = EnemyTargeting.TryFindNearestPlayerCell(run, enemy, out var target, out var distance);
            TargetCell = hasTarget ? target : run.Player.Position;
            Distance = hasTarget ? distance : 0;
            Adjacent = EnemyTargeting.IsAdjacentToPlayer(run, enemy);
            HpPercent = enemy.HpPercent;
            WeaponReady = enemy.Weapon != null && enemy.Weapon.Ready;
            IsCharging = enemy.IsCharging;
            IsRecovering = enemy.IsRecovering;
            ChargeRemaining = enemy.ChargeRemaining;
            RecoverTurns = enemy.RecoverTurns;
            LastIntent = enemy.Intent;
            // 后摇中不能起手；能打到玩家（近身或远程有角度）才值得蓄力。
            CanCharge = !enemy.IsRecovering && EnemyTargeting.CanHitPlayer(run, enemy);
            // 只有远程武器才有“视线”概念：能从当前位置直线打到任一玩家格即为 true。
            LineOfSight = enemy.Weapon != null && enemy.Weapon.Def.Kind == WeaponKind.Ranged &&
                          EnemyTargeting.TryFindRangedTarget(run, enemy, out _);
            Random = new RandomSource(SubstreamSeed(run.Seed, enemy.Id, turn));
        }

        public RunState Run { get; }
        public Actor Enemy { get; }
        public Actor Player { get; }
        public int Turn { get; }
        public Cell EnemyPosition { get; }

        /// <summary>蛇头所在格；索敌相关请优先用 TargetCell。</summary>
        public Cell PlayerPosition { get; }

        /// <summary>本回合选中的玩家占位格（最近的一截蛇身，含头）。</summary>
        public Cell TargetCell { get; }

        /// <summary>到最近玩家占位格的 BFS 步数。</summary>
        public int Distance { get; }

        public bool Adjacent { get; }
        public double HpPercent { get; }
        public bool WeaponReady { get; }
        public bool IsCharging { get; }
        public bool IsRecovering { get; }
        public int ChargeRemaining { get; }
        public int RecoverTurns { get; }
        public EnemyIntent LastIntent { get; }
        public bool CanCharge { get; }
        public bool LineOfSight { get; }

        /// <summary>按敌人、按回合从本局种子派生的随机数流；绝不使用主序列。</summary>
        public RandomSource Random { get; }

        /// <summary>该技能还剩几次冷却；没有记录按 0（即可用）。</summary>
        public int Cooldown(string skillId)
            => Enemy.SkillCooldowns.TryGetValue(skillId ?? string.Empty, out var value) ? value : 0;

        /// <summary>该技能已连续触发多少次；没有记录按 0。</summary>
        public int Consecutive(string skillId)
            => Enemy.SkillConsecutive.TryGetValue(skillId ?? string.Empty, out var value) ? value : 0;

        /// <summary>
        /// 用 FNV-1a（32 位）把本局种子、敌人 id、回合数混成随机流种子：同一局里同一敌人、
        /// 同一回合必然得到同一条序列；按敌人/回合隔离，一个敌人的随机决策不会扰动另一个
        /// 敌人或主随机序列。返回前把最低位置 1。
        /// </summary>
        private static int SubstreamSeed(int runSeed, string enemyId, int turn)
        {
            unchecked
            {
                var hash = 2166136261u;
                foreach (var ch in enemyId ?? string.Empty)
                {
                    hash ^= ch;
                    hash *= 16777619u;
                }
                hash ^= (uint)runSeed;
                hash *= 16777619u;
                hash ^= (uint)turn;
                hash *= 16777619u;
                return (int)(hash | 1u);
            }
        }
    }
}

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
            HpPercent = enemy.MaxHp <= 0 ? 0 : enemy.Hp / (double)enemy.MaxHp;
            WeaponReady = enemy.Weapon != null && enemy.Weapon.Ready;
            IsCharging = enemy.IsCharging;
            IsRecovering = enemy.IsRecovering;
            ChargeRemaining = enemy.ChargeRemaining;
            RecoverTurns = enemy.RecoverTurns;
            LastIntent = enemy.Intent;
            CanCharge = !enemy.IsRecovering && EnemyTargeting.CanHitPlayer(run, enemy);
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

        public int Cooldown(string skillId)
            => Enemy.SkillCooldowns.TryGetValue(skillId ?? string.Empty, out var value) ? value : 0;

        public int Consecutive(string skillId)
            => Enemy.SkillConsecutive.TryGetValue(skillId ?? string.Empty, out var value) ? value : 0;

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

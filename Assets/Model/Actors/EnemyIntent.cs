namespace Rougelike.Model
{
    /// <summary>敌人本回合的意图：由行为树或旧规则产生，引擎执行后写回 Actor.Intent 供表现层读取。</summary>
    public enum EnemyIntent
    {
        /// <summary>待机：不移动、不蓄力。</summary>
        Idle,
        /// <summary>移动：朝最近的玩家占位格走一格（受移动点数限制）。</summary>
        Move,
        /// <summary>蓄力：倒计时中，到期后出手。</summary>
        Charge,
        /// <summary>出手：本阶段立刻攻击（近身或发射敌弹）。</summary>
        Attack,

        /// <summary>攻击后摇：本环境阶段待机，不移动也不蓄力。</summary>
        Recover
    }
}

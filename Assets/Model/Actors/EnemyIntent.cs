namespace Rougelike.Model
{
    public enum EnemyIntent
    {
        Idle,
        Move,
        Charge,
        Attack,

        /// <summary>攻击后摇：本环境阶段待机，不移动也不蓄力。</summary>
        Recover
    }
}

namespace Rougelike.Model
{
    /// <summary>一局的运行状态；由 RunState.End 写入，只接受第一次结果。</summary>
    public enum RunStatus
    {
        /// <summary>进行中：玩家存活且本关尚未清空。</summary>
        Playing,
        /// <summary>玩家死亡，本局结束。</summary>
        Dead,
        /// <summary>本关敌人清空；打开传送门，等玩家踏入后进入下一关。</summary>
        Cleared
    }
}

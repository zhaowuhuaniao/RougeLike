namespace Rougelike.Game
{
    /// <summary>
    /// 游戏外壳的两种画面状态：开局房间（Hub）与关卡内（Run）。
    /// 同一时刻只处于其中一种；进入关卡、死亡、主动退出、结局都通过状态机切换。
    /// </summary>
    public enum GameScreen
    {
        Hub,
        Run
    }
}

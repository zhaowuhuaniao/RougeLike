namespace Rougelike.Screens
{
    /// <summary>
    /// 回开局房间时展示的本局结算快照。Game 层在销毁关卡视图前把统计拷进来，
    /// Hub 只读这份快照，不访问已经结束的会话。
    /// </summary>
    public readonly struct HubResult
    {
        /// <summary>记录标题文案 key、到达层数、击杀数与局内金币。</summary>
        public HubResult(string titleKey, int levelReached, int kills, int runGold)
        {
            TitleKey = titleKey;
            LevelReached = levelReached;
            Kills = kills;
            RunGold = runGold;
        }

        /// <summary>结算标题的文案 key（ui.hub.result.dead / clear / quit）。</summary>
        public string TitleKey { get; }

        /// <summary>本局到达的层数，从 1 开始。</summary>
        public int LevelReached { get; }

        /// <summary>本局累计击杀数。</summary>
        public int Kills { get; }

        /// <summary>本局结束时手里的金币。</summary>
        public int RunGold { get; }
    }
}

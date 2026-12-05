using System;
using Rougelike.Core.Json;

namespace Rougelike.Core.Diagnostics
{
    /// <summary>
    /// 运行中的游戏向本地调试端点暴露的内容。服务器（Unity 侧）只负责搬运字节，
    /// 状态、动作、截图各自代表什么由游戏决定。
    /// </summary>
    public interface IDebugSurface
    {
        /// <summary>当前状态的 JSON 快照，供 GET /state 使用。</summary>
        string GetStateJson();

        /// <summary>
        /// 执行一个具名动作（例如 "move"、"restart"），参数为 JSON，并返回 JSON 结果。
        /// 必须能从调试线程的队列中安全调用（Unity 实现会把它封送到主线程）。
        /// </summary>
        string ExecuteAction(string action, JsonObject args);

        /// <summary>离屏渲染当前帧并返回 PNG 字节。</summary>
        byte[] CapturePng(int width, int height);
    }
}

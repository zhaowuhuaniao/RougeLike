using System;

namespace Rougelike.Core.Platform
{
    /// <summary>
    /// 共享层需要宿主提供的一切：存档放在哪里、本次运行
    /// 是否为自动化、以及如何退出。平台相关细节（Steam、移动端、主机）都隐藏
    /// 在本接口的实现之后；玩法代码永远看不到平台宏。
    /// </summary>
    public interface IPlatform
    {
        /// <summary>存放本次运行存档槽位的绝对目录。</summary>
        string SavesRoot { get; }

        /// <summary>自动化运行时为 true：使用隔离存档、静音、不抢焦点。</summary>
        bool IsTestMode { get; }

        /// <summary>在 Unity 编辑器内运行时为 true（仅供参考，不要用它来分支玩法逻辑）。</summary>
        bool IsEditor { get; }

        /// <summary>当前 UTC 时间；由宿主注入以便测试替换时钟。</summary>
        DateTime UtcNow { get; }

        /// <summary>请求退出进程并返回指定退出码；测试实现可只记录不真的退出。</summary>
        void Quit(int exitCode);

        /// <summary>给调试接口用的稳定描述：进程 id、构建版本、存档根目录。</summary>
        string Describe();
    }
}

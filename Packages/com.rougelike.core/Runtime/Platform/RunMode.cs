using System;
using System.Collections.Generic;

namespace Rougelike.Core.Platform
{
    /// <summary>
    /// 根据命令行判断当前进程是否为自动化/测试运行。
    /// 由工具链启动的任何进程都必须默认进入测试模式，这样
    /// 检查就不必依赖人去记住额外加一个参数。
    /// </summary>
    public static class RunMode
    {
        private static readonly string[] TestFlags =
        {
            "-test", "--test", "-batchmode", "-nographics", "--automated", "-automated"
        };

        public static bool IsTestMode(string[] args)
        {
            if (args == null || args.Length == 0) return false;
            var set = new HashSet<string>(args, StringComparer.OrdinalIgnoreCase);
            foreach (var flag in TestFlags)
                if (set.Contains(flag)) return true;
            return false;
        }

        public static bool HasFlag(string[] args, string flag)
            => args != null && Array.Exists(args, a => string.Equals(a, flag, StringComparison.OrdinalIgnoreCase));
    }
}

using System;
using System.Collections.Generic;

namespace Rougelike.Core.Platform
{
    /// <summary>
    /// Decides whether this process is an automated/test run from its command line.
    /// Test mode must be the default for anything launched by the tooling, so the
    /// checks never rely on a human remembering an extra flag.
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

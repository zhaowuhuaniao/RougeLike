using Rougelike.Core.Platform;
using UnityEngine;

namespace Rougelike.Core.Unity
{
    /// <summary>
    /// Safe defaults for automated runs: mute everything and keep running in the background
    /// instead of stealing focus. Applied automatically because the run is a test run, not
    /// because a human remembered to pass a flag.
    /// </summary>
    public static class TestModeDefaults
    {
        public static void Apply(IPlatform platform)
        {
            if (platform == null || !platform.IsTestMode) return;
            AudioListener.volume = 0f;
            AudioListener.pause = true;
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
        }

        /// <summary>Restore normal play defaults when a test run turns into interactive play.</summary>
        public static void Clear()
        {
            AudioListener.volume = 1f;
            AudioListener.pause = false;
        }
    }
}

using Rougelike.Core.Platform;
using UnityEngine;

namespace Rougelike.Core.Unity
{
    /// <summary>
    /// 自动化运行的安全默认值：全部静音，并保持后台运行而不抢焦点。
    /// 之所以自动生效，是因为这是一次测试运行，而不是因为
    /// 有人记得传了某个标志。
    /// </summary>
    public static class TestModeDefaults
    {
        /// <summary>
        /// 仅在测试运行时生效：全局静音（不打扰人）、允许后台运行（不抢焦点）、
        /// 关闭垂直同步（离屏渲染/截图不必等刷屏）。非测试模式直接返回，不覆盖玩家设置。
        /// </summary>
        public static void Apply(IPlatform platform)
        {
            if (platform == null || !platform.IsTestMode) return;
            AudioListener.volume = 0f;
            // 只把音量设为 0 仍会解码播放；pause 才是真正停住所有声音。
            AudioListener.pause = true;
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
        }

        /// <summary>当测试运行转为交互式游玩时，恢复正常游玩默认值。</summary>
        public static void Clear()
        {
            AudioListener.volume = 1f;
            AudioListener.pause = false;
        }
    }
}

using System.IO;
using UnityEngine;

namespace Rougelike.Core.Unity
{
    /// <summary>
    /// Content/ 的位置。在编辑器里它就是仓库中的文件夹，因此改完 JSON 文件
    /// 下次运行就会生效，不需要导入步骤。玩家构建读取的是 tools/pack.ps1
    /// 写入 StreamingAssets 的那份副本。
    /// </summary>
    public static class ContentPaths
    {
        /// <summary>
        /// Content 根目录的绝对路径：编辑器下回退到仓库根（Assets 的上一级），
        /// 构建后指向 StreamingAssets 里由打包脚本镜像出的副本。
        /// </summary>
        public static string Root
        {
            get
            {
#if UNITY_EDITOR
                return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Content"));
#else
                return Path.Combine(Application.streamingAssetsPath, "Content");
#endif
            }
        }

        /// <summary>拼接 Content/data 下的文件路径，例如 game.json。</summary>
        public static string Data(string fileName) => Path.Combine(Root, "data", fileName);
        /// <summary>拼接 Content/i18n 下的文件路径，例如 ui.csv。</summary>
        public static string I18n(string fileName) => Path.Combine(Root, "i18n", fileName);
    }
}

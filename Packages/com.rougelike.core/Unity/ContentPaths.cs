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

        public static string Data(string fileName) => Path.Combine(Root, "data", fileName);
        public static string I18n(string fileName) => Path.Combine(Root, "i18n", fileName);
    }
}

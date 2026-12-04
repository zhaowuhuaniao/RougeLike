using System.IO;
using UnityEngine;

namespace Rougelike.Core.Unity
{
    /// <summary>
    /// Where Content/ lives. In the Editor it is the repository folder, so editing a JSON
    /// file is picked up on the next run without an import step. Player builds read the copy
    /// that tools/pack.ps1 writes into StreamingAssets.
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

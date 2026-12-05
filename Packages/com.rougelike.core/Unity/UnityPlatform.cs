using System;
using System.IO;
using Rougelike.Core.Json;
using Rougelike.Core.Platform;
using J = Rougelike.Core.Json.Json;
using UnityEngine;

namespace Rougelike.Core.Unity
{
    /// <summary>
    /// 平台契约的 Unity 实现。自动化运行会得到一个位于 Temp/TestSaves 下的隔离存档
    /// 根目录，因此它们绝不会碰到玩家的真实存档。
    /// </summary>
    public sealed class UnityPlatform : IPlatform
    {
        public UnityPlatform(string[] args = null)
        {
            IsTestMode = RunMode.IsTestMode(args ?? Environment.GetCommandLineArgs());
            ProjectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        }

        public string ProjectRoot { get; }
        public bool IsTestMode { get; }
        public bool IsEditor
        {
            get
            {
#if UNITY_EDITOR
                return true;
#else
                return false;
#endif
            }
        }

        public DateTime UtcNow => DateTime.UtcNow;

        public string SavesRoot
        {
            get
            {
                var root = IsTestMode
                    ? Path.Combine(ProjectRoot, "Temp", "TestSaves")
                    : Path.Combine(Application.persistentDataPath, "saves");
                Directory.CreateDirectory(root);
                return root;
            }
        }

        public void Quit(int exitCode)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(exitCode);
#else
            Application.Quit(exitCode);
#endif
        }

        public string Describe()
        {
            return J.Stringify(new JsonObject
            {
                ["pid"] = System.Diagnostics.Process.GetCurrentProcess().Id,
                ["unityVersion"] = Application.unityVersion,
                ["productVersion"] = Application.version,
                ["isEditor"] = IsEditor,
                ["isTestMode"] = IsTestMode,
                ["savesRoot"] = SavesRoot,
                ["platform"] = Application.platform.ToString()
            });
        }
    }
}

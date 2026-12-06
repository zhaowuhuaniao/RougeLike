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
        /// <summary>
        /// 从命令行参数判定是否为测试运行（null 时回退到真实命令行）；
        /// 项目根目录取 Assets 的上一级，供测试存档等相对路径使用。
        /// </summary>
        public UnityPlatform(string[] args = null)
        {
            IsTestMode = RunMode.IsTestMode(args ?? Environment.GetCommandLineArgs());
            ProjectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        }

        /// <summary>仓库（项目）根目录的绝对路径，即 Assets 的上一级。</summary>
        public string ProjectRoot { get; }
        /// <summary>自动化运行时为 true：使用隔离存档、静音、不抢焦点。</summary>
        public bool IsTestMode { get; }
        /// <summary>是否运行在 Unity 编辑器内；编译期常量，仅用于平台差异，不作为玩法分支。</summary>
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

        /// <summary>统一用 UTC 记录时间，避免跨时区存档比较出现歧义。</summary>
        public DateTime UtcNow => DateTime.UtcNow;

        /// <summary>
        /// 存档根目录：测试运行写进项目内 Temp/TestSaves（可随时删除、不污染玩家数据），
        /// 正式运行写进 persistentDataPath/saves。每次访问都确保目录存在，幂等。
        /// </summary>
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

        /// <summary>
        /// 退出进程并带上退出码。编辑器里必须走 EditorApplication.Exit，
        /// 因为 Application.Quit 在编辑器下不生效。
        /// </summary>
        public void Quit(int exitCode)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(exitCode);
#else
            Application.Quit(exitCode);
#endif
        }

        /// <summary>
        /// 给调试端点 / 用的平台说明：进程号、Unity 与产物版本、编辑器/测试标记、
        /// 存档根目录、运行平台，便于外部确认连的是哪个进程。
        /// </summary>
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

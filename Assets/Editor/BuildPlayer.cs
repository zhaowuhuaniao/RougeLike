using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Rougelike.EditorTools
{
    /// <summary>
    /// Windows x64 一键打包入口。由 tools/build.ps1 通过 -executeMethod 调用：
    /// Unity.exe -batchmode -projectPath . -executeMethod Rougelike.EditorTools.BuildPlayer.BuildWindows -buildOutput out/build/Rougelike.exe
    /// 也可以用菜单 Rougelike/Build/Windows x64 在编辑器里手动构建。
    /// </summary>
    public static class BuildPlayer
    {
        /// <summary>唯一的主场景；缺失时直接失败，绝不静默构建一个空包。</summary>
        private const string GameScenePath = "Assets/Scenes/Game.unity";

        /// <summary>没有通过 -buildOutput 传参时的默认产物路径（相对工程根）。</summary>
        private const string DefaultOutput = "out/build/Rougelike.exe";

        /// <summary>
        /// 执行 Windows x64 构建。成功写 BUILD OK 日志并以 0 退出；失败写 BUILD FAIL 并以 1 退出，
        /// 让 build.ps1 只看退出码和日志标记就能判定结果。
        /// </summary>
        [MenuItem("Rougelike/Build/Windows x64")]
        public static void BuildWindows()
        {
            try
            {
                var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                var output = ResolveOutput(Environment.GetCommandLineArgs(), projectRoot);

                // 场景用 AssetDatabase 确认存在，避免工作目录不同导致 File.Exists 误判。
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GameScenePath) == null)
                    throw new FileNotFoundException($"主场景不存在：{GameScenePath}", GameScenePath);

                // 构建模块缺失时给出明确原因，而不是让 BuildPipeline 抛一句难懂的底层错误。
                if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                    throw new InvalidOperationException(
                        "缺少 Windows x64 构建支持模块（Windows Build Support），" +
                        "请在 Unity Hub 为本版本安装后再打包。");

                var outputDir = Path.GetDirectoryName(output);
                if (!string.IsNullOrEmpty(outputDir)) Directory.CreateDirectory(outputDir);

                // 先删旧 exe：本次构建失败时，build.ps1 不会把上一次的产物当成本次成功。
                if (File.Exists(output)) File.Delete(output);

                Debug.Log($"[BuildPlayer] scene={GameScenePath} target=StandaloneWindows64 output={output}");
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { GameScenePath },
                    locationPathName = output,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None,
                };

                var report = BuildPipeline.BuildPlayer(options);
                var summary = report.summary;
                if (summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException(
                        $"BuildPipeline 构建失败：result={summary.result} errors={summary.totalErrors}");

                var file = new FileInfo(output);
                if (!file.Exists || file.Length <= 0)
                    throw new InvalidOperationException($"构建报告成功，但产物不存在或为空：{output}");

                Debug.Log($"BUILD OK {output} bytes={file.Length} target=StandaloneWindows64");
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"BUILD FAIL: {ex}");
                EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// 解析产物路径：优先读命令行 -buildOutput，其次 DefaultOutput；相对路径按工程根解析。
        /// 以 .exe 结尾视为文件，否则视为目录并自动补 Rougelike.exe。
        /// </summary>
        private static string ResolveOutput(string[] args, string projectRoot)
        {
            var raw = Arg(args, "-buildOutput");
            if (string.IsNullOrWhiteSpace(raw)) raw = DefaultOutput;

            if (!string.Equals(Path.GetExtension(raw), ".exe", StringComparison.OrdinalIgnoreCase))
                raw = Path.Combine(raw, "Rougelike.exe");

            if (!Path.IsPathRooted(raw)) raw = Path.Combine(projectRoot, raw);
            return Path.GetFullPath(raw);
        }

        /// <summary>在命令行参数里找 name 后面的值；找不到返回 null。</summary>
        private static string Arg(string[] args, string name)
        {
            for (var i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            return null;
        }
    }
}

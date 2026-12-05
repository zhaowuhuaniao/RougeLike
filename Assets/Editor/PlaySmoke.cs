using System;
using Rougelike.Game;
using System.IO;
using Rougelike.Model;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rougelike.EditorTools
{
    /// <summary>
    /// 批处理模式冒烟测试：打开真实的 Game 场景，进入播放模式，等待
    /// 引导流程建好会话，然后退出。用来证明场景能真跑，而不只是能编译。
    /// </summary>
    public static class PlaySmoke
    {
        private static double _deadline;
        private static bool _entered;

        [MenuItem("Rougelike/Tests/Play Mode Smoke")]
        public static void Run()
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath);
            _deadline = EditorApplication.timeSinceStartup + 30.0;
            _entered = false;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        private static void Tick()
        {
            if (EditorApplication.timeSinceStartup > _deadline)
            {
                Finish("SMOKE FAIL: timed out waiting for the session");
                return;
            }

            if (!EditorApplication.isPlaying)
            {
                if (_entered)
                {
                    Finish("SMOKE FAIL: play mode ended before the check");
                }
                return;
            }

            _entered = true;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<GameBootstrap>();
            if (bootstrap == null) return; // 场景仍在加载
            if (bootstrap.Session == null) return; // Awake 还没执行完

            var session = bootstrap.Session;
            var run = session.Run;
            if (session.ChapterId != "A") return; // 仍在启动中
            if (run.Status != RunStatus.Playing) { Finish($"SMOKE FAIL: run starts in {run.Status}"); return; }
            if (run.Player.Hp <= 0) { Finish("SMOKE FAIL: player starts dead"); return; }
            if (run.Enemies.Count == 0) { Finish("SMOKE FAIL: no enemies on A1"); return; }

            bootstrap.Step(Direction.Right);
            bootstrap.Step(Direction.Right);

            Finish($"SMOKE OK level={session.ChapterId}-{session.LevelId} turn={run.Turn} hp={run.Player.Hp}/{run.Player.MaxHp} " +
                   $"enemies={run.Enemies.Count} test={bootstrap.Platform.IsTestMode} saves={bootstrap.Platform.SavesRoot}");
        }
        private static void Finish(string message)
        {
            EditorApplication.update -= Tick;
            var ok = message.StartsWith("SMOKE OK", StringComparison.Ordinal);
            if (ok) Debug.Log(message);
            else Debug.LogError(message);
            if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
            EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}

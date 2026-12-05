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
    /// Batch-mode smoke test: open the real Game scene, enter play mode, wait until the
    /// bootstrap has built a session, then exit. Proves the scene runs, not just compiles.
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
            if (bootstrap == null) return; // scene still loading
            if (bootstrap.Session == null) return; // Awake has not finished

            var session = bootstrap.Session;

            // Drive the run into a wall so the save path is exercised, not just the boot path.
            bootstrap.Step(Direction.Down);
            var guard = 0;
            while (session.Run.Status == RunStatus.Playing && guard++ < 64)
                bootstrap.Step(Direction.Left);

            if (session.Run.Status != RunStatus.Dead)
                Finish($"SMOKE FAIL: run did not end (status={session.Run.Status}, moves={guard})");
            else if (!bootstrap.Platform.IsTestMode)
                Finish("SMOKE FAIL: automated run is not in test mode");
            else if (bootstrap.Profile.GetInt("runs", 0) != 1)
                Finish($"SMOKE FAIL: runs={bootstrap.Profile.GetInt("runs", 0)}, expected 1");
            else if (!File.Exists(Path.Combine(bootstrap.Platform.SavesRoot, "profile.json")))
                Finish($"SMOKE FAIL: no profile.json in {bootstrap.Platform.SavesRoot}");
            else
                Finish($"SMOKE OK status={session.Run.Status} cause={session.Run.Cause} " +
                       $"turn={session.Run.TurnCount} bestScore={bootstrap.Profile.GetInt("bestScore")} " +
                       $"saves={bootstrap.Platform.SavesRoot}");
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

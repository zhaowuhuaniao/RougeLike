using System;
using Rougelike.Core.Diagnostics;
using Rougelike.Core.Json;
using Rougelike.Model;
using UnityEngine;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Game
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    /// <summary>
    /// Maps the game onto the debug endpoint: read state, perform one action, take a shot.
    /// Everything here runs on the Unity main thread (the server queues calls), so it may
    /// touch the scene directly.
    /// </summary>
    public sealed class GameDebugSurface : IDebugSurface
    {
        private readonly GameBootstrap _game;

        public GameDebugSurface(GameBootstrap game)
        {
            _game = game ?? throw new ArgumentNullException(nameof(game));
        }

        public string GetStateJson() => J.Stringify(BuildState());

        public string ExecuteAction(string action, JsonObject args)
        {
            var session = _game.Session;
            if (session == null)
                return J.Stringify(new JsonObject { ["ok"] = false, ["error"] = _game.StartupError ?? "session not ready" });

            switch ((action ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "move":
                case "step":
                {
                    var text = args.GetString("dir") ?? args.GetString("direction") ?? "up";
                    if (!Directions.TryParse(text, out var dir))
                        return J.Stringify(new JsonObject { ["ok"] = false, ["error"] = $"unknown direction '{text}'" });
                    var result = session.Step(dir);
                    return J.Stringify(new JsonObject
                    {
                        ["ok"] = true,
                        ["moved"] = result.Moved,
                        ["ate"] = result.Ate,
                        ["died"] = result.Died,
                        ["cleared"] = result.Cleared,
                        ["cause"] = result.Cause.ToString().ToLowerInvariant(),
                        ["turn"] = result.Turn,
                        ["status"] = StatusText(session.Run.Status)
                    });
                }

                case "restart":
                    _game.RestartRun();
                    return J.Stringify(new JsonObject { ["ok"] = true, ["seed"] = session.Seed, ["level"] = session.Level });

                case "profile":
                    return J.Stringify(new JsonObject { ["ok"] = true, ["profile"] = _game.Profile });

                case "next_level":
                {
                    var advanced = session.TryNextLevel();
                    return J.Stringify(new JsonObject { ["ok"] = advanced, ["seed"] = session.Seed, ["level"] = session.Level });
                }

                default:
                    return J.Stringify(new JsonObject { ["ok"] = false, ["error"] = $"unknown action '{action}'" });
            }
        }

        public byte[] CapturePng(int width, int height)
        {
            var camera = _game.ViewCamera != null ? _game.ViewCamera : Camera.main;
            if (camera == null) return null;

            width = Mathf.Clamp(width, 16, 4096);
            height = Mathf.Clamp(height, 16, 4096);

            var previousTarget = camera.targetTexture;
            var previousAspect = camera.aspect;
            RenderTexture rt = null;
            Texture2D tex = null;
            try
            {
                rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                camera.aspect = width / (float)height;
                camera.targetTexture = rt;
                camera.Render();

                RenderTexture.active = rt;
                tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                return tex.EncodeToPNG();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DebugSurface] screenshot failed: {ex.Message}");
                return null;
            }
            finally
            {
                camera.targetTexture = previousTarget;
                camera.aspect = previousAspect;
                RenderTexture.active = null;
                if (rt != null) UnityEngine.Object.Destroy(rt);
                if (tex != null) UnityEngine.Object.Destroy(tex);
            }
        }

        private JsonObject BuildState()
        {
            var state = new JsonObject
            {
                ["pid"] = System.Diagnostics.Process.GetCurrentProcess().Id,
                ["seed"] = _game.Session?.Seed ?? 0,
                ["level"] = _game.Session?.Level ?? 0
            };

            var run = _game.Session?.Run;
            if (run == null)
            {
                state["status"] = "not_ready";
                if (!string.IsNullOrEmpty(_game.StartupError)) state["error"] = _game.StartupError;
                return state;
            }

            state["profile"] = _game.Profile;
            state["status"] = StatusText(run.Status);
            state["cause"] = run.Cause.ToString().ToLowerInvariant();
            state["turn"] = run.TurnCount;
            state["foodEaten"] = run.FoodEaten;
            state["length"] = run.Body.Count;
            state["stairsOpen"] = run.StairsOpen;
            state["board"] = new JsonObject { ["columns"] = run.Board.Columns, ["rows"] = run.Board.Rows };
            state["head"] = CellJson(run.Head);
            state["food"] = CellJson(run.Food);
            state["stairs"] = CellJson(run.Stairs);

            var snake = new JsonArray();
            foreach (var part in run.Body) snake.Add(CellJson(part));
            state["snake"] = snake;

            var hazards = new JsonArray();
            foreach (var hazard in run.Hazards) hazards.Add(CellJson(hazard));
            state["hazards"] = hazards;

            return state;
        }

        private static JsonArray CellJson(Cell cell) => new JsonArray { cell.X, cell.Y };

        private static string StatusText(RunStatus status)
        {
            switch (status)
            {
                case RunStatus.Playing: return "playing";
                case RunStatus.Dead: return "dead";
                case RunStatus.Cleared: return "cleared";
                default: return "unknown";
            }
        }
    }
#endif
}

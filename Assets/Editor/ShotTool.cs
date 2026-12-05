using System;
using System.IO;
using Rougelike.Core.I18n;
using Rougelike.Game;
using Rougelike.Model;
using Rougelike.Model.Content;
using Rougelike.Screens;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Rougelike.EditorTools
{
    /// <summary>
    /// --shot entry point: opens the real Game scene, builds the actor-based session and
    /// renders one frame offscreen. Exits non-zero on failure.
    /// </summary>
    public static class ShotTool
    {
        public static void CaptureBoard()
        {
            try
            {
                var args = Environment.GetCommandLineArgs();
                var path = Arg(args, "-shotPath") ?? Path.Combine("out", "board.png");
                var width = IntArg(args, "-shotWidth", 960);
                var height = IntArg(args, "-shotHeight", 720);
                var seed = IntArg(args, "-shotSeed", 12345);
                var screen = Arg(args, "-shotScreen") ?? "board";

                var content = ContentBundle.Load(Rougelike.Core.Unity.ContentPaths.Root, out var error);
                if (content == null) throw new InvalidOperationException(error);

                var palettePath = Rougelike.Core.Unity.ContentPaths.Data("palette.json");
                var palette = File.Exists(palettePath) ? Palette.Load(File.ReadAllText(palettePath)) : new Palette();

                var localization = new Localization(content.Config.DefaultLanguage);
                var csvPath = Rougelike.Core.Unity.ContentPaths.I18n("ui.csv");
                if (File.Exists(csvPath)) localization.LoadCsv(File.ReadAllText(csvPath));

                if (!File.Exists(SceneBuilder.ScenePath)) SceneBuilder.BuildGameScene();
                EditorSceneManager.OpenScene(SceneBuilder.ScenePath);

                var camera = Object.FindFirstObjectByType<Camera>();
                if (camera == null)
                {
                    var go = new GameObject("Main Camera") { tag = "MainCamera" };
                    camera = go.AddComponent<Camera>();
                    go.transform.position = new Vector3(0f, 0f, -10f);
                }

                var meta = MetaProgression.FromJson(new Rougelike.Core.Json.JsonObject());
                var session = new CombatSession(content, meta, seed);
                var sprites = new SpriteLibrary(Path.Combine(Rougelike.Core.Unity.ContentPaths.Root, "art"));
                var view = CombatView.Create(null, session.Run, palette, sprites);
                view.ConfigureCamera(camera);
                if (screen == "iris") view.ShowIris(0.38f);
                if (screen == "start")
                {
                    view.ShowIris(0f);
                    view.ShowStartPrompt(localization.T("ui.start.prompt"));
                }
                var hud = CombatHud.Create(null, localization, session.Run.Board.Rows, palette);
hud.Render(session.Run, session.ChapterId, session.LevelId);
                var overlay = CombatOverlay.Create(null, session.Run.Board.Rows, palette);
if (screen == "portal")
                {
                    var engine = session.Engine;
                    var guard = 0;
                    while (session.Run.Status == RunStatus.Playing && guard++ < 400)
                        engine.Move(CombatSimulator.ChooseDirection(session.Run));
                    view.Render(session.Run, animate: false);
                    hud.Render(session.Run, session.ChapterId, session.LevelId);
                }
else if (screen == "boss")
                {
                    if (content.Levels.TryGet("A5", out var bossLevel))
                    {
                        var bossRun = LevelBuilder.Create(bossLevel, content.Config, content.Weapons, 1, -1, content.Equipment, content.Items, content.Units);
                        view.Render(bossRun, animate: false);
                        hud.Render(bossRun, "A", "A5");
                    }
                }
                else if (screen == "shop") overlay.Show(OverlayText.Shop(session.Shop, session.Stats, localization));
                else if (screen == "meta") overlay.Show(OverlayText.Meta(meta, content.Progression, localization));

                var png = Render(camera, width, height);
                var full = Path.GetFullPath(path);
                var dir = Path.GetDirectoryName(full);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllBytes(full, png);
                Debug.Log($"SHOT OK {full} {width}x{height} seed={seed} level={session.ChapterId}-{session.LevelId} screen={screen}");
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"SHOT FAIL: {ex.Message}");
                EditorApplication.Exit(1);
            }
        }

        private static byte[] Render(Camera camera, int width, int height)
        {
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
            finally
            {
                camera.targetTexture = previousTarget;
                camera.aspect = previousAspect;
                RenderTexture.active = null;
                if (rt != null) Object.DestroyImmediate(rt);
                if (tex != null) Object.DestroyImmediate(tex);
            }
        }

        private static string Arg(string[] args, string name)
        {
            for (var i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            return null;
        }

        private static int IntArg(string[] args, string name, int fallback)
        {
            var raw = Arg(args, name);
            return int.TryParse(raw, out var value) ? value : fallback;
        }
    }
}

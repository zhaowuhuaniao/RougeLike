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
    /// --shot 入口：打开真实的 Game 场景，构建基于 actor 的会话，
    /// 并离屏渲染一帧。失败时以非零码退出。
    /// </summary>
    public static class ShotTool
    {
        /// <summary>
        /// --shot 入口：读命令行参数，构建一局会话与视图，按 screen 摆好画面后离屏渲染并写 PNG。
        /// </summary>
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

                // hub 画面不建会话：--shot board 仍然直接渲染关卡，绕过开局房间。
                if (screen == "hub")
                {
                    var hub = HubView.Create(null, palette, localization);
                    hub.ConfigureCamera(camera);
                    // 交互画面要模拟一次按钮点击：先把按钮世界坐标换算成屏幕坐标，
                    // 再按 GameBootstrap 的同一路径换算回世界坐标，命中失败直接判 FAIL。
                    RequireClick(camera, hub.StartButtonWorld,
                        world => hub.HitTest(world) == HubAction.Start, "ui.hub.start");
                    RequireClick(camera, hub.ExitButtonWorld,
                        world => hub.HitTest(world) == HubAction.Exit, "ui.hub.exit");
                    var hubPng = Render(camera, width, height);
                    SavePng(path, hubPng);
                    Debug.Log($"SHOT OK {Path.GetFullPath(path)} {width}x{height} seed={seed} screen=hub");
                    EditorApplication.Exit(0);
                    return;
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
                var hud = CombatHud.Create(null, localization, session.Run.Board.Columns, session.Run.Board.Rows, palette, sprites);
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
                        var bossRun = LevelBuilder.Create(bossLevel, content.Config, content.Weapons, 1, content.Equipment, content.Items, content.Units);
                        view.Render(bossRun, animate: false);
                        hud.Render(bossRun, "A", "A5");
                    }
                }
                else if (screen == "shop") overlay.Show(OverlayText.Shop(session.Shop, session.Stats, localization));
                else if (screen == "meta") overlay.Show(OverlayText.Meta(meta, content.Progression, localization));
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                else if (screen == "hover")
                {
                    // 强制打开开发期悬停提示：默认 A1 的敌人格，没有敌人时退回蛇头。
                    var tooltip = DebugHoverTooltip.Create(null, palette, localization);
                    var target = session.Run.Enemies.Count > 0 ? session.Run.Enemies[0] : session.Run.Player;
                    var cell = target.Position;
                    tooltip.Show(session.Run, cell, new Vector3(cell.X + 0.6f, cell.Y + 0.4f, 0f));
                }
#endif

                // 关卡内右上角退出按钮必须真的可点：用与 GameBootstrap 相同的屏幕→世界换算验证一次。
                RequireClick(camera, hud.ExitButtonWorld, hud.HitExit, "ui.hud.exit");

                var png = Render(camera, width, height);
                var full = Path.GetFullPath(path);
                SavePng(path, png);
                Debug.Log($"SHOT OK {full} {width}x{height} seed={seed} level={session.ChapterId}-{session.LevelId} screen={screen}");
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"SHOT FAIL: {ex.Message}");
                EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// 模拟一次鼠标点击的坐标换算：世界坐标 → 屏幕坐标 → 世界坐标，
        /// 再交给视图的命中测试。点不动时抛异常让 --shot 以失败退出。
        /// </summary>
        private static void RequireClick(Camera camera, Vector3 world, Func<Vector3, bool> hit, string name)
        {
            var screen = camera.WorldToScreenPoint(world);
            var converted = camera.ScreenToWorldPoint(
                new Vector3(screen.x, screen.y, -camera.transform.position.z));
            if (!hit(converted)) throw new InvalidOperationException($"button '{name}' is not clickable");
            Debug.Log($"SHOT HIT {name} OK");
        }

        /// <summary>把 PNG 写到目标路径，目录不存在时先创建。</summary>
        private static void SavePng(string path, byte[] png)
        {
            var full = Path.GetFullPath(path);
            var dir = Path.GetDirectoryName(full);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllBytes(full, png);
        }

        /// <summary>
        /// 临时把摄像机渲染到 RenderTexture，读回像素编码成 PNG，最后恢复相机状态并销毁临时对象。
        /// </summary>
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
                // 改用离屏 RenderTexture，截图不再依赖当前 Game 视图的尺寸与状态。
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
                // 必须手动还原 active：否则后续渲染会继续写进即将销毁的 RT。
                RenderTexture.active = null;
                if (rt != null) Object.DestroyImmediate(rt);
                if (tex != null) Object.DestroyImmediate(tex);
            }
        }

        /// <summary>
        /// 在命令行参数里找 name 后面的值；找不到返回 null。
        /// </summary>
        private static string Arg(string[] args, string name)
        {
            for (var i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            return null;
        }

        /// <summary>
        /// 读取整数参数；缺失或解析失败时返回 fallback。
        /// </summary>
        private static int IntArg(string[] args, string name, int fallback)
        {
            var raw = Arg(args, name);
            return int.TryParse(raw, out var value) ? value : fallback;
        }
    }
}

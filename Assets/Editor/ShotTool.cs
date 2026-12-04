using System;
using System.IO;
using Rougelike.Bootstrap;
using Rougelike.Model.Content;
using Rougelike.Screens;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Rougelike.EditorTools
{
    /// <summary>
    /// --shot entry point: opens the real Game scene, builds the same session the game
    /// builds, renders one frame offscreen and writes a PNG. Exits non-zero on failure so
    /// run-game.ps1 can tell "no image" from "blank image".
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

                var content = ContentBundle.Load(Rougelike.Core.Unity.ContentPaths.Root, out var error);
                if (content == null) throw new InvalidOperationException(error);

                var palettePath = Rougelike.Core.Unity.ContentPaths.Data("palette.json");
                var palette = File.Exists(palettePath) ? Palette.Load(File.ReadAllText(palettePath)) : new Palette();

                if (!File.Exists(SceneBuilder.ScenePath))
                    SceneBuilder.BuildGameScene();
                EditorSceneManager.OpenScene(SceneBuilder.ScenePath);

                var camera = Object.FindFirstObjectByType<Camera>();
                if (camera == null)
                {
                    var go = new GameObject("Main Camera") { tag = "MainCamera" };
                    camera = go.AddComponent<Camera>();
                    go.transform.position = new Vector3(0f, 0f, -10f);
                }

                var localization = new Rougelike.Core.I18n.Localization(content.Config.DefaultLanguage);
                var uiPath = Rougelike.Core.Unity.ContentPaths.I18n("ui.csv");
                if (File.Exists(uiPath)) localization.LoadCsv(File.ReadAllText(uiPath));
                var session = GameSession.Create(content, palette, localization, seed, null, camera);
                var png = Render(camera, width, height);
                var full = Path.GetFullPath(path);
                var dir = Path.GetDirectoryName(full);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllBytes(full, png);
                Debug.Log($"SHOT OK {full} {width}x{height} seed={seed} level={session.Level}");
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

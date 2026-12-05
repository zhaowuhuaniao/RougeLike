using System;
using System.IO;
using Rougelike.Core.I18n;
using Rougelike.Core.Json;
using Rougelike.Core.Save;
using Rougelike.Core.Unity;
using Rougelike.Model;
using Rougelike.Model.Content;
using Rougelike.Screens;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Rougelike.Core.Diagnostics;
using Rougelike.Core.Unity.Diagnostics;
#endif
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rougelike.Game
{
    /// <summary>
    /// The only entry point in the scene: wires the shared layer, the Model and the view
    /// together, then hands control to the input reader and the local debug endpoint.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private int seed = 12345;

        private UnityAudioService _audio;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private DebugHttpServer _debug;
#endif

        public UnityPlatform Platform { get; private set; }
        public ContentBundle Content { get; private set; }
        public Palette Palette { get; private set; }
        public Localization Localization { get; private set; }
        public SaveService Saves { get; private set; }
        public GameSession Session { get; private set; }
        public Camera ViewCamera { get; private set; }
        public string StartupError { get; private set; }
        public JsonObject Profile { get; private set; }

        private bool _runRecorded;

        private void Awake()
        {
            Build();
        }

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _debug?.Pump();
#endif
            ReadInput();
        }

        private void OnDestroy()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _debug?.Stop();
#endif
            _audio?.Dispose();
        }

        public void Build()
        {
            Platform = new UnityPlatform();
            TestModeDefaults.Apply(Platform);

            Palette = Palette.Load(ReadContentFile("data", "palette.json"));
            Content = ContentBundle.Load(ContentPaths.Root, out var error);
            if (Content == null)
            {
                StartupError = error;
                Debug.LogError($"[Bootstrap] {error}");
                return;
            }

            Localization = new Localization(LanguageArg(Content.Config.DefaultLanguage));
            var uiCsv = ReadContentFile("i18n", "ui.csv");
            if (uiCsv != null) Localization.LoadCsv(uiCsv);

            Saves = new SaveService(new FileSaveStorage(Platform.SavesRoot), 1);
            Profile = LoadProfile();
            _audio = new UnityAudioService(_ => null, Platform.IsTestMode, transform);

            var camera = Camera.main;
            if (camera == null)
            {
                var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
                camera = cameraGo.AddComponent<Camera>();
                camera.transform.position = new Vector3(0f, 0f, -10f);
            }
            ViewCamera = camera;

            Session = GameSession.Create(Content, Palette, Localization, SeedArg(), transform, camera);
            StartDebugServer();

            var debugEndpoint = DebugEndpointOrOff();
            Debug.Log($"[Bootstrap] pid={System.Diagnostics.Process.GetCurrentProcess().Id} seed={Session.Seed} " +
                      $"test={Platform.IsTestMode} saves={Platform.SavesRoot} debug={debugEndpoint}");
        }

        private void StartDebugServer()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _debug = new DebugHttpServer(new GameDebugSurface(this), Platform);
            if (!_debug.Start())
            {
                Debug.LogWarning($"[Bootstrap] debug endpoint did not start: {_debug.LastError}");
                _debug = null;
            }
#endif
        }

        private string DebugEndpointOrOff()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return _debug != null && _debug.IsRunning ? _debug.Endpoint : "off";
#else
            return "off";
#endif
        }

        private void ReadInput()
        {
            if (Session == null) return;
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame) Step(Direction.Up);
            else if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame) Step(Direction.Down);
            else if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame) Step(Direction.Left);
            else if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame) Step(Direction.Right);

            if (keyboard.rKey.wasPressedThisFrame) RestartRun();
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.nKey.wasPressedThisFrame) Session.TryNextLevel();
        }

public TurnResult Step(Direction direction)
        {
            var result = Session?.Step(direction) ?? default;
            if (Session != null && Session.Run.Status == RunStatus.Dead) RecordRunEnd();
            return result;
        }

        public void RestartRun()
        {
            if (Session == null) return;
            Session.Restart();
            _runRecorded = false;
        }

        /// <summary>Score formula lives in one place; the numbers are still a placeholder.</summary>
        private int ComputeScore() => Session.Run.FoodEaten * 10 + Math.Max(0, Session.Level - 1) * 100;

        private void RecordRunEnd()
        {
            if (_runRecorded || Saves == null) return;
            _runRecorded = true;

            var score = ComputeScore();
            Profile["runs"] = Profile.GetInt("runs", 0) + 1;
            Profile["deaths"] = Profile.GetInt("deaths", 0) + 1;
            Profile["bestScore"] = Math.Max(Profile.GetInt("bestScore", 0), score);
            Profile["bestLevel"] = Math.Max(Profile.GetInt("bestLevel", 0), Session.Level);
            Profile["lastSeed"] = Session.Seed;
            Saves.Save("profile", Profile);
            Debug.Log($"[Save] run ended score={score} best={Profile.GetInt("bestScore")} runs={Profile.GetInt("runs")}");
        }

        private JsonObject LoadProfile()
        {
            if (Saves != null && Saves.TryLoad("profile", out var document, out _))
                return document.Data;
            return new JsonObject
            {
                ["bestScore"] = 0,
                ["bestLevel"] = 0,
                ["runs"] = 0,
                ["deaths"] = 0,
                ["lastSeed"] = 0
            };
        }

        private string ReadContentFile(string folder, string file)
        {
            var path = Path.Combine(ContentPaths.Root, folder, file);
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

        private int SeedArg()
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], "-seed", StringComparison.OrdinalIgnoreCase) &&
                    int.TryParse(args[i + 1], out var parsed))
                    return parsed;
            return seed;
        }

        private string LanguageArg(string fallback)
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], "-lang", StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            return fallback;
        }
    }
}

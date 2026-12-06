using System.IO;
using Rougelike.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rougelike.EditorTools
{
    /// <summary>
    /// 用代码生成唯一可玩的场景，让场景可复现，而不是一个手工编辑的
    /// 资源。可从菜单运行，或用 -executeMethod SceneBuilder.BuildGameScene 运行。
    /// </summary>
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Game.unity";

        /// <summary>
        /// 新建空场景，放入正交主摄像机与 GameBootstrap，保存并登记为唯一的构建场景。
        /// </summary>
        [MenuItem("Rougelike/Scenes/Build Game Scene")]
        public static void BuildGameScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(0x12, 0x14, 0x1C, 0xFF);
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);
            cameraGo.AddComponent<AudioListener>();

            var gameGo = new GameObject("Game");
            gameGo.AddComponent<GameBootstrap>();

            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[SceneBuilder] wrote {ScenePath}");
        }
    }
}

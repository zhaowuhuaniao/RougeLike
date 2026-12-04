using UnityEditor;
using UnityEditor.SceneManagement;

namespace Rougelike.EditorTools
{
    /// <summary>
    /// Opens the Game scene and enters play mode, then stays running so an external client
    /// can drive the game through the loopback debug endpoint. Used for manual/agent checks;
    /// automated checks use PlaySmoke instead.
    /// </summary>
    public static class PlaySession
    {
        public static void Start()
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath);
            EditorApplication.EnterPlaymode();
        }
    }
}

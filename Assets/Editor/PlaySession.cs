using UnityEditor;
using UnityEditor.SceneManagement;

namespace Rougelike.EditorTools
{
    /// <summary>
    /// 打开 Game 场景并进入播放模式，随后保持运行，让外部客户端
    /// 能通过回环调试接口驱动游戏。用于手动/Agent 检查；
    /// 自动化检查改用 PlaySmoke。
    /// </summary>
    public static class PlaySession
    {
        /// <summary>
        /// 打开 Game 场景并进入播放模式；供 -executeMethod 从外部拉起一局，之后保持运行等调试接口驱动。
        /// </summary>
        public static void Start()
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath);
            EditorApplication.EnterPlaymode();
        }
    }
}

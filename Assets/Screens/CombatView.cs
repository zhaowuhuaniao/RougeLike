using System;
using Rougelike.Model;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>
    /// 战斗画面的编排者：把棋盘、角色动画、圆形蒙版和开场提示组合在一起，
    /// 并对 GameBootstrap 暴露稳定的公开 API。
    /// </summary>
    public sealed class CombatView : MonoBehaviour
    {
        private readonly BoardRenderer _board = new BoardRenderer();
        private readonly ActorAnimator _actors = new ActorAnimator();
        private readonly IrisTransition _iris = new IrisTransition();
        private readonly StartPrompt _prompt = new StartPrompt();

        private int _width;
        private int _height;
        private Palette _palette;

        /// <summary>移动补间是否仍在进行（用于缓存下一次输入）。</summary>
        public bool IsAnimating => _actors.IsAnimating;

        public static CombatView Create(Transform parent, RunState run, Palette palette, SpriteLibrary library)
        {
            var go = new GameObject("CombatView");
            if (parent != null) go.transform.SetParent(parent, false);
            var view = go.AddComponent<CombatView>();
            view.Build(run.Board.Columns, run.Board.Rows, palette, library);
            view.Render(run, animate: false);
            return view;
        }

        public void Build(int width, int height, Palette palette, SpriteLibrary library)
        {
            _width = width;
            _height = height;
            _palette = palette;

            _board.Build(transform, width, height, palette, library);
            _actors.SetParent(transform);
            _actors.Build(palette, library);
            _iris.Build(transform, width, height);
            _prompt.Build(transform, width, height);
        }

        public void Capture(RunState run) => _actors.Capture(run);

        public void Render(RunState run, bool animate = true)
        {
            if (run == null) return;
            _board.Render(run);
            _actors.Render(run, animate);
        }

        public void PlayAttack(Actor target) => _actors.PlayAttack(target);

        public void FadeOut(Action onBlack) => _iris.FadeOut(onBlack);

        public void FadeIn() => _iris.FadeIn();

        public void ShowIris(float radius) => _iris.ShowIris(radius);

        public void ShowStartPrompt(string text) => _prompt.Show(text);

        public void HideStartPrompt() => _prompt.Hide();

        public void ConfigureCamera(Camera camera)
        {
            if (camera == null) return;
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = _palette?.Background ?? Color.black;
            camera.transform.position = new Vector3((_width - 1) * 0.5f, (_height - 1) * 0.5f + 1.6f, -10f);
            camera.orthographicSize = _height * 0.5f + 2.0f;
            _iris.ConfigureCamera(camera);
        }

        private void Update()
        {
            var dt = Time.unscaledDeltaTime;
            _actors.Tick(dt);
            _iris.Tick(dt);
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using Rougelike.Core.I18n;
using Rougelike.Core.Unity;
using Rougelike.Model;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>
    /// 战斗画面的编排者：把棋盘、角色动画、敌人血条、一次性战斗反馈、
    /// 圆形蒙版和开场提示组合在一起，并对 GameBootstrap 暴露稳定的公开 API。
    /// </summary>
    public sealed class CombatView : MonoBehaviour
    {
        private readonly BoardRenderer _board = new BoardRenderer();
        private readonly ActorAnimator _actors = new ActorAnimator();
        private readonly ActorHealthBar _health = new ActorHealthBar();
        private readonly CombatEffects _effects = new CombatEffects();
        private readonly IrisTransition _iris = new IrisTransition();
        private readonly StartPrompt _prompt = new StartPrompt();

        private int _width;
        private int _height;
        private Palette _palette;

        /// <summary>最近一次 Render 的只读状态，PlayEvents 用它把事件映射到精灵与格子。</summary>
        private RunState _run;

        /// <summary>移动 / 攻击 / 受击 / 弹道任何一项还在播放（用于缓存下一次输入）。</summary>
        public bool IsAnimating => _actors.IsAnimating || _effects.IsAnimating;

        /// <summary>
        /// 创建 CombatView，按棋盘尺寸 Build，并先以不带动画的方式渲染一帧。
        /// </summary>
        public static CombatView Create(Transform parent, RunState run, Palette palette, SpriteLibrary library,
            Localization localization = null)
        {
            var go = new GameObject("CombatView");
            if (parent != null) go.transform.SetParent(parent, false);
            var view = go.AddComponent<CombatView>();
            view.Build(run.Board.Columns, run.Board.Rows, palette, library, localization);
            view.Render(run, animate: false);
            return view;
        }

        /// <summary>
        /// 依次构建棋盘、角色动画、血条、一次性战斗反馈、圆形蒙版与开场提示。
        /// </summary>
        public void Build(int width, int height, Palette palette, SpriteLibrary library,
            Localization localization = null)
        {
            _width = width;
            _height = height;
            _palette = palette;

            _board.Build(transform, width, height, palette, library);
            _actors.SetParent(transform);
            _actors.Build(palette, library);
            // GameBootstrap 会传入自己的 Localization；--shot 等外部创建者没传时，
            // 这里直接读 ui.csv 兜底，保证截图与游戏里是同一套文案。
            _health.Build(transform, palette, _actors, localization ?? LoadLocalization());
            _effects.Build(transform, palette);
            _iris.Build(transform, width, height);
            _prompt.Build(transform, width, height);
        }

        /// <summary>
        /// 外部没有传入 Localization 时，直接读 Content 的 ui.csv 兜底，保证截图与游戏内文案一致。
        /// </summary>
        private static Localization LoadLocalization()
        {
            var localization = new Localization();
            var path = ContentPaths.I18n("ui.csv");
            if (File.Exists(path)) localization.LoadCsv(File.ReadAllText(path));
            return localization;
        }

        /// <summary>
        /// 把当前精灵位置记为下一次 Render 的补间起点；必须在 Model 状态推进之前调用。
        /// </summary>
        public void Capture(RunState run) => _actors.Capture(run);

        /// <summary>
        /// 按 RunState 重画棋盘、精灵与血条；animate 控制是否播放移动补间。
        /// </summary>
        public void Render(RunState run, bool animate = true)
        {
            if (run == null) return;
            _run = run;
            _board.Render(run);
            _actors.Render(run, animate);
            _health.Render(run);
        }

        /// <summary>
        /// 按结算顺序消费本回合事件。必须在 Render 之后调用：Render 先把精灵与
        /// 血条摆到结算后的位置，这里再叠加攻击突进、受击闪白抖动、弹道和死亡隐藏。
        /// </summary>
        public void PlayEvents(IReadOnlyList<CombatEvent> events)
        {
            if (events == null || _run == null) return;

            for (var i = 0; i < events.Count; i++)
            {
                var combatEvent = events[i];
                switch (combatEvent.Kind)
                {
                    case CombatEventKind.Attack:
                        _actors.PlayAttack(combatEvent);
                        break;

                    case CombatEventKind.Hit:
                        _actors.PlayHit(combatEvent);
                        _effects.ShowDamage(combatEvent.To, combatEvent.Amount);
                        break;

                    case CombatEventKind.Death:
                        // 敌人死后血条/数字立刻隐藏，不等下一次 Render。
                        _health.Hide(combatEvent.ActorId);
                        // 蛇头死亡时玩家与身体节的血条一起收掉；身体节死亡已由
                        // Render 按移除后的 Segments 重新对齐，多出来的池对象自动隐藏。
                        if (combatEvent.ActorId == _run.Player.Id) _health.HidePlayer();
                        break;

                    case CombatEventKind.ShotFired:
                        if (combatEvent.From.HasValue && combatEvent.To.HasValue)
                            _effects.AddShot(combatEvent.From.Value, combatEvent.To.Value,
                                combatEvent.ActorId == _run.Player.Id);
                        break;
                }
            }
        }

        /// <summary>
        /// 圆形蒙版收拢到全黑，收拢完成后回调 onBlack；用于进关切换。
        /// </summary>
        public void FadeOut(Action onBlack) => _iris.FadeOut(onBlack);

        /// <summary>
        /// 圆形蒙版从当前半径展开回全亮。
        /// </summary>
        public void FadeIn() => _iris.FadeIn();

        /// <summary>
        /// 把光圈半径直接设为 radius 并立即重建，用于 --shot 的 iris/start 画面。
        /// </summary>
        public void ShowIris(float radius) => _iris.ShowIris(radius);

        /// <summary>
        /// 显示开场「点击开始」提示文字。
        /// </summary>
        public void ShowStartPrompt(string text) => _prompt.Show(text);

        /// <summary>
        /// 隐藏开场提示文字。
        /// </summary>
        public void HideStartPrompt() => _prompt.Hide();

        /// <summary>
        /// 把正交摄像机对准棋盘中心，视口留出顶部 HUD 空间，并把蒙版网格缩放到盖住整个视口。
        /// </summary>
        public void ConfigureCamera(Camera camera)
        {
            if (camera == null) return;
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = _palette?.Background ?? Color.black;
            // 摄像机对准棋盘中心；y 再抬 1.6 格，给棋盘上方的 HUD 留出可视空间。
            camera.transform.position = new Vector3((_width - 1) * 0.5f, (_height - 1) * 0.5f + 1.6f, -10f);
            camera.orthographicSize = _height * 0.5f + 2.0f;
            _iris.ConfigureCamera(camera);
        }

        /// <summary>
        /// 每帧推进精灵、血条、一次性反馈与蒙版动画；血条要在精灵之后读取偏移，顺序不能反。
        /// </summary>
        private void Update()
        {
            var dt = Time.unscaledDeltaTime;
            // 先推进精灵（位置里含突进/抖动偏移），血条再读取偏移跟随，顺序不能反。
            _actors.Tick(dt);
            _health.Tick();
            _effects.Tick();
            _iris.Tick(dt);
        }
    }
}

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
using Rougelike.Core.Unity.Diagnostics;
#endif
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rougelike.Game
{
    /// <summary>
    /// 基于 Actor 的整局流程的组合根：内容、存档档案、会话、视图以及
    /// 本地调试端点。它取代了原型的贪吃蛇循环。
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private int seed = 12345;

        private CombatView _view;
        private CombatHud _hud;
        private CombatOverlay _overlay;
        private HubView _hub;
        private SpriteLibrary _sprites;
        private string _overlayMode = string.Empty;
        private UnityAudioService _audio;
        private GameScreen _screen = GameScreen.Hub;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private DebugHttpServer _debug;
        private DebugHoverTooltip _hover;
        // 开发期默认打开，F1 可随时切换。
        private bool _hoverEnabled = true;
#endif

        public UnityPlatform Platform { get; private set; }
        public ContentBundle Content { get; private set; }
        public Palette Palette { get; private set; }
        public Localization Localization { get; private set; }
        public SaveService Saves { get; private set; }
        public MetaProgression Meta { get; private set; }
        public JsonObject Profile { get; private set; }
        public CombatSession Session { get; private set; }
        public Camera ViewCamera { get; private set; }
        public string StartupError { get; private set; }
        public bool RunRecorded { get; private set; }

        /// <summary>当前外壳画面；Hub 为开局房间，Run 为关卡内。</summary>
        public GameScreen Screen => _screen;

        private bool _transitioning;
        private bool _introPending;
        private bool _introDone;
        private Direction? _bufferedDirection;

        /// <summary>Unity 生命周期入口：场景加载时完成一次组合根装配。</summary>
        private void Awake() => Build();

        /// <summary>每帧：先收调试请求，再读玩家输入，最后补发缓存的方向。</summary>
        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _debug?.Pump();
#endif
            ReadInput();
            FlushBufferedMove();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            UpdateHover();
#endif
        }

        /// <summary>销毁时停掉调试端点并释放音频，避免残留线程与宿主对象。</summary>
        private void OnDestroy()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _debug?.Stop();
#endif
            _audio?.Dispose();
        }

        /// <summary>
        /// 组合根装配：平台与测试默认值 → 内容与本地化 → 存档与局外进度 →
        /// 相机 → 开局 → 调试服务。任一步失败只记录 StartupError，不继续开局。
        /// </summary>
        public void Build()
        {
            Platform = new UnityPlatform();
            // 测试默认值必须先于存档服务应用：它决定存档根目录是否隔离到 Temp/TestSaves/。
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
            var csv = ReadContentFile("i18n", "ui.csv");
            if (csv != null) Localization.LoadCsv(csv);

            // 存档版本号是迁移链的唯一事实来源；读到旧档时 SaveService 会逐版升级。
            Saves = new SaveService(new FileSaveStorage(Platform.SavesRoot), 3);
            Profile = LoadProfile();
            Meta = MetaProgression.FromJson(Profile);

            _audio = new UnityAudioService(_ => null, Platform.IsTestMode, transform);

            var camera = Camera.main;
            if (camera == null)
            {
                // 场景里没有相机时补一个：视图、悬停换算与 /shot 都依赖它。
                var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
                camera = cameraGo.AddComponent<Camera>();
                camera.transform.position = new Vector3(0f, 0f, -10f);
            }
            ViewCamera = camera;

            // 正式启动先停在开局房间；测试模式（PlaySmoke/自动化）直接进关卡，
            // 否则等按钮的检查会被 Hub 挡住。
            if (Platform.IsTestMode) StartRun(SeedArg(), showIntro: false);
            else ReturnToHub();
            StartDebugServer();
            var run = Session;
            var level = run != null ? $"{run.ChapterId}-{run.LevelId}" : "-";
            Debug.Log($"[Bootstrap] pid={System.Diagnostics.Process.GetCurrentProcess().Id} seed={run?.Seed ?? 0} level={level} " +
                      $"screen={Screen.ToString().ToLowerInvariant()} test={Platform.IsTestMode} saves={Platform.SavesRoot} debug={DebugEndpointOrOff()}");
        }

        /// <summary>
        /// 以给定种子开新局，并重建本局的视图、HUD 与覆盖层。
        /// showIntro=false 用于从开局房间进入：房间按钮已经承担了「开始」，
        /// 关卡里不再要求第二次点击；测试模式也用它直接看到关卡。
        /// </summary>
        public void StartRun(int runSeed, bool showIntro = true)
        {
            _screen = GameScreen.Run;
            _introPending = false;
            DestroyHub();
            Session = new CombatSession(Content, Meta, runSeed);
            _bufferedDirection = null;
            RunRecorded = false;

            DestroyRunViews();

            if (_sprites == null) _sprites = new SpriteLibrary(Path.Combine(ContentPaths.Root, "art"));
            _view = CombatView.Create(transform, Session.Run, Palette, _sprites, Localization);
            _view.ConfigureCamera(ViewCamera);
            _view.ShowIris(0f);
            if (showIntro && !_introDone)
            {
                _introPending = true;
                _view.ShowStartPrompt(Localization.T("ui.start.prompt"));
            }
            else
            {
                // 不从黑场开始等点击：直接展开光圈，让「开始游戏」一按就看见关卡。
                _introDone = true;
                _view.FadeIn();
            }
            _hud = CombatHud.Create(transform, Localization, Session.Run.Board.Columns, Session.Run.Board.Rows, Palette, _sprites);
            _overlay = CombatOverlay.Create(transform, Session.Run.Board.Rows, Palette);
            _hud.Render(Session.Run, Session.ChapterId, Session.LevelId);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _hover = DebugHoverTooltip.Create(transform, Palette, Localization);
#endif
        }

        /// <summary>
        /// 开局房间的「开始游戏」：种子在当前局基础上 +1；还没有局时用场景种子。
        /// </summary>
        public void StartRunFromHub()
        {
            var runSeed = Session != null ? Session.Seed + 1 : seed;
            StartRun(runSeed, showIntro: false);
        }

        /// <summary>
        /// 放弃当前局并回到开局房间（关卡内右上角退出按钮 / 调试 exit_run 都走这里）。
        /// 会先按「未死亡」结束本局记账，避免中途退出把 deaths 也算进去。
        /// </summary>
        public void ExitRunToHub()
        {
            if (_screen != GameScreen.Run) return;
            if (Session != null && !RunRecorded) RecordRunEnd(died: false);
            ReturnToHub("ui.hub.result.quit");
        }

        /// <summary>
        /// 回到开局房间但不显示结算块：首次启动、或调用方明确没有本局时使用。
        /// </summary>
        public void ReturnToHub() => ShowHub(null);

        /// <summary>
        /// 带着本局结算回开局房间。先把 Session 的层数、击杀与金币拷成 HubResult
        /// 快照，再交给 HubView；Hub 不持有也不访问已经结束的会话。
        /// </summary>
        public void ReturnToHub(string titleKey)
        {
            var result = Session == null
                ? (HubResult?)null
                : new HubResult(titleKey, Session.LevelIndex + 1, Session.Stats.Kills, Session.Stats.RunGold);
            ShowHub(result);
        }

        /// <summary>创建或复用 Hub 面板，并把摄像机切到房间取景；result 为空时不显示结算块。</summary>
        private void ShowHub(HubResult? result)
        {
            _screen = GameScreen.Hub;
            _overlayMode = string.Empty;
            _bufferedDirection = null;
            _transitioning = false;
            _introPending = false;
            DestroyRunViews();
            if (_hub == null) _hub = HubView.Create(transform, Palette, Localization);
            _hub.ConfigureCamera(ViewCamera);
            _hub.ShowResult(result);
        }

        /// <summary>销毁关卡内的表现对象，切换状态或重开一局前复用。</summary>
        private void DestroyRunViews()
        {
            if (_view != null) Destroy(_view.gameObject);
            if (_hud != null) Destroy(_hud.gameObject);
            if (_overlay != null) Destroy(_overlay.gameObject);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_hover != null) Destroy(_hover.gameObject);
            _hover = null;
#endif
            _view = null;
            _hud = null;
            _overlay = null;
        }

        /// <summary>销毁开局房间面板；进入关卡后不再保留。</summary>
        private void DestroyHub()
        {
            if (_hub == null) return;
            Destroy(_hub.gameObject);
            _hub = null;
        }

        /// <summary>走一步：先给视图拍快照，再结算、刷新视图与 HUD，最后做回合收尾。</summary>
        public CombatTurnResult Step(Direction direction)
        {
            if (Session == null || _screen != GameScreen.Run) return default;

            _view?.Capture(Session.Run);
            var result = Session.Move(direction);
            _view?.Render(Session.Run, animate: true);
            // 事件按结算顺序转给表现层：攻击突进、受击闪白、死亡隐藏、弹道。
            _view?.PlayEvents(result.Events);
            _hud?.Render(Session.Run, Session.ChapterId, Session.LevelId);
            FinishTurn();
            return result;
        }

        /// <summary>空格跳过回合：玩家不动，但环境阶段照常结算，视图与 HUD 同样刷新。</summary>
        public CombatTurnResult Wait()
        {
            if (Session == null || _screen != GameScreen.Run) return default;

            _view?.Capture(Session.Run);
            var result = Session.Wait();
            _view?.Render(Session.Run, animate: true);
            // 跳过回合时武器仍会开火，事件里的 ShotFired 必须照常消费。
            _view?.PlayEvents(result.Events);
            _hud?.Render(Session.Run, Session.ChapterId, Session.LevelId);
            FinishTurn();
            return result;
        }

        /// <summary>一次结算后的公共收尾：死亡回房间、进入结局，或切到下一关。</summary>
        private void FinishTurn()
        {
            if (Session.Run.Status == RunStatus.Dead)
            {
                // 死亡不再停在关卡里等 R：先记账，再带着本局结算回开局房间。
                RecordRunEnd();
                ReturnToHub("ui.hub.result.dead");
                return;
            }
            if (Session.IsAtEnding) ShowEnding();
            else if (Session.Run.PortalEntered && Session.HasNextLevel) AdvanceLevel();
        }

        /// <summary>抵达结局：结算本局并把「通关」结算块带回开局房间，同时把成绩写进档案。</summary>
        public void ShowEnding()
        {
            if (Session == null) return;
            RecordRunEnd(died: false);
            ReturnToHub("ui.hub.result.clear");
        }

        /// <summary>
        /// 清层且还有下一关时切关：黑场淡出 → 会话推进 → 重建视图 → 淡入。
        /// 过渡期间用 _transitioning 挡住输入，避免重复触发。
        /// </summary>
        public bool AdvanceLevel()
        {
            if (_transitioning || Session == null || _screen != GameScreen.Run ||
                Session.Run.Status != RunStatus.Cleared || !Session.HasNextLevel) return false;
            _transitioning = true;
            _bufferedDirection = null;
            _view?.FadeOut(() =>
            {
                Session.TryAdvance();
                RebuildViews();
                _view?.FadeIn();
                _transitioning = false;
            });
            return true;
        }

        /// <summary>按当前 Session.Run 重建视图、HUD 与悬停提示（切关后复用）。</summary>
        private void RebuildViews()
        {
            if (_view != null) Destroy(_view.gameObject);
            if (_hud != null) Destroy(_hud.gameObject);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_hover != null) Destroy(_hover.gameObject);
#endif
            if (_sprites == null) _sprites = new SpriteLibrary(Path.Combine(ContentPaths.Root, "art"));
            _view = CombatView.Create(transform, Session.Run, Palette, _sprites, Localization);
            _view.ConfigureCamera(ViewCamera);
            _view.ShowIris(0f);
            if (!_introDone)
            {
                _introPending = true;
                _view.ShowStartPrompt(Localization.T("ui.start.prompt"));
            }
            _hud = CombatHud.Create(transform, Localization, Session.Run.Board.Columns, Session.Run.Board.Rows, Palette, _sprites);
            _hud.Render(Session.Run, Session.ChapterId, Session.LevelId);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _hover = DebugHoverTooltip.Create(transform, Palette, Localization);
#endif
        }

        /// <summary>打开商店覆盖层，内容取自本局商店的 offer 列表。</summary>
public void ShowShop()
        {
            _overlayMode = "shop";
            _overlay?.Show(OverlayText.Shop(Session.Shop, Session.Stats, Localization));
        }

        /// <summary>打开局外成长覆盖层，展示已解锁进度与价格。</summary>
        public void ShowMeta()
        {
            _overlayMode = "meta";
            _overlay?.Show(OverlayText.Meta(Meta, Content.Progression, Localization));
        }

        /// <summary>关闭当前覆盖层，并把模式标记清空，让输入恢复为战斗操作。</summary>
        public void HideOverlay()
        {
            _overlayMode = string.Empty;
            _overlay?.Show(null);
        }

        /// <summary>按序号购买商店 offer；仍在商店界面时立刻刷新覆盖层。</summary>
        public bool BuyOffer(int index)
        {
            if (Session == null || index < 0 || index >= Session.Shop.Offers.Count) return false;
            var ok = Session.TryBuy(Session.Shop.Offers[index].Id, out _);
            if (ok && _overlayMode == "shop") ShowShop();
            return ok;
        }

/// <summary>移动动画期间只保留一个方向，补间结束后立即执行。</summary>
        private void RequestMove(Direction direction)
        {
            if (_screen != GameScreen.Run || _transitioning || _introPending || Session == null) return;
            if (_view != null && _view.IsAnimating)
            {
                _bufferedDirection = direction;
                return;
            }
            Step(direction);
        }

        /// <summary>补发移动动画期间缓存的方向：只有动画结束且无过渡时才真正走一步。</summary>
        private void FlushBufferedMove()
        {
            if (!_bufferedDirection.HasValue || _screen != GameScreen.Run || _transitioning || _introPending) return;
            if (_view != null && _view.IsAnimating) return;
            var direction = _bufferedDirection.Value;
            _bufferedDirection = null;
            Step(direction);
        }

        /// <summary>
        /// 空格跳过回合。移动补间中按下也立即结算：跳过的是这一回合，
        /// 之前缓存的方向随之作废，避免动画结束后又替玩家走一步。
        /// </summary>
        private void RequestWait()
        {
            if (_screen != GameScreen.Run || _transitioning || _introPending || Session == null) return;
            _bufferedDirection = null;
            Wait();
        }

        /// <summary>
        /// 输入分发：Hub 只认开始/退出；Run 里方向键/WASD 走一步，空格跳过回合，
        /// R 重开，Tab/M 开商店/成长，Esc 关覆盖层，1/2 在商店里买对应 offer。
        /// 鼠标左键只用于关卡内右上角退出按钮，不会和 Q/E 技能槽、Tab、Space 抢输入。
        /// 开场提示未消失前只认启动输入：空格在这一阶段只负责开始游戏，不会顺手跳过一个回合。
        /// </summary>
        private void ReadInput()
        {
            if (_screen == GameScreen.Hub)
            {
                ReadHubInput();
                return;
            }
            if (Session == null) return;

            var keyboard = Keyboard.current;
            if (keyboard == null && Mouse.current == null) return;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // F1 只切换悬停提示；开场提示用 anyKey 启动，别让 F1 顺手把游戏开起来。
            if (keyboard != null && keyboard.f1Key.wasPressedThisFrame)
            {
                _hoverEnabled = !_hoverEnabled;
                if (_introPending) return;
            }
#endif

            if (_introPending)
            {
                var clicked = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
                var pressed = keyboard != null && keyboard.anyKey.wasPressedThisFrame;
                if (!clicked && !pressed) return;
                _introPending = false;
                _introDone = true;
                _view?.HideStartPrompt();
                _view?.FadeIn();
                // 开场分支必须先返回：空格在这一帧只用于开始游戏，不能同帧再触发跳过回合。
                return;
            }

            // 关卡内右上角退出：只有鼠标点击命中按钮才回房间，键盘仍保持原有键位。
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame &&
                !_transitioning && _hud != null && TryMouseWorld(out var world) && _hud.HitExit(world))
            {
                ExitRunToHub();
                return;
            }

            if (keyboard == null) return;

            if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame) RequestMove(Direction.Up);
            else if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame) RequestMove(Direction.Down);
            else if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame) RequestMove(Direction.Left);
            else if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame) RequestMove(Direction.Right);
            else if (keyboard.spaceKey.wasPressedThisFrame) RequestWait();

            if ((keyboard.enterKey.wasPressedThisFrame || keyboard.nKey.wasPressedThisFrame) && Session.IsAtEnding)
                StartRun(Session.Seed + 1);
            if (keyboard.rKey.wasPressedThisFrame) StartRun(seed++);
            if (keyboard.tabKey.wasPressedThisFrame) { if (_overlayMode == "shop") HideOverlay(); else ShowShop(); }
            if (keyboard.mKey.wasPressedThisFrame) { if (_overlayMode == "meta") HideOverlay(); else ShowMeta(); }
            if (keyboard.escapeKey.wasPressedThisFrame) HideOverlay();
            if (_overlayMode == "shop")
            {
                if (keyboard.digit1Key.wasPressedThisFrame) BuyOffer(0);
                if (keyboard.digit2Key.wasPressedThisFrame) BuyOffer(1);
            }
        }

        /// <summary>
        /// 开局房间输入：Enter 开始、Esc 退出；鼠标左键命中两个按钮时走同一条
        /// StartRunFromHub / Platform.Quit 路径。按钮命中在世界坐标里判定。
        /// </summary>
        private void ReadHubInput()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.enterKey.wasPressedThisFrame) { StartRunFromHub(); return; }
                if (keyboard.escapeKey.wasPressedThisFrame) { QuitFromHub(); return; }
            }

            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            if (_hub == null || !TryMouseWorld(out var world)) return;
            switch (_hub.HitTest(world))
            {
                case HubAction.Start:
                    StartRunFromHub();
                    break;
                case HubAction.Exit:
                    QuitFromHub();
                    break;
            }
        }

        /// <summary>退出整个游戏；编辑器下由 UnityPlatform 转成 EditorApplication.Exit。</summary>
        private void QuitFromHub() => Platform?.Quit(0);

        /// <summary>
        /// 把鼠标屏幕坐标换算成世界坐标；正交相机下 z 只用来把点放回场景平面。
        /// </summary>
        private bool TryMouseWorld(out Vector3 world)
        {
            world = default;
            var mouse = Mouse.current;
            if (mouse == null || ViewCamera == null) return false;
            var screen = mouse.position.ReadValue();
            world = ViewCamera.ScreenToWorldPoint(
                new Vector3(screen.x, screen.y, -ViewCamera.transform.position.z));
            return true;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>
        /// 每帧把鼠标屏幕坐标换算成世界坐标 → 格子，再交给 Screens 层的
        /// DebugHoverTooltip 解析与绘制。开关、开场/切关/覆盖层等“是否显示”
        /// 的判断都留在 Game 层，Screens 不接触鼠标。
        /// </summary>
        private void UpdateHover()
        {
            if (_hover == null) return;
            var run = Session?.Run;
            if (run == null || _screen != GameScreen.Run || !_hoverEnabled || _introPending || _transitioning ||
                !string.IsNullOrEmpty(_overlayMode))
            {
                _hover.Hide();
                return;
            }

            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null || ViewCamera == null)
            {
                _hover.Hide();
                return;
            }

            var screen = mouse.position.ReadValue();
            // 正交相机下 x/y 与 z 无关；把 z 放回世界原点，结果只取 x/y。
            var world = ViewCamera.ScreenToWorldPoint(
                new Vector3(screen.x, screen.y, -ViewCamera.transform.position.z));
            var cell = new Cell(Mathf.RoundToInt(world.x), Mathf.RoundToInt(world.y));
            if (!run.Board.InBounds(cell))
            {
                _hover.Hide();
                return;
            }

            // 棋盘格子中心在整数坐标；提示框默认出现在鼠标右上方。
            _hover.Show(run, cell, new Vector3(world.x + 0.6f, world.y + 0.4f, 0f));
        }
#endif

        /// <summary>
        /// 一局结束只记一次：累加局外金币，刷新最佳分数/关卡与局数/死亡数，
        /// 再落盘。RunRecorded 防止同一局被结算多次。主动退出或结局时 died=false，
        /// 只记 runs 不记 deaths。
        /// </summary>
        private void RecordRunEnd(bool died = true)
        {
            if (RunRecorded || Saves == null) return;
            RunRecorded = true;

            var settlement = Session.Settle();
            // 先累加局外收益，再刷新历史最佳，最后统一落盘，避免中间态被读到。
            Profile["metaGold"] = Profile.GetInt("metaGold", 0) + settlement.MetaGold;
            Profile["bestScore"] = Math.Max(Profile.GetInt("bestScore", 0), settlement.Score);
            Profile["bestLevel"] = Math.Max(Profile.GetInt("bestLevel", 0), Session.Stats.LevelsCleared);
            Profile["runs"] = Profile.GetInt("runs", 0) + 1;
            if (died) Profile["deaths"] = Profile.GetInt("deaths", 0) + 1;
            Profile["lastSeed"] = Session.Seed;
            Profile["lastScore"] = settlement.Score;

            SaveProfile();

            Debug.Log($"[Save] run ended score={settlement.Score} metaGold={settlement.MetaGold} " +
                      $"totalGold={Profile.GetInt("metaGold")} levels={Session.Stats.LevelsCleared}");
        }

        /// <summary>把局外进度写回 profile 槽位；写之前先合并 Meta 的最新字段。</summary>
        public void SaveProfile()
        {
            var metaJson = Meta.ToJson();
            foreach (var pair in metaJson) Profile[pair.Key] = pair.Value;
            Saves.Save("profile", Profile);
        }

        /// <summary>
        /// 读取 profile 槽位；不存在时给一份版本 3 的默认档案。
        /// 迁移与版本校验由 SaveService 负责，这里拿到的已经是当前版本。
        /// </summary>
        private JsonObject LoadProfile()
        {
            if (Saves != null && Saves.TryLoad("profile", out var document, out _)) return document.Data;
            return new JsonObject
            {
                ["version"] = 3,
                ["metaGold"] = 0,
                ["bestScore"] = 0,
                ["bestLevel"] = 0,
                ["runs"] = 0,
                ["deaths"] = 0,
                ["lastSeed"] = 0
            };
        }

        /// <summary>只在编辑器/开发构建里启动本机调试端点；端口被占等失败只警告，不影响游戏。</summary>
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

        /// <summary>调试端点地址，供启动日志使用；发行构建固定返回 "off"。</summary>
        private string DebugEndpointOrOff()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return _debug != null && _debug.IsRunning ? _debug.Endpoint : "off";
#else
            return "off";
#endif
        }

        /// <summary>读 Content 下的文本文件；文件不存在返回 null（调用方决定是否致命）。</summary>
        private string ReadContentFile(string folder, string file)
        {
            var path = Path.Combine(ContentPaths.Root, folder, file);
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

        /// <summary>命令行 -seed 覆盖场景里的种子；没有该参数时用序列化值。</summary>
        private int SeedArg()
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], "-seed", StringComparison.OrdinalIgnoreCase) &&
                    int.TryParse(args[i + 1], out var parsed))
                    return parsed;
            return seed;
        }

        /// <summary>命令行 -lang 覆盖内容里的默认语言；没有该参数时用内容配置。</summary>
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

using System;
using System.Collections.Generic;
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
        /// <summary>Hub 上展示并可选择的三把开局武器；顺序就是三张卡从左到右的顺序。</summary>
        public static readonly IReadOnlyList<string> SelectableWeaponIds = new[]
        {
            "wp_sword", "wp_double_strike", "wp_step_bolt"
        };

        /// <summary>没选过武器或 profile 里的值非法时使用的默认开局武器。</summary>
        public const string DefaultWeaponId = "wp_sword";

        [SerializeField] private int seed = 12345;

        private CombatView _view;
        private CombatHud _hud;
        private CombatOverlay _overlay;
        // 商店用可点击面板而不是纯文本覆盖层；局外成长仍沿用 CombatOverlay。
        private ShopView _shopView;
        private HubView _hub;
        // 设置面板只属于 Hub；打开时压住 Hub 输入，关闭/进关时销毁。
        private SettingsView _settingsView;
        private bool _settingsOpen;
        // 设置持久化在 profile：主音量 0..100、是否静音。
        private int _masterVolume = 100;
        private bool _muted;
        // 开局武器选择也持久化在 profile；启动时校验必须是三把可选武器之一。
        private string _selectedWeaponId = DefaultWeaponId;
        private SpriteLibrary _sprites;
        private string _overlayMode = string.Empty;
        // 回 Hub 时要显示的一次性提示（目前只有坏档清理）；显示后清空。
        private string _hubNotice;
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
        /// <summary>实际使用的存档根目录；测试模式与玩家真实存档隔离，但对下一次进程仍然保留。</summary>
        public string SavesRoot { get; private set; }
        public MetaProgression Meta { get; private set; }
        public JsonObject Profile { get; private set; }
        public CombatSession Session { get; private set; }
        public Camera ViewCamera { get; private set; }
        public string StartupError { get; private set; }
        public bool RunRecorded { get; private set; }

        /// <summary>run 槽位是否存在；Hub 的「继续游戏」按钮只看这个值（坏档会在 ShowHub 时清掉）。</summary>
        public bool HasRunSave => Saves != null && Saves.Has(RunSave.Slot);

        /// <summary>当前 Hub 上显示的本局结算快照；没有结算块时为 null，供 /state 与验收读取。</summary>
        public HubResult? CurrentHubResult { get; private set; }

        /// <summary>当前外壳画面；Hub 为开局房间，Run 为关卡内。</summary>
        public GameScreen Screen => _screen;

        /// <summary>设置覆盖层是否打开；Hub 入口或调试接口都可以打开它。</summary>
        public bool SettingsOpen => _settingsOpen;

        /// <summary>当前主音量 0..100；来源是 profile 的 masterVolume。</summary>
        public int MasterVolume => _masterVolume;

        /// <summary>当前静音设置；来源是 profile 的 muted。</summary>
        public bool Muted => _muted;

        /// <summary>当前 Hub 选择的开局武器 id；始终是三把可选武器之一。</summary>
        public string SelectedWeaponId => _selectedWeaponId;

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
            SavesRoot = SavesRootFor(Platform);
            Saves = new SaveService(new FileSaveStorage(SavesRoot), 3);
            Profile = LoadProfile();
            Meta = MetaProgression.FromJson(Profile);
            // 设置和局外进度同住 profile；旧档没有这两个字段时用默认值补齐。
            _masterVolume = Math.Max(0, Math.Min(100, Profile.GetInt("masterVolume", 100)));
            _muted = Profile.GetBool("muted", false);
            // profile 里的 selectedWeapon 必须是三把之一；旧档/坏值一律回默认长剑。
            _selectedWeaponId = ResolveSelectedWeapon(Profile.GetString("selectedWeapon"));

            _audio = new UnityAudioService(_ => null, IsEffectivelyMuted(), transform);
            // 启动时立刻把存档里的设置应用到音频服务与 AudioListener，重启后仍然生效。
            ApplyAudioSettings();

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
            // 否则等按钮的检查会被 Hub 挡住。测试模式的自动开局不写 run 存档：
            // 重启进程后还要能靠上一次留下的存档继续，不能被自动开局覆盖。
            if (Platform.IsTestMode) StartRun(SeedArg(), showIntro: false, saveRun: false);
            else ReturnToHub();
            StartDebugServer();
            var run = Session;
            var level = run != null ? $"{run.ChapterId}-{run.LevelId}" : "-";
            Debug.Log($"[Bootstrap] pid={System.Diagnostics.Process.GetCurrentProcess().Id} seed={run?.Seed ?? 0} level={level} " +
                      $"screen={Screen.ToString().ToLowerInvariant()} test={Platform.IsTestMode} saves={SavesRoot} debug={DebugEndpointOrOff()}");
        }

        /// <summary>
        /// 存档根目录：正式运行仍用平台目录（persistentDataPath/saves）。
        /// 测试模式改到 UserSettings/TestSaves：项目 Temp/ 会在 Unity 启动时被清空，
        /// 放在那里无法验证「重启进程后继续游戏」；UserSettings 同样被 gitignore，
        /// 与玩家真实存档完全隔离，且跨进程保留。
        /// </summary>
        public static string SavesRootFor(UnityPlatform platform)
        {
            if (platform == null) return null;
            return platform.IsTestMode
                ? Path.Combine(platform.ProjectRoot, "UserSettings", "TestSaves")
                : platform.SavesRoot;
        }

        /// <summary>
        /// 以给定种子开新局，并重建本局的视图、HUD 与覆盖层。
        /// showIntro=false 用于从开局房间进入：房间按钮已经承担了「开始」，
        /// 关卡里不再要求第二次点击；测试模式也用它直接看到关卡。
        /// saveRun=false 只用于测试模式的自动开局：它不能覆盖上一次留下的 run 存档。
        /// </summary>
        public void StartRun(int runSeed, bool showIntro = true, bool saveRun = true)
        {
            // 进关前关掉设置覆盖层，避免它留在关卡画面上方并且挡住战斗输入。
            CloseSettings();
            // 首关武器用 Hub 当前选择；后续关由 CombatSession 的 RunCarry 自带，不再走这里。
            Session = new CombatSession(Content, Meta, runSeed, _selectedWeaponId);
            EnterRun(showIntro);
            if (saveRun) SaveRun();
        }

        /// <summary>
        /// 开局房间的「开始游戏」：种子在当前局基础上 +1；还没有局时用场景种子。
        /// 新开一局是覆盖语义：先删旧档，再在开局后保存新的 run 存档。
        /// </summary>
        public void StartRunFromHub()
        {
            var runSeed = Session != null ? Session.Seed + 1 : seed;
            DeleteRunSave();
            StartRun(runSeed, showIntro: false);
        }

        /// <summary>
        /// 开局房间的「继续游戏」：读取 run 存档，从存档关卡开头重建会话。
        /// 坏档/缺档会回到 Hub 并给出提示，不会把异常抛进游戏循环。
        /// </summary>
        public bool ContinueRunFromHub(out string error)
        {
            error = null;
            if (Saves == null)
            {
                error = "save service is not ready";
                return false;
            }
            if (!Saves.Has(RunSave.Slot))
            {
                // 没有档时只报错，不显示「已损坏」提示；正常 UI 也不会给出可点的继续按钮。
                error = $"save slot '{RunSave.Slot}' does not exist";
                return false;
            }

            if (!TryLoadRunSave(out var save, out error))
            {
                RecoverFromBrokenRunSave(error);
                return false;
            }

            if (!CombatSession.TryResume(Content, Meta, save.Seed, save.LevelIndex, save.Carry, save.Stats,
                    out var session, out error))
            {
                RecoverFromBrokenRunSave(error);
                return false;
            }

            Session = session;
            // 继续游戏以存档武器为准：把 Hub 选择同步成它，只影响之后的新局，不改 run 存档。
            // 存档里若是非三把可选武器（旧档/调试），保留当前选择，避免下次开局选出卡片外的武器。
            var carriedWeapon = session.Run.PlayerWeapon?.Def.Id;
            if (IsSelectableWeapon(carriedWeapon))
            {
                _selectedWeaponId = carriedWeapon;
                Profile["selectedWeapon"] = carriedWeapon;
                SaveProfile();
            }
            EnterRun(showIntro: false);
            return true;
        }

        /// <summary>
        /// 进入关卡后的公共表现层装配：切换画面状态、销毁 Hub、创建视图/HUD/覆盖层。
        /// 新开局与继续游戏共用这一段，避免两条路径的初始化顺序出现偏差。
        /// </summary>
        private void EnterRun(bool showIntro)
        {
            _screen = GameScreen.Run;
            _overlayMode = string.Empty;
            _introPending = false;
            CurrentHubResult = null;
            DestroyHub();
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
            _hud.Render(Session.Run, Session.ChapterId, Session.LevelId, CurrentEndingText());
            // 第一关进入时提示一次操作；之后换关不再重复，计时结束自动消失，不阻塞输入。
            if (Session.LevelIndex == 0) _hud.ShowTip(Localization.T("ui.hint.first"), 8f);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _hover = DebugHoverTooltip.Create(transform, Palette, Localization);
#endif
        }

        /// <summary>
        /// 放弃当前局并回到开局房间（关卡内右上角退出按钮 / 调试 exit_run 都走这里）。
        /// 先把当前角色状态与统计写成 run 存档，再按「未死亡」结束本局记账；
        /// 这样退出后 Hub 仍能「继续游戏」，且中途退出不会把 deaths 也算进去。
        /// </summary>
        public void ExitRunToHub()
        {
            if (_screen != GameScreen.Run) return;
            // 死亡由 FinishTurn 处理并已删档，这里不再写；其余情况保存当前关开头可恢复的状态。
            if (Session != null && Session.Run.Status != RunStatus.Dead) SaveRun();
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
            CurrentHubResult = result;
            // 回到 Hub 时设置面板一律从关闭状态开始；旧面板随 Hub 生命周期一起清掉。
            CloseSettings();
            DestroyRunViews();

            // 打开房间前先确认 run 存档可解析：坏档直接清掉并提示，按钮不会指向坏档。
            RefreshRunSave();

            if (_hub == null) _hub = HubView.Create(transform, Palette, Localization);
            _hub.ConfigureCamera(ViewCamera);
            // 三张武器卡按固定顺序展示，高亮当前选择；卡片文案来自 weapons.json 的 nameKey/descKey。
            _hub.SetWeapons(HubWeaponDefs(), _selectedWeaponId);
            _hub.ShowContinue(HasRunSave);
            _hub.ShowResult(result);
            _hub.ShowNotice(_hubNotice);
            _hubNotice = null;
        }

        /// <summary>
        /// 按固定顺序取三把可选武器的定义；内容缺某把时跳过，避免 Hub 因一个坏引用整体崩掉。
        /// 顺序与 <see cref="SelectableWeaponIds"/> 一致，卡片从左到右固定。
        /// </summary>
        private List<WeaponDef> HubWeaponDefs()
        {
            var defs = new List<WeaponDef>(SelectableWeaponIds.Count);
            if (Content?.Weapons == null) return defs;
            foreach (var weaponId in SelectableWeaponIds)
                if (Content.Weapons.TryGet(weaponId, out var def)) defs.Add(def);
            return defs;
        }

        /// <summary>
        /// 选择开局武器：只接受 Hub 展示的三把之一；写 profile 并刷新 Hub 高亮。
        /// 在关卡内调用也只影响下一次新局，不会替换当前战斗中的武器。
        /// </summary>
        public bool SelectWeapon(string weaponId, out string error)
        {
            error = null;
            if (!IsSelectableWeapon(weaponId))
            {
                error = $"weapon '{weaponId}' is not selectable";
                return false;
            }

            _selectedWeaponId = weaponId;
            Profile["selectedWeapon"] = weaponId;
            SaveProfile();
            _hub?.SetSelectedWeapon(weaponId);
            return true;
        }

        /// <summary>校验武器 id 是否在三把可选武器里；空值/未知 id 一律返回 false。</summary>
        public static bool IsSelectableWeapon(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId)) return false;
            for (var i = 0; i < SelectableWeaponIds.Count; i++)
                if (string.Equals(SelectableWeaponIds[i], weaponId, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>把 profile 读到的值收敛到合法选择：非三把之一时回默认长剑。</summary>
        private static string ResolveSelectedWeapon(string weaponId) =>
            IsSelectableWeapon(weaponId) ? weaponId : DefaultWeaponId;

        /// <summary>
        /// 校验 run 槽位；不存在时什么都不做。解析失败/关卡序号越界视为坏档：
        /// 用 SaveService.Delete 清掉，并留下一条回 Hub 后显示的提示。
        /// </summary>
        private void RefreshRunSave()
        {
            if (Saves == null || !Saves.Has(RunSave.Slot)) return;
            if (TryLoadRunSave(out _, out var error)) return;

            DeleteRunSave();
            _hubNotice = Localization.T("ui.hub.save.corrupt");
            Debug.LogWarning($"[Save] invalid run save deleted: {error}");
        }

        /// <summary>读取并校验 run 存档：结构解析交给 RunSave，关卡序号由本类按内容编排检查。</summary>
        private bool TryLoadRunSave(out RunSaveData save, out string error)
        {
            save = null;
            error = null;
            if (Saves == null)
            {
                error = "save service is not ready";
                return false;
            }
            if (!RunSave.TryLoad(Saves, out save, out error)) return false;
            if (!CombatSession.IsLevelIndexValid(Content, save.LevelIndex))
            {
                error = $"run save level index {save.LevelIndex} is out of range";
                save = null;
                return false;
            }
            return true;
        }

        /// <summary>坏档处理：删槽位、记录错误、回 Hub 并提示；调用方随后返回 false。</summary>
        private void RecoverFromBrokenRunSave(string error)
        {
            DeleteRunSave();
            Debug.LogWarning($"[Save] run save cannot be resumed: {error}");
            ReturnToHub();
            _hub?.ShowNotice(Localization.T("ui.hub.save.corrupt"));
        }

        /// <summary>销毁关卡内的表现对象，切换状态或重开一局前复用。</summary>
        private void DestroyRunViews()
        {
            if (_view != null) Destroy(_view.gameObject);
            if (_hud != null) Destroy(_hud.gameObject);
            if (_overlay != null) Destroy(_overlay.gameObject);
            DestroyShopView();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_hover != null) Destroy(_hover.gameObject);
            _hover = null;
#endif
            _view = null;
            _hud = null;
            _overlay = null;
        }

        /// <summary>销毁商店面板；切关、回 Hub 或关闭覆盖层时调用，避免残留可点行。</summary>
        private void DestroyShopView()
        {
            if (_shopView == null) return;
            Destroy(_shopView.gameObject);
            _shopView = null;
        }

        /// <summary>销毁开局房间面板；进入关卡后不再保留。</summary>
        private void DestroyHub()
        {
            CloseSettings();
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
            _hud?.Render(Session.Run, Session.ChapterId, Session.LevelId, CurrentEndingText());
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
            _hud?.Render(Session.Run, Session.ChapterId, Session.LevelId, CurrentEndingText());
            FinishTurn();
            return result;
        }

        /// <summary>一次结算后的公共收尾：死亡回房间、进入结局，或切到下一关。</summary>
        private void FinishTurn()
        {
            if (Session.Run.Status == RunStatus.Dead)
            {
                // 死亡不再停在关卡里等 R：先记账并删档，再带着本局结算回开局房间。
                RecordRunEnd();
                DeleteRunSave();
                ReturnToHub("ui.hub.result.dead");
                return;
            }
            if (Session.IsAtEnding) ShowEnding();
            else if (Session.Run.PortalEntered && Session.HasNextLevel) AdvanceLevel();
        }

        /// <summary>
        /// 终章清层后要让 HUD 显示结局文本而不是“走进传送门”；其他状态返回 null，
        /// HUD 保持原来的清层/死亡提示。
        /// </summary>
        private string CurrentEndingText()
        {
            if (Session == null || !Session.IsAtEnding) return null;
            var key = Session.EndingKey;
            return string.IsNullOrEmpty(key) ? null : Localization.T(key);
        }

        /// <summary>抵达结局：结算本局并把「通关」结算块带回开局房间，同时把成绩写进档案并删档。</summary>
        public void ShowEnding()
        {
            if (Session == null) return;
            RecordRunEnd(died: false);
            DeleteRunSave();
            ReturnToHub("ui.hub.result.clear");
        }

        /// <summary>
        /// 清层且还有下一关时切关：黑场淡出 → 会话推进 → 重建视图 → 写入新关存档 → 淡入。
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
                // 只有真正切到下一关才写档；失败时保留上一关开头的存档，下一帧仍可重试。
                if (Session.TryAdvance())
                {
                    RebuildViews();
                    _view?.FadeIn();
                    SaveRun();
                }
                _transitioning = false;
            });
            return true;
        }

        /// <summary>按当前 Session.Run 重建视图、HUD 与悬停提示（切关后复用）。</summary>
        private void RebuildViews()
        {
            if (_view != null) Destroy(_view.gameObject);
            if (_hud != null) Destroy(_hud.gameObject);
            DestroyShopView();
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
            _hud.Render(Session.Run, Session.ChapterId, Session.LevelId, CurrentEndingText());
            if (Session.LevelIndex == 0) _hud.ShowTip(Localization.T("ui.hint.first"), 8f);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _hover = DebugHoverTooltip.Create(transform, Palette, Localization);
#endif
        }

        /// <summary>打开商店面板：内容取自本局 offer 列表，每行都可点击，键盘 1/2 仍保留。</summary>
        public void ShowShop()
        {
            if (Session == null || _screen != GameScreen.Run) return;
            _overlayMode = "shop";
            _overlay?.Show(null);
            if (_shopView == null)
                _shopView = ShopView.Create(transform, Session.Shop, Session.Stats, Session.Run,
                    Session.Run.Board.Columns, Session.Run.Board.Rows, Palette, Localization);
            _shopView.Render(Session.Shop, Session.Stats, Session.Run);
            _shopView.ShowDefaultHint();
        }

        /// <summary>打开局外成长覆盖层，展示已解锁进度与价格；商店面板先收起。</summary>
        public void ShowMeta()
        {
            _overlayMode = "meta";
            DestroyShopView();
            _overlay?.Show(OverlayText.Meta(Meta, Content.Progression, Localization));
        }

        /// <summary>关闭当前覆盖层，并把模式标记清空，让输入恢复为战斗操作。</summary>
        public void HideOverlay()
        {
            _overlayMode = string.Empty;
            DestroyShopView();
            _overlay?.Show(null);
        }

        /// <summary>
        /// 打开设置面板。Hub 的「设置」按钮/ S 键与调试接口共用这里；
        /// 面板创建后立即按当前 profile 值渲染，并居中到当前相机取景。
        /// 打开期间输入被设置面板接管，关闭后恢复 Hub 或战斗输入。
        /// </summary>
        public bool OpenSettings()
        {
            _settingsOpen = true;
            // 面板自带遮罩；把 Hub 藏起来，避免标题/按钮从面板边缘露出来。
            if (_hub != null) _hub.gameObject.SetActive(false);
            if (_settingsView == null)
                _settingsView = SettingsView.Create(transform, Palette, Localization);
            // 关卡内相机对准棋盘中心而不是原点；设置面板跟随相机居中，调试打开时也可见。
            if (ViewCamera != null)
                _settingsView.transform.position = new Vector3(
                    ViewCamera.transform.position.x, ViewCamera.transform.position.y, 0f);
            _settingsView.Render(_masterVolume, _muted);
            return true;
        }

        /// <summary>关闭设置面板并销毁它的显示对象；重复调用安全。</summary>
        public void CloseSettings()
        {
            _settingsOpen = false;
            if (_hub != null) _hub.gameObject.SetActive(true);
            if (_settingsView == null) return;
            Destroy(_settingsView.gameObject);
            _settingsView = null;
        }

        /// <summary>
        /// 按 0..100 设置主音量：钳制、写入 profile、应用到音频服务与 AudioListener，
        /// 面板打开时同步刷新。超出范围的值钳到端点，不抛异常。
        /// </summary>
        public void SetMasterVolume(int value)
        {
            _masterVolume = Math.Max(0, Math.Min(100, value));
            Profile["masterVolume"] = _masterVolume;
            Profile["muted"] = _muted;
            ApplyAudioSettings();
            SaveProfile();
            _settingsView?.Render(_masterVolume, _muted);
        }

        /// <summary>设置静音开关；同样立即写 profile 并同步音频。</summary>
        public void SetMuted(bool muted)
        {
            _muted = muted;
            Profile["masterVolume"] = _masterVolume;
            Profile["muted"] = _muted;
            ApplyAudioSettings();
            SaveProfile();
            _settingsView?.Render(_masterVolume, _muted);
        }

        /// <summary>切换静音，供键盘 Enter 与鼠标点击共用。</summary>
        public void ToggleMute() => SetMuted(!_muted);

        /// <summary>在当前音量上加减一档（键盘左右键 / 点击 -/+）。</summary>
        private void ChangeVolume(int delta) => SetMasterVolume(_masterVolume + delta);

        /// <summary>
        /// 把设置应用到两层音频后端：UnityAudioService 的 Volume/SetMuted 与全局
        /// AudioListener.volume。两层都设，任何一层失效时另一层仍然静音/限幅。
        /// 测试模式默认静音是硬约束：即使用户在面板里取消静音，测试运行也不出声。
        /// </summary>
        private void ApplyAudioSettings()
        {
            var volume01 = _masterVolume / 100f;
            var muted = IsEffectivelyMuted();
            if (_audio != null)
            {
                _audio.Volume = volume01;
                _audio.SetMuted(muted);
            }
            AudioListener.volume = muted ? 0f : volume01;
        }

        /// <summary>实际是否静音：用户设置静音，或当前是自动化测试运行。</summary>
        private bool IsEffectivelyMuted() => _muted || (Platform != null && Platform.IsTestMode);

        /// <summary>按序号购买商店 offer；仍在商店界面时立刻刷新面板。</summary>
        public bool BuyOffer(int index) => BuyOffer(index, out _);

        /// <summary>
        /// 按序号购买商店 offer。失败时通过 errorKey 返回可本地化的原因（生命已满/金币不足），
        /// 并在面板底部显示同一条提示；真正扣钱与治疗仍走 CombatSession.TryBuy。
        /// </summary>
        public bool BuyOffer(int index, out string errorKey)
        {
            errorKey = null;
            if (Session == null || index < 0 || index >= Session.Shop.Offers.Count)
            {
                errorKey = "ui.shop.error";
                _shopView?.ShowFeedback(Localization.T(errorKey), Palette.Food);
                return false;
            }

            var offer = Session.Shop.Offers[index];
            var run = Session.Run;
            // 生命已满时治疗不会生效，界面层直接拦下，避免玩家白花金币；Model 的商店规则不改。
            if (run == null || run.Player.Hp >= run.Player.MaxHp - 0.0001f)
            {
                errorKey = "ui.shop.disabled.full";
                _shopView?.ShowFeedback(Localization.T(errorKey), Palette.Hazard);
                return false;
            }

            var ok = Session.TryBuy(offer.Id, out _);
            if (ok)
            {
                _shopView?.ShowFeedback(
                    Localization.T("ui.shop.bought", Localization.T(offer.NameKey)), Palette.SnakeHead);
                RefreshShop();
            }
            else
            {
                errorKey = "ui.shop.disabled.gold";
                _shopView?.ShowFeedback(Localization.T(errorKey), Palette.Food);
            }
            return ok;
        }

        /// <summary>购买后按最新金币与生命重画商店行；没有打开面板时什么也不做。</summary>
        private void RefreshShop()
        {
            if (_shopView == null || Session == null) return;
            _shopView.Render(Session.Shop, Session.Stats, Session.Run);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>
        /// 调试/自动化专用：按 levelId 或编排序号直接跳关，复用正式的重建视图路径。
        /// levelId 非空时优先按 id 查找；否则使用 index。正常游玩不会调用。
        /// </summary>
        public bool DebugGotoLevel(string levelId, int index, out string error)
        {
            error = null;
            if (Session == null || _screen != GameScreen.Run)
            {
                error = "not in run";
                return false;
            }

            var ok = !string.IsNullOrEmpty(levelId)
                ? Session.TryGotoLevel(levelId, out error)
                : Session.TryGotoLevel(index, out error);
            if (!ok) return false;

            // 调试跳关不等待开场点击/过渡：直接收掉提示与缓存输入，再重建目标关视图。
            _introPending = false;
            _introDone = true;
            _transitioning = false;
            _bufferedDirection = null;
            HideOverlay();
            RebuildViews();
            // 跳关是调试动作，不播 0.35s 收拢/展开动画，直接展开光圈让截图立即可见。
            _view?.ShowIris(2f);
            return true;
        }

        /// <summary>
        /// 调试/自动化专用：击败当前关所有敌人，再走一次正式的回合结算。
        /// settle=true 时继续走 FinishTurn（B5 会触发结局并回 Hub）；
        /// settle=false 停在清层态，便于先截 B5 清层图再触发结局。
        /// </summary>
        public bool DebugWinLevel(bool settle, out int defeated, out string error)
        {
            defeated = 0;
            error = null;
            if (Session == null || _screen != GameScreen.Run)
            {
                error = "not in run";
                return false;
            }

            var run = Session.Run;
            if (run.Status == RunStatus.Dead)
            {
                error = "run is dead";
                return false;
            }
            if (run.PortalEntered)
            {
                error = "level already left";
                return false;
            }

            foreach (var enemy in run.Enemies)
            {
                if (!enemy.IsAlive) continue;
                // 直接扣满当前 HP：伤害仍走 Actor.TakeDamage 的正式入口，不自造死亡状态。
                enemy.TakeDamage((int)Math.Ceiling(enemy.Hp));
                defeated++;
            }

            // 调试跳关清层时丢掉飞行中的敌弹，避免清层后还被上一状态误杀；正常结算不受影响。
            run.EnemyBullets.Clear();

            // 用 Session.Wait 走正式五阶段结算：清层/开传送门/回合推进/行动点重置都在这里发生。
            var result = Session.Wait();
            _view?.Render(run, animate: false);
            _view?.PlayEvents(result.Events);
            _hud?.Render(run, Session.ChapterId, Session.LevelId, CurrentEndingText());

            if (settle) FinishTurn();
            return true;
        }
#endif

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
        /// 输入分发：设置面板优先；Hub 只认开始/设置/退出；Run 里方向键/WASD 走一步，空格跳过回合，
        /// R 重开，Tab/M 开商店/成长，Esc 关覆盖层，1/2 或鼠标点行在商店里购买。
        /// 鼠标左键只用于商店行与关卡内右上角退出按钮，不会和 Q/E 技能槽、Tab、Space 抢输入。
        /// 开场提示未消失前只认启动输入：空格在这一阶段只负责开始游戏，不会顺手跳过一个回合。
        /// </summary>
        private void ReadInput()
        {
            // 设置面板可能从 Hub 打开，也可能由调试接口在关卡里打开；两种情况都先接管输入。
            if (_settingsOpen)
            {
                ReadSettingsInput();
                return;
            }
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

            // 覆盖层打开时暂停战斗输入：商店里鼠标点行或 1/2 购买，Tab/Esc 关闭，M 切局外；
            // 局外面板里 Tab 切商店、M/Esc 关闭。覆盖层期间不移动，也不会误触右上角退出。
            if (!string.IsNullOrEmpty(_overlayMode))
            {
                HandleOverlayInput(keyboard);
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
            if (keyboard.tabKey.wasPressedThisFrame) ShowShop();
            if (keyboard.mKey.wasPressedThisFrame) ShowMeta();
            if (keyboard.escapeKey.wasPressedThisFrame) HideOverlay();
        }

        /// <summary>
        /// 覆盖层输入：商店行用世界坐标命中，命中后回到 BuyOffer 的正式购买路径；
        /// 键盘 1/2 与鼠标共用同一个入口。所有分支都 return，避免同帧再触发战斗动作。
        /// </summary>
        private void HandleOverlayInput(Keyboard keyboard)
        {
            var mouse = Mouse.current;
            if (_overlayMode == "shop")
            {
                if (mouse != null && mouse.leftButton.wasPressedThisFrame && !_transitioning &&
                    _shopView != null && TryMouseWorld(out var world))
                {
                    var offerIndex = _shopView.HitTest(world);
                    if (offerIndex >= 0) BuyOffer(offerIndex);
                    return;
                }

                if (keyboard == null) return;
                if (keyboard.tabKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
                {
                    HideOverlay();
                    return;
                }
                if (keyboard.digit1Key.wasPressedThisFrame) { BuyOffer(0); return; }
                if (keyboard.digit2Key.wasPressedThisFrame) { BuyOffer(1); return; }
                if (keyboard.mKey.wasPressedThisFrame) ShowMeta();
                return;
            }

            if (keyboard == null) return;
            if (keyboard.tabKey.wasPressedThisFrame) { ShowShop(); return; }
            if (keyboard.mKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame) HideOverlay();
        }

        /// <summary>
        /// 开局房间输入：Enter 开始、S 打开设置、Esc 退出；
        /// 鼠标左键命中开始/继续/设置/退出按钮时走各自的正式路径。
        /// 设置面板打开时 ReadInput 会先转到 ReadSettingsInput，不会落到这里误触背后的按钮。
        /// 「继续游戏」只在 run 存档存在时由 HubView 显示并参与命中。
        /// </summary>
        private void ReadHubInput()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.enterKey.wasPressedThisFrame) { StartRunFromHub(); return; }
                if (keyboard.sKey.wasPressedThisFrame) { OpenSettings(); return; }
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
                case HubAction.Continue:
                    ContinueRunFromHub(out _);
                    break;
                case HubAction.Weapon:
                {
                    // 卡片只改开局选择并立即落 profile；真正开局仍走 StartRunFromHub。
                    var weaponId = _hub.HitTestWeapon(world);
                    if (!string.IsNullOrEmpty(weaponId)) SelectWeapon(weaponId, out _);
                    break;
                }
                case HubAction.Settings:
                    OpenSettings();
                    break;
                case HubAction.Exit:
                    QuitFromHub();
                    break;
            }
        }

        /// <summary>
        /// 设置面板输入：Esc 返回 Hub，Enter 切换静音，左右方向键各调 5 点音量；
        /// 鼠标命中 -/+/音量条/静音/返回时走与键盘相同的 SetMasterVolume/SetMuted/CloseSettings。
        /// 所有分支都 return，避免面板打开时误触背后的 Hub 开始/退出按钮。
        /// </summary>
        private void ReadSettingsInput()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.escapeKey.wasPressedThisFrame) { CloseSettings(); return; }
                if (keyboard.enterKey.wasPressedThisFrame) { ToggleMute(); return; }
                if (keyboard.leftArrowKey.wasPressedThisFrame) { ChangeVolume(-5); return; }
                if (keyboard.rightArrowKey.wasPressedThisFrame) { ChangeVolume(5); return; }
            }

            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            if (_settingsView == null || !TryMouseWorld(out var world)) return;
            var hit = _settingsView.HitTest(world);
            switch (hit.Action)
            {
                case SettingsAction.VolumeDown:
                    ChangeVolume(-5);
                    break;
                case SettingsAction.VolumeUp:
                    ChangeVolume(5);
                    break;
                case SettingsAction.VolumeBar:
                    SetMasterVolume(hit.Volume);
                    break;
                case SettingsAction.Mute:
                    ToggleMute();
                    break;
                case SettingsAction.Back:
                    CloseSettings();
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
                _settingsOpen || !string.IsNullOrEmpty(_overlayMode))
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

        /// <summary>
        /// 把当前会话写进独立的 run 槽位；失败只记录警告，不影响本帧游戏。
        /// 存档内容永远从当前 RunState 重新拍快照，不缓存上一关的旧快照。
        /// </summary>
        public bool SaveRun()
        {
            if (Saves == null || Session == null) return false;
            if (RunSave.TrySave(Saves, Session, out var error)) return true;
            Debug.LogWarning($"[Save] run save failed: {error}");
            return false;
        }

        /// <summary>删除 run 槽位（死亡/通关/新开局/坏档时调用）；不存在时 SaveService 内部会直接跳过。</summary>
        private void DeleteRunSave()
        {
            if (Saves == null) return;
            try
            {
                Saves.Delete(RunSave.Slot);
            }
            catch (Exception ex)
            {
                // 删除失败不阻塞流程：下一次 Save 会覆盖，或下次打开房间时再清理。
                Debug.LogWarning($"[Save] cannot delete run save: {ex.Message}");
            }
        }

        /// <summary>
        /// /state 的 run 存档摘要：存在时返回版本/种子/关卡/关键资源，坏档返回 valid=false。
        /// 只读，不修改槽位；真正的坏档清理发生在回 Hub 与继续游戏时。
        /// </summary>
        public JsonObject DescribeRunSave()
        {
            if (!HasRunSave) return null;
            if (!TryLoadRunSave(out var save, out var error))
                return new JsonObject { ["valid"] = false, ["error"] = error };

            var summary = new JsonObject
            {
                ["valid"] = true,
                ["version"] = save.Version,
                ["seed"] = save.Seed,
                ["levelIndex"] = save.LevelIndex,
                ["hp"] = DisplayValue(save.Carry.Hp),
                ["maxHp"] = DisplayValue(save.Carry.MaxHp),
                ["bodyLength"] = save.Carry.BodyLength,
                ["weaponId"] = save.Carry.WeaponId,
                ["runGold"] = save.Carry.RunGold,
                ["extraActionTurns"] = save.Carry.ExtraActionTurns,
                ["kills"] = save.Stats.Kills,
                ["levelsCleared"] = save.Stats.LevelsCleared,
                ["savedAtUtc"] = save.SavedAtUtc == DateTime.MinValue ? null : save.SavedAtUtc.ToString("o")
            };
            var items = new JsonObject();
            foreach (var pair in save.Carry.ItemCounts) items[pair.Key] = pair.Value;
            summary["itemCounts"] = items;
            return summary;
        }

        /// <summary>调试 JSON 的数值显示：与 HUD/其他状态字段一致，保留 1 位小数。</summary>
        private static double DisplayValue(float value)
            => Math.Round(value, 1, MidpointRounding.AwayFromZero);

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
            if (Saves != null && Saves.TryLoad("profile", out var document, out _))
            {
                // 旧档可能没有设置字段；在这里补齐内存默认值，下一次 SaveProfile 就会写回。
                var loaded = document.Data;
                if (!loaded.ContainsKey("masterVolume")) loaded["masterVolume"] = 100;
                if (!loaded.ContainsKey("muted")) loaded["muted"] = false;
                // 旧档没有开局武器字段：补默认长剑，下一次 SaveProfile 就会写回。
                if (!loaded.ContainsKey("selectedWeapon")) loaded["selectedWeapon"] = DefaultWeaponId;
                return loaded;
            }
            return new JsonObject
            {
                ["version"] = 3,
                ["metaGold"] = 0,
                ["bestScore"] = 0,
                ["bestLevel"] = 0,
                ["runs"] = 0,
                ["deaths"] = 0,
                ["lastSeed"] = 0,
                ["masterVolume"] = 100,
                ["muted"] = false,
                ["selectedWeapon"] = DefaultWeaponId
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

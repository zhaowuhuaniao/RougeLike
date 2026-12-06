using System;
using System.IO;
using Rougelike.Core.I18n;
using Rougelike.Core.Json;
using Rougelike.Core.Save;
using Rougelike.Core.Unity;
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
                // hub-save 会先构造一份真实的 run 存档（A1 存档），用来验证有档时「继续游戏」按钮出现。
                // settings 在 Hub 上再叠一层设置面板，验证入口、滑块、静音与返回都可点。
                if (screen == "hub" || screen == "hub-save" || screen == "settings")
                {
                    var platform = new UnityPlatform();
                    // 与游戏完全相同的槽位服务；batchmode 下根目录自动隔离到 UserSettings/TestSaves。
                    var saves = new SaveService(new FileSaveStorage(GameBootstrap.SavesRootFor(platform)), 3);
                    if (screen == "hub-save")
                    {
                        var hubMeta = MetaProgression.FromJson(new JsonObject());
                        // 存档画面验证的是“关卡内继续”，所以直接从 A1 建会话，不进入开局房间。
                        var hubSession = new CombatSession(content, hubMeta, seed, startInRoom: false);
                        // 让存档摘要不是满血/0 金，截图与调试输出更容易辨认。
                        hubSession.Run.Player.TakeDamage(3);
                        hubSession.Run.RunGold = 7;
                        hubSession.Stats.RunGold = 7;
                        if (!RunSave.TrySave(saves, hubSession, out var saveError))
                            throw new InvalidOperationException(saveError);
                    }

                    var hub = HubView.Create(null, palette, localization);
                    hub.ConfigureCamera(camera);

                    var hasRunSave = RunSave.TryLoad(saves, out _, out _);
                    if (screen == "hub-save" && !hasRunSave)
                        throw new InvalidOperationException("constructed run save could not be reloaded");
                    Debug.Log($"SHOT HUB SAVES root={GameBootstrap.SavesRootFor(platform)} test={platform.IsTestMode} hasRunSave={hasRunSave}");
                    hub.ShowContinue(hasRunSave);
                    hub.ShowResult(null);

                    // 交互画面要模拟一次按钮点击：先把按钮世界坐标换算成屏幕坐标，
                    // 再按 GameBootstrap 的同一路径换算回世界坐标，命中失败直接判 FAIL。
                    RequireClick(camera, hub.StartButtonWorld,
                        world => hub.HitTest(world) == HubAction.Start, "ui.hub.start");
                    RequireClick(camera, hub.SettingsButtonWorld,
                        world => hub.HitTest(world) == HubAction.Settings, "ui.hub.settings");
                    RequireClick(camera, hub.ExitButtonWorld,
                        world => hub.HitTest(world) == HubAction.Exit, "ui.hub.exit");
                    if (hasRunSave)
                    {
                        RequireClick(camera, hub.ContinueButtonWorld,
                            world => hub.HitTest(world) == HubAction.Continue, "ui.hub.continue");
                    }
                    else if (hub.HitTest(hub.ContinueButtonWorld) == HubAction.Continue)
                    {
                        throw new InvalidOperationException("continue button is clickable without a run save");
                    }

                    // 操作提示必须来自 ui.csv，横幅在截图里能直接看到。
                    Debug.Log($"SHOT HUB HINT '{localization.T("ui.hub.hint.controls")} | {localization.T("ui.hub.hint.controls2")}'");

                    if (screen == "settings")
                    {
                        // 与游戏内一致：设置打开时 Hub 整体隐藏，只留设置面板与遮罩。
                        hub.gameObject.SetActive(false);
                        // 设置面板真实地叠在遮罩上；40% 与“静音关”让滑块和开关都容易辨认。
                        var settingsView = SettingsView.Create(null, palette, localization);
                        settingsView.Render(40, false);
                        RequireClick(camera, settingsView.MinusButtonWorld,
                            world => settingsView.HitTest(world).Action == SettingsAction.VolumeDown, "ui.settings.minus");
                        RequireClick(camera, settingsView.PlusButtonWorld,
                            world => settingsView.HitTest(world).Action == SettingsAction.VolumeUp, "ui.settings.plus");
                        // 点在音量条正中间应得到 50%，证明点击条能直接取值。
                        RequireClick(camera, settingsView.VolumeBarWorld, world =>
                        {
                            var hit = settingsView.HitTest(world);
                            return hit.Action == SettingsAction.VolumeBar && hit.Volume == 50;
                        }, "settings-volume-bar");
                        RequireClick(camera, settingsView.MuteButtonWorld,
                            world => settingsView.HitTest(world).Action == SettingsAction.Mute, "settings-mute");
                        RequireClick(camera, settingsView.BackButtonWorld,
                            world => settingsView.HitTest(world).Action == SettingsAction.Back, "ui.settings.back");

                        if (!settingsView.VolumeText.Contains("40"))
                            throw new InvalidOperationException(
                                $"settings volume label '{settingsView.VolumeText}' does not show 40%");
                        if (string.IsNullOrEmpty(settingsView.MuteText) || string.IsNullOrEmpty(settingsView.BackText))
                            throw new InvalidOperationException("settings mute/back labels are empty");
                        Debug.Log($"SHOT SETTINGS volume='{settingsView.VolumeText}' mute='{settingsView.MuteText}' " +
                                  $"back='{settingsView.BackText}' hint='{localization.T("ui.settings.hint")}'");

                        var settingsPng = Render(camera, width, height);
                        SavePng(path, settingsPng);
                        Debug.Log($"SHOT OK {Path.GetFullPath(path)} {width}x{height} seed={seed} screen={screen} volume=40 muted=false");
                        EditorApplication.Exit(0);
                        return;
                    }

                    var hubPng = Render(camera, width, height);
                    SavePng(path, hubPng);
                    Debug.Log($"SHOT OK {Path.GetFullPath(path)} {width}x{height} seed={seed} screen={screen} hasRunSave={hasRunSave}");
                    EditorApplication.Exit(0);
                    return;
                }

                var meta = MetaProgression.FromJson(new Rougelike.Core.Json.JsonObject());
                // --shot room 从开局房间开始；其余关卡画面（board/shop/...）仍直接从 A1 开始，
                // 保证既有截图基线不变。
                var session = new CombatSession(content, meta, seed, startInRoom: screen == "room");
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
                // A1 是玩家进入的第一关：截图也要显示一次性新手提示。
                if (screen == "board")
                {
                    hud.ShowTip(localization.T("ui.hint.first"), 8f);
                    Debug.Log($"SHOT BOARD TIP '{hud.TipText}'");
                }
                if (screen == "room") VerifyStartRoom(session);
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
                    // 从真实的 A5 关卡出发，让 Boss 自己走到玩家身边再起手蓄力：
                    // 截图里既要有 2×2 足迹上的方向箭头，也要验证后摇颜色与移动补间起点。
                    if (!content.Levels.TryGet("A5", out var bossLevel))
                        throw new InvalidOperationException("A5 level is missing");

                    var bossRun = LevelBuilder.Create(bossLevel, content.Config, content.Weapons, 1,
                        content.Equipment, content.Items, content.Units);
                    var bossEngine = new TurnEngine(bossRun);
                    var boss = bossRun.Enemies[0];
                    view.Render(bossRun, animate: false);
                    AdvanceToTelegraph(bossRun, bossEngine, boss);

                    // 预警态：箭头必须在可见、且排序高于 HP 数字。
                    view.Render(bossRun, animate: false);
                    VerifyBossTelegraph(boss);

                    // 下一回合 Boss 出手并进入后摇：位置没变，所以补间的起点必须仍是
                    // 足迹中心，而不是锚点（旧 bug 会让 2×2 Boss 每回合抖动半格）。
                    view.Capture(bossRun);
                    bossEngine.Wait();
                    view.Render(bossRun, animate: true);
                    VerifyBossMoveAnchor(boss);
                    VerifyBossRecovery(boss, palette);
                    Debug.Log($"SHOT BOSS RECOVER turn={bossRun.Turn} intent={boss.Intent} " +
                              $"recover={boss.RecoverTurns} telegraph={(boss.TelegraphDirection?.ToString() ?? "null")}");

                    // 走完后摇后重新蓄力，最终截图停在可看到箭头的那一帧。
                    var reguard = 0;
                    while (boss.TelegraphDirection == null && reguard++ < 8)
                    {
                        if (bossRun.Status != RunStatus.Playing)
                            throw new InvalidOperationException("boss level ended before the second telegraph");
                        bossEngine.Wait();
                    }
                    if (boss.TelegraphDirection == null)
                        throw new InvalidOperationException("boss did not recharge after recovery");

                    view.Render(bossRun, animate: false);
                    hud.Render(bossRun, "A", "A5");
                    VerifyBossTelegraph(boss);
                    Debug.Log($"SHOT BOSS OK turn={bossRun.Turn} intent={boss.Intent} charge={boss.ChargeRemaining} " +
                              $"telegraph={boss.TelegraphDirection} recover={boss.RecoverTurns} " +
                              $"pos=({boss.Position.X},{boss.Position.Y})");
                }
                else if (screen == "shop")
                {
                    // 模拟一个真实可操作商店：12 金只够小回血，并把 HP 打掉 6，行不会因满血变灰。
                    session.Stats.RunGold = 12;
                    session.Run.Player.TakeDamage(6);
                    hud.Render(session.Run, session.ChapterId, session.LevelId);

                    var shopView = ShopView.Create(null, session.Shop, session.Stats, session.Run,
                        session.Run.Board.Columns, session.Run.Board.Rows, palette, localization);
                    shopView.Render(session.Shop, session.Stats, session.Run);

                    // 每一行都必须真的可点：世界坐标 → 屏幕 → 世界坐标，再交给同一命中测试。
                    RequireClick(camera, shopView.OfferWorld(0),
                        world => shopView.HitTest(world) == 0, "shop-row1");
                    RequireClick(camera, shopView.OfferWorld(1),
                        world => shopView.HitTest(world) == 1, "shop-row2");

                    // 12 金买得起 10 金的小回血、买不起 18 金的大回血，截图同时体现可买与灰态。
                    if (!shopView.IsOfferEnabled(0))
                        throw new InvalidOperationException("shop row 1 should be enabled with 12 gold and 20/26 HP");
                    if (shopView.IsOfferEnabled(1))
                        throw new InvalidOperationException("shop row 2 should be disabled with 12 gold");
                    // 面板必须留在棋盘内：顶边低于 HUD 提示行，底边不越出棋盘。
                    if (shopView.PanelTop >= session.Run.Board.Rows + 0.5f)
                        throw new InvalidOperationException("shop panel overlaps the HUD");
                    if (shopView.PanelBottom <= -0.5f)
                        throw new InvalidOperationException("shop panel leaves the board");

                    Debug.Log($"SHOT SHOP OK gold={session.Stats.RunGold} hp={session.Run.Player.Hp:0.#}/{session.Run.Player.MaxHp:0.#} " +
                              $"row1='{shopView.OfferText(0)}' [{shopView.OfferStatus(0)}] " +
                              $"row2='{shopView.OfferText(1)}' [{shopView.OfferStatus(1)}] panel={shopView.PanelBottom:0.##}..{shopView.PanelTop:0.##}");
                }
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
        /// 校验开局房间截图的内容：章节/关卡 id、传送门已开、手里默认长剑、
        /// 地上两把武器各有可见的三角精灵，且这些三角排在高于地板、低于 HUD 的层。
        /// 任何一项不成立都让 --shot room 失败，避免交一张看不出房间要素的图。
        /// </summary>
        private static void VerifyStartRoom(CombatSession session)
        {
            var run = session.Run;
            if (!session.InStartRoom) throw new InvalidOperationException("shot room did not start in the start room");
            if (session.ChapterId != "room" || session.LevelId != "room.start")
                throw new InvalidOperationException(
                    $"shot room is at {session.ChapterId}-{session.LevelId}, expected room-room.start");
            if (!run.PortalOpen) throw new InvalidOperationException("start room portal is not open");
            if (run.PlayerWeapon?.Def.Id != "wp_sword")
                throw new InvalidOperationException(
                    $"start room weapon is '{run.PlayerWeapon?.Def.Id}', expected wp_sword");
            if (run.WeaponPickups.Count != 2)
                throw new InvalidOperationException(
                    $"start room has {run.WeaponPickups.Count} weapon pickups, expected 2");

            Color? firstColor = null;
            for (var i = 0; i < run.WeaponPickups.Count; i++)
            {
                var pickup = run.WeaponPickups[i];
                var go = GameObject.Find("weapon_pickup" + i);
                if (go == null)
                    throw new InvalidOperationException($"weapon pickup sprite {i} is missing");
                var renderer = go.GetComponent<SpriteRenderer>();
                if (renderer == null || !renderer.enabled)
                    throw new InvalidOperationException($"weapon pickup sprite {i} is not visible");
                // 地板格是 0，HUD 最低是 10；三角必须夹在中间。
                if (renderer.sortingOrder <= 0 || renderer.sortingOrder >= 10)
                    throw new InvalidOperationException(
                        $"weapon pickup sprite {i} order {renderer.sortingOrder} is not above floor and below HUD");
                if (Mathf.Abs(go.transform.localPosition.x - pickup.Position.X) > 0.01f ||
                    Mathf.Abs(go.transform.localPosition.y - pickup.Position.Y) > 0.01f)
                    throw new InvalidOperationException(
                        $"weapon pickup sprite {i} is not on cell ({pickup.Position.X},{pickup.Position.Y})");
                if (!firstColor.HasValue) firstColor = renderer.color;
                else if (renderer.color == firstColor.Value)
                    throw new InvalidOperationException("weapon pickups use the same triangle color, expected two colors");
            }

            var portal = GameObject.Find("portal");
            if (portal == null) throw new InvalidOperationException("portal sprite is missing");
            var portalRenderer = portal.GetComponent<SpriteRenderer>();
            if (portalRenderer == null || !portalRenderer.enabled)
                throw new InvalidOperationException("portal sprite is not visible");

            var weaponLog = string.Join(" ", new[]
            {
                $"{run.WeaponPickups[0].WeaponId}@({run.WeaponPickups[0].Position.X},{run.WeaponPickups[0].Position.Y})",
                $"{run.WeaponPickups[1].WeaponId}@({run.WeaponPickups[1].Position.X},{run.WeaponPickups[1].Position.Y})"
            });
            Debug.Log($"SHOT ROOM OK level={session.ChapterId}-{session.LevelId} weapon={run.PlayerWeapon?.Def.Id} " +
                      $"portal=({run.Portal.Value.X},{run.Portal.Value.Y}) weapons=[{weaponLog}] " +
                      $"cell=({run.Player.Position.X},{run.Player.Position.Y})");
        }

        /// <summary>
        /// 让 A5 的 Boss 自己走到玩家身边并起手蓄力；进不了预警态就让 --shot 失败，
        /// 避免交出一张“Boss 还没进射程”的假截图。
        /// </summary>
        private static void AdvanceToTelegraph(RunState run, TurnEngine engine, Actor boss)
        {
            var guard = 0;
            while (boss.TelegraphDirection == null && guard++ < 30)
            {
                if (run.Status != RunStatus.Playing)
                    throw new InvalidOperationException("boss level ended before the telegraph");
                engine.Wait();
            }
            if (boss.TelegraphDirection == null)
                throw new InvalidOperationException("boss never entered charge/telegraph state");
        }

        /// <summary>
        /// 2×2 Boss 的精灵目标是足迹中心；Capture 记录补间起点时也必须用中心，
        /// 否则每回合都会从锚点弹回中心，看起来像受击抖动。
        /// </summary>
        private static void VerifyBossMoveAnchor(Actor boss)
        {
            var sprite = GameObject.Find(boss.Id);
            if (sprite == null) throw new InvalidOperationException("boss sprite is missing");
            var offset = (boss.Size - 1) * 0.5f;
            var expected = new Vector3(boss.Position.X + offset, boss.Position.Y + offset, -0.1f);
            var delta = sprite.transform.localPosition - expected;
            if (delta.sqrMagnitude > 0.0001f)
                throw new InvalidOperationException(
                    $"boss tween starts at {sprite.transform.localPosition}, expected footprint center {expected}");
            Debug.Log($"SHOT BOSS ANCHOR OK from=({expected.x:0.##},{expected.y:0.##})");
        }

        /// <summary>
        /// 后摇阶段（Intent=Recover）Boss 色块必须换成冷灰，和待机红区分开；
        /// 只靠 HUD 文字提示不够，棋盘上也要能看出这 3 个阶段不能行动。
        /// </summary>
        private static void VerifyBossRecovery(Actor boss, Palette palette)
        {
            if (boss.Intent != EnemyIntent.Recover || boss.RecoverTurns <= 0)
                throw new InvalidOperationException(
                    $"boss is not recovering: intent={boss.Intent} recover={boss.RecoverTurns}");
            var sprite = GameObject.Find(boss.Id);
            if (sprite == null) throw new InvalidOperationException("boss sprite is missing");
            var renderer = sprite.GetComponent<SpriteRenderer>();
            if (renderer == null) throw new InvalidOperationException("boss sprite has no renderer");
            var color = renderer.color;
            if (Mathf.Abs(color.r - palette.Wall.r) > 0.001f ||
                Mathf.Abs(color.g - palette.Wall.g) > 0.001f ||
                Mathf.Abs(color.b - palette.Wall.b) > 0.001f)
                throw new InvalidOperationException(
                    $"boss recover color {color} is not the recover wall color {palette.Wall}");
            Debug.Log($"SHOT BOSS RECOVER COLOR OK color={color} turns={boss.RecoverTurns}");
        }

        /// <summary>
        /// 截图用断言：蓄力中的 Boss 必须在场景里有一个可见、排序高于 HP 数字、
        /// 且落在 2×2 足迹中心偏上的预警箭头。缺一就 SHOT FAIL，而不是交一张没预警的图。
        /// </summary>
        private static void VerifyBossTelegraph(Actor boss)
        {
            var arrow = GameObject.Find("telegraph." + boss.Id);
            if (arrow == null) throw new InvalidOperationException("telegraph sprite is missing");
            var renderer = arrow.GetComponent<SpriteRenderer>();
            if (renderer == null || !renderer.enabled)
                throw new InvalidOperationException("telegraph sprite is not visible");
            if (renderer.sortingOrder <= ActorHealthBar.EnemyTopTextOrder)
                throw new InvalidOperationException(
                    $"telegraph order {renderer.sortingOrder} is not above enemy HP text {ActorHealthBar.EnemyTopTextOrder}");

            var offset = (boss.Size - 1) * 0.5f;
            var position = arrow.transform.localPosition;
            if (Mathf.Abs(position.x - (boss.Position.X + offset)) > 0.01f)
                throw new InvalidOperationException($"telegraph x {position.x} is not centered on the footprint");
            if (position.y <= boss.Position.Y + offset)
                throw new InvalidOperationException($"telegraph y {position.y} is not above the footprint center");
            if (position.y > boss.Position.Y + boss.Size)
                throw new InvalidOperationException($"telegraph y {position.y} escaped the footprint");
            Debug.Log($"SHOT TELEGRAPH visible id={boss.Id} dir={boss.TelegraphDirection} " +
                      $"order={renderer.sortingOrder} pos=({position.x:0.##},{position.y:0.##})");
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

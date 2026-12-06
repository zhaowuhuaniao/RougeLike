using System;
using Rougelike.Core.Diagnostics;
using Rougelike.Core.Json;
using Rougelike.Model;
using UnityEngine;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Game
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    /// <summary>基于 Actor 的整局流程的本机回环调试接口。</summary>
    public sealed class GameDebugSurface : IDebugSurface
    {
        private readonly GameBootstrap _game;

        /// <summary>绑定到组合根；后续所有动作都借它的公共方法驱动同一套正式代码路径。</summary>
        public GameDebugSurface(GameBootstrap game)
        {
            _game = game ?? throw new ArgumentNullException(nameof(game));
        }

        /// <summary>GET /state 的状态快照。</summary>
        public string GetStateJson() => J.Stringify(BuildState());

        /// <summary>
        /// POST /action 的分发：按动作名调用组合根的公共方法，返回统一 JSON。
        /// 会话尚未就绪时只回错误，不抛异常。
        /// </summary>
        public string ExecuteAction(string action, JsonObject args)
        {
            var act = (action ?? string.Empty).Trim().ToLowerInvariant();

            // 两个外壳动作不依赖会话：Hub 是开局前的状态，hub_start 必须能建出新局。
            if (act == "hub_start")
            {
                // 用 Hub 当前选择开局；选择本身由 select_weapon 落 profile。
                _game.StartRunFromHub();
                return J.Stringify(new JsonObject
                {
                    ["ok"] = true,
                    ["screen"] = "run",
                    ["seed"] = _game.Session.Seed,
                    ["weapon"] = _game.Session.Run.PlayerWeapon?.Def.Id,
                    ["selectedWeapon"] = _game.SelectedWeaponId,
                    ["hasRunSave"] = _game.HasRunSave
                });
            }

            // 选武器不要求已在 Hub：关卡内也能改“下一次新局”的选择，但不会换掉当前武器。
            if (act == "select_weapon")
            {
                var weaponId = args.GetString("id") ?? args.GetString("weapon");
                var ok = _game.SelectWeapon(weaponId, out var error);
                return J.Stringify(new JsonObject
                {
                    ["ok"] = ok,
                    ["error"] = error,
                    ["selectedWeapon"] = _game.SelectedWeaponId,
                    ["saved"] = _game.Profile.GetString("selectedWeapon"),
                    ["screen"] = _game.Screen.ToString().ToLowerInvariant()
                });
            }

            if (act == "continue_run")
            {
                // 继续游戏不要求当前停在 Hub：重启进程后测试模式可能已经自动开了一局，
                // 这里直接按 run 存档替换回上次退出的关卡开头。
                var ok = _game.ContinueRunFromHub(out var error);
                var result = new JsonObject
                {
                    ["ok"] = ok,
                    ["error"] = error,
                    ["screen"] = _game.Screen.ToString().ToLowerInvariant(),
                    ["hasRunSave"] = _game.HasRunSave
                };
                if (ok)
                {
                    var resumed = _game.Session;
                    result["seed"] = resumed.Seed;
                    result["levelIndex"] = resumed.LevelIndex;
                    result["chapter"] = resumed.ChapterId;
                    result["level"] = resumed.LevelId;
                    result["hp"] = DisplayValue(resumed.Run.Player.Hp);
                    result["maxHp"] = DisplayValue(resumed.Run.Player.MaxHp);
                    result["gold"] = resumed.Run.RunGold;
                    result["kills"] = resumed.Stats.Kills;
                    result["weapon"] = resumed.Run.PlayerWeapon?.Def.Id;
                    result["selectedWeapon"] = _game.SelectedWeaponId;
                    var items = new JsonObject();
                    foreach (var pair in resumed.Run.ItemCounts) items[pair.Key] = pair.Value;
                    result["items"] = items;
                }
                return J.Stringify(result);
            }

            if (act == "exit_run")
            {
                _game.ExitRunToHub();
                return J.Stringify(new JsonObject
                {
                    ["ok"] = true,
                    ["screen"] = "hub",
                    ["hasRunSave"] = _game.HasRunSave,
                    ["runSave"] = _game.DescribeRunSave()
                });
            }

            // 设置动作不依赖会话：Hub 首次启动、测试模式自动开局、关卡内调试都能打开面板。
            if (act == "settings_open")
            {
                _game.OpenSettings();
                return J.Stringify(new JsonObject
                {
                    ["ok"] = true,
                    ["open"] = _game.SettingsOpen,
                    ["screen"] = _game.Screen.ToString().ToLowerInvariant(),
                    ["volume"] = _game.MasterVolume,
                    ["muted"] = _game.Muted
                });
            }

            if (act == "settings_close")
            {
                _game.CloseSettings();
                return J.Stringify(new JsonObject
                {
                    ["ok"] = true,
                    ["open"] = _game.SettingsOpen,
                    ["screen"] = _game.Screen.ToString().ToLowerInvariant()
                });
            }

            if (act == "set_volume")
            {
                // 兼容 value / volume 两种参数名；缺参明确报错，不把 0 当成“没传”。
                var hasValue = args.ContainsKey("value") || args.ContainsKey("volume");
                var volume = args.ContainsKey("value") ? args.GetInt("value", -1) : args.GetInt("volume", -1);
                if (!hasValue || volume < 0 || volume > 100)
                    return J.Stringify(new JsonObject { ["ok"] = false, ["error"] = "need 'value' in 0..100" });

                _game.SetMasterVolume(volume);
                return J.Stringify(new JsonObject
                {
                    ["ok"] = true,
                    ["volume"] = _game.MasterVolume,
                    ["muted"] = _game.Muted,
                    ["open"] = _game.SettingsOpen
                });
            }

            if (act == "set_mute")
            {
                var hasMuted = args.ContainsKey("muted") || args.ContainsKey("value");
                if (!hasMuted)
                    return J.Stringify(new JsonObject { ["ok"] = false, ["error"] = "need 'muted' true/false" });

                _game.SetMuted(args.GetBool("muted", args.GetBool("value", false)));
                return J.Stringify(new JsonObject
                {
                    ["ok"] = true,
                    ["volume"] = _game.MasterVolume,
                    ["muted"] = _game.Muted,
                    ["open"] = _game.SettingsOpen
                });
            }

            var session = _game.Session;
            if (session == null)
                return J.Stringify(new JsonObject { ["ok"] = false, ["error"] = _game.StartupError ?? "session not ready" });

            switch (act)
            {
                case "move":
                case "step":
                {
                    if (_game.Screen != GameScreen.Run)
                        return J.Stringify(new JsonObject { ["ok"] = false, ["error"] = "not in run", ["screen"] = "hub" });
                    var text = args.GetString("dir") ?? args.GetString("direction") ?? "up";
                    if (!Directions.TryParse(text, out var direction))
                        return J.Stringify(new JsonObject { ["ok"] = false, ["error"] = $"unknown direction '{text}'" });
                    var result = _game.Step(direction);
                    return J.Stringify(new JsonObject
                    {
                        ["ok"] = true,
                        ["moved"] = result.Moved,
                        ["attacked"] = result.Attacked,
                        ["killed"] = result.EnemyKilled,
                        ["shots"] = result.ShotsFired,
                        ["status"] = session.Run.Status.ToString().ToLowerInvariant(),
                        ["turn"] = session.Run.Turn
                    });
                }

                case "wait":
                {
                    if (_game.Screen != GameScreen.Run)
                        return J.Stringify(new JsonObject { ["ok"] = false, ["error"] = "not in run", ["screen"] = "hub" });
                    var result = _game.Wait();
                    return J.Stringify(new JsonObject
                    {
                        ["ok"] = true,
                        ["moved"] = result.Moved,
                        ["attacked"] = result.Attacked,
                        ["killed"] = result.EnemyKilled,
                        ["shots"] = result.ShotsFired,
                        ["status"] = session.Run.Status.ToString().ToLowerInvariant(),
                        ["turn"] = session.Run.Turn,
                        ["actionsLeft"] = session.Run.ActionsLeft
                    });
                }

                case "advance":
                {
                    var advanced = _game.AdvanceLevel();
                    return J.Stringify(new JsonObject
                    {
                        ["ok"] = advanced,
                        ["level"] = session.LevelId,
                        ["chapter"] = session.ChapterId
                    });
                }

                case "goto_level":
                {
                    // 调试/自动化跳关：levelId（默认 B5 等按 id）优先，否则用 index。
                    var levelId = args.GetString("levelId") ?? args.GetString("level") ?? args.GetString("id");
                    var index = args.GetInt("index", -1);
                    if (string.IsNullOrEmpty(levelId) && index < 0)
                        return J.Stringify(new JsonObject { ["ok"] = false, ["error"] = "need 'levelId' or 'index'" });
                    if (!_game.DebugGotoLevel(levelId, index, out var error))
                        return J.Stringify(new JsonObject { ["ok"] = false, ["error"] = error });
                    return J.Stringify(new JsonObject
                    {
                        ["ok"] = true,
                        ["screen"] = _game.Screen.ToString().ToLowerInvariant(),
                        ["chapter"] = session.ChapterId,
                        ["level"] = session.LevelId,
                        ["status"] = session.Run.Status.ToString().ToLowerInvariant(),
                        ["hp"] = DisplayValue(session.Run.Player.Hp),
                        ["maxHp"] = DisplayValue(session.Run.Player.MaxHp),
                        ["enemies"] = session.Run.Enemies.Count
                    });
                }

                case "win_level":
                {
                    // 先真实击败所有敌人，再由 DebugWinLevel 走正式结算；settle=false 只停在清层态。
                    var settle = args.GetBool("settle", true);
                    if (!_game.DebugWinLevel(settle, out var defeated, out var error))
                        return J.Stringify(new JsonObject { ["ok"] = false, ["error"] = error });
                    var result = new JsonObject
                    {
                        ["ok"] = true,
                        ["settle"] = settle,
                        ["defeated"] = defeated,
                        ["screen"] = _game.Screen.ToString().ToLowerInvariant(),
                        ["chapter"] = session.ChapterId,
                        ["level"] = session.LevelId,
                        ["status"] = session.Run.Status.ToString().ToLowerInvariant(),
                        ["hp"] = DisplayValue(session.Run.Player.Hp),
                        ["portal"] = session.Run.Portal.HasValue ? (object)CellJson(session.Run.Portal.Value) : null
                    };
                    if (_game.CurrentHubResult.HasValue)
                    {
                        var hub = _game.CurrentHubResult.Value;
                        result["hubResult"] = new JsonObject
                        {
                            ["titleKey"] = hub.TitleKey,
                            ["title"] = _game.Localization.T(hub.TitleKey),
                            ["levelReached"] = hub.LevelReached,
                            ["kills"] = hub.Kills,
                            ["runGold"] = hub.RunGold
                        };
                    }
                    return J.Stringify(result);
                }

                case "restart":
                    _game.StartRun(session.Seed + 1);
                    return J.Stringify(new JsonObject { ["ok"] = true, ["seed"] = _game.Session.Seed });

                case "equip":
                {
                    var segment = args.GetInt("segment", 0);
                    var equipmentId = args.GetString("id");
                    // 校验与加成重算都交给 Model 的 EquipmentService，调试层不复制规则。
                    var ok = Rougelike.Model.EquipmentService.Equip(session.Run.Player, segment, equipmentId, _game.Content.Equipment);
                    return J.Stringify(new JsonObject
                    {
                        ["ok"] = ok,
                        ["attack"] = DisplayValue(session.Run.Player.EffectiveAttack),
                        ["defense"] = DisplayValue(session.Run.Player.EffectiveDefense)
                    });
                }
                case "shop":
                {
                    var shop = session.Shop.ToJson();
                    shop["gold"] = session.Stats.RunGold;
                    return J.Stringify(new JsonObject { ["ok"] = true, ["shop"] = shop });
                }

                case "buy":
                {
                    // 购买走 CombatSession.TryBuy，与界面按键是同一条正式代码路径。
                    var ok = session.TryBuy(args.GetString("id"), out var error);
                    return J.Stringify(new JsonObject
                    {
                        ["ok"] = ok,
                        ["error"] = error,
                        ["gold"] = session.Stats.RunGold,
                        ["hp"] = DisplayValue(session.Run.Player.Hp)
                    });
                }

                case "buy_offer":
                {
                    // 无鼠标验收：index 或 id 都可以，购买与商店行共用 GameBootstrap.BuyOffer。
                    var index = args.GetInt("index", -1);
                    var id = args.GetString("id");
                    if (index < 0 && !string.IsNullOrEmpty(id))
                    {
                        for (var i = 0; i < session.Shop.Offers.Count; i++)
                        {
                            if (string.Equals(session.Shop.Offers[i].Id, id, StringComparison.Ordinal))
                            {
                                index = i;
                                break;
                            }
                        }
                    }
                    var ok = _game.BuyOffer(index, out var errorKey);
                    var offer = index >= 0 && index < session.Shop.Offers.Count
                        ? session.Shop.Offers[index]
                        : null;
                    return J.Stringify(new JsonObject
                    {
                        ["ok"] = ok,
                        ["error"] = errorKey,
                        ["message"] = string.IsNullOrEmpty(errorKey) ? null : _game.Localization.T(errorKey),
                        ["index"] = index,
                        ["offer"] = offer?.Id,
                        ["price"] = offer?.Price ?? 0,
                        ["heal"] = offer?.Heal ?? 0,
                        ["gold"] = session.Stats.RunGold,
                        ["hp"] = DisplayValue(session.Run.Player.Hp),
                        ["maxHp"] = DisplayValue(session.Run.Player.MaxHp)
                    });
                }

                case "upgrade":
                {
                    var def = _game.Content.Progression.Find(args.GetString("id"));
                    if (def == null)
                        return J.Stringify(new JsonObject { ["ok"] = false, ["error"] = "unknown upgrade" });
                    var ok = _game.Meta.TryBuy(def, out var error);
                    if (ok) _game.SaveProfile();
                    return J.Stringify(new JsonObject
                    {
                        ["ok"] = ok,
                        ["error"] = error,
                        ["level"] = _game.Meta.LevelOf(def.Id),
                        ["metaGold"] = _game.Meta.MetaGold
                    });
                }

                case "unlock":
                {
                    var id = args.GetString("id") ?? string.Empty;
                    if (!_game.Content.Progression.UnlockPrices.TryGetValue(id, out var price))
                        return J.Stringify(new JsonObject { ["ok"] = false, ["error"] = $"no unlock price for '{id}'" });
                    if (!_game.Meta.SpendGold(price))
                        return J.Stringify(new JsonObject { ["ok"] = false, ["error"] = $"need {price}, have {_game.Meta.MetaGold}" });
                    _game.Meta.UnlockWeapon(id);
                    _game.SaveProfile();
                    return J.Stringify(new JsonObject { ["ok"] = true, ["metaGold"] = _game.Meta.MetaGold });
                }
                case "profile":
                    return J.Stringify(new JsonObject { ["ok"] = true, ["profile"] = _game.Profile });

                default:
                    return J.Stringify(new JsonObject { ["ok"] = false, ["error"] = $"unknown action '{action}'" });
            }
        }

        /// <summary>
        /// 离屏渲染：临时挂 RenderTexture 截一帧再恢复相机原状，
        /// 尺寸做 16..4096 的上下限保护，避免恶意/误传值撑爆显存。
        /// </summary>
        public byte[] CapturePng(int width, int height)
        {
            var camera = _game.ViewCamera != null ? _game.ViewCamera : Camera.main;
            if (camera == null) return null;

            width = Mathf.Clamp(width, 16, 4096);
            height = Mathf.Clamp(height, 16, 4096);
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
                if (rt != null) UnityEngine.Object.Destroy(rt);
                if (tex != null) UnityEngine.Object.Destroy(tex);
            }
        }

        /// <summary>
        /// 组装完整状态：先给会话/关卡标识，再依次补蛇、拾取物、传送门、武器、
        /// 身体节、敌人与敌弹，最后附本局统计与档案。会话未就绪时返回 not_ready。
        /// </summary>
        private JsonObject BuildState()
        {
            var state = new JsonObject
            {
                ["pid"] = System.Diagnostics.Process.GetCurrentProcess().Id,
                ["screen"] = _game.Screen.ToString().ToLowerInvariant(),
                ["seed"] = _game.Session?.Seed ?? 0,
                ["chapter"] = _game.Session?.ChapterId,
                ["level"] = _game.Session?.LevelId,
                // run 存档摘要与屏幕状态无关：重启后停在 Hub/自动开局也能看到上次留下什么。
                ["hasRunSave"] = _game.HasRunSave,
                ["runSave"] = _game.DescribeRunSave(),
                // 设置与屏幕状态无关：Hub 打开面板、或重启后还没进关，都能直接读到。
                ["settings"] = new JsonObject
                {
                    ["volume"] = _game.MasterVolume,
                    ["muted"] = _game.Muted
                },
                // 开局武器选择与屏幕状态无关：重启后从 profile 恢复，供持久化验收直接读取。
                ["selectedWeapon"] = _game.SelectedWeaponId,
                // 实际使用的存档根目录；测试模式是隔离目录，方便外部确认没有碰到玩家存档。
                ["savesRoot"] = _game.SavesRoot
            };

            var run = _game.Session?.Run;
            if (run == null)
            {
                state["status"] = "not_ready";
                if (!string.IsNullOrEmpty(_game.StartupError)) state["error"] = _game.StartupError;
                return state;
            }

            state["status"] = run.Status.ToString().ToLowerInvariant();

            // 回 Hub 后 Session 仍保留 B5 的结束状态；这里单独暴露结算块，便于验收“显示通关”。
            if (_game.Screen == GameScreen.Hub)
            {
                if (_game.CurrentHubResult.HasValue)
                {
                    var hub = _game.CurrentHubResult.Value;
                    state["hubResult"] = new JsonObject
                    {
                        ["titleKey"] = hub.TitleKey,
                        ["title"] = _game.Localization.T(hub.TitleKey),
                        ["levelReached"] = hub.LevelReached,
                        ["kills"] = hub.Kills,
                        ["runGold"] = hub.RunGold
                    };
                }
                else
                {
                    state["hubResult"] = null;
                }
            }

            state["turn"] = run.Turn;
            state["hp"] = DisplayValue(run.Player.Hp);
            state["maxHp"] = DisplayValue(run.Player.MaxHp);
            state["head"] = CellJson(run.Player.Position);
            state["facing"] = run.Player.Facing.ToString().ToLowerInvariant();
state["actionsLeft"] = run.ActionsLeft;
            state["extraActionTurns"] = run.ExtraActionTurns;
            var pickups = new JsonArray();
            foreach (var pickup in run.Pickups)
                pickups.Add(new JsonObject { ["id"] = pickup.ItemId, ["cell"] = CellJson(pickup.Position) });
            state["pickups"] = pickups;

state["portal"] = run.Portal.HasValue ? (object)CellJson(run.Portal.Value) : null;
            state["portalEntered"] = run.PortalEntered;

            state["weapon"] = run.PlayerWeapon?.Def.Id;
            state["weaponCooldown"] = run.PlayerWeapon?.CooldownRemaining ?? 0;

            var body = new JsonArray();
            if (run.Player.Body != null)
                foreach (var segment in run.Player.Body.Segments)
                    body.Add(new JsonObject
                    {
                        ["cell"] = CellJson(segment.Position),
                        ["hp"] = DisplayValue(segment.Hp),
                        ["maxHp"] = DisplayValue(segment.MaxHp),
                        ["facing"] = segment.Facing.ToString().ToLowerInvariant(),
                        ["equipment"] = segment.EquipmentId
                    });
            state["body"] = body;

            var enemies = new JsonArray();
            foreach (var enemy in run.Enemies)
            {
                if (!enemy.IsAlive) continue;
                enemies.Add(new JsonObject
                {
                    ["id"] = enemy.Id,
                    ["cell"] = CellJson(enemy.Position),
                    ["hp"] = DisplayValue(enemy.Hp),
                    ["maxHp"] = DisplayValue(enemy.MaxHp),
                    ["intent"] = enemy.Intent.ToString().ToLowerInvariant(),
                    ["charge"] = enemy.ChargeRemaining,
                    ["telegraph"] = enemy.TelegraphDirection?.ToString().ToLowerInvariant()
                });
            }
            state["enemies"] = enemies;

            var bullets = new JsonArray();
            foreach (var bullet in run.EnemyBullets)
                bullets.Add(new JsonObject
                {
                    ["cell"] = CellJson(bullet.Position),
                    ["damage"] = bullet.Damage,
                    ["range"] = bullet.Range
                });
            state["bullets"] = bullets;

            state["stats"] = _game.Session.Stats.ToJson();
            state["profile"] = _game.Profile;
            return state;
        }

        /// <summary>把格子序列化成 [x, y]，供所有 cell 字段复用。</summary>
        private static JsonArray CellJson(Cell cell) => new JsonArray { cell.X, cell.Y };

        /// <summary>调试 JSON 的数值显示：保留 1 位小数（与 HUD 的 0.# 一致）；整数写成 25，小数写成 52.5。</summary>
        private static double DisplayValue(float value)
            => Math.Round(value, 1, MidpointRounding.AwayFromZero);
    }
#endif
}

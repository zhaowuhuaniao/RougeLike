# 分层与依赖方向

`AGENTS.md` 说「逻辑和画面分家」，这里是具体怎么分的。

## 三层，依赖只能朝里

```
Screens/  ──读状态──▶  Model/
   │                      ▲
   │                      │
   └──调服务──▶ Game/ ────┘（组合根接线）
                  │
                  └──▶ Shared/GameCore/（存档、i18n、音频、对话、成就、平台）
```

| 层 | 位置 | 允许引用 | 禁止引用 |
|---|---|---|---|
| Model | `Project01/Assets/Model/` | 只有 .NET BCL | **UnityEngine 全系**（asmdef 强制）、GameCore、Screens |
| Screens | `Project01/Assets/Screens/` | Model、GameCore、UnityEngine | 不许写规则；不许直接读 JSON 做判定 |
| Game | `Project01/Assets/Game/` | 全部 | 不含玩法规则，只做装配 |
| GameCore | `Shared/GameCore/` | UnityEngine、Model（只用它的解析工具） | 不许引用 Screens、Game |

`Model/GameModel.asmdef` 里 `"noEngineReferences": true`，所以「Model 引用 UnityEngine」不是靠人盯，是**编译期直接报错**。

## 同一份 Model，两个运行宿主

`Model/` 的 `.cs` 被两处编译：

1. Unity 通过 asmdef 编译（游戏运行时）；
2. `tools/ModelHarness/ModelHarness.csproj` 用 `<Compile Include>` 链接同一批文件，供 `run-game --check` / `--simulate` 使用。

因此 `--check` 与 `--simulate` **不需要启动 Unity**，秒级完成；而且检查的是真代码，不是重写一遍的公式。

代价：Model 里不能用 Unity 的 `JsonUtility`、不能用 `Application.persistentDataPath`、不能用 `Debug.Log`。JSON 自己解析（`Model/Json/MiniJson.cs`），路径由调用方传入。

## 数据流

```
Content/data/levels.json   ─┐
Content/data/actors.json   ─┼─▶ ContentLoader（Model 层，纯解析）
Content/data/weapons.json  ─┤        │
Content/data/tuning.json   ─┤        ├─▶ ContentValidator ──▶ --check 的退出码
Content/i18n/ui.csv        ─┤        └─▶ GameBootstrap ──▶ TurnEngine ──▶ HudView
Content/keys/asset_keys.json┘
```

界面文字永远走 key：`Loc["ui.hud.hp"]`，不出现裸字符串。`--check` 会验证「用到的 key 都在 csv 里」且「中英两列都非空」。

**发行包的内容从哪来：** 源目录只有一个，就是仓库根的 `Content/`。`tools/package-win.ps1` 在构建前把它同步到 `Project01/Assets/StreamingAssets/Content/`（生成物，已 gitignore）。编辑器与批处理直接读仓库根，所以调数值永远只改一个地方。

## 战斗：五阶段回合

`Model/Levels/TurnEngine.cs` 负责编排，阶段顺序固定（口径详见 AGENTS.md「回合五阶段」）：

```
开始（状态/buff、行动点重置）
  → 玩家阶段（移动/撞击/拾取 → 玩家武器开火 → 玩家子弹推进）
  → 怪物阶段（决策/蓄力/移动/出手，伤害即时结算）
  → 环境阶段（敌弹推进、陷阱/毒雾/增援）
  → 结算与回合结束（死亡/清层/金币 → 冷却 → 回血 → 回合 +1 → 下一回合开始）
```

这条顺序不能反：它决定同归于尽时算谁赢，也决定 `--simulate` 每局可复现。

| 文件 | 职责 |
|---|---|
| `Model/AI/*` | 行为树、索敌、技能/谓词注册 |
| `Model/Actors/*` | `Actor` / `Segment` / `SnakeBody` / `RunCarry` |
| `Model/Levels/TurnEngine.cs` | 五阶段编排、回合快照、结局 |
| `Model/Levels/PlayerPhase.cs` | 玩家动作 + 玩家武器/子弹 |
| `Model/Levels/EnvironmentPhase.cs` | 怪物阶段 + 环境阶段 |
| `Model/Levels/LevelBuilder.cs` / `LevelTable.cs` | 关卡数据 → `RunState` |
| `Model/Runs/RunState.cs` | 一局的状态（板、玩家、敌人、掉落、事件统计） |
| `Model/Units/UnitDatabase.cs` | `units.json` 的读取与校验 |
| `Model/Content/ContentBundle.cs` / `ContentValidator.cs` | 内容加载与内容校验 |

**视图层的对象池**在 `Screens/HudView.cs`：敌人视图按需扩容、只隐藏不销毁，`ActiveEnemyViews` / `PooledEnemyViews` 可在自检里读到，用来证明池子真的在复用。

## 存档

- 存档结构定义在 `Model/Save/SaveState.cs`（纯数据，可序列化）。
- 真正读写文件的是 `Shared/GameCore/Save/SaveStore.cs`，路径由调用方注入。
- 测试模式注入的是临时目录，**物理上不可能**碰到玩家存档。

## 调试接口

`Project01/Assets/Game/Debug/DebugServer.cs`，文件整体包在 `#if UNITY_EDITOR || DEVELOPMENT_BUILD`，
发行构建里这段代码不参与编译（不是运行时判断不启动）。

只监听 `127.0.0.1`，默认端口 8787，可用环境变量 `PROJECT01_DEBUG_PORT` 改：

| 端点 | 用途 |
|---|---|
| `GET /state` | 当前局面。带 `runId`（含进程号），用来确认连的是新进程 |
| `GET /screenshot?path=x.png` | 离屏存图 |
| `POST /action?name=descend` | 执行登记过的调试动作 |
| `POST /shutdown` | 退出 |

相机渲染只能在主线程做，所以请求线程把活儿丢进队列、等主线程 `Update` 处理，超时就报错而不是挂死。

唯一允许的操作通道是 `tools/probe.cmd`，它代替截屏、点窗口、发按键那套做法。

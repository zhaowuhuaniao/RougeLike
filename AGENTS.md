# Rougelike（回合制肉鸽贪吃蛇）

一句话：一款俯视角 2D 回合制肉鸽贪吃蛇——蛇在网格迷宫里按行动点走格，捡道具回血/加行动/长身体；撞墙只是原地不动（不扣行动点、不推进回合），蛇头与身体节允许重叠、撞自己不会死；每局地图与道具随机生成，一局一局往深里爬。

## 目录地图

| 目录 | 用途 |
|---|---|
| `Assets/Model/` | 纯 C# 规则层：网格、蛇、回合、生成、经济。禁止引用 `UnityEngine`（asmdef 设 `noEngineReferences`，引用即编译失败）。 |
| `Assets/Screens/` | 表现层：只读 `Model` 状态负责画和收输入，不改规则。 |
| `Assets/Game/` | 组合根：装配 Model、Screens 与共享层；场景里唯一的入口。 |
| `Assets/Scenes/` | 场景资源（`Game.unity` 为主场景，`SampleScene.unity` 为模板残留）。 |
| `Assets/Settings/` | URP、Input System 等工程级资源。 |
| `Packages/com.rougelike.core/` | 自研共享层（UPM 本地包）：存档、多语言、音频、对话、成就/云存档、调试接口、平台接口。游戏代码只调用它，不在游戏里复制一份。 |
| `Content/data/` | 所有数值 JSON 与 `Content/data/tuning/` 下的 7 张数值 CSV。改数值只改这里（见「数值总表」）。 |
| `Content/i18n/ui.csv` | 所有界面文案，中英两列；代码里不写死文案。 |
| `Content/keys.json` | 音效/特效/贴图等资源 key 的集中登记。 |
| `Documents/gdd/` | 设计真相与专题文档（GDD）；`concept.md` 是设计真相，说明书只放链接。 |
| `Documents/engineering/` | 工程侧：分层说明、验证记录、验收摘要、生成物（`palette.gpl`）。 |
| `tools/` | 稳定流程脚本（`run-game.ps1`、同步色板、打包、导出 Demo）与 `ModelHarness/` 控制台工程。 |
| `Library/`、`Logs/`、`UserSettings/` | Unity 生成或本机状态，已 gitignore。 |

## 硬约定

1. **逻辑与画面分家**：`Model` 不引用任何渲染/引擎 API；`Screens` 只读 `Model`。`Model` 必须能脱离 Unity 在命令行跑（`tools/ModelHarness` 直接编译同一批源文件）。
2. **内容全是数据**：数值只写在 `Content/data/*.json`；界面文字只写在 `Content/i18n/ui.csv`（中英齐全）；资源 key 只登记在 `Content/keys.json`。代码里出现写死的文案、数值、资源路径即视为 bug。
3. **平台差异关在接口后面**：Steam / 手机 / 主机的差异只出现在 `com.rougelike.core` 的平台接口实现里；玩法代码不写平台宏，不写 `UNITY_EDITOR` / `DEVELOPMENT_BUILD` 分支。
4. **调试工具不进发行版**：调试接口、调试面板、开发者菜单用编译开关包裹，发行构建必须剔除。
5. **接口代替鼠标**：自动化（Agent、CI、自检）只通过只监听 `127.0.0.1` 的调试接口读状态、执行动作、截图、退出。**禁止**用截屏、点窗口、发按键的方式操作游戏；接口不够就补接口。重启游戏后先确认连上的是新进程（比对 pid / 启动序号）。
6. **测试不打扰人**：测试模式的默认行为是静音、不显示窗口、不抢焦点、使用隔离的测试存档目录（`UserSettings/TestSaves/`；Unity 启动会清空项目 `Temp/`，所以测试存档不能放那里），绝不读写玩家的真实存档。这些是程序默认值，不靠每次加参数。
7. **约定要能落地**：一条前提被破坏会静默出错时，必须有一条无窗口检查能抓到它，不能只写在注释里。
8. **检查调用真实代码**：检查调用正式代码路径，不在检查里把公式重新推一遍。
9. **每条检查都反着验一次**：故意改坏 → 确认它报错 → 改回 → 确认通过。新检查写进 `Documents/engineering/verification.md`。
10. **修一个 bug = 修复 + 一条新的检查。**
11. **文件按功能拆**：一个文件超过约 400 行或需要翻页才能找到东西，就拆。需要手工登记源文件的工程，写脚本自动登记，不手改。
12. **共享层固定版本**：`Packages/com.rougelike.core` 以本地包形式引入并锁定；在游戏仓库里不顺手改共享层，改动先落在共享层自己的提交里。
13. **代码改动必须走子 agent，主程只做验收**：后续所有代码/数据/脚本改动由子 agent 执行；主 agent（主程）负责拆任务、写验收标准、审查 diff、跑验证、把关分层与耦合，不直接改实现代码。验收不通过时退回子 agent 并给出具体问题，而不是主程代改。

## 数值总表

`Content/data/tuning/` 下的 7 张 CSV 是可调数值的唯一编辑入口，JSON 仍是运行时数据。每张表都是 UTF-8 带 BOM、Excel 可直接打开的宽表，首列 `id`，一行一个数据项：

| 文件 | 列 |
|---|---|
| `characters.csv` | `id,nameKey,descKey,icon,hp,defense,move,bodyLength,segmentHp,startingWeapon` |
| `units.csv` | `id,nameKey,descKey,icon,hp,attack,weapon,size,moveSpeed,recovery,behavior` |
| `weapons.csv` | `id,nameKey,descKey,icon,kind,damage,cooldown,range,firePattern,bulletCount,bulletType,pierce,playerCellsPerTurn,canAttack,hitCount` |
| `items.csv` | `id,nameKey,descKey,icon,kind,amount,durationTurns` |
| `equipment.csv` | `id,nameKey,descKey,icon,attack,defense` |
| `global.csv` | `id,enemyHp,enemyAttack,enemyDefense,enemyMove,enemyGold,enemyChargeTurns,bossHp,bossAttack`（单行 `default`） |
| `progression.csv` | `id,type,nameKey,descKey,icon,cost,currency`（图鉴占位） |

`characters.csv` 当前只有一行 `default`，写 `game.json` 的 `combat.player*` / `bodyLength` / `segmentHp` 与 `character` 元数据；`global.csv` 写 `combat` 的 `enemy*` / `boss*`。`progression.csv` 由 `progression.json` 的 `unlockPrices` + `weapons.json` 推导，**暂不写回运行时**：`-Apply` 明确跳过，`progression.json` 保持原样。

### 空值语义

- `nameKey` 必须有值；`descKey` 可为空。
- `icon` / `descKey` 为空：保持 JSON 原值，`-Verify` 不比较；`icon` 有值时必须是相对仓库根的图片路径（如 `Content/art/apple.png`），文件不存在直接退出 1。
- `units.csv` 的 `hp` / `attack` 为空：不写覆盖字段，继承 `global.csv` 的小怪数值。
- 其余数值字段为空：视为“不修改”，不会写 0。

### 用法

```powershell
# 从 6 个运行时 JSON + progression 现有数据生成/覆盖 7 张 CSV
.\tools\tuning.ps1 -Export

# 改完 CSV 后写回 JSON，并自动跑 .\tools\run-game.ps1 --check
.\tools\tuning.ps1 -Apply

# 逐表逐行比较 CSV 与 JSON；不一致时打印
# MISMATCH 文件名/id/列: csv=... json=... 并退出 1
.\tools\tuning.ps1 -Verify
```

不带参数等价于 `-Verify`。`run-game.ps1 --check` 会先跑 `tuning.ps1 -Verify`，所以手改 JSON 表内数值会被直接抓出来（`--check` 退出 1，不再编译/跑内容检查）。

### 编辑流程

1. 改 `Content/data/tuning/*.csv`（Excel 或文本编辑器均可）。
2. `.\tools\tuning.ps1 -Apply`，它会写回 `game.json / units.json / weapons.json / items.json / equipment.json` 并跑 `--check`；`progression.csv` 跳过。
3. 数值跑 `.\tools\run-game.ps1 --check`；看行为跑 `--simulate`（或 `--play`）。

**禁止直接手改 JSON 表内数值字段**：只改 CSV，再 `-Apply`。新增/删除实体，或改 `nameKey / descKey / icon / behavior / kind / firePattern / bulletType / stat` 等非数值结构字段时，仍直接改 JSON，然后运行 `-Export` 把新行补进 CSV。

### 不在表里的字段

- `game.json`：`locale`、`board.*`（棋盘与生成参数）。
- `units.json`：无（`weapon`、`behavior`、`nameKey` 等都已进表）。
- `weapons.json`：`speed`（子弹表现速度）、`spreadAngle`、`radialStartAngle`、`radialArc`、`chainCount`、`chainRadius`；**结构字段** `onHitEffects` / `triggers` 也不在表里（`canAttack` / `hitCount` 已进表）。
- `items.json`：无（`kind` 已进表）。
- `equipment.json`：无。
- `progression.json`：`upgrades`（局外升级）与 `stat`；图鉴迁移前由 `progression.csv` 占位，不参与读写。
- `levels.json`、`chapters.json`、`behaviors.json`、`palette.json` 整份都不是数值总表，保持原样。

## 回合五阶段（2026-12-05 统一）

所有规则与文档按这五段对齐；旧「玩家阶段 → 环境阶段」两段式作废。

| 阶段 | 执行者 | 内容 | 注意 |
|---|---|---|---|
| 1 开始阶段 | 回合引擎 | 状态/buff 计时、行动点重置、回合开始触发（持续伤害/治疗、增援、机关） | **行动点重置在这里**，不放在回合结束 |
| 2 玩家阶段 | 玩家 | 每点行动点执行一次移动/撞击/拾取，即时结算；耗尽后玩家武器自动开火、玩家子弹推进 | 不是「回合结束自动开火」；子弹 10 格/回合 |
| 3 怪物阶段 | 敌人 | 逐个决策、蓄力/移动/出手，伤害即时结算 | 不处理敌弹；移动进范围当回合不蓄力；出手后进后摇 |
| 4 环境阶段 | 环境 | 敌弹推进，以及陷阱/毒雾/增援（当前版本只有敌弹） | 敌弹 1 格/回合 |
| 5 结算与回合结束 | 回合引擎 | 死亡/清层/传送门/金币 → 武器冷却 -1 → 回合 +1 → 下一回合开始 | 下一回合的「开始阶段」再做行动点重置 |

配套细则（完整版见 `Documents/gdd/concept.md`「回合五阶段」与 `combat-bullets.md` §1–§3）：

- 敌人蓄力 1 个环境阶段：E0 起手 → E1 出手，**没有 E2**；预警箭头贴头顶/方格中。
- 敌人移动进范围当回合不蓄力，下一回合站定才蓄力；出手后进入后摇，不再「立刻续蓄力」。
- 后摇：近战 2、远程 1、Boss 3 个环境阶段；期间不移动、不蓄力、清空预警、可被打。
- 小怪移速 0.5 格/回合（每两回合 1 格），Boss 1 格/回合。
- 玩家子弹 10 格/回合，敌方子弹 1 格/回合；玩家武器在玩家阶段结束、怪物阶段之前自动开火。
- 战斗事件（`Attack` / `Hit` / `Death` / `ShotFired`）驱动表现层，Model 不感知动画时长。

## 跨关携带（完整角色状态）

进入下一关时由纯 Model 的 `Assets/Model/Actors/RunCarry.cs` 拍完整快照，`LevelBuilder.Create(..., RunCarry)` 逐项重建：

| 字段 | 说明 |
|---|---|
| `MaxHp` / `Hp` | 蛇头最大与当前 HP（float） |
| `BodyLength` / `SegmentHp` / `SegmentMaxHp` / `Equipment` | 身体节数量、每节当前/最大 HP 与装备 |
| `WeaponId` | 当前武器 id |
| `RunGold` | 局内累计金币 |
| `ExtraActionTurns` | 香蕉剩余回合 |
| `ItemCounts` | 永久道具 id → 数量（当前仅攻击道具；按 id 稳定排序，只读公开） |

- 下一关**不再把身体节回满**，也不清空金币/香蕉/道具；`LevelBuilder.Create` 按快照重建全部字段。
- 首关 `_carry == null` 用关卡配置；`CombatSession.TryAdvance` 与 `CombatSimulator` 都用 `RunCarry.Capture(RunState)`。
- 攻击道具（`effects` 里的 `stat=attack`，旧 `kind=attack` 会自动合成）拾取时 `Player.Attack += amount`，同时累计 `RunState.ItemAttackBonus`；新关卡按 `ItemCounts` 用 `RecomputeItemBonus` 重算并加回 `Player.Attack`。
- 回血/额外行动/长身体是**即时消耗品**：生效后不写入 `ItemCounts`；只有永久攻击道具进入库存并跨关携带。

## 效果系统（数据驱动，2026-12-06）

`Assets/Model/Effects/` 用数据驱动效果替代 `PlayerPhase.ApplyItem` 的 `switch (ItemKind)`。旧四种道具的 JSON 已改成显式 `effects`；没有 `effects` 的旧 JSON 仍按 `kind` 合成等价效果，行为不变。

| 文件 | 职责 |
|---|---|
| `EffectTrigger.cs` / `EffectTarget.cs` | 触发时机与作用对象枚举 |
| `EffectDef.cs` | 效果定义（Id/Type/Trigger/Target/Order/ChancePercent/Amount/Stat/StatusId/ItemId/DurationTurns/Params）；`Type` 必填，`ChancePercent` 默认 100，`Order` 默认 0 |
| `EffectContext.cs` | 一次结算的上下文：RunState/Source/Target/Cell/Item/Weapon/Turn/Random/HitIndex，以及可选的只读 `Emit` 事件出口 |
| `IEffectHandler.cs` / `EffectRegistry.cs` | Handler 接口与注册表；内置 Handler 在静态构造里显式注册，不用反射 |
| `EffectService.cs` | `Trigger(trigger, effects, context)` 与 `ApplyAll(effects, context)`；按 `Order` 升序稳定执行，同 Order 保持列表顺序；概率只读 `context.Random`，0/100 边界不消耗随机数 |
| `Handlers/` | `DamageEffectHandler` / `HealEffectHandler` / `GrantActionEffectHandler` / `GrowBodyEffectHandler` / `StatEffectHandler` 五个内置 Handler |
| `Assets/Model/Items/ItemService.cs` | `Acquire(RunState, itemId, count)`：AutoUse 立即执行 OnPickup+OnUse，Passive 只登记永久攻击道具并执行 OnPickup |

- 未注册的 `Type` 会在 `EffectRegistry.Get` 抛 `EffectException`；`ItemDatabase.Load` / `WeaponDatabase.Load` 在内容加载阶段就检查，`--check` 直接报错，不会运行到拾取/命中时才静默失效。
- `stat` 当前支持 `attack`：加 `Player.Attack` 并同步 `RunState.ItemAttackBonus`；其余 CharacterStat 没有可写的玩家字段，明确抛异常而不是改错地方。
- `ItemUseMode.Inventory` 只是占位；背包未实现，`Acquire` 会返回失败，掉落物留在地上。
- 旧 `kind` → effects 映射：`heal` → `heal`（OnUse）、`extraAction` → `grant-action`（OnUse，DurationTurns）、`grow` → `grow-body`（OnUse）、`attack` → `stat/attack`（OnPickup，UseMode=Passive）。
- `RecomputeItemBonus` 改为按 `ItemDef.PermanentAttackBonus`（effects 里的 stat/attack）重算，`kind` 不再参与跨关攻击加成。

## 武器攻击管线与触发器（2026-12-06）

`Assets/Model/Weapons/WeaponService.cs` 把「一次攻击」收口成通用原语：一次 `Attack` + 每段命中一条 `Hit`，击杀补 `Death`。旧近战的默认伤害、行动点、回合与事件顺序不变。

| 数据字段（`weapons.json`） | 含义 |
|---|---|
| `canAttack`（默认 true） | false 时禁止普通攻击：撞敌人按撞墙处理（转向、不移动、不扣行动点、不推进回合、无伤害/事件），远程也不会自动开火。 |
| `hitCount`（默认 1） | 一次攻击的伤害判定次数，必须 >= 1；每段使用独立的确定性随机子流。 |
| `onHitEffects`（默认空） | 每段命中执行；非空时不再叠加默认伤害。省略 `target` 时默认命中本次目标。 |
| `triggers`（默认空） | `{ "on": "move", "every": 2, "effects": [...] }`；成功移动后按步数触发。 |

- 默认伤害：`OnHitEffects` 为空时每段走 `Actor.DamageAgainst`；`wp_sword` 没有这些字段，行为/事件完全不变。
- `DamageEffectHandler` 造成真实伤害后通过 `EffectContext.Emit` 发 `Hit`；死亡统一由 `WeaponService` / 移动触发器补 `Death`，同一个敌人一次攻击只补一次。
- 随机：每段命中用 `hash(run.Seed, attacker.Id, turn, hitIndex, "weapon")` 派生 `RandomSource`；移动触发用 `hash(run.Seed, actor.Id, turn, MoveSteps, "move:<triggerIndex>")`，不用 `System.Random`。
- `WeaponState.MoveSteps` 是「成功移动计数」：每次真实改变位置 +1（撞墙/撞敌人不计），多个触发器只加一次；`WeaponState` 每关由 `LevelBuilder` 重建，所以跨关不保留。
- `EffectTrigger.OnMove` 已加入枚举；触发器里每条 effect 的 `Trigger` 由容器覆写为 `On`，JSON 不必重复写。
- 两把测试武器（`wp_double_strike` / `wp_step_bolt`）只用于自检，不加入初始武器、不进模拟、无武器选择 UI：`wp_double_strike` = 近战 2 伤 × 2 段、每段 50%；`wp_step_bolt` = 近战、禁止普通攻击、每成功移动 2 步对随机敌人造成 3 伤。

## 验证命令

```powershell
# 数据/文案/key 校验：引用是否都能解析、csv 中英是否齐全、key 是否有定义
.\tools\run-game.ps1 --check

# 无窗口自检：规则 / 存档 / i18n / JSON / 纯逻辑约束（失败退出码非 0）
.\tools\run-game.ps1 --selftest

# 只跑 Model，无窗口、静音，输出数值报告
.\tools\run-game.ps1 --simulate --runs 200

# 离屏打开一个画面并存图；交互画面要模拟输入真点一次按钮，点不动输出 FAIL
.\tools\run-game.ps1 --shot board out\board.png

# 跑一遍最小可玩流程（Model 层，无渲染）
.\tools\run-game.ps1 --play --turns 60

# 反向用例：复制内容到系统临时目录，逐条改坏并断言 --validate 报错（跑完必清理）
.\tools\test-checks.cmd

# 把 Content/data/palette.json 同步成美术能用的调色板（生成 Documents/engineering/palette.gpl）
.\tools\sync-palette.ps1

# 打包前内容准备：先跑 --check，再把 Content/ 镜像到 StreamingAssets（构建用）
.\tools\pack.ps1

# 导出 Demo：只裁剪副本到 out/demo-source，不动源码
.\tools\export-demo.ps1
```

验证结果与「改坏→报错→改回」的记录在 `Documents/engineering/verification.md`。

存档：死亡时把 `bestScore / bestLevel / runs / deaths / lastSeed` 写进 `profile` 槽位（`GameBootstrap.RecordRunEnd`）；每关开始/主动退出把继续游戏所需状态写进独立的 `run` 槽位（`RunSave`）。测试模式落在 `UserSettings/TestSaves/`（项目 `Temp/` 会被 Unity 启动清空），不会碰玩家存档。

`--check` / `--simulate` / `--play` 走 `dotnet` 控制台（秒级，不需要 Unity）；`--shot` 走 Unity batchmode 离屏渲染。

## 调试接口（只在编辑器与调试构建里编译）

游戏启动后在 `127.0.0.1:8787`（占用则 8788…8836，可用环境变量 `PROJECT01_DEBUG_PORT` 指定）起一个只监听本机的 HTTP 服务，自动化只能通过它操作游戏：

| 方法 | 路径 | 用途 |
|---|---|---|
| GET | `/state` | 当前状态（回合、蛇、食物、陷阱、层数、种子、pid） |
| POST | `/action` | `{"action":"move","args":{"dir":"down"}}`，另有 `restart`、`advance`、`shop`、`buy`、`buy_offer`、`upgrade`、`unlock`、`equip`、`goto_level`、`win_level`（后两者仅开发/测试） |
| GET | `/shot?width=960&height=720` | 当前画面 PNG（主线程离屏渲染） |
| POST | `/quit` | 退出进程 |
| GET | `/pid` | 进程号，重启后用它确认连的是新进程 |

启动游戏供外部驱动：`Unity.exe -projectPath . -executeMethod Rougelike.EditorTools.PlaySession.Start`，日志里 `[Bootstrap] ... debug=http://127.0.0.1:8787/` 给出实际地址。发行构建里 `#if UNITY_EDITOR || DEVELOPMENT_BUILD` 会把整套接口编译掉。

## 拍板记录

### 已确认

- 2026-12-05 游戏：回合制肉鸽贪吃蛇（俯视 2D 网格）。
- 2026-12-05 引擎与语言：Unity 6.3 LTS（6000.3.30f1）+ C#。
- 2026-12-05 目标平台：Windows PC。
- 2026-12-05 在现有 `Rougelike` 工程上改建，不新建工程。
- 2026-12-05 共享层采用**本地 UPM 包** `Packages/com.rougelike.core`，不用 git 子模块（避免与 `Library`、包缓存互相干扰）。
- 2026-12-05 回合流程统一为**五阶段**：开始 → 玩家 → 怪物 → 环境 → 结算与回合结束（见上表）。
- 2026-12-06 移动与碰撞：**撞墙 = 原地不动**（不扣行动点、不推进回合，见 `TurnEngine.TryPlayerAction`）；**蛇头与身体节允许重叠**，撞自己不会死。原「撞墙/撞自己即死」是贪吃蛇原型遗留写法，已作废。
- 2026-12-06 朝向与补位：玩家按下方向就先转蛇头朝向（**撞墙/攻击也转向**）；身体节死亡被移除时**当次立即补位**（以移除前旧位置数组为基准，掉落仍记原格子），不等下一次移动。

### 建议（待试玩确认）

- 棋盘 16×12 格，一屏放下，无摄像机跟随。
- 美术先用纯色块占位，后续再换 `.aseprite` 源文件由脚本导入。
- 存档单档位 JSON，带版本号与迁移钩子。
- 肉鸽深度先做「每层随机生成房间 + 局内三选一道具」，暂不做元进度。

### 待决定

- 肉鸽元素的具体形态（房间生成算法、遗物池、诅咒）。
- 音频资源与音乐方案。
- 是否接入 Steam 成就/云存档（接口先留，实现待定）。
- 存档是「单局」还是「跨局元进度」。

## Git 节奏

每完成一块砖（一个阶段）提交一次，提交信息以 `brick-N:` 开头，例如 `brick-3: Model/Screens 分家，最小可玩场景`。每个提交都必须处于可编译状态；`--check` 未通过不提交。

## 七块砖进度

| # | 砖 | 状态 |
|---|---|---|
| 1 | 说明书（本文件 + `CLAUDE.md` + `Documents/gdd/concept.md`） | 完成 |
| 2 | 自研共享层 `Packages/com.rougelike.core` | 完成 |
| 3 | 逻辑/画面分家 + 最小可玩场景 | 完成 |
| 4 | 内容全是数据 | 完成 |
| 5 | 自带体检 `run-game` | 完成 |
| 6 | 本地调试接口 + 测试模式默认值 | 完成 |
| 7 | `tools/` 稳定流程脚本 | 完成 |
| 8 | 命名对齐文档（Game / ModelHarness / 8787） | 完成 |
| 9 | 存档接线 + `--selftest`（15 条） | 完成 |
| 10 | 新内核骨架：`Actor / RunState / TurnEngine`（战斗 5 检查，自检 20 条） | 完成 |
| 11 | 敌人 BFS 寻路 + 多敌人（寻路 2 + 战斗 2 检查，自检 24 条） | 完成 |
| 12 | 蛇身模型：跟随/重叠/独立血量/补位/回血（5 条检查，自检 29 条） | 完成 |
| 13 | 武器与子弹：武器表、冷却、侧向发射、穿透、撞墙（6 条检查，自检 35 条） | 完成 |
| 14 | 敌人两回合蓄力 + 意图 + 敌弹（身体挡弹，自检 39 条） | 完成 |
| 15 | 章节 A→B + 10 张地图 + 关卡表校验（自检 44 条） | 完成 |
| 16 | RunStats/结算/局内金币/局外成长与存档 v3 数据层（自检 48 条） | 完成 |
| 17 | 新内核接场景：CombatView/CombatHud/CombatSession，HUD 与调试状态（自检 48 条） | 完成 |
| 18 | `--simulate/--play` 切到新内核，删除旧吃豆蛇原型（自检 42 条） | 完成 |
| 19 | 局内商店 + 金币掉落 + 局外加成 + 调试动作 shop/buy/upgrade/unlock（自检 46 条） | 完成 |
| 20 | 商店/局外覆盖层 + `--shot shop|meta`（37 个文案 key） | 完成 |
| 21 | 数值占位调整（26 血/10 血 2 攻/2 金）+ 验收摘要与全量验收 | 完成 |
| 22 | 三种弹型（projectile/laser/chain）+ spread/radial 发射（自检 50 条） | 完成 |
| 23 | 结局流程：B5 清空显示 ending.b + 结算，Enter 开新局（41 个文案 key） | 完成 |
| 24 | 装备表/装备槽/被动加成/节死亡掉落数据（自检 53 条） | 完成 |
| 25 | 玩家子弹 10 格/回合 + 装备拾取/掉落落地（自检 56 条） | 完成 |
| 26 | 美术接入（四向蛇头/身体/背景）+ 苹果回血/香蕉二动与行动点（自检 61 条） | 完成 |
| 27 | 简易动画：移动补间 0.16s、攻击闪白/头缩放、进关黑场淡入淡出 | 完成 |
| 28 | 清层后在远处生成传送门，走进去进下一关；移除 Enter 前进（自检 64 条） | 完成 |
| 29 | 传送门改为「离出生点最远」的格子（自检 64 条） | 完成 |
| 30 | 进关圆形蒙版光圈：外黑内亮，收拢→切关→展开 | 完成 |
| 31 | 开场黑幕 + 「点击开始」，点击后光圈展开看见场景 | 完成 |
| 32 | 移动动画期间缓存方向输入，动画结束立刻执行；商店键改 Tab（避免 S 冲突） | 完成 |
| 33 | 每 5 关一个 Boss：2x2 足迹、占格阻挡/受击，size 与 hp/attack 全在数据层（自检 68 条） | 完成 |
| 34 | 每回合 Tick 的简易行为树（7 节点、units.json、数据驱动、反向用例脚本，自检 79 条） | 完成 |
| 35 | 全部代码注释汉化（64 个 C#/PS1 文件，仅改注释） | 完成 |
| 36 | 结构重构：Tests 按域拆分、TurnEngine/CombatView 拆分、敌人单轨 units.json、校验与常量收口 | 完成 |
| 37 | 七条玩法修复：索敌最近蛇身、蓄力续接、禁止重叠、小怪行为树、空格跳过回合、草莓增长、朝向旋转（自检 89 条） | 完成 |
| 38 | 敌人头顶方向预警 + 一回合蓄力节奏、跨关携带蛇身长度/装备、GDD 同步（自检 95 条） | 完成 |
| 39 | 跨关携带规则下沉 RunCarry（纯 Model），ModelHarness 只编译 Model；自检 96 条、反向用例 13 条 | 完成 |
| 40 | 文档统一：回合五阶段口径（concept / combat-bullets / requirements-summary / AGENTS / verification） | 完成 |
| 41 | 代码按五阶段拆分：RunStart/Player/Monster/Environment/Settlement（行为与模拟结果不变） | 完成 |
| 42 | 玩家初始武器改为近战 wp_sword（game.json 一行数据） | 完成 |
| 43 | 统一数值表 `tuning.csv` + `tuning.ps1` 双向同步/漂移检查（90 行；`--check` 先验表，已被 45 取代） | 完成 |
| 44 | 角色基础属性 + 优先级 `StatModifier` 管线（MetaBoosts 走最高优先级，自检 114 条） | 完成 |
| 45 | 七张宽表 `Content/data/tuning/*.csv`（角色/单位/武器/道具/装备/全局/图鉴）+ 双向同步 | 完成 |
| 46 | 最大生命 float 结算（示例 52.5），苹果仍只回当前 HP；自检 117 条 | 完成 |
| 47 | 六项属性统一 float 公式（百分比加法叠加），离散使用处 floor/伤害取整；自检 121 条 | 完成 |
| 48 | 攻击力改由武器 damage 提供，局外 atk 变为武器加成；自检 125 条 | 完成 |
| 49 | 效果系统核心：数据驱动 effects 替代 switch(ItemKind)，旧四种道具迁移；自检 155 条 | 完成 |
| 50 | 武器攻击管线：hitCount / onHitEffects / triggers / MoveSteps / CanAttack + 两把测试武器；自检 162 条 | 完成 |
| 51 | 开始界面→初始房间→传送门流程；设计文档同步并生成补充稿 v3（33 页） | 完成 |
| 52 | 导出本工作区 4 个主对话到 Documents/chat-history/（子 agent 仅索引） | 完成 |

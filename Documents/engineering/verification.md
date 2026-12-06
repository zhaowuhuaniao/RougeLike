# 验证记录

每条检查都做过「故意改�?�?确认报错 �?改回 �?确认通过」。下面贴的是实际输出，不是概括�?
## 1. `--check` 的反向验�?
### A. 代码引用了不存在的界�?key

改坏：新�?`tools/_probe.cs`，内�?`// probe: static readonly string Bad = "ui.does_not_exist";`�?
```
check: 13 ui keys, languages: zh, en
ERROR code references missing ui key 'ui.does_not_exist'
CHECK FAILED (1 errors)
```

改回后：`CHECK OK`�?
### B. ui.csv 某行缺英文列

改坏：`ui.hud.level,�?{0} �?Level {0}` �?`ui.hud.level,�?{0} �?`�?
```
check: 13 ui keys, languages: zh, en
ERROR ui.csv: ui.hud.level: missing 'en' translation
CHECK FAILED (1 errors)
```

### C. 代码引用了不存在的资�?key

改坏：`// probe: static readonly string Bad = "sfx.does_not_exist";`

```
check: 13 ui keys, languages: zh, en
ERROR code references missing asset key 'sfx.does_not_exist'
CHECK FAILED (1 errors)
```

### D. 数值超出规则允许范�?
改坏：`Content/data/game.json` �?`board.columns` �?16 改成 2�?
```
check: 13 ui keys, languages: zh, en
ERROR Content\data\game.json: board.columns must be 8..64 (got 2)
CHECK FAILED (1 errors)
```

改回后：

```
check: 13 ui keys, languages: zh, en
CHECK OK
```

## 2. `--simulate`

```
simulate: 200 runs, seed 12345..12544
  avg turns: 59.99   avg food: 4.43   max turns: 450   max food: 6
  clears: 148   stalled: 3
  deaths/wall: 41
  deaths/self: 2
  deaths/hazard: 6
  deaths/starved: 3
```

`max turns: 450` ����Ϊģ�����ѡ����� 400 �غ�û�Ե���������Ϊ��ס��ֹͣ�������Ǽ�װһ������һ��غϡ�

## 3. `--play`（最小可玩流程，Model 层）

```
play: seed=12345 level=1 turns=8
  t  1 Down  head=(8,5) len=3 food=0 status=Playing
  t  2 Left  head=(7,5) len=3 food=0 status=Playing
  t  3 Left  head=(6,5) len=3 food=0 status=Playing
  t  4 Left  head=(5,5) len=3 food=0 status=Playing
  t  5 Down  head=(5,4) len=3 food=0 status=Playing
  t  6 Down  head=(5,3) len=3 food=0 status=Playing
  t  7 Down  head=(5,2) len=3 food=0 status=Playing
  t  8 Left  head=(4,2) len=3 food=0 status=Playing
play: final status=Playing cause=None turns=8 food=0
```

## 4. 场景真的能跑（PlaySmoke，Unity batchmode�?
```
[Bootstrap] pid=18048 seed=12345 test=True saves=E:\Unity\Project01\Roge\Rougelike\Temp\TestSaves debug=http://127.0.0.1:7300/
SMOKE OK status=Playing turn=0 length=3 seed=12345 test=True
```

`test=True` 说明 batchmode 启动自动进入测试模式：存档落�?`Temp/TestSaves`，不碰玩家存档�?
## 5. 离屏截图（`--shot`�?
```
SHOT OK E:\Unity\Project01\Roge\Rougelike\out\shot-board.png 960x720 seed=12345 level=1
```

截图里能看到 HUD（`�?1 �? 回合 0  食物 0/5  进行中`）、蛇（三格，头更亮）、红色食物、紫色陷阱、灰色墙�?
## 6. 调试接口（真实进程，外部 HTTP 客户端）

进入播放模式后，`http://127.0.0.1:7300`�?
```
GET /pid   -> {"pid":20100,"endpoint":"http://127.0.0.1:7300/"}
GET /state -> {"pid":20100,"seed":12345,"level":1,"status":"playing","turn":0,...,
               "snake":[[8,6],[7,6],[6,6]],"hazards":[[3,3],[15,3],[0,5],[11,9]]}
POST /action {"action":"move","args":{"dir":"down"}}
           -> {"ok":true,"moved":true,"ate":false,"died":false,"turn":1,"status":"playing"}
GET /state -> turn=1 head=8,5 length=3
GET /shot?width=480&height=360 -> 7609 字节 PNG，画面与新状态一�?POST /quit -> {"ok":true,"quitting":true}，随�?Unity 进程退�?```

## 7. 待补的检查（已知缺口�?
- 还没有「死亡后�?R 重开」的自动检查；现在只验证了 `restart` 动作返回 seed+1�?- `--shot` 只覆盖非交互的棋盘；按钮类画面还没有，等出现按钮时补「模拟输入点一次」的检查�?- 声音只验证了「测试模式静音」，没有验证实际播放�?
## 8. 存档接线 + 无窗口自检（2026-12-05）

`.\tools\run-game.ps1 --selftest`：

```
selftest: rules, save, i18n, json, content
  PASS rng.same-seed-same-sequence
  ...
  PASS model.no-engine-references
SELFTEST PASSED 15
```

播放模式冒烟（batchmode）现在会主动把这一局撞死，用来验证存档真的接线：

```
[Save] run ended score=0 best=0 runs=1
SMOKE OK status=Dead cause=Hazard turn=9 bestScore=0 saves=E:\Unity\Project01\Roge\Rougelike\Temp\TestSaves
```

存档落在 `Temp/TestSaves/profile.json`（测试模式），没有碰玩家目录。

### 反验（这次抓到的是真 bug）

- 现象：第一次改完冒烟输出 `SMOKE FAIL: runs=0, expected 1`。
- 原因：`JsonObject.GetInt` 只处理 `double`，而代码里写入的是 `int`，读回来落到 fallback 0。
- 修复：`GetInt` / `GetDouble` 补上 `int` / `long` 分支；新增检查 `json.typed-getters`，修复前失败、修复后通过。
## 9. 新内核骨架（2026-12-05）

`--selftest` 新增 5 条战斗检查，总数 20：

```
  PASS combat.player-acts-then-enemy
  PASS combat.enemy-avoids-wall
  PASS combat.bump-attacks-instead-of-moving
  PASS combat.death-only-once
  PASS combat.level-deterministic
SELFTEST PASSED 20
```

四条战斗检查对应 GDD 的固定规则：玩家阶段先于环境阶段、敌人不穿墙、朝敌人按方向是攻击且不移动、死亡只结算一次。`combat.level-deterministic` 锁住「同种子同关卡」。

反验方式：把 `TurnEngine.Move` 里的玩家/环境两段调换顺序，`combat.player-acts-then-enemy` 会因敌人位置停在 6,2 而失败；改回即通过。
## 10. BFS 寻路 + 多敌人（2026-12-05）

`--selftest` 新增 4 条，总数 24：

```
  PASS combat.multi-enemy-both-act
  PASS combat.enemy-detours-around-wall
  PASS pathfinder.detours-around-wall
  PASS pathfinder.unreachable
SELFTEST PASSED 24
```

- `combat.enemy-detours-around-wall` 用「墙列只留一个缺口」的迷宫验证敌人真的绕路；旧的贪心走位会停在墙前不动，这条会失败。
- `combat.multi-enemy-both-act` 锁住环境阶段「列表顺序逐个体行动」，两只敌人都必须动。
- `pathfinder.detours-around-wall` 要求路径长度大于曼哈顿距离且经过缺口 `(4,5)`，防止把直线距离当路径。
- `pathfinder.unreachable` 封死目标后必须返回空。

反验：把 `TurnEngine` 里的 `Pathfinder.NextStep` 换回旧的贪心 `ChooseStep`，`combat.enemy-detours-around-wall` 立刻失败（敌人停在墙前）。
## 11. 蛇身模型（2026-12-05）

`--selftest` 新增 5 条，总数 29：

```
  PASS snake.body-follows-head
  PASS snake.body-overlap-allowed
  PASS snake.segment-damage-nearest
  PASS snake.segment-death-splices
  PASS snake.regenerate-caps-at-max
SELFTEST PASSED 29
```

对应 GDD 的蛇身规则：身体跟着头的历史格走、允许回头叠在自己身上、单发伤害只打离头最近的一节、节死亡后剩余节补位、每回合回血且不超过上限。数值来自 `Content/data/game.json` 的 `combat.bodyLength / segmentHp / regenPerTurn`。

反验：把 `SnakeBody.Move` 里「段 i 取段 i-1 的位置」改成「每段原地不动」，`snake.body-follows-head` 立刻失败。
## 12. 武器与子弹（2026-12-05）

`--selftest` 新增 6 条，总数 35：

```
  PASS weapon.database-loads
  PASS weapon.cooldown-cycle
  PASS bullet.hits-and-pierces
  PASS bullet.stops-at-wall
  PASS turn.fires-from-head-sides
  PASS turn.no-enemies-no-fire
SELFTEST PASSED 35
```

`Content/data/weapons.json` 新增 `wp_sword`（近战）与 `wp_bow`（远程、连发 1 颗、射程 6、冷却 1、穿透 0），`--check` 校验 `combat.playerWeapon` 指向存在的武器。

### 反验（又抓到一个真 bug）

第一次跑 `turn.fires-from-head-sides` 失败，输出 `head=3,2 facing=Up enemy=3,1 shots=2`：`Actor` 构造函数**没有给 `Body` / `Facing` 赋值**，`Facing` 一直是枚举默认值 `Up`，所以子弹朝上打空。修复后该检查通过；同一提交里保留了这条检查，防止回归。
## 13. 敌人两回合蓄力 + 敌弹（2026-12-05）

`--selftest` 新增 4 条，总数 39：

```
  PASS enemy.charges-two-turns-then-fires
  PASS enemy.bullet-moves-one-cell-per-turn
  PASS enemy.body-absorbs-bullet
  PASS enemy.head-takes-bullet-without-body
SELFTEST PASSED 39
```

时序按 GDD 钉死：E0 起手（charge=2，不动、不伤害）→ E1 继续（2→1）→ E2 出手（1→0），命中与否在出手那一刻判定；落空也清蓄力并进冷却。敌人子弹每回合 1 格，命中时**身体节先挡**，没有身体才打头。

回归更新：`combat.death-only-once` 原先假设「相邻立刻挨打」，改为按两回合预警走三步后才死亡，否则这条检查会与 GDD 冲突。
## 14. 章节与 10 张地图（2026-12-05）

`--selftest` 新增 5 条，总数 44：

```
  PASS levels.load-ten-unique
  PASS levels.boss-flags
  PASS chapters.chain
  PASS level.builds-runnable-run
  PASS levels.duplicate-id-detected
SELFTEST PASSED 44
```

- `Content/data/levels.json`：10 张 15×9 手写地图（A1–A5 / B1–B5），A5/B5 为 boss 关；每关带玩家出生点与敌人布置（含武器 id）。
- `Content/data/chapters.json`：A（5 关，next=B）→ B（5 关，终章，ending.b）。
- `--check` 校验：章节引用的关卡存在、关卡 chapter 与所属章节一致、next 章节存在、每章最后一关必须是 boss 关、关卡尺寸/字符/出生点合法。

反验：把 A3 的玩家出生点改成墙格，`--check` 与 `levels.load-ten-unique` 都会报 `A3: player spawn (2,4) is not floor`（本次真踩到了，已修正地图）。
## 15. 统计、结算、局外成长（2026-12-05）

`--selftest` 新增 4 条，总数 48：

```
  PASS progression.config-loads
  PASS progression.buy-levels
  PASS meta.migrates-v2-profile
  PASS stats.score-and-settlement
SELFTEST PASSED 48
```

- `RunStats`：击杀/精英/boss、道具数、已过关卡、剩余身体节、真实时长、局内金币；分数公式集中在一处（占位）。
- `RunSettlement`：`metaGold = score × 100%（存活）/ 50%（死亡）`。
- `Content/data/progression.json`：5 项永久成长（hp/atk/def/bodyLength/attackRange），价格数组长度必须等于等级上限；`wp_bow` 解锁价 50。
- `MetaProgression`：金币、等级、解锁列表；从 v2 存档迁移（缺字段给默认值，输出 `version: 3`）。
## 16. 新内核接场景（2026-12-05）

场景入口已从旧吃豆蛇切到 actor 内核：

```
[Bootstrap] pid=12884 seed=12345 level=A-A1 test=True saves=...\Temp\TestSaves debug=http://127.0.0.1:8787/
SMOKE OK level=A-A1 turn=2 hp=26/26 enemies=1 test=True saves=...\Temp\TestSaves
SHOT OK ... seed=12345 level=A-A1
```

- `Assets/Game/CombatSession.cs`：按章节顺序 A→B 加载 10 关，记录 `RunStats`，清层后 `TryAdvance`，死亡时 `Settle`。
- `Assets/Screens/CombatView.cs`：墙/地板 + 玩家头/身体节/敌人/敌弹的块状渲染，读 `RunState`。
- `Assets/Screens/CombatHud.cs`：关卡、HP、回合、武器冷却、敌人意图（蓄力中/出手/移动/待机），全部走 `ui.csv` key。
- `GameBootstrap` 切到 `CombatSession` + `TurnEngine`；存档写入 `metaGold/bestScore/bestLevel/runs/deaths/lastSeed`，并把 `MetaProgression` 的 v3 字段合并回 profile。
- `/state` 现在暴露 `chapter/level/hp/body/enemies(intent,charge)/bullets/stats/profile`；`/action` 支持 `move/advance/restart/profile`。

旧的 `SnakeRun/BoardView/HudView/GameSession` 仍然编译通过但已不被场景使用，等 `--simulate/--play` 切到新内核后删除。
## 17. 旧原型退役 + simulate/play 切新内核（2026-12-05）

删除：`SnakeRun`、`LevelGenerator`、旧 `RunSimulator`、旧 `GameSession`、`BoardView`、`HudView`，以及依赖它们的 `snake.*` 检查。`RunStatus` 枚举迁到 `RunState.cs`。

`--simulate`（新内核）：

```
simulate: 20 runs, seed 12345..12364
  avg levels: 10.00 / 10   max level: 10
  avg kills: 19.00   avg turns: 115.00
  deaths: 0   total kills: 380
```

`--play`（新内核，A1）：

```
play: seed=12345 level=A-A1 turns=6
  t  1 Right head=(3,4) hp=26/26 enemies=1 status=Playing
  ...
play: final status=Playing turns=6 hp=25/26
```

`--selftest` 剩余 42 条（删掉的 6 条属于旧吃豆蛇规则），`--check` 与 `--shot` 全绿。

> 平衡注记：自动玩家 20 局全通 10 关，说明当前敌人强度偏低，属于占位数值，等试玩后再调 `units/enemy` 数值与地图布置。
## 18. 商店、金币与局外加成（2026-12-05）

`--selftest` 新增 4 条，总数 46：

```
  PASS shop.buy-heal
  PASS shop.rejects-poor
  PASS meta.applies-upgrades
  PASS combat.kill-awards-gold
SELFTEST PASSED 46
```

- 击杀奖励局内金币（`combat.enemyGold`，默认 1），TurnEngine 在回合结束按「本回合新增死亡数」结算。
- `Shop`：两档回血（10 金回 5 / 18 金回 10），花的是 `RunStats.RunGold`，不会动局外金币。
- `MetaBoosts`：把局外等级换算成 `CombatConfig` 加成（hp/atk/def/bodyLength），在 `CombatSession` 构造时套用，基础 `Content` 不被修改，所以 `--simulate` 仍然可复现。
- 调试动作新增 `shop` / `buy` / `upgrade` / `unlock`，`upgrade`/`unlock` 成功后会立即写 profile。

反验（本次真实 bug）：`combat.kill-awards-gold` 第一次失败 `gold 0`——`aliveBefore` 是在玩家攻击**之后**才统计的，击杀时差值为 0；把统计移到玩家阶段之前后通过。
## 19. 商店 / 局外覆盖层与截图（2026-12-05）

```
SHOT OK ... screen=shop
SHOT OK ... screen=meta
CHECK OK（37 个 ui key）
```

- `CombatOverlay` + `OverlayText`：商店列出「小回血 10 金 / 大回血 18 金」，显示局内金币；局外列出 5 项成长的等级/上限/下一级价格与局外金币。
- 游戏内：`S` 开/关商店、`1`/`2` 购买、`M` 开/关局外、`Esc` 关闭。
- `--shot shop` / `--shot meta` 与 `--shot board` 共用同一套渲染路径，`run-game.ps1` 会拒绝未知画面名。
## 20. 全量验收（2026-12-05，最终状态）

```
check     CHECK OK（37 个 ui key）
selftest  SELFTEST PASSED 46
simulate  20 runs: avg levels 8.00/10, avg kills 14.00, avg turns 120.00, deaths 20
shot      board / shop / meta 三张全部 SHOT OK
smoke     SMOKE OK level=A-A1 turn=2 hp=26/26 enemies=1 test=True
```

数值调整：玩家 26 血、敌人 10 血 2 攻、每杀 2 金；自动玩家稳定死在 B4，说明地图/敌人数值已不是「无脑全通」，但仍是占位配平。

同时修正了跨关血量：`LevelBuilder.Create` 接受 `startHp`，`CombatSession` 在 `TryAdvance` 时把当前头血带到下一关；模拟器同样跨关保留血量并用金币买回血。

完整现状与缺口见 `Documents/engineering/验收摘要.md`。
## 21. 弹型与发射方式（2026-12-05）

`--selftest` 新增 4 条，总数 50：

```
  PASS bullet.laser-hits-everyone-in-line
  PASS bullet.chain-jumps-to-neighbour
  PASS weapon.spread-fires-a-fan
  PASS weapon.radial-ignores-facing
SELFTEST PASSED 50
```

- `BulletType`：`projectile`（穿透计数）、`laser`（整条线全中）、`chain`（命中后跳到半径内最近目标，跳数 `chainCount`）。
- `FirePattern`：`burst`（同向 N 颗）、`spread`（每侧扇形 N 颗，角度 `spreadAngle`）、`radial`（按 `radialArc` 均分，忽略朝向）。
- 子弹轨迹改成向量步进（0.25 格采样），支持任意角度；撞墙即停。

反验（本次真实 bug）：`weapon.spread-fires-a-fan` 第一次输出 `shots 18`——角度循环里又把 `bulletCount` 乘了一遍；改成「spread/radial 每个角度只发 1 颗，burst 才发 N 颗」后通过。
## 22. 结局流程（2026-12-05）

```
check     CHECK OK（41 个 ui key）
selftest  SELFTEST PASSED 50
shot      SHOT OK ... screen=board
```

- `CombatSession.IsAtEnding`：清空最后一关（B5）且没有下一关时为真；`EndingKey` 从章节表取（当前 `ending.b`）。
- `OverlayText.Ending`：显示结局名、分数、局外金币、击杀数、通关数。
- `GameBootstrap`：进入结局时结算并写档（只写一次），`Enter` 以新种子开新局；死亡仍走原来的结算路径。
## 23. 装备槽与被动加成（2026-12-05）

`--selftest` 新增 3 条，总数 53：

```
  PASS equipment.database-loads
  PASS equipment.equip-recomputes-bonus
  PASS equipment.segment-death-drops
SELFTEST PASSED 53
```

- `Content/data/equipment.json`：`eq_spikes`（攻 +1）、`eq_plate`（防 +2）。
- `Segment.EquipmentId` 是唯一挂点；`EquipmentService.Equip` 写入槽位后调用 `Actor.RecomputeEquipment` 从所有槽位重算 `BonusAttack/BonusDefense`，伤害公式改用 `EffectiveAttack/EffectiveDefense`。
- `SnakeBody.RemoveDead` 会把死亡节上的装备作为 `DroppedItem` 返回（拾取流程尚未接）。
- 调试动作新增 `equip`（`segment` + `id`），`/state` 的每节身体带 `equipment`。
## 24. 子弹飞行与装备拾取（2026-12-05）

`--selftest` 新增 3 条，总数 56：

```
  PASS bullet.player-bullet-travels-ten-cells
  PASS equipment.pickup-on-head-step
  PASS equipment.segment-death-drops-to-floor
SELFTEST PASSED 56
```

- 按确认：**玩家子弹每回合推进 10 格**（`weapons.json` 的 `playerCellsPerTurn`），不再即时结算；本回合发射的子弹当回合飞 10 格，跨回合继续飞，撞墙/超射程消失，穿透计数照旧。
- 装备拾取：蛇头走进掉落物所在格 → 自动放进第一个空身体槽并重算被动加成；没有空槽就留在地上。
- 节死亡掉落：`AdvanceEnemyBullets` 击杀身体节时把 `DroppedItem` 放进 `RunState.Drops`（只在本关存在，进下一关由新 `RunState` 清空）。

验证：compile 0 / check OK（43 key）/ shot OK / smoke OK（test 模式、隔离存档）。
## 25. 美术素材与消耗品（2026-12-05）

美术来自 `E:\Unity\Project01\Asset\贪吃蛇`，复制到 `Content/art/`（随 `pack.ps1` 进 StreamingAssets，运行时按 `Content/keys.json` 的 `sprites.*` 键加载）：

- `up/down/left/right.png` → `snake_head_up/down/left/right.png`，按 `Actor.Facing` 选择；
- `body.png` → 身体节/蛇尾；
- `bg.png` → 地图背景（按棋盘尺寸拉伸，`sortingOrder=-2`）；
- `apple.png` / `banana.png` → 地上的消耗品；
- 墙、敌人、敌弹保持原来的色块。

消耗品逻辑（`Content/data/items.json`）：

- `item.apple`：吃到回 5 血（不超过上限）；
- `item.banana`：获得 5 回合「每回合 2 动」，行动点用尽才进入环境阶段；
- 十张地图各放了 2 个苹果 + 1 个香蕉（`items` 数组，随机种子固定）。

`--selftest` 新增 5 条，总数 61：

```
  PASS items.database-loads
  PASS pickup.apple-heals-five
  PASS pickup.banana-grants-two-actions
  PASS banana-expires-after-five-turns
  PASS levels.items-are-placed
SELFTEST PASSED 61
```

验证：compile 0 / check OK（46 key）/ shot OK（四向蛇头、苹果香蕉、bg 均可见）/ smoke OK / simulate 10 局平均 7 关、10 次死亡。
## 26. 简易动画（2026-12-05）

`CombatView` 从「每回合瞬移」改为带补间：

- **移动**：每个精灵记忆上一格位置，`Render(run, animate:true)` 后在 0.16s 内 `Vector3.Lerp` 到新格；蛇头、身体节、敌人、子弹、拾取、掉落都走同一条动画路径。
- **攻击**：撞击敌人时目标精灵闪白 0.16s、蛇头缩放 1.12 倍 0.1s（`PlayAttack`）。
- **进关过渡**：`AdvanceLevel` 先 `FadeOut`（黑场 0.22s）→ 重建视图/关卡 → `FadeIn`；黑场是一张盖住相机的黑色 Sprite，`sortingOrder=100`。
- 动画不阻塞逻辑：Model 仍然一帧内算完，补间只发生在表现层；`--shot` 走静态渲染，不受影响。

验证：compile 0 / check OK / selftest 61 / shot OK / smoke OK（batchmode 下 Update 正常、无异常）。
## 27. 传送门代替 Enter 进关（2026-12-05）

- 清空本层敌人后，`PortalPlacement` 用 BFS 找**离玩家最远**的可走格（排除自己、敌人、拾取物），在该格开传送门；
- 传送门没开之前玩家不能走？不，清层后仍可自由移动去门口（`TurnEngine` 允许 `Cleared && !PortalEntered` 继续行动）；
- 蛇头走到传送门格 → `PortalEntered = true` → `GameBootstrap.Step` 触发 `AdvanceLevel()`（黑场淡出 → 下一关 → 淡入）；
- `Enter` 不再进关，只在结局画面用来开新局；
- HUD 文案改为「本层清空 — 走进传送门」；
- 传送门用蓝色方块 + 呼吸缩放（`CombatView` 里 `portal` 精灵按 `sin(t*6)` 缩放），暂无美术素材。

`--selftest` 新增 3 条，总数 64：

```
  PASS portal.closed-until-clear
  PASS portal.opens-far-from-spawn
  PASS portal.entry-completes-level
SELFTEST PASSED 64
```

`--shot portal` 可以先自动打到清层再截图（`out\portal.png`：右上角蓝色传送门，HUD 显示「走进传送门」）。
## 28. 传送门改为离出生点最远（2026-12-05）

`RunState.SpawnCell` 记录关卡开始时玩家所在格；`PortalPlacement` 的 BFS 起点改为 `SpawnCell`，传送门固定在「离出生点」最远的可走格（仍排除玩家当前格、敌人与拾取物）。

检查 `portal.opens-far-from-spawn` 同时验证两件事：距离 ≥ 4，且等于全图最远可走格（空地图上 BFS 距离与曼哈顿一致）。`SELFTEST PASSED 64`。
## 29. 进关圆形蒙版光圈（2026-12-05）

- 黑幕从整屏黑色渐变改为**圆形蒙版**：屏幕外圈黑色，中间圆形可见，画面尺寸不变；
- 实现：`CombatView` 用 96 段环形 `Mesh`（`Sprites/Default` 材质、顶点色黑、`sortingOrder=100`），内半径由 `radius` 控制；
- 光圈按相机可视范围缩放（`halfDiagonal * 1.1 / 1.3`），保证 `radius=1.3` 时完全打开、`radius=0` 时全黑；
- 走进传送门：`FadeOut` 让内半径 1.3 → 0（0.35s）→ 切关重建视图 → `FadeIn` 从 0 → 1.3（0.35s）；
- `--shot iris` 固定把光圈收到 0.38 截图，用于确认蒙版形状。

验证：compile 0 / check OK（46 key）/ selftest 64 / shot board、portal、iris 均 OK / smoke OK。

排障记录：最初用运行时生成的 `Texture2D` + `SpriteRenderer`，截图里完全不显示；逐步排查发现两件事——透明度纹理要能盖住整屏，四边形必须按相机半对角线缩放（最初固定 60 单位，0.38 的「洞」比屏幕还大，看起来就像没画）。最后改用环形 Mesh，半径直接对应屏幕比例，问题消失。
## 30. 开场点击开始（2026-12-05）

- 首次进入游戏时圆形蒙版保持全黑（`ShowIris(0)`），屏幕中央显示 `ui.start.prompt`（「点击开始」）；
- 鼠标左键或任意键 → `FadeIn()` 光圈 0.35s 展开、隐藏提示，之后方向键才开始移动；
- 只在首次进入时出现（`_introDone`），死亡后重开不再拦截；
- `--shot start` 可复现开场黑屏截图。

验证：compile 0 / check OK（47 key）/ selftest 64 / shot start、board、iris、portal 全 OK / smoke OK。
## 31. 输入缓冲（2026-12-05）

- `CombatView.IsAnimating` 暴露 0.16s 移动补间状态；
- `GameBootstrap.RequestMove`：动画进行中收到方向键只缓存一个方向（后来的覆盖先前的），动画结束的那一帧由 `FlushBufferedMove` 立刻执行，不需要等下一帧按键；
- 过场（光圈切换）、开场提示期间不缓存、不移动；重开/切关会清空缓存；
- 顺带修了按键冲突：`S` 原来同时是「下移」和「商店」，商店改 `Tab` 开关（`ui.shop.title` 文案同步）。

验证：compile 0 / check OK（47 key）/ selftest 64 / shot shop、board OK / smoke OK。
## 32. 每 5 关一个 Boss（2026-12-05）

- `levels.json` 里 A5/B5 的第一个敌人标了 `"boss": true, "size": 2`；
- `EnemySpawn` 新增 `Boss`/`Size`，校验要求 boss 足迹的每个格子都是地板、不能压玩家出生点；尺寸只允许 boss 使用；
- `Actor.Size` + `Cells`/`Occupies`/`IsAdjacentTo`：boss 占 `size x size` 格，`RunState.ActorAt` 按足迹判定，玩家撞任意一格都算攻击，子弹打任意一格都算命中；
- 敌人移动改为「目标点整块足迹可放才移动」（`CanPlaceEnemy`），不会挤进墙/玩家/其他敌人；
- 数据层可调：`levels.json` 的 `size`（x*x），`game.json` 的 `bossHp` / `bossAttack`（当前 24 / 4）；
- 渲染：boss 用放大的色块，中心对齐足迹。

`--selftest` 新增 4 条，总数 68：

```
  PASS boss.loads-size-and-stats-from-data
  PASS boss.occupies-its-footprint
  PASS boss.footprint-blocks-player-step
  PASS boss.footprint-outside-floor-fails-check
SELFTEST PASSED 68
```

`--shot boss` 直接渲染 A5：能看见 2x2 的 Boss 色块。`--simulate` 20 局平均 6/10 关，卡在 A5/B5 的 Boss 上（占位数值）。
## 33. 每回合 Tick 的简易行为树（2026-12-05）

规范：每回合在环境阶段对每个敌人 Tick 一次；节点只返回 Success/Failure，没有 Running/黑板；评估是纯函数，随机只发生在 `WeightedRandom`，且使用从 `runSeed + enemyId + turn` 派生的独立子流，不污染主随机序列。

文件：

- `Assets/Model/AI/Intent.cs`：`Intent { EnemyIntent Kind, SkillId }`、`SkillRegistry`（skill.charge / skill.attack / skill.move / skill.idle）、`BtPredicateRegistry`（can-charge / weapon-ready / adjacent / line-of-sight / low-hp / near / far / charging）；
- `Assets/Model/AI/BtContext.cs`：只读快照（距离、血量比、武器就绪、蓄力状态、上次意图、技能冷却/连续次数、子流 RNG）；
- `Assets/Model/AI/BtNode.cs`：Selector / Sequence / Condition / Action / WeightedRandom / CooldownGate / MaxConsecutive，**只有这七种**；
- `Assets/Model/AI/BtLoader.cs`：JSON→树，含 `ref` 解析与环检测；
- `Assets/Model/AI` 之外：`UnitDatabase`（units.json）、`ContentValidator`（AI 校验收口点，可独立调用）；
- `TurnEngine.ApplyIntent`：唯一的写状态入口；未配树的敌人仍走旧逻辑。

数据：`Content/data/behaviors.json`、`Content/data/units.json`；A5/B5 的 Boss 改为 `"unit": "unit_boss_a5/b5"`，普通敌人保持内联写法。

`--selftest` 新增 11 条（含节点行为、随机可复现、蓄力期间不 Tick、Boss 树与旧行为一致），总数 79：

```
  PASS bt.selector-takes-first-success
  PASS bt.sequence-stops-on-failure
  PASS bt.weighted-random-reproducible
  PASS bt.cooldown-gate-blocks
  PASS bt.max-consecutive-blocks
  PASS bt.loader-rejects-unknown-node-type
  PASS bt.loader-detects-reference-cycle
  PASS ai.charging-enemy-does-not-tick-tree
  PASS ai.boss-has-behavior-tree
  PASS ai.boss-tree-matches-legacy
  PASS ai.legacy-enemy-stays-legacy
SELFTEST PASSED 79
```

`--simulate --runs 50 --seed 1`（两次输出完全一致，已做字符串比较）：

```
simulate: 50 runs, seed 1..50
  avg levels: 6.00 / 10   max level: 6
  skill skill.move: 3050
  skill skill.charge: 1350
  bt substream base seed: 1
  avg kills: 9.00   avg turns: 92.00
  deaths: 50   total kills: 450
```

`tools/test-checks.cmd`（10 条反向用例，临时目录在系统 TEMP，`finally` 清理）：

```
[PASS] unknown-node-type              [PASS] unknown-skill
[PASS] unknown-predicate              [PASS] missing-field
[PASS] reference-cycle                [PASS] duplicate-unit-id
[PASS] unknown-behavior-ref           [PASS] level-references-missing-unit
[PASS] legacy-inline-enemy-is-valid   [PASS] valid-content-passes
TEST-CHECKS OK (10 cases)
```

验证：compile 0 / check OK（49 key）/ selftest 79 / simulate 可复现 / shot boss OK / smoke OK。
## 34. 代码注释汉化（2026-12-05）

- 范围：`Assets/`、`Packages/com.rougelike.core/`、`tools/ModelHarness/` 下所有含英文注释的 C#/PS1 文件，共 64 个；
- 规则：只改 `//`、`///`、`/* */` 的文字，代码/字符串/标识符/缩进/换行不动；`<summary>` 等 XML 标签与 `<see cref>` 符号保留；
- 校验：脚本逐行对比 diff，所有变更行都是注释行（行尾注释的代码前缀在 HEAD 中存在）；`--check`、`--selftest 79`、Unity 编译、`--shot`、smoke 全部通过；
- 保留原文：`BFS`、`JSON`、`Tick`、`HUD`、`--check`、类名/字段名/资源路径等专有名词。
## 35. 结构重构（2026-12-05）

纯重构，不改变玩法行为；79 条自检与 11 条反向用例保持通过。

**1. 测试按域拆分**：`tools/ModelHarness/SelfTest.cs` 保留 `Run`、`Check`、计数器与共享夹具，其余测试移到 `tools/ModelHarness/Tests/`：

- `RulesTests.cs`（Rng/Combat/SnakeBody/Weapon/Enemy/Pathfinder）
- `LevelTests.cs`（LevelData/Boss/Portal/Item/TravelAndPickup）
- `ProgressionTests.cs`（Progression/Shop/Equipment）
- `AiTests.cs`（行为树）
- `SaveTests.cs`（Save/i18n/JSON/AssetKey/Content/Purity）
- csproj 增加 `Tests/**/*.cs` 编译项。

**2. TurnEngine 拆分**（`Assets/Model/Levels/`，partial class，公开 API 不变）：

- `PlayerPhase.cs`（`TryPlayerAction`：移动/撞击/拾取 + 掉落/道具拾取）
- `WeaponPhase.cs`（玩家开火、发射角度、子弹推进）
- `EnvironmentPhase.cs`（敌人决策、`ApplyIntent`、BFS 移动、蓄力/敌弹、技能记账）
- `TurnEngine.cs` 只留 `Move` 编排、快照与少量查询（463 → 125 行）。

**3. CombatView 拆分**（`Assets/Screens/`）：

- `BoardRenderer.cs`（背景 + 墙/地板）
- `ActorAnimator.cs`（精灵池、补间、闪白、缩放）
- `IrisTransition.cs`（圆形蒙版收放）
- `StartPrompt.cs`（开场提示）
- `CombatView.cs` 退回编排者（409 → 86 行），公开 API 与视觉效果不变。

**4. 敌人单轨化**：所有敌人改为 `units.json` 定义（`unit_sword`/`unit_bow`/`unit_boss_a5`/`unit_boss_b5`），`levels.json` 只保留 `x/y/unit`；删除 `EnemySpawn.WeaponId/Boss/Size` 与 `LevelDef.Boss`，`LevelBuilder` 从 unit 取 hp/attack/weapon/size/behavior。`ContentValidator` 新增：unit 必填、禁止内联字段、weapon/behavior 引用存在、Boss 足迹在地板内；反向用例 11 条（含“内联字段被拒绝”“缺少 unit”）。

**5. 收口与命名**：`RunStatus`、`EnemyIntent` 拆到同名文件；模拟器回血改用 `Shop.HealSmallPrice/HealSmallAmount`，不再复制定价；`ContentValidator` 顶部注明旧校验尚未搬家。

验证：`--check` OK（51 key）/ `--selftest` 79 / `test-checks` 11 / Unity compile 0 / board、start、iris、boss 截图 OK / smoke OK。
## 36. 敌人索敌蛇身 + 小怪行为树 + 蓄力续接（2026-12-05）

问题：`RunState.ActorAt` 只把蛇头当玩家占位，身体节不参与索敌/占位；敌人贴身时只打头；小怪没有行为树；出手后还要空走一回合才会重新蓄力。

修复：

- `RunState.PlayerCells` / `IsPlayerCell`：头 + 所有存活身体节，固定顺序（头 → 身体节）。
- `Assets/Model/AI/EnemyTargeting.cs`（新）：BFS 最近可达玩家格；近战按足迹相邻判定、远程按 `BulletResolver.Trace` 判直线；`CanPlace` 把每个玩家格都当阻挡（Boss 整块足迹）；`NextStepTowardPlayer` 朝最近格走一步。
- `EnvironmentPhase.FireEnemyWeapon`：目标是身体格时用 `SnakeBody.DamageAt(cell, damage, area:false)`，死亡掉落进 `RunState.Drops`；目标仍是蛇头时走 `Player.TakeDamage`；伤害返回给环境阶段累计。
- 蓄力节奏：E0 置 `ChargeRemaining = 2`；E1 倒计时到 1；E2 归零出手；出手后只要 `CanHitPlayer` 仍为真就立刻重新置 2、意图 Charge，不再空走。
- `BtContext` 的 `Distance / Adjacent / CanCharge / LineOfSight` 全部改为基于最近玩家格。
- 数据：`behaviors.json` 新增 `tree.enemy_basic`（与 Boss 基础树同构）；`units.json` 的 `unit_sword` / `unit_bow` 配上它；`UnitDatabase` 与 `ContentValidator` 要求每个 unit 必须有 `behavior`。
- `test-checks` 增加反向用例 `unit-missing-behavior`。

`--selftest` 新增 5 条（4 条验收要求 + 远程打身体），并替换旧的 `ai.legacy-enemy-stays-legacy` 为 `units.all-have-behavior-tree`，总数 85：

```
  PASS units.all-have-behavior-tree
  PASS enemy.melee-hits-body-not-head
  PASS enemy.body-death-drops-equipment
  PASS enemy.ranged-targets-body-in-line
  PASS enemy.never-steps-onto-player-body
  PASS enemy.charge-rhythm-recharges-after-hit
SELFTEST PASSED 85
```

反验（故意改坏 → 确认报错 → 改回）：

| 改坏 | 报错 |
|---|---|
| 身体受击也走 `Player.TakeDamage` | `FAIL enemy.melee-hits-body-not-head: head took damage (hp 7)`；`FAIL enemy.body-death-drops-equipment: ...` |
| 死亡掉落入不进 `Drops` | `FAIL enemy.body-death-drops-equipment: drops 0` |
| `CanPlace` 只看蛇头 | `FAIL enemy.never-steps-onto-player-body: enemy overlaps player cell 1,2` |
| 出手后不重新蓄力 | `FAIL enemy.charges-two-turns-then-fires: charge not restarted after firing (0)`；`FAIL enemy.charge-rhythm-recharges-after-hit: no immediate recharge: 0/Attack` |
| 远程只索蛇头 | `FAIL enemy.ranged-targets-body-in-line: bullets 0, expected 1 in flight` |
| `unit_sword` 删掉 behavior | `FAIL units.all-have-behavior-tree`、`FAIL content.loads-and-validates`（各 1 条） |

验证命令：

```
dotnet build tools\ModelHarness\ModelHarness.csproj -v q --nologo
  已成功生成。 0 个警告 0 个错误

.\tools\run-game.ps1 --check
  check: 51 ui keys, languages: zh, en
  CHECK OK

.\tools\run-game.ps1 --simulate --runs 10（跑两次输出完全一致）
  simulate: 10 runs, seed 12345..12354
    avg levels: 5.00 / 10   max level: 5
    skill skill.move: 410
    skill skill.charge: 100
    deaths: 10   total kills: 70
```

假设：

- 平手时先头、再按身体节从靠近头到尾的顺序；仍相同再按 Y/X。
- 远程目标取“最近且能直线命中”的玩家格；若最近格不在横/竖线上，会顺延到下一个可直线命中的玩家格。
- 近战在多个相邻玩家格中先打蛇头（头在枚举顺序最前），头不在旁边时打最近的身体节。
- 蓄力续接不看武器冷却：冷却只在真正出手时 `Consume`，两回合蓄力足够让 `cooldown <= 1` 的武器就绪。
## 37. E 键跳过回合（2026-12-05）

`TurnEngine.Move` 的回合末处理（玩家开火、子弹推进、`ResolveEnvironment`、`AdvanceTurn`、武器 Tick、身体回血、击杀金币、`BeginTurn`）抽成私有 `RunEnvironmentPhase()`；`Move` 与新增的 `Wait()` 共用，避免复制规则。

- `TurnEngine.Wait()`：只在还能行动时生效（`Playing`，或清层后 `Cleared && !PortalEntered`）；一次清空 `ActionsLeft`，不移动、不攻击，照常走环境阶段；不能行动时返回空快照、不推进回合。
- `CombatSession.Wait()` 转发给引擎并同步金币/身体节；`GameBootstrap.Wait()` 刷新视图与 HUD，收尾（死亡结算、结局、进关）与 `Step` 共用新抽出的 `FinishTurn()`。
- 输入：`E` 放在方向键 `else if` 链的末位，同一帧不会既走一步又跳过；移动动画中按下立即结算，并丢弃之前缓存的方向；开场黑幕与进关过场不响应（`_introPending` / `_transitioning`）。
- HUD 状态行追加 `ui.combat.skip`（中英）；调试接口新增 `POST /action {"action":"wait"}`。
- `Screens` 动画逻辑、items/units 未改动。

`--selftest` 新增 2 条，总数 89：

```
  PASS turn.wait-keeps-player-and-runs-environment
  PASS turn.wait-fires-player-weapon
```

- `turn.wait-keeps-player-and-runs-environment`：香蕉回合 2 个行动点，`Wait()` 后玩家位置不变、回合 +1、剩余行动点一次清空并在新回合重置回 2、敌人完成一次移动（位置与意图变化）。
- `turn.wait-fires-player-weapon`：敌人与蛇头同列，`Wait()` 后武器开火（`ShotsFired > 0`）、子弹命中扣血（6→4）、冷却 2 被消耗并 Tick 到 1。

反验（故意改坏 → 确认报错 → 改回 → 确认通过）：

| 改坏 | 报错 |
|---|---|
| `Wait()` 不调用 `RunEnvironmentPhase` | `FAIL turn.wait-keeps-player-and-runs-environment: turn 0, expected 1`；`FAIL turn.wait-fires-player-weapon: weapon did not fire while waiting` |
| `RunEnvironmentPhase` 不调用 `FirePlayerWeapon` | `FAIL turn.wait-fires-player-weapon: weapon did not fire while waiting`（回合检查仍 PASS） |

改回后的全量输出：

```
dotnet build tools\ModelHarness\ModelHarness.csproj -v q --nologo
  已成功生成。 0 个警告 0 个错误

.\tools\run-game.ps1 --check
  check: 53 ui keys, languages: zh, en
  CHECK OK

.\tools\run-game.ps1 --selftest
  SELFTEST PASSED 89

.\tools\run-game.ps1 --simulate --runs 10
  simulate: 10 runs, seed 12345..12354
    avg levels: 5.00 / 10   max level: 5
    skill skill.move: 410
    skill skill.charge: 100
    avg kills: 7.00   avg turns: 75.00
    deaths: 10   total kills: 70
```
## 38. 草莓道具：吃到后蛇身长度 +1（2026-12-05）

素材与数据：

- 源图 `E:\Unity\Project01\Asset\贪吃蛇\strawberry.png`（30×30）复制为 `Content/art/strawberry.png`；`Content/keys.json` 的 `sprites` 组登记 `sprites.strawberry`。
- `Content/data/items.json` 新增 `item.strawberry`：`kind: "grow"`、`amount: 1`；`Content/i18n/ui.csv` 新增 `item.strawberry.name`（草莓 / Strawberry）。
- 表现层未改：`ActorAnimator` 已按 `"sprites." + itemId 最后一段` 取图，`item.strawberry` 自动落到 `sprites.strawberry`。

规则：

- `ItemKind` 新增 `GrowBody`；`items.json` 的 `kind` 文本 `"grow"` 显式映射到它，未知值仍按治疗处理；`Validate()` 要求 `amount >= 1`。
- `SnakeBody.Grow(position, facing, maxHp)`：在尾部追加一节，位置/朝向由调用方取当前蛇尾，新节满血（与蛇尾同格，模型允许重叠）。
- `PlayerPhase.ApplyItem` 的 `GrowBody` 分支：取 `_run.Player.Body` 当前蛇尾位置与最后一节朝向，血量取 `_run.Combat.SegmentHp`（无 Combat 配置时退回 8），追加后仍由既有逻辑从 `RunState.Pickups` 移除。

地图：10 张地图都把「第二个苹果」替换成草莓，位置全部落在木地板且不与玩家/敌人/其他拾取物重叠。

| 关卡 | 草莓格 | 关卡 | 草莓格 |
|---|---|---|---|
| A1 | (7,4) | B1 | (8,4) |
| A2 | (8,4) | B2 | (7,4) |
| A3 | (10,4) | B3 | (8,4) |
| A4 | (7,4) | B4 | (7,4) |
| A5 | (8,4) | B5 | (8,4) |

新增检查 2 条（`SELFTEST PASSED 89`，含同期已有的其他检查）：

```
  PASS item.strawberry-grows-body
  PASS levels.have-strawberry
```

- `item.strawberry-grows-body`：吃到草莓后 `Body.Count` +1，新节位置/朝向等于变长前的蛇尾，`Hp == MaxHp == Combat.SegmentHp`，拾取物从 `Pickups` 移除。
- `levels.have-strawberry`：每张地图至少一个 `item.strawberry`，且每个拾取物都在地板上、不与玩家出生点/敌人锚点/其他拾取物重叠、item id 能在 `items.json` 解析。

反验（故意改坏 → 确认报错 → 改回）：

| 改坏 | 报错 |
|---|---|
| `PlayerPhase.GrowBody` 不再追加节 | `FAIL item.strawberry-grows-body: body count 2, expected 3` |
| A1 草莓 id 改回 `item.apple` | `FAIL levels.have-strawberry: A1: no item.strawberry` |
| `item.strawberry` 的 `amount` 改成 0 | `--check`：`ERROR item.strawberry: grow amount must be >= 1`；`--selftest` 因内容加载失败连锁失败 17 条 |

验收命令：

```
dotnet build tools\ModelHarness\ModelHarness.csproj -v q --nologo
  已成功生成。 0 个警告 0 个错误

.\tools\run-game.ps1 --check
  check: 53 ui keys, languages: zh, en
  CHECK OK

.\tools\run-game.ps1 --selftest
  PASS item.strawberry-grows-body
  PASS levels.have-strawberry
  SELFTEST PASSED 89

.\tools\run-game.ps1 --simulate --runs 10
  simulate: 10 runs, seed 12345..12354
    avg levels: 5.00 / 10   max level: 5
    avg kills: 7.00   avg turns: 75.00
    deaths: 10   total kills: 70
```

## 39. 跨关保留蛇身长度与各节装备（2026-12-05）

问题：第一关吃到草莓后 `Player.Body.Count` +1，但 `CombatSession.TryAdvance()` 只把蛇头 HP 带进下一关，`LevelBuilder.Create` 每次按 `combat.BodyLength` 重建身体，进第二关又回到 1 节。

实现：

- 新增 `Assets/Model/Actors/BodyCarry.cs`（纯 Model，不引用 UnityEngine / CombatSession）：
  - `Capture(SnakeBody)`：快照总长度 `1 + Body.Count` 与按节序排列的 `EquipmentId`。
  - `Rebuild(board, head, segmentHp, bodyLength, segmentEquipment)`：沿用原布局，把第 i 节放在蛇头左侧第 i+1 格；目标格越界或为墙时回退到上一有效格（模型允许身体节重叠），保证每一节都在地板上；HP 用本关 `SegmentHp` 回满。
- `LevelBuilder.Create` 新增可选 `bodyLength = -1` / `segmentEquipment = null`；不传时仍按 `combat.BodyLength` 重建，行为不变。构造后调用 `player.RecomputeEquipment(equipment)`，让跨关装备的攻防立即生效。
- `CombatSession.TryAdvance()` 保存 `BodyCarry.Capture(Run.Player.Body)`，`LoadIndex` 把它传给 `LevelBuilder`；首关 `_carryBody == null`，走原配置。
- `CombatSimulator` 跨关循环同样保存/传入 `BodyCarry`，保证 `--simulate` 与真实流程一致。
- `tools/ModelHarness` 额外编译引擎无关的 `Assets/Game/CombatSession.cs`，自检直接走真实的 `TryAdvance / LoadIndex` 路径，不在检查里重写逻辑。

新增 3 条检查（当前全量 95 条；其中另 3 条来自同一工作区并行落地的预警箭头任务）：

```
PASS session.body-length-carries-across-levels
PASS session.segment-equipment-carries
PASS levels.body-rebuild-keeps-segments-on-floor
SELFTEST PASSED 95
```

- `session.body-length-carries-across-levels`：构造 A1 → 身体 +1 节 → 清层 → `TryAdvance()` 到 A2；断言 `Player.Body.Count` 保持 2、每节都在地板上、身体节 HP 回满 `SegmentHp`。A2 出生点 x=2 左侧 x=0 是墙，顺带覆盖回退。
- `session.segment-equipment-carries`：第 0/1 节分别装备 `eq_spikes` / `eq_plate` → 过关；断言 A2 中两节装备仍在原节序，且 `BonusAttack == 1`、`BonusDefense == 2`。
- `levels.body-rebuild-keeps-segments-on-floor`：合成靠墙出生点（x=1，左侧是墙）与最左列出生点（x=0，向左越界），传 `bodyLength = 6/5`；断言身体节数正确、全部落在地板上且不抛异常；同时验证不传 `bodyLength` 时仍按 `combat.BodyLength`（旧行为）。

反验（故意改坏 → 确认报错 → 改回 → 确认通过）：

| 改坏 | 报错 |
|---|---|
| `CombatSession.TryAdvance` 不保存 `BodyCarry` | `FAIL session.body-length-carries-across-levels: body count 1, expected 2`；`FAIL session.segment-equipment-carries: body count 1, expected at least 2`（`SELFTEST FAILED 2`） |
| `LevelBuilder` 把 `segmentEquipment` 传成 null | `FAIL session.segment-equipment-carries: segment 0 equipment '', expected eq_spikes`（`SELFTEST FAILED 1`） |
| `BodyCarry.Rebuild` 不检查墙体、直接放 behind | `FAIL session.body-length-carries-across-levels: segment at 0,4 is not on the floor`；`FAIL levels.body-rebuild-keeps-segments-on-floor: walled segment at 0,1 is not floor`（`SELFTEST FAILED 2`） |

验收命令：

```
dotnet build tools\ModelHarness\ModelHarness.csproj -v q --nologo
  已成功生成。 0 个警告 0 个错误

.\tools\run-game.ps1 --check
  check: 53 ui keys, languages: zh, en
  CHECK OK

.\tools\run-game.ps1 --selftest
  PASS session.body-length-carries-across-levels
  PASS session.segment-equipment-carries
  PASS levels.body-rebuild-keeps-segments-on-floor
  SELFTEST PASSED 95

.\tools\run-game.ps1 --simulate --runs 10（跑两次，输出逐字节一致）
  simulate: 10 runs, seed 12345..12354
    avg levels: 4.00 / 10   max level: 4
    skill skill.move: 340
    skill skill.charge: 20
    bt substream base seed: 12345
    avg kills: 5.00   avg turns: 54.00
    deaths: 10   total kills: 50
```

出生点靠墙时的摆放：

- 仍沿用“身后一排”的意图：第 i 节的目标格是前一节左侧一格。
- 目标格不是地板（越界或墙）时不再继续往墙里排，回退到上一个有效格；模型本来就允许身体节重叠，所以每个身体格最终都在地板上，也不会跳过墙体落到另一侧。
- 回退不抛异常；身体按新出生点重排，不沿用上一关的格子坐标。

## 40. 蓄力预警箭头 + 一阶段蓄力节奏（2026-12-05）

问题：

1. 敌人蓄力时没有方向提示，玩家看不出这一击会打向哪一格。
2. 敌人移动进入射程后要等下一回合才起手，蓄力又占两个环境阶段（E0/E1/E2），实际是「跟着走、迟迟不出手」。

目标节奏（小怪与 Boss 共用）：

1. 非蓄力敌人能打到玩家（近战贴身任意蛇身格 / 远程直线）→ 本环境阶段起手蓄力（显示预警），不移动。
2. 不能打到 → 朝最近玩家格 BFS 走一步；**走完立刻再判定一次**，进射程就当场起手，不等下一回合。
3. 蓄力只持续一个环境阶段：本回合预警，下个环境阶段出手。
4. 出手后立刻判定：仍能打到就立即续蓄力；玩家移出射程时落空，并清空预警方向。

实现：

- `Actor` 新增 `Direction? TelegraphDirection`；`EnemyTargeting.TelegraphDirection(run, enemy)` 取「敌人 → 最近玩家格（含身体节）」的主方向（同 X 取上下、同 Y 取左右，否则取差值绝对值更大的轴，正对角定为纵向）。
- `CombatConfig.EnemyChargeTurns`（默认 1，`Content/data/game.json` 的 `combat.enemyChargeTurns` 写 1，校验范围 1..5）；`MetaBoosts.Clone` 同步复制该字段。
- `EnvironmentPhase` 抽出 `StartCharge`（写剩余阶段、意图、预警方向）与 `ResolveCharge`（倒计时、出手、续蓄力）；`ApplyIntent` 的 Charge / Move / Attack 三条路径共用：移动后重新判定、出手后重新判定。出手一律先清 `TelegraphDirection`，落空不再起手。
- 表现层：`SpriteFactory.Arrow(palette.Background)` 在运行时用 `Texture2D` 画 16×16 白色 chevron（两条对称斜臂，质心在贴图中心），并带 1 像素背景色描边；`ActorAnimator.Render` 在敌人中心 `+ (0.9 * size)` 高度放置 `telegraph{enemyId}` 精灵，缩放 `0.7 * size`，按方向绕 Z 轴旋转 0/90/180/-90°，`sortingOrder=2`。chevron 的质心就是贴图中心，旋转围绕该中心，所以四个朝向都不需要额外沿方向轴补偿；不蓄力时该 id 不进 `_seen`，同一帧被禁用，不残留上一回合方向。
- HUD：`ui.combat.skip` 从「按 E 跳过回合 / E to skip turn」缩短为「E 跳过 / E skip」，并从状态行末尾移到第二行（敌人意图行）末尾；状态行只保留关卡 / HP / 回合 / 武器 / 行动。960×720 下不再裁切。
- 调试接口：`/state` 的 enemy 条目新增 `telegraph`（`up` / `down` / `left` / `right` / `null`）。
- 未改 `CombatView` 公开 API、关卡数据与 items。

新增/调整的检查（当前工作区全量 95 条；其中 3 条 `session.*` / `levels.body-rebuild-*` 来自并行落地的跨关身体任务，本任务净增 3 条：删 1 增 4）：

```
  PASS enemy.charge-one-telegraph-turn
  PASS enemy.charge-starts-after-move
  PASS boss.charge-one-telegraph-turn
  PASS enemy.charge-telegraph-direction
  PASS enemy.charge-rhythm-recharges-after-hit   （旧检查，按新节奏调整）
  PASS enemy.melee-hits-body-not-head             （旧检查，按新节奏调整）
  PASS enemy.body-death-drops-equipment           （旧检查，按新节奏调整）
  PASS enemy.ranged-targets-body-in-line          （旧检查，按新节奏调整）
  PASS enemy.bullet-moves-one-cell-per-turn       （旧检查，按新节奏调整）
  PASS combat.death-only-once                     （旧检查，按新节奏调整）
SELFTEST PASSED 95
```

- `enemy.charge-telegraph-direction`：四个正方向各起手一次，断言 `TelegraphDirection` 指向玩家；再让玩家移出射线，断言落空后为 `null`、蓄力清空、没有子弹。
- `enemy.charge-one-telegraph-turn`：相邻近战，第一个环境阶段 `ChargeRemaining == 1`、意图 Charge、不移动不伤害；下一个环境阶段立即造成 3 点伤害并当场续蓄力。
- `enemy.charge-starts-after-move`：用真实 `unit_sword` 行为树，敌人从两格外走一步进射程，断言同一环境阶段 `ChargeRemaining == 1`、`TelegraphDirection == Left`，下个阶段造成伤害。
- `boss.charge-one-telegraph-turn`：用真实 `unit_boss_a5` 行为树与 2×2 足迹，走一步后同阶段蓄力、下个阶段造成 4 点伤害。
- 被替换的旧检查：`enemy.charges-two-turns-then-fires`（两回合 E0/E1/E2 时序）删除，由上面三条新检查覆盖；`combat.death-only-once` 从「走三步后死亡」改为「两个环境阶段后死亡」。

反验（故意改坏 → 确认报错 → 改回 → 确认通过）：

| 改坏 | 报错 |
|---|---|
| `StartCharge` 不写 `TelegraphDirection` | `FAIL enemy.charge-one-telegraph-turn: telegraph null after the hit`；`FAIL enemy.charge-telegraph-direction: telegraph null, expected Left`；`FAIL enemy.charge-starts-after-move: telegraph null after moving`；`FAIL boss.charge-one-telegraph-turn: boss telegraph null`；`FAIL enemy.charge-rhythm-recharges-after-hit: telegraph not refreshed after the hit: null`（`SELFTEST FAILED 5`） |
| `StartCharge` 固定写 2（退回两回合） | `FAIL enemy.charge-one-telegraph-turn: charge 2 after the warning phase`；`FAIL enemy.charge-starts-after-move: charge 2 after moving into range`；`FAIL boss.charge-one-telegraph-turn: boss charge 2/Charge after moving into range`；`FAIL enemy.charge-telegraph-direction: charge 2 for expected Left` 等（`SELFTEST FAILED 10`） |
| 删掉 Move 分支里的移动后判定 | `FAIL enemy.charge-starts-after-move: charge 0 after moving into range`；`FAIL boss.charge-one-telegraph-turn: boss charge 0/Move after moving into range`（`SELFTEST FAILED 2`） |
| 出手前不清 `TelegraphDirection` | `FAIL enemy.charge-telegraph-direction: telegraph Left after a miss`（`SELFTEST FAILED 1`） |

验收命令：

```
dotnet build tools\ModelHarness\ModelHarness.csproj -v q --nologo
  已成功生成。 0 个警告 0 个错误

.\tools\run-game.ps1 --check
  check: 53 ui keys, languages: zh, en
  CHECK OK

.\tools\run-game.ps1 --selftest
  PASS enemy.charge-one-telegraph-turn
  PASS enemy.charge-starts-after-move
  PASS enemy.charge-telegraph-direction
  PASS boss.charge-one-telegraph-turn
  SELFTEST PASSED 95

.\tools\run-game.ps1 --simulate --runs 10（跑两次，输出逐字节一致）
  simulate: 10 runs, seed 12345..12354
    avg levels: 4.00 / 10   max level: 4
    skill skill.move: 340
    skill skill.charge: 20
    bt substream base seed: 12345
    avg kills: 5.00   avg turns: 54.00
    deaths: 10   total kills: 50
```

Unity batchmode 编译与离屏渲染：

```
.\tools\run-game.ps1 --shot board out\hud-960.png
  SHOT OK ...\out\hud-960.png 960x720 seed=12345 level=A-A1 screen=board
CompileScripts 结束，日志无 error CS
```

真实进程的 `/state` 与画面（`PlaySession.Start`，测试模式，端口 8899，pid=18648 与 `/pid` 一致）：

```
turn=1 enemy=(9,4) intent=move charge=0 telegraph=null
...
turn=6 enemy=(4,4) intent=move charge=0 telegraph=null
turn=7 enemy=(3,4) intent=charge charge=1 telegraph=left   ← 走一步进射程，同阶段起手
turn=8 head=2,4 hp=25 ... telegraph=left                   ← 下个环境阶段出手
...
```

验收反馈后的表现截图（960×720）：

- `out/hud-960.png`：状态行以「行动 1/1」结束，第二行「敌人：待机   E 跳过」完整可见，右侧不再裁切。
- `out/telegraph-four.png`：四个敌人分别按 Right / Left / Down / Up 蓄力，chevron 的视觉重心都贴在各自头顶中心；白色填充 + 背景色描边在粉色地板与白色网格线上仍清晰可辨。

注：该次改动时 `Documents/gdd/concept.md`、`combat-bullets.md`、`requirements-summary.md` 里还写着「两回合预警（E0/E1/E2）」的旧设计；2026-12-05 的 §44 文档统一已改为五阶段口径（E0→E1、无 E2），本节保留当时的历史记录。

## 41. 跨关携带规则下沉到 Model（RunCarry）+ 源码改写用例（2026-12-05）

跨关携带的规则（带哪些字段、如何归一化、冲突怎么处理）从 `Game/CombatSession` 下沉到纯 Model，测试侧不再需要编译任何 `Game/` 代码。

- 新增 `Assets/Model/Actors/RunCarry.cs`，替代原来的 `BodyCarry`（源码与 `.meta` 一并删除；第 39 节里的 `BodyCarry.Capture` / `BodyCarry.Rebuild` 现在分别是 `RunCarry.Capture` / `RunCarry.Rebuild`）：
  - 字段：蛇头 HP、总长度（头 + 节）、每节装备 id；
  - `Capture(Actor)` 从当前 `Player` 与 `Body` 整体拍快照；
  - 构造时归一化：长度 < 1 按 1；装备数组固定为“长度 - 1”，多裁少补 null；HP < 0 钳到 0；装备允许重复、允许 null；
  - 不做“旧快照 + 当前玩家”的合并：每次过关重新 `Capture`，当前状态整体覆盖旧快照，因此没有“只补空位”的冲突分支；
  - `Rebuild(...)` 保留原有的“身后一排 + 靠墙回退”重建规则。
- `Game/CombatSession.cs` 只做接线：`_carry = RunCarry.Capture(Run.Player)`，`LoadIndex` 传 `_carry?.Hp / BodyLength / Equipment`；行为（长度、装备、HP、回满）与改造前一致。
- `Model/Runs/CombatSimulator.cs` 同步改用 `RunCarry`，模拟器回血也写回快照，`--simulate` 数值不变。
- `tools/ModelHarness/ModelHarness.csproj` 删除 `Assets/Game/CombatSession.cs` 的 `<Compile>` 条目，顶部加硬约束注释；工程内不再有 `Game/` 或 `Screens/` 路径。
- `SessionTests.cs` 改为纯 Model：`carry.capture-takes-hp-length-equipment`、`carry.normalize-length-and-equipment`、`carry.normalize-hp-clamped`、`carry.rebuild-keeps-segments-on-floor`；自检 95 → 96 条。

反向验证：`cmd /c tools\test-checks.cmd` 新增源码改写用例 `carry-drops-equipment-detected`。它把 `Assets/Model`、`Packages/com.rougelike.core/Runtime`、`tools/ModelHarness`（排除 bin/obj）、`Content` 复制到系统临时目录，把 `RunCarry.Capture` 里复制装备 id 的那行改成 `equipment[i] = null;`，跑临时副本的 `--selftest`，断言退出码非 0 且输出点名装备检查；`finally` 清理临时目录。

```
  FAIL carry.capture-takes-hp-length-equipment: segment 0 equipment '', expected eq_spikes
  PASS carry.normalize-length-and-equipment
  PASS carry.normalize-hp-clamped
  PASS carry.rebuild-keeps-segments-on-floor
SELFTEST FAILED 1 (passed 95)

[PASS] carry-drops-equipment-detected   file=Assets/Model/Actors/RunCarry.cs  expect='carry.capture-takes-hp-length-equipment' exit=1
TEST-CHECKS OK (13 cases)
```

验收：`dotnet build` 0 error；`--check` `CHECK OK`；`--selftest` `SELFTEST PASSED 96`；`--simulate --runs 10` 两次逐字一致，avg levels 4.00 / max 4 / kills 5.00 / turns 54.00 / deaths 10，与基线一致。

## 42. 战斗节奏：半速移动 + 攻击后摇 + 战斗事件（2026-12-05）

本砖只改纯 Model、`Content/data` 与检查，不动 `Assets/Screens`、关卡地图与道具数值。

### 42.1 规则

1. 删除“反应”概念，不再新增 reaction 字段。是否起手完全由“本回合是否真正走了一格”决定：
   - 站定且能打到玩家 → 当回合起手蓄力；
   - 刚走完一格进入射程 → 当回合不蓄力，下一回合站定才起手。
2. 移速改为数据字段 `moveSpeed`（double，默认 1.0），Model 使用移动点数累加器：
   每环境阶段 `MovePoints = min(1, MovePoints + MoveSpeed)`，攒满 1 才走一格并扣 1；
   只有真正改变位置才把本回合标记为“移动过”。点数上限 1 是为了避免蓄力/后摇期间囤出多步。
3. 出手（命中或落空）后进入后摇：`RecoverTurns = recovery`，之后每个环境阶段
   检查到 `RecoverTurns > 0` 就递减并待机；因此 recovery N 恰好是 N 个环境阶段。
   后摇期间不移动、不蓄力、不因受击而重置，预警方向保持 null；计数归零后的下一个阶段才恢复决策。
   取消旧的“出手后仍能打到就立刻续蓄力”。
4. `CombatTurnResult` 新增只读 `Events`；`Move()` 产生 `Move`，`Wait()` 产生 `Wait`，
   其余事件按实际结算顺序追加（玩家攻击 → 玩家开火 → 敌人攻击 → 敌弹命中）。
   事件只带 id、格子、伤害量，不带任何动画/材质信息。既有字段（Moved/Attacked/
   EnemyKilled/DamageToEnemy/DamageToPlayer/ShotsFired/Turn/Status）保持原义。

### 42.2 `units.json` 最终字段

| id | moveSpeed | recovery | 说明 |
|---|---|---|---|
| `unit_sword` | 0.5 | 2 | 两回合走一格，出手后 2 阶段后摇 |
| `unit_bow` | 0.5 | 1 | 两回合走一格，出手后 1 阶段后摇 |
| `unit_boss_a5` | 1.0 | 3 | 每回合走一格，出手后 3 阶段后摇 |
| `unit_boss_b5` | 1.0 | 3 | 每回合走一格，出手后 3 阶段后摇 |

默认值：`moveSpeed` 缺省 1.0，`recovery` 缺省 0；校验范围 `0 < moveSpeed <= 4`、`0 <= recovery <= 10`。
`UnitDatabase` 与 `ContentValidator` 都解析并校验这两个字段；`LevelBuilder` 把它们写进
`Actor.MoveSpeed` / `Actor.Recovery`。`EnemyIntent` 末尾新增 `Recover`，HUD 文案 key
`ui.intent.recover`（后摇/recovering），`/state` 的 `intent` 自动输出 `recover`，
行为树谓词新增 `recovering`。

### 42.3 新增 / 改写检查

`--selftest` 从 96 条增至 105 条（新增 9 条，另改写 4 条旧节奏检查）：

```
PASS units.move-speed-and-recovery-from-data
PASS enemy.half-speed-moves-every-other-turn
PASS enemy.charge-when-stationary-in-range
PASS enemy.recovery-blocks-after-attack
PASS enemy.recovery-from-miss
PASS enemy.recovery-clears-telegraph
PASS boss.recovery-three-turns
PASS combat.events-move-and-wait
PASS combat.events-order-and-kinds
```

改写：`enemy.charge-one-telegraph-turn`（出手后断言进入后摇，不再断言当场续蓄力）、
`enemy.no-charge-after-moving-into-range`（原 `enemy.charge-starts-after-move`）、
`enemy.charge-rhythm-recovers-after-hit`（原 `enemy.charge-rhythm-recharges-after-hit`）、
`boss.charge-one-telegraph-turn`（走进射程当回合不蓄力，站定后才蓄力）。

### 42.4 验收输出

```
> dotnet build tools\ModelHarness\ModelHarness.csproj -v q --nologo
已成功生成。
    0 个警告
    0 个错误

> .\tools\run-game.ps1 --check
check: 54 ui keys, languages: zh, en
CHECK OK

> .\tools\run-game.ps1 --selftest
...
SELFTEST PASSED 105
```

`--simulate --runs 10` 改动前后对比（种子 12345，连续两次输出逐字一致）：

```
改动前：
  avg levels: 4.00 / 10   max level: 4
  avg kills: 5.00   avg turns: 54.00
  deaths: 10   total kills: 50
  skill skill.move: 340   skill skill.charge: 20

改动后：
  avg levels: 9.00 / 10   max level: 9
  avg kills: 13.00   avg turns: 149.00
  deaths: 10   total kills: 130
  skill skill.move: 1150   skill skill.charge: 390
```

平均关卡 4.00 → 9.00，平均击杀 5.00 → 13.00，平均回合 54 → 149。变化符合预期：
小怪移速减半、后摇期间不再行动、且取消了“出手后立刻续蓄力”，玩家在场上的存活时间变长；
10 局都推进到第 10 关（B5）并在那里结束，没有出现清空全部章节的局。

### 42.5 反向验证

`cmd /c tools\test-checks.cmd` 从 13 条扩到 19 条，新增：

- 数据校验：`unit-bad-move-speed`（0.5 → 0，`--validate` 报 `moveSpeed must be`）、
  `unit-bad-recovery`（2 → -1，报 `recovery must be`）。
- 源码改写：`recovery-broken-detected`（`BeginRecovery` 的 `RecoverTurns` 改 0，
  断言 `enemy.recovery-blocks-after-attack` 报错）、`half-speed-broken-detected`
  （累加器直接置 1，断言 `enemy.half-speed-moves-every-other-turn` 报错）、
  `move-turn-charges-detected`（移动分支无论是否走成一律 `StartCharge`，断言
  `enemy.no-charge-after-moving-into-range` 报错）、`enemy-attack-event-missing-detected`
  （删掉 FireEnemyWeapon 的 Attack 事件，断言 `combat.events-order-and-kinds` 报错）。

```
[PASS] unit-bad-move-speed              file=data/units.json        expect='moveSpeed must be'
[PASS] unit-bad-recovery                file=data/units.json        expect='recovery must be'
[PASS] recovery-broken-detected         file=Assets/Model/Levels/EnvironmentPhase.cs expect='enemy.recovery-blocks-after-attack' exit=1
[PASS] half-speed-broken-detected       file=Assets/Model/Levels/EnvironmentPhase.cs expect='enemy.half-speed-moves-every-other-turn' exit=1
[PASS] move-turn-charges-detected       file=Assets/Model/Levels/EnvironmentPhase.cs expect='enemy.no-charge-after-moving-into-range' exit=1
[PASS] enemy-attack-event-missing-detected file=Assets/Model/Levels/EnvironmentPhase.cs expect='combat.events-order-and-kinds' exit=1
TEST-CHECKS OK (19 cases)
```

### 42.6 半速移动 + 后摇 + 事件顺序说明

- 半速移动：`unit_sword` / `unit_bow` 每阶段只攒 0.5 点，第一回合 0.5 原地不动、
  第二回合 1.0 走一格并扣到 0。蓄力/后摇阶段点数封顶 1，不会把等待期存成额外步数。
- 后摇：出手后先清预警，再写 `RecoverTurns = recovery`，例如剑士为 2。
  接下来两个环境阶段都在开头递减并待机（2→1、1→0），第 3 个阶段才重新决策；
  Boss 为 3 个阶段。受击只会扣 HP，不改变 `RecoverTurns`，因此“打不断”。
- 事件顺序：`RunEnvironmentPhase` 的真实顺序是 玩家动作 → 玩家武器开火 →
  玩家子弹推进 → 所有敌人行动 → 敌弹推进；`CombatEvent` 按同一顺序追加，
  所以检查里看到的顺序就是结算顺序。玩家子弹命中排在敌人行动之前，
  “玩家开火 → 敌人攻击”之间允许夹着玩家子弹的 Hit；敌弹命中固定在本回合最后。
## 43. 敌人信息 UI 与战斗表现（2026-12-05）

- 敌人方格顶部血条 + 方格中心 `HP:x/y`（Boss 用 2×2 足迹中心；文案走 `ui.enemy.hp`，中英齐全）；
- 预警箭头从头顶移到方格中心偏上（alpha 0.6，排序在血条之上、数字之下）；
- 消费 `CombatEvent`：`Attack` → 攻击者向目标突进 0.25 格并缩放；`Hit` → 目标闪白 0.12s + 抖动 0.15s + 伤害数字；`ShotFired` → 玩家/敌人弹道 0.14s；`Death` → 隐藏血条；
- 玩家攻击时蛇头与所有身体节一起位移；玩家受击按命中的头/身体节闪白；
- 事件顺序即结算顺序，View 不修改任何 Model 状态；`IsAnimating` 覆盖反馈动画，输入仍按原缓冲规则。

验收：

```
check     CHECK OK（55 ui keys）
selftest  SELFTEST PASSED 105
test-checks TEST-CHECKS OK (19 cases)
simulate  10 runs: avg levels 9.00/10, kills 13.00, turns 149.00，两次输出一致
compile   0 error
shot      out\combat-ui.png / out\combat-boss.png 可见血条与居中 HP
smoke     SMOKE OK turn=2
```

截图：`out\combat-ui.png`（1×1 敌人居中 HP）、`out\combat-boss.png`（Boss 2×2 居中 HP）。

## 44. 回合五阶段文档统一（2026-12-05）

本轮**只改文档**：`Documents/gdd/*.md`、`AGENTS.md`、`Documents/engineering/verification.md`；未改代码、`Content/`、场景或数据，未执行 `git commit`。因此本节不贴代码验证输出。

### 44.1 修改文件与关键点

| 文件 | 关键修改 |
|---|---|
| `Documents/gdd/concept.md` | 已确认表新增 2026-12-05「回合统一为五阶段」决策；新增「回合五阶段（2026-12-05 统一口径）」小节（五阶段表 + 配套规则）；旧的「两段式」「E0/E1/E2」「500 格/秒」「出手后立刻续蓄力」「真·实时」标删除线并注明作废；R1–R3 从「未实现」改为「以五阶段为准」 |
| `Documents/gdd/combat-bullets.md` | 头部状态改为已实现、以五阶段为准；§1 状态机改为 E0→E1（无 E2）+ 后摇 + 移动进范围当回合不蓄力；§2 标题与流程改为「玩家阶段结束、怪物阶段之前发射」；§3/§8 改为玩家 10 格/回合、敌人 1 格/回合，删除实时飞行阶段；§2.6 补 `playerCellsPerTurn` |
| `Documents/gdd/requirements-summary.md` | 顶部标「2026-12-05 起以回合五阶段为准」；§4 新增 4.0 五阶段表，修正 4.1/4.2/4.4/4.5/4.6；§6 修正 6.1/6.2/6.4/6.5，新增 6.11（后摇）/6.12（移速）/6.13（预警位置） |
| `Documents/gdd/gdd-tables.md` | `bulletSpeed` 改为表现速度；新增 `playerCellsPerTurn`（玩家 10 格/回合，敌人 1 格/回合） |
| `Documents/gdd/open-questions.md` | 已答 7/14/17/34 与缺口表 5/6 标注 2026-12-05 五阶段修订，旧答案划删除线 |
| `AGENTS.md` | 硬约定之后、验证命令之前新增「回合五阶段（2026-12-05 统一）」表（阶段/执行者/内容/注意）+ 配套细则；进度表新增第 40 行；拍板记录补一条 |
| `Documents/engineering/verification.md` | 新增本节；§40 末尾「GDD 待同步」的旧注改为指向本节 |

### 44.2 统一后的口径

1. 开始阶段：状态/buff 计时、行动点重置、回合开始触发（持续伤害/治疗、增援、机关）。
2. 玩家阶段：每点行动点执行一次移动/撞击/拾取，即时结算；耗尽后玩家武器自动开火、玩家子弹推进 10 格/回合。
3. 怪物阶段：敌人逐个决策、蓄力/移动/出手，伤害即时结算；不处理敌弹。
4. 环境阶段：敌弹推进 1 格/回合，以及陷阱/毒雾/增援（当前版本只有敌弹）。
5. 结算与回合结束：死亡/清层/传送门/金币 → 武器冷却 -1 → 身体回血 → 回合 +1 → 下一回合开始（行动点重置属于开始阶段）。

配套：蓄力 E0→E1（无 E2）；移动进范围当回合不蓄力；后摇近战 2/远程 1/Boss 3 个环境阶段；小怪 0.5 格/回合、Boss 1 格/回合；玩家武器在玩家阶段结束、怪物阶段之前开火；`Attack`/`Hit`/`Death`/`ShotFired` 事件驱动表现，Model 不感知动画时长。

### 44.3 旧口径残留 grep

命令：

```powershell
Select-String -Path AGENTS.md,Documents\gdd\*.md -Pattern 'E2|500 格/秒|两段式|立刻续蓄力|回合结束自动发射'
```

结果与判读：

- 命中项全部是**显式作废/否定**语句：如「没有 E2」「旧稿……作废」「不是 500 格/秒」「不再『立刻续蓄力』」，没有把旧规则当现行规则陈述。
- `concept.md` 的「已作废」列表保留原文 + 删除线 + 作废日期，满足「保留历史记录但明确 superseded」。
- `verification.md` 的 §13、§36、§40、§42 是当时的验证记录，保留「E0/E1/E2」「续蓄力」等历史描述；现行口径以本节与相关五阶段文档为准。
- GDD 与 `AGENTS.md` 中不再有「500 格/秒」作为现行子弹速度；现行写法统一为「玩家 10 格/回合、敌人 1 格/回合」。

> 注：`Assets/Model/Weapons/BulletResolver.cs` 的注释仍写「约 500 格/秒」，属于本轮不允许改的代码文件；文档侧已按五阶段口径改写，待代码重构时一并清理。

## 45. 身体节按自身防御吃近战伤害（2026-12-05）

问题：近战敌人打身体节时沿用了 `enemy.DamageAgainst(_run.Player)`，把蛇头防御也减掉了。身体节没有防御字段（等价于 0），结果攻击 2 的敌人打身体只掉 1 血；再叠加每回合 0.5 回血，8 血身体要挨 16 下才消失，体感是「打了好久身子都不消失」。

修复（只改 `Assets/Model/Levels/EnvironmentPhase.cs`，不动 Screens / 关卡 / 道具）：

| 命中目标 | 公式 | 说明 |
|---|---|---|
| 蛇头 | `enemy.DamageAgainst(_run.Player)` | 原规则不变：减玩家防御、最低 1 点 |
| 身体节（近战） | `Math.Max(1, enemy.EffectiveAttack)` | 身体节无防御（等价 0），不再减蛇头防御，保留最低 1 点 |
| 身体节（敌弹） | `bullet.Damage` | 原本就不减防御，本次只补注释确认 |

不改：`combat.segmentHp = 8`、`combat.regenPerTurn = 0.5`、死亡掉落与补位（`RemoveDead`）逻辑。

### 45.1 新增 / 调整的检查

`--selftest` 105 → 108：

```
  PASS enemy.body-absorbs-bullet           （旧检查加强：玩家防御 1，子弹 3 点仍打满 3 点）
  PASS enemy.body-takes-full-attack        （新：攻击 2、防御 1，近战打身体掉 2 不是 1）
  PASS enemy.head-still-uses-defense       （新：同样数值打头仍按防御只掉 1）
  PASS player.body-dies-after-eight-damage （新：身体节累计 8 伤害后从 Body.Segments 移除）
SELFTEST PASSED 108
```

- `enemy.body-takes-full-attack`：蛇头 (2,2)、身体节 (3,2)、敌人 (4,2) 只贴身体；先 `Wait()` 起手、再 `Wait()` 出手，断言 `DamageToPlayer == 2`、身体节 8 → 6、蛇头满血。
- `enemy.head-still-uses-defense`：敌人贴蛇头，同样的 2 攻 / 1 防，断言伤害 1、蛇头 10 → 9。
- `player.body-dies-after-eight-damage`：敌人每次 2 点、连续 4 次共 8 点，中途断言身体节 6/4/2 的血量，第 4 次后断言 `Body.Count == 0`；走的是 `FireEnemyWeapon → SnakeBody.DamageAt → RemoveDead` 正式路径。
- `enemy.body-absorbs-bullet`：玩家防御 1 时子弹 3 点仍打掉身体 3 点，锁住「敌弹不减防御」。

### 45.2 反向验证（故意改坏 → 报错 → 改回）

| 改坏 | 报错 |
|---|---|
| 身体伤害改回 `enemy.DamageAgainst(_run.Player)` | `FAIL enemy.body-takes-full-attack: body damage 1, expected 2`（`SELFTEST FAILED 1`） |
| 蛇头伤害改成不减防御 | `FAIL enemy.head-still-uses-defense: head damage 2, expected 1`（`SELFTEST FAILED 1`） |
| 近战打身体后不调用 `RemoveDead()` | `FAIL player.body-dies-after-eight-damage: segment still present (hp 0) after 8 damage`；`FAIL enemy.body-death-drops-equipment: body count 1`（`SELFTEST FAILED 2`） |
| 敌弹伤害改成减玩家防御 | `FAIL enemy.body-absorbs-bullet: segment hp 6, expected 5 (bullet must ignore defense)`（`SELFTEST FAILED 1`） |

### 45.3 验收输出

```
.\tools\run-game.ps1 --check
  check: 55 ui keys, languages: zh, en
  CHECK OK

.\tools\run-game.ps1 --selftest
  PASS enemy.body-absorbs-bullet
  PASS enemy.body-takes-full-attack
  PASS enemy.head-still-uses-defense
  PASS player.body-dies-after-eight-damage
  SELFTEST PASSED 108

.\tools\run-game.ps1 --simulate --runs 10（跑两次，输出逐字一致）
  simulate: 10 runs, seed 12345..12354
    avg levels: 7.00 / 10   max level: 7
    skill skill.move: 840
    skill skill.charge: 370
    bt substream base seed: 12345
    avg kills: 13.00   avg turns: 133.00
    deaths: 10   total kills: 130
```

模拟数值与改动前逐字一致（avg levels 7.00 / kills 13.00 / turns 133.00 / deaths 10）。原因不是修复没生效，而是贪心模拟玩家始终用蛇头贴身：临时在身体受伤分支加计数后跑 `--simulate --runs 10` 与 `--simulate --runs 100 --seed 1`，身体节近战命中次数都是 **0**；敌弹本来就不减防御，所以模拟路径没有覆盖这处改动。真实玩家侧身把身体节让给敌人时才会触发，该路径由上面三条新检查覆盖。

### 45.4 数值观察（未改数值）

按当前数据（剑士每 4 个环境阶段出手一次、身体每回合回 0.5）：改前每刀 1 点 < 两次出手之间回血 2 点，身体节面对单只剑士永远打不死；改后每刀 2 点 = 回血 2 点，单只剑士仍刚好打平，只有多个敌人叠加命中或更密集的攻击节奏才会让身体节真正掉血。要彻底解决「身子一直不消失」，需要另调 `regenPerTurn`、后摇或 `segmentHp`；本轮按要求未动这三项。
## 46. 鼠标悬停调试工具（2026-12-05）

- `Assets/Screens/DebugHoverTooltip.cs`：Screens 层只负责“给 RunState + 格子 + 锚点，画信息框”；整文件 `#if UNITY_EDITOR || DEVELOPMENT_BUILD`。
- `GameBootstrap`：读鼠标世界坐标 → 格子，`F1` 切换，开场/切关/商店面板时自动隐藏；输入与开关留在 Game 层。
- `ShotTool`：新增 `--shot hover`，强制指向 A1 敌人格，便于截图回归。
- 悬停优先级：蛇头 → 身体节（最靠头）→ 敌人（含 Boss 足迹）→ 拾取物 → 传送门。
- 信息：HP、位置、朝向、武器/冷却、意图/蓄力/后摇/预警、装备、道具名、传送门位置。
- 文案：新增 20 条 `ui.debug.*`（中英齐全），`--check` 现在 75 个 key。

验证：compile 0 / check OK（75 key）/ selftest 108 / test-checks 19 / simulate 两次一致 / `--shot hover` OK / smoke OK。截图：`out\hover.png`。

## 47. 统一数值表 + 同步脚本（2026-12-05，已被 §49 取代）

> 本节记录单张 	uning.csv 的旧版本；现行结构是 Content/data/tuning/ 下 7 张宽表，见 §49。

新增 `Content/data/tuning.csv`（UTF-8 BOM 长表）与 `tools/tuning.ps1`；JSON 仍是运行时数据，`--check` 先校验 CSV 与 JSON 一致。未改 Model / 关卡 / 行为树。

### 47.1 文件与表结构

| 文件 | 说明 |
|---|---|
| `Content/data/tuning.csv` | 90 行数据（含表头 91 行）；`combat 16 / unit 18 / weapon 9 / item 3 / equipment 4 / progression 39 / unlock 1` |
| `tools/tuning.ps1` | `-Export` / `-Apply` / `-Verify`（默认）；校验失败退出 1，用法错误退出 2 |
| `tools/lib/tuning-common.ps1` | 表结构、默认中文 note、通用校验小工具 |
| `tools/lib/tuning-json.ps1` | JSON 读写（2 空格缩进、UTF-8、中文不转义、保留 CSV 未覆盖字段） |
| `tools/lib/tuning-csv.ps1` | CSV 导出、读取与逐行校验 |
| `tools/run-game.ps1` | `--check` 最前面调用 `tuning.ps1 -Verify`（CSV 存在时） |
| `AGENTS.md` | 新增「数值总表」小节（用法、编辑流程、表外字段） |

表头固定 `category,id,field,value,note`。`unit_sword` / `unit_bow` 没有 `hp` / `attack` 覆写，表里也没有这两行；武器只导出实际存在的字段（`wp_sword` 没有 `bulletCount / pierce / playerCellsPerTurn`）。`progression` 的价格是 `price1..priceN`，条数必须等于 `maxLevel`。

### 47.2 `-Export` 与 BOM

```
.\tools\tuning.ps1 -Export
tuning: exported 90 rows to Content\data\tuning.csv
```

- `tuning.csv` 前 3 字节：`EF BB BF`（UTF-8 BOM，Excel 打开中文不乱码）。
- `Get-Content`：`lines=91 data=90`；`Import-Csv`：`imported=90`。
- `note` 全部有中文；把 `combat//playerHp` 的 note 改成 `自定义说明，含逗号` 后再 `-Export`，note 原样保留，`-Verify` 仍 `TUNING OK (90 rows)`。

### 47.3 `-Apply` 与逐字段一致性

```
.\tools\tuning.ps1 -Apply
tuning: applied 90 rows; running --check...
TUNING OK (90 rows)
check: 75 ui keys, languages: zh, en
CHECK OK
tuning: APPLY OK (90 rows)
```

写回前后对 `game.json / units.json / weapons.json / items.json / equipment.json / progression.json` 做递归逐字段比较，无任何差异；只有 `units.json` 的 4 空格缩进变成 2 空格（允许的格式重排）。`game.json` 文本未变，`prices` 标量数组保持单行。另用临时对象调用同一写盘函数验证：中文原样输出（`"nameKey": "剑士"`，无 `\uXXXX`），缩进 2 空格。

失败传播也验过：CSV 把 `playerHp` 改成 `1000` → `-Apply` 输出 `combat.playerHp must be 1..999 (got 1000)` / `CHECK FAILED (1 errors)`，APPLY 退出 1；改回 `26` 再 `-Apply` 恢复 `CHECK OK`。

### 47.4 改一个值

CSV 里 `combat,,playerHp,26` 改成 `27` → `-Apply`：

```
tuning: applied 90 rows; running --check...
TUNING OK (90 rows)
CHECK OK
tuning: APPLY OK (90 rows)
game.json: "playerHp": 27
```

改回 `26` 再 `-Apply`：`"playerHp": 26`，同样 `TUNING OK` / `CHECK OK`。

### 47.5 手改 JSON 必须被抓到

不跑 `-Apply`，直接把 `game.json` 的 `playerHp` 改成 `28`：

```
.\tools\tuning.ps1 -Verify
MISMATCH combat//playerHp: csv=26 json=28
TUNING FAILED (1 mismatches)
exit=1

.\tools\run-game.ps1 --check
MISMATCH combat//playerHp: csv=26 json=28
TUNING FAILED (1 mismatches)
FAIL: tuning.csv 与 JSON 不一致；先改 CSV 再运行 .\tools\tuning.ps1 -Apply
exit=1
```

`--check` 在编译/跑 dotnet 之前就退出。改回 `26` 后 `TUNING OK (90 rows)`、exit 0。

### 47.6 反向用例（故意改坏 → 报错 → 改回）

每例只改 CSV 一行，跑 `.\tools\tuning.ps1 -Verify`，断言退出 1，然后恢复原 CSV。

| 改坏 | 报错 | 退出码 |
|---|---|---|
| `combat` → `combatx` | `ERROR: 未知 category 'combatx'（合法值：combat, unit, weapon, item, equipment, progression, unlock）` | 1 |
| `unit_sword` → `unit_nope` | `ERROR: 未知 id unit/unit_nope` | 1 |
| `playerHp` → `playerHpX` | `ERROR: 未知字段 combat//playerHpX` | 1 |
| `26` → `abc` | `ERROR: 字段 combat//playerHp 需要数字，CSV 里是 'abc'` | 1 |
| `26` → `26.5` | `ERROR: 字段 combat//playerHp 必须是整数，CSV 里是 '26.5'` | 1 |
| `price2` → `price12` | `ERROR: progression/hp: 价格编号不连续（第 2 个是 price3）` | 1 |

恢复后全部回到 `TUNING OK (90 rows)`。

另外验证 `maxLevel` 与价格数组联动：`hp.maxLevel` 10→11、补 `price11,65` → `-Apply` 写回 91 行，`hp.maxLevel=11 prices=11 last=65`，`CHECK OK`；恢复后回到 90 行、`maxLevel=10 prices=10 last=60`。

### 47.7 全量验收

```
.\tools\run-game.ps1 --check
TUNING OK (90 rows)
check: 75 ui keys, languages: zh, en
CHECK OK

.\tools\run-game.ps1 --selftest
SELFTEST PASSED 108

.\tools\run-game.ps1 --simulate --runs 10（跑两次）
simulate: 10 runs, seed 12345..12354
  avg levels: 7.00 / 10   max level: 7
  skill skill.move: 840
  skill skill.charge: 370
  bt substream base seed: 12345
  avg kills: 13.00   avg turns: 133.00
  deaths: 10   total kills: 130
```

两次模拟输出文件 SHA256 均为 `F7F8776C43BAC368AA5E34783D9218F12F36BD3772802EFC151F872B8B42EBB8`，逐字一致；数值与改动前基线一致。

## 48. 角色基础属性 + 优先级 StatModifier（2026-12-05）

为角色概念预留纯 Model 的六项基础属性与可扩展 modifier 管线，并把局外成长接到管线最末端（Priority = 1000）。未改 Content 数值、Screens、UI；未 git commit。

### 48.1 文件

| 文件 | 说明 |
|---|---|
| `Assets/Model/Characters/CharacterStat.cs` | `MaxHp / Attack / Defense / Move / BodyLength / SegmentHp` 枚举 |
| `Assets/Model/Characters/CharacterStats.cs` | 不可变值对象：6 个 int（默认 0）、`Get` / `With` / 相等性 |
| `Assets/Model/Characters/StatModifier.cs` | `Stat / Flat / Percent / Priority / Source`，不可变 + `Clone` |
| `Assets/Model/Characters/CharacterSheet.cs` | `Add` / `Resolve` / 只读 `Modifiers`；稳定插入、按优先级结算 |
| `Assets/Model/Progression/MetaBoosts.cs` | 删除 `switch`，改走 `CreateSheet` + `Resolve`；`MetaBoostPriority = 1000` |
| `Assets/Model/Characters.meta`、4 个 `*.cs.meta` | Unity 资源登记（新 GUID） |
| `tools/ModelHarness/Tests/CharacterTests.cs` | 6 条新检查，含冻结旧 switch 的等价性对照 |
| `tools/ModelHarness/SelfTest.cs` | 注册 `CharacterTests()` |

### 48.2 公式与接入

- 对每个属性：`value = round((base + ΣFlat) * (1 + ΣPercent))`。
- `round` 为四舍五入（`MidpointRounding.AwayFromZero`）：`16.5 → 17`，避免 C# 默认银行家舍入。
- 下限：`MaxHp / Move / BodyLength / SegmentHp ≥ 1`；`Attack / Defense ≥ 0`（防御的合理下限是 0，负向修正不会把 0 变成负数）。
- 顺序：Priority 升序（数值大者最后），同优先级严格按 `Add` 顺序稳定；只读 `Modifiers` 按该顺序暴露，供以后 UI 显示来源。
- 当前公式分别对 Flat 与 Percent 求和，顺序不改变数值；顺序保留给将来的分层规则。
- `MetaBoosts`：`Flat = perLevel * (level / levelsPerStep)`（`levelsPerStep <= 0` 时取 `level`），`Priority = 1000`，`Source = upgrade.Id`；`attackRange` 仍跳过，不生成 modifier；其余 `GameConfig` 字段复制逻辑不变。

### 48.3 新增检查与输出

```
  PASS character.base-stats-resolve
  PASS character.flat-modifier-adds
  PASS character.percent-modifier
  PASS character.priority-order-is-stable
  PASS character.negative-modifiers-clamp
  PASS character.meta-boost-is-highest-priority
SELFTEST PASSED 114
```

`character.meta-boost-is-highest-priority` 用真实 `progression.json` 条目（hp 3 级、atk 4 级、def 2 级、bodyLength 2 级、attackRange 2 级）跑一遍：生成 4 条 modifier（hp +6、atk +2、def +0（2/3 不足一步）、bodyLength +2），优先级全部 1000，`attackRange` 不生成；结算结果 `32/4/1/1/4/8` 与冻结的旧 switch 实现逐字段一致（`GameConfig` 全部字段 + `CombatConfig` 16 个字段）。自检总数 108 → 114。

### 48.4 反向验证（故意改坏 → 报错 → 改回 → 通过）

| 改坏 | 报错 |
|---|---|
| `Resolve` 的 MaxHp 额外 `+ 1` | `FAIL character.base-stats-resolve: resolved 27/2/1/1/2/8` |
| `flat += modifier.Flat;` → `flat += 0;` | `FAIL character.flat-modifier-adds: attack 2, expected 7` |
| `percent += modifier.Percent;` → `percent += 0f;` | `FAIL character.percent-modifier: attack 15, expected 17` |
| 稳定插入条件改成永假 | `FAIL character.priority-order-is-stable: order late,early-a,early-b` |
| `priority: MetaBoostPriority` → `priority: 0` | `FAIL character.meta-boost-is-highest-priority: hp priority 0, expected 1000` |
| 去掉下限截断（`return rounded;`） | `FAIL character.negative-modifiers-clamp: hp -95, expected floor 1` |

每例改完立即恢复；恢复后重跑 `SELFTEST PASSED 114`。

### 48.5 全量验收

```
dotnet build tools\ModelHarness\ModelHarness.csproj -v q --nologo
    0 个警告
    0 个错误

--check
check: 88 ui keys, languages: zh, en
CHECK OK

--selftest
SELFTEST PASSED 114

--simulate --runs 10（跑两次）
simulate: 10 runs, seed 12345..12354
  avg levels: 7.00 / 10   max level: 7
  skill skill.move: 840
  skill skill.charge: 370
  bt substream base seed: 12345
  avg kills: 13.00   avg turns: 133.00
  deaths: 10   total kills: 130

cmd /c tools\test-checks.cmd
TEST-CHECKS OK (19 cases)
```

两次模拟输出文件 SHA256 均为 `F7F8776C43BAC368AA5E34783D9218F12F36BD3772802EFC151F872B8B42EBB8`，与改动前记录逐字一致。

## 49. 七张数值宽表（2026-12-05）

把 `Content/data/tuning.csv` 长表拆成 `Content/data/tuning/` 下的 7 张宽表，重写 `tools/tuning.ps1`；JSON 仍是运行时数据，未改 Model / Screens / 关卡 / 行为树。旧 `Content/data/tuning.csv` 已删除。

### 48.1 文件与表结构

| 文件 | 列 | 数据行 |
|---|---|---|
| `characters.csv` | `id,nameKey,descKey,icon,hp,attack,defense,move,bodyLength,segmentHp,startingWeapon` | 1 |
| `units.csv` | `id,nameKey,descKey,icon,hp,attack,weapon,size,moveSpeed,recovery,behavior` | 4 |
| `weapons.csv` | `id,nameKey,descKey,icon,kind,damage,cooldown,range,firePattern,bulletCount,bulletType,pierce,playerCellsPerTurn` | 2 |
| `items.csv` | `id,nameKey,descKey,icon,kind,amount,durationTurns` | 3 |
| `equipment.csv` | `id,nameKey,descKey,icon,attack,defense` | 2 |
| `global.csv` | `id,enemyHp,enemyAttack,enemyDefense,enemyMove,enemyGold,enemyChargeTurns,bossHp,bossAttack,regenPerTurn` | 1 |
| `progression.csv` | `id,type,nameKey,descKey,icon,cost,currency` | 1 |

合计 7 张表、14 行数据。`characters.csv` 只有 `default` 一行；`global.csv` 只有 `default` 一行；`progression.csv` 当前只有 `wp_bow,weapon,weapon.bow,weapon.bow.desc,,50,metaGold`。7 个文件前 3 字节均为 `EF BB BF`（UTF-8 BOM）。

### 48.2 `-Export`

```
.\tools\tuning.ps1 -Export
tuning: exported characters.csv (1 rows x 11 columns)
tuning: exported units.csv (4 rows x 11 columns)
tuning: exported weapons.csv (2 rows x 13 columns)
tuning: exported items.csv (3 rows x 7 columns)
tuning: exported equipment.csv (2 rows x 6 columns)
tuning: exported global.csv (1 rows x 10 columns)
tuning: exported progression.csv (1 rows x 7 columns)
tuning: exported 7 tables, 14 data rows to Content\data\tuning
tuning: export self-check OK
```

`progression.csv` 的 `type/nameKey/descKey` 从 `unlockPrices` + `weapons.json` 推导；描述缺失时回落到 `weapon.bow.desc`。连续两次 `-Export` 的 7 个 CSV SHA256 完全相同。

### 48.3 `-Apply` 与逐字段一致

```
.\tools\tuning.ps1 -Apply
progression: skipped (catalog not wired yet)
tuning: applied 13 rows; running --check...
progression: format OK (catalog not wired yet)
TUNING OK (7 tables, 14 rows)
check: 88 ui keys, languages: zh, en
CHECK OK
tuning: APPLY OK (13 rows)
```

写回前后对 `game.json / units.json / weapons.json / items.json / equipment.json / progression.json` 做递归逐字段比较：6 个 JSON **文本逐字节相同**（不只是数值相同）。`progression.json` 未被写入。

改 `characters.csv` 的 `default.hp` 26→27 后 `-Apply`，`game.json` 为 `"playerHp": 27`；改回 26 后恢复，`TUNING OK` / `CHECK OK`。

### 48.4 `-Verify` 抓手改 JSON

把 `game.json` 的 `playerHp` 手改成 28：

```
.\tools\tuning.ps1 -Verify
progression: format OK (catalog not wired yet)
MISMATCH characters.csv/default/hp: csv=26 json=28
TUNING FAILED (1 mismatches)
exit=1

.\tools\run-game.ps1 --check
MISMATCH characters.csv/default/hp: csv=26 json=28
TUNING FAILED (1 mismatches)
FAIL: Content\data\tuning 与 JSON 不一致；先改 CSV 再运行 .\tools\tuning.ps1 -Apply
exit=1
```

`--check` 在编译/跑 dotnet 之前就退出。改回 26 后 `TUNING OK (7 tables, 14 rows)`。

### 48.5 空值与 icon 行为

- 空 `icon` / `descKey`：`-Apply` 不写 JSON，`-Verify` 不比较。
- `units.csv` 的 `hp` / `attack` 为空：`-Apply` 删除该单位的覆盖字段（继承 `global.csv`），`-Verify` 要求 JSON 里没有覆盖字段。
- 其余数值为空：不修改，不会写 0。
- `icon` 不存在：`items.csv` 填 `Content/art/nope.png`，`-Apply` 与 `-Verify` 均输出 `ERROR: items.csv/item.apple/icon 的 icon 路径不存在...` 并退出 1。
- `icon` 存在：填 `Content/art/apple.png` 后 `-Apply`，`items.json` 写入该路径并通过 `--check`；再把 CSV 该格改回空后 `-Apply`，JSON 保留 `Content/art/apple.png`（`-Verify` 仍 `TUNING OK`）。
- 演示完成后把该测试 icon 从 `items.json` 移除，最终 7 张表 `icon` 全空、JSON 无 icon 字段；工具“空单元格不清 JSON”的语义不变。

### 48.6 progression 跳过

`-Apply` 固定输出 `progression: skipped (catalog not wired yet)`，不写 `progression.json`；`-Verify` 只校验格式（表头、id、非空 type/nameKey/currency、cost>=1、icon 路径），不比较价格。把 `cost` 改成 999 后 `-Verify` 仍通过；把 `cost` 清空则退出 1。

### 48.7 反向用例

每例只改一张 CSV 一行，跑 `.\tools\tuning.ps1 -Verify`，断言退出 1，然后恢复。

| 改坏 | 输出 | 退出码 |
|---|---|---|
| 表头 `hp` → `hpX` | `ERROR: characters.csv 表头必须是 ...` | 1 |
| `default` → `nope` | `ERROR: 未知 id characters/nope（JSON 里没有这个 id）` | 1 |
| `hp` 26 → `abc` | `ERROR: characters.csv/default/hp 需要整数，CSV 里是 'abc'` | 1 |
| `hp` 26 → `26.5` | `ERROR: characters.csv/default/hp 需要整数，CSV 里是 '26.5'` | 1 |
| `kind` melee → magic | `ERROR: weapons.csv/wp_sword/kind 只能是 melee / ranged...` | 1 |
| `nameKey` 清空 | `ERROR: units.csv/unit_sword/nameKey 不能为空` | 1 |
| 删掉 `unit_bow` 行 | `ERROR: units.csv 缺少 id 'unit_bow' 的行` | 1 |
| 复制一行 `default` | `ERROR: 重复 id characters.csv/default` | 1 |
| 给 `unit_sword.hp` 填 10 | `MISMATCH units.csv/unit_sword/hp: csv=10 json=<missing>` | 1 |
| `progression.cost` 清空 | `ERROR: progression.csv/wp_bow/cost 不能为空` | 1 |
| icon 写绝对路径 | `ERROR: ... icon 必须是相对仓库根的路径` | 1 |
| descKey 改成不存在的 key | `ERROR: ... 引用的文案 key 'equip.spikes.desc.missing' 不在 Content\i18n\ui.csv` | 1 |
| 删掉 `weapons.csv` | `ERROR: 找不到 Content\data\tuning\weapons.csv；先运行 .\tools\tuning.ps1 -Export` | 1 |
| 同时传 `-Export -Verify` | `usage: tuning.ps1 [-Export | -Apply | -Verify]` | 2 |

### 48.8 文案

`Content/i18n/ui.csv` 新增 13 条中英描述（1 个角色、4 个单位、2 把武器、3 个道具、2 件装备），`--check` 的 key 数从 75 变为 88。`nameKey` 沿用现有 key，`descKey` 全部有中英。

### 48.9 全量回归

```
.\tools\run-game.ps1 --check
TUNING OK (7 tables, 14 rows)
check: 88 ui keys, languages: zh, en
CHECK OK

.\tools\run-game.ps1 --selftest
SELFTEST PASSED 114

.\tools\run-game.ps1 --simulate --runs 10（跑两次）
avg levels: 7.00 / 10   max level: 7
avg kills: 13.00   avg turns: 133.00
deaths: 10   total kills: 130
```

两次模拟输出 SHA256 均为 `F7F8776C43BAC368AA5E34783D9218F12F36BD3772802EFC151F872B8B42EBB8`，与改动前基线一致。自检条数是 114 而不是任务书写明的 108：工作树里已有另一块“角色属性 / modifier”检查（`character.*` 6 条），本次未改 Model，全部通过。

与改动前的 JSON 基线逐字段比较，只新增了 12 个 `descKey` 字段（4 unit + 2 weapon + 3 item + 2 equipment + 1 character）和 `game.json` 的 `character` 元数据块；所有运行时数值字段零变化。

## 50. MaxHp 改为 float 结算（2026-12-06）

把玩家最大生命/当前生命从 int 改成 float，保留道具回血行为不变。公式严格为：

```
最终值 = (base + 局外成长 + 道具固定值 + 装备固定值) × (1 + 百分比1 + 百分比2 + …)
```

局外成长仍是 Flat 修饰符（`Priority = 1000`），语义上属于 base 层；百分比加法叠加、不逐条复利。`MaxHp` 结果不四舍五入；`heal` 仍只恢复当前 HP，不参与最大生命公式。未改 `Content/data` 数值表、`Assets/Screens` 布局、关卡，未 git commit。

### 50.1 文件

| 文件 | 改动 |
|---|---|
| `Assets/Model/Characters/CharacterStats.cs` | `MaxHp` / 构造 / `Get` / `WithMaxHp` 改 float；`MaxHp` 的相等性与哈希同步；`With(CharacterStat, float)` 只允许 MaxHp 带小数 |
| `Assets/Model/Characters/CharacterSheet.cs` | `Resolve()` 拆成 MaxHp 的 float 公式与其余属性的 int 公式；MaxHp 下限 1f、不取整 |
| `Assets/Model/Rules/CombatConfig.cs` | `PlayerHp` 改 float；`FromJson` 用 double/float（兼容 int JSON）；`ToJson` / `Validate` / clone 同步 |
| `Assets/Model/Actors/Actor.cs` | 构造、`Hp` / `MaxHp`、`Heal` / `TakeDamage` 的实际损失量改 float；新增 `HpPercent` |
| `Assets/Model/Actors/RunCarry.cs` | `Hp` 与构造改 float，跨关快照保留小数 |
| `Assets/Model/Levels/LevelBuilder.cs` | `startHp` 参数改 float |
| `Assets/Model/Levels/EnvironmentPhase.cs` | 蛇头/敌弹伤害用 float 实际损失，战斗事件仍取整 |
| `Assets/Model/Levels/PlayerPhase.cs`、`WeaponPhase.cs`、`Weapons/BulletResolver.cs` | `TakeDamage` 返回值改 float 后，事件与回调仍按整数伤害取整 |
| `Assets/Model/Runs/CombatSimulator.cs`、`Assets/Game/CombatSession.cs` | 跨关携带与商店回血的 float 比较/构造 |
| `Assets/Model/AI/BtContext.cs` | 改用 `Actor.HpPercent`，不再自己重算 |
| `Assets/Screens/HpText.cs` | 新增 HP 文本格式：整数不带 `.0`，小数 1 位（`0.#`） |
| `Assets/Screens/ActorHealthBar.cs`、`CombatHud.cs`、`DebugHoverTooltip.cs` | HUD/悬停文本统一走 `HpText` |
| `Assets/Game/GameDebugSurface.cs` | `/state` 与购买回包的 hp/maxHp 保留 1 位小数，JSON 整数仍写成 `26` |
| `tools/ModelHarness/Program.cs` | `--play` 的 hp 输出用 `0.#` |
| `tools/ModelHarness/Tests/CharacterTests.cs` | 新增 2 条 MaxHp 检查 + 1 条 HP JSON 往返检查 |
| `Documents/engineering/verification.md` | 本节与反向验证记录 |

### 50.2 公式与语义

- MaxHp：`value = (base + Σflat) * (1f + Σpercent)`；`Σflat` 包含局外成长（Priority 1000 仍只是结算顺序，不改变它在 base 层求和的身份）；`Σpercent` 是加法求和，因此两个 10% 是 `×1.2`，不是 `×1.1×1.1`。
- 不取整：`(10 + 5 + 10) × (1 + 0.1 + 1.0) = 25 × 2.1 = 52.5f`，保留 `52.5`；下限仍为 `1f`。
- 其余五项属性（Attack / Defense / Move / BodyLength / SegmentHp）保持原 int 结算与四舍五入规则。
- 伤害：`TakeDamage(int amount)` 仍按整数伤害扣；当前 HP 可以是小数（例如 `52.5 - 3 = 49.5`）。`Heal(int amount)` 只加当前 HP，封顶 MaxHp，不参与最大生命公式；苹果 `item.apple` 仍回 5 点。
- 事件层：`CombatEvent.Hit.Amount` 仍是 int，仅在构造事件时把实际损失量四舍五入；伤害数字表现不变。

### 50.3 新增检查与输出

```
  PASS character.max-hp-fractional
  PASS character.max-hp-percent-additive
  PASS combat.player-hp-json-roundtrip
  PASS pickup.apple-heals-five
SELFTEST PASSED 117
```

`character.max-hp-fractional`：base 10、meta `+5`（Priority 1000）、flat `+10`、percent `+0.1` 与 `+1.0`，断言 `Math.Abs(resolved.MaxHp - 52.5f) < 0.0001f`。

`character.max-hp-percent-additive`：base 10、两个 `+10%`，断言结果为 12（base×1.2），并明确断言结果不是复利得到的 12.1。

`combat.player-hp-json-roundtrip`：`PlayerHp = 52.5f` 经 `ToJson` → `FromJson` 仍是 `52.5`；同时 `{"playerHp":26}` 仍读成 26。`ToJson` 用 double 写出，`ReadPlayerHp` 额外识别 float，避免 `JsonObject.GetDouble` 的 float 分支缺失导致往返静默回到 26。

`pickup.apple-heals-five` 仍通过：26 血吃苹果前先扣 6 到 20，再回 5 到 25，验证回血只作用于当前 HP。

### 50.4 反向验证（故意改坏 → 报错 → 改回 → 通过）

| 改坏 | 报错 |
|---|---|
| MaxHp 结算结果改成 `(float)Math.Round(...)` | `FAIL character.max-hp-fractional: maxHp 52, expected 52.5` |
| 百分比改成逐条复利（`value *= (1 + percent)`） | `FAIL character.max-hp-fractional: maxHp 55, expected 52.5`；`FAIL character.max-hp-percent-additive: maxHp 12.1, expected 12 (additive)` |
| `ToJson` 写回 float 且 `ReadPlayerHp` 不识别 float | `FAIL combat.player-hp-json-roundtrip: roundtrip playerHp 26, expected 52.5` |

每例改完立即恢复；恢复后重跑 `SELFTEST PASSED 117`，两条 MaxHp 检查、JSON 往返检查与苹果回血检查均 PASS。

### 50.5 全量验收

```
dotnet build tools\ModelHarness\ModelHarness.csproj -v q --nologo
    0 个警告
    0 个错误

--check
check: 88 ui keys, languages: zh, en
CHECK OK

--selftest
SELFTEST PASSED 117

--simulate --runs 10（跑两次，逐字一致）
simulate: 10 runs, seed 12345..12354
  avg levels: 7.00 / 10   max level: 7
  skill skill.move: 840
  skill skill.charge: 370
  bt substream base seed: 12345
  avg kills: 13.00   avg turns: 133.00
  deaths: 10   total kills: 130

cmd /c tools\test-checks.cmd
TEST-CHECKS OK (19 cases)

Unity batchmode（--shot board）
SHOT OK E:\Unity\Project01\Roge\Rougelike\out\board-float-hp.png 960x720 seed=12345 level=A-A1 screen=board
```

两次模拟输出 SHA256 均为 `F7F8776C43BAC368AA5E34783D9218F12F36BD3772802EFC151F872B8B42EBB8`，与基线 `avg 7.00 / max 7 / kills 13.00 / turns 133.00 / deaths 10` 一致；float 没有改变整数结算路径。Unity 日志中没有 `error CS` / 编译失败，截图 HUD 显示 `HP 26/26`、身体节 `HP 8/8`。

### 50.6 存档与调试接口

`CombatConfig.PlayerHp` 与 `Actor.Hp` 没有被存档结构直接序列化：`GameBootstrap.RecordRunEnd` 只写 `profile` 的 `metaGold / bestScore / bestLevel / runs / deaths / lastSeed / lastScore`，不写 HP。`GameConfig.ToJson` 会输出 `playerHp`，但 JSON 写入器对整数值仍写成 `26`，`FromJson` 用 `GetDouble` 读取，因此现有 int JSON 与 CSV 数值表都不需要迁移。调试接口 `/state` 的 `hp/maxHp` 取 1 位小数，整数值仍序列化为整数（`26`），小数序列化为 `52.5`。

## 51. 六项角色属性统一 float 公式结算（2026-12-06）

把玩家六项属性（MaxHp / Attack / Defense / Move / BodyLength / SegmentHp）从「只有 MaxHp 是 float、其余 int」统一为全 float，六项公式完全一致：

```
最终值 = (base + 局外成长 + 道具固定值 + 装备固定值) × (1 + 百分比1 + 百分比2 + …)
```

百分比加法叠加（不逐条复利）；六项都保留 float、不提前四舍五入；只有真正离散的使用点各自转换（行动点/体长节数向下取整至少 1，伤害在最终结算时取整）。未改 `Content/data` 数值表、关卡、`Assets/Screens` 布局，未 git commit。

### 51.1 文件

| 文件 | 改动 |
|---|---|
| `Assets/Model/Characters/CharacterStats.cs` | 六项全 float：构造、`Get`、`With`、`With*`、相等性、哈希同步；删掉 int 版 `With` 与“只有 MaxHp 支持小数”的限制 |
| `Assets/Model/Characters/CharacterSheet.cs` | `ResolveMaxHp` + `ResolveIntStat` 合并成一个 `ResolveStat`，六项同一公式；下限 MaxHp/Move/BodyLength/SegmentHp `≥ 1f`、Attack/Defense `≥ 0f`；不取整 |
| `Assets/Model/Rules/CombatConfig.cs` | `PlayerHp/PlayerAttack/PlayerDefense/PlayerMove/BodyLength/SegmentHp` 改 float；`ReadFloat` 统一读取 int/double/float JSON；`ToJson` 六项写 double；`Validate` 与下限同步；错误信息用不变文化格式化 |
| `Assets/Model/Actors/Actor.cs` | `Attack/Defense/BonusAttack/BonusDefense/EffectiveAttack/EffectiveDefense` 改 float；`DamageAgainst` 在最终结算处 `Math.Max(1, (int)Math.Round(...))` |
| `Assets/Model/Levels/LevelBuilder.cs` | 生成蛇身时 `Math.Max(1, (int)Math.Floor(Combat.BodyLength))`；跨关携带的 int 总长保持原样 |
| `Assets/Model/Levels/SkirmishLevel.cs` | 同上，`floor(BodyLength) - 1` 节身体 |
| `Assets/Model/Runs/RunState.cs` | 行动点重置走 `Math.Max(1, (int)Math.Floor(Combat.PlayerMove))`，香蕉额外行动在取整后叠加；新增只读 `ActionsPerTurn` |
| `Assets/Model/Levels/EnvironmentPhase.cs` | 打身体节的伤害在结算处取整（有效攻击是 float） |
| `Assets/Model/Levels/PlayerPhase.cs` | 缺配置回退值改 `8f`（`SegmentHp` 已是 float） |
| `Assets/Model/Progression/MetaBoosts.cs` | 不改代码：`Resolve()` 现在返回六项 float，写回 `CombatConfig` 自然成立 |
| `Assets/Screens/CombatHud.cs` | 行动数上限改用 `run.ActionsPerTurn`（不再写死 `1 + 香蕉`） |
| `Assets/Game/GameDebugSurface.cs` | `HpValue` 更名 `DisplayValue`；装备动作返回的 `attack/defense` 也按 1 位小数输出（HUD 的 `0.#` 口径） |
| `tools/ModelHarness/Tests/CharacterTests.cs` | 更新 2 条受类型变化影响的断言，新增 4 条检查 |
| `tools/ModelHarness/Tests/SessionTests.cs` | 默认体长断言按“生成时 floor”的语义改写（不再拿 int 直接比 float） |
| `tools/ModelHarness/Tests/CombatRhythmTests.cs`、`LevelTests.cs` | 测试里给 `WeaponDef.Damage`（int）从 `Actor.Attack`（float）赋值处显式取整 |
| `Documents/engineering/verification.md` | 本节与反向验证记录 |

### 51.2 六项公式与离散转换规则

公式实现只有一处：`CharacterSheet.ResolveStat`。它对六项分别做 `(base + Σflat) × (1 + Σpercent)`；`Σflat` 含局外成长（Priority 1000 只是结算顺序）、道具固定值与 `StatModifier.Flat`，`Σpercent` 是加法求和。装备固定值仍走原有的 `Actor.BonusAttack / BonusDefense`（装备数值本身是 int，累加进 float 有效值），行为与数值不变。

保留 float、不做转换的地方：`MaxHp` / 当前 `Hp` / `SegmentHp`（Segment 的 Hp/MaxHp 与回血）、`Attack` / `Defense`、`EffectiveAttack` / `EffectiveDefense`。

离散转换点（全部是“使用处”而不是结算处）：

| 使用点 | 规则 | 位置 |
|---|---|---|
| 每回合行动点 | `Math.Max(1, (int)Math.Floor(move))`，香蕉额外行动在取整后 `+1` | `RunState.BeginTurn` → `BaseActionsPerTurn` |
| 蛇身总长/节数 | `Math.Max(1, (int)Math.Floor(bodyLength))`，身体节数 = 总长 − 1 | `LevelBuilder.Create`、`SkirmishLevel.Create` |
| 伤害 | `Math.Max(1, (int)Math.Round(atk − def, AwayFromZero))`；打身体节用 `Math.Max(1, (int)Math.Round(EffectiveAttack))` | `Actor.DamageAgainst`、`EnvironmentPhase.FireEnemyWeapon` |
| 战斗事件/表现层 | `CombatEvent.Hit.Amount` 仍是 int，构造事件时取整 | `PlayerPhase`、`WeaponPhase`、`EnvironmentPhase` |

被证明仍应保持 int 的字段：行动点、体长节数、伤害（离散量，必须整数）；`EquipmentDef.Attack/Defense`（现有装备数值与行为要求不变，只在累加进 `BonusAttack/BonusDefense` 时转 float）；`WeaponDef.Damage`、`UnitDef.Hp/Attack`、格子坐标、回合、金币、冷却等与本次六项无关，未改动。

### 51.3 检查（117 → 121 条）

```
  PASS character.max-hp-fractional
  PASS character.max-hp-percent-additive
  PASS combat.player-hp-json-roundtrip
  PASS character.all-stats-float
  PASS character.attack-percent-rounding
  PASS character.body-length-floor
  PASS character.move-floor
SELFTEST PASSED 121
```

- `character.all-stats-float`：base 各 10、每条属性各 `+10%`，断言六项都是 11（float、不取整）；再加一组 `+15%` 断言六项都是 11.5，证明没有提前取整。
- `character.attack-percent-rounding`：攻击 10 +10% +10% = 12（加法叠加，不是 12.1）；用真实 `Actor.DamageAgainst` 结算仍是整数 12；12.6 攻打防御 0 结算成 13，证明取整只发生在伤害处。
- `character.body-length-floor`：`CombatConfig.BodyLength = 2.9` 经真实 `LevelBuilder` 生成总长 2（蛇头 + 1 节）；`0.4` 生成总长 1（只有蛇头，至少 1）。
- `character.move-floor`：`PlayerMove = 1.9` 经真实 `RunState.BeginTurn` 得到 1 个行动点；`2.9 → 2`；`0.4 → 1`。
- `combat.player-hp-json-roundtrip` 扩展为六项：`52.5 / 2.5 / 1.5 / 1.9 / 2.9 / 8.5` 往返不丢；同时 `{26,2,1,1,2,8}` 的 int JSON 仍读成同样的整数值。

受类型变化影响、按语义更新（没有放宽）的断言：

| 断言 | 旧 | 新 | 原因 |
|---|---|---|---|
| `character.percent-modifier` | 15 × 1.1 四舍五入 = 17 | 15 × 1.1 = 16.5（保留 float） | 现在只有伤害结算取整；17 是旧的 int 提前取整结果（第 50 节仍要求 MaxHp 不取整，语义一致） |
| `SessionTests` 默认体长 | `Body.Count != Combat.BodyLength - 1`（int 比 float） | `Body.Count + 1 != floor(BodyLength)` | 体长是 float，生成时按 floor 离散；Content 仍是 2，行为不变 |
| `CombatRhythmTests` / `LevelTests` 的 Boss 武器 | `Damage = boss.Attack` | `Damage = (int)Math.Round(boss.Attack)` | `WeaponDef.Damage` 是 int；Boss 攻击来自 units 表的整数，取整后完全一致 |

### 51.4 反向验证（故意改坏 → 报错 → 改回 → 通过）

一次把四处离散/结算规则改坏（`ResolveStat` 提前 Round、`DamageAgainst` 截断、`LevelBuilder` 用 Round、`RunState` 用 Round），`--selftest` 输出：

```
  FAIL character.percent-modifier: attack 16, expected 16.5
  FAIL character.max-hp-fractional: maxHp 52, expected 52.5
  FAIL character.all-stats-float: MaxHp 12, expected 11.5 (must not round early)
  FAIL character.attack-percent-rounding: fractional damage 12, expected 13
  FAIL character.body-length-floor: bodyLength 2.9 built 3 nodes, expected 2 (head + 1 segment)
  FAIL character.move-floor: move 1.9 gave 2 actions, expected 1
SELFTEST FAILED 6 (passed 115)
```

逐项改回后重跑 `SELFTEST PASSED 121`，四条新检查与两条 MaxHp 检查全部 PASS。

### 51.5 全量验收

```
dotnet build tools\ModelHarness\ModelHarness.csproj -v q --nologo
    0 个警告
    0 个错误

--check
TUNING OK (7 tables, 14 rows)
check: 88 ui keys, languages: zh, en
CHECK OK

--selftest
SELFTEST PASSED 121

--simulate --runs 10（跑两次，逐字一致）
simulate: 10 runs, seed 12345..12354
  avg levels: 7.00 / 10   max level: 7
  skill skill.move: 840
  skill skill.charge: 370
  bt substream base seed: 12345
  avg kills: 13.00   avg turns: 133.00
  deaths: 10   total kills: 130

cmd /c tools\test-checks.cmd
TEST-CHECKS OK (19 cases)

Unity batchmode（--shot board）
SHOT OK E:\Unity\Project01\Roge\Rougelike\out\board-float-stats.png 960x720 seed=12345 level=A-A1 screen=board
```

两次模拟输出的 SHA256 均为 `F7F8776C43BAC368AA5E34783D9218F12F36BD3772802EFC151F872B8B42EBB8`，与改造前基线完全相同（`avg 7.00 / max 7 / kills 13.00 / turns 133.00 / deaths 10`）：六项改 float 没有改变任何整数结算路径。Unity 日志无 `error CS` / 编译失败；截图 HUD 显示 `HP 26/26`、`行动 1/1`，与改造前一致的画面（PNG SHA256 `E079392292C9C9792D53204FAC30D3EDF52E0A56EE326219BB6D6BAFCA1A7F53`）。

### 51.6 存档与调试接口

六项属性没有被存档结构直接序列化：`GameBootstrap.RecordRunEnd` 只写 `profile` 的 `metaGold / bestScore / bestLevel / runs / deaths / lastSeed / lastScore`，不写 HP/攻防/体长；跨关携带的 `RunCarry` 只存在于内存（`Hp` 是 float、`BodyLength` 是已经离散过的 int），不落盘。`GameConfig.ToJson` 会输出六项，整数仍写成 `26`（JSON 数字格式器对整数值去小数点），`FromJson` 统一用 `ReadFloat` 读，因此现有 int JSON 与 CSV 数值表零迁移。

HUD/调试：HP 沿用 `HpText` 的 `0.#`；攻击/防御目前没有 HUD 文本，只有调试接口 `equip` 动作返回，已改为 `DisplayValue`（1 位小数，与 `0.#` 同口径）。`/state` 的 `hp/maxHp` 同样走 `DisplayValue`，整数仍是 `26`、小数是 `52.5`。

## 52. 角色攻击力改为“武器基础攻击 + 局外 + 装备”（2026-12-06）

### 52.1 语义与数据流

- 角色没有攻击力：`CharacterStat` / `CharacterStats` / `CharacterSheet` 删除 `Attack`；`characters.csv` 删 `attack` 列；`game.json` 删 `combat.playerAttack`。
- 攻击公式：`武器攻击 = 武器.damage + CombatConfig.WeaponAttackBonus（局外 atk）`；装备攻击继续走 `Actor.BonusAttack`，最终 `Actor.EffectiveAttack = Attack + BonusAttack`。
- 近战：`PlayerPhase` → `Actor.DamageAgainst` → `EffectiveAttack`。远程：`WeaponPhase` 把同一个 `EffectiveAttack` 传给 `BulletResolver.Spawn / FireVector`，不再用裸 `weapon.Damage`。
- 局外 atk（`progression.json` 的 `stat: "weaponAttack"`）在 `MetaBoosts` 里累加进 `CombatConfig.WeaponAttackBonus`，不生成 `CharacterStat` modifier；旧数据里的 `playerAttack` 仍按同一语义兼容。
- 敌人攻击不变：仍取 `units.json` / `game.json` 的敌人数值。

### 52.2 新增 / 更新检查（`--selftest` 121 → 125）

| 检查 | 断言 |
|---|---|
| `weapon.player-attack-comes-from-weapon` | 初始长剑 damage 2、无局外/装备时玩家攻击与近战伤害都是 2 |
| `weapon.meta-attack-adds-to-weapon` | atk 2 级 +2 → 武器攻击 4；`CharacterStats` 无 Attack 字段、`CharacterStat` 无 Attack 枚举 |
| `weapon.equipment-attack-adds` | 武器 2 + 局外 2 + 装备 1 → 有效攻击 5 |
| `weapon.ranged-uses-effective-attack` | 弓 damage 2 + 装备 1 → 子弹实际伤害 3，不是裸 weapon.Damage 2 |
| `character.percent-rounding-and-damage` | 由旧 `character.attack-percent-rounding` 按新语义改写：百分比仍用 float 属性验证，伤害取整单独用 `Actor.Attack` 验证 |
| `character.meta-boost-is-highest-priority` | atk 不再出现在 modifier 列表；改为断言 `WeaponAttackBonus` |

### 52.3 反向验证（改坏 → 报错 → 改回 → 通过）

- `WeaponPhase` 把 `PlayerBulletDamage()` 改成 `weapon.Def.Damage`：`FAIL weapon.ranged-uses-effective-attack: ranged damage 2, expected effective attack 3`。
- `LevelBuilder` 把武器伤害改成固定 1：`weapon.player-attack-comes-from-weapon` / `weapon.meta-attack-adds-to-weapon` / `weapon.equipment-attack-adds` / `weapon.ranged-uses-effective-attack` 全部点名失败。
- `MetaBoosts.WeaponAttackFrom` 不再累加：`FAIL weapon.meta-attack-adds-to-weapon: weaponAttackBonus 0, expected 2`、`FAIL weapon.equipment-attack-adds: effective attack 3, expected 5`。
- `Actor.RecomputeEquipment` 忽略装备攻击：`FAIL weapon.equipment-attack-adds: effective attack 4, expected 5`、`FAIL weapon.ranged-uses-effective-attack: effective attack 2, expected 3`。
- 全部改回后 `SELFTEST PASSED 125`。

### 52.4 全量验收

```
dotnet build tools\ModelHarness\ModelHarness.csproj -v q --nologo
    0 个警告
    0 个错误

--check
progression: format OK (catalog not wired yet)
TUNING OK (7 tables, 14 rows)
check: 88 ui keys, languages: zh, en
CHECK OK

--selftest
SELFTEST PASSED 125

--simulate --runs 10（跑两次，逐字一致）
simulate: 10 runs, seed 12345..12354
  avg levels: 7.00 / 10   max level: 7
  skill skill.move: 840
  skill skill.charge: 370
  bt substream base seed: 12345
  avg kills: 13.00   avg turns: 133.00
  deaths: 10   total kills: 130

cmd /c tools\test-checks.cmd
TEST-CHECKS OK (19 cases)

Unity batchmode（-shot board）
SHOT OK E:\Unity\Project01\Roge\Rougelike\out\board.png 960x720 seed=12345 level=A-A1 screen=board
日志无 `error CS` / 编译失败。
```

### 52.5 文件

- Model：`CharacterStat`、`CharacterStats`、`CharacterSheet`、`CombatConfig`、`MetaBoosts`、`LevelBuilder`、`SkirmishLevel`、`WeaponPhase`、`PlayerPhase`、`Actor`、`BulletResolver`。
- 数据：`game.json`（删 `playerAttack`）、`progression.json`（atk → `weaponAttack`）、`Content/data/tuning/characters.csv`（删 `attack` 列）、`tools/lib/tuning-common.ps1`、`tools/lib/tuning-csv.ps1`、`tools/tuning.ps1`。
- 测试：`tools/ModelHarness/Tests/CharacterTests.cs`、`ProgressionTests.cs`、新增 `WeaponAttackTests.cs`、`SelfTest.cs`。

## 53. 移除身体节每回合自动回血（2026-12-06）

自动回血从规则层整体删除，后续改由道具效果提供；苹果「回当前 HP」与商店回血行为不变。

### 53.1 改动

- `CombatConfig`：删除 `RegenPerTurn` 字段、JSON 读写与 `Validate` 校验；`MetaBoosts.Clone` 不再复制。
- `SnakeBody.Regenerate` / `Segment.Regenerate`：删除。删除后已无生产调用，按「不留死代码」一并移除。
- `TurnEngine.RunSettlementPhase`：结算阶段不再调用 `Body.Regenerate`；五阶段第 5 段只保留 死亡/清层/传送门/金币 → 武器冷却 -1 → 回合 +1。
- 数据：`game.json` 删除 `combat.regenPerTurn`；`global.csv` 删除 `regenPerTurn` 列；`tools/tuning.ps1`、`tools/lib/tuning-common.ps1`、`tools/lib/tuning-csv.ps1` 同步字段映射。

### 53.2 检查调整（125 → 126）

| 操作 | 检查 | 说明 |
|---|---|---|
| 删除 | `snake.regenerate-caps-at-max` | 直接调用已删除的 `Segment.Regenerate`，属于自动回血机制的旧检查 |
| 新增 | `body.no-auto-regen` | 身体节受伤后走完一个完整结算阶段（玩家 → 怪物 → 环境 → 结算），HP 不增加 |
| 新增 | `body.regen-only-by-effect` | 反射断言 `CombatConfig` 无 regen 字段/属性；连续 3 回合 HP 不涨 |

### 53.3 反向验证

临时恢复旧机制（`CombatConfig.RegenPerTurn` 字段 + `Segment.Regenerate` / `SnakeBody.Regenerate` + 结算阶段硬编码 `Regenerate(0.5f)`）：

```
FAIL body.no-auto-regen: segment hp 5 -> 5.5 after one settlement
FAIL body.regen-only-by-effect: CombatConfig still exposes field 'RegenPerTurn'
FAIL enemy.body-takes-full-attack: segment hp 6.5, expected 6
FAIL player.body-dies-after-eight-damage: segment hp 6.5 after 2 damage, expected 6
FAIL enemy.melee-hits-body-not-head: body hp 5.5, expected 5
SELFTEST FAILED 5 (passed 121)
```

临时实现把 0.5 写死，连 `Combat` 为 null 的旧测试也回血，所以另外 3 条既有检查一起报错；这不影响结论——两条新检查都点名抓到自动回血。

改回后：

```
PASS body.no-auto-regen
PASS body.regen-only-by-effect
SELFTEST PASSED 126
```

### 53.4 数值表同步

```
.\tools\tuning.ps1 -Export
tuning: exported characters.csv (1 rows x 10 columns)
tuning: exported units.csv (4 rows x 11 columns)
tuning: exported weapons.csv (2 rows x 13 columns)
tuning: exported items.csv (3 rows x 7 columns)
tuning: exported equipment.csv (2 rows x 6 columns)
tuning: exported global.csv (1 rows x 9 columns)
tuning: exported progression.csv (1 rows x 7 columns)
tuning: export self-check OK

.\tools\tuning.ps1 -Apply
tuning: applied 13 rows; running --check...
TUNING OK (7 tables, 14 rows)
CHECK OK
tuning: APPLY OK (13 rows)

.\tools\tuning.ps1 -Verify
TUNING OK (7 tables, 14 rows)
```

`-Export` 后除 `global.csv`（少一列）外 6 张 CSV 的 SHA256 不变；`-Apply` 后除 `game.json` 少 `regenPerTurn` 外无其他数据改动。

### 53.5 全量验收

```
dotnet build tools\ModelHarness\ModelHarness.csproj -v q --nologo
    0 个警告
    0 个错误

--check
TUNING OK (7 tables, 14 rows)
check: 88 ui keys, languages: zh, en
CHECK OK

--selftest
SELFTEST PASSED 126

--simulate --runs 10（跑两次，逐字一致）
simulate: 10 runs, seed 12345..12354
  avg levels: 7.00 / 10   max level: 7
  skill skill.move: 840
  skill skill.charge: 370
  bt substream base seed: 12345
  avg kills: 13.00   avg turns: 133.00
  deaths: 10   total kills: 130

cmd /c tools\test-checks.cmd
TEST-CHECKS OK (19 cases)

.\tools\run-game.ps1 --shot board out\board.png
SHOT OK E:\Unity\Project01\Roge\Rougelike\out\board.png 960x720 seed=12345 level=A-A1 screen=board
日志无 `error CS` / 编译失败。
```

**模拟数字说明**：本次 10 局输出与改前基线（`levels 7.00 / kills 13.00 / turns 133.00 / deaths 10`）逐字一致，不是漏改。把旧机制临时恢复后做 200 局 A/B：两次都是 `levels 7.00 / kills 13.00 / turns 133.00 / deaths 200 / total kills 2600`。原因是身体节的 HP/长度不参与模拟器的「通关层数 / 击杀 / 回合 / 死亡」判定，死亡只由蛇头 HP 决定，所以自动回血消失不会改变这些聚合数字。

### 53.6 文件

- Model：`CombatConfig`、`Segment`、`SnakeBody`、`TurnEngine`、`MetaBoosts`、`EnvironmentPhase`（仅注释）。
- Screens：`ActorHealthBar`（仅注释）。
- 数据/脚本：`Content/data/game.json`、`Content/data/tuning/global.csv`、`tools/tuning.ps1`、`tools/lib/tuning-common.ps1`、`tools/lib/tuning-csv.ps1`。
- 检查：`tools/ModelHarness/SelfTest.cs`、`tools/ModelHarness/Tests/RulesTests.cs`、`tools/ModelHarness/Tests/CharacterTests.cs`。
- 文档：`AGENTS.md`、`Documents/gdd/{concept,gdd-tables,gdd-progression,requirements-summary,combat-bullets}.md`、`Documents/engineering/architecture.md`。

未改：关卡、行为树、UI 布局、苹果回血、商店回血。

## 54. 撞墙/攻击转向 + 身体节死亡当次立即补位（2026-12-06）

两个 Model 层 bug：玩家按下方向但撞墙/攻击时不转头；身体节死亡后只 `RemoveAt`，后续节的位置要等下一次 `Move` 才前移。修复后朝向在判定动作前写入，死亡节在 `RemoveDead` 当次按旧位置数组重排。

### 54.1 改动

- `Actor.Face(Direction)`：新增「只转向、不移动」入口；`Facing` 仍是私有 setter，移动仍走 `MoveTo`。
- `TurnEngine.TryPlayerAction`：先 `_run.Player.Face(direction)`，再判定墙 / 敌人 / 移动。撞墙只转向，仍不扣行动点、不推进回合；攻击转向后照常扣行动点并结算伤害；移动/拾取仍由 `MoveTo` 写朝向。
- `SnakeBody.RemoveDead`：先拍下移除前的 `oldPositions`；存活节按顺序落到 `oldPositions[i]`（死亡节空出的格子由后一节补上，尾部多出的格子丢弃）；位置发生变化的节用原 `FacingBetween(旧位置, 新位置)` 更新朝向；掉落物仍按死亡节死亡前的原格子记录。多节同时死亡在一次调用里按同一基准重排。
- 文档：`AGENTS.md` 拍板记录、`concept.md`、`combat-bullets.md` §7.2/§7.3/§7.4/§7.6、`requirements-summary.md` 3.6/3.9 与变更记录、`open-questions.md` #3/#6。

### 54.2 检查调整（126 → 130）

| 操作 | 检查 | 说明 |
|---|---|---|
| 新增 | `player.facing-turns-on-wall-bump` | 朝右按上撞墙：`Facing == Up`，行动点不变、回合不推进 |
| 新增 | `player.facing-turns-on-attack` | 敌人在下方、头朝右按下攻击：`Facing == Down`，敌人掉血 |
| 新增 | `body.compacts-immediately-on-death` | 3 节杀中间一节：剩余两节位置连续、无空洞、Count 3 → 2，旧尾格不再占用 |
| 新增 | `body.compaction-multiple-deaths` | 连续两节同时死亡：剩余 3 节仍连续，两件装备按死亡前原格掉落 |
| 更新 | `snake.segment-death-splices` | 旧断言按 `RemoveAt` 语义期望 seg0 落到 (3,5)；改为立即补位后的 (4,5)，并补 seg1=(3,5) |

原有 `player.body-dies-after-eight-damage`、`enemy.body-death-drops-equipment` 仍通过（见 54.5）。

### 54.3 反向验证（故意改坏 → 报错 → 改回 → 通过）

1）注释掉 `_run.Player.Face(direction)`：

```
FAIL player.facing-turns-on-wall-bump: facing Right, expected Up after a wall bump
FAIL player.facing-turns-on-attack: facing Right, expected Down after attacking
SELFTEST FAILED 2 (passed 128)
```

改回后两条都 PASS。

2）`RemoveDead` 退回只 `RemoveAt` 的旧实现：

```
FAIL snake.segment-death-splices: seg0 at 3,5
FAIL body.compacts-immediately-on-death: seg1 at 2,5, expected 3,5
FAIL body.compaction-multiple-deaths: seg1 at 2,5, expected 4,5
SELFTEST FAILED 3 (passed 127)
```

改回后 `SELFTEST PASSED 130`。

### 54.4 表现层：身体精灵稳定 id（2026-12-06 补充）

原实现按列表下标用 `body{i}` 作精灵 id：补位后第 i 个存活节的目标格正好等于 `Capture` 时 `body{i}` 的旧格，补间距离为 0；列表变短只会让最末精灵隐藏，所以看不到「后面滑上来」。

改动（只动 Screens）：

- `ActorAnimator`：新增 `Dictionary<Segment,string> _segmentIds` 与 `_nextBodyId`；`BodyVisualId(Segment)` 给同一个 `Segment` 实例固定 id（`body0`、`body1`…），新长出的节分配新 id，死亡节映射保留但不再复用；`Capture` / `Render` 的身体循环改用稳定 id。`VisualOffset`、攻击突进、受击闪白仍按 `body` 前缀匹配，稳定 id 天然兼容。
- `ActorHealthBar`：身体血条 key 与 `VisualId` 改为 `"player." + 稳定 id`；补位时同一节的血条/数字跟着精灵补间，不再按下标瞬间换目标；`Bar` 增加 `Layer` 缓存，补位导致离头序号变化时重写血条/数字的 `sortingOrder`。

临时 Editor 脚本（已删除）构造 3 节身体 `(3,2) (2,2) (1,2)`，杀死中间节；剩余第 3 节（稳定 id `body2`）应从 `(1,2)` 补到 `(2,2)`。实测：

```
BODY-COMPACT id=body2 old=1,2 new=2,2 before=(1.00,2.00) middle=(1.50,2.00) target=(2.00,2.00) distance=0.500
BODY-COMPACT later=(1.75,2.00)
BODY-COMPACT OK E:\Unity\Project01\Roge\Rougelike\out\body-compact.png id=body2 old=1,2 new=2,2 tween=(1.50,2.00)
```

`before` 是 Render 后、Tick 前的位置（旧格），`middle` 是 Tick 0.08s 后的半程位置，`later` 是再 Tick 0.04s 后的位置——距离非 0 且连续推进，证明不是瞬间换格。截图 `out/body-compact.png` 取半程帧：身体在 `(3,2)` 与 `(1.5,2)`，能看出后节正在向空出的 `(2,2)` 滑动。

### 54.5 全量验收

```
dotnet build tools\ModelHarness\ModelHarness.csproj -v q --nologo
已成功生成。
    0 个警告
    0 个错误

.\tools\run-game.ps1 --check
progression: format OK (catalog not wired yet)
TUNING OK (7 tables, 14 rows)
check: 88 ui keys, languages: zh, en
CHECK OK

.\tools\run-game.ps1 --selftest
SELFTEST PASSED 130

dotnet ... --simulate --runs 10（跑两次，逐字一致）
simulate: 10 runs, seed 12345..12354
  avg levels: 7.00 / 10   max level: 7
  skill skill.move: 840
  skill skill.charge: 370
  bt substream base seed: 12345
  avg kills: 13.00   avg turns: 133.00
  deaths: 10   total kills: 130
SIMULATE IDENTICAL

cmd /c tools\test-checks.cmd
TEST-CHECKS OK (19 cases)
```

Unity 编译 + 截图：`.\tools\run-game.ps1 --shot board out\board.png` 第一次被本机已打开的 Unity 编辑器（Unity Hub 起的 GUI 工程）占用项目锁，batchmode 无法打开同一工程；关闭编辑器后重跑：

```
.\tools\run-game.ps1 --shot board out\board.png
SHOT OK E:\Unity\Project01\Roge\Rougelike\out\board.png 960x720 seed=12345 level=A-A1 screen=board
日志无 `error CS` / 编译失败。

Unity batchmode PlaySmoke（真实 Game 场景进播放模式）：
SMOKE OK level=A-A1 turn=2 hp=26/26 enemies=1 test=True saves=E:\Unity\Project01\Roge\Rougelike\Temp\TestSaves
日志里 ScriptAssemblies 编译 ExitCode: 0、无 `error CS` / `Compilation failed`。
```

临时 Editor 脚本删除后，按最终工作树又跑了一次 `--shot board` 与 PlaySmoke，结果同上（SHOT OK / SMOKE OK，编译 0 error）。

### 54.6 模拟前后对比

| 指标 | 改前基线 | 改后（10 局，seed 12345..12354） |
|---|---|---|
| avg levels | 7.00 / 10 | 7.00 / 10 |
| max level | 7 | 7 |
| avg kills | 13.00 | 13.00 |
| avg turns | 133.00 | 133.00 |
| deaths | 10 | 10 |
| total kills | 130 | 130 |
| skill.move / skill.charge | 840 / 370 | 840 / 370 |

两次 `--simulate --runs 10` 输出逐字一致，且与改前基线相同。模拟器的方向决策只读蛇头与敌人位置，身体节只作为承伤目标；这 10 局里补位没有改变「通关层数 / 击杀 / 回合 / 死亡」的聚合结果。若要看补位对战斗数值的影响，应另做身体节承伤专项统计，而不是用这四个聚合值。

### 54.7 文件

- Model：`Assets/Model/Actors/Actor.cs`、`Assets/Model/Actors/SnakeBody.cs`、`Assets/Model/Levels/PlayerPhase.cs`。
- Screens：`Assets/Screens/ActorAnimator.cs`、`Assets/Screens/ActorHealthBar.cs`（仅表现层；无布局改动）。
- 检查：`tools/ModelHarness/Tests/RulesTests.cs`。
- 文档：`AGENTS.md`、`Documents/gdd/{concept,combat-bullets,requirements-summary,open-questions}.md`、`Documents/engineering/verification.md`。
- 证据：`out/body-compact.png`（临时 Editor 脚本生成，脚本已在验收后删除）。
- 未改：关卡、行为树、数值表、UI 布局、Model 规则（本轮 Screens 修改只涉及精灵 id 与血条跟随）。

## 55. Boss 2×2 足迹占用修复（2026-12-06）

### 55.1 问题与根因

实测：2×2 Boss 只有锚点格（左下角）能挡住玩家、能被撞击命中，另外三格可以直接走进去；攻击非锚点格会穿过去。根因是 Model 里两处私有的 `EnemyAt` 只比较锚点：

- `Assets/Model/Levels/TurnEngine.cs`：玩家近战（`PlayerPhase.TryPlayerAction`）与玩家子弹推进（`WeaponPhase.AdvancePlayerBullets`）共用它；
- `Assets/Model/Weapons/BulletResolver.cs`：laser / chain 的即时命中用另一份同样的实现。

`Actor.Cells` / `Actor.Occupies`（size×size 足迹）与 `RunState.ActorAt`（已用 `Occupies`）本身正确；`EnemyTargeting.CanPlace` / `IsCellAdjacentToEnemy` / `IsAdjacentToPlayer` 也按足迹枚举。问题只出在“某格是否有敌人”的两个 `EnemyAt`。

### 55.2 修改

- 两处 `EnemyAt` 均改为 `enemy.IsAlive && enemy.Occupies(cell)`；注释标明 Boss 任意足迹格都算占用/命中。
- `RunState.ActorAt` / `IsOccupied` / `IsWalkable` 原本已走 `Occupies`，未改。
- `EnemyTargeting`、`CombatSimulator`、`LevelBuilder` 中没有发现 `enemy.Position ==` 形式的占用判断；`CombatSimulator` 的 `target.Position` 是寻路目标，阻塞判断走 `run.IsOccupied`。
- View 缩放保持 `0.8f * enemy.Size`（按主程指示本轮不动 View）；因此截图里 2×2 Boss 四周仍有 0.2 格视觉空隙，待后续单独决定是否改为 0.96/1.0。

### 55.3 新增检查（130 → 135）

| 检查 | 断言 |
|---|---|
| `boss.footprint-covers-two-by-two` | `boss.Cells` 恰好 4 格且等于 2×2 四角；`Occupies` 四角为 true、足迹外为 false |
| `boss.occupies-all-four-cells` | `RunState.ActorAt` 对四格都返回 Boss，`IsOccupied` 为 true，`IsWalkable` 为 false |
| `boss.footprint-blocks-all-four-cells` | 从四个外侧相邻格撞向四格：`Moved == false`、玩家位置不变、`Attacked == true` |
| `boss.attack-any-footprint-cell` | 同上四格：造成伤害、Boss HP 下降、事件里有目标格正确的 `Hit` |
| `boss.bullet-hits-non-anchor-cell` | 射线只经过非锚点格 `(4,4)` 时，`BulletResolver` 仍命中 1 次并扣 5 血 |

前四条测试调用真实的 `TurnEngine.Move`；最后一条调用真实的 `BulletResolver.Fire`。

### 55.4 反向验证（改坏 → 报错 → 改回 → 通过）

把两处 `EnemyAt` 退回 `enemy.Position == cell`：

```
FAIL boss.footprint-blocks-all-four-cells: player walked into 4,3 from 4,2; player moved from 4,2 to 4,3; player did not bump the boss at 4,3; player walked into 3,4 from 3,5; ...; player walked into 4,4 from 5,4; ...
FAIL boss.attack-any-footprint-cell: player moved instead of attacking 4,3; ...; no Hit event for the boss at 4,4
FAIL boss.bullet-hits-non-anchor-cell: bullet hit 0 enemies, expected 1
SELFTEST FAILED 3 (passed 132)
```

三个非锚点格（4,3）、（3,4）、（4,4）全部复现；锚点格（3,3）仍通过，与“只有左下角有效”的实测一致。改回 `Occupies` 后：

```
SELFTEST PASSED 135
```

### 55.5 全量验收

```
dotnet build tools\ModelHarness\ModelHarness.csproj -v q --nologo
已成功生成。
    0 个警告
    0 个错误

.\tools\run-game.ps1 --check
progression: format OK (catalog not wired yet)
TUNING OK (7 tables, 14 rows)
check: 88 ui keys, languages: zh, en
CHECK OK

.\tools\run-game.ps1 --selftest
SELFTEST PASSED 135

.\tools\run-game.ps1 --simulate --runs 10（两次）
avg levels 7.00 / 10、max level 7、avg kills 13.00、avg turns 133.00、deaths 10、total kills 130，两次逐字一致，且与修复前基线相同。
```

`--shot boss out\boss-hitbox.png` 与 `--shot board out\board.png` 均 `SHOT OK`；Unity 日志无 `error CS` / `Compilation failed`，脚本编译时间 0.8s。

### 55.6 文件

- Model：`Assets/Model/Levels/TurnEngine.cs`、`Assets/Model/Weapons/BulletResolver.cs`。
- 检查：`tools/ModelHarness/Tests/LevelTests.cs`（BossTests，新增 5 条）。
- 证据：`out/boss-hitbox.png`、`out/board.png`。
- 未改：关卡、数值表、行为树、Screens（View 缩放保持 0.8×Size）。
## 55. 全量代码注释（2026-12-06）

- 范围：`Assets/**`、`Packages/com.rougelike.core/**` 共 83 个 C# 文件；80 个有缺注释，3 个原本已完整。
- 每个方法/构造函数/接口方法/override/private 辅助方法都补中文 `/// <summary>`；复杂逻辑（五阶段、蓄力/后摇、BFS、蛇身补位、动画状态机、存档迁移、JSON/HTTP 等）补行内 `//` 说明。
- 机械核对：`git diff -U0 -- '*.cs'` 中新增/删除行全部是 `///` 或 `//`，非注释改动 0 行；共 1099 insertions / 2 deletions（2 行是旧注释被替换）。
- 覆盖率审计：约 463 个方法声明（排除字段/属性初始化误匹配），缺 `///` 的方法 0 个；带 `[MenuItem]` 等特性的方法也已有注释（审计脚本会把特性行误判为缺失，人工确认）。
- 验收：`dotnet build` 0 error；`--check` OK（88 keys）；`--selftest` 135；`test-checks` 19；`--simulate --runs 10` 两次逐字一致且仍为 avg 7.00 / kills 13.00 / turns 133.00；Unity 编译 0 error；`--shot board` / PlaySmoke OK。

## 56. 跳过键改空格 + Q/E 空技能槽（2026-12-06）

### 56.1 输入

- `GameBootstrap.ReadInput`：跳过回合从 `keyboard.eKey` 改为 `keyboard.spaceKey`；`eKey` 分支删除，E 不再触发任何动作。
- 开场提示分支仍在方向键/跳过键之前并提前 `return`：`anyKey`（含空格）只负责开始游戏，同一帧不会继续执行到 `RequestWait`。开场后的新一次空格才跳过回合。
- Q/E 没有绑定任何处理：不消耗行动点、不推进回合、不触发攻击/技能、不弹提示，仅作为技能槽预留键位。

### 56.2 HUD 技能槽

- `CombatHud` 新增两个空技能槽：半透明底色 + 四条 1×1 精灵边框 + 键位文字；不引用任何技能数据，始终为空槽。
- 位置：HUD 底行右侧，右边缘贴棋盘右边缘（`columns - 0.5`），Q 在左、E 在右；`Render` 每帧按当前关卡的 `Board.Columns / Rows` 重排，换棋盘尺寸不会跑位。
- 排序层：底色 10、边框 11、文字 12；低于商店覆盖层（50）和光圈（100），且位于棋盘上方，不压敌人血条/HP 数字。
- 文案：`ui.hud.skill.q`、`ui.hud.skill.e`（中英齐全）；`ui.combat.skip` 改为「空格 跳过 / Space skip」。

### 56.3 验证

```
dotnet build tools\ModelHarness\ModelHarness.csproj -v q --nologo
已成功生成。 0 个警告 0 个错误

.\tools\run-game.ps1 --check
check: 90 ui keys, languages: zh, en
CHECK OK

.\tools\run-game.ps1 --selftest
SELFTEST PASSED 135

.\tools\run-game.ps1 --simulate --runs 10（两次）
avg levels 7.00 / 10、max level 7、avg kills 13.00、avg turns 133.00、deaths 10、total kills 130，两次逐字一致，且与本轮改动前基线相同。

cmd /c tools\test-checks.cmd
TEST-CHECKS OK (19 cases)
```

- `--shot board out\space-skills.png`：`SHOT OK`，960×720 截图里第二行显示「空格 跳过」，右侧 Q/E 空槽边框与键标完整可见。
- `--shot shop out\space-skills-shop.png`：商店覆盖层与技能槽互不遮挡。
- `--shot boss out\space-skills-boss.png`：Boss 的 2×2 血条/HP 数字与技能槽互不遮挡。
- 英文临时切到 `locale=en` 截图 `out/space-skills-en.png`：第二行显示「Intents: idle   Space skip」，槽位显示「Q Skill / E Skill」；截图后已还原 `game.json`，工作区无该文件差异。
- Unity 日志无 `error CS` / `Compilation failed`，最近一次脚本编译时间 1.5s。

### 56.4 文件

- 代码：`Assets/Game/GameBootstrap.cs`（空格跳过、开场优先级、E 解绑）、`Assets/Game/CombatSession.cs`（注释）、`Assets/Screens/CombatHud.cs`（两个空槽）、`Assets/Editor/ShotTool.cs`（传入列数）。
- 文案：`Content/i18n/ui.csv`（`ui.combat.skip` 改文案，新增 `ui.hud.skill.q/e`）。
- 文档：`AGENTS.md`（砖 37 描述里的按键名）。
- 未改：`Assets/Model/**`、`Content/data/levels.json`、`Content/data/tuning/**`、任何数值表。
- 注：§37/§38 中出现的 E 键是当时的历史记录，本节记录新的键位；两节保留原文以免篡改验收历史。

## 57. 跨关携带完整角色状态 + 攻击道具（2026-12-06）

### 57.1 改动

- `RunCarry` 从「蛇头 HP + 长度 + 装备」扩展为完整快照：`MaxHp/Hp`、`BodyLength`、`SegmentHp[]`、`SegmentMaxHp[]`、`Equipment[]`、`WeaponId`、`RunGold`、`ExtraActionTurns`、`ItemCounts`；`Capture(RunState)` 一次拍全，`Capture(Actor)` 保留为只带角色字段的兼容入口。
- `RunCarry.Rebuild` 接收每节当前/最大 HP；身体节不再按本关 `segmentHp` 统一回满。
- `LevelBuilder.Create(..., RunCarry)` 重建蛇头 `MaxHp/Hp`、身体节当前/最大 HP 与装备、武器 id、`RunGold`、`ExtraActionTurns`、`ItemCounts`；按 `ItemCounts` 调 `RunState.RecomputeItemBonus` 后把 `ItemAttackBonus` 加回 `Player.Attack`。
- `CombatSession.TryAdvance` / `LoadIndex` 与 `CombatSimulator` 改用完整快照；商店扣金币时同步写回 `RunState.RunGold`。
- `ItemKind.Attack`、`items.json` 的 `item.favicon`（`kind=attack`、`amount=3`、`iconKey=sprites.item_favicon`）、`items.csv`、`ui.csv` 中英文案、`keys.json` 登记；A1 在 `(2,2)` 放一个测试道具。
- `PlayerPhase.ApplyItem` 对 Attack：`AddItem`、`Player.Attack += amount`、`ItemAttackBonus += amount`。

### 57.2 新增检查（8 条，总数 135 → 143）

```
  PASS carry.head-hp-and-max-preserved
  PASS carry.segment-hp-preserved
  PASS carry.segment-max-hp-preserved
  PASS carry.equipment-preserved
  PASS carry.weapon-preserved
  PASS carry.gold-and-extra-actions-preserved
  PASS item.attack-adds-three
  PASS carry.item-counts-and-attack-preserved
SELFTEST PASSED 143
```

- `carry.segment-hp-preserved` 用 4.5/6 两个受伤节，重建后仍小于各自最大 HP，专抓「下一关回满」。
- `carry.segment-max-hp-preserved` 用 7/11 两个非本关 `segmentHp=8` 的上限，防止统一用关卡配置覆盖。
- `item.attack-adds-three` 用真实移动拾取两枚 `item.favicon`，断言 2→5→8、`ItemAttackBonus` 3→6。
- `carry.item-counts-and-attack-preserved` 与不带快照的首关对比，断言新关 `Player.Attack` 正好多 6。

### 57.3 反验

每条新检查都做了「改坏 → 报错 → 改回 → 通过」：

| 检查 | 改坏点 | 结果 |
|---|---|---|
| carry.head-hp-and-max-preserved | `LevelBuilder` 的 `playerMaxHp` 固定用 `combat.PlayerHp` | FAIL 点名该检查 |
| carry.segment-hp-preserved | `Rebuild` 的 `hp` 固定取 `maxHp` | 同上 |
| carry.segment-max-hp-preserved | `Rebuild` 的 `maxHp` 固定取 `fallbackSegmentHp` | 同上 |
| carry.equipment-preserved | `Rebuild` 的 `equipmentId` 固定 null | 同上 |
| carry.weapon-preserved | `LevelBuilder` 的 `weaponId` 固定用 `combat.PlayerWeapon` | 同上 |
| carry.gold-and-extra-actions-preserved | `RunGold=0`、`RestoreExtraActions(0)` | 同上 |
| item.attack-adds-three | 删掉 `Player.Attack += def.Amount` | 同上 |
| carry.item-counts-and-attack-preserved | 不恢复 `ItemCounts`、不加 `ItemAttackBonus` | 同上 |

临时改坏脚本跑完自动恢复源文件；恢复后 `SELFTEST PASSED 143`，`git diff` 无残留。

### 57.4 全量验收

```
dotnet build Rougelike.sln -v q --nologo
    11 个警告
    0 个错误

dotnet build tools/ModelHarness/ModelHarness.csproj -v q --nologo
已成功生成。 0 个警告 0 个错误

.\tools\run-game.ps1 --check
TUNING OK (7 tables, 15 rows)
check: 92 ui keys, languages: zh, en
CHECK OK

.\tools\run-game.ps1 --selftest
SELFTEST PASSED 143

cmd /c tools\test-checks.cmd
TEST-CHECKS OK (19 cases)
```

模拟前后对比（`--simulate --runs 10`，同种子 12345..12354，两次逐字一致）：

```
before:
  avg levels: 7.00 / 10   max level: 7
  skill skill.move: 840
  skill skill.charge: 370
  avg kills: 13.00   avg turns: 133.00
  deaths: 10   total kills: 130

after:
  avg levels: 7.00 / 10   max level: 7
  skill skill.move: 840
  skill skill.charge: 380
  avg kills: 13.00   avg turns: 136.00
  deaths: 10   total kills: 130
```

差异来自跨关完整携带（香蕉剩余回合/受伤身体节等进入下一关）；A1 额外攻击徽章也已进图，模拟可能变，属预期。

Unity：`dotnet build Rougelike.sln` 0 error；batchmode 脚本编译日志无 `error CS` / `Compilation failed`；`.\tools\run-game.ps1 --shot board out\carry-board.png` → `SHOT OK ... screen=board`。

### 57.5 文件

- Model：`Assets/Model/Actors/RunCarry.cs`、`Actor.cs`、`Segment.cs`、`Runs/RunState.cs`、`Levels/LevelBuilder.cs`、`Levels/PlayerPhase.cs`、`Runs/CombatSimulator.cs`、`Items/ItemDef.cs`、`Shop/Shop.cs`。
- 接线：`Assets/Game/CombatSession.cs`、`Assets/Editor/ShotTool.cs`。
- 内容：`Content/data/items.json`、`Content/data/levels.json`、`Content/data/tuning/items.csv`、`Content/i18n/ui.csv`、`Content/keys.json`。
- 检查：`tools/ModelHarness/Tests/CarryTests.cs`（8 条）、`SessionTests.cs` / `LevelTests.cs` / `ProgressionTests.cs` 更新，`SelfTest.cs` 注册。
- 工具：`tools/lib/tuning-common.ps1`（items.kind 允许 attack）。
- 证据：`out/carry-board.png`、`out/baseline-sim-1.txt`、`out/after-sim-1.txt`。
- 未做：HUD 图标、开局房间、武器/装备/角色数值。

## 58. 即时消耗品不进入道具库存（2026-12-06）

### 58.1 语义

- 只有 `ItemKind.Attack`（永久道具）写入 `RunState.ItemCounts` 并计入 `ItemAttackBonus`。
- `Heal` / `ExtraAction` / `GrowBody` 仍然生效，但**不进入** `ItemCounts`；苹果/香蕉/草莓被吃掉后不会永久留在库存或 HUD。
- 只改 `PlayerPhase.ApplyItem`；HUD 的库存展示沿用已有数据，不做额外改动。

### 58.2 新增检查

`item.consumables-not-in-inventory`：一次连续拾取苹果、香蕉、草莓、攻击徽章，断言

- 苹果/香蕉/草莓 `ItemCount == 0`；
- 攻击徽章 `ItemCount == 1`、`ItemAttackBonus == 3`、`Player.Attack` 增加 3；
- 苹果回血、香蕉额外行动、草莓长身体仍然生效。

```
  PASS item.consumables-not-in-inventory
SELFTEST PASSED 144
```

### 58.3 反验

把 `_run.AddItem(def.Id);` 加回 `ItemKind.Heal` 分支 → `item.consumables-not-in-inventory` FAIL；恢复后 `SELFTEST PASSED 144`。`ExtraAction` / `GrowBody` 分支同样由该检查的计数断言覆盖。

### 58.4 全量验收

```
.\tools\run-game.ps1 --check
TUNING OK (7 tables, 15 rows)
check: 104 ui keys, languages: zh, en
CHECK OK

.\tools\run-game.ps1 --selftest
SELFTEST PASSED 144

.\tools\run-game.ps1 --simulate --runs 10（两次）
avg levels 7.00 / 10、max level 7、avg kills 13.00、avg turns 136.00、deaths 10、total kills 130；两次逐字一致，与 §57 记录的 136 一致（模拟不拾取攻击徽章，消耗品库存变化不影响战斗数值）。
```

### 58.5 文件

- `Assets/Model/Levels/PlayerPhase.cs`：Heal / ExtraAction / GrowBody 分支移除 `AddItem`；仅 Attack 保留。
- `tools/ModelHarness/Tests/CarryTests.cs`：新增 1 条检查。
- `AGENTS.md`、`Documents/gdd/concept.md`：明确 `ItemCounts` 只记永久攻击道具。
- `Documents/engineering/verification.md`：本节。
- 未动 HUD。

## 59. Boss 后摇可见 / 移动抖动 / 预警箭头（2026-12-06）

### 59.1 复现

- 场景：真实内容 `unit_boss_a5`（size 2、recovery 3、`wp_sword`、`tree.boss_basic`），玩家站在 Boss 2×2 足迹左缘，连续 `Wait()` 20 回合。
- 证据：`out/boss-trace.txt`（纯 Model，含“攻击一次后 Boss 移动”的场景 2）、`out/boss-view-trace.txt`（临时 View 探针：每回合 View 收到的 Hit 事件与 Boss 精灵补间偏移；探针代码已删除）。

20 回合 Model 节奏（每回合末状态）：

```
turn | intent   | charge | telegraph | recover | bossPos | bossHp | playerHp
   1 | Charge   |      1 | Left      |       0 | (4,4)   |     24 |       26
   2 | Recover  |      0 | null      |       3 | (4,4)   |     24 |       23   Attack(enemy_0->player)+Hit(player<-enemy_0,3)
   3 | Recover  |      0 | null      |       2 | (4,4)   |     24 |       23
   4 | Recover  |      0 | null      |       1 | (4,4)   |     24 |       23
   5 | Recover  |      0 | null      |       0 | (4,4)   |     24 |       23
   6 | Charge   |      1 | Left      |       0 | (4,4)   |     24 |       23
```

结论：**后摇、蓄力和预警方向的 Model 节奏都正确**，三个现象都落在表现层。

### 59.2 根因与修复

**A. 后摇“看不见”**

- Model 出手后 `BeginRecovery` 写入 `RecoverTurns=3`、`Intent=Recover`、`Telegraph=null`，之后 3 个环境阶段依次 3→2→1→0，期间不移动不蓄力；第 4 个阶段才重新蓄力。
- View 里后摇与待机都画成 `_palette.Food`，棋盘上完全一样；HUD 虽有“后摇”文字，但棋盘上没有可读状态。
- 修复：`ActorAnimator.Render` 在 `Intent == Recover` 时改用 `_palette.Wall`（冷灰）；蓄力紫、待机红、后摇灰三态可区分。
- `--shot boss` 增加断言：Boss 出手后那一帧必须是 `Recover`、`RecoverTurns=3`，且精灵颜色必须等于 `palette.Wall`。

**B. 每走一步都像受击**

- Model 事件层没有重复 Hit：`out/boss-view-trace.txt` 中所有移动/等待回合 `hits=[]`；`out/boss-trace.txt` 场景 2 的 Boss 移动回合也没有 Boss 的 `Hit`。事件列表每回合由 `BeginEvents()` 重建，不存在残留。
- 真正原因在 `ActorAnimator.Capture`：它把敌人的补间起点记成 `enemy.Position`（锚点），而 `Render` 的目标是足迹中心（锚点 + `(size-1)*0.5`）。2×2 Boss 因此每回合都从锚点弹回中心（实测 `offset=(-0.5,-0.5)`），移动回合还会斜着滑 1.5 格；这个“弹一下”看起来就是受击抖动，但因为 Model 没发 Hit，闪白并没有被真正触发。
- 修复：`Capture` 对敌人按 `(size-1)*0.5` 记录足迹中心（新增 `RecordCenter`），1×1 敌人行为不变；补间起点与 `Place` 的目标点使用同一个偏移。
- `--shot boss` 增加断言：2×2 Boss 的补间起点必须等于足迹中心，不等于就 `SHOT FAIL`。
- 连续命中仍只由真实 `Hit` 驱动：`PlayHit` 入口未改，只在拿到 `Hit` 事件时触发闪白/抖动。

**C. 预警箭头看不到**

- Model 蓄力时 `TelegraphDirection` 有值（检查 `boss.telegraph-set-during-charge`）。
- 箭头本身画得出来，但排序 `6` 低于 Boss 的 HP 数字（阴影 7 / 文字 8）；2×2 时箭头位于足迹中心偏上，底部会被 HP 数字压住。另外旧的 `--shot boss` 直接渲染 A5 初始态，Boss 还没进入射程，截图里根本没有预警。
- 修复：箭头 `sortingOrder` 提到 `TelegraphOrder = 9`（高于敌人血条与 HP 数字，低于伤害数字与覆盖层）；`--shot boss` 改为让 Boss 沿正式回合走到玩家身边、真实进入蓄力后再截图，并断言箭头可见、排序高于 HP 数字、水平居中、位于足迹中心偏上。
- `ActorHealthBar` 公开 `EnemyTopTextOrder`，断言不写魔法数。

### 59.3 新增检查（Model，`--selftest` 147）

- `boss.telegraph-set-during-charge`：真实 `unit_boss_a5` 站定后 `Intent=Charge`、`ChargeRemaining=1`、`TelegraphDirection=Left`、不移动。
- `boss.recovery-blocks-three-phases`：出手后连续 3 个环境阶段 `Intent=Recover`、`RecoverTurns` 2/1/0、不移动、不蓄力、`Telegraph=null`、不产生 Boss `Hit`；第 4 个阶段才重新蓄力。
- `boss.no-hit-event-on-move`：先用真实玩家攻击打 Boss 一次（必须产生 Boss `Hit`），再后退让 Boss 追；随后所有移动/等待回合的事件列表都不得含 Boss 的 `Hit`，且至少发生一次移动。

### 59.4 反验（改坏 → 报错 → 改回）

| 改坏 | 实际报错 |
| --- | --- |
| `StartCharge` 不写 `TelegraphDirection` | `FAIL boss.telegraph-set-during-charge: telegraph is null during charge`（共 `SELFTEST FAILED 7`，`boss.recovery-blocks-three-phases`、`boss.charge-one-telegraph-turn` 等同类检查也会失败） |
| `BeginRecovery` 把 `RecoverTurns` 置 0 | `FAIL boss.recovery-blocks-three-phases: recover turns 0 after the attack, expected 3`（`SELFTEST FAILED 8`） |
| `TryMoveEnemy` 移动后误发 Boss `Hit` | `FAIL boss.no-hit-event-on-move: boss got a Hit event on a move turn (3,2->2,2)`（`SELFTEST FAILED 1`） |
| `Capture` 改回只记锚点 | `SHOT FAIL: boss tween starts at (3.00, 4.00, -0.10), expected footprint center (3.50, 4.50, -0.10)` |
| 后摇颜色改回待机红 | `SHOT FAIL: boss recover color RGBA(1.000, 0.365, 0.365, 1.000) is not the recover wall color RGBA(0.227, 0.251, 0.333, 1.000)` |
| 箭头排序改回 6 | `SHOT FAIL: telegraph order 6 is not above enemy HP text 8` |

全部改回后 `SELFTEST PASSED 147`，`--shot boss` 恢复 `SHOT OK`。

### 59.5 全量验收

```
dotnet build tools\ModelHarness\ModelHarness.csproj
    0 个警告，0 个错误

.\tools\run-game.ps1 --check
TUNING OK (7 tables, 15 rows)
check: 108 ui keys, languages: zh, en
CHECK OK

.\tools\run-game.ps1 --selftest
SELFTEST PASSED 147

dotnet ... --simulate --runs 10 --seed 12345（两次逐字一致）
simulate: 10 runs, seed 12345..12354
  avg levels: 7.00 / 10   max level: 7
  skill skill.move: 840
  skill skill.charge: 380
  bt substream base seed: 12345
  avg kills: 13.00   avg turns: 136.00
  deaths: 10   total kills: 130

.\tools\run-game.ps1 --shot boss out\boss-behavior.png
SHOT TELEGRAPH visible id=enemy_0 dir=Left order=9 pos=(3.5,4.94)
SHOT BOSS ANCHOR OK from=(3.5,4.5)
SHOT BOSS RECOVER COLOR OK color=RGBA(0.227, 0.251, 0.333, 1.000) turns=3
SHOT BOSS OK turn=14 intent=Charge charge=1 telegraph=Left recover=0 pos=(3,4)
SHOT OK ... screen=boss

.\tools\run-game.ps1 --shot boss out\boss-telegraph.png
SHOT OK ... screen=boss
```

Unity batchmode 编译日志无 `error CS` / `Compilation failed`。模拟结果与本次改动前完全一致（本次没有改 Model 规则），并与 brick-64 的 `out/consumables-sim-1.txt` 相同：charge 380 / turns 136；`out/baseline-sim-1.txt` 是更早砖的旧基线（charge 370 / turns 133），差异不是本次引入的。

### 59.6 文件

- `Assets/Screens/ActorAnimator.cs`：`Capture` 按足迹中心记录补间起点；Recover 冷灰；`TelegraphOrder=9`。
- `Assets/Screens/ActorHealthBar.cs`：新增 `EnemyTopTextOrder`，供箭头排序断言。
- `Assets/Editor/ShotTool.cs`：`--shot boss` 真实走到蓄力态，断言箭头/补间起点/后摇颜色。
- `tools/ModelHarness/Tests/BossRhythmTests.cs`：3 条新检查；`SelfTest.cs` 注册。
- `Documents/engineering/verification.md`：本节。
- 未改关卡、数值表、行为树或无关 UI。

## 60. Demo 外壳 B1：商店鼠标可点 / 新手提示 / B5 端到端（2026-12-06）

### 60.1 商店鼠标可点

- 新增 `Assets/Screens/ShopView.cs`：在棋盘中央画一个固定面板，每条 offer 一行，显示「序号 + 名称 + 价格 + 治疗量」和右侧状态（点击购买/金币不足/生命已满）。
- 鼠标命中只做几何判定，真正的屏幕→世界换算仍留在 `GameBootstrap.TryMouseWorld`；点击命中行后调用 `GameBootstrap.BuyOffer(index)`，内部仍走 `CombatSession.TryBuy`（不改 Model 商店规则）。
- 键盘 1/2 与鼠标共用同一个 `BuyOffer` 入口；Tab/Esc 关闭；M 切局外；覆盖层打开时不处理移动，也不会误触右上角退出。
- 买不起的行变灰并显示「金币不足」；生命已满的行显示「生命已满」且界面层拦下购买（避免白花金币）。购买成功显示「已购买 {0}」并立即刷新金币/行状态。
- 面板固定在棋盘内部（960×720 下 `panel=1.4..6.6`），不压住 HUD 三行文字与 Q/E 技能槽。
- 调试接口新增 `buy_offer`：支持 `index` 或 `id`，返回 `ok/error/message/gold/hp/offer`，供无鼠标验收。

真实进程验证（0 金 + 满血 / 残血）：

```
buy_offer index=0, hp=26/26  -> ok=false error=ui.shop.disabled.full  message=生命已满
buy_offer index=0, hp=25/26  -> ok=false error=ui.shop.disabled.gold  message=金币不足
```

### 60.2 新手提示

- Hub 底部新增两行操作提示：`ui.hub.hint.controls` + `ui.hub.hint.controls2`，合起来是
  「WASD/方向键移动 · 撞击=攻击 · 空格跳过 · Tab 商店 · 鼠标悬停查看目标」；原 Enter/Esc 提示保留。
- 第一关（`Session.LevelIndex == 0`）进入时，`CombatHud` 在棋盘上沿与技能槽之间显示一次
  `ui.hint.first`「撞击敌人即攻击 · 空格跳过 · Tab 商店」，8 秒后自动消失，不拦输入、不重复显示。
- 结算块出现时 Hub 的三行提示隐藏，避免和「通关/本局结束」叠字。

### 60.3 结局文本修复

- 原先 B5 清层后 HUD 仍显示 `ui.combat.cleared`「本层清空 — 走进传送门」，但终章没有下一关。
- 新增 `ui.combat.ending`「本层清空 — {0}」；`GameBootstrap.CurrentEndingText()` 在 `Session.IsAtEnding` 时把章节结局 key（`ending.b` → 「结局 B」）传给 HUD。
- 回 Hub 路径保持 brick-66 的结算块：`ReturnToHub("ui.hub.result.clear")`，`/state` 增加 `hubResult` 字段（`titleKey/title/levelReached/kills/runGold`）。

### 60.4 B5 端到端（真实 Unity 进程）

启动：`Unity.exe -batchmode -projectPath . -executeMethod Rougelike.EditorTools.PlaySession.Start`，
日志 `[Bootstrap] pid=19376 ... debug=http://127.0.0.1:8787/`。

```
BOOT        screen=run  level=A1
EXIT_RUN    screen=hub
HUB_START   screen=run  seed=12346
GOTO_B5     ok=True level=B5 status=playing enemies=3
WIN_HOLD    ok=True defeated=3 screen=run status=cleared portal=13,7
WIN_SETTLE  ok=True screen=hub title=通关 levelReached=10
STATE       screen=hub level=B5 status=cleared hubTitle=通关 hubLevel=10
```

`/state` 关键片段（完整输出见 `out/b1-e2e-final-hub-ending.json`）：

```json
{
  "screen": "hub",
  "chapter": "B",
  "level": "B5",
  "status": "cleared",
  "hp": 26,
  "maxHp": 26,
  "hubResult": {
    "titleKey": "ui.hub.result.clear",
    "title": "通关",
    "levelReached": 10,
    "kills": 0,
    "runGold": 0
  }
}
```

调试动作：

- `goto_level`：`{"action":"goto_level","args":{"levelId":"B5"}}` 或 `{"index":9}`；跳关时把当前角色状态拍成 `RunCarry` 快照并重建目标关，`LevelsCleared` 记为跳过的层数。
- `win_level`：先对所有存活敌人调用 `Actor.TakeDamage`，再调用 `CombatSession.Wait()` 走正式五阶段结算；`settle=true`（默认）继续 `FinishTurn` 触发结局/回 Hub，`settle=false` 停在清层态供截图。

截图（真实进程 `/shot`）：

- `out/ending-b5.png`：B5 清层，HUD 显示「本层清空 — 结局 B」，传送门已开。
- `out/hub-ending.png`：回到 Hub，显示「通关 / 到达层数 10」。

### 60.5 反验

把 `ShopView.HitTest` 强制改成始终返回 -1：

```
SHOT FAIL: button 'shop-row1' is not clickable
FAIL（exit 1）
```

改回后 `--shot shop` 恢复 `SHOT OK`，并输出：

```
SHOT SHOP OK gold=12 hp=20/26 row1='1) 小回血  10 金  治疗 5' [点击购买] row2='2) 大回血  18 金  治疗 10' [金币不足] panel=1.4..6.6
SHOT HIT shop-row1 OK
SHOT HIT shop-row2 OK
```

### 60.6 全量验收

```
dotnet build tools/ModelHarness/ModelHarness.csproj   -> 0 警告 / 0 错误
.\tools\run-game.ps1 --check                           -> check: 119 ui keys, languages: zh, en; CHECK OK
.\tools\run-game.ps1 --selftest                        -> SELFTEST PASSED 147
.\tools\run-game.ps1 --simulate --runs 10（两次逐字一致）
  avg levels 7.00 / 10, max level 7, avg kills 13.00, avg turns 136.00, deaths 10, total kills 130
.\tools\run-game.ps1 --shot shop out\shop-b1.png       -> SHOT OK, screen=shop
.\tools\run-game.ps1 --shot hub  out\hub-b1.png        -> SHOT OK, screen=hub
.\tools\run-game.ps1 --shot board out\board-b1.png     -> SHOT OK, screen=board
PlaySmoke                                               -> SMOKE OK level=A-A1 turn=2 test=True
Unity batchmode 编译                                     -> 0 error CS
```

### 60.7 文件与文案 key

- 新增：`Assets/Screens/ShopView.cs`、`Assets/Screens/ShopView.cs.meta`。
- 修改：`Assets/Game/GameBootstrap.cs`、`Assets/Game/GameDebugSurface.cs`、`Assets/Game/CombatSession.cs`、
  `Assets/Screens/CombatHud.cs`、`Assets/Screens/HubView.cs`、`Assets/Editor/ShotTool.cs`、`Content/i18n/ui.csv`。
- 新增 key：`ui.shop.row`、`ui.shop.click`、`ui.shop.disabled.gold`、`ui.shop.disabled.full`、
  `ui.shop.panel.hint`、`ui.shop.bought`、`ui.shop.error`、`ui.hub.hint.controls`、`ui.hub.hint.controls2`、
  `ui.hint.first`、`ui.combat.ending`。
- 更新 key：`ui.shop.title`（加入「点击」）。
- 未改 `Assets/Model/`、关卡、数值表或 tuning CSV。

### 61.1 单存档槽 + 继续游戏

- 新增 `Assets/Game/RunSave.cs`：独立槽位 `run`，写 `version / seed / levelIndex`、`RunCarry` 全字段与 `RunStats` 六项；读取失败返回错误文本，绝不把坏档异常抛进游戏循环。
- `CombatSession.TryResume` 与私有恢复构造函数：按存档 seed/levelIndex 从该关开头重建，`RunStats` 可注入；地图与敌人按种子重生成，玩家 HP/身体节/装备/武器/金币/香蕉/永久道具按 `RunCarry` 恢复。
- `GameBootstrap`：`StartRunFromHub` 先删旧档再写新档；`ExitRunToHub` 先写档再回 Hub；`AdvanceLevel` 切关成功后写档；死亡、B5 通关删档；Hub 有档时显示「继续游戏」并参与鼠标命中。`/state` 增加 `hasRunSave / runSave`，新增 `continue_run` 动作。
- `HubView`：新增 `ui.hub.continue`（中英）与 Continue 按钮；无档时 `SetActive(false)` 且 `HitTest` 跳过，有档时隐藏两行操作提示避免三按钮挤压。
- `Assets/Editor/ShotTool.cs` 增加 `hub-save`（构造真实 run 存档后渲染 Hub），`--shot hub` 读取实际槽位；`Assets/Editor/PlaySmoke.cs` 增加「退出写档 → 继续恢复 → 新局覆盖」检查。

### 61.2 测试存档路径修正

项目 `Temp/` 会在 Unity 启动时被清空（用 sentinel 文件实测：启动后目录消失），跨进程验证「继续游戏」时上一次的 `run.json` 会先被 Unity 删掉。因此测试模式存档根目录改到 `UserSettings/TestSaves/`：同样被 `.gitignore` 忽略、与玩家真实存档隔离，但跨进程保留；正式运行仍用 `persistentDataPath/saves`。`GameBootstrap.SavesRootFor` 是唯一入口，`/shot` 与 PlaySmoke 复用同一路径。

### 61.3 存档 JSON 示例（真实 `UserSettings/TestSaves/run.json`，节选）

```json
{
  "version": 3,
  "savedAtUtc": "2026-12-06T09:36:40.2998950Z",
  "data": {
    "version": 1,
    "seed": 12346,
    "levelIndex": 0,
    "carry": {
      "maxHp": 26,
      "hp": 26,
      "bodyLength": 2,
      "segmentHp": [8],
      "segmentMaxHp": [8],
      "equipment": [null],
      "weaponId": "wp_sword",
      "runGold": 2,
      "extraActionTurns": 0,
      "itemCounts": { "item.favicon": 1 }
    },
    "stats": {
      "kills": 1,
      "eliteKills": 0,
      "bossKills": 0,
      "itemsGained": 0,
      "levelsCleared": 0,
      "runGold": 2
    }
  }
}
```

### 61.4 验证结果

```
dotnet build Rougelike.sln                         -> 11 warning / 0 error（Unity 生成工程引用警告，非本次新增）
dotnet build tools/ModelHarness/ModelHarness.csproj -> 0 warning / 0 error
.\tools\run-game.ps1 --check                       -> check: 121 ui keys, languages: zh, en; CHECK OK
.\tools\run-game.ps1 --selftest                    -> SELFTEST PASSED 147
.\tools\run-game.ps1 --simulate --runs 10（两次）  -> 逐字一致，avg levels 7.00 / kills 13.00 / turns 136.00 / deaths 10
.\tools\run-game.ps1 --shot hub out\hub-nosave.png -> SHOT OK ... screen=hub hasRunSave=False
.\tools\run-game.ps1 --shot hub-save out\hub-save.png -> SHOT OK ... screen=hub-save hasRunSave=True
.\tools\run-game.ps1 --shot hub out\hub-after-save.png -> SHOT OK ... screen=hub hasRunSave=True; SHOT HIT ui.hub.continue OK
PlaySmoke                                          -> SMOKE OK ... save=exit+continue+overwrite
Unity batchmode 编译                               -> 0 error CS / Compilation failed
```

真实 PlaySession 端到端（`-batchmode -executeMethod PlaySession.Start`）：

```
BOOT          screen=run seed=12345 hasRunSave=false
HUB_START     screen=run seed=12346 hasRunSave=true
PICKUP+MOVE   head=(2,1) turn=14 gold=2 item.favicon=1（香蕉生效又到期）
EXIT_RUN      screen=hub hasRunSave=true; runSave={seed:12346,hp:26,runGold:2,kills:1,itemCounts:{item.favicon:1}}
CONTINUE_RUN  screen=run seed=12346 levelIndex=0 hp=26 gold=2 kills=1 items={item.favicon:1}
RESTART_PROC  pid 10224 -> 13776；/state hasRunSave=true -> continue_run 仍恢复 seed=12346 hp=26 gold=2 item.favicon=1
HUB_START     seed 12347；runSave.seed 由 12346 覆盖为 12347
DEATH         wait x116 -> screen=hub hp=0 status=dead hasRunSave=false
END_B5        goto_level B5 + win_level -> screen=hub hasRunSave=false
CORRUPT       run.json='{not valid json' -> continue_run ok=false, 回到 Hub, 文件被 SaveService.Delete 删除，进程仍存活
NO_SAVE       continue_run -> ok=false error="save slot 'run' does not exist"，停留 Hub
```

截图：`out/hub-nosave.png`（只有开始/退出）、`out/hub-save.png`（三按钮，Continue 可点）、`out/hub-after-save.png`（用真实存档文件再次渲染）、`out/hub-result-continue.png`（退出结算 + 继续按钮）。

### 61.5 反验

把 `RunSave.ToJson` 的 `hp` 临时固定写成 `0f`：

```
SMOKE FAIL: resumed hp 1, expected 26（exit 1）
```

改回 `carry.Hp` 后 PlaySmoke 恢复 `SMOKE OK ... save=exit+continue+overwrite`（exit 0）。

### 61.6 文件与 key

- 新增：`Assets/Game/RunSave.cs`、`Assets/Game/RunSave.cs.meta`。
- 修改：`Assets/Game/CombatSession.cs`、`Assets/Game/GameBootstrap.cs`、`Assets/Game/GameDebugSurface.cs`、
  `Assets/Screens/HubView.cs`、`Assets/Editor/PlaySmoke.cs`、`Assets/Editor/ShotTool.cs`、`Content/i18n/ui.csv`、
  `tools/run-game.ps1`、`AGENTS.md`。
- 新增 key：`ui.hub.continue`、`ui.hub.save.corrupt`。
- 未改 `Assets/Model/`（规则/数值）、关卡、tuning CSV 或共享层 `Packages/com.rougelike.core`。

## 62. 效果系统：数据驱动 effects（2026-12-06）

### 62.1 目标与实现

把 `PlayerPhase.ApplyItem` 里的 `switch (ItemKind)` 换成数据驱动的 `effects`，旧四种道具行为完全不变。

新增 `Assets/Model/Effects/`：

| 文件 | 职责 |
|---|---|
| `EffectTrigger.cs` / `EffectTarget.cs` | 触发时机与作用对象枚举 |
| `EffectTypes.cs` | 内置类型名常量（damage/heal/stat/grant-action/grow-body） |
| `EffectDef.cs` | 效果定义与 JSON 解析；`Type` 必填，`ChancePercent` 默认 100，`Order` 默认 0 |
| `EffectContext.cs` | RunState/Source/Target/Cell/Item/Weapon/Turn/Random/HitIndex |
| `IEffectHandler.cs` | Handler 接口（Type/CanApply/Apply） |
| `EffectRegistry.cs` | 注册/查找；静态构造里显式注册五个内置 Handler，不用反射 |
| `EffectService.cs` | `Trigger` / `ApplyAll`；Order 升序稳定排序，概率只用 context.Random、0/100 不消耗随机数；未注册 Type 抛 `EffectException` |
| `EffectTargetResolver.cs` | 把 Self/TriggerSource/Target/AllEnemies/RandomEnemy/Cell 解析成角色 |
| `Handlers/` | `DamageEffectHandler` / `HealEffectHandler` / `GrantActionEffectHandler` / `GrowBodyEffectHandler` / `StatEffectHandler` 五个 Handler |

新增 `Assets/Model/Items/ItemService.cs`：`Acquire(RunState, itemId, count)` 返回 `ItemAcquireResult`。AutoUse 立即执行 OnPickup+OnUse；Passive 只登记永久攻击道具并执行 OnPickup；Inventory 是占位（背包未实现，返回失败并保留地上掉落物）。

旧 `kind` → effects 合成规则（JSON 没有 `effects` 时生效）：

| 旧 kind | 合成效果 | 触发 | UseMode |
|---|---|---|---|
| `heal` | `heal` amount | OnUse | AutoUse |
| `extraAction` | `grant-action` durationTurns | OnUse | AutoUse |
| `grow` | `grow-body` amount | OnUse | AutoUse |
| `attack` | `stat` / `stat=attack` amount | OnPickup | Passive |

`Content/data/items.json` 四个道具改为显式 effects：

| 道具 | kind（兼容） | useMode | effects |
|---|---|---|---|
| `item.apple` | heal | autoUse | heal 5，onUse，self |
| `item.banana` | extraAction | autoUse | grant-action 5，onUse，self |
| `item.strawberry` | grow | autoUse | grow-body 1，onUse，self |
| `item.favicon` | attack | passive | stat attack 3，onPickup，self |

`PlayerPhase.ApplyItem` 现在只调用 `ItemService.Acquire(...).Success`；`RunState.RecomputeItemBonus` 改为按 `ItemDef.PermanentAttackBonus`（effects 里的 stat/attack）重算，`kind` 不再决定执行逻辑。

### 62.2 新增自检（8 条）

```
PASS effect.registry-has-builtins
PASS effect.chance-zero-never
PASS effect.chance-hundred-always
PASS effect.order-is-stable
PASS effect.unregistered-type-throws
PASS item.effects-parse-from-json
PASS item.legacy-kind-fallback
PASS item.old-four-behaviors-unchanged
```

- `effect.order-is-stable` 用测试专用 `RecordingEffectHandler` + 独立 `EffectRegistry`，断言同一 Order 保持列表顺序、OnUse 过滤后顺序仍稳定。
- `item.old-four-behaviors-unchanged` 走真实 `TurnEngine.Move`：苹果 26→25、香蕉 2 行动/5 回合、草莓 +1 节、favicon Attack+3 且进 ItemCounts/ItemAttackBonus。

### 62.3 验证结果

```
dotnet build tools/ModelHarness                        -> 0 warning / 0 error
.\tools\run-game.ps1 --check                           -> check: 130 ui keys, languages: zh, en; CHECK OK
.\tools\tuning.ps1 -Verify                             -> TUNING OK (7 tables, 15 rows)
.\tools\run-game.ps1 --selftest                        -> SELFTEST PASSED 155
.\tools\run-game.ps1 --simulate --runs 10（两次）       -> 逐字一致：
                                                          avg levels 7.00 / max level 7
                                                          avg kills 13.00 / avg turns 136.00 / deaths 10
                                                          skill.move 840 / skill.charge 380 / total kills 130
cmd /c tools\test-checks.cmd                           -> TEST-CHECKS OK (19 cases)
.\tools\run-game.ps1 --shot board out\effect-board.png -> SHOT OK ... 960x720 seed=12345 level=A-A1 screen=board
Unity batchmode 编译                                    -> 日志无 error CS / Compilation failed（SHOT OK）
```

模拟前后对比：迁移前基线就是 `avg 7.00 / max 7 / kills 13.00 / turns 136.00 / deaths 10`；迁移后两次仍逐字一致，未漂移。`--check` 的 ui key 数保持 130（本次不新增文案）。

### 62.4 反验（改坏 → 点名报错 → 改回）

在系统临时目录复制 `Assets/Model`、`Packages/com.rougelike.core/Runtime`、`tools/ModelHarness`、`Content`，逐条改坏后跑 `--selftest`；每条都命中对应检查并退出 1，临时目录全部清理：

| 改坏点 | 命中检查 |
|---|---|
| 删掉 `EffectRegistry` 里 `HealEffectHandler` 的注册 | `effect.registry-has-builtins` |
| `ChancePercent <= 0` 改为返回 true | `effect.chance-zero-never` |
| `ChancePercent >= 100` 改为返回 false | `effect.chance-hundred-always` |
| `OrderBy` 改为 `OrderByDescending` | `effect.order-is-stable` |
| 未注册 Type 从抛异常改为 `continue` 跳过 | `effect.unregistered-type-throws` |
| 苹果 effect 的 amount 5 改为 4 | `item.effects-parse-from-json` |
| 旧 kind attack 合成金额 `def.Amount` 改为 `def.Amount + 1` | `item.legacy-kind-fallback` |
| `StatEffectHandler` 的 `Attack += effect.Amount` 改为 `+= 0` | `item.old-four-behaviors-unchanged` |

改回后干净树 `SELFTEST PASSED 155`。

### 62.5 文件与边界

- 新增：`Assets/Model/Effects/` 下 15 个 `.cs`（含 `Handlers/` 五个 Handler）、`Assets/Model/Items/ItemService.cs`、
  `tools/ModelHarness/Tests/EffectTests.cs`，以及对应 `.meta`。
- 修改：`Assets/Model/Items/ItemDef.cs`、`Assets/Model/Levels/PlayerPhase.cs`、`Assets/Model/Runs/RunState.cs`、
  `Content/data/items.json`、`tools/ModelHarness/SelfTest.cs`。
- 文档：`AGENTS.md`（效果系统一节 + 砖 49）、本文件。
- 未改：关卡、武器、`Content/data/tuning/*.csv`、共享层 `Packages/com.rougelike.core`、ui.csv / keys.json。
- 未做：背包、掉落、武器选择、新武器、新道具。`ItemUseMode.Inventory` 只保留枚举，`Acquire` 明确返回失败。

## 63. 武器攻击管线与两把测试武器（2026-12-06）

### 63.1 目标与实现

把「一次攻击」和「成功移动触发的武器效果」下沉成通用原语，不为某把武器写 `if (weapon.Id == ...)`；两把测试武器只用于自检，不进模拟、不进初始武器、不做选择 UI。

| 文件 | 职责 |
|---|---|
| `Assets/Model/Weapons/TriggerDef.cs` | `{ on, every, effects }` 触发器定义与校验；每条 effect 的 Trigger 由容器覆写为 `on` |
| `Assets/Model/Weapons/WeaponService.cs` | `ResolveMelee`（一次 Attack + 每段 Hit + 补 Death）、`ResolveMoveTriggers`（MoveSteps / Every / 随机敌人）、FNV 确定性随机子流 |
| `Assets/Model/Weapons/WeaponDef.cs` | `CanAttack` / `HitCount` / `OnHitEffects` / `Triggers` 解析与校验；`WeaponState.MoveSteps` |
| `Assets/Model/Effects/EffectContext.cs` | 只读 `Emit` 事件出口 + 无参/带 emit 两个构造（旧对象初始化写法不受影响） |
| `Assets/Model/Effects/Handlers/DamageEffectHandler.cs` | 真实掉血后发 `Hit`；主目标用本次命中的具体格（Boss 非锚点格正确） |
| `Assets/Model/Effects/EffectTrigger.cs` | 新增 `OnMove` |
| `Assets/Model/Levels/PlayerPhase.cs` | 近战分支改调 `WeaponService.ResolveMelee`；成功移动后调 `ResolveMoveTriggers` |
| `Assets/Model/Levels/WeaponPhase.cs` | `CanAttack=false` 时远程武器也不自动开火 |

关键接口：

```csharp
public static WeaponAttackResult ResolveMelee(RunState run, Actor attacker, Actor target,
    WeaponState weapon, int turn, Action<CombatEvent> emit);
public static (int Damage, bool Killed) ResolveMoveTriggers(RunState run, Actor actor,
    WeaponState weapon, int turn, Action<CombatEvent> emit);
```

- 一次攻击只发一条 `Attack`；每段真实命中发一条 `Hit`；击杀补一条 `Death`，顺序固定为 Attack → Hit → Death。
- `OnHitEffects` 为空：每段走 `Actor.DamageAgainst` 的默认伤害；非空：每段执行 `EffectService.Trigger(OnHit, ...)`，不再叠加默认伤害（避免双倍）。
- 每段随机：`hash(run.Seed, attacker.Id, turn, hitIndex, "weapon")`；移动触发：`hash(run.Seed, actor.Id, turn, MoveSteps, "move:<triggerIndex>")`；不使用 `System.Random`。
- `CanAttack=false` 撞敌人 = 撞墙：已转向、不移动、不扣行动点、不推进回合、无伤害/事件，`Move` 提前返回。
- `WeaponState.MoveSteps` 每次真实改变位置只 +1（撞墙/撞敌人不计，多个触发器不重复加）；`WeaponState` 每关重建，跨关不保留。

数据：

- `Content/data/weapons.json` 新增 `wp_double_strike`（melee / damage 2 / hitCount 2 / onHitEffects `[{type:damage, chancePercent:50}]`）与 `wp_step_bolt`（melee / damage 1 / canAttack false / triggers `[{on:move, every:2, effects:[{type:damage, target:randomEnemy, amount:3}]}]`）。
- `Content/i18n/ui.csv` 新增 4 个 key：`weapon.doubleStrike` / `.desc`、`weapon.stepBolt` / `.desc`（`--check` 的 ui key 数 130 → 134）。
- `Content/data/tuning/weapons.csv` 新增 `canAttack,hitCount` 两列；`onHitEffects` / `triggers` 是结构字段，留在 JSON（已在 AGENTS 说明）。

### 63.2 新增自检（7 条）

```
PASS weapon.default-sword-single-hit
PASS weapon.double-strike-two-hits
PASS weapon.double-strike-chance-per-hit
PASS weapon.can-attack-false-blocks
PASS weapon.move-trigger-every-two
PASS weapon.move-trigger-deterministic
PASS weapon.attack-events-order
```

- `weapon.default-sword-single-hit`：`wp_sword` 没有新字段时 HitCount=1、无 on-hit/triggers；真实 `Move` 撞敌人仍只有 1 次 Attack + 1 次 Hit、伤害 2、无 Death。
- `weapon.double-strike-two-hits`：JSON 解析出 hitCount 2 / 50%；同 seed 两次重建的命中段数与伤害一致；把概率改成 100% 后两段都落地，段号 0/1、总伤害 4。
- `weapon.double-strike-chance-per-hit`：0% 不掉血不发 Hit；100% 两段全中；50% 在 64 个 seed 内必须出现「恰好 1 段命中」，证明两段各用一条子流（共用一次判定永远只会 0 或 2 段）。
- `weapon.can-attack-false-blocks`：`wp_step_bolt` 撞敌人后位置/朝向/行动点/回合/敌人 HP 不变，且没有 Attack/Hit/Death。
- `weapon.move-trigger-every-two`：第 1 步 MoveSteps=1 不触发；第 2 步触发一次 3 点伤害；第 3 步不再触发。
- `weapon.move-trigger-deterministic`：两个敌人的同 seed 两局，第二次移动都命中同一个敌人且 Hit 顺序一致。
- `weapon.attack-events-order`：两段全中时事件恰为 Attack + Hit + Hit，Amount 与 `Hits` 段号顺序一致；一击致死时为 Attack + Hit + Death 且不再有第二段。

### 63.3 验证结果

```
dotnet build tools\ModelHarness                        -> 0 warning / 0 error
.\tools\tuning.ps1 -Verify                             -> TUNING OK (7 tables, 17 rows)
.\tools\run-game.ps1 --check                           -> check: 134 ui keys, languages: zh, en; CHECK OK
.\tools\run-game.ps1 --selftest                        -> SELFTEST PASSED 162
.\tools\run-game.ps1 --simulate --runs 10（两次）       -> 逐字一致：
                                                          avg levels 7.00 / max level 7
                                                          avg kills 13.00 / avg turns 136.00 / deaths 10
cmd /c tools\test-checks.cmd                           -> TEST-CHECKS OK (19 cases)
.\tools\run-game.ps1 --shot board out\weapon-board.png -> SHOT OK ... 960x720 seed=12345 level=A-A1 screen=board
Unity batchmode 编译                                    -> 日志无 error CS / Compilation failed（SHOT OK）
```

模拟两次输出逐字相同，且与改动前基线 `avg 7.00 / kills 13.00 / turns 136.00 / deaths 10` 一致；两把测试武器没有进入 `game.json`、模拟器和初始武器。

### 63.4 反验（改坏 → 点名报错 → 改回）

在系统临时目录复制 `Assets/Model`、`Packages/com.rougelike.core/Runtime`、`tools/ModelHarness`、`Content`，逐条改坏后跑 `--selftest`，每次都用改回的原文覆盖并清理临时目录：

| 改坏点 | 命中检查 |
|---|---|
| `WeaponDef.FromJson` 的 hitCount 缺省从 1 改成 2 | `weapon.default-sword-single-hit` |
| `ResolveMelee` 的循环上限从 `hitCount` 改成 1 | `weapon.double-strike-two-hits` |
| 每段随机都用 `hitIndex = 0` 的子流 | `weapon.double-strike-chance-per-hit` |
| 删掉 `PlayerPhase` 的 `CanAttack` 拦截 | `weapon.can-attack-false-blocks` |
| `MoveSteps % every != 0` 改成 `== 0` | `weapon.move-trigger-every-two` |
| 移动触发的 `Random` 改成 null | `weapon.move-trigger-deterministic` |
| `Attack` 事件的 TargetId 改成 null | `weapon.attack-events-order` |

7 条全部命中；改回后干净树 `SELFTEST PASSED 162`。

### 63.5 文件与边界

- 新增：`Assets/Model/Weapons/TriggerDef.cs`、`Assets/Model/Weapons/WeaponService.cs`（含 `.meta`）、`tools/ModelHarness/Tests/WeaponPipelineTests.cs`。
- 修改：`Assets/Model/Effects/EffectTrigger.cs`、`EffectContext.cs`、`EffectDef.cs`、`Handlers/DamageEffectHandler.cs`、`Assets/Model/Weapons/WeaponDef.cs`、`WeaponDatabase.cs`、`Assets/Model/Levels/PlayerPhase.cs`、`WeaponPhase.cs`、`Content/data/weapons.json`、`Content/i18n/ui.csv`、`Content/data/tuning/weapons.csv`、`tools/lib/tuning-common.ps1`、`tools/lib/tuning-csv.ps1`、`tools/tuning.ps1`、`tools/ModelHarness/SelfTest.cs`。
- 文档：`AGENTS.md`（武器攻击管线一节 + 数值总表列 + 砖 50）、本文件。
- 未改：关卡、角色、初始武器（`game.json` / `progression.json`）、道具、共享层 `Packages/com.rougelike.core`。
- 未做：背包、掉落、武器选择 UI、武器切换。

# 数据表规格（GDD-数据）

> 状态：**规格已写，尚未实现**。现有 `actors.json` / `weapons.json` 需要按本文迁移。
> 关联：`combat-bullets.md`（远程武器表细节）、`gdd-maps-endings.md`（章节表）、`gdd-progression.md`（成长与货币）。

---

## 0. 三条原则

1. **一张表一个概念**。单位、远程武器、道具、章节各一张，字段不跨表重复。
2. **权威在 `Content/data/`**。改数值只改 JSON，代码里不出现魔法数字（`AGENTS.md` 硬约定 2）。
3. **美术只存 key**，key → 路径的映射放在 `Content/keys/asset_keys.json`。换图只改一处，`--check` 能验证图真的存在。

---

## 1. 单位表：`units.json`

覆盖**玩家 / 普通怪 / 精英 / boss** 四类。

> **提案：一张表**。理由：精英是普通怪的数值强化版、boss 也有同样的属性字段；
> 拆成三张表会让「同名字段不同含义」慢慢漂移。用 `tier` 区分，`--check` 按 tier 校验必填项。
> 如果你坚持「角色表 / boss 表」分开，我按 §1.4 拆。

### 1.1 字段

| 字段 | 类型 | 必填 | 说明 |
|---|---|---|---|
| `id` | string | ✓ | 唯一 id，如 `player` / `rat` / `boss_warden` |
| `tier` | enum | ✓ | `player` / `normal` / `elite` / `boss` |
| `nameKey` | string | ✓ | 文案 key（`ui.csv` 中英两列都要有） |
| `art.sprite` | string | | 单位立绘/贴图 key |
| `art.preview` | string | | 图鉴/表里的 2D 预览图 key |
| `hp` | int | ✓ | 基础血量 |
| `atk` | int | ✓ | 攻击力 |
| `def` | int | ✓ | 防御力 |
| `move` | int | ✓ | **每回合可行动次数** |
| `size` | int | ✓ | 占地格数（1=1×1，2=2×2，boss 常用 2~3） |
| `attackRange` | int | ✓ | 初始攻击范围（格） |
| `bodyLength` | int | 仅 player | 初始身体长度（默认 2） |
| `hp` | int | ✓ | 基础血量。**玩家：头部血量**（见下方说明） |
| `segmentHp` | int | 仅 player | **每一节身体的独立血量**（已定 **8**） |
| `weapons` | string[] | ✓ | 携带武器 id（玩家：一局只能 1 件） |
| `items` | string[] | | 初始携带道具（局外成长带进来的） |
| `eliteOf` | string | 仅 elite | 对应普通怪 id（`--check` 验证存在且 tier=normal） |
| `goldDrop` | int | ✓ | 击杀掉落**局内金币** |
| `metaGoldDrop` | int | | 击杀掉落**局外金币**（boss/精英才给） |

### 1.2 示例

```json
{
  "units": [
    {
      "id": "player", "tier": "player", "nameKey": "actor.player",
      "art": { "sprite": "art.unit.snake_head", "preview": "ui.preview.snake" },
      "hp": 26, "atk": 2, "def": 1, "move": 1, "size": 1, "attackRange": 1,
      "bodyLength": 2, "segmentHp": 13,
      "weapons": ["wp_sword"], "items": [], "goldDrop": 0
    },
    {
      "id": "rat", "tier": "normal", "nameKey": "actor.rat",
      "art": { "sprite": "art.unit.rat", "preview": "ui.preview.rat" },
      "hp": 5, "atk": 1, "def": 0, "move": 1, "size": 1, "attackRange": 1,
      "weapons": ["wp_claw"], "goldDrop": 1
    },
    {
      "id": "rat_elite", "tier": "elite", "nameKey": "actor.rat.elite",
      "art": { "sprite": "art.unit.rat_elite", "preview": "ui.preview.rat_elite" },
      "hp": 12, "atk": 2, "def": 1, "move": 1, "size": 1, "attackRange": 1,
      "eliteOf": "rat", "weapons": ["wp_claw"], "goldDrop": 5, "metaGoldDrop": 1
    },
    {
      "id": "boss_warden", "tier": "boss", "nameKey": "actor.boss",
      "art": { "sprite": "art.unit.warden", "preview": "ui.preview.warden" },
      "hp": 32, "atk": 2, "def": 1, "move": 1, "size": 2, "attackRange": 1,
      "weapons": ["wp_smash", "rw_bow"], "goldDrop": 20, "metaGoldDrop": 5
    }
  ]
}
```

### 1.3 玩家血量（已定方向，数值待定）

`hp` = **头部血量**；`segmentHp` = **每一节身体的血量**。身体节**不再每回合自动回血**：原 `regenPerTurn` 已移除，后续改由道具效果提供。

- 头有独立血条，**头死＝整条蛇死**。
- 身体节不会自己回血；后续的回血类道具/装备需要显式效果实现，不能依赖已删除的 `regenPerTurn`。
- **死亡的身体节不再生**。
- 已定数值：**`segmentHp = 8`**；不再有默认每回合回血速率。

> 血量仍用浮点（百分比公式可能产生 52.5 这类小数），显示时再取整。

### 1.4 `--check` 必须抓住

- `id` 重复；`tier` 非法
- 必填字段缺失或类型不对；`hp/atk/def/move/size/attackRange` 越界（如 `size<1`、`hp<1`）
- `tier=player` 却没有 `bodyLength`，或者出现两个 player
- `tier=elite` 却没有 `eliteOf`，或 `eliteOf` 指向不存在/非 normal 的单位
- `weapons` / `items` 引用不存在的 id
- `art.*` 的 key 未在 `asset_keys.json` 登记，或文件不存在
- `nameKey` 不在 `ui.csv`（或中英有空）

### 1.5 备选：拆三张表

若坚持分表：`characters.json`（玩家）/ `enemies.json`（普通 + 精英）/ `bosses.json`。
代价是三者字段重复，改一个数值要改三处，且 `--check` 要维护三条校验路径。**我不推荐**。

---

## 2. 物品三类：武器 / 装备 / 道具

用户已明确区分（这条很容易混，先说清楚）：

| 类别 | 数量 | 出现场景 | 能否买卖 | 表 |
|---|---|---|---|---|
| **武器** | **一局只有 1 把**，开局携带，整局不变**（2026-12-06 已调整：初始房间可通过地面武器交换，进关后以手持为准）** | 战斗（自动发射/撞击） | 否 | `weapons.json` |
| **装备** | 多件，负载在**蛇身**上 | 战斗（有战斗逻辑） | 能 | `equipment.json` |
| **道具** | 多件 | **不出现在战斗场景**，只提供额外效果 | 能 | `items.json` |

### 2.1 装备表：`equipment.json`

**效果用「函数接口」扩展**（用户 37 条要求），数据里只存实现 id，代码里注册。

| 字段 | 类型 | 必填 | 说明 |
|---|---|---|---|
| `id` | string | ✓ | 唯一 id |
| `nameKey` / `descKey` | string | ✓ | 文案 key |
| `art.icon` | string | | 图标 key |
| `slot` | enum | ✓ | 固定 `body`（装在身体节上） |
| `behavior` | string | ✓ | 行为实现 id，如 `contactDamage` / `thorns` / `aura` / `onKill`；**代码里注册，可扩展** |
| `params` | object | | 该行为的参数（不同 behavior 字段不同） |
| `price` | int | ✓ | 局内售价 |

```json
{ "id": "eq_spikes", "nameKey": "equip.spikes", "slot": "body",
  "behavior": "thorns", "params": { "damage": 2 }, "price": 30 }
```

**扩展方式**：代码里实现 `IEquipmentBehavior`（`OnEquip / OnTurn / OnDamaged / OnKill / OnContact` 等钩子），
在注册表里按 `behavior` 字符串注册。加新装备 = 加一条 JSON + 一个实现类，**不用改回合引擎**。

### 2.2 道具表：`items.json`

道具是**纯被动**（用户 38 条）：不需要「使用」，只改数值或改部分逻辑。

| 字段 | 类型 | 必填 | 说明 |
|---|---|---|---|
| `id` | string | ✓ | 唯一 id |
| `nameKey` / `descKey` | string | ✓ | 文案 key |
| `art.icon` / `art.preview` | string | | 素材 key |
| `rarity` | enum | ✓ | `common` / `rare` / `epic` |
| `effect` | string | ✓ | 效果实现 id，如 `bonusStat` / `triggerHeal` / `growBody` |
| `params` | object | | 参数 |
| `price` | int | ✓ | 局内售价 |

> **2026-12-06 已调整**：道具效果改为 `effects` 数组（见 §2.2.1）；旧 `effect` / `params` / `kind` 仅作兼容，不再作为新内容写法。

两种典型效果：

```json
{ "id": "it_bloodpact", "effect": "triggerHeal",
  "params": { "trigger": "damageTaken", "every": 5, "heal": 1 } }
```

> 每回合自动回血已从规则层移除（2026-12-06）；回血类道具需要重新设计独立效果，不能引用已删除的 `regenPerTurn`。
> 「每受到 5 点伤害回 1 点血」这类需要**触发器**：`damageTaken / kill / turnStart / bodySegmentLost`。
> 触发器是有限枚举，效果是接口实现——**复杂度可控，又能扩展**。

### 2.2.1 效果结构（2026-12-06 起）

道具与武器共用同一套数据化效果：**一个效果 = 类型 + 触发时机 + 目标 + 概率 + 参数**。`effects` 是效果数组，按 `order` 升序稳定执行；没有 `order` 视为 0，同 `order` 保持列表顺序。

| 字段 | 类型 | 必填 | 说明 |
|---|---|---|---|
| `effects` | array | | 效果列表；省略时按旧 `kind` 合成等价效果（兼容旧数据） |
| `type` | string | ✓ | 效果类型。内置：`heal` / `grant-action` / `grow-body` / `damage` / `stat`；未知类型在内容校验时报错 |
| `trigger` | string | ✓ | 触发时机：`onPickup` / `onUse` / `onHit` / `onDamaged` / `onKill` / `onTurnStart` / `onTurnEnd` / `onEquip` / `onUnequip`；武器触发器容器会覆写为容器的 `on` |
| `target` | string | | 作用对象：`self` / `triggerer` / `currentTarget` / `allEnemies` / `randomEnemy` / `cell`；省略时按场景默认目标（命中类默认本次目标） |
| `order` | int | | 执行顺序，默认 0；升序稳定执行 |
| `chancePercent` | int | | 触发概率 **0–100**，默认 100；0/100 边界不消耗随机数 |
| `amount` | number | | 数值：伤害/治疗量/行动点/身体长度/属性加成，由 `type` 解释 |
| `stat` | string | | 修改属性时使用；当前支持 `attack` |
| `statusId` | string | | 状态 id，预留 |
| `itemId` | string | | 关联道具/召唤物 id，预留 |
| `durationTurns` | int | | 持续回合数，如香蕉 5 |
| `params` | object | | 类型专属参数 |

`useMode` 决定道具进入哪条路径：

| `useMode` | 含义 | 库存与跨关 |
|---|---|---|
| `autoUse` | 拾取即执行使用效果 | 即时消耗，不进入永久库存 |
| `passive` | 拾取只登记永久效果 | 永久攻击道具进入库存，跨关携带 |
| `inventory` | 背包占位 | 未实现；拾取不会生效，道具留在地上 |

旧四种道具的迁移口径：

| 旧 `kind` | 新效果 | 触发 / 目标 | 库存 |
|---|---|---|---|
| `heal` | `type=heal`、`amount`（苹果 5） | `onUse` / `self` | 即时消耗 |
| `extraAction` | `type=grant-action`、`durationTurns`（香蕉 5） | `onUse` / `self` | 即时消耗；剩余回合属于角色状态，可跨关 |
| `grow` | `type=grow-body`、`amount`（草莓 1） | `onUse` / `self` | 即时消耗 |
| `attack` | `type=stat`、`stat=attack`、`amount`（攻击徽章 3） | `onPickup` / `self` | 永久库存，跨关按数量重算攻击加成 |

兼容与边界：

- 没有 `effects` 的旧数据仍按 `kind` 合成等价效果，行为不变；旧 `effect` / `params` 写法不再作为新内容入口。
- 只有永久攻击道具进入永久库存；回血、额外行动、长身体是即时消耗品，生效后不进入库存。
- 背包与主动使用未实现；Q/E 仍为占位，道具拾取即生效。
- 同一效果列表按固定顺序执行；每个效果独立判概率；效果造成击杀时，死亡在本次效果结算后补判。
- 当前可由 `stat` 永久修改的角色属性只有 `attack`；其余属性没有可写字段，内容校验应拒绝。

### 2.3 待确认

- 装备买卖价差（买 100%、卖 50%？）
- 装备掉地后多久消失、谁能捡
- 装备与道具是否共用「背包上限」

---

## 3. 武器表：`weapons.json`（近战 + 远程**合并**）

远程武器**不单独建表**，直接并进 `weapons.json`，用 `kind` 区分：

| 字段 | 适用 | 说明 |
|---|---|---|
| `id` / `nameKey` | 全部 | 唯一 id、文案 key |
| `kind` | 全部 | `melee` / `ranged` |
| `damage` | 全部 | 单次/单颗伤害 |
| `cooldown` | 全部 | **按回合计算** |
| `range` | 全部 | 近战恒 1；远程为最大飞行格数 |
| `canAttack` | 全部 | 是否允许普通攻击，默认 `true`；`false` 时撞敌人按撞墙处理（转向、不移动、不扣行动点、不推进回合、无伤害/事件），远程也不会自动开火 |
| `hitCount` | 全部 | 一次攻击的命中段数，默认 `1`，必须 ≥1；每段独立结算与概率 |
| `onHitEffects` | 全部 | 每段命中执行的效果列表；为空时使用默认伤害，非空时不再叠加默认伤害 |
| `triggers` | 全部 | 条件触发器列表，如 `{ "on": "move", "every": 2, "effects": [...] }`；成功移动后按步数触发 |
| `firePattern` | 仅 ranged | `burst` / `spread` / `radial` |
| `bulletCount` | 仅 ranged | 单次发射子弹数 |
| `bulletType` | 仅 ranged | `projectile` / `laser` / `chain` |
| `pierce` | 仅 ranged | 可穿透目标数 |
| `bulletSpeed` | 仅 ranged | 表现速度（格/秒，仅视图回放）；规则推进用 `playerCellsPerTurn`（玩家 10 格/回合，敌人固定 1 格/回合） |
| `playerCellsPerTurn` | 仅 ranged | 玩家子弹每回合推进格数（默认 10） |
| `burstInterval` / `spreadAngle` / `radialStartAngle` / `radialArc` | 仅 ranged | 发射方式参数 |
| `chainCount` / `chainRadius` | 仅 chain | 连锁参数 |
| `art.weapon` / `art.bullet` / `art.muzzle` / `art.hit` | 全部 | 素材 key |
| `art.sfxFire` / `art.sfxHit` | 全部 | 音效 key |

- **发射方向**：由**蛇头朝向**决定，子弹朝两侧飞（`combat-bullets.md` §7.6），表里不需要朝向字段。
- `--check` 按 `kind` 校验必填项：`ranged` 必须有 `firePattern` / `bulletCount` / `bulletType` / `bulletSpeed`；`playerCellsPerTurn` 缺省 10；`melee` 的 `range` 必须为 1。`canAttack` / `hitCount` 可选，`hitCount` 必须 ≥1；`onHitEffects` / `triggers` 里的 `type` / `trigger` 必须能解析，`triggers.on` 必须是已知触发时机。

### 3.1 攻击管线（2026-12-06）

一次攻击 = 一次攻击动作 + `hitCount` 个命中段。表现层只播一次攻击动作；规则层每段独立判定命中、概率、伤害；击杀在结算后补死亡事件，同一敌人一次攻击只补一次。

- 默认伤害：`onHitEffects` 为空时，每段按“武器伤害 − 目标防御，最低 1”结算；非空时执行效果列表，不再叠加默认伤害。
- 随机：每段命中用本局种子派生的独立随机子流；移动触发同样按种子派生；同一局面、同一操作顺序可复现。
- 武器交换：攻击力、段数、触发按新武器重算；武器跨关保留；移动计数每关重建。
- `canAttack=false` 还会阻止远程自动开火；撞敌人按撞墙处理，不产生命中/伤害/事件。

### 3.2 两把房间武器

| 武器 | 位置 / 标记 | 攻击 | 特殊规则 |
|---|---|---|---|
| `wp_double_strike` 双连击 | 初始房间 (5,2)，红色三角形 | 近战，2 伤害 × 2 段，每段独立 50% | 一次攻击只播一次动作 |
| `wp_step_bolt` 步法雷 | 初始房间 (5,4)，蓝色三角形 | 禁止普通攻击 | 每成功移动 2 步，对随机存活敌人造成 3 伤害 |

- 两把武器当前只出现在初始房间，并用于规则自检；普通关卡地面不放置。
- 步法雷的“成功移动”只计实际改变位置的移动；撞墙、撞敌人、原地不动不计；移动计数每关从 0 开始。
- 武器交换后以新武器为准；这一条把旧的“武器整局不变”改为“初始房间可换，进关后不变”。

---

## 4. 章节与地图表

拆成两张：`chapters.json`（章节图与分支）+ `levels.json`（具体关卡与地图）。

字段规格见 `gdd-maps-endings.md`。

---

## 5. 运行期统计：`RunStats`（不是表）

关卡过程中累积，结算界面只读它，**分数规则以后再说**。

| 字段 | 说明 |
|---|---|
| `kills` | 击杀普通怪数 |
| `eliteKills` | 击杀精英数 |
| `bossKills` | 击杀 boss 数 |
| `itemsGained` | 获得道具数 |
| `elapsedSeconds` | 通关时间（**真实时间**，见 `combat-bullets.md` §8） |
| `metaGold` | 本局获得的局外金币 |
| `runGold` | 本局获得的局内金币 |
| `levelsCleared` | 已通关关卡数 |
| `chaptersVisited` | 走过的章节顺序（用于结局判定） |

---

## 6. 迁移影响（现有表 → 新表）

| 现有 | 迁移到 |
|---|---|
| `actors.json` | `units.json`（加 `tier` / `size` / `attackRange` / `bodyLength` / `goldDrop`） |
| `weapons.json` 的 `kind: "ranged"` 条目 | `ranged_weapons.json`（近战留在 `weapons.json`） |
| `levels.json` | 拆成 `levels.json`（单关地图）+ `chapters.json`（章节图） |
| `tuning.json` | 保留，追加章节相关常量 |

**注意**：现有 `levels.json` 会循环复用 4 张图，与新需求「每关不重复」冲突，迁移时必须改掉。

---

## 7. 验收

| 项 | 怎么验 |
|---|---|
| 表结构 | `--check`：§1.3 全部错误码 + 道具/章节表的同类校验 |
| 引用完整性 | `--check`：单位引用的武器/道具、章节引用的地图都必须存在 |
| 美术 key | `--check`：所有 `art.*` 都能在 `asset_keys.json` 找到且文件存在 |
| 反向验证 | `tools\test-checks.cmd`：每个错误码至少一条「故意改坏 → 必须报错」 |

---

## 变更记录

- 2026-12-03：建立本文档，定义单位表 / 道具表 / 章节表引子 / 统计结构；标注迁移影响。
- 2026-12-06：武器表补 `canAttack` / `hitCount` / `onHitEffects` / `triggers` 与攻击管线；道具表补 `effects` 结构、`useMode`、旧四种道具迁移；旧 `effect` / `params` 与武器“整局不变”标注已调整。

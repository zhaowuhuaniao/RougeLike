# 项目总结请求

- Session: `session-2ad1abba-d91d-4ae8-b025-0207d59399d0`
- Created: 2026-12-06 00:10:26
- Workspace: `E:\Unity\Project01`

> 由 DSH 会话记录导出；用户/助手文本保留，工具调用与结果做长度截断。

## 用户 · 2026-12-06 00:10:45

阅读当前项目，给我个总结

## 用户 · 2026-12-06 00:10:45

<system-reminder>
The following information describes your current session:

Current working directory: "E:\\Unity\\Project01".

Current DSH file policy: workspace-write. Any available operation enforced by the DSH file sandbox may modify files under the session workspace: "E:\\Unity\\Project01". Some platform temporary areas may also be writable.

Approval prompts are enabled in this session: operations that require approval may ask through the configured answerers; without an available answerer, the request fails closed.

You are the root agent. Your name is "lead".

To message other agents, use send_message({ agent: "<agent-name>", message: "..." }).
Use list_agents({}) to find your collaborator agents and their names.

Current DeepSeek Harness implementation checkout: "E:\\DeepSeek\\resources\\app.asar\\dsh\\".

Current DeepSeek Harness Web GUI URL: "http://127.0.0.1:55252".
</system-reminder>

## 用户 · 2026-12-06 00:10:45

<system-reminder>
A skill is a reusable set of task-specific instructions. The following skills are available in this session:

<available_skills>
- `diagnose-windows-sandbox-acl`: Use on Windows for unexpected DSH sandbox access denials: workspace writes or listing fail, or an ordinarily readable path cannot be read. One bundled command inspects the path and every ancestor and repairs the ACL problems it proves in that same run. Expected confinement denials need no ACL repair.
- `dsh-doc`: Use when a task needs facts about DeepSeek Harness (DSH) itself, such as how a feature, setting, plugin, agent preset, tool, or Cordis API of the running installation works; when the user asks to design, review, build, install, enable, or debug a DSH plugin, bundle, MCP connection, agent preset, plugin icon or detail page, or a DSH tool definition or skill; and when upgrading a plugin or profile to a newer DSH release. Loading it grants no permission to change files or the profile.
- `office`: Create or edit Office files; inspect Office files and PDFs. Load before rendering, conversion, or recalculation to enable office_render, office_convert, and office_recalculate next step.
- `office-docx`: Create, read, edit, and validate Word documents (.docx).
- `office-pptx`: Create, read, edit, and validate PowerPoint presentations (.pptx).
- `office-xlsx`: Read, create, edit, and validate Excel workbooks, data, and formulas (.xlsx).
</available_skills>

If the user names a skill, or the task clearly matches a skill's description, call the `skill` tool with the exact skill name before taking task actions. Load all applicable skills, then follow their full instructions. This catalog contains summaries only; do not infer or follow a skill's instructions until it has been loaded.
A user may also invoke a skill directly; its <skill_content> block then appears in this conversation. Follow it, and do not call the `skill` tool again for that skill.
</system-reminder>

## 用户 · 2026-12-06 00:10:45

Time sampled while preparing turn 1, step 1: 2026-12-06T00:10:45+08:00[Asia/Hong_Kong]
Browser time zone for this request: Asia/Hong_Kong. Interpret otherwise-unqualified dates and times in this zone.
Elapsed since the preceding model-visible message: unavailable.

## 助手 · 2026-12-06 00:10:46

I'll start by exploring the project structure.

<details><summary>工具调用：pwsh</summary>

```json
{"command": "Get-ChildItem -Force | Select-Object Mode, Length, Name | Format-Table -AutoSize", "description": "List top-level project contents"}
```
</details>

<details><summary>工具调用：pwsh</summary>

```json
{"command": "Get-ChildItem -Path \"Assets\" -Force -ErrorAction SilentlyContinue | Select-Object Mode, Name | Format-Table -AutoSize", "description": "List Assets folder contents"}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
Mode   Length Name        
----   ------ ----        
d-----        Asset       
d-----        Roge        
-a---- 2705   unity.ps1   
-a---- 19174  游戏设计补充稿.docx
-a---- 4533   给AI的搭建说明.md
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
(no output)
[exit code: 1]
```
</details>

## 助手 · 2026-12-06 00:10:48

The project structure is unusual (no `Assets` folder). Let me explore further.

<details><summary>工具调用：pwsh</summary>

```json
{"command": "Write-Output \"=== Asset ===\"; Get-ChildItem -Path \"Asset\" -Force -Recurse -Depth 2 -ErrorAction SilentlyContinue | Select-Object FullName, Length | Format-Table -AutoSize -Wrap", "description": "List Asset folder recursively"}
```
</details>

<details><summary>工具调用：pwsh</summary>

```json
{"command": "Write-Output \"=== Roge ===\"; Get-ChildItem -Path \"Roge\" -Force -Recurse -Depth 2 -ErrorAction SilentlyContinue | Select-Object FullName, Length | Format-Table -AutoSize -Wrap", "description": "List Roge folder recursively"}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
=== Asset ===

FullName                                    Length
--------                                    ------
E:\Unity\Project01\Asset\贪吃蛇                      
E:\Unity\Project01\Asset\贪吃蛇\apple.png      2102  
E:\Unity\Project01\Asset\贪吃蛇\banana.png     1397  
E:\Unity\Project01\Asset\贪吃蛇\bg.png         23029 
E:\Unity\Project01\Asset\贪吃蛇\body.png       1432  
E:\Unity\Project01\Asset\贪吃蛇\down.png       2058  
E:\Unity\Project01\Asset\贪吃蛇\favicon.ico    4286  
E:\Unity\Project01\Asset\贪吃蛇\left.png       2122  
E:\Unity\Project01\Asset\贪吃蛇\neuropol.ttf   149752
E:\Unity\Project01\Asset\贪吃蛇\orange.png     1106  
E:\Unity\Project01\Asset\贪吃蛇\right.png      2099  
E:\Unity\Project01\Asset\贪吃蛇\snake.py       6649  
E:\Unity\Project01\Asset\贪吃蛇\strawberry.png 1401  
E:\Unity\Project01\Asset\贪吃蛇\up.png         2103
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
=== Roge ===

FullName                                                                            Length   
--------                                                                            ------   
E:\Unity\Project01\Roge\Rougelike                                                            
E:\Unity\Project01\Roge\Rougelike\.git                                                       
E:\Unity\Project01\Roge\Rougelike\.idea                                                      
E:\Unity\Project01\Roge\Rougelike\Assets                                                     
E:\Unity\Project01\Roge\Rougelike\Content                                                    
E:\Unity\Project01\Roge\Rougelike\Documents                                                  
E:\Unity\Project01\Roge\Rougelike\Library                                                    
E:\Unity\Project01\Roge\Rougelike\Logs                                                       
E:\Unity\Project01\Roge\Rougelike\obj                                                        
E:\Unity\Project01\Roge\Rougelike\out                                                        
E:\Unity\Project01\Roge\Rougelike\Packages                                                   
E:\Unity\Project01\Roge\Rougelike\ProjectSettings                                            
E:\Unity\Project01\Roge\Rougelike\tools                                                      
E:\Unity\Project01\Roge\Rougelike\UserSettings                                               
E:\Unity\Project01\Roge\Rougelike\.gitattributes                                    439      
E:\Unity\Project01\Roge\Rougelike\.gitignore                                        951      
E:\Unity\Project01\Roge\Rougelike\AGENTS.md                               
... [truncated 19108 chars]
```
</details>

## 助手 · 2026-12-06 00:10:52

A full Unity roguelike project lives in `Roge\Rougelike`. Let me read the key documentation.

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\给AI的搭建说明.md"}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\AGENTS.md"}
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\给AI的搭建说明.md</path>
<type>file</type>
<content>
1: # 任务：按「七块砖」给我的新游戏搭一个基础项目
2: 
3: 你是这个游戏项目的编码 Agent。如果我还没说，先问我三件事：
4: 1. 游戏一句话是什么；
5: 2. 用什么引擎和语言（Unity / Godot / FNA / MonoGame / 其他）；
6: 3. 目标平台。
7: 
8: 然后按下面七条搭出一个能编译、能运行、能自检的空项目，外加一个最小可玩场景。每完成一条就提交一次 Git。不要提前写玩法细节。
9: 
10: ## 1. 说明书
11: - 仓库根目录写 AGENTS.md，再建 CLAUDE.md，内容只有一行 `@AGENTS.md`。
12: - AGENTS.md 按这个顺序写：一句话游戏是什么 → 目录地图（每个目录一行用途）→ 硬约定 → 验证命令 → 拍板记录 → Git 节奏（每完成一个阶段提交一次）。
13: - 拍板记录把「已确认」「建议（待试玩确认）」「待决定」分开，已确认的写日期；被推翻的规则用删除线划掉并写作废日期，不直接删。
14: - AGENTS.md 控制在 20KB 以内。玩法细节写进 `Documents/<专题>.md`，说明书里只放链接。
15: - 建 `Documents/concept.md` 作为设计真相，同样分三栏。
16: 
17: ## 2. 自己的引擎层
18: - 通用系统（存档、多语言、音频、对话、平台成就与云存档、调试接口）放进独立的共享库目录或 Git 子模块，游戏代码只调用它，不在游戏里复制一份。
19: - 子模块固定到某个提交；在游戏仓库里不顺手修改共享库。
20: - 平台差异（Steam、手机、主机）关在平台接口后面，玩法代码里不写平台宏。
21: - 用现成引擎时，就把这些系统写成引擎之上一层自己的模块。
22: 
23: ## 3. 逻辑和画面分家
24: - `Model/`：纯逻辑（规则、经济、成长、存档数据），不引用任何渲染或引擎 API，能在命令行单独运行。
25: - `Screens/`（或 `Views/`）：只负责绘制和输入，读取 Model 的状态。
26: - 大类按功能拆成多个文件；一个文件要翻页才能找到东西，就拆。
27: - 工程需要手动登记源文件时，写脚本自动登记，不要手改。
28: - 编辑器和调试工具不进发行版；发行构建用编译开关剔除调试接口和调试面板。
29: 
30: ## 4. 内容全是数据
31: - `Content/data/*.json`：所有数值。改数值只改 JSON，不改代码。
32: - `Content/i18n/ui.csv`：所有界面文字，至少中、英两列；代码里不写死文案。
33: - 美术源文件（如 .aseprite）运行时直接读取，或由脚本导入，不手工导出。
34: - 音效、特效等资源 key 集中登记在一个文件里。
35: - 调试面板改的数值写回源目录的 JSON，不写构建输出目录里的副本。
36: 
37: ## 5. 游戏自带体检（一个入口）
38: 写一个 `run-game` 脚本，全部无窗口、静音运行，至少支持：
39: - `--check`：校验所有数据引用、文案两列齐全、登记的 key 都有定义；出错时退出码非 0。
40: - `--simulate`：只用 Model 跑若干局，输出数值报告。
41: - `--shot <画面> <输出.png>`：离屏打开一个画面存图；交互画面要用模拟输入真点一次按钮，点不动就输出 FAIL。
42: 
43: 把下面的规则写进 AGENTS.md，并且自己遵守：
44: - 约定不能只写在注释里：一条前提被破坏会静默出错时，要有无窗口检查能抓到它。
45: - 截图只证明画出来了，不证明点得动。
46: - 每条检查都要反着验一次：故意改坏 → 看它报错 → 改回 → 通过。
47: - 检查调用真实代码，不在检查里把公式重新推一遍。
48: - 修一个 bug = 修复 + 一条新的检查。
49: 
50: ## 6. 接口代替鼠标，测试不打扰
... [truncated 502 chars]
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\AGENTS.md</path>
<type>file</type>
<content>
1: # Rougelike（回合制肉鸽贪吃蛇）
2: 
3: 一句话：一款俯视角 2D 回合制肉鸽贪吃蛇——蛇在网格迷宫里每回合走一格，吃东西变长，撞墙/撞自己即死，每局地图与道具随机生成，一局一局往深里爬。
4: 
5: ## 目录地图
6: 
7: | 目录 | 用途 |
8: |---|---|
9: | `Assets/Model/` | 纯 C# 规则层：网格、蛇、回合、生成、经济。禁止引用 `UnityEngine`（asmdef 设 `noEngineReferences`，引用即编译失败）。 |
10: | `Assets/Screens/` | 表现层：只读 `Model` 状态负责画和收输入，不改规则。 |
11: | `Assets/Game/` | 组合根：装配 Model、Screens 与共享层；场景里唯一的入口。 |
12: | `Assets/Scenes/` | 场景资源（`Game.unity` 为主场景，`SampleScene.unity` 为模板残留）。 |
13: | `Assets/Settings/` | URP、Input System 等工程级资源。 |
14: | `Packages/com.rougelike.core/` | 自研共享层（UPM 本地包）：存档、多语言、音频、对话、成就/云存档、调试接口、平台接口。游戏代码只调用它，不在游戏里复制一份。 |
15: | `Content/data/` | 所有数值 JSON 与 `Content/data/tuning/` 下的 7 张数值 CSV。改数值只改这里（见「数值总表」）。 |
16: | `Content/i18n/ui.csv` | 所有界面文案，中英两列；代码里不写死文案。 |
17: | `Content/keys.json` | 音效/特效/贴图等资源 key 的集中登记。 |
18: | `Documents/gdd/` | 设计真相与专题文档（GDD）；`concept.md` 是设计真相，说明书只放链接。 |
19: | `Documents/engineering/` | 工程侧：分层说明、验证记录、验收摘要、生成物（`palette.gpl`）。 |
20: | `tools/` | 稳定流程脚本（`run-game.ps1`、同步色板、打包、导出 Demo）与 `ModelHarness/` 控制台工程。 |
21: | `Library/`、`Logs/`、`UserSettings/` | Unity 生成或本机状态，已 gitignore。 |
22: 
23: ## 硬约定
24: 
25: 1. **逻辑与画面分家**：`Model` 不引用任何渲染/引擎 API；`Screens` 只读 `Model`。`Model` 必须能脱离 Unity 在命令行跑（`tools/ModelHarness` 直接编译同一批源文件）。
26: 2. **内容全是数据**：数值只写在 `Content/data/*.json`；界面文字只写在 `Content/i18n/ui.csv`（中英齐全）；资源 key 只登记在 `Content/keys.json`。代码里出现写死的文案、数值、资源路径即视为 bug。
27: 3. **平台差异关在接口后面**：Steam / 手机 / 主机的差异只出现在 `com.rougelike.core` 的平台接口实现里；玩法代码不写平台宏，不写 `UNITY_EDITOR` / `DEVELOPMENT_BUILD` 分支。
28: 4. **调试工具不进发行版**：调试接口、调试面板、开发者菜单用编译开关包裹，发行构建必须剔除。
29: 5. **接口代替鼠标**：自动化（Agent、CI、自检）只通过只监听 `127.0.0.1` 的调试接口读状态、执行动作、截图、退出。**禁止**用截屏、点窗口、发按键的方式操作游戏；接口不够就补接口。重启游戏后先确认连上的是新进程（比对 pid / 
... [truncated 10109 chars]
```
</details>

## 用户 · 2026-12-06 00:10:52

<system-reminder>
Additional instructions from: Roge\Rougelike\AGENTS.md

These instructions apply to work under `Roge\Rougelike`. Use them as guidance when relevant; more specific instructions take precedence. They do not override system, developer, or direct user instructions.

# Rougelike（回合制肉鸽贪吃蛇）

一句话：一款俯视角 2D 回合制肉鸽贪吃蛇——蛇在网格迷宫里每回合走一格，吃东西变长，撞墙/撞自己即死，每局地图与道具随机生成，一局一局往深里爬。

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
6. **测试不打扰人**：测试模式的默认行为是静音、不显示窗口、不抢焦点、使用隔离的测试存档目录（`Temp/TestSaves/`），绝不读写玩家的真实存档。这些是程序默认值，不靠每次加参数。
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
| `characters.csv` | `id,nameKey,descKey,icon,hp,attack,defense,move,bodyLength,segmentHp,startingWeapon` |
| `units.csv` | `id,nameKey,descKey,icon,hp,attack,weapon,size,moveSpeed,recovery,behavior` |
| `weapons.csv` | `id,nameKey,descKey,icon,kind,damage,cooldown,range,firePattern,bulletCount,bulletType,pierce,playerCellsPerTurn` |
| `items.csv` | `id,nameKey,descKey,icon,kind,amount,durationTurns` |
| `equipment.csv` | `id,nameKey,descKey,icon,attack,defense` |
| `global.csv` | `id,enemyHp,enemyAttack,enemyDefense,enemyMove,enemyGold,enemyChargeTurns,bossHp,bossAttack,regenPerTurn`（单行 `default`） |
| `progression.csv` | `id,type,nameKey,descKey,icon,cost,currency`（图鉴占位） |

`characters.csv` 当前只有一行 `default`，写 `game.json` 的 `combat.player*` / `bodyLength` / `segmentHp` 与 `character` 元数据；`global.csv` 写 `combat` 的 `enemy*` / `boss*` / `regenPerTurn`。`progression.csv` 由 `progression.json` 的 `unlockPrices` + `weapons.json` 推导，**暂不写回运行时**：`-Apply` 明确跳过，`progression.json` 保持原样。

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
- `weapons.json`：`speed`（子弹表现速度）、`spreadAngle`、`radialStartAngle`、`radialArc`、`chainCount`、`chainRadius`。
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
| 5 结算与回合结束 | 回合引擎 | 死亡/清层/传送门/金币 → 武器冷却 -1 → 身体回血 → 回合 +1 → 下一回合开始 | 下一回合的「开始阶段」再做行动点重置 |

配套细则（完整版见 `Documents/gdd/concept.md`「回合五阶段」与 `combat-bullets.md` §1–§3）：

- 敌人蓄力 1 个环境阶段：E0 起手 → E1 出手，**没有 E2**；预警箭头贴头顶/方格中。
- 敌人移动进范围当回合不蓄力，下一回合站定才蓄力；出手后进入后摇，不再「立刻续蓄力」。
- 后摇：近战 2、远程 1、Boss 3 个环境阶段；期间不移动、不蓄力、清空预警、可被打。
- 小怪移速 0.5 格/回合（每两回合 1 格），Boss 1 格/回合。
- 玩家子弹 10 格/回合，敌方子弹 1 格/回合；玩家武器在玩家阶段结束、怪物阶段之前自动开火。
- 战斗事件（`Attack` / `Hit` / `Death` / `ShotFired`）驱动表现层，Model 不感知动画时长。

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

存档：死亡时把 `bestScore / bestLevel / runs / deaths / lastSeed` 写进 `profile` 槽位（`GameBootstrap.RecordRunEnd`）；测试模式落在 `Temp/TestSaves/`，不会碰玩家存档。

`--check` / `--simulate` / `--play` 走 `dotnet` 控制台（秒级，不需要 Unity）；`--shot` 走 Unity batchmode 离屏渲染。

## 调试接口（只在编辑器与调试构建里编译）

游戏启动后在 `127.0.0.1:8787`（占用则 8788…8836，可用环境变量 `PROJECT01_DEBUG_PORT` 指定）起一个只监听本机的 HTTP 服务，自动化只能通过它操作游戏：

| 方法 | 路径 | 用途 |
|---|---|---|
| GET | `/state` | 当前状态（回合、蛇、食物、陷阱、层数、种子、pid） |
| POST | `/action` | `{"action":"move","args":{"dir":"down"}}`，另有 `restart`、`next_level` |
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
| 37 | 七条玩法修复：索敌最近蛇身、蓄力续接、禁止重叠、小怪行为树、E 跳过回合、草莓增长、朝向旋转（自检 89 条） | 完成 |
| 38 | 敌人头顶方向预警 + 一回合蓄力节奏、跨关携带蛇身长度/装备、GDD 同步（自检 95 条） | 完成 |
| 39 | 跨关携带规则下沉 RunCarry（纯 Model），ModelHarness 只编译 Model；自检 96 条、反向用例 13 条 | 完成 |
| 40 | 文档统一：回合五阶段口径（concept / combat-bullets / requirements-summary / AGENTS / verification） | 完成 |
| 41 | 代码按五阶段拆分：RunStart/Player/Monster/Environment/Settlement（行为与模拟结果不变） | 完成 |
| 42 | 玩家初始武器改为近战 wp_sword（game.json 一行数据） | 完成 |
| 43 | 统一数值表 `tuning.csv` + `tuning.ps1` 双向同步/漂移检查（90 行；`--check` 先验表，已被 45 取代） | 完成 |
| 44 | 角色基础属性 + 优先级 `StatModifier` 管线（MetaBoosts 走最高优先级，自检 114 条） | 完成 |
| 45 | 七张宽表 `Content/data/tuning/*.csv`（角色/单位/武器/道具/装备/全局/图鉴）+ 双向同步 | 完成 |


Additional instructions from: Roge\Rougelike\CLAUDE.md

These instructions apply to work under `Roge\Rougelike`. Use them as guidance when relevant; more specific instructions take precedence. They do not override system, developer, or direct user instructions.

@AGENTS.md

</system-reminder>

## 助手 · 2026-12-06 00:10:54

Now let me examine the codebase, docs, and git history.

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\nWrite-Output \"=== C# file counts by top folder ===\"\nGet-ChildItem -Path $root\\Assets,Packages -Recurse -Filter *.cs -File -ErrorAction SilentlyContinue |\n  ForEach-Object { $_.FullName.Substring($root.Length+1).Split('\\')[0..1] -join '/' } |\n  Group-Object | Sort-Object Count -Descending | Select-Object Count, Name | Format-Table -AutoSize\nWrite-Output \"=== total cs files / lines ===\"\n$cs = Get-ChildItem -Path $root\\Assets,Packages -Recurse -Filter *.cs -File -ErrorAction SilentlyContinue\nWrite-Output (\"files: \" + $cs.Count)\nWrite-Output (\"lines: \" + (($cs | Get-Content | Measure-Object -Line).Lines))", "description": "Count C# files and lines by area"}
```
</details>

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\nWrite-Output \"=== git log (last 30) ===\"\ngit -C $root log --oneline -30 2>&1\nWrite-Output \"=== git status ===\"\ngit -C $root status --short 2>&1 | Select-Object -First 30\nWrite-Output \"=== commits count ===\"\ngit -C $root rev-list --count HEAD 2>&1\nWrite-Output \"=== branch ===\"\ngit -C $root branch -a 2>&1", "description": "Inspect git history and status"}
```
</details>

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\nGet-ChildItem -Path $root\\Documents -Recurse -File | Select-Object @{n='Rel';e={$_.FullName.Substring($root.Length+1)}}, Length | Sort-Object Rel | Format-Table -AutoSize\nWrite-Output \"=== Content/data ===\"\nGet-ChildItem -Path $root\\Content -Recurse -File | Select-Object @{n='Rel';e={$_.FullName.Substring($root.Length+1)}}, Length | Sort-Object Rel | Format-Table -AutoSize", "description": "List Documents and Content files"}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
=== C# file counts by top folder ===

Count Name          
----- ----          
   44 Assets/Model  
   16 Assets/Screens
    4 Assets/Editor 
    3 Assets/Game   


=== total cs files / lines ===
files: 67
lines: 7185
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
=== git log (last 30) ===
27fcda2 brick-52: 七张宽表（角色/单位/武器/道具/装备/全局/图鉴）与同步工具
23175b6 brick-51: 角色基础属性与优先级 StatModifier，MetaBoosts 走最高优先级
c05a7c3 brick-50: 统一数值表 tuning.csv 与双向同步/漂移检查
4bdc4e7 brick-49: 鼠标悬停调试信息（F1 开关，--shot hover）
77b8e5a brick-48: 玩家蛇头与身体节血条（顶部血条 + 居中 HP）
0606408 brick-47: 身体节按自身防御吃近战伤害，自检 108 条
7224365 brick-46: 玩家初始武器改为近战短剑
ca77fb2 brick-45: 回合流程拆为五阶段（行为不变）并统一文档口径
7825853 brick-44: 敌人血条与居中 HP、预警箭头居中、攻击/受击/弹道动画
f782080 brick-43: 敌人后摇与半速移动、战斗事件输出，自检 105 条
200f885 brick-42: 跨关携带规则下沉 RunCarry，ModelHarness 只编译 Model，自检 96 条
d2a00f7 brick-41: 敌人头顶方向预警与一回合蓄力、跨关携带蛇身长度，自检 95 条
01f676d brick-40: E 跳过回合 + 草莓增长蛇身，自检 89 条
ca16514 brick-39: 敌人索敌最近蛇身、蓄力续接、禁止与蛇身重叠、小怪行为树、蛇头朝向与身体旋转
81f8e50 docs: 新增分工规则——子 agent 实现、主程负责验收
d92801d brick-38: 结构重构：测试按域拆分、TurnEngine/CombatView 拆分、敌人单轨 units.json、校验与常量收口
c647f4d brick-37: 拆分 SelfTest/TurnEngine/CombatView（纯重构，自检 79 条）
046c2df brick-36: 全部代码注释汉化（64 个文件，仅改注释）
111c09c brick-35: 修正 AGENTS 中 test-checks 的路径写法
125c301 brick-34: 每回合 Tick 的简易行为树（7 节点、units.json、数据驱动），自检 79 条 + 反向用例 10 条
00773dc brick-33: 每 5 关 Boss（2x2 足迹，size/hp/attack 数据可调），自检 68 条
b517ab4 brick-32: 移动动画期间缓存方向输入，动画结束立即执行；商店键改 Tab
a1dc9f8 brick-31: 开场黑幕与点击开始，光圈展开进入场景
e908707 brick-30: 进关改为圆形蒙版光圈（外黑内亮，收拢切关再展开）
7a28059 brick-29: 传送门改为离出生点最远的格子
8a3df34 brick-28: 清层后远处生成传送门，走进去进下一关；移除 Enter 前进，自检 64 条
329e8f1 brick-27: 简易动画（移动补间、攻击闪白与头缩放、进关淡入淡出）
d6f5853 brick-26: 美术接入（四向蛇头/身体/背景）与苹果回血/香蕉二动、行动点系统，自检 61 条
bb18e8e brick-25: 玩家子弹 10 格/回合、装备拾取与掉落落地，自检 56 条
a8420d1 brick-24: 装备表/装备槽/被动加成/节死亡掉落，自检 53 条
=== git status ===
 M Assets/Game/CombatSession.cs
 M Assets/Game/GameDebugSurface.cs
 M Assets/Model/AI/BtContext.cs
 M Assets/Model/Actors/Actor.cs
 M Assets/Model/Actors/RunCarry.cs
 M Assets/Model/Characters/CharacterSheet.cs
 M Assets/Model/Characters/CharacterStats
... [truncated 579 chars]
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
Rel                                   Length
---                                   ------
Documents\engineering\architecture.md   5359
Documents\engineering\palette.gpl        291
Documents\engineering\verification.md  91561
Documents\engineering\验收摘要.md           5777
Documents\gdd\combat-bullets.md        23822
Documents\gdd\concept.md               22693
Documents\gdd\gdd-maps-endings.md       6554
Documents\gdd\gdd-progression.md        6156
Documents\gdd\gdd-tables.md            11357
Documents\gdd\open-questions.md         7606
Documents\gdd\requirements-summary.md  11930


=== Content/data ===

Rel                                 Length
---                                 ------
Content\art\apple.png                 2102
Content\art\banana.png                1397
Content\art\bg.png                   23029
Content\art\snake_body.png            1432
Content\art\snake_head_down.png       2058
Content\art\snake_head_left.png       2122
Content\art\snake_head_right.png      2099
Content\art\snake_head_up.png         2103
Content\art\strawberry.png            1401
Content\data\behaviors.json            831
Content\data\chapters.json            1279
Content\data\equipment.json            315
Content\data\game.json                 702
Content\data\items.json                505
Content\data\levels.json             22999
Content\data\palette.json              191
Content\data\progression.json          905
Content\data\tuning\characters.csv     158
Content\data\tuning\equipment.csv      134
Content\data\tuning\global.csv         139
Content\data\tuning\items.csv          238
Content\data\tuning\progression.csv    102
Content\data\tuning\units.csv          388
Content\data\tuning\weapons.csv        248
Content\data\units.json       
... [truncated 144 chars]
```
</details>

## 助手 · 2026-12-06 00:11:01

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\nGet-ChildItem -Path $root\\Assets -Recurse -File -Include *.cs,*.asmdef,*.unity,*.asset -ErrorAction SilentlyContinue |\n  ForEach-Object { $_.FullName.Substring($root.Length+1) } | Sort-Object", "description": "List all Assets source files"}
```
</details>

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\nWrite-Output \"=== core package tree ===\"\nGet-ChildItem -Path $root\\Packages\\com.rougelike.core -Recurse -File -ErrorAction SilentlyContinue |\n  ForEach-Object { \"{0,-70} {1,7}\" -f $_.FullName.Substring($root.Length+1), $_.Length }", "description": "List shared core package files"}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Documents\\engineering\\architecture.md"}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
Assets\Editor\PlaySession.cs
Assets\Editor\PlaySmoke.cs
Assets\Editor\Rougelike.Editor.asmdef
Assets\Editor\SceneBuilder.cs
Assets\Editor\ShotTool.cs
Assets\Game\CombatSession.cs
Assets\Game\GameBootstrap.cs
Assets\Game\GameDebugSurface.cs
Assets\Game\Rougelike.Game.asmdef
Assets\Model\Actors\Actor.cs
Assets\Model\Actors\EnemyIntent.cs
Assets\Model\Actors\RunCarry.cs
Assets\Model\Actors\Segment.cs
Assets\Model\Actors\SnakeBody.cs
Assets\Model\AI\BtContext.cs
Assets\Model\AI\BtLoader.cs
Assets\Model\AI\BtNode.cs
Assets\Model\AI\EnemyTargeting.cs
Assets\Model\AI\Intent.cs
Assets\Model\Characters\CharacterSheet.cs
Assets\Model\Characters\CharacterStat.cs
Assets\Model\Characters\CharacterStats.cs
Assets\Model\Characters\StatModifier.cs
Assets\Model\Content\ContentBundle.cs
Assets\Model\Content\ContentValidator.cs
Assets\Model\Equipment\Equipment.cs
Assets\Model\Grid\Board.cs
Assets\Model\Grid\Cell.cs
Assets\Model\Grid\Pathfinder.cs
Assets\Model\Grid\RandomSource.cs
Assets\Model\Items\ItemDef.cs
Assets\Model\Levels\CombatEvent.cs
Assets\Model\Levels\EnvironmentPhase.cs
Assets\Model\Levels\LevelBuilder.cs
Assets\Model\Levels\LevelTable.cs
Assets\Model\Levels\PlayerPhase.cs
Assets\Model\Levels\PortalPlacement.cs
Assets\Model\Levels\SkirmishLevel.cs
Assets\Model\Levels\TurnEngine.cs
Assets\Model\Levels\WeaponPhase.cs
Assets\Model\Progression\MetaBoosts.cs
Assets\Model\Progression\ProgressionConfig.cs
Assets\Model\Rougelike.Model.asmdef
Assets\Model\Rules\CombatConfig.cs
Assets\Model\Rules\GameConfig.cs
Assets\Model\Runs\CombatSimulator.cs
Assets\Model\Runs\RunState.cs
Assets\Model\Runs\RunStats.cs
Assets\Model\Runs\RunStatus.cs
Assets\Model\Shop\Shop.cs
Assets\Model\Units\UnitDatabase.cs
Assets\Model\Weapons\BulletResolver.cs

... [truncated 904 chars]
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
=== core package tree ===
Packages\com.rougelike.core\package.json                                   412
Packages\com.rougelike.core\package.json.meta                              163
Packages\com.rougelike.core\Runtime.meta                                   172
Packages\com.rougelike.core\Unity.meta                                     172
Packages\com.rougelike.core\Runtime\Assets.meta                            172
Packages\com.rougelike.core\Runtime\Audio.meta                             172
Packages\com.rougelike.core\Runtime\Diagnostics.meta                       172
Packages\com.rougelike.core\Runtime\Dialogue.meta                          172
Packages\com.rougelike.core\Runtime\I18n.meta                              172
Packages\com.rougelike.core\Runtime\Json.meta                              172
Packages\com.rougelike.core\Runtime\Platform.meta                          172
Packages\com.rougelike.core\Runtime\Progression.meta                       172
Packages\com.rougelike.core\Runtime\Rougelike.Core.asmdef                  337
Packages\com.rougelike.core\Runtime\Rougelike.Core.asmdef.meta             166
Packages\com.rougelike.core\Runtime\Save.meta                              172
Packages\com.rougelike.core\Runtime\Assets\AssetKeyRegistry.cs            1774
Packages\com.rougelike.core\Runtime\Assets\AssetKeyRegistry.cs.meta         59
Packages\com.rougelike.core\Runtime\Audio\IAudioService.cs                1634
Packages\com.rougelike.core\Runtime\Audio\IAudioService.cs.meta             59
Packages\com.rougelike.core\Runtime\Diagnostics\IDebugSurface.cs           923
Packages\com.rougelike.core\Runtime\Diagnostics\IDebugSurface.cs.meta       59
Packages\com.rougelike.core\Runtime\Dialogue\Dialogue.cs                  1922
Packages\com.
... [truncated 2225 chars]
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Documents\engineering\architecture.md</path>
<type>file</type>
<content>
1: # 分层与依赖方向
2: 
3: `AGENTS.md` 说「逻辑和画面分家」，这里是具体怎么分的。
4: 
5: ## 三层，依赖只能朝里
6: 
7: ```
8: Screens/  ──读状态──▶  Model/
9:    │                      ▲
10:    │                      │
11:    └──调服务──▶ Game/ ────┘（组合根接线）
12:                   │
13:                   └──▶ Shared/GameCore/（存档、i18n、音频、对话、成就、平台）
14: ```
15: 
16: | 层 | 位置 | 允许引用 | 禁止引用 |
17: |---|---|---|---|
18: | Model | `Project01/Assets/Model/` | 只有 .NET BCL | **UnityEngine 全系**（asmdef 强制）、GameCore、Screens |
19: | Screens | `Project01/Assets/Screens/` | Model、GameCore、UnityEngine | 不许写规则；不许直接读 JSON 做判定 |
20: | Game | `Project01/Assets/Game/` | 全部 | 不含玩法规则，只做装配 |
21: | GameCore | `Shared/GameCore/` | UnityEngine、Model（只用它的解析工具） | 不许引用 Screens、Game |
22: 
23: `Model/GameModel.asmdef` 里 `"noEngineReferences": true`，所以「Model 引用 UnityEngine」不是靠人盯，是**编译期直接报错**。
24: 
25: ## 同一份 Model，两个运行宿主
26: 
27: `Model/` 的 `.cs` 被两处编译：
28: 
29: 1. Unity 通过 asmdef 编译（游戏运行时）；
30: 2. `tools/ModelHarness/ModelHarness.csproj` 用 `<Compile Include>` 链接同一批文件，供 `run-game --check` / `--simulate` 使用。
31: 
32: 因此 `--check` 与 `--simulate` **不需要启动 Unity**，秒级完成；而且检查的是真代码，不是重写一遍的公式。
33: 
34: 代价：Model 里不能用 Unity 的 `JsonUtility`、不能用 `Application.persistentDataPath`、不能用 `Debug.Log`。JSON 自己解析（`Model/Json/MiniJson.cs`），路径由调用方传入。
35: 
36: ## 数据流
37: 
38: ```
39: Content/data/levels.json   ─┐
40: Content/data/actors.json   ─┼─▶ ContentLoader（Model 层，纯解析）
41: Content/data/weapons.json  ─┤        │
42: Content/data/tuning.json   ─┤        ├─▶ ContentValidator ──▶ --check 的退出码
43: Content/i18n/ui.csv        ─┤        └─▶ GameBootstrap ──▶ TurnEngine ──▶ HudView
44: Content/keys/asset_keys.json┘
45: ```
46: 
47: 界面文字永远走 key：`Loc["ui.hud.hp"]`，不出现
... [truncated 2039 chars]
```
</details>

## 助手 · 2026-12-06 00:11:04

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Content\\data\\game.json"}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Documents\\gdd\\concept.md", "limit": 140}
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Content\data\game.json</path>
<type>file</type>
<content>
1: {
2:   "locale": "zh",
3:   "character": {
4:     "id": "default",
5:     "nameKey": "character.player",
6:     "descKey": "character.player.desc"
7:   },
8:   "combat": {
9:     "playerHp": 26,
10:     "playerAttack": 2,
11:     "playerDefense": 1,
12:     "playerMove": 1,
13:     "playerWeapon": "wp_sword",
14:     "enemyHp": 10,
15:     "enemyAttack": 2,
16:     "enemyDefense": 0,
17:     "enemyMove": 1,
18:     "enemyGold": 2,
19:     "enemyChargeTurns": 1,
20:     "bossHp": 24,
21:     "bossAttack": 4,
22:     "bodyLength": 2,
23:     "segmentHp": 8,
24:     "regenPerTurn": 0.5
25:   },
26:   "board": {
27:     "columns": 16,
28:     "rows": 12,
29:     "startLength": 3,
30:     "foodGrowth": 1,
31:     "foodToDescend": 5,
32:     "hazardChance": 0.03,
33:     "wallDensity": 0.08,
34:     "turnLimit": 0
35:   }
36: }

(End of file - total 36 lines)
</content>
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Documents\gdd\concept.md</path>
<type>file</type>
<content>
1: # 设计真相：concept.md
2: 
3: 这里放**设计层面**的真相。`AGENTS.md` 只放工程约束；两者冲突时，以本文件为准并回头改 `AGENTS.md`。
4: 
5: 三栏规矩：**已确认**写下日期；**建议**都是等试玩结果才能定的；**待决定**不许提前自己拍板。
6: 
7: ---
8: 
9: ## 已确认
10: 
11: | 日期 | 结论 | 对代码的连带影响 |
12: |---|---|---|
13: | 2026-12-03 | 类型：2D roguelike。 | — |
14: | 2026-12-03 | 引擎：Unity 6（6000.3.29f1）+ C#。 | — |
15: | 2026-12-03 | 主平台：Windows PC（Steam）。 | — |
16: | 2026-12-03 | 战斗形态：**回合制**（走一步算一步）。 | `Model/` 不引入时间或帧概念，一切由「动作 → 结算」驱动；`--simulate` 保持「循环调用动作直到结束」的形状，不需要 tick 推进。 |
17: | 2026-12-03 | 回合结构：玩家先输入 → **先结算玩家动作** → 再结算环境（含全部怪物动作）。**（2026-12-05 起由五阶段取代，见下「回合五阶段」）** | ~~Model 的回合循环是「玩家阶段 → 环境阶段」两段式~~；2026-12-05 起改为「开始 → 玩家 → 怪物 → 环境 → 结算与回合结束」五阶段，`--simulate` 按同样五段推进。 |
18: | 2026-12-03 | 玩家输入：**只有移动**，攻击与防御全部自动结算。 | Model 没有「攻击」这个动作；伤害由位置和属性自动触发。Screens 只处理移动输入，不需要攻击按钮。 |
19: | 2026-12-03 | 敌人意图：**明示**。 | 每个回合都要把敌人的下一步意图暴露出来：HUD 要能画，`/state` 要能读到。 |
20: | 2026-12-03 | 同屏敌人数量多，一次多个。 | 视图层用对象池复用敌人表现；Model 侧同样要避免每回合分配，实体用可复用的数组/池，别每次 new。 |
21: | 2026-12-03 | 移动：**4 向**；地图尺寸**可自定义**（不写死在代码里）。 | 地图尺寸与关卡布局必须来自数据；`Model` 只认「宽高 + 格子内容」，不出现魔法数字。 |
22: | 2026-12-03 | 自动攻击由**武器系统**驱动：每回合触发所有武器的自动触发逻辑。 | 武器是数据（触发条件 + 伤害），不是写死的 if 分支；回合结算时遍历武器列表逐个判定，顺序要稳定可复现。 |
23: | 2026-12-03 | 属性：**血 / 攻 / 防 / 移动力**。 | 伤害公式里防御要占位置；移动力决定每回合可走几格，直接影响回合结算循环。 |
24: | 2026-12-03 | 关卡的推进链条：到达出口 **或** 清空本层敌人 → 出现本层出口 → 进入下一关；每 X 关一个 boss；第 30 关后出现关底 boss；击杀后玩家**可选**结束（结算）或继续（无尽），直到主动退出或被击败。 | 需要一个「关卡进度状态机」（普通关 / boss 关 / 关底 / 无尽），X 与 30 都是数据；结算在 Model 里是纯逻辑，不依赖 UI。 |
25: | 2026-12-03 | 武器：**近战 + 远程（直线）**，且都带**冷却回合数**。 | 武器是数据（类型 / 射程 / 伤害 / 冷却）；每回合遍历全部武器，冷却到期的才判定；远程需要直线视线判定（墙要能挡）。 |
26: | 2026-12-03 | boss 节奏：**每 5 关一个 boss**，第 30 关是关底 boss。 | 间隔写进 `tuning.json`；关卡状态机按「普通关 → boss 关 → … →
... [truncated 8921 chars]
```
</details>

## 助手 · 2026-12-06 00:11:06

<details><summary>工具调用：pwsh</summary>

```json
{"command": "cd \"E:\\Unity\\Project01\\Roge\\Rougelike\"; .\\tools\\run-game.ps1 --check 2>&1 | Select-Object -Last 40; Write-Output \"EXIT=$LASTEXITCODE\"", "description": "Run project content validation check", "timeoutMs": 240000}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\tools\\run-game.ps1"}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
progression: format OK (catalog not wired yet)
TUNING OK (7 tables, 14 rows)
[stderr]
dotnet.exe : MSBuild 服务器不可用: 在超时时间内无法连接到服务器；服务器可能启动失败。回退到进程内生成。
所在位置 E:\Unity\Project01\Roge\Rougelike\tools\run-game.ps1:67 字符: 5
+     & dotnet build $cliProj -v q --nologo | Out-Null
+     ~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    + CategoryInfo          : NotSpecified: (MSBuild 服务器不可用:...能启动失败。回退到进程内生成。:String) [], RemoteException
    + FullyQualifiedErrorId : NativeCommandError
 
[exit code: 1]
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\tools\run-game.ps1</path>
<type>file</type>
<content>
1: <#
2:   run-game.ps1 - one entry point for every automated check.
3: 
4:   --check                 validate content data, i18n columns and key references
5:   --simulate [--runs N]    headless Model runs + numeric report
6:   --play [--turns N]       one scripted Model run with a turn log
7:   --shot <screen> <png>    offscreen render of a screen (Unity batchmode)
8:   --no-build               skip rebuilding the CLI (not recommended)
9: 
10:   Exit codes: 0 ok, 1 check/run failed, 2 usage error.
11: #>
12: 
13: $ErrorActionPreference = 'Stop'
14: $root = Split-Path -Parent $PSScriptRoot
15: $cliDll = Join-Path $root 'tools\ModelHarness\bin\Debug\net8.0\Rougelike.ModelHarness.dll'
16: $cliProj = Join-Path $root 'tools\ModelHarness\ModelHarness.csproj'
17: 
18: $check = $false
19: $selftest = $false
20: $simulate = $false
21: $play = $false
22: $shotScreen = $null
23: $shotPath = $null
24: $runs = 200
25: $seed = 12345
26: $turns = 60
27: $json = $false
28: $noBuild = $false
29: $width = 960
30: $height = 720
31: 
32: for ($i = 0; $i -lt $args.Count; $i++) {
33:     switch ([string]$args[$i]) {
34:         '--check'    { $check = $true }
35:         '--simulate' { $simulate = $true }
36:         '--play'     { $play = $true }
37:         '--selftest' { $selftest = $true }
38:         '--json'     { $json = $true }
39:         '--no-build' { $noBuild = $true }
40:         '--runs'     { $i++; $runs = [int]$args[$i] }
41:         '--seed'     { $i++; $seed = [int]$args[$i] }
42:         '--turns'    { $i++; $turns = [int]$args[$i] }
43:         '--width'    { $i++; $width = [int]$args[$i] }
44:         '--height'   { $i++; $height = [int]$args[$i] }
45:         '--shot'     { $
... [truncated 4178 chars]
```
</details>

## 助手 · 2026-12-06 00:11:13

The `--check` aborted at the build step (MSBuild server warning on stderr triggered a terminating error). Let me verify the actual content checks directly.

<details><summary>工具调用：pwsh</summary>

```json
{"command": "cd \"E:\\Unity\\Project01\\Roge\\Rougelike\"\n$env:DOTNET_CLI_USE_MSBUILD_SERVER=0; $env:MSBUILDDISABLENODEREUSE=1\n& dotnet build .\\tools\\ModelHarness\\ModelHarness.csproj -v q --nologo 2>&1 | Select-Object -Last 5\nWrite-Output \"BUILD_EXIT=$LASTEXITCODE\"", "description": "Build ModelHarness CLI", "timeoutMs": 240000}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
已成功生成。
    0 个警告
    0 个错误

已用时间 00:00:00.88
BUILD_EXIT=0
```
</details>

## 助手 · 2026-12-06 00:11:16

<details><summary>工具调用：pwsh</summary>

```json
{"command": "cd \"E:\\Unity\\Project01\\Roge\\Rougelike\"\n& .\\tools\\run-game.ps1 --check --no-build 2>&1 | Select-Object -First 60\nWrite-Output \"CHECK_EXIT=$LASTEXITCODE\"", "description": "Run content check without rebuild", "timeoutMs": 180000}
```
</details>

<details><summary>工具调用：pwsh</summary>

```json
{"command": "cd \"E:\\Unity\\Project01\\Roge\\Rougelike\"\n& .\\tools\\run-game.ps1 --selftest --no-build 2>&1 | Select-Object -Last 30\nWrite-Output \"SELFTEST_EXIT=$LASTEXITCODE\"", "description": "Run headless selftest suite", "timeoutMs": 180000}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
progression: format OK (catalog not wired yet)
TUNING OK (7 tables, 14 rows)
check: 88 ui keys, languages: zh, en
CHECK OK
CHECK_EXIT=0
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
PASS units.all-have-behavior-tree
  PASS enemy.melee-hits-body-not-head
  PASS enemy.body-death-drops-equipment
  PASS enemy.ranged-targets-body-in-line
  PASS enemy.never-steps-onto-player-body
  PASS enemy.charge-rhythm-recovers-after-hit
  PASS enemy.charge-telegraph-direction
  PASS units.move-speed-and-recovery-from-data
  PASS enemy.half-speed-moves-every-other-turn
  PASS enemy.charge-when-stationary-in-range
  PASS enemy.recovery-blocks-after-attack
  PASS enemy.recovery-from-miss
  PASS enemy.recovery-clears-telegraph
  PASS boss.recovery-three-turns
  PASS combat.events-move-and-wait
  PASS combat.events-order-and-kinds
  PASS pathfinder.detours-around-wall
  PASS pathfinder.unreachable
  PASS carry.capture-takes-hp-length-equipment
  PASS carry.normalize-length-and-equipment
  PASS carry.normalize-hp-clamped
  PASS carry.rebuild-keeps-segments-on-floor
  PASS save.roundtrip-and-migrate
  PASS i18n.missing-column-detected
  PASS json.roundtrip
  PASS json.typed-getters
  PASS keys.registry
  PASS content.loads-and-validates
  PASS model.no-engine-references
SELFTEST PASSED 116
SELFTEST_EXIT=0
```
</details>

## 助手 · 2026-12-06 00:11:20

<details><summary>工具调用：pwsh</summary>

```json
{"command": "cd \"E:\\Unity\\Project01\\Roge\\Rougelike\"\n& .\\tools\\run-game.ps1 --simulate --runs 200 --no-build 2>&1 | Select-Object -Last 30\nWrite-Output \"SIM_EXIT=$LASTEXITCODE\"", "description": "Run 200 headless simulations", "timeoutMs": 180000}
```
</details>

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$docx=\"E:\\Unity\\Project01\\游戏设计补充稿.docx\"\n$tmp=Join-Path $env:TEMP \"dsh_docx_extract\"\nRemove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue\nAdd-Type -AssemblyName System.IO.Compression.FileSystem\n[System.IO.Compression.ZipFile]::ExtractToDirectory($docx,$tmp)\n$xml=Get-Content (Join-Path $tmp \"word\\document.xml\") -Raw\n$txt=$xml -replace '</w:p>',\"`n\" -replace '<[^>]+>',''\n[System.Web.HttpUtility]::HtmlDecode($txt) 2>$null\nif (-not $?) { $txt }\nRemove-Item $tmp -Recurse -Force", "description": "Extract text from design supplement docx"}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
simulate: 200 runs, seed 12345..12544
  avg levels: 7.00 / 10   max level: 7
  skill skill.move: 16800
  skill skill.charge: 7400
  bt substream base seed: 12345
  avg kills: 13.00   avg turns: 133.00
  deaths: 200   total kills: 2600
SIM_EXIT=0
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
娓告垙璁捐锛堣崏妗堬級
涓€銆佹父鎴忎粙缁?/w:t>
鎬荤粨锛氳瀺鍚坮ougelike鍏冪礌鐨勶紝浠ヨ椽鍚冭泧鐜╂硶涓哄熀纭€鐨勫洖鍚堝埗鍦扮墷鎺㈢储娓告垙銆?/w:t>鐜╁鏄竴鏉¤椽鍚冭泧鍦ㄩ殢鏈虹敓鎴愮殑鍦扮墷涓帰绱€佹垬鏂椼€佹敹闆嗛亾鍏凤紝瑁呭锛?/w:t>閫氳繃閬撳叿銆佽澶?/w:t>鍙犲姞浜х敓 Build 鍙樺寲锛屼笌鎬墿杩涜鎴樻枟锛屾渶缁堟墦璐oss閫氬叧銆?/w:t>
鍏抽敭璇嶏細鍥炲悎鍒讹細鐜╁涓庢晫浜洪兘鏄互鍥炲悎鍒朵负鍩虹杩涜琛屽姩锛屽垵濮嬮粯璁や竴鍥炲悎涓€娆¤鍔?/w:t>
璐悆铔囷細鐜╁鏄竴鏉¤椽鍚冭泧锛岀敱铔囧ご銆佽泧韬€佽泧灏句笁閮ㄥ垎缁勬垚
鍦扮墷鎺㈢储锛?/w:t>鐜╁涓庢埧闂村唴鐨勬€墿鎴樻枟銆佹垨鐩村鎴块棿鐨勫嚭鍙ｈ繘鍏ヤ笅涓€涓埧闂达紝閲嶅鈥滄垬鏂椻啋濂栧姳鈫掔Щ鍔ㄢ€?/w:t>锛岀洿鍒板埌杈綽oss鎴块棿锛屾渶缁堝嚮璐ユ渶缁坆oss锛屽畬鎴愰€氬叧
浜屻€佺帺瀹舵父鎴忔祦绋嬶紙浠庢墦寮€娓告垙寮€濮嬶級1.鐐瑰嚮寮€濮嬫父鎴?/w:t>
2.閫夋嫨娓告垙瀛樻。
3.浠ラ粯璁よ鑹茶繘鍏ュ噯澶囨埧闂达紝鍦ㄨ鎴块棿涓彲浠ラ€夋嫨鏇存崲瑙掕壊銆佸垵濮嬫鍣ㄣ€佽澶囥€侀亾鍏风瓑锛屼篃鍙互瀵硅鑹层€佹鍣ㄧ殑鏁板€笺€佹晥鏋滆繘琛屽崌绾э紝涔熷彲浠ヨ姳璐瑰眬澶栬祫婧愯喘涔颁竴浜涚壒娈婄墿鍝併€佽В閿佷竴浜汵PC绛?/w:t>4.浠ラ€夋嫨濂界殑鍒濆build寮€濮嬫父鎴忥紝杩涘叆绗竴灞?/w:t>5.杩涘叆鎴块棿锛堝叧鍗★級鍚庯紝闄ゅ幓boss鍏筹紙澶у叧鍗★級鍙兘鎴樻枟澶栵紝鐜╁鍙互閫夋嫨蹇€熷埌杈句笅涓€涓埧闂寸殑鍑哄彛鎴栦笌鏁屼汉鎴樻枟,鎴樻枟杩囩▼涓嚮璐ユ晫浜轰細鎺夎惤濂栧姳锛屾竻鍦哄悗浼氬嚭鐜伴澶栫殑鎴块棿鍑哄彛渚涚帺瀹堕€夋嫨璺嚎銆傜粨鏉熸潯浠讹細鍒拌揪涓嬩竴鍏冲嚭鍙?/w:t>銆?/w:t>6.Boss 鎴?/w:t>锛堝ぇ鍏冲崱锛?/w:t>鍑昏触妤煎眰 Boss 鍚庤繘鍏ヤ笅涓€灞傦紝鎴栨湰灞€缁撴潫锛堣灞傛暟鑰屽畾锛夈€傜粨鏉熸潯浠讹細Boss 姝讳骸鎴栫帺瀹舵浜°€?/w:t>
7.缁撳眬Boss锛氬嚮璐ョ粨灞€boss鍚庯紝鐜╁鍙互閫夋嫨鏍规嵁灞€鍐呰〃鐜扮粨绠楁湰灞€娓告垙鎴栫户缁父鎴忥紙鏃犲敖妯″紡锛夛紝鏃犲敖妯″紡涓嬫€墿鏁板€间細涓嶆柇鎻愬崌锛岀洿鑷崇帺瀹惰鑹叉浜★紝缁撶畻娓告垙

3. 鐜╂硶鏈哄埗锛堢帺瀹惰兘鎰熺煡鍒扮殑瑙勫垯锛?/w:t>
3.1涓栫晫瑙勫垯
娓告垙鍦烘櫙鐢变竴涓釜鏂规牸缁勬垚锛岀帺瀹跺垵濮嬫瘡鍥炲悎鍙互閫夋嫨绉诲姩鎴栨敾鍑伙紝鐜╁鍋氬嚭琛屽姩鍚庯紝鍏堢粨绠楃帺瀹惰涓猴紝鍐嶇粨绠楁€墿琛屼负銆?/w:t>
姣忓洖鍚堢殑涓昏闃舵锛堥渶鍦ㄧ▼搴忎腑浣撶幇锛夛細
1寮€濮嬶紙鐘舵€併€乥uff銆佽鍔ㄧ偣锛?/w:t>-銆?鐜╁琛屽姩锛堢Щ鍔?鏀诲嚮鍗虫椂缁撶畻锛?/w:t>-銆?鎬墿琛屽姩锛堝喅绛?+ 钃勫姏/绉诲姩 + 鍗虫椂浼ゅ锛?/w:t>-銆?鐜琛屼负锛堥櫡闃?姣掗浘/澧炴彺/鏁屽脊鎺ㄨ繘锛?/w:t>-銆?/w:t>5缁撶畻锛堢粺涓€鍒ゆ浜°€佹竻灞傘€侀噾甯併€佹嬀鍙栨帀钀斤級

3.1 鐜╁鎺у埗:
3.1.1瑙掕壊绉诲姩锛歐ASD鎺у埗鏂瑰悜绉诲姩锛岀┖鏍奸敭璺宠繃鏈洖鍚堬紝
3.2   鎶€鑳藉拰娑堣€楀搧锛氶粯璁?涓Ы浣嶏紝鏈€澶?涓Ы浣嶏紝q锛宔锛岄敭瑙﹀彂娑堣€楀搧鐢ㄤ竴涓皯涓€涓紝鎶€鑳芥寔缁瓨鍦紙鍙洿鎹級

.



琛ュ厖绋胯鏄?/w:t>
鏈ˉ鍏呯淇濈暀鍘熻崏妗堝叏鏂囷紝浠呭湪鍚庨潰杩藉姞鈥滃綋鍓嶅凡纭鐨勬父鎴忓唴瀹硅瀹氣€濓紝鐢ㄤ簬缁熶竴璁捐銆佸唴瀹瑰埗浣滀笌鍚庣画瀹炵幇鐨勫彛寰勩€?/w:t>
鏍囨敞绾﹀畾锛?/w:t>
鈥?銆愬凡瀹炵幇銆戝綋鍓嶇増鏈凡缁忔寜姝よ繍琛岋紝鏀瑰姩鍓嶉渶瑕佸厛鏀硅璁°€?/w:t>
鈥?銆愯璁＄洰鏍囥€戞柟鍚戝凡纭畾锛屼絾灏氭湭瀹炵幇锛屽睘浜庡悗缁唴瀹广€?/w:t>
鈥?銆愬緟鎷嶆澘銆戣崏妗堜笌褰撳墠璁惧畾瀛樺湪鍐茬獊锛岄渶瑕佺瓥鍒掔‘璁ゅ悗鍐嶇粺涓€銆?/w:t>
鑼冨洿璇存槑锛氭湰绋垮彧琛ュ厖娓告垙鍐呭锛堣鍒
... [truncated 7067 chars]
```
</details>

## 助手 · 2026-12-06 00:11:27

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$docx=\"E:\\Unity\\Project01\\游戏设计补充稿.docx\"\n$tmp=Join-Path $env:TEMP \"dsh_docx2\"\nRemove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue\nAdd-Type -AssemblyName System.IO.Compression.FileSystem\n[System.IO.Compression.ZipFile]::ExtractToDirectory($docx,$tmp)\n$bytes=[System.IO.File]::ReadAllBytes((Join-Path $tmp \"word\\document.xml\"))\n$xml=[System.Text.Encoding]::UTF8.GetString($bytes)\n$txt=$xml -replace '</w:p>',\"`n\" -replace '<w:tab/>',\"`t\" -replace '<[^>]+>',''\n$txt=[System.Net.WebUtility]::HtmlDecode($txt)\n$txt -split \"`n\" | Where-Object { $_.Trim() } | Select-Object -First 80\nRemove-Item $tmp -Recurse -Force", "description": "Re-extract docx with UTF-8 decoding"}
```
</details>

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\nWrite-Output \"=== working tree diffstat ===\"\ngit -C $root diff --stat 2>&1\nWrite-Output \"=== diff (first 120 lines) ===\"\ngit -C $root diff 2>&1 | Select-Object -First 120", "description": "Show uncommitted working tree changes"}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
游戏设计（草案）
一、游戏介绍
	总结：融合rougelike元素的，以贪吃蛇玩法为基础的回合制地牢探索游戏。玩家是一条贪吃蛇在随机生成的地牢中探索、战斗、收集道具，装备，通过道具、装备叠加产生 Build 变化，与怪物进行战斗，最终打败boss通关。
关键词：	回合制：玩家与敌人都是以回合制为基础进行行动，初始默认一回合一次行动
	贪吃蛇：玩家是一条贪吃蛇，由蛇头、蛇身、蛇尾三部分组成
	地牢探索：玩家与房间内的怪物战斗、或直奔房间的出口进入下一个房间，重复“战斗→奖励→移动”，直到到达boss房间，最终击败最终boss，完成通关
二、玩家游戏流程（从打开游戏开始）	1.点击开始游戏
	2.选择游戏存档
	3.以默认角色进入准备房间，在该房间中可以选择更换角色、初始武器、装备、道具等，也可以对角色、武器的数值、效果进行升级，也可以花费局外资源购买一些特殊物品、解锁一些NPC等	4.以选择好的初始build开始游戏，进入第一层	5.进入房间（关卡）后，除去boss关（大关卡）只能战斗外，玩家可以选择快速到达下一个房间的出口或与敌人战斗,战斗过程中击败敌人会掉落奖励，清场后会出现额外的房间出口供玩家选择路线。结束条件：到达下一关出口。	6.Boss 战（大关卡）击败楼层 Boss 后进入下一层，或本局结束（视层数而定）。结束条件：Boss 死亡或玩家死亡。
	7.结局Boss：击败结局boss后，玩家可以选择根据局内表现结算本局游戏或继续游戏（无尽模式），无尽模式下怪物数值会不断提升，直至玩家角色死亡，结算游戏
3. 玩法机制（玩家能感知到的规则）
	3.1世界规则
		游戏场景由一个个方格组成，玩家初始每回合可以选择移动或攻击，玩家做出行动后，先结算玩家行为，再结算怪物行为。
	每回合的主要阶段（需在程序中体现）：
	1开始（状态、buff、行动点）-》2玩家行动（移动/攻击即时结算）-》3怪物行动（决策 + 蓄力/移动 + 即时伤害）-》4环境行为（陷阱/毒雾/增援/敌弹推进）-》5结算（统一判死亡、清层、金币、拾取掉落）	
	3.1 玩家控制:
		3.1.1角色移动：WASD控制方向移动，空格键跳过本回合，
		3.2   技能和消耗品：默认2个槽位，最大3个槽位，q，e，键触发	消耗品用一个少一个，技能持续存在（可更换）
.
补充稿说明
本补充稿保留原草案全文，仅在后面追加“当前已确认的游戏内容设定”，用于统一设计、内容制作与后续实现的口径。
标注约定：
• 【已实现】当前版本已经按此运行，改动前需要先改设计。
• 【设计目标】方向已确定，但尚未实现，属于后续内容。
• 【待拍板】草案与当前设定存在冲突，需要策划确认后再统一。
范围说明：本稿只补充游戏内容（规则、阶段、数值、道具、关卡、敌人、Boss、流程），不涉及工程实现细节。
三、术语与基本单位
术语
定义
蛇头
玩家本体，占 1 格，拥有 HP、攻击、防御、朝向、当前武器。
身体节
跟随蛇头移动的节，每节占 1 格，各自拥有 HP、朝向、装备槽；允许彼此重叠。
蛇尾
最后一节身体节的习惯称呼，规则上与身体节相同。
行动点
玩家一回合可执行的动作次数。默认 1 点，香蕉可让接下来 5 个回合变成 2 点。
意图
敌人在本回合准备做什么，分为待机、移动、蓄力、出手。
蓄力 / 预警
敌人锁定一次攻击，头顶显示方向箭头；下一回合才真正出手，玩家可以走位躲开或弹反。
格子
最小空间单位，1 格 = 1 个蛇头/身体节/小怪；Boss 占 2×2 格。
关卡（房间）
一章内的一张地图，清空敌人后开启传送门。
章节
一组关卡；当前为 A、B 两章，各 5 关。
传送门
清层后出现在离出生点最远的可走格，蛇头走进去进入下一关。
局内金币
本局击杀敌人获得，只能在本局商店消费，不跨局保留。
局外金币
本局结算后按存活/死亡比例转化，用于局外成长。
空间规则：
• 同一格可以同时存在多个身体节（允许重叠）；蛇头与身体节也允许重叠。
• 敌人（含 Boss 足迹）不得与蛇头或任何身体节重叠；敌人移动、被拉拽、被击退时都要检查。
• 玩家主动走进敌人所在格 = 攻击，玩家不会移动进
... [truncated 433 chars]
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
=== working tree diffstat ===
 Assets/Game/CombatSession.cs               |  2 +-
 Assets/Game/GameDebugSurface.cs            | 18 ++++++++-----
 Assets/Model/AI/BtContext.cs               |  2 +-
 Assets/Model/Actors/Actor.cs               | 21 +++++++++------
 Assets/Model/Actors/RunCarry.cs            | 10 +++----
 Assets/Model/Characters/CharacterSheet.cs  | 43 ++++++++++++++++++++++--------
 Assets/Model/Characters/CharacterStats.cs  | 24 ++++++++++++-----
 Assets/Model/Levels/EnvironmentPhase.cs    | 14 +++++-----
 Assets/Model/Levels/LevelBuilder.cs        |  4 +--
 Assets/Model/Levels/PlayerPhase.cs         |  3 ++-
 Assets/Model/Levels/WeaponPhase.cs         |  4 ++-
 Assets/Model/Rules/CombatConfig.cs         | 10 ++++---
 Assets/Model/Runs/CombatSimulator.cs       |  4 +--
 Assets/Model/Weapons/BulletResolver.cs     |  5 ++--
 Assets/Screens/ActorHealthBar.cs           |  4 +--
 Assets/Screens/CombatHud.cs                |  2 +-
 Assets/Screens/DebugHoverTooltip.cs        |  4 +--
 tools/ModelHarness/Program.cs              |  4 +--
 tools/ModelHarness/Tests/CharacterTests.cs | 33 +++++++++++++++++++++++
 19 files changed, 146 insertions(+), 65 deletions(-)
=== diff (first 120 lines) ===
diff --git a/Assets/Game/CombatSession.cs b/Assets/Game/CombatSession.cs
index a090e4f..1ce3a88 100644
--- a/Assets/Game/CombatSession.cs
+++ b/Assets/Game/CombatSession.cs
@@ -101,7 +101,7 @@ namespace Rougelike.Game
             LevelId = entry.Level;
             Content.Levels.TryGet(LevelId, out var level);
             // 跨关携带 HP、总长度与各节装备；首关 _carry 为 null，沿用关卡配置。
-            Run = LevelBuilder.Create(level, _config, Content.Weapons, Seed + index, _carry?.Hp ?? -1,
+            Run = LevelBuilder.Create(level, _config, Content.Weapons, Seed + index, _carry?.H
... [truncated 5517 chars]
```
</details>

## 助手 · 2026-12-06 00:11:30

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\unity.ps1"}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Documents\\engineering\\验收摘要.md"}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Asset\\贪吃蛇\\snake.py", "limit": 40}
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\unity.ps1</path>
<type>file</type>
<content>
1: <#
2: Unity 6.3 Pipeline API helper.
3: 
4: Talks to a running Unity Editor's built-in Pipeline HTTP server
5: (com.unity.pipeline). Discovers the port + bearer token from
6: <project>/Library/Pipeline/.unity-pipeline-port and runs one command.
7: 
8: Usage (from E:\Unity\Project01):
9:   .\unity.ps1 editor status
10:   .\unity.ps1 scene get_hierarchy
11:   .\unity.ps1 gameobject find --name Player
12:   .\unity.ps1 -ProjectPath 'D:\Other\Project' asset find --query Cube
13:   .\unity.ps1 -Raw editor status        # print the whole exec envelope
14: 
15: Everything that is not an option below is forwarded verbatim as the
16: command's argv. Exit code is 0 on success, 1 when the command fails or
17: no running Editor is found.
18: #>
19: 
20: $ProjectPath = 'E:\Unity\Project01\Roge\Rougelike'
21: $TimeoutMs = 60000
22: $Raw = $false
23: $tokens = New-Object 'System.Collections.Generic.List[string]'
24: 
25: for ($i = 0; $i -lt $args.Count; $i++) {
26:     $a = [string]$args[$i]
27:     switch ($a) {
28:         '-ProjectPath' { $i++; if ($i -lt $args.Count) { $ProjectPath = [string]$args[$i] } }
29:         '-TimeoutMs'   { $i++; if ($i -lt $args.Count) { $TimeoutMs = [int]$args[$i] } }
30:         '-Raw'         { $Raw = $true }
31:         default        { $tokens.Add($a) }
32:     }
33: }
34: 
35: if ($tokens.Count -eq 0) {
36:     Write-Error 'Usage: .\unity.ps1 <group> <name> [--param value ...]'
37:     exit 1
38: }
39: 
40: $descriptor = Join-Path $ProjectPath 'Library\Pipeline\.unity-pipeline-port'
41: if (-not (Test-Path -LiteralPath $descriptor)) {
42:     Write-Error "No Unity Pipeline instance found: '$descriptor' is missing. Is the Editor open?"
43:     exit 1
44: }
45: 
46: $info = Get
... [truncated 1312 chars]
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Documents\engineering\验收摘要.md</path>
<type>file</type>
<content>
1: # 当前验收摘要
2: 
3: > 更新：2026-12-05（以 GDD 为标尺的当前状态）
4: > 本文只记录**事实与缺口**，不替设计拍板。
5: 
6: ## 一、能跑的命令与真实输出
7: 
8: ```powershell
9: .\tools\run-game.ps1 --check      # CHECK OK（37 个 ui key，中英齐全）
10: .\tools\run-game.ps1 --selftest   # SELFTEST PASSED 46
11: .\tools\run-game.ps1 --simulate --runs 20
12: .\tools\run-game.ps1 --shot board out\board.png
13: .\tools\run-game.ps1 --shot shop  out\shop.png
14: .\tools\run-game.ps1 --shot meta  out\meta.png
15: ```
16: 
17: `--simulate --runs 20`（当前数值：玩家 26 血 / 敌 10 血 2 攻 / 每杀 2 金）：
18: 
19: ```
20: simulate: 20 runs, seed 12345..12364
21:   avg levels: 8.00 / 10   max level: 8
22:   avg kills: 14.00   avg turns: 120.00
23:   deaths: 20   total kills: 280
24: ```
25: 
26: 注：地图与 AI 都是确定性的，同 seed 序列结果一致，所以 20 局数值完全相同；这是「固定地图 + 确定性策略」的必然结果，不是统计 bug。
27: 
28: ## 二、已经实现的
29: 
30: | 模块 | 状态 |
31: |---|---|
32: | 蛇身 | 多节、贪吃蛇跟随、允许重叠、每节独立 HP/朝向、死亡补位、每回合回血 |
33: | 回合 | 玩家阶段 → 玩家武器 → 环境阶段（敌人逐个行动 + 敌弹推进）→ 回合 +1 |
34: | 武器 | 武器表（`weapons.json`），近战撞击、远程回合末自动发射、从蛇头两侧出弹、冷却、射程、穿透、撞墙消失 |
35: | 敌人 | 4 向 BFS 寻路、一回合蓄力预警（本回合起手、下个环境阶段出手）、头顶四向箭头、移动进射程当回合起手、落空也算出手、意图暴露、敌方子弹每回合 1 格、身体挡弹 |
36: | 关卡 | 章节 A→B，10 张手写 15×9 地图，A5/B5 为 boss 关；`--check` 校验章节/关卡/出生点/武器引用 |
37: | 统计与结算 | `RunStats`（击杀/关卡/剩余节/时长/金币），分数占位公式，`metaGold = 分 × 100%/50%` |
38: | 局内商店 | 两档回血（10 金回 5 / 18 金回 10），金币来自击杀；`S` 开关、`1/2` 购买 |
39: | 局外成长 | `progression.json` 5 项成长 + 武器解锁价；`MetaBoosts` 套用到战斗数值；存档 v3（金币/等级/解锁，v2 可迁移） |
40: | 界面 | 战斗画面（墙/地板/头/身体/敌人/敌弹）、HUD（关卡/HP/回合/武器/意图）、商店与局外覆盖层 |
41: | 自动化 | `--check` / `--selftest`（46 条）/ `--simulate` / `--play` / `--shot board|shop|meta`、PlaySmoke |
42: | 调试接口 | `/state`（level/hp/body/enemies+intent/charge/telegraph/bullets/stats/profile）、`/actio
... [truncated 1943 chars]
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Asset\贪吃蛇\snake.py</path>
<type>file</type>
<content>
1: import pygame as p
2: from pygame import locals
3: import random as r
4: import time
5: p.init()
6: screen=p.display.set_mode((660,480))
7: bg=p.image.load('bg.png')
8: apple=p.image.load('apple.png')
9: body=p.image.load('body.png')
10: up=p.image.load('up.png')
11: down=p.image.load('down.png')
12: left=p.image.load('left.png')
13: right=p.image.load('right.png')
14: banana=p.image.load('banana.png')
15: strawberry=p.image.load('strawberry.png')
16: orange=p.image.load('orange.png')
17: myfont=p.font.Font('neuropol.ttf',20)
18: t=p.time.Clock()
19: x,y=240,120
20: pos=[(180,90),(180,120),(210,120),(x,y)]
21: p.display.set_caption('snake')
22: seth='right'
23: head=right
24: speed=2
25: a_x,a_y=360,300
26: b_x,b_y=180,360
27: o_x,o_y=480,360
28: s_x,s_y=510,240
29: score=0
30: R=0
31: G=0
32: B=0
33: a_num=0
34: b_num=0
35: o_num=0
36: s_num=0
37: state=0
38: answer_a=8
39: answer_b=5
40: answer=answer_a*answer_b

(Showing lines 1-40 of 209. Use offset=41 to continue.)
</content>
```
</details>

## 助手 · 2026-12-06 00:11:34

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\nWrite-Output \"=== ProjectVersion ===\"; Get-Content \"$root\\ProjectSettings\\ProjectVersion.txt\"\nWrite-Output \"=== manifest.json ===\"; Get-Content \"$root\\Packages\\manifest.json\"\nWrite-Output \"=== levels.json head ===\"; Get-Content \"$root\\Content\\data\\levels.json\" -TotalCount 30\nWrite-Output \"=== chapters.json ===\"; Get-Content \"$root\\Content\\data\\chapters.json\"", "description": "Check Unity version, packages, level data"}
```
</details>

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\nWrite-Output \"=== biggest C# files ===\"\nGet-ChildItem -Path $root\\Assets,$root\\Packages,$root\\tools -Recurse -Filter *.cs -File -ErrorAction SilentlyContinue |\n  ForEach-Object { [pscustomobject]@{Lines=(Get-Content $_.FullName | Measure-Object -Line).Lines; Path=$_.FullName.Substring($root.Length+1)} } |\n  Sort-Object Lines -Descending | Select-Object -First 12 | Format-Table -AutoSize\nWrite-Output \"=== ModelHarness tests ===\"\nGet-ChildItem -Path $root\\tools\\ModelHarness -Recurse -File -Include *.cs,*.csproj | Select-Object @{n='Rel';e={$_.FullName.Substring($root.Length+1)}}, Length | Format-Table -AutoSize", "description": "Find largest source files and harness layout"}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
=== ProjectVersion ===
m_EditorVersion: 6000.3.30f1
m_EditorVersionWithRevision: 6000.3.30f1 (2fdaaa454674)
=== manifest.json ===
{
  "dependencies": {
    "com.unity.2d.animation": "13.0.6",
    "com.unity.2d.aseprite": "3.0.2",
    "com.unity.2d.psdimporter": "12.0.2",
    "com.unity.2d.sprite": "1.0.0",
    "com.unity.2d.spriteshape": "13.0.0",
    "com.unity.2d.tilemap": "1.0.0",
    "com.unity.2d.tilemap.extras": "6.0.3",
    "com.unity.2d.tooling": "1.0.4",
    "com.unity.collab-proxy": "2.14.0",
    "com.unity.ide.rider": "3.1.0",
    "com.unity.ide.visualstudio": "2.0.26",
    "com.unity.inputsystem": "1.20.1",
    "com.unity.multiplayer.center": "1.0.1",
    "com.unity.render-pipelines.universal": "17.3.0",
    "com.unity.test-framework": "1.6.0",
    "com.unity.timeline": "1.8.13",
    "com.unity.ugui": "2.0.0",
    "com.unity.visualscripting": "1.9.13",
    "com.unity.modules.accessibility": "1.0.0",
    "com.unity.modules.adaptiveperformance": "1.0.0",
    "com.unity.modules.ai": "1.0.0",
    "com.unity.modules.androidjni": "1.0.0",
    "com.unity.modules.animation": "1.0.0",
    "com.unity.modules.assetbundle": "1.0.0",
    "com.unity.modules.audio": "1.0.0",
    "com.unity.modules.cloth": "1.0.0",
    "com.unity.modules.director": "1.0.0",
    "com.unity.modules.imageconversion": "1.0.0",
    "com.unity.modules.imgui": "1.0.0",
    "com.unity.modules.jsonserialize": "1.0.0",
    "com.unity.modules.particlesystem": "1.0.0",
    "com.unity.modules.physics": "1.0.0",
    "com.unity.modules.physics2d": "1.0.0",
    "com.unity.modules.screencapture": "1.0.0",
    "com.unity.modules.terrain": "1.0.0",
    "com.unity.modules.terrainphysics": "1.0.0",
    "com.unity.modules.tilemap": "1.0.0",
    "com.unity.modules.ui": "
... [truncated 3473 chars]
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
=== biggest C# files ===

Lines Path                                                            
----- ----                                                            
  533 tools\ModelHarness\Tests\RulesTests.cs                          
  398 Assets\Game\GameBootstrap.cs                                    
  394 tools\ModelHarness\Tests\LevelTests.cs                          
  315 Assets\Screens\ActorAnimator.cs                                 
  295 tools\ModelHarness\Tests\CombatRhythmTests.cs                   
  286 Packages\com.rougelike.core\Runtime\Json\MiniJson.cs            
  278 tools\ModelHarness\Program.cs                                   
  273 Packages\com.rougelike.core\Unity\Diagnostics\DebugHttpServer.cs
  248 Assets\Model\Levels\LevelTable.cs                               
  243 Assets\Game\GameDebugSurface.cs                                 
  239 Assets\Model\Levels\EnvironmentPhase.cs                         
  236 Assets\Screens\ActorHealthBar.cs                                


=== ModelHarness tests ===

Rel                                                                                Length
---                                                                                ------
tools\ModelHarness\obj\Debug\net8.0\.NETCoreApp,Version=v8.0.AssemblyAttributes.cs    198
tools\ModelHarness\obj\Debug\net8.0\ModelCli.AssemblyInfo.cs                         1028
tools\ModelHarness\obj\Debug\net8.0\ModelHarness.AssemblyInfo.cs                     1040
tools\ModelHarness\Tests\AiTests.cs                                                  9244
tools\ModelHarness\Tests\CharacterTests.cs                                          14803
tools\ModelHarness\Tests\CombatRhythmTests.cs                                       18887
to
... [truncated 815 chars]
```
</details>

## 助手 · 2026-12-06 00:11:38

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\nWrite-Output \"=== remote ===\"; git -C $root remote -v 2>&1\nWrite-Output \"=== unpushed ===\"; git -C $root log --oneline origin/main..HEAD 2>&1 | Measure-Object -Line | Select-Object Lines\nWrite-Output \"=== board columns usage ===\"\nSelect-String -Path \"$root\\Assets\\Model\\*.cs\",\"$root\\Assets\\Model\\**\\*.cs\",\"$root\\Assets\\Game\\*.cs\" -Pattern \"Columns|board\\.columns|BoardConfig\" -ErrorAction SilentlyContinue | Select-Object -First 12 | ForEach-Object { \"{0}:{1}: {2}\" -f $_.Filename, $_.LineNumber, $_.Line.Trim() }", "description": "Check git remote and board config usage"}
```
</details>

<details><summary>工具调用：grep</summary>

```json
{"pattern": "HudView|Shared/GameCore|actors\\.json|tuning\\.json|DebugServer|probe\\.cmd|package-win", "path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Documents"}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
=== remote ===
origin	https://github.com/zhaowuhuaniao/RougeLike.git (fetch)
origin	https://github.com/zhaowuhuaniao/RougeLike.git (push)
=== unpushed ===

Lines
-----
    0
=== board columns usage ===
Board.cs:11: public Board(int columns, int rows)
Board.cs:13: if (columns <= 0) throw new ArgumentOutOfRangeException(nameof(columns));
Board.cs:15: Columns = columns;
Board.cs:17: _walls = new bool[columns * rows];
Board.cs:20: public int Columns { get; }
Board.cs:24: public bool InBounds(Cell cell) => cell.X >= 0 && cell.Y >= 0 && cell.X < Columns && cell.Y < Rows;
Board.cs:36: public int Index(Cell cell) => cell.Y * Columns + cell.X;
Board.cs:41: for (var x = 0; x < Columns; x++)
SkirmishLevel.cs:18: var board = new Board(config.Columns, config.Rows);
SkirmishLevel.cs:38: var x = config.Columns - 2 - i * 2;
MetaBoosts.cs:44: Columns = baseConfig.Columns,
GameConfig.cs:12: public int Columns = 16;
```
</details>

<details><summary>工具结果：grep</summary>

```text
Found 19 matches

Roge\Rougelike\Documents\gdd\gdd-tables.md
Line 3: > 状态：**规格已写，尚未实现**。现有 `actors.json` / `weapons.json` 需要按本文迁移。
Line 234: | `actors.json` | `units.json`（加 `tier` / `size` / `attackRange` / `bodyLength` / `goldDrop`） |
Line 237: | `tuning.json` | 保留，追加章节相关常量 |

Roge\Rougelike\Documents\gdd\concept.md
Line 26: | 2026-12-03 | boss 节奏：**每 5 关一个 boss**，第 30 关是关底 boss。 | 间隔写进 `tuning.json`；关卡状态机按「普通关 → boss 关 → … → 关底 → 无尽」推进。 |
Line 33: | 2026-12-03 | 单位占地格数**可编辑**（`actors.json` 的 `size`）：1×1、2×2、3×3…，boss 用大方阵。 | (X,Y) 是方阵**左上角**；占用、寻路、射程、撞击、渲染一律按方阵算；`--check` 校验方阵不越界、不压墙、不与其他单位重叠。 |
Line 134: > 旧占位模型「下探一层掉一次血」是骨架阶段的临时假数据，**已被本次设计取代**。M1 会把 `RunRules.Descend` 换成格子地图 + 五阶段回合（旧稿的「两段式」已作废），`tuning.json` / `floors.json` / `hazards.json` 一并重做。

Roge\Rougelike\Documents\gdd\combat-bullets.md
Line 209: - `actors.json` 引用了一件不存在的远程武器

Roge\Rougelike\Documents\engineering\verification.md
Line 265: 旧的 `SnakeRun/BoardView/HudView/GameSession` 仍然编译通过但已不被场景使用，等 `--simulate/--play` 切到新内核后删除。
Line 268: 删除：`SnakeRun`、`LevelGenerator`、旧 `RunSimulator`、旧 `GameSession`、`BoardView`、`HudView`，以及依赖它们的 `snake.*` 检查。`RunStatus` 枚举迁到 `RunState.cs`。

Roge\Rougelike\Documents\engineering\architecture.md
Line 13:                   └──▶ Shared/GameCore/（存档、i18n、音频、对话、成就、平台）
Line 21: | GameCore | `Shared/GameCore/` | UnityEngine、Model（只用它的解析工具） | 不许引用 Screens、Game |
Line 40: Content/data/actors.json   ─┼─▶ ContentLoader（Model 层，纯解析）
Line 42: Content/data/tuning.json   ─┤        ├─▶ ContentValidator ──▶ --check 的退出码
Line 43: Content/i18n/ui.csv        ─┤        └─▶ GameBootstrap ──▶ TurnEngine ──▶ HudView
Line 49: **发行包的内容从哪来：** 源目录只有一个，就是仓库根的 `Content/`。`tools/package-win.ps1` 在构建前把它同步到 `Project01/Assets/StreamingAssets/Content/`（生成物，已 gitignore）。编辑器与批处理直接读仓库根，所以调数值永远只改一个地方。
Line 77: *
... [truncated 335 chars]
```
</details>

## 助手 · 2026-12-06 00:11:42

<details><summary>工具调用：grep</summary>

```json
{"path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Documents\\gdd\\open-questions.md", "pattern": "^#{1,3} |^\\| ?[A-Z]?\\d+"}
```
</details>

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\nWrite-Output \"=== self-check count in verification.md ===\"\n(Select-String -Path \"$root\\Documents\\engineering\\verification.md\" -Pattern '^\\|' | Measure-Object).Count\nWrite-Output \"=== ui.csv rows ===\"\n(Get-Content \"$root\\Content\\i18n\\ui.csv\" | Measure-Object -Line).Lines\nWrite-Output \"=== scripts ===\"\nGet-ChildItem \"$root\\tools\" -File | Select-Object Name, Length | Format-Table -AutoSize\nWrite-Output \"=== README-ish files at root ===\"\nGet-ChildItem $root -File | Select-Object Name | Format-Table -AutoSize", "description": "Collect doc and tooling stats"}
```
</details>

<details><summary>工具结果：grep</summary>

```text
Found 60 matches

Roge\Rougelike\Documents\gdd\open-questions.md
Line 1: # 开放问题：已回答 + 仍需确认
Line 8: ## 一、已答（1–25）
Line 12: | 1 | 单位表 `hp` 是什么 | **头部血量** | `concept.md`、`gdd-tables.md` §1.3 |
Line 13: | 2 | 头有独立血条吗 | 同 1（有），头死＝蛇死 | 同上 |
Line 14: | 3 | 身体死后的「拼接」 | **A：补位，总长度 -1** | `combat-bullets.md` §7.4 |
Line 15: | 4 | 装备是否永久丢失 | **掉地上可拾取** | 同上（原「丢失」已作废） |
Line 16: | 5 | 一格多节挨打的伤害分配 | **范围伤害全扣；单发子弹只打最上面一截** | 同上 |
Line 17: | 6 | 蛇头朝向来源 | **最后一次成功移动的方向**；且**每节身体独立保存朝向**（L 型各节朝向不同） | 同上 |
Line 18: | 7 | 回合与实时怎么共存 | 你给的顺序：回合结束 → 发射 → 播特效 → 命中 → 扣血；~~这是回合结算内的一段飞行阶段~~（2026-12-05 作废：无飞行阶段，子弹按格推进） | `combat-bullets.md` §3 |
Line 19: | 8 | 章节数字 | **先搭基础框架**，具体数字后定 | `gdd-maps-endings.md` |
Line 20: | 9 | 局内金币用途 | **买回血、买道具** | `gdd-progression.md` §2 |
Line 21: | 10 | 精英怪增幅 | 血 ×2.0、攻 ×1.5（先这样） | `open-questions` 原建议 |
Line 22: | 11 | 身体节能否回血/再生 | **能缓慢回血**（速率可配、可被装备修改）；**不能再生**；获得道具**可能增加身体长度** | `concept.md`、`gdd-tables.md` |
Line 23: | 12 | 敌人打头还是打身体 | **小怪就近打；精英与 boss 锁头** | `concept.md` |
Line 24: | 13 | 身体会不会被挤进敌人格 | 同意建议（不挤进） | `concept.md` |
Line 25: | 14 | 玩家子弹速度 | ~~按时间算，约 500 格/秒~~ → **每回合推进 10 格**（2026-12-05 修订，按格结算） | `combat-bullets.md` §3 |
Line 26: | 15 | 敌人子弹节奏 | **不落地，每回合移动一格**，直到击中边界或玩家 | 同上 |
Line 27: | 16 | 撞墙/友军 | 撞墙消失、不伤同阵营 | 同上 |
Line 28: | 17 | 蓄力节奏 | ~~N 结束开始蓄力 → N+1 继续蓄力 → N+2 必定出手~~ → **E0 起手 → E1 出手，一回合预警，没有 E2**（2026-12-05 修订） | `combat-bullets.md` §1.1 |
Line 29: | 18 | 远程武器表是否独立 | **并入 `weapons.json`** | `gdd-tables.md` §3 |
Line 30: | 19 | 物品三类 | **武器**：1 把、开局带、整局不变；**装备**：负载蛇身、有战斗逻辑、可买卖；**道具**：不在战斗场景出现、有额外效果、可买卖拾取。开局带几件**先不考虑** | `gdd-tables.md` §2 |
Line 31: | 20 | 局外金币结算 | **未死亡 100%、死亡 50%**（按分数折算） | `gdd-progression.md` §2 |
Line 32: | 21 | 死亡是否给局外金币 | 同 20 | 同上 |
Line 33: | 22 | boss 关要不要小怪 | **不预置小怪**，但 boss 可能**分裂/召唤**小怪，看后续设计 | `conce
... [truncated 2272 chars]
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
=== self-check count in verification.md ===
121
=== ui.csv rows ===
89
=== scripts ===

Name             Length
----             ------
export-demo.ps1    1627
pack.ps1           1079
run-game.cmd        197
run-game.ps1       5480
sync-palette.ps1   1577
test-checks.cmd     109
test-checks.ps1    9764
tuning.ps1        15807


=== README-ish files at root ===

Name                         
----                         
.gitattributes               
.gitignore                   
AGENTS.md                    
Assembly-CSharp-Editor.csproj
Assembly-CSharp.csproj       
CLAUDE.md                    
Rougelike.Bootstrap.csproj   
Rougelike.Core.csproj        
Rougelike.Core.Unity.csproj  
Rougelike.Editor.csproj      
Rougelike.Game.csproj        
Rougelike.Model.csproj       
Rougelike.Screens.csproj     
Rougelike.sln
```
</details>

## 助手 · 2026-12-06 00:11:45

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\ngit -C $root diff -- tools/ModelHarness/Tests/CharacterTests.cs 2>&1\nWrite-Output \"=== new file HpText.cs ===\"\nGet-Content \"$root\\Assets\\Screens\\HpText.cs\" -TotalCount 40", "description": "Inspect in-progress test and new file"}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
diff --git a/tools/ModelHarness/Tests/CharacterTests.cs b/tools/ModelHarness/Tests/CharacterTests.cs
index cd31b22..2912dff 100644
--- a/tools/ModelHarness/Tests/CharacterTests.cs
+++ b/tools/ModelHarness/Tests/CharacterTests.cs
@@ -48,6 +48,39 @@ namespace Rougelike.ModelHarness
                 return resolved.Attack == 17 ? null : $"attack {resolved.Attack}, expected 17";
             });
 
+            Check("character.max-hp-fractional", () =>
+            {
+                // 公式：(base + 局外成长 + 道具固定值 + 装备固定值) × (1 + Σ百分比)。
+                // 局外成长仍是 Flat、Priority 1000；这里用真实管线结算，不另写一份公式。
+                var sheet = new CharacterSheet(new CharacterStats(maxHp: 10f));
+                sheet.Add(new StatModifier(CharacterStat.MaxHp, flat: 5,
+                    priority: MetaBoosts.MetaBoostPriority, source: "meta.hp"));
+                sheet.Add(new StatModifier(CharacterStat.MaxHp, flat: 10, priority: 0, source: "item.flat"));
+                sheet.Add(new StatModifier(CharacterStat.MaxHp, percent: 0.1f, priority: 0, source: "item.pct-a"));
+                sheet.Add(new StatModifier(CharacterStat.MaxHp, percent: 1.0f, priority: 0, source: "item.pct-b"));
+
+                var resolved = sheet.Resolve();
+                // (10 + 5 + 10) × (1 + 0.1 + 1.0) = 25 × 2.1 = 52.5（不取整）。
+                return Math.Abs(resolved.MaxHp - 52.5f) < 0.0001f
+                    ? null
+                    : $"maxHp {resolved.MaxHp}, expected 52.5";
+            });
+
+            Check("character.max-hp-percent-additive", () =>
+            {
+                var sheet = new CharacterSheet(new CharacterStats(maxHp: 10f));
+                sheet.Add(new StatModifier(CharacterStat.MaxHp, percent: 0.1f, source: "item.pct-a"));
+                sheet.Add(new StatModifier(Charac
... [truncated 1076 chars]
```
</details>

## 助手 · 2026-12-06 00:11:47

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Assets\\Screens\\HpText.cs"}
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Assets\Screens\HpText.cs</path>
<type>file</type>
<content>
1: using System.Globalization;
2: 
3: namespace Rougelike.Screens
4: {
5:     /// <summary>
6:     /// HP 数字的显示格式：整数不带小数点（25），带小数的保留 1 位（52.5）。
7:     /// 只用于表现层与调试文本，不参与规则结算；规则里的 MaxHp 仍是完整 float。
8:     /// </summary>
9:     public static class HpText
10:     {
11:         public static string Format(float value) => value.ToString("0.#", CultureInfo.InvariantCulture);
12:     }
13: }

(End of file - total 13 lines)
</content>
```
</details>

## 助手 · 2026-12-06 00:11:49

<details><summary>工具调用：read_image</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\out\\combat-telegraph.png"}
```
</details>

<details><summary>工具结果：read_image</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\out\combat-telegraph.png</path>
<type>image</type>
<content>
image/png image, 960x720 px, 71069 bytes
</content>
```
</details>

## 助手 · 2026-12-06 00:11:50

<details><summary>工具调用：read_image</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\out\\combat-ui.png"}
```
</details>

<details><summary>工具结果：read_image</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\out\combat-ui.png</path>
<type>image</type>
<content>
image/png image, 960x720 px, 61200 bytes
</content>
```
</details>

## 助手 · 2026-12-06 00:11:52

<details><summary>工具调用：read_image</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Content\\art\\snake_head_right.png"}
```
</details>

<details><summary>工具结果：read_image</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Content\art\snake_head_right.png</path>
<type>image</type>
<content>
image/png image, 30x30 px, 2099 bytes
</content>
```
</details>

## 助手 · 2026-12-06 00:11:56

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\nWrite-Output \"HEAD:      $(git -C $root rev-parse --short HEAD)\"\nWrite-Output \"origin/main: $(git -C $root rev-parse --short origin/main 2>&1)\"\nWrite-Output \"=== board size in level maps vs game.json ===\"\nSelect-String -Path \"$root\\Content\\data\\levels.json\" -Pattern '\"###############\"' | Measure-Object | Select-Object Count\nWrite-Output \"=== check whether GameConfig.Columns used for maps ===\"\nGet-Content \"$root\\Assets\\Model\\Rules\\GameConfig.cs\"", "description": "Verify remote sync and board size definitions"}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
HEAD:      27fcda2
origin/main: 27fcda2
=== board size in level maps vs game.json ===

Count
-----
   20
=== check whether GameConfig.Columns used for maps ===
using System;
using Rougelike.Core.Json;

namespace Rougelike.Model
{
    /// <summary>
    /// 鎵€鏈夊彲璋冩暟鍊奸兘鏉ヨ嚜 Content/data/game.json銆傞粯璁ゅ€肩殑瀛樺湪鍙槸涓轰簡璁╃己灏戞枃浠舵椂
    /// 鐢?--check 鏄庣‘鎶ラ敊锛岃€屼笉鏄骇鍑轰竴涓棤娉曟父鐜╃殑妫嬬洏銆?    /// </summary>
    public sealed class GameConfig
    {
        public int Columns = 16;
        public int Rows = 12;
        public int StartLength = 3;
        public int FoodGrowth = 1;
        public int FoodToDescend = 5;
        public double HazardChance = 0.03;
        public double WallDensity = 0.08;
        public int TurnLimit = 0;
        public string DefaultLanguage = "zh";
        public CombatConfig Combat = new CombatConfig();

        public static GameConfig FromJson(JsonObject root)
        {
            var o = root?.GetObject("board") ?? root ?? new JsonObject();
            return new GameConfig
            {
                Columns = o.GetInt("columns", 16),
                Rows = o.GetInt("rows", 12),
                StartLength = o.GetInt("startLength", 3),
                FoodGrowth = o.GetInt("foodGrowth", 1),
                FoodToDescend = o.GetInt("foodToDescend", 5),
                HazardChance = o.GetDouble("hazardChance", 0.03),
                WallDensity = o.GetDouble("wallDensity", 0.08),
                TurnLimit = o.GetInt("turnLimit", 0),
                DefaultLanguage = root?.GetString("locale", "zh") ?? "zh",
                Combat = CombatConfig.FromJson(root?.GetObject("combat"))
            };
        }

        public JsonObject ToJson()
        {
            return new JsonObject
            {
          
... [truncated 1594 chars]
```
</details>

## 助手 · 2026-12-06 00:12:05

<details><summary>工具调用：pwsh</summary>

```json
{"command": "cd \"E:\\Unity\\Project01\\Roge\\Rougelike\"\n& .\\tools\\run-game.ps1 --check 2>&1 | Select-Object -Last 8\nWrite-Output \"CHECK_EXIT=$LASTEXITCODE\"", "description": "Re-run check with warm build cache", "timeoutMs": 180000}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
progression: format OK (catalog not wired yet)
TUNING OK (7 tables, 14 rows)
[stderr]
dotnet.exe : MSBuild 服务器不可用: 在超时时间内无法连接到服务器；服务器可能启动失败。回退到进程内生成。
所在位置 E:\Unity\Project01\Roge\Rougelike\tools\run-game.ps1:67 字符: 5
+     & dotnet build $cliProj -v q --nologo | Out-Null
+     ~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    + CategoryInfo          : NotSpecified: (MSBuild 服务器不可用:...能启动失败。回退到进程内生成。:String) [], RemoteException
    + FullyQualifiedErrorId : NativeCommandError
 
[exit code: 1]
```
</details>

## 助手 · 2026-12-06 00:12:20

读完了。这是一个**已完成 45 个迭代、可跑可自检的 Unity 回合制肉鸽贪吃蛇**，工程规范程度远高于代码量。下面是总结。

---

## 一、仓库盘点

`E:\Unity\Project01` 本身不是 Unity 工程，而是一个"项目容器"：

| 路径 | 内容 |
|---|---|
| [Roge/Rougelike/](Roge/Rougelike/) | **真正的工程**（Unity 6.3 / 6000.3.30f1，URP 2D，Windows PC） |
| [Asset/贪吃蛇/](Asset/贪吃蛇/) | 最早期 pygame 原型：`snake.py` + 全部美术素材 |
| [游戏设计补充稿.docx](游戏设计补充稿.docx) | 策划稿（含"草案 vs 当前实现"差异表，逐条标【已实现】/【设计目标】/【待拍板】） |
| [给AI的搭建说明.md](给AI的搭建说明.md) | 最初的"七块砖"任务书（工程规范即来源于此） |
| [unity.ps1](unity.ps1) | Unity Pipeline HTTP 助手（`editor status`、`asset find`…），指向 Rougelike 工程 |

体量：`Assets/` + `Packages/` 共 **67 个 C# 文件 / 约 7,185 行**（Model 44、Screens 16、Editor 4、Game 3），另加 `tools/ModelHarness` 的一个完整测试控制台。

## 二、游戏是什么

一句话（摘自 [AGENTS.md](Roge/Rougelike/AGENTS.md)）：**俯视 2D 回合制肉鸽贪吃蛇**——蛇在网格迷宫里每回合走一格，吃东西变长，撞墙/撞自己即死。

核心机制已经落地：
- **玩家是一条蛇**：蛇头 + 若干身体节，每节独立血量/朝向/装备槽，允许重叠，节死掉落装备并补位，每回合回血 0.5
- **回合五阶段**（2026-12-05 统一）：开始（行动点重置）→ 玩家（移动/撞击/拾取）→ 怪物（决策/蓄力/出手）→ 环境（敌弹推进）→ 结算
- **敌人**：BFS 寻路、一回合蓄力预警（头顶箭头）、近战 2 回合/远程 1 回合后摇、小怪半速移动、数据驱动的简易行为树（7 节点）
- **武器**：近战撞击 + 远程在玩家阶段结束自动开火；三种弹型（projectile/laser/chain）、三种发射方式（burst/spread/radial）、穿透、冷却
- **关卡**：章节 A→B 共 10 张手写 15×9 地图，A5/B5 为 2×2 Boss；清层后最远处生成传送门
- **成长**：局内金币 + 商店（只卖回血）+ 局外 5 项升级 + 武器解锁，存档 v3（含迁移）

## 三、工程骨架（这部分是亮点）

| 约定 | 落地方式 |
|---|---|
| 逻辑/画面分家 | `Assets/Model/` 的 asmdef 设 `noEngineReferences:true`，**引用 UnityEngine 直接编译失败**；同一批 `.cs` 被 `ModelHarness.csproj` 链接，所以 `--check`/`--simulate` 不启 Unity、秒级跑真实代码 |
| 内容全是数据 | `Content/data/*.json` + `Content/data/tuning/*.csv`（7 张宽表，Excel 可直接编辑，`tuning.ps1 -Apply/-Verify` 双向同步）、`Content/i18n/ui.csv` 88 个 key 中英齐全、`Content/keys.json` 资源登记 |
| 自带体检 | `tools/run-game.ps1` 单入口：`--check` / `--selftest` / `--simulate` / `--play` / `--shot`，另有 `test-checks.cmd` 做"故意改坏→断言报错"的反向验证 |
| 接口代替鼠标 | 只监听 `127.0.0.1:8787` 的 HTTP 调试服务（`/state` `/action` `/shot` `/quit` `/pid`），发行构建用 `#if` 整段剔除 |
| 共享层 | `Packages/com.rougelike.core` 本地 UPM 包：存档、i18n、音频、对话、成就/云存档、平台接口、调试服务 |

## 四、我实测的状态（不是文档抄来的）

```
--check     → TUNING OK (7 tables, 14 rows) / check: 88 ui keys, languages: zh, en / CHECK OK
--selftest  → SELFTEST PASSED 116
--simulate --runs 200 → avg levels 7.00/10, avg kills 13, avg turns 133, deaths 200/200
git         → 60 commits，HEAD 27fcda2 与 origin/main 一致（已全部推送）
```

![](Roge/Rougelike/out/combat-ui.png)

## 五、需要注意的问题

1. **工作区有未提交的半成品**：19 个文件已改 + 1 个新文件 [HpText.cs](Roge/Rougelike/Assets/Screens/HpText.cs)，内容是把 HP 从 `int` 改成 `float`（为 0.5 回血），并新增 2 条检查（`character.max-hp-fractional`、`character.max-hp-percent-additive`）——这解释了为什么自检是 116 而不是 AGENTS 里记的 114。当前代码能编译、全绿，但还没提交。
2. **`run-game.ps1 --check` 在本机会假失败**：可稳定复现——`dotnet build` 的 MSBuild 服务器连接失败告警走 stderr，被脚本的 `$ErrorActionPreference='Stop'` 当成终止错误，在第 67 行中断，`--check` 根本没跑到。加 `--no-build`（先手动构建）就正常。建议在脚本里给那行加 `2>&1` 或设 `DOTNET_CLI_USE_MSBUILD_SERVER=0`。
3. **文档有一处过时**：[architecture.md](Roge/Rougelike/Documents/engineering/architecture.md) 还在写 `Shared/GameCore/`、`HudView.cs`、`actors.json`、`tuning.json`、`DebugServer.cs`、`probe.cmd`、`package-win.ps1`——这些在重构中都改名/删除了（现在是 `Packages/com.rougelike.core`、`CombatHud.cs`、`units.json`、`GameDebugSurface.cs`）。
4. **数值一致性小疑点**：`game.json` 的 `board.columns/rows` 是 16×12，但 10 张地图实际是 15×9；从代码看 `board.*` 现在只剩校验和 `SkirmishLevel` 在用，容易误导后来者。
5. **玩法缺口**（[验收摘要.md](Roge/Rougelike/Documents/engineering/验收摘要.md) 自己列的）：装备/道具系统只做了"武器"一类、商店只卖回血、局外界面只读、精英/Boss 差异未做、`laser/chain` 字段未接、无尽模式与结局流程未做、无音效/无 Steam。
6. **自动玩家必死在 7/10 关**（200 局全部死亡），说明当前数值下通关不可达，属于占位数值待调。

## 六、下一步建议

按依赖顺序：① 提交当前 float HP 改动并补 AGENTS 第 46 砖 → ② 修 `run-game.ps1` 的构建中断（否则"体检入口"本身不可信）→ ③ 刷 architecture.md → ④ 装备/道具系统（GDD 里战斗深度的大头）→ ⑤ spread/radial 与 laser/chain 接线 → ⑥ 结局与结算界面。

另外注意 [AGENTS.md 第 13 条硬约定](Roge/Rougelike/AGENTS.md#L37)：**后续代码改动必须由子 agent 执行，主 agent 只做拆任务、写验收标准、审 diff、跑验证**——如果你要我继续改这个工程，我会按这个分工来。

## 用户 · 2026-12-06 00:14:13

不对agent，md中撞墙

## 助手 · 2026-12-06 00:14:16

你说得对，我该核对而不是照抄那句"撞墙即死"。让我查文档和代码里撞墙的真实行为。

## 用户 · 2026-12-06 00:15:16

不对agent，md中撞墙/撞自己即死描述有误，无论撞墙还是撞自己 dou bu hui si

## 助手 · 2026-12-06 00:15:20

<details><summary>工具调用：grep</summary>

```json
{"path": "E:\\Unity\\Project01\\Roge\\Rougelike", "pattern": "撞墙|撞自己|即死|撞到墙", "include": "*.md"}
```
</details>

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\nGet-Content \"$root\\Assets\\Model\\Levels\\PlayerPhase.cs\"", "description": "Read player phase movement and wall handling"}
```
</details>

<details><summary>工具结果：grep</summary>

```text
Found 13 matches

Roge\Rougelike\AGENTS.md
Line 3: 一句话：一款俯视角 2D 回合制肉鸽贪吃蛇——蛇在网格迷宫里每回合走一格，吃东西变长，撞墙/撞自己即死，每局地图与道具随机生成，一局一局往深里爬。
Line 213: | 13 | 武器与子弹：武器表、冷却、侧向发射、穿透、撞墙（6 条检查，自检 35 条） | 完成 |

Roge\Rougelike\Documents\engineering\verification.md
Line 349: - 子弹轨迹改成向量步进（0.25 格采样），支持任意角度；撞墙即停。
Line 389: - 按确认：**玩家子弹每回合推进 10 格**（`weapons.json` 的 `playerCellsPerTurn`），不再即时结算；本回合发射的子弹当回合飞 10 格，跨回合继续飞，撞墙/超射程消失，穿透计数照旧。

Roge\Rougelike\Documents\engineering\验收摘要.md
Line 34: | 武器 | 武器表（`weapons.json`），近战撞击、远程回合末自动发射、从蛇头两侧出弹、冷却、射程、穿透、撞墙消失 |
Line 69: 1. **玩家子弹改为 10 格/回合**（`weapons.json` 的 `playerCellsPerTurn`），不再即时结算；本回合飞 10 格、跨回合继续，撞墙/超射程消失。

Roge\Rougelike\Documents\gdd\combat-bullets.md
Line 216: 4. **子弹撞墙怎么办？** 推荐：消失（`bounce` 以后再说）。
Line 252: 2. 敌人子弹「每回合移动一格」——已定：**跨回合持久存在**，每回合走一格，直到撞墙或命中玩家。
Line 275: 3. **子弹是否打自己人 / 撞墙**（2.9-3、2.9-4）。

Roge\Rougelike\Documents\gdd\concept.md
Line 49: | 2026-12-03 | 敌人子弹：**每回合移动 1 格**，持续到撞墙或命中玩家（**不落地**）。 | 敌人子弹是跨回合持久存在的实体。 |

Roge\Rougelike\Documents\gdd\open-questions.md
Line 27: | 16 | 撞墙/友军 | 撞墙消失、不伤同阵营 | 同上 |

Roge\Rougelike\Documents\gdd\requirements-summary.md
Line 74: | 4.7 | **敌人子弹每回合移动 1 格**，跨回合持久存在，直到撞墙或命中 |
Line 75: | 4.8 | 子弹**撞墙消失**；**不伤同阵营** |
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
using System;
using System.Collections.Generic;
using Rougelike.Model.Ai;

namespace Rougelike.Model
{
    public sealed partial class TurnEngine
    {
        /// <summary>
        /// 鐜╁闃舵锛氭墽琛屾湰鍥炲悎鐨勭Щ鍔?鎾炲嚮/鎷惧彇锛屾墸琛屽姩鐐瑰苟璁板綍绉诲姩浜嬩欢锛?        /// 琛屽姩鐐硅€楀敖鏃剁珛鍒昏姝﹀櫒鑷姩寮€鐏€佹帹杩涚帺瀹跺瓙寮广€傝繑鍥炴湰闃舵缁撴灉锛?        /// 鐢?Move 鎹鍐冲畾鏄惁缁х画璺戞€墿/鐜/缁撶畻闃舵銆?        /// </summary>
        private PlayerPhaseResult RunPlayerPhase(Direction direction)
        {
            var from = _run.Player.Position;
            var action = TryPlayerAction(direction);
            if (action.Moved || action.Attacked) _run.ConsumeAction();
            // 鐜╁绉诲姩鏀惧湪鐜╁鍔ㄤ綔涔嬪悗璁板綍锛屼簨浠堕『搴忎粛鏄€滃厛鍙戠敓鍏堣褰曗€濄€?            if (action.Moved) Emit(CombatEvent.Move(_run.Player.Id, from, _run.Player.Position));

            // 琛屽姩鐐圭敤灏芥墠缁撶畻锛氶钑夊洖鍚堥噷绗竴姝ヤ笉缁撶畻锛岀浜屾鎵嶇粨绠椼€?            var resolved = (action.Moved || action.Attacked) && _run.ActionsLeft <= 0;
            var shotsFired = 0;
            if (resolved)
            {
                shotsFired = FirePlayerWeapon();
                AdvancePlayerBullets();
            }
            return new PlayerPhaseResult(action.Moved, action.Attacked, action.Killed, action.Damage,
                shotsFired, resolved);
        }

        /// <summary>绛夊緟锛堣烦杩囩帺瀹堕樁娈碉級锛氳褰?Wait銆佹竻绌哄墿浣欒鍔ㄧ偣锛屽啀璁╂鍣ㄥ紑鐏苟鎺ㄨ繘鐜╁瀛愬脊銆?/summary>
        private PlayerPhaseResult RunPlayerPhase()
        {
            Emit(CombatEvent.Wait(_run.Player.Id));
            while (_run.ActionsLeft > 0) _run.ConsumeAction();
            var shotsFired = FirePlayerWeapon();
            AdvancePlayerBullets();
            return new PlayerPhaseResult(false, false, false, 0, shotsFired, true);
        }

        /// <summary>鐜╁鐨勭Щ鍔?/ 鎾炲嚮 / 鎷惧彇锛涜繑鍥炴湰鍥炲悎鐜╁鍔ㄤ綔鐨勭粨鏋溿€?/summa
... [truncated 3881 chars]
```
</details>

## 助手 · 2026-12-06 00:15:26

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\nWrite-Output \"=== TurnEngine: Move / wall handling ===\"\nSelect-String -Path \"$root\\Assets\\Model\\Levels\\TurnEngine.cs\" -Pattern \"Move|Result|IsWall|ActionsLeft\" -Context 2,2 | Select-Object -First 60 | ForEach-Object { $_.ToString() }", "description": "Inspect TurnEngine move flow"}
```
</details>

<details><summary>工具调用：grep</summary>

```json
{"include": "*.md", "path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Documents", "pattern": "墙"}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
=== TurnEngine: Move / wall handling ===
  E:\Unity\Project01\Roge\Rougelike\Assets\Model\Levels\TurnEngine.cs:5:namespace Rougelike.Model
  E:\Unity\Project01\Roge\Rougelike\Assets\Model\Levels\TurnEngine.cs:6:{
> E:\Unity\Project01\Roge\Rougelike\Assets\Model\Levels\TurnEngine.cs:7:    public readonly struct CombatTurnResult
  E:\Unity\Project01\Roge\Rougelike\Assets\Model\Levels\TurnEngine.cs:8:    {
> E:\Unity\Project01\Roge\Rougelike\Assets\Model\Levels\TurnEngine.cs:9:        public readonly bool Moved;
  E:\Unity\Project01\Roge\Rougelike\Assets\Model\Levels\TurnEngine.cs:10:        public readonly bool Attacked;
  E:\Unity\Project01\Roge\Rougelike\Assets\Model\Levels\TurnEngine.cs:11:        public readonly bool EnemyKilled;
  E:\Unity\Project01\Roge\Rougelike\Assets\Model\Levels\TurnEngine.cs:19:        public readonly IReadOnlyList<CombatEvent> Events;
  E:\Unity\Project01\Roge\Rougelike\Assets\Model\Levels\TurnEngine.cs:20:
> E:\Unity\Project01\Roge\Rougelike\Assets\Model\Levels\TurnEngine.cs:21:        public CombatTurnResult(bool moved, bool attacked, bool enemyKilled, int damageToEnemy,
  E:\Unity\Project01\Roge\Rougelike\Assets\Model\Levels\TurnEngine.cs:22:            int damageToPlayer, int turn, RunStatus status, int shotsFired = 0,
  E:\Unity\Project01\Roge\Rougelike\Assets\Model\Levels\TurnEngine.cs:23:            IReadOnlyList<CombatEvent> events = null)
  E:\Unity\Project01\Roge\Rougelike\Assets\Model\Levels\TurnEngine.cs:24:        {
> E:\Unity\Project01\Roge\Rougelike\Assets\Model\Levels\TurnEngine.cs:25:            Moved = moved;
  E:\Unity\Project01\Roge\Rougelike\Assets\Model\Levels\TurnEngine.cs:26:            Attacked = attacked;
  E:\Unity\Project01\Roge\Rougelike\Assets\Model\Levels\TurnEngine.cs:27:            EnemyKilled =
... [truncated 7100 chars]
```
</details>

<details><summary>工具结果：grep</summary>

```text
Found 34 matches

Roge\Rougelike\Documents\gdd\requirements-summary.md
Line 74: | 4.7 | **敌人子弹每回合移动 1 格**，跨回合持久存在，直到撞墙或命中 |
Line 75: | 4.8 | 子弹**撞墙消失**；**不伤同阵营** |
Line 106: | 6.10 | 关卡设计约束：大 boss 所在区域要有 ≥ 其占地的通道（否则可能绕不过凹形墙） |

Roge\Rougelike\Documents\engineering\验收摘要.md
Line 34: | 武器 | 武器表（`weapons.json`），近战撞击、远程回合末自动发射、从蛇头两侧出弹、冷却、射程、穿透、撞墙消失 |
Line 40: | 界面 | 战斗画面（墙/地板/头/身体/敌人/敌弹）、HUD（关卡/HP/回合/武器/意图）、商店与局外覆盖层 |
Line 69: 1. **玩家子弹改为 10 格/回合**（`weapons.json` 的 `playerCellsPerTurn`），不再即时结算；本回合飞 10 格、跨回合继续，撞墙/超射程消失。
Line 80: - 美术：`Content/art/`（四向蛇头、身体、背景、苹果、香蕉），运行时按 `keys.json` 加载；墙/敌人仍是色块。

Roge\Rougelike\Documents\gdd\open-questions.md
Line 27: | 16 | 撞墙/友军 | 撞墙消失、不伤同阵营 | 同上 |

Roge\Rougelike\Documents\engineering\verification.md
Line 90: 截图里能看到 HUD（`�?1 �? 回合 0  食物 0/5  进行中`）、蛇（三格，头更亮）、红色食物、紫色陷阱、灰色墙�?
Line 144: 四条战斗检查对应 GDD 的固定规则：玩家阶段先于环境阶段、敌人不穿墙、朝敌人按方向是攻击且不移动、死亡只结算一次。`combat.level-deterministic` 锁住「同种子同关卡」。
Line 159: - `combat.enemy-detours-around-wall` 用「墙列只留一个缺口」的迷宫验证敌人真的绕路；旧的贪心走位会停在墙前不动，这条会失败。
Line 164: 反验：把 `TurnEngine` 里的 `Pathfinder.NextStep` 换回旧的贪心 `ChooseStep`，`combat.enemy-detours-around-wall` 立刻失败（敌人停在墙前）。
Line 232: 反验：把 A3 的玩家出生点改成墙格，`--check` 与 `levels.load-ten-unique` 都会报 `A3: player spawn (2,4) is not floor`（本次真踩到了，已修正地图）。
Line 260: - `Assets/Screens/CombatView.cs`：墙/地板 + 玩家头/身体节/敌人/敌弹的块状渲染，读 `RunState`。
Line 349: - 子弹轨迹改成向量步进（0.25 格采样），支持任意角度；撞墙即停。
Line 389: - 按确认：**玩家子弹每回合推进 10 格**（`weapons.json` 的 `playerCellsPerTurn`），不再即时结算；本回合发射的子弹当回合飞 10 格，跨回合继续飞，撞墙/超射程消失，穿透计数照旧。
Line 402: - 墙、敌人、敌弹保持原来的色块。
Line 488: - 敌人移动改为「目标点整块足迹可放才移动」（`CanPlaceEnemy`），不会挤进墙/玩家/其他敌人；
Line 587: - `BoardRenderer.cs`（背景 + 墙/地板）
Line 779:   - `Rebuild(board, head, segmentHp, bodyLength, segmentEquipment)`：沿用原布局，把第 i 节放在蛇头左侧第 i+1 格；目标格越界或为墙时回退到上一有效格（模型允许身体节重叠），保证每一节都在地板上；HP 用本关 `S
... [truncated 1602 chars]
```
</details>

## 助手 · 2026-12-06 00:15:29

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Assets\\Model\\Levels\\TurnEngine.cs", "offset": 92, "limit": 40}
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Assets\Model\Levels\TurnEngine.cs</path>
<type>file</type>
<content>
92:                || (_run.Status == RunStatus.Cleared && !_run.PortalEntered);
93: 
94:         /// <summary>
95:         /// 移动 / 撞击 / 拾取。动作成立且行动点耗尽时，依次跑怪物、环境与结算阶段；
96:         /// 行动点还有剩余（香蕉）或动作没成立（撞墙）时，只做死亡/清层/传送门收尾，
97:         /// 不推进回合。
98:         /// </summary>
99:         public CombatTurnResult Move(Direction direction)
100:         {
101:             BeginEvents();
102:             if (!CanAct() || _run.ActionsLeft <= 0)
103:                 return Snapshot(false, false, false, 0, 0, 0);
104: 
105:             var aliveBefore = CountAlive();
106:             var player = RunPlayerPhase(direction);
107:             // 行动点没用完（香蕉回合的第一步）或动作没成立（撞墙）：不推进回合，
108:             // 但仍要走一遍死亡/清层/传送门收尾，与拆分前一致。
109:             if (!player.Resolved)
110:             {
111:                 ApplyOutcome();
112:                 return Snapshot(player.Moved, player.Attacked, player.Killed, player.Damage, 0, 0);
113:             }
114: 
115:             var damageToPlayer = RunMonsterPhase();
116:             damageToPlayer += RunEnvironmentPhase();
117:             return RunSettlementPhase(player.Moved, player.Attacked, player.Killed, player.Damage,
118:                 damageToPlayer, player.ShotsFired, aliveBefore);
119:         }
120: 
121:         /// <summary>
122:         /// 跳过玩家阶段：本回合不移动、不攻击，一次清空剩余行动点，
123:         /// 然后照常走怪物/环境/结算阶段（武器开火、敌人行动、回合 +1、行动点回满）。
124:         /// 不能行动时返回空快照，不推进回合。
125:         /// </summary>
126:         public CombatTurnResult Wait()
127:         {
128:             BeginEvents();
129:             if (!CanAct() || _run.ActionsLeft <= 0)
130:                 return Snapshot(false, false, false, 0, 0, 0);
131: 

(Showing lines 92-131 
... [truncated 47 chars]
```
</details>

## 助手 · 2026-12-06 00:15:38

<details><summary>工具调用：grep</summary>

```json
{"path": "E:\\Unity\\Project01\\Roge\\Rougelike\\tools\\ModelHarness\\Tests", "pattern": "wall|Wall"}
```
</details>

<details><summary>工具结果：grep</summary>

```text
Found 31 matches

Roge\Rougelike\tools\ModelHarness\Tests\SessionTests.cs
Line 110:                 var walled = new LevelDef
Line 119:                 var run = LevelBuilder.Create(walled, content.Config, content.Weapons, 1, carry.Hp,
Line 121:                 if (run.Player.Body.Count != 5) return $"walled body count {run.Player.Body.Count}, expected 5";
Line 124:                         return $"walled segment at {segment.Position} is not floor";
Line 129:                     return $"walled segment 0 equipment '{slots[0].EquipmentId}', expected eq_spikes";
Line 131:                     return $"walled segment 1 equipment '{slots[1].EquipmentId}', expected null";
Line 133:                     return $"walled segment 2 equipment '{slots[2].EquipmentId}', expected eq_plate";
Line 135:                     return $"walled segment 3 equipment '{slots[3].EquipmentId}', expected null";
Line 138:                 var legacy = LevelBuilder.Create(walled, content.Config, content.Weapons, 1);

Roge\Rougelike\tools\ModelHarness\Tests\LevelTests.cs
Line 61:                 if (!run.Board.IsWall(new Cell(4, 2))) return "authored wall missing";
Line 310:                 if (!run.Board.IsOpen(portal)) return "portal is inside a wall";

Roge\Rougelike\tools\ModelHarness\Tests\CharacterTests.cs
Line 226:                 WallDensity = baseConfig.WallDensity,
Line 262:                 && Math.Abs(left.WallDensity - right.WallDensity) < 1e-9

Roge\Rougelike\tools\ModelHarness\Tests\RulesTests.cs
Line 31:                 if (y != 5) board.SetWall(new Cell(4, y), true);
Line 37:             Check("pathfinder.detours-around-wall", () =>
Line 49:                 board.SetWall(new Cell(0, 3), true);
Line 50:                 board.SetWall(new Cell(1, 2), true);
Line 51:                 board.Se
... [truncated 1044 chars]
```
</details>

## 助手 · 2026-12-06 00:15:48

代码核对完了，你说得对——错的是 AGENTS.md 那句"一句话"，代码本身是对的：

**撞墙**：[PlayerPhase.cs:65](Roge/Rougelike/Assets/Model/Levels/PlayerPhase.cs#L65) `if (_run.Board.IsWall(target)) return (false, false, false, 0);` → 不移动、不攻击、`ConsumeAction()` 不执行；[TurnEngine.cs:109](Roge/Rougelike/Assets/Model/Levels/TurnEngine.cs#L109) 里 `!player.Resolved` 直接收尾，**不推进回合**。也就是"原地不动，什么都不扣"。

**撞自己**：设计上身体节**允许重叠**（[concept.md:40](Roge/Rougelike/Documents/gdd/concept.md#L40)"头可以走回自己的身体"），`MoveTo` 也不对身体格做碰撞判定 → **不可能死**。

我把这两处文档改正。

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Documents\\gdd\\concept.md", "offset": 70, "limit": 10}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Documents\\gdd\\concept.md", "offset": 134, "limit": 13}
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Documents\gdd\concept.md</path>
<type>file</type>
<content>
70: | 2026-12-03 | 可以绕过敌人直奔出口；但怪物数值随关卡成长，这条路的**容错率极低**；**boss 关没有初始出口**。 | 「到出口」判定保留；逃跑路线靠数值压力平衡，不额外惩罚。boss 图必须清空才出出口（已实现）。 |
71: | 2026-12-03 | 每关地图**手工编辑、不重复**；现有 4 张地图只作测试用。 | 地图要一张一张产出；`levels.json` 不再循环复用同一批图（现在会循环，需要改）。 |
72: | 2026-12-03 | 敌人需要**简单寻路算法**（不能只会直线怼脸）。 | 已有 `Pathfinder`（4 向 BFS），敌人行动要改成走它。 |
73: | 2026-12-03 | 移动力语义：**每回合可行动次数**。 | 移动、撞击各消耗 1 次；与现有实现一致，正式确认。 |
74: | 2026-12-03 | 数值要**配表**：单位基础数据（含 2D 美术预览、血量、攻击、防御、移动力、初始身体长度、初始攻击范围等）进表；boss 数据（占地面积、血量、攻击等）也进表。 | 见 `gdd-tables.md`；`--check` 要能验证表的完整性。 |
75: | 2026-12-03 | 关卡过程中要**统计**：击杀怪物数、击杀精英数、击杀 boss 数、获得道具数、通关时间、获得局外金币、获得局内金币。精英怪 = 普通怪的数值强化版 + 2D 素材提示。 | 需要一个 `RunStats` 结构随关卡累积；结算界面只读它，分数规则以后再说。 |
76: | 2026-12-05 | 回合流程统一为**五阶段**：开始 → 玩家 → 怪物 → 环境 → 结算与回合结束；行动点重置属于开始阶段。 | Model 按五阶段推进；旧的「两段式」「三阶段蓄力（E0/E1/E2）」「500 格/秒」「出手后立刻续蓄力」全部作废，细则见下。 |
77: 
78: ### 回合五阶段（2026-12-05 统一口径）
79: 

(Showing lines 70-79 of 146. Use offset=80 to continue.)
</content>
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Documents\gdd\concept.md</path>
<type>file</type>
<content>
134: > 旧占位模型「下探一层掉一次血」是骨架阶段的临时假数据，**已被本次设计取代**。M1 会把 `RunRules.Descend` 换成格子地图 + 五阶段回合（旧稿的「两段式」已作废），`tuning.json` / `floors.json` / `hazards.json` 一并重做。
135: 
136: ## 已作废
137: 
138: - ~~2026-12-03：玩家输入只有移动，攻击与防御全部自动结算~~ —— 作废于 2026-12-03。细化为：移动方向上**有敌人时视为攻击**（消耗行动、不移动），其余攻击仍由武器每回合自动结算。原句的「没有攻击按钮」这层意思保留。
139: - ~~2026-12-03：玩家回合结束时武器自动朝最近敌人开火~~ —— 作废于 2026-12-03。实测表现为「往反方向走也在打人」，规则上说不通；改为**只有朝敌人按方向才攻击**（近战），远程改为**玩家阶段结束、怪物阶段之前**自动发射。
140: - ~~2026-12-03：身体节死亡时「装备丢失」（永久消失）~~ —— 作废于 2026-12-03。改为**掉在地上、可拾取**。
141: - ~~2026-12-03：一格内重复身体挨打时「全部同时扣血」~~ —— 作废于 2026-12-03。改为按伤害类型区分：**范围伤害全扣，单发子弹只打最上面一截**。
142: - ~~2026-12-03：两回合预警（E0 起手 → E1 继续蓄力 → E2 出手；怪物攻击前等两回合）~~ —— 废于 2026-12-05。改为 **E0 起手 → E1 出手，没有 E2**；移动进范围当回合不蓄力，出手后进入后摇。
143: - ~~2026-12-03：回合结构「玩家阶段 → 环境阶段」两段式~~ —— 废于 2026-12-05。改为五阶段：开始 → 玩家 → 怪物 → 环境 → 结算与回合结束。
144: - ~~2026-12-03：玩家子弹按真实速度飞（约 500 格/秒）~~ —— 废于 2026-12-05。改为**玩家子弹 10 格/回合**，敌方子弹 1 格/回合；不再有实时飞行阶段。
145: - ~~2026-12-03：砍掉无尽模式，专注 20 关~~ —— 作废于 2026-12-03。**保留无尽**：打完 H 出结局后仍可继续。
146: - 推翻某条时用删除线划掉，写作废日期，保留原文。

(End of file - total 146 lines)
</content>
```
</details>

## 助手 · 2026-12-06 00:15:51

<details><summary>工具调用：edit</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\AGENTS.md", "old_string": "一句话：一款俯视角 2D 回合制肉鸽贪吃蛇——蛇在网格迷宫里每回合走一格，吃东西变长，撞墙/撞自己即死，每局地图与道具随机生成，一局一局往深里爬。", "new_string": "一句话：一款俯视角 2D 回合制肉鸽贪吃蛇——蛇在网格迷宫里按行动点走格，捡道具回血/加行动/长身体；撞墙只是原地不动（不扣行动点、不推进回合），蛇头与身体节允许重叠、撞自己不会死；每局地图与道具随机生成，一局一局往深里爬。"}
```
</details>

<details><summary>工具调用：edit</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\AGENTS.md", "old_string": "- 2026-12-05 回合流程统一为**五阶段**：开始 → 玩家 → 怪物 → 环境 → 结算与回合结束（见上表）。", "new_string": "- 2026-12-05 回合流程统一为**五阶段**：开始 → 玩家 → 怪物 → 环境 → 结算与回合结束（见上表）。\n- 2026-12-06 移动与碰撞：**撞墙 = 原地不动**（不扣行动点、不推进回合，见 `TurnEngine.TryPlayerAction`）；**蛇头与身体节允许重叠**，撞自己不会死。原「撞墙/撞自己即死」是贪吃蛇原型遗留写法，已作废。"}
```
</details>

<details><summary>工具结果：edit</summary>

```text
The file E:\Unity\Project01\Roge\Rougelike\AGENTS.md has been updated successfully.
```
</details>

<details><summary>工具结果：edit</summary>

```text
The file E:\Unity\Project01\Roge\Rougelike\AGENTS.md has been updated successfully.
```
</details>

## 用户 · 2026-12-06 00:15:51

<system-reminder>
Updated instructions from: Roge\Rougelike\AGENTS.md

This file changed after it was loaded. Use the following content instead of the previously loaded instructions from this file.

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
6. **测试不打扰人**：测试模式的默认行为是静音、不显示窗口、不抢焦点、使用隔离的测试存档目录（`Temp/TestSaves/`），绝不读写玩家的真实存档。这些是程序默认值，不靠每次加参数。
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
| `characters.csv` | `id,nameKey,descKey,icon,hp,attack,defense,move,bodyLength,segmentHp,startingWeapon` |
| `units.csv` | `id,nameKey,descKey,icon,hp,attack,weapon,size,moveSpeed,recovery,behavior` |
| `weapons.csv` | `id,nameKey,descKey,icon,kind,damage,cooldown,range,firePattern,bulletCount,bulletType,pierce,playerCellsPerTurn` |
| `items.csv` | `id,nameKey,descKey,icon,kind,amount,durationTurns` |
| `equipment.csv` | `id,nameKey,descKey,icon,attack,defense` |
| `global.csv` | `id,enemyHp,enemyAttack,enemyDefense,enemyMove,enemyGold,enemyChargeTurns,bossHp,bossAttack,regenPerTurn`（单行 `default`） |
| `progression.csv` | `id,type,nameKey,descKey,icon,cost,currency`（图鉴占位） |

`characters.csv` 当前只有一行 `default`，写 `game.json` 的 `combat.player*` / `bodyLength` / `segmentHp` 与 `character` 元数据；`global.csv` 写 `combat` 的 `enemy*` / `boss*` / `regenPerTurn`。`progression.csv` 由 `progression.json` 的 `unlockPrices` + `weapons.json` 推导，**暂不写回运行时**：`-Apply` 明确跳过，`progression.json` 保持原样。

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
- `weapons.json`：`speed`（子弹表现速度）、`spreadAngle`、`radialStartAngle`、`radialArc`、`chainCount`、`chainRadius`。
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
| 5 结算与回合结束 | 回合引擎 | 死亡/清层/传送门/金币 → 武器冷却 -1 → 身体回血 → 回合 +1 → 下一回合开始 | 下一回合的「开始阶段」再做行动点重置 |

配套细则（完整版见 `Documents/gdd/concept.md`「回合五阶段」与 `combat-bullets.md` §1–§3）：

- 敌人蓄力 1 个环境阶段：E0 起手 → E1 出手，**没有 E2**；预警箭头贴头顶/方格中。
- 敌人移动进范围当回合不蓄力，下一回合站定才蓄力；出手后进入后摇，不再「立刻续蓄力」。
- 后摇：近战 2、远程 1、Boss 3 个环境阶段；期间不移动、不蓄力、清空预警、可被打。
- 小怪移速 0.5 格/回合（每两回合 1 格），Boss 1 格/回合。
- 玩家子弹 10 格/回合，敌方子弹 1 格/回合；玩家武器在玩家阶段结束、怪物阶段之前自动开火。
- 战斗事件（`Attack` / `Hit` / `Death` / `ShotFired`）驱动表现层，Model 不感知动画时长。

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

存档：死亡时把 `bestScore / bestLevel / runs / deaths / lastSeed` 写进 `profile` 槽位（`GameBootstrap.RecordRunEnd`）；测试模式落在 `Temp/TestSaves/`，不会碰玩家存档。

`--check` / `--simulate` / `--play` 走 `dotnet` 控制台（秒级，不需要 Unity）；`--shot` 走 Unity batchmode 离屏渲染。

## 调试接口（只在编辑器与调试构建里编译）

游戏启动后在 `127.0.0.1:8787`（占用则 8788…8836，可用环境变量 `PROJECT01_DEBUG_PORT` 指定）起一个只监听本机的 HTTP 服务，自动化只能通过它操作游戏：

| 方法 | 路径 | 用途 |
|---|---|---|
| GET | `/state` | 当前状态（回合、蛇、食物、陷阱、层数、种子、pid） |
| POST | `/action` | `{"action":"move","args":{"dir":"down"}}`，另有 `restart`、`next_level` |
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
| 37 | 七条玩法修复：索敌最近蛇身、蓄力续接、禁止重叠、小怪行为树、E 跳过回合、草莓增长、朝向旋转（自检 89 条） | 完成 |
| 38 | 敌人头顶方向预警 + 一回合蓄力节奏、跨关携带蛇身长度/装备、GDD 同步（自检 95 条） | 完成 |
| 39 | 跨关携带规则下沉 RunCarry（纯 Model），ModelHarness 只编译 Model；自检 96 条、反向用例 13 条 | 完成 |
| 40 | 文档统一：回合五阶段口径（concept / combat-bullets / requirements-summary / AGENTS / verification） | 完成 |
| 41 | 代码按五阶段拆分：RunStart/Player/Monster/Environment/Settlement（行为与模拟结果不变） | 完成 |
| 42 | 玩家初始武器改为近战 wp_sword（game.json 一行数据） | 完成 |
| 43 | 统一数值表 `tuning.csv` + `tuning.ps1` 双向同步/漂移检查（90 行；`--check` 先验表，已被 45 取代） | 完成 |
| 44 | 角色基础属性 + 优先级 `StatModifier` 管线（MetaBoosts 走最高优先级，自检 114 条） | 完成 |
| 45 | 七张宽表 `Content/data/tuning/*.csv`（角色/单位/武器/道具/装备/全局/图鉴）+ 双向同步 | 完成 |

</system-reminder>

## 助手 · 2026-12-06 00:15:55

<details><summary>工具调用：edit</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Documents\\gdd\\concept.md", "old_string": "| 2026-12-05 | 回合流程统一为**五阶段**：开始 → 玩家 → 怪物 → 环境 → 结算与回合结束；行动点重置属于开始阶段。 | Model 按五阶段推进；旧的「两段式」「三阶段蓄力（E0/E1/E2）」「500 格/秒」「出手后立刻续蓄力」全部作废，细则见下。 |", "new_string": "| 2026-12-05 | 回合流程统一为**五阶段**：开始 → 玩家 → 怪物 → 环境 → 结算与回合结束；行动点重置属于开始阶段。 | Model 按五阶段推进；旧的「两段式」「三阶段蓄力（E0/E1/E2）」「500 格/秒」「出手后立刻续蓄力」全部作废，细则见下。 |\n| 2026-12-06 | **撞墙与撞自己都不会死**：撞墙＝原地不动（**不扣行动点、不推进回合**）；蛇头可以走回自己身上（身体节允许重叠）。 | `TurnEngine.TryPlayerAction` 撞墙直接返回、不调 `ConsumeAction`；`Move()` 在 `!Resolved` 时只做死亡/清层/传送门收尾。~~「撞墙/撞自己即死」~~ 是贪吃蛇原型遗留写法，作废。 |"}
```
</details>

<details><summary>工具结果：edit</summary>

```text
The file E:\Unity\Project01\Roge\Rougelike\Documents\gdd\concept.md has been updated successfully.
```
</details>

## 助手 · 2026-12-06 00:15:57

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\nWrite-Output \"=== 全仓库 md 里是否还有「即死」 ===\"\nGet-ChildItem $root -Recurse -Filter *.md -File -ErrorAction SilentlyContinue | Where-Object { $_.FullName -notmatch '\\\\Library\\\\|\\\\obj\\\\|\\\\out\\\\' } |\n  Select-String -Pattern '即死' | ForEach-Object { \"{0}:{1}: {2}\" -f $_.Filename, $_.LineNumber, $_.Line.Trim() }\nWrite-Output \"=== AGENTS.md 大小（上限 20KB）===\"\n(Get-Item \"$root\\AGENTS.md\").Length\nWrite-Output \"=== AGENTS.md 第一句 ===\"\n(Get-Content \"$root\\AGENTS.md\" -TotalCount 3)[2]", "description": "Verify no stale death claim and doc size"}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
=== 全仓库 md 里是否还有「即死」 ===
AGENTS.md:178: - 2026-12-06 移动与碰撞：**撞墙 = 原地不动**（不扣行动点、不推进回合，见 `TurnEngine.TryPlayerAction`）；**蛇头与身体节允许重叠**，撞自己不会死。原「撞墙/撞自己即死」是贪吃蛇原型遗留写法，已作废。
concept.md:77: | 2026-12-06 | **撞墙与撞自己都不会死**：撞墙＝原地不动（**不扣行动点、不推进回合**）；蛇头可以走回自己身上（身体节允许重叠）。 | `TurnEngine.TryPlayerAction` 撞墙直接返回、不调 `ConsumeAction`；`Move()` 在 `!Resolved` 时只做死亡/清层/传送门收尾。~~「撞墙/撞自己即死」~~ 是贪吃蛇原型遗留写法，作废。 |
=== AGENTS.md 大小（上限 20KB）===
18794
=== AGENTS.md 第一句 ===
涓€鍙ヨ瘽锛氫竴娆句刊瑙嗚 2D 鍥炲悎鍒惰倝楦借椽鍚冭泧鈥斺€旇泧鍦ㄧ綉鏍艰糠瀹噷鎸夎鍔ㄧ偣璧版牸锛屾崱閬撳叿鍥炶/鍔犺鍔?闀胯韩浣擄紱鎾炲鍙槸鍘熷湴涓嶅姩锛堜笉鎵ｈ鍔ㄧ偣銆佷笉鎺ㄨ繘鍥炲悎锛夛紝铔囧ご涓庤韩浣撹妭鍏佽閲嶅彔銆佹挒鑷繁涓嶄細姝伙紱姣忓眬鍦板浘涓庨亾鍏烽殢鏈虹敓鎴愶紝涓€灞€涓€灞€寰€娣遍噷鐖€?
```
</details>

## 助手 · 2026-12-06 00:16:00

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\AGENTS.md", "limit": 4}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Documents\\gdd\\concept.md", "limit": 6, "offset": 75}
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\AGENTS.md</path>
<type>file</type>
<content>
1: # Rougelike（回合制肉鸽贪吃蛇）
2: 
3: 一句话：一款俯视角 2D 回合制肉鸽贪吃蛇——蛇在网格迷宫里按行动点走格，捡道具回血/加行动/长身体；撞墙只是原地不动（不扣行动点、不推进回合），蛇头与身体节允许重叠、撞自己不会死；每局地图与道具随机生成，一局一局往深里爬。
4: 

(Showing lines 1-4 of 246. Use offset=5 to continue.)
</content>
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Documents\gdd\concept.md</path>
<type>file</type>
<content>
75: | 2026-12-03 | 关卡过程中要**统计**：击杀怪物数、击杀精英数、击杀 boss 数、获得道具数、通关时间、获得局外金币、获得局内金币。精英怪 = 普通怪的数值强化版 + 2D 素材提示。 | 需要一个 `RunStats` 结构随关卡累积；结算界面只读它，分数规则以后再说。 |
76: | 2026-12-05 | 回合流程统一为**五阶段**：开始 → 玩家 → 怪物 → 环境 → 结算与回合结束；行动点重置属于开始阶段。 | Model 按五阶段推进；旧的「两段式」「三阶段蓄力（E0/E1/E2）」「500 格/秒」「出手后立刻续蓄力」全部作废，细则见下。 |
77: | 2026-12-06 | **撞墙与撞自己都不会死**：撞墙＝原地不动（**不扣行动点、不推进回合**）；蛇头可以走回自己身上（身体节允许重叠）。 | `TurnEngine.TryPlayerAction` 撞墙直接返回、不调 `ConsumeAction`；`Move()` 在 `!Resolved` 时只做死亡/清层/传送门收尾。~~「撞墙/撞自己即死」~~ 是贪吃蛇原型遗留写法，作废。 |
78: 
79: ### 回合五阶段（2026-12-05 统一口径）
80: 

(Showing lines 75-80 of 147. Use offset=81 to continue.)
</content>
```
</details>

## 助手 · 2026-12-06 00:16:07

改好了，两处文档都改正了：

**1. [AGENTS.md](Roge/Rougelike/AGENTS.md) 第一句**
> 一句话：一款俯视角 2D 回合制肉鸽贪吃蛇——蛇在网格迷宫里按行动点走格，捡道具回血/加行动/长身体；**撞墙只是原地不动（不扣行动点、不推进回合），蛇头与身体节允许重叠、撞自己不会死**；每局地图与道具随机生成，一局一局往深里爬。

同时在「拍板记录 → 已确认」补了一条 2026-12-06，明确记录"原「撞墙/撞自己即死」是贪吃蛇原型遗留写法，已作废"，防止以后又被抄回去。

**2. [concept.md](Roge/Rougelike/Documents/gdd/concept.md) 已确认表**
加了一行，把规则和对应代码位置写进去，旧写法用删除线标作废（`~~撞墙/撞自己即死~~`）。这样设计真相和工程说明书口径一致了——concept.md 原文只写了"允许重叠"，撞墙这条一直是空白。

**代码不用改，本来就是对的**，证据在上一条：`TryPlayerAction` 撞墙直接 `return (false,false,false,0)`，不调 `ConsumeAction`；`Move()` 里 `!player.Resolved` 只走死亡/清层/传送门收尾，不跑怪物/环境/结算，`Turn` 不变。撞自己同理——`MoveTo` 不判身体格。

**顺带一个缺口**：全仓库 `--selftest` 的 116 条里**没有一条**覆盖"撞墙不扣行动点/不推进回合"，也没有"头走进身体格不死"。这违反第 7 条（前提被破坏要能静默变坏、且无检查能抓）和第 10 条（修 bug = 修复 + 一条新检查）。如果以后有人把撞墙改成扣血，现有 116 条**全是绿的**，没人会发现。

按第 13 条这属于代码改动，得派子 agent 做（加 `combat.wall-bump-is-noop` + `body.head-may-enter-own-segment` 两条，跑正反两遍验证，记进 verification.md）。要我现在派吗？另外提醒一下：工作区还有未提交的 float HP 那批改动（19 改 1 新增），这次两个 md 改动也在里面。

## 用户 · 2026-12-06 00:18:08

什么意思 需要重新验证一遍对吗

## 用户 · 2026-12-06 00:18:08

<system-reminder>
Updated instructions from: Roge\Rougelike\AGENTS.md

This file changed after it was loaded. Use the following content instead of the previously loaded instructions from this file.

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
6. **测试不打扰人**：测试模式的默认行为是静音、不显示窗口、不抢焦点、使用隔离的测试存档目录（`Temp/TestSaves/`），绝不读写玩家的真实存档。这些是程序默认值，不靠每次加参数。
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
| `characters.csv` | `id,nameKey,descKey,icon,hp,attack,defense,move,bodyLength,segmentHp,startingWeapon` |
| `units.csv` | `id,nameKey,descKey,icon,hp,attack,weapon,size,moveSpeed,recovery,behavior` |
| `weapons.csv` | `id,nameKey,descKey,icon,kind,damage,cooldown,range,firePattern,bulletCount,bulletType,pierce,playerCellsPerTurn` |
| `items.csv` | `id,nameKey,descKey,icon,kind,amount,durationTurns` |
| `equipment.csv` | `id,nameKey,descKey,icon,attack,defense` |
| `global.csv` | `id,enemyHp,enemyAttack,enemyDefense,enemyMove,enemyGold,enemyChargeTurns,bossHp,bossAttack,regenPerTurn`（单行 `default`） |
| `progression.csv` | `id,type,nameKey,descKey,icon,cost,currency`（图鉴占位） |

`characters.csv` 当前只有一行 `default`，写 `game.json` 的 `combat.player*` / `bodyLength` / `segmentHp` 与 `character` 元数据；`global.csv` 写 `combat` 的 `enemy*` / `boss*` / `regenPerTurn`。`progression.csv` 由 `progression.json` 的 `unlockPrices` + `weapons.json` 推导，**暂不写回运行时**：`-Apply` 明确跳过，`progression.json` 保持原样。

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
- `weapons.json`：`speed`（子弹表现速度）、`spreadAngle`、`radialStartAngle`、`radialArc`、`chainCount`、`chainRadius`。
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
| 5 结算与回合结束 | 回合引擎 | 死亡/清层/传送门/金币 → 武器冷却 -1 → 身体回血 → 回合 +1 → 下一回合开始 | 下一回合的「开始阶段」再做行动点重置 |

配套细则（完整版见 `Documents/gdd/concept.md`「回合五阶段」与 `combat-bullets.md` §1–§3）：

- 敌人蓄力 1 个环境阶段：E0 起手 → E1 出手，**没有 E2**；预警箭头贴头顶/方格中。
- 敌人移动进范围当回合不蓄力，下一回合站定才蓄力；出手后进入后摇，不再「立刻续蓄力」。
- 后摇：近战 2、远程 1、Boss 3 个环境阶段；期间不移动、不蓄力、清空预警、可被打。
- 小怪移速 0.5 格/回合（每两回合 1 格），Boss 1 格/回合。
- 玩家子弹 10 格/回合，敌方子弹 1 格/回合；玩家武器在玩家阶段结束、怪物阶段之前自动开火。
- 战斗事件（`Attack` / `Hit` / `Death` / `ShotFired`）驱动表现层，Model 不感知动画时长。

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

存档：死亡时把 `bestScore / bestLevel / runs / deaths / lastSeed` 写进 `profile` 槽位（`GameBootstrap.RecordRunEnd`）；测试模式落在 `Temp/TestSaves/`，不会碰玩家存档。

`--check` / `--simulate` / `--play` 走 `dotnet` 控制台（秒级，不需要 Unity）；`--shot` 走 Unity batchmode 离屏渲染。

## 调试接口（只在编辑器与调试构建里编译）

游戏启动后在 `127.0.0.1:8787`（占用则 8788…8836，可用环境变量 `PROJECT01_DEBUG_PORT` 指定）起一个只监听本机的 HTTP 服务，自动化只能通过它操作游戏：

| 方法 | 路径 | 用途 |
|---|---|---|
| GET | `/state` | 当前状态（回合、蛇、食物、陷阱、层数、种子、pid） |
| POST | `/action` | `{"action":"move","args":{"dir":"down"}}`，另有 `restart`、`next_level` |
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
| 37 | 七条玩法修复：索敌最近蛇身、蓄力续接、禁止重叠、小怪行为树、E 跳过回合、草莓增长、朝向旋转（自检 89 条） | 完成 |
| 38 | 敌人头顶方向预警 + 一回合蓄力节奏、跨关携带蛇身长度/装备、GDD 同步（自检 95 条） | 完成 |
| 39 | 跨关携带规则下沉 RunCarry（纯 Model），ModelHarness 只编译 Model；自检 96 条、反向用例 13 条 | 完成 |
| 40 | 文档统一：回合五阶段口径（concept / combat-bullets / requirements-summary / AGENTS / verification） | 完成 |
| 41 | 代码按五阶段拆分：RunStart/Player/Monster/Environment/Settlement（行为与模拟结果不变） | 完成 |
| 42 | 玩家初始武器改为近战 wp_sword（game.json 一行数据） | 完成 |
| 43 | 统一数值表 `tuning.csv` + `tuning.ps1` 双向同步/漂移检查（90 行；`--check` 先验表，已被 45 取代） | 完成 |
| 44 | 角色基础属性 + 优先级 `StatModifier` 管线（MetaBoosts 走最高优先级，自检 114 条） | 完成 |
| 45 | 七张宽表 `Content/data/tuning/*.csv`（角色/单位/武器/道具/装备/全局/图鉴）+ 双向同步 | 完成 |
| 46 | 最大生命 float 结算（示例 52.5），苹果仍只回当前 HP；自检 117 条 | 完成 |

</system-reminder>

## 助手 · 2026-12-06 00:18:11

先看一下工作区现在的状态——`AGENTS.md` 在我编辑后被追加了「砖 46 / 自检 117 条」，说明有别处也动过，我确认一下再回答你。

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\nWrite-Output \"=== HEAD ===\"; git -C $root log --oneline -3 2>&1\nWrite-Output \"=== status ===\"; git -C $root status --short 2>&1\nWrite-Output \"=== 最近一次提交涉及的文件 ===\"; git -C $root show --stat --oneline HEAD 2>&1 | Select-Object -First 25", "description": "Check current git state after external edits"}
```
</details>

<details><summary>工具调用：pwsh</summary>

```json
{"command": "cd \"E:\\Unity\\Project01\\Roge\\Rougelike\"\n& dotnet build .\\tools\\ModelHarness\\ModelHarness.csproj -v q --nologo 2>&1 | Select-Object -Last 3\n& .\\tools\\run-game.ps1 --selftest --no-build 2>&1 | Select-Object -Last 4", "description": "Rebuild and count current selftests", "timeoutMs": 240000}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
=== HEAD ===
29a63a3 brick-53: 最大生命 float 结算（支持 52.5），回血行为不变
27fcda2 brick-52: 七张宽表（角色/单位/武器/道具/装备/全局/图鉴）与同步工具
23175b6 brick-51: 角色基础属性与优先级 StatModifier，MetaBoosts 走最高优先级
=== status ===
=== 最近一次提交涉及的文件 ===
29a63a3 brick-53: 最大生命 float 结算（支持 52.5），回血行为不变
 AGENTS.md                                  |   4 +-
 Assets/Game/CombatSession.cs               |   2 +-
 Assets/Game/GameDebugSurface.cs            |  18 +++--
 Assets/Model/AI/BtContext.cs               |   2 +-
 Assets/Model/Actors/Actor.cs               |  21 +++---
 Assets/Model/Actors/RunCarry.cs            |  10 +--
 Assets/Model/Characters/CharacterSheet.cs  |  43 +++++++++---
 Assets/Model/Characters/CharacterStats.cs  |  24 +++++--
 Assets/Model/Levels/EnvironmentPhase.cs    |  14 ++--
 Assets/Model/Levels/LevelBuilder.cs        |   4 +-
 Assets/Model/Levels/PlayerPhase.cs         |   3 +-
 Assets/Model/Levels/WeaponPhase.cs         |   4 +-
 Assets/Model/Rules/CombatConfig.cs         |  23 +++++--
 Assets/Model/Runs/CombatSimulator.cs       |   4 +-
 Assets/Model/Weapons/BulletResolver.cs     |   5 +-
 Assets/Screens/ActorHealthBar.cs           |   4 +-
 Assets/Screens/CombatHud.cs                |   2 +-
 Assets/Screens/DebugHoverTooltip.cs        |   4 +-
 Assets/Screens/HpText.cs                   |  13 ++++
 Assets/Screens/HpText.cs.meta              |   2 +
 Documents/engineering/verification.md      | 103 +++++++++++++++++++++++++++++
 Documents/gdd/concept.md                   |   1 +
 tools/ModelHarness/Program.cs              |   4 +-
 tools/ModelHarness/Tests/CharacterTests.cs |  50 ++++++++++++++
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
0 个错误

已用时间 00:00:00.85
  PASS keys.registry
  PASS content.loads-and-validates
  PASS model.no-engine-references
SELFTEST PASSED 117
```
</details>

## 助手 · 2026-12-06 00:18:18

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\ngit -C $root show HEAD -- AGENTS.md 2>&1 | Select-Object -First 40", "description": "Show how AGENTS.md changed in the latest commit"}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
commit 29a63a3ce1146a2324bf70adc679cb28c52771e5
Author: zhaowuhuaniao <133616719+zhaowuhuaniao@users.noreply.github.com>
Date:   Sun Dec 6 00:16:37 2026 +0800

    brick-53: 最大生命 float 结算（支持 52.5），回血行为不变

diff --git a/AGENTS.md b/AGENTS.md
index 0f9e509..db1a04d 100644
--- a/AGENTS.md
+++ b/AGENTS.md
@@ -1,6 +1,6 @@
 # Rougelike（回合制肉鸽贪吃蛇）
 
-一句话：一款俯视角 2D 回合制肉鸽贪吃蛇——蛇在网格迷宫里每回合走一格，吃东西变长，撞墙/撞自己即死，每局地图与道具随机生成，一局一局往深里爬。
+一句话：一款俯视角 2D 回合制肉鸽贪吃蛇——蛇在网格迷宫里按行动点走格，捡道具回血/加行动/长身体；撞墙只是原地不动（不扣行动点、不推进回合），蛇头与身体节允许重叠、撞自己不会死；每局地图与道具随机生成，一局一局往深里爬。
 
 ## 目录地图
 
@@ -175,6 +175,7 @@
 - 2026-12-05 在现有 `Rougelike` 工程上改建，不新建工程。
 - 2026-12-05 共享层采用**本地 UPM 包** `Packages/com.rougelike.core`，不用 git 子模块（避免与 `Library`、包缓存互相干扰）。
 - 2026-12-05 回合流程统一为**五阶段**：开始 → 玩家 → 怪物 → 环境 → 结算与回合结束（见上表）。
+- 2026-12-06 移动与碰撞：**撞墙 = 原地不动**（不扣行动点、不推进回合，见 `TurnEngine.TryPlayerAction`）；**蛇头与身体节允许重叠**，撞自己不会死。原「撞墙/撞自己即死」是贪吃蛇原型遗留写法，已作废。
 
 ### 建议（待试玩确认）
 
@@ -243,3 +244,4 @@
 | 43 | 统一数值表 `tuning.csv` + `tuning.ps1` 双向同步/漂移检查（90 行；`--check` 先验表，已被 45 取代） | 完成 |
 | 44 | 角色基础属性 + 优先级 `StatModifier` 管线（MetaBoosts 走最高优先级，自检 114 条） | 完成 |
 | 45 | 七张宽表 `Content/data/tuning/*.csv`（角色/单位/武器/道具/装备/全局/图鉴）+ 双向同步 | 完成 |
+| 46 | 最大生命 float 结算（示例 52.5），苹果仍只回当前 HP；自检 117 条 | 完成 |
```
</details>

## 助手 · 2026-12-06 00:18:24

不需要。你不需要重新验证任何东西——我上一条说得太绕了。

**我实际改的只有 2 行文档，代码一行没动：**
- `AGENTS.md`：第 3 行那句话 + 拍板记录加一条
- `concept.md`：已确认表加一行

撞墙/撞自己不会死**本来就是代码现在的行为**（我读 `PlayerPhase.cs` / `TurnEngine.cs` 确认的），所以游戏本身没有任何"被改坏"的可能，不存在需要复验的东西。

**而且已经提交了。** 我刚复查了当前状态：

```
HEAD        29a63a3  brick-53: 最大生命 float 结算（支持 52.5），回血行为不变
工作区      clean（没有未提交改动）
--selftest  SELFTEST PASSED 117
```

那批 float HP 的改动连同我这两行文档，一起进了 `brick-53`。之前那个"19 改 1 新增"的未提交状态已经没有了。

**我之前问的"派子 agent"不是重新验证，是新增一条检查。** 区别是：

| | 做什么 | 必要性 |
|---|---|---|
| 重新验证 | 把已有的 117 条再跑一遍 | **不需要**，刚跑过，全绿 |
| 补检查 | 新写一条 `撞墙 → 位置不变、行动点不减、回合不推进` | 可选，属于"以后别改坏"的保险 |

现在 117 条里确实没有一条测这个，所以将来如果有人把撞墙改成扣血，测试也不会报错。但这只是**缺个保险**，不是现在有 bug。

要不要补？你说一声就行；不补也不影响任何东西。

## 用户 · 2026-12-06 00:19:16

不用补

## 助手 · 2026-12-06 00:19:18

好，那就到此为止。

当前状态：文档已改正并提交（`29a63a3`），代码未动，`--selftest` 117 条全过，工作区干净。不用再做任何操作。

## 用户 · 2026-12-06 01:02:12

对现有的程序代码做个评价

## 用户 · 2026-12-06 01:02:12

<system-reminder>
Updated instructions from: Roge\Rougelike\AGENTS.md

This file changed after it was loaded. Use the following content instead of the previously loaded instructions from this file.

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
6. **测试不打扰人**：测试模式的默认行为是静音、不显示窗口、不抢焦点、使用隔离的测试存档目录（`Temp/TestSaves/`），绝不读写玩家的真实存档。这些是程序默认值，不靠每次加参数。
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
| `weapons.csv` | `id,nameKey,descKey,icon,kind,damage,cooldown,range,firePattern,bulletCount,bulletType,pierce,playerCellsPerTurn` |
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
- `weapons.json`：`speed`（子弹表现速度）、`spreadAngle`、`radialStartAngle`、`radialArc`、`chainCount`、`chainRadius`。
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

存档：死亡时把 `bestScore / bestLevel / runs / deaths / lastSeed` 写进 `profile` 槽位（`GameBootstrap.RecordRunEnd`）；测试模式落在 `Temp/TestSaves/`，不会碰玩家存档。

`--check` / `--simulate` / `--play` 走 `dotnet` 控制台（秒级，不需要 Unity）；`--shot` 走 Unity batchmode 离屏渲染。

## 调试接口（只在编辑器与调试构建里编译）

游戏启动后在 `127.0.0.1:8787`（占用则 8788…8836，可用环境变量 `PROJECT01_DEBUG_PORT` 指定）起一个只监听本机的 HTTP 服务，自动化只能通过它操作游戏：

| 方法 | 路径 | 用途 |
|---|---|---|
| GET | `/state` | 当前状态（回合、蛇、食物、陷阱、层数、种子、pid） |
| POST | `/action` | `{"action":"move","args":{"dir":"down"}}`，另有 `restart`、`next_level` |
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
| 37 | 七条玩法修复：索敌最近蛇身、蓄力续接、禁止重叠、小怪行为树、E 跳过回合、草莓增长、朝向旋转（自检 89 条） | 完成 |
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

</system-reminder>

## 用户 · 2026-12-06 01:02:12

Time sampled while preparing turn 6, step 1: 2026-12-06T01:02:12+08:00[Asia/Hong_Kong]
Browser time zone for this request: Asia/Hong_Kong. Interpret otherwise-unqualified dates and times in this zone.
Elapsed since the preceding model-visible message: 42m 54s.

## 助手 · 2026-12-06 01:02:16

收到。这次我按代码本身来评，先把当前版本读一遍（`AGENTS.md` 已到砖 48，跟我上次看的不是同一份了）。

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\nWrite-Output \"=== HEAD / status ===\"\ngit -C $root log --oneline -6 2>&1\ngit -C $root status --short 2>&1\nWrite-Output \"=== C# 行数（按文件，降序）===\"\n$files = Get-ChildItem -Path $root\\Assets,$root\\Packages,$root\\tools -Recurse -Filter *.cs -File -ErrorAction SilentlyContinue | Where-Object { $_.FullName -notmatch '\\\\obj\\\\|\\\\Library\\\\' }\n$files | ForEach-Object { [pscustomobject]@{ L=(Get-Content $_.FullName | Measure-Object -Line).Lines; P=$_.FullName.Substring($root.Length+1) } } |\n  Sort-Object L -Descending | Select-Object -First 45 | Format-Table -AutoSize\nWrite-Output (\"文件数 \" + $files.Count + \" / 总行数 \" + (($files | Get-Content | Measure-Object -Line).Lines))", "description": "Survey current file sizes and git state"}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
=== HEAD / status ===
23d4edc brick-58: 撞墙/攻击先转向，身体节死亡当次补位并补间
c49b346 brick-57: 删除身体节自动回血机制，后续改为道具效果
83a3e62 brick-56: 局外攻击改为每级 +1 武器攻击，同步文档
5c05e31 brick-55: 攻击力改由武器基础值提供，局外攻击升级并入武器加成
ceedd8c brick-54: 角色六项属性统一 float 公式，离散使用处取整
29a63a3 brick-53: 最大生命 float 结算（支持 52.5），回血行为不变
=== C# 行数（按文件，降序）===

  L P                                                               
  - -                                                               
638 tools\ModelHarness\Tests\RulesTests.cs                          
398 Assets\Game\GameBootstrap.cs                                    
394 tools\ModelHarness\Tests\LevelTests.cs                          
373 tools\ModelHarness\Tests\CharacterTests.cs                      
331 Assets\Screens\ActorAnimator.cs                                 
295 tools\ModelHarness\Tests\CombatRhythmTests.cs                   
286 Packages\com.rougelike.core\Runtime\Json\MiniJson.cs            
278 tools\ModelHarness\Program.cs                                   
273 Packages\com.rougelike.core\Unity\Diagnostics\DebugHttpServer.cs
259 Assets\Screens\ActorHealthBar.cs                                
248 Assets\Model\Levels\LevelTable.cs                               
243 Assets\Game\GameDebugSurface.cs                                 
239 Assets\Model\Levels\EnvironmentPhase.cs                         
224 Assets\Model\AI\BtLoader.cs                                     
216 Assets\Screens\DebugHoverTooltip.cs                             
212 Assets\Model\Content\ContentValidator.cs                        
211 Assets\Model\AI\EnemyTargeting.cs                               
183 Assets\Model\Progression\ProgressionConfig.cs                   
176 Assets\Model\Weapons\BulletResolver.cs                          
173 Assets\Model\Levels\Turn
... [truncated 1814 chars]
```
</details>

## 助手 · 2026-12-06 01:02:18

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Assets\\Model\\Levels\\TurnEngine.cs"}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Assets\\Model\\Levels\\PlayerPhase.cs"}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Assets\\Model\\Levels\\EnvironmentPhase.cs"}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Assets\\Model\\Levels\\WeaponPhase.cs"}
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Assets\Model\Levels\TurnEngine.cs</path>
<type>file</type>
<content>
1: using System;
2: using System.Collections.Generic;
3: using Rougelike.Model.Ai;
4: 
5: namespace Rougelike.Model
6: {
7:     public readonly struct CombatTurnResult
8:     {
9:         public readonly bool Moved;
10:         public readonly bool Attacked;
11:         public readonly bool EnemyKilled;
12:         public readonly int DamageToEnemy;
13:         public readonly int DamageToPlayer;
14:         public readonly int Turn;
15:         public readonly RunStatus Status;
16:         public readonly int ShotsFired;
17: 
18:         /// <summary>本回合按实际结算顺序产生的只读事件，供表现层消费。</summary>
19:         public readonly IReadOnlyList<CombatEvent> Events;
20: 
21:         public CombatTurnResult(bool moved, bool attacked, bool enemyKilled, int damageToEnemy,
22:             int damageToPlayer, int turn, RunStatus status, int shotsFired = 0,
23:             IReadOnlyList<CombatEvent> events = null)
24:         {
25:             Moved = moved;
26:             Attacked = attacked;
27:             EnemyKilled = enemyKilled;
28:             DamageToEnemy = damageToEnemy;
29:             DamageToPlayer = damageToPlayer;
30:             Turn = turn;
31:             Status = status;
32:             ShotsFired = shotsFired;
33:             Events = events ?? Array.Empty<CombatEvent>();
34:         }
35:     }
36: 
37:     /// <summary>
38:     /// 固定的五阶段回合流程：回合开始（状态/增益计时、行动点重置）→
39:     /// 玩家阶段（动作、武器自动开火、玩家子弹）→ 怪物阶段（敌人决策、蓄力、
40:     /// 移动、出手）→ 环境阶段（敌弹，以及未来的陷阱/毒雾/增援）→ 结算阶段
41:     /// （死亡/清层/传送门、金币、冷却、回合 +1、下一回合开始）。
42:     /// 身体节不再每回合自动回血；自动回血机制已移除，后续由道具提供。
43:     /// 每个被接受的动作推进一个回合。敌人先在射程外移动，站定且能打到
44:     /// 玩家时才起手蓄力；出手后进入数据配置的后摇，后摇结束才会重新行动。
45:     /// </summary>
46:    
... [truncated 7227 chars]
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Assets\Model\Levels\PlayerPhase.cs</path>
<type>file</type>
<content>
1: using System;
2: using System.Collections.Generic;
3: using Rougelike.Model.Ai;
4: 
5: namespace Rougelike.Model
6: {
7:     public sealed partial class TurnEngine
8:     {
9:         /// <summary>
10:         /// 玩家阶段：执行本回合的移动/撞击/拾取，扣行动点并记录移动事件；
11:         /// 行动点耗尽时立刻让武器自动开火、推进玩家子弹。返回本阶段结果，
12:         /// 由 Move 据此决定是否继续跑怪物/环境/结算阶段。
13:         /// </summary>
14:         private PlayerPhaseResult RunPlayerPhase(Direction direction)
15:         {
16:             var from = _run.Player.Position;
17:             var action = TryPlayerAction(direction);
18:             if (action.Moved || action.Attacked) _run.ConsumeAction();
19:             // 玩家移动放在玩家动作之后记录，事件顺序仍是“先发生先记录”。
20:             if (action.Moved) Emit(CombatEvent.Move(_run.Player.Id, from, _run.Player.Position));
21: 
22:             // 行动点用尽才结算：香蕉回合里第一步不结算，第二步才结算。
23:             var resolved = (action.Moved || action.Attacked) && _run.ActionsLeft <= 0;
24:             var shotsFired = 0;
25:             if (resolved)
26:             {
27:                 shotsFired = FirePlayerWeapon();
28:                 AdvancePlayerBullets();
29:             }
30:             return new PlayerPhaseResult(action.Moved, action.Attacked, action.Killed, action.Damage,
31:                 shotsFired, resolved);
32:         }
33: 
34:         /// <summary>等待（跳过玩家阶段）：记录 Wait、清空剩余行动点，再让武器开火并推进玩家子弹。</summary>
35:         private PlayerPhaseResult RunPlayerPhase()
36:         {
37:             Emit(CombatEvent.Wait(_run.Player.Id));
38:             while (_run.ActionsLeft > 0) _run.ConsumeAction();
39:             var shotsFired = FirePlayerWeapon();
40:             AdvancePlayerBullets();
41:             return new 
... [truncated 4531 chars]
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Assets\Model\Levels\EnvironmentPhase.cs</path>
<type>file</type>
<content>
1: using System;
2: using System.Collections.Generic;
3: using Rougelike.Model.Ai;
4: 
5: namespace Rougelike.Model
6: {
7:     public sealed partial class TurnEngine
8:     {
9:         /// <summary>
10:         /// 怪物阶段：每个敌人按固定顺序结算——先累加移动点；蓄力中的敌人只倒计时、
11:         /// 到期出手并进入后摇；后摇中的敌人待机并递减剩余阶段；其余敌人先决策再执行。
12:         /// 敌人本回合没有真正走格且能打到玩家时，本阶段直接起手蓄力；
13:         /// 刚走完一格进入射程时，本阶段不蓄力，下一阶段站着不动才起手。
14:         /// 返回本阶段对玩家造成的即时伤害。
15:         /// </summary>
16:         private int RunMonsterPhase()
17:         {
18:             var damageToPlayer = 0;
19:             foreach (var enemy in _run.Enemies)
20:             {
21:                 if (!enemy.IsAlive) continue;
22:                 foreach (var key in new List<string>(enemy.SkillCooldowns.Keys))
23:                     if (enemy.SkillCooldowns[key] > 0) enemy.SkillCooldowns[key]--;
24: 
25:                 AccrueMovePoints(enemy);
26: 
27:                 if (enemy.IsCharging)
28:                 {
29:                     damageToPlayer += ResolveCharge(enemy);
30:                     continue;
31:                 }
32: 
33:                 if (enemy.RecoverTurns > 0)
34:                 {
35:                     TickRecovery(enemy);
36:                     continue;
37:                 }
38: 
39:                 var intent = enemy.Behavior != null
40:                     ? BtRunner.Tick(enemy.Behavior, new BtContext(_run, enemy, _run.Turn))
41:                     : LegacyIntent(enemy);
42:                 damageToPlayer += ApplyIntent(enemy, intent);
43:             }
44: 
45:             return damageToPlayer;
46:         }
47: 
48:         /// <summary>
49:         /// 环境阶段：敌方子弹每回合推进一格（身体先于蛇头挡弹）。

... [truncated 11488 chars]
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Assets\Model\Levels\WeaponPhase.cs</path>
<type>file</type>
<content>
1: using System;
2: using System.Collections.Generic;
3: using Rougelike.Model.Ai;
4: 
5: namespace Rougelike.Model
6: {
7:     public sealed partial class TurnEngine
8:     {
9:         /// <summary>远程武器在玩家阶段结束时开火，从蛇头的两侧发出。</summary>
10:         private int FirePlayerWeapon()
11:         {
12:             var weapon = _run.PlayerWeapon;
13:             if (weapon == null || weapon.Def.Kind != WeaponKind.Ranged || !weapon.Ready) return 0;
14:             if (!HasLivingEnemies()) return 0;
15: 
16:             weapon.Consume();
17:             var fired = 0;
18:             // 远程和近战用同一个攻击来源：武器基础攻击 + 局外 + 装备。
19:             // 如果这里直接用 weapon.Damage，装备与局外加成就只对近战生效。
20:             var damage = PlayerBulletDamage();
21:             var perAngle = weapon.Def.Pattern == FirePattern.Burst ? weapon.Def.BulletCount : 1;
22:             foreach (var angle in FireAngles(weapon.Def, _run.Player.Facing))
23:             {
24:                 for (var i = 0; i < perAngle; i++)
25:                 {
26:                     // 先记录开火，再结算命中；保证事件顺序是“开火 → 命中”。
27:                     Emit(CombatEvent.ShotFired(_run.Player.Id, _run.Player.Position, ShotTargetCell(angle)));
28:                     if (weapon.Def.Bullet == BulletType.Projectile)
29:                     {
30:                         _run.PlayerBullets.Add(BulletResolver.Spawn(_run.Player.Position, angle, weapon.Def, damage));
31:                     }
32:                     else
33:                     {
34:                         BulletResolver.FireVector(_run, _run.Player.Position, angle, weapon.Def, OnPlayerBulletHit, damage);
35:                     }
36:                     fired++;
37:                 }
38:   
... [truncated 4906 chars]
```
</details>

## 助手 · 2026-12-06 01:02:24

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Assets\\Model\\Actors\\Actor.cs"}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Assets\\Model\\Actors\\SnakeBody.cs"}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Assets\\Model\\Runs\\RunState.cs"}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Assets\\Model\\Weapons\\BulletResolver.cs"}
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Assets\Model\Actors\Actor.cs</path>
<type>file</type>
<content>
1: using System;
2: 
3: namespace Rougelike.Model
4: {
5:     public enum ActorKind
6:     {
7:         Player,
8:         Enemy
9:     }
10: 
11:     /// <summary>
12:     /// 棋盘上的一个单位。第一版只占一格；GDD 里的多格
13:     /// 蛇身与 Boss 足迹会通过 size/footprint 扩展它，而不是
14:     /// 新增第二种 actor 类型。
15:     /// </summary>
16:     public sealed class Actor
17:     {
18:         public Actor(string id, ActorKind kind, Cell position, float hp, float attack, float defense, SnakeBody body = null, Direction facing = Direction.Right)
19:         {
20:             if (string.IsNullOrEmpty(id)) throw new ArgumentException("id must be set", nameof(id));
21:             if (hp < 1f) throw new ArgumentOutOfRangeException(nameof(hp), "hp must be at least 1");
22:             Id = id;
23:             Kind = kind;
24:             Position = position;
25:             Hp = hp;
26:             MaxHp = hp;
27:             Attack = attack;
28:             Defense = defense;
29:             Body = body;
30:             Facing = facing;
31:         }
32: 
33:         public string Id { get; }
34:         public ActorKind Kind { get; }
35:         public Cell Position { get; set; }
36:         public float Hp { get; private set; }
37:         public float MaxHp { get; }
38: 
39:         /// <summary>
40:         /// 攻击 base。玩家：当前武器 damage + 局外 WeaponAttackBonus（见 LevelBuilder）；
41:         /// 敌人：units.json / game.json 的敌人攻击。装备攻击不进这里，走 <see cref="BonusAttack"/>。
42:         /// </summary>
43:         public float Attack { get; }
44: 
45:         public float Defense { get; }
46: 
47:         public SnakeBody Body { get; }
48: 
49:         public WeaponState Weapon { get; set; }
50: 
51:         public int Char
... [truncated 5740 chars]
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Assets\Model\Actors\SnakeBody.cs</path>
<type>file</type>
<content>
1: using System;
2: using System.Collections.Generic;
3: 
4: namespace Rougelike.Model
5: {
6:     /// <summary>
7:     /// 玩家蛇的尾部身体节（蛇头是拥有它的 Actor）。各节沿着蛇头先前
8:     /// 走过的格子跟随，彼此可以重叠；每节各自保留自己的朝向。伤害按
9:     /// 格子分别处理：范围伤害命中该格上的每一节，单体攻击只命中离蛇头
10:     /// 最近的那一节。
11:     /// </summary>
12:     public sealed class SnakeBody
13:     {
14:         private readonly List<Segment> _segments;
15: 
16:         public SnakeBody(IEnumerable<Segment> segments)
17:         {
18:             _segments = new List<Segment>(segments ?? throw new ArgumentNullException(nameof(segments)));
19:         }
20: 
21:         public IReadOnlyList<Segment> Segments => _segments;
22:         public int Count => _segments.Count;
23:         public Cell Tail => _segments.Count == 0 ? default : _segments[_segments.Count - 1].Position;
24: 
25:         /// <summary>把每节身体移到前一节所在的格子；蛇头原来的格子交给第 0 节。</summary>
26:         public void Move(Cell oldHead, Cell nextHead, Direction facing)
27:         {
28:             for (var i = _segments.Count - 1; i > 0; i--)
29:             {
30:                 var from = _segments[i].Position;
31:                 _segments[i].Position = _segments[i - 1].Position;
32:                 _segments[i].Facing = FacingBetween(from, _segments[i].Position);
33:             }
34: 
35:             if (_segments.Count > 0)
36:             {
37:                 _segments[0].Position = oldHead;
38:                 _segments[0].Facing = facing;
39:             }
40:         }
41: 
42:         /// <summary>
43:         /// 在尾部追加一节，用于吃草莓变长。位置与朝向通常传入当前蛇尾，
44:         /// 新节与蛇尾同格（模型允许重叠），血量直接拉满。
45:         /// </summary>
46:         public void Grow(Cell position, Direction facing,
... [truncated 3183 chars]
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Assets\Model\Runs\RunState.cs</path>
<type>file</type>
<content>
1: using System;
2: using System.Collections.Generic;
3: 
4: namespace Rougelike.Model
5: {
6:     /// <summary>
7:     /// 一次 Run 所拥有的全部内容：棋盘、玩家、敌人、回合计数器
8:     /// 以及 Run 状态。各系统接收这个对象，彼此之间不直接访问对方内部。
9:     /// </summary>
10:     public sealed class RunState
11:     {
12:         private readonly List<Actor> _enemies;
13: 
14:         public RunState(Board board, Actor player, IEnumerable<Actor> enemies, int seed, CombatConfig combat = null, WeaponState weapon = null)
15:         {
16:             Board = board ?? throw new ArgumentNullException(nameof(board));
17:             Player = player ?? throw new ArgumentNullException(nameof(player));
18:             _enemies = new List<Actor>(enemies ?? throw new ArgumentNullException(nameof(enemies)));
19:             Seed = seed;
20:             SpawnCell = player.Position;
21:             Combat = combat;
22:             PlayerWeapon = weapon;
23:         }
24: 
25:         public Board Board { get; }
26:         public Actor Player { get; }
27:         public IReadOnlyList<Actor> Enemies => _enemies;
28:         public int Turn { get; private set; }
29:         public RunStatus Status { get; private set; } = RunStatus.Playing;
30:         public int Seed { get; }
31: 
32:         /// <summary>关卡开始时玩家的位置；传送门距离从这里量起。</summary>
33:         public Cell SpawnCell { get; }
34:         public CombatConfig Combat { get; }
35: 
36:         /// <summary>本关获得的金币；CombatSession 会把它同步进 RunStats。</summary>
37:         public int RunGold { get; set; }
38:         public WeaponState PlayerWeapon { get; }
39:         public List<EnemyBullet> EnemyBullets { get; } = new List<EnemyBullet>();
40: 
41:         public List<PlayerBullet> Play
... [truncated 4652 chars]
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Assets\Model\Weapons\BulletResolver.cs</path>
<type>file</type>
<content>
1: using System;
2: using System.Collections.Generic;
3: 
4: namespace Rougelike.Model
5: {
6:     /// <summary>
7:     /// 子弹结算。玩家子弹在回合内即时结算（以约 500 格/秒 的速度横穿地图）；
8:     /// 敌人子弹是实体，每回合前进一格。支持三种子弹类型：
9:     /// projectile（命中即停 / 可穿透）、laser（贯穿一条线上的所有目标）、
10:     /// chain（跳向附近的目标）。
11:     /// </summary>
12:     public static class BulletResolver
13:     {
14:         public static List<Cell> Trace(Board board, Cell start, Direction direction, int range)
15:             => TraceVector(board, start, direction.Delta().X, direction.Delta().Y, range);
16: 
17:         public static List<Cell> TraceVector(Board board, Cell start, double dx, double dy, int range)
18:         {
19:             var cells = new List<Cell>();
20:             var length = Math.Sqrt(dx * dx + dy * dy);
21:             if (length <= 0) return cells;
22:             dx /= length;
23:             dy /= length;
24: 
25:             double x = start.X + 0.5;
26:             double y = start.Y + 0.5;
27:             var seen = new HashSet<Cell>();
28:             for (var step = 0; step < range * 4; step++)
29:             {
30:                 x += dx * 0.25;
31:                 y += dy * 0.25;
32:                 var cell = new Cell((int)Math.Floor(x), (int)Math.Floor(y));
33:                 if (cell == start || !seen.Add(cell)) continue;
34:                 if (board != null && board.IsWall(cell)) break;
35:                 cells.Add(cell);
36:                 if (cells.Count >= range) break;
37:             }
38:             return cells;
39:         }
40: 
41:         /// <summary>
42:         /// 沿某个角度发射一发子弹（单位：度，0 = 向右，90 = 向上）。
43:         /// damage 可选：玩家子弹传“玩家有效攻击”（武器基础攻击 + 局外/装备加成）
... [truncated 6601 chars]
```
</details>

## 助手 · 2026-12-06 01:02:28

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Assets\\Model\\Grid\\Cell.cs"}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Assets\\Model\\Grid\\Board.cs"}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Assets\\Model\\Runs\\CombatSimulator.cs"}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Assets\\Model\\Grid\\Pathfinder.cs"}
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Assets\Model\Grid\Cell.cs</path>
<type>file</type>
<content>
1: using System;
2: 
3: namespace Rougelike.Model
4: {
5:     public enum Direction
6:     {
7:         Up,
8:         Down,
9:         Left,
10:         Right
11:     }
12: 
13:     /// <summary>整数网格坐标。棋盘原点在左下角，+Y 方向朝上。</summary>
14:     public readonly struct Cell : IEquatable<Cell>
15:     {
16:         public readonly int X;
17:         public readonly int Y;
18: 
19:         public Cell(int x, int y)
20:         {
21:             X = x;
22:             Y = y;
23:         }
24: 
25:         public static Cell operator +(Cell a, Cell b) => new Cell(a.X + b.X, a.Y + b.Y);
26: 
27:         public static bool operator ==(Cell a, Cell b) => a.Equals(b);
28: 
29:         public static bool operator !=(Cell a, Cell b) => !a.Equals(b);
30: 
31:         public bool Equals(Cell other) => X == other.X && Y == other.Y;
32: 
33:         public override bool Equals(object obj) => obj is Cell other && Equals(other);
34: 
35:         public override int GetHashCode() => (X * 397) ^ Y;
36: 
37:         public override string ToString() => $"{X},{Y}";
38:     }
39: 
40:     public static class Directions
41:     {
42:         public static Cell Delta(this Direction direction)
43:         {
44:             switch (direction)
45:             {
46:                 case Direction.Up: return new Cell(0, 1);
47:                 case Direction.Down: return new Cell(0, -1);
48:                 case Direction.Left: return new Cell(-1, 0);
49:                 case Direction.Right: return new Cell(1, 0);
50:                 default: throw new ArgumentOutOfRangeException(nameof(direction));
51:             }
52:         }
53: 
54:         public static Direction Opposite(this Direction direction)
... [truncated 1267 chars]
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Assets\Model\Grid\Board.cs</path>
<type>file</type>
<content>
1: using System;
2: using System.Collections.Generic;
3: 
4: namespace Rougelike.Model
5: {
6:     /// <summary>静态关卡几何：记录哪些格子是墙。陷阱与角色属于一局（run）的运行时状态。</summary>
7:     public sealed class Board
8:     {
9:         private readonly bool[] _walls;
10: 
11:         public Board(int columns, int rows)
12:         {
13:             if (columns <= 0) throw new ArgumentOutOfRangeException(nameof(columns));
14:             if (rows <= 0) throw new ArgumentOutOfRangeException(nameof(rows));
15:             Columns = columns;
16:             Rows = rows;
17:             _walls = new bool[columns * rows];
18:         }
19: 
20:         public int Columns { get; }
21:         public int Rows { get; }
22:         public int CellCount => _walls.Length;
23: 
24:         public bool InBounds(Cell cell) => cell.X >= 0 && cell.Y >= 0 && cell.X < Columns && cell.Y < Rows;
25: 
26:         public bool IsWall(Cell cell) => !InBounds(cell) || _walls[Index(cell)];
27: 
28:         public bool IsOpen(Cell cell) => InBounds(cell) && !_walls[Index(cell)];
29: 
30:         public void SetWall(Cell cell, bool wall)
31:         {
32:             if (!InBounds(cell)) return;
33:             _walls[Index(cell)] = wall;
34:         }
35: 
36:         public int Index(Cell cell) => cell.Y * Columns + cell.X;
37: 
38:         public IEnumerable<Cell> Cells()
39:         {
40:             for (var y = 0; y < Rows; y++)
41:                 for (var x = 0; x < Columns; x++)
42:                     yield return new Cell(x, y);
43:         }
44:     }
45: }

(End of file - total 45 lines)
</content>
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Assets\Model\Runs\CombatSimulator.cs</path>
<type>file</type>
<content>
1: using System;
2: using System.Collections.Generic;
3: using Rougelike.Core.Json;
4: using Rougelike.Model.Content;
5: using J = Rougelike.Core.Json.Json;
6: 
7: namespace Rougelike.Model
8: {
9:     public sealed class CombatSimReport
10:     {
11:         public int Runs;
12:         public int SeedBase;
13:         public int LevelsCleared;
14:         public int Kills;
15:         public int Deaths;
16:         public int Turns;
17: public int MaxLevel;
18:         public int BtSeedBase;
19: 
20:         /// <summary>所有运行中每个行为技能被选中的次数。</summary>
21:         public readonly Dictionary<string, int> SkillUses = new Dictionary<string, int>();
22: 
23:         public double AvgLevels => Runs == 0 ? 0 : LevelsCleared / (double)Runs;
24:         public double AvgKills => Runs == 0 ? 0 : Kills / (double)Runs;
25:         public double AvgTurns => Runs == 0 ? 0 : Turns / (double)Runs;
26: 
27:         public JsonObject ToJson()
28:         {
29:             return new JsonObject
30:             {
31:                 ["runs"] = Runs,
32:                 ["seedBase"] = SeedBase,
33:                 ["levelsCleared"] = LevelsCleared,
34:                 ["kills"] = Kills,
35:                 ["deaths"] = Deaths,
36:                 ["turns"] = Turns,
37: ["maxLevel"] = MaxLevel,
38:                 ["btSeedBase"] = BtSeedBase,
39:                 ["avgLevels"] = Math.Round(AvgLevels, 2),
40:                 ["avgKills"] = Math.Round(AvgKills, 2),
41:                 ["avgTurns"] = Math.Round(AvgTurns, 2)
42:             };
43:         }
44:     }
45: 
46:     /// <summary>
47:     /// Actor 引擎的无头跑测：贪心策略沿最短路径走向最近的敌人并撞上去。供 --simulate
48:     /// 使用，使平衡性改动可被量化。
49:    
... [truncated 5620 chars]
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Assets\Model\Grid\Pathfinder.cs</path>
<type>file</type>
<content>
1: using System;
2: using System.Collections.Generic;
3: 
4: namespace Rougelike.Model
5: {
6:     /// <summary>
7:     /// 在四方向网格上做广度优先搜索（BFS）。邻居的遍历顺序是固定的，
8:     /// 因此对给定的棋盘，选出的路径是确定的；阻挡格由调用方提供
9:     /// （墙始终视为阻挡）。终点本身允许被阻挡，因为一个单位
10:     /// 常常就站在另一个单位想要抵达的格子上。
11:     /// </summary>
12:     public static class Pathfinder
13:     {
14:         private static readonly Cell[] Steps =
15:         {
16:             new Cell(0, 1), new Cell(1, 0), new Cell(0, -1), new Cell(-1, 0)
17:         };
18: 
19:         public static List<Cell> FindPath(Board board, Cell from, Cell goal, Func<Cell, bool> blocked = null)
20:         {
21:             if (board == null) throw new ArgumentNullException(nameof(board));
22:             if (from == goal) return new List<Cell> { from };
23:             if (!board.IsOpen(goal)) return null;
24: 
25:             var visited = new HashSet<Cell> { from };
26:             var cameFrom = new Dictionary<Cell, Cell>();
27:             var queue = new Queue<Cell>();
28:             queue.Enqueue(from);
29: 
30:             while (queue.Count > 0)
31:             {
32:                 var current = queue.Dequeue();
33:                 foreach (var step in Steps)
34:                 {
35:                     var next = current + step;
36:                     if (!board.IsOpen(next) || visited.Contains(next)) continue;
37:                     if (next != goal && blocked != null && blocked(next)) continue;
38: 
39:                     visited.Add(next);
40:                     cameFrom[next] = current;
41: 
42:                     if (next == goal) return Reconstruct(cameFrom, from, goal);
43:                     queue.Enqueue(next);
44:      
... [truncated 984 chars]
```
</details>

## 助手 · 2026-12-06 01:02:31

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Assets\\Game\\GameBootstrap.cs"}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Assets\\Game\\CombatSession.cs"}
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Assets\Game\GameBootstrap.cs</path>
<type>file</type>
<content>
1: using System;
2: using System.IO;
3: using Rougelike.Core.I18n;
4: using Rougelike.Core.Json;
5: using Rougelike.Core.Save;
6: using Rougelike.Core.Unity;
7: using Rougelike.Model;
8: using Rougelike.Model.Content;
9: using Rougelike.Screens;
10: #if UNITY_EDITOR || DEVELOPMENT_BUILD
11: using Rougelike.Core.Unity.Diagnostics;
12: #endif
13: using UnityEngine;
14: using UnityEngine.InputSystem;
15: 
16: namespace Rougelike.Game
17: {
18:     /// <summary>
19:     /// 基于 Actor 的整局流程的组合根：内容、存档档案、会话、视图以及
20:     /// 本地调试端点。它取代了原型的贪吃蛇循环。
21:     /// </summary>
22:     public sealed class GameBootstrap : MonoBehaviour
23:     {
24:         [SerializeField] private int seed = 12345;
25: 
26:         private CombatView _view;
27:         private CombatHud _hud;
28:         private CombatOverlay _overlay;
29:         private SpriteLibrary _sprites;
30:         private string _overlayMode = string.Empty;
31:         private UnityAudioService _audio;
32: #if UNITY_EDITOR || DEVELOPMENT_BUILD
33:         private DebugHttpServer _debug;
34:         private DebugHoverTooltip _hover;
35:         // 开发期默认打开，F1 可随时切换。
36:         private bool _hoverEnabled = true;
37: #endif
38: 
39:         public UnityPlatform Platform { get; private set; }
40:         public ContentBundle Content { get; private set; }
41:         public Palette Palette { get; private set; }
42:         public Localization Localization { get; private set; }
43:         public SaveService Saves { get; private set; }
44:         public MetaProgression Meta { get; private set; }
45:         public JsonObject Profile { get; private set; }
46:         public CombatSession Session { get; private set; }
47:         pub
... [truncated 17513 chars]
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Assets\Game\CombatSession.cs</path>
<type>file</type>
<content>
1: using System.Collections.Generic;
2: using Rougelike.Model;
3: using Rougelike.Model.Content;
4: 
5: namespace Rougelike.Game
6: {
7:     /// <summary>一次完整游玩：沿章节顺序 A→B 推进，记录本局统计并结算。</summary>
8:     public sealed class CombatSession
9:     {
10:         private readonly List<(string Chapter, string Level)> _order = new List<(string, string)>();
11:         private int _index;
12: 
13:         /// <summary>上一关清层时的跨关快照（HP / 总长度 / 各节装备）；首关为 null，按本关配置重建。</summary>
14:         private RunCarry _carry;
15:         private readonly GameConfig _config;
16: 
17:         public Shop Shop { get; } = Shop.CreateDefault();
18: 
19:         public CombatSession(ContentBundle content, MetaProgression meta, int seed)
20:         {
21:             Content = content;
22:             Meta = meta;
23:             Seed = seed;
24:             _config = MetaBoosts.Apply(content.Config, meta, content.Progression);
25:             BuildOrder();
26:             LoadIndex(0);
27:         }
28: 
29:         public ContentBundle Content { get; }
30:         public MetaProgression Meta { get; }
31:         public RunStats Stats { get; } = new RunStats();
32:         public RunState Run { get; private set; }
33:         public TurnEngine Engine { get; private set; }
34:         public string ChapterId { get; private set; }
35:         public string LevelId { get; private set; }
36:         public int Seed { get; }
37:         public int LevelIndex => _index;
38:         public int LevelCount => _order.Count;
39:         public bool HasNextLevel => _index + 1 < _order.Count;
40: 
41:         /// <summary>已通关最后一张编排关卡：本局抵达结局。</summary>
42:         public bool IsAtEnding => Run.Status == RunStatus
... [truncated 2724 chars]
```
</details>

## 助手 · 2026-12-06 01:02:38

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Assets\\Model\\Runs\\RunStats.cs"}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Assets\\Model\\Levels\\LevelBuilder.cs"}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Assets\\Model\\Content\\ContentValidator.cs"}
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Assets\Model\Runs\RunStats.cs</path>
<type>file</type>
<content>
1: using Rougelike.Core.Json;
2: 
3: namespace Rougelike.Model
4: {
5:     /// <summary>一局内累计的各项数值；结算界面只读取这里。</summary>
6:     public sealed class RunStats
7:     {
8:         public int Kills;
9:         public int EliteKills;
10:         public int BossKills;
11:         public int ItemsGained;
12:         public int LevelsCleared;
13:         public int RemainingSegments;
14:         public double ElapsedSeconds;
15:         public int RunGold;
16:         public int MetaGold;
17: 
18:         /// <summary>占位公式，只集中在这一处，调数值时不必碰调用方。</summary>
19:         public int ComputeScore()
20:             => Kills * 1 + EliteKills * 5 + BossKills * 20 + LevelsCleared * 10 + RemainingSegments * 2;
21: 
22:         public JsonObject ToJson()
23:         {
24:             return new JsonObject
25:             {
26:                 ["kills"] = Kills,
27:                 ["eliteKills"] = EliteKills,
28:                 ["bossKills"] = BossKills,
29:                 ["itemsGained"] = ItemsGained,
30:                 ["levelsCleared"] = LevelsCleared,
31:                 ["remainingSegments"] = RemainingSegments,
32:                 ["elapsedSeconds"] = ElapsedSeconds,
33:                 ["runGold"] = RunGold,
34:                 ["metaGold"] = MetaGold
35:             };
36:         }
37:     }
38: 
39:     /// <summary>局末结算：先算分数，再按存活 100%、死亡 50% 折算局外金币。</summary>
40:     public sealed class RunSettlement
41:     {
42:         public int Score;
43:         public int MetaGold;
44:         public bool Survived;
45: 
46:         public static RunSettlement From(RunStats stats, bool survived)
47:         {
48:             var score = stats?.ComputeScore() ?? 0;
49:             return
... [truncated 548 chars]
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Assets\Model\Levels\LevelBuilder.cs</path>
<type>file</type>
<content>
1: using System;
2: using System.Collections.Generic;
3: 
4: namespace Rougelike.Model
5: {
6:     /// <summary>把手写的关卡定义变成可运行的 RunState。</summary>
7:     public static class LevelBuilder
8:     {
9:         /// <summary>
10:         /// 构建一张可运行的关卡。bodyLength / segmentEquipment 用于跨关携带蛇身：
11:         /// 不传（或 bodyLength &lt;= 0）时沿用本关配置的 BodyLength，装备为空，
12:         /// 与本关每次重建身体的旧行为一致。
13:         /// </summary>
14:         public static RunState Create(LevelDef level, GameConfig config, WeaponDatabase weapons, int seed, float startHp = -1f, EquipmentDatabase equipment = null, ItemDatabase items = null, UnitDatabase units = null, int bodyLength = -1, IReadOnlyList<string> segmentEquipment = null)
15:         {
16:             if (level == null) throw new ArgumentNullException(nameof(level));
17:             if (config == null) throw new ArgumentNullException(nameof(config));
18: 
19:             var combat = config.Combat ?? new CombatConfig();
20:             var board = new Board(level.Width, level.Height);
21:             for (var y = 0; y < level.Height; y++)
22:                 for (var x = 0; x < level.Width; x++)
23:                     if (level.Rows[y][x] == '#') board.SetWall(new Cell(x, y), true);
24: 
25:             // 跨关时沿用上一关的总长度与各节装备；没有携带信息则取本关配置。
26:             // 体长是 float 属性，只有生成蛇身时才离散：向下取整、至少 1。
27:             var totalLength = bodyLength > 0 ? bodyLength : Math.Max(1, (int)Math.Floor(combat.BodyLength));
28:             var body = RunCarry.Rebuild(board, new Cell(level.PlayerX, level.PlayerY), combat.SegmentHp, totalLength, segmentEquipment);
29: 
30:             // 角色没有独立攻击力：武器 damage 是攻击 base，局外加成再加在它上面。
31:             // 找不到武器时用 1 点基础攻击
... [truncated 2604 chars]
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Assets\Model\Content\ContentValidator.cs</path>
<type>file</type>
<content>
1: using System;
2: using System.Collections.Generic;
3: using System.IO;
4: using Rougelike.Core.Json;
5: using Rougelike.Model.Ai;
6: using J = Rougelike.Core.Json.Json;
7: 
8: namespace Rougelike.Model.Content
9: {
10:     /// <summary>
11:     /// 新增 AI 内容校验的收口点（units / behaviors / 关卡对 unit 的引用）。
12:     /// 旧校验仍在各自类里（LevelTable、WeaponDatabase、ContentBundle 等），后续逐步迁移到这里；
13:     /// 这个类可以脱离整个 --check 独立调用，传入内容目录即可拿回错误列表。
14:     /// </summary>
15:     public static class ContentValidator
16:     {
17:         public static List<string> Validate(string contentRoot)
18:         {
19:             var errors = new List<string>();
20:             if (string.IsNullOrEmpty(contentRoot) || !Directory.Exists(contentRoot))
21:             {
22:                 errors.Add($"content root not found: {contentRoot}");
23:                 return errors;
24:             }
25: 
26:             var weapons = LoadWeaponIds(contentRoot, errors);
27:             var behaviors = LoadBehaviors(contentRoot, errors);
28:             var units = LoadUnits(contentRoot, behaviors, weapons, errors);
29:             ValidateLevels(contentRoot, units, errors);
30:             return errors;
31:         }
32: 
33:         private static HashSet<string> LoadWeaponIds(string contentRoot, List<string> errors)
34:         {
35:             var ids = new HashSet<string>(StringComparer.Ordinal);
36:             var path = Path.Combine(contentRoot, "data", "weapons.json");
37:             if (!File.Exists(path))
38:             {
39:                 errors.Add($"weapons.json: missing file {path}");
40:                 return ids;
41:             }
42: 
43:             try
44:             {
4
... [truncated 8734 chars]
```
</details>

## 助手 · 2026-12-06 01:02:42

<details><summary>工具调用：grep</summary>

```json
{"path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Assets", "pattern": "EliteKills|BossKills|ItemsGained|Stats\\.Kills|EnemyKilled"}
```
</details>

<details><summary>工具调用：grep</summary>

```json
{"path": "E:\\Unity\\Project01\\Roge\\Rougelike\\tools\\ModelHarness\\Tests", "pattern": "Kills|score|Settle"}
```
</details>

<details><summary>工具结果：grep</summary>

```text
Found 13 matches

Roge\Rougelike\Assets\Model\Levels\TurnEngine.cs
Line 11:         public readonly bool EnemyKilled;
Line 27:             EnemyKilled = enemyKilled;

Roge\Rougelike\Assets\Game\GameDebugSurface.cs
Line 43:                         ["killed"] = result.EnemyKilled,
Line 58:                         ["killed"] = result.EnemyKilled,

Roge\Rougelike\Assets\Game\CombatSession.cs
Line 56:             if (result.EnemyKilled) Stats.Kills++;

Roge\Rougelike\Assets\Model\Runs\RunStats.cs
Line 9:         public int EliteKills;
Line 10:         public int BossKills;
Line 11:         public int ItemsGained;
Line 20:             => Kills * 1 + EliteKills * 5 + BossKills * 20 + LevelsCleared * 10 + RemainingSegments * 2;
Line 27:                 ["eliteKills"] = EliteKills,
Line 28:                 ["bossKills"] = BossKills,
Line 29:                 ["itemsGained"] = ItemsGained,

Roge\Rougelike\Assets\Model\Runs\CombatSimulator.cs
Line 83:                         if (result.EnemyKilled) kills++;
```
</details>

<details><summary>工具结果：grep</summary>

```text
Found 9 matches

Roge\Rougelike\tools\ModelHarness\Tests\SaveTests.cs
Line 107:                     storage.Write("profile", "{\"version\":1,\"data\":{\"score\":7}}");
Line 111:                     if (migrated.Data.GetInt("score") != 7) return "score lost in migration";
Line 114:                     service.Save("profile", new JsonObject { ["score"] = 9, ["runs"] = 3 });
Line 116:                     if (reloaded.Data.GetInt("score") != 9) return "saved score did not reload";

Roge\Rougelike\tools\ModelHarness\Tests\ProgressionTests.cs
Line 59:             Check("stats.score-and-settlement", () =>
Line 61:                 var stats = new RunStats { Kills = 3, EliteKills = 1, BossKills = 1, LevelsCleared = 2, RemainingSegments = 3 };
Line 62:                 if (stats.ComputeScore() != 54) return $"score {stats.ComputeScore()}";
Line 63:                 var alive = RunSettlement.From(stats, survived: true);
Line 64:                 var dead = RunSettlement.From(stats, survived: false);
```
</details>

## 助手 · 2026-12-06 01:02:46

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Assets\\Screens\\CombatView.cs"}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Packages\\com.rougelike.core\\Runtime\\Save\\SaveService.cs"}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Packages\\com.rougelike.core\\Unity\\Diagnostics\\DebugHttpServer.cs"}
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Assets\Screens\CombatView.cs</path>
<type>file</type>
<content>
1: using System;
2: using System.Collections.Generic;
3: using System.IO;
4: using Rougelike.Core.I18n;
5: using Rougelike.Core.Unity;
6: using Rougelike.Model;
7: using UnityEngine;
8: 
9: namespace Rougelike.Screens
10: {
11:     /// <summary>
12:     /// 战斗画面的编排者：把棋盘、角色动画、敌人血条、一次性战斗反馈、
13:     /// 圆形蒙版和开场提示组合在一起，并对 GameBootstrap 暴露稳定的公开 API。
14:     /// </summary>
15:     public sealed class CombatView : MonoBehaviour
16:     {
17:         private readonly BoardRenderer _board = new BoardRenderer();
18:         private readonly ActorAnimator _actors = new ActorAnimator();
19:         private readonly ActorHealthBar _health = new ActorHealthBar();
20:         private readonly CombatEffects _effects = new CombatEffects();
21:         private readonly IrisTransition _iris = new IrisTransition();
22:         private readonly StartPrompt _prompt = new StartPrompt();
23: 
24:         private int _width;
25:         private int _height;
26:         private Palette _palette;
27: 
28:         /// <summary>最近一次 Render 的只读状态，PlayEvents 用它把事件映射到精灵与格子。</summary>
29:         private RunState _run;
30: 
31:         /// <summary>移动 / 攻击 / 受击 / 弹道任何一项还在播放（用于缓存下一次输入）。</summary>
32:         public bool IsAnimating => _actors.IsAnimating || _effects.IsAnimating;
33: 
34:         public static CombatView Create(Transform parent, RunState run, Palette palette, SpriteLibrary library,
35:             Localization localization = null)
36:         {
37:             var go = new GameObject("CombatView");
38:             if (parent != null) go.transform.SetParent(parent, false);
39:             var view = go.AddComponent<CombatView>();
40:             view.Build(run.Board.Columns, run.Board.R
... [truncated 4707 chars]
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Packages\com.rougelike.core\Runtime\Save\SaveService.cs</path>
<type>file</type>
<content>
1: using System;
2: using System.Collections.Generic;
3: using Rougelike.Core.Json;
4: using J = Rougelike.Core.Json.Json;
5: 
6: namespace Rougelike.Core.Save
7: {
8:     /// <summary>原始槽位存储。Unity 实现把数据落在磁盘上；测试使用临时目录。</summary>
9:     public interface ISaveStorage
10:     {
11:         bool Exists(string slot);
12:         string Read(string slot);
13:         void Write(string slot, string contents);
14:         void Delete(string slot);
15:         string DescribeLocation(string slot);
16:     }
17: 
18:     /// <summary>存档载荷的一次向前迁移。版本号是唯一的事实来源。</summary>
19:     public interface ISaveMigration
20:     {
21:         int FromVersion { get; }
22:         JsonObject Apply(JsonObject payload);
23:     }
24: 
25:     public sealed class SaveDocument
26:     {
27:         public int Version;
28:         public JsonObject Data;
29:         public DateTime SavedAtUtc;
30:     }
31: 
32:     /// <summary>
33:     /// 带版本号的 JSON 存档槽位。任何从磁盘读取的载荷都会在游戏看到它之前
34:     /// 迁移到当前版本；无法迁移的载荷会被拒绝，而不是静默加载一个只迁移了
35:     /// 一半的对象。
36:     /// </summary>
37:     public sealed class SaveService
38:     {
39:         private readonly ISaveStorage _storage;
40:         private readonly int _currentVersion;
41:         private readonly Dictionary<int, ISaveMigration> _migrations = new Dictionary<int, ISaveMigration>();
42: 
43:         public SaveService(ISaveStorage storage, int currentVersion, IEnumerable<ISaveMigration> migrations = null)
44:         {
45:             _storage = storage ?? throw new ArgumentNullException(nameof(storage));
46:             _currentVersion = currentVersion;
47:             if (migrations != null)
48:                 foreach (var m i
... [truncated 3035 chars]
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Packages\com.rougelike.core\Unity\Diagnostics\DebugHttpServer.cs</path>
<type>file</type>
<content>
1: #if UNITY_EDITOR || DEVELOPMENT_BUILD
2: using System;
3: using System.Collections.Concurrent;
4: using System.IO;
5: using System.Net;
6: using System.Text;
7: using System.Threading;
8: using Rougelike.Core.Diagnostics;
9: using Rougelike.Core.Json;
10: using J = Rougelike.Core.Json.Json;
11: using Rougelike.Core.Platform;
12: 
13: namespace Rougelike.Core.Unity.Diagnostics
14: {
15:     /// <summary>
16:     /// 仅监听回环地址的调试端点，供工具与 Agent 使用，代替点击窗口。
17:     /// 端点：GET /state、POST /action、GET /shot、POST /quit、GET /pid、GET /。
18:     /// 请求在后台线程上应答；任何涉及游戏的操作都通过 Pump() 编组到
19:     /// 主线程，宿主每帧调用一次 Pump()。
20:     /// 上面的 #if 会把本类排除在发行构建之外。
21:     /// </summary>
22:     public sealed class DebugHttpServer : IDisposable
23:     {
24:         private const int FirstPort = 8787;
25:         private const int LastPort = 8836;
26: 
27:         private readonly IDebugSurface _surface;
28:         private readonly IPlatform _platform;
29:         private readonly int _desiredPort;
30:         private readonly ConcurrentQueue<Call> _calls = new ConcurrentQueue<Call>();
31: 
32:         private HttpListener _listener;
33:         private Thread _thread;
34:         private volatile bool _running;
35: 
36:         public DebugHttpServer(IDebugSurface surface, IPlatform platform, int port = 0)
37:         {
38:             _surface = surface ?? throw new ArgumentNullException(nameof(surface));
39:             _platform = platform ?? throw new ArgumentNullException(nameof(platform));
40:             _desiredPort = port;
41:         }
42: 
43:         public int Port { get; private set; }
44:         public string Endpoint => $"http://127.0.0.1:
... [truncated 10938 chars]
```
</details>

## 助手 · 2026-12-06 01:02:49

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Packages\\com.rougelike.core\\Runtime\\Save\\FileSaveStorage.cs"}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\tools\\ModelHarness\\SelfTest.cs"}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Packages\\com.rougelike.core\\Runtime\\I18n\\Localization.cs"}
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Packages\com.rougelike.core\Runtime\Save\FileSaveStorage.cs</path>
<type>file</type>
<content>
1: using System;
2: using System.IO;
3: using System.Text;
4: using Rougelike.Core.Save;
5: 
6: namespace Rougelike.Core.Save
7: {
8:     /// <summary>一个槽位一个文件的存储，写入是原子的（临时文件 + 替换），因此崩溃也不会截断存档。</summary>
9:     public sealed class FileSaveStorage : ISaveStorage
10:     {
11:         private readonly string _root;
12: 
13:         public FileSaveStorage(string root)
14:         {
15:             if (string.IsNullOrEmpty(root)) throw new ArgumentException("root must be set", nameof(root));
16:             _root = root;
17:             Directory.CreateDirectory(_root);
18:         }
19: 
20:         public string DescribeLocation(string slot) => Path.Combine(_root, FileName(slot));
21: 
22:         public bool Exists(string slot) => File.Exists(DescribeLocation(slot));
23: 
24:         public string Read(string slot) => File.ReadAllText(DescribeLocation(slot), Encoding.UTF8);
25: 
26:         public void Write(string slot, string contents)
27:         {
28:             var path = DescribeLocation(slot);
29:             var tmp = path + ".tmp";
30:             File.WriteAllText(tmp, contents ?? string.Empty, Encoding.UTF8);
31:             if (File.Exists(path)) File.Delete(path);
32:             File.Move(tmp, path);
33:         }
34: 
35:         public void Delete(string slot)
36:         {
37:             var path = DescribeLocation(slot);
38:             if (File.Exists(path)) File.Delete(path);
39:         }
40: 
41:         private static string FileName(string slot)
42:         {
43:             if (string.IsNullOrWhiteSpace(slot)) throw new ArgumentException("slot must be set", nameof(slot));
44:             var safe = new StringBui
... [truncated 262 chars]
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\SelfTest.cs</path>
<type>file</type>
<content>
1: using System;
2: using System.Collections.Generic;
3: using System.IO;
4: using System.Text;
5: using Rougelike.Core.Assets;
6: using Rougelike.Core.I18n;
7: using Rougelike.Core.Json;
8: using Rougelike.Core.Save;
9: using Rougelike.Model;
10: using Rougelike.Model.Ai;
11: using Rougelike.Model.Content;
12: using J = Rougelike.Core.Json.Json;
13: 
14: namespace Rougelike.ModelHarness
15: {
16:     /// <summary>
17:     /// 无头自检。它们调用真实的 Model 与 Core 代码路径（绝不另写一份实现），
18:     /// 所以这里通过就意味着游戏的规则通过，而不是某个副本通过。
19:     /// 任一测试失败时退出码非零。
20:     /// </summary>
21:     public static partial class SelfTest
22:     {
23:         private static int _passed;
24:         private static string _contentRootForTests;
25:         private static int _failed;
26: 
27:         public static int Run(string contentRoot, string sourceRoot)
28:         {
29:             _contentRootForTests = contentRoot;
30:             Console.WriteLine("selftest: rules, save, i18n, json, content");
31: 
32:             RngTests();
33:             CombatTests();
34:             WaitTests();
35:             ActorTests();
36:             SnakeBodyTests();
37:             BodyRegenTests();
38:             WeaponTests();
39:             WeaponAttackTests();
40:             EnemyTests();
41:             LevelDataTests();
42:             ProgressionTests();
43:             CharacterTests();
44:             ShopTests();
45:             EquipmentTests();
46:             TravelAndPickupTests();
47:             ItemTests();
48:             ItemPlacementTests();
49:             PortalTests();
50:             BossTests();
51:             AiTests();
52:             EnemyTargetingTests();
53:             CombatRhyt
... [truncated 2664 chars]
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\Packages\com.rougelike.core\Runtime\I18n\Localization.cs</path>
<type>file</type>
<content>
1: using System;
2: using System.Collections.Generic;
3: using System.Globalization;
4: using System.Text;
5: 
6: namespace Rougelike.Core.I18n
7: {
8:     /// <summary>支持引号处理的 CSV 读取器，用于 ui.csv 翻译表。</summary>
9:     public static class CsvTable
10:     {
11:         public static List<string[]> Parse(string text)
12:         {
13:             var rows = new List<string[]>();
14:             if (string.IsNullOrEmpty(text)) return rows;
15: 
16:             var row = new List<string>();
17:             var field = new StringBuilder();
18:             var inQuotes = false;
19: 
20:             for (var i = 0; i < text.Length; i++)
21:             {
22:                 var c = text[i];
23:                 if (inQuotes)
24:                 {
25:                     if (c == '"')
26:                     {
27:                         if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
28:                         else inQuotes = false;
29:                     }
30:                     else field.Append(c);
31:                     continue;
32:                 }
33: 
34:                 switch (c)
35:                 {
36:                     case '"': inQuotes = true; break;
37:                     case ',': row.Add(field.ToString()); field.Clear(); break;
38:                     case '\r': break;
39:                     case '\n':
40:                         row.Add(field.ToString()); field.Clear();
41:                         rows.Add(row.ToArray());
42:                         row.Clear();
43:                         break;
44:                     default: field.Append(c); break;
45:                 }
46:             }
47
... [truncated 4466 chars]
```
</details>

## 助手 · 2026-12-06 01:02:53

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\nWrite-Output \"=== deaths / ElapsedSeconds 使用点 ===\"\nGet-ChildItem $root\\Assets,$root\\Packages,$root\\tools -Recurse -Filter *.cs -File | Where-Object { $_.FullName -notmatch '\\\\obj\\\\' } |\n  Select-String -Pattern 'deaths|ElapsedSeconds' | ForEach-Object { \"{0}:{1}: {2}\" -f $_.Filename, $_.LineNumber, $_.Line.Trim() }\nWrite-Output \"=== 疑似死代码 ===\"\nforeach ($sym in 'SideDirections','DirectionToward','TryGetNearestAt','OccupiedCells','Trace\\(') {\n  $hits = Get-ChildItem $root\\Assets,$root\\Packages,$root\\tools -Recurse -Filter *.cs -File | Where-Object { $_.FullName -notmatch '\\\\obj\\\\' } | Select-String -Pattern $sym\n  Write-Output (\"--- \" + $sym + \" : \" + $hits.Count + \" 处\")\n  $hits | ForEach-Object { \"    {0}:{1}\" -f $_.Filename, $_.LineNumber }\n}", "description": "Check unused fields and dead code"}
```
</details>

<details><summary>工具调用：grep</summary>

```json
{"path": "E:\\Unity\\Project01\\Roge\\Rougelike\\Assets\\Model\\Units\\UnitDatabase.cs", "pattern": "hp|Hp|error|Validate"}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
=== deaths / ElapsedSeconds 使用点 ===
GameBootstrap.cs:385: Profile["deaths"] = Profile.GetInt("deaths", 0) + 1;
GameBootstrap.cs:412: ["deaths"] = 0,
CombatSimulator.cs:15: public int Deaths;
CombatSimulator.cs:35: ["deaths"] = Deaths,
CombatSimulator.cs:116: if (died) report.Deaths++;
RunStats.cs:14: public double ElapsedSeconds;
RunStats.cs:32: ["elapsedSeconds"] = ElapsedSeconds,
Program.cs:258: Console.WriteLine($"  deaths: {report.Deaths}   total kills: {report.Kills}");
RulesTests.cs:157: Check("body.compaction-multiple-deaths", () =>
=== 疑似死代码 ===
--- SideDirections : 1 处
    WeaponPhase.cs:103
--- DirectionToward : 1 处
    TurnEngine.cs:218
--- TryGetNearestAt : 1 处
    SnakeBody.cs:51
--- OccupiedCells : 2 处
    SnakeBody.cs:117
    RulesTests.cs:152
--- Trace\( : 2 处
    EnemyTargeting.cs:98
    BulletResolver.cs:14
```
</details>

<details><summary>工具结果：grep</summary>

```text
Found 11 matches

Roge\Rougelike\Assets\Model\Units\UnitDatabase.cs
Line 14:         public int? Hp;
Line 28:         public string Validate(BehaviorLibrary behaviors)
Line 31:             if (Hp.HasValue && Hp.Value < 1) return $"units.json: '{Id}' hp must be >= 1";
Line 54:         public static UnitDatabase Load(string json, BehaviorLibrary behaviors, out string error)
Line 56:             error = null;
Line 65:                 error = $"units.json: {ex.Message}";
Line 71:                 error = "units.json: missing 'units' array";
Line 88:                 if (obj.ContainsKey("hp")) def.Hp = obj.GetInt("hp", 0);
Line 91:                 var invalid = def.Validate(behaviors);
Line 94:                     error = invalid;
Line 99:                     error = $"units.json: duplicate unit id '{def.Id}'";
```
</details>

## 助手 · 2026-12-06 01:02:58

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\nWrite-Output \"=== Model 里的引擎/平台宏（应为 0）===\"\n(Get-ChildItem \"$root\\Assets\\Model\" -Recurse -Filter *.cs | Select-String -Pattern 'UNITY_EDITOR|DEVELOPMENT_BUILD|UnityEngine').Count\nWrite-Output \"=== Screens/Game 里的中文字面量（疑似写死文案）===\"\nGet-ChildItem $root\\Assets\\Screens,$root\\Assets\\Game -Recurse -Filter *.cs |\n  Select-String -Pattern '\"[^\"]*[\\u4e00-\\u9fa5][^\"]*\"' |\n  ForEach-Object { \"{0}:{1}: {2}\" -f $_.Filename, $_.LineNumber, $_.Line.Trim() } | Select-Object -First 20\nWrite-Output \"=== 名字里带 Fallback/默认值的硬编码数值（Model）===\"\nGet-ChildItem \"$root\\Assets\\Model\" -Recurse -Filter *.cs |\n  Select-String -Pattern '\\?\\? \\d|: \\d+f;|\\? 8f|\\?\\? 1\\.0' |\n  ForEach-Object { \"{0}:{1}: {2}\" -f $_.Filename, $_.LineNumber, $_.Line.Trim() } | Select-Object -First 20", "description": "Check layering rules and hardcoded literals"}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
=== Model 里的引擎/平台宏（应为 0）===
1
=== Screens/Game 里的中文字面量（疑似写死文案）===
ActorHealthBar.cs:19: /// <summary>动画层里的精灵 id（蛇头是 "head"，身体节是稳定 id 如 "body3"）。</summary>
=== 名字里带 Fallback/默认值的硬编码数值（Model）===
EnvironmentPhase.cs:89: enemy.ChargeRemaining = _run.Combat?.EnemyChargeTurns ?? 1;
LevelBuilder.cs:60: Size = Math.Max(1, unit?.Size ?? 1),
LevelBuilder.cs:62: MoveSpeed = unit?.MoveSpeed ?? 1.0,
LevelBuilder.cs:63: Recovery = unit?.Recovery ?? 0
PlayerPhase.cs:125: var segmentHp = _run.Combat != null ? _run.Combat.SegmentHp : 8f;
TurnEngine.cs:162: if (killedCount > 0) _run.RunGold += killedCount * (_run.Combat?.EnemyGold ?? 0);
RunState.cs:103: var move = Combat != null ? Combat.PlayerMove : 1f;
RunStats.cs:48: var score = stats?.ComputeScore() ?? 0;
Shop.cs:56: error = $"{offer.Id} costs {offer.Price}, have {stats?.RunGold ?? 0}";
```
</details>

## 助手 · 2026-12-06 01:02:59

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\nGet-ChildItem \"$root\\Assets\\Model\" -Recurse -Filter *.cs | Select-String -Pattern 'UNITY_EDITOR|DEVELOPMENT_BUILD|UnityEngine' | ForEach-Object { \"{0}:{1}: {2}\" -f $_.Filename, $_.LineNumber, $_.Line.Trim() }\nWrite-Output \"=== PurityTest 实现 ===\"\nGet-ChildItem \"$root\\tools\\ModelHarness\" -Recurse -Filter *.cs | Select-String -Pattern 'PurityTest' -Context 0,18 | ForEach-Object { $_.ToString() }", "description": "Inspect the Model purity hit and purity test"}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
RandomSource.cs:7: /// 命令行里都能精确复现同一局。Model 内绝不使用 UnityEngine.Random。
=== PurityTest 实现 ===
> E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\SelfTest.cs:61:            PurityTest(sourceRoot);
  E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\SelfTest.cs:62:
  E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\SelfTest.cs:63:            Console.WriteLine(_failed == 0
  E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\SelfTest.cs:64:                ? $"SELFTEST PASSED {_passed}"
  E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\SelfTest.cs:65:                : $"SELFTEST FAILED {_failed} (passed {_passed})");
  E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\SelfTest.cs:66:            return _failed == 0 ? 0 : 1;
  E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\SelfTest.cs:67:        }
  E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\SelfTest.cs:68:
  E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\SelfTest.cs:69:
  E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\SelfTest.cs:70:
  E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\SelfTest.cs:71:
  E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\SelfTest.cs:72:
  E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\SelfTest.cs:73:
  E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\SelfTest.cs:74:
  E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\SelfTest.cs:75:
  E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\SelfTest.cs:76:
  E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\SelfTest.cs:77:
  E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\SelfTest.cs:78:
  E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\SelfTest.cs:79:
> E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\Tests\SaveTests.cs:21:        private static 
... [truncated 2334 chars]
```
</details>

## 助手 · 2026-12-06 01:03:02

<details><summary>工具调用：pwsh</summary>

```json
{"command": "cd \"E:\\Unity\\Project01\\Roge\\Rougelike\"\n& .\\tools\\run-game.ps1 --check 2>&1 | Select-Object -Last 5\nWrite-Output \"CHECK_EXIT=$LASTEXITCODE\"", "description": "Re-test the documented check entry point", "timeoutMs": 180000}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\tools\\ModelHarness\\Program.cs", "limit": 80}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
progression: format OK (catalog not wired yet)
TUNING OK (7 tables, 14 rows)
[stderr]
dotnet.exe : MSBuild 服务器不可用: 在超时时间内无法连接到服务器；服务器可能启动失败。回退到进程内生成。
所在位置 E:\Unity\Project01\Roge\Rougelike\tools\run-game.ps1:67 字符: 5
+     & dotnet build $cliProj -v q --nologo | Out-Null
+     ~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    + CategoryInfo          : NotSpecified: (MSBuild 服务器不可用:...能启动失败。回退到进程内生成。:String) [], RemoteException
    + FullyQualifiedErrorId : NativeCommandError
 
[exit code: 1]
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\Program.cs</path>
<type>file</type>
<content>
1: using System;
2: using System.Collections.Generic;
3: using System.IO;
4: using System.Linq;
5: using System.Text.RegularExpressions;
6: using Rougelike.Core.I18n;
7: using Rougelike.Model;
8: using Rougelike.Model.Content;
9: 
10: namespace Rougelike.ModelHarness
11: {
12:     /// <summary>
13:     /// Model 的无头入口：数据检查、批量模拟和脚本化试玩。
14:     /// 它编译的是 Unity 所编译的同一批 Model 源码，所以这里的检查失败
15:     /// 就是游戏本体的失败，而不是某个副本的失败。
16:     /// </summary>
17:     public static class Program
18:     {
19:         private static string _contentRoot = "Content";
20:         private static string _sourceRoot = ".";
21:         private static int _runs = 200;
22:         private static int _seed = 12345;
23:         private static int _turns = 60;
24:         private static bool _json;
25: 
26:         public static int Main(string[] args)
27:         {
28:             string mode;
29:             try
30:             {
31:                 mode = ParseArgs(args);
32:             }
33:             catch (ArgumentException ex)
34:             {
35:                 Console.Error.WriteLine($"argument error: {ex.Message}");
36:                 PrintUsage();
37:                 return 2;
38:             }
39: 
40:             try
41:             {
42:                 switch (mode)
43:                 {
44:                     case "check": return Check();
45:                     case "simulate": return Simulate();
46:                     case "play": return Play();
47:                     case "selftest": return SelfTest.Run(_contentRoot, _sourceRoot);
48:                 case "validate": return ValidateContent();
49:                     default:
50:                         PrintUsage();
51:  
... [truncated 1458 chars]
```
</details>

## 助手 · 2026-12-06 01:03:11

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\nWrite-Output \"=== 每个测试文件的检查条数 ===\"\nGet-ChildItem \"$root\\tools\\ModelHarness\\Tests\" -Filter *.cs | ForEach-Object {\n  [pscustomobject]@{ File=$_.Name; Checks=(Select-String -Path $_.FullName -Pattern 'Check\\(\"').Count; Lines=(Get-Content $_.FullName | Measure-Object -Line).Lines }\n} | Sort-Object Checks -Descending | Format-Table -AutoSize\nWrite-Output \"=== csproj 编译设置 ===\"\nGet-Content \"$root\\tools\\ModelHarness\\ModelHarness.csproj\"\nWrite-Output \"=== TurnEngine 分部类总行数 ===\"\n$parts = 'TurnEngine.cs','PlayerPhase.cs','EnvironmentPhase.cs','WeaponPhase.cs'\n($parts | ForEach-Object { (Get-Content \"$root\\Assets\\Model\\Levels\\$_\" | Measure-Object -Line).Lines } | Measure-Object -Sum).Sum", "description": "Measure test distribution and compile settings"}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
=== 每个测试文件的检查条数 ===

File                   Checks Lines
----                   ------ -----
RulesTests.cs              42   638
LevelTests.cs              23   394
CharacterTests.cs          13   373
ProgressionTests.cs        11   141
AiTests.cs                 11   173
CombatRhythmTests.cs        9   295
SaveTests.cs                7   115
EnemyTargetingTests.cs      6   152
WeaponAttackTests.cs        4   111
SessionTests.cs             4   134


=== csproj 编译设置 ===
<!-- 纭害鏉燂細鏈伐绋嬪彧缂栬瘧 Model/ 涓嬬殑绾?C# 鏂囦欢锛屼笉寰楀寘鍚?Game/ 鎴?Screens/銆?-->
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>disable</Nullable>
    <LangVersion>9.0</LangVersion>
    <AssemblyName>Rougelike.ModelHarness</AssemblyName>
    <RootNamespace>Rougelike.ModelHarness</RootNamespace>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <InvariantGlobalization>true</InvariantGlobalization>
    <NuGetAudit>false</NuGetAudit>
  </PropertyGroup>

  <ItemGroup>
    <!-- The Model and the engine-free half of the shared layer are compiled from the
         Unity project itself, so the CLI can never drift from what the game runs. -->
    <Compile Include="../../Assets/Model/**/*.cs" LinkBase="Model" />
    <Compile Include="../../Packages/com.rougelike.core/Runtime/**/*.cs" LinkBase="Core" />
    <Compile Include="*.cs" />
    <Compile Include="Tests/**/*.cs" LinkBase="Tests" />
  </ItemGroup>

</Project>
=== TurnEngine 分部类总行数 ===
668
```
</details>

## 助手 · 2026-12-06 01:03:16

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\tools\\ModelHarness\\Tests\\SessionTests.cs"}
```
</details>

<details><summary>工具调用：read</summary>

```json
{"file_path": "E:\\Unity\\Project01\\Roge\\Rougelike\\tools\\ModelHarness\\ModelHarness.csproj", "limit": 3}
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\Tests\SessionTests.cs</path>
<type>file</type>
<content>
1: using System;
2: using Rougelike.Model;
3: using Rougelike.Model.Content;
4: 
5: namespace Rougelike.ModelHarness
6: {
7:     public static partial class SelfTest
8:     {
9:         /// <summary>
10:         /// 跨关携带规则全部在 Model 层验证：不构造 CombatSession、不编译任何 Game 代码，
11:         /// 直接检查 RunCarry 的拍快照、归一化与按新出生点重建。
12:         /// </summary>
13:         private static void SessionTests()
14:         {
15:             Check("carry.capture-takes-hp-length-equipment", () =>
16:             {
17:                 // 快照的字段：蛇头 HP、总长度（头 + 节）、每节装备 id。
18:                 var body = new SnakeBody(new[]
19:                 {
20:                     new Segment(default, Direction.Right, 10f, "eq_spikes"),
21:                     new Segment(default, Direction.Right, 10f),
22:                     new Segment(default, Direction.Right, 10f, "eq_plate")
23:                 });
24:                 var player = new Actor("player", ActorKind.Player, default, 12, 2, 1, body);
25:                 var carry = RunCarry.Capture(player);
26: 
27:                 if (carry.Hp != 12) return $"hp {carry.Hp}, expected 12";
28:                 if (carry.BodyLength != 4) return $"body length {carry.BodyLength}, expected 4 (head + 3 segments)";
29:                 if (carry.Equipment.Count != 3) return $"equipment count {carry.Equipment.Count}, expected 3";
30:                 if (carry.Equipment[0] != "eq_spikes")
31:                     return $"segment 0 equipment '{carry.Equipment[0]}', expected eq_spikes";
32:                 if (carry.Equipment[1] != null)
33:                     return $"segment 1 equipment '{carry.Equipment[1]}', expected null";
34:                 if (carry.Equi
... [truncated 8256 chars]
```
</details>

<details><summary>工具结果：read</summary>

```text
<path>E:\Unity\Project01\Roge\Rougelike\tools\ModelHarness\ModelHarness.csproj</path>
<type>file</type>
<content>
1: <!-- 硬约束：本工程只编译 Model/ 下的纯 C# 文件，不得包含 Game/ 或 Screens/。 -->
2: <Project Sdk="Microsoft.NET.Sdk">
3: 

(Showing lines 1-3 of 25. Use offset=4 to continue.)
</content>
```
</details>

## 助手 · 2026-12-06 01:03:20

<details><summary>工具调用：pwsh</summary>

```json
{"command": "$root=\"E:\\Unity\\Project01\\Roge\\Rougelike\"\nWrite-Output \"=== _overlay 生命周期 ===\"\nSelect-String -Path \"$root\\Assets\\Game\\GameBootstrap.cs\" -Pattern '_overlay' | ForEach-Object { \"{0}: {1}\" -f $_.LineNumber, $_.Line.Trim() }\nWrite-Output \"=== CombatOverlay.Create ===\"\nSelect-String -Path \"$root\\Assets\\Screens\\CombatOverlay.cs\" -Pattern 'static CombatOverlay Create|new GameObject' -Context 0,3 | ForEach-Object { $_.ToString() }", "description": "Verify overlay lifecycle and leak"}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
=== _overlay 生命周期 ===
28: private CombatOverlay _overlay;
30: private string _overlayMode = string.Empty;
139: _overlay = CombatOverlay.Create(transform, Session.Run.Board.Rows, Palette);
189: _overlay?.Show(OverlayText.Ending(Session.EndingKey, Session.Stats, settlement, Localization));
232: _overlayMode = "shop";
233: _overlay?.Show(OverlayText.Shop(Session.Shop, Session.Stats, Localization));
238: _overlayMode = "meta";
239: _overlay?.Show(OverlayText.Meta(Meta, Content.Progression, Localization));
244: _overlayMode = string.Empty;
245: _overlay?.Show(null);
252: if (ok && _overlayMode == "shop") ShowShop();
325: if (keyboard.tabKey.wasPressedThisFrame) { if (_overlayMode == "shop") HideOverlay(); else ShowShop(); }
326: if (keyboard.mKey.wasPressedThisFrame) { if (_overlayMode == "meta") HideOverlay(); else ShowMeta(); }
328: if (_overlayMode == "shop")
346: !string.IsNullOrEmpty(_overlayMode))
=== CombatOverlay.Create ===
> E:\Unity\Project01\Roge\Rougelike\Assets\Screens\CombatOverlay.cs:10:        public static CombatOverlay Create(Transform parent, int rows, Palette palette)
  E:\Unity\Project01\Roge\Rougelike\Assets\Screens\CombatOverlay.cs:11:        {
> E:\Unity\Project01\Roge\Rougelike\Assets\Screens\CombatOverlay.cs:12:            var go = new GameObject("CombatOverlay");
  E:\Unity\Project01\Roge\Rougelike\Assets\Screens\CombatOverlay.cs:13:            if (parent != null) go.transform.SetParent(parent, false);
  E:\Unity\Project01\Roge\Rougelike\Assets\Screens\CombatOverlay.cs:14:            var overlay = go.AddComponent<CombatOverlay>();
  E:\Unity\Project01\Roge\Rougelike\Assets\Screens\CombatOverlay.cs:15:            overlay.Build(rows, palette);
> E:\Unity\Project01\Roge\Rougelike\Assets\Screens\CombatOverlay.cs:23:            va
... [truncated 380 chars]
```
</details>

## 助手 · 2026-12-06 01:03:27

<details><summary>工具调用：pwsh</summary>

```json
{"command": "cd \"E:\\Unity\\Project01\\Roge\\Rougelike\"\n$env:DOTNET_CLI_USE_MSBUILD_SERVER=0; $env:MSBUILDDISABLENODEREUSE=1\n& dotnet build .\\tools\\ModelHarness\\ModelHarness.csproj -v q --nologo 2>&1 | Select-Object -Last 2\n& .\\tools\\run-game.ps1 --selftest --no-build 2>&1 | Select-Object -Last 2\n& .\\tools\\run-game.ps1 --simulate --runs 50 --no-build 2>&1 | Select-Object -Last 7", "description": "Build and run current selftest and simulation", "timeoutMs": 300000}
```
</details>

<details><summary>工具结果：pwsh</summary>

```text
已用时间 00:00:00.78
  PASS model.no-engine-references
SELFTEST PASSED 130
simulate: 50 runs, seed 12345..12394
  avg levels: 7.00 / 10   max level: 7
  skill skill.move: 4200
  skill skill.charge: 1850
  bt substream base seed: 12345
  avg kills: 13.00   avg turns: 133.00
  deaths: 50   total kills: 650
```
</details>

## 助手 · 2026-12-06 01:03:46

读完了当前版本（95 个 C# 文件 / 11,486 行，HEAD `23d4edc`，自检实测 **130 条全过**）。下面按"值得保留的"和"该还的债"分开说。

---

## 一、总评

**骨架是 A 级的，接线层是 C 级的。**

这个项目最稀缺的地方不是代码写得多好，而是**约束是真的能执行的**：分层靠 asmdef 编译期强制，检查靠同一份源文件编两遍，数值改 CSV 有漂移检查。这套东西比同等体量（1 万行）的项目领先不少。

但问题恰好集中在一个地方：**所有"把 Model 接到游戏上"的代码（`Assets/Game/`，816 行）没有任何自动覆盖**。而这层已经攒了 3 个真 bug。所谓"体检 130 条全绿"在接线层是空转。

| 维度 | 评分 | 说明 |
|---|---|---|
| 分层与依赖 | **A** | `noEngineReferences` + 同源双编译，想违规得先改编译配置 |
| Model 可读性 | **B+** | 五阶段拆分清晰，但命名/缩进有批量改动的痕迹 |
| 数据驱动 | **A-** | CSV↔JSON 双向 + `-Verify`，但双校验路径并存 |
| 可验证性 | **A-（Model）/ 近零（Game）** | 130 条全打 Model；组合根零覆盖 |
| 性能 | **B-** | 回合内分配与自家规范冲突 |
| 代码卫生 | **C+** | 死代码、注释漂移、463 行文件破自家 400 行规则 |
| 文档同步 | **B-** | AGENTS 写 125 条，实际 130；architecture.md 仍是重构前路径 |

---

## 二、值得留住的设计（5 条）

1. **编译期分层，不靠自觉。** `Rougelike.Model.asmdef` 设 `noEngineReferences`，再让 `ModelHarness.csproj` 用 `<Compile Include="../../Assets/Model/**/*.cs">` 链接同一批文件。所以"逻辑能脱离 Unity 跑"不是承诺，是构建事实；`--check/--simulate` 秒级、跑的是真代码。这是整个项目最有价值的一条。

2. **检查是真代码，不是副本。** 130 条分布在 10 个域文件里，`SessionTests` 明确写了"不构造 CombatSession、直接验 RunCarry"。`test-checks.ps1` 还做反向验证（改坏→报错→改回）。这套纪律在商业项目里都不常见。

3. **调试接口写得老练。** `DebugHttpServer` 不只做了"只监听 127.0.0.1"，还拒绝带 `Origin` 的请求（防浏览器 CSRF）、请求线程只入队、主线程 `Pump()` 消费、超时报错而不是挂死、整个文件包在 `#if` 里发行版编掉。这几条是踩过坑才写得出来的。

4. **存档有版本纪律。** `SaveService` 拒绝 `version > current`（不静默降级），逐版本迁移，失败就报错而不是"迁移了一半照常用"。

5. **确定性可复现。** `SeededRandom`（SplitMix64）+ 固定邻居顺序的 BFS，`--simulate` 同 seed 结果完全一致。

---

## 三、真问题（按严重度）

### P0 — 会影响玩家数据的 bug

**1. 远程击杀不计入 `RunStats.Kills`，结算分数少算**

[CombatSession.cs:56](Roge/Rougelike/Assets/Game/CombatSession.cs#L56) 只认 `result.EnemyKilled`，而它只由玩家**撞击**动作产生（`TryPlayerAction` 里 `Killed`）。子弹击杀走的是 [WeaponPhase.cs:135-138](Roge/Rougelike/Assets/Model/Levels/WeaponPhase.cs#L135) —— 只 `Emit(Death)`，不回填 `EnemyKilled`。

```csharp
// CombatSession.Move —— 只有近战击杀会进统计
if (result.EnemyKilled) Stats.Kills++;
```

后果：拿远程武器玩，`Kills` 少计、`ComputeScore()` 偏低、`bestScore` 偏低。而金币是对的（结算阶段用 `aliveBefore - CountAlive()` 算存活差）。**同一件事有两套口径**——近战走标志位、金币走快照差。

**2. 通关被记成死亡**

[GameBootstrap.cs:385](Roge/Rougelike/Assets/Game/GameBootstrap.cs#L385) 在 `RecordRunEnd()` 里无条件 `deaths += 1`，而 `RecordRunEnd` 在**死亡**（`FinishTurn` 178 行）和**通关**（`ShowEnding` 188 行）两条路都会调。结果是打通 B5 之后存档里 `deaths` 也 +1，玩家看到的胜率永远是 0%。

顺带：`runs` 在两条路都 +1 是对的，`deaths` 不该跟。

**3. 文档里的头号验证命令在本机跑不完**

`.\tools\run-game.ps1 --check` 稳定断在 [run-game.ps1:67](Roge/Rougelike/tools/run-game.ps1#L67)：

```
dotnet.exe : MSBuild 服务器不可用... 回退到进程内生成。
+ & dotnet build $cliProj -v q --nologo | Out-Null
[exit code: 1]
```

`dotnet build` 的 stderr 告警被脚本的 `$ErrorActionPreference='Stop'` 当成终止错误，**内容检查根本没跑到**。`--no-build` 就正常。这条我复现了三次，不是偶发。

### P1 — 会丢数据的隐患

**4. 存档"原子写入"名不副实**

[FileSaveStorage.cs:31-32](Roge/Rougelike/Packages/com.rougelike.core/Runtime/Save/FileSaveStorage.cs#L31)：

```csharp
if (File.Exists(path)) File.Delete(path);
File.Move(tmp, path);
```

注释写"写入是原子的（临时文件 + 替换），因此崩溃也不会截断存档"。`Delete` 和 `Move` 之间有一个两个文件都不存在的窗口，此刻崩溃就是**存档直接消失**。应该用 `File.Replace` 或 `File.Move(tmp, path, overwrite: true)`。注释承诺了代码没做的事，比没注释更危险。

**5. 重开一局泄漏一个 GameObject**

`_overlay` 只在 [GameBootstrap.cs:139](Roge/Rougelike/Assets/Game/GameBootstrap.cs#L139) 创建，而 `StartRun` 里销毁的是 `_view`/`_hud`/`_hover`，**唯独不销毁 `_overlay`**。按 R 重开、通关后按 Enter 开新局，每次都多一个 `CombatOverlay` + 子 TextMesh 挂在场景里。`RebuildViews` 也不重建它，过完一关后 overlay 还用着上一关的 `rows`。

### P2 — 死字段与漂移

- `EliteKills` / `BossKills` / `ItemsGained`（[RunStats.cs:9-11](Roge/Rougelike/Assets/Model/Runs/RunStats.cs#L9)）**全仓库没有任何地方赋值**。于是 `ComputeScore()` 里 `EliteKills*5 + BossKills*20` 恒为 0 —— 打死 Boss 和打死小怪分数一样。
- `ElapsedSeconds`（同文件 14 行）只出现在 `ToJson`，从没赋值 —— GDD 要求的"通关时间统计"是空的。
- 死代码 3 处：`SideDirections`（WeaponPhase:103）、`DirectionToward`（TurnEngine:218）、`TryGetNearestAt`（SnakeBody:51），各自全仓库只有声明。
- 注释漂移：[BulletResolver.cs:7](Roge/Rougelike/Assets/Model/Weapons/BulletResolver.cs#L7) 还写着"以约 500 格/秒的速度横穿地图"，而实际规则是 10 格/回合，这条在 2026-12-05 就作废了。
- 缩进错乱：`Actor.cs` 93/101 行、`TurnEngine.cs` 217 行、`Program.cs` 48 行、`GameBootstrap.cs` 184 行（`public void ShowEnding()` 和 `{` 之间空了一行）。像是批量改注释时把行首缩进吃掉了。

---

## 四、结构性问题（比单个 bug 更值得处理）

**1. 组合根是验证盲区，而且正好是 bug 的栖息地。**
`ModelHarness.csproj` 只编 `Assets/Model/` + `Packages/*/Runtime/`，`Assets/Game/` 一行都不进来。这个取舍本身很聪明（纯逻辑才能无头跑），但代价是：**跨关携带、结算、存档、输入、视图生命周期全部只能靠人玩**。上面 P0-1 和 P0-2 全落在这个盲区里，不是巧合。

出路不是把 Unity 塞进测试，而是把 `CombatSession` 和 `RecordRunEnd` 这类逻辑抽成不依赖 UnityEngine 的类（`CombatSession` 其实已经只剩 `using Rougelike.Model`，把它挪进 `Model/` 就能进 harness）。

**2. `TurnEngine` 是 668 行（非空行）的 god class，`partial` 只是把行数藏起来了。**
四个分部（TurnEngine/PlayerPhase/EnvironmentPhase/WeaponPhase）合计约 815 行，共享 `_run` 和 `_events`。按 400 行规则逐文件看是合格的，但**决策、事件、结算、金币、开火全在一个类里**。这是"满足规则字面、不满足规则精神"的典型。真拆应该拆成协作对象（PlayerTurn / MonsterTurn / EnvironmentTurn / Settlement + 一个上下文），而不是同一个类的 4 个片段。

**3. 每回合分配，与自家规范正面冲突。**
`concept.md` 明写"Model 侧同样要避免每回合分配，实体用可复用的数组/池，别每次 new"。实际：

- [TurnEngine.cs:86](Roge/Rougelike/Assets/Model/Levels/TurnEngine.cs#L86) 每个动作 `_events = new List<CombatEvent>()`，[193 行](Roge/Rougelike/Assets/Model/Levels/TurnEngine.cs#L193) 再 `ToArray()` —— 每回合两次分配
- [EnvironmentPhase.cs:22](Roge/Rougelike/Assets/Model/Levels/EnvironmentPhase.cs#L22) `new List<string>(enemy.SkillCooldowns.Keys)` —— 每个敌人每回合一次，**字典为空也分配**
- `Pathfinder.FindPath` 每次调用重建 `HashSet` + `Dictionary` + `Queue`，而它是每个敌人每回合调一次

回合制游戏对 GC 不敏感，所以这不是"性能问题"，是**规范与实现不一致**——要么改代码，要么改文档，不能两边都当没看见。

**4. 两条校验路径并存。** `UnitDatabase.Validate` 和 `ContentValidator.Validate` 各校验一遍 units/levels 的同一批字段（前者查 `hp>=1`、后者查 `moveSpeed/recovery` 范围），同一个 JSON 被读两遍。`ContentValidator` 自己的注释也承认"旧校验仍在各自类里，后续逐步迁移"。规则迟早会漂。

**5. 编译设置很松。** `Nullable=disable`、没有 `TreatWarningsAsErrors`、没有分析器。11000 行全靠手写 null 检查，P0-2 那种"多写一行 if"的 bug 靠人眼防不住。

---

## 五、如果只做三件事

1. **把 `CombatSession` + 结算/存档记录搬进 Model 层**（它现在只依赖 Model），让"击杀计数、死亡判定、局外金币"能进 harness。这一条同时解决 P0-1、P0-2 的**不可测**问题。
2. **修 P0-1 / P0-2，各补一条检查**（按自家第 10 条：修 bug = 修 + 检查）。
3. **给 `run-game.ps1:67` 加 `2>&1` 或 `$PSNativeCommandUseErrorActionPreference=$false`**，让主验证入口在本机能完整跑通——否则前面所有检查都只是"我看着它绿过"。

做完这三件，这个项目的"纪律"才真正覆盖到它最脆弱的一层。其余的（死代码、注释漂移、god class）都是低成本清理，可以按砖慢慢还。

需要我做什么的话说明一下；按第 13 条，改代码我得派子 agent、自己只做验收。

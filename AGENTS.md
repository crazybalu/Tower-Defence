# AGENTS.md — 《山海灵阵》开发协作规范

> 本文件面向在本仓库工作的 AI 编码代理（及人类开发者）。
> 需求唯一口径：[游戏策划方案.md](./docs/游戏策划方案.md)（v0.2，下称"策划案"）。
> 与策划案冲突时，以策划案为准；策划案内部冲突时，以其"唯一口径"标注的章节为准。

---

## 1. 项目概述

- **产品**：中国灵幻风格 2D 放置类塔防棋盘游戏（暂名《山海灵阵》），网页 H5（Unity WebGL 构建）。
- **核心玩法**：王国保卫战式棋盘塔防——蛇形路径 + 阵眼建造/升级灵兽（防御型可移动拦截 / 进攻型固定远程）+ 神兽英雄指挥 + 五行克制；离线挂机产出，收集进化五方神兽。
- **当前阶段**：P0 灰盒原型（`Assets/Scripts/Prototype`），验证 §4 战斗核心循环。

## 2. 技术栈与环境

| 项 | 值 |
|---|---|
| 引擎 | Unity **6000.6.9f1**（Unity 6.x，API 差异先按此版本验证） |
| 渲染 | 2D URP（`Assets/Settings/Renderer2D.asset`） |
| 语言 | C#（`.NET Standard 2.1` profile） |
| 目标平台 | WebGL（H5），横屏 16:9 为基准；手机竖屏旋转引导 + 全屏横屏锁定，PC 等比留白居中 |
| 编辑器插件 | MCP for Unity（`Assets/Plugins/NuGet`，支持 script/RQL/scene 工具链） |
| 场景 | `Assets/Scenes/Prototype.unity`（灰盒原型主场景，由 `Assets/Editor/PrototypeSceneBuilder.cs` 程序化搭建） |

## 3. 目录结构

```
Assets/
├── Art/Prototype/          # 灰盒占位贴图（altar/cell/rift/yao/mushu 等）
├── Audio/                  # 音频资源：Bgm/ 背景音乐、Sfx/ 短音效（策划案 §11.3）
├── Editor/PrototypeSceneBuilder.cs   # 场景程序化搭建（编辑器脚本，注入音频引用）
├── Scenes/Prototype.unity  # 灰盒主场景
├── Scripts/Prototype/
│   ├── Core/               # GameManager(状态机) / BoardManager(阵眼) / WaveManager /
│   │                       # EconomyManager(灵力) / AudioManager(音频) / BeastData / GameConfig(Balance) / PrototypeAssets / PointerUtil
│   ├── Entities/           # SpiritBeast(灵兽塔) / MeleeUnit(近战拦截) / HeroBeast(神兽英雄) /
│   │                       # Enemy(妖物) / Projectile / FloatingText
│   └── UI/                 # BuildBar(建造栏+点击分发)；SummonDock.cs.txt 为旧玩法归档，不参与编译
├── WebGLTemplates/Shanhai/ # WebGL 发布模板（横屏铺满视口 + 竖屏旋转引导/全屏横屏锁定，无默认页脚）
└── Settings/               # URP 配置、InputSystem actions
```

后续正式功能按模块扩展到 `Assets/Scripts/<模块>/`，不要把正式代码混入 `Prototype` 命名空间。

## 4. 代码规范

1. **命名空间**：现有原型统一为 `namespace Prototype`；正式系统按模块命名（如 `Shanhai.Battle`）。
2. **命名**：PascalCase（类型/公有成员）、camelCase（局部变量/私有字段，私有字段前缀 `_` 或与现有一致的小驼峰）。
3. **注释（强制）**：
   - 每个类、每个函数必须有中文 XML doc 或 `//` 函数级注释；
   - 超过 50 行的函数，须在判断逻辑节点处补充行内注释（现有代码已遵循此风格）；
   - 数值常量必须注明对应策划案章节（如 `// 策划案 §4.3`）。
4. **数值调参**：所有平衡数值集中在 `GameConfig.Balance` 静态类，禁止在业务代码里写魔法数字。调整数值只改 `Balance`，并同步核对策划案 §12 的调整原则。
5. **单例**：跟随现有模式（`public static X Instance { get; private set; }`，Awake 赋值），不引入其他单例框架。

## 5. 核心设计规则（不可违反的不变量）

以下为策划案明确的规则，实现与重构时必须保持：

- **五行相克环**：金→木→土→水→火→金（循环）。克制 ×1.5、被克 ×0.75、无关 ×1.0。枚举顺序即环序（见 `ElementUtil.GetCounterMultiplier`），改动枚举顺序会破坏克制判定。
- **建造与升级规则**：灵兽建造于固定阵眼（每关 10~12 个），战斗内等级 1~3 级，每级攻击/生命 ×1.8；拆除返还累计投入 50%。**无合成机制**（v0.2 已移除 Random Dice 式召唤/合成）。
- **灵兽双类型**：防御型（戍卫）在阵眼半径 2 格内移动、近战拦截妖物前进，有独立生命值，败退休整 15 秒；进攻型固定阵眼远程攻击，无生命值。
- **神兽英雄**：每关上阵 1 只神兽，全图可指挥移动（1.5 格/秒），手动技能（冷却 20~30s），阵亡 30 秒于祭坛重生；属性 = 全局面板，无战斗内等级。
- **属性唯一口径**：战斗内灵兽实际属性 = 全局面板（全局等级+星级）× 战斗内升级倍率（×1.8^(级-1)）。战斗内等级**不写回**全局养成数据。
- **战斗内经济**：灵力局内有效、不跨局继承；建造从上阵灵兽（≤6 只）建造栏中选择，点击空阵眼落位。
- **波次结构**：每关 10 波，第 5 波精英、第 10 波首领；漏怪扣灵韵（普通 -1 / 精英 -3 / 首领 -10），灵韵初始 20，归零判负。失败无惩罚可重试。
- **品质分级**：荒(×1) / 灵(×1.8) / 仙(×3.2) / 神(×5.6)；唤灵概率 神兽2% / 仙兽10% / 灵兽28% / 荒兽60%，双保底（60 抽必出神兽、十连保底仙兽+），概率必须界面公示。
- **付费红线**：不付费可通关 P0 全部内容；无体力系统；所有充值走订单确认页；不做付费强引导弹窗。
- **资源不足交互**：按钮置灰 + 显示缺口 + 跳转获取来源，三段式。

## 6. 性能红线（H5 交付约束，策划案 §12.3）

- 首屏加载 < 5s，图鉴分批加载；
- 战斗中同屏活动单元（妖物+灵兽+弹道）≤ 40，超限合并飘字；
- 目标帧率：中端手机浏览器 30fps+ / 桌面 60fps；
- **棋盘对象（敌人、弹道、飘字）必须对象池复用，禁止波次内动态 `Instantiate`/`Destroy`**；
- 避免每帧分配（`Update` 内不 `new` List/LINQ），索敌遍历复用缓存集合。

## 7. Unity / MCP 工作流约定

- **方案先行（强制）**：任何调整若涉及总体方案（玩法规则、波次/经济/养成数值框架、系统模块、界面规划、商业化与存档等策划案内容），必须**先更新** [游戏策划方案.md](./docs/游戏策划方案.md) 对应章节，再动代码；不得只改实现而不回写方案，方案未更新前不开始该部分开发。
- **规范同步（强制）**：任何调整若涉及本文件（AGENTS.md）所约定的内容——目录结构、代码规范、核心不变量、性能红线、工作流约定、常用入口等——须在同一批改动中同步更新 AGENTS.md 对应章节，保持文档与实际一致；不得只改代码或只改文档而留下偏差。
- 通过 MCP 工具操作编辑器（写脚本用 script 工具、场景查询用 RQL），写入 `.cs` 后等待编译完成再执行后续验证；
- 场景结构改动优先走 `PrototypeSceneBuilder` 的程序化路径，保持场景可重建；
- `Library/`、`.meta` 生成物不手工编辑；禁止手动改 `manifest.json` 以外的包配置；
- 测试场景前确保所有打开的场景已保存（PlayMode 测试前置条件）；
- WebGL 构建相关 API 与编辑器行为有差异，涉及平台分支时注明版本假设。

## 8. 交付自查清单（每次功能完成前过一遍）

1. 是否符合 §5 不变量（尤其五行环序、建造/升级规则、双类型行为、属性口径）；
2. 边界情况：暂停（灵力是否停回复）、失败重开、阵眼全满、灵力不足置灰、神兽阵亡/休整、战斗中断恢复（不保留）；
3. 数值改动是否只动了 `Balance` 并附策划案章节注释；
4. 运行时对象是否走对象池、有无每帧 GC 分配；
5. 新增公共 API 是否有中文函数级注释。

## 9. 常用入口

| 操作 | 位置 |
|---|---|
| 调参 | `Assets/Scripts/Prototype/Core/GameConfig.cs` → `Balance` |
| 战斗流程/状态机 | `Assets/Scripts/Prototype/Core/GameManager.cs` |
| 棋盘/阵眼/建造判定 | `Assets/Scripts/Prototype/Core/BoardManager.cs` |
| 建造栏/点击分发/灵兽菜单 | `Assets/Scripts/Prototype/UI/BuildBar.cs` |
| 近战拦截/神兽英雄 | `Assets/Scripts/Prototype/Entities/MeleeUnit.cs` / `HeroBeast.cs` |
| 波次与刷怪 | `Assets/Scripts/Prototype/Core/WaveManager.cs` |
| 灵力经济 | `Assets/Scripts/Prototype/Core/EconomyManager.cs` |
| 音频（BGM/SFX/静音） | `Assets/Scripts/Prototype/Core/AudioManager.cs`（音频资源 `Assets/Audio/`） |
| 场景重建 | Unity 菜单运行 `PrototypeSceneBuilder`（`Assets/Editor/`） |
| WebGL 构建 | 见 §10「WebGL 构建」 |

## 10. WebGL 构建（AI 快速构建）

前置条件：Unity Editor 已打开本项目（`Tower Defence`）且 MCP for Unity 已连接；打开的场景已保存（`Assets/Scenes/Prototype.unity`）。

1. 调用 MCP 工具 `mcp_unityMCP_manage_build` 触发构建（异步，返回 `job_id`）：

```json
{
  "action": "build",
  "target": "webgl",
  "output_path": "e:/game/Tower Defence/Builds/WebGL",
  "options": "[\"detailed_report\"]"
}
```

2. 轮询进度直到 `result = "succeeded"`（单次构建约 1~4 分钟，任务 ID 用同参数 `job_id` 传入）：

```json
{ "action": "status", "job_id": "<上一步返回的 job_id>" }
```

3. 验证产物：`Builds/WebGL/Build/WebGL.data.unityweb` 等文件修改时间为本次构建时间；确认 `errors` 和 `warnings` 均为 0。

注意：
- 输出目录固定为 `Builds/WebGL`（构建脚本清单仅含 `Assets/Scenes/Prototype.unity`）；
- 若刚改动资源（如音频替换、贴图增删），先等待 Unity 完成资源刷新/编译，再触发构建；
- 构建失败时先读 `Library/BuildHistory/<最新时间目录>/BuildReportSummary.json` 与 Console 错误定位原因；
- 命令行备选：`unity-mcp-cli.cmd run-tool manage_build --input <json文件>`（需全局安装 `unity-mcp-cli`）。

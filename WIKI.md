# 孤独症儿童智能评估与社会适应康复平台 — 项目进度 Wiki

> **用途**：本文件是项目的**活文档（Single Source of Truth）**，用于记录当前开发进度、已完成能力、待办任务清单（TODO）、3D 资产技术备忘与变更日志。  
> **新对话约定**：每次开启新对话，AI 应先阅读本文件了解进度与下一步目标；每完成一轮有效开发/修复，**必须同步更新本文件**并执行本地 Git 存档。

---

## 1. 当前状态速览

- **最后更新**：2026-12-19
- **当前所处阶段**：**阶段 A（Unity 3D 农场康复端 + 美术升级与趣味交互联调）** → 即将进入 **阶段 B（GitHub Pages 静态心理评估网页）**
- **Unity 环境**：Unity 6 (`6000.6.4f1`) / URP (`17.6.0`) / New Input System Only (`activeInputHandler = 1`)
- **Unity 项目路径**：`unity/gudu`（主场景：`Assets/Scenes/FarmRehabScene.unity`）
- **核心角色与视角**：玩家 **小奥** + 唯一 AI 伙伴 **阿狸**；45° 动森风固定斜俯视角
- **下一步最优先动作（Next Action）**：
  1. 在 Unity 中点击顶部菜单 **`孤独症康复平台 -> 一键生成农场演示场景`**，验证 3D 模型全部直立、蝴蝶振翅飞舞、浇花让花朵分阶段长大。
  2. 完成阶段 A 语音与任务联调验收（确认 `secrets.json` 密钥、按住 `V` 语音对话与 `database/rehab_archive.json` 导出）。
  3. 验收通过后，正式开启 **阶段 B：在 `docs/` 下搭建 GitHub Pages 心理评估网页并与 Unity 档案联动**。

---

## 2. 分阶段里程碑进度表

| 阶段 | 模块目标 | 状态 | 关键产出 / 备注 |
| :--- | :--- | :---: | :--- |
| **阶段 0** | 规划、文档、SQL 表结构与 AI 连通测试脚本 | ✅ 已完成 | [开发文档.md](开发文档.md)、[database/schema.sql](database/schema.sql)、`STT/`、`TTS/` |
| **阶段 A1** | Unity 核心框架、中文字体、密钥读取、本地数据持久化 | ✅ 已完成 | `ChineseFontHelper.cs`、`SecretsLoader.cs`、`RehabDataManager.cs` |
| **阶段 A2** | 农场玩法、45° 视角、3 项独立任务、圆角治愈 HUD | ✅ 已完成 | `PlayerController.cs`、`FarmTaskManager.cs`、`FarmHUDController.cs`、`UIStyleHelper.cs` |
| **阶段 A3** | AI 语音全链路（按住 `V` 录音 → 百度 STT → DeepSeek → 百度 TTS + 文字兜底） | ✅ 代码完成 | `VoiceChatController.cs`、`WavUtility.cs`（待用户实测麦克风与密钥） |
| **阶段 A4** | 导入 9 套 3D 美术资产 + 轴向修复 + 蝴蝶振翅 + 浇花成长 | ✅ 代码完成 | 待在 Unity 点击菜单重新生成场景并 Play 验收 |
| **阶段 B** | GitHub Pages 静态心理评估网页（`docs/`）+ 导入 Unity 档案联动 | ⏳ 待开发 | 阶段 A 验收通过后立即启动 |
| **阶段 C** | GitHub Pages 上线部署 + 汇报 PPT / 演示脚本整理 | ⏳ 待开发 | 阶段 B 完成后执行 `git push origin main` |

---

## 3. 待办任务清单（TODO Backlog）

### P0 — 当前立即需要验证 / 完成
- [ ] **Unity 重新生成并验收最新场景**：在 Unity 顶部菜单点击 `孤独症康复平台 -> 一键生成农场演示场景`，按 Play 检查：
  - 小风车、花坛 3.0、果篮、水壶、陶瓷罐、树桩、花丛、花朵全部**直立贴地**（不再东倒西歪）。
  - 4 只蝴蝶水平朝前飞行并**自然扇动双翼**。
  - 靠近水壶按 `E` 会倾斜倒水并让附近小花长大；靠近任意小花按 `E` 会喷水花、分 2 阶段长大绽放（花苞 → 抽芽 → 盛开），HUD 实时显示「盛开花朵」数量。
- [ ] **阶段 A AI 语音全链路实测**：确认根目录 `secrets.json` 已填入 DeepSeek + 百度智能云语音密钥，实测按住 `V` 说话、快捷求助按钮、阿狸 TTS 播报与 `database/rehab_archive.json` 自动保存。
- [ ] **（可选美术模型升级）若希望花朵呈现“逐片花瓣张开”动画**：当前 `Meshy_AI_花朵_20261214_texture.fbx` 为单网格 `Mesh_0`（代码已实现花苞→宽幅绽放缩放+摇曳，且已预留多花瓣自动展开接口）；如后续在 Blender/Maya 中拆出独立花瓣子物体（命名含 `petal` 或 `花瓣`），重新生成场景即可自动驱动花瓣张合。

### P1 — 下一阶段核心开发（阶段 B：Web 心理评估端）
- [ ] 在 `docs/` 目录创建静态网站（`index.html`、`styles.css`、`app.js`），适配 GitHub Pages 零部署发布。
- [ ] 实现交互式虚拟陪伴形象（SVG/Canvas 呼吸、眨眼、说话动嘴、5 种情绪表情切换）。
- [ ] 接入 DeepSeek 多轮共情对话与结构化五维心理评估 JSON（Chart.js 五维雷达图、情绪标签、暖心建议、家长/教师建议）。
- [ ] 实现前端密钥安全管理（仅存 `localStorage`，绝不硬编码入库）+ 无 Key 一键演示模式。
- [ ] 实现一键导入 Unity 导出的 `database/rehab_archive.json`，合并展示农场任务耗时、求助次数、语音对话与心理评估报告。

### P2 — 体验打磨与加分项
- [ ] 阶段 A 验收通过后，执行 `git push origin main` 备份最新 Unity 工程与美术资产到 GitHub。
- [ ] 为小风车增加风叶旋转动画（若后续风车模型将扇叶拆分为独立子物体）。
- [ ] 替换小奥 / 阿狸的简模外观为更精致的 3D 角色模型（按需）。
- [ ] 整理汇报演示话术、系统架构图与录屏兜底素材。

---

## 4. 代码与 3D 资产地图

### 4.1 Unity 核心脚本（`unity/gudu/Assets/`）
- **场景生成器**：`Editor/FarmSceneBuilder.cs`（菜单 `孤独症康复平台 -> 一键生成农场演示场景`）
- **玩家与镜头**：`Scripts/Player/PlayerController.cs`、`Scripts/Player/IsometricCameraFollow.cs`
- **农场交互与任务**：
  - `Scripts/Farm/FarmTaskManager.cs`（3 项独立任务、AI 空间上下文、蝴蝶盘旋+双翼扇动动画、浇花计数）
  - `Scripts/Farm/FarmInteractable.cs`（可交互基类 + `WateringCan` 水壶浇水 + `GrowableFlower` 花朵分阶段成长与水花特效）
  - `Scripts/Farm/AppleItem.cs`、`Scripts/Farm/FruitBasket.cs`
- **AI 伙伴与语音**：`Scripts/Companion/AliCompanion.cs`、`Scripts/AI/VoiceChatController.cs`、`Scripts/AI/WavUtility.cs`
- **UI 与样式**：`Scripts/UI/FarmHUDController.cs`、`Scripts/Core/UIStyleHelper.cs`、`Scripts/Core/ChineseFontHelper.cs`、`Scripts/Core/WorldBillboard.cs`
- **配置与数据**：`Scripts/Config/SecretsLoader.cs`、`Scripts/Data/RehabDataManager.cs`

### 4.2 导入的 3D 美术模型清单（`unity/gudu/Assets/Art/Models/`）

| 目录名 | 模型来源 / 网格结构 | 轴向与材质要点 | 当前场景用途 |
| :--- | :--- | :--- | :--- |
| `小风车` | Tripo 单网格 (`tripo_node_*`) | FBX 自带 `Rot=(-90,0,0)`，必须保留 Prefab 旋转 | 果园入口与角落装饰（3 处） |
| `花坛3.0` | Tripo 单网格（扁宽型 `dz=0.417`） | 自带 `Rot=(-90,0,0)`；目标高度设为 `0.58m` 防止过宽 | 广场两侧花坛（2 处） |
| `篮子` | Tripo 单网格 | 自带 `Rot=(-90,0,0)`；目标高度 `0.78m` | 阿狸身旁的收获果篮（1 处） |
| `水壶` | Tripo 单网格 | 自带 `Rot=(-90,0,0)`；目标高度 `0.52~0.54m` | 花坛旁可交互浇水水壶（2 处） |
| `陶瓷罐` | Tripo 单网格 | 自带 `Rot=(-90,0,0)` | 小屋门口与角落装饰（3 处） |
| `树桩` | Tripo 单网格 | 自带 `Rot=(-90,0,0)` | 草坪与果园装饰（3 处） |
| `花丛` | Tripo 单网格（扁宽型 `dz=0.488`） | 自带 `Rot=(-90,0,0)`；URP 双面渲染 `_Cull=0` | 围栏内侧绿化（6 处） |
| `花朵` | Meshy AI 单网格 (`Mesh_0`, `Scl=100`) | 自带 `Rot=(-90,0,0)`；URP 双面渲染 `_Cull=0` | 花坛周边与路边可浇水成长花朵（11 处） |
| `蝴蝶` | 3 拆件网格：`polySurface1`(一侧翼)、`polySurface5`(另一侧翼)、`polySurface6`(躯干) | 原始 `+Y` 为头、`+Z` 为背、`±X` 为翼展；需叠加 `Euler(-90, 180, 0)`，并按 `LeftWingPivot`/`RightWingPivot` 绕局部 Z 轴扇动；URP 双面渲染 `_Cull=0` | 花坛与果园上空振翅飞舞（4 只） |

---

## 5. 技术踩坑与开发约定备忘（新对话必看）

1. **严禁覆盖 FBX Prefab 的 `localRotation`**：Tripo / Meshy 导出的 FBX 自带 `Lcl Rotation = (-90, 0, 0)`，实例化后若设 `inst.transform.localRotation = Quaternion.identity` 会导致全场景模型倒地。必须保留 `prefab.transform.localRotation`，并在 `wrapper` 零旋转状态下算包围盒与碰撞体，最后再设 `yawDegrees`。
2. **Unity 6.6 (`6000.6.4f1`) API 规范**：
   - 使用 `FindObjectsByType<T>()` / `FindObjectsByType<T>(FindObjectsInactive.Include)` 与 `FindAnyObjectByType<T>()`，不要传已弃用的 `FindObjectsSortMode` 旧签名以免产生警告。
   - 工程启用 **New Input System Only**，禁止使用旧 `UnityEngine.Input`。
3. **URP 防粉红材质**：
   - 运行时动态特效（如浇花水滴）务必使用 `Universal Render Pipeline/Lit` 材质，避免默认 `ParticleSystem` 在 URP 下出现粉红方块。
   - 薄片类模型（`蝴蝶`、`花朵`、`花丛`）需在材质上设置 `_Cull = 0`（双面渲染）。
4. **避免新建脚本触发 Editor 编译死锁**：
   - 如只需给农场道具增加交互/动画逻辑，优先复用并扩展现有已编译脚本（`FarmInteractable.cs`、`FarmTaskManager.cs`），不要手写伪造 `.meta` 文件。
5. **密钥安全**：绝不提交 `secrets.json` 或任何 API Key；提交前必查 `git status --short`。

---

## 6. 最近变更日志（Changelog）

- **2026-12-19（本轮）**：
  - 修复 `FarmSceneBuilder.InstantiateArtModel` 覆盖 `localRotation`/`localScale` 导致的全部 3D 模型东倒西歪问题，并按直立后真实高度重新调校花坛/风车/水壶/花丛/果篮比例。
  - 适配新版 3 拆件蝴蝶模型（`蝴蝶.fbx`）：修正水平飞行朝向（`Euler(-90, 180, 0)`），自动解包创建贴合躯干中线的 `LeftWingPivot` / `RightWingPivot`，在 `FarmTaskManager` 中实现双翼对称扇动 + 花间 8 字盘旋。
  - 实现完整「浇花让花朵长大」互动：花坛周边与草坪共布置 11 朵可成长花朵（花苞 → 抽芽 → 灿烂绽放），靠近水壶按 `E` 倾斜倒水批量浇灌周围花朵，靠近任意小花按 `E` 也可单独浇水（带 URP 水花粒子特效、音效、弹性放大、微风摇曳与 HUD/AI 上下文同步）。
  - 为 `蝴蝶`、`花朵`、`花丛` 开启 URP 双面渲染（`_Cull = 0`）。
  - 建立本进度文档 `WIKI.md`，并更新 `AGENTS.md` 让每次新对话自动同步读取与维护。
- **2026-12-19（前序）**：
  - `4c7d786`：将水壶与蝴蝶动画整合回既有脚本，解除 Unity 编译死锁。
  - `8819cb8`：修复 Unity 6.6 `FindObjectsByType` 弃用警告。
  - `3976a14`：首次接入 9 套 3D 美术资产与 URP 贴图材质绑定。
  - `3d3aded`：升级圆角治愈风 HUD 与三项任务独立实时勾选。
  - `0458bdd`：初始化仓库与阶段 A 核心框架及 AI 语音链路。

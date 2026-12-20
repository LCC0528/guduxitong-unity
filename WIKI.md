# 孤独症儿童智能评估与社会适应康复平台 — 项目进度 Wiki

> **用途**：本文件是项目的**活文档（Single Source of Truth）**，用于记录当前开发进度、已完成能力、待办任务清单（TODO）、3D 资产技术备忘与变更日志。  
> **新对话约定**：每次开启新对话，AI 应先阅读本文件了解进度与下一步目标；每完成一轮有效开发/修复，**必须同步更新本文件**并执行本地 Git 存档。

---

## 1. 当前状态速览

- **最后更新**：2026-12-20
- **当前所处阶段**：**阶段 A（Unity 3D 农场 7 项任务）与 阶段 B（静态心理评估网页）核心代码已完成** → 已完成 **方案三（本地 FastAPI + SQLite 同库双向自动同步）详细开发文档**，待交由执行智能体落地并联合验收
- **Unity 环境**：Unity 6 (`6000.6.4f1`) / URP (`17.6.0`) / New Input System Only (`activeInputHandler = 1`)
- **Unity 项目路径**：`unity/gudu`（主场景：`Assets/Scenes/FarmRehabScene.unity`）
- **Web 评估端路径**：`docs/`（`index.html`、`styles.css`、`app.js`，纯静态适配 GitHub Pages）
- **核心角色与视角**：玩家 **小奥** + 唯一 AI 伙伴 **阿狸**；45° 动森风固定斜俯视角
- **下一步最优先动作（Next Action）**：
  1. **方案三阶段 2：Web 接入同源 API、3 秒轮询及第 7 项果蔬分类**：详见完整可执行规格书 [方案三_本地SQLite后端自动同步开发文档.md](file:///c:/UnityProjects/guduxitong2/方案三_本地SQLite后端自动同步开发文档.md)（包含 6 表 SQLite DDL + 已有 JSON 无损迁移、REST API 契约、Unity 4 处脚本异步同步与处方生效、Web 端自动轮询刷新与第 7 项任务补齐、离线/GitHub Pages 降级与 10 条验收清单）。
  2. 在 Unity 中点击顶部菜单 **`孤独症康复平台 -> 一键生成农场演示场景`**，按 Play 验收 **阶段 A5 最新布局**：东侧草地 `(10.55, 0, 2.38)` **超宽敞果蔬颜色分类台（展示台与双篮拉开至 `3.40m` 中心距 / `2.13m` 净空过道、4 枚大号果蔬含侧转放大香蕉、东侧两座装饰风车缩小腾出过道）**、**木屋前陶瓷罐/十字路牌 Q 弹音效** 以及 **蝴蝶好奇绕飞半圈**。
  3. 解决百度语音识别 `3302` 权限：在百度智能云「语音技术 → 应用列表」新建同时勾选「语音识别 + 语音合成」的应用，更新 `secrets.json` 后点「重载密钥」实测。

---

## 1.5 目标场景视觉效果图（Single Visual Reference）

![阳光小农场目标效果图](docs/assets/farm_concept_art.jpg)

> **构图与草地落地标准**（已全部写入 `FarmSceneBuilder.cs` 一键生成）：
> - **手绘草地与柔边泥土路**：自动生成 `1024×1024` 程序化手绘草地贴图（`Assets/GeneratedMaterials/Tex_FarmGround.png`），含多层暖阳草色渐变、草叶笔触、柔边弯曲十字主路/木屋谷仓支路/花田风车支路及地标接触柔影，并沿路边自动密布 100+ 簇无碰撞 3D 低模青草与小雏菊。
> - **1:1 空间分区**：中央路牌 + 4 盏对称暖光路灯 + 小奥（左）/ 阿狸（右）/ 果篮；正北 2×2 苹果树林荫大道（红苹果贴挂绿叶表面）；左中 / 右中 / 右上 3 座旋转木风车；西南木屋 + 左下丰收手推车（南瓜/西瓜/橙子）+ 木桩双红蘑菇；西北红顶谷仓；右下木栅栏花田（暖黄绿叶种子袋 + 小水壶 + 园艺铲 + 蝴蝶）；**东侧开阔草地 `(11.0, 0, 1.55)` 果蔬颜色分类台**；4 棵标志性粉色花树与北/西/东远景松阔混交林。

---

## 1.6 已立项新增农场功能设计规格（阶段 A5，✅ 代码已完成，待重新生成场景验收）

### 新增功能 A：果蔬颜色 / 种类分类台（执行功能 + 规则理解训练）
- **康复训练目标**：针对孤独症儿童的**视觉辨别、分类规则理解、工作记忆与自我纠错（执行功能）**，将单一采摘升级为带规则判断的整理任务（作为农场第 7 项独立任务：`SortProduce`）。
- **场景选址与美术复用（零新增外购模型）**：
  - **选址（用户指定）**：东侧开阔草地 `(11.0, 0, 1.55)`（花田北侧、两座东侧大风车与小红蘑菇 `(13.6, 0, 0.9)` 之间的开阔绿坪），面向西南 `-18°` 顺接泥土小径与花田动线，并已加入 `IsInsideReservedFarmZone` 防野草穿模。
  - **分类容器**：复用 `篮子` 模型搭建 **2 组带醒目色标光环与绘本图标牌的分类篮**（如「红色果蔬篮」与「黄橙果蔬篮」，后续可按需拓展更多类别）。
  - **待分类果蔬**：直接复用 `Assets/Art/Models/农场物品模型/` 现有轻量 FBX——红色组：`6. aple.fbx`（红苹果）、`5. paprika.fbx`（红彩椒）；黄橙组：`7. Banana.fbx`（香蕉）、`8. Orange.fbx`（橙子）/ `2. Pumpkin.fbx`（小南瓜），摆放在分类木台/草垫上，按 `E` 拾起抱在手中，走到对应色标篮按 `E` 归位。
- **特教温和反馈与防挫败机制**：
  - **放对**：果蔬 Q 弹落入篮中 + 清脆奖励音 + 暖金星光粒子 + 阿狸欢呼表扬，计数更新（如 `1/4 → 4/4`）。
  - **放错（无惩罚温和引导）**：不播尖锐错误音、不扣分；果蔬轻轻左右晃动并留在手中，阿狸温柔提示颜色线索（如「这个香蕉黄澄澄的，好像更喜欢黄色小篮子哦～」），鼓励孩子重新尝试。
- **AI 引导与评估数据闭环**：
  - 接入 `AliCompanion` 领路与 DeepSeek `[GUIDE:sorting_station]` 指令，支持问路带路及 8 秒闲置呼吸高亮。
  - 在 `RehabDataManager` 中记录该任务的**完成耗时、首次准确率、分错与自我纠正次数**，自动写入 `rehab_archive.json` 与 `.sql`，供 Web 家长端复盘执行功能表现。

### 新增功能 B：农场治愈探索彩蛋（景物 Q 弹小科普 + 蝴蝶好奇环绕）
- **设计定位**：不列入强制任务清单、无时间压力，让农场从「康复任务清单」变成「处处有回应的陪伴小世界」，激发孤独症儿童的**自发好奇心、主动探索欲与共享愉悦体验**。
- **彩蛋 1 — 景物 Q 弹清脆微互动**：
  - **覆盖既有道具**：木屋前陶瓷罐（`陶瓷罐`）、十字路口木路牌（`Pointer_01`）。（红蘑菇保留为纯装饰。）
  - 按 `E` 触发纯粹的感官反馈（**不弹出系统提示、不占用阿狸对话栏或语音播报**）：
    1. **Q 弹动画**：程序化 Squash & Stretch（压扁→高弹跳→回弹微颤）+ 轻盈星尘；
    2. **专属清脆音效**：程序化合成差异化柔和音效（陶罐温润咚咚声、路牌清亮木质叮咚声）。
- **彩蛋 2 — 蝴蝶好奇亲近环绕飞舞**：
  - 升级 `FarmTaskManager` 中 4 只彩翼蝴蝶的飞行状态机：小奥走近后自动触发 **好奇飞近肩头上方 → 环绕小奥划约 210° 柔美弧线 → 轻盈飞回原花丛并进入 14 秒冷却期**（静谧陪伴，不占用阿狸对话栏）。

---

## 2. 分阶段里程碑进度表

| 阶段 | 模块目标 | 状态 | 关键产出 / 备注 |
| :--- | :--- | :---: | :--- |
| **阶段 0** | 规划、文档、SQL 表结构与 AI 连通测试脚本 | ✅ 已完成 | [开发文档.md](开发文档.md)、[database/schema.sql](database/schema.sql)、`STT/`、`TTS/` |
| **阶段 A1** | Unity 核心框架、中文字体、密钥读取、本地数据持久化 | ✅ 已完成 | `ChineseFontHelper.cs`、`SecretsLoader.cs`、`RehabDataManager.cs` |
| **阶段 A2** | 农场玩法、45° 视角、6 项独立任务、圆角治愈 HUD | ✅ 已完成 | `PlayerController.cs`、`FarmTaskManager.cs`、`FarmHUDController.cs`、`UIStyleHelper.cs` |
| **阶段 A3** | AI 语音全链路（按住 `V` 录音 → 百度 STT（支持标准版/极速版自动兜底）→ DeepSeek → 百度 TTS + 文字兜底） | ✅ 代码完成 | `VoiceChatController.cs`、`WavUtility.cs`（TTS 已通；STT 需在百度应用列表为当前 Key 应用勾选短语音识别权限） |
| **阶段 A4** | 9 套 3D 美术资产 + `LowPolyNaturePack` + `农场物品模型` 全面场景视觉升级 + URP 暖阳后处理 | ✅ 代码完成 | 待在 Unity 点击菜单重新生成场景并 Play 验收 |
| **阶段 A5** | 农场康复与陪伴深化：**果蔬颜色/种类分类台** + **景物 Q 弹科普彩蛋与蝴蝶好奇环绕** | ✅ 代码完成 | 已落位于东侧草地 `(11.0, 0, 1.55)`，HUD 升级至 7 项任务；待 Unity 一键重新生成场景并 Play 验收 |
| **阶段 B** | GitHub Pages 静态心理评估网页（`docs/`）+ 双端联动看板与处方导出 | ✅ 代码完成 | `docs/index.html`、`styles.css`、`app.js`（双视角 + 动态阿狸 + 五维雷达 + 趋势折线 + `farm_config.json` 处方导出），待浏览器验收 |
| **阶段 C** | GitHub Pages 上线部署 + 汇报 PPT / 演示脚本整理 | 🟡 进行中 | 已生成 5 分钟汇报 PPT（[小奥与阿狸_孤独症儿童智能评估与康复平台汇报.pptx](汇报材料/小奥与阿狸_孤独症儿童智能评估与康复平台汇报.pptx)）与讲稿演示手册（[5分钟演讲稿与演示手册.md](汇报材料/5分钟演讲稿与演示手册.md)），待插入 Unity 实机录屏并推送 Pages 上线 |

---

## 3. 待办任务清单（TODO Backlog）

### P0 — 当前立即需要验证 / 完成
- [ ] **Unity 重新生成并验收最新场景**：在 Unity 顶部菜单点击 `孤独症康复平台 -> 一键生成农场演示场景`，按 Play 检查：
  - **视觉升级验收**：西南温馨木屋（`House_01`）、西北红顶谷仓（`16. farm barn`）、外围与花田木栅栏（`Fence_01/05`）、石板汀步小径（`Tile_01~07`）、十字路口木牌、4 盏暖光路灯、丰收手推车（南瓜/西瓜/橙子）、4 棵翠绿阔叶苹果树 + 真实 3D 红苹果（含果篮内）、树桩蘑菇、野花草丛与北/西/东三面远景森林（含 3 棵粉色花树）均贴地无遮挡、无粉红材质、无额外摄像头/灯光干扰。
  - **交互闭环验收**：全部 3 座「大风车2.0」风叶持续转动、4 只蝴蝶自然扇翅；右侧木栅栏花田内部保持干净深色沃土（浇水前不提前开花）；拿种子袋按 `E` 播种出 36 颗嫩绿小芽 → 拿水壶浇水 36 朵繁花波浪盛开；采摘 3 个 3D 红苹果放入果篮、按 `E` 加速入口大风车，左上角 6 项任务 `0/6 → 6/6` 全部勾选。
- [ ] **解决百度 STT 3302 权限并实测语音**：实测确认当前 `secrets.json` 的百度 Key 调用 `1537` / `1536` / `80001` 均返回 `3302: 6: No permission to access data`（账号有 5 万次免费额度，但当前 Key 所属应用未绑定短语音识别能力）。在百度「应用列表」新建同时勾选「语音识别 + 语音合成」的应用并更新 `secrets.json` 后点「重载密钥」即可畅通。

### P1 — 阶段 A5：农场玩法深化（✅ 代码已完成，待重新生成场景验收）
- [x] **果蔬颜色 / 种类分类台（执行功能 + 规则理解训练）**：
  - 在 `FarmSceneBuilder.cs` 东侧开阔草地 `(11.0, 0, 1.55)` 一键生成暖木地垫、矮木展示台、绘本招牌、2 组色标分类篮（红/黄橙）与 4 枚交错摆放的复用 3D 果蔬（红苹果、黄香蕉、红彩椒、甜橙子）。
  - 在 `FarmInteractable.cs` / `FarmTaskManager.cs` / `FarmHUDController.cs` / `RehabDataManager.cs` / `VoiceChatController.cs` 中实现抱起果蔬、按色归位弧线落篮、放对星尘欢呼、放错无惩罚温和颜色引导，接入第 7 项康复任务、阿狸 `[GUIDE:sorting_station]` 领路与 `mistake_count` / `self_correction_count` 档案导出。
- [x] **农场治愈探索彩蛋（景物 Q 弹科普 + 蝴蝶好奇环绕）**：
  - 为木屋前 2 只陶瓷罐、中央十字路口木路牌挂载 `FarmPropMode.ScenicCurio`，按 `E` 触发 Squash & Stretch Q 弹动画 + `WavUtility` 专属清脆合成音效 + 阿狸不阻塞主对话的多句轮换小科普（红蘑菇保留为纯装饰）。
  - 在 `FarmTaskManager.cs` 中为 4 只彩翼蝴蝶升级「小奥走近 → 好奇飞近肩头上方绕飞约 210° → 轻盈飞回花丛 + 14 秒冷却防打扰」状态机。

### P1 — 阶段 B：Web 心理评估端与双端联动
- [x] 在 `docs/` 目录创建静态网站（`index.html`、`styles.css`、`app.js`），适配 GitHub Pages 零部署发布（儿童陪伴评估室 + 家长/康复师看板与处方中心双标签页）。
- [x] 实现交互式虚拟陪伴形象（SVG 动态阿狸：呼吸、眨眼、摇尾、说话动嘴、5 种情绪表情切换 + 浏览器语音朗读开关）。
- [x] 接入 DeepSeek 多轮共情对话与结构化五维心理评估 JSON（Chart.js 五维雷达图、情绪标签、暖心建议、家长/教师建议）+ 无 Key 智能演示模式与 `localStorage` 密钥安全管理。
- [x] 实现一键导入 / 拖拽解析 Unity 导出的 `database/rehab_archive.json`（含内置完整样例档案），打通「阿狸记住农场经历」、任务耗时/求助复合柱状图、Unity 对话时间轴回放。
- [x] 实现加分项 5（`localStorage` 多期情绪与适应力变化趋势折线图）与加分项 6（康复师任务处方配置与 `farm_config.json` 一键导出）。
- [ ] 在浏览器本地验收 `docs/index.html` 全流程交互，并按需为 Unity 接入 `database/farm_config.json` 启动读取实现 Web ⇄ Unity 双向闭环。

### P2 — 体验打磨与加分项
- [ ] 阶段 A 验收通过后，执行 `git push origin main` 备份最新 Unity 工程与美术资产到 GitHub。
- [ ] 为小风车增加风叶旋转动画（若后续风车模型将扇叶拆分为独立子物体）。
- [ ] 替换小奥 / 阿狸的简模外观为更精致的 3D 角色模型（按需）。
- [x] 整理汇报演示话术、系统架构图与录屏兜底素材（已产出 `汇报材料/小奥与阿狸_孤独症儿童智能评估与康复平台汇报.pptx` 与 `汇报材料/5分钟演讲稿与演示手册.md`）。

---

## 4. 代码与 3D 资产地图

### 4.1 Unity 核心脚本（`unity/gudu/Assets/`）
- **场景生成器**：`Editor/FarmSceneBuilder.cs`（菜单 `孤独症康复平台 -> 一键生成农场演示场景`）
- **玩家与镜头**：`Scripts/Player/PlayerController.cs`、`Scripts/Player/IsometricCameraFollow.cs`
- **农场交互与任务**：
  - `Scripts/Farm/FarmTaskManager.cs`（3 项独立任务、AI 空间上下文、蝴蝶盘旋+双翼扇动动画、浇花计数）
  - `Scripts/Farm/FarmInteractable.cs`（可交互基类 + `WateringCan` 水壶浇水 + `GrowableFlower` 花朵分阶段成长与水花特效）
  - `Scripts/Farm/AppleItem.cs`、`Scripts/Farm/FruitBasket.cs`
- **AI 伙伴与语音**：`Scripts/Companion/AliCompanion.cs`（含 3D 主动领路、绕障小跑、回头等小奥、目标地面金光信标）、`Scripts/AI/VoiceChatController.cs`（语音/文字/DeepSeek `[GUIDE:...]` 指令解析）、`Scripts/AI/WavUtility.cs`
- **UI 与样式**：`Scripts/UI/FarmHUDController.cs`、`Scripts/Core/UIStyleHelper.cs`（含 `UIStyleHelper` 绘本 UI 精灵加载与 `FarmVfxHelper` URP 粒子/光柱/光环程序化特效工厂）、`Scripts/Core/ChineseFontHelper.cs`、`Scripts/Core/WorldBillboard.cs`
- **自定义 UI 美术资源**（`unity/gudu/Assets/Resources/UI/`）：12 张绘本风 PNG 精灵（`ui_panel_farm_card.png` 木纹奶油 9-Slice 卡片底板、`ui_banner_header.png` 嫩绿标题条、`ui_btn_glossy_pill.png` 立体光泽胶囊按钮、`ui_icon_farm_emblem.png` 太阳幼苗徽章、`ui_avatar_ali.png` 阿狸水彩头像、`ui_avatar_xiaoao.png` 小奥水彩头像、`ui_icon_task_greet/seed/water/apple/basket/windmill.png` 6 项任务插画圆标）
- **配置与数据**：`Scripts/Config/SecretsLoader.cs`、`Scripts/Data/RehabDataManager.cs`

### 4.2 导入的 3D 美术模型清单（`unity/gudu/Assets/Art/Models/`）

| 目录名 | 模型来源 / 网格结构 | 轴向与材质要点 | 当前场景用途 |
| :--- | :--- | :--- | :--- |
| `大风车2.0` | 2 拆件网格：`polySurface42`(塔身，挂于 `Rot=-90` 节点下)、`polySurface28`(风叶，在 Y-Z 平面，薄轴为 X) | 整体已直立；自动解包并在风叶中心创建 `WindmillBladePivot` 绕局部 X 轴持续旋转；URP 双面渲染 `_Cull=0`；`yaw=-72°/-112°/-125°` 使风叶朝向镜头 | 农场 3 座旋转大风车（左入口风车支持按 E 互动加速） |
| `小风车` | Tripo 单网格 (`tripo_node_*`) | 已被 `大风车2.0` 替代（保留作回退） | 备用 |
| `树桩` | Tripo 单网格（实际为**麻布袋**贴图与外形） | 自带 `Rot=(-90,0,0)` | 复用为可拾取**花种子袋**（花田入口旁 1 个）及草坪点缀 |
| `花坛3.0` | Tripo 单网格（扁宽型 `dz=0.417`） | 自带 `Rot=(-90,0,0)`；目标高度设为 `0.58m` 防止过宽 | 广场两侧花坛（2 处） |
| `篮子` | Tripo 单网格 | 自带 `Rot=(-90,0,0)`；目标高度 `0.78m` | 阿狸身旁的收获果篮（1 处） |
| `水壶` | Tripo 单网格 | 自带 `Rot=(-90,0,0)`；目标高度 `0.52~0.54m` | 花坛旁可交互浇水水壶（2 处） |
| `陶瓷罐` | Tripo 单网格 | 自带 `Rot=(-90,0,0)` | 小屋门口与角落装饰（3 处） |
| `树桩` | Tripo 单网格 | 自带 `Rot=(-90,0,0)` | 草坪与果园装饰（3 处） |
| `花丛` | Tripo 单网格（扁宽型 `dz=0.488`） | 自带 `Rot=(-90,0,0)`；URP 双面渲染 `_Cull=0` | 围栏内侧绿化（6 处） |
| `花朵` | Meshy AI 单网格 (`Mesh_0`, `Scl=100`) | 自带 `Rot=(-90,0,0)`；URP 双面渲染 `_Cull=0` | 花坛周边与路边可浇水成长花朵（11 处） |
| `蝴蝶` | 3 拆件网格：`polySurface1`(一侧翼)、`polySurface5`(另一侧翼)、`polySurface6`(躯干) | 原始 `+Y` 为头、`+Z` 为背、`±X` 为翼展；需叠加 `Euler(-90, 180, 0)`，并按 `LeftWingPivot`/`RightWingPivot` 绕局部 Z 轴扇动；URP 双面渲染 `_Cull=0` | 花坛与果园上空振翅飞舞（4 只） |
| `农场物品模型/` | Blender 导出 40 个 FBX（纯色 Principled BSDF 多槽材质，内含 `Camera`/`Area` 节点） | 通过 `InstantiateFarmPropModel` 自动清除多余 `Camera`/`Light`/`AudioListener`，保留原生彩色材质；仅选用轻量优质件，避开 20MB+ 超高模 | `6. aple`（果树绿叶表面射线贴挂 3 颗红苹果 + 果篮红苹果）、`24. fertilizer`（可爱暖黄绿叶花种子袋）、`16. farm barn`（西北红谷仓）、`14. cart`（木推车）、`2. Pumpkin`、`9. watermelom`、`8. Orange`、`13. shovel`（园艺铲） |
| `LowPolyNaturePack/` | 已转 URP（共享 `LowPolyNature_MAIN.mat` + `Texture_01.png` 色板，18~1053 顶超轻量） | 通过 `InstantiateLowPolyPrefab` 自动剥离自带 `MeshCollider` 防草丛/石板绊脚；严格筛选健康翠绿阔叶/松树与 3 棵粉色花树，排除枯树（`Tree_08/15~17/25~26/32`）、墓碑/废墟及 94m 大海面 | `House_01`（西南木屋）、`Fence_01/02/05`（外围与花田木栅栏）、`Tree_01/02/04~07/10~12/18~23`（4 棵苹果树 + 29 棵远景森林/花树）、`Tile_01~07`（石板汀步）、`Pointer_01`（路牌）、`Lantern_01`（4 盏暖光路灯）、`Stump_01~04`、`Mushroom_01~06`、`Bush_01~04`、`Grass_01~06`、`Flower_01~10`（围栏外野花）、`Rock_01~05` / `BigRock_01~03` |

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
5. **新导入资产接入注意点**：
   - `农场物品模型/*.fbx` 为 Blender 导出，自带 `Camera` 与 `Area` 灯光节点，实例化时必须像 `InstantiateFarmPropModel` 一样自动销毁多余 `Camera`/`Light`/`AudioListener`，且避免直接加载 `25/31/33/38` 等 10~28MB 超高模影响帧率。
   - `LowPolyNaturePack` 预制体自带 `MeshCollider`，实例化小草、野花、石板与树冠时必须剥离自带碰撞体（果树改用树干 `CapsuleCollider`），避免玩家卡脚；同时严禁在农场南侧（`-Z`）放置高树以免遮挡 45° 斜俯镜头。
6. **密钥安全**：绝不提交 `secrets.json` 或任何 API Key；提交前必查 `git status --short`。

---

## 6. 最近变更日志（Changelog）

### 2026-12-20 方案三阶段 1
- [x] FastAPI 托管 docs，SQLite 六表、旧档案迁移、同步版本、档案与行为、网页对话、评估、处方版本与双份 JSON 镜像。
- [x] 双击根目录「启动后端服务.bat」，默认访问 http://127.0.0.1:8765/ 和 /docs。首次运行创建 database/gudu.db，运行库与虚拟环境不入库。
- [x] backend\.venv\Scripts\python -m backend.test_api 通过。临时库连续初始化 10 次无重复，真实 HTTP 实测读取 2 份档案，首页、Swagger、健康及档案列表均返回 200。
- [ ] 阶段 2 网页自动同步和第 7 项任务，阶段 3 Unity 异步上报与处方生效，阶段 4 双端联合验收。当前网页和 Unity 仍沿用原流程。

- **2026-12-20（第 23 轮：提交阶段 A5 基线版本并输出「方案三：本地 FastAPI + SQLite 自动同步」完整开发文档）**：
  - 清理冗余 PPT 副本并整理基线提交（`a5080c7`），确保无密钥与 Unity 缓存进入版本库。
  - 新增面向执行智能体的完整技术开发规格说明书 [方案三_本地SQLite后端自动同步开发文档.md](file:///c:/UnityProjects/guduxitong2/方案三_本地SQLite后端自动同步开发文档.md)：完整定义 6 张 SQLite 表 DDL（含阶段 A5 纠错字段与处方表）、已有 `database/profiles/*.json` 幂等迁移、Unity `JsonUtility` 兼容的 REST API 契约、Unity 现有 4 个脚本的异步上报与处方实时生效改造、Web 端同源托管 + 3 秒无打扰增量轮询 + 第 7 项任务补齐、`启动后端服务.bat` 及 10 项端到端验收标准。

- **2026-12-19（第 22 轮：拉大果蔬与分类篮距离、整体放大果蔬并缩小东侧邻近风车腾出空间）**：
  - **缩小东侧两座邻近装饰风车**（`FarmSceneBuilder.cs`）：将分类台左侧的右中风车由 `3.55m` 缩小至 `2.35m` 并微调至 `(5.35, 0, 2.10)`，将北侧右上风车由 `4.25m` 缩小至 `3.10m` 并北移至 `(10.7, 0, 8.45)`；同步微调东北泥土支路、石板汀步、地面接触影、野花/小红蘑菇点位与 `IsInsideReservedFarmZone` 防野草缓冲区，为分类台西侧和北侧腾出 `1.2m~2.1m` 宽敞通道。
  - **大幅拉开果蔬展示台与双色标篮距离并放大 4 枚果蔬**（`FarmSceneBuilder.cs`）：将分类台中心移至 `(10.55, 0, 2.38)`（`-10°`）、地垫扩展至 `5.30m × 5.10m`、展示台加宽至 `4.36m` 并北移至 `z=+1.76m`、双色标篮（放大至 `0.98m`、色标垫 `1.50m`）南移至 `z=-1.66m`（桌篮纵向中心距由 `1.86m` 拉开至 **`3.40m`**，中间净空步行区由 `0.70m` 扩至 **`2.13m`**）；4 枚果蔬同步放大至 `0.82m / 1.08m / 0.86m / 0.82m`（香蕉额外放大并侧转至 `65°` 展示饱满弯月轮廓），招牌抬高至 `2.30m` 避免遮挡，并收紧篮子交互半径至 `2.25m` 防止跨台误投。
  - **适配手持/落篮比例与阿狸带路落点**（`FarmInteractable.cs`、`FarmTaskManager.cs`）：将放大后大号果蔬的手持缩放调整为 `0.86×`（前置 `z=0.78` 不穿模）、落篮缩放统一为 `0.72×` 稳妥坐入加大果篮；同步更新阿狸带路至分类台的落点至西南侧开阔草地。

- **2026-12-19（第 21 轮：同步阶段 A5 全部最新改动，更新汇报 PPT 与 5 分钟 Word 总讲稿）**：
  - 更新主汇报 PPT [小奥与阿狸_孤独症儿童智能评估与康复平台汇报.pptx](file:///c:/UnityProjects/guduxitong2/汇报材料/小奥与阿狸_孤独症儿童智能评估与康复平台汇报.pptx)（8 页 16:9，通过 0 报错与全画布边界校验）：
    - 同步 Unity 端由 6 项升级为 **7 项递进式微任务**（P4 新增带 `NEW` 标的第 7 张卡片「07 果蔬分类」），补齐东侧果蔬颜色分类台（无惩罚温和自纠错、`mistake_count` / `self_correction_count` 量化记录、交互拾取优先级）、静谧治愈彩蛋（陶罐/路牌 Q 弹音效 + 蝴蝶好奇绕肩 210° 不打扰主对话）、阿狸气泡自适应及中文直观命名快照 + 一键打开导出目录。
    - 同步更新 P5（Unity 55 秒视频看点导览）与全 8 页内置演讲者备注。
  - 同步更新干净排版 Word 总讲稿 [小奥与阿狸_5分钟演讲完整讲稿.docx](file:///c:/UnityProjects/guduxitong2/汇报材料/小奥与阿狸_5分钟演讲完整讲稿.docx)，与最新 PPT 逐页对齐（总时长稳控 **4 分 36 秒**）。
- **2026-12-19（第 20 轮：彩蛋改为纯粹 Q 弹音效与静谧蝴蝶环绕，不再触发阿狸对话/播报）**：
  - 移除 `FarmTaskManager.NotifyScenicCurioInteracted` 与 `UpdateButterflies` 中对 `PresentAliAmbientLine` 的调用：敲击陶瓷罐、碰路牌只保留 Q 弹动画 + 星尘 + 清脆音效，蝴蝶靠近只保留温柔绕飞，完全不打扰阿狸对话卡与语音。

- **2026-12-19（第 19 轮：取消小彩蛋顶部系统播报与界面剧透文案）**：
  - 移除 `FarmTaskManager.cs` 中触发景物小科普与蝴蝶绕飞时的顶部绿色系统 Toast 弹窗，并去掉通关提示及 `FarmHUDController.cs` 底部状态栏中的“探索彩蛋”字样，让彩蛋完全以自然、不打扰的方式静悄悄触发。

- **2026-12-19（第 18 轮：移除红蘑菇彩蛋交互，保留陶瓷罐/路牌科普与蝴蝶环绕）**：
  - 移除 `FarmSceneBuilder.cs` 中全部 4 朵红蘑菇（`Mushroom_06`）的 `ScenicCurio` 彩蛋挂载，恢复为纯场景装饰（避免在东侧分类台旁误触）；同步更新 `FarmTaskManager.cs` 离线提示及 `WIKI.md`、`开发文档.md`、`开发步骤清单.md`。

- **2026-12-19（第 17 轮：修复阿狸头顶气泡溢出 + 优化分类台拿取优先级 + 整体放大果蔬分类台）**：
  - **阿狸头顶气泡自适应不溢出**（`AliCompanion.cs` / `VoiceChatController.cs`）：在 `SetStatusBubble` 中开启 `BestFit` + 内边距 + 按文案长度动态调整胶囊宽度（`260~430px`），并将科普/彩蛋头顶简讯收紧至 12 字以内，彻底杜绝文字跑出橙色胶囊。
  - **果蔬拾取优先级优化**（`PlayerController.cs` / `FarmInteractable.cs`）：新增 `GetInteractionPriority()` 优先级机制——空手靠近分类台时果蔬优先级 `+20`（彻底不被前方篮子抢焦点），抱起果蔬后篮子优先级 `+20` 且桌上其余果蔬暂不抢焦点；同步将手持果蔬放大至 `1.02×` 并前置更清晰可见。
  - **放大东侧果蔬分类台**（`FarmSceneBuilder.cs`）：将暖木地垫扩大至 `4.65m × 3.25m`、展示桌加宽至 `3.65m`、4 枚果蔬放大至 `0.56~0.62m`（拾取半径 `3.25m`）、双色标篮放大至 `0.88m` 且间距拉宽至 `2.96m` 留出直通木台的宽敞过道，同时将篮子悬浮牌缩小前置不遮挡后方果蔬。

- **2026-12-19（第 16 轮：完成阶段 A5 全部 Unity 代码落地——东侧草地果蔬颜色分类台 + 景物 Q 弹科普彩蛋 + 蝴蝶好奇环绕）**：
  - **东侧草地果蔬颜色分类台（第 7 项任务 `SortProduce`）**：按用户选定位置在东侧开阔草地 `(11.0, 0, 1.55)` 通过 `FarmSceneBuilder.BuildProduceSortingStation` 一键构建暖木地垫、矮木展示台、绘本顶牌、4 枚红/黄交错摆放的复用 3D 果蔬（`6. aple`、`7. Banana`、`5. paprika`、`8. Orange`）及 2 组色标果蔬篮（`红色果蔬篮` / `黄橙果蔬篮`，含色标圆垫、篮内锚点与 `WorldBillboard` 色标牌）；并加入 `IsInsideReservedFarmZone` 防野草穿模。
  - **执行功能交互与温和纠错闭环**：扩展 `FarmInteractable.cs`、`FarmTaskManager.cs`、`FarmHUDController.cs`（升级 7 行任务卡）、`VoiceChatController.cs`（接入 `[GUIDE:sorting_station]` 与非阻塞 `PresentAliAmbientLine`）及 `RehabDataManager.cs`（新增 `mistake_count` 与 `self_correction_count` 字段），放对触发弧线 Q 弹落篮与暖金星尘，放错无刺耳报错、由阿狸轻声给出颜色线索引导自我纠正。
  - **场景治愈探索彩蛋**：在 `WavUtility.cs` 新增蘑菇波普音 / 陶罐咚咚敲击音 / 木路牌清脆马林巴音 / 柔和纠错轻音；为全场景 4 朵红蘑菇、2 只木屋陶瓷罐与中央十字路口路牌挂载 `ScenicCurio`，按 `E` 触发 Squash & Stretch Q 弹动画 + 星尘 + 专属音效 + 阿狸多句轮换小科普；同步升级 `FarmTaskManager.UpdateButterflies()`，小奥走近蝴蝶时触发「好奇飞近肩头上方 → 绕飞 210° 弧线 → 轻盈飞回花丛 + 14 秒冷却防打扰」自然交互。

- **2026-12-19（第 15 轮：新增两项农场功能方案入档——果蔬分类台 + 景物 Q 弹科普与蝴蝶好奇环绕）**：
  - 同步更新 [WIKI.md](file:///c:/UnityProjects/guduxitong2/WIKI.md)、[开发文档.md](file:///c:/UnityProjects/guduxitong2/开发文档.md) 与 [开发步骤清单.md](file:///c:/UnityProjects/guduxitong2/开发步骤清单.md)：正式立项 **阶段 A5** 两项新功能规格——
    1. **果蔬颜色 / 种类分类台（执行功能 + 规则理解训练）**：明确西北谷仓前坪选址、现有 3D 果蔬模型复用清单、放对奖励/放错温和纠错机制、第 7 项任务与档案数据扩展。
    2. **农场治愈探索彩蛋**：明确路边红蘑菇 / 陶瓷罐 / 十字路牌按 `E` 的 Q 弹动画 + 专属清脆音效 + 阿狸小科普，以及小奥靠近蝴蝶时触发好奇绕行半圈再飞离的自然交互状态机。

- **2026-12-19（第 14 轮：同步最新双端多档案与全功能改动，更新汇报 PPT 并生成两份干净排版 Word 讲稿）**：
  - 更新 8 页汇报 PPT [小奥与阿狸_孤独症儿童智能评估与康复平台汇报_最新版.pptx](file:///c:/UnityProjects/guduxitong2/汇报材料/小奥与阿狸_孤独症儿童智能评估与康复平台汇报_最新版.pptx)（因原 PPT 正处于打开状态自动另存为最新版）：补齐 Unity 端「多玩家独立档案管理弹窗 + `profiles/` 隔离 + `exports/` 单轮快照导出 + 防重叠 HUD」以及 Web 端「10 大核心功能全链路现场演示」排版与演讲者备注，总时长校核为 **4 分 36 秒（留 24 秒缓冲）**。
  - 新增干净可打印 Word 总讲稿 [小奥与阿狸_5分钟演讲完整讲稿.docx](file:///c:/UnityProjects/guduxitong2/汇报材料/小奥与阿狸_5分钟演讲完整讲稿.docx)（黑色大字纯口播正文 + 浅色操作提示框分离，含总控时间表、Unity 55 秒分镜与评委 QA）。
  - 新增专项 Word 演示稿 [Web网站现场全功能演示讲稿.docx](file:///c:/UnityProjects/guduxitong2/汇报材料/Web网站现场全功能演示讲稿.docx)：完整覆盖网站全部 10 大功能模块，提供 **版本 A（70 秒五分钟内嵌全功能串讲）** 与 **版本 B（2 分 30 秒答辩详讲版）** 及现场防翻车自检表。
- **2026-12-19（第 13 轮：修复顶部 Toast 溢出折行、右上角状态卡文字重叠与右侧胶囊对齐）**：
  - 在 `FarmHUDController.cs` 新增 `ApplyCleanLayoutPolish()` 运行时自愈排版（无需重新生成场景即刻生效），并同步更新 `FarmSceneBuilder.cs`：
    - 右上角 `StatusPanel` 调整至 `436×156`，为 `keyStatusText` 与 `archiveStatusText` 开启单行 `BestFit` + `VerticalWrapMode.Truncate`，将档案路径精简为 `档案[昵称]：短文件名`，并与底部两枚按钮留足垂直间距，彻底消除文字互压与遮挡按钮。
    - 顶部 `ToastPanel` 改为不换行星标 `★\u00A0` + 按文案长度动态计算胶囊宽高（限宽 `340~600px`、偏移 `x=-32` 居中避开左右面板）+ 宽内边距与 `BestFit`，快照导出提示改用省略短文件名，彻底解决文字冲出绿底与 `★` 孤行问题。
    - 统一右侧 3 枚工具胶囊（`收起全部 (Tab)` / `♪ 音乐开 (M)` / `◆ 档案`）等宽 `132×34`，并将微软雅黑缺字 Emoji（`👤`/`📤`/`🧹`）替换为雅黑原生符号，消除空白错位。
- **2026-12-19（阶段 C：生成 5 分钟双端汇报 PPT 与演讲逐字稿/演示手册）**：
  - 在 `汇报材料/` 下生成 8 页 16:9 宽屏可编辑汇报 PPT [小奥与阿狸_孤独症儿童智能评估与康复平台汇报.pptx](file:///c:/UnityProjects/guduxitong2/汇报材料/小奥与阿狸_孤独症儿童智能评估与康复平台汇报.pptx)：嵌入真实项目绘本插画素材（阳光农场场景图、小奥/阿狸水彩头像、太阳徽章与 6 项任务圆标），覆盖痛点破局、三层架构与双向数据流、Unity 6 项微任务与 AI 主动领路、55 秒 Unity 视频演示 16:9 专属影院页、Web 双视角思路、60 秒 Web 现场演示 4 步导览页与工程亮点总结，并在每页演讲者备注内置精确口播提词与计时。
  - 配套撰写 [5分钟演讲稿与演示手册.md](file:///c:/UnityProjects/guduxitong2/汇报材料/5分钟演讲稿与演示手册.md)：按 240 字/分精确校核总时长在 **4 分 35 秒～4 分 45 秒**（严控 5 分钟内），含全局时间轴、逐页精校口播稿、Unity 55 秒录屏分镜表、PPT 插视频步骤、Web 60 秒现场点击路线与断网兜底方案、评委高频 QA 备忘。

- **2026-12-19（第 13 轮补充：快照直观中文命名 + 一键打开并高亮导出文件夹）**：
  - 将 `RehabDataManager.ExportCurrentSessionSnapshot()` 导出文件名改为 `{昵称}_{yyyy-MM-dd}_{HH点mm分}_本轮农场档案_{N}项任务.json`（如 `小奥_2026-12-19_17点28分_本轮农场档案_6项任务.json`），一眼辨认孩子、时间与完成数。
  - 在档案管理弹窗新增 **`📂 打开导出文件夹`** 按钮（调用 Windows `explorer.exe /select` 直接打开 `database/exports/` 并高亮选中刚导出的文件）。
- **2026-12-19（第 13 轮：Unity 端全面升级为多玩家个人独立档案系统）**：
  - 升级 `RehabDataManager.cs` 为多用户档案存储引擎：维护 `database/profiles_index.json` 索引，每位儿童拥有完全隔离的 `database/profiles/rehab_archive_<user_uid>.json` 与独立 SQL 导出脚本（首次运行自动无损迁移原有 `rehab_archive.json` 到 `xiaoao_001`）；支持随时切换玩家、新建干净档案（自动生成唯一 `user_uid` 完美对接网页端防串档检测）、清空当前档案、删除档案以及一键导出「仅本轮 Session」的独立快照（`database/exports/rehab_<uid>_<session>.json`）。
  - 在 `FarmHUDController.cs` 中新增右上角 **`👤 <昵称> · 档案`** 按钮与绘本风「玩家个人档案管理弹窗」（支持滚动列表切换/删除、新建孩子昵称与年龄、导出本轮快照、清空当前记录，弹窗打开时自动暂停移动与按键交互，按 `Esc` 关闭）。
  - 联动 `VoiceChatController.cs` 与 `PlayerController.cs`：切换玩家时自动重置农场任务与阿狸对话记忆上下文，并动态同步角色头顶蓝胶囊名牌、对话气泡称呼、快捷打招呼与 DeepSeek System Prompt 中的孩子昵称，实现多人体验零串档。
- **2026-12-19（第 12 轮：右侧花田升级为 72 朵更娇俏密集的花海）**：
  - 将 `FarmSceneBuilder.BuildFencedFlowerField` 中的花田阵列从 `6×6`（36 朵，高 `0.48m ~ 1.18m`）升级为 `9×8`（**72 朵**，高 **`0.28m ~ 0.62m`**），同步缩小嫩芽至 `0.62 ~ 0.92` 倍并优化花田内分布抖动；在 `FarmInteractable.cs` 中让播种/盛开波浪间隔按花朵数量自适应，保持约 `1.35s` 丝滑波浪绽放节奏。
- **2026-12-19（第 11 轮补丁：修复指引光柱粒子 `VelocityOverLifetime` 曲线模式不一致刷屏报错）**：
  - 修复 `AliCompanion.cs` 中 `_beaconSparkles.velocityOverLifetime` 仅将 `y` 设为 `TwoConstants` 而 `x/z` 仍为默认 `Constant` 导致的 Unity 运行时刷屏报错 `Particle Velocity curves must all be in the same mode`（显式统一 `x/y/z` 与 `orbitalX/Y/Z` 曲线模式）。
- **2026-12-19（第 11 轮：新增治愈田园无缝循环背景音乐 + 语音/播报智能闪避 + 音乐开关）**：
  - 合成 40 秒 F 大调 96 BPM 治愈田园风立体声无缝循环背景音乐 [farm_sunny_bgm.wav](file:///c:/UnityProjects/guduxitong2/unity/gudu/Assets/Resources/Audio/farm_sunny_bgm.wav)（原声拨弦吉他/竖琴分解和弦 + 暖木马林巴主旋律 + B 段温柔陶笛复调 + 温暖低音 + 轻柔晨间远景鸟鸣 + 循环立体声房间混响，无缝衔接无咔哒声）。
  - 在 `FarmTaskManager.cs` 中接入自动循环淡入播放与**智能闪避（Auto-Ducking）**：按住 `V` 录音时自动平滑压低至 `0.02` 防麦克风串音，阿狸 TTS 播报时压低至 `0.09` 保证人声清晰，结束后平滑回升至 `0.28`。
  - 在 `FarmHUDController.cs` 中新增右上角 **`♪ 音乐开 / ♪ 静音 (M)`** 胶囊开关按钮及键盘 `M` 快捷键，支持一键静音与恢复。
- **2026-12-19（第 10 轮：按需分级特效提示 + 三大 HUD 面板独立折叠与 Tab 一键全收 + 防裁切紧凑排版）**：
  - **按需分级提示特效（避免常态杂乱遮挡）**：改造 `FarmInteractable.cs`、`FarmTaskManager.cs` 与 `VoiceChatController.cs`，平时农场保持自然清爽无满地大光环；仅在 **① 小狸主动提示/带路指向某交互物** 或 **② 玩家超过 `8` 秒（`idleHintDelaySeconds` 可调）未完成新交互** 时，才为目标交互物体开启明显呼吸缩放 + 适度暖光自发光（大风车限幅防发白）+ 精致地面光环 + 升空微光星尘，交互完成即自动熄灭并重置计时。
  - **HUD 独立收起 + 一键全收（`Tab`）+ 防裁切排版**：在 `FarmHUDController.cs` 与 `FarmSceneBuilder.cs` 中为左上任务卡、右上状态卡、底部阿狸对话卡分别加入「收起」按钮与收起态迷你胶囊（对话卡收起时仍保留阿狸小头像与实时录音/最新简讯显示，并将 `InteractPrompt` 自动降至底部上方）；新增右上角「收起全部 / 展开界面（`Tab`）」一键切换；同时将 `CanvasScaler.matchWidthOrHeight` 调整为 `0` 并收紧三大卡片尺寸，彻底消除窄屏/小窗下边缘裁切与挡画面问题。
- **2026-12-19（第 9 轮：绘本风 UI 精灵升级 + 蝴蝶流光尾迹 + 指引光柱信标 + 可交互物体高可见度呼吸发光）**：
  - **绘本风 UI 贴图与 HUD 升级**：在 `unity/gudu/Assets/Resources/UI/` 生成 12 张治愈水彩绘本风 PNG 精灵（阿狸/小奥圆框插画头像、6 项专属任务插画圆标、太阳嫩芽标题徽章、木纹奶油 9-Slice 卡片底板、嫩绿标题横幅与立体高光胶囊按钮）；升级 `UIStyleHelper.cs`（自动兼容 Sprite/Texture2D 九宫格加载并内置 `FarmVfxHelper` URP 特效纹理/网格工厂）、`FarmHUDController.cs`（任务图标、插画头像切换、Toast/提示条微动效）与 `FarmSceneBuilder.cs`（自动配置 Sprite/9-Slice 导入参数与宽敞绘本 HUD 布局）。
  - **蝴蝶飞舞流光特效**：在 `FarmTaskManager.cs` 中为全部 4 只振翅蝴蝶挂载差异化柔和糖果色 URP Additive `TrailRenderer` 流光尾迹与世界空间飘散四角星尘 `ParticleSystem`。
  - **阿狸指引目的地超醒目特效**：在 `AliCompanion.cs` 中将原有的小圆盘升级为「双层冲天暖金半透明光柱 + 地面旋转魔法主环 + 双层扩散声呐脉冲波纹 + 高空悬浮发光向下箭头与旋转星钻 + 螺旋升空星光粒子 + 暖金点光源」，并为阿狸领路过程新增随行金色星尘尾迹。
  - **可交互物体全天候发现呼吸感**：在 `FarmInteractable.cs`（及 `AppleItem.cs`）中实现未靠近即持续生效的发现呼吸机制——种子袋/水壶/果篮/红苹果均具备明显呼吸缩放 + 材质 `_EmissionColor` 暖光脉动 + 地面呼吸光环（红苹果改为高空树冠星芒光晕）+ 轻盈升空微光星尘；同步补齐花田（按播种/浇水阶段自动切换暖金/水蓝光环与星尘）与交互大风车的发光呼吸发现提示，靠近聚焦时自动加强节奏，完成或拾取后自动收起。
- **2026-12-19（阶段 B 修复：全页面昵称与伙伴名随个人档案实时联动）**：
  - 修复切换个人档案（如切换为「点点」）后页面顶部标题、输入框提示、农场记忆副标题、鼓励卡标题、求助 KPI 及演示样例对话仍残留「小奥 / 阿狸」静态文案的问题，全部接入 `renderProfileNameBindings` 动态联动。
- **2026-12-19（阶段 B 升级：多用户个人专属档案隔离 + 6 项可切换对话模式）**：
  - 新增顶部「个人专属档案切换器 + 档案管理弹窗」（`gudu_profiles_store_v2`），支持新建、切换、删除多个儿童/用户档案；每个档案完全隔离保存自己的聊天记录、Unity 农场档案、五维评估、趋势折线图与康复任务处方（新建档案默认干净空白，导入 Unity 档案时自动检测 `user_uid` 防串档）。
  - 将阿狸下方 5 个表情按钮升级为 6 项真正的「对话模式切换」（`自动 / 平静 / 开心 / 倾听 / 安慰 / 鼓励`），选中后同步驱动 DeepSeek System Prompt 指令、演示模式专属回复风格与阿狸表情，并修复「朗读回复」胶囊按钮换行排版。
- **2026-12-19（阶段 B 修复：演示模式否定情绪识别 + 一键导入本地 `secrets.json`）**：
  - 修复 `docs/app.js` 演示模式中「我不开心 / 不高兴 / 不喜欢」等否定短语误命中正面关键词导致阿狸回复错位及重复的问题；同步修正演示评估打分对否定情绪的识别，并加入多句共情轮换防重复。
  - 在设置弹窗中新增「一键从本地 `secrets.json` 导入 DeepSeek Key」（纯前端读取并仅存浏览器 `localStorage`，不上传入库），方便本地秒切「DeepSeek 实时模式」。
- **2026-12-19（阶段 B：完成 `docs/` 纯静态双视角心理评估与康复看板网页）**：
  - 在 `docs/` 创建零构建静态单页应用（`index.html`、`styles.css`、`app.js`），采用治愈暖色系双标签页设计（儿童「阿狸心理陪伴与评估室」+ 家长/康复师「农场行为复盘看板与处方中心」）。
  - 实现 2D 动态 SVG 阿狸（呼吸、眨眼、摇尾、说话动嘴、5 种情绪表情切换 + 可选浏览器语音朗读），以及导入 `rehab_archive.json` 后的「阿狸记住 Unity 农场经历」主动关怀开场。
  - 实现 DeepSeek 实时共情对话与五维结构化心理评估（Chart.js 五维雷达图、情绪关键词、儿童鼓励卡与家长观察建议），Key 仅存浏览器 `localStorage` 并提供完整无 Key 智能演示模式。
  - 实现家长看板（拖拽导入/样例加载、4 项 KPI、任务耗时与求助复合图、Unity 对话时间轴）、加分项 5（多期情绪变化趋势折线图与本地历史管理）及加分项 6（康复师任务处方配置与 `farm_config.json` 一键导出，预留 Web → Unity 反向联动接口）。
- **2026-12-19（第 8 轮：新增「问路 → 小狸 3D 主动领路」全链路交互）**：
  - 在 `AliCompanion.cs` 实现完整 3D 领路状态机（`StartGuidingTo` / `StopGuiding` / `ResetPositionToHome`）：支持球体检测平滑绕障小跑、领先超过 `4.6m` 自动停步回头呼唤并等小奥跟上（`<= 3.1m` 继续出发）、抵达目标侧前方留出交互空间、URP 发光地面光环 + 旋转金菱形指引信标，以及到达欢呼提示。
  - 在 `FarmTaskManager.cs` 新增中文自然问路意图解析（`TryParseGuideIntent`）与全交互点路由（`TryStartAliGuide`）：支持「水壶 / 种子袋 / 阳光花田（精准带到西侧敞开入口）/ 最近未采红苹果 / 收获果篮 / 旋转大风车 / 不知道做什么（自动带去下一步任务）」，并自动处理已手持水壶/种子袋等边界状态；交互完成或重开本轮时自动关闭信标并复位。
  - 在 `VoiceChatController.cs` 升级 DeepSeek System Prompt 接入隐藏指令标签 `[GUIDE:watering_can / seed_bag / flower_patch / apple / basket / windmill / next]`（展示与 TTS 朗读前自动清洗标签），并与本地意图解析双保险联动，无论语音、打字、快捷求助还是离线模式都能边回复边带路。
- **2026-12-19（第 7 轮：1:1 对标概念效果图重排场景 + 手绘渐变草地与柔边弯曲泥土路）**：
  - 将目标场景效果图保存至 `docs/assets/farm_concept_art.jpg` 并同步嵌入 `WIKI.md` 与 `开发文档.md`。
  - 在 `FarmSceneBuilder.cs` 新增 `GetOrCreatePainterlyGroundMaterial()` 与 `EvaluatePathSignedDistance()`：程序化生成 `1024×1024` 手绘动森风草地与弯曲柔边泥土路贴图（`Assets/GeneratedMaterials/Tex_FarmGround.png`），包含多层暖阳嫩绿/春绿/苔绿渐变、笔触草纹、草缘波浪羽化泥土小径与地标脚下接触柔影，彻底取代原有的直角方块泥土盒。
  - 基于同一道路距离场沿泥土路边缘自动密布 100+ 簇 `Grass_01~12` 3D 青草与零星野花（自动避开泥土中心、互动花田沃土与建筑基座）。
  - 严格按效果图 1:1 重排全场景构图：中央十字路口（路牌 + 4 盏对称路灯 + 小奥/阿狸/果篮）、正北 2×2 苹果树大道、左/右/右上 3 座旋转大风车、西南木屋 + 左下丰收手推车/南瓜/西瓜/橙子 + 木桩双红蘑菇、西北红顶谷仓、右下木栅栏花田（种子袋/水壶/园艺铲/蝴蝶）、南侧敞开围栏入口、4 棵粉色花树与北/西/东松阔远景森林。
- **2026-12-19（第 6 轮补充修复：苹果树冠贴挂 + 更换可爱种子袋）**：
  - 在 `FarmSceneBuilder.BuildAppleTree` 中新增 `FindAppleCanopyPositions`，通过临时 `MeshCollider` 沿南侧 3 个方位角向树冠做射线检测，将每棵果树的 3 颗红苹果（缩放至 `0.48m`）精准嵌挂在绿叶树冠表面（约 1/3 嵌入叶丛、2/3 探出），彻底解决苹果悬空在树冠下方的问题，并扩大水平采摘半径至 `3.2m`。
  - 将可拾取「花种子袋」（`Pickup_SeedBag`）由原先较暗沉的麻布袋替换为 `农场物品模型/24. fertilizer.fbx`（暖黄绿叶徽章立体种子袋，高度 `0.72m`，正面朝向镜头）。
- **2026-12-19（第 6 轮：全面接入 LowPolyNaturePack + 农场物品模型 + URP 暖阳氛围升级）**：
  - 筛选并集成 `LowPolyNaturePack` 53 个 URP 低模预制体：替换原始方块木屋（`House_01`）、外围及花田木栅栏（`Fence_01/02/05`）、4 棵苹果树（翠绿阔叶 `Tree_12/10/11/06` + 树干碰撞体），新增石板汀步小径（`Tile_01~07`）、十字路口指示牌（`Pointer_01`）、4 盏带暖光点光源的木质路灯（`Lantern_01`）、真实木桩与红顶蘑菇（`Stump_01~04`、`Mushroom_01~06`）、灌木/青草/围栏外野花/山石以及北/西/东三面远景森林（含 3 棵粉色花树 `Tree_04/05`，南侧保持通透不遮挡镜头）。
  - 筛选并集成 `Assets/Art/Models/农场物品模型` 7 款轻量高质量 Blender FBX（自动清除多余 `Camera`/`Light` 节点）：真实 3D 红苹果（`6. aple.fbx`，同步用于果树与果篮）、西北红顶谷仓（`16. farm barn.fbx`）、农家手推木车（`14. cart.fbx`）、南瓜/西瓜/橙子丰收角及花田外侧园艺铲（`13. shovel.fbx`）。
  - 全面升级 URP 光照与画面质感：切换为三段暖阳环境光（`AmbientMode.Trilight`）+ 柔和线性远景雾 + 扩展 `78m × 70m` 辽阔草地；为主摄像机开启 URP 后处理与 FXAA 抗锯齿，并生成全局 `Assets/Settings/FarmVolumeProfile.asset`（ACES 色调映射、轻柔 Bloom、微弱暗角、暖色白平衡与色彩饱和/对比度调优）。
  - 完整保留原有 6 项康复任务、空沃土花田播种出芽→水壶浇水 36 朵繁花盛开、3 座旋转大风车与 4 只振翅蝴蝶互动闭环。

- **2026-12-19（第 5 轮：种子袋播种→水壶浇水 36 朵繁花 + 分体大风车风叶旋转）**：
  - 接入新版分体式 `大风车2.0`（`polySurface28` 风叶 + `polySurface42` 塔身），自动解包创建风叶轮毂枢轴 `WindmillBladePivot`；全部 3 座大风车风叶持续迎风顺滑转动，左入口大风车按 `E` 触发 `320°/s` 加速旋转 + 风铃音效与粒子。
  - 新增可拾取「花种子袋」（左手持握，复用 3D 麻布袋模型，与右手小水壶分列右侧花田入口两侧），打造完整园艺闭环：**空沃土花田（移除所有绿花丛、零提前开花）→ 拿种子袋按 E 撒种冒出 36 颗嫩绿小芽 → 拿水壶按 E 浇水 → 36 朵大小不一（0.48m~1.18m）繁花波浪盛开**。
  - 6 项康复任务与 HUD、AI 引导上下文全部同步更新为「打招呼 / 拿种子袋播种 / 拿水壶浇水开花 / 采 3 苹果 / 放果篮 / 加速大风车」。
- **2026-12-19（第 4 轮：右侧木栅栏茂密花田 + 浇水前隐藏花朵）**：
  - 将花田移至用户圈定的右侧空地 `(8.8, 0, -4.8)`，用低矮木栅栏围出 `5.6m × 4.8m` 花田（西侧留 `2.0m` 敞开入口，铺深色松软沃土 `Mat_FlowerSoil` + 7 簇茂密绿色 `花丛` 打底），并将唯一小水壶置于花田入口旁 `(4.1, 0, -4.5)`。
  - 花田内密植 **20 朵大小不一（0.50m~1.18m）** 的花朵并在场景生成阶段即收起隐藏（序列化保存 `flowerFullScales`），彻底解决按 `E` 浇水前花已提前盛开的问题；浇第 1 次水由近及远冒芽、浇第 2 次水整片繁花波浪绽放并微风摇曳。
- **2026-12-19（第 3 轮：单水壶拾取 + 大片花丛 + 6 项康复任务 + STT 诊断）**：
  - 实测诊断百度 STT `3302` 报错：当前 `secrets.json` 密钥调用 `1537`/`1536`/`80001` 均返回 `6: No permission to access data`，属百度应用权限未绑定语音识别；同时在 `VoiceChatController.cs` 加入标准版(`1537`)→极速版(`80001`)自动兜底与明确排错提示。
  - 场景改为仅保留 **1 个可拾取小水壶**（按 `E` 挂在小奥右手随身携带，浇水时倾斜喷水花）；左侧整合为 **1 整片「阳光花丛」**（花坛 + 绿植 + 8 朵成簇花朵），需先拿水壶才能按 `E` 浇水让整片花丛分 2 阶段波浪式盛开。
  - 农场康复任务扩展至 **6 项**（`打招呼 / 拿水壶 / 给花丛浇水开花 / 采 3 个苹果 / 放进果篮 / 转动祈愿小风车`），同步升级 6 行紧凑圆角 HUD、AI 方位引导与 `PlayerController` 自定义交互距离判定。
- **2026-12-19（第 2 轮：轴向修复 + 蝴蝶振翅 + Wiki）**：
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

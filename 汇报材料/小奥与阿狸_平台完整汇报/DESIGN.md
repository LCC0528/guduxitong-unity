# DESIGN.md — 小奥与阿狸 · 孤独症儿童智能评估与社会适应康复平台（完整版汇报）

## 全局视觉约定

### ① 画布与安全区
- 画布 1280×720（16:9）；padding 上下左右各 60px；内容区 1160×600（y 60–660）
- 四区纵向区间：页眉 60–84（14px 眉题 + 1px 细线）／标题 108–165／正文 189–646／页脚 670–700（14px，页码右对齐）
- 出血仅限封面；目录、章节、结尾页无页尾

### ② 配色方案（教育培训行 + 项目自有暖橙作强调色）
| 角色 | 取值 | 用途 |
| --- | --- | --- |
| 底色 bg | `#FFFFFF` | 页面背景 |
| 正文色 | `#16211C` | 标题 / 正文 |
| 主色 accent | `#2EC58C` | 顶条 / 编号 / 结论条底 / 图表主系列（满底字用正文色） |
| 主色深档 accent_t | `#1E805B` | 文字态主色（关键数字、结论短语） |
| 辅色 | `#5BEAB4` | 图表第二系列 / 辅助色块（不作卡片底） |
| 强调色 | `#E8833A` | 项目暖橙（取自阿狸头像描边），差异标记，一页 ≤1 处 |
| 浅色 | `#E8F5EF` | 卡片底 / 浅底块 |
| 分隔色 | `#CFE9DD` | 1px 细线、表格线 |
| 辅助字 muted | `#5A665F` | 页眉、注释、来源 |
| 图表系列色 | `#2EC58C` / `#5BEAB4` / `#E8833A` / `#1E805B` / `#8A9A91` / `#CFE9DD` | |
| 语义色 | 下降/未达标 `#C0392B` | 仅在有涨跌语义时使用 |

色彩面积：主色 Hero 页 15–20%，其余页 ≤5%；辅色 ≤20%；强调色一页 ≤1 处。

### ③ 字体系统
- 中文标题 / 正文：`Microsoft YaHei`（700 / 400），中西文同字体；大数字同样使用该字体加粗
- 字号阶梯：封面主标 76 / 章节大字 64 / 巨型数据 72–88 / 页面主标 34 / 卡片小标 22–24 / 正文 18 / 标签 16 / 页脚 14

### ④ 视觉母题
- 内容页主标题下 1 条贯通内容区的 1px 细线（`#CFE9DD`），全篇只落主标题一处，不下放到卡片

### ⑤ 配图清单
| 文件 | 用途 | 生成方式 | 真实内容 | 使用页 |
| --- | --- | --- | --- | --- |
| `assets/farm_concept.jpg` | 封面主视觉 / 场景页证据 | material（`docs/assets/farm_concept_art.jpg`） | 阳光小农场目标效果图：小奥、阿狸、木屋、谷仓、3 座风车、苹果树、花田 | P1、P7 |
| `assets/avatar_ali.png` | 儿童评估室角色锚点 | material（Unity `Resources/UI`） | 阿狸水彩头像 | P12 |
| `assets/avatar_xiaoao.png` | 角色对照 | material | 小奥水彩头像 | P12 |
| `assets/emblem.png` | 结尾页标识 | material | 太阳嫩芽徽章 | P18 |
| `assets/icon_greet/seed/water/apple/basket/windmill.png` | 7 项微任务图标 | material | 6 张任务插画圆标 | P8 |
| 内联 SVG | 架构图 / 五维雷达 / 流程链 / 分类台图标 | SVG | 结构化图形 | P5、P8、P9、P12 |

---

## 逐页字段表

### P1 封面
- title：小奥与阿狸 · 孤独症儿童智能评估与社会适应康复平台
- type：cover / role：hero / rhythm：peak
- layout：满版图 + 渐变蒙层（a）
- visual：L1 `farm_concept.jpg` 全出血，底部由深到透明的蒙层
- density：字数约 40 / 图片 1 张 / 留白约 35%
- anti_pattern：禁止居中三卡片；禁止在封面放数据与页尾
- description：主视觉为农场目标效果图，底部压深色蒙层放标题「小奥与阿狸」与副标「孤独症儿童智能评估与社会适应康复平台」，右下角一行交代双端构成与日期。

### P2 目录
- title：汇报内容
- type：catalog / role：supporting / rhythm：valley
- layout：经典纵排（a）
- visual：无图，编号 + 章节名 + 起始页码三列对齐，行间 1px 细线
- density：字数约 60 / 图片 0 张 / 留白约 45%
- anti_pattern：禁止写章节简述；禁止卡片容器与行底色
- description：列出 01 背景与总体设计、02 Unity 3D 农场康复训练端、03 Web 心理评估与康复看板、04 数据闭环与工程实现四章及起始页码。

### P3 章节 01
- title：01 背景与总体设计
- type：section / role：transition / rhythm：transition
- layout：极简章节条（c）
- visual：超大章节编号 + 章节名 + 一行概述
- density：字数约 30 / 图片 0 张 / 留白约 55%
- anti_pattern：禁止四卡片预览；禁止铺满正文段落
- description：从康复训练的三个现实问题切入，说明平台为什么做成「3D 训练 + 心理评估」双端。

### P4 痛点与闭环
- title：三个现实问题，决定了双端形态
- type：content / role：supporting / rhythm：valley
- layout：三栏非均分（c）+ 流程链（g）+ 结论条
- visual：三条痛点块 + 演练→评估→处方 流程链 SVG
- density：字数约 230 / 图片 0 张 / 留白约 20%
- anti_pattern：禁止三张等宽卡片；禁止把闭环画成并列卡片
- description：训练枯燥难开口、静态量表有抵触、行为与评估割裂三条痛点；下方用流程链串起「农场演练 → Web 评估 → 处方反哺 Unity」的闭环，底部结论条收口。

### P5 总体架构
- title：三层架构，双端共用一份康复档案
- type：content / role：hero / rhythm：peak
- layout：层级架构图（j）
- visual：内联 SVG 三层架构图（交互层 / AI 能力层 / 数据层）+ 语音链路箭头
- density：字数约 150 / 图片 0 张（SVG 1 幅）/ 留白约 15%
- anti_pattern：禁止把架构画成并列卡片；禁止出现远程渲染图
- description：Unity 6 训练端与 GitHub Pages 静态 Web 端并列在上层；中层是百度 STT、DeepSeek、百度 TTS 三个 AI 能力；下层是 JSON/SQL 康复档案。箭头标出「按住 V 录音 → 识别 → 大模型 → 童声播报」与「档案导出 ⇄ 处方回传」两条主链路。

### P6 章节 02
- title：02 Unity 3D 农场康复训练端
- type：section / role：transition / rhythm：transition
- layout：章节大字（a）
- visual：超大章节编号 02 + 章节名 + 一行概述
- density：字数约 30 / 图片 0 张 / 留白约 55%
- anti_pattern：禁止四卡片预览；禁止铺满正文段落
- description：进入 Unity 端，交代这一章讲场景、任务、AI 语音与温和反馈四件事。

### P7 场景与美术
- title：45° 动森风农场，场景由脚本一键生成
- type：content / role：supporting / rhythm：valley
- layout：左图右文（a）
- visual：L1 `farm_concept.jpg` 占左 58%，右侧场景分区说明
- density：字数约 210 / 图片 1 张 / 留白约 18%
- anti_pattern：禁止 50:50 对半分；禁止把效果图说成实机截图
- description：左图为场景目标效果图（1:1 对标实现），右侧说明 45° 固定斜俯视角防眩晕、场景分区（中央十字路口、苹果树大道、三座风车、木屋谷仓、木栅栏花田、东侧分类台）以及 `FarmSceneBuilder.cs` 一键生成、程序化手绘草地贴图。

### P8 七项递进微任务
- title：七项微任务，从开口到规则判断逐级递进
- type：content / role：supporting / rhythm：valley
- layout：编号块网格（C3，两行 4+3）
- visual：6 张项目任务插画图标 + 1 枚同风格 SVG 分类图标
- density：字数约 240 / 图片 7 张小图标 / 留白约 15%
- anti_pattern：禁止七张等宽卡片横排；禁止把任务画成无序并列
- description：01 打招呼、02 播种、03 浇水开花、04 采苹果、05 放果篮、06 转风车、07 果蔬颜色分类，每项标出训练目标（沟通启动、顺序因果、精细动作、分享归位、执行功能）。

### P9 AI 语音全链路与主动领路
- title：按住 V 说一句话，阿狸既回答也带路
- type：content / role：supporting / rhythm：valley
- layout：流程链（g）+ 下方两栏说明
- visual：6 步流程链 SVG + 右侧两条说明
- density：字数约 250 / 图片 0 张 / 留白约 15%
- anti_pattern：禁止把链路画成卡片堆叠；禁止省略兜底方案
- description：录音 → 百度 STT → DeepSeek（注入任务进度与方位）→ `[GUIDE:...]` 指令解析 → 百度 TTS 童声 → 阿狸 3D 绕障领路并点亮金光柱；下方说明文字输入兜底与 8 秒闲置才提示的按需特效。

### P10 分类台与温和纠错
- title：放错不扣分，只给线索让孩子自己改
- type：content / role：supporting / rhythm：valley
- layout：对比式（h）
- visual：左右对照（放对 / 放错）+ 底部记录字段条
- density：字数约 220 / 图片 0 张 / 留白约 18%
- anti_pattern：禁止用红绿对错色块制造惩罚感；禁止等宽双栏
- description：东侧果蔬颜色分类台，左栏放对：弧线落篮、清脆音效、暖金星尘、阿狸表扬；右栏放错：不播报错音、不扣分、果蔬轻晃留在手中、阿狸给颜色线索。底部列出档案记录的完成耗时、首次准确率、`mistake_count`、`self_correction_count`。

### P11 章节 03
- title：03 Web 心理评估与康复看板
- type：section / role：transition / rhythm：transition
- layout：极简章节条（c）
- visual：超大章节编号 03 + 章节名 + 一行概述
- density：字数约 30 / 图片 0 张 / 留白约 55%
- anti_pattern：禁止四卡片预览；禁止铺满正文段落
- description：进入 Web 端，交代儿童陪伴评估室与家长康复师看板两个视角。

### P12 儿童陪伴评估室
- title：阿狸记住农场经历，再顺势聊出情绪
- type：content / role：supporting / rhythm：valley
- layout：左角色锚点 + 右五维雷达（l）
- visual：`avatar_ali.png` / `avatar_xiaoao.png` + 内联 SVG 五维雷达图
- density：字数约 230 / 图片 2 张 / 留白约 15%
- anti_pattern：禁止把雷达图做成实心饼图；禁止省略「非医疗诊断」边界
- description：导入 Unity 档案后阿狸主动提起浇花摘苹果；6 种对话模式（自动 / 平静 / 开心 / 倾听 / 安慰 / 鼓励）驱动大模型语气；对话后输出情绪标签与五维评分（情绪愉悦度、情绪平稳度、社交沟通意愿、表达流畅清晰度、安全感指数），并注明 AI 辅助参考、非临床诊断。

### P13 家长与康复师看板
- title：真实档案复盘，薄弱环节一眼可见
- type：content / role：supporting / rhythm：valley
- layout：数据展示（l）+ 读数条
- visual：`barChart` 各任务平均耗时（样例档案实测）+ 右侧读数条与处方导出说明
- density：字数约 220 / 图表 1 张 / 留白约 15%
- anti_pattern：禁止用虚构数据；禁止图表无解读
- description：用样例档案（点点，9 轮训练、35 条任务记录）实测均值作柱状图，指出打招呼耗时最长、采苹果是唯一出现求助的任务；右侧说明任务耗时与求助复合图、Unity 对话时间轴、多期趋势折线，以及导出 `farm_config.json` 回传 Unity。

### P14 章节 04
- title：04 数据闭环与工程实现
- type：section / role：transition / rhythm：transition
- layout：章节大字（a）
- visual：超大章节编号 04 + 章节名 + 一行概述
- density：字数约 30 / 图片 0 张 / 留白约 55%
- anti_pattern：禁止四卡片预览；禁止铺满正文段落
- description：进入数据与工程，交代表结构、档案隔离、工程规模与进度。

### P15 数据结构与档案隔离
- title：四张表撑起档案，每个孩子一份独立数据
- type：content / role：supporting / rhythm：valley
- layout：表格壳（D10）+ 右侧说明
- visual：四表结构 Table + 档案隔离说明
- density：字数约 230 / 表格 1 张 / 留白约 12%
- anti_pattern：禁止裸表格无框线；禁止把字段说明堆成段落
- description：`users` / `rehab_tasks` / `dialogue_logs` / `psych_assessments` 四表及关键字段；右侧说明 `profiles/` 按 `user_uid` 隔离、单轮快照导出、`rehab_archive.json` 与 `.sql` 双格式落盘。

### P16 工程规模与进度
- title：一天冲刺落地，双端代码均已跑通
- type：content / role：supporting / rhythm：valley
- layout：KPI 组 + 阶段进度条（D1 + D9）
- visual：左侧工程规模 KPI，右侧阶段进度列表
- density：字数约 230 / 图表 0 张 / 留白约 15%
- anti_pattern：禁止 KPI 等大平铺；禁止把进度写成纯文字
- description：Unity 16 个 C# 脚本约 1.1 万行、Web 三文件约 4700 行、7 项任务、9 轮真实训练记录；右侧阶段 0、A1–A5、B 已完成，阶段 C 进行中，并列出两项待验收事项。

### P17 亮点、边界与展望
- title：轻量可落地，隐私可控，边界写清楚
- type：content / role：hero / rhythm：peak
- layout：三条编号块 + 底部声明条
- visual：三条要点 + 底部深色声明条
- density：字数约 200 / 图片 0 张 / 留白约 25%
- anti_pattern：禁止写成万能优势罗列；禁止省略 AI 辅助非诊断的边界
- description：一条讲轻量落地（编辑器一键建景、网页零部署），一条讲隐私（密钥不入库、档案本地隔离），一条讲下一步（Unity 读取处方配置、GitHub Pages 上线）；底部声明条写明定位为家庭陪伴与康复训练辅助参考，不构成医疗临床诊断。

### P18 结尾
- title：让每一次探索都被看见
- type：ending / role：hero / rhythm：peak
- layout：收束金句 + 落款（b）
- visual：`emblem.png` 小徽章 + 收束句 + 落款
- density：字数约 40 / 图片 1 张 / 留白约 50%
- anti_pattern：禁止只写「谢谢」占满一页；禁止出现页尾
- description：一句收束语「让每一次探索都被看见、被科学引导」，下方落款项目名与日期，右上角太阳嫩芽徽章呼应封面。

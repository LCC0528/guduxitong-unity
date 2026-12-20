# DESIGN.md — 小奥与阿狸 双端汇报

## 一、全局视觉约定

### ① 画布与安全区
- 画布 1280×720，padding 上下左右各 60px，内容区 1160×600（y 60–660）
- 四区：页眉 60–84 / 标题 108–165 / 正文 189–646 / 页脚 670–700
- 出血仅封面、结尾页

### ② 配色方案（教育培训行业行）
| 角色 | 取值 |
| --- | --- |
| 底色 bg | `#FFFFFF` |
| 正文色 | `#16211C` |
| 主色 accent | `#2EC58C`（仅填充，满底字用正文色） |
| 主色深档 accent_t | `#1E805B`（用于文字强调） |
| 辅色 | `#5BEAB4` |
| 强调色 | `#0E7A52` |
| 浅色（卡片底） | `#E8F5EF` |
| 分隔色 | `#CFE9DD` |
| 辅助字 muted | `#5A6B63` |
| 语义色 | 未达标 `#C0392B` |
| 暖色点缀（仅头像/图标原色） | 沿用素材原色 |

- 色彩面积：Hero 页主色 15–20%，其余页 ≤5%；辅色 ≤20%
- 结论条：accent 满底 + 正文色字，全篇 ≤2 次
- 文字色全页 ≤3 种

### ③ 字体系统
- 中文标题 / 大数字：`方正雅意黑 GB18030L2 B`
- 中文正文：`方正雅意黑 GB18030L2 R`
- 西文 / 数字：`Arial`（中文回落雅意黑）
- 字号阶梯：封面主标 72 / 章节大字 60 / 巨型数据 88 / 页面主标 36 / 卡片小标 24 / 正文 18–20 / 标签 16 / 脚注 14
- 圆角：24px（教育培训行）

### ④ 视觉母题
- 主标题下 1px 贯通细线（分隔色），只落主标题一处，不下放到卡片
- 页眉眉题 14px muted，左侧一行

### ⑤ 配图清单
| 文件 | 用途 | 来源 | 真实内容 | 使用页 |
| --- | --- | --- | --- | --- |
| `farm_concept_art.jpg` | 封面主视觉（anchor） | material（项目 docs/assets） | 阳光农场 3D 概念图，小奥与阿狸在十字路口 | P1 |
| `arch_sync_flow.png` | 架构大图（anchor） | material（用户指定） | 全系统架构与双端自动同步闭环流程图 2400×1350 | P3 |
| `icon_task_*.png` ×6 | 任务圆标 | material（Unity UI 精灵） | 打招呼/播种/浇水/采摘/果篮/风车 | P5 |
| `avatar_ali.png` | 阿狸头像 | material | 水彩阿狸头像 | P7 |
| `avatar_xiaoao.png` | 小奥头像 | material | 水彩小奥头像 | P2 |
| `icon_emblem.png` | 太阳幼苗徽章 | material | 平台徽章 | P10 |
| `rehab_pain_point.png` | 痛点页主视觉（anchor） | ImageGen | 绘本风：康复师与孩子在地垫上互动 | P2 |

## 二、逐页设计

### P1 封面
- title：小奥与阿狸
- type: cover / role: hero / rhythm: peak
- layout：满版图 + 渐变蒙层（§4.1 a）
- visual：L1 `farm_concept_art.jpg` 全出血 ≥70%
- density：字数约 40 / 图片 1 张 / 留白约 30%
- anti_pattern：禁止浅灰底 + 40–60px 标题；禁止页尾
- description：主标「小奥与阿狸」，副标「孤独症儿童智能评估与社会适应康复平台」，底部一行「Unity 3D 农场训练 × Web 心理评估看板 · 双端自动同步」，右下角汇报人与日期

### P2 痛点与设计思路
- title：康复训练与心理评估之间缺一条闭环
- type: content / role: supporting / rhythm: valley
- layout：左图右文（§4.2 a）
- visual：L1 `rehab_pain_point.png` 占左 55%
- density：字数约 210 / 图片 1 张 / 留白约 22%
- anti_pattern：禁止等宽三栏；禁止把闭环画成并列卡片
- description：左图绘本风康复场景；右侧三条痛点（训练枯燥难开口、静态量表有抵触、行为与评估割裂），下方「演练 → 评估 → 处方」三段流程链收口

### P3 系统架构与自动同步闭环
- title：一张图看清双端如何自动同步
- type: content / role: hero / rhythm: peak
- layout：单图主图（§4.0 l）
- visual：L1 `arch_sync_flow.png` 整页大图，占内容区 ≥85%
- density：字数约 60 / 图片 1 张 / 留白约 12%
- anti_pattern：禁止在图上叠加说明卡片；禁止缩图到看不清
- description：整页铺用户指定的架构流程图，标题下一行副标点出「AI 语音微闭环（上层）+ 双端数据大闭环（下层）」

### P4 双端自动同步怎么跑
- title：同步靠三件事：同库、轮询、离线降级
- type: content / role: supporting / rhythm: valley
- layout：流程链（§4.2 g）+ 编号块
- visual：SVG 流程链（Unity → FastAPI+SQLite → Web → 处方回传）
- density：字数约 260 / 图片 0 张 / 留白约 18%
- anti_pattern：禁止把三件事做成三张等宽卡片；禁止出现内部代号
- description：拆解三条机制——① SQLite 6 表同库中枢，任务/对话/评估/处方同库读写；② Unity 每 5 秒检查处方版本、Web 每 3 秒比对同步版本，录音对话期间暂停刷新；③ 后端未启动时 Unity 写本地 JSON、网页退回本地存储，补传不丢数据。底部一条实测读数条

### P5 Unity 3D 农场康复端
- title：7 项微任务，把训练做成孩子愿意玩的事
- type: content / role: supporting / rhythm: valley
- layout：卡片组 + 底部结论条（§4.0 d）
- visual：6 枚任务圆标 + 第 7 项分类台文字卡
- density：字数约 230 / 图片 6 张小图 / 留白约 18%
- anti_pattern：禁止卡片均分等高复制；禁止把阿狸领路写成第 8 项任务
- description：6 枚圆标对应前 6 项任务，第 7 项果蔬颜色分类台单独用文字卡说明（含无惩罚自纠错）；右侧或下方补「45° 固定视角 + 纯键盘 WASD/E/V」与「按 V 问路 → 阿狸 3D 绕障领路 + 冲天金光柱」

### P6 Unity 实机演示（视频页）
- title：Unity 实机演示 · 约 2 分钟
- type: content / role: supporting / rhythm: transition
- layout：16:9 影院框 + 右侧 6 段看点
- visual：深色影院占位框（留给用户插入视频）
- density：字数约 150 / 图片 0 张 / 留白约 25%
- anti_pattern：禁止在影院框内堆文字；禁止出现计时标签
- description：左侧 16:9 深色框预留插视频；右侧按时间顺序列 6 段看点：语音打招呼、播种出芽、浇水 72 朵花海、问路领路、采摘归篮、加速风车与 7/7 完成

### P7 Web 智能评估与家长看板
- title：训练结束，评估和处方在网页端接上
- type: content / role: supporting / rhythm: valley
- layout：对比式（§4.2 h）左右双视角
- visual：`avatar_ali.png` 儿童端头像（evidence）
- density：字数约 240 / 图片 1 张 / 留白约 18%
- anti_pattern：禁止 50:50 等分；禁止两端写成同一套功能
- description：左「儿童陪伴与评估室」——阿狸记住农场经历、6 种对话模式、五维心理雷达图；右「家长/康复师看板与处方中心」——任务耗时求助图表、对话时间轴、多期趋势、处方下发。中间细线连接

### P8 Web 现场演示导览
- title：现场演示 · 四步走完闭环
- type: content / role: supporting / rhythm: valley
- layout：横向编号流程（§4.2 g 变体，四步）
- visual：编号块 C3 + 页脚兜底提示
- density：字数约 200 / 图片 0 张 / 留白约 20%
- anti_pattern：禁止把步骤写成大段文字；禁止出现内部开发词
- description：四步：① 打开 127.0.0.1:8765 页面，Unity 刚完成的任务已自动出现；② 与阿狸对话并生成五维评估；③ 切家长看板看耗时求助与纠错统计；④ 处方中心保存并下发，Unity 5 秒内生效。页脚补一句断网兜底

### P9 工程亮点与验证结果
- title：跑通的是闭环，不是演示脚本
- type: content / role: hero / rhythm: peak
- layout：巨型数字 + 洞察（§4.1 高潮 a）
- visual：巨型数字 88px 主锚点 + 三个次级读数
- density：字数约 170 / 图片 0 张 / 留白约 28%
- anti_pattern：禁止等宽卡片横排；禁止只摆数字不给判断
- description：主数字「7 项任务 + 6 张表」或「3 秒」；补三条实测证据：隔离环境断网记录后补传数据一致、网页下发处方 0.196 秒读到、临时库连续初始化 10 次无重复。底部一句判断

### P10 结尾
- title：让每一次探索都被看见
- type: ending / role: hero / rhythm: peak
- layout：收束金句 + 落款（§4.1 b）
- visual：`icon_emblem.png` 徽章
- density：字数约 50 / 图片 1 张 / 留白约 45%
- anti_pattern：禁止只写「谢谢」占满一页；禁止页尾
- description：金句「让孩子的每一次探索，都被看见、被记录、被科学引导」，下附汇报人、日期与「AI 辅助观察参考，不构成医疗诊断」声明

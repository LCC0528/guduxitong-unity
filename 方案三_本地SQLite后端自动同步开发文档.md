# 方案三：本地 FastAPI + SQLite 同库双向自动同步 — 详细开发文档

> **文档用途**：本文件是给执行智能体（AI Coding Agent）直接落地实施的**技术开发规格说明书（Engineering Spec）**。  
> **目标功能**：彻底取代当前「Unity 导出 JSON → 手动拖进网页 / 网页下载 `farm_config.json` → 手动拷贝到 `database/`」的手动传输模式，构建 **Python FastAPI + SQLite（`database/gudu.db`）本地同库双向自动同步闭环**，并同时打通 **Web 处方下发 → Unity 运行时真正生效** 与 **阶段 A5 第 7 项任务（果蔬颜色分类）在 Web 端的完整呈现**。  
> **前置基线**：本方案建立在当前已推送仓库版本之上（Unity 6 `6000.6.4f1` + URP + New Input System Only + 阶段 A5 7 项农场任务 + `docs/` 双视角静态评估页）。

---

## 0. 执行智能体必读红线与工程约束

动手改代码前，**必须 100% 遵守以下硬约束**：

1. **双模式零破坏（离线降级强制要求）**：
   - **后端未启动时**：Unity 必须保持原有本地 `database/profiles/rehab_archive_{uid}.json` + `.sql` 写入流程，异步网络上报失败时仅静默降级、**绝不阻塞主线程、不卡顿、不弹出报错打断体验**。
   - **GitHub Pages 纯静态部署时**（`https://*.github.io` 或直接 `file://` 打开且无后端）：`docs/` 网页必须自动降级为现有的 `localStorage` + 手动导入 JSON + 演示模式，所有现有按钮（导入档案、导出 `farm_config.json`、配置 DeepSeek Key）全部保留可用。
2. **Unity 6 (`6000.6.4f1`) 与工程防坑规范**（源自 `WIKI.md` 第 5 节）：
   - **禁止新建零散 C# 脚本或手写 `.meta` 文件**，防止触发 Unity Editor 编译/引用问题；Unity 侧所有新增网络同步与处方读取逻辑**直接扩展现有 4 个已编译脚本**：
     - `unity/gudu/Assets/Scripts/Data/RehabDataManager.cs`
     - `unity/gudu/Assets/Scripts/Farm/FarmTaskManager.cs`
     - `unity/gudu/Assets/Scripts/AI/VoiceChatController.cs`
     - `unity/gudu/Assets/Scripts/UI/FarmHUDController.cs`
   - 禁止使用旧 `UnityEngine.Input`（工程为 New Input System Only）；查找对象须用 `FindAnyObjectByType<T>()` / `FindObjectsByType<T>()`。
   - **Unity `JsonUtility` 强约束**：`JsonUtility` 不支持顶层 JSON 数组、不支持 `Dictionary`、不支持可空类型。**所有供 Unity 调用的后端接口必须返回顶层 JSON Object（如 `{"ok": true, "profiles": [...]}`），字段全部使用扁平蛇形命名（`snake_case`），且不返回 `null` 嵌套对象（缺省给空字符串 `""` 或空数组 `[]`）。**
3. **密钥与隐私安全红线**（源自 `AGENTS.md`）：
   - 后端绝不读取、回传或暴露 `secrets.json` 中的任何 API Key。
   - 严禁把 `secrets.json`、`.env`、`*.db-wal`、`*.db-shm`、`*.db-journal`、`__pycache__/`、`.venv/` 提交到 Git；`database/gudu.db` 运行时二进制数据库建议加入 `.gitignore`（或仅由服务首次启动自动生成并从 `database/profiles/*.json` 自动无损迁移，避免仓库体积膨胀与二进制合并冲突）。
4. **代码存档规范**：
   - 完成实现并自测通过后，必须同步更新 `WIKI.md` 的状态速览、待办勾选与变更日志，检查 `git status --short` 确认无敏感文件与大缓存后执行本地 `git commit`。

---

## 1. 系统整体架构与双向自动同步流程

```mermaid
flowchart LR
    subgraph Unity["Unity 3D 农场端 (C# / UnityWebRequest)"]
        U_DM["RehabDataManager.cs<br/>本地优先落盘 + 异步 HTTP 同步"]
        U_TM["FarmTaskManager.cs<br/>动态应用处方任务/苹果目标/提示频率"]
        U_AI["VoiceChatController.cs<br/>动态注入处方引导风格 + TTS 语速"]
        U_HUD["FarmHUDController.cs<br/>数据库连通徽章 + 一键打开网页"]
    end

    subgraph Backend["本地同步服务 (backend/ · http://127.0.0.1:8765)"]
        API["FastAPI REST API<br/>/api/health · /api/profiles<br/>/api/tasks · /api/dialogues<br/>/api/assessments · /api/prescription<br/>/api/sync/status"]
        STATIC["静态文件托管<br/>直接托管 docs/ (同源无混合内容限制)"]
        DB[("SQLite 数据库<br/>database/gudu.db (WAL 模式)<br/>users / rehab_tasks / dialogue_logs<br/>psych_assessments / prescriptions / app_state")]
    end

    subgraph Web["Web 智能评估与家长看板 (docs/)"]
        W_SYNC["backendClient 自动探测 + 3s 轻量增量轮询"]
        W_CHILD["儿童陪伴评估室<br/>自动记住最新农场行为 + 对话/评估落库"]
        W_CARE["家长看板 & 处方中心<br/>7 项任务复盘(含纠错) + 处方一键下发"]
    end

    U_DM -- "1. 完成任务/对话/切档<br/>异步 POST 入库" --> API
    API -- "2. 读写 SQLite<br/>(幂等去重 + WAL)" --> DB
    API -- "3. 启动/切档/每5s拉取处方" --> U_DM
    U_DM --> U_TM
    U_DM --> U_AI
    U_DM --> U_HUD

    STATIC --> Web
    W_SYNC -- "4. 每3s查 sync/status<br/>有变更自动拉取刷新" --> API
    W_CHILD -- "5. Web 对话与五维评估持久化" --> API
    W_CARE -- "6. 保存并下发任务处方 PUT" --> API
```

### 为什么由后端同源托管 `docs/`？
- 通过 `http://127.0.0.1:8765/` 直接访问 `docs/index.html`，前端与 `/api/*` 完全**同源（Same-Origin）**，零 CORS 报错、零浏览器 Private Network Access 弹窗、零 HTTPS→HTTP 混合内容拦截。
- 同时后端依然开启对 `localhost` / `127.0.0.1` 的 CORS，兼容本地其他端口调试；而 `docs/` 本身仍 100% 保持零构建纯静态，推送到 GitHub Pages 后依然独立可用。

---

## 2. 目录与文件改动清单

### 2.1 新增文件（后端与一键启动）

| 文件路径 | 职责说明 |
| :--- | :--- |
| `backend/requirements.txt` | Python 依赖清单：`fastapi>=0.115.0`、`uvicorn[standard]>=0.30.0`、`pydantic>=2.8.0` |
| `backend/db.py` | SQLite 数据库初始化、WAL 模式、自动增量列迁移（`ALTER TABLE`）、已有 `database/profiles/*.json` 幂等自动导入、全部 CRUD 与同步版本号计算 |
| `backend/models.py` | Pydantic 请求/响应模型定义（严格对齐 Unity `RehabDataManager` 与 Web `app.js` 现有字段） |
| `backend/server.py` | FastAPI 应用、生命周期初始化、全部 `/api/*` 路由、CORS 配置、托管 `docs/` 静态站点、启动参数解析（支持 `GUDU_HOST` / `GUDU_PORT`） |
| `backend/test_api.py` | 自动化接口自测脚本（使用 FastAPI `TestClient` + 临时 SQLite 文件，覆盖建库、JSON 迁移幂等、任务/对话/评估/处方全链路读写） |
| `启动后端服务.bat` | 根目录 Windows 一键启动脚本：自动检测 `py`/`python`、首次自动创建 `backend/.venv` 并安装依赖、启动 `http://127.0.0.1:8765` 并提示或打开浏览器 |

### 2.2 修改现有文件

| 文件路径 | 改动摘要 |
| :--- | :--- |
| `database/schema.sql` | 补齐 `rehab_tasks` 的 `mistake_count`/`self_correction_count`/`client_event_id`，补齐 `dialogue_logs` 的 `client_event_id`/`tag`，补齐 `psych_assessments` 的 `eval_uid`/`label`/`emotion_state`/`is_demo`/`source_badge`，新增 `prescriptions` 表与 `app_state` 表 |
| `.gitignore` | 新增忽略 `backend/.venv/`、`database/gudu.db`（运行时动态库）、`database/farm_config.json`（可选运行态，保留注释说明） |
| `unity/gudu/Assets/Scripts/Data/RehabDataManager.cs` | 接入后端异步同步（本地优先 + 离线补传 + 处方拉取与本地 `farm_config.json` 兜底 + 一键打开网页 `OpenWebDashboard()`） |
| `unity/gudu/Assets/Scripts/Farm/FarmTaskManager.cs` | 接入 `ApplyPrescription(FarmPrescriptionConfig)`：动态生效启用任务集、目标苹果数、闲置提示延迟 |
| `unity/gudu/Assets/Scripts/AI/VoiceChatController.cs` | 接入处方中的 `ai_guidance.prompt_addon`、`companion_name`、`speech_pace`（驱动百度 TTS `spd` 参数） |
| `unity/gudu/Assets/Scripts/UI/FarmHUDController.cs` | 右上角状态卡显示后端同步状态；新增「🌐 打开评估网页」按钮；任务面板按处方动态显示已启用任务与 `已完成/已启用` 计数 |
| `docs/index.html` | 顶部状态条增加数据库连接状态徽章与「🔄 立即同步」按钮；看板/处方区补齐第 7 项任务 `sort_produce`（果蔬颜色分类）；处方按钮文案升级为「💾 保存并自动下发给 Unity」 |
| `docs/app.js` | 封装 `backendClient`；启动自动探测后端；3 秒增量轮询无感刷新；档案/对话/评估/处方全量双向同步 SQLite；补齐第 7 项任务统计与 `mistake_count`/`self_correction_count` 展示；支持 `?uid=` 参数直达 |
| `docs/styles.css` | 仅补充顶部同步状态徽章（在线绿/离线灰/同步中旋转）及果蔬纠错小标签的轻量样式，保持现有治愈暖色视觉体系 |
| `WIKI.md` | 验收完成后同步更新项目状态、待办勾选与变更日志 |

---

## 3. SQLite 数据库详细设计（`database/schema.sql` & `database/gudu.db`）

### 3.1 连接与并发规范（`backend/db.py`）
- 数据库默认路径：`<workspace_root>/database/gudu.db`（可通过环境变量 `GUDU_DB_PATH` 覆盖，方便测试隔离）。
- 每次连接必须执行：
  ```sql
  PRAGMA foreign_keys = ON;
  PRAGMA journal_mode = WAL;
  PRAGMA busy_timeout = 5000;
  ```
- 使用线程安全连接方式（每次请求短连接或线程锁保护），写操作使用 `with conn:` 事务包裹。

### 3.2 完整表结构 DDL（6 张表）

```sql
PRAGMA foreign_keys = ON;

-- 1. 儿童 / 用户基础档案表
CREATE TABLE IF NOT EXISTS users (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    user_uid TEXT UNIQUE NOT NULL,
    nickname TEXT NOT NULL DEFAULT '小奥',
    companion_name TEXT NOT NULL DEFAULT '阿狸',
    age INTEGER NOT NULL DEFAULT 7,
    chat_mode TEXT NOT NULL DEFAULT 'auto',
    notes TEXT NOT NULL DEFAULT '',
    created_at TEXT NOT NULL DEFAULT (datetime('now', 'localtime')),
    updated_at TEXT NOT NULL DEFAULT (datetime('now', 'localtime'))
);

-- 2. Unity 3D 农场康复任务训练记录表（已对齐阶段 A5 全部 7 项任务）
CREATE TABLE IF NOT EXISTS rehab_tasks (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    client_event_id TEXT UNIQUE,              -- 幂等去重键（防断网补传/JSON重复导入产生重复行）
    session_id TEXT NOT NULL,
    user_uid TEXT NOT NULL,
    task_code TEXT NOT NULL,                  -- greet_ali / sow_flower_field / water_bloom_field / pick_apples / deliver_basket / spin_windmill / sort_produce
    task_name TEXT NOT NULL,
    status TEXT NOT NULL DEFAULT 'completed',
    help_count INTEGER NOT NULL DEFAULT 0,
    interaction_count INTEGER NOT NULL DEFAULT 0,
    mistake_count INTEGER NOT NULL DEFAULT 0,          -- 阶段 A5 果蔬分类分错次数
    self_correction_count INTEGER NOT NULL DEFAULT 0,  -- 阶段 A5 温和引导后自我纠正次数
    duration_sec REAL NOT NULL DEFAULT 0,
    completed_at TEXT NOT NULL DEFAULT (datetime('now', 'localtime')),
    FOREIGN KEY (user_uid) REFERENCES users(user_uid) ON DELETE CASCADE
);
CREATE INDEX IF NOT EXISTS idx_rehab_tasks_user_time ON rehab_tasks(user_uid, completed_at);

-- 3. 双端对话流水记录表（Unity 语音/文字求助 + Web 心理陪伴对话）
CREATE TABLE IF NOT EXISTS dialogue_logs (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    client_event_id TEXT UNIQUE,              -- 幂等去重键
    session_id TEXT NOT NULL DEFAULT '',
    user_uid TEXT NOT NULL,
    source TEXT NOT NULL DEFAULT 'unity',     -- 'unity' 或 'web'
    input_mode TEXT NOT NULL DEFAULT 'voice', -- 'voice' / 'text' / 'quick'
    role TEXT NOT NULL DEFAULT '',            -- Web 端兼容：'child' | 'ali'（Unity 端可留空或自动推断）
    speaker TEXT NOT NULL,                    -- 儿童昵称 或 伙伴名（如 '小奥' / '阿狸'）
    content TEXT NOT NULL,
    task_context TEXT NOT NULL DEFAULT '',    -- Unity 当前任务上下文
    tag TEXT NOT NULL DEFAULT '',             -- Web 气泡标签（如 'DeepSeek' / '农场记忆联动'）
    created_at TEXT NOT NULL DEFAULT (datetime('now', 'localtime')),
    FOREIGN KEY (user_uid) REFERENCES users(user_uid) ON DELETE CASCADE
);
CREATE INDEX IF NOT EXISTS idx_dialogue_logs_user_source ON dialogue_logs(user_uid, source, id);

-- 4. Web 端五维心理状态评估报告表（驱动雷达图 + 多期趋势折线图）
CREATE TABLE IF NOT EXISTS psych_assessments (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    eval_uid TEXT UNIQUE NOT NULL,            -- 如 'eval_1734660000123' / 'base_1'
    user_uid TEXT NOT NULL,
    label TEXT NOT NULL DEFAULT '',           -- 如 '第 1 次 · 平静积极'
    mood_label TEXT NOT NULL,
    emotion_state TEXT NOT NULL DEFAULT 'calm',
    joy_score INTEGER NOT NULL,
    calm_score INTEGER NOT NULL,
    social_score INTEGER NOT NULL,
    clarity_score INTEGER NOT NULL,
    safety_score INTEGER NOT NULL,
    keywords_json TEXT NOT NULL DEFAULT '[]',
    summary TEXT NOT NULL DEFAULT '',
    child_suggestion TEXT NOT NULL DEFAULT '',
    caregiver_advice TEXT NOT NULL DEFAULT '',
    source_badge TEXT NOT NULL DEFAULT '',
    is_demo INTEGER NOT NULL DEFAULT 0,       -- 0=实时评估, 1=演示/基线
    created_at TEXT NOT NULL DEFAULT (datetime('now', 'localtime')),
    FOREIGN KEY (user_uid) REFERENCES users(user_uid) ON DELETE CASCADE
);
CREATE INDEX IF NOT EXISTS idx_psych_assessments_user_time ON psych_assessments(user_uid, id);

-- 5. 康复师任务处方配置表（Web -> SQLite -> Unity 反向联动）
CREATE TABLE IF NOT EXISTS prescriptions (
    user_uid TEXT PRIMARY KEY,
    version INTEGER NOT NULL DEFAULT 1,
    config_json TEXT NOT NULL,                -- 完整 farm_config.json 内容（与现有导出格式 100% 一致）
    updated_at TEXT NOT NULL DEFAULT (datetime('now', 'localtime')),
    FOREIGN KEY (user_uid) REFERENCES users(user_uid) ON DELETE CASCADE
);

-- 6. 系统轻量元数据表（维护全局活跃档案与全局递增同步版本号）
CREATE TABLE IF NOT EXISTS app_state (
    key TEXT PRIMARY KEY,
    value TEXT NOT NULL,
    updated_at TEXT NOT NULL DEFAULT (datetime('now', 'localtime'))
);
```

### 3.3 已有本地 JSON 无损自动迁移规则（幂等）
后端启动执行 `init_db()` 后，自动调用 `migrate_existing_json_archives(database_dir)`：
1. 读取 `database/profiles_index.json`（若存在）：
   - 将其中的 `profiles[]` 逐条 `INSERT OR IGNORE INTO users`，若 `app_state` 中尚未记录 `active_user_uid`，写入 `active_user_uid`。
2. 扫描 `database/profiles/rehab_archive_*.json`（当前仓库已有 `rehab_archive_xiaoao_001.json` 和 `rehab_archive_child_002_172159.json`）：
   - 对每条 `rehab_tasks` 计算确定性哈希作为 `client_event_id`：
     `sha1(f"task|{user_uid}|{session_id}|{task_code}|{completed_at}|{duration_sec:.1f}")[:24]`
     使用 `INSERT OR IGNORE INTO rehab_tasks (...)`。
   - 对每条 `dialogue_logs` 计算确定性哈希作为 `client_event_id`：
     `sha1(f"dlg|{user_uid}|{session_id}|{source}|{speaker}|{created_at}|{content}")[:24]`
     使用 `INSERT OR IGNORE INTO dialogue_logs (...)`。
3. 若 `users` 表仍为空，则初始化默认儿童档案 `xiaoao_001`（小奥，7 岁，阿狸）并设为 `active_user_uid`。
4. 同步机制保证：**重复重启后端 10 次，数据库行数严格不变，零重复！**

### 3.4 全局同步版本号 `sync_seq`
- 在 `app_state` 中维护 `key = 'sync_seq'`（初始 `"1"`），任何写操作（新建/切档/删档、写入任务、写入对话、写入评估、更新处方、清空记录）都在同一事务中将其自增 `+1` 并更新对应用户的 `users.updated_at`。
- 这让 Web 端与 Unity 端的轮询可以只对比整数 `sync_seq` 或 `prescription_version`，极低开销、杜绝时钟偏差问题！

---

## 4. 后端 REST API 接口契约

**统一约定**：
- Base URL 默认：`http://127.0.0.1:8765`
- 所有响应均为 JSON Object，包含 `"ok": true`（出错时返回对应 HTTP 状态码 `400/404/409/500` 及 `{"ok": false, "error": "中文原因"}`）。
- 时间格式统一与现有项目一致：`YYYY-MM-DD HH:MM:SS`（本地时间）。

### 4.1 健康检查与轻量同步状态

#### `GET /api/health`
用于 Unity 与 Web 启动时探测后端是否在线。
```json
{
  "ok": true,
  "service": "gudu-rehab-sqlite-backend",
  "version": "1.0.0",
  "db_path": "database/gudu.db",
  "active_user_uid": "child_002_172159",
  "profile_count": 2,
  "sync_seq": 42
}
```

#### `GET /api/sync/status?user_uid={uid}`
Web 端每 3 秒轻量轮询接口（`user_uid` 可选，默认取当前 `active_user_uid`）。
```json
{
  "ok": true,
  "sync_seq": 42,
  "active_user_uid": "child_002_172159",
  "user_uid": "child_002_172159",
  "unity_task_count": 7,
  "unity_dialogue_count": 6,
  "web_chat_count": 4,
  "assessment_count": 2,
  "prescription_version": 3,
  "user_updated_at": "2026-12-20 09:20:15",
  "prescription_updated_at": "2026-12-20 09:18:02"
}
```

---

### 4.2 多用户档案管理（双端共享防串档）

#### `GET /api/profiles`
返回所有儿童档案及统计摘要（兼容 Unity `JsonUtility`）。
```json
{
  "ok": true,
  "sync_seq": 42,
  "active_user_uid": "child_002_172159",
  "profiles": [
    {
      "user_uid": "xiaoao_001",
      "nickname": "小奥",
      "companion_name": "阿狸",
      "age": 7,
      "chat_mode": "auto",
      "created_at": "2026-12-19 17:21:32",
      "updated_at": "2026-12-19 17:21:32",
      "unity_task_count": 12,
      "unity_dialogue_count": 18,
      "assessment_count": 4,
      "prescription_version": 1
    }
  ]
}
```

#### `POST /api/profiles`
新建儿童档案（Unity 端或 Web 端均可创建，创建后可选自动切换为活跃档案）。
- **Request**:
  ```json
  {
    "user_uid": "child_003_093000",
    "nickname": "乐乐",
    "age": 6,
    "companion_name": "阿狸",
    "set_active": true
  }
  ```
  *（`user_uid` 留空时由后端按 `child_{seq:03d}_{HHMMSS}` 自动生成；已存在时按 upsert 或返回 `409`，建议支持可选 `upsert: true` 方便 Unity 同步创建。）*
- **Response**: `{"ok": true, "sync_seq": 43, "profile": {...}}`

#### `PUT /api/profiles/{user_uid}`
更新基础信息（昵称、年龄、伙伴名、`chat_mode`）。
- **Request**: `{"nickname": "点点", "age": 8, "companion_name": "阿狸", "chat_mode": "encourage"}`
- **Response**: `{"ok": true, "sync_seq": 44, "profile": {...}}`

#### `POST /api/profiles/active`
同步当前活跃儿童（Unity 切换玩家或 Web 切换档案时调用）。
- **Request**: `{"user_uid": "xiaoao_001"}`
- **Response**: `{"ok": true, "sync_seq": 45, "active_user_uid": "xiaoao_001"}`

#### `DELETE /api/profiles/{user_uid}`
删除儿童档案及其所有级联数据；若仅剩最后 1 个档案则返回 `400` 拒绝删除；若删除的是活跃档案，自动将剩余第一个设为 `active_user_uid`。

---

### 4.3 Unity 农场行为数据上报与查询

#### `POST /api/tasks`
Unity 在 `RehabDataManager.RecordTaskCompletion()` 时异步调用。
- **Request**:
  ```json
  {
    "client_event_id": "t_child_002_172159_sess_20261220_092000_sort_produce_0",
    "session_id": "sess_20261220_092000",
    "user_uid": "child_002_172159",
    "nickname": "点点",
    "age": 8,
    "companion_name": "阿狸",
    "task_code": "sort_produce",
    "task_name": "在东侧分类台按颜色整理果蔬",
    "status": "completed",
    "help_count": 0,
    "interaction_count": 8,
    "mistake_count": 1,
    "self_correction_count": 1,
    "duration_sec": 18.3,
    "completed_at": "2026-12-20 09:21:15"
  }
  ```
  *注：若该 `user_uid` 尚不在 `users` 表中，后端自动 `INSERT OR IGNORE` 补建档案，绝不因外键报错丢数据。*
- **Response**: `{"ok": true, "inserted": true, "sync_seq": 46}`

#### `POST /api/dialogues`
Unity（`source="unity"`）或 Web（`source="web"`）写入单条对话。
- **Request**:
  ```json
  {
    "client_event_id": "d_child_002_172159_1734660010",
    "session_id": "sess_20261220_092000",
    "user_uid": "child_002_172159",
    "nickname": "点点",
    "companion_name": "阿狸",
    "source": "unity",
    "input_mode": "voice",
    "role": "child",
    "speaker": "点点",
    "content": "水壶在哪里呀？",
    "task_context": "任务 3：提水壶浇灌花田",
    "tag": "",
    "created_at": "2026-12-20 09:20:33"
  }
  ```
- **Response**: `{"ok": true, "inserted": true, "sync_seq": 47}`

#### `POST /api/archive/import`
整份 `RehabArchiveData` 幂等合并入库（两处复用：① Unity 离线重连后补传本地完整档案；② 用户在网页拖拽导入历史 JSON 快照时自动同步进 SQLite）。
- **Request**：与现有 `database/rehab_archive.json` 格式 100% 一致（`schema_version`, `user`, `rehab_tasks`, `dialogue_logs`）。
- **Response**: `{"ok": true, "user_uid": "...", "inserted_tasks": 3, "inserted_dialogues": 4, "sync_seq": 48}`

#### `GET /api/profiles/{user_uid}/archive`
返回与 Unity `RehabArchiveData` 与 Web `normalizeArchive()` 100% 兼容的结构（`dialogue_logs` 仅包含 `source='unity'` 的农场对话）：
```json
{
  "ok": true,
  "sync_seq": 48,
  "schema_version": "1.0",
  "user": {
    "user_uid": "child_002_172159",
    "nickname": "点点",
    "companion_name": "阿狸",
    "age": 8,
    "updated_at": "2026-12-20 09:21:15"
  },
  "rehab_tasks": [ ... ],
  "dialogue_logs": [ ... ]
}
```

#### `DELETE /api/profiles/{user_uid}/archive`
清空该儿童的 Unity 农场任务与 `source='unity'` 对话（对应 Unity 档案弹窗「清空当前记录」按钮）。

---

### 4.4 Web 端完整状态、聊天与五维心理评估持久化

#### `GET /api/profiles/{user_uid}/web-state`
一次请求拉齐 Web 端渲染该儿童页面所需的全部数据，减少 HTTP 往返：
```json
{
  "ok": true,
  "sync_seq": 48,
  "profile": { "user_uid": "...", "nickname": "...", "age": 8, "companion_name": "阿狸", "chat_mode": "auto", "created_at": "...", "updated_at": "..." },
  "archive": { "schema_version": "1.0", "user": {...}, "rehab_tasks": [...], "dialogue_logs": [...] },
  "web_chat_messages": [
    { "id": 101, "role": "ali", "speaker": "阿狸", "content": "...", "time": "09:22", "tag": "农场记忆联动", "created_at": "2026-12-20 09:22:01" }
  ],
  "assessments": [
    {
      "id": "eval_1734660123456",
      "label": "第 1 次 · 开心满足",
      "mood_label": "开心满足 · 探索积极",
      "emotion_state": "happy",
      "scores": { "joy": 88, "calm": 82, "social": 85, "clarity": 80, "safety": 89 },
      "keywords": ["积极互动", "主动求助"],
      "summary": "...",
      "child_suggestion": "...",
      "caregiver_advice": "...",
      "source_badge": "DeepSeek 融合 Unity 7 项行为",
      "is_demo": false,
      "created_at": "2026-12-20 09:25"
    }
  ],
  "prescription": { "...标准 farm_config.json 对象..." },
  "prescription_version": 3
}
```

#### `DELETE /api/profiles/{user_uid}/web-chat`
清空该儿童在网页端的聊天记录（仅清 `source='web'`，不影响 Unity 对话流水）。

#### `POST /api/profiles/{user_uid}/assessments`
保存一次五维心理评估报告到 `psych_assessments` 表（请求体字段与上方 `assessments[]` 元素完全一致；支持 `bulk` 数组或单条写入，便于「恢复演示基线」）。

#### `DELETE /api/profiles/{user_uid}/assessments/{eval_uid}` & `DELETE /api/profiles/{user_uid}/assessments`
删除单条或清空该儿童的评估趋势历史。

---

### 4.5 康复师任务处方（Web → SQLite → Unity 反向自动下发）

#### `GET /api/profiles/{user_uid}/prescription`
Unity 启动、切换档案、每 5 秒轮询时调用。
- **Response**（严格扁平嵌套兼容 Unity `JsonUtility`）：
```json
{
  "ok": true,
  "has_prescription": true,
  "version": 3,
  "prescription": {
    "schema_version": "1.0",
    "generated_by": "gudu_web_caregiver_studio",
    "updated_at": "2026-12-20 09:18:02",
    "child_profile": {
      "user_uid": "child_002_172159",
      "nickname": "点点",
      "age": 8,
      "companion_name": "阿狸"
    },
    "farm_settings": {
      "target_apple_count": 2,
      "enabled_tasks": [
        "greet_ali",
        "sow_flower_field",
        "water_bloom_field",
        "pick_apples",
        "deliver_basket",
        "spin_windmill",
        "sort_produce"
      ],
      "total_enabled_count": 7
    },
    "ai_guidance": {
      "style": "gentle_step",
      "style_label": "超温柔分步拆解",
      "speech_pace": "slow",
      "hint_mode": "proactive",
      "caregiver_note": "鼓励孩子在东侧分类台慢慢观察颜色，不催促。",
      "prompt_addon": "每次只给孩子 1 个极小、具体的行动步骤，语气温柔缓慢，多肯定孩子的尝试，绝不催促。 康复师特别备注：鼓励孩子在东侧分类台慢慢观察颜色，不催促。"
    }
  }
}
```
*（若数据库尚无该儿童处方，后端直接返回默认全 7 项处方且 `has_prescription: false, version: 0`。）*

#### `PUT /api/profiles/{user_uid}/prescription`
Web 端保存并下发处方时调用：
1. 写入 `prescriptions` 表（`version = version + 1`），并同步更新 `users` 表的 `nickname` / `age` / `companion_name`；
2. **双写兜底**：同时将最新 JSON 镜像写到本地 `database/farm_config.json` 与 `database/profiles/farm_config_{user_uid}.json`，即使 Unity 断网启动也能读取到最新处方！
3. 返回 `{"ok": true, "version": 4, "sync_seq": 50, "prescription": {...}}`。

---

## 5. Unity 端详细改造设计（仅改 4 个已有脚本）

### 5.1 `RehabDataManager.cs` 改造要点
文件路径：`unity/gudu/Assets/Scripts/Data/RehabDataManager.cs`

1. **新增可序列化处方与后端响应 DTO（直接放在 `RehabDataManager.cs` 同命名空间 `GuduRehab.Data` 下，不新建 `.cs` 文件）**：
   - `FarmPrescriptionChildProfile` (`user_uid`, `nickname`, `age`, `companion_name`)
   - `FarmPrescriptionSettings` (`target_apple_count`, `List<string> enabled_tasks`, `total_enabled_count`)
   - `FarmPrescriptionAiGuidance` (`style`, `style_label`, `speech_pace`, `hint_mode`, `caregiver_note`, `prompt_addon`)
   - `FarmPrescriptionConfig` (`schema_version`, `generated_by`, `updated_at`, `child_profile`, `farm_settings`, `ai_guidance`)
   - `BackendHealthResponse` / `BackendPrescriptionResponse` / `BackendSyncStatusResponse`
2. **新增配置字段与状态属性**：
   ```csharp
   [Header("Local SQLite Backend Auto-Sync")]
   public bool enableBackendSync = true;
   public string backendBaseUrl = "http://127.0.0.1:8765";
   public float backendTimeoutSec = 3f;
   public float backendPollIntervalSec = 5f;

   public bool IsBackendConnected { get; private set; }
   public string BackendStatusSummary { get; private set; } = "检测本地数据库服务...";
   public FarmPrescriptionConfig ActivePrescription { get; private set; }
   public int ActivePrescriptionVersion { get; private set; } = -1;

   public event Action<bool, string> OnBackendStatusChanged;
   public event Action<FarmPrescriptionConfig> OnPrescriptionApplied;
   ```
3. **启动与周期轮询协程（`Start()` 中启动 `BackendSyncLoopCoroutine`）**：
   - 启动立即调用 `GET {backendBaseUrl}/api/health`（超时 `3s`）：
     - 成功 → `IsBackendConnected = true`，将本地当前档案调用 `POST /api/archive/import` 做一次幂等补传（把离线期间的记录同步到 SQLite），发送 `POST /api/profiles/active` 对齐活跃儿童，并拉取当前儿童的处方 `GET /api/profiles/{uid}/prescription`。
     - 失败 → `IsBackendConnected = false`，状态文案设为 `"离线本地模式（自动存 JSON）"`，并尝试从本地 `database/profiles/farm_config_{uid}.json` 或 `database/farm_config.json` 读取兜底处方。
   - 之后每隔 `backendPollIntervalSec`（5 秒）：
     - 轮询 `GET /api/sync/status?user_uid={ActiveUserUid}`（或离线时探测 `/api/health` 尝试自动重连）；
     - 发现 `prescription_version != ActivePrescriptionVersion` 时，立即拉取 `GET /api/profiles/{ActiveUserUid}/prescription`，更新 `ActivePrescription` 并触发 `OnPrescriptionApplied?.Invoke(ActivePrescription)`！
4. **Local-First 实时异步上报（在以下现有方法末尾追加协程上报，绝不阻塞原有逻辑）**：
   - `RecordTaskCompletion(...)`：生成 `client_event_id = $"t_{ActiveUserUid}_{SessionId}_{taskCode}_{Archive.rehab_tasks.Count}"`，异步 `POST /api/tasks`（携带完整字段含 `mistake_count`、`self_correction_count`）。
   - `RecordDialogue(...)`：生成 `client_event_id = $"d_{ActiveUserUid}_{SessionId}_{Archive.dialogue_logs.Count}_{DateTime.Now.Ticks}"`，异步 `POST /api/dialogues`。
   - `CreateAndSwitchProfile(...)`：异步 `POST /api/profiles`（`set_active: true`）。
   - `SwitchProfile(...)`：异步 `POST /api/profiles/active` 并立即拉取新儿童的处方。
   - `DeleteProfile(...)`：异步 `DELETE /api/profiles/{userUid}`。
   - `ResetCurrentProfileArchive()`：异步 `DELETE /api/profiles/{ActiveUserUid}/archive`。
5. **一键打开评估网页**：
   ```csharp
   public void OpenWebDashboard()
   {
       if (IsBackendConnected)
       {
           string url = $"{backendBaseUrl.TrimEnd('/')}/?uid={UnityWebRequest.EscapeURL(ActiveUserUid)}";
           Application.OpenURL(url);
           return;
       }
       string docsIndex = Path.Combine(SecretsLoader.ResolveWorkspaceRoot(), "docs", "index.html");
       if (File.Exists(docsIndex))
       {
           Application.OpenURL("file:///" + docsIndex.Replace('\\', '/'));
       }
   }
   ```
6. **修复 `WriteSqlExport` 小缺口**：在现有 `RehabDataManager.WriteSqlExport()` 的 `INSERT INTO rehab_tasks` 中一并补上 `mistake_count, self_correction_count`，与新 `schema.sql` 保持一致。

### 5.2 `FarmTaskManager.cs` 改造要点（处方真正生效）
文件路径：`unity/gudu/Assets/Scripts/Farm/FarmTaskManager.cs`

1. 在 `Start()` 中订阅 `RehabDataManager.Instance.OnPrescriptionApplied += ApplyPrescription;`，若启动时已有 `ActivePrescription` 立即应用；在 `OnDestroy()` 中退订。
2. 新增启用任务控制：
   ```csharp
   public static readonly string[] AllTaskCodes =
   {
       "greet_ali", "sow_flower_field", "water_bloom_field",
       "pick_apples", "deliver_basket", "spin_windmill", "sort_produce"
   };
   private readonly HashSet<string> _enabledTaskCodes = new HashSet<string>(AllTaskCodes);
   public bool IsTaskEnabled(string taskCode) => _enabledTaskCodes.Count == 0 || _enabledTaskCodes.Contains(taskCode);
   ```
3. 新增属性：`EnabledTaskCount`、`CompletedEnabledTaskCount`，更新 `AllTasksCompleted` 与 `CurrentStage`：
   - 仅统计已启用任务的完成进度；`CurrentStage` 跳过未启用任务，自动指向下一个已启用且未完成的任务！
4. 实现 `public void ApplyPrescription(FarmPrescriptionConfig rx)`：
   - **苹果目标数**：`targetAppleCount = Mathf.Clamp(rx.farm_settings.target_apple_count, 1, 6);`（注意检查场景中最多 3~6 颗苹果的兼容：若场景中挂枝苹果少于设定值，自动按实际可采苹果数或允许动态补齐上限防卡关，**推荐限制有效目标数 `Mathf.Clamp(rx.farm_settings.target_apple_count, 1, Mathf.Max(3, sceneAppleCount))`**，并在文档/Toast 中清晰提示）。
   - **启用任务集合**：若 `rx.farm_settings.enabled_tasks` 非空，更新 `_enabledTaskCodes`；若为空则回退全部 7 项。
   - **提示节奏 `hint_mode`**：
     - `"proactive"` → `idleHintDelaySeconds = 4f`
     - `"on_demand"` → `idleHintDelaySeconds = 8f`
     - `"minimal"` → `idleHintDelaySeconds = 20f`
   - 触发 `OnTaskStateChanged?.Invoke()` 与温柔 Toast（仅在版本号发生实质变化时提示，如 `"已同步康复师最新任务处方（启用 4 项任务）"`，避免每次启动重复弹窗）。

### 5.3 `VoiceChatController.cs` 改造要点（AI 处方策略生效）
文件路径：`unity/gudu/Assets/Scripts/AI/VoiceChatController.cs`

1. 读取 `FarmPrescriptionConfig rx = RehabDataManager.Instance?.ActivePrescription;`：
   - **DeepSeek System Prompt 动态注入**（`CallDeepSeekCoroutine`）：
     - 伙伴名称默认 `"阿狸"`，若 `rx?.child_profile?.companion_name` 非空则同步替换。
     - 若 `rx?.ai_guidance?.prompt_addon` 非空，追加一段：
       `"\n【康复师个性化引导处方】\n" + rx.ai_guidance.prompt_addon`
   - **百度 TTS 语速联动**（`CallBaiduTtsAndPlayCoroutine`）：
     - 根据 `rx?.ai_guidance?.speech_pace` 覆盖 `spd`：
       - `"slow"` → `spd = 3`
       - `"normal"` → `spd = (_secrets.baidu_cloud.tts_spd > 0 ? _secrets.baidu_cloud.tts_spd : 4)`
       - `"lively"` → `spd = 6`

### 5.4 `FarmHUDController.cs` 改造要点
文件路径：`unity/gudu/Assets/Scripts/UI/FarmHUDController.cs`

1. **后端同步状态展示**：
   - 订阅 `RehabDataManager.Instance.OnBackendStatusChanged`，在右上角 `archiveStatusText` 中简洁显示实时状态：
     - 在线：`SQLite 实时同步[点点] · 自动联动网页`
     - 离线：`本地档案[点点] · 离线 JSON 模式`
2. **新增「🌐 打开评估网页」按钮**：
   - 在玩家个人档案管理弹窗内（紧邻 `📂 打开导出文件夹`）新增 **`🌐 打开网页评估看板`** 按钮，点击调用 `RehabDataManager.Instance.OpenWebDashboard()`；同时可在右上角工具条或状态卡保留快捷入口（复用现有 `ApplyCleanLayoutPolish()` 防重叠布局逻辑）。
3. **任务卡按处方动态渲染**：
   - 在刷新 7 行任务 UI 时，调用 `taskManager.IsTaskEnabled(code)`：
     - 未启用的任务行 `taskRowBgs[i].gameObject.SetActive(false)`（或灰显标“本轮免做”），推荐使用 `SetActive(enabled)` 让孩子界面更清爽无压迫感；
     - 顶部计数徽章显示 `{taskManager.CompletedEnabledTaskCount}/{taskManager.EnabledTaskCount}`，进度条按已启用任务数计算比例；
     - 第 4 项任务标题动态显示 `采摘 {taskManager.targetAppleCount} 个成熟红苹果`。

---

## 6. Web 端详细改造设计（`docs/`）

### 6.1 补齐阶段 A5 第 7 项任务对齐（必做）
当前 `docs/index.html` 与 `docs/app.js` 仍停留在 6 项任务，趁本次同步升级一并补齐：
1. `docs/app.js`：
   - `TASK_LABELS` 新增：`sort_produce: "果蔬颜色分类"`。
   - `DEMO_UNITY_ARCHIVE.rehab_tasks` 补充第 7 条 `sort_produce` 样例记录（含 `mistake_count: 1, self_correction_count: 1`）。
   - `summarizeArchive()` 统计新增 `totalMistakes`、`totalSelfCorrections`，总任务分母由写死的 `6` 改为 `7`（或动态取处方启用数，默认 `7`）。
   - 家长看板任务明细卡片（`renderCaregiverDashboard`）：当 `t.mistake_count > 0 || t.self_correction_count > 0 || t.task_code === "sort_produce"` 时，额外显示执行功能指标标签：`🎯 纠错：分错 X 次 / 自我纠正 Y 次`。
   - `buildFarmContextPrompt()` 在传给 DeepSeek 的摘要中补充果蔬分类分错与自我纠正表现，让五维评估更精准。
   - `applyPrescriptionPreset("full")` 与 `createDefaultPrescription()` 默认包含全部 7 项（新增 `"sort_produce"`）。
2. `docs/index.html`：
   - KPI 卡片初始文本更新为 `0 / 7`，提示更新为兼容 7 项农场康复任务。
   - 处方中心 `#rx-task-checks` 新增第 7 项复选框：
     ```html
     <label class="check-tile">
       <input type="checkbox" value="sort_produce" checked />
       <div>
         <strong>7. 东侧分类台果蔬颜色分类</strong>
         <small>执行功能 · 视觉辨别与温和自我纠错</small>
       </div>
     </label>
     ```
   - 预设按钮 `data-preset="full"` 文案更新为 `🌟 标准 7 项全流程`。

### 6.2 `backendClient` 自动探测与无缝同步模块（`docs/app.js`）
1. **后端地址解析与探测优先级**：
   - 优先级 1：如果 `window.location.protocol` 是 `http:` 且当前 origin 响应 `GET /api/health`（即直接通过 `http://127.0.0.1:8765/` 访问）→ **同源直连模式**（`backendBase = ""`）。
   - 优先级 2：如果用户在设置中配置了本地服务地址，或以 `file://` 打开时尝试探测 `http://127.0.0.1:8765/api/health`（`AbortController` 1500ms 超时）→ 连上则启用后端同步。
   - 优先级 3：如果页面运行在 `https://*.github.io` 等公网 HTTPS 域名且未手动配置 HTTPS 后端 → **直接走纯静态浏览器模式**（不发跨协议请求，控制台 0 红色报错）。
2. **初始化流程（`init()` 改为 `async`）**：
   - 先立即从 `localStorage` 渲染 UI（保证首屏 0ms 瞬开）；
   - 异步执行 `await probeAndBootstrapBackend()`：
     - 连上后端后，拉取 `GET /api/profiles` 同步多档案列表；
     - 优先使用 URL 查询参数 `?uid=xxx` 定位儿童档案，其次采用后端的 `active_user_uid`；
     - 调用 `GET /api/profiles/{uid}/web-state` 加载 SQLite 中的最新农场档案、Web 聊天记录、历次五维评估与任务处方，覆盖同步到内存和 `localStorage` 缓存，并刷新全页面 UI；
     - 启动 `3000ms` 定时轮询 `startBackendSyncPolling()`。
3. **无打扰增量轮询策略**：
   - 每 3 秒调用 `GET /api/sync/status?user_uid={activeUid}`；
   - 仅当 `res.sync_seq !== state.backend.lastSyncSeq` 且 `!state.isBusy`（未处于发送消息或生成评估过程中）时：
     - 拉取 `GET /api/profiles/{activeUid}/web-state`（及必要时 `GET /api/profiles`）；
     - 若检测到 `unity_task_count` 或 `unity_dialogue_count` 增加，静默更新 `profile.archive` 并刷新农场记忆卡 + 家长看板图表 + 时间轴，弹出温和 Toast：`🔄 已自动同步「{nickname}」在 Unity 农场的最新记录`；
     - **严禁重绘或清空 `#chat-input`、严禁打断正在进行的语音录入或正在编辑的处方表单**（若用户正在聚焦处方表单输入框 `document.activeElement?.closest(".rx-form")`，跳过处方表单覆写）。
4. **Web 写操作全量同步入库**：
   - `appendChatMessage(role, content, extraTag)`：后端在线时异步 `POST /api/dialogues`（`source: "web"`）。
   - `runPsychologicalAssessment()`：生成评估后异步 `POST /api/profiles/{uid}/assessments`。
   - 删除单条/清空评估、恢复基线：同步调用对应 `DELETE` / `POST` 接口。
   - 新建/切换/删除儿童档案：同步调用 `POST /api/profiles`、`POST /api/profiles/active`、`DELETE /api/profiles/{uid}`。
   - 手动拖拽/选择 JSON 导入档案（`handleArchiveFile`）：若后端在线，除本地展示外同步调用 `POST /api/archive/import` 写入 SQLite。
   - **处方保存与一键下发（`#btn-save-rx`）**：
     - 后端在线时，按钮文案显示 `🚀 保存并自动下发给 Unity`，点击调用 `PUT /api/profiles/{uid}/prescription`，成功后更新 `#rx-saved-tag` 为 `已写入 SQLite · Unity 将自动生效` 并 Toast 提示；
     - 后端离线时，保留原有 `💾 保存处方草稿` + `⬇️ 导出 farm_config.json` 行为。
5. **顶部同步状态 UI（`docs/index.html` & `docs/styles.css`）**：
   - 在 `.loop-strip-inner` 区域（紧邻档案选择器）新增：
     - `<span class="sync-pill" id="backend-sync-pill">`：在线显示 `🟢 SQLite 自动同步中`，离线显示 `📦 离线静态模式`；
     - `<button type="button" class="btn btn-soft btn-sm hidden" id="btn-sync-now">🔄 立即同步</button>`（仅在线时显示，点一下立即强制拉取一次）。

---

## 7. 一键启动脚本设计（`启动后端服务.bat`）

放在项目根目录 `c:\UnityProjects\guduxitong2\启动后端服务.bat`，解决 Windows 环境下非技术用户的零门槛启动需求：
1. 使用 `chcp 65001 >nul` 防止中文乱码，切换至脚本所在根目录 `cd /d "%~dp0"`。
2. 自动检测可用 Python（优先 `backend\.venv\Scripts\python.exe`，否则依次探测 `py -3`、`python`）。
3. 若未创建虚拟环境，自动提示并创建 `backend\.venv`，执行 `pip install -r backend\requirements.txt`（支持设置镜像源兜底或普通源）。
4. 启动 `uvicorn backend.server:app --host 127.0.0.1 --port 8765`，启动前在控制台清晰打印：
   - 网页访问地址：`http://127.0.0.1:8765`
   - 在线接口文档（Swagger，答辩可展示）：`http://127.0.0.1:8765/docs`
   - SQLite 数据库路径：`database\gudu.db`
5. 可选自动延时 2 秒调用 `start http://127.0.0.1:8765` 打开浏览器（或加参数 `--no-browser` 控制）。

---

## 8. 推荐分步实施顺序（给执行智能体）

请严格按以下 4 个阶段推进，每阶段验证通过后再进入下一阶段：

1. **阶段 1：数据库与 FastAPI 后端落地**
   - 更新 `database/schema.sql`；
   - 编写 `backend/requirements.txt`、`backend/models.py`、`backend/db.py`、`backend/server.py`、`启动后端服务.bat`；
   - 编写并运行 `backend/test_api.py` 验证：建库、现有 `database/profiles/*.json` 自动幂等迁移（重复运行不增行）、全部 CRUD 接口、处方双写 `database/farm_config.json`、静态托管 `docs/` 返回 200。
2. **阶段 2：Web 端接入自动同步 + 7 项任务对齐**
   - 修改 `docs/index.html`、`docs/styles.css`、`docs/app.js`；
   - 启动 `backend/server.py` 后在浏览器实测 `http://127.0.0.1:8765/`：确认无需导入即可直接看到 `小奥` 与 `点点` 两个已有档案的真实 7 项任务记录、图表、对话时间轴；测试刷新页面后聊天记录和评估历史不丢失；测试停掉后端后双击 `docs/index.html` 降级正常无报错。
3. **阶段 3：Unity 端异步同步 + 处方自动生效**
   - 依次修改 `RehabDataManager.cs`、`FarmTaskManager.cs`、`VoiceChatController.cs`、`FarmHUDController.cs`（严禁新增无 `.meta` 脚本）；
   - 静态核对 C# 语法、Unity 6 API（无 `FindObjectOfType`、无旧 `Input`、`JsonUtility` 均包顶层对象）。
4. **阶段 4：双端联合验收与文档存档**
   - 更新 `.gitignore` 与 `WIKI.md`；
   - 检查 `git status --short` 确认无密钥、无缓存、无多余临时文件，执行本地 `git commit`。

---

## 9. 端到端验收清单（Acceptance Criteria）

执行智能体交付前须逐项核验通过（或在交付报告中逐条列明已测项与需用户在 Unity Editor 内 Play 实测项）：

- [ ] **AC-1 自动化迁移无损不重复**：首次启动后端后自动生成 `database/gudu.db`，`users` 表包含已有 `xiaoao_001`（小奥）与 `child_002_172159`（点点），`rehab_tasks` 完整导入 7 项任务；重启后端 3 次，总行数保持完全一致。
- [ ] **AC-2 Unity → Web 零手动实时同步**：同时开着后端与 `http://127.0.0.1:8765/`，在 Unity 完成任意 1 项任务（如第 7 项果蔬分类）或与阿狸对话 1 句，**3～5 秒内**网页端自动出现新任务与新对话，全程无需导出/拖拽文件。
- [ ] **AC-3 关掉 Unity 网页数据仍在**：停止 Unity Play 后刷新浏览器，农场行为复盘、Web 聊天记录、五维心理评估与多期趋势折线图全部从 `database/gudu.db` 完整还原。
- [ ] **AC-4 Web → Unity 处方自动下发并生效**：在网页「康复师任务处方」将采摘苹果目标改为 `1 个`、仅勾选 `3 项任务`、语速改为 `slow`，点击「保存并自动下发给 Unity」；5 秒内 Unity HUD 任务卡自动更新为 `0/3` 且目标变为 `1 个红苹果`，百度 TTS 语速自动切慢，且 `database/farm_config.json` 同步落盘。
- [ ] **AC-5 多档案跨端隔离不串档**：在 Unity 切到新玩家并点击「🌐 打开评估网页」，浏览器自动打开 `/?uid=...` 精准落到同一儿童档案，绝不混用他人记录。
- [ ] **AC-6 7 项任务全栈对齐**：网页端 KPI、柱状图、处方复选框、任务明细均完整支持第 7 项 `sort_produce` 并展示 `mistake_count` / `self_correction_count`。
- [ ] **AC-7 离线与 GitHub Pages 零报错降级**：关闭后端后，Unity 正常玩完 7 项任务且照常写入本地 JSON/SQL；浏览器直接打开 `docs/index.html`（或部署到 GitHub Pages）自动进入纯静态离线模式，控制台无未捕获异常。
- [ ] **AC-8 离线补传不丢数据**：关掉后端期间在 Unity 完成 2 项任务，随后重新启动后端，Unity 自动重连并将离线期间的 2 项任务幂等补传进 `gudu.db`。
- [ ] **AC-9 API 文档可演示**：访问 `http://127.0.0.1:8765/docs` 可正常打开 FastAPI Swagger 交互式接口文档，便于答辩展示后端与数据库架构。
- [ ] **AC-10 安全合规**：`git status --short` 无 `secrets.json`、无 `.venv/`、无 `Library/` 等大缓存，代码无任何硬编码密钥。

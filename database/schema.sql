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

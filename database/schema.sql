-- 孤独症儿童智能评估与社会适应康复平台 — 核心数据库结构 (SQLite / MySQL 通用)
-- 汇报说明：支持 Unity 3D 农场训练端与 Web 智能心理评估端的数据持久化与康复档案追踪

PRAGMA foreign_keys = ON;

-- 1. 儿童/用户基础档案表
CREATE TABLE IF NOT EXISTS users (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    user_uid TEXT UNIQUE NOT NULL,           -- 如 "xiaoao_001"
    nickname TEXT NOT NULL DEFAULT '小奥',    -- 玩家/儿童昵称
    companion_name TEXT NOT NULL DEFAULT '阿狸',
    age INTEGER DEFAULT 7,
    notes TEXT DEFAULT '',
    created_at TEXT NOT NULL DEFAULT (datetime('now', 'localtime'))
);

-- 2. Unity 3D 农场康复任务训练记录表
CREATE TABLE IF NOT EXISTS rehab_tasks (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    session_id TEXT NOT NULL,                -- 单次训练会话 ID
    user_uid TEXT NOT NULL,
    task_code TEXT NOT NULL,                 -- greet_ali / pick_apples / deliver_basket
    task_name TEXT NOT NULL,                 -- 如 "采摘3个成熟红苹果"
    status TEXT NOT NULL DEFAULT 'completed',-- in_progress / completed
    help_count INTEGER NOT NULL DEFAULT 0,   -- 本任务期间按 V 求助阿狸次数
    interaction_count INTEGER NOT NULL DEFAULT 0,
    duration_sec REAL NOT NULL DEFAULT 0,    -- 任务完成耗时（秒）
    completed_at TEXT NOT NULL DEFAULT (datetime('now', 'localtime')),
    FOREIGN KEY (user_uid) REFERENCES users(user_uid)
);

-- 3. 双端对话流水记录表（Unity 语音求助 + Web 关怀对话）
CREATE TABLE IF NOT EXISTS dialogue_logs (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    session_id TEXT NOT NULL,
    user_uid TEXT NOT NULL,
    source TEXT NOT NULL,                    -- 'unity' 或 'web'
    input_mode TEXT NOT NULL DEFAULT 'voice',-- 'voice' 或 'text'
    speaker TEXT NOT NULL,                   -- '小奥'(用户) 或 '阿狸'(AI)
    content TEXT NOT NULL,
    task_context TEXT DEFAULT '',            -- Unity 触发时的当前任务上下文
    created_at TEXT NOT NULL DEFAULT (datetime('now', 'localtime')),
    FOREIGN KEY (user_uid) REFERENCES users(user_uid)
);

-- 4. Web 端心理状态多维评估报告表
CREATE TABLE IF NOT EXISTS psych_assessments (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    user_uid TEXT NOT NULL,
    mood_label TEXT NOT NULL,                -- 如 "平静积极" / "轻度焦虑" / "渴望陪伴"
    joy_score INTEGER NOT NULL,              -- 情绪愉悦度 (0-100)
    calm_score INTEGER NOT NULL,             -- 情绪平稳度/抗焦虑 (0-100)
    social_score INTEGER NOT NULL,           -- 社交沟通意愿 (0-100)
    clarity_score INTEGER NOT NULL,          -- 表达流畅清晰度 (0-100)
    safety_score INTEGER NOT NULL,           -- 安全感指数 (0-100)
    keywords_json TEXT NOT NULL DEFAULT '[]',-- 情绪关键词 JSON 数组
    summary TEXT NOT NULL,                   -- 心理状态综合解读
    child_suggestion TEXT NOT NULL,          -- 给本人的温暖鼓励建议
    caregiver_advice TEXT NOT NULL,          -- 给家长/康复师的辅助观察建议
    created_at TEXT NOT NULL DEFAULT (datetime('now', 'localtime')),
    FOREIGN KEY (user_uid) REFERENCES users(user_uid)
);

-- 默认演示档案初始化
INSERT OR IGNORE INTO users (user_uid, nickname, companion_name, age, notes)
VALUES ('xiaoao_001', '小奥', '阿狸', 7, '孤独症社会适应农场康复演示档案');

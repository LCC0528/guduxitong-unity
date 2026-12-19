---
description: 孤独症儿童康复与心理评估系统（guduxitong-unity）工作区必读规则：包含仓库地址、安全红线与每轮改动 Git 存档规范。
---

# 项目开发与协作必读规则

> 本文件（`AGENTS.md`）位于工作区根目录，**每次开启新对话时系统都会自动加载**，所有对话均需严格遵守。

## 1. 项目与仓库信息

- **GitHub 仓库**：https://github.com/LCC0528/guduxitong-unity
- **默认远端 / 分支**：`origin` / `main`
- **关键文档**（动手改代码前先核对当前进度与设计约定）：
  - `WIKI.md`：**项目活文档 / 进度与待办总控台（每次开启新对话必先阅读，完成每轮改动后必须同步更新进度、待办与变更日志）**
  - `开发文档.md`：整体架构、模块说明与汇报主线
  - `开发步骤清单.md`：分阶段开发清单与验收标准

## 2. 安全红线（严禁泄露密钥与大缓存）

- **严禁提交密钥文件**：`secrets.json`、`**/secrets.json`、`.env`、`*.env` 以及任何硬编码的 DeepSeek / 百度智能云 API Key 绝对不得加入 Git 暂存区或推送到 GitHub。
- **严禁提交 Unity 临时缓存**：确保 `.gitignore` 持续忽略 `Library/`、`Temp/`、`Obj/`、`Build/`、`Builds/`、`Logs/`、`UserSettings/`、`.vs/`、`*.csproj`、`*.sln`。
- 每次 `git commit` 前，必须通过 `git status --short` 核对变更清单，确认无敏感文件与大体积缓存误入。

## 3. 每轮改动 Git 存档与推送规范

1. **每轮改动必做本地存档（强制）**：
   - 每完成一轮有效代码/文档/场景改动后，**必须**执行本地 `git add` + `git commit` 进行存档，提交信息简洁明确（推荐 `feat:` / `fix:` / `docs:` / `chore:` 前缀），为下一轮修改留出可随时回滚的安全点。
   - 如准备进行高风险重构或大幅修改，应先确认当前工作区已存档（clean working tree），必要时新建临时分支，避免改毁后无法回档。
2. **远端推送策略（里程碑推送 / 按需推送）**：
   - 日常单轮小改默认只做**本地 `git commit` 存档**，快速留档且不把未验收的半成品推到远端（特别是后续启用 GitHub Pages 后，避免误推未测通的网页改动）。
   - 每当**一个完整功能模块或阶段验收通过**（如 Unity 0 编译报错可运行、网页本地验证通过），或用户明确要求同步时，执行 `git push origin main` 推送到 `https://github.com/LCC0528/guduxitong-unity` 进行云端备份。
3. **多对话并行防冲突**：
   - 严禁在另一个对话正在写入文件或执行 Git 命令时并发执行 `git add` / `git commit` / `git push`，防止产生 `.git/index.lock` 冲突或提交不一致的半成品。

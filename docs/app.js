(() => {
  "use strict";

  const STORAGE_KEYS = {
    API: "gudu_deepseek_config_v1",
    ARCHIVE: "gudu_unity_archive_v1",
    HISTORY: "gudu_assessment_history_v1",
    PRESCRIPTION: "gudu_farm_prescription_v1",
  };

  const EMOTION_META = {
    calm: { badge: "🌤️ 平静陪伴", caption: "温和陪伴中 · 随时准备听小奥说话" },
    happy: { badge: "☀️ 开心欣喜", caption: "阿狸好开心！正在为小奥的收获欢呼～" },
    listening: { badge: "👂 专注倾听", caption: "竖起小耳朵，认真听小奥讲每一句话..." },
    comfort: { badge: "💛 轻声安慰", caption: "没关系哦，阿狸就在你身边陪着你慢慢来" },
    encourage: { badge: "🌟 加油鼓励", caption: "小奥已经迈出很棒的一步啦，继续加油！" },
  };

  const TASK_LABELS = {
    greet_ali: "向阿狸打招呼",
    sow_flower_field: "种子袋播种花田",
    water_bloom_field: "浇水盛开鲜花",
    pickup_watering_can: "拿起小水壶",
    water_flower_patch: "给花丛浇水开花",
    pick_apples: "采摘红苹果",
    deliver_basket: "放入果篮分享",
    spin_windmill: "转动祈愿大风车",
  };

  const AI_STYLE_MAP = {
    gentle_step: {
      label: "超温柔分步拆解",
      prompt: "每次只给孩子 1 个极小、具体的行动步骤，语气温柔缓慢，多肯定孩子的尝试，绝不催促。",
    },
    clear_concise: {
      label: "清晰简洁短句",
      prompt: "使用简短、直接、无歧义的日常词汇，每次回复不超过 2 句，降低听觉和认知负荷。",
    },
    playful_praise: {
      label: "活泼童趣夸奖",
      prompt: "语气轻快温暖，多用花朵、苹果、风车等农场画面夸奖孩子，激发探索与沟通兴趣。",
    },
  };

  const DEMO_UNITY_ARCHIVE = {
    schema_version: "1.0",
    user: {
      user_uid: "xiaoao_001",
      nickname: "小奥",
      companion_name: "阿狸",
      age: 7,
      updated_at: "2026-12-19 14:20:00",
    },
    rehab_tasks: [
      {
        session_id: "sess_demo_20261219",
        user_uid: "xiaoao_001",
        task_code: "greet_ali",
        task_name: "向小伙伴阿狸打招呼",
        status: "completed",
        help_count: 0,
        interaction_count: 1,
        duration_sec: 6.4,
        completed_at: "2026-12-19 14:15:10",
      },
      {
        session_id: "sess_demo_20261219",
        user_uid: "xiaoao_001",
        task_code: "sow_flower_field",
        task_name: "拿种子袋在右侧花田完成播种",
        status: "completed",
        help_count: 1,
        interaction_count: 3,
        duration_sec: 28.5,
        completed_at: "2026-12-19 14:15:39",
      },
      {
        session_id: "sess_demo_20261219",
        user_uid: "xiaoao_001",
        task_code: "water_bloom_field",
        task_name: "提水壶浇灌花田让鲜花盛开",
        status: "completed",
        help_count: 0,
        interaction_count: 4,
        duration_sec: 21.2,
        completed_at: "2026-12-19 14:16:00",
      },
      {
        session_id: "sess_demo_20261219",
        user_uid: "xiaoao_001",
        task_code: "pick_apples",
        task_name: "采摘 3 个成熟红苹果",
        status: "completed",
        help_count: 2,
        interaction_count: 8,
        duration_sec: 54.0,
        completed_at: "2026-12-19 14:16:54",
      },
      {
        session_id: "sess_demo_20261219",
        user_uid: "xiaoao_001",
        task_code: "deliver_basket",
        task_name: "将红苹果放进果篮分享给阿狸",
        status: "completed",
        help_count: 0,
        interaction_count: 2,
        duration_sec: 12.8,
        completed_at: "2026-12-19 14:17:07",
      },
      {
        session_id: "sess_demo_20261219",
        user_uid: "xiaoao_001",
        task_code: "spin_windmill",
        task_name: "转动果园入口祈愿大风车",
        status: "completed",
        help_count: 0,
        interaction_count: 2,
        duration_sec: 15.6,
        completed_at: "2026-12-19 14:17:23",
      },
    ],
    dialogue_logs: [
      {
        session_id: "sess_demo_20261219",
        user_uid: "xiaoao_001",
        source: "unity",
        input_mode: "voice",
        speaker: "小奥",
        content: "阿狸你好呀！",
        task_context: "任务 1：向小伙伴阿狸打招呼",
        created_at: "2026-12-19 14:15:09",
      },
      {
        session_id: "sess_demo_20261219",
        user_uid: "xiaoao_001",
        source: "unity",
        input_mode: "voice",
        speaker: "阿狸",
        content: "小奥你好呀！听到你的声音我好开心。我们先去右边花田入口旁拿花种子袋，按 E 撒进沃土里吧～",
        task_context: "任务 1：向小伙伴阿狸打招呼",
        created_at: "2026-12-19 14:15:11",
      },
      {
        session_id: "sess_demo_20261219",
        user_uid: "xiaoao_001",
        source: "unity",
        input_mode: "voice",
        speaker: "小奥",
        content: "种子袋在哪里呀？",
        task_context: "任务 2：拿种子袋给右侧花田播种",
        created_at: "2026-12-19 14:15:24",
      },
      {
        session_id: "sess_demo_20261219",
        user_uid: "xiaoao_001",
        source: "unity",
        input_mode: "voice",
        speaker: "阿狸",
        content: "就在你右手边木栅栏门口旁边哦，走近看到高亮提示按一下 E 就能拿起来啦！",
        task_context: "任务 2：拿种子袋给右侧花田播种",
        created_at: "2026-12-19 14:15:26",
      },
      {
        session_id: "sess_demo_20261219",
        user_uid: "xiaoao_001",
        source: "unity",
        input_mode: "voice",
        speaker: "小奥",
        content: "苹果树有点高，怎么摘苹果？",
        task_context: "任务 4：采摘成熟红苹果（1/3）",
        created_at: "2026-12-19 14:16:30",
      },
      {
        session_id: "sess_demo_20261219",
        user_uid: "xiaoao_001",
        source: "unity",
        input_mode: "voice",
        speaker: "阿狸",
        content: "你已经摘到 1 个啦真厉害！走到低一点的红苹果旁边，看到提示按 E 就能摘下来，慢慢来不着急哦。",
        task_context: "任务 4：采摘成熟红苹果（1/3）",
        created_at: "2026-12-19 14:16:32",
      },
    ],
  };

  const DEFAULT_TREND_BASELINE = [
    {
      id: "base_1",
      label: "第 1 次 · 初识农场",
      created_at: "2026-12-08 10:15",
      mood_label: "轻度紧张",
      is_demo: true,
      scores: { joy: 62, calm: 58, social: 54, clarity: 60, safety: 64 },
      summary: "初次进入 3D 农场时偏谨慎，主要通过文字短句与阿狸确认步骤。",
    },
    {
      id: "base_2",
      label: "第 2 次 · 熟悉互动",
      created_at: "2026-12-11 15:40",
      mood_label: "逐渐放松",
      is_demo: true,
      scores: { joy: 70, calm: 68, social: 65, clarity: 67, safety: 73 },
      summary: "开始主动尝试浇水开花并完成采摘，遇卡顿能按 V 向阿狸简短求助。",
    },
    {
      id: "base_3",
      label: "第 3 次 · 主动求助",
      created_at: "2026-12-15 16:05",
      mood_label: "平静积极",
      is_demo: true,
      scores: { joy: 78, calm: 76, social: 74, clarity: 75, safety: 80 },
      summary: "农场 6 项任务流畅度明显提升，愿意向阿狸分享看到花开的喜悦。",
    },
    {
      id: "base_4",
      label: "第 4 次 · 分享喜悦",
      created_at: "2026-12-18 11:20",
      mood_label: "开心满足",
      is_demo: true,
      scores: { joy: 84, calm: 81, social: 80, clarity: 82, safety: 86 },
      summary: "表达更完整，遇到采摘困难能稳定情绪并主动寻求同伴支持。",
    },
  ];

  // ==================== Runtime State ====================
  const state = {
    apiConfig: loadApiConfig(),
    archive: loadSavedArchive(),
    archiveSourceLabel: "",
    chatMessages: [],
    latestAssessment: null,
    assessmentHistory: loadAssessmentHistory(),
    charts: {
      radar: null,
      taskBar: null,
      trendLine: null,
    },
    recognition: null,
    isRecording: false,
    speakingTimer: null,
    isBusy: false,
  };

  // ==================== Helpers ====================
  const $ = (id) => document.getElementById(id);

  function nowShort() {
    const d = new Date();
    const pad = (n) => String(n).padStart(2, "0");
    return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())} ${pad(d.getHours())}:${pad(d.getMinutes())}`;
  }

  function nowTimeOnly() {
    const d = new Date();
    const pad = (n) => String(n).padStart(2, "0");
    return `${pad(d.getHours())}:${pad(d.getMinutes())}`;
  }

  function clampScore(val, fallback = 75) {
    const num = Number(val);
    if (Number.isNaN(num)) return fallback;
    return Math.max(0, Math.min(100, Math.round(num)));
  }

  function escapeHtml(str) {
    return String(str ?? "")
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;");
  }

  let toastTimer = null;
  function showToast(msg) {
    const el = $("toast");
    if (!el) return;
    el.textContent = msg;
    el.classList.remove("hidden");
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => el.classList.add("hidden"), 3200);
  }

  function loadApiConfig() {
    try {
      const raw = localStorage.getItem(STORAGE_KEYS.API);
      if (raw) {
        const parsed = JSON.parse(raw);
        return {
          apiKey: (parsed.apiKey || "").trim(),
          apiBase: (parsed.apiBase || "https://api.deepseek.com").trim().replace(/\/+$/, ""),
          model: (parsed.model || "deepseek-chat").trim(),
        };
      }
    } catch (_) {}
    return { apiKey: "", apiBase: "https://api.deepseek.com", model: "deepseek-chat" };
  }

  function loadSavedArchive() {
    try {
      const raw = localStorage.getItem(STORAGE_KEYS.ARCHIVE);
      if (raw) {
        const parsed = JSON.parse(raw);
        if (parsed && parsed.archive) {
          return parsed.archive;
        }
      }
    } catch (_) {}
    return null;
  }

  function safeSetStorage(key, value) {
    try {
      localStorage.setItem(key, value);
    } catch (_) {}
  }

  function loadAssessmentHistory() {
    try {
      const raw = localStorage.getItem(STORAGE_KEYS.HISTORY);
      if (raw) {
        const parsed = JSON.parse(raw);
        if (Array.isArray(parsed)) return parsed;
      }
    } catch (_) {}
    const seeded = JSON.parse(JSON.stringify(DEFAULT_TREND_BASELINE));
    safeSetStorage(STORAGE_KEYS.HISTORY, JSON.stringify(seeded));
    return seeded;
  }

  function saveAssessmentHistory() {
    safeSetStorage(STORAGE_KEYS.HISTORY, JSON.stringify(state.assessmentHistory));
  }

  function hasRealApiKey() {
    return Boolean(state.apiConfig.apiKey && state.apiConfig.apiKey.length >= 10);
  }

  // ==================== Tab Switching ====================
  function initTabs() {
    const buttons = document.querySelectorAll(".tab-btn");
    buttons.forEach((btn) => {
      btn.addEventListener("click", () => {
        const target = btn.dataset.tab;
        buttons.forEach((b) => {
          const active = b.dataset.tab === target;
          b.classList.toggle("active", active);
          b.setAttribute("aria-selected", String(active));
        });
        $("panel-child").classList.toggle("active", target === "child");
        $("panel-caregiver").classList.toggle("active", target === "caregiver");

        // Trigger Chart.js resize cleanly when switching to visible tab
        setTimeout(() => {
          Object.values(state.charts).forEach((ch) => {
            if (ch && typeof ch.resize === "function") ch.resize();
          });
        }, 60);
      });
    });
  }

  // ==================== Ali Avatar Engine ====================
  function setAliEmotion(emotion) {
    const key = EMOTION_META[emotion] ? emotion : "calm";
    const stage = $("ali-stage");
    stage.dataset.emotion = key;
    $("ali-state-badge").textContent = EMOTION_META[key].badge;
    $("ali-mood-caption").textContent = EMOTION_META[key].caption;

    document.querySelectorAll(".emotion-pill").forEach((pill) => {
      pill.classList.toggle("active", pill.dataset.emotion === key);
    });
  }

  function triggerAliSpeaking(text) {
    const stage = $("ali-stage");
    clearTimeout(state.speakingTimer);
    stage.classList.add("speaking");

    const estMs = Math.max(1200, Math.min(5200, (text || "").length * 95));
    state.speakingTimer = setTimeout(() => {
      stage.classList.remove("speaking");
    }, estMs);

    if ($("toggle-tts").checked && "speechSynthesis" in window && text) {
      try {
        window.speechSynthesis.cancel();
        const utter = new SpeechSynthesisUtterance(text);
        utter.lang = "zh-CN";
        utter.rate = 0.96;
        utter.pitch = 1.15;
        utter.onend = () => stage.classList.remove("speaking");
        window.speechSynthesis.speak(utter);
      } catch (_) {}
    }
  }

  function initEmotionPills() {
    document.querySelectorAll(".emotion-pill").forEach((pill) => {
      pill.addEventListener("click", () => {
        setAliEmotion(pill.dataset.emotion);
      });
    });
  }

  // ==================== Unity Archive Processing ====================
  function normalizeArchive(raw) {
    if (!raw || typeof raw !== "object") {
      throw new Error("文件内容不是合法的 JSON 对象");
    }
    const tasks = Array.isArray(raw.rehab_tasks) ? raw.rehab_tasks : [];
    const logs = Array.isArray(raw.dialogue_logs) ? raw.dialogue_logs : [];
    const user = raw.user && typeof raw.user === "object"
      ? raw.user
      : { user_uid: "xiaoao_001", nickname: "小奥", companion_name: "阿狸", age: 7, updated_at: nowShort() };

    if (!tasks.length && !logs.length && !raw.schema_version) {
      throw new Error("未检测到 rehab_tasks 或 dialogue_logs 字段，请确认导入的是 Unity 导出的 rehab_archive.json");
    }

    return {
      schema_version: raw.schema_version || "1.0",
      user: {
        user_uid: user.user_uid || "xiaoao_001",
        nickname: user.nickname || "小奥",
        companion_name: user.companion_name || "阿狸",
        age: Number(user.age) || 7,
        updated_at: user.updated_at || nowShort(),
      },
      rehab_tasks: tasks,
      dialogue_logs: logs,
    };
  }

  function summarizeArchive(archive) {
    if (!archive) return null;
    const tasks = archive.rehab_tasks || [];
    const logs = archive.dialogue_logs || [];
    const uniqueTaskCodes = new Set(tasks.map((t) => t.task_code || t.task_name));
    const sessions = new Set([
      ...tasks.map((t) => t.session_id).filter(Boolean),
      ...logs.map((d) => d.session_id).filter(Boolean),
    ]);

    let totalDuration = 0;
    let totalHelp = 0;
    let totalInteractions = 0;
    let slowestTask = null;

    tasks.forEach((t) => {
      const dur = Number(t.duration_sec) || 0;
      totalDuration += dur;
      totalHelp += Number(t.help_count) || 0;
      totalInteractions += Number(t.interaction_count) || 0;
      if (!slowestTask || dur > (Number(slowestTask.duration_sec) || 0)) {
        slowestTask = t;
      }
    });

    const childDialogues = logs.filter((d) => d.speaker !== archive.user.companion_name);
    const taskShortNames = Array.from(uniqueTaskCodes).map(
      (code) => TASK_LABELS[code] || tasks.find((t) => (t.task_code || t.task_name) === code)?.task_name || code
    );

    return {
      nickname: archive.user.nickname || "小奥",
      companionName: archive.user.companion_name || "阿狸",
      uniqueTaskCount: uniqueTaskCodes.size,
      totalTaskRecords: tasks.length,
      sessionCount: Math.max(1, sessions.size),
      totalDuration: Math.round(totalDuration * 10) / 10,
      avgDuration: tasks.length ? Math.round((totalDuration / tasks.length) * 10) / 10 : 0,
      totalHelp,
      totalInteractions,
      dialogueCount: logs.length,
      childDialogueCount: childDialogues.length,
      slowestTask,
      taskShortNames,
    };
  }

  function applyUnityArchive(rawArchive, sourceLabel) {
    const normalized = normalizeArchive(rawArchive);
    state.archive = normalized;
    state.archiveSourceLabel = sourceLabel || "rehab_archive.json";

    try {
      localStorage.setItem(
        STORAGE_KEYS.ARCHIVE,
        JSON.stringify({ label: state.archiveSourceLabel, archive: normalized })
      );
    } catch (_) {}

    renderArchiveStatusStrip();
    renderFarmMemoryCard();
    renderCaregiverDashboard();

    // Sync child profile into prescription form gently
    if (normalized.user.nickname) $("rx-child-name").value = normalized.user.nickname;
    if (normalized.user.age) $("rx-child-age").value = normalized.user.age;
    if (normalized.user.companion_name) $("rx-companion-name").value = normalized.user.companion_name;
    updatePrescriptionPreview();

    showToast(`已成功联动 Unity 农场档案（${state.archiveSourceLabel}）`);
  }

  function renderArchiveStatusStrip() {
    const badge = $("archive-status-badge");
    const textEl = $("archive-status-text");
    if (!state.archive) {
      badge.classList.remove("loaded");
      textEl.textContent = "当前尚未导入 Unity 档案（点击上方「导入 Unity 档案」或「加载演示档案」即可打通双端记忆）";
      return;
    }
    const s = summarizeArchive(state.archive);
    badge.classList.add("loaded");
    textEl.textContent = `已联动 Unity 档案「${state.archiveSourceLabel}」· ${s.nickname} 已达成 ${Math.min(s.uniqueTaskCount, 6)} 项农场任务，累计耗时 ${s.totalDuration}s，求助 ${s.totalHelp} 次，对话 ${s.dialogueCount} 条`;
  }

  function renderFarmMemoryCard() {
    const body = $("farm-memory-body");
    const tag = $("memory-sync-tag");
    if (!state.archive) {
      tag.textContent = "等待档案";
      tag.className = "tag tag-amber";
      body.innerHTML = `<p class="muted-note">尚未加载 Unity 农场记录。点击右上角「导入 Unity 档案」选择 <code>database/rehab_archive.json</code>，或点击「加载演示档案」立即体验双端记忆联动。</p>`;
      return;
    }

    const s = summarizeArchive(state.archive);
    tag.textContent = "已记住农场经历";
    tag.className = "tag tag-green";

    const tagsHtml = s.taskShortNames
      .slice(0, 8)
      .map((name) => `<span class="memory-task-tag">✓ ${escapeHtml(name)}</span>`)
      .join("");

    body.innerHTML = `
      <div class="memory-stats">
        <span class="memory-stat-chip">👧 档案：<strong>${escapeHtml(s.nickname)}</strong></span>
        <span class="memory-stat-chip">⏱️ 总耗时：<strong>${s.totalDuration}s</strong></span>
        <span class="memory-stat-chip">🙋 求助：<strong>${s.totalHelp} 次</strong></span>
        <span class="memory-stat-chip">💬 农场对话：<strong>${s.dialogueCount} 条</strong></span>
      </div>
      <div class="memory-task-tags">${tagsHtml || '<span class="muted-note">暂无任务明细</span>'}</div>
    `;
  }

  function renderCaregiverDashboard() {
    const dropMeta = $("dropzone-meta");
    if (!state.archive) {
      $("kpi-completed").textContent = "0 / 6";
      $("kpi-sessions").textContent = "训练场次：0 次";
      $("kpi-duration").textContent = "0.0 s";
      $("kpi-avg-duration").textContent = "单任务平均：--";
      $("kpi-help").textContent = "0 次";
      $("kpi-dialogues").textContent = "0 条";
      $("kpi-interactions").textContent = "场景道具交互：0 次";
      $("task-count-tag").textContent = "0 条记录";
      $("dialogue-count-tag").textContent = "0 条对话";
      renderTaskBarChart([]);
      return;
    }

    const s = summarizeArchive(state.archive);
    dropMeta.textContent = `当前已加载：${state.archiveSourceLabel}（更新时间 ${state.archive.user.updated_at} · Schema v${state.archive.schema_version}）`;

    $("kpi-completed").textContent = `${Math.min(s.uniqueTaskCount, 6)} / 6`;
    $("kpi-sessions").textContent = `训练场次：${s.sessionCount} 次（共 ${s.totalTaskRecords} 条记录）`;
    $("kpi-duration").textContent = `${s.totalDuration.toFixed(1)} s`;
    $("kpi-avg-duration").textContent = `单任务平均：${s.avgDuration.toFixed(1)} s`;
    $("kpi-help").textContent = `${s.totalHelp} 次`;
    $("kpi-help-note").textContent = s.totalHelp > 0 ? "孩子愿意主动求助，是很好的沟通起点" : "本轮独立完成度很高";
    $("kpi-dialogues").textContent = `${s.dialogueCount} 条`;
    $("kpi-interactions").textContent = `场景道具交互：${s.totalInteractions} 次`;
    $("task-count-tag").textContent = `${s.totalTaskRecords} 条记录`;
    $("dialogue-count-tag").textContent = `${s.dialogueCount} 条对话`;

    // Render Task List
    const taskListEl = $("unity-task-list");
    if (!state.archive.rehab_tasks.length) {
      taskListEl.innerHTML = `<p class="muted-note">档案中暂无任务完成记录。</p>`;
    } else {
      taskListEl.innerHTML = state.archive.rehab_tasks
        .map((t) => {
          const dur = (Number(t.duration_sec) || 0).toFixed(1);
          const help = Number(t.help_count) || 0;
          const inter = Number(t.interaction_count) || 0;
          return `
            <div class="task-item">
              <div class="task-item-top">
                <strong>${escapeHtml(t.task_name || TASK_LABELS[t.task_code] || t.task_code)}</strong>
                <span class="tag tag-green">已完成</span>
              </div>
              <div class="task-item-meta">
                <span>⏱️ 耗时 <strong>${dur}s</strong></span>
                <span>🙋 求助 <strong>${help} 次</strong></span>
                <span>🖐️ 交互 <strong>${inter} 次</strong></span>
                <span>🕒 ${escapeHtml(t.completed_at || "")}</span>
              </div>
            </div>
          `;
        })
        .join("");
    }

    // Render Dialogue Timeline
    const timelineEl = $("unity-dialogue-timeline");
    if (!state.archive.dialogue_logs.length) {
      timelineEl.innerHTML = `<p class="muted-note">档案中暂无 Unity 语音/文字对话流水。</p>`;
    } else {
      timelineEl.innerHTML = state.archive.dialogue_logs
        .map((d) => {
          const isChild = d.speaker !== state.archive.user.companion_name;
          const modeLabel = d.input_mode === "voice" ? "🎙️ 语音" : "⌨️ 文字";
          return `
            <div class="timeline-item ${isChild ? "child" : "ali"}">
              <div class="timeline-top">
                <span>
                  <span class="timeline-speaker">${escapeHtml(d.speaker)}</span>
                  · ${modeLabel} · ${escapeHtml(d.created_at || "")}
                </span>
                ${d.task_context ? `<span class="timeline-context">${escapeHtml(d.task_context)}</span>` : ""}
              </div>
              <p class="timeline-text">${escapeHtml(d.content)}</p>
            </div>
          `;
        })
        .join("");
    }

    // Aggregate per task code for Bar Chart
    const grouped = new Map();
    state.archive.rehab_tasks.forEach((t) => {
      const code = t.task_code || t.task_name || "unknown";
      const label = TASK_LABELS[code] || t.task_name || code;
      if (!grouped.has(code)) {
        grouped.set(code, { label, duration: 0, help: 0, count: 0 });
      }
      const g = grouped.get(code);
      g.duration += Number(t.duration_sec) || 0;
      g.help += Number(t.help_count) || 0;
      g.count += 1;
    });
    const chartData = Array.from(grouped.values()).map((g) => ({
      label: g.label,
      avgDuration: Math.round((g.duration / g.count) * 10) / 10,
      help: g.help,
    }));
    renderTaskBarChart(chartData);
  }

  function handleArchiveFile(file) {
    if (!file) return;
    const reader = new FileReader();
    reader.onload = () => {
      try {
        const parsed = JSON.parse(String(reader.result || ""));
        applyUnityArchive(parsed, file.name);
      } catch (err) {
        showToast(`档案解析失败：${err.message}`);
      }
    };
    reader.readAsText(file, "utf-8");
  }

  function initArchiveImportControls() {
    [$("archive-file-input"), $("archive-file-input-2")].forEach((input) => {
      input.addEventListener("change", (e) => {
        const file = e.target.files?.[0];
        if (file) handleArchiveFile(file);
        e.target.value = "";
      });
    });

    [$("btn-load-demo"), $("btn-load-demo-2")].forEach((btn) => {
      btn.addEventListener("click", () => {
        applyUnityArchive(DEMO_UNITY_ARCHIVE, "阳光农场完整样例档案");
      });
    });

    const dz = $("archive-dropzone");
    ["dragenter", "dragover"].forEach((ev) => {
      dz.addEventListener(ev, (e) => {
        e.preventDefault();
        dz.classList.add("dragover");
      });
    });
    ["dragleave", "drop"].forEach((ev) => {
      dz.addEventListener(ev, (e) => {
        e.preventDefault();
        dz.classList.remove("dragover");
      });
    });
    dz.addEventListener("drop", (e) => {
      const file = e.dataTransfer?.files?.[0];
      if (file) handleArchiveFile(file);
    });
  }

  // ==================== Chat System (Empathy + Unity Memory) ====================
  function appendChatMessage(role, content, extraTag = "") {
    const item = {
      role, // 'ali' | 'child'
      content,
      time: nowTimeOnly(),
      tag: extraTag,
    };
    state.chatMessages.push(item);

    const container = $("chat-messages");
    const row = document.createElement("div");
    row.className = `msg-row ${role}`;
    const speaker = role === "ali" ? (state.archive?.user?.companion_name || "阿狸") : (state.archive?.user?.nickname || "小奥");
    row.innerHTML = `
      <div class="msg-meta">
        <strong>${escapeHtml(speaker)}</strong>
        <span>${item.time}</span>
        ${extraTag ? `<span class="tag tag-amber">${escapeHtml(extraTag)}</span>` : ""}
      </div>
      <div class="msg-bubble">${escapeHtml(content)}</div>
    `;
    container.appendChild(row);
    container.scrollTop = container.scrollHeight;
  }

  function initWelcomeChat() {
    $("chat-messages").innerHTML = "";
    state.chatMessages = [];
    const name = state.archive?.user?.nickname || "小奥";
    appendChatMessage(
      "ali",
      `你好呀${name}！我是你的小伙伴阿狸～在阳光农场玩完以后，有什么开心的小事、或者觉得有点难的地方，都可以告诉我哦。`,
      hasRealApiKey() ? "DeepSeek" : "演示陪伴"
    );
  }

  function startFarmMemoryGreeting() {
    if (!state.archive) {
      applyUnityArchive(DEMO_UNITY_ARCHIVE, "阳光农场完整样例档案");
    }
    const s = summarizeArchive(state.archive);
    const taskPreview = s.taskShortNames.slice(0, 3).join("、");
    const slowestText = s.slowestTask
      ? `我记得你在「${TASK_LABELS[s.slowestTask.task_code] || s.slowestTask.task_name}」那里花了 ${Number(s.slowestTask.duration_sec).toFixed(0)} 秒，真的很认真没有放弃！`
      : "";
    const greeting = `${s.nickname}！我都记得刚才在阳光农场里发生的事哦～你完成了${taskPreview || "好多农场小任务"}！${slowestText}玩完之后，现在心里感觉怎么样呀？`;

    setAliEmotion("happy");
    appendChatMessage("ali", greeting, "农场记忆联动");
    triggerAliSpeaking(greeting);
  }

  function buildFarmContextPrompt() {
    if (!state.archive) return "当前尚未导入 Unity 农场训练档案。";
    const s = summarizeArchive(state.archive);
    const taskLines = state.archive.rehab_tasks
      .map((t) => `- ${t.task_name || t.task_code}：耗时 ${Number(t.duration_sec).toFixed(1)}s，求助 ${t.help_count} 次，交互 ${t.interaction_count} 次`)
      .join("\n");
    const recentLogs = state.archive.dialogue_logs
      .slice(-6)
      .map((d) => `- ${d.speaker}(${d.input_mode})：${d.content}`)
      .join("\n");
    return `儿童昵称：${s.nickname}（${state.archive.user.age}岁），伙伴：${s.companionName}。
Unity 3D 阳光农场行为表现摘要：完成 ${s.uniqueTaskCount} 类任务，累计耗时 ${s.totalDuration} 秒，主动按 V 求助 ${s.totalHelp} 次，交互 ${s.totalInteractions} 次。
任务明细：
${taskLines || "暂无"}
农场现场对话摘录：
${recentLogs || "暂无"}`;
  }

  async function callDeepSeek(messages, temperature = 0.7, maxTokens = 450) {
    const endpoint = `${state.apiConfig.apiBase}/v1/chat/completions`;
    const res = await fetch(endpoint, {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${state.apiConfig.apiKey}`,
      },
      body: JSON.stringify({
        model: state.apiConfig.model || "deepseek-chat",
        messages,
        temperature,
        max_tokens: maxTokens,
      }),
    });

    if (!res.ok) {
      const errText = await res.text();
      throw new Error(`HTTP ${res.status}: ${errText.slice(0, 140)}`);
    }
    const data = await res.json();
    const content = data?.choices?.[0]?.message?.content;
    if (!content) throw new Error("DeepSeek 返回内容为空");
    return content.trim();
  }

  const demoReplyCounters = { negative: 0, difficult: 0, positive: 0, neutral: 0 };

  function pickRotating(bucket, list) {
    const idx = (demoReplyCounters[bucket] || 0) % list.length;
    demoReplyCounters[bucket] = idx + 1;
    return list[idx];
  }

  function generateDemoReply(userText) {
    const text = userText.toLowerCase();
    const name = state.archive?.user?.nickname || "小奥";
    const s = summarizeArchive(state.archive);

    // 1. 优先识别否定词与负向情绪（避免“不开心”误命中“开心”）
    const hasNegatedPositive = /不开心|不高兴|不喜欢|不好玩|不好看|不快乐|没意思|没劲|不舒服|不想/.test(text);
    const hasNegativeMood = /难过|伤心|委屈|生气|讨厌|哭|低落|郁闷|孤单|无聊|紧张|害怕|怕|累|焦虑|烦/.test(text);

    if (hasNegatedPositive || hasNegativeMood) {
      const comfortReplies = [
        `抱抱你呀${name}，听起来你现在心里有点不开心呢。没关系的，难过或者不想笑的时候不用勉强自己，阿狸会安安静静陪在你旁边。愿意告诉我发生什么事了吗？`,
        `谢谢你愿意把不开心的心情告诉阿狸，这已经非常勇敢啦！我们可以先一起深吸一口气，慢慢吐出来～想不想聊一聊是什么让你觉得不舒服呀？`,
        `阿狸听到了哦，${name}现在心情有点低落对不对？不管什么原因，你的感受都很重要。今天不需要着急完成任务，阿狸陪你慢慢休息一会儿好不好？`,
      ];
      return {
        emotion: "comfort",
        reply: pickRotating("negative", comfortReplies),
      };
    }

    // 2. 遇到困难 / 着急 / 求助
    if (/难|着急|不会|求助|苹果|卡|找不到|慢|失败/.test(text)) {
      const helpHint = s && s.totalHelp > 0 ? `刚才在农场里你主动向我求助了 ${s.totalHelp} 次，说明你很懂得找帮手呢！` : "";
      const encourageReplies = [
        `觉得有点难是很正常的呀！${helpHint}遇到着急的时候，可以先停下来喘口气，再叫阿狸一起拆成一小步一小步来哦。`,
        `没关系呀${name}，慢慢来一点都不丢人～就像在阳光农场里一样，卡住了随时问阿狸，我们一起想办法！`,
      ];
      return {
        emotion: "encourage",
        reply: pickRotating("difficult", encourageReplies),
      };
    }

    // 3. 正向情绪 / 农场快乐体验
    if (/花|浇水|种子|开心|高兴|喜欢|风车|棒|好玩|漂亮|好看|谢谢/.test(text)) {
      const happyReplies = [
        `哇，听到你这么说我也好开心呀！看到满园鲜花哗啦啦盛开、祈愿大风车转起来的时候，${name}一定很有成就感吧～`,
        `太棒啦${name}！你今天笑起来的样子一定特别可爱，农场里还有哪一个小角落是你最想再逛一次的呀？`,
        `阿狸给你鼓掌！把开心的事分享给好朋友，快乐就会变成双倍哦～`,
      ];
      return {
        emotion: "happy",
        reply: pickRotating("positive", happyReplies),
      };
    }

    // 4. 常规倾听与自然承接
    const neutralReplies = s
      ? [
          `我认真听到你说的啦${name}！你今天在阳光农场完成了 ${Math.min(s.uniqueTaskCount, 6)} 项任务，真的很棒。现在还想跟阿狸多聊两句，还是点击下方生成专属心理评估雷达图呢？`,
          `嗯嗯，阿狸一直在认真听呢～你可以随便说说今天心里的小想法，不管开心还是有点小烦恼都可以告诉我哦。`,
        ]
      : [
          `阿狸认真听到啦，谢谢你愿意跟我说话～（提示：当前为演示模式，点击右上角「配置 Key」导入你的 secrets.json 就能让阿狸接入真实 DeepSeek 自由对话哦！）`,
          `嗯嗯，我都在听着呢${name}！你今天的心情更像温暖的小太阳，还是有点小云朵呀？`,
        ];
    return {
      emotion: "calm",
      reply: pickRotating("neutral", neutralReplies),
    };
  }

  async function sendChatMessage(rawText) {
    const text = (rawText || "").trim();
    if (!text || state.isBusy) return;

    state.isBusy = true;
    $("btn-send-chat").disabled = true;
    appendChatMessage("child", text);
    setAliEmotion("listening");

    try {
      let replyText = "";
      let emotion = "calm";

      if (hasRealApiKey()) {
        const caregiverNote = $("rx-caregiver-note")?.value?.trim() || "";
        const systemPrompt = `你是孤独症儿童康复平台中的温暖虚拟小伙伴「阿狸」，正在陪伴儿童进行日常心理倾诉。
要求：
1. 语气真诚、温柔、简短（2～3 句话，80字以内），适合儿童理解，多肯定和共情，严禁说教或临床诊断口吻。
2. 结合以下 Unity 3D 阳光农场行为记忆自然回应（如有）：
${buildFarmContextPrompt()}
${caregiverNote ? `3. 家长/康复师特别备注：${caregiverNote}` : ""}
4. 请在回复最开头用方括号标注你此刻的表情情绪，只能从 [calm]、[happy]、[listening]、[comfort]、[encourage] 中选一个，例如：[happy] 小奥真棒！`;

        const historyMsgs = state.chatMessages.slice(-8).map((m) => ({
          role: m.role === "ali" ? "assistant" : "user",
          content: m.content,
        }));

        const rawReply = await callDeepSeek(
          [{ role: "system", content: systemPrompt }, ...historyMsgs],
          0.75,
          220
        );

        const match = rawReply.match(/^\[(calm|happy|listening|comfort|encourage)\]\s*/i);
        if (match) {
          emotion = match[1].toLowerCase();
          replyText = rawReply.slice(match[0].length).trim();
        } else {
          replyText = rawReply;
        }
        appendChatMessage("ali", replyText, "DeepSeek 实时");
      } else {
        await new Promise((r) => setTimeout(r, 420));
        const demo = generateDemoReply(text);
        emotion = demo.emotion;
        replyText = demo.reply;
        appendChatMessage("ali", replyText, "演示模式");
      }

      setAliEmotion(emotion);
      triggerAliSpeaking(replyText);
    } catch (err) {
      setAliEmotion("comfort");
      appendChatMessage("ali", `哎呀，刚才连接 DeepSeek 遇到一点小波动（${err.message}），你可以检查 Key 设置，或先切回演示模式继续聊哦。`, "连接提示");
    } finally {
      state.isBusy = false;
      $("btn-send-chat").disabled = false;
    }
  }

  function initChatControls() {
    $("chat-form").addEventListener("submit", (e) => {
      e.preventDefault();
      const input = $("chat-input");
      const val = input.value;
      input.value = "";
      sendChatMessage(val);
    });

    document.querySelectorAll(".chip-btn").forEach((chip) => {
      chip.addEventListener("click", () => {
        sendChatMessage(chip.dataset.prompt);
      });
    });

    $("btn-clear-chat").addEventListener("click", () => {
      initWelcomeChat();
      setAliEmotion("calm");
      showToast("已清空对话记录");
    });

    $("btn-start-farm-chat").addEventListener("click", startFarmMemoryGreeting);

    // Web Speech API voice input
    const voiceBtn = $("btn-voice-input");
    const voiceHint = $("voice-hint");
    const SpeechRecognition = window.SpeechRecognition || window.webkitSpeechRecognition;

    if (!SpeechRecognition) {
      voiceBtn.addEventListener("click", () => {
        voiceHint.textContent = "当前浏览器暂不支持原生语音识别（推荐使用 Edge / Chrome），请直接打字或点击快捷心情气泡。";
      });
      return;
    }

    const recognition = new SpeechRecognition();
    recognition.lang = "zh-CN";
    recognition.interimResults = true;
    recognition.continuous = false;
    state.recognition = recognition;

    recognition.onstart = () => {
      state.isRecording = true;
      voiceBtn.classList.add("recording");
      setAliEmotion("listening");
      voiceHint.textContent = "正在倾听你的声音... 说完后会自动填入输入框。";
    };

    recognition.onresult = (event) => {
      let transcript = "";
      for (let i = event.resultIndex; i < event.results.length; i++) {
        transcript += event.results[i][0].transcript;
      }
      $("chat-input").value = transcript;
    };

    recognition.onerror = (event) => {
      voiceHint.textContent = `语音输入提示：${event.error === "not-allowed" ? "请允许浏览器麦克风权限" : event.error}`;
    };

    recognition.onend = () => {
      state.isRecording = false;
      voiceBtn.classList.remove("recording");
      if ($("chat-input").value.trim()) {
        voiceHint.textContent = "已识别语音内容，按 Enter 或点击发送即可发给阿狸～";
      } else {
        voiceHint.textContent = "";
      }
    };

    voiceBtn.addEventListener("click", () => {
      if (state.isRecording) {
        recognition.stop();
      } else {
        try {
          recognition.start();
        } catch (_) {}
      }
    });
  }

  // ==================== 5D Psychological Assessment Engine ====================
  function computeDemoAssessment() {
    const s = summarizeArchive(state.archive);
    const childMsgs = state.chatMessages.filter((m) => m.role === "child").map((m) => m.content).join(" ");

    let joy = 76;
    let calm = 74;
    let social = 72;
    let clarity = 75;
    let safety = 79;

    if (s) {
      joy += Math.min(12, s.uniqueTaskCount * 2);
      social += Math.min(14, s.childDialogueCount * 3 + s.totalHelp * 3);
      clarity += Math.min(10, s.childDialogueCount * 2 + 2);
      safety += Math.min(10, s.uniqueTaskCount >= 4 ? 8 : 4);
      if (s.totalDuration > 160) calm -= 4;
    }

    const cleanedForPositive = childMsgs.replace(/不开心|不高兴|不喜欢|不好玩|不好看|不快乐/g, "");
    const hasPositive = /开心|高兴|喜欢|好看|棒|好玩|花|风车/.test(cleanedForPositive);
    const hasSadOrAngry = /不开心|不高兴|不喜欢|难过|伤心|委屈|生气|讨厌|哭|低落|郁闷|孤单/.test(childMsgs);
    const hasTension = /紧张|害怕|怕|累|难|着急|焦虑|烦|不想/.test(childMsgs) || hasSadOrAngry;

    if (hasPositive) {
      joy += 8;
      safety += 5;
    }
    if (hasSadOrAngry) {
      joy -= 22;
      calm -= 14;
      social += 5; // 愿意主动向伙伴倾诉负面情绪体现信任与表达意愿
    } else if (hasTension) {
      calm -= 12;
      joy -= 6;
      social += 5;
    }
    if (childMsgs.length >= 20) {
      clarity += 6;
      social += 4;
    }

    const scores = {
      joy: clampScore(joy),
      calm: clampScore(calm),
      social: clampScore(social),
      clarity: clampScore(clarity),
      safety: clampScore(safety),
    };

    let mood_label = "平静积极";
    let emotion_state = "calm";
    const keywords = ["愿意互动", "阳光农场"];

    if (hasSadOrAngry) {
      mood_label = "情绪低落 · 需要安抚";
      emotion_state = "comfort";
      keywords.push("表达不开心", "渴望陪伴");
    } else if (hasTension && scores.calm < 68) {
      mood_label = "轻度紧张 · 渴望陪伴";
      emotion_state = "comfort";
      keywords.push("情绪倾诉", "需要安抚");
    } else if (scores.joy >= 85) {
      mood_label = "开心满足 · 探索积极";
      emotion_state = "happy";
      keywords.push("成就感强", "乐于分享");
    } else {
      mood_label = "平静积极 · 稳步成长";
      emotion_state = "encourage";
      keywords.push("专注尝试", "安全感稳健");
    }

    if (s && s.totalHelp > 0) keywords.push("主动求助");

    const archiveDesc = s
      ? `结合 Unity 农场完成的 ${Math.min(s.uniqueTaskCount, 6)} 项任务（总耗时 ${s.totalDuration}s、求助 ${s.totalHelp} 次）与本次陪伴对话，`
      : "结合本次网页陪伴对话表现，";

    const slowestAdvice = s?.slowestTask
      ? `在农场「${TASK_LABELS[s.slowestTask.task_code] || s.slowestTask.task_name}」环节用时相对较长（${Number(s.slowestTask.duration_sec).toFixed(1)}s），下轮可在「任务处方」中适当降低目标数量或选用「超温柔分步拆解」语气。`
      : "建议结合 Unity 农场训练档案进行双端联合评估，以获取更具体的生活技能任务观察参考。";

    return {
      mood_label,
      emotion_state,
      scores,
      keywords: keywords.slice(0, 5),
      summary: `${archiveDesc}孩子整体处于「${mood_label}」状态。面对伙伴阿狸具备良好的互动安全感（${scores.safety}分）与沟通意愿（${scores.social}分），能够通过简短语言或求助行为表达当下需求。`,
      child_suggestion: hasTension
        ? "觉得紧张或有点累的时候，告诉阿狸是非常厉害的做法哦！我们慢慢呼吸，下一轮农场先玩你最喜欢的花田和大风车吧！"
        : "小奥今天表现太棒啦！你一步一步完成了农场小任务，还愿意把心情告诉阿狸，送你一朵大大的阳光小红花！",
      caregiver_advice: `${slowestAdvice} 日常可延续“先肯定情绪、再拆解单一步骤”的互动节奏，强化孩子主动求助后的正向反馈。`,
      source_badge: s ? `已融合 Unity ${Math.min(s.uniqueTaskCount, 6)} 项行为记录（演示分析）` : "纯对话评估（演示分析）",
    };
  }

  function extractJsonBlock(text) {
    const fenced = text.match(/```json\s*([\s\S]*?)```/i) || text.match(/```\s*([\s\S]*?)```/i);
    const candidate = fenced ? fenced[1] : text;
    const start = candidate.indexOf("{");
    const end = candidate.lastIndexOf("}");
    if (start === -1 || end === -1) throw new Error("未找到 JSON 结构");
    return JSON.parse(candidate.slice(start, end + 1));
  }

  async function runPsychologicalAssessment() {
    const btn = $("btn-run-assessment");
    btn.disabled = true;
    btn.textContent = "⏳ 正在融合双端数据进行分析...";

    try {
      let result = null;
      const s = summarizeArchive(state.archive);

      if (hasRealApiKey()) {
        const transcript = state.chatMessages
          .map((m) => `${m.role === "ali" ? "阿狸" : "小奥"}：${m.content}`)
          .join("\n");

        const prompt = `请作为孤独症儿童康复与心理陪伴辅助评估专家，综合分析以下【Unity 3D 农场行为数据】与【Web 情感陪伴对话】，严格只输出一个 JSON 对象（不要任何多余解释文字）：

【Unity 农场行为档案】
${buildFarmContextPrompt()}

【Web 情感对话记录】
${transcript || "暂无额外对话"}

必须严格返回以下 JSON 字段：
{
  "mood_label": "4~8字情绪状态标签，如 平静积极 / 开心满足 / 轻度紧张",
  "emotion_state": "从 calm / happy / listening / comfort / encourage 中选一个",
  "scores": {
    "joy": 0到100整数(情绪愉悦度),
    "calm": 0到100整数(情绪平稳度),
    "social": 0到100整数(社交沟通意愿),
    "clarity": 0到100整数(表达流畅度),
    "safety": 0到100整数(安全感指数)
  },
  "keywords": ["3到5个简短情绪或行为关键词"],
  "summary": "80~130字综合状态解读，需提及农场行为与对话交叉观察",
  "child_suggestion": "50~80字给孩子的温暖鼓励语",
  "caregiver_advice": "70~120字给家长/康复师的温和可操作建议（强调非医疗诊断）"
}`;

        const raw = await callDeepSeek(
          [
            { role: "system", content: "你是一个只输出严格合法 JSON 的儿童心理与行为康复辅助分析引擎。" },
            { role: "user", content: prompt },
          ],
          0.4,
          650
        );
        const parsed = extractJsonBlock(raw);
        result = {
          mood_label: parsed.mood_label || "平静积极",
          emotion_state: EMOTION_META[parsed.emotion_state] ? parsed.emotion_state : "calm",
          scores: {
            joy: clampScore(parsed.scores?.joy, 78),
            calm: clampScore(parsed.scores?.calm, 76),
            social: clampScore(parsed.scores?.social, 75),
            clarity: clampScore(parsed.scores?.clarity, 74),
            safety: clampScore(parsed.scores?.safety, 80),
          },
          keywords: Array.isArray(parsed.keywords) && parsed.keywords.length ? parsed.keywords.slice(0, 5) : ["积极互动"],
          summary: parsed.summary || "综合双端数据，孩子整体保持温和稳定的互动状态。",
          child_suggestion: parsed.child_suggestion || "你今天真的很棒，阿狸为你鼓掌！",
          caregiver_advice: parsed.caregiver_advice || "建议持续给予正向鼓励，保持轻松的分步互动节奏。",
          source_badge: s ? `DeepSeek 融合 Unity ${Math.min(s.uniqueTaskCount, 6)} 项行为` : "DeepSeek 对话评估",
        };
      } else {
        await new Promise((r) => setTimeout(r, 450));
        result = computeDemoAssessment();
      }

      const timestamp = nowShort();
      state.latestAssessment = { ...result, created_at: timestamp };
      renderAssessmentCard(state.latestAssessment);
      setAliEmotion(result.emotion_state);

      // Push into Trend History (加分项 5)
      const seqNum = state.assessmentHistory.length + 1;
      state.assessmentHistory.push({
        id: `eval_${Date.now()}`,
        label: `第 ${seqNum} 次 · ${result.mood_label.split("·")[0].trim()}`,
        created_at: timestamp,
        mood_label: result.mood_label,
        is_demo: !hasRealApiKey(),
        scores: { ...result.scores },
        summary: result.summary,
      });
      saveAssessmentHistory();
      renderTrendSection();

      showToast("综合心理评估已生成，并自动记入「趋势折线图」！");
    } catch (err) {
      showToast(`评估生成失败：${err.message}`);
    } finally {
      btn.disabled = false;
      btn.textContent = "✨ 生成本次综合心理评估";
    }
  }

  function renderAssessmentCard(data) {
    $("assess-mood-label").textContent = data.mood_label;
    $("assess-source-badge").textContent = data.source_badge || "综合评估";
    $("assess-time-label").textContent = data.created_at || nowShort();

    const dims = [
      ["情绪愉悦度", data.scores.joy],
      ["情绪平稳度", data.scores.calm],
      ["社交沟通意愿", data.scores.social],
      ["表达流畅度", data.scores.clarity],
      ["安全感指数", data.scores.safety],
    ];

    $("assess-score-pills").innerHTML = dims
      .map(([name, val]) => `<div class="score-pill"><span>${name}</span><strong>${val}</strong></div>`)
      .join("");

    $("assess-keywords").innerHTML = (data.keywords || [])
      .map((kw) => `<span class="kw-chip"># ${escapeHtml(kw)}</span>`)
      .join("");

    $("assess-summary").textContent = data.summary;
    $("assess-child-advice").textContent = data.child_suggestion;
    $("assess-caregiver-advice").textContent = data.caregiver_advice;

    renderRadarChart(data.scores);
  }

  // ==================== Charts (Radar, Task Bar, Trend Line) ====================
  function renderRadarChart(scores) {
    const canvas = $("psych-radar-chart");
    const fallback = $("radar-fallback");
    if (typeof window.Chart === "undefined") {
      fallback.classList.remove("hidden");
      return;
    }
    fallback.classList.add("hidden");

    const values = [scores.joy, scores.calm, scores.social, scores.clarity, scores.safety];
    if (state.charts.radar) {
      state.charts.radar.data.datasets[0].data = values;
      state.charts.radar.update();
      return;
    }

    state.charts.radar = new window.Chart(canvas, {
      type: "radar",
      data: {
        labels: ["情绪愉悦", "情绪平稳", "社交意愿", "表达流畅", "安全感"],
        datasets: [
          {
            label: "五维评估分",
            data: values,
            backgroundColor: "rgba(238, 130, 67, 0.22)",
            borderColor: "#ee8243",
            borderWidth: 2.2,
            pointBackgroundColor: "#4fa173",
            pointBorderColor: "#ffffff",
            pointRadius: 4,
          },
        ],
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        scales: {
          r: {
            min: 0,
            max: 100,
            ticks: { stepSize: 25, backdropColor: "transparent", color: "#9b8c7e", font: { size: 10 } },
            grid: { color: "#ebe0d0" },
            angleLines: { color: "#ebe0d0" },
            pointLabels: { color: "#4b3e35", font: { size: 11.5, weight: "600" } },
          },
        },
        plugins: { legend: { display: false } },
      },
    });
  }

  function renderTaskBarChart(items) {
    const canvas = $("task-metrics-chart");
    if (typeof window.Chart === "undefined") return;

    const labels = items.length ? items.map((i) => i.label) : ["暂无任务数据"];
    const durations = items.length ? items.map((i) => i.avgDuration) : [0];
    const helps = items.length ? items.map((i) => i.help) : [0];

    if (state.charts.taskBar) {
      state.charts.taskBar.data.labels = labels;
      state.charts.taskBar.data.datasets[0].data = durations;
      state.charts.taskBar.data.datasets[1].data = helps;
      state.charts.taskBar.update();
      return;
    }

    state.charts.taskBar = new window.Chart(canvas, {
      type: "bar",
      data: {
        labels,
        datasets: [
          {
            label: "平均耗时（秒）",
            data: durations,
            backgroundColor: "rgba(238, 130, 67, 0.78)",
            borderRadius: 8,
            yAxisID: "y",
          },
          {
            label: "求助阿狸（次）",
            data: helps,
            type: "line",
            borderColor: "#4fa173",
            backgroundColor: "#4fa173",
            borderWidth: 2.5,
            tension: 0.3,
            pointRadius: 4.5,
            yAxisID: "y1",
          },
        ],
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        interaction: { mode: "index", intersect: false },
        scales: {
          x: { grid: { display: false }, ticks: { color: "#65574c", font: { size: 11 } } },
          y: {
            beginAtZero: true,
            title: { display: true, text: "耗时 (秒)", color: "#8c7a6b", font: { size: 11 } },
            grid: { color: "#efe6d8" },
          },
          y1: {
            beginAtZero: true,
            suggestedMax: 5,
            position: "right",
            title: { display: true, text: "求助次数", color: "#4fa173", font: { size: 11 } },
            grid: { drawOnChartArea: false },
            ticks: { stepSize: 1 },
          },
        },
        plugins: {
          legend: { position: "bottom", labels: { boxWidth: 12, font: { size: 11.5 } } },
        },
      },
    });
  }

  // ==================== Trend Line Section (加分项 5) ====================
  function renderTrendSection() {
    const history = state.assessmentHistory;
    $("trend-count-tag").textContent = `${history.length} 次记录`;

    const listEl = $("assessment-history-list");
    if (!history.length) {
      listEl.innerHTML = `<p class="muted-note">暂无评估历史。前往「阿狸心理陪伴与评估室」生成评估，或点击「恢复演示基线」。</p>`;
    } else {
      listEl.innerHTML = history
        .slice()
        .reverse()
        .map(
          (item) => `
          <div class="history-item">
            <div class="history-item-top">
              <strong>${escapeHtml(item.label)}</strong>
              <div>
                <span class="tag ${item.is_demo ? "tag-amber" : "tag-green"}">${item.is_demo ? "基线/演示" : "实时评估"}</span>
                <button type="button" class="btn-del-mini" data-del-id="${escapeHtml(item.id)}" title="删除此条记录">✕</button>
              </div>
            </div>
            <div class="history-item-scores">
              愉悦 ${item.scores.joy} · 平稳 ${item.scores.calm} · 社交 ${item.scores.social} · 安全感 ${item.scores.safety}
            </div>
            <div class="muted-note">${escapeHtml(item.created_at)}</div>
          </div>
        `
        )
        .join("");

      listEl.querySelectorAll("[data-del-id]").forEach((btn) => {
        btn.addEventListener("click", () => {
          const id = btn.dataset.delId;
          state.assessmentHistory = state.assessmentHistory.filter((x) => x.id !== id);
          saveAssessmentHistory();
          renderTrendSection();
          showToast("已移除该条评估记录");
        });
      });
    }

    renderTrendLineChart(history);
  }

  function renderTrendLineChart(history) {
    const canvas = $("trend-line-chart");
    if (typeof window.Chart === "undefined") return;

    const labels = history.length ? history.map((h) => h.label) : ["暂无记录"];
    const dsJoy = history.length ? history.map((h) => h.scores.joy) : [0];
    const dsCalm = history.length ? history.map((h) => h.scores.calm) : [0];
    const dsSocial = history.length ? history.map((h) => h.scores.social) : [0];
    const dsSafety = history.length ? history.map((h) => h.scores.safety) : [0];

    if (state.charts.trendLine) {
      state.charts.trendLine.data.labels = labels;
      state.charts.trendLine.data.datasets[0].data = dsJoy;
      state.charts.trendLine.data.datasets[1].data = dsCalm;
      state.charts.trendLine.data.datasets[2].data = dsSocial;
      state.charts.trendLine.data.datasets[3].data = dsSafety;
      state.charts.trendLine.update();
      return;
    }

    state.charts.trendLine = new window.Chart(canvas, {
      type: "line",
      data: {
        labels,
        datasets: [
          { label: "情绪愉悦度", data: dsJoy, borderColor: "#ee8243", backgroundColor: "#ee8243", tension: 0.34, borderWidth: 2.5, pointRadius: 4 },
          { label: "情绪平稳度", data: dsCalm, borderColor: "#5f82db", backgroundColor: "#5f82db", tension: 0.34, borderWidth: 2.5, pointRadius: 4 },
          { label: "社交沟通意愿", data: dsSocial, borderColor: "#4fa173", backgroundColor: "#4fa173", tension: 0.34, borderWidth: 2.5, pointRadius: 4 },
          { label: "安全感指数", data: dsSafety, borderColor: "#e6a23c", backgroundColor: "#e6a23c", tension: 0.34, borderWidth: 2.2, borderDash: [5, 4], pointRadius: 3.5 },
        ],
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        interaction: { mode: "index", intersect: false },
        scales: {
          y: { min: 30, max: 100, grid: { color: "#efe6d8" }, ticks: { stepSize: 10 } },
          x: { grid: { display: false }, ticks: { color: "#65574c", font: { size: 11 } } },
        },
        plugins: {
          legend: { position: "bottom", labels: { boxWidth: 12, font: { size: 11.5 } } },
        },
      },
    });
  }

  function initTrendControls() {
    $("btn-seed-trend").addEventListener("click", () => {
      state.assessmentHistory = JSON.parse(JSON.stringify(DEFAULT_TREND_BASELINE));
      saveAssessmentHistory();
      renderTrendSection();
      showToast("已恢复 4 期演示基线走势");
    });

    $("btn-clear-trend").addEventListener("click", () => {
      state.assessmentHistory = [];
      saveAssessmentHistory();
      renderTrendSection();
      showToast("已清空本地评估趋势历史");
    });
  }

  // ==================== Caregiver Prescription Studio (加分项 6) ====================
  function buildPrescriptionObject() {
    const nickname = $("rx-child-name").value.trim() || "小奥";
    const age = Math.max(3, Math.min(18, Number($("rx-child-age").value) || 7));
    const companionName = $("rx-companion-name").value.trim() || "阿狸";
    const targetApples = Number($("rx-apple-count").value) || 3;

    const enabledTasks = Array.from(document.querySelectorAll("#rx-task-checks input[type='checkbox']:checked")).map(
      (cb) => cb.value
    );

    const styleRadio = document.querySelector("input[name='rx-ai-style']:checked");
    const styleCode = styleRadio ? styleRadio.value : "gentle_step";
    const styleInfo = AI_STYLE_MAP[styleCode] || AI_STYLE_MAP.gentle_step;

    const speechPace = $("rx-speech-pace").value;
    const hintMode = $("rx-hint-mode").value;
    const caregiverNote = $("rx-caregiver-note").value.trim();

    return {
      schema_version: "1.0",
      generated_by: "gudu_web_caregiver_studio",
      updated_at: nowShort(),
      child_profile: {
        user_uid: state.archive?.user?.user_uid || "xiaoao_001",
        nickname,
        age,
        companion_name: companionName,
      },
      farm_settings: {
        target_apple_count: targetApples,
        enabled_tasks: enabledTasks,
        total_enabled_count: enabledTasks.length,
      },
      ai_guidance: {
        style: styleCode,
        style_label: styleInfo.label,
        speech_pace: speechPace,
        hint_mode: hintMode,
        caregiver_note: caregiverNote,
        prompt_addon: `${styleInfo.prompt}${caregiverNote ? ` 康复师特别备注：${caregiverNote}` : ""}`,
      },
    };
  }

  function updatePrescriptionPreview() {
    $("rx-apple-readout").textContent = `${$("rx-apple-count").value} 个`;
    const obj = buildPrescriptionObject();
    $("rx-json-preview").textContent = JSON.stringify(obj, null, 2);
    return obj;
  }

  function applyPrescriptionPreset(preset) {
    const checkboxes = document.querySelectorAll("#rx-task-checks input[type='checkbox']");
    const sets = {
      full: ["greet_ali", "sow_flower_field", "water_bloom_field", "pick_apples", "deliver_basket", "spin_windmill"],
      gentle: ["greet_ali", "water_bloom_field", "spin_windmill"],
      garden: ["greet_ali", "sow_flower_field", "water_bloom_field", "spin_windmill"],
    };
    const targetList = sets[preset] || sets.full;
    checkboxes.forEach((cb) => {
      cb.checked = targetList.includes(cb.value);
    });

    if (preset === "gentle") {
      $("rx-apple-count").value = "1";
      document.querySelector("input[name='rx-ai-style'][value='gentle_step']").checked = true;
      $("rx-speech-pace").value = "slow";
      $("rx-caregiver-note").value = "本轮采用低压力入门模式，不要求全部完成，重点鼓励孩子和阿狸打招呼、看花开与转风车。";
    } else if (preset === "garden") {
      $("rx-apple-count").value = "2";
      document.querySelector("input[name='rx-ai-style'][value='playful_praise']").checked = true;
      $("rx-caregiver-note").value = "重点训练「种子袋播种 → 水壶浇水 → 36 朵花盛开」的顺序因果体验，多用生动语言夸奖花开瞬间。";
    } else {
      $("rx-apple-count").value = "3";
      document.querySelector("input[name='rx-ai-style'][value='gentle_step']").checked = true;
      $("rx-speech-pace").value = "normal";
      $("rx-caregiver-note").value = "标准 6 项全流程训练，鼓励孩子遇到困难时按 V 键向阿狸求助，每次只引导一个小步骤。";
    }

    updatePrescriptionPreview();
    showToast("已切换康复任务处方预设");
  }

  function loadSavedPrescription() {
    try {
      const raw = localStorage.getItem(STORAGE_KEYS.PRESCRIPTION);
      if (!raw) return;
      const cfg = JSON.parse(raw);
      if (cfg.child_profile?.nickname) $("rx-child-name").value = cfg.child_profile.nickname;
      if (cfg.child_profile?.age) $("rx-child-age").value = cfg.child_profile.age;
      if (cfg.child_profile?.companion_name) $("rx-companion-name").value = cfg.child_profile.companion_name;
      if (cfg.farm_settings?.target_apple_count) $("rx-apple-count").value = String(cfg.farm_settings.target_apple_count);
      if (Array.isArray(cfg.farm_settings?.enabled_tasks)) {
        document.querySelectorAll("#rx-task-checks input[type='checkbox']").forEach((cb) => {
          cb.checked = cfg.farm_settings.enabled_tasks.includes(cb.value);
        });
      }
      if (cfg.ai_guidance?.style) {
        const radio = document.querySelector(`input[name='rx-ai-style'][value='${cfg.ai_guidance.style}']`);
        if (radio) radio.checked = true;
      }
      if (cfg.ai_guidance?.speech_pace) $("rx-speech-pace").value = cfg.ai_guidance.speech_pace;
      if (cfg.ai_guidance?.hint_mode) $("rx-hint-mode").value = cfg.ai_guidance.hint_mode;
      if (typeof cfg.ai_guidance?.caregiver_note === "string") $("rx-caregiver-note").value = cfg.ai_guidance.caregiver_note;
    } catch (_) {}
  }

  function initPrescriptionStudio() {
    loadSavedPrescription();
    updatePrescriptionPreview();

    const formInputs = document.querySelectorAll(
      "#rx-child-name, #rx-child-age, #rx-companion-name, #rx-apple-count, #rx-speech-pace, #rx-hint-mode, #rx-caregiver-note, #rx-task-checks input, input[name='rx-ai-style']"
    );
    formInputs.forEach((el) => {
      el.addEventListener("input", updatePrescriptionPreview);
      el.addEventListener("change", updatePrescriptionPreview);
    });

    document.querySelectorAll("[data-preset]").forEach((btn) => {
      btn.addEventListener("click", () => applyPrescriptionPreset(btn.dataset.preset));
    });

    $("btn-save-rx").addEventListener("click", () => {
      const cfg = updatePrescriptionPreview();
      safeSetStorage(STORAGE_KEYS.PRESCRIPTION, JSON.stringify(cfg));
      $("rx-saved-tag").textContent = "已保存到本地";
      showToast("任务处方草稿已保存到本地浏览器");
    });

    $("btn-copy-rx").addEventListener("click", async () => {
      const text = JSON.stringify(updatePrescriptionPreview(), null, 2);
      try {
        await navigator.clipboard.writeText(text);
        showToast("已复制 farm_config.json 到剪贴板");
      } catch (_) {
        showToast("复制受限，请直接点击「导出 farm_config.json」下载文件");
      }
    });

    $("btn-export-rx").addEventListener("click", () => {
      const cfg = updatePrescriptionPreview();
      safeSetStorage(STORAGE_KEYS.PRESCRIPTION, JSON.stringify(cfg));
      const blob = new Blob([JSON.stringify(cfg, null, 2)], { type: "application/json;charset=utf-8" });
      const url = URL.createObjectURL(blob);
      const a = document.createElement("a");
      a.href = url;
      a.download = "farm_config.json";
      document.body.appendChild(a);
      a.click();
      a.remove();
      URL.revokeObjectURL(url);
      $("rx-saved-tag").textContent = "已导出 farm_config.json";
      showToast("已下载 farm_config.json，放至 database/ 目录即可下发给 Unity");
    });
  }

  // ==================== Settings Modal (API Key Security) ====================
  function renderApiStatus() {
    const dot = $("api-status-dot");
    const txt = $("api-status-text");
    if (hasRealApiKey()) {
      dot.classList.add("connected");
      txt.textContent = "DeepSeek 实时模式";
    } else {
      dot.classList.remove("connected");
      txt.textContent = "演示模式 · 配置 Key";
    }
  }

  function initSettingsModal() {
    const modal = $("settings-modal");
    const openModal = () => {
      $("input-api-key").value = state.apiConfig.apiKey;
      $("input-api-base").value = state.apiConfig.apiBase;
      $("input-api-model").value = state.apiConfig.model;
      $("settings-feedback").textContent = hasRealApiKey()
        ? "当前已启用本地 DeepSeek API Key。"
        : "当前为无 Key 智能演示模式，所有图表与联动功能均可直接演示。";
      modal.classList.remove("hidden");
    };
    const closeModal = () => modal.classList.add("hidden");

    $("btn-open-settings").addEventListener("click", openModal);
    $("btn-close-settings").addEventListener("click", closeModal);
    modal.addEventListener("click", (e) => {
      if (e.target === modal) closeModal();
    });

    $("secrets-file-input").addEventListener("change", (e) => {
      const file = e.target.files?.[0];
      if (!file) return;
      const reader = new FileReader();
      reader.onload = () => {
        try {
          const parsed = JSON.parse(String(reader.result || ""));
          const ds = parsed.deepseek || parsed;
          const key = (ds.api_key || ds.apiKey || "").trim();
          const base = (ds.base_url || ds.apiBase || "https://api.deepseek.com").trim().replace(/\/+$/, "");
          const model = (ds.model || "deepseek-chat").trim();
          if (!key) {
            $("settings-feedback").textContent = "未在该 JSON 中找到 deepseek.api_key 字段，请检查文件。";
            return;
          }
          $("input-api-key").value = key;
          $("input-api-base").value = base;
          $("input-api-model").value = model;
          state.apiConfig = { apiKey: key, apiBase: base, model };
          safeSetStorage(STORAGE_KEYS.API, JSON.stringify(state.apiConfig));
          renderApiStatus();
          closeModal();
          showToast("已从 secrets.json 读取 DeepSeek Key，已切至「DeepSeek 实时模式」！");
        } catch (err) {
          $("settings-feedback").textContent = `secrets.json 解析失败：${err.message}`;
        }
      };
      reader.readAsText(file, "utf-8");
      e.target.value = "";
    });

    $("btn-save-api-key").addEventListener("click", () => {
      state.apiConfig = {
        apiKey: $("input-api-key").value.trim(),
        apiBase: ($("input-api-base").value.trim() || "https://api.deepseek.com").replace(/\/+$/, ""),
        model: $("input-api-model").value.trim() || "deepseek-chat",
      };
      safeSetStorage(STORAGE_KEYS.API, JSON.stringify(state.apiConfig));
      renderApiStatus();
      closeModal();
      showToast(hasRealApiKey() ? "DeepSeek API Key 已安全保存至本地浏览器" : "已切换为演示模式");
    });

    $("btn-clear-api-key").addEventListener("click", () => {
      state.apiConfig.apiKey = "";
      safeSetStorage(STORAGE_KEYS.API, JSON.stringify(state.apiConfig));
      $("input-api-key").value = "";
      renderApiStatus();
      closeModal();
      showToast("已清除本地密钥，切回无 Key 演示模式");
    });

    renderApiStatus();
  }

  // ==================== Bootstrap ====================
  function init() {
    initTabs();
    initEmotionPills();
    initArchiveImportControls();
    initChatControls();
    initTrendControls();
    initPrescriptionStudio();
    initSettingsModal();

    $("btn-run-assessment").addEventListener("click", runPsychologicalAssessment);

    // Restore persisted archive label if exists
    try {
      const saved = JSON.parse(localStorage.getItem(STORAGE_KEYS.ARCHIVE) || "null");
      if (saved && saved.archive) {
        state.archive = saved.archive;
        state.archiveSourceLabel = saved.label || "本地已缓存档案";
      }
    } catch (_) {}

    renderArchiveStatusStrip();
    renderFarmMemoryCard();
    renderCaregiverDashboard();
    initWelcomeChat();
    renderTrendSection();

    // Render initial radar chart with friendly starter baseline
    const latest = state.assessmentHistory[state.assessmentHistory.length - 1];
    renderAssessmentCard({
      mood_label: latest?.mood_label || "平静积极",
      scores: latest?.scores || { joy: 80, calm: 78, social: 76, clarity: 78, safety: 84 },
      keywords: ["阳光农场", "温和陪伴", "等待新评估"],
      summary:
        latest?.summary ||
        "点击右上角「生成本次综合心理评估」，系统将融合 Unity 农场行为表现与当前对话，生成最新五维画像并记入趋势图。",
      child_suggestion: "你今天很勇敢，愿意一步一步探索阳光农场，阿狸会一直陪着你慢慢来哦！",
      caregiver_advice:
        "可先点击顶部「导入 Unity 档案」或「加载演示档案」，再与阿狸聊 1～2 句后点击生成综合心理评估，查看双端联合分析效果。",
      source_badge: "初始参考画像",
      created_at: latest?.created_at || "--",
    });
  }

  window.addEventListener("DOMContentLoaded", init);
})();
